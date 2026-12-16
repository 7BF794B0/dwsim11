''' <summary>
''' A cause of a cause-and-effect item: an alarm of an indicator, a property compared with a value, or another
''' item of the same matrix that is tripped.
''' </summary>
Public Interface IDynamicsCause

    Property CauseType As Enums.Dynamics.DynamicsCauseType

    ''' <summary>The name (ID) of the object that the cause watches, or the ID of the item for ItemTripped.</summary>
    Property ObjectID As String

    ''' <summary>The property that a Compare cause reads.</summary>
    Property PropertyID As String

    Property [Operator] As Enums.Dynamics.DynamicsCompareOperator

    ''' <summary>The value that a Compare cause compares with, in <see cref="Units"/>.</summary>
    Property Value As Double

    ''' <summary>The units of <see cref="Value"/>; empty means SI.</summary>
    Property Units As String

    ''' <summary>The alarm that an AlarmActive cause watches.</summary>
    Property AlarmType As Enums.Dynamics.DynamicsAlarmType

End Interface
