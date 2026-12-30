# Builders.SemiBatchReactorBuilder

`DWSIM.Automation.FluentAPI.Builders.SemiBatchReactorBuilder`

Integrates one stirred batch. Inlets and outlet carry flow rates averaged over a complete cycle.

## Methods

### `ConnectCharge(MaterialStreamBuilder)`

Connects the initial charge to material inlet 0.

### `ConnectEnergyFeed(EnergyStreamBuilder)`

Connects the energy stream to port 2 without changing the thermal mode.

### `ConnectMeteredFeed(MaterialStreamBuilder)`

Connects the metered feed to material inlet 1. Omit for a closed batch.

### `WithBatchDuration(Quantity)`

Sets the time between initial charge and discharge, including holds.

### `WithCatalystAmountKg(double)`

Sets the mass of retained catalyst for heterogeneous reactions.

### `WithFeedWindow(Quantity, Quantity, DWSIM.UnitOperations.Reactors.Reactor_SemiBatch.FeedPattern)`

Distributes the whole metered dose over this interval, starting at the given time after charging.

### `WithHeatDuty(EnergyStreamBuilder)`

Specifies the cycle-average duty and applies it uniformly over the active batch.

### `WithJacket(Quantity, double, double)`

Configures a constant-temperature jacket with fixed area and overall coefficient.

### `WithOutletTemperature(Quantity)`

Specifies a linear temperature ramp from the initial charge to the discharge temperature.

### `WithProfileIntervals(int)`

Sets the number of reporting intervals. The feed boundaries are always included.

### `WithTurnaroundTime(Quantity)`

Sets the idle time after discharge, included when converting flows to batch amounts.

### `WithVolume(Quantity)`

Sets the vessel capacity. Zero disables the volume check.

## Properties

### `Profile`

Time points from the initial charge to discharge, with inventories in mol and heat in kJ.

### `ReactionExtents`

Extents in mol per batch by reaction ID.
