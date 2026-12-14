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

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using DWSIM.Automation.DynamicRunner.CompoundCreator;
using DWSIM.Automation.DynamicRunner.Wizards;
using DWSIM.Interfaces;
using DWSIM.GlobalSettings;
using DWSIM.Thermodynamics.BaseClasses;
using DWSIM.Thermodynamics.CompoundEditing;
using NUnit.Framework;

namespace DWSIM.Engine.SmokeTests
{
    /// <summary>
    /// The engine of the Compound Creator: the estimates against those of the classic creator (a table that a harness
    /// took from the classic window and that lives in the Validation folder of the engine), the fits, the kinds of
    /// compound, and the study files of the classic creator, JSON and binary.
    /// </summary>
    [TestFixture]
    public class CompoundCreatorTests
    {
        [OneTimeSetUp]
        public void Setup()
        {
            Settings.AutomationMode = true;
            Settings.InspectorEnabled = false;
            Settings.CultureInfo = "en";
            FlowsheetBase.FlowsheetBase.AddPropPacks();
        }

        private static DWSIM.DynamicRunner.Flowsheet _fs;

        private static DWSIM.DynamicRunner.Flowsheet Flowsheet()
        {
            if (_fs != null) return _fs;
            _fs = new DWSIM.DynamicRunner.Flowsheet(null, null);
            _fs.Init();
            return _fs;
        }

        private static ConstantProperties Databank(string name)
        {
            var fs = Flowsheet();
            var key = fs.AvailableCompounds.Keys.FirstOrDefault(k => string.Equals(k, name, StringComparison.OrdinalIgnoreCase));
            Assert.That(key, Is.Not.Null, name + " isn't in the databanks.");
            return (ConstantProperties)fs.AvailableCompounds[key];
        }

        internal static string ValidationDir()
        {
            var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null)
            {
                var p = Path.Combine(dir.FullName, "engine", "DWSIM.Automation.DynamicRunner", "CompoundCreator", "Validation");
                if (Directory.Exists(p)) return p;
                p = Path.Combine(dir.FullName, "external", "DWSIMCore", "engine", "DWSIM.Automation.DynamicRunner", "CompoundCreator", "Validation");
                if (Directory.Exists(p)) return p;
                dir = dir.Parent;
            }
            Assert.Ignore("The validation folder of the Compound Creator wasn't found.");
            return null;
        }

        /// <summary>A study of a databank compound from its UNIFAC groups, with every Calc flag set.</summary>
        private static CompoundCreatorCase StudyFromGroups(ConstantProperties db)
        {
            var c = new CompoundCreatorCase();
            c.cp.Name = db.Name;
            foreach (DictionaryEntry e in db.UNIFACGroups) c.cp.UNIFACGroups[Convert.ToString(e.Key, CultureInfo.InvariantCulture)] = Convert.ToInt32(e.Value);
            return c;
        }

        private static readonly string[] Columns =
            { "MW", "Tb", "Tc", "Pc", "Zc", "ZRa", "w", "DHf", "DGf", "Tf", "Hf", "CSAF", "CSSP", "CSLV", "CpA", "CpB", "CpC", "CpD" };

        private static double[] Values(ConstantProperties c) => new[]
        {
            c.Molar_Weight, c.Normal_Boiling_Point, c.Critical_Temperature, c.Critical_Pressure, c.Critical_Compressibility, c.Z_Rackett,
            c.Acentric_Factor, c.IG_Enthalpy_of_Formation_25C, c.IG_Gibbs_Energy_of_Formation_25C, c.TemperatureOfFusion, c.EnthalpyOfFusionAtTf,
            c.Chao_Seader_Acentricity, c.Chao_Seader_Solubility_Parameter, c.Chao_Seader_Liquid_Molar_Volume,
            c.Ideal_Gas_Heat_Capacity_Const_A, c.Ideal_Gas_Heat_Capacity_Const_B, c.Ideal_Gas_Heat_Capacity_Const_C, c.Ideal_Gas_Heat_Capacity_Const_D
        };

        /// <summary>
        /// The estimates of the engine match those of the classic creator. The classic window rounds every value it
        /// shows to two decimals and reads it back, so the values that depend on others (Tc on Tb, the acentric factor on
        /// Tb, Tc and Pc) carry that rounding; the engine keeps all the digits.
        /// </summary>
        [Test]
        public void EstimatesMatchTheClassicCreator()
        {
            var path = Path.Combine(ValidationDir(), "classic-baseline.csv");
            var lines = File.ReadAllLines(path).Skip(1).Select(l => l.Split(',')).Where(f => f[1] == "classic").ToList();
            Assert.That(lines.Count, Is.GreaterThanOrEqualTo(20));
            var failures = new List<string>();
            var sb = new StringBuilder("name,quantity,classic,engine\n");
            foreach (var f in lines)
            {
                var c = StudyFromGroups(Databank(f[0]));
                CompoundBuilder.EstimateConstants(c);
                var engine = Values(c.cp);
                for (var i = 0; i < Columns.Length; i++)
                {
                    var classic = double.Parse(f[i + 2], CultureInfo.InvariantCulture);
                    var e = engine[i];
                    sb.AppendLine(string.Join(",", f[0], Columns[i], classic.ToString("R", CultureInfo.InvariantCulture), e.ToString("R", CultureInfo.InvariantCulture)));
                    // the polynomial of the heat capacity goes through the window without rounding
                    var tol = Columns[i].StartsWith("Cp") ? 1e-9 * Math.Max(1, Math.Abs(classic)) : 0.0101 + 0.006 * Math.Abs(classic);
                    if (Math.Abs(e - classic) > tol) failures.Add(string.Format(CultureInfo.InvariantCulture, "{0} {1}: classic {2}, engine {3}", f[0], Columns[i], classic, e));
                }
                Assert.That(c.cp.Formula, Is.EqualTo(f[f.Length - 1]), f[0] + " formula");
            }
            var outDir = Environment.GetEnvironmentVariable("COMPOUND_CREATOR_VALIDATION_DIR");
            if (!string.IsNullOrEmpty(outDir)) File.WriteAllText(Path.Combine(outDir, "engine-vs-classic.csv"), sb.ToString());
            Assert.That(failures, Is.Empty, string.Join(Environment.NewLine, failures));
        }

        /// <summary>
        /// The table of the two Joback implementations against the databanks: the one of the creator (groups from the
        /// UNIFAC subgroups) and the one of the pure compound database (groups from the SMILES). Written only when
        /// COMPOUND_CREATOR_VALIDATION_DIR is set.
        /// </summary>
        [Test]
        public void JobackImplementationsAgainstTheDatabanks()
        {
            var outDir = Environment.GetEnvironmentVariable("COMPOUND_CREATOR_VALIDATION_DIR");
            if (string.IsNullOrEmpty(outDir)) Assert.Ignore("Set COMPOUND_CREATOR_VALIDATION_DIR to write the table.");
            var names = File.ReadAllLines(Path.Combine(ValidationDir(), "classic-baseline.csv")).Skip(1).Select(l => l.Split(',')).Where(f => f[1] == "databank").Select(f => f[0]).ToList();
            var sb = new StringBuilder("name,quantity,databank,creator,puredata,creator_smiles\n");
            var est = new DWSIM.PureCompoundData.Estimation.Joback.JobackEstimator();
            foreach (var n in names)
            {
                var db = Databank(n);
                var c = StudyFromGroups(db);
                CompoundBuilder.EstimateConstants(c);
                var inputs = new DWSIM.PureCompoundData.Estimation.CompoundInputs { Smiles = db.SMILES };
                var frag = string.IsNullOrEmpty(db.SMILES) ? null : DWSIM.PureCompoundData.Fragmentation.SmilesFragmenter.Fragment(db.SMILES, DWSIM.PureCompoundData.Fragmentation.GroupDefinitions.Joback);
                if (frag != null && frag.IsComplete) foreach (var g in frag.Groups) inputs.JobackGroups[g.Key] = g.Value;
                var r = est.Estimate(inputs);
                var cs = new CompoundCreatorCase();
                cs.cp.Name = db.Name;
                cs.cp.SMILES = db.SMILES;
                var fromSmiles = CompoundBuilder.GroupsFromSmiles(cs);
                CompoundBuilder.EstimateConstants(cs);
                double S(Func<ConstantProperties, double> f) => fromSmiles.Joback ? f(cs.cp) : double.NaN;
                double Get(string k) => r.Values.TryGetValue(k, out var v) ? v : double.NaN;
                void Row(string q, double d, double a, double b, double e) =>
                    sb.AppendLine(string.Join(",", n, q, d.ToString("R", CultureInfo.InvariantCulture), a.ToString("R", CultureInfo.InvariantCulture), b.ToString("R", CultureInfo.InvariantCulture), e.ToString("R", CultureInfo.InvariantCulture)));
                Row("Tb", db.Normal_Boiling_Point, c.cp.Normal_Boiling_Point, Get("Tb"), S(x => x.Normal_Boiling_Point));
                Row("Tc", db.Critical_Temperature, c.cp.Critical_Temperature, Get("Tc"), S(x => x.Critical_Temperature));
                Row("Pc", db.Critical_Pressure, c.cp.Critical_Pressure, Get("Pc"), S(x => x.Critical_Pressure));
                Row("w", db.Acentric_Factor, c.cp.Acentric_Factor, double.NaN, S(x => x.Acentric_Factor));
                Row("Tf", db.TemperatureOfFusion, c.cp.TemperatureOfFusion, Get("Tm"), S(x => x.TemperatureOfFusion));
                Row("MW", db.Molar_Weight, c.cp.Molar_Weight, double.NaN, S(x => x.Molar_Weight));
            }
            File.WriteAllText(Path.Combine(outDir, "joback-vs-databank.csv"), sb.ToString());
        }

        [Test]
        public void ReadsAJsonStudyOfTheClassicCreator()
        {
            // the shape that the classic window wrote: ArrayLists of arrays, and its system of units
            var json = "{\"Filename\":\"x.dwcsd2\",\"cp\":{\"Name\":\"MyCompound\",\"Molar_Weight\":100.0,\"Critical_Temperature\":600.0," +
                       "\"UNIFACGroups\":{\"1\":2,\"2\":4}},\"database\":\"\",\"su\":{\"Name\":\"SI\",\"temperature\":\"K\",\"pressure\":\"Pa\"}," +
                       "\"CalcTC\":false,\"RegressPVAP\":true,\"JobackGroups\":[[0,1]],\"DataPVAP\":[[300.0,1000.0],[350.0,9000.0]]," +
                       "\"AdditionalAtoms\":[],\"DataRoS\":null}";
            var c = CompoundStudyFile.Read(Encoding.UTF8.GetBytes(json));
            Assert.That(c.cp.Name, Is.EqualTo("MyCompound"));
            Assert.That(c.CalcTC, Is.False);
            Assert.That(c.Mode(TDepProperty.VaporPressure), Is.EqualTo(TDepMode.Regression));
            Assert.That(c.DataPVAP.Count, Is.EqualTo(2));
            Assert.That(c.DataPVAP[1][1], Is.EqualTo(9000.0));
            Assert.That(c.JobackGroups[0], Is.EqualTo(new[] { 0, 1 }));
            Assert.That(c.DataRoS, Is.Not.Null);
            Assert.That(CompoundBuilder.CountOf(c.cp.UNIFACGroups, "2"), Is.EqualTo(4));
            var back = CompoundStudyFile.Read(Encoding.UTF8.GetBytes(CompoundStudyFile.ToJson(c)));
            Assert.That(back.cp.Critical_Temperature, Is.EqualTo(600.0));
        }

        [Test]
        public void ReadsABinaryStudyOfTheClassicCreator()
        {
            // written by the classic creator's own class with the binary formatter of .NET Framework
            var c = CompoundStudyFile.Load(Path.Combine(ValidationDir(), "legacy-study.dwcsd"));
            Assert.That(c.cp.Name, Is.EqualTo("Legacy Ethanol"));
            Assert.That(c.cp.Critical_Pressure, Is.EqualTo(6148000.0));
            Assert.That(c.cp.VaporPressureEquation, Is.EqualTo("101"));
            Assert.That(c.cp.Vapor_Pressure_Constant_B, Is.EqualTo(-7164.3));
            Assert.That(CompoundBuilder.CountOf(c.cp.UNIFACGroups, "15"), Is.EqualTo(1));
            Assert.That(c.CalcTC, Is.False);
            Assert.That(c.Mode(TDepProperty.VaporPressure), Is.EqualTo(TDepMode.Coefficients));
            Assert.That(c.DataPVAP.Count, Is.EqualTo(2));
            Assert.That(c.DataPVAP[1][1], Is.EqualTo(37000.0));
            Assert.That(c.JobackGroups.Count, Is.EqualTo(1));
            Assert.That(c.JobackGroups[0], Is.EqualTo(new[] { 0, 2 }));
        }

        /// <summary>Each fit reproduces points taken from a databank compound's own equations.</summary>
        [TestCase(TDepProperty.VaporPressure, "VaporPressure", 280.0, 500.0, 1.0)]
        [TestCase(TDepProperty.LiquidViscosity, "LiquidViscosity", 280.0, 450.0, 5.0)]
        [TestCase(TDepProperty.LiquidDensity, "LiquidDensity", 280.0, 450.0, 1.0)]
        [TestCase(TDepProperty.LiquidCp, "LiquidHeatCapacity", 280.0, 450.0, 1.0)]
        [TestCase(TDepProperty.IdealGasCp, "IdealGasHeatCapacity", 300.0, 1000.0, 1.0)]
        [TestCase(TDepProperty.LiquidThermalConductivity, "LiquidThermalConductivity", 280.0, 450.0, 1.0)]
        public void FitsReproduceTheDatabank(TDepProperty p, string block, double tmin, double tmax, double maxAard)
        {
            var db = Databank("Toluene");
            var c = StudyFromGroups(db);
            c.CalcMW = false; c.CalcTC = false; c.CalcPC = false; c.CalcZC = false; c.CalcNBP = false; c.CalcAF = false;
            c.cp.Molar_Weight = db.Molar_Weight;
            c.cp.Critical_Temperature = db.Critical_Temperature;
            c.cp.Critical_Pressure = db.Critical_Pressure;
            c.cp.Critical_Compressibility = db.Critical_Compressibility;
            var blk = CompoundPropertyDescriptors.BlockByKey(block);
            // the creator keeps the data in kJ/(kg.K) for the heat capacities; the editor's evaluator gives SI too
            foreach (var pt in blk.Sample(db, tmin, tmax, 12)) c.Data(p).Add(new[] { pt.T, pt.Y });
            c.SetMode(p, TDepMode.Regression);
            var r = CompoundBuilder.Fit(c, p);
            Assert.That(r.Succeeded, Is.True, r.Message);
            CompoundBuilder.ApplyFit(c, p, r);
            c.cp.OriginalDB = "User";
            var back = blk.Sample(c.cp, tmin, tmax, 12);
            var orig = blk.Sample(db, tmin, tmax, 12);
            var aard = back.Zip(orig, (a, b) => Math.Abs(a.Y - b.Y) / Math.Abs(b.Y) * 100).Average();
            Assert.That(aard, Is.LessThan(maxAard), $"{p}: {aard:0.###} %");
        }

        [Test]
        public void BuildsAMoleculeFromItsGroups()
        {
            var c = StudyFromGroups(Databank("Ethanol"));
            c.cp.Name = "My Ethanol";
            var cp = CompoundBuilder.Build(c);
            Assert.That(cp.Name, Is.EqualTo("My Ethanol"));
            Assert.That(cp.OriginalDB, Is.EqualTo("User"));
            Assert.That(cp.Formula, Is.EqualTo("C2H6O"));
            Assert.That(cp.Molar_Weight, Is.EqualTo(46.07).Within(0.01));
            Assert.That(cp.IdealgasCpEquation, Is.EqualTo("4"));
            Assert.That(cp.UNIQUAC_R, Is.GreaterThan(0));
            Assert.That(cp.Critical_Volume, Is.GreaterThan(0));
            Assert.That(cp, Is.Not.SameAs(c.cp));
            var issues = CompoundBuilder.Check(c, cp);
            Assert.That(issues.Any(i => i.Key == "UNIFACGroups"), Is.False);
        }

        [Test]
        public void KnownPropertiesWithoutStructureKeepTheirValues()
        {
            var c = new CompoundCreatorCase();
            c.cp.Name = "Pseudo";
            c.CalcMW = c.CalcTC = c.CalcPC = c.CalcNBP = false;
            c.cp.Molar_Weight = 150; c.cp.Critical_Temperature = 650; c.cp.Critical_Pressure = 2.5e6; c.cp.Normal_Boiling_Point = 450;
            var cp = CompoundBuilder.Build(c);
            Assert.That(cp.Critical_Temperature, Is.EqualTo(650));
            Assert.That(cp.Molar_Weight, Is.EqualTo(150));
            // the acentric factor follows from Tb, Tc and Pc
            Assert.That(cp.Acentric_Factor, Is.GreaterThan(0.2).And.LessThan(0.8));
            Assert.That(cp.Chao_Seader_Liquid_Molar_Volume, Is.GreaterThan(0));
        }

        [Test]
        public void BuildsASolidABiomassAndABlackOil()
        {
            var s = new CompoundCreatorCase { Kind = CompoundKinds.Solid };
            s.cp.Name = "Catalyst"; s.cp.Molar_Weight = 60; s.Solid.Density = 2500; s.Solid.HeatCapacity = 0.9;
            var solid = CompoundBuilder.Build(s);
            Assert.That(solid.IsSolid, Is.True);
            Assert.That(solid.SolidDensityAtTs, Is.EqualTo(2500));
            Assert.That(solid.Solid_Heat_Capacity_Const_A, Is.EqualTo(0.9 * 1000 * 60).Within(1e-9));

            var b = new CompoundCreatorCase { Kind = CompoundKinds.Biomass };
            b.cp.Name = "Yeast"; b.Biomass.Formula = "CH1.8O0.5N0.2";
            var bio = CompoundBuilder.Build(b);
            Assert.That(bio.Name, Is.EqualTo("Yeast"));
            Assert.That(bio.Molar_Weight, Is.EqualTo(24.6).Within(0.2));

            var o = new CompoundCreatorCase { Kind = CompoundKinds.BlackOil };
            o.cp.Name = "Field Oil"; o.BlackOil.API = 28; o.BlackOil.GOR = 120;
            var oil = CompoundBuilder.Build(o);
            Assert.That(oil.IsBlackOil, Is.True);
            Assert.That(oil.Name, Is.EqualTo("Field Oil"));
        }

        /// <summary>The groups that the creator finds in the SMILES of the databank compounds are the groups of the databanks.</summary>
        [Test]
        public void GroupsFromTheSmilesMatchTheDatabanks()
        {
            var names = File.ReadAllLines(Path.Combine(ValidationDir(), "classic-baseline.csv")).Skip(1).Select(l => l.Split(',')).Where(f => f[1] == "databank").Select(f => f[0]).ToList();
            var sb = new StringBuilder("name,smiles,databank UNIFAC,SMILES UNIFAC,databank Dortmund,SMILES Dortmund\n");
            int unifacOk = 0, modfacOk = 0, modfacTotal = 0;
            string Groups(SortedList g) => string.Join(" ", g.Keys.Cast<object>().Select(k => Convert.ToString(k, CultureInfo.InvariantCulture) + ":" + Convert.ToString(g[k], CultureInfo.InvariantCulture)).OrderBy(x => x));
            foreach (var n in names)
            {
                var db = Databank(n);
                var c = new CompoundCreatorCase();
                c.cp.SMILES = db.SMILES;
                CompoundBuilder.GroupsFromSmiles(c);
                var u1 = Groups(db.UNIFACGroups); var u2 = Groups(c.cp.UNIFACGroups);
                var m1 = Groups(db.MODFACGroups); var m2 = Groups(c.cp.MODFACGroups);
                if (u1 == u2) unifacOk++;
                if (db.MODFACGroups.Count > 0) { modfacTotal++; if (m1 == m2) modfacOk++; }
                sb.AppendLine(string.Join(",", n, db.SMILES, u1, u2, m1, m2));
            }
            var outDir = Environment.GetEnvironmentVariable("COMPOUND_CREATOR_VALIDATION_DIR");
            if (!string.IsNullOrEmpty(outDir)) File.WriteAllText(Path.Combine(outDir, "groups-from-smiles.csv"), sb.ToString());
            TestContext.WriteLine($"UNIFAC {unifacOk}/{names.Count}, Dortmund {modfacOk}/{modfacTotal}");
            Assert.That(unifacOk, Is.GreaterThanOrEqualTo(names.Count - 2), sb.ToString());
        }

        /// <summary>
        /// A record of the ChEDL Thermo and ChemSep databanks gives the same curves once the creator marks it as a
        /// User compound, because its equations are converted to the units of a User compound.
        /// </summary>
        [TestCase("ChEDL Thermo")]
        [TestCase("ChemSep")]
        public void ConversionToAUserCompoundKeepsTheCurves(string origin)
        {
            var sources = Flowsheet().AvailableCompounds.Values.OfType<ConstantProperties>()
                .Where(c => c.OriginalDB == origin && !c.IsIon && !c.IsSalt && c.Molar_Weight > 0 && c.Critical_Temperature > 0).Take(15).ToList();
            Assert.That(sources.Count, Is.GreaterThan(3), origin + " compounds; the databanks have " + string.Join(", ",
                Flowsheet().AvailableCompounds.Values.GroupBy(c => (c.OriginalDB ?? "") + "/" + (c.CurrentDB ?? "")).Select(g => g.Key + " " + g.Count())));
            var failures = new List<string>();
            var checkedCurves = 0;
            foreach (var src in sources)
            {
                var cp = CompoundEditor.BeginEdit(src);
                Assert.That(CompoundUnits.ConvertToUserOrigin(cp), Is.True, src.Name);
                Assert.That(cp.OriginalDB, Is.EqualTo("User"));
                foreach (var blk in CompoundPropertyDescriptors.Blocks)
                {
                    var range = blk.DefaultRange(src);
                    if (!(range.Tmax > range.Tmin)) continue;
                    List<CurvePoint> a, b;
                    try { a = blk.Sample(src, range.Tmin, range.Tmax, 9); b = blk.Sample(cp, range.Tmin, range.Tmax, 9); }
                    catch { continue; }
                    for (var i = 0; i < Math.Min(a.Count, b.Count); i++)
                    {
                        var y0 = a[i].Y; var y1 = b[i].Y;
                        if (double.IsNaN(y0) || double.IsInfinity(y0) || y0 == 0) continue;
                        checkedCurves++;
                        if (Math.Abs(y1 - y0) > 1e-6 * Math.Abs(y0))
                        {
                            failures.Add($"{src.Name} {blk.Key} at {a[i].T:0.#} K: {y0:G6} became {y1:G6}");
                            break;
                        }
                    }
                }
            }
            Assert.That(checkedCurves, Is.GreaterThan(50));
            Assert.That(failures, Is.Empty, string.Join(Environment.NewLine, failures.Take(20)));
        }

        /// <summary>The normal boiling point comes from boiling points that ThermoML gives at other pressures.</summary>
        [Test]
        public void NormalBoilingPointFromBoilingPointsAtOtherPressures()
        {
            // ethanol: ln P = a + b/T through (80 kPa, 345.4 K) and (120 kPa, 356.4 K)
            var tb = DWSIM.PureCompoundData.Builder.ConstantPropertiesBuilder.NormalBoilingPointFromPoints(new[] { (40000.0, 329.9), (80000.0, 345.4), (120000.0, 356.4) });
            Assert.That(tb, Is.EqualTo(351.4).Within(0.5));
            Assert.That(DWSIM.PureCompoundData.Builder.ConstantPropertiesBuilder.NormalBoilingPointFromPoints(new[] { (101500.0, 351.6), (101325.0, 351.44), (101000.0, 351.3) }), Is.EqualTo(351.44));
            // points that don't reach 1 atm don't give it
            Assert.That(DWSIM.PureCompoundData.Builder.ConstantPropertiesBuilder.NormalBoilingPointFromPoints(new[] { (20000.0, 315.6), (40000.0, 329.9) }), Is.Null);
            if (!PureCompoundImporter.DatabaseInstalled) return;
            var cand = PureCompoundImporter.Search("ethanol").FirstOrDefault();
            Assert.That(cand, Is.Not.Null);
            var cp = PureCompoundImporter.ToConstantProperties(PureCompoundImporter.Build(cand));
            Assert.That(cp.Normal_Boiling_Point, Is.EqualTo(351.4).Within(1.5), "ethanol from the local pure compound database");
        }

        // ---------------------------------------------------------------------
        // The wizard, without a window
        // ---------------------------------------------------------------------

        /// <summary>Goes through the visible steps as a window would: Entering on each step, and the checks before the next.</summary>
        private static void Walk(CompoundCreatorWizard s, Func<WizardStep, bool> stopAt, Action<WizardStep> onStep = null)
        {
            foreach (var st in s.Wizard.Steps)
            {
                if (!st.Visible()) continue;
                st.Entering?.Invoke();
                onStep?.Invoke(st);
                if (stopAt(st)) return;
                Assert.That(st.Check(), Is.Null, st.Title);
            }
        }

        private static WizardStep StepOf(CompoundCreatorWizard s, string fieldId) => s.Wizard.Steps.First(st => st.Fields.Any(f => f.Id == fieldId));

        private static string Temp() { var d = Path.Combine(Path.GetTempPath(), "dwsim-cc-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(d); return d; }

        [Test]
        public void WizardMakesAMoleculeFromItsSmiles()
        {
            var dir = Temp();
            var s = CompoundCreatorWizard.Create(Flowsheet().AvailableCompounds);
            var w = s.Wizard;
            Assert.That(w.Steps[0].Check(), Is.Null);
            Walk(s, st => st.Fields.Any(f => f.Id == CompoundCreatorWizard.SmilesId), st =>
            {
                if (st.Fields.Any(f => f.Id == CompoundCreatorWizard.NameId))
                {
                    var name = (WizardTextField)w.Field(CompoundCreatorWizard.NameId);
                    name.Value = "Ethanol"; name.RaiseChanged();
                    Assert.That(st.Check(), Is.Not.Null, "a databank compound has that name");
                    name.Value = "My Ethanol"; name.RaiseChanged();
                }
            });
            var smiles = (WizardTextField)w.Field(CompoundCreatorWizard.SmilesId);
            smiles.Value = "CCO"; smiles.RaiseChanged();
            var find = ((WizardActionField)w.Field(CompoundCreatorWizard.StructureActionsId)).Actions[0];
            find.Run(new WizardActionContext()).Wait();
            Assert.That(s.Study.cp.UNIFACGroups.Count, Is.GreaterThan(0));
            Assert.That(s.Study.StructureJoback.Count, Is.GreaterThan(0));
            Assert.That(s.Study.cp.MODFACGroups.Count, Is.GreaterThan(0), "the primary alcohol group of the fragmenter maps to DWSIM's OH");
            StepOf(s, CompoundCreatorWizard.ConstantsId).Entering();
            Assert.That(s.Study.cp.Molar_Weight, Is.EqualTo(46.07).Within(0.01));
            Assert.That(s.Study.cp.Critical_Temperature, Is.GreaterThan(400));
            // a value the user types is kept, and the acentric factor follows it
            var t = w.Table(CompoundCreatorWizard.ConstantsId);
            var tcRow = t.Rows.FindIndex(r => (string)r[1] == "Critical temperature");
            var w0 = s.Study.cp.Acentric_Factor;
            t.Rows[tcRow][2] = "240";   // °C
            t.RaiseCellChanged(tcRow, 2);
            Assert.That(s.Study.cp.Critical_Temperature, Is.EqualTo(513.15).Within(1e-6));
            Assert.That(s.Study.CalcTC, Is.False);
            Assert.That(s.Study.cp.Acentric_Factor, Is.Not.EqualTo(w0));
            // a fit of the vapor pressure to points
            var tdep = StepOf(s, CompoundCreatorWizard.PointsId);
            tdep.Entering();
            var mode = (WizardChoiceField)w.Field(CompoundCreatorWizard.ModeId);
            mode.Value = "regression"; mode.RaiseChanged();
            var pts = w.Table(CompoundCreatorWizard.PointsId);
            foreach (var (T, P) in new[] { (300.0, 8800.0), (320.0, 25000.0), (340.0, 61000.0), (351.4, 101325.0), (370.0, 220000.0) })
                pts.Rows.Add(new object[] { T, P });
            pts.RaiseCellChanged(0, 0);
            Assert.That(s.Study.DataPVAP.Count, Is.EqualTo(5));
            ((WizardActionField)w.Field(CompoundCreatorWizard.PointActionsId)).Actions[0].Run(new WizardActionContext()).Wait();
            Assert.That(s.Study.cp.VaporPressureEquation, Is.EqualTo("101"));
            Assert.That(tdep.Check(), Is.Null);
            var chart = ((WizardChartField)w.Field(CompoundCreatorWizard.TDepChartId)).Build();
            Assert.That(chart.Series.Count, Is.EqualTo(2));
            StepOf(s, CompoundCreatorWizard.IssuesId).Entering();
            Assert.That(w.Table(CompoundCreatorWizard.IssuesId).Rows.Count, Is.GreaterThan(0));
            var use = StepOf(s, CompoundCreatorWizard.SaveJsonId);
            use.Entering();
            ((WizardCheckField)w.Field(CompoundCreatorWizard.SaveJsonId)).Value = true;
            ((WizardFileField)w.Field(CompoundCreatorWizard.JsonOutId)).Value = Path.Combine(dir, "my.json");
            ((WizardCheckField)w.Field(CompoundCreatorWizard.SaveStudyId)).Value = true;
            ((WizardFileField)w.Field(CompoundCreatorWizard.StudyFileId)).Value = Path.Combine(dir, "my.dwcsd2");
            Assert.That(use.Check(), Is.Null);
            Assert.That(w.Finishing(), Is.Null, string.Join(";", s.Report));
            var cp = CompoundEditor.LoadJson(Path.Combine(dir, "my.json"));
            Assert.That(cp.Name, Is.EqualTo("My Ethanol"));
            Assert.That(cp.Critical_Temperature, Is.EqualTo(513.15).Within(1e-6));
            Assert.That(cp.VaporPressureEquation, Is.EqualTo("101"));
            // the study opens again with what the user did
            var again = CompoundCreatorWizard.Create(Flowsheet().AvailableCompounds, null, null, Path.Combine(dir, "my.dwcsd2"));
            Assert.That(again.Study.cp.Name, Is.EqualTo("My Ethanol"));
            Assert.That(again.Study.DataPVAP.Count, Is.EqualTo(5));
            Assert.That(again.Study.Mode(TDepProperty.VaporPressure), Is.EqualTo(TDepMode.Regression));
        }

        [Test]
        public void WizardCopiesADatabankCompoundIntoASimulation()
        {
            var fs = new DWSIM.DynamicRunner.Flowsheet(null, null);
            fs.Init();
            var s = CompoundCreatorWizard.Create(fs.AvailableCompounds, fs, start: CompoundCreatorWizard.StartCopy);
            var w = s.Wizard;
            Assert.That(w.Steps[0].Check(), Is.Null);
            var copy = w.Pick(CompoundCreatorWizard.CopyId);
            copy.Value = fs.AvailableCompounds.Keys.First(k => k.Equals("Toluene", StringComparison.OrdinalIgnoreCase));
            copy.RaiseChanged();
            Assert.That(s.Study.cp.Name, Does.Contain("Toluene"));
            Assert.That(s.Study.CalcTC, Is.False, "the databank's Tc is kept");
            Walk(s, st => st.Fields.Any(f => f.Id == CompoundCreatorWizard.AddToSimulationId));
            Assert.That(w.Checked(CompoundCreatorWizard.AddToSimulationId), Is.True);
            Assert.That(w.Finishing(), Is.Null);
            Assert.That(fs.SelectedCompounds.ContainsKey(s.Study.cp.Name), Is.True);
            var live = fs.SelectedCompounds[s.Study.cp.Name];
            Assert.That(live.Critical_Temperature, Is.EqualTo(Databank("Toluene").Critical_Temperature).Within(1e-9));
        }

        [Test]
        public void WizardReadsAJsonCompoundAndABlackOil()
        {
            var dir = Temp();
            var json = Path.Combine(dir, "in.json");
            var src = CompoundEditor.BeginEdit(Databank("Benzene"));
            src.Name = "Benzene B";
            CompoundEditor.SaveToJson(src, json);
            var s = CompoundCreatorWizard.Create(Flowsheet().AvailableCompounds, start: CompoundCreatorWizard.StartSource, source: CompoundCreatorWizard.SourceJson);
            Assert.That(s.Wizard.Steps[0].Check(), Is.Null);
            var f = (WizardFileField)s.Wizard.Field(CompoundCreatorWizard.JsonFileId);
            f.Value = json; f.RaiseChanged();
            Assert.That(s.Study.cp.Name, Is.EqualTo("Benzene B"));
            Assert.That(StepOf(s, CompoundCreatorWizard.JsonFileId).Check(), Is.Null);

            var o = CompoundCreatorWizard.Create(Flowsheet().AvailableCompounds, start: CompoundCreatorWizard.StartBlackOil);
            Assert.That(o.Wizard.Steps[0].Check(), Is.Null);
            Assert.That(StepOf(o, CompoundCreatorWizard.SmilesId).Visible(), Is.False);
            Assert.That(StepOf(o, CompoundCreatorWizard.OilApiId).Visible(), Is.True);
            var name = (WizardTextField)o.Wizard.Field(CompoundCreatorWizard.NameId);
            name.Value = "Field Oil X"; name.RaiseChanged();
            StepOf(o, CompoundCreatorWizard.OilApiId).Entering();
            var api = (WizardNumberField)o.Wizard.Field(CompoundCreatorWizard.OilApiId);
            api.Value = 25; api.RaiseChanged();
            StepOf(o, CompoundCreatorWizard.SaveJsonId).Entering();
            Assert.That(o.Wizard.Checked(CompoundCreatorWizard.KeepId), Is.True, "a black oil is kept for the next sessions by default");
            ((WizardCheckField)o.Wizard.Field(CompoundCreatorWizard.KeepId)).Value = false;
            ((WizardCheckField)o.Wizard.Field(CompoundCreatorWizard.SaveJsonId)).Value = true;
            ((WizardFileField)o.Wizard.Field(CompoundCreatorWizard.JsonOutId)).Value = Path.Combine(dir, "oil.json");
            Assert.That(o.Wizard.Finishing(), Is.Null);
            var oil = CompoundEditor.LoadJson(Path.Combine(dir, "oil.json"));
            Assert.That(oil.IsBlackOil, Is.True);
            Assert.That(oil.Name, Is.EqualTo("Field Oil X"));
        }

        [Test]
        public void WizardOpensTheBinaryStudy()
        {
            var s = CompoundCreatorWizard.Create(Flowsheet().AvailableCompounds, null, null, Path.Combine(ValidationDir(), "legacy-study.dwcsd"));
            Assert.That(s.Study.cp.Name, Is.EqualTo("Legacy Ethanol"));
            Assert.That(((WizardTextField)s.Wizard.Field(CompoundCreatorWizard.NameId)).Value, Is.EqualTo("Legacy Ethanol"));
        }
    }
}
