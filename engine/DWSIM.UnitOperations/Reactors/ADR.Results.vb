'    Profiles and reports of the axial dispersion reactor
'    This file is part of DWSIM, distributed under the GNU GPL v3 or later.

Option Strict On

Imports DWSIM.Interfaces.Enums
Imports DWSIM.Localization
Imports DWSIM.SharedClasses.SystemsOfUnits
Imports OxyPlot
Imports OxyPlot.Axes
Imports OxyPlot.Series

Namespace Reactors

    Partial Public Class Reactor_ADR

        ' The common serializer handles scalar properties and dictionaries, but
        ' not the nested tuples used by the tubular reactor profile API.
        Public Overrides Function SaveData() As List(Of XElement)
            Dim data = MyBase.SaveData()
            Dim profileData As New XElement("AxialProfile")
            For Each point In Profile
                Dim node As New XElement("Node", New XAttribute("Position", point.Item1),
                                        New XAttribute("Temperature", point.Item2), New XAttribute("Pressure", point.Item3))
                For Each item In point.Item4
                    node.Add(New XElement("Compound", New XAttribute("Name", item.Compound),
                        New XAttribute("MolarFlow", item.MolarFlow), New XAttribute("MassFlow", item.MassFlow),
                        New XAttribute("MolarFraction", item.MolarFraction), New XAttribute("MassFraction", item.MassFraction),
                        New XAttribute("MolarConcentration", item.MolarConcentration), New XAttribute("MassConcentration", item.MassConcentration)))
                Next
                profileData.Add(node)
            Next
            data.Add(profileData)
            Return data
        End Function

        Public Overrides Function LoadData(data As List(Of XElement)) As Boolean
            Conversions.Clear()
            ComponentConversions.Clear()
            ReactionExtents.Clear()
            Profile.Clear()
            If Not MyBase.LoadData(data) Then Return False
            For Each node In data.Where(Function(e) e.Name = "AxialProfile").Elements("Node")
                Dim items As New List(Of ProfileItem)
                For Each c In node.Elements("Compound")
                    items.Add(New ProfileItem With {
                        .Compound = CStr(c.Attribute("Name")), .MolarFlow = CDbl(c.Attribute("MolarFlow")),
                        .MassFlow = CDbl(c.Attribute("MassFlow")), .MolarFraction = CDbl(c.Attribute("MolarFraction")),
                        .MassFraction = CDbl(c.Attribute("MassFraction")), .MolarConcentration = CDbl(c.Attribute("MolarConcentration")),
                        .MassConcentration = CDbl(c.Attribute("MassConcentration"))})
                Next
                Profile.Add(Tuple.Create(CDbl(node.Attribute("Position")), CDbl(node.Attribute("Temperature")),
                                         CDbl(node.Attribute("Pressure")), items))
            Next
            Return True
        End Function

        Public Overrides Function GetChartModelNames() As List(Of String)
            Return New List(Of String) From {"Concentration Profile", "Molar Flow Profile", "Temperature Profile", "Pressure Profile"}
        End Function

        ''' <summary>Tab-separated profiles in flowsheet units, one row per axial position.</summary>
        Public Function GetProfileTable(su As IUnitsOfMeasure, ci As Globalization.CultureInfo) As String
            If Profile.Count = 0 Then Return ""
            Dim table As New Text.StringBuilder()
            Dim headers As New List(Of String) From {
                L10n.T("Axial position ({0})", su.distance), L10n.T("Temperature ({0})", su.temperature),
                L10n.T("Pressure ({0})", su.pressure)}
            For Each c In Profile(0).Item4
                headers.Add(L10n.T("{0} molar concentration ({1})", c.Compound, su.molar_conc))
                headers.Add(L10n.T("{0} molar flow ({1})", c.Compound, su.molarflow))
            Next
            table.AppendLine(String.Join(vbTab, headers))
            Dim format As Func(Of String, Double, String) =
                Function(unit, value) Converter.ConvertFromSI(unit, value).ToString("G12", ci)
            For Each point In Profile
                table.Append(format(su.distance, point.Item1))
                table.Append(vbTab).Append(format(su.temperature, point.Item2))
                table.Append(vbTab).Append(format(su.pressure, point.Item3))
                For Each c In point.Item4
                    table.Append(vbTab).Append(format(su.molar_conc, c.MolarConcentration))
                    table.Append(vbTab).Append(format(su.molarflow, c.MolarFlow))
                Next
                table.AppendLine()
            Next
            Return table.ToString()
        End Function

        Public Overrides Function GetChartModel(name As String) As Object
            If Profile.Count = 0 OrElse Not GetChartModelNames().Contains(name) Then Return Nothing
            Dim su = FlowSheet.FlowsheetOptions.SelectedUnitSystem
            Dim model As New PlotModel With {.Title = GraphicObject.Tag, .Subtitle = L10n.T(name), .TitleFontSize = 12,
                .SubtitleFontSize = 11, .LegendFontSize = 10, .LegendPlacement = LegendPlacement.Outside,
                .LegendOrientation = LegendOrientation.Horizontal, .LegendPosition = LegendPosition.BottomCenter}
            Dim yTitle As String
            Select Case name
                Case "Concentration Profile" : yTitle = L10n.T("Molar concentration ({0})", su.molar_conc)
                Case "Molar Flow Profile" : yTitle = L10n.T("Molar flow ({0})", su.molarflow)
                Case "Temperature Profile" : yTitle = L10n.T("Temperature ({0})", su.temperature)
                Case Else : yTitle = L10n.T("Pressure ({0})", su.pressure)
            End Select
            model.Axes.Add(New LinearAxis With {.Title = L10n.T("Axial position ({0})", su.distance), .Position = AxisPosition.Bottom,
                                               .FontSize = 10, .MajorGridlineStyle = LineStyle.Dot})
            model.Axes.Add(New LinearAxis With {.Title = yTitle, .Position = AxisPosition.Left,
                                               .FontSize = 10, .AxisTitleDistance = 11, .MajorGridlineStyle = LineStyle.Dot})
            Dim perCompound = name = "Concentration Profile" OrElse name = "Molar Flow Profile"
            For i = 0 To If(perCompound, Profile(0).Item4.Count - 1, 0)
                Dim series As New LineSeries With {
                    .Title = If(perCompound, Profile(0).Item4(i).Compound, If(name = "Temperature Profile", L10n.T("Temperature"), L10n.T("Pressure")))}
                For Each point In Profile
                    Dim y As Double
                    Select Case name
                        Case "Concentration Profile" : y = Converter.ConvertFromSI(su.molar_conc, point.Item4(i).MolarConcentration)
                        Case "Molar Flow Profile" : y = Converter.ConvertFromSI(su.molarflow, point.Item4(i).MolarFlow)
                        Case "Temperature Profile" : y = Converter.ConvertFromSI(su.temperature, point.Item2)
                        Case Else : y = Converter.ConvertFromSI(su.pressure, point.Item3)
                    End Select
                    series.Points.Add(New DataPoint(Converter.ConvertFromSI(su.distance, point.Item1), y))
                Next
                model.Series.Add(series)
            Next
            Return model
        End Function

        Private Function ReportRows(su As IUnitsOfMeasure, ci As Globalization.CultureInfo, nf As String) As List(Of Tuple(Of ReportItemType, String()))
            Dim rows As New List(Of Tuple(Of ReportItemType, String()))
            Dim addValue As Action(Of String, String) =
                Sub(label, id)
                    Dim value = CDbl(GetPropertyValue(id, su))
                    Dim format = If(id = "Residual Norm" OrElse id = "Calculated Axial Dispersion Coefficient", "G6", nf)
                    rows.Add(Tuple.Create(ReportItemType.TripleColumn, {label, value.ToString(format, ci), GetPropertyUnit(id, su)}))
                End Sub
            rows.Add(Tuple.Create(ReportItemType.Label, {L10n.T("Axial Dispersion Reactor {0}", GraphicObject?.Tag)}))
            Dim mode As String
            Select Case ReactorOperationMode
                Case OperationMode.Isothermic : mode = L10n.T("Isothermic")
                Case OperationMode.Adiabatic : mode = L10n.T("Adiabatic")
                Case OperationMode.OutletTemperature : mode = L10n.T("Define Outlet Temperature")
                Case OperationMode.NonIsothermalNonAdiabatic : mode = L10n.T("Specified Heat Duty")
                Case Else : mode = L10n.T("Heat Exchange")
            End Select
            rows.Add(Tuple.Create(ReportItemType.DoubleColumn, {L10n.T("Calculation Mode"), mode}))
            addValue(L10n.T("Reactor Volume"), "Reactor Volume")
            addValue(L10n.T("Reactor Length"), "Reactor Length")
            addValue(L10n.T("Reactor Diameter"), "Reactor Diameter")
            addValue(L10n.T("Catalyst Void Fraction"), "Catalyst Void Fraction")
            If CatalystLoading > 0.0 Then addValue(L10n.T("Catalyst Loading"), "Catalyst Loading")
            addValue(L10n.T("Pressure Drop"), "Pressure Drop")
            addValue(L10n.T("Inlet Péclet Number"), "Inlet Péclet Number")
            addValue(L10n.T("Calculated Axial Dispersion Coefficient"), "Calculated Axial Dispersion Coefficient")
            addValue(L10n.T("Axial Sections"), "Axial Sections")
            addValue(L10n.T("Residence Time"), "Residence Time")
            addValue(L10n.T("Outlet Temperature"), "Outlet Temperature")
            addValue(L10n.T("Heat Duty"), "Heat Duty")
            If ReactorOperationMode = OperationMode.HeatExchange Then
                addValue(L10n.T("Coolant Temperature"), "Coolant Temperature")
                addValue(L10n.T("Overall Heat Transfer Coefficient"), "Overall Heat Transfer Coefficient")
                addValue(L10n.T("Calculated Heat Transfer Area"), "Calculated Heat Transfer Area")
            End If
            addValue(L10n.T("Solver Iterations"), "Solver Iterations")
            addValue(L10n.T("Residual Norm"), "Residual Norm")
            rows.Add(Tuple.Create(ReportItemType.Label, {L10n.T("Compound Conversions")}))
            For Each item In ComponentConversions
                rows.Add(Tuple.Create(ReportItemType.TripleColumn, {item.Key, (100 * item.Value).ToString(nf, ci), "%"}))
            Next
            rows.Add(Tuple.Create(ReportItemType.Label, {L10n.T("Reaction Extents")}))
            For Each item In ReactionExtents
                rows.Add(Tuple.Create(ReportItemType.TripleColumn,
                    {ReactionName(item.Key), Converter.ConvertFromSI(su.molarflow, item.Value).ToString(nf, ci), su.molarflow}))
            Next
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
