namespace DWSIM.UI.Desktop.Avalonia;

/// <summary>
/// Texts that the windows show, but that the engine or the palette code keep as names: the palette
/// groups, the industry filters and the kinds of the log. The windows pass them to L10n.T when they
/// show them. The program doesn't read this class: it only lists the texts, and the extractor takes
/// every literal of this file into the catalog (see "literalFiles" in locales/l10n.json).
/// </summary>
internal static class EngineTexts
{
    internal static readonly string[] SemiBatchReactor =
    {
        "Semi-Batch Reactor", "Semi-Batch Reactors",
        "Stirred reactor with an initial charge, a metered feed and a final batch discharge.",
        "Initial Charge", "Metered Feed", "Batch Product", "Amount Profile", "Volume Profile",
        "Cumulative Feed", "Cumulative Heat", "Dosing Rate", "Maximum Rate Evaluations", "Relative Tolerance"
    };

    internal static readonly string[] YieldReactor =
    {
        "Yield Reactor (RYield)", "Yield Reactors",
        "Distributes the non-inert feed among products using specified mass or molar yields.",
        "Total Mass Yield"
    };

    internal static readonly string[] AxialDispersion =
    {
        "Axial Dispersion Reactor", "Axial Dispersion Reactors",
        "Tubular reactor with axial mixing, kinetic reactions and Danckwerts boundary conditions.",
        "Concentration Profile", "Molar Flow Profile", "Temperature Profile", "Pressure Profile",
        "Outlet", "Dispersion Specification", "Heat Duty", "Péclet Number", "Convergence Tolerance",
    };

    internal static readonly string[] PaletteGroups =
    {
        "Streams", "Refining", "Biochemical", "Premium", "Pressure Changers", "Separators",
        "Mixers/Splitters", "Heat Exchangers", "Reactors", "Columns", "Solids", "Clean Power",
        "Electrolyzers", "User Models", "CAPE-OPEN", "Logical", "Other",
    };

    // DWSIM.SharedClasses.PaletteIndustry
    internal static readonly string[] Industries =
    {
        "Oil, Gas and Refining", "Chemicals and Polymers", "Fertilizers and Inorganics", "Pharma and Food",
        "Sugar and Ethanol", "Pulp and Paper", "Minerals and Cement", "Water and Electrolytes",
        "Wastewater Treatment", "Bioprocess", "Power and Utilities",
    };

    internal static readonly string[] LogKinds = { "Warning", "Error", "Tip", "Message" };
}
