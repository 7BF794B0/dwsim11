using System.Collections.Generic;
using DWSIM.UnitOperations.Reactors;

namespace DWSIM.Automation.FluentAPI.Builders
{
    /// <summary>Common reactor configuration. Shared by all reactor builders via inheritance.</summary>
    public abstract class ReactorBuilder<TObject, TSelf> : UnitOpBuilder<TObject, TSelf>
        where TObject : Reactor
        where TSelf : ReactorBuilder<TObject, TSelf>
    {
        /// <summary>Initialises the reactor builder with its owning flowsheet and the underlying DWSIM reactor.</summary>
        protected ReactorBuilder(Flowsheet f, TObject o) : base(f, o) { }

        /// <summary>Sets the thermal operation mode (Isothermic, Adiabatic, OutletTemperature, NonIsothermalNonAdiabatic, HeatExchange).</summary>
        public TSelf WithOperationMode(OperationMode mode) { Object.ReactorOperationMode = mode; return Self; }
        /// <summary>Binds the reactor to the reaction set identified by <paramref name="id"/>.</summary>
        public TSelf WithReactionSet(string id) { Object.ReactionSetID = id; return Self; }
        /// <summary>Binds the reactor to the reaction set described by <paramref name="set"/>.</summary>
        public TSelf WithReactionSet(ReactionSetBuilder set) { Object.ReactionSetID = set.Id; return Self; }
        /// <summary>Sets the inlet-to-outlet pressure drop across the reactor.</summary>
        public TSelf WithPressureDrop(Quantity dp) { Object.DeltaP = dp.SI; return Self; }
        /// <summary>Shortcut for <see cref="WithOperationMode"/> with <see cref="OperationMode.Isothermic"/>.</summary>
        public TSelf Isothermal() { Object.ReactorOperationMode = OperationMode.Isothermic; return Self; }
        /// <summary>Shortcut for <see cref="WithOperationMode"/> with <see cref="OperationMode.Adiabatic"/>.</summary>
        public TSelf Adiabatic() { Object.ReactorOperationMode = OperationMode.Adiabatic; return Self; }

        /// <summary>Heat duty exchanged with the surroundings (kW). Available after Solve().</summary>
        public double HeatDutyKW => Object.DeltaQ.GetValueOrDefault();
    }

    /// <summary>Fluent builder for the Conversion Reactor unit operation. Call <see cref="Flowsheet.AddConversionReactor"/> to obtain one.</summary>
    public sealed class ConversionReactorBuilder : ReactorBuilder<Reactor_Conversion, ConversionReactorBuilder>
    {
        internal ConversionReactorBuilder(Flowsheet f, Reactor_Conversion o) : base(f, o) { }
    }

    /// <summary>Distributes non-inert feed mass by yield. No reaction set is needed.</summary>
    public sealed class YieldReactorBuilder : ReactorBuilder<Reactor_Yield, YieldReactorBuilder>
    {
        internal YieldReactorBuilder(Flowsheet f, Reactor_Yield o) : base(f, o) { }

        /// <summary>Sets the yield in kg of product per kg of non-inert feed.</summary>
        public YieldReactorBuilder WithMassYield(string compound, double kgPerKg)
        {
            Object.SetYield(compound, kgPerKg);
            return this;
        }

        /// <summary>Sets the yield in kmol of product per kg of non-inert feed.</summary>
        public YieldReactorBuilder WithMolarYield(string compound, double kmolPerKg)
        {
            Object.SetYield(compound, kmolPerKg, Reactor_Yield.YieldBasis.Molar);
            return this;
        }

        /// <summary>Passes the compound through unchanged and excludes it from the yield basis.</summary>
        public YieldReactorBuilder WithInert(string compound)
        {
            Object.SetYield(compound, 0, Reactor_Yield.YieldBasis.Inert);
            return this;
        }

        /// <summary>Specifies the outlet temperature and calculates the required duty.</summary>
        public YieldReactorBuilder WithOutletTemperature(Quantity temperature)
        {
            Object.ReactorOperationMode = OperationMode.OutletTemperature;
            Object.OutletTemperature = temperature.SI;
            return this;
        }

        /// <summary>Connects an energy stream at port 1 without changing the thermal mode.</summary>
        public YieldReactorBuilder ConnectEnergyFeed(EnergyStreamBuilder stream) => base.ConnectEnergyFeed(stream, 1);

        /// <summary>Uses the duty of this energy stream to calculate the outlet temperature.</summary>
        public YieldReactorBuilder WithHeatDuty(EnergyStreamBuilder stream)
        {
            Object.ReactorOperationMode = OperationMode.NonIsothermalNonAdiabatic;
            return ConnectEnergyFeed(stream);
        }

        /// <summary>Normalized yields in kg/kg after solving, excluding inerts.</summary>
        public IReadOnlyDictionary<string, double> NormalizedMassYields => Object.NormalizedMassYields;
        /// <summary>Outlet mass flow of each compound in kg/s after solving, including inerts.</summary>
        public IReadOnlyDictionary<string, double> ProductMassFlows => Object.ProductMassFlows;
    }

    /// <summary>Fluent builder for the Equilibrium Reactor unit operation. Call <see cref="Flowsheet.AddEquilibriumReactor"/> to obtain one.</summary>
    public sealed class EquilibriumReactorBuilder : ReactorBuilder<Reactor_Equilibrium, EquilibriumReactorBuilder>
    {
        internal EquilibriumReactorBuilder(Flowsheet f, Reactor_Equilibrium o) : base(f, o) { }
    }

    /// <summary>Fluent builder for the Gibbs Reactor unit operation. Call <see cref="Flowsheet.AddGibbsReactor"/> to obtain one.</summary>
    public sealed class GibbsReactorBuilder : ReactorBuilder<Reactor_Gibbs, GibbsReactorBuilder>
    {
        internal GibbsReactorBuilder(Flowsheet f, Reactor_Gibbs o) : base(f, o) { }
    }

    /// <summary>Fluent builder for the CSTR unit operation. Call <see cref="Flowsheet.AddCSTR"/> to obtain one.</summary>
    public sealed class CSTRBuilder : ReactorBuilder<Reactor_CSTR, CSTRBuilder>
    {
        internal CSTRBuilder(Flowsheet f, Reactor_CSTR o) : base(f, o) { }

        /// <summary>Sets <c>Volume</c> (SI) and returns this builder for chaining.</summary>
        public CSTRBuilder WithVolume(Quantity v) { Object.Volume = v.SI; return this; }
        /// <summary>Sets <c>Headspace Fraction</c> and returns this builder for chaining.</summary>
        public CSTRBuilder WithHeadspaceFraction(double f) { Object.Headspace = f; return this; }
        /// <summary>Sets <c>Isothermal Temperature</c> (SI) and returns this builder for chaining.</summary>
        public CSTRBuilder WithIsothermalTemperature(Quantity t) { Object.IsothermalTemperature = t.SI; return this; }
        /// <summary>Sets <c>Catalyst Amount Kg</c> and returns this builder for chaining.</summary>
        public CSTRBuilder WithCatalystAmountKg(double kg) { Object.CatalystAmount = kg; return this; }
    }

    /// <summary>Integrates one stirred batch. Inlets and outlet carry flow rates averaged over a complete cycle.</summary>
    public sealed class SemiBatchReactorBuilder : ReactorBuilder<Reactor_SemiBatch, SemiBatchReactorBuilder>
    {
        internal SemiBatchReactorBuilder(Flowsheet f, Reactor_SemiBatch o) : base(f, o) { }

        /// <summary>Sets the time between initial charge and discharge, including holds.</summary>
        public SemiBatchReactorBuilder WithBatchDuration(Quantity duration) { Object.BatchDuration = duration.SI; return this; }
        /// <summary>Sets the idle time after discharge, included when converting flows to batch amounts.</summary>
        public SemiBatchReactorBuilder WithTurnaroundTime(Quantity time) { Object.TurnaroundTime = time.SI; return this; }
        /// <summary>Distributes the whole metered dose over this interval, starting at the given time after charging.</summary>
        public SemiBatchReactorBuilder WithFeedWindow(Quantity start, Quantity duration,
            Reactor_SemiBatch.FeedPattern pattern = Reactor_SemiBatch.FeedPattern.Constant)
        {
            Object.FeedStartTime = start.SI;
            Object.FeedDuration = duration.SI;
            Object.FeedMode = pattern;
            return this;
        }
        /// <summary>Sets the vessel capacity. Zero disables the volume check.</summary>
        public SemiBatchReactorBuilder WithVolume(Quantity volume) { Object.Volume = volume.SI; return this; }
        /// <summary>Sets the mass of retained catalyst for heterogeneous reactions.</summary>
        public SemiBatchReactorBuilder WithCatalystAmountKg(double kg) { Object.CatalystAmount = kg; return this; }
        /// <summary>Sets the number of reporting intervals. The feed boundaries are always included.</summary>
        public SemiBatchReactorBuilder WithProfileIntervals(int intervals) { Object.ProfileIntervals = intervals; return this; }
        /// <summary>Specifies a linear temperature ramp from the initial charge to the discharge temperature.</summary>
        public SemiBatchReactorBuilder WithOutletTemperature(Quantity temperature)
        {
            Object.ReactorOperationMode = OperationMode.OutletTemperature;
            Object.OutletTemperature = temperature.SI;
            return this;
        }
        /// <summary>Configures a constant-temperature jacket with fixed area and overall coefficient.</summary>
        public SemiBatchReactorBuilder WithJacket(Quantity temperature, double areaM2, double coefficientWPerM2K)
        {
            Object.ReactorOperationMode = OperationMode.HeatExchange;
            Object.CoolantInletTemperature = temperature.SI;
            Object.HeatExchangeArea = areaM2;
            Object.OverallHeatTransferCoefficient = coefficientWPerM2K;
            return this;
        }
        /// <summary>Connects the initial charge to material inlet 0.</summary>
        public SemiBatchReactorBuilder ConnectCharge(MaterialStreamBuilder stream) => ConnectFeed(stream, 0);
        /// <summary>Connects the metered feed to material inlet 1. Omit for a closed batch.</summary>
        public SemiBatchReactorBuilder ConnectMeteredFeed(MaterialStreamBuilder stream) => ConnectFeed(stream, 1);
        /// <summary>Connects the energy stream to port 2 without changing the thermal mode.</summary>
        public SemiBatchReactorBuilder ConnectEnergyFeed(EnergyStreamBuilder stream) => base.ConnectEnergyFeed(stream, 2);
        /// <summary>Specifies the cycle-average duty and applies it uniformly over the active batch.</summary>
        public SemiBatchReactorBuilder WithHeatDuty(EnergyStreamBuilder stream)
        {
            Object.ReactorOperationMode = OperationMode.NonIsothermalNonAdiabatic;
            return ConnectEnergyFeed(stream);
        }
        /// <summary>Time points from the initial charge to discharge, with inventories in mol and heat in kJ.</summary>
        public IReadOnlyList<Reactor_SemiBatch.BatchPoint> Profile => Object.Profile;
        /// <summary>Extents in mol per batch by reaction ID.</summary>
        public IReadOnlyDictionary<string, double> ReactionExtents => Object.ReactionExtents;
    }

    /// <summary>Fluent builder for the PFR unit operation. Call <see cref="Flowsheet.AddPFR"/> to obtain one.</summary>
    public sealed class PFRBuilder : ReactorBuilder<Reactor_PFR, PFRBuilder>
    {
        internal PFRBuilder(Flowsheet f, Reactor_PFR o) : base(f, o) { }

        /// <summary>Sets <c>Volume</c> (SI) and returns this builder for chaining.</summary>
        public PFRBuilder WithVolume(Quantity v) { Object.Volume = v.SI; return this; }

        // ---- Property profile access (populated after Calculate) ----

        /// <summary>Composition/temperature/pressure profile along the reactor length.
        /// Each element is (Position_m, Temperature_K, Pressure_Pa, List&lt;ProfileItem&gt;).
        /// Null or empty if not yet calculated.</summary>
        public List<System.Tuple<double, double, double, List<ProfileItem>>> Profile => Object.Profile;

        /// <summary>Number of axial points in the profile (0 if not yet calculated).</summary>
        public int ProfilePointCount => Object.Profile?.Count ?? 0;
    }

    /// <summary>Steady-state axial dispersion reactor. Choose either inlet Pe or Dax.</summary>
    public sealed class ADRBuilder : ReactorBuilder<Reactor_ADR, ADRBuilder>
    {
        internal ADRBuilder(Flowsheet f, Reactor_ADR o) : base(f, o) { }

        /// <summary>Sets the total bed volume.</summary>
        public ADRBuilder WithVolume(Quantity volume) { Object.Volume = volume.SI; return this; }
        /// <summary>Sets the tube length. Diameter follows from volume and length.</summary>
        public ADRBuilder WithLength(Quantity length) { Object.Length = length.SI; return this; }
        /// <summary>Sets the number of equal axial intervals.</summary>
        public ADRBuilder WithSections(int sections) { Object.NumberOfSections = sections; return this; }
        /// <summary>Sets the fluid fraction of the bed and catalyst mass per total bed volume.</summary>
        public ADRBuilder WithCatalystBed(double voidFraction, double loadingKgPerCubicMeter)
        {
            Object.CatalystVoidFraction = voidFraction;
            Object.CatalystLoading = loadingKgPerCubicMeter;
            return this;
        }
        /// <summary>Connects the duty stream to the reactor's energy inlet.</summary>
        public ADRBuilder ConnectEnergyFeed(EnergyStreamBuilder stream) => base.ConnectEnergyFeed(stream, 1);
        /// <summary>Specifies the Péclet number at the inlet.</summary>
        public ADRBuilder WithPecletNumber(double pe)
        {
            Object.DispersionMode = Reactor_ADR.DispersionSpecification.PecletNumber;
            Object.PecletNumber = pe;
            return this;
        }
        /// <summary>Specifies the axial dispersion coefficient. Zero gives plug flow.</summary>
        public ADRBuilder WithAxialDispersionCoefficient(Quantity coefficient)
        {
            Object.DispersionMode = Reactor_ADR.DispersionSpecification.DispersionCoefficient;
            Object.AxialDispersionCoefficient = coefficient.SI;
            return this;
        }
        /// <summary>Axial position (m), temperature (K), pressure (Pa) and local compound data, starting just inside the inlet.</summary>
        public List<System.Tuple<double, double, double, List<ProfileItem>>> Profile => Object.Profile;
        /// <summary>Number of nodes in the last converged profile.</summary>
        public int ProfilePointCount => Object.Profile.Count;
        /// <summary>Inlet Péclet number after the last solve. Infinite in plug flow.</summary>
        public double InletPecletNumber => Object.CalculatedPecletNumber;
        /// <summary>Axial dispersion coefficient in m²/s after the last solve.</summary>
        public double DispersionCoefficientM2PerSecond => Object.CalculatedDispersionCoefficient;
    }
}
