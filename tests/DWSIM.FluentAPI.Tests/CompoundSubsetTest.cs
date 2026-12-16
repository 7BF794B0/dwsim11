using System;
using System.Linq;
using DWSIM.Automation.FluentAPI;
using DWSIM.Interfaces.Enums;
using PP = DWSIM.Thermodynamics.PropertyPackages;

namespace DWSIM.FluentAPI.Tests
{
    /// <summary>
    /// A Compound Subset package lets an inner package calculate some of the compounds, and the others travel as
    /// inert species in their own phase without breaking the mass and energy balances.
    /// </summary>
    internal static class CompoundSubsetTest
    {
        /// <summary>
        /// NRTL calculates water and ethanol, and methane travels in the vapor. A heater closes its energy balance,
        /// the water K-value is NRTL's at the liquid composition, and a PH stream returns the temperature of the TP
        /// stream it took its enthalpy from.
        /// </summary>
        public static void RunActivityModelWithGas()
        {
            const double Tout = 358.0;

            var fs = Flowsheet.Create("CompoundSubsetNRTL")
                .WithCompounds("Water", "Ethanol", "Methane")
                .WithPropertyPackage(PropertyPackages.CompoundSubset, pp => pp
                    .WithInnerPackage(PropertyPackages.NRTL)
                    .WithCompoundSubset("Water", "Ethanol"));

            var feed = fs.AddMaterialStream("feed").At(340.0.Kelvin(), 101325.0.Pascal());
            feed.SetCompoundMolarFlow("Water", 6.0);
            feed.SetCompoundMolarFlow("Ethanol", 3.0);
            feed.SetCompoundMolarFlow("Methane", 1.0);

            var hot = fs.AddMaterialStream("hot");
            var heater = fs.AddHeater("E-1")
                .ConnectFeed(feed, 0).ConnectProduct(hot, 0)
                .WithOutletTemperature(Tout.Kelvin());

            fs.AutoLayout();
            fs.Solve();

            var f = feed.Object;
            var h = hot.Object;

            Check(Math.Abs(h.Phases[2].Compounds["Methane"].MolarFlow.GetValueOrDefault() - 1.0) < 1e-4, "methane isn't all in the vapor");
            Check(h.Phases[3].Compounds["Methane"].MoleFraction.GetValueOrDefault() < 1e-6, "methane is in the liquid");
            Check(Math.Abs(h.GetMolarFlow() - 10.0) < 1e-6, $"outlet molar flow {h.GetMolarFlow()} mol/s, expected 10");
            Check(hot.VaporFraction > 0.15, "the subset didn't boil at the outlet temperature");

            var dH = h.GetMassEnthalpy() * h.GetMassFlow() - f.GetMassEnthalpy() * f.GetMassFlow();
            Console.WriteLine($"feed VF = {feed.VaporFraction:F5}; outlet T = {h.GetTemperature():F3} K, VF = {hot.VaporFraction:F5}; duty = {heater.HeatDutyKW:F5} kW, dH = {dH:F5} kW");
            Check(Math.Abs(dH - heater.HeatDutyKW) < 1e-6 * Math.Max(1.0, Math.Abs(dH)), $"heater energy balance: dH = {dH} kW, duty = {heater.HeatDutyKW} kW");

            //the water K-value is NRTL's at the liquid composition, with methane diluting the vapor
            var x = h.Phases[3].Compounds;
            var y = h.Phases[2].Compounds;
            var Kstream = y["Water"].MoleFraction.GetValueOrDefault() / x["Water"].MoleFraction.GetValueOrDefault();
            var fsRef = Flowsheet.Create("CompoundSubsetNRTLRef")
                .WithCompounds("Water", "Ethanol")
                .WithPropertyPackage(PropertyPackages.NRTL);
            var refStream = fsRef.AddMaterialStream("ref").At(Tout.Kelvin(), 101325.0.Pascal());
            refStream.SetCompoundMolarFlow("Water", 6.0);
            refStream.SetCompoundMolarFlow("Ethanol", 3.0);
            var refpp = (PP.PropertyPackage)fsRef.Inner.PropertyPackages.Values.Last();
            refpp.CurrentMaterialStream = refStream.Object;
            var xs = new[] { x["Water"].MoleFraction.GetValueOrDefault(), x["Ethanol"].MoleFraction.GetValueOrDefault() };
            var sum = xs.Sum();
            xs = xs.Select(v => v / sum).ToArray();
            var phiL = refpp.DW_CalcFugCoeff(xs, Tout, 101325.0, PP.State.Liquid);
            var phiV = refpp.DW_CalcFugCoeff(xs, Tout, 101325.0, PP.State.Vapor);
            var Kref = phiL[0] / phiV[0];
            refpp.CurrentMaterialStream = null;
            Console.WriteLine($"water K in the stream {Kstream:F6}, NRTL at the liquid composition {Kref:F6}");
            Check(Math.Abs(Kstream / Kref - 1.0) < 1e-3, $"water K-value {Kstream} differs from NRTL's {Kref}");

            //a PH stream at the outlet enthalpy returns the outlet temperature
            var ph = fs.AddMaterialStream("ph");
            ph.SetCompoundMolarFlow("Water", 6.0);
            ph.SetCompoundMolarFlow("Ethanol", 3.0);
            ph.SetCompoundMolarFlow("Methane", 1.0);
            ph.Object.SetPressure(101325.0);
            ph.Object.SetMassEnthalpy(h.GetMassEnthalpy());
            ph.Object.SpecType = StreamSpec.Pressure_and_Enthalpy;
            ph.Object.Calculate();
            Console.WriteLine($"PH stream at the outlet enthalpy: T = {ph.Object.GetTemperature():F4} K");
            Check(Math.Abs(ph.Object.GetTemperature() - Tout) < 0.05, $"PH stream temperature {ph.Object.GetTemperature()} K, expected {Tout} K");
        }

        /// <summary>
        /// Steam Tables calculates water, and nitrogen and methane travel in the vapor. Cooling condenses part of the
        /// water and leaves the gas saturated with it, and a vapor fraction specification counts the gases in the vapor.
        /// </summary>
        public static void RunSteamTablesWithGases()
        {
            var fs = Flowsheet.Create("CompoundSubsetSteam")
                .WithCompounds("Water", "Nitrogen", "Methane")
                .WithPropertyPackage(PropertyPackages.CompoundSubset, pp => pp
                    .WithInnerPackage(PropertyPackages.SteamTables)
                    .WithCompoundSubset("Water"));

            var feed = fs.AddMaterialStream("feed").At(450.0.Kelvin(), 200000.0.Pascal());
            feed.SetCompoundMolarFlow("Water", 10.0);
            feed.SetCompoundMolarFlow("Nitrogen", 0.5);
            feed.SetCompoundMolarFlow("Methane", 0.5);

            var cold = fs.AddMaterialStream("cold");
            var heater = fs.AddHeater("E-1")
                .ConnectFeed(feed, 0).ConnectProduct(cold, 0)
                .WithOutletTemperature(350.0.Kelvin());

            fs.AutoLayout();
            fs.Solve();

            var f = feed.Object;
            var c = cold.Object;
            var dH = c.GetMassEnthalpy() * c.GetMassFlow() - f.GetMassEnthalpy() * f.GetMassFlow();
            var yw = c.Phases[2].Compounds["Water"].MoleFraction.GetValueOrDefault();
            Console.WriteLine($"feed VF = {feed.VaporFraction:F5}; cold VF = {cold.VaporFraction:F5}, water in the vapor {yw:F5}; duty = {heater.HeatDutyKW:F4} kW, dH = {dH:F4} kW");

            Check(Math.Abs(feed.VaporFraction - 1.0) < 1e-9, "the feed isn't all vapor");
            Check(Math.Abs(c.Phases[2].Compounds["Nitrogen"].MolarFlow.GetValueOrDefault() - 0.5) < 1e-4, "nitrogen isn't all in the vapor");
            //the gas leaves saturated: the partial pressure of water is its vapor pressure at 350 K (41.7 kPa)
            Check(Math.Abs(yw * 200000.0 - 41682.0) < 300.0, $"water partial pressure {yw * 200000.0} Pa, expected about 41.7 kPa");
            Check(Math.Abs(heater.HeatDutyKW - dH) < 1e-6 * Math.Abs(dH), $"heater duty {heater.HeatDutyKW} kW differs from dH {dH} kW");

            //half of the stream in the vapor: the gases go there, and water evaporates into them
            var pvf = fs.AddMaterialStream("pvf");
            pvf.SetCompoundMolarFlow("Water", 10.0);
            pvf.SetCompoundMolarFlow("Nitrogen", 0.5);
            pvf.SetCompoundMolarFlow("Methane", 0.5);
            pvf.Object.SetPressure(200000.0);
            pvf.Object.SpecType = StreamSpec.Pressure_and_VaporFraction;
            pvf.Object.Phases[2].Properties.molarfraction = 0.5;
            pvf.Object.Calculate();
            var T = pvf.Object.GetTemperature();
            var ywp = pvf.Object.Phases[2].Compounds["Water"].MoleFraction.GetValueOrDefault();
            Console.WriteLine($"PVF stream: T = {T:F3} K, VF = {pvf.VaporFraction:F6}, water in the vapor {ywp:F5}");
            Check(Math.Abs(pvf.VaporFraction - 0.5) < 1e-6, $"PVF stream vapor fraction {pvf.VaporFraction}, expected 0.5");
            Check(Math.Abs(ywp - 4.5 / 5.5) < 1e-3, $"water in the vapor {ywp}, expected 4.5/5.5");
            Check(T > 383.0 && T < 390.0, $"PVF stream temperature {T} K, expected the boiling point of water at 1.64 bar (386.6 K)");
        }

        /// <summary>
        /// A rigorous column runs on a Compound Subset package: NRTL calculates water and ethanol, and glycerol, outside
        /// the subset, leaves through the bottoms. The column closes its mass and energy balances.
        /// </summary>
        public static void RunColumn()
        {
            var fs = Flowsheet.Create("CompoundSubsetColumn")
                .WithCompounds("Water", "Ethanol", "Glycerol")
                .WithPropertyPackage(PropertyPackages.CompoundSubset, pp => pp
                    .WithInnerPackage(PropertyPackages.NRTL)
                    .WithCompoundSubset("Water", "Ethanol")
                    .WithExcludedCompoundPhase("Glycerol", PP.ExcludedCompoundPhase.Liquid));

            var feed = fs.AddMaterialStream("feed")
                .WithTemperature(300.Kelvin())
                .SetCompoundMolarFlow("Water", 50.0)
                .SetCompoundMolarFlow("Ethanol", 50.0)
                .SetCompoundMolarFlow("Glycerol", 2.0);

            var distillate = fs.AddMaterialStream("distillate");
            var bottoms = fs.AddMaterialStream("bottoms");
            var condDuty = fs.AddEnergyStream("cond duty");
            var rebDuty = fs.AddEnergyStream("reb duty");

            fs.AddDistillationColumn("T-101")
                .WithNumberOfStages(20)
                .WithFeed(feed, 10)
                .WithDistillate(distillate)
                .WithBottoms(bottoms)
                .WithCondenserDuty(condDuty)
                .WithReboilerDuty(rebDuty)
                .WithCondenserSpec("Reflux Ratio", 2.0, "")
                .WithReboilerSpec("Product Molar Flow Rate", 77.0, "mol/s")
                .WithTopPressure(101325.0.Pascal())
                .WithColumnPressureDrop(0.0.Pascal());

            fs.AutoLayout();
            fs.Solve();

            var D = distillate.Object;
            var B = bottoms.Object;
            var glyBottoms = B.Phases[0].Compounds["Glycerol"].MolarFlow.GetValueOrDefault();
            var massIn = feed.Object.GetMassFlow();
            var massOut = D.GetMassFlow() + B.GetMassFlow();
            var hIn = feed.Object.GetMassEnthalpy() * massIn;
            var hOut = D.GetMassEnthalpy() * D.GetMassFlow() + B.GetMassEnthalpy() * B.GetMassFlow();
            var energyGap = hIn + rebDuty.EnergyFlowKW - condDuty.EnergyFlowKW - hOut;
            Console.WriteLine($"distillate {distillate.MolarFlowMolPerSecond:F4} mol/s, ethanol {distillate.OverallMoleFraction("Ethanol"):F4}; glycerol in the bottoms {glyBottoms:F6} mol/s");
            Console.WriteLine($"condenser {condDuty.EnergyFlowKW:F3} kW, reboiler {rebDuty.EnergyFlowKW:F3} kW, energy balance gap {energyGap:F4} kW");

            Check(Math.Abs(glyBottoms - 2.0) < 1e-4, $"glycerol in the bottoms {glyBottoms} mol/s, expected 2");
            Check(Math.Abs(massIn - massOut) < 1e-6 * massIn, $"mass balance: in {massIn}, out {massOut}");
            Check(distillate.OverallMoleFraction("Ethanol") > 0.6, "the column didn't separate ethanol");
            Check(Math.Abs(energyGap) < 1e-3 * Math.Abs(rebDuty.EnergyFlowKW), $"energy balance gap {energyGap} kW");
        }

        /// <summary>The package keeps its inner package, its subset and the phases of the other compounds when it is saved and loaded.</summary>
        public static void RunPersistence()
        {
            var fs = Flowsheet.Create("CompoundSubsetSave")
                .WithCompounds("Water", "Ethanol", "Methane")
                .WithPropertyPackage(PropertyPackages.CompoundSubset, pp => pp
                    .WithInnerPackage(PropertyPackages.NRTL)
                    .WithCompoundSubset("Water", "Ethanol")
                    .WithExcludedCompoundPhase("Methane", PP.ExcludedCompoundPhase.Liquid));
            var subset = (PP.CompoundSubsetPropertyPackage)fs.Inner.PropertyPackages.Values.Last();

            var clone = (PP.CompoundSubsetPropertyPackage)subset.Clone();
            Check(clone.InnerPackage is PP.NRTLPropertyPackage, "the inner package was lost on save and load");
            Check(clone.CompoundSubset.SequenceEqual(new[] { "Water", "Ethanol" }), "the subset compounds changed on save and load");
            Check(clone.ExcludedCompoundPhases.TryGetValue("Methane", out var ph) && ph == PP.ExcludedCompoundPhase.Liquid, "the phase of methane was lost on save and load");
        }

        private static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception(message);
        }
    }
}
