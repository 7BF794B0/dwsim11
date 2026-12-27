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
        public void CoCurrentOutletUsesTheLastIntegratedStep(double stepFraction, int steps, bool reload)
        {
            const double diameter = 0.032;
            const double length = 0.002;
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
                .WithMolarFlow(2.0.MolPerSecond())
                .SetCompoundMolarFlow("N-butane", 1.0).SetCompoundMolarFlow("Isobutane", 1.0);
            var pfr = fs.AddPFR("PFR").WithOperationMode(OperationMode.HeatExchange).WithReactionSet("DefaultSet")
                .ConnectFeed(feed).ConnectProduct(fs.AddMaterialStream("Product"))
                .ConnectEnergyFeed(fs.AddEnergyStream("Duty"), 1).Object;
            pfr.Volume = Math.PI * diameter * diameter / 4.0 * length;
            pfr.Length = length;
            pfr.dV = stepFraction;
            pfr.UseUserDefinedPressureDrop = true;
            pfr.UserDefinedPressureDrop = 0.0;
            pfr.HeatExchangeCoolantFlowDirection = HeatExchangeCoolantMode.CoCurrent;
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
            double coolantDuty = pfr.CoolantMassFlowRate * pfr.CoolantSpecificHeat
                * (pfr.CoolantInletTemperature - pfr.CoolantOutletTemperature) / 1000.0;
            double processDuty = inlet.GetMassFlow() * (outlet.GetMassEnthalpy() - inlet.GetMassEnthalpy());

            Assert.That(pfr.dV, Is.EqualTo(stepFraction));
            Assert.That(pfr.Profile, Has.Count.EqualTo(steps + 1));
            Assert.That(pfr.Profile[^1].Item1, Is.EqualTo(length).Within(1e-14));
            Assert.That(pfr.DeltaQ, Is.GreaterThan(0.0));
            Assert.That(coolantDuty, Is.EqualTo(pfr.DeltaQ).Within(1e-10));
            Assert.That(processDuty, Is.EqualTo(pfr.DeltaQ).Within(1e-6));
        }

        // With a large driving force the temperature of each step needs several iterations to converge.
        // The heat of a step is counted once, so the reported duty matches the enthalpy change of the stream.
        [TestCase(HeatExchangeCoolantMode.ConstantTemperature, 0.1)]
        [TestCase(HeatExchangeCoolantMode.ConstantTemperature, 0.02)]
        [TestCase(HeatExchangeCoolantMode.CoCurrent, 0.1)]
        [TestCase(HeatExchangeCoolantMode.CounterCurrent, 0.1)]
        public void HeatOfEachStepIsCountedOnce(HeatExchangeCoolantMode coolantMode, double stepFraction)
        {
            const double diameter = 0.05;
            const double length = 2.0;
            var fs = Flowsheet.Create()
                .WithCompounds("N-butane", "Isobutane")
                .WithPropertyPackage(PropertyPackages.Raoult,
                    pp => pp.WithFlashSetting(FlashSetting.PHFlash_External_Loop_Tolerance, 1e-9));

            var stoichiometry = new Dictionary<string, double> { ["N-butane"] = -1.0, ["Isobutane"] = 1.0 };
            var orders = new Dictionary<string, double> { ["N-butane"] = 0.0, ["Isobutane"] = 0.0 };
            var reaction = fs.DefineKineticReaction("Isomerization", stoichiometry, orders, orders,
                "N-butane", "Vapor", "Molar Concentration", "mol/m3", "mol/[m3.s]", 0.0, 0.0);
            fs.ReactionSet("DefaultSet").Add(reaction);

            var feed = fs.AddMaterialStream("Feed").At(400.0.Kelvin(), 100000.0.Pascal())
                .WithMolarFlow(0.5.MolPerSecond())
                .SetCompoundMolarFlow("N-butane", 0.25).SetCompoundMolarFlow("Isobutane", 0.25);
            var pfr = fs.AddPFR("PFR").WithOperationMode(OperationMode.HeatExchange).WithReactionSet("DefaultSet")
                .ConnectFeed(feed).ConnectProduct(fs.AddMaterialStream("Product"))
                .ConnectEnergyFeed(fs.AddEnergyStream("Duty"), 1).Object;
            pfr.Volume = Math.PI * diameter * diameter / 4.0 * length;
            pfr.Length = length;
            pfr.dV = stepFraction;
            pfr.UseUserDefinedPressureDrop = true;
            pfr.UserDefinedPressureDrop = 0.0;
            pfr.HeatExchangeCoolantFlowDirection = coolantMode;
            pfr.OverallHeatTransferCoefficient = 100.0;
            pfr.CoolantInletTemperature = 600.0;
            pfr.CoolantMassFlowRate = 0.5;
            pfr.CoolantSpecificHeat = 4000.0;

            fs.Solve();

            var inlet = (MaterialStream)fs.Inner.GetFlowsheetSimulationObject("Feed");
            var outlet = (MaterialStream)fs.Inner.GetFlowsheetSimulationObject("Product");
            double processDuty = inlet.GetMassFlow() * (outlet.GetMassEnthalpy() - inlet.GetMassEnthalpy());

            Assert.That(outlet.GetTemperature() - inlet.GetTemperature(), Is.GreaterThan(20.0));
            Assert.That(pfr.DeltaQ, Is.GreaterThan(0.0));
            Assert.That(pfr.DeltaQ.Value, Is.EqualTo(processDuty).Within(1e-6 * processDuty));
            if (coolantMode == HeatExchangeCoolantMode.CoCurrent)
            {
                double coolantDuty = pfr.CoolantMassFlowRate * pfr.CoolantSpecificHeat
                    * (pfr.CoolantInletTemperature - pfr.CoolantOutletTemperature) / 1000.0;
                Assert.That(coolantDuty, Is.EqualTo(pfr.DeltaQ.Value).Within(1e-6 * processDuty));
            }
        }
    }
}
