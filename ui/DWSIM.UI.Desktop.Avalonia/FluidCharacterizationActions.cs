//    The Fluid Characterization wizard in the Avalonia interface: how it opens and the clipboard it reads.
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
using Avalonia.Controls;
using DWSIM.Automation.DynamicRunner.Wizards;
using DWSIM.Interfaces;
using DWSIM.Localization;

namespace DWSIM.UI.Desktop.Avalonia;

/// <summary>Opens the Fluid Characterization wizard and pastes the clipboard into it.</summary>
internal sealed class FluidCharacterizationActions : IWizardActionHost
{
    public bool Supports(string actionId) => actionId == FluidCharacterizationWizard.Actions.PasteClipboard;

    public async Task RunAsync(string actionId, WizardActionContext context)
    {
        var s = FluidCharacterizationWizard.Of(context.Wizard);
        var owner = context.Owner as Window;
        if (s == null || owner == null) return;
        var clipboard = TopLevel.GetTopLevel(owner)?.Clipboard;
        var text = clipboard == null ? null : await clipboard.GetTextAsync();
        if (string.IsNullOrWhiteSpace(text)) throw new InvalidOperationException(L10n.T("The clipboard doesn't have any text."));
        s.ImportText(text);
    }

    /// <summary>Opens the wizard beside the owner without blocking it, with <paramref name="start"/> as the starting point.</summary>
    public static Task ShowAsync(Window owner, IFlowsheet flowsheet, string? start = null)
    {
        var s = FluidCharacterizationWizard.Create(flowsheet.AvailableCompounds, flowsheet, new FluidCharacterizationActions(), start);
        return WelcomeWizardWindow.ShowAsync(owner, s.Wizard);
    }

    /// <summary>Opens the wizard as a dialog and waits until it closes. Returns true when Finish ran.</summary>
    public static async Task<bool> RunAsync(Window owner, IFlowsheet flowsheet, string? start = null)
    {
        var s = FluidCharacterizationWizard.Create(flowsheet.AvailableCompounds, flowsheet, new FluidCharacterizationActions(), start);
        await WelcomeWizardWindow.RunAsync(owner, s.Wizard);
        return s.Report.Count > 0;
    }
}
