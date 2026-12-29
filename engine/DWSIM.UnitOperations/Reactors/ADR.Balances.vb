'    Phase equilibrium and source terms of the axial dispersion reactor
'    This file is part of DWSIM, distributed under the GNU GPL v3 or later.

Option Strict On

Imports DWSIM.Interfaces.Enums
Imports DWSIM.Localization
Imports DWSIM.Thermodynamics.BaseClasses
Imports DWSIM.Thermodynamics.Streams

Namespace Reactors

    Partial Public Class Reactor_ADR

        ''' <summary>
        ''' State for one solve. The solver transports the molar flow of each
        ''' participating compound divided by the total inlet molar flow. The
        ''' optional last variable is the scaled change in total enthalpy flow,
        ''' including formation. For an adiabatic reactor this change is zero.
        ''' </summary>
        Private NotInheritable Class AxialBalances

            Public ReadOnly Names As List(Of String)
            Public ReadOnly Inlet As Double()
            Public ReadOnly SpaceTime, InletPe, Dispersion, Area As Double

            Private ReadOnly reactor As Reactor_ADR
            Private ReadOnly feed, local As MaterialStream
            Private ReadOnly active As List(Of Reaction)
            Private ReadOnly indices As Dictionary(Of String, Integer)
            Private ReadOnly formation As Double()
            Private ReadOnly total, inert As Double
            Private ReadOnly fixedTemperature As Boolean
            Private ReadOnly temperatureRise, heatInput, dutyScale As Double

            Public Sub New(owner As Reactor_ADR, input As MaterialStream, working As MaterialStream, reactions As List(Of Reaction))
                reactor = owner
                feed = input
                local = working
                active = reactions
                SpaceTime = owner.Volume * owner.CatalystVoidFraction / feed.GetVolumetricFlow()
                Dim velocityLength = owner.Length * owner.Length / SpaceTime
                If owner.DispersionMode = DispersionSpecification.PecletNumber Then
                    InletPe = owner.PecletNumber
                    Dispersion = velocityLength / InletPe
                Else
                    Dispersion = owner.AxialDispersionCoefficient
                    InletPe = If(Dispersion = 0.0, Double.PositiveInfinity, velocityLength / Dispersion)
                End If
                If Not Positive(SpaceTime) OrElse Not Positive(velocityLength) OrElse Not Finite(Dispersion) OrElse
                   (Dispersion = 0.0 AndAlso owner.DispersionMode = DispersionSpecification.PecletNumber) OrElse
                   (Dispersion > 0.0 AndAlso Not Positive(InletPe)) Then
                    Throw New ArgumentException(L10n.T("Check the reactor dimensions, feed flow and dispersion specification."))
                End If

                Dim mode = owner.ReactorOperationMode
                If mode = OperationMode.HeatExchange Then Area = owner.ExchangeArea()
                If mode = OperationMode.NonIsothermalNonAdiabatic Then heatInput = owner.GetInletEnergyStream(1).EnergyFlow.Value
                fixedTemperature = mode = OperationMode.Isothermic OrElse mode = OperationMode.OutletTemperature
                If mode = OperationMode.OutletTemperature Then temperatureRise = owner.OutletTemperature - feed.GetTemperature()
                Dim solveDuty = mode = OperationMode.NonIsothermalNonAdiabatic OrElse mode = OperationMode.HeatExchange

                Names = active.SelectMany(Function(r) r.Components.Keys).Distinct().ToList()
                indices = Names.Select(Function(name, index) New With {name, index}).ToDictionary(Function(p) p.name, Function(p) p.index)
                Inlet = New Double(Names.Count - 1 + If(solveDuty, 1, 0)) {}
                formation = New Double(Names.Count - 1) {}
                total = feed.GetMolarFlow()
                ' A characteristic specific duty of 10 kJ/mol keeps the energy
                ' variable on the same scale as the normalized species flows.
                dutyScale = Math.Max(Math.Abs(heatInput), 10.0 * total)
                For Each c In feed.Phases(0).Compounds.Values
                    Dim k As Integer
                    If indices.TryGetValue(c.Name, k) Then
                        Inlet(k) = c.MolarFlow.GetValueOrDefault() / total
                        formation(k) = owner.FormationEnthalpy(c.ConstantProperties) / 1000.0
                    Else
                        inert += c.MolarFlow.GetValueOrDefault()
                    End If
                Next
            End Sub

            Private Function FormationChange(y As Double()) As Double
                Dim change = 0.0
                For k = 0 To Names.Count - 1
                    change += total * (y(k) - Inlet(k)) * formation(k)
                Next
                Return change
            End Function

            Public Function OutletDuty(y As Double()) As Double
                If fixedTemperature Then
                    Return local.GetMassEnthalpy() * local.GetMassFlow() -
                           feed.GetMassEnthalpy() * feed.GetMassFlow() + FormationChange(y)
                End If
                Return If(y.Length > Names.Count, y(Names.Count) * dutyScale, 0.0)
            End Function

            Public Sub Flash(x As Double, y As Double())
                Dim molarFlow = inert
                For k = 0 To Names.Count - 1
                    molarFlow += total * y(k)
                Next
                If Not Positive(molarFlow) Then Throw New InvalidOperationException(L10n.T("The local molar flow must be positive."))
                Dim massFlow = 0.0
                For Each c In local.Phases(0).Compounds.Values
                    Dim k As Integer
                    Dim flow = If(indices.TryGetValue(c.Name, k), total * y(k), feed.Phases(0).Compounds(c.Name).MolarFlow.GetValueOrDefault())
                    c.MoleFraction = flow / molarFlow
                    massFlow += flow * c.ConstantProperties.Molar_Weight / 1000.0
                Next
                With local.Phases(0).Properties
                    .molarflow = molarFlow
                    .pressure = feed.GetPressure() - x * reactor.DeltaP.GetValueOrDefault()
                    .temperature = feed.GetTemperature() + x * temperatureRise
                    If fixedTemperature Then
                        local.SpecType = StreamSpec.Temperature_and_Pressure
                    Else
                        local.SpecType = StreamSpec.Pressure_and_Enthalpy
                        Dim duty = If(y.Length > Names.Count, y(Names.Count) * dutyScale, 0.0)
                        .enthalpy = (feed.GetMassEnthalpy() * feed.GetMassFlow() + duty - FormationChange(y)) / massFlow
                    End If
                End With
                local.Calculate(True, True)
                If Not Positive(local.GetVolumetricFlow()) OrElse Not Positive(local.GetTemperature()) Then
                    Throw New InvalidOperationException(L10n.T("The local volumetric flow and temperature must be positive."))
                End If
            End Sub

            Public Function Evaluate(x As Double, y As Double()) As AxialDispersionSolver.LocalBalance
                Flash(x, y)
                Dim source(y.Length - 1) As Double
                For Each rxn In active
                    Dim rate = reactor.ExtentRate(rxn, local)
                    For Each term In rxn.Components.Values
                        source(indices(term.CompName)) += term.StoichCoeff * rate / total
                    Next
                Next
                Select Case reactor.ReactorOperationMode
                    Case OperationMode.NonIsothermalNonAdiabatic
                        source(Names.Count) = heatInput / dutyScale
                    Case OperationMode.HeatExchange
                        source(Names.Count) = reactor.OverallHeatTransferCoefficient * Area *
                            (reactor.CoolantInletTemperature - local.GetTemperature()) / (1000.0 * dutyScale)
                End Select
                ' The bed area and Dax stay fixed as density and velocity change.
                Dim pe = InletPe * (local.GetVolumetricFlow() / feed.GetVolumetricFlow())
                Return New AxialDispersionSolver.LocalBalance With {.Source = source, .Peclet = pe}
            End Function
        End Class
    End Class
End Namespace
