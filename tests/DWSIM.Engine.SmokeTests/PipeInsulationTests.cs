//    Pipe with an estimated heat transfer coefficient: the insulation layer against the conduction through a cylinder.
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
using DWSIM.Automation.FluentAPI;
using DWSIM.GlobalSettings;
using DWSIM.UnitOperations.UnitOperations.Auxiliary.Pipe;
using NUnit.Framework;
using Pipe = DWSIM.UnitOperations.UnitOperations.Pipe;

namespace DWSIM.Engine.SmokeTests
{
    /// <summary>
    /// The heat lost through the insulation of a pipe is the conduction through a cylindrical layer,
    /// Q = 2.pi.k.L.dT / ln(r2/r1) (Incropera et al., Fundamentals of Heat and Mass Transfer, Table 3.3), and the
    /// coefficient that DWSIM reports is referred to the outside area of the pipe, pi.DE.L, as a typed one is.
    /// </summary>
    [TestFixture]
    public class PipeInsulationTests
    {
        [OneTimeSetUp]
        public void Setup()
        {
            Settings.AutomationMode = true;
            Settings.InspectorEnabled = false;
            Settings.CultureInfo = "en";
        }

        // Pipes A and B in DanWBR/dwsim11#203 carry 5000 kg/h of water through 100 m of DN65 pipe.
        [TestCase(1)]
        [TestCase(10)]
        [TestCase(20)]
        public void InsulationLossIsTheConductionThroughACylinder(int increments)
        {
            const double outsideInches = 2.875, De = outsideInches * 0.0254;
            const double thickness = 0.050, k = 0.045, L = 100.0, Tin = 353.15, Tamb = 303.15;
            var fs = Flowsheet.Create("PipeInsulation")
                .WithCompounds("Water")
                .WithPropertyPackage(PropertyPackages.SteamTables);
            var feed = fs.AddMaterialStream("feed").At(Tin.Kelvin(), 301325.0.Pascal()).WithMassFlow(5000.0.KgPerHour())
                .WithComposition(cb => cb.Mass("Water", 1.0));
            var outlet = fs.AddMaterialStream("out");
            var pipe = fs.AddPipe("LINE").ConnectFeed(feed, 0).ConnectProduct(outlet, 0);
            var prof = pipe.HydraulicProfile;
            prof.Sections.Clear();
            prof.Sections.Add(1, new PipeSection
            {
                Indice = 1, TipoSegmento = "Straight Tube Section", Quantidade = 1, Incrementos = increments,
                Material = "Stainless Steel", Comprimento = L, DE = outsideInches, DI = 2.635
            });
            prof.Status = PipeEditorStatus.OK;
            var th = pipe.ThermalProfile;
            th.TipoPerfil = ThermalEditorDefinitions.ThermalProfileType.Estimar_CGTC;
            th.Temp_amb_estimar = Tamb;
            th.Incluir_isolamento = true;
            th.Incluir_paredes = false;
            th.Incluir_cti = false;
            th.Incluir_cte = false;
            th.Espessura = thickness;
            th.Condtermica = k;
            Assert.That(fs.TrySolve(), Is.Empty);

            double lnr = Math.Log((De + 2 * thickness) / De);
            double uExpected = 2 * k / (De * lnr);
            var results = prof.Sections[1].Results;
            Assert.That(results, Is.Not.Empty);
            double tMean = (Tin + outlet.Object.GetTemperature()) / 2;
            double qExpected = 2 * Math.PI * k * L * (Tamb - tMean) / lnr / 1000.0;
            double q = pipe.Object.DeltaQ.GetValueOrDefault();
            TestContext.Out.WriteLine($"U = {results[0].HTC_insulation:F4} W/m2.K, Q = {q:F4} kW (expected {qExpected:F4})");
            Assert.That(q, Is.EqualTo(qExpected).Within(2e-3 * Math.Abs(qExpected)));
            foreach (var r in results)
            {
                Assert.That(r.HTC_insulation, Is.EqualTo(uExpected).Within(1e-9 * uExpected));
                Assert.That(r.HTC, Is.EqualTo(uExpected).Within(1e-9 * uExpected));
                // With only the insulation present, its two sides are at the fluid and ambient temperatures.
                Assert.That(r.Internal_Temperature, Is.InRange(Tamb, Tin));
                Assert.That(r.Wall_Temperature, Is.EqualTo(r.Internal_Temperature));
                Assert.That(r.Insulation_Temperature, Is.EqualTo(Tamb).Within(0.02));
            }

            // Pipe B in #203 specifies the same coefficient directly on the bare pipe's outside area.
            th.TipoPerfil = ThermalEditorDefinitions.ThermalProfileType.Definir_CGTC;
            th.Temp_amb_definir = Tamb;
            th.CGTC_Definido = 1.429; // rounded as in the attached flowsheet
            Assert.That(fs.TrySolve(), Is.Empty);
            Assert.That(prof.Sections[1].Results[0].HTC, Is.EqualTo(1.429));
            Assert.That(pipe.Object.DeltaQ, Is.EqualTo(q).Within(0.0005));
        }

        [TestCase(0)] // air
        [TestCase(1)] // water
        [TestCase(4)] // dry soil
        public void ChangingTheReferenceAreaPreservesEachFilmConductance(int medium)
        {
            const double di = 0.06, de = 0.073, thickness = 0.05, dout = de + 2 * thickness;
            var pipe = new Pipe();
            var th = pipe.ThermalProfile;
            th.Meio = medium;
            th.Velocidade = 2.0; // m/s in a fluid, burial depth in m in soil
            th.Espessura = thickness;
            th.Condtermica = 0.045;
            var section = new PipeSection { Material = "PVC" };
            double[] Coefficients(double inner, double outer, bool insulated) =>
                pipe.CalcOverallHeatTransferCoefficient(section, section.Material, 1, 100, inner, outer, 0,
                    353.15, 303.15, 0, 1.5, 4.2, 0, 0.62, 0, 0.0006, 0, 985, 0,
                    hinterno: true, isolamento: insulated, parede: false, hexterno: true);

            // Measure each coefficient at its own surface. The product h * pi * D * L must be unchanged.
            double hi = Coefficients(di, di, false)[1];
            double he = Coefficients(dout, dout, false)[4];
            var u = Coefficients(di, de, true);
            Assert.That(u[1] * de, Is.EqualTo(hi * di).Within(1e-9));
            Assert.That(u[4] * de, Is.EqualTo(he * dout).Within(1e-9));
        }
    }
}
