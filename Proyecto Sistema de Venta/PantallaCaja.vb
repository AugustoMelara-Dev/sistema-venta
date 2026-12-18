''' <summary>
''' Caja: abrir el turno con un fondo inicial, registrar entradas y salidas de efectivo,
''' ver cuánto debería haber en el cajón y cerrar el turno contando el dinero (arqueo).
''' </summary>
Public Class PantallaCaja
    Inherits Form

    Private ReadOnly _estado As Label
    Private ReadOnly _filas As New TableLayoutPanel()
    Private ReadOnly _esperado As Label
    Private ReadOnly _btnAbrir As Button
    Private ReadOnly _btnEntrada As Button
    Private ReadOnly _btnSalida As Button
    Private ReadOnly _btnCorteX As Button
    Private ReadOnly _btnCerrar As Button
    Private ReadOnly _gMovs As DataGridView
    Private ReadOnly _gTurnos As DataGridView
    Private ReadOnly _btnReimprimir As Button
    Private _turno As Integer = 0

    Public Sub New()
        Ui.IniciarPantalla(Me)
        Text = "Caja"

        Dim titulo As Label = Ui.Titulo("Caja")
        _estado = Ui.Etiqueta("", True, 9.5F)
        _estado.Dock = DockStyle.Top
        _estado.Height = 22

        ' ---- Columna izquierda: resumen y acciones
        Dim izquierda As Panel = Ui.Tarjeta()
        izquierda.Dock = DockStyle.Left
        izquierda.Width = 340
        izquierda.Padding = New Padding(20, 16, 20, 16)

        Dim lblResumen As Label = Ui.Etiqueta("Resumen del turno", False, 10.5F, True)
        lblResumen.Dock = DockStyle.Top : lblResumen.Height = 30

        _filas.Dock = DockStyle.Top
        _filas.ColumnCount = 2
        _filas.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 58.0F))
        _filas.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 42.0F))
        _filas.Height = 7 * 28
        _filas.BackColor = Color.Transparent

        Dim linea As New Panel()
        linea.Dock = DockStyle.Top : linea.Height = 1 : linea.BackColor = Tema.Borde
        Dim lblEsp As Label = Ui.Etiqueta("EFECTIVO ESPERADO EN CAJA", True, 8.5F, True)
        lblEsp.Dock = DockStyle.Top : lblEsp.Height = 30 : lblEsp.TextAlign = ContentAlignment.BottomLeft
        _esperado = Ui.Etiqueta("—", False, 24.0F, True)
        _esperado.Dock = DockStyle.Top : _esperado.Height = 50

        _btnAbrir = BotonAncho("Abrir caja", Ui.EstiloBoton.Exito, Tema.IcoCandado, 48)
        _btnEntrada = BotonAncho("Registrar entrada de efectivo", Ui.EstiloBoton.Secundario, Tema.IcoAgregar)
        _btnSalida = BotonAncho("Registrar salida de efectivo", Ui.EstiloBoton.Secundario, Tema.IcoQuitar)
        _btnCorteX = BotonAncho("Corte parcial (sin cerrar)", Ui.EstiloBoton.Secundario, Tema.IcoImprimir)
        _btnCerrar = BotonAncho("Cerrar caja y contar dinero", Ui.EstiloBoton.Primario, Tema.IcoCandado, 44)
        AddHandler _btnAbrir.Click, AddressOf AbrirCaja
        AddHandler _btnEntrada.Click, Sub(s As Object, e As EventArgs) RegistrarMovimiento("Entrada")
        AddHandler _btnSalida.Click, Sub(s As Object, e As EventArgs) RegistrarMovimiento("Salida")
        AddHandler _btnCorteX.Click, Sub(s As Object, e As EventArgs) ImprimirCorte(Caja.Resumen(_turno))
        AddHandler _btnCerrar.Click, AddressOf CerrarCaja

        ' Se agregan de abajo hacia arriba porque todos van acoplados arriba.
        For Each c As Control In New Control() {_btnCerrar, Ui.Espacio(8), _btnCorteX, Ui.Espacio(8), _btnSalida, Ui.Espacio(8), _btnEntrada,
                                                 _btnAbrir, Ui.Espacio(16), _esperado, lblEsp, Ui.Espacio(8), linea, Ui.Espacio(8), _filas, lblResumen}
            izquierda.Controls.Add(c)
        Next

        ' ---- Columna derecha: movimientos del turno y turnos anteriores
        Dim derecha As New TableLayoutPanel()
        derecha.Dock = DockStyle.Fill
        derecha.ColumnCount = 1
        derecha.RowCount = 2
        derecha.RowStyles.Add(New RowStyle(SizeType.Percent, 58.0F))
        derecha.RowStyles.Add(New RowStyle(SizeType.Percent, 42.0F))

        _gMovs = Ui.Grilla()
        _gTurnos = Ui.Grilla()
        Tema.MensajeVacia(_gMovs, "Todavía no hay movimientos en este turno.")
        Tema.MensajeVacia(_gTurnos, "Todavía no hay turnos cerrados.")
        AddHandler _gMovs.DataBindingComplete, AddressOf PintarMovimientos
        AddHandler _gTurnos.DataBindingComplete, AddressOf PintarTurnos
        _btnReimprimir = Ui.Boton("Reimprimir corte", Ui.EstiloBoton.Secundario, Tema.IcoImprimir, 160)
        AddHandler _btnReimprimir.Click, AddressOf ReimprimirTurno
        AddHandler _gTurnos.CellDoubleClick, Sub(s As Object, e As DataGridViewCellEventArgs) ReimprimirTurno(s, e)

        derecha.Controls.Add(Bloque("Movimientos del turno actual", _gMovs, Nothing), 0, 0)
        derecha.Controls.Add(Bloque("Turnos anteriores", _gTurnos, _btnReimprimir), 0, 1)

        Dim cuerpo As New Panel()
        cuerpo.Dock = DockStyle.Fill
        cuerpo.Controls.Add(derecha)
        cuerpo.Controls.Add(Ui.Espacio(16, DockStyle.Left))
        cuerpo.Controls.Add(izquierda)

        Controls.Add(cuerpo)
        Controls.Add(Ui.Espacio(10))
        Controls.Add(_estado)
        Controls.Add(titulo)
        Ui.TerminarPantalla(Me)
    End Sub

    Private Shared Function BotonAncho(texto As String, estilo As Ui.EstiloBoton, icono As Integer, Optional alto As Integer = 38) As Button
        Dim b As Button = Ui.Boton(texto, estilo, icono)
        b.Dock = DockStyle.Top
        b.Height = alto
        Return b
    End Function

    Private Function Bloque(titulo As String, contenido As Control, accion As Button) As Control
        Dim t As Panel = Ui.Tarjeta()
        t.Dock = DockStyle.Fill
        t.Margin = New Padding(0, 0, 0, 12)
        Dim cabeza As New Panel()
        cabeza.Dock = DockStyle.Top : cabeza.Height = 38
        Dim l As Label = Ui.Etiqueta(titulo, False, 10.5F, True)
        l.Dock = DockStyle.Fill
        cabeza.Controls.Add(l)
        If accion IsNot Nothing Then
            accion.Dock = DockStyle.Right
            cabeza.Controls.Add(accion)
        End If
        t.Controls.Add(contenido)
        t.Controls.Add(Ui.Espacio(6))
        t.Controls.Add(cabeza)
        Return t
    End Function

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        Cargar()
    End Sub

    ' ------------------------------------------------------------------ Datos

    Private Sub PonerFilas(datos As List(Of KeyValuePair(Of String, String)))
        _filas.SuspendLayout()
        _filas.Controls.Clear()
        _filas.RowStyles.Clear()
        _filas.RowCount = datos.Count
        Dim altoFila As Integer = CInt(28 * DeviceDpi / 96.0)
        For i As Integer = 0 To datos.Count - 1
            _filas.RowStyles.Add(New RowStyle(SizeType.Absolute, altoFila))
            Dim a As Label = Ui.Etiqueta(datos(i).Key, True, 9.5F)
            a.Dock = DockStyle.Fill
            Dim b As Label = Ui.Etiqueta(datos(i).Value, False, 9.5F, True)
            b.Dock = DockStyle.Fill
            b.TextAlign = ContentAlignment.MiddleRight
            _filas.Controls.Add(a, 0, i)
            _filas.Controls.Add(b, 1, i)
        Next
        _filas.Height = altoFila * Math.Max(datos.Count, 1)
        _filas.ResumeLayout()
    End Sub

    Private Sub Cargar()
        Try
            _turno = Caja.TurnoAbiertoId()
            Dim abierta As Boolean = (_turno > 0)
            _btnAbrir.Visible = Not abierta
            _btnEntrada.Visible = abierta
            _btnSalida.Visible = abierta
            _btnCorteX.Visible = abierta
            _btnCerrar.Visible = abierta

            Dim datos As New List(Of KeyValuePair(Of String, String))()
            Dim d = Function(v As Decimal) ImpresorTicket.Dinero(v)
            ' Arqueo ciego: un empleado no ve cuánto efectivo debería haber, así cuenta lo que hay
            ' de verdad y no lo que espera encontrar. El administrador lo ve todo.
            Dim ciego As Boolean = Not Seguridad.Puede(Permiso.VerEsperado)
            If abierta AndAlso ciego Then
                Dim r As ResumenTurno = Caja.Resumen(_turno)
                _estado.Text = "Turno N° " & r.Id.ToString("0000") & " abierto el " & r.Abierto.ToString("dd/MM/yyyy 'a las' HH:mm") & " por " & r.UsuarioApertura
                _estado.ForeColor = Tema.Exito
                datos.Add(New KeyValuePair(Of String, String)("Fondo inicial", d(r.MontoInicial)))
                datos.Add(New KeyValuePair(Of String, String)("Ventas", r.Ventas.ToString() & If(r.Anuladas > 0, "  (" & r.Anuladas.ToString() & If(r.Anuladas = 1, " anulada)", " anuladas)"), "")))
                datos.Add(New KeyValuePair(Of String, String)("Efectivo esperado", "Lo ve el administrador"))
                _esperado.Text = "—"
                _esperado.ForeColor = Tema.Tenue
                _gMovs.DataSource = BD.Consultar(
                    "SELECT fecha AS 'Hora', tipo AS 'Tipo', concepto AS 'Concepto', IF(tipo = 'Salida', -monto, monto) AS 'Monto', usuario AS 'Usuario' " &
                    "FROM movimientos_caja WHERE turno_id = @t ORDER BY 1 DESC", "@t", _turno)
                _gMovs.Columns("Hora").DefaultCellStyle.Format = "HH:mm"
                _gMovs.Columns("Concepto").FillWeight = 200
                Ui.ColumnasDinero(_gMovs, "Monto")
            ElseIf abierta Then
                Dim r As ResumenTurno = Caja.Resumen(_turno)
                _estado.Text = "Turno N° " & r.Id.ToString("0000") & " abierto el " & r.Abierto.ToString("dd/MM/yyyy 'a las' HH:mm") & " por " & r.UsuarioApertura
                _estado.ForeColor = Tema.Exito
                datos.Add(New KeyValuePair(Of String, String)("Fondo inicial", d(r.MontoInicial)))
                datos.Add(New KeyValuePair(Of String, String)("Ventas en efectivo", d(r.VentasEfectivo)))
                datos.Add(New KeyValuePair(Of String, String)("Ventas con tarjeta", d(r.VentasTarjeta)))
                datos.Add(New KeyValuePair(Of String, String)("Ventas por transferencia", d(r.VentasTransferencia)))
                If r.VentasCredito <> 0D Then datos.Add(New KeyValuePair(Of String, String)("Ventas al crédito", d(r.VentasCredito)))
                If r.VentasApartado <> 0D Then datos.Add(New KeyValuePair(Of String, String)("Apartados entregados", d(r.VentasApartado)))
                datos.Add(New KeyValuePair(Of String, String)("Entradas de efectivo", d(r.Entradas)))
                datos.Add(New KeyValuePair(Of String, String)("Salidas de efectivo", If(r.Salidas > 0, "-", "") & d(r.Salidas)))
                datos.Add(New KeyValuePair(Of String, String)("Ventas", r.Ventas.ToString() & If(r.Anuladas > 0, "  (" & r.Anuladas.ToString() & If(r.Anuladas = 1, " anulada)", " anuladas)"), "")))
                _esperado.Text = d(r.Esperado)
                _esperado.ForeColor = Tema.Texto

                _gMovs.DataSource = BD.Consultar(
                    "SELECT fecha AS 'Hora', 'Venta' AS 'Tipo', CONCAT('Ticket ', LPAD(id, 6, '0'), IF(estado = 'Anulada', ' (anulada)', '')) AS 'Concepto', " &
                    "metodo_pago AS 'Pago', total AS 'Monto', cajero AS 'Usuario' FROM ventas WHERE turno_id = @t " &
                    "UNION ALL SELECT fecha, tipo, concepto, 'Efectivo', IF(tipo = 'Salida', -monto, monto), usuario FROM movimientos_caja WHERE turno_id = @t " &
                    "ORDER BY 1 DESC", "@t", _turno)
                _gMovs.Columns("Hora").DefaultCellStyle.Format = "HH:mm"
                _gMovs.Columns("Hora").FillWeight = 50
                _gMovs.Columns("Concepto").FillWeight = 200
                Ui.ColumnasDinero(_gMovs, "Monto")
            Else
                _estado.Text = "La caja está cerrada. Ábrala con el dinero que hay en el cajón para empezar a vender."
                _estado.ForeColor = Tema.Tenue
                datos.Add(New KeyValuePair(Of String, String)("Estado", "Cerrada"))
                _esperado.Text = "—"
                _esperado.ForeColor = Tema.Tenue
                _gMovs.DataSource = Nothing
            End If
            PonerFilas(datos)

            Dim turnos As DataTable = BD.Consultar(
                "SELECT id AS 'Turno', abierto AS 'Apertura', cerrado AS 'Cierre', usuario_apertura AS 'Abrió', monto_inicial AS 'Fondo', " &
                "efectivo_esperado AS 'Esperado', efectivo_contado AS 'Contado', diferencia AS 'Diferencia' " &
                "FROM turnos_caja WHERE cerrado IS NOT NULL ORDER BY id DESC LIMIT 100")
            Tema.CargarGrilla(_gTurnos, turnos, Sub()
                                                    _gTurnos.Columns("Apertura").DefaultCellStyle.Format = "dd/MM/yy HH:mm"
                                                    _gTurnos.Columns("Cierre").DefaultCellStyle.Format = "dd/MM/yy HH:mm"
                                                    _gTurnos.Columns("Turno").FillWeight = 50
                                                    Ui.ColumnasDinero(_gTurnos, "Fondo", "Esperado", "Contado", "Diferencia")
                                                    _gTurnos.Columns("Esperado").Visible = Not ciego
                                                    _gTurnos.Columns("Diferencia").Visible = Not ciego
                                                End Sub)
            _btnReimprimir.Enabled = _gTurnos.Rows.Count > 0
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Caja")
        End Try
    End Sub

    Private Sub PintarTurnos(sender As Object, e As DataGridViewBindingCompleteEventArgs)
        For Each fila As DataGridViewRow In _gTurnos.Rows
            Dim dif As Object = fila.Cells("Diferencia").Value
            If dif IsNot Nothing AndAlso dif IsNot DBNull.Value AndAlso Convert.ToDecimal(dif) <> 0 Then
                fila.Cells("Diferencia").Style.ForeColor = If(Convert.ToDecimal(dif) < 0, Tema.Peligro, Tema.Exito)
            End If
        Next
    End Sub

    Private Sub PintarMovimientos(sender As Object, e As DataGridViewBindingCompleteEventArgs)
        For Each fila As DataGridViewRow In _gMovs.Rows
            Dim concepto As String = Convert.ToString(fila.Cells("Concepto").Value)
            If concepto.EndsWith("(anulada)") Then
                fila.DefaultCellStyle.ForeColor = Tema.Tenue
                fila.DefaultCellStyle.Font = New Font(_gMovs.Font, FontStyle.Strikeout)
            ElseIf Convert.ToDecimal(fila.Cells("Monto").Value) < 0 Then
                fila.Cells("Monto").Style.ForeColor = Tema.Peligro
            End If
        Next
    End Sub

    ' ------------------------------------------------------------------ Acciones

    Private Sub AbrirCaja(sender As Object, e As EventArgs)
        Dim nada As String = ""
        Dim sugerido As Decimal = 0D
        Try
            sugerido = Caja.FondoSugerido()
        Catch ex As Exception
            BD.Registrar(ex)
        End Try
        Dim monto As Decimal? = Ui.PedirMonto(Me, "Abrir " & Caja.NombreCajaActual,
            "¿Con cuánto efectivo empieza la caja (fondo de cambio)?" &
            If(sugerido > 0, " El cierre anterior dejó " & ImpresorTicket.Dinero(sugerido) & ".", ""),
            nada, False, sugerido.ToString("0.##", Globalization.CultureInfo.CurrentCulture))
        If Not monto.HasValue Then Return
        Try
            Caja.Abrir(monto.Value)
            Cargar()
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Abrir caja")
        End Try
    End Sub

    Private Sub RegistrarMovimiento(tipo As String)
        Dim concepto As String = ""
        Dim pregunta As String = If(tipo = "Entrada", "¿Cuánto efectivo entra a la caja?", "¿Cuánto efectivo sale de la caja?")
        Dim monto As Decimal? = Ui.PedirMonto(Me, If(tipo = "Entrada", "Entrada de efectivo", "Salida de efectivo"), pregunta, concepto, True, "",
                                              If(tipo = "Entrada", "Motivo (ej. cambio extra)", "Motivo (ej. pago a proveedor, retiro)"))
        If Not monto.HasValue Then Return
        If monto.Value <= 0 Then
            Util.Advertir("El monto debe ser mayor que cero.", "Caja")
            Return
        End If
        If concepto = "" AndAlso tipo = Caja.Salida Then
            Util.Advertir("Escriba para qué es la salida de efectivo (por ejemplo, pago a proveedor).", "Caja")
            Return
        End If
        If concepto = "" Then concepto = "Entrada de efectivo"
        Try
            Dim autorizacion As Autorizacion = Nothing
            If tipo = Caja.Salida Then
                If Seguridad.PuedeSinAutorizacion(Seguridad.AccionSalidaEfectivo) Then
                    Dim r As ResumenTurno = Caja.Resumen(_turno)
                    If monto.Value > r.Esperado AndAlso
                       Not Util.Confirmar("La salida (" & ImpresorTicket.Dinero(monto.Value) & ") es mayor que el efectivo esperado en caja (" &
                                          ImpresorTicket.Dinero(r.Esperado) & "). ¿Registrarla de todos modos?", "Caja", "Registrar salida") Then Return
                Else
                    Dim cancelado As Boolean
                    autorizacion = Ui.PedirAutorizacion(Me, Seguridad.AccionSalidaEfectivo,
                                                        "Salida de " & ImpresorTicket.Dinero(monto.Value) & ": " & concepto, cancelado)
                    If cancelado Then Return
                End If
            End If
            Caja.Movimiento(tipo, monto.Value, concepto, autorizacion)
            Cargar()
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Caja")
        End Try
    End Sub

    Private Sub CerrarCaja(sender As Object, e As EventArgs)
        Dim r As ResumenTurno
        Try
            r = Caja.Resumen(_turno)
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Cerrar caja")
            Return
        End Try
        Dim ciego As Boolean = Not Seguridad.Puede(Permiso.VerEsperado)
        Dim conteo As Ui.ConteoEfectivo = Ui.ContarEfectivo(Me,
            "Escriba cuántos billetes y monedas hay de cada valor." &
            If(ciego, " El sistema compara su conteo con lo esperado al cerrar.",
                      " Debería haber " & ImpresorTicket.Dinero(r.Esperado) & "."),
            r.MontoInicial)
        If conteo Is Nothing Then Return
        Dim contado As Decimal? = conteo.Contado
        Dim nota As String = conteo.Nota

        If ciego Then
            If Not Util.Confirmar("Contó " & ImpresorTicket.Dinero(contado.Value) & " en efectivo. Después de cerrar no se puede cambiar." &
                                  vbCrLf & vbCrLf & "¿Cerrar el turno ahora?", "Cerrar caja", "Cerrar caja") Then Return
        Else
            Dim dif As Decimal = contado.Value - r.Esperado
            Dim texto As String = If(dif = 0, "La caja cuadra exactamente.",
                                     If(dif > 0, "Hay un SOBRANTE de ", "Hay un FALTANTE de ") & ImpresorTicket.Dinero(Math.Abs(dif)) & ".")
            If Not Util.Confirmar(texto & vbCrLf & vbCrLf & "¿Cerrar el turno ahora?", "Cerrar caja", "Cerrar caja") Then Return
        End If
        Try
            Dim final As ResumenTurno = Caja.Cerrar(contado.Value, nota, If(ciego, CType(Nothing, Decimal?), r.Esperado),
                                                    conteo.Fondo, conteo.Conteo)
            ' Copia de seguridad al cerrar el día, en segundo plano (si falla, queda en el registro).
            Task.Run(Sub()
                         Try
                             Respaldo.CrearEnCarpeta("cierre-caja")
                         Catch ex As Exception
                             BD.Registrar(ex)
                         End Try
                     End Sub)
            Cargar()
            ImprimirCorte(final)
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Cerrar caja")
        End Try
    End Sub

    Private Sub ReimprimirTurno(sender As Object, e As EventArgs)
        If _gTurnos.CurrentRow Is Nothing Then Return
        Try
            ImprimirCorte(Caja.Resumen(Convert.ToInt32(_gTurnos.CurrentRow.Cells("Turno").Value)))
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Caja")
        End Try
    End Sub

    ''' <summary>Imprime el corte en la ticketera; si no hay impresora, lo muestra en pantalla.</summary>
    Private Sub ImprimirCorte(r As ResumenTurno)
        If r Is Nothing Then Return
        Dim renglones As List(Of RenglonTicket) = Caja.ComponerCorte(r)
        If ImpresorTicket.HayImpresora Then
            Try
                ImpresorTicket.Imprimir(renglones)
                Return
            Catch ex As Exception
                Util.Advertir("No se pudo imprimir el corte. " & BD.MensajeError(ex, "Revise que la impresora esté encendida, conectada y con papel.") & vbCrLf & "Se mostrará en pantalla.", "Caja")
            End Try
        End If
        ImpresorTicket.VistaPrevia(Me, renglones)
    End Sub

End Class
