using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DWSIM.Interfaces;
using DWSIM.Interfaces.Enums;
using DWSIM.Localization;
using DWSIM.SharedClasses.SystemsOfUnits;
using DWSIM.UnitOperations.SpecialOps;
using DWSIM.UnitOperations.UnitOperations;
using DynEnums = DWSIM.Interfaces.Enums.Dynamics;

namespace DWSIM.Automation.DynamicRunner
{
    /// <summary>The state of one item of a cause-and-effect matrix during a run.</summary>
    public sealed class CauseAndEffectState
    {
        internal CauseAndEffectState(IDynamicsCauseAndEffectItem item) { Item = item; }

        public IDynamicsCauseAndEffectItem Item { get; }

        /// <summary>The effects of the item are acting on the plant.</summary>
        public bool Tripped { get; set; }

        /// <summary>The simulated time of the trip.</summary>
        public TimeSpan? TrippedAt { get; set; }

        /// <summary>The simulated time since which the causes hold (the delay counts from here).</summary>
        public TimeSpan? ConditionSince { get; set; }

        /// <summary>The cause that completed the trip, as text.</summary>
        public string FirstOut { get; set; } = "";

        /// <summary>The logic keeps running and reports what it would do, without acting.</summary>
        public bool Bypassed { get; set; }

        /// <summary>The causes hold, whether or not the item has tripped.</summary>
        public bool ConditionsMet { get; set; }
    }

    public enum CauseAndEffectEventKind
    {
        Tripped,
        Cleared,
        WouldTrip,
        Reset,
        ResetRefused,
        BypassOn,
        BypassOff,
        EffectFailed
    }

    /// <summary>Something that happened to an item: a trip, a clear, a reset, a failed effect.</summary>
    public sealed class CauseAndEffectEvent
    {
        public CauseAndEffectEventKind Kind;
        public CauseAndEffectState State;
        public TimeSpan Time;
        /// <summary>The first out of a trip, the effect that failed with its error, or who acted.</summary>
        public string Detail = "";
    }

    /// <summary>
    /// Runs the items of a cause-and-effect matrix: after each step it evaluates the causes of every item, trips
    /// the ones whose causes held for their delay, and applies the effects of the tripped ones, so that they win
    /// over the controllers and the operator. A latching item stays tripped until it is reset; any other item
    /// clears when its causes clear. The integrator runs one engine per run, and the operator training runs its
    /// own, with the bypass, the reset and the journal.
    /// </summary>
    public sealed class CauseAndEffectEngine
    {
        private readonly IFlowsheet _flowsheet;
        private readonly List<CauseAndEffectState> _states = new List<CauseAndEffectState>();
        private readonly object _lock = new object();

        public CauseAndEffectEngine(IFlowsheet flowsheet)
        {
            _flowsheet = flowsheet ?? throw new ArgumentNullException(nameof(flowsheet));
            Resolve = DefaultResolve;
            ReadValue = DefaultRead;
        }

        public IFlowsheet Flowsheet => _flowsheet;

        /// <summary>Finds an object by its name (ID) or by its tag. A host may replace it.</summary>
        public Func<string, ISimulationObject> Resolve { get; set; }

        /// <summary>
        /// Reads a property of an object in the given units (empty means SI); NaN when it can't be read. A host may
        /// replace it, as the operator training does to read its transmitters.
        /// </summary>
        public Func<ISimulationObject, string, string, double> ReadValue { get; set; }

        /// <summary>Raised for every trip, clear, reset, bypass and failed effect.</summary>
        public event Action<CauseAndEffectEvent> Changed;

        /// <summary>The ID of the matrix that the engine runs, when it was loaded from one.</summary>
        public string MatrixID { get; private set; } = "";

        public List<CauseAndEffectState> States
        {
            get { lock (_lock) return _states.ToList(); }
        }

        public int TrippedCount
        {
            get { lock (_lock) return _states.Count(s => s.Tripped); }
        }

        /// <summary>Runs the items of a matrix. Trips in progress are released.</summary>
        public void Load(IDynamicsCauseAndEffectMatrix matrix)
        {
            Load(matrix != null ? matrix.Items.Values : Enumerable.Empty<IDynamicsCauseAndEffectItem>());
            MatrixID = matrix?.ID ?? "";
        }

        /// <summary>Runs these items. Trips in progress are released.</summary>
        public void Load(IEnumerable<IDynamicsCauseAndEffectItem> items)
        {
            lock (_lock)
            {
                foreach (var s in _states.Where(s => s.Tripped).ToList()) Release(s);
                _states.Clear();
                foreach (var item in items ?? Enumerable.Empty<IDynamicsCauseAndEffectItem>())
                    if (item != null) _states.Add(new CauseAndEffectState(item));
                MatrixID = "";
            }
        }

        public CauseAndEffectState Find(string idOrName)
        {
            if (string.IsNullOrEmpty(idOrName)) return null;
            lock (_lock)
                return _states.FirstOrDefault(s => s.Item.ID == idOrName)
                    ?? _states.FirstOrDefault(s => string.Equals(s.Item.Description, idOrName, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>A fresh run starts without trips, bypasses or timers.</summary>
        public void ResetAll()
        {
            lock (_lock)
            {
                foreach (var s in _states)
                {
                    if (s.Tripped) Release(s);
                    s.ConditionSince = null;
                    s.ConditionsMet = false;
                    s.FirstOut = "";
                    s.Bypassed = false;
                }
            }
        }

        // ── evaluation (after a step) ─────────────────────────────────────

        /// <summary>Evaluates every item at the simulated time <paramref name="now"/>, and trips or clears it.</summary>
        public void Evaluate(TimeSpan now)
        {
            foreach (var s in States)
            {
                if (!s.Item.Enabled) { s.ConditionsMet = false; s.ConditionSince = null; continue; }
                string firstOut;
                var met = EvaluateCauses(s.Item, out firstOut);
                s.ConditionsMet = met;
                if (met)
                {
                    if (s.ConditionSince == null) s.ConditionSince = now;
                    var held = (now - s.ConditionSince.Value).TotalSeconds;
                    if (!s.Tripped && held >= s.Item.DelaySeconds - 1e-9)
                    {
                        if (s.Bypassed)
                        {
                            var text = L10n.T("bypassed: {0}", firstOut);
                            if (s.FirstOut != text)
                            {
                                s.FirstOut = text;
                                Raise(CauseAndEffectEventKind.WouldTrip, s, now, firstOut);
                            }
                        }
                        else
                        {
                            Trip(s, now, firstOut);
                        }
                    }
                }
                else
                {
                    s.ConditionSince = null;
                    if (s.Tripped && !s.Item.Latching)
                    {
                        Release(s);
                        Raise(CauseAndEffectEventKind.Cleared, s, now, "");
                    }
                }
            }
        }

        private bool EvaluateCauses(IDynamicsCauseAndEffectItem item, out string firstOut)
        {
            firstOut = "";
            var causes = item.Causes;
            if (causes == null || causes.Count == 0) return false;
            var count = 0;
            foreach (var c in causes)
            {
                if (!EvaluateCause(c)) continue;
                count++;
                if (firstOut.Length == 0) firstOut = DescribeCause(c);
            }
            switch (item.Logic)
            {
                case DynEnums.DynamicsCauseLogic.Any: return count > 0;
                case DynEnums.DynamicsCauseLogic.Voting: return count >= Math.Max(1, Math.Min(item.RequiredCauses, causes.Count));
                default: return count == causes.Count;
            }
        }

        /// <summary>True when the cause holds now.</summary>
        public bool EvaluateCause(IDynamicsCause c)
        {
            try
            {
                switch (c.CauseType)
                {
                    case DynEnums.DynamicsCauseType.AlarmActive:
                        {
                            var obj = Resolve(c.ObjectID);
                            var ind = obj as IIndicator;
                            if (ind == null) return false;
                            // A gauge works out its alarms in Calculate, which only the drawing calls otherwise.
                            try { obj.Calculate(); } catch { }
                            switch (c.AlarmType)
                            {
                                case DynEnums.DynamicsAlarmType.LL: return ind.VeryLowAlarmActive;
                                case DynEnums.DynamicsAlarmType.L: return ind.LowAlarmActive;
                                case DynEnums.DynamicsAlarmType.H: return ind.HighAlarmActive;
                                default: return ind.VeryHighAlarmActive;
                            }
                        }
                    case DynEnums.DynamicsCauseType.ItemTripped:
                        {
                            var other = Find(c.ObjectID);
                            return other != null && other.Tripped;
                        }
                    default:
                        {
                            var value = ReadValue(Resolve(c.ObjectID), c.PropertyID, c.Units ?? "");
                            if (double.IsNaN(value)) return false;
                            var tol = 1e-9 * Math.Max(1.0, Math.Abs(c.Value));
                            switch (c.Operator)
                            {
                                case DynEnums.DynamicsCompareOperator.Greater: return value > c.Value;
                                case DynEnums.DynamicsCompareOperator.GreaterOrEqual: return value >= c.Value;
                                case DynEnums.DynamicsCompareOperator.Less: return value < c.Value;
                                case DynEnums.DynamicsCompareOperator.LessOrEqual: return value <= c.Value;
                                case DynEnums.DynamicsCompareOperator.Equal: return Math.Abs(value - c.Value) <= tol;
                                default: return Math.Abs(value - c.Value) > tol;
                            }
                        }
                }
            }
            catch
            {
                return false;
            }
        }

        private void Trip(CauseAndEffectState s, TimeSpan now, string firstOut)
        {
            s.Tripped = true;
            s.TrippedAt = now;
            s.FirstOut = firstOut;
            Apply(s, now);
            Raise(CauseAndEffectEventKind.Tripped, s, now, firstOut);
        }

        /// <summary>Trips an item by hand (a test, the instructor, the emergency stop).</summary>
        public void TripManually(CauseAndEffectState s, TimeSpan now, string reason)
        {
            if (s == null || s.Tripped) return;
            Trip(s, now, reason ?? "");
        }

        // ── enforcement ────────────────────────────────────────────────────

        /// <summary>Applies the effects of every tripped item.</summary>
        public void Enforce()
        {
            foreach (var s in States.Where(x => x.Tripped)) Apply(s, s.TrippedAt ?? TimeSpan.Zero);
        }

        /// <summary>The names (IDs) of the objects that the tripped items are acting on.</summary>
        public IEnumerable<string> HeldObjects()
        {
            foreach (var s in States.Where(x => x.Tripped && !x.Bypassed))
                foreach (var e in s.Item.Effects)
                {
                    var obj = Resolve(e.ObjectID);
                    if (obj != null) yield return obj.Name;
                }
        }

        private void Apply(CauseAndEffectState s, TimeSpan now)
        {
            foreach (var e in s.Item.Effects)
            {
                try
                {
                    ApplyEffect(e);
                }
                catch (Exception ex)
                {
                    Raise(CauseAndEffectEventKind.EffectFailed, s, now, L10n.T("{0}: {1}", DescribeEffect(e), ex.Message));
                }
            }
        }

        private void ApplyEffect(IDynamicsEffect e)
        {
            var obj = Resolve(e.ObjectID);
            if (obj == null) return;
            switch (e.EffectType)
            {
                case DynEnums.DynamicsEffectType.CloseValve:
                case DynEnums.DynamicsEffectType.OpenValve:
                    {
                        var v = obj as Valve;
                        if (v == null) break;
                        var opening = e.EffectType == DynEnums.DynamicsEffectType.OpenValve ? 100.0 : 0.0;
                        v.StemLocked = true;
                        v.ForceOpening(opening);
                        v.SetDynamicProperty("Opening Setpoint", opening);
                        break;
                    }
                case DynEnums.DynamicsEffectType.StopPump:
                    {
                        if (obj is Pump p) p.SetDynamicProperty("Target Speed", 0.0);
                        break;
                    }
                case DynEnums.DynamicsEffectType.ControllerToManual:
                    {
                        var pid = obj as PIDController;
                        if (pid == null) break;
                        pid.ManualOverride = true;
                        var units = !string.IsNullOrEmpty(e.Units) ? e.Units : pid.ManipulatedObjectData?.Units ?? "";
                        pid.MVValue = string.IsNullOrEmpty(units) ? e.Value : Converter.ConvertToSI(units, e.Value);
                        break;
                    }
                default:
                    {
                        if (string.IsNullOrEmpty(e.PropertyID)) break;
                        var units = e.Units ?? "";
                        if (obj.GetProperties(PropertyType.ALL).Contains(e.PropertyID) || obj.IsDynamicProperty(e.PropertyID))
                        {
                            var value = Converter.ConvertForPropertyWrite(obj, e.PropertyID, units, e.Value);
                            obj.SetPropertyValue(e.PropertyID, value);
                        }
                        else
                        {
                            obj.AddDynamicProperty(e.PropertyID, string.IsNullOrEmpty(units) ? e.Value : Converter.ConvertToSI(units, e.Value));
                        }
                        break;
                    }
            }
        }

        private void Release(CauseAndEffectState s)
        {
            s.Tripped = false;
            s.TrippedAt = null;
            foreach (var e in s.Item.Effects)
            {
                if (e.EffectType != DynEnums.DynamicsEffectType.CloseValve && e.EffectType != DynEnums.DynamicsEffectType.OpenValve) continue;
                var v = Resolve(e.ObjectID) as Valve;
                if (v == null) continue;
                // Another tripped item may still hold the same valve.
                bool stillHeld;
                lock (_lock)
                    stillHeld = _states.Any(o => o != s && o.Tripped && o.Item.Effects.Any(x =>
                        (x.EffectType == DynEnums.DynamicsEffectType.CloseValve || x.EffectType == DynEnums.DynamicsEffectType.OpenValve)
                        && Resolve(x.ObjectID) == v));
                if (!stillHeld) v.StemLocked = false;
            }
        }

        /// <summary>
        /// Unlocks the valves that the tripped items hold, without changing their state; the next
        /// <see cref="Enforce"/> locks them again. The integrator calls it when a run stops, so that the valves
        /// can be moved by hand between runs.
        /// </summary>
        public void ReleaseValves()
        {
            foreach (var s in States.Where(x => x.Tripped))
                foreach (var e in s.Item.Effects)
                    if (e.EffectType == DynEnums.DynamicsEffectType.CloseValve || e.EffectType == DynEnums.DynamicsEffectType.OpenValve)
                        if (Resolve(e.ObjectID) is Valve v) v.StemLocked = false;
        }

        // ── commands ───────────────────────────────────────────────────────

        /// <summary>Resets a tripped item. Refused while its causes still hold, unless forced.</summary>
        public bool Reset(CauseAndEffectState s, bool force, string who, TimeSpan now)
        {
            if (s == null || !s.Tripped) return true;
            if (s.ConditionsMet && !force)
            {
                Raise(CauseAndEffectEventKind.ResetRefused, s, now, s.FirstOut);
                return false;
            }
            Release(s);
            s.ConditionSince = null;
            Raise(CauseAndEffectEventKind.Reset, s, now, (who ?? "") + (force ? " (forced)" : ""));
            return true;
        }

        public void SetBypass(CauseAndEffectState s, bool bypass, string who, TimeSpan now)
        {
            if (s == null || s.Bypassed == bypass) return;
            // A bypass stops new trips; a trip already in place stays until it is reset or clears.
            s.Bypassed = bypass;
            if (!bypass && !s.Tripped) s.FirstOut = "";
            Raise(bypass ? CauseAndEffectEventKind.BypassOn : CauseAndEffectEventKind.BypassOff, s, now, who ?? "");
        }

        private void Raise(CauseAndEffectEventKind kind, CauseAndEffectState s, TimeSpan now, string detail)
        {
            var h = Changed;
            if (h == null) return;
            try { h(new CauseAndEffectEvent { Kind = kind, State = s, Time = now, Detail = detail ?? "" }); }
            catch { /* a listener that fails is no reason to stop the logic */ }
        }

        // ── texts ──────────────────────────────────────────────────────────

        private string TagOf(string id)
        {
            var obj = Resolve(id);
            return obj?.GraphicObject?.Tag ?? id ?? "";
        }

        public string DescribeCause(IDynamicsCause c) => CauseAndEffectText.Cause(c, TagOf, id => Find(id)?.Item.Description ?? id);

        public string DescribeEffect(IDynamicsEffect e) => CauseAndEffectText.Effect(e, TagOf);

        // ── defaults ───────────────────────────────────────────────────────

        private ISimulationObject DefaultResolve(string idOrTag)
        {
            if (string.IsNullOrEmpty(idOrTag)) return null;
            ISimulationObject obj;
            if (_flowsheet.SimulationObjects.TryGetValue(idOrTag, out obj)) return obj;
            return _flowsheet.SimulationObjects.Values.FirstOrDefault(o => o.GraphicObject != null && o.GraphicObject.Tag == idOrTag);
        }

        private double DefaultRead(ISimulationObject obj, string property, string units)
        {
            return CauseAndEffectValues.Read(_flowsheet, obj, property, units);
        }
    }

    /// <summary>Reads the property of a cause in the units that the cause gives.</summary>
    public static class CauseAndEffectValues
    {
        /// <summary>The value of a property in <paramref name="units"/> (empty means SI); NaN when it can't be read.</summary>
        public static double Read(IFlowsheet fs, ISimulationObject obj, string property, string units)
        {
            if (obj == null) return double.NaN;
            try
            {
                var ind = obj as IIndicator;
                if (ind != null && (string.IsNullOrEmpty(property) || property == "Monitored Value"))
                {
                    ISimulationObject source;
                    if (!fs.SimulationObjects.TryGetValue(ind.SelectedObjectID ?? "", out source)) return double.NaN;
                    return FromSI(source.GetPropertyValue(ind.SelectedProperty), units);
                }
                if (string.IsNullOrEmpty(property)) return double.NaN;
                return FromSI(obj.GetPropertyValue(property), units);
            }
            catch
            {
                return double.NaN;
            }
        }

        private static double FromSI(object raw, string units)
        {
            if (raw == null) return double.NaN;
            double v;
            if (raw is bool b) v = b ? 1.0 : 0.0;
            else v = Convert.ToDouble(raw, CultureInfo.InvariantCulture);
            return string.IsNullOrEmpty(units) ? v : Converter.ConvertFromSI(units, v);
        }
    }
}
