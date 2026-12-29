'    Steady one-dimensional convection, dispersion and reaction
'    This file is part of DWSIM, distributed under the GNU GPL v3 or later.

Option Strict On

Imports DWSIM.Localization
Imports MathNet.Numerics.LinearAlgebra.Double
Imports Matrix = MathNet.Numerics.LinearAlgebra.Matrix(Of Double)
Imports Vector = MathNet.Numerics.LinearAlgebra.Vector(Of Double)

Namespace Reactors

    ''' <summary>
    ''' Boundary value solver on x = z / L. For each transported quantity y, let j be
    ''' its net flux and w = y - j the return flux. The Danckwerts conditions are
    ''' j(0) = feed and w(1) = 0. Integrate j' = source forwards and
    ''' w' = Pe(x) w - source backwards so the exponential is always decaying.
    ''' </summary>
    Friend NotInheritable Class AxialDispersionSolver

        Friend Class LocalBalance
            Public Source As Double()
            Public Peclet As Double
        End Class

        Private Class Node
            Public Y As Double()
            Public W As Double()
            Public Balance As LocalBalance
        End Class

        Private ReadOnly feed As Double()
        Private ReadOnly speciesCount As Integer
        Private ReadOnly intervals As Integer
        Private ReadOnly evaluate As Func(Of Double, Double(), LocalBalance)
        Private ReadOnly checkStatus As Action

        Friend Sub New(inlet As Double(), components As Integer, sections As Integer,
                       balance As Func(Of Double, Double(), LocalBalance), check As Action)
            feed = inlet
            speciesCount = components
            intervals = sections
            evaluate = balance
            checkStatus = check
        End Sub

        ' Integrals of (1-t) exp(-p t) and t exp(-p t) for t = 0..1. Using
        ' their series near zero also gives the perfectly mixed limit exactly.
        Private Shared Sub Weights(p As Double, ByRef decay As Double, ByRef left As Double, ByRef right As Double)
            decay = Math.Exp(-p)
            If p < 0.001 Then
                left = 0.5 + p * (-1.0 / 6 + p * (1.0 / 24 - p / 120))
                right = 0.5 + p * (-1.0 / 3 + p * (1.0 / 8 - p / 30))
            Else
                Dim integral = (1 - decay) / p
                right = (integral - decay) / p
                left = integral - right
            End If
        End Sub

        ' The same linearly interpolated source enters both balances. Summing
        ' the first rows telescopes to outlet - feed = integral(source).
        Private Function Residual(previous As Node, current As Node, following As Node) As Vector
            Dim m = feed.Length
            Dim result = New DenseVector(2 * m)
            Dim decay, left, right As Double
            If following IsNot Nothing Then
                Weights((current.Balance.Peclet + following.Balance.Peclet) / (2 * intervals), decay, left, right)
            End If
            For k = 0 To m - 1
                result(k) = current.Y(k) - current.W(k)
                If previous Is Nothing Then
                    result(k) -= feed(k)
                Else
                    result(k) -= previous.Y(k) - previous.W(k) +
                        (previous.Balance.Source(k) + current.Balance.Source(k)) / (2 * intervals)
                End If
                result(m + k) = current.W(k)
                If following IsNot Nothing Then
                    result(m + k) -= decay * following.W(k) +
                        (left * current.Balance.Source(k) + right * following.Balance.Source(k)) / intervals
                End If
            Next
            Return result
        End Function

        Private Function Equations(nodes As Node(), i As Integer) As Vector
            Return Residual(If(i = 0, Nothing, nodes(i - 1)), nodes(i), If(i = intervals, Nothing, nodes(i + 1)))
        End Function

        Private Function Norm(nodes As Node()) As Double
            ' Scale each species by its largest convective flow, including
            ' the feed. A trace reactant can undergo full conversion while
            ' its absolute balance is smaller than the overall tolerance.
            ' The floor corresponds to 10^-12 of the total inlet molar flow.
            Dim scale(feed.Length - 1) As Double
            For k = 0 To speciesCount - 1
                scale(k) = Math.Max(1.0E-12, feed(k))
                For Each point In nodes
                    scale(k) = Math.Max(scale(k), point.Y(k))
                Next
            Next
            If feed.Length > speciesCount Then scale(speciesCount) = 1.0
            Dim largest As Double = 0
            For i = 0 To intervals
                Dim equation = Equations(nodes, i)
                For k = 0 To feed.Length - 1
                    Dim errorK = Math.Max(Math.Abs(equation(k)), Math.Abs(equation(feed.Length + k)))
                    largest = Math.Max(largest, errorK / scale(k))
                Next
            Next
            Return largest * intervals
        End Function

        ' A perturbation at i affects only rows i-1, i and i+1. Reuse its
        ' flash in all three. Derivatives with respect to w are exact.
        Private Function NewtonStep(nodes As Node()) As Vector()
            Dim m = feed.Length
            Dim residuals(intervals), rhs(intervals) As Vector
            For i = 0 To intervals
                residuals(i) = Equations(nodes, i)
            Next

            ' Block Thomas elimination. Keep only the upper blocks needed for
            ' back substitution, the last lower block and a single LU factor.
            Dim upper(intervals - 1) As Matrix
            Dim lower As Matrix = Nothing
            Dim factor As MathNet.Numerics.LinearAlgebra.Factorization.LU(Of Double) = Nothing
            For i = 0 To intervals
                checkStatus()
                Dim diagonal As Matrix = New DenseMatrix(2 * m, 2 * m)
                Dim nextLower As Matrix = If(i < intervals, New DenseMatrix(2 * m, 2 * m), Nothing)
                Dim prevUpper As Matrix = If(i > 0, New DenseMatrix(2 * m, 2 * m), Nothing)
                Dim original = nodes(i)
                Dim decay = If(i = 0, 0.0, Math.Exp(-(nodes(i - 1).Balance.Peclet + original.Balance.Peclet) / (2 * intervals)))
                For k = 0 To m - 1
                    ' Include the source in the perturbation scale so the
                    ' derivative is resolved for a product absent at the inlet.
                    Dim magnitude = Math.Max(Math.Abs(original.Y(k)), Math.Min(1.0, Math.Abs(original.Balance.Source(k))))
                    Dim delta = 1.0E-7 * Math.Max(If(k < speciesCount, 1.0E-7, 1.0), magnitude)
                    Dim y = CType(original.Y.Clone(), Double())
                    y(k) += delta
                    nodes(i) = New Node With {.Y = y, .W = original.W, .Balance = evaluate(i / intervals, y)}
                    diagonal.SetColumn(k, (Equations(nodes, i) - residuals(i)) / delta)
                    diagonal(k, m + k) = -1.0
                    diagonal(m + k, m + k) = 1.0
                    If i > 0 Then
                        prevUpper.SetColumn(k, (Equations(nodes, i - 1) - residuals(i - 1)) / delta)
                        prevUpper(m + k, m + k) = -decay
                    End If
                    If i < intervals Then
                        nextLower.SetColumn(k, (Equations(nodes, i + 1) - residuals(i + 1)) / delta)
                        nextLower(k, m + k) = 1.0
                    End If
                Next
                nodes(i) = original

                rhs(i) = -residuals(i)
                If i > 0 Then
                    upper(i - 1) = factor.Solve(prevUpper)
                    diagonal -= lower * upper(i - 1)
                    rhs(i) -= lower * rhs(i - 1)
                End If
                factor = diagonal.LU()
                rhs(i) = factor.Solve(rhs(i))
                lower = nextLower
            Next
            For i = intervals - 1 To 0 Step -1
                rhs(i) -= upper(i) * rhs(i + 1)
            Next
            Return rhs
        End Function

        Private Function Trial(nodes As Node(), stepVector As Vector(), fraction As Double, ByRef failure As Exception) As Node()
            Dim candidate(intervals) As Node
            Dim m = feed.Length
            For i = 0 To intervals
                checkStatus()
                Dim y(m - 1), w(m - 1) As Double
                For k = 0 To m - 1
                    y(k) = nodes(i).Y(k) + fraction * stepVector(i)(k)
                    w(k) = nodes(i).W(k) + fraction * stepVector(i)(m + k)
                    If Double.IsNaN(y(k)) OrElse Double.IsInfinity(y(k)) OrElse
                       Double.IsNaN(w(k)) OrElse Double.IsInfinity(w(k)) Then Return Nothing
                    ' Project the trial only. The unmodified flux equations must
                    ' still converge, including for a species on its lower bound.
                    If k < speciesCount Then y(k) = Math.Max(0.0, y(k))
                Next
                Try
                    candidate(i) = New Node With {.Y = y, .W = w, .Balance = evaluate(i / intervals, y)}
                Catch ex As Exception When Not TypeOf ex Is OperationCanceledException AndAlso Not TypeOf ex Is OutOfMemoryException
                    ' A full Newton step may take a flash outside the range of
                    ' the property package. Retry at a shorter step.
                    checkStatus()
                    failure = ex
                    Return Nothing
                End Try
            Next
            Return candidate
        End Function

        Friend Function Solve(maxIterations As Integer, tolerance As Double,
                              ByRef iterations As Integer, ByRef residualNorm As Double) As Double()()
            Dim nodes(intervals) As Node
            For i = 0 To intervals
                checkStatus()
                nodes(i) = New Node With {.Y = feed, .W = New Double(feed.Length - 1) {},
                                          .Balance = evaluate(i / intervals, feed)}
            Next
            residualNorm = Norm(nodes)
            iterations = 0
            Dim failure As Exception = Nothing
            While residualNorm > tolerance AndAlso iterations < maxIterations
                Dim direction = NewtonStep(nodes)
                Dim fraction = 1.0
                Dim accepted = False
                For attempt = 0 To 15
                    failure = Nothing
                    Dim candidate = Trial(nodes, direction, fraction, failure)
                    Dim candidateNorm = If(candidate Is Nothing, Double.PositiveInfinity, Norm(candidate))
                    If candidateNorm < residualNorm Then
                        nodes = candidate
                        residualNorm = candidateNorm
                        accepted = True
                        Exit For
                    End If
                    fraction *= 0.5
                Next
                iterations += 1
                If Not accepted Then Exit While
            End While
            If Double.IsNaN(residualNorm) OrElse residualNorm > tolerance Then
                Throw New InvalidOperationException(L10n.N(
                    "The axial dispersion reactor did not converge after {0} iteration (residual {1:G4}). Check the reaction rates and refine the axial grid.",
                    "The axial dispersion reactor did not converge after {0} iterations (residual {1:G4}). Check the reaction rates and refine the axial grid.",
                    iterations, iterations, residualNorm), failure)
            End If
            Return nodes.Select(Function(n) n.Y).ToArray()
        End Function
    End Class

End Namespace
