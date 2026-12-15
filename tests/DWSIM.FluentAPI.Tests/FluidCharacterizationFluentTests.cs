using System;
using System.Collections.Generic;
using System.Linq;
using DWSIM.Automation.FluentAPI;
using NUnit.Framework;
using Char = DWSIM.Thermodynamics.Utilities.PetroleumCharacterization;
using Curves = DWSIM.Thermodynamics.Utilities.PetroleumProperties;

namespace DWSIM.FluentAPI.Tests
{
    /// <summary>
    /// The characterizations of the Fluid Characterization wizard through the FluentAPI: a TBP curve characterized into
    /// pseudocomponents and put back into a stream gives the curve it came from.
    /// </summary>
    [TestFixture]
    public class FluidCharacterizationFluentTests
    {
        [Test]
        public void ACharacterizedTBPCurveComesBackFromTheStream()
        {
            var tbp = new[] { (0.0, 310.0), (10.0, 370.0), (30.0, 450.0), (50.0, 540.0), (70.0, 630.0), (90.0, 750.0), (100.0, 850.0) };
            var fs = Flowsheet.Create("FluidCharacterization")
                .WithDistillationCurve(out var result, Char.DistillationCurveType.TBP, tbp, cuts: 20)
                .WithPropertyPackage(PropertyPackages.PengRobinson);
            Assert.That(result.Pseudocomponents.Count, Is.EqualTo(20));

            var feed = fs.AddMaterialStream("oil")
                .At(300.Kelvin(), 101325.0.Pascal())
                .WithMassFlow(1.KgPerSecond())
                .WithCharacterizedFluid(result);
            fs.Solve();

            var curves = Curves.DistillationCurves.Calculate(feed.Object);
            var back = curves.Curves[Curves.DistillationCurveType.TBP];
            foreach (var (pct, t) in tbp.Where(p => p.Item1 >= 10 && p.Item1 <= 90))
                Assert.That(back.TemperatureAt(pct), Is.EqualTo(t).Within(15.0), $"TBP {pct} %");
        }

        [Test]
        public void APlusFractionWithLightEndsGoesIntoAStream()
        {
            var fs = Flowsheet.Create("PlusFraction")
                .WithCompounds("Methane", "Propane")
                .WithPetroleumFraction(out var result, pseudocomponents: 8, molarWeight: 250, specificGravity: 0.85,
                                       lightEnds: new Dictionary<string, double> { ["Methane"] = 0.05, ["Propane"] = 0.05 })
                .WithPropertyPackage(PropertyPackages.PengRobinson);
            Assert.That(result.Pseudocomponents.Count, Is.EqualTo(8));
            Assert.That(result.Pseudocomponents.Sum(c => c.MoleFraction.GetValueOrDefault()), Is.EqualTo(0.9).Within(1e-9));

            var feed = fs.AddMaterialStream("oil")
                .At(320.Kelvin(), 101325.0.Pascal())
                .WithMassFlow(1.KgPerSecond())
                .WithCharacterizedFluid(result);
            fs.Solve();
            Assert.That(feed.Object.Phases[0].Compounds["Methane"].MoleFraction.GetValueOrDefault(), Is.EqualTo(0.05).Within(1e-6));
            Assert.That(feed.VaporFraction, Is.GreaterThan(0.0).And.LessThan(0.2));
        }
    }
}
