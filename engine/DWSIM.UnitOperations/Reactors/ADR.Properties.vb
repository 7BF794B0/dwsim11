'    Properties of the axial dispersion reactor
'    This file is part of DWSIM, distributed under the GNU GPL v3 or later.

Option Strict On

Imports DWSIM.Interfaces.Enums
Imports DWSIM.Localization
Imports DWSIM.SharedClasses.SystemsOfUnits

Namespace Reactors

    Partial Public Class Reactor_ADR

        ' Property IDs are persisted by specifications, spreadsheets and scripts.
        Private Shared ReadOnly Inputs As String() = {
            "Calculation Mode", "Reactor Volume", "Reactor Length", "Pressure Drop", "Outlet Temperature",
            "Dispersion Specification", "Péclet Number", "Axial Dispersion Coefficient", "Axial Sections",
            "Maximum Iterations", "Convergence Tolerance", "Catalyst Loading", "Catalyst Void Fraction",
            "Coolant Temperature", "Overall Heat Transfer Coefficient", "Heat Transfer Area"}
        Private Shared ReadOnly Outputs As String() = {
            "Reactor Diameter", "Residence Time", "Inlet Péclet Number", "Calculated Axial Dispersion Coefficient",
            "Temperature Difference", "Heat Duty", "Calculated Heat Transfer Area", "Solver Iterations", "Residual Norm"}

        Public Overrides Function GetProperties(proptype As PropertyType) As String()
            Dim props As New List(Of String)(MyBase.GetProperties(proptype))
            props.AddRange(Inputs)
            If proptype = PropertyType.ALL OrElse proptype = PropertyType.RO Then
                props.AddRange(Outputs)
                For Each compoundName In ComponentConversions.Keys
                    props.Add(compoundName & ": Conversion")
                Next
                For Each id In ReactionExtents.Keys
                    props.Add(ReactionName(id) & ": Reaction Extent")
                Next
            End If
            Return props.ToArray()
        End Function

        Public Overrides Function GetDefaultProperties() As String()
            Return {"Reactor Volume", "Reactor Length", "Inlet Péclet Number", "Residence Time", "Outlet Temperature", "Heat Duty"}
        End Function

        Private Function ReactionName(id As String) As String
            If FlowSheet IsNot Nothing AndAlso FlowSheet.Reactions.ContainsKey(id) Then Return FlowSheet.Reactions(id).Name
            Return id
        End Function

        Public Overrides Function GetPropertyUnit(prop As String, Optional su As IUnitsOfMeasure = Nothing) As String
            If su Is Nothing Then su = New SI()
            Select Case prop
                Case "Reactor Volume" : Return su.volume
                Case "Reactor Length" : Return su.distance
                Case "Reactor Diameter" : Return su.diameter
                Case "Pressure Drop" : Return su.deltaP
                Case "Outlet Temperature", "Coolant Temperature" : Return su.temperature
                Case "Temperature Difference" : Return su.deltaT
                Case "Residence Time" : Return su.time
                Case "Heat Duty" : Return su.heatflow
                Case "Axial Dispersion Coefficient", "Calculated Axial Dispersion Coefficient" : Return su.GetCurrentUnits(UnitOfMeasure.diffusivity)
                Case "Catalyst Loading" : Return su.density
                Case "Overall Heat Transfer Coefficient" : Return su.heat_transf_coeff
                Case "Heat Transfer Area", "Calculated Heat Transfer Area" : Return su.area
            End Select
            If Inputs.Contains(prop) OrElse Outputs.Contains(prop) Then Return ""
            If prop.EndsWith(": Conversion", StringComparison.Ordinal) Then Return "%"
            If prop.EndsWith(": Reaction Extent", StringComparison.Ordinal) Then Return su.molarflow
            Return MyBase.GetPropertyUnit(prop, su)
        End Function

        Public Overrides Function GetPropertyValue(prop As String, Optional su As IUnitsOfMeasure = Nothing) As Object
            If su Is Nothing Then su = New SI()
            Dim value As Double
            Select Case prop
                Case "Calculation Mode" : Return ReactorOperationMode.ToString()
                Case "Reactor Volume" : value = Volume
                Case "Reactor Length" : value = Length
                Case "Reactor Diameter" : value = Diameter
                Case "Pressure Drop" : value = DeltaP.GetValueOrDefault()
                Case "Outlet Temperature" : value = OutletTemperature
                Case "Dispersion Specification" : Return DispersionMode.ToString()
                Case "Péclet Number" : Return PecletNumber
                Case "Axial Dispersion Coefficient" : value = AxialDispersionCoefficient
                Case "Axial Sections" : Return NumberOfSections
                Case "Maximum Iterations" : Return MaximumIterations
                Case "Convergence Tolerance" : Return Tolerance
                Case "Catalyst Loading" : value = CatalystLoading
                Case "Catalyst Void Fraction" : Return CatalystVoidFraction
                Case "Coolant Temperature" : value = CoolantInletTemperature
                Case "Overall Heat Transfer Coefficient" : value = OverallHeatTransferCoefficient
                Case "Heat Transfer Area" : value = HeatExchangeArea
                Case "Calculated Heat Transfer Area" : value = CalculatedHeatExchangeArea
                Case "Residence Time" : value = ResidenceTime
                Case "Inlet Péclet Number" : Return CalculatedPecletNumber
                Case "Calculated Axial Dispersion Coefficient" : value = CalculatedDispersionCoefficient
                Case "Temperature Difference" : value = DeltaT.GetValueOrDefault()
                Case "Heat Duty" : value = DeltaQ.GetValueOrDefault()
                Case "Solver Iterations" : Return Iterations
                Case "Residual Norm" : Return ResidualNorm
                Case Else
                    For Each item In ComponentConversions
                        If prop = item.Key & ": Conversion" Then Return 100 * item.Value
                    Next
                    For Each item In ReactionExtents
                        If prop = ReactionName(item.Key) & ": Reaction Extent" Then Return Converter.ConvertFromSI(su.molarflow, item.Value)
                    Next
                    Return MyBase.GetPropertyValue(prop, su)
            End Select
            Return Converter.ConvertFromSI(GetPropertyUnit(prop, su), value)
        End Function

        Public Overrides Function SetPropertyValue(prop As String, propval As Object, Optional su As IUnitsOfMeasure = Nothing) As Boolean
            If Not Inputs.Contains(prop) Then Return MyBase.SetPropertyValue(prop, propval, su)
            If SetNamedPropertyValue(prop, propval) Then Return True
            If prop = "Dispersion Specification" Then
                Dim mode As DispersionSpecification
                If Not [Enum].TryParse(propval.ToString(), True, mode) OrElse Not [Enum].IsDefined(GetType(DispersionSpecification), mode) Then
                    Throw New ArgumentException(L10n.T("Select the Péclet number or the axial dispersion coefficient."))
                End If
                DispersionMode = mode
                Return True
            End If
            Dim unit = GetPropertyUnit(prop, su)
            Dim value = Convert.ToDouble(propval)
            If unit <> "" Then value = Converter.ConvertToSI(unit, value)
            Select Case prop
                Case "Reactor Volume" : Volume = value
                Case "Reactor Length" : Length = value
                Case "Pressure Drop" : DeltaP = value
                Case "Outlet Temperature" : OutletTemperature = value
                Case "Péclet Number" : PecletNumber = value
                Case "Axial Dispersion Coefficient" : AxialDispersionCoefficient = value
                Case "Axial Sections", "Maximum Iterations"
                    Dim lower = If(prop = "Axial Sections", MinimumSections, 1)
                    Dim upper = If(prop = "Axial Sections", MaximumSections, Integer.MaxValue)
                    If Not Finite(value) OrElse value <> Math.Truncate(value) OrElse value < lower OrElse value > upper Then
                        Throw New ArgumentException(L10n.T("Enter an integer from {0} to {1}.", lower, upper))
                    End If
                    If prop = "Axial Sections" Then NumberOfSections = CInt(value) Else MaximumIterations = CInt(value)
                Case "Convergence Tolerance" : Tolerance = value
                Case "Catalyst Loading" : CatalystLoading = value
                Case "Catalyst Void Fraction" : CatalystVoidFraction = value
                Case "Coolant Temperature" : CoolantInletTemperature = value
                Case "Overall Heat Transfer Coefficient" : OverallHeatTransferCoefficient = value
                Case "Heat Transfer Area"
                    HeatExchangeArea = value
                    HeatExchangeAreaCalculationMode = HeatExchangeAreaMode.UserSpecified
                Case Else : Return False
            End Select
            Return True
        End Function

        Public Overrides Function GetPropertyDescription(prop As String) As String
            Select Case prop
                Case "Péclet Number", "Inlet Péclet Number"
                    Return L10n.T("The Péclet number is the inlet velocity times the reactor length divided by the axial dispersion coefficient. A smaller value means stronger mixing.")
                Case "Axial Dispersion Coefficient", "Calculated Axial Dispersion Coefficient"
                    Return L10n.T("The axial dispersion coefficient is constant along the tube. Zero gives plug flow.")
                Case "Axial Sections"
                    Return L10n.T("Double the number of axial sections to check the accuracy of the profile.")
                Case "Residence Time"
                    Return L10n.T("Fluid volume divided by the inlet volumetric flow.")
                Case "Catalyst Loading"
                    Return L10n.T("Mass of catalyst per unit of total bed volume.")
                Case "Catalyst Void Fraction"
                    Return L10n.T("Fraction of the reactor volume occupied by fluid. Use one for an empty tube.")
                Case Else
                    Return MyBase.GetPropertyDescription(prop)
            End Select
        End Function
    End Class
End Namespace
