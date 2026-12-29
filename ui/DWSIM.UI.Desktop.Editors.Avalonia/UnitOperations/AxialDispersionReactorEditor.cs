using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia.Controls;
using DWSIM.Interfaces;
using DWSIM.Interfaces.Enums;
using DWSIM.Localization;
using DWSIM.UI.Shared.Avalonia;
using DWSIM.UnitOperations.Reactors;
using OxyPlot;
using OxyPlot.Series;

namespace DWSIM.UI.Desktop.Editors
{
    public static partial class ReactorEditors
    {
        /// <summary>Steady-state axial dispersion reactor editor and profile viewer.</summary>
        public static Control Build(Reactor_ADR reactor)
        {
            var editor = UnitOpEditor.Build(reactor,
                input: panel =>
                {
                    var general = new AvaloniaEditorPanel().AutoSolveOnEdit(reactor);
                    var bed = new AvaloniaEditorPanel().AutoSolveOnEdit(reactor);
                    var heat = new AvaloniaEditorPanel().AutoSolveOnEdit(reactor);
                    var solver = new AvaloniaEditorPanel().AutoSolveOnEdit(reactor);
                    var heatTab = new TabItem { Header = L10n.T("Heat Exchange"), Content = heat };
                    TextBlock modeHint = null;
                    void UpdateMode()
                    {
                        heatTab.IsEnabled = reactor.ReactorOperationMode == OperationMode.HeatExchange;
                        if (modeHint == null) return;
                        modeHint.Text = reactor.ReactorOperationMode switch
                        {
                            OperationMode.OutletTemperature => L10n.T("Temperature varies linearly from the feed to the specified outlet temperature."),
                            OperationMode.NonIsothermalNonAdiabatic => L10n.T("Connect an energy stream and specify its heat duty. The duty is distributed evenly along the tube."),
                            OperationMode.HeatExchange => L10n.T("Set the coolant temperature and heat transfer coefficient on the Heat Exchange tab."),
                            _ => ""
                        };
                        modeHint.IsVisible = !string.IsNullOrEmpty(modeHint.Text);
                    }
                    AddReactionSetRow(reactor, general, enabled: true);
                    AddOperationModeRows(reactor, general, nonAdiabatic: true, heatExchange: true, modeChanged: UpdateMode);
                    modeHint = general.CreateAndAddDescriptionRow("");
                    UpdateMode();
                    general.CreateAndAddValueUnitRow(reactor, L10n.T("Reactor Volume"), UnitOfMeasure.volume,
                        reactor.Volume, v => reactor.Volume = v);
                    general.CreateAndAddValueUnitRow(reactor, L10n.T("Reactor Length"), UnitOfMeasure.distance,
                        reactor.Length, v => reactor.Length = v);
                    AddDispersionRows(reactor, general);

                    bed.CreateAndAddValueUnitRow(reactor, L10n.T("Catalyst Loading"), UnitOfMeasure.density,
                        reactor.CatalystLoading, v => reactor.CatalystLoading = v);
                    bed.CreateAndAddDescriptionRow(reactor.GetPropertyDescription("Catalyst Loading"));
                    AddNumber(reactor, bed, L10n.T("Catalyst Void Fraction"), reactor.CatalystVoidFraction,
                        v => reactor.CatalystVoidFraction = v);
                    bed.CreateAndAddDescriptionRow(reactor.GetPropertyDescription("Catalyst Void Fraction"));

                    heat.CreateAndAddDescriptionRow(L10n.T("The coolant temperature is constant along the tube."));
                    heat.CreateAndAddValueUnitRow(reactor, L10n.T("Coolant Temperature"), UnitOfMeasure.temperature,
                        reactor.CoolantInletTemperature, v => reactor.CoolantInletTemperature = v);
                    heat.CreateAndAddValueUnitRow(reactor, L10n.T("Overall Heat Transfer Coefficient"), UnitOfMeasure.heat_transf_coeff,
                        reactor.OverallHeatTransferCoefficient, v => reactor.OverallHeatTransferCoefficient = v);
                    UnitOpEditorRows.ValueRow area = null;
                    heat.CreateAndAddCheckBoxRow(L10n.T("Calculate heat transfer area from tube dimensions"),
                        reactor.HeatExchangeAreaCalculationMode == HeatExchangeAreaMode.AutoFromGeometry,
                        (cb, _) =>
                        {
                            var auto = cb.IsChecked == true;
                            reactor.GetFlowsheet().RegisterSnapshot(SnapshotType.ObjectData, reactor);
                            reactor.HeatExchangeAreaCalculationMode = auto ? HeatExchangeAreaMode.AutoFromGeometry : HeatExchangeAreaMode.UserSpecified;
                            if (area != null) area.IsEnabled = !auto;
                        });
                    area = heat.CreateAndAddValueUnitRow(reactor, L10n.T("Heat Transfer Area"), UnitOfMeasure.area,
                        reactor.HeatExchangeArea, v => reactor.HeatExchangeArea = v,
                        enabled: reactor.HeatExchangeAreaCalculationMode == HeatExchangeAreaMode.UserSpecified);

                    void SetInteger(NumericUpDown ed, Action<int> set)
                    {
                        if (!ed.Value.HasValue) return;
                        reactor.GetFlowsheet().RegisterSnapshot(SnapshotType.ObjectData, reactor);
                        set((int)ed.Value.Value);
                    }
                    solver.CreateAndAddNumericEditorRow(L10n.T("Axial Sections"), reactor.NumberOfSections,
                        Reactor_ADR.MinimumSections, Reactor_ADR.MaximumSections, 0, (ed, _) => SetInteger(ed, n => reactor.NumberOfSections = n));
                    solver.CreateAndAddDescriptionRow(reactor.GetPropertyDescription("Axial Sections"));
                    solver.CreateAndAddNumericEditorRow(L10n.T("Maximum Iterations"), reactor.MaximumIterations, 1, int.MaxValue, 0,
                        (ed, _) => SetInteger(ed, n => reactor.MaximumIterations = n));
                    AddNumber(reactor, solver, L10n.T("Convergence Tolerance"), reactor.Tolerance, v => reactor.Tolerance = v);
                    var tabs = new TabControl();
                    tabs.Items.Add(new TabItem { Header = L10n.T("General"), Content = general });
                    tabs.Items.Add(new TabItem { Header = L10n.T("Catalyst"), Content = bed });
                    tabs.Items.Add(heatTab);
                    tabs.Items.Add(new TabItem { Header = L10n.T("Solver"), Content = solver });
                    panel.Children.Add(tabs);
                },
                results: panel =>
                {
                    if (reactor.Profile.Count == 0) return;
                    BuildResults(reactor, panel);
                    panel.CreateAndAddLabelRow(L10n.T("Reactor Conditions"));
                    panel.CreateAndAddResultRow(reactor, L10n.T("Outlet Temperature"), UnitOfMeasure.temperature, reactor.OutletTemperature);
                    panel.CreateAndAddResultRow(reactor, L10n.T("Reactor Diameter"), UnitOfMeasure.diameter, reactor.Diameter);
                    panel.CreateAndAddResultRow(reactor, L10n.T("Residence Time"), UnitOfMeasure.time, reactor.ResidenceTime);
                    panel.CreateAndAddResultRow(L10n.T("Inlet Péclet Number"), reactor.CalculatedPecletNumber.ToString("G6"));
                    var su = reactor.GetFlowsheet().FlowsheetOptions.SelectedUnitSystem;
                    const string coefficient = "Calculated Axial Dispersion Coefficient";
                    panel.CreateAndAddResultRow(L10n.T("Calculated Axial Dispersion Coefficient"),
                        ((double)reactor.GetPropertyValue(coefficient, su)).ToString("G6"), reactor.GetPropertyUnit(coefficient, su));
                    panel.CreateAndAddResultRow(L10n.T("Solver Iterations"), reactor.Iterations.ToString());
                    panel.CreateAndAddResultRow(L10n.T("Residual Norm"), reactor.ResidualNorm.ToString("G4"));
                    AddHeatExchangeResults(reactor, panel);
                    if (reactor.ReactionExtents.Count > 0)
                    {
                        panel.CreateAndAddLabelRow(L10n.T("Reaction Extents"));
                        var reactions = reactor.GetFlowsheet().Reactions;
                        foreach (var extent in reactor.ReactionExtents)
                            panel.CreateAndAddResultRow(reactor, reactions.TryGetValue(extent.Key, out var r) ? r.Name : extent.Key,
                                UnitOfMeasure.molarflow, extent.Value);
                    }
                    AddAxialProfile(reactor, panel);
                });
            editor.SetValue(AvaloniaEditorPanel.StackLabelsWhenNarrowProperty, true);
            return editor;
        }

        private static void AddNumber(Reactor_ADR reactor, AvaloniaEditorPanel panel, string label,
            double value, Action<double> set)
        {
            panel.CreateAndAddTextBoxRow("G12", label, value, (tb, _) =>
            {
                if (!UnitOpEditorRows.TryParse(tb.Text, out var number) || double.IsNaN(number) || double.IsInfinity(number))
                {
                    tb.Text = value.ToString("G12");
                    return;
                }
                reactor.GetFlowsheet().RegisterSnapshot(SnapshotType.ObjectData, reactor);
                value = number;
                set(number);
            });
        }

        private static void AddDispersionRows(Reactor_ADR reactor, AvaloniaEditorPanel panel)
        {
            var pe = new AvaloniaEditorPanel().AutoSolveOnEdit(reactor);
            var dax = new AvaloniaEditorPanel().AutoSolveOnEdit(reactor);
            void Apply()
            {
                var byPe = reactor.DispersionMode == Reactor_ADR.DispersionSpecification.PecletNumber;
                pe.IsVisible = byPe;
                dax.IsVisible = !byPe;
            }

            panel.CreateAndAddDropDownRow(L10n.T("Dispersion Specification"),
                new List<string> { L10n.T("Péclet Number"), L10n.T("Coefficient") },
                (int)reactor.DispersionMode, (dd, _) =>
                {
                    if (dd.SelectedIndex < 0) return;
                    reactor.GetFlowsheet().RegisterSnapshot(SnapshotType.ObjectData, reactor);
                    reactor.DispersionMode = (Reactor_ADR.DispersionSpecification)dd.SelectedIndex;
                    Apply();
                });
            AddNumber(reactor, pe, L10n.T("Péclet Number"), reactor.PecletNumber, v => reactor.PecletNumber = v);
            pe.CreateAndAddDescriptionRow(reactor.GetPropertyDescription("Péclet Number"));
            dax.CreateAndAddValueUnitRow(reactor, L10n.T("Axial Dispersion Coefficient"), UnitOfMeasure.diffusivity,
                reactor.AxialDispersionCoefficient, v => reactor.AxialDispersionCoefficient = v);
            dax.CreateAndAddDescriptionRow(reactor.GetPropertyDescription("Axial Dispersion Coefficient"));
            panel.Children.Add(pe);
            panel.Children.Add(dax);
            Apply();
        }

        private static void AddAxialProfile(Reactor_ADR reactor, AvaloniaEditorPanel panel)
        {
            var names = reactor.GetChartModelNames();
            var plot = new XYPlot { Height = 290 };
            void Show(int index)
            {
                if (index < 0 || reactor.GetChartModel(names[index]) is not PlotModel model) return;
                plot.Clear();
                plot.XAxisTitle = model.Axes[0].Title;
                plot.YAxisTitle = model.Axes[1].Title;
                foreach (var line in model.Series.OfType<LineSeries>())
                    plot.AddSeries(line.Title, line.Points.Select(p => p.X).ToArray(), line.Points.Select(p => p.Y).ToArray());
                plot.InvalidateVisual();
            }
            var quantities = new List<string> { L10n.T("Concentration"), L10n.T("Molar Flow"), L10n.T("Temperature"), L10n.T("Pressure") };
            panel.CreateAndAddDropDownRow(L10n.T("Axial Profile"), quantities, 0,
                (dd, _) => Show(dd.SelectedIndex));
            Show(0);
            panel.Children.Add(plot);
            panel.CreateAndAddDescriptionRow(L10n.T("The first point is inside the reactor. Axial mixing can make it differ from the feed."));
            panel.CreateAndAddButtonRow(L10n.T("Copy all profiles"), null, async (_, _) =>
            {
                var clipboard = TopLevel.GetTopLevel(plot)?.Clipboard;
                if (clipboard != null)
                    await clipboard.SetTextAsync(reactor.GetProfileTable(reactor.GetFlowsheet().FlowsheetOptions.SelectedUnitSystem,
                        CultureInfo.CurrentCulture));
            });
        }
    }
}
