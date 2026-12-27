Imports DWSIM.Interfaces

''' <summary>
''' Where the control panel mode editors for Input and PID objects come from. The dialogs
''' themselves belong to the UI host, which assigns the delegates at startup; with nothing
''' assigned, clicking one of these objects does nothing.
''' </summary>
Public Class GraphicObjectControlPanelModeEditors

    ''' <summary>Wires the editor of an Input object. Set by the UI host.</summary>
    Public Shared Property InputEditor As Action(Of IGraphicObject, ISimulationObject)

    ''' <summary>Wires the editor of a PID controller. Set by the UI host.</summary>
    Public Shared Property PIDEditor As Action(Of IGraphicObject, ISimulationObject)

    ''' <summary>
    ''' Hooks the Input object's control panel editor to the host's dialog. Called when the object
    ''' is created and when it is loaded; the dialog itself opens later, when the graphic asks for
    ''' it through <see cref="IGraphicObject.DisplayControlPanelModeEditor"/> on a click.
    ''' </summary>
    Public Shared Sub SetInputDelegate(gobj As IGraphicObject, myObj As ISimulationObject)

        If gobj Is Nothing Then Return

        gobj.ControlPanelModeEditorDisplayDelegate = Sub() InputEditor?.Invoke(gobj, myObj)

    End Sub

    ''' <summary>
    ''' Hooks the PID controller's control panel editor to the host's dialog, the same way as the
    ''' Input object's.
    ''' </summary>
    Public Shared Sub SetPIDDelegate(gobj As IGraphicObject, myObj As ISimulationObject)

        If gobj Is Nothing Then Return

        gobj.ControlPanelModeEditorDisplayDelegate = Sub() PIDEditor?.Invoke(gobj, myObj)

    End Sub

End Class
