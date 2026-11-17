''' <summary>Mantenimiento de clientes.</summary>
Public Class Clientes

    Private Sub Clientes_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Util.PrepararGrilla(DTCLIENTES)
        ActualizarDataGridView()
    End Sub

    Private Sub ActualizarDataGridView()
        Try
            DTCLIENTES.DataSource = BD.Consultar(
                "SELECT codigo AS 'Código', nombre AS 'Nombre y Apellido', direccion AS 'Dirección', ruc AS 'RUC', dni AS 'DNI', " &
                "celular AS 'Celular', mail AS 'Mail', fecha_registro AS 'Fecha de Registro', fecha AS 'Fecha' FROM clientes ORDER BY codigo")
            ' En la lista se ven los datos principales; el resto aparece a la izquierda al elegir un cliente.
            For Each oculta As String In New String() {"Dirección", "DNI", "Fecha de Registro", "Fecha"}
                DTCLIENTES.Columns(oculta).Visible = False
            Next
            DTCLIENTES.Columns("Código").FillWeight = 60
            DTCLIENTES.Columns("Nombre y Apellido").FillWeight = 160
            DTCLIENTES.Columns("Mail").HeaderText = "Correo"
            DTCLIENTES.Columns("Mail").FillWeight = 160
        Catch ex As Exception
            Util.Advertir("Error al cargar los datos de los clientes." & vbCrLf & BD.MensajeError(ex), "Clientes")
        End Try
    End Sub

    Private Function Validar() As Boolean
        If txtcodigo.Text.Trim() = "" Then
            Util.Advertir("Escriba el código del cliente.", "Clientes")
            txtcodigo.Focus()
            Return False
        End If
        If txtnombre.Text.Trim() = "" Then
            Util.Advertir("Escriba el nombre del cliente.", "Clientes")
            txtnombre.Focus()
            Return False
        End If
        Return True
    End Function

    Private Sub MostrarCliente(codigo As String)
        Dim t As DataTable = BD.Consultar("SELECT * FROM clientes WHERE codigo = @c", "@c", codigo)
        If t.Rows.Count = 0 Then
            Util.Informar("No se encontraron resultados para el código proporcionado.", "Clientes")
            Return
        End If
        Dim f As DataRow = t.Rows(0)
        txtcodigo.Text = Convert.ToString(f("codigo"))
        txtnombre.Text = Convert.ToString(f("nombre"))
        txtdireccion.Text = Convert.ToString(f("direccion"))
        txtruc.Text = Convert.ToString(f("ruc"))
        txtdni.Text = Convert.ToString(f("dni"))
        txtcelular.Text = Convert.ToString(f("celular"))
        txtmail.Text = Convert.ToString(f("mail"))
        If Not f.IsNull("fecha_registro") Then fechar.Value = Convert.ToDateTime(f("fecha_registro"))
        If Not f.IsNull("fecha") Then fecha.Value = Convert.ToDateTime(f("fecha"))
    End Sub

    Private Sub buttonGuardar_Click(sender As Object, e As EventArgs) Handles buttonGuardar.Click
        If Not Validar() Then Return
        Try
            BD.Ejecutar(
                "INSERT INTO clientes (codigo, nombre, direccion, ruc, dni, celular, mail, fecha_registro, fecha) " &
                "VALUES (@codigo, @nombre, @direccion, @ruc, @dni, @celular, @mail, @registro, @fecha)",
                "@codigo", txtcodigo.Text.Trim(), "@nombre", txtnombre.Text.Trim(), "@direccion", txtdireccion.Text.Trim(),
                "@ruc", txtruc.Text.Trim(), "@dni", txtdni.Text.Trim(), "@celular", txtcelular.Text.Trim(),
                "@mail", txtmail.Text.Trim(), "@registro", fechar.Value.Date, "@fecha", fecha.Value.Date)
            Util.Informar("Datos guardados correctamente.", "Clientes")
            ActualizarDataGridView()
        Catch ex As Exception
            Util.Advertir("Error al guardar los datos." & vbCrLf & BD.MensajeError(ex), "Clientes")
        End Try
    End Sub

    Private Sub btnActualizar_Click(sender As Object, e As EventArgs) Handles BTNACTUALIZAR.Click
        If Not Validar() Then Return
        Try
            Dim filas As Integer = BD.Ejecutar(
                "UPDATE clientes SET nombre = @nombre, direccion = @direccion, ruc = @ruc, dni = @dni, celular = @celular, " &
                "mail = @mail, fecha_registro = @registro, fecha = @fecha WHERE codigo = @codigo",
                "@nombre", txtnombre.Text.Trim(), "@direccion", txtdireccion.Text.Trim(), "@ruc", txtruc.Text.Trim(),
                "@dni", txtdni.Text.Trim(), "@celular", txtcelular.Text.Trim(), "@mail", txtmail.Text.Trim(),
                "@registro", fechar.Value.Date, "@fecha", fecha.Value.Date, "@codigo", txtcodigo.Text.Trim())
            If filas = 0 AndAlso Convert.ToInt64(BD.Escalar("SELECT COUNT(*) FROM clientes WHERE codigo = @c", "@c", txtcodigo.Text.Trim())) = 0 Then
                Util.Advertir("No existe un cliente con ese código. Use ""Guardar"" para crearlo.", "Clientes")
                Return
            End If
            Util.Informar("Cliente actualizado correctamente.", "Clientes")
            ActualizarDataGridView()
        Catch ex As Exception
            Util.Advertir("Error al actualizar los datos del cliente." & vbCrLf & BD.MensajeError(ex), "Clientes")
        End Try
    End Sub

    Private Sub btnbuscar_Click(sender As Object, e As EventArgs) Handles btnbuscar.Click
        If txtcodigo.Text.Trim() = "" Then
            Util.Advertir("Por favor, ingresa un código para buscar.", "Clientes")
            Return
        End If
        Try
            MostrarCliente(txtcodigo.Text.Trim())
        Catch ex As Exception
            Util.Advertir("Error al buscar los datos del cliente." & vbCrLf & BD.MensajeError(ex), "Clientes")
        End Try
    End Sub

    Private Sub buttonEliminar_Click(sender As Object, e As EventArgs) Handles buttonEliminar.Click
        If DTCLIENTES.CurrentRow Is Nothing Then
            Util.Advertir("Por favor, selecciona una fila para eliminar.", "Clientes")
            Return
        End If
        Dim codigo As String = Convert.ToString(DTCLIENTES.CurrentRow.Cells(0).Value)
        Dim nombre As String = Convert.ToString(DTCLIENTES.CurrentRow.Cells(1).Value)
        If Not Util.Confirmar("¿Eliminar al cliente " & codigo & " - " & nombre & "?", "Clientes") Then Return
        Try
            Seguridad.ExigirAdministrador("eliminar clientes")
            BD.Ejecutar("DELETE FROM clientes WHERE codigo = @c", "@c", codigo)
            ActualizarDataGridView()
            Limpiar()
        Catch ex As Exception
            Util.Advertir("Error al eliminar el cliente." & vbCrLf & BD.MensajeError(ex), "Clientes")
        End Try
    End Sub

    Private Sub DTCLIENTES_CellClick(sender As Object, e As DataGridViewCellEventArgs) Handles DTCLIENTES.CellClick
        If e.RowIndex < 0 Then Return
        Try
            MostrarCliente(Convert.ToString(DTCLIENTES.Rows(e.RowIndex).Cells(0).Value))
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Clientes")
        End Try
    End Sub

    Private Sub Limpiar()
        txtcodigo.Text = ""
        txtcelular.Text = ""
        txtdireccion.Text = ""
        txtdni.Text = ""
        txtmail.Text = ""
        txtnombre.Text = ""
        txtruc.Text = ""
        fechar.Value = DateTime.Today
        fecha.Value = DateTime.Today
        txtcodigo.Focus()
    End Sub

    Private Sub buttonNuevo_Click(sender As Object, e As EventArgs) Handles buttonNuevo.Click
        Limpiar()
    End Sub

    Private Sub SoloNumeros_KeyPress(sender As Object, e As KeyPressEventArgs) Handles txtdni.KeyPress, txtcelular.KeyPress, txtruc.KeyPress
        If Not Char.IsDigit(e.KeyChar) AndAlso Not Char.IsControl(e.KeyChar) AndAlso e.KeyChar <> "-"c Then e.Handled = True
    End Sub

End Class
