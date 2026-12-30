'    Semi-batch reactor properties
'    This file is part of DWSIM, distributed under the GNU GPL v3 or later.

Option Strict On

Imports DWSIM.Interfaces.Enums
Imports DWSIM.Localization
Imports DWSIM.SharedClasses.SystemsOfUnits

Namespace Reactors

    Partial Public Class Reactor_SemiBatch

        ' Stable English IDs used by saved property tables, specifications and scripts.
        Private Shared ReadOnly Inputs As String() = {
            "Calculation Mode", "Batch Duration", "Turnaround Time", "Feed Start Time", "Feed Duration", "Feed Pattern",
            "Vessel Capacity", "Catalyst Mass", "Pressure Drop", "Outlet Temperature",
            "Coolant Temperature", "Overall Heat Transfer Coefficient", "Heat Transfer Area",
            "Profile Intervals", "Relative Tolerance", "Maximum Rate Evaluations"}
        Private Shared ReadOnly Outputs As String() = {
            "Cycle Time", "Initial Mass", "Metered Mass", "Mean Dosing Rate", "Peak Dosing Rate", "Final Mass", "Initial Volume",
            "Final Volume", "Peak Volume", "Peak Temperature", "Temperature Difference", "Heat per Batch",
            "Heat Duty", "Rate Evaluations"}

        Public Overrides Function GetProperties(proptype As PropertyType) As String()
            Dim properties As New List(Of String)(MyBase.GetProperties(proptype))
            properties.AddRange(Inputs)
            If proptype = PropertyType.ALL OrElse proptype = PropertyType.RO Then
                properties.AddRange(Outputs)
                For Each compound In ComponentConversions.Keys
                    properties.Add(compound & ": Conversion")
                Next
                For Each id In ReactionExtents.Keys
                    properties.Add(ReactionName(id) & ": Reaction Extent")
                Next
                If Profile.Count > 0 Then
                    For Each compound In Profile.Last().Amounts.Keys
                        properties.Add(compound & ": Final Amount")
                    Next
                End If
            End If
            Return properties.ToArray()
        End Function

        Public Overrides Function GetDefaultProperties() As String()
            Return {"Cycle Time", "Metered Mass", "Final Volume", "Outlet Temperature", "Heat Duty"}
        End Function

        Private Function ReactionName(id As String) As String
            If FlowSheet IsNot Nothing AndAlso FlowSheet.Reactions.ContainsKey(id) Then Return FlowSheet.Reactions(id).Name
            Return id
        End Function

        Public Overrides Function GetPropertyUnit(prop As String, Optional su As IUnitsOfMeasure = Nothing) As String
            If su Is Nothing Then su = New SI()
            Select Case prop
                Case "Batch Duration", "Turnaround Time", "Feed Start Time", "Feed Duration", "Cycle Time" : Return su.time
                Case "Vessel Capacity", "Initial Volume", "Final Volume", "Peak Volume" : Return su.volume
                Case "Catalyst Mass", "Initial Mass", "Metered Mass", "Final Mass" : Return su.mass
                Case "Mean Dosing Rate", "Peak Dosing Rate" : Return su.massflow
                Case "Pressure Drop" : Return su.deltaP
                Case "Outlet Temperature", "Coolant Temperature", "Peak Temperature" : Return su.temperature
                Case "Overall Heat Transfer Coefficient" : Return su.heat_transf_coeff
                Case "Heat Transfer Area" : Return su.area
                Case "Temperature Difference" : Return su.deltaT
                Case "Heat Duty" : Return su.heatflow
                Case "Heat per Batch" : Return su.GetCurrentUnits(UnitOfMeasure.heat)
            End Select
            If Inputs.Contains(prop) OrElse Outputs.Contains(prop) Then Return ""
            If prop.EndsWith(": Conversion", StringComparison.Ordinal) Then Return "%"
            If prop.EndsWith(": Reaction Extent", StringComparison.Ordinal) OrElse
               prop.EndsWith(": Final Amount", StringComparison.Ordinal) Then Return su.mole
            Return MyBase.GetPropertyUnit(prop, su)
        End Function

        Public Overrides Function GetPropertyValue(prop As String, Optional su As IUnitsOfMeasure = Nothing) As Object
            If su Is Nothing Then su = New SI()
            Dim value As Double
            Select Case prop
                Case "Calculation Mode" : Return ReactorOperationMode.ToString()
                Case "Batch Duration" : value = BatchDuration
                Case "Turnaround Time" : value = TurnaroundTime
                Case "Feed Start Time" : value = FeedStartTime
                Case "Feed Duration" : value = FeedDuration
                Case "Feed Pattern" : Return FeedMode.ToString()
                Case "Vessel Capacity" : value = Volume
                Case "Catalyst Mass" : value = CatalystAmount
                Case "Pressure Drop" : value = DeltaP.GetValueOrDefault()
                Case "Outlet Temperature" : value = OutletTemperature
                Case "Coolant Temperature" : value = CoolantInletTemperature
                Case "Overall Heat Transfer Coefficient" : value = OverallHeatTransferCoefficient
                Case "Heat Transfer Area" : value = HeatExchangeArea
                Case "Profile Intervals" : Return ProfileIntervals
                Case "Relative Tolerance" : Return RelativeTolerance
                Case "Maximum Rate Evaluations" : Return MaximumEvaluations
                Case "Cycle Time" : value = CycleTime
                Case "Initial Mass" : value = InitialMass
                Case "Metered Mass" : value = FeedMass
                Case "Mean Dosing Rate" : value = MeanFeedRate
                Case "Peak Dosing Rate" : value = PeakFeedRate
                Case "Final Mass" : value = FinalMass
                Case "Initial Volume" : value = InitialVolume
                Case "Final Volume" : value = FinalVolume
                Case "Peak Volume" : value = PeakVolume
                Case "Peak Temperature" : value = PeakTemperature
                Case "Temperature Difference" : value = DeltaT.GetValueOrDefault()
                Case "Heat per Batch" : value = BatchHeat
                Case "Heat Duty" : value = DeltaQ.GetValueOrDefault()
                Case "Rate Evaluations" : Return Evaluations
                Case Else
                    For Each entry In ComponentConversions
                        If prop = entry.Key & ": Conversion" Then Return 100 * entry.Value
                    Next
                    For Each entry In ReactionExtents
                        If prop = ReactionName(entry.Key) & ": Reaction Extent" Then Return Converter.ConvertFromSI(su.mole, entry.Value)
                    Next
                    If Profile.Count > 0 Then
                        For Each entry In Profile.Last().Amounts
                            If prop = entry.Key & ": Final Amount" Then Return Converter.ConvertFromSI(su.mole, entry.Value)
                        Next
                    End If
                    Return MyBase.GetPropertyValue(prop, su)
            End Select
            Return Converter.ConvertFromSI(GetPropertyUnit(prop, su), value)
        End Function

        Public Overrides Function SetPropertyValue(prop As String, propval As Object, Optional su As IUnitsOfMeasure = Nothing) As Boolean
            If Not Inputs.Contains(prop) Then Return MyBase.SetPropertyValue(prop, propval, su)
            If prop = "Calculation Mode" Then
                Dim mode = Convert.ToString(propval).Trim()
                If mode.Equals("Specified Heat Duty", StringComparison.OrdinalIgnoreCase) Then
                    ReactorOperationMode = OperationMode.NonIsothermalNonAdiabatic
                ElseIf mode.Equals("Define Outlet Temperature", StringComparison.OrdinalIgnoreCase) Then
                    ReactorOperationMode = OperationMode.OutletTemperature
                Else
                    Dim previous = ReactorOperationMode
                    SetNamedPropertyValue(prop, propval)
                    If Not [Enum].IsDefined(GetType(OperationMode), ReactorOperationMode) Then
                        ReactorOperationMode = previous
                        Throw New ArgumentException(L10n.T("Select a valid reactor calculation mode."))
                    End If
                End If
                Return True
            End If
            If prop = "Feed Pattern" Then
                Dim pattern As FeedPattern
                Dim name = Convert.ToString(propval).Replace(" ", "")
                If name.Equals("ConstantRate", StringComparison.OrdinalIgnoreCase) Then name = NameOf(FeedPattern.Constant)
                If Not [Enum].TryParse(name, True, pattern) OrElse
                   Not [Enum].IsDefined(GetType(FeedPattern), pattern) Then
                    Throw New ArgumentException(L10n.T("Select a valid feed pattern."))
                End If
                FeedMode = pattern
                Return True
            End If
            Dim unit = GetPropertyUnit(prop, su)
            Dim value = Convert.ToDouble(propval)
            If unit <> "" Then value = Converter.ConvertToSI(unit, value)
            Select Case prop
                Case "Batch Duration" : BatchDuration = value
                Case "Turnaround Time" : TurnaroundTime = value
                Case "Feed Start Time" : FeedStartTime = value
                Case "Feed Duration" : FeedDuration = value
                Case "Vessel Capacity" : Volume = value
                Case "Catalyst Mass" : CatalystAmount = value
                Case "Pressure Drop" : DeltaP = value
                Case "Outlet Temperature" : OutletTemperature = value
                Case "Coolant Temperature" : CoolantInletTemperature = value
                Case "Overall Heat Transfer Coefficient" : OverallHeatTransferCoefficient = value
                Case "Heat Transfer Area" : HeatExchangeArea = value
                Case "Relative Tolerance" : RelativeTolerance = value
                Case "Profile Intervals", "Maximum Rate Evaluations"
                    Dim lower = If(prop = "Profile Intervals", MinimumIntervals, 1)
                    Dim upper = If(prop = "Profile Intervals", MaximumIntervals, Integer.MaxValue)
                    If Not IsFiniteValue(value) OrElse value <> Math.Truncate(value) OrElse value < lower OrElse value > upper Then
                        Throw New ArgumentException(L10n.T("Enter an integer from {0} to {1}.", lower, upper))
                    End If
                    If prop = "Profile Intervals" Then ProfileIntervals = CInt(value) Else MaximumEvaluations = CInt(value)
                Case Else : Return False
            End Select
            Return True
        End Function

        Public Overrides Function GetPropertyDescription(prop As String) As String
            Select Case prop
                Case "Batch Duration"
                    Return L10n.T("Time from the initial charge to discharge, including any holds before and after metering.")
                Case "Turnaround Time"
                    Return L10n.T("Time between discharge and the next charge. The cycle time is the batch duration plus this time.")
                Case "Feed Duration"
                    Return L10n.T("The entire dose enters during this interval. Leave the metered feed disconnected for a closed batch.")
                Case "Vessel Capacity"
                    Return L10n.T("Maximum fluid volume checked at each accepted integration step. Set to zero to disable the capacity check.")
                Case "Mean Dosing Rate"
                    Return L10n.T("Metered mass per batch divided by the feed duration.")
                Case "Profile Intervals"
                    Return L10n.T("The profile includes the start and end of metering. Increase the number of intervals to resolve short peaks.")
                Case "Heat Duty"
                    Return L10n.T("Heat per batch divided by the cycle time. A positive value adds heat.")
                Case Else
                    Return MyBase.GetPropertyDescription(prop)
            End Select
        End Function
    End Class
End Namespace
