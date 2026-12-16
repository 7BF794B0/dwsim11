'    DWSIM Dynamics Library
'    Copyright 2020 Daniel Wagner O. de Medeiros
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

Imports System.Globalization
Imports DWSIM.Interfaces
Imports DWSIM.Interfaces.Enums

Public Class CauseAndEffectItem

    Implements IDynamicsCauseAndEffectItem, ICustomXMLSerialization

    Private _causes As New List(Of IDynamicsCause)
    Private _effects As New List(Of IDynamicsEffect)

    Public Property ID As String = "" Implements IDynamicsCauseAndEffectItem.ID

    Public Property Description As String = "" Implements IDynamicsCauseAndEffectItem.Description

    Public Property Enabled As Boolean Implements IDynamicsCauseAndEffectItem.Enabled

    Public Property Notes As String = "" Implements IDynamicsCauseAndEffectItem.Notes

    Public Property Logic As Dynamics.DynamicsCauseLogic = Dynamics.DynamicsCauseLogic.All Implements IDynamicsCauseAndEffectItem.Logic

    Public Property RequiredCauses As Integer = 2 Implements IDynamicsCauseAndEffectItem.RequiredCauses

    Public Property DelaySeconds As Double = 0.0 Implements IDynamicsCauseAndEffectItem.DelaySeconds

    ''' <summary>False by default, because the items of the first matrices cleared with their alarm.</summary>
    Public Property Latching As Boolean = False Implements IDynamicsCauseAndEffectItem.Latching

    Public Property EmergencyButton As Boolean = False Implements IDynamicsCauseAndEffectItem.EmergencyButton

    ''' <summary>The causes. A single alarm cause set through the old properties is moved here when it is read.</summary>
    <Xml.Serialization.XmlIgnore>
    Public Property Causes As List(Of IDynamicsCause) Implements IDynamicsCauseAndEffectItem.Causes
        Get
            ImportLegacy()
            Return _causes
        End Get
        Set(value As List(Of IDynamicsCause))
            _causes = If(value, New List(Of IDynamicsCause))
        End Set
    End Property

    ''' <summary>The effects. A single property change set through the old properties is moved here when it is read.</summary>
    <Xml.Serialization.XmlIgnore>
    Public Property Effects As List(Of IDynamicsEffect) Implements IDynamicsCauseAndEffectItem.Effects
        Get
            ImportLegacy()
            Return _effects
        End Get
        Set(value As List(Of IDynamicsEffect))
            _effects = If(value, New List(Of IDynamicsEffect))
        End Set
    End Property

    Public Property AssociatedIndicator As String = "" Implements IDynamicsCauseAndEffectItem.AssociatedIndicator

    Public Property AssociatedIndicatorAlarm As Dynamics.DynamicsAlarmType Implements IDynamicsCauseAndEffectItem.AssociatedIndicatorAlarm

    Public Property SimulationObjectID As String = "" Implements IDynamicsCauseAndEffectItem.SimulationObjectID

    Public Property SimulationObjectProperty As String = "" Implements IDynamicsCauseAndEffectItem.SimulationObjectProperty

    Public Property SimulationObjectPropertyValue As String = "" Implements IDynamicsCauseAndEffectItem.SimulationObjectPropertyValue

    Public Property SimulationObjectPropertyUnits As String = "" Implements IDynamicsCauseAndEffectItem.SimulationObjectPropertyUnits

    Public Property ScriptID As String = "" Implements IDynamicsCauseAndEffectItem.ScriptID

    ''' <summary>
    ''' Moves a cause and an effect written through the old single-alarm properties (an older file, or code
    ''' written for the first matrices) into the lists, and clears those properties so that the lists stay the
    ''' only place where the item keeps them.
    ''' </summary>
    Private Sub ImportLegacy()
        If Not String.IsNullOrEmpty(AssociatedIndicator) Then
            _causes.Add(New CauseAndEffectCause With {
                .CauseType = Dynamics.DynamicsCauseType.AlarmActive,
                .ObjectID = AssociatedIndicator,
                .AlarmType = AssociatedIndicatorAlarm})
            AssociatedIndicator = ""
        End If
        If Not String.IsNullOrEmpty(SimulationObjectID) Then
            Dim v As Double = 0.0
            Double.TryParse(If(SimulationObjectPropertyValue, "").Replace(",", "."), NumberStyles.Float, CultureInfo.InvariantCulture, v)
            _effects.Add(New CauseAndEffectEffect With {
                .EffectType = Dynamics.DynamicsEffectType.SetProperty,
                .ObjectID = SimulationObjectID,
                .PropertyID = If(SimulationObjectProperty, ""),
                .Value = v,
                .Units = If(SimulationObjectPropertyUnits, "")})
            SimulationObjectID = ""
            SimulationObjectProperty = ""
            SimulationObjectPropertyValue = ""
            SimulationObjectPropertyUnits = ""
        End If
    End Sub

    Public Function SaveData() As List(Of XElement) Implements ICustomXMLSerialization.SaveData

        ImportLegacy()

        Dim data = XMLSerializer.XMLSerializer.Serialize(Me)

        ' An older DWSIM reads only the single-alarm properties: give it the first alarm cause and the first
        ' property change, which is all it can run.
        Dim alarm = _causes.FirstOrDefault(Function(c) c.CauseType = Dynamics.DynamicsCauseType.AlarmActive)
        Dim change = _effects.FirstOrDefault(Function(e) e.EffectType = Dynamics.DynamicsEffectType.SetProperty)
        SetElement(data, "AssociatedIndicator", If(alarm IsNot Nothing, alarm.ObjectID, ""))
        SetElement(data, "AssociatedIndicatorAlarm", If(alarm IsNot Nothing, alarm.AlarmType, Dynamics.DynamicsAlarmType.LL).ToString())
        SetElement(data, "SimulationObjectID", If(change IsNot Nothing, change.ObjectID, ""))
        SetElement(data, "SimulationObjectProperty", If(change IsNot Nothing, change.PropertyID, ""))
        SetElement(data, "SimulationObjectPropertyValue", If(change IsNot Nothing, change.Value.ToString("R", CultureInfo.InvariantCulture), ""))
        SetElement(data, "SimulationObjectPropertyUnits", If(change IsNot Nothing, change.Units, ""))

        Dim ec As New XElement("CauseList")
        For Each c In _causes
            ec.Add(New XElement("Cause", DirectCast(c, ICustomXMLSerialization).SaveData()))
        Next
        data.Add(ec)

        Dim ee As New XElement("EffectList")
        For Each e In _effects
            ee.Add(New XElement("Effect", DirectCast(e, ICustomXMLSerialization).SaveData()))
        Next
        data.Add(ee)

        Return data

    End Function

    Private Shared Sub SetElement(data As List(Of XElement), name As String, value As String)
        Dim el = data.FirstOrDefault(Function(x) x.Name = name)
        If el Is Nothing Then
            data.Add(New XElement(name, value))
        Else
            el.Value = If(value, "")
        End If
    End Sub

    Public Function LoadData(data As List(Of XElement)) As Boolean Implements ICustomXMLSerialization.LoadData

        XMLSerializer.XMLSerializer.Deserialize(Me, data)

        Dim ec = data.LastOrDefault(Function(x) x.Name = "CauseList")
        Dim ee = data.LastOrDefault(Function(x) x.Name = "EffectList")

        If ec IsNot Nothing OrElse ee IsNot Nothing Then
            ' A file written by this version: the lists hold everything, and the single-alarm properties are only
            ' the copy written for older versions.
            _causes = New List(Of IDynamicsCause)
            _effects = New List(Of IDynamicsEffect)
            If ec IsNot Nothing Then
                For Each x In ec.Elements
                    Dim c As New CauseAndEffectCause
                    c.LoadData(x.Elements.ToList)
                    _causes.Add(c)
                Next
            End If
            If ee IsNot Nothing Then
                For Each x In ee.Elements
                    Dim e As New CauseAndEffectEffect
                    e.LoadData(x.Elements.ToList)
                    _effects.Add(e)
                Next
            End If
            AssociatedIndicator = ""
            SimulationObjectID = ""
            SimulationObjectProperty = ""
            SimulationObjectPropertyValue = ""
            SimulationObjectPropertyUnits = ""
        Else
            ImportLegacy()
        End If

        Return True

    End Function

End Class

Public Class CauseAndEffectCause

    Implements IDynamicsCause, ICustomXMLSerialization

    Public Property CauseType As Dynamics.DynamicsCauseType = Dynamics.DynamicsCauseType.AlarmActive Implements IDynamicsCause.CauseType

    Public Property ObjectID As String = "" Implements IDynamicsCause.ObjectID

    Public Property PropertyID As String = "" Implements IDynamicsCause.PropertyID

    Public Property [Operator] As Dynamics.DynamicsCompareOperator = Dynamics.DynamicsCompareOperator.Greater Implements IDynamicsCause.Operator

    Public Property Value As Double = 0.0 Implements IDynamicsCause.Value

    Public Property Units As String = "" Implements IDynamicsCause.Units

    Public Property AlarmType As Dynamics.DynamicsAlarmType = Dynamics.DynamicsAlarmType.HH Implements IDynamicsCause.AlarmType

    Public Function SaveData() As List(Of XElement) Implements ICustomXMLSerialization.SaveData
        Return XMLSerializer.XMLSerializer.Serialize(Me)
    End Function

    Public Function LoadData(data As List(Of XElement)) As Boolean Implements ICustomXMLSerialization.LoadData
        XMLSerializer.XMLSerializer.Deserialize(Me, data)
        Return True
    End Function

End Class

Public Class CauseAndEffectEffect

    Implements IDynamicsEffect, ICustomXMLSerialization

    Public Property EffectType As Dynamics.DynamicsEffectType = Dynamics.DynamicsEffectType.SetProperty Implements IDynamicsEffect.EffectType

    Public Property ObjectID As String = "" Implements IDynamicsEffect.ObjectID

    Public Property PropertyID As String = "" Implements IDynamicsEffect.PropertyID

    Public Property Value As Double = 0.0 Implements IDynamicsEffect.Value

    Public Property Units As String = "" Implements IDynamicsEffect.Units

    Public Function SaveData() As List(Of XElement) Implements ICustomXMLSerialization.SaveData
        Return XMLSerializer.XMLSerializer.Serialize(Me)
    End Function

    Public Function LoadData(data As List(Of XElement)) As Boolean Implements ICustomXMLSerialization.LoadData
        XMLSerializer.XMLSerializer.Deserialize(Me, data)
        Return True
    End Function

End Class
