'    Performance maps of compressors and expanders.
'    Copyright 2026 Daniel Wagner Oliveira de Medeiros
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
Imports DWSIM.SharedClasses
Imports DWSIM.Localization
Imports DWSIM.UnitOperations.UnitOperations.Auxiliary
Imports DWSIM.MathOps.MathEx.Interpolation

Namespace UnitOperations

    ''' <summary>
    ''' Reads the performance map of a compressor or an expander: one set of head, power and efficiency curves for each
    ''' measured speed. Each curve is read along its own flow axis, and the readings are then interpolated across the
    ''' measured speeds.
    ''' </summary>
    Friend Module MachineCurveMaps

        ''' <summary>
        ''' Builds the message for a flow outside the range of a curve: the label of the curve ("head curve"...), the speed
        ''' the curve was measured at (RPM), and the flow, the lowest and the highest flow of the curve, already formatted,
        ''' followed by their unit.
        ''' </summary>
        Public Delegate Function OutsideCurveMessage(curve As String, speed As Double, flow As String, lowest As String, highest As String, unit As String) As String

        ''' <summary>
        ''' Reads the map at the actual inlet flow <paramref name="qactual"/> (m3/s), the molar flow <paramref name="qmolar"/>
        ''' (mol/s) and the speed <paramref name="atspeed"/> (RPM). Head, power and efficiency come back in SI (m, kW,
        ''' fraction), and NaN where the machine doesn't have an enabled curve of that kind. When the flow is outside the
        ''' range of a curve that the reading depends on, the reading either stops with an error or, when
        ''' <paramref name="clampToCurves"/> is true, takes the end of the curve (a flat extension).
        ''' </summary>
        Public Sub ReadMap(curves As Dictionary(Of Integer, Dictionary(Of String, PumpOps.Curve)),
                           qactual As Double, qmolar As Double, atspeed As Double, clampToCurves As Boolean,
                           outside As OutsideCurveMessage,
                           ByRef head As Double, ByRef power As Double, ByRef efficiency As Double)

            head = Double.NaN
            power = Double.NaN
            efficiency = Double.NaN

            If curves Is Nothing OrElse curves.Count = 0 Then Exit Sub

            head = ReadKind(curves, "HEAD", L10n.T("head curve"), False, qactual, qmolar, atspeed, clampToCurves, outside)
            power = ReadKind(curves, "POWER", L10n.T("power curve"), False, qactual, qmolar, atspeed, clampToCurves, outside)
            efficiency = ReadKind(curves, "EFF", L10n.T("efficiency curve"), True, qactual, qmolar, atspeed, clampToCurves, outside)

        End Sub

        Private Function ReadKind(curves As Dictionary(Of Integer, Dictionary(Of String, PumpOps.Curve)), key As String, label As String,
                                  isefficiency As Boolean, qactual As Double, qmolar As Double, atspeed As Double,
                                  clampToCurves As Boolean, outside As OutsideCurveMessage) As Double

            Dim sets As New List(Of (Speed As Double, Curve As PumpOps.Curve, X As Double(), Y As Double()))

            For Each kvp In curves
                If kvp.Value Is Nothing OrElse Not kvp.Value.ContainsKey(key) Then Continue For
                Dim c = kvp.Value(key)
                If c Is Nothing OrElse Not c.Enabled OrElse c.x.Count = 0 Then Continue For
                Dim x, y As New List(Of Double)
                ReadPoints(c, x, y, isefficiency)
                If x.Count = 0 Then Continue For
                'the barycentric weights are built for the nodes in ascending order, so the values are reordered with them
                Dim order = Enumerable.Range(0, x.Count).OrderBy(Function(i) x(i)).ToArray()
                sets.Add((CDbl(kvp.Key), c, order.Select(Function(i) x(i)).ToArray(), order.Select(Function(i) y(i)).ToArray()))
            Next

            If sets.Count = 0 Then Return Double.NaN

            sets = sets.OrderBy(Function(s) s.Speed).ToList()

            Dim used = UsedSets(sets.Select(Function(s) s.Speed).ToList(), atspeed)

            Dim speeds As New List(Of Double)
            Dim values As New List(Of Double)

            For i As Integer = 0 To sets.Count - 1
                Dim s = sets(i)
                Dim q = FlowFor(s.Curve, qactual, qmolar)
                Dim qmin = s.X.First(), qmax = s.X.Last()
                Dim tol = (qmax - qmin) * 0.0001
                If q < qmin - tol OrElse q > qmax + tol Then
                    If used(i) AndAlso Not clampToCurves Then
                        Dim unit = s.Curve.xunit.Replace(" @ P,T", "").Trim()
                        Dim shown = If(unit = "", "m3/s", unit)
                        Throw New ArgumentException(outside(label, s.Speed,
                                                            Show(q, unit), Show(qmin, unit), Show(qmax, unit), shown))
                    End If
                    'past the end of the curve: read its end instead
                    q = Math.Max(qmin, Math.Min(qmax, q))
                End If
                speeds.Add(s.Speed)
                values.Add(Interpolation.Interpolate(s.X, s.Y, q))
            Next

            Return AcrossSpeeds(speeds, values, atspeed)

        End Function

        Private Function Show(q As Double, unit As String) As String
            Dim v = If(unit = "", q, SystemsOfUnits.Converter.ConvertFromSI(unit, q))
            Return v.ToString("G4", Globalization.CultureInfo.CurrentCulture)
        End Function

        ''' <summary>
        ''' Which of the measured speeds the reading at <paramref name="atspeed"/> depends on: the speed itself when it was
        ''' measured, the two measured speeds around it, or the two nearest ones when it lies outside them, since the
        ''' readings are interpolated, or extrapolated, along a straight line between two speeds.
        ''' </summary>
        Private Function UsedSets(speeds As List(Of Double), atspeed As Double) As Boolean()
            Dim used(speeds.Count - 1) As Boolean
            If speeds.Count = 1 Then
                used(0) = True
                Return used
            End If
            Dim exact = speeds.IndexOf(atspeed)
            If exact >= 0 Then
                used(exact) = True
                Return used
            End If
            Dim upper = speeds.FindIndex(Function(s) s > atspeed)
            If upper <= 0 Then upper = If(upper = 0, 1, speeds.Count - 1)
            used(upper - 1) = True
            used(upper) = True
            Return used
        End Function

        ''' <summary>The flow the abscissa of a curve is written against.</summary>
        Private Function FlowFor(c As PumpOps.Curve, qactual As Double, qmolar As Double) As Double
            If PumpOps.Curve.ReadsActualFlow(c.xunit) Then Return qactual
            Return qmolar
        End Function

        ''' <summary>The points of a curve in SI, efficiency as a fraction.</summary>
        Private Sub ReadPoints(c As PumpOps.Curve, x As List(Of Double), y As List(Of Double), isefficiency As Boolean)
            For i As Integer = 0 To Math.Min(c.x.Count, c.y.Count) - 1
                If Double.TryParse(c.x(i), New Double) And Double.TryParse(c.y(i), New Double) Then
                    x.Add(SystemsOfUnits.Converter.ConvertToSI(c.xunit.Replace(" @ P,T", ""), c.x(i)))
                    If isefficiency AndAlso c.yunit = "%" Then
                        y.Add(c.y(i) / 100)
                    Else
                        y.Add(SystemsOfUnits.Converter.ConvertToSI(c.yunit, c.y(i)))
                    End If
                End If
            Next
        End Sub

        ''' <summary>
        ''' The same quantity read at several speeds, interpolated to the speed the machine runs at. A single measured
        ''' speed is scaled proportionally, which is all one curve supports.
        ''' </summary>
        Private Function AcrossSpeeds(speeds As List(Of Double), values As List(Of Double), atspeed As Double) As Double
            If values.Count = 0 Then Return Double.NaN
            If values.Count = 1 Then
                If speeds(0) = 0.0 Then Return values(0)
                Return atspeed / speeds(0) * values(0)
            End If
            Return MathNet.Numerics.Interpolate.Linear(speeds.ToArray(), values.ToArray()).Interpolate(atspeed)
        End Function

    End Module

End Namespace
