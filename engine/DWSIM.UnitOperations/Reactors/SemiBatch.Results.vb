'    Time profiles and reports of the semi-batch reactor
'    This file is part of DWSIM, distributed under the GNU GPL v3 or later.

Option Strict On

Imports DWSIM.Interfaces.Enums
Imports DWSIM.Localization
Imports DWSIM.SharedClasses.SystemsOfUnits
Imports OxyPlot
Imports OxyPlot.Axes
Imports OxyPlot.Series

Namespace Reactors

    Partial Public Class Reactor_SemiBatch

        Public Overrides Function SaveData() As List(Of XElement)
            Dim data = MyBase.SaveData()
            Dim profileData As New XElement("BatchProfile")
            For Each point In Profile
                Dim node As New XElement("Point", New XAttribute("Time", point.Time), New XAttribute("Temperature", point.Temperature),
                    New XAttribute("Pressure", point.Pressure), New XAttribute("Volume", point.Volume), New XAttribute("Mass", point.Mass),
                    New XAttribute("AddedMass", point.AddedMass), New XAttribute("DosingRate", point.DosingRate), New XAttribute("Heat", point.Heat))
                For Each entry In point.Amounts
                    node.Add(New XElement("Amount", New XAttribute("Name", entry.Key), entry.Value))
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
            MeteredAmounts.Clear()
            Profile.Clear()
            If Not MyBase.LoadData(data) Then Return False
            For Each node In data.Where(Function(e) e.Name = "BatchProfile").Elements("Point")
                Dim point As New BatchPoint With {
                    .Time = CDbl(node.Attribute("Time")), .Temperature = CDbl(node.Attribute("Temperature")),
                    .Pressure = CDbl(node.Attribute("Pressure")), .Volume = CDbl(node.Attribute("Volume")),
                    .Mass = CDbl(node.Attribute("Mass")), .AddedMass = CDbl(node.Attribute("AddedMass")),
                    .DosingRate = CDbl(node.Attribute("DosingRate")), .Heat = CDbl(node.Attribute("Heat"))}
                For Each entry In node.Elements("Amount")
                    point.Amounts.Add(CStr(entry.Attribute("Name")), CDbl(entry))
                Next
                Profile.Add(point)
            Next
            Return True
        End Function

        ''' <summary>Tab-separated time series in the requested units and number culture.</summary>
        Public Function GetProfileTable(su As IUnitsOfMeasure, ci As Globalization.CultureInfo) As String
            If Profile.Count = 0 Then Return ""
            Dim table As New Text.StringBuilder()
            Dim heatUnit = su.GetCurrentUnits(UnitOfMeasure.heat)
            Dim headers As New List(Of String) From {
                L10n.T("Time ({0})", su.time), L10n.T("Temperature ({0})", su.temperature), L10n.T("Pressure ({0})", su.pressure),
                L10n.T("Volume ({0})", su.volume), L10n.T("Mass ({0})", su.mass),
                L10n.T("Cumulative feed ({0})", su.mass), L10n.T("Dosing rate ({0})", su.massflow), L10n.T("Cumulative heat ({0})", heatUnit)}
            For Each compound In Profile(0).Amounts.Keys
                headers.Add(L10n.T("{0} amount ({1})", compound, su.mole))
                headers.Add(L10n.T("{0} molar concentration ({1})", compound, su.molar_conc))
            Next
            table.AppendLine(String.Join(vbTab, headers))
            Dim format As Func(Of String, Double, String) =
                Function(unit, value) Converter.ConvertFromSI(unit, value).ToString("G12", ci)
            For Each point In Profile
                table.Append(format(su.time, point.Time))
                table.Append(vbTab).Append(format(su.temperature, point.Temperature))
                table.Append(vbTab).Append(format(su.pressure, point.Pressure))
                table.Append(vbTab).Append(format(su.volume, point.Volume))
                table.Append(vbTab).Append(format(su.mass, point.Mass))
                table.Append(vbTab).Append(format(su.mass, point.AddedMass))
                table.Append(vbTab).Append(format(su.massflow, point.DosingRate))
                table.Append(vbTab).Append(format(heatUnit, point.Heat))
                For Each compound In Profile(0).Amounts.Keys
                    table.Append(vbTab).Append(format(su.mole, point.Amounts(compound)))
                    table.Append(vbTab).Append(format(su.molar_conc, point.Amounts(compound) / point.Volume))
                Next
                table.AppendLine()
            Next
            Return table.ToString()
        End Function

        Public Overrides Function GetChartModelNames() As List(Of String)
            Return New List(Of String) From {"Amount Profile", "Concentration Profile", "Temperature Profile",
                                              "Volume Profile", "Cumulative Feed", "Cumulative Heat", "Dosing Rate"}
        End Function

        Public Overrides Function GetChartModel(name As String) As Object
            If Profile.Count = 0 OrElse Not GetChartModelNames().Contains(name) Then Return Nothing
            Dim su = FlowSheet.FlowsheetOptions.SelectedUnitSystem
            Dim model As New PlotModel With {.Title = GraphicObject.Tag, .Subtitle = L10n.T(name), .TitleFontSize = 12,
                .SubtitleFontSize = 11, .LegendFontSize = 10, .LegendPlacement = LegendPlacement.Outside,
                .LegendOrientation = LegendOrientation.Horizontal, .LegendPosition = LegendPosition.BottomCenter}
            Dim unit, yTitle As String
            Select Case name
                Case "Amount Profile"
                    unit = su.mole
                    yTitle = L10n.T("Amount ({0})", unit)
                Case "Concentration Profile"
                    unit = su.molar_conc
                    yTitle = L10n.T("Molar concentration ({0})", unit)
                Case "Temperature Profile"
                    unit = su.temperature
                    yTitle = L10n.T("Temperature ({0})", unit)
                Case "Volume Profile"
                    unit = su.volume
                    yTitle = L10n.T("Volume ({0})", unit)
                Case "Cumulative Feed"
                    unit = su.mass
                    yTitle = L10n.T("Cumulative feed ({0})", unit)
                Case "Dosing Rate"
                    unit = su.massflow
                    yTitle = L10n.T("Dosing rate ({0})", unit)
                Case Else
                    unit = su.GetCurrentUnits(UnitOfMeasure.heat)
                    yTitle = L10n.T("Cumulative heat ({0})", unit)
            End Select
            model.Axes.Add(New LinearAxis With {.Title = L10n.T("Time ({0})", su.time), .Position = AxisPosition.Bottom,
                                               .FontSize = 10, .MajorGridlineStyle = LineStyle.Dot})
            model.Axes.Add(New LinearAxis With {.Title = yTitle, .Position = AxisPosition.Left,
                                               .FontSize = 10, .AxisTitleDistance = 11, .MajorGridlineStyle = LineStyle.Dot})
            Dim perCompound = name = "Concentration Profile" OrElse name = "Amount Profile"
            Dim labels = If(perCompound, Profile(0).Amounts.Keys.ToArray(), {L10n.T(name)})
            For Each label In labels
                Dim series As New LineSeries With {.Title = label}
                For Each point In Profile
                    Dim x = Converter.ConvertFromSI(su.time, point.Time)
                    Dim y As Double
                    Select Case name
                        Case "Amount Profile" : y = point.Amounts(label)
                        Case "Concentration Profile" : y = point.Amounts(label) / point.Volume
                        Case "Temperature Profile" : y = point.Temperature
                        Case "Volume Profile" : y = point.Volume
                        Case "Cumulative Feed" : y = point.AddedMass
                        Case "Dosing Rate"
                            y = point.DosingRate
                            ' Draw the switching events vertically, even on a very coarse grid.
                            If y > 0 AndAlso point.AddedMass = 0 Then series.Points.Add(New DataPoint(x, 0))
                        Case Else : y = point.Heat
                    End Select
                    series.Points.Add(New DataPoint(x, Converter.ConvertFromSI(unit, y)))
                    If name = "Dosing Rate" AndAlso y > 0 AndAlso point.AddedMass = FeedMass Then series.Points.Add(New DataPoint(x, 0))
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
                    rows.Add(Tuple.Create(ReportItemType.TripleColumn, {label, value.ToString(nf, ci), GetPropertyUnit(id, su)}))
                End Sub
            rows.Add(Tuple.Create(ReportItemType.Label, {L10n.T("Semi-Batch Reactor {0}", GraphicObject?.Tag)}))
            Dim mode As String
            Select Case ReactorOperationMode
                Case OperationMode.Isothermic : mode = L10n.T("Isothermic")
                Case OperationMode.Adiabatic : mode = L10n.T("Adiabatic")
                Case OperationMode.OutletTemperature : mode = L10n.T("Define Outlet Temperature")
                Case OperationMode.NonIsothermalNonAdiabatic : mode = L10n.T("Specified Heat Duty")
                Case Else : mode = L10n.T("Heat Exchange")
            End Select
            rows.Add(Tuple.Create(ReportItemType.DoubleColumn, {L10n.T("Calculation Mode"), mode}))
            addValue(L10n.T("Batch Duration"), "Batch Duration")
            addValue(L10n.T("Turnaround Time"), "Turnaround Time")
            addValue(L10n.T("Cycle Time"), "Cycle Time")
            If Volume > 0 Then addValue(L10n.T("Vessel Capacity"), "Vessel Capacity")
            If CatalystAmount > 0 Then addValue(L10n.T("Catalyst Mass"), "Catalyst Mass")
            addValue(L10n.T("Pressure Drop"), "Pressure Drop")
            If ReactorOperationMode = OperationMode.HeatExchange Then
                addValue(L10n.T("Coolant Temperature"), "Coolant Temperature")
                addValue(L10n.T("Overall Heat Transfer Coefficient"), "Overall Heat Transfer Coefficient")
                addValue(L10n.T("Heat Transfer Area"), "Heat Transfer Area")
            End If
            If Profile.Count = 0 Then
                rows.Add(Tuple.Create(ReportItemType.Label, {L10n.T("Solve the flowsheet to obtain the batch profile.")}))
                Return rows
            End If
            If FeedMass > 0 Then
                Dim pattern As String
                Select Case FeedMode
                    Case FeedPattern.LinearIncrease : pattern = L10n.T("Linear Increase")
                    Case FeedPattern.LinearDecrease : pattern = L10n.T("Linear Decrease")
                    Case Else : pattern = L10n.T("Constant Rate")
                End Select
                rows.Add(Tuple.Create(ReportItemType.DoubleColumn, {L10n.T("Feed Pattern"), pattern}))
                addValue(L10n.T("Feed Start Time"), "Feed Start Time")
                addValue(L10n.T("Feed Duration"), "Feed Duration")
                addValue(L10n.T("Mean Dosing Rate"), "Mean Dosing Rate")
                addValue(L10n.T("Peak Dosing Rate"), "Peak Dosing Rate")
            End If
            addValue(L10n.T("Initial Mass"), "Initial Mass")
            addValue(L10n.T("Metered Mass"), "Metered Mass")
            addValue(L10n.T("Final Mass"), "Final Mass")
            addValue(L10n.T("Initial Volume"), "Initial Volume")
            addValue(L10n.T("Final Volume"), "Final Volume")
            addValue(L10n.T("Peak Volume"), "Peak Volume")
            addValue(L10n.T("Peak Temperature"), "Peak Temperature")
            addValue(L10n.T("Outlet Temperature"), "Outlet Temperature")
            addValue(L10n.T("Heat per Batch"), "Heat per Batch")
            addValue(L10n.T("Heat Duty"), "Heat Duty")
            addValue(L10n.T("Rate Evaluations"), "Rate Evaluations")
            rows.Add(Tuple.Create(ReportItemType.Label, {L10n.T("Compound Conversions")}))
            For Each item In ComponentConversions
                rows.Add(Tuple.Create(ReportItemType.TripleColumn, {item.Key, (100 * item.Value).ToString(nf, ci), "%"}))
            Next
            rows.Add(Tuple.Create(ReportItemType.Label, {L10n.T("Reaction Extents")}))
            For Each item In ReactionExtents
                rows.Add(Tuple.Create(ReportItemType.TripleColumn,
                    {ReactionName(item.Key), Converter.ConvertFromSI(su.mole, item.Value).ToString(nf, ci), su.mole}))
            Next
            rows.Add(Tuple.Create(ReportItemType.Label, {L10n.T("Final Amounts")}))
            For Each item In Profile.Last().Amounts
                rows.Add(Tuple.Create(ReportItemType.TripleColumn, {item.Key, Converter.ConvertFromSI(su.mole, item.Value).ToString(nf, ci), su.mole}))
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
