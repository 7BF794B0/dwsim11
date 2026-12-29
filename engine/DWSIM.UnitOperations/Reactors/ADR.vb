'    Axial dispersion reactor
'    This file is part of DWSIM, distributed under the GNU GPL v3 or later.

Option Strict On

Imports DWSIM.Interfaces.Enums
Imports DWSIM.Localization
Imports DWSIM.SharedClasses
Imports DWSIM.Thermodynamics.BaseClasses
Imports DWSIM.Thermodynamics.Streams
Imports System.Xml.Serialization

Namespace Reactors

    ''' <summary>
    ''' Steady tubular reactor with a common axial dispersion coefficient for species
    ''' and total enthalpy. The inlet specifies the net flux of each component.
    ''' </summary>
    <Serializable> Public Partial Class Reactor_ADR
        Inherits Reactor

        Public Enum DispersionSpecification
            PecletNumber = 0
            DispersionCoefficient = 1
        End Enum

        Public Const MinimumSections As Integer = 2
        Public Const MaximumSections As Integer = 10000

        ''' <summary>Total bed volume (m³).</summary>
        Public Property Volume As Double = 1.0
        ''' <summary>Length of the tube (m).</summary>
        Public Property Length As Double = 1.0
        Public ReadOnly Property Diameter As Double
            Get
                Return Math.Sqrt(4 * Volume / (Math.PI * Length))
            End Get
        End Property
        ''' <summary>Mass of catalyst per unit bed volume (kg/m³).</summary>
        Public Property CatalystLoading As Double = 0.0
        ''' <summary>Fraction of the volume available to the fluid.</summary>
        Public Property CatalystVoidFraction As Double = 1.0
        Public Property DispersionMode As DispersionSpecification = DispersionSpecification.PecletNumber
        ''' <summary>Specified inlet Péclet number u L / Dax, with u the interstitial velocity.</summary>
        Public Property PecletNumber As Double = 10.0
        ''' <summary>Specified Dax (m²/s). Zero gives plug flow.</summary>
        Public Property AxialDispersionCoefficient As Double = 0.01
        Public Property NumberOfSections As Integer = 50
        Public Property MaximumIterations As Integer = 40
        Public Property Tolerance As Double = 0.00000001

        ''' <summary>Inlet fluid space time (s), based on the void volume.</summary>
        Public Property ResidenceTime As Double
        Public Property CalculatedPecletNumber As Double
        Public Property CalculatedDispersionCoefficient As Double
        Public Property Iterations As Integer
        Public Property ResidualNorm As Double

        ''' <summary>Position (m), temperature (K), pressure (Pa) and local convective flows at each node.</summary>
        <XmlIgnore> Public Property Profile As New List(Of Tuple(Of Double, Double, Double, List(Of ProfileItem)))
        ''' <summary>Integrated reaction extents in mol/s, by reaction ID.</summary>
        Public Property ReactionExtents As New Dictionary(Of String, Double)

        Public Sub New()
            MyBase.New()
            DeltaP = 0.0
        End Sub

        Public Sub New(name As String, description As String)
            Me.New()
            ComponentName = name
            ComponentDescription = description
        End Sub

        Public Overrides Function CloneXML() As Object
            Dim clone As New Reactor_ADR()
            clone.LoadData(SaveData())
            Return clone
        End Function

        Public Overrides Sub CreateDimensionsList()
            Dimensions = New List(Of IDimension) From {
                New Dimension With {.Name = DimensionName.Volume},
                New Dimension With {.Name = DimensionName.Length},
                New Dimension With {.Name = DimensionName.Diameter}}
        End Sub

        Public Overrides Sub UpdateDimensionsList()
            Dimensions(0).Value = Volume
            Dimensions(1).Value = Length
            Dimensions(2).Value = Diameter
        End Sub

        Private Shared Function Finite(value As Double) As Boolean
            Return Not Double.IsNaN(value) AndAlso Not Double.IsInfinity(value)
        End Function

        Private Shared Function Positive(value As Double) As Boolean
            Return value > 0.0 AndAlso Finite(value)
        End Function

        Private Sub ValidateInputs(feed As MaterialStream)
            If Not Positive(Volume) OrElse Not Positive(Length) OrElse Not Positive(Diameter) Then
                Throw New ArgumentException(L10n.T("Reactor volume and length must be positive finite values."))
            End If
            If Not Positive(CatalystVoidFraction) OrElse CatalystVoidFraction > 1 OrElse
               Not Finite(CatalystLoading) OrElse CatalystLoading < 0 Then
                Throw New ArgumentException(L10n.T("Enter a void fraction above zero and at most one, and a nonnegative catalyst loading."))
            End If
            If Not Positive(feed.GetVolumetricFlow()) OrElse Not Positive(feed.GetMolarFlow()) OrElse Not Positive(feed.GetMassFlow()) Then
                Throw New ArgumentException(L10n.T("The axial dispersion reactor requires a positive feed flow."))
            End If
            If Not Finite(DeltaP.GetValueOrDefault()) OrElse DeltaP.GetValueOrDefault() < 0 OrElse
               Not Positive(feed.GetPressure() - DeltaP.GetValueOrDefault()) Then
                Throw New ArgumentException(L10n.T("The pressure drop must be nonnegative and below the inlet pressure."))
            End If
            If NumberOfSections < MinimumSections OrElse NumberOfSections > MaximumSections OrElse MaximumIterations < 1 OrElse
               Not Positive(Tolerance) OrElse Tolerance >= 1 Then
                Throw New ArgumentException(L10n.T("Use 2 to 10000 axial sections, a positive iteration limit and a tolerance strictly between zero and one."))
            End If
            Select Case DispersionMode
                Case DispersionSpecification.PecletNumber
                    If Not Positive(PecletNumber) Then Throw New ArgumentException(L10n.T("The Péclet number must be positive and finite."))
                Case DispersionSpecification.DispersionCoefficient
                    If Not Finite(AxialDispersionCoefficient) OrElse AxialDispersionCoefficient < 0 Then
                        Throw New ArgumentException(L10n.T("The axial dispersion coefficient must be nonnegative and finite."))
                    End If
                Case Else
                    Throw New ArgumentException(L10n.T("Select the Péclet number or the axial dispersion coefficient."))
            End Select
            Select Case ReactorOperationMode
                Case OperationMode.Adiabatic, OperationMode.Isothermic
                Case OperationMode.OutletTemperature
                    If Not Positive(OutletTemperature) Then Throw New ArgumentException(L10n.T("Specify a positive outlet temperature in kelvin."))
                Case OperationMode.NonIsothermalNonAdiabatic
                    Dim energy = GetInletEnergyStream(1)
                    If energy Is Nothing OrElse Not energy.EnergyFlow.HasValue OrElse Not Finite(energy.EnergyFlow.Value) Then
                        Throw New ArgumentException(L10n.T("Connect an energy stream and specify its heat duty."))
                    End If
                Case OperationMode.HeatExchange
                    If HeatExchangeCoolantFlowDirection <> HeatExchangeCoolantMode.ConstantTemperature OrElse UseUtilityStream OrElse UseWallProperties Then
                        Throw New ArgumentException(L10n.T("The axial dispersion reactor uses a constant coolant temperature and a specified overall heat transfer coefficient."))
                    End If
                    If Not Positive(CoolantInletTemperature) OrElse Not Positive(OverallHeatTransferCoefficient) OrElse
                       Not Positive(ExchangeArea()) Then
                        Throw New ArgumentException(L10n.T("Coolant temperature, heat transfer coefficient and heat transfer area must be positive."))
                    End If
                Case Else
                    Throw New ArgumentException(L10n.T("Select a valid reactor calculation mode."))
            End Select
        End Sub

        Private Function ExchangeArea() As Double
            Select Case HeatExchangeAreaCalculationMode
                Case HeatExchangeAreaMode.AutoFromGeometry : Return Math.PI * Diameter * Length
                Case HeatExchangeAreaMode.UserSpecified : Return HeatExchangeArea
                Case Else : Return Double.NaN
            End Select
        End Function

        Private Function ActiveReactions(feed As MaterialStream) As List(Of Reaction)
            Dim active As New List(Of Reaction)
            If String.IsNullOrEmpty(ReactionSetID) OrElse Not FlowSheet.ReactionSets.ContainsKey(ReactionSetID) Then
                Throw New ArgumentException(L10n.T("Select a reaction set."))
            End If
            For Each entry In FlowSheet.ReactionSets(ReactionSetID).Reactions.Values
                If Not entry.IsActive Then Continue For
                If Not FlowSheet.Reactions.ContainsKey(entry.ReactionID) Then
                    Throw New ArgumentException(L10n.T("The selected set refers to a missing reaction '{0}'.", entry.ReactionID))
                End If
                Dim rxn = DirectCast(FlowSheet.Reactions(entry.ReactionID), Reaction)
                If rxn.ReactionType <> ReactionType.Kinetic AndAlso rxn.ReactionType <> ReactionType.Heterogeneous_Catalytic Then Continue For
                If String.IsNullOrEmpty(rxn.BaseReactant) OrElse Not rxn.Components.ContainsKey(rxn.BaseReactant) OrElse
                   Not Positive(-rxn.Components(rxn.BaseReactant).StoichCoeff) Then
                    Throw New ArgumentException(L10n.T("A base reactant isn't defined for reaction '{0}'.", rxn.Name))
                End If
                For Each term In rxn.Components.Values
                    If Not feed.Phases(0).Compounds.ContainsKey(term.CompName) Then
                        Throw New ArgumentException(L10n.T("Compound '{0}' is not present in the feed.", term.CompName))
                    End If
                Next
                If rxn.ReactionType = ReactionType.Heterogeneous_Catalytic AndAlso CatalystLoading <= 0 Then
                    Throw New ArgumentException(L10n.T("Set a positive catalyst loading for reaction '{0}'.", rxn.Name))
                End If
                Select Case rxn.ReactionPhase
                    Case ReactionPhase.Mixture, ReactionPhase.Vapor, ReactionPhase.Liquid
                    Case Else
                        Throw New ArgumentException(L10n.T("Select the mixture, vapor or liquid phase for reaction '{0}'.", rxn.Name))
                End Select
                active.Add(rxn)
            Next
            If active.Count = 0 Then Throw New ArgumentException(L10n.T("Select a set with at least one active kinetic or heterogeneous catalytic reaction."))
            Return active
        End Function

        ''' <summary>Local extent rate per reactor, before integration over x = z / L, in mol/s.</summary>
        Private Function ExtentRate(rxn As Reaction, local As MaterialStream) As Double
            Dim phase = If(rxn.ReactionPhase = ReactionPhase.Mixture, 0, If(rxn.ReactionPhase = ReactionPhase.Vapor, 2, 1))
            Dim totalFlow = local.GetVolumetricFlow()
            Dim phaseFlow = local.Phases(phase).Properties.volumetric_flow.GetValueOrDefault()
            If phaseFlow <= 0 Then Return 0.0
            Dim concentrations As New Dictionary(Of String, Double)
            For Each term In rxn.Components.Values
                Dim amount = local.Phases(phase).Compounds(term.CompName).MolarFlow.GetValueOrDefault()
                concentrations.Add(term.CompName, amount / phaseFlow)
            Next
            Dim rate = EvaluateKineticRate(rxn, local, concentrations, local.GetTemperature(), local.GetPressure())
            Dim scale = If(rxn.ReactionType = ReactionType.Kinetic, CatalystVoidFraction * phaseFlow / totalFlow, CatalystLoading)
            Dim extent = rate * Volume * scale / Math.Abs(rxn.Components(rxn.BaseReactant).StoichCoeff)
            If Not Finite(extent) Then Throw New InvalidOperationException(L10n.T("Reaction '{0}' returned a nonfinite rate.", rxn.Name))
            Return extent
        End Function

        Public Overrides Sub Calculate(Optional args As Object = Nothing)
            Dim feed = GetInletMaterialStream(0)
            Dim product = GetOutletMaterialStream(0)
            If feed Is Nothing Then Throw New InvalidOperationException(L10n.T("A feed material stream isn't connected."))
            If product Is Nothing Then Throw New InvalidOperationException(L10n.T("A product material stream isn't connected."))
            ValidateInputs(feed)
            Dim active = ActiveReactions(feed)
            ResetExpressionCache()
            ResetReferenceEnthalpies()
            WarnAboutMissingFormationData()
            Dim package = PropertyPackage
            Dim previous = package.CurrentMaterialStream
            Try
                Dim local = feed.ShallowClone()
                local.SetPropertyPackage(package)
                local.SetFlowsheet(FlowSheet)
                local.PreferredFlashAlgorithmTag = PreferredFlashAlgorithmTag
                local.DefinedFlow = FlowSpec.Mole
                package.CurrentMaterialStream = local
                SolveBalances(feed, local, product, active)
            Finally
                package.CurrentMaterialStream = previous
            End Try
        End Sub

        Private Sub SolveBalances(feed As MaterialStream, local As MaterialStream, product As MaterialStream, active As List(Of Reaction))
            Dim model As New AxialBalances(Me, feed, local, active)
            Dim solver As New AxialDispersionSolver(model.Inlet, model.Names.Count, NumberOfSections,
                                                    AddressOf model.Evaluate, Sub() FlowSheet.CheckStatus())
            Dim steps As Integer, residual As Double
            Dim solution = solver.Solve(MaximumIterations, Tolerance, steps, residual)
            Dim points As New List(Of Tuple(Of Double, Double, Double, List(Of ProfileItem)))
            Dim extents(active.Count - 1) As Double
            For i = 0 To NumberOfSections
                FlowSheet.CheckStatus()
                Dim x = i / NumberOfSections
                model.Flash(x, solution(i))
                Dim weight = If(i = 0 OrElse i = NumberOfSections, 0.5, 1.0) / NumberOfSections
                For r = 0 To active.Count - 1
                    extents(r) += ExtentRate(active(r), local) * weight
                Next
                points.Add(Tuple.Create(x * Length, local.GetTemperature(), local.GetPressure(), ProfileItems(local)))
            Next

            ' At x = 1 the dispersive flux vanishes, so the last local stream is the product.
            Dim outlet = solution(NumberOfSections)
            Dim dutyKW = model.OutletDuty(outlet)
            If Not Finite(dutyKW) Then Throw New InvalidOperationException(L10n.T("The calculated heat duty is not finite."))
            product.Assign(local)
            product.AssignProps(local)
            product.TotalEnergyFlow = local.TotalEnergyFlow
            product.DefinedFlow = FlowSpec.Mole
            Profile = points
            ResidenceTime = model.SpaceTime
            CalculatedPecletNumber = model.InletPe
            CalculatedDispersionCoefficient = model.Dispersion
            Iterations = steps
            ResidualNorm = residual
            CalculatedHeatExchangeArea = model.Area
            If ReactorOperationMode = OperationMode.HeatExchange Then CoolantOutletTemperature = CoolantInletTemperature
            OutletTemperature = local.GetTemperature()
            DeltaT = OutletTemperature - feed.GetTemperature()
            DeltaQ = dutyKW
            Dim energy = GetInletEnergyStream(1)
            If ReactorOperationMode <> OperationMode.NonIsothermalNonAdiabatic AndAlso energy IsNot Nothing Then
                energy.EnergyFlow = dutyKW
                energy.GraphicObject.Calculated = True
                WrittenEnergyFlow = dutyKW
            Else
                WrittenEnergyFlow = Nothing
            End If
            Reactions = active.Select(Function(r) r.ID).ToList()
            ReactionsSequence = New List(Of List(Of String)) From {Reactions}
            ReactionExtents.Clear()
            Conversions.Clear()
            ComponentConversions.Clear()
            For r = 0 To active.Count - 1
                Dim rxn = active(r)
                ReactionExtents.Add(rxn.ID, extents(r))
                Dim baseFlow = feed.Phases(0).Compounds(rxn.BaseReactant).MolarFlow.GetValueOrDefault()
                If baseFlow > 0.0 Then Conversions.Add(rxn.ID, -rxn.Components(rxn.BaseReactant).StoichCoeff * extents(r) / baseFlow)
            Next
            For k = 0 To model.Names.Count - 1
                If model.Inlet(k) > 0.0 Then ComponentConversions.Add(model.Names(k), 1.0 - outlet(k) / model.Inlet(k))
            Next
        End Sub

        Private Shared Function ProfileItems(local As MaterialStream) As List(Of ProfileItem)
            Dim items As New List(Of ProfileItem)
            For Each c In local.Phases(0).Compounds.Values
                items.Add(New ProfileItem With {
                    .Compound = c.Name, .MassFlow = c.MassFlow.GetValueOrDefault(), .MolarFlow = c.MolarFlow.GetValueOrDefault(),
                    .MassFraction = c.MassFraction.GetValueOrDefault(), .MolarFraction = c.MoleFraction.GetValueOrDefault(),
                    .MassConcentration = c.MassFlow.GetValueOrDefault() / local.GetVolumetricFlow(),
                    .MolarConcentration = c.MolarFlow.GetValueOrDefault() / local.GetVolumetricFlow()})
            Next
            Return items
        End Function

        Public Overrides Sub DeCalculate()
            If GraphicObject IsNot Nothing Then
                Dim product = GetOutletMaterialStream(0)
                If product IsNot Nothing Then
                    product.Clear()
                    product.TotalEnergyFlow = 0.0
                End If
                Dim energy = GetInletEnergyStream(1)
                If ReactorOperationMode <> OperationMode.NonIsothermalNonAdiabatic AndAlso energy IsNot Nothing AndAlso
                   WrittenEnergyFlow.HasValue AndAlso energy.EnergyFlow = WrittenEnergyFlow Then
                    energy.EnergyFlow = Nothing
                    energy.GraphicObject.Calculated = False
                End If
            End If
            WrittenEnergyFlow = Nothing
            Profile.Clear()
            ReactionExtents.Clear()
            ComponentConversions.Clear()
            Conversions.Clear()
            Reactions.Clear()
            ReactionsSequence.Clear()
            DeltaT = Nothing
            DeltaQ = Nothing
            ResidenceTime = 0
            CalculatedPecletNumber = 0
            CalculatedDispersionCoefficient = 0
            CalculatedHeatExchangeArea = 0
            Iterations = 0
            ResidualNorm = 0
        End Sub

        Public Overrides Function GetDisplayName() As String
            Return "Axial Dispersion Reactor"
        End Function

        Public Overrides Function GetDisplayDescription() As String
            Return "Tubular reactor with axial mixing, kinetic reactions and Danckwerts boundary conditions."
        End Function

        Public Overrides Function GetIconBitmapBytes() As Byte()
            Return Drawing.SkiaSharp.GraphicObjects.Shapes.ADRGraphic.IconBytes()
        End Function

        Public Overrides ReadOnly Property MobileCompatible As Boolean = False

    End Class
End Namespace
