using DWSIM.SharedClasses.SystemsOfUnits;
using NUnit.Framework;

namespace DWSIM.Engine.SmokeTests
{
    /// <summary>
    /// The size of one unit in the unit that DWSIM stores, and the way back.
    /// </summary>
    [TestFixture]
    public class UnitFactorTests
    {
        [TestCase("lbmol", 453.59237)]                    // mol
        [TestCase("ft3/lbmol", 0.0624280)]                // m3/kmol
        [TestCase("BTU/lbmol", 2.32601)]                  // kJ/kmol
        [TestCase("BTU/[lbmol.R]", 4.18681)]              // kJ/[kmol.K]
        [TestCase("lbm/[ft.s]", 1.48816)]                 // Pa.s
        [TestCase("cal/[cm.s.C]", 418.68)]                // W/[m.K]
        [TestCase("gal[US]", 0.00378541)]                 // m3
        [TestCase("gal[UK]", 0.00454609)]                 // m3
        [TestCase("kgf", 9.80665)]                        // N
        [TestCase("cm/s2", 0.01)]                         // m/s2
        [TestCase("kcal/s", 4.1868)]                      // kW
        [TestCase("ftH2O", 2989.07)]                      // Pa
        [TestCase("lbm/BTU", 0.429923)]                   // kg/kJ
        [TestCase("[kg/h]/MW", 2.777778E-07)]             // [kg/s]/kW
        [TestCase("[kg/h]/[bar^0.5]", 8.784105E-07)]      // [kg/s]/[Pa^0.5]
        [TestCase("lbmol/[lbm.h]", 0.2777778)]            // mol/[kg.s]
        [TestCase("C/atm", 9.869233E-06)]                 // K/Pa
        [TestCase("mol/cm3", 1000000.0)]                  // mol/m3
        public void ConvertsToSIAndBack(string unit, double factor)
        {
            Assert.That(Converter.ConvertToSI(unit, 1.0), Is.EqualTo(factor).Within(0.05).Percent);
            Assert.That(Converter.ConvertFromSI(unit, factor), Is.EqualTo(1.0).Within(0.05).Percent);
        }
    }
}
