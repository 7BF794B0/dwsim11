//    The Spreadsheet Table copies a range's number formats and horizontal alignment.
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

using NUnit.Framework;
using unvell.ReoGrid;
using unvell.ReoGrid.DataFormat;

namespace DWSIM.Engine.SmokeTests
{
    /// <summary>
    /// A Spreadsheet Table on F1:H6 must read F1:H6. The values always did, because
    /// GetRangeData takes the range; the formats and the alignment used to be read from
    /// Cells[i, j], which starts at A1 whatever the range is.
    /// </summary>
    [TestFixture]
    [NonParallelizable]
    public class SpreadsheetTableFormatTests
    {
        [Test]
        public void FormatsAndAlignmentsFollowTheRequestedRange()
        {
            var fs = new DWSIM.Automation.Flowsheet2(null, null);
            fs.Init();
            var ws = ((IWorkbook)fs.GetSpreadsheetObjectFunc()).Worksheets[0];

            // A1 is outside F1:H6 and deliberately different: a range-relative lookup must not
            // pick its format or its alignment for F1.
            ws["A1"] = 1.5;
            ws.SetRangeDataFormat(new RangePosition("A1"), CellDataFormatFlag.Number,
                new NumberDataFormatter.NumberFormatArgs { DecimalPlaces = 1, UseSeparator = false });
            ws.SetRangeStyles(new RangePosition("A1"), new WorksheetRangeStyle
            {
                Flag = PlainStyleFlag.HorizontalAlign,
                HAlign = ReoGridHorAlign.Right
            });

            var values = new object[] { 5d, 170d, 457d, 1700d, 25.5d, 35.53000000000001d };
            for (var row = 0; row < values.Length; row++)
            {
                ws[$"F{row + 1}"] = values[row];
                ws[$"G{row + 1}"] = "label " + (row + 1);
                ws[$"H{row + 1}"] = "unit";
            }

            ws.SetRangeDataFormat(new RangePosition("F1:F6"), CellDataFormatFlag.Number,
                new NumberDataFormatter.NumberFormatArgs { DecimalPlaces = 2, UseSeparator = false });
            ws.SetRangeStyles(new RangePosition("F1:F6"), new WorksheetRangeStyle
            {
                Flag = PlainStyleFlag.HorizontalAlign,
                HAlign = ReoGridHorAlign.Left
            });

            var formats = fs.GetSpreadsheetFormat("F1:H6");
            var alignments = fs.GetSpreadsheetAlignment("F1:H6");
            var data = fs.GetSpreadsheetData("F1:H6");

            Assert.Multiple(() =>
            {
                Assert.That(data, Has.Count.EqualTo(6));
                Assert.That(data[0][0], Is.EqualTo("5"));

                Assert.That(formats, Has.Count.EqualTo(6));
                Assert.That(formats[0], Is.EqualTo(new[] { "N2", "", "" }));
                Assert.That(formats[5][0], Is.EqualTo("N2"));
                Assert.That(formats[0][2], Is.EqualTo(""));

                Assert.That(alignments, Has.Count.EqualTo(6));
                Assert.That(alignments[0][0], Is.EqualTo("Left"));
                Assert.That(alignments[0][1], Is.EqualTo("General"));
                Assert.That(alignments[0][2], Is.EqualTo("General"));
            });
        }
    }
}
