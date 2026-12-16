//    Copy and paste of objects: the copy must come back as a selectable, deletable object.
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
using System.Linq;
using DWSIM.Automation.FluentAPI;
using DWSIM.FlowsheetBase;
using NUnit.Framework;
using Adjust = DWSIM.UnitOperations.SpecialOps.Adjust;
using FluentFlowsheet = DWSIM.Automation.FluentAPI.Flowsheet;
using Heater = DWSIM.UnitOperations.UnitOperations.Heater;
using MaterialStream = DWSIM.Thermodynamics.Streams.MaterialStream;

namespace DWSIM.Engine.SmokeTests
{
    /// <summary>
    /// PasteObjectsXml prefixes the graphic objects with a random key, but used to load the simulation objects
    /// with their original names. The copy was then registered under a name no graphic had: selecting it said
    /// "object not found" and deleting it raised KeyNotFoundException, and a save left an orphan graphic behind.
    /// </summary>
    [TestFixture]
    public class FlowsheetClipboardTests
    {
        [OneTimeSetUp]
        public void Setup()
        {
            DWSIM.GlobalSettings.Settings.AutomationMode = true;
            DWSIM.GlobalSettings.Settings.InspectorEnabled = false;
            DWSIM.GlobalSettings.Settings.CultureInfo = "en";
        }

        private static DWSIM.FlowsheetBase.FlowsheetBase NewFlowsheet()
        {
            var fs = FluentFlowsheet.Create("clipboard").WithCompound("Water")
                                              .WithPropertyPackage(PropertyPackages.SteamTables);
            return (DWSIM.FlowsheetBase.FlowsheetBase)fs.Inner;
        }

        private static string CopyOf(DWSIM.FlowsheetBase.FlowsheetBase fs, params string[] tags)
        {
            var names = tags.Select(tag => fs.SimulationObjects.Values
                                             .Single(o => o.GraphicObject?.Tag == tag).Name);
            return fs.GetObjectsXml(names);
        }

        /// <summary>
        /// A flowsheet with an Adjust that manipulates the mass flow of stream FEED to control the outlet
        /// temperature of heater H-1, so a paste can be checked against two referenced objects.
        /// </summary>
        private static (DWSIM.FlowsheetBase.FlowsheetBase Flowsheet, MaterialStream Feed, Heater Heater, Adjust Adjust)
            NewAdjustedFlowsheet()
        {
            var fluent = FluentFlowsheet.Create("clipboard").WithCompound("Water")
                                                .WithPropertyPackage(PropertyPackages.SteamTables);
            var fs = (DWSIM.FlowsheetBase.FlowsheetBase)fluent.Inner;
            fs.AddObject(DWSIM.Interfaces.Enums.GraphicObjects.ObjectType.MaterialStream, 50, 50, "FEED");
            fs.AddObject(DWSIM.Interfaces.Enums.GraphicObjects.ObjectType.Heater, 150, 50, "H-1");

            var feed = (MaterialStream)fs.SimulationObjects.Values.Single(o => o.GraphicObject?.Tag == "FEED");
            var heater = (Heater)fs.SimulationObjects.Values.Single(o => o.GraphicObject?.Tag == "H-1");
            var adjust = fluent.AddAdjust("ADJ-1")
                               .Manipulates("FEED", "PROP_MS_2")
                               .Controls("H-1", "PROP_HT_2")
                               .WithTargetValue(300.0)
                               .Object;

            return (fs, feed, heater, adjust);
        }

        [Test]
        public void PastedObjectIsRegisteredUnderItsGraphicName()
        {
            var fs = NewFlowsheet();
            fs.AddObject(DWSIM.Interfaces.Enums.GraphicObjects.ObjectType.MaterialStream, 50, 50, "FEED");

            var pasted = fs.PasteObjectsXml(CopyOf(fs, "FEED"));

            Assert.That(pasted, Has.Count.EqualTo(1), "one object was pasted");
            var copy = pasted[0];
            Assert.That(copy.Name, Is.EqualTo(copy.GraphicObject.Name),
                        "the simulation object and its graphic share the internal name");
            Assert.That(fs.SimulationObjects.ContainsKey(copy.GraphicObject.Name), Is.True,
                        "the copy can be looked up by the name the canvas uses");
        }

        [Test]
        public void PastedObjectCanBeDeleted()
        {
            var fs = NewFlowsheet();
            fs.AddObject(DWSIM.Interfaces.Enums.GraphicObjects.ObjectType.MaterialStream, 50, 50, "FEED");

            var copy = fs.PasteObjectsXml(CopyOf(fs, "FEED")).Single();

            Assert.DoesNotThrow(() => fs.DeleteSelectedObject(fs, EventArgs.Empty, copy.GraphicObject, false),
                                "deleting the pasted object uses the same lookup as the canvas");
            Assert.That(fs.SimulationObjects.ContainsKey(copy.GraphicObject.Name), Is.False);
        }

        [Test]
        public void PastingIntoTheSameFlowsheetAddsTheCopy()
        {
            var fs = NewFlowsheet();
            fs.AddObject(DWSIM.Interfaces.Enums.GraphicObjects.ObjectType.MaterialStream, 50, 50, "FEED");

            var copy = fs.PasteObjectsXml(CopyOf(fs, "FEED")).Single();

            Assert.That(fs.SimulationObjects.ContainsKey(copy.GraphicObject.Name), Is.True,
                        "the copy is not lost to the name of the original object");
            Assert.That(fs.SimulationObjects.Count, Is.EqualTo(2));
        }

        [Test]
        public void PastedAdjustPointsAtThePastedObjectsInTheSameFlowsheet()
        {
            var (fs, feed, heater, _) = NewAdjustedFlowsheet();

            var pasted = fs.PasteObjectsXml(CopyOf(fs, "ADJ-1", "FEED", "H-1"));

            var pastedAdjust = pasted.OfType<Adjust>().Single();
            var pastedFeed = pasted.OfType<MaterialStream>().Single();
            var pastedHeater = pasted.OfType<Heater>().Single();

            Assert.Multiple(() =>
            {
                Assert.That(pastedAdjust.ManipulatedObjectData.ID, Is.EqualTo(pastedFeed.Name),
                            "the copy manipulates the pasted stream");
                Assert.That(pastedAdjust.ControlledObjectData.ID, Is.EqualTo(pastedHeater.Name),
                            "the copy controls the pasted heater");
                Assert.That(pastedAdjust.ManipulatedObject, Is.SameAs(pastedFeed),
                            "the copy's manipulated object is the pasted stream");
                Assert.That(pastedAdjust.ControlledObject, Is.SameAs(pastedHeater),
                            "the copy's controlled object is the pasted heater");
                Assert.That(pastedFeed.AttachedAdjustId, Is.EqualTo(pastedAdjust.Name),
                            "the pasted stream points back at the pasted adjust");
                Assert.That(pastedHeater.AttachedAdjustId, Is.EqualTo(pastedAdjust.Name),
                            "the pasted heater points back at the pasted adjust");
                Assert.That(pastedAdjust.ManipulatedObjectData.ID, Is.Not.EqualTo(feed.Name),
                            "the copy does not still manipulate the original stream");
                Assert.That(pastedAdjust.ControlledObjectData.ID, Is.Not.EqualTo(heater.Name),
                            "the copy does not still control the original heater");
            });
        }

        [Test]
        public void PastedAdjustPointsAtThePastedObjectsInAnotherFlowsheet()
        {
            var (source, feed, heater, adjust) = NewAdjustedFlowsheet();
            var xml = CopyOf(source, "ADJ-1", "FEED", "H-1");
            var target = NewFlowsheet();

            var pasted = target.PasteObjectsXml(xml);

            var pastedAdjust = pasted.OfType<Adjust>().Single();
            var pastedFeed = pasted.OfType<MaterialStream>().Single();
            var pastedHeater = pasted.OfType<Heater>().Single();

            Assert.Multiple(() =>
            {
                Assert.That(target.SimulationObjects.ContainsKey(adjust.Name), Is.False,
                            "the original adjust is not in the target flowsheet");
                Assert.That(target.SimulationObjects.ContainsKey(feed.Name), Is.False,
                            "the original stream is not in the target flowsheet");
                Assert.That(target.SimulationObjects.ContainsKey(heater.Name), Is.False,
                            "the original heater is not in the target flowsheet");
                Assert.That(pastedAdjust.ManipulatedObjectData.ID, Is.EqualTo(pastedFeed.Name),
                            "the copy manipulates the pasted stream");
                Assert.That(pastedAdjust.ControlledObjectData.ID, Is.EqualTo(pastedHeater.Name),
                            "the copy controls the pasted heater");
                Assert.That(pastedAdjust.ManipulatedObject, Is.SameAs(pastedFeed),
                            "the copy's manipulated object is the pasted stream");
                Assert.That(pastedAdjust.ControlledObject, Is.SameAs(pastedHeater),
                            "the copy's controlled object is the pasted heater");
                Assert.That(pastedFeed.AttachedAdjustId, Is.EqualTo(pastedAdjust.Name),
                            "the pasted stream points back at the pasted adjust");
                Assert.That(pastedHeater.AttachedAdjustId, Is.EqualTo(pastedAdjust.Name),
                            "the pasted heater points back at the pasted adjust");
            });
        }
    }
}
