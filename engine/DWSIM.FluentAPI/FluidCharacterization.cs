using System;
using System.Collections.Generic;
using System.Linq;
using DWSIM.Automation.FluentAPI.Builders;
using DWSIM.Thermodynamics.Utilities.PetroleumCharacterization;

namespace DWSIM.Automation.FluentAPI
{
    /// <summary>
    /// The petroleum characterizations of the Fluid Characterization wizard: pseudocomponents from the bulk
    /// properties of a plus fraction or from a distillation curve. The compounds go into the flowsheet, and
    /// <see cref="WithCharacterizedFluid"/> gives a stream the composition of the fluid.
    /// </summary>
    public static class FluidCharacterizationExtensions
    {
        /// <summary>
        /// Splits a plus fraction (C7+) into pseudocomponents with gamma distributions of the molar weight, the specific
        /// gravity and the boiling point, and adds them to the flowsheet. Give at least one of the three properties.
        /// </summary>
        /// <param name="result">The pseudocomponents and their mole fractions in the fluid.</param>
        /// <param name="pseudocomponents">Number of pseudocomponents.</param>
        /// <param name="molarWeight">Molar weight of the fraction, or null.</param>
        /// <param name="specificGravity">Specific gravity 60/60 F of the fraction, or null.</param>
        /// <param name="averageBoilingPoint">Average normal boiling point, or null.</param>
        /// <param name="lightEnds">Defined compounds and their mole fractions in the whole fluid (0-1), or null.</param>
        /// <param name="prefix">Names are "{prefix}_NBP_{T in C}"; null uses "C_" and a number.</param>
        public static Flowsheet WithPetroleumFraction(this Flowsheet fs, out CharacterizationResult result,
            int pseudocomponents = 10, double? molarWeight = null, double? specificGravity = null, Quantity? averageBoilingPoint = null,
            IDictionary<string, double> lightEnds = null, string prefix = null,
            string tcMethod = "Riazi-Daubert (1985)", string pcMethod = "Riazi-Daubert (1985)",
            string acentricMethod = "Lee-Kesler (1976)", string mwMethod = "Winn (1956)")
        {
            if (fs == null) throw new ArgumentNullException(nameof(fs));
            var ch = Characterizer(fs, prefix, tcMethod, pcMethod, acentricMethod, mwMethod, lightEnds);
            result = ch.CharacterizeBulk(new BulkFractionInput
            {
                NumberOfPseudocomponents = pseudocomponents,
                MW = molarWeight ?? 0, SG = specificGravity ?? 0, NBP = averageBoilingPoint?.SI ?? 0,
            });
            Register(fs, result);
            return fs;
        }

        /// <summary>
        /// Cuts a distillation curve into pseudocomponents and adds them to the flowsheet.
        /// </summary>
        /// <param name="result">The pseudocomponents and their mole fractions in the fluid.</param>
        /// <param name="curveType">TBP, ASTM D86, D1160, D2887 or EFV.</param>
        /// <param name="points">Distilled percent (0-100) and temperature in K, one pair per point.</param>
        /// <param name="cuts">Number of cuts (pseudocomponents).</param>
        /// <param name="basis">Basis of the distilled fraction.</param>
        /// <param name="bulkApi">API gravity of the sample, or null.</param>
        /// <param name="bulkMolarWeight">Molar weight of the sample, or null.</param>
        /// <param name="lightEnds">Defined compounds and their mole fractions in the whole fluid (0-1), or null.</param>
        public static Flowsheet WithDistillationCurve(this Flowsheet fs, out CharacterizationResult result,
            DistillationCurveType curveType, IEnumerable<(double DistilledPercent, double TemperatureK)> points,
            int cuts = 10, DistillationCurveBasis basis = DistillationCurveBasis.LiquidVolume,
            double? bulkApi = null, double? bulkMolarWeight = null, IDictionary<string, double> lightEnds = null, string prefix = null,
            string tcMethod = "Riazi-Daubert (1985)", string pcMethod = "Riazi-Daubert (1985)",
            string acentricMethod = "Lee-Kesler (1976)", string mwMethod = "Winn (1956)")
        {
            if (fs == null) throw new ArgumentNullException(nameof(fs));
            if (points == null) throw new ArgumentNullException(nameof(points));
            var ch = Characterizer(fs, prefix, tcMethod, pcMethod, acentricMethod, mwMethod, lightEnds);
            var input = new DistillationCurveInput
            {
                CurveType = curveType, Basis = basis, NumberOfCuts = cuts, BulkAPI = bulkApi ?? 0, BulkMW = bulkMolarWeight ?? 0,
            };
            foreach (var p in points.OrderBy(p => p.DistilledPercent))
                input.Points.Add(new DistillationCurvePoint { Fraction = p.DistilledPercent / 100, Temperature = p.TemperatureK });
            result = ch.CharacterizeCurve(input);
            Register(fs, result);
            return fs;
        }

        /// <summary>Gives the stream the composition of a characterized fluid, light ends included.</summary>
        public static MaterialStreamBuilder WithCharacterizedFluid(this MaterialStreamBuilder stream, CharacterizationResult result)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));
            if (result == null) throw new ArgumentNullException(nameof(result));
            return stream.WithComposition(c =>
            {
                foreach (var p in result.Pseudocomponents) c.Mole(p.Name, p.MoleFraction.GetValueOrDefault());
                foreach (var d in result.DefinedMoleFractions) c.Mole(d.Key, d.Value);
            });
        }

        private static FluidCharacterizer Characterizer(Flowsheet fs, string prefix, string tc, string pc, string af, string mw, IDictionary<string, double> lightEnds)
        {
            var ch = new FluidCharacterizer { Flowsheet = fs.Inner, AvailableCompounds = Bootstrap.Automation.AvailableCompounds, NamePrefix = prefix ?? "" };
            ch.Methods.Tc = tc; ch.Methods.Pc = pc; ch.Methods.AcentricFactor = af; ch.Methods.MW = mw;
            if (lightEnds != null && lightEnds.Count > 0)
            {
                ch.Defined = new DefinedComposition();
                foreach (var kv in lightEnds) ch.Defined.Compounds.Add(new DefinedCompound { Name = kv.Key, Fraction = kv.Value });
            }
            return ch;
        }

        private static void Register(Flowsheet fs, CharacterizationResult result)
        {
            foreach (var c in result.Pseudocomponents) fs.WithCompound(c.ConstantProperties);
            foreach (var name in result.DefinedMoleFractions.Keys) fs.WithCompounds(name);
        }
    }
}
