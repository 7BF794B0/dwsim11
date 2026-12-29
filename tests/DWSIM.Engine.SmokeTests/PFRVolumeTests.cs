using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using DWSIM.Automation.FluentAPI;
using DWSIM.GlobalSettings;
using DWSIM.Interfaces;
using DWSIM.Interfaces.Enums;
using DWSIM.Localization;
using DWSIM.Thermodynamics.Streams;
using DWSIM.UnitOperations.Reactors;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.OdeSolvers;
using NUnit.Framework;

namespace DWSIM.Engine.SmokeTests
{
    [TestFixture]
    public class PFRVolumeTests
    {
        private const double ButaneRate = 8.0 / 7.0;

        [OneTimeSetUp]
        public void Setup()
        {
            Settings.AutomationMode = true;
            Settings.InspectorEnabled = false;
            Settings.CultureInfo = "en";
        }

        [Test]
        public void SolverLimitsBelongToEachReactorAndOlderFilesKeepTheDefaults()
        {
            static (int, int, int, int) Limits(Reactor_PFR reactor) =>
                (reactor.MaximumOdeSolverCalls, reactor.MaximumConsecutiveRejections,
                    reactor.MaximumTemperatureIterations, reactor.MaximumStalledTemperatureIterations);

            var saved = new Reactor_PFR
            {
                MaximumOdeSolverCalls = 20000,
                MaximumConsecutiveRejections = 5,
                MaximumTemperatureIterations = 300,
                MaximumStalledTemperatureIterations = 12
            };
            var data = saved.SaveData();
            var loaded = new Reactor_PFR();
            loaded.LoadData(data);
            Assert.That(Limits(loaded), Is.EqualTo((20000, 5, 300, 12)));

            data.RemoveAll(e => e.Name.LocalName is nameof(Reactor_PFR.MaximumOdeSolverCalls)
                or nameof(Reactor_PFR.MaximumConsecutiveRejections) or nameof(Reactor_PFR.MaximumTemperatureIterations)
                or nameof(Reactor_PFR.MaximumStalledTemperatureIterations));
            var legacy = new Reactor_PFR();
            legacy.LoadData(data);
            Assert.That(Limits(legacy), Is.EqualTo((10000, 30, 100000, 100)));
            Assert.That(Limits(loaded), Is.EqualTo(Limits(saved)));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void SolverLimitsMustBePositive(int value)
        {
            var pfr = new Reactor_PFR();
            Assert.Throws<ArgumentOutOfRangeException>(() => pfr.MaximumOdeSolverCalls = value);
            Assert.Throws<ArgumentOutOfRangeException>(() => pfr.MaximumConsecutiveRejections = value);
            Assert.Throws<ArgumentOutOfRangeException>(() => pfr.MaximumTemperatureIterations = value);
            Assert.Throws<ArgumentOutOfRangeException>(() => pfr.MaximumStalledTemperatureIterations = value);
        }

        // Radau can reach its minimum step when depletion coincides with the end
        // of a trial, either after subdivision (1.6) or on the original step (2.0).
        [TestCase(0, 0.01, 1.6)]
        [TestCase(0, 0.01, 2.0)]
        [TestCase(0, 0.25)]
        [TestCase(1, 0.25)]
        [TestCase(2, 0.25)]
        [TestCase(3, 0.25)]
        [TestCase(4, 0.25)]
        [TestCase(4, 0.01)]
        [TestCase(4, 0.3)]
        // Rapid depletion can cause 30 rejections in one segment with accepted steps in between.
        [TestCase(1, 0.25, 300.0)]
        [TestCase(4, 1.0, 100.0)]
        public void DepletingOneReactantStillIntegratesTheOtherOverTheWholeVolume(
            int solver, double step, double butaneRate = ButaneRate)
        {
            var (fs, pfr) = CreateReactor(step, butaneRate);
            pfr.InternalSolver = solver;
            fs.Solve();
            AssertVolumeBalance(fs, pfr, step, butaneRate);
        }

        // Depletion in the third segment used to add extra steps to the reactor
        // profile, eventually indexing past the end of the co-current coolant array.
        [TestCase(0, HeatExchangeCoolantMode.CoCurrent)]
        [TestCase(4, HeatExchangeCoolantMode.CoCurrent)]
        [TestCase(4, HeatExchangeCoolantMode.CounterCurrent)]
        public void ReactionRetriesKeepTheCoolantOnTheReactorGrid(int solver, HeatExchangeCoolantMode coolantMode)
        {
            const double step = 0.3;
            var (fs, pfr) = CreateReactor(step, ButaneRate);
            pfr.InternalSolver = solver;
            pfr.ReactorOperationMode = OperationMode.HeatExchange;
            pfr.HeatExchangeCoolantFlowDirection = coolantMode;
            pfr.OverallHeatTransferCoefficient = 20.0;
            pfr.CoolantInletTemperature = 600.0;
            pfr.CoolantMassFlowRate = 0.5;
            pfr.CoolantSpecificHeat = 4000.0;
            fs.Solve();

            AssertVolumeBalance(fs, pfr, step, ButaneRate);
            Assert.That(pfr.points, Has.Count.EqualTo(pfr.Profile.Count));
            double coolantDuty = pfr.CoolantMassFlowRate * pfr.CoolantSpecificHeat
                * (pfr.CoolantInletTemperature - pfr.CoolantOutletTemperature) / 1000.0;
            Assert.That(pfr.DeltaQ, Is.GreaterThan(0.0));
            Assert.That(coolantDuty, Is.EqualTo(pfr.DeltaQ).Within(1e-10));
        }

        [TestCase(2, 0.25, true)]
        [TestCase(4, 0.25, false)]
        [TestCase(2, 0.3, false)]
        [TestCase(4, 0.3, true)]
        public void ExternalRungeKuttaIntegratesTheWholeVolume(int order, double step, bool endpointOnly)
        {
            var solver = new ExternalSolver((f, y0, x0, dx, xf, report) =>
            {
                var initial = Vector<double>.Build.DenseOfArray(y0);
                Vector<double> Rate(double x, Vector<double> y) => Vector<double>.Build.DenseOfArray(f(x, y.ToArray()));
                int count = 1 + (int)Math.Round((xf - x0) / dx);
                var states = order == 2
                    ? RungeKutta.SecondOrder(initial, x0, xf, count, Rate)
                    : RungeKutta.FourthOrder(initial, x0, xf, count, Rate);

                if (endpointOnly)
                {
                    report(xf, states[^1].ToArray());
                    return;
                }

                // A solver may integrate in place and reuse its callback buffer.
                // Repeated addition can put the last x a few ulps away from xf.
                double x = x0;
                foreach (var state in states)
                {
                    for (int i = 0; i < y0.Length; i++) y0[i] = state[i];
                    report(x, y0);
                    x += dx;
                }
                Array.Fill(y0, double.NaN);
            });
            var (fs, pfr) = CreateReactor(step, ButaneRate, solver);
            fs.Solve();

            Assert.That(solver.Calls, Is.GreaterThanOrEqualTo(Math.Ceiling(1.0 / step)));
            AssertVolumeBalance(fs, pfr, step, ButaneRate);
        }

        [TestCase(2.0)]
        [TestCase(3.0)]
        public void NegativeExternalEndpointRetriesFromTheOriginalInlet(double butaneRate)
        {
            // At 2 mol/(m3 s) the Euler midpoint is valid but misses half the pentane reaction.
            // At 3, depletion at 1/3 m3 takes over 30 rejections across several accepted steps.
            var solver = new ExternalSolver((f, y0, x0, _, xf, report) =>
            {
                var rate = f(x0, y0);
                var midpoint = new double[y0.Length];
                for (int i = 0; i < y0.Length; i++)
                {
                    midpoint[i] = y0[i] + rate[i] * (xf - x0) / 2;
                    y0[i] += rate[i] * (xf - x0);
                }
                report((x0 + xf) / 2, midpoint);
                report(xf, y0);
            });
            var (fs, pfr) = CreateReactor(1.0, butaneRate, solver);
            fs.Solve();

            Assert.That(solver.Calls, Is.GreaterThan(1));
            AssertVolumeBalance(fs, pfr, 1.0, butaneRate);
        }

        // Accepting even part of the last available trial resets the rejection count.
        [TestCase(30, -1.0, 30)]
        [TestCase(30, 0.0, 60)]
        [TestCase(30, -5e-7, 60)]
        [TestCase(1, -1.0, 1)]
        [TestCase(4, -5e-7, 8)]
        public void ConsecutiveRejectionsStopWithoutAdvancingTheProfile(
            int limit, double flowOnLastAttempt, int expectedCalls)
        {
            int attempts = 0;
            var solver = new ExternalSolver((_, y0, _, _, xf, report) =>
            {
                if (++attempts > expectedCalls) throw new ArithmeticException();
                y0[0] = attempts == limit ? flowOnLastAttempt : -1.0;
                report(xf, y0);
            });
            var (fs, pfr) = CreateReactor(0.25, ButaneRate, solver);
            pfr.MaximumConsecutiveRejections = limit;
            var errors = fs.TrySolve();

            Assert.That(solver.Calls, Is.EqualTo(expectedCalls));
            Assert.That(errors, Has.Count.EqualTo(1));
            Assert.That(errors[0].GetBaseException(), Is.TypeOf<InvalidOperationException>());
            Assert.That(errors[0].GetBaseException().Message, Is.EqualTo(fs.Inner.GetTranslatedString("PFRMassBalanceError")));
            Assert.That(pfr.Profile, Has.Count.EqualTo(1));
        }

        [Test]
        public void LargeRejectionLimitCannotPassAZeroStepToTheSolver()
        {
            double lastInterval = 0.0;
            var solver = new ExternalSolver((_, y0, _, dx, xf, report) =>
            {
                if (dx <= 0.0) throw new ArithmeticException();
                lastInterval = xf;
                y0[0] = -1.0;
                report(xf, y0);
            });
            var (fs, pfr) = CreateReactor(1.0, ButaneRate, solver);
            pfr.MaximumConsecutiveRejections = int.MaxValue;
            pfr.MaximumOdeSolverCalls = int.MaxValue;
            var errors = fs.TrySolve();

            Assert.That(lastInterval, Is.Positive);
            Assert.That(0.01 * (lastInterval / 2), Is.Zero);
            Assert.That(errors.Single().GetBaseException().Message, Is.EqualTo(fs.Inner.GetTranslatedString("PFRMassBalanceError")));
            Assert.That(pfr.Profile, Has.Count.EqualTo(1));
        }

        // After three halvings the solver alternately accepts 1/8 and rejects 1/4.
        // The last permitted call may be accepted or rejected.
        [TestCase(1)]
        [TestCase(6)]
        [TestCase(7)]
        public void TinyAdvancesCannotBypassTheTotalTrialLimit(int limit)
        {
            int attempts = 0;
            var solver = new ExternalSolver((_, y0, _, _, xf, report) =>
            {
                if (++attempts > limit) throw new ArithmeticException();
                if (xf > 0.125) y0[0] = -1.0;
                report(xf, y0);
            });
            var (fs, pfr) = CreateReactor(1.0, ButaneRate, solver);
            pfr.MaximumOdeSolverCalls = limit;
            var errors = fs.TrySolve();

            Assert.That(solver.Calls, Is.EqualTo(limit));
            Assert.That(errors, Has.Count.EqualTo(1));
            var failure = errors[0].GetBaseException();
            Assert.That(failure, Is.TypeOf<InvalidOperationException>());
            Assert.That(failure.Message, Is.EqualTo(L10n.N(
                "The PFR reached the limit of {0} ODE solver call before completing the current volume step.",
                "The PFR reached the limit of {0} ODE solver calls before completing the current volume step.",
                limit, limit)));
            Assert.That(pfr.Profile, Has.Count.EqualTo(1));
        }

        [TestCase(1)]
        [TestCase(13)] // 8192 accepted substeps need more calls than the default permits.
        public void LastAllowedTrialCanFinishOneSegmentAndTheNextGetsAFreshLimit(int halvings)
        {
            const double step = 0.5;
            int substeps = 1 << halvings;
            var solver = new ExternalSolver((f, y0, x0, _, xf, report) =>
            {
                if (xf > step / substeps)
                    y0[0] = -1.0;
                else
                {
                    var rate = f(x0, y0);
                    for (int i = 0; i < y0.Length; i++) y0[i] += rate[i] * (xf - x0);
                }
                report(xf, y0);
            });
            var (fs, pfr) = CreateReactor(step, 1.0, solver);
            // After the initial halvings, doubling fails after all but the last two substeps.
            int callsPerSegment = halvings + substeps + (substeps - 2);
            pfr.MaximumOdeSolverCalls = callsPerSegment;
            fs.Solve();

            Assert.That(solver.Calls, Is.EqualTo(2 * callsPerSegment));
            AssertVolumeBalance(fs, pfr, step, 1.0);
        }

        [TestCase(1)]
        [TestCase(5)]
        [NonParallelizable]
        public void ExternalSolverCancellationTakesPrecedenceOverATrialFailure(int cancelOnCall)
        {
            using var stop = new CancellationTokenSource();
            int calls = 0;
            var solver = new ExternalSolver((_, y0, _, _, xf, report) =>
            {
                if (++calls == cancelOnCall)
                {
                    stop.Cancel();
                    return;
                }
                y0[0] = -1.0;
                report(xf, y0);
            });
            var (fs, pfr) = CreateReactor(1.0, ButaneRate, solver);
            pfr.MaximumOdeSolverCalls = 5;
            // A flowsheet solve can replace the global cancellation source on completion.
            var feed = (MaterialStream)fs.Inner.GetFlowsheetSimulationObject("Feed");
            feed.PropertyPackage.CurrentMaterialStream = feed;
            feed.Calculate();
            var previous = Settings.TaskCancellationTokenSource;
            try
            {
                Settings.TaskCancellationTokenSource = stop;
                Assert.Throws<OperationCanceledException>(() => pfr.Calculate());
                Assert.That(solver.Calls, Is.EqualTo(cancelOnCall));
                Assert.That(pfr.Profile, Has.Count.EqualTo(1));
            }
            finally
            {
                Settings.TaskCancellationTokenSource = previous;
            }
        }

        [TestCase(OperationMode.Adiabatic, 100, 1000, 102)]
        [TestCase(OperationMode.HeatExchange, 4, 1000, 5)]
        [TestCase(OperationMode.HeatExchange, 4, 1, 1)]
        public void OscillatingTemperatureCannotAdvanceTheProfile(
            OperationMode mode, int stallLimit, int iterationLimit, int expectedCalls)
        {
            int calls = 0;
            var solver = new ExternalSolver((_, y0, _, _, xf, report) =>
            {
                if (++calls > expectedCalls) throw new ArithmeticException();
                // Every trial covers the whole segment. Alternating full and zero
                // conversion of butane keeps the heat of reaction oscillating.
                if (calls % 2 == 1)
                {
                    y0[1] += y0[0];
                    y0[0] = 0.0;
                }
                report(xf, y0);
            });
            var (fs, pfr) = CreateReactor(1.0, 1.0, solver);
            pfr.ReactorOperationMode = mode;
            pfr.MaximumTemperatureIterations = iterationLimit;
            pfr.MaximumStalledTemperatureIterations = stallLimit;
            pfr.HeatExchangeCoolantFlowDirection = HeatExchangeCoolantMode.ConstantTemperature;
            pfr.OverallHeatTransferCoefficient = 20.0;
            pfr.CoolantInletTemperature = 450.0;
            var errors = fs.TrySolve();

            Assert.That(solver.Calls, Is.EqualTo(expectedCalls));
            Assert.That(errors, Has.Count.EqualTo(1));
            var failure = errors[0].GetBaseException();
            Assert.That(failure, Is.TypeOf<InvalidOperationException>());
            Assert.That(failure.Message, Is.EqualTo(L10n.N(
                "The temperature in the current PFR volume step did not converge after {0} iteration.",
                "The temperature in the current PFR volume step did not converge after {0} iterations.",
                solver.Calls, solver.Calls)));
            Assert.That(pfr.Profile, Has.Count.EqualTo(1));
        }

        [Test]
        public void SlowlyConvergingTemperatureCanFinishTheSegment()
        {
            // A single Euler step integrates both zero-order reactions exactly.
            int calls = 0;
            var solver = new ExternalSolver((f, y0, x0, _, xf, report) =>
            {
                if (++calls > 1000) throw new ArithmeticException();
                var rate = f(x0, y0);
                for (int i = 0; i < y0.Length; i++) y0[i] += rate[i] * (xf - x0);
                report(xf, y0);
            });
            var (fs, pfr) = CreateReactor(1.0, 1.0, solver);
            pfr.ReactorOperationMode = OperationMode.HeatExchange;
            pfr.MaximumOdeSolverCalls = 1;
            pfr.HeatExchangeCoolantFlowDirection = HeatExchangeCoolantMode.ConstantTemperature;
            pfr.HeatExchangeAreaCalculationMode = HeatExchangeAreaMode.UserSpecified;
            pfr.HeatExchangeArea = 1.0;
            pfr.OverallHeatTransferCoefficient = 615.0;
            pfr.CoolantInletTemperature = 470.0;
            fs.Solve();

            Assert.That(solver.Calls, Is.GreaterThan(100));
            // The final duty uses the temperature from the previous iteration.
            double ua = pfr.OverallHeatTransferCoefficient * pfr.HeatExchangeArea;
            double previousTemperature = pfr.CoolantInletTemperature - 1000.0 * pfr.DeltaQ.Value / ua;
            Assert.That(pfr.Profile.Last().Item2, Is.EqualTo(previousTemperature).Within(0.5));
            AssertVolumeBalance(fs, pfr, 1.0, 1.0);
        }

        [TestCase("no callbacks")]
        [TestCase("intermediate only")]
        [TestCase("null")]
        [TestCase("short")]
        [TestCase("NaN")]
        [TestCase("infinity")]
        public void InvalidExternalEndpointCannotBeReplacedByAnEarlierState(string result)
        {
            var solver = new ExternalSolver((_, y0, _, dx, xf, report) =>
            {
                if (result == "no callbacks") return;
                report(xf - dx, (double[])y0.Clone());
                switch (result)
                {
                    case "intermediate only": return;
                    case "null": report(xf, null); return;
                    case "short": report(xf, y0[..^1]); return;
                    case "NaN": y0[0] = double.NaN; break;
                    case "infinity": y0[0] = double.PositiveInfinity; break;
                }
                report(xf, y0);
            });
            var (fs, pfr) = CreateReactor(0.25, ButaneRate, solver);
            var errors = fs.TrySolve();

            Assert.That(solver.Calls, Is.EqualTo(1));
            Assert.That(errors, Has.Count.EqualTo(1));
            Assert.That(errors[0].GetBaseException(), Is.TypeOf<InvalidOperationException>());
            Assert.That(errors[0].GetBaseException().Message, Is.EqualTo(L10n.T("PFR ODE solver failed to find a solution.")));
            Assert.That(pfr.Profile, Has.Count.EqualTo(1));
        }

        [Test]
        public void ExternalSolverFailureIsPropagatedEvenAfterReportingTheEndpoint()
        {
            var failure = new ArithmeticException();
            var solver = new ExternalSolver((_, y0, _, _, xf, report) =>
            {
                report(xf, y0);
                throw failure;
            });
            var (fs, pfr) = CreateReactor(0.25, ButaneRate, solver);
            var errors = fs.TrySolve();

            Assert.That(solver.Calls, Is.EqualTo(1));
            Assert.That(errors, Has.Count.EqualTo(1));
            Assert.That(errors[0].GetBaseException(), Is.SameAs(failure));
            Assert.That(pfr.Profile, Has.Count.EqualTo(1));
        }

        private static (Flowsheet, Reactor_PFR) CreateReactor(double step, double butaneRate, ExternalSolver solver = null)
        {
            var fs = Flowsheet.Create()
                .WithCompounds("N-butane", "Isobutane", "N-pentane", "Isopentane")
                .WithPropertyPackage(PropertyPackages.Raoult);

            void AddIsomerization(string reactant, string product, double rate)
            {
                var stoichiometry = new Dictionary<string, double> { [reactant] = -1, [product] = 1 };
                var orders = new Dictionary<string, double> { [reactant] = 0, [product] = 0 };
                var reaction = fs.DefineKineticReaction(reactant, stoichiometry, orders, orders,
                    reactant, "Vapor", "Molar Concentration", "mol/m3", "mol/[m3.s]", rate, 0.0);
                fs.ReactionSet("DefaultSet").Add(reaction);
            }

            // At the default rate, butane runs out at 0.875 m3.
            // Pentane reacts independently at 0.1 mol/(m3 s) throughout the bed.
            AddIsomerization("N-butane", "Isobutane", butaneRate);
            AddIsomerization("N-pentane", "Isopentane", 0.1);
            var feed = fs.AddMaterialStream("Feed").At(450.0.Kelvin(), 100000.0.Pascal())
                .WithMolarFlow(4.0.MolPerSecond())
                .SetCompoundMolarFlow("N-butane", 1.0).SetCompoundMolarFlow("Isobutane", 1.0)
                .SetCompoundMolarFlow("N-pentane", 1.0).SetCompoundMolarFlow("Isopentane", 1.0);
            var product = fs.AddMaterialStream("Product");
            var pfr = fs.AddPFR("PFR").WithOperationMode(OperationMode.Isothermic).WithReactionSet("DefaultSet")
                .ConnectFeed(feed).ConnectProduct(product)
                .ConnectEnergyFeed(fs.AddEnergyStream("Duty"), 1).Object;
            pfr.Volume = 1.0;
            pfr.Length = 2.0;
            pfr.dV = step;
            pfr.UseUserDefinedPressureDrop = true;
            pfr.UserDefinedPressureDrop = 1000.0;
            if (solver != null)
            {
                fs.Inner.ExternalSolvers.Add(solver.ID, solver);
                pfr.ExternalSolverID = solver.ID;
            }
            return (fs, pfr);
        }

        private static void AssertVolumeBalance(Flowsheet fs, Reactor_PFR pfr, double step, double butaneRate)
        {
            Assert.That(pfr.dV, Is.EqualTo(step));
            Assert.That(pfr.Profile.Count, Is.EqualTo(1 + (int)Math.Ceiling(1.0 / step)));
            for (int i = 0; i < pfr.Profile.Count; i++)
            {
                var point = pfr.Profile[i];
                Assert.That(point.Item1, Is.EqualTo(Math.Min(1.0, i * step) * pfr.Length).Within(1e-12));
                double volume = point.Item1 / pfr.Length * pfr.Volume;
                double Flow(string name) => point.Item4.Single(c => c.Compound == name).MolarFlow;
                Assert.That(Flow("N-pentane"), Is.EqualTo(1.0 - 0.1 * volume).Within(1e-8));
                Assert.That(Flow("N-butane"), Is.EqualTo(Math.Max(0.0, 1.0 - butaneRate * volume)).Within(1e-6));
                Assert.That(Flow("N-pentane") + Flow("Isopentane"), Is.EqualTo(2.0).Within(1e-10));
                Assert.That(Flow("N-butane") + Flow("Isobutane"), Is.EqualTo(2.0).Within(1e-10));
            }
            var outlet = (MaterialStream)fs.Inner.GetFlowsheetSimulationObject("Product");
            Assert.That(outlet.GetPressure(), Is.EqualTo(99000.0).Within(1e-6));
            Assert.That(outlet.Phases[0].Compounds["N-pentane"].MolarFlow, Is.EqualTo(0.9).Within(1e-8));
            Assert.That(outlet.Phases[0].Compounds["N-butane"].MolarFlow, Is.InRange(0.0, 1e-6));
        }

        private delegate void Integrate(Func<double, double[], double[]> rate, double[] y0, double x0,
            double dx, double xf, Action<double, double[]> report);

        private sealed class ExternalSolver(Integrate integrate) : IExternalSolverIdentification, IExternalODESolver
        {
            public string ID => nameof(ExternalSolver);
            public string Description => ID;
            public string DisplayText => ID;
            public ExternalSolverCategory Category => ExternalSolverCategory.OrdinaryDifferentialEquations;
            public bool SupportsMultiThreading => false;
            public int Calls { get; private set; }
            private Func<double, double[], double[]> rate;

            public void InitializeODEs(Func<double, double[], double[]> odefunc, int n, double x0, double[] y0)
            {
                rate = odefunc;
            }

            public void Solve(double[] y0, double x0, double deltax, double xf,
                Action<double, double[]> odesolution, double tolerance)
            {
                Calls++;
                integrate(rate, y0, x0, deltax, xf, odesolution);
            }
        }
    }
}
