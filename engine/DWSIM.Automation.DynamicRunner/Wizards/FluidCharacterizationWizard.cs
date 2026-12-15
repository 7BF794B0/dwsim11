//    The Fluid Characterization wizard, written once for both interfaces.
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
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using DWSIM.Interfaces;
using DWSIM.Interfaces.Enums;
using DWSIM.Localization;
using DWSIM.SharedClasses.DataRegression.Files;
using DWSIM.SharedClasses.SystemsOfUnits;
using DWSIM.Thermodynamics.BaseClasses;
using DWSIM.Thermodynamics.CompoundEditing;
using DWSIM.Thermodynamics.Polymers;
using DWSIM.Thermodynamics.Utilities.PetroleumCharacterization;
using Assay = DWSIM.SharedClasses.Utilities.PetroleumCharacterization.Assay.Assay;
using LightEnds = DWSIM.SharedClasses.Utilities.PetroleumCharacterization.Assay.LightEnds;
using ContaminantKeys = DWSIM.SharedClasses.Utilities.PetroleumCharacterization.Contaminants.CompoundContaminants;

namespace DWSIM.Automation.DynamicRunner.Wizards
{
    /// <summary>
    /// The Fluid Characterization wizard: pseudocomponents from the bulk properties of a plus fraction, from a
    /// distillation curve, from a table or from a saved assay, polymer cuts and copolymers, and the starting points
    /// that extensions register (the SARA oil of the asphaltene package). It replaces the C7+ window, the distillation
    /// curve wizard, the bulk pseudocomponent table, the assay manager and the polymer characterization window.
    /// </summary>
    public sealed class FluidCharacterizationWizard
    {
        /// <summary>The key extensions register their starting points with (see <see cref="WizardStartingPoints"/>).</summary>
        public const string ProviderKey = "fluid-characterization";

        public const string StartId = "start";
        public const string AssayPickId = "assay-pick";
        public const string AssayFileId = "assay-file";
        public const string AssayActionsId = "assay-actions";
        public const string AssayInfoId = "assay-info";
        public const string BulkMwId = "bulk-mw";
        public const string BulkSgId = "bulk-sg";
        public const string BulkNbpId = "bulk-nbp";
        public const string BulkV1Id = "bulk-v1";
        public const string BulkT1Id = "bulk-t1";
        public const string BulkV2Id = "bulk-v2";
        public const string BulkT2Id = "bulk-t2";
        public const string BulkCountId = "bulk-count";
        public const string BulkMw0Id = "bulk-mw0";
        public const string BulkSg0Id = "bulk-sg0";
        public const string BulkNbp0Id = "bulk-nbp0";
        public const string BulkPnaId = "bulk-pna";
        public const string CurveTypeId = "curve-type";
        public const string CurveBasisId = "curve-basis";
        public const string CurveTableId = "curve-table";
        public const string CurveFileId = "curve-file";
        public const string CurveActionsId = "curve-actions";
        public const string CurveInfoId = "curve-info";
        public const string CurveChartId = "curve-chart";
        public const string CurveD20Id = "curve-d20";
        public const string CurveVt1Id = "curve-vt1";
        public const string CurveVt2Id = "curve-vt2";
        public const string CurveKId = "curve-k";
        public const string CurveBulkMwId = "curve-bulk-mw";
        public const string CurveBulkApiId = "curve-bulk-api";
        public const string TableId = "pseudo-table";
        public const string TableFileId = "pseudo-file";
        public const string TableActionsId = "pseudo-actions";
        public const string TableInfoId = "pseudo-info";
        public const string DefinedTableId = "defined-table";
        public const string DefinedBasisId = "defined-basis";
        public const string DefinedInCurveId = "defined-in-curve";
        public const string ContaminantsId = "contaminants";
        public const string CutModeId = "cut-mode";
        public const string CutCountId = "cut-count";
        public const string CutTemperaturesId = "cut-temperatures";
        public const string CutChartId = "cut-chart";
        public const string CutInfoId = "cut-info";
        public const string MwMethodId = "mw-method";
        public const string SgMethodId = "sg-method";
        public const string ViscMethodId = "visc-method";
        public const string TcMethodId = "tc-method";
        public const string PcMethodId = "pc-method";
        public const string AfMethodId = "af-method";
        public const string AdjustAfId = "adjust-af";
        public const string AdjustZraId = "adjust-zra";
        public const string MethodsInfoId = "methods-info";
        public const string PolymerModeId = "polymer-mode";
        public const string PolymerBaseId = "polymer-base";
        public const string PolymerMnId = "polymer-mn";
        public const string PolymerPdiId = "polymer-pdi";
        public const string PolymerCutsId = "polymer-cuts";
        public const string PolymerDistId = "polymer-dist";
        public const string CopolyAId = "copoly-a";
        public const string CopolyBId = "copoly-b";
        public const string CopolyMassBId = "copoly-mass-b";
        public const string CopolyMnId = "copoly-mn";
        public const string CopolySeqId = "copoly-seq";
        public const string PolymerInfoId = "polymer-info";
        public const string ResultTableId = "result-table";
        public const string ResultChartId = "result-chart";
        public const string QualityId = "quality";
        public const string WarningsId = "warnings";
        public const string AddCompoundsId = "add-compounds";
        public const string AddStreamId = "add-stream";
        public const string StreamNameId = "stream-name";
        public const string StreamTId = "stream-t";
        public const string StreamPId = "stream-p";
        public const string StreamFlowId = "stream-flow";
        public const string SaveAssayId = "save-assay";
        public const string AssayNameId = "assay-name";
        public const string ExportAssayId = "export-assay";
        public const string ExportAssayFileId = "export-assay-file";
        public const string ExportDatabaseId = "export-database";
        public const string DatabaseFileId = "database-file";
        public const string ReportId = "report";

        public const string StartBulk = "bulk";
        public const string StartCurve = "curve";
        public const string StartTable = "table";
        public const string StartAssay = "assay";
        public const string StartPolymer = "polymer";

        /// <summary>The actions of the host window.</summary>
        public static class Actions
        {
            /// <summary>Reads the text of the clipboard and calls <see cref="ImportText"/>.</summary>
            public const string PasteClipboard = "characterization.paste";
        }

        private static readonly ConditionalWeakTable<WelcomeWizard, FluidCharacterizationWizard> Sessions = new ConditionalWeakTable<WelcomeWizard, FluidCharacterizationWizard>();

        private readonly List<IWizardStartingPoint> _providers;
        private Assay _assay;
        private string _assayKind;
        private string _lastAssayFile;
        private string _lastCurveFile;
        private string _lastTableFile;
        private string _importNote;
        private CharacterizationResult _result;
        private List<ConstantProperties> _polymerCuts;
        private double[] _polymerZ;
        private ConstantProperties _copolymer;
        private string _copolymerComposition;
        private string _computeError;
        private bool _kept;

        /// <summary>The simulation that takes the pseudocomponents, or Nothing.</summary>
        public IFlowsheet Flowsheet { get; }

        /// <summary>The compounds of the databanks, for the light ends and the polymers.</summary>
        public IDictionary<string, ICompoundConstantProperties> Compounds { get; }

        public WelcomeWizard Wizard { get; }

        /// <summary>What Finish did, one line each.</summary>
        public List<string> Report { get; } = new List<string>();

        /// <summary>The last characterization, or Nothing.</summary>
        public CharacterizationResult Result => _result;

        /// <summary>The stream Finish added, or Nothing.</summary>
        public ISimulationObject Stream { get; private set; }

        private FluidCharacterizationWizard(IDictionary<string, ICompoundConstantProperties> compounds, IFlowsheet flowsheet)
        {
            Compounds = compounds ?? flowsheet?.AvailableCompounds ?? new Dictionary<string, ICompoundConstantProperties>();
            Flowsheet = flowsheet;
            Wizard = new WelcomeWizard { Title = L10n.T("Fluid Characterization"), PreferredWidth = 1060, PreferredHeight = 760 };
            Sessions.Add(Wizard, this);
            _providers = WizardStartingPoints.Of(ProviderKey);
        }

        public static FluidCharacterizationWizard Of(WelcomeWizard wizard)
        {
            if (wizard == null) return null;
            return Sessions.TryGetValue(wizard, out var s) ? s : null;
        }

        /// <summary>
        /// Builds the wizard for a simulation (or for none). <paramref name="start"/> picks the starting point: one of
        /// the Start values or the id of a registered starting point.
        /// </summary>
        public static FluidCharacterizationWizard Create(IDictionary<string, ICompoundConstantProperties> compounds, IFlowsheet flowsheet = null,
                                                         IWizardActionHost host = null, string start = null)
        {
            var s = new FluidCharacterizationWizard(compounds, flowsheet);
            s.Wizard.ActionHost = host;
            s.Build();
            if (!string.IsNullOrEmpty(start) && s.Choice(StartId).Options.Any(o => o.Value == start && o.Enabled)) s.Choice(StartId).Value = start;
            return s;
        }

        // ---------------------------------------------------------------------
        // Helpers
        // ---------------------------------------------------------------------

        private WizardChoiceField Choice(string id) => (WizardChoiceField)Wizard.Field(id);
        private WizardNumberField Number(string id) => (WizardNumberField)Wizard.Field(id);
        private string Start => Wizard.Choice(StartId) ?? StartBulk;
        private IWizardStartingPoint Provider => _providers.FirstOrDefault(p => p.Id == Start);
        private bool IsProvider => Provider != null;

        /// <summary>What the characterization works from: bulk, curve, table or polymer.</summary>
        private string Kind => Start == StartAssay ? _assayKind ?? "" : Start;
        private bool IsPetroleum => Kind == StartBulk || Kind == StartCurve || Kind == StartTable;

        private IUnitsOfMeasure Units => Flowsheet?.FlowsheetOptions?.SelectedUnitSystem ?? new SI();
        private string TUnit => Units.temperature;
        private string PUnit => Units.pressure;
        private string ViscUnit => Units.cinematic_viscosity;

        private static double Num(object v) => v is double d ? d : double.NaN;
        private static double? Opt(object v) => v is double d && !double.IsNaN(d) ? d : (double?)null;
        private double Value(string id) => Number(id).Value;
        private static string Fmt(double v, string format = "G6") => double.IsNaN(v) || double.IsInfinity(v) ? "" : v.ToString(format, CultureInfo.CurrentCulture);

        private static readonly (string Key, string Title, string Unit)[] ContaminantRows =
        {
            (ContaminantKeys.K_WtPctSulfur, "Sulfur", "wt%"),
            (ContaminantKeys.K_WtPctNitrogen, "Nitrogen", "wt%"),
            (ContaminantKeys.K_MercaptanSulfurWtPct, "Mercaptan sulfur", "wt%"),
            (ContaminantKeys.K_Ni_ppm_wt, "Nickel", "ppm"),
            (ContaminantKeys.K_V_ppm_wt, "Vanadium", "ppm"),
            (ContaminantKeys.K_Fe_ppm_wt, "Iron", "ppm"),
            (ContaminantKeys.K_Na_ppm_wt, "Sodium", "ppm"),
            (ContaminantKeys.K_CCR_wt_pct, "Conradson carbon residue", "wt%"),
            (ContaminantKeys.K_AsphaltenesWtPct, "Asphaltenes (n-C7)", "wt%"),
            (ContaminantKeys.K_TAN_mgKOH_per_g, "Total acid number", "mg KOH/g"),
        };

        private static string ContaminantTitle(string key)
        {
            switch (key)
            {
                case ContaminantKeys.K_WtPctSulfur: return L10n.T("Sulfur");
                case ContaminantKeys.K_WtPctNitrogen: return L10n.T("Nitrogen");
                case ContaminantKeys.K_MercaptanSulfurWtPct: return L10n.T("Mercaptan sulfur");
                case ContaminantKeys.K_Ni_ppm_wt: return L10n.T("Nickel");
                case ContaminantKeys.K_V_ppm_wt: return L10n.T("Vanadium");
                case ContaminantKeys.K_Fe_ppm_wt: return L10n.T("Iron");
                case ContaminantKeys.K_Na_ppm_wt: return L10n.T("Sodium");
                case ContaminantKeys.K_CCR_wt_pct: return L10n.T("Conradson carbon residue");
                case ContaminantKeys.K_AsphaltenesWtPct: return L10n.T("Asphaltenes (n-C7)");
                default: return L10n.T("Total acid number");
            }
        }

        // ---------------------------------------------------------------------
        // The steps
        // ---------------------------------------------------------------------

        private void Build()
        {
            var w = Wizard;

            // 1. the starting point
            var s1 = w.AddStep(L10n.T("Starting Point"), L10n.T("Pick what you know about the fluid. The wizard makes the pseudocomponents from it, and you review them before anything goes into the simulation."));
            var start = s1.Add(new WizardChoiceField { Id = StartId, Value = StartBulk });
            start.AddOption(StartBulk, L10n.T("Bulk Properties of a Plus Fraction"), L10n.T("Give the molar weight, the specific gravity or the boiling point of a C7+ fraction. The wizard splits it into pseudocomponents with gamma distributions."), "drop");
            start.AddOption(StartCurve, L10n.T("Distillation Curve"), L10n.T("Type, paste or import a TBP, ASTM D86, D1160, D2887 or EFV curve. The wizard cuts it into pseudocomponents."), "regression");
            start.AddOption(StartTable, L10n.T("Table of Pseudocomponents"), L10n.T("Type or paste one row per pseudocomponent with what you know of it (MW, NBP, SG, the critical point). The correlations fill in the rest."), "file");
            var hasAssays = Assays().Count > 0;
            start.AddOption(StartAssay, L10n.T("Saved Assay"), L10n.T("Start from an assay saved in the simulation or in a file, and change it if you need to."), "folder");
            start.AddOption(StartPolymer, L10n.T("Polymer"), L10n.T("Split a polymer into cuts along its molar mass distribution, or build a copolymer of two repeat units for PC-SAFT."), "molecule");
            foreach (var p in _providers)
            {
                var o = start.AddOption(p.Id, p.Title, p.Description, string.IsNullOrEmpty(p.Icon) ? "solid" : p.Icon);
                var reason = Flowsheet == null ? L10n.T("Open a simulation first.") : null;
                if (reason != null) { o.Enabled = false; o.DisabledReason = reason; }
            }
            s1.Validate = () =>
            {
                if ((Start == StartPolymer || IsProvider) && Flowsheet == null) return L10n.T("Open a simulation first.");
                return null;
            };

            // the steps of the registered starting points
            foreach (var p in _providers)
            {
                var provider = p;
                provider.AddSteps(w, Flowsheet, () => Start == provider.Id);
            }

            BuildAssayStep();
            BuildBulkStep();
            BuildCurveStep();
            BuildTableStep();
            BuildDefinedStep();
            BuildCutsStep();
            BuildMethodsStep();
            BuildPolymerStep();
            BuildReviewStep();
            BuildUseStep();

            var done = w.AddResultStep(L10n.T("Done"), L10n.T("Finish did the following:"));
            done.Add(new WizardInfoField { Id = ReportId, Content = () => string.Join(Environment.NewLine, Report) });

            w.Finishing = Finish;
            w.ConfirmClose = () => _result != null && !_kept ? L10n.T("Close the wizard without keeping the pseudocomponents? They aren't in the simulation yet.") : null;
        }

        // ---- saved assay

        private Dictionary<string, Assay> Assays()
        {
            var fv = Flowsheet?.FlowsheetOptions as DWSIM.SharedClasses.DWSIM.Flowsheet.FlowsheetVariables;
            if (fv == null) return new Dictionary<string, Assay>();
            if (fv.PetroleumAssays == null) fv.PetroleumAssays = new Dictionary<string, Assay>();
            return fv.PetroleumAssays;
        }

        private readonly Dictionary<string, Assay> _fileAssays = new Dictionary<string, Assay>();

        private void BuildAssayStep()
        {
            var s = Wizard.AddStep(L10n.T("Saved Assay"), L10n.T("Pick an assay of the simulation, or open an assay file. The next steps show its data, and you can change it before the characterization."));
            s.IsVisible = () => Start == StartAssay;
            var pick = s.Add(new WizardPickField { Id = AssayPickId, MultiSelect = false, TitleHeader = L10n.T("Assay"), VisibleRows = 10, RequiredMessage = L10n.T("Pick an assay.") });
            pick.Columns.Add(L10n.T("Kind"));
            pick.Columns.Add(L10n.T("Where"));
            var file = s.Add(new WizardFileField { Id = AssayFileId, Label = L10n.T("Open an assay file"), FilterName = L10n.T("Petroleum Assay") });
            file.Patterns.Add("*.dwasf");
            file.Changed = () =>
            {
                var path = file.Value;
                if (string.IsNullOrWhiteSpace(path) || path == _lastAssayFile || !File.Exists(path)) return;
                _lastAssayFile = path;
                var a = ReadAssayFile(path);
                var key = "file:" + path;
                _fileAssays[key] = a;
                FillAssays();
                pick.Selected.Clear();
                pick.Selected.Add(key);
                pick.ItemsChanged();
            };
            var actions = s.Add(new WizardActionField { Id = AssayActionsId });
            actions.AddAction(L10n.T("Delete the Assay From the Simulation"), "", ctx =>
            {
                var key = pick.Selected.FirstOrDefault();
                if (key != null && Assays().ContainsKey(key)) Assays().Remove(key);
                pick.Selected.Clear();
                FillAssays();
                return Task.CompletedTask;
            }).IsEnabled = () => pick.Selected.Any(k => Assays().ContainsKey(k));
            s.Add(new WizardInfoField { Id = AssayInfoId, Content = AssayInfo });
            s.Entering = FillAssays;
            s.Validate = () =>
            {
                var key = pick.Selected.FirstOrDefault();
                if (key == null) return L10n.T("Pick an assay.");
                LoadAssay(FindAssay(key));
                return null;
            };
        }

        private Assay FindAssay(string key)
        {
            if (key == null) return null;
            if (Assays().TryGetValue(key, out var a)) return a;
            return _fileAssays.TryGetValue(key, out a) ? a : null;
        }

        private void FillAssays()
        {
            var pick = Wizard.Pick(AssayPickId);
            pick.Items.Clear();
            foreach (var kv in Assays().Concat(_fileAssays))
            {
                var a = kv.Value;
                pick.Items.Add(new WizardPickItem
                {
                    Id = kv.Key,
                    Title = string.IsNullOrEmpty(a.Name) ? L10n.T("(no name)") : a.Name,
                    Details = new[] { a.IsCurve ? L10n.T("Distillation curve") : L10n.T("Bulk properties"), kv.Key.StartsWith("file:") ? Path.GetFileName(kv.Key.Substring(5)) : L10n.T("This simulation") },
                });
            }
            pick.ItemsChanged();
        }

        private string AssayInfo()
        {
            var a = FindAssay(Wizard.Pick(AssayPickId).Selected.FirstOrDefault());
            if (a == null) return Assays().Count == 0 && _fileAssays.Count == 0 ? L10n.T("This simulation doesn't have any assay. Open an assay file, or go back and start from the bulk properties or from a curve.") : "";
            if (a.IsCurve) return L10n.N("A distillation curve with {0} point.", "A distillation curve with {0} points.", a.PX?.Count ?? 0, a.PX?.Count ?? 0);
            return L10n.T("Bulk properties: MW {0}, SG {1}.", Fmt(a.MW, "0.##"), Fmt(a.SG60, "0.####"));
        }

        private static Assay ReadAssayFile(string path)
        {
            var doc = XDocument.Load(path);
            var a = new Assay();
            var root = doc.Root;
            var data = root.Name.LocalName == "Assay" || !root.Elements().Any(e => e.Name.LocalName == "Assay") ? root.Elements().ToList() : root.Elements().First(e => e.Name.LocalName == "Assay").Elements().ToList();
            a.LoadData(data);
            return a;
        }

        private static void WriteAssayFile(Assay a, string path)
        {
            var doc = new XDocument(new XElement("Assay", a.SaveData()));
            doc.Save(path);
        }

        /// <summary>Fills the steps with the data of an assay.</summary>
        public void LoadAssay(Assay a)
        {
            if (a == null) return;
            _assay = a;
            _assayKind = a.IsCurve ? StartCurve : StartBulk;
            if (a.IsCurve)
            {
                var input = FluidCharacterizer.CurveInputFromAssay(a);
                Choice(CurveTypeId).Value = ((int)input.CurveType).ToString(CultureInfo.InvariantCulture);
                Choice(CurveBasisId).Value = ((int)input.Basis).ToString(CultureInfo.InvariantCulture);
                ((WizardCheckField)Wizard.Field(CurveD20Id)).Value = input.SGAt20C;
                Number(CurveVt1Id).Value = input.ViscosityT1;
                Number(CurveVt2Id).Value = input.ViscosityT2;
                Number(CurveKId).Value = input.WatsonK;
                Number(CurveBulkMwId).Value = input.BulkMW > 0 ? input.BulkMW : double.NaN;
                Number(CurveBulkApiId).Value = input.BulkAPI > 0 ? input.BulkAPI : double.NaN;
                var t = Wizard.Table(CurveTableId);
                t.Rows.Clear();
                foreach (var p in input.Points)
                    t.Rows.Add(new object[] { p.Fraction * 100, p.Temperature, p.MW ?? double.NaN, p.SG ?? double.NaN, p.Viscosity1 ?? double.NaN, p.Viscosity2 ?? double.NaN, double.NaN, double.NaN, double.NaN });
                t.RowsChanged();
            }
            else
            {
                var input = FluidCharacterizer.BulkInputFromAssay(a);
                Number(BulkMwId).Value = input.MW > 0 ? input.MW : double.NaN;
                Number(BulkSgId).Value = input.SG > 0 ? input.SG : double.NaN;
                Number(BulkNbpId).Value = input.NBP > 0 ? input.NBP : double.NaN;
                Number(BulkV1Id).Value = input.V1 > 0 ? input.V1 : double.NaN;
                Number(BulkV2Id).Value = input.V2 > 0 ? input.V2 : double.NaN;
                Number(BulkT1Id).Value = input.T1;
                Number(BulkT2Id).Value = input.T2;
            }
            var defined = FluidCharacterizer.ReadDefined(a);
            var dt = Wizard.Table(DefinedTableId);
            dt.Rows.Clear();
            if (defined != null)
            {
                foreach (var c in defined.Compounds) dt.Rows.Add(new object[] { c.Name, c.Fraction * 100 });
                Choice(DefinedBasisId).Value = defined.Basis;
                ((WizardCheckField)Wizard.Field(DefinedInCurveId)).Value = defined.IncludedInCurve;
            }
            dt.RowsChanged();
            var cont = FluidCharacterizer.ReadContaminants(a);
            var ct = Wizard.Table(ContaminantsId);
            for (int i = 0; i < ContaminantRows.Length; i++)
                ct.Rows[i][1] = cont.TryGetValue(ContaminantRows[i].Key, out var v) ? v : double.NaN;
            ct.RowsChanged();
            ((WizardTextField)Wizard.Field(AssayNameId)).Value = a.Name ?? "";
        }

        // ---- bulk properties

        private void BuildBulkStep()
        {
            var s = Wizard.AddStep(L10n.T("Bulk Properties"), L10n.T("Give at least one of the molar weight, the specific gravity and the average boiling point of the plus fraction. The viscosities are optional."));
            s.IsVisible = () => Kind == StartBulk;
            var su = Units;
            s.Add(new WizardNumberField { Id = BulkMwId, Label = L10n.T("Molar weight"), Unit = UnitOfMeasure.molecularWeight, DisplayUnit = su.molecularWeight, Minimum = 0 });
            s.Add(new WizardNumberField { Id = BulkSgId, Label = L10n.T("Specific gravity (60 F/60 F)"), Minimum = 0.3, Maximum = 1.5, RangeMessage = L10n.T("The specific gravity has to be between 0.3 and 1.5.") });
            s.Add(new WizardNumberField { Id = BulkNbpId, Label = L10n.T("Average normal boiling point"), Unit = UnitOfMeasure.temperature, DisplayUnit = su.temperature });
            s.Add(new WizardNumberField { Id = BulkV1Id, Label = L10n.T("Kinematic viscosity at the first temperature (optional)"), Unit = UnitOfMeasure.cinematic_viscosity, DisplayUnit = su.cinematic_viscosity });
            s.Add(new WizardNumberField { Id = BulkT1Id, Label = L10n.T("First temperature"), Unit = UnitOfMeasure.temperature, DisplayUnit = su.temperature, Value = 37.78 + 273.15 });
            s.Add(new WizardNumberField { Id = BulkV2Id, Label = L10n.T("Kinematic viscosity at the second temperature (optional)"), Unit = UnitOfMeasure.cinematic_viscosity, DisplayUnit = su.cinematic_viscosity });
            s.Add(new WizardNumberField { Id = BulkT2Id, Label = L10n.T("Second temperature"), Unit = UnitOfMeasure.temperature, DisplayUnit = su.temperature, Value = 98.89 + 273.15 });
            var count = s.Add(new WizardNumberField { Id = BulkCountId, Label = L10n.T("Number of pseudocomponents"), Value = 10, Minimum = 1, Maximum = 100, RangeMessage = L10n.T("The number of pseudocomponents has to be between 1 and 100."), RequiredMessage = L10n.T("Give the number of pseudocomponents.") });
            s.Add(new WizardNumberField { Id = BulkMw0Id, Label = L10n.T("The distribution starts at the molar weight"), Unit = UnitOfMeasure.molecularWeight, DisplayUnit = su.molecularWeight, Value = 80, Help = L10n.T("The lightest compound the plus fraction can hold. 80 to 90 suits a C7+ fraction.") });
            s.Add(new WizardNumberField { Id = BulkSg0Id, Label = L10n.T("The distribution starts at the specific gravity"), Value = 0.7 });
            s.Add(new WizardNumberField { Id = BulkNbp0Id, Label = L10n.T("The distribution starts at the boiling point"), Unit = UnitOfMeasure.temperature, DisplayUnit = su.temperature, Value = 333 });
            var pna = s.Add(new WizardTableField { Id = BulkPnaId, Label = L10n.T("PNA analysis of the fraction (optional)"), CanAddRows = false, CanPaste = true });
            pna.AddColumn("p", L10n.T("Paraffins (%)"), WizardColumnKind.Number);
            pna.AddColumn("n", L10n.T("Naphthenes (%)"), WizardColumnKind.Number);
            pna.AddColumn("a", L10n.T("Aromatics (%)"), WizardColumnKind.Number);
            pna.Rows.Add(new object[] { double.NaN, double.NaN, double.NaN });
            s.Validate = () =>
            {
                var mw = Value(BulkMwId); var sg = Value(BulkSgId); var tb = Value(BulkNbpId);
                if (double.IsNaN(mw) && double.IsNaN(sg) && double.IsNaN(tb)) return L10n.T("Give at least one of the molar weight, the specific gravity and the boiling point of the fraction.");
                if (!double.IsNaN(mw) && mw <= Value(BulkMw0Id)) return L10n.T("The molar weight has to be above the molar weight the distribution starts at.");
                if (!double.IsNaN(sg) && sg <= Value(BulkSg0Id)) return L10n.T("The specific gravity has to be above the specific gravity the distribution starts at.");
                if (!double.IsNaN(tb) && tb <= Value(BulkNbp0Id)) return L10n.T("The boiling point has to be above the boiling point the distribution starts at.");
                return null;
            };
        }

        private BulkFractionInput BulkInput()
        {
            double V(string id) { var v = Value(id); return double.IsNaN(v) ? 0 : v; }
            var input = new BulkFractionInput
            {
                MW = V(BulkMwId), SG = V(BulkSgId), NBP = V(BulkNbpId), V1 = V(BulkV1Id), V2 = V(BulkV2Id),
                NumberOfPseudocomponents = (int)Math.Round(Value(BulkCountId)),
                MW0 = V(BulkMw0Id), SG0 = V(BulkSg0Id), NBP0 = V(BulkNbp0Id),
            };
            if (!double.IsNaN(Value(BulkT1Id))) input.T1 = Value(BulkT1Id);
            if (!double.IsNaN(Value(BulkT2Id))) input.T2 = Value(BulkT2Id);
            var row = Wizard.Table(BulkPnaId).Rows[0];
            if (Opt(row[0]).HasValue || Opt(row[1]).HasValue || Opt(row[2]).HasValue)
            {
                input.xP = Opt(row[0]) ?? 0; input.xN = Opt(row[1]) ?? 0; input.xA = Opt(row[2]) ?? 0;
            }
            return input;
        }

        // ---- distillation curve

        private void BuildCurveStep()
        {
            var s = Wizard.AddStep(L10n.T("Distillation Curve"), L10n.T("Type, paste or import the curve. The temperature column is required; the molar weight, the specific gravity, the viscosities and the PNA analysis of the points are optional."));
            s.IsVisible = () => Kind == StartCurve;
            var su = Units;
            var type = s.Add(new WizardChoiceField { Id = CurveTypeId, Label = L10n.T("Curve"), Style = WizardChoiceStyle.List, Value = "0" });
            type.AddOption("0", L10n.T("TBP (ASTM D2892)"));
            type.AddOption("1", L10n.T("ASTM D86"));
            type.AddOption("2", L10n.T("ASTM D1160 (10 mmHg)"));
            type.AddOption("3", L10n.T("Simulated distillation (ASTM D2887)"));
            type.AddOption("4", L10n.T("Equilibrium flash vaporization (EFV)"));
            var basis = s.Add(new WizardChoiceField { Id = CurveBasisId, Label = L10n.T("The distilled fraction is on the"), Style = WizardChoiceStyle.Inline, Value = "0" });
            basis.AddOption("0", L10n.T("liquid volume basis"));
            basis.AddOption("1", L10n.T("mole basis"));
            basis.AddOption("2", L10n.T("mass basis"));
            var t = s.Add(new WizardTableField { Id = CurveTableId, CanAddRows = true, CanPaste = true, EmptyMessage = L10n.T("Type, paste or import the points of the curve.") });
            t.AddColumn("pct", L10n.T("Distilled (%)"), WizardColumnKind.Number);
            var tc = t.AddColumn("t", L10n.T("Temperature"), WizardColumnKind.Number, UnitOfMeasure.temperature); tc.DisplayUnit = su.temperature;
            var mwc = t.AddColumn("mw", L10n.T("Molar weight"), WizardColumnKind.Number); mwc.Digits = 4;
            var sgc = t.AddColumn("sg", L10n.T("SG"), WizardColumnKind.Number); sgc.Digits = 4;
            var v1 = t.AddColumn("v1", L10n.T("Viscosity 1"), WizardColumnKind.Number, UnitOfMeasure.cinematic_viscosity); v1.DisplayUnit = su.cinematic_viscosity;
            var v2 = t.AddColumn("v2", L10n.T("Viscosity 2"), WizardColumnKind.Number, UnitOfMeasure.cinematic_viscosity); v2.DisplayUnit = su.cinematic_viscosity;
            t.AddColumn("p", L10n.T("P (%)"), WizardColumnKind.Number);
            t.AddColumn("n", L10n.T("N (%)"), WizardColumnKind.Number);
            t.AddColumn("a", L10n.T("A (%)"), WizardColumnKind.Number);
            t.NewRow = () => Enumerable.Repeat((object)double.NaN, 9).ToArray();
            var file = s.Add(new WizardFileField { Id = CurveFileId, Label = L10n.T("Import the points from a file"), FilterName = L10n.T("Spreadsheet or Text File") });
            file.Patterns.AddRange(DataImport.FilePatterns);
            file.Changed = () =>
            {
                var path = file.Value;
                if (string.IsNullOrWhiteSpace(path) || path == _lastCurveFile || !File.Exists(path)) return;
                _lastCurveFile = path;
                ImportFile(path);
            };
            var actions = s.Add(new WizardActionField { Id = CurveActionsId });
            actions.AddAction(L10n.T("Paste From the Clipboard"), Actions.PasteClipboard);
            actions.AddAction(L10n.T("Clear the Table"), "", ctx => { t.Rows.Clear(); t.RowsChanged(); _importNote = null; return Task.CompletedTask; }).IsEnabled = () => t.Rows.Count > 0;
            s.Add(new WizardInfoField { Id = CurveInfoId, Content = () => _importNote ?? "" });
            s.Add(new WizardCheckField { Id = CurveD20Id, Label = L10n.T("The SG column holds the density at 20 C (d20) instead of SG 60/60 F") });
            s.Add(new WizardNumberField { Id = CurveVt1Id, Label = L10n.T("Temperature of viscosity 1"), Unit = UnitOfMeasure.temperature, DisplayUnit = su.temperature, Value = 37.78 + 273.15 });
            s.Add(new WizardNumberField { Id = CurveVt2Id, Label = L10n.T("Temperature of viscosity 2"), Unit = UnitOfMeasure.temperature, DisplayUnit = su.temperature, Value = 98.89 + 273.15 });
            s.Add(new WizardNumberField { Id = CurveKId, Label = L10n.T("Watson K of the sample"), Value = 12, Help = L10n.T("Brings the D1160 curve from 10 mmHg to atmospheric pressure."), IsVisible = () => Choice(CurveTypeId).Value == "2" });
            s.Add(new WizardNumberField { Id = CurveBulkMwId, Label = L10n.T("Molar weight of the sample (optional)"), Unit = UnitOfMeasure.molecularWeight, DisplayUnit = su.molecularWeight, Help = L10n.T("The molar weights of the cuts are scaled so that the sample has this molar weight.") });
            s.Add(new WizardNumberField { Id = CurveBulkApiId, Label = L10n.T("API gravity of the sample (optional)"), Help = L10n.T("The specific gravities of the cuts are scaled so that the sample has this gravity. The EFV curve also needs it to convert to D86.") });
            var chart = s.Add(new WizardChartField { Id = CurveChartId, Height = 260 });
            chart.Content = () =>
            {
                var c = new WizardChart { XTitle = L10n.T("Distilled (%)"), YTitle = L10n.T("Temperature ({0})", TUnit), EmptyText = L10n.T("The curve shows up here once the table has points.") };
                var pts = CurveInput(false).Points;
                if (pts.Count > 0) c.AddSeries(type.Options.First(o => o.Value == type.Value).Title, pts.Select(p => p.Fraction * 100), pts.Select(p => Converter.ConvertFromSI(TUnit, p.Temperature)), WizardSeriesStyle.LineAndPoints);
                return c;
            };
            s.Validate = () =>
            {
                var pts = CurveInput(false).Points;
                if (pts.Count < 3) return L10n.T("The distillation curve needs at least three points.");
                for (int i = 1; i < pts.Count; i++)
                    if (pts[i].Fraction <= pts[i - 1].Fraction) return L10n.T("The distilled fractions have to go up from one point to the next.");
                if (Choice(CurveTypeId).Value != "3" && pts.Count > 0 && (pts[0].Fraction > 0.1 || pts[pts.Count - 1].Fraction < 0.9))
                    return L10n.T("The curve has to cover the distilled fractions from 10 % or less to 90 % or more.");
                return null;
            };
        }

        /// <summary>The curve as the steps hold it, in SI.</summary>
        public DistillationCurveInput CurveInput(bool withCuts = true)
        {
            var input = new DistillationCurveInput
            {
                CurveType = (DistillationCurveType)int.Parse(Choice(CurveTypeId).Value ?? "0", CultureInfo.InvariantCulture),
                Basis = (DistillationCurveBasis)int.Parse(Choice(CurveBasisId).Value ?? "0", CultureInfo.InvariantCulture),
                SGAt20C = Wizard.Checked(CurveD20Id),
                WatsonK = double.IsNaN(Value(CurveKId)) ? 12 : Value(CurveKId),
                BulkMW = double.IsNaN(Value(CurveBulkMwId)) ? 0 : Value(CurveBulkMwId),
                BulkAPI = double.IsNaN(Value(CurveBulkApiId)) ? 0 : Value(CurveBulkApiId),
            };
            if (!double.IsNaN(Value(CurveVt1Id))) input.ViscosityT1 = Value(CurveVt1Id);
            if (!double.IsNaN(Value(CurveVt2Id))) input.ViscosityT2 = Value(CurveVt2Id);
            foreach (var r in Wizard.Table(CurveTableId).Rows)
            {
                var pct = Num(r[0]); var t = Num(r[1]);
                if (double.IsNaN(pct) || double.IsNaN(t)) continue;
                double? frac(object v) { var o = Opt(v); return o.HasValue ? o.Value / 100 : (double?)null; }
                input.Points.Add(new DistillationCurvePoint { Fraction = pct / 100, Temperature = t, MW = Opt(r[2]), SG = Opt(r[3]), Viscosity1 = Opt(r[4]), Viscosity2 = Opt(r[5]), xP = frac(r[6]), xN = frac(r[7]), xA = frac(r[8]) });
            }
            input.Points = input.Points.OrderBy(p => p.Fraction).ToList();
            if (withCuts)
            {
                if (Choice(CutModeId).Value == "temperatures") input.CutTemperatures.AddRange(CutTemperatures());
                else input.NumberOfCuts = (int)Math.Round(double.IsNaN(Value(CutCountId)) ? 10 : Value(CutCountId));
            }
            return input;
        }

        // ---- table of pseudocomponents

        private void BuildTableStep()
        {
            var s = Wizard.AddStep(L10n.T("Pseudocomponents"), L10n.T("One row per pseudocomponent. Each row needs at least one of MW, NBP and SG; the correlations estimate what the row leaves empty, and the values it gives are kept."));
            s.IsVisible = () => Kind == StartTable;
            var su = Units;
            var t = s.Add(new WizardTableField { Id = TableId, CanAddRows = true, CanPaste = true, EmptyMessage = L10n.T("Type, paste or import the pseudocomponents.") });
            t.AddColumn("name", L10n.T("Name"));
            t.AddColumn("x", L10n.T("Mole fraction (optional)"), WizardColumnKind.Number);
            t.AddColumn("mw", L10n.T("Molar weight"), WizardColumnKind.Number);
            var nbp = t.AddColumn("nbp", L10n.T("NBP"), WizardColumnKind.Number, UnitOfMeasure.temperature); nbp.DisplayUnit = su.temperature;
            t.AddColumn("sg", L10n.T("SG"), WizardColumnKind.Number);
            var tcc = t.AddColumn("tc", L10n.T("Tc"), WizardColumnKind.Number, UnitOfMeasure.temperature); tcc.DisplayUnit = su.temperature;
            var pcc = t.AddColumn("pc", L10n.T("Pc"), WizardColumnKind.Number, UnitOfMeasure.pressure); pcc.DisplayUnit = su.pressure;
            t.AddColumn("w", L10n.T("Acentric factor"), WizardColumnKind.Number);
            t.AddColumn("p", L10n.T("P (%)"), WizardColumnKind.Number);
            t.AddColumn("n", L10n.T("N (%)"), WizardColumnKind.Number);
            t.AddColumn("a", L10n.T("A (%)"), WizardColumnKind.Number);
            t.NewRow = () => new object[] { "", double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN };
            var file = s.Add(new WizardFileField { Id = TableFileId, Label = L10n.T("Import the pseudocomponents from a file"), FilterName = L10n.T("Spreadsheet or Text File") });
            file.Patterns.AddRange(DataImport.FilePatterns);
            file.Changed = () =>
            {
                var path = file.Value;
                if (string.IsNullOrWhiteSpace(path) || path == _lastTableFile || !File.Exists(path)) return;
                _lastTableFile = path;
                ImportFile(path);
            };
            var actions = s.Add(new WizardActionField { Id = TableActionsId });
            actions.AddAction(L10n.T("Paste From the Clipboard"), Actions.PasteClipboard);
            actions.AddAction(L10n.T("Clear the Table"), "", ctx => { t.Rows.Clear(); t.RowsChanged(); _importNote = null; return Task.CompletedTask; }).IsEnabled = () => t.Rows.Count > 0;
            s.Add(new WizardInfoField { Id = TableInfoId, Content = () => _importNote ?? "" });
            s.Validate = () =>
            {
                var rows = TableRows(out _);
                if (rows.Count == 0) return L10n.T("Give at least one pseudocomponent.");
                for (int i = 0; i < rows.Count; i++)
                    if (!rows[i].MW.HasValue && !rows[i].NBP.HasValue && !rows[i].SG.HasValue)
                        return L10n.T("Row {0} ('{1}'): provide at least one of MW, NBP or SG.", i + 1, rows[i].Name);
                return null;
            };
        }

        private List<PseudoCompoundInput> TableRows(out List<double> moleFractions)
        {
            var rows = new List<PseudoCompoundInput>();
            var x = new List<double>();
            var anyX = false;
            foreach (var r in Wizard.Table(TableId).Rows)
            {
                var name = (r[0] as string ?? "").Trim();
                double? pct(int i) { var o = r.Length > i ? Opt(r[i]) : null; return o.HasValue ? o.Value / 100 : (double?)null; }
                var row = new PseudoCompoundInput { Name = name, MW = Opt(r[2]), NBP = Opt(r[3]), SG = Opt(r[4]), Tc = Opt(r[5]), Pc = Opt(r[6]), AF = Opt(r[7]), xP = pct(8), xN = pct(9), xA = pct(10) };
                if (name == "" && !row.MW.HasValue && !row.NBP.HasValue && !row.SG.HasValue) continue;
                rows.Add(row);
                var xi = Opt(r[1]);
                anyX |= xi.HasValue;
                x.Add(xi ?? 0);
            }
            moleFractions = anyX ? x : null;
            if (moleFractions != null && moleFractions.Sum() > 0) moleFractions = moleFractions.Select(v => v / x.Sum()).ToList();
            return rows;
        }

        // ---- imports

        /// <summary>Imports the points of the curve (or the rows of the table) from a spreadsheet or a text file.</summary>
        public int ImportFile(string path) => ImportTable(DataImport.ReadFile(path), Path.GetFileName(path));

        /// <summary>Imports a block of text, as the clipboard gives it, into the curve or the table.</summary>
        public int ImportText(string text) => ImportTable(DataImport.ReadText(text ?? ""), L10n.T("the clipboard"));

        private int ImportTable(ImportedTable data, string source)
        {
            var table = Wizard.Table(Kind == StartTable ? TableId : CurveTableId);
            var keys = Kind == StartTable
                ? new[] { new[] { "name", "compound", "nome" }, new[] { "x", "mole", "frac" }, new[] { "mw", "molar", "weight", "mass" }, new[] { "nbp", "tb", "boil" }, new[] { "sg", "gravity", "density" }, new[] { "tc" }, new[] { "pc" }, new[] { "w", "omega", "acentric" }, new[] { "p", "paraf" }, new[] { "n", "naph" }, new[] { "a", "arom" } }
                : new[] { new[] { "%", "pct", "percent", "dist", "vol", "frac" }, new[] { "t", "temp", "tbp", "d86", "d1160", "d2887", "efv" }, new[] { "mw", "molar", "weight" }, new[] { "sg", "gravity", "dens", "d15", "d20" }, new[] { "v1", "visc1", "visc 1", "viscosity 1", "38", "100" }, new[] { "v2", "visc2", "visc 2", "viscosity 2", "99", "210" }, new[] { "p", "paraf" }, new[] { "n", "naph" }, new[] { "a", "arom" } };
            var map = new int[keys.Length];
            var units = new string[keys.Length];
            for (int i = 0; i < map.Length; i++) map[i] = -1;
            if (data.Header != null && data.Header.Count > 0)
            {
                for (int h = 0; h < data.Header.Count; h++)
                {
                    var head = (data.Header[h] ?? "").Trim();
                    var unit = "";
                    var open = head.IndexOf('(');
                    if (open > 0 && head.EndsWith(")")) { unit = head.Substring(open + 1, head.Length - open - 2).Trim(); head = head.Substring(0, open).Trim(); }
                    var low = head.ToLowerInvariant();
                    for (int c = 0; c < keys.Length; c++)
                    {
                        if (map[c] >= 0) continue;
                        if (keys[c].Any(k => low == k || (k.Length > 2 && low.Contains(k))))
                        {
                            map[c] = h; units[c] = unit; break;
                        }
                    }
                }
            }
            if (map.All(m => m < 0))
                for (int i = 0; i < map.Length; i++) map[i] = i;
            var added = 0;
            var rows = new List<object[]>();
            foreach (var r in data.Rows)
            {
                var row = table.CreateRow();
                var any = false;
                for (int c = 0; c < map.Length && c < table.Columns.Count; c++)
                {
                    if (map[c] < 0 || map[c] >= r.Length) continue;
                    var col = table.Columns[c];
                    if (col.Kind == WizardColumnKind.Text) { row[c] = r[map[c]]?.Trim() ?? ""; continue; }
                    var v = DataImport.ParseNumber(r[map[c]]);
                    if (double.IsNaN(v)) continue;
                    any = true;
                    var unit = !string.IsNullOrEmpty(units[c]) ? units[c] : col.DisplayUnit;
                    if (col.Unit != UnitOfMeasure.none && !string.IsNullOrEmpty(unit))
                    {
                        try { v = Converter.ConvertToSI(unit, v); } catch { v = Converter.ConvertToSI(col.DisplayUnit, v); }
                    }
                    row[c] = v;
                }
                if (any) { rows.Add(row); added++; }
            }
            if (added == 0) throw new InvalidOperationException(L10n.T("{0} doesn't have any number in the recognized columns.", source));
            table.Rows.Clear();
            table.Rows.AddRange(rows);
            table.RowsChanged();
            _importNote = L10n.N("{0} row imported from {1}.", "{0} rows imported from {1}.", added, added, source);
            return added;
        }

        // ---- light ends and contaminants

        private void BuildDefinedStep()
        {
            var s = Wizard.AddStep(L10n.T("Light Ends and Contaminants"), L10n.T("The real compounds the analysis reports one by one (inerts, methane to the pentanes) and the contaminants of the whole fluid. Both are optional."));
            s.IsVisible = () => Kind == StartBulk || Kind == StartCurve || Kind == StartTable;
            bool lightEnds() => Kind == StartBulk || Kind == StartCurve;
            var t = s.Add(new WizardTableField { Id = DefinedTableId, Label = L10n.T("Light ends"), CanAddRows = true, CanPaste = true, IsVisible = lightEnds });
            var cc = t.AddColumn("compound", L10n.T("Compound"), WizardColumnKind.Choice);
            cc.Choices.AddRange(LightEnds.Candidates(Compounds.Values));
            t.AddColumn("pct", L10n.T("Fraction of the fluid (%)"), WizardColumnKind.Number);
            t.NewRow = () => new object[] { "", double.NaN };
            var basis = s.Add(new WizardChoiceField { Id = DefinedBasisId, Label = L10n.T("The fractions are on the"), Style = WizardChoiceStyle.Inline, Value = LightEnds.MoleBasis, IsVisible = lightEnds });
            basis.AddOption(LightEnds.MoleBasis, L10n.T("mole basis"));
            basis.AddOption(LightEnds.MassBasis, L10n.T("mass basis"));
            basis.AddOption(LightEnds.VolumeBasis, L10n.T("liquid volume basis"));
            s.Add(new WizardCheckField { Id = DefinedInCurveId, Label = L10n.T("The curve covers the light ends (it was run on the whole crude)"), IsVisible = () => Kind == StartCurve, Help = L10n.T("The cuts then start where the light ends stop, so that their share isn't counted twice. The light ends have to be on the basis of the curve.") });
            var ct = s.Add(new WizardTableField { Id = ContaminantsId, Label = L10n.T("Contaminants of the whole fluid (optional)"), CanAddRows = false, CanPaste = true });
            ct.AddColumn("name", L10n.T("Contaminant")).ReadOnly = true;
            ct.AddColumn("value", L10n.T("Value"), WizardColumnKind.Number);
            ct.AddColumn("unit", L10n.T("Unit")).ReadOnly = true;
            foreach (var r in ContaminantRows) ct.Rows.Add(new object[] { ContaminantTitle(r.Key), double.NaN, r.Unit });
            s.Validate = () =>
            {
                if (!lightEnds()) return null;
                var d = DefinedComposition();
                if (d == null) return null;
                var sum = d.Compounds.Sum(c => c.Fraction);
                if (sum >= 1) return L10n.T("The light ends add up to {0:N2} %, which leaves nothing for the pseudocomponents.", sum * 100);
                if (d.IncludedInCurve && Kind == StartCurve)
                {
                    var curveBasis = LightEnds.CurveBasisName(int.Parse(Choice(CurveBasisId).Value ?? "0", CultureInfo.InvariantCulture));
                    if (!string.Equals(curveBasis, d.Basis, StringComparison.OrdinalIgnoreCase))
                        return L10n.T("The light ends are on the {0} basis and the curve is on the {1} basis. To cut the pseudocomponents above the light ends, give the light ends on the basis of the curve.", FluidCharacterizer.BasisName(d.Basis), FluidCharacterizer.BasisName(curveBasis));
                }
                return null;
            };
        }

        private DefinedComposition DefinedComposition()
        {
            var d = new DefinedComposition { Basis = Choice(DefinedBasisId).Value ?? LightEnds.MoleBasis, IncludedInCurve = Kind == StartCurve && Wizard.Checked(DefinedInCurveId) };
            foreach (var r in Wizard.Table(DefinedTableId).Rows)
            {
                var name = (r[0] as string ?? "").Trim();
                var v = Num(r[1]);
                if (name == "" || double.IsNaN(v) || v <= 0) continue;
                d.Compounds.Add(new DefinedCompound { Name = name, Fraction = v / 100 });
            }
            return d.Compounds.Count == 0 ? null : d;
        }

        private Dictionary<string, double> Contaminants()
        {
            var d = new Dictionary<string, double>();
            var rows = Wizard.Table(ContaminantsId).Rows;
            for (int i = 0; i < ContaminantRows.Length && i < rows.Count; i++)
            {
                var v = Num(rows[i][1]);
                if (!double.IsNaN(v) && v > 0) d[ContaminantRows[i].Key] = v;
            }
            return d;
        }

        // ---- cuts

        private void BuildCutsStep()
        {
            var s = Wizard.AddStep(L10n.T("Cuts"), L10n.T("The wizard converts the curve to a TBP curve, fits a polynomial through it and cuts it. Each cut becomes one pseudocomponent at its middle boiling point."));
            s.IsVisible = () => Kind == StartCurve;
            var mode = s.Add(new WizardChoiceField { Id = CutModeId, Label = L10n.T("Cut the curve"), Style = WizardChoiceStyle.Inline, Value = "count" });
            mode.AddOption("count", L10n.T("into a number of cuts"));
            mode.AddOption("temperatures", L10n.T("at given temperatures"));
            s.Add(new WizardNumberField { Id = CutCountId, Label = L10n.T("Number of cuts"), Value = 10, Minimum = 1, Maximum = 100, RangeMessage = L10n.T("The number of cuts has to be between 1 and 100."), IsVisible = () => mode.Value == "count" });
            s.Add(new WizardTextField { Id = CutTemperaturesId, Label = L10n.T("Cut temperatures ({0}, TBP), one per line or separated by semicolons", TUnit), Multiline = true, IsVisible = () => mode.Value == "temperatures" });
            var chart = s.Add(new WizardChartField { Id = CutChartId, Height = 300 });
            chart.Content = CutChart;
            s.Add(new WizardInfoField { Id = CutInfoId, Content = () => _cutNote ?? "" });
            s.Validate = () =>
            {
                if (mode.Value == "temperatures" && CutTemperatures().Count == 0) return L10n.T("Give at least one cut temperature.");
                try { new FluidCharacterizer { Flowsheet = Flowsheet, AvailableCompounds = Compounds, Defined = DefinedComposition() }.CutCurve(CurveInput()); }
                catch (Exception ex) { return ex.Message; }
                return null;
            };
        }

        private string _cutNote;

        private List<double> CutTemperatures()
        {
            var list = new List<double>();
            foreach (var part in (Wizard.Text(CutTemperaturesId) ?? "").Split(new[] { '\r', '\n', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var p = part.Trim();
                if (double.TryParse(p, NumberStyles.Float, CultureInfo.CurrentCulture, out var v) || double.TryParse(p, NumberStyles.Float, CultureInfo.InvariantCulture, out v))
                    list.Add(Converter.ConvertToSI(TUnit, v));
            }
            return list;
        }

        private WizardChart CutChart()
        {
            var c = new WizardChart { XTitle = L10n.T("Distilled (%)"), YTitle = L10n.T("TBP ({0})", TUnit), EmptyText = L10n.T("The fitted curve and the cuts show up here.") };
            try
            {
                var r = new FluidCharacterizer { Flowsheet = Flowsheet, AvailableCompounds = Compounds, Defined = DefinedComposition() }.CutCurve(CurveInput());
                c.AddSeries(L10n.T("TBP from the curve"), r.TBPPoints.Select(p => p.Item1 * 100), r.TBPPoints.Select(p => Converter.ConvertFromSI(TUnit, p.Item2)), WizardSeriesStyle.Points);
                var xs = Enumerable.Range(0, 101).Select(i => i / 100.0).ToList();
                c.AddSeries(L10n.T("Fitted TBP"), xs.Select(x => x * 100), xs.Select(x => Converter.ConvertFromSI(TUnit, r.TBPAt(x))));
                c.AddSeries(L10n.T("Cuts"), r.Cuts.Select(k => k.MidFraction * 100), r.Cuts.Select(k => Converter.ConvertFromSI(TUnit, k.MidTemperature)), WizardSeriesStyle.Points);
                _cutNote = L10n.N("{0} cut, from {1} to {2} {3}.", "{0} cuts, from {1} to {2} {3}.", r.Cuts.Count, r.Cuts.Count,
                    Fmt(Converter.ConvertFromSI(TUnit, r.Cuts.First().InitialTemperature), "0.#"), Fmt(Converter.ConvertFromSI(TUnit, r.Cuts.Last().FinalTemperature), "0.#"), TUnit);
            }
            catch (Exception ex) { _cutNote = ex.Message; }
            return c;
        }

        // ---- correlations

        private void BuildMethodsStep()
        {
            var s = Wizard.AddStep(L10n.T("Correlations"), L10n.T("The correlations that estimate the properties of the pseudocomponents. The ones already picked suit most petroleum fractions."));
            s.IsVisible = () => IsPetroleum;
            WizardChoiceField AddList(string id, string label, IEnumerable<string> values, string value, Func<bool> visible = null)
            {
                var f = s.Add(new WizardChoiceField { Id = id, Label = label, Style = WizardChoiceStyle.List, Value = value, IsVisible = visible });
                foreach (var v in values) f.AddOption(v, v);
                return f;
            }
            AddList(MwMethodId, L10n.T("Molar weight"), CharacterizationMethods.MWMethods.Where(m => m != "Farah (2006)" || true), "Winn (1956)");
            AddList(SgMethodId, L10n.T("Specific gravity of the cuts (when the curve doesn't give it)"), CharacterizationMethods.SGMethods, CharacterizationMethods.SGMethods[0], () => Kind == StartCurve);
            AddList(ViscMethodId, L10n.T("Viscosity of the cuts (when the curve doesn't give it)"), CharacterizationMethods.ViscosityMethods, CharacterizationMethods.ViscosityMethods[0], () => Kind == StartCurve);
            AddList(TcMethodId, L10n.T("Critical temperature"), CharacterizationMethods.TcMethods, CharacterizationMethods.TcMethods[0]);
            AddList(PcMethodId, L10n.T("Critical pressure"), CharacterizationMethods.PcMethods, CharacterizationMethods.PcMethods[0]);
            AddList(AfMethodId, L10n.T("Acentric factor"), CharacterizationMethods.AFMethods, CharacterizationMethods.AFMethods[0]);
            s.Add(new WizardCheckField { Id = AdjustAfId, Label = L10n.T("Adjust the acentric factors so that the property package reproduces the boiling points"), IsVisible = () => Kind != StartTable });
            s.Add(new WizardCheckField { Id = AdjustZraId, Label = L10n.T("Adjust the Rackett parameters so that the property package reproduces the specific gravities"), Value = true, IsVisible = () => Kind != StartTable });
            s.Add(new WizardInfoField
            {
                Id = MethodsInfoId,
                Content = () =>
                {
                    var m = Wizard.Choice(MwMethodId);
                    if (Kind == StartBulk && m == "Farah (2006)") return L10n.T("Farah (2006) needs the viscosities of the cuts, which the bulk characterization estimates. Pick it only when you gave the viscosities of the fraction.");
                    if ((Wizard.Choice(TcMethodId) ?? "").StartsWith("Farah") || (Wizard.Choice(PcMethodId) ?? "").StartsWith("Farah"))
                        return L10n.T("The Farah correlations read the critical point off the viscosities of the cuts. Use them when the viscosities are measured.");
                    return "";
                },
            });
        }

        private CharacterizationMethods Methods()
        {
            return new CharacterizationMethods
            {
                MW = Wizard.Choice(MwMethodId), SG = Wizard.Choice(SgMethodId), Viscosity = Wizard.Choice(ViscMethodId),
                Tc = Wizard.Choice(TcMethodId), Pc = Wizard.Choice(PcMethodId), AcentricFactor = Wizard.Choice(AfMethodId),
                AdjustAcentricFactor = Wizard.Checked(AdjustAfId), AdjustRackett = Wizard.Checked(AdjustZraId),
            };
        }

        // ---- polymer

        private void BuildPolymerStep()
        {
            var s = Wizard.AddStep(L10n.T("Polymer"), L10n.T("Cuts of the same chemistry share the parameters of the base polymer; only the molar mass, and with it the segment number of PC-SAFT, changes from cut to cut."));
            s.IsVisible = () => Start == StartPolymer;
            var mode = s.Add(new WizardChoiceField { Id = PolymerModeId, Label = L10n.T("Make"), Style = WizardChoiceStyle.Inline, Value = "cuts" });
            mode.AddOption("cuts", L10n.T("cuts of a molar mass distribution"));
            mode.AddOption("copolymer", L10n.T("a copolymer of two repeat units"));
            var polymers = PolymerNames();
            WizardChoiceField AddList(string id, string label, Func<bool> visible, string value)
            {
                var f = s.Add(new WizardChoiceField { Id = id, Label = label, Style = WizardChoiceStyle.List, IsVisible = visible, Value = value, RequiredMessage = L10n.T("Pick a compound.") });
                foreach (var p in polymers) f.AddOption(p, p);
                return f;
            }
            bool cuts() => mode.Value == "cuts";
            bool copoly() => mode.Value == "copolymer";
            AddList(PolymerBaseId, L10n.T("Base polymer"), cuts, polymers.FirstOrDefault());
            s.Add(new WizardNumberField { Id = PolymerMnId, Label = L10n.T("Number-average molar mass (Mn)"), Unit = UnitOfMeasure.molecularWeight, DisplayUnit = Units.molecularWeight, Value = 50000, Minimum = 1, IsVisible = cuts });
            s.Add(new WizardNumberField { Id = PolymerPdiId, Label = L10n.T("Polydispersity (Mw/Mn)"), Value = 2, Minimum = 1.0001, RangeMessage = L10n.T("The polydispersity must be greater than one."), IsVisible = cuts });
            s.Add(new WizardNumberField { Id = PolymerCutsId, Label = L10n.T("Number of cuts"), Value = 5, Minimum = 1, Maximum = 30, RangeMessage = L10n.T("The number of cuts has to be between 1 and 30."), IsVisible = cuts });
            var dist = s.Add(new WizardChoiceField { Id = PolymerDistId, Label = L10n.T("Distribution"), Style = WizardChoiceStyle.Inline, Value = "sz", IsVisible = cuts });
            dist.AddOption("sz", L10n.T("Schulz-Zimm"));
            dist.AddOption("ln", L10n.T("log-normal"));
            AddList(CopolyAId, L10n.T("Repeat unit A"), copoly, polymers.FirstOrDefault());
            AddList(CopolyBId, L10n.T("Repeat unit B"), copoly, polymers.Skip(1).FirstOrDefault() ?? polymers.FirstOrDefault());
            s.Add(new WizardNumberField { Id = CopolyMassBId, Label = L10n.T("Mass fraction of B (%)"), Value = 20, Minimum = 0.001, Maximum = 99.999, RangeMessage = L10n.T("Mass % of B must be between 0 and 100."), IsVisible = copoly });
            s.Add(new WizardNumberField { Id = CopolyMnId, Label = L10n.T("Number-average molar mass of the copolymer (Mn)"), Unit = UnitOfMeasure.molecularWeight, DisplayUnit = Units.molecularWeight, Value = 50000, Minimum = 1, IsVisible = copoly });
            var seq = s.Add(new WizardChoiceField { Id = CopolySeqId, Label = L10n.T("Sequence"), Style = WizardChoiceStyle.Inline, Value = "random", IsVisible = copoly });
            seq.AddOption("random", L10n.T("random"));
            seq.AddOption("alternating", L10n.T("alternating"));
            s.Add(new WizardInfoField
            {
                Id = PolymerInfoId,
                Content = () => polymers.Count == 0 ? L10n.T("The databanks don't have a polymer (a compound whose formula ends in n). Add one with the Compound Creator first.")
                    : copoly() ? L10n.T("The copolymer needs a PC-SAFT property package in the simulation; Finish gives it the composition and the sequence.") : "",
                IsWarning = polymers.Count == 0,
            });
            s.Validate = () =>
            {
                if (polymers.Count == 0) return L10n.T("The databanks don't have a polymer (a compound whose formula ends in n). Add one with the Compound Creator first.");
                if (copoly())
                {
                    if (Wizard.Choice(CopolyAId) == Wizard.Choice(CopolyBId)) return L10n.T("Choose two different repeat units.");
                    if (Flowsheet != null && !Flowsheet.PropertyPackages.Values.Any(p => p.GetType().Name.StartsWith("PCSAFT2")))
                        return L10n.T("Add a PC-SAFT property package to the flowsheet first, then build the copolymer.");
                }
                return null;
            };
        }

        private List<string> PolymerNames()
        {
            var names = Compounds.Values.Where(c => !string.IsNullOrEmpty(c.Formula) && c.Formula.TrimEnd().EndsWith("n")).Select(c => c.Name).Distinct().OrderBy(n => n).ToList();
            return names;
        }

        // ---- review

        private void BuildReviewStep()
        {
            var s = Wizard.AddStep(L10n.T("Review"), L10n.T("The pseudocomponents the wizard made. Go back to any step to change the data or the correlations; nothing is in the simulation until Finish."));
            s.IsVisible = () => !IsProvider;
            var t = s.Add(new WizardTableField { Id = ResultTableId, CanAddRows = false });
            var su = Units;
            t.AddColumn("name", L10n.T("Name")).ReadOnly = true;
            void Col(string id, string title, UnitOfMeasure unit = UnitOfMeasure.none, string display = "", int digits = 5)
            {
                var c = t.AddColumn(id, title, WizardColumnKind.Number, unit);
                c.ReadOnly = true; c.Digits = digits;
                if (display != "") c.DisplayUnit = display;
            }
            Col("x", L10n.T("Mole fraction"));
            Col("nbp", L10n.T("NBP"), UnitOfMeasure.temperature, su.temperature);
            Col("sg", L10n.T("SG"), digits: 4);
            Col("mw", L10n.T("Molar weight"));
            Col("tc", L10n.T("Tc"), UnitOfMeasure.temperature, su.temperature);
            Col("pc", L10n.T("Pc"), UnitOfMeasure.pressure, su.pressure);
            Col("w", L10n.T("Acentric factor"), digits: 4);
            Col("v1", L10n.T("Viscosity 1"), UnitOfMeasure.cinematic_viscosity, su.cinematic_viscosity, 4);
            Col("v2", L10n.T("Viscosity 2"), UnitOfMeasure.cinematic_viscosity, su.cinematic_viscosity, 4);
            var chart = s.Add(new WizardChartField { Id = ResultChartId, Height = 240, IsVisible = () => _result != null && _result.Pseudocomponents.Count > 1 });
            chart.Content = () =>
            {
                var c = new WizardChart { XTitle = L10n.T("NBP ({0})", TUnit), YTitle = L10n.T("Mole fraction") };
                if (_result != null)
                {
                    var pcs = _result.Pseudocomponents;
                    c.AddSeries(L10n.T("Pseudocomponents"), pcs.Select(p => Converter.ConvertFromSI(TUnit, p.ConstantProperties.NBP.GetValueOrDefault())), pcs.Select(p => p.MoleFraction.GetValueOrDefault()), WizardSeriesStyle.LineAndPoints);
                }
                return c;
            };
            s.Add(new WizardInfoField { Id = WarningsId, IsWarning = true, Content = () => _computeError ?? string.Join(Environment.NewLine, _result?.Warnings ?? new List<string>()) });
            s.Add(new WizardInfoField { Id = QualityId, Monospace = true, LogHeight = 220, Content = () => _quality ?? "", IsVisible = () => !string.IsNullOrEmpty(_quality) });
            s.Entering = Compute;
            s.Validate = () => _computeError ?? (_result == null && _polymerCuts == null && _copolymer == null ? L10n.T("The characterization didn't make any pseudocomponent.") : null);
        }

        private string _quality;

        /// <summary>Runs the characterization with the data of the steps.</summary>
        public void Compute()
        {
            _computeError = null;
            _quality = null;
            _result = null;
            _polymerCuts = null;
            _copolymer = null;
            var t = Wizard.Table(ResultTableId);
            t.Rows.Clear();
            try
            {
                if (Start == StartPolymer) ComputePolymer();
                else
                {
                    var ch = Characterizer();
                    switch (Kind)
                    {
                        case StartBulk:
                            _result = ch.CharacterizeBulk(BulkInput());
                            _quality = ch.QualityReport(_result, ch.ToAssay(BulkInput(), AssayName()));
                            break;
                        case StartCurve:
                            _result = ch.CharacterizeCurve(CurveInput());
                            _quality = ch.QualityReport(_result, ch.ToAssay(CurveInput(), AssayName()));
                            break;
                        case StartTable:
                            var rows = TableRows(out var x);
                            _result = ch.CharacterizeTable(rows, x);
                            break;
                    }
                    if (_result != null)
                        foreach (var c in _result.Pseudocomponents)
                        {
                            var p = c.ConstantProperties;
                            t.Rows.Add(new object[] { p.Name, c.MoleFraction.GetValueOrDefault(), p.NBP.GetValueOrDefault(), p.PF_SG.GetValueOrDefault(), p.Molar_Weight,
                                p.Critical_Temperature, p.Critical_Pressure, p.Acentric_Factor, p.PF_v1.GetValueOrDefault(double.NaN), p.PF_v2.GetValueOrDefault(double.NaN) });
                        }
                    if (_result != null && _result.Pseudocomponents.Any(c => double.IsNaN(c.ConstantProperties.Critical_Temperature) || double.IsNaN(c.ConstantProperties.Critical_Pressure) || double.IsNaN(c.ConstantProperties.Acentric_Factor)))
                        _computeError = L10n.T("Invalid characterization, please try different parameters/settings and try again.");
                }
            }
            catch (Exception ex)
            {
                _computeError = L10n.T("The characterization failed: {0}", ex.Message);
            }
            t.RowsChanged();
        }

        private FluidCharacterizer Characterizer()
        {
            return new FluidCharacterizer
            {
                Flowsheet = Flowsheet, AvailableCompounds = Compounds, Methods = Methods(),
                Defined = Kind == StartTable ? null : DefinedComposition(),
                Contaminants = Contaminants(),
            };
        }

        private void ComputePolymer()
        {
            var t = Wizard.Table(ResultTableId);
            if (Wizard.Choice(PolymerModeId) == "copolymer")
            {
                var a = (ConstantProperties)Compounds[Wizard.Choice(CopolyAId)];
                var b = (ConstantProperties)Compounds[Wizard.Choice(CopolyBId)];
                _copolymer = PolymerCharacterization.BuildCopolymer(a, b, Value(CopolyMassBId) / 100, Value(CopolyMnId), Wizard.Choice(CopolySeqId) == "alternating", ref _copolymerComposition);
                t.Rows.Add(new object[] { _copolymer.Name, 1.0, double.NaN, double.NaN, _copolymer.Molar_Weight, _copolymer.Critical_Temperature, _copolymer.Critical_Pressure, _copolymer.Acentric_Factor, double.NaN, double.NaN });
                return;
            }
            var basecp = (ConstantProperties)Compounds[Wizard.Choice(PolymerBaseId)];
            var dist = Wizard.Choice(PolymerDistId) == "ln" ? PolymerDistribution.LogNormal : PolymerDistribution.SchulzZimm;
            _polymerCuts = PolymerCharacterization.BuildCuts(basecp, Value(PolymerMnId), Value(PolymerPdiId), (int)Math.Round(Value(PolymerCutsId)), dist, ref _polymerZ);
            double m1 = 0, m2 = 0;
            for (int i = 0; i < _polymerCuts.Count; i++)
            {
                var c = _polymerCuts[i];
                m1 += _polymerZ[i] * c.Molar_Weight;
                m2 += _polymerZ[i] * c.Molar_Weight * c.Molar_Weight;
                t.Rows.Add(new object[] { c.Name, _polymerZ[i], double.NaN, double.NaN, c.Molar_Weight, c.Critical_Temperature, c.Critical_Pressure, c.Acentric_Factor, double.NaN, double.NaN });
            }
            _quality = L10n.T("{0} cuts  |  Mn = {1:N0}, Mw = {2:N0} g/mol (target Mw = {3:N0}){4}", _polymerCuts.Count, m1, m2 / m1, Value(PolymerMnId) * Value(PolymerPdiId), "");
        }

        // ---- use the result

        private void BuildUseStep()
        {
            var s = Wizard.AddStep(L10n.T("Use the Result"), L10n.T("Pick what Finish does with the pseudocomponents."));
            s.IsVisible = () => !IsProvider;
            var su = Units;
            s.Add(new WizardCheckField { Id = AddCompoundsId, Label = L10n.T("Add the pseudocomponents to the simulation"), Value = Flowsheet != null, IsVisible = () => Flowsheet != null });
            s.Add(new WizardCheckField { Id = AddStreamId, Label = L10n.T("Add a material stream with the fluid"), Value = Flowsheet != null, IsVisible = () => Flowsheet != null && Wizard.Checked(AddCompoundsId) && !(Start == StartPolymer && Wizard.Choice(PolymerModeId) == "copolymer") });
            bool stream() => Flowsheet != null && Wizard.Checked(AddCompoundsId) && Wizard.Checked(AddStreamId) && !(Start == StartPolymer && Wizard.Choice(PolymerModeId) == "copolymer");
            s.Add(new WizardTextField { Id = StreamNameId, Label = L10n.T("Stream name"), Value = "OIL-1", IsVisible = stream, RequiredMessage = L10n.T("Give the name of the stream.") });
            s.Add(new WizardNumberField { Id = StreamTId, Label = L10n.T("Temperature"), Unit = UnitOfMeasure.temperature, DisplayUnit = su.temperature, Value = 298.15, IsVisible = stream });
            s.Add(new WizardNumberField { Id = StreamPId, Label = L10n.T("Pressure"), Unit = UnitOfMeasure.pressure, DisplayUnit = su.pressure, Value = 101325, IsVisible = stream });
            s.Add(new WizardNumberField { Id = StreamFlowId, Label = L10n.T("Mass flow"), Unit = UnitOfMeasure.massflow, DisplayUnit = su.massflow, Value = 1, Minimum = 0, IsVisible = stream });
            bool petroleum() => Kind == StartBulk || Kind == StartCurve;
            s.Add(new WizardCheckField { Id = SaveAssayId, Label = L10n.T("Save the assay in the simulation"), Value = Flowsheet != null && Start != StartAssay, IsVisible = () => Flowsheet != null && petroleum() });
            s.Add(new WizardTextField { Id = AssayNameId, Label = L10n.T("Assay name"), Value = "ASSAY-1", IsVisible = () => petroleum() && (Wizard.Checked(SaveAssayId) || Wizard.Checked(ExportAssayId)) });
            s.Add(new WizardCheckField { Id = ExportAssayId, Label = L10n.T("Save the assay to a file"), IsVisible = petroleum });
            var af = s.Add(new WizardFileField { Id = ExportAssayFileId, Label = L10n.T("Assay file"), FilterName = L10n.T("Petroleum Assay"), Save = true, IsVisible = () => petroleum() && Wizard.Checked(ExportAssayId) });
            af.Patterns.Add("*.dwasf");
            s.Add(new WizardCheckField { Id = ExportDatabaseId, Label = L10n.T("Add the pseudocomponents to a compound database (XML)"), IsVisible = () => IsPetroleum });
            var db = s.Add(new WizardFileField { Id = DatabaseFileId, Label = L10n.T("Database file"), FilterName = L10n.T("Compound Database"), Save = true, IsVisible = () => IsPetroleum && Wizard.Checked(ExportDatabaseId) });
            db.Patterns.Add("*.xml");
            s.Validate = () =>
            {
                if (stream() && string.IsNullOrWhiteSpace(Wizard.Text(StreamNameId))) return L10n.T("Give the name of the stream.");
                if (stream() && Flowsheet.GetFlowsheetSimulationObject(Wizard.Text(StreamNameId).Trim()) != null) return L10n.T("The simulation already has an object named {0}.", Wizard.Text(StreamNameId).Trim());
                if (petroleum() && Wizard.Checked(ExportAssayId) && string.IsNullOrWhiteSpace(Wizard.Text(ExportAssayFileId))) return L10n.T("Pick the assay file.");
                if (IsPetroleum && Wizard.Checked(ExportDatabaseId) && string.IsNullOrWhiteSpace(Wizard.Text(DatabaseFileId))) return L10n.T("Pick the database file.");
                var any = Wizard.Checked(AddCompoundsId) && Flowsheet != null || petroleum() && (Wizard.Checked(SaveAssayId) && Flowsheet != null || Wizard.Checked(ExportAssayId)) || IsPetroleum && Wizard.Checked(ExportDatabaseId);
                if (!any) return L10n.T("Pick at least one thing for Finish to do with the pseudocomponents.");
                return null;
            };
        }

        private string AssayName()
        {
            var n = (Wizard.Text(AssayNameId) ?? "").Trim();
            return n == "" ? "ASSAY-1" : n;
        }

        // ---------------------------------------------------------------------
        // Finish
        // ---------------------------------------------------------------------

        private string Finish()
        {
            Report.Clear();
            try
            {
                var provider = Provider;
                if (provider != null)
                {
                    Report.AddRange(provider.Finish(Wizard, Flowsheet));
                    _kept = true;
                    return null;
                }
                if (_result == null && _polymerCuts == null && _copolymer == null) Compute();
                if (_computeError != null) return _computeError;

                if (Start == StartPolymer) FinishPolymer();
                else FinishPetroleum();
            }
            catch (Exception ex)
            {
                return L10n.T("Finish couldn't complete: {0}", ex.Message);
            }
            _kept = true;
            return null;
        }

        private void FinishPetroleum()
        {
            var add = Flowsheet != null && Wizard.Checked(AddCompoundsId);
            if (add)
            {
                Flowsheet.RegisterSnapshot(SnapshotType.Compounds);
                var stream = Wizard.Checked(AddStreamId) ? Wizard.Text(StreamNameId) : null;
                Stream = FluidCharacterizer.AddToFlowsheet(Flowsheet, _result, stream, Value(StreamTId), Value(StreamPId), Value(StreamFlowId));
                Report.Add(L10n.N("{0} pseudocomponent is in the simulation.", "{0} pseudocomponents are in the simulation.", _result.Pseudocomponents.Count, _result.Pseudocomponents.Count));
                if (_result.DefinedMoleFractions.Count > 0)
                    Report.Add(L10n.T("The light ends are in the simulation: {0}.", string.Join(", ", _result.DefinedMoleFractions.Keys)));
                if (Stream != null) Report.Add(L10n.T("The stream {0} carries the fluid.", Stream.GraphicObject?.Tag ?? Wizard.Text(StreamNameId)));
            }
            var ch = Characterizer();
            Assay assay = null;
            if (Kind == StartBulk) assay = ch.ToAssay(BulkInput(), AssayName());
            else if (Kind == StartCurve) assay = ch.ToAssay(CurveInput(false), AssayName());
            if (assay != null && Flowsheet != null && Wizard.Checked(SaveAssayId))
            {
                Assays()[Guid.NewGuid().ToString()] = assay;
                Report.Add(L10n.T("The assay {0} is saved in the simulation.", assay.Name));
            }
            if (assay != null && Wizard.Checked(ExportAssayId))
            {
                var path = Wizard.Text(ExportAssayFileId);
                WriteAssayFile(assay, path);
                Report.Add(L10n.T("The assay was saved to {0}.", path));
            }
            if (Wizard.Checked(ExportDatabaseId))
            {
                var path = Wizard.Text(DatabaseFileId);
                using (var ms = new MemoryStream())
                {
                    if (File.Exists(path)) using (var fs = File.OpenRead(path)) fs.CopyTo(ms);
                    ms.Position = 0;
                    DWSIM.Thermodynamics.Databases.UserDB.AddCompounds(_result.Pseudocomponents.Select(c => c.ConstantProperties).ToArray(), ms, true);
                    File.WriteAllBytes(path, ms.ToArray());
                }
                Report.Add(L10n.T("The pseudocomponents were added to the database {0}.", path));
            }
        }

        private void FinishPolymer()
        {
            if (Flowsheet == null || !Wizard.Checked(AddCompoundsId)) return;
            Flowsheet.RegisterSnapshot(SnapshotType.Compounds);
            if (_copolymer != null)
            {
                _copolymer.ID = PolymerCharacterization.NewCompoundID(Flowsheet.SelectedCompounds.Values);
                FluidCharacterizer.AddCompound(Flowsheet, _copolymer);
                var n = PolymerCharacterization.RegisterCopolymer(Flowsheet, _copolymer, _copolymerComposition, Wizard.Choice(CopolySeqId) == "alternating");
                Report.Add(L10n.T("Copolymer '{0}' added ({1:F0}% B, Mn={2:N0}).", _copolymer.Name, Value(CopolyMassBId), Value(CopolyMnId)));
                Report.Add(L10n.N("{0} PC-SAFT property package reads its segments.", "{0} PC-SAFT property packages read its segments.", n, n));
                return;
            }
            foreach (var c in _polymerCuts)
            {
                if (!Flowsheet.SelectedCompounds.ContainsKey(c.Name)) c.ID = PolymerCharacterization.NewCompoundID(Flowsheet.SelectedCompounds.Values);
                FluidCharacterizer.AddCompound(Flowsheet, c);
            }
            Report.Add(L10n.T("{0} cut(s) added to the simulation.", _polymerCuts.Count));
            if (Wizard.Checked(AddStreamId))
            {
                var result = new CharacterizationResult();
                for (int i = 0; i < _polymerCuts.Count; i++)
                    result.Pseudocomponents.Add(new Compound(_polymerCuts[i].Name, "") { ConstantProperties = _polymerCuts[i], MoleFraction = _polymerZ[i] });
                Stream = FluidCharacterizer.AddToFlowsheet(Flowsheet, result, Wizard.Text(StreamNameId), Value(StreamTId), Value(StreamPId), Value(StreamFlowId));
                if (Stream != null) Report.Add(L10n.T("The stream {0} carries the fluid.", Stream.GraphicObject?.Tag ?? Wizard.Text(StreamNameId)));
            }
        }
    }
}
