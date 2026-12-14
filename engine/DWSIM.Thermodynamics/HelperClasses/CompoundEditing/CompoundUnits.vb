Imports DWSIM.Interfaces

Namespace CompoundEditing

    ''' <summary>
    ''' Unit conversions between database origins. The property packages read most equation coefficients
    ''' of a ChemSep (or KDB) record and of a User compound in the same units, except the liquid density:
    ''' a ChemSep equation gives kmol/m3 and DWSIM multiplies it by the molar weight, while a User
    ''' equation gives kg/m3 directly. A tool that stamps a database record as "User" (the classic
    ''' Compound Creator does it on every save) must first rescale the liquid density coefficients, or the
    ''' compound ends up with a density about MW times too low.
    ''' </summary>
    Public Module CompoundUnits

        ''' <summary>
        ''' True if the compound comes from a database whose coefficients are read as a User compound's are,
        ''' except the liquid density, which is in kmol/m3.
        ''' </summary>
        Public Function ReadsLikeUserExceptLiquidDensity(cp As ICompoundConstantProperties) As Boolean
            Dim origin = If(cp.OriginalDB, "")
            Return origin = "ChemSep" OrElse origin = "KDB"
        End Function

        ''' <summary>
        ''' Converts the equations of a database record to the units of a User compound and marks the compound as a
        ''' User compound, so that it gives the same properties as before:
        ''' <list type="bullet">
        ''' <item>ChemSep and KDB: the liquid density goes from kmol/m3 to kg/m3.</item>
        ''' <item>ChEDL Thermo: the heat capacities go from kJ/(kg.K) to J/(kmol.K), the enthalpy of vaporization from
        ''' kJ/kg to J/kmol and the solid density from kg/m3 to kmol/m3.</item>
        ''' <item>A record without equations (Cheméo, for example) only changes its mark.</item>
        ''' </list>
        ''' Returns False and leaves the compound unchanged when it has another origin with equations, or an equation form
        ''' that can't be rescaled.
        ''' </summary>
        Public Function ConvertToUserOrigin(cp As ICompoundConstantProperties) As Boolean

            Dim origin = If(cp.OriginalDB, "")
            Dim mw = cp.Molar_Weight
            ' the equations to convert: the key of their block and the factor of their result
            Dim plan As New List(Of Tuple(Of String, Double))

            Select Case origin
                Case "ChemSep", "KDB"
                    If Not cp.IsIon AndAlso Not cp.IsSalt Then plan.Add(Tuple.Create("LiquidDensity", mw))
                Case "ChEDL Thermo"
                    plan.Add(Tuple.Create("IdealGasHeatCapacity", 1000.0 * mw))
                    plan.Add(Tuple.Create("LiquidHeatCapacity", 1000.0 * mw))
                    plan.Add(Tuple.Create("SolidHeatCapacity", 1000.0 * mw))
                    plan.Add(Tuple.Create("EnthalpyOfVaporization", 1000.0 * mw))
                    plan.Add(Tuple.Create("SolidDensity", 1.0 / mw))
                Case "", "User"
                Case Else
                    ' another origin can be marked as User only when the compound doesn't have any equation
                    For Each blk In CompoundPropertyDescriptors.Blocks
                        If Not CompoundEquationCatalog.IsNotDefined(blk.Equation(cp)) Then Return False
                    Next
            End Select

            ' the new coefficients of every block first, so that a block that can't be converted leaves the compound as it was
            Dim changes As New List(Of Tuple(Of TemperatureDependentBlock, String, Double()))
            For Each step1 In plan
                Dim blk = CompoundPropertyDescriptors.BlockByKey(step1.Item1)
                If blk Is Nothing Then Continue For
                Dim c = blk.Coefficients(cp).ToArray()
                Dim eq = If(blk.Equation(cp), "").Trim()
                If CompoundEquationCatalog.IsNotDefined(eq) Then Continue For
                If Not ScaleResult(eq, c, step1.Item2) Then Return False
                changes.Add(Tuple.Create(blk, eq, c))
            Next

            For Each ch In changes
                SetMember(cp, ch.Item1.EquationKey, ch.Item2)
                For i = 0 To Math.Min(ch.Item1.CoefficientKeys.Length, ch.Item3.Length) - 1
                    SetMember(cp, ch.Item1.CoefficientKeys(i), ch.Item3(i))
                Next
            Next

            cp.OriginalDB = "User"
            cp.CurrentDB = "User"
            Return True

        End Function

        Private Sub SetMember(cp As ICompoundConstantProperties, name As String, value As Object)
            Dim pi = cp.GetType().GetProperty(name)
            If pi IsNot Nothing AndAlso pi.CanWrite Then
                pi.SetValue(cp, value)
                Return
            End If
            Dim fi = cp.GetType().GetField(name)
            If fi IsNot Nothing Then fi.SetValue(cp, value)
        End Sub

        ''' <summary>
        ''' Multiplies the result of a numbered equation by k, by changing its five coefficients. Returns False for an
        ''' expression and for a form that can't be rescaled.
        ''' </summary>
        Public Function ScaleResult(eq As String, c As Double(), k As Double) As Boolean

            If k <= 0.0 OrElse Double.IsNaN(k) OrElse Double.IsInfinity(k) OrElse c Is Nothing OrElse c.Length < 5 Then Return False

            Dim eqno As Integer
            ' a user-written expression can carry its own units ("... where T in K and rho in ..."), so it
            ' can't be rescaled by wrapping it
            If Not Integer.TryParse(eq, eqno) Then Return False

            Dim lnk = Math.Log(k)
            Select Case eqno
                Case 1, 2, 3, 4, 5, 6, 100, 104, 116
                    ' linear in every coefficient
                    For i = 0 To 4
                        c(i) *= k
                    Next
                Case 102, 105, 106, 211
                    ' A multiplies the whole expression
                    c(0) *= k
                Case 103
                    ' A + B exp(...)
                    c(0) *= k
                    c(1) *= k
                Case 10, 11, 12, 13, 14, 15, 101, 115, 207
                    ' exp(A + ...)
                    c(0) += lnk
                Case 119
                    ' exp(A/T + B + ...)
                    c(1) += lnk
                Case 208, 210
                    ' 10^(A + ...)
                    c(0) += Math.Log10(k)
                Case 16
                    ' A + exp(B/T + C + ...)
                    c(0) *= k
                    c(2) += lnk
                Case 17
                    ' A + exp(B + C T + ...)
                    c(0) *= k
                    c(1) += lnk
                Case Else
                    Return False
            End Select
            Return True

        End Function

    End Module

End Namespace
