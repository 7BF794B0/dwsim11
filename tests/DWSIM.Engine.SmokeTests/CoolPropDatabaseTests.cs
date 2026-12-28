//    The compounds of the CoolProp database against CoolProp.
//
//    coolprop-reference.csv has values that CoolProp 7.2.0 calculates: vapor pressure and the liquid properties at
//    saturation, the heat capacity of the ideal gas, and the transport properties of the vapor at low pressure, each one
//    at three temperatures (K, Pa, kJ/[kg.K], kg/m3, Pa.s and W/[m.K]). The correlations used to be wrong for nearly
//    every compound, because their data had been paired with the wrong temperatures.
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
using System.Globalization;
using System.IO;
using System.Linq;
using DWSIM.Thermodynamics.BaseClasses;
using DWSIM.Thermodynamics.CompoundEditing;
using NUnit.Framework;

namespace DWSIM.Engine.SmokeTests
{
    [TestFixture]
    public class CoolPropDatabaseTests
    {
        private Dictionary<string, ConstantProperties> _compounds = null!;
        private List<string[]> _reference = null!;

        [OneTimeSetUp]
        public void Load()
        {
            using var db = new DWSIM.Thermodynamics.Databases.CoolProp();
            db.Load();
            _compounds = db.Transfer().ToDictionary(c => c.Name);
            _reference = File.ReadAllLines(Path.Combine(TestContext.CurrentContext.TestDirectory, "coolprop-reference.csv")).Skip(1).Select(l => l.Split(',')).ToList();
        }

        // largest deviation allowed, %
        [TestCase("psat", 1.5)]
        [TestCase("cpig", 3.0)]
        [TestCase("cpl", 3.5)]
        [TestCase("rhol", 0.5)]
        [TestCase("mul", 4.0)]
        [TestCase("kl", 0.5)]
        [TestCase("muv", 1.5)]
        [TestCase("kv", 9.0)]
        public void TheCorrelationsFollowCoolProp(string property, double tolerance)
        {
            string message = "";
            var wrong = new List<string>();
            int count = 0;
            foreach (var row in _reference.Where(r => r[1] == property))
            {
                var c = _compounds[row[0]];
                double T = double.Parse(row[2], CultureInfo.InvariantCulture), expected = double.Parse(row[3], CultureInfo.InvariantCulture);
                double value = property switch
                {
                    "psat" => c.GetVaporPressure(T, ref message),
                    "cpig" => c.GetIdealGasHeatCapacity(T, ref message),
                    "cpl" => c.GetLiquidHeatCapacity(T, ref message),
                    "rhol" => c.GetLiquidDensity(T, ref message),
                    "mul" => c.GetLiquidViscosity(T, ref message),
                    "kl" => c.GetLiquidThermalConductivity(T, ref message),
                    "muv" => c.GetVaporViscosity(T, ref message),
                    _ => c.GetVaporThermalConductivity(T, ref message)
                };
                count++;
                if (!(Math.Abs(value / expected - 1.0) * 100.0 <= tolerance)) wrong.Add($"{row[0]} at {T:F1} K: {value:G5}, CoolProp {expected:G5}");
            }
            Assert.That(count, Is.GreaterThan(100));
            Assert.That(wrong, Is.Empty, string.Join(Environment.NewLine, wrong));
        }

        [Test]
        public void TheVaporPressureMeetsTheBoilingAndCriticalPoints()
        {
            string message = "";
            foreach (var c in _compounds.Values)
            {
                Assert.That(c.GetVaporPressure(c.Critical_Temperature, ref message), Is.EqualTo(c.Critical_Pressure).Within(3.0).Percent, c.Name);
                // CO2 and SF6 don't have a liquid at 1 atm, so their boiling point is at the triple point
                if (c.Name != "CarbonDioxide" && c.Name != "SulfurHexafluoride")
                    Assert.That(c.GetVaporPressure(c.Normal_Boiling_Point, ref message), Is.EqualTo(101325.0).Within(1.5).Percent, c.Name);
                Assert.That(c.HVap_A, Is.GreaterThan(0.0), c.Name);
            }
        }

        [TestCase("CarbonDioxide", -393.51, -394.37)]
        [TestCase("n-Butane", -125.79, -16.70)]
        [TestCase("1-Butene", -0.50, 70.41)]
        [TestCase("Deuterium", 0.0, 0.0)]
        public void TheFormationDataComeFromChemSep(string name, double enthalpy, double gibbs)
        {
            // kJ/mol; an element in its reference state has zero
            var c = _compounds[name];
            Assert.That(c.IG_Enthalpy_of_Formation_25C * c.Molar_Weight / 1000.0, Is.EqualTo(enthalpy).Within(0.01));
            Assert.That(c.IG_Gibbs_Energy_of_Formation_25C * c.Molar_Weight / 1000.0, Is.EqualTo(gibbs).Within(0.01));
        }

        [Test]
        public void AReactorWarnsAboutACompoundWithoutTheEnthalpyOfFormation()
        {
            Assert.That(CompoundValidator.LacksEnthalpyOfFormation(_compounds["R134a"]), Is.True);
            Assert.That(CompoundValidator.LacksEnthalpyOfFormation(_compounds["n-Butane"]), Is.False);
            Assert.That(CompoundValidator.LacksEnthalpyOfFormation(_compounds["Deuterium"]), Is.False);

            foreach (bool known in new[] { true, false })
            {
                var fs = DWSIM.Automation.FluentAPI.Flowsheet.Create("warning").WithCompounds("Isobutane", "N-butane").WithPropertyPackage("Peng-Robinson (PR)");
                var product = (ConstantProperties)fs.Inner.SelectedCompounds["Isobutane"];
                double saved = product.IG_Enthalpy_of_Formation_25C;
                string db = product.OriginalDB;
                if (!known) { product.IG_Enthalpy_of_Formation_25C = 0.0; product.OriginalDB = "User"; }
                try
                {
                    var messages = new List<string>();
                    fs.Inner.SetMessageListener((text, type) => messages.Add(text));
                    var orders = new Dictionary<string, double> { { "N-butane", -1.0 }, { "Isobutane", 1.0 } };
                    fs.ReactionSet("DefaultSet").Add(fs.DefineConversionReaction("Isomerization", orders, "N-butane", "Vapor", "50"));
                    var feed = fs.AddMaterialStream("Feed").WithTemperature(DWSIM.Automation.FluentAPI.Q.Kelvin(400.0)).WithPressure(DWSIM.Automation.FluentAPI.Q.Atm(1.0)).SetCompoundMolarFlow("N-butane", 10.0);
                    fs.AddConversionReactor("R-1").ConnectFeed(feed, 0).ConnectProduct(fs.AddMaterialStream("Gas"), 0).ConnectProduct(fs.AddMaterialStream("Liquid"), 1)
                        .ConnectEnergyFeed(fs.AddEnergyStream("Q"), 1);
                    fs.TrySolve();
                    Assert.That(messages.Count(m => m.Contains("enthalpy of formation") && m.Contains("Isobutane")), known ? Is.EqualTo(0) : Is.GreaterThan(0), string.Join(Environment.NewLine, messages));
                }
                finally { product.IG_Enthalpy_of_Formation_25C = saved; product.OriginalDB = db; }
            }
        }
    }
}
