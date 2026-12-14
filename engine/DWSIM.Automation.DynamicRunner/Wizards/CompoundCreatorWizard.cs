//    The Compound Creator wizard, written once for both interfaces.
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
using DWSIM.Automation.DynamicRunner.CompoundCreator;
using DWSIM.Interfaces;
using DWSIM.Interfaces.Enums;
using DWSIM.Localization;
using DWSIM.SharedClasses.SystemsOfUnits;
using DWSIM.Thermodynamics.BaseClasses;
using DWSIM.Thermodynamics.CompoundEditing;
using DWSIM.Thermodynamics.Utilities.Biomass;
using DWSIM.Thermodynamics.Utilities.BlackOil;
using Newtonsoft.Json;

namespace DWSIM.Automation.DynamicRunner.Wizards
{
    /// <summary>
    /// The Compound Creator: one wizard for every compound that the user makes, from its structure, from the
    /// properties that the user knows, from a source (the local pure compound database, Cheméo, the Thermo and
    /// Chemicals libraries or a JSON file), as a copy of a databank compound, as a solid, a biomass or a black oil.
    /// The steps give the identification, the groups of the structure, the constants, the temperature-dependent
    /// properties, a review, and what Finish does with the compound. Nothing outside the wizard changes until Finish.
    /// </summary>
    public sealed class CompoundCreatorWizard
    {
        public const string StartId = "start";
        public const string OpenFileId = "open-file";
        public const string SourceId = "source";
        public const string JsonFileId = "json-file";
        public const string SearchTextId = "search-text";
        public const string SearchActionsId = "search-actions";
        public const string ResultsId = "results";
        public const string ImportActionsId = "import-actions";
        public const string ImportInfoId = "import-info";
        public const string CopyId = "copy";
        public const string NameId = "name";
        public const string CasId = "cas";
        public const string FormulaId = "formula";
        public const string CommentsId = "comments";
        public const string SmilesId = "smiles";
        public const string StructureActionsId = "structure-actions";
        public const string StructureInfoId = "structure-info";
        public const string GroupTableId = "group-table";
        public const string UsedOnlyId = "used-only";
        public const string UnifacId = "unifac";
        public const string ModfacId = "modfac";
        public const string NistId = "nist";
        public const string JobackId = "joback";
        public const string AtomsId = "atoms";
        public const string IgnoreUnsupportedId = "ignore-unsupported";
        public const string SolidMwId = "solid-mw";
        public const string SolidDensityId = "solid-density";
        public const string SolidCpId = "solid-cp";
        public const string SolidHfId = "solid-hf";
        public const string SolidGfId = "solid-gf";
        public const string BioFormulaId = "bio-formula";
        public const string BioTypeId = "bio-type";
        public const string BioCmolsId = "bio-cmols";
        public const string BioMuId = "bio-mu";
        public const string BioKsId = "bio-ks";
        public const string BioYxsId = "bio-yxs";
        public const string BioYpsId = "bio-yps";
        public const string BioMsId = "bio-ms";
        public const string BioKdId = "bio-kd";
        public const string BioInfoId = "bio-info";
        public const string OilApiId = "oil-api";
        public const string OilGasSgId = "oil-gas-sg";
        public const string OilGorId = "oil-gor";
        public const string OilBswId = "oil-bsw";
        public const string OilVisc1Id = "oil-visc1";
        public const string OilViscT1Id = "oil-visc-t1";
        public const string OilVisc2Id = "oil-visc2";
        public const string OilViscT2Id = "oil-visc-t2";
        public const string OilLabId = "oil-lab";
        public const string OilPbId = "oil-pb";
        public const string OilResTId = "oil-res-t";
        public const string OilCalibrateId = "oil-calibrate";
        public const string OilRsMultId = "oil-rs-mult";
        public const string OilBoMultId = "oil-bo-mult";
        public const string OilPbMultId = "oil-pb-mult";
        public const string OilViscMultId = "oil-visc-mult";
        public const string OilInfoId = "oil-info";
        public const string TUnitId = "t-unit";
        public const string PUnitId = "p-unit";
        public const string TUnit2Id = "t-unit-2";
        public const string PUnit2Id = "p-unit-2";
        public const string ConstantsId = "constants";
        public const string ConstantActionsId = "constant-actions";
        public const string ConstantInfoId = "constant-info";
        public const string PropertyId = "property";
        public const string ModeId = "mode";
        public const string EstimateInfoId = "estimate-info";
        public const string EquationId = "equation";
        public const string ExpressionId = "expression";
        public const string CoefficientsId = "coefficients";
        public const string PointsId = "points";
        public const string PointsFileId = "points-file";
        public const string PointActionsId = "point-actions";
        public const string FitInfoId = "fit-info";
        public const string TDepChartId = "tdep-chart";
        public const string SummaryId = "summary";
        public const string IssuesId = "issues";
        public const string CompareId = "compare";
        public const string CompareChartId = "compare-chart";
        public const string AddToSimulationId = "add-to-simulation";
        public const string SaveJsonId = "save-json";
        public const string JsonOutId = "json-out";
        public const string SaveDatabaseId = "save-database";
        public const string DatabaseFileId = "database-file";
        public const string KeepId = "keep";
        public const string SaveStudyId = "save-study";
        public const string StudyFileId = "study-file";
        public const string ReportId = "report";

        public const string StartStructure = "structure";
        public const string StartProperties = "properties";
        public const string StartSource = "source";
        public const string StartCopy = "copy";
        public const string StartSolid = "solid";
        public const string StartBiomass = "biomass";
        public const string StartBlackOil = "blackoil";
        public const string StartOpen = "open";

        public const string SourceThermoData = "thermodata";
        public const string SourceChemeo = "chemeo";
        public const string SourceThermo = "thermo";
        public const string SourceJson = "json";

        public const string TableUnifac = "unifac";
        public const string TableModfac = "modfac";
        public const string TableNist = "nist";
        public const string TableJoback = "joback";
        public const string TableAtoms = "atoms";

        private const string ModeEstimate = "estimate";
        private const string ModeCoefficients = "coefficients";
        private const string ModeRegression = "regression";
        private const string ExpressionEquation = "expression";

        private static readonly ConditionalWeakTable<WelcomeWizard, CompoundCreatorWizard> Sessions = new ConditionalWeakTable<WelcomeWizard, CompoundCreatorWizard>();

        private CompoundCreatorCase _case = new CompoundCreatorCase();
        private string _loadedFrom;
        private string _importNote;
        private string _structureNote;
        private string _fitNote;
        private string _imported;
        private readonly Dictionary<string, object> _results = new Dictionary<string, object>();
        private readonly Dictionary<string, List<int>> _tableRows = new Dictionary<string, List<int>>();
        private bool _changed;
        private bool _kept;
        private TDepProperty _shown = TDepProperty.VaporPressure;
        private ConstantProperties _built;

        /// <summary>The compounds of the databanks, for the copy and the comparison.</summary>
        public IDictionary<string, ICompoundConstantProperties> Compounds { get; }

        /// <summary>The simulation that can take the compound, or Nothing.</summary>
        public IFlowsheet Flowsheet { get; }

        public WelcomeWizard Wizard { get; }

        /// <summary>The compound that Finish made, or Nothing.</summary>
        public ConstantProperties Result { get; private set; }

        /// <summary>The compound as the simulation holds it after Finish, or Nothing when it wasn't added.</summary>
        public ICompoundConstantProperties AddedToSimulation { get; private set; }

        /// <summary>What Finish did, one line each.</summary>
        public List<string> Report { get; } = new List<string>();

        /// <summary>The study of the wizard.</summary>
        public CompoundCreatorCase Study => _case;

        private CompoundCreatorWizard(IDictionary<string, ICompoundConstantProperties> compounds, IFlowsheet flowsheet)
        {
            Compounds = compounds;
            Flowsheet = flowsheet;
            Wizard = new WelcomeWizard { Title = L10n.T("Compound Creator"), PreferredWidth = 1060, PreferredHeight = 760 };
            Sessions.Add(Wizard, this);
            _case.cp.OriginalDB = "User";
            _case.cp.CurrentDB = "User";
        }

        public static CompoundCreatorWizard Of(WelcomeWizard wizard)
        {
            if (wizard == null) return null;
            return Sessions.TryGetValue(wizard, out var s) ? s : null;
        }

        /// <summary>
        /// Builds the wizard. <paramref name="compounds"/> are the compounds of the databanks (for a copy and for the
        /// comparison), <paramref name="flowsheet"/> the simulation that can take the compound (or Nothing),
        /// <paramref name="studyPath"/> a study to open, <paramref name="start"/> the starting point to pick (one of the
        /// Start values) and <paramref name="source"/> the source to pick when the start is a source. <paramref name="jsonPath"/>
        /// imports a compound file, as the JSON source does.
        /// </summary>
        public static CompoundCreatorWizard Create(IDictionary<string, ICompoundConstantProperties> compounds, IFlowsheet flowsheet = null,
                                                   IWizardActionHost host = null, string studyPath = null, string start = null, string source = null,
                                                   string jsonPath = null)
        {
            var s = new CompoundCreatorWizard(compounds, flowsheet);
            s.Wizard.ActionHost = host;
            s.Build();
            if (!string.IsNullOrEmpty(start)) s.Choice(StartId).Value = start;
            if (!string.IsNullOrEmpty(source)) s.Choice(SourceId).Value = source;
            if (!string.IsNullOrEmpty(studyPath))
            {
                s.Choice(StartId).Value = StartOpen;
                ((WizardFileField)s.Wizard.Field(OpenFileId)).Value = studyPath;
                s.ValidateStart();
            }
            else if (!string.IsNullOrEmpty(jsonPath))
            {
                s.Choice(StartId).Value = StartSource;
                s.Choice(SourceId).Value = SourceJson;
                s.ValidateStart();
                ((WizardFileField)s.Wizard.Field(JsonFileId)).Value = jsonPath;
                s.ImportJsonFile();
            }
            return s;
        }

        // ---------------------------------------------------------------------
        // Helpers
        // ---------------------------------------------------------------------

        private WizardChoiceField Choice(string id) => (WizardChoiceField)Wizard.Field(id);
        private WizardNumberField Number(string id) => (WizardNumberField)Wizard.Field(id);
        private WizardTextField Text(string id) => (WizardTextField)Wizard.Field(id);
        private string Start => Wizard.Choice(StartId) ?? StartStructure;
        private string Source => Wizard.Choice(SourceId) ?? SourceThermoData;
        private string TUnit => Wizard.Choice(TUnitId) ?? "K";
        private string PUnit => Wizard.Choice(PUnitId) ?? "bar";
        private bool IsMolecule => _case.Kind == CompoundKinds.Molecule;

        private static string Fmt(double v, string format = "G6") =>
            double.IsNaN(v) || double.IsInfinity(v) ? "" : v.ToString(format, CultureInfo.CurrentCulture);

        private static double Parse(string text)
        {
            text = (text ?? "").Trim();
            if (text.Length == 0) return double.NaN;
            if (double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out var v)) return v;
            if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out v)) return v;
            return double.NaN;
        }

        private void Touch() => _changed = true;

        /// <summary>The kind of compound that a starting point makes.</summary>
        private static string KindOf(string start)
        {
            switch (start)
            {
                case StartSolid: return CompoundKinds.Solid;
                case StartBiomass: return CompoundKinds.Biomass;
                case StartBlackOil: return CompoundKinds.BlackOil;
                default: return CompoundKinds.Molecule;
            }
        }

        // ---------------------------------------------------------------------
        // The steps
        // ---------------------------------------------------------------------

        private void Build()
        {
            var w = Wizard;

            // 1. the starting point
            var s1 = w.AddStep(L10n.T("Starting Point"), L10n.T("Pick what you know about the compound. The creator estimates what you don't know, and you can change every value later."));
            var start = s1.Add(new WizardChoiceField { Id = StartId, Value = StartStructure });
            start.AddOption(StartStructure, L10n.T("From the Structure"), L10n.T("Type the SMILES of the molecule or count its groups. The creator estimates the constants and the properties from the groups."), "molecule");
            start.AddOption(StartProperties, L10n.T("From Known Properties"), L10n.T("Type the molar weight, the boiling point, the critical point and whatever else you know. The rest is estimated."), "file");
            start.AddOption(StartSource, L10n.T("Import from a Source"), L10n.T("Search the local pure compound database, Cheméo or the Thermo and Chemicals libraries, or read a compound from a JSON file."), "import");
            start.AddOption(StartCopy, L10n.T("Copy a Databank Compound"), L10n.T("Start from a compound of the databanks and change what you need, for example its name or one of its equations."), "examples");
            start.AddOption(StartSolid, L10n.T("A Solid"), L10n.T("A salt, a mineral or a catalyst that stays solid at any process temperature."), "solid");
            start.AddOption(StartBiomass, L10n.T("A Biomass"), L10n.T("A biomass of a given elemental formula, for bioreactors and fermentations."), "leaf");
            start.AddOption(StartBlackOil, L10n.T("A Black Oil"), L10n.T("An oil described by its API gravity, its gas-oil ratio and its water cut, for the Black Oil property package."), "drop");
            start.AddOption(StartOpen, L10n.T("Open a Saved Study"), L10n.T("Continue a compound that you saved as a Compound Creator study."), "open-sim");
            var open = s1.Add(new WizardFileField { Id = OpenFileId, Label = L10n.T("Study file"), FilterName = L10n.T("Compound Creator Study"), RequiredMessage = L10n.T("Pick the file of the study.") });
            open.Patterns.AddRange(new[] { "*.dwcsd2", "*.dwcsd" });
            open.IsVisible = () => Start == StartOpen;
            s1.Validate = ValidateStart;

            // 2. the source
            var s2 = w.AddStep(L10n.T("Source"), L10n.T("Search a source and import the compound. The steps that follow show what the source gave, and the creator estimates what it didn't."));
            s2.IsVisible = () => Start == StartSource || Start == StartCopy;
            var source = s2.Add(new WizardChoiceField { Id = SourceId, Label = L10n.T("Source"), Style = WizardChoiceStyle.List, Value = SourceThermoData, IsVisible = () => Start == StartSource });
            source.AddOption(SourceThermoData, L10n.T("Local pure compound database (ThermoData)"));
            source.AddOption(SourceChemeo, L10n.T("Cheméo (online)"));
            source.AddOption(SourceThermo, L10n.T("Thermo and Chemicals libraries (Python)"));
            source.AddOption(SourceJson, L10n.T("JSON file"));
            source.Changed = () => { _results.Clear(); var p = Wizard.Pick(ResultsId); p.Items.Clear(); p.Selected.Clear(); p.ItemsChanged(); };
            var json = s2.Add(new WizardFileField { Id = JsonFileId, Label = L10n.T("Compound file"), FilterName = L10n.T("JSON File") });
            json.Patterns.Add("*.json");
            json.IsVisible = () => Start == StartSource && Source == SourceJson;
            json.Changed = () => ImportJsonFile();
            s2.Add(new WizardTextField
            {
                Id = SearchTextId,
                Label = L10n.T("Name, CAS number or formula"),
                Placeholder = L10n.T("For example: limonene"),
                IsVisible = () => Start == StartSource && Source != SourceJson,
            });
            var searchActions = s2.Add(new WizardActionField { Id = SearchActionsId, IsVisible = () => Start == StartSource && Source != SourceJson });
            var search = searchActions.AddAction(L10n.T("Search"), "", SearchAsync);
            search.IsLong = true;
            search.CanCancel = true;
            search.IsEnabled = () => !string.IsNullOrWhiteSpace(Wizard.Text(SearchTextId));
            var download = searchActions.AddAction(L10n.T("Download the Database"), "", DownloadAsync);
            download.IsLong = true;
            download.CanCancel = true;
            download.IsEnabled = () => Source == SourceThermoData && !PureCompoundImporter.DatabaseInstalled;
            var results = s2.Add(new WizardPickField
            {
                Id = ResultsId,
                Label = L10n.T("Results"),
                MultiSelect = false,
                TitleHeader = L10n.T("Name"),
                VisibleRows = 7,
                IsVisible = () => Start == StartSource && Source != SourceJson,
            });
            results.Columns.Add(L10n.T("Identifier"));
            results.Weights.AddRange(new[] { 2.4, 1.0 });
            var importActions = s2.Add(new WizardActionField { Id = ImportActionsId, IsVisible = () => Start == StartSource && Source != SourceJson });
            var import = importActions.AddAction(L10n.T("Import the Selected Compound"), "", ImportSelectedAsync);
            import.IsLong = true;
            import.CanCancel = true;
            import.IsEnabled = () => Wizard.Pick(ResultsId)?.Value != null;
            var copy = s2.Add(new WizardPickField
            {
                Id = CopyId,
                Label = L10n.T("Compound to copy"),
                MultiSelect = false,
                TitleHeader = L10n.T("Name"),
                SearchPlaceholder = L10n.T("Search the compounds"),
                VisibleRows = 9,
                IsVisible = () => Start == StartCopy,
            });
            copy.Columns.AddRange(new[] { L10n.T("CAS Number"), L10n.T("Formula"), L10n.T("Database") });
            copy.Weights.AddRange(new[] { 2.4, 1.2, 1.2, 1.0 });
            FillCompoundPick(copy);
            copy.Changed = CopyDatabankCompound;
            s2.Add(new WizardInfoField { Id = ImportInfoId, Content = () => _importNote ?? "", IsVisible = () => !string.IsNullOrEmpty(_importNote) });
            s2.Validate = () => _imported == null
                ? (Start == StartCopy ? L10n.T("Pick the compound to copy.") : L10n.T("Import a compound before you go on."))
                : null;

            // 3. the identification
            var s3 = w.AddStep(L10n.T("Identification"), L10n.T("Name the compound. The name is how the simulation and the property packages know it, so it has to differ from the names of the databank compounds."));
            s3.Add(new WizardTextField { Id = NameId, Label = L10n.T("Name"), RequiredMessage = L10n.T("Type the name of the compound."), Changed = () => { _case.cp.Name = Wizard.Text(NameId)?.Trim() ?? ""; Touch(); } });
            s3.Add(new WizardTextField { Id = CasId, Label = L10n.T("CAS number"), Placeholder = L10n.T("Optional"), IsVisible = () => IsMolecule || _case.Kind == CompoundKinds.Solid, Changed = () => { _case.cp.CAS_Number = Wizard.Text(CasId)?.Trim() ?? ""; Touch(); } });
            s3.Add(new WizardTextField
            {
                Id = FormulaId,
                Label = L10n.T("Formula"),
                Help = L10n.T("When the compound has groups, the creator writes the formula from them."),
                IsVisible = () => IsMolecule || _case.Kind == CompoundKinds.Solid,
                Changed = () => { _case.cp.Formula = Wizard.Text(FormulaId)?.Trim() ?? ""; Touch(); },
            });
            s3.Add(new WizardTextField { Id = CommentsId, Label = L10n.T("Comments"), Multiline = true, Placeholder = L10n.T("Optional"), Changed = () => { _case.cp.Comments = Wizard.Text(CommentsId) ?? ""; Touch(); } });
            s3.Entering = () =>
            {
                Text(NameId).Value = _case.cp.Name ?? "";
                Text(CasId).Value = _case.cp.CAS_Number ?? "";
                Text(FormulaId).Value = _case.cp.Formula ?? "";
                Text(CommentsId).Value = _case.cp.Comments ?? "";
            };
            s3.Validate = ValidateName;

            // 4. the structure
            var s4 = w.AddStep(L10n.T("Structure"), L10n.T("The groups of the molecule give the estimates of the constants and the UNIFAC parameters. Type the SMILES and find its groups, or count the groups in the tables."));
            s4.IsVisible = () => IsMolecule;
            s4.Add(new WizardTextField
            {
                Id = SmilesId,
                Label = L10n.T("SMILES"),
                Placeholder = L10n.T("For example: CCO for ethanol"),
                Changed = () => { _case.cp.SMILES = Wizard.Text(SmilesId)?.Trim() ?? ""; Touch(); },
            });
            var structureActions = s4.Add(new WizardActionField { Id = StructureActionsId });
            structureActions.AddAction(L10n.T("Find the Groups in the SMILES"), "", ctx => { FindGroups(); return Task.CompletedTask; })
                .IsEnabled = () => !string.IsNullOrWhiteSpace(Wizard.Text(SmilesId));
            var ddb = structureActions.AddAction(L10n.T("Get the Groups from the DDB"), "", DdbAsync);
            ddb.IsLong = true;
            ddb.CanCancel = true;
            ddb.IsEnabled = () => !string.IsNullOrWhiteSpace(_case.cp.CAS_Number);
            s4.Add(new WizardInfoField { Id = StructureInfoId, Content = StructureText });
            var table = s4.Add(new WizardChoiceField { Id = GroupTableId, Label = L10n.T("Groups"), Style = WizardChoiceStyle.List, Value = TableUnifac });
            table.AddOption(TableUnifac, L10n.T("UNIFAC"));
            table.AddOption(TableModfac, L10n.T("Modified UNIFAC (Dortmund)"));
            table.AddOption(TableNist, L10n.T("Modified UNIFAC (NIST)"));
            table.AddOption(TableJoback, L10n.T("Joback"));
            table.AddOption(TableAtoms, L10n.T("Atoms outside the groups"));
            var usedOnly = s4.Add(new WizardCheckField { Id = UsedOnlyId, Label = L10n.T("Show only the groups of the molecule") });
            usedOnly.Changed = FillGroupTables;
            AddGroupTable(s4, UnifacId, TableUnifac);
            AddGroupTable(s4, ModfacId, TableModfac);
            AddGroupTable(s4, NistId, TableNist);
            AddGroupTable(s4, JobackId, TableJoback);
            AddGroupTable(s4, AtomsId, TableAtoms);
            s4.Add(new WizardCheckField
            {
                Id = IgnoreUnsupportedId,
                Label = L10n.T("Estimate the constants even when the Joback method doesn't cover every atom"),
                Help = L10n.T("Joback has groups for C, H, O, N, S and the halogens. With other atoms, the estimates leave them out."),
                Changed = () => { _case.IgnoreUnsupportedGroups = Wizard.Checked(IgnoreUnsupportedId); Touch(); },
            });
            s4.Entering = () =>
            {
                Text(SmilesId).Value = _case.cp.SMILES ?? "";
                ((WizardCheckField)Wizard.Field(IgnoreUnsupportedId)).Value = _case.IgnoreUnsupportedGroups;
                FillGroupTables();
            };

            // 5. the kinds of compound that the creator builds from their own data
            AddSolidStep();
            AddBiomassStep();
            AddBlackOilStep();

            // 6. the constants
            var s6 = w.AddStep(L10n.T("Constants"), L10n.T("Tick Estimate to let the creator estimate a value, or type the value you know. A value that you type is kept, and the estimates that depend on it use it."));
            s6.IsVisible = () => IsMolecule;
            AddUnitChoices(s6, TUnitId, PUnitId);
            var constants = s6.Add(new WizardTableField { Id = ConstantsId, CanAddRows = false });
            constants.AddColumn("estimate", L10n.T("Estimate"), WizardColumnKind.Check).Weight = 0.55;
            constants.AddColumn("property", L10n.T("Property"), WizardColumnKind.Text).ReadOnly = true;
            constants.Columns[1].Weight = 2.0;
            constants.AddColumn("value", L10n.T("Value"), WizardColumnKind.Text).Weight = 1.1;
            constants.AddColumn("unit", L10n.T("Unit"), WizardColumnKind.Text).ReadOnly = true;
            constants.Columns[3].Weight = 0.8;
            constants.AddColumn("origin", L10n.T("Origin"), WizardColumnKind.Text).ReadOnly = true;
            constants.Columns[4].Weight = 1.1;
            constants.CellReadOnly = (r, c) => c == 0 && (r >= ConstantRows.Count || ConstantRows[r].Calc == null);
            constants.CellChanged = ConstantChanged;
            var constantActions = s6.Add(new WizardActionField { Id = ConstantActionsId });
            constantActions.AddAction(L10n.T("Estimate Every Value Again"), "", ctx => { EstimateAll(); return Task.CompletedTask; });
            s6.Add(new WizardInfoField { Id = ConstantInfoId, Content = ConstantNote });
            s6.Entering = () => { Estimate(); FillConstants(); };
            s6.Validate = () =>
            {
                if (!(_case.cp.Molar_Weight > 0)) return L10n.T("The compound needs a molar weight: give it groups, or type it.");
                return null;
            };

            // 7. the temperature-dependent properties
            var s7 = w.AddStep(L10n.T("Temperature-Dependent Properties"), L10n.T("For each property, let the engine estimate it, type the coefficients of an equation, or fit an equation to measured points."));
            s7.IsVisible = () => IsMolecule;
            AddUnitChoices(s7, TUnit2Id, PUnit2Id);
            var prop = s7.Add(new WizardChoiceField { Id = PropertyId, Label = L10n.T("Property"), Style = WizardChoiceStyle.List, Value = ((int)TDepProperty.VaporPressure).ToString(CultureInfo.InvariantCulture) });
            foreach (TDepProperty p in Enum.GetValues(typeof(TDepProperty)).Cast<TDepProperty>().OrderBy(PropertyOrder))
                prop.AddOption(((int)p).ToString(CultureInfo.InvariantCulture), CompoundBuilder.PropertyName(p));
            prop.Changed = () => ShowProperty(CurrentProperty);
            var mode = s7.Add(new WizardChoiceField { Id = ModeId, Label = L10n.T("Source of the values"), Style = WizardChoiceStyle.Inline, Value = ModeEstimate });
            mode.AddOption(ModeEstimate, L10n.T("Estimate"));
            mode.AddOption(ModeCoefficients, L10n.T("Type the coefficients"));
            mode.AddOption(ModeRegression, L10n.T("Fit to points"));
            mode.Changed = ModeChanged;
            s7.Add(new WizardInfoField { Id = EstimateInfoId, Content = EstimateText, IsVisible = () => Wizard.Choice(ModeId) == ModeEstimate });
            var eq = s7.Add(new WizardChoiceField { Id = EquationId, Label = L10n.T("Equation"), Style = WizardChoiceStyle.List, IsVisible = () => Wizard.Choice(ModeId) == ModeCoefficients });
            foreach (var info in CompoundEquationCatalog.All().Where(i => !i.IsNotDefined && !i.IsExpression))
                eq.AddOption(info.Id, info.ListText);
            eq.AddOption(ExpressionEquation, L10n.T("An expression of T that you write"));
            eq.Changed = EquationChanged;
            s7.Add(new WizardTextField
            {
                Id = ExpressionId,
                Label = L10n.T("Expression"),
                Help = L10n.T("Write the property as a function of T in K, with A to E as the coefficients, for example A + B*T. The result is in the units of the equations of a User compound."),
                IsVisible = () => Wizard.Choice(ModeId) == ModeCoefficients && Wizard.Choice(EquationId) == ExpressionEquation,
                Changed = EquationChanged,
            });
            var coeffs = s7.Add(new WizardTableField { Id = CoefficientsId, Label = L10n.T("Coefficients"), CanAddRows = false, IsVisible = () => Wizard.Choice(ModeId) == ModeCoefficients });
            foreach (var l in new[] { "A", "B", "C", "D", "E" }) coeffs.AddColumn(l, l, WizardColumnKind.Number);
            coeffs.CellChanged = (r, c) => CoefficientsChanged();
            var points = s7.Add(new WizardTableField { Id = PointsId, Label = L10n.T("Measured points"), CanPaste = true, IsVisible = () => Wizard.Choice(ModeId) == ModeRegression });
            points.CellChanged = (r, c) => PointsChanged();
            var pointsFile = s7.Add(new WizardFileField { Id = PointsFileId, Label = L10n.T("Import the points from a file"), FilterName = L10n.T("Spreadsheet or text file"), IsVisible = () => Wizard.Choice(ModeId) == ModeRegression });
            pointsFile.Patterns.AddRange(DWSIM.SharedClasses.DataRegression.Files.DataImport.FilePatterns);
            pointsFile.Changed = ImportPoints;
            var pointActions = s7.Add(new WizardActionField { Id = PointActionsId, IsVisible = () => Wizard.Choice(ModeId) == ModeRegression });
            pointActions.AddAction(L10n.T("Fit the Equation"), "", ctx => { FitShown(); return Task.CompletedTask; })
                .IsEnabled = () => _case.Data(_shown).Count >= CompoundBuilder.MinimumPoints(_shown);
            pointActions.AddAction(L10n.T("Clear the Points"), "", ctx => { _case.Data(_shown).Clear(); FillPoints(); Touch(); return Task.CompletedTask; })
                .IsEnabled = () => _case.Data(_shown).Count > 0;
            s7.Add(new WizardInfoField { Id = FitInfoId, Content = () => _fitNote ?? "", IsVisible = () => Wizard.Choice(ModeId) == ModeRegression && !string.IsNullOrEmpty(_fitNote) });
            s7.Add(new WizardChartField { Id = TDepChartId, Height = 280, Content = PropertyChart });
            s7.Entering = () => { Estimate(); ShowProperty(CurrentProperty); };
            s7.Validate = ValidateTDep;

            // 8. the review
            var s8 = w.AddStep(L10n.T("Review"), L10n.T("Check the compound before you use it. The list shows what the creator found odd, but it doesn't stop you from going on."));
            s8.Add(new WizardInfoField { Id = SummaryId, Content = SummaryText, Monospace = true });
            var issues = s8.Add(new WizardTableField { Id = IssuesId, Label = L10n.T("Checks"), CanAddRows = false });
            issues.AddColumn("severity", "", WizardColumnKind.Severity).Weight = 0.25;
            var msg = issues.AddColumn("message", L10n.T("Message"), WizardColumnKind.Text);
            msg.ReadOnly = true;
            msg.Wrap = true;
            msg.Weight = 4.0;
            var compare = s8.Add(new WizardPickField
            {
                Id = CompareId,
                Label = L10n.T("Compare with a databank compound"),
                MultiSelect = false,
                TitleHeader = L10n.T("Name"),
                SearchPlaceholder = L10n.T("Search the compounds"),
                VisibleRows = 5,
                IsVisible = () => IsMolecule,
            });
            compare.Columns.AddRange(new[] { L10n.T("CAS Number"), L10n.T("Formula"), L10n.T("Database") });
            compare.Weights.AddRange(new[] { 2.4, 1.2, 1.2, 1.0 });
            FillCompoundPick(compare);
            s8.Add(new WizardChartField { Id = CompareChartId, Height = 260, Content = CompareChart, IsVisible = () => IsMolecule });
            s8.Entering = EnterReview;

            // 9. what to do with the compound
            var s9 = w.AddStep(L10n.T("Use the Compound"), L10n.T("Pick what Finish does with the compound."));
            s9.Add(new WizardCheckField
            {
                Id = AddToSimulationId,
                Label = L10n.T("Add the compound to the simulation"),
                Help = L10n.T("The compound goes to the compounds of the simulation and to every material stream. If the simulation has a compound with that name, its values are replaced."),
                Value = flowsheetAvailable(),
                IsVisible = flowsheetAvailable,
            });
            s9.Add(new WizardCheckField { Id = SaveJsonId, Label = L10n.T("Save the compound as a JSON file"), Help = L10n.T("Any simulation can load the file in the compound settings.") });
            var jsonOut = s9.Add(new WizardFileField { Id = JsonOutId, Label = L10n.T("Compound file"), FilterName = L10n.T("JSON File"), Save = true, IsVisible = () => Wizard.Checked(SaveJsonId) });
            jsonOut.Patterns.Add("*.json");
            s9.Add(new WizardCheckField { Id = SaveDatabaseId, Label = L10n.T("Add the compound to a user database (XML)"), Help = L10n.T("A compound of the same name in the file is replaced."), IsVisible = () => IsMolecule || _case.Kind == CompoundKinds.Solid });
            var db = s9.Add(new WizardFileField { Id = DatabaseFileId, Label = L10n.T("Database file"), FilterName = L10n.T("XML File"), Save = true, IsVisible = () => Wizard.Checked(SaveDatabaseId) && (IsMolecule || _case.Kind == CompoundKinds.Solid) });
            db.Patterns.Add("*.xml");
            s9.Add(new WizardCheckField
            {
                Id = KeepId,
                Label = L10n.T("Keep the compound for the next sessions"),
                Help = L10n.T("DWSIM loads the compound with the databanks every time it starts, so you can pick it in any new simulation."),
            });
            s9.Add(new WizardCheckField { Id = SaveStudyId, Label = L10n.T("Save the study"), Help = L10n.T("The study keeps the groups, the points and the choices of the creator, so you can open it again and change the compound.") });
            var study = s9.Add(new WizardFileField { Id = StudyFileId, Label = L10n.T("Study file"), FilterName = L10n.T("Compound Creator Study"), Save = true, IsVisible = () => Wizard.Checked(SaveStudyId) });
            study.Patterns.Add("*.dwcsd2");
            s9.Entering = EnterUse;
            s9.Validate = () =>
            {
                if (Wizard.Checked(SaveJsonId) && string.IsNullOrWhiteSpace(Wizard.Text(JsonOutId))) return L10n.T("Pick the file of the compound.");
                if (Wizard.Checked(SaveDatabaseId) && db.Visible() && string.IsNullOrWhiteSpace(Wizard.Text(DatabaseFileId))) return L10n.T("Pick the database file.");
                if (Wizard.Checked(SaveStudyId) && string.IsNullOrWhiteSpace(Wizard.Text(StudyFileId))) return L10n.T("Pick the file of the study.");
                if (!Wizard.Checked(AddToSimulationId) && !Wizard.Checked(SaveJsonId) && !Wizard.Checked(SaveDatabaseId) && !Wizard.Checked(KeepId) && !Wizard.Checked(SaveStudyId))
                    return L10n.T("Pick at least one thing for Finish to do with the compound.");
                return null;
            };

            var done = w.AddResultStep(L10n.T("Done"), L10n.T("Finish did the following:"));
            done.Add(new WizardInfoField { Id = ReportId, Content = () => string.Join(Environment.NewLine, Report) });

            w.Finishing = Finish;
            w.ConfirmClose = () => _changed && !_kept
                ? L10n.T("Close the Compound Creator without keeping the compound? It isn't saved anywhere yet.")
                : null;

            bool flowsheetAvailable() => Flowsheet != null;
        }

        /// <summary>
        /// The temperature and pressure units of the tables and the charts. The constants and the properties each show
        /// the choices, and a change in one step changes the other.
        /// </summary>
        private void AddUnitChoices(WizardStep s, string tId, string pId)
        {
            var t = s.Add(new WizardChoiceField { Id = tId, Label = L10n.T("Temperature unit"), Style = WizardChoiceStyle.Inline, Value = "C" });
            foreach (var u in new[] { "K", "C", "F", "R" }) t.AddOption(u, u);
            t.Changed = () => UnitsChanged(t.Value, null);
            var p = s.Add(new WizardChoiceField { Id = pId, Label = L10n.T("Pressure unit"), Style = WizardChoiceStyle.Inline, Value = "bar" });
            foreach (var u in new[] { "Pa", "kPa", "bar", "atm", "MPa", "psi" }) p.AddOption(u, u);
            p.Changed = () => UnitsChanged(null, p.Value);
        }

        private void UnitsChanged(string t, string p)
        {
            if (t != null) { Choice(TUnitId).Value = t; Choice(TUnit2Id).Value = t; }
            if (p != null) { Choice(PUnitId).Value = p; Choice(PUnit2Id).Value = p; }
            FillConstants();
            ShowProperty(_shown);
        }

        private void FillCompoundPick(WizardPickField pick)
        {
            if (Compounds == null) return;
            foreach (var c in Compounds.Values.Where(c => !string.IsNullOrWhiteSpace(c.Name)).OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase))
                pick.Items.Add(new WizardPickItem { Id = c.Name, Title = c.Name, Details = new[] { c.CAS_Number ?? "", c.Formula ?? "", c.CurrentDB ?? "" }, Tag = c });
        }

        // ---------------------------------------------------------------------
        // Starting point
        // ---------------------------------------------------------------------

        private string ValidateStart()
        {
            var start = Start;
            if (start == StartOpen)
            {
                var path = Wizard.Text(OpenFileId);
                if (string.IsNullOrWhiteSpace(path)) return L10n.T("Pick the file of the study.");
                if (_loadedFrom == path) return null;
                try
                {
                    var c = CompoundStudyFile.Load(path);
                    UseStudy(c);
                    _loadedFrom = path;
                    _changed = false;
                }
                catch (Exception ex)
                {
                    return L10n.T("The study couldn't be read: {0}", ex.Message);
                }
                return null;
            }
            if (_loadedFrom != null || _case.Kind != KindOf(start))
            {
                // a new start begins from an empty study, so nothing of a study that was open stays behind
                _loadedFrom = null;
                _imported = null;
                _importNote = null;
                var c = new CompoundCreatorCase { Kind = KindOf(start) };
                c.cp.OriginalDB = "User";
                c.cp.CurrentDB = "User";
                UseStudy(c);
            }
            if (start == StartProperties && _case.cp.UNIFACGroups.Count == 0)
            {
                // the user types the values: none of them is estimated until they tick Estimate
                _case.CalcMW = _case.CalcNBP = _case.CalcTC = _case.CalcPC = false;
            }
            return null;
        }

        /// <summary>Makes a study the one of the wizard and shows its values.</summary>
        private void UseStudy(CompoundCreatorCase c)
        {
            c.Normalize();
            if (c.Kind == CompoundKinds.Molecule && string.IsNullOrEmpty(c.cp.OriginalDB)) c.cp.OriginalDB = "User";
            _case = c;
            _fitNote = null;
            _structureNote = null;
            _built = null;
            Text(NameId).Value = c.cp.Name ?? "";
            if (c.Kind == CompoundKinds.Biomass) LoadBiomass();
            if (c.Kind == CompoundKinds.BlackOil) LoadBlackOil();
            if (c.Kind == CompoundKinds.Solid) LoadSolid();
        }

        // ---------------------------------------------------------------------
        // Sources
        // ---------------------------------------------------------------------

        private async Task SearchAsync(WizardActionContext ctx)
        {
            var text = (Wizard.Text(SearchTextId) ?? "").Trim();
            var pick = Wizard.Pick(ResultsId);
            pick.Items.Clear();
            pick.Selected.Clear();
            _results.Clear();
            var source = Source;
            ctx.Progress?.Report(new WizardProgress(double.NaN, L10n.T("Searching for {0}...", text)));
            try
            {
                switch (source)
                {
                    case SourceThermoData:
                        if (!PureCompoundImporter.DatabaseInstalled)
                        {
                            _importNote = L10n.T("The local pure compound database isn't installed. Download it with the button above, or pick another source.");
                            break;
                        }
                        var found = await Task.Run(() => PureCompoundImporter.Search(text), ctx.Cancellation);
                        foreach (var cand in found)
                        {
                            var id = "td" + _results.Count.ToString(CultureInfo.InvariantCulture);
                            _results[id] = cand;
                            pick.Items.Add(new WizardPickItem { Id = id, Title = cand.Name, Details = new[] { cand.Identifier } });
                        }
                        break;
                    case SourceChemeo:
                        var ids = await DWSIM.Thermodynamics.Databases.ChemeoLink.ChemeoParser.GetCompoundIDs(text, false);
                        foreach (var r in ids ?? new List<string[]>())
                        {
                            var id = "ch" + _results.Count.ToString(CultureInfo.InvariantCulture);
                            _results[id] = r[0];
                            pick.Items.Add(new WizardPickItem { Id = id, Title = r.Length > 1 ? r[1] : r[0], Details = new[] { r[0] } });
                        }
                        break;
                    case SourceThermo:
                        var names = await Task.Run(() => new DWSIM.Thermodynamics.Databases.ChEDLThermoLink.ChEDLThermoParser().SearchCompound(text), ctx.Cancellation);
                        foreach (var n in names ?? new List<string>())
                        {
                            var id = "th" + _results.Count.ToString(CultureInfo.InvariantCulture);
                            _results[id] = n;
                            pick.Items.Add(new WizardPickItem { Id = id, Title = n, Details = new[] { "" } });
                        }
                        break;
                }
                if (pick.Items.Count == 0 && !(source == SourceThermoData && !PureCompoundImporter.DatabaseInstalled))
                    _importNote = L10n.T("The source didn't find anything for {0}. Try another name, the CAS number or another source.", text);
                else if (pick.Items.Count > 0)
                {
                    _importNote = L10n.N("The source found {0} compound. Pick it and import it.", "The source found {0} compounds. Pick one and import it.", pick.Items.Count);
                    if (pick.Items.Count == 1) pick.Value = pick.Items[0].Id;
                }
            }
            catch (OperationCanceledException)
            {
                _importNote = L10n.T("The search was cancelled.");
            }
            catch (Exception ex)
            {
                _importNote = L10n.T("The search failed: {0}", ex.Message);
            }
            pick.ItemsChanged();
        }

        private async Task DownloadAsync(WizardActionContext ctx)
        {
            try
            {
                await PureCompoundImporter.DownloadDatabaseAsync((done, total) =>
                    ctx.Progress?.Report(new WizardProgress(total > 0 ? (double)done / total : double.NaN, total > 0
                        ? L10n.T("Downloading the database: {0:N1} of {1:N1} MB", done / 1048576.0, total / 1048576.0)
                        : L10n.T("Downloading the database: {0:N1} MB", done / 1048576.0))), ctx.Cancellation);
                _importNote = L10n.T("The database is installed at {0}.", PureCompoundImporter.DatabasePath);
            }
            catch (OperationCanceledException)
            {
                _importNote = L10n.T("The download was cancelled.");
            }
            catch (Exception ex)
            {
                _importNote = L10n.T("The download failed: {0}", ex.Message);
            }
        }

        private async Task ImportSelectedAsync(WizardActionContext ctx)
        {
            var pick = Wizard.Pick(ResultsId);
            var id = pick.Value;
            if (id == null || !_results.TryGetValue(id, out var tag)) return;
            var title = pick.Item(id)?.Title ?? "";
            ctx.Progress?.Report(new WizardProgress(double.NaN, L10n.T("Importing {0}...", title)));
            try
            {
                ConstantProperties cp = null;
                string sourceName = "";
                switch (Source)
                {
                    case SourceThermoData:
                        var built = await Task.Run(() => PureCompoundImporter.Build((PureCompoundImporter.Candidate)tag), ctx.Cancellation);
                        cp = PureCompoundImporter.ToConstantProperties(built);
                        sourceName = L10n.T("ThermoData");
                        break;
                    case SourceChemeo:
                        cp = await Task.Run(() => DWSIM.Thermodynamics.Databases.ChemeoLink.ChemeoParser.GetCompoundData((string)tag), ctx.Cancellation);
                        sourceName = "Cheméo";
                        break;
                    case SourceThermo:
                        cp = await Task.Run(() => new DWSIM.Thermodynamics.Databases.ChEDLThermoLink.ChEDLThermoParser().GetCompoundData((string)tag), ctx.Cancellation);
                        sourceName = L10n.T("Thermo and Chemicals");
                        break;
                }
                if (cp == null) { _importNote = L10n.T("The source didn't return the data of {0}.", title); return; }
                UseImported(cp, sourceName);
            }
            catch (OperationCanceledException)
            {
                _importNote = L10n.T("The import was cancelled.");
            }
            catch (Exception ex)
            {
                _importNote = L10n.T("The import failed: {0}", ex.Message);
            }
        }

        private void ImportJsonFile()
        {
            var path = Wizard.Text(JsonFileId);
            if (string.IsNullOrWhiteSpace(path)) return;
            try
            {
                var cp = JsonConvert.DeserializeObject<ConstantProperties>(File.ReadAllText(path));
                if (cp == null) throw new InvalidDataException(L10n.T("The file doesn't contain a compound."));
                UseImported(cp, Path.GetFileName(path));
            }
            catch (Exception ex)
            {
                _imported = null;
                _importNote = L10n.T("The file couldn't be read: {0}", ex.Message);
            }
        }

        private void CopyDatabankCompound()
        {
            var name = Wizard.Pick(CopyId)?.Value;
            if (name == null || Compounds == null || !Compounds.TryGetValue(name, out var c)) return;
            var cp = CompoundEditor.BeginEdit(c);
            cp.Name = L10n.T("{0} (copy)", c.Name);
            UseImported(cp, c.CurrentDB ?? c.OriginalDB ?? "");
        }

        /// <summary>
        /// Makes a compound from a source the compound of the study. The values that the source gave are kept as they
        /// are (their Calc flags are cleared), and the equations of the source stay as coefficients.
        /// </summary>
        private void UseImported(ConstantProperties cp, string sourceName)
        {
            var c = new CompoundCreatorCase { Kind = CompoundKinds.Molecule };
            // the creator saves a User compound, whose liquid density is in kg/m3
            var origin = cp.OriginalDB ?? "";
            var unitsOk = origin == "" || origin == "User" || CompoundUnits.ConvertToUserOrigin(cp);
            cp.OriginalDB = "User";
            cp.CurrentDB = "User";
            cp.IsModified = false;
            c.cp = cp;
            foreach (var row in ConstantRows)
            {
                var v = row.Get(cp);
                if (!double.IsNaN(v) && v != 0)
                {
                    row.Calc?.Invoke(c, false);
                    c.Origins[row.Key] = sourceName;
                }
            }
            foreach (TDepProperty p in Enum.GetValues(typeof(TDepProperty)))
                c.SetMode(p, CompoundEquationCatalog.IsNotDefined(CompoundBuilder.Equation(cp, p)) ? TDepMode.Estimate : TDepMode.Coefficients);
            if ((cp.UNIFACGroups == null || cp.UNIFACGroups.Count == 0) && !string.IsNullOrWhiteSpace(cp.SMILES))
            {
                if (cp.UNIFACGroups == null) cp.UNIFACGroups = new SortedList();
                if (cp.MODFACGroups == null) cp.MODFACGroups = new SortedList();
                if (cp.NISTMODFACGroups == null) cp.NISTMODFACGroups = new SortedList();
                var r = CompoundBuilder.GroupsFromSmiles(c);
                _structureNote = StructureResultText(r);
            }
            UseStudy(c);
            _imported = cp.Name;
            _importNote = unitsOk
                ? L10n.T("{0} came from {1}. The next steps show its values; the creator estimates the ones it doesn't have.", cp.Name, sourceName)
                : L10n.T("{0} came from {1}. That source keeps its coefficients in its own units, so check the temperature-dependent properties.", cp.Name, sourceName);
            Touch();
        }

        // ---------------------------------------------------------------------
        // Identification
        // ---------------------------------------------------------------------

        private string ValidateName()
        {
            var name = (_case.cp.Name ?? "").Trim();
            if (name.Length == 0) return L10n.T("Type the name of the compound.");
            if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return L10n.T("The name can't have any of the characters that a file name can't have.");
            if (Compounds != null && Compounds.TryGetValue(name, out var other) && (other.CurrentDB ?? "") != "User" && (other.OriginalDB ?? "") != "User")
                return L10n.T("A databank compound is already named {0}. Pick another name.", name);
            return null;
        }

        // ---------------------------------------------------------------------
        // Structure
        // ---------------------------------------------------------------------

        private void FindGroups()
        {
            _case.cp.SMILES = (Wizard.Text(SmilesId) ?? "").Trim();
            var r = CompoundBuilder.GroupsFromSmiles(_case);
            _structureNote = StructureResultText(r);
            foreach (var row in ConstantRows) if (row.Calc != null && !_case.Origins.ContainsKey(row.Key)) row.Calc(_case, true);
            FillGroupTables();
            Touch();
        }

        private static string StructureResultText(CompoundBuilder.StructureResult r)
        {
            if (!r.Any)
                return r.Unmatched.Count > 0
                    ? L10n.T("The group methods don't cover these atoms of the SMILES: {0}. Count the groups in the tables, or type the constants.", string.Join(", ", r.Unmatched))
                    : L10n.T("The SMILES couldn't be read. Check it, or count the groups in the tables.");
            var found = new List<string>();
            if (r.Unifac) found.Add(L10n.T("UNIFAC"));
            if (r.Modfac) found.Add(L10n.T("Modified UNIFAC (Dortmund)"));
            if (r.NistModfac) found.Add(L10n.T("Modified UNIFAC (NIST)"));
            if (r.Joback) found.Add(L10n.T("Joback"));
            var text = L10n.T("The groups of the SMILES cover the whole molecule for: {0}.", string.Join(", ", found));
            if (!r.Joback) text += " " + L10n.T("The Joback groups come from the UNIFAC groups.");
            return text;
        }

        private async Task DdbAsync(WizardActionContext ctx)
        {
            var cas = (_case.cp.CAS_Number ?? "").Trim();
            ctx.Progress?.Report(new WizardProgress(double.NaN, L10n.T("Searching the DDB for {0}...", cas)));
            try
            {
                var data = await Task.Run(() =>
                {
                    var id = DWSIM.Thermodynamics.Databases.DDBStructureLink.DDBStructureParser.GetID(cas);
                    return string.IsNullOrEmpty(id) ? null : DWSIM.Thermodynamics.Databases.DDBStructureLink.DDBStructureParser.GetData(id);
                }, ctx.Cancellation);
                if (data == null || data.Count == 0) { _structureNote = L10n.T("The DDB doesn't have the structure of {0}.", cas); return; }
                var found = new List<string>();
                if (data.ContainsKey("Original"))
                {
                    _case.cp.UNIFACGroups.Clear();
                    foreach (var item in data["Original"]) _case.cp.UNIFACGroups[item[1]] = int.Parse(item[2], CultureInfo.InvariantCulture);
                    found.Add(L10n.T("UNIFAC"));
                }
                if (data.ContainsKey("Modified"))
                {
                    _case.cp.MODFACGroups.Clear();
                    _case.cp.NISTMODFACGroups.Clear();
                    foreach (var item in data["Modified"])
                    {
                        _case.cp.MODFACGroups[item[1]] = int.Parse(item[2], CultureInfo.InvariantCulture);
                        _case.cp.NISTMODFACGroups[item[1]] = int.Parse(item[2], CultureInfo.InvariantCulture);
                    }
                    found.Add(L10n.T("Modified UNIFAC (Dortmund)"));
                }
                // the groups of the DDB replace those of a SMILES, and the Joback groups come from them again
                _case.StructureJoback.Clear();
                _structureNote = L10n.T("The DDB gave the groups of: {0}.", string.Join(", ", found));
                FillGroupTables();
                Touch();
            }
            catch (OperationCanceledException)
            {
                _structureNote = L10n.T("The search was cancelled.");
            }
            catch (Exception ex)
            {
                _structureNote = L10n.T("The DDB couldn't be read: {0}", ex.Message);
            }
        }

        private string StructureText()
        {
            var sb = new StringBuilder();
            if (!string.IsNullOrEmpty(_structureNote)) sb.AppendLine(_structureNote);
            var atoms = CompoundBuilder.AtomCounts(_case, out var special);
            if (atoms.Count > 0)
            {
                sb.AppendLine(L10n.T("Formula from the groups: {0}. Molar weight: {1} kg/kmol.", CompoundBuilder.Formula(atoms), Fmt(CompoundBuilder.Joback.CalcMW(atoms), "0.###")));
                if (special && !_case.IgnoreUnsupportedGroups)
                    sb.AppendLine(L10n.T("The structure has atoms or groups that the Joback method doesn't cover, so the constants won't be estimated from the groups."));
            }
            else sb.AppendLine(L10n.T("The compound doesn't have groups yet."));
            return sb.ToString().TrimEnd();
        }

        private void AddGroupTable(WizardStep s, string id, string kind)
        {
            var t = s.Add(new WizardTableField { Id = id, CanAddRows = false, IsVisible = () => Wizard.Choice(GroupTableId) == kind });
            if (kind == TableAtoms)
            {
                t.AddColumn("element", L10n.T("Element"), WizardColumnKind.Text).ReadOnly = true;
                t.AddColumn("count", L10n.T("Count"), WizardColumnKind.Number).Digits = 3;
            }
            else if (kind == TableJoback)
            {
                t.AddColumn("type", L10n.T("Kind of group"), WizardColumnKind.Text).ReadOnly = true;
                t.AddColumn("group", L10n.T("Group"), WizardColumnKind.Text).ReadOnly = true;
                var fromStructure = t.AddColumn("structure", L10n.T("From the structure"), WizardColumnKind.Number);
                fromStructure.ReadOnly = true;
                fromStructure.Digits = 3;
                t.AddColumn("count", L10n.T("Added"), WizardColumnKind.Number).Digits = 3;
            }
            else
            {
                t.AddColumn("main", L10n.T("Main group"), WizardColumnKind.Text).ReadOnly = true;
                t.AddColumn("group", L10n.T("Group"), WizardColumnKind.Text).ReadOnly = true;
                t.AddColumn("example", L10n.T("Example"), WizardColumnKind.Text).ReadOnly = true;
                t.Columns[2].Weight = 2.0;
                t.AddColumn("count", L10n.T("Count"), WizardColumnKind.Number).Digits = 3;
            }
            t.CellChanged = (r, c) => GroupChanged(kind, r);
        }

        private IReadOnlyList<GroupInfo> GroupsOf(string kind)
        {
            switch (kind)
            {
                case TableUnifac: return CompoundBuilder.UnifacGroups;
                case TableModfac: return CompoundBuilder.ModfacGroups;
                case TableNist: return CompoundBuilder.NistModfacGroups;
                default: return CompoundBuilder.JobackGroups;
            }
        }

        private SortedList ListOf(string kind)
        {
            switch (kind)
            {
                case TableUnifac: return _case.cp.UNIFACGroups ?? (_case.cp.UNIFACGroups = new SortedList());
                case TableModfac: return _case.cp.MODFACGroups ?? (_case.cp.MODFACGroups = new SortedList());
                default: return _case.cp.NISTMODFACGroups ?? (_case.cp.NISTMODFACGroups = new SortedList());
            }
        }

        private void FillGroupTables()
        {
            var usedOnly = Wizard.Checked(UsedOnlyId);
            var jFrom = (_case.StructureJoback.Count > 0 ? StructureJobackCounts() : CompoundBuilder.JobackFromUnifac(_case.cp));
            var jAdded = CompoundBuilder.AddedJoback(_case);
            foreach (var (id, kind) in new[] { (UnifacId, TableUnifac), (ModfacId, TableModfac), (NistId, TableNist), (JobackId, TableJoback), (AtomsId, TableAtoms) })
            {
                var t = Wizard.Table(id);
                t.Rows.Clear();
                var map = new List<int>();
                if (kind == TableAtoms)
                {
                    var symbols = CompoundBuilder.ElementSymbols;
                    for (var i = 0; i < symbols.Count; i++)
                    {
                        var n = _case.AdditionalAtoms.Where(a => a.Length > 1 && a[0] == i).Sum(a => a[1]);
                        if (usedOnly && n == 0) continue;
                        t.Rows.Add(new object[] { symbols[i], n == 0 ? double.NaN : n });
                        map.Add(i);
                    }
                }
                else if (kind == TableJoback)
                {
                    var groups = CompoundBuilder.JobackGroups;
                    for (var i = 0; i < groups.Count; i++)
                    {
                        if (usedOnly && jFrom[i] == 0 && jAdded[i] == 0) continue;
                        t.Rows.Add(new object[] { groups[i].MainGroup, groups[i].Name, jFrom[i] == 0 ? double.NaN : jFrom[i], jAdded[i] == 0 ? double.NaN : jAdded[i] });
                        map.Add(i);
                    }
                }
                else
                {
                    var groups = GroupsOf(kind);
                    var list = ListOf(kind);
                    for (var i = 0; i < groups.Count; i++)
                    {
                        var n = CompoundBuilder.CountOf(list, groups[i].Id);
                        if (usedOnly && n == 0) continue;
                        t.Rows.Add(new object[] { groups[i].MainGroup, groups[i].Name, groups[i].Example, n == 0 ? double.NaN : n });
                        map.Add(i);
                    }
                }
                _tableRows[kind] = map;
                t.RowsChanged();
            }
        }

        private int[] StructureJobackCounts()
        {
            var counts = new int[CompoundBuilder.JobackGroups.Count];
            foreach (var g in _case.StructureJoback) if (g.Length > 1 && g[0] >= 0 && g[0] < counts.Length) counts[g[0]] += g[1];
            return counts;
        }

        private void GroupChanged(string kind, int row)
        {
            if (!_tableRows.TryGetValue(kind, out var map) || row >= map.Count) return;
            var index = map[row];
            var t = Wizard.Table(kind == TableUnifac ? UnifacId : kind == TableModfac ? ModfacId : kind == TableNist ? NistId : kind == TableJoback ? JobackId : AtomsId);
            var cell = t.Rows[row][t.Columns.Count - 1];
            var n = cell is double d && !double.IsNaN(d) ? (int)Math.Round(d) : 0;
            if (n < 0) n = 0;
            switch (kind)
            {
                case TableAtoms:
                    _case.AdditionalAtoms.RemoveAll(a => a.Length > 1 && a[0] == index);
                    if (n > 0) _case.AdditionalAtoms.Add(new[] { index, n });
                    break;
                case TableJoback:
                    _case.JobackGroups.RemoveAll(a => a.Length > 1 && a[0] == index);
                    if (n > 0) _case.JobackGroups.Add(new[] { index, n });
                    break;
                default:
                    CompoundBuilder.SetCount(ListOf(kind), GroupsOf(kind)[index].Id, n);
                    // groups that the user counts take the place of the Joback groups of a SMILES
                    if (kind == TableUnifac) _case.StructureJoback.Clear();
                    break;
            }
            Touch();
            FillGroupTables();
        }

        // ---------------------------------------------------------------------
        // Solid, biomass and black oil
        // ---------------------------------------------------------------------

        private void AddSolidStep()
        {
            var s = Wizard.AddStep(L10n.T("Solid"), L10n.T("A solid compound has a melting point, a boiling point and a critical point far above any process temperature, so it doesn't melt or vaporize in a process. Give it the values that the energy balances use."));
            s.IsVisible = () => _case.Kind == CompoundKinds.Solid;
            s.Add(new WizardNumberField { Id = SolidMwId, Label = L10n.T("Molar weight"), Unit = UnitOfMeasure.molecularWeight, Minimum = 1e-6, RequiredMessage = L10n.T("Type the molar weight."), RangeMessage = L10n.T("The molar weight has to be positive."), Changed = StoreSolid });
            s.Add(new WizardNumberField { Id = SolidDensityId, Label = L10n.T("Density"), Unit = UnitOfMeasure.density, Minimum = 1e-6, RequiredMessage = L10n.T("Type the density."), RangeMessage = L10n.T("The density has to be positive."), Changed = StoreSolid });
            s.Add(new WizardNumberField { Id = SolidCpId, Label = L10n.T("Heat capacity"), Unit = UnitOfMeasure.heatCapacityCp, Minimum = 1e-9, RequiredMessage = L10n.T("Type the heat capacity."), RangeMessage = L10n.T("The heat capacity has to be positive."), Changed = StoreSolid });
            s.Add(new WizardNumberField { Id = SolidHfId, Label = L10n.T("Enthalpy of formation"), Unit = UnitOfMeasure.enthalpy, Help = L10n.T("Leave zero when the solid doesn't take part in a reaction."), Changed = StoreSolid });
            s.Add(new WizardNumberField { Id = SolidGfId, Label = L10n.T("Gibbs energy of formation"), Unit = UnitOfMeasure.enthalpy, Changed = StoreSolid });
        }

        private void LoadSolid()
        {
            Number(SolidMwId).Value = _case.cp.Molar_Weight > 0 ? _case.cp.Molar_Weight : double.NaN;
            Number(SolidDensityId).Value = _case.Solid.Density;
            Number(SolidCpId).Value = _case.Solid.HeatCapacity;
            Number(SolidHfId).Value = _case.cp.IG_Enthalpy_of_Formation_25C;
            Number(SolidGfId).Value = _case.cp.IG_Gibbs_Energy_of_Formation_25C;
        }

        private void StoreSolid()
        {
            double V(string id, double fallback) { var v = Number(id).Value; return double.IsNaN(v) ? fallback : v; }
            _case.cp.Molar_Weight = V(SolidMwId, 0);
            _case.Solid.Density = V(SolidDensityId, 0);
            _case.Solid.HeatCapacity = V(SolidCpId, 0);
            _case.cp.IG_Enthalpy_of_Formation_25C = V(SolidHfId, 0);
            _case.cp.IG_Gibbs_Energy_of_Formation_25C = V(SolidGfId, 0);
            Touch();
        }

        private void AddBiomassStep()
        {
            var s = Wizard.AddStep(L10n.T("Biomass"), L10n.T("Give the elemental formula of one mol of the biomass and the kinetic defaults that the bioreactors start from. The creator works out the molar weight, the degree of reduction and the enthalpy of formation."));
            s.IsVisible = () => _case.Kind == CompoundKinds.Biomass;
            s.Add(new WizardTextField { Id = BioFormulaId, Label = L10n.T("Elemental formula (C, H, O, N, S)"), Help = L10n.T("The subscripts may be integers or decimals, as in CH1.8O0.5N0.2. Sulfur is optional."), RequiredMessage = L10n.T("Type the elemental formula."), Changed = StoreBiomass });
            var type = s.Add(new WizardChoiceField { Id = BioTypeId, Label = L10n.T("Kind of biomass"), Style = WizardChoiceStyle.List, Help = L10n.T("The bioreactors use it to pick sensible kinetic defaults."), Changed = StoreBiomass });
            foreach (var t in BiomassCompoundBuilder.BiomassTypes) type.AddOption(t, t);
            s.Add(new WizardNumberField { Id = BioCmolsId, Label = L10n.T("C-mols per mol"), Help = L10n.T("1 when the formula is already written per C-mol; 10 or 100 let you write integer subscripts."), Minimum = 1e-9, RangeMessage = L10n.T("The C-mols per mol have to be positive."), Changed = StoreBiomass });
            s.Add(new WizardNumberField { Id = BioMuId, Label = L10n.T("Maximum specific growth rate (1/h)"), Changed = StoreBiomass });
            s.Add(new WizardNumberField { Id = BioKsId, Label = L10n.T("Half-saturation constant Ks (g/L)"), Changed = StoreBiomass });
            s.Add(new WizardNumberField { Id = BioYxsId, Label = L10n.T("Biomass yield on substrate (g/g)"), Changed = StoreBiomass });
            s.Add(new WizardNumberField { Id = BioYpsId, Label = L10n.T("Product yield on substrate (g/g)"), Changed = StoreBiomass });
            s.Add(new WizardNumberField { Id = BioMsId, Label = L10n.T("Maintenance (g/g/h)"), Changed = StoreBiomass });
            s.Add(new WizardNumberField { Id = BioKdId, Label = L10n.T("Death rate (1/h)"), Changed = StoreBiomass });
            s.Add(new WizardInfoField { Id = BioInfoId, Content = BiomassText, Monospace = true });
            s.Entering = LoadBiomass;
            s.Validate = () => BiomassCompoundBuilder.ParseFormula(_case.Biomass.Formula ?? "").IsValid ? null : L10n.T("The formula has to have carbon.");
        }

        private void LoadBiomass()
        {
            var b = _case.Biomass;
            Text(BioFormulaId).Value = b.Formula ?? "";
            Choice(BioTypeId).Value = b.BiomassType;
            Number(BioCmolsId).Value = b.CmolsPerMol;
            Number(BioMuId).Value = b.MuMax;
            Number(BioKsId).Value = b.Ks;
            Number(BioYxsId).Value = b.YXS;
            Number(BioYpsId).Value = b.YPS;
            Number(BioMsId).Value = b.Maintenance;
            Number(BioKdId).Value = b.DeathRate;
        }

        private void StoreBiomass()
        {
            var b = _case.Biomass;
            double V(string id, double fallback) { var v = Number(id).Value; return double.IsNaN(v) ? fallback : v; }
            b.Formula = Wizard.Text(BioFormulaId)?.Trim() ?? "";
            b.BiomassType = Wizard.Choice(BioTypeId) ?? "Generic";
            b.CmolsPerMol = V(BioCmolsId, 1.0);
            b.MuMax = V(BioMuId, 0.3);
            b.Ks = V(BioKsId, 0.5);
            b.YXS = V(BioYxsId, 0.5);
            b.YPS = V(BioYpsId, 0.0);
            b.Maintenance = V(BioMsId, 0.02);
            b.DeathRate = V(BioKdId, 0.005);
            Touch();
        }

        private string BiomassText()
        {
            var c = BiomassCompoundBuilder.ParseFormula(_case.Biomass.Formula ?? "");
            if (!c.IsValid) return L10n.T("The formula has to have carbon.");
            var sb = new StringBuilder();
            sb.AppendLine(L10n.T("Molar weight: {0} g/mol", Fmt(BiomassCompoundBuilder.MolarWeight(c), "0.00")));
            sb.AppendLine(L10n.T("Degree of reduction: {0}", Fmt(BiomassCompoundBuilder.DegreeOfReduction(c), "0.00")));
            sb.AppendLine(L10n.T("Formula per C-mol: {0}", BiomassCompoundBuilder.FormulaPerCmol(c)));
            sb.Append(L10n.T("Enthalpy of formation: {0} kJ/kg", Fmt(BiomassCompoundBuilder.EnthalpyOfFormation_kJkg(c), "0.0")));
            return sb.ToString();
        }

        private void AddBlackOilStep()
        {
            var s = Wizard.AddStep(L10n.T("Black Oil"), L10n.T("Give the data of the field. The Black Oil property package calculates every property of the oil, the gas and the water from them, with the Standing and Beggs-Robinson correlations."));
            s.IsVisible = () => _case.Kind == CompoundKinds.BlackOil;
            s.Add(new WizardNumberField { Id = OilApiId, Label = L10n.T("Oil gravity (API)"), Minimum = 1e-6, RequiredMessage = L10n.T("Type the API gravity of the oil."), RangeMessage = L10n.T("The API gravity has to be positive."), Changed = StoreBlackOil });
            s.Add(new WizardNumberField { Id = OilGasSgId, Label = L10n.T("Gas specific gravity (air = 1)"), Help = L10n.T("Associated gas is typically between 0.65 and 0.85."), Minimum = 1e-6, RangeMessage = L10n.T("The gas specific gravity has to be positive."), Changed = StoreBlackOil });
            s.Add(new WizardNumberField { Id = OilGorId, Label = L10n.T("Gas-oil ratio (m3 of gas per m3 of oil, standard)"), Minimum = 0, RangeMessage = L10n.T("The gas-oil ratio can't be negative."), Changed = StoreBlackOil });
            s.Add(new WizardNumberField { Id = OilBswId, Label = L10n.T("Water cut, BSW (%)"), Minimum = 0, Maximum = 100, RangeMessage = L10n.T("The water cut has to be between 0 and 100 %."), Changed = StoreBlackOil });
            s.Add(new WizardNumberField { Id = OilVisc1Id, Label = L10n.T("Oil viscosity at temperature 1 (optional)"), Unit = UnitOfMeasure.cinematic_viscosity, DisplayUnit = "cSt", Help = L10n.T("Leave the viscosities at zero to use the correlation of Beggs and Robinson. Two points at different temperatures fit the viscosity curve."), Changed = StoreBlackOil });
            s.Add(new WizardNumberField { Id = OilViscT1Id, Label = L10n.T("Temperature 1"), Unit = UnitOfMeasure.temperature, DisplayUnit = "C", Changed = StoreBlackOil });
            s.Add(new WizardNumberField { Id = OilVisc2Id, Label = L10n.T("Oil viscosity at temperature 2 (optional)"), Unit = UnitOfMeasure.cinematic_viscosity, DisplayUnit = "cSt", Changed = StoreBlackOil });
            s.Add(new WizardNumberField { Id = OilViscT2Id, Label = L10n.T("Temperature 2"), Unit = UnitOfMeasure.temperature, DisplayUnit = "C", Changed = StoreBlackOil });
            s.Add(new WizardTextField
            {
                Id = OilLabId,
                Label = L10n.T("Lab PVT points (optional)"),
                Multiline = true,
                Help = L10n.T("One point per line: P (bar), T (°C), Rs (m3/m3), Bo (m3/m3) and the oil viscosity (cP), split by spaces. Write - for a value that wasn't measured."),
                Changed = StoreBlackOil,
            });
            s.Add(new WizardNumberField { Id = OilPbId, Label = L10n.T("Measured bubble point (optional)"), Unit = UnitOfMeasure.pressure, DisplayUnit = "bar", Changed = StoreBlackOil });
            s.Add(new WizardNumberField { Id = OilResTId, Label = L10n.T("Reservoir temperature"), Unit = UnitOfMeasure.temperature, DisplayUnit = "C", Changed = StoreBlackOil });
            var cal = s.Add(new WizardActionField { Id = OilCalibrateId });
            cal.AddAction(L10n.T("Calibrate With the Lab Data"), "", ctx => { CalibrateBlackOil(); return Task.CompletedTask; })
                .IsEnabled = () => CompoundBuilder.LabPoints(_case.BlackOil.LabPoints).Count > 0 || _case.BlackOil.MeasuredPb > 0;
            s.Add(new WizardNumberField { Id = OilRsMultId, Label = L10n.T("Multiplier of Rs"), Help = L10n.T("The multipliers correct the correlations to match the lab data; 1 leaves a correlation as it is."), Changed = StoreBlackOil });
            s.Add(new WizardNumberField { Id = OilBoMultId, Label = L10n.T("Multiplier of Bo"), Changed = StoreBlackOil });
            s.Add(new WizardNumberField { Id = OilPbMultId, Label = L10n.T("Multiplier of the bubble point"), Changed = StoreBlackOil });
            s.Add(new WizardNumberField { Id = OilViscMultId, Label = L10n.T("Multiplier of the oil viscosity"), Changed = StoreBlackOil });
            s.Add(new WizardInfoField { Id = OilInfoId, Content = BlackOilText, Monospace = true });
            s.Entering = LoadBlackOil;
        }

        private void LoadBlackOil()
        {
            var o = _case.BlackOil;
            Number(OilApiId).Value = o.API;
            Number(OilGasSgId).Value = o.GasSG;
            Number(OilGorId).Value = o.GOR;
            Number(OilBswId).Value = o.BSW;
            Number(OilVisc1Id).Value = o.Visc1;
            Number(OilViscT1Id).Value = o.ViscT1;
            Number(OilVisc2Id).Value = o.Visc2;
            Number(OilViscT2Id).Value = o.ViscT2;
            Text(OilLabId).Value = o.LabPoints ?? "";
            Number(OilPbId).Value = o.MeasuredPb > 0 ? o.MeasuredPb : double.NaN;
            Number(OilResTId).Value = o.ReservoirT;
            Number(OilRsMultId).Value = o.RsMult;
            Number(OilBoMultId).Value = o.BoMult;
            Number(OilPbMultId).Value = o.PbMult;
            Number(OilViscMultId).Value = o.ViscMult;
        }

        private void StoreBlackOil()
        {
            var o = _case.BlackOil;
            double V(string id, double fallback) { var v = Number(id).Value; return double.IsNaN(v) ? fallback : v; }
            o.API = V(OilApiId, 30);
            o.GasSG = V(OilGasSgId, 0.75);
            o.GOR = V(OilGorId, 0);
            o.BSW = V(OilBswId, 0);
            o.Visc1 = V(OilVisc1Id, 0);
            o.ViscT1 = V(OilViscT1Id, 293.15);
            o.Visc2 = V(OilVisc2Id, 0);
            o.ViscT2 = V(OilViscT2Id, 323.15);
            o.LabPoints = Wizard.Text(OilLabId) ?? "";
            o.MeasuredPb = V(OilPbId, 0);
            o.ReservoirT = V(OilResTId, 363.15);
            o.RsMult = V(OilRsMultId, 1);
            o.BoMult = V(OilBoMultId, 1);
            o.PbMult = V(OilPbMultId, 1);
            o.ViscMult = V(OilViscMultId, 1);
            Touch();
        }

        private string _calibrationNote;

        private void CalibrateBlackOil()
        {
            var o = _case.BlackOil;
            try
            {
                var r = BlackOilCalibration.Calibrate(BlackOilCompoundBuilder.SGOFromAPI(o.API), o.GasSG, o.GOR, o.BSW, CompoundBuilder.LabPoints(o.LabPoints), o.MeasuredPb, o.ReservoirT);
                o.RsMult = r.RsMult;
                o.BoMult = r.BoMult;
                o.PbMult = r.PbMult;
                o.ViscMult = r.OilViscMult;
                LoadBlackOil();
                _calibrationNote = L10n.T("The calibration used {0} points of Rs, {1} of Bo and {2} of the viscosity.", r.RsPoints, r.BoPoints, r.ViscPoints)
                                   + (r.PbSet ? " " + L10n.T("The bubble point matches the measured one.") : "");
                Touch();
            }
            catch (Exception ex)
            {
                _calibrationNote = L10n.T("The calibration failed: {0}", ex.Message);
            }
        }

        private string BlackOilText()
        {
            var o = _case.BlackOil;
            if (!(o.API > 0)) return "";
            var sgo = BlackOilCompoundBuilder.SGOFromAPI(o.API);
            var sb = new StringBuilder();
            sb.AppendLine(L10n.T("Oil specific gravity: {0}", Fmt(sgo, "0.0000")));
            sb.AppendLine(L10n.T("Dead oil molar weight: {0} g/mol", Fmt(BlackOilCompoundBuilder.MolarWeight(sgo), "0.0")));
            sb.Append(L10n.T("Normal boiling point: {0} K", Fmt(BlackOilCompoundBuilder.NormalBoilingPoint(sgo, o.BSW), "0.0")));
            if (!string.IsNullOrEmpty(_calibrationNote)) sb.AppendLine().Append(_calibrationNote);
            return sb.ToString();
        }

        // ---------------------------------------------------------------------
        // Constants
        // ---------------------------------------------------------------------

        private sealed class ConstantRow
        {
            public string Key;
            public string Title;
            /// <summary>The unit the table shows.</summary>
            public Func<CompoundCreatorWizard, string> Unit;
            public Func<ConstantProperties, double> Get;
            public Action<ConstantProperties, double> Set;
            /// <summary>Sets the Calc flag of the study, or Nothing when the creator doesn't estimate the value.</summary>
            public Action<CompoundCreatorCase, bool> Calc;
            public Func<CompoundCreatorCase, bool> IsCalc;
            public UnitOfMeasure Kind = UnitOfMeasure.none;
        }

        private static List<ConstantRow> _constantRows;

        /// <summary>The texts of the values that the table of constants shows, to tell an edit from a refresh.</summary>
        private readonly List<string> _constantTexts = new List<string>();

        private static List<ConstantRow> ConstantRows => _constantRows ?? (_constantRows = BuildConstantRows());

        private static List<ConstantRow> BuildConstantRows()
        {
            Func<CompoundCreatorWizard, string> none = w => "";
            Func<CompoundCreatorWizard, string> temp = w => w.TUnit;
            Func<CompoundCreatorWizard, string> pres = w => w.PUnit;
            return new List<ConstantRow>
            {
                new ConstantRow { Key = "Molar_Weight", Title = L10n.T("Molar weight"), Unit = w => "kg/kmol", Get = c => c.Molar_Weight, Set = (c, v) => c.Molar_Weight = v, Calc = (s, b) => s.CalcMW = b, IsCalc = s => s.CalcMW },
                new ConstantRow { Key = "Normal_Boiling_Point", Title = L10n.T("Normal boiling point"), Unit = temp, Kind = UnitOfMeasure.temperature, Get = c => c.Normal_Boiling_Point, Set = (c, v) => { c.Normal_Boiling_Point = v; c.NBP = v; }, Calc = (s, b) => s.CalcNBP = b, IsCalc = s => s.CalcNBP },
                new ConstantRow { Key = "Critical_Temperature", Title = L10n.T("Critical temperature"), Unit = temp, Kind = UnitOfMeasure.temperature, Get = c => c.Critical_Temperature, Set = (c, v) => c.Critical_Temperature = v, Calc = (s, b) => s.CalcTC = b, IsCalc = s => s.CalcTC },
                new ConstantRow { Key = "Critical_Pressure", Title = L10n.T("Critical pressure"), Unit = pres, Kind = UnitOfMeasure.pressure, Get = c => c.Critical_Pressure, Set = (c, v) => c.Critical_Pressure = v, Calc = (s, b) => s.CalcPC = b, IsCalc = s => s.CalcPC },
                new ConstantRow { Key = "Critical_Compressibility", Title = L10n.T("Critical compressibility"), Unit = none, Get = c => c.Critical_Compressibility, Set = (c, v) => c.Critical_Compressibility = v, Calc = (s, b) => s.CalcZC = b, IsCalc = s => s.CalcZC },
                new ConstantRow { Key = "Z_Rackett", Title = L10n.T("Rackett compressibility"), Unit = none, Get = c => c.Z_Rackett, Set = (c, v) => c.Z_Rackett = v, Calc = (s, b) => s.CalcZRA = b, IsCalc = s => s.CalcZRA },
                new ConstantRow { Key = "Acentric_Factor", Title = L10n.T("Acentric factor"), Unit = none, Get = c => c.Acentric_Factor, Set = (c, v) => c.Acentric_Factor = v, Calc = (s, b) => s.CalcAF = b, IsCalc = s => s.CalcAF },
                new ConstantRow { Key = "IG_Enthalpy_of_Formation_25C", Title = L10n.T("Ideal gas enthalpy of formation at 25 °C"), Unit = w => "kJ/kg", Get = c => c.IG_Enthalpy_of_Formation_25C, Set = (c, v) => c.IG_Enthalpy_of_Formation_25C = v, Calc = (s, b) => s.CalcHF = b, IsCalc = s => s.CalcHF },
                new ConstantRow { Key = "IG_Gibbs_Energy_of_Formation_25C", Title = L10n.T("Ideal gas Gibbs energy of formation at 25 °C"), Unit = w => "kJ/kg", Get = c => c.IG_Gibbs_Energy_of_Formation_25C, Set = (c, v) => c.IG_Gibbs_Energy_of_Formation_25C = v, Calc = (s, b) => s.CalcGF = b, IsCalc = s => s.CalcGF },
                new ConstantRow { Key = "TemperatureOfFusion", Title = L10n.T("Melting point"), Unit = temp, Kind = UnitOfMeasure.temperature, Get = c => c.TemperatureOfFusion, Set = (c, v) => c.TemperatureOfFusion = v, Calc = (s, b) => s.CalcMP = b, IsCalc = s => s.CalcMP },
                new ConstantRow { Key = "EnthalpyOfFusionAtTf", Title = L10n.T("Enthalpy of fusion"), Unit = w => "kJ/mol", Get = c => c.EnthalpyOfFusionAtTf, Set = (c, v) => c.EnthalpyOfFusionAtTf = v, Calc = (s, b) => s.CalcEM = b, IsCalc = s => s.CalcEM },
                new ConstantRow { Key = "Chao_Seader_Acentricity", Title = L10n.T("Chao-Seader acentric factor"), Unit = none, Get = c => c.Chao_Seader_Acentricity, Set = (c, v) => c.Chao_Seader_Acentricity = v, Calc = (s, b) => s.CalcCSAF = b, IsCalc = s => s.CalcCSAF },
                new ConstantRow { Key = "Chao_Seader_Solubility_Parameter", Title = L10n.T("Chao-Seader solubility parameter"), Unit = w => "(cal/mL)^0.5", Get = c => c.Chao_Seader_Solubility_Parameter, Set = (c, v) => c.Chao_Seader_Solubility_Parameter = v, Calc = (s, b) => s.CalcCSSP = b, IsCalc = s => s.CalcCSSP },
                new ConstantRow { Key = "Chao_Seader_Liquid_Molar_Volume", Title = L10n.T("Chao-Seader liquid molar volume"), Unit = w => "mL/mol", Get = c => c.Chao_Seader_Liquid_Molar_Volume, Set = (c, v) => c.Chao_Seader_Liquid_Molar_Volume = v, Calc = (s, b) => s.CalcCSMV = b, IsCalc = s => s.CalcCSMV },
                new ConstantRow { Key = "UNIQUAC_R", Title = L10n.T("UNIQUAC volume parameter (r)"), Unit = none, Get = c => c.UNIQUAC_R, Set = (c, v) => c.UNIQUAC_R = v },
                new ConstantRow { Key = "UNIQUAC_Q", Title = L10n.T("UNIQUAC area parameter (q)"), Unit = none, Get = c => c.UNIQUAC_Q, Set = (c, v) => c.UNIQUAC_Q = v },
                new ConstantRow { Key = "PR_Volume_Translation_Coefficient", Title = L10n.T("Peng-Robinson volume translation"), Unit = none, Get = c => c.PR_Volume_Translation_Coefficient, Set = (c, v) => c.PR_Volume_Translation_Coefficient = v },
                new ConstantRow { Key = "SRK_Volume_Translation_Coefficient", Title = L10n.T("SRK volume translation"), Unit = none, Get = c => c.SRK_Volume_Translation_Coefficient, Set = (c, v) => c.SRK_Volume_Translation_Coefficient = v },
                new ConstantRow { Key = "Dipole_Moment", Title = L10n.T("Dipole moment"), Unit = w => "debye", Get = c => c.Dipole_Moment, Set = (c, v) => c.Dipole_Moment = v },
            };
        }

        private double Shown(ConstantRow r, double si) => r.Kind == UnitOfMeasure.none ? si : Converter.ConvertFromSI(r.Unit(this), si);
        private double FromShown(ConstantRow r, double shown) => r.Kind == UnitOfMeasure.none ? shown : Converter.ConvertToSI(r.Unit(this), shown);

        private string OriginText(ConstantRow r)
        {
            if (r.IsCalc != null && r.IsCalc(_case))
                return _case.Origins.TryGetValue(r.Key, out var o) && o == CompoundBuilder.OriginEstimated ? L10n.T("Estimated") : L10n.T("Not estimated");
            if (!_case.Origins.TryGetValue(r.Key, out var origin) || string.IsNullOrEmpty(origin)) return "";
            if (origin == CompoundBuilder.OriginEntered) return L10n.T("Typed");
            if (origin == CompoundBuilder.OriginEstimated) return L10n.T("Estimated");
            return origin;
        }

        private void Estimate()
        {
            if (!IsMolecule) return;
            // a value that the creator estimated before and that isn't estimated any more loses its origin
            foreach (var r in ConstantRows)
                if (r.IsCalc != null && r.IsCalc(_case) && _case.Origins.TryGetValue(r.Key, out var o) && o == CompoundBuilder.OriginEstimated)
                    _case.Origins.Remove(r.Key);
            CompoundBuilder.EstimateConstants(_case);
        }

        private void EstimateAll()
        {
            foreach (var r in ConstantRows)
            {
                if (r.Calc == null) continue;
                r.Calc(_case, true);
                _case.Origins.Remove(r.Key);
            }
            Estimate();
            FillConstants();
            Touch();
        }

        private void FillConstants()
        {
            var t = Wizard.Table(ConstantsId);
            if (t == null) return;
            t.Rows.Clear();
            _constantTexts.Clear();
            foreach (var r in ConstantRows)
            {
                var v = r.Get(_case.cp);
                var text = v == 0 && r.IsCalc != null && r.IsCalc(_case) ? "" : Fmt(Shown(r, v));
                _constantTexts.Add(text);
                t.Rows.Add(new object[] { r.IsCalc != null && r.IsCalc(_case), r.Title, text, r.Unit(this), OriginText(r) });
            }
            t.RowsChanged();
        }

        private void ConstantChanged(int row, int column)
        {
            if (row >= ConstantRows.Count) return;
            var r = ConstantRows[row];
            var t = Wizard.Table(ConstantsId);
            if (column == 0)
            {
                var on = t.IsChecked(row, 0);
                if (r.IsCalc == null || on == r.IsCalc(_case)) return;
                r.Calc?.Invoke(_case, on);
                if (on) _case.Origins.Remove(r.Key);
            }
            else if (column == 2)
            {
                var text = Convert.ToString(t.Rows[row][2], CultureInfo.CurrentCulture) ?? "";
                if (row < _constantTexts.Count && text.Trim() == _constantTexts[row]) return;
                var v = Parse(text);
                r.Calc?.Invoke(_case, false);
                r.Set(_case.cp, double.IsNaN(v) ? 0 : FromShown(r, v));
                if (double.IsNaN(v)) _case.Origins.Remove(r.Key);
                else _case.Origins[r.Key] = CompoundBuilder.OriginEntered;
            }
            Estimate();
            FillConstants();
            Touch();
        }

        private string ConstantNote()
        {
            var tc = _case.cp.Critical_Temperature;
            var tb = _case.cp.Normal_Boiling_Point;
            if (tc > 0 && tb > 0 && tb >= tc) return L10n.T("The boiling point is above the critical temperature. Check both values.");
            if (_case.cp.Critical_Pressure > 0 && _case.cp.Critical_Pressure < 1e4) return L10n.T("The critical pressure is very low. Check that it is in the unit of the table.");
            return L10n.T("The acentric factor and the Chao-Seader parameters follow from the boiling point and the critical point, so they change when you change those values.");
        }

        // ---------------------------------------------------------------------
        // Temperature-dependent properties
        // ---------------------------------------------------------------------

        private static int PropertyOrder(TDepProperty p)
        {
            switch (p)
            {
                case TDepProperty.VaporPressure: return 0;
                case TDepProperty.IdealGasCp: return 1;
                case TDepProperty.LiquidDensity: return 2;
                case TDepProperty.LiquidCp: return 3;
                case TDepProperty.LiquidViscosity: return 4;
                case TDepProperty.LiquidThermalConductivity: return 5;
                case TDepProperty.SolidDensity: return 6;
                default: return 7;
            }
        }

        private TDepProperty CurrentProperty =>
            int.TryParse(Wizard.Choice(PropertyId), NumberStyles.Integer, CultureInfo.InvariantCulture, out var i) ? (TDepProperty)i : TDepProperty.VaporPressure;

        /// <summary>The unit that the points and the chart of a property show, and its kind.</summary>
        private (string unit, UnitOfMeasure kind) ValueUnit(TDepProperty p)
        {
            switch (p)
            {
                case TDepProperty.VaporPressure: return (PUnit, UnitOfMeasure.pressure);
                case TDepProperty.LiquidViscosity: return ("cP", UnitOfMeasure.viscosity);
                case TDepProperty.LiquidDensity:
                case TDepProperty.SolidDensity: return ("kg/m3", UnitOfMeasure.density);
                case TDepProperty.LiquidThermalConductivity: return ("W/[m.K]", UnitOfMeasure.thermalConductivity);
                default: return ("kJ/[kg.K]", UnitOfMeasure.heatCapacityCp);
            }
        }

        /// <summary>The factor from the SI value of a point (mass based) to the value that the study keeps.</summary>
        private double StoredFactor(TDepProperty p)
        {
            var mw = _case.cp.Molar_Weight > 0 ? _case.cp.Molar_Weight : 1.0;
            if (p == TDepProperty.SolidDensity) return 1.0 / mw;   // kg/m3 to kmol/m3
            if (p == TDepProperty.SolidCp) return mw;               // kJ/(kg.K) to kJ/(kmol.K)
            return 1.0;
        }

        private void ShowProperty(TDepProperty p)
        {
            _shown = p;
            _fitNote = null;
            var mode = _case.Mode(p);
            Choice(ModeId).Value = mode == TDepMode.Regression ? ModeRegression : mode == TDepMode.Coefficients ? ModeCoefficients : ModeEstimate;
            var eq = CompoundBuilder.Equation(_case.cp, p);
            var eqField = Choice(EquationId);
            if (CompoundEquationCatalog.IsExpression(eq))
            {
                eqField.Value = ExpressionEquation;
                Text(ExpressionId).Value = eq;
            }
            else
            {
                eqField.Value = eqField.Options.Any(o => o.Value == eq) ? eq : null;
                Text(ExpressionId).Value = "";
            }
            FillCoefficients();
            FillPoints();
            if (mode == TDepMode.Regression && !string.IsNullOrEmpty(StatusOf(p))) _fitNote = StatusOf(p);
        }

        private string StatusOf(TDepProperty p)
        {
            switch (p)
            {
                case TDepProperty.VaporPressure: return _case.ErrorMsgPVAP;
                case TDepProperty.IdealGasCp: return _case.ErrorMsgCPIG;
                case TDepProperty.LiquidViscosity: return _case.ErrorMsgLVISC;
                case TDepProperty.LiquidDensity: return _case.ErrorMsgLDENS;
                case TDepProperty.SolidDensity: return _case.ErrorMsgRoS;
                case TDepProperty.SolidCp: return _case.ErrorMsgCpS;
                case TDepProperty.LiquidCp: return _case.ErrorMsgCPLiquid;
                default: return _case.ErrorMsgLTC;
            }
        }

        private void FillCoefficients()
        {
            var t = Wizard.Table(CoefficientsId);
            t.Rows.Clear();
            t.Rows.Add(CompoundBuilder.Coefficients(_case.cp, _shown).Cast<object>().ToArray());
            t.RowsChanged();
        }

        private void FillPoints()
        {
            var t = Wizard.Table(PointsId);
            var (unit, kind) = ValueUnit(_shown);
            t.Columns.Clear();
            var tc = t.AddColumn("t", L10n.T("Temperature"), WizardColumnKind.Number, UnitOfMeasure.temperature);
            tc.DisplayUnit = TUnit;
            var vc = t.AddColumn("value", CompoundBuilder.PropertyName(_shown), WizardColumnKind.Number, kind);
            vc.DisplayUnit = unit;
            t.Rows.Clear();
            var f = StoredFactor(_shown);
            foreach (var d in _case.Data(_shown)) t.Rows.Add(new object[] { d[0], d[1] / f });
            t.Rebuild();
            t.RowsChanged();
        }

        private void PointsChanged()
        {
            var t = Wizard.Table(PointsId);
            var f = StoredFactor(_shown);
            var data = _case.Data(_shown);
            data.Clear();
            foreach (var r in t.Rows)
            {
                var T = r[0] is double a ? a : double.NaN;
                var v = r[1] is double b ? b : double.NaN;
                if (!double.IsNaN(T) && !double.IsNaN(v)) data.Add(new[] { T, v * f });
            }
            Touch();
        }

        private void ImportPoints()
        {
            var path = Wizard.Text(PointsFileId);
            if (string.IsNullOrWhiteSpace(path)) return;
            try
            {
                var table = DWSIM.SharedClasses.DataRegression.Files.DataImport.ReadFile(path);
                var (unit, _) = ValueUnit(_shown);
                var f = StoredFactor(_shown);
                var data = _case.Data(_shown);
                var n = 0;
                foreach (var row in table.Rows)
                {
                    if (row.Length < 2) continue;
                    var T = DWSIM.SharedClasses.DataRegression.Files.DataImport.ParseNumber(row[0]);
                    var v = DWSIM.SharedClasses.DataRegression.Files.DataImport.ParseNumber(row[1]);
                    if (double.IsNaN(T) || double.IsNaN(v)) continue;
                    data.Add(new[] { Converter.ConvertToSI(TUnit, T), Converter.ConvertToSI(unit, v) * f });
                    n++;
                }
                _fitNote = L10n.N("The file gave {0} point, in {1} and {2}.", "The file gave {0} points, in {1} and {2}.", n, n, TUnit, unit);
                FillPoints();
                Touch();
            }
            catch (Exception ex)
            {
                _fitNote = L10n.T("The file couldn't be read: {0}", ex.Message);
            }
        }

        private void ModeChanged()
        {
            var m = Wizard.Choice(ModeId);
            _case.SetMode(_shown, m == ModeRegression ? TDepMode.Regression : m == ModeCoefficients ? TDepMode.Coefficients : TDepMode.Estimate);
            if (m == ModeEstimate)
            {
                // the engine estimates the property; the ideal gas heat capacity and the solid density get their own estimates
                if (_shown != TDepProperty.IdealGasCp && _shown != TDepProperty.SolidDensity)
                    CompoundBuilder.SetEquation(_case.cp, _shown, "", CompoundBuilder.Coefficients(_case.cp, _shown));
                else
                {
                    CompoundBuilder.SetEquation(_case.cp, _shown, "", new double[5]);
                    Estimate();
                }
            }
            ShowProperty(_shown);
            Touch();
        }

        private void EquationChanged()
        {
            var eq = Wizard.Choice(EquationId);
            if (eq == ExpressionEquation) eq = (Wizard.Text(ExpressionId) ?? "").Trim();
            if (string.IsNullOrEmpty(eq)) return;
            CompoundBuilder.SetEquation(_case.cp, _shown, eq, CompoundBuilder.Coefficients(_case.cp, _shown));
            Touch();
        }

        private void CoefficientsChanged()
        {
            var t = Wizard.Table(CoefficientsId);
            if (t.Rows.Count == 0) return;
            var k = t.Rows[0].Select(o => o is double d && !double.IsNaN(d) ? d : 0.0).ToArray();
            CompoundBuilder.SetEquation(_case.cp, _shown, CompoundBuilder.Equation(_case.cp, _shown), k);
            Touch();
        }

        private void FitShown()
        {
            var r = CompoundBuilder.Fit(_case, _shown);
            CompoundBuilder.ApplyFit(_case, _shown, r);
            _fitNote = r.Message;
            FillCoefficients();
            Touch();
        }

        private string EstimateText()
        {
            switch (_shown)
            {
                case TDepProperty.IdealGasCp:
                    return CompoundBuilder.Equation(_case.cp, _shown) == "4"
                        ? L10n.T("The creator estimates the ideal gas heat capacity from the Joback groups.")
                        : L10n.T("Without groups, the engine takes a constant ideal gas heat capacity. Give the compound groups or type the coefficients.");
                case TDepProperty.SolidDensity:
                    return L10n.T("The creator estimates the solid density from the liquid density at the melting point.");
                default:
                    var blk = CompoundPropertyDescriptors.BlockByKey(CompoundBuilder.BlockKey(_shown));
                    return blk?.NoEquationBehaviour ?? "";
            }
        }

        private string ValidateTDep()
        {
            foreach (TDepProperty p in Enum.GetValues(typeof(TDepProperty)))
            {
                var mode = _case.Mode(p);
                if (mode == TDepMode.Coefficients && CompoundEquationCatalog.IsNotDefined(CompoundBuilder.Equation(_case.cp, p)))
                    return L10n.T("Pick the equation of the {0}, or let the engine estimate it.", CompoundBuilder.PropertyName(p).ToLowerInvariant());
                if (mode == TDepMode.Regression && _case.Data(p).Count < CompoundBuilder.MinimumPoints(p))
                    return L10n.T("Enter at least {0} points of the {1}, or let the engine estimate it.", CompoundBuilder.MinimumPoints(p), CompoundBuilder.PropertyName(p).ToLowerInvariant());
            }
            return null;
        }

        /// <summary>A copy of the compound of the study, as the engine evaluates it, for the charts.</summary>
        private ConstantProperties Preview()
        {
            var cp = CompoundEditor.BeginEdit(_case.cp);
            cp.OriginalDB = "User";
            CompoundBuilder.FinishCompound(cp, _case.Filename);
            return cp;
        }

        private WizardChart PropertyChart()
        {
            var chart = new WizardChart { EmptyText = L10n.T("The property can't be calculated yet. Give the compound its constants first.") };
            var blk = CompoundPropertyDescriptors.BlockByKey(CompoundBuilder.BlockKey(_shown));
            if (blk == null) return chart;
            var (unit, _) = ValueUnit(_shown);
            chart.XTitle = L10n.T("Temperature ({0})", TUnit);
            chart.YTitle = L10n.T("{0} ({1})", CompoundBuilder.PropertyName(_shown), unit);
            var data = _case.Data(_shown);
            var f = StoredFactor(_shown);
            var cp = Preview();
            double tmin, tmax;
            if (data.Count > 0 && Wizard.Choice(ModeId) == ModeRegression)
            {
                tmin = data.Min(d => d[0]);
                tmax = data.Max(d => d[0]);
                var pad = Math.Max(1.0, (tmax - tmin) * 0.05);
                tmin -= pad;
                tmax += pad;
            }
            else
            {
                var range = blk.DefaultRange(cp);
                tmin = range.Tmin;
                tmax = range.Tmax;
            }
            if (!(tmax > tmin) || tmin <= 0) return chart;
            try
            {
                var curve = blk.Sample(cp, tmin, tmax, 60).Where(pt => !double.IsNaN(pt.Y) && !double.IsInfinity(pt.Y)).ToList();
                chart.AddSeries(L10n.T("Compound"), curve.Select(pt => Converter.ConvertFromSI(TUnit, pt.T)), curve.Select(pt => Converter.ConvertFromSI(unit, pt.Y)));
            }
            catch
            {
            }
            if (data.Count > 0 && Wizard.Choice(ModeId) == ModeRegression)
                chart.AddSeries(L10n.T("Measured points"), data.Select(d => Converter.ConvertFromSI(TUnit, d[0])), data.Select(d => Converter.ConvertFromSI(unit, d[1] / f)), WizardSeriesStyle.Points);
            return chart;
        }

        // ---------------------------------------------------------------------
        // Review
        // ---------------------------------------------------------------------

        private void EnterReview()
        {
            Estimate();
            try
            {
                _built = CompoundBuilder.Build(CopyOfStudy());
            }
            catch (Exception ex)
            {
                _built = null;
                var t0 = Wizard.Table(IssuesId);
                t0.Rows.Clear();
                t0.Rows.Add(new object[] { "error", L10n.T("The compound couldn't be built: {0}", ex.Message) });
                t0.RowsChanged();
                return;
            }
            var t = Wizard.Table(IssuesId);
            t.Rows.Clear();
            foreach (var i in CompoundBuilder.Check(_case, _built))
                t.Rows.Add(new object[] { i.Severity == CompoundIssueSeverity.Warning ? "warning" : "info", i.Message });
            if (t.Rows.Count == 0) t.Rows.Add(new object[] { "info", L10n.T("The checks didn't find anything odd.") });
            t.RowsChanged();
        }

        /// <summary>A copy of the study through its JSON, so that building the compound for the review leaves the study as it is.</summary>
        private CompoundCreatorCase CopyOfStudy()
        {
            var c = JsonConvert.DeserializeObject<CompoundCreatorCase>(CompoundStudyFile.ToJson(_case));
            c.Normalize();
            return c;
        }

        private string SummaryText()
        {
            var cp = _built;
            if (cp == null) return "";
            var sb = new StringBuilder();
            sb.AppendLine(L10n.T("Name: {0}", cp.Name));
            if (!string.IsNullOrEmpty(cp.Formula)) sb.AppendLine(L10n.T("Formula: {0}", cp.Formula));
            sb.AppendLine(L10n.T("Molar weight: {0} kg/kmol", Fmt(cp.Molar_Weight, "0.###")));
            if (_case.Kind == CompoundKinds.Molecule || _case.Kind == CompoundKinds.BlackOil)
            {
                sb.AppendLine(L10n.T("Normal boiling point: {0} {1}", Fmt(Converter.ConvertFromSI(TUnit, cp.Normal_Boiling_Point), "0.##"), TUnit));
                sb.AppendLine(L10n.T("Critical point: {0} {1}, {2} {3}", Fmt(Converter.ConvertFromSI(TUnit, cp.Critical_Temperature), "0.##"), TUnit,
                                     Fmt(Converter.ConvertFromSI(PUnit, cp.Critical_Pressure), "0.####"), PUnit));
                sb.AppendLine(L10n.T("Acentric factor: {0}", Fmt(cp.Acentric_Factor, "0.####")));
            }
            if (IsMolecule)
            {
                foreach (TDepProperty p in Enum.GetValues(typeof(TDepProperty)).Cast<TDepProperty>().OrderBy(PropertyOrder))
                {
                    var eq = CompoundBuilder.Equation(cp, p);
                    string how;
                    if (CompoundEquationCatalog.IsNotDefined(eq)) how = L10n.T("estimated by the engine");
                    else if (_case.Mode(p) == TDepMode.Regression) how = L10n.T("equation {0}, fitted to {1} points", eq, _case.Data(p).Count);
                    else if (_case.Mode(p) == TDepMode.Estimate) how = L10n.T("equation {0}, estimated", eq);
                    else how = L10n.T("equation {0}", eq);
                    sb.AppendLine(L10n.T("{0}: {1}", CompoundBuilder.PropertyName(p), how));
                }
            }
            return sb.ToString().TrimEnd();
        }

        private WizardChart CompareChart()
        {
            var chart = new WizardChart { EmptyText = L10n.T("Pick a compound to compare the curves of the property shown in the previous step.") };
            var name = Wizard.Pick(CompareId)?.Value;
            if (name == null || Compounds == null || !Compounds.TryGetValue(name, out var other) || _built == null) return chart;
            var blk = CompoundPropertyDescriptors.BlockByKey(CompoundBuilder.BlockKey(_shown));
            if (blk == null) return chart;
            var (unit, _) = ValueUnit(_shown);
            chart.Title = CompoundBuilder.PropertyName(_shown);
            chart.XTitle = L10n.T("Temperature ({0})", TUnit);
            chart.YTitle = L10n.T("{0} ({1})", CompoundBuilder.PropertyName(_shown), unit);
            var r1 = blk.DefaultRange(_built);
            var r2 = blk.DefaultRange(other);
            var tmin = Math.Min(r1.Tmin, r2.Tmin);
            var tmax = Math.Max(r1.Tmax, r2.Tmax);
            foreach (var (cp, title) in new[] { ((ICompoundConstantProperties)_built, _built.Name), (other, other.Name) })
            {
                try
                {
                    var curve = blk.Sample(cp, tmin, tmax, 60).Where(pt => !double.IsNaN(pt.Y) && !double.IsInfinity(pt.Y)).ToList();
                    chart.AddSeries(title, curve.Select(pt => Converter.ConvertFromSI(TUnit, pt.T)), curve.Select(pt => Converter.ConvertFromSI(unit, pt.Y)));
                }
                catch
                {
                }
            }
            return chart;
        }

        // ---------------------------------------------------------------------
        // Use
        // ---------------------------------------------------------------------

        private void EnterUse()
        {
            var name = string.IsNullOrWhiteSpace(_case.cp.Name) ? "compound" : _case.cp.Name.Trim();
            // a biomass and a black oil are kept for the next sessions by default, as their older creators did
            if (!_useEntered)
            {
                ((WizardCheckField)Wizard.Field(KeepId)).Value = _case.Kind == CompoundKinds.Biomass || _case.Kind == CompoundKinds.BlackOil;
                ((WizardCheckField)Wizard.Field(SaveStudyId)).Value = !string.IsNullOrEmpty(_case.Filename) && _case.Kind == CompoundKinds.Molecule;
                if (Flowsheet == null && !Wizard.Checked(KeepId)) ((WizardCheckField)Wizard.Field(SaveJsonId)).Value = true;
                _useEntered = true;
            }
            var dir = !string.IsNullOrEmpty(_case.Filename) ? Path.GetDirectoryName(_case.Filename) : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (string.IsNullOrWhiteSpace(Wizard.Text(JsonOutId))) ((WizardFileField)Wizard.Field(JsonOutId)).Value = Path.Combine(dir ?? "", name + ".json");
            if (string.IsNullOrWhiteSpace(Wizard.Text(StudyFileId)))
                ((WizardFileField)Wizard.Field(StudyFileId)).Value = !string.IsNullOrEmpty(_case.Filename) && _case.Filename.EndsWith(".dwcsd2", StringComparison.OrdinalIgnoreCase)
                    ? _case.Filename : Path.Combine(dir ?? "", name + ".dwcsd2");
        }

        private bool _useEntered;

        /// <summary>The folder from which DWSIM loads the compounds of the user every time it starts.</summary>
        public static string AdditionalCompoundsFolder() => Path.Combine(DWSIM.SharedClasses.Utility.GetDwsimRootDirectory(), "addcomps");

        private string Finish()
        {
            Report.Clear();
            try
            {
                Estimate();
                var cp = CompoundBuilder.Build(_case);
                Result = cp;
                if (Wizard.Checked(AddToSimulationId) && Flowsheet != null)
                {
                    AddedToSimulation = CompoundEditor.ImportCompound(Flowsheet, cp);
                    Report.Add(L10n.T("{0} is in the simulation.", cp.Name));
                }
                if (Wizard.Checked(SaveJsonId))
                {
                    var path = Wizard.Text(JsonOutId);
                    CompoundEditor.SaveToJson(cp, path);
                    Report.Add(L10n.T("The compound was saved to {0}.", path));
                }
                if (Wizard.Checked(SaveDatabaseId) && (IsMolecule || _case.Kind == CompoundKinds.Solid))
                {
                    var path = Wizard.Text(DatabaseFileId);
                    var copy = CompoundEditor.BeginEdit(cp);
                    // the UNIFAC models can't use a compound whose Joback groups the user added by hand, as in the classic creator
                    if (CompoundBuilder.AddedJoback(_case).Any(n => n > 0))
                    {
                        copy.UNIFACGroups.Clear();
                        copy.MODFACGroups.Clear();
                        copy.NISTMODFACGroups.Clear();
                    }
                    using (var ms = new MemoryStream())
                    {
                        if (File.Exists(path)) using (var fs = File.OpenRead(path)) fs.CopyTo(ms);
                        ms.Position = 0;
                        DWSIM.Thermodynamics.Databases.UserDB.AddCompounds(new ICompoundConstantProperties[] { copy }, ms, true);
                        File.WriteAllBytes(path, ms.ToArray());
                    }
                    _case.database = path;
                    Report.Add(L10n.T("The compound was added to the database {0}.", path));
                }
                if (Wizard.Checked(KeepId))
                {
                    var dir = AdditionalCompoundsFolder();
                    Directory.CreateDirectory(dir);
                    var path = Path.Combine(dir, cp.Name + ".json");
                    CompoundEditor.SaveToJson(cp, path);
                    Report.Add(L10n.T("DWSIM will load the compound every time it starts, from {0}.", path));
                }
                if (Wizard.Checked(SaveStudyId))
                {
                    var path = Wizard.Text(StudyFileId);
                    CompoundStudyFile.Save(_case, path);
                    Report.Add(L10n.T("The study was saved to {0}.", path));
                }
            }
            catch (Exception ex)
            {
                return L10n.T("Finish couldn't complete: {0}", ex.Message);
            }
            _kept = true;
            return null;
        }

        /// <summary>The study as the wizard holds it now, for the Save command of the main window.</summary>
        public CompoundCreatorCase ToCase()
        {
            Estimate();
            return _case;
        }
    }
}
