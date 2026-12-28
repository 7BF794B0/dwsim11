//    Valves and machines in series in dynamic mode, without a holdup between them.
//    Copyright 2026 Daniel Wagner Oliveira de Medeiros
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
using DWSIM.Automation.DynamicRunner.Setup;
using DWSIM.GlobalSettings;
using DWSIM.Interfaces.Enums.GraphicObjects;
using DWSIM.Thermodynamics.Streams;
using DWSIM.UnitOperations.UnitOperations;
using NUnit.Framework;
using Curve = DWSIM.UnitOperations.UnitOperations.Auxiliary.PumpOps.Curve;
using DynamicsSpecType = DWSIM.Interfaces.Enums.Dynamics.DynamicsSpecType;

namespace DWSIM.Engine.SmokeTests
{
    /// <summary>
    /// A line of valves and a compressor in series, with no vessel between them, carries one flow in dynamic mode. Each
    /// valve used to calculate its flow from the pressures that the streams between the elements kept from the start of
    /// the run, so after a change at the end of the line the flows along it didn't agree and the mass didn't balance.
    /// </summary>
    [TestFixture]
    public class DynamicsSeriesLineTests
    {
        [OneTimeSetUp]
        public void Setup()
        {
            Settings.AutomationMode = true;
            Settings.InspectorEnabled = false;
            Settings.CultureInfo = "en";
            FlowsheetBase.FlowsheetBase.AddPropPacks();
        }

        private sealed class Line
        {
            public DWSIM.DynamicRunner.Flowsheet Flowsheet = null!;
            public List<MaterialStream> Streams = new List<MaterialStream>();
            public MaterialStream Feed => Streams[0];
            public MaterialStream Product => Streams[Streams.Count - 1];
        }

        // Nitrogen at 293 K. Each item of "elements" is "V<Kv>" for a gas valve or "C" for a compressor on its head curve.
        private static Line Build(double feedPa, double feedKgPerHour, DynamicsSpecType feedSpec, params string[] elements)
        {
            var fs = new DWSIM.DynamicRunner.Flowsheet(null, null);
            fs.Init();
            fs.AddCompound("Nitrogen");
            var pp = new DWSIM.Thermodynamics.PropertyPackages.PengRobinsonPropertyPackage { Flowsheet = fs };
            fs.AddPropertyPackage(pp);

            var line = new Line { Flowsheet = fs };
            MaterialStream Stream(string tag)
            {
                var ms = (MaterialStream)fs.SimulationObjects[fs.AddObject(ObjectType.MaterialStream, 0, 0, tag).Name];
                ms.SetFlowsheet(fs);
                ms.SetPropertyPackage(pp);
                ms.DynamicsSpec = DynamicsSpecType.Pressure;
                line.Streams.Add(ms);
                return ms;
            }

            var upstream = Stream("S0");
            for (int i = 0; i < elements.Length; i++)
            {
                DWSIM.UnitOperations.UnitOperations.UnitOpBaseClass uo;
                if (elements[i] == "C")
                {
                    var c = (Compressor)fs.SimulationObjects[fs.AddObject(ObjectType.Compressor, 0, 0, "C-" + i).Name];
                    c.CalcMode = Compressor.CalculationMode.Curves;
                    c.ProcessPath = Compressor.ProcessPathType.Adiabatic;
                    c.AdiabaticEfficiency = 75.0;
                    c.Curves.Clear();
                    var set = c.CreateCurves();
                    var h = set["HEAD"];
                    h.Enabled = true; h.xunit = "m3/s @ P,T"; h.yunit = "m";
                    h.X = new List<double> { 0.02, 0.04, 0.06, 0.08, 0.10 };
                    h.Y = new List<double> { 1500.0, 1450.0, 1350.0, 1200.0, 1000.0 };
                    c.Curves[3000] = set;
                    c.Speed = 3000;
                    uo = c;
                }
                else
                {
                    var v = (Valve)fs.SimulationObjects[fs.AddObject(ObjectType.Valve, 0, 0, "V-" + i).Name];
                    v.CalcMode = Valve.CalculationMode.Kv_Gas;
                    v.Kv = double.Parse(elements[i].Substring(1), System.Globalization.CultureInfo.InvariantCulture);
                    v.OpeningPct = 100.0;
                    uo = v;
                }
                uo.SetFlowsheet(fs);
                uo.PropertyPackage = pp;
                uo.CreateDynamicProperties();
                var downstream = Stream("S" + (i + 1));
                fs.ConnectObjects(upstream.GraphicObject, uo.GraphicObject, 0, 0);
                fs.ConnectObjects(uo.GraphicObject, downstream.GraphicObject, 0, 0);
                if (uo is Compressor)
                {
                    var es = fs.SimulationObjects[fs.AddObject(ObjectType.EnergyStream, 0, 0, "E-" + i).Name];
                    fs.ConnectObjects(es.GraphicObject, uo.GraphicObject, 0, 1);
                }
                upstream = downstream;
            }

            line.Feed.SetTemperature(293.15);
            line.Feed.SetPressure(feedPa);
            line.Feed.SetMassFlow(feedKgPerHour / 3600.0);
            line.Feed.SetOverallComposition(new[] { 1.0 });
            line.Feed.DynamicsSpec = feedSpec;

            var errors = fs.SolveFlowsheet2();
            Assert.That(errors, Is.Empty, "steady state: " + string.Join("; ", errors.Select(e => e.Message)));

            var integrator = new DWSIM.DynamicsManager.Integrator
            {
                ID = "line", Description = "line",
                IntegrationStep = TimeSpan.FromSeconds(2),
                Duration = TimeSpan.FromSeconds(20),
                ShouldCalculateEquilibrium = true,
                ShouldCalculatePressureFlow = true,
                ShouldCalculateControl = true
            };
            fs.DynamicsManager.IntegratorList["line"] = integrator;
            fs.DynamicsManager.ScheduleList["line"] = new DWSIM.DynamicsManager.Schedule
            {
                ID = "line", Description = "line", CurrentIntegrator = "line", UseCurrentStateAsInitial = true
            };
            fs.DynamicsManager.CurrentSchedule = "line";
            return line;
        }

        private static void Run(Line line)
        {
            line.Flowsheet.DynamicMode = true;
            var result = new IntegratorRunner(line.Flowsheet).Run(new IntegratorRunOptions { Schedule = "line", RestoreInitialState = false });
            Assert.That(result.Exceptions, Is.Empty, string.Join(Environment.NewLine, result.Exceptions.Select(e => e.ToString())));
            foreach (var s in line.Streams)
                TestContext.WriteLine($"{s.GraphicObject.Tag}: {s.GetMassFlow() * 3600.0:F3} kg/h at {s.GetPressure() / 1000.0:F3} kPa");
        }

        [Test]
        public void ValvesAndACompressorInSeriesCarryOneFlowAfterTheOutletPressureFalls()
        {
            var line = Build(150000.0, 300.0, DynamicsSpecType.Pressure, "V40", "C", "V30", "V60");
            line.Product.SetPressure(0.85 * line.Product.GetPressure());

            Assert.That(SeriesLines.FindLines(line.Flowsheet), Has.Count.EqualTo(1));
            Run(line);

            var w = line.Feed.GetMassFlow();
            Assert.That(w, Is.GreaterThan(300.0 / 3600.0), "a lower outlet pressure draws more through the line");
            foreach (var s in line.Streams)
                Assert.That(s.GetMassFlow(), Is.EqualTo(w).Within(1.0E-6 * w), s.GraphicObject.Tag + " carries the flow of the line");
            for (int i = 1; i < line.Streams.Count; i++)
                Assert.That(line.Streams[i].GetPressure(), Is.Not.EqualTo(line.Streams[i - 1].GetPressure()), "each element changes the pressure");
        }

        [Test]
        public void TheFlowHeldByTheFeedPassesThroughValvesInSeries()
        {
            var line = Build(500000.0, 600.0, DynamicsSpecType.Flow, "V20", "V20", "V20");
            line.Product.SetPressure(0.8 * line.Product.GetPressure());
            Run(line);

            var w = 600.0 / 3600.0;
            foreach (var s in line.Streams)
                Assert.That(s.GetMassFlow(), Is.EqualTo(w).Within(1.0E-6 * w), s.GraphicObject.Tag + " carries the flow that the feed holds");
            for (int i = 1; i < line.Streams.Count; i++)
                Assert.That(line.Streams[i].GetPressure(), Is.LessThan(line.Streams[i - 1].GetPressure()), "the pressure falls across each valve");
        }

        [Test]
        public void TheReadinessCheckWarnsAboutValvesOnBothSidesOfAMixer()
        {
            var line = Build(500000.0, 600.0, DynamicsSpecType.Flow, "V20", "V20");
            var fs = line.Flowsheet;
            Assert.That(DynamicsReadiness.Check(fs).Any(i => i.Code == "SERIES_LINE_JUNCTION"), Is.False, "a line without a junction is solved as one");

            // put a mixer between the two valves
            var middle = line.Streams[1];
            var v2 = fs.SimulationObjects.Values.OfType<Valve>().Single(v => v.GraphicObject.Tag == "V-1");
            fs.DisconnectObjects(middle.GraphicObject, v2.GraphicObject);
            var mixer = fs.SimulationObjects[fs.AddObject(ObjectType.NodeIn, 0, 0, "MIX-1").Name];
            var joined = (MaterialStream)fs.SimulationObjects[fs.AddObject(ObjectType.MaterialStream, 0, 0, "S1b").Name];
            fs.ConnectObjects(middle.GraphicObject, mixer.GraphicObject, 0, 0);
            fs.ConnectObjects(mixer.GraphicObject, joined.GraphicObject, 0, 0);
            fs.ConnectObjects(joined.GraphicObject, v2.GraphicObject, 0, 0);

            var issue = DynamicsReadiness.Check(fs).SingleOrDefault(i => i.Code == "SERIES_LINE_JUNCTION");
            Assert.That(issue, Is.Not.Null, "valves on both sides of a mixer don't share a flow");
            Assert.That(issue!.ObjectTag, Is.EqualTo("MIX-1"));
            Assert.That(issue.Message, Does.Contain("V-0").And.Contain("V-1"));
        }
    }
}
