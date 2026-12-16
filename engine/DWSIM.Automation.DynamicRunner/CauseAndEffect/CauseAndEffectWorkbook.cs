using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using DWSIM.DynamicsManager;
using DWSIM.Interfaces;
using DWSIM.Interfaces.Enums;
using DWSIM.Localization;
using DWSIM.Reports;
using DynEnums = DWSIM.Interfaces.Enums.Dynamics;

namespace DWSIM.Automation.DynamicRunner
{
    /// <summary>A problem found in a workbook: where it is and what is wrong.</summary>
    public sealed class CauseAndEffectImportIssue
    {
        public string Sheet = "";
        /// <summary>The cell, such as "C12", or empty for the whole sheet.</summary>
        public string Cell = "";
        public string Message = "";
        /// <summary>An error stops the import; a warning doesn't.</summary>
        public bool IsError;

        public override string ToString() =>
            string.IsNullOrEmpty(Cell) ? L10n.T("{0}: {1}", Sheet, Message) : L10n.T("{0}, cell {1}: {2}", Sheet, Cell, Message);
    }

    /// <summary>The matrices read from a workbook, before they go into the flowsheet, and the problems found.</summary>
    public sealed class CauseAndEffectImportResult
    {
        public List<IDynamicsCauseAndEffectMatrix> Matrices = new List<IDynamicsCauseAndEffectMatrix>();
        public List<CauseAndEffectImportIssue> Issues = new List<CauseAndEffectImportIssue>();
        /// <summary>True once the matrices went into the flowsheet.</summary>
        public bool Applied;

        public bool HasErrors => Issues.Any(i => i.IsError);

        public int ItemCount => Matrices.Sum(m => m.Items.Count);

        /// <summary>One line for each matrix, then the problems.</summary>
        public string Summary()
        {
            var lines = Matrices.Select(m => L10n.N("{0}: one item", "{0}: {1} items", m.Items.Count, m.Description, m.Items.Count)).ToList();
            lines.AddRange(Issues.Select(i => (i.IsError ? L10n.T("Error: {0}", i.ToString()) : L10n.T("Warning: {0}", i.ToString()))));
            return string.Join(Environment.NewLine, lines);
        }
    }

    /// <summary>
    /// Writes the cause-and-effect matrices of a flowsheet to an Excel workbook, and reads them back, in the
    /// layout of a plant's cause-and-effect matrix: one sheet per matrix, the causes in rows, the effects in
    /// columns, and an X where a cause trips an effect.
    /// </summary>
    /// <remarks>
    /// The layout of a sheet, which the user guide describes for people who write a workbook by hand:
    /// <list type="bullet">
    /// <item>B1 holds the name of the matrix (the sheet name when it is empty).</item>
    /// <item>Rows 1 to 5 describe the effects, one per column from column O: the kind of effect (row 1), the tag
    /// of the object (row 2), the property of a "Set property" effect (row 3), the value of a "Set property" or a
    /// "Controller to manual" effect (row 4) and its units (row 5). Column N holds the labels of those rows.</item>
    /// <item>Row 6 holds the titles of the cause columns, A to N: item, enabled, logic, delay, latching, emergency
    /// button, notes, cause, object, property, operator, value, units and alarm.</item>
    /// <item>From row 7 on, each row is a cause. The first row of an item carries its name and its settings; a row
    /// whose item cell is empty adds another cause to the item above. An X (or any mark other than 0, no or -) in
    /// an effect column of any row of an item makes that effect part of the item.</item>
    /// </list>
    /// A column after the effects with nothing in rows 1 and 2 is left alone, so a column of comments is allowed.
    /// </remarks>
    public static class CauseAndEffectWorkbook
    {
        public const int ColItem = 0, ColEnabled = 1, ColLogic = 2, ColDelay = 3, ColLatching = 4, ColEmergency = 5, ColNotes = 6,
            ColCause = 7, ColObject = 8, ColProperty = 9, ColOperator = 10, ColValue = 11, ColUnits = 12, ColAlarm = 13, FirstEffectCol = 14;

        public const int EffectRows = 5, HeaderRow = 5, FirstDataRow = 6;

        // ── export ─────────────────────────────────────────────────────────

        /// <summary>Writes the matrices to a workbook, one sheet each.</summary>
        public static void Export(IFlowsheet fs, IEnumerable<IDynamicsCauseAndEffectMatrix> matrices, string path)
        {
            CauseAndEffectMatrices.Upgrade(fs);
            XlsxWriter.Write(Sheets(fs, matrices), path);
        }

        /// <summary>
        /// The sheets of the matrices. <paramref name="extraHeader"/> and <paramref name="extra"/> add a column after
        /// the effects (the management of change writes what the change did to each item there).
        /// </summary>
        public static List<Sheet> Sheets(IFlowsheet fs, IEnumerable<IDynamicsCauseAndEffectMatrix> matrices,
            string extraHeader = null, Func<IDynamicsCauseAndEffectItem, string> extra = null, string extraFill = null)
        {
            var sheets = new List<Sheet>();
            foreach (var m in matrices ?? Enumerable.Empty<IDynamicsCauseAndEffectMatrix>())
                sheets.Add(Sheet(fs, m, extraHeader, extra, extraFill));
            if (sheets.Count == 0) sheets.Add(Sheet(fs, new CauseAndEffectMatrix { Description = L10n.T("Cause and effect matrix") }, null, null, null));
            return sheets;
        }

        private static Sheet Sheet(IFlowsheet fs, IDynamicsCauseAndEffectMatrix m, string extraHeader, Func<IDynamicsCauseAndEffectItem, string> extra, string extraFill)
        {
            var tags = CauseAndEffectText.TagsOf(fs);
            var items = m.Items.Values.ToList();

            // one column per distinct effect, in the order the items use them
            var effects = new List<IDynamicsEffect>();
            foreach (var e in items.SelectMany(i => i.Effects))
                if (!effects.Any(x => SameEffect(x, e))) effects.Add(e);

            var width = FirstEffectCol + effects.Count + (extraHeader != null ? 1 : 0);
            var sheet = new Sheet
            {
                Name = m.Description,
                FreezeRows = FirstDataRow,
                FreezeColumns = FirstEffectCol,
                AutoFilter = false
            };
            var widths = new double[] { 24, 9, 10, 9, 9, 10, 24, 13, 14, 20, 9, 10, 9, 13 };
            sheet.Widths.AddRange(widths);
            for (var j = 0; j < effects.Count; j++) sheet.Widths.Add(14);
            if (extraHeader != null) sheet.Widths.Add(50);

            List<Cell> Row() => Enumerable.Range(0, width).Select(_ => new Cell("")).ToList();
            const string effectFill = "#E8EEF4";

            // the header row of the writer is row 1: the name of the matrix and the first row of the effects
            var header = Row();
            header[0] = new Cell(L10n.T("Matrix"), null, true);
            header[1] = new Cell(m.Description, null, true);
            header[ColAlarm] = new Cell(L10n.T("Effect"), null, true);
            for (var j = 0; j < effects.Count; j++)
                header[FirstEffectCol + j] = new Cell(CauseAndEffectText.Keyword(effects[j].EffectType), effectFill, true);
            sheet.Header.AddRange(header.Select(c => c.Text));

            var labels = new[] { L10n.T("Object"), L10n.T("Property"), L10n.T("Value"), L10n.T("Units") };
            for (var r = 1; r < EffectRows; r++)
            {
                var row = Row();
                row[ColAlarm] = new Cell(labels[r - 1], null, true);
                if (r == 1) row[0] = new Cell(L10n.T("Mark with X the effects of each item. A row with an empty item cell adds a cause to the item above."));
                for (var j = 0; j < effects.Count; j++)
                {
                    var e = effects[j];
                    string text;
                    switch (r)
                    {
                        case 1: text = tags(e.ObjectID); break;
                        case 2: text = e.EffectType == DynEnums.DynamicsEffectType.SetProperty ? PropertyText(fs, e.ObjectID, e.PropertyID) : ""; break;
                        case 3: text = HasValue(e) ? CauseAndEffectText.Number(e.Value) : ""; break;
                        default: text = HasValue(e) ? e.Units ?? "" : ""; break;
                    }
                    row[FirstEffectCol + j] = new Cell(text, effectFill, r == 1);
                }
                sheet.Rows.Add(row);
            }

            var titles = Row();
            var names = new[] { L10n.T("Item"), L10n.T("Enabled"), L10n.T("Logic"), L10n.T("Delay (s)"), L10n.T("Latching"), L10n.T("Emergency button"),
                L10n.T("Notes"), L10n.T("Cause"), L10n.T("Object"), L10n.T("Property"), L10n.T("Operator"), L10n.T("Value"), L10n.T("Units"), L10n.T("Alarm") };
            for (var j = 0; j < names.Length; j++) titles[j] = new Cell(names[j], "#D9D9D9", true);
            for (var j = 0; j < effects.Count; j++) titles[FirstEffectCol + j] = new Cell(CauseAndEffectText.Effect(effects[j], tags), "#D9D9D9", true);
            if (extraHeader != null) titles[width - 1] = new Cell(extraHeader, "#D9D9D9", true);
            sheet.Rows.Add(titles);

            foreach (var item in items)
            {
                var causes = item.Causes.Count > 0 ? item.Causes.ToList() : new List<IDynamicsCause> { null };
                var marks = effects.Select(e => item.Effects.Any(x => SameEffect(x, e))).ToList();
                var note = extra?.Invoke(item) ?? "";
                for (var k = 0; k < causes.Count; k++)
                {
                    var row = Row();
                    if (k == 0)
                    {
                        row[ColItem] = new Cell(item.Description, null, true);
                        row[ColEnabled] = Yes(item.Enabled);
                        row[ColLogic] = LogicText(item);
                        row[ColDelay] = Cell.Num(item.DelaySeconds, CauseAndEffectText.Number(item.DelaySeconds));
                        row[ColLatching] = Yes(item.Latching);
                        row[ColEmergency] = Yes(item.EmergencyButton);
                        row[ColNotes] = item.Notes ?? "";
                    }
                    var c = causes[k];
                    if (c != null)
                    {
                        row[ColCause] = CauseAndEffectText.Keyword(c.CauseType);
                        switch (c.CauseType)
                        {
                            case DynEnums.DynamicsCauseType.AlarmActive:
                                row[ColObject] = tags(c.ObjectID);
                                row[ColAlarm] = c.AlarmType.ToString();
                                break;
                            case DynEnums.DynamicsCauseType.ItemTripped:
                                row[ColObject] = m.Items.Values.FirstOrDefault(i => i.ID == c.ObjectID)?.Description ?? c.ObjectID;
                                break;
                            default:
                                row[ColObject] = tags(c.ObjectID);
                                row[ColProperty] = PropertyText(fs, c.ObjectID, c.PropertyID);
                                row[ColOperator] = CauseAndEffectText.Symbol(c.Operator);
                                row[ColValue] = Cell.Num(c.Value, CauseAndEffectText.Number(c.Value));
                                row[ColUnits] = c.Units ?? "";
                                break;
                        }
                    }
                    for (var j = 0; j < effects.Count; j++)
                        if (marks[j]) row[FirstEffectCol + j] = new Cell("X", null, true) { Align = CellAlign.Center };
                    if (extraHeader != null && k == 0 && note.Length > 0) row[width - 1] = new Cell(note, extraFill);
                    sheet.Rows.Add(row);
                }
            }
            return sheet;
        }

        private static Cell Yes(bool v) => new Cell(v ? "Yes" : "No");

        private static string LogicText(IDynamicsCauseAndEffectItem item)
        {
            switch (item.Logic)
            {
                case DynEnums.DynamicsCauseLogic.Any: return "Any";
                case DynEnums.DynamicsCauseLogic.Voting: return Math.Max(1, item.RequiredCauses) + "oo" + item.Causes.Count;
                default: return "All";
            }
        }

        private static bool HasValue(IDynamicsEffect e) =>
            e.EffectType == DynEnums.DynamicsEffectType.SetProperty || e.EffectType == DynEnums.DynamicsEffectType.ControllerToManual;

        /// <summary>Two effects that do the same thing to the same object share a column.</summary>
        public static bool SameEffect(IDynamicsEffect a, IDynamicsEffect b)
        {
            if (a.EffectType != b.EffectType || a.ObjectID != b.ObjectID) return false;
            if (a.EffectType == DynEnums.DynamicsEffectType.SetProperty && a.PropertyID != b.PropertyID) return false;
            if (HasValue(a) && (Math.Abs(a.Value - b.Value) > 1e-12 * Math.Max(1, Math.Abs(a.Value)) || (a.Units ?? "") != (b.Units ?? ""))) return false;
            return true;
        }

        /// <summary>
        /// The name of a property as the workbook writes it: the property ID when it reads as plain English, or its
        /// name in the language of the interface. The import reads both.
        /// </summary>
        private static string PropertyText(IFlowsheet fs, string objectId, string propertyId)
        {
            if (string.IsNullOrEmpty(propertyId)) return "";
            if (fs == null) return propertyId;
            try
            {
                var shown = fs.GetTranslatedString(propertyId);
                return string.IsNullOrEmpty(shown) ? propertyId : shown;
            }
            catch
            {
                return propertyId;
            }
        }

        // ── import ─────────────────────────────────────────────────────────

        /// <summary>
        /// Reads a workbook, and when it doesn't have errors, puts its matrices into the flowsheet (see
        /// <see cref="Apply"/>). The result says what was read and what was wrong.
        /// </summary>
        public static CauseAndEffectImportResult Import(IFlowsheet fs, string path, bool replace = true)
        {
            var r = Read(fs, path);
            if (!r.HasErrors) Apply(fs, r, replace);
            return r;
        }

        /// <summary>Reads a workbook without changing the flowsheet.</summary>
        public static CauseAndEffectImportResult Read(IFlowsheet fs, string path)
        {
            var result = new CauseAndEffectImportResult();
            List<ReadSheet> sheets;
            try
            {
                sheets = XlsxReader.Read(path);
            }
            catch (Exception ex)
            {
                result.Issues.Add(new CauseAndEffectImportIssue { Sheet = Path.GetFileName(path ?? ""), Message = ex.Message, IsError = true });
                return result;
            }
            foreach (var sh in sheets)
            {
                if (sh.Rows.Count <= FirstDataRow && sh.Width <= FirstEffectCol) continue;
                var m = ReadSheet(fs, sh, result);
                if (m != null) result.Matrices.Add(m);
            }
            if (result.Matrices.Count == 0 && !result.HasErrors)
                result.Issues.Add(new CauseAndEffectImportIssue { Sheet = Path.GetFileName(path ?? ""), Message = L10n.T("The workbook doesn't have a cause-and-effect matrix."), IsError = true });
            return result;
        }

        private static string Ref(int row, int col)
        {
            var name = "";
            var n = col + 1;
            while (n > 0) { var rem = (n - 1) % 26; name = (char)('A' + rem) + name; n = (n - 1) / 26; }
            return name + (row + 1);
        }

        private static IDynamicsCauseAndEffectMatrix ReadSheet(IFlowsheet fs, ReadSheet sh, CauseAndEffectImportResult result)
        {
            void Issue(int row, int col, string message, bool error)
            {
                result.Issues.Add(new CauseAndEffectImportIssue { Sheet = sh.Name, Cell = row < 0 ? "" : Ref(row, col), Message = message, IsError = error });
            }

            var name = sh[0, 1].Trim();
            if (name.Length == 0) name = sh.Name;
            var matrix = new CauseAndEffectMatrix { ID = Guid.NewGuid().ToString(), Description = name };

            // the effects, one per column
            var effects = new Dictionary<int, IDynamicsEffect>();
            for (var col = FirstEffectCol; col < sh.Width; col++)
            {
                var kind = sh[0, col].Trim();
                var tag = sh[1, col].Trim();
                if (kind.Length == 0 && tag.Length == 0) continue;
                DynEnums.DynamicsEffectType type;
                if (!CauseAndEffectText.TryParseEffect(kind, out type))
                {
                    Issue(0, col, L10n.T("\"{0}\" isn't a kind of effect. Use Close valve, Open valve, Stop pump, Controller to manual or Set property.", kind), true);
                    continue;
                }
                var obj = Find(fs, tag);
                if (obj == null)
                {
                    Issue(1, col, L10n.T("The flowsheet doesn't have an object with the tag \"{0}\".", tag), true);
                    continue;
                }
                var e = new CauseAndEffectEffect { EffectType = type, ObjectID = obj.Name };
                if (!CheckEffectTarget(type, obj, out var why)) Issue(1, col, why, true);
                if (type == DynEnums.DynamicsEffectType.SetProperty)
                {
                    e.PropertyID = PropertyId(fs, obj, sh[2, col].Trim());
                    if (e.PropertyID.Length == 0) Issue(2, col, L10n.T("A \"Set property\" effect needs a property."), true);
                }
                if (HasValue(e))
                {
                    var text = sh[3, col].Trim();
                    double v;
                    if (text.Length == 0 && type == DynEnums.DynamicsEffectType.SetProperty) Issue(3, col, L10n.T("A \"Set property\" effect needs a value."), true);
                    else if (text.Length > 0 && !TryNumber(text, out v)) Issue(3, col, L10n.T("\"{0}\" isn't a number.", text), true);
                    else if (text.Length > 0 && TryNumber(text, out v)) e.Value = v;
                    e.Units = sh[4, col].Trim();
                    CheckUnits(e.Units, 4, col, Issue);
                }
                effects[col] = e;
            }

            // the items, row by row
            CauseAndEffectItem current = null;
            var itemRows = new Dictionary<CauseAndEffectItem, int>();
            var tripRefs = new List<(CauseAndEffectCause Cause, string Name, int Row)>();
            for (var row = FirstDataRow; row < sh.Rows.Count; row++)
            {
                var cells = Enumerable.Range(0, Math.Max(sh.Width, FirstEffectCol)).Select(c => sh[row, c].Trim()).ToArray();
                if (cells.All(c => c.Length == 0)) continue;

                var itemName = cells[ColItem];
                if (itemName.Length > 0)
                {
                    var existing = matrix.Items.Values.OfType<CauseAndEffectItem>().FirstOrDefault(i => string.Equals(i.Description, itemName, StringComparison.OrdinalIgnoreCase));
                    if (existing != null)
                    {
                        current = existing;
                    }
                    else
                    {
                        current = new CauseAndEffectItem { ID = Guid.NewGuid().ToString(), Description = itemName, Enabled = true, Latching = true };
                        matrix.Items.Add(current.ID, current);
                        itemRows[current] = row;
                    }
                    ReadSettings(current, cells, row, Issue);
                }
                else if (current == null)
                {
                    current = new CauseAndEffectItem { ID = Guid.NewGuid().ToString(), Description = L10n.T("Item {0}", matrix.Items.Count + 1), Enabled = true, Latching = true };
                    matrix.Items.Add(current.ID, current);
                    itemRows[current] = row;
                    Issue(row, ColItem, L10n.T("The first cause doesn't have an item name; the item was called \"{0}\".", current.Description), false);
                }

                var cause = ReadCause(fs, cells, row, Issue, out var tripName);
                if (cause != null)
                {
                    current.Causes.Add(cause);
                    if (tripName != null) tripRefs.Add((cause, tripName, row));
                }

                foreach (var kv in effects)
                {
                    var mark = kv.Key < cells.Length ? cells[kv.Key] : "";
                    if (!IsMark(mark)) continue;
                    if (!current.Effects.Any(x => SameEffect(x, kv.Value))) current.Effects.Add(Copy(kv.Value));
                }
            }

            foreach (var t in tripRefs)
            {
                var target = matrix.Items.Values.FirstOrDefault(i => string.Equals(i.Description, t.Name, StringComparison.OrdinalIgnoreCase));
                if (target == null) Issue(t.Row, ColObject, L10n.T("The matrix doesn't have an item called \"{0}\".", t.Name), true);
                else t.Cause.ObjectID = target.ID;
            }

            foreach (var item in matrix.Items.Values.OfType<CauseAndEffectItem>())
            {
                var row = itemRows.TryGetValue(item, out var r0) ? r0 : FirstDataRow;
                if (item.Causes.Count == 0 && !item.EmergencyButton)
                    Issue(row, ColCause, L10n.T("The item \"{0}\" doesn't have a cause, so only a manual trip can trip it.", item.Description), false);
                if (item.Effects.Count == 0)
                    Issue(row, FirstEffectCol, L10n.T("The item \"{0}\" doesn't have an effect marked.", item.Description), false);
                if (item.Logic == DynEnums.DynamicsCauseLogic.Voting && item.RequiredCauses > item.Causes.Count)
                    Issue(row, ColLogic, L10n.T("The item \"{0}\" asks for {1} causes but has {2}.", item.Description, item.RequiredCauses, item.Causes.Count), true);
            }

            return matrix;
        }

        private static void ReadSettings(CauseAndEffectItem item, string[] cells, int row, Action<int, int, string, bool> issue)
        {
            if (cells[ColEnabled].Length > 0) item.Enabled = ReadBool(cells[ColEnabled], row, ColEnabled, true, issue);
            if (cells[ColLogic].Length > 0)
            {
                if (CauseAndEffectText.TryParseLogic(cells[ColLogic], out var logic, out var required))
                {
                    item.Logic = logic;
                    if (required > 0) item.RequiredCauses = required;
                }
                else issue(row, ColLogic, L10n.T("\"{0}\" isn't a logic. Use All, Any or a vote such as 2oo3.", cells[ColLogic]), true);
            }
            if (cells[ColDelay].Length > 0)
            {
                if (TryNumber(cells[ColDelay], out var d) && d >= 0) item.DelaySeconds = d;
                else issue(row, ColDelay, L10n.T("\"{0}\" isn't a delay in seconds.", cells[ColDelay]), true);
            }
            if (cells[ColLatching].Length > 0) item.Latching = ReadBool(cells[ColLatching], row, ColLatching, true, issue);
            if (cells[ColEmergency].Length > 0) item.EmergencyButton = ReadBool(cells[ColEmergency], row, ColEmergency, false, issue);
            if (cells[ColNotes].Length > 0) item.Notes = cells[ColNotes];
        }

        private static CauseAndEffectCause ReadCause(IFlowsheet fs, string[] cells, int row, Action<int, int, string, bool> issue, out string tripName)
        {
            tripName = null;
            var kindText = cells[ColCause];
            var objText = cells[ColObject];
            if (kindText.Length == 0 && objText.Length == 0) return null;

            DynEnums.DynamicsCauseType kind;
            if (kindText.Length > 0)
            {
                if (!CauseAndEffectText.TryParseCause(kindText, out kind))
                {
                    issue(row, ColCause, L10n.T("\"{0}\" isn't a kind of cause. Use Alarm, Compare or Item tripped.", kindText), true);
                    return null;
                }
            }
            else
            {
                // without a kind, an alarm level says Alarm and an operator or a value says Compare
                kind = cells[ColAlarm].Length > 0 ? DynEnums.DynamicsCauseType.AlarmActive
                    : cells[ColOperator].Length > 0 || cells[ColValue].Length > 0 ? DynEnums.DynamicsCauseType.Compare
                    : DynEnums.DynamicsCauseType.AlarmActive;
            }

            var c = new CauseAndEffectCause { CauseType = kind };
            if (kind == DynEnums.DynamicsCauseType.ItemTripped)
            {
                if (objText.Length == 0) issue(row, ColObject, L10n.T("An \"Item tripped\" cause needs the name of the item."), true);
                tripName = objText;
                return c;
            }

            var obj = Find(fs, objText);
            if (obj == null)
            {
                issue(row, ColObject, objText.Length == 0 ? L10n.T("The cause needs the tag of an object.") : L10n.T("The flowsheet doesn't have an object with the tag \"{0}\".", objText), true);
                return null;
            }
            c.ObjectID = obj.Name;

            if (kind == DynEnums.DynamicsCauseType.AlarmActive)
            {
                if (!(obj is IIndicator)) issue(row, ColObject, L10n.T("{0} isn't an indicator, so it doesn't have alarms.", objText), true);
                var level = cells[ColAlarm];
                if (level.Length > 0 && !CauseAndEffectText.TryParseAlarm(level, out _))
                    issue(row, ColAlarm, L10n.T("\"{0}\" isn't an alarm. Use LL, L, H or HH.", level), true);
                CauseAndEffectText.TryParseAlarm(level.Length > 0 ? level : "HH", out var alarm);
                c.AlarmType = alarm;
                return c;
            }

            c.PropertyID = PropertyId(fs, obj, cells[ColProperty]);
            if (c.PropertyID.Length == 0 && !(obj is IIndicator))
                issue(row, ColProperty, L10n.T("A \"Compare\" cause needs a property."), true);
            var opText = cells[ColOperator];
            if (opText.Length > 0 && !CauseAndEffectText.TryParseOperator(opText, out _))
                issue(row, ColOperator, L10n.T("\"{0}\" isn't an operator. Use >, >=, <, <=, = or <>.", opText), true);
            CauseAndEffectText.TryParseOperator(opText.Length > 0 ? opText : ">", out var op);
            c.Operator = op;
            if (!TryNumber(cells[ColValue], out var value))
                issue(row, ColValue, cells[ColValue].Length == 0 ? L10n.T("A \"Compare\" cause needs a value.") : L10n.T("\"{0}\" isn't a number.", cells[ColValue]), true);
            c.Value = value;
            c.Units = cells[ColUnits];
            CheckUnits(c.Units, row, ColUnits, issue);
            return c;
        }

        private static bool ReadBool(string text, int row, int col, bool fallback, Action<int, int, string, bool> issue)
        {
            switch ((text ?? "").Trim().ToLowerInvariant())
            {
                case "yes": case "y": case "true": case "1": case "x": case "sim": case "s": case "on": return true;
                case "no": case "n": case "false": case "0": case "não": case "nao": case "off": case "-": return false;
            }
            issue(row, col, L10n.T("\"{0}\" isn't Yes or No.", text), true);
            return fallback;
        }

        private static bool IsMark(string text)
        {
            var t = (text ?? "").Trim().ToLowerInvariant();
            return t.Length > 0 && t != "0" && t != "-" && t != "no" && t != "n" && t != "false";
        }

        private static bool TryNumber(string text, out double value)
        {
            var t = (text ?? "").Trim();
            if (double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out value)) return true;
            return double.TryParse(t.Replace(",", "."), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        private static void CheckUnits(string units, int row, int col, Action<int, int, string, bool> issue)
        {
            if (string.IsNullOrEmpty(units) || units == "%" || units == "-") return;
            UnitOfMeasure type;
            try { type = new DWSIM.SharedClasses.SystemsOfUnits.SI().GetUnitType(units); }
            catch { type = UnitOfMeasure.none; }
            if (type == UnitOfMeasure.none)
                issue(row, col, L10n.T("DWSIM doesn't know the units \"{0}\", so the value is read as it is, in SI.", units), false);
        }

        private static bool CheckEffectTarget(DynEnums.DynamicsEffectType type, ISimulationObject obj, out string why)
        {
            why = "";
            var tag = obj.GraphicObject?.Tag ?? obj.Name;
            switch (type)
            {
                case DynEnums.DynamicsEffectType.CloseValve:
                case DynEnums.DynamicsEffectType.OpenValve:
                    if (obj is DWSIM.UnitOperations.UnitOperations.Valve) return true;
                    why = L10n.T("{0} isn't a valve.", tag);
                    return false;
                case DynEnums.DynamicsEffectType.StopPump:
                    if (obj is DWSIM.UnitOperations.UnitOperations.Pump) return true;
                    why = L10n.T("{0} isn't a pump.", tag);
                    return false;
                case DynEnums.DynamicsEffectType.ControllerToManual:
                    if (obj is DWSIM.UnitOperations.SpecialOps.PIDController) return true;
                    why = L10n.T("{0} isn't a PID controller.", tag);
                    return false;
            }
            return true;
        }

        private static ISimulationObject Find(IFlowsheet fs, string tag)
        {
            if (fs == null || string.IsNullOrEmpty(tag)) return null;
            var obj = fs.SimulationObjects.Values.FirstOrDefault(o => o.GraphicObject != null && o.GraphicObject.Tag == tag)
                ?? fs.SimulationObjects.Values.FirstOrDefault(o => o.GraphicObject != null && string.Equals(o.GraphicObject.Tag, tag, StringComparison.OrdinalIgnoreCase));
            if (obj != null) return obj;
            ISimulationObject byName;
            return fs.SimulationObjects.TryGetValue(tag, out byName) ? byName : null;
        }

        /// <summary>The ID of a property written as its ID or as its name in the language of the interface.</summary>
        private static string PropertyId(IFlowsheet fs, ISimulationObject obj, string text)
        {
            text = (text ?? "").Trim();
            if (text.Length == 0) return "";
            string[] props;
            try { props = obj.GetProperties(PropertyType.ALL); }
            catch { props = new string[0]; }
            var exact = props.FirstOrDefault(p => p == text) ?? props.FirstOrDefault(p => string.Equals(p, text, StringComparison.OrdinalIgnoreCase));
            if (exact != null) return exact;
            foreach (var p in props)
            {
                string shown;
                try { shown = fs.GetTranslatedString(p); } catch { shown = p; }
                if (string.Equals(shown, text, StringComparison.OrdinalIgnoreCase)) return p;
            }
            // a dynamic property ("Opening Setpoint") or one the object adds at run time keeps its own name
            return text;
        }

        private static CauseAndEffectEffect Copy(IDynamicsEffect e) =>
            new CauseAndEffectEffect { EffectType = e.EffectType, ObjectID = e.ObjectID, PropertyID = e.PropertyID, Value = e.Value, Units = e.Units };

        /// <summary>
        /// Puts the matrices read from a workbook into the flowsheet. A matrix replaces the one with the same name
        /// (or is added); with <paramref name="replace"/> its items are the ones of the workbook, and without it the
        /// items of the workbook are added to the matrix or update the ones with the same name. An item keeps its ID
        /// when it keeps its name, so that the studies that refer to it still find it.
        /// </summary>
        public static void Apply(IFlowsheet fs, CauseAndEffectImportResult r, bool replace = true)
        {
            if (r == null || r.HasErrors) throw new InvalidOperationException(L10n.T("The workbook has errors, so its matrices weren't imported."));
            CauseAndEffectMatrices.Upgrade(fs);
            var dm = fs.DynamicsManager;
            for (var k = 0; k < r.Matrices.Count; k++)
            {
                var read = r.Matrices[k];
                var target = dm.CauseAndEffectMatrixList.Values.FirstOrDefault(x => string.Equals(x.Description, read.Description, StringComparison.OrdinalIgnoreCase));
                if (target == null)
                {
                    dm.CauseAndEffectMatrixList.Add(read.ID, read);
                    continue;
                }
                // keep the IDs of the items that keep their names, and point the cascaded causes at them
                var ids = new Dictionary<string, string>();
                foreach (var item in read.Items.Values)
                {
                    var old = target.Items.Values.FirstOrDefault(i => string.Equals(i.Description, item.Description, StringComparison.OrdinalIgnoreCase));
                    if (old != null) ids[item.ID] = old.ID;
                }
                foreach (var item in read.Items.Values)
                    foreach (var c in item.Causes.Where(c => c.CauseType == DynEnums.DynamicsCauseType.ItemTripped))
                        if (ids.TryGetValue(c.ObjectID ?? "", out var id)) c.ObjectID = id;
                if (replace) target.Items.Clear();
                foreach (var item in read.Items.Values.ToList())
                {
                    if (ids.TryGetValue(item.ID, out var id)) { item.ID = id; target.Items.Remove(id); }
                    target.Items[item.ID] = item;
                }
                r.Matrices[k] = target;
            }
            r.Applied = true;
        }
    }
}
