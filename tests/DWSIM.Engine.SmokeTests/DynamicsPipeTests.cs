//    Pipe segment in dynamic mode: liquid-full lines, gas lines and the heat exchanged along the way.
//
//    This file is part of DWSIM.
//
//    DWSIM is free software: you can redistribute it and/or modify
//    it under the terms of the GNU General Public License as published by
//    the Free Software Foundation, either version 3 of the License, or
//    (at your option) any later version.
//
//    DWSIM is distributed in the hope that it will be useful,
//    but WITHOUT ANY WARRANTY; without even the implied warranty of
//    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
//    GNU General Public License for more details.
//
//    You should have received a copy of the GNU General Public License
//    along with DWSIM.  If not, see <http://www.gnu.org/licenses/>.

using System;
using System.Collections.Generic;
using System.Linq;
using DWSIM.Automation.DynamicRunner;
using DWSIM.GlobalSettings;
using DWSIM.Interfaces.Enums.GraphicObjects;
using DWSIM.Thermodynamics.Streams;
using DWSIM.UnitOperations.UnitOperations;
using DWSIM.UnitOperations.UnitOperations.Auxiliary.Pipe;
using NUnit.Framework;
using DynamicsSpecType = DWSIM.Interfaces.Enums.Dynamics.DynamicsSpecType;

namespace DWSIM.Engine.SmokeTests
{
    /// <summary>
    /// A line between a feed and a valve that discharges to a fixed pressure. At steady conditions the dynamic
    /// run has to stay where the steady-state solution left it, whatever the integration step.
    /// </summary>
    [TestFixture]
    public class DynamicsPipeTests
    {
        private const double Water = 9832.0 / 3600.0; // kg/s

        [OneTimeSetUp]
        public void RegisterPropertyPackages()
        {
            Settings.AutomationMode = true;
            Settings.InspectorEnabled = false;
            Settings.CultureInfo = "en";
            FlowsheetBase.FlowsheetBase.AddPropPacks();
        }

        private sealed class Line
        {
            public DWSIM.DynamicRunner.Flowsheet Flowsheet = null!;
            public MaterialStream Feed = null!, Inlet = null!, Outlet = null!, Product = null!;
            public Valve? Upstream;
            public Valve Downstream = null!;
            public List<Pipe> Pipes = new List<Pipe>();
            public Pipe Pipe => Pipes[0];
            public double Volume;
        }

        /// <summary>Feed [- valve] - pipe(s) - valve - product, solved at steady state, with the valves sized for it.</summary>
        private static Line Build(string compound = "Water", double flow = Water, double t = 298.15, double p = 5e5,
            double di = 2.0, double length = 50.0, int increments = 5, double valveDrop = 3e5, double u = 0.0, double tAmbient = 298.15,
            bool upstreamValve = false, int pipes = 1, double rise = 0.0, string? second = null, double secondFraction = 0.0, FlowPackage method = FlowPackage.Beggs_Brill)
        {
            var fs = new DWSIM.DynamicRunner.Flowsheet(null, null);
            fs.Init();
            fs.AddCompound(compound);
            if (second != null) fs.AddCompound(second);
            var pp = new DWSIM.Thermodynamics.PropertyPackages.PengRobinsonPropertyPackage { Flowsheet = fs };
            fs.AddPropertyPackage(pp);

            MaterialStream Stream(string tag)
            {
                var ms = (MaterialStream)fs.SimulationObjects[fs.AddObject(ObjectType.MaterialStream, 0, 0, tag).Name];
                ms.SetFlowsheet(fs);
                ms.SetPropertyPackage(pp);
                ms.DynamicsSpec = DynamicsSpecType.Pressure;
                return ms;
            }
            Valve NewValve(string tag, double drop)
            {
                var v = (Valve)fs.SimulationObjects[fs.AddObject(ObjectType.Valve, 0, 0, tag).Name];
                v.SetFlowsheet(fs);
                v.PropertyPackage = pp;
                v.CalcMode = Valve.CalculationMode.DeltaP;
                v.DeltaP = drop;
                v.OpeningPct = 100.0;
                v.EnableOpeningKvRelationship = true;
                v.DefinedOpeningKvRelationShipType = Valve.OpeningKvRelationshipType.Linear;
                return v;
            }

            var c = new Line { Flowsheet = fs };
            c.Feed = Stream("Feed");
            c.Inlet = c.Feed;
            if (upstreamValve)
            {
                c.Upstream = NewValve("V-0", valveDrop);
                c.Inlet = Stream("Inlet");
                fs.ConnectObjects(c.Feed.GraphicObject, c.Upstream.GraphicObject, 0, 0);
                fs.ConnectObjects(c.Upstream.GraphicObject, c.Inlet.GraphicObject, 0, 0);
            }
            var from = c.Inlet;
            for (var i = 0; i < pipes; i++)
            {
                var pipe = (Pipe)fs.SimulationObjects[fs.AddObject(ObjectType.Pipe, 0, 0, "P-" + i).Name];
                pipe.SetFlowsheet(fs);
                pipe.PropertyPackage = pp;
                pipe.SelectedFlowPackage = method;
                pipe.Profile.Sections.Clear();
                pipe.Profile.Sections.Add(1, new PipeSection
                { Indice = 1, TipoSegmento = "Straight Tube", Quantidade = 1, Incrementos = increments, Material = "CarbonSteel", Comprimento = length, Elevacao = rise, DE = di * 1.1, DI = di });
                pipe.Profile.Status = PipeEditorStatus.OK;
                pipe.ThermalProfile.TipoPerfil = ThermalEditorDefinitions.ThermalProfileType.Definir_CGTC;
                pipe.ThermalProfile.CGTC_Definido = u;
                pipe.ThermalProfile.Temp_amb_definir = tAmbient;
                pipe.CreateDynamicProperties();
                var to = Stream("S-" + i);
                fs.ConnectObjects(from.GraphicObject, pipe.GraphicObject, 0, 0);
                fs.ConnectObjects(pipe.GraphicObject, to.GraphicObject, 0, 0);
                c.Pipes.Add(pipe);
                from = to;
            }
            c.Outlet = from;
            c.Downstream = NewValve("V-1", valveDrop);
            c.Product = Stream("Product");
            fs.ConnectObjects(c.Outlet.GraphicObject, c.Downstream.GraphicObject, 0, 0);
            fs.ConnectObjects(c.Downstream.GraphicObject, c.Product.GraphicObject, 0, 0);
            c.Volume = Math.PI / 4.0 * Math.Pow(di * 0.0254, 2) * length;

            c.Feed.SetTemperature(t);
            c.Feed.SetPressure(p);
            c.Feed.SetMassFlow(flow);
            c.Feed.SetOverallComposition(second == null ? new[] { 1.0 } : new[] { 1.0 - secondFraction, secondFraction });
            c.Feed.DynamicsSpec = DynamicsSpecType.Flow;

            var errors = fs.SolveFlowsheet2();
            Assert.That(errors, Is.Empty, "steady state: " + string.Join("; ", errors.Select(e => e.Message)));

            // the Kv that passes the steady flow at the steady pressures
            void Size(Valve v, MaterialStream i, MaterialStream o)
            {
                v.CalcMode = Valve.CalculationMode.Kv_General;
                v.Kv = 1.0;
                v.Kv = flow / v.CalculateDynamicMassFlow(i.GetPressure(), o.GetPressure());
            }
            if (c.Upstream != null) Size(c.Upstream, c.Feed, c.Inlet);
            Size(c.Downstream, c.Outlet, c.Product);
            return c;
        }

        private static void Run(Line c, double step, double duration, Action<double>? onStep = null)
        {
            var dm = c.Flowsheet.DynamicsManager;
            dm.IntegratorList["line"] = new DWSIM.DynamicsManager.Integrator
            {
                ID = "line", Description = "line",
                IntegrationStep = TimeSpan.FromSeconds(step), Duration = TimeSpan.FromSeconds(duration),
                ShouldCalculateEquilibrium = true, ShouldCalculatePressureFlow = true, ShouldCalculateControl = true
            };
            dm.ScheduleList["line"] = new DWSIM.DynamicsManager.Schedule { ID = "line", Description = "line", CurrentIntegrator = "line", UseCurrentStateAsInitial = true };
            dm.CurrentSchedule = "line";
            var time = 0.0;
            var r = new IntegratorRunner(c.Flowsheet).Run(new IntegratorRunOptions
            {
                Schedule = "line", RestoreInitialState = false,
                PostStep = e => { time += step; onStep?.Invoke(time); }
            });
            Assert.That(r.Exceptions, Is.Empty, string.Join(Environment.NewLine, r.Exceptions.Select(e => e.ToString())));
        }

        private static double Holdup(Line c) => c.Pipes.Sum(p => p.AccumulationStreams.Sum(s => s.GetMassFlow()));

        private static void Print(string label, Line c) => TestContext.Out.WriteLine(
            $"{label}: P in {c.Inlet.GetPressure() / 1e5:F4}, P out {c.Outlet.GetPressure() / 1e5:F4} bar, W in {c.Inlet.GetMassFlow():F4}, W out {c.Outlet.GetMassFlow():F4}, W product {c.Product.GetMassFlow():F4} kg/s, T out {c.Outlet.GetTemperature():F3} K, holdup {Holdup(c):F3} kg");

        // Water at 9832 kg/h through 50 m of 2 in pipe into a valve. The inlet flow of one 5 s step is most of
        // what a cell holds, and the volume flash on it had no root ("the root is not bracketed").
        [TestCase(0.5, 10.0), TestCase(5.0, 60.0), TestCase(60.0, 600.0)]
        public void ALiquidFullLineStaysAtItsSteadyState(double step, double duration)
        {
            var c = Build();
            double pin = c.Inlet.GetPressure(), pout = c.Outlet.GetPressure();
            Print("steady", c);
            Run(c, step, duration);
            Print("dynamic", c);
            Assert.That(c.Inlet.GetPressure(), Is.EqualTo(pin).Within(0.005 * pin));
            Assert.That(c.Outlet.GetPressure(), Is.EqualTo(pout).Within(0.005 * pout));
            Assert.That(c.Product.GetMassFlow(), Is.EqualTo(Water).Within(1e-3 * Water));
            Assert.That(Holdup(c), Is.EqualTo(c.Volume * c.Feed.Phases[0].Properties.density.GetValueOrDefault()).Within(1e-3 * c.Volume * 1000));
        }

        // The pressures of a short gas line even out within a millisecond: solved step by step they swung to 36 and 16 bar.
        [TestCase(500.0, 5, 0.5, 20.0), TestCase(100.0, 10, 0.5, 20.0), TestCase(10.0, 5, 0.5, 10.0), TestCase(100.0, 10, 10.0, 200.0), TestCase(10.0, 1, 5.0, 50.0)]
        public void AGasLineStaysAtItsSteadyState(double length, int increments, double step, double duration)
        {
            var c = Build("Methane", flow: 1.0, p: 20e5, di: 4.0, length: length, valveDrop: 5e5, increments: increments);
            double pin = c.Inlet.GetPressure(), pout = c.Outlet.GetPressure();
            Print("steady", c);
            Run(c, step, duration, t =>
            {
                Assert.That(c.Inlet.GetPressure(), Is.EqualTo(pin).Within(0.005 * pin), $"inlet pressure at {t} s");
                Assert.That(c.Outlet.GetPressure(), Is.EqualTo(pout).Within(0.005 * pout), $"outlet pressure at {t} s");
            });
            Print("dynamic", c);
            Assert.That(c.Product.GetMassFlow(), Is.EqualTo(1.0).Within(0.005));
            Assert.That(c.Outlet.GetMassFlow(), Is.EqualTo(1.0).Within(0.005));
        }

        // With the outlet shut the line packs: it gains the mass that comes in, and the pressure follows the density.
        [Test]
        public void AGasLinePacksBehindAShutValve()
        {
            var c = Build("Methane", flow: 0.1, p: 20e5, di: 4.0, length: 100.0, valveDrop: 5e5, increments: 10);
            Run(c, 0.5, 2.0);
            double m0 = Holdup(c), p0 = c.Outlet.GetPressure();
            c.Downstream.OpeningPct = 0.0;
            var steps = 0;
            Run(c, 0.5, 20.0, t => steps++);
            Print("dynamic, shut", c);
            var gained = 0.1 * 0.5 * steps;
            Assert.That(Holdup(c) - m0, Is.EqualTo(gained).Within(0.002 * gained));
            // an adiabatic filling raises the pressure faster than the mass, by no more than cp/cv
            Assert.That(c.Outlet.GetPressure() / p0 - 1.0, Is.GreaterThan(gained / m0 * 0.95).And.LessThan(1.5 * gained / m0));

            c.Downstream.OpeningPct = 100.0;
            Run(c, 10.0, 1200.0);
            Print("dynamic, open again", c);
            Assert.That(c.Outlet.GetPressure(), Is.EqualTo(p0).Within(0.01 * p0));
        }

        [TestCase(1), TestCase(3)]
        public void AGasFeedOnPressureGivesTheSteadyFlow(int pipes)
        {
            var c = Build("Methane", flow: 1.0, p: 20e5, di: 4.0, length: 50.0, valveDrop: 5e5, pipes: pipes);
            c.Feed.DynamicsSpec = DynamicsSpecType.Pressure;
            c.Feed.SetMassFlow(0.3);
            double pin = c.Feed.GetPressure(), pout = c.Outlet.GetPressure();
            Print("steady", c);
            Run(c, 1.0, 30.0);
            Print("dynamic", c);
            Assert.That(c.Feed.GetPressure(), Is.EqualTo(pin).Within(1e-6 * pin));
            Assert.That(c.Feed.GetMassFlow(), Is.EqualTo(1.0).Within(0.01));
            Assert.That(c.Product.GetMassFlow(), Is.EqualTo(1.0).Within(0.01));
            Assert.That(c.Outlet.GetPressure(), Is.EqualTo(pout).Within(0.005 * pout));
        }

        [Test]
        public void AGasLineBetweenTwoValvesSettlesOnOneFlow()
        {
            var c = Build("Methane", flow: 1.0, p: 25e5, di: 4.0, length: 20.0, valveDrop: 5e5, upstreamValve: true);
            c.Feed.DynamicsSpec = DynamicsSpecType.Pressure;
            var pin = c.Inlet.GetPressure();
            Run(c, 1.0, 30.0);
            Print("dynamic, open", c);
            Assert.That(c.Inlet.GetPressure(), Is.EqualTo(pin).Within(0.005 * pin));
            Assert.That(c.Product.GetMassFlow(), Is.EqualTo(1.0).Within(0.005));
            c.Downstream.OpeningPct = 50.0;
            Run(c, 1.0, 30.0);
            Print("dynamic, half open", c);
            var w = c.Product.GetMassFlow();
            Assert.That(w, Is.LessThan(0.95).And.GreaterThan(0.3));
            Assert.That(c.Inlet.GetMassFlow(), Is.EqualTo(w).Within(0.005 * w));
            c.Downstream.OpeningPct = 0.0;
            Run(c, 1.0, 30.0);
            Print("dynamic, shut", c);
            Assert.That(c.Inlet.GetMassFlow(), Is.EqualTo(0.0).Within(0.005));
            Assert.That(c.Outlet.GetPressure(), Is.EqualTo(25e5).Within(0.02 * 25e5));
        }

        // Both flows are given and the line loses mass: the pressure falls with it.
        [Test]
        public void AGasLineThatLosesMassLosesPressure()
        {
            var c = Build("Methane", flow: 1.0, p: 20e5, di: 4.0, length: 100.0, valveDrop: 5e5, increments: 10);
            c.Product.DynamicsSpec = DynamicsSpecType.Flow;
            Run(c, 0.5, 5.0);
            double m0 = Holdup(c), p0 = c.Outlet.GetPressure();
            c.Product.SetMassFlow(1.1);
            var steps = 0;
            Run(c, 0.5, 10.0, t => steps++);
            Print("dynamic", c);
            var lost = m0 - Holdup(c);
            Assert.That(lost, Is.EqualTo(0.1 * 0.5 * steps).Within(0.055));
            Assert.That(1.0 - c.Outlet.GetPressure() / p0, Is.GreaterThan(0.95 * lost / m0).And.LessThan(1.4 * lost / m0));
        }

        [Test]
        public void AGasPipelineEquationStaysAtItsSteadyState()
        {
            var c = Build("Methane", flow: 1.0, p: 20e5, di: 4.0, length: 500.0, valveDrop: 5e5, method: FlowPackage.Weymouth);
            double pin = c.Inlet.GetPressure(), pout = c.Outlet.GetPressure();
            Print("steady", c);
            Run(c, 1.0, 20.0);
            Print("dynamic", c);
            Assert.That(pin - pout, Is.GreaterThan(1e4));
            Assert.That(c.Inlet.GetPressure() - c.Outlet.GetPressure(), Is.EqualTo(pin - pout).Within(0.03 * (pin - pout)));
        }

        // The feed changes from gas to liquid and back: the line fills, and then the gas pushes the liquid out.
        [Test]
        public void ALineTakesLiquidAfterGasAndGasAfterLiquid()
        {
            var c = Build("Methane", flow: 1.0, p: 20e5, di: 4.0, length: 50.0, valveDrop: 5e5, second: "N-octane", secondFraction: 1e-4);
            void Feed(double octane, double flow)
            {
                c.Feed.SetOverallComposition(new[] { 1.0 - octane, octane });
                c.Feed.SetTemperature(298.15);
                c.Feed.SetMassFlow(flow);
                c.Feed.SpecType = DWSIM.Interfaces.Enums.StreamSpec.Temperature_and_Pressure;
                c.Feed.PropertyPackage.CurrentMaterialStream = c.Feed;
                c.Feed.Calculate();
            }
            var octaneFull = c.Volume * 690.0;
            Run(c, 1.0, 10.0);
            Feed(0.9999, 3.0);
            Run(c, 5.0, 200.0);
            Print("dynamic, liquid", c);
            Assert.That(Holdup(c), Is.EqualTo(octaneFull).Within(0.05 * octaneFull));
            Assert.That(c.Product.GetMassFlow(), Is.EqualTo(3.0).Within(0.05));
            Feed(1e-4, 1.0);
            Run(c, 10.0, 1200.0);
            Print("dynamic, gas", c);
            Assert.That(Holdup(c), Is.LessThan(0.1 * octaneFull));
            Assert.That(c.Product.GetMassFlow(), Is.EqualTo(1.0).Within(0.05));
        }

        [Test]
        public void ATwoPhaseLineStaysNearItsSteadyState()
        {
            var c = Build("Methane", flow: 3.0, p: 20e5, di: 4.0, length: 50.0, valveDrop: 5e5, second: "N-octane", secondFraction: 0.2);
            double pin = c.Inlet.GetPressure(), pout = c.Outlet.GetPressure();
            Print("steady", c);
            Run(c, 1.0, 60.0);
            Print("dynamic", c);
            Assert.That(c.Product.GetMassFlow(), Is.EqualTo(3.0).Within(0.03));
            Assert.That(c.Inlet.GetPressure(), Is.EqualTo(pin).Within(0.02 * pin));
            Assert.That(c.Outlet.GetPressure(), Is.EqualTo(pout).Within(0.02 * pout));
        }

        // The outlet of a line that loses heat has to settle at the steady-state outlet temperature.
        [TestCase("Water", 5e5, 2.0, 50.0, Water, 5.0, 300.0), TestCase("Methane", 20e5, 4.0, 500.0, 1.0, 0.5, 60.0)]
        public void TheHeatLossSettlesAtItsSteadyState(string compound, double p, double di, double length, double flow, double step, double duration)
        {
            var c = Build(compound, flow, t: 350.0, p: p, di: di, length: length, valveDrop: 1.5e5, u: compound == "Water" ? 100.0 : 10.0, tAmbient: 280.0);
            var tout = c.Outlet.GetTemperature();
            Print("steady", c);
            Run(c, step, duration);
            Print("dynamic", c);
            Assert.That(350.0 - c.Outlet.GetTemperature(), Is.EqualTo(350.0 - tout).Within(0.1 * (350.0 - tout)));
        }

        [Test]
        public void DynamicLayerTemperaturesFollowTheHeatTransferredPerSecond()
        {
            var c = Build(t: 298.15, increments: 2);
            var section = c.Pipe.Profile.Sections[1];
            section.Material = "PVC"; // k = 0.16 W/(m.K)
            var th = c.Pipe.ThermalProfile;
            th.TipoPerfil = ThermalEditorDefinitions.ThermalProfileType.Estimar_CGTC;
            th.Temp_amb_estimar = 323.15;
            th.Incluir_cti = th.Incluir_paredes = th.Incluir_isolamento = true;
            th.Incluir_cte = false;
            th.Espessura = 0.01;
            th.Condtermica = 0.045;
            Run(c, step: 2.0, duration: 4.0);

            double length = section.Comprimento / section.Incrementos;
            double de = section.DE * 0.0254, area = Math.PI * de * length;
            double wall = Math.Log(section.DE / section.DI) / (2 * Math.PI * length * 0.16);
            double insulation = Math.Log((de + 2 * th.Espessura) / de) / (2 * Math.PI * length * th.Condtermica);
            Assert.That(section.Results, Has.Count.EqualTo(section.Incrementos));
            foreach (var r in section.Results)
            {
                double watts = r.HeatTransferred.GetValueOrDefault() * 1000;
                Assert.That(watts, Is.Positive);
                Assert.That(r.HTC_internal, Is.Positive);
                double film = 1 / (area * r.HTC_internal);
                Assert.That(r.Wall_Temperature, Is.EqualTo(r.Internal_Temperature + watts * (film + wall)).Within(1e-8));
                Assert.That(r.Insulation_Temperature, Is.EqualTo(r.Wall_Temperature + watts * insulation).Within(1e-8));
            }
        }

        // Hot water enters a cold line: it arrives after the time the flow takes to replace the content, and the
        // energy that the line gains is the one that came in less the one that left.
        [Test]
        public void ATemperatureFrontTravelsAtTheSpeedOfTheFlow()
        {
            var c = Build(increments: 10);
            var rho = c.Feed.Phases[0].Properties.density.GetValueOrDefault();
            var residence = c.Volume * rho / Water;
            var crossing = 0.0;
            var hot = false;
            Run(c, 1.0, 90.0, t =>
            {
                if (!hot) { hot = true; c.Feed.SetTemperature(318.15); c.Feed.SpecType = DWSIM.Interfaces.Enums.StreamSpec.Temperature_and_Pressure; c.Feed.PropertyPackage.CurrentMaterialStream = c.Feed; c.Feed.Calculate(); return; }
                if (crossing == 0.0 && c.Outlet.GetTemperature() > 308.15) crossing = t - 1.0;
            });
            Print($"residence {residence:F1} s, front at {crossing:F1} s, dynamic", c);
            Assert.That(crossing, Is.EqualTo(residence).Within(0.1 * residence));
            Assert.That(c.Outlet.GetTemperature(), Is.EqualTo(318.15).Within(0.05));
        }

        // The feed holds its pressure: the line takes the flow that the steady state has at that pressure.
        [TestCase(1), TestCase(2)]
        public void AFeedOnPressureGivesTheSteadyFlow(int pipes)
        {
            var c = Build(pipes: pipes, rise: 3.0);
            c.Feed.DynamicsSpec = DynamicsSpecType.Pressure;
            c.Feed.SetMassFlow(0.3 * Water);
            double pin = c.Feed.GetPressure(), pout = c.Outlet.GetPressure();
            Print("steady", c);
            Run(c, 5.0, 60.0);
            Print("dynamic", c);
            Assert.That(c.Feed.GetPressure(), Is.EqualTo(pin).Within(1e-6 * pin));
            Assert.That(c.Feed.GetMassFlow(), Is.EqualTo(Water).Within(0.005 * Water));
            Assert.That(c.Product.GetMassFlow(), Is.EqualTo(Water).Within(0.005 * Water));
            Assert.That(c.Outlet.GetPressure(), Is.EqualTo(pout).Within(0.005 * pout));
        }

        // A valve on each side: closing the one downstream raises the pressure and cuts the flow through both, and
        // shutting it brings the line to the pressure of the source.
        [Test]
        public void AValveOnEachSideSettlesOnOneFlow()
        {
            var c = Build(p: 10e5, upstreamValve: true);
            c.Feed.DynamicsSpec = DynamicsSpecType.Pressure;
            double pin = c.Inlet.GetPressure();
            Run(c, 5.0, 60.0);
            Print("dynamic, open", c);
            Assert.That(c.Inlet.GetPressure(), Is.EqualTo(pin).Within(0.005 * pin));
            Assert.That(c.Product.GetMassFlow(), Is.EqualTo(Water).Within(0.005 * Water));

            c.Downstream.OpeningPct = 50.0;
            Run(c, 5.0, 60.0);
            Print("dynamic, half open", c);
            var w = c.Product.GetMassFlow();
            Assert.That(w, Is.LessThan(0.9 * Water).And.GreaterThan(0.3 * Water));
            Assert.That(c.Inlet.GetMassFlow(), Is.EqualTo(w).Within(0.005 * w));
            Assert.That(c.Inlet.GetPressure(), Is.GreaterThan(pin));

            c.Downstream.OpeningPct = 0.0;
            Run(c, 5.0, 60.0);
            Print("dynamic, shut", c);
            Assert.That(c.Product.GetMassFlow(), Is.EqualTo(0.0).Within(1e-3));
            Assert.That(c.Inlet.GetMassFlow(), Is.EqualTo(0.0).Within(1e-2));
            Assert.That(c.Outlet.GetPressure(), Is.EqualTo(10e5).Within(0.01 * 10e5));

            c.Downstream.OpeningPct = 100.0;
            Run(c, 5.0, 60.0);
            Print("dynamic, open again", c);
            Assert.That(c.Product.GetMassFlow(), Is.EqualTo(Water).Within(0.005 * Water));
        }

        // The flow through a closing valve is given by the feed: the pressure rises with the square of W / Kv.
        [Test]
        public void AFeedOnFlowPushesThroughAPartlyOpenValve()
        {
            var c = Build();
            double drop = c.Outlet.GetPressure() - c.Product.GetPressure(), kv = c.Downstream.GetEffectiveKv();
            c.Downstream.OpeningPct = 80.0;
            var ratio = kv / c.Downstream.GetEffectiveKv();
            Run(c, 5.0, 60.0);
            Print("dynamic", c);
            Assert.That(c.Outlet.GetPressure() - c.Product.GetPressure(), Is.EqualTo(drop * ratio * ratio).Within(0.01 * drop * ratio * ratio));

            c.Downstream.OpeningPct = 0.0;
            var e = Assert.Throws<AssertionException>(() => Run(c, 5.0, 10.0));
            Assert.That(e!.Message, Does.Contain("can't pass the flow"));
        }

        [Test]
        public void ALineOfOneIncrementRuns()
        {
            var c = Build(increments: 1);
            Run(c, 5.0, 30.0);
            Assert.That(c.Product.GetMassFlow(), Is.EqualTo(Water).Within(1e-3 * Water));
            var g = Build("Methane", flow: 1.0, p: 20e5, di: 8.0, length: 200.0, valveDrop: 5e5, increments: 1);
            Run(g, 0.5, 30.0);
            Print("dynamic, gas", g);
            Assert.That(g.Product.GetMassFlow(), Is.EqualTo(1.0).Within(0.02));
        }

        // Water close to its boiling point flashes on its way down the line: the outlet cells carry vapour, and the
        // run still has to go on and to pass what comes in.
        [Test]
        public void ALineThatFlashesNearTheOutletRuns()
        {
            var c = Build(t: 423.0, p: 5e5, length: 100.0, valveDrop: 1e5, flow: 1.2 * Water);
            Print("steady", c);
            Run(c, 5.0, 120.0);
            Print("dynamic", c);
            Assert.That(c.Product.GetMassFlow(), Is.EqualTo(1.2 * Water).Within(0.02 * 1.2 * Water));
        }
    }
}
