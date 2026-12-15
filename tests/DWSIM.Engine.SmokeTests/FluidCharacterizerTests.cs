//    Copyright 2026 Daniel Wagner O. de Medeiros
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
using System.Text;
using DWSIM.Automation.DynamicRunner.Wizards;
using DWSIM.GlobalSettings;
using DWSIM.Interfaces;
using DWSIM.Thermodynamics.BaseClasses;
using DWSIM.Thermodynamics.Utilities.PetroleumCharacterization;
using NUnit.Framework;

namespace DWSIM.Engine.SmokeTests
{
    /// <summary>
    /// The engine of the Fluid Characterization wizard against the classic C7+ and distillation curve windows. A
    /// harness ran the same cases through the classic windows and wrote the table in the Validation folder; the cases
    /// that the fixes of the correlations don't touch have to match it, and the others have to be physical.
    /// </summary>
    [TestFixture]
    public class FluidCharacterizerTests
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
            var pr = new DWSIM.Thermodynamics.PropertyPackages.PengRobinsonPropertyPackage();
            _fs.PropertyPackages.Add(pr.UniqueID, pr);
            return _fs;
        }

        private static string ValidationDir()
        {
            var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null)
            {
                foreach (var root in new[] { dir.FullName, Path.Combine(dir.FullName, "external", "DWSIMCore") })
                {
                    var p = Path.Combine(root, "engine", "DWSIM.Thermodynamics", "PetroleumCharacterization", "Validation");
                    if (Directory.Exists(p)) return p;
                }
                dir = dir.Parent;
            }
            Assert.Ignore("The validation folder of the fluid characterization wasn't found.");
            return null;
        }

        // ---- the cases of the classic harness

        private static FluidCharacterizer Characterizer(string tc = "Riazi-Daubert (1985)", string pc = "Riazi-Daubert (1985)", string af = "Lee-Kesler (1976)",
                                                        string mw = "Winn (1956)", bool adjaf = false, bool adjzra = true)
        {
            var ch = new FluidCharacterizer { Flowsheet = Flowsheet(), IdNumber = 1000 };
            ch.Methods.Tc = tc; ch.Methods.Pc = pc; ch.Methods.AcentricFactor = af; ch.Methods.MW = mw;
            ch.Methods.AdjustAcentricFactor = adjaf; ch.Methods.AdjustRackett = adjzra;
            return ch;
        }

        private static CharacterizationResult Pc(int n, double mw = 0, double sg = 0, double tb = 0, double v1 = 0, double v2 = 0,
                                                 string tc = "Riazi-Daubert (1985)", string pc = "Riazi-Daubert (1985)", string af = "Lee-Kesler (1976)",
                                                 string mwm = "Winn (1956)", double[] pna = null, bool adjaf = false, bool adjzra = true,
                                                 (string, double)[] defined = null)
        {
            var ch = Characterizer(tc, pc, af, mwm, adjaf, adjzra);
            if (defined != null)
            {
                ch.Defined = new DefinedComposition();
                foreach (var d in defined) ch.Defined.Compounds.Add(new DefinedCompound { Name = d.Item1, Fraction = d.Item2 / 100 });
            }
            var input = new BulkFractionInput { NumberOfPseudocomponents = n, MW = mw, SG = sg, NBP = tb, V1 = v1, V2 = v2 };
            if (pna != null) { input.xP = pna[0]; input.xN = pna[1]; input.xA = pna[2]; }
            return ch.CharacterizeBulk(input);
        }

        private static readonly (double, double)[] Tbp = { (0.0, 310.0), (10.0, 370.0), (30.0, 450.0), (50.0, 540.0), (70.0, 630.0), (90.0, 750.0), (100.0, 850.0) };
        private static readonly (double, double)[] D86 = { (0.0, 420.0), (10.0, 445.0), (30.0, 465.0), (50.0, 480.0), (70.0, 497.0), (90.0, 520.0), (100.0, 545.0) };
        private static readonly (double, double)[] D1160 = { (0.0, 480.0), (10.0, 520.0), (30.0, 560.0), (50.0, 590.0), (70.0, 620.0), (90.0, 660.0), (100.0, 700.0) };
        private static readonly (double, double)[] D2887 = { (0.0, 330.0), (5.0, 350.0), (10.0, 370.0), (30.0, 430.0), (50.0, 480.0), (70.0, 530.0), (90.0, 600.0), (95.0, 630.0), (100.0, 680.0) };
        private static readonly double[] CurveMW = { 90.0, 120, 170, 240, 330, 480, 650 };
        private static readonly double[] CurveSG = { 0.68, 0.74, 0.80, 0.85, 0.89, 0.94, 0.98 };

        private static CharacterizationResult Dc(DistillationCurveType type, int basis, (double, double)[] curve, int cuts = 0, double[] tempcuts = null,
                                                 double[] mw = null, double[] sg = null, double[] v1 = null, double[] v2 = null, double kapi = 12,
                                                 string tc = "Riazi-Daubert (1985)", string pc = "Riazi-Daubert (1985)", string af = "Korsten (2000)",
                                                 string mwm = "Winn (1956)", string sgm = "Riazi-Al-Sahhaf (1996)", string viscm = "Abbott (1971)",
                                                 double bulkmw = 0, double bulkapi = 0, bool pna = false, bool d20 = false,
                                                 (string, double)[] light = null, bool lightInCurve = false)
        {
            var ch = Characterizer(tc, pc, af, mwm);
            ch.Methods.SG = sgm; ch.Methods.Viscosity = viscm;
            if (light != null)
            {
                ch.Defined = new DefinedComposition { Basis = basis == 1 ? "Mole" : basis == 2 ? "Mass" : "Volume", IncludedInCurve = lightInCurve };
                foreach (var d in light) ch.Defined.Compounds.Add(new DefinedCompound { Name = d.Item1, Fraction = d.Item2 / 100 });
            }
            double[] px = { 0.45, 0.35, 0.3, 0.25, 0.2, 0.15, 0.1, 0.1, 0.1 }, nx = { 0.35, 0.35, 0.35, 0.35, 0.35, 0.3, 0.3, 0.3, 0.3 };
            var input = new DistillationCurveInput { CurveType = type, Basis = (DistillationCurveBasis)basis, WatsonK = kapi, BulkMW = bulkmw, BulkAPI = bulkapi, SGAt20C = d20, NumberOfCuts = cuts };
            if (tempcuts != null) input.CutTemperatures.AddRange(tempcuts);
            for (int k = 0; k < curve.Length; k++)
            {
                var p = new DistillationCurvePoint { Fraction = curve[k].Item1 / 100, Temperature = curve[k].Item2 };
                if (mw != null) p.MW = mw[k];
                if (sg != null) p.SG = sg[k];
                if (v1 != null) { p.Viscosity1 = v1[k]; p.Viscosity2 = v2[k]; }
                if (pna) { p.xP = px[k]; p.xN = nx[k]; p.xA = 1 - px[k] - nx[k]; }
                input.Points.Add(p);
            }
            return ch.CharacterizeCurve(input);
        }

        private static readonly (string, double)[] Defined = { ("Methane", 5.0), ("Propane", 5.0), ("N-pentane", 10.0) };
        private static readonly (string, double)[] Light = { ("Methane", 1.0), ("Ethane", 2.0), ("Propane", 3.0), ("N-butane", 4.0) };

        private static Dictionary<string, Func<CharacterizationResult>> Cases() => new Dictionary<string, Func<CharacterizationResult>>
        {
            ["pc01"] = () => Pc(10, mw: 250, sg: 0.85),
            ["pc02"] = () => Pc(10, mw: 250, sg: 0.85, tb: 600),
            ["pc03"] = () => Pc(8, sg: 0.82),
            ["pc04"] = () => Pc(8, tb: 550),
            ["pc05"] = () => Pc(15, mw: 300, sg: 0.88, v1: 10e-6, v2: 3e-6, tc: "Lee-Kesler (1976)", pc: "Lee-Kesler (1976)", af: "Korsten (2000)"),
            ["pc06"] = () => Pc(1, mw: 200, sg: 0.8),
            ["pc07"] = () => Pc(10, mw: 250, sg: 0.85, tc: "Twu (1984)", pc: "Twu (1984)", pna: new[] { 0.5, 0.3, 0.2 }, adjaf: true),
            ["pc08"] = () => Pc(6, mw: 280, sg: 0.87, v1: 20e-6, v2: 4e-6, tc: "Farah (2006)", pc: "Farah (2006)", mwm: "Lee-Kesler (1974)"),
            ["pc09"] = () => Pc(10, mw: 220, sg: 0.83, tc: "Riazi (2005)", pc: "Riazi (2005)", mwm: "Riazi (1986)"),
            ["pc10"] = () => Pc(10, mw: 250, sg: 0.85, tc: "PNA-Weighted (Riazi)", pc: "PNA-Weighted (Riazi)"),
            ["pc11"] = () => Pc(10, mw: 250, sg: 0.85, defined: Defined),
            ["pc12"] = () => Pc(20, mw: 400, sg: 0.92, tb: 700, adjzra: false),
            ["dc01"] = () => Dc(DistillationCurveType.TBP, 0, Tbp, cuts: 10),
            ["dc02"] = () => Dc(DistillationCurveType.TBP, 0, Tbp, cuts: 8, mw: CurveMW, sg: CurveSG),
            ["dc03"] = () => Dc(DistillationCurveType.ASTMD86, 2, D86, cuts: 10),
            ["dc04"] = () => Dc(DistillationCurveType.ASTMD1160, 1, D1160, cuts: 6, kapi: 11.8),
            ["dc05"] = () => Dc(DistillationCurveType.ASTMD2887, 0, D2887, cuts: 12),
            ["dc06"] = () => Dc(DistillationCurveType.TBP, 0, Tbp, tempcuts: new[] { 400.0, 500.0, 600.0, 700.0 }),
            ["dc07"] = () => Dc(DistillationCurveType.TBP, 0, Tbp, cuts: 8, v1: new[] { 0.8e-6, 1.2e-6, 2.5e-6, 6e-6, 20e-6, 120e-6, 900e-6 },
                                v2: new[] { 0.5e-6, 0.7e-6, 1.1e-6, 2.2e-6, 5e-6, 18e-6, 80e-6 }, sgm: "Viscosity Data", mwm: "Farah (2006)"),
            ["dc08"] = () => Dc(DistillationCurveType.TBP, 0, Tbp, cuts: 10, bulkmw: 260, bulkapi: 30, tc: "Lee-Kesler (1976)", pc: "Lee-Kesler (1976)", af: "Lee-Kesler (1976)"),
            ["dc09"] = () => Dc(DistillationCurveType.TBP, 1, Tbp, cuts: 10, light: Light),
            ["dc10"] = () => Dc(DistillationCurveType.TBP, 0, Tbp, cuts: 10, pna: true, tc: "PNA-Weighted (Riazi)", pc: "PNA-Weighted (Riazi)"),
            ["dc11"] = () => Dc(DistillationCurveType.TBP, 0, Tbp, cuts: 10, viscm: "Beg-Amin (1979)", mwm: "Lee-Kesler (1974)", sg: CurveSG, d20: true),
            ["dc12"] = () => Dc(DistillationCurveType.TBP, 1, Tbp, cuts: 10, light: Light, lightInCurve: true),
        };

        /// <summary>
        /// The cases where a fix of a correlation or of the classic window changes the numbers. They are checked for
        /// physical values instead of against the classic table, and the README of the Validation folder says why.
        /// </summary>
        private static readonly HashSet<string> Fixed = new HashSet<string> { "pc04", "pc05", "pc06", "pc07", "pc08", "pc09", "dc07", "dc08", "dc11" };

        private static readonly string[] Compared = { "x", "MW", "NBP", "SG", "Tc", "Pc", "w", "Zc", "Vc", "ZRa", "PRVT", "SRKVT", "v1", "v2", "Hf", "Sf", "HVapA", "CSSP", "CSLV", "Kw", "n20", "xP", "xN", "xA" };

        private static Dictionary<string, double> Row(Compound c)
        {
            var p = (ConstantProperties)c.ConstantProperties;
            return new Dictionary<string, double>
            {
                ["x"] = c.MoleFraction.GetValueOrDefault(), ["MW"] = p.Molar_Weight, ["NBP"] = p.NBP.GetValueOrDefault(), ["SG"] = p.PF_SG.GetValueOrDefault(),
                ["Tc"] = p.Critical_Temperature, ["Pc"] = p.Critical_Pressure, ["w"] = p.Acentric_Factor, ["Zc"] = p.Critical_Compressibility,
                ["Vc"] = p.Critical_Volume, ["ZRa"] = p.Z_Rackett, ["PRVT"] = p.PR_Volume_Translation_Coefficient, ["SRKVT"] = p.SRK_Volume_Translation_Coefficient,
                ["v1"] = p.PF_v1.GetValueOrDefault(), ["v2"] = p.PF_v2.GetValueOrDefault(), ["vA"] = p.PF_vA.GetValueOrDefault(), ["vB"] = p.PF_vB.GetValueOrDefault(),
                ["Hf"] = p.IG_Enthalpy_of_Formation_25C, ["Sf"] = p.IG_Entropy_of_Formation_25C, ["HVapA"] = p.HVap_A,
                ["CSSP"] = p.Chao_Seader_Solubility_Parameter, ["CSLV"] = p.Chao_Seader_Liquid_Molar_Volume, ["Kw"] = p.PF_Watson_K.GetValueOrDefault(),
                ["n20"] = p.PF_n20.GetValueOrDefault(), ["xP"] = p.PF_xP.GetValueOrDefault(), ["xN"] = p.PF_xN.GetValueOrDefault(), ["xA"] = p.PF_xA.GetValueOrDefault(),
            };
        }

        private static List<Dictionary<string, string>> Classic()
        {
            var lines = File.ReadAllLines(Path.Combine(ValidationDir(), "classic-baseline.csv"));
            var head = lines[0].Split(',');
            return lines.Skip(1).Select(l => l.Split(',')).Where(f => f.Length == head.Length)
                        .Select(f => head.Zip(f, (h, v) => (h, v)).ToDictionary(t => t.h, t => t.v)).ToList();
        }

        private static double D(string s) => string.IsNullOrEmpty(s) ? 0 : double.Parse(s, CultureInfo.InvariantCulture);

        [Test]
        public void TheCasesThatTheFixesDontTouchMatchTheClassicWindows()
        {
            var classic = Classic();
            var report = new StringBuilder("case,i,property,classic,engine,relative difference\n");
            var failures = new List<string>();
            foreach (var kv in Cases())
            {
                var result = kv.Value();
                var rows = classic.Where(r => r["case"] == kv.Key).ToList();
                Assert.That(result.Pseudocomponents.Count, Is.EqualTo(rows.Count), kv.Key + ": number of pseudocomponents");
                for (int i = 0; i < rows.Count; i++)
                {
                    var e = Row(result.Pseudocomponents[i]);
                    foreach (var col in Compared)
                    {
                        double a = D(rows[i][col]), b = e[col];
                        var rel = Math.Abs(a - b) / Math.Max(Math.Abs(a), 1e-12);
                        if (double.IsNaN(a) && double.IsNaN(b)) rel = 0;
                        report.AppendLine(string.Join(",", kv.Key, i, col, a.ToString("R", CultureInfo.InvariantCulture), b.ToString("R", CultureInfo.InvariantCulture), rel.ToString("G4", CultureInfo.InvariantCulture)));
                        if (!Fixed.Contains(kv.Key) && rel > 1e-6 && Math.Abs(a - b) > 1e-9) failures.Add($"{kv.Key} #{i} {col}: classic {a:G8}, engine {b:G8}");
                    }
                }
                foreach (var d in classic.Where(r => r["case"] == kv.Key && r["i"] == "d"))
                {
                    Assert.That(result.DefinedMoleFractions.ContainsKey(d["name"]), kv.Key + ": " + d["name"]);
                    Assert.That(result.DefinedMoleFractions[d["name"]], Is.EqualTo(D(d["x"])).Within(1e-9), kv.Key + ": " + d["name"]);
                }
            }
            var outDir = Environment.GetEnvironmentVariable("FLUID_CHARACTERIZATION_VALIDATION_DIR");
            if (!string.IsNullOrEmpty(outDir)) File.WriteAllText(Path.Combine(outDir, "engine-vs-classic.csv"), report.ToString());
            Assert.That(failures, Is.Empty, string.Join("\n", failures.Take(40)));
        }

        [Test]
        public void FarahFromAbbottViscositiesIsPhysical()
        {
            var result = Pc(6, mw: 280, sg: 0.87, tc: "Farah (2006)", pc: "Farah (2006)");
            foreach (var c in result.Pseudocomponents)
            {
                var p = (ConstantProperties)c.ConstantProperties;
                TestContext.Out.WriteLine($"{p.Name}: Tb {p.NBP:F1} Tc {p.Critical_Temperature:F1} Pc {p.Critical_Pressure / 1e5:F2} bar w {p.Acentric_Factor:F3} vA {p.PF_vA:F3} vB {p.PF_vB:F3}");
                Assert.That(p.Critical_Temperature / p.NBP.GetValueOrDefault(), Is.InRange(1.05, 1.7), p.Name + " Tc/Tb");
                Assert.That(p.Critical_Pressure, Is.InRange(5e5, 5e6), p.Name + " Pc");
            }
        }

        [Test]
        public void TheFixedCasesArePhysical()
        {
            // pc08 and dc07 are left out: the viscosities of those cases are made up, and Farah and the SG from
            // viscosity data read their values off them
            foreach (var kv in Cases().Where(k => Fixed.Contains(k.Key) && k.Key != "pc08" && k.Key != "dc07"))
            {
                var result = kv.Value();
                foreach (var c in result.Pseudocomponents)
                {
                    var p = (ConstantProperties)c.ConstantProperties;
                    var tag = kv.Key + " " + p.Name;
                    Assert.That(p.Molar_Weight, Is.InRange(50.0, 2000.0), tag + " MW");
                    Assert.That(p.PF_SG.GetValueOrDefault(), Is.InRange(0.6, 1.3), tag + " SG");
                    Assert.That(p.Critical_Temperature / p.NBP.GetValueOrDefault(), Is.InRange(1.05, 1.9), tag + " Tc/Tb");
                    Assert.That(p.Critical_Pressure, Is.InRange(2e5, 6e6), tag + " Pc");
                    Assert.That(p.Acentric_Factor, Is.InRange(0.0, 2.0), tag + " w");
                }
                Assert.That(result.Pseudocomponents.Sum(c => c.MoleFraction.GetValueOrDefault()) + result.DefinedMoleFractions.Values.Sum(), Is.EqualTo(1.0).Within(1e-9), kv.Key);
            }
        }
    
        // ---- the wizard

        private static DWSIM.DynamicRunner.Flowsheet NewFlowsheet()
        {
            var fs = new DWSIM.DynamicRunner.Flowsheet(null, null);
            fs.Init();
            var pr = new DWSIM.Thermodynamics.PropertyPackages.PengRobinsonPropertyPackage();
            fs.PropertyPackages.Add(pr.UniqueID, pr);
            return fs;
        }

        /// <summary>Goes through the visible steps as the window does, and fails on the first message.</summary>
        private static void Walk(WelcomeWizard w, Action<WizardStep> fill = null)
        {
            foreach (var st in w.Steps.Where(x => x != w.ResultStep).ToList())
            {
                if (!st.Visible()) continue;
                st.Entering?.Invoke();
                fill?.Invoke(st);
                Assert.That(st.Check(), Is.Null, st.Title);
            }
        }

        [Test]
        public void TheWizardTurnsBulkPropertiesIntoAStreamAndAnAssay()
        {
            var fs = NewFlowsheet();
            var s = FluidCharacterizationWizard.Create(fs.AvailableCompounds, fs, null, FluidCharacterizationWizard.StartBulk);
            var w = s.Wizard;
            ((WizardNumberField)w.Field(FluidCharacterizationWizard.BulkMwId)).Value = 250;
            ((WizardNumberField)w.Field(FluidCharacterizationWizard.BulkSgId)).Value = 0.85;
            var lt = w.Table(FluidCharacterizationWizard.DefinedTableId);
            lt.Rows.Add(new object[] { "Methane", 5.0 });
            lt.Rows.Add(new object[] { "Propane", 5.0 });
            Walk(w);
            Assert.That(s.Result.Pseudocomponents.Count, Is.EqualTo(10));
            Assert.That(w.Finishing(), Is.Null);
            Assert.That(fs.SelectedCompounds.Keys.Count(k => k.Contains("_NBP_")), Is.EqualTo(10));
            Assert.That(fs.SelectedCompounds.ContainsKey("Methane") && fs.SelectedCompounds.ContainsKey("Propane"), Is.True);
            var ms = (DWSIM.Thermodynamics.Streams.MaterialStream)s.Stream;
            Assert.That(ms, Is.Not.Null);
            Assert.That(ms.Phases[0].Compounds["Methane"].MoleFraction.GetValueOrDefault(), Is.EqualTo(0.05).Within(1e-9));
            Assert.That(ms.Phases[0].Compounds.Values.Sum(c => c.MoleFraction.GetValueOrDefault()), Is.EqualTo(1.0).Within(1e-9));
            var assays = ((DWSIM.SharedClasses.DWSIM.Flowsheet.FlowsheetVariables)fs.FlowsheetOptions).PetroleumAssays;
            Assert.That(assays.Values.Count(a => a.IsBulk && Math.Abs(a.MW - 250) < 1e-9), Is.EqualTo(1));
            Assert.That(assays.Values.First().LightEndsCompounds, Is.EquivalentTo(new[] { "Methane", "Propane" }));

            // the saved assay gives the same pseudocomponents again
            var s2 = FluidCharacterizationWizard.Create(fs.AvailableCompounds, fs, null, FluidCharacterizationWizard.StartAssay);
            Walk(s2.Wizard, st =>
            {
                if (st.Fields.Any(f => f.Id == FluidCharacterizationWizard.AssayPickId)) s2.Wizard.Pick(FluidCharacterizationWizard.AssayPickId).Selected.Add(assays.Keys.First());
                if (st.Fields.Any(f => f.Id == FluidCharacterizationWizard.StreamNameId)) ((WizardTextField)s2.Wizard.Field(FluidCharacterizationWizard.StreamNameId)).Value = "OIL-2";
            });
            Assert.That(s2.Result.Pseudocomponents.Select(c => c.ConstantProperties.NBP.GetValueOrDefault()),
                        Is.EqualTo(s.Result.Pseudocomponents.Select(c => c.ConstantProperties.NBP.GetValueOrDefault())).Within(1e-9));
            Assert.That(s2.Result.DefinedMoleFractions["Methane"], Is.EqualTo(0.05).Within(1e-9));
        }

        [Test]
        public void TheWizardImportsACurveFromTextAndCutsIt()
        {
            var fs = NewFlowsheet();
            var s = FluidCharacterizationWizard.Create(fs.AvailableCompounds, fs, null, FluidCharacterizationWizard.StartCurve);
            var w = s.Wizard;
            var text = "Distilled (%)\tT (C)\n0\t36.85\n10\t96.85\n30\t176.85\n50\t266.85\n70\t356.85\n90\t476.85\n100\t576.85\n";
            Assert.That(s.ImportText(text), Is.EqualTo(7));
            Assert.That((double)w.Table(FluidCharacterizationWizard.CurveTableId).Rows[1][1], Is.EqualTo(370.0).Within(1e-9));
            ((WizardNumberField)w.Field(FluidCharacterizationWizard.CutCountId)).Value = 8;
            Walk(w);
            Assert.That(s.Result.Pseudocomponents.Count, Is.EqualTo(8));
            var classic = Dc(DistillationCurveType.TBP, 0, Tbp, cuts: 8, af: "Lee-Kesler (1976)");
            Assert.That(s.Result.Pseudocomponents.Select(c => c.ConstantProperties.Critical_Temperature),
                        Is.EqualTo(classic.Pseudocomponents.Select(c => c.ConstantProperties.Critical_Temperature)).Within(1e-6));
            Assert.That(w.Finishing(), Is.Null);
            Assert.That(s.Stream, Is.Not.Null);
        }

        [Test]
        public void TheWizardMakesPseudocomponentsFromATable()
        {
            var fs = NewFlowsheet();
            var s = FluidCharacterizationWizard.Create(fs.AvailableCompounds, fs, null, FluidCharacterizationWizard.StartTable);
            var w = s.Wizard;
            var t = w.Table(FluidCharacterizationWizard.TableId);
            t.Rows.Add(new object[] { "CUT-1", 0.6, 120.0, double.NaN, 0.75, double.NaN, double.NaN, double.NaN, 50.0, 30.0, 20.0 });
            t.Rows.Add(new object[] { "CUT-2", 0.4, double.NaN, 600.0, 0.88, 820.0, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN });
            w.Table(FluidCharacterizationWizard.ContaminantsId).Rows[0][1] = 1.5;
            Walk(w);
            Assert.That(s.Result.Pseudocomponents.Count, Is.EqualTo(2));
            Assert.That(s.Result.Pseudocomponents[1].ConstantProperties.Critical_Temperature, Is.EqualTo(820.0));
            Assert.That(s.Result.Pseudocomponents[0].ConstantProperties.PF_xP.GetValueOrDefault(), Is.EqualTo(0.5).Within(1e-12));
            var sulfur = s.Result.Pseudocomponents.Select(c => (IDictionary<string, object>)c.ExtraProperties).ToList();
            Assert.That(sulfur.All(d => d != null && d.ContainsKey(DWSIM.SharedClasses.Utilities.PetroleumCharacterization.Contaminants.CompoundContaminants.K_WtPctSulfur)), Is.True);
            Assert.That(w.Finishing(), Is.Null);
            Assert.That(fs.SelectedCompounds.ContainsKey("CUT-1") && fs.SelectedCompounds.ContainsKey("CUT-2"), Is.True);
            var ms = (DWSIM.Thermodynamics.Streams.MaterialStream)s.Stream;
            Assert.That(ms.Phases[0].Compounds["CUT-1"].MoleFraction.GetValueOrDefault(), Is.EqualTo(0.6).Within(1e-9));
            Assert.That(DWSIM.SharedClasses.Utilities.PetroleumCharacterization.Contaminants.CompoundContaminants.Get(ms.Phases[0].Compounds["CUT-2"],
                        DWSIM.SharedClasses.Utilities.PetroleumCharacterization.Contaminants.CompoundContaminants.K_WtPctSulfur), Is.GreaterThan(0.0));
        }

        [Test]
        public void TheWizardSplitsAPolymerIntoCuts()
        {
            var fs = NewFlowsheet();
            var polymer = fs.AvailableCompounds.Values.FirstOrDefault(c => !string.IsNullOrEmpty(c.Formula) && c.Formula.TrimEnd().EndsWith("n"));
            if (polymer == null)
            {
                // the databanks of the tests don't load the polymers of addcomps: a polyethylene stand-in does
                var pe = (ConstantProperties)((ConstantProperties)fs.AvailableCompounds["Ethylene"]).Clone();
                pe.Name = "Test polyethylene"; pe.CAS_Number = "9002-88-4"; pe.Formula = "(C2H4)n";
                fs.AvailableCompounds.Add(pe.Name, pe);
                polymer = pe;
            }
            var s = FluidCharacterizationWizard.Create(fs.AvailableCompounds, fs, null, FluidCharacterizationWizard.StartPolymer);
            var w = s.Wizard;
            ((WizardChoiceField)w.Field(FluidCharacterizationWizard.PolymerBaseId)).Value = polymer.Name;
            Walk(w);
            Assert.That(w.Finishing(), Is.Null);
            Assert.That(fs.SelectedCompounds.Keys.Count(k => k.StartsWith(polymer.Name + " (M=")), Is.EqualTo(5));
            Assert.That(s.Stream, Is.Not.Null);
        }
    }
}
