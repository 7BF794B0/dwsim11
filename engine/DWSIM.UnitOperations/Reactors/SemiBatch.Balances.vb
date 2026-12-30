'    Transient balances for one semi-batch cycle
'    This file is part of DWSIM, distributed under the GNU GPL v3 or later.

Option Strict On

Imports DWSIM.Interfaces.Enums
Imports DWSIM.Localization
Imports DWSIM.Thermodynamics.BaseClasses
Imports DWSIM.Thermodynamics.Streams

Namespace Reactors

    Partial Public Class Reactor_SemiBatch

        ''' <summary>Time (s), T (K), P (Pa), fluid volume (m³), mass and cumulative dose (kg),
        ''' cumulative heat input (kJ) and vessel inventories (mol) at a reporting time.</summary>
        <Serializable> Public Class BatchPoint
            Public Property Time As Double
            Public Property Temperature As Double
            Public Property Pressure As Double
            Public Property Volume As Double
            Public Property Mass As Double
            Public Property AddedMass As Double
            ''' <summary>Instantaneous mass flow (kg/s), evaluated inside the dosing window at its boundaries.</summary>
            Public Property DosingRate As Double
            Public Property Heat As Double
            Public Property Amounts As New Dictionary(Of String, Double)
        End Class

        ''' <summary>
        ''' Integrate reaction extents, not concentrations. At every RK stage the inventory
        ''' is the initial charge plus the exact cumulative dose plus stoichiometric changes.
        ''' A private stream represents that inventory divided by the full cycle time.
        ''' Its phase volumes times the cycle time are the instantaneous reacting volumes.
        ''' </summary>
        Private NotInheritable Class BatchBalances

            Public ReadOnly Points As New List(Of BatchPoint)
            Public ReadOnly Extents As New Dictionary(Of String, Double)
            Public ReadOnly MeteredAmounts As New Dictionary(Of String, Double)
            Public ReadOnly ReactionConversions As New Dictionary(Of String, Double)
            Public ReadOnly CompoundConversions As New Dictionary(Of String, Double)
            Public Evaluations As Integer
            Public PeakVolume, PeakTemperature As Double

            Private ReadOnly reactor As Reactor_SemiBatch
            Private ReadOnly local As MaterialStream
            Private ReadOnly active As List(Of Reaction)
            Private ReadOnly names As String()
            Private ReadOnly initial, dose, amounts, weights, formation, scales As Double()
            Private ReadOnly stoich As Double(,)
            Private ReadOnly cycle, pressure, startTemperature, initialEnthalpy, doseEnthalpy, doseMass As Double
            Private ReadOnly fixedTemperature, jacket As Boolean
            Private ReadOnly absoluteTolerance As Double
            Private ReadOnly inventoryTolerance As Double()
            Private ReadOnly heatScale, specifiedHeat As Double
            Private ReadOnly rampTemperatures As New Dictionary(Of Double, Double)
            Private rampInteriorTemperature, acceptedTemperature As Double
            Private volume, heat As Double

            Public Sub New(owner As Reactor_SemiBatch, charge As MaterialStream, feed As MaterialStream,
                           working As MaterialStream, vesselPressure As Double, reactions As List(Of Reaction))
                reactor = owner
                local = working
                active = reactions
                pressure = vesselPressure
                cycle = owner.CycleTime
                absoluteTolerance = owner.RelativeTolerance * 0.00001
                startTemperature = charge.GetTemperature()
                initialEnthalpy = charge.GetMassFlow() * cycle * charge.GetMassEnthalpy()
                If feed IsNot Nothing Then
                    doseMass = feed.GetMassFlow() * cycle
                    doseEnthalpy = doseMass * feed.GetMassEnthalpy()
                End If
                fixedTemperature = owner.ReactorOperationMode = OperationMode.Isothermic OrElse
                                   owner.ReactorOperationMode = OperationMode.OutletTemperature
                jacket = owner.ReactorOperationMode = OperationMode.HeatExchange
                If owner.ReactorOperationMode = OperationMode.NonIsothermalNonAdiabatic Then
                    specifiedHeat = owner.GetInletEnergyStream(2).EnergyFlow.Value * cycle
                End If

                names = local.Phases(0).Compounds.Keys.ToArray()
                Dim last = names.Length - 1
                initial = New Double(last) {}
                dose = New Double(last) {}
                weights = New Double(last) {}
                formation = New Double(last) {}
                amounts = New Double(last) {}
                inventoryTolerance = New Double(last) {}
                For i = 0 To last
                    Dim c = charge.Phases(0).Compounds(names(i))
                    initial(i) = c.MolarFlow.GetValueOrDefault() * cycle
                    If feed IsNot Nothing Then dose(i) = feed.Phases(0).Compounds(names(i)).MolarFlow.GetValueOrDefault() * cycle
                    MeteredAmounts.Add(names(i), dose(i))
                    weights(i) = c.ConstantProperties.Molar_Weight / 1000.0
                    formation(i) = owner.FormationEnthalpy(c.ConstantProperties) / 1000.0
                Next

                Dim total = initial.Sum() + dose.Sum()
                heatScale = 10.0 * total ' 10 kJ per mole charged
                stoich = New Double(last, active.Count - 1) {}
                scales = New Double(active.Count - 1) {}
                For r = 0 To active.Count - 1
                    Dim rxn = active(r)
                    Dim reactants = 0.0, products = 0.0
                    ' Resolve even a trace reactant in an otherwise large charge.
                    scales(r) = Double.PositiveInfinity
                    For Each term In rxn.Components.Values
                        Dim i = Array.IndexOf(names, term.CompName)
                        Dim nu = term.StoichCoeff
                        stoich(i, r) = nu
                        If nu < 0 Then
                            reactants -= nu * weights(i)
                            If initial(i) + dose(i) > 0 Then scales(r) = Math.Min(scales(r), (initial(i) + dose(i)) / -nu)
                        Else
                            products += nu * weights(i)
                        End If
                    Next
                    If Not Positive(reactants) OrElse Not Positive(products) OrElse Math.Abs(products - reactants) > 0.0001 * reactants Then
                        Throw New ArgumentException(L10n.T("Reaction '{0}' does not conserve mass. Check the stoichiometric coefficients and molecular weights.", rxn.Name))
                    End If
                    If Double.IsPositiveInfinity(scales(r)) Then scales(r) = total
                    For i = 0 To last
                        inventoryTolerance(i) += Math.Abs(stoich(i, r)) * scales(r) * absoluteTolerance
                    Next
                Next
            End Sub

            ' A prescribed ramp can pass through an entire kinetic temperature range between
            ' two RK stages. Split at its exact entry and exit, independently of the plot grid.
            Private Function IntegrationStops(samples As SortedSet(Of Double)) As SortedSet(Of Double)
                If reactor.ReactorOperationMode <> OperationMode.OutletTemperature OrElse
                   reactor.OutletTemperature = startTemperature Then Return samples
                Dim change = reactor.OutletTemperature - startTemperature
                rampTemperatures(reactor.BatchDuration) = reactor.OutletTemperature
                For Each rxn In active
                    If rxn.ReactionKinetics = ReactionKinetics.PythonScript Then Continue For
                    For Each limit In {rxn.Tmin, rxn.Tmax}
                        Dim time = reactor.BatchDuration * ((limit - startTemperature) / change)
                        If time > 0 AndAlso time < reactor.BatchDuration Then rampTemperatures(time) = limit
                    Next
                Next
                Dim stops As New SortedSet(Of Double)(samples)
                stops.UnionWith(rampTemperatures.Keys)
                Return stops
            End Function

            Private Function RampTemperature(time As Double) As Double
                Dim exact As Double
                If rampTemperatures.TryGetValue(time, exact) Then Return exact
                Return startTemperature + (time / reactor.BatchDuration) * (reactor.OutletTemperature - startTemperature)
            End Function

            ' For a temperature obtained from enthalpy the crossing time is unknown. A trial
            ' ending beyond both limits needs a shorter step even if all sampled rates were zero.
            Private Function SkipsReactionWindow() As Boolean
                Dim current = local.GetTemperature()
                For Each rxn In active
                    If rxn.ReactionKinetics = ReactionKinetics.PythonScript OrElse rxn.Tmax <= rxn.Tmin Then Continue For
                    If (acceptedTemperature < rxn.Tmin AndAlso current > rxn.Tmax) OrElse
                       (acceptedTemperature > rxn.Tmax AndAlso current < rxn.Tmin) Then Return True
                Next
                Return False
            End Function

            Private Function FeedProgress(time As Double) As Double
                If doseMass = 0 OrElse time <= reactor.FeedStartTime Then Return 0
                If time >= reactor.FeedEndTime Then Return 1
                Return (time - reactor.FeedStartTime) / reactor.FeedDuration
            End Function

            ' Normalized integral of the specified feed rate. All patterns deliver
            ' exactly the same total amount, even for a very short feed window.
            Private Function FractionAdded(time As Double) As Double
                Dim u = FeedProgress(time)
                Select Case reactor.FeedMode
                    Case FeedPattern.LinearIncrease : Return u * u
                    Case FeedPattern.LinearDecrease : Return u * (2.0 - u)
                    Case Else : Return u
                End Select
            End Function

            Private Function DosingRate(time As Double) As Double
                If doseMass = 0 OrElse time < reactor.FeedStartTime OrElse time > reactor.FeedEndTime Then Return 0
                Dim mean = doseMass / reactor.FeedDuration
                Select Case reactor.FeedMode
                    Case FeedPattern.LinearIncrease : Return mean * 2.0 * FeedProgress(time)
                    Case FeedPattern.LinearDecrease : Return mean * 2.0 * (1.0 - FeedProgress(time))
                    Case Else : Return mean
                End Select
            End Function

            Private Function Flash(time As Double, state As Double(), intermediate As Boolean) As Boolean
                Dim fraction = FractionAdded(time)
                Dim mass = 0.0, moles = 0.0, formationChange = 0.0
                For i = 0 To names.Length - 1
                    Dim supplied = initial(i) + fraction * dose(i)
                    Dim change = 0.0, scale = supplied
                    For r = 0 To active.Count - 1
                        Dim term = stoich(i, r) * state(r) * scales(r)
                        change += term
                        scale += Math.Abs(term)
                    Next
                    Dim n = supplied + change
                    If Not IsFiniteValue(n) Then Return False
                    ' A negative RK weight can predict a negative trace of a new product at
                    ' startup for every step size. Only an intermediate stage can treat a
                    ' deficit within its absolute solver tolerance as zero. Check all candidate
                    ' endpoints strictly, allowing only round-off on this species' own scale.
                    If intermediate AndAlso supplied = 0 AndAlso n < 0 AndAlso n >= -inventoryTolerance(i) Then n = 0.0
                    If n < -1.0E-13 * scale Then Return False
                    If Math.Abs(n) <= 1.0E-13 * scale Then n = 0.0
                    amounts(i) = n
                    mass += n * weights(i)
                    moles += n
                    If change <> 0.0 Then formationChange += change * formation(i)
                Next
                If Not Positive(mass) OrElse Not Positive(moles) Then Return False
                For i = 0 To names.Length - 1
                    local.Phases(0).Compounds(names(i)).MoleFraction = amounts(i) / moles
                Next
                Dim reference = initialEnthalpy + fraction * doseEnthalpy - formationChange
                If Not IsFiniteValue(reference) Then Throw New ArgumentException(L10n.T("Check the feed enthalpy and the enthalpies of formation."))
                Dim progress = time / reactor.BatchDuration
                With local.Phases(0).Properties
                    .molarflow = moles / cycle
                    .pressure = pressure
                    .temperature = startTemperature
                    If fixedTemperature Then
                        local.SpecType = StreamSpec.Temperature_and_Pressure
                        If rampTemperatures.Count > 0 Then .temperature = RampTemperature(time)
                    Else
                        local.SpecType = StreamSpec.Pressure_and_Enthalpy
                        heat = If(jacket, state(active.Count) * heatScale, progress * specifiedHeat)
                        .enthalpy = (reference + heat) / mass
                    End If
                End With
                local.Calculate(True, True)
                volume = local.GetVolumetricFlow() * cycle
                If fixedTemperature Then heat = local.GetMassEnthalpy() * local.GetMassFlow() * cycle - reference
                If Not Positive(volume) OrElse Not Positive(local.GetTemperature()) OrElse Not IsFiniteValue(local.GetMassEnthalpy()) OrElse
                   Not IsFiniteValue(heat) OrElse Not IsFiniteValue(heat / cycle) Then
                    Throw New InvalidOperationException(L10n.T("The semi-batch reactor could not calculate a valid state at {0} s.", time))
                End If
                Return True
            End Function

            Private Function Derivatives(time As Double, state As Double(), intermediate As Boolean) As Double()
                reactor.FlowSheet.CheckStatus()
                If Evaluations >= reactor.MaximumEvaluations Then
                    Throw New InvalidOperationException(L10n.N(
                        "The semi-batch reactor reached the limit of {0} rate evaluation at {1} s. Check the kinetics or raise the limit.",
                        "The semi-batch reactor reached the limit of {0} rate evaluations at {1} s. Check the kinetics or raise the limit.",
                        reactor.MaximumEvaluations, reactor.MaximumEvaluations, time))
                End If
                Evaluations += 1
                Dim rates(state.Length - 1) As Double
                If Not Flash(time, state, intermediate) OrElse
                   (Not fixedTemperature AndAlso Not intermediate AndAlso SkipsReactionWindow()) Then
                    rates(0) = Double.NaN ' DormandPrince45 will retry from the last accepted state.
                    Return rates
                End If
                For r = 0 To active.Count - 1
                    Dim rxn = active(r)
                    ' Take the one-sided rate at a switch. Use the actual stage temperature for kinetics.
                    If rampTemperatures.Count > 0 AndAlso rxn.ReactionKinetics <> ReactionKinetics.PythonScript AndAlso
                       (rampInteriorTemperature < rxn.Tmin OrElse rampInteriorTemperature > rxn.Tmax) Then Continue For
                    rates(r) = reactor.LocalExtentRate(rxn, local, volume, reactor.CatalystAmount) / scales(r)
                Next
                If jacket Then
                    rates(active.Count) = reactor.OverallHeatTransferCoefficient * reactor.HeatExchangeArea *
                        (reactor.CoolantInletTemperature - local.GetTemperature()) / (1000.0 * heatScale)
                End If
                Return rates
            End Function

            ' The last RK stage has already flashed this accepted endpoint. Never use a rejected
            ' trial to check the capacity or let the reporting grid hide an intermediate peak.
            Private Sub CheckEndpoint(time As Double, state As Double())
                acceptedTemperature = local.GetTemperature()
                PeakVolume = Math.Max(PeakVolume, volume)
                PeakTemperature = Math.Max(PeakTemperature, acceptedTemperature)
                If reactor.Volume > 0 AndAlso volume > reactor.Volume * (1.0 + 1.0E-10) Then
                    Throw New InvalidOperationException(L10n.T("At {0} s the fluid volume is {1} m³, exceeding the vessel capacity of {2} m³.",
                                                               time, volume, reactor.Volume))
                End If
            End Sub

            Private Sub Record(time As Double)
                Dim point As New BatchPoint With {.Time = time, .Temperature = local.GetTemperature(), .Pressure = pressure,
                    .Volume = volume, .Heat = heat, .Mass = local.GetMassFlow() * cycle, .AddedMass = FractionAdded(time) * doseMass,
                    .DosingRate = DosingRate(time)}
                If Not IsFiniteValue(point.DosingRate) Then
                    Throw New ArgumentException(L10n.T("Check the metered flow rate and feed duration."))
                End If
                For i = 0 To names.Length - 1
                    point.Amounts.Add(names(i), amounts(i))
                Next
                Points.Add(point)
            End Sub

            Public Sub Solve()
                ' Stop at both switching times even when they fall between requested samples.
                Dim times As New SortedSet(Of Double) From {reactor.BatchDuration}
                If doseMass > 0 Then
                    times.Add(reactor.FeedStartTime)
                    times.Add(reactor.FeedEndTime)
                End If
                For i = 1 To reactor.ProfileIntervals - 1
                    Dim sample = reactor.BatchDuration * (i / reactor.ProfileIntervals)
                    If doseMass > 0 AndAlso (SameTime(sample, reactor.FeedStartTime) OrElse SameTime(sample, reactor.FeedEndTime)) Then Continue For
                    times.Add(sample)
                Next
                Dim stops = IntegrationStops(times)
                Dim state(active.Count - 1 + If(jacket, 1, 0)) As Double
                Dim start = 0.0
                If Not Flash(start, state, False) Then
                    Throw New InvalidOperationException(L10n.T("The calculated inventory is invalid at {0} s. Check the reaction rates.", start))
                End If
                CheckEndpoint(start, state)
                Record(start)
                For Each finish In stops
                    If finish <= start Then Continue For
                    Dim dt = finish - start
                    If rampTemperatures.Count > 0 Then rampInteriorTemperature = RampTemperature(start + 0.5 * dt)
                    state = DormandPrince45.IntegrateTo(AddressOf Derivatives, start, state, finish, dt, 0.0, dt,
                                                       reactor.RelativeTolerance, absoluteTolerance, AddressOf CheckEndpoint)
                    If times.Contains(finish) Then Record(finish)
                    start = finish
                Next
                For r = 0 To active.Count - 1
                    Dim rxn = active(r)
                    Dim extent = state(r) * scales(r)
                    Extents.Add(rxn.ID, extent)
                    Dim i = Array.IndexOf(names, rxn.BaseReactant)
                    Dim supplied = initial(i) + dose(i)
                    If supplied > 0 Then ReactionConversions.Add(rxn.ID, -stoich(i, r) * extent / supplied)
                Next
                For i = 0 To names.Length - 1
                    Dim supplied = initial(i) + dose(i)
                    If supplied > 0 Then CompoundConversions.Add(names(i), 1.0 - amounts(i) / supplied)
                Next
            End Sub
        End Class
    End Class
End Namespace
