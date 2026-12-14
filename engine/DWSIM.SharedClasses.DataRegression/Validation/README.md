# Validation of the Data Regression engine

The tables in this folder come from the 19 regression cases that DWSIM ships: the 15 samples of
`PlatformFiles/Common/samples` and the 4 cases of the training block ss-11 (`DWSIM.Training`), both
in the private repository. Each case runs as it was saved: model, data type, optimizer, objective
function and initial values. A case that takes more than 240 s is cancelled and keeps the best
parameters found until then (TIMEOUT in the tables).

## Files

- `before-fix-parallel.csv`: the engine before the fixes of December 2026, with the parallel bubble
  point calculations that the windows used. Each line has the parameters, the last value of the
  objective function and the time.
- `baseline-parallel.csv`: the same runs, through `RegressionEngine.Run`, after the fixes.
- `study.csv`: the same cases through `RegressionStudy`, which the wizard uses. It keeps the best
  parameters of all evaluations, evaluates the model there, and adds the average absolute deviation
  (AAD, in the units of the data), the average absolute relative deviation (AARD, in %, with the
  temperatures in K) and the warnings.

## What changed between the tables

- **Equations of state:** the bubble point calculations used the kij of the previous evaluation,
  because the package builds its kij matrix when the material stream is set, before the engine wrote
  the new parameters. The SRK example of 1,2-dichloroethane and n-heptane went from kij = -0.5 (the
  lower limit, objective 2.3E10 Pa²) to kij = 0.04546 (objective 5.3E6 Pa², pressure AAD 2.8 mmHg),
  the same value as the slow serial path of the old engine. The PR example of benzene and
  cyclopentane (Nelder-Mead) went from no parameters to kij = 0.01778.
- **LLE:** the package's FlashBase is always the universal flash in DWSIM 11, so the cast to the LLE
  flash gave Nothing and every evaluation failed. The water and benzene example went from no
  parameters to A12 = 587.2 and A21 = 1735.4 cal/mol.
- **SLE:** the liquidus and solidus temperatures came from a vapor-liquid flash (dew points). They
  come from the pressure and solid fraction flash of the SLE flash now (Flash_PSF), as the phase
  diagrams of DWSIM calculate them. With the initial parameters of the benzene and m-xylene example,
  the liquidus temperatures went from 353-412 K (measured 213-279 K) to within 3 K of the data. The
  regression of that example ends 1.4 K from the data on average (153 K before), the benzene and
  p-xylene example 0.5 K, and the ethanol and benzene example (95 points) 1.7 K, in 43 s.
- **IPOPT:** the objective is scaled to about 1 at the start, and the study goes on with Limited
  Memory BFGS when IPOPT doesn't move from the initial values or proposes NaN. The ammonia and water
  example (pressures up to 11.4 MPa) went from A12 = A21 = 0 (pressure AARD 31 %) to A12 = 1417 and
  A21 = -1646 (pressure AARD 3.4 %).
- **LKP:** the study keeps the best evaluation; the 1,2-dichloroethane and n-heptane example has an
  objective of 7.0E6 against 6.6E7 for the last evaluation that the old engine returned.

The PRSV2-VL T-x-y example (2,3-dimethylbutane and chloroform) takes more than 240 s; it is
cancelled with kij = 0.00517 and kji = 0.00871, 0.24 °C from the measured temperatures on average.

## How to reproduce

From `external/DWSIMCore`, with the private repository around it:

```
set REGRESSION_VALIDATION_DIR=<this folder>
dotnet test tests/DWSIM.Engine.SmokeTests --filter "FullyQualifiedName~ShippedCasesBaseline|FullyQualifiedName~ShippedCasesStudy"
```

`REGRESSION_CASES` (a list of name prefixes, separated by commas) runs only some cases, and
`REGRESSION_MODE` (`parallel`, `parallel1` or `serial`) picks the bubble point path of the baseline.
