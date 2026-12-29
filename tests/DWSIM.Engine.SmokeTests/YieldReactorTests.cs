using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using DWSIM.Automation.DynamicRunner.Insight;
using DWSIM.Automation.FluentAPI;
using DWSIM.Automation.FluentAPI.Builders;
using DWSIM.Automation.FluentAPI.Diagnostics;
using DWSIM.Drawing.SkiaSharp.GraphicObjects.Charts;
using DWSIM.GlobalSettings;
using DWSIM.Interfaces.Enums;
using DWSIM.Interfaces.Enums.GraphicObjects;
using DWSIM.SharedClasses.SystemsOfUnits;
using DWSIM.Thermodynamics.Streams;
using DWSIM.UnitOperations.Reactors;
using NUnit.Framework;
using SkiaSharp;
using Basis = DWSIM.UnitOperations.Reactors.Reactor_Yield.YieldBasis;

namespace DWSIM.Engine.SmokeTests
{
    [TestFixture]
    public class YieldReactorTests
    {
        private const string A = "N-butane", B = "Isobutane", Carrier = "Nitrogen";

        [OneTimeSetUp]
        public void Setup()
        {
            Settings.AutomationMode = true;
            Settings.InspectorEnabled = false;
            Settings.CultureInfo = "en";
        }

        private static (Flowsheet fs, YieldReactorBuilder reactor, MaterialStream feed, MaterialStream product)
            Isomerization(double inert = 0.2, bool energy = true, string package = PropertyPackages.PengRobinson)
        {
            var fs = Flowsheet.Create().WithCompounds(A, B, Carrier).WithPropertyPackage(package);
            var feed = fs.AddMaterialStream("Feed").At(450.Kelvin(), 2.Bar()).WithMassFlow(1.KgPerSecond())
                .WithComposition(c => c.Mass(A, 1 - inert).Mass(Carrier, inert));
            var product = fs.AddMaterialStream("Product");
            var reactor = fs.AddRYield("RYield-1").WithMassYield(A, 0.25).WithMassYield(B, 0.75)
                .WithInert(Carrier).WithPressureDrop(0.1.Bar()).ConnectFeed(feed).ConnectProduct(product);
            if (energy) reactor.ConnectEnergyFeed(fs.AddEnergyStream("Duty"));
            return (fs, reactor, feed.Object, product.Object);
        }

        private static double Mass(MaterialStream stream, string name) =>
            stream.Phases[0].Compounds[name].MassFlow.GetValueOrDefault();

        [TestCase(1.0)]
        [TestCase(100.0)]
        [TestCase(0.01)]
        public void NonInertMassIsDistributedInProportionToYields(double scale)
        {
            var (fs, builder, feed, product) = Isomerization(energy: false);
            var reactor = builder.WithMassYield(A, 0.25 * scale).WithMassYield(B, 0.75 * scale).Object;
            fs.Solve();
            Assert.That(fs.Inner.Reactions, Is.Empty);
            Assert.That(Mass(feed, A), Is.EqualTo(0.8).Within(1e-10));
            Assert.That(Mass(feed, B), Is.Zero.Within(1e-10));
            Assert.That(Mass(product, Carrier), Is.EqualTo(0.2).Within(1e-10));
            Assert.That(Mass(product, A), Is.EqualTo(0.2).Within(1e-10));
            Assert.That(Mass(product, B), Is.EqualTo(0.6).Within(1e-10));
            Assert.That(reactor.NonInertFeedMassFlow, Is.EqualTo(0.8).Within(1e-10));
            Assert.That(builder.NormalizedMassYields[B], Is.EqualTo(0.75).Within(1e-12));
            Assert.That(builder.NormalizedMassYields.ContainsKey(Carrier), Is.False);
            Assert.That(builder.ProductMassFlows.Values.Sum(), Is.EqualTo(1).Within(1e-12));
            Assert.That(reactor.TotalMassYield, Is.EqualTo(scale).Within(1e-12));
            Assert.That(reactor.NormalizationFactor, Is.EqualTo(1 / scale).Within(1e-10));
            Assert.That(reactor.GetYield(B).Value, Is.EqualTo(0.75 * scale));
            Assert.That(reactor.ComponentConversions[A], Is.EqualTo(0.75).Within(1e-12));
            Assert.That(reactor.ComponentConversions[Carrier], Is.Zero);
            Assert.That(reactor.ElementBalanceAvailable, Is.True);
            Assert.That(reactor.ElementErrors.Keys, Is.EquivalentTo(new[] { "C", "H" }));
            Assert.That(reactor.ElementErrors.Values.All(x => Math.Abs(x) < 1e-12), Is.True);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MixedAndMolarYieldsConserveMassWhenTheMoleCountDoubles(bool mixed)
        {
            const string ethane = "Ethane", ethylene = "Ethylene", hydrogen = "Hydrogen";
            var fs = Flowsheet.Create().WithCompounds(ethane, ethylene, hydrogen).WithPropertyPackage(PropertyPackages.Raoult);
            var feed = fs.AddMaterialStream("Feed").At(600.Kelvin(), 1.Bar())
                .WithMolarFlow(1.MolPerSecond()).WithComposition(c => c.Mole(ethane, 1));
            var outlet = fs.AddMaterialStream("Product");
            double Mw(string name) => fs.Inner.SelectedCompounds[name].Molar_Weight;
            var reactor = fs.AddYieldReactor("Y").WithOutletTemperature(720.Kelvin())
                .WithMolarYield(hydrogen, 1 / Mw(ethane)).ConnectFeed(feed).ConnectProduct(outlet);
            if (mixed) reactor.WithMassYield(ethylene, Mw(ethylene) / Mw(ethane));
            else reactor.WithMolarYield(ethylene, 1 / Mw(ethane));
            fs.Solve();
            var product = outlet.Object;
            Assert.That(Mass(product, ethane), Is.Zero.Within(1e-12));
            Assert.That(product.GetMassFlow(), Is.EqualTo(feed.Object.GetMassFlow()).Within(1e-12));
            Assert.That(product.GetMolarFlow(), Is.EqualTo(2).Within(1e-4));
            Assert.That(product.Phases[0].Compounds[hydrogen].MoleFraction, Is.EqualTo(0.5).Within(1e-10));
            Assert.That(product.GetTemperature(), Is.EqualTo(720).Within(1e-6));
            Assert.That(reactor.HeatDutyKW, Is.GreaterThan(130));
            Assert.That(reactor.Object.ElementErrors.Values.All(x => Math.Abs(x) <= Reactor_Yield.ElementTolerance), Is.True);

            reactor.WithMassYield(ethylene, 1).WithMassYield(hydrogen, 0);
            fs.Solve();
            Assert.That(Mass(product, hydrogen), Is.Zero.Within(1e-12));
            Assert.That(reactor.Object.ElementErrors["H"], Is.LessThan(-0.2));
            Assert.That(reactor.Object.ElementErrors["C"], Is.Positive);
        }

        [TestCase(0.35)]
        [TestCase(0.000000001)]
        public void ChangesToTheFeedPreserveSelectivityEvenInALargeCarrierFlow(double reactiveFraction)
        {
            var (fs, builder, feed, product) = Isomerization();
            var reaction = fs.DefineConversionReaction("Complete conversion",
                new Dictionary<string, double> { [A] = -1, [B] = 1 }, A, "Vapor", "100");
            fs.ReactionSet("DefaultSet").Add(reaction);
            fs.Solve();
            Assert.That(Mass(product, A), Is.EqualTo(0.2).Within(1e-10));
            fs.MaterialStream("Feed").WithMassFlow(7.5.KgPerSecond())
                .WithComposition(c => c.Mass(A, reactiveFraction).Mass(Carrier, 1 - reactiveFraction));
            fs.Solve();
            Assert.That(builder.Object.NonInertFeedMassFlow / Mass(feed, A), Is.EqualTo(1).Within(1e-10));
            Assert.That(Mass(product, B) / Mass(feed, A), Is.EqualTo(0.75).Within(1e-10));
            Assert.That(Mass(product, Carrier), Is.EqualTo(7.5 * (1 - reactiveFraction)).Within(1e-10));
            Assert.That(product.GetMassFlow(), Is.EqualTo(7.5).Within(1e-10));
        }

        [TestCase(OperationMode.Isothermic)]
        [TestCase(OperationMode.Adiabatic)]
        [TestCase(OperationMode.OutletTemperature)]
        [TestCase(OperationMode.NonIsothermalNonAdiabatic)]
        public void HeatBalanceIncludesFormationAndThePressureDrop(OperationMode mode)
        {
            var (fs, builder, feed, product) = Isomerization();
            builder.WithOutletTemperature(475.Kelvin()).WithOperationMode(mode);
            var heat = fs.EnergyStream("Duty").WithEnergyFlow(25.Kilowatts());
            fs.Solve();
            Assert.That(product.GetPressure(), Is.EqualTo(190000).Within(1e-6));
            Assert.That(product.GetMassFlow(), Is.EqualTo(feed.GetMassFlow()).Within(1e-10));
            Assert.That(product.TotalEnergyFlow - feed.TotalEnergyFlow, Is.EqualTo(builder.HeatDutyKW).Within(0.001));
            Assert.That(heat.EnergyFlowKW, Is.EqualTo(builder.HeatDutyKW).Within(1e-9));
            Assert.That(builder.Object.DeltaT, Is.EqualTo(product.GetTemperature() - feed.GetTemperature()).Within(1e-4));
            switch (mode)
            {
                case OperationMode.Isothermic:
                    Assert.That(product.GetTemperature(), Is.EqualTo(450).Within(1e-6));
                    Assert.That(builder.HeatDutyKW, Is.Negative);
                    break;
                case OperationMode.Adiabatic:
                    Assert.That(builder.HeatDutyKW, Is.Zero);
                    Assert.That(product.GetTemperature(), Is.GreaterThan(450));
                    break;
                case OperationMode.OutletTemperature:
                    Assert.That(product.GetTemperature(), Is.EqualTo(475).Within(1e-6));
                    break;
                default:
                    Assert.That(builder.HeatDutyKW, Is.EqualTo(25));
                    Assert.That(product.GetTemperature(), Is.GreaterThan(450));
                    break;
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        [SetCulture("ru-RU")]
        public void MixedBasesRoundTripAndClonesAreIndependent(bool compressed)
        {
            var (fs, builder, _, _) = Isomerization();
            var reactor = builder.WithOutletTemperature(471.15.Kelvin()).Object;
            reactor.ChangeYieldBasis(B, Basis.Molar);
            fs.Solve();
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + (compressed ? ".dwxmz" : ".dwxml"));
            try
            {
                fs.Save(path, compressed);
                var restored = Flowsheet.Load(path);
                var copy = (Reactor_Yield)restored.Inner.GetFlowsheetSimulationObject("RYield-1");
                Assert.That(copy.GraphicObject.ObjectType, Is.EqualTo(ObjectType.RCT_Yield));
                Assert.That(copy.GraphicObject.InputConnectors.All(p => p.IsAttached), Is.True);
                Assert.That(copy.GraphicObject.OutputConnectors.Single().IsAttached, Is.True);
                Assert.That(copy.GetYield(A).Basis, Is.EqualTo(Basis.Mass));
                Assert.That(copy.GetYield(B).Basis, Is.EqualTo(Basis.Molar));
                Assert.That(copy.GetYield(B).Value, Is.EqualTo(reactor.GetYield(B).Value));
                Assert.That(copy.GetYield(Carrier).Basis, Is.EqualTo(Basis.Inert));
                Assert.That(copy.ReactorOperationMode, Is.EqualTo(OperationMode.OutletTemperature));
                Assert.That(copy.OutletTemperature, Is.EqualTo(471.15).Within(1e-8));
                Assert.That(copy.DeltaQ, Is.EqualTo(reactor.DeltaQ).Within(1e-8));
                Assert.That(copy.NormalizedMassYields[B], Is.EqualTo(0.75).Within(1e-12));
                Assert.That(copy.ProductMassFlows[B], Is.EqualTo(0.6).Within(1e-10));
                Assert.That(copy.ComponentConversions[A], Is.EqualTo(0.75).Within(1e-10));
                var clone = (Reactor_Yield)copy.CloneXML();
                clone.SetYield(A, 1);
                clone.ProductMassFlows.Clear();
                Assert.That(copy.GetYield(A).Value, Is.EqualTo(0.25));
                Assert.That(copy.ProductMassFlows, Has.Count.EqualTo(3));
                restored.Solve();
                var product = restored.MaterialStream("Product").Object;
                Assert.That(Mass(product, B), Is.EqualTo(0.6).Within(1e-10));
                copy.SetYield(A, 0);
                restored.Solve();
                Assert.That(Mass(product, A), Is.Zero.Within(1e-10));
                Assert.That(Mass(product, B), Is.EqualTo(0.8).Within(1e-10));
                copy.LoadData(reactor.SaveData());
                Assert.That(copy.GetYield(A).Value, Is.EqualTo(0.25));
                Assert.That(copy.ComponentConversions[A], Is.EqualTo(0.75).Within(1e-10));
            }
            finally { File.Delete(path); }
        }

        [TestCase(425)]
        [TestCase(550)]
        public void SpecifiedDutyReproducesBothCoolingAndHeatingTargets(double kelvin)
        {
            var (fs, builder, feed, product) = Isomerization();
            builder.WithOutletTemperature(kelvin.Kelvin());
            fs.Solve();
            var expected = builder.HeatDutyKW;
            Assert.That(Math.Sign(expected), Is.EqualTo(Math.Sign(kelvin - 450)));
            builder.WithOperationMode(OperationMode.NonIsothermalNonAdiabatic);
            builder.Object.OutletTemperature = 300;
            fs.EnergyStream("Duty").WithEnergyFlow(expected.Kilowatts());
            fs.Solve();
            Assert.That(product.GetTemperature(), Is.EqualTo(kelvin).Within(1e-3));
            Assert.That(product.TotalEnergyFlow - feed.TotalEnergyFlow, Is.EqualTo(expected).Within(1e-3));
        }

        [Test]
        public void PropertiesSupportEditingBeforeSolvingAndReportingInDisplayUnits()
        {
            var (fs, builder, _, _) = Isomerization();
            var reactor = builder.Object;
            var units = new SI { deltaP = "bar", temperature = "C", massflow = "kg/h", heatflow = "W" };
            fs.Inner.FlowsheetOptions.SelectedUnitSystem = units;
            const string basis = A + ": Yield Basis", value = A + ": Specified Yield", flow = A + ": Product Mass Flow";
            Assert.That(reactor.GetProperties(PropertyType.WR), Does.Contain(value).And.Contain(basis).And.Not.Contain(flow));
            Assert.That(reactor.GetProperties(PropertyType.WR), Does.Not.Contain(Carrier + ": Specified Yield"));
            Assert.That(reactor.GetChartModel("Product Mass Flows"), Is.Null);
            Assert.That(reactor.SetPropertyValue("Calculation Mode", "Define Outlet Temperature"), Is.True);
            Assert.That(reactor.ReactorOperationMode, Is.EqualTo(OperationMode.OutletTemperature));
            Assert.That(reactor.SetPropertyValue("Calculation Mode", "Outlet Temperature"), Is.True);
            Assert.That(reactor.SetPropertyValue("Outlet Temperature", 197, units), Is.True);
            Assert.That(reactor.SetPropertyValue("Pressure Drop", 0.15, units), Is.True);
            Assert.That(reactor.OutletTemperature, Is.EqualTo(470.15).Within(1e-10));
            Assert.That(reactor.DeltaP, Is.EqualTo(15000).Within(1e-8));
            Assert.That(reactor.SetPropertyValue(basis, "Molar"), Is.True);
            Assert.That(reactor.GetPropertyUnit(value), Is.EqualTo("kmol/kg"));
            Assert.That(reactor.GetPropertyValue(value), Is.EqualTo(0.25 / fs.Inner.SelectedCompounds[A].Molar_Weight).Within(1e-12));
            Assert.That(reactor.SetPropertyValue(basis, "Mass"), Is.True);
            Assert.That(reactor.GetPropertyValue(value), Is.EqualTo(0.25).Within(1e-12));
            Assert.That(reactor.GetPropertyUnit(value), Is.EqualTo("kg/kg"));
            Assert.That(reactor.SetPropertyValue(value, 0.75), Is.True);
            Assert.Throws<ArgumentException>(() => reactor.SetPropertyValue(basis, "Volume"));
            Assert.Throws<ArgumentException>(() => reactor.SetPropertyValue("Calculation Mode", "Heat Exchange"));
            Assert.That(reactor.ReactorOperationMode, Is.EqualTo(OperationMode.OutletTemperature));
            fs.Solve();
            Assert.That(reactor.GetProperties(PropertyType.RO), Does.Contain(flow));
            Assert.That(reactor.GetPropertyUnit(flow, units), Is.EqualTo("kg/h"));
            Assert.That(reactor.GetPropertyValue(flow, units), Is.EqualTo(1440).Within(1e-8));
            Assert.That(reactor.GetPropertyValue("Heat Duty", units), Is.EqualTo(1000 * builder.HeatDutyKW).Within(1e-7));
            Assert.That(reactor.GetPropertyValue(A + ": Normalized Mass Yield"), Is.EqualTo(0.5).Within(1e-12));
            Assert.That(reactor.GetPropertyValue(A + ": Conversion"), Is.EqualTo(50).Within(1e-10));
            Assert.That(reactor.SetPropertyValue(flow, 1000), Is.False);
            Assert.That(reactor.GetReport(units, CultureInfo.InvariantCulture, "G8"), Does.Contain("kg/h").And.Contain("1440").And.Contain(Carrier));
            Assert.That(reactor.GetStructuredReport().Any(r => r.Item2.Contains(A)), Is.True);
            Assert.That(UnitInsightStudy.Supports(reactor), Is.True);
            var insight = UnitInsightStudy.Explain(fs.Inner, reactor);
            Assert.That(insight.Warnings, Is.Empty);
            Assert.That(insight.Tables.Single().Rows, Has.Count.EqualTo(3));
        }

        [Test]
        public void ChartAndSpreadsheetUseTheSelectedMassFlowUnit()
        {
            var (fs, builder, _, _) = Isomerization();
            var reactor = builder.WithMassYield(A, 0.75).Object;
            var units = new SI { massflow = "kg/h" };
            fs.Inner.FlowsheetOptions.SelectedUnitSystem = units;
            Assert.That(reactor.GetYieldTable(units, CultureInfo.InvariantCulture), Is.Empty);
            fs.Solve();
            var table = reactor.GetYieldTable(units, CultureInfo.GetCultureInfo("ru-RU")).TrimEnd().Split('\n');
            Assert.That(table, Has.Length.EqualTo(4));
            Assert.That(table[0], Does.Contain("kg/h"));
            Assert.That(table.Single(row => row.StartsWith(A)).TrimEnd(), Is.EqualTo("N-butane\t0,75\tkg/kg\t0,5\t2880\t1440"));
            Assert.That(table.Single(row => row.StartsWith(Carrier)).TrimEnd(), Does.EndWith("\t\t720\t720"));
            Assert.That(reactor.GetChartModel("Unknown"), Is.Null);
            var chart = (OxyPlot.PlotModel)reactor.GetChartModel(reactor.GetChartModelNames().Single());
            ((OxyPlot.IPlotModel)chart).Update(true);
            var categories = chart.Axes.OfType<OxyPlot.Axes.CategoryAxis>().Single().Labels;
            Assert.That(chart.Axes.Single(axis => axis.Position == OxyPlot.Axes.AxisPosition.Bottom).Title, Does.Contain("kg/h"));
            var bars = chart.Series.OfType<OxyPlot.Series.BarSeries>().ToArray();
            Assert.That(bars[0].Items[categories.IndexOf(A)].Value, Is.EqualTo(2880).Within(1e-8));
            Assert.That(bars[1].Items[categories.IndexOf(A)].Value, Is.EqualTo(1440).Within(1e-8));
            Assert.That(bars[1].Items[categories.IndexOf(Carrier)].Value, Is.EqualTo(720).Within(1e-8));
            using var bitmap = new SKBitmap(450, 300);
            using var canvas = new SKCanvas(bitmap);
            var graphic = new OxyPlotGraphic(0, 0, 450, 300)
                { Flowsheet = fs.Inner, OwnerID = reactor.Name, ModelName = "Product Mass Flows" };
            graphic.Draw(canvas);
            Assert.That(graphic.ClipboardData, Does.Contain("kg/h").And.Contain("N-butane\t2880").And.Contain("N-butane\t1440"));
        }

        [Test]
        public void PaletteAndDiagnosticsRequireYieldsInsteadOfAReactionSet()
        {
            var fs = Flowsheet.Create().WithCompounds(A, B).WithPropertyPackage(PropertyPackages.Raoult);
            const string display = "Yield Reactor (RYield)";
            Assert.That(fs.Inner.GetAvailableFlowsheetObjectTypeNames(), Does.Contain(display));
            var reactor = (Reactor_Yield)fs.Inner.AddFlowsheetObject("RYield", "Y");
            Assert.That(reactor.GetDisplayName(), Is.EqualTo(display));
            Assert.That(reactor.GetIconBitmapBytes().Take(4), Is.EqualTo(new byte[] { 137, 80, 78, 71 }));
            reactor.GraphicObject.PositionConnectors();
            reactor.GraphicObject.PositionConnectors();
            Assert.That(reactor.GraphicObject.InputConnectors.Select(c => c.Type), Is.EqualTo(new[] { ConType.ConIn, ConType.ConEn }));
            Assert.That(reactor.GraphicObject.OutputConnectors.Single().Type, Is.EqualTo(ConType.ConOut));
            ObjectDegreesOfFreedom Analyze() => DegreesOfFreedomAnalysis.Analyze(fs.Inner, reactor);
            Assert.That(Analyze().Supported, Is.True);
            Assert.That(Analyze().Slots.Any(s => s.Property == "ReactionSetID"), Is.False);
            Assert.That(Analyze().Missing.Single().Property, Is.EqualTo("TotalMassYield"));
            Assert.That(FlowsheetDiagnostics.Check(fs.Inner).Any(f => f.Code == FlowsheetCodes.ReactorNoReactions), Is.False);
            reactor.SetYield(A, 1);
            Assert.That(Analyze().Remaining, Is.Zero);
            reactor.SetPropertyValue("Calculation Mode", "Specified Heat Duty");
            Assert.That(Analyze().Missing.Single().Property, Is.EqualTo("DeltaQ"));
            Assert.Throws<InvalidOperationException>(() => reactor.Calculate());
        }

        [Test]
        public void AnExplicitZeroIsAValidDutyAndDecalculationPreservesIt()
        {
            var (fs, builder, _, product) = Isomerization(energy: false);
            var heat = fs.AddEnergyStream("Duty");
            var reactor = builder.WithHeatDuty(heat).Object;
            heat.Object.EnergyFlow = null;
            Assert.That(DegreesOfFreedomAnalysis.Analyze(fs.Inner, reactor).Missing.Single().Property, Is.EqualTo("DeltaQ"));
            heat.WithEnergyFlow(0.Kilowatts());
            Assert.That(DegreesOfFreedomAnalysis.Analyze(fs.Inner, reactor).Remaining, Is.Zero);
            fs.Solve();
            Assert.That(reactor.DeltaQ, Is.Zero);
            Assert.That(product.GetTemperature(), Is.GreaterThan(450));
            reactor.DeCalculate();
            Assert.That(heat.Object.EnergyFlow, Is.Zero);
            Assert.That(reactor.ProductMassFlows, Is.Empty);
            Assert.That(reactor.NormalizedMassYields, Is.Empty);
            Assert.That(reactor.ComponentConversions, Is.Empty);
            Assert.That(reactor.DeltaQ, Is.Null);
            Assert.That(reactor.GetYield(B).Value, Is.EqualTo(0.75));
            builder.Isothermal();
            fs.Solve();
            Assert.That(heat.Object.EnergyFlow, Is.Negative);
            reactor.DeCalculate();
            Assert.That(heat.Object.EnergyFlow, Is.Null);
            Assert.That(product.TotalEnergyFlow, Is.Zero);
        }

        [Test]
        public void AllInertFeedNeedsNoDistribution()
        {
            var (fs, builder, feed, product) = Isomerization(1);
            var reactor = builder.WithMassYield(A, 0).WithMassYield(B, 0).Object;
            fs.Solve();
            Assert.That(reactor.IsFeedInert, Is.True);
            Assert.That(reactor.NonInertFeedMassFlow, Is.Zero);
            Assert.That(Mass(product, Carrier), Is.EqualTo(feed.GetMassFlow()).Within(1e-12));
            Assert.That(DegreesOfFreedomAnalysis.Analyze(fs.Inner, reactor).Remaining, Is.Zero);
        }

        [Test]
        public void AForcedVaporFeedCanGiveATwoPhaseProductAndSupplyASeparator()
        {
            const string light = "N-pentane", heavy = "N-heptane";
            var fs = Flowsheet.Create().WithCompounds(light, heavy).WithPropertyPackage(PropertyPackages.Raoult);
            var feed = fs.AddMaterialStream("Feed").At(380.Kelvin(), 1.Bar())
                .WithMassFlow(1.KgPerSecond()).WithComposition(x => x.Mass(light, 1));
            feed.Object.ForcePhase = ForcedPhase.Vapor;
            var product = fs.AddMaterialStream("Mixed");
            var reactor = fs.AddRYield("Y").WithMassYield(light, 0.5).WithMassYield(heavy, 0.5)
                .WithOutletTemperature(335.Kelvin()).ConnectFeed(feed).ConnectProduct(product)
                .ConnectEnergyFeed(fs.AddEnergyStream("Heat"));
            var gas = fs.AddMaterialStream("Vapor");
            var liquid = fs.AddMaterialStream("Liquid");
            fs.AddSeparator("Separator").ConnectFeed(product).ConnectProduct(gas).ConnectProduct(liquid, 1);
            fs.Solve();
            Assert.That(gas.Object.GetMassFlow(), Is.InRange(0.01, 0.99));
            Assert.That(liquid.Object.GetMassFlow(), Is.InRange(0.01, 0.99));
            foreach (var name in new[] { light, heavy })
                Assert.That(Mass(gas.Object, name) + Mass(liquid.Object, name), Is.EqualTo(0.5).Within(1e-6));
            Assert.That(product.Object.TotalEnergyFlow - feed.Object.TotalEnergyFlow, Is.EqualTo(reactor.HeatDutyKW).Within(1e-4));
            var vaporFraction = product.Object.Phases[2].Properties.massfraction;
            reactor.Object.Calculate();
            Assert.That(product.Object.Phases[2].Properties.massfraction, Is.EqualTo(vaporFraction).Within(1e-6));
            Assert.That(UnitInsightStudy.Explain(fs.Inner, reactor.Object).Warnings, Is.Not.Empty);
            reactor.WithOperationMode(OperationMode.NonIsothermalNonAdiabatic);
            fs.Solve();
            Assert.That(product.Object.GetTemperature(), Is.EqualTo(335).Within(1e-3));
            Assert.That(product.Object.Phases[2].Properties.massfraction, Is.EqualTo(vaporFraction).Within(1e-5));
        }

        [TestCase(PropertyPackages.Raoult)]
        [TestCase(PropertyPackages.NRTL)]
        public void AtLowPressureTheDutyUsesGasFormationDataOnThePackageReference(string package)
        {
            // Both pure compounds are vapor at 298.15 K and 1 kPa. This synthetic yield
            // deliberately violates the element balance to isolate the enthalpy reference.
            const string a = "Ethanol", b = "Water";
            var fs = Flowsheet.Create().WithCompounds(a, b).WithPropertyPackage(package);
            var feed = fs.AddMaterialStream("Feed").At(298.15.Kelvin(), 1000.Pascal())
                .WithMassFlow(0.1.KgPerSecond()).WithComposition(x => x.Mass(a, 1));
            var product = fs.AddMaterialStream("Product");
            var reactor = fs.AddRYield("Y").Isothermal().WithMassYield(b, 1).ConnectFeed(feed).ConnectProduct(product);
            fs.Solve();
            double Hf(string name) => fs.Inner.SelectedCompounds[name].IG_Enthalpy_of_Formation_25C;
            Assert.That(product.Object.Phases[2].Properties.massfraction, Is.EqualTo(1).Within(1e-6));
            Assert.That(reactor.HeatDutyKW, Is.EqualTo(0.1 * (Hf(b) - Hf(a))).Within(0.01));
        }

        [Test]
        public void MissingDataAndRenormalizationAreReportedWithoutChangingUserInputs()
        {
            var (fs, builder, _, _) = Isomerization();
            var messages = new List<string>();
            fs.Inner.SetMessageListener((text, _) => messages.Add(text));
            var cp = fs.Inner.SelectedCompounds[B];
            var original = (cp.OriginalDB, cp.IG_Enthalpy_of_Formation_25C, cp.Elements);
            try
            {
                cp.OriginalDB = "User";
                cp.IG_Enthalpy_of_Formation_25C = 0;
                cp.Elements = new System.Collections.SortedList();
                builder.WithMassYield(A, 1).WithMassYield(B, 3);
                fs.Solve();
                Assert.That(builder.Object.ElementBalanceAvailable, Is.False);
                Assert.That(builder.Object.ElementErrors, Is.Empty);
                Assert.That(builder.Object.GetYield(B).Value, Is.EqualTo(3));
                Assert.That(messages.Any(m => m.Contains(B) && m.Contains("element data")), Is.True);
                Assert.That(messages.Any(m => m.Contains(B) && m.Contains("enthalpy of formation")), Is.True);
                Assert.That(messages.Any(m => m.Contains("4 kg/kg") && m.Contains("conserve mass")), Is.True);
            }
            finally { (cp.OriginalDB, cp.IG_Enthalpy_of_Formation_25C, cp.Elements) = original; }
        }

        [Test]
        public void InvalidThermochemicalDataLeaveThePropertyPackageAndPreviousSolutionIntact()
        {
            var (fs, builder, feed, product) = Isomerization();
            fs.Solve();
            var reactor = builder.Object;
            var savedDuty = reactor.DeltaQ;
            var savedProduct = reactor.ProductMassFlows;
            var package = reactor.PropertyPackage;
            var previous = package.CurrentMaterialStream;
            var cp = feed.Phases[0].Compounds[B].ConstantProperties;
            var formation = cp.IG_Enthalpy_of_Formation_25C;
            try
            {
                cp.IG_Enthalpy_of_Formation_25C = double.NaN;
                reactor.SetYield(A, 0);
                Assert.Throws<ArgumentException>(() => reactor.Calculate());
                Assert.That(package.CurrentMaterialStream, Is.SameAs(previous));
                Assert.That(reactor.ProductMassFlows, Is.SameAs(savedProduct));
                Assert.That(Mass(product, B), Is.EqualTo(0.6).Within(1e-10));
                Assert.That(fs.EnergyStream("Duty").Object.EnergyFlow, Is.EqualTo(savedDuty));
            }
            finally { cp.IG_Enthalpy_of_Formation_25C = formation; }
            reactor.Calculate();
            Assert.That(Mass(product, B), Is.EqualTo(0.8).Within(1e-10));
        }

        [Test]
        public void InvalidSpecificationsCannotOverwriteAConvergedResult()
        {
            var (fs, builder, _, product) = Isomerization();
            var reactor = builder.Object;
            fs.Solve();
            var lastDuty = reactor.DeltaQ;
            var lastProduct = reactor.ProductMassFlows;
            var previous = reactor.PropertyPackage.CurrentMaterialStream;
            foreach (var value in new[] { -1, double.NaN, double.PositiveInfinity })
                Assert.Throws<ArgumentException>(() => reactor.SetYield(B, value));
            Assert.Throws<ArgumentException>(() => reactor.SetYield(B, 1, Basis.Inert));
            Assert.Throws<ArgumentException>(() => reactor.SetYield(B, 1, (Basis)99));
            reactor.Yields[B] = new Reactor_Yield.YieldSpecification(Basis.Molar, double.MaxValue);
            Assert.Throws<ArgumentException>(() => reactor.Calculate());
            reactor.SetYield(B, 0.75);
            reactor.SetYield("Removed compound", 0.2);
            Assert.Throws<ArgumentException>(() => reactor.Calculate());
            reactor.Yields.Remove("Removed compound");
            reactor.DeltaP = 2e5;
            Assert.Throws<ArgumentException>(() => reactor.Calculate());
            reactor.DeltaP = 0;
            builder.WithOutletTemperature(0.Kelvin());
            Assert.Throws<ArgumentException>(() => reactor.Calculate());
            builder.WithOperationMode(OperationMode.HeatExchange);
            Assert.Throws<ArgumentException>(() => reactor.Calculate());
            builder.Isothermal().WithMassYield(A, 0).WithMassYield(B, 0);
            Assert.Throws<ArgumentException>(() => reactor.Calculate());
            reactor.SetYield(B, double.Epsilon);
            Assert.Throws<ArgumentException>(() => reactor.Calculate());
            Assert.That(DegreesOfFreedomAnalysis.Analyze(fs.Inner, reactor).Missing.Single().Property, Is.EqualTo("TotalMassYield"));
            Assert.That(reactor.DeltaQ, Is.EqualTo(lastDuty));
            Assert.That(fs.EnergyStream("Duty").Object.EnergyFlow, Is.EqualTo(lastDuty));
            Assert.That(reactor.ProductMassFlows, Is.SameAs(lastProduct));
            Assert.That(Mass(product, B), Is.EqualTo(0.6).Within(1e-10));
            Assert.That(reactor.PropertyPackage.CurrentMaterialStream, Is.SameAs(previous));
        }
    }
}
