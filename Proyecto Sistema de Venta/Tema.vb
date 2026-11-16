Imports System.Drawing.Drawing2D
Imports System.Drawing.Text
Imports System.Reflection

''' <summary>
''' Aspecto visual de todo el sistema: colores, botones redondeados, tarjetas, tablas e iconos.
''' Cada pantalla define su distribución en el diseñador; aquí se le da el acabado al mostrarla
''' (Tema.Aplicar). Para cambiar un color en todo el programa basta cambiarlo aquí.
''' </summary>
Public NotInheritable Class Tema

    Private Sub New()
    End Sub

    ' ------------------------------------------------------------------ Colores
    Public Shared ReadOnly Fondo As Color = Color.FromArgb(243, 244, 246)
    Public Shared ReadOnly Tarjeta As Color = Color.White
    Public Shared ReadOnly Texto As Color = Color.FromArgb(17, 24, 39)
    Public Shared ReadOnly Tenue As Color = Color.FromArgb(107, 114, 128)
    Public Shared ReadOnly Borde As Color = Color.FromArgb(229, 231, 235)
    Public Shared ReadOnly Acento As Color = Color.FromArgb(37, 99, 235)
    Public Shared ReadOnly Exito As Color = Color.FromArgb(22, 163, 74)
    Public Shared ReadOnly Peligro As Color = Color.FromArgb(220, 38, 38)
    Public Shared ReadOnly Lateral As Color = Color.FromArgb(17, 24, 39)
    Public Shared ReadOnly FilaAgotada As Color = Color.FromArgb(254, 226, 226)
    Public Shared ReadOnly FilaBaja As Color = Color.FromArgb(254, 243, 199)

    ' ------------------------------------------------------------------ Iconos (fuente de iconos de Windows)
    Public Const IcoVentas As Integer = &HE7BF
    Public Const IcoProductos As Integer = &HE7B8
    Public Const IcoClientes As Integer = &HE716
    Public Const IcoCategorias As Integer = &HE8EC
    Public Const IcoUsuarios As Integer = &HE77B
    Public Const IcoLista As Integer = &HE8FD
    Public Const IcoCelular As Integer = &HE8EA
    Public Const IcoReportes As Integer = &HE9D2
    Public Const IcoAjustes As Integer = &HE713
    Public Const IcoSalir As Integer = &HE7E8
    Public Const IcoBuscar As Integer = &HE721
    Public Const IcoAgregar As Integer = &HE710
    Public Const IcoGuardar As Integer = &HE74E
    Public Const IcoEditar As Integer = &HE70F
    Public Const IcoEliminar As Integer = &HE74D
    Public Const IcoImprimir As Integer = &HE749
    Public Const IcoVer As Integer = &HE7B3
    Public Const IcoLimpiar As Integer = &HE72C
    Public Const IcoExportar As Integer = &HE896
    Public Const IcoCopiar As Integer = &HE8C8
    Public Const IcoCobrar As Integer = &HE8C7
    Public Const IcoInicio As Integer = &HE80F
    Public Const IcoCaja As Integer = &HE825
    Public Const IcoActualizar As Integer = &HE72C
    Public Const IcoHistorial As Integer = &HE81C
    Public Const IcoQuitar As Integer = &HE738
    Public Const IcoAnular As Integer = &HE711
    Public Const IcoCandado As Integer = &HE72E

    Private Shared ReadOnly _preparados As New HashSet(Of Control)()

    ''' <summary>Dibuja un icono de la fuente "Segoe MDL2 Assets" como imagen.</summary>
    Public Shared Function Icono(glifo As Integer, lado As Integer, color As Color) As Bitmap
        Dim bmp As New Bitmap(lado, lado)
        Using g As Graphics = Graphics.FromImage(bmp)
            g.TextRenderingHint = TextRenderingHint.AntiAlias
            Using f As New Font("Segoe MDL2 Assets", lado * 0.72F, FontStyle.Regular, GraphicsUnit.Pixel)
                Using b As New SolidBrush(color)
                    Using sf As New StringFormat(StringFormat.GenericTypographic)
                        sf.Alignment = StringAlignment.Center
                        sf.LineAlignment = StringAlignment.Center
                        g.DrawString(ChrW(glifo), f, b, New RectangleF(0, 0, lado, lado), sf)
                    End Using
                End Using
            End Using
        End Using
        Return bmp
    End Function

    ''' <summary>Pone un icono a la izquierda del texto de un botón, del color de su texto.</summary>
    Public Shared Sub PonerIcono(boton As Button, glifo As Integer)
        Dim lado As Integer = CInt(Math.Round(16 * boton.DeviceDpi / 96.0))
        Dim anterior As Image = boton.Image
        boton.Image = Icono(glifo, lado, boton.ForeColor)
        If anterior IsNot Nothing Then anterior.Dispose()
    End Sub

    ' ------------------------------------------------------------------ Aplicar a una pantalla

    ''' <summary>Da el acabado a una pantalla y a todo lo que contiene. Se puede llamar más de una vez.</summary>
    Public Shared Sub Aplicar(raiz As Control)
        For Each c As Control In raiz.Controls
            If TypeOf c Is Button Then
                PrepararBoton(DirectCast(c, Button))
            ElseIf TypeOf c Is DataGridView Then
                Grilla(DirectCast(c, DataGridView))
            ElseIf TypeOf c Is Panel AndAlso Convert.ToString(c.Tag) = "tarjeta" Then
                PrepararTarjeta(DirectCast(c, Panel))
            End If
            If c.HasChildren Then Aplicar(c)
        Next
    End Sub

    Private Shared Function Nuevo(c As Control) As Boolean
        SyncLock _preparados
            If Not _preparados.Add(c) Then Return False
        End SyncLock
        AddHandler c.Disposed, AddressOf Olvidar
        Return True
    End Function

    Private Shared Sub Olvidar(sender As Object, e As EventArgs)
        SyncLock _preparados
            _preparados.Remove(DirectCast(sender, Control))
        End SyncLock
    End Sub

    Private Shared Sub SinParpadeo(c As Control)
        Dim p As PropertyInfo = GetType(Control).GetProperty("DoubleBuffered", BindingFlags.Instance Or BindingFlags.NonPublic)
        If p IsNot Nothing Then p.SetValue(c, True, Nothing)
    End Sub

    Private Shared Function Mezclar(a As Color, b As Color, cuanto As Double) As Color
        Return Color.FromArgb(CInt(a.R + (CInt(b.R) - a.R) * cuanto),
                              CInt(a.G + (CInt(b.G) - a.G) * cuanto),
                              CInt(a.B + (CInt(b.B) - a.B) * cuanto))
    End Function

    ''' <summary>Color que se ve detrás de un control (salta los contenedores transparentes).</summary>
    Private Shared Function ColorDetras(c As Control) As Color
        Dim p As Control = c.Parent
        While p IsNot Nothing AndAlso p.BackColor.A < 255
            p = p.Parent
        End While
        If p Is Nothing Then Return Fondo
        Return p.BackColor
    End Function

    Private Shared Function Redondeado(r As RectangleF, radio As Single) As GraphicsPath
        Dim d As Single = radio * 2
        Dim ruta As New GraphicsPath()
        ruta.AddArc(r.X, r.Y, d, d, 180, 90)
        ruta.AddArc(r.Right - d, r.Y, d, d, 270, 90)
        ruta.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90)
        ruta.AddArc(r.X, r.Bottom - d, d, d, 90, 90)
        ruta.CloseFigure()
        Return ruta
    End Function

    ' ------------------------------------------------------------------ Botones

    Private Shared Sub PrepararBoton(b As Button)
        If b.FlatStyle <> FlatStyle.Flat Then Return
        If Not Nuevo(b) Then Return
        b.Cursor = Cursors.Hand
        AddHandler b.Paint, AddressOf PintarBoton
        AddHandler b.EnabledChanged, AddressOf Repintar
    End Sub

    Private Shared Sub Repintar(sender As Object, e As EventArgs)
        DirectCast(sender, Control).Invalidate()
    End Sub

    Private Shared Sub PintarBoton(sender As Object, e As PaintEventArgs)
        Dim b As Button = DirectCast(sender, Button)
        Dim g As Graphics = e.Graphics
        Dim detras As Color = ColorDetras(b)
        g.Clear(detras)
        g.SmoothingMode = SmoothingMode.AntiAlias

        Dim escala As Single = b.DeviceDpi / 96.0F
        Dim relleno As Color = b.BackColor
        If relleno.A < 255 Then relleno = detras
        Dim oscuro As Boolean = relleno.GetBrightness() < 0.25F
        Dim claro As Boolean = relleno.GetBrightness() > 0.85F
        Dim sobre As Boolean = b.ClientRectangle.Contains(b.PointToClient(Cursor.Position))
        Dim apretado As Boolean = sobre AndAlso (Control.MouseButtons And MouseButtons.Left) <> 0
        Dim hacia As Color = If(oscuro, Color.White, Color.Black)
        Dim colorTexto As Color = b.ForeColor

        If Not b.Enabled Then
            relleno = Mezclar(relleno, detras, 0.6)
            colorTexto = Mezclar(colorTexto, relleno, 0.55)
        ElseIf apretado Then
            relleno = Mezclar(relleno, hacia, If(claro, 0.1, 0.2))
        ElseIf sobre Then
            relleno = Mezclar(relleno, hacia, If(claro, 0.05, 0.1))
        End If

        Dim caja As New RectangleF(0.5F, 0.5F, b.Width - 1, b.Height - 1)
        Using ruta As GraphicsPath = Redondeado(caja, 6 * escala)
            Using br As New SolidBrush(relleno)
                g.FillPath(br, ruta)
            End Using
            If b.FlatAppearance.BorderSize > 0 Then
                Dim colorBorde As Color = b.FlatAppearance.BorderColor
                If colorBorde.IsEmpty Then colorBorde = Borde
                If Not b.Enabled Then colorBorde = Mezclar(colorBorde, detras, 0.5)
                Using pl As New Pen(colorBorde, 1)
                    g.DrawPath(pl, ruta)
                End Using
            End If
        End Using
        If b.Focused AndAlso b.Enabled AndAlso Not oscuro Then
            Using ruta As GraphicsPath = Redondeado(New RectangleF(2.5F, 2.5F, b.Width - 5, b.Height - 5), 4 * escala)
                Using pl As New Pen(Color.FromArgb(90, If(claro, Acento, Color.White)), 1)
                    g.DrawPath(pl, ruta)
                End Using
            End Using
        End If

        ' Contenido: icono (si tiene) y texto, centrados o a la izquierda según TextAlign.
        Dim img As Image = b.Image
        Dim separacion As Integer = If(img Is Nothing OrElse b.Text = "", 0, CInt(8 * escala))
        Dim anchoImg As Integer = If(img Is Nothing, 0, img.Width)
        Dim izquierda As Boolean = (b.TextAlign = ContentAlignment.MiddleLeft)
        Dim disponible As Integer = b.Width - b.Padding.Horizontal - anchoImg - separacion - CInt(8 * escala)
        Dim banderas As TextFormatFlags = TextFormatFlags.VerticalCenter Or TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPrefix
        Dim medida As Size = TextRenderer.MeasureText(g, b.Text, b.Font, New Size(Math.Max(disponible, 1), b.Height), banderas Or TextFormatFlags.SingleLine)
        Dim anchoTexto As Integer = Math.Min(medida.Width, Math.Max(disponible, 1))
        Dim x As Integer
        If izquierda Then
            x = b.Padding.Left
        Else
            x = (b.Width - (anchoImg + separacion + anchoTexto)) \ 2
        End If
        If img IsNot Nothing Then
            Dim y As Integer = (b.Height - img.Height) \ 2
            If b.Enabled Then
                g.DrawImage(img, x, y, img.Width, img.Height)
            Else
                ControlPaint.DrawImageDisabled(g, img, x, y, relleno)
            End If
            x += anchoImg + separacion
        End If
        TextRenderer.DrawText(g, b.Text, b.Font, New Rectangle(x, 0, anchoTexto + 2, b.Height), colorTexto,
                              banderas Or TextFormatFlags.SingleLine Or TextFormatFlags.Left)
    End Sub

    ' ------------------------------------------------------------------ Tarjetas (paneles blancos con borde suave)

    Private Shared Sub PrepararTarjeta(p As Panel)
        If Not Nuevo(p) Then Return
        SinParpadeo(p)
        AddHandler p.Paint, AddressOf PintarTarjeta
        AddHandler p.Resize, AddressOf Repintar
    End Sub

    Private Shared Sub PintarTarjeta(sender As Object, e As PaintEventArgs)
        Dim p As Panel = DirectCast(sender, Panel)
        Dim g As Graphics = e.Graphics
        g.SmoothingMode = SmoothingMode.AntiAlias
        Dim escala As Single = p.DeviceDpi / 96.0F
        Dim caja As New RectangleF(0.5F, 0.5F, p.Width - 1, p.Height - 1)
        Using ruta As GraphicsPath = Redondeado(caja, 8 * escala)
            ' Las esquinas de fuera se pintan del color del fondo para que la tarjeta se vea redondeada.
            Using fuera As New Region(New Rectangle(0, 0, p.Width, p.Height))
                fuera.Exclude(ruta)
                Using br As New SolidBrush(ColorDetras(p))
                    g.FillRegion(br, fuera)
                End Using
            End Using
            Using pl As New Pen(Borde, 1)
                g.DrawPath(pl, ruta)
            End Using
        End Using
    End Sub

    ' ------------------------------------------------------------------ Tablas

    ''' <summary>Aspecto de las tablas: sin rejilla vertical, encabezado gris claro y selección azul suave.</summary>
    Public Shared Sub Grilla(g As DataGridView)
        If Not Nuevo(g) Then Return
        SinParpadeo(g)
        Dim escala As Single = g.DeviceDpi / 96.0F
        g.BorderStyle = BorderStyle.None
        g.BackgroundColor = Tarjeta
        g.GridColor = Borde
        g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal
        g.RowHeadersVisible = False
        g.AllowUserToResizeRows = False
        g.EnableHeadersVisualStyles = False
        g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None
        g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
        g.ColumnHeadersHeight = CInt(38 * escala)
        g.RowTemplate.Height = CInt(34 * escala)
        g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill

        Dim cab As DataGridViewCellStyle = g.ColumnHeadersDefaultCellStyle
        cab.BackColor = Color.FromArgb(249, 250, 251)
        cab.ForeColor = Color.FromArgb(75, 85, 99)
        cab.SelectionBackColor = cab.BackColor
        cab.SelectionForeColor = cab.ForeColor
        cab.Font = New Font("Segoe UI Semibold", 9.0F)
        cab.Padding = New Padding(6, 0, 6, 0)

        Dim fila As DataGridViewCellStyle = g.DefaultCellStyle
        fila.BackColor = Tarjeta
        fila.ForeColor = Texto
        fila.Font = New Font("Segoe UI", 9.5F)
        fila.SelectionBackColor = Color.FromArgb(219, 234, 254)
        fila.SelectionForeColor = Texto
        fila.Padding = New Padding(6, 0, 6, 0)
    End Sub

End Class
