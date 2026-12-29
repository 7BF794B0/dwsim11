# Builders.YieldReactorBuilder

`DWSIM.Automation.FluentAPI.Builders.YieldReactorBuilder`

Distributes non-inert feed mass by yield. No reaction set is needed.

## Methods

### `ConnectEnergyFeed(EnergyStreamBuilder)`

Connects an energy stream at port 1 without changing the thermal mode.

### `WithHeatDuty(EnergyStreamBuilder)`

Uses the duty of this energy stream to calculate the outlet temperature.

### `WithInert(string)`

Passes the compound through unchanged and excludes it from the yield basis.

### `WithMassYield(string, double)`

Sets the yield in kg of product per kg of non-inert feed.

### `WithMolarYield(string, double)`

Sets the yield in kmol of product per kg of non-inert feed.

### `WithOutletTemperature(Quantity)`

Specifies the outlet temperature and calculates the required duty.

## Properties

### `NormalizedMassYields`

Normalized yields in kg/kg after solving, excluding inerts.

### `ProductMassFlows`

Outlet mass flow of each compound in kg/s after solving, including inerts.
