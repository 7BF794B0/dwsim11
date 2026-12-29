using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using DWSIM.Interfaces.Enums;
using DWSIM.Localization;
using DWSIM.UI.Shared.Avalonia;
using DWSIM.UnitOperations.Reactors;
using Basis = DWSIM.UnitOperations.Reactors.Reactor_Yield.YieldBasis;

namespace DWSIM.UI.Desktop.Editors
{
    public static partial class ReactorEditors
    {
        public static Control Build(Reactor_Yield reactor)
        {
            UnitOpEditorRows.ValueRow outlet = null;
            var editor = UnitOpEditor.Build(reactor, liveResults: true,
                input: panel =>
                {
                    var hint = new TextBlock { TextWrapping = TextWrapping.Wrap };
                    void UpdateMode() => hint.IsVisible = reactor.ReactorOperationMode == OperationMode.NonIsothermalNonAdiabatic;
                    outlet = AddOperationModeRows(reactor, panel, nonAdiabatic: true, modeChanged: UpdateMode);
                    hint.Text = L10n.T("Connect an energy stream and specify its heat duty.");
                    panel.Children.Add(hint);
                    UpdateMode();
                    AddProductYields(reactor, panel);
                },
                results: panel =>
                {
                    if (reactor.ProductMassFlows.Count == 0 || !string.IsNullOrEmpty(reactor.ErrorMessage)) return;
                    if (reactor.ReactorOperationMode != OperationMode.OutletTemperature)
                        outlet.Refresh(reactor.OutletTemperature);
                    panel.CreateAndAddResultRow(reactor, L10n.T("Outlet Temperature"), UnitOfMeasure.temperature, reactor.OutletTemperature);
                    panel.CreateAndAddResultRow(reactor, L10n.T("Temperature Difference"), UnitOfMeasure.deltaT, reactor.DeltaT);
                    panel.CreateAndAddResultRow(reactor, L10n.T("Heat Duty"), UnitOfMeasure.heatflow, reactor.DeltaQ);
                    panel.CreateAndAddResultRow(reactor, L10n.T("Non-inert Feed Mass Flow"), UnitOfMeasure.massflow, reactor.NonInertFeedMassFlow);
                    panel.CreateAndAddLabelRow(L10n.T("Product Mass Flows"));
                    UiTranslator.SetNoTranslate(ResultsTable.For(panel), true);
                    foreach (var item in reactor.ProductMassFlows)
                        panel.CreateAndAddResultRow(reactor, item.Key, UnitOfMeasure.massflow, item.Value);
                    panel.CreateAndAddButtonRow(L10n.T("Copy yields and flows"), null, async (_, _) =>
                    {
                        var clipboard = TopLevel.GetTopLevel(panel)?.Clipboard;
                        var table = reactor.GetYieldTable(reactor.GetFlowsheet().FlowsheetOptions.SelectedUnitSystem, CultureInfo.CurrentCulture);
                        if (clipboard != null && table.Length > 0) await clipboard.SetTextAsync(table);
                    });
                    if (!reactor.ElementBalanceAvailable)
                        panel.CreateAndAddDescriptionRow(L10n.T("Element data are incomplete. The element balance could not be checked."));
                    else if (reactor.ElementErrors.Any(e => Math.Abs(e.Value) > Reactor_Yield.ElementTolerance))
                    {
                        panel.CreateAndAddLabelRow(L10n.T("Element Balance Errors"));
                        panel.CreateAndAddDescriptionRow(L10n.T("The yields conserve total mass but change the amount of the following elements."));
                        foreach (var e in reactor.ElementErrors.Where(e => Math.Abs(e.Value) > Reactor_Yield.ElementTolerance))
                            panel.CreateAndAddResultRow(e.Key, (100 * e.Value).ToString("G5"), "%");
                    }
                });
            editor.SetValue(AvaloniaEditorPanel.StackLabelsWhenNarrowProperty, true);
            return editor;
        }

        private static void AddProductYields(Reactor_Yield reactor, AvaloniaEditorPanel panel)
        {
            var fs = reactor.GetFlowsheet();
            panel.CreateAndAddLabelRow(L10n.T("Specified Product Yields"));
            if (fs.SelectedCompounds.Count == 0 && reactor.Yields.Count == 0)
            {
                panel.CreateAndAddDescriptionRow(L10n.T("Add compounds to the flowsheet before specifying product yields."));
                return;
            }
            panel.CreateAndAddDescriptionRow(L10n.T("Enter yields per kilogram of non-inert feed. Include any unconverted feed as a product. Inerts pass through unchanged."));
            const string wideColumns = "1.2*,1.2*,Auto,*";
            var grid = new Grid { ColumnDefinitions = new ColumnDefinitions(wideColumns) };
            UiTranslator.SetNoTranslate(grid, true);
            panel.Children.Add(grid);
            var summary = panel.CreateAndAddDescriptionRow("");
            var previews = new Dictionary<string, TextBlock>();
            var options = new[] { "kg/kg", "kmol/kg", L10n.T("Inert") };

            // In a narrow dock each compound and its normalized yield sit above the two inputs.
            // Keep the controls alive while resizing so the user can finish editing a number.
            var rows = new List<Control[]>();
            void AddRow(params Control[] cells)
            {
                grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                for (int col = 0; col < cells.Length; col++)
                {
                    var cell = cells[col];
                    Grid.SetRow(cell, 2 * rows.Count);
                    Grid.SetColumn(cell, col);
                    cell.VerticalAlignment = VerticalAlignment.Center;
                    cell.Margin = new Thickness(2);
                    grid.Children.Add(cell);
                }
                rows.Add(cells);
            }
            bool compact = false;
            grid.SizeChanged += (_, e) =>
            {
                bool narrow = e.NewSize.Width < UiScale.Size(440);
                if (compact == narrow) return;
                compact = narrow;
                grid.ColumnDefinitions = new ColumnDefinitions(compact ? "*,*" : wideColumns);
                for (int i = 0; i < rows.Count; i++)
                {
                    var cells = rows[i];
                    if (i == 0) cells[1].IsVisible = cells[2].IsVisible = !compact;
                    else cells[0].Margin = cells[3].Margin = compact ? new Thickness(2, 7, 2, 1) : new Thickness(2);
                    Grid.SetRow(cells[1], 2 * i + (compact ? 1 : 0));
                    Grid.SetRow(cells[2], 2 * i + (compact ? 1 : 0));
                    Grid.SetColumn(cells[1], compact ? 0 : 1);
                    Grid.SetColumn(cells[2], compact ? 1 : 2);
                    Grid.SetColumn(cells[3], compact ? 1 : 3);
                }
            };

            void UpdatePreview()
            {
                foreach (var cell in previews.Values) cell.Text = "";
                try
                {
                    var weights = reactor.GetMassYields();
                    var sum = weights.Values.Sum();
                    if (sum == 0 && reactor.IsFeedInert)
                    {
                        summary.Text = L10n.T("All compounds pass through unchanged.");
                        return;
                    }
                    if (sum <= 0)
                    {
                        summary.Text = L10n.T("Enter at least one positive yield for the non-inert feed.");
                        return;
                    }
                    foreach (var row in weights)
                        previews[row.Key].Text = (row.Value / sum).ToString("G5");
                    summary.Text = L10n.T("Total mass yield is {0} kg/kg. The normalization factor is {1}.",
                        sum.ToString("G8"), (1 / sum).ToString("G8"));
                }
                catch (ArgumentException ex) { summary.Text = ex.Message; }
            }

            TextBlock Header(string title, TextAlignment alignment = TextAlignment.Right) => new()
            {
                Text = title, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap,
                TextAlignment = alignment
            };

            AddRow(Header(L10n.T("Compound"), TextAlignment.Left), Header(L10n.T("Yield")),
                Header(L10n.T("Basis"), TextAlignment.Center), Header(L10n.T("Normalized (kg/kg)")));
            foreach (var compound in fs.SelectedCompounds.Keys)
            {
                var value = new TextBox { TextAlignment = TextAlignment.Right, MinWidth = 0, Padding = new Thickness(5, 3) };
                var basis = new ComboBox
                {
                    ItemsSource = options, SelectedIndex = (int)reactor.GetYield(compound).Basis,
                    MinWidth = 92, HorizontalAlignment = HorizontalAlignment.Stretch
                };
                AutomationProperties.SetName(value, L10n.T("Specified yield of {0}", compound));
                AutomationProperties.SetName(basis, L10n.T("Yield basis for {0}", compound));
                var normalized = new TextBlock { TextAlignment = TextAlignment.Right, TextWrapping = TextWrapping.Wrap };
                previews.Add(compound, normalized);
                AddRow(new TextBlock { Text = compound, TextWrapping = TextWrapping.Wrap }, value, basis, normalized);

                // Undo restores the object before the previous editor loses focus.
                // Only commit text the user has edited since this field was populated.
                string displayed = null;
                void Refresh()
                {
                    var spec = reactor.GetYield(compound);
                    value.IsEnabled = spec.Basis != Basis.Inert;
                    displayed = value.IsEnabled ? spec.Value.ToString("G12", CultureInfo.CurrentCulture) : "";
                    value.Text = displayed;
                }
                void Commit()
                {
                    if (!value.IsEnabled || value.Text == displayed) return;
                    if (!UnitOpEditorRows.TryParse(value.Text, out var number) || number < 0 ||
                        double.IsNaN(number) || double.IsInfinity(number))
                    {
                        Refresh();
                        summary.Text = L10n.T("The yield of '{0}' must be finite and nonnegative.", compound);
                        return;
                    }
                    fs.RegisterSnapshot(SnapshotType.ObjectData, reactor);
                    reactor.SetYield(compound, number, reactor.GetYield(compound).Basis);
                    Refresh();
                    UpdatePreview();
                    panel.OnAfterEdit?.Invoke();
                }

                Refresh();
                value.LostFocus += (_, _) => Commit();
                value.KeyDown += (_, e) =>
                {
                    if (e.Key == Key.Enter) { Commit(); e.Handled = true; }
                    else if (e.Key == Key.Escape) { Refresh(); UpdatePreview(); e.Handled = true; }
                };
                basis.SelectionChanged += (_, _) =>
                {
                    if (basis.SelectedIndex < 0 || basis.SelectedIndex == (int)reactor.GetYield(compound).Basis) return;
                    fs.RegisterSnapshot(SnapshotType.ObjectData, reactor);
                    try { reactor.ChangeYieldBasis(compound, (Basis)basis.SelectedIndex); }
                    catch (ArgumentException ex)
                    {
                        basis.SelectedIndex = (int)reactor.GetYield(compound).Basis;
                        summary.Text = ex.Message;
                        return;
                    }
                    Refresh();
                    UpdatePreview();
                    panel.OnAfterEdit?.Invoke();
                };
            }

            // A removed compound must not silently change the product distribution.
            foreach (var stale in reactor.Yields.Keys.Except(fs.SelectedCompounds.Keys).ToArray())
                panel.CreateAndAddButtonRow(L10n.T("Remove yield for '{0}'", stale), null, (button, _) =>
                {
                    fs.RegisterSnapshot(SnapshotType.ObjectData, reactor);
                    reactor.Yields.Remove(stale);
                    button.IsVisible = false;
                    UpdatePreview();
                    panel.OnAfterEdit?.Invoke();
                });
            UpdatePreview();
        }
    }
}
