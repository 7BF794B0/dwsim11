Imports DWSIM.Interfaces.Enums.GraphicObjects
Imports DWSIM.DrawingTools.Point

Namespace GraphicObjects.Shapes

    ''' <summary>A yield reactor with a single mixed product and a separate duty port.</summary>
    Public Class YieldReactorGraphic
        Inherits ShapeGraphic

        Public Sub New()
            ObjectType = Interfaces.Enums.GraphicObjects.ObjectType.RCT_Yield
            Description = "Yield Reactor (RYield)"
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
            ' Enter from the side to keep the energy line clear of the equipment tag.
            InputConnectors(1).Position = New Point(X, Y + 0.8 * Height)
            InputConnectors(1).ConnectorName = "Energy Stream"
            InputConnectors(1).Direction = ConDir.Right
            OutputConnectors(0).Position = New Point(X + Width, Y + 0.5 * Height)
            OutputConnectors(0).ConnectorName = "Outlet"
            EnergyConnector.Active = False
        End Sub

        Private Shared Sub DrawVessel(canvas As SKCanvas, x As Single, y As Single, w As Single, h As Single,
                                      color As SKColor, stroke As Single, fill As Boolean)
            Using pen As New SKPaint With {.Color = color, .StrokeWidth = stroke, .Style = SKPaintStyle.Stroke,
                                           .StrokeJoin = SKStrokeJoin.Round, .StrokeCap = SKStrokeCap.Round, .IsAntialias = True},
                  path As New SKPath()
                path.AddRoundRect(New SKRect(x + 0.18F * w, y, x + 0.82F * w, y + h), 0.18F * w, 0.13F * h)
                path.AddRect(New SKRect(x, y + 0.43F * h, x + 0.18F * w, y + 0.57F * h))
                path.AddRect(New SKRect(x + 0.82F * w, y + 0.43F * h, x + w, y + 0.57F * h))
                If fill Then
                    Using brush As New SKPaint With {.Color = color.WithAlpha(45), .IsAntialias = True}
                        canvas.DrawPath(path, brush)
                    End Using
                End If
                canvas.DrawPath(path, pen)
                canvas.DrawLine(x + 0.18F * w, y + 0.2F * h, x + 0.82F * w, y + 0.2F * h, pen)
                canvas.DrawLine(x, y + 0.8F * h, x + 0.82F * w, y + 0.8F * h, pen)
                pen.StrokeWidth = stroke * 1.5F
                canvas.DrawLine(x + 0.34F * w, y + 0.34F * h, x + 0.5F * w, y + 0.51F * h, pen)
                canvas.DrawLine(x + 0.66F * w, y + 0.34F * h, x + 0.5F * w, y + 0.51F * h, pen)
                canvas.DrawLine(x + 0.5F * w, y + 0.51F * h, x + 0.5F * w, y + 0.67F * h, pen)
            End Using
        End Sub

        Public Shared Function IconBytes() As Byte()
            Using bitmap As New SKBitmap(132, 150), canvas As New SKCanvas(bitmap)
                canvas.Clear(SKColors.Transparent)
                DrawVessel(canvas, 4, 4, 124, 142, New SKColor(28, 121, 165), 6, True)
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
                Dim color = If(GraphicsSurface.DarkCanvas, LineColorDark, LineColor)
                DrawVessel(canvas, X, Y, Width, Height, If(DrawMode = 1, SKColors.Black, color), LineWidth, DrawMode <> 1)
            End If
        End Sub
    End Class
End Namespace
