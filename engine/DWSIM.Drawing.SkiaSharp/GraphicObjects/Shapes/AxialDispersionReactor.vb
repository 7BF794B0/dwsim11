Imports DWSIM.Interfaces.Enums.GraphicObjects
Imports DWSIM.DrawingTools.Point

Namespace GraphicObjects.Shapes

    ''' <summary>A tubular reactor with arrows for forward flow and axial backmixing.</summary>
    Public Class ADRGraphic
        Inherits ShapeGraphic

        Public Sub New()
            ObjectType = Interfaces.Enums.GraphicObjects.ObjectType.RCT_ADR
            Description = "Axial Dispersion Reactor"
        End Sub

        Public Sub New(posX As Integer, posY As Integer, width As Integer, height As Integer)
            Me.New()
            SetPosition(New SKPoint(posX, posY))
            SetSize(New SKSize(width, height))
        End Sub

        Public Overrides Sub PositionConnectors()
            CreateConnectors(0, 0)
        End Sub

        Public Overrides Sub CreateConnectors(inCount As Integer, outCount As Integer)
            If InputConnectors.Count = 0 Then InputConnectors.Add(New ConnectionPoint With {.Type = ConType.ConIn})
            If InputConnectors.Count = 1 Then InputConnectors.Add(New ConnectionPoint With {.Type = ConType.ConEn})
            If OutputConnectors.Count = 0 Then OutputConnectors.Add(New ConnectionPoint With {.Type = ConType.ConOut})
            InputConnectors(0).Position = New Point(X, Y + 0.5 * Height)
            InputConnectors(0).ConnectorName = "Inlet"
            ' Keep the vertical energy line clear of the centered tag below the tube.
            InputConnectors(1).Position = New Point(X + 0.18 * Width, Y + Height)
            InputConnectors(1).ConnectorName = "Energy Stream"
            InputConnectors(1).Direction = ConDir.Up
            OutputConnectors(0).Position = New Point(X + Width, Y + 0.5 * Height)
            OutputConnectors(0).ConnectorName = "Outlet"
            EnergyConnector.Active = False
        End Sub

        Private Shared Sub DrawTube(canvas As SKCanvas, x As Single, y As Single, width As Single, height As Single,
                                    color As SKColor, stroke As Single, fill As Boolean)
            Dim cap = width * 0.09F
            Using pen As New SKPaint With {.Color = color, .IsAntialias = True, .StrokeWidth = stroke,
                                           .Style = SKPaintStyle.Stroke, .StrokeCap = SKStrokeCap.Round,
                                           .StrokeJoin = SKStrokeJoin.Round}, body As New SKPath()
                body.AddRoundRect(New SKRect(x, y, x + width, y + height), cap, height / 2)
                If fill Then
                    Using brush As New SKPaint With {.Color = color.WithAlpha(45), .IsAntialias = True}
                        canvas.DrawPath(body, brush)
                    End Using
                End If
                canvas.DrawPath(body, pen)
                canvas.DrawOval(x + cap, y + height / 2, cap, height / 2, pen)
                For Each forward In {True, False}
                    Dim level = y + If(forward, 0.33F, 0.67F) * height
                    Dim tip = x + If(forward, 0.83F, 0.33F) * width
                    Dim wing = tip + If(forward, -1, 1) * width * 0.085F
                    canvas.DrawLine(x + If(forward, 0.26F, 0.76F) * width, level, tip, level, pen)
                    canvas.DrawLine(wing, level - height * 0.14F, tip, level, pen)
                    canvas.DrawLine(wing, level + height * 0.14F, tip, level, pen)
                Next
            End Using
        End Sub

        Public Shared Function IconBytes() As Byte()
            Using bitmap As New SKBitmap(168, 68), canvas As New SKCanvas(bitmap)
                canvas.Clear(SKColors.Transparent)
                DrawTube(canvas, 4, 4, 160, 60, New SKColor(28, 121, 165), 6, True)
                Using data = bitmap.Encode(SKEncodedImageFormat.Png, 100)
                    Return data.ToArray()
                End Using
            End Using
        End Function

        Public Overrides Function GetIconAsStream() As IO.MemoryStream
            Return New IO.MemoryStream(IconBytes())
        End Function

        Public Overrides Sub Draw(g As Object)
            Dim canvas = DirectCast(g, SKCanvas)
            PositionConnectors()
            UpdateStatus()
            MyBase.Draw(g)
            If DrawMode = 2 Then
                DrawIcon(canvas)
            Else
                DrawTube(canvas, X, Y, Width, Height, If(DrawMode = 1, SKColors.Black, LineColor), LineWidth, DrawMode <> 1)
            End If
        End Sub
    End Class
End Namespace
