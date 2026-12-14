//    The study of the Compound Creator, saved as a .dwcsd2 file.
//    Copyright 2026 Daniel Wagner Oliveira de Medeiros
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

using System.Collections.Generic;
using DWSIM.Thermodynamics.BaseClasses;
using Newtonsoft.Json;

namespace DWSIM.Automation.DynamicRunner.CompoundCreator
{
    /// <summary>The temperature-dependent properties that the creator estimates, takes as coefficients or fits to data.</summary>
    /// <remarks>The numbers are those of the classic creator's regression routine, kept for the order of the steps.</remarks>
    public enum TDepProperty
    {
        VaporPressure = 0,
        IdealGasCp = 1,
        LiquidViscosity = 2,
        LiquidDensity = 3,
        SolidDensity = 4,
        SolidCp = 5,
        LiquidCp = 6,
        LiquidThermalConductivity = 7
    }

    /// <summary>Where the creator takes a temperature-dependent property from.</summary>
    public enum TDepMode
    {
        /// <summary>The engine estimates it (Lee-Kesler, Rackett, Joback for the ideal gas heat capacity).</summary>
        Estimate = 0,
        /// <summary>An equation of the list, or an expression, with coefficients that the user types.</summary>
        Coefficients = 1,
        /// <summary>An equation fitted to points that the user enters.</summary>
        Regression = 2
    }

    /// <summary>The inputs of a compound that stays solid, in SI: kg/m3 and kJ/(kg.K).</summary>
    public sealed class SolidInputs
    {
        public double Density = 2000.0;
        public double HeatCapacity = 1.0;
    }

    /// <summary>The inputs of a biomass compound.</summary>
    public sealed class BiomassInputs
    {
        public string Formula = "CH1.8O0.5N0.2";
        public string BiomassType = "Generic";
        public double CmolsPerMol = 1.0;
        public double MuMax = 0.3;
        public double Ks = 0.5;
        public double YXS = 0.5;
        public double YPS = 0.0;
        public double Maintenance = 0.02;
        public double DeathRate = 0.005;
    }

    /// <summary>The inputs of a black oil compound, in the units of the field: API, m3/m3, %, cSt, K, Pa.</summary>
    public sealed class BlackOilInputs
    {
        public double API = 30.0;
        public double GasSG = 0.75;
        public double GOR = 100.0;
        public double BSW = 0.0;
        /// <summary>Kinematic viscosities in m2/s; zero leaves the correlation of Beggs and Robinson.</summary>
        public double Visc1, Visc2;
        public double ViscT1 = 293.15, ViscT2 = 323.15;
        public double RsMult = 1.0, BoMult = 1.0, PbMult = 1.0, ViscMult = 1.0;
        /// <summary>The lab points, one per line: P (bar), T (°C), Rs (m3/m3), Bo (m3/m3), oil viscosity (cP), - for a value that wasn't measured.</summary>
        public string LabPoints = "";
        /// <summary>The measured bubble point, in Pa, or zero.</summary>
        public double MeasuredPb;
        public double ReservoirT = 363.15;
    }

    /// <summary>
    /// A study of the Compound Creator. The fields keep the names of the classic creator's study, so that the .dwcsd2
    /// files that it saved open here, and the files saved here open in older versions. The data lists keep SI values:
    /// Pvap in Pa, ideal gas and liquid heat capacities in kJ/(kg.K), liquid density in kg/m3, liquid viscosity in Pa.s,
    /// liquid thermal conductivity in W/(m.K), solid density in kmol/m3 and solid heat capacity in kJ/(kmol.K).
    /// </summary>
    public sealed class CompoundCreatorCase
    {
        public string Filename = "";

        public ConstantProperties cp = new ConstantProperties();

        public string database = "";

        /// <summary>The system of units of the classic window, kept so that its files read back.</summary>
        public DWSIM.SharedClasses.SystemsOfUnits.Units su = new DWSIM.SharedClasses.SystemsOfUnits.SI();

        public bool IgnoreUnsupportedGroups;

        public string nf = "";

        public bool CalcMW = true, CalcTC = true, CalcPC = true, CalcZC = true, CalcZRA = true, CalcAF = true, CalcHF = true,
                    CalcGF = true, CalcNBP = true, CalcCSAF = true, CalcCSSP = true, CalcCSMV = true, CalcMP = true, CalcEM = true;

        public bool RegressPVAP, RegressCPIG, RegressCPLiquid, RegressLVISC, RegressLDENS, RegressLTC, RegressCpS, RegressRoS;

        public bool EqPVAP, EqCPIG, EqCPLiquid, EqLVISC, EqLDENS, EqLTC, EqCpS, EqSDens;

        public bool RegressOKPVAP, RegressOKCPIG, RegressOKCPLiquid, RegressOKLVISC, RegressOKLDENS, RegressOKLTC, RegressOKCpS, RegressOKRoS;

        public string ErrorMsgPVAP = "", ErrorMsgCPIG = "", ErrorMsgCPLiquid = "", ErrorMsgLVISC = "", ErrorMsgLDENS = "",
                      ErrorMsgLTC = "", ErrorMsgCpS = "", ErrorMsgRoS = "";

        /// <summary>The Joback groups that the user adds to those of the UNIFAC groups: {index in the Joback table, count}.</summary>
        public List<int[]> JobackGroups = new List<int[]>();

        public List<double[]> DataPVAP = new List<double[]>();
        public List<double[]> DataCPIG = new List<double[]>();
        public List<double[]> DataCPLiquid = new List<double[]>();
        public List<double[]> DataLVISC = new List<double[]>();
        public List<double[]> DataLDENS = new List<double[]>();
        public List<double[]> DataLTC = new List<double[]>();
        public List<double[]> DataCpS = new List<double[]>();
        public List<double[]> DataRoS = new List<double[]>();

        /// <summary>
        /// The Joback groups that the SMILES gives, {index in the Joback table, count}. When the list has groups, they
        /// take the place of those that the UNIFAC subgroups give, because the SMILES tells ring carbons apart.
        /// </summary>
        public List<int[]> StructureJoback = new List<int[]>();

        /// <summary>Atoms that the groups don't have: {index in the table of elements, count}.</summary>
        public List<int[]> AdditionalAtoms = new List<int[]>();

        // ---- fields that the wizard of DWSIM 11 adds; older versions skip them ----

        /// <summary>The kind of compound: one of the values of <see cref="CompoundKinds"/>.</summary>
        public string Kind = CompoundKinds.Molecule;

        /// <summary>Where each constant came from, by the key of the property: estimated, entered or the name of a source.</summary>
        public Dictionary<string, string> Origins = new Dictionary<string, string>();

        public SolidInputs Solid = new SolidInputs();

        public BiomassInputs Biomass = new BiomassInputs();

        public BlackOilInputs BlackOil = new BlackOilInputs();

        /// <summary>The way the creator takes a temperature-dependent property.</summary>
        public TDepMode Mode(TDepProperty p)
        {
            bool regress, eq;
            switch (p)
            {
                case TDepProperty.VaporPressure: regress = RegressPVAP; eq = EqPVAP; break;
                case TDepProperty.IdealGasCp: regress = RegressCPIG; eq = EqCPIG; break;
                case TDepProperty.LiquidViscosity: regress = RegressLVISC; eq = EqLVISC; break;
                case TDepProperty.LiquidDensity: regress = RegressLDENS; eq = EqLDENS; break;
                case TDepProperty.SolidDensity: regress = RegressRoS; eq = EqSDens; break;
                case TDepProperty.SolidCp: regress = RegressCpS; eq = EqCpS; break;
                case TDepProperty.LiquidCp: regress = RegressCPLiquid; eq = EqCPLiquid; break;
                default: regress = RegressLTC; eq = EqLTC; break;
            }
            return regress ? TDepMode.Regression : eq ? TDepMode.Coefficients : TDepMode.Estimate;
        }

        public void SetMode(TDepProperty p, TDepMode mode)
        {
            var regress = mode == TDepMode.Regression;
            var eq = mode == TDepMode.Coefficients;
            switch (p)
            {
                case TDepProperty.VaporPressure: RegressPVAP = regress; EqPVAP = eq; break;
                case TDepProperty.IdealGasCp: RegressCPIG = regress; EqCPIG = eq; break;
                case TDepProperty.LiquidViscosity: RegressLVISC = regress; EqLVISC = eq; break;
                case TDepProperty.LiquidDensity: RegressLDENS = regress; EqLDENS = eq; break;
                case TDepProperty.SolidDensity: RegressRoS = regress; EqSDens = eq; break;
                case TDepProperty.SolidCp: RegressCpS = regress; EqCpS = eq; break;
                case TDepProperty.LiquidCp: RegressCPLiquid = regress; EqCPLiquid = eq; break;
                default: RegressLTC = regress; EqLTC = eq; break;
            }
        }

        /// <summary>The points of a property, in the SI units listed in the summary of the class.</summary>
        public List<double[]> Data(TDepProperty p)
        {
            switch (p)
            {
                case TDepProperty.VaporPressure: return DataPVAP ?? (DataPVAP = new List<double[]>());
                case TDepProperty.IdealGasCp: return DataCPIG ?? (DataCPIG = new List<double[]>());
                case TDepProperty.LiquidViscosity: return DataLVISC ?? (DataLVISC = new List<double[]>());
                case TDepProperty.LiquidDensity: return DataLDENS ?? (DataLDENS = new List<double[]>());
                case TDepProperty.SolidDensity: return DataRoS ?? (DataRoS = new List<double[]>());
                case TDepProperty.SolidCp: return DataCpS ?? (DataCpS = new List<double[]>());
                case TDepProperty.LiquidCp: return DataCPLiquid ?? (DataCPLiquid = new List<double[]>());
                default: return DataLTC ?? (DataLTC = new List<double[]>());
            }
        }

        /// <summary>Records the result of a fit the way the classic creator did, so that its files show it.</summary>
        public void SetFitStatus(TDepProperty p, bool ok, string message)
        {
            message = message ?? "";
            switch (p)
            {
                case TDepProperty.VaporPressure: RegressOKPVAP = ok; ErrorMsgPVAP = message; break;
                case TDepProperty.IdealGasCp: RegressOKCPIG = ok; ErrorMsgCPIG = message; break;
                case TDepProperty.LiquidViscosity: RegressOKLVISC = ok; ErrorMsgLVISC = message; break;
                case TDepProperty.LiquidDensity: RegressOKLDENS = ok; ErrorMsgLDENS = message; break;
                case TDepProperty.SolidDensity: RegressOKRoS = ok; ErrorMsgRoS = message; break;
                case TDepProperty.SolidCp: RegressOKCpS = ok; ErrorMsgCpS = message; break;
                case TDepProperty.LiquidCp: RegressOKCPLiquid = ok; ErrorMsgCPLiquid = message; break;
                default: RegressOKLTC = ok; ErrorMsgLTC = message; break;
            }
        }

        /// <summary>Fills the lists that older files leave out.</summary>
        public void Normalize()
        {
            if (cp == null) cp = new ConstantProperties();
            if (JobackGroups == null) JobackGroups = new List<int[]>();
            if (AdditionalAtoms == null) AdditionalAtoms = new List<int[]>();
            if (StructureJoback == null) StructureJoback = new List<int[]>();
            foreach (TDepProperty p in System.Enum.GetValues(typeof(TDepProperty))) Data(p);
            if (Origins == null) Origins = new Dictionary<string, string>();
            if (Solid == null) Solid = new SolidInputs();
            if (Biomass == null) Biomass = new BiomassInputs();
            if (BlackOil == null) BlackOil = new BlackOilInputs();
            if (string.IsNullOrEmpty(Kind)) Kind = CompoundKinds.Molecule;
            if (su == null) su = new DWSIM.SharedClasses.SystemsOfUnits.SI();
        }

        [JsonIgnore]
        public bool IsBiomass => Kind == CompoundKinds.Biomass;

        [JsonIgnore]
        public bool IsBlackOil => Kind == CompoundKinds.BlackOil;
    }

    /// <summary>The kinds of compound that the creator makes.</summary>
    public static class CompoundKinds
    {
        /// <summary>A molecule, from its structure, from its known properties or from a source.</summary>
        public const string Molecule = "molecule";
        /// <summary>A compound that stays solid (a salt, a catalyst, a mineral).</summary>
        public const string Solid = "solid";
        /// <summary>A biomass of a given elemental formula.</summary>
        public const string Biomass = "biomass";
        /// <summary>A black oil for the Black Oil property package.</summary>
        public const string BlackOil = "blackoil";
    }
}
