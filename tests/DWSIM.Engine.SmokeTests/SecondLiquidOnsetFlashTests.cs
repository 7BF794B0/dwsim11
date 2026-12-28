//    PH and PS flashes where a second liquid phase is about to appear.
//
//    Acetic acid, ethanol, water and ethyl acetate at 15 bar on Peng-Robinson split into two liquids below
//    a temperature that depends on the composition. Near it the liquid split of the three-phase flash runs out
//    of iterations, and the PH flash used to answer with the temperature of an ideal package, whose enthalpies
//    have another reference: 278 K in the place of 336.6 K.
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
using DWSIM.GlobalSettings;
using DWSIM.Interfaces.Enums;
using DWSIM.Thermodynamics.PropertyPackages;
using DWSIM.Thermodynamics.Streams;
using NUnit.Framework;

namespace DWSIM.Engine.SmokeTests
{
    [TestFixture]
    public class SecondLiquidOnsetFlashTests
    {
        private const double P = 1500000.0;

        private PengRobinsonPropertyPackage _pp = null!;

        [OneTimeSetUp]
        public void Setup()
        {
            Settings.AutomationMode = true;
            Settings.InspectorEnabled = false;
            Settings.CultureInfo = "en";
            FlowsheetBase.FlowsheetBase.AddPropPacks();

            var fs = new DWSIM.DynamicRunner.Flowsheet(null, null);
            fs.Init();
            foreach (var name in new[] { "Acetic acid", "Ethanol", "Water", "Ethyl acetate" }) fs.AddCompound(name);
            _pp = new PengRobinsonPropertyPackage { Flowsheet = fs };
            fs.AddPropertyPackage(_pp);
            var o = fs.AddObject(DWSIM.Interfaces.Enums.GraphicObjects.ObjectType.MaterialStream, 0, 0, "s");
            var ms = (MaterialStream)fs.SimulationObjects[o.Name];
            ms.SetFlowsheet(fs);
            ms.SetPropertyPackage(_pp);
            _pp.CurrentMaterialStream = ms;
        }

        /// <summary>The feed of an esterification reactor after the conversion of xi (mol per 100 mol).</summary>
        private static double[] Composition(double xi) => new[] { 0.50 - xi / 100.0, 0.45 - xi / 100.0, 0.04 + xi / 100.0, 0.01 + xi / 100.0 };

        [TestCase(12.0), TestCase(12.694), TestCase(12.75), TestCase(13.0), TestCase(14.0)]
        public void ThePHAndPSFlashesReturnTheTemperatureOfTheSpecification(double xi)
        {
            var z = Composition(xi);
            foreach (var T in new[] { 300.0, 325.0, 333.0, 335.0, 336.6, 338.0, 345.0 })
            {
                var pt = _pp.CalculateEquilibrium(FlashCalculationType.PressureTemperature, P, T, z, null, 0.0);
                foreach (var Tstart in new[] { 337.0, 300.0 })
                {
                    var ph = _pp.CalculateEquilibrium(FlashCalculationType.PressureEnthalpy, P, pt.CalculatedEnthalpy!.Value, z, null, Tstart);
                    Assert.That(ph.CalculatedTemperature!.Value, Is.EqualTo(T).Within(0.05), $"PH flash, xi = {xi}, T = {T} K, started at {Tstart} K");
                    var ps = _pp.CalculateEquilibrium(FlashCalculationType.PressureEntropy, P, pt.CalculatedEntropy!.Value, z, null, Tstart);
                    Assert.That(ps.CalculatedTemperature!.Value, Is.EqualTo(T).Within(0.05), $"PS flash, xi = {xi}, T = {T} K, started at {Tstart} K");
                }
            }
        }
    }
}
