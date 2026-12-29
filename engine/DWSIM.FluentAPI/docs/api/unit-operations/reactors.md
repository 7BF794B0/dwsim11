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
    basis: "Activity", amountUnits: "mol/L", rateUnits: "mol/[L.min]",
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
