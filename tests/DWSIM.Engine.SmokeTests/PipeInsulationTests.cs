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
using System.Linq;
using DWSIM.Automation.FluentAPI;
using DWSIM.GlobalSettings;
using DWSIM.UnitOperations.UnitOperations.Auxiliary.Pipe;
using NUnit.Framework;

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

        // 100 m of DN65 pipe (73.0 mm OD), 50 mm of insulation with k = 0.045 W/(m.K), water at 80 C and 3 bar (0.5 kg/s),
        // ambient at 30 C, only the insulation included (DanWBR/dwsim11#203)
        [TestCase(1)]
        [TestCase(20)]
        public void InsulationLossIsTheConductionThroughACylinder(int increments)
        {
            const double De = 0.0730, esp = 0.050, k = 0.045, L = 100.0, Tin = 353.15, Tamb = 303.15;
            var fs = Flowsheet.Create("PipeInsulation")
                .WithCompounds("Water")
                .WithPropertyPackage(PropertyPackages.SteamTables);
            var feed = fs.AddMaterialStream("feed").At(Tin.Kelvin(), 3e5.Pascal()).WithMassFlow(0.5.KgPerSecond())
                .WithComposition(cb => cb.Mass("Water", 1.0));
            var outlet = fs.AddMaterialStream("out");
            var pipe = fs.AddPipe("LINE").ConnectFeed(feed, 0).ConnectProduct(outlet, 0);
            var prof = pipe.HydraulicProfile;
            prof.Sections.Clear();
            prof.Sections.Add(1, new PipeSection
            { Indice = 1, TipoSegmento = "Straight Tube", Quantidade = 1, Incrementos = increments, Material = "CarbonSteel", Comprimento = L, Elevacao = 0.0, DE = De / 0.0254, DI = 0.0627 / 0.0254 });
            prof.Status = PipeEditorStatus.OK;
            var th = pipe.ThermalProfile;
            th.TipoPerfil = ThermalEditorDefinitions.ThermalProfileType.Estimar_CGTC;
            th.Temp_amb_estimar = Tamb;
            th.Incluir_isolamento = true;
            th.Incluir_paredes = false;
            th.Incluir_cti = false;
            th.Incluir_cte = false;
            th.Espessura = esp;
            th.Condtermica = k;
            Assert.That(fs.TrySolve(), Is.Empty);

            double lnr = Math.Log((De + 2 * esp) / De);
            double uExpected = 2 * k / (De * lnr);
            var results = prof.Sections.Values.SelectMany(s => s.Results).ToList();
            Assert.That(results, Is.Not.Empty);
            foreach (var r in results)
            {
                Assert.That(r.HTC_insulation, Is.EqualTo(uExpected).Within(1e-9 * uExpected));
                // only the insulation is included, so its outer surface sits at the ambient temperature; the
                // cell's heat follows the exponential profile, its fluid temperature is the arithmetic mean
                Assert.That(r.Insulation_Temperature, Is.EqualTo(Tamb).Within(0.02));
            }

            double tMean = (Tin + outlet.Object.GetTemperature()) / 2;
            double qExpected = 2 * Math.PI * k * L * (Tamb - tMean) / lnr / 1000.0;
            double q = pipe.Object.DeltaQ.GetValueOrDefault();
            TestContext.Out.WriteLine($"{increments} increments: U = {results[0].HTC_insulation:F4} W/m2.K (expected {uExpected:F4}), Q = {q:F4} kW (expected {qExpected:F4})");
            Assert.That(q, Is.EqualTo(qExpected).Within(2e-3 * Math.Abs(qExpected)));
        }
    }
}
