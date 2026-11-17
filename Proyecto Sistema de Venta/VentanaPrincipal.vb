''' <summary>Ventana principal: menú a la izquierda y la pantalla elegida a la derecha.</summary>
Public Class VentanaPrincipal

    Private _actual As Form = Nothing
    Private _cerrandoSesion As Boolean = False
    Private _botones() As Button
    Private _iconos() As Integer
    Private ReadOnly btnInicio As New Button()
    Private ReadOnly btnCaja As New Button()

    Private Sub VentanaPrincipal_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Me.Text = AppConfig.NegocioNombre & " - Sistema de Venta"
        lblMarca.Text = AppConfig.NegocioNombre
        lblUsuario.Text = Seguridad.UsuarioActual
        lblRol.Text = Seguridad.TipoActual

        PrepararBotonMenu(btnInicio, "Inicio")
        PrepararBotonMenu(btnCaja, "Caja")
        AddHandler btnInicio.Click, Sub(s As Object, ev As EventArgs) Abrir(btnInicio, New PantallaInicio())
        AddHandler btnCaja.Click, Sub(s As Object, ev As EventArgs) Abrir(btnCaja, New PantallaCaja())
        btnLista.Text = "Inventario"
        btnReportes.Text = "Historial de ventas"

        _botones = New Button() {btnInicio, btnVentas, btnCaja, btnProductos, btnLista, btnClientes, btnCategorias, btnLector,
                                 btnReportes, btnUsuarios, btnConfig}
        _iconos = New Integer() {Tema.IcoInicio, Tema.IcoVentas, Tema.IcoCaja, Tema.IcoProductos, Tema.IcoLista, Tema.IcoClientes,
                                 Tema.IcoCategorias, Tema.IcoCelular, Tema.IcoHistorial, Tema.IcoUsuarios, Tema.IcoAjustes}

        ' Los empleados no ven la sección de administración.
        Dim admin As Boolean = Seguridad.EsAdministrador
        lblAdmin.Visible = admin
        btnReportes.Visible = admin
        btnUsuarios.Visible = admin
        btnConfig.Visible = admin
        AcomodarMenu()

        Tema.Aplicar(Me)
        Tema.PonerIcono(btnCerrarSesion, Tema.IcoSalir)

        ' El administrador empieza en el panel de inicio; el cajero directo en Ventas.
        If admin Then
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
        For Each b As Button In _botones
            If b Is btnReportes Then
                If Not lblAdmin.Visible Then Exit For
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

    ''' <summary>Muestra una pantalla en el área de trabajo, libera la anterior y marca su botón en el menú.</summary>
    Private Sub Abrir(boton As Button, pantalla As Form)
        If _actual IsNot Nothing Then
            PanelContenedor.Controls.Remove(_actual)
            _actual.Dispose()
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

    Private Sub ActualizarEstado()
        Dim impresora As String = If(AppConfig.ImpresoraNombre = "", "sin configurar", AppConfig.ImpresoraNombre)
        Dim estadoCaja As String
        Try
            estadoCaja = If(Caja.TurnoAbiertoId() > 0, "abierta", "cerrada")
        Catch
            estadoCaja = "sin datos"
        End Try
        lblEstado.Text = "MySQL: " & AppConfig.BdServidor & " / " & AppConfig.BdNombre &
                         "     ·     Caja: " & estadoCaja &
                         "     ·     Impresora de tickets: " & impresora &
                         "     ·     Lector con celular: " & If(ServidorEscaner.Activo, "encendido", "apagado")
    End Sub

    Private Sub VentanaPrincipal_FormClosed(sender As Object, e As FormClosedEventArgs) Handles MyBase.FormClosed
        ServidorEscaner.Detener()
        If _cerrandoSesion Then
            Dim login As New Login()
            login.Show()
        End If
    End Sub

    ' ------------------------------------------------------------------ Menú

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
        If Seguridad.EsAdministrador Then Abrir(btnReportes, New ReporteVentas())
    End Sub

    Private Sub btnUsuarios_Click(sender As Object, e As EventArgs) Handles btnUsuarios.Click
        If Seguridad.EsAdministrador Then Abrir(btnUsuarios, New Usuarios())
    End Sub

    Private Sub btnConfig_Click(sender As Object, e As EventArgs) Handles btnConfig.Click
        If Seguridad.EsAdministrador Then Abrir(btnConfig, New Configuracion())
    End Sub

    Private Sub btnCerrarSesion_Click(sender As Object, e As EventArgs) Handles btnCerrarSesion.Click
        _cerrandoSesion = True
        Me.Close()
    End Sub

End Class
