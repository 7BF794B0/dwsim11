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
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using DWSIM.Automation.DynamicRunner.Wizards;
using DWSIM.GlobalSettings;
using DWSIM.Interfaces;
using DWSIM.SharedClasses.DataRegression.Engine;
using DWSIM.SharedClasses.DataRegression.Files;
using DWSIM.SharedClasses.DataRegression.Models;
using DWSIM.SharedClasses.DataRegression.Study;
using NUnit.Framework;

namespace DWSIM.Engine.SmokeTests
{
    /// <summary>
    /// Regression case files and the regression itself, on the cases that DWSIM ships: the samples
    /// of the welcome screen and the cases of the training block ss-11. The files live in the
    /// private repository, so these tests are skipped when the core is checked out on its own.
    /// </summary>
    [TestFixture]
    public class DataRegressionTests
    {
        [OneTimeSetUp]
        public void Setup()
        {
            Settings.AutomationMode = true;
            Settings.InspectorEnabled = false;
            Settings.CultureInfo = "en";
            FlowsheetBase.FlowsheetBase.AddPropPacks();
        }

        /// <summary>Every shipped case file, by a short name.</summary>
        internal static Dictionary<string, string> ShippedCases()
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null)
            {
                var samples = Path.Combine(dir.FullName, "PlatformFiles", "Common", "samples");
                var training = Path.Combine(dir.FullName, "DWSIM.Training", "files", "flowsheets", "ss", "11-data-regression");
                if (Directory.Exists(samples))
                {
                    foreach (var f in Directory.GetFiles(samples, "*.dwrsd")) result[Path.GetFileNameWithoutExtension(f)] = f;
                    if (Directory.Exists(training))
                        foreach (var f in Directory.GetFiles(training, "*.dwrsd")) result[Path.GetFileNameWithoutExtension(f)] = f;
                    break;
                }
                dir = dir.Parent;
            }
            return result;
        }

        private static Dictionary<string, string> CasesOrSkip()
        {
            var cases = ShippedCases();
            if (cases.Count == 0) Assert.Ignore("The shipped regression cases are only in the private repository.");
            return cases;
        }

        [Test]
        public void EveryShippedCaseLoads()
        {
            foreach (var kv in CasesOrSkip())
            {
                var c = RegressionCaseFile.Load(kv.Value);
                Assert.That(c.comp1, Is.Not.Null.And.Not.Empty, kv.Key);
                Assert.That(c.comp2, Is.Not.Null.And.Not.Empty, kv.Key);
                Assert.That(ModelRegistry.Contains(c.model), Is.True, kv.Key + ": " + c.model);
                Assert.That(c.x1p.Count, Is.GreaterThan(0), kv.Key);
                Assert.That(c.checkp.Count, Is.EqualTo(c.x1p.Count), kv.Key);
                foreach (var v in c.x1p) Assert.That(v, Is.TypeOf<double>(), kv.Key);
            }
        }

        [Test]
        public void JsonRoundTripKeepsTheCase()
        {
            foreach (var kv in CasesOrSkip())
            {
                var c = RegressionCaseFile.Load(kv.Value);
                var again = RegressionCaseFile.Read(new MemoryStream(Encoding.UTF8.GetBytes(RegressionCaseFile.ToJson(c))));
                Assert.That(RegressionCaseFile.ToJson(again), Is.EqualTo(RegressionCaseFile.ToJson(c)), kv.Key);
            }
        }

        /// <summary>
        /// Runs every shipped case as it was saved (model, method, objective, initial values) and
        /// writes the regressed parameters and the deviations. When REGRESSION_VALIDATION_DIR is set,
        /// the table goes there as baseline.csv.
        /// </summary>
        [Test]
        public void ShippedCasesBaseline()
        {
            var dir = Environment.GetEnvironmentVariable("REGRESSION_VALIDATION_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("Set REGRESSION_VALIDATION_DIR to run the 19 regressions and write the table.");
            var fs = new DWSIM.DynamicRunner.Flowsheet(null, null);
            fs.Init();
            var sb = new StringBuilder();
            sb.AppendLine("case;model;datatype;method;objfunction;points;parameters;objective;seconds");
            var only = Environment.GetEnvironmentVariable("REGRESSION_CASES");
            foreach (var kv in CasesOrSkip().OrderBy(k => k.Key))
            {
                if (!string.IsNullOrEmpty(only) && !only.Split(',').Any(o => kv.Key.StartsWith(o, StringComparison.OrdinalIgnoreCase))) continue;
                var c = RegressionCaseFile.Load(kv.Value);
                var def = ModelRegistry.GetDefinition(c.model);
                var mode = Environment.GetEnvironmentVariable("REGRESSION_MODE") ?? "parallel";
                var engine = new RegressionEngine { Output = true, EnableParallel = mode != "serial", MaxDegreeOfParallelism = mode == "parallel1" ? 1 : 4 };
                using var timer = new System.Threading.Timer(_ => engine.Cancel(), null, TimeSpan.FromSeconds(240), System.Threading.Timeout.InfiniteTimeSpan);
                double last = double.NaN;
                engine.IterationCompleted += (_, e) => { if (!e.IsException) last = e.FunctionValue; };
                var sw = System.Diagnostics.Stopwatch.StartNew();
                string pars;
                try
                {
                    engine.Run(c, CaseAccessor.GetInitialVector(c, def.ParameterCount), fs.AvailableCompounds);
                    var x = engine.RegressedParameters.Values.ToArray();
                    engine.EvaluateOnce(c, x);
                    pars = string.Join(" ", engine.RegressedParameters.Select(p => p.Key + "=" + p.Value.ToString("G8", CultureInfo.InvariantCulture)));
                }
                catch (Exception ex)
                {
                    pars = "ERROR " + ex.Message.Replace(";", ",");
                }
                sw.Stop();
                if (engine.IsCancelled) pars = "TIMEOUT " + pars;
                var line = string.Join(";", kv.Key, c.model, c.datatype, c.method, c.objfunction,
                    c.checkp.Cast<bool>().Count(b => b), pars, last.ToString("G8", CultureInfo.InvariantCulture),
                    sw.Elapsed.TotalSeconds.ToString("F1", CultureInfo.InvariantCulture));
                TestContext.Progress.WriteLine(line);
                sb.AppendLine(line);
            }
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "baseline-" + (Environment.GetEnvironmentVariable("REGRESSION_MODE") ?? "parallel") + ".csv"), sb.ToString());
        }

        private static DWSIM.DynamicRunner.Flowsheet _fs;

        private static DWSIM.DynamicRunner.Flowsheet Flowsheet()
        {
            if (_fs != null) return _fs;
            _fs = new DWSIM.DynamicRunner.Flowsheet(null, null);
            _fs.Init();
            return _fs;
        }

        private static string Sample(string name)
        {
            var cases = CasesOrSkip();
            if (!cases.TryGetValue(name, out var path)) Assert.Ignore(name + " isn't among the shipped cases.");
            return path;
        }

        [Test]
        public void WizardKeepsTheCaseItOpens()
        {
            var fs = Flowsheet();
            foreach (var kv in CasesOrSkip())
            {
                var original = RegressionCaseFile.Load(kv.Value);
                var s = DataRegressionWizard.Create(fs.AvailableCompounds, fs, casePath: kv.Value);
                var c = s.ToCase();
                Assert.That(c.comp1, Is.EqualTo(original.comp1), kv.Key);
                Assert.That(c.datatype, Is.EqualTo(original.datatype), kv.Key);
                Assert.That(c.model, Is.EqualTo(original.model), kv.Key);
                Assert.That(c.x1p.Count, Is.EqualTo(original.x1p.Count), kv.Key);
                var cols = RegressionData.Columns(original.datatype);
                for (int i = 0; i < original.x1p.Count; i++)
                {
                    Assert.That(c.checkp[i], Is.EqualTo(original.checkp[i]), kv.Key);
                    foreach (var col in cols)
                    {
                        var a = RegressionData.Value(original, col, i);
                        var b = RegressionData.Value(c, col, i);
                        var constant = RegressionData.ConstantColumn(original.datatype);
                        if (constant == col) a = RegressionData.Value(original, col, 0);
                        if (double.IsNaN(a)) continue;
                        Assert.That(b, Is.EqualTo(a).Within(1e-9 * Math.Max(1, Math.Abs(a))), kv.Key + " row " + i + " " + col);
                    }
                }
                var def = ModelRegistry.GetDefinition(original.model);
                for (int i = 0; i < def.ParameterCount; i++)
                    Assert.That(CaseAccessor.GetInitial(c, i), Is.EqualTo(CaseAccessor.GetInitial(original, i)), kv.Key);
            }
        }

        [Test]
        public void DataCheckFindsBadPoints()
        {
            var c = new RegressionCase { datatype = DataType.Txy, tunit = "C", punit = "bar", comp1 = "a", comp2 = "b" };
            void Add(double t, double p, double x, double y) { c.tp.Add(t); c.pp.Add(p); c.x1p.Add(x); c.yp.Add(y); c.x2p.Add(double.NaN); c.tl.Add(double.NaN); c.ts.Add(double.NaN); c.checkp.Add(true); }
            Add(80, 1.01325, 0.2, 0.4);
            Add(85, 1.01325, 1.2, 0.5);
            Add(90, 1.01325, 0.3, double.NaN);
            Add(80, 1.01325, 0.2, 0.4);
            var issues = RegressionData.Check(c, 2);
            Assert.That(issues.Any(i => i.Kind == DataIssueKind.FractionOutOfRange && i.Row == 1), Is.True);
            Assert.That(issues.Any(i => i.Kind == DataIssueKind.MissingValue && i.Row == 2 && i.Column == DataColumn.Y1), Is.True);
            Assert.That(issues.Any(i => i.Kind == DataIssueKind.Duplicate && i.Row == 3 && i.OtherRow == 0), Is.True);
        }

        [Test]
        public void QuadraticFitRecoversAParabola()
        {
            var t = new[] { 300.0, 310, 320, 330, 345 };
            var y = t.Select(x => 120 - 0.8 * x + 0.002 * x * x).ToArray();
            double r2 = 0;
            var c = RegressionStudy.FitQuadratic(t, y, ref r2);
            Assert.That(c[0], Is.EqualTo(120).Within(1e-6));
            Assert.That(c[1], Is.EqualTo(-0.8).Within(1e-8));
            Assert.That(c[2], Is.EqualTo(0.002).Within(1e-11));
            Assert.That(r2, Is.EqualTo(1).Within(1e-9));
        }

        [Test]
        public void HeringtonTestRunsOnTxyData()
        {
            var c = RegressionCaseFile.Load(Sample("1-Propanol-Water-NRTL"));
            var h = RegressionData.Herington(c, Flowsheet().AvailableCompounds);
            TestContext.Progress.WriteLine($"Herington 1-propanol/water: D = {h.D:F2} %, J = {h.J:F2} %, points {h.Points}, passed {h.Passed}");
            Assert.That(h.Applicable, Is.True);
            Assert.That(h.D, Is.GreaterThanOrEqualTo(0).And.LessThanOrEqualTo(100));
        }

        [Test]
        public void MissingValuesOfAVlePoint()
        {
            var fs = Flowsheet();
            var calc = new MissingDataCalculator("NRTL", "Ethanol", "Water", fs.AvailableCompounds);
            var p = calc.Complete(new VlePoint { P = 101325, X1 = 0.2 });
            TestContext.Progress.WriteLine($"ethanol/water x1 = 0.2 at 1 atm: T = {p.T - 273.15:F2} C, y1 = {p.Y1:F4}");
            Assert.That(p.T - 273.15, Is.InRange(80.0, 86.0));
            Assert.That(p.Y1, Is.InRange(0.45, 0.62));
        }

        [Test]
        public void DatabankHasEthanolWaterNrtl()
        {
            var v = ParameterTransfer.FromDatabank("NRTL", "Ethanol", "Water", Flowsheet().AvailableCompounds);
            Assert.That(v, Is.Not.Null);
            Assert.That(v.Length, Is.EqualTo(3));
        }

        [Test]
        public void StudyRunsAndWritesTheResult()
        {
            var fs = Flowsheet();
            var path = Sample("1-Propanol-Water-UNIQUAC");
            var s = DataRegressionWizard.Create(fs.AvailableCompounds, fs, casePath: path);
            var study = new RegressionStudy(s.ToCase(), fs.AvailableCompounds);
            var iterations = 0;
            var r = study.Run(new Progress<RegressionIteration>(_ => Interlocked.Increment(ref iterations)), CancellationToken.None);
            TestContext.Progress.WriteLine($"UNIQUAC 1-propanol/water: {string.Join(", ", r.Parameters.Select(kv => kv.Key + "=" + kv.Value.ToString("G6")))}; F = {r.Objective:G6}; {r.Evaluations} evaluations");
            foreach (var d in r.Deviations) TestContext.Progress.WriteLine($"  {d.Quantity}: AAD {d.AAD:G4} {d.Unit}, AARD {100 * d.AARD:F3} %, max {d.MaxAbs:G4}");
            Assert.That(r.Succeeded, Is.True, r.ErrorMessage);
            Assert.That(r.Parameters.Keys, Is.EquivalentTo(new[] { "A12", "A21" }));
            Assert.That(r.Deviations.Select(d => d.Quantity), Is.EquivalentTo(new[] { DeviationQuantity.Temperature, DeviationQuantity.VaporFraction }));
            Assert.That(r.Points.Count, Is.EqualTo(r.PointRows.Count));

            // the parameters go into a UNIQUAC package of a flowsheet, for that pair only
            var pp = (DWSIM.Thermodynamics.PropertyPackages.UNIQUACPropertyPackage)DWSIM.Thermodynamics.PropertyPackages.PropertyPackageFactory.Create("UNIQUAC");
            Assert.That(ParameterTransfer.Apply(pp, "UNIQUAC", "1-Propanol", "Water", r.Parameters), Is.True);
            Assert.That(pp.m_uni.InteractionParameters["1-Propanol"]["Water"].A12, Is.EqualTo(r.Parameters["A12"]));
            Assert.That(ParameterTransfer.Accepts(pp, "NRTL"), Is.False);
        }

        [Test]
        public void CancelKeepsTheBestParameters()
        {
            var fs = Flowsheet();
            var c = RegressionCaseFile.Load(Sample("1-Propanol-Water-NRTL"));
            var study = new RegressionStudy(c, fs.AvailableCompounds);
            using var cts = new CancellationTokenSource();
            var n = 0;
            var r = study.Run(new SyncProgress(_ => { if (++n == 8) cts.Cancel(); }), cts.Token);
            Assert.That(r.Cancelled, Is.True);
            Assert.That(r.Parameters.Count, Is.EqualTo(3));
            Assert.That(r.Evaluations, Is.LessThan(60));
        }

        private sealed class SyncProgress : IProgress<RegressionIteration>
        {
            private readonly Action<RegressionIteration> _a;
            public SyncProgress(Action<RegressionIteration> a) { _a = a; }
            public void Report(RegressionIteration value) => _a(value);
        }

        [Test]
        public void WizardFinishSavesTheCaseTheDatabaseAndTheCsv()
        {
            var fs = Flowsheet();
            var s = DataRegressionWizard.Create(fs.AvailableCompounds, null, casePath: Sample("1-Propanol-Water-UNIQUAC"));
            var w = s.Wizard;
            var run = ((WizardActionField)w.Field(DataRegressionWizard.RunActionsId)).Actions[0];
            w.RunActionAsync(run, new WizardActionContext { Cancellation = CancellationToken.None }).GetAwaiter().GetResult();
            Assert.That(s.Result?.Succeeded, Is.True, s.Result?.ErrorMessage);
            Assert.That(w.Steps.First(st => st.Fields.Any(f => f.Id == DataRegressionWizard.RunActionsId)).Check(), Is.Null);
            Assert.That(w.ConfirmClose(), Is.Not.Null);

            var dir = Path.Combine(Path.GetTempPath(), "dwsim-regression-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                ((WizardCheckField)w.Field(DataRegressionWizard.SaveCaseId)).Value = true;
                ((WizardFileField)w.Field(DataRegressionWizard.CaseFileId)).Value = Path.Combine(dir, "case.dwrsd");
                ((WizardCheckField)w.Field(DataRegressionWizard.SaveDatabaseId)).Value = true;
                ((WizardFileField)w.Field(DataRegressionWizard.DatabaseFileId)).Value = Path.Combine(dir, "ip.xml");
                ((WizardCheckField)w.Field(DataRegressionWizard.ExportId)).Value = true;
                ((WizardFileField)w.Field(DataRegressionWizard.ExportFileId)).Value = Path.Combine(dir, "points.csv");
                Assert.That(w.Finishing(), Is.Null);
                Assert.That(w.ConfirmClose(), Is.Null);
                var saved = RegressionCaseFile.Load(Path.Combine(dir, "case.dwrsd"));
                Assert.That(saved.model, Is.EqualTo("UNIQUAC"));
                Assert.That(File.ReadAllText(Path.Combine(dir, "ip.xml")), Does.Contain("1-Propanol"));
                Assert.That(File.ReadAllLines(Path.Combine(dir, "points.csv")).Length, Is.EqualTo(1 + s.Result.Points.Count));
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Test]
        public void CallbackModeHandsTheParametersBack()
        {
            var fs = Flowsheet();
            var s = DataRegressionWizard.Create(fs.AvailableCompounds, fs, callbackPair: Tuple.Create("Ethanol", "Water"), callbackModel: "NRTL");
            Assert.That(s.IsCallback, Is.True);
            Assert.That(s.Model, Is.EqualTo("NRTL"));
            Assert.That(s.Compound1, Is.EqualTo("Ethanol"));
            Assert.That(s.Wizard.Steps[0].Visible(), Is.False);
            Assert.That(DataRegressionWizard.MapModelName("Peng-Robinson (PR)"), Is.EqualTo("Peng-Robinson"));
            Assert.That(DataRegressionWizard.MapModelName("Lee-Kesler-Plöcker"), Is.EqualTo("Lee-Kesler-Plöcker"));
        }

        [Test]
        public void TablePasteFillsAndAddsRows()
        {
            var t = new WizardTableField { CanAddRows = true, CanPaste = true };
            t.AddColumn("use", "Use", WizardColumnKind.Check);
            t.AddColumn("t", "T", WizardColumnKind.Number);
            t.AddColumn("x", "x", WizardColumnKind.Number);
            t.Rows.Add(new object[] { true, 1.0, 0.1 });
            var changed = new List<(int, int)>();
            t.CellChanged = (r, c) => changed.Add((r, c));
            var v0 = t.RowsVersion;
            var n = t.PasteText("10\t0.5\r\n20\t0.6\r\n30\tbad\r\n", 0, 1, (col, text) =>
                double.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d) ? (object)d : null);
            Assert.That(n, Is.EqualTo(5));
            Assert.That(t.Rows.Count, Is.EqualTo(3));
            Assert.That(t.Rows[1][2], Is.EqualTo(0.6));
            Assert.That(double.IsNaN((double)t.Rows[2][2]), Is.True);
            Assert.That(t.RowsVersion, Is.GreaterThan(v0));
            Assert.That(changed.Count, Is.EqualTo(5));
        }

        private static DataRegressionWizard NewTxyWizard()
        {
            var fs = Flowsheet();
            var s = DataRegressionWizard.Create(fs.AvailableCompounds, fs, casePath: Sample("1-Propanol-Water-UNIQUAC"));
            // the data step builds the table when the user enters it
            s.Wizard.Steps.First(st => st.Fields.Any(f => f.Id == DataRegressionWizard.DataId)).Entering();
            return s;
        }

        [Test]
        public void ImportTextWithHeaderAndUnits()
        {
            var s = NewTxyWizard();
            var n = s.ImportText("T (K)\ty1\tx1\tP (kPa)\r\n360.15\t0.40\t0.20\t101.325\r\n361.15\t0.35\t0.15\t101.325\r\n");
            Assert.That(n, Is.EqualTo(2));
            var c = s.ToCase();
            Assert.That(c.x1p.Count, Is.EqualTo(2));
            Assert.That((double)c.tp[0], Is.EqualTo(87.0).Within(1e-9));
            Assert.That((double)c.x1p[1], Is.EqualTo(0.15));
            Assert.That((double)c.yp[0], Is.EqualTo(0.40));
            Assert.That((double)c.pp[0], Is.EqualTo(1.01325).Within(1e-9));
        }

        [Test]
        public void ImportCsvWithDecimalCommaAndWithoutHeader()
        {
            var s = NewTxyWizard();
            // without a header the columns follow the table: T, x1, y1
            var n = s.ImportText("88,5;0,1;0,38\n87,9;0,2;0,39\n");
            Assert.That(n, Is.EqualTo(2));
            var c = s.ToCase();
            Assert.That((double)c.tp[0], Is.EqualTo(88.5).Within(1e-9));
            Assert.That((double)c.yp[1], Is.EqualTo(0.39).Within(1e-12));
        }

        [Test]
        public void ImportXlsxFirstSheet()
        {
            var path = Path.Combine(Path.GetTempPath(), "dwsim-regression-" + Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                using (var zip = System.IO.Compression.ZipFile.Open(path, System.IO.Compression.ZipArchiveMode.Create))
                {
                    void Entry(string name, string xml)
                    {
                        using var w = new StreamWriter(zip.CreateEntry(name).Open());
                        w.Write(xml);
                    }
                    Entry("xl/workbook.xml", "<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets><sheet name=\"Data\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>");
                    Entry("xl/_rels/workbook.xml.rels", "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"worksheet\" Target=\"worksheets/data.xml\"/></Relationships>");
                    Entry("xl/sharedStrings.xml", "<sst xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><si><t>T (C)</t></si><si><t>x1</t></si><si><t>y1</t></si></sst>");
                    Entry("xl/worksheets/data.xml", "<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetData>" +
                        "<row r=\"1\"><c r=\"A1\" t=\"s\"><v>0</v></c><c r=\"B1\" t=\"s\"><v>1</v></c><c r=\"C1\" t=\"s\"><v>2</v></c></row>" +
                        "<row r=\"2\"><c r=\"A2\"><v>90.5</v></c><c r=\"B2\"><v>0.05</v></c><c r=\"C2\"><v>0.3</v></c></row>" +
                        "<row r=\"3\"><c r=\"A3\"><v>88</v></c><c r=\"C3\"><v>0.4</v></c></row></sheetData></worksheet>");
                }
                var s = NewTxyWizard();
                Assert.That(s.ImportFile(path), Is.EqualTo(2));
                var c = s.ToCase();
                Assert.That((double)c.tp[0], Is.EqualTo(90.5).Within(1e-9));
                Assert.That(double.IsNaN((double)c.x1p[1]), Is.True);
                Assert.That((double)c.yp[1], Is.EqualTo(0.4));
            }
            finally
            {
                File.Delete(path);
            }
        }

        /// <summary>
        /// Runs every shipped case through the study that the wizard uses (best parameters, deviations, warnings),
        /// with at most 240 s each, and writes study.csv into REGRESSION_VALIDATION_DIR.
        /// </summary>
        [Test]
        public void ShippedCasesStudy()
        {
            var dir = Environment.GetEnvironmentVariable("REGRESSION_VALIDATION_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("Set REGRESSION_VALIDATION_DIR to run the 19 regressions and write the table.");
            var fs = Flowsheet();
            var sb = new StringBuilder();
            sb.AppendLine("case;model;datatype;method;points;parameters;objective;evaluations;deviations;warnings;seconds");
            var only = Environment.GetEnvironmentVariable("REGRESSION_CASES");
            foreach (var kv in CasesOrSkip().OrderBy(k => k.Key))
            {
                if (!string.IsNullOrEmpty(only) && !only.Split(',').Any(o => kv.Key.StartsWith(o, StringComparison.OrdinalIgnoreCase))) continue;
                var c = RegressionCaseFile.Load(kv.Value);
                var study = new RegressionStudy(c, fs.AvailableCompounds);
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(240));
                var r = study.Run(null, cts.Token);
                var pars = string.Join(" ", r.Parameters.Select(p => p.Key + "=" + p.Value.ToString("G8", CultureInfo.InvariantCulture)));
                var devs = string.Join(" ", r.Deviations.Select(d => $"{d.Quantity}:AAD={d.AAD.ToString("G4", CultureInfo.InvariantCulture)}{d.Unit},AARD%={(100 * d.AARD).ToString("G4", CultureInfo.InvariantCulture)}"));
                var warns = string.Join(" ", r.Warnings.Select(w => w.Kind + (string.IsNullOrEmpty(w.Parameter) ? "" : ":" + w.Parameter)));
                var line = string.Join(";", kv.Key, c.model, c.datatype, c.method, r.PointRows.Count, (r.Cancelled ? "TIMEOUT " : "") + (r.ErrorMessage ?? "") + pars,
                    r.Objective.ToString("G8", CultureInfo.InvariantCulture), r.Evaluations, devs, warns, r.Elapsed.TotalSeconds.ToString("F1", CultureInfo.InvariantCulture));
                TestContext.Progress.WriteLine(line);
                sb.AppendLine(line);
            }
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "study.csv"), sb.ToString());
        }
    }
}
