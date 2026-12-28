//    The flow axis of compressor and expander performance curves.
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

using System.Collections.Generic;
using DWSIM.Automation.FluentAPI;
using NUnit.Framework;
using CompressorUO = DWSIM.UnitOperations.UnitOperations.Compressor;
using Curve = DWSIM.UnitOperations.UnitOperations.Auxiliary.PumpOps.Curve;
using ExpanderUO = DWSIM.UnitOperations.UnitOperations.Expander;
using FluentFlowsheet = DWSIM.Automation.FluentAPI.Flowsheet;

namespace DWSIM.Engine.SmokeTests
{
    /// <summary>
    /// A compressor or expander curve is read at the actual inlet flow when its flow unit is a volume at P,T,
    /// with or without the "@ P,T" suffix, and at the molar flow when the unit is molar or a volume at reference
    /// conditions. A curve entered in "m3/s" used to be read at the molar flow, so the head stayed on the
    /// extrapolated end of the curve whatever the inlet flow was.
    /// </summary>
    [TestFixture]
    public class CompressorCurveFlowUnitTests
    {
        // head of a nitrogen compressor at 2895 rpm, flow as actual m3/s at the inlet
        private static readonly List<double> Flow = new List<double> { 0.13611, 0.14444, 0.15278, 0.16111, 0.16944, 0.17778, 0.18972, 0.19444, 0.20278, 0.21111, 0.21944, 0.22778, 0.23611, 0.24444, 0.25 };
        private static readonly List<double> Head = new List<double> { 727.9, 711.2, 693.7, 676.2, 657.8, 639.4, 612.3, 600.9, 581.6, 561.5, 540.4, 519.4, 497.5, 475.6, 460.7 };

        [OneTimeSetUp]
        public void Setup()
        {
            DWSIM.GlobalSettings.Settings.AutomationMode = true;
            DWSIM.GlobalSettings.Settings.InspectorEnabled = false;
            DWSIM.GlobalSettings.Settings.CultureInfo = "en";
        }

        [TestCase("m3/s @ P,T", true)]
        [TestCase("m3/h @ P,T", true)]
        [TestCase("m3/s", true)]
        [TestCase("m3/h", true)]
        [TestCase("ft3/min", true)]
        [TestCase("m3/d @ 0 C, 1 atm", false)]
        [TestCase("MMSCFD", false)]
        [TestCase("mol/s", false)]
        [TestCase("kmol/h", false)]
        [TestCase("", false)]
        public void TheFlowUnitPicksTheFlowTheCurveIsReadAt(string xunit, bool actualFlow)
        {
            Assert.That(Curve.ReadsActualFlow(xunit), Is.EqualTo(actualFlow));
        }

        [TestCase("m3/s")]
        [TestCase("m3/s @ P,T")]
        public void TheCompressorAndTheExpanderReadAVolumeUnitAtTheActualFlow(string xunit)
        {
            var compressor = new CompressorUO();
            compressor.Curves.Clear();
            compressor.Curves[2895] = HeadCurve(compressor.CreateCurves(), xunit);
            var expander = new ExpanderUO();
            expander.Curves.Clear();
            expander.Curves[2895] = HeadCurve(expander.CreateCurves(), xunit);

            // 0.24 m3/s of nitrogen near 1 atm is about 9.3 mol/s, far beyond the flow axis of the curve
            double ch = 0.0, eh = 0.0, power = 0.0, efficiency = 0.0;
            compressor.ReadCurveMap(0.24, 9.3, 2895.0, ref ch, ref power, ref efficiency);
            expander.ReadCurveMap(0.24, 9.3, 2895.0, ref eh, ref power, ref efficiency);

            Assert.That(ch, Is.InRange(475.6, 497.5), "compressor head between the points at 0.236 and 0.244 m3/s");
            Assert.That(eh, Is.InRange(475.6, 497.5), "expander head between the points at 0.236 and 0.244 m3/s");
        }

        [Test]
        public void TheHeadOfACompressorFollowsItsCurveWhenTheFlowChanges()
        {
            var fs = FluentFlowsheet.Create("CompressorCurveFlowUnit").WithCompound("Nitrogen")
                .WithPropertyPackage(PropertyPackages.PengRobinson);
            var suction = fs.AddMaterialStream("suction").At(293.15.Kelvin(), 93661.0.Pascal())
                .WithMassFlow((950.0 / 3600.0).KgPerSecond()).WithComposition(c => c.Mass("Nitrogen", 1.0));
            var discharge = fs.AddMaterialStream("discharge");
            var power = fs.AddEnergyStream("power");
            var compressor = fs.AddCompressor("C-1")
                .WithCalcMode(CompressorUO.CalculationMode.Curves)
                .WithProcessPath(CompressorUO.ProcessPathType.Adiabatic)
                .WithAdiabaticEfficiencyPercent(48.0)
                .ConnectFeed(suction, 0)
                .ConnectProduct(discharge, 0)
                .ConnectEnergyFeed(power, 1);
            compressor.Object.Curves.Clear();
            compressor.Object.Curves[2895] = HeadCurve(compressor.Object.CreateCurves(), "m3/s");
            compressor.Object.Speed = 2895;

            var heads = new List<double>();
            var flows = new List<double>();
            var inlet = new List<double>();
            foreach (var kgh in new[] { 600.0, 800.0, 950.0 })
            {
                suction.Object.SetMassFlow(kgh / 3600.0);
                fs.Solve();
                heads.Add(compressor.Object.CurveHead);
                flows.Add(compressor.Object.CurveFlow);
                inlet.Add(suction.VolumetricFlowM3PerSecond);
                TestContext.WriteLine($"{kgh} kg/h: inlet {suction.VolumetricFlowM3PerSecond:0.0000} m3/s, curve flow {compressor.Object.CurveFlow:0.0000} m3/s, head {compressor.Object.CurveHead:0.0} m");
            }

            for (int i = 0; i < heads.Count; i++)
            {
                Assert.That(flows[i], Is.EqualTo(inlet[i]).Within(1e-9), "the operating point carries the actual inlet flow");
                Assert.That(flows[i], Is.InRange(Flow[0], Flow[Flow.Count - 1]), "the inlet flows of the test lie on the curve");
            }
            Assert.That(heads[0], Is.GreaterThan(heads[1] + 50.0), "the head falls as the flow rises");
            Assert.That(heads[1], Is.GreaterThan(heads[2] + 50.0), "the head falls as the flow rises");
            Assert.That(heads[2], Is.InRange(460.7, 540.4), "950 kg/h sits near the right end of the curve");
        }

        [Test]
        public void AFlowOutsideTheCurveStopsTheCompressorAndTheExpanderWithAnError()
        {
            var compressor = new CompressorUO();
            compressor.Curves.Clear();
            compressor.Curves[2895] = HeadCurve(compressor.CreateCurves(), "m3/s @ P,T");
            var expander = new ExpanderUO();
            expander.Curves.Clear();
            expander.Curves[2895] = HeadCurve(expander.CreateCurves(), "m3/s @ P,T");
            double head = 0.0, power = 0.0, efficiency = 0.0;

            var ex = Assert.Throws<System.ArgumentException>(() => compressor.ReadCurveMap(0.30, 10.0, 2895.0, ref head, ref power, ref efficiency));
            TestContext.WriteLine(ex!.Message);
            Assert.That(ex.Message, Does.Contain("compressor").And.Contain("2895").And.Contain("0.3").And.Contain("0.1361").And.Contain("0.25"));
            Assert.Throws<System.ArgumentException>(() => compressor.ReadCurveMap(0.10, 10.0, 2895.0, ref head, ref power, ref efficiency), "below the first point too");
            ex = Assert.Throws<System.ArgumentException>(() => expander.ReadCurveMap(0.30, 10.0, 2895.0, ref head, ref power, ref efficiency));
            Assert.That(ex!.Message, Does.Contain("expander"));

            // in dynamics the end of the curve is read instead
            compressor.ReadCurveMap(0.30, 10.0, 2895.0, ref head, ref power, ref efficiency, true);
            Assert.That(head, Is.EqualTo(460.7).Within(1e-6));
            compressor.ReadCurveMap(0.10, 10.0, 2895.0, ref head, ref power, ref efficiency, true);
            Assert.That(head, Is.EqualTo(727.9).Within(1e-6));
        }

        [Test]
        public void OnlyTheSpeedsThatAReadingDependsOnAreChecked()
        {
            // two measured speeds whose flow ranges don't overlap
            var compressor = new CompressorUO();
            compressor.Curves.Clear();
            compressor.Curves[2895] = HeadCurve(compressor.CreateCurves(), "m3/s @ P,T");
            var low = compressor.CreateCurves();
            var h = low["HEAD"];
            h.Enabled = true; h.xunit = "m3/s @ P,T"; h.yunit = "m";
            h.X = new List<double> { 0.0544, 0.0711, 0.0844, 0.1 };
            h.Y = new List<double> { 116.5, 102.3, 89.8, 73.7 };
            compressor.Curves[1158] = low;
            double head = 0.0, power = 0.0, efficiency = 0.0;

            // at a measured speed only that set counts
            compressor.ReadCurveMap(0.08, 4.0, 1158.0, ref head, ref power, ref efficiency);
            Assert.That(head, Is.InRange(89.8, 102.3));
            compressor.ReadCurveMap(0.24, 9.3, 2895.0, ref head, ref power, ref efficiency);
            Assert.That(head, Is.InRange(475.6, 497.5));
            Assert.Throws<System.ArgumentException>(() => compressor.ReadCurveMap(0.24, 9.3, 1158.0, ref head, ref power, ref efficiency));

            // between the two speeds both sets are read at the same flow, and here no flow lies on both
            var ex = Assert.Throws<System.ArgumentException>(() => compressor.ReadCurveMap(0.12, 5.0, 2000.0, ref head, ref power, ref efficiency));
            Assert.That(ex!.Message, Does.Contain("1158"));
        }

        private static Dictionary<string, Curve> HeadCurve(Dictionary<string, Curve> set, string xunit)
        {
            var h = set["HEAD"];
            h.Enabled = true;
            h.xunit = xunit;
            h.yunit = "m";
            h.X = new List<double>(Flow);
            h.Y = new List<double>(Head);
            return set;
        }
    }
}
