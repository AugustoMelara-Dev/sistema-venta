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
        ' Roles: el "Empleado" de antes se muestra como Cajero.
        cmbtipousuario.Items.Clear()
        For Each r As String In Roles.Todos
            cmbtipousuario.Items.Add(Roles.Mostrar(r))
        Next
        lblAyuda.Text = "Cajero: vende. Supervisor: además autoriza descuentos, salidas y anulaciones con su PIN. " &
                        "Inventario: productos y compras. Contador: reportes y libro de ventas. " &
                        "Para cambiar solo el nombre o el rol, deje la contraseña vacía."
        lblAyuda.Height = 84
        ' Botones para el PIN de autorización y para los permisos de cada rol.
        _btnPin = New Button() With {.Text = "PIN de autorización", .Size = btnEstado.Size, .Font = btnEstado.Font,
                                     .FlatStyle = btnEstado.FlatStyle, .BackColor = btnEstado.BackColor, .ForeColor = btnEstado.ForeColor,
                                     .Location = New Point(btnEstado.Right + 10, btnEstado.Top), .TabIndex = btnEstado.TabIndex + 1}
        _btnPin.FlatAppearance.BorderColor = btnEstado.FlatAppearance.BorderColor
        _btnPermisos = New Button() With {.Text = "Permisos por rol", .Size = btnEstado.Size, .Font = btnEstado.Font,
                                          .FlatStyle = btnEstado.FlatStyle, .BackColor = btnEstado.BackColor, .ForeColor = btnEstado.ForeColor,
                                          .Location = New Point(_btnPin.Right + 10, btnEstado.Top), .TabIndex = btnEstado.TabIndex + 2}
        _btnPermisos.FlatAppearance.BorderColor = btnEstado.FlatAppearance.BorderColor
        btnEstado.Parent.Controls.Add(_btnPin)
        btnEstado.Parent.Controls.Add(_btnPermisos)
        _btnBitacora = New Button() With {.Text = "Bitácora", .Size = New Size(92, btnEstado.Height), .Font = btnEstado.Font,
                                          .FlatStyle = btnEstado.FlatStyle, .BackColor = btnEstado.BackColor, .ForeColor = btnEstado.ForeColor,
                                          .Location = New Point(_btnPermisos.Right + 10, btnEstado.Top), .TabIndex = btnEstado.TabIndex + 3,
                                          .AccessibleName = "Revisar la bitácora"}
        _btnBitacora.FlatAppearance.BorderColor = btnEstado.FlatAppearance.BorderColor
        btnEstado.Parent.Controls.Add(_btnBitacora)
        AddHandler _btnBitacora.Click, AddressOf RevisarBitacora
        AddHandler _btnPin.Click, AddressOf CambiarPin
        AddHandler _btnPermisos.Click, Sub(s As Object, ev As EventArgs) Ui.EditarPermisos(Me)
        ' Los botones y la ayuda se acomodan al ancho real (H-004): en 1024 no cabían en una fila.
        AddHandler PanelLista.Resize, Sub(s As Object, ev As EventArgs)
                                          AcomodarBotones()
                                          AcomodarAyuda()
                                      End Sub
        AddHandler PanelForm.Resize, Sub(s As Object, ev As EventArgs) AcomodarAyuda()
        CargarLista()
        Limpiar()
    End Sub

    ''' <summary>Pone los botones de la lista en filas que quepan en el panel y la tabla debajo.</summary>
    Private Sub AcomodarBotones()
        Dim izquierda As Integer = dgvUsuarios.Left
        Dim derecha As Integer = PanelLista.ClientSize.Width - dgvUsuarios.Left
        Dim espacio As Integer = CInt(Math.Round(10 * DeviceDpi / 96.0))
        Dim x As Integer = izquierda
        Dim y As Integer = btnEstado.Top
        For Each b As Button In New Button() {btnEstado, _btnPin, _btnPermisos, _btnBitacora}
            If x > izquierda AndAlso x + b.Width > derecha Then
                x = izquierda
                y += b.Height + espacio \ 2
            End If
            b.Location = New Point(x, y)
            x += b.Width + espacio
        Next
        Dim arriba As Integer = y + btnEstado.Height + espacio + 2
        If dgvUsuarios.Top <> arriba Then
            dgvUsuarios.SetBounds(dgvUsuarios.Left, arriba, dgvUsuarios.Width, Math.Max(0, PanelLista.ClientSize.Height - arriba - espacio))
        End If
    End Sub

    ''' <summary>La ayuda de roles toma el alto que necesita su texto y el panel crece con ella.</summary>
    Private _acomodando As Boolean
    Private Sub AcomodarAyuda()
        If _acomodando Then Return
        _acomodando = True
        Try
            ' Mismo ancho que los campos de arriba (al 125 % quedaba más ancha que el panel).
            Dim ancho As Integer = txtnombreusuario.Right - lblAyuda.Left
            If ancho > 0 AndAlso lblAyuda.Width <> ancho Then lblAyuda.Width = ancho
            ' La medida del propio Label: corta las líneas igual que cuando se dibuja.
            Dim alto As Integer = lblAyuda.GetPreferredSize(New Size(lblAyuda.Width, 0)).Height + 2
            If lblAyuda.Height <> alto Then lblAyuda.Height = alto
            Dim panel As Integer = lblAyuda.Bottom + CInt(Math.Round(16 * DeviceDpi / 96.0))
            If PanelForm.Height <> panel Then PanelForm.Height = panel
        Finally
            _acomodando = False
        End Try
    End Sub

    Private Sub CargarLista()
        Try
            dgvUsuarios.DataSource = BD.Consultar(
                "SELECT codigo AS 'Código', nombre AS 'Usuario', IF(tipo = 'Empleado', 'Cajero', tipo) AS 'Rol', " &
                "IF(pin_hash <> '', 'Sí', '') AS 'PIN', " &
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
        If _btnPin IsNot Nothing Then _btnPin.Enabled = (fila IsNot Nothing)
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
        Dim existente As Boolean
        Try
            existente = Convert.ToInt64(BD.Escalar("SELECT COUNT(*) FROM usuarios WHERE codigo = @c", "@c", codigo)) > 0
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Usuarios")
            Return
        End Try
        ' A un usuario que ya existe se le puede cambiar el nombre o el rol sin tocar su contraseña.
        If (clave <> "" OrElse Not existente) AndAlso clave.Length < Seguridad.LargoMinimoClave Then
            Util.Advertir("La contraseña debe tener al menos " & Seguridad.LargoMinimoClave & " caracteres." &
                          If(existente, " Déjela vacía para no cambiarla.", ""), "Usuarios")
            txtclaveusuario.Focus()
            Return
        End If
        If cmbtipousuario.SelectedItem Is Nothing Then
            Util.Advertir("Elija el rol del usuario.", "Usuarios")
            Return
        End If
        Dim tipo As String = Roles.DesdeTexto(cmbtipousuario.SelectedItem.ToString())
        ' Si el administrador pone la clave de otra persona, esa persona debe cambiarla al entrar.
        Dim debeCambiar As Integer = If(String.Equals(nombre, Seguridad.UsuarioActual, StringComparison.OrdinalIgnoreCase), 0, 1)

        Try
            Seguridad.ExigirAdministrador("administrar usuarios")
            Dim existe As Boolean = Convert.ToInt64(BD.Escalar("SELECT COUNT(*) FROM usuarios WHERE codigo = @c", "@c", codigo)) > 0
            If existe Then
                If Not Util.Confirmar("¿Guardar los cambios de “" & nombre & "” (nombre" & If(clave = "", "", ", contraseña") & " y rol)?", "Usuarios", "Guardar cambios") Then Return
                Seguridad.ActualizarUsuario(codigo, nombre, clave, tipo, debeCambiar = 1)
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
            Seguridad.CambiarEstadoUsuario(Convert.ToString(fila.Cells("Código").Value), activar)
            CargarLista()
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Usuarios")
        End Try
    End Sub

    Private Sub Limpiar()
        txtclaveusuario.Text = ""
        txtnombreusuario.Text = ""
        cmbtipousuario.SelectedItem = Roles.Mostrar(Roles.Cajero)
        Try
            txtcodigousuario.Text = Util.SiguienteCodigo("usuarios", "UR")
        Catch ex As Exception
            txtcodigousuario.Text = ""
        End Try
        dgvUsuarios.ClearSelection()
        txtnombreusuario.Focus()
    End Sub

    Private _btnPin As Button
    Private _btnPermisos As Button
    Private _btnBitacora As Button

    ''' <summary>Revisa que nadie haya cambiado ni borrado anotaciones de la bitácora directo en la base.</summary>
    Private Sub RevisarBitacora(sender As Object, e As EventArgs)
        Try
            Dim problema As String
            Cursor = Cursors.WaitCursor
            Try
                problema = Seguridad.VerificarBitacora()
            Finally
                Cursor = Cursors.Default
            End Try
            If problema Is Nothing Then
                Util.Informar("La bitácora está completa: ninguna anotación fue cambiada ni borrada.", "Bitácora")
            Else
                Util.Advertir(problema, "Bitácora")
            End If
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Bitácora")
        End Try
    End Sub

    ''' <summary>Pone o quita el PIN con que un supervisor o administrador autoriza en una caja.</summary>
    Private Sub CambiarPin(sender As Object, e As EventArgs)
        Dim fila As DataGridViewRow = FilaElegida()
        If fila Is Nothing Then Return
        Dim nombre As String = Convert.ToString(fila.Cells("Usuario").Value)
        Dim pin As String = Ui.PedirSecreto(Me, "PIN de autorización",
            "Escriba el PIN de " & nombre & " (de " & Seguridad.LargoMinimoPin & " a " & Seguridad.LargoMaximoPin &
            " números). Sirve para autorizar en la caja de otro. Déjelo vacío para quitarlo.", Seguridad.LargoMaximoPin)
        If pin Is Nothing Then Return
        Try
            Seguridad.CambiarPin(Convert.ToString(fila.Cells("Código").Value), pin)
            Util.Informar(If(pin.Trim() = "", "PIN quitado.", "PIN guardado."), "Usuarios")
            CargarLista()
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Usuarios")
        End Try
    End Sub

    Private Sub btnnuevo_Click(sender As Object, e As EventArgs) Handles btnnuevo.Click
        Limpiar()
    End Sub

End Class
