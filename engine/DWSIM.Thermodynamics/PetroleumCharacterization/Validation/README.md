# Fluid characterization: engine against the classic windows

`FluidCharacterizer` holds the calculations that the classic C7+ window (`FormPCBulk`) and the classic distillation curve
wizard (`DCCharacterizationWizard`) did inside the forms. Before the forms were removed, a harness ran 24 cases through
them, off screen, and wrote every pseudocomponent they made to `classic-baseline.csv`:

- **pc01 to pc12:** bulk C7+ cases, with each combination of the MW, Tc, Pc and acentric factor correlations, with and
  without viscosities and PNA, one pseudocomponent, 20 pseudocomponents and a defined composition.
- **dc01 to dc12:** distillation curves (TBP, D86, D1160, D2887) on the volume, mole and mass bases, cuts by number and
  by temperature, MW and SG columns, viscosity columns, bulk MW and API, per-point PNA and light ends inside and outside
  the curve.

The test `FluidCharacterizerTests.TheCasesThatTheFixesDontTouchMatchTheClassicWindows` runs the same cases through the
engine and writes `engine-vs-classic.csv` when `FLUID_CHARACTERIZATION_VALIDATION_DIR` is set.

## Cases that match

In the 15 cases that the fixes below don't touch, every property (mole fraction, MW, NBP, SG, Tc, Pc, acentric factor,
Zc, Vc, Rackett parameter, volume shifts, viscosities, Hf, Sf, HVap, Chao-Seader parameters, Watson K, refractive index
and PNA) matches the classic windows to a relative difference of 1.4e-10 or less. The defined compounds get the same
mole fractions.

## Cases that the fixes change

| Case | What changed | Classic, first cut | Engine, first cut |
|---|---|---|---|
| pc04 | When only the boiling point is given, the classic window computed the MW with SG = 0. The engine solves MW and SG together. | MW = inf, SG 1.07 | MW 101.1, SG 0.738 |
| pc05, dc08 | Lee-Kesler Pc returned bar times 9.87e5 instead of bar times 1e5 (Riazi, Eq. 2.69). | Pc 381 bar, w 1.05 | Pc 38.7 bar, w 0.259 |
| pc06 | With one pseudocomponent and the MW and SG given, the classic window left SG at zero. | SG 0, Tc 0 | SG 0.80, Tc 710 K |
| pc07 | The Twu reference Tc had the Tb² coefficient ten times too large (7.79681e-7 instead of 7.79681e-8 in Rankine, Riazi Eq. 2.73). | Tc 350 K for Tb 353 K | Tc 544 K |
| pc08 | Farah Tc got the boiling point and the SG in swapped places. | Tc 115 352 K | Tc 655 K |
| pc09 | Riazi (2005) Pc fell back to Riazi-Daubert in the property routine. | Pc 37.2 bar | Pc 35.8 bar |
| dc07 | The Farah MW reads the Walther A and B of the viscosities, which the classic window took with T instead of log T. | MW 124 | MW 77.1 |
| dc08 | The bulk MW of the sample scaled the MW of the cuts, and the next step overwrote it with the unscaled one. | MW 84.4 | MW 115.3 |
| dc11 | Lee-Kesler MW had the sign of the 0.02226 SG² term inverted (Riazi Eq. 2.54). | MW -64.6 | MW 86.0 |

`FluidCharacterizerTests.TheFixedCasesArePhysical` checks the fixed cases for physical values (MW, SG, Tc/Tb, Pc and the
acentric factor in range). It leaves out pc08 and dc07, because their viscosities are made up and Farah and the SG from
viscosity data read their values off them; `FarahFromAbbottViscositiesIsPhysical` checks Farah with the Abbott
viscosities instead.

The two `PropertyMethods` classes became one (`Utilities.PetroleumCharacterization.Methods.PropertyMethods`; the class
in `PetroleumCharacterization.Methods` inherits it). Each one had errors that the other didn't have: the Riazi MW
constant (7.78 instead of 7.78712, Riazi-Daubert 1980), the Abbott viscosity coefficient (0.860218 instead of 0.869218)
and the Lee-Kesler Pc in one, and the Twu viscosity interpolation and the Walther A and B in the other. The table tool
and the asphaltene characterization used the first one, so their Riazi MW changes too.

The asphaltene validation cases X30 to X34 and the refining case R07 pass with the merged correlations.
