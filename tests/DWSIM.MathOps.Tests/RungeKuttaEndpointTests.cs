using System;
using System.Collections.Generic;
using System.Linq;
using DotNumerics.ODE;
using NUnit.Framework;

namespace DWSIM.MathOps.Tests
{
    [TestFixture]
    public class RungeKuttaEndpointTests
    {
        private const double SmallEndpoint = 3.216990877275948e-9;

        private static readonly (double Start, double End, double Step, int InteriorCount)[] OutputGrids =
        {
            (0.0, 1.0, 0.25, 3),
            (0.125, 1.125, 0.3, 3),
            // The nominal hundredth step lands one ULP beyond the requested endpoint.
            (0.0, SmallEndpoint, 0.01 * SmallEndpoint, 99),
            // The last grid point is one ULP short of the endpoint and must still be reported.
            (0.0, 1.0, Math.BitDecrement(0.25), 4),
            // Reconstructing the endpoint as start + step rounds one ULP past it.
            (-1e-7, 3e-8, 1.3e-7, 0)
        };

        [Test]
        public void UniformCallbackIncludesAllGridPointsAndReportsTheEndpointOnce(
            [Values] bool useRadau, [Values(1, -1)] int direction,
            [ValueSource(nameof(OutputGrids))] (double Start, double End, double Step, int InteriorCount) grid)
        {
            double start = direction * grid.Start;
            double end = direction * grid.End;
            double step = direction * grid.Step;
            OdeFunction derivative = (t, y) => new[] { 1.0 };
            xBaseOdeRungeKutta solver = useRadau
                ? new OdeImplicitRungeKutta5(derivative, 1)
                : new OdeExplicitRungeKutta45(derivative, 1);
            var samples = new List<(double Time, double Value)>();

            solver.Solve(new[] { 0.0 }, start, step, end, (t, y) => samples.Add((t, y[0])));

            Assert.That(samples[^1].Time, Is.EqualTo(end));
            var expectedTimes = Enumerable.Range(0, grid.InteriorCount + 1)
                .Select(index => start + index * step).Append(end);
            Assert.That(samples.Select(sample => sample.Time), Is.EqualTo(expectedTimes));
            double tolerance = 1e-12 * Math.Abs(end - start);
            foreach (var sample in samples)
                Assert.That(sample.Value, Is.EqualTo(sample.Time - start).Within(tolerance));
        }
    }
}
