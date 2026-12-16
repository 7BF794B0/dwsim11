# Dynamic Simulation Structure and Configuration

#### Dynamic Model Setup

A dynamic model in DWSIM can be configured by starting from a solved flowsheet in steady-state mode. Additionally, each Boundary Material Stream must have a Pressure or Flow specification. In dynamic mode, a Valve Unit Operation connected to these streams will determine the Pressure-Flow relationships for the rest of the flowsheet as the remaining Unit Operation blocks get solved at each time step (Figure [1](#fig:dyn1)). The Dynamics Wizard (Section [Dynamics Wizard](#sec:dynamics-wizard)) checks these requirements and sets the flowsheet up for the dynamic mode.



<a id="fig:dyn1"></a>
![<span id="fig:dyn1" data-label="fig:dyn1"></span>Example of a valid flowsheet for dynamic mode. Both boundary streams are connected to valves. The inlet stream has a Flow specification while the outlet stream is Pressure-specified.](images/screens60/dyn1.png)

*Figure 1: <span id="fig:dyn1" data-label="fig:dyn1"></span>Example of a valid flowsheet for dynamic mode. Both boundary streams are connected to valves. The inlet stream has a Flow specification while the outlet stream is Pressure-specified.*



#### Dynamics Wizard {#sec:dynamics-wizard}

The **Dynamics Wizard** prepares a converged steady-state simulation for the dynamic mode. It reads the simulation, finds what the dynamic model needs, proposes a change for each finding, and applies the changes that you keep ticked. It opens from Dynamics \> Dynamics Wizard and from the New Dynamic Simulation card of the welcome screen, and the Classic and the Cross-Platform interfaces show the same wizard. Solve the simulation at steady state before you open it, because the wizard takes the suggested sizes and flow coefficients from the converged operating point.

The steps are the following. If a step doesn’t have any finding, the wizard hides it.

- **Check:** The wizard summarizes the findings and shows the values from which it calculates its suggestions: the target residence time of a vessel, the design opening of a valve, the integration step and the duration of the run (Figure [2](#fig:dynwiz-check)). If you change a value, the next steps suggest new numbers, and **Scan Again** reads the simulation again.

- **Separators:** Each vessel and tank gets a size, a normal level and the loops that hold its pressure and its level (Figure [3](#fig:dynwiz-separators)). The wizard sizes the gas space of a vessel for the Souders-Brown limit and the liquid space for the target residence time at the normal level. If you change the orientation, the diameter, the length or the level, the table calculates the residence time and the gas load again. The pressure loop moves the valve on the gas outlet, and the level loop moves the valve on the liquid outlet. If a vessel has a third outlet, for the heavy liquid, it also gets a loop that holds the level of the interface.

- **Valves:** In dynamic mode a valve calculates its flow from the pressures on its two sides, so each valve needs a pressure drop, a flow coefficient and a characteristic (Figure [4](#fig:dynwiz-valves)). When the drop at steady state is too small to give the valve authority over the flow, the wizard proposes a design drop. For a liquid, the design drop is the larger of 0.7 bar and 25 % of the inlet gauge pressure, and for a gas, it is the larger of 0.5 bar and 10 % of the inlet pressure, while the outlet pressure stays at half the inlet pressure or more. The wizard then sizes the flow coefficient (Kv) so that the valve passes the steady-state flow at the design opening, switches the valve to the Kv mode and turns its characteristic on: linear on a liquid outlet that a level loop moves, and equal percentage on the other valves. When an outlet of a separator or a tank goes straight to a product, the wizard inserts a valve on it. If you change a pressure, the opening or the Kv, the table calculates the rest again.

- **Streams:** In dynamic mode each stream holds either its pressure or its flow, and the network calculates the other. A feed holds its flow, and the unit it enters calculates its pressure. A product holds its pressure, and the unit it leaves calculates its flow. The table lists the feeds, the products and the streams in between that hold their flow, with the specification that each one should hold.

- **Holdup, Hydraulics, Control and Integrator:** These steps list the other findings, one per row, with the setting and the value that the wizard proposes. The Holdup step checks the volumes of reactors, heaters, coolers, exchangers, machines and column drums against the flows that they carry. The Hydraulics step gives heaters, exchangers, pumps and compressors a flow conductance. The Control step lists the problems of the control loops that the simulation already has, and the Integrator step sets the integration step, the duration and the variables that the run records.

- **Summary:** The wizard lists the changes that it is going to apply. If **Run a short test after applying the changes** is ticked, the wizard runs a few integration steps after it applies them.



<a id="fig:dynwiz-check"></a>
![<span id="fig:dynwiz-check" data-label="fig:dynwiz-check"></span>The Check step of the Dynamics Wizard.](images/screens111/dynwiz_check.png)

*Figure 2: <span id="fig:dynwiz-check" data-label="fig:dynwiz-check"></span>The Check step of the Dynamics Wizard.*





<a id="fig:dynwiz-separators"></a>
![<span id="fig:dynwiz-separators" data-label="fig:dynwiz-separators"></span>The Separators step of the Dynamics Wizard.](images/screens111/dynwiz_separators.png)

*Figure 3: <span id="fig:dynwiz-separators" data-label="fig:dynwiz-separators"></span>The Separators step of the Dynamics Wizard.*





<a id="fig:dynwiz-valves"></a>
![<span id="fig:dynwiz-valves" data-label="fig:dynwiz-valves"></span>The Valves step of the Dynamics Wizard.](images/screens111/dynwiz_valves.png)

*Figure 4: <span id="fig:dynwiz-valves" data-label="fig:dynwiz-valves"></span>The Valves step of the Dynamics Wizard.*



When you click **Finish**, the wizard applies the ticked changes in the order of the steps, solves the simulation again at steady state so that the dynamic run starts from the new operating point, and runs the test. The **Result** step then lists the changes that were applied, the result of the steady-state solution and the result of the test (Figure [5](#fig:dynwiz-result)). If a change fails or the test stops with an error, the step says so.

The valves that the wizard sizes have the option **Dynamic mode: solve flow specs with the full valve equation** turned on, so that the dynamic run reaches the same pressures as the steady state (Section [Valve](34-unit-operation-dynamic-properties.md#sec:valve-dynamics)).



<a id="fig:dynwiz-result"></a>
![<span id="fig:dynwiz-result" data-label="fig:dynwiz-result"></span>The Result step of the Dynamics Wizard.](images/screens111/dynwiz_result.png)

*Figure 5: <span id="fig:dynwiz-result" data-label="fig:dynwiz-result"></span>The Result step of the Dynamics Wizard.*



#### Event Sets

Dynamic Events are property changes that occur in a defined time step. A group of Dynamic Events is called an Event Set.

Property change events can transition from a previous state ’suddenly’ (step change), linearly, log-linearly, inverse log-linearly or randomly between the two states (reference state and the one defined by the event itself).

#### Cause-and-Effect Matrices

A cause-and-effect matrix holds the interlocks of the plant. Each item of the matrix watches one or more causes, and when they hold, the item trips and its effects take over the plant until the item clears or, if it is latching, until it is reset. A schedule runs the matrix that its Cause-and-Effect Matrix setting names, and the integrator evaluates the items after every step. The Operator Training Simulator runs the same matrix as its interlocks, and the HAZOP, LOPA and Management of Change studies read it as the safeguards of the plant.

An item has the following settings:

- **Causes:** an **Alarm** cause holds while the LL, L, H or HH alarm of an indicator is active. A **Compare** cause compares a property of an object with a value, in the units of the cause (an empty unit means SI), and an indicator is compared by its reading. An **Item tripped** cause holds while another item of the same matrix is tripped, which makes a cascaded trip.

- **Logic:** the item trips when all its causes hold, when any cause holds or, with **Voting**, when at least the number of causes that the item requires hold (2 for a 2oo3 vote).

- **Delay:** the causes must hold for this many seconds of simulated time before the item trips.

- **Latching:** if the item is latching, it stays tripped until it is reset; otherwise it clears when its causes clear. A new item is latching. The items of files made with older versions aren’t latching, because the first matrices cleared with their alarm.

- **Emergency button:** the emergency stop of the control room in the DWSIM 3D window trips the item.

- **Effects:** **Close valve** and **Open valve** drive a valve to 0 % or 100 % and lock its stem, so that the controllers and the operator can’t move it while the trip lasts. **Stop pump** holds the target speed of a pump at zero, **Controller to manual** puts a PID controller in manual with a given output, and **Set property** writes a value to a property at every step.

The Cause-and-Effect Matrices tab of the Dynamics Manager lists the matrices and their items. In the Classic interface, **Edit item...** opens the window where you edit the causes and the effects of an item, and so does a double click on its causes or its effects. In the Cross-Platform interface, the editor is the column on the right of the tab. When a run ends, the log lists the items that tripped, with the time of the trip and its first out (the cause that completed the trip). The Fluent API builds the same items with DefineCauseAndEffectMatrix, and its ImportCauseAndEffect and ExportCauseAndEffect methods read and write the workbooks of the next section.

##### Excel Workbooks of the Matrices

**Export to Excel...** writes every matrix to a workbook, one sheet per matrix, in the layout of a plant’s cause-and-effect matrix: the causes are in rows, the effects are in columns, and an X marks the effects of each item. **Import from Excel...** reads a workbook in the same layout. Before it changes the flowsheet, DWSIM lists the matrices that it found and the problems, with the sheet and the cell of each one, and if the workbook has errors, DWSIM doesn’t import it. A matrix with the same name as one of the flowsheet replaces its items. An item that keeps its name keeps its identity, so the LOPA studies still find their SIFs. A sheet has the following layout:

- **Name of the matrix:** cell B1 holds the name of the matrix. If B1 is empty, DWSIM uses the name of the sheet.

- **Effects:** each effect is a column, from column O on. Row 1 holds the kind of effect (Close valve, Open valve, Stop pump, Controller to manual or Set property), row 2 holds the tag of the object, row 3 holds the property of a Set property effect, row 4 holds the value of a Set property or a Controller to manual effect, and row 5 holds its units.

- **Causes:** row 6 holds the titles, and from row 7 on each row is a cause. Columns A to G hold the item and its settings: the name, enabled (Yes or No), the logic (All, Any or a vote such as 2oo3), the delay in seconds, latching, the emergency button and the notes. Columns H to N hold the cause: its kind (Alarm, Compare or Item tripped), the tag of the object (or the name of the item, for Item tripped), the property, the operator (\>, \>=, \<, \<=, = or \<\>), the value, the units and the alarm (LL, L, H or HH).

- **Several causes:** if the item cell of a row is empty, the row adds a cause to the item above it. If the kind of a cause is empty, DWSIM reads an alarm when the row has an alarm level, and a comparison when it has an operator or a value.

- **Marks:** an X in an effect column of any row of an item makes the effect part of the item, and so does any other mark except 0, No and -. If a column after the effects is empty in rows 1 and 2, DWSIM leaves it alone, so it can hold comments.

DWSIM reads the keywords of the workbook (the kinds of causes and effects, All, Any, Yes and No) in English, whatever the language of the interface. If you leave the latching cell of an item empty, the imported item is latching.

#### Integrators

Integrators are the components responsible to run the flowsheet sequentially in a dynamic simulation. They can be configured to run during a specified duration in fixed intervals, triggering the mass and balance solvers according to the user preference.

##### Monitored Variables

Each Integrator can have a set of monitored variables, that is, a set of object properties which will have their values stored after each integration step. Monitored variables can have their values exported for later visualization in the Spreadsheet.

#### Schedules

The Schedule is a set of definitions which, together, can be considered as a *case study* in the context of a dynamic simulation. A Schedule must have the following items defined in order to run:

- Associated Integrator (Required)

- Event Set (Optional)

- Cause-and-Effect Matrix (Optional)

- Initial Flowsheet State (Optional)

A Schedule can be run from the **Integrator Controls** window. After running a Schedule, the results (values of monitored variables at each step) can be copied to a new spreadsheet.

