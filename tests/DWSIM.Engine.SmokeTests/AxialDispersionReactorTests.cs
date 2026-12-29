using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using DWSIM.Automation.DynamicRunner.Insight;
using DWSIM.Automation.FluentAPI;
using DWSIM.Automation.FluentAPI.Diagnostics;
using DWSIM.GlobalSettings;
using DWSIM.Interfaces.Enums;
using DWSIM.Interfaces.Enums.GraphicObjects;
using DWSIM.SharedClasses.SystemsOfUnits;
using DWSIM.Thermodynamics.Streams;
using DWSIM.UnitOperations.Reactors;
using NUnit.Framework;
using OxyPlot;
using OxyPlot.Series;

namespace DWSIM.Engine.SmokeTests
{
    [TestFixture]
    public class AxialDispersionReactorTests
    {
        private const string A = "N-butane", B = "Isobutane";
        private const double K = 0.1;

        [OneTimeSetUp]
        public void Setup()
        {
            Settings.AutomationMode = true;
            Settings.InspectorEnabled = false;
            Settings.CultureInfo = "en";
        }

        private static (Flowsheet fs, Reactor_ADR adr, MaterialStream feed, MaterialStream product) Isomerization(
            double pe = 10, int sections = 50, double k = K, double reverse = 0, bool connectDuty = true,
            string package = PropertyPackages.Raoult, double fraction = 1.0)
        {
            var fs = Flowsheet.Create().WithCompounds(A, B);
            if (fraction < 1) fs.WithCompound("Nitrogen");
            fs.WithPropertyPackage(package);
            var reaction = fs.DefineKineticReaction("Isomerization",
                new Dictionary<string, double> { [A] = -1, [B] = 1 },
                new Dictionary<string, double> { [A] = 1, [B] = 0 },
                new Dictionary<string, double> { [A] = 0, [B] = 1 },
                A, "Vapor", "Molar Concentration", "mol/m3", "mol/[m3.s]", k, 0, reverse);
            fs.ReactionSet("DefaultSet").Add(reaction);
            var feed = fs.AddMaterialStream("Feed").At(450.Kelvin(), 1.Bar())
                .WithMolarFlow(1.MolPerSecond()).WithComposition(c =>
                {
                    c.Mole(A, fraction);
                    if (fraction < 1) c.Mole("Nitrogen", 1 - fraction);
                });
            var product = fs.AddMaterialStream("Product");
            var adr = fs.AddAxialDispersionReactor("ADR-1").Isothermal().WithReactionSet("DefaultSet")
                .WithVolume(0.4.CubicMeters()).WithLength(2.0.Meters()).WithSections(sections)
                .WithPecletNumber(pe).ConnectFeed(feed).ConnectProduct(product);
            if (connectDuty) adr.ConnectEnergyFeed(fs.AddEnergyStream("Duty"));
            return (fs, adr.Object, feed.Object, product.Object);
        }

        // Solution of C''/Pe - C' - Da C = 0 with C(0) - C'(0)/Pe = 1, C'(1) = 0.
        // Use the negative root in rationalized form and only decaying exponentials.
        private static double Remaining(double x, double pe, double da)
        {
            var s = Math.Sqrt(1 + 4 * da / pe);
            var a = -2 * da / (1 + s);
            var b = pe * (1 + s) / 2;
            return (Math.Exp(a * x) - a / b * Math.Exp(a + b * (x - 1))) /
                (1 - a / pe - a / b * (1 - b / pe) * Math.Exp(a - b));
        }

        private static double Flow(MaterialStream stream, string name) =>
            stream.Phases[0].Compounds[name].MolarFlow.GetValueOrDefault();

        [TestCase(0.001)]
        [TestCase(0.5)]
        [TestCase(10)]
        [TestCase(500)]
        [TestCase(1e6)]
        public void FirstOrderProfileMatchesDanckwertsSolution(double pe)
        {
            var (fs, adr, feed, product) = Isomerization(pe);
            fs.Solve();
            var da = K * adr.Volume / feed.GetVolumetricFlow();
            Assert.That(adr.Profile, Has.Count.EqualTo(adr.NumberOfSections + 1));
            Assert.That(adr.CalculatedDispersionCoefficient, Is.EqualTo(4 / (adr.ResidenceTime * pe)).Within(1e-12));
            Assert.That(adr.ResidualNorm, Is.LessThanOrEqualTo(adr.Tolerance));
            for (var i = 0; i < adr.Profile.Count; ++i)
            {
                var (z, temperature, pressure, compounds) = adr.Profile[i];
                var x = (double)i / adr.NumberOfSections;
                Assert.That(z, Is.EqualTo(2 * x).Within(1e-12));
                Assert.That(temperature, Is.EqualTo(450).Within(1e-6));
                Assert.That(pressure, Is.EqualTo(1e5).Within(1e-6));
                Assert.That(compounds.Sum(c => c.MolarFlow), Is.EqualTo(1).Within(1e-10));
                Assert.That(compounds.Single(c => c.Compound == A).MolarFlow,
                    Is.EqualTo(Remaining(x, pe, da)).Within(5e-5), "at node " + i);
            }
            Assert.That(Flow(feed, A), Is.EqualTo(1).Within(1e-12));
            Assert.That(Flow(product, A), Is.EqualTo(Remaining(1, pe, da)).Within(5e-5));
            Assert.That(Flow(product, B), Is.EqualTo(adr.ComponentConversions[A]).Within(1e-10));
            Assert.That(adr.ReactionExtents.Single().Value, Is.EqualTo(Flow(product, B)).Within(1e-8));
            Assert.That(product.GetMassFlow(), Is.EqualTo(feed.GetMassFlow()).Within(1e-10));
        }

        [Test]
        public void ZeroDispersionGivesPlugFlowAndSmallPeGivesCompleteMixing()
        {
            var (fs, adr, feed, product) = Isomerization(pe: 1e-10, connectDuty: false);
            fs.Solve();
            var da = K * adr.Volume / feed.GetVolumetricFlow();
            Assert.That(Flow(product, A), Is.EqualTo(1 / (1 + da)).Within(1e-8));
            adr.DispersionMode = Reactor_ADR.DispersionSpecification.DispersionCoefficient;
            adr.AxialDispersionCoefficient = 0;
            adr.Calculate();
            Assert.That(product.TotalEnergyFlow - feed.TotalEnergyFlow, Is.EqualTo(adr.DeltaQ).Within(2e-5));
            Assert.That(Flow(product, A), Is.EqualTo(Math.Exp(-da)).Within(5e-5));
            Assert.That(adr.Profile.First().Item4.Single(c => c.Compound == A).MolarFlow, Is.EqualTo(1).Within(1e-10));
            Assert.That(((Reactor_ADR)adr.CloneXML()).CalculatedPecletNumber, Is.EqualTo(double.PositiveInfinity));
        }

        [Test]
        public void ReversibleReactionHasTheCorrectEquilibriumOffset()
        {
            var (fs, adr, _, product) = Isomerization(reverse: 0.2);
            fs.Solve();
            double remaining = Remaining(1, adr.PecletNumber, 0.3 * adr.ResidenceTime);
            Assert.That(Flow(product, B), Is.EqualTo((1 - remaining) / 3).Within(7e-5));
        }

        [Test]
        public void ScriptedKineticsReceiveTheLocalCompositionAndPropagateScriptErrors()
        {
            var (fs, adr, _, product) = Isomerization(sections: 20, k: 0);
            var script = new DWSIM.FlowsheetSolver.Script
            {
                ID = "local-rate",
                Title = "First order",
                ScriptText = "r = (T / 4500.0) * (R1 + Amounts['N-butane']) / 2.0"
            };
            fs.Inner.Scripts.Add(script.ID, script);
            var reaction = fs.Inner.Reactions.Values.Single();
            reaction.ReactionKinetics = ReactionKinetics.PythonScript;
            reaction.ScriptTitle = script.Title;
            fs.Solve();
            double previous = Flow(product, A);
            Assert.That(previous, Is.EqualTo(Remaining(1, adr.PecletNumber, K * adr.ResidenceTime)).Within(2e-4));
            script.ScriptText = "raise ValueError('bad rate')";
            Assert.Throws<InvalidOperationException>(() => adr.Calculate());
            Assert.That(Flow(product, A), Is.EqualTo(previous));
        }

        [Test]
        public void ATraceReactantBelowTheOverallToleranceStillReacts()
        {
            const double fraction = 1e-10;
            var (fs, adr, _, product) = Isomerization(fraction: fraction);
            fs.Solve();
            var expected = 1 - Remaining(1, adr.PecletNumber, K * adr.ResidenceTime);
            Assert.That(adr.ComponentConversions[A], Is.EqualTo(expected).Within(5e-5));
            Assert.That(Flow(product, B) / fraction, Is.EqualTo(expected).Within(5e-5));
            Assert.That(adr.ReactionExtents.Single().Value, Is.EqualTo(Flow(product, B)).Within(1e-18));
        }

        [Test]
        public void ConsecutiveReactionsConsumeAnIntermediateAbsentAtTheInlet()
        {
            const string a = "N-pentane", b = "Isopentane", c = "Neopentane";
            var fs = Flowsheet.Create().WithCompounds(a, b, c).WithPropertyPackage(PropertyPackages.Raoult);
            DWSIM.Interfaces.IReaction Step(string from, string to, double k, string expression = "") =>
                fs.DefineKineticReaction(from + " to " + to,
                    new Dictionary<string, double> { [from] = -1, [to] = 1 },
                    new Dictionary<string, double> { [from] = 1, [to] = 0 },
                    new Dictionary<string, double> { [from] = 0, [to] = 0 },
                    from, "Vapor", "Molar Concentration", "mol/m3", "mol/[m3.s]", k, 0, forwardExpression: expression);
            var first = Step(a, b, 0, "T / 4500");
            var second = Step(b, c, 2 * K);
            fs.ReactionSet("DefaultSet").Add(first).Add(second, rank: 1);
            var feed = fs.AddMaterialStream("Feed").At(450.Kelvin(), 1.Bar())
                .WithMolarFlow(1.MolPerSecond()).WithComposition(x => x.Mole(a, 1));
            var product = fs.AddMaterialStream("Product");
            var adr = fs.AddADR("ADR").Isothermal().WithVolume(0.4.CubicMeters()).WithSections(100)
                .WithPecletNumber(10).ConnectFeed(feed).ConnectProduct(product).Object;
            fs.Solve();

            // For A -> B -> C with k2 = 2 k1, A and (A - B) obey independent first-order balances.
            double da = K * adr.ResidenceTime;
            foreach (var (z, _, _, components) in adr.Profile)
            {
                double x = z / adr.Length;
                double fa = Remaining(x, adr.PecletNumber, da);
                double fb = fa - Remaining(x, adr.PecletNumber, 2 * da);
                double At(string name) => components.Single(p => p.Compound == name).MolarFlow;
                Assert.That(At(a), Is.EqualTo(fa).Within(3e-5));
                Assert.That(At(b), Is.EqualTo(fb).Within(3e-5));
                Assert.That(At(c), Is.EqualTo(1 - fa - fb).Within(3e-5));
            }
            Assert.That(adr.ReactionExtents[first.ID], Is.EqualTo(1 - Flow(product.Object, a)).Within(1e-8));
            Assert.That(adr.ReactionExtents[second.ID], Is.EqualTo(Flow(product.Object, c)).Within(1e-8));
            Assert.That(adr.Conversions.ContainsKey(second.ID), Is.False);
            Assert.That(adr.ComponentConversions.ContainsKey(b), Is.False);
        }

        [Test]
        public void SecondOrderReactionConvergesWithGridRefinementAndRecoversBothLimits()
        {
            const double k = 0.005;
            var (fs, adr, feed, product) = Isomerization(pe: 3, k: k);
            fs.Inner.Reactions.Values.Single().Components[A].DirectOrder = 2;
            double RemainingAt(int sections)
            {
                adr.NumberOfSections = sections;
                fs.Solve();
                return Flow(product, A);
            }
            double coarse = RemainingAt(10), medium = RemainingAt(20), fine = RemainingAt(40);
            Assert.That(Math.Abs((coarse - medium) / (medium - fine)), Is.InRange(3.7, 4.3));
            double da = k * adr.ResidenceTime * Flow(feed, A) / feed.GetVolumetricFlow();
            adr.PecletNumber = 1e-10;
            double mixed = RemainingAt(40);
            Assert.That(mixed, Is.EqualTo(2 / (1 + Math.Sqrt(1 + 4 * da))).Within(1e-8));
            adr.DispersionMode = Reactor_ADR.DispersionSpecification.DispersionCoefficient;
            adr.AxialDispersionCoefficient = 0;
            double plug = RemainingAt(80);
            Assert.That(plug, Is.EqualTo(1 / (1 + da)).Within(5e-5));
            Assert.That(fine, Is.InRange(plug, mixed));
        }

        [Test]
        public void GasExpansionChangesLocalConcentrationsAsMolesAreCreated()
        {
            const string a = "Ethane", b = "Ethylene", c = "Hydrogen";
            var fs = Flowsheet.Create().WithCompounds(a, b, c).WithPropertyPackage(PropertyPackages.Raoult);
            var reaction = fs.DefineKineticReaction("Dehydrogenation",
                new Dictionary<string, double> { [a] = -1, [b] = 1, [c] = 1 },
                new Dictionary<string, double> { [a] = 1, [b] = 0, [c] = 0 },
                new Dictionary<string, double> { [a] = 0, [b] = 0, [c] = 0 },
                a, "Vapor", "Molar Concentration", "mol/m3", "mol/[m3.s]", K, 0);
            fs.ReactionSet("DefaultSet").Add(reaction);
            var feed = fs.AddMaterialStream("Feed").At(600.Kelvin(), 1.Bar())
                .WithMolarFlow(1.MolPerSecond()).WithComposition(x => x.Mole(a, 1));
            var product = fs.AddMaterialStream("Product");
            var adr = fs.AddADR("ADR").Isothermal().WithVolume(0.5.CubicMeters()).WithLength(4.0.Meters())
                .WithAxialDispersionCoefficient(0.0.SquareMetersPerSecond()).WithSections(80)
                .ConnectFeed(feed).ConnectProduct(product).Object;
            fs.Solve();
            // In plug flow, Q/Q0 = 2 - y and dy/dx = -Da y/(2-y), for y = F_A/F_A0.
            var y = Flow(product.Object, a);
            Assert.That(y - 1 - 2 * Math.Log(y), Is.EqualTo(K * adr.ResidenceTime).Within(1e-4));
            Assert.That(Flow(product.Object, b), Is.EqualTo(1 - y).Within(1e-9));
            Assert.That(Flow(product.Object, c), Is.EqualTo(1 - y).Within(1e-9));
            Assert.That(product.Object.GetVolumetricFlow() / feed.Object.GetVolumetricFlow(), Is.EqualTo(2 - y).Within(1e-6));
            adr.AxialDispersionCoefficient = 0.25;
            fs.Solve();
            Assert.That(Flow(product.Object, a), Is.GreaterThan(y));
            Assert.That(adr.ReactionExtents.Single().Value, Is.EqualTo(Flow(product.Object, c)).Within(1e-8));

            // Independent shooting solution for the expanding, heated gas. With y = F_A/F_A0
            // and q = Q/Q0 = (2-y)(1+0.2x)/(1-0.2x), integrate y' = 3q(y-j), j' = -Da y/q
            // backwards by RK4 from y(1) = j(1), bisecting on y(1) to obtain j(0) = 1.
            // Doubling the reference grid from 800 to 1600 leaves all digits below unchanged.
            adr.DispersionMode = Reactor_ADR.DispersionSpecification.PecletNumber;
            adr.PecletNumber = 3;
            adr.ReactorOperationMode = OperationMode.OutletTemperature;
            adr.OutletTemperature = 720;
            adr.DeltaP = 20000;
            fs.Solve();
            double Ethane(int i) => adr.Profile[i].Item4.Single(p => p.Compound == a).MolarFlow;
            Assert.That(Ethane(0), Is.EqualTo(0.856643960947).Within(1e-5));
            Assert.That(Ethane(40), Is.EqualTo(0.661625037775).Within(1e-5));
            Assert.That(Ethane(80), Is.EqualTo(0.562970062060).Within(1e-5));
            Assert.That(product.Object.GetVolumetricFlow() / feed.Object.GetVolumetricFlow(),
                Is.EqualTo(1.5 * (2 - Ethane(80))).Within(1e-6));
        }

        [Test]
        public void LiquidPhaseRateUsesTheLiquidHoldupAndDisappearsInAVaporOnlyStream()
        {
            var (fs, adr, _, product) = Isomerization(sections: 20, package: PropertyPackages.PengRobinson);
            var reaction = fs.Inner.Reactions.Values.Single();
            reaction.ReactionPhase = ReactionPhase.Liquid;
            adr.Volume = 0.001;
            fs.Solve();
            Assert.That(Flow(product, B), Is.Zero.Within(1e-10));
            fs.MaterialStream("Feed").At(300.Kelvin(), 20.Bar());
            fs.Solve();
            Assert.That(Flow(product, B), Is.InRange(0.4, 0.7));
            Assert.That(adr.ReactionExtents.Single().Value, Is.EqualTo(Flow(product, B)).Within(1e-8));
            reaction.ReactionPhase = ReactionPhase.Mixture;
            var converted = Flow(product, B);
            adr.Calculate();
            Assert.That(Flow(product, B), Is.EqualTo(converted).Within(1e-8));
        }

        [TestCase(OperationMode.Isothermic)]
        [TestCase(OperationMode.Adiabatic)]
        [TestCase(OperationMode.OutletTemperature)]
        [TestCase(OperationMode.NonIsothermalNonAdiabatic)]
        [TestCase(OperationMode.HeatExchange)]
        public void EnergyModesCloseTheEnthalpyBalanceWithPressureDrop(OperationMode mode)
        {
            var (fs, adr, feed, product) = Isomerization(sections: 12, package: PropertyPackages.PengRobinson);
            adr.ReactorOperationMode = mode;
            adr.OutletTemperature = 475;
            adr.DeltaP = 5000;
            adr.CoolantInletTemperature = 400;
            adr.OverallHeatTransferCoefficient = 25;
            var duty = fs.EnergyStream("Duty").WithEnergyFlow(1.0.Kilowatts());
            fs.Solve();

            Assert.That(Flow(product, B), Is.GreaterThan(0.3));
            Assert.That(product.GetPressure(), Is.EqualTo(95000).Within(1e-6));
            Assert.That(adr.Profile.Last().Item2, Is.EqualTo(product.GetTemperature()).Within(1e-3));
            Assert.That(product.GetMassFlow(), Is.EqualTo(feed.GetMassFlow()).Within(1e-10));
            var energyChange = product.TotalEnergyFlow - feed.TotalEnergyFlow;
            Assert.That(energyChange, Is.EqualTo(adr.DeltaQ).Within(2e-5));
            Assert.That(duty.EnergyFlowKW, Is.EqualTo(adr.DeltaQ).Within(1e-9));
            switch (mode)
            {
                case OperationMode.Isothermic:
                    Assert.That(product.GetTemperature(), Is.EqualTo(450).Within(1e-6));
                    Assert.That(adr.DeltaQ, Is.Negative);
                    break;
                case OperationMode.Adiabatic:
                    Assert.That(adr.DeltaQ, Is.Zero);
                    Assert.That(product.GetTemperature(), Is.GreaterThan(450));
                    Assert.That(adr.Profile.First().Item2, Is.GreaterThan(450));
                    break;
                case OperationMode.OutletTemperature:
                    Assert.That(product.GetTemperature(), Is.EqualTo(475).Within(1e-6));
                    Assert.That(adr.Profile[6].Item2, Is.EqualTo(462.5).Within(1e-6));
                    break;
                case OperationMode.NonIsothermalNonAdiabatic:
                    Assert.That(adr.DeltaQ, Is.EqualTo(1).Within(1e-9));
                    break;
                case OperationMode.HeatExchange:
                    double meanT = adr.Profile.Zip(adr.Profile.Skip(1), (a, b) => 0.5 * (a.Item2 + b.Item2)).Average();
                    var area = Math.PI * adr.Diameter * adr.Length;
                    Assert.That(adr.CalculatedHeatExchangeArea, Is.EqualTo(area).Within(1e-10));
                    Assert.That(adr.DeltaQ, Is.EqualTo(0.025 * area * (400 - meanT)).Within(1e-6));
                    break;
            }
        }

        [Test]
        public void HomogeneousAndCatalyticRatesUsePhaseVolumeAndCatalystMassAndPreserveInerts()
        {
            const string inert = "Nitrogen";
            var fs = Flowsheet.Create().WithCompounds(A, B, inert).WithPropertyPackage(PropertyPackages.Raoult);
            var stoich = new Dictionary<string, double> { [A] = -2, [B] = 2 };
            var forward = new Dictionary<string, double> { [A] = 1, [B] = 0 };
            var reverse = new Dictionary<string, double> { [A] = 0, [B] = 0 };
            var homogeneous = fs.DefineKineticReaction("Homogeneous", stoich, forward, reverse, A, "Mixture",
                "Molar Concentration", "mol/L", "mol/[L.min.]", 6, 0);
            var catalytic = fs.DefineHetCatReaction("Catalytic", stoich, A, "Vapor",
                "Molar Concentration", "mol/m3", "mol/[kg.s]", "0.002*R1", "1");
            fs.ReactionSet("DefaultSet").Add(homogeneous).Add(catalytic);
            var feed = fs.AddMaterialStream("Feed").At(450.Kelvin(), 1.Bar())
                .WithMolarFlow(2.MolPerSecond()).WithComposition(c => c.Mole(A, 0.5).Mole(inert, 0.5));
            var product = fs.AddMaterialStream("Product");
            var builder = fs.AddADR("ADR").Isothermal().WithVolume(0.5.CubicMeters()).WithLength(4.0.Meters())
                .WithCatalystBed(0.5, 50).WithAxialDispersionCoefficient(0.1.SquareMetersPerSecond())
                .ConnectFeed(feed).ConnectProduct(product);
            var adr = builder.Object;
            fs.Solve();
            var time = 0.25 / feed.Object.GetVolumetricFlow();
            Assert.That(adr.ResidenceTime, Is.EqualTo(time).Within(1e-9));
            Assert.That(builder.ProfilePointCount, Is.EqualTo(51));
            Assert.That(builder.DispersionCoefficientM2PerSecond, Is.EqualTo(0.1));
            Assert.That(builder.InletPecletNumber, Is.EqualTo(16 / (time * 0.1)).Within(1e-9));
            Assert.That(Flow(product.Object, inert), Is.EqualTo(1).Within(1e-10));
            Assert.That(Flow(product.Object, A), Is.EqualTo(Remaining(1, adr.CalculatedPecletNumber, 0.3 * time)).Within(5e-5));
            Assert.That(adr.ReactionExtents["Catalytic"], Is.EqualTo(2 * adr.ReactionExtents["Homogeneous"]).Within(1e-9));
            Assert.That(2 * adr.ReactionExtents.Values.Sum(), Is.EqualTo(Flow(product.Object, B)).Within(1e-8));
            adr.CatalystLoading = 0;
            var loading = DegreesOfFreedomAnalysis.Analyze(fs.Inner, adr).Slots.Single(s => s.Property == "CatalystLoading");
            Assert.That(loading.Required, Is.True);
            Assert.That(loading.IsSet, Is.False);
            Assert.Throws<ArgumentException>(() => adr.Calculate());
        }

        [Test]
        public void ThermalSpecificationsDistinguishMissingHeatInputFromZeroAndManualFromAutomaticArea()
        {
            var (fs, adr, _, product) = Isomerization(sections: 12);
            SpecificationSlot Slot(string name) =>
                DegreesOfFreedomAnalysis.Analyze(fs.Inner, adr).Slots.Single(s => s.Property == name);
            adr.ReactorOperationMode = OperationMode.NonIsothermalNonAdiabatic;
            var stream = fs.EnergyStream("Duty").Object;
            stream.EnergyFlow = null;
            Assert.That(Slot("DeltaQ").IsSet, Is.False);
            stream.EnergyFlow = 0;
            Assert.That(Slot("DeltaQ").IsSet, Is.True);
            fs.Solve();
            Assert.That(adr.DeltaQ, Is.Zero.Within(1e-10));
            Assert.That(product.GetTemperature(), Is.GreaterThan(450));
            adr.DeCalculate();
            Assert.That(stream.EnergyFlow, Is.Zero);

            adr.ReactorOperationMode = OperationMode.HeatExchange;
            adr.CoolantInletTemperature = 400;
            adr.OverallHeatTransferCoefficient = 25;
            Assert.That(DegreesOfFreedomAnalysis.Analyze(fs.Inner, adr).Slots.Any(s => s.Property == "HeatExchangeArea"), Is.False);
            adr.SetPropertyValue("Heat Transfer Area", 0.0);
            Assert.That(Slot("HeatExchangeArea").IsSet, Is.False);
            adr.SetPropertyValue("Heat Transfer Area", 2.0);
            Assert.That(Slot("HeatExchangeArea").IsSet, Is.True);
            fs.Solve();
            Assert.That(adr.GetPropertyValue("Calculated Heat Transfer Area"), Is.EqualTo(2.0));
            Assert.That(stream.EnergyFlow, Is.Negative);
            adr.DeCalculate();
            Assert.That(stream.EnergyFlow, Is.Null);
        }

        [Test]
        [SetCulture("ru-RU")]
        public void SavedFlowsheetRestoresTheReactorPortsAndProfileAndCanBeSolvedAgain()
        {
            var (fs, adr, _, product) = Isomerization(sections: 18);
            adr.DispersionMode = Reactor_ADR.DispersionSpecification.DispersionCoefficient;
            adr.AxialDispersionCoefficient = 0.075;
            adr.CatalystVoidFraction = 0.75;
            fs.Solve();
            var expected = Flow(product, A);
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".dwxml");
            try
            {
                fs.Save(path, compressed: false);
                var loaded = Flowsheet.Load(path);
                var copy = (Reactor_ADR)loaded.Inner.GetFlowsheetSimulationObject("ADR-1");
                Assert.That(copy.GraphicObject.ObjectType, Is.EqualTo(ObjectType.RCT_ADR));
                Assert.That(copy.GraphicObject.InputConnectors, Has.Count.EqualTo(2));
                Assert.That(copy.GraphicObject.InputConnectors.All(c => c.IsAttached), Is.True);
                Assert.That(copy.GraphicObject.OutputConnectors.Single().IsAttached, Is.True);
                Assert.That(copy.DispersionMode, Is.EqualTo(adr.DispersionMode));
                Assert.That(copy.AxialDispersionCoefficient, Is.EqualTo(0.075));
                Assert.That(copy.CatalystVoidFraction, Is.EqualTo(0.75));
                Assert.That(copy.NumberOfSections, Is.EqualTo(18));
                Assert.That(copy.Profile, Has.Count.EqualTo(19));
                Assert.That(copy.Profile[0].Item4.Single(c => c.Compound == A).MolarConcentration,
                    Is.EqualTo(adr.Profile[0].Item4.Single(c => c.Compound == A).MolarConcentration).Within(1e-10));
                Assert.That(copy.Profile.Last().Item4.Single(c => c.Compound == A).MolarFlow, Is.EqualTo(expected).Within(1e-10));
                Assert.That(copy.ReactionExtents.Single().Value, Is.EqualTo(adr.ReactionExtents.Single().Value).Within(1e-10));
                Assert.That(copy.ComponentConversions[A], Is.EqualTo(adr.ComponentConversions[A]).Within(1e-10));
                var clone = (Reactor_ADR)copy.CloneXML();
                clone.Profile.Clear();
                Assert.That(copy.Profile, Has.Count.EqualTo(19));
                loaded.Solve();
                var restoredProduct = (MaterialStream)loaded.Inner.GetFlowsheetSimulationObject("Product");
                Assert.That(Flow(restoredProduct, A), Is.EqualTo(expected).Within(1e-8));
                copy.AxialDispersionCoefficient = 0;
                loaded.Solve();
                Assert.That(Flow(restoredProduct, A), Is.LessThan(expected));
            }
            finally
            {
                File.Delete(path);
            }
        }

        [Test]
        public void NamedPropertiesChartsAndReportsUseTheRequestedUnits()
        {
            var (fs, adr, _, product) = Isomerization();
            var units = new SI { diffusivity = "cm2/s", distance = "cm", temperature = "C", molarflow = "kmol/h" };
            fs.Inner.FlowsheetOptions.SelectedUnitSystem = units;
            Assert.That(adr.SetPropertyValue("Dispersion Specification", "DispersionCoefficient"), Is.True);
            Assert.That(adr.SetPropertyValue("Axial Dispersion Coefficient", 250, units), Is.True);
            Assert.That(adr.AxialDispersionCoefficient, Is.EqualTo(0.025).Within(1e-12));
            Assert.That(adr.SetPropertyValue("Reactor Length", 300, units), Is.True);
            Assert.That(adr.Length, Is.EqualTo(3).Within(1e-12));
            Assert.That(adr.SetPropertyValue("Axial Sections", 12), Is.True);
            Assert.Throws<ArgumentException>(() => adr.SetPropertyValue("Axial Sections", 12.5));
            Assert.Throws<ArgumentException>(() => adr.SetPropertyValue("Axial Sections", 1));
            Assert.Throws<ArgumentException>(() => adr.SetPropertyValue("Axial Sections", 10001));
            Assert.That(adr.SetPropertyValue("Calculation Mode", "Isothermal"), Is.True);
            fs.Solve();
            Assert.That(adr.GetPropertyUnit("Calculated Axial Dispersion Coefficient", units), Is.EqualTo("cm2/s"));
            Assert.That(adr.GetPropertyValue("Calculated Axial Dispersion Coefficient", units), Is.EqualTo(250).Within(1e-9));
            Assert.That(adr.GetProperties(PropertyType.RO), Does.Contain("Isomerization: Reaction Extent"));
            Assert.That(adr.GetPropertyValue("Isomerization: Reaction Extent", units), Is.EqualTo(3.6 * Flow(product, B)).Within(1e-8));
            Assert.That(adr.GetPropertyValue(A + ": Conversion"), Is.EqualTo(100 * Flow(product, B)).Within(1e-8));
            Assert.That(adr.GetChartModelNames(), Has.Count.EqualTo(4));
            foreach (var name in adr.GetChartModelNames())
            {
                var model = (PlotModel)adr.GetChartModel(name);
                var line = (LineSeries)model.Series.First();
                Assert.That(line.Points, Has.Count.EqualTo(13));
                Assert.That(line.Points.Last().X, Is.EqualTo(300).Within(1e-9));
                if (name == "Temperature Profile") Assert.That(line.Points.Last().Y, Is.EqualTo(176.85).Within(1e-6));
            }
            Assert.That(adr.GetReport(units, CultureInfo.InvariantCulture, "G6"), Does.Contain("cm2/s").And.Contain("Isomerization"));
            Assert.That(adr.GetStructuredReport().Any(row => row.Item2.Contains(A)), Is.True);
            var table = adr.GetProfileTable(units, CultureInfo.GetCultureInfo("ru-RU")).TrimEnd().Split('\n');
            Assert.That(table, Has.Length.EqualTo(14));
            Assert.That(table.All(row => row.Split('\t').Length == 7), Is.True);
            Assert.That(table[0], Does.Contain(A).And.Contain(B));
            Assert.That(table.Last(), Does.StartWith("300\t176,85\t"));
            Assert.That(UnitInsightStudy.Supports(adr), Is.True);
            var insight = UnitInsightStudy.Explain(fs.Inner, adr);
            Assert.That(insight.Warnings, Is.Empty);
            Assert.That(insight.Tables.Single().Rows, Has.Count.EqualTo(2));
            var series = insight.Charts.Single().Series.Single(s => s.Title == A);
            Assert.That(series.X.Last(), Is.EqualTo(300).Within(1e-9));
            Assert.That(series.Y.First(), Is.LessThan(3.6));
            Assert.That(series.Y.Last(), Is.EqualTo(3.6 * Flow(product, A)).Within(1e-9));
        }

        [Test]
        public void ObjectCatalogAndDiagnosticsRecognizeBothDispersionSpecifications()
        {
            var fs = Flowsheet.Create().WithCompounds(A, B).WithPropertyPackage(PropertyPackages.Raoult);
            const string type = "Axial Dispersion Reactor";
            Assert.That(fs.Inner.GetAvailableFlowsheetObjectTypeNames(), Does.Contain(type));
            var adr = (Reactor_ADR)fs.Inner.AddFlowsheetObject(type, "ADR");
            Assert.That(adr.GetDisplayName(), Is.EqualTo(type));
            Assert.That(adr.GetIconBitmapBytes().Take(4), Is.EqualTo(new byte[] { 137, 80, 78, 71 }));
            adr.GraphicObject.PositionConnectors();
            adr.GraphicObject.PositionConnectors();
            Assert.That(adr.GraphicObject.InputConnectors.Select(c => c.Type), Is.EqualTo(new[] { ConType.ConIn, ConType.ConEn }));
            Assert.That(adr.GraphicObject.OutputConnectors.Single().Type, Is.EqualTo(ConType.ConOut));
            var dof = DegreesOfFreedomAnalysis.Analyze(fs.Inner, adr);
            Assert.That(dof.Supported, Is.True);
            Assert.That(dof.Slots.Single(s => s.Property == "ReactionSetID").IsSet, Is.False);
            Assert.That(dof.Slots.Single(s => s.Property == "PecletNumber").IsSet, Is.True);
            Assert.That(FlowsheetDiagnostics.Check(fs.Inner).Any(f => f.Code == FlowsheetCodes.ReactorNoReactions), Is.True);
            adr.DispersionMode = Reactor_ADR.DispersionSpecification.DispersionCoefficient;
            adr.AxialDispersionCoefficient = -1;
            dof = DegreesOfFreedomAnalysis.Analyze(fs.Inner, adr);
            Assert.That(dof.Slots.Single(s => s.Property == "AxialDispersionCoefficient").IsSet, Is.False);
        }

        [Test]
        public void InvalidInputsAndUnconvergedIterationsNeverPublishAPartialOutlet()
        {
            var (fs, adr, _, product) = Isomerization(connectDuty: false, sections: 12);
            fs.Solve();
            var previous = Flow(product, A);
            var profile = adr.Profile;
            void Reject(Action change, Action restore)
            {
                change();
                Assert.Throws<ArgumentException>(() => adr.Calculate());
                restore();
            }
            Reject(() => adr.Length = 0, () => adr.Length = 2);
            Reject(() => adr.Volume = double.NaN, () => adr.Volume = 0.4);
            Reject(() => adr.CatalystVoidFraction = 1.1, () => adr.CatalystVoidFraction = 1);
            Reject(() => adr.DeltaP = 1e5, () => adr.DeltaP = 0);
            Reject(() => adr.NumberOfSections = 1, () => adr.NumberOfSections = 12);
            Reject(() => adr.Tolerance = 0, () => adr.Tolerance = 1e-8);
            Reject(() => adr.PecletNumber = double.PositiveInfinity, () => adr.PecletNumber = 10);
            Reject(() => adr.PecletNumber = 0, () => adr.PecletNumber = 10);
            Reject(() => adr.ReactorOperationMode = OperationMode.NonIsothermalNonAdiabatic,
                () => adr.ReactorOperationMode = OperationMode.Isothermic);
            var entry = fs.Inner.ReactionSets["DefaultSet"].Reactions.Values.Single();
            Reject(() => entry.IsActive = false, () => entry.IsActive = true);
            adr.DispersionMode = Reactor_ADR.DispersionSpecification.DispersionCoefficient;
            Reject(() => adr.AxialDispersionCoefficient = -1, () => adr.AxialDispersionCoefficient = 0.1);
            fs.Inner.Reactions.Values.Single().Components[A].DirectOrder = 2;
            adr.MaximumIterations = 1;
            Assert.Throws<InvalidOperationException>(() => adr.Calculate());
            Assert.That(Flow(product, A), Is.EqualTo(previous));
            Assert.That(adr.Profile, Is.SameAs(profile));
            adr.DeCalculate();
            Assert.That(product.TotalEnergyFlow, Is.Zero);
            Assert.That(adr.Profile, Is.Empty);
            Assert.That(adr.ReactionExtents, Is.Empty);
            Assert.That(adr.ComponentConversions, Is.Empty);
            Assert.That(adr.DeltaQ, Is.Null);
        }
    }
}
