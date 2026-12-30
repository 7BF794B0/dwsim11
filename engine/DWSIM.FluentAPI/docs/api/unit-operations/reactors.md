# Reactors

All reactor builders inherit `ReactorBuilder<TObject, TSelf>`, which adds:

| Method | Notes |
|---|---|
| `WithOperationMode(OperationMode mode)` | `Isothermic`, `Adiabatic`, `OutletTemperature`, `NonIsothermalNonAdiabatic`, `HeatExchange`. |
| `Isothermal()` / `Adiabatic()` | Convenience shortcuts. |
| `WithReactionSet(string id)` | Binds the reactor to a reaction set. |
| `WithReactionSet(ReactionSetBuilder set)` | Same, by builder reference. |
| `WithPressureDrop(dp)` | Inlet→outlet pressure drop. |
| `HeatDutyKW` | Read-back after `Solve` (kW). |

## Conversion reactor

```csharp
var r1 = fs.DefineConversionReaction(
    "R1",
    new Dictionary<string, double> {
        ["Methane"] = -1, ["Water"] = -2, ["Carbon dioxide"] = 1, ["Hydrogen"] = 4 },
    baseCompound: "Methane", phase: "Vapor", conversionExpression: "50");

fs.ReactionSet("Set1").Add(r1);

fs.AddConversionReactor("R-1")
  .Isothermal()
  .WithReactionSet("Set1")
  .ConnectFeed(feed)
  .ConnectProduct(gasOut, 0)
  .ConnectProduct(liqOut, 1)
  .ConnectEnergyFeed(heat, 1);
```

`Object.ComponentConversions` exposes the per-compound conversion after
`Solve`.

## Yield reactor (RYield)

`AddYieldReactor(tag)` and `AddRYield(tag)` create a steady-state reactor with
one feed and one mixed outlet. Specify the distribution of products directly.
No reaction set is required.

```csharp
var fs = Flowsheet.Create()
    .WithCompounds("N-butane", "Isobutane", "Nitrogen")
    .WithPropertyPackage(PropertyPackages.PengRobinson);
var feed = fs.AddMaterialStream("Feed").At(450.Kelvin(), 2.Bar())
    .WithMassFlow(1.KgPerSecond())
    .WithComposition(c => c.Mass("N-butane", 0.8).Mass("Nitrogen", 0.2));
var product = fs.AddMaterialStream("Product");
var reactor = fs.AddRYield("RYield-1").Isothermal()
    .WithMassYield("N-butane", 0.25)
    .WithMassYield("Isobutane", 0.75)
    .WithInert("Nitrogen")
    .WithPressureDrop(0.1.Bar())
    .ConnectFeed(feed).ConnectProduct(product)
    .ConnectEnergyFeed(fs.AddEnergyStream("Duty"));
fs.Solve();
double isobutane = reactor.ProductMassFlows["Isobutane"];  // 0.6 kg/s
double duty = reactor.HeatDutyKW;                         // about -96.71 kW
```

Both `WithMassYield` (kg/kg) and `WithMolarYield` (kmol/kg) use one kilogram
of non-inert feed as the denominator. They can be used together. The reactor
converts molar yields to mass yields and divides each by their total. Include
unreacted material explicitly. Omitted compounds have zero yield. In this example,
0.8 kg/s is distributed and 0.2 kg/s of nitrogen passes through unchanged.

The default mode is isothermal. Use `Adiabatic()` for zero heat input or
`WithOutletTemperature(475.Kelvin())` to calculate the required duty. In those
modes an optional energy stream connected to input 1 receives the duty. To
supply a duty and solve for temperature, use
`WithHeatDuty(fs.AddEnergyStream("Q").WithEnergyFlow(25.Kilowatts()))`
in place of `ConnectEnergyFeed`. A positive duty adds heat.

After solving, `NormalizedMassYields` contains kg/kg values for the non-inerts,
and `ProductMassFlows` contains all outlet flows in kg/s. Use
`Object.ElementBalanceAvailable` and `Object.ElementErrors` to check the
relative element imbalances. The model conserves mass even when the specified
yields violate an element balance. See the [builder reference](../../api-reference/dwsim-automation-fluentapi-builders-yieldreactorbuilder.md)
for the full list of yield methods.

## Equilibrium / Gibbs reactor

`AddEquilibriumReactor`, `AddGibbsReactor`, `AddReaktoroGibbsReactor` —
inherit the common reactor surface; configure the reaction set / phase
options via the typed builder. Gibbs reactors do not need an explicit
reaction set when given a list of compounds.

## CSTR / PFR

| Builder | Setters |
|---|---|
| `CSTRBuilder` | `WithVolume(v)`, `WithHeadspaceFraction(f)`, `WithIsothermalTemperature(t)`, `WithCatalystAmountKg(kg)` |
| `PFRBuilder` | `WithVolume(v)` |

CSTR and PFR consume **kinetic** reactions (`DefineKineticReaction`) or
**heterogeneous catalytic** reactions (`DefineHetCatReaction`).

```csharp
var rxn = fs.DefineKineticReaction(
    "R-Kin",
    stoichiometry, directOrders, reverseOrders,
    baseCompound: "Methane", phase: "Vapor",
    basis: "Molar Concentration", amountUnits: "mol/L", rateUnits: "mol/[L.min.]",
    aForward: 1.0e10, eForward: 80_000);
fs.ReactionSet("Kinetic").Add(rxn);

fs.AddCSTR("CSTR-1")
  .WithVolume(2.5.CubicMeters())
  .WithIsothermalTemperature(800.Kelvin())
  .WithReactionSet("Kinetic")
  .ConnectFeed(feed)
  .ConnectProduct(prod);
```

See [Reactions](../reactions.md) for the full reaction-definition reference.

### PFR solver limits

Set a positive integer on the reactor or edit the same value on its **Advanced** tab.
The flowsheet saves each reactor's limits. Older files use the defaults below.

| Property | Default | What it counts |
|---|---:|---|
| `MaximumOdeSolverCalls` | 10,000 | All accepted and rejected calls for one reaction group in one volume step and temperature iteration |
| `MaximumConsecutiveRejections` | 30 | Rejections since the last full or partial advance |
| `MaximumTemperatureIterations` | 100,000 | Temperature iterations for one reaction group in one volume step |
| `MaximumStalledTemperatureIterations` | 100 | Iterations since the smallest absolute temperature change so far |

These defaults bound the work a calculation can do. Increasing a limit leaves the volume
step and convergence tolerances unchanged. A calculation can finish on the last allowed call.

For example, a solver that accepts at most 1/8,192 of a volume step needs 16,395 calls
to cover it. The PFR halves the step 13 times, accepts 8,192 substeps and makes 8,190
unsuccessful attempts to double them. To allow this solver to finish, raise the total
call limit for that reactor.

```csharp
var pfr = fs.AddPFR("PFR-1").WithVolume(1.0.CubicMeters()).Object;
pfr.MaximumOdeSolverCalls = 20_000;
```

## Semi-batch reactor

`AddSemiBatchReactor(tag)` integrates one perfectly mixed batch at constant
pressure. Supply **cycle-average** flow rates for both inlets. The initial
charge and metered dose each equal the corresponding flow rate times the
cycle time. At discharge the product flow equals the final inventory divided
by that same time. Leave the metering line disconnected for a closed batch.

This example uses an illustrative first-order rate constant of 0.1 s⁻¹.
Each 12 s cycle begins with 7.2 mol of n-butane and 4.8 mol of nitrogen.
The reactor receives 6 mol of n-butane from 2.25 to 6.75 s. At discharge
(10 s), 6.13971 mol of n-butane remain, giving 53.487% conversion.

```csharp
using System;
using System.Collections.Generic;
using DWSIM.Automation.FluentAPI;

const string a = "N-butane", b = "Isobutane", inert = "Nitrogen";
var fs = Flowsheet.Create().WithCompounds(a, b, inert).WithPropertyPackage(PropertyPackages.Raoult);
var reaction = fs.DefineKineticReaction("Isomerization",
    new Dictionary<string, double> { [a] = -1, [b] = 1 },
    new Dictionary<string, double> { [a] = 1, [b] = 0 },
    new Dictionary<string, double> { [a] = 0, [b] = 1 },
    a, "Vapor", "Molar Concentration", "mol/m3", "mol/[m3.s]", 0.1, 0);
var reactions = fs.ReactionSet("DefaultSet").Add(reaction);
var charge = fs.AddMaterialStream("Charge").At(450.Kelvin(), 1.Bar())
    .WithMolarFlow(1.MolPerSecond()).WithComposition(c => c.Mole(a, 0.6).Mole(inert, 0.4));
var dose = fs.AddMaterialStream("Dose").At(450.Kelvin(), 1.Bar())
    .WithMolarFlow(0.5.MolPerSecond()).WithComposition(c => c.Mole(a, 1));
var batch = fs.AddSemiBatchReactor("SB-1").WithReactionSet(reactions).Isothermal()
    .WithBatchDuration(10.Seconds()).WithTurnaroundTime(2.Seconds())
    .WithFeedWindow(2.25.Seconds(), 4.5.Seconds())
    .WithVolume(0.8.CubicMeters()).WithProfileIntervals(80)
    .ConnectCharge(charge).ConnectMeteredFeed(dose)
    .ConnectProduct(fs.AddMaterialStream("Product"))
    .ConnectEnergyFeed(fs.AddEnergyStream("Duty"));
fs.AutoLayout().Solve();
Console.WriteLine(batch.Object.ComponentConversions[a]);
Console.WriteLine(batch.Profile[batch.Profile.Count - 1].Amounts[a]);
fs.AddChart("Inventory", 500, 100).ForObject("SB-1", "Amount Profile");
fs.Save("SemiBatch.dwxml", compressed: false);
```

The third argument of `WithFeedWindow` accepts
`DWSIM.UnitOperations.Reactors.Reactor_SemiBatch.FeedPattern`.
`Constant` (the default), `LinearIncrease` and `LinearDecrease` distribute
the same dose over the specified window. `WithVolume` limits fluid volume
at accepted solver steps. Zero disables this check. Use
`WithCatalystAmountKg` for heterogeneous reactions.

Choose `Isothermal()` to hold the charge temperature, `Adiabatic()` for
zero heat input, or `WithOutletTemperature(t)` for a linear ramp. Use
`WithJacket(temperature, areaM2, coefficientWPerM2K)` for a constant-temperature
jacket. In these modes the optional energy stream receives the average
duty. `WithHeatDuty(energyStream)` instead reads that stream and distributes
the specified heat uniformly over the active part of the cycle.

`Profile` records time (s), temperature (K), pressure (Pa), fluid volume
(m³), mass and cumulative added mass (kg), instantaneous dosing rate (kg/s),
cumulative heat input (kJ) and compound amounts (mol). Both feed boundaries
are included with the rate on the inside of the dosing window.
`batch.Object.MeteredAmounts` gives the total dose by compound in mol.
`ReactionExtents` gives mol per batch by reaction ID. See the
[builder reference](../../api-reference/dwsim-automation-fluentapi-builders-semibatchreactorbuilder.md).

## Axial dispersion reactor (ADR)

`AddAxialDispersionReactor(tag)` and `AddADR(tag)` create the same steady-state
tubular reactor. Specify the total bed volume, length and either the inlet
Péclet number or a constant axial dispersion coefficient. Lower Péclet numbers
give stronger backmixing.

The following illustrative first-order isomerization gives about 62.55%
conversion at Pe = 10. The rate constant is an example value.

```csharp
using System;
using System.Collections.Generic;
using DWSIM.Automation.FluentAPI;

const string a = "N-butane", b = "Isobutane";
var fs = Flowsheet.Create().WithCompounds(a, b).WithPropertyPackage(PropertyPackages.Raoult);
var rxn = fs.DefineKineticReaction("Isomerization",
    new Dictionary<string, double> { [a] = -1, [b] = 1 },
    new Dictionary<string, double> { [a] = 1, [b] = 0 },
    new Dictionary<string, double> { [a] = 0, [b] = 0 },
    a, "Vapor", "Molar Concentration", "mol/m3", "mol/[m3.s]", 0.1, 0);
var reactions = fs.ReactionSet("DefaultSet").Add(rxn);
var feed = fs.AddMaterialStream("Feed").At(450.Kelvin(), 1.Bar())
    .WithMolarFlow(1.MolPerSecond()).WithComposition(c => c.Mole(a, 1));
var adr = fs.AddADR("ADR-1").Isothermal().WithReactionSet(reactions)
    .WithVolume(0.4.CubicMeters()).WithLength(2.0.Meters())
    .WithPecletNumber(10).WithSections(80)
    .ConnectFeed(feed).ConnectProduct(fs.AddMaterialStream("Product"))
    .ConnectEnergyFeed(fs.AddEnergyStream("Duty"));
fs.AutoLayout().Solve();
Console.WriteLine(adr.Object.ComponentConversions[a]);
Console.WriteLine(adr.DispersionCoefficientM2PerSecond);
fs.AddChart("Profile", 500, 100).ForObject("ADR-1", "Molar Flow Profile");
fs.Save("ADR.dwxml", compressed: false);
```

Use `adr.WithAxialDispersionCoefficient(0.01.SquareMetersPerSecond())` to
switch to a fixed coefficient, then call `fs.Solve()` again. Zero gives
plug flow. With a fixed inlet Pe, the coefficient is recalculated when
the feed changes. `adr.InletPecletNumber` returns the resulting Pe.

For heterogeneous catalytic reactions, call `WithCatalystBed(voidFraction,
loadingKgPerCubicMeter)`. The void fraction multiplies the bed volume when
computing the residence time. The catalyst loading refers to total bed volume.
All active kinetic and heterogeneous catalytic reactions run simultaneously.

The energy stream connects to port 1. In `NonIsothermalNonAdiabatic` mode it
supplies the specified duty. In other modes the stream is optional and receives
the calculated duty. `HeatExchange` uses a constant coolant temperature.

`adr.Profile` holds one tuple per node, including both ends. Each tuple contains
position in m, temperature in K, pressure in Pa and the local compound data.
The first point is just inside the tube. Its composition can differ from the
feed under the Danckwerts inlet condition. `adr.Object.ReactionExtents` gives
integrated extents in mol/s by reaction ID. Double the number of sections
to check that the outlet and profile are insensitive to the grid.
