using System;
using System.Collections.Generic;
using DWSIM.Automation.FluentAPI;
using DWSIM.Interfaces.Enums;

namespace DWSIM.FluentAPI.Tests
{
    /// <summary>
    /// The PH flash meets its enthalpy specification just above the bubble point of water and ethanol on
    /// NRTL, where the enthalpy rises some 200 kJ/kg per kelvin and a few millikelvin cost almost a kJ/kg.
    /// </summary>
    internal static class NrtlPhFlashTest
    {
        /// <summary>A heater that adds 50 kW to a liquid feed raises its enthalpy flow by 50 kW.</summary>
        public static void RunHeater()
        {
            var fs = Flowsheet.Create("NrtlPhHeater")
                .WithCompounds("Water", "Ethanol")
                .WithPropertyPackage(PropertyPackages.NRTL);

            var feed = fs.AddMaterialStream("feed").At(350.0.Kelvin(), 101325.0.Pascal());
            feed.SetCompoundMolarFlow("Water", 6.0);
            feed.SetCompoundMolarFlow("Ethanol", 3.0);
            var hot = fs.AddMaterialStream("hot");
            fs.AddHeater("E-1").ConnectFeed(feed, 0).ConnectProduct(hot, 0).WithHeatAdded(50.0.Kilowatts());

            fs.AutoLayout();
            fs.Solve();

            var f = feed.Object;
            var h = hot.Object;
            var dH = h.GetMassEnthalpy() * h.GetMassFlow() - f.GetMassEnthalpy() * f.GetMassFlow();
            Console.WriteLine($"outlet T = {h.GetTemperature():F4} K, VF = {hot.VaporFraction:F5}, dH = {dH:F5} kW");
            if (Math.Abs(dH - 50.0) > 0.01)
                throw new Exception($"the heater adds 50 kW, but the enthalpy flow rises by {dH} kW");
        }

        /// <summary>
        /// A PH stream at the enthalpy of a TP stream returns its temperature and its enthalpy, from the
        /// liquid through the two-phase region to the vapor.
        /// </summary>
        public static void RunRoundTrips()
        {
            var fs = Flowsheet.Create("NrtlPhRoundTrips")
                .WithCompounds("Water", "Ethanol")
                .WithPropertyPackage(PropertyPackages.NRTL);

            var tp = fs.AddMaterialStream("tp");
            tp.SetCompoundMolarFlow("Water", 6.0);
            tp.SetCompoundMolarFlow("Ethanol", 3.0);
            var ph = fs.AddMaterialStream("ph");
            ph.SetCompoundMolarFlow("Water", 6.0);
            ph.SetCompoundMolarFlow("Ethanol", 3.0);

            var errors = new List<string>();
            double worst = 0.0;
            for (double T = 352.0; T <= 365.0; T += 0.5)
            {
                tp.Object.SetTemperature(T);
                tp.Object.SetPressure(101325.0);
                tp.Object.SpecType = StreamSpec.Temperature_and_Pressure;
                tp.Object.Calculate();
                var H = tp.Object.GetMassEnthalpy();

                ph.Object.SetPressure(101325.0);
                ph.Object.SetMassEnthalpy(H);
                ph.Object.SetTemperature(350.0);
                ph.Object.SpecType = StreamSpec.Pressure_and_Enthalpy;
                ph.Object.Calculate();

                var dH = ph.Object.GetMassEnthalpy() - H;
                var dT = ph.Object.GetTemperature() - T;
                worst = Math.Max(worst, Math.Abs(dH));
                Console.WriteLine($"T {T:F2} K, VF {tp.VaporFraction:F5}: PH returns T {ph.Object.GetTemperature():F5} K, H error {dH:F5} kJ/kg");
                if (Math.Abs(dH) > 0.05 || Math.Abs(dT) > 0.001)
                    errors.Add($"at {T} K the PH stream returns T {ph.Object.GetTemperature()} K and misses the enthalpy by {dH} kJ/kg");
            }
            Console.WriteLine($"largest enthalpy error {worst:G3} kJ/kg");
            if (errors.Count > 0) throw new Exception(string.Join("; ", errors));
        }
    }
}
