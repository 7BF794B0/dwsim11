//    The Master Property Table keeps a stream's column when the stream is renamed.
//
//    This file is part of DWSIM.
//
//    DWSIM is free software: you can redistribute it and/or modify
//    it under the terms of the GNU General Public License as published by
//    the Free Software Foundation, either version 3 of the License, or
//    (at your option) any later version.
//
//    DWSIM is distributed in the hope that it will be useful,
//    but WITHOUT ANY WARRANTY; without even the implied warranty of
//    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
//    GNU General Public License for more details.
//
//    You should have received a copy of the GNU General Public License
//    along with DWSIM.  If not, see <http://www.gnu.org/licenses/>.

using System;
using System.IO;
using System.Linq;
using DWSIM.Automation.FluentAPI;
using DWSIM.Drawing.SkiaSharp.GraphicObjects.Tables;
using DWSIM.Interfaces.Enums.GraphicObjects;
using NUnit.Framework;
using FluentFlowsheet = DWSIM.Automation.FluentAPI.Flowsheet;

namespace DWSIM.Engine.SmokeTests
{
    /// <summary>
    /// A Master Property Table sorted by the user's own column order (SortBy "Custom") must keep its
    /// columns in sync with the objects it lists. A stream added to the table later goes to the end;
    /// a renamed stream keeps the place the user gave it (the table stores objects by tag, so the
    /// old tag disappears and the new one used to be appended as a newcomer, ticking an unticked
    /// stream back on); a duplicate tag folds into the existing column; and the order is saved with
    /// the flowsheet, so it must survive a round trip.
    /// </summary>
    [TestFixture]
    public class MasterTableOrderTests
    {
        [OneTimeSetUp]
        public void Setup()
        {
            DWSIM.GlobalSettings.Settings.AutomationMode = true;
            DWSIM.GlobalSettings.Settings.InspectorEnabled = false;
            DWSIM.GlobalSettings.Settings.CultureInfo = "en";
        }

        private static FluentFlowsheet BuildFlowsheet(string name)
        {
            var fs = FluentFlowsheet.Create(name).WithCompound("Water")
                         .WithPropertyPackage(PropertyPackages.SteamTables);
            fs.AddMaterialStream("FEED").PositionAt(50, 100);
            fs.AddMaterialStream("PERMEATE").PositionAt(250, 100);
            fs.AddMaterialStream("BLOWDOWN").PositionAt(450, 100);
            return fs;
        }

        private static MasterTableGraphic BuildTable(FluentFlowsheet fs)
        {
            var table = fs.AddMasterTable("MPT", 40, 800)
                          .OfFamily(ObjectType.MaterialStream)
                          .Including("BLOWDOWN", "FEED", "PERMEATE")
                          .WithProperties("PROP_MS_0", "PROP_MS_2")
                          .SortBy("Custom")
                          .Object;

            // the order the user set: the feed in the middle, not last
            table.SortedList.Clear();
            table.SortedList.AddRange(new[] { "BLOWDOWN", "FEED", "PERMEATE" });

            // a first pass populates the tag -> internal name map the table uses to follow renames
            table.Update();

            return table;
        }

        private static void Rename(FluentFlowsheet fs, string from, string to)
        {
            var obj = fs.Inner.SimulationObjects.Values.Single(o => o.GraphicObject.Tag == from);
            obj.GraphicObject.Tag = to;
        }

        [Test]
        public void RenamingAStreamKeepsItsColumnWhereTheUserPutIt()
        {
            var fs = BuildFlowsheet("MasterTableOrder");
            var table = BuildTable(fs);
            Assert.That(table.SortedList, Is.EqualTo(new[] { "BLOWDOWN", "FEED", "PERMEATE" }), "custom order before the rename");

            Rename(fs, "FEED", "FEED-1");
            table.Update();

            Assert.That(table.SortedList, Is.EqualTo(new[] { "BLOWDOWN", "FEED-1", "PERMEATE" }),
                "a renamed stream must keep its column instead of moving to the last position");

            // and again: the second rename must not move it either
            Rename(fs, "FEED-1", "FEED-2");
            table.Update();

            Assert.That(table.SortedList, Is.EqualTo(new[] { "BLOWDOWN", "FEED-2", "PERMEATE" }),
                "a second rename must keep the column too");
            Assert.That(table.ObjectList.Keys, Does.Not.Contain("FEED"));
            Assert.That(table.ObjectList.Keys, Does.Not.Contain("FEED-1"));
        }

        [Test]
        public void RenamingAnUntickedStreamDoesNotPutItBackInTheTable()
        {
            var fs = BuildFlowsheet("MasterTableOrderUnticked");
            var table = BuildTable(fs);
            table.ObjectList["BLOWDOWN"] = false;
            table.Update();

            Assert.That(table.SortedList, Is.EqualTo(new[] { "FEED", "PERMEATE" }), "only the ticked streams are listed");

            Rename(fs, "BLOWDOWN", "BLOWDOWN-1");
            table.Update();

            Assert.That(table.ObjectList["BLOWDOWN-1"], Is.False,
                "a rename must keep the stream unticked instead of adding it to the table again");
            Assert.That(table.SortedList, Is.EqualTo(new[] { "FEED", "PERMEATE" }));
        }

        [Test]
        public void AStreamTickedAfterTheOrderWasSetAppearsAtTheEnd()
        {
            var fs = BuildFlowsheet("MasterTableOrderNewcomer");
            var table = BuildTable(fs);

            // the stream exists in the flowsheet but is only added to the table now
            fs.AddMaterialStream("LATER").PositionAt(650, 100);
            table.ObjectList["LATER"] = true;
            table.Update();

            Assert.That(table.SortedList, Is.EqualTo(new[] { "BLOWDOWN", "FEED", "PERMEATE", "LATER" }),
                "a newly ticked stream must be appended to the custom order instead of staying invisible");

            // and the column really is rendered: the sorted list is what Draw() walks
            Assert.That(table.SortedList, Does.Contain("LATER"));
        }

        // The stream editors and the canvas Rename command do not refuse a tag another object already
        // has, so the table must survive two objects with the same tag instead of throwing on redraw.
        [Test]
        public void RenamingAStreamToAnExistingTagDoesNotBreakTheTable()
        {
            var fs = BuildFlowsheet("MasterTableOrderDuplicate");
            var table = BuildTable(fs);

            Rename(fs, "PERMEATE", "FEED");
            Assert.DoesNotThrow(() => table.Update(), "a duplicate tag must not throw out of the table");

            Assert.That(table.ObjectList.Keys, Does.Contain("FEED"));
            Assert.That(table.ObjectList.Keys, Does.Not.Contain("PERMEATE"));
            Assert.That(table.SortedList, Is.EqualTo(new[] { "BLOWDOWN", "FEED" }),
                "the duplicate column folds into the existing tag");

            table.Update();
        }

        [Test]
        public void TheRenamedColumnKeepsItsPlaceAfterSavingAndReloading()
        {
            var fs = BuildFlowsheet("MasterTableOrderSaved");
            var table = BuildTable(fs);

            Rename(fs, "FEED", "FEED-1");
            table.Update();

            var path = Path.Combine(Path.GetTempPath(), "master-table-order-" + Guid.NewGuid().ToString("N") + ".dwxmz");
            try
            {
                fs.Save(path);
                var loaded = FluentFlowsheet.Load(path);
                var reloaded = loaded.Annotations.OfType<MasterTableGraphic>().Single();

                reloaded.Update();

                Assert.That(reloaded.SortBy, Is.EqualTo("Custom"),
                    "a Custom sort must survive a reload even when the editor never filled its sortable list");
                Assert.That(reloaded.SortedList, Is.EqualTo(new[] { "BLOWDOWN", "FEED-1", "PERMEATE" }),
                    "the custom order with the renamed tag must survive a round trip");
                Assert.That(reloaded.ObjectList.Keys, Does.Contain("FEED-1"));
                Assert.That(reloaded.ObjectList.Keys, Does.Not.Contain("FEED"));
            }
            finally
            {
                try { File.Delete(path); } catch { }
            }
        }
    }
}
