# Data Regression

The Data Regression wizard fits the binary interaction parameters of a property package to measured phase equilibrium data of a pair of compounds. Open it with **File \> New Data Regression Study** or with the **Data Regression** card of the welcome screen in the Classic interface, and with **Tools \> Data Regression** in the Cross-Platform interface. It also opens when you open a regression case file (.dwrsd), and from the interaction parameters of an NRTL or UNIQUAC property package: with the **Regress** button next to a pair in the Cross-Platform interface, and with **Regress this binary** in the context menu of a pair in the Classic interface.

The wizard fits the parameters of the following models:

- NRTL (A12 and A21 in cal/mol and the non-randomness alpha12), UNIQUAC and Wilson (A12 and A21 in cal/mol);

- Peng-Robinson, Soave-Redlich-Kwong and Lee-Kesler-Plöcker (kij);

- Peng-Robinson-Stryjek-Vera 2 in the Margules (PRSV2-M) and van Laar (PRSV2-VL) forms (kij and kji).

It takes the following kinds of data:

- vapor-liquid equilibrium at constant pressure (T-x-y), at constant temperature (P-x-y), or with T and P measured at each point (T-P-x-y);

- liquid-liquid equilibrium at constant pressure (T-x-x), at constant temperature (P-x-x), or with T and P measured at each point (T-P-x-x);

- solid-liquid equilibrium of mixtures with a eutectic and of solid solutions (liquidus and solidus temperatures).

The wizard has eight steps, listed on its left side. Once you have seen a step, you can go back to it with a click on its name. Nothing outside the wizard changes until you click **Finish** on the last step, so you can run the regression, look at the results, go back to the data or the model and run it again as many times as you need.

#### Starting Point



<a id="fig:regression-start"></a>
![<span id="fig:regression-start" data-label="fig:regression-start"></span>The starting point of the Data Regression wizard.](images/screens_regression/step1.png)

*Figure 1: <span id="fig:regression-start" data-label="fig:regression-start"></span>The starting point of the Data Regression wizard.*



Pick **New Regression** to start from an empty table, **Open a Saved Case** to continue a regression that you saved before, or **Open an Example** to load one of the examples that come with DWSIM. The examples cover VLE, LLE and SLE data with activity models and equations of state.

The wizard saves cases as text files in the JSON format with the .dwrsd extension. It also opens the binary .dwrsd files of DWSIM 2 to 10 and the .dwrsd2 files of earlier versions of DWSIM 11.

#### Compounds



<a id="fig:regression-compounds"></a>
![<span id="fig:regression-compounds" data-label="fig:regression-compounds"></span>The compounds of the data and the kind of equilibrium.](images/screens_regression/step2.png)

*Figure 2: <span id="fig:regression-compounds" data-label="fig:regression-compounds"></span>The compounds of the data and the kind of equilibrium.*



Type a title for the regression, and pick the first and the second compound in the two lists. Search a list by name, CAS number or formula. The mole fractions of the data (x1 and y1) are those of the first compound, and A12 is the parameter of the first compound in the second one.

Then pick the kind of equilibrium (VLE, LLE, SLE or solid solution) and what the data keep constant: the pressure, the temperature, or neither when both are measured at each point.

#### Experimental Data



<a id="fig:regression-data"></a>
![<span id="fig:regression-data" data-label="fig:regression-data"></span>The experimental data of the regression.](images/screens_regression/step3.png)

*Figure 3: <span id="fig:regression-data" data-label="fig:regression-data"></span>The experimental data of the regression.*



When the data keep the pressure or the temperature constant, enter it in the field at the top, in any unit. The table has one row per point and one column per measured value. Pick the units of the temperatures and of the pressures of the table in the lists above it. If you untick a point in the **Use** column, the regression leaves it out, and the point stays in the table.

There are five ways to fill the table:

- **Type the points:** click **Add Row** and type the values of each point.

- **Paste from a spreadsheet:** copy a block of cells in a spreadsheet, click the first cell of the table and press Ctrl+V. The block fills the table from that cell on, and the table gets new rows when the block goes past the last one. **Paste From the Clipboard** does the same with the whole table.

- **Import a file:** pick an XLSX workbook (the wizard reads its first sheet) or a CSV, TSV or TXT file in **Import the points from a file**. When the first row has titles such as T, P, x1, y1 (x1 and x2 for LLE, x1, Liquidus T and Solidus T for SLE), the wizard places each column by its title, and it reads the unit of a title such as `T (K)` or `P / kPa`. When the file doesn’t have titles, the columns go in the order of the table. With **An import replaces the points of the table** ticked, the import takes the place of the points that the table had.

- **Search the KDB:** downloads VLE data of the pair from the Korean Thermophysical Properties Data Bank.

- **Search the Local Database:** searches the local phase equilibrium database, which section [Searching for Binary Phase Equilibrium Data](#sub:regression-thermoml) describes.

When a VLE point has a composition and a temperature or a pressure, **Calculate the Missing Values** calculates the empty values of the point (T, P, x1 or y1) with a model and the parameters of its databank: the bubble point from a liquid composition, or the dew point from a vapor composition.

Under the table, the wizard checks the data as you type: it points out mole fractions outside 0 to 1, empty values that the data need, points that repeat an earlier one, and a table with fewer points than the model has parameters. The chart shows the points.

For T-x-y and P-x-y data, the wizard also runs the area test of Herington. It calculates the activity coefficients from the data with an ideal vapor and the vapor pressures of the compounds, and compares the areas of $\ln(\gamma_{1}/\gamma_{2})$ above and below zero as a function of $x_{1}$ . D is the net area over the total area, in percent. Isobaric data pass the test when $D-J<10$ , where $J=150\,(T_{max}-T_{min})/T_{min}$ , and isothermal data pass when $D<10$ . The data rarely cover x1 from 0 to 1, so take the test as a guide. If the data fail it, check the vapor compositions, or fit the temperatures or the pressures only.

#### Model



<a id="fig:regression-model"></a>
![<span id="fig:regression-model" data-label="fig:regression-model"></span>The model and its parameters.](images/screens_regression/step4.png)

*Figure 4: <span id="fig:regression-model" data-label="fig:regression-model"></span>The model and its parameters.*



The wizard recommends up to three models for the compounds and the data: activity models (NRTL, UNIQUAC, Wilson) for VLE of polar compounds at low pressure, for LLE and for SLE, and equations of state for hydrocarbons, gases and pressures above 10 bar. Lee-Kesler-Plöcker comes first when a light gas such as hydrogen meets a heavier compound. You can pick any other model in the list. The Wilson model can’t describe two liquid phases, so the wizard doesn’t offer it for LLE data.

The table of parameters has the initial value and the limits of each parameter. Tick **Fixed** to keep a parameter at its initial value, for example alpha12 of NRTL at 0.3. A good initial value matters, because two different sets of parameters may describe a few points equally well. The buttons under the table help with it:

- **Estimate With UNIFAC** and **Estimate With Modified UNIFAC (Dortmund):** fit the parameters of the activity model to the activity coefficients that UNIFAC predicts from the structure of the compounds.

- **Use the Databank Values:** takes the parameters that the databank of DWSIM has for the pair, when it has them.

- **Reset the Parameters:** goes back to the default values and limits of the model.

With **Ideal vapor** ticked, the fugacity coefficients of the vapor are 1 and all the non-ideality sits in the liquid; unticked, Peng-Robinson calculates the vapor. Use the parameters in the simulation with the same choice. For UNIQUAC and NRTL and data at more than one temperature, **Fit temperature-dependent parameters** fits the parameters at each temperature, and then a parabola $A+B\,T+C\,T^{2}$ to them, with T in K. The result has A, B and C of both parameters.

#### Regression Options



<a id="fig:regression-options"></a>
![<span id="fig:regression-options" data-label="fig:regression-options"></span>The options of the regression.](images/screens_regression/step5.png)

*Figure 5: <span id="fig:regression-options" data-label="fig:regression-options"></span>The options of the regression.*



The regression minimizes the sum of the squared deviations between the values that the model calculates and the measured ones. For VLE data, it can minimize the deviations of the bubble temperature or pressure and of the vapor mole fraction (recommended), of the temperature or pressure only, or of the vapor composition only. For LLE data, it minimizes the deviations of the compositions of both liquids, and for SLE data, those of the liquidus and solidus temperatures. With **Relative deviations** ticked, each deviation is divided by the measured value, so that small values weigh as much as large ones.

The defaults suit most data: IPOPT as optimizer, a tolerance of 1E-5 and 250 iterations. If IPOPT doesn’t move from the initial values, the wizard goes on with Limited Memory BFGS from them and says so in the results. The list of optimizers also has Truncated Newton, Nelder-Mead Simplex Downhill and the stochastic methods of the SwarmOps library.

#### Run



<a id="fig:regression-run"></a>
![<span id="fig:regression-run" data-label="fig:regression-run"></span>The run of the regression, with the objective function at each evaluation.](images/screens_regression/step6.png)

*Figure 6: <span id="fig:regression-run" data-label="fig:regression-run"></span>The run of the regression, with the objective function at each evaluation.*



Click **Run the Regression**. While it runs, the chart follows the objective function at each evaluation and the best value so far, and the log lists the parameters of each evaluation. You can click **Cancel** at any time; the wizard keeps the best parameters found until then. **Calculate With the Initial Values** calculates the points once with the initial values, without the optimizer, so that you can see how far the model starts from the data.

If you change the data, the model or the options after a run, the wizard asks you to run the regression again before you go on.

#### Results



<a id="fig:regression-results"></a>
![<span id="fig:regression-results" data-label="fig:regression-results"></span>The results: the parameters, the deviations and the phase diagram.](images/screens_regression/step7.png)

*Figure 7: <span id="fig:regression-results" data-label="fig:regression-results"></span>The results: the parameters, the deviations and the phase diagram.*



The summary lists the parameters, and for each measured quantity the average absolute deviation (AAD), the average absolute relative deviation (AARD, in percent, with the temperatures in K) and the largest deviation with its point. It also warns when a parameter ended at one of its limits, when the optimizer used all its iterations, when the model couldn’t calculate some points, and when a deviation is large.

The chart shows the phase diagram with the measured points and the curves of the model, the values that the model calculates against the measured ones, or the relative deviation of each point. For T-x-y, P-x-y and SLE data, the curves of the phase diagram cover the whole range of composition. The table under the chart lists the measured and the calculated values of each point.

To improve the fit, go back to the data, the model or the options with the steps on the left, and run again. **Use These Values as the Initial Values** starts the next run from the parameters found.

#### Use the Results



<a id="fig:regression-use"></a>
![<span id="fig:regression-use" data-label="fig:regression-use"></span>What Finish does with the parameters.](images/screens_regression/step8.png)

*Figure 8: <span id="fig:regression-use" data-label="fig:regression-use"></span>What Finish does with the parameters.*



Tick what **Finish** does with the parameters:

- **Write the parameters into a property package of the flowsheet:** this shows when a simulation is open and has a package of the model. The wizard writes the parameters of the pair only, and the other pairs keep their values. Solve the flowsheet again to use them.

- **Save the regression case:** saves the compounds, the data, the model, the options and the log in a .dwrsd file.

- **Add the parameters to an interaction parameter database (XML):** a property package can load the parameters of this file in its editor. When the file already has parameters of the same pair and model, the new ones take their place.

- **Export the table of points (CSV):** saves the measured and the calculated values of each point.

When the editor of a property package opened the wizard for a pair, the wizard starts on the compounds of that pair and that model, and Finish sends the parameters back to the editor.

#### Searching for Binary Phase Equilibrium Data {#sub:regression-thermoml}

The **Search the Local Database** button of the Experimental Data step searches binary phase equilibrium data sets in an offline copy of the NIST ThermoML archive. The first search asks to download the database (about 94 MB, 800 MB once installed), which goes to `%LOCALAPPDATA%/DWSIM/PhaseEquilibrium`; the searches are offline after that.

The search finds the data sets of the pair, filtered by the kind of equilibrium of the wizard, and lists them by number of points, with the kind of equilibrium, the ranges of T and P, the measurement method and the citation (authors, journal, year and DOI). When you pick a data set, its points go into the table: temperature, pressure and liquid mole fractions, and the vapor mole fractions of VLE data.

