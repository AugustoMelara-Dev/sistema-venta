''' <summary>Ventas guardadas entre dos fechas, con su detalle, reimpresión del ticket y exportación.</summary>
Public Class ReporteVentas

    Private btnAnular As Button
    Private btnDevolver As Button

    ''' <summary>
    ''' Devuelve productos de la venta elegida: se marca cuántos de cada uno y si vuelven al
    ''' inventario. Con factura fiscal se emite una nota de crédito.
    ''' </summary>
    Private Sub DevolverProductos(sender As Object, e As EventArgs)
        Dim numero As Integer = VentaElegida()
        If numero = 0 Then
            Util.Advertir("Seleccione la venta de la que se devuelven productos.", "Devolución")
            Return
        End If
        Dim lineas As DataTable
        Try
            lineas = Devoluciones.LineasDevolvibles(numero)
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Devolución")
            Return
        End Try
        If lineas.Rows.Cast(Of DataRow)().All(Function(f) Convert.ToDecimal(f("disponible")) = 0D) Then
            Util.Advertir("Todos los productos de esta venta ya se devolvieron.", "Devolución")
            Return
        End If

        Dim elegidas As List(Of LineaDevolucion) = Nothing
        Dim motivo As String = ""
        Using f As New Form()
            f.Text = "Devolución de la venta N° " & numero.ToString("000000")
            f.FormBorderStyle = FormBorderStyle.Sizable
            f.MaximizeBox = False : f.MinimizeBox = False : f.ShowIcon = False : f.ShowInTaskbar = False
            f.StartPosition = FormStartPosition.CenterParent
            f.BackColor = Color.White
            f.Font = New Font("Segoe UI", 10.0F)
            f.ClientSize = New Size(760, 460)
            f.MinimumSize = New Size(560, 360)
            f.Padding = New Padding(16, 12, 16, 12)
            Dim lbl As Label = Ui.Etiqueta("Escriba cuántas unidades devuelve de cada producto. Desmarque ""Al inventario"" si vuelve dañado.", False, 10.0F)
            lbl.Dock = DockStyle.Top : lbl.Height = 44
            Dim g As New DataGridView() With {.Dock = DockStyle.Fill, .AllowUserToAddRows = False, .AllowUserToDeleteRows = False,
                                              .RowHeadersVisible = False, .BackgroundColor = Color.White,
                                              .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, .AccessibleName = "Productos de la venta"}
            g.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "producto", .HeaderText = "Producto", .ReadOnly = True, .FillWeight = 240})
            g.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "disponible", .HeaderText = "Se puede devolver", .ReadOnly = True, .FillWeight = 90})
            g.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "precio", .HeaderText = "Precio", .ReadOnly = True, .FillWeight = 80})
            g.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "devolver", .HeaderText = "Devolver", .FillWeight = 70})
            g.Columns.Add(New DataGridViewCheckBoxColumn() With {.Name = "stock", .HeaderText = "Al inventario", .FillWeight = 70})
            For Each fila As DataRow In lineas.Rows
                Dim disponible As Decimal = Convert.ToDecimal(fila("disponible"))
                Dim i As Integer = g.Rows.Add(Convert.ToString(fila("descripcion")), Cantidades.Texto(disponible),
                                              ImpresorTicket.Dinero(Convert.ToDecimal(fila("precio"))), "0", True)
                g.Rows(i).Tag = Convert.ToInt32(fila("id"))
                g.Rows(i).Cells("disponible").Tag = disponible
                g.Rows(i).Cells("producto").Tag = Convert.ToString(fila("codigo"))
                If disponible = 0D Then g.Rows(i).ReadOnly = True
            Next
            Dim lblMotivo As Label = Ui.Etiqueta("Motivo (obligatorio)", True, 9.0F)
            lblMotivo.Dock = DockStyle.Bottom : lblMotivo.Height = 24
            Dim txtMotivo As New TextBox() With {.Dock = DockStyle.Bottom, .MaxLength = 250, .AccessibleName = "Motivo de la devolución"}
            Dim ok As Button = Ui.Boton("Devolver", Ui.EstiloBoton.Primario, 0, 120)
            Dim cancelar As Button = Ui.Boton("Cancelar", Ui.EstiloBoton.Secundario, 0, 110)
            cancelar.DialogResult = DialogResult.Cancel
            Dim botones As New FlowLayoutPanel() With {.Dock = DockStyle.Bottom, .Height = 46, .FlowDirection = FlowDirection.RightToLeft,
                                                       .Padding = New Padding(0, 8, 0, 0)}
            botones.Controls.Add(ok) : botones.Controls.Add(cancelar)
            f.CancelButton = cancelar
            AddHandler ok.Click, Sub(s As Object, ev As EventArgs)
                                     g.EndEdit()
                                     Dim lista As New List(Of LineaDevolucion)()
                                     For Each r As DataGridViewRow In g.Rows
                                         Dim n As Decimal
                                         If Not Cantidades.Leer(Convert.ToString(r.Cells("devolver").Value), n) OrElse n < 0D OrElse
                                            n > Convert.ToDecimal(r.Cells("disponible").Tag) Then
                                             Ui.Mensaje(f, "Revise la cantidad de """ & Convert.ToString(r.Cells("producto").Value) & """.", "Devolución",
                                                             MessageBoxButtons.OK, MessageBoxIcon.Warning)
                                             Return
                                         End If
                                         If n > 0D Then lista.Add(New LineaDevolucion() With {.DetalleId = CInt(r.Tag), .Cantidad = n,
                                                                                             .AlStock = Convert.ToBoolean(r.Cells("stock").Value)})
                                     Next
                                     If lista.Count = 0 Then
                                         Ui.Mensaje(f, "Escriba cuántas unidades devuelve.", "Devolución", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                                         Return
                                     End If
                                     ' Productos con número de serie: si no vuelven todas las unidades, se dice cuáles.
                                     Dim vendidas As Dictionary(Of String, List(Of String))
                                     Try
                                         vendidas = Series.DeVenta(numero)
                                     Catch ex As Exception
                                         Util.Advertir(BD.MensajeError(ex), "Devolución")
                                         Return
                                     End Try
                                     For Each r As DataGridViewRow In g.Rows
                                         Dim codigo As String = Convert.ToString(r.Cells("producto").Tag)
                                         Dim linea As LineaDevolucion = lista.FirstOrDefault(Function(x) x.DetalleId = CInt(r.Tag))
                                         If linea Is Nothing OrElse Not vendidas.ContainsKey(codigo) Then Continue For
                                         If vendidas(codigo).Count = CInt(linea.Cantidad) Then Continue For
                                         Dim cuales As List(Of String) = Ui.PedirSeries(f, Convert.ToString(r.Cells("producto").Value) & " (¿cuáles vuelven?)",
                                                                                        CInt(linea.Cantidad), vendidas(codigo))
                                         If cuales Is Nothing Then Return
                                         linea.Series = cuales
                                     Next
                                     If txtMotivo.Text.Trim() = "" Then
                                         Ui.Mensaje(f, "Escriba el motivo de la devolución.", "Devolución", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                                         txtMotivo.Focus()
                                         Return
                                     End If
                                     elegidas = lista
                                     motivo = txtMotivo.Text.Trim()
                                     f.DialogResult = DialogResult.OK
                                 End Sub
            f.Controls.Add(g)
            f.Controls.Add(lblMotivo)
            f.Controls.Add(txtMotivo)
            f.Controls.Add(botones)
            f.Controls.Add(lbl)
            lblMotivo.SendToBack() : txtMotivo.SendToBack() : botones.SendToBack()
            f.AutoScaleDimensions = New SizeF(96.0F, 96.0F)
            f.AutoScaleMode = AutoScaleMode.Dpi
            Tema.Aplicar(f)
            If Ui.MostrarModal(f, Me) <> DialogResult.OK Then Return
        End Using

        Dim cancelado As Boolean
        Dim autorizacion As Autorizacion = Ui.PedirAutorizacion(Me, Seguridad.AccionDevolver, "Devolución de la venta N° " & numero.ToString("000000") & ".", cancelado)
        If cancelado Then Return
        Try
            Dim r As ResultadoDevolucion = Devoluciones.Registrar(numero, elegidas, motivo, autorizacion, Guid.NewGuid().ToString())
            Buscar()
            Dim texto As String = "Devolución registrada: " & ImpresorTicket.Dinero(r.Total) & If(r.NotaCredito IsNot Nothing, " (nota de crédito " & r.NotaCredito.Numero & ")", "") & "."
            texto &= vbCrLf & If(String.Equals(r.MetodoPago, "Efectivo", StringComparison.OrdinalIgnoreCase),
                                 "Entregue el efectivo al cliente: sale de esta caja.",
                                 "Reintegre el dinero por " & r.MetodoPago.ToLowerInvariant() & ".")
            Util.Informar(texto, "Devolución")
            Dim renglones As List(Of RenglonTicket) = Devoluciones.Componer(r)
            If ImpresorTicket.HayImpresora Then
                Try
                    ImpresorTicket.Imprimir(renglones)
                    Return
                Catch ex As Exception
                    ColaImpresion.Encolar(ColaImpresion.TipoDevolucion, r.Id, BD.MensajeError(ex))
                    Util.Advertir("No se pudo imprimir el comprobante: quedó en la cola para imprimirlo después. " & BD.MensajeError(ex) &
                                  vbCrLf & "Se mostrará en pantalla.", "Devolución")
                End Try
            End If
            ImpresorTicket.VistaPrevia(Me, renglones)
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Devolución")
        End Try
    End Sub

    Private _resumen As New List(Of String)()
    Private ReadOnly _ayudaResumen As New ToolTip()

    ''' <summary>
    ''' El resumen va a la derecha de los filtros, sin taparlos, con los renglones que caben enteros
    ''' (total primero, luego por forma de pago); el resumen completo se ve al pasar el mouse.
    ''' </summary>
    Private Sub MostrarResumen()
        AcomodarResumen()
        Dim lineas As New List(Of String)(_resumen.Where(Function(x) x <> ""))
        Dim medida As New Size(Math.Max(1, lblResumen.Width), Integer.MaxValue)
        Do While lineas.Count > 1 AndAlso
                 TextRenderer.MeasureText(String.Join(vbCrLf, lineas), lblResumen.Font, medida, TextFormatFlags.WordBreak).Height > lblResumen.Height
            lineas.RemoveAt(lineas.Count - 1)
        Loop
        lblResumen.Text = String.Join(vbCrLf, lineas)
        _ayudaResumen.SetToolTip(lblResumen, String.Join(vbCrLf, _resumen.Where(Function(x) x <> "")))
    End Sub

    ' Ancho de diseño del resumen y la escala en que se tomó: al agrandar la ventana vuelve a él.
    Private _anchoResumen As Integer
    Private _dpiResumen As Integer

    ''' <summary>
    ''' El resumen ocupa a la derecha el lugar que dejan libre los filtros, hasta su ancho de diseño;
    ''' se calcula siempre desde ese ancho para que, al achicar y volver a agrandar la ventana, lo recupere.
    ''' </summary>
    Friend Sub AcomodarResumen()
        If _anchoResumen = 0 Then
            _anchoResumen = lblResumen.Width
            _dpiResumen = DeviceDpi
        End If
        Dim anchoMaximo As Integer = CInt(Math.Round(_anchoResumen * DeviceDpi / CDbl(_dpiResumen)))
        Dim derecha As Integer = lblResumen.Right
        Dim filtros As Integer = PanelFiltro.Controls.Cast(Of Control)().
            Where(Function(x) x IsNot lblResumen AndAlso (x.Visible OrElse Not PanelFiltro.Visible) AndAlso x.Left < derecha).Select(Function(x) x.Right).DefaultIfEmpty(0).Max()
        Dim izquierda As Integer = Math.Max(derecha - anchoMaximo, filtros + CInt(Math.Round(12 * DeviceDpi / 96.0)))
        If izquierda < derecha Then lblResumen.SetBounds(izquierda, lblResumen.Top, derecha - izquierda, lblResumen.Height)
    End Sub

    Private Sub ReporteVentas_Disposed(sender As Object, e As EventArgs) Handles Me.Disposed
        _ayudaResumen.Dispose()
    End Sub

    Private Sub ReporteVentas_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        AddHandler PanelFiltro.Resize, Sub(s As Object, ev As EventArgs) MostrarResumen()
        Util.PrepararGrilla(dgvVentas)
        Util.PrepararGrilla(dgvDetalle)
        Tema.MensajeVacia(dgvVentas, "No hay ventas en esas fechas.")
        Tema.MensajeVacia(dgvDetalle, "Elija una venta para ver sus productos.")
        Ui.Buscador(dgvVentas, "Buscar por ticket, factura, cliente o cajero", "Ticket", "Factura", "Cliente", "Cajero", "Pago")
        label8.Text = "Historial de ventas"

        ' Botón para anular (solo administradores), debajo de Exportar.
        btnAnular = Ui.Boton("Anular venta seleccionada", Ui.EstiloBoton.Peligro, Tema.IcoAnular, 296)
        btnAnular.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        btnAnular.SetBounds(btnExportar.Left, btnExportar.Bottom + (btnVista.Top - btnReimprimir.Bottom), btnExportar.Width, btnExportar.Height)
        btnAnular.Visible = Seguridad.Puede(Permiso.Anular)
        AddHandler btnAnular.Click, AddressOf AnularVenta
        Controls.Add(btnAnular)
        btnAnular.BringToFront()
        ' Devolver productos (parcial o total): sin el permiso, lo autoriza un supervisor.
        btnDevolver = Ui.Boton("Devolver productos", Ui.EstiloBoton.Secundario, Tema.IcoAnular, 296)
        btnDevolver.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        btnDevolver.SetBounds(btnExportar.Left, btnAnular.Bottom + (btnVista.Top - btnReimprimir.Bottom), btnExportar.Width, btnExportar.Height)
        AddHandler btnDevolver.Click, AddressOf DevolverProductos
        Controls.Add(btnDevolver)
        btnDevolver.BringToFront()
        Tema.Aplicar(Me)
        Tema.PonerIcono(btnReimprimir, Tema.IcoImprimir)
        Tema.PonerIcono(btnVista, Tema.IcoVer)
        Tema.PonerIcono(btnExportar, Tema.IcoExportar)
        dtpDesde.Value = DateTime.Today
        dtpHasta.Value = DateTime.Today
        Buscar()
    End Sub

    Private Sub Buscar()
        If dtpHasta.Value.Date < dtpDesde.Value.Date Then dtpHasta.Value = dtpDesde.Value
        Try
            ' Con muchas ventas en el período se muestran las más recientes; los totales y la
            ' exportación son de todas.
            Dim t As DataTable = BD.Consultar(ConsultaVentas & " LIMIT " & (FilasHistorial + 1),
                "@desde", dtpDesde.Value.Date, "@hasta", dtpHasta.Value.Date.AddDays(1))
            Dim hayMas As Boolean = t.Rows.Count > FilasHistorial
            If hayMas Then t.Rows.RemoveAt(t.Rows.Count - 1)
            dgvVentas.DataSource = t
            For Each columna As String In New String() {"Subtotal", "Descuento", "Impuesto", "Total"}
                dgvVentas.Columns(columna).DefaultCellStyle.Format = "N2"
                dgvVentas.Columns(columna).DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
            Next
            dgvVentas.Columns("Fecha").DefaultCellStyle.Format = "dd/MM/yyyy HH:mm"

            dgvVentas.Columns("Ticket").FillWeight = 50
            dgvVentas.Columns("Cliente").FillWeight = 140

            Dim suma As DataRow = BD.Consultar(
                "SELECT COALESCE(SUM(estado <> 'Anulada'), 0) AS validas, COALESCE(SUM(estado = 'Anulada'), 0) AS anuladas, " &
                "COALESCE(SUM(IF(estado <> 'Anulada', total, 0)), 0) AS total FROM ventas WHERE fecha >= @desde AND fecha < @hasta",
                "@desde", dtpDesde.Value.Date, "@hasta", dtpHasta.Value.Date.AddDays(1)).Rows(0)
            Dim total As Decimal = Convert.ToDecimal(suma("total"))
            Dim validas As Integer = Convert.ToInt32(suma("validas"))
            Dim anuladas As Integer = Convert.ToInt32(suma("anuladas"))
            Dim porMetodo As New Dictionary(Of String, Decimal)(StringComparer.OrdinalIgnoreCase)
            ' Por forma de pago, desde la tabla pagos: una venta mixta reparte su total.
            For Each fila As DataRow In BD.Consultar(
                "SELECT p.metodo, SUM(p.monto) AS monto FROM ventas v JOIN pagos p ON p.venta_id = v.id " &
                "WHERE v.fecha >= @desde AND v.fecha < @hasta AND v.estado <> 'Anulada' GROUP BY p.metodo",
                "@desde", dtpDesde.Value.Date, "@hasta", dtpHasta.Value.Date.AddDays(1)).Rows
                porMetodo(Convert.ToString(fila("metodo"))) = Convert.ToDecimal(fila("monto"))
            Next
            Dim partes As New List(Of String)()
            For Each m As String In Ventas.MetodosPago.Concat({Ventas.MetodoCredito, Ventas.MetodoApartado})
                Dim v As Decimal = 0D
                porMetodo.TryGetValue(m, v)
                If v <> 0 Then partes.Add(m & " " & ImpresorTicket.Dinero(v))
            Next
            _resumen = New List(Of String) From {
                validas.ToString() & If(validas = 1, " venta", " ventas") &
                If(anuladas > 0, " (" & anuladas.ToString() & If(anuladas = 1, " anulada)", " anuladas)"), "") & "  ·  Total: " & ImpresorTicket.Dinero(total),
                String.Join("  ·  ", partes)}
            If hayMas Then _resumen.Add("En la lista, las " & FilasHistorial.ToString("N0") & " más recientes (Exportar las trae todas)")
            MostrarResumen()
            If t.Rows.Count = 0 Then dgvDetalle.DataSource = Nothing
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Reporte de ventas")
        End Try
    End Sub

    ''' <summary>Las ventas anuladas se ven tachadas y en gris.</summary>
    Private Sub dgvVentas_DataBindingComplete(sender As Object, e As DataGridViewBindingCompleteEventArgs) Handles dgvVentas.DataBindingComplete
        Dim tachada As New Font(dgvVentas.DefaultCellStyle.Font, FontStyle.Strikeout)
        For Each fila As DataGridViewRow In dgvVentas.Rows
            If String.Equals(Convert.ToString(fila.Cells("Estado").Value), "Anulada", StringComparison.OrdinalIgnoreCase) Then
                fila.DefaultCellStyle.ForeColor = Tema.Peligro
                fila.DefaultCellStyle.Font = tachada
            End If
        Next
    End Sub

    Private Sub AnularVenta(sender As Object, e As EventArgs)
        If Not Seguridad.Puede(Permiso.Anular) Then Return
        Dim numero As Integer = VentaElegida()
        If numero = 0 Then
            Util.Advertir("Seleccione la venta que quiere anular.", "Anular venta")
            Return
        End If
        If String.Equals(Convert.ToString(dgvVentas.CurrentRow.Cells("Estado").Value), "Anulada", StringComparison.OrdinalIgnoreCase) Then
            Util.Advertir("Esa venta ya está anulada.", "Anular venta")
            Return
        End If
        Dim total As Decimal = Convert.ToDecimal(dgvVentas.CurrentRow.Cells("Total").Value)
        If Not Util.Confirmar("¿Anular la venta N° " & numero.ToString("000000") & " por " & ImpresorTicket.Dinero(total) & "?" & vbCrLf & vbCrLf &
                              "Los productos vuelven al inventario y la venta deja de contar en los totales y en la caja. " &
                              "Si se pagó en efectivo, entregue el dinero al cliente.", "Anular venta", "Anular venta", True) Then Return
        ' Cancelar este cuadro (o dejarlo vacío) no anula la venta.
        Dim motivo As String = InputBox("Motivo de la anulación (obligatorio):", "Anular venta").Trim()
        If motivo = "" Then
            Util.Informar("La venta no se anuló: hace falta escribir el motivo.", "Anular venta")
            Return
        End If
        Try
            Ventas.Anular(numero, motivo)
            Buscar()
            Util.Informar("La venta N° " & numero.ToString("000000") & " fue anulada y el stock fue devuelto.", "Anular venta")
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Anular venta")
        End Try
    End Sub

    ''' <summary>Número de la venta marcada en la grilla, o 0 si no hay ninguna.</summary>
    Private Function VentaElegida() As Integer
        If dgvVentas.CurrentRow Is Nothing Then Return 0
        Dim valor As Object = dgvVentas.CurrentRow.Cells("Ticket").Value
        If valor Is Nothing OrElse valor Is DBNull.Value Then Return 0
        Return Convert.ToInt32(valor)
    End Function

    Private Sub dgvVentas_SelectionChanged(sender As Object, e As EventArgs) Handles dgvVentas.SelectionChanged
        Dim numero As Integer = VentaElegida()
        If numero = 0 Then Return
        Try
            dgvDetalle.DataSource = BD.Consultar(
                "SELECT producto_codigo AS 'Código', descripcion AS 'Producto', cantidad AS 'Cantidad', devuelto AS 'Devuelto', " &
                "precio AS 'Precio', importe AS 'Importe' FROM detalle_venta WHERE venta_id = @v ORDER BY id",
                "@v", numero)
            dgvDetalle.Columns("Precio").DefaultCellStyle.Format = "N2"
            dgvDetalle.Columns("Importe").DefaultCellStyle.Format = "N2"
        Catch ex As Exception
            ' Si falla el detalle, la lista de ventas sigue siendo útil.
            dgvDetalle.DataSource = Nothing
        End Try
    End Sub

    Private Sub btnBuscar_Click(sender As Object, e As EventArgs) Handles btnBuscar.Click
        Buscar()
    End Sub

    Private Sub btnHoy_Click(sender As Object, e As EventArgs) Handles btnHoy.Click
        dtpDesde.Value = DateTime.Today
        dtpHasta.Value = DateTime.Today
        Buscar()
    End Sub

    Private Sub btnMes_Click(sender As Object, e As EventArgs) Handles btnMes.Click
        dtpDesde.Value = New DateTime(DateTime.Today.Year, DateTime.Today.Month, 1)
        dtpHasta.Value = DateTime.Today
        Buscar()
    End Sub

    Private Function TicketElegido() As List(Of RenglonTicket)
        Dim numero As Integer = VentaElegida()
        If numero = 0 Then
            Util.Advertir("Seleccione una venta de la lista.", "Reporte de ventas")
            Return Nothing
        End If
        Dim t As DatosTicket = Ventas.Cargar(numero)
        If t Is Nothing Then
            Util.Advertir("No se encontró la venta " & numero.ToString() & ".", "Reporte de ventas")
            Return Nothing
        End If
        Return ImpresorTicket.Componer(t)
    End Function

    Private Sub btnReimprimir_Click(sender As Object, e As EventArgs) Handles btnReimprimir.Click
        Try
            Dim renglones As List(Of RenglonTicket) = TicketElegido()
            If renglones Is Nothing Then Return
            If Not ImpresorTicket.HayImpresora Then
                Util.Advertir("Todavía no hay una impresora de tickets elegida. Vaya a Configuración.", "Impresora")
                Return
            End If
            ImpresorTicket.Imprimir(renglones)
        Catch ex As Exception
            Util.Advertir("No se pudo imprimir." & vbCrLf & BD.MensajeError(ex, "Revise que la impresora esté encendida, conectada y con papel."), "Impresora")
        End Try
    End Sub

    Private Sub btnVista_Click(sender As Object, e As EventArgs) Handles btnVista.Click
        Try
            Dim renglones As List(Of RenglonTicket) = TicketElegido()
            If renglones IsNot Nothing Then ImpresorTicket.VistaPrevia(Me, renglones)
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Reporte de ventas")
        End Try
    End Sub

    ' ------------------------------------------------------------------ Exportar

    ''' <summary>Exportar: las ventas de la lista (CSV) o el libro de reportes (Excel).</summary>
    Private Sub btnExportar_Click(sender As Object, e As EventArgs) Handles btnExportar.Click
        Dim menu As New ContextMenuStrip()
        menu.Items.Add("Ventas de la lista (CSV)…", Nothing, AddressOf ExportarVentas)
        menu.Items.Add("Ventas de la lista (PDF)…", Nothing, AddressOf ExportarVentasPdf)
        Dim reportes As ToolStripItem = menu.Items.Add("Utilidad, inventario a costo, cajeros y compras (Excel)…", Nothing, AddressOf ExportarReportes)
        reportes.Enabled = Seguridad.Puede(Permiso.Reportes)
        Dim reportesPdf As ToolStripItem = menu.Items.Add("Utilidad, inventario a costo, cajeros y compras (PDF)…", Nothing, AddressOf ExportarReportesPdf)
        reportesPdf.Enabled = reportes.Enabled
        menu.Show(btnExportar, New Point(0, btnExportar.Height))
    End Sub

    Private Sub ExportarReportes(sender As Object, e As EventArgs)
        Using dialogo As New SaveFileDialog()
            dialogo.Filter = "Libro de Excel (*.xlsx)|*.xlsx"
            dialogo.FileName = "reportes_" & dtpDesde.Value.ToString("yyyyMMdd") & "_" & dtpHasta.Value.ToString("yyyyMMdd") & ".xlsx"
            If Ui.MostrarModal(dialogo, Me) <> System.Windows.Forms.DialogResult.OK Then Return
            Try
                Cursor = Cursors.WaitCursor
                Reportes.GuardarExcel(dialogo.FileName, dtpDesde.Value.Date, dtpHasta.Value.Date)
                Cursor = Cursors.Default
                Util.Informar("Archivo guardado:" & vbCrLf & dialogo.FileName, "Reportes")
            Catch ex As Exception
                Cursor = Cursors.Default
                Util.Advertir("No se pudo guardar el archivo." & vbCrLf & BD.MensajeError(ex, "Si el archivo está abierto en Excel, ciérrelo e intente de nuevo."), "Reportes")
            End Try
        End Using
    End Sub

    Private Sub ExportarReportesPdf(sender As Object, e As EventArgs)
        Using dialogo As New SaveFileDialog()
            dialogo.Filter = "PDF (*.pdf)|*.pdf"
            SugerirPdf(dialogo, "Reportes", "Reportes del negocio")
            If Ui.MostrarModal(dialogo, Me) <> System.Windows.Forms.DialogResult.OK Then Return
            Try
                Cursor = Cursors.WaitCursor
                Reportes.GuardarPdf(dialogo.FileName, dtpDesde.Value.Date, dtpHasta.Value.Date)
                Cursor = Cursors.Default
                AbrirArchivo(dialogo.FileName, "Reportes")
            Catch ex As Exception
                Cursor = Cursors.Default
                Util.Advertir("No se pudo guardar el archivo." & vbCrLf & BD.MensajeError(ex, "Si el archivo está abierto, ciérrelo e intente de nuevo."), "Reportes")
            End Try
        End Using
    End Sub

    ''' <summary>Las ventas de la lista (como se ven, hasta 5,000) en un PDF para imprimir.</summary>
    Private Sub ExportarVentasPdf(sender As Object, e As EventArgs)
        Dim t As DataTable = TryCast(dgvVentas.DataSource, DataTable)
        If t Is Nothing OrElse t.Rows.Count = 0 Then
            Util.Advertir("No hay ventas para exportar en esas fechas.", "Reporte de ventas")
            Return
        End If
        Using dialogo As New SaveFileDialog()
            dialogo.Filter = "PDF (*.pdf)|*.pdf"
            SugerirPdf(dialogo, "Reportes", "Ventas")
            If Ui.MostrarModal(dialogo, Me) <> System.Windows.Forms.DialogResult.OK Then Return
            Try
                Cursor = Cursors.WaitCursor
                Dim completadas As Decimal = t.Rows.Cast(Of DataRow)().Where(Function(f) Convert.ToString(f("Estado")) = "Completada").Sum(Function(f) Convert.ToDecimal(f("Total")))
                Pdf.Guardar(dialogo.FileName, "Ventas", "Del " & dtpDesde.Value.ToString("dd/MM/yyyy") & " al " & dtpHasta.Value.ToString("dd/MM/yyyy") &
                            " · completadas: " & ImpresorTicket.Dinero(completadas),
                            New List(Of KeyValuePair(Of String, DataTable)) From {New KeyValuePair(Of String, DataTable)("Ventas", t)})
                Cursor = Cursors.Default
                AbrirArchivo(dialogo.FileName, "Reporte de ventas")
            Catch ex As Exception
                Cursor = Cursors.Default
                Util.Advertir("No se pudo guardar el archivo." & vbCrLf & BD.MensajeError(ex, "Si el archivo está abierto, ciérrelo e intente de nuevo."), "Historial de ventas")
            End Try
        End Using
    End Sub

    ''' <summary>Avisa que se guardó y ofrece abrirlo.</summary>
    Private Sub AbrirArchivo(ruta As String, titulo As String)
        If Ui.Mensaje(Me, "Archivo guardado:" & vbCrLf & ruta & vbCrLf & vbCrLf & "¿Abrirlo ahora?", titulo, MessageBoxButtons.YesNo, MessageBoxIcon.Information) = System.Windows.Forms.DialogResult.Yes Then
            Try
                Process.Start(New ProcessStartInfo(ruta) With {.UseShellExecute = True})
            Catch ex As Exception
                Util.Advertir("No se pudo abrir: " & ex.Message, titulo)
            End Try
        End If
    End Sub

    ''' <summary>Ventas que se ven en la lista a la vez (las más recientes del período).</summary>
    Private Const FilasHistorial As Integer = 5000

    Private Const ConsultaVentas As String =
        "SELECT v.id AS 'Ticket', IFNULL(f.numero, '') AS 'Factura', v.fecha AS 'Fecha', v.cliente_nombre AS 'Cliente', v.cajero AS 'Cajero', " &
        "v.metodo_pago AS 'Pago', v.subtotal AS 'Subtotal', v.descuento AS 'Descuento', v.impuesto AS 'Impuesto', v.total AS 'Total', v.estado AS 'Estado' " &
        "FROM ventas v LEFT JOIN fiscal_documentos f ON f.venta_id = v.id AND f.tipo_documento = '01' AND f.devolucion_id = 0 " &
        "WHERE v.fecha >= @desde AND v.fecha < @hasta ORDER BY v.id DESC"

    Private Sub ExportarVentas(sender As Object, e As EventArgs)
        Dim t As DataTable = TryCast(dgvVentas.DataSource, DataTable)
        If t Is Nothing OrElse t.Rows.Count = 0 Then
            Util.Advertir("No hay ventas para exportar en esas fechas.", "Reporte de ventas")
            Return
        End If
        Using dialogo As New SaveFileDialog()
            dialogo.Filter = "Archivo para Excel (*.csv)|*.csv"
            dialogo.FileName = "ventas_" & dtpDesde.Value.ToString("yyyyMMdd") & "_" & dtpHasta.Value.ToString("yyyyMMdd") & ".csv"
            If Ui.MostrarModal(dialogo, Me) <> System.Windows.Forms.DialogResult.OK Then Return
            Try
                ' Todas las ventas del período, leídas y escritas de a poco (no solo las de la lista).
                Cursor = Cursors.WaitCursor
                Util.GuardarCsvConsulta(ConsultaVentas, dialogo.FileName, "@desde", dtpDesde.Value.Date, "@hasta", dtpHasta.Value.Date.AddDays(1))
                Util.Informar("Archivo guardado:" & vbCrLf & dialogo.FileName, "Reporte de ventas")
            Catch ex As Exception
                Util.Advertir("No se pudo guardar el archivo." & vbCrLf & BD.MensajeError(ex, "Si el archivo está abierto en Excel, ciérrelo e intente de nuevo."), "Historial de ventas")
            Finally
                Cursor = Cursors.Default
            End Try
        End Using
    End Sub

    ''' <summary>Propone Documentos\Sistema de Venta\<tipo>\<año>-<mes>\<nombre> del dd-mm-aaaa al dd-mm-aaaa.pdf (sin pisar ninguno).</summary>
    Private Sub SugerirPdf(dialogo As SaveFileDialog, tipo As String, nombre As String)
        Dim ruta As String = Documentos.RutaReporte(tipo, nombre & " del " & dtpDesde.Value.ToString("dd-MM-yyyy") & " al " & dtpHasta.Value.ToString("dd-MM-yyyy"))
        dialogo.InitialDirectory = IO.Path.GetDirectoryName(ruta)
        dialogo.FileName = IO.Path.GetFileName(ruta)
    End Sub

End Class
