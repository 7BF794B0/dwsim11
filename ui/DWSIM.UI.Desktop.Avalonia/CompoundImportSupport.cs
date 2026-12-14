using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using DWSIM.Interfaces;
using Compound = DWSIM.Thermodynamics.BaseClasses.Compound;
using ConstantProperties = DWSIM.Thermodynamics.BaseClasses.ConstantProperties;
using MaterialStream = DWSIM.Thermodynamics.Streams.MaterialStream;

namespace DWSIM.UI.Desktop.Avalonia;

/// <summary>The checklist of what a compound carries, which the compound property editor shows.</summary>
internal static class CompoundImportSupport
{

    /// <summary>
    /// The table of what the compound carries, shown before it is imported: one row per
    /// property with a tick when the download brought a value for it.
    /// </summary>
    public static DataGrid BuildChecklistGrid()
    {
        var grid = new DataGrid
        {
            AutoGenerateColumns = false,
            CanUserSortColumns = false,
            IsReadOnly = true,
            HeadersVisibility = DataGridHeadersVisibility.Column,
            GridLinesVisibility = DataGridGridLinesVisibility.Horizontal
        };

        grid.Columns.Add(new DataGridTextColumn
        {
            Header = "Available",
            Binding = new global::Avalonia.Data.Binding(nameof(ChecklistRow.Mark)),
            Width = new DataGridLength(80)
        });

        grid.Columns.Add(new DataGridTextColumn
        {
            Header = "Property",
            Binding = new global::Avalonia.Data.Binding(nameof(ChecklistRow.Property)),
            Width = new DataGridLength(1, DataGridLengthUnitType.Star)
        });

        return grid;
    }

    /// <summary>One line of the availability table.</summary>
    public sealed class ChecklistRow
    {
        public string Mark { get; set; } = "";
        public string Property { get; set; } = "";
    }

    public static List<ChecklistRow> Checklist(ConstantProperties compound)
    {
        return DWSIM.UI.Desktop.Editors.CompoundDataChecklist.For(compound)
            .Select(x => new ChecklistRow { Mark = x.Available ? "yes" : "no", Property = x.Property })
            .ToList();
    }

}
