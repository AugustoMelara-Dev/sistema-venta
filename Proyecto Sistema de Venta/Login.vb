''' <summary>
''' Inicio de sesión. Al abrir prepara la base de datos MySQL (la crea si no existe)
''' y luego valida el usuario y la clave.
''' </summary>
Public Class Login

    Private _baseLista As Boolean = False

    Private Sub Login_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        lblMarca.Text = AppConfig.NegocioNombre
        Tema.Aplicar(Me)
        PrepararBase()
    End Sub

    ''' <summary>Crea la base y las tablas si hace falta. Devuelve False si no hay conexión.</summary>
    Private Function PrepararBase() As Boolean
        Try
            Cursor = Cursors.WaitCursor
            BD.AsegurarEsquema()
            _baseLista = True
            lblEstado.Text = ""
        Catch ex As Exception
            _baseLista = False
            lblEstado.Text = "Sin conexión a MySQL. Encienda MySQL (XAMPP) o revise ""Conexión MySQL""."
        Finally
            Cursor = Cursors.Default
        End Try
        Return _baseLista
    End Function

    Private Sub BtnIngresar_Click(sender As Object, e As EventArgs) Handles BtnIngresar.Click
        Dim nombre As String = Txtnombre.Text.Trim()
        If nombre = "" OrElse txtclave.Text = "" Then
            lblEstado.Text = "Escriba su usuario y su contraseña."
            Return
        End If
        If Not _baseLista AndAlso Not PrepararBase() Then Return

        Try
            Dim t As DataTable = BD.Consultar("SELECT nombre, clave_hash, tipo, activo, cambiar_clave FROM usuarios WHERE nombre = @n", "@n", nombre)
            If t.Rows.Count = 0 OrElse Not Seguridad.VerificarClave(txtclave.Text, Convert.ToString(t.Rows(0)("clave_hash"))) Then
                lblEstado.Text = "Usuario o contraseña incorrectos."
                txtclave.SelectAll()
                txtclave.Focus()
                Return
            End If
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

            Seguridad.UsuarioActual = Convert.ToString(t.Rows(0)("nombre"))
            Seguridad.TipoActual = Convert.ToString(t.Rows(0)("tipo"))

            Dim principal As New VentanaPrincipal()
            principal.Show()
            Me.Close()
        Catch ex As Exception
            lblEstado.Text = "Error: " & BD.MensajeError(ex)
        End Try
    End Sub

    ''' <summary>Abre la configuración para corregir servidor, usuario o clave de MySQL.</summary>
    Private Sub btnConexion_Click(sender As Object, e As EventArgs) Handles btnConexion.Click
        Using c As New Configuracion()
            c.SoloConexion = True
            c.StartPosition = FormStartPosition.CenterParent
            c.ShowDialog(Me)
        End Using
        PrepararBase()
    End Sub

End Class
