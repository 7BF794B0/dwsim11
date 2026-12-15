# Fluid Characterization

The Fluid Characterization wizard makes the pseudocomponents of a fluid from an analysis of it: the bulk properties of a plus fraction (C7+), a distillation curve, a table of cuts or a saved assay. It also splits a polymer into cuts of its molar mass distribution, builds a copolymer for PC-SAFT and, with the Asphaltenes (PC-SAFT) package, characterizes an oil from its SARA analysis. It is a wizard, the same in the Classic and in the Cross-Platform interfaces, and it replaces the C7+ characterization, the distillation curve characterization, the bulk pseudocompound table, the petroleum assay manager, the polymer characterization and the asphaltene characterization windows of earlier versions.

Open it in one of these ways:

- with **Tools \> Fluid Characterization** of a simulation, in both interfaces;

- with the buttons of the Petroleum Fractions group in the compound settings of the simulation, which open it on the bulk properties, on a saved assay or on a distillation curve;

- with **Petroleum Fractions (C7+)** and **Petroleum Fractions From Distillation Curves** on the Compounds step of the New Simulation wizard.

The steps are listed on the left side of the wizard, and they depend on the starting point. Once you have seen a step, you can go back to it with a click on its name, change the data and look at the pseudocomponents again. Nothing in the simulation changes until you click **Finish** on the last step.

#### Starting Point



<a id="fig:fluid-start"></a>
![<span id="fig:fluid-start" data-label="fig:fluid-start"></span>The starting points of the Fluid Characterization wizard.](images/screens_fluid/start.png)

*Figure 1: <span id="fig:fluid-start" data-label="fig:fluid-start"></span>The starting points of the Fluid Characterization wizard.*



Pick what you know about the fluid:

- **Bulk Properties of a Plus Fraction:** the molar weight, the specific gravity or the average boiling point of a C7+ fraction. The wizard splits it into pseudocomponents with gamma distributions of these properties (Whitson).

- **Distillation Curve:** a TBP (ASTM D2892), ASTM D86, D1160, D2887 or EFV curve, which the wizard converts to a TBP curve and cuts into pseudocomponents.

- **Table of Pseudocomponents:** one row per pseudocomponent with what you know of it. The correlations estimate what the row leaves empty.

- **Saved Assay:** an assay that a characterization saved in the simulation, or an assay file (.dwasf). The next steps show its data, and you can change it before the characterization.

- **Polymer:** cuts of a polymer along its molar mass distribution, or a copolymer of two repeat units.

- **SARA Oil for Asphaltenes:** this starting point shows when the Asphaltenes (PC-SAFT) package is installed, and it is described at the end of this section.

#### Bulk Properties



<a id="fig:fluid-bulk"></a>
![<span id="fig:fluid-bulk" data-label="fig:fluid-bulk"></span>The bulk properties of a plus fraction.](images/screens_fluid/bulk.png)

*Figure 2: <span id="fig:fluid-bulk" data-label="fig:fluid-bulk"></span>The bulk properties of a plus fraction.*



Give at least one of the molar weight, the specific gravity and the average normal boiling point of the plus fraction. The more of them you give, the better the split; the specific gravity is the most useful one, and the viscosities at two temperatures help the viscosity of the oil. When you give only the boiling point, the wizard solves the molar weight and the specific gravity of each cut together.

The distribution starts at the molar weight, the specific gravity and the boiling point of the lightest compound that the plus fraction can hold, 80, 0.7 and 333 K by default, which suit a C7+ fraction. The PNA analysis of the fraction is optional; when you give it, every pseudocomponent gets the same paraffin, naphthene and aromatic fractions.

#### Distillation Curve



<a id="fig:fluid-curve"></a>
![<span id="fig:fluid-curve" data-label="fig:fluid-curve"></span>A distillation curve pasted into the wizard.](images/screens_fluid/curve.png)

*Figure 3: <span id="fig:fluid-curve" data-label="fig:fluid-curve"></span>A distillation curve pasted into the wizard.*



Pick the curve and the basis of the distilled fraction (liquid volume, mole or mass), and type the points. You can also paste them with **Paste From the Clipboard**, for example from a spreadsheet, or import them from an XLSX, CSV or text file. The wizard reads the column titles of a file (Distilled, T, MW, SG, and so on, with the unit in parentheses, as in "T (C)"); when a file doesn’t have titles, it reads the columns in the order of the table.

The temperature column is required, and the other columns are optional:

- **Molar weight and SG:** when the curve gives them, the wizard interpolates them at the middle of each cut instead of estimating them. The SG column can hold the density at 20 C (d20).

- **Viscosities 1 and 2:** kinematic viscosities at the two temperatures given below the table.

- **P, N and A:** the PNA analysis of the points, interpolated at the middle of each cut.

The Watson K of the sample brings a D1160 curve from 10 mmHg to atmospheric pressure. The molar weight and the API gravity of the sample are optional: when you give them, the wizard scales the molar weights and the specific gravities of the cuts so that the sample has these values. An EFV curve is converted to D86 and then to TBP, and the conversion needs the specific gravity of the sample, which comes from the API gravity, from the SG column or, when neither is given, from a default of 0.85.

#### Light Ends and Contaminants



<a id="fig:fluid-lightends"></a>
![<span id="fig:fluid-lightends" data-label="fig:fluid-lightends"></span>The light ends of a crude.](images/screens_fluid/lightends.png)

*Figure 4: <span id="fig:fluid-lightends" data-label="fig:fluid-lightends"></span>The light ends of a crude.*



A crude assay reports its light ends apart from the distillation curve: a short list of real compounds, from the inerts and methane to the pentanes, each with a fraction of the whole crude. They are only a few per cent, but they set the front end of the flash, so a crude characterized from the curve alone doesn’t make the gas that the real one makes. Add one row per compound, with its percentage of the whole fluid, and pick the basis of the percentages (mole, mass or liquid volume). The defined composition of a plus fraction goes into the same list.

When the curve covers only the material that was left after the light ends were removed, the pseudocomponents are scaled down to the share that the light ends leave them. When the curve was run on the whole crude, tick **The curve covers the light ends**, so that the cuts start above them and the same material isn’t counted twice; the light ends then have to be on the basis of the curve. The wizard refuses a compound that boils above the heptanes, a pseudocomponent or a compound named twice, and it warns you about a compound between the pentanes and the heptanes.

The contaminants of the whole fluid are optional: sulfur, nitrogen and mercaptan sulfur, nickel, vanadium, iron and sodium, the Conradson carbon residue, the asphaltenes and the total acid number. The wizard distributes them over the pseudocomponents by boiling point, with more sulfur and metals in the heavy cuts and more mercaptans in the light ones. The refining unit operations read them, together with the PNA analysis of the pseudocomponents. A table of pseudocomponents also takes the contaminants of the whole fluid.

#### Cuts



<a id="fig:fluid-cuts"></a>
![<span id="fig:fluid-cuts" data-label="fig:fluid-cuts"></span>The fitted TBP curve and the cuts.](images/screens_fluid/cuts.png)

*Figure 5: <span id="fig:fluid-cuts" data-label="fig:fluid-cuts"></span>The fitted TBP curve and the cuts.*



The wizard converts the curve to a TBP curve (Riazi for D86, Daubert for D2887, Wauquier and Maxwell-Bonnell for D1160), fits a polynomial through it and cuts it into a number of cuts of equal temperature span or at the temperatures you give. Each cut becomes one pseudocomponent at its middle boiling point. The chart shows the converted points, the fitted curve and the middle of each cut.

#### Correlations

Pick the correlations that estimate the properties of the pseudocomponents: the molar weight (Winn, Riazi, Lee-Kesler or Farah), the specific gravity and the viscosity of the cuts when the curve doesn’t give them, the critical temperature and pressure (Riazi-Daubert, Riazi 2005, Lee-Kesler, Farah, Twu or the PNA-weighted Riazi method) and the acentric factor (Lee-Kesler or Korsten). The ones already picked suit most petroleum fractions. The Farah correlations read the critical point off the viscosities of the cuts, so they suit fractions with measured viscosities.

The wizard can also adjust the acentric factor of each pseudocomponent so that the property package of the simulation reproduces its boiling point, and the Rackett parameter so that the package reproduces its specific gravity. It always fits the volume translation of the Peng-Robinson and Soave-Redlich-Kwong equations to the specific gravity.

#### Table of Pseudocomponents

Type, paste or import one row per pseudocomponent: its name, its mole fraction in the fluid (optional), and at least one of the molar weight, the boiling point and the specific gravity. The critical temperature and pressure, the acentric factor and the PNA analysis are optional. The values that a row gives are kept, and the correlations estimate the others. When the rows don’t give mole fractions, the stream gets equal mole fractions.

#### Polymer



<a id="fig:fluid-polymer"></a>
![<span id="fig:fluid-polymer" data-label="fig:fluid-polymer"></span>The cuts of a polymer.](images/screens_fluid/polymer.png)

*Figure 6: <span id="fig:fluid-polymer" data-label="fig:fluid-polymer"></span>The cuts of a polymer.*



To split a polymer into cuts, pick the base polymer (a compound whose formula ends in n), its number-average molar mass, its polydispersity, the number of cuts and the distribution (Schulz-Zimm or log-normal). The cuts share the CAS number of the base polymer, so PC-SAFT reuses its segment parameters, and only the molar mass, and with it the segment number, changes from cut to cut. The number-average and the weight-average molar masses of the cuts match those of the distribution.

To build a copolymer, pick the two repeat units, the mass fraction of the second one, the number-average molar mass of the copolymer and the sequence (random or alternating). The simulation needs a PC-SAFT property package, and Finish gives every PC-SAFT package of the simulation the composition and the sequence of the copolymer.

#### Review



<a id="fig:fluid-review"></a>
![<span id="fig:fluid-review" data-label="fig:fluid-review"></span>The pseudocomponents of a distillation curve.](images/screens_fluid/review.png)

*Figure 7: <span id="fig:fluid-review" data-label="fig:fluid-review"></span>The pseudocomponents of a distillation curve.*



The review shows the pseudocomponents with their mole fractions, boiling points, specific gravities, molar weights, critical points, acentric factors and viscosities, and a chart of the mole fractions against the boiling point. For an assay, the quality check below the table compares the molar weight, the specific gravity, the API gravity, the boiling point and the viscosities of the assay with those of the characterized fluid, and it lists the light ends. To change the pseudocomponents, go back to the data or to the correlations.

#### Use the Result



<a id="fig:fluid-use"></a>
![<span id="fig:fluid-use" data-label="fig:fluid-use"></span>What Finish does with the pseudocomponents.](images/screens_fluid/use.png)

*Figure 8: <span id="fig:fluid-use" data-label="fig:fluid-use"></span>What Finish does with the pseudocomponents.*



Pick what Finish does with the pseudocomponents:

- **Add the pseudocomponents to the simulation:** the pseudocomponents and the light ends go to the compounds of the simulation and to every material stream.

- **Add a material stream with the fluid:** a new stream carries the composition of the fluid, at the temperature, pressure and mass flow you give, with the contaminants of the pseudocomponents.

- **Save the assay in the simulation:** the assay keeps the data, the light ends and the contaminants, so you can start from it again with **Saved Assay**.

- **Save the assay to a file:** an assay file (.dwasf) that another simulation can open.

- **Add the pseudocomponents to a compound database (XML):** a user database that the compound settings can load.

The pseudocomponents are available only in the simulation that they were added to, unless you add them to a compound database.

#### SARA Oil for Asphaltenes



<a id="fig:fluid-sara"></a>
![<span id="fig:fluid-sara" data-label="fig:fluid-sara"></span>The SARA oil of the Asphaltenes (PC-SAFT) package.](images/screens_fluid/sara.png)

*Figure 9: <span id="fig:fluid-sara" data-label="fig:fluid-sara"></span>The SARA oil of the Asphaltenes (PC-SAFT) package.*



With the Asphaltenes (PC-SAFT) package (Patreon, Premium+), the wizard characterizes an oil from the composition of its gas and the SARA analysis of its stock-tank oil, as described in the chapter of the package. The light compounds come from the compound list of the simulation, so add them there first. Give the gas composition of the live fluid, or that of the separator gas with the gas/oil ratio, the saturates, aromatics, resins and asphaltenes of the stock-tank oil, its molar mass and, optionally, its density, and the data of the asphaltene. The second step shows the pseudocomponents and their PC-SAFT parameters. Finish adds them to the simulation, adds the Asphaltenes (PC-SAFT) package when the simulation doesn’t have it, and adds the live oil stream when you give its name. You can also start from an asphaltene case file (.dwasph).

