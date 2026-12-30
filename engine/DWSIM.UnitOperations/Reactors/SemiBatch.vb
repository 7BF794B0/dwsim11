'    Semi-batch reactor
'    This file is part of DWSIM, distributed under the GNU GPL v3 or later.

Option Strict On

Imports System.Xml.Serialization
Imports DWSIM.Interfaces.Enums
Imports DWSIM.Localization
Imports DWSIM.SharedClasses
Imports DWSIM.Thermodynamics.BaseClasses
Imports DWSIM.Thermodynamics.Streams

Namespace Reactors

    ''' <summary>
    ''' One perfectly mixed, constant-pressure batch with an initial charge, an optional
    ''' metered addition and no withdrawal before discharge. All connected streams carry
    ''' averages over the complete cycle, including any turnaround time.
    ''' </summary>
    <Serializable> Public Partial Class Reactor_SemiBatch
        Inherits Reactor

        Public Enum FeedPattern
            Constant = 0
            LinearIncrease = 1
            LinearDecrease = 2
        End Enum

        Public Const MinimumIntervals As Integer = 2
        Public Const MaximumIntervals As Integer = 5000

        ''' <summary>Time from charging to discharge, including both holds and dosing (s).</summary>
        Public Property BatchDuration As Double = 3600.0
        ''' <summary>Time between discharge and the next charge (s).</summary>
        Public Property TurnaroundTime As Double
        ''' <summary>Time after charging when metering starts (s).</summary>
        Public Property FeedStartTime As Double
        ''' <summary>Duration of metering (s).</summary>
        Public Property FeedDuration As Double = 1800.0
        Public Property FeedMode As FeedPattern = FeedPattern.Constant
        ''' <summary>Optional fluid capacity (m³). Zero leaves the volume unconstrained.</summary>
        Public Property Volume As Double
        ''' <summary>Fixed catalyst mass (kg).</summary>
        Public Property CatalystAmount As Double
        Public Property ProfileIntervals As Integer = 50
        Public Property RelativeTolerance As Double = 0.0000001
        Public Property MaximumEvaluations As Integer = 50000

        <XmlIgnore> Public ReadOnly Property CycleTime As Double
            Get
                Return BatchDuration + TurnaroundTime
            End Get
        End Property

        ' Two equivalent schedules can differ by a few ULPs after conversion from the display units.
        Private Shared Function SameTime(a As Double, b As Double) As Boolean
            Return Math.Abs(a - b) <= 1.0E-15 * Math.Abs(b)
        End Function

        <XmlIgnore> Public ReadOnly Property FeedEndTime As Double
            Get
                Dim finish = FeedStartTime + FeedDuration
                Return If(SameTime(finish, BatchDuration), BatchDuration, finish)
            End Get
        End Property

        ''' <summary>Reaction extents per batch in mol, keyed by reaction ID.</summary>
        Public Property ReactionExtents As New Dictionary(Of String, Double)
        ''' <summary>Total dose of each compound per batch (mol).</summary>
        Public Property MeteredAmounts As New Dictionary(Of String, Double)
        <XmlIgnore> Public Property Profile As New List(Of BatchPoint)
        Public Property Evaluations As Integer
        Public Property InitialVolume As Double
        Public Property FinalVolume As Double
        Public Property PeakVolume As Double
        Public Property PeakTemperature As Double
        Public Property InitialMass As Double
        Public Property FeedMass As Double
        Public Property MeanFeedRate As Double
        Public Property PeakFeedRate As Double
        Public Property FinalMass As Double
        Public Property BatchHeat As Double

        Public Sub New()
            MyBase.New()
            DeltaP = 0.0
            ReactorOperationMode = OperationMode.Isothermic
            HeatExchangeAreaCalculationMode = HeatExchangeAreaMode.UserSpecified
        End Sub

        Public Sub New(name As String, description As String)
            Me.New()
            ComponentName = name
            ComponentDescription = description
        End Sub

        Public Overrides Function CloneXML() As Object
            Dim clone As New Reactor_SemiBatch()
            clone.LoadData(SaveData())
            Return clone
        End Function

        Public Overrides Sub CreateDimensionsList()
            Dimensions = New List(Of IDimension) From {New Dimension With {.Name = DimensionName.Volume}}
        End Sub

        Public Overrides Sub UpdateDimensionsList()
            Dimensions(0).Value = If(Volume > 0, Volume, PeakVolume)
        End Sub

        Public Overrides Function GetDisplayName() As String
            Return "Semi-Batch Reactor"
        End Function

        Public Overrides Function GetDisplayDescription() As String
            Return "Stirred reactor with an initial charge, a metered feed and a final batch discharge."
        End Function

        Public Overrides Function GetIconBitmapBytes() As Byte()
            Return Drawing.SkiaSharp.GraphicObjects.Shapes.SemiBatchReactorGraphic.IconBytes()
        End Function

        Public Overrides ReadOnly Property MobileCompatible As Boolean = False

        Private Shared Function Positive(value As Double) As Boolean
            Return value > 0 AndAlso IsFiniteValue(value)
        End Function

        Private Sub ValidateCycle(hasFeed As Boolean)
            If Not Positive(BatchDuration) OrElse TurnaroundTime < 0 OrElse Not Positive(CycleTime) Then
                Throw New ArgumentException(L10n.T("Enter a positive batch duration and a nonnegative turnaround time."))
            End If
            If hasFeed Then
                Dim finish = FeedEndTime
                If Not IsFiniteValue(FeedStartTime) OrElse FeedStartTime < 0 OrElse Not Positive(FeedDuration) OrElse
                   finish <= FeedStartTime OrElse finish > BatchDuration Then
                    Throw New ArgumentException(L10n.T("Metering must start at or after zero, last for a positive time and finish within the batch."))
                End If
                If Not [Enum].IsDefined(GetType(FeedPattern), FeedMode) Then
                    Throw New ArgumentException(L10n.T("Select a valid feed pattern."))
                End If
            End If
            If Volume < 0 OrElse Not IsFiniteValue(Volume) OrElse CatalystAmount < 0 OrElse Not IsFiniteValue(CatalystAmount) Then
                Throw New ArgumentException(L10n.T("Vessel capacity and catalyst mass must be finite and nonnegative."))
            End If
            If ProfileIntervals < MinimumIntervals OrElse ProfileIntervals > MaximumIntervals OrElse MaximumEvaluations < 1 OrElse
               Not Positive(RelativeTolerance) OrElse RelativeTolerance >= 1 Then
                Throw New ArgumentException(L10n.T("Use {0} to {1} profile intervals, a positive evaluation limit and a relative tolerance strictly between zero and one.",
                                                   MinimumIntervals, MaximumIntervals))
            End If
            Select Case ReactorOperationMode
                Case OperationMode.Isothermic, OperationMode.Adiabatic
                Case OperationMode.OutletTemperature
                    If Not Positive(OutletTemperature) Then Throw New ArgumentException(L10n.T("Specify a positive outlet temperature in kelvin."))
                Case OperationMode.NonIsothermalNonAdiabatic
                    Dim energy = GetInletEnergyStream(2)
                    If energy Is Nothing OrElse Not energy.EnergyFlow.HasValue OrElse Not IsFiniteValue(energy.EnergyFlow.Value) Then
                        Throw New ArgumentException(L10n.T("Connect an energy stream and specify its heat duty."))
                    End If
                Case OperationMode.HeatExchange
                    If HeatExchangeCoolantFlowDirection <> HeatExchangeCoolantMode.ConstantTemperature OrElse UseUtilityStream OrElse
                       UseWallProperties OrElse HeatExchangeAreaCalculationMode <> HeatExchangeAreaMode.UserSpecified Then
                        Throw New ArgumentException(L10n.T("The semi-batch reactor requires a constant jacket temperature and a specified heat transfer area and coefficient."))
                    End If
                    If Not Positive(OverallHeatTransferCoefficient) OrElse Not Positive(HeatExchangeArea) OrElse Not Positive(CoolantInletTemperature) Then
                        Throw New ArgumentException(L10n.T("Coolant temperature, heat transfer coefficient and heat transfer area must be positive."))
                    End If
                Case Else
                    Throw New ArgumentException(L10n.T("Select a valid reactor calculation mode."))
            End Select
        End Sub

        Private Sub ValidateStream(stream As MaterialStream, inlet As Boolean)
            Dim compounds = stream.Phases(0).Compounds
            If compounds.Count <> FlowSheet.SelectedCompounds.Count OrElse
               FlowSheet.SelectedCompounds.Keys.Any(Function(k) Not compounds.ContainsKey(k)) Then
                Throw New ArgumentException(L10n.T("The feed and product streams must contain all the compounds selected in the flowsheet."))
            End If
            If Not inlet Then Return
            If Not Positive(stream.GetMolarFlow() * CycleTime) OrElse Not Positive(stream.GetMassFlow() * CycleTime) OrElse
               Not Positive(stream.GetTemperature()) OrElse Not Positive(stream.GetPressure()) OrElse
               Not stream.Phases(0).Properties.enthalpy.HasValue OrElse Not IsFiniteValue(stream.GetMassEnthalpy()) Then
                Throw New ArgumentException(L10n.T("Check the flow, temperature, pressure and enthalpy of inlet '{0}'. Recalculate the stream.", stream.GraphicObject.Tag))
            End If
            Dim mass = 0.0
            For Each c In compounds.Values
                Dim flow = c.MolarFlow.GetValueOrDefault()
                If Not IsFiniteValue(flow) OrElse flow < 0 OrElse Not Positive(c.ConstantProperties.Molar_Weight) Then
                    Throw New ArgumentException(L10n.T("Check the molar flow and molecular weight of '{0}'.", c.Name))
                End If
                mass += flow * c.ConstantProperties.Molar_Weight / 1000.0
            Next
            If Math.Abs(mass - stream.GetMassFlow()) > 0.00000001 * stream.GetMassFlow() Then
                Throw New ArgumentException(L10n.T("The feed component flows do not add up to its mass flow. Recalculate the feed."))
            End If
        End Sub

        Public Overrides Sub Calculate(Optional args As Object = Nothing)
            Dim charge = GetInletMaterialStream(0)
            Dim feed = GetInletMaterialStream(1)
            Dim product = GetOutletMaterialStream(0)
            If charge Is Nothing Then Throw New InvalidOperationException(L10n.T("Connect a material stream to the initial charge inlet."))
            If product Is Nothing Then Throw New InvalidOperationException(L10n.T("A product material stream isn't connected."))
            ValidateCycle(feed IsNot Nothing)
            ValidateStream(charge, True)
            ValidateStream(product, False)
            Dim pressure = charge.GetPressure()
            If feed IsNot Nothing Then
                ValidateStream(feed, True)
                pressure = Math.Min(pressure, feed.GetPressure())
            End If
            pressure -= DeltaP.GetValueOrDefault()
            If DeltaP.GetValueOrDefault() < 0 OrElse Not Positive(pressure) Then
                Throw New ArgumentException(L10n.T("The pressure drop must be nonnegative and below both inlet pressures."))
            End If

            Dim active = ActiveKineticReactions(charge)
            For Each rxn In active
                If rxn.ReactionType = ReactionType.Heterogeneous_Catalytic AndAlso CatalystAmount <= 0 Then
                    Throw New ArgumentException(L10n.T("Set a positive catalyst mass for reaction '{0}'.", rxn.Name))
                End If
            Next
            ResetExpressionCache()
            ResetReferenceEnthalpies()
            WarnAboutMissingFormationData()
            Dim package = PropertyPackage
            If package Is Nothing Then Throw New InvalidOperationException(L10n.T("No property package"))
            Dim previous = package.CurrentMaterialStream
            Try
                Dim local = charge.ShallowClone()
                local.SetPropertyPackage(package)
                local.SetFlowsheet(FlowSheet)
                local.ForcePhase = product.ForcePhase
                local.OverrideSingleCompoundFlashBehavior = product.OverrideSingleCompoundFlashBehavior
                local.PreferredFlashAlgorithmTag = PreferredFlashAlgorithmTag
                local.DefinedFlow = FlowSpec.Mole
                package.CurrentMaterialStream = local
                Dim model As New BatchBalances(Me, charge, feed, local, pressure, active)
                model.Solve()
                Publish(model, local, product, charge, feed)
            Finally
                package.CurrentMaterialStream = previous
            End Try
        End Sub

        Private Sub Publish(model As BatchBalances, local As MaterialStream, product As MaterialStream,
                            charge As MaterialStream, feed As MaterialStream)
            Dim final = model.Points.Last()
            product.Assign(local)
            product.AssignProps(local)
            product.TotalEnergyFlow = local.TotalEnergyFlow
            product.DefinedFlow = FlowSpec.Mole
            Profile = model.Points
            ReactionExtents = model.Extents
            MeteredAmounts = model.MeteredAmounts
            m_conversions = model.ReactionConversions
            m_componentconversions = model.CompoundConversions
            Reactions = ReactionExtents.Keys.ToList()
            ReactionsSequence = New List(Of List(Of String)) From {Reactions}
            Evaluations = model.Evaluations
            InitialVolume = Profile(0).Volume
            FinalVolume = final.Volume
            PeakVolume = model.PeakVolume
            PeakTemperature = model.PeakTemperature
            InitialMass = charge.GetMassFlow() * CycleTime
            FeedMass = If(feed Is Nothing, 0.0, feed.GetMassFlow() * CycleTime)
            MeanFeedRate = If(feed Is Nothing, 0.0, FeedMass / FeedDuration)
            PeakFeedRate = Profile.Max(Function(p) p.DosingRate)
            FinalMass = final.Mass
            BatchHeat = final.Heat
            If ReactorOperationMode <> OperationMode.OutletTemperature Then OutletTemperature = final.Temperature
            DeltaT = final.Temperature - charge.GetTemperature()
            DeltaQ = BatchHeat / CycleTime
            CalculatedHeatExchangeArea = If(ReactorOperationMode = OperationMode.HeatExchange, HeatExchangeArea, 0.0)
            If ReactorOperationMode = OperationMode.HeatExchange Then CoolantOutletTemperature = CoolantInletTemperature
            Dim energy = GetInletEnergyStream(2)
            If ReactorOperationMode <> OperationMode.NonIsothermalNonAdiabatic AndAlso energy IsNot Nothing Then
                energy.EnergyFlow = DeltaQ
                energy.GraphicObject.Calculated = True
                WrittenEnergyFlow = DeltaQ
            Else
                WrittenEnergyFlow = Nothing
            End If
        End Sub

        Public Overrides Function GetEnthalpyReferenceCorrection() As Double
            If Profile.Count = 0 OrElse GraphicObject Is Nothing OrElse FlowSheet Is Nothing Then Return 0.0
            Dim charge = GetInletMaterialStream(0)
            If charge Is Nothing Then Return 0.0
            ' The stream balance adds ideal gas heats of formation. Subtract the net
            ' reference enthalpy of the material actually produced over the cycle.
            Return ReferenceEnthalpyFlow(charge) + ReferenceEnthalpyFlow(GetInletMaterialStream(1)) -
                   ReferenceEnthalpyFlow(GetOutletMaterialStream(0))
        End Function

        Public Overrides Sub DeCalculate()
            If GraphicObject IsNot Nothing Then
                Dim product = GetOutletMaterialStream(0)
                If product IsNot Nothing Then
                    product.Clear()
                    product.TotalEnergyFlow = 0.0
                End If
                Dim energy = GetInletEnergyStream(2)
                If ReactorOperationMode <> OperationMode.NonIsothermalNonAdiabatic AndAlso energy IsNot Nothing AndAlso
                   WrittenEnergyFlow.HasValue AndAlso energy.EnergyFlow = WrittenEnergyFlow Then
                    energy.EnergyFlow = Nothing
                    energy.GraphicObject.Calculated = False
                End If
            End If
            WrittenEnergyFlow = Nothing
            Profile.Clear()
            ReactionExtents.Clear()
            MeteredAmounts.Clear()
            ComponentConversions.Clear()
            Conversions.Clear()
            Reactions.Clear()
            ReactionsSequence.Clear()
            DeltaT = Nothing
            DeltaQ = Nothing
            InitialVolume = 0
            FinalVolume = 0
            PeakVolume = 0
            PeakTemperature = 0
            CalculatedHeatExchangeArea = 0
            InitialMass = 0
            FeedMass = 0
            MeanFeedRate = 0
            PeakFeedRate = 0
            FinalMass = 0
            BatchHeat = 0
            Evaluations = 0
        End Sub

    End Class
End Namespace
