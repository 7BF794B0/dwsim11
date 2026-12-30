using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia.Controls;
using DWSIM.Interfaces.Enums;
using DWSIM.Localization;
using DWSIM.UI.Shared.Avalonia;
using DWSIM.UnitOperations.Reactors;

namespace DWSIM.UI.Desktop.Editors
{
    public static partial class ReactorEditors
    {
        public static Control Build(Reactor_SemiBatch reactor)
        {
            UnitOpEditorRows.ValueRow outlet = null;
            var selectedProfile = 0;
            var editor = UnitOpEditor.Build(reactor, liveResults: true,
                input: panel =>
                {
                    AddReactionSetRow(reactor, panel, enabled: true);
                    panel.CreateAndAddDescriptionRow(L10n.T("Use cycle-average flows for both inlets. The initial charge enters at time zero. The product leaves at the end of the batch."));
                    var cycle = new AvaloniaEditorPanel().AutoSolveOnEdit(reactor);
                    var thermal = new AvaloniaEditorPanel().AutoSolveOnEdit(reactor);
                    var solver = new AvaloniaEditorPanel().AutoSolveOnEdit(reactor);

                    cycle.CreateAndAddValueUnitRow(reactor, L10n.T("Batch Duration"), UnitOfMeasure.time,
                        reactor.BatchDuration, v => reactor.BatchDuration = v);
                    cycle.CreateAndAddDescriptionRow(reactor.GetPropertyDescription("Batch Duration"));
                    cycle.CreateAndAddValueUnitRow(reactor, L10n.T("Turnaround Time"), UnitOfMeasure.time,
                        reactor.TurnaroundTime, v => reactor.TurnaroundTime = v);
                    cycle.CreateAndAddDescriptionRow(reactor.GetPropertyDescription("Turnaround Time"));
                    cycle.CreateAndAddLabelRow(L10n.T("Metered Feed"));
                    cycle.CreateAndAddValueUnitRow(reactor, L10n.T("Feed Start Time"), UnitOfMeasure.time,
                        reactor.FeedStartTime, v => reactor.FeedStartTime = v);
                    cycle.CreateAndAddValueUnitRow(reactor, L10n.T("Feed Duration"), UnitOfMeasure.time,
                        reactor.FeedDuration, v => reactor.FeedDuration = v);
                    cycle.CreateAndAddDescriptionRow(reactor.GetPropertyDescription("Feed Duration"));
                    cycle.CreateAndAddDropDownRow(L10n.T("Feed Pattern"),
                        new List<string> { L10n.T("Constant Rate"), L10n.T("Linear Increase"), L10n.T("Linear Decrease") },
                        (int)reactor.FeedMode, (dd, _) =>
                        {
                            if (dd.SelectedIndex < 0) return;
                            reactor.GetFlowsheet().RegisterSnapshot(SnapshotType.ObjectData, reactor);
                            reactor.FeedMode = (Reactor_SemiBatch.FeedPattern)dd.SelectedIndex;
                        });
                    cycle.CreateAndAddLabelRow(L10n.T("Reactor"));
                    cycle.CreateAndAddValueUnitRow(reactor, L10n.T("Vessel Capacity"), UnitOfMeasure.volume,
                        reactor.Volume, v => reactor.Volume = v);
                    cycle.CreateAndAddDescriptionRow(reactor.GetPropertyDescription("Vessel Capacity"));
                    cycle.CreateAndAddValueUnitRow(reactor, L10n.T("Catalyst Mass"), UnitOfMeasure.mass,
                        reactor.CatalystAmount, v => reactor.CatalystAmount = v);

                    var jacket = new AvaloniaEditorPanel().AutoSolveOnEdit(reactor);
                    TextBlock modeHint = null;
                    void UpdateMode()
                    {
                        jacket.IsVisible = reactor.ReactorOperationMode == OperationMode.HeatExchange;
                        if (modeHint == null) return;
                        modeHint.Text = reactor.ReactorOperationMode switch
                        {
                            OperationMode.Isothermic => L10n.T("The reactor stays at the temperature of the initial charge."),
                            OperationMode.OutletTemperature => L10n.T("Temperature varies linearly from the initial charge to the specified discharge temperature."),
                            OperationMode.NonIsothermalNonAdiabatic => L10n.T("Specify the cycle-average duty in the energy stream. Heat is applied uniformly during the batch."),
                            OperationMode.HeatExchange => L10n.T("The jacket temperature and heat transfer area stay constant throughout the batch."),
                            _ => L10n.T("No heat enters or leaves the reactor through the jacket.")
                        };
                    }
                    outlet = AddOperationModeRows(reactor, thermal, nonAdiabatic: true, heatExchange: true, modeChanged: UpdateMode);
                    thermal.CreateAndAddDescriptionRow(L10n.T("The vessel pressure is the lower inlet pressure minus the pressure drop."));
                    modeHint = thermal.CreateAndAddDescriptionRow("");
                    jacket.CreateAndAddValueUnitRow(reactor, L10n.T("Coolant Temperature"), UnitOfMeasure.temperature,
                        reactor.CoolantInletTemperature, v => reactor.CoolantInletTemperature = v);
                    jacket.CreateAndAddValueUnitRow(reactor, L10n.T("Overall Heat Transfer Coefficient"), UnitOfMeasure.heat_transf_coeff,
                        reactor.OverallHeatTransferCoefficient, v => reactor.OverallHeatTransferCoefficient = v);
                    jacket.CreateAndAddValueUnitRow(reactor, L10n.T("Heat Transfer Area"), UnitOfMeasure.area,
                        reactor.HeatExchangeArea, v => reactor.HeatExchangeArea = v);
                    thermal.Children.Add(jacket);
                    UpdateMode();

                    void SetInteger(NumericUpDown ed, Action<int> set)
                    {
                        if (!ed.Value.HasValue) return;
                        reactor.GetFlowsheet().RegisterSnapshot(SnapshotType.ObjectData, reactor);
                        set((int)ed.Value.Value);
                    }
                    solver.CreateAndAddNumericEditorRow(L10n.T("Profile Intervals"), reactor.ProfileIntervals,
                        Reactor_SemiBatch.MinimumIntervals, Reactor_SemiBatch.MaximumIntervals, 0,
                        (ed, _) => SetInteger(ed, n => reactor.ProfileIntervals = n));
                    solver.CreateAndAddDescriptionRow(reactor.GetPropertyDescription("Profile Intervals"));
                    AddNumber(reactor, solver, L10n.T("Relative Tolerance"), reactor.RelativeTolerance, v => reactor.RelativeTolerance = v);
                    solver.CreateAndAddNumericEditorRow(L10n.T("Maximum Rate Evaluations"), reactor.MaximumEvaluations,
                        1, int.MaxValue, 0, (ed, _) => SetInteger(ed, n => reactor.MaximumEvaluations = n));
                    var tabs = new TabControl();
                    tabs.Items.Add(new TabItem { Header = L10n.T("Cycle"), Content = cycle });
                    tabs.Items.Add(new TabItem { Header = L10n.T("Thermal Mode"), Content = thermal });
                    tabs.Items.Add(new TabItem { Header = L10n.T("Solver"), Content = solver });
                    panel.Children.Add(tabs);
                },
                results: panel =>
                {
                    if (reactor.Profile.Count == 0 || !string.IsNullOrEmpty(reactor.ErrorMessage)) return;
                    if (reactor.ReactorOperationMode != OperationMode.OutletTemperature)
                        outlet.Refresh(reactor.OutletTemperature);
                    var fs = reactor.GetFlowsheet();
                    panel.CreateAndAddResultRow(reactor, L10n.T("Cycle Time"), UnitOfMeasure.time, reactor.CycleTime);
                    panel.CreateAndAddResultRow(reactor, L10n.T("Initial Mass"), UnitOfMeasure.mass, reactor.InitialMass);
                    panel.CreateAndAddResultRow(reactor, L10n.T("Metered Mass"), UnitOfMeasure.mass, reactor.FeedMass);
                    if (reactor.FeedMass > 0)
                    {
                        panel.CreateAndAddResultRow(reactor, L10n.T("Mean Dosing Rate"), UnitOfMeasure.massflow, reactor.MeanFeedRate);
                        panel.CreateAndAddResultRow(reactor, L10n.T("Peak Dosing Rate"), UnitOfMeasure.massflow, reactor.PeakFeedRate);
                    }
                    panel.CreateAndAddResultRow(reactor, L10n.T("Final Mass"), UnitOfMeasure.mass, reactor.FinalMass);
                    panel.CreateAndAddResultRow(reactor, L10n.T("Initial Volume"), UnitOfMeasure.volume, reactor.InitialVolume);
                    panel.CreateAndAddResultRow(reactor, L10n.T("Final Volume"), UnitOfMeasure.volume, reactor.FinalVolume);
                    panel.CreateAndAddResultRow(reactor, L10n.T("Peak Volume"), UnitOfMeasure.volume, reactor.PeakVolume);
                    panel.CreateAndAddResultRow(reactor, L10n.T("Peak Temperature"), UnitOfMeasure.temperature, reactor.PeakTemperature);
                    panel.CreateAndAddResultRow(reactor, L10n.T("Outlet Temperature"), UnitOfMeasure.temperature, reactor.OutletTemperature);
                    panel.CreateAndAddResultRow(reactor, L10n.T("Heat per Batch"), UnitOfMeasure.heat, reactor.BatchHeat);
                    panel.CreateAndAddResultRow(reactor, L10n.T("Heat Duty"), UnitOfMeasure.heatflow, reactor.DeltaQ);
                    panel.CreateAndAddResultRow(L10n.T("Rate Evaluations"), reactor.Evaluations.ToString());
                    panel.CreateAndAddDescriptionRow(reactor.GetPropertyDescription("Heat Duty"));

                    AddReactorProfile(reactor, panel, L10n.T("Batch Profile"),
                        reactor.GetChartModelNames().Select(name => L10n.T(name)).ToList(),
                        () => reactor.GetProfileTable(fs.FlowsheetOptions.SelectedUnitSystem, CultureInfo.CurrentCulture),
                        selected: selectedProfile, changed: i => selectedProfile = i);

                    panel.CreateAndAddLabelRow(L10n.T("Compound Conversions"));
                    UiTranslator.SetNoTranslate(ResultsTable.For(panel), true);
                    foreach (var item in reactor.ComponentConversions)
                        panel.CreateAndAddResultRow(reactor, item.Key, item.Value * 100, "%");
                    panel.CreateAndAddLabelRow(L10n.T("Reaction Extents"));
                    UiTranslator.SetNoTranslate(ResultsTable.For(panel), true);
                    foreach (var item in reactor.ReactionExtents)
                        panel.CreateAndAddResultRow(reactor, fs.Reactions.TryGetValue(item.Key, out var r) ? r.Name : item.Key,
                            UnitOfMeasure.mole, item.Value);
                    panel.CreateAndAddLabelRow(L10n.T("Final Amounts"));
                    UiTranslator.SetNoTranslate(ResultsTable.For(panel), true);
                    foreach (var item in reactor.Profile.Last().Amounts)
                        panel.CreateAndAddResultRow(reactor, item.Key, UnitOfMeasure.mole, item.Value);
                });
            editor.SetValue(AvaloniaEditorPanel.StackLabelsWhenNarrowProperty, true);
            return editor;
        }
    }
}
