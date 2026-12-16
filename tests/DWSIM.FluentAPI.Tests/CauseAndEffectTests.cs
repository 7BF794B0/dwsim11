using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using DWSIM.Automation.DynamicRunner;
using DWSIM.Automation.FluentAPI;
using DWSIM.DynamicsManager;
using DWSIM.Interfaces;
using DWSIM.Reports;
using DynEnums = DWSIM.Interfaces.Enums.Dynamics;

namespace DWSIM.FluentAPI.Tests
{
    /// <summary>
    /// The cause-and-effect matrix: the delay, the latch, the voting and the cascaded trips in a run, the effects
    /// on a valve, the files of the first matrices, and the workbook in both directions.
    /// </summary>
    internal static class CauseAndEffectTests
    {
        private const string MassFlow = "PROP_MS_2";
        private const string Temperature = "PROP_MS_0";

        public static void Run()
        {
            RunTrips();
            RunValveAndReset();
            RunLegacyFile();
            RunWorkbookRoundTrip();
            RunHandWrittenWorkbook();
        }

        private static Flowsheet NewFlowsheet(string name)
        {
            var fs = Flowsheet.Create(name)
                .WithCompound("Water")
                .WithPropertyPackage(PropertyPackages.SteamTables);
            fs.AddMaterialStream("feed").At(300.Kelvin(), 101325.0.Pascal()).WithMassFlow(10.0.KgPerSecond()).AsFlowSpec();
            fs.AddMaterialStream("other").At(300.Kelvin(), 101325.0.Pascal()).WithMassFlow(1.0.KgPerSecond()).AsFlowSpec();
            fs.AddIndicator("FI-01").Reads("feed", MassFlow, "kg/s").WithRange(0, 40).WithAlarms(high: 15, veryHigh: 20);
            fs.Solve();
            return fs;
        }

        /// <summary>The feed steps from 10 to 25 kg/s at 30 s and back at 70 s.</summary>
        private static void RunTrips()
        {
            var fs = NewFlowsheet("CauseAndEffectTrips");

            fs.Dynamics.DefineIntegrator("I").WithIntegrationStep(1.Seconds()).WithDuration(100.Seconds());
            fs.Dynamics.DefineEventSet("Upset")
                .AddStepChange("feed", MassFlow, 25.0, at: 30.Seconds(), units: "kg/s")
                .AddStepChange("feed", MassFlow, 10.0, at: 70.Seconds(), units: "kg/s");

            fs.Dynamics.DefineCauseAndEffectMatrix("ESD")
                .AddItem("delayed").WhenAlarm("FI-01", DynEnums.DynamicsAlarmType.HH).Delay(10).Then("other", Temperature, 350, "K").And()
                .AddItem("latched").When("feed", MassFlow, ">", 15, "kg/s").Latching().And()
                .AddItem("unlatched").When("feed", MassFlow, ">", 15, "kg/s").And()
                .AddItem("vote").When("feed", MassFlow, ">", 5, "kg/s").When("feed", MassFlow, ">", 15, "kg/s").When("feed", MassFlow, ">", 50, "kg/s").Voting(2).Latching().And()
                .AddItem("vote3").When("feed", MassFlow, ">", 5, "kg/s").When("feed", MassFlow, ">", 15, "kg/s").When("feed", MassFlow, ">", 50, "kg/s").Voting(3).Latching().And()
                .AddItem("cascade").WhenTripped("latched").Latching().And()
                .AddItem("disabled").When("feed", MassFlow, ">", 15, "kg/s").Enabled(false).And();

            fs.Dynamics.DefineSchedule("Run").WithIntegrator("I").WithEventSet("Upset").WithCauseAndEffectMatrix("ESD").MakeCurrent();

            var runner = new IntegratorRunner(fs.Inner);
            var result = runner.Run(new IntegratorRunOptions { Schedule = "Run", EnableHistorian = true });
            if (result.Exceptions.Count > 0) throw result.Exceptions[0];

            double TripTime(string item) => result.CauseAndEffectEvents
                .Where(e => e.Kind == CauseAndEffectEventKind.Tripped && e.State.Item.Description == item)
                .Select(e => e.Time.TotalSeconds).DefaultIfEmpty(-1).First();
            double ClearTime(string item) => result.CauseAndEffectEvents
                .Where(e => e.Kind == CauseAndEffectEventKind.Cleared && e.State.Item.Description == item)
                .Select(e => e.Time.TotalSeconds).DefaultIfEmpty(-1).First();
            bool Tripped(string item) => runner.CauseAndEffect.States.First(s => s.Item.Description == item).Tripped ? true : false;

            var latched = TripTime("latched");
            var other = fs.Inner.GetFlowsheetSimulationObject("other");
            var otherT = Convert.ToDouble(other.GetPropertyValue(Temperature));

            new ResultTable("Cause-and-effect matrix in a run")
                .Row("latched item trips after the step (s)", 31.0, latched, 0.033, "s")
                .Row("delayed item trips 10 s after its cause", latched + 10.0, TripTime("delayed"), 0.025, "s")
                .Row("unlatched item clears after the step back (s)", 71.0, ClearTime("unlatched"), 0.015, "s")
                .Row("latched item still tripped at the end (1 = yes)", 1, Tripped("latched") ? 1 : 0, 0.0)
                .Row("unlatched item tripped at the end (1 = yes)", 0, Tripped("unlatched") ? 1 : 0, 0.0)
                .Row("2oo3 vote trips with the step", latched, TripTime("vote"), 0.0, "s")
                .Row("3oo3 vote never trips (1 = tripped)", 0, Tripped("vote3") ? 1 : 0, 0.0)
                .Row("cascaded item trips with its source", latched, TripTime("cascade"), 0.0, "s")
                .Row("disabled item never trips (1 = tripped)", 0, Tripped("disabled") ? 1 : 0, 0.0)
                .Row("effect of the delayed item wrote the temperature", 350.0, otherT, 1e-6, "K")
                .PrintAndThrowIfFailed();
        }

        /// <summary>A valve closed by a trip is locked, a reset is refused while the cause holds, and frees it after.</summary>
        private static void RunValveAndReset()
        {
            var fs = Flowsheet.Create("CauseAndEffectValve").WithCompound("Water").WithPropertyPackage(PropertyPackages.SteamTables);
            fs.AddMaterialStream("in").At(300.Kelvin(), 500000.0.Pascal()).WithMassFlow(1.0.KgPerSecond()).AsFlowSpec();
            fs.Solve();
            // the engine acts on the valve object; the valve doesn't need to be connected for that
            fs.AddValve("XV-1").WithOpeningPercent(50.0);

            fs.Dynamics.DefineCauseAndEffectMatrix("M")
                .AddItem("close").When("in", MassFlow, ">", 0.5, "kg/s").Latching().CloseValve("XV-1").And();
            var item = fs.Dynamics.CauseAndEffectMatrix("M").Object.Items.Values.First();

            var engine = new CauseAndEffectEngine(fs.Inner);
            engine.Load(new[] { item });
            engine.Evaluate(TimeSpan.FromSeconds(1));
            var valve = (DWSIM.UnitOperations.UnitOperations.Valve)fs.Inner.GetFlowsheetSimulationObject("XV-1");
            var lockedOpening = valve.OpeningPct;
            valve.OpeningPct = 80;     // a locked stem ignores the operator
            var held = valve.OpeningPct;
            var refused = !engine.Reset(engine.States[0], false, "test", TimeSpan.FromSeconds(2));

            fs.Inner.GetFlowsheetSimulationObject("in").SetPropertyValue(MassFlow, 0.1);
            engine.Evaluate(TimeSpan.FromSeconds(3));
            var reset = engine.Reset(engine.States[0], false, "test", TimeSpan.FromSeconds(3));

            new ResultTable("Cause-and-effect effects on a valve")
                .Row("opening after the trip", 0.0, lockedOpening, 0.0, "%")
                .Row("opening after an attempt to move the stem", 0.0, held, 0.0, "%")
                .Row("reset refused while the cause holds (1 = yes)", 1, refused ? 1 : 0, 0.0)
                .Row("reset accepted after the cause cleared (1 = yes)", 1, reset ? 1 : 0, 0.0)
                .Row("stem locked after the reset (1 = yes)", 0, valve.StemLocked ? 1 : 0, 0.0)
                .PrintAndThrowIfFailed();
        }

        /// <summary>A file of the first matrices (one alarm, one property change) still loads, and is saved for both versions.</summary>
        private static void RunLegacyFile()
        {
            var old = new List<XElement>
            {
                new XElement("ID", "a1"), new XElement("Description", "old item"), new XElement("Enabled", "true"),
                new XElement("AssociatedIndicator", "GAUGE-ID"), new XElement("AssociatedIndicatorAlarm", "H"),
                new XElement("SimulationObjectID", "VALVE-ID"), new XElement("SimulationObjectProperty", "Opening Setpoint"),
                new XElement("SimulationObjectPropertyValue", "12.5"), new XElement("SimulationObjectPropertyUnits", "%"),
                new XElement("ScriptID", "")
            };
            var item = new CauseAndEffectItem();
            item.LoadData(old);

            var saved = item.SaveData();
            var again = new CauseAndEffectItem();
            again.LoadData(saved);
            var mirror = (string)saved.First(x => x.Name == "AssociatedIndicator");

            new ResultTable("Cause-and-effect files of the first matrices")
                .Row("causes read", 1, item.Causes.Count, 0.0)
                .Row("alarm read (H = 2)", 2, (int)item.Causes[0].AlarmType, 0.0)
                .Row("effects read", 1, item.Effects.Count, 0.0)
                .Row("value read", 12.5, item.Effects[0].Value, 0.0)
                .Row("not latching (1 = latching)", 0, item.Latching ? 1 : 0, 0.0)
                .Row("causes after a save and a load", 1, again.Causes.Count, 0.0)
                .Row("effects after a save and a load", 1, again.Effects.Count, 0.0)
                .Row("indicator written for older versions (1 = yes)", 1, mirror == "GAUGE-ID" ? 1 : 0, 0.0)
                .PrintAndThrowIfFailed();
        }

        private static void RunWorkbookRoundTrip()
        {
            var fs = NewFlowsheet("CauseAndEffectWorkbook");
            fs.Dynamics.DefineCauseAndEffectMatrix("ESD")
                .AddItem("high flow").WhenAlarm("FI-01", DynEnums.DynamicsAlarmType.HH).When("feed", MassFlow, ">=", 22, "kg/s").AnyCause().Delay(3).Latching()
                    .Notes("SIF-01").Then("other", Temperature, 320, "K").And()
                .AddItem("vote").When("feed", MassFlow, ">", 5, "kg/s").When("feed", MassFlow, ">", 15, "kg/s").When("feed", MassFlow, ">", 50, "kg/s").Voting(2)
                    .Then("other", Temperature, 320, "K").Then("other", MassFlow, 0.5, "kg/s").And()
                .AddItem("cascade").WhenTripped("vote").EmergencyButton().Then("other", MassFlow, 0.5, "kg/s").And();

            var path = Path.Combine(Path.GetTempPath(), "dwsim-ce-" + Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                fs.Dynamics.ExportCauseAndEffect(path);
                var read = CauseAndEffectWorkbook.Read(fs.Inner, path);
                if (read.HasErrors) throw new Exception("The exported workbook reads back with errors: " + read.Summary());
                var m = read.Matrices.Single();
                var a = m.Items.Values.First(i => i.Description == "high flow");
                var v = m.Items.Values.First(i => i.Description == "vote");
                var c = m.Items.Values.First(i => i.Description == "cascade");

                new ResultTable("Cause-and-effect workbook, written and read back")
                    .Row("items", 3, m.Items.Count, 0.0)
                    .Row("causes of the first item", 2, a.Causes.Count, 0.0)
                    .Row("logic of the first item (Any = 1)", 1, (int)a.Logic, 0.0)
                    .Row("delay of the first item", 3.0, a.DelaySeconds, 0.0, "s")
                    .Row("compare value of the first item", 22.0, a.Causes[1].Value, 0.0, "kg/s")
                    .Row("operator of the first item (>= = 1)", 1, (int)a.Causes[1].Operator, 0.0)
                    .Row("notes of the first item (1 = kept)", 1, a.Notes == "SIF-01" ? 1 : 0, 0.0)
                    .Row("votes of the second item", 2, v.RequiredCauses, 0.0)
                    .Row("effects of the second item", 2, v.Effects.Count, 0.0)
                    .Row("cascade points at the second item (1 = yes)", 1, c.Causes[0].ObjectID == v.ID ? 1 : 0, 0.0)
                    .Row("emergency button kept (1 = yes)", 1, c.EmergencyButton ? 1 : 0, 0.0)
                    .Row("latching kept on the second item (1 = latching)", 0, v.Latching ? 1 : 0, 0.0)
                    .PrintAndThrowIfFailed();

                // reading it into the flowsheet replaces the matrix and keeps the IDs of the items
                var before = fs.Dynamics.CauseAndEffectMatrix("ESD").Object.Items.Values.ToDictionary(i => i.Description, i => i.ID);
                var applied = fs.Dynamics.ImportCauseAndEffect(path);
                var after = fs.Dynamics.CauseAndEffectMatrix("ESD").Object.Items.Values.ToDictionary(i => i.Description, i => i.ID);
                if (!applied.Applied || fs.Inner.DynamicsManager.CauseAndEffectMatrixList.Count != 1 || before.Any(kv => after[kv.Key] != kv.Value))
                    throw new Exception("Importing the workbook back didn't replace the matrix in place with the same item IDs.");
            }
            finally
            {
                try { File.Delete(path); } catch { }
            }
        }

        /// <summary>A workbook written by hand, as a plant writes its matrix, with a mistake and then without it.</summary>
        private static void RunHandWrittenWorkbook()
        {
            var fs = NewFlowsheet("CauseAndEffectHandWritten");
            Sheet Make(bool withMistake)
            {
                var sh = new Sheet { Name = "Plant" };
                List<Cell> Row() => Enumerable.Range(0, 17).Select(_ => new Cell("")).ToList();
                sh.Header.AddRange(Row().Select(c => c.Text));
                sh.Header[0] = "Matrix"; sh.Header[1] = "Plant ESD";
                sh.Header[14] = "Set property"; sh.Header[15] = "Set property"; sh.Header[16] = withMistake ? "Close valve" : "";
                var r2 = Row(); r2[14] = "other"; r2[15] = "other"; r2[16] = withMistake ? "XV-404" : "";
                var r3 = Row(); r3[14] = Temperature; r3[15] = MassFlow;
                var r4 = Row(); r4[14] = "330"; r4[15] = "2";
                var r5 = Row(); r5[14] = "K"; r5[15] = "kg/s";
                var r6 = Row(); r6[0] = "Item"; r6[16] = "comments";
                var c1 = Row(); c1[0] = "S-1"; c1[2] = "1oo2"; c1[8] = "FI-01"; c1[13] = "HH"; c1[14] = "X"; c1[16] = withMistake ? "X" : "from HAZOP node 3";
                var c2 = Row(); c2[7] = "Compare"; c2[8] = "feed"; c2[9] = MassFlow; c2[10] = ">"; c2[11] = "15"; c2[12] = "kg/s"; c2[15] = "x";
                var c3 = Row(); c3[0] = "S-2"; c3[4] = "no"; c3[7] = "Item tripped"; c3[8] = "S-1"; c3[15] = "X";
                sh.Rows.AddRange(new[] { r2, r3, r4, r5, r6, c1, c2, c3 });
                return sh;
            }

            var path = Path.Combine(Path.GetTempPath(), "dwsim-ce-" + Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                XlsxWriter.Write(new List<Sheet> { Make(true) }, path);
                var bad = CauseAndEffectWorkbook.Import(fs.Inner, path);
                var badCell = bad.Issues.FirstOrDefault(i => i.IsError)?.Cell ?? "";

                XlsxWriter.Write(new List<Sheet> { Make(false) }, path);
                var good = CauseAndEffectWorkbook.Import(fs.Inner, path);
                var m = fs.Dynamics.CauseAndEffectMatrix("Plant ESD").Object;
                var s1 = m.Items.Values.First(i => i.Description == "S-1");
                var s2 = m.Items.Values.First(i => i.Description == "S-2");

                new ResultTable("Cause-and-effect workbook written by hand")
                    .Row("a wrong tag stops the import (1 = applied)", 0, bad.Applied ? 1 : 0, 0.0)
                    .Row("the error points at Q2 (1 = yes)", 1, badCell == "Q2" ? 1 : 0, 0.0)
                    .Row("the corrected workbook goes in (1 = applied)", 1, good.Applied ? 1 : 0, 0.0)
                    .Row("causes of S-1", 2, s1.Causes.Count, 0.0)
                    .Row("cause without a kind read as an alarm (0 = alarm)", 0, (int)s1.Causes[0].CauseType, 0.0)
                    .Row("1oo2 read as Any (1)", 1, (int)s1.Logic, 0.0)
                    .Row("effects of S-1 from two rows", 2, s1.Effects.Count, 0.0)
                    .Row("S-1 latching by default (1 = yes)", 1, s1.Latching ? 1 : 0, 0.0)
                    .Row("S-2 not latching (1 = latching)", 0, s2.Latching ? 1 : 0, 0.0)
                    .Row("S-2 waits for S-1 (1 = yes)", 1, s2.Causes[0].ObjectID == s1.ID ? 1 : 0, 0.0)
                    .PrintAndThrowIfFailed();
            }
            finally
            {
                try { File.Delete(path); } catch { }
            }
        }
    }
}
