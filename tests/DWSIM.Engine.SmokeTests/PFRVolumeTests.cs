using System;
using System.Collections.Generic;
using System.Linq;
using DWSIM.Automation.FluentAPI;
using DWSIM.GlobalSettings;
using DWSIM.Interfaces.Enums;
using DWSIM.Thermodynamics.Streams;
using DWSIM.UnitOperations.Reactors;
using NUnit.Framework;

namespace DWSIM.Engine.SmokeTests
{
    [TestFixture]
    public class PFRVolumeTests
    {
        [OneTimeSetUp]
        public void Setup()
        {
            Settings.AutomationMode = true;
            Settings.InspectorEnabled = false;
            Settings.CultureInfo = "en";
        }

        // Radau can reach its minimum step when depletion coincides with the end
        // of a trial, either after subdivision (1.6) or on the original step (2.0).
        [TestCase(0, 0.01, 1.6)]
        [TestCase(0, 0.01, 2.0)]
        [TestCase(0, 0.25)]
        [TestCase(1, 0.25)]
        [TestCase(2, 0.25)]
        [TestCase(3, 0.25)]
        [TestCase(4, 0.25)]
        [TestCase(4, 0.01)]
        [TestCase(4, 0.3)]
        public void DepletingOneReactantStillIntegratesTheOtherOverTheWholeVolume(
            int solver, double step, double butaneRate = 8.0 / 7.0)
        {
            var fs = Flowsheet.Create()
                .WithCompounds("N-butane", "Isobutane", "N-pentane", "Isopentane")
                .WithPropertyPackage(PropertyPackages.Raoult);

            void AddIsomerization(string reactant, string product, double rate)
            {
                var stoichiometry = new Dictionary<string, double> { [reactant] = -1, [product] = 1 };
                var orders = new Dictionary<string, double> { [reactant] = 0, [product] = 0 };
                var reaction = fs.DefineKineticReaction(reactant, stoichiometry, orders, orders,
                    reactant, "Vapor", "Molar Concentration", "mol/m3", "mol/[m3.s]", rate, 0.0);
                fs.ReactionSet("DefaultSet").Add(reaction);
            }

            // At the default rate, butane runs out at 0.875 m3.
            // Pentane reacts independently at 0.1 mol/(m3 s) throughout the bed.
            AddIsomerization("N-butane", "Isobutane", butaneRate);
            AddIsomerization("N-pentane", "Isopentane", 0.1);
            var feed = fs.AddMaterialStream("Feed").At(450.0.Kelvin(), 100000.0.Pascal())
                .WithMolarFlow(4.0.MolPerSecond())
                .SetCompoundMolarFlow("N-butane", 1.0).SetCompoundMolarFlow("Isobutane", 1.0)
                .SetCompoundMolarFlow("N-pentane", 1.0).SetCompoundMolarFlow("Isopentane", 1.0);
            var product = fs.AddMaterialStream("Product");
            var pfr = fs.AddPFR("PFR").WithOperationMode(OperationMode.Isothermic).WithReactionSet("DefaultSet")
                .ConnectFeed(feed).ConnectProduct(product)
                .ConnectEnergyFeed(fs.AddEnergyStream("Duty"), 1).Object;
            pfr.Volume = 1.0;
            pfr.Length = 2.0;
            pfr.dV = step;
            pfr.InternalSolver = solver;
            pfr.UseUserDefinedPressureDrop = true;
            pfr.UserDefinedPressureDrop = 1000.0;
            fs.Solve();

            Assert.That(pfr.Profile.Count, Is.EqualTo(1 + (int)Math.Ceiling(1.0 / step)));
            Assert.That(pfr.Profile.Last().Item1, Is.EqualTo(pfr.Length).Within(1e-12));
            foreach (var point in pfr.Profile)
            {
                double volume = point.Item1 / pfr.Length * pfr.Volume;
                double Flow(string name) => point.Item4.Single(c => c.Compound == name).MolarFlow;
                Assert.That(Flow("N-pentane"), Is.EqualTo(1.0 - 0.1 * volume).Within(1e-8));
                Assert.That(Flow("N-butane"), Is.EqualTo(Math.Max(0.0, 1.0 - butaneRate * volume)).Within(1e-6));
                Assert.That(Flow("N-pentane") + Flow("Isopentane"), Is.EqualTo(2.0).Within(1e-10));
                Assert.That(Flow("N-butane") + Flow("Isobutane"), Is.EqualTo(2.0).Within(1e-10));
            }
            var outlet = (MaterialStream)fs.Inner.GetFlowsheetSimulationObject("Product");
            Assert.That(outlet.GetPressure(), Is.EqualTo(99000.0).Within(1e-6));
            Assert.That(outlet.Phases[0].Compounds["N-pentane"].MolarFlow, Is.EqualTo(0.9).Within(1e-8));
            Assert.That(outlet.Phases[0].Compounds["N-butane"].MolarFlow, Is.InRange(0.0, 1e-6));
        }
    }
}
