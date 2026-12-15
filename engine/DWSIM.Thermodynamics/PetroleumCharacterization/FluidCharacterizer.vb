'    Fluid characterization: pseudocomponents from bulk properties, a distillation curve or a table
'    Copyright 2008-2026 Daniel Wagner O. de Medeiros
'
'    This file is part of DWSIM.
'
'    DWSIM is free software: you can redistribute it and/or modify
'    it under the terms of the GNU General Public License as published by
'    the Free Software Foundation, either version 3 of the License, or
'    (at your option) any later version.
'
'    DWSIM is distributed in the hope that it will be useful,
'    but WITHOUT ANY WARRANTY; without even the implied warranty of
'    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
'    GNU General Public License for more details.
'
'    You should have received a copy of the GNU General Public License
'    along with DWSIM.  If not, see <http://www.gnu.org/licenses/>.

Imports System.Linq
Imports System.Math
Imports DWSIM.Interfaces
Imports DWSIM.Localization
Imports DWSIM.MathOps.MathEx
Imports DWSIM.MathOps.MathEx.GammaFunctions
Imports DWSIM.Thermodynamics.BaseClasses
Imports DWSIM.Thermodynamics.Utilities.PetroleumCharacterization.Methods
Imports LightEndsMix = DWSIM.SharedClasses.Utilities.PetroleumCharacterization.Assay.LightEnds
Imports AssayData = DWSIM.SharedClasses.Utilities.PetroleumCharacterization.Assay.Assay
Imports ContaminantKeys = DWSIM.SharedClasses.Utilities.PetroleumCharacterization.Contaminants.CompoundContaminants

Namespace Utilities.PetroleumCharacterization

    ''' <summary>The kind of distillation curve a characterization starts from.</summary>
    Public Enum DistillationCurveType
        ''' <summary>True boiling point curve (ASTM D2892).</summary>
        TBP = 0
        ''' <summary>ASTM D86 curve at atmospheric pressure.</summary>
        ASTMD86 = 1
        ''' <summary>ASTM D1160 curve at 10 mmHg.</summary>
        ASTMD1160 = 2
        ''' <summary>Simulated distillation, ASTM D2887.</summary>
        ASTMD2887 = 3
        ''' <summary>Equilibrium flash vaporization curve.</summary>
        EFV = 4
    End Enum

    ''' <summary>The basis the distilled fraction of a curve is given on.</summary>
    Public Enum DistillationCurveBasis
        LiquidVolume = 0
        Mole = 1
        Mass = 2
    End Enum

    ''' <summary>The correlations a characterization estimates the pseudocomponent properties with.</summary>
    Public Class CharacterizationMethods

        Public Shared ReadOnly MWMethods As String() = {"Winn (1956)", "Riazi (1986)", "Lee-Kesler (1974)", "Farah (2006)"}
        Public Shared ReadOnly SGMethods As String() = {"Riazi-Al-Sahhaf (1996)", "Viscosity Data"}
        Public Shared ReadOnly ViscosityMethods As String() = {"Abbott (1971)", "Beg-Amin (1979)"}
        Public Shared ReadOnly TcMethods As String() = {"Riazi-Daubert (1985)", "Riazi (2005)", "Lee-Kesler (1976)", "Farah (2006)", "Twu (1984)", "PNA-Weighted (Riazi)"}
        Public Shared ReadOnly PcMethods As String() = {"Riazi-Daubert (1985)", "Riazi (2005)", "Lee-Kesler (1976)", "Farah (2006)", "Twu (1984)", "PNA-Weighted (Riazi)"}
        Public Shared ReadOnly AFMethods As String() = {"Lee-Kesler (1976)", "Korsten (2000)"}

        ''' <summary>Molar weight correlation (from NBP and SG).</summary>
        Public Property MW As String = "Winn (1956)"
        ''' <summary>Specific gravity estimate, used when the curve does not carry the SG of the cuts.</summary>
        Public Property SG As String = "Riazi-Al-Sahhaf (1996)"
        ''' <summary>Kinematic viscosity estimate, used when the curve does not carry viscosities.</summary>
        Public Property Viscosity As String = "Abbott (1971)"
        Public Property Tc As String = "Riazi-Daubert (1985)"
        Public Property Pc As String = "Riazi-Daubert (1985)"
        Public Property AcentricFactor As String = "Lee-Kesler (1976)"
        ''' <summary>Adjusts the acentric factor of each pseudocomponent so the package reproduces its NBP.</summary>
        Public Property AdjustAcentricFactor As Boolean = False
        ''' <summary>Adjusts the Rackett parameter of each pseudocomponent so the package reproduces its SG.</summary>
        Public Property AdjustRackett As Boolean = True

    End Class

    ''' <summary>One compound of the defined composition (light ends) and its fraction of the whole fluid.</summary>
    Public Class DefinedCompound
        Public Property Name As String = ""
        ''' <summary>Fraction of the whole fluid, 0 to 1, on <see cref="DefinedComposition.Basis"/>.</summary>
        Public Property Fraction As Double
    End Class

    ''' <summary>
    ''' The real compounds an analysis reports one by one next to the plus fraction or the curve: the
    ''' inerts and the light hydrocarbons.
    ''' </summary>
    Public Class DefinedComposition
        Public Property Compounds As New List(Of DefinedCompound)
        ''' <summary>Mole, Mass or Volume (see the constants of LightEnds).</summary>
        Public Property Basis As String = LightEndsMix.MoleBasis
        ''' <summary>True when the curve was run on the whole crude, so the light ends are its foot.</summary>
        Public Property IncludedInCurve As Boolean = False
    End Class

    ''' <summary>Bulk properties of a plus fraction (C7+). Zero means "not given". SI units.</summary>
    Public Class BulkFractionInput
        Public Property MW As Double
        Public Property SG As Double
        ''' <summary>Average normal boiling point, K.</summary>
        Public Property NBP As Double
        ''' <summary>Kinematic viscosity at <see cref="T1"/>, m2/s.</summary>
        Public Property V1 As Double
        ''' <summary>Kinematic viscosity at <see cref="T2"/>, m2/s.</summary>
        Public Property V2 As Double
        Public Property T1 As Double = 37.78 + 273.15
        Public Property T2 As Double = 98.89 + 273.15
        ''' <summary>Molar weight the distribution starts at.</summary>
        Public Property MW0 As Double = 80
        ''' <summary>Specific gravity the distribution starts at.</summary>
        Public Property SG0 As Double = 0.7
        ''' <summary>Boiling point the distribution starts at, K.</summary>
        Public Property NBP0 As Double = 333
        Public Property NumberOfPseudocomponents As Integer = 10
        ''' <summary>Optional PNA analysis of the whole fraction (fractions, normalized on use).</summary>
        Public Property xP As Double?
        Public Property xN As Double?
        Public Property xA As Double?
    End Class

    ''' <summary>One point of a distillation curve. Values left as Nothing were not measured.</summary>
    Public Class DistillationCurvePoint
        ''' <summary>Distilled fraction, 0 to 1.</summary>
        Public Property Fraction As Double
        ''' <summary>Temperature, K.</summary>
        Public Property Temperature As Double
        Public Property MW As Double?
        ''' <summary>Specific gravity at 60 F (or at 20 C, see <see cref="DistillationCurveInput.SGAt20C"/>).</summary>
        Public Property SG As Double?
        ''' <summary>Kinematic viscosity at the first viscosity temperature, m2/s.</summary>
        Public Property Viscosity1 As Double?
        ''' <summary>Kinematic viscosity at the second viscosity temperature, m2/s.</summary>
        Public Property Viscosity2 As Double?
        Public Property xP As Double?
        Public Property xN As Double?
        Public Property xA As Double?
    End Class

    ''' <summary>A distillation curve and the bulk data of the sample it was run on. SI units.</summary>
    Public Class DistillationCurveInput
        Public Property CurveType As DistillationCurveType = DistillationCurveType.TBP
        Public Property Basis As DistillationCurveBasis = DistillationCurveBasis.LiquidVolume
        Public Property Points As New List(Of DistillationCurvePoint)
        ''' <summary>True when the SG column holds d20 (20 C) instead of SG 60/60 F.</summary>
        Public Property SGAt20C As Boolean
        Public Property ViscosityT1 As Double = 37.78 + 273.15
        Public Property ViscosityT2 As Double = 98.89 + 273.15
        ''' <summary>Watson K used to bring a D1160 curve from 10 mmHg to atmospheric pressure.</summary>
        Public Property WatsonK As Double = 12
        ''' <summary>Molar weight of the sample, or zero.</summary>
        Public Property BulkMW As Double
        ''' <summary>API gravity of the sample, or zero.</summary>
        Public Property BulkAPI As Double
        ''' <summary>Number of cuts, used when <see cref="CutTemperatures"/> is empty.</summary>
        Public Property NumberOfCuts As Integer = 10
        ''' <summary>Temperatures (K, TBP) the curve is cut at. One more cut than temperatures is made.</summary>
        Public Property CutTemperatures As New List(Of Double)
    End Class

    ''' <summary>One cut of a characterized curve, on the TBP basis.</summary>
    Public Class CurveCut
        Public Property InitialTemperature As Double
        Public Property FinalTemperature As Double
        Public Property InitialFraction As Double
        Public Property FinalFraction As Double
        Public Property MidFraction As Double
        Public Property MidTemperature As Double
    End Class

    ''' <summary>What a characterization produced.</summary>
    Public Class CharacterizationResult
        ''' <summary>The pseudocomponents, in the order they were made, with their mole fractions in the fluid.</summary>
        Public Property Pseudocomponents As New List(Of Compound)
        ''' <summary>The defined compounds (light ends) and their mole fractions in the fluid.</summary>
        Public Property DefinedMoleFractions As New Dictionary(Of String, Double)
        ''' <summary>TBP curve the cuts were taken from (fraction, K), as converted from the input.</summary>
        Public Property TBPPoints As New List(Of Tuple(Of Double, Double))
        ''' <summary>Coefficients of the TBP polynomial, T(K) = sum c(i) fv^i, i = 0..6.</summary>
        Public Property TBPCoefficients As Double()
        Public Property Cuts As New List(Of CurveCut)
        Public Property Warnings As New List(Of String)

        ''' <summary>The pseudocomponents as a name-keyed dictionary, in order.</summary>
        Public Function PseudocomponentDictionary() As Dictionary(Of String, Compound)
            Dim d As New Dictionary(Of String, Compound)
            For Each c In Pseudocomponents
                d(c.Name) = c
            Next
            Return d
        End Function

        ''' <summary>The fitted TBP temperature (K) at a distilled fraction.</summary>
        Public Function TBPAt(fraction As Double) As Double
            Return FluidCharacterizer.PolyT(TBPCoefficients, fraction)
        End Function
    End Class

    ''' <summary>
    ''' Builds petroleum pseudocomponents from the bulk properties of a plus fraction, from a
    ''' distillation curve or from a table of cuts, and adds them to a flowsheet. The one engine
    ''' behind the Fluid Characterization wizard of both interfaces, the FluentAPI and the scripts.
    ''' </summary>
    Public Class FluidCharacterizer

        Public Property Methods As New CharacterizationMethods
        ''' <summary>The defined composition (light ends), or Nothing.</summary>
        Public Property Defined As DefinedComposition
        ''' <summary>Bulk contaminants (keys of CompoundContaminants), distributed over the pseudocomponents.</summary>
        Public Property Contaminants As New Dictionary(Of String, Double)
        ''' <summary>Pseudocomponent names are "{Prefix}_NBP_{T in C}". Empty means "C_{IdNumber}".</summary>
        Public Property NamePrefix As String = ""
        ''' <summary>A number that keeps the names and the IDs of this set apart from other sets.</summary>
        Public Property IdNumber As Integer = New Random().Next(1000, 9999)
        ''' <summary>Gives the compound records and the property package; Nothing uses Peng-Robinson.</summary>
        Public Property Flowsheet As IFlowsheet
        ''' <summary>Compound records used when there isn't a flowsheet.</summary>
        Public Property AvailableCompounds As IDictionary(Of String, ICompoundConstantProperties)

        Private ReadOnly Property Prefix As String
            Get
                Return If(String.IsNullOrWhiteSpace(NamePrefix), "C_" & IdNumber, NamePrefix.Trim())
            End Get
        End Property

#Region "Bulk C7+"

        ''' <summary>Splits a plus fraction into pseudocomponents with gamma distributions of MW, SG, NBP and viscosity.</summary>
        Public Function CharacterizeBulk(input As BulkFractionInput) As CharacterizationResult

            Dim result As New CharacterizationResult
            Dim n = input.NumberOfPseudocomponents
            If n < 1 Then Throw New ArgumentException(L10n.T("The number of pseudocomponents has to be at least one."))

            Dim MW = input.MW, SG = input.SG, TB = input.NBP, V1 = input.V1, V2 = input.V2, T1 = input.T1, T2 = input.T2
            Dim MW0 = input.MW0, SG0 = input.SG0, TB0 = input.NBP0

            If MW <= 0 AndAlso SG <= 0 AndAlso TB <= 0 Then
                Throw New ArgumentException(L10n.T("Give at least one of the molar weight, the specific gravity and the boiling point of the fraction."))
            End If
            If SG > 0.0 AndAlso SG <= SG0 Then Throw New ArgumentException(L10n.T("Specified value for Specific Gravity is less than the minimum value. Check inputs."))
            If MW > 0.0 AndAlso MW <= MW0 Then Throw New ArgumentException(L10n.T("Specified value for Molar Weight is less than the minimum value. Check inputs."))
            If TB > 0.0 AndAlso TB <= TB0 Then Throw New ArgumentException(L10n.T("Specified value for Boiling Temperature is less than the minimum value. Check inputs."))

            ValidateDefined(MW0, result)

            Dim g As New GammaSplit(n)

            If n = 1 Then
                If MW > 0 Then
                    g.dMW(1) = MW
                    g.dSG(1) = If(SG > 0, SG, PropertyMethods.d15_Riazi(MW))
                    g.dTB(1) = If(TB > 0, TB, PseudoEstimator.NBPFromMW(MW))
                ElseIf SG > 0 Then
                    g.dSG(1) = SG
                    If TB > 0 Then
                        g.dTB(1) = TB
                    Else
                        g.dTB(1) = PseudoEstimator.NBPFromMW(((Log(1.07 - SG) - 3.56073) / (-2.93886)) ^ 10)
                    End If
                    g.dMW(1) = MWFromNBPandSG(g.dTB(1), SG)
                Else
                    g.dTB(1) = TB
                    SolveMWandSG(TB, g.dMW(1), g.dSG(1))
                End If
                g.dMF(1) = 1.0
            Else
                If MW > 0 Then
                    g.DistMW(MW, MW0)
                    If SG > 0 And TB > 0 Then
                        g.DistSG(SG, SG0)
                        g.DistTB(TB, TB0)
                    ElseIf TB > 0 Then
                        For i = 1 To n : g.dSG(i) = PropertyMethods.d15_Riazi(g.dMW(i)) : Next
                        g.DistTB(TB, TB0)
                    ElseIf SG > 0 Then
                        g.DistSG(SG, SG0)
                        For i = 1 To n : g.dTB(i) = PseudoEstimator.NBPFromMW(g.dMW(i)) : Next
                    Else
                        For i = 1 To n
                            g.dSG(i) = PropertyMethods.d15_Riazi(g.dMW(i))
                            g.dTB(i) = PseudoEstimator.NBPFromMW(g.dMW(i))
                        Next
                    End If
                ElseIf SG > 0 Then
                    g.DistSG(SG, SG0)
                    If TB > 0 Then
                        g.DistTB(TB, TB0)
                        For i = 1 To n : g.dMW(i) = MWFromNBPandSG(g.dTB(i), g.dSG(i)) : Next
                    Else
                        For i = 1 To n
                            g.dTB(i) = PseudoEstimator.NBPFromMW(((Log(1.07 - g.dSG(i)) - 3.56073) / (-2.93886)) ^ 10)
                            g.dMW(i) = MWFromNBPandSG(g.dTB(i), g.dSG(i))
                        Next
                    End If
                Else
                    g.DistTB(TB, TB0)
                    For i = 1 To n : SolveMWandSG(g.dTB(i), g.dMW(i), g.dSG(i)) : Next
                End If
            End If

            ' viscosities: distributed around the Abbott values of the lightest cut when they are given
            Dim v37 = PropertyMethods.Visc37_Abbott(g.dTB(1), g.dSG(1))
            Dim v98 = PropertyMethods.Visc98_Abbott(g.dTB(1), g.dSG(1))
            Dim V10 = PropertyMethods.ViscTwu(T1, 37.8 + 273.15, 98.9 + 273.15, v37, v98)
            Dim V20 = PropertyMethods.ViscTwu(T2, 37.8 + 273.15, 98.9 + 273.15, v37, v98)

            If V1 > 0 AndAlso V2 > 0 Then
                g.DistVisc(g.dV1, V1, V10)
                g.DistVisc(g.dV2, V2, V20)
            ElseIf V2 > 0 Then
                T1 = 37.8 + 273.15
                For i = 1 To n : g.dV1(i) = PropertyMethods.Visc37_Abbott(g.dTB(i), g.dSG(i)) : Next
                g.DistVisc(g.dV2, V2, V20)
            ElseIf V1 > 0 Then
                T2 = 98.9 + 273.15
                For i = 1 To n : g.dV2(i) = PropertyMethods.Visc98_Abbott(g.dTB(i), g.dSG(i)) : Next
                g.DistVisc(g.dV1, V1, V10)
            Else
                T1 = 37.8 + 273.15
                T2 = 98.9 + 273.15
                For i = 1 To n
                    g.dV1(i) = PropertyMethods.Visc37_Abbott(g.dTB(i), g.dSG(i))
                    g.dV2(i) = PropertyMethods.Visc98_Abbott(g.dTB(i), g.dSG(i))
                Next
            End If

            Dim pnaSum = input.xP.GetValueOrDefault + input.xN.GetValueOrDefault + input.xA.GetValueOrDefault
            Dim pnaGiven = (input.xP.HasValue OrElse input.xN.HasValue OrElse input.xA.HasValue) AndAlso pnaSum > 0

            For i = 1 To n
                Dim cp As New ConstantProperties()
                With cp
                    .NBP = g.dTB(i)
                    .Normal_Boiling_Point = .NBP
                    .PF_SG = g.dSG(i)
                    .PF_Tv1 = T1
                    .PF_Tv2 = T2
                    .PF_v1 = g.dV1(i)
                    .PF_v2 = g.dV2(i)
                    .PF_vA = PropertyMethods.ViscWaltherASTM_A(T1, g.dV1(i), T2, g.dV2(i))
                    .PF_vB = PropertyMethods.ViscWaltherASTM_B(T1, g.dV1(i), T2, g.dV2(i))
                    .PF_MM = g.dMW(i)
                    .Molar_Weight = g.dMW(i)
                    If pnaGiven Then
                        .PF_xP = input.xP.GetValueOrDefault / pnaSum
                        .PF_xN = input.xN.GetValueOrDefault / pnaSum
                        .PF_xA = input.xA.GetValueOrDefault / pnaSum
                    End If
                End With
                Finalize(cp, i)
                result.Pseudocomponents.Add(New Compound(cp.Name, "") With {.ConstantProperties = cp, .Name = cp.Name, .PetroleumFraction = True, .MoleFraction = g.dMF(i)})
            Next

            ApplyDefined(result)
            Fit(result)
            ApplyMassFractions(result)
            ApplyContaminants(result)

            Return result

        End Function

        ''' <summary>
        ''' Molar weight and SG of a cut when only its boiling point is known: the Riazi SG of the MW
        ''' and the chosen MW correlation of NBP and SG, solved together.
        ''' </summary>
        Private Sub SolveMWandSG(tb As Double, ByRef mw As Double, ByRef sg As Double)
            mw = PseudoEstimator.MWFromNBP(tb)
            For k = 1 To 100
                sg = PropertyMethods.d15_Riazi(mw)
                Dim mwn = MWFromNBPandSG(tb, sg)
                If Double.IsNaN(mwn) OrElse mwn <= 0 Then Exit For
                If Abs(mwn - mw) < 0.000001 * mw Then
                    mw = mwn
                    Exit For
                End If
                mw = mw + 0.5 * (mwn - mw)
            Next
            sg = PropertyMethods.d15_Riazi(mw)
        End Sub

        Private Function MWFromNBPandSG(tb As Double, sg As Double) As Double
            Select Case Methods.MW
                Case "Riazi (1986)" : Return PropertyMethods.MW_Riazi(tb, sg)
                Case "Lee-Kesler (1974)" : Return PropertyMethods.MW_LeeKesler(tb, sg)
                Case Else : Return PropertyMethods.MW_Winn(tb, sg)
            End Select
        End Function

        ''' <summary>The gamma distributions of the bulk characterization (Whitson), one per property.</summary>
        Private Class GammaSplit

            Public n As Integer
            Public dMF, dMW, dSG, dTB, dV1, dV2 As Double()
            Private ReadOnly x(1000) As Double
            Private w As Double()

            Sub New(count As Integer)
                n = count
                dMF = New Double(n) {} : dMW = New Double(n) {} : dSG = New Double(n) {}
                dTB = New Double(n) {} : dV1 = New Double(n) {} : dV2 = New Double(n) {}
                For i = 0 To 1000 : x(i) = i / 1000 : Next
            End Sub

            ''' <summary>Splits one property: returns the cut averages (as deviations) and sets the mole fractions.</summary>
            Private Function Split(A As Double, B As Double, npoints As Integer, setFractions As Boolean) As Double()
                Dim curve(1000) As Double
                For i = 0 To 1000
                    curve(i) = (A / B * Log(1 / (1 - (i + 0.001) / 1000))) ^ (1 / B)
                Next
                Interpolation.ratinterpolation.buildfloaterhormannrationalinterpolant(x, 1000, 0.5, w)
                Dim q(n) As Double
                For i = 0 To n
                    q(i) = B / A * Interpolation.polinterpolation.barycentricinterpolation(x, curve, w, npoints, i / n) ^ B
                Next
                Dim avg(n) As Double
                For i = 1 To n
                    Dim val1 = Interpolation.polinterpolation.barycentricinterpolation(x, curve, w, npoints, (i - 1) / n)
                    Dim val2 = Interpolation.polinterpolation.barycentricinterpolation(x, curve, w, npoints, i / n)
                    If setFractions Then dMF(i) = Exp(-B / A * val1 ^ B) - Exp(-B / A * val2 ^ B)
                    avg(i) = 1 / dMF(i) * (A / B) ^ (1 / B) * (igammaf.incompletegammac(1 + 1 / B, q(i - 1)) - igammaf.incompletegammac(1 + 1 / B, q(i)))
                Next
                Return avg
            End Function

            Private Sub Normalize()
                Dim sum As Double = 0
                For i = 0 To dMF.Length - 1
                    If Not Double.IsNaN(dMF(i)) And Not Double.IsInfinity(dMF(i)) Then sum += dMF(i)
                Next
                For i = 0 To dMF.Length - 1
                    dMF(i) /= sum
                Next
            End Sub

            Public Sub DistMW(MW As Double, MW0 As Double)
                Dim avg = Split((MW - MW0) / MW0, 1, 1000, True)
                For i = 1 To n : dMW(i) = MW0 * (1 + avg(i)) : Next
                Normalize()
            End Sub

            Public Sub DistTB(TB As Double, TB0 As Double)
                Dim avg = Split((((TB - TB0) / TB0) / 0.689) ^ (3 / 2), 1.5, 1000, True)
                For i = 1 To n : dTB(i) = TB0 * (1 + avg(i)) : Next
                Normalize()
            End Sub

            Public Sub DistSG(SG As Double, SG0 As Double)
                Dim avg = Split((((SG - SG0) / SG0) / 0.619) ^ 3, 3, 1000, True)
                For i = 1 To n : dSG(i) = SG0 * (1 + avg(i)) : Next
                Normalize()
            End Sub

            Public Sub DistVisc(target As Double(), V As Double, V0 As Double)
                Dim avg = Split((((V - V0) / V0) / 0.619) ^ 3, 3, 999, False)
                For i = 1 To n : target(i) = V0 * (1 + avg(i)) : Next
            End Sub

        End Class

#End Region

#Region "Distillation curve"

        ''' <summary>The TBP curve (fractions 0-1, K) a distillation curve converts to.</summary>
        Public Shared Function ToTBP(input As DistillationCurveInput, ByRef fractions As Double()) As Double()

            Dim pts = input.Points.Where(Function(p) p.Temperature > 0).ToList()
            If pts.Count < 3 Then Throw New ArgumentException(L10n.T("The distillation curve needs at least three points."))

            Dim px = pts.Select(Function(p) p.Fraction).ToArray()
            Dim py = pts.Select(Function(p) p.Temperature).ToArray()

            Select Case input.CurveType
                Case DistillationCurveType.TBP
                    fractions = px
                    Return py
                Case DistillationCurveType.ASTMD86, DistillationCurveType.EFV
                    Dim t = At(px, py, 0.3, {0, 0.1, 0.3, 0.5, 0.7, 0.9, 1.0})
                    If input.CurveType = DistillationCurveType.EFV Then
                        t = DistillationCurveConversion.EFVToASTMD86_RiaziDaubert(t, CurveSG(input))
                    End If
                    fractions = {0.000001, 0.1, 0.3, 0.5, 0.7, 0.9, 1.0}
                    Return DistillationCurveConversion.ASTMD86ToPEV_Riazi(t)
                Case DistillationCurveType.ASTMD1160
                    Dim t = At(px, py, 0.3, {0, 0.1, 0.3, 0.5, 0.7, 0.9, 1.0})
                    Dim tbp = DistillationCurveConversion.ASTMD1160ToPEVsub_Wauquier(t)
                    For i = 0 To tbp.Length - 1
                        tbp(i) = DistillationCurveConversion.PEVsubToPEV_MaxwellBonnel(tbp(i), 1333, input.WatsonK)
                    Next
                    fractions = {0.000001, 0.1, 0.3, 0.5, 0.7, 0.9, 1.0}
                    Return tbp
                Case DistillationCurveType.ASTMD2887
                    Dim t = At(px, py, 0.8, {0.05, 0.1, 0.3, 0.5, 0.7, 0.9, 0.95, 1.0})
                    fractions = {0.05, 0.1, 0.3, 0.5, 0.7, 0.9, 0.95, 1.0}
                    Return DistillationCurveConversion.ASTMD2887ToPEV_Daubert(t)
            End Select

            Throw New ArgumentException(input.CurveType.ToString())

        End Function

        ''' <summary>The SG of the sample an EFV curve is converted with: the bulk API, else the SG column, else 0.85.</summary>
        Private Shared Function CurveSG(input As DistillationCurveInput) As Double
            If input.BulkAPI > 0 Then Return 141.5 / (131.5 + input.BulkAPI)
            Dim sgs = input.Points.Where(Function(p) p.SG.HasValue AndAlso p.SG.Value > 0).Select(Function(p) p.SG.Value).ToList()
            If sgs.Count > 0 Then Return sgs.Average()
            Return 0.85
        End Function

        Private Shared Function At(px As Double(), py As Double(), d As Double, targets As Double()) As Double()
            Dim w As Double() = Nothing
            Interpolation.ratinterpolation.buildfloaterhormannrationalinterpolant(px, px.Length, d, w)
            Return targets.Select(Function(t) Interpolation.polinterpolation.barycentricinterpolation(px, py, w, px.Length, t)).ToArray()
        End Function

        Private Shared Function Interp(px As List(Of Double), py As List(Of Double), x As Double) As Double
            Dim w As Double() = Nothing
            Dim ax = px.ToArray(), ay = py.ToArray()
            Interpolation.ratinterpolation.buildfloaterhormannrationalinterpolant(ax, ax.Length, 0.5, w)
            Return Interpolation.polinterpolation.barycentricinterpolation(ax, ay, w, ax.Length, x)
        End Function

        Friend Shared Function PolyT(c As Double(), fv As Double) As Double
            Return c(0) + c(1) * fv + c(2) * fv ^ 2 + c(3) * fv ^ 3 + c(4) * fv ^ 4 + c(5) * fv ^ 5 + c(6) * fv ^ 6
        End Function

        Private Shared Function PolyFV(c As Double(), fv0 As Double, t As Double) As Double
            Dim f, df As Double
            Dim cnt As Integer = 0
            Dim fv As Double = fv0
            Do
                f = -t + PolyT(c, fv)
                df = c(1) + 2 * c(2) * fv + 3 * c(3) * fv ^ 2 + 4 * c(4) * fv ^ 3 + 5 * c(5) * fv ^ 4 + 6 * c(6) * fv ^ 5
                fv = -f / df * 0.3 + fv
                If fv < 0 Then fv = Abs(fv)
                cnt += 1
            Loop Until Abs(f) < 0.000000001 Or cnt >= 1000
            Return fv
        End Function

        ''' <summary>Fits the TBP polynomial and cuts the curve, without estimating any property.</summary>
        Public Function CutCurve(input As DistillationCurveInput) As CharacterizationResult

            Dim result As New CharacterizationResult
            Dim tbpx As Double() = Nothing
            Dim tbp = ToTBP(input, tbpx)

            For i = 0 To tbp.Length - 1
                result.TBPPoints.Add(Tuple.Create(tbpx(i), tbp(i)))
            Next

            Dim Tmin = tbp.Min(), Tmax = tbp.Max()

            Dim inest(6) As Double
            If input.CurveType = DistillationCurveType.TBP Then
                Dim w2 As Double() = Nothing
                Interpolation.ratinterpolation.buildfloaterhormannrationalinterpolant(tbpx, tbpx.Length, 0.8, w2)
                inest(0) = Interpolation.polinterpolation.barycentricinterpolation(tbpx, tbp, w2, tbpx.Length, 0)
            Else
                inest(0) = Tmin
            End If
            inest(1) = 1398 : inest(2) = 4720 : inest(3) = 11821 : inest(4) = 15933 : inest(5) = 10358 : inest(6) = -3000

            Dim lmfit As New DistillationCurveConversion.TBPFit()
            Dim obj = lmfit.GetCoeffs(tbpx, tbp, inest, 0.0000000001, 0.00000001, 0.00000001, 1000)
            Dim coeff As Double() = obj(0)
            result.TBPCoefficients = coeff

            ValidateDefined(0.0, result)

            If Defined IsNot Nothing AndAlso Defined.IncludedInCurve AndAlso Defined.Compounds.Count > 0 Then
                Dim share = LightEndsMix.TotalFraction(Defined.Compounds.Select(Function(c) c.Fraction).ToArray())
                Dim curveBasis = LightEndsMix.CurveBasisName(CInt(input.Basis))
                If Not String.Equals(Defined.Basis, curveBasis, StringComparison.OrdinalIgnoreCase) Then
                    Throw New ArgumentException(L10n.T("The light ends are on the {0} basis and the curve is on the {1} basis. To cut the pseudocomponents above the light ends, give the light ends on the basis of the curve.", BasisName(Defined.Basis), BasisName(curveBasis)))
                End If
                Dim tstart = PolyT(coeff, share)
                If tstart >= Tmax Then
                    Throw New ArgumentException(L10n.T("The light ends take {0:N2} % of the crude, which is past the top of the distillation curve.", share * 100))
                End If
                Tmin = tstart
            End If

            Dim fvStart = tbpx.Min()
            If input.CutTemperatures IsNot Nothing AndAlso input.CutTemperatures.Count > 0 Then
                Dim temps = input.CutTemperatures.OrderBy(Function(t) t).ToList()
                Dim np = temps.Count + 1
                Dim t0 = Tmin, fv0 = fvStart
                For i = 0 To np - 1
                    Dim tc As New CurveCut With {.InitialTemperature = t0, .FinalTemperature = If(i = np - 1, Tmax, temps(i))}
                    tc.InitialFraction = PolyFV(coeff, fv0, tc.InitialTemperature)
                    tc.FinalFraction = PolyFV(coeff, fv0, tc.FinalTemperature)
                    tc.MidFraction = tc.InitialFraction + (tc.FinalFraction - tc.InitialFraction) / 2
                    tc.MidTemperature = PolyT(coeff, tc.MidFraction)
                    result.Cuts.Add(tc)
                    fv0 = tc.FinalFraction
                    If i < np - 1 Then t0 = temps(i)
                Next
            Else
                Dim np = Math.Max(1, input.NumberOfCuts)
                Dim deltaT = (Tmax - Tmin) / np
                Dim t0 = Tmin, fv0 = fvStart
                For i = 0 To np - 1
                    Dim tc As New CurveCut With {.InitialTemperature = t0, .FinalTemperature = t0 + deltaT}
                    tc.InitialFraction = PolyFV(coeff, fv0, tc.InitialTemperature)
                    tc.FinalFraction = PolyFV(coeff, fv0, tc.FinalTemperature)
                    tc.MidFraction = tc.InitialFraction + (tc.FinalFraction - tc.InitialFraction) / 2
                    tc.MidTemperature = PolyT(coeff, tc.MidFraction)
                    result.Cuts.Add(tc)
                    t0 += deltaT
                    fv0 = tc.FinalFraction
                Next
            End If

            Return result

        End Function

        ''' <summary>Characterizes a distillation curve: cuts it and estimates the properties of each cut.</summary>
        Public Function CharacterizeCurve(input As DistillationCurveInput) As CharacterizationResult

            Dim result = CutCurve(input)

            Dim pts = input.Points
            Dim Data = Function(sel As Func(Of DistillationCurvePoint, Double?)) As Tuple(Of List(Of Double), List(Of Double))
                           Dim xs As New List(Of Double), ys As New List(Of Double)
                           For Each p In pts
                               Dim v = sel(p)
                               If v.HasValue AndAlso Not Double.IsNaN(v.Value) Then
                                   xs.Add(p.Fraction) : ys.Add(v.Value)
                               End If
                           Next
                           Return Tuple.Create(xs, ys)
                       End Function

            Dim mwData = Data(Function(p) p.MW)
            Dim sgData = Data(Function(p) p.SG)
            Dim v1Data = Data(Function(p) p.Viscosity1)
            Dim v2Data = Data(Function(p) p.Viscosity2)
            Dim pData = Data(Function(p) p.xP)
            Dim nData = Data(Function(p) p.xN)
            Dim aData = Data(Function(p) p.xA)

            Dim hasMW = mwData.Item1.Count >= 2
            Dim hasSG = sgData.Item1.Count >= 2
            Dim hasVisc = v1Data.Item1.Count >= 2 AndAlso v2Data.Item1.Count >= 2

            Dim i = 0
            For Each tc In result.Cuts

                Dim cp As New ConstantProperties()
                With cp
                    .NBP = tc.MidTemperature

                    If hasVisc Then
                        .PF_v1 = Abs(Interp(v1Data.Item1, v1Data.Item2, tc.MidFraction))
                        .PF_v2 = Abs(Interp(v2Data.Item1, v2Data.Item2, tc.MidFraction))
                        .PF_Tv1 = input.ViscosityT1
                        .PF_Tv2 = input.ViscosityT2
                    End If

                    If Not hasSG Then
                        Select Case Methods.SG
                            Case "Viscosity Data"
                                If .PF_v1.GetValueOrDefault <> 0 And .PF_v2.GetValueOrDefault <> 0 Then .PF_SG = PropertyMethods.d15_v37v98(.PF_v1, .PF_v2)
                            Case Else
                                If .PF_MM.GetValueOrDefault = 0 Then .PF_MM = PseudoEstimator.MWFromNBP(.NBP.GetValueOrDefault)
                                .PF_SG = PropertyMethods.d15_Riazi(.PF_MM)
                        End Select
                        If .PF_SG.GetValueOrDefault <= 0 Then
                            If .PF_MM.GetValueOrDefault = 0 Then .PF_MM = PseudoEstimator.MWFromNBP(.NBP.GetValueOrDefault)
                            .PF_SG = PropertyMethods.d15_Riazi(.PF_MM)
                        End If
                    Else
                        .PF_SG = Interp(sgData.Item1, sgData.Item2, tc.MidFraction)
                        If input.SGAt20C Then .PF_SG = PropertyMethods.d15d20(.PF_SG)
                    End If

                    If Not hasVisc Then
                        .PF_Tv1 = 311
                        .PF_Tv2 = 372
                        Select Case Methods.Viscosity
                            Case "Beg-Amin (1979)"
                                .PF_v1 = PropertyMethods.ViscT_Beg_Amin(.PF_Tv1, (.NBP.GetValueOrDefault / 0.9013) ^ (1 / 1.0176), .PF_SG)
                                .PF_v2 = PropertyMethods.ViscT_Beg_Amin(.PF_Tv2, (.NBP.GetValueOrDefault / 0.9013) ^ (1 / 1.0176), .PF_SG)
                            Case Else
                                .PF_v1 = PropertyMethods.Visc37_Abbott(.NBP, .PF_SG)
                                .PF_v2 = PropertyMethods.Visc98_Abbott(.NBP, .PF_SG)
                        End Select
                    End If

                    .PF_vA = PropertyMethods.ViscWaltherASTM_A(.PF_Tv1, .PF_v1, .PF_Tv2, .PF_v2)
                    .PF_vB = PropertyMethods.ViscWaltherASTM_B(.PF_Tv1, .PF_v1, .PF_Tv2, .PF_v2)

                    If hasMW Then
                        .PF_MM = Interp(mwData.Item1, mwData.Item2, tc.MidFraction)
                    Else
                        Select Case Methods.MW
                            Case "Riazi (1986)" : .PF_MM = PropertyMethods.MW_Riazi(.NBP.GetValueOrDefault, .PF_SG.GetValueOrDefault)
                            Case "Lee-Kesler (1974)" : .PF_MM = PropertyMethods.MW_LeeKesler(.NBP.GetValueOrDefault, .PF_SG.GetValueOrDefault)
                            Case "Farah (2006)" : .PF_MM = PropertyMethods.MW_Farah(.PF_vA.GetValueOrDefault, .PF_vB.GetValueOrDefault, .PF_SG.GetValueOrDefault, .NBP.GetValueOrDefault)
                            Case Else : .PF_MM = PropertyMethods.MW_Winn(.NBP.GetValueOrDefault, .PF_SG.GetValueOrDefault)
                        End Select
                    End If
                    .Molar_Weight = .PF_MM

                    If pData.Item1.Count >= 2 Then .PF_xP = Interp(pData.Item1, pData.Item2, tc.MidFraction)
                    If nData.Item1.Count >= 2 Then .PF_xN = Interp(nData.Item1, nData.Item2, tc.MidFraction)
                    If aData.Item1.Count >= 2 Then .PF_xA = Interp(aData.Item1, aData.Item2, tc.MidFraction)
                End With

                i += 1
                result.Pseudocomponents.Add(New Compound("", "") With {.ConstantProperties = cp, .PetroleumFraction = True})

            Next

            CurveFractions(input, result)

            If input.BulkMW > 0 Then
                Dim mixtMW = result.Pseudocomponents.Sum(Function(c) c.MoleFraction.GetValueOrDefault * c.ConstantProperties.Molar_Weight)
                Dim sumx = result.Pseudocomponents.Sum(Function(c) c.MoleFraction.GetValueOrDefault)
                Dim facm = input.BulkMW / (mixtMW / sumx)
                For Each c In result.Pseudocomponents
                    c.ConstantProperties.Molar_Weight *= facm
                    c.ConstantProperties.PF_MM = c.ConstantProperties.Molar_Weight
                Next
                CurveFractions(input, result)
            End If

            If input.BulkAPI > 0 Then
                Dim sumw = result.Pseudocomponents.Sum(Function(c) c.MassFraction.GetValueOrDefault)
                Dim mixtD = result.Pseudocomponents.Sum(Function(c) c.MassFraction.GetValueOrDefault * c.ConstantProperties.PF_SG.GetValueOrDefault) / sumw
                Dim facd = 141.5 / (131.5 + input.BulkAPI) / mixtD
                For Each c In result.Pseudocomponents
                    c.ConstantProperties.PF_SG *= facd
                Next
                CurveFractions(input, result)
            End If

            i = 0
            For Each c In result.Pseudocomponents
                i += 1
                Finalize(CType(c.ConstantProperties, ConstantProperties), i)
                c.Name = c.ConstantProperties.Name
            Next

            Fit(result)
            ApplyMassFractions(result)
            ApplyContaminants(result)

            Return result

        End Function

        ''' <summary>Mole fractions of the cuts from their share of the curve, then the light ends' share.</summary>
        Private Sub CurveFractions(input As DistillationCurveInput, result As CharacterizationResult)

            Dim cuts = result.Cuts
            Dim comps = result.Pseudocomponents
            Dim span = cuts(cuts.Count - 1).FinalFraction - cuts(0).InitialFraction
            Dim raw(comps.Count - 1) As Double
            For k = 0 To comps.Count - 1
                Dim share = (cuts(k).FinalFraction - cuts(k).InitialFraction) / span
                Dim cp = comps(k).ConstantProperties
                Select Case input.Basis
                    Case DistillationCurveBasis.LiquidVolume : raw(k) = share * cp.PF_SG.GetValueOrDefault / cp.Molar_Weight
                    Case DistillationCurveBasis.Mass : raw(k) = share / cp.Molar_Weight
                    Case Else : raw(k) = share
                End Select
            Next
            Dim sum = raw.Sum()
            For k = 0 To comps.Count - 1
                comps(k).MoleFraction = raw(k) / sum
            Next

            ApplyDefined(result)
            ApplyMassFractions(result)

        End Sub

#End Region

#Region "Table of pseudocomponents"

        ''' <summary>
        ''' Makes one pseudocomponent per row of a table. Each row needs at least one of MW, NBP and SG;
        ''' the correlations fill in the rest, and the values the row gives are kept.
        ''' </summary>
        Public Function CharacterizeTable(rows As IList(Of PseudoCompoundInput), Optional moleFractions As IList(Of Double) = Nothing) As CharacterizationResult

            Dim result As New CharacterizationResult
            Dim estimator As New PseudoEstimator With {.MWMethod = Methods.MW, .TcMethod = Methods.Tc, .PcMethod = Methods.Pc, .AFMethod = Methods.AcentricFactor}

            For i = 0 To rows.Count - 1
                Dim cp = estimator.Estimate(rows(i), i)
                If String.IsNullOrWhiteSpace(cp.Name) Then
                    cp.Name = Prefix & "_NBP_" & CInt(cp.NBP.GetValueOrDefault - 273.15).ToString()
                End If
                cp.CAS_Number = IdNumber.ToString() & "-" & (i + 1).ToString()
                cp.ID = -IdNumber - i
                Dim x = If(moleFractions IsNot Nothing AndAlso i < moleFractions.Count, moleFractions(i), 1.0 / rows.Count)
                result.Pseudocomponents.Add(New Compound(cp.Name, "") With {.ConstantProperties = cp, .Name = cp.Name, .PetroleumFraction = True, .MoleFraction = x})
            Next

            Fit(result)
            ApplyMassFractions(result)
            ApplyContaminants(result)

            Return result

        End Function

#End Region

#Region "Shared steps"

        Private Sub Finalize(cp As ConstantProperties, i As Integer)
            PseudoBuilder.FinalizeCompoundProperties(cp, Methods.Tc, Methods.Pc, Methods.AcentricFactor)
            If Not Double.IsNaN(cp.NBP.GetValueOrDefault) Then
                cp.Name = Prefix & "_NBP_" & CInt(cp.NBP.GetValueOrDefault - 273.15).ToString()
                cp.CAS_Number = IdNumber.ToString() & "-" & CInt(cp.NBP.GetValueOrDefault()).ToString()
            Else
                cp.Name = Prefix & "_NBP_" & i.ToString()
                cp.CAS_Number = IdNumber.ToString() & "-" & i.ToString()
            End If
            cp.ID = -IdNumber - i + 1
        End Sub

        ''' <summary>The name of a basis (Mole, Mass or Volume) in the language of the interface, for the messages.</summary>
        Public Shared Function BasisName(basis As String) As String
            Select Case If(basis, "").ToLowerInvariant()
                Case "mole" : Return L10n.T("Molar").ToLower(Globalization.CultureInfo.CurrentUICulture)
                Case "mass" : Return L10n.T("Mass").ToLower(Globalization.CultureInfo.CurrentUICulture)
                Case Else : Return L10n.T("Volume").ToLower(Globalization.CultureInfo.CurrentUICulture)
            End Select
        End Function

        ''' <summary>Two cuts that round to the same boiling point would share a name: the second one gets a suffix.</summary>
        Private Shared Sub UniqueNames(result As CharacterizationResult)
            Dim used As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For Each c In result.Pseudocomponents
                Dim baseName = c.ConstantProperties.Name, name = baseName, k = 2
                While used.Contains(name)
                    name = baseName & "_" & k
                    k += 1
                End While
                used.Add(name)
                c.ConstantProperties.Name = name
                c.Name = name
            Next
        End Sub

        Private Sub Fit(result As CharacterizationResult)
            UniqueNames(result)
            PseudoBuilder.FitPseudoParameters(result.PseudocomponentDictionary(), Flowsheet, Methods.AdjustAcentricFactor, Methods.AdjustRackett)
        End Sub

        ''' <summary>The record of a compound of the defined composition, by name, or Nothing.</summary>
        Public Function DefinedProperties(name As String) As ICompoundConstantProperties
            If Flowsheet IsNot Nothing Then
                If Flowsheet.AvailableCompounds.ContainsKey(name) Then Return Flowsheet.AvailableCompounds(name)
                If Flowsheet.SelectedCompounds.ContainsKey(name) Then Return Flowsheet.SelectedCompounds(name)
            End If
            If AvailableCompounds IsNot Nothing AndAlso AvailableCompounds.ContainsKey(name) Then Return AvailableCompounds(name)
            Return Nothing
        End Function

        Private Function PackageForDensity() As PropertyPackages.PropertyPackage
            If Flowsheet IsNot Nothing AndAlso Flowsheet.PropertyPackages.Count > 0 Then
                Return CType(Flowsheet.PropertyPackages.Values.First(), PropertyPackages.PropertyPackage)
            End If
            Return New PropertyPackages.PengRobinsonPropertyPackage()
        End Function

        ''' <summary>Checks the defined composition; the warnings go to the result, the rest throws.</summary>
        Private Sub ValidateDefined(plusMW0 As Double, result As CharacterizationResult)

            If Defined Is Nothing OrElse Defined.Compounds.Count = 0 Then Exit Sub

            Dim names = Defined.Compounds.Select(Function(c) c.Name.Trim()).ToList()
            For Each n In names
                If DefinedProperties(n) Is Nothing Then
                    Throw New ArgumentException(L10n.T("'{0}' is not in the compound database. Check the spelling against the compound list.", n))
                End If
            Next
            Dim props = names.Select(Function(n) DefinedProperties(n)).ToList()

            Dim issues As IEnumerable(Of LightEndsMix.Issue)
            If plusMW0 > 0 Then
                issues = LightEndsMix.ValidateAgainstPlusFraction(names, props.Select(Function(c) c.Molar_Weight).ToList(), props.Select(Function(c) c.IsPF = 1).ToList(), plusMW0)
            Else
                issues = LightEndsMix.Validate(names, props.Select(Function(c) c.Normal_Boiling_Point).ToList(), props.Select(Function(c) c.IsPF = 1).ToList())
            End If

            Dim blocking = LightEndsMix.BlockingMessage(issues)
            If blocking <> "" Then Throw New ArgumentException(blocking)
            result.Warnings.AddRange(issues.Where(Function(x) Not x.Blocking).Select(Function(x) x.Message))

        End Sub

        ''' <summary>Scales the pseudocomponents down to the share of the fluid that the defined composition leaves them.</summary>
        Private Sub ApplyDefined(result As CharacterizationResult)

            result.DefinedMoleFractions.Clear()
            If Defined Is Nothing OrElse Defined.Compounds.Count = 0 OrElse result.Pseudocomponents.Count = 0 Then Exit Sub

            Dim props = Defined.Compounds.Select(Function(c) DefinedProperties(c.Name.Trim())).ToList()
            Dim volume = String.Equals(Defined.Basis, LightEndsMix.VolumeBasis, StringComparison.OrdinalIgnoreCase)
            Dim sgvalues = props.Select(Function(c) If(volume, DefinedSG(c), 0.0)).ToArray()
            Dim pseudos = result.Pseudocomponents

            Dim definedx As Double() = Nothing, pseudox As Double() = Nothing
            LightEndsMix.Combine(Defined.Compounds.Select(Function(c) c.Fraction).ToArray(),
                                 props.Select(Function(c) c.Molar_Weight).ToArray(), sgvalues, Defined.Basis,
                                 pseudos.Select(Function(c) c.MoleFraction.GetValueOrDefault()).ToArray(),
                                 pseudos.Select(Function(c) c.ConstantProperties.Molar_Weight).ToArray(),
                                 pseudos.Select(Function(c) c.ConstantProperties.PF_SG.GetValueOrDefault()).ToArray(),
                                 definedx, pseudox)

            For p = 0 To pseudos.Count - 1
                pseudos(p).MoleFraction = pseudox(p)
            Next
            For i = 0 To Defined.Compounds.Count - 1
                Dim name = props(i).Name
                If result.DefinedMoleFractions.ContainsKey(name) Then
                    result.DefinedMoleFractions(name) += definedx(i)
                Else
                    result.DefinedMoleFractions(name) = definedx(i)
                End If
            Next

        End Sub

        ''' <summary>The SG a defined compound counts with on the volume basis: its liquid density at 15.6 C.</summary>
        Private Function DefinedSG(cp As ICompoundConstantProperties) As Double
            Dim density As Double
            Try
                density = PackageForDensity().AUX_LIQDENSi(cp, 288.706)
            Catch ex As Exception
                Throw New ArgumentException(L10n.T("The liquid density of '{0}' at 15.6 C could not be computed ({1}), and the volume basis needs it. Give the composition on the mole or the mass basis instead.", cp.Name, ex.Message))
            End Try
            If density <= 0.0 OrElse Double.IsNaN(density) OrElse Double.IsInfinity(density) Then
                Throw New ArgumentException(L10n.T("The liquid density of '{0}' at 15.6 C came out as {1:G4}, and the volume basis needs a real one. Give the composition on the mole or the mass basis instead.", cp.Name, density))
            End If
            Return density / 999.0
        End Function

        ''' <summary>Mass fractions of the pseudocomponents in the whole fluid, defined compounds included.</summary>
        Private Sub ApplyMassFractions(result As CharacterizationResult)
            Dim wtotal As Double = 0
            For Each c In result.Pseudocomponents
                wtotal += c.MoleFraction.GetValueOrDefault * c.ConstantProperties.Molar_Weight
            Next
            For Each d In result.DefinedMoleFractions
                wtotal += d.Value * DefinedProperties(d.Key).Molar_Weight
            Next
            If wtotal <= 0 Then Exit Sub
            For Each c In result.Pseudocomponents
                c.MassFraction = c.MoleFraction.GetValueOrDefault * c.ConstantProperties.Molar_Weight / wtotal
            Next
        End Sub

        ''' <summary>Distributes the bulk contaminants over the pseudocomponents by their share of the mass.</summary>
        Private Sub ApplyContaminants(result As CharacterizationResult)
            If Contaminants Is Nothing OrElse Contaminants.Count = 0 OrElse Contaminants.Values.All(Function(v) v <= 0) Then Exit Sub
            Dim assay = ContaminantAssay()
            Dim pseudos = result.Pseudocomponents.Cast(Of ICompound)().ToList()
            Dim w = result.Pseudocomponents.Select(Function(c) c.MassFraction.GetValueOrDefault).ToList()
            SharedClasses.Utilities.PetroleumCharacterization.Contaminants.ContaminantDistributor.ApplyContaminants(pseudos, w, assay)
        End Sub

        ''' <summary>An assay that carries only the bulk contaminants, as the distributor reads them.</summary>
        Public Function ContaminantAssay() As AssayData
            Dim a As New AssayData()
            WriteContaminants(a)
            Return a
        End Function

        ''' <summary>Writes the bulk contaminants into an assay.</summary>
        Public Sub WriteContaminants(a As AssayData)
            If Contaminants Is Nothing Then Exit Sub
            For Each kv In Contaminants
                If kv.Value <= 0 Then Continue For
                Select Case kv.Key
                    Case ContaminantKeys.K_WtPctSulfur : a.BulkSulfurWtPct = kv.Value
                    Case ContaminantKeys.K_WtPctNitrogen : a.BulkNitrogenWtPct = kv.Value
                    Case ContaminantKeys.K_MercaptanSulfurWtPct : a.BulkMercaptanSulfurWtPct = kv.Value
                    Case ContaminantKeys.K_Ni_ppm_wt : a.BulkNiPpm = kv.Value
                    Case ContaminantKeys.K_V_ppm_wt : a.BulkVPpm = kv.Value
                    Case ContaminantKeys.K_Fe_ppm_wt : a.BulkFePpm = kv.Value
                    Case ContaminantKeys.K_Na_ppm_wt : a.BulkNaPpm = kv.Value
                    Case ContaminantKeys.K_CCR_wt_pct : a.BulkCCRWtPct = kv.Value
                    Case ContaminantKeys.K_AsphaltenesWtPct : a.BulkAsphaltenesWtPct = kv.Value
                    Case ContaminantKeys.K_TAN_mgKOH_per_g : a.BulkTAN = kv.Value
                End Select
            Next
        End Sub

        ''' <summary>Reads the bulk contaminants of an assay.</summary>
        Public Shared Function ReadContaminants(a As AssayData) As Dictionary(Of String, Double)
            Dim d As New Dictionary(Of String, Double)
            Dim add = Sub(k As String, v As Double)
                          If v > 0 Then d(k) = v
                      End Sub
            add(ContaminantKeys.K_WtPctSulfur, a.BulkSulfurWtPct)
            add(ContaminantKeys.K_WtPctNitrogen, a.BulkNitrogenWtPct)
            add(ContaminantKeys.K_MercaptanSulfurWtPct, a.BulkMercaptanSulfurWtPct)
            add(ContaminantKeys.K_Ni_ppm_wt, a.BulkNiPpm)
            add(ContaminantKeys.K_V_ppm_wt, a.BulkVPpm)
            add(ContaminantKeys.K_Fe_ppm_wt, a.BulkFePpm)
            add(ContaminantKeys.K_Na_ppm_wt, a.BulkNaPpm)
            add(ContaminantKeys.K_CCR_wt_pct, a.BulkCCRWtPct)
            add(ContaminantKeys.K_AsphaltenesWtPct, a.BulkAsphaltenesWtPct)
            add(ContaminantKeys.K_TAN_mgKOH_per_g, a.BulkTAN)
            Return d
        End Function

#End Region

#Region "Assays"

        ''' <summary>The assay of a bulk characterization, as the simulation stores it.</summary>
        Public Function ToAssay(input As BulkFractionInput, name As String) As AssayData
            Dim a As New AssayData(input.MW, input.SG, input.NBP, input.T1, input.T2, input.V1, input.V2) With {.Name = name}
            WriteContaminants(a)
            WriteDefined(a)
            Return a
        End Function

        ''' <summary>The assay of a curve characterization, as the simulation stores it. The columns stay aligned with the fractions.</summary>
        Public Function ToAssay(input As DistillationCurveInput, name As String) As AssayData
            Dim pts = input.Points
            Dim px As New ArrayList(pts.Select(Function(p) p.Fraction).ToList())
            Dim pt As New ArrayList(pts.Select(Function(p) p.Temperature).ToList())
            Dim col = Function(sel As Func(Of DistillationCurvePoint, Double?)) As ArrayList
                          If pts.All(Function(p) sel(p).HasValue) Then Return New ArrayList(pts.Select(Function(p) sel(p).Value).ToList())
                          Return New ArrayList()
                      End Function
            Dim curveBasis = LightEndsMix.CurveBasisName(CInt(input.Basis))
            Dim a As New AssayData(input.WatsonK, input.BulkMW, input.BulkAPI, input.ViscosityT1, input.ViscosityT2, CInt(input.CurveType), If(input.SGAt20C, "SG20", "SG60"),
                                   px, pt, col(Function(p) p.MW), col(Function(p) p.SG), col(Function(p) p.Viscosity1), col(Function(p) p.Viscosity2))
            a.Name = name
            a.CurveBasis = curveBasis
            a.SGCurveType = If(input.SGAt20C, "SG20", "SG60")
            WriteContaminants(a)
            WriteDefined(a)
            Return a
        End Function

        Private Sub WriteDefined(a As AssayData)
            If Defined Is Nothing Then Exit Sub
            a.LightEndsCompounds = Defined.Compounds.Select(Function(c) c.Name).ToList()
            a.LightEndsFractions = Defined.Compounds.Select(Function(c) c.Fraction).ToList()
            a.LightEndsBasis = Defined.Basis
            a.LightEndsIncludedInCurve = Defined.IncludedInCurve
        End Sub

        ''' <summary>Reads the defined composition (light ends) of an assay, or Nothing when it doesn't have any.</summary>
        Public Shared Function ReadDefined(a As AssayData) As DefinedComposition
            If a.LightEndsCompounds Is Nothing OrElse a.LightEndsCompounds.Count = 0 Then Return Nothing
            Dim d As New DefinedComposition With {.Basis = If(String.IsNullOrEmpty(a.LightEndsBasis), LightEndsMix.MoleBasis, a.LightEndsBasis), .IncludedInCurve = a.LightEndsIncludedInCurve}
            For i = 0 To a.LightEndsCompounds.Count - 1
                Dim f = If(a.LightEndsFractions IsNot Nothing AndAlso i < a.LightEndsFractions.Count, a.LightEndsFractions(i), 0.0)
                d.Compounds.Add(New DefinedCompound With {.Name = a.LightEndsCompounds(i), .Fraction = f})
            Next
            Return d
        End Function

        ''' <summary>The bulk input of a bulk assay.</summary>
        Public Shared Function BulkInputFromAssay(a As AssayData) As BulkFractionInput
            Return New BulkFractionInput With {.MW = a.MW, .SG = a.SG60, .NBP = a.NBPAVG, .T1 = If(a.T1 > 0, a.T1, 37.78 + 273.15),
                .T2 = If(a.T2 > 0, a.T2, 98.89 + 273.15), .V1 = a.V1, .V2 = a.V2}
        End Function

        ''' <summary>
        ''' The curve input of a curve assay. Assays saved by the old characterization window may have
        ''' a column shorter than the fractions; such a column is read from the top, as that window did.
        ''' </summary>
        Public Shared Function CurveInputFromAssay(a As AssayData) As DistillationCurveInput
            Dim input As New DistillationCurveInput With {.CurveType = CType(Math.Max(0, Math.Min(4, a.NBPType)), DistillationCurveType),
                .WatsonK = If(a.K_API > 0, a.K_API, 12), .BulkMW = a.MW, .BulkAPI = a.API,
                .ViscosityT1 = If(a.T1 > 0, a.T1, 37.78 + 273.15), .ViscosityT2 = If(a.T2 > 0, a.T2, 98.89 + 273.15),
                .SGAt20C = String.Equals(a.SGCurveType, "SG20", StringComparison.OrdinalIgnoreCase)}
            If a.CurveBasis IsNot Nothing Then
                Dim b = a.CurveBasis.ToLowerInvariant()
                If b.Contains("mol") Then
                    input.Basis = DistillationCurveBasis.Mole
                ElseIf b.Contains("mass") OrElse b.Contains("weight") OrElse b.Contains("wt") Then
                    input.Basis = DistillationCurveBasis.Mass
                Else
                    input.Basis = DistillationCurveBasis.LiquidVolume
                End If
            End If
            Dim item = Function(list As ArrayList, k As Integer) As Double?
                           If list Is Nothing OrElse k >= list.Count Then Return Nothing
                           Return Convert.ToDouble(list(k))
                       End Function
            If a.PX IsNot Nothing Then
                For k = 0 To a.PX.Count - 1
                    input.Points.Add(New DistillationCurvePoint With {.Fraction = Convert.ToDouble(a.PX(k)), .Temperature = item(a.PY_NBP, k).GetValueOrDefault,
                        .MW = item(a.PY_MW, k), .SG = item(a.PY_SG, k), .Viscosity1 = item(a.PY_V1, k), .Viscosity2 = item(a.PY_V2, k)})
                Next
            End If
            Return input
        End Function

#End Region

#Region "Flowsheet"

        ''' <summary>
        ''' A material stream that carries the characterized fluid, with the property package of the
        ''' flowsheet (Peng-Robinson when there isn't one). It isn't added to the flowsheet.
        ''' </summary>
        Public Function CreateStream(result As CharacterizationResult) As Streams.MaterialStream
            Dim ms As New Streams.MaterialStream("", "")
            If Flowsheet IsNot Nothing Then ms.SetFlowsheet(Flowsheet)
            ms.PropertyPackage = PackageForDensity()
            For Each phase In ms.Phases.Values
                For Each c In result.Pseudocomponents
                    phase.Compounds.Add(c.Name, New Compound(c.Name, "") With {.ConstantProperties = c.ConstantProperties})
                Next
            Next
            For Each c In result.Pseudocomponents
                With ms.Phases(0).Compounds(c.Name)
                    .MoleFraction = c.MoleFraction
                    .MassFraction = c.MassFraction
                    .ExtraProperties = c.ExtraProperties
                End With
            Next
            Return ms
        End Function

        ''' <summary>The quality check report of a characterization against its assay.</summary>
        Public Function QualityReport(result As CharacterizationResult, assay As AssayData) As String
            Dim qc As New QualityCheck(assay, CreateStream(result))
            Return qc.GetQualityCheckReport()
        End Function

        ''' <summary>
        ''' Adds the pseudocomponents and the defined compounds to the flowsheet and, when a stream name
        ''' is given, a material stream with the composition of the fluid.
        ''' </summary>
        ''' <returns>The stream that was added, or Nothing.</returns>
        Public Shared Function AddToFlowsheet(flowsheet As IFlowsheet, result As CharacterizationResult,
                                              Optional streamName As String = Nothing,
                                              Optional temperature As Double = 298.15, Optional pressure As Double = 101325,
                                              Optional massFlow As Double = 1.0) As ISimulationObject

            For Each c In result.Pseudocomponents
                AddCompound(flowsheet, c.ConstantProperties)
            Next
            For Each name In result.DefinedMoleFractions.Keys
                If Not flowsheet.SelectedCompounds.ContainsKey(name) AndAlso flowsheet.AvailableCompounds.ContainsKey(name) Then
                    AddCompound(flowsheet, flowsheet.AvailableCompounds(name))
                End If
            Next

            If String.IsNullOrWhiteSpace(streamName) Then Return Nothing

            Dim obj = flowsheet.AddObject(Enums.GraphicObjects.ObjectType.MaterialStream, 100, 100, streamName.Trim())
            Dim ms = CType(obj, Streams.MaterialStream)
            Dim x As New Dictionary(Of String, Double)
            For Each c In result.Pseudocomponents
                x(c.Name) = c.MoleFraction.GetValueOrDefault
            Next
            For Each d In result.DefinedMoleFractions
                x(d.Key) = d.Value
            Next
            Dim total = x.Values.Sum()
            Dim comp(ms.Phases(0).Compounds.Count - 1) As Double
            Dim k = 0
            For Each name In ms.Phases(0).Compounds.Keys
                comp(k) = If(x.ContainsKey(name) AndAlso total > 0, x(name) / total, 0.0)
                k += 1
            Next
            ms.SetOverallComposition(comp)
            For Each c In result.Pseudocomponents
                If ms.Phases(0).Compounds.ContainsKey(c.Name) AndAlso c.ExtraProperties IsNot Nothing Then
                    For Each ph In ms.Phases.Values
                        If ph.Compounds.ContainsKey(c.Name) Then ph.Compounds(c.Name).ExtraProperties = c.ExtraProperties
                    Next
                End If
            Next
            ms.SetTemperature(temperature)
            ms.SetPressure(pressure)
            ms.SetMassFlow(massFlow)
            Return obj

        End Function

        ''' <summary>Adds one compound record to the flowsheet and to every stream it already has.</summary>
        Public Shared Sub AddCompound(flowsheet As IFlowsheet, cp As ICompoundConstantProperties)
            If flowsheet.SelectedCompounds.ContainsKey(cp.Name) Then Exit Sub
            CompoundEditing.CompoundEditor.ImportCompound(flowsheet, cp)
        End Sub

#End Region

    End Class

End Namespace
