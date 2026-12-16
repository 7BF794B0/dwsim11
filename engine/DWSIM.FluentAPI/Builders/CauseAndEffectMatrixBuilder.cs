using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DWSIM.DynamicsManager;
using DWSIM.Interfaces;
using DynEnums = DWSIM.Interfaces.Enums.Dynamics;

namespace DWSIM.Automation.FluentAPI.Builders
{
    /// <summary>
    /// Configures a cause-and-effect matrix: the interlocks that trip during a run when their causes hold, and
    /// act on the plant through their effects. Obtain one from <see cref="DynamicsConfigBuilder.DefineCauseAndEffectMatrix"/>.
    /// </summary>
    /// <example>
    /// <code>
    /// fs.Dynamics.DefineCauseAndEffectMatrix("Trips")
    ///   .AddItem("close the feed valve on high level")
    ///       .WhenAlarm("LI-01", DynEnums.DynamicsAlarmType.HH)
    ///       .Then("V-01", "Opening Setpoint", 0.0, "%")
    ///   .And();
    /// </code>
    /// </example>
    public sealed class CauseAndEffectMatrixBuilder
    {
        private readonly Flowsheet _flowsheet;

        internal CauseAndEffectMatrixBuilder(Flowsheet flowsheet, IDynamicsCauseAndEffectMatrix matrix)
        {
            _flowsheet = flowsheet;
            Object = matrix;
        }

        /// <summary>The underlying DWSIM matrix.</summary>
        public IDynamicsCauseAndEffectMatrix Object { get; }

        /// <summary>The matrix's description, which is how a schedule refers to it.</summary>
        public string Name => Object.Description;

        /// <summary>The matrix's internal ID.</summary>
        public string Id => Object.ID;

        internal Flowsheet Owner => _flowsheet;

        /// <summary>
        /// Adds an interlock and returns its builder. Chain its causes (<c>WhenAlarm</c>, <c>When</c>,
        /// <c>WhenTripped</c>) and effects (<c>CloseValve</c>, <c>Then</c>...), then <c>And()</c>.
        /// </summary>
        public CauseAndEffectItemBuilder AddItem(string description)
        {
            var item = new CauseAndEffectItem
            {
                ID = Guid.NewGuid().ToString(),
                Description = description,
                Enabled = true
            };
            Object.Items.Add(item.ID, item);
            return new CauseAndEffectItemBuilder(this, item);
        }

        /// <summary>Removes the interlock with this description; does nothing when there is none.</summary>
        public CauseAndEffectMatrixBuilder RemoveItem(string description)
        {
            var match = Object.Items.Values
                .FirstOrDefault(i => string.Equals(i.Description, description, StringComparison.OrdinalIgnoreCase));
            if (match != null) Object.Items.Remove(match.ID);
            return this;
        }

        /// <summary>Descriptions of every interlock in the matrix.</summary>
        public IReadOnlyList<string> ItemDescriptions =>
            Object.Items.Values.Select(i => i.Description).ToList();
    }

    /// <summary>
    /// Configures a single interlock: its causes, how they combine, the delay and the latch, and the effects that
    /// take over the plant while it is tripped. Obtain one from <see cref="CauseAndEffectMatrixBuilder.AddItem"/>.
    /// </summary>
    /// <example>
    /// <code>
    /// fs.Dynamics.DefineCauseAndEffectMatrix("ESD")
    ///   .AddItem("V-100 high pressure")
    ///       .When("PT-100A", "Monitored Value", ">", 12, "bar")
    ///       .When("PT-100B", "Monitored Value", ">", 12, "bar")
    ///       .When("PT-100C", "Monitored Value", ">", 12, "bar")
    ///       .Voting(2).Delay(2).Latching()
    ///       .CloseValve("XV-101").StopPump("P-101").ControllerToManual("PIC-100", 0)
    ///   .And();
    /// </code>
    /// </example>
    public sealed class CauseAndEffectItemBuilder
    {
        private readonly CauseAndEffectMatrixBuilder _matrix;

        internal CauseAndEffectItemBuilder(CauseAndEffectMatrixBuilder matrix, IDynamicsCauseAndEffectItem item)
        {
            _matrix = matrix;
            Object = item;
        }

        /// <summary>The underlying DWSIM matrix item.</summary>
        public IDynamicsCauseAndEffectItem Object { get; }

        /// <summary>Adds a cause: an alarm of an indicator.</summary>
        public CauseAndEffectItemBuilder WhenAlarm(string indicatorTag, DynEnums.DynamicsAlarmType alarm)
        {
            var obj = _matrix.Owner.ResolveByTag(indicatorTag);
            if (!(obj is IIndicator))
                throw new ArgumentException("'" + indicatorTag + "' is not an indicator.", nameof(indicatorTag));
            Object.Causes.Add(new CauseAndEffectCause { CauseType = DynEnums.DynamicsCauseType.AlarmActive, ObjectID = obj.Name, AlarmType = alarm });
            return this;
        }

        /// <summary>
        /// Adds a cause: a property of an object compared with a value. <paramref name="op"/> is one of &gt;, &gt;=,
        /// &lt;, &lt;=, = and &lt;&gt;. The value is in <paramref name="units"/>, or in the flowsheet's units when
        /// they are not given. On an indicator, the property "Monitored Value" is its reading.
        /// </summary>
        public CauseAndEffectItemBuilder When(string objectTag, string propertyId, string op, double value, string units = null)
        {
            var obj = _matrix.Owner.ResolveByTag(objectTag);
            DynEnums.DynamicsCompareOperator compare;
            if (!DWSIM.Automation.DynamicRunner.CauseAndEffectText.TryParseOperator(op, out compare))
                throw new ArgumentException("'" + op + "' is not an operator; use >, >=, <, <=, = or <>.", nameof(op));
            if (units == null) units = DefaultUnits(obj, propertyId);
            Object.Causes.Add(new CauseAndEffectCause
            {
                CauseType = DynEnums.DynamicsCauseType.Compare,
                ObjectID = obj.Name,
                PropertyID = propertyId ?? "",
                Operator = compare,
                Value = value,
                Units = units ?? ""
            });
            return this;
        }

        /// <summary>Adds a cause: another item of the same matrix is tripped (a cascaded trip).</summary>
        public CauseAndEffectItemBuilder WhenTripped(string itemDescription)
        {
            var other = _matrix.Object.Items.Values.FirstOrDefault(i => string.Equals(i.Description, itemDescription, StringComparison.OrdinalIgnoreCase));
            if (other == null) throw new ArgumentException("The matrix has no item '" + itemDescription + "'.", nameof(itemDescription));
            Object.Causes.Add(new CauseAndEffectCause { CauseType = DynEnums.DynamicsCauseType.ItemTripped, ObjectID = other.ID });
            return this;
        }

        /// <summary>The item trips when every cause holds (the default).</summary>
        public CauseAndEffectItemBuilder AllCauses() { Object.Logic = DynEnums.DynamicsCauseLogic.All; return this; }

        /// <summary>The item trips when any cause holds.</summary>
        public CauseAndEffectItemBuilder AnyCause() { Object.Logic = DynEnums.DynamicsCauseLogic.Any; return this; }

        /// <summary>The item trips when at least <paramref name="required"/> causes hold (2 for 2oo3).</summary>
        public CauseAndEffectItemBuilder Voting(int required)
        {
            if (required < 1) throw new ArgumentOutOfRangeException(nameof(required));
            Object.Logic = DynEnums.DynamicsCauseLogic.Voting;
            Object.RequiredCauses = required;
            return this;
        }

        /// <summary>The causes must hold for this many seconds of simulated time before the item trips.</summary>
        public CauseAndEffectItemBuilder Delay(double seconds)
        {
            if (seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));
            Object.DelaySeconds = seconds;
            return this;
        }

        /// <summary>A latching item stays tripped until it is reset; otherwise it clears when its causes clear.</summary>
        public CauseAndEffectItemBuilder Latching(bool latching = true) { Object.Latching = latching; return this; }

        /// <summary>The emergency stop of the control room trips the item.</summary>
        public CauseAndEffectItemBuilder EmergencyButton(bool trips = true) { Object.EmergencyButton = trips; return this; }

        /// <summary>Free text about the item: its purpose, its SIF, its P&amp;ID.</summary>
        public CauseAndEffectItemBuilder Notes(string notes) { Object.Notes = notes ?? ""; return this; }

        /// <summary>Adds an effect: assign a value to a property while the item is tripped.</summary>
        public CauseAndEffectItemBuilder Then(string objectTag, string propertyId, double value, string units = null)
        {
            var obj = _matrix.Owner.ResolveByTag(objectTag);
            if (units == null) units = DefaultUnits(obj, propertyId);
            Object.Effects.Add(new CauseAndEffectEffect
            {
                EffectType = DynEnums.DynamicsEffectType.SetProperty,
                ObjectID = obj.Name,
                PropertyID = propertyId ?? "",
                Value = value,
                Units = units ?? ""
            });
            return this;
        }

        /// <summary>Adds an effect: drive a valve closed and lock its stem while the item is tripped.</summary>
        public CauseAndEffectItemBuilder CloseValve(string valveTag) => AddEffect(valveTag, DynEnums.DynamicsEffectType.CloseValve, typeof(DWSIM.UnitOperations.UnitOperations.Valve));

        /// <summary>Adds an effect: drive a valve open and lock its stem while the item is tripped.</summary>
        public CauseAndEffectItemBuilder OpenValve(string valveTag) => AddEffect(valveTag, DynEnums.DynamicsEffectType.OpenValve, typeof(DWSIM.UnitOperations.UnitOperations.Valve));

        /// <summary>Adds an effect: hold the target speed of a pump at zero while the item is tripped.</summary>
        public CauseAndEffectItemBuilder StopPump(string pumpTag) => AddEffect(pumpTag, DynEnums.DynamicsEffectType.StopPump, typeof(DWSIM.UnitOperations.UnitOperations.Pump));

        /// <summary>
        /// Adds an effect: put a PID controller in manual with this output while the item is tripped. The output is
        /// in <paramref name="units"/>, or in the units of the controller's manipulated variable.
        /// </summary>
        public CauseAndEffectItemBuilder ControllerToManual(string controllerTag, double output, string units = null)
        {
            AddEffect(controllerTag, DynEnums.DynamicsEffectType.ControllerToManual, typeof(DWSIM.UnitOperations.SpecialOps.PIDController));
            var e = Object.Effects[Object.Effects.Count - 1];
            e.Value = output;
            e.Units = units ?? "";
            return this;
        }

        private CauseAndEffectItemBuilder AddEffect(string tag, DynEnums.DynamicsEffectType type, Type expected)
        {
            var obj = _matrix.Owner.ResolveByTag(tag);
            if (!expected.IsInstanceOfType(obj))
                throw new ArgumentException("'" + tag + "' is not a " + expected.Name + ".", nameof(tag));
            Object.Effects.Add(new CauseAndEffectEffect { EffectType = type, ObjectID = obj.Name });
            return this;
        }

        private string DefaultUnits(ISimulationObject obj, string propertyId)
        {
            if (obj is IIndicator ind && (string.IsNullOrEmpty(propertyId) || propertyId == "Monitored Value"))
                return ind.SelectedPropertyUnits ?? "";
            var su = _matrix.Owner.Inner.FlowsheetOptions.SelectedUnitSystem;
            PropertyCatalog.EnsureDynamicProperties(obj);
            return obj.IsDynamicProperty(propertyId)
                ? su.GetCurrentUnits(obj.GetDynamicPropertyUnitType(propertyId))
                : obj.GetPropertyUnit(propertyId, su);
        }

        /// <summary>Enables or disables the interlock without removing it.</summary>
        public CauseAndEffectItemBuilder Enabled(bool enabled = true)
        {
            Object.Enabled = enabled;
            return this;
        }

        /// <summary>Returns to the matrix, to add the next interlock.</summary>
        public CauseAndEffectMatrixBuilder And() => _matrix;
    }
}
