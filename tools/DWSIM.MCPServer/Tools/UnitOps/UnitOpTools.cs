using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using DWSIM.Interfaces.Enums.GraphicObjects;
using DWSIM.Interfaces;
using DWSIM.Interfaces.Enums;
using DWSIM.Automation.FluentAPI;
using DWSIM.MCPServer.Sessions;
using FluentFlowsheet = DWSIM.Automation.FluentAPI.Flowsheet;
using Column = DWSIM.UnitOperations.UnitOperations.Column;
using DistillationColumn = DWSIM.UnitOperations.UnitOperations.DistillationColumn;
using AbsorptionColumn = DWSIM.UnitOperations.UnitOperations.AbsorptionColumn;
using StreamInformation = DWSIM.UnitOperations.UnitOperations.Auxiliary.SepOps.StreamInformation;

namespace DWSIM.MCPServer.Tools.UnitOps
{
    public class UnitOpTools
    {
        private readonly SessionManager _sessions;

        private static readonly Dictionary<string, Action<FluentFlowsheet, string>> UnitOpFactory =
            new Dictionary<string, Action<FluentFlowsheet, string>>(StringComparer.OrdinalIgnoreCase)
            {
                ["Mixer"] = (fs, tag) => fs.AddMixer(tag),
                ["Splitter"] = (fs, tag) => fs.AddSplitter(tag),
                ["Heater"] = (fs, tag) => fs.AddHeater(tag),
                ["Cooler"] = (fs, tag) => fs.AddCooler(tag),
                ["Pump"] = (fs, tag) => fs.AddPump(tag),
                ["Compressor"] = (fs, tag) => fs.AddCompressor(tag),
                ["Expander"] = (fs, tag) => fs.AddExpander(tag),
                ["Valve"] = (fs, tag) => fs.AddValve(tag),
                ["Pipe"] = (fs, tag) => fs.AddPipe(tag),
                ["HeatExchanger"] = (fs, tag) => fs.AddHeatExchanger(tag),
                ["ComponentSeparator"] = (fs, tag) => fs.AddComponentSeparator(tag),
                ["Tank"] = (fs, tag) => fs.AddTank(tag),
                ["Vessel"] = (fs, tag) => fs.AddSeparator(tag),
                ["OrificePlate"] = (fs, tag) => fs.AddOrificePlate(tag),
                ["Filter"] = (fs, tag) => fs.AddFilter(tag),
                ["SolidsSeparator"] = (fs, tag) => fs.AddSolidsSeparator(tag),
                ["ShortcutColumn"] = (fs, tag) => fs.AddShortcutColumn(tag),
                ["DistillationColumn"] = (fs, tag) => fs.AddDistillationColumn(tag),
                ["AbsorptionColumn"] = (fs, tag) => fs.AddAbsorptionColumn(tag),
                ["ConversionReactor"] = (fs, tag) => fs.AddConversionReactor(tag),
                ["EquilibriumReactor"] = (fs, tag) => fs.AddEquilibriumReactor(tag),
                ["GibbsReactor"] = (fs, tag) => fs.AddGibbsReactor(tag),
                ["CSTR"] = (fs, tag) => fs.AddCSTR(tag),
                ["PFR"] = (fs, tag) => fs.AddPFR(tag),
                ["WindTurbine"] = (fs, tag) => fs.AddWindTurbine(tag),
                ["HydroelectricTurbine"] = (fs, tag) => fs.AddHydroelectricTurbine(tag),
                ["SolarPanel"] = (fs, tag) => fs.AddSolarPanel(tag),
                ["WaterElectrolyzer"] = (fs, tag) => fs.AddWaterElectrolyzer(tag),
                ["PEMFuelCell"] = (fs, tag) => fs.AddPEMFuelCell(tag),
                ["ReaktoroGibbsReactor"] = (fs, tag) => fs.AddReaktoroGibbsReactor(tag),
                ["BioReactor"] = (fs, tag) => fs.AddBioReactor(tag),
                ["AnaerobicDigester"] = (fs, tag) => fs.AddAnaerobicDigester(tag),
                ["CFBFastPyrolysis"] = (fs, tag) => fs.AddCFBFastPyrolysisReactor(tag),
                ["Pretreatment"] = (fs, tag) => fs.AddPretreatmentReactor(tag),
                ["BiogasUpgrader"] = (fs, tag) => fs.AddBiogasUpgrader(tag),
                ["CellLysis"] = (fs, tag) => fs.AddCellLysis(tag),
                ["Centrifuge"] = (fs, tag) => fs.AddCentrifuge(tag),
                ["Chromatography"] = (fs, tag) => fs.AddChromatographyColumn(tag),
                ["CrossflowUF"] = (fs, tag) => fs.AddCrossflowUF(tag),
                ["Crystallizer"] = (fs, tag) => fs.AddCrystallizer(tag),
                ["Recycle"] = (fs, tag) => fs.AddUnitOperation(ObjectType.OT_Recycle, tag),
                ["EnergyRecycle"] = (fs, tag) => fs.AddUnitOperation(ObjectType.OT_EnergyRecycle, tag),
                ["Spec"] = (fs, tag) => fs.AddUnitOperation(ObjectType.OT_Spec, tag),
                ["Adjust"] = (fs, tag) => fs.AddUnitOperation(ObjectType.OT_Adjust, tag),
            };

        public UnitOpTools(SessionManager sessions) { _sessions = sessions; }

        [McpTool("dwsim_unitop_add", "Add a unit operation to the flowsheet. Type can be: Mixer, Splitter, Heater, Cooler, Pump, Compressor, Expander, Valve, Pipe, HeatExchanger, ComponentSeparator, Tank, Vessel, OrificePlate, Filter, SolidsSeparator, ShortcutColumn, DistillationColumn, AbsorptionColumn, ConversionReactor, EquilibriumReactor, GibbsReactor, CSTR, PFR, WindTurbine, HydroelectricTurbine, SolarPanel, WaterElectrolyzer, PEMFuelCell, ReaktoroGibbsReactor, BioReactor, AnaerobicDigester, CFBFastPyrolysis, Pretreatment, BiogasUpgrader, CellLysis, Centrifuge, Chromatography, CrossflowUF, Crystallizer, and the logical blocks Recycle, EnergyRecycle, Spec and Adjust. A flowsheet with a loop needs a Recycle on one of its streams to tear it.")]
        public JObject Add(
            [McpParam("Flowsheet handle")] string flowsheet_id,
            [McpParam("Unit operation type name")] string type,
            [McpParam("Tag/name for the unit operation")] string name)
        {
            var fs = _sessions.GetFlowsheet(flowsheet_id);
            if (!UnitOpFactory.TryGetValue(type, out var factory))
                throw new ArgumentException($"Unknown unit operation type: {type}. Use dwsim.unitop.list_types to see available types.");

            factory(fs, name);
            return new JObject { ["unitop"] = name, ["type"] = type };
        }

        [McpTool("dwsim_unitop_add_external", "Add an external unit operation by its display name (for Plus/extension unit operations).")]
        public JObject AddExternal(
            [McpParam("Flowsheet handle")] string flowsheet_id,
            [McpParam("Display name of the external unit operation")] string display_name,
            [McpParam("Tag/name for the unit operation")] string name)
        {
            var fs = _sessions.GetFlowsheet(flowsheet_id);
            fs.AddExternalUnitOperation(display_name, name);
            return new JObject { ["unitop"] = name, ["type"] = display_name };
        }

        [McpTool("dwsim_unitop_connect",
            "Connect streams to a unit operation's ports. Specify feed and/or product material and energy streams by name. " +
            "Material ports are the unit's inlet/outlet connector indices. Energy ports count the unit's energy connectors " +
            "only, so a Heater's energy feed and a Cooler's energy product are both port 0. A connection that does not " +
            "attach is an error that lists the unit's ports.")]
        public JObject Connect(
            [McpParam("Flowsheet handle")] string flowsheet_id,
            [McpParam("Unit operation tag/name")] string unitop,
            [McpParam("Feed material stream tag", Required = false)] string feed_stream = null,
            [McpParam("Inlet connector index of the feed (default 0)", Required = false)] int feed_port = 0,
            [McpParam("Product material stream tag", Required = false)] string product_stream = null,
            [McpParam("Outlet connector index of the product (default 0)", Required = false)] int product_port = 0,
            [McpParam("Energy feed stream tag", Required = false)] string energy_feed = null,
            [McpParam("Index among the unit's energy inlets (default 0, the first: a Heater's, a Pump's)", Required = false)] int energy_feed_port = 0,
            [McpParam("Energy product stream tag", Required = false)] string energy_product = null,
            [McpParam("Index among the unit's energy outlets (default 0, the first: a Cooler's, an Expander's)", Required = false)] int energy_product_port = 0)
        {
            var fs = _sessions.GetFlowsheet(flowsheet_id);
            var uo = FindByTag(fs, unitop, "unit operation");

            var connections = new JArray();

            if (!string.IsNullOrEmpty(feed_stream))
            {
                var stream = FindByTag(fs, feed_stream, "stream");
                Attach(uo, unitop, stream, true, $"{feed_stream} at inlet port {feed_port}", () => uo.ConnectFeedMaterialStream(stream, feed_port));
                connections.Add($"feed:{feed_stream}->port{feed_port}");
            }

            if (!string.IsNullOrEmpty(product_stream))
            {
                var stream = FindByTag(fs, product_stream, "stream");
                Attach(uo, unitop, stream, false, $"{product_stream} at outlet port {product_port}", () => uo.ConnectProductMaterialStream(stream, product_port));
                connections.Add($"product:{product_stream}->port{product_port}");
            }

            if (!string.IsNullOrEmpty(energy_feed))
            {
                var stream = FindByTag(fs, energy_feed, "stream");
                int raw = EnergyPort(uo, unitop, true, energy_feed_port);
                Attach(uo, unitop, stream, true, $"{energy_feed} at energy inlet {energy_feed_port}", () => uo.ConnectFeedEnergyStream(stream, raw));
                connections.Add($"energy_feed:{energy_feed}->port{energy_feed_port}");
            }

            if (!string.IsNullOrEmpty(energy_product))
            {
                var stream = FindByTag(fs, energy_product, "stream");
                int raw = EnergyPort(uo, unitop, false, energy_product_port);
                Attach(uo, unitop, stream, false, $"{energy_product} at energy outlet {energy_product_port}", () => uo.ConnectProductEnergyStream(stream, raw));
                connections.Add($"energy_product:{energy_product}->port{energy_product_port}");
            }

            return new JObject { ["unitop"] = unitop, ["connections"] = connections };
        }

        private static DWSIM.Interfaces.ISimulationObject FindByTag(FluentFlowsheet fs, string tag, string what)
        {
            foreach (DWSIM.Interfaces.ISimulationObject o in fs.Inner.SimulationObjects.Values)
                if (o.GraphicObject?.Tag == tag) return o;
            throw new ArgumentException($"There isn't any {what} with tag '{tag}'.");
        }

        private static ArgumentException PortError(DWSIM.Interfaces.ISimulationObject uo, string unitop, string why) =>
            new ArgumentException($"{unitop} {why}. Its ports: " + string.Join("; ", uo.GetConnectionPortsList()));

        /// <summary>
        /// The connector index of a unit's energy port: the port-th of its energy connectors on that side (a unit whose
        /// energy connector is its own, as a Cooler's, has that one only), or the connector index of an energy connector
        /// itself, as callers passed it before.
        /// </summary>
        private static int EnergyPort(DWSIM.Interfaces.ISimulationObject uo, string unitop, bool inlet, int port)
        {
            var g = uo.GraphicObject;
            string side = inlet ? "inlet" : "outlet", param = inlet ? "energy_feed_port" : "energy_product_port";
            if (!inlet && g.EnergyConnector != null && g.EnergyConnector.Active)
            {
                if (port == 0) return 0;
                throw PortError(uo, unitop, $"has one energy outlet: {param} is 0");
            }
            var cons = inlet ? g.InputConnectors : g.OutputConnectors;
            var energy = new List<int>();
            for (int i = 0; i < cons.Count; i++)
                if (cons[i].IsEnergyConnector || cons[i].Type == DWSIM.Interfaces.Enums.GraphicObjects.ConType.ConEn) energy.Add(i);
            if (port >= 0 && port < energy.Count) return energy[port];
            if (energy.Contains(port)) return port;
            throw PortError(uo, unitop, energy.Count == 0 ? $"doesn't have an energy {side}"
                                                          : $"has {energy.Count} energy {side}(s): {param} 0 to {energy.Count - 1}");
        }

        /// <summary>Makes the connection and checks that the stream is attached to the unit; an error lists the unit's ports otherwise.</summary>
        private static void Attach(DWSIM.Interfaces.ISimulationObject uo, string unitop, DWSIM.Interfaces.ISimulationObject stream,
                                   bool intoUnit, string what, Action connect)
        {
            try { connect(); }
            catch (Exception ex) { throw PortError(uo, unitop, $"cannot take {what} ({ex.Message})"); }
            var c = intoUnit ? stream.GraphicObject.OutputConnectors[0] : stream.GraphicObject.InputConnectors[0];
            var other = c.IsAttached ? (intoUnit ? c.AttachedConnector?.AttachedTo : c.AttachedConnector?.AttachedFrom) : null;
            if (other == null || other.Name != uo.GraphicObject.Name)
                throw PortError(uo, unitop, $"did not take {what}");
        }

        [McpTool("dwsim_unitop_set",
            "Configure a unit operation: outlet pressure, outlet temperature, efficiency, calculation " +
            "mode, and anything else the model exposes. Names are matched against the property system, " +
            "the dynamic properties and the model's own properties, so both 'PROP_CO_1' and " +
            "'OutletPressure' work; an enum is given by name. A name that doesn't match anything comes back " +
            "with the ones that would have. Call dwsim_unitop_get_results to see what a unit reports.")]
        public JObject Set(
            [McpParam("Flowsheet handle")] string flowsheet_id,
            [McpParam("Unit operation tag")] string name,
            [McpParam("Properties to set, as {name: value}. Values are in the flowsheet unit system.", JsonType = "object")]
            JObject properties)
        {
            var fs = _sessions.GetFlowsheet(flowsheet_id);

            var obj = fs.Inner.SimulationObjects.Values.FirstOrDefault(
                o => o.GraphicObject != null && (o.GraphicObject.Tag == name || o.Name == name));

            if (obj == null)
                throw new ArgumentException($"There isn't a unit operation with tag or id '{name}'.");

            var values = AsValues(properties).ToList();
            var applied = new List<string>();

            // A column's stage count is not a plain number: the stages, their estimates and the feeds that point
            // at them have to follow it. Setting the property alone leaves the old stage list in place, so the
            // count and the stages disagree and a feed can't be put on the new stages.
            if (obj is Column column)
            {
                var stageCount = values.FirstOrDefault(v => IsStageCountName(v.Key));
                if (stageCount.Key != null)
                {
                    column.SetNumberOfStages(Convert.ToInt32(stageCount.Value));
                    applied.Add($"{stageCount.Key} = {column.Stages.Count}");
                    values.RemoveAll(v => IsStageCountName(v.Key));
                }
            }

            applied.AddRange(PropertySetter.Apply(obj, values,
                                                  fs.Inner.FlowsheetOptions.SelectedUnitSystem));

            return new JObject
            {
                ["unitop"] = name,
                ["applied"] = new JArray(applied)
            };
        }

        [McpTool("dwsim_unitop_get_results", "Get calculated results for a unit operation.")]
        public JObject GetResults(
            [McpParam("Flowsheet handle")] string flowsheet_id,
            [McpParam("Unit operation tag/name")] string name)
        {
            var fs = _sessions.GetFlowsheet(flowsheet_id);
            var obj = fs.Inner.SimulationObjects.Values
                .First(o => o.GraphicObject?.Tag == name);

            var result = new JObject
            {
                ["name"] = name,
                ["type"] = obj.GraphicObject?.ObjectType.ToString(),
                ["calculated"] = obj.Calculated,
                ["error"] = obj.ErrorMessage ?? ""
            };

            var props = new JObject();

            // The key properties are what a unit chooses to report, when it reports any. Most
            // report none, so fall back to its calculated properties, named as the property
            // grid names them - a duty nobody can read is a duty nobody can check.
            if (obj is DWSIM.Interfaces.IUnitOperation uo)
            {
                try
                {
                    foreach (var propName in uo.GetKeyPropertyNames())
                    {
                        try
                        {
                            props[propName] = new JObject
                            {
                                ["value"] = uo.GetKeyPropertyValue(propName),
                                ["units"] = uo.GetKeyPropertyUnits(propName)
                            };
                        }
                        catch { }
                    }
                }
                catch { }
            }

            if (props.Count == 0)
            {
                var units = fs.Inner.FlowsheetOptions.SelectedUnitSystem;

                // GetProperties reports the dynamic-mode settings alongside the real ones, and
                // there are enough of them - hold-up volume, flow conductance - to crowd the duty
                // out of the list. The extra-property bag is the authority on which is which.
                var dynamicNames = new HashSet<string>(
                    ((IDictionary<string, object>)obj.ExtraPropertiesDescriptions).Keys,
                    StringComparer.Ordinal);

                foreach (var entry in PropertyCatalog.For(obj, units, PropertyType.RO))
                {
                    if (entry.Value == null) continue;
                    if (dynamicNames.Contains(entry.Id)) continue;
                    // a conversion of a compound the feed does not carry comes out infinite
                    if (entry.Value is double d && (double.IsNaN(d) || double.IsInfinity(d))) continue;

                    // a PROP_ code means nothing to a reader, a named property already reads well
                    var label = !entry.Id.StartsWith("PROP_", StringComparison.Ordinal) || string.IsNullOrEmpty(entry.Description)
                        ? entry.Id : entry.Description;
                    props[label] = new JObject { ["value"] = entry.Value.ToString(), ["units"] = entry.Units };
                }
            }

            result["properties"] = props;

            // Which specifications the unit actually reads depends on its calculation mode, and
            // there is no way to guess the names. Listing them here is what stops a caller from
            // setting a target the unit will ignore.
            var modes = PropertySetter.CalculationModes(obj);
            if (modes.Count > 0)
            {
                result["calculation_modes"] = new JArray(modes.Keys);
                result["calculation_mode"] = modes
                    .Where(m => m.Value == CurrentMode(obj))
                    .Select(m => m.Key)
                    .FirstOrDefault() ?? "";
            }

            return result;
        }

        /// <summary>The JSON object as plain values, for the engine to apply.</summary>
        private static IEnumerable<KeyValuePair<string, object>> AsValues(JObject properties)
        {
            if (properties == null) yield break;

            foreach (var entry in properties)
            {
                var token = entry.Value;
                object value;

                switch (token.Type)
                {
                    case JTokenType.Boolean: value = token.Value<bool>(); break;
                    case JTokenType.Integer: value = token.Value<long>(); break;
                    case JTokenType.Float: value = token.Value<double>(); break;
                    default: value = token.ToString(); break;
                }

                yield return new KeyValuePair<string, object>(entry.Key, value);
            }
        }

        /// <summary>The unit's current calculation mode as an id, or -1 when it has none.</summary>
        private static int CurrentMode(ISimulationObject obj)
        {
            var property = obj.GetType().GetProperty("CalcMode");
            if (property == null) return -1;

            try { return Convert.ToInt32(property.GetValue(obj)); }
            catch (Exception) { return -1; }
        }

        private static bool IsStageCountName(string name) =>
            string.Equals(name, "NumberOfStages", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(name, "Number of Stages", StringComparison.OrdinalIgnoreCase);

        [McpTool("dwsim_column_connect",
            "Connect a stream to a column (DistillationColumn or AbsorptionColumn) and tell the column which stage it " +
            "belongs to. A column solves only the streams in its own stream list, so a stream joined with " +
            "dwsim_unitop_connect alone is drawn but not used; this tool adds it to that list, or moves it to " +
            "another stage if it is there already. Roles: feed (needs stage), top_product (absorber overhead), " +
            "vapor_product and distillate (distillation column top), bottoms, condenser_duty and reboiler_duty " +
            "(energy streams). Stages are named as the editor names them: Stage1 is the top stage (the condenser, " +
            "when there is one) and StageN the bottom one; '5' and 'Stage5' are the same stage.")]
        public JObject ColumnConnect(
            [McpParam("Flowsheet handle")] string flowsheet_id,
            [McpParam("Column tag")] string column,
            [McpParam("Stream tag")] string stream,
            [McpParam("feed, top_product, vapor_product, distillate, bottoms, condenser_duty or reboiler_duty")] string role,
            [McpParam("Stage of a feed, as 'Stage5' or 5 (Stage1 is the top). Products and duties go to the top or the bottom stage by themselves.", Required = false)] string stage = null,
            [McpParam("For a feed: 'above' (default) or 'below' the stage", Required = false)] string position = null)
        {
            var fs = _sessions.GetFlowsheet(flowsheet_id);
            var col = FindByTag(fs, column, "unit operation") as Column
                      ?? throw new ArgumentException($"'{column}' isn't a column. This tool takes a DistillationColumn or an AbsorptionColumn.");
            var s = FindByTag(fs, stream, "stream");
            var key = (role ?? "").Trim().ToLowerInvariant();

            bool energy = key == "condenser_duty" || key == "reboiler_duty";
            bool intoColumn = key == "feed" || key == "reboiler_duty";
            StreamInformation.Behavior behavior;
            int stageIndex;

            switch (key)
            {
                case "feed":
                    if (string.IsNullOrWhiteSpace(stage))
                        throw new ArgumentException($"A feed needs a stage: Stage1 (top) to Stage{col.Stages.Count} (bottom).");
                    behavior = StreamInformation.Behavior.Feed;
                    stageIndex = StageIndex(col, stage);
                    break;
                case "top_product":
                case "vapor_product":
                    if (key == "top_product" && col is DistillationColumn)
                        throw new ArgumentException("A distillation column's top product is a 'distillate' (liquid) or a 'vapor_product'.");
                    if (key == "vapor_product" && !(col is DistillationColumn))
                        throw new ArgumentException("An absorption column's overhead is its 'top_product'.");
                    behavior = StreamInformation.Behavior.OverheadVapor;
                    stageIndex = 0;
                    break;
                case "distillate":
                    if (!(col is DistillationColumn))
                        throw new ArgumentException("Only a distillation column has a distillate; an absorption column's overhead is its 'top_product'.");
                    behavior = StreamInformation.Behavior.Distillate;
                    stageIndex = 0;
                    break;
                case "condenser_duty":
                    behavior = StreamInformation.Behavior.Distillate;
                    stageIndex = 0;
                    break;
                case "bottoms":
                case "reboiler_duty":
                    behavior = StreamInformation.Behavior.BottomsLiquid;
                    stageIndex = col.Stages.Count - 1;
                    break;
                default:
                    throw new ArgumentException($"'{role}' isn't a column role. Use feed, top_product, vapor_product, distillate, bottoms, condenser_duty or reboiler_duty.");
            }

            bool isEnergyStream = s.GraphicObject.ObjectType == ObjectType.EnergyStream;
            if (energy != isEnergyStream)
                throw new ArgumentException(energy
                    ? $"{stream} is a material stream; a {key} is an energy stream."
                    : $"{stream} is an energy stream; a {key} is a material stream.");

            var where = StreamInformation.Position.Above;
            if (!string.IsNullOrWhiteSpace(position))
            {
                if (string.Equals(position.Trim(), "below", StringComparison.OrdinalIgnoreCase)) where = StreamInformation.Position.Below;
                else if (!string.Equals(position.Trim(), "above", StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException($"'{position}' isn't a position: use 'above' or 'below'.");
            }

            var list = energy ? col.EnergyStreams : col.MaterialStreams;
            var info = list.Values.FirstOrDefault(i => i.StreamID == s.Name);

            // a stream drawn into the column can't become one of its products, nor the other way round
            if (info != null && IsAttachedTo(s, col, !intoColumn))
                throw new ArgumentException($"{stream} is connected to {column} as {info.StreamBehavior} " +
                                            $"{(intoColumn ? "(a stream leaving the column)" : "(a stream entering the column)")}, " +
                                            $"so it can't be its {key}. Use another stream for the {key}.");

            if (info == null)
            {
                var other = AttachedElsewhere(s, col, intoColumn);
                if (other != null)
                    throw new ArgumentException($"{stream} is already connected to {other}, so it can't also be {column}'s {key}.");

                if (IsAttachedTo(s, col, intoColumn))
                {
                    // drawn already (by dwsim_unitop_connect): the column only lacks the entry in its stream list
                    info = new StreamInformation { ID = s.Name, StreamID = s.Name };
                    list.Add(info.ID, info);
                }
                else
                {
                    ConnectThroughEngine(col, s, key, stageIndex);
                    info = list.Values.FirstOrDefault(i => i.StreamID == s.Name)
                           ?? throw new InvalidOperationException($"{column} took {stream} but didn't list it among its streams.");
                }
            }

            info.StreamType = energy ? StreamInformation.Type.Energy : StreamInformation.Type.Material;
            info.StreamBehavior = behavior;
            info.AssociatedStage = col.Stages[stageIndex].ID;
            if (key == "feed") info.StreamPosition = where;

            return new JObject
            {
                ["column"] = column,
                ["connected"] = $"{stream} as {key} on {col.Stages[stageIndex].Name}",
                ["streams"] = ColumnStreamList(fs, col)
            };
        }

        /// <summary>The zero-based index of a stage given as the editor names it ("Stage5") or by its number (5).</summary>
        private static int StageIndex(Column col, string stage)
        {
            var text = stage.Trim();
            if (int.TryParse(text, out int number))
            {
                if (number < 1 || number > col.Stages.Count)
                    throw new ArgumentException($"The column has stages 1 to {col.Stages.Count}; {number} isn't one of them.");
                return number - 1;
            }
            return col.StageIndexOf(text);
        }

        /// <summary>Whether the stream is already drawn into (or out of) the column.</summary>
        private static bool IsAttachedTo(ISimulationObject stream, Column col, bool intoColumn)
        {
            var g = stream.GraphicObject;
            var c = intoColumn ? g.OutputConnectors[0] : g.InputConnectors[0];
            if (!c.IsAttached) return false;
            var other = intoColumn ? c.AttachedConnector?.AttachedTo : c.AttachedConnector?.AttachedFrom;
            return other != null && other.Name == col.GraphicObject.Name;
        }

        /// <summary>The tag of the unit the stream is already drawn into (or out of), when that isn't the column; null otherwise.</summary>
        private static string AttachedElsewhere(ISimulationObject stream, Column col, bool intoColumn)
        {
            var g = stream.GraphicObject;
            var c = intoColumn ? g.OutputConnectors[0] : g.InputConnectors[0];
            if (!c.IsAttached) return null;
            var other = intoColumn ? c.AttachedConnector?.AttachedTo : c.AttachedConnector?.AttachedFrom;
            return other != null && other.Name != col.GraphicObject.Name ? other.Tag : null;
        }

        /// <summary>Connects a stream that isn't drawn yet through the column's own methods, which draw it and list it.</summary>
        private static void ConnectThroughEngine(Column col, ISimulationObject s, string key, int stageIndex)
        {
            if (col is DistillationColumn dc)
            {
                switch (key)
                {
                    case "feed": dc.ConnectFeed(s, stageIndex); return;
                    case "vapor_product": dc.ConnectVaporProduct(s); return;
                    case "distillate": dc.ConnectDistillate(s); return;
                    case "bottoms": dc.ConnectBottoms(s); return;
                    case "condenser_duty": dc.ConnectCondenserDuty(s); return;
                    case "reboiler_duty": dc.ConnectReboilerDuty(s); return;
                }
            }
            else if (col is AbsorptionColumn ac)
            {
                switch (key)
                {
                    case "feed": ac.ConnectFeed(s, stageIndex); return;
                    case "top_product": ac.ConnectTopProduct(s); return;
                    case "bottoms": ac.ConnectBottoms(s); return;
                }
            }
            throw new ArgumentException($"{col.GraphicObject.Tag} doesn't take a stream as {key}.");
        }

        /// <summary>The column's stream list as the editor shows it: stream, role and stage.</summary>
        private static JArray ColumnStreamList(FluentFlowsheet fs, Column col)
        {
            var arr = new JArray();
            foreach (var info in col.MaterialStreams.Values.Concat(col.EnergyStreams.Values))
            {
                var stg = col.Stages.FirstOrDefault(st => st.ID == info.AssociatedStage);
                fs.Inner.SimulationObjects.TryGetValue(info.StreamID, out var so);
                arr.Add(new JObject
                {
                    ["stream"] = so?.GraphicObject?.Tag ?? info.StreamID,
                    ["role"] = info.StreamBehavior.ToString(),
                    ["type"] = info.StreamType.ToString(),
                    ["stage"] = stg?.Name ?? "(none)",
                    ["position"] = info.StreamPosition.ToString()
                });
            }
            return arr;
        }

        [McpTool("dwsim_unitop_list_types", "List all available unit operation types that can be used with dwsim_unitop_add.")]
        public JObject ListTypes()
        {
            var arr = new JArray();
            foreach (var key in UnitOpFactory.Keys.OrderBy(k => k))
                arr.Add(key);
            return new JObject { ["types"] = arr, ["count"] = arr.Count };
        }
    }
}
