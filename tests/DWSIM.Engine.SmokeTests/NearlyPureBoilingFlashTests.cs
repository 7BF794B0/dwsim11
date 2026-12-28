//    PT and PH flashes of nearly pure mixtures inside their narrow boiling range (issue #198).
//
//    Nitrogen with 1 % of argon at 1.30 bar boils between 79.497 K and 79.580 K on Peng-Robinson. The
//    Nested Loops PT flash returned all liquid up to about 79.52 K and then jumped to a vapour fraction of
//    0.62, so the fast PH flash could not find the states in between: the valve V-101 of the Air Separation
//    Unit sample left as liquid at its bubble point, 11 kJ/kg short of its inlet enthalpy.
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
    public class NearlyPureBoilingFlashTests
    {
        [OneTimeSetUp]
        public void Setup()
        {
            Settings.AutomationMode = true;
            Settings.InspectorEnabled = false;
            Settings.CultureInfo = "en";
            FlowsheetBase.FlowsheetBase.AddPropPacks();
        }

        private sealed class Case
        {
            public DWSIM.DynamicRunner.Flowsheet Fs = null!;
            public PengRobinsonPropertyPackage PP = null!;

            public MaterialStream Stream(double[] z)
            {
                var o = Fs.AddObject(DWSIM.Interfaces.Enums.GraphicObjects.ObjectType.MaterialStream, 0, 0, "s" + Guid.NewGuid().ToString("N"));
                var ms = (MaterialStream)Fs.SimulationObjects[o.Name];
                ms.SetFlowsheet(Fs);
                ms.SetPropertyPackage(PP);
                ms.SetOverallComposition(z);
                ms.SetMassFlow(1.0);
                return ms;
            }
        }

        private static Case Create(bool fastMode, bool v2, params string[] compounds)
        {
            var c = new Case { Fs = new DWSIM.DynamicRunner.Flowsheet(null, null) };
            c.Fs.Init();
            foreach (var name in compounds) c.Fs.AddCompound(name);
            c.PP = new PengRobinsonPropertyPackage { Flowsheet = c.Fs };
            c.PP.FlashSettings[FlashSetting.NL_FastMode] = fastMode ? "True" : "False";
            c.PP.FlashSettings[FlashSetting.NestedLoops_v2] = v2 ? "True" : "False";
            c.Fs.AddPropertyPackage(c.PP);
            return c;
        }

        private static double VapourFraction(MaterialStream ms) => Convert.ToDouble(ms.Phases[2].Properties.molarfraction ?? 0.0);

        private static double Enthalpy(MaterialStream ms) => Convert.ToDouble(ms.Phases[0].Properties.enthalpy);

        private static double Entropy(MaterialStream ms) => Convert.ToDouble(ms.Phases[0].Properties.entropy);

        /// <summary>
        /// Across the boiling range the vapour fraction of the PT flash rises without a jump: 0.005 K apart,
        /// it moves by less than 0.15 (the whole range is 0.083 K wide).
        /// </summary>
        [TestCase(false)]
        [TestCase(true)]
        public void ThePTFlashCoversTheBoilingRange(bool v2)
        {
            var c = Create(true, v2, "Nitrogen", "Argon");
            double[] z = { 0.99, 0.01 };
            double prev = 0.0;
            double maxJump = 0.0;
            for (double T = 79.48; T <= 79.6001; T += 0.005)
            {
                var ms = c.Stream(z);
                ms.SetTemperature(T);
                ms.SetPressure(1.30e5);
                ms.Calculate();
                double vf = VapourFraction(ms);
                TestContext.WriteLine($"{T:F3} K: vapour fraction {vf:F4}");
                Assert.That(vf, Is.GreaterThanOrEqualTo(prev - 1e-6), $"the vapour fraction falls at {T:F3} K");
                maxJump = Math.Max(maxJump, vf - prev);
                prev = vf;
            }
            Assert.That(prev, Is.EqualTo(1.0).Within(1e-9));
            Assert.That(maxJump, Is.LessThan(0.15));
        }

        /// <summary>
        /// V-101 of the Air Separation Unit sample: liquid nitrogen with argon let down from 5.55 to 1.30 bar.
        /// The outlet keeps the inlet enthalpy and has the vapour fraction of the rigorous PH flash. The last case
        /// is the inlet of V-101 as the sample saved it, where the outlet came out 11.28 kJ/kg short.
        /// </summary>
        [TestCase(new[] { "Nitrogen", "Argon" }, new[] { 1.0 - 2.6e-4, 2.6e-4 }, 85.0)]
        [TestCase(new[] { "Nitrogen", "Argon" }, new[] { 0.99, 0.01 }, 85.0)]
        [TestCase(new[] { "Nitrogen", "Oxygen", "Argon" }, new[] { 0.99973764863930437, 4.4697062935712572E-06, 0.00025788165440198177 }, 85.001074022556978)]
        public void TheValveKeepsItsEnthalpy(string[] compounds, double[] z, double T)
        {
            double vfRigorous = 0.0;
            foreach (var fast in new[] { false, true })
            {
                var c = Create(fast, false, compounds);
                var inlet = c.Stream(z);
                inlet.SetTemperature(T);
                inlet.SetPressure(5.55e5);
                inlet.Calculate();
                double h = Enthalpy(inlet);

                var outlet = c.Stream(z);
                outlet.SetTemperature(T);
                outlet.SetPressure(1.30e5);
                outlet.SetMassEnthalpy(h);
                outlet.SpecType = StreamSpec.Pressure_and_Enthalpy;
                outlet.Calculate();
                double vf = VapourFraction(outlet);
                TestContext.WriteLine($"{string.Join("/", compounds)}, NL_FastMode {fast}: H in {h:F3}, H out {Enthalpy(outlet):F3} kJ/kg, T {outlet.GetTemperature():F3} K, vapour fraction {vf:F4}");

                Assert.That(Enthalpy(outlet), Is.EqualTo(h).Within(0.01));
                if (fast)
                    Assert.That(vf, Is.EqualTo(vfRigorous).Within(0.002));
                else
                    vfRigorous = vf;
            }
            Assert.That(vfRigorous, Is.InRange(0.05, 0.065));
        }

        /// <summary>
        /// The PH flash, given the enthalpy of a known vapour fraction, returns that fraction (the mixtures
        /// of the issue that failed on 11.1.0, where it was off by up to 0.26 and 132 kJ/kg). The fraction is
        /// met to 0.001, and the enthalpy to the enthalpy of that fraction, 0.001 times the latent heat (or to
        /// 0.01 kJ/kg). Methane with 0.1 % of ethane boils within 0.02 K, and its PT flash resolves the enthalpy
        /// to some 0.04 kJ/kg there, so its PH flash ends 0.0003 short at a fraction of 0.5.
        /// </summary>
        [TestCase("Nitrogen", "Oxygen", 0.01, 1.30e5, false)]
        [TestCase("Benzene", "Toluene", 0.01, 101325.0, false)]
        [TestCase("Methane", "Ethane", 0.001, 1.20e5, false)]
        [TestCase("Nitrogen", "Argon", 0.01, 1.30e5, false)]
        [TestCase("Nitrogen", "Oxygen", 0.01, 1.30e5, true)]
        [TestCase("Benzene", "Toluene", 0.01, 101325.0, true)]
        [TestCase("Methane", "Ethane", 0.001, 1.20e5, true)]
        [TestCase("Nitrogen", "Argon", 0.01, 1.30e5, true)]
        public void ThePHFlashReturnsTheVapourFractionOfItsEnthalpy(string major, string minor, double xminor, double P, bool v2)
        {
            var c = Create(true, v2, major, minor);
            double[] z = { 1.0 - xminor, xminor };

            MaterialStream Saturated(double vf)
            {
                var pv = c.Stream(z);
                pv.SetPressure(P);
                pv.SetTemperature(300.0);
                pv.Phases[2].Properties.molarfraction = vf;
                pv.SpecType = StreamSpec.Pressure_and_VaporFraction;
                pv.Calculate();
                Assert.That(VapourFraction(pv), Is.EqualTo(vf).Within(1e-4));
                return pv;
            }

            foreach (var vf in new[] { 0.06, 0.2, 0.5, 0.8 })
            {
                var pv = Saturated(vf);
                double h = Enthalpy(pv);
                var below = Saturated(vf - 0.05);
                var above = Saturated(vf + 0.05);
                double latent = (Enthalpy(above) - Enthalpy(below)) / 0.1;
                double htol = Math.Max(0.01, 0.001 * Math.Abs(latent));

                var ph = c.Stream(z);
                ph.SetPressure(P);
                ph.SetTemperature(pv.GetTemperature() - 5.0);
                ph.SetMassEnthalpy(h);
                ph.SpecType = StreamSpec.Pressure_and_Enthalpy;
                ph.Calculate();
                TestContext.WriteLine($"{major}/{minor}, v2 {v2}, vapour fraction {vf}: PV flash T {pv.GetTemperature():F4} K, H {h:F3}; PH flash T {ph.GetTemperature():F4} K, vapour fraction {VapourFraction(ph):F4}, H {Enthalpy(ph):F3} kJ/kg (tolerance {htol:F3})");

                Assert.That(Enthalpy(ph), Is.EqualTo(h).Within(htol));
                Assert.That(VapourFraction(ph), Is.EqualTo(vf).Within(0.001));
            }
        }

        /// <summary>
        /// The PS flash, given the entropy of a known vapour fraction, returns that fraction, as the PH flash
        /// above: to 0.001, and the entropy to that fraction's worth, 0.001 times the entropy of vaporization
        /// (or to 1e-5 kJ/(kg K)). A compressor or an expander reads its isentropic outlet off this flash.
        /// </summary>
        [TestCase("Nitrogen", "Oxygen", 0.01, 1.30e5, false)]
        [TestCase("Benzene", "Toluene", 0.01, 101325.0, false)]
        [TestCase("Methane", "Ethane", 0.001, 1.20e5, false)]
        [TestCase("Nitrogen", "Argon", 0.01, 1.30e5, false)]
        [TestCase("Nitrogen", "Oxygen", 0.01, 1.30e5, true)]
        [TestCase("Benzene", "Toluene", 0.01, 101325.0, true)]
        [TestCase("Methane", "Ethane", 0.001, 1.20e5, true)]
        [TestCase("Nitrogen", "Argon", 0.01, 1.30e5, true)]
        public void ThePSFlashReturnsTheVapourFractionOfItsEntropy(string major, string minor, double xminor, double P, bool v2)
        {
            var c = Create(true, v2, major, minor);
            double[] z = { 1.0 - xminor, xminor };

            MaterialStream Saturated(double vf)
            {
                var pv = c.Stream(z);
                pv.SetPressure(P);
                pv.SetTemperature(300.0);
                pv.Phases[2].Properties.molarfraction = vf;
                pv.SpecType = StreamSpec.Pressure_and_VaporFraction;
                pv.Calculate();
                Assert.That(VapourFraction(pv), Is.EqualTo(vf).Within(1e-4));
                return pv;
            }

            foreach (var vf in new[] { 0.06, 0.2, 0.5, 0.8 })
            {
                var pv = Saturated(vf);
                double s = Entropy(pv);
                double svap = (Entropy(Saturated(vf + 0.05)) - Entropy(Saturated(vf - 0.05))) / 0.1;
                double stol = Math.Max(1e-5, 0.001 * Math.Abs(svap));

                var ps = c.Stream(z);
                ps.SetPressure(P);
                ps.SetTemperature(pv.GetTemperature() - 5.0);
                ps.SetMassEntropy(s);
                ps.SpecType = StreamSpec.Pressure_and_Entropy;
                ps.Calculate();
                TestContext.WriteLine($"{major}/{minor}, v2 {v2}, vapour fraction {vf}: PV flash T {pv.GetTemperature():F4} K, S {s:F5}; PS flash T {ps.GetTemperature():F4} K, vapour fraction {VapourFraction(ps):F4}, S {Entropy(ps):F5} kJ/(kg K) (tolerance {stol:F5})");

                Assert.That(Entropy(ps), Is.EqualTo(s).Within(stol));
                Assert.That(VapourFraction(ps), Is.EqualTo(vf).Within(0.001));
            }
        }
    }
}
