''' <summary>Ventana principal: menú a la izquierda y la pantalla elegida a la derecha.</summary>
Public Class VentanaPrincipal

    Private _actual As Form = Nothing
    Private _cerrandoSesion As Boolean = False
    Private _botones() As Button
    Private _iconos() As Integer
    Private ReadOnly btnInicio As New Button()
    Private ReadOnly btnCaja As New Button()
    Private ReadOnly btnCopias As New Button()
    Private ReadOnly btnFiscal As New Button()
    Private ReadOnly btnCompras As New Button()
    Private ReadOnly btnMesas As New Button()
    ''' <summary>Restaurante encendido en Configuración (se lee al entrar).</summary>
    Private _restaurante As Boolean

    Private Sub VentanaPrincipal_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Me.Text = AppConfig.NegocioNombre & " - Sistema de Venta"
        lblMarca.Text = AppConfig.NegocioNombre
        lblUsuario.Text = Seguridad.UsuarioActual
        lblRol.Text = Roles.Mostrar(Seguridad.TipoActual)
        lblMarca.Cursor = Cursors.Hand
        _tipMenu.SetToolTip(lblMarca, "Acerca del sistema (F1)")
        AddHandler lblMarca.Click, Sub(s As Object, ev As EventArgs) AcercaDe.Mostrar(Me)

        PrepararBotonMenu(btnInicio, "Inicio")
        PrepararBotonMenu(btnCaja, "Caja")
        PrepararBotonMenu(btnCopias, "Copias de seguridad")
        PrepararBotonMenu(btnFiscal, "Facturación")
        PrepararBotonMenu(btnCompras, "Compras")
        PrepararBotonMenu(btnMesas, "Mesas")
        AddHandler btnMesas.Click, Sub(s As Object, ev As EventArgs) AbrirMesas()
        Try
            _restaurante = Comandas.Activo()
        Catch ex As Exception
            BD.Registrar(ex)
        End Try
        AddHandler btnCompras.Click, Sub(s As Object, ev As EventArgs)
                                         If Seguridad.Puede(Permiso.Compras) Then Abrir(btnCompras, New PantallaCompras())
                                     End Sub
        AddHandler btnInicio.Click, Sub(s As Object, ev As EventArgs) Abrir(btnInicio, New PantallaInicio())
        AddHandler btnCaja.Click, Sub(s As Object, ev As EventArgs) Abrir(btnCaja, New PantallaCaja())
        AddHandler btnCopias.Click, Sub(s As Object, ev As EventArgs)
                                        If Seguridad.EsAdministrador Then Abrir(btnCopias, New PantallaRespaldos())
                                    End Sub
        AddHandler btnFiscal.Click, Sub(s As Object, ev As EventArgs)
                                        If Seguridad.Puede(Permiso.Fiscal) Then Abrir(btnFiscal, New PantallaFiscal())
                                    End Sub
        btnLista.Text = "Inventario"
        btnReportes.Text = "Historial de ventas"

        _botones = New Button() {btnInicio, btnVentas, btnMesas, btnCaja, btnProductos, btnLista, btnCompras, btnClientes, btnCategorias, btnLector,
                                 btnReportes, btnUsuarios, btnFiscal, btnCopias, btnConfig}
        _iconos = New Integer() {Tema.IcoInicio, Tema.IcoVentas, Tema.IcoMesas, Tema.IcoCaja, Tema.IcoProductos, Tema.IcoLista, Tema.IcoCompras, Tema.IcoClientes,
                                 Tema.IcoCategorias, Tema.IcoCelular, Tema.IcoHistorial, Tema.IcoUsuarios, Tema.IcoReportes, Tema.IcoGuardar, Tema.IcoAjustes}

        ' Cada rol ve solo lo que puede usar.
        Dim admin As Boolean = Seguridad.EsAdministrador
        Dim vende As Boolean = Seguridad.Puede(Permiso.Vender)
        btnVentas.Visible = vende
        btnCaja.Visible = vende
        btnMesas.Visible = vende AndAlso _restaurante
        btnReportes.Visible = Seguridad.Puede(Permiso.Reportes)
        btnFiscal.Visible = Seguridad.Puede(Permiso.Fiscal)
        btnCompras.Visible = Seguridad.Puede(Permiso.Compras)
        btnUsuarios.Visible = admin
        btnCopias.Visible = admin
        btnConfig.Visible = admin
        lblAdmin.Visible = btnReportes.Visible OrElse btnFiscal.Visible OrElse admin

        ' Copia de seguridad automática una vez al día, sin hacer esperar a nadie.
        Task.Run(AddressOf Respaldo.CopiaDiariaSiToca)
        ' ¿Hay una versión nueva? (en segundo plano; sin internet no pasa nada). Solo lo ve el administrador.
        If admin Then Task.Run(AddressOf Actualizaciones.BuscarAlIniciar)
        ' La ventana entra en pantallas de 1024×768 (antes pedía 1120 de ancho).
        MinimumSize = New Size(CInt(Math.Round(1000 * DeviceDpi / 96.0)), CInt(Math.Round(700 * DeviceDpi / 96.0)))
        AcomodarMenu()

        Tema.Aplicar(Me)
        Ui.EncajarTexto(lblMarca, 9.0F)
        Tema.PonerIcono(btnCerrarSesion, Tema.IcoSalir)
        CrearBotonPlegar()
        ' En una pantalla angosta el menú empieza plegado, para dejar lugar a Ventas.
        If Screen.FromControl(Me).WorkingArea.Width < CInt(Math.Round(1280 * DeviceDpi / 96.0)) Then PlegarMenu(True)

        ' El administrador empieza en el panel de inicio; quien vende, directo en Ventas.
        If admin OrElse Not vende Then
            Abrir(btnInicio, New PantallaInicio())
        Else
            Abrir(btnVentas, New PuntoDeVenta())
        End If
    End Sub

    ''' <summary>Copia el estilo de un botón del menú hecho en el diseñador.</summary>
    Private Sub PrepararBotonMenu(b As Button, texto As String)
        b.Text = texto
        b.FlatStyle = FlatStyle.Flat
        b.UseVisualStyleBackColor = False
        b.Font = btnVentas.Font
        b.BackColor = btnVentas.BackColor
        b.ForeColor = btnVentas.ForeColor
        b.FlatAppearance.BorderSize = 0
        b.TextAlign = btnVentas.TextAlign
        b.Padding = btnVentas.Padding
        b.Size = btnVentas.Size
        b.Left = btnVentas.Left
        PanelMenu.Controls.Add(b)
    End Sub

    ''' <summary>Ordena los botones del menú de arriba hacia abajo (los tamaños ya vienen escalados por ppp).</summary>
    Private Sub AcomodarMenu()
        Dim esc As Double = btnVentas.Width / 200.0
        Dim alto As Integer = CInt(Math.Round(38 * esc))
        Dim paso As Integer = CInt(Math.Round(42 * esc))
        Dim y As Integer = lblSub.Bottom + CInt(Math.Round(20 * esc))

        ' Con la ventana en su tamaño mínimo, el menú no debe tapar al usuario ni "Cerrar sesión": si no cabe, se compacta.
        Dim minCliente As Integer = MinimumSize.Height - (Height - ClientSize.Height)
        Dim tope As Integer = Math.Min(lblUsuario.Top, btnCerrarSesion.Top) - Math.Max(0, ClientSize.Height - minCliente) - CInt(Math.Round(10 * esc))
        ' Se cuenta con los permisos (Visible es False mientras el formulario no se muestra).
        Dim visibles As Integer = _botones.Count(AddressOf EstaPermitido)
        Dim hayAdmin As Boolean = _botones.Skip(Array.IndexOf(_botones, btnReportes)).Any(AddressOf EstaPermitido)
        Dim extra As Integer = If(hayAdmin, lblAdmin.Height + CInt(Math.Round(16 * esc)), 0)
        If visibles > 0 AndAlso y + extra + visibles * paso > tope Then
            paso = Math.Max(CInt(Math.Round(30 * esc)), (tope - y - extra) \ visibles)
            alto = Math.Min(alto, paso - CInt(Math.Round(3 * esc)))
        End If

        Dim tituloPuesto As Boolean = False
        For Each b As Button In _botones
            If Not EstaPermitido(b) Then Continue For
            If Not tituloPuesto AndAlso Array.IndexOf(_botones, b) >= Array.IndexOf(_botones, btnReportes) Then
                tituloPuesto = True
                lblAdmin.Top = y + CInt(Math.Round(10 * esc))
                y = lblAdmin.Bottom + CInt(Math.Round(6 * esc))
            End If
            b.Height = alto
            b.Top = y
            y += paso
        Next
        ' El tabulador recorre el menú de arriba hacia abajo (Inicio y Caja se crean por código al final).
        For i As Integer = 0 To _botones.Length - 1
            _botones(i).TabIndex = i
        Next
        btnCerrarSesion.TabIndex = _botones.Length
    End Sub

    ''' <summary>
    ''' La pantalla que se deja se libera un momento después, cuando la nueva ya se pintó: liberar una
    ''' pantalla con tablas tarda hasta 200 ms y el cajero no tiene por qué esperarlo.
    ''' </summary>
    Private Shared Sub DesecharDespues(anterior As Form)
        anterior.Visible = False
        Dim reloj As New Timer() With {.Interval = 150}
        AddHandler reloj.Tick, Sub(s As Object, e As EventArgs)
                                   reloj.Stop()
                                   reloj.Dispose()
                                   anterior.Dispose()
                               End Sub
        reloj.Start()
    End Sub

    ''' <summary>Muestra una pantalla en el área de trabajo, libera la anterior y marca su botón en el menú.</summary>
    Private Sub Abrir(boton As Button, pantalla As Form)
        If Not PuedeDejarPantalla() Then
            pantalla.Dispose()
            Return
        End If
        If _actual IsNot Nothing Then
            PanelContenedor.Controls.Remove(_actual)
            DesecharDespues(_actual)
        End If
        _actual = pantalla
        pantalla.TopLevel = False
        pantalla.FormBorderStyle = FormBorderStyle.None
        pantalla.Dock = DockStyle.Fill
        ' Si la pantalla no cabe en el monitor aparecen barras para llegar a todo.
        pantalla.AutoScroll = True
        Tema.Aplicar(pantalla)
        PanelContenedor.Controls.Add(pantalla)
        pantalla.BringToFront()
        pantalla.Show()

        For i As Integer = 0 To _botones.Length - 1
            Dim activo As Boolean = (_botones(i) Is boton)
            Tema.MarcarElegido(_botones(i), activo, "Pantalla actual")
            If Tema.AltoContraste Then Continue For
            _botones(i).BackColor = If(activo, Tema.Acento, Tema.Lateral)
            _botones(i).ForeColor = If(activo, Color.White, Color.FromArgb(209, 213, 219))
            Tema.PonerIcono(_botones(i), _iconos(i))
        Next
        ActualizarEstado()
    End Sub

    Private _pendientes As Integer

    ''' <summary>Clic en la barra de abajo: imprime los comprobantes que quedaron pendientes.</summary>
    Private Sub lblEstado_Click(sender As Object, e As EventArgs) Handles lblEstado.Click
        If _pendientes = 0 Then Return
        Try
            Dim n As Integer = ColaImpresion.Reintentar()
            If n < _pendientes Then
                Util.Advertir("Se imprimieron " & n & " de " & _pendientes & ". Revise la impresora y vuelva a intentar.", "Impresión")
            End If
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Impresión")
        End Try
        ActualizarEstado()
    End Sub

    ' ------------------------------------------------------------------ Menú plegable y atajos

    Private _btnPlegar As Button
    Private _plegado As Boolean
    Private _anchoMenu As Integer
    Private ReadOnly _textos As New Dictionary(Of Button, String)()
    Private ReadOnly _tipMenu As New ToolTip()
    Private _relleno As Padding

    ''' <summary>Botón « / » arriba del menú para plegarlo a solo íconos (o desplegarlo).</summary>
    Private Sub CrearBotonPlegar()
        Dim esc As Double = btnVentas.Width / 200.0
        _anchoMenu = PanelMenu.Width
        _relleno = btnVentas.Padding
        _btnPlegar = New Button() With {.FlatStyle = FlatStyle.Flat, .UseVisualStyleBackColor = False, .TabStop = True,
                                        .BackColor = PanelMenu.BackColor, .ForeColor = Color.FromArgb(209, 213, 219),
                                        .Font = New Font("Segoe UI Semibold", 11.0F), .Text = "«",
                                        .AccessibleName = "Plegar el menú", .Size = New Size(CInt(28 * esc), CInt(28 * esc))}
        _btnPlegar.FlatAppearance.BorderSize = 0
        _btnPlegar.Location = New Point(_anchoMenu - _btnPlegar.Width - CInt(4 * esc), CInt(4 * esc))
        PanelMenu.Controls.Add(_btnPlegar)
        _btnPlegar.BringToFront()
        _tipMenu.SetToolTip(_btnPlegar, "Plegar o desplegar el menú")
        AddHandler _btnPlegar.Click, Sub(s As Object, e As EventArgs) PlegarMenu(Not _plegado)
        For Each b As Button In _botones.Concat({btnCerrarSesion})
            _textos(b) = b.Text
            If String.IsNullOrEmpty(b.AccessibleName) Then b.AccessibleName = b.Text
        Next
    End Sub

    ''' <summary>Pliega el menú a una columna de íconos (con el nombre en el tooltip) o lo despliega.</summary>
    Private Sub PlegarMenu(plegar As Boolean)
        If _btnPlegar Is Nothing Then Return
        _plegado = plegar
        Dim esc As Double = _anchoMenu / 220.0
        Dim angosto As Integer = CInt(Math.Round(56 * esc))
        SuspendLayout()
        PanelMenu.Width = If(plegar, angosto, _anchoMenu)
        For Each c As Control In New Control() {lblMarca, lblSub, lblAdmin, lblUsuario, lblRol}
            c.Visible = Not plegar AndAlso (c IsNot lblAdmin OrElse _botones.Skip(Array.IndexOf(_botones, btnReportes)).Any(AddressOf EstaPermitido))
        Next
        For Each par In _textos
            Dim b As Button = par.Key
            If plegar Then
                b.Text = ""
                b.Width = angosto - CInt(Math.Round(12 * esc))
                b.Left = CInt(Math.Round(6 * esc))
                b.TextAlign = ContentAlignment.MiddleCenter
                b.Padding = Padding.Empty
                _tipMenu.SetToolTip(b, par.Value)
            Else
                b.Text = par.Value
                b.Width = btnVentas.Parent.Width - 2 * CInt(Math.Round(10 * esc))
                b.Left = CInt(Math.Round(10 * esc))
                b.TextAlign = ContentAlignment.MiddleLeft
                b.Padding = _relleno
                _tipMenu.SetToolTip(b, "")
            End If
        Next
        _btnPlegar.Text = If(plegar, "»", "«")
        _btnPlegar.AccessibleName = If(plegar, "Desplegar el menú", "Plegar el menú")
        _btnPlegar.Left = If(plegar, (angosto - _btnPlegar.Width) \ 2, _anchoMenu - _btnPlegar.Width - CInt(Math.Round(4 * esc)))
        ResumeLayout(True)
    End Sub

    ''' <summary>
    ''' Ctrl+1 a Ctrl+9 abren las pantallas del menú en orden (solo las que el rol puede usar).
    ''' </summary>
    Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
        Dim tecla As Keys = keyData And Keys.KeyCode
        If keyData = Keys.F1 Then
            AcercaDe.Mostrar(Me)
            Return True
        End If
        If (keyData And Keys.Modifiers) = Keys.Control AndAlso tecla >= Keys.D1 AndAlso tecla <= Keys.D9 AndAlso _botones IsNot Nothing Then
            Dim permitidos As Button() = _botones.Where(AddressOf EstaPermitido).ToArray()
            Dim i As Integer = tecla - Keys.D1
            If i < permitidos.Length Then
                permitidos(i).PerformClick()
                Return True
            End If
        End If
        Return MyBase.ProcessCmdKey(msg, keyData)
    End Function

    ''' <summary>True si el rol de la sesión puede usar el botón del menú.</summary>
    Private Function EstaPermitido(b As Button) As Boolean
        If b Is btnVentas OrElse b Is btnCaja Then Return Seguridad.Puede(Permiso.Vender)
        If b Is btnMesas Then Return _restaurante AndAlso Seguridad.Puede(Permiso.Vender)
        If b Is btnReportes Then Return Seguridad.Puede(Permiso.Reportes)
        If b Is btnFiscal Then Return Seguridad.Puede(Permiso.Fiscal)
        If b Is btnCompras Then Return Seguridad.Puede(Permiso.Compras)
        If b Is btnUsuarios OrElse b Is btnCopias OrElse b Is btnConfig Then Return Seguridad.EsAdministrador
        Return True
    End Function

    ''' <summary>Barra inferior: solo lo que le sirve a quien vende (nada de datos técnicos).</summary>
    Private Sub ActualizarEstado()
        Dim partes As New List(Of String)()
        Try
            partes.Add(Caja.NombreCajaActual & If(Caja.TurnoAbiertoId() > 0, " abierta", " cerrada"))
        Catch
            partes.Add("Sin conexión con el servidor")
        End Try
        partes.Add(If(AppConfig.ImpresoraNombre = "", "Sin impresora de tickets", "Impresora lista"))
        If ServidorEscaner.Activo Then partes.Add("Lector con celular encendido")
        _pendientes = 0
        Try
            _pendientes = ColaImpresion.CantidadPendiente()
        Catch
        End Try
        If _pendientes > 0 Then partes.Add(_pendientes & If(_pendientes = 1, " comprobante", " comprobantes") & " sin imprimir (clic aquí para imprimir)")
        lblEstado.Text = String.Join("     ·     ", partes)
        lblEstado.Cursor = If(_pendientes > 0, Cursors.Hand, Cursors.Default)
    End Sub

    ''' <summary>
    ''' Antes de cambiar de pantalla, cerrar sesión o salir: si en Ventas hay productos sin cobrar,
    ''' pregunta antes de perderlos.
    ''' </summary>
    Private Function PuedeDejarPantalla() As Boolean
        Dim pv As PuntoDeVenta = TryCast(_actual, PuntoDeVenta)
        If pv Is Nothing OrElse Not pv.TieneVentaEnCurso Then Return True
        Return pv.ConfirmarDescartar()
    End Function

    Private Sub VentanaPrincipal_FormClosing(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing
        If e.CloseReason = CloseReason.WindowsShutDown OrElse e.CloseReason = CloseReason.TaskManagerClosing Then Return
        If Not PuedeDejarPantalla() Then
            e.Cancel = True
            _cerrandoSesion = False
        End If
    End Sub

    Private Sub VentanaPrincipal_FormClosed(sender As Object, e As FormClosedEventArgs) Handles MyBase.FormClosed
        ServidorEscaner.Detener()
        If _cerrandoSesion Then
            Dim login As New Login()
            login.Show()
        End If
    End Sub

    ' ------------------------------------------------------------------ Menú

    ''' <summary>Mesas del restaurante; "Cobrar" pasa la cuenta a Ventas.</summary>
    Private Sub AbrirMesas()
        If Not _restaurante OrElse Not Seguridad.Puede(Permiso.Vender) Then Return
        Dim pm As New PantallaMesas()
        AddHandler pm.CobrarCuenta, Sub(id As Integer)
                                        Dim pv As New PuntoDeVenta()
                                        Abrir(btnVentas, pv)
                                        If _actual Is pv Then pv.CargarComanda(id)
                                    End Sub
        Abrir(btnMesas, pm)
    End Sub

    Private Sub btnVentas_Click(sender As Object, e As EventArgs) Handles btnVentas.Click
        Abrir(btnVentas, New PuntoDeVenta())
    End Sub

    Private Sub btnProductos_Click(sender As Object, e As EventArgs) Handles btnProductos.Click
        Abrir(btnProductos, New Productos())
    End Sub

    Private Sub btnClientes_Click(sender As Object, e As EventArgs) Handles btnClientes.Click
        Abrir(btnClientes, New Clientes())
    End Sub

    Private Sub btnCategorias_Click(sender As Object, e As EventArgs) Handles btnCategorias.Click
        Abrir(btnCategorias, New Categorias())
    End Sub

    Private Sub btnLista_Click(sender As Object, e As EventArgs) Handles btnLista.Click
        Abrir(btnLista, New PantallaInventario())
    End Sub

    Private Sub btnLector_Click(sender As Object, e As EventArgs) Handles btnLector.Click
        Abrir(btnLector, New LectorCelular())
    End Sub

    Private Sub btnReportes_Click(sender As Object, e As EventArgs) Handles btnReportes.Click
        If Seguridad.Puede(Permiso.Reportes) Then Abrir(btnReportes, New ReporteVentas())
    End Sub

    Private Sub btnUsuarios_Click(sender As Object, e As EventArgs) Handles btnUsuarios.Click
        If Seguridad.EsAdministrador Then Abrir(btnUsuarios, New Usuarios())
    End Sub

    Private Sub btnConfig_Click(sender As Object, e As EventArgs) Handles btnConfig.Click
        If Seguridad.EsAdministrador Then Abrir(btnConfig, New Configuracion())
    End Sub

    Private Sub btnCerrarSesion_Click(sender As Object, e As EventArgs) Handles btnCerrarSesion.Click
        CerrarSesion()
    End Sub

    ''' <summary>Vuelve a la pantalla de inicio de sesión.</summary>
    Public Sub CerrarSesion()
        _cerrandoSesion = True
        Me.Close()
    End Sub

End Class
