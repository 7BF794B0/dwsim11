'    Properties and reports of the yield reactor
'    This file is part of DWSIM, distributed under the GNU GPL v3 or later.

Option Strict On

Imports DWSIM.Interfaces.Enums
Imports DWSIM.Localization
Imports DWSIM.SharedClasses.SystemsOfUnits
Imports OxyPlot
Imports OxyPlot.Axes
Imports OxyPlot.Series

Namespace Reactors

    Partial Public Class Reactor_Yield

        ' The property IDs are stable keys for scripts, specifications and spreadsheets.
        Private Const BasisSuffix As String = ": Yield Basis"
        Private Const YieldSuffix As String = ": Specified Yield"
        Private Const NormalizedSuffix As String = ": Normalized Mass Yield"
        Private Const FlowSuffix As String = ": Product Mass Flow"
        Private Const ConversionSuffix As String = ": Conversion"

        Private Function CompoundNames() As IEnumerable(Of String)
            If FlowSheet IsNot Nothing Then Return FlowSheet.SelectedCompounds.Keys
            Return Yields.Keys.Union(ProductMassFlows.Keys)
        End Function

        Public Overrides Function GetProperties(proptype As PropertyType) As String()
            Dim properties As New List(Of String)(MyBase.GetProperties(proptype))
            Dim readResults = proptype = PropertyType.ALL OrElse proptype = PropertyType.RO
            properties.AddRange({"Calculation Mode", "Pressure Drop", "Outlet Temperature"})
            If readResults Then properties.AddRange({"Temperature Difference", "Heat Duty", "Non-inert Feed Mass Flow",
                                                     "Total Mass Yield", "Normalization Factor"})
            For Each compound In CompoundNames()
                properties.Add(compound & BasisSuffix)
                If GetYield(compound).Basis <> YieldBasis.Inert Then
                    properties.Add(compound & YieldSuffix)
                    If readResults Then properties.Add(compound & NormalizedSuffix)
                End If
                If readResults Then
                    properties.Add(compound & FlowSuffix)
                    If ComponentConversions.ContainsKey(compound) Then properties.Add(compound & ConversionSuffix)
                End If
            Next
            Return properties.ToArray()
        End Function

        Public Overrides Function GetDefaultProperties() As String()
            Return {"Non-inert Feed Mass Flow", "Normalization Factor", "Pressure Drop", "Outlet Temperature", "Heat Duty"}
        End Function

        Private Function CompoundFor(prop As String, suffix As String) As String
            If Not prop.EndsWith(suffix, StringComparison.Ordinal) Then Return Nothing
            Dim compound = prop.Substring(0, prop.Length - suffix.Length)
            If FlowSheet IsNot Nothing Then Return If(FlowSheet.SelectedCompounds.ContainsKey(compound), compound, Nothing)
            Return If(Yields.ContainsKey(compound) OrElse ProductMassFlows.ContainsKey(compound), compound, Nothing)
        End Function

        Public Overrides Function GetPropertyUnit(prop As String, Optional su As IUnitsOfMeasure = Nothing) As String
            If su Is Nothing Then su = New SI()
            Select Case prop
                Case "Pressure Drop" : Return su.deltaP
                Case "Outlet Temperature" : Return su.temperature
                Case "Temperature Difference" : Return su.deltaT
                Case "Heat Duty" : Return su.heatflow
                Case "Non-inert Feed Mass Flow" : Return su.massflow
                Case "Total Mass Yield" : Return "kg/kg"
                Case "Normalization Factor", "Calculation Mode" : Return ""
            End Select
            Dim compound = CompoundFor(prop, YieldSuffix)
            If compound IsNot Nothing Then Return GetYield(compound).Unit
            If CompoundFor(prop, BasisSuffix) IsNot Nothing Then Return ""
            If CompoundFor(prop, NormalizedSuffix) IsNot Nothing Then Return "kg/kg"
            If CompoundFor(prop, FlowSuffix) IsNot Nothing Then Return su.massflow
            If CompoundFor(prop, ConversionSuffix) IsNot Nothing Then Return "%"
            Return MyBase.GetPropertyUnit(prop, su)
        End Function

        Public Overrides Function GetPropertyValue(prop As String, Optional su As IUnitsOfMeasure = Nothing) As Object
            If su Is Nothing Then su = New SI()
            Select Case prop
                Case "Calculation Mode" : Return ReactorOperationMode.ToString()
                Case "Pressure Drop" : Return Converter.ConvertFromSI(su.deltaP, DeltaP.GetValueOrDefault())
                Case "Outlet Temperature" : Return Converter.ConvertFromSI(su.temperature, OutletTemperature)
                Case "Temperature Difference" : Return Converter.ConvertFromSI(su.deltaT, DeltaT.GetValueOrDefault())
                Case "Heat Duty" : Return Converter.ConvertFromSI(su.heatflow, DeltaQ.GetValueOrDefault())
                Case "Non-inert Feed Mass Flow" : Return Converter.ConvertFromSI(su.massflow, NonInertFeedMassFlow)
                Case "Total Mass Yield" : Return TotalMassYield
                Case "Normalization Factor" : Return NormalizationFactor
            End Select
            Dim compound = CompoundFor(prop, BasisSuffix)
            If compound IsNot Nothing Then Return GetYield(compound).Basis.ToString()
            compound = CompoundFor(prop, YieldSuffix)
            If compound IsNot Nothing Then Return GetYield(compound).Value
            Dim value As Double
            compound = CompoundFor(prop, NormalizedSuffix)
            If compound IsNot Nothing AndAlso NormalizedMassYields.TryGetValue(compound, value) Then Return value
            compound = CompoundFor(prop, FlowSuffix)
            If compound IsNot Nothing AndAlso ProductMassFlows.TryGetValue(compound, value) Then Return Converter.ConvertFromSI(su.massflow, value)
            compound = CompoundFor(prop, ConversionSuffix)
            If compound IsNot Nothing AndAlso ComponentConversions.TryGetValue(compound, value) Then Return 100 * value
            Return MyBase.GetPropertyValue(prop, su)
        End Function

        ''' <summary>Switching between mass and molar units preserves the product distribution.</summary>
        Public Sub ChangeYieldBasis(compound As String, basis As YieldBasis)
            Dim spec = GetYield(compound)
            If basis = spec.Basis Then Return
            Dim value = 0.0
            If spec.Basis <> YieldBasis.Inert AndAlso basis <> YieldBasis.Inert Then
                Dim mw = FlowSheet.SelectedCompounds(compound).Molar_Weight
                If Not Finite(mw) OrElse mw <= 0.0 Then Throw New ArgumentException(L10n.T("Compound '{0}' needs a positive molecular weight.", compound))
                value = If(basis = YieldBasis.Mass, spec.Value * mw, spec.Value / mw)
            End If
            SetYield(compound, value, basis)
        End Sub

        Public Overrides Function SetPropertyValue(prop As String, propval As Object, Optional su As IUnitsOfMeasure = Nothing) As Boolean
            If su Is Nothing Then su = New SI()
            Select Case prop
                Case "Calculation Mode"
                    Dim mode = Convert.ToString(propval).Trim()
                    If String.Equals(mode, "Specified Heat Duty", StringComparison.OrdinalIgnoreCase) Then
                        ReactorOperationMode = OperationMode.NonIsothermalNonAdiabatic
                        Return True
                    ElseIf String.Equals(mode, "Define Outlet Temperature", StringComparison.OrdinalIgnoreCase) Then
                        ReactorOperationMode = OperationMode.OutletTemperature
                        Return True
                    End If
                    Dim previous = ReactorOperationMode
                    SetNamedPropertyValue(prop, propval)
                    If ReactorOperationMode < OperationMode.Isothermic OrElse ReactorOperationMode > OperationMode.NonIsothermalNonAdiabatic Then
                        ReactorOperationMode = previous
                        Throw New ArgumentException(L10n.T("Select a valid reactor calculation mode."))
                    End If
                    Return True
                Case "Pressure Drop"
                    DeltaP = Converter.ConvertToSI(su.deltaP, Convert.ToDouble(propval))
                    Return True
                Case "Outlet Temperature"
                    OutletTemperature = Converter.ConvertToSI(su.temperature, Convert.ToDouble(propval))
                    Return True
            End Select
            Dim compound = CompoundFor(prop, BasisSuffix)
            If compound IsNot Nothing Then
                Dim basis As YieldBasis
                If Not [Enum].TryParse(Convert.ToString(propval), True, basis) OrElse Not [Enum].IsDefined(GetType(YieldBasis), basis) Then
                    Throw New ArgumentException(L10n.T("Select a mass or molar yield, or mark '{0}' as inert.", compound))
                End If
                ChangeYieldBasis(compound, basis)
                Return True
            End If
            compound = CompoundFor(prop, YieldSuffix)
            If compound IsNot Nothing Then
                SetYield(compound, Convert.ToDouble(propval), GetYield(compound).Basis)
                Return True
            End If
            Return MyBase.SetPropertyValue(prop, propval, su)
        End Function

        Public Overrides Function GetPropertyDescription(prop As String) As String
            Select Case prop
                Case "Normalization Factor" : Return L10n.T("Multiplier applied to all specified yields after conversion to kg/kg.")
                Case "Total Mass Yield" : Return L10n.T("Sum of the specified yields in kg/kg before normalization.")
                Case "Non-inert Feed Mass Flow" : Return L10n.T("Feed mass flow available for redistribution after excluding inerts.")
            End Select
            If prop.EndsWith(YieldSuffix, StringComparison.Ordinal) Then Return L10n.T("Product mass or amount per kilogram of non-inert feed.")
            If prop.EndsWith(NormalizedSuffix, StringComparison.Ordinal) Then Return L10n.T("Product mass per kilogram of non-inert feed after normalization.")
            Return MyBase.GetPropertyDescription(prop)
        End Function

        Public Overrides Function GetChartModelNames() As List(Of String)
            Return New List(Of String) From {"Product Mass Flows"}
        End Function

        ''' <summary>Tab-separated yields and flows for spreadsheets, one row per compound.</summary>
        Public Function GetYieldTable(su As IUnitsOfMeasure, ci As Globalization.CultureInfo) As String
            If ProductMassFlows.Count = 0 OrElse GraphicObject Is Nothing Then Return ""
            Dim feed = GetInletMaterialStream(0)
            If feed Is Nothing Then Return ""
            Dim table As New Text.StringBuilder()
            table.AppendLine(String.Join(vbTab, {L10n.T("Compound"), L10n.T("Specified Yield"), L10n.T("Basis"),
                L10n.T("Normalized mass yield (kg/kg)"), L10n.T("Feed mass flow ({0})", su.massflow),
                L10n.T("Product mass flow ({0})", su.massflow)}))
            Dim formatFlow As Func(Of Double, String) =
                Function(mass) Converter.ConvertFromSI(su.massflow, mass).ToString("G12", ci)
            For Each pair In ProductMassFlows
                If Not feed.Phases(0).Compounds.ContainsKey(pair.Key) Then Return ""
                Dim spec = GetYield(pair.Key)
                Dim inert = spec.Basis = YieldBasis.Inert
                Dim normalized As Double
                Dim hasYield = NormalizedMassYields.TryGetValue(pair.Key, normalized)
                table.AppendLine(String.Join(vbTab, {pair.Key, If(inert, "", spec.Value.ToString("G12", ci)),
                    If(inert, L10n.T("Inert"), spec.Unit), If(hasYield, normalized.ToString("G12", ci), ""),
                    formatFlow(feed.Phases(0).Compounds(pair.Key).MassFlow.GetValueOrDefault()), formatFlow(pair.Value)}))
            Next
            Return table.ToString()
        End Function

        Public Overrides Function GetChartModel(name As String) As Object
            If name <> "Product Mass Flows" OrElse ProductMassFlows.Count = 0 OrElse GraphicObject Is Nothing Then Return Nothing
            Dim feed = GetInletMaterialStream(0)
            If feed Is Nothing Then Return Nothing
            Dim unit = FlowSheet.FlowsheetOptions.SelectedUnitSystem.massflow
            Dim model As New PlotModel With {.Title = GraphicObject.Tag, .Subtitle = L10n.T("Product Mass Flows"),
                .TitleFontSize = 12, .SubtitleFontSize = 11, .LegendFontSize = 10, .LegendPlacement = LegendPlacement.Outside,
                .LegendOrientation = LegendOrientation.Horizontal, .LegendPosition = LegendPosition.BottomCenter}
            Dim compounds As New CategoryAxis With {.Position = AxisPosition.Left, .StartPosition = 1, .EndPosition = 0, .FontSize = 10}
            Dim inlet As New BarSeries With {.Title = L10n.T("Feed"), .FillColor = OxyColor.FromRgb(25, 122, 161)}
            Dim outlet As New BarSeries With {.Title = L10n.T("Product"), .FillColor = OxyColor.FromRgb(222, 130, 42)}
            For Each pair In ProductMassFlows
                If Not feed.Phases(0).Compounds.ContainsKey(pair.Key) Then Return Nothing
                Dim mass = feed.Phases(0).Compounds(pair.Key).MassFlow.GetValueOrDefault()
                If mass = 0.0 AndAlso pair.Value = 0.0 Then Continue For
                compounds.Labels.Add(pair.Key)
                inlet.Items.Add(New BarItem(Converter.ConvertFromSI(unit, mass)))
                outlet.Items.Add(New BarItem(Converter.ConvertFromSI(unit, pair.Value)))
            Next
            model.Axes.Add(compounds)
            model.Axes.Add(New LinearAxis With {.Title = L10n.T("Mass flow ({0})", unit), .Position = AxisPosition.Bottom,
                .Minimum = 0, .FontSize = 10, .AxisTitleDistance = 8, .MajorGridlineStyle = LineStyle.Dot})
            model.Series.Add(inlet)
            model.Series.Add(outlet)
            Return model
        End Function

        Private Function ReportRows(su As IUnitsOfMeasure, ci As Globalization.CultureInfo, nf As String) As List(Of Tuple(Of ReportItemType, String()))
            Dim rows As New List(Of Tuple(Of ReportItemType, String()))
            Dim heading As Action(Of String) = Sub(label) rows.Add(Tuple.Create(ReportItemType.Label, {label}))
            Dim add As Action(Of String, String, String) =
                Sub(label, value, unit) rows.Add(Tuple.Create(ReportItemType.TripleColumn, {label, value, unit}))
            Dim addProperty As Action(Of String, String) =
                Sub(label, id) add(label, CDbl(GetPropertyValue(id, su)).ToString(nf, ci), GetPropertyUnit(id, su))
            heading(L10n.T("Yield Reactor (RYield) {0}", GraphicObject?.Tag))
            Dim mode As String
            Select Case ReactorOperationMode
                Case OperationMode.Isothermic : mode = L10n.T("Isothermic")
                Case OperationMode.Adiabatic : mode = L10n.T("Adiabatic")
                Case OperationMode.OutletTemperature : mode = L10n.T("Define Outlet Temperature")
                Case Else : mode = L10n.T("Specified Heat Duty")
            End Select
            rows.Add(Tuple.Create(ReportItemType.DoubleColumn, {L10n.T("Calculation Mode"), mode}))
            addProperty(L10n.T("Pressure Drop"), "Pressure Drop")
            addProperty(L10n.T("Outlet Temperature"), "Outlet Temperature")
            addProperty(L10n.T("Temperature Difference"), "Temperature Difference")
            addProperty(L10n.T("Heat Duty"), "Heat Duty")
            addProperty(L10n.T("Non-inert Feed Mass Flow"), "Non-inert Feed Mass Flow")
            addProperty(L10n.T("Normalization Factor"), "Normalization Factor")
            heading(L10n.T("Specified Product Yields"))
            For Each compound In CompoundNames()
                Dim spec = GetYield(compound)
                add(compound, If(spec.Basis = YieldBasis.Inert, L10n.T("Inert"), spec.Value.ToString("G8", ci)), spec.Unit)
            Next
            heading(L10n.T("Normalized Mass Yields"))
            For Each item In NormalizedMassYields
                add(item.Key, item.Value.ToString("G8", ci), "kg/kg")
            Next
            heading(L10n.T("Product Mass Flows"))
            For Each item In ProductMassFlows
                add(item.Key, Converter.ConvertFromSI(su.massflow, item.Value).ToString(nf, ci), su.massflow)
            Next
            If ElementErrors.Count > 0 Then
                heading(L10n.T("Element Balance Errors"))
                For Each item In ElementErrors
                    add(item.Key, (100 * item.Value).ToString("G5", ci), "%")
                Next
            ElseIf Not ElementBalanceAvailable AndAlso ProductMassFlows.Count > 0 Then
                rows.Add(Tuple.Create(ReportItemType.Description, {L10n.T("Element data are incomplete. The element balance could not be checked.")}))
            End If
            Return rows
        End Function

        Public Overrides Function GetStructuredReport() As List(Of Tuple(Of ReportItemType, String()))
            Return ReportRows(FlowSheet.FlowsheetOptions.SelectedUnitSystem, Globalization.CultureInfo.CurrentCulture, FlowSheet.FlowsheetOptions.NumberFormat)
        End Function

        Public Overrides Function GetReport(su As IUnitsOfMeasure, ci As Globalization.CultureInfo, numberformat As String) As String
            Dim report As New Text.StringBuilder()
            For Each row In ReportRows(su, ci, numberformat)
                report.AppendLine(String.Join(vbTab, row.Item2).TrimEnd())
            Next
            Return report.ToString()
        End Function
    End Class
End Namespace
