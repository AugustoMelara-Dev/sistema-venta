''' <summary>Mantenimiento de géneros (categorías de producto).</summary>
Public Class Categorias

    Private Sub Categorias_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Util.PrepararGrilla(DataGridView1)
        buttonGuardar.Visible = Seguridad.EsAdministrador
        buttonEliminar.Visible = Seguridad.EsAdministrador
        CargarDatos()
    End Sub

    Private Sub CargarDatos()
        Try
            DataGridView1.DataSource = BD.Consultar("SELECT codigo AS 'Código', nombre AS 'Nombre' FROM genero ORDER BY codigo")
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Género")
        End Try
    End Sub

    Private Sub buttonGuardar_Click(sender As Object, e As EventArgs) Handles buttonGuardar.Click
        Dim codigo As String = txtcodigo.Text.Trim()
        Dim nombre As String = txtnombre.Text.Trim()
        If codigo = "" OrElse nombre = "" Then
            Util.Advertir("Escriba el código y el nombre del género.", "Género")
            Return
        End If
        Try
            Seguridad.ExigirAdministrador("modificar categorías")
            ' Si el código ya existe se actualiza el nombre.
            BD.Ejecutar("INSERT INTO genero (codigo, nombre) VALUES (@c, @n) ON DUPLICATE KEY UPDATE nombre = @n", "@c", codigo, "@n", nombre)
            Util.Informar("Género guardado correctamente.", "Género")
            CargarDatos()
        Catch ex As Exception
            Util.Advertir("Error al guardar el género." & vbCrLf & BD.MensajeError(ex), "Género")
        End Try
    End Sub

    Private Sub buttonNuevo_Click(sender As Object, e As EventArgs) Handles buttonNuevo.Click
        txtcodigo.Text = ""
        txtnombre.Text = ""
        txtcodigo.Focus()
    End Sub

    Private Sub buttonEliminar_Click(sender As Object, e As EventArgs) Handles buttonEliminar.Click
        If DataGridView1.CurrentRow Is Nothing Then
            Util.Advertir("Seleccione el género que quiere eliminar.", "Género")
            Return
        End If
        Dim codigo As String = Convert.ToString(DataGridView1.CurrentRow.Cells(0).Value)
        Dim nombre As String = Convert.ToString(DataGridView1.CurrentRow.Cells(1).Value)
        Try
            Seguridad.ExigirAdministrador("eliminar categorías")
            Dim enUso As Long = Convert.ToInt64(BD.Escalar("SELECT COUNT(*) FROM productos WHERE genero = @n", "@n", nombre))
            If enUso > 0 Then
                Util.Advertir("No se puede eliminar: hay " & enUso.ToString() & " producto(s) con el género """ & nombre & """.", "Género")
                Return
            End If
            If Not Util.Confirmar("¿Eliminar el género " & nombre & "?", "Género") Then Return
            BD.Ejecutar("DELETE FROM genero WHERE codigo = @c", "@c", codigo)
            CargarDatos()
        Catch ex As Exception
            Util.Advertir("Error al eliminar el género." & vbCrLf & BD.MensajeError(ex), "Género")
        End Try
    End Sub

    Private Sub DataGridView1_CellClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellClick
        If e.RowIndex < 0 Then Return
        txtcodigo.Text = Convert.ToString(DataGridView1.Rows(e.RowIndex).Cells(0).Value)
        txtnombre.Text = Convert.ToString(DataGridView1.Rows(e.RowIndex).Cells(1).Value)
    End Sub

End Class
