# Compound Creator validation

The files in this folder check the engine of the Compound Creator (`CompoundBuilder`) against the classic creator
window that it replaces, and against the databanks.

- `classic-baseline.csv`: for 21 databank compounds, the databank values and the constants that the classic
  `FormCompoundCreator` estimated from the compound's UNIFAC groups. A harness typed the groups into the window's
  UNIFAC table offscreen and read the study back, so the values went through the window's own event handlers.
  The window rounds every value it shows to two decimals and reads it back, so the values that depend on others
  (Tc on Tb, the acentric factor on Tb, Tc and Pc) carry that rounding.
- `engine-vs-classic.csv`: the same constants from `CompoundBuilder.EstimateConstants`. The test
  `CompoundCreatorTests.EstimatesMatchTheClassicCreator` checks them against the classic values, within the rounding
  of the window, and checks the polynomial of the ideal gas heat capacity to nine digits.
- `joback-vs-databank.csv`: Tb, Tc, Pc, the acentric factor and the melting point of the same compounds, from the
  databank, from the creator with the Joback groups that the UNIFAC subgroups give, from the Joback estimator of the
  pure compound database (`DWSIM.PureCompoundData`) with the Joback groups of the SMILES, and from the creator with the
  Joback groups of the SMILES.
- `groups-from-smiles.csv`: the UNIFAC and Dortmund groups of the same compounds, from the databanks and from
  `CompoundBuilder.GroupsFromSmiles`. The test `GroupsFromTheSmilesMatchTheDatabanks` checks them.
- `legacy-study.dwcsd`: a binary study written by the classic creator's own class with the binary formatter of
  .NET Framework, which the test `ReadsABinaryStudyOfTheClassicCreator` reads.

## Results

The engine reproduces the classic creator in all 21 compounds.

Mean absolute relative deviation from the databanks:

| Quantity | Joback, groups from UNIFAC | Joback of the pure compound database, groups from SMILES | Joback of the creator, groups from SMILES |
|---|---|---|---|
| Tb | 3.31 % | 2.78 % | 2.78 % |
| Tc | 4.09 % | 3.36 % | 3.36 % |
| Pc | 4.85 % | 4.17 % | 4.17 % |
| Acentric factor | 15.9 % | | 10.9 % |
| Melting point | 10.9 % | 10.8 % | 10.8 % |

The two Joback implementations give the same numbers when they get the same groups. The difference comes from the
groups: the UNIFAC subgroups don't tell ring carbons apart, and the SMILES does. So the creator keeps the engine's
Joback method (`Utilities.Hypos.Methods.Joback`) and takes the Joback groups from the SMILES when the user gives one
and every atom falls in a group; otherwise it takes them from the UNIFAC subgroups, as the classic creator did.

The UNIFAC groups of the SMILES are those of the databanks in all 21 compounds, and the Dortmund groups in 19. In
the other two, the fragmenter takes groups of the current Dortmund table that the databank doesn't use: the
secondary OH of isopropanol (subgroup 81) and the (CH2OH)2 group of ethylene glycol (subgroup 62).

To write the tables again, set `COMPOUND_CREATOR_VALIDATION_DIR` to a folder and run
`dotnet test tests/DWSIM.Engine.SmokeTests --filter FullyQualifiedName~CompoundCreatorTests`.
