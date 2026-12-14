//    The Compound Creator wizard in the cross-platform interface: how it opens.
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

using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Threading;
using DWSIM.Automation.DynamicRunner.Wizards;
using DWSIM.Interfaces;

namespace DWSIM.UI.Desktop.Avalonia;

/// <summary>Opens the Compound Creator wizard, beside its owner or as a dialog.</summary>
internal static class CompoundCreatorActions
{
    /// <summary>
    /// Opens the wizard beside the owner without blocking it. <paramref name="studyPath"/> opens a study,
    /// <paramref name="start"/> picks a starting point and <paramref name="source"/> a source.
    /// </summary>
    public static Task ShowAsync(Window owner, IFlowsheet flowsheet, string? studyPath = null, string? start = null, string? source = null)
    {
        var s = CompoundCreatorWizard.Create(flowsheet.AvailableCompounds, flowsheet, null, studyPath, start, source);
        return WelcomeWizardWindow.ShowAsync(owner, s.Wizard);
    }

    /// <summary>
    /// Opens the wizard as a dialog, for the compound settings of a simulation, and returns the compound that it
    /// added to the simulation, or null.
    /// </summary>
    public static async Task<ICompoundConstantProperties?> RunAsync(Window owner, IFlowsheet flowsheet, string? start = null, string? source = null)
    {
        var s = CompoundCreatorWizard.Create(flowsheet.AvailableCompounds, flowsheet, null, null, start, source);
        await WelcomeWizardWindow.RunAsync(owner, s.Wizard);
        return s.AddedToSimulation;
    }
}
