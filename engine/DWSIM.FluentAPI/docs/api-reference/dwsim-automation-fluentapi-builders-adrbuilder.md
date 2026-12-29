# Builders.ADRBuilder

`DWSIM.Automation.FluentAPI.Builders.ADRBuilder`

Steady-state axial dispersion reactor. Choose either inlet Pe or Dax.

## Methods

### `ConnectEnergyFeed(EnergyStreamBuilder)`

Connects the duty stream to the reactor's energy inlet.

### `WithAxialDispersionCoefficient(Quantity)`

Specifies the axial dispersion coefficient. Zero gives plug flow.

### `WithCatalystBed(double, double)`

Sets the fluid fraction of the bed and catalyst mass per total bed volume.

### `WithLength(Quantity)`

Sets the tube length. Diameter follows from volume and length.

### `WithPecletNumber(double)`

Specifies the Péclet number at the inlet.

### `WithSections(int)`

Sets the number of equal axial intervals.

### `WithVolume(Quantity)`

Sets the total bed volume.

## Properties

### `DispersionCoefficientM2PerSecond`

Axial dispersion coefficient in m²/s after the last solve.

### `InletPecletNumber`

Inlet Péclet number after the last solve. Infinite in plug flow.

### `Profile`

Axial position (m), temperature (K), pressure (Pa) and local compound data, starting just inside the inlet.

### `ProfilePointCount`

Number of nodes in the last converged profile.
