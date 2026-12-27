//    Deletion of a whole selection.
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
using DWSIM.Drawing.SkiaSharp;
using DWSIM.Interfaces;
using NUnit.Framework;
using FluentFlowsheet = DWSIM.Automation.FluentAPI.Flowsheet;

namespace DWSIM.Engine.SmokeTests
{
    /// <summary>
    /// Delete took away only one object of the selection: the command was routed to DeleteSelectedObject with the
    /// object under the last click, so a rubber-band selection, Ctrl+click and Select All lost one object and kept
    /// the rest. The selection goes through DeleteSelectedObjects now, and the whole of it is one undo step.
    /// </summary>
    [TestFixture]
    public class FlowsheetMultiDeleteTests
    {
        [OneTimeSetUp]
        public void Setup()
        {
            DWSIM.GlobalSettings.Settings.AutomationMode = true;
            DWSIM.GlobalSettings.Settings.InspectorEnabled = false;
            DWSIM.GlobalSettings.Settings.CultureInfo = "en";
        }

        // FEED1 + FEED2 -> MIX-1 -> S-1 -> SPL-1 -> P1, P2
        private static DWSIM.FlowsheetBase.FlowsheetBase Build()
        {
            var fs = FluentFlowsheet.Create("multidelete").WithCompounds("Water", "Ethanol").WithPropertyPackage(PropertyPackages.NRTL);
            var f1 = fs.AddMaterialStream("FEED1").At(25.0.Celsius(), (1e5).Pascal()).SetCompoundMolarFlow("Water", 1.0);
            var f2 = fs.AddMaterialStream("FEED2").At(25.0.Celsius(), (1e5).Pascal()).SetCompoundMolarFlow("Ethanol", 1.0);
            var mix = fs.AddMixer("MIX-1").ConnectFeed(f1, 0).ConnectFeed(f2, 1);
            var s = fs.AddMaterialStream("S-1");
            var spl = fs.AddSplitter("SPL-1");
            fs.Inner.ConnectObjects(mix.Object.GraphicObject, s.Object.GraphicObject, 0, 0);
            fs.Inner.ConnectObjects(s.Object.GraphicObject, spl.Object.GraphicObject, 0, 0);
            fs.Inner.ConnectObjects(spl.Object.GraphicObject, fs.AddMaterialStream("P1").Object.GraphicObject, 0, 0);
            fs.Inner.ConnectObjects(spl.Object.GraphicObject, fs.AddMaterialStream("P2").Object.GraphicObject, 1, 0);
            var fb = (DWSIM.FlowsheetBase.FlowsheetBase)fs.Inner;
            fb.Options.EnabledUndoRedo = true;
            return fb;
        }

        private static IGraphicObject ByTag(DWSIM.FlowsheetBase.FlowsheetBase fb, string tag) =>
            fb.GraphicObjects.Values.SingleOrDefault(g => g.Tag == tag);

        private static IGraphicObject Downstream(IGraphicObject g) =>
            g.OutputConnectors[0].IsAttached ? g.OutputConnectors[0].AttachedConnector.AttachedTo : null;

        // the surface draws every object of the flowsheet once, and only the connectors of its connections
        private static void AssertCanvasMatchesFlowsheet(DWSIM.FlowsheetBase.FlowsheetBase fb, int connections)
        {
            var drawn = ((GraphicsSurface)fb.GetSurface()).DrawingObjects;
            var objects = drawn.Where(d => !d.IsConnector).ToList();
            var connectors = drawn.Where(d => d.IsConnector).ToList();
            Assert.That(objects.Select(o => o.Name), Is.EquivalentTo(fb.GraphicObjects.Keys), "the canvas shows the objects of the flowsheet");
            Assert.That(connectors.Count, Is.EqualTo(connections), "one connector per connection, none left over");
        }

        [Test]
        public void DeletingASelectionRemovesEveryObjectOfIt()
        {
            var fb = Build();
            var surface = (GraphicsSurface)fb.GetSurface();
            AssertCanvasMatchesFlowsheet(fb, 6);

            var selection = new[] { ByTag(fb, "MIX-1"), ByTag(fb, "S-1"), ByTag(fb, "SPL-1") };
            foreach (var gobj in selection) surface.SelectedObjects[gobj.Name] = gobj;
            int steps = fb.UndoStack.Count;

            fb.DeleteSelectedObjects(selection, false);

            foreach (var tag in new[] { "MIX-1", "S-1", "SPL-1" })
            {
                Assert.That(ByTag(fb, tag), Is.Null, $"'{tag}' leaves the flowsheet");
                Assert.That(fb.SimulationObjects.Values.Any(o => o.GraphicObject.Tag == tag), Is.False, $"'{tag}' leaves the simulation");
            }
            Assert.That(surface.SelectedObjects, Is.Empty, "the deleted objects leave the selection with the flowsheet");
            Assert.That(fb.UndoStack.Count, Is.EqualTo(steps + 1), "the whole selection is one undo step");
            AssertCanvasMatchesFlowsheet(fb, 0);

            // the objects the deleted ones were connected to are free again
            Assert.That(ByTag(fb, "FEED1").OutputConnectors[0].IsAttached, Is.False);
            Assert.That(ByTag(fb, "FEED2").OutputConnectors[0].IsAttached, Is.False);
            Assert.That(ByTag(fb, "P1").InputConnectors[0].IsAttached, Is.False);
            Assert.That(ByTag(fb, "P2").InputConnectors[0].IsAttached, Is.False);

            fb.ProcessUndo();

            Assert.That(ByTag(fb, "MIX-1"), Is.Not.Null, "one Undo brings the whole selection back");
            Assert.That(ByTag(fb, "S-1"), Is.Not.Null);
            Assert.That(ByTag(fb, "SPL-1"), Is.Not.Null);
            Assert.That(Downstream(ByTag(fb, "FEED1"))?.Tag, Is.EqualTo("MIX-1"), "with their connections");
            Assert.That(Downstream(ByTag(fb, "S-1"))?.Tag, Is.EqualTo("SPL-1"));
            AssertCanvasMatchesFlowsheet(fb, 6);

            fb.ProcessRedo();

            Assert.That(ByTag(fb, "S-1"), Is.Null, "one Redo takes the whole selection away again");
            AssertCanvasMatchesFlowsheet(fb, 0);
        }

        /// <summary>
        /// A selection can name an object that has already left the flowsheet: a panel keeps the selection an earlier
        /// command emptied, and a deletion can take away an object of the same selection before its turn. What is
        /// still there has to go, and the call has not to throw.
        /// </summary>
        [Test]
        public void ASelectionThatNamesObjectsAlreadyGoneStillDeletesTheRest()
        {
            var fb = Build();
            int steps = fb.UndoStack.Count;

            fb.DeleteSelectedObject(null, EventArgs.Empty, ByTag(fb, "S-1"), false);
            var gone = ByTag(fb, "P1");
            fb.DeleteSelectedObject(null, EventArgs.Empty, gone, false);
            Assert.That(ByTag(fb, "P1"), Is.Null);

            Assert.DoesNotThrow(() => fb.DeleteSelectedObjects(new[] { gone, ByTag(fb, "P2"), null }, false));

            Assert.That(ByTag(fb, "P2"), Is.Null, "the rest of the selection is deleted");
            Assert.That(ByTag(fb, "MIX-1"), Is.Not.Null, "and nothing else is");
            Assert.That(fb.UndoStack.Count, Is.EqualTo(steps + 3), "one undo step per deletion");
            AssertCanvasMatchesFlowsheet(fb, 2);
        }

        [Test]
        public void AConnectorAloneInTheSelectionDeletesNothing()
        {
            var fb = Build();
            var surface = (GraphicsSurface)fb.GetSurface();
            var connector = surface.DrawingObjects.First(o => o.IsConnector);
            int steps = fb.UndoStack.Count;
            int drawn = surface.DrawingObjects.Count;

            fb.DeleteSelectedObjects(new[] { connector }, false);

            Assert.That(surface.DrawingObjects.Count, Is.EqualTo(drawn), "a connection line is removed with its objects, never on its own");
            Assert.That(fb.UndoStack.Count, Is.EqualTo(steps), "and it is not an undo step");
        }
    }
}
