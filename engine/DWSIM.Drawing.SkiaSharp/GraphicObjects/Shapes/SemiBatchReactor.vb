Imports DWSIM.Interfaces.Enums.GraphicObjects
Imports DWSIM.DrawingTools.Point

Namespace GraphicObjects.Shapes

    ''' <summary>Stirred vessel with a separate metering line above the initial charge.</summary>
    Public Class SemiBatchReactorGraphic
        Inherits ShapeGraphic

        Public Sub New()
            ObjectType = Interfaces.Enums.GraphicObjects.ObjectType.RCT_SemiBatch
            Description = "Semi-Batch Reactor"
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
            If InputConnectors.Count = 1 Then InputConnectors.Add(New ConnectionPoint With {.Type = ConType.ConIn})
            If InputConnectors.Count = 2 Then InputConnectors.Add(New ConnectionPoint With {.Type = ConType.ConEn})
            If OutputConnectors.Count = 0 Then OutputConnectors.Add(New ConnectionPoint With {.Type = ConType.ConOut})
            InputConnectors(0).Position = New Point(X, Y + 0.43 * Height)
            InputConnectors(0).ConnectorName = "Initial Charge"
            InputConnectors(1).Position = New Point(X, Y + 0.07 * Height)
            InputConnectors(1).ConnectorName = "Metered Feed"
            InputConnectors(2).Position = New Point(X, Y + 0.81 * Height)
            InputConnectors(2).ConnectorName = "Energy Stream"
            InputConnectors(2).Direction = ConDir.Right
            OutputConnectors(0).Position = New Point(X + Width, Y + 0.81 * Height)
            OutputConnectors(0).ConnectorName = "Batch Product"
            EnergyConnector.Active = False
        End Sub

        Private Shared Sub DrawVessel(canvas As SKCanvas, x As Single, y As Single, w As Single, h As Single,
                                      color As SKColor, stroke As Single, fill As Boolean)
            Using pen As New SKPaint With {.Color = color, .StrokeWidth = stroke, .Style = SKPaintStyle.Stroke,
                                           .StrokeJoin = SKStrokeJoin.Round, .StrokeCap = SKStrokeCap.Round, .IsAntialias = True},
                  path As New SKPath()
                path.AddRoundRect(New SKRect(x + 0.16F * w, y + 0.19F * h, x + 0.84F * w, y + h), 0.22F * w, 0.15F * h)
                path.AddRect(New SKRect(x + 0.43F * w, y, x + 0.65F * w, y + 0.12F * h))
                If fill Then
                    Using brush As New SKPaint With {.Color = color.WithAlpha(42), .IsAntialias = True}
                        canvas.DrawPath(path, brush)
                    End Using
                End If
                canvas.DrawPath(path, pen)
                canvas.DrawLine(x, y + 0.43F * h, x + 0.16F * w, y + 0.43F * h, pen)
                canvas.DrawLine(x, y + 0.81F * h, x + 0.16F * w, y + 0.81F * h, pen)
                canvas.DrawLine(x + 0.84F * w, y + 0.81F * h, x + w, y + 0.81F * h, pen)
                canvas.DrawLine(x, y + 0.07F * h, x + 0.31F * w, y + 0.07F * h, pen)
                canvas.DrawLine(x + 0.31F * w, y + 0.07F * h, x + 0.31F * w, y + 0.29F * h, pen)
                canvas.DrawCircle(x + 0.31F * w, y + 0.39F * h, 0.016F * w, pen)
                canvas.DrawLine(x + 0.16F * w, y + 0.54F * h, x + 0.84F * w, y + 0.54F * h, pen)
                canvas.DrawLine(x + 0.54F * w, y + 0.12F * h, x + 0.54F * w, y + 0.76F * h, pen)
                pen.StrokeWidth = stroke * 1.5F
                canvas.DrawLine(x + 0.34F * w, y + 0.7F * h, x + 0.54F * w, y + 0.76F * h, pen)
                canvas.DrawLine(x + 0.54F * w, y + 0.76F * h, x + 0.74F * w, y + 0.7F * h, pen)
            End Using
        End Sub

        Public Shared Function IconBytes() As Byte()
            Using bitmap As New SKBitmap(128, 152), canvas As New SKCanvas(bitmap)
                canvas.Clear(SKColors.Transparent)
                DrawVessel(canvas, 4, 4, 120, 144, New SKColor(28, 121, 165), 6, True)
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
