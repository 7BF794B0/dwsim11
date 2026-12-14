//    The calculations of the Compound Creator: estimates from the groups and fits of the temperature-dependent properties.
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
using DWSIM.Localization;
using DWSIM.Thermodynamics.BaseClasses;
using DWSIM.Thermodynamics.CompoundEditing;
using DWSIM.Thermodynamics.PropertyPackages.Auxiliary;
using DWSIM.Thermodynamics.Utilities.Hypos.Methods;
using DWSIM.Thermodynamics.Utilities.Biomass;
using DWSIM.Thermodynamics.Utilities.BlackOil;
using DWSIM.Thermodynamics.Utilities.PetroleumCharacterization;
using Newtonsoft.Json;

namespace DWSIM.Automation.DynamicRunner.CompoundCreator
{
    /// <summary>A group of a group-contribution method, as the structure tables list it.</summary>
    public sealed class GroupInfo
    {
        /// <summary>The key of the group in the compound (the subgroup number), or the index in the Joback table.</summary>
        public string Id = "";
        public string MainGroup = "";
        public string Name = "";
        public string Example = "";
        public double R, Q;
    }

    /// <summary>The result of fitting an equation to the points of a property.</summary>
    public sealed class FitResult
    {
        public bool Succeeded;
        public string Equation = "";
        public double[] Coefficients = new double[5];
        /// <summary>The sum of the squared residuals that the optimizer reports.</summary>
        public double SumOfSquares = double.NaN;
        public int Iterations;
        /// <summary>The mean of the absolute relative deviations, in %.</summary>
        public double AARD = double.NaN;
        /// <summary>The largest absolute relative deviation, in %.</summary>
        public double MaxARD = double.NaN;
        public string Message = "";
    }

    /// <summary>A problem that the creator finds in the compound, in plain words.</summary>
    public sealed class CreatorIssue
    {
        public CompoundIssueSeverity Severity;
        public string Key = "";
        public string Message = "";
    }

    /// <summary>
    /// The calculations of the Compound Creator, without any window: the Joback and UNIFAC estimates, the fits of the
    /// temperature-dependent properties and the compound that the study gives. The estimates follow the classic
    /// creator: a value whose Calc flag is set is estimated, and the other values stay as the user typed them and feed
    /// the estimates that depend on them.
    /// </summary>
    public static class CompoundBuilder
    {
        public const string OriginEstimated = "estimated";
        public const string OriginEntered = "entered";

        private static readonly Lazy<Joback> _joback = new Lazy<Joback>(() => new Joback());
        private static readonly Lazy<List<GroupInfo>> _unifac = new Lazy<List<GroupInfo>>(LoadUnifac);
        private static readonly Lazy<List<GroupInfo>> _modfac = new Lazy<List<GroupInfo>>(LoadModfac);
        private static readonly Lazy<List<GroupInfo>> _nist = new Lazy<List<GroupInfo>>(LoadNist);
        private static readonly Lazy<List<GroupInfo>> _jobackTable = new Lazy<List<GroupInfo>>(LoadJoback);

        /// <summary>The Joback method of the engine, with its tables.</summary>
        public static Joback Joback => _joback.Value;

        public static IReadOnlyList<GroupInfo> UnifacGroups => _unifac.Value;
        public static IReadOnlyList<GroupInfo> ModfacGroups => _modfac.Value;
        public static IReadOnlyList<GroupInfo> NistModfacGroups => _nist.Value;
        public static IReadOnlyList<GroupInfo> JobackGroups => _jobackTable.Value;

        /// <summary>The symbols of the elements, in the order of the table of elements.</summary>
        public static IReadOnlyList<string> ElementSymbols => Joback.JElements.Keys.ToList();

        // ---------------------------------------------------------------------
        // Group tables
        // ---------------------------------------------------------------------

        private static List<GroupInfo> LoadUnifac()
        {
            var list = new List<GroupInfo>();
            foreach (var line in Joback.UNIFACLines)
            {
                var f = line.Split(',');
                if (f.Length < 9) continue;
                list.Add(new GroupInfo
                {
                    Id = f[1].Trim(),
                    MainGroup = f[2].Trim(),
                    Name = f[3].Trim(),
                    R = ParseInvariant(f[4]),
                    Q = ParseInvariant(f[5]),
                    Example = f[6].Trim()
                });
            }
            return list;
        }

        private static IEnumerable<string> ResourceLines(string name)
        {
            using (var s = typeof(Joback).Assembly.GetManifestResourceStream(name))
            {
                if (s == null) yield break;
                using (var r = new StreamReader(s))
                {
                    string line;
                    while ((line = r.ReadLine()) != null) yield return line;
                }
            }
        }

        private static List<GroupInfo> LoadModfac()
        {
            var list = new List<GroupInfo>();
            foreach (var line in ResourceLines("DWSIM.Thermodynamics.modfac.txt").Skip(1))
            {
                var f = line.Split(';');
                if (f.Length < 7) continue;
                list.Add(new GroupInfo { Id = f[3].Trim(), MainGroup = f[1].Trim(), Name = f[2].Trim(), R = ParseInvariant(f[4]), Q = ParseInvariant(f[5]), Example = f[6].Trim() });
            }
            return list;
        }

        private static List<GroupInfo> LoadNist()
        {
            var list = new List<GroupInfo>();
            var main = "";
            foreach (var line in ResourceLines("DWSIM.Thermodynamics.NIST-MODFAC_RiQi.txt").Skip(2))
            {
                var f = line.Split('\t');
                if (f.Length == 0 || f[0].Trim().Length == 0) continue;
                if (f[0].StartsWith("("))
                {
                    var p = f[0].Trim().Split(')');
                    main = p.Length > 1 ? p[1].Trim() : "";
                    continue;
                }
                if (f.Length < 5) continue;
                list.Add(new GroupInfo { Id = f[0].Trim(), MainGroup = main, Name = f[1].Trim(), R = ParseInvariant(f[2]), Q = ParseInvariant(f[3]), Example = f[4].Trim() });
            }
            return list;
        }

        private static List<GroupInfo> LoadJoback()
        {
            var list = new List<GroupInfo>();
            var type = "";
            var index = 0;
            foreach (var line in Joback.JOBACKlines.Skip(1))
            {
                var f = line.Split(';');
                if (f.Length < 2) continue;
                if (f[0].Trim() == "X") { type = f[1].Trim(); continue; }
                list.Add(new GroupInfo { Id = index.ToString(CultureInfo.InvariantCulture), MainGroup = type, Name = f[1].Trim() });
                index++;
            }
            return list;
        }

        private static double ParseInvariant(string s)
        {
            return double.TryParse((s ?? "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : 0.0;
        }

        // ---------------------------------------------------------------------
        // Groups of the compound
        // ---------------------------------------------------------------------

        /// <summary>The counts of the UNIFAC subgroups of the compound, in the order of <see cref="UnifacGroups"/>.</summary>
        public static int[] UnifacCounts(ConstantProperties cp)
        {
            var groups = UnifacGroups;
            var counts = new int[groups.Count];
            if (cp?.UNIFACGroups == null) return counts;
            for (var i = 0; i < groups.Count; i++)
                counts[i] = CountOf(cp.UNIFACGroups, groups[i].Id);
            return counts;
        }

        /// <summary>The count of a group in a group list of the compound, whose keys may be numbers or texts.</summary>
        public static int CountOf(SortedList groups, string id)
        {
            if (groups == null) return 0;
            foreach (DictionaryEntry e in groups)
            {
                if (string.Equals(Convert.ToString(e.Key, CultureInfo.InvariantCulture), id, StringComparison.Ordinal))
                    return Convert.ToInt32(e.Value, CultureInfo.InvariantCulture);
            }
            return 0;
        }

        /// <summary>Sets the count of a group, and takes the group out when the count is zero.</summary>
        public static void SetCount(SortedList groups, string id, int count)
        {
            var key = groups.Keys.Cast<object>().FirstOrDefault(k => string.Equals(Convert.ToString(k, CultureInfo.InvariantCulture), id, StringComparison.Ordinal));
            if (key != null) groups.Remove(key);
            if (count != 0) groups[id] = count;
        }

        /// <summary>The Joback groups that the UNIFAC subgroups of the compound give, in the order of <see cref="JobackGroups"/>.</summary>
        public static int[] JobackFromUnifac(ConstantProperties cp)
        {
            return Joback.GetJCFromUNIFAC(UnifacCounts(cp));
        }

        /// <summary>The Joback groups that the user added, in the order of <see cref="JobackGroups"/>.</summary>
        public static int[] AddedJoback(CompoundCreatorCase c)
        {
            var counts = new int[JobackGroups.Count];
            foreach (var g in c.JobackGroups ?? new List<int[]>())
                if (g != null && g.Length > 1 && g[0] >= 0 && g[0] < counts.Length) counts[g[0]] += g[1];
            return counts;
        }

        /// <summary>
        /// The Joback groups of the compound: those of the SMILES when the study has them, or else those of the UNIFAC
        /// subgroups, and those the user added.
        /// </summary>
        public static int[] JobackCounts(CompoundCreatorCase c)
        {
            int[] fromUnifac;
            if (c.StructureJoback != null && c.StructureJoback.Count > 0)
            {
                fromUnifac = new int[JobackGroups.Count];
                foreach (var g in c.StructureJoback)
                    if (g != null && g.Length > 1 && g[0] >= 0 && g[0] < fromUnifac.Length) fromUnifac[g[0]] += g[1];
            }
            else fromUnifac = JobackFromUnifac(c.cp);
            var added = AddedJoback(c);
            return fromUnifac.Select((n, i) => n + (i < added.Length ? added[i] : 0)).ToArray();
        }

        /// <summary>
        /// The atoms of the compound: those of the Joback groups, those the user added, and those of the UNIFAC subgroups
        /// that don't map to Joback groups (silanes, for example). <paramref name="special"/> is True when the user added
        /// atoms or a UNIFAC subgroup like that is present, because then the Joback estimates don't apply.
        /// </summary>
        public static Dictionary<string, int> AtomCounts(CompoundCreatorCase c, out bool special)
        {
            special = false;
            var acl = Joback.GetAtomCountList(JobackCounts(c));
            var symbols = ElementSymbols;
            foreach (var a in c.AdditionalAtoms ?? new List<int[]>())
            {
                if (a == null || a.Length < 2 || a[1] <= 0 || a[0] < 0 || a[0] >= symbols.Count) continue;
                special = true;
                var sy = symbols[a[0]];
                acl[sy] = (acl.TryGetValue(sy, out var n) ? n : 0) + a[1];
            }
            var counts = UnifacCounts(c.cp);
            for (var i = 0; i < counts.Length && i < Joback.UNIFACLines.Count; i++)
            {
                if (counts[i] <= 0) continue;
                var f = Joback.UNIFACLines[i].Split(',');
                var s = f.Length > 9 ? f[9].Trim() : "";
                if (s.Length == 0) continue;
                special = true;
                foreach (var part in s.Split('/'))
                {
                    var p = part.Split(':');
                    if (p.Length < 2 || p[0].Trim().Length == 0) continue;
                    var n = int.Parse(p[1], CultureInfo.InvariantCulture) * counts[i];
                    acl[p[0].Trim()] = (acl.TryGetValue(p[0].Trim(), out var m) ? m : 0) + n;
                }
            }
            return acl;
        }

        /// <summary>What the SMILES gave: the models whose groups cover the whole molecule, and the atoms left out.</summary>
        public sealed class StructureResult
        {
            public bool Unifac, Modfac, NistModfac, Joback;
            public List<string> Unmatched = new List<string>();
            public bool Any => Unifac || Modfac || NistModfac || Joback;
        }

        /// <summary>
        /// Splits the SMILES of the compound into the groups of UNIFAC, of the two modified UNIFAC models and of Joback,
        /// and puts them in the study in place of the groups it had. A model whose groups don't cover the whole
        /// molecule is left empty.
        /// </summary>
        public static StructureResult GroupsFromSmiles(CompoundCreatorCase c)
        {
            var r = new StructureResult();
            var cp = c.cp;
            var smiles = (cp.SMILES ?? "").Trim();
            if (smiles.Length == 0) return r;
            cp.UNIFACGroups.Clear();
            cp.MODFACGroups.Clear();
            cp.NISTMODFACGroups.Clear();
            c.StructureJoback.Clear();
            var unifac = DWSIM.PureCompoundData.Fragmentation.SmilesFragmenter.Fragment(smiles, DWSIM.PureCompoundData.Fragmentation.GroupDefinitions.Unifac);
            if (unifac != null && unifac.IsComplete && unifac.Groups.Count > 0)
            {
                var map = GroupIdMap.Unifac();
                if (unifac.Groups.Keys.All(map.ContainsKey))
                {
                    PureCompoundImporter.AddGroups(unifac.Groups.ToDictionary(kv => kv.Key, kv => kv.Value), map, cp.UNIFACGroups);
                    r.Unifac = cp.UNIFACGroups.Count > 0;
                }
            }
            if (unifac != null) r.Unmatched.AddRange(unifac.Unmatched);
            var dortmund = DWSIM.PureCompoundData.Fragmentation.SmilesFragmenter.Fragment(smiles, DWSIM.PureCompoundData.Fragmentation.GroupDefinitions.Dortmund);
            if (dortmund != null && dortmund.IsComplete && dortmund.Groups.Count > 0)
            {
                var groups = dortmund.Groups.ToDictionary(kv => kv.Key, kv => kv.Value);
                if (groups.Keys.All(GroupIdMap.Dortmund().ContainsKey))
                {
                    PureCompoundImporter.AddGroups(groups, GroupIdMap.Dortmund(), cp.MODFACGroups);
                    r.Modfac = cp.MODFACGroups.Count > 0;
                }
                if (groups.Keys.All(GroupIdMap.NistMfac().ContainsKey))
                {
                    PureCompoundImporter.AddGroups(groups, GroupIdMap.NistMfac(), cp.NISTMODFACGroups);
                    r.NistModfac = cp.NISTMODFACGroups.Count > 0;
                }
            }
            var joback = DWSIM.PureCompoundData.Fragmentation.SmilesFragmenter.Fragment(smiles, DWSIM.PureCompoundData.Fragmentation.GroupDefinitions.Joback);
            var order = PureCompoundImporter.JobackGroupOrder;
            if (joback != null && joback.IsComplete && joback.Groups.Count > 0 && joback.Groups.Keys.All(k => Array.IndexOf(order, k) >= 0)
                && order.Length == JobackGroups.Count)
            {
                foreach (var g in joback.Groups) c.StructureJoback.Add(new[] { Array.IndexOf(order, g.Key), g.Value });
                r.Joback = true;
            }
            r.Unmatched = r.Unmatched.Distinct().ToList();
            return r;
        }

        /// <summary>The formula of an atom count list, in the order of the list.</summary>
        public static string Formula(Dictionary<string, int> atoms)
        {
            return string.Concat(atoms.Where(a => a.Value > 0).Select(a => a.Key + (a.Value > 1 ? a.Value.ToString(CultureInfo.InvariantCulture) : "")));
        }

        // ---------------------------------------------------------------------
        // Estimates of the constants
        // ---------------------------------------------------------------------

        /// <summary>
        /// Estimates the constants whose Calc flag is set, from the groups of the compound, and the values that depend
        /// on the others (the acentric factor, the Chao-Seader parameters). Returns the keys of the values it set.
        /// </summary>
        public static List<string> EstimateConstants(CompoundCreatorCase c)
        {
            c.Normalize();
            var cp = c.cp;
            var set = new List<string>();
            Action<string> mark = key => { set.Add(key); c.Origins[key] = OriginEstimated; };

            var jgd = JobackCounts(c);
            var gc = jgd.Sum();
            var atoms = AtomCounts(c, out var special);

            if (atoms.Count > 0)
            {
                cp.Formula = Formula(atoms);
                cp.Elements = new SortedList();
                foreach (var a in atoms) cp.Elements[a.Key] = a.Value;
                if (c.CalcMW) { cp.Molar_Weight = Joback.CalcMW(atoms); mark("Molar_Weight"); }
            }
            var mm = cp.Molar_Weight;

            if (c.IgnoreUnsupportedGroups) special = false;
            var fromGroups = gc > 0 && !special;

            if (fromGroups)
            {
                if (c.CalcNBP) { cp.Normal_Boiling_Point = Joback.CalcTb(jgd); cp.NBP = cp.Normal_Boiling_Point; mark("Normal_Boiling_Point"); }
                var tb = cp.Normal_Boiling_Point > 0 ? cp.Normal_Boiling_Point : -1;
                if (tb > 0)
                {
                    if (c.CalcTC) { cp.Critical_Temperature = Joback.CalcTc(tb, jgd); mark("Critical_Temperature"); }
                }
                else if (c.CalcTC) cp.Critical_Temperature = 0;
                if (c.CalcPC) { cp.Critical_Pressure = Joback.CalcPc(jgd); mark("Critical_Pressure"); }
                var tc = cp.Critical_Temperature > 0 && tb > 0 ? cp.Critical_Temperature : -1;
                var pc = cp.Critical_Pressure > 0 ? cp.Critical_Pressure : -1;
                if (tc > 0 && pc > 0)
                {
                    var z = pc * Joback.CalcVc(jgd) / tc / 8.314 / 1000;
                    if (c.CalcZC) { cp.Critical_Compressibility = z; mark("Critical_Compressibility"); }
                    if (c.CalcZRA) { cp.Z_Rackett = z; mark("Z_Rackett"); }
                }
                else
                {
                    if (c.CalcZC) cp.Critical_Compressibility = 0;
                    if (c.CalcZRA) cp.Z_Rackett = 0;
                }
                if (mm > 0)
                {
                    if (c.CalcHF) { cp.IG_Enthalpy_of_Formation_25C = Joback.CalcDHf(jgd) / mm; mark("IG_Enthalpy_of_Formation_25C"); }
                    if (c.CalcGF) { cp.IG_Gibbs_Energy_of_Formation_25C = Joback.CalcDGf(jgd) / mm; mark("IG_Gibbs_Energy_of_Formation_25C"); }
                }
                if (c.CalcMP) { cp.TemperatureOfFusion = Joback.CalcTf(jgd); mark("TemperatureOfFusion"); }
                if (c.CalcEM) { cp.EnthalpyOfFusionAtTf = Joback.CalcHf(jgd); mark("EnthalpyOfFusionAtTf"); }
                if (c.Mode(TDepProperty.IdealGasCp) == TDepMode.Estimate)
                {
                    // Joback gives J/(mol.K); equation 4 takes J/(kmol.K)
                    cp.IdealgasCpEquation = "4";
                    cp.Ideal_Gas_Heat_Capacity_Const_A = Joback.CalcCpA(jgd) * 1000;
                    cp.Ideal_Gas_Heat_Capacity_Const_B = Joback.CalcCpB(jgd) * 1000;
                    cp.Ideal_Gas_Heat_Capacity_Const_C = Joback.CalcCpC(jgd) * 1000;
                    cp.Ideal_Gas_Heat_Capacity_Const_D = Joback.CalcCpD(jgd) * 1000;
                    cp.Ideal_Gas_Heat_Capacity_Const_E = 0;
                    set.Add("IdealgasCpEquation");
                }
                // the UNIQUAC volume and area of the molecule are the sums of those of its UNIFAC groups
                var counts = UnifacCounts(cp);
                if (counts.Sum() > 0 && cp.UNIQUAC_R == 0 && cp.UNIQUAC_Q == 0)
                {
                    cp.UNIQUAC_R = counts.Select((n, i) => n * UnifacGroups[i].R).Sum();
                    cp.UNIQUAC_Q = counts.Select((n, i) => n * UnifacGroups[i].Q).Sum();
                    mark("UNIQUAC_R");
                    mark("UNIQUAC_Q");
                }
            }
            else if (gc > 0 || atoms.Count > 0)
            {
                // the groups can't give the estimates: the values that would come from them are left empty
                if (c.CalcNBP) cp.Normal_Boiling_Point = 0;
                if (c.CalcTC) cp.Critical_Temperature = 0;
                if (c.CalcPC) cp.Critical_Pressure = 0;
                if (c.CalcZC) cp.Critical_Compressibility = 0;
                if (c.CalcZRA) cp.Z_Rackett = 0;
                if (c.CalcHF) cp.IG_Enthalpy_of_Formation_25C = 0;
                if (c.CalcGF) cp.IG_Gibbs_Energy_of_Formation_25C = 0;
                if (c.CalcMP) cp.TemperatureOfFusion = 0;
                if (c.CalcEM) cp.EnthalpyOfFusionAtTf = 0;
                if (c.Mode(TDepProperty.IdealGasCp) == TDepMode.Estimate) cp.IdealgasCpEquation = "";
            }

            // what depends on the other constants, with or without groups
            double tbv = cp.Normal_Boiling_Point, tcv = cp.Critical_Temperature, pcv = cp.Critical_Pressure;
            var w = -1.0;
            if (tbv > 0 && tcv > 0 && pcv > 0 && tbv < tcv)
            {
                var tr = tbv / tcv;
                var wlk = (-Math.Log(pcv / 100000) - 5.92714 + 6.09648 / tr + 1.28862 * Math.Log(tr) - 0.169347 * Math.Pow(tr, 6)) /
                          (15.2518 - 15.6875 / tr - 13.4721 * Math.Log(tr) + 0.43577 * Math.Pow(tr, 6));
                if (c.CalcAF) { cp.Acentric_Factor = wlk; mark("Acentric_Factor"); }
                w = cp.Acentric_Factor;
            }
            else if (c.CalcAF && fromGroups) cp.Acentric_Factor = 0;
            else if (cp.Acentric_Factor != 0) w = cp.Acentric_Factor;

            if (c.CalcCSAF && (fromGroups || w > 0)) { cp.Chao_Seader_Acentricity = w > 0 ? w : 0; if (w > 0) mark("Chao_Seader_Acentricity"); }

            if (tcv > 0 && pcv > 0 && tbv > 0 && mm > 0 && w > 0)
            {
                var hvb = new HYP().DHvb_Vetere(tcv, pcv, tbv) / mm;
                var rho = PROPS.liq_dens_rackett(tbv, tcv, pcv, w, mm);
                if (c.CalcCSSP) { cp.Chao_Seader_Solubility_Parameter = Math.Pow((hvb * mm - 8.314 * tbv) * 238.846 * rho / mm / 1000000.0, 0.5); mark("Chao_Seader_Solubility_Parameter"); }
                if (c.CalcCSMV) { cp.Chao_Seader_Liquid_Molar_Volume = 1 / rho * mm / 1000 * 1000000.0; mark("Chao_Seader_Liquid_Molar_Volume"); }
            }
            else if (fromGroups)
            {
                if (c.CalcCSSP) cp.Chao_Seader_Solubility_Parameter = 0;
                if (c.CalcCSMV) cp.Chao_Seader_Liquid_Molar_Volume = 0;
            }

            // the solid density from the liquid density at the melting point, as the classic creator estimates it
            var tf = cp.TemperatureOfFusion;
            if (c.Mode(TDepProperty.SolidDensity) == TDepMode.Estimate && tf > 0 && tcv > 0 && pcv > 0 && w > 0 && mm > 0 && tf < tcv)
            {
                var rhoL = PROPS.liq_dens_rackett(tf, tcv, pcv, w, mm, cp.Z_Rackett, 101325, Convert.ToDouble(PROPS.Pvp_leekesler(tf, tcv, pcv, w)));
                var rhoS = rhoL * 1.0933 + 0.000037886 * rhoL * rhoL;
                cp.SolidDensityEquation = "2";
                cp.Solid_Density_Const_A = rhoS / mm + 0.005 * tf;
                cp.Solid_Density_Const_B = -0.005;
                cp.Solid_Density_Const_C = 0;
                cp.Solid_Density_Const_D = 0;
                cp.Solid_Density_Const_E = 0;
                set.Add("SolidDensityEquation");
            }

            return set;
        }

        // ---------------------------------------------------------------------
        // Fits of the temperature-dependent properties
        // ---------------------------------------------------------------------

        /// <summary>The fewest points that a fit takes.</summary>
        public static int MinimumPoints(TDepProperty p) => p == TDepProperty.LiquidDensity ? 3 : 2;

        /// <summary>
        /// Fits the equation of the classic creator to the points of a property: 101 for the vapor pressure and the
        /// liquid viscosity, 105 for the liquid density, and the polynomial 5 for the others. The points are those of
        /// the study, and the result isn't applied to the compound (see <see cref="ApplyFit"/>).
        /// </summary>
        public static FitResult Fit(CompoundCreatorCase c, TDepProperty p)
        {
            var r = new FitResult();
            var data = c.Data(p).Where(d => d != null && d.Length > 1 && !double.IsNaN(d[0]) && !double.IsNaN(d[1])).ToList();
            if (data.Count < MinimumPoints(p))
            {
                r.Message = L10n.T("Enter at least {0} points to fit the equation.", MinimumPoints(p));
                return r;
            }
            var cp = c.cp;
            var mw = cp.Molar_Weight;
            if ((p == TDepProperty.IdealGasCp || p == TDepProperty.LiquidCp || p == TDepProperty.SolidCp || p == TDepProperty.SolidDensity) && !(mw > 0))
            {
                r.Message = L10n.T("Enter the molar weight before you fit the heat capacity or the solid density.");
                return r;
            }
            var x = data.Select(d => d[0]).ToArray();
            // the units that the equations take
            double[] y;
            switch (p)
            {
                case TDepProperty.IdealGasCp: y = data.Select(d => d[1] * mw).ToArray(); break;          // kJ/(kmol.K)
                case TDepProperty.SolidCp: y = data.Select(d => d[1] * 1000).ToArray(); break;           // J/(kmol.K)
                default: y = data.Select(d => d[1]).ToArray(); break;
            }

            var lm = new LMFit();
            object[] obj;
            double[] coeffs;
            try
            {
                switch (p)
                {
                    case TDepProperty.VaporPressure:
                        {
                            coeffs = new[] { 25, 2000, -5.245, 0.0, 0.0 };
                            var est = LMFit.GetInitialEstimate(x, y, LMFit.FitType.Pvap);
                            if (est != null) coeffs = est;
                            obj = (object[])lm.GetCoeffs(x, y, (double[])coeffs.Clone(), LMFit.FitType.Pvap, 1e-10, 1e-10, 1e-10, 10000);
                            r.Equation = "101";
                            break;
                        }
                    case TDepProperty.IdealGasCp:
                        {
                            coeffs = new[] { 33.7, 0.249, 0.000253, -0.000000384, 0.000000000129 };
                            var est = LMFit.GetInitialEstimate(x, y, LMFit.FitType.Cp);
                            if (est != null) coeffs = est;
                            obj = (object[])lm.GetCoeffs(x, y, coeffs, LMFit.FitType.Cp, 1e-10, 1e-10, 1e-10, 10000);
                            r.Equation = "5";
                            break;
                        }
                    case TDepProperty.LiquidViscosity:
                        {
                            coeffs = new[] { -17.255, 1576, 0.86191, 0.0, 0.0 };
                            var est = LMFit.GetInitialEstimate(x, y, LMFit.FitType.LiqVisc);
                            if (est != null) coeffs = est;
                            obj = (object[])lm.GetCoeffs(x, y, coeffs, LMFit.FitType.LiqVisc, 1e-10, 1e-10, 1e-10, 10000);
                            r.Equation = "101";
                            break;
                        }
                    case TDepProperty.LiquidDensity:
                        {
                            coeffs = new[] { 1.0, 0.14056, 647.3, 1.0, 0.0 };
                            var tc = cp.Critical_Temperature;
                            var rhoc = cp.Molar_Weight / cp.Critical_Compressibility * 8.314 * tc / cp.Critical_Pressure * 1000;
                            if (!double.IsNaN(rhoc) && !double.IsInfinity(rhoc) && tc > 0)
                            {
                                var x1 = Math.Log(1 - data[0][0] / tc);
                                var x2 = Math.Log(1 - data[1][0] / tc);
                                var y1 = Math.Log(Math.Log(data[0][1] / rhoc));
                                var y2 = Math.Log(Math.Log(data[1][1] / rhoc));
                                var al = (y2 - y1) / (x2 - x1);
                                var bl = y1 - al * x1;
                                if (!double.IsNaN(al) && !double.IsNaN(bl))
                                {
                                    coeffs[3] = al;
                                    coeffs[2] = tc;
                                    coeffs[1] = 1 / Math.Exp(Math.Exp(bl));
                                    coeffs[0] = coeffs[1] * rhoc;
                                }
                            }
                            obj = (object[])lm.GetCoeffs(x, y, coeffs, LMFit.FitType.LiqDens, 0.00001, 0.00001, 0.00001, 10000);
                            r.Equation = "105";
                            break;
                        }
                    case TDepProperty.SolidDensity:
                        coeffs = new[] { 11, -0.005, 0.0, 0.0, 0.0 };
                        obj = (object[])lm.GetCoeffs(x, y, coeffs, LMFit.FitType.Cp, 1e-13, 1e-13, 1e-13, 10000);
                        r.Equation = "5";
                        break;
                    case TDepProperty.SolidCp:
                        coeffs = new[] { 0, 0.1, 0.0, 0.0, 0.0 };
                        obj = (object[])lm.GetCoeffs(x, y, coeffs, LMFit.FitType.Cp, 1e-10, 1e-10, 1e-10, 10000);
                        r.Equation = "5";
                        break;
                    default:
                        coeffs = new[] { 3, 0.01, 0.0001, 0.0, 0.0 };
                        obj = (object[])lm.GetCoeffs(x, y, coeffs, LMFit.FitType.Cp, 1e-10, 1e-10, 1e-10, 10000);
                        r.Equation = "5";
                        break;
                }
            }
            catch (Exception ex)
            {
                r.Message = L10n.T("The fit failed: {0}", ex.Message);
                return r;
            }

            var fitted = (double[])obj[0];
            var info = Convert.ToInt32(obj[1], CultureInfo.InvariantCulture);
            r.SumOfSquares = Convert.ToDouble(obj[2], CultureInfo.InvariantCulture);
            r.Iterations = Convert.ToInt32(obj[3], CultureInfo.InvariantCulture);

            // the coefficients in the units of a User compound
            var scale = 1.0;
            if (p == TDepProperty.IdealGasCp) scale = 1000;               // kJ/(kmol.K) to J/(kmol.K)
            else if (p == TDepProperty.LiquidCp) scale = 1000 * mw;       // kJ/(kg.K) to J/(kmol.K)
            r.Coefficients = new double[5];
            for (var i = 0; i < 5 && i < fitted.Length; i++) r.Coefficients[i] = fitted[i] * scale;

            // the classic creator kept the coefficients whatever the code of the optimizer, so a fit that stops at the
            // limit of iterations still counts when its coefficients are numbers; the message says so
            var ok = info > 0 && r.Coefficients.All(v => !double.IsNaN(v) && !double.IsInfinity(v));
            // the deviations of the fitted equation from the points
            var dev = new List<double>();
            for (var i = 0; i < x.Length; i++)
            {
                var calc = CompoundEquationCatalog.Evaluate(r.Equation, fitted[0], fitted.Length > 1 ? fitted[1] : 0, fitted.Length > 2 ? fitted[2] : 0,
                                                            fitted.Length > 3 ? fitted[3] : 0, fitted.Length > 4 ? fitted[4] : 0, x[i], cp.Critical_Temperature);
                if (y[i] != 0 && !double.IsNaN(calc)) dev.Add(Math.Abs(100 * (calc - y[i]) / y[i]));
            }
            if (dev.Count > 0) { r.AARD = dev.Average(); r.MaxARD = dev.Max(); }
            if (double.IsNaN(r.AARD) || double.IsInfinity(r.AARD)) ok = false;
            r.Succeeded = ok;
            if (!ok) r.Message = FitInfo(info);
            else if (info >= 1 && info <= 4) r.Message = L10n.T("The equation fits the {0} points with a mean deviation of {1} %.", x.Length, r.AARD.ToString("0.###", CultureInfo.CurrentCulture));
            else r.Message = L10n.T("The equation fits the {0} points with a mean deviation of {1} %. {2}", x.Length, r.AARD.ToString("0.###", CultureInfo.CurrentCulture), FitInfo(info));
            return r;
        }

        /// <summary>Puts the fitted equation and its coefficients in the compound.</summary>
        public static void ApplyFit(CompoundCreatorCase c, TDepProperty p, FitResult r)
        {
            c.SetFitStatus(p, r.Succeeded, r.Succeeded ? "" : r.Message);
            if (!r.Succeeded) return;
            SetEquation(c.cp, p, r.Equation, r.Coefficients);
        }

        /// <summary>Sets the equation and the five coefficients of a property of the compound.</summary>
        public static void SetEquation(ConstantProperties cp, TDepProperty p, string equation, double[] k)
        {
            double K(int i) => k != null && i < k.Length ? k[i] : 0.0;
            switch (p)
            {
                case TDepProperty.VaporPressure:
                    cp.VaporPressureEquation = equation;
                    cp.Vapor_Pressure_Constant_A = K(0); cp.Vapor_Pressure_Constant_B = K(1); cp.Vapor_Pressure_Constant_C = K(2);
                    cp.Vapor_Pressure_Constant_D = K(3); cp.Vapor_Pressure_Constant_E = K(4);
                    break;
                case TDepProperty.IdealGasCp:
                    cp.IdealgasCpEquation = equation;
                    cp.Ideal_Gas_Heat_Capacity_Const_A = K(0); cp.Ideal_Gas_Heat_Capacity_Const_B = K(1); cp.Ideal_Gas_Heat_Capacity_Const_C = K(2);
                    cp.Ideal_Gas_Heat_Capacity_Const_D = K(3); cp.Ideal_Gas_Heat_Capacity_Const_E = K(4);
                    break;
                case TDepProperty.LiquidViscosity:
                    cp.LiquidViscosityEquation = equation;
                    cp.Liquid_Viscosity_Const_A = K(0); cp.Liquid_Viscosity_Const_B = K(1); cp.Liquid_Viscosity_Const_C = K(2);
                    cp.Liquid_Viscosity_Const_D = K(3); cp.Liquid_Viscosity_Const_E = K(4);
                    break;
                case TDepProperty.LiquidDensity:
                    cp.LiquidDensityEquation = equation;
                    cp.Liquid_Density_Const_A = K(0); cp.Liquid_Density_Const_B = K(1); cp.Liquid_Density_Const_C = K(2);
                    cp.Liquid_Density_Const_D = K(3); cp.Liquid_Density_Const_E = K(4);
                    break;
                case TDepProperty.SolidDensity:
                    cp.SolidDensityEquation = equation;
                    cp.Solid_Density_Const_A = K(0); cp.Solid_Density_Const_B = K(1); cp.Solid_Density_Const_C = K(2);
                    cp.Solid_Density_Const_D = K(3); cp.Solid_Density_Const_E = K(4);
                    break;
                case TDepProperty.SolidCp:
                    cp.SolidHeatCapacityEquation = equation;
                    cp.Solid_Heat_Capacity_Const_A = K(0); cp.Solid_Heat_Capacity_Const_B = K(1); cp.Solid_Heat_Capacity_Const_C = K(2);
                    cp.Solid_Heat_Capacity_Const_D = K(3); cp.Solid_Heat_Capacity_Const_E = K(4);
                    break;
                case TDepProperty.LiquidCp:
                    cp.LiquidHeatCapacityEquation = equation;
                    cp.Liquid_Heat_Capacity_Const_A = K(0); cp.Liquid_Heat_Capacity_Const_B = K(1); cp.Liquid_Heat_Capacity_Const_C = K(2);
                    cp.Liquid_Heat_Capacity_Const_D = K(3); cp.Liquid_Heat_Capacity_Const_E = K(4);
                    break;
                default:
                    cp.LiquidThermalConductivityEquation = equation;
                    cp.Liquid_Thermal_Conductivity_Const_A = K(0); cp.Liquid_Thermal_Conductivity_Const_B = K(1); cp.Liquid_Thermal_Conductivity_Const_C = K(2);
                    cp.Liquid_Thermal_Conductivity_Const_D = K(3); cp.Liquid_Thermal_Conductivity_Const_E = K(4);
                    break;
            }
        }

        /// <summary>The equation of a property of the compound.</summary>
        public static string Equation(ConstantProperties cp, TDepProperty p)
        {
            switch (p)
            {
                case TDepProperty.VaporPressure: return cp.VaporPressureEquation ?? "";
                case TDepProperty.IdealGasCp: return cp.IdealgasCpEquation ?? "";
                case TDepProperty.LiquidViscosity: return cp.LiquidViscosityEquation ?? "";
                case TDepProperty.LiquidDensity: return cp.LiquidDensityEquation ?? "";
                case TDepProperty.SolidDensity: return cp.SolidDensityEquation ?? "";
                case TDepProperty.SolidCp: return cp.SolidHeatCapacityEquation ?? "";
                case TDepProperty.LiquidCp: return cp.LiquidHeatCapacityEquation ?? "";
                default: return cp.LiquidThermalConductivityEquation ?? "";
            }
        }

        /// <summary>The five coefficients of a property of the compound.</summary>
        public static double[] Coefficients(ConstantProperties cp, TDepProperty p)
        {
            switch (p)
            {
                case TDepProperty.VaporPressure: return new[] { cp.Vapor_Pressure_Constant_A, cp.Vapor_Pressure_Constant_B, cp.Vapor_Pressure_Constant_C, cp.Vapor_Pressure_Constant_D, cp.Vapor_Pressure_Constant_E };
                case TDepProperty.IdealGasCp: return new[] { cp.Ideal_Gas_Heat_Capacity_Const_A, cp.Ideal_Gas_Heat_Capacity_Const_B, cp.Ideal_Gas_Heat_Capacity_Const_C, cp.Ideal_Gas_Heat_Capacity_Const_D, cp.Ideal_Gas_Heat_Capacity_Const_E };
                case TDepProperty.LiquidViscosity: return new[] { cp.Liquid_Viscosity_Const_A, cp.Liquid_Viscosity_Const_B, cp.Liquid_Viscosity_Const_C, cp.Liquid_Viscosity_Const_D, cp.Liquid_Viscosity_Const_E };
                case TDepProperty.LiquidDensity: return new[] { cp.Liquid_Density_Const_A, cp.Liquid_Density_Const_B, cp.Liquid_Density_Const_C, cp.Liquid_Density_Const_D, cp.Liquid_Density_Const_E };
                case TDepProperty.SolidDensity: return new[] { cp.Solid_Density_Const_A, cp.Solid_Density_Const_B, cp.Solid_Density_Const_C, cp.Solid_Density_Const_D, cp.Solid_Density_Const_E };
                case TDepProperty.SolidCp: return new[] { cp.Solid_Heat_Capacity_Const_A, cp.Solid_Heat_Capacity_Const_B, cp.Solid_Heat_Capacity_Const_C, cp.Solid_Heat_Capacity_Const_D, cp.Solid_Heat_Capacity_Const_E };
                case TDepProperty.LiquidCp: return new[] { cp.Liquid_Heat_Capacity_Const_A, cp.Liquid_Heat_Capacity_Const_B, cp.Liquid_Heat_Capacity_Const_C, cp.Liquid_Heat_Capacity_Const_D, cp.Liquid_Heat_Capacity_Const_E };
                default: return new[] { cp.Liquid_Thermal_Conductivity_Const_A, cp.Liquid_Thermal_Conductivity_Const_B, cp.Liquid_Thermal_Conductivity_Const_C, cp.Liquid_Thermal_Conductivity_Const_D, cp.Liquid_Thermal_Conductivity_Const_E };
            }
        }

        /// <summary>The key of the block of the compound editor that shows a property.</summary>
        public static string BlockKey(TDepProperty p)
        {
            switch (p)
            {
                case TDepProperty.VaporPressure: return "VaporPressure";
                case TDepProperty.IdealGasCp: return "IdealGasHeatCapacity";
                case TDepProperty.LiquidViscosity: return "LiquidViscosity";
                case TDepProperty.LiquidDensity: return "LiquidDensity";
                case TDepProperty.SolidDensity: return "SolidDensity";
                case TDepProperty.SolidCp: return "SolidHeatCapacity";
                case TDepProperty.LiquidCp: return "LiquidHeatCapacity";
                default: return "LiquidThermalConductivity";
            }
        }

        /// <summary>The text of a code of the Levenberg-Marquardt optimizer.</summary>
        public static string FitInfo(int code)
        {
            switch (code)
            {
                case -1: return L10n.T("The fit failed because the optimizer got wrong parameters.");
                case 0: return L10n.T("The fit was interrupted.");
                case 5: return L10n.T("The fit stopped at the limit of iterations, so check the curve against the points.");
                case 6:
                case 7:
                case 8: return L10n.T("The optimizer can't improve the fit any further, so check the curve against the points.");
                default: return L10n.T("The fit failed.");
            }
        }

        // ---------------------------------------------------------------------
        // The compound
        // ---------------------------------------------------------------------

        /// <summary>
        /// The compound that the study gives: the estimates, the fits of the properties that are fitted to data, and
        /// the values that follow from the others. The study keeps its own compound; the result is a copy.
        /// </summary>
        public static ConstantProperties Build(CompoundCreatorCase c)
        {
            c.Normalize();
            switch (c.Kind)
            {
                case CompoundKinds.Biomass: return BuildBiomass(c);
                case CompoundKinds.BlackOil: return BuildBlackOil(c);
                case CompoundKinds.Solid: return BuildSolid(c);
            }
            EstimateConstants(c);
            foreach (TDepProperty p in Enum.GetValues(typeof(TDepProperty)))
            {
                if (c.Mode(p) == TDepMode.Estimate)
                {
                    // the ideal gas heat capacity and the solid density have their own estimates; the others go back to the engine's
                    if (p != TDepProperty.IdealGasCp && p != TDepProperty.SolidDensity) SetEquation(c.cp, p, "", Coefficients(c.cp, p));
                    continue;
                }
                if (c.Mode(p) != TDepMode.Regression) continue;
                ApplyFit(c, p, Fit(c, p));
            }
            FinishMolecule(c);
            return CompoundEditor.BeginEdit(c.cp);
        }

        /// <summary>The values that every molecule gets before it leaves the creator.</summary>
        public static void FinishMolecule(CompoundCreatorCase c)
        {
            FinishCompound(c.cp, c.Filename);
        }

        /// <summary>The values that a molecule gets from its others before it leaves the creator.</summary>
        public static void FinishCompound(ConstantProperties cp, string studyFile)
        {
            cp.OriginalDB = "User";
            cp.CurrentDB = "User";
            cp.IsBlackOil = false;
            cp.CompCreatorStudyFile = studyFile ?? "";
            if (!cp.NBP.HasValue || cp.NBP.Value == 0) cp.NBP = cp.Normal_Boiling_Point;
            cp.Critical_Volume = cp.Critical_Pressure > 0 ? 8314 * cp.Critical_Compressibility * cp.Critical_Temperature / cp.Critical_Pressure : 0;
            cp.Solid_Heat_Capacity_Tmin = 0;
            cp.Solid_Heat_Capacity_Tmax = cp.TemperatureOfFusion;
            cp.Solid_Density_Tmin = 0;
            cp.Solid_Density_Tmax = cp.TemperatureOfFusion;
            if (cp.ID == 0) cp.ID = 100000 + new Random().Next(800000);
        }

        /// <summary>
        /// A compound that stays solid at any process temperature, with the constants that the classic Create New Solid
        /// window used: a melting point, a boiling point and a critical point far above the process, and a vapor pressure
        /// near zero.
        /// </summary>
        private static ConstantProperties BuildSolid(CompoundCreatorCase c)
        {
            var cp = c.cp;
            cp.IsSolid = true;
            cp.TemperatureOfFusion = 5000;
            cp.Normal_Boiling_Point = 7000;
            cp.NBP = 7000;
            cp.Critical_Temperature = 9000;
            cp.Critical_Pressure = 10000000000.0;
            cp.Acentric_Factor = 0.5;
            cp.VaporPressureEquation = "2";
            cp.Vapor_Pressure_Constant_A = 0.0001;
            cp.Vapor_Pressure_Constant_B = 0.0000001;
            cp.SolidDensityAtTs = c.Solid.Density;
            cp.SolidHeatCapacityEquation = "1";
            cp.Solid_Heat_Capacity_Const_A = c.Solid.HeatCapacity * 1000.0 * cp.Molar_Weight;
            cp.OriginalDB = "User";
            cp.CurrentDB = "User";
            cp.CompCreatorStudyFile = c.Filename ?? "";
            if (cp.ID == 0) cp.ID = 100000 + new Random().Next(800000);
            return CompoundEditor.BeginEdit(cp);
        }

        private static ConstantProperties BuildBiomass(CompoundCreatorCase c)
        {
            var b = c.Biomass;
            var kinetics = new BiomassKineticDefaults { MuMax_h = b.MuMax, Ks_gL = b.Ks, YXS = b.YXS, YPS = b.YPS, Maintenance = b.Maintenance, DeathRate_h = b.DeathRate };
            var dict = BiomassCompoundBuilder.BuildCompound(c.cp.Name, b.Formula, b.BiomassType, b.CmolsPerMol, c.cp.Comments ?? "", kinetics);
            var cp = JsonConvert.DeserializeObject<ConstantProperties>(JsonConvert.SerializeObject(dict));
            cp.CompCreatorStudyFile = c.Filename ?? "";
            return cp;
        }

        private static ConstantProperties BuildBlackOil(CompoundCreatorCase c)
        {
            var o = c.BlackOil;
            var cp = BlackOilCompoundBuilder.BuildConstantProperties(c.cp.Name, BlackOilCompoundBuilder.SGOFromAPI(o.API), o.GasSG, o.GOR, o.BSW,
                                                                    o.Visc1, o.ViscT1, o.Visc2, o.ViscT2, c.cp.Comments ?? "",
                                                                    o.RsMult, o.BoMult, o.PbMult, o.ViscMult);
            cp.CompCreatorStudyFile = c.Filename ?? "";
            return cp;
        }

        /// <summary>The lab points of a black oil, read from the text of the study (one point per line).</summary>
        public static List<BlackOilLabPoint> LabPoints(string text)
        {
            var list = new List<BlackOilLabPoint>();
            foreach (var raw in (text ?? "").Replace("\r", "").Split('\n'))
            {
                var s = raw.Trim();
                if (s.Length == 0 || s.StartsWith("#")) continue;
                var tk = s.Split(new[] { ' ', '\t', ';' }, StringSplitOptions.RemoveEmptyEntries);
                if (tk.Length < 2) continue;
                double Tok(int i) => i < tk.Length && tk[i] != "-" && double.TryParse(tk[i].Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : double.NaN;
                var pt = new BlackOilLabPoint { Pressure = Tok(0) * 1e5, Temperature = Tok(1) + 273.15, Rs = Tok(2), Bo = Tok(3) };
                var mu = Tok(4);
                pt.OilViscosity = double.IsNaN(mu) ? double.NaN : mu * 1e-3;
                if (pt.Pressure > 0 && pt.Temperature > 0) list.Add(pt);
            }
            return list;
        }

        // ---------------------------------------------------------------------
        // Checks
        // ---------------------------------------------------------------------

        /// <summary>
        /// The problems of the compound that the study gives: those of the compound editor's validator, and those of
        /// the creator (a structure that the estimates can't use, a compound without UNIFAC groups).
        /// </summary>
        public static List<CreatorIssue> Check(CompoundCreatorCase c, ConstantProperties built)
        {
            var list = new List<CreatorIssue>();
            if (string.IsNullOrWhiteSpace(built?.Name))
                list.Add(new CreatorIssue { Severity = CompoundIssueSeverity.Warning, Key = "Name", Message = L10n.T("The compound needs a name.") });
            if (c.Kind == CompoundKinds.Molecule)
            {
                AtomCounts(c, out var special);
                if (special && !c.IgnoreUnsupportedGroups && JobackCounts(c).Sum() > 0)
                    list.Add(new CreatorIssue { Severity = CompoundIssueSeverity.Warning, Key = "Groups", Message = L10n.T("The structure has atoms or groups that the Joback method doesn't cover, so the creator didn't estimate the constants from the groups.") });
                if (built != null && (built.UNIFACGroups == null || built.UNIFACGroups.Count == 0))
                    list.Add(new CreatorIssue { Severity = CompoundIssueSeverity.Info, Key = "UNIFACGroups", Message = L10n.T("The compound doesn't have UNIFAC groups, so the UNIFAC models can't use it.") });
                if (built != null && built.UNIQUAC_R == 0 && built.UNIQUAC_Q == 0)
                    list.Add(new CreatorIssue { Severity = CompoundIssueSeverity.Info, Key = "UNIQUAC_R", Message = L10n.T("The compound doesn't have the UNIQUAC volume and area parameters, so the UNIQUAC model can't use it.") });
                foreach (TDepProperty p in Enum.GetValues(typeof(TDepProperty)))
                {
                    if (c.Mode(p) != TDepMode.Regression) continue;
                    var ok = p == TDepProperty.VaporPressure ? c.RegressOKPVAP : p == TDepProperty.IdealGasCp ? c.RegressOKCPIG : p == TDepProperty.LiquidViscosity ? c.RegressOKLVISC :
                             p == TDepProperty.LiquidDensity ? c.RegressOKLDENS : p == TDepProperty.SolidDensity ? c.RegressOKRoS : p == TDepProperty.SolidCp ? c.RegressOKCpS :
                             p == TDepProperty.LiquidCp ? c.RegressOKCPLiquid : c.RegressOKLTC;
                    if (!ok) list.Add(new CreatorIssue { Severity = CompoundIssueSeverity.Warning, Key = BlockKey(p), Message = L10n.T("The fit of the {0} didn't succeed, so the compound keeps the equation it had.", PropertyName(p).ToLowerInvariant()) });
                }
            }
            if (built != null)
            {
                foreach (var i in CompoundValidator.Validate(built))
                {
                    // a black oil and a biomass don't use the constants that the validator asks for
                    if (c.Kind != CompoundKinds.Molecule && (i.Code == "MISSING_CRITICAL" || i.Code == "MISSING_NBP" || i.Code == "HF_IG_MISSING" || i.Code == "GF_IG_MISSING")) continue;
                    list.Add(new CreatorIssue { Severity = i.Severity, Key = i.PropertyKey ?? "", Message = i.Message });
                }
            }
            return list;
        }

        /// <summary>The name of a property, as the steps show it.</summary>
        public static string PropertyName(TDepProperty p)
        {
            switch (p)
            {
                case TDepProperty.VaporPressure: return L10n.T("Vapor pressure");
                case TDepProperty.IdealGasCp: return L10n.T("Ideal gas heat capacity");
                case TDepProperty.LiquidViscosity: return L10n.T("Liquid viscosity");
                case TDepProperty.LiquidDensity: return L10n.T("Liquid density");
                case TDepProperty.SolidDensity: return L10n.T("Solid density");
                case TDepProperty.SolidCp: return L10n.T("Solid heat capacity");
                case TDepProperty.LiquidCp: return L10n.T("Liquid heat capacity");
                default: return L10n.T("Liquid thermal conductivity");
            }
        }
    }
}
