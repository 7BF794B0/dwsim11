''' <summary>
''' An effect of a cause-and-effect item: what the item does to the plant while it is tripped.
''' </summary>
Public Interface IDynamicsEffect

    Property EffectType As Enums.Dynamics.DynamicsEffectType

    ''' <summary>The name (ID) of the object that the effect acts on.</summary>
    Property ObjectID As String

    ''' <summary>The property that a SetProperty effect writes.</summary>
    Property PropertyID As String

    ''' <summary>The value that a SetProperty effect writes, or the output of a ControllerToManual effect.</summary>
    Property Value As Double

    ''' <summary>
    ''' The units of <see cref="Value"/>. Empty means SI for SetProperty, and the units of the manipulated
    ''' variable for ControllerToManual.
    ''' </summary>
    Property Units As String

End Interface
