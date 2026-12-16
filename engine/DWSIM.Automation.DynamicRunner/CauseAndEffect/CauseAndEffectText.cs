using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DWSIM.DynamicsManager;
using DWSIM.Interfaces;
using DWSIM.Localization;
using DynEnums = DWSIM.Interfaces.Enums.Dynamics;

namespace DWSIM.Automation.DynamicRunner
{
    /// <summary>
    /// The words of the cause-and-effect matrices: the keywords that the workbooks and the editors use for the
    /// kinds of causes, effects, logic and operators, and the texts that describe a cause or an effect.
    /// </summary>
    public static class CauseAndEffectText
    {
        // The keywords stay in English in the workbooks, so that a workbook reads the same in every language.

        public static readonly (DynEnums.DynamicsCauseType Type, string Keyword)[] CauseKeywords =
        {
            (DynEnums.DynamicsCauseType.AlarmActive, "Alarm"),
            (DynEnums.DynamicsCauseType.Compare, "Compare"),
            (DynEnums.DynamicsCauseType.ItemTripped, "Item tripped"),
        };

        public static readonly (DynEnums.DynamicsEffectType Type, string Keyword)[] EffectKeywords =
        {
            (DynEnums.DynamicsEffectType.CloseValve, "Close valve"),
            (DynEnums.DynamicsEffectType.OpenValve, "Open valve"),
            (DynEnums.DynamicsEffectType.StopPump, "Stop pump"),
            (DynEnums.DynamicsEffectType.ControllerToManual, "Controller to manual"),
            (DynEnums.DynamicsEffectType.SetProperty, "Set property"),
        };

        public static readonly (DynEnums.DynamicsCompareOperator Op, string Symbol)[] OperatorSymbols =
        {
            (DynEnums.DynamicsCompareOperator.Greater, ">"),
            (DynEnums.DynamicsCompareOperator.GreaterOrEqual, ">="),
            (DynEnums.DynamicsCompareOperator.Less, "<"),
            (DynEnums.DynamicsCompareOperator.LessOrEqual, "<="),
            (DynEnums.DynamicsCompareOperator.Equal, "="),
            (DynEnums.DynamicsCompareOperator.NotEqual, "<>"),
        };

        public static string Keyword(DynEnums.DynamicsCauseType t) => CauseKeywords.First(k => k.Type == t).Keyword;

        public static string Keyword(DynEnums.DynamicsEffectType t) => EffectKeywords.First(k => k.Type == t).Keyword;

        public static string Symbol(DynEnums.DynamicsCompareOperator op) => OperatorSymbols.First(k => k.Op == op).Symbol;

        /// <summary>The name of a kind of cause in the language of the interface, for the editors.</summary>
        public static string DisplayName(DynEnums.DynamicsCauseType t)
        {
            switch (t)
            {
                case DynEnums.DynamicsCauseType.AlarmActive: return L10n.T("Alarm");
                case DynEnums.DynamicsCauseType.Compare: return L10n.T("Compare");
                default: return L10n.T("Item tripped");
            }
        }

        /// <summary>The name of a kind of effect in the language of the interface, for the editors.</summary>
        public static string DisplayName(DynEnums.DynamicsEffectType t)
        {
            switch (t)
            {
                case DynEnums.DynamicsEffectType.CloseValve: return L10n.T("Close valve");
                case DynEnums.DynamicsEffectType.OpenValve: return L10n.T("Open valve");
                case DynEnums.DynamicsEffectType.StopPump: return L10n.T("Stop pump");
                case DynEnums.DynamicsEffectType.ControllerToManual: return L10n.T("Controller to manual");
                default: return L10n.T("Set property");
            }
        }

        /// <summary>The name of a logic in the language of the interface, for the editors.</summary>
        public static string DisplayName(DynEnums.DynamicsCauseLogic l)
        {
            switch (l)
            {
                case DynEnums.DynamicsCauseLogic.Any: return L10n.T("Any cause");
                case DynEnums.DynamicsCauseLogic.Voting: return L10n.T("Voting (M of N)");
                default: return L10n.T("All causes");
            }
        }

        public static bool TryParseCause(string text, out DynEnums.DynamicsCauseType type)
        {
            var t = Squeeze(text);
            foreach (var k in CauseKeywords)
                if (Squeeze(k.Keyword) == t || Squeeze(k.Type.ToString()) == t) { type = k.Type; return true; }
            if (t == "interlocktripped" || t == "tripped" || t == "trip") { type = DynEnums.DynamicsCauseType.ItemTripped; return true; }
            if (t == "alarmactive") { type = DynEnums.DynamicsCauseType.AlarmActive; return true; }
            type = DynEnums.DynamicsCauseType.AlarmActive;
            return false;
        }

        public static bool TryParseEffect(string text, out DynEnums.DynamicsEffectType type)
        {
            var t = Squeeze(text);
            foreach (var k in EffectKeywords)
                if (Squeeze(k.Keyword) == t || Squeeze(k.Type.ToString()) == t) { type = k.Type; return true; }
            switch (t)
            {
                case "close": case "closevalve": case "fc": type = DynEnums.DynamicsEffectType.CloseValve; return true;
                case "open": case "fo": type = DynEnums.DynamicsEffectType.OpenValve; return true;
                case "stop": case "trip": type = DynEnums.DynamicsEffectType.StopPump; return true;
                case "manual": case "tomanual": type = DynEnums.DynamicsEffectType.ControllerToManual; return true;
                case "set": type = DynEnums.DynamicsEffectType.SetProperty; return true;
            }
            type = DynEnums.DynamicsEffectType.SetProperty;
            return false;
        }

        public static bool TryParseOperator(string text, out DynEnums.DynamicsCompareOperator op)
        {
            var t = (text ?? "").Trim().Replace("≥", ">=").Replace("≤", "<=").Replace("!=", "<>").Replace("==", "=").Replace("≠", "<>");
            foreach (var k in OperatorSymbols)
                if (k.Symbol == t || string.Equals(k.Op.ToString(), t, StringComparison.OrdinalIgnoreCase)) { op = k.Op; return true; }
            op = DynEnums.DynamicsCompareOperator.Greater;
            return false;
        }

        /// <summary>
        /// Reads a logic: All, Any, Voting, or a vote written as "2oo3" or "2 of 3", which gives Voting with the
        /// number of causes required.
        /// </summary>
        public static bool TryParseLogic(string text, out DynEnums.DynamicsCauseLogic logic, out int required)
        {
            required = 0;
            var t = Squeeze(text);
            if (t.Length == 0 || t == "all" || t == "and" || t == "allcauses") { logic = DynEnums.DynamicsCauseLogic.All; return true; }
            if (t == "any" || t == "or" || t == "anycause" || t == "1oo1") { logic = DynEnums.DynamicsCauseLogic.Any; return true; }
            if (t.StartsWith("voting")) { logic = DynEnums.DynamicsCauseLogic.Voting; return true; }
            var parts = t.Replace("outof", "oo").Replace("of", "oo").Split(new[] { "oo" }, StringSplitOptions.None);
            int m, n;
            if (parts.Length == 2 && int.TryParse(parts[0], out m) && int.TryParse(parts[1], out n) && m > 0 && n > 0)
            {
                logic = m == 1 ? DynEnums.DynamicsCauseLogic.Any : m >= n ? DynEnums.DynamicsCauseLogic.All : DynEnums.DynamicsCauseLogic.Voting;
                required = m;
                return true;
            }
            logic = DynEnums.DynamicsCauseLogic.All;
            return false;
        }

        public static bool TryParseAlarm(string text, out DynEnums.DynamicsAlarmType alarm)
        {
            switch ((text ?? "").Trim().ToUpperInvariant())
            {
                case "LL": case "LOLO": alarm = DynEnums.DynamicsAlarmType.LL; return true;
                case "L": case "LO": case "LOW": alarm = DynEnums.DynamicsAlarmType.L; return true;
                case "H": case "HI": case "HIGH": alarm = DynEnums.DynamicsAlarmType.H; return true;
                case "HH": case "HIHI": alarm = DynEnums.DynamicsAlarmType.HH; return true;
            }
            alarm = DynEnums.DynamicsAlarmType.HH;
            return false;
        }

        private static string Squeeze(string s) => new string((s ?? "").ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());

        public static string Number(double v) => v.ToString("G6", CultureInfo.InvariantCulture);

        /// <summary>A cause as text, with the tags of its objects and the name of the item it waits for.</summary>
        public static string Cause(IDynamicsCause c, Func<string, string> tagOf, Func<string, string> itemName)
        {
            switch (c.CauseType)
            {
                case DynEnums.DynamicsCauseType.AlarmActive:
                    return L10n.T("{0} {1} alarm", tagOf(c.ObjectID), c.AlarmType.ToString());
                case DynEnums.DynamicsCauseType.ItemTripped:
                    return L10n.T("{0} tripped", itemName(c.ObjectID));
                default:
                    return string.Format("{0}.{1} {2} {3}{4}", tagOf(c.ObjectID), c.PropertyID, Symbol(c.Operator), Number(c.Value),
                        string.IsNullOrEmpty(c.Units) ? "" : " " + c.Units);
            }
        }

        /// <summary>An effect as text, with the tag of its object.</summary>
        public static string Effect(IDynamicsEffect e, Func<string, string> tagOf)
        {
            var tag = tagOf(e.ObjectID);
            var value = Number(e.Value) + (string.IsNullOrEmpty(e.Units) ? "" : " " + e.Units);
            switch (e.EffectType)
            {
                case DynEnums.DynamicsEffectType.CloseValve: return L10n.T("close {0}", tag);
                case DynEnums.DynamicsEffectType.OpenValve: return L10n.T("open {0}", tag);
                case DynEnums.DynamicsEffectType.StopPump: return L10n.T("stop {0}", tag);
                case DynEnums.DynamicsEffectType.ControllerToManual: return L10n.T("{0} to manual, output {1}", tag, value);
                default: return L10n.T("set {0}.{1} = {2}", tag, e.PropertyID, value);
            }
        }

        /// <summary>Tags of the objects of a flowsheet by name (ID), for the descriptions.</summary>
        public static Func<string, string> TagsOf(IFlowsheet fs)
        {
            return id =>
            {
                ISimulationObject obj;
                if (fs != null && !string.IsNullOrEmpty(id) && fs.SimulationObjects.TryGetValue(id, out obj) && obj.GraphicObject != null)
                    return obj.GraphicObject.Tag;
                return id ?? "";
            };
        }

        /// <summary>The causes of an item as one line, joined by its logic.</summary>
        public static string Causes(IDynamicsCauseAndEffectItem item, IDynamicsCauseAndEffectMatrix matrix, IFlowsheet fs)
        {
            var tags = TagsOf(fs);
            Func<string, string> names = id => matrix?.Items.Values.FirstOrDefault(i => i.ID == id)?.Description ?? id;
            var parts = item.Causes.Select(c => Cause(c, tags, names)).ToList();
            if (parts.Count < 2) return string.Join("", parts);
            switch (item.Logic)
            {
                case DynEnums.DynamicsCauseLogic.Any: return string.Join(L10n.T(" or "), parts);
                case DynEnums.DynamicsCauseLogic.Voting: return L10n.T("{0} of: {1}", Math.Max(1, item.RequiredCauses), string.Join("; ", parts));
                default: return string.Join(L10n.T(" and "), parts);
            }
        }

        /// <summary>The effects of an item as one line.</summary>
        public static string Effects(IDynamicsCauseAndEffectItem item, IFlowsheet fs)
        {
            var tags = TagsOf(fs);
            return string.Join(", ", item.Effects.Select(e => Effect(e, tags)));
        }
    }

    /// <summary>Which matrices the runs and the studies use.</summary>
    public static class CauseAndEffectMatrices
    {
        /// <summary>
        /// Raised before the matrices of a flowsheet are read, so that an extension that kept interlocks of its own in
        /// older files can move them into the matrices first.
        /// </summary>
        public static event Action<IFlowsheet> Upgrading;

        [ThreadStatic] private static bool _upgrading;

        /// <summary>Lets the extensions move their older interlocks into the matrices of the flowsheet.</summary>
        public static void Upgrade(IFlowsheet fs)
        {
            var h = Upgrading;
            if (fs == null || h == null || _upgrading) return;
            _upgrading = true;
            try { h(fs); }
            catch { /* an extension that fails to upgrade leaves the matrices as they are */ }
            finally { _upgrading = false; }
        }

        /// <summary>The matrix that a schedule runs, or null when it doesn't run one.</summary>
        public static IDynamicsCauseAndEffectMatrix ForSchedule(IFlowsheet fs, IDynamicsSchedule schedule)
        {
            Upgrade(fs);
            if (fs == null || schedule == null || !schedule.UsesCauseAndEffectMatrix) return null;
            IDynamicsCauseAndEffectMatrix m;
            return fs.DynamicsManager.CauseAndEffectMatrixList.TryGetValue(schedule.CurrentCauseAndEffectMatrix ?? "", out m) ? m : null;
        }

        /// <summary>
        /// The matrices that describe the plant: the ones that a schedule runs, or every matrix when no schedule
        /// runs one. The hazard studies and the documents read these.
        /// </summary>
        public static List<IDynamicsCauseAndEffectMatrix> InUse(IFlowsheet fs)
        {
            Upgrade(fs);
            return InUse(fs?.DynamicsManager);
        }

        /// <summary>The matrices in use of a dynamics manager (one read from a file, for instance).</summary>
        public static List<IDynamicsCauseAndEffectMatrix> InUse(IDynamicsManager dm)
        {
            if (dm == null) return new List<IDynamicsCauseAndEffectMatrix>();
            var used = dm.ScheduleList.Values.Where(s => s.UsesCauseAndEffectMatrix)
                .Select(s => s.CurrentCauseAndEffectMatrix).Where(id => id != null && dm.CauseAndEffectMatrixList.ContainsKey(id))
                .Distinct().Select(id => dm.CauseAndEffectMatrixList[id]).ToList();
            return used.Count > 0 ? used : dm.CauseAndEffectMatrixList.Values.ToList();
        }

        /// <summary>The items of the matrices in use, each with its matrix.</summary>
        public static List<(IDynamicsCauseAndEffectMatrix Matrix, IDynamicsCauseAndEffectItem Item)> ItemsInUse(IFlowsheet fs)
        {
            return InUse(fs).SelectMany(m => m.Items.Values.Select(i => (m, i))).ToList();
        }

        /// <summary>
        /// The matrix that a schedule runs; when it doesn't run one, a new matrix with this name is created and
        /// attached to it.
        /// </summary>
        public static IDynamicsCauseAndEffectMatrix Ensure(IFlowsheet fs, IDynamicsSchedule schedule, string name)
        {
            var m = ForSchedule(fs, schedule);
            if (m != null) return m;
            var dm = fs.DynamicsManager;
            m = dm.CauseAndEffectMatrixList.Values.FirstOrDefault(x => string.Equals(x.Description, name, StringComparison.OrdinalIgnoreCase));
            if (m == null)
            {
                m = new CauseAndEffectMatrix { ID = Guid.NewGuid().ToString(), Description = name };
                dm.CauseAndEffectMatrixList.Add(m.ID, m);
            }
            if (schedule != null)
            {
                schedule.CurrentCauseAndEffectMatrix = m.ID;
                schedule.UsesCauseAndEffectMatrix = true;
            }
            return m;
        }
    }
}
