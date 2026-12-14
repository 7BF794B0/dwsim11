# Compound Creator

The Compound Creator makes the compounds that the databanks don’t have: a molecule from its structure or from the properties you know, a compound imported from a source, a copy of a databank compound that you change, a solid, a biomass or a black oil. It is a wizard, the same in the Classic and in the Cross-Platform interfaces, and it replaces the Compound Creator, the Create New Solid, the Biomass and Black Oil compound creators and the compound import windows of earlier versions.

Open it in one of these ways:

- with the **Compounds and Data** card of the welcome screen;

- with **File \> New Compound Creator Study**, **File \> Compound Creator Wizard** or **Tools \> Compound Creator Wizard** of a simulation in the Classic interface, and with **Tools \> Create Compound** of a simulation in the Cross-Platform interface;

- with the import buttons of the compounds in the simulation settings (Thermo and Chemicals, online sources, local ThermoData database), which open it on that source, and with the items of **Add From Other Sources** on the Compounds step of the New Simulation wizard;

- by opening a study file (.dwcsd2, or the binary .dwcsd files of earlier versions), or a compound file (.json) with **File \> Open**.

The steps are listed on the left side of the wizard, and they depend on the kind of compound. Once you have seen a step, you can go back to it with a click on its name. Nothing outside the wizard changes until you click **Finish** on the last step. When the wizard opens over a simulation, Finish can add the compound to it.

#### Starting Point



<a id="fig:compound-start"></a>
![<span id="fig:compound-start" data-label="fig:compound-start"></span>The starting point of the Compound Creator.](images/screens_compound/step1.png)

*Figure 1: <span id="fig:compound-start" data-label="fig:compound-start"></span>The starting point of the Compound Creator.*



Pick what you know about the compound:

- **From the Structure:** type the SMILES of the molecule or count its groups. The creator estimates the constants and the properties from the groups.

- **From Known Properties:** type the molar weight, the boiling point, the critical point and whatever else you know, and the creator estimates the rest.

- **Import from a Source:** search the local pure compound database, Cheméo or the Thermo and Chemicals libraries, or read a compound from a JSON file.

- **Copy a Databank Compound:** start from a compound of the databanks and change what you need, for example its name or one of its equations.

- **A Solid**, **A Biomass** and **A Black Oil:** the kinds of compound that have a step of their own, described below.

- **Open a Saved Study:** continue a compound that you saved as a study.

#### Source



<a id="fig:compound-source"></a>
![<span id="fig:compound-source" data-label="fig:compound-source"></span>The search of a source.](images/screens_compound/source.png)

*Figure 2: <span id="fig:compound-source" data-label="fig:compound-source"></span>The search of a source.*



This step shows when you import a compound or copy one. To import, pick the source, type a name, a CAS number or a formula, and click **Search**. Then pick the compound in the results and click **Import the Selected Compound**. To read a JSON file, pick **JSON file** as the source and choose the file. To copy a databank compound, pick it in the list, which you can search by name, CAS number or formula.

The local pure compound database (ThermoData) is an offline cache of the experimental pure compound data of the NIST ThermoML Archive. The first time you use it, download it with **Download the Database**. For the compound you pick, the creator takes the best record of each property (a fit that the source gives, then the record with more points, then the most recent publication), fits a DIPPR-101 vapor pressure equation to the points when there are enough of them, and takes the SMILES from PubChem when the record doesn’t have one.

The values that a source gives are kept as they are, and the creator estimates the others in the next steps. A source that keeps its equation coefficients in its own units (ChemSep or KDB, whose liquid density is in kmol/m3) is converted to the units of a User compound, and the creator warns you when it can’t tell the units of a source.

#### Identification

Type the name of the compound and, when you have them, its CAS number, its formula and a comment. The simulation and the property packages know the compound by its name, so the name has to differ from those of the databank compounds. When the compound has groups, the creator writes the formula from them.

#### Structure



<a id="fig:compound-structure"></a>
![<span id="fig:compound-structure" data-label="fig:compound-structure"></span>The groups of the structure of the molecule.](images/screens_compound/step3.png)

*Figure 3: <span id="fig:compound-structure" data-label="fig:compound-structure"></span>The groups of the structure of the molecule.*



The groups of the molecule give the estimates of the constants and the parameters of the UNIFAC models. Type the SMILES of the molecule and click **Find the Groups in the SMILES**: the creator splits the molecule into the groups of UNIFAC, of the two Modified UNIFAC models (Dortmund and NIST) and of Joback, and reports which of them cover the whole molecule. **Get the Groups from the DDB** reads the UNIFAC and Modified UNIFAC groups of the compound from the Dortmund Data Bank by its CAS number, through the internet.

The tables of the groups show the count of each group, and you can change them or type the groups of a molecule without a SMILES. Pick the table in the **Groups** list, and tick **Show only the groups of the molecule** to hide the others. The Joback table shows the groups that come from the structure, and you can add groups to them. The last table adds atoms that the groups don’t have.

When the molecule has a SMILES, the Joback groups come from it, because the SMILES tells ring carbons apart; otherwise they come from the UNIFAC groups, as in earlier versions. The Joback method covers carbon, hydrogen, oxygen, nitrogen, sulfur and the halogens. With other atoms, the creator doesn’t estimate the constants from the groups, unless you tick **Estimate the constants even when the Joback method doesn’t cover every atom**.

#### Constants



<a id="fig:compound-constants"></a>
![<span id="fig:compound-constants" data-label="fig:compound-constants"></span>The constants of the compound.](images/screens_compound/step4.png)

*Figure 4: <span id="fig:compound-constants" data-label="fig:compound-constants"></span>The constants of the compound.*



The table lists the constants of the compound, in the temperature and pressure units that you pick above it. A ticked **Estimate** box means that the creator estimates the value. When you type a value, the box is cleared, the value is kept, and the estimates that depend on it use it. The **Origin** column tells whether a value was estimated, typed or imported (with the name of the source).

The estimates are those of the Joback method for the boiling point, the critical temperature, pressure and compressibility, the melting point, the enthalpy of fusion and the enthalpies and Gibbs energies of formation. The acentric factor comes from the boiling point and the critical point with the Lee-Kesler correlation, and the Chao-Seader parameters come from the same values. The UNIQUAC volume and area parameters are the sums of those of the UNIFAC groups. **Estimate Every Value Again** ticks every box and estimates every value from the groups.

#### Temperature-Dependent Properties



<a id="fig:compound-tdep"></a>
![<span id="fig:compound-tdep" data-label="fig:compound-tdep"></span>A vapor pressure equation fitted to measured points.](images/screens_compound/step5.png)

*Figure 5: <span id="fig:compound-tdep" data-label="fig:compound-tdep"></span>A vapor pressure equation fitted to measured points.*



Pick a property in the list: the vapor pressure, the ideal gas and liquid heat capacities, the liquid density, viscosity and thermal conductivity, and the solid density and heat capacity. For each one, pick the source of the values:

- **Estimate:** the engine estimates the property (Lee-Kesler for the vapor pressure, Rackett for the liquid density, Rowlinson-Bondi for the liquid heat capacity), and the creator estimates the ideal gas heat capacity from the Joback groups and the solid density from the liquid density at the melting point.

- **Type the coefficients:** pick one of the equations of DWSIM, or write an expression of T, and type the coefficients A to E. The equation returns the property in the units of a User compound (Pa, J/(kmol.K), kg/m3 for the liquid density, kmol/m3 for the solid density, Pa.s, W/(m.K)).

- **Fit to points:** type or paste the measured points, or import them from a spreadsheet or a text file, and click **Fit the Equation**. The creator fits the equation of DWSIM that suits the property (101 for the vapor pressure and the liquid viscosity, 105 for the liquid density and a polynomial for the others) and shows the mean deviation from the points.

The chart shows the curve of the property and, for a fit, the measured points.

#### Solid, Biomass and Black Oil



<a id="fig:compound-blackoil"></a>
![<span id="fig:compound-blackoil" data-label="fig:compound-blackoil"></span>The data of a black oil.](images/screens_compound/blackoil.png)

*Figure 6: <span id="fig:compound-blackoil" data-label="fig:compound-blackoil"></span>The data of a black oil.*



These three kinds of compound have a step of their own in place of the structure, the constants and the temperature-dependent properties:

- **Solid:** the molar weight, the density, the heat capacity and the enthalpy and Gibbs energy of formation. The compound has a melting point, a boiling point and a critical point far above any process temperature, so it doesn’t melt or vaporize in a process.

- **Biomass:** the elemental formula (C, H, O, N and S), the kind of biomass, the C-mols per mol and the kinetic defaults that the bioreactors start from. The step shows the molar weight, the degree of reduction and the enthalpy of formation that follow from the formula.

- **Black Oil:** the API gravity of the oil, the specific gravity of the gas, the gas-oil ratio, the water cut, two optional points of the oil viscosity, and the lab PVT points that calibrate the correlations of the Black Oil property package. **Calibrate With the Lab Data** fits the multipliers of Rs, Bo, the bubble point and the oil viscosity.

#### Review



<a id="fig:compound-review"></a>
![<span id="fig:compound-review" data-label="fig:compound-review"></span>The review of the compound.](images/screens_compound/step6.png)

*Figure 7: <span id="fig:compound-review" data-label="fig:compound-review"></span>The review of the compound.*



The review shows the main values of the compound and where each temperature-dependent property comes from, and lists the checks of the compound: a molar weight that doesn’t match the formula, a critical point that looks copied from another compound, a missing heat capacity, a fit that didn’t succeed, and so on. The checks don’t stop you from going on. To compare the compound with a databank compound, pick one in the list: the chart shows the curves of both, for the property that the previous step shows.

#### Use the Compound



<a id="fig:compound-use"></a>
![<span id="fig:compound-use" data-label="fig:compound-use"></span>What Finish does with the compound.](images/screens_compound/step7.png)

*Figure 8: <span id="fig:compound-use" data-label="fig:compound-use"></span>What Finish does with the compound.*



Pick what Finish does with the compound:

- **Add the compound to the simulation:** the compound goes to the compounds of the simulation that the wizard opened over, and to every material stream. If the simulation has a compound with that name, its values are replaced, and the streams keep it.

- **Save the compound as a JSON file:** any simulation can load the file in the compound settings.

- **Add the compound to a user database (XML):** a compound of the same name in the file is replaced.

- **Keep the compound for the next sessions:** DWSIM loads the compound with the databanks every time it starts, from the addcomps folder.

- **Save the study:** the study keeps the groups, the points and the choices of the creator, so you can open it again and change the compound.

A biomass and a black oil are kept for the next sessions by default. In earlier versions DWSIM had to restart before it could use them; now Finish also adds them to the open simulation.

