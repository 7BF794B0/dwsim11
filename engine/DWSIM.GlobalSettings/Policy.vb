'    Administrator policies: settings that an IT department locks on a machine.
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

Imports System.Collections.Generic
Imports System.IO
Imports System.Linq

''' <summary>
''' Policies that an administrator sets for every user of a machine. A user cannot change them: on Windows
''' they are values under HKEY_LOCAL_MACHINE\SOFTWARE\Policies\DWSIM, which only an administrator can
''' write (Group Policy and Intune write there too), and on Linux and macOS they are the keys of the
''' [Policy] section of a policy.ini that only root can write (/etc/dwsim/policy.ini, or
''' /Library/Application Support/DWSIM/policy.ini on macOS). DWSIM ignores that file when its folder or the
''' file itself can be written by the group or by other users.
''' </summary>
''' <remarks>
''' Unlike the site settings file (dwsim.site.ini), which only sets the starting values of the
''' preferences, a policy is checked where the feature runs, so a user cannot turn the feature back on in
''' the preferences or with an environment variable. A policy that is not set leaves the feature as the
''' user configured it. The user's own settings are not changed, so they come back as they were when the
''' administrator removes the policy.
''' </remarks>
Public NotInheritable Class Policy

    ''' <summary>The policy key under HKEY_LOCAL_MACHINE.</summary>
    Public Const RegistryKeyPath As String = "SOFTWARE\Policies\DWSIM"

    ''' <summary>The section of policy.ini that holds the policies.</summary>
    Public Const IniSection As String = "Policy"

    ' ── policy names (registry value names, and keys of the [Policy] section) ──

    ''' <summary>0: DWSIM does not ask GitHub for new versions and does not download them.</summary>
    Public Const UpdateCheck As String = "UpdateCheck"
    ''' <summary>0: DWSIM tells the user about a new version but never downloads or installs it.</summary>
    Public Const AutomaticUpdates As String = "AutomaticUpdates"
    ''' <summary>0: the AI Assistant does not start, and its windows, menus and cards are hidden.</summary>
    Public Const AIAssistant As String = "AIAssistant"
    ''' <summary>0: the assistant cannot run the IronPython scripts that the model writes.</summary>
    Public Const AssistantScripts As String = "AssistantScripts"
    ''' <summary>0: the assistant does not receive what is on the screen (the open window, the selection, screenshots).</summary>
    Public Const AssistantScreenContext As String = "AssistantScreenContext"
    ''' <summary>1: the assistant talks only to models that run on this computer (Ollama, LM Studio, llama.cpp).</summary>
    Public Const AssistantLocalOnly As String = "AssistantLocalOnly"
    ''' <summary>The model providers that the user can choose, separated by semicolons or commas
    ''' (local, lmstudio, llamacpp, custom, azure, openai, claude, gemini, bedrock). Empty: all of them.</summary>
    Public Const AssistantProviders As String = "AssistantProviders"
    ''' <summary>The address of the OpenAI-compatible endpoint that the custom provider must use, for example a
    ''' company gateway. When it is set, the user cannot change it.</summary>
    Public Const AssistantCustomEndpoint As String = "AssistantCustomEndpoint"
    ''' <summary>0: the user cannot share conversations with the DWSIM developers.</summary>
    Public Const AssistantChatSharing As String = "AssistantChatSharing"
    ''' <summary>0: the assistant does not download models or the llama.cpp runtime from the internet.</summary>
    Public Const AssistantModelDownloads As String = "AssistantModelDownloads"
    ''' <summary>0: the assistant does not start or connect to the external MCP servers listed in mcp_servers.json.</summary>
    Public Const AssistantExternalMCP As String = "AssistantExternalMCP"
    ''' <summary>0: DWSIM does not search the online compound and property databases (Chemeo, KDB, DDB, PubChem)
    ''' and does not download the pure compound and phase equilibrium data bundles.</summary>
    Public Const OnlineDatabases As String = "OnlineDatabases"
    ''' <summary>0: DWSIM does not download content from the internet: the Case Library, the FOSSEE flowsheets,
    ''' the list of supporters and the weather data.</summary>
    Public Const OnlineContent As String = "OnlineContent"
    ''' <summary>Loopback: the servers that DWSIM opens (3D views, operator stations, OPC UA, MCP, UI automation)
    ''' accept connections only from this computer. Any, or not set: each server listens where its settings say.</summary>
    Public Const NetworkListeners As String = "NetworkListeners"
    ''' <summary>0: no script runs: the flowsheet scripts, the Python Script unit operation, the scripts of
    ''' reactors, controllers and property packages, and the scripts that the assistant writes.</summary>
    Public Const Scripts As String = "Scripts"
    ''' <summary>0: DWSIM loads plugins and extensions only from its installation folder, never from the user's folders.</summary>
    Public Const UserPlugins As String = "UserPlugins"

    ''' <summary>Every policy that DWSIM knows, in the order that the interfaces list them.</summary>
    Public Shared ReadOnly Names As String() = {
        UpdateCheck, AutomaticUpdates,
        AIAssistant, AssistantScripts, AssistantScreenContext, AssistantLocalOnly, AssistantProviders,
        AssistantCustomEndpoint, AssistantChatSharing, AssistantModelDownloads, AssistantExternalMCP,
        OnlineDatabases, OnlineContent, NetworkListeners, Scripts, UserPlugins}

    Private Shared ReadOnly _lock As New Object
    Private Shared _values As Dictionary(Of String, String)
    Private Shared _source As String = ""

    Private Sub New()
    End Sub

    ''' <summary>Where the policies came from (the registry key or the file), or an empty string when the machine has none.</summary>
    Public Shared ReadOnly Property Source As String
        Get
            EnsureLoaded()
            Return _source
        End Get
    End Property

    ''' <summary>True when at least one policy is set on this machine.</summary>
    Public Shared ReadOnly Property IsActive As Boolean
        Get
            EnsureLoaded()
            Return _values.Count > 0
        End Get
    End Property

    ''' <summary>The policies that are set, by name, with the value as the administrator wrote it.</summary>
    Public Shared Function Entries() As IReadOnlyList(Of KeyValuePair(Of String, String))
        EnsureLoaded()
        Return _values.OrderBy(Function(kv)
                                   Dim i = Array.FindIndex(Names, Function(n) String.Equals(n, kv.Key, StringComparison.OrdinalIgnoreCase))
                                   Return If(i < 0, Integer.MaxValue, i)
                               End Function).ThenBy(Function(kv) kv.Key).ToList()
    End Function

    ''' <summary>True when the administrator set the policy <paramref name="name"/>.</summary>
    Public Shared Function IsSet(name As String) As Boolean
        EnsureLoaded()
        Return _values.ContainsKey(name)
    End Function

    ''' <summary>The text of the policy, or an empty string when it is not set.</summary>
    Public Shared Function GetString(name As String) As String
        EnsureLoaded()
        Dim value As String = Nothing
        If _values.TryGetValue(name, value) Then Return value
        Return ""
    End Function

    ''' <summary>The value of an on/off policy, or Nothing when it is not set or when its value isn't 0, 1, true or false.</summary>
    Public Shared Function GetBoolean(name As String) As Boolean?
        Return ParseBoolean(GetString(name))
    End Function

    ''' <summary>
    ''' False only when the administrator turned the feature <paramref name="name"/> off (the policy is 0 or false).
    ''' A policy that is not set allows the feature.
    ''' </summary>
    Public Shared Function Allows(name As String) As Boolean
        ' a lifted comparison with Nothing gives Nothing, which would read as False, so test HasValue first
        Dim value = GetBoolean(name)
        Return Not value.HasValue OrElse value.Value
    End Function

    ''' <summary>True when the administrator turned the option <paramref name="name"/> on (the policy is 1 or true).</summary>
    Public Shared Function Requires(name As String) As Boolean
        Dim value = GetBoolean(name)
        Return value.HasValue AndAlso value.Value
    End Function

    ' ── the questions that the interfaces ask ──

    ''' <summary>False when the administrator turned off the update check.</summary>
    Public Shared ReadOnly Property UpdateCheckAllowed As Boolean
        Get
            Return Allows(UpdateCheck)
        End Get
    End Property

    ''' <summary>False when the administrator turned off the update check or the automatic download of updates.</summary>
    Public Shared ReadOnly Property AutomaticUpdatesAllowed As Boolean
        Get
            Return Allows(UpdateCheck) AndAlso Allows(AutomaticUpdates)
        End Get
    End Property

    ''' <summary>False when the administrator turned off the AI Assistant.</summary>
    Public Shared ReadOnly Property AIAssistantAllowed As Boolean
        Get
            Return Allows(AIAssistant)
        End Get
    End Property

    ''' <summary>False when the administrator turned off the scripts that the assistant writes, or every script.</summary>
    Public Shared ReadOnly Property AssistantScriptsAllowed As Boolean
        Get
            Return Allows(AssistantScripts) AndAlso Allows(Scripts)
        End Get
    End Property

    ''' <summary>False when the administrator does not let the assistant see the screen.</summary>
    Public Shared ReadOnly Property AssistantScreenContextAllowed As Boolean
        Get
            Return Allows(AssistantScreenContext)
        End Get
    End Property

    ''' <summary>False when the administrator turned off the online compound and property databases.</summary>
    Public Shared ReadOnly Property OnlineDatabasesAllowed As Boolean
        Get
            Return Allows(OnlineDatabases)
        End Get
    End Property

    ''' <summary>False when the administrator turned off the content that DWSIM downloads from the internet.</summary>
    Public Shared ReadOnly Property OnlineContentAllowed As Boolean
        Get
            Return Allows(OnlineContent)
        End Get
    End Property

    ''' <summary>False when the administrator turned off scripts.</summary>
    Public Shared ReadOnly Property ScriptsAllowed As Boolean
        Get
            Return Allows(Scripts)
        End Get
    End Property

    ''' <summary>False when the administrator lets DWSIM load plugins and extensions only from its installation folder.</summary>
    Public Shared ReadOnly Property UserPluginsAllowed As Boolean
        Get
            Return Allows(UserPlugins)
        End Get
    End Property

    ''' <summary>True when the administrator lets the servers of DWSIM accept connections only from this computer.</summary>
    Public Shared ReadOnly Property ListenersLoopbackOnly As Boolean
        Get
            Select Case GetString(NetworkListeners).Trim().ToLowerInvariant()
                Case "loopback", "localhost", "local", "127.0.0.1" : Return True
                Case Else : Return False
            End Select
        End Get
    End Property

    ''' <summary>
    ''' The address that a server should listen on: <paramref name="requested"/>, or the loopback address of the
    ''' same family when the administrator lets the servers accept connections only from this computer.
    ''' </summary>
    Public Shared Function ListenAddress(requested As System.Net.IPAddress) As System.Net.IPAddress
        If requested Is Nothing OrElse Not ListenersLoopbackOnly OrElse System.Net.IPAddress.IsLoopback(requested) Then Return requested
        If requested.AddressFamily = System.Net.Sockets.AddressFamily.InterNetworkV6 Then Return System.Net.IPAddress.IPv6Loopback
        Return System.Net.IPAddress.Loopback
    End Function

    ''' <summary>
    ''' The host that a server should listen on: <paramref name="requested"/> (for example 0.0.0.0, *, + or a
    ''' machine name), or 127.0.0.1 when the administrator lets the servers accept connections only from this
    ''' computer. Localhost and loopback addresses are kept as they are.
    ''' </summary>
    Public Shared Function ListenHost(requested As String) As String
        If Not ListenersLoopbackOnly Then Return requested
        Dim host = If(requested, "").Trim().Trim("["c, "]"c)
        If host.Equals("localhost", StringComparison.OrdinalIgnoreCase) Then Return requested
        Dim ip As System.Net.IPAddress = Nothing
        If System.Net.IPAddress.TryParse(host, ip) AndAlso System.Net.IPAddress.IsLoopback(ip) Then Return requested
        Return "127.0.0.1"
    End Function

    ''' <summary>
    ''' The environment variables that tell the assistant server about the policies, for the process that
    ''' DWSIM starts. The server also reads the policies itself, so these only make sure that a server
    ''' started by DWSIM follows them even where it cannot read the registry or the file.
    ''' </summary>
    Public Shared Function AssistantEnvironment() As Dictionary(Of String, String)
        Dim env As New Dictionary(Of String, String)
        If Not AssistantScriptsAllowed Then env("DWSIM_DISABLE_SCRIPTS") = "1"
        For Each name In Names
            If (name.StartsWith("Assistant", StringComparison.Ordinal) OrElse name = Scripts) AndAlso IsSet(name) Then
                env("DWSIM_POLICY_" & name.ToUpperInvariant()) = GetString(name)
            End If
        Next
        Return env
    End Function

    ' ── loading ──

    Private Shared Sub EnsureLoaded()
        If _values IsNot Nothing Then Return
        SyncLock _lock
            If _values IsNot Nothing Then Return
            Dim values As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
            Dim source = ""
            Try
                If Environment.OSVersion.Platform = PlatformID.Win32NT Then
                    source = ReadRegistry(values)
                Else
                    Dim path = PolicyFilePath()
                    If IsProtectedFile(path) Then source = ReadIni(path, values)
                End If
            Catch ex As Exception
                ' policies that cannot be read must not stop the program from starting
                values.Clear()
                source = ""
            End Try
            _source = source
            _values = values
        End SyncLock
    End Sub

    ''' <summary>
    ''' Replaces the policies with the ones in the [Policy] section of <paramref name="path"/>, without the
    ''' checks on who can write the file. Only for the tests; pass Nothing to read the machine's policies
    ''' again on the next question.
    ''' </summary>
    Public Shared Sub LoadForTesting(path As String)
        SyncLock _lock
            If path Is Nothing Then
                _values = Nothing
                _source = ""
                Return
            End If
            Dim values As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
            _source = ReadIni(path, values)
            _values = values
        End SyncLock
    End Sub

    ''' <summary>The policy.ini of this platform (Linux and macOS).</summary>
    Public Shared Function PolicyFilePath() As String
        If Settings.RunningPlatform() = Settings.Platform.Mac Then
            Return "/Library/Application Support/DWSIM/policy.ini"
        End If
        Return "/etc/dwsim/policy.ini"
    End Function

    Private Shared Function ReadRegistry(values As Dictionary(Of String, String)) As String
        ' the 64-bit view, where the installer and the Group Policy client write, also from a 32-bit process
        Dim view = If(Environment.Is64BitOperatingSystem, Microsoft.Win32.RegistryView.Registry64, Microsoft.Win32.RegistryView.Default)
        Using hklm = Microsoft.Win32.RegistryKey.OpenBaseKey(Microsoft.Win32.RegistryHive.LocalMachine, view),
              key = hklm.OpenSubKey(RegistryKeyPath, False)
            If key Is Nothing Then Return ""
            For Each name In key.GetValueNames()
                If String.IsNullOrEmpty(name) Then Continue For
                Dim value = key.GetValue(name)
                If value Is Nothing Then Continue For
                Dim text As String
                If TypeOf value Is String() Then
                    text = String.Join(";", DirectCast(value, String()))
                Else
                    text = Convert.ToString(value, Globalization.CultureInfo.InvariantCulture)
                End If
                values(name) = text.Trim()
            Next
            Return If(values.Count > 0, "HKEY_LOCAL_MACHINE\" & RegistryKeyPath, "")
        End Using
    End Function

    Private Shared Function ReadIni(path As String, values As Dictionary(Of String, String)) As String
        If Not File.Exists(path) Then Return ""
        Dim ini As New IniConfigSource(path)
        Dim section = ini.Configs(IniSection)
        If section Is Nothing Then Return ""
        For Each key In section.Keys
            Dim text = section.Get(key)
            If text IsNot Nothing Then values(key) = text.Trim()
        Next
        Return If(values.Count > 0, path, "")
    End Function

    ''' <summary>
    ''' True when <paramref name="path"/> exists and neither the file nor its folder can be written by the
    ''' group or by other users, so that only its owner (root, as installed by the administrator) can change it.
    ''' </summary>
    Private Shared Function IsProtectedFile(path As String) As Boolean
        If Not File.Exists(path) Then Return False
#If NET Then
        Const groupOrOtherWrite = UnixFileMode.GroupWrite Or UnixFileMode.OtherWrite
        If (File.GetUnixFileMode(path) And groupOrOtherWrite) <> 0 Then Return False
        Dim folder = IO.Path.GetDirectoryName(path)
        If (File.GetUnixFileMode(folder) And groupOrOtherWrite) <> 0 Then Return False
        Return True
#Else
        ' the .NET Framework build runs on Windows only, where the policies come from the registry
        Return False
#End If
    End Function

    ''' <summary>Reads 0/1, true/false, yes/no, on/off; Nothing for anything else.</summary>
    Public Shared Function ParseBoolean(text As String) As Boolean?
        If text Is Nothing Then Return Nothing
        Select Case text.Trim().ToLowerInvariant()
            Case "1", "true", "yes", "on" : Return True
            Case "0", "false", "no", "off" : Return False
            Case Else : Return Nothing
        End Select
    End Function

End Class
