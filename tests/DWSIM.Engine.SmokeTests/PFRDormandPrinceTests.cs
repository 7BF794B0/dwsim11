//    Dormand-Prince RK45, internal solver 4 of the plug flow reactor.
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
using System.Xml.Linq;
using DWSIM.GlobalSettings;
using DWSIM.Thermodynamics.Streams;
using DWSIM.UnitOperations.Reactors;
using NUnit.Framework;

namespace DWSIM.Engine.SmokeTests
{
    [TestFixture]
    public class PFRDormandPrinceTests
    {
        [OneTimeSetUp]
        public void RegisterPropertyPackages()
        {
            Settings.AutomationMode = true;
            Settings.InspectorEnabled = false;
            Settings.CultureInfo = "en";
            FlowsheetBase.FlowsheetBase.AddPropPacks();
        }

        // y' = -y from 1 at x = 0: y(2) = exp(-2).
        [Test]
        public void ExponentialDecayMatchesTheExactSolution()
        {
            var states = DormandPrince45.Integrate((x, y) => new[] { -y[0] }, 0.0, new[] { 1.0 }, 2.0,
                                                   0.01, 1e-10, 0.5, 1e-8, 1e-10);
            Assert.That(states.First()[0], Is.EqualTo(1.0));
            Assert.That(states.Last()[0], Is.EqualTo(Math.Exp(-2.0)).Within(1e-7));
        }

        // y'' = -y as y = (sin, cos): after 2 pi the state comes back to (0, 1), and the steps adapt.
        [Test]
        public void OscillatorReturnsToItsStartAfterOnePeriod()
        {
            var states = DormandPrince45.Integrate((x, y) => new[] { y[1], -y[0] }, 0.0, new[] { 0.0, 1.0 }, 2 * Math.PI,
                                                   0.001, 1e-10, 1.0, 1e-9, 1e-12);
            Assert.That(states.Last()[0], Is.EqualTo(0.0).Within(1e-6));
            Assert.That(states.Last()[1], Is.EqualTo(1.0).Within(1e-6));
            Assert.That(states.Count, Is.GreaterThan(10));
        }

        // An interval of zero length returns the initial state only.
        [Test]
        public void EmptyIntervalReturnsTheInitialState()
        {
            var states = DormandPrince45.Integrate((x, y) => new[] { 1.0 }, 1.0, new[] { 3.0 }, 1.0, 0.1, 1e-10, 1.0);
            Assert.That(states.Count, Is.EqualTo(1));
            Assert.That(states[0][0], Is.EqualTo(3.0));
        }

        // The reactor of issue #152 gives the same outlet with solver 4 as with the default solver 0.
        [Test]
        public void ReactorOutletMatchesTheDefaultSolver()
        {
            var folder = TestContext.CurrentContext.TestDirectory;
            while (folder != null && !Directory.Exists(Path.Combine(folder, "tests", "flowsheets")))
                folder = Path.GetDirectoryName(folder);
            Assert.That(folder, Is.Not.Null, "could not find tests/flowsheets above the test directory");

            double[] Solve(int solver)
            {
                var flowsheet = new DWSIM.DynamicRunner.Flowsheet(null, null);
                flowsheet.Init();
                flowsheet.LoadFromXML(XDocument.Load(Path.Combine(folder, "tests", "flowsheets", "PFRLiquidPhaseGasLiquidFeed.dwxml")));
                var pfr = flowsheet.SimulationObjects.Values.OfType<Reactor_PFR>().Single();
                pfr.InternalSolver = solver;
                var errors = flowsheet.SolveFlowsheet2();
                Assert.That(errors, Is.Empty, string.Join("; ", errors.Select(e => e.Message)));
                var outlet = (MaterialStream)flowsheet.SimulationObjects.Values.Single(o => o.GraphicObject.Tag == "out");
                return outlet.Phases[0].Compounds.Values.Select(c => c.MolarFlow.GetValueOrDefault()).ToArray();
            }

            var reference = Solve(0);
            var rk45 = Solve(4);
            var total = reference.Sum();
            for (int i = 0; i < reference.Length; i++)
                Assert.That(rk45[i], Is.EqualTo(reference[i]).Within(1e-4 * total), $"compound {i}");
        }
    }
}
