Imports DWSIM.Interfaces
Imports DWSIM.Thermodynamics.BaseClasses
Imports DWSIM.Localization

Namespace Utilities.PetroleumCharacterization

    ''' <summary>
    ''' Splits a plus fraction into pseudocomponents from its bulk properties. Kept for the scripts
    ''' that call it; the work is done by <see cref="FluidCharacterizer.CharacterizeBulk"/>.
    ''' </summary>
    Public Class GenerateCompounds

        Public m_comps As New System.Collections.Generic.Dictionary(Of String, BaseClasses.Compound)

        ''' <summary>One row per pseudocomponent: name, mole fraction, NBP, SG, MW, Tc, Pc, w, v1, v2, PR and SRK volume shifts.</summary>
        Public data As New List(Of String())

        Public Function GenerateCompounds(prefix As String, count As Integer, TCcorr As String, PCcorr As String, AFcorr As String, MWcorr As String, AdjustAF As Boolean, AdjustZR As Boolean, mwi As Nullable(Of Double), sgi As Nullable(Of Double),
                                                tbi As Nullable(Of Double), v1i As Nullable(Of Double), v2i As Nullable(Of Double),
                                                t1i As Nullable(Of Double), t2i As Nullable(Of Double),
                                                _mw0 As Double, _sg0 As Double, _tb0 As Double) As Dictionary(Of String, ICompound)

            If mwi Is Nothing And sgi Is Nothing And tbi Is Nothing Then
                Throw New Exception(L10n.T("Invalid input data. You must provide at least one assay property."))
            End If

            Dim ch As New FluidCharacterizer With {.NamePrefix = prefix.Trim(New Char() {"_"c, " "c})}
            With ch.Methods
                .Tc = TCcorr
                .Pc = PCcorr
                .AcentricFactor = AFcorr
                .MW = MWcorr
                .AdjustAcentricFactor = AdjustAF
                .AdjustRackett = AdjustZR
            End With

            Dim input As New BulkFractionInput With {
                .NumberOfPseudocomponents = count,
                .MW = mwi.GetValueOrDefault, .SG = sgi.GetValueOrDefault, .NBP = tbi.GetValueOrDefault,
                .V1 = v1i.GetValueOrDefault, .V2 = v2i.GetValueOrDefault,
                .MW0 = _mw0, .SG0 = _sg0, .NBP0 = _tb0}
            If t1i.HasValue Then input.T1 = t1i.Value
            If t2i.HasValue Then input.T2 = t2i.Value

            Dim result = ch.CharacterizeBulk(input)

            Dim ccol As New Dictionary(Of String, ICompound)
            data.Clear()
            m_comps.Clear()
            For Each c In result.Pseudocomponents
                Dim cp = c.ConstantProperties
                If Double.IsNaN(cp.Critical_Temperature) OrElse Double.IsNaN(cp.Critical_Pressure) OrElse Double.IsNaN(cp.Acentric_Factor) Then
                    Throw New Exception(L10n.T("Invalid characterization, please try different parameters/settings and try again."))
                End If
                ccol.Add(c.Name, c)
                m_comps.Add(c.Name, c)
                data.Add(New String() {c.Name, c.MoleFraction.GetValueOrDefault.ToString, cp.NBP.GetValueOrDefault.ToString, cp.PF_SG.ToString,
                                       cp.PF_MM.GetValueOrDefault.ToString, cp.Critical_Temperature.ToString, cp.Critical_Pressure.ToString,
                                       cp.Acentric_Factor.ToString, cp.PF_v1.GetValueOrDefault.ToString, cp.PF_v2.GetValueOrDefault.ToString,
                                       cp.PR_Volume_Translation_Coefficient.ToString, cp.SRK_Volume_Translation_Coefficient.ToString})
            Next

            Return ccol

        End Function

    End Class

End Namespace
