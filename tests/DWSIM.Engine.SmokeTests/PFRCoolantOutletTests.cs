using System;
using System.Collections.Generic;
using DWSIM.Automation.FluentAPI;
using DWSIM.GlobalSettings;
using DWSIM.Interfaces.Enums;
using DWSIM.Thermodynamics.Streams;
using DWSIM.UnitOperations.Reactors;
using NUnit.Framework;

namespace DWSIM.Engine.SmokeTests
{
    [TestFixture]
    public class PFRCoolantOutletTests
    {
        [OneTimeSetUp]
        public void Setup()
        {
            Settings.AutomationMode = true;
            Settings.InspectorEnabled = false;
            Settings.CultureInfo = "en";
        }

        // At this volume, adding 1600 steps of 0.000625 leaves a rounding-sized remainder.
        // Partial steps at 0.3 and 0.27 used to select an index outside the array and an unwritten slot, respectively.
        [TestCase(0.000625, 1601, false)]
        [TestCase(0.000625, 1601, true)]
        [TestCase(0.3, 4, false)]
        [TestCase(0.27, 4, false)]
        [TestCase(0.25, 4, false)]
        [TestCase(0.3, 4, true, HeatExchangeCoolantMode.CounterCurrent)]
        public void CoolantOutletUsesTheLastIntegratedStep(double stepFraction, int steps, bool reload,
            HeatExchangeCoolantMode coolantMode = HeatExchangeCoolantMode.CoCurrent)
        {
            const double length = 0.002;
            var (fs, pfr, _, _) = CreateHeatExchange(coolantMode, stepFraction,
                diameter: 0.032, length: length, feedFlow: 2.0);
            pfr.OverallHeatTransferCoefficient = 500.0;
            pfr.CoolantInletTemperature = 450.0;
            pfr.CoolantMassFlowRate = 0.001;
            pfr.CoolantSpecificHeat = 2000.0;

            if (reload)
            {
                var loaded = new DWSIM.Automation.Flowsheet2(null, null);
                loaded.Init();
                loaded.LoadFromXML(fs.Inner.SaveToXML());
                fs = Flowsheet.Wrap(loaded);
            }

            fs.Solve();

            pfr = (Reactor_PFR)fs.Inner.GetFlowsheetSimulationObject("PFR");
            var inlet = (MaterialStream)fs.Inner.GetFlowsheetSimulationObject("Feed");
            var outlet = (MaterialStream)fs.Inner.GetFlowsheetSimulationObject("Product");
            double processDuty = inlet.GetMassFlow() * (outlet.GetMassEnthalpy() - inlet.GetMassEnthalpy());

            Assert.That(pfr.dV, Is.EqualTo(stepFraction));
            Assert.That(pfr.Profile, Has.Count.EqualTo(steps + 1));
            Assert.That(pfr.Profile[^1].Item1, Is.EqualTo(length).Within(1e-14));
            Assert.That(pfr.DeltaQ, Is.GreaterThan(0.0));
            Assert.That(CoolantDuty(pfr), Is.EqualTo(pfr.DeltaQ).Within(1e-10));
            Assert.That(processDuty, Is.EqualTo(pfr.DeltaQ).Within(1e-6));
        }

        // With a large driving force the temperature of each step needs several iterations to converge.
        // The heat of a step is counted once, so the reported duty matches the enthalpy change of the stream.
        [TestCase(HeatExchangeCoolantMode.ConstantTemperature, 0.1)]
        [TestCase(HeatExchangeCoolantMode.ConstantTemperature, 0.02)]
        [TestCase(HeatExchangeCoolantMode.CoCurrent, 0.1)]
        [TestCase(HeatExchangeCoolantMode.CounterCurrent, 0.1)]
        [TestCase(HeatExchangeCoolantMode.CounterCurrent, 0.3, 300.0)]
        public void HeatOfEachStepIsCountedOnce(HeatExchangeCoolantMode coolantMode, double stepFraction,
            double coolantInlet = 600.0)
        {
            var (fs, pfr, inlet, outlet) = CreateHeatExchange(coolantMode, stepFraction);
            pfr.CoolantInletTemperature = coolantInlet;
            fs.Solve();

            double processDuty = inlet.GetMassFlow() * (outlet.GetMassEnthalpy() - inlet.GetMassEnthalpy());
            int direction = Math.Sign(coolantInlet - inlet.GetTemperature());

            Assert.That(direction * (outlet.GetTemperature() - inlet.GetTemperature()), Is.GreaterThan(20.0));
            Assert.That(direction * pfr.DeltaQ.Value, Is.GreaterThan(0.0));
            Assert.That(pfr.DeltaQ.Value, Is.EqualTo(processDuty).Within(1e-6 * Math.Abs(processDuty)));
            if (coolantMode != HeatExchangeCoolantMode.ConstantTemperature)
            {
                Assert.That(direction * (coolantInlet - pfr.CoolantOutletTemperature), Is.GreaterThan(0.0));
                Assert.That(CoolantDuty(pfr), Is.EqualTo(pfr.DeltaQ.Value).Within(1e-10));
            }
        }

        [Test]
        public void LowFlowCounterCurrentCoolantApproachesTheFeedTemperature()
        {
            var (fs, pfr, inlet, outlet) = CreateHeatExchange(HeatExchangeCoolantMode.CounterCurrent, 0.02);
            pfr.CoolantInletTemperature = 600.0;
            pfr.CoolantMassFlowRate = 0.0005;
            fs.Solve();

            // The hot coolant leaves at the cold end of the reactor, after giving up almost all
            // the heat it can transfer to the feed.
            Assert.That(pfr.CoolantOutletTemperature, Is.InRange(inlet.GetTemperature(), inlet.GetTemperature() + 0.01));
            Assert.That(pfr.CoolantOutletTemperature, Is.LessThan(outlet.GetTemperature()));
            Assert.That(CoolantDuty(pfr), Is.EqualTo(pfr.DeltaQ.Value).Within(1e-10));
        }

        [TestCase(600.0, 300.0, false)]
        [TestCase(300.0, 600.0, true)]
        public void CounterCurrentUsesTheConnectedUtilityInletTemperature(double connected, double manual, bool wall)
        {
            var (fs, pfr, inlet, outlet) = CreateHeatExchange(HeatExchangeCoolantMode.CounterCurrent, 0.3);
            var utility = fs.AddMaterialStream("Utility").At(connected.Kelvin(), 100000.0.Pascal())
                .WithMolarFlow(2.0.MolPerSecond())
                .SetCompoundMolarFlow("N-butane", 1.0).SetCompoundMolarFlow("Isobutane", 1.0).Object;
            var returnStream = fs.AddMaterialStream("Return").Object;
            pfr.ConnectFeedMaterialStream(utility, 2);
            pfr.ConnectProductMaterialStream(returnStream, 1);
            pfr.UseUtilityStream = true;
            pfr.CoolantInletTemperature = manual; // The manual setting would reverse heat transfer.
            pfr.UseWallProperties = wall;
            pfr.CalculateInternalHTC = wall;
            pfr.CalculateExternalHTC = wall;
            fs.Solve();

            int direction = Math.Sign(connected - inlet.GetTemperature());
            Assert.That(direction * (outlet.GetTemperature() - inlet.GetTemperature()), Is.GreaterThan(0.0));
            Assert.That(direction * (utility.GetMassEnthalpy() - returnStream.GetMassEnthalpy()), Is.GreaterThan(0.0));
            Assert.That(direction * (utility.GetTemperature() - returnStream.GetTemperature()), Is.GreaterThan(0.0));
            Assert.That(returnStream.GetTemperature(), Is.EqualTo(pfr.CoolantOutletTemperature).Within(1e-6));
            double coolantDuty = utility.GetMassFlow() * utility.Phases[0].Properties.heatCapacityCp.Value
                * (utility.GetTemperature() - returnStream.GetTemperature());
            Assert.That(coolantDuty, Is.EqualTo(pfr.DeltaQ.Value).Within(1e-6));
        }

        [Test]
        public void CounterCurrentWithEqualInletTemperaturesExchangesNoHeat()
        {
            var (fs, pfr, inlet, outlet) = CreateHeatExchange(HeatExchangeCoolantMode.CounterCurrent, 0.3);
            pfr.CoolantInletTemperature = 400.0;
            fs.Solve();
            Assert.That(pfr.DeltaQ.Value, Is.Zero.Within(1e-8));
            Assert.That(pfr.CoolantOutletTemperature, Is.EqualTo(pfr.CoolantInletTemperature).Within(1e-6));
            Assert.That(outlet.GetTemperature(), Is.EqualTo(inlet.GetTemperature()).Within(1e-6));
        }

        private static double CoolantDuty(Reactor_PFR pfr) =>
            pfr.CoolantMassFlowRate * pfr.CoolantSpecificHeat
                * (pfr.CoolantInletTemperature - pfr.CoolantOutletTemperature) / 1000.0;

        private static (Flowsheet, Reactor_PFR, MaterialStream, MaterialStream) CreateHeatExchange(
            HeatExchangeCoolantMode coolantMode, double stepFraction,
            double diameter = 0.05, double length = 2.0, double feedFlow = 0.5)
        {
            var fs = Flowsheet.Create()
                .WithCompounds("N-butane", "Isobutane")
                // Resolve the small per-step enthalpy changes on the fine mesh.
                .WithPropertyPackage(PropertyPackages.Raoult,
                    pp => pp.WithFlashSetting(FlashSetting.PHFlash_External_Loop_Tolerance, 1e-9));

            // A zero-rate isomerization isolates heat transfer from reaction heat.
            var stoichiometry = new Dictionary<string, double> { ["N-butane"] = -1.0, ["Isobutane"] = 1.0 };
            var orders = new Dictionary<string, double> { ["N-butane"] = 0.0, ["Isobutane"] = 0.0 };
            var reaction = fs.DefineKineticReaction("Isomerization", stoichiometry, orders, orders,
                "N-butane", "Vapor", "Molar Concentration", "mol/m3", "mol/[m3.s]", 0.0, 0.0);
            fs.ReactionSet("DefaultSet").Add(reaction);

            var feed = fs.AddMaterialStream("Feed").At(400.0.Kelvin(), 100000.0.Pascal())
                .WithMolarFlow(feedFlow.MolPerSecond())
                .SetCompoundMolarFlow("N-butane", feedFlow / 2).SetCompoundMolarFlow("Isobutane", feedFlow / 2);
            var product = fs.AddMaterialStream("Product");
            var pfr = fs.AddPFR("PFR").WithOperationMode(OperationMode.HeatExchange).WithReactionSet("DefaultSet")
                .ConnectFeed(feed).ConnectProduct(product)
                .ConnectEnergyFeed(fs.AddEnergyStream("Duty"), 1).Object;
            pfr.Volume = Math.PI * diameter * diameter / 4.0 * length;
            pfr.Length = length;
            pfr.Diameter = diameter;
            pfr.dV = stepFraction;
            pfr.UseUserDefinedPressureDrop = true;
            pfr.UserDefinedPressureDrop = 0.0;
            pfr.HeatExchangeCoolantFlowDirection = coolantMode;
            pfr.OverallHeatTransferCoefficient = 100.0;
            pfr.CoolantMassFlowRate = 0.5;
            pfr.CoolantSpecificHeat = 4000.0;

            return (fs, pfr, feed.Object, product.Object);
        }
    }
}
