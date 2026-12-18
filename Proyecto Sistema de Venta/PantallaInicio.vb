Imports System.Drawing.Drawing2D
Imports System.Globalization

''' <summary>
''' Panel de inicio: cuánto se vendió hoy, estado de la caja, ventas de los últimos 7 días,
''' productos por agotarse, los más vendidos del mes y las últimas ventas.
''' </summary>
Public Class PantallaInicio
    Inherits Form

    Private _kpiVentas As Label
    Private _kpiVentasSub As Label
    Private _kpiTickets As Label
    Private _kpiTicketsSub As Label
    Private _kpiPromedio As Label
    Private _kpiPromedioSub As Label
    Private _kpiCaja As Label
    Private _kpiCajaSub As Label
    Private ReadOnly _grafico As New Panel()
    Private ReadOnly _gBajo As DataGridView
    Private ReadOnly _gTop As DataGridView
    Private ReadOnly _gUltimas As DataGridView
    Private ReadOnly _subtitulo As Label

    Private _dias As New List(Of KeyValuePair(Of DateTime, Decimal))()

    Public Sub New()
        Ui.IniciarPantalla(Me)
        Text = "Inicio"

        ' ---- Encabezado
        Dim encabezado As New Panel()
        encabezado.Dock = DockStyle.Top
        encabezado.Height = 64
        Dim titulo As Label = Ui.Titulo("Inicio")
        _subtitulo = Ui.Etiqueta("", True, 9.5F)
        _subtitulo.Dock = DockStyle.Top
        _subtitulo.Height = 20
        ' Con varios avisos no caben en un renglón: se cortan con "…" y el texto entero sale al pasar el mouse.
        _subtitulo.AutoEllipsis = True
        _ayudaSubtitulo = New ToolTip() With {.AutoPopDelay = 20000}
        AddHandler Disposed, Sub(s As Object, e As EventArgs) _ayudaSubtitulo.Dispose()
        Dim actualizar As Button = Ui.Boton("Actualizar", Ui.EstiloBoton.Secundario, Tema.IcoActualizar, 130)
        actualizar.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        actualizar.Location = New Point(encabezado.Width - 130, 8)
        AddHandler actualizar.Click, Sub(s As Object, e As EventArgs) Cargar()
        encabezado.Controls.Add(actualizar)
        encabezado.Controls.Add(_subtitulo)
        encabezado.Controls.Add(titulo)
        ' El título y el subtítulo no pasan por debajo del botón.
        encabezado.Padding = New Padding(0, 0, 130 + 24, 0)
        AddHandler encabezado.Resize, Sub(s As Object, e As EventArgs) actualizar.Left = encabezado.ClientSize.Width - actualizar.Width - CInt(12 * encabezado.DeviceDpi / 96.0)

        ' ---- Indicadores
        Dim kpis As New TableLayoutPanel()
        kpis.Dock = DockStyle.Top
        kpis.Height = 112
        kpis.ColumnCount = 4
        kpis.RowCount = 1
        For i As Integer = 1 To 4
            kpis.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 25.0F))
        Next
        kpis.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
        kpis.Controls.Add(CrearKpi("Vendido hoy", Tema.IcoCobrar, Tema.Exito, _kpiVentas, _kpiVentasSub), 0, 0)
        kpis.Controls.Add(CrearKpi("Tickets de hoy", Tema.IcoVentas, Tema.Acento, _kpiTickets, _kpiTicketsSub), 1, 0)
        kpis.Controls.Add(CrearKpi("Ticket promedio", Tema.IcoReportes, Color.FromArgb(124, 58, 237), _kpiPromedio, _kpiPromedioSub), 2, 0)
        kpis.Controls.Add(CrearKpi("Caja", Tema.IcoCaja, Color.FromArgb(217, 119, 6), _kpiCaja, _kpiCajaSub), 3, 0)

        ' ---- Cuadrícula de 2 x 2
        Dim cuerpo As New TableLayoutPanel()
        cuerpo.Dock = DockStyle.Fill
        cuerpo.ColumnCount = 2
        cuerpo.RowCount = 2
        cuerpo.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 58.0F))
        cuerpo.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 42.0F))
        cuerpo.RowStyles.Add(New RowStyle(SizeType.Percent, 52.0F))
        cuerpo.RowStyles.Add(New RowStyle(SizeType.Percent, 48.0F))

        _grafico.Dock = DockStyle.Fill
        _grafico.BackColor = Tema.Tarjeta
        SinParpadeo(_grafico)
        AddHandler _grafico.Paint, AddressOf PintarGrafico
        AddHandler _grafico.Resize, Sub(s As Object, e As EventArgs) _grafico.Invalidate()

        _gBajo = Ui.Grilla()
        _gTop = Ui.Grilla()
        _gUltimas = Ui.Grilla()
        Tema.MensajeVacia(_gBajo, "Todos los productos tienen stock suficiente.")
        Tema.MensajeVacia(_gTop, "Todavía no hay ventas este mes.")
        Tema.MensajeVacia(_gUltimas, "Todavía no hay ventas hoy.")
        AddHandler _gBajo.DataBindingComplete, AddressOf PintarBajoStock
        For Each g As DataGridView In New DataGridView() {_gBajo, _gTop, _gUltimas}
            Dim grilla As DataGridView = g
            AddHandler grilla.DataBindingComplete, Sub(o As Object, ev As DataGridViewBindingCompleteEventArgs) grilla.ClearSelection()
        Next

        cuerpo.Controls.Add(Bloque("Ventas de los últimos 7 días", _grafico), 0, 0)
        cuerpo.Controls.Add(Bloque("Productos por agotarse", _gBajo), 1, 0)
        cuerpo.Controls.Add(Bloque("Más vendidos del mes", _gTop), 0, 1)
        cuerpo.Controls.Add(Bloque("Últimas ventas", _gUltimas), 1, 1)

        Controls.Add(cuerpo)
        Controls.Add(Ui.Espacio(8))
        Controls.Add(kpis)
        Controls.Add(Ui.Espacio(8))
        Controls.Add(encabezado)
        Ui.TerminarPantalla(Me)
    End Sub

    Private Shared Sub SinParpadeo(c As Control)
        Dim p = GetType(Control).GetProperty("DoubleBuffered", Reflection.BindingFlags.Instance Or Reflection.BindingFlags.NonPublic)
        If p IsNot Nothing Then p.SetValue(c, True, Nothing)
    End Sub

    ''' <summary>Tarjeta con un título arriba y un contenido que ocupa el resto.</summary>
    Private Function Bloque(titulo As String, contenido As Control) As Control
        Dim t As Panel = Ui.Tarjeta()
        t.Dock = DockStyle.Fill
        t.Margin = New Padding(0, 0, 12, 12)
        Dim l As Label = Ui.Etiqueta(titulo, False, 10.5F, True)
        l.Dock = DockStyle.Top
        l.Height = 30
        contenido.Dock = DockStyle.Fill
        t.Controls.Add(contenido)
        t.Controls.Add(l)
        Return t
    End Function

    Private Function CrearKpi(titulo As String, icono As Integer, color As Color, ByRef valor As Label, ByRef detalle As Label) As Control
        Dim t As Panel = Ui.Tarjeta()
        t.Dock = DockStyle.Fill
        t.Margin = New Padding(0, 0, 12, 0)
        t.Padding = New Padding(18, 14, 18, 12)

        Dim ico As New PictureBox()
        ico.Size = New Size(36, 36)
        ico.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        ico.BackColor = Color.Transparent
        ico.SizeMode = PictureBoxSizeMode.CenterImage
        AddHandler ico.HandleCreated, Sub(s As Object, e As EventArgs)
                                          ico.Image = IconoCirculo(icono, ico.Width, color)
                                      End Sub
        AddHandler t.Resize, Sub(s As Object, e As EventArgs) ico.Location = New Point(t.ClientSize.Width - t.Padding.Right - ico.Width, t.Padding.Top)

        Dim lt As Label = Ui.Etiqueta(titulo, True, 9.5F)
        lt.Dock = DockStyle.Top : lt.Height = 22
        valor = Ui.Etiqueta("—", False, 20.0F, True)
        valor.Dock = DockStyle.Top : valor.Height = 40
        detalle = Ui.Etiqueta("", True, 8.5F)
        detalle.Dock = DockStyle.Top : detalle.Height = 20

        t.Controls.Add(ico)
        t.Controls.Add(detalle)
        t.Controls.Add(valor)
        t.Controls.Add(lt)
        ico.BringToFront()
        Return t
    End Function

    ''' <summary>Icono blanco sobre un círculo de color suave.</summary>
    Private Shared Function IconoCirculo(glifo As Integer, lado As Integer, color As Color) As Bitmap
        Dim bmp As New Bitmap(lado, lado)
        Using g As Graphics = Graphics.FromImage(bmp)
            g.SmoothingMode = SmoothingMode.AntiAlias
            Using b As New SolidBrush(Color.FromArgb(28, color))
                g.FillEllipse(b, 0, 0, lado - 1, lado - 1)
            End Using
            Dim interior As Integer = CInt(lado * 0.5)
            Using ico As Bitmap = Tema.Icono(glifo, interior, color)
                g.DrawImage(ico, (lado - interior) \ 2, (lado - interior) \ 2)
            End Using
        End Using
        Return bmp
    End Function

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        Cargar()
    End Sub

    ' ------------------------------------------------------------------ Datos

    ''' <summary>Minutos de diferencia con el reloj del servidor desde los que se avisa.</summary>
    Private Const MinutosDesfaseAviso As Integer = 2

    Private ReadOnly _ayudaSubtitulo As ToolTip

    Private Sub Cargar()
        Dim cultura As CultureInfo = CultureInfo.CurrentCulture
        _subtitulo.Text = "Resumen de " & DateTime.Today.ToString("dddd d 'de' MMMM 'de' yyyy", cultura)
        _subtitulo.ForeColor = Tema.Tenue
        Try
            ' Si se factura con CAI, los avisos (CAI por vencer, pocos números) se ven aquí primero.
            Fiscal.Recargar()
            Dim prov As IProveedorFiscal = Fiscal.Proveedor()
            Dim avisos As New List(Of String)()
            ' Las ventas llevan la hora del servidor; si esta computadora tiene otra, se avisa.
            Dim desfase As TimeSpan = BD.DesfaseReloj()
            If Math.Abs(desfase.TotalMinutes) >= MinutosDesfaseAviso Then
                avisos.Add("La hora de esta computadora difiere " & CInt(Math.Abs(desfase.TotalMinutes)).ToString() &
                           " minutos de la del servidor. Corrija la fecha y hora de Windows.")
            End If
            If prov IsNot Nothing Then
                For Each a As String In prov.Avisos()
                    avisos.Add("Facturación: " & a)
                Next
            End If
            ' Copias de seguridad: sin copias, una copia vieja o una prueba fallida se ven aquí en rojo.
            If Seguridad.EsAdministrador Then avisos.AddRange(Respaldo.Avisos())
            Dim nueva As VersionDisponible = Actualizaciones.Disponible
            If Seguridad.EsAdministrador AndAlso nueva IsNot Nothing Then
                avisos.Add("Hay una versión nueva del programa (" & nueva.Version.ToString(3) & "): presione F1 → Buscar actualizaciones.")
            End If
            ' Lotes vencidos o por vencer (ver Inventario > Por vencer…).
            If Seguridad.Puede(Permiso.Inventario) Then
                Dim porVencer As DataTable = Lotes.PorVencer()
                If porVencer.Rows.Count > 0 Then
                    Dim vencidos As Integer = porVencer.Rows.Cast(Of DataRow)().Count(Function(f) Convert.ToString(f("Estado")) = "Vencido")
                    avisos.Add(If(vencidos > 0, vencidos & " lote(s) vencido(s)", porVencer.Rows.Count & " lote(s) por vencer") & ": vea Inventario > Por vencer.")
                End If
            End If
            If avisos.Count > 0 Then
                _subtitulo.Text = String.Join("  ", avisos)
                _subtitulo.ForeColor = Tema.Peligro
            End If
            _ayudaSubtitulo.SetToolTip(_subtitulo, If(avisos.Count > 0, String.Join(vbCrLf, avisos), ""))
            Dim hoy As DataTable = BD.Consultar(
                "SELECT COUNT(*) AS n, IFNULL(SUM(total), 0) AS total, IFNULL(SUM(descuento), 0) AS descuento " &
                "FROM ventas WHERE estado <> 'Anulada' AND fecha >= @d AND fecha < @h",
                "@d", DateTime.Today, "@h", DateTime.Today.AddDays(1))
            Dim n As Integer = Convert.ToInt32(hoy.Rows(0)("n"))
            Dim total As Decimal = Convert.ToDecimal(hoy.Rows(0)("total"))
            ' Ayer hasta esta misma hora: comparar el día entero de ayer con medio día de hoy
            ' siempre daría "bajó" por la mañana.
            Dim ayer As Decimal = Convert.ToDecimal(BD.Escalar(
                "SELECT IFNULL(SUM(total), 0) FROM ventas WHERE estado <> 'Anulada' AND fecha >= @d AND fecha < @h",
                "@d", DateTime.Today.AddDays(-1), "@h", DateTime.Now.AddDays(-1)))

            _kpiVentas.Text = ImpresorTicket.Dinero(total)
            If ayer > 0 Then
                Dim cambio As Decimal = (total - ayer) / ayer * 100D
                _kpiVentasSub.Text = If(cambio >= 0, "▲ ", "▼ ") & Math.Abs(cambio).ToString("0") & "% frente a ayer a esta hora (" & ImpresorTicket.Dinero(ayer) & ")"
                _kpiVentasSub.ForeColor = If(cambio >= 0, Tema.Exito, Tema.Peligro)
            Else
                _kpiVentasSub.Text = "Ayer: sin ventas"
                _kpiVentasSub.ForeColor = Tema.Tenue
            End If

            _kpiTickets.Text = n.ToString()
            Dim articulos As Object = BD.Escalar(
                "SELECT IFNULL(SUM(d.cantidad), 0) FROM detalle_venta d JOIN ventas v ON v.id = d.venta_id " &
                "WHERE v.estado <> 'Anulada' AND v.fecha >= @d AND v.fecha < @h", "@d", DateTime.Today, "@h", DateTime.Today.AddDays(1))
            _kpiTicketsSub.Text = Convert.ToInt32(articulos).ToString() & " artículos vendidos"

            _kpiPromedio.Text = ImpresorTicket.Dinero(If(n > 0, Math.Round(total / n, 2), 0D))
            _kpiPromedioSub.Text = "Descuentos hoy: " & ImpresorTicket.Dinero(Convert.ToDecimal(hoy.Rows(0)("descuento")))

            Dim turno As Integer = Caja.TurnoAbiertoId()
            If turno > 0 Then
                Dim r As ResumenTurno = Caja.Resumen(turno)
                ' Arqueo ciego: el efectivo esperado solo lo ve un administrador.
                _kpiCaja.Text = If(Seguridad.Puede(Permiso.VerEsperado), ImpresorTicket.Dinero(r.Esperado), "Abierta")
                _kpiCaja.ForeColor = Tema.Texto
                _kpiCajaSub.Text = "Abierta desde " & r.Abierto.ToString("HH:mm") & " por " & r.UsuarioApertura
            Else
                _kpiCaja.Text = "Cerrada"
                _kpiCaja.ForeColor = Tema.Tenue
                _kpiCajaSub.Text = "Ábrala en Caja para vender"
            End If

            ' Últimos 7 días (incluye días sin ventas).
            Dim desde As DateTime = DateTime.Today.AddDays(-6)
            Dim porDia As New Dictionary(Of DateTime, Decimal)()
            For Each f As DataRow In BD.Consultar(
                "SELECT DATE(fecha) AS dia, SUM(total) AS total FROM ventas WHERE estado <> 'Anulada' AND fecha >= @d GROUP BY DATE(fecha)",
                "@d", desde).Rows
                porDia(Convert.ToDateTime(f("dia")).Date) = Convert.ToDecimal(f("total"))
            Next
            _dias = New List(Of KeyValuePair(Of DateTime, Decimal))()
            For i As Integer = 0 To 6
                Dim dia As DateTime = desde.AddDays(i)
                Dim v As Decimal = 0D
                porDia.TryGetValue(dia, v)
                _dias.Add(New KeyValuePair(Of DateTime, Decimal)(dia, v))
            Next
            _grafico.Invalidate()
            ' Lo que muestra el gráfico, en texto, para quien usa lector de pantalla.
            _grafico.AccessibleName = "Gráfico de ventas de los últimos 7 días"
            _grafico.AccessibleRole = AccessibleRole.Chart
            _grafico.AccessibleDescription = String.Join("; ", _dias.Select(Function(d) d.Key.ToString("dddd d") & ": " & ImpresorTicket.Dinero(d.Value)))

            ' Cada tabla se configura quieta y se mide una sola vez.
            Dim bajos As DataTable = BD.Consultar(
                "SELECT codigo AS 'Código', descripcion AS 'Producto', stock AS 'Stock', stock_minimo AS 'Mínimo', " &
                "CASE WHEN stock <= 0 THEN 'Agotado' WHEN stock <= stock_minimo THEN 'Bajo' ELSE 'Disponible' END AS 'Estado' FROM productos " &
                "WHERE activo = 1 AND controla_stock = 1 AND stock <= stock_minimo ORDER BY stock, descripcion LIMIT 50")
            Tema.CargarGrilla(_gBajo, bajos, Sub()
                                                 Ui.ColumnasNumero(_gBajo, "Stock", "Mínimo")
                                                 If _gBajo.Columns.Contains("Producto") Then _gBajo.Columns("Producto").FillWeight = 220
                                                 ' Aquí basta el nombre: el código interno solo quita espacio.
                                                 If _gBajo.Columns.Contains("Código") Then _gBajo.Columns("Código").Visible = False
                                             End Sub)

            Tema.CargarGrilla(_gTop, MasVendidos(New DateTime(DateTime.Today.Year, DateTime.Today.Month, 1)),
                              Sub()
                                  Ui.ColumnasNumero(_gTop, "Unidades")
                                  Ui.ColumnasDinero(_gTop, "Importe")
                                  If _gTop.Columns.Contains("Producto") Then _gTop.Columns("Producto").FillWeight = 220
                              End Sub)

            Dim ultimas As DataTable = BD.Consultar(
                "SELECT id AS 'N°', DATE_FORMAT(fecha, '%H:%i') AS 'Hora', metodo_pago AS 'Pago', total AS 'Total', estado AS 'Estado' " &
                "FROM ventas ORDER BY id DESC LIMIT 15")
            Tema.CargarGrilla(_gUltimas, ultimas, Sub() Ui.ColumnasDinero(_gUltimas, "Total"))
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Inicio")
        End Try
    End Sub

    Private Sub PintarBajoStock(sender As Object, e As DataGridViewBindingCompleteEventArgs)
        For Each fila As DataGridViewRow In _gBajo.Rows
            fila.DefaultCellStyle.BackColor = If(Convert.ToDecimal(fila.Cells("Stock").Value) <= 0D, Tema.FilaAgotada, Tema.FilaBaja)
        Next
    End Sub

    ' ------------------------------------------------------------------ Gráfico de barras

    Private Sub PintarGrafico(sender As Object, e As PaintEventArgs)
        Dim g As Graphics = e.Graphics
        g.SmoothingMode = SmoothingMode.AntiAlias
        g.Clear(Tema.Tarjeta)
        If _dias.Count = 0 Then Return

        Dim escala As Single = _grafico.DeviceDpi / 96.0F
        Dim cultura As CultureInfo = CultureInfo.CurrentCulture
        Dim maximo As Decimal = 0D
        For Each d In _dias
            maximo = Math.Max(maximo, d.Value)
        Next

        Dim abajo As Single = 26 * escala
        Dim arriba As Single = 24 * escala
        Dim area As New RectangleF(0, arriba, _grafico.ClientSize.Width, _grafico.ClientSize.Height - arriba - abajo)
        If area.Height < 10 Then Return

        ' Líneas guía suaves.
        Using guia As New Pen(Tema.Borde, 1)
            For i As Integer = 0 To 3
                Dim y As Single = area.Bottom - area.Height * i / 3.0F
                g.DrawLine(guia, area.Left, y, area.Right, y)
            Next
        End Using

        Dim hueco As Single = area.Width / _dias.Count
        Dim anchoBarra As Single = Math.Min(hueco * 0.56F, 56 * escala)
        Using fuenteValor As New Font("Segoe UI Semibold", 8.0F)
            Using fuenteDia As New Font("Segoe UI", 8.5F)
                For i As Integer = 0 To _dias.Count - 1
                    Dim d = _dias(i)
                    Dim esHoy As Boolean = (d.Key = DateTime.Today)
                    Dim alto As Single = If(maximo > 0, CSng(d.Value / maximo) * (area.Height - 4 * escala), 0)
                    Dim x As Single = area.Left + hueco * i + (hueco - anchoBarra) / 2
                    Dim barra As New RectangleF(x, area.Bottom - Math.Max(alto, 2 * escala), anchoBarra, Math.Max(alto, 2 * escala))
                    Using b As New SolidBrush(If(esHoy, Tema.Acento, Color.FromArgb(147, 197, 253)))
                        Using ruta As GraphicsPath = ArribaRedondeado(barra, Math.Min(5 * escala, anchoBarra / 2))
                            g.FillPath(b, ruta)
                        End Using
                    End Using

                    If d.Value > 0 Then
                        Dim texto As String = Compacto(d.Value)
                        Dim tam As Size = TextRenderer.MeasureText(texto, fuenteValor)
                        TextRenderer.DrawText(g, texto, fuenteValor,
                            New Point(CInt(x + anchoBarra / 2 - tam.Width / 2), CInt(barra.Top - tam.Height - 2)), If(esHoy, Tema.Acento, Tema.Tenue))
                    End If
                    Dim etiqueta As String = If(esHoy, "Hoy", cultura.TextInfo.ToTitleCase(d.Key.ToString("ddd d", cultura)))
                    Dim t2 As Size = TextRenderer.MeasureText(etiqueta, fuenteDia)
                    TextRenderer.DrawText(g, etiqueta, fuenteDia,
                        New Point(CInt(x + anchoBarra / 2 - t2.Width / 2), CInt(area.Bottom + 6 * escala)), If(esHoy, Tema.Texto, Tema.Tenue))
                Next
            End Using
        End Using

        If maximo = 0 Then
            TextRenderer.DrawText(g, "Todavía no hay ventas en estos días.", _grafico.Font, Rectangle.Round(area), Tema.Tenue,
                                  TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter)
        End If
    End Sub

    Private Shared Function Compacto(v As Decimal) As String
        If v >= 1000000D Then Return (v / 1000000D).ToString("0.#") & "M"
        If v >= 10000D Then Return (v / 1000D).ToString("0") & "k"
        If v >= 1000D Then Return (v / 1000D).ToString("0.#") & "k"
        Return v.ToString("0")
    End Function

    Private Shared Function ArribaRedondeado(r As RectangleF, radio As Single) As GraphicsPath
        Dim ruta As New GraphicsPath()
        Dim d As Single = radio * 2
        If d <= 0 OrElse r.Height < d Then
            ruta.AddRectangle(r)
            Return ruta
        End If
        ruta.AddArc(r.X, r.Y, d, d, 180, 90)
        ruta.AddArc(r.Right - d, r.Y, d, d, 270, 90)
        ruta.AddLine(r.Right, r.Y + radio, r.Right, r.Bottom)
        ruta.AddLine(r.Right, r.Bottom, r.X, r.Bottom)
        ruta.CloseFigure()
        Return ruta
    End Function

    ''' <summary>
    ''' Los 10 productos con más unidades desde la fecha dada: una fila por código (aunque se haya
    ''' renombrado) con el nombre que tiene hoy; si el producto ya no existe, el de la venta.
    ''' </summary>
    Friend Shared Function MasVendidos(desde As DateTime) As DataTable
        Return BD.Consultar(
            "SELECT COALESCE(NULLIF(p.descripcion, ''), MAX(d.descripcion)) AS 'Producto', SUM(d.cantidad) AS 'Unidades', SUM(d.importe) AS 'Importe' " &
            "FROM detalle_venta d JOIN ventas v ON v.id = d.venta_id LEFT JOIN productos p ON p.codigo = d.producto_codigo " &
            "WHERE v.estado <> 'Anulada' AND v.fecha >= @d GROUP BY d.producto_codigo, p.descripcion ORDER BY SUM(d.cantidad) DESC LIMIT 10",
            "@d", desde)
    End Function

End Class
