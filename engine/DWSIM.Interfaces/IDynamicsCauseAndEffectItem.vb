''' <summary>
''' An item of a cause-and-effect matrix (an interlock): when its causes hold, combined by <see cref="Logic"/>, for
''' <see cref="DelaySeconds"/>, the item trips and its effects take over the plant until it clears or, when it is
''' latching, until it is reset.
''' </summary>
Public Interface IDynamicsCauseAndEffectItem

    Property ID As String

    ''' <summary>The name of the item, which the other items, the studies and the workbooks refer to.</summary>
    Property Description As String

    Property Enabled As Boolean

    ''' <summary>Free text about the item: its purpose, its SIF, its P&amp;ID.</summary>
    Property Notes As String

    Property Logic As Enums.Dynamics.DynamicsCauseLogic

    ''' <summary>The number of true causes that trip a Voting item.</summary>
    Property RequiredCauses As Integer

    ''' <summary>The seconds of simulated time that the causes must hold before the item trips.</summary>
    Property DelaySeconds As Double

    ''' <summary>A latching item stays tripped until it is reset; otherwise it clears when its causes clear.</summary>
    Property Latching As Boolean

    ''' <summary>The emergency stop of the control room trips the item.</summary>
    Property EmergencyButton As Boolean

    Property Causes As List(Of IDynamicsCause)

    Property Effects As List(Of IDynamicsEffect)

    ''' <summary>
    ''' The indicator of the single alarm cause of the first matrices. Read when <see cref="Causes"/> is empty, and
    ''' written on save from the first alarm cause, so that an older DWSIM still reads the file.
    ''' </summary>
    Property AssociatedIndicator As String

    Property AssociatedIndicatorAlarm As Enums.Dynamics.DynamicsAlarmType

    ''' <summary>
    ''' The object of the single property change of the first matrices. Read when <see cref="Effects"/> is empty,
    ''' and written on save from the first SetProperty effect.
    ''' </summary>
    Property SimulationObjectID As String

    Property SimulationObjectProperty As String

    Property SimulationObjectPropertyValue As String

    Property SimulationObjectPropertyUnits As String

    Property ScriptID As String

End Interface
