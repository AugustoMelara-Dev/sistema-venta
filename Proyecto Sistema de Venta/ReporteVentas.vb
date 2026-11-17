Imports System.IO
Imports System.Text

''' <summary>Ventas guardadas entre dos fechas, con su detalle, reimpresión del ticket y exportación.</summary>
Public Class ReporteVentas

    Private btnAnular As Button

    Private Sub ReporteVentas_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Util.PrepararGrilla(dgvVentas)
        Util.PrepararGrilla(dgvDetalle)
        Tema.MensajeVacia(dgvVentas, "No hay ventas en esas fechas.")
        Tema.MensajeVacia(dgvDetalle, "Elija una venta para ver sus productos.")
        label8.Text = "Historial de ventas"

        ' Botón para anular (solo administradores), debajo de Exportar.
        btnAnular = Ui.Boton("Anular venta seleccionada", Ui.EstiloBoton.Peligro, Tema.IcoAnular, 296)
        btnAnular.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        btnAnular.SetBounds(btnExportar.Left, btnExportar.Bottom + (btnVista.Top - btnReimprimir.Bottom), btnExportar.Width, btnExportar.Height)
        btnAnular.Visible = Seguridad.EsAdministrador
        AddHandler btnAnular.Click, AddressOf AnularVenta
        Controls.Add(btnAnular)
        btnAnular.BringToFront()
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
            Dim t As DataTable = BD.Consultar(
                "SELECT id AS 'Ticket', fecha AS 'Fecha', cliente_nombre AS 'Cliente', cajero AS 'Cajero', metodo_pago AS 'Pago', " &
                "subtotal AS 'Subtotal', descuento AS 'Descuento', impuesto AS 'Impuesto', total AS 'Total', estado AS 'Estado' " &
                "FROM ventas WHERE fecha >= @desde AND fecha < @hasta ORDER BY id DESC",
                "@desde", dtpDesde.Value.Date, "@hasta", dtpHasta.Value.Date.AddDays(1))
            dgvVentas.DataSource = t
            For Each columna As String In New String() {"Subtotal", "Descuento", "Impuesto", "Total"}
                dgvVentas.Columns(columna).DefaultCellStyle.Format = "N2"
                dgvVentas.Columns(columna).DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
            Next
            dgvVentas.Columns("Fecha").DefaultCellStyle.Format = "dd/MM/yyyy HH:mm"

            dgvVentas.Columns("Ticket").FillWeight = 50
            dgvVentas.Columns("Cliente").FillWeight = 140

            Dim total As Decimal = 0D
            Dim validas As Integer = 0
            Dim anuladas As Integer = 0
            Dim porMetodo As New Dictionary(Of String, Decimal)(StringComparer.OrdinalIgnoreCase)
            For Each fila As DataRow In t.Rows
                If String.Equals(Convert.ToString(fila("Estado")), "Anulada", StringComparison.OrdinalIgnoreCase) Then
                    anuladas += 1
                    Continue For
                End If
                validas += 1
                Dim monto As Decimal = Convert.ToDecimal(fila("Total"))
                total += monto
                Dim m As String = Convert.ToString(fila("Pago"))
                Dim previo As Decimal = 0D
                porMetodo.TryGetValue(m, previo)
                porMetodo(m) = previo + monto
            Next
            Dim partes As New List(Of String)()
            For Each m As String In Ventas.MetodosPago
                Dim v As Decimal = 0D
                porMetodo.TryGetValue(m, v)
                If v <> 0 Then partes.Add(m & " " & ImpresorTicket.Dinero(v))
            Next
            lblResumen.Text = validas.ToString() & If(validas = 1, " venta", " ventas") &
                              If(anuladas > 0, " (" & anuladas.ToString() & If(anuladas = 1, " anulada)", " anuladas)"), "") & "  ·  Total: " & ImpresorTicket.Dinero(total) &
                              vbCrLf & String.Join("  ·  ", partes)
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
        If Not Seguridad.EsAdministrador Then Return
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
        Dim motivo As String = InputBox("Motivo de la anulación (opcional):", "Anular venta")
        Try
            Ventas.Anular(numero, motivo.Trim())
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
                "SELECT producto_codigo AS 'Código', descripcion AS 'Producto', cantidad AS 'Cantidad', " &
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

    Private Shared Function CampoCsv(valor As Object) As String
        Dim texto As String
        If valor Is Nothing OrElse valor Is DBNull.Value Then
            texto = ""
        ElseIf TypeOf valor Is DateTime Then
            texto = DirectCast(valor, DateTime).ToString("dd/MM/yyyy HH:mm")
        Else
            texto = Convert.ToString(valor)
        End If
        If texto.IndexOfAny(New Char() {";"c, """"c, ChrW(10), ChrW(13)}) >= 0 Then
            texto = """" & texto.Replace("""", """""") & """"
        End If
        Return texto
    End Function

    Private Sub btnExportar_Click(sender As Object, e As EventArgs) Handles btnExportar.Click
        Dim t As DataTable = TryCast(dgvVentas.DataSource, DataTable)
        If t Is Nothing OrElse t.Rows.Count = 0 Then
            Util.Advertir("No hay ventas para exportar en esas fechas.", "Reporte de ventas")
            Return
        End If
        Using dialogo As New SaveFileDialog()
            dialogo.Filter = "Archivo para Excel (*.csv)|*.csv"
            dialogo.FileName = "ventas_" & dtpDesde.Value.ToString("yyyyMMdd") & "_" & dtpHasta.Value.ToString("yyyyMMdd") & ".csv"
            If dialogo.ShowDialog(Me) <> System.Windows.Forms.DialogResult.OK Then Return
            Try
                Dim sb As New StringBuilder()
                Dim nombres As New List(Of String)
                For Each c As DataColumn In t.Columns
                    nombres.Add(CampoCsv(c.ColumnName))
                Next
                sb.AppendLine(String.Join(";", nombres))
                For Each fila As DataRow In t.Rows
                    Dim campos As New List(Of String)
                    For Each c As DataColumn In t.Columns
                        campos.Add(CampoCsv(fila(c)))
                    Next
                    sb.AppendLine(String.Join(";", campos))
                Next
                ' UTF-8 con marca para que Excel muestre bien los acentos.
                File.WriteAllText(dialogo.FileName, sb.ToString(), New UTF8Encoding(True))
                Util.Informar("Archivo guardado:" & vbCrLf & dialogo.FileName, "Reporte de ventas")
            Catch ex As Exception
                Util.Advertir("No se pudo guardar el archivo." & vbCrLf & BD.MensajeError(ex, "Si el archivo está abierto en Excel, ciérrelo e intente de nuevo."), "Historial de ventas")
            End Try
        End Using
    End Sub

End Class
