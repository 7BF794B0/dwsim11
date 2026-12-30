'    Dormand-Prince Runge-Kutta 4(5) integrator
'    Copyright 2026 Daniel Wagner O. de Medeiros
'
'    This file is part of DWSIM.
'
'    DWSIM is free software: you can redistribute it and/or modify
'    it under the terms of the GNU General Public License as published by
'    the Free Software Foundation, either version 3 of the License, or
'    (at your option) any later version.
'
'    DWSIM is distributed in the hope that it will be useful,
'    but WITHOUT ANY WARRANTY; without even the implied warranty of
'    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
'    GNU General Public License for more details.
'
'    You should have received a copy of the GNU General Public License
'    along with DWSIM.  If not, see <http://www.gnu.org/licenses/>.

Imports DWSIM.Localization

Namespace Reactors

    ''' <summary>
    ''' Explicit Runge-Kutta 4(5) of Dormand and Prince with adaptive step size: the fifth-order
    ''' solution advances the integration and the embedded fourth-order one estimates the error.
    ''' Used by the plug flow and semi-batch reactors.
    ''' </summary>
    Public Module DormandPrince45

        Private ReadOnly A21 As Double = 1.0 / 5.0
        Private ReadOnly A31 As Double = 3.0 / 40.0, A32 As Double = 9.0 / 40.0
        Private ReadOnly A41 As Double = 44.0 / 45.0, A42 As Double = -56.0 / 15.0, A43 As Double = 32.0 / 9.0
        Private ReadOnly A51 As Double = 19372.0 / 6561.0, A52 As Double = -25360.0 / 2187.0, A53 As Double = 64448.0 / 6561.0, A54 As Double = -212.0 / 729.0
        Private ReadOnly A61 As Double = 9017.0 / 3168.0, A62 As Double = -355.0 / 33.0, A63 As Double = 46732.0 / 5247.0, A64 As Double = 49.0 / 176.0, A65 As Double = -5103.0 / 18656.0
        ' fifth-order weights, which are also the last row of the tableau (first same as last)
        Private ReadOnly B1 As Double = 35.0 / 384.0, B3 As Double = 500.0 / 1113.0, B4 As Double = 125.0 / 192.0, B5 As Double = -2187.0 / 6784.0, B6 As Double = 11.0 / 84.0
        ' fifth-order minus fourth-order weights, for the error estimate
        Private ReadOnly E1 As Double = 71.0 / 57600.0, E3 As Double = -71.0 / 16695.0, E4 As Double = 71.0 / 1920.0, E5 As Double = -17253.0 / 339200.0, E6 As Double = 22.0 / 525.0, E7 As Double = -1.0 / 40.0

        ''' <summary>
        ''' Integrates dy/dx = f(x, y) from x0 to x1 and returns the state after every accepted step,
        ''' the initial state first and the state at x1 last.
        ''' </summary>
        ''' <param name="f">The right-hand side; it returns the derivatives at (x, y).</param>
        ''' <param name="initialStep">The first step size.</param>
        ''' <param name="minStep">The smallest step size. At this size a finite error above tolerance is accepted.</param>
        ''' <param name="maxStep">The largest step size.</param>
        ''' <param name="relTol">The relative tolerance of the local error.</param>
        ''' <param name="absTol">The absolute tolerance of the local error.</param>
        ''' <exception cref="InvalidOperationException">The solver cannot reach x1 with finite states and error estimates.</exception>
        Public Function Integrate(f As Func(Of Double, Double(), Double()), x0 As Double, y0 As Double(), x1 As Double,
                                  initialStep As Double, minStep As Double, maxStep As Double,
                                  Optional relTol As Double = 0.001, Optional absTol As Double = 0.000001) As List(Of Double())

            Dim states As New List(Of Double()) From {CType(y0.Clone(), Double())}
            IntegrateTo(Function(time, state, intermediate) f(time, state), x0, y0, x1, initialStep, minStep, maxStep, relTol, absTol,
                        Sub(time, state) states.Add(CType(state.Clone(), Double())))
            Return states

        End Function

        ''' <summary>
        ''' Observe each accepted step immediately after its endpoint derivative has been evaluated.
        ''' The observer must not modify the state. Only the final state is retained by the solver.
        ''' The last argument of f is true only for the intermediate stages k2 through k6.
        ''' </summary>
        Friend Function IntegrateTo(f As Func(Of Double, Double(), Boolean, Double()), x0 As Double, y0 As Double(), x1 As Double,
                                    initialStep As Double, minStep As Double, maxStep As Double, relTol As Double, absTol As Double,
                                    accepted As Action(Of Double, Double())) As Double()

            Dim n = y0.Length
            CheckInitialValues(x0, y0)
            Dim x = x0
            Dim y = CType(y0.Clone(), Double())
            If x1 <= x0 OrElse n = 0 Then Return y
            Dim h = Math.Min(Math.Max(Math.Abs(initialStep), minStep), maxStep)
            If Not h > 0 Then h = (x1 - x0) / 100.0
            Dim k1 = f(x, y, False)
            CheckInitialValues(x, k1)
            Dim yt(n - 1) As Double, y5(n - 1) As Double
            Dim k7 As Double() = Nothing
            Dim count = 0

            While x < x1
                count += 1
                Dim last = False
                If x + h >= x1 Then
                    h = x1 - x
                    last = True
                End If

                If count > 1000000 OrElse Not IsFinite(h) OrElse x + h <= x Then
                    Throw New InvalidOperationException(L10n.T("RK45 stopped at x = {0} before reaching x = {1}.", x, x1))
                End If

                Dim endpoint = If(last, x1, x + h)
                Dim err = TrialError(f, x, y, h, endpoint, k1, yt, y5, k7, relTol, absTol)
                If Not IsFinite(err) Then
                    If h <= minStep Then
                        Throw New InvalidOperationException(L10n.T("RK45 encountered NaN or infinity at x = {0} with step size {1}.", x, h))
                    End If
                    ' Retry from the last accepted state, keeping its first derivative.
                    h = Math.Max(minStep, 0.2 * h)
                    Continue While
                End If

                If err <= 1.0 OrElse h <= minStep Then
                    x = endpoint
                    y = CType(y5.Clone(), Double())
                    k1 = k7
                    accepted(x, y)
                    If last Then Exit While
                End If

                ' next step: a safety factor of 0.9 on the optimal size, limited to a fifth or five times the last one
                Dim factor = If(err = 0.0, 5.0, 0.9 * Math.Pow(err, -0.2))
                factor = Math.Min(5.0, Math.Max(0.2, factor))
                h = Math.Min(maxStep, Math.Max(minStep, h * factor))
            End While

            Return y

        End Function

        Private Sub CheckInitialValues(x As Double, values As Double())
            If Not AllFinite(values) Then
                Throw New InvalidOperationException(L10n.T("The initial state or derivative of RK45 contains NaN or infinity at x = {0}.", x))
            End If
        End Sub

        Private Function AllFinite(values As Double()) As Boolean
            For Each value In values
                If Not IsFinite(value) Then Return False
            Next
            Return True
        End Function

        Private Function TrialError(f As Func(Of Double, Double(), Boolean, Double()), x As Double, y As Double(), h As Double, endpoint As Double,
                                    k1 As Double(), yt As Double(), y5 As Double(), ByRef k7 As Double(),
                                    relTol As Double, absTol As Double) As Double
            Dim n = y.Length
            ' Check each stage before passing it to the reactor's rate equations.
            For i = 0 To n - 1 : yt(i) = y(i) + h * A21 * k1(i) : Next
            If Not AllFinite(yt) Then Return Double.PositiveInfinity
            Dim k2 = f(x + h / 5.0, yt, True)
            For i = 0 To n - 1 : yt(i) = y(i) + h * (A31 * k1(i) + A32 * k2(i)) : Next
            If Not AllFinite(yt) Then Return Double.PositiveInfinity
            Dim k3 = f(x + 3.0 * h / 10.0, yt, True)
            For i = 0 To n - 1 : yt(i) = y(i) + h * (A41 * k1(i) + A42 * k2(i) + A43 * k3(i)) : Next
            If Not AllFinite(yt) Then Return Double.PositiveInfinity
            Dim k4 = f(x + 4.0 * h / 5.0, yt, True)
            For i = 0 To n - 1 : yt(i) = y(i) + h * (A51 * k1(i) + A52 * k2(i) + A53 * k3(i) + A54 * k4(i)) : Next
            If Not AllFinite(yt) Then Return Double.PositiveInfinity
            Dim k5 = f(x + 8.0 * h / 9.0, yt, True)
            For i = 0 To n - 1 : yt(i) = y(i) + h * (A61 * k1(i) + A62 * k2(i) + A63 * k3(i) + A64 * k4(i) + A65 * k5(i)) : Next
            If Not AllFinite(yt) Then Return Double.PositiveInfinity
            Dim k6 = f(endpoint, yt, True)
            For i = 0 To n - 1 : y5(i) = y(i) + h * (B1 * k1(i) + B3 * k3(i) + B4 * k4(i) + B5 * k5(i) + B6 * k6(i)) : Next
            If Not AllFinite(y5) Then Return Double.PositiveInfinity
            k7 = f(endpoint, y5, False)

            ' Root mean square of the local error, each component scaled by its tolerance.
            Dim sum = 0.0
            For i = 0 To n - 1
                Dim e = h * (E1 * k1(i) + E3 * k3(i) + E4 * k4(i) + E5 * k5(i) + E6 * k6(i) + E7 * k7(i))
                Dim sc = absTol + relTol * Math.Max(Math.Abs(y(i)), Math.Abs(y5(i)))
                If Not IsFinite(sc) Then Return Double.PositiveInfinity
                sum += (e / sc) * (e / sc)
            Next
            Return Math.Sqrt(sum / n)
        End Function

        ''' <summary>True for a number that isn't NaN or infinite (Double.IsFinite isn't in .NET Framework, which the classic edition uses).</summary>
        Private Function IsFinite(value As Double) As Boolean
            Return Not Double.IsNaN(value) AndAlso Not Double.IsInfinity(value)
        End Function

    End Module

End Namespace
