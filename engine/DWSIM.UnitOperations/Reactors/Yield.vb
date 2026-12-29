'    Steady-state yield reactor
'    This file is part of DWSIM, distributed under the GNU GPL v3 or later.

Option Strict On

Imports System.Xml.Serialization
Imports DWSIM.Interfaces.Enums
Imports DWSIM.Localization
Imports DWSIM.Thermodynamics.CompoundEditing
Imports DWSIM.Thermodynamics.Streams

Namespace Reactors

    ''' <summary>
    ''' Distributes the mass of the non-inert feed among the specified products.
    ''' No reaction set, stoichiometry or kinetics is required.
    ''' </summary>
    <Serializable> Public Partial Class Reactor_Yield
        Inherits Reactor

        Public Enum YieldBasis
            Mass = 0   ' kg/kg of non-inert feed
            Molar = 1  ' kmol/kg of non-inert feed
            Inert = 2  ' passes through unchanged
        End Enum

        <Serializable> Public Structure YieldSpecification
            Public ReadOnly Property Basis As YieldBasis
            Public ReadOnly Property Value As Double

            Public Sub New(basis As YieldBasis, value As Double)
                Me.Basis = basis
                Me.Value = value
            End Sub

            Public ReadOnly Property Unit As String
                Get
                    Select Case Basis
                        Case YieldBasis.Mass : Return "kg/kg"
                        Case YieldBasis.Molar : Return "kmol/kg"
                        Case Else : Return ""
                    End Select
                End Get
            End Property
        End Structure

        ''' <summary>Input by compound name. Unlisted compounds have zero yield.</summary>
        <XmlIgnore> Public ReadOnly Property Yields As New Dictionary(Of String, YieldSpecification)
        ''' <summary>Mass available to distribute after removing the inerts (kg/s).</summary>
        Public Property NonInertFeedMassFlow As Double
        ''' <summary>Multiplier applied to every yield after conversion to kg/kg.</summary>
        Public Property NormalizationFactor As Double
        ''' <summary>Normalized kg/kg of non-inert feed, excluding the inerts.</summary>
        Public Property NormalizedMassYields As New Dictionary(Of String, Double)
        ''' <summary>Outlet component mass flows including the inerts (kg/s).</summary>
        Public Property ProductMassFlows As New Dictionary(Of String, Double)
        ''' <summary>Relative atom flow changes, (out - in) / max(in, out), for the non-inert portion.</summary>
        Public Property ElementErrors As New Dictionary(Of String, Double)
        Public Property ElementBalanceAvailable As Boolean
        Public Const ElementTolerance As Double = 0.0001

        Public Sub New()
            MyBase.New()
            DeltaP = 0.0
            ReactorOperationMode = OperationMode.Isothermic
        End Sub

        Public Sub New(name As String, description As String)
            Me.New()
            ComponentName = name
            ComponentDescription = description
        End Sub

        Public Overrides Function CloneXML() As Object
            Dim clone As New Reactor_Yield()
            clone.LoadData(SaveData())
            Return clone
        End Function

        Public Overrides Function SaveData() As List(Of XElement)
            Dim data = MyBase.SaveData()
            Dim entries As New XElement("ProductYields")
            For Each item In Yields
                entries.Add(New XElement("Compound", New XAttribute("Name", item.Key),
                    New XAttribute("Basis", item.Value.Basis), New XAttribute("Value", item.Value.Value)))
            Next
            data.Add(entries)
            Return data
        End Function

        Public Overrides Function LoadData(data As List(Of XElement)) As Boolean
            Yields.Clear()
            ComponentConversions.Clear()
            If Not MyBase.LoadData(data) Then Return False
            For Each node In data.Where(Function(e) e.Name = "ProductYields").Elements("Compound")
                Dim basis = CType([Enum].Parse(GetType(YieldBasis), CStr(node.Attribute("Basis"))), YieldBasis)
                SetYield(CStr(node.Attribute("Name")), CDbl(node.Attribute("Value")), basis)
            Next
            Return True
        End Function

        Public Function GetYield(compound As String) As YieldSpecification
            Dim spec As YieldSpecification
            Yields.TryGetValue(compound, spec)
            Return spec
        End Function

        Public Sub SetYield(compound As String, value As Double, Optional basis As YieldBasis = YieldBasis.Mass)
            Dim spec As New YieldSpecification(basis, value)
            ValidateYield(compound, spec)
            If value = 0.0 AndAlso basis = YieldBasis.Mass Then
                Yields.Remove(compound)
            Else
                Yields(compound) = spec
            End If
        End Sub

        Private Shared Function Finite(value As Double) As Boolean
            Return Not Double.IsNaN(value) AndAlso Not Double.IsInfinity(value)
        End Function

        Private Shared Sub ValidateYield(compound As String, spec As YieldSpecification)
            If String.IsNullOrWhiteSpace(compound) Then Throw New ArgumentException(L10n.T("Select a compound."))
            If Not Finite(spec.Value) OrElse spec.Value < 0.0 Then
                Throw New ArgumentException(L10n.T("The yield of '{0}' must be finite and nonnegative.", compound))
            End If
            Select Case spec.Basis
                Case YieldBasis.Mass, YieldBasis.Molar
                Case YieldBasis.Inert
                    If spec.Value <> 0.0 Then Throw New ArgumentException(L10n.T("Inert compound '{0}' cannot also have a product yield.", compound))
                Case Else
                    Throw New ArgumentException(L10n.T("Select a mass or molar yield, or mark '{0}' as inert.", compound))
            End Select
        End Sub

        ''' <summary>Converts each non-inert yield to kg/kg before any normalization. Also used for the editor preview.</summary>
        Public Function GetMassYields() As Dictionary(Of String, Double)
            If FlowSheet Is Nothing OrElse FlowSheet.SelectedCompounds.Count = 0 Then
                Throw New ArgumentException(L10n.T("Add compounds to the flowsheet before specifying product yields."))
            End If
            Dim compounds = FlowSheet.SelectedCompounds
            For Each item In Yields
                ValidateYield(item.Key, item.Value)
                If Not compounds.ContainsKey(item.Key) Then
                    Throw New ArgumentException(L10n.T("Compound '{0}' is no longer selected. Remove its yield or add the compound again.", item.Key))
                End If
            Next
            Dim weights As New Dictionary(Of String, Double)
            For Each item In compounds
                Dim mw = item.Value.Molar_Weight
                If Not Finite(mw) OrElse mw <= 0.0 Then
                    Throw New ArgumentException(L10n.T("Compound '{0}' needs a positive molecular weight.", item.Key))
                End If
                Dim spec = GetYield(item.Key)
                If spec.Basis = YieldBasis.Inert Then Continue For
                weights.Add(item.Key, If(spec.Basis = YieldBasis.Molar, spec.Value * mw, spec.Value))
            Next
            Dim total = weights.Values.Sum()
            If Not Finite(total) Then Throw New ArgumentException(L10n.T("The total mass yield must be finite."))
            If total > 0.0 AndAlso Not Finite(1.0 / total) Then
                Throw New ArgumentException(L10n.T("The total mass yield is too small to normalize. Check the yield units."))
            End If
            Return weights
        End Function

        ''' <summary>Current input sum in kg/kg, available before the first solve.</summary>
        <XmlIgnore> Public ReadOnly Property TotalMassYield As Double
            Get
                Return GetMassYields().Values.Sum()
            End Get
        End Property

        ''' <summary>A feed consisting entirely of inerts needs no product distribution.</summary>
        <XmlIgnore> Public ReadOnly Property IsFeedInert As Boolean
            Get
                If FlowSheet Is Nothing OrElse FlowSheet.SelectedCompounds.Count = 0 Then Return False
                If FlowSheet.SelectedCompounds.Keys.All(Function(k) GetYield(k).Basis = YieldBasis.Inert) Then Return True
                If GraphicObject Is Nothing Then Return False
                Dim feed = GetInletMaterialStream(0)
                Return feed IsNot Nothing AndAlso feed.GetMassFlow() > 0.0 AndAlso
                    feed.Phases(0).Compounds.Values.All(Function(c) GetYield(c.Name).Basis = YieldBasis.Inert OrElse c.MassFlow.GetValueOrDefault(-1.0) = 0.0)
            End Get
        End Property

        Private Function SpecifiedDuty() As Double
            Select Case ReactorOperationMode
                Case OperationMode.Isothermic, OperationMode.Adiabatic
                    Return 0.0
                Case OperationMode.OutletTemperature
                    If Not Finite(OutletTemperature) OrElse OutletTemperature <= 0 Then
                        Throw New ArgumentException(L10n.T("Specify a positive outlet temperature in kelvin."))
                    End If
                    Return 0.0
                Case OperationMode.NonIsothermalNonAdiabatic
                    Dim energy = GetInletEnergyStream(1)
                    If energy Is Nothing OrElse Not energy.EnergyFlow.HasValue OrElse Not Finite(energy.EnergyFlow.Value) Then
                        Throw New ArgumentException(L10n.T("Connect an energy stream and specify its heat duty."))
                    End If
                    Return energy.EnergyFlow.Value
                Case Else
                    Throw New ArgumentException(L10n.T("Select a valid reactor calculation mode."))
            End Select
        End Function

        Public Overrides Sub Calculate(Optional args As Object = Nothing)
            Dim feed = GetInletMaterialStream(0)
            Dim product = GetOutletMaterialStream(0)
            If feed Is Nothing Then Throw New InvalidOperationException(L10n.T("A feed material stream isn't connected."))
            If product Is Nothing Then Throw New InvalidOperationException(L10n.T("A product material stream isn't connected."))
            If Not Finite(feed.GetMassFlow()) OrElse feed.GetMassFlow() <= 0.0 Then
                Throw New ArgumentException(L10n.T("The yield reactor requires a positive feed mass flow."))
            End If
            If Not Finite(feed.GetTemperature()) OrElse feed.GetTemperature() <= 0.0 OrElse Not feed.Phases(0).Properties.enthalpy.HasValue Then
                Throw New ArgumentException(L10n.T("Check the feed temperature and enthalpy. Recalculate the feed."))
            End If
            Dim pressure = feed.GetPressure() - DeltaP.GetValueOrDefault()
            If Not Finite(pressure) OrElse pressure <= 0.0 OrElse DeltaP.GetValueOrDefault() < 0.0 Then
                Throw New ArgumentException(L10n.T("The pressure drop must be nonnegative and below the inlet pressure."))
            End If
            Dim duty = SpecifiedDuty()
            Dim weights = GetMassYields()
            Dim total = weights.Values.Sum()
            Dim inlet = feed.Phases(0).Compounds
            Dim outlet = product.Phases(0).Compounds
            If inlet.Count <> FlowSheet.SelectedCompounds.Count OrElse outlet.Count <> inlet.Count OrElse
               FlowSheet.SelectedCompounds.Keys.Any(Function(k) Not inlet.ContainsKey(k) OrElse Not outlet.ContainsKey(k)) Then
                Throw New ArgumentException(L10n.T("The feed and product streams must contain all the compounds selected in the flowsheet."))
            End If
            ' Sum the non-inerts directly so trace feeds in a large carrier stream retain their precision.
            Dim available = 0.0
            For Each name As String In weights.Keys
                available += inlet(name).MassFlow.GetValueOrDefault()
            Next
            If total <= 0.0 AndAlso available > 0.0 Then
                Throw New ArgumentException(L10n.T("Enter at least one positive yield for the non-inert feed."))
            End If
            Dim flows As New Dictionary(Of String, Double)
            Dim conversionsByName As New Dictionary(Of String, Double)
            For Each entry In inlet
                Dim name = entry.Key
                Dim mass = entry.Value.MassFlow.GetValueOrDefault()
                If Not Finite(mass) OrElse mass < 0.0 Then Throw New ArgumentException(L10n.T("Check the feed mass flow of '{0}'.", name))
                If weights.ContainsKey(name) Then
                    weights(name) = If(total > 0.0, weights(name) / total, 0.0)
                    flows.Add(name, available * weights(name))
                Else
                    flows.Add(name, mass)
                End If
                If mass > 0.0 Then conversionsByName.Add(name, 1.0 - flows(name) / mass)
            Next
            If Math.Abs(flows.Values.Sum() - feed.GetMassFlow()) > 0.00000001 * feed.GetMassFlow() Then
                Throw New ArgumentException(L10n.T("The feed component flows do not add up to its mass flow. Recalculate the feed."))
            End If

            ' Flash a private stream. A failed calculation must leave the last converged outlet and duty intact.
            Dim package = PropertyPackage
            If package Is Nothing Then Throw New InvalidOperationException(L10n.T("No property package"))
            Dim previous = package.CurrentMaterialStream
            Dim local As MaterialStream
            Try
                ResetReferenceEnthalpies()
                local = feed.ShallowClone()
                local.SetPropertyPackage(package)
                local.SetFlowsheet(FlowSheet)
                local.ForcePhase = product.ForcePhase
                local.OverrideSingleCompoundFlashBehavior = product.OverrideSingleCompoundFlashBehavior
                local.PreferredFlashAlgorithmTag = PreferredFlashAlgorithmTag
                package.CurrentMaterialStream = local
                local.DefinedFlow = FlowSpec.Mass
                local.SetOverallMassComposition(local.Phases(0).Compounds.Keys.Select(Function(k) flows(k) / feed.GetMassFlow()).ToArray())
                local.Phases(0).Properties.pressure = pressure
                duty = FlashProduct(feed, local, flows, duty)
            Finally
                package.CurrentMaterialStream = previous
            End Try

            Dim errors = CheckElements(feed, flows, weights.Keys)
            If available > 0.0 AndAlso Math.Abs(total - 1.0) > 0.000001 Then
                FlowSheet.ShowMessage(L10n.T("{0}: the mass yields total {1} kg/kg. They were multiplied by {2} to conserve mass.",
                    GraphicObject.Tag, total.ToString("G8"), (1.0 / total).ToString("G8")), IFlowsheet.MessageType.Warning)
            End If
            product.Assign(local)
            product.AssignProps(local)
            product.TotalEnergyFlow = local.TotalEnergyFlow
            product.DefinedFlow = FlowSpec.Mass
            OutletTemperature = local.GetTemperature()
            DeltaT = OutletTemperature - feed.GetTemperature()
            DeltaQ = duty
            NonInertFeedMassFlow = available
            NormalizationFactor = If(total > 0.0, 1.0 / total, 1.0)
            NormalizedMassYields = weights
            ProductMassFlows = flows
            m_componentconversions = conversionsByName
            ElementBalanceAvailable = errors IsNot Nothing
            ElementErrors = If(errors, New Dictionary(Of String, Double))
            Dim energy = GetInletEnergyStream(1)
            If ReactorOperationMode <> OperationMode.NonIsothermalNonAdiabatic AndAlso energy IsNot Nothing Then
                energy.EnergyFlow = duty
                energy.GraphicObject.Calculated = True
                WrittenEnergyFlow = duty
            Else
                WrittenEnergyFlow = Nothing
            End If
        End Sub

        Private Function FlashProduct(feed As MaterialStream, local As MaterialStream, flows As Dictionary(Of String, Double),
                                      duty As Double) As Double
            Dim formationChange = 0.0
            Dim missing As New List(Of String)
            For Each c In feed.Phases(0).Compounds.Values
                Dim change = flows(c.Name) - c.MassFlow.GetValueOrDefault()
                If change = 0.0 Then Continue For
                Dim cp = c.ConstantProperties
                If CompoundValidator.LacksEnthalpyOfFormation(cp) Then missing.Add(c.Name)
                ' kg/s divided by kg/kmol, times the package-referenced formation enthalpy in kJ/kmol.
                formationChange += change / cp.Molar_Weight * FormationEnthalpy(cp)
            Next
            If missing.Count > 0 Then
                FlowSheet.ShowMessage(L10n.T("{0}: enthalpy of formation is missing for {1}. The energy balance may be inaccurate.",
                    GraphicObject.Tag, String.Join(", ", missing)), IFlowsheet.MessageType.Warning)
            End If
            Dim fixedTemperature = ReactorOperationMode = OperationMode.Isothermic OrElse ReactorOperationMode = OperationMode.OutletTemperature
            Dim reference = feed.GetMassEnthalpy() * feed.GetMassFlow() - formationChange
            If Not Finite(reference) Then Throw New ArgumentException(L10n.T("Check the feed enthalpy and the enthalpies of formation."))
            If fixedTemperature Then
                local.SpecType = StreamSpec.Temperature_and_Pressure
                If ReactorOperationMode = OperationMode.OutletTemperature Then local.Phases(0).Properties.temperature = OutletTemperature
            Else
                local.SpecType = StreamSpec.Pressure_and_Enthalpy
                Dim target = (reference + duty) / feed.GetMassFlow()
                If Not Finite(target) Then Throw New ArgumentException(L10n.T("The yield reactor could not calculate a valid product state."))
                local.Phases(0).Properties.enthalpy = target
            End If
            local.Calculate(True, True)
            If Not Finite(local.GetTemperature()) OrElse local.GetTemperature() <= 0.0 OrElse Not Finite(local.GetMassEnthalpy()) Then
                Throw New InvalidOperationException(L10n.T("The yield reactor could not calculate a valid product state."))
            End If
            If fixedTemperature Then duty = local.GetMassEnthalpy() * local.GetMassFlow() - reference
            If Not Finite(duty) Then Throw New InvalidOperationException(L10n.T("The calculated heat duty is not finite."))
            Return duty
        End Function

        ' Yields conserve total mass but do not constrain the number of atoms of each element.
        Private Function CheckElements(feed As MaterialStream, flows As Dictionary(Of String, Double),
                                       names As IEnumerable(Of String)) As Dictionary(Of String, Double)
            Dim inputs As New Dictionary(Of String, Double)
            Dim outputs As New Dictionary(Of String, Double)
            For Each name As String In names
                Dim c = feed.Phases(0).Compounds(name)
                Dim mass = c.MassFlow.GetValueOrDefault()
                If mass = 0.0 AndAlso flows(name) = 0.0 Then Continue For
                Dim cp = c.ConstantProperties
                If cp.Elements Is Nothing OrElse cp.Elements.Count = 0 Then
                    FlowSheet.ShowMessage(L10n.T("{0}: the element balance could not be checked because '{1}' has no element data.",
                        GraphicObject.Tag, name), IFlowsheet.MessageType.Warning)
                    Return Nothing
                End If
                For Each element As String In cp.Elements.Keys
                    If Not inputs.ContainsKey(element) Then
                        inputs.Add(element, 0.0)
                        outputs.Add(element, 0.0)
                    End If
                    Dim atoms = CDbl(cp.Elements(element)) / cp.Molar_Weight
                    inputs(element) += atoms * mass
                    outputs(element) += atoms * flows(name)
                Next
            Next
            Dim errors As New Dictionary(Of String, Double)
            For Each element In inputs.Keys
                Dim scale = Math.Max(inputs(element), outputs(element))
                If scale > 0 Then errors.Add(element, (outputs(element) - inputs(element)) / scale)
            Next
            Dim unbalanced = errors.Where(Function(pair) Math.Abs(pair.Value) > ElementTolerance).Select(Function(pair) pair.Key).ToArray()
            If unbalanced.Length > 0 Then
                FlowSheet.ShowMessage(L10n.T("{0}: the specified yields do not conserve these elements: {1}. Check the product distribution.",
                    GraphicObject.Tag, String.Join(", ", unbalanced)), IFlowsheet.MessageType.Warning)
            End If
            Return errors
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
            DeltaQ = Nothing
            DeltaT = Nothing
            NonInertFeedMassFlow = 0.0
            NormalizationFactor = 0.0
            ComponentConversions.Clear()
            ProductMassFlows.Clear()
            NormalizedMassYields.Clear()
            ElementErrors.Clear()
            ElementBalanceAvailable = False
        End Sub

        Public Overrides Function GetDisplayName() As String
            Return "Yield Reactor (RYield)"
        End Function

        Public Overrides Function GetDisplayDescription() As String
            Return "Distributes the non-inert feed among products using specified mass or molar yields."
        End Function

        Public Overrides Function GetIconBitmapBytes() As Byte()
            Return Drawing.SkiaSharp.GraphicObjects.Shapes.YieldReactorGraphic.IconBytes()
        End Function

        Public Overrides ReadOnly Property MobileCompatible As Boolean = False
    End Class
End Namespace
