using System.Collections.Generic;
using unvell.ReoGrid;
using unvell.ReoGrid.DataFormat;

namespace DWSIM.Automation
{
    /// <summary>
    /// Presentation of a rectangle of spreadsheet cells: the number format and the horizontal
    /// alignment that the on-canvas Spreadsheet Table has to reproduce.
    /// </summary>
    /// <remarks>
    /// The addresses are relative to the requested range, so reading F1:H6 must look at F1 and
    /// not at A1. That is the point of this helper: <see cref="Worksheet.GetRangeData"/> already
    /// returns the values relative to the range, while Cells[], GetCellDataFormat and
    /// GetCellStyles take absolute sheet coordinates.
    /// </remarks>
    public static class SpreadsheetRange
    {
        /// <summary>
        /// Number format of every cell in <paramref name="range"/>, row-major: "N2" for a Number
        /// format with two decimal places, "" when the cell has no number format.
        /// </summary>
        public static List<string[]> GetNumberFormats(Worksheet sheet, string range)
        {
            var cellRange = sheet.FixRange(new RangePosition(range));
            var formats = new List<string[]>(cellRange.Rows);

            for (var i = 0; i < cellRange.Rows; i++)
            {
                var row = new string[cellRange.Cols];
                for (var j = 0; j < cellRange.Cols; j++)
                {
                    var flag = sheet.GetCellDataFormat(
                        new CellPosition(cellRange.Row + i, cellRange.Col + j), out var args);

                    row[j] = flag == CellDataFormatFlag.Number
                        ? "N" + ((NumberDataFormatter.NumberFormatArgs)args).DecimalPlaces
                        : "";
                }
                formats.Add(row);
            }

            return formats;
        }

        /// <summary>
        /// Horizontal alignment of every cell in <paramref name="range"/>, row-major, as the
        /// ReoGrid names: "Left", "Center", "Right" or "General".
        /// </summary>
        public static List<string[]> GetHorizontalAlignments(Worksheet sheet, string range)
        {
            var cellRange = sheet.FixRange(new RangePosition(range));
            var alignments = new List<string[]>(cellRange.Rows);

            for (var i = 0; i < cellRange.Rows; i++)
            {
                var row = new string[cellRange.Cols];
                for (var j = 0; j < cellRange.Cols; j++)
                {
                    row[j] = sheet.GetCellStyles(cellRange.Row + i, cellRange.Col + j).HAlign.ToString();
                }
                alignments.Add(row);
            }

            return alignments;
        }
    }
}
