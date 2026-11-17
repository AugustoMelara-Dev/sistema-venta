''' <summary>
''' Usuarios del sistema (solo administradores): alta, cambio de clave o tipo, y activar o desactivar.
''' La clave nunca se guarda tal cual: se guarda cifrada (ver Seguridad.CrearHash).
''' </summary>
Public Class Usuarios

    Private Sub Usuarios_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Util.PrepararGrilla(dgvUsuarios)
        Tema.SinSeleccionInicial(dgvUsuarios, Function() txtnombreusuario.Text.Trim() = "")
        ' El código se asigna solo: no se muestra.
        Dim delta As Integer = label12.Top - Label7.Top
        Label7.Visible = False
        txtcodigousuario.Visible = False
        For Each c As Control In New Control() {label12, txtnombreusuario, label5, txtclaveusuario, lblTipo, cmbtipousuario, btnGuardar, btnnuevo, lblAyuda}
            c.Top -= delta
        Next
        PanelForm.Height -= delta
        CargarLista()
        Limpiar()
    End Sub

    Private Sub CargarLista()
        Try
            dgvUsuarios.DataSource = BD.Consultar(
                "SELECT codigo AS 'Código', nombre AS 'Usuario', tipo AS 'Rol', " &
                "IF(activo = 1, 'Activo', 'Desactivado') AS 'Estado' FROM usuarios ORDER BY nombre")
            dgvUsuarios.Columns("Código").Visible = False
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Usuarios")
        End Try
        ActualizarBotonEstado()
    End Sub

    Private Function FilaElegida() As DataGridViewRow
        If dgvUsuarios.CurrentRow Is Nothing OrElse dgvUsuarios.CurrentRow.Index < 0 Then Return Nothing
        Return dgvUsuarios.CurrentRow
    End Function

    Private Sub ActualizarBotonEstado()
        Dim fila As DataGridViewRow = FilaElegida()
        btnEstado.Enabled = (fila IsNot Nothing)
        If fila Is Nothing Then Return
        btnEstado.Text = If(Convert.ToString(fila.Cells("Estado").Value) = "Activo", "Desactivar usuario", "Activar usuario")
    End Sub

    Private Sub dgvUsuarios_SelectionChanged(sender As Object, e As EventArgs) Handles dgvUsuarios.SelectionChanged
        ActualizarBotonEstado()
    End Sub

    ''' <summary>Al elegir un usuario se cargan sus datos; la clave queda vacía para escribir una nueva.</summary>
    Private Sub dgvUsuarios_CellClick(sender As Object, e As DataGridViewCellEventArgs) Handles dgvUsuarios.CellClick
        Dim fila As DataGridViewRow = FilaElegida()
        If fila Is Nothing OrElse e.RowIndex < 0 Then Return
        txtcodigousuario.Text = Convert.ToString(fila.Cells("Código").Value)
        txtnombreusuario.Text = Convert.ToString(fila.Cells("Usuario").Value)
        cmbtipousuario.SelectedItem = Convert.ToString(fila.Cells("Rol").Value)
        txtclaveusuario.Text = ""
        txtclaveusuario.Focus()
    End Sub

    Private Sub btnGuardar_Click(sender As Object, e As EventArgs) Handles btnGuardar.Click
        Dim codigo As String = txtcodigousuario.Text.Trim()
        Dim nombre As String = txtnombreusuario.Text.Trim()
        Dim clave As String = txtclaveusuario.Text
        If codigo = "" OrElse nombre = "" Then
            Util.Advertir("Escriba el nombre de usuario.", "Usuarios")
            Return
        End If
        If clave.Length < Seguridad.LargoMinimoClave Then
            Util.Advertir("La contraseña debe tener al menos " & Seguridad.LargoMinimoClave & " caracteres.", "Usuarios")
            txtclaveusuario.Focus()
            Return
        End If
        If cmbtipousuario.SelectedItem Is Nothing Then
            Util.Advertir("Elija el rol del usuario.", "Usuarios")
            Return
        End If
        Dim tipo As String = cmbtipousuario.SelectedItem.ToString()
        ' Si el administrador pone la clave de otra persona, esa persona debe cambiarla al entrar.
        Dim debeCambiar As Integer = If(String.Equals(nombre, Seguridad.UsuarioActual, StringComparison.OrdinalIgnoreCase), 0, 1)

        Try
            Seguridad.ExigirAdministrador("administrar usuarios")
            Dim existe As Boolean = Convert.ToInt64(BD.Escalar("SELECT COUNT(*) FROM usuarios WHERE codigo = @c", "@c", codigo)) > 0
            If existe Then
                If Not Util.Confirmar("¿Guardar los cambios de “" & nombre & "” (nombre, contraseña y rol)?", "Usuarios", "Guardar cambios") Then Return
                BD.Ejecutar("UPDATE usuarios SET nombre = @n, clave_hash = @h, tipo = @t, cambiar_clave = @x WHERE codigo = @c",
                            "@n", nombre, "@h", Seguridad.CrearHash(clave), "@t", tipo, "@x", debeCambiar, "@c", codigo)
                Util.Informar("Usuario actualizado.", "Usuarios")
            Else
                BD.Ejecutar("INSERT INTO usuarios (codigo, nombre, clave_hash, tipo, cambiar_clave) VALUES (@c, @n, @h, @t, @x)",
                            "@c", codigo, "@n", nombre, "@h", Seguridad.CrearHash(clave), "@t", tipo, "@x", debeCambiar)
                Util.Informar("Usuario guardado.", "Usuarios")
            End If
            Limpiar()
            CargarLista()
        Catch ex As Exception
            Util.Advertir("No se pudo guardar el usuario." & vbCrLf & BD.MensajeError(ex), "Usuarios")
        End Try
    End Sub

    ''' <summary>Un usuario desactivado no puede entrar, pero sus ventas anteriores se conservan.</summary>
    Private Sub btnEstado_Click(sender As Object, e As EventArgs) Handles btnEstado.Click
        Dim fila As DataGridViewRow = FilaElegida()
        If fila Is Nothing Then Return
        Dim nombre As String = Convert.ToString(fila.Cells("Usuario").Value)
        Dim activar As Boolean = Convert.ToString(fila.Cells("Estado").Value) <> "Activo"
        If Not activar AndAlso String.Equals(nombre, Seguridad.UsuarioActual, StringComparison.OrdinalIgnoreCase) Then
            Util.Advertir("No puede desactivar el usuario con el que inició sesión.", "Usuarios")
            Return
        End If
        Try
            Seguridad.ExigirAdministrador("administrar usuarios")
            ' Al activar también se quita un bloqueo por intentos fallidos.
            BD.Ejecutar("UPDATE usuarios SET activo = @a, intentos_fallidos = 0, bloqueado_hasta = NULL WHERE codigo = @c",
                        "@a", If(activar, 1, 0), "@c", Convert.ToString(fila.Cells("Código").Value))
            CargarLista()
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Usuarios")
        End Try
    End Sub

    Private Sub Limpiar()
        txtclaveusuario.Text = ""
        txtnombreusuario.Text = ""
        cmbtipousuario.SelectedItem = "Empleado"
        Try
            txtcodigousuario.Text = Util.SiguienteCodigo("usuarios", "UR")
        Catch ex As Exception
            txtcodigousuario.Text = ""
        End Try
        dgvUsuarios.ClearSelection()
        txtnombreusuario.Focus()
    End Sub

    Private Sub btnnuevo_Click(sender As Object, e As EventArgs) Handles btnnuevo.Click
        Limpiar()
    End Sub

End Class
