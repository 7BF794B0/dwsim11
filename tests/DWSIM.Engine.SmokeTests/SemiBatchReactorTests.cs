using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using DWSIM.Automation.DynamicRunner.Insight;
using DWSIM.Automation.FluentAPI;
using DWSIM.Automation.FluentAPI.Builders;
using DWSIM.Automation.FluentAPI.Diagnostics;
using DWSIM.GlobalSettings;
using DWSIM.Interfaces.Enums;
using DWSIM.Interfaces.Enums.GraphicObjects;
using DWSIM.Reports;
using DWSIM.Reports.Sections;
using DWSIM.SharedClasses.SystemsOfUnits;
using DWSIM.Thermodynamics.Streams;
using DWSIM.UnitOperations.Reactors;
using NUnit.Framework;
using OxyPlot;
using OxyPlot.Series;
using Pattern = DWSIM.UnitOperations.Reactors.Reactor_SemiBatch.FeedPattern;

namespace DWSIM.Engine.SmokeTests
{
    [TestFixture]
    public class SemiBatchReactorTests
    {
        private const string A = "N-butane", B = "Isobutane", Inert = "Nitrogen";
        private const double K = 0.1;

        [OneTimeSetUp]
        public void Setup()
        {
            Settings.AutomationMode = true;
            Settings.InspectorEnabled = false;
            Settings.CultureInfo = "en";
        }

        private static (Flowsheet fs, SemiBatchReactorBuilder batch, MaterialStream charge, MaterialStream feed, MaterialStream product)
            Isomerization(bool metered = true, string package = PropertyPackages.Raoult,
                          double chargeFraction = 1, double feedFraction = 1, double rate = K)
        {
            var fs = Flowsheet.Create().WithCompounds(A, B, Inert).WithPropertyPackage(package);
            var reaction = fs.DefineKineticReaction("Isomerization",
                new Dictionary<string, double> { [A] = -1, [B] = 1 },
                new Dictionary<string, double> { [A] = 1, [B] = 0 },
                new Dictionary<string, double> { [A] = 0, [B] = 1 },
                A, "Vapor", "Molar Concentration", "mol/m3", "mol/[m3.s]", rate, 0);
            var set = fs.ReactionSet("DefaultSet").Add(reaction);
            MaterialStreamBuilder Inlet(string tag, double flow, double fraction) =>
                fs.AddMaterialStream(tag).At(450.Kelvin(), 1.Bar()).WithMolarFlow(flow.MolPerSecond())
                    .WithComposition(c => c.Mole(A, fraction).Mole(Inert, 1 - fraction));
            var charge = Inlet("Charge", 1, chargeFraction);
            var feed = metered ? Inlet("Feed", 0.5, feedFraction) : null;
            var product = fs.AddMaterialStream("Product");
            var batch = fs.AddSemiBatchReactor("SB-1").WithReactionSet(set).Isothermal()
                .WithBatchDuration(10.Seconds()).WithTurnaroundTime(2.Seconds())
                .WithFeedWindow(2.25.Seconds(), 4.5.Seconds()).WithProfileIntervals(20)
                .ConnectCharge(charge).ConnectProduct(product);
            if (feed != null) batch.ConnectMeteredFeed(feed);
            return (fs, batch, charge.Object, feed?.Object, product.Object);
        }

        private static double Flow(MaterialStream stream, string name) =>
            stream.Phases[0].Compounds[name].MolarFlow.GetValueOrDefault();

        [TestCase(Pattern.Constant, 1, 0)]
        [TestCase(Pattern.LinearIncrease, 0, 2)]
        [TestCase(Pattern.LinearDecrease, 2, -2)]
        public void DelayedAdditionAndHoldMatchTheExactFirstOrderSolution(Pattern pattern, double intercept, double slope)
        {
            var (fs, batch, charge, feed, product) = Isomerization(chargeFraction: 0.6);
            var duty = fs.AddEnergyStream("Duty");
            batch.WithFeedWindow(2.25.Seconds(), 4.5.Seconds(), pattern).ConnectEnergyFeed(duty);
            fs.Solve();
            var reactor = batch.Object;
            Assert.That(batch.Profile, Has.Count.EqualTo(23));
            Assert.That(batch.Profile.Select(p => p.Time), Does.Contain(2.25).And.Contain(6.75));
            Assert.That(reactor.CycleTime, Is.EqualTo(12));
            Assert.That(reactor.MeteredAmounts[A], Is.EqualTo(6).Within(1e-10));
            Assert.That(reactor.PeakFeedRate, Is.EqualTo(reactor.MeanFeedRate * (slope == 0 ? 1 : 2)).Within(1e-12));
            var rateChart = (PlotModel)reactor.GetChartModel("Dosing Rate");
            var curve = rateChart.Series.Cast<LineSeries>().Single().Points;
            var units = fs.Inner.FlowsheetOptions.SelectedUnitSystem;
            var integrated = curve.Zip(curve.Skip(1), (p, q) =>
                Converter.ConvertToSI(units.massflow, 0.5 * (p.Y + q.Y)) * Converter.ConvertToSI(units.time, q.X - p.X)).Sum();
            Assert.That(integrated, Is.EqualTo(reactor.FeedMass).Within(1e-10));
            foreach (var point in batch.Profile)
            {
                // Analytical convolution of the dosing rate (a + b t) with exp(-kt).
                var t = point.Time;
                var u = Math.Min(4.5, Math.Max(0, t - 2.25));
                var i0 = (1 - Math.Exp(-K * u)) / K;
                var i1 = (u - i0) / K;
                var remaining = 7.2 * Math.Exp(-K * t) + 6 / 4.5 * (intercept * i0 + slope * i1 / 4.5)
                    * Math.Exp(-K * Math.Max(0, t - 6.75));
                var added = 6 * (intercept * u / 4.5 + 0.5 * slope * Math.Pow(u / 4.5, 2));
                var rate = t < 2.25 || t > 6.75 ? 0 : reactor.MeanFeedRate * (intercept + slope * u / 4.5);
                Assert.That(point.DosingRate, Is.EqualTo(rate).Within(1e-12));
                Assert.That(point.Amounts[A], Is.EqualTo(remaining).Within(1e-7), $"t = {t}");
                Assert.That(point.Amounts[B], Is.EqualTo(7.2 + added - remaining).Within(1e-7));
                Assert.That(point.Amounts[Inert], Is.EqualTo(4.8).Within(1e-12));
                Assert.That(point.Mass, Is.EqualTo(12 * charge.GetMassFlow() + point.AddedMass).Within(1e-10));
                Assert.That(point.AddedMass, Is.EqualTo(2 * added * feed.GetMassFlow()).Within(1e-10));
                Assert.That(point.Volume / reactor.InitialVolume, Is.EqualTo(1 + added / 12).Within(1e-6));
            }
            Assert.That(batch.ReactionExtents.Single().Value, Is.EqualTo(Flow(product, B) * 12).Within(1e-9));
            Assert.That(reactor.ComponentConversions[A], Is.EqualTo(1 - Flow(product, A) / 1.1).Within(1e-10));
            Assert.That(reactor.Conversions.Single().Value, Is.EqualTo(reactor.ComponentConversions[A]).Within(1e-10));
            Assert.That(product.GetMassFlow(), Is.EqualTo(charge.GetMassFlow() + feed.GetMassFlow()).Within(1e-10));
            Assert.That(batch.HeatDutyKW, Is.EqualTo(product.TotalEnergyFlow - charge.TotalEnergyFlow - feed.TotalEnergyFlow).Within(1e-6));
            Assert.That(reactor.GetEnergyBalanceResidual(), Is.Zero.Within(1e-6));
            Assert.That(duty.EnergyFlowKW, Is.EqualTo(reactor.BatchHeat / 12).Within(1e-10));
            Assert.That(Flow(charge, A), Is.EqualTo(0.6).Within(1e-12));
            Assert.That(Flow(feed, A), Is.EqualTo(0.5).Within(1e-12));
        }

        [Test]
        public void DisconnectedMeteringLineGivesClosedBatch()
        {
            var (fs, batch, charge, _, product) = Isomerization(metered: false);
            batch.Object.FeedDuration = 0;
            fs.Solve();
            Assert.That(batch.Profile, Has.Count.EqualTo(21));
            Assert.That(batch.Profile.All(p => p.AddedMass == 0), Is.True);
            Assert.That(batch.Profile.All(p => p.DosingRate == 0), Is.True);
            Assert.That(product.GetMassFlow(), Is.EqualTo(charge.GetMassFlow()).Within(1e-10));
            Assert.That(Flow(product, A), Is.EqualTo(Math.Exp(-1)).Within(1e-8));
            Assert.That(batch.Object.FeedMass, Is.Zero);
            Assert.That(batch.Object.FinalMass, Is.EqualTo(batch.Object.InitialMass).Within(1e-10));
        }

        [Test]
        public void ShortPulseBetweenReportingTimesDeliversTheFullDose()
        {
            var (fs, batch, _, _, product) = Isomerization(chargeFraction: 0);
            batch.WithProfileIntervals(2).WithFeedWindow(3.2.Seconds(), 0.0001.Seconds());
            fs.Solve();
            Assert.That(batch.Profile, Has.Count.EqualTo(5));
            Assert.That(batch.Profile[1].Amounts[A], Is.Zero);
            Assert.That(batch.Profile[2].Amounts[A] + batch.Profile[2].Amounts[B], Is.EqualTo(6).Within(1e-12));
            Assert.That(Flow(product, A), Is.EqualTo(0.5 * Math.Exp(-K * (10 - 3.20005))).Within(1e-7));
        }

        [TestCase(OperationMode.Isothermic)]
        [TestCase(OperationMode.Adiabatic)]
        [TestCase(OperationMode.NonIsothermalNonAdiabatic)]
        [TestCase(OperationMode.OutletTemperature)]
        [TestCase(OperationMode.HeatExchange)]
        public void EnergyModesCloseTheBalanceIncludingTheColdDoseAndTurnaround(OperationMode mode)
        {
            var (fs, batch, charge, feed, product) = Isomerization(package: PropertyPackages.PengRobinson);
            fs.MaterialStream("Feed").At(380.Kelvin(), 0.9.Bar());
            var duty = fs.AddEnergyStream("Duty").WithEnergyFlow(1.0.Kilowatts());
            batch.WithPressureDrop(0.1.Bar()).WithOperationMode(mode);
            if (mode == OperationMode.NonIsothermalNonAdiabatic) batch.WithHeatDuty(duty);
            else batch.ConnectEnergyFeed(duty);
            if (mode == OperationMode.HeatExchange) batch.WithJacket(375.Kelvin(), 2, 20);
            if (mode == OperationMode.OutletTemperature) batch.WithOutletTemperature(500.Kelvin());
            fs.Solve();
            var reactor = batch.Object;
            var expected = product.TotalEnergyFlow - charge.TotalEnergyFlow - feed.TotalEnergyFlow;
            Assert.That(reactor.DeltaQ, Is.EqualTo(expected).Within(2e-5));
            Assert.That(duty.EnergyFlowKW, Is.EqualTo(expected).Within(2e-5));
            Assert.That(reactor.BatchHeat, Is.EqualTo(12 * expected).Within(3e-4));
            Assert.That(product.GetPressure(), Is.EqualTo(80000).Within(1e-6));
            Assert.That(batch.Profile.All(p => Math.Abs(p.Pressure - 80000) < 1e-6), Is.True);
            Assert.That(batch.Profile.Last().Temperature, Is.EqualTo(product.GetTemperature()).Within(1e-5));
            Assert.That(reactor.PeakTemperature, Is.GreaterThanOrEqualTo(batch.Profile.Max(p => p.Temperature)));
            Assert.That(reactor.PeakVolume, Is.GreaterThanOrEqualTo(batch.Profile.Max(p => p.Volume)));
            Assert.That(reactor.FinalVolume, Is.EqualTo(12 * product.GetVolumetricFlow()).Within(1e-8));
            switch (mode)
            {
                case OperationMode.Isothermic:
                    Assert.That(product.GetTemperature(), Is.EqualTo(450).Within(1e-6));
                    break;
                case OperationMode.OutletTemperature:
                    foreach (var p in batch.Profile)
                        Assert.That(p.Temperature, Is.EqualTo(450 + 5 * p.Time).Within(1e-6));
                    break;
                case OperationMode.Adiabatic:
                    Assert.That(batch.Profile.All(p => p.Heat == 0), Is.True);
                    break;
                case OperationMode.NonIsothermalNonAdiabatic:
                    foreach (var p in batch.Profile)
                        Assert.That(p.Heat, Is.EqualTo(1.2 * p.Time).Within(1e-9));
                    break;
                case OperationMode.HeatExchange:
                    // Independent trapezoidal approximation of the integral on the reporting grid.
                    var integral = batch.Profile.Zip(batch.Profile.Skip(1),
                        (p, q) => 0.04 * (375 - 0.5 * (p.Temperature + q.Temperature)) * (q.Time - p.Time)).Sum();
                    Assert.That(reactor.BatchHeat, Is.Negative.And.EqualTo(integral).Within(0.02));
                    Assert.That(reactor.CalculatedHeatExchangeArea, Is.EqualTo(2));
                    break;
            }
            reactor.DeCalculate();
            if (mode == OperationMode.NonIsothermalNonAdiabatic) Assert.That(duty.Object.EnergyFlow, Is.EqualTo(1));
            else Assert.That(duty.Object.EnergyFlow, Is.Null);
        }

        [Test]
        [SetCulture("ru-RU")]
        public void SaveAndReloadRestoresScheduleConnectionsInventoriesAndIndependentClone()
        {
            var (fs, batch, _, _, product) = Isomerization(chargeFraction: 0.2);
            batch.WithFeedWindow(2.25.Seconds(), 4.5.Seconds(), Pattern.LinearIncrease)
                .WithVolume(2.0.CubicMeters()).WithJacket(400.Kelvin(), 0.4, 90)
                .ConnectEnergyFeed(fs.AddEnergyStream("Duty"));
            fs.Solve();
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".dwxml");
            try
            {
                fs.Save(path, compressed: false);
                var loaded = Flowsheet.Load(path);
                var copy = (Reactor_SemiBatch)loaded.Inner.GetFlowsheetSimulationObject("SB-1");
                Assert.That(copy.GraphicObject.ObjectType, Is.EqualTo(ObjectType.RCT_SemiBatch));
                Assert.That(copy.GraphicObject.InputConnectors, Has.Count.EqualTo(3));
                Assert.That(copy.GraphicObject.InputConnectors.All(p => p.IsAttached), Is.True);
                Assert.That(copy.GraphicObject.OutputConnectors.Single().IsAttached, Is.True);
                Assert.That(copy.FeedMode, Is.EqualTo(Pattern.LinearIncrease));
                Assert.That(copy.FeedStartTime, Is.EqualTo(2.25));
                Assert.That(copy.FeedDuration, Is.EqualTo(4.5));
                Assert.That(copy.TurnaroundTime, Is.EqualTo(2));
                Assert.That(copy.Volume, Is.EqualTo(2));
                Assert.That(copy.Profile, Has.Count.EqualTo(batch.Profile.Count));
                Assert.That(copy.Profile[7].Amounts[B], Is.EqualTo(batch.Profile[7].Amounts[B]).Within(1e-10));
                Assert.That(copy.Profile[7].DosingRate, Is.EqualTo(batch.Profile[7].DosingRate).Within(1e-10));
                Assert.That(copy.MeteredAmounts[A], Is.EqualTo(6));
                Assert.That(copy.Profile.Last().Heat, Is.EqualTo(batch.Object.BatchHeat).Within(1e-10));
                Assert.That(copy.ComponentConversions[A], Is.EqualTo(batch.Object.ComponentConversions[A]).Within(1e-10));
                Assert.That(copy.ReactionExtents.Single().Value, Is.EqualTo(batch.ReactionExtents.Single().Value).Within(1e-10));
                var clone = (Reactor_SemiBatch)copy.CloneXML();
                clone.Profile[7].Amounts.Clear();
                clone.ReactionExtents.Clear();
                Assert.That(copy.Profile[7].Amounts, Has.Count.EqualTo(3));
                Assert.That(copy.ReactionExtents, Has.Count.EqualTo(1));
                loaded.Solve();
                var restored = (MaterialStream)loaded.Inner.GetFlowsheetSimulationObject("Product");
                Assert.That(Flow(restored, A), Is.EqualTo(Flow(product, A)).Within(1e-8));
                copy.FeedMode = Pattern.LinearDecrease;
                loaded.Solve();
                Assert.That(Flow(restored, A), Is.LessThan(Flow(product, A)));
            }
            finally
            {
                File.Delete(path);
            }
        }

        [Test]
        public void PropertiesChartsTablesAndInsightUseTheSelectedUnits()
        {
            var (fs, batch, _, _, product) = Isomerization();
            var reactor = batch.Object;
            var units = new SI { time = "min.", volume = "L", mass = "g", mole = "kmol", heat = "J",
                temperature = "C", molar_conc = "mol/L", massflow = "kg/h" };
            fs.Inner.FlowsheetOptions.SelectedUnitSystem = units;
            Assert.That(reactor.SetPropertyValue("Batch Duration", 0.25, units), Is.True);
            Assert.That(reactor.BatchDuration, Is.EqualTo(15));
            Assert.That(reactor.SetPropertyValue("Feed Pattern", "Constant Rate"), Is.True);
            Assert.That(reactor.FeedMode, Is.EqualTo(Pattern.Constant));
            Assert.That(reactor.SetPropertyValue("Feed Pattern", "Linear Decrease"), Is.True);
            Assert.That(reactor.FeedMode, Is.EqualTo(Pattern.LinearDecrease));
            Assert.That(reactor.SetPropertyValue("Feed Start Time", 0.05, units), Is.True);
            Assert.That(reactor.SetPropertyValue("Feed Duration", 0.1, units), Is.True);
            Assert.That(reactor.FeedStartTime, Is.EqualTo(3));
            Assert.That(reactor.FeedDuration, Is.EqualTo(6));
            Assert.That(reactor.SetPropertyValue("Vessel Capacity", 2000, units), Is.True);
            Assert.That(reactor.Volume, Is.EqualTo(2).Within(1e-10));
            Assert.That(reactor.SetPropertyValue("Profile Intervals", 10), Is.True);
            Assert.That(reactor.SetPropertyValue("Calculation Mode", "Isothermal"), Is.True);
            Assert.Throws<ArgumentException>(() => reactor.SetPropertyValue("Profile Intervals", 3.5));
            Assert.Throws<ArgumentException>(() => reactor.SetPropertyValue("Maximum Rate Evaluations", 0));
            Assert.Throws<ArgumentException>(() => reactor.SetPropertyValue("Feed Pattern", 99));
            Assert.Throws<ArgumentException>(() => reactor.SetPropertyValue("Calculation Mode", 99));
            Assert.That(reactor.GetChartModel("Amount Profile"), Is.Null);
            fs.Solve();
            Assert.That(reactor.GetPropertyValue("Cycle Time", units), Is.EqualTo(17.0 / 60).Within(1e-12));
            Assert.That(reactor.GetPropertyValue("Final Volume", units), Is.EqualTo(reactor.FinalVolume * 1000).Within(1e-10));
            Assert.That(reactor.GetPropertyValue("Metered Mass", units), Is.EqualTo(reactor.FeedMass * 1000).Within(1e-10));
            Assert.That(reactor.GetPropertyValue("Heat per Batch", units), Is.EqualTo(reactor.BatchHeat * 1000).Within(1e-9));
            Assert.That(reactor.GetPropertyValue("Mean Dosing Rate", units), Is.EqualTo(reactor.FeedMass * 600).Within(1e-9));
            Assert.That(reactor.GetPropertyValue("Isomerization: Reaction Extent", units), Is.EqualTo(Flow(product, B) * 0.017).Within(1e-10));
            Assert.That(reactor.GetPropertyUnit("Isomerization: Reaction Extent", units), Is.EqualTo("kmol"));
            Assert.That(reactor.GetPropertyValue(A + ": Conversion"), Is.EqualTo(100 * Flow(product, B) / 1.5).Within(1e-9));
            Assert.That(reactor.GetPropertyValue(A + ": Final Amount", units), Is.EqualTo(Flow(product, A) * 0.017).Within(1e-10));
            Assert.That(reactor.GetProperties(PropertyType.WR), Does.Contain("Feed Duration").And.Not.Contain("Final Mass"));
            Assert.That(reactor.GetProperties(PropertyType.RO), Does.Contain(A + ": Final Amount"));
            Assert.That(reactor.GetChartModelNames(), Has.Count.EqualTo(7));
            foreach (var name in reactor.GetChartModelNames())
            {
                var chart = (PlotModel)reactor.GetChartModel(name);
                var series = (LineSeries)chart.Series.First();
                Assert.That(series.Points, Has.Count.EqualTo(name == "Dosing Rate" ? 12 : 11));
                Assert.That(series.Points.Last().X, Is.EqualTo(0.25).Within(1e-10));
                if (name == "Temperature Profile") Assert.That(series.Points.Last().Y, Is.EqualTo(176.85).Within(1e-6));
                if (name == "Cumulative Heat") Assert.That(series.Points.Last().Y, Is.EqualTo(reactor.BatchHeat * 1000).Within(1e-8));
                if (name == "Amount Profile")
                    Assert.That(chart.Series.Cast<LineSeries>().Single(s => s.Title == A).Points.Last().Y,
                        Is.EqualTo(Flow(product, A) * 0.017).Within(1e-10));
            }
            Assert.That(reactor.GetReport(units, CultureInfo.InvariantCulture, "G6"), Does.Contain("Isomerization").And.Contain("kmol"));
            Assert.That(reactor.GetStructuredReport().Any(row => row.Item2.Contains(A)), Is.True);
            var table = reactor.GetProfileTable(units, CultureInfo.GetCultureInfo("ru-RU")).TrimEnd().Split('\n');
            Assert.That(table, Has.Length.EqualTo(12));
            Assert.That(table.All(row => row.Split('\t').Length == 14), Is.True);
            Assert.That(table.Last(), Does.StartWith("0,25\t176,85\t"));
            Assert.That(UnitInsightStudy.Supports(reactor), Is.True);
            var insight = UnitInsightStudy.Explain(fs.Inner, reactor);
            Assert.That(insight.Warnings, Is.Empty);
            Assert.That(insight.Tables.Single().Rows, Has.Count.EqualTo(3));
            Assert.That(insight.Tables.Single().Rows.All(row => row.Length == 5), Is.True);
            var line = insight.Charts.Single().Series.Single(s => s.Title == A);
            Assert.That(line.X.Last(), Is.EqualTo(0.25).Within(1e-10));
            Assert.That(line.Y.Last(), Is.EqualTo(Flow(product, A) * 0.017).Within(1e-10));
        }

        [Test]
        public void CatalogGraphicsAndDiagnosticsRequireAChargeAndKineticReactions()
        {
            var fs = Flowsheet.Create().WithCompounds(A, B).WithPropertyPackage(PropertyPackages.Raoult);
            const string type = "Semi-Batch Reactor";
            Assert.That(fs.Inner.GetAvailableFlowsheetObjectTypeNames(), Does.Contain(type));
            var reactor = (Reactor_SemiBatch)fs.Inner.AddFlowsheetObject(type, "SB");
            Assert.That(reactor.GetDisplayName(), Is.EqualTo(type));
            Assert.That(reactor.GetIconBitmapBytes().Take(4), Is.EqualTo(new byte[] { 137, 80, 78, 71 }));
            var graphic = reactor.GraphicObject;
            graphic.PositionConnectors();
            graphic.PositionConnectors();
            Assert.That(graphic.InputConnectors.Select(c => c.Type), Is.EqualTo(new[] { ConType.ConIn, ConType.ConIn, ConType.ConEn }));
            Assert.That(graphic.OutputConnectors.Single().Type, Is.EqualTo(ConType.ConOut));
            Assert.That(graphic.EnergyConnector.Active, Is.False);
            var dof = DegreesOfFreedomAnalysis.Analyze(fs.Inner, reactor);
            Assert.That(dof.Supported, Is.True);
            Assert.That(dof.Slots.Single(s => s.Property == "ReactionSetID").IsSet, Is.False);
            Assert.That(dof.Slots.Any(s => s.Property == "FeedDuration"), Is.False);
            fs.ReactionSet("DefaultSet").Add(fs.DefineConversionReaction("Not kinetic",
                new Dictionary<string, double> { [A] = -1, [B] = 1 }, A, "Vapor", "50"));
            reactor.ConnectFeedMaterialStream(fs.AddMaterialStream("Dose").Object, 1);
            reactor.ConnectProductMaterialStream(fs.AddMaterialStream("Discharge").Object, 0);
            var findings = FlowsheetDiagnostics.Check(fs.Inner);
            Assert.That(findings.Any(f => f.Code == FlowsheetCodes.UnitNoFeed), Is.True);
            Assert.That(findings.Any(f => f.Code == FlowsheetCodes.ReactorNoReactions), Is.True);
            Assert.Throws<InvalidOperationException>(() => reactor.Calculate());
            reactor.FeedDuration = reactor.BatchDuration + 1;
            var missing = DegreesOfFreedomAnalysis.Analyze(fs.Inner, reactor).Missing.Select(s => s.Property);
            Assert.That(missing, Does.Contain("FeedDuration").And.Contain("ReactionSetID"));
        }

        [Test]
        public void ZeroIsASpecifiedDutyAndAComputedEnergyStreamNeedsNoInput()
        {
            var (fs, batch, _, _, _) = Isomerization();
            var duty = fs.AddEnergyStream("Duty");
            batch.ConnectEnergyFeed(duty).Adiabatic();
            Assert.That(DegreesOfFreedomAnalysis.Analyze(fs.Inner, duty.Object).Remaining, Is.Zero);
            batch.WithOperationMode(OperationMode.NonIsothermalNonAdiabatic);
            duty.Object.EnergyFlow = null;
            Assert.That(DegreesOfFreedomAnalysis.Analyze(fs.Inner, batch.Object).Remaining, Is.EqualTo(1));
            duty.Object.EnergyFlow = 0;
            Assert.That(DegreesOfFreedomAnalysis.Analyze(fs.Inner, batch.Object).Remaining, Is.Zero);
            Assert.That(DegreesOfFreedomAnalysis.Analyze(fs.Inner, duty.Object).Remaining, Is.Zero);
            fs.Solve();
            Assert.That(batch.HeatDutyKW, Is.Zero);
            batch.Object.DeCalculate();
            Assert.That(duty.Object.EnergyFlow, Is.Zero);
        }

        [Test]
        public void InertAdditionDilutesASecondOrderReactionAtTheInstantaneousVolume()
        {
            const double k = 0.005;
            var (fs, batch, _, _, product) = Isomerization(feedFraction: 0, rate: k);
            fs.Inner.Reactions.Values.Single().Components[A].DirectOrder = 2;
            fs.Solve();
            var v0 = batch.Object.InitialVolume;
            foreach (var point in batch.Profile)
            {
                // d(1/n_A)/dt = k/V(t), with V/V0 = 1 + 0.5 u during dosing.
                var t = point.Time;
                var u = Math.Min(1, Math.Max(0, (t - 2.25) / 4.5));
                var integral = (Math.Min(t, 2.25) + 9 * Math.Log(1 + 0.5 * u) + Math.Max(0, t - 6.75) / 1.5) / v0;
                Assert.That(point.Volume, Is.EqualTo(v0 * (1 + 0.5 * u)).Within(1e-8));
                Assert.That(point.Amounts[A], Is.EqualTo(12 / (1 + 12 * k * integral)).Within(1e-7));
                Assert.That(point.Amounts[Inert], Is.EqualTo(6 * u).Within(1e-10));
            }
            var withDilution = Flow(product, A);
            batch.WithFeedWindow(8.Seconds(), 2.Seconds());
            fs.Solve();
            Assert.That(Flow(product, A), Is.LessThan(withDilution));
            Assert.That(Flow(product, Inert), Is.EqualTo(0.5).Within(1e-10));
        }

        [Test]
        public void GasExpansionIsCalculatedFromInventoryInsteadOfTheSumOfInletVolumes()
        {
            const string a = "Ethane", b = "Ethylene", c = "Hydrogen";
            var fs = Flowsheet.Create().WithCompounds(a, b, c).WithPropertyPackage(PropertyPackages.Raoult);
            var rxn = fs.DefineKineticReaction("Dehydrogenation",
                new Dictionary<string, double> { [a] = -1, [b] = 1, [c] = 1 },
                new Dictionary<string, double> { [a] = 1, [b] = 0, [c] = 0 },
                new Dictionary<string, double> { [a] = 0, [b] = 0, [c] = 0 },
                a, "Vapor", "Molar Concentration", "mol/m3", "mol/[m3.s]", K, 0);
            fs.ReactionSet("DefaultSet").Add(rxn);
            var charge = fs.AddMaterialStream("Charge").At(600.Kelvin(), 1.Bar())
                .WithMolarFlow(1.MolPerSecond()).WithComposition(x => x.Mole(a, 1));
            var product = fs.AddMaterialStream("Product");
            var batch = fs.AddSemiBatchReactor("SB").WithBatchDuration(10.Seconds()).Isothermal()
                .ConnectCharge(charge).ConnectProduct(product);
            fs.Solve();
            var conversion = 1 - Math.Exp(-1);
            Assert.That(product.Object.GetMassFlow(), Is.EqualTo(charge.Object.GetMassFlow()).Within(1e-10));
            Assert.That(batch.Object.FinalVolume / batch.Object.InitialVolume, Is.EqualTo(1 + conversion).Within(1e-7));
            Assert.That(Flow(product.Object, b), Is.EqualTo(conversion).Within(1e-8));
            Assert.That(Flow(product.Object, c), Is.EqualTo(conversion).Within(1e-8));
            Assert.That(batch.HeatDutyKW, Is.Positive);
            Assert.That(batch.HeatDutyKW, Is.EqualTo(product.Object.TotalEnergyFlow - charge.Object.TotalEnergyFlow).Within(1e-6));
        }

        [Test]
        public void LiquidOnlyAndMixtureRatesFollowThePhaseInventory()
        {
            var (fs, batch, _, _, product) = Isomerization(package: PropertyPackages.PengRobinson);
            var reaction = fs.Inner.Reactions.Values.Single();
            reaction.ReactionPhase = ReactionPhase.Liquid;
            fs.Solve();
            Assert.That(Flow(product, B), Is.Zero.Within(1e-10));
            fs.MaterialStream("Charge").At(300.Kelvin(), 20.Bar());
            fs.MaterialStream("Feed").At(290.Kelvin(), 20.Bar());
            fs.Solve();
            var remaining = Flow(product, A);
            Assert.That(remaining, Is.EqualTo(Math.Exp(-1) + 0.5 * (1 - Math.Exp(-0.45)) * Math.Exp(-0.325) / 0.45).Within(1e-7));
            Assert.That(batch.Object.FinalVolume, Is.LessThan(0.01));
            reaction.ReactionPhase = ReactionPhase.Mixture;
            batch.Object.Calculate();
            Assert.That(Flow(product, A), Is.EqualTo(remaining).Within(1e-8));
        }

        [Test]
        public void CatalystMassAndStoichiometricBasisSetTheExtentForParallelReactions()
        {
            var (fs, batch, _, _, product) = Isomerization(metered: false);
            var first = fs.Inner.Reactions.Values.Single();
            first.Components[A].StoichCoeff = -2;
            first.Components[B].StoichCoeff = 2;
            // Rate constants below are 0.1/s and 0.002 m3/(kg s) respectively.
            first.ConcUnit = "mol/L";
            first.VelUnit = "mol/[L.min.]";
            first.A_Forward = 6;
            var cat = fs.DefineHetCatReaction("Catalyst",
                new Dictionary<string, double> { [A] = -2, [B] = 2 }, A, "Vapor",
                "Molar Concentration", "mol/m3", "mol/[kg.s]", "0.002*R1", "1");
            fs.ReactionSet("DefaultSet").Add(cat, rank: 1);
            Assert.That(DegreesOfFreedomAnalysis.Analyze(fs.Inner, batch.Object).Missing.Select(s => s.Property), Does.Contain("CatalystAmount"));
            batch.WithCatalystAmountKg(10);
            fs.Solve();
            var kCat = 0.002 * 10 / batch.Object.InitialVolume;
            Assert.That(Flow(product, A), Is.EqualTo(Math.Exp(-(K + kCat) * 10)).Within(1e-8));
            Assert.That(batch.ReactionExtents[cat.ID] / batch.ReactionExtents[first.ID], Is.EqualTo(kCat / K).Within(1e-8));
            Assert.That(2 * batch.ReactionExtents.Values.Sum(), Is.EqualTo(12 * Flow(product, B)).Within(1e-9));
            batch.Object.CatalystAmount = 0;
            Assert.Throws<ArgumentException>(() => batch.Object.Calculate());
        }

        [Test]
        public void ConsecutiveReactionsCoupleAnIntermediateAbsentAtBothInlets()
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
            MaterialStreamBuilder Inlet(string tag) => fs.AddMaterialStream(tag).At(450.Kelvin(), 1.Bar())
                .WithMolarFlow(1.MolPerSecond()).WithComposition(x => x.Mole(a, 1));
            var batch = fs.AddSemiBatchReactor("SB").Isothermal().WithBatchDuration(10.Seconds())
                .WithFeedWindow(0.Seconds(), 10.Seconds())
                .ConnectCharge(Inlet("Charge")).ConnectMeteredFeed(Inlet("Feed")).ConnectProduct(fs.AddMaterialStream("Product"));
            fs.Solve();
            foreach (var point in batch.Profile)
            {
                double Remaining(double k) => 10 * Math.Exp(-k * point.Time) + (1 - Math.Exp(-k * point.Time)) / k;
                var na = Remaining(K);
                var nb = na - Remaining(2 * K);
                Assert.That(point.Amounts[a], Is.EqualTo(na).Within(1e-7));
                Assert.That(point.Amounts[b], Is.EqualTo(nb).Within(1e-7));
                Assert.That(point.Amounts[c], Is.EqualTo(10 + point.Time - na - nb).Within(1e-7));
            }
            Assert.That(batch.ReactionExtents[second.ID], Is.EqualTo(batch.Profile.Last().Amounts[c]).Within(1e-9));
            Assert.That(batch.Object.Conversions.ContainsKey(second.ID), Is.False);
            Assert.That(batch.Object.ComponentConversions.ContainsKey(b), Is.False);
        }

        [TestCase(1.0)]
        [TestCase(1e-10)]
        public void ReversibleRatesIncludeMaterialThatEnteredDuringTheBatch(double fraction)
        {
            var (fs, batch, _, _, product) = Isomerization(chargeFraction: fraction, feedFraction: fraction);
            fs.Inner.Reactions.Values.Single().A_Reverse = 2 * K;
            fs.Solve();
            var combinedRate = 3 * K;
            var remaining = Math.Exp(-combinedRate * 10) + 0.5 * Math.Exp(-combinedRate * 3.25)
                * (1 - Math.Exp(-combinedRate * 4.5)) / (combinedRate * 4.5);
            var expected = (1.5 - remaining) / 3;
            Assert.That(Flow(product, B) / fraction, Is.EqualTo(expected).Within(1e-7));
            Assert.That(batch.Object.ComponentConversions[A], Is.EqualTo(expected / 1.5).Within(1e-7));
            Assert.That(batch.ReactionExtents.Single().Value / fraction, Is.EqualTo(expected * 12).Within(1e-6));
        }

        [Test]
        public void FastDepletionDoesNotFeedANegativeInventoryToTheFlash()
        {
            var (fs, batch, _, _, product) = Isomerization(rate: 10);
            batch.WithProfileIntervals(4);
            fs.Solve();
            Assert.That(batch.Profile.All(p => p.Amounts.Values.All(n => n >= 0)), Is.True);
            Assert.That(Flow(product, A), Is.InRange(0, 1e-9));
            Assert.That(Flow(product, B), Is.EqualTo(1.5).Within(1e-9));
            Assert.That(batch.Object.Evaluations, Is.GreaterThan(7 * 4));
        }

        [Test]
        public void AFailedSolveLeavesTheLastCompleteBatchAndBothInletsUntouched()
        {
            var (fs, builder, charge, feed, product) = Isomerization();
            var duty = fs.AddEnergyStream("Duty");
            builder.ConnectEnergyFeed(duty);
            fs.Solve();
            var batch = builder.Object;
            var previous = Flow(product, A);
            var points = batch.Profile;
            var previousEnergy = duty.EnergyFlowKW;
            var package = batch.PropertyPackage;
            var lastStream = package.CurrentMaterialStream;
            void Reject(Action change, Action restore)
            {
                change();
                Assert.Throws<ArgumentException>(() => batch.Calculate());
                restore();
            }
            Reject(() => batch.BatchDuration = 0, () => batch.BatchDuration = 10);
            Reject(() => batch.TurnaroundTime = -1, () => batch.TurnaroundTime = 2);
            Reject(() => batch.FeedStartTime = -1, () => batch.FeedStartTime = 2.25);
            Reject(() => batch.FeedStartTime = double.NaN, () => batch.FeedStartTime = 2.25);
            Reject(() => batch.FeedDuration = 0, () => batch.FeedDuration = 4.5);
            Reject(() => batch.FeedDuration = 8, () => batch.FeedDuration = 4.5);
            Reject(() => batch.FeedMode = (Pattern)77, () => batch.FeedMode = Pattern.Constant);
            Reject(() => batch.Volume = -0.5, () => batch.Volume = 0);
            Reject(() => batch.CatalystAmount = double.PositiveInfinity, () => batch.CatalystAmount = 0);
            Reject(() => batch.DeltaP = 1e5, () => batch.DeltaP = 0);
            Reject(() => batch.RelativeTolerance = 0, () => batch.RelativeTolerance = 1e-7);
            Reject(() => batch.ProfileIntervals = 1, () => batch.ProfileIntervals = 20);
            Reject(() => batch.MaximumEvaluations = 0, () => batch.MaximumEvaluations = 50000);
            Reject(() => batch.ReactionSetID = "missing", () => batch.ReactionSetID = "DefaultSet");
            var entry = fs.Inner.ReactionSets["DefaultSet"].Reactions.Values.Single();
            Reject(() => entry.IsActive = false, () => entry.IsActive = true);
            var reaction = fs.Inner.Reactions.Values.Single();
            Reject(() => reaction.Components[B].StoichCoeff = 2, () => reaction.Components[B].StoichCoeff = 1);
            Reject(() => reaction.Components[A].StoichCoeff = 0, () => reaction.Components[A].StoichCoeff = -1);
            builder.WithJacket(375.Kelvin(), 0, 20);
            Assert.Throws<ArgumentException>(() => batch.Calculate());
            builder.Isothermal();
            batch.Volume = (batch.InitialVolume + batch.FinalVolume) / 2;
            Assert.Throws<InvalidOperationException>(() => batch.Calculate());
            batch.Volume = 0;
            batch.MaximumEvaluations = 1;
            Assert.Throws<InvalidOperationException>(() => batch.Calculate());
            Assert.That(Flow(product, A), Is.EqualTo(previous));
            Assert.That(batch.Profile, Is.SameAs(points));
            Assert.That(package.CurrentMaterialStream, Is.SameAs(lastStream));
            Assert.That(duty.EnergyFlowKW, Is.EqualTo(previousEnergy));
            Assert.That(Flow(feed, A), Is.EqualTo(0.5).Within(1e-10));
            Assert.That(Flow(charge, A), Is.EqualTo(1.0).Within(1e-10));
            batch.DeCalculate();
            Assert.That(product.TotalEnergyFlow, Is.Zero);
            Assert.That(duty.Object.EnergyFlow, Is.Null);
            Assert.That(batch.Profile, Is.Empty);
            Assert.That(batch.ReactionExtents, Is.Empty);
            Assert.That(batch.ComponentConversions, Is.Empty);
            Assert.That(batch.DeltaQ, Is.Null);
            Assert.That(batch.PeakVolume, Is.Zero);
        }

        [Test]
        public void MissingDutyAndNonfiniteStreamConditionsAreRejected()
        {
            var (fs, builder, _, feed, _) = Isomerization();
            fs.Solve();
            var batch = builder.WithOperationMode(OperationMode.NonIsothermalNonAdiabatic).Object;
            Assert.Throws<ArgumentException>(() => batch.Calculate());
            var duty = fs.AddEnergyStream("Duty");
            builder.WithHeatDuty(duty);
            duty.Object.EnergyFlow = double.PositiveInfinity;
            Assert.Throws<ArgumentException>(() => batch.Calculate());
            duty.Object.EnergyFlow = null;
            Assert.Throws<ArgumentException>(() => batch.Calculate());
            builder.Adiabatic();
            feed.Phases[0].Properties.enthalpy = double.NaN;
            Assert.Throws<ArgumentException>(() => batch.Calculate());
        }

        [Test]
        public void FractionalWindowFinishesAtDischargeWithoutDuplicateSamples()
        {
            var (fs, batch, _, feed, _) = Isomerization();
            batch.WithBatchDuration(0.3.Seconds()).WithFeedWindow(0.1.Seconds(), 0.2.Seconds())
                .WithProfileIntervals(3);
            Assert.That(DegreesOfFreedomAnalysis.Analyze(fs.Inner, batch.Object).Remaining, Is.Zero);
            fs.Solve();
            Assert.That(batch.Profile.Select(p => p.Time).ToArray(), Is.EqualTo(new[] { 0, 0.1, 0.2, 0.3 }).Within(1e-14));
            Assert.That(batch.Profile.Last().AddedMass, Is.EqualTo(feed.GetMassFlow() * 2.3));
        }

        [TestCase(0.0)]
        [TestCase(2.0)]
        public void IncreasingFeedStartsASecondOrderReactionInAnInertCharge(double start)
        {
            var (fs, batch, _, _, product) = Isomerization(chargeFraction: 0, rate: 0.005);
            fs.Inner.Reactions.Values.Single().Components[A].DirectOrder = 2;
            batch.WithFeedWindow(start.Seconds(), 4.Seconds(), Pattern.LinearIncrease).WithProfileIntervals(4);
            fs.Solve();
            Assert.That(batch.Object.Evaluations, Is.LessThan(500));
            var remaining = Flow(product, A);
            Assert.That(remaining, Is.InRange(0.1, 0.49));
            Assert.That(Flow(product, B), Is.EqualTo(0.5 - remaining).Within(1e-10));
            batch.WithProfileIntervals(100);
            fs.Solve();
            Assert.That(Flow(product, A), Is.EqualTo(remaining).Within(1e-7));
        }

        [TestCase(500, 0.2, 0.3)]
        [TestCase(400, 0.2, 0.3)]
        [TestCase(500, 1.9998, 2.0002)]
        [TestCase(400, 4, 5.4)]
        [TestCase(500, 6.75, 8)]
        public void TemperatureRampResolvesTheReactionWindowBetweenSamples(double target, double start, double end)
        {
            var (fs, batch, _, _, _) = Isomerization(chargeFraction: 0.6);
            batch.WithOutletTemperature(target.Kelvin()).WithProfileIntervals(2);
            var reaction = fs.Inner.Reactions.Values.Single();
            double Temperature(double time) => 450 + (target - 450) * time / 10;
            reaction.Tmin = Math.Min(Temperature(start), Temperature(end));
            reaction.Tmax = Math.Max(Temperature(start), Temperature(end));
            fs.Solve();

            // Material present when the reaction switches on reacts for the full window.
            // Later additions react only between their arrival and the upper time limit.
            const double flow = 6 / 4.5;
            var initial = 7.2 + flow * Math.Min(4.5, Math.Max(0, start - 2.25));
            var converted = initial * (1 - Math.Exp(-K * (end - start)));
            double a = Math.Max(start, 2.25), b = Math.Min(end, 6.75);
            if (b > a)
                converted += flow * (b - a - (Math.Exp(-K * (end - b)) - Math.Exp(-K * (end - a))) / K);
            Assert.That(batch.ReactionExtents.Single().Value, Is.EqualTo(converted).Within(1e-7));
            Assert.That(batch.Profile.Last().Amounts[A], Is.EqualTo(13.2 - converted).Within(1e-7));
            Assert.That(batch.Profile.Last().Temperature, Is.EqualTo(target).Within(1e-8));
        }

        [Test]
        public void ArrheniusRateUsesTheChangingTemperatureInsideTheReactionWindow()
        {
            var (fs, batch, _, _, _) = Isomerization(metered: false);
            batch.WithOutletTemperature(500.Kelvin()).WithProfileIntervals(2);
            var reaction = fs.Inner.Reactions.Values.Single();
            reaction.Tmin = 460;
            reaction.Tmax = 490;
            reaction.E_Forward_Unit = "J/mol";
            reaction.E_Forward = 40000;
            reaction.A_Forward = K * Math.Exp(40000 / (8.314 * 450));
            fs.Solve();

            // Integrate k(T) independently by Simpson's rule on the active interval, 2 to 8 s.
            double Rate(double t) => K * Math.Exp(40000 / 8.314 * (1.0 / 450 - 1 / (450 + 5 * t)));
            const double step = 6.0 / 100;
            var sum = Rate(2) + Rate(8);
            for (var i = 1; i < 100; i++) sum += (i % 2 == 0 ? 2 : 4) * Rate(2 + i * step);
            var remaining = 12 * Math.Exp(-sum * step / 3);
            Assert.That(batch.Profile.Last().Amounts[A], Is.EqualTo(remaining).Within(5e-7));
        }

        [TestCase(3, 450.31, 450.51)]
        [TestCase(-20, 449.69, 449.49)]
        public void SpecifiedDutyCannotStepPastBothKineticLimits(double duty, double entry, double exit)
        {
            var (fs, batch, _, _, _) = Isomerization(chargeFraction: 0.6);
            batch.WithHeatDuty(fs.AddEnergyStream("Duty").WithEnergyFlow(duty.Kilowatts())).WithProfileIntervals(2);
            var reaction = fs.Inner.Reactions.Values.Single();
            reaction.Tmin = Math.Min(entry, exit);
            reaction.Tmax = Math.Max(entry, exit);
            fs.Solve();

            // Both limits are crossed before dosing. First-order consumption fixes the
            // elapsed time inside the range. Check its heat input with two separate TP flashes.
            var extent = batch.ReactionExtents.Single().Value;
            Assert.That(extent, Is.GreaterThan(0.001));
            var elapsed = -Math.Log(1 - extent / 7.2) / K;
            double Energy(string tag, double temperature, double converted)
            {
                var stream = fs.AddMaterialStream(tag).At(temperature.Kelvin(), 1.Bar())
                    .WithMolarFlow(1.MolPerSecond())
                    .WithComposition(c => c.Mole(A, 0.6 - converted / 12).Mole(B, converted / 12).Mole(Inert, 0.4));
                stream.Object.Calculate();
                return stream.Object.TotalEnergyFlow * 12;
            }
            var heat = Energy("Exit", exit, extent) - Energy("Entry", entry, 0);
            Assert.That(heat, Is.EqualTo(duty * 12 / 10 * elapsed).Within(1e-5));
        }

        [Test]
        public void StrongJacketCoolingWithACoarseProfileStillReachesTheCoolantTemperature()
        {
            var (fs, batch, _, _, product) = Isomerization(metered: false, rate: 0);
            batch.WithJacket(375.Kelvin(), 4, 600).WithProfileIntervals(2);
            fs.Solve();
            Assert.That(product.GetTemperature(), Is.EqualTo(375).Within(0.001));
            Assert.That(batch.Object.BatchHeat, Is.Negative);
            Assert.That(batch.Profile.All(p => p.Temperature >= 375 - 0.001 && p.Temperature <= 450.001));
        }

        [Test]
        public void CapacityCheckCatchesAnExothermicPeakBetweenReportingTimes()
        {
            var (fs, batch, _, _, _) = Isomerization(metered: false, rate: 1.0);
            batch.WithJacket(450.Kelvin(), 4, 500).WithProfileIntervals(2);
            fs.Solve();
            var reactor = batch.Object;
            var recorded = batch.Profile.Max(p => p.Volume);
            Assert.That(batch.Profile, Has.Count.EqualTo(3));
            Assert.That(reactor.PeakTemperature, Is.GreaterThan(batch.Profile.Max(p => p.Temperature) + 1));
            Assert.That(reactor.PeakVolume, Is.GreaterThan(recorded * 1.005));
            reactor.Volume = recorded * 1.005;
            Assert.Throws<InvalidOperationException>(() => reactor.Calculate());
            reactor.Volume = 0;
            var coarse = reactor.PeakTemperature;
            batch.WithProfileIntervals(100);
            fs.Solve();
            Assert.That(reactor.PeakTemperature, Is.EqualTo(coarse).Within(0.1));
        }

        private const string Acid = "Acetic acid", Alcohol = "Ethanol", Ester = "Ethyl acetate", Water = "Water";

        private static (Flowsheet fs, SemiBatchReactorBuilder batch, MaterialStreamBuilder charge, MaterialStreamBuilder dose, MaterialStreamBuilder product)
            Esterification()
        {
            var fs = Flowsheet.Create().WithCompounds(Acid, Alcohol, Ester, Water).WithPropertyPackage(PropertyPackages.NRTL);
            var reaction = fs.DefineKineticReaction("Esterification",
                new Dictionary<string, double> { [Acid] = -1, [Alcohol] = -1, [Ester] = 1, [Water] = 1 },
                new Dictionary<string, double> { [Acid] = 1, [Alcohol] = 1, [Ester] = 0, [Water] = 0 },
                new Dictionary<string, double> { [Acid] = 0, [Alcohol] = 0, [Ester] = 1, [Water] = 1 },
                Acid, "Liquid", "Molar Concentration", "mol/m3", "mol/[m3.s]", 3e-7, 0);
            var charge = fs.AddMaterialStream("Charge").At(303.Kelvin(), 2.Bar())
                .WithMolarFlow(0.1.MolPerSecond()).WithComposition(c => c.Mole(Acid, 1));
            var dose = fs.AddMaterialStream("Dose").At(288.Kelvin(), 2.Bar())
                .WithMolarFlow(0.08.MolPerSecond()).WithComposition(c => c.Mole(Alcohol, 1));
            var product = fs.AddMaterialStream("Product");
            var batch = fs.AddSemiBatchReactor("SB").WithReactionSet(fs.ReactionSet("DefaultSet").Add(reaction))
                .WithBatchDuration(600.Seconds()).WithTurnaroundTime(60.Seconds())
                .WithFeedWindow(60.Seconds(), 300.Seconds(), Pattern.LinearIncrease)
                .WithJacket(305.Kelvin(), 0.2, 100).WithVolume(0.01.CubicMeters()).WithProfileIntervals(20)
                .ConnectCharge(charge).ConnectMeteredFeed(dose).ConnectProduct(product);
            return (fs, batch, charge, dose, product);
        }

        [Test]
        public void JacketedLiquidReactionBalancesBothReactantsOnThePackageEnthalpyReference()
        {
            var (fs, batch, charge, dose, product) = Esterification();
            fs.Solve();
            foreach (var p in batch.Profile)
            {
                var u = Math.Min(1, Math.Max(0, (p.Time - 60) / 300));
                Assert.That(p.Amounts[Acid] + p.Amounts[Ester], Is.EqualTo(66).Within(1e-8));
                Assert.That(p.Amounts[Alcohol] + p.Amounts[Ester], Is.EqualTo(52.8 * u * u).Within(1e-8));
                Assert.That(p.Amounts[Water], Is.EqualTo(p.Amounts[Ester]).Within(1e-10));
            }
            var extent = batch.ReactionExtents.Single().Value;
            Assert.That(extent, Is.InRange(1, 52.8));
            Assert.That(batch.Object.ComponentConversions[Alcohol], Is.EqualTo(extent / 52.8).Within(1e-8));
            Assert.That(batch.Object.ComponentConversions[Acid], Is.EqualTo(extent / 66).Within(1e-8));

            // TotalEnergyFlow includes ideal gas formation data. The NRTL package starts
            // from the liquid reference, so subtract the pure component reference shift.
            var pp = (DWSIM.Thermodynamics.PropertyPackages.PropertyPackage)batch.Object.PropertyPackage;
            var previous = pp.CurrentMaterialStream;
            double shift = 0;
            try
            {
                pp.CurrentMaterialStream = charge.Object;
                var compounds = pp.DW_GetConstantProperties();
                for (int i = 0; i < compounds.Count; i++)
                {
                    var name = compounds[i].Name;
                    var pure = new double[compounds.Count];
                    pure[i] = 1;
                    const DWSIM.Thermodynamics.PropertyPackages.State gas = DWSIM.Thermodynamics.PropertyPackages.State.Vapor;
                    var h = pp.DW_CalcEnthalpy(pure, 298.15, 1000, gas) - pp.DW_CalcEnthalpyDeparture(pure, 298.15, 1000, gas);
                    double Mass(MaterialStreamBuilder s) => s.Object.Phases[0].Compounds[name].MassFlow.GetValueOrDefault();
                    shift += h * (Mass(product) - Mass(charge) - Mass(dose));
                }
            }
            finally
            {
                pp.CurrentMaterialStream = previous;
            }
            var duty = product.Object.TotalEnergyFlow - charge.Object.TotalEnergyFlow - dose.Object.TotalEnergyFlow - shift;
            Assert.That(batch.Object.GetEnthalpyReferenceCorrection(), Is.EqualTo(-shift).Within(1e-8));
            Assert.That(batch.HeatDutyKW, Is.EqualTo(duty).Within(2e-5));
            var heat = batch.Profile.Zip(batch.Profile.Skip(1),
                (p, q) => 0.02 * (305 - (p.Temperature + q.Temperature) / 2) * (q.Time - p.Time)).Sum();
            Assert.That(batch.Object.BatchHeat, Is.EqualTo(heat).Within(0.5));
        }

        [Test]
        public void LiquidReferenceClosesTheUnitAndOverallEnergyBalancesWithoutHidingWrongDuty()
        {
            var (fs, batch, _, _, _) = Esterification();
            var duty = fs.AddEnergyStream("Duty");
            batch.ConnectEnergyFeed(duty);
            fs.Solve();
            var reactor = batch.Object;
            fs.Inner.FlowsheetOptions.EnergyBalanceCheck = WarningType.RaiseError;
            fs.Inner.FlowsheetOptions.EnergyBalanceRelativeTolerance = 1e-6;

            double? OverallDifference()
            {
                var section = new BalanceSection();
                var doc = new ReportDocument();
                section.Build(new ReportContext { Flowsheet = fs.Inner }, section.CreateDefaultEntry(fs.Inner), doc);
                var streams = XlsxWriter.Sheets(doc).First().Rows;
                var productRow = streams.FindIndex(row => row[0].Text == "Product");
                Assert.That(productRow, Is.GreaterThanOrEqualTo(0));
                var raw = streams[productRow][4].Number;
                var adjustment = streams[productRow + 1][4].Number;
                Assert.That(adjustment, Is.EqualTo(reactor.GetEnthalpyReferenceCorrection()).Within(1e-8));
                Assert.That(streams[productRow + 2][4].Number, Is.EqualTo(raw + adjustment).Within(1e-8));
                var totals = doc.Blocks.OfType<Table>().Single(t => t.Header.Count == 5 && t.Rows.Count == 2);
                return totals.Rows[1][3].Number; // energy in minus energy out, kW
            }

            Assert.That(reactor.GetEnergyBalanceResidual(), Is.Zero.Within(1e-6));
            Assert.That(OverallDifference(), Is.Zero.Within(1e-6));
            Assert.That(reactor.GetPowerGeneratedOrConsumed(), Is.EqualTo(-batch.HeatDutyKW).Within(1e-6));
            Assert.DoesNotThrow(reactor.PerformPostCalcValidation);

            duty.Object.EnergyFlow += 1;
            Assert.That(reactor.GetEnergyBalanceResidual(), Is.EqualTo(-1).Within(1e-6));
            Assert.That(OverallDifference(), Is.EqualTo(1).Within(1e-6));
            Assert.Throws<Exception>(reactor.PerformPostCalcValidation);

            duty.Object.EnergyFlow = batch.HeatDutyKW;
            fs.Inner.DisconnectObjects(duty.Object.GraphicObject, reactor.GraphicObject);
            fs.Solve();
            Assert.That(reactor.GetPowerGeneratedOrConsumed(), Is.EqualTo(-batch.HeatDutyKW).Within(1e-6));
        }
    }
}
