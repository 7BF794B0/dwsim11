Imports System.Globalization
Imports System.IO
Imports System.IO.Compression
Imports System.Xml.Linq
Imports DWSIM.SharedClasses.DataRegression.Study

Namespace Global.DWSIM.SharedClasses.DataRegression.Files

    ''' <summary>A table read from a file or from the clipboard: an optional header row and the rows of cells as text.</summary>
    Public Class ImportedTable
        ''' <summary>The titles of the columns, or Nothing when the first row already has numbers.</summary>
        Public Property Header As List(Of String)
        Public Property Rows As New List(Of String())
    End Class

    ''' <summary>How a column of an imported table goes into the data of a case.</summary>
    Public Class ImportedColumn
        ''' <summary>The index of the column in the imported table.</summary>
        Public Property Index As Integer
        Public Property Column As DataColumn
        ''' <summary>The unit that the header gives (a DWSIM unit), or empty to use the unit of the table.</summary>
        Public Property Unit As String = ""
    End Class

    ''' <summary>
    ''' Reads experimental points from a spreadsheet (XLSX), a text file (CSV, TSV or TXT) or the text of the clipboard,
    ''' and finds which column is which from the headers ("T (K)", "P / kPa", "x1", "y1"...). Without headers, the
    ''' columns go in the order of the table.
    ''' </summary>
    Public Module DataImport

        Public ReadOnly FilePatterns As String() = {"*.xlsx", "*.csv", "*.tsv", "*.txt"}

        Public Function ReadFile(path As String) As ImportedTable
            Dim ext = IO.Path.GetExtension(path).ToLowerInvariant()
            If ext = ".xls" Then Throw New InvalidDataException("Old Excel files (.xls) can't be read. Save the sheet as .xlsx or .csv.")
            If ext = ".xlsx" OrElse ext = ".xlsm" Then Return ReadXlsx(path)
            Return ReadText(File.ReadAllText(path))
        End Function

        ''' <summary>Splits text into rows and cells: tabs first, then semicolons, then commas.</summary>
        Public Function ReadText(text As String) As ImportedTable
            Dim lines = text.Replace(vbCrLf, vbLf).Replace(vbCr, vbLf).Split({vbLf}, StringSplitOptions.None).
                Where(Function(l) l.Trim().Length > 0).ToList()
            Dim sep As Char
            If lines.Any(Function(l) l.Contains(vbTab)) Then
                sep = vbTab(0)
            ElseIf lines.Any(Function(l) l.Contains(";")) Then
                sep = ";"c
            Else
                sep = ","c
            End If
            Dim rows = lines.Select(Function(l) l.Split(sep).Select(Function(c) c.Trim().Trim(""""c)).ToArray()).ToList()
            Return Split(rows)
        End Function

        ''' <summary>The first sheet of a workbook, read from its XML parts.</summary>
        Public Function ReadXlsx(path As String) As ImportedTable
            Using fs = File.OpenRead(path), zip As New ZipArchive(fs, ZipArchiveMode.Read)
                Dim main As XNamespace = "http://schemas.openxmlformats.org/spreadsheetml/2006/main"
                Dim rel As XNamespace = "http://schemas.openxmlformats.org/officeDocument/2006/relationships"
                Dim pkg As XNamespace = "http://schemas.openxmlformats.org/package/2006/relationships"
                Dim load = Function(name As String) As XDocument
                               Dim e = zip.GetEntry(name)
                               If e Is Nothing Then Return Nothing
                               Using s = e.Open()
                                   Return XDocument.Load(s)
                               End Using
                           End Function
                Dim sheetPath = "xl/worksheets/sheet1.xml"
                Dim wb = load("xl/workbook.xml")
                Dim rels = load("xl/_rels/workbook.xml.rels")
                If wb IsNot Nothing AndAlso rels IsNot Nothing Then
                    Dim first = wb.Descendants(main + "sheet").FirstOrDefault()
                    Dim id = first?.Attribute(rel + "id")?.Value
                    Dim target = rels.Descendants(pkg + "Relationship").FirstOrDefault(Function(r) r.Attribute("Id")?.Value = id)?.Attribute("Target")?.Value
                    If Not String.IsNullOrEmpty(target) Then sheetPath = If(target.StartsWith("/"), target.TrimStart("/"c), "xl/" & target)
                End If
                Dim sharedStrings As New List(Of String)
                Dim sst = load("xl/sharedStrings.xml")
                If sst IsNot Nothing Then
                    For Each si In sst.Root.Elements(main + "si")
                        sharedStrings.Add(String.Concat(si.Descendants(main + "t").Select(Function(t) t.Value)))
                    Next
                End If
                Dim sheet = load(sheetPath)
                If sheet Is Nothing Then Throw New InvalidDataException("The workbook doesn't have a sheet.")
                Dim rows As New List(Of String())
                For Each r In sheet.Descendants(main + "row")
                    Dim cells As New SortedDictionary(Of Integer, String)
                    For Each c In r.Elements(main + "c")
                        Dim col = ColumnIndex(c.Attribute("r")?.Value)
                        If col < 0 Then col = If(cells.Count = 0, 0, cells.Keys.Max() + 1)
                        Dim t = c.Attribute("t")?.Value
                        Dim v = c.Element(main + "v")?.Value
                        Dim text As String
                        Select Case t
                            Case "s"
                                Dim k As Integer
                                text = If(Integer.TryParse(v, k) AndAlso k < sharedStrings.Count, sharedStrings(k), "")
                            Case "inlineStr"
                                text = String.Concat(c.Descendants(main + "t").Select(Function(x) x.Value))
                            Case Else
                                text = If(v, "")
                        End Select
                        cells(col) = text
                    Next
                    If cells.Count = 0 Then Continue For
                    Dim arr(cells.Keys.Max()) As String
                    For i = 0 To arr.Length - 1
                        arr(i) = If(cells.ContainsKey(i), cells(i), "")
                    Next
                    If arr.Any(Function(x) x.Trim().Length > 0) Then rows.Add(arr)
                Next
                Return Split(rows)
            End Using
        End Function

        Private Function ColumnIndex(reference As String) As Integer
            If String.IsNullOrEmpty(reference) Then Return -1
            Dim n = 0
            For Each ch In reference.ToUpperInvariant()
                If ch < "A"c OrElse ch > "Z"c Then Exit For
                n = n * 26 + (AscW(ch) - AscW("A"c) + 1)
            Next
            Return n - 1
        End Function

        ''' <summary>The first row is a header when none of its cells is a number.</summary>
        Private Function Split(rows As List(Of String())) As ImportedTable
            Dim t As New ImportedTable
            If rows.Count = 0 Then Return t
            Dim first = rows(0)
            If first.All(Function(c) c.Length = 0 OrElse Double.IsNaN(ParseNumber(c))) Then
                t.Header = first.ToList()
                rows = rows.Skip(1).ToList()
            End If
            t.Rows = rows
            Return t
        End Function

        ''' <summary>A number written with a point or with the decimal separator of the culture, or NaN.</summary>
        Public Function ParseNumber(text As String) As Double
            If String.IsNullOrWhiteSpace(text) Then Return Double.NaN
            Dim s = text.Trim()
            Dim v As Double
            If Double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, v) Then Return v
            If Double.TryParse(s, NumberStyles.Float, CultureInfo.CurrentCulture, v) Then Return v
            If Double.TryParse(s.Replace(","c, "."c), NumberStyles.Float, CultureInfo.InvariantCulture, v) Then Return v
            Return Double.NaN
        End Function

        ''' <summary>
        ''' Maps the columns of the table to the columns of the data. With a header, each title is matched by its name
        ''' and its unit; a column that isn't recognized is left out. Without a header, the columns follow
        ''' <paramref name="order"/>.
        ''' </summary>
        Public Function MapColumns(t As ImportedTable, order As IList(Of DataColumn),
                                   temperatureUnits As IEnumerable(Of String), pressureUnits As IEnumerable(Of String)) As List(Of ImportedColumn)
            Dim list As New List(Of ImportedColumn)
            If t.Header Is Nothing Then
                For i = 0 To order.Count - 1
                    list.Add(New ImportedColumn With {.Index = i, .Column = order(i)})
                Next
                Return list
            End If
            For i = 0 To t.Header.Count - 1
                Dim name As String = Nothing, unit As String = Nothing
                'a title such as "x1, liquid 2" names the column as a whole
                Dim col = ColumnOf(If(t.Header(i), "").Replace(",", ""))
                If col.HasValue Then
                    name = t.Header(i)
                Else
                    SplitTitle(t.Header(i), name, unit)
                    col = ColumnOf(name)
                End If
                If Not col.HasValue OrElse list.Any(Function(c) c.Column = col.Value) Then Continue For
                Dim units = If(col.Value = DataColumn.P, pressureUnits, If(col.Value = DataColumn.T OrElse col.Value = DataColumn.TL OrElse col.Value = DataColumn.TS, temperatureUnits, Nothing))
                Dim u = ""
                If units IsNot Nothing AndAlso Not String.IsNullOrEmpty(unit) Then
                    Dim norm = unit.Replace("°", "").Replace("º", "").Replace("deg", "").Trim()
                    u = units.FirstOrDefault(Function(x) String.Equals(x, unit, StringComparison.Ordinal))
                    If u Is Nothing Then u = units.FirstOrDefault(Function(x) String.Equals(x, norm, StringComparison.OrdinalIgnoreCase))
                    If u Is Nothing Then u = ""
                End If
                list.Add(New ImportedColumn With {.Index = i, .Column = col.Value, .Unit = u})
            Next
            Return list
        End Function

        ''' <summary>"T (K)", "T [K]", "T / K" and "T, K" give the name T and the unit K.</summary>
        Private Sub SplitTitle(title As String, ByRef name As String, ByRef unit As String)
            Dim s = If(title, "").Trim()
            unit = ""
            For Each pair In {Tuple.Create("("c, ")"c), Tuple.Create("["c, "]"c)}
                Dim a = s.IndexOf(pair.Item1), b = s.LastIndexOf(pair.Item2)
                If a >= 0 AndAlso b > a Then
                    unit = s.Substring(a + 1, b - a - 1).Trim()
                    name = s.Substring(0, a).Trim()
                    Return
                End If
            Next
            For Each sep In {"/"c, ","c}
                Dim k = s.IndexOf(sep)
                If k > 0 Then
                    name = s.Substring(0, k).Trim()
                    unit = s.Substring(k + 1).Trim()
                    Return
                End If
            Next
            name = s
        End Sub

        Private Function ColumnOf(name As String) As DataColumn?
            Dim n = If(name, "").ToLowerInvariant().Replace(" ", "").Replace("_", "").Replace("-", "")
            Select Case n
                Case "t", "temp", "temperature", "temperatura", "temperatur", "température"
                    Return DataColumn.T
                Case "p", "pres", "press", "pressure", "pressão", "pressao", "presión", "presion", "druck", "pression"
                    Return DataColumn.P
                Case "x", "x1", "xa", "x1'", "x'", "x1l1", "x1liquid1", "liquid", "liquid1", "líquido", "liquido"
                    Return DataColumn.X1
                Case "x2", "x1''", "x''", "x1""", "x1l2", "x1liquid2", "liquid2"
                    Return DataColumn.X2
                Case "y", "y1", "ya", "vapor", "vapour"
                    Return DataColumn.Y1
                Case "tl", "tliq", "liquidus", "liquidust", "tliquidus"
                    Return DataColumn.TL
                Case "ts", "tsol", "solidus", "solidust", "tsolidus"
                    Return DataColumn.TS
            End Select
            Return Nothing
        End Function

    End Module

End Namespace
