Imports System.IO
Imports System.Text
Imports DWSIM.SharedClasses.DataRegression.Engine
Imports DWSIM.SharedClasses.DataRegression.Models
Imports Newtonsoft.Json

Namespace Global.DWSIM.SharedClasses.DataRegression.Files

    ''' <summary>
    ''' Reads and writes regression case files. A case is saved as JSON. The reader also takes the
    ''' binary files of DWSIM 2 to 10 (the samples and older user files) and the JSON files that the
    ''' classic window saved as .dwrsd2, so every interface opens every case the same way.
    ''' </summary>
    Public Module RegressionCaseFile

        ''' <summary>The extensions that the open dialogs offer.</summary>
        Public ReadOnly Extensions As String() = {".dwrsd", ".dwrsd2", ".json"}

        Public Function Load(path As String) As RegressionCase
            Using fs = File.OpenRead(path)
                Dim c = Read(fs)
                c.filename = path
                Return c
            End Using
        End Function

        Public Function Read(stream As Stream) As RegressionCase
            Dim ms As New MemoryStream()
            stream.CopyTo(ms)
            Dim bytes = ms.ToArray()
            Dim c As RegressionCase
            If LegacyBinaryReader.LooksLikeBinary(bytes) Then
                c = FromLegacy(LegacyBinaryReader.ReadRoot(New MemoryStream(bytes)))
            Else
                Dim text = Encoding.UTF8.GetString(bytes).TrimStart(ChrW(&HFEFF))
                c = JsonConvert.DeserializeObject(Of RegressionCase)(text)
                If c Is Nothing Then Throw New InvalidDataException("The file doesn't contain a regression case.")
            End If
            Normalize(c)
            Return c
        End Function

        Public Sub Save(c As RegressionCase, path As String)
            File.WriteAllText(path, ToJson(c), New UTF8Encoding(False))
            c.filename = path
        End Sub

        Public Function ToJson(c As RegressionCase) As String
            Return JsonConvert.SerializeObject(c, Formatting.Indented)
        End Function

        ''' <summary>
        ''' Fills what older files leave out: the model names that were renamed, the parameter bounds
        ''' that were saved as zero, the Use flag of each point and the empty lists.
        ''' </summary>
        Public Sub Normalize(c As RegressionCase)
            If c.model Is Nothing Then c.model = "Peng-Robinson"
            If c.model.ToLowerInvariant() = "prsv2" Then c.model = "PRSV2-M"
            If c.model = "PC-SAFT" Then c.model = "Peng-Robinson"
            For Each name In {"tp", "x1p", "x2p", "yp", "pp", "calct", "calcp", "calcy", "calcx1l1", "calcx1l2", "checkp", "ts", "tl", "calcts", "calctl"}
                Dim f = GetType(RegressionCase).GetField(name)
                If f.GetValue(c) Is Nothing Then f.SetValue(c, New ArrayList())
            Next
            Dim n = c.x1p.Count
            For Each list In {c.x2p, c.yp, c.tp, c.pp, c.ts, c.tl}
                While list.Count < n
                    list.Add(0.0)
                End While
            Next
            While c.checkp.Count < n
                c.checkp.Add(True)
            End While
            'JSON gives back whole numbers as Int64 and text as String; the engine reads Double and Boolean
            For Each list In {c.tp, c.x1p, c.x2p, c.yp, c.pp, c.ts, c.tl, c.calct, c.calcp, c.calcy, c.calcx1l1, c.calcx1l2, c.calcts, c.calctl}
                For i = 0 To list.Count - 1
                    list(i) = ToNumber(list(i))
                Next
            Next
            For i = 0 To c.checkp.Count - 1
                Dim b As Boolean
                If TypeOf c.checkp(i) Is Boolean Then Continue For
                c.checkp(i) = If(c.checkp(i) Is Nothing, True, If(Boolean.TryParse(c.checkp(i).ToString(), b), b, True))
            Next
            If String.IsNullOrEmpty(c.tunit) Then c.tunit = "C"
            If String.IsNullOrEmpty(c.punit) Then c.punit = "bar"
            If String.IsNullOrEmpty(c.method) Then c.method = "IPOPT"
            If String.IsNullOrEmpty(c.objfunction) Then c.objfunction = "Least Squares (min T/P)"
            If c.tolerance <= 0 Then c.tolerance = 0.00001
            If c.maxits <= 0 Then c.maxits = 250
            Dim def = ModelRegistry.GetDefinition(c.model)
            If def IsNot Nothing Then
                For i = 0 To def.ParameterCount - 1
                    If CaseAccessor.GetLowerBound(c, i) = 0.0 AndAlso CaseAccessor.GetUpperBound(c, i) = 0.0 Then
                        CaseAccessor.SetLowerBound(c, i, def.DefaultRows(i).LowerBound)
                        CaseAccessor.SetUpperBound(c, i, def.DefaultRows(i).UpperBound)
                    End If
                Next
            End If
        End Sub

        Private Function ToNumber(v As Object) As Double
            If v Is Nothing Then Return Double.NaN
            If TypeOf v Is Double Then Return DirectCast(v, Double)
            Dim text = TryCast(v, String)
            If text IsNot Nothing Then
                Dim d As Double
                If text.Trim().Length = 0 Then Return Double.NaN
                If Double.TryParse(text, Globalization.NumberStyles.Float, Globalization.CultureInfo.InvariantCulture, d) Then Return d
                If Double.TryParse(text, Globalization.NumberStyles.Float, Globalization.CultureInfo.CurrentCulture, d) Then Return d
                Return Double.NaN
            End If
            Try
                Return Convert.ToDouble(v, Globalization.CultureInfo.InvariantCulture)
            Catch
                Return Double.NaN
            End Try
        End Function

        Private Function FromLegacy(root As Object) As RegressionCase
            Dim rec = TryCast(root, LegacyBinaryReader.ClassRecord)
            If rec Is Nothing OrElse Not rec.TypeName.EndsWith(".RegressionCase", StringComparison.Ordinal) Then
                Throw New InvalidDataException("The file doesn't contain a regression case.")
            End If
            Dim c As New RegressionCase()
            For Each f In GetType(RegressionCase).GetFields()
                Dim value As Object = Nothing
                If Not rec.Members.TryGetValue(f.Name, value) Then Continue For
                If f.FieldType Is GetType(ArrayList) Then
                    f.SetValue(c, ToArrayList(value))
                ElseIf f.FieldType Is GetType(DataType) Then
                    Dim e = TryCast(value, LegacyBinaryReader.ClassRecord)
                    If e IsNot Nothing AndAlso e.Members.ContainsKey("value__") Then f.SetValue(c, CType(Convert.ToInt32(e.Members("value__")), DataType))
                ElseIf f.FieldType Is GetType(String) Then
                    f.SetValue(c, If(value Is Nothing, Nothing, value.ToString()))
                ElseIf f.FieldType Is GetType(Double) Then
                    If value IsNot Nothing Then f.SetValue(c, Convert.ToDouble(value, Globalization.CultureInfo.InvariantCulture))
                ElseIf f.FieldType Is GetType(Boolean) Then
                    If value IsNot Nothing Then f.SetValue(c, Convert.ToBoolean(value))
                End If
            Next
            Return c
        End Function

        Private Function ToArrayList(value As Object) As ArrayList
            Dim list As New ArrayList()
            Dim rec = TryCast(value, LegacyBinaryReader.ClassRecord)
            If rec Is Nothing Then Return list
            Dim items = TryCast(If(rec.Members.ContainsKey("_items"), rec.Members("_items"), Nothing), Object())
            Dim size = If(rec.Members.ContainsKey("_size"), Convert.ToInt32(rec.Members("_size")), If(items Is Nothing, 0, items.Length))
            If items Is Nothing Then Return list
            For i = 0 To Math.Min(size, items.Length) - 1
                Dim item = items(i)
                If TypeOf item Is String Then
                    Dim d As Double
                    If Double.TryParse(DirectCast(item, String), Globalization.NumberStyles.Float, Globalization.CultureInfo.InvariantCulture, d) Then item = d
                End If
                list.Add(item)
            Next
            Return list
        End Function

    End Module

End Namespace
