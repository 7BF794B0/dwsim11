//    The Data Regression wizard, written once for both interfaces.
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
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using DWSIM.Interfaces;
using DWSIM.Interfaces.Enums;
using DWSIM.Localization;
using DWSIM.SharedClasses.DataRegression.Engine;
using DWSIM.SharedClasses.DataRegression.Estimation;
using DWSIM.SharedClasses.DataRegression.Files;
using DWSIM.SharedClasses.DataRegression.Models;
using DWSIM.SharedClasses.DataRegression.Reporting;
using DWSIM.SharedClasses.DataRegression.Study;
using DWSIM.SharedClasses.SystemsOfUnits;

namespace DWSIM.Automation.DynamicRunner.Wizards
{
    /// <summary>
    /// The Data Regression wizard: the starting point (a new regression, a saved case or an example), the compounds
    /// and the kind of equilibrium, the experimental data, the model and its parameters, the options of the
    /// optimizer, the run, the results, and what to do with them. The user goes back from the results to the data or
    /// the model through the steps on the left and runs again; nothing outside the wizard changes until Finish.
    /// The actions that need a window (the searches of the KDB and of the local database) run through the
    /// <see cref="IWizardActionHost"/> of each interface, by the ids of <see cref="Actions"/>.
    /// </summary>
    public sealed class DataRegressionWizard
    {
        public const string StartId = "start";
        public const string OpenFileId = "open-file";
        public const string ExampleId = "example";
        public const string Compound1Id = "compound1";
        public const string Compound2Id = "compound2";
        public const string PairId = "pair";
        public const string EquilibriumId = "equilibrium";
        public const string MeasuredId = "measured";
        public const string TitleId = "title";
        public const string ConstantId = "constant";
        public const string TUnitId = "t-unit";
        public const string PUnitId = "p-unit";
        public const string DataId = "data";
        public const string UseTLId = "use-tl";
        public const string UseTSId = "use-ts";
        public const string DataActionsId = "data-actions";
        public const string MissingId = "missing";
        public const string ImportFileId = "import-file";
        public const string ReplaceOnImportId = "import-replace";
        public const string DataCheckId = "data-check";
        public const string DataChartId = "data-chart";
        public const string RecommendedId = "model-recommended";
        public const string OtherModelId = "model-other";
        public const string ModelInfoId = "model-info";
        public const string ParametersId = "parameters";
        public const string ParameterActionsId = "parameter-actions";
        public const string IdealVaporId = "ideal-vapor";
        public const string TemperatureDependentId = "t-dependent";
        public const string ObjectiveId = "objective";
        public const string WeightedId = "weighted";
        public const string MethodId = "method";
        public const string ToleranceId = "tolerance";
        public const string IterationsId = "iterations";
        public const string RunSummaryId = "run-summary";
        public const string RunActionsId = "run-actions";
        public const string ProgressChartId = "progress-chart";
        public const string LogId = "log";
        public const string ResultSummaryId = "result-summary";
        public const string ResultActionsId = "result-actions";
        public const string ChartKindId = "chart-kind";
        public const string ResultChartId = "result-chart";
        public const string PointsId = "points";
        public const string TransferId = "transfer";
        public const string PackageId = "package";
        public const string SaveCaseId = "save-case";
        public const string CaseFileId = "case-file";
        public const string SaveDatabaseId = "save-database";
        public const string DatabaseFileId = "database-file";
        public const string ExportId = "export";
        public const string ExportFileId = "export-file";
        public const string CallbackInfoId = "callback-info";
        public const string ReportId = "report";

        public const string StartNew = "new";
        public const string StartOpen = "open";
        public const string StartExample = "example";

        public const string Vle = "vle";
        public const string Lle = "lle";
        public const string Sle = "sle";
        public const string Sse = "sse";

        public const string MeasuredT = "t";
        public const string MeasuredP = "p";
        public const string MeasuredTP = "tp";

        public const string ObjectiveBoth = "both";
        public const string ObjectiveState = "state";
        public const string ObjectiveComposition = "composition";

        public const string ChartDiagram = "diagram";
        public const string ChartParity = "parity";
        public const string ChartDeviation = "deviation";

        /// <summary>The ids of the actions that each interface runs with its own windows.</summary>
        public static class Actions
        {
            /// <summary>Searches the KDB for data of the pair and calls <see cref="AddPoints"/>.</summary>
            public const string SearchKdb = "regression.kdb";
            /// <summary>Searches the local phase equilibrium database and calls <see cref="AddPoints"/>.</summary>
            public const string SearchLocal = "regression.local";
            /// <summary>Reads the text of the clipboard and calls <see cref="ImportText"/>.</summary>
            public const string PasteClipboard = "regression.paste";
        }

        /// <summary>The optimizers of the engine; the first one is the default.</summary>
        public static readonly string[] Methods =
        {
            "IPOPT", "Limited Memory BFGS", "Truncated Newton", "Nelder-Mead Simplex Downhill",
            "Particle Swarm", "Particle Swarm Optimization", "Differential Evolution",
            "Local Unimodal Sampling", "Gradient Descent", "Many Optimizing Liaisons", "Mesh"
        };

        private static readonly ConditionalWeakTable<WelcomeWizard, DataRegressionWizard> Sessions = new ConditionalWeakTable<WelcomeWizard, DataRegressionWizard>();

        /// <summary>A row of the experimental data, in SI units; NaN marks an empty cell.</summary>
        private sealed class Point
        {
            public bool Use = true;
            public double T = double.NaN, P = double.NaN, X1 = double.NaN, X2 = double.NaN, Y1 = double.NaN, TL = double.NaN, TS = double.NaN;

            public double Get(DataColumn c)
            {
                switch (c)
                {
                    case DataColumn.T: return T;
                    case DataColumn.P: return P;
                    case DataColumn.X1: return X1;
                    case DataColumn.X2: return X2;
                    case DataColumn.Y1: return Y1;
                    case DataColumn.TL: return TL;
                    default: return TS;
                }
            }

            public void Set(DataColumn c, double v)
            {
                switch (c)
                {
                    case DataColumn.T: T = v; break;
                    case DataColumn.P: P = v; break;
                    case DataColumn.X1: X1 = v; break;
                    case DataColumn.X2: X2 = v; break;
                    case DataColumn.Y1: Y1 = v; break;
                    case DataColumn.TL: TL = v; break;
                    default: TS = v; break;
                }
            }
        }

        private readonly List<Point> _points = new List<Point>();
        private readonly List<DataColumn> _tableColumns = new List<DataColumn>();
        private readonly List<double[]> _parameters = new List<double[]>();
        private readonly List<bool> _fixed = new List<bool>();
        private string _parametersModel;
        private string _loadedFrom;
        private readonly StringBuilder _log = new StringBuilder();
        private readonly object _logLock = new object();
        private List<RegressionIteration> _history = new List<RegressionIteration>();
        private string _resultSignature;
        private bool _resultKept;
        private string _description = "";
        private string _caseFile = "";
        private string _missingNote;
        private RegressionCase _curve;
        private string _importNote;
        private string _lastImport;

        public IDictionary<string, ICompoundConstantProperties> Compounds { get; }

        /// <summary>The flowsheet whose property packages can take the result, or Nothing.</summary>
        public IFlowsheet Flowsheet { get; }

        public WelcomeWizard Wizard { get; }

        /// <summary>True when a property package editor opened the wizard for a pair and a model.</summary>
        public bool IsCallback { get; }

        /// <summary>The last result of a run or of an evaluation, or Nothing.</summary>
        public RegressionResult Result { get; private set; }

        /// <summary>The parameters for the property package editor, set by Finish in callback mode.</summary>
        public IInteractionParameter Transferred { get; private set; }

        /// <summary>What Finish did, one line each.</summary>
        public List<string> Report { get; } = new List<string>();

        private DataRegressionWizard(IDictionary<string, ICompoundConstantProperties> compounds, IFlowsheet flowsheet, bool callback)
        {
            Compounds = compounds;
            Flowsheet = flowsheet;
            IsCallback = callback;
            Wizard = new WelcomeWizard { Title = L10n.T("Data Regression"), PreferredWidth = 1060, PreferredHeight = 760 };
            Sessions.Add(Wizard, this);
        }

        public static DataRegressionWizard Of(WelcomeWizard wizard)
        {
            if (wizard == null) return null;
            return Sessions.TryGetValue(wizard, out var s) ? s : null;
        }

        /// <summary>
        /// Builds the wizard. <paramref name="compounds"/> are the compounds the user can pick (the compounds of the
        /// databanks), <paramref name="flowsheet"/> the flowsheet whose packages can take the result (or Nothing), and
        /// <paramref name="casePath"/> a case to open (<paramref name="openCase"/> starts on Open a Saved Case without a file). A property package editor passes <paramref name="callbackPair"/>
        /// and <paramref name="callbackModel"/>: the wizard opens on that pair and model, and Finish hands the parameters
        /// back in <see cref="Transferred"/>.
        /// </summary>
        public static DataRegressionWizard Create(IDictionary<string, ICompoundConstantProperties> compounds, IFlowsheet flowsheet = null,
                                                  IWizardActionHost host = null, string casePath = null, bool openCase = false,
                                                  Tuple<string, string> callbackPair = null, string callbackModel = null)
        {
            var s = new DataRegressionWizard(compounds, flowsheet, callbackPair != null);
            s.Wizard.ActionHost = host;
            s.Build();
            if (openCase || !string.IsNullOrEmpty(casePath)) s.ChoiceField(StartId).Value = StartOpen;
            if (!string.IsNullOrEmpty(casePath))
            {
                ((WizardFileField)s.Wizard.Field(OpenFileId)).Value = casePath;
                s.ValidateStart();
            }
            if (callbackPair != null)
            {
                s.Pick(Compound1Id).Value = callbackPair.Item1;
                s.Pick(Compound2Id).Value = callbackPair.Item2;
                var model = MapModelName(callbackModel);
                if (model != null) s.SetModel(model);
            }
            return s;
        }

        /// <summary>The name of the regression model for the name of a property package model (NRTL, UNIQUAC, PR...).</summary>
        public static string MapModelName(string model)
        {
            if (string.IsNullOrEmpty(model)) return null;
            if (ModelRegistry.Contains(model)) return model;
            foreach (var d in ModelRegistry.AllModels())
                if (string.Equals(d.PropertyPackageName, model, StringComparison.OrdinalIgnoreCase)) return d.Name;
            var m = model.ToUpperInvariant();
            if (m.Contains("NRTL")) return "NRTL";
            if (m.Contains("UNIQUAC")) return "UNIQUAC";
            if (m.Contains("WILSON")) return "Wilson";
            if (m.Contains("PRSV2") && m.Contains("VL")) return "PRSV2-VL";
            if (m.Contains("PRSV2")) return "PRSV2-M";
            if (m.Contains("LEE-KESLER-PL") || m == "LKP") return "Lee-Kesler-Plöcker";
            if (m.Contains("SRK") || m.Contains("SOAVE")) return "Soave-Redlich-Kwong";
            if (m == "PR" || m.Contains("PENG-ROBINSON")) return "Peng-Robinson";
            return null;
        }

        // ---------------------------------------------------------------------
        // Small helpers
        // ---------------------------------------------------------------------

        private WizardPickField Pick(string id) => Wizard.Pick(id);
        private WizardChoiceField ChoiceField(string id) => (WizardChoiceField)Wizard.Field(id);
        private WizardTableField Table(string id) => Wizard.Table(id);

        private string Comp1 => Pick(Compound1Id)?.Value;
        private string Comp2 => Pick(Compound2Id)?.Value;

        /// <summary>The first compound, or Nothing before the user picks it.</summary>
        public string Compound1 => Comp1;

        /// <summary>The second compound, or Nothing before the user picks it.</summary>
        public string Compound2 => Comp2;

        /// <summary>The temperature unit of the data table.</summary>
        public string TemperatureUnit => TUnit;

        /// <summary>The pressure unit of the data table.</summary>
        public string PressureUnit => PUnit;

        private string Equilibrium => Wizard.Choice(EquilibriumId) ?? Vle;
        private string Measured => Wizard.Choice(MeasuredId) ?? MeasuredT;

        /// <summary>The data type of the engine for the kind of equilibrium and what was measured.</summary>
        public DataType DataType
        {
            get
            {
                switch (Equilibrium)
                {
                    case Lle: return Measured == MeasuredP ? DataType.Pxx : Measured == MeasuredTP ? DataType.TPxx : DataType.Txx;
                    case Sle: return DataType.TTxSE;
                    case Sse: return DataType.TTxSS;
                    default: return Measured == MeasuredP ? DataType.Pxy : Measured == MeasuredTP ? DataType.TPxy : DataType.Txy;
                }
            }
        }

        private void SetDataType(DataType dt)
        {
            string eq = Vle, measured = MeasuredT;
            switch (dt)
            {
                case DataType.Pxy: measured = MeasuredP; break;
                case DataType.TPxy: measured = MeasuredTP; break;
                case DataType.Txx: eq = Lle; break;
                case DataType.Pxx: eq = Lle; measured = MeasuredP; break;
                case DataType.TPxx: eq = Lle; measured = MeasuredTP; break;
                case DataType.TTxSE: eq = Sle; break;
                case DataType.TTxSS: eq = Sse; break;
            }
            ChoiceField(EquilibriumId).Value = eq;
            ChoiceField(MeasuredId).Value = measured;
        }

        /// <summary>The model the user picked.</summary>
        public string Model { get; private set; } = "NRTL";

        private ModelDefinition ModelDef => ModelRegistry.GetDefinition(Model);

        private string TUnit => Wizard.Choice(TUnitId) ?? "C";
        private string PUnit => Wizard.Choice(PUnitId) ?? "bar";

        private ICompoundConstantProperties Compound(string name) =>
            name != null && Compounds != null && Compounds.TryGetValue(name, out var c) ? c : null;

        private static string Fmt(double v, int digits = 5)
        {
            if (double.IsNaN(v)) return "-";
            var abs = Math.Abs(v);
            if (abs != 0 && (abs >= 1e6 || abs < 1e-4)) return v.ToString("E3", CultureInfo.CurrentCulture);
            return v.ToString("G" + digits, CultureInfo.CurrentCulture);
        }

        private static string Pct(double fraction) => double.IsNaN(fraction) ? "-" : (100 * fraction).ToString("0.###", CultureInfo.CurrentCulture);

        private static List<string> UnitsOf(UnitOfMeasure kind)
        {
            try { return new Units().GetUnitSet(kind); }
            catch { return new List<string>(); }
        }

        // ---------------------------------------------------------------------
        // Building the steps
        // ---------------------------------------------------------------------

        private void Build()
        {
            var w = Wizard;

            // 1. the starting point
            var s1 = w.AddStep(L10n.T("Starting Point"), L10n.T("Start a new regression, or open a case that you saved or one of the examples that come with DWSIM."));
            s1.IsVisible = () => !IsCallback;
            var start = s1.Add(new WizardChoiceField { Id = StartId, Value = StartNew });
            start.AddOption(StartNew, L10n.T("New Regression"), L10n.T("Pick the compounds, enter or search the experimental data, and fit the parameters of a model."), "new-simulation");
            start.AddOption(StartOpen, L10n.T("Open a Saved Case"), L10n.T("Continue a regression that you saved before."), "open-sim");
            var examples = ExampleFiles();
            if (examples.Count > 0)
                start.AddOption(StartExample, L10n.T("Open an Example"), L10n.T("The examples cover VLE, LLE and SLE data with activity models and equations of state."), "examples");
            var open = s1.Add(new WizardFileField { Id = OpenFileId, Label = L10n.T("Case file"), FilterName = L10n.T("Regression Case"), RequiredMessage = L10n.T("Pick the file of the case.") });
            open.Patterns.AddRange(new[] { "*.dwrsd", "*.dwrsd2", "*.json" });
            open.IsVisible = () => Wizard.Choice(StartId) == StartOpen;
            var example = s1.Add(new WizardPickField
            {
                Id = ExampleId,
                MultiSelect = false,
                TitleHeader = L10n.T("Example"),
                SearchPlaceholder = L10n.T("Search the examples"),
                VisibleRows = 8,
                RequiredMessage = L10n.T("Pick an example."),
                IsVisible = () => Wizard.Choice(StartId) == StartExample,
            });
            example.Columns.AddRange(new[] { L10n.T("Model"), L10n.T("Data") });
            example.Weights.AddRange(new[] { 2.4, 1.2, 1.0 });
            foreach (var kv in examples)
            {
                var item = new WizardPickItem { Id = kv.Key, Title = Path.GetFileNameWithoutExtension(kv.Key), Tag = kv.Value };
                try
                {
                    var c = RegressionCaseFile.Load(kv.Value);
                    item.Details = new[] { c.model, DataTypeName(c.datatype) };
                }
                catch { item.Details = new[] { "", "" }; }
                example.Items.Add(item);
            }
            s1.Validate = ValidateStart;

            // 2. the compounds and the kind of equilibrium
            var s2 = w.AddStep(L10n.T("Compounds"), L10n.T("Pick the two compounds of the data and the kind of equilibrium that was measured. The mole fractions of the data are those of the first compound."));
            s2.Add(new WizardTextField { Id = TitleId, Label = L10n.T("Title of the regression"), Placeholder = L10n.T("For example: ethanol and water at 1 atm") });
            s2.Add(new WizardInfoField
            {
                Id = PairId,
                Content = () => _missingNote != null && (Comp1 == null || Comp2 == null)
                    ? _missingNote
                    : L10n.T("The data are for {0} (1) and {1} (2).", Comp1 ?? "?", Comp2 ?? "?"),
                IsVisible = () => IsCallback || (Comp1 != null && Comp2 != null) || _missingNote != null,
            });
            foreach (var (id, label) in new[] { (Compound1Id, L10n.T("First compound")), (Compound2Id, L10n.T("Second compound")) })
            {
                var pick = s2.Add(new WizardPickField
                {
                    Id = id,
                    Label = label,
                    MultiSelect = false,
                    TitleHeader = L10n.T("Name"),
                    SearchPlaceholder = L10n.T("Search the compounds"),
                    VisibleRows = 5,
                    RequiredMessage = id == Compound1Id ? L10n.T("Pick the first compound.") : L10n.T("Pick the second compound."),
                    IsVisible = () => !IsCallback,
                });
                pick.Columns.AddRange(new[] { L10n.T("CAS Number"), L10n.T("Formula"), L10n.T("Database") });
                pick.Weights.AddRange(new[] { 2.4, 1.2, 1.2, 1.0 });
                if (Compounds != null)
                {
                    foreach (var c in Compounds.Values.Where(c => !string.IsNullOrWhiteSpace(c.Name)).OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase))
                        pick.Items.Add(new WizardPickItem { Id = c.Name, Title = c.Name, Details = new[] { c.CAS_Number ?? "", c.Formula ?? "", c.CurrentDB ?? "" }, Tag = c });
                }
            }
            var eq = s2.Add(new WizardChoiceField { Id = EquilibriumId, Label = L10n.T("Kind of equilibrium"), Value = Vle });
            eq.AddOption(Vle, L10n.T("Vapor-Liquid Equilibrium (VLE)"), L10n.T("Boiling points, dew points and the composition of the vapor."), "regression");
            eq.AddOption(Lle, L10n.T("Liquid-Liquid Equilibrium (LLE)"), L10n.T("The compositions of two liquid phases that don't mix."), "regression");
            eq.AddOption(Sle, L10n.T("Solid-Liquid Equilibrium (SLE)"), L10n.T("Melting points of mixtures with a eutectic: the liquidus and solidus temperatures."), "solid");
            eq.AddOption(Sse, L10n.T("Solid Solution"), L10n.T("Melting points of mixtures whose solids mix in any proportion."), "solid");
            var measured = s2.Add(new WizardChoiceField
            {
                Id = MeasuredId,
                Label = L10n.T("What the data keep constant"),
                Style = WizardChoiceStyle.Inline,
                Value = MeasuredT,
                IsVisible = () => Equilibrium == Vle || Equilibrium == Lle,
            });
            measured.AddOption(MeasuredT, L10n.T("The pressure"));
            measured.AddOption(MeasuredP, L10n.T("The temperature"));
            measured.AddOption(MeasuredTP, L10n.T("Neither (T and P measured)"));
            s2.Validate = () =>
            {
                if (!IsCallback)
                {
                    if (Comp1 == null) return L10n.T("Pick the first compound.");
                    if (Comp2 == null) return L10n.T("Pick the second compound.");
                }
                if (string.Equals(Comp1, Comp2, StringComparison.OrdinalIgnoreCase)) return L10n.T("Pick two different compounds.");
                return null;
            };

            // 3. the experimental data
            var s3 = w.AddStep(L10n.T("Experimental Data"), L10n.T("Type or paste the measured points, or search the databases. Untick a point in the first column to leave it out of the regression."));
            var constant = s3.Add(new WizardNumberField { Id = ConstantId, Unit = UnitOfMeasure.pressure, DisplayUnit = "bar" });
            constant.IsVisible = () => RegressionData.ConstantColumn(DataType).HasValue;
            var tunit = s3.Add(new WizardChoiceField { Id = TUnitId, Label = L10n.T("Temperature unit of the table"), Style = WizardChoiceStyle.List, Value = "C" });
            foreach (var u in UnitsOf(UnitOfMeasure.temperature)) tunit.AddOption(u, u);
            tunit.IsVisible = () => _tableColumns.Any(c => c == DataColumn.T || c == DataColumn.TL || c == DataColumn.TS);
            tunit.Changed = () => { SyncPointsFromTable(); ConfigureDataTable(); };
            var punit = s3.Add(new WizardChoiceField { Id = PUnitId, Label = L10n.T("Pressure unit of the table"), Style = WizardChoiceStyle.List, Value = "bar" });
            foreach (var u in UnitsOf(UnitOfMeasure.pressure)) punit.AddOption(u, u);
            punit.IsVisible = () => _tableColumns.Contains(DataColumn.P);
            punit.Changed = () => { SyncPointsFromTable(); ConfigureDataTable(); };
            var data = s3.Add(new WizardTableField { Id = DataId, CanAddRows = true, CanPaste = true });
            data.Changed = () => SyncPointsFromTable();
            s3.Add(new WizardCheckField { Id = UseTLId, Label = L10n.T("Fit the liquidus temperatures"), Value = true, IsVisible = () => RegressionData.IsSolid(DataType) });
            s3.Add(new WizardCheckField { Id = UseTSId, Label = L10n.T("Fit the solidus temperatures"), Value = true, IsVisible = () => RegressionData.IsSolid(DataType) });
            var importFile = s3.Add(new WizardFileField
            {
                Id = ImportFileId,
                Label = L10n.T("Import the points from a file"),
                FilterName = L10n.T("Spreadsheet or Text File"),
                Help = L10n.T("An XLSX workbook (first sheet), or a CSV, TSV or TXT file. A header row with T, P, x1, y1 (x1 and x2 for LLE, x1, Liquidus T and Solidus T for SLE) and the units, as in T (K), places the columns; without it, the columns go in the order of the table."),
            });
            importFile.Patterns.AddRange(DataImport.FilePatterns);
            importFile.Changed = () =>
            {
                var path = importFile.Value;
                if (string.IsNullOrWhiteSpace(path) || path == _lastImport || !File.Exists(path)) return;
                _lastImport = path;
                try { ImportFile(path); }
                catch (Exception ex) { _importNote = "✖ " + L10n.T("Couldn't import {0}: {1}", Path.GetFileName(path), ex.Message); }
            };
            s3.Add(new WizardCheckField { Id = ReplaceOnImportId, Label = L10n.T("An import replaces the points of the table"), Value = true });
            var dataActions = s3.Add(new WizardActionField { Id = DataActionsId });
            dataActions.AddAction(L10n.T("Paste From the Clipboard"), Actions.PasteClipboard);
            dataActions.AddAction(L10n.T("Search the KDB..."), Actions.SearchKdb);
            dataActions.AddAction(L10n.T("Search the Local Database..."), Actions.SearchLocal);
            dataActions.AddAction(L10n.T("Use All Points"), "", ctx => { SyncPointsFromTable(); foreach (var p in _points) p.Use = true; ConfigureDataTable(); return Task.CompletedTask; })
                .IsEnabled = () => _points.Count > 0;
            dataActions.AddAction(L10n.T("Clear the Table"), "", ctx => { _points.Clear(); ConfigureDataTable(); return Task.CompletedTask; })
                .IsEnabled = () => _points.Count > 0;
            var missing = s3.Add(new WizardActionField
            {
                Id = MissingId,
                AsMenu = true,
                Label = L10n.T("Calculate the Missing Values"),
                Help = L10n.T("Calculates the empty T, P, x1 or y1 of each point from the values it has, with a model and the parameters of its databank."),
                IsVisible = () => RegressionData.IsVLE(DataType),
            });
            foreach (var m in new[] { "NRTL", "UNIQUAC", "Peng-Robinson", "Soave-Redlich-Kwong", "PRSV2-M", "PRSV2-VL" })
            {
                var model = m;
                var a = missing.AddAction(model, "", ctx => CalculateMissingAsync(model, ctx));
                a.IsLong = true;
            }
            s3.Add(new WizardInfoField { Id = DataCheckId, Content = DataCheckText });
            s3.Add(new WizardChartField { Id = DataChartId, Height = 280, Content = DataChart });
            s3.Entering = () =>
            {
                ConfigureConstant();
                ConfigureDataTable();
            };
            s3.Validate = () =>
            {
                SyncPointsFromTable();
                var c = ToCase();
                var issues = RegressionData.Check(c, ModelDef?.ParameterCount ?? 1);
                var error = issues.FirstOrDefault(i => i.IsError);
                return error == null ? null : IssueText(error);
            };

            // 4. the model
            var s4 = w.AddStep(L10n.T("Model"), L10n.T("Pick the model whose interaction parameters you want to fit, and check the initial values and the limits of the parameters."));
            var recommended = s4.Add(new WizardChoiceField { Id = RecommendedId, Label = L10n.T("Recommended for these compounds and data") });
            recommended.IsVisible = () => recommended.Options.Count > 0;
            recommended.Changed = () => { if (recommended.Value != null) SetModel(recommended.Value); };
            var other = s4.Add(new WizardChoiceField { Id = OtherModelId, Label = L10n.T("Model"), Style = WizardChoiceStyle.List });
            foreach (var d in ModelRegistry.AllModels()) other.AddOption(d.Name, d.Name);
            other.Changed = () => { if (other.Value != null) SetModel(other.Value); };
            s4.Add(new WizardInfoField { Id = ModelInfoId, Content = ModelText });
            var pars = s4.Add(new WizardTableField { Id = ParametersId, Label = L10n.T("Parameters"), CanAddRows = false });
            pars.AddColumn("name", L10n.T("Parameter")).ReadOnly = true;
            pars.AddColumn("initial", L10n.T("Initial value"), WizardColumnKind.Number).Digits = 6;
            pars.AddColumn("lower", L10n.T("Lower limit"), WizardColumnKind.Number).Digits = 6;
            pars.AddColumn("upper", L10n.T("Upper limit"), WizardColumnKind.Number).Digits = 6;
            pars.AddColumn("fixed", L10n.T("Fixed"), WizardColumnKind.Check).Weight = 0.5;
            pars.Changed = SyncParametersFromTable;
            var parActions = s4.Add(new WizardActionField { Id = ParameterActionsId });
            var estimate = parActions.AddAction(L10n.T("Estimate With UNIFAC"), "", ctx => EstimateAsync("UNIFAC", ctx));
            estimate.IsLong = true;
            estimate.IsEnabled = () => ModelDef?.AllowEstimators == true;
            var estimateModfac = parActions.AddAction(L10n.T("Estimate With Modified UNIFAC (Dortmund)"), "", ctx => EstimateAsync("MODFAC", ctx));
            estimateModfac.IsLong = true;
            estimateModfac.IsEnabled = () => ModelDef?.AllowEstimators == true;
            parActions.AddAction(L10n.T("Use the Databank Values"), "", ctx => { UseDatabank(); return Task.CompletedTask; })
                .IsEnabled = () => DatabankValues() != null;
            parActions.AddAction(L10n.T("Reset the Parameters"), "", ctx => { ResetParameters(); return Task.CompletedTask; });
            s4.Add(new WizardCheckField
            {
                Id = IdealVaporId,
                Label = L10n.T("Ideal vapor (otherwise Peng-Robinson for the vapor)"),
                Value = true,
                IsVisible = () => ModelDef?.AllowIdealVaporOption == true && !RegressionData.IsLLE(DataType),
            });
            s4.Add(new WizardCheckField
            {
                Id = TemperatureDependentId,
                Label = L10n.T("Fit temperature-dependent parameters (A + B T + C T²)"),
                Help = L10n.T("Fits the parameters at each temperature, and then a parabola in T to them. It needs at least three points at different temperatures."),
                IsVisible = () => RegressionStudy.SupportsTemperatureDependence(ToCase(false)),
            });
            s4.Entering = EnterModel;
            s4.Validate = () =>
            {
                SyncParametersFromTable();
                for (int i = 0; i < _parameters.Count; i++)
                {
                    var p = _parameters[i];
                    if (double.IsNaN(p[0]) || double.IsNaN(p[1]) || double.IsNaN(p[2])) return L10n.T("Fill in the initial value and the limits of every parameter.");
                    if (p[1] > p[2]) return L10n.T("The lower limit of {0} is above its upper limit.", ModelDef.DefaultRows[i].Label);
                    if (!_fixed[i] && (p[0] < p[1] || p[0] > p[2])) return L10n.T("The initial value of {0} is outside its limits.", ModelDef.DefaultRows[i].Label);
                }
                if (ModelAdvisor.Suitability(Model, DataType) == ModelAdvisor.Unsuitability.NoLiquidSplit)
                    return L10n.T("The Wilson model can't describe two liquid phases. Pick NRTL or UNIQUAC for LLE data.");
                return null;
            };

            // 5. the options of the optimizer
            var s5 = w.AddStep(L10n.T("Regression Options"), L10n.T("The defaults suit most data: you can go on without changing anything."));
            var objective = s5.Add(new WizardChoiceField { Id = ObjectiveId, Label = L10n.T("What the regression minimizes"), Value = ObjectiveBoth });
            objective.IsVisible = () => RegressionData.IsVLE(DataType) && DataType != DataType.TPxy;
            objective.AddOption(ObjectiveBoth, L10n.T("Temperature or Pressure, and Vapor Composition"), L10n.T("The sum of the squared deviations of the calculated bubble temperature or pressure and of the vapor mole fraction. Recommended."));
            objective.AddOption(ObjectiveState, L10n.T("Temperature or Pressure Only"), L10n.T("When the data don't have the vapor composition, or it is less reliable."));
            objective.AddOption(ObjectiveComposition, L10n.T("Vapor Composition Only"), L10n.T("When the temperatures or the pressures are less reliable."));
            s5.Add(new WizardCheckField
            {
                Id = WeightedId,
                Label = L10n.T("Relative deviations (divide each deviation by the measured value)"),
                Help = L10n.T("Gives the small values as much weight as the large ones."),
                IsVisible = () => !RegressionData.IsSolid(DataType),
            });
            var method = s5.Add(new WizardChoiceField { Id = MethodId, Label = L10n.T("Optimizer"), Style = WizardChoiceStyle.List, Value = Methods[0] });
            foreach (var m in Methods) method.AddOption(m, m);
            s5.Add(new WizardNumberField { Id = ToleranceId, Label = L10n.T("Tolerance"), Value = 0.00001, Minimum = 1e-14, Maximum = 1, RangeMessage = L10n.T("The tolerance must be between 1E-14 and 1.") });
            s5.Add(new WizardNumberField { Id = IterationsId, Label = L10n.T("Maximum number of iterations"), Value = 250, Minimum = 1, Maximum = 100000, RangeMessage = L10n.T("The number of iterations must be between 1 and 100000.") });

            // 6. the run
            var s6 = w.AddStep(L10n.T("Run"), L10n.T("Run the regression. You can cancel it at any time, and the best parameters found until then are kept."));
            s6.Add(new WizardInfoField { Id = RunSummaryId, Content = RunSummary });
            var runActions = s6.Add(new WizardActionField { Id = RunActionsId });
            var run = runActions.AddAction(L10n.T("Run the Regression"), "", ctx => RunAsync(ctx, false));
            run.IsLong = true;
            run.CanCancel = true;
            var once = runActions.AddAction(L10n.T("Calculate With the Initial Values"), "", ctx => RunAsync(ctx, true));
            once.IsLong = true;
            once.CanCancel = true;
            s6.Add(new WizardChartField { Id = ProgressChartId, Height = 220, Content = ProgressChart });
            s6.Add(new WizardInfoField { Id = LogId, Label = L10n.T("Log"), Monospace = true, LogHeight = 150, Content = () => { lock (_logLock) return _log.ToString(); } });
            s6.Validate = () =>
            {
                if (Result == null) return L10n.T("Run the regression before you go on.");
                if (!IsCurrent) return L10n.T("The data, the model or the options changed after the last run. Run the regression again.");
                if (!string.IsNullOrEmpty(Result.ErrorMessage)) return L10n.T("The regression failed: {0}", Result.ErrorMessage);
                if (Result.Parameters.Count == 0) return L10n.T("The regression didn't find any parameters. Check the data and the initial values, and run it again.");
                return null;
            };

            // 7. the results
            var s7 = w.AddStep(L10n.T("Results"), L10n.T("Compare the model with the data. To improve the fit, go back to the data, the model or the options with the steps on the left, and run again."));
            s7.Add(new WizardInfoField { Id = ResultSummaryId, Content = ResultSummary });
            var resultActions = s7.Add(new WizardActionField { Id = ResultActionsId });
            resultActions.AddAction(L10n.T("Use These Values as the Initial Values"), "", ctx => { UseResultAsInitial(); return Task.CompletedTask; })
                .IsEnabled = () => Result?.Values?.Length > 0 && !Result.TemperatureDependent;
            var chartKind = s7.Add(new WizardChoiceField { Id = ChartKindId, Label = L10n.T("Chart"), Style = WizardChoiceStyle.Inline, Value = ChartDiagram });
            chartKind.AddOption(ChartDiagram, L10n.T("Phase diagram"));
            chartKind.AddOption(ChartParity, L10n.T("Calculated against measured"));
            chartKind.AddOption(ChartDeviation, L10n.T("Deviation of each point"));
            s7.Add(new WizardChartField { Id = ResultChartId, Height = 320, Content = ResultChart });
            s7.Add(new WizardTableField { Id = PointsId, Label = L10n.T("Points"), CanAddRows = false });
            s7.Entering = FillPointsTable;

            // 8. what to do with the result
            var s8 = w.AddStep(L10n.T("Use the Results"), IsCallback
                ? L10n.T("Finish sends the parameters to the property package editor that opened the regression.")
                : L10n.T("Pick what Finish does with the parameters. You can also keep the case and open it again later."));
            s8.Add(new WizardInfoField { Id = CallbackInfoId, Content = ParametersText, IsVisible = () => IsCallback });
            var transfer = s8.Add(new WizardCheckField { Id = TransferId, Label = L10n.T("Write the parameters into a property package of the flowsheet") });
            transfer.IsVisible = () => !IsCallback && AcceptingPackages().Count > 0;
            transfer.Value = Flowsheet != null;
            var package = s8.Add(new WizardChoiceField { Id = PackageId, Label = L10n.T("Property package"), Style = WizardChoiceStyle.List });
            package.IsVisible = () => transfer.Visible() && transfer.Value;
            s8.Add(new WizardCheckField { Id = SaveCaseId, Label = L10n.T("Save the regression case"), IsVisible = () => !IsCallback });
            var caseFile = s8.Add(new WizardFileField { Id = CaseFileId, Label = L10n.T("Case file"), FilterName = L10n.T("Regression Case"), Save = true });
            caseFile.Patterns.Add("*.dwrsd");
            caseFile.IsVisible = () => !IsCallback && Wizard.Checked(SaveCaseId);
            s8.Add(new WizardCheckField { Id = SaveDatabaseId, Label = L10n.T("Add the parameters to an interaction parameter database (XML)"), Help = L10n.T("A property package can load the parameters of this file in its editor. Parameters of the same pair and model in the file are replaced."), IsVisible = () => !IsCallback });
            var dbFile = s8.Add(new WizardFileField { Id = DatabaseFileId, Label = L10n.T("Database file"), FilterName = L10n.T("XML File"), Save = true });
            dbFile.Patterns.Add("*.xml");
            dbFile.IsVisible = () => !IsCallback && Wizard.Checked(SaveDatabaseId);
            s8.Add(new WizardCheckField { Id = ExportId, Label = L10n.T("Export the table of points (CSV)"), IsVisible = () => !IsCallback });
            var exportFile = s8.Add(new WizardFileField { Id = ExportFileId, Label = L10n.T("CSV file"), FilterName = L10n.T("CSV File"), Save = true });
            exportFile.Patterns.Add("*.csv");
            exportFile.IsVisible = () => !IsCallback && Wizard.Checked(ExportId);
            s8.Entering = EnterUse;
            s8.Validate = () =>
            {
                if (IsCallback) return null;
                if (transfer.Visible() && transfer.Value && string.IsNullOrEmpty(package.Value)) return L10n.T("Pick the property package that takes the parameters.");
                if (Wizard.Checked(SaveCaseId) && string.IsNullOrWhiteSpace(Wizard.Text(CaseFileId))) return L10n.T("Pick the file of the case.");
                if (Wizard.Checked(SaveDatabaseId) && string.IsNullOrWhiteSpace(Wizard.Text(DatabaseFileId))) return L10n.T("Pick the database file.");
                if (Wizard.Checked(ExportId) && string.IsNullOrWhiteSpace(Wizard.Text(ExportFileId))) return L10n.T("Pick the CSV file.");
                return null;
            };

            if (!IsCallback)
            {
                var result = w.AddResultStep(L10n.T("Done"), L10n.T("Finish did the following:"));
                result.Add(new WizardInfoField { Id = ReportId, Content = () => string.Join(Environment.NewLine, Report) });
            }

            w.Finishing = Finish;
            w.ConfirmClose = () => Result != null && Result.Succeeded && !_resultKept
                ? L10n.T("Close the Data Regression without keeping the result? The parameters aren't saved anywhere yet.")
                : null;

            ResetParameters();
        }

        // ---------------------------------------------------------------------
        // Start
        // ---------------------------------------------------------------------

        /// <summary>The shipped examples, by file name.</summary>
        private static Dictionary<string, string> ExampleFiles()
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                foreach (var f in DWSIM.SharedClasses.Welcome.WelcomeExamples.ListSamples())
                    if (string.Equals(Path.GetExtension(f), ".dwrsd", StringComparison.OrdinalIgnoreCase)) d[Path.GetFileName(f)] = f;
            }
            catch { }
            return d;
        }

        private string ValidateStart()
        {
            string path = null;
            switch (Wizard.Choice(StartId))
            {
                case StartOpen:
                    path = Wizard.Text(OpenFileId);
                    if (string.IsNullOrWhiteSpace(path)) return L10n.T("Pick the file of the case.");
                    break;
                case StartExample:
                    var item = Pick(ExampleId).Item(Pick(ExampleId).Value ?? "");
                    if (item == null) return L10n.T("Pick an example.");
                    path = item.Tag as string;
                    break;
                default:
                    if (_loadedFrom != null && _loadedFrom != "initial") NewCase();
                    _loadedFrom = null;
                    return null;
            }
            if (path == _loadedFrom) return null;
            RegressionCase c;
            try
            {
                c = RegressionCaseFile.Load(path);
                LoadCase(c);
                _loadedFrom = path;
                if (Wizard.Choice(StartId) == StartOpen) _caseFile = path;
            }
            catch (Exception ex)
            {
                return L10n.T("Could not open the case: {0}", ex.Message);
            }
            var missing = new[] { c.comp1, c.comp2 }.Where(n => Compound(n) == null).ToList();
            _missingNote = missing.Count > 0
                ? L10n.T("The case uses {0}, which this installation doesn't have in its databanks. Pick another compound.", string.Join(", ", missing))
                : null;
            return null;
        }

        private void NewCase()
        {
            _points.Clear();
            Pick(Compound1Id).Value = null;
            Pick(Compound2Id).Value = null;
            ((WizardTextField)Wizard.Field(TitleId)).Value = "";
            _description = "";
            _caseFile = "";
            Result = null;
            ResetParameters();
        }

        /// <summary>Fills the wizard from a case: compounds, data, model, parameters and options.</summary>
        public void LoadCase(RegressionCase c)
        {
            RegressionCaseFile.Normalize(c);
            Pick(Compound1Id).Value = Compound(c.comp1) != null ? c.comp1 : null;
            Pick(Compound2Id).Value = Compound(c.comp2) != null ? c.comp2 : null;
            ((WizardTextField)Wizard.Field(TitleId)).Value = c.title ?? "";
            _description = c.description ?? "";
            SetDataType(c.datatype);
            ChoiceField(TUnitId).Value = string.IsNullOrEmpty(c.tunit) ? "C" : c.tunit;
            ChoiceField(PUnitId).Value = string.IsNullOrEmpty(c.punit) ? "bar" : c.punit;
            _points.Clear();
            var cols = RegressionData.Columns(c.datatype);
            var constant = RegressionData.ConstantColumn(c.datatype);
            for (int i = 0; i < c.x1p.Count; i++)
            {
                var p = new Point { Use = i >= c.checkp.Count || (bool)c.checkp[i] };
                foreach (var col in cols)
                {
                    var v = RegressionData.Value(c, col, i);
                    if (constant.HasValue && constant.Value == col) continue;
                    p.Set(col, ToSI(col, v, c.tunit, c.punit));
                }
                _points.Add(p);
            }
            var cf = (WizardNumberField)Wizard.Field(ConstantId);
            if (constant.HasValue)
            {
                var v = RegressionData.Value(c, constant.Value, 0);
                ConfigureConstant();
                cf.DisplayUnit = constant.Value == DataColumn.T ? c.tunit : c.punit;
                cf.Value = ToSI(constant.Value, v, c.tunit, c.punit);
            }
            Wizard.Field(UseTLId).Let<WizardCheckField>(f => f.Value = c.useTLdata);
            Wizard.Field(UseTSId).Let<WizardCheckField>(f => f.Value = c.useTSdata);
            Wizard.Field(IdealVaporId).Let<WizardCheckField>(f => f.Value = c.idealvapormodel);
            ChoiceField(MethodId).Value = Methods.Contains(c.method) ? c.method : Methods[0];
            ((WizardNumberField)Wizard.Field(ToleranceId)).Value = c.tolerance > 0 ? c.tolerance : 0.00001;
            ((WizardNumberField)Wizard.Field(IterationsId)).Value = c.maxits > 0 ? c.maxits : 250;
            var obj = c.objfunction ?? "";
            ChoiceField(ObjectiveId).Value = obj.Contains("T/P+y") ? ObjectiveBoth : obj.Contains("min y") ? ObjectiveComposition : ObjectiveState;
            Wizard.Field(WeightedId).Let<WizardCheckField>(f => f.Value = obj.StartsWith("Weighted", StringComparison.Ordinal));
            Model = ModelRegistry.Contains(c.model) ? c.model : "NRTL";
            var def = ModelDef;
            _parameters.Clear();
            _fixed.Clear();
            for (int i = 0; i < def.ParameterCount; i++)
            {
                _parameters.Add(new[] { CaseAccessor.GetInitial(c, i), CaseAccessor.GetLowerBound(c, i), CaseAccessor.GetUpperBound(c, i) });
                _fixed.Add(CaseAccessor.GetFixed(c, i));
            }
            _parametersModel = Model;
            FillParametersTable();
            ChoiceField(OtherModelId).Value = Model;
            Result = null;
            lock (_logLock)
            {
                _log.Clear();
                if (!string.IsNullOrWhiteSpace(c.results)) _log.AppendLine(c.results.TrimEnd());
            }
        }

        private static double ToSI(DataColumn col, double v, string tunit, string punit)
        {
            if (double.IsNaN(v)) return v;
            switch (col)
            {
                case DataColumn.T:
                case DataColumn.TL:
                case DataColumn.TS:
                    return Converter.ConvertToSI(tunit, v);
                case DataColumn.P:
                    return Converter.ConvertToSI(punit, v);
                default:
                    return v;
            }
        }

        private static double FromSI(DataColumn col, double v, string tunit, string punit)
        {
            if (double.IsNaN(v)) return v;
            switch (col)
            {
                case DataColumn.T:
                case DataColumn.TL:
                case DataColumn.TS:
                    return Converter.ConvertFromSI(tunit, v);
                case DataColumn.P:
                    return Converter.ConvertFromSI(punit, v);
                default:
                    return v;
            }
        }

        // ---------------------------------------------------------------------
        // Data
        // ---------------------------------------------------------------------

        public static string DataTypeName(DataType dt)
        {
            switch (dt)
            {
                case DataType.Txy: return L10n.T("VLE, T-x-y");
                case DataType.Pxy: return L10n.T("VLE, P-x-y");
                case DataType.TPxy: return L10n.T("VLE, T-P-x-y");
                case DataType.Txx: return L10n.T("LLE, T-x-x");
                case DataType.Pxx: return L10n.T("LLE, P-x-x");
                case DataType.TPxx: return L10n.T("LLE, T-P-x-x");
                case DataType.TTxSE: return L10n.T("SLE, eutectic");
                default: return L10n.T("SLE, solid solution");
            }
        }

        private string ColumnTitle(DataColumn c)
        {
            switch (c)
            {
                case DataColumn.T: return L10n.T("T");
                case DataColumn.P: return L10n.T("P");
                case DataColumn.X1: return RegressionData.IsLLE(DataType) ? L10n.T("x1, liquid 1") : L10n.T("x1");
                case DataColumn.X2: return L10n.T("x1, liquid 2");
                case DataColumn.Y1: return L10n.T("y1");
                case DataColumn.TL: return L10n.T("Liquidus T");
                default: return L10n.T("Solidus T");
            }
        }

        /// <summary>The number field of the value that the data keep constant: its label and its kind of unit.</summary>
        private void ConfigureConstant()
        {
            var f = (WizardNumberField)Wizard.Field(ConstantId);
            var constant = RegressionData.ConstantColumn(DataType);
            if (!constant.HasValue) return;
            var isT = constant.Value == DataColumn.T;
            var kind = isT ? UnitOfMeasure.temperature : UnitOfMeasure.pressure;
            if (f.Unit != kind)
            {
                f.Unit = kind;
                f.DisplayUnit = isT ? TUnit : PUnit;
                f.Value = double.NaN;
                f.Rebuild();
            }
            f.Label = isT ? L10n.T("Temperature of the data") : L10n.T("Pressure of the data");
            f.RequiredMessage = isT ? L10n.T("Enter the temperature of the data.") : L10n.T("Enter the pressure of the data.");
        }

        /// <summary>Sets the columns of the data table for the data type and the units, and fills it from the points.</summary>
        private void ConfigureDataTable()
        {
            var t = Table(DataId);
            var constant = RegressionData.ConstantColumn(DataType);
            _tableColumns.Clear();
            _tableColumns.AddRange(RegressionData.Columns(DataType).Where(c => !(constant.HasValue && constant.Value == c)));
            t.Columns.Clear();
            t.AddColumn("use", L10n.T("Use"), WizardColumnKind.Check).Weight = 0.45;
            foreach (var c in _tableColumns)
            {
                var col = t.AddColumn(c.ToString(), ColumnTitle(c), WizardColumnKind.Number);
                col.Digits = 6;
                if (c == DataColumn.T || c == DataColumn.TL || c == DataColumn.TS)
                {
                    col.Unit = UnitOfMeasure.temperature;
                    col.DisplayUnit = TUnit;
                }
                else if (c == DataColumn.P)
                {
                    col.Unit = UnitOfMeasure.pressure;
                    col.DisplayUnit = PUnit;
                }
            }
            t.NewRow = () =>
            {
                var r = new object[t.Columns.Count];
                r[0] = true;
                for (int i = 1; i < r.Length; i++) r[i] = double.NaN;
                return r;
            };
            t.Help = L10n.T("x1 and y1 are the mole fractions of {0} in the liquid and in the vapor. Paste a block of cells from a spreadsheet with Ctrl+V.", Comp1 ?? L10n.T("the first compound"));
            FillDataTable();
            t.Rebuild();
        }

        private void FillDataTable()
        {
            var t = Table(DataId);
            t.Rows.Clear();
            foreach (var p in _points)
            {
                var r = new object[_tableColumns.Count + 1];
                r[0] = p.Use;
                for (int i = 0; i < _tableColumns.Count; i++) r[i + 1] = p.Get(_tableColumns[i]);
                t.Rows.Add(r);
            }
            t.RowsChanged();
        }

        /// <summary>Copies the rows of the table into the points; the columns that the table doesn't show keep their values.</summary>
        private void SyncPointsFromTable()
        {
            var t = Table(DataId);
            if (t.Columns.Count != _tableColumns.Count + 1) return;
            var rows = t.Rows.Where(r => r != null && r.Skip(1).Any(v => v is double d && !double.IsNaN(d))).ToList();
            for (int k = 0; k < rows.Count; k++)
            {
                if (k >= _points.Count) _points.Add(new Point());
                var p = _points[k];
                p.Use = rows[k][0] is bool b ? b : true;
                for (int i = 0; i < _tableColumns.Count; i++) p.Set(_tableColumns[i], rows[k][i + 1] is double d ? d : double.NaN);
            }
            if (_points.Count > rows.Count) _points.RemoveRange(rows.Count, _points.Count - rows.Count);
        }

        /// <summary>
        /// Adds points that a search found, with their temperatures and pressures in <paramref name="tunit"/> and
        /// <paramref name="punit"/>. <paramref name="replace"/> drops the points the table had.
        /// </summary>
        public void AddPoints(IEnumerable<RegressionDataPoint> points, string tunit, string punit, bool replace)
        {
            SyncPointsFromTable();
            if (replace) _points.Clear();
            var list = points.ToList();
            var constant = RegressionData.ConstantColumn(DataType);
            foreach (var d in list)
            {
                var p = new Point
                {
                    Use = d.Use,
                    T = d.T != 0 ? Converter.ConvertToSI(tunit, d.T) : double.NaN,
                    P = d.P != 0 ? Converter.ConvertToSI(punit, d.P) : double.NaN,
                    X1 = d.X1,
                    X2 = d.X2,
                    Y1 = d.Y1,
                    TL = d.TL != 0 ? Converter.ConvertToSI(tunit, d.TL) : double.NaN,
                    TS = d.TS != 0 ? Converter.ConvertToSI(tunit, d.TS) : double.NaN,
                };
                _points.Add(p);
            }
            // the constant of the data set comes from the first point that has it
            if (constant.HasValue)
            {
                var f = (WizardNumberField)Wizard.Field(ConstantId);
                var v = _points.Select(p => p.Get(constant.Value)).FirstOrDefault(x => !double.IsNaN(x));
                if (v != 0 && !double.IsNaN(v)) f.Value = v;
            }
            FillDataTable();
        }

        /// <summary>Imports the points of a spreadsheet or a text file. Returns the number of points.</summary>
        public int ImportFile(string path) => ImportTable(DataImport.ReadFile(path), Path.GetFileName(path));

        /// <summary>Imports the points of a block of text, as the clipboard gives it. Returns the number of points.</summary>
        public int ImportText(string text) => ImportTable(DataImport.ReadText(text ?? ""), L10n.T("the clipboard"));

        private int ImportTable(ImportedTable t, string source)
        {
            SyncPointsFromTable();
            var cols = DataImport.MapColumns(t, _tableColumns.ToList(), UnitsOf(UnitOfMeasure.temperature), UnitsOf(UnitOfMeasure.pressure));
            if (cols.Count == 0 || t.Rows.Count == 0)
                throw new InvalidOperationException(L10n.T("The columns of {0} weren't recognized. Name them T, P, x1 and y1, or put them in the order of the table.", source));
            var added = new List<Point>();
            foreach (var row in t.Rows)
            {
                var p = new Point();
                var any = false;
                foreach (var c in cols)
                {
                    if (c.Index >= row.Length) continue;
                    var v = DataImport.ParseNumber(row[c.Index]);
                    if (double.IsNaN(v)) continue;
                    any = true;
                    var isT = c.Column == DataColumn.T || c.Column == DataColumn.TL || c.Column == DataColumn.TS;
                    var unit = !string.IsNullOrEmpty(c.Unit) ? c.Unit : isT ? TUnit : PUnit;
                    p.Set(c.Column, ToSI(c.Column, v, unit, unit));
                }
                if (any) added.Add(p);
            }
            if (added.Count == 0) throw new InvalidOperationException(L10n.T("{0} doesn't have any number in the recognized columns.", source));
            if (Wizard.Checked(ReplaceOnImportId)) _points.Clear();
            _points.AddRange(added);
            var constant = RegressionData.ConstantColumn(DataType);
            if (constant.HasValue && cols.Any(c => c.Column == constant.Value))
            {
                var v = added.Select(p => p.Get(constant.Value)).FirstOrDefault(x => !double.IsNaN(x));
                if (!double.IsNaN(v) && v != 0) ((WizardNumberField)Wizard.Field(ConstantId)).Value = v;
            }
            FillDataTable();
            var names = string.Join(", ", cols.Select(c => ColumnTitle(c.Column) + (string.IsNullOrEmpty(c.Unit) ? "" : " (" + c.Unit + ")")));
            _importNote = L10n.N("{0} point imported from {1}, with the columns {2}.", "{0} points imported from {1}, with the columns {2}.", added.Count, added.Count, source, names);
            return added.Count;
        }

        /// <summary>The case of the wizard as it stands, in the units of the table.</summary>
        public RegressionCase ToCase(bool includeParameters = true)
        {
            SyncParametersFromTable();
            var dt = DataType;
            var c = new RegressionCase
            {
                comp1 = Comp1,
                comp2 = Comp2,
                datatype = dt,
                model = Model,
                tunit = TUnit,
                punit = PUnit,
                title = Wizard.Text(TitleId) ?? "",
                description = _description,
                filename = _caseFile,
                method = Wizard.Choice(MethodId) ?? Methods[0],
                tolerance = Wizard.Number(ToleranceId),
                maxits = Wizard.Number(IterationsId),
                idealvapormodel = Wizard.Checked(IdealVaporId),
                useTLdata = Wizard.Checked(UseTLId),
                useTSdata = Wizard.Checked(UseTSId),
            };
            if (double.IsNaN(c.tolerance)) c.tolerance = 0.00001;
            if (double.IsNaN(c.maxits)) c.maxits = 250;
            var weighted = Wizard.Checked(WeightedId) ? "Weighted " : "";
            switch (Wizard.Choice(ObjectiveId))
            {
                case ObjectiveState: c.objfunction = weighted + "Least Squares (min T/P)"; break;
                case ObjectiveComposition: c.objfunction = weighted + "Least Squares (min y/x)"; break;
                default: c.objfunction = weighted + "Least Squares (min T/P+y/x)"; break;
            }
            var constant = RegressionData.ConstantColumn(dt);
            var constantValue = Wizard.Number(ConstantId);
            foreach (var p in _points)
            {
                c.checkp.Add(p.Use);
                foreach (var col in new[] { DataColumn.T, DataColumn.P, DataColumn.X1, DataColumn.X2, DataColumn.Y1, DataColumn.TL, DataColumn.TS })
                {
                    var v = constant.HasValue && constant.Value == col ? constantValue : p.Get(col);
                    RegressionData.ListFor(c, col).Add(FromSI(col, v, c.tunit, c.punit));
                }
            }
            if (includeParameters && ModelDef != null)
            {
                for (int i = 0; i < Math.Min(_parameters.Count, ModelDef.ParameterCount); i++)
                {
                    CaseAccessor.SetInitial(c, i, _parameters[i][0]);
                    CaseAccessor.SetLowerBound(c, i, _parameters[i][1]);
                    CaseAccessor.SetUpperBound(c, i, _parameters[i][2]);
                    CaseAccessor.SetFixed(c, i, _fixed[i]);
                }
            }
            lock (_logLock) c.results = _log.ToString();
            return c;
        }

        private string IssueText(DataIssue i)
        {
            var row = i.Row + 1;
            var col = ColumnTitle(i.Column);
            switch (i.Kind)
            {
                case DataIssueKind.FractionOutOfRange: return L10n.T("Point {0}: {1} must be between 0 and 1.", row, col);
                case DataIssueKind.MissingValue: return L10n.T("Point {0}: {1} is empty.", row, col);
                case DataIssueKind.Duplicate: return L10n.T("Point {0} repeats point {1}.", row, i.OtherRow + 1);
                case DataIssueKind.NotPositive: return L10n.T("Point {0}: {1} must be above zero.", row, col);
                case DataIssueKind.TooFewPoints: return L10n.T("The table has fewer points in use than the model has parameters, so the fit isn't unique.");
                case DataIssueKind.ConstantMissing:
                    return i.Column == DataColumn.T ? L10n.T("Enter the temperature of the data.") : L10n.T("Enter the pressure of the data.");
                case DataIssueKind.SamePhases: return L10n.T("Point {0}: the two liquids have the same composition.", row);
                default: return L10n.T("Add at least one point.");
            }
        }

        private string DataCheckText()
        {
            SyncPointsFromTable();
            var sb = new StringBuilder();
            if (!string.IsNullOrEmpty(_importNote)) sb.AppendLine(_importNote);
            if (_points.Count == 0) return (sb + L10n.T("The table is empty. Type the points, paste them, import a file, or search the databases.")).TrimEnd();
            var c = ToCase(false);
            var issues = RegressionData.Check(c, ModelDef?.ParameterCount ?? 1);
            sb.AppendLine(L10n.N("{0} point in use of {1}.", "{0} points in use of {1}.", _points.Count(p => p.Use), _points.Count(p => p.Use), _points.Count));
            foreach (var i in issues.Take(6)) sb.AppendLine((i.IsError ? "✖ " : "⚠ ") + IssueText(i));
            if (issues.Count > 6) sb.AppendLine(L10n.N("... and {0} more.", "... and {0} more.", issues.Count - 6, issues.Count - 6));
            if (issues.All(i => !i.IsError) && (DataType == DataType.Txy || DataType == DataType.Pxy))
            {
                var h = RegressionData.Herington(c, Compounds);
                if (h.Applicable)
                {
                    var line = DataType == DataType.Txy
                        ? L10n.T("Herington consistency test: D = {0} %, J = {1} %, D - J = {2} %.", Fmt(h.D, 3), Fmt(h.J, 3), Fmt(h.D - h.J, 3))
                        : L10n.T("Herington consistency test: D = {0} %.", Fmt(h.D, 3));
                    sb.AppendLine(line);
                    sb.AppendLine(h.Passed
                        ? L10n.T("The data pass the test (the limit is 10 %).")
                        : L10n.T("The data fail the test (the limit is 10 %): check the vapor compositions, or fit the temperatures or pressures only."));
                }
            }
            return sb.ToString().TrimEnd();
        }

        private WizardChart DataChart()
        {
            SyncPointsFromTable();
            var chart = new WizardChart { EmptyText = L10n.T("The chart shows the points once the table has them.") };
            var used = _points.Where(p => p.Use).ToList();
            var c1 = Comp1 ?? L10n.T("compound 1");
            switch (DataType)
            {
                case DataType.Txy:
                case DataType.TPxy:
                    chart.XTitle = L10n.T("Mole fraction of {0}", c1);
                    chart.YTitle = L10n.T("T ({0})", TUnit);
                    chart.AddSeries(L10n.T("Liquid"), used.Select(p => p.X1), used.Select(p => Converter.ConvertFromSI(TUnit, p.T)), WizardSeriesStyle.Points);
                    chart.AddSeries(L10n.T("Vapor"), used.Select(p => p.Y1), used.Select(p => Converter.ConvertFromSI(TUnit, p.T)), WizardSeriesStyle.Points);
                    break;
                case DataType.Pxy:
                    chart.XTitle = L10n.T("Mole fraction of {0}", c1);
                    chart.YTitle = L10n.T("P ({0})", PUnit);
                    chart.AddSeries(L10n.T("Liquid"), used.Select(p => p.X1), used.Select(p => Converter.ConvertFromSI(PUnit, p.P)), WizardSeriesStyle.Points);
                    chart.AddSeries(L10n.T("Vapor"), used.Select(p => p.Y1), used.Select(p => Converter.ConvertFromSI(PUnit, p.P)), WizardSeriesStyle.Points);
                    break;
                case DataType.Txx:
                case DataType.TPxx:
                    chart.XTitle = L10n.T("Mole fraction of {0}", c1);
                    chart.YTitle = L10n.T("T ({0})", TUnit);
                    chart.AddSeries(L10n.T("Liquid 1"), used.Select(p => p.X1), used.Select(p => Converter.ConvertFromSI(TUnit, p.T)), WizardSeriesStyle.Points);
                    chart.AddSeries(L10n.T("Liquid 2"), used.Select(p => p.X2), used.Select(p => Converter.ConvertFromSI(TUnit, p.T)), WizardSeriesStyle.Points);
                    break;
                case DataType.Pxx:
                    chart.XTitle = L10n.T("Mole fraction of {0}", c1);
                    chart.YTitle = L10n.T("P ({0})", PUnit);
                    chart.AddSeries(L10n.T("Liquid 1"), used.Select(p => p.X1), used.Select(p => Converter.ConvertFromSI(PUnit, p.P)), WizardSeriesStyle.Points);
                    chart.AddSeries(L10n.T("Liquid 2"), used.Select(p => p.X2), used.Select(p => Converter.ConvertFromSI(PUnit, p.P)), WizardSeriesStyle.Points);
                    break;
                default:
                    chart.XTitle = L10n.T("Mole fraction of {0}", c1);
                    chart.YTitle = L10n.T("T ({0})", TUnit);
                    chart.AddSeries(L10n.T("Liquidus"), used.Select(p => p.X1), used.Select(p => Converter.ConvertFromSI(TUnit, p.TL)), WizardSeriesStyle.Points);
                    chart.AddSeries(L10n.T("Solidus"), used.Select(p => p.X1), used.Select(p => Converter.ConvertFromSI(TUnit, p.TS)), WizardSeriesStyle.Points);
                    break;
            }
            return chart;
        }

        private async Task CalculateMissingAsync(string model, WizardActionContext ctx)
        {
            SyncPointsFromTable();
            var constant = RegressionData.ConstantColumn(DataType);
            var constantValue = Wizard.Number(ConstantId);
            var comp1 = Comp1;
            var comp2 = Comp2;
            if (comp1 == null || comp2 == null) throw new InvalidOperationException(L10n.T("Pick the two compounds first."));
            var targets = _points.Select(p => new VlePoint
            {
                T = constant == DataColumn.T ? constantValue : p.T,
                P = constant == DataColumn.P ? constantValue : p.P,
                X1 = p.X1,
                Y1 = p.Y1,
            }).ToList();
            int done = 0, failed = 0;
            await Task.Run(() =>
            {
                var calc = new MissingDataCalculator(model, comp1, comp2, Compounds);
                for (int i = 0; i < targets.Count; i++)
                {
                    if (!MissingDataCalculator.CanComplete(targets[i])) continue;
                    ctx.Cancellation.ThrowIfCancellationRequested();
                    ctx.Progress?.Report(new WizardProgress((double)i / targets.Count, L10n.T("Calculating point {0} of {1}...", i + 1, targets.Count)));
                    try
                    {
                        targets[i] = calc.Complete(targets[i]);
                        done++;
                    }
                    catch { failed++; }
                }
            });
            for (int i = 0; i < _points.Count; i++)
            {
                var p = _points[i];
                if (constant != DataColumn.T) p.T = targets[i].T;
                if (constant != DataColumn.P) p.P = targets[i].P;
                p.X1 = targets[i].X1;
                p.Y1 = targets[i].Y1;
            }
            FillDataTable();
            if (failed > 0) throw new InvalidOperationException(L10n.N("{0} point couldn't be calculated.", "{0} points couldn't be calculated.", failed, failed));
            if (done == 0) throw new InvalidOperationException(L10n.T("All points already have their values, or they don't have a composition and a temperature or a pressure."));
        }

        // ---------------------------------------------------------------------
        // Model and parameters
        // ---------------------------------------------------------------------

        private void EnterModel()
        {
            var rec = ChoiceField(RecommendedId);
            rec.Options.Clear();
            var maxP = _points.Select(p => p.P).Where(v => !double.IsNaN(v)).DefaultIfEmpty(0).Max();
            var constant = RegressionData.ConstantColumn(DataType);
            if (constant == DataColumn.P) maxP = Math.Max(maxP, Wizard.Number(ConstantId) is double v && !double.IsNaN(v) ? v : 0);
            foreach (var m in ModelAdvisor.Recommend(DataType, Compound(Comp1), Compound(Comp2), maxP))
                rec.AddOption(m, m, ModelDescription(m), "regression");
            rec.Value = rec.Options.Any(o => o.Value == Model) ? Model : null;
            ChoiceField(OtherModelId).Value = Model;
            foreach (var o in ChoiceField(OtherModelId).Options)
            {
                var unsuitable = ModelAdvisor.Suitability(o.Value, DataType) != ModelAdvisor.Unsuitability.None;
                o.Enabled = !unsuitable;
                o.DisabledReason = unsuitable ? L10n.T("The Wilson model can't describe two liquid phases.") : "";
            }
            rec.Rebuild();
            FillParametersTable();
        }

        private static string ModelDescription(string model)
        {
            switch (model)
            {
                case "NRTL": return L10n.T("Activity model for polar and non-ideal liquids, VLE and LLE. Fits A12, A21 and the non-randomness alpha12.");
                case "UNIQUAC": return L10n.T("Activity model for polar and non-ideal liquids, VLE and LLE. Fits A12 and A21.");
                case "Wilson": return L10n.T("Activity model for miscible liquids (VLE only). Fits A12 and A21.");
                case "Peng-Robinson": return L10n.T("Cubic equation of state for hydrocarbons and gases, also at high pressure. Fits kij.");
                case "Soave-Redlich-Kwong": return L10n.T("Cubic equation of state for hydrocarbons and gases, also at high pressure. Fits kij.");
                case "Lee-Kesler-Plöcker": return L10n.T("Equation of state for light gases with hydrocarbons, for example hydrogen. Fits kij.");
                case "PRSV2-M":
                case "PRSV2-VL": return L10n.T("Peng-Robinson with a better vapor pressure of polar compounds. Fits kij and kji.");
                default: return "";
            }
        }

        private string ModelText()
        {
            var sb = new StringBuilder();
            sb.Append(L10n.T("Model: {0}.", Model));
            var desc = ModelDescription(Model);
            if (desc.Length > 0) sb.Append(' ').Append(desc);
            if (ModelDef?.AllowEstimators == true && Model != "Wilson")
            {
                sb.AppendLine();
                sb.Append(L10n.T("A12 and A21 are in cal/mol. An estimate from UNIFAC is a good starting point when the databank doesn't have the pair."));
            }
            var bank = DatabankValues();
            if (bank != null)
            {
                sb.AppendLine();
                sb.Append(L10n.T("The databank of DWSIM has this pair: {0}.", string.Join(", ", ModelDef.DefaultRows.Select((r, i) => r.Label + " = " + Fmt(i < bank.Length ? bank[i] : double.NaN)))));
            }
            return sb.ToString();
        }

        private void SetModel(string model)
        {
            if (!ModelRegistry.Contains(model) || model == Model && _parametersModel == model) return;
            Model = model;
            ResetParameters();
            ChoiceField(OtherModelId).Value = model;
            var rec = ChoiceField(RecommendedId);
            rec.Value = rec.Options.Any(o => o.Value == model) ? model : null;
        }

        private void ResetParameters()
        {
            var def = ModelDef;
            _parameters.Clear();
            _fixed.Clear();
            foreach (var r in def.DefaultRows)
            {
                _parameters.Add(new[] { r.InitialValue, r.LowerBound, r.UpperBound });
                _fixed.Add(r.Fixed);
            }
            _parametersModel = Model;
            FillParametersTable();
        }

        private void FillParametersTable()
        {
            var t = Table(ParametersId);
            if (t == null) return;
            if (_parametersModel != Model) ResetParameters();
            t.Rows.Clear();
            for (int i = 0; i < _parameters.Count; i++)
                t.Rows.Add(new object[] { ModelDef.DefaultRows[i].Label, _parameters[i][0], _parameters[i][1], _parameters[i][2], _fixed[i] });
            t.RowsChanged();
        }

        private void SyncParametersFromTable()
        {
            var t = Table(ParametersId);
            if (t == null || _parametersModel != Model || t.Rows.Count != _parameters.Count) return;
            for (int i = 0; i < t.Rows.Count; i++)
            {
                for (int k = 0; k < 3; k++) _parameters[i][k] = t.Rows[i][k + 1] is double d ? d : double.NaN;
                _fixed[i] = t.Rows[i][4] is bool b && b;
            }
        }

        private double[] DatabankValues()
        {
            if (Comp1 == null || Comp2 == null) return null;
            try { return ParameterTransfer.FromDatabank(Model, Comp1, Comp2, Compounds); }
            catch { return null; }
        }

        private void UseDatabank()
        {
            var v = DatabankValues();
            if (v == null) return;
            SyncParametersFromTable();
            for (int i = 0; i < Math.Min(v.Length, _parameters.Count); i++)
            {
                _parameters[i][0] = v[i];
                // widen the limits so that the databank value fits inside them
                if (v[i] < _parameters[i][1]) _parameters[i][1] = v[i] - Math.Abs(v[i]);
                if (v[i] > _parameters[i][2]) _parameters[i][2] = v[i] + Math.Abs(v[i]);
            }
            FillParametersTable();
        }

        private async Task EstimateAsync(string unifac, WizardActionContext ctx)
        {
            var c1 = Compound(Comp1) as DWSIM.Thermodynamics.BaseClasses.ConstantProperties;
            var c2 = Compound(Comp2) as DWSIM.Thermodynamics.BaseClasses.ConstantProperties;
            if (c1 == null || c2 == null) throw new InvalidOperationException(L10n.T("Pick the two compounds first."));
            SyncParametersFromTable();
            var model = Model;
            var lle = RegressionData.IsLLE(DataType);
            var variant = unifac == "MODFAC" ? "MODFAC" : model == "Wilson" || !lle ? "UNIFAC" : "UNIFAC-LL";
            var initial = new[] { _parameters[0][0], _parameters[1][0] };
            ctx.Progress?.Report(new WizardProgress(double.NaN, L10n.T("Estimating the parameters...")));
            var est = await Task.Run(() =>
            {
                switch (model)
                {
                    case "NRTL": return ParameterEstimator.EstimateNRTL(c1, c2, variant, initial, true);
                    case "UNIQUAC": return ParameterEstimator.EstimateUNIQUAC(c1, c2, variant, initial, true);
                    case "Wilson": return ParameterEstimator.EstimateWilson(c1, c2, variant, initial, true);
                    default: return null;
                }
            });
            if (est == null) return;
            for (int i = 0; i < Math.Min(est.Length, _parameters.Count); i++)
            {
                _parameters[i][0] = est[i];
                if (est[i] < _parameters[i][1]) _parameters[i][1] = est[i] - Math.Abs(est[i]);
                if (est[i] > _parameters[i][2]) _parameters[i][2] = est[i] + Math.Abs(est[i]);
            }
            FillParametersTable();
        }

        // ---------------------------------------------------------------------
        // Run
        // ---------------------------------------------------------------------

        /// <summary>What decides the result: a run made with another signature is out of date.</summary>
        private string Signature()
        {
            var c = ToCase();
            c.results = "";
            c.filename = "";
            c.title = "";
            c.description = "";
            return RegressionCaseFile.ToJson(c) + "|" + Wizard.Checked(TemperatureDependentId);
        }

        private bool IsCurrent => Result != null && _resultSignature == Signature();

        private string RunSummary()
        {
            var sb = new StringBuilder();
            sb.AppendLine(L10n.T("{0} and {1}, {2}, {3} model.", Comp1 ?? "?", Comp2 ?? "?", DataTypeName(DataType), Model));
            sb.AppendLine(L10n.N("{0} point in use.", "{0} points in use.", _points.Count(p => p.Use), _points.Count(p => p.Use)));
            if (Wizard.Checked(TemperatureDependentId) && RegressionStudy.SupportsTemperatureDependence(ToCase(false)))
                sb.AppendLine(L10n.T("The parameters are fitted at each temperature, and then a parabola in T to them."));
            if (Result != null)
            {
                if (!IsCurrent) sb.AppendLine(L10n.T("The data, the model or the options changed after the last run."));
                else if (Result.Cancelled) sb.AppendLine(L10n.T("The last run was cancelled; the best parameters found until then are kept."));
                else if (!string.IsNullOrEmpty(Result.ErrorMessage)) sb.AppendLine(L10n.T("The last run failed: {0}", Result.ErrorMessage));
                else sb.AppendLine(L10n.T("The last run finished in {0} s. Click Next to see the results.", Result.Elapsed.TotalSeconds.ToString("0.0", CultureInfo.CurrentCulture)));
            }
            return sb.ToString().TrimEnd();
        }

        private void Log(string line)
        {
            lock (_logLock) _log.AppendLine(line);
        }

        private async Task RunAsync(WizardActionContext ctx, bool evaluateOnly)
        {
            SyncPointsFromTable();
            var c = ToCase();
            var signature = Signature();
            var study = new RegressionStudy(c, Compounds) { TemperatureDependent = Wizard.Checked(TemperatureDependentId) && RegressionStudy.SupportsTemperatureDependence(c) };
            _history = new List<RegressionIteration>();
            var history = _history;
            lock (_logLock) _log.Clear();
            Log(evaluateOnly
                ? L10n.T("Calculating the points with the initial values of the {0} model...", c.model)
                : L10n.T("Fitting the {0} model to {1} points with {2}...", c.model, c.checkp.Cast<bool>().Count(b => b), c.method));
            var last = DateTime.MinValue;
            var labels = ModelDef.DefaultRows.Select(r => r.Label).ToArray();
            var progress = new SyncProgress<RegressionIteration>(it =>
            {
                lock (history) history.Add(it);
                var pars = string.Join(", ", it.Parameters.Select((v, i) => (i < labels.Length ? labels[i] : "x" + i) + " = " + Fmt(v, 6)));
                var line = it.PointCount > 0
                    ? L10n.T("Point {0} of {1}, evaluation {2}: F = {3}, {4}", it.PointIndex, it.PointCount, it.Iteration, Fmt(it.Objective, 6), pars)
                    : L10n.T("Evaluation {0}: F = {1}, {2}", it.Iteration, Fmt(it.Objective, 6), pars);
                Log(line);
                var now = DateTime.UtcNow;
                if ((now - last).TotalMilliseconds < 250) return;
                last = now;
                ctx.Progress?.Report(new WizardProgress(double.NaN, L10n.T("Evaluation {0}, best F = {1}", it.Iteration, Fmt(it.Best, 6))) { RefreshFields = true });
            });
            var result = evaluateOnly ? await study.EvaluateAsync(ctx.Cancellation) : await study.RunAsync(progress, ctx.Cancellation);
            _curve = null;
            if (result.Values?.Length > 0 && result.Parameters.Count > 0)
            {
                ctx.Progress?.Report(new WizardProgress(double.NaN, L10n.T("Calculating the curves of the phase diagram...")));
                try { _curve = await Task.Run(() => study.Curve(result.Values, result.TemperatureFit)); }
                catch { _curve = null; }
            }
            Result = result;
            _resultSignature = signature;
            _resultKept = false;
            if (result.Cancelled) Log(L10n.T("Cancelled."));
            if (!string.IsNullOrEmpty(result.ErrorMessage)) Log(L10n.T("Error: {0}", result.ErrorMessage));
            if (result.Parameters.Count > 0)
            {
                Log(L10n.T("Parameters: {0}", string.Join(", ", result.Parameters.Select(kv => kv.Key + " = " + Fmt(kv.Value, 8)))));
                if (!double.IsNaN(result.Objective)) Log(L10n.T("Objective function: {0}", Fmt(result.Objective, 6)));
                Log(L10n.T("Finished in {0} s.", result.Elapsed.TotalSeconds.ToString("0.0", CultureInfo.CurrentCulture)));
            }
        }

        /// <summary>Calls the handler on the thread that reports, so that the history keeps every evaluation in order.</summary>
        private sealed class SyncProgress<T> : IProgress<T>
        {
            private readonly Action<T> _handler;
            public SyncProgress(Action<T> handler) { _handler = handler; }
            public void Report(T value) => _handler(value);
        }

        private WizardChart ProgressChart()
        {
            var chart = new WizardChart
            {
                XTitle = L10n.T("Evaluation"),
                YTitle = L10n.T("log10 of the objective function"),
                EmptyText = L10n.T("The chart follows the objective function while the regression runs."),
            };
            List<RegressionIteration> h;
            lock (_history) h = _history.Where(i => i.Objective > 0 && !double.IsInfinity(i.Objective) && i.Objective < double.MaxValue).ToList();
            if (h.Count == 0) return chart;
            chart.AddSeries(L10n.T("Each evaluation"), h.Select(i => (double)i.Iteration), h.Select(i => Math.Log10(i.Objective)), WizardSeriesStyle.Points);
            chart.AddSeries(L10n.T("Best so far"), h.Select(i => (double)i.Iteration), h.Select(i => Math.Log10(Math.Max(i.Best, 1e-300))), WizardSeriesStyle.Line);
            return chart;
        }

        // ---------------------------------------------------------------------
        // Results
        // ---------------------------------------------------------------------

        private string QuantityName(DeviationQuantity q)
        {
            switch (q)
            {
                case DeviationQuantity.Temperature: return L10n.T("Temperature");
                case DeviationQuantity.Pressure: return L10n.T("Pressure");
                case DeviationQuantity.VaporFraction: return L10n.T("Vapor mole fraction y1");
                case DeviationQuantity.LiquidFraction: return L10n.T("Liquid mole fraction x1");
                case DeviationQuantity.FirstLiquidFraction: return L10n.T("x1 of liquid 1");
                case DeviationQuantity.SecondLiquidFraction: return L10n.T("x1 of liquid 2");
                case DeviationQuantity.LiquidusTemperature: return L10n.T("Liquidus temperature");
                default: return L10n.T("Solidus temperature");
            }
        }

        private string ParametersText()
        {
            if (Result == null || Result.Parameters.Count == 0) return L10n.T("There aren't any parameters yet.");
            var sb = new StringBuilder();
            sb.AppendLine(L10n.T("{0} parameters for {1} (1) and {2} (2):", Model, Comp1, Comp2));
            foreach (var kv in Result.Parameters) sb.AppendLine("    " + kv.Key + " = " + Fmt(kv.Value, 8));
            return sb.ToString().TrimEnd();
        }

        private string ResultSummary()
        {
            if (Result == null) return L10n.T("Run the regression first.");
            var sb = new StringBuilder();
            if (!IsCurrent) sb.AppendLine("⚠ " + L10n.T("The data, the model or the options changed after this run. Run the regression again."));
            sb.AppendLine(ParametersText());
            var fit = Result.TemperatureFit;
            if (fit != null)
            {
                sb.AppendLine(L10n.T("A12(T) = {0} + {1} T + {2} T², R² = {3}", Fmt(fit.A12, 6), Fmt(fit.B12, 6), Fmt(fit.C12, 6), Fmt(fit.R2_12, 4)));
                sb.AppendLine(L10n.T("A21(T) = {0} + {1} T + {2} T², R² = {3}", Fmt(fit.A21, 6), Fmt(fit.B21, 6), Fmt(fit.C21, 6), Fmt(fit.R2_21, 4)));
                sb.AppendLine(L10n.T("T is in K."));
            }
            sb.AppendLine();
            foreach (var d in Result.Deviations)
            {
                if (string.IsNullOrEmpty(d.Unit))
                    sb.AppendLine(L10n.T("{0}: average absolute deviation {1}, largest {2} (point {3}).", QuantityName(d.Quantity), Fmt(d.AAD, 4), Fmt(d.MaxAbs, 4), d.MaxRow + 1));
                else
                    sb.AppendLine(L10n.T("{0}: average absolute deviation {1} {2} ({3} %), largest {4} {2} (point {5}).", QuantityName(d.Quantity), Fmt(d.AAD, 4), d.Unit, Pct(d.AARD), Fmt(d.MaxAbs, 4), d.MaxRow + 1));
            }
            if (Result.Warnings.Count > 0) sb.AppendLine();
            foreach (var w in Result.Warnings) sb.AppendLine("⚠ " + WarningText(w));
            sb.Append(L10n.T("{0} evaluations of the objective function in {1} s.", Result.Evaluations, Result.Elapsed.TotalSeconds.ToString("0.0", CultureInfo.CurrentCulture)));
            return sb.ToString().TrimEnd();
        }

        private string WarningText(RegressionWarning w)
        {
            switch (w.Kind)
            {
                case RegressionWarningKind.ParameterAtBound:
                    return L10n.T("{0} ended at one of its limits ({1}). Widen the limits and run again, or check the data.", w.Parameter, Fmt(w.Value, 6));
                case RegressionWarningKind.IterationLimit:
                    return L10n.T("The optimizer used all its iterations. Raise the maximum number of iterations, or start from the values found.");
                case RegressionWarningKind.PointsFailed:
                    return L10n.N("The model couldn't calculate {0} point.", "The model couldn't calculate {0} points.", w.Count, w.Count);
                case RegressionWarningKind.OptimizerSwitched:
                    return L10n.T("IPOPT didn't move from the initial values, so the regression went on with Limited Memory BFGS.");
                case RegressionWarningKind.LargeDeviation:
                    return L10n.T("The deviation of {0} is large. Another model, other initial values or the temperature-dependent fit may describe the data better.", QuantityName(w.Quantity).ToLowerInvariant());
                default:
                    return L10n.T("There are fewer points in use than parameters to fit.");
            }
        }

        private void UseResultAsInitial()
        {
            if (Result?.Values == null) return;
            SyncParametersFromTable();
            for (int i = 0; i < Math.Min(Result.Values.Length, _parameters.Count); i++)
            {
                var v = Result.Values[i];
                _parameters[i][0] = Math.Min(Math.Max(v, _parameters[i][1]), _parameters[i][2]);
            }
            FillParametersTable();
        }

        private void FillPointsTable()
        {
            var t = Table(PointsId);
            t.Columns.Clear();
            t.Rows.Clear();
            t.AddColumn("row", L10n.T("Point")).ReadOnly = true;
            t.Columns[0].Weight = 0.5;
            if (Result == null) { t.Rebuild(); return; }
            var c = ToCase(false);
            var qs = RegressionStudy.MeasuredQuantities(c);
            foreach (var q in qs)
            {
                var unit = q == DeviationQuantity.Pressure ? " (" + PUnit + ")" : q == DeviationQuantity.Temperature || q == DeviationQuantity.LiquidusTemperature || q == DeviationQuantity.SolidusTemperature ? " (" + TUnit + ")" : "";
                var name = ShortName(q);
                t.AddColumn(q + "-exp", L10n.T("{0} measured", name) + unit, WizardColumnKind.Number).ReadOnly = true;
                t.AddColumn(q + "-calc", L10n.T("{0} calculated", name) + unit, WizardColumnKind.Number).ReadOnly = true;
                t.AddColumn(q + "-dev", L10n.T("Deviation") + unit, WizardColumnKind.Number).ReadOnly = true;
            }
            foreach (var col in t.Columns.Skip(1)) col.Digits = 5;
            for (int k = 0; k < Result.Points.Count; k++)
            {
                var row = k < Result.PointRows.Count ? Result.PointRows[k] : k;
                var r = new List<object> { (row + 1).ToString(CultureInfo.CurrentCulture) };
                foreach (var q in qs)
                {
                    var e = RegressionStudy.ExpValue(Result.Points[k], q, c, row);
                    var v = RegressionStudy.CalcValue(Result.Points[k], q);
                    r.Add(e);
                    r.Add(v);
                    r.Add(v - e);
                }
                t.Rows.Add(r.ToArray());
            }
            t.Rebuild();
        }

        private string ShortName(DeviationQuantity q)
        {
            switch (q)
            {
                case DeviationQuantity.Temperature: return L10n.T("T");
                case DeviationQuantity.Pressure: return L10n.T("P");
                case DeviationQuantity.VaporFraction: return L10n.T("y1");
                case DeviationQuantity.LiquidFraction: return L10n.T("x1");
                case DeviationQuantity.FirstLiquidFraction: return L10n.T("x1, liquid 1");
                case DeviationQuantity.SecondLiquidFraction: return L10n.T("x1, liquid 2");
                case DeviationQuantity.LiquidusTemperature: return L10n.T("Liquidus T");
                default: return L10n.T("Solidus T");
            }
        }

        private WizardChart ResultChart()
        {
            var chart = new WizardChart { EmptyText = L10n.T("Run the regression first.") };
            if (Result == null || Result.Points.Count == 0) return chart;
            var c = ToCase(false);
            var qs = RegressionStudy.MeasuredQuantities(c);
            var rows = Result.Points;
            var idx = Result.PointRows;
            Func<int, int> rowOf = k => k < idx.Count ? idx[k] : k;
            var kind = Wizard.Choice(ChartKindId) ?? ChartDiagram;
            var c1 = Comp1 ?? "";
            if (kind == ChartParity)
            {
                chart.XTitle = L10n.T("Measured");
                chart.YTitle = L10n.T("Calculated");
                double lo = double.MaxValue, hi = double.MinValue;
                foreach (var q in qs)
                {
                    var e = Enumerable.Range(0, rows.Count).Select(k => RegressionStudy.ExpValue(rows[k], q, c, rowOf(k))).ToArray();
                    var v = Enumerable.Range(0, rows.Count).Select(k => RegressionStudy.CalcValue(rows[k], q)).ToArray();
                    chart.AddSeries(QuantityName(q), e, v, WizardSeriesStyle.Points);
                    foreach (var x in e.Concat(v).Where(x => !double.IsNaN(x) && !double.IsInfinity(x))) { lo = Math.Min(lo, x); hi = Math.Max(hi, x); }
                }
                if (qs.Count > 1 && qs.Any(q => q == DeviationQuantity.Temperature || q == DeviationQuantity.Pressure))
                    chart.Subtitle = L10n.T("Mole fractions and temperatures or pressures share the axes: pick the deviation chart to see them apart.");
                if (lo < hi) chart.AddSeries(L10n.T("Calculated = measured"), new[] { lo, hi }, new[] { lo, hi }, WizardSeriesStyle.DashedLine);
                return chart;
            }
            if (kind == ChartDeviation)
            {
                chart.XTitle = L10n.T("Point");
                chart.YTitle = L10n.T("Relative deviation (%)");
                foreach (var q in qs)
                {
                    var x = Enumerable.Range(0, rows.Count).Select(k => (double)(rowOf(k) + 1)).ToArray();
                    var y = Enumerable.Range(0, rows.Count).Select(k =>
                    {
                        var e = RegressionStudy.ExpValue(rows[k], q, c, rowOf(k));
                        var v = RegressionStudy.CalcValue(rows[k], q);
                        if (q == DeviationQuantity.Temperature || q == DeviationQuantity.LiquidusTemperature || q == DeviationQuantity.SolidusTemperature)
                        {
                            e = Converter.ConvertToSI(TUnit, e);
                            v = Converter.ConvertToSI(TUnit, v);
                        }
                        return e != 0 ? 100 * (v - e) / Math.Abs(e) : double.NaN;
                    }).ToArray();
                    chart.AddSeries(QuantityName(q), x, y, WizardSeriesStyle.Points);
                }
                return chart;
            }
            // the phase diagram: the measured points and the calculated ones, sorted along the composition
            Func<IEnumerable<int>, Func<int, double>, Func<int, double>, (double[], double[])> sorted = (ks, fx, fy) =>
            {
                var pts = ks.Select(k => (fx(k), fy(k))).Where(p => !double.IsNaN(p.Item1) && !double.IsNaN(p.Item2)).OrderBy(p => p.Item1).ToList();
                return (pts.Select(p => p.Item1).ToArray(), pts.Select(p => p.Item2).ToArray());
            };
            var all = Enumerable.Range(0, rows.Count).ToList();
            chart.XTitle = L10n.T("Mole fraction of {0}", c1);
            switch (DataType)
            {
                case DataType.Txy:
                case DataType.Pxy:
                    {
                        var isT = DataType == DataType.Txy;
                        chart.YTitle = isT ? L10n.T("T ({0})", TUnit) : L10n.T("P ({0})", PUnit);
                        Func<int, double> ye = k => isT ? rows[k].TExp : rows[k].PExp;
                        Func<int, double> yc = k => isT ? rows[k].TCalc : rows[k].PCalc;
                        chart.AddSeries(L10n.T("Liquid, measured"), all.Select(k => rows[k].X1L1Exp), all.Select(ye), WizardSeriesStyle.Points);
                        chart.AddSeries(L10n.T("Vapor, measured"), all.Select(k => rows[k].Y1Exp), all.Select(ye), WizardSeriesStyle.Points);
                        if (_curve != null && _curve.calcy.Count == _curve.x1p.Count)
                        {
                            var unit = isT ? TUnit : PUnit;
                            var n = _curve.x1p.Count;
                            var ok = Enumerable.Range(0, n).Where(i => Convert.ToDouble(isT ? _curve.calct[i] : _curve.calcp[i]) > 0).ToList();
                            var ys = ok.Select(i => Converter.ConvertFromSI(unit, Convert.ToDouble(isT ? _curve.calct[i] : _curve.calcp[i]))).ToList();
                            chart.AddSeries(L10n.T("Liquid, calculated"), ok.Select(i => Convert.ToDouble(_curve.x1p[i])), ys, WizardSeriesStyle.Line);
                            chart.AddSeries(L10n.T("Vapor, calculated"), ok.Select(i => Convert.ToDouble(_curve.calcy[i])), ys, WizardSeriesStyle.Line);
                        }
                        else
                        {
                            var l = sorted(all, k => rows[k].X1L1Exp, yc);
                            chart.AddSeries(L10n.T("Liquid, calculated"), l.Item1, l.Item2, WizardSeriesStyle.Line);
                            var v = sorted(all, k => rows[k].Y1Calc, yc);
                            chart.AddSeries(L10n.T("Vapor, calculated"), v.Item1, v.Item2, WizardSeriesStyle.Line);
                        }
                        break;
                    }
                case DataType.TPxy:
                    chart.XTitle = L10n.T("Mole fraction of {0}, measured", c1);
                    chart.YTitle = L10n.T("Mole fraction of {0}, calculated", c1);
                    chart.AddSeries(L10n.T("Liquid"), all.Select(k => rows[k].X1L1Exp), all.Select(k => rows[k].X1L1Calc), WizardSeriesStyle.Points);
                    chart.AddSeries(L10n.T("Vapor"), all.Select(k => rows[k].Y1Exp), all.Select(k => rows[k].Y1Calc), WizardSeriesStyle.Points);
                    chart.AddSeries(L10n.T("Calculated = measured"), new[] { 0.0, 1.0 }, new[] { 0.0, 1.0 }, WizardSeriesStyle.DashedLine);
                    break;
                case DataType.Txx:
                case DataType.Pxx:
                case DataType.TPxx:
                    {
                        var isP = DataType == DataType.Pxx;
                        chart.YTitle = isP ? L10n.T("P ({0})", PUnit) : L10n.T("T ({0})", TUnit);
                        Func<int, double> y = k => isP ? Converter.ConvertFromSI(PUnit, ToSI(DataColumn.P, RegressionData.Value(c, DataColumn.P, rowOf(k)), TUnit, PUnit))
                                                       : RegressionData.Value(c, DataColumn.T, rowOf(k));
                        chart.AddSeries(L10n.T("Liquid 1, measured"), all.Select(k => rows[k].X1L1Exp), all.Select(y), WizardSeriesStyle.Points);
                        chart.AddSeries(L10n.T("Liquid 2, measured"), all.Select(k => rows[k].X1L2Exp), all.Select(y), WizardSeriesStyle.Points);
                        var a = sorted(all, y, k => rows[k].X1L1Calc);
                        chart.AddSeries(L10n.T("Liquid 1, calculated"), a.Item2, a.Item1, WizardSeriesStyle.LineAndPoints);
                        var b = sorted(all, y, k => rows[k].X1L2Calc);
                        chart.AddSeries(L10n.T("Liquid 2, calculated"), b.Item2, b.Item1, WizardSeriesStyle.LineAndPoints);
                        break;
                    }
                default:
                    {
                        chart.YTitle = L10n.T("T ({0})", TUnit);
                        chart.AddSeries(L10n.T("Liquidus, measured"), all.Select(k => RegressionData.Value(c, DataColumn.X1, rowOf(k))), all.Select(k => rows[k].TLExp), WizardSeriesStyle.Points);
                        chart.AddSeries(L10n.T("Solidus, measured"), all.Select(k => RegressionData.Value(c, DataColumn.X1, rowOf(k))), all.Select(k => rows[k].TSExp), WizardSeriesStyle.Points);
                        if (_curve != null && _curve.calctl.Count == _curve.x1p.Count)
                        {
                            var n = _curve.x1p.Count;
                            foreach (var (list, title, use) in new[] { (_curve.calctl, L10n.T("Liquidus, calculated"), c.useTLdata), (_curve.calcts, L10n.T("Solidus, calculated"), c.useTSdata) })
                            {
                                if (!use) continue;
                                var ok = Enumerable.Range(0, n).Where(i => Convert.ToDouble(list[i]) > 0).ToList();
                                chart.AddSeries(title, ok.Select(i => Convert.ToDouble(_curve.x1p[i])), ok.Select(i => Converter.ConvertFromSI(TUnit, Convert.ToDouble(list[i]))), WizardSeriesStyle.Line);
                            }
                        }
                        else if (c.useTLdata)
                        {
                            var l = sorted(all, k => RegressionData.Value(c, DataColumn.X1, rowOf(k)), k => rows[k].TLCalc);
                            chart.AddSeries(L10n.T("Liquidus, calculated"), l.Item1, l.Item2, WizardSeriesStyle.Line);
                        }
                        if (c.useTSdata)
                        {
                            var s = sorted(all, k => RegressionData.Value(c, DataColumn.X1, rowOf(k)), k => rows[k].TSCalc);
                            chart.AddSeries(L10n.T("Solidus, calculated"), s.Item1, s.Item2, WizardSeriesStyle.Line);
                        }
                        break;
                    }
            }
            return chart;
        }

        // ---------------------------------------------------------------------
        // Finish
        // ---------------------------------------------------------------------

        private List<IPropertyPackage> AcceptingPackages()
        {
            if (Flowsheet == null) return new List<IPropertyPackage>();
            return Flowsheet.PropertyPackages.Values.Where(pp => ParameterTransfer.Accepts(pp, Model)).ToList();
        }

        private void EnterUse()
        {
            var f = ChoiceField(PackageId);
            var keep = f.Value;
            f.Options.Clear();
            foreach (var pp in AcceptingPackages()) f.AddOption(pp.UniqueID, pp.Tag);
            f.Value = f.Options.Any(o => o.Value == keep) ? keep : f.Options.FirstOrDefault()?.Value;
            f.Rebuild();
            var caseFile = (WizardFileField)Wizard.Field(CaseFileId);
            if (string.IsNullOrEmpty(caseFile.Value) && !string.IsNullOrEmpty(_caseFile) && !_caseFile.StartsWith(Path.GetTempPath(), StringComparison.OrdinalIgnoreCase)) caseFile.Value = _caseFile;
        }

        private string Finish()
        {
            Report.Clear();
            if (Result == null || !Result.Succeeded && !(Result.Cancelled && Result.Parameters.Count > 0)) return L10n.T("Run the regression before you go on.");
            var c = ToCase();
            var ip = Result.ToInteractionParameter(c);
            if (IsCallback)
            {
                Transferred = ip;
                _resultKept = true;
                return null;
            }
            try
            {
                if (Wizard.Field(TransferId).Visible() && Wizard.Checked(TransferId))
                {
                    var pp = AcceptingPackages().FirstOrDefault(p => p.UniqueID == Wizard.Choice(PackageId));
                    if (pp != null && ParameterTransfer.Apply(pp, Model, Comp1, Comp2, Result.Parameters, Compounds))
                    {
                        Report.Add(L10n.T("The parameters are in the property package {0}. Solve the flowsheet again to use them.", pp.Tag));
                        _resultKept = true;
                    }
                }
                if (Wizard.Checked(SaveCaseId))
                {
                    var path = Wizard.Text(CaseFileId);
                    RegressionCaseFile.Save(c, path);
                    _caseFile = path;
                    Report.Add(L10n.T("The case is saved in {0}.", path));
                    _resultKept = true;
                }
                if (Wizard.Checked(SaveDatabaseId))
                {
                    var path = Wizard.Text(DatabaseFileId);
                    using (var ms = new MemoryStream())
                    {
                        if (File.Exists(path))
                        {
                            var bytes = File.ReadAllBytes(path);
                            ms.Write(bytes, 0, bytes.Length);
                            ms.Position = 0;
                        }
                        DWSIM.Thermodynamics.Databases.UserIPDB.AddInteractionParameters(new[] { ip }, ms, true);
                        File.WriteAllBytes(path, ms.ToArray());
                    }
                    Report.Add(L10n.T("The parameters are in the database {0}.", path));
                    _resultKept = true;
                }
                if (Wizard.Checked(ExportId))
                {
                    var path = Wizard.Text(ExportFileId);
                    File.WriteAllText(path, PointsCsv(), new UTF8Encoding(true));
                    Report.Add(L10n.T("The table of points is in {0}.", path));
                }
            }
            catch (Exception ex)
            {
                return L10n.T("Finish couldn't complete: {0}", ex.Message);
            }
            if (Report.Count == 0) Report.Add(L10n.T("Finish didn't keep the parameters anywhere. They are in the summary of the results above."));
            Report.Add("");
            Report.Add(ParametersText());
            return null;
        }

        /// <summary>The table of points as CSV with the separator of the current culture.</summary>
        public string PointsCsv()
        {
            FillPointsTable();
            var t = Table(PointsId);
            var sep = CultureInfo.CurrentCulture.TextInfo.ListSeparator;
            var sb = new StringBuilder();
            sb.AppendLine(string.Join(sep, t.Columns.Select(col => "\"" + col.Title.Replace("\"", "'") + "\"")));
            foreach (var r in t.Rows)
                sb.AppendLine(string.Join(sep, r.Select(v => v is double d ? d.ToString("R", CultureInfo.CurrentCulture) : "\"" + (v?.ToString() ?? "") + "\"")));
            return sb.ToString();
        }
    }

    internal static class WizardFieldExtensions
    {
        /// <summary>Runs <paramref name="action"/> on the field when it is of the type.</summary>
        public static void Let<T>(this WizardField field, Action<T> action) where T : WizardField
        {
            if (field is T t) action(t);
        }
    }
}
