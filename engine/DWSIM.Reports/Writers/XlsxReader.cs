using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;

namespace DWSIM.Reports
{
    /// <summary>A sheet as read from a workbook: its name and its cells as text, row by row from A1.</summary>
    public sealed class ReadSheet
    {
        public string Name = "";
        public List<string[]> Rows = new List<string[]>();

        /// <summary>The text of a cell (0-based row and column), empty when the cell is outside the sheet.</summary>
        public string this[int row, int col]
        {
            get
            {
                if (row < 0 || row >= Rows.Count) return "";
                var r = Rows[row];
                return col >= 0 && col < r.Length ? r[col] ?? "" : "";
            }
        }

        public int Width => Rows.Count == 0 ? 0 : Rows.Max(r => r.Length);
    }

    /// <summary>
    /// Reads the sheets of an Excel workbook (.xlsx or .xlsm) as text, without Excel: shared and inline strings,
    /// numbers in invariant notation, and booleans as TRUE and FALSE. Formulas give their cached value.
    /// </summary>
    public static class XlsxReader
    {
        static readonly XNamespace Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        static readonly XNamespace Rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        static readonly XNamespace Pkg = "http://schemas.openxmlformats.org/package/2006/relationships";

        public static List<ReadSheet> Read(string path)
        {
            var ext = Path.GetExtension(path ?? "").ToLowerInvariant();
            if (ext == ".xls") throw new InvalidDataException("Old Excel files (.xls) can't be read. Save the workbook as .xlsx.");
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var zip = new ZipArchive(fs, ZipArchiveMode.Read))
            {
                XDocument Load(string name)
                {
                    var e = zip.GetEntry(name) ?? zip.Entries.FirstOrDefault(x => string.Equals(x.FullName, name, StringComparison.OrdinalIgnoreCase));
                    if (e == null) return null;
                    using (var s = e.Open()) return XDocument.Load(s);
                }

                var workbook = Load("xl/workbook.xml") ?? throw new InvalidDataException("The file is not an Excel workbook.");
                var rels = Load("xl/_rels/workbook.xml.rels");
                var shared = new List<string>();
                var sst = Load("xl/sharedStrings.xml");
                if (sst != null)
                    foreach (var si in sst.Root.Elements(Main + "si"))
                        shared.Add(string.Concat(si.Descendants(Main + "t").Select(t => t.Value)));

                var result = new List<ReadSheet>();
                foreach (var sh in workbook.Descendants(Main + "sheet"))
                {
                    var id = (string)sh.Attribute(Rel + "id");
                    var target = rels?.Root.Elements(Pkg + "Relationship").FirstOrDefault(r => (string)r.Attribute("Id") == id)?.Attribute("Target")?.Value;
                    if (string.IsNullOrEmpty(target)) continue;
                    target = target.TrimStart('/');
                    if (!target.StartsWith("xl/", StringComparison.OrdinalIgnoreCase)) target = "xl/" + target;
                    var doc = Load(target);
                    if (doc == null) continue;
                    var sheet = new ReadSheet { Name = (string)sh.Attribute("name") ?? "" };
                    foreach (var row in doc.Descendants(Main + "row"))
                    {
                        var rowIndex = (int?)row.Attribute("r") ?? sheet.Rows.Count + 1;
                        var cells = new List<string>();
                        var next = 0;
                        foreach (var c in row.Elements(Main + "c"))
                        {
                            var reference = (string)c.Attribute("r");
                            var col = string.IsNullOrEmpty(reference) ? next : ColumnIndex(reference);
                            next = col + 1;
                            while (cells.Count <= col) cells.Add("");
                            cells[col] = Text(c, shared);
                        }
                        while (sheet.Rows.Count < rowIndex - 1) sheet.Rows.Add(new string[0]);
                        sheet.Rows.Add(cells.ToArray());
                    }
                    result.Add(sheet);
                }
                return result;
            }
        }

        static string Text(XElement c, List<string> shared)
        {
            var type = (string)c.Attribute("t");
            if (type == "inlineStr") return string.Concat(c.Descendants(Main + "t").Select(t => t.Value));
            var v = c.Element(Main + "v")?.Value ?? "";
            switch (type)
            {
                case "s":
                    int i;
                    return int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out i) && i >= 0 && i < shared.Count ? shared[i] : "";
                case "b":
                    return v == "1" ? "TRUE" : "FALSE";
                case "str":
                case "e":
                    return v;
                default:
                    double d;
                    // A number keeps the shortest text that reads back the same, so 0.1 stays 0.1.
                    return double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out d) ? d.ToString("R", CultureInfo.InvariantCulture) : v;
            }
        }

        /// <summary>The 0-based column of a reference such as "AB12".</summary>
        public static int ColumnIndex(string reference)
        {
            var n = 0;
            foreach (var ch in reference)
            {
                if (!char.IsLetter(ch)) break;
                n = n * 26 + (char.ToUpperInvariant(ch) - 'A' + 1);
            }
            return Math.Max(0, n - 1);
        }
    }
}
