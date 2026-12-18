''' <summary>
''' Inicio de sesión. Al abrir prepara la base de datos MySQL (la crea si no existe)
''' y luego valida el usuario y la clave.
''' </summary>
Public Class Login

    Private _baseLista As Boolean = False

    ''' <summary>Intentos fallidos seguidos antes de bloquear el usuario.</summary>
    Private Const IntentosMaximos As Integer = 5
    ''' <summary>Minutos que dura el bloqueo.</summary>
    Private Const MinutosBloqueo As Integer = 5

    Private Sub Login_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        lblMarca.Text = AppConfig.NegocioNombre
        PonerMarca()
        AlinearAviso()
        Tema.Aplicar(Me)
        Ui.EncajarTexto(lblMarca, 9.0F)
        AddHandler Me.Shown, Sub(s As Object, ev As EventArgs) AlinearAviso()
        AddHandler Me.DpiChanged, Sub(s As Object, ev As DpiChangedEventArgs) BeginInvoke(New Action(AddressOf AlinearAviso))
        PrepararBase()
    End Sub

    ''' <summary>El aviso (errores, intentos) va debajo de Ingresar y del mismo ancho, en cualquier escala.</summary>
    Friend Sub AlinearAviso()
        ' Siempre desde el alto de diseño (en la escala actual): si se achicó por falta de lugar, lo recupera.
        If _altoAviso = 0 Then
            _altoAviso = lblEstado.Height
            _dpiAviso = DeviceDpi
        End If
        Dim alto As Integer = CInt(Math.Round(_altoAviso * DeviceDpi / CDbl(_dpiAviso)))
        lblEstado.SetBounds(BtnIngresar.Left, lblEstado.Top, BtnIngresar.Width,
                            Math.Max(alto \ 2, Math.Min(alto, btnConexion.Top - lblEstado.Top - 2)))
        ' «¿Olvidó su contraseña?» a la derecha, a la altura de «Configurar conexión».
        Dim tam As Size = Olvido.PreferredSize
        Olvido.SetBounds(BtnIngresar.Right - tam.Width, btnConexion.Top + (btnConexion.Height - tam.Height) \ 2, tam.Width, tam.Height)
    End Sub

    ''' <summary>El panel de la izquierda con el negro de la marca y el logo encima del nombre del negocio.</summary>
    Friend Sub PonerMarca()
        PanelMarca.BackColor = Tema.Lateral
        If PanelMarca.Controls.OfType(Of PictureBox)().Any() Then Return
        Dim lado As Integer = CInt(Math.Round(72 * DeviceDpi / 96.0))
        Dim logo As New PictureBox() With {.Image = Tema.Logo(lado), .SizeMode = PictureBoxSizeMode.AutoSize,
                                           .BackColor = Color.Transparent, .AccessibleName = "Logo de Sistema de Venta"}
        logo.Location = New Point(lblMarca.Left + 2, Math.Max(0, lblMarca.Top - lado - CInt(18 * DeviceDpi / 96.0)))
        PanelMarca.Controls.Add(logo)
    End Sub

    Private _altoAviso As Integer
    Private _dpiAviso As Integer
    Private _olvido As LinkLabel

    ''' <summary>Si se olvida la contraseña del administrador, se restablece con la cuenta del servidor de datos.</summary>
    Friend ReadOnly Property Olvido As LinkLabel
        Get
            If _olvido Is Nothing Then
                _olvido = New LinkLabel() With {.Text = "¿Olvidó su contraseña?", .AutoSize = True, .TabIndex = btnConexion.TabIndex + 1,
                                                .Font = btnConexion.Font, .LinkBehavior = LinkBehavior.HoverUnderline,
                                                .AccessibleName = "Olvidé mi contraseña", .BackColor = Color.Transparent,
                                                .LinkColor = Tema.Acento, .ActiveLinkColor = Tema.Acento, .VisitedLinkColor = Tema.Acento}
                btnConexion.Parent.Controls.Add(_olvido)
                AddHandler _olvido.LinkClicked, AddressOf Olvido_Click
            End If
            Return _olvido
        End Get
    End Property

    Private Sub Olvido_Click(sender As Object, e As LinkLabelLinkClickedEventArgs)
        Dim restablecido As String = Ui.RestablecerClave(Me, Txtnombre.Text.Trim())
        If restablecido Is Nothing Then Return
        Txtnombre.Text = restablecido
        txtclave.Clear()
        txtclave.Focus()
        lblEstado.Text = "Contraseña restablecida. Entre con la nueva."
    End Sub

    ''' <summary>Crea la base y las tablas si hace falta. Devuelve False si no hay conexión.</summary>
    Private Function PrepararBase() As Boolean
        Try
            Cursor = Cursors.WaitCursor
            BD.AsegurarEsquema()
            Caja.ReconocerCaja()
            _baseLista = True
            lblEstado.Text = ""
            Try
                BD.UsarUsuarioPropio()
            Catch ex As Exception
                ' Si no se pudo (por ejemplo, permisos), se sigue trabajando como antes.
                BD.Registrar(ex)
            End Try
        Catch ex As Exception
            _baseLista = False
            BD.Registrar(ex)
            lblEstado.Text = BD.SinConexion
        Finally
            Cursor = Cursors.Default
        End Try
        ' La conexión solo se ofrece cuando hace falta (la primera instalación o si el servidor no responde).
        btnConexion.Visible = Not _baseLista
        If _baseLista Then PedirPrimerAdministradorSiFalta()
        Return _baseLista
    End Function

    ''' <summary>
    ''' La primera vez no hay usuarios: quien instala crea el administrador con su propia
    ''' contraseña. No existen usuarios con claves conocidas como admin/admin.
    ''' </summary>
    Private Sub PedirPrimerAdministradorSiFalta()
        Try
            If Not BD.FaltaPrimerUsuario() Then Return
        Catch ex As Exception
            BD.Registrar(ex)
            Return
        End Try
        ' El formulario todavía se está cargando: se pide cuando ya está a la vista.
        If Not Visible Then
            AddHandler Shown, AddressOf AlMostrarPedirAdministrador
            Return
        End If
        Do
            Dim nombre As String = "", clave As String = "", ejemplos As Boolean = False
            If Not Ui.PedirPrimerAdministrador(Me, nombre, clave, ejemplos) Then
                lblEstado.Text = "Para empezar, cree el usuario administrador."
                Return
            End If
            Try
                Cursor = Cursors.WaitCursor
                BD.CrearPrimerAdministrador(nombre, clave, ejemplos)
                Txtnombre.Text = nombre
                txtclave.Clear()
                txtclave.Focus()
                lblEstado.Text = "Listo. Entre con el usuario que acaba de crear."
                Return
            Catch ex As Exception
                Dim mensaje As String = BD.MensajeError(ex)
                lblEstado.Text = mensaje
                If TypeOf ex Is InvalidOperationException Then Return
                Ui.Mensaje(Me, mensaje, "Primer uso", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Finally
                Cursor = Cursors.Default
            End Try
        Loop
    End Sub

    Private Sub AlMostrarPedirAdministrador(sender As Object, e As EventArgs)
        RemoveHandler Shown, AddressOf AlMostrarPedirAdministrador
        PedirPrimerAdministradorSiFalta()
    End Sub

    Private Sub BtnIngresar_Click(sender As Object, e As EventArgs) Handles BtnIngresar.Click
        Dim nombre As String = Txtnombre.Text.Trim()
        If nombre = "" OrElse txtclave.Text = "" Then
            lblEstado.Text = "Escriba su usuario y su contraseña."
            Return
        End If
        If Not _baseLista AndAlso Not PrepararBase() Then Return

        Try
            Dim t As DataTable = BD.Consultar(
                "SELECT id, nombre, clave_hash, tipo, activo, cambiar_clave, " &
                "CEIL(GREATEST(TIMESTAMPDIFF(SECOND, NOW(), bloqueado_hasta), 0) / 60) AS minutos_bloqueo " &
                "FROM usuarios WHERE nombre = @n", "@n", nombre)

            ' Mientras está bloqueado no se revisa la clave: así no se puede seguir adivinando.
            If t.Rows.Count > 0 AndAlso Not IsDBNull(t.Rows(0)("minutos_bloqueo")) AndAlso Convert.ToInt32(t.Rows(0)("minutos_bloqueo")) > 0 Then
                Dim m As Integer = Convert.ToInt32(t.Rows(0)("minutos_bloqueo"))
                lblEstado.Text = "Demasiados intentos fallidos. Espere " & m.ToString() & If(m = 1, " minuto", " minutos") &
                                 " o pida a un administrador que active el usuario."
                Return
            End If

            If t.Rows.Count = 0 OrElse Not Seguridad.VerificarClave(txtclave.Text, Convert.ToString(t.Rows(0)("clave_hash"))) Then
                Dim mensaje As String = "Usuario o contraseña incorrectos."
                If t.Rows.Count > 0 Then
                    ' Al llegar al máximo se bloquea y el contador vuelve a cero.
                    BD.Ejecutar(
                        "UPDATE usuarios SET " &
                        "bloqueado_hasta = IF(intentos_fallidos + 1 >= @max, NOW() + INTERVAL @min MINUTE, NULL), " &
                        "intentos_fallidos = IF(intentos_fallidos + 1 >= @max, 0, intentos_fallidos + 1) WHERE nombre = @n",
                        "@max", IntentosMaximos, "@min", MinutosBloqueo, "@n", nombre)
                    If Convert.ToInt64(BD.Escalar("SELECT COUNT(*) FROM usuarios WHERE nombre = @n AND bloqueado_hasta > NOW()", "@n", nombre)) > 0 Then
                        mensaje = "Demasiados intentos fallidos. El usuario queda bloqueado " & MinutosBloqueo.ToString() & " minutos."
                    End If
                End If
                lblEstado.Text = mensaje
                txtclave.SelectAll()
                txtclave.Focus()
                Return
            End If
            BD.Ejecutar("UPDATE usuarios SET intentos_fallidos = 0, bloqueado_hasta = NULL WHERE nombre = @n", "@n", nombre)
            If Not Convert.ToBoolean(t.Rows(0)("activo")) Then
                lblEstado.Text = "Este usuario está desactivado."
                Return
            End If

            ' Usuarios de demostración o con clave puesta por el administrador: deben elegir una propia.
            If Convert.ToBoolean(t.Rows(0)("cambiar_clave")) Then
                Dim nueva As String = Ui.PedirClaveNueva(Me, Convert.ToString(t.Rows(0)("nombre")), txtclave.Text)
                If nueva Is Nothing Then
                    lblEstado.Text = "Debe cambiar la contraseña para poder entrar."
                    Return
                End If
                BD.Ejecutar("UPDATE usuarios SET clave_hash = @h, cambiar_clave = 0 WHERE nombre = @n",
                            "@h", Seguridad.CrearHash(nueva), "@n", nombre)
            End If

            Seguridad.IniciarSesion(Convert.ToInt32(t.Rows(0)("id")), Convert.ToString(t.Rows(0)("nombre")),
                                    Convert.ToString(t.Rows(0)("tipo")))

            Dim principal As New VentanaPrincipal()
            principal.Show()
            Me.Close()
        Catch ex As Exception
            lblEstado.Text = BD.MensajeError(ex)
        End Try
    End Sub

    ''' <summary>Abre la configuración para corregir servidor, usuario o clave de MySQL.</summary>
    Private Sub btnConexion_Click(sender As Object, e As EventArgs) Handles btnConexion.Click
        Using c As New Configuracion()
            c.SoloConexion = True
            c.StartPosition = FormStartPosition.CenterParent
            Ui.MostrarModal(c, Me)
        End Using
        PrepararBase()
    End Sub

End Class
