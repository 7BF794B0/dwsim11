'    Compound Subset Property Package
'    Copyright 2026 Daniel Wagner O. de Medeiros
'
'    This file is part of DWSIM.
'
'    DWSIM is free software: you can redistribute it and/or modify
'    it under the terms of the GNU General Public License as published by
'    the Free Software Foundation, either version 3 of the License, or
'    (at your option) any later version.
'
'    DWSIM is distributed in the hope that it will be useful,
'    but WITHOUT ANY WARRANTY; without even the implied warranty of
'    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
'    GNU General Public License for more details.
'
'    You should have received a copy of the GNU General Public License
'    along with DWSIM.  If not, see <http://www.gnu.org/licenses/>.

Imports System.Runtime.CompilerServices
Imports System.Xml.Serialization
Imports DWSIM.Interfaces
Imports DWSIM.Interfaces.Enums
Imports DWSIM.Localization
Imports DWSIM.Thermodynamics.Streams
Imports Newtonsoft.Json

Namespace PropertyPackages

    ''' <summary>
    ''' The phase in which a compound that is outside the subset of a <see cref="CompoundSubsetPropertyPackage"/> travels.
    ''' </summary>
    Public Enum ExcludedCompoundPhase
        Vapor = 0
        Liquid = 1
        Solid = 2
    End Enum

    ''' <summary>
    ''' A property package that wraps another one and lets it calculate only a subset of the flowsheet's compounds.
    ''' </summary>
    ''' <remarks>
    ''' <para>
    ''' The flowsheet sees an ordinary package with every compound. The wrapper cuts each composition down to the
    ''' subset and hands it to the inner package, which works on a proxy stream that holds the subset alone. The
    ''' compounds outside the subset are inert species with ideal behaviour: each one keeps to the phase chosen for
    ''' it through a K-value of 1E7 (vapor) or 1E-7 (liquid and solid), and its enthalpy and entropy come from the
    ''' ideal gas heat capacity, minus the enthalpy of vaporization in the liquid and also minus the enthalpy of
    ''' fusion in the solid, with the ideal gas at 298.15 K and 1 atm as the reference.
    ''' </para>
    ''' <para>
    ''' The equilibrium is solved by the wrapper's own flash on every compound, so an inert gas dilutes the vapor
    ''' and lowers the partial pressure of the subset, as it does in a column or a humid gas. The phase properties
    ''' come from the inner package for the subset; the density adds the volume of the other compounds, and the
    ''' heat capacity and the enthalpy add their share by mass.
    ''' </para>
    ''' </remarks>
    <System.Serializable()> Partial Public Class CompoundSubsetPropertyPackage

        Inherits PropertyPackage

        Public Const PackageName As String = "Compound Subset"

        Private Const ExcludedKValue As Double = 10000000.0

        Private Const ReferenceTemperature As Double = 298.15

        Private Const ReferencePressure As Double = 101325.0

        Public Overrides ReadOnly Property DisplayName As String = "Compound Subset"

        Public Overrides ReadOnly Property DisplayDescription As String =
            "Wraps another property package and lets it calculate only a subset of the compounds. The other compounds travel as inert species in the phase chosen for each one."

        ''' <summary>
        ''' Gets or sets the package that calculates the compounds of the subset. It works on proxy streams that hold
        ''' only those compounds.
        ''' </summary>
        <XmlIgnore> <JsonIgnore> Public Property InnerPackage As PropertyPackage

        ''' <summary>Gets or sets the names of the compounds that the inner package calculates.</summary>
        Public Property CompoundSubset As New List(Of String)

        ''' <summary>
        ''' Gets or sets the phase of each compound outside the subset. A compound that is not in this dictionary
        ''' goes to the phase from <see cref="DefaultExcludedCompoundPhase"/>.
        ''' </summary>
        Public Property ExcludedCompoundPhases As New Dictionary(Of String, ExcludedCompoundPhase)

        ''' <summary>
        ''' Gets or sets the mass fraction of compounds outside the subset above which a stream calculation warns
        ''' that its phase properties are approximate. Default 0.05.
        ''' </summary>
        Public Property ExcludedCompoundsWarningLimit As Double = 0.05

        ''' <summary>The compound list of a stream split into the subset and the other compounds, with its proxy.</summary>
        Private Class SubsetMap
            Public Signature As String
            Public Proxy As MaterialStream
            Public Names As String()
            Public CProps As ICompoundConstantProperties()
            Public InSubset As Boolean()
            Public SubIndex As Integer()
            Public Phases As ExcludedCompoundPhase()
            Public NSub As Integer
        End Class

        <JsonIgnore> <NonSerialized> Private _maps As ConditionalWeakTable(Of IMaterialStream, SubsetMap)

        <JsonIgnore> <NonSerialized> Private _template As MaterialStream

        <JsonIgnore> <NonSerialized> Private _addedSolids As New List(Of String)

        <JsonIgnore> <NonSerialized> Private ReadOnly _lock As New Object

        Public Sub New(ByVal comode As Boolean)
            MyBase.New(comode)
            Init()
        End Sub

        Public Sub New()
            MyBase.New()
            Init()
        End Sub

        Private Sub Init()
            ComponentName = PackageName
            ComponentDescription = DisplayDescription
            IsConfigurable = True
            _packagetype = PropertyPackages.PackageType.Miscelaneous
            With PropertyMethodsInfo
                .Vapor_Fugacity = "Inner package (subset); inert (other compounds)"
                .Vapor_Enthalpy_Entropy_CpCv = "Inner package (subset); ideal gas (other compounds)"
                .Vapor_Density = "Inner package (subset); ideal gas (other compounds)"
                .Liquid_Fugacity = "Inner package (subset); inert (other compounds)"
                .Liquid_Enthalpy_Entropy_CpCv = "Inner package (subset); ideal gas Cp + enthalpy of vaporization (other compounds)"
            End With
        End Sub

#Region "    Inner package and proxies"

        ''' <summary>
        ''' Replaces the inner package with a copy of <paramref name="template"/>.
        ''' </summary>
        Public Sub SetInnerPackage(template As PropertyPackage)
            If template Is Nothing Then
                InnerPackage = Nothing
            Else
                InnerPackage = template.Clone()
                InnerPackage.Flowsheet = Flowsheet
            End If
            _maps = Nothing
        End Sub

        ''' <summary>
        ''' Returns the phase in which a compound outside the subset travels.
        ''' </summary>
        Public Function GetExcludedCompoundPhase(cprop As ICompoundConstantProperties) As ExcludedCompoundPhase
            Dim ph As ExcludedCompoundPhase
            If ExcludedCompoundPhases IsNot Nothing AndAlso ExcludedCompoundPhases.TryGetValue(cprop.Name, ph) Then Return ph
            Return DefaultExcludedCompoundPhase(cprop)
        End Function

        ''' <summary>
        ''' Returns the default phase of a compound outside the subset: solid for a compound marked as solid, vapor
        ''' when the normal boiling point is below 25 °C, and liquid otherwise.
        ''' </summary>
        Public Shared Function DefaultExcludedCompoundPhase(cprop As ICompoundConstantProperties) As ExcludedCompoundPhase
            If cprop Is Nothing Then Return ExcludedCompoundPhase.Liquid
            If cprop.IsSolid Then Return ExcludedCompoundPhase.Solid
            If cprop.Normal_Boiling_Point > 0.0 AndAlso cprop.Normal_Boiling_Point < ReferenceTemperature Then Return ExcludedCompoundPhase.Vapor
            Return ExcludedCompoundPhase.Liquid
        End Function

        Private Function GetInner() As PropertyPackage
            If InnerPackage Is Nothing Then
                Throw New Exception(L10n.T("{0}: choose the property package that calculates the compound subset.", Tag))
            End If
            If InnerPackage.Flowsheet IsNot Flowsheet Then InnerPackage.Flowsheet = Flowsheet
            Return InnerPackage
        End Function

        ''' <summary>
        ''' The stream whose compound list the vector routines follow: the current stream, or a stream with every
        ''' compound of the flowsheet when there isn't a current stream.
        ''' </summary>
        Private Function HostStream() As IMaterialStream
            If m_ms IsNot Nothing Then Return m_ms
            If Flowsheet Is Nothing Then Throw New Exception(L10n.T("{0}: the package needs a stream or a flowsheet to know its compounds.", Tag))
            If _template Is Nothing OrElse _template.Phases(0).Compounds.Count <> Flowsheet.SelectedCompounds.Count Then
                _template = New MaterialStream()
                For Each ph In _template.Phases.Values
                    For Each c In Flowsheet.SelectedCompounds.Values
                        ph.Compounds.Add(c.Name, New BaseClasses.Compound(c.Name, "") With {.ConstantProperties = c})
                    Next
                Next
            End If
            Return _template
        End Function

        Private Function Signature(host As IMaterialStream) As String
            Dim sb As New Text.StringBuilder()
            For Each cname In host.Phases(0).Compounds.Keys
                sb.Append(cname).Append(If(CompoundSubset.Contains(cname), "+", "-"))
                If Not CompoundSubset.Contains(cname) Then sb.Append(CInt(GetExcludedCompoundPhase(host.Phases(0).Compounds(cname).ConstantProperties)))
                sb.Append("|"c)
            Next
            sb.Append(If(InnerPackage IsNot Nothing, InnerPackage.UniqueID, ""))
            Return sb.ToString()
        End Function

        ''' <summary>Returns the split of a stream's compounds and its proxy, building them when the settings change.</summary>
        Private Function GetMap(host As IMaterialStream) As SubsetMap

            If _maps Is Nothing Then _maps = New ConditionalWeakTable(Of IMaterialStream, SubsetMap)

            Dim sig = Signature(host)
            Dim map As SubsetMap = Nothing
            If _maps.TryGetValue(host, map) Then
                If map.Signature = sig Then Return map
                _maps.Remove(host)
            End If

            Dim inner = GetInner()

            map = New SubsetMap With {.Signature = sig}
            Dim n = host.Phases(0).Compounds.Count
            map.Names = host.Phases(0).Compounds.Keys.ToArray()
            map.CProps = host.Phases(0).Compounds.Values.Select(Function(c) c.ConstantProperties).ToArray()
            ReDim map.InSubset(n - 1)
            ReDim map.SubIndex(n - 1)
            ReDim map.Phases(n - 1)
            Dim j As Integer = 0
            For i = 0 To n - 1
                map.InSubset(i) = CompoundSubset.Contains(map.Names(i))
                If map.InSubset(i) Then
                    map.SubIndex(i) = j
                    j += 1
                Else
                    map.SubIndex(i) = -1
                    map.Phases(i) = GetExcludedCompoundPhase(map.CProps(i))
                End If
            Next
            map.NSub = j

            If map.NSub = 0 Then
                Throw New Exception(L10n.T("{0}: the compound subset doesn't include any compound of the stream.", Tag))
            End If

            Dim proxy As New MaterialStream()
            proxy.Name = host.Name & "_subset"
            proxy.PropertyPackage = inner
            For Each ph In proxy.Phases.Values
                For i = 0 To n - 1
                    If map.InSubset(i) Then
                        ph.Compounds.Add(map.Names(i), New BaseClasses.Compound(map.Names(i), "") With {.ConstantProperties = map.CProps(i)})
                    End If
                Next
            Next
            If host.FlowSheet IsNot Nothing Then proxy.SetFlowsheet(host.FlowSheet)
            map.Proxy = proxy

            _maps.Add(host, map)

            Return map

        End Function

        ''' <summary>
        ''' Copies the temperature, the pressure and the overall composition of the subset to the proxy and makes the
        ''' proxy the inner package's current stream.
        ''' </summary>
        Private Function PrepareInner(host As IMaterialStream, map As SubsetMap) As PropertyPackage

            Dim inner = GetInner()
            Dim proxy = map.Proxy

            With proxy.Phases(0).Properties
                .temperature = host.Phases(0).Properties.temperature
                .pressure = host.Phases(0).Properties.pressure
            End With

            Dim sum As Double = 0.0
            For i = 0 To map.Names.Length - 1
                If map.InSubset(i) Then sum += host.Phases(0).Compounds(map.Names(i)).MoleFraction.GetValueOrDefault()
            Next
            For i = 0 To map.Names.Length - 1
                If Not map.InSubset(i) Then Continue For
                Dim z = host.Phases(0).Compounds(map.Names(i)).MoleFraction.GetValueOrDefault()
                proxy.Phases(0).Compounds(map.Names(i)).MoleFraction = If(sum > 0.0, z / sum, 1.0 / map.NSub)
            Next

            If inner.CurrentMaterialStream IsNot proxy Then inner.CurrentMaterialStream = proxy

            Return inner

        End Function

        ''' <summary>
        ''' Copies the whole state of a stream to its proxy: compositions, flows, phase fractions and phase properties
        ''' on the subset basis.
        ''' </summary>
        Private Sub CopyStreamToProxy(real As IMaterialStream, map As SubsetMap)

            Dim proxy = map.Proxy

            proxy.AssignProps(real)
            proxy.SpecType = real.SpecType
            proxy.AtEquilibrium = real.AtEquilibrium

            Dim xs(7), ws(7) As Double

            For Each i In real.Phases.Keys
                If i > 7 Then Continue For
                Dim rph = real.Phases(i)
                Dim pph = proxy.Phases(i)
                For Each c In pph.Compounds.Values
                    Dim rc = rph.Compounds(c.Name)
                    xs(i) += rc.MoleFraction.GetValueOrDefault()
                    ws(i) += rc.MassFraction.GetValueOrDefault()
                Next
                For Each c In pph.Compounds.Values
                    Dim rc = rph.Compounds(c.Name)
                    c.MoleFraction = If(xs(i) > 0.0, rc.MoleFraction.GetValueOrDefault() / xs(i), 0.0)
                    c.MassFraction = If(ws(i) > 0.0, rc.MassFraction.GetValueOrDefault() / ws(i), 0.0)
                    c.MolarFlow = rc.MolarFlow
                    c.MassFlow = rc.MassFlow
                    c.Kvalue = rc.Kvalue
                    c.lnKvalue = rc.lnKvalue
                Next
            Next

            For Each i In proxy.Phases.Keys
                If i > 7 Then Continue For
                Dim rp = real.Phases(i).Properties
                With proxy.Phases(i).Properties
                    .molarflow = rp.molarflow.GetValueOrDefault() * xs(i)
                    .massflow = rp.massflow.GetValueOrDefault() * ws(i)
                    If i > 0 Then
                        .molarfraction = If(xs(0) > 0.0, rp.molarfraction.GetValueOrDefault() * xs(i) / xs(0), 0.0)
                        .massfraction = If(ws(0) > 0.0, rp.massfraction.GetValueOrDefault() * ws(i) / ws(0), 0.0)
                    End If
                    Dim mw As Double = 0.0
                    For Each c In proxy.Phases(i).Compounds.Values
                        mw += c.MoleFraction.GetValueOrDefault() * c.ConstantProperties.Molar_Weight
                    Next
                    .molecularWeight = mw
                End With
            Next

        End Sub

        ''' <summary>
        ''' Splits a composition of every compound into the normalized composition of the subset and the mass
        ''' fractions of the subset and of each other compound.
        ''' </summary>
        Private Sub Split(map As SubsetMap, Vx As Array, ByRef xs As Double(), ByRef sumSubset As Double, ByRef ws As Double, ByRef we As Double())

            Dim n = map.Names.Length
            If Vx Is Nothing OrElse Vx.Length <> n Then
                Throw New Exception(L10n.T("{0}: the composition has {1} compounds, but the stream has {2}.", Tag, If(Vx Is Nothing, 0, Vx.Length), n))
            End If

            ReDim xs(map.NSub - 1)
            ReDim we(n - 1)
            sumSubset = 0.0
            Dim mwTotal As Double = 0.0, mwSubset As Double = 0.0
            For i = 0 To n - 1
                Dim v = Convert.ToDouble(Vx.GetValue(i))
                If Double.IsNaN(v) OrElse v < 0.0 Then v = 0.0
                Dim mw = map.CProps(i).Molar_Weight
                mwTotal += v * mw
                If map.InSubset(i) Then
                    xs(map.SubIndex(i)) = v
                    sumSubset += v
                    mwSubset += v * mw
                End If
            Next
            If sumSubset > 0.0 Then
                For k = 0 To map.NSub - 1
                    xs(k) /= sumSubset
                Next
            Else
                'a phase without the subset: the subset is at infinite dilution in it, at the overall composition
                Dim proxy0 = map.Proxy.Phases(0).Compounds.Values.Select(Function(c) c.MoleFraction.GetValueOrDefault()).ToArray()
                Dim s = proxy0.Sum()
                For k = 0 To map.NSub - 1
                    xs(k) = If(s > 0.0, proxy0(k) / s, 1.0 / map.NSub)
                Next
            End If
            ws = If(mwTotal > 0.0, mwSubset / mwTotal, 0.0)
            For i = 0 To n - 1
                If Not map.InSubset(i) AndAlso mwTotal > 0.0 Then
                    Dim v = Convert.ToDouble(Vx.GetValue(i))
                    If Double.IsNaN(v) OrElse v < 0.0 Then v = 0.0
                    we(i) = v * map.CProps(i).Molar_Weight / mwTotal
                End If
            Next

        End Sub

        Private Function CurrentMap(ByRef host As IMaterialStream) As SubsetMap
            host = HostStream()
            Dim map = GetMap(host)
            PrepareInner(host, map)
            Return map
        End Function

#End Region

#Region "    Compounds outside the subset"

        ''' <summary>
        ''' Integral of the ideal gas heat capacity from <paramref name="T1"/> to <paramref name="T2"/>, kJ/kg, and of
        ''' the heat capacity over temperature, kJ/[kg.K].
        ''' </summary>
        Private Sub IntegrateIdealGasCp(cprop As ICompoundConstantProperties, T1 As Double, T2 As Double, ByRef H As Double, ByRef S As Double)
            H = 0.0
            S = 0.0
            If T2 = T1 OrElse T2 <= 0.0 Then Exit Sub
            Dim nsteps As Integer = Math.Max(10, Math.Min(100, CInt(Math.Abs(T2 - T1) / 5.0)))
            Dim dT = (T2 - T1) / nsteps
            For k = 0 To nsteps - 1
                Dim Tm = T1 + (k + 0.5) * dT
                Dim cp = AUX_CPi(cprop, Tm)
                H += cp * dT
                S += cp / Tm * dT
            Next
        End Sub

        ''' <summary>Enthalpy of vaporization of a compound, kJ/kg, read through a stream that carries it.</summary>
        Private Function ExcludedHvap(cprop As ICompoundConstantProperties, T As Double) As Double
            Dim prev = m_ms
            Try
                If m_ms Is Nothing OrElse Not m_ms.Phases(0).Compounds.ContainsKey(cprop.Name) Then m_ms = HostStream()
                Dim hv = Convert.ToDouble(AUX_HVAPi(cprop.Name, T))
                If Double.IsNaN(hv) OrElse hv < 0.0 Then hv = 0.0
                Return hv
            Catch ex As Exception
                Return 0.0
            Finally
                m_ms = prev
            End Try
        End Function

        ''' <summary>Enthalpy of fusion of a compound, kJ/kg; zero when it is unknown.</summary>
        Private Shared Function ExcludedHfus(cprop As ICompoundConstantProperties) As Double
            If cprop.EnthalpyOfFusionAtTf <= 0.0 OrElse cprop.Molar_Weight <= 0.0 Then Return 0.0
            Return cprop.EnthalpyOfFusionAtTf * 1000.0 / cprop.Molar_Weight
        End Function

        ''' <summary>
        ''' Enthalpy of a compound outside the subset, kJ/kg, with the ideal gas at 298.15 K as the reference.
        ''' </summary>
        Public Function ExcludedCompoundEnthalpy(cprop As ICompoundConstantProperties, ph As ExcludedCompoundPhase, T As Double) As Double
            Dim hig As Double, sig As Double
            IntegrateIdealGasCp(cprop, ReferenceTemperature, T, hig, sig)
            Select Case ph
                Case ExcludedCompoundPhase.Vapor
                    Return hig
                Case ExcludedCompoundPhase.Liquid
                    Return hig - ExcludedHvap(cprop, T)
                Case Else
                    Return hig - ExcludedHvap(cprop, T) - ExcludedHfus(cprop)
            End Select
        End Function

        ''' <summary>
        ''' Entropy of a compound outside the subset, kJ/[kg.K], with the ideal gas at 298.15 K and 1 atm as the
        ''' reference. The entropy of mixing with the other compounds is left out.
        ''' </summary>
        Public Function ExcludedCompoundEntropy(cprop As ICompoundConstantProperties, ph As ExcludedCompoundPhase, T As Double, P As Double) As Double
            Dim hig As Double, sig As Double
            IntegrateIdealGasCp(cprop, ReferenceTemperature, T, hig, sig)
            If P > 0.0 Then sig -= 8.314 * Math.Log(P / ReferencePressure) / cprop.Molar_Weight
            Select Case ph
                Case ExcludedCompoundPhase.Vapor
                    Return sig
                Case ExcludedCompoundPhase.Liquid
                    Return sig - ExcludedHvap(cprop, T) / T
                Case Else
                    Dim Tf = If(cprop.TemperatureOfFusion > 0.0, cprop.TemperatureOfFusion, T)
                    Return sig - ExcludedHvap(cprop, T) / T - ExcludedHfus(cprop) / Tf
            End Select
        End Function

        ''' <summary>Ideal gas enthalpy and entropy of a compound, as the departure functions need them.</summary>
        Private Sub ExcludedIdealGas(cprop As ICompoundConstantProperties, T As Double, P As Double, ByRef hig As Double, ByRef sig As Double)
            IntegrateIdealGasCp(cprop, ReferenceTemperature, T, hig, sig)
            If P > 0.0 Then sig -= 8.314 * Math.Log(P / ReferencePressure) / cprop.Molar_Weight
        End Sub

        ''' <summary>Density of a compound outside the subset, kg/m3, in the phase it travels in.</summary>
        Public Function ExcludedCompoundDensity(cprop As ICompoundConstantProperties, ph As ExcludedCompoundPhase, T As Double, P As Double) As Double
            Select Case ph
                Case ExcludedCompoundPhase.Vapor
                    Return P * cprop.Molar_Weight / 1000.0 / (8.314 * T)
                Case ExcludedCompoundPhase.Solid
                    If cprop.SolidDensityAtTs > 0.0 Then Return cprop.SolidDensityAtTs
                    Return SafeLiquidDensity(cprop, T)
                Case Else
                    Return SafeLiquidDensity(cprop, T)
            End Select
        End Function

        Private Function SafeLiquidDensity(cprop As ICompoundConstantProperties, T As Double) As Double
            Try
                Dim rho = AUX_LIQDENSi(cprop, T)
                If Double.IsNaN(rho) OrElse rho <= 0.0 Then Return 1000.0
                Return rho
            Catch ex As Exception
                Return 1000.0
            End Try
        End Function

        ''' <summary>Heat capacity of a compound outside the subset, kJ/[kg.K], in the phase it travels in.</summary>
        Private Function ExcludedCompoundCp(cprop As ICompoundConstantProperties, ph As ExcludedCompoundPhase, T As Double) As Double
            Try
                Select Case ph
                    Case ExcludedCompoundPhase.Vapor
                        Return AUX_CPi(cprop, T)
                    Case ExcludedCompoundPhase.Liquid
                        Dim cp = AUX_LIQ_Cpi(cprop, T)
                        If Double.IsNaN(cp) OrElse cp <= 0.0 Then cp = AUX_CPi(cprop, T)
                        Return cp
                    Case Else
                        Dim cp = AUX_SolidHeatCapacity(cprop, T)
                        If Double.IsNaN(cp) OrElse cp <= 0.0 Then cp = AUX_CPi(cprop, T)
                        Return cp
                End Select
            Catch ex As Exception
                Return AUX_CPi(cprop, T)
            End Try
        End Function

#End Region

#Region "    Thermodynamic routines"

        Public Overrides Function SupportsComponent(ByVal comp As Interfaces.ICompoundConstantProperties) As Boolean
            Return True
        End Function

        Public Overrides ReadOnly Property MobileCompatible As Boolean
            Get
                Return False
            End Get
        End Property

        ''' <summary>
        ''' Keeps the compounds that travel as solids in the forced solids list, so the flash puts them in the solid
        ''' phase.
        ''' </summary>
        Public Overrides Sub RunPostMaterialStreamSetRoutine()
            MyBase.RunPostMaterialStreamSetRoutine()
            If m_ms Is Nothing Then Exit Sub
            Dim solids As New List(Of String)
            For Each c In m_ms.Phases(0).Compounds.Values
                If Not CompoundSubset.Contains(c.Name) AndAlso GetExcludedCompoundPhase(c.ConstantProperties) = ExcludedCompoundPhase.Solid Then solids.Add(c.Name)
            Next
            For Each s In _addedSolids.ToList()
                If Not solids.Contains(s) Then
                    ForcedSolids.Remove(s)
                    _addedSolids.Remove(s)
                End If
            Next
            For Each s In solids
                If Not ForcedSolids.Contains(s) Then
                    ForcedSolids.Add(s)
                    _addedSolids.Add(s)
                End If
            Next
        End Sub

        Public Overrides Function DW_CalcEnthalpy(ByVal Vx As Array, ByVal T As Double, ByVal P As Double, ByVal st As State) As Double
            SyncLock _lock
                Dim host As IMaterialStream = Nothing
                Dim map = CurrentMap(host)
                Dim xs As Double() = Nothing, we As Double() = Nothing, sumS, ws As Double
                Split(map, Vx, xs, sumS, ws, we)
                Dim h As Double = 0.0
                If ws > 0.0 Then h = ws * GetInner().DW_CalcEnthalpy(xs, T, P, st)
                For i = 0 To we.Length - 1
                    If we(i) > 0.0 Then h += we(i) * ExcludedCompoundEnthalpy(map.CProps(i), map.Phases(i), T)
                Next
                Return h
            End SyncLock
        End Function

        Public Overrides Function DW_CalcEnthalpyDeparture(ByVal Vx As Array, ByVal T As Double, ByVal P As Double, ByVal st As State) As Double
            SyncLock _lock
                Dim host As IMaterialStream = Nothing
                Dim map = CurrentMap(host)
                Dim xs As Double() = Nothing, we As Double() = Nothing, sumS, ws As Double
                Split(map, Vx, xs, sumS, ws, we)
                Dim h As Double = 0.0
                If ws > 0.0 Then h = ws * GetInner().DW_CalcEnthalpyDeparture(xs, T, P, st)
                For i = 0 To we.Length - 1
                    If we(i) > 0.0 Then
                        Dim hig, sig As Double
                        ExcludedIdealGas(map.CProps(i), T, P, hig, sig)
                        h += we(i) * (ExcludedCompoundEnthalpy(map.CProps(i), map.Phases(i), T) - hig)
                    End If
                Next
                Return h
            End SyncLock
        End Function

        Public Overrides Function DW_CalcEntropy(ByVal Vx As Array, ByVal T As Double, ByVal P As Double, ByVal st As State) As Double
            SyncLock _lock
                Dim host As IMaterialStream = Nothing
                Dim map = CurrentMap(host)
                Dim xs As Double() = Nothing, we As Double() = Nothing, sumS, ws As Double
                Split(map, Vx, xs, sumS, ws, we)
                Dim s As Double = 0.0
                If ws > 0.0 Then s = ws * GetInner().DW_CalcEntropy(xs, T, P, st)
                For i = 0 To we.Length - 1
                    If we(i) > 0.0 Then s += we(i) * ExcludedCompoundEntropy(map.CProps(i), map.Phases(i), T, P)
                Next
                Return s
            End SyncLock
        End Function

        Public Overrides Function DW_CalcEntropyDeparture(ByVal Vx As Array, ByVal T As Double, ByVal P As Double, ByVal st As State) As Double
            SyncLock _lock
                Dim host As IMaterialStream = Nothing
                Dim map = CurrentMap(host)
                Dim xs As Double() = Nothing, we As Double() = Nothing, sumS, ws As Double
                Split(map, Vx, xs, sumS, ws, we)
                Dim s As Double = 0.0
                If ws > 0.0 Then s = ws * GetInner().DW_CalcEntropyDeparture(xs, T, P, st)
                For i = 0 To we.Length - 1
                    If we(i) > 0.0 Then
                        Dim hig, sig As Double
                        ExcludedIdealGas(map.CProps(i), T, P, hig, sig)
                        s += we(i) * (ExcludedCompoundEntropy(map.CProps(i), map.Phases(i), T, P) - sig)
                    End If
                Next
                Return s
            End SyncLock
        End Function

        ''' <summary>
        ''' Fugacity coefficients of every compound: the inner package's for the subset, at the composition of the
        ''' subset alone, and constant values for the other compounds that keep each one in its own phase.
        ''' </summary>
        Public Overrides Function DW_CalcFugCoeff(ByVal Vx As Array, ByVal T As Double, ByVal P As Double, ByVal st As State) As Double()
            SyncLock _lock
                Dim host As IMaterialStream = Nothing
                Dim map = CurrentMap(host)
                Dim xs As Double() = Nothing, we As Double() = Nothing, sumS, ws As Double
                Split(map, Vx, xs, sumS, ws, we)
                Dim phis = GetInner().DW_CalcFugCoeff(xs, T, P, st)
                Dim n = map.Names.Length
                Dim phi(n - 1) As Double
                For i = 0 To n - 1
                    If map.InSubset(i) Then
                        phi(i) = phis(map.SubIndex(i))
                    ElseIf st = State.Vapor Then
                        phi(i) = 1.0
                    ElseIf map.Phases(i) = ExcludedCompoundPhase.Vapor Then
                        phi(i) = ExcludedKValue
                    Else
                        phi(i) = 1.0 / ExcludedKValue
                    End If
                Next
                Return phi
            End SyncLock
        End Function

        Public Overrides Function AUX_Z(Vx() As Double, T As Double, P As Double, state As PhaseName) As Double
            SyncLock _lock
                Dim host As IMaterialStream = Nothing
                Dim map = CurrentMap(host)
                Dim xs As Double() = Nothing, we As Double() = Nothing, sumS, ws As Double
                Split(map, Vx, xs, sumS, ws, we)
                Dim z As Double = 0.0
                If sumS > 0.0 Then z = sumS * GetInner().AUX_Z(xs, T, P, state)
                Dim total = Vx.Sum()
                For i = 0 To Vx.Length - 1
                    If map.InSubset(i) OrElse Vx(i) <= 0.0 Then Continue For
                    Dim ph = If(state = PhaseName.Vapor, ExcludedCompoundPhase.Vapor, map.Phases(i))
                    Dim rho = ExcludedCompoundDensity(map.CProps(i), ph, T, P)
                    Dim zi = P * map.CProps(i).Molar_Weight / 1000.0 / (rho * 8.314 * T)
                    z += Vx(i) / If(total > 0.0, total, 1.0) * zi
                Next
                Return z
            End SyncLock
        End Function

        Public Overrides Function AUX_VAPDENS(ByVal T As Double, ByVal P As Double) As Double
            Return PhaseDensityWithExcluded(2, T, P,
                                            Function(inner) inner.AUX_VAPDENS(T, P))
        End Function

        ''' <summary>
        ''' Density of a phase of the current stream: the inner package's density of the subset, plus the volume of
        ''' the other compounds.
        ''' </summary>
        Private Function PhaseDensityWithExcluded(phaseID As Integer, T As Double, P As Double, subsetDensity As Func(Of PropertyPackage, Double)) As Double
            SyncLock _lock
                Dim real = CurrentMaterialStream
                Dim map = GetMap(real)
                Dim inner = PrepareInner(real, map)
                CopyStreamToProxy(real, map)
                Dim ws As Double = 0.0
                Dim vol As Double = 0.0
                For i = 0 To map.Names.Length - 1
                    Dim w = real.Phases(phaseID).Compounds(map.Names(i)).MassFraction.GetValueOrDefault()
                    If map.InSubset(i) Then
                        ws += w
                    ElseIf w > 0.0 Then
                        vol += w / ExcludedCompoundDensity(map.CProps(i), If(phaseID = 2, ExcludedCompoundPhase.Vapor, map.Phases(i)), T, P)
                    End If
                Next
                If ws > 0.0 Then
                    Dim rhos = subsetDensity(inner)
                    If rhos > 0.0 Then vol += ws / rhos
                End If
                Return If(vol > 0.0, 1.0 / vol, 0.0)
            End SyncLock
        End Function

        Public Overrides Sub DW_CalcCompPartialVolume(ByVal phase As Phase, ByVal T As Double, ByVal P As Double)
            SyncLock _lock
                Dim real = CurrentMaterialStream
                Dim map = GetMap(real)
                Dim inner = PrepareInner(real, map)
                CopyStreamToProxy(real, map)
                Dim phaseID = RET_PHASEID(phase)
                Try
                    inner.DW_CalcCompPartialVolume(phase, T, P)
                Catch ex As Exception
                End Try
                For i = 0 To map.Names.Length - 1
                    Dim rc = real.Phases(phaseID).Compounds(map.Names(i))
                    If map.InSubset(i) Then
                        rc.PartialVolume = map.Proxy.Phases(phaseID).Compounds(map.Names(i)).PartialVolume
                    ElseIf phase = Phase.Vapor Then
                        rc.PartialVolume = 8.314 * T / P
                    Else
                        rc.PartialVolume = map.CProps(i).Molar_Weight / ExcludedCompoundDensity(map.CProps(i), map.Phases(i), T, P)
                    End If
                Next
            End SyncLock
        End Sub

        Public Overrides Sub DW_CalcProp(ByVal [property] As String, ByVal phase As Phase)
            DW_CalcPhaseProps(phase)
        End Sub

        ''' <summary>
        ''' Calculates the properties of a phase: the inner package calculates the subset on the proxy, and the other
        ''' compounds are added to the flows, the enthalpy, the entropy, the density and the heat capacity.
        ''' </summary>
        Public Overrides Sub DW_CalcPhaseProps(ByVal Phase As Phase)

            SyncLock _lock

                Dim real = CurrentMaterialStream
                Dim map = GetMap(real)
                Dim phaseID = RET_PHASEID(Phase)
                Dim T = real.Phases(0).Properties.temperature.GetValueOrDefault()
                Dim P = real.Phases(0).Properties.pressure.GetValueOrDefault()
                Dim rph = real.Phases(phaseID)

                If phaseID > 0 Then
                    rph.Properties.molarflow = real.Phases(0).Properties.molarflow.GetValueOrDefault() * rph.Properties.molarfraction.GetValueOrDefault()
                    rph.Properties.massflow = rph.Properties.molarflow.GetValueOrDefault() * AUX_MMM(Phase) / 1000.0
                End If

                Dim xsum As Double = 0.0, wsum As Double = 0.0
                For i = 0 To map.Names.Length - 1
                    If map.InSubset(i) Then
                        xsum += rph.Compounds(map.Names(i)).MoleFraction.GetValueOrDefault()
                        wsum += rph.Compounds(map.Names(i)).MassFraction.GetValueOrDefault()
                    End If
                Next

                'the excluded compounds of the phase, by the phase they travel in (the vapor holds the vapor ones)
                Dim phaseOf = Function(i As Integer) As ExcludedCompoundPhase
                                  If phaseID = 2 Then Return ExcludedCompoundPhase.Vapor
                                  If phaseID = 7 Then Return ExcludedCompoundPhase.Solid
                                  Return map.Phases(i)
                              End Function

                Dim Hs, Ss, Cps, Cvs, rhos, visc, cond As Double
                Dim hasSubset = xsum > 1.0E-12

                If hasSubset Then
                    Dim inner = PrepareInner(real, map)
                    CopyStreamToProxy(real, map)
                    inner.DW_CalcPhaseProps(Phase)
                    Dim pp = map.Proxy.Phases(phaseID).Properties
                    Hs = pp.enthalpy.GetValueOrDefault()
                    Ss = pp.entropy.GetValueOrDefault()
                    Cps = pp.heatCapacityCp.GetValueOrDefault()
                    Cvs = pp.heatCapacityCv.GetValueOrDefault()
                    rhos = pp.density.GetValueOrDefault()
                    visc = pp.viscosity.GetValueOrDefault()
                    cond = pp.thermalConductivity.GetValueOrDefault()
                    'everything else the inner package sets (surface tension, speed of sound, pH...) comes as it is
                    Dim flows = (rph.Properties.molarflow, rph.Properties.massflow, rph.Properties.molarfraction, rph.Properties.massfraction)
                    For Each prop In pp.GetType().GetProperties()
                        If prop.CanRead AndAlso prop.CanWrite Then prop.SetValue(rph.Properties, prop.GetValue(pp))
                    Next
                    rph.Properties.molarflow = flows.Item1
                    rph.Properties.massflow = flows.Item2
                    rph.Properties.molarfraction = flows.Item3
                    rph.Properties.massfraction = flows.Item4
                    For i = 0 To map.Names.Length - 1
                        If map.InSubset(i) Then
                            Dim pc = map.Proxy.Phases(phaseID).Compounds(map.Names(i))
                            Dim rc = rph.Compounds(map.Names(i))
                            rc.FugacityCoeff = pc.FugacityCoeff
                            rc.ActivityCoeff = pc.ActivityCoeff
                        End If
                    Next
                End If

                Dim H As Double = wsum * Hs, S As Double = wsum * Ss
                Dim Cp As Double = wsum * Cps, Cv As Double = wsum * Cvs
                Dim vol As Double = If(hasSubset AndAlso rhos > 0.0, wsum / rhos, 0.0)
                For i = 0 To map.Names.Length - 1
                    If map.InSubset(i) Then Continue For
                    Dim rc = rph.Compounds(map.Names(i))
                    Dim w = rc.MassFraction.GetValueOrDefault()
                    Dim ph = phaseOf(i)
                    If phaseID = 2 Then
                        rc.FugacityCoeff = 1.0
                    Else
                        rc.FugacityCoeff = If(map.Phases(i) = ExcludedCompoundPhase.Vapor, ExcludedKValue, 1.0 / ExcludedKValue)
                    End If
                    rc.ActivityCoeff = 1.0
                    If w <= 0.0 Then Continue For
                    H += w * ExcludedCompoundEnthalpy(map.CProps(i), map.Phases(i), T)
                    S += w * ExcludedCompoundEntropy(map.CProps(i), map.Phases(i), T, P)
                    Dim cpi = ExcludedCompoundCp(map.CProps(i), ph, T)
                    Cp += w * cpi
                    Cv += w * If(ph = ExcludedCompoundPhase.Vapor, cpi - 8.314 / map.CProps(i).Molar_Weight, cpi)
                    vol += w / ExcludedCompoundDensity(map.CProps(i), ph, T, P)
                Next

                With rph.Properties
                    .temperature = T
                    .pressure = P
                    .molecularWeight = AUX_MMM(Phase)
                    .enthalpy = H
                    .entropy = S
                    .molar_enthalpy = H * .molecularWeight.GetValueOrDefault()
                    .molar_entropy = S * .molecularWeight.GetValueOrDefault()
                    .heatCapacityCp = Cp
                    .heatCapacityCv = Cv
                    If vol > 0.0 Then .density = 1.0 / vol
                    Dim rho = .density.GetValueOrDefault()
                    If rho > 0.0 Then
                        .compressibilityFactor = P * .molecularWeight.GetValueOrDefault() / 1000.0 / (rho * 8.314 * T)
                        If .massflow.HasValue Then .volumetric_flow = .massflow.GetValueOrDefault() / rho
                    End If
                    If Not hasSubset Then
                        'only compounds outside the subset: generic correlations of the base package
                        Try
                            If phaseID = 2 Then
                                .viscosity = AUX_VAPVISCm(T, rho, .molecularWeight.GetValueOrDefault())
                                .thermalConductivity = AUX_CONDTG(T, P)
                            ElseIf phaseID <> 7 Then
                                .viscosity = AUX_LIQVISCm(T, P, phaseID)
                                .thermalConductivity = AUX_CONDTL(T, phaseID)
                            End If
                        Catch ex As Exception
                        End Try
                    End If
                    If rho > 0.0 AndAlso .viscosity.HasValue Then .kinematic_viscosity = .viscosity.GetValueOrDefault() / rho
                End With

                If phaseID > 0 Then
                    Try
                        DW_CalcCompVolFlow(phaseID)
                    Catch ex As Exception
                    End Try
                End If

            End SyncLock

        End Sub

        ''' <summary>Warns when the compounds outside the subset are a large share of the stream.</summary>
        Public Overrides Sub DW_CalcOverallProps()
            MyBase.DW_CalcOverallProps()
            Dim real = CurrentMaterialStream
            If real Is Nothing OrElse real.FlowSheet Is Nothing Then Exit Sub
            Dim we As Double = 0.0
            For Each c In real.Phases(0).Compounds.Values
                If Not CompoundSubset.Contains(c.Name) Then we += c.MassFraction.GetValueOrDefault()
            Next
            If we > ExcludedCompoundsWarningLimit Then
                Dim tagStream = If(real.GraphicObject IsNot Nothing, real.GraphicObject.Tag, real.Name)
                real.FlowSheet.ShowMessage(L10n.T("{0}: {1} % of the mass is in compounds outside the compound subset of property package {2}, so the phase properties of the stream are approximate.", tagStream, (we * 100).ToString("N1"), Tag), IFlowsheet.MessageType.Warning)
            End If
        End Sub

#End Region

#Region "    Editors"

        Public Overrides Sub DisplayEditingForm()
            ShowSubsetEditor()
        End Sub

        Public Overrides Sub DisplayGroupedEditingForm()
            ShowSubsetEditor()
        End Sub

        ''' <summary>Opens the editor of the subset. Does nothing where the editors are not built.</summary>
        Partial Private Sub ShowSubsetEditor()
        End Sub

#End Region

#Region "    Persistence"

        Public Overrides Function SaveData() As List(Of XElement)

            Dim elements = MyBase.SaveData()
            Dim ci = Globalization.CultureInfo.InvariantCulture

            Dim xel As New XElement("CompoundSubset", New XAttribute("WarningLimit", ExcludedCompoundsWarningLimit.ToString(ci)))
            For Each c In CompoundSubset
                xel.Add(New XElement("Compound", New XAttribute("Name", c)))
            Next
            For Each kvp In ExcludedCompoundPhases
                xel.Add(New XElement("ExcludedCompound", New XAttribute("Name", kvp.Key), New XAttribute("Phase", kvp.Value.ToString())))
            Next
            elements.Add(xel)

            If InnerPackage IsNot Nothing Then
                Dim inner As New XElement("InnerPackage", New XAttribute("Type", InnerPackage.GetType().FullName))
                For Each e In InnerPackage.SaveData()
                    inner.Add(e)
                Next
                elements.Add(inner)
            End If

            Return elements

        End Function

        Public Overrides Function LoadData(data As List(Of XElement)) As Boolean

            MyBase.LoadData(data)

            Dim xel = data.FirstOrDefault(Function(e) e.Name = "CompoundSubset")
            If xel IsNot Nothing Then
                Dim wl = xel.Attribute("WarningLimit")
                If wl IsNot Nothing Then ExcludedCompoundsWarningLimit = Double.Parse(wl.Value, Globalization.CultureInfo.InvariantCulture)
                CompoundSubset = xel.Elements("Compound").Select(Function(e) e.Attribute("Name").Value).ToList()
                ExcludedCompoundPhases = New Dictionary(Of String, ExcludedCompoundPhase)
                For Each e In xel.Elements("ExcludedCompound")
                    Dim ph As ExcludedCompoundPhase
                    If [Enum].TryParse(e.Attribute("Phase").Value, ph) Then ExcludedCompoundPhases(e.Attribute("Name").Value) = ph
                Next
            End If

            Dim innerEl = data.FirstOrDefault(Function(e) e.Name = "InnerPackage")
            If innerEl IsNot Nothing Then
                Dim typeName = innerEl.Attribute("Type").Value
                Dim t As Type = Nothing
                For Each asm In AppDomain.CurrentDomain.GetAssemblies()
                    Try
                        t = asm.GetType(typeName, False)
                    Catch ex As Exception
                    End Try
                    If t IsNot Nothing Then Exit For
                Next
                If t Is Nothing Then
                    Throw New Exception(L10n.T("{0}: the property package {1} that calculates the compound subset isn't available.", ComponentName, typeName))
                End If
                InnerPackage = DirectCast(Activator.CreateInstance(t), PropertyPackage)
                InnerPackage.LoadData(innerEl.Elements().ToList())
            End If

            _maps = Nothing

            Return True

        End Function

#End Region

    End Class

End Namespace
