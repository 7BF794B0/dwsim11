//    The value box of an Input object.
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
using DWSIM.Drawing.SkiaSharp;
using DWSIM.FlowsheetBase;
using DWSIM.Interfaces;
using DWSIM.Interfaces.Enums;
using DWSIM.Interfaces.Enums.GraphicObjects;
using DWSIM.UnitOperations.SpecialOps;
using DWSIM.UnitOperations.UnitOperations;
using NUnit.Framework;
using FluentFlowsheet = DWSIM.Automation.FluentAPI.Flowsheet;
using Converter = DWSIM.SharedClasses.SystemsOfUnits.Converter;

namespace DWSIM.Engine.SmokeTests
{
    /// <summary>
    /// Clicking an Input object asks the UI host for its value box: the engine gives the graphic a
    /// delegate that calls <see cref="GraphicObjectControlPanelModeEditors.InputEditor"/> when the
    /// object is clicked. Two defects kept the Input box read-only in the Avalonia port: the setter
    /// called the host delegate while the object was being created or loaded instead of hooking the
    /// click, and no delegate was ever assigned by the port's host. The PID controller uses the same
    /// wiring and is checked here as well.
    /// </summary>
    [TestFixture]
    public class InputBoxEditorTests
    {
        [OneTimeSetUp]
        public void Setup()
        {
            DWSIM.GlobalSettings.Settings.AutomationMode = true;
            DWSIM.GlobalSettings.Settings.InspectorEnabled = false;
            DWSIM.GlobalSettings.Settings.CultureInfo = "en";
        }

        [TearDown]
        public void ClearHostEditors()
        {
            GraphicObjectControlPanelModeEditors.InputEditor = null;
            GraphicObjectControlPanelModeEditors.PIDEditor = null;
        }

        private static FluentFlowsheet NewFlowsheet(string title) =>
            FluentFlowsheet.Create(title)
                          .WithCompound("Water")
                          .WithPropertyPackage(PropertyPackages.SteamTables);

        private static T Add<T>(FluentFlowsheet flowsheet, ObjectType type, string tag)
            where T : class =>
            (T)flowsheet.AddUnitOperation(type, tag).Object;

        /// <summary>A flowsheet with one Input object, and the surface the pointer events go to.</summary>
        private static (GraphicsSurface Surface, Input Input, IGraphicObject Graphic) SurfaceWithInput(
            string title)
        {
            var flowsheet = NewFlowsheet(title);
            var input = Add<Input>(flowsheet, ObjectType.Input, "IN-1");
            var surface = (GraphicsSurface)flowsheet.Inner.GetSurface();
            surface.Zoom = 1.0f;
            surface.SnapToGrid = false;
            return (surface, input, input.GraphicObject);
        }

        private static (int X, int Y) Centre(IGraphicObject graphic) =>
            ((int)(graphic.X + graphic.Width / 2), (int)(graphic.Y + graphic.Height / 2));

        [Test]
        public void CreatingAnInputObjectDoesNotOpenItsEditor()
        {
            var opened = 0;
            GraphicObjectControlPanelModeEditors.InputEditor = (graphic, obj) => opened++;

            var input = Add<Input>(NewFlowsheet("input-create"), ObjectType.Input, "IN-1");

            Assert.That(input.GraphicObject.ControlPanelModeEditorDisplayDelegate, Is.Not.Null,
                "the graphic must be given the delegate that asks for the value box");
            Assert.That(opened, Is.Zero,
                "the value box must not open while the object is being created");
        }

        [Test]
        public void ClickingAnInputObjectAsksForTheEditor()
        {
            var opened = 0;
            ISimulationObject openedFor = null;
            GraphicObjectControlPanelModeEditors.InputEditor = (graphic, obj) =>
            {
                opened++;
                openedFor = obj;
            };

            var input = Add<Input>(NewFlowsheet("input-click"), ObjectType.Input, "IN-1");
            input.GraphicObject.DisplayControlPanelModeEditor();

            Assert.That(opened, Is.EqualTo(1), "the click asks for the value box once");
            Assert.That(openedFor, Is.SameAs(input), "the value box is opened for that object");
        }

        [Test]
        public void ClickingAPIDControllerAsksForTheEditor()
        {
            var opened = 0;
            ISimulationObject openedFor = null;
            GraphicObjectControlPanelModeEditors.PIDEditor = (graphic, obj) =>
            {
                opened++;
                openedFor = obj;
            };

            var pid = Add<PIDController>(NewFlowsheet("pid-click"), ObjectType.Controller_PID, "PID-1");
            pid.GraphicObject.DisplayControlPanelModeEditor();

            Assert.That(opened, Is.EqualTo(1), "the click asks for the controller's editor once");
            Assert.That(openedFor, Is.SameAs(pid));
        }

        [Test]
        public void ClickingAnInputOnTheSurfaceOpensItsEditor()
        {
            var opened = 0;
            GraphicObjectControlPanelModeEditors.InputEditor = (graphic, obj) => opened++;

            var (surface, _, graphic) = SurfaceWithInput("input-surface-click");
            var (x, y) = Centre(graphic);

            surface.InputPress(x, y);

            Assert.That(surface.SelectedObject, Is.SameAs(graphic), "the press did not hit the Input");

            surface.InputRelease();

            Assert.That(opened, Is.EqualTo(1), "a click on the canvas opens the value box");
        }

        [Test]
        public void DraggingAnInputOnTheSurfaceDoesNotOpenItsEditor()
        {
            var opened = 0;
            GraphicObjectControlPanelModeEditors.InputEditor = (graphic, obj) => opened++;

            var (surface, _, graphic) = SurfaceWithInput("input-surface-drag");
            var (x, y) = Centre(graphic);
            var x0 = graphic.X;
            var y0 = graphic.Y;

            surface.InputPress(x, y);
            surface.InputMove(x + 40, y + 25);
            surface.InputRelease();

            Assert.That(graphic.X, Is.EqualTo(x0 + 40).Within(0.01), "the drag moved the object");
            Assert.That(graphic.Y, Is.EqualTo(y0 + 25).Within(0.01));
            Assert.That(opened, Is.Zero, "moving the Input on the canvas must not open its value box");
        }

        [Test]
        public void AReleaseThatOnlyFinalizesTheSelectionDoesNotOpenTheEditor()
        {
            var opened = 0;
            GraphicObjectControlPanelModeEditors.InputEditor = (graphic, obj) => opened++;

            var (surface, _, graphic) = SurfaceWithInput("input-surface-right");
            var (x, y) = Centre(graphic);

            surface.InputPress(x, y);
            // the Avalonia canvas finalizes the selection on a right-button press this way
            surface.InputRelease(false);

            Assert.That(opened, Is.Zero, "the right-button press must not open the value box");
        }

        [Test]
        public void AClickWithOnePixelOfTravelStillOpensTheEditor()
        {
            var opened = 0;
            GraphicObjectControlPanelModeEditors.InputEditor = (graphic, obj) => opened++;

            var (surface, _, graphic) = SurfaceWithInput("input-surface-wobble");
            var (x, y) = Centre(graphic);

            surface.InputPress(x, y);
            surface.InputMove(x + 1, y + 1);
            surface.InputRelease();

            Assert.That(opened, Is.EqualTo(1), "one pixel of travel is a click, not a drag");
        }

        [Test]
        public void APropertyMeasuredInMillimetresIsReadInBaseSI()
        {
            var flowsheet = NewFlowsheet("input-mm-read");
            var reactor = flowsheet.AddCSTR("R-01").Object;
            reactor.Diameter = 1.25;

            var reported = Convert.ToDouble(reactor.GetPropertyValue("PROP_CS_21"));

            Assert.That(reported, Is.EqualTo(1250.0).Within(1e-9),
                "a read with no unit system reports a diameter in mm");
            Assert.That(Converter.ConvertForPropertyRead(reactor, "PROP_CS_21", reported),
                Is.EqualTo(1.25).Within(1e-12), "the same read in base SI is 1.25 m");
        }

        [Test]
        public void AnInputWritingMillimetresStoresMetres()
        {
            var flowsheet = NewFlowsheet("input-mm-write");
            var reactor = flowsheet.AddCSTR("R-01").Object;
            reactor.Diameter = 1.25;

            var input = Add<Input>(flowsheet, ObjectType.Input, "IN-1");
            input.SelectedObjectID = reactor.Name;
            input.SelectedProperty = "PROP_CS_21";
            input.SelectedPropertyType = UnitOfMeasure.diameter;
            input.SelectedPropertyUnits = "mm";

            // the Input reports the target value in the default SI set, which is mm for a diameter
            var reported = Convert.ToDouble(input.GetPropertyValue("Value"));
            Assert.That(reported, Is.EqualTo(1250.0).Within(1e-9));
            // the value box converts through that unit before showing its own: 1250 mm, not 1.25e6
            var si = Converter.ConvertForPropertyRead(input, "Value", reported);
            Assert.That(Converter.ConvertFromSI("mm", si), Is.EqualTo(1250.0).Within(1e-9));

            // and a value typed in the box, 32 mm, reaches the reactor as 0.032 m
            var written = Converter.ConvertForPropertyWrite(input, "Value", "mm", 32.0);
            Assert.That(input.SetPropertyValue("Value", written), Is.True);
            Assert.That(reactor.Diameter, Is.EqualTo(0.032).Within(1e-12),
                "32 mm written through the box must be 0.032 m");
            Assert.That(Convert.ToDouble(reactor.GetPropertyValue("PROP_CS_21")),
                Is.EqualTo(32.0).Within(1e-9));
        }

        [Test]
        public void AnInputLoadedFromAFileGetsTheEditorHookBack()
        {
            var flowsheet = NewFlowsheet("input-reload");
            Add<Input>(flowsheet, ObjectType.Input, "IN-1");

            var path = Path.Combine(
                Path.GetTempPath(), "dwsim-input-box-" + Guid.NewGuid().ToString("N") + ".dwxmz");
            try
            {
                flowsheet.Save(path, true);

                var input = FluentFlowsheet.Load(path).Inner.SimulationObjects.Values
                    .OfType<Input>()
                    .First();

                Assert.That(input.GraphicObject.ControlPanelModeEditorDisplayDelegate, Is.Not.Null,
                    "a loaded Input object must still ask for its value box when clicked");
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}
