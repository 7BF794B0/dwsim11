//    The windows that the Data Regression wizard opens in the cross-platform interface.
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
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using DWSIM.Automation.DynamicRunner.Wizards;
using DWSIM.Interfaces;
using DWSIM.Localization;
using DWSIM.SharedClasses.DataRegression.Reporting;
using DWSIM.UI.Shared.Avalonia;

namespace DWSIM.UI.Desktop.Avalonia;

/// <summary>Opens the Data Regression wizard and runs its searches of the KDB and of the local database.</summary>
internal sealed class DataRegressionActions : IWizardActionHost
{
    public bool Supports(string actionId) =>
        actionId == DataRegressionWizard.Actions.SearchKdb || actionId == DataRegressionWizard.Actions.SearchLocal ||
        actionId == DataRegressionWizard.Actions.PasteClipboard;

    public Task RunAsync(string actionId, WizardActionContext context)
    {
        var s = DataRegressionWizard.Of(context.Wizard);
        var owner = context.Owner as Window;
        if (s == null || owner == null) return Task.CompletedTask;
        if (actionId == DataRegressionWizard.Actions.PasteClipboard) return PasteAsync(s, owner);
        if (string.IsNullOrEmpty(s.Compound1) || string.IsNullOrEmpty(s.Compound2))
            throw new InvalidOperationException(L10n.T("Pick the two compounds first."));
        return actionId == DataRegressionWizard.Actions.SearchKdb ? SearchKdbAsync(s, owner) : SearchLocalAsync(s, owner);
    }

    private static async Task PasteAsync(DataRegressionWizard s, Window owner)
    {
        var clipboard = TopLevel.GetTopLevel(owner)?.Clipboard;
        var text = clipboard == null ? null : await clipboard.GetTextAsync();
        if (string.IsNullOrWhiteSpace(text)) throw new InvalidOperationException(L10n.T("The clipboard doesn't have any text."));
        s.ImportText(text);
    }

    private static async Task SearchKdbAsync(DataRegressionWizard s, Window owner)
    {
        var dlg = new KdbSearchDialog(s.Compound1!, s.Compound2!);
        await dlg.ShowDialog(owner);
        if (dlg.SelectedPoints == null) return;
        s.AddPoints(dlg.SelectedPoints, dlg.SelectedTUnit ?? s.TemperatureUnit, dlg.SelectedPUnit ?? s.PressureUnit, dlg.ReplaceExisting);
    }

    private static async Task SearchLocalAsync(DataRegressionWizard s, Window owner)
    {
        if (!DWSIM.PhaseEquilibriumData.Index.PhaseEqBundle.IsInstalled())
        {
            var question = L10n.T("The local phase equilibrium database isn't installed. Download the database now (about 94 MB, 800 MB once installed)? It goes to {0}.",
                DWSIM.PhaseEquilibriumData.Index.PhaseEqBundle.DefaultDbPath());
            if (!await AskAsync(owner, question)) return;
            var dl = new PhaseEqDownloadDialog();
            await dl.ShowDialog(owner);
            if (!dl.Succeeded) throw new InvalidOperationException(L10n.T("The database wasn't installed."));
        }
        var filter = PhaseEqDatasetLoader.TypeFilterFor(s.DataType);
        var dlg = new PhaseEqSearchDialog(s.Compound1!, s.Compound2!, filter, s.TemperatureUnit, s.PressureUnit);
        await dlg.ShowDialog(owner);
        if (dlg.SelectedPoints == null) return;
        s.AddPoints(dlg.SelectedPoints, s.TemperatureUnit, s.PressureUnit, dlg.ReplaceExisting);
    }

    private static async Task<bool> AskAsync(Window owner, string question)
    {
        var result = false;
        var dlg = new Window
        {
            Title = L10n.T("Data Regression"),
            SizeToContent = SizeToContent.WidthAndHeight,
            CanResize = false,
            ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
        };
        IconHelper.ApplyWindowIcon(dlg);
        var yes = new Button { Content = L10n.T("Yes"), MinWidth = UiScale.Size(80) };
        var no = new Button { Content = L10n.T("No"), MinWidth = UiScale.Size(80), Margin = new Thickness(UiScale.Size(8), 0, 0, 0) };
        yes.Classes.Add("dialog");
        no.Classes.Add("dialog");
        yes.Click += (_, _) => { result = true; dlg.Close(); };
        no.Click += (_, _) => dlg.Close();
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, UiScale.Size(16), 0, 0) };
        buttons.Children.Add(yes);
        buttons.Children.Add(no);
        var panel = new StackPanel { Margin = new Thickness(UiScale.Size(20)), MaxWidth = UiScale.Size(460) };
        panel.Children.Add(new TextBlock { Text = question, TextWrapping = TextWrapping.Wrap });
        panel.Children.Add(buttons);
        dlg.Content = panel;
        await dlg.ShowDialog(owner);
        return result;
    }

    /// <summary>
    /// Opens the wizard beside the owner without blocking it. <paramref name="casePath"/> opens a case, and
    /// <paramref name="openCase"/> starts on Open a Saved Case.
    /// </summary>
    public static Task ShowAsync(Window owner, IFlowsheet flowsheet, string? casePath = null, bool openCase = false)
    {
        var s = DataRegressionWizard.Create(flowsheet.AvailableCompounds, flowsheet, new DataRegressionActions(), casePath, openCase);
        return WelcomeWizardWindow.ShowAsync(owner, s.Wizard);
    }

    /// <summary>
    /// Opens the wizard for a pair and a model of a property package editor, and waits until it closes. Returns the
    /// parameters when the user clicked Finish, or null.
    /// </summary>
    public static IInteractionParameter? RunForEditor(Window owner, IFlowsheet flowsheet, string comp1, string comp2, string model)
    {
        var s = DataRegressionWizard.Create(flowsheet.AvailableCompounds, flowsheet, new DataRegressionActions(),
            callbackPair: Tuple.Create(comp1, comp2), callbackModel: model);
        var frame = new DispatcherFrame();
        WelcomeWizardWindow.RunAsync(owner, s.Wizard).ContinueWith(_ => frame.Continue = false, TaskScheduler.FromCurrentSynchronizationContext());
        Dispatcher.UIThread.PushFrame(frame);
        return s.Transferred;
    }
}
