//    Interaction parameters that UNIQUAC, NRTL and Wilson estimate from UNIFAC.
//
//    When a pair doesn't have parameters, the package fits them to the activity coefficients of UNIFAC. The fit
//    used to accept the first set within 1.0 (sum of the squared deviations), which for a pair close to ideal, such
//    as isobutene and 1-butene, let through parameters that move the dew point of the mixture by 8 K.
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
using System.Linq;
using DWSIM.GlobalSettings;
using DWSIM.Thermodynamics.PropertyPackages;
using DWSIM.Thermodynamics.Streams;
using NUnit.Framework;

namespace DWSIM.Engine.SmokeTests
{
    [TestFixture]
    public class PairParameterEstimationTests
    {
        private const double T = 298.15, P = 1500000.0;

        [OneTimeSetUp]
        public void Setup()
        {
            Settings.AutomationMode = true;
            Settings.InspectorEnabled = false;
            Settings.CultureInfo = "en";
            FlowsheetBase.FlowsheetBase.AddPropPacks();
        }

        private static PropertyPackage Attach(PropertyPackage pp, string a, string b)
        {
            var fs = new DWSIM.DynamicRunner.Flowsheet(null, null);
            fs.Init();
            fs.AddCompound(a);
            fs.AddCompound(b);
            pp.Flowsheet = fs;
            fs.AddPropertyPackage(pp);
            var o = fs.AddObject(DWSIM.Interfaces.Enums.GraphicObjects.ObjectType.MaterialStream, 0, 0, "s");
            var ms = (MaterialStream)fs.SimulationObjects[o.Name];
            ms.SetFlowsheet(fs);
            ms.SetPropertyPackage(pp);
            // the estimate of the missing parameters runs here
            pp.CurrentMaterialStream = ms;
            return pp;
        }

        /// <summary>Activity coefficients at 25 C, at 25, 50 and 75 % of the first compound: the points of the fit.</summary>
        private static double[] Gammas(PropertyPackage pp)
        {
            double Phi(double[] x, int i) => pp.DW_CalcFugCoeff(x, T, P, State.Liquid)[i];
            var pure = new[] { Phi(new[] { 1.0, 0.0 }, 0), Phi(new[] { 0.0, 1.0 }, 1) };
            return new[] { 0.25, 0.5, 0.75 }.SelectMany(z => new[] { 0, 1 }.Select(i => Phi(new[] { z, 1.0 - z }, i) / pure[i])).ToArray();
        }

        [Test]
        public void TheEstimatedParametersFollowUnifac(
            [Values("UNIQUAC", "NRTL", "Wilson")] string model,
            [Values("Isobutene/1-butene", "N-hexane/N-heptane", "Acetone/N-hexane", "Isobutene/N-hexane", "1-butene/Methyl tert-butyl ether", "Acetic acid/Ethyl acetate")] string pair)
        {
            var c = pair.Split('/');
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var pp = Attach(model == "UNIQUAC" ? new UNIQUACPropertyPackage() : model == "NRTL" ? new NRTLPropertyPackage() : new DWSIM.Thermodynamics.WilsonPropertyPackage(), c[0], c[1]);
            double seconds = watch.Elapsed.TotalSeconds;
            var fitted = Gammas(pp);
            var unifac = Gammas(Attach(new UNIFACPropertyPackage(), c[0], c[1]));
            double worst = fitted.Zip(unifac, (f, u) => Math.Abs(Math.Log(f / u))).Max();
            TestContext.Out.WriteLine($"{model,-8} {pair,-34} max |ln g - ln g(UNIFAC)| {worst:F4}  {seconds:F2} s  " + string.Join(" ", unifac.Select(u => u.ToString("F3"))));
            Assert.That(worst, Is.LessThan(0.05), model + ", " + pair);
        }

        private static DWSIM.Thermodynamics.BaseClasses.ConstantProperties CoolPropButene()
        {
            using var db = new DWSIM.Thermodynamics.Databases.CoolProp();
            db.Load();
            return db.Transfer().First(c => c.Name == "1-Butene");
        }

        /// <summary>Saturation pressures of 1-butene from CoolProp 7.2.0, the source of the entry.</summary>
        [TestCase(280.0, 1.646e5)]
        [TestCase(350.0, 11.167e5)]
        [TestCase(400.0, 28.988e5)]
        public void TheVaporPressureOfButeneFollowsCoolProp(double temperature, double expected)
        {
            var c = CoolPropButene();
            double p = PropertyPackage.CalcCSTDepProp(c.VaporPressureEquation, c.Vapor_Pressure_Constant_A, c.Vapor_Pressure_Constant_B,
                c.Vapor_Pressure_Constant_C, c.Vapor_Pressure_Constant_D, c.Vapor_Pressure_Constant_E, temperature, c.Critical_Temperature);
            Assert.That(p, Is.EqualTo(expected).Within(1.0).Percent);
        }

        /// <summary>The database has 1-butene twice, from ChemSep and from CoolProp, and the models need the same data in both.</summary>
        [Test]
        public void TheTwoEntriesOfButeneHaveTheSameModelParameters()
        {
            var fs = new DWSIM.DynamicRunner.Flowsheet(null, null);
            fs.Init();
            fs.AddCompound("1-butene");
            var chemsep = fs.SelectedCompounds["1-butene"];
            var coolprop = CoolPropButene();
            Assert.That(coolprop.UNIQUAC_R, Is.EqualTo(chemsep.UNIQUAC_R).And.GreaterThan(0.0));
            Assert.That(coolprop.UNIQUAC_Q, Is.EqualTo(chemsep.UNIQUAC_Q).And.GreaterThan(0.0));
            string Groups(System.Collections.SortedList g) => string.Join(" ", g.Keys.Cast<object>().Select(k => k + "x" + g[k]));
            Assert.That(Groups(coolprop.UNIFACGroups), Is.EqualTo(Groups(chemsep.UNIFACGroups)).And.Not.Empty);
            Assert.That(Groups(coolprop.MODFACGroups), Is.EqualTo(Groups(chemsep.MODFACGroups)).And.Not.Empty);
            Assert.That(Groups(coolprop.NISTMODFACGroups), Is.EqualTo(Groups(chemsep.NISTMODFACGroups)).And.Not.Empty);
        }
    }
}
