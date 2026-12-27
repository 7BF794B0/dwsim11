//    The shell-and-tube rating when the LMTD correction factor F doesn't exist for the shells at the
//    temperatures it converges on (https://github.com/DanWBR/dwsim11/issues/185): 50 t/h of 8 wt %
//    ethanol in water at 32 C heated by 45 t/h of water at 109 C, NRTL, shells in series.

using System;
using DWSIM.Automation.FluentAPI;
using DWSIM.GlobalSettings;
using DWSIM.Thermodynamics.Streams;
using HeatExchangerCalcMode = DWSIM.UnitOperations.UnitOperations.HeatExchangerCalcMode;
using NUnit.Framework;

namespace DWSIM.Engine.SmokeTests
{
    [TestFixture]
    public class ShellAndTubeCorrectionFactorTests
    {
        [OneTimeSetUp]
        public void Setup()
        {
            Settings.AutomationMode = true;
            Settings.InspectorEnabled = false;
            Settings.CultureInfo = "en";
        }

        [TestCase(4, 150, true)]
        [TestCase(4, 60, false)]
        public void RatingRejectsOutletsThatTheShellsCannotReach(int shells, int tubes, bool expectError)
        {
            var fs = Flowsheet.Create().WithCompounds("Ethanol", "Water").WithPropertyPackage(PropertyPackages.NRTL);
            var hot = fs.AddMaterialStream("Hot in").At(109.0.Celsius(), 3.0.Bar()).WithMassFlow(45000.0.KgPerHour())
                .WithComposition(c => c.Mass("Ethanol", 0.0002).Mass("Water", 0.9998));
            var cold = fs.AddMaterialStream("Cold in").At(32.0.Celsius(), 4.0.Bar()).WithMassFlow(50000.0.KgPerHour())
                .WithComposition(c => c.Mass("Ethanol", 0.08).Mass("Water", 0.92));
            var hotOut = fs.AddMaterialStream("Hot out");
            var coldOut = fs.AddMaterialStream("Cold out");
            var hx = fs.AddHeatExchanger("E-1").ConnectFeed(hot, 0).ConnectProduct(hotOut, 0)
                .ConnectFeed(cold, 1).ConnectProduct(coldOut, 1)
                .WithCalculationMode(HeatExchangerCalcMode.ShellandTube_Rating).Object;
            var st = hx.STProperties;
            st.Shell_NumberOfShellsInSeries = shells;
            st.Shell_NumberOfPasses = 1;
            st.Shell_Di = 396.0;
            st.Shell_BaffleCut = 25.0;
            st.Shell_BaffleSpacing = 450.0;
            st.Tube_Di = 15.75;
            st.Tube_De = 19.05;
            st.Tube_Length = 6.096;
            st.Tube_Pitch = 23.81;
            st.Tube_Layout = 0;
            st.Tube_PassesPerShell = 2;
            st.Tube_NumberPerShell = tubes;
            st.Tube_Fluid = 1;
            st.Shell_Fluid = 0;

            string message = "";
            try { fs.Solve(); }
            catch (FlowsheetSolveException ex) { message = ex.Message; }

            var tc1 = ((MaterialStream)cold.Object).GetTemperature();
            var th1 = ((MaterialStream)hot.Object).GetTemperature();
            var tc2 = ((MaterialStream)coldOut.Object).GetTemperature();
            var th2 = ((MaterialStream)hotOut.Object).GetTemperature();
            TestContext.WriteLine("{0} shells, {1} tubes: cold out {2:F2} K, hot out {3:F2} K, F {4:F3}, error: {5}",
                                  shells, tubes, tc2, th2, hx.LMTD_F, message);

            if (expectError)
            {
                Assert.That(message, Does.Contain("The LMTD correction factor F doesn't exist"));
                return;
            }

            Assert.That(message, Is.Empty);
            // F of the shells in series from the outlet temperatures of the result (hot fluid in the tubes).
            double r = (tc1 - tc2) / (th2 - th1), p = (th2 - th1) / (tc1 - th1);
            double alpha = Math.Pow((1 - r * p) / (1 - p), 1.0 / shells);
            double s = (alpha - 1) / (alpha - r);
            double root = Math.Sqrt(r * r + 1);
            double f = root * Math.Log((1 - s) / (1 - r * s)) /
                       ((r - 1) * Math.Log((2 - s * (r + 1 - root)) / (2 - s * (r + 1 + root))));
            Assert.That(double.IsNaN(f), Is.False);
            Assert.That(hx.LMTD_F, Is.EqualTo(f).Within(0.02));
        }
    }
}
