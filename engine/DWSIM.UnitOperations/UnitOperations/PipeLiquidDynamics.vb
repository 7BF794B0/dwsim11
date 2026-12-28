Imports DWSIM.Interfaces.Enums
Imports DWSIM.Localization
Imports DWSIM.Thermodynamics.Streams
Imports DWSIM.UnitOperations.UnitOperations.Auxiliary.Pipe

Namespace UnitOperations

    ''' <summary>
    ''' Dynamic mode of a pipe segment fed with liquid. A pressure wave crosses a liquid-full line in milliseconds, so at
    ''' the steps of a process simulation the flow is the same along the line and the pressures follow from it: the
    ''' line is hydraulically quasi-steady, and what it stores is the mass that fills its volume, which carries the
    ''' composition and the enthalpy along at the speed of the flow. A volume flash on such a content has no root as
    ''' soon as the mass exceeds what the volume holds by a few percent.
    ''' </summary>
    Partial Public Class Pipe

        ''' <summary>Lowest pressure (Pa) the quasi-steady line writes on a cell or on a connected stream.</summary>
        Private Const MinimumLinePressure As Double = 1000.0

        'guards the walk along pipes in series against a closed loop
        Private WalkingDownstream As Boolean = False

        Private Shared Function IsLiquid(ms As MaterialStream) As Boolean
            Return ms.Phases(2).Properties.molarfraction.GetValueOrDefault <= 0.0 AndAlso
                   ms.Phases(1).Properties.molarfraction.GetValueOrDefault > 0.0
        End Function

        ''' <summary>
        ''' True when the line runs as a liquid line: liquid comes in, or a cell is still full of liquid (no more than 5 % of
        ''' vapour by volume), whose pressure a volume flash can't follow.
        ''' </summary>
        Private Function RunsAsLiquidLine(ims As MaterialStream) As Boolean
            If ims.GetMassFlow() > 0.0 AndAlso IsLiquid(ims) Then Return True
            Return AccumulationStreams.Any(Function(c)
                                               Dim v = c.Phases(0).Properties.volumetric_flow.GetValueOrDefault
                                               Return v > 0.0 AndAlso c.OverallLiquid.Properties.volumetric_flow.GetValueOrDefault > 0.95 * v
                                           End Function)
        End Function

        ''' <summary>The cells of the line in flow order, one entry per increment of each section.</summary>
        Private Function DynamicCells() As List(Of PipeSection)
            Dim cells As New List(Of PipeSection)
            For Each seg In Profile.Sections.Values
                For iq As Integer = 1 To seg.Quantidade
                    For inc As Integer = 1 To seg.Incrementos
                        cells.Add(seg)
                    Next
                Next
            Next
            Return cells
        End Function

        'a fitting takes the room of 0.5 m of pipe and no elevation
        Private Shared Function CellLength(seg As PipeSection) As Double
            Return If(IsStraightSection(seg), seg.Comprimento / seg.Incrementos, 0.5)
        End Function

        Private Shared Function CellRise(seg As PipeSection) As Double
            Return If(IsStraightSection(seg), seg.Elevacao / seg.Incrementos, 0.0)
        End Function

        Private Shared Function CellVolume(seg As PipeSection) As Double
            Return Math.PI * (seg.DI * 0.0254) ^ 2 / 4.0 * CellLength(seg)
        End Function

        ''' <summary>
        ''' Builds the content of every cell: the inlet composition and enthalpy at a pressure between those of the inlet
        ''' and outlet streams, with the mass that fills the volume of the cell.
        ''' </summary>
        Private Function CreateDynamicContent(ims As MaterialStream, oms As MaterialStream, cells As List(Of PipeSection)) As List(Of MaterialStream)

            Dim content As New List(Of MaterialStream)
            Dim pin = ims.GetPressure(), pout = oms.GetPressure(), h = ims.GetMassEnthalpy()
            If Not pout > 0.0 Then pout = pin

            For i = 0 To cells.Count - 1
                Dim cell = DirectCast(ims.CloneXML(), MaterialStream)
                cell.SetFlowsheet(FlowSheet)
                cell.PropertyPackage = PropertyPackage
                If Not cell.GetMassFlow() > 0.0 Then cell.SetMassFlow(1.0)
                cell.SetPressure(pin + (pout - pin) * (i + 0.5) / cells.Count)
                cell.SetMassEnthalpy(h)
                cell.SpecType = StreamSpec.Pressure_and_Enthalpy
                cell.AssignSelfToPP()
                cell.Calculate()
                cell.SetMassFlow(cell.Phases(0).Properties.density.GetValueOrDefault * CellVolume(cells(i)))
                cell.AssignSelfToPP()
                cell.Calculate()
                content.Add(cell)
            Next

            Return content

        End Function

        ''' <summary>
        ''' Heat (kJ) that a cell exchanges with the surroundings during dt, on its enthalpy. The cell holds a mass m that
        ''' approaches the surrounding temperature exponentially, so a long step can't take it past that temperature.
        ''' </summary>
        Private Function ExchangeCellHeat(cell As MaterialStream, seg As PipeSection, results As PipeResults, holdup As Double,
                                          position As Double, nCells As Integer, dt As Double) As Double

            Dim m = cell.GetMassFlow()
            If Not CalculateHeatBalance OrElse Not m > 0.0 Then Return 0.0

            Dim L = CellLength(seg)
            Dim T = cell.GetTemperature()
            Dim Q As Double = 0.0

            If ThermalProfile.TipoPerfil = ThermalEditorDefinitions.ThermalProfileType.Definir_Q Then

                Q = ThermalProfile.Calor_trocado / nCells * dt

            Else

                Dim Text, gradient, U As Double

                If ThermalProfile.TipoPerfil = ThermalEditorDefinitions.ThermalProfileType.Definir_CGTC Then
                    If ThermalProfile.UseUserDefinedU Then
                        Text = MathNet.Numerics.Interpolate.Linear(ThermalProfile.UserDefinedU_Length, ThermalProfile.UserDefinedU_Temp).Interpolate(position)
                    Else
                        Text = ThermalProfile.Temp_amb_definir
                        gradient = ThermalProfile.AmbientTemperatureGradient
                    End If
                Else
                    Text = ThermalProfile.Temp_amb_estimar
                    gradient = ThermalProfile.AmbientTemperatureGradient_EstimateHTC
                End If

                If UseGlobalWeather Then
                    results.External_Temperature = FlowSheet.FlowsheetOptions.CurrentWeather.Temperature_C + 273.15
                Else
                    results.External_Temperature = Text + gradient * position
                End If

                If ThermalProfile.TipoPerfil = ThermalEditorDefinitions.ThermalProfileType.Definir_CGTC Then
                    If ThermalProfile.UseUserDefinedU Then
                        U = MathNet.Numerics.Interpolate.Step(ThermalProfile.UserDefinedU_Length, ThermalProfile.UserDefinedU_U).Interpolate(position)
                    Else
                        U = ThermalProfile.CGTC_Definido
                    End If
                Else
                    Dim r = CalcOverallHeatTransferCoefficient(seg, seg.Material, holdup, L, seg.DI * 0.0254, seg.DE * 0.0254,
                                                               GetRugosity(seg.Material, seg), T, results.External_Temperature,
                                                               results.VapVel, results.LiqVel, results.Cpl, results.Cpv, results.Kl, results.Kv,
                                                               results.MUl, results.MUv, results.RHOl, results.RHOv,
                                                               ThermalProfile.Incluir_cti, ThermalProfile.Incluir_isolamento,
                                                               ThermalProfile.Incluir_paredes, ThermalProfile.Incluir_cte)
                    U = r(0)
                    results.HTC_internal = r(1)
                    results.HTC_pipewall = r(2)
                    results.HTC_insulation = r(3)
                    results.HTC_external = r(4)
                End If

                If U > 0.0 Then
                    Dim cp = cell.Phases(0).Properties.heatCapacityCp.GetValueOrDefault
                    If Double.IsNaN(cp) OrElse cp <= 0.0 Then cp = holdup * results.Cpl.GetValueOrDefault + (1.0 - holdup) * results.Cpv.GetValueOrDefault
                    Dim UA = U / 1000.0 * Math.PI * (seg.DE * 0.0254) * L 'kW/K
                    Q = ExponentialDuty(T, results.External_Temperature, UA, m / dt, cp) * dt
                    If ThermalProfile.IncludeSolarRadiation Then
                        Dim SR = ThermalProfile.SolarRadiationAbsorptionEfficiency *
                            If(ThermalProfile.UseGlobalSolarRadiation, FlowSheet.FlowsheetOptions.CurrentWeather.SolarIrradiation_kWh_m2, ThermalProfile.SolarRadiationValue_kWh_m2)
                        ' the irradiance (kW/m2) on the increment's projected area, as the vessel takes it
                        results.Absorbed_Radiation = SR * (seg.DE * 0.0254) * L
                        Q += results.Absorbed_Radiation * dt
                    End If
                    If Double.IsNaN(Q) Then Q = 0.0
                    results.HeatTransferred = Q / dt
                    results.HTC = U
                    results.Internal_Temperature = T
                    results.Wall_Temperature = T + Q / dt / (results.HTC_pipewall * Math.PI * (Math.Log(seg.DE / seg.DI) * seg.DI * 0.0254) * L)
                    results.Insulation_Temperature = results.Wall_Temperature + Q / dt / (results.HTC_insulation * Math.PI * (Math.Log((seg.DE + ThermalProfile.Espessura / 0.0254) / seg.DE) * seg.DE * 0.0254) * L)
                End If

            End If

            If Q <> 0.0 Then
                cell.SetMassEnthalpy(cell.GetMassEnthalpy() + Q / m)
                cell.SpecType = StreamSpec.Pressure_and_Enthalpy
            End If

            Return Q

        End Function

        ''' <summary>
        ''' Pressure drop of a cell passing W (kg/s): flow regime, liquid holdup, friction and static parts (Pa).
        ''' The phases travel in the proportions of the content of the cell.
        ''' </summary>
        Private Function CellPressureDrop(seg As PipeSection, cell As MaterialStream, fpp As FlowPackages.FPBaseClass, W As Double,
                                          Optional results As PipeResults = Nothing) As (Regime As String, Holdup As Double, Friction As Double, Hydrostatic As Double)

            Dim D = seg.DI * 0.0254
            Dim m = cell.GetMassFlow()
            Dim share = If(m > 0.0, W / m, 0.0)

            Dim liq = cell.OverallLiquid.Properties, vap = cell.Phases(2).Properties
            Dim Ql = liq.volumetric_flow.GetValueOrDefault * share
            Dim Qs = cell.Solid.Properties.volumetric_flow.GetValueOrDefault * share
            Dim Qv = vap.volumetric_flow.GetValueOrDefault * share
            If Double.IsNaN(Qs) Then Qs = 0.0
            If Double.IsNaN(Qv) Then Qv = 0.0
            Dim rho_l = liq.density.GetValueOrDefault, rho_v = vap.density.GetValueOrDefault
            If Double.IsNaN(rho_l) Then rho_l = 0.0
            If Double.IsNaN(rho_v) Then rho_v = 0.0
            Dim mu_l As Double
            If IncludeEmulsion() AndAlso cell.Liquid1.Properties.volumetric_flow.GetValueOrDefault > 0.0 AndAlso cell.Liquid2.Properties.volumetric_flow.GetValueOrDefault > 0.0 Then
                mu_l = EmulsionViscosity(cell)
            Else
                mu_l = liq.viscosity.GetValueOrDefault
            End If
            If SlurryViscosityMode = 1 AndAlso Ql > 0.0 Then
                'Yoshida et al (https://www.aidic.it/cet/13/32/349.pdf)
                Dim phi = Qs / Ql
                mu_l *= 1.0 + 3.0 * phi / (1.0 - phi / 0.52)
            End If
            Dim mu_v = vap.viscosity.GetValueOrDefault
            Dim sigma = cell.Mixture.Properties.surfaceTension.GetValueOrDefault
            If Double.IsNaN(sigma) Then sigma = 0.0

            Dim drop As (Regime As String, Holdup As Double, Friction As Double, Hydrostatic As Double) = ("", 1.0, 0.0, 0.0)
            Dim Qt = Ql + Qs + Qv

            If Not Qt > 0.0 Then

                'a line at rest still carries the weight of its content
                drop.Hydrostatic = cell.Mixture.Properties.density.GetValueOrDefault * 9.8 * CellRise(seg)

            ElseIf IsGasPipelineEquation() AndAlso Qv > 0.0 AndAlso (IsStraightSection(seg) OrElse (Not seg.TipoSegmento.Contains("[27]") AndAlso Kfit(seg.TipoSegmento)(1) = 1.0)) Then

                Dim straight = IsStraightSection(seg)
                drop = Unpack(GasPipelineDeltaP(D, If(straight, CellLength(seg), Kfit(seg.TipoSegmento)(0) * D), CellRise(seg), rho_v * Qv,
                                                vap.molecularWeight.GetValueOrDefault, cell.GetTemperature(), vap.compressibilityFactor.GetValueOrDefault, rho_v,
                                                cell.GetPressure(), PipelineEfficiency))

            ElseIf IsStraightSection(seg) Then

                fpp.Pressure = cell.GetPressure()
                fpp.Temperature = cell.GetTemperature()
                drop = Unpack(fpp.CalculateDeltaP(D, CellLength(seg), CellRise(seg), GetRugosity(seg.Material, seg), Qv * 24 * 3600, Ql * 24 * 3600,
                                                  mu_v * 1000, mu_l * 1000, rho_v, rho_l, sigma))

            ElseIf seg.TipoSegmento.Contains("[27]") Then

                'the pressure drop of the fixed delta-P fitting is stored in Pa
                drop = ("", (Ql + Qs) / Qt, seg.DI, 0.0)

            Else

                Dim k = Kfit(seg.TipoSegmento)
                If k(1) = 1.0 Then
                    fpp.Pressure = cell.GetPressure()
                    fpp.Temperature = cell.GetTemperature()
                    drop = Unpack(fpp.CalculateDeltaP(D, k(0) * D, 0, GetRugosity(seg.Material, seg), Qv * 24 * 3600, Ql * 24 * 3600,
                                                      mu_v * 1000, mu_l * 1000, rho_v, rho_l, sigma))
                Else
                    Dim rho = (Ql + Qs) / Qt * rho_l + Qv / Qt * rho_v
                    drop = ("", (Ql + Qs) / Qt, k(0) * rho * ((Ql + Qv) / (Math.PI * D ^ 2 / 4)) ^ 2 / 2, 0.0)
                End If

            End If

            If results IsNot Nothing Then
                Dim area = Math.PI * D ^ 2 / 4
                With results
                    .Temperature_Initial = cell.GetTemperature()
                    .Pressure_Initial = cell.GetPressure()
                    .FinalPressure = cell.GetPressure()
                    .AveragePressure = cell.GetPressure()
                    .EnergyFlow_Initial = cell.GetMassEnthalpy()
                    .DynamicInternalMassFlowRate = W
                    .DynamicInternalVolumetricFlowRate = Qt
                    .DynamicResidenceTime = If(Qt > 0.0, CellVolume(seg) / Qt, Double.PositiveInfinity)
                    .Cpl = liq.heatCapacityCp.GetValueOrDefault
                    .Cpv = vap.heatCapacityCp.GetValueOrDefault
                    .Kl = liq.thermalConductivity.GetValueOrDefault
                    .Kv = vap.thermalConductivity.GetValueOrDefault
                    .RHOl = rho_l
                    .RHOv = rho_v
                    .Ql = Ql + Qs
                    .Qv = Qv
                    .MUl = mu_l
                    .MUv = mu_v
                    .Surft = sigma
                    .LiqRe = If(.Ql > 0.0, 4 / Math.PI * rho_l * .Ql / (mu_l * D), 0.0)
                    .VapRe = If(Qv > 0.0, 4 / Math.PI * rho_v * Qv / (mu_v * D), 0.0)
                    .LiqVel = .Ql / area
                    .VapVel = Qv / area
                    .FlowRegime = drop.Regime
                    .LiquidHoldup = drop.Holdup
                    .DpFriction = drop.Friction
                    .DpStatic = drop.Hydrostatic
                End With
            End If

            Return drop

        End Function

        Private Shared Function Unpack(r As Object()) As (Regime As String, Holdup As Double, Friction As Double, Hydrostatic As Double)
            Return (Convert.ToString(r(0)), Convert.ToDouble(r(1)), Convert.ToDouble(r(2)), Convert.ToDouble(r(3)))
        End Function

        Private Function LinePressureDrop(cells As List(Of PipeSection), fpp As FlowPackages.FPBaseClass, W As Double) As Double
            Dim total = 0.0
            For i = 0 To cells.Count - 1
                Dim d = CellPressureDrop(cells(i), AccumulationStreams(i), fpp, W)
                total += d.Friction + d.Hydrostatic
            Next
            Return total
        End Function

        Private Function ConnectedObject(stream As MaterialStream, downstream As Boolean) As Interfaces.ISimulationObject
            If stream Is Nothing OrElse stream.GraphicObject Is Nothing Then Return Nothing
            Dim c = If(downstream, stream.GraphicObject.OutputConnectors(0), stream.GraphicObject.InputConnectors(0))
            If Not c.IsAttached OrElse c.AttachedConnector Is Nothing Then Return Nothing
            Dim g = If(downstream, c.AttachedConnector.AttachedTo, c.AttachedConnector.AttachedFrom)
            If g Is Nothing OrElse Not FlowSheet.SimulationObjects.ContainsKey(g.Name) Then Return Nothing
            Return FlowSheet.SimulationObjects(g.Name)
        End Function

        ''' <summary>
        ''' True when what is upstream of a stream decides its flow, so that the line answers with a pressure. False when it
        ''' holds the pressure (a boundary stream on pressure, a vessel, a centrifugal pump or a compressor that draws from
        ''' one) and the line answers with a flow.
        ''' </summary>
        Private Function FlowComesFromUpstream(stream As MaterialStream, Optional depth As Integer = 0) As Boolean
            If stream.DynamicsSpec = Dynamics.DynamicsSpecType.Flow Then Return True
            Dim source = ConnectedObject(stream, False)
            If source Is Nothing Then Return False
            If TypeOf source Is Valve OrElse TypeOf source Is Pipe Then Return True
            If TypeOf source Is Pump Then
                Dim pump = DirectCast(source, Pump)
                If pump.CalcMode = Pump.CalculationMode.PositiveDisplacement Then Return True
                Dim suction = pump.GetInletMaterialStream(0)
                If suction Is Nothing OrElse depth > 20 Then Return True
                Return FlowComesFromUpstream(suction, depth + 1)
            End If
            If TypeOf source Is Compressor AndAlso DirectCast(source, Compressor).PassesFlowThroughInDynamics Then
                Dim suction = DirectCast(source, Compressor).GetInletMaterialStream(0)
                If suction Is Nothing OrElse depth > 20 Then Return True
                Return FlowComesFromUpstream(suction, depth + 1)
            End If
            Return False
        End Function

        ''' <summary>
        ''' The mass flow (kg/s) that the block downstream of a stream draws whatever the pressure, or a negative number when
        ''' the flow follows the pressure.
        ''' </summary>
        Private Function FlowDrawnDownstream(stream As MaterialStream) As Double
            Dim target = ConnectedObject(stream, True)
            If target Is Nothing Then
                Return If(stream.DynamicsSpec = Dynamics.DynamicsSpecType.Flow, Math.Max(stream.GetMassFlow(), 0.0), -1.0)
            End If
            If TypeOf target Is Valve Then
                Dim vout = DirectCast(target, Valve).GetOutletMaterialStream(0)
                If vout IsNot Nothing AndAlso vout.DynamicsSpec = Dynamics.DynamicsSpecType.Flow Then Return Math.Max(vout.GetMassFlow(), 0.0)
            ElseIf TypeOf target Is Pipe AndAlso Not WalkingDownstream Then
                Dim pout = DirectCast(target, Pipe).GetOutletMaterialStream(0)
                If pout Is Nothing Then Return -1.0
                WalkingDownstream = True
                Try
                    Return FlowDrawnDownstream(pout)
                Finally
                    WalkingDownstream = False
                End Try
            End If
            Return -1.0
        End Function

        ''' <summary>
        ''' Pressure (Pa) that the outlet of the line needs to pass W: the inlet pressure of the valve downstream, the inlet
        ''' pressure of the next liquid line, or the pressure that the outlet stream holds. Infinite when W can't pass.
        ''' </summary>
        Private Function OutletPressureForFlow(oms As MaterialStream, W As Double) As Double

            Dim target = ConnectedObject(oms, True)

            If TypeOf target Is Valve Then
                Dim v = DirectCast(target, Valve)
                Dim vout = v.GetOutletMaterialStream(0)
                If vout Is Nothing OrElse vout.DynamicsSpec = Dynamics.DynamicsSpecType.Flow Then Return oms.GetPressure()
                Dim p2 = vout.GetPressure()
                Dim kv = v.GetEffectiveKv()
                If Not W > 0.0 Then Return p2
                If Not kv > 0.0 Then Return Double.PositiveInfinity
                Try
                    Return v.SolveDynamicInletPressure(oms, kv, W, p2, oms.GetPressure())
                Catch ex As Exception
                    Return Double.PositiveInfinity
                End Try
            ElseIf TypeOf target Is Pipe AndAlso Not WalkingDownstream Then
                Dim nextPipe = DirectCast(target, Pipe)
                Dim nextOut = nextPipe.GetOutletMaterialStream(0)
                Dim cells = nextPipe.DynamicCells()
                If nextOut IsNot Nothing AndAlso nextPipe.AccumulationStreams.Count = cells.Count AndAlso nextPipe.AccumulationStreams.All(Function(s) IsLiquid(s)) Then
                    WalkingDownstream = True
                    Try
                        For Each s In nextPipe.AccumulationStreams
                            s.SetFlowsheet(FlowSheet)
                        Next
                        Return nextPipe.OutletPressureForFlow(nextOut, W) + nextPipe.LinePressureDrop(cells, nextPipe.CreateSelectedFlowPackage(), W)
                    Finally
                        WalkingDownstream = False
                    End Try
                End If
            End If

            Return oms.GetPressure()

        End Function

        Private Function CreateSelectedFlowPackage() As FlowPackages.FPBaseClass
            Return CreateFlowPackage(SelectedFlowPackage, VerticalCorrelationAngle, HorizontalFlowPackage,
                                     VerticalFrictionFactor, VerticalHoldupFactor, HorizontalFrictionFactor, HorizontalHoldupFactor)
        End Function

        ''' <summary>
        ''' The largest flow for which surplus(W) is still positive, surplus being what the source can give over what the line
        ''' needs, which falls as W rises. Zero when the line needs more than the source gives already at rest.
        ''' </summary>
        Private Shared Function BalanceFlow(surplus As Func(Of Double, Double), guess As Double) As Double
            If Not surplus(0.0) > 0.0 Then Return 0.0
            Dim lo = 0.0, hi = If(guess > 0.0, guess, 1.0)
            For i = 1 To 60
                If Not surplus(hi) > 0.0 Then Exit For
                lo = hi : hi *= 2.0
            Next
            For i = 1 To 100
                Dim mid = 0.5 * (lo + hi)
                If surplus(mid) > 0.0 Then lo = mid Else hi = mid
                If hi - lo <= 1.0E-7 * hi Then Exit For
            Next
            Return lo
        End Function

        ''' <summary>One integration step of a line fed with liquid (see the summary of this file).</summary>
        Private Sub RunLiquidLine(ims As MaterialStream, oms As MaterialStream, es As Streams.EnergyStream, cells As List(Of PipeSection), timestep As Double, substeps As Integer, newContent As Boolean)

            Dim fpp = CreateSelectedFlowPackage()
            Dim n = cells.Count - 1
            Dim dt = timestep / substeps

            '1. the flow, and the pressures that go with it

            Dim given = FlowComesFromUpstream(ims)
            Dim drawn = FlowDrawnDownstream(oms)
            Dim throughput = Math.Max(ims.GetMassFlow(), 0.0)
            If Double.IsNaN(throughput) Then throughput = 0.0
            Dim Wh = throughput 'the flow the pressures are calculated for
            Dim pin, pout As Double

            Dim needed = Function(W As Double) OutletPressureForFlow(oms, W) + LinePressureDrop(cells, fpp, W)

            Dim upstream = TryCast(ConnectedObject(ims, False), Valve)
            Dim source = upstream?.GetInletMaterialStream(0)
            Dim upstreamValveFollowsPressure = ims.DynamicsSpec = Dynamics.DynamicsSpecType.Pressure AndAlso
                source IsNot Nothing AndAlso source.DynamicsSpec = Dynamics.DynamicsSpecType.Pressure

            'vapour that comes out near the outlet changes the pressure drop, which changes the vapour: the pressures and
            'the state of the cells are repeated until they agree. A line that is all liquid needs one pass.
            Dim pressures(n) As Double
            Dim cellResults As New List(Of PipeResults), holdups As New List(Of Double)

            For pass = 1 To 25

                If Not given Then

                    'the inlet holds its pressure and the line takes the flow that goes with it
                    pin = ims.GetPressure()
                    If drawn >= 0.0 Then
                        Wh = drawn
                    Else
                        Wh = BalanceFlow(Function(W) pin - needed(W), throughput)
                    End If
                    pout = pin - LinePressureDrop(cells, fpp, Wh)

                ElseIf upstreamValveFollowsPressure Then

                    'the valve upstream passes less as the inlet pressure rises: both are solved together
                    Dim psource = source.GetPressure()
                    If drawn >= 0.0 Then
                        Wh = drawn
                        Dim lo = 0.0, hi = psource
                        For i = 1 To 60
                            Dim mid = 0.5 * (lo + hi)
                            If upstream.CalculateDynamicMassFlow(psource, mid) > Wh Then lo = mid Else hi = mid
                        Next
                        pin = lo
                    Else
                        Wh = BalanceFlow(Function(W)
                                             Dim p = needed(W)
                                             If Double.IsInfinity(p) OrElse p >= psource Then Return -1.0
                                             Return upstream.CalculateDynamicMassFlow(psource, p) - W
                                         End Function, throughput)
                        'a line that nothing can leave fills up to the pressure of its source
                        pin = If(Wh > 0.0, needed(Wh), psource)
                    End If
                    pout = pin - LinePressureDrop(cells, fpp, Wh)

                Else

                    'the flow is given: the pressure is the one that passes it
                    If drawn >= 0.0 Then
                        pin = ims.GetPressure()
                        pout = pin - LinePressureDrop(cells, fpp, Wh)
                    Else
                        pout = OutletPressureForFlow(oms, Wh)
                        If Double.IsInfinity(pout) Then
                            Dim valve = TryCast(ConnectedObject(oms, True), Valve)
                            Throw New Exception(L10n.T("The valve {0} can't pass the flow that its inlet stream {1} specifies ({2:G4} kg/s) at any inlet pressure.",
                                                       If(valve?.GraphicObject?.Tag, ""), oms.GraphicObject?.Tag, Wh))
                        End If
                        pin = pout + LinePressureDrop(cells, fpp, Wh)
                    End If

                End If

                pin = Math.Max(pin, MinimumLinePressure)
                pout = Math.Max(pout, MinimumLinePressure)

                cellResults.Clear()
                holdups.Clear()
                PressureDrop_Friction = 0.0
                PressureDrop_Static = 0.0

                Dim change = 0.0
                Dim p1 = pin
                For i = 0 To n
                    Dim r As New PipeResults()
                    Dim d = CellPressureDrop(cells(i), AccumulationStreams(i), fpp, Wh, r)
                    Dim p2 = p1 - d.Friction - d.Hydrostatic
                    Dim p = Math.Max(0.5 * (p1 + p2), MinimumLinePressure)
                    If pass > 3 Then p = 0.5 * (p + pressures(i))
                    r.Pressure_Initial = p1
                    r.FinalPressure = p2
                    r.AveragePressure = p
                    PressureDrop_Friction += d.Friction
                    PressureDrop_Static += d.Hydrostatic
                    cellResults.Add(r)
                    holdups.Add(d.Holdup)
                    change = Math.Max(change, Math.Abs(p - AccumulationStreams(i).GetPressure()) / p)
                    pressures(i) = p
                    p1 = p2
                Next

                Dim vapour = AccumulationStreams.Any(Function(c) Not IsLiquid(c))
                For i = 0 To n
                    Dim cell = AccumulationStreams(i)
                    cell.SetPressure(pressures(i))
                    cell.PropertyPackage = PropertyPackage
                    cell.SpecType = StreamSpec.Pressure_and_Enthalpy
                    cell.AssignSelfToPP()
                    cell.Calculate()
                Next
                If Not vapour Then vapour = AccumulationStreams.Any(Function(c) Not IsLiquid(c))

                If Not vapour OrElse change < 0.0005 Then Exit For

            Next

            If Not given Then
                throughput = Wh
                ims.SetMassFlow(Wh)
                SetSuctionFlow(ims, Wh)
            End If

            For Each seg In Profile.Sections.Values
                seg.Results.Clear()
            Next
            For i = 0 To n
                cells(i).Results.Add(cellResults(i))
                If newContent Then
                    'the first step starts from cells that are full at the pressures just found
                    Dim cell = AccumulationStreams(i)
                    cell.SetMassFlow(cell.Phases(0).Properties.density.GetValueOrDefault * CellVolume(cells(i)))
                    cell.AssignSelfToPP()
                    cell.Calculate()
                End If
            Next

            '2. the content: each cell takes what the one before sends, exchanges heat and sends on what no longer fits

            Dim left = 0.0

            For s = 1 To substeps

                Dim incoming As MaterialStream = ims
                Dim factor = dt
                Dim position = 0.0

                For i = 0 To n

                    Dim cell = AccumulationStreams(i)
                    position += CellLength(cells(i))

                    If incoming IsNot Nothing Then
                        Dim p = cell.GetPressure()
                        cell = cell.Add(incoming, factor)
                        cell.SetPressure(p)
                    End If
                    cell.SetFlowsheet(FlowSheet)
                    cell.PropertyPackage = PropertyPackage
                    cell.SpecType = StreamSpec.Pressure_and_Enthalpy
                    cell.AssignSelfToPP()
                    cell.Calculate()

                    If ExchangeCellHeat(cell, cells(i), cellResults(i), holdups(i), position, cells.Count, dt) <> 0.0 Then
                        cell.AssignSelfToPP()
                        cell.Calculate()
                    End If

                    Dim m = cell.GetMassFlow()
                    Dim fits = cell.Phases(0).Properties.density.GetValueOrDefault * CellVolume(cells(i))

                    incoming = Nothing
                    If m > fits Then
                        incoming = DirectCast(cell.CloneXML(), MaterialStream)
                        incoming.SetMassFlow(m - fits)
                        factor = 1.0
                        cell.SetMassFlow(fits)
                        cell.AssignSelfToPP()
                        cell.Calculate()
                        If i = n Then left += m - fits
                    End If

                    AccumulationStreams(i) = cell

                Next

            Next

            '3. the connected streams

            Dim last = AccumulationStreams(n)

            If given Then ims.SetPressure(pin)
            oms.AssignFromPhase(PhaseLabel.Mixture, last, False)
            If drawn < 0.0 Then
                'a stream without flow has no phases, and the valve downstream reads them
                oms.SetMassFlow(Math.Max(left / timestep, 1.0E-6 * Wh))
            End If
            oms.SetPressure(pout)
            oms.SpecType = StreamSpec.Pressure_and_Enthalpy
            oms.AtEquilibrium = False

            OutletTemperature = last.GetTemperature()
            DeltaT = OutletTemperature - ims.GetTemperature()
            DeltaP = pout - pin
            DeltaQ = (last.GetMassEnthalpy() - ims.GetMassEnthalpy()) * throughput

            es?.SetEnergyFlow(DeltaQ.GetValueOrDefault())

        End Sub

        'a pump passes the flow of its suction on, so the flow the line takes is written there too
        Private Sub SetSuctionFlow(stream As MaterialStream, W As Double, Optional depth As Integer = 0)
            Dim pump = TryCast(ConnectedObject(stream, False), Pump)
            Dim suction = pump?.GetInletMaterialStream(0)
            If suction Is Nothing OrElse depth > 20 Then Exit Sub
            suction.SetMassFlow(W)
            SetSuctionFlow(suction, W, depth + 1)
        End Sub

    End Class

End Namespace
