using DWSIM.SharedClasses.SystemsOfUnits;
using NUnit.Framework;

namespace DWSIM.Engine.SmokeTests
{
    /// <summary>
    /// The molar flow units given as a gas volume at reference conditions convert with the molar volume of
    /// the ideal gas at the temperature and pressure of their name: R T / P, with R = 8.314462618 J/(mol.K)
    /// (NIST CODATA 2022 gives 22.413 969 54 L/mol at 273.15 K and 101.325 kPa, 22.710 954 64 L/mol at
    /// 273.15 K and 100 kPa). NC is 0 C and 1 atm; CNTP is 0 C and 1 bar, the IUPAC standard since 1982.
    /// </summary>
    [TestFixture]
    public class NormalVolumeUnitTests
    {
        private const double R = 8.314462618;
        private const double Ft3PerM3 = 35.3147;

        [TestCase("m3/h @ 0 C, 1 atm", 273.15, 101325.0, 3600.0, 1.0)]
        [TestCase("m3/h @ NC", 273.15, 101325.0, 3600.0, 1.0)]
        [TestCase("m3/d @ 0 C, 1 atm", 273.15, 101325.0, 86400.0, 1.0)]
        [TestCase("m3/d @ NC", 273.15, 101325.0, 86400.0, 1.0)]
        [TestCase("Mm3/d @ NC", 273.15, 101325.0, 86400.0, 1.0e-6)]
        [TestCase("ft3/h @ 0 C, 1 atm", 273.15, 101325.0, 3600.0, Ft3PerM3)]
        [TestCase("ft3/d @ 0 C, 1 atm", 273.15, 101325.0, 86400.0, Ft3PerM3)]
        [TestCase("m3/h @ CNTP", 273.15, 100000.0, 3600.0, 1.0)]
        [TestCase("m3/d @ CNTP", 273.15, 100000.0, 86400.0, 1.0)]
        [TestCase("m3/h @ 15.56 C, 1 atm", 288.71, 101325.0, 3600.0, 1.0)]
        [TestCase("m3/h @ 20 C, 1 atm", 293.15, 101325.0, 3600.0, 1.0)]
        public void OneMolPerSecondIsTheIdealGasVolumeAtTheConditionsOfTheUnit(string unit, double t, double p, double seconds, double scale)
        {
            double expected = R * t / p * seconds * scale;
            double shown = Converter.ConvertFromSI(unit, 1.0);
            Assert.That(shown, Is.EqualTo(expected).Within(expected * 1e-4), unit);
            Assert.That(Converter.ConvertToSI(unit, shown), Is.EqualTo(1.0).Within(1e-9), unit + " back to mol/s");
        }
    }
}
