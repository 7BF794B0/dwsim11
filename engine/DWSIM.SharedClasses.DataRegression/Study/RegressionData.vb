Imports DWSIM.Interfaces
Imports DWSIM.SharedClasses.DataRegression.Engine
Imports DWSIM.SharedClasses.DataRegression.Models
Imports DWSIM.Thermodynamics.PropertyPackages

Namespace Global.DWSIM.SharedClasses.DataRegression.Study

    ''' <summary>A column of the experimental data of a case.</summary>
    Public Enum DataColumn
        T = 0
        P = 1
        X1 = 2
        X2 = 3
        Y1 = 4
        TL = 5
        TS = 6
    End Enum

    Public Enum DataIssueKind
        ''' <summary>A mole fraction is below 0 or above 1.</summary>
        FractionOutOfRange = 0
        ''' <summary>A value that the data type needs is empty.</summary>
        MissingValue = 1
        ''' <summary>The point repeats an earlier one.</summary>
        Duplicate = 2
        ''' <summary>A temperature or a pressure is zero or negative.</summary>
        NotPositive = 3
        ''' <summary>There are fewer points in use than parameters to fit.</summary>
        TooFewPoints = 4
        ''' <summary>The value that the data keeps constant (P of Txy, T of Pxy) is missing in the first row.</summary>
        ConstantMissing = 5
        ''' <summary>The two liquids of an LLE point have the same composition.</summary>
        SamePhases = 6
        ''' <summary>The table doesn't have any point in use.</summary>
        NoPoints = 7
    End Enum

    Public Class DataIssue
        Public Property Kind As DataIssueKind
        ''' <summary>The index of the row, or -1 for the whole table.</summary>
        Public Property Row As Integer = -1
        Public Property Column As DataColumn
        ''' <summary>True for an error that stops the regression, False for a warning.</summary>
        Public Property IsError As Boolean
        Public Property Value As Double
        ''' <summary>For a duplicate, the earlier row it repeats.</summary>
        Public Property OtherRow As Integer = -1
    End Class

    ''' <summary>The result of a thermodynamic consistency test of VLE data.</summary>
    Public Class ConsistencyResult
        Public Property Applicable As Boolean
        ''' <summary>The area deviation D of the Herington test, in percent.</summary>
        Public Property D As Double
        ''' <summary>The temperature term J of the Herington test (isobaric data), in percent; 0 for isothermal data.</summary>
        Public Property J As Double
        Public Property Passed As Boolean
        Public Property Points As Integer
        ''' <summary>The mole fractions and ln(γ1/γ2) of the points used, sorted by x1, for a chart.</summary>
        Public Property X As Double() = New Double() {}
        Public Property LnGammaRatio As Double() = New Double() {}
    End Class

    ''' <summary>The columns of the data types, the checks of the data and the consistency test.</summary>
    Public Module RegressionData

        Public Function IsVLE(dt As DataType) As Boolean
            Return dt = DataType.Txy OrElse dt = DataType.Pxy OrElse dt = DataType.TPxy
        End Function

        Public Function IsLLE(dt As DataType) As Boolean
            Return dt = DataType.Txx OrElse dt = DataType.Pxx OrElse dt = DataType.TPxx
        End Function

        Public Function IsSolid(dt As DataType) As Boolean
            Return dt = DataType.TTxSE OrElse dt = DataType.TTxSS
        End Function

        ''' <summary>The columns that a data type uses, in the order of the table.</summary>
        Public Function Columns(dt As DataType) As List(Of DataColumn)
            Select Case dt
                Case DataType.Txy, DataType.Pxy, DataType.TPxy
                    Return New List(Of DataColumn) From {DataColumn.T, DataColumn.P, DataColumn.X1, DataColumn.Y1}
                Case DataType.Txx, DataType.Pxx, DataType.TPxx
                    Return New List(Of DataColumn) From {DataColumn.T, DataColumn.P, DataColumn.X1, DataColumn.X2}
                Case Else
                    Return New List(Of DataColumn) From {DataColumn.X1, DataColumn.TL, DataColumn.TS, DataColumn.P}
            End Select
        End Function

        ''' <summary>The column that the data keeps constant and only needs in the first row, or Nothing.</summary>
        Public Function ConstantColumn(dt As DataType) As DataColumn?
            Select Case dt
                Case DataType.Txy, DataType.Txx, DataType.TTxSE, DataType.TTxSS
                    Return DataColumn.P
                Case DataType.Pxy, DataType.Pxx
                    Return DataColumn.T
            End Select
            Return Nothing
        End Function

        Public Function ListFor(c As RegressionCase, col As DataColumn) As ArrayList
            Select Case col
                Case DataColumn.T : Return c.tp
                Case DataColumn.P : Return c.pp
                Case DataColumn.X1 : Return c.x1p
                Case DataColumn.X2 : Return c.x2p
                Case DataColumn.Y1 : Return c.yp
                Case DataColumn.TL : Return c.tl
                Case Else : Return c.ts
            End Select
        End Function

        ''' <summary>The value of a cell in the units of the data, or NaN when it is empty (an old file keeps 0 for empty).</summary>
        Public Function Value(c As RegressionCase, col As DataColumn, row As Integer) As Double
            Dim list = ListFor(c, col)
            If list Is Nothing OrElse row >= list.Count OrElse list(row) Is Nothing Then Return Double.NaN
            Dim v As Double
            Try
                v = Convert.ToDouble(list(row), Globalization.CultureInfo.InvariantCulture)
            Catch
                Return Double.NaN
            End Try
            Return v
        End Function

        ''' <summary>True when a cell of a column that the data type needs at this row is empty.</summary>
        Private Function Needed(dt As DataType, col As DataColumn, row As Integer, c As RegressionCase) As Boolean
            Dim constant = ConstantColumn(dt)
            If constant.HasValue AndAlso constant.Value = col Then Return row = 0
            Select Case col
                Case DataColumn.TL : Return c.useTLdata
                Case DataColumn.TS : Return c.useTSdata
            End Select
            Return True
        End Function

        ''' <summary>Checks the data of a case: values out of range, missing values, repeated points and the number of points.</summary>
        Public Function Check(c As RegressionCase, parameterCount As Integer) As List(Of DataIssue)
            Dim issues As New List(Of DataIssue)
            Dim cols = Columns(c.datatype)
            Dim n = c.x1p.Count
            Dim used = 0
            Dim seen As New Dictionary(Of String, Integer)
            For i = 0 To n - 1
                If i < c.checkp.Count AndAlso Not CBool(c.checkp(i)) Then Continue For
                used += 1
                Dim key As New Text.StringBuilder()
                For Each col In cols
                    Dim v = Value(c, col, i)
                    'an old file keeps 0 in an empty cell: 0 is empty for a pressure, and for a temperature in K or R
                    Dim absoluteT = c.tunit = "K" OrElse c.tunit = "R"
                    Dim empty = Double.IsNaN(v) OrElse (v = 0.0 AndAlso (col = DataColumn.P OrElse (absoluteT AndAlso (col = DataColumn.T OrElse col = DataColumn.TL OrElse col = DataColumn.TS))))
                    If empty Then
                        If Needed(c.datatype, col, i, c) Then
                            Dim constant = ConstantColumn(c.datatype)
                            Dim kind = If(constant.HasValue AndAlso constant.Value = col, DataIssueKind.ConstantMissing, DataIssueKind.MissingValue)
                            issues.Add(New DataIssue With {.Kind = kind, .Row = i, .Column = col, .IsError = True})
                        End If
                    ElseIf col = DataColumn.X1 OrElse col = DataColumn.X2 OrElse col = DataColumn.Y1 Then
                        If v < 0 OrElse v > 1 Then issues.Add(New DataIssue With {.Kind = DataIssueKind.FractionOutOfRange, .Row = i, .Column = col, .IsError = True, .Value = v})
                    ElseIf v < 0 AndAlso (col = DataColumn.P OrElse c.tunit = "K" OrElse c.tunit = "R") Then
                        issues.Add(New DataIssue With {.Kind = DataIssueKind.NotPositive, .Row = i, .Column = col, .IsError = True, .Value = v})
                    End If
                    key.Append(If(Double.IsNaN(v), "", v.ToString("R", Globalization.CultureInfo.InvariantCulture))).Append("|"c)
                Next
                If IsLLE(c.datatype) Then
                    Dim a = Value(c, DataColumn.X1, i), b = Value(c, DataColumn.X2, i)
                    If Not Double.IsNaN(a) AndAlso Not Double.IsNaN(b) AndAlso Math.Abs(a - b) < 0.000001 Then
                        issues.Add(New DataIssue With {.Kind = DataIssueKind.SamePhases, .Row = i, .Column = DataColumn.X2, .IsError = True})
                    End If
                End If
                Dim k = key.ToString()
                If seen.ContainsKey(k) Then
                    issues.Add(New DataIssue With {.Kind = DataIssueKind.Duplicate, .Row = i, .OtherRow = seen(k)})
                Else
                    seen(k) = i
                End If
            Next
            If used = 0 Then
                issues.Add(New DataIssue With {.Kind = DataIssueKind.NoPoints, .IsError = True})
            ElseIf used < parameterCount Then
                issues.Add(New DataIssue With {.Kind = DataIssueKind.TooFewPoints, .Value = used})
            End If
            Return issues
        End Function

        ''' <summary>
        ''' The Herington area test of isobaric (Txy) or isothermal (Pxy) VLE data, with an ideal vapor and the vapor
        ''' pressures of the compounds: D is the net area of ln(γ1/γ2) against x1 over its total area, in percent. Isobaric
        ''' data pass when D - J is below 10, where J = 150 (Tmax - Tmin) / Tmin; isothermal data pass when D is below 10.
        ''' The data rarely cover x1 from 0 to 1, so the test is a guide, not a proof.
        ''' </summary>
        Public Function Herington(c As RegressionCase, compounds As IDictionary(Of String, ICompoundConstantProperties)) As ConsistencyResult
            Dim r As New ConsistencyResult
            If c.datatype <> DataType.Txy AndAlso c.datatype <> DataType.Pxy Then Return r
            If compounds Is Nothing OrElse Not compounds.ContainsKey(c.comp1) OrElse Not compounds.ContainsKey(c.comp2) Then Return r
            Dim pp As PropertyPackage = PropertyPackageFactory.Create("Raoult's Law")
            Dim c1 = compounds(c.comp1), c2 = compounds(c.comp2)
            Dim pts As New List(Of Tuple(Of Double, Double, Double))
            Dim p0 = Value(c, DataColumn.P, 0), t0 = Value(c, DataColumn.T, 0)
            For i = 0 To c.x1p.Count - 1
                If i < c.checkp.Count AndAlso Not CBool(c.checkp(i)) Then Continue For
                Dim x = Value(c, DataColumn.X1, i), y = Value(c, DataColumn.Y1, i)
                Dim tt = If(c.datatype = DataType.Txy, Value(c, DataColumn.T, i), t0)
                Dim p = If(c.datatype = DataType.Pxy, Value(c, DataColumn.P, i), p0)
                If Double.IsNaN(x) OrElse Double.IsNaN(y) OrElse Double.IsNaN(tt) OrElse Double.IsNaN(p) Then Continue For
                If x <= 0 OrElse x >= 1 OrElse y <= 0 OrElse y >= 1 Then Continue For
                Dim tk = SystemsOfUnits.Converter.ConvertToSI(c.tunit, tt)
                Dim pa = SystemsOfUnits.Converter.ConvertToSI(c.punit, p)
                Dim ps1 = pp.AUX_PVAPi(c1, tk), ps2 = pp.AUX_PVAPi(c2, tk)
                If Not (ps1 > 0 AndAlso ps2 > 0) Then Continue For
                Dim g1 = y * pa / (x * ps1), g2 = (1 - y) * pa / ((1 - x) * ps2)
                If Not (g1 > 0 AndAlso g2 > 0) Then Continue For
                pts.Add(Tuple.Create(x, Math.Log(g1 / g2), tk))
            Next
            If pts.Count < 5 Then Return r
            pts = pts.OrderBy(Function(p) p.Item1).ToList()
            Dim net = 0.0, total = 0.0
            For i = 1 To pts.Count - 1
                Dim dx = pts(i).Item1 - pts(i - 1).Item1
                Dim a = pts(i - 1).Item2, b = pts(i).Item2
                net += (a + b) / 2 * dx
                If a * b >= 0 Then
                    total += (Math.Abs(a) + Math.Abs(b)) / 2 * dx
                Else
                    'the curve crosses zero inside the interval
                    Dim xc = Math.Abs(a) / (Math.Abs(a) + Math.Abs(b)) * dx
                    total += Math.Abs(a) / 2 * xc + Math.Abs(b) / 2 * (dx - xc)
                End If
            Next
            r.Applicable = total > 0
            r.Points = pts.Count
            r.X = pts.Select(Function(p) p.Item1).ToArray()
            r.LnGammaRatio = pts.Select(Function(p) p.Item2).ToArray()
            If Not r.Applicable Then Return r
            r.D = 100 * Math.Abs(net) / total
            If c.datatype = DataType.Txy Then
                Dim tmin = pts.Min(Function(p) p.Item3), tmax = pts.Max(Function(p) p.Item3)
                r.J = 150 * (tmax - tmin) / tmin
                r.Passed = r.D - r.J < 10
            Else
                r.Passed = r.D < 10
            End If
            Return r
        End Function

    End Module

    ''' <summary>A VLE point in SI units; NaN marks a missing value.</summary>
    Public Class VlePoint
        Public Property T As Double = Double.NaN
        Public Property P As Double = Double.NaN
        Public Property X1 As Double = Double.NaN
        Public Property Y1 As Double = Double.NaN
    End Class

    ''' <summary>
    ''' Calculates the missing values of VLE points with a model and the interaction parameters of its databank: the
    ''' bubble point from a liquid composition, or the dew point from a vapor composition, at the temperature or the
    ''' pressure that the point has.
    ''' </summary>
    Public Class MissingDataCalculator

        Private ReadOnly _pp As PropertyPackage

        Public Sub New(model As String, comp1 As String, comp2 As String, compounds As IDictionary(Of String, ICompoundConstantProperties))
            Dim def = ModelRegistry.GetDefinition(model)
            If def Is Nothing Then Throw New InvalidOperationException("Unknown regression model: " & model)
            Dim engine As New RegressionEngine()
            engine.PreparePropertyPackage(New RegressionCase With {.model = model, .comp1 = comp1, .comp2 = comp2, .idealvapormodel = True}, compounds)
            _pp = engine.PropertyPackage
            _pp.FlashAlgorithm = New Thermodynamics.PropertyPackages.Auxiliary.FlashAlgorithms.NestedLoops
            Thermodynamics.ExcelAddIn.ExcelIntegrationNoAttr.AddCompounds(_pp, New Object() {comp1, comp2})
        End Sub

        ''' <summary>True when the point has what a calculation needs: a composition and a temperature or a pressure, and something to calculate.</summary>
        Public Shared Function CanComplete(p As VlePoint) As Boolean
            Dim hasComp = Not Double.IsNaN(p.X1) OrElse Not Double.IsNaN(p.Y1)
            Dim hasState = Not Double.IsNaN(p.T) OrElse Not Double.IsNaN(p.P)
            Dim missing = Double.IsNaN(p.T) OrElse Double.IsNaN(p.P) OrElse Double.IsNaN(p.X1) OrElse Double.IsNaN(p.Y1)
            Return hasComp AndAlso hasState AndAlso missing
        End Function

        ''' <summary>Returns the point with its missing values calculated. Values that the point has stay as they are.</summary>
        Public Function Complete(p As VlePoint) As VlePoint
            Dim r As New VlePoint With {.T = p.T, .P = p.P, .X1 = p.X1, .Y1 = p.Y1}
            If Not CanComplete(p) Then Return r
            Dim fromLiquid = Not Double.IsNaN(p.X1)
            Dim z1 = If(fromLiquid, p.X1, p.Y1)
            Dim z = New Double() {z1, 1 - z1}
            Dim vf = If(fromLiquid, 0.0, 1.0)
            Dim res As Object
            If Not Double.IsNaN(p.T) Then
                res = _pp.FlashBase.Flash_TV(z, p.T, vf, 0.0, _pp)
                If Double.IsNaN(r.P) Then r.P = CDbl(res(4))
            Else
                res = _pp.FlashBase.Flash_PV(z, p.P, vf, 0.0, _pp)
                If Double.IsNaN(r.T) Then r.T = CDbl(res(4))
            End If
            If fromLiquid Then
                If Double.IsNaN(r.Y1) Then r.Y1 = CDbl(res(3)(0))
            Else
                If Double.IsNaN(r.X1) Then r.X1 = CDbl(res(2)(0))
            End If
            Return r
        End Function

    End Class

    ''' <summary>
    ''' Reads the interaction parameters of a pair from the databank of a model, and writes regressed parameters into a
    ''' property package of a flowsheet, touching only that pair.
    ''' </summary>
    Public Module ParameterTransfer

        ''' <summary>True when the package is of the model, so that it can take the parameters.</summary>
        Public Function Accepts(pp As IPropertyPackage, model As String) As Boolean
            If pp Is Nothing Then Return False
            Select Case model
                Case "Peng-Robinson" : Return pp.GetType() Is GetType(PengRobinsonPropertyPackage)
                Case "Soave-Redlich-Kwong" : Return pp.GetType() Is GetType(SRKPropertyPackage)
                Case "Lee-Kesler-Plöcker" : Return TypeOf pp Is LKPPropertyPackage
                Case "PRSV2-M" : Return TypeOf pp Is PRSV2PropertyPackage
                Case "PRSV2-VL" : Return TypeOf pp Is PRSV2VLPropertyPackage
                Case "UNIQUAC" : Return TypeOf pp Is UNIQUACPropertyPackage
                Case "NRTL" : Return TypeOf pp Is NRTLPropertyPackage
                Case "Wilson" : Return TypeOf pp Is WilsonPropertyPackage
            End Select
            Return False
        End Function

        Private Function Param(p As IDictionary(Of String, Double), key As String) As Double
            Dim v As Double
            Return If(p.TryGetValue(key, v), v, 0.0)
        End Function

        ''' <summary>
        ''' Writes the parameters of the pair into the package. A temperature-dependent result also writes B and C. Returns
        ''' False when the package isn't of the model.
        ''' </summary>
        Public Function Apply(pp As IPropertyPackage, model As String, comp1 As String, comp2 As String,
                              parameters As IDictionary(Of String, Double),
                              Optional compounds As IDictionary(Of String, ICompoundConstantProperties) = Nothing) As Boolean
            If Not Accepts(pp, model) Then Return False
            Select Case model
                Case "Peng-Robinson"
                    SetKij(DirectCast(pp, PengRobinsonPropertyPackage).m_pr.InteractionParameters, comp1, comp2, Param(parameters, "kij"))
                Case "Soave-Redlich-Kwong"
                    SetKij(DirectCast(pp, SRKPropertyPackage).m_pr.InteractionParameters, comp1, comp2, Param(parameters, "kij"))
                Case "Lee-Kesler-Plöcker"
                    Dim d = DirectCast(pp, LKPPropertyPackage).m_lk.InteractionParameters
                    For Each pair In {Tuple.Create(comp1, comp2), Tuple.Create(comp2, comp1)}
                        If Not d.ContainsKey(pair.Item1) Then d(pair.Item1) = New Dictionary(Of String, Auxiliary.LKP_IPData)
                        If Not d(pair.Item1).ContainsKey(pair.Item2) Then d(pair.Item1)(pair.Item2) = New Auxiliary.LKP_IPData()
                        d(pair.Item1)(pair.Item2).kij = Param(parameters, "kij")
                    Next
                Case "PRSV2-M", "PRSV2-VL"
                    Dim d = If(model = "PRSV2-M", DirectCast(pp, PRSV2PropertyPackage).m_pr.InteractionParameters, DirectCast(pp, PRSV2VLPropertyPackage).m_pr.InteractionParameters)
                    Dim a = comp1.ToLowerInvariant(), b = comp2.ToLowerInvariant()
                    If Not d.ContainsKey(a) Then d(a) = New Dictionary(Of String, Auxiliary.PRSV2_IPData)
                    If Not d(a).ContainsKey(b) Then d(a)(b) = New Auxiliary.PRSV2_IPData()
                    d(a)(b).kij = Param(parameters, "kij")
                    d(a)(b).kji = Param(parameters, "kji")
                    If d.ContainsKey(b) AndAlso d(b).ContainsKey(a) Then
                        d(b)(a).kij = Param(parameters, "kji")
                        d(b)(a).kji = Param(parameters, "kij")
                    End If
                Case "NRTL"
                    Dim d = DirectCast(pp, NRTLPropertyPackage).m_uni.InteractionParameters
                    If Not d.ContainsKey(comp1) Then d(comp1) = New Dictionary(Of String, Auxiliary.NRTL_IPData)
                    If Not d(comp1).ContainsKey(comp2) Then d(comp1)(comp2) = New Auxiliary.NRTL_IPData()
                    With d(comp1)(comp2)
                        .A12 = Param(parameters, "A12") : .A21 = Param(parameters, "A21")
                        .B12 = Param(parameters, "B12") : .B21 = Param(parameters, "B21")
                        .C12 = Param(parameters, "C12") : .C21 = Param(parameters, "C21")
                        .alpha12 = Param(parameters, "alpha12")
                    End With
                    If d.ContainsKey(comp2) AndAlso d(comp2).ContainsKey(comp1) Then
                        With d(comp2)(comp1)
                            .A12 = Param(parameters, "A21") : .A21 = Param(parameters, "A12")
                            .B12 = Param(parameters, "B21") : .B21 = Param(parameters, "B12")
                            .C12 = Param(parameters, "C21") : .C21 = Param(parameters, "C12")
                            .alpha12 = Param(parameters, "alpha12")
                        End With
                    End If
                Case "UNIQUAC"
                    Dim d = DirectCast(pp, UNIQUACPropertyPackage).m_uni.InteractionParameters
                    If Not d.ContainsKey(comp1) Then d(comp1) = New Dictionary(Of String, Auxiliary.UNIQUAC_IPData)
                    If Not d(comp1).ContainsKey(comp2) Then d(comp1)(comp2) = New Auxiliary.UNIQUAC_IPData()
                    With d(comp1)(comp2)
                        .A12 = Param(parameters, "A12") : .A21 = Param(parameters, "A21")
                        .B12 = Param(parameters, "B12") : .B21 = Param(parameters, "B21")
                        .C12 = Param(parameters, "C12") : .C21 = Param(parameters, "C21")
                    End With
                    If d.ContainsKey(comp2) AndAlso d(comp2).ContainsKey(comp1) Then
                        With d(comp2)(comp1)
                            .A12 = Param(parameters, "A21") : .A21 = Param(parameters, "A12")
                            .B12 = Param(parameters, "B21") : .B21 = Param(parameters, "B12")
                            .C12 = Param(parameters, "C21") : .C21 = Param(parameters, "C12")
                        End With
                    End If
                Case "Wilson"
                    Dim cas1 = CasOf(pp, comp1, compounds), cas2 = CasOf(pp, comp2, compounds)
                    Dim d = DirectCast(pp, WilsonPropertyPackage).WilsonM.BIPs
                    If Not d.ContainsKey(cas1) Then d(cas1) = New Dictionary(Of String, Double())
                    d(cas1)(cas2) = New Double() {Param(parameters, "A12"), Param(parameters, "A21")}
                    If d.ContainsKey(cas2) AndAlso d(cas2).ContainsKey(cas1) Then d(cas2)(cas1) = New Double() {Param(parameters, "A21"), Param(parameters, "A12")}
            End Select
            Return True
        End Function

        Private Sub SetKij(d As Dictionary(Of String, Dictionary(Of String, Auxiliary.PR_IPData)), comp1 As String, comp2 As String, kij As Double)
            For Each pair In {Tuple.Create(comp1, comp2), Tuple.Create(comp2, comp1)}
                If pair.Item1 <> comp1 AndAlso Not (d.ContainsKey(pair.Item1) AndAlso d(pair.Item1).ContainsKey(pair.Item2)) Then Continue For
                If Not d.ContainsKey(pair.Item1) Then d(pair.Item1) = New Dictionary(Of String, Auxiliary.PR_IPData)
                If Not d(pair.Item1).ContainsKey(pair.Item2) Then d(pair.Item1)(pair.Item2) = New Auxiliary.PR_IPData()
                d(pair.Item1)(pair.Item2).kij = kij
            Next
        End Sub

        Private Function CasOf(pp As IPropertyPackage, name As String, compounds As IDictionary(Of String, ICompoundConstantProperties)) As String
            If compounds IsNot Nothing AndAlso compounds.ContainsKey(name) Then Return compounds(name).CAS_Number
            Dim fs = TryCast(pp, PropertyPackage)?.Flowsheet
            If fs IsNot Nothing AndAlso fs.SelectedCompounds.ContainsKey(name) Then Return fs.SelectedCompounds(name).CAS_Number
            Return name
        End Function

        ''' <summary>
        ''' The parameters that the databank of the model has for the pair, in the order of the parameter table of the
        ''' model, or Nothing when the databank doesn't have the pair.
        ''' </summary>
        Public Function FromDatabank(model As String, comp1 As String, comp2 As String,
                                     compounds As IDictionary(Of String, ICompoundConstantProperties)) As Double()
            Dim def = ModelRegistry.GetDefinition(model)
            If def Is Nothing Then Return Nothing
            Dim pp As PropertyPackage = PropertyPackageFactory.Create(def.PropertyPackageName)
            Select Case model
                Case "Peng-Robinson", "Soave-Redlich-Kwong"
                    Dim d = If(model = "Peng-Robinson", DirectCast(pp, PengRobinsonPropertyPackage).m_pr.InteractionParameters, DirectCast(pp, SRKPropertyPackage).m_pr.InteractionParameters)
                    If d.ContainsKey(comp1) AndAlso d(comp1).ContainsKey(comp2) Then Return {d(comp1)(comp2).kij}
                    If d.ContainsKey(comp2) AndAlso d(comp2).ContainsKey(comp1) Then Return {d(comp2)(comp1).kij}
                Case "Lee-Kesler-Plöcker"
                    Dim d = DirectCast(pp, LKPPropertyPackage).m_lk.InteractionParameters
                    If d.ContainsKey(comp1) AndAlso d(comp1).ContainsKey(comp2) Then Return {d(comp1)(comp2).kij}
                    If d.ContainsKey(comp2) AndAlso d(comp2).ContainsKey(comp1) Then Return {d(comp2)(comp1).kij}
                Case "PRSV2-M", "PRSV2-VL"
                    Dim d = If(model = "PRSV2-M", DirectCast(pp, PRSV2PropertyPackage).m_pr.InteractionParameters, DirectCast(pp, PRSV2VLPropertyPackage).m_pr.InteractionParameters)
                    Dim a = comp1.ToLowerInvariant(), b = comp2.ToLowerInvariant()
                    If d.ContainsKey(a) AndAlso d(a).ContainsKey(b) Then Return {d(a)(b).kij, d(a)(b).kji}
                    If d.ContainsKey(b) AndAlso d(b).ContainsKey(a) Then Return {d(b)(a).kji, d(b)(a).kij}
                Case "NRTL"
                    Dim d = DirectCast(pp, NRTLPropertyPackage).m_uni.InteractionParameters
                    If d.ContainsKey(comp1) AndAlso d(comp1).ContainsKey(comp2) Then
                        With d(comp1)(comp2)
                            Return {.A12, .A21, .alpha12}
                        End With
                    End If
                    If d.ContainsKey(comp2) AndAlso d(comp2).ContainsKey(comp1) Then
                        With d(comp2)(comp1)
                            Return {.A21, .A12, .alpha12}
                        End With
                    End If
                Case "UNIQUAC"
                    Dim d = DirectCast(pp, UNIQUACPropertyPackage).m_uni.InteractionParameters
                    If d.ContainsKey(comp1) AndAlso d(comp1).ContainsKey(comp2) Then Return {d(comp1)(comp2).A12, d(comp1)(comp2).A21}
                    If d.ContainsKey(comp2) AndAlso d(comp2).ContainsKey(comp1) Then Return {d(comp2)(comp1).A21, d(comp2)(comp1).A12}
                Case "Wilson"
                    If compounds Is Nothing OrElse Not compounds.ContainsKey(comp1) OrElse Not compounds.ContainsKey(comp2) Then Return Nothing
                    Dim cas1 = compounds(comp1).CAS_Number, cas2 = compounds(comp2).CAS_Number
                    Dim d = DirectCast(pp, WilsonPropertyPackage).WilsonM.BIPs
                    If d.ContainsKey(cas1) AndAlso d(cas1).ContainsKey(cas2) Then Return {d(cas1)(cas2)(0), d(cas1)(cas2)(1)}
                    If d.ContainsKey(cas2) AndAlso d(cas2).ContainsKey(cas1) Then Return {d(cas2)(cas1)(1), d(cas2)(cas1)(0)}
            End Select
            Return Nothing
        End Function

    End Module

    ''' <summary>The models that suit a data type and a pair of compounds.</summary>
    Public Module ModelAdvisor

        Public Enum Unsuitability
            None = 0
            ''' <summary>The model can't describe two liquid phases (Wilson).</summary>
            NoLiquidSplit = 1
        End Enum

        Public Function Suitability(model As String, dt As DataType) As Unsuitability
            If model = "Wilson" AndAlso RegressionData.IsLLE(dt) Then Return Unsuitability.NoLiquidSplit
            Return Unsuitability.None
        End Function

        Private ReadOnly LightGases As String() = {"1333-74-0", "7727-37-9", "124-38-9", "74-82-8", "630-08-0", "7783-06-4", "7440-37-1", "7782-44-7", "7440-59-7"}

        Private Function IsHydrocarbonOrGas(c As ICompoundConstantProperties) As Boolean
            If c Is Nothing Then Return False
            If LightGases.Contains(c.CAS_Number) Then Return True
            Dim f = If(c.Formula, "")
            If f.Length = 0 Then Return False
            Dim letters = New String(f.Where(Function(ch) Char.IsLetter(ch)).ToArray())
            Return letters.Replace("C", "").Replace("H", "").Length = 0
        End Function

        ''' <summary>
        ''' Up to three models, best first: activity models for low-pressure VLE of polar compounds, LLE and SLE; cubic
        ''' equations of state for hydrocarbons, gases and pressures above 10 bar; Lee-Kesler-Plöcker when a light gas meets
        ''' a heavier compound.
        ''' </summary>
        Public Function Recommend(dt As DataType, comp1 As ICompoundConstantProperties, comp2 As ICompoundConstantProperties, maxPressurePa As Double) As List(Of String)
            If RegressionData.IsLLE(dt) Then Return New List(Of String) From {"NRTL", "UNIQUAC"}
            If RegressionData.IsSolid(dt) Then Return New List(Of String) From {"NRTL", "UNIQUAC", "Wilson"}
            Dim nonPolar = IsHydrocarbonOrGas(comp1) AndAlso IsHydrocarbonOrGas(comp2)
            Dim light = (comp1 IsNot Nothing AndAlso LightGases.Contains(comp1.CAS_Number)) Xor (comp2 IsNot Nothing AndAlso LightGases.Contains(comp2.CAS_Number))
            Dim highP = maxPressurePa > 1000000.0
            If nonPolar OrElse highP Then
                Dim l As New List(Of String) From {"Peng-Robinson", "Soave-Redlich-Kwong"}
                If light Then l.Insert(0, "Lee-Kesler-Plöcker") Else l.Add("PRSV2-VL")
                Return l
            End If
            Return New List(Of String) From {"NRTL", "UNIQUAC", "Wilson"}
        End Function

    End Module

End Namespace
