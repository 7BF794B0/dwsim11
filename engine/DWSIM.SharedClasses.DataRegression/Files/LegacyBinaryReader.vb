Imports System.IO
Imports System.Text

Namespace Global.DWSIM.SharedClasses.DataRegression.Files

    ''' <summary>
    ''' Reads the record graph of a file that .NET's BinaryFormatter wrote (the MS-NRBF format), without
    ''' BinaryFormatter itself, which .NET 10 doesn't have. It covers the records that a regression case
    ''' of DWSIM 2 to 10 uses: classes with their members, strings, boxed primitives, references, nulls
    ''' and one-dimensional arrays. It never creates an object of a type named in the file, so a file
    ''' can only give back strings, numbers and nested dictionaries.
    ''' </summary>
    Public NotInheritable Class LegacyBinaryReader

        ''' <summary>A class instance of the file: its type name and its members by name.</summary>
        Public NotInheritable Class ClassRecord
            Public Property TypeName As String = ""
            Public ReadOnly Property Members As New Dictionary(Of String, Object)(StringComparer.Ordinal)
        End Class

        ''' <summary>A reference to a record that may come later in the file.</summary>
        Private NotInheritable Class Reference
            Public Property Id As Integer
        End Class

        Private NotInheritable Class ClassInfo
            Public Name As String
            Public MemberNames As String()
            Public BinaryTypes As Byte()
            Public AdditionalInfo As Object()
        End Class

        Private NotInheritable Class NullRun
            Public Count As Integer
        End Class

        Private ReadOnly _reader As BinaryReader
        Private ReadOnly _objects As New Dictionary(Of Integer, Object)
        Private ReadOnly _classInfos As New Dictionary(Of Integer, ClassInfo)
        Private _rootId As Integer

        Private Sub New(stream As Stream)
            _reader = New BinaryReader(stream, Encoding.UTF8)
        End Sub

        ''' <summary>True when the bytes start with the header record of the format.</summary>
        Public Shared Function LooksLikeBinary(head As Byte()) As Boolean
            Return head IsNot Nothing AndAlso head.Length >= 17 AndAlso head(0) = 0 AndAlso head(1) = 1 AndAlso head(2) = 0 AndAlso head(3) = 0 AndAlso head(4) = 0
        End Function

        ''' <summary>Reads the whole stream and returns the root object, with every reference resolved.</summary>
        Public Shared Function ReadRoot(stream As Stream) As Object
            Dim r As New LegacyBinaryReader(stream)
            r.ReadAll()
            Dim root As Object = Nothing
            If Not r._objects.TryGetValue(r._rootId, root) Then Throw New InvalidDataException("The file doesn't have a root object.")
            Return r.Resolve(root, New HashSet(Of Object)(ReferenceEqualityComparer.Instance))
        End Function

        Private Sub ReadAll()
            Do
                Dim kind = _reader.ReadByte()
                If kind = 11 Then Exit Do
                Dim value = ReadRecord(kind)
                If TypeOf value Is NullRun Then Throw New InvalidDataException("A run of nulls is outside an array.")
            Loop
        End Sub

        Private Function ReadRecord(kind As Byte) As Object
            Select Case kind
                Case 0
                    _rootId = _reader.ReadInt32()
                    _reader.ReadInt32()
                    _reader.ReadInt32()
                    _reader.ReadInt32()
                    Return Nothing
                Case 12
                    _reader.ReadInt32()
                    _reader.ReadString()
                    Return Nothing
                Case 1
                    Dim id = _reader.ReadInt32()
                    Dim metadataId = _reader.ReadInt32()
                    Dim info As ClassInfo = Nothing
                    If Not _classInfos.TryGetValue(metadataId, info) Then Throw New InvalidDataException("A class refers to metadata that the file doesn't have.")
                    _classInfos(id) = info
                    Return ReadClassValues(id, info)
                Case 4, 5
                    Dim id = _reader.ReadInt32()
                    Dim info As New ClassInfo With {.Name = _reader.ReadString()}
                    Dim count = _reader.ReadInt32()
                    info.MemberNames = New String(count - 1) {}
                    For i = 0 To count - 1
                        info.MemberNames(i) = _reader.ReadString()
                    Next
                    info.BinaryTypes = _reader.ReadBytes(count)
                    info.AdditionalInfo = New Object(count - 1) {}
                    For i = 0 To count - 1
                        info.AdditionalInfo(i) = ReadAdditionalInfo(info.BinaryTypes(i))
                    Next
                    If kind = 5 Then _reader.ReadInt32()
                    _classInfos(id) = info
                    Return ReadClassValues(id, info)
                Case 2, 3
                    Throw New InvalidDataException("The file was written without member types, which this reader doesn't support.")
                Case 6
                    Dim id = _reader.ReadInt32()
                    Dim s = _reader.ReadString()
                    _objects(id) = s
                    Return s
                Case 8
                    Return ReadPrimitive(_reader.ReadByte())
                Case 9
                    Return New Reference With {.Id = _reader.ReadInt32()}
                Case 10
                    Return Nothing
                Case 13
                    Return New NullRun With {.Count = _reader.ReadByte()}
                Case 14
                    Return New NullRun With {.Count = _reader.ReadInt32()}
                Case 15
                    Dim id = _reader.ReadInt32()
                    Dim length = _reader.ReadInt32()
                    Dim pt = _reader.ReadByte()
                    Dim arr(length - 1) As Object
                    For i = 0 To length - 1
                        arr(i) = ReadPrimitive(pt)
                    Next
                    _objects(id) = arr
                    Return arr
                Case 16, 17
                    Dim id = _reader.ReadInt32()
                    Dim length = _reader.ReadInt32()
                    Dim arr(length - 1) As Object
                    _objects(id) = arr
                    ReadObjectElements(arr)
                    Return arr
                Case 7
                    Dim id = _reader.ReadInt32()
                    Dim arrayType = _reader.ReadByte()
                    Dim rank = _reader.ReadInt32()
                    Dim total As Integer = 1
                    For i = 0 To rank - 1
                        total *= _reader.ReadInt32()
                    Next
                    If arrayType >= 3 Then
                        For i = 0 To rank - 1
                            _reader.ReadInt32()
                        Next
                    End If
                    Dim bt = _reader.ReadByte()
                    Dim extra = ReadAdditionalInfo(bt)
                    Dim arr(total - 1) As Object
                    _objects(id) = arr
                    If bt = 0 Then
                        For i = 0 To total - 1
                            arr(i) = ReadPrimitive(CByte(extra))
                        Next
                    Else
                        ReadObjectElements(arr)
                    End If
                    Return arr
                Case Else
                    Throw New InvalidDataException(String.Format("Record type {0} isn't supported.", kind))
            End Select
        End Function

        Private Sub ReadObjectElements(arr As Object())
            Dim i = 0
            While i < arr.Length
                Dim value = ReadRecord(_reader.ReadByte())
                Dim run = TryCast(value, NullRun)
                If run IsNot Nothing Then
                    i += run.Count
                Else
                    arr(i) = value
                    i += 1
                End If
            End While
        End Sub

        Private Function ReadClassValues(id As Integer, info As ClassInfo) As ClassRecord
            Dim rec As New ClassRecord With {.TypeName = info.Name}
            _objects(id) = rec
            For i = 0 To info.MemberNames.Length - 1
                Dim value As Object
                If info.BinaryTypes(i) = 0 Then
                    value = ReadPrimitive(CByte(info.AdditionalInfo(i)))
                Else
                    value = ReadRecord(_reader.ReadByte())
                    If TypeOf value Is NullRun Then value = Nothing
                End If
                rec.Members(info.MemberNames(i)) = value
            Next
            Return rec
        End Function

        Private Function ReadAdditionalInfo(binaryType As Byte) As Object
            Select Case binaryType
                Case 0, 7
                    Return _reader.ReadByte()
                Case 3
                    Return _reader.ReadString()
                Case 4
                    Dim name = _reader.ReadString()
                    _reader.ReadInt32()
                    Return name
                Case Else
                    Return Nothing
            End Select
        End Function

        Private Function ReadPrimitive(pt As Byte) As Object
            Select Case pt
                Case 1 : Return _reader.ReadBoolean()
                Case 2 : Return _reader.ReadByte()
                Case 3 : Return _reader.ReadChar()
                Case 5 : Return Decimal.Parse(_reader.ReadString(), Globalization.CultureInfo.InvariantCulture)
                Case 6 : Return _reader.ReadDouble()
                Case 7 : Return _reader.ReadInt16()
                Case 8 : Return _reader.ReadInt32()
                Case 9 : Return _reader.ReadInt64()
                Case 10 : Return _reader.ReadSByte()
                Case 11 : Return _reader.ReadSingle()
                Case 12 : Return New TimeSpan(_reader.ReadInt64())
                Case 13 : Return DateTime.FromBinary(_reader.ReadInt64())
                Case 14 : Return _reader.ReadUInt16()
                Case 15 : Return _reader.ReadUInt32()
                Case 16 : Return _reader.ReadUInt64()
                Case 17 : Return Nothing
                Case 18 : Return _reader.ReadString()
                Case Else
                    Throw New InvalidDataException(String.Format("Primitive type {0} isn't supported.", pt))
            End Select
        End Function

        Private Function Resolve(value As Object, seen As HashSet(Of Object)) As Object
            Dim reference = TryCast(value, Reference)
            If reference IsNot Nothing Then
                Dim target As Object = Nothing
                If Not _objects.TryGetValue(reference.Id, target) Then Return Nothing
                value = target
            End If
            If value Is Nothing OrElse Not seen.Add(value) Then Return value
            Dim rec = TryCast(value, ClassRecord)
            If rec IsNot Nothing Then
                For Each key In rec.Members.Keys.ToList()
                    rec.Members(key) = Resolve(rec.Members(key), seen)
                Next
            End If
            Dim arr = TryCast(value, Object())
            If arr IsNot Nothing Then
                For i = 0 To arr.Length - 1
                    arr(i) = Resolve(arr(i), seen)
                Next
            End If
            Return value
        End Function

        Private NotInheritable Class ReferenceEqualityComparer
            Implements IEqualityComparer(Of Object)
            Public Shared ReadOnly Instance As New ReferenceEqualityComparer()
            Public Overloads Function Equals(x As Object, y As Object) As Boolean Implements IEqualityComparer(Of Object).Equals
                Return ReferenceEquals(x, y)
            End Function
            Public Overloads Function GetHashCode(obj As Object) As Integer Implements IEqualityComparer(Of Object).GetHashCode
                Return Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj)
            End Function
        End Class

    End Class

End Namespace
