'    Checks of the administrator policies, with the messages that the user sees.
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

Imports DWSIM.Localization
Imports P = DWSIM.GlobalSettings.Policy

''' <summary>The exception that DWSIM throws when an administrator policy blocks what the user asked for.</summary>
Public Class PolicyException
    Inherits InvalidOperationException

    Public Sub New(message As String)
        MyBase.New(message)
    End Sub

End Class

''' <summary>
''' The places where a feature asks whether the administrator policies of the machine allow it. Each check throws a
''' <see cref="PolicyException"/> with a message for the user when the policy turns the feature off, so the code
''' that already reports a failed download or a failed script shows the reason.
''' </summary>
Public NotInheritable Class PolicyGate

    Private Sub New()
    End Sub

    ''' <summary>The message for a search or a download from an online database that a policy blocks.</summary>
    Public Shared ReadOnly Property OnlineDatabasesMessage As String
        Get
            Return L10n.T("Your organization doesn't allow DWSIM to use the online databases.")
        End Get
    End Property

    ''' <summary>The message for a download of content that a policy blocks.</summary>
    Public Shared ReadOnly Property OnlineContentMessage As String
        Get
            Return L10n.T("Your organization doesn't allow DWSIM to download content from the internet.")
        End Get
    End Property

    ''' <summary>The message for a script that a policy blocks.</summary>
    Public Shared ReadOnly Property ScriptsMessage As String
        Get
            Return L10n.T("Your organization doesn't allow scripts to run in DWSIM.")
        End Get
    End Property

    ''' <summary>Throws when the administrator turned off the online compound and property databases.</summary>
    Public Shared Sub EnsureOnlineDatabases()
        If Not P.OnlineDatabasesAllowed Then Throw New PolicyException(OnlineDatabasesMessage)
    End Sub

    ''' <summary>Throws when the administrator turned off the content that DWSIM downloads from the internet.</summary>
    Public Shared Sub EnsureOnlineContent()
        If Not P.OnlineContentAllowed Then Throw New PolicyException(OnlineContentMessage)
    End Sub

    ''' <summary>Throws when the administrator turned off scripts.</summary>
    Public Shared Sub EnsureScripts()
        If Not P.ScriptsAllowed Then Throw New PolicyException(ScriptsMessage)
    End Sub

End Class
