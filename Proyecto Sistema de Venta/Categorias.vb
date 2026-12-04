Imports MySql.Data.MySqlClient

''' <summary>
''' Categorías de producto (en la base se llaman "genero"). El código se asigna solo
''' y no se muestra: para quien usa el programa, una categoría es solo su nombre.
''' </summary>
Public Class Categorias

    ''' <summary>Código de la categoría elegida en la lista ("" si es una nueva).</summary>
    Private _codigo As String = ""
    Private _nombreAnterior As String = ""

    Private Sub Categorias_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Util.PrepararGrilla(DataGridView1)
        Tema.SinSeleccionInicial(DataGridView1, Function() _codigo = "")
        buttonGuardar.Visible = Seguridad.Puede(Permiso.Inventario)
        buttonEliminar.Visible = Seguridad.Puede(Permiso.Inventario)
        txtnombre.ReadOnly = Not Seguridad.Puede(Permiso.Inventario)

        ' Sin campo de código: el nombre sube a su lugar y la tarjeta se achica.
        Dim delta As Integer = label12.Top - label4.Top
        label4.Visible = False
        txtcodigo.Visible = False
        For Each c As Control In New Control() {label12, txtnombre, buttonGuardar, buttonNuevo, buttonEliminar}
            c.Top -= delta
        Next
        PanelForm.Height -= delta
        If Not Seguridad.Puede(Permiso.Inventario) Then PanelForm.Height = txtnombre.Bottom + (txtnombre.Top - label12.Bottom) * 3
        CargarDatos()
        Limpiar()
    End Sub

    Private Sub CargarDatos()
        Try
            DataGridView1.DataSource = BD.Consultar(
                "SELECT g.codigo AS Codigo, g.nombre AS Categoría, COUNT(p.codigo) AS Productos " &
                "FROM genero g LEFT JOIN productos p ON p.genero = g.nombre AND p.activo = 1 GROUP BY g.codigo, g.nombre ORDER BY g.nombre")
            DataGridView1.Columns("Codigo").Visible = False
            DataGridView1.Columns("Categoría").FillWeight = 300
            Ui.ColumnasNumero(DataGridView1, "Productos")
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Categorías")
        End Try
    End Sub

    Private Sub Limpiar()
        _codigo = ""
        _nombreAnterior = ""
        txtnombre.Text = ""
        buttonGuardar.Text = "Agregar"
        buttonEliminar.Enabled = False
        DataGridView1.ClearSelection()
        txtnombre.Focus()
    End Sub

    Private Sub buttonGuardar_Click(sender As Object, e As EventArgs) Handles buttonGuardar.Click
        Dim nombre As String = txtnombre.Text.Trim()
        If nombre = "" Then
            Util.Advertir("Escriba el nombre de la categoría.", "Categorías")
            txtnombre.Focus()
            Return
        End If
        Try
            Seguridad.Exigir(Permiso.Inventario, "modificar categorías")
            Dim repetida As Long = Convert.ToInt64(BD.Escalar(
                "SELECT COUNT(*) FROM genero WHERE nombre = @n AND codigo <> @c", "@n", nombre, "@c", _codigo))
            If repetida > 0 Then
                Util.Advertir("Ya existe una categoría llamada """ & nombre & """.", "Categorías")
                Return
            End If

            If _codigo = "" Then
                BD.Ejecutar("INSERT INTO genero (codigo, nombre) VALUES (@c, @n)", "@c", Util.SiguienteCodigo("genero", "GN"), "@n", nombre)
            Else
                ' Los productos guardan el nombre de su categoría: al renombrarla se actualizan juntos.
                Using cn As MySqlConnection = BD.Abrir()
                    Using tx As MySqlTransaction = cn.BeginTransaction()
                        BD.EjecutarEn(cn, tx, "UPDATE genero SET nombre = @n WHERE codigo = @c", "@n", nombre, "@c", _codigo)
                        BD.EjecutarEn(cn, tx, "UPDATE productos SET genero = @n WHERE genero = @a", "@n", nombre, "@a", _nombreAnterior)
                        tx.Commit()
                    End Using
                End Using
            End If
            CargarDatos()
            Limpiar()
        Catch ex As Exception
            Util.Advertir("No se pudo guardar la categoría." & vbCrLf & BD.MensajeError(ex), "Categorías")
        End Try
    End Sub

    Private Sub buttonNuevo_Click(sender As Object, e As EventArgs) Handles buttonNuevo.Click
        Limpiar()
    End Sub

    Private Sub buttonEliminar_Click(sender As Object, e As EventArgs) Handles buttonEliminar.Click
        If _codigo = "" Then
            Util.Advertir("Elija en la lista la categoría que quiere eliminar.", "Categorías")
            Return
        End If
        Try
            Seguridad.Exigir(Permiso.Inventario, "eliminar categorías")
            Dim enUso As Long = Convert.ToInt64(BD.Escalar("SELECT COUNT(*) FROM productos WHERE genero = @n", "@n", _nombreAnterior))
            If enUso > 0 Then
                Util.Advertir("No se puede eliminar """ & _nombreAnterior & """ porque tiene " & enUso.ToString() &
                              If(enUso = 1, " producto.", " productos.") & " Cámbielos de categoría primero.", "Categorías")
                Return
            End If
            If Not Util.Confirmar("¿Eliminar la categoría “" & _nombreAnterior & "”?", "Categorías", "Eliminar categoría", True) Then Return
            BD.Ejecutar("DELETE FROM genero WHERE codigo = @c", "@c", _codigo)
            CargarDatos()
            Limpiar()
        Catch ex As Exception
            Util.Advertir("No se pudo eliminar la categoría." & vbCrLf & BD.MensajeError(ex), "Categorías")
        End Try
    End Sub

    Private Sub DataGridView1_CellClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellClick
        If e.RowIndex < 0 Then Return
        Dim fila As DataGridViewRow = DataGridView1.Rows(e.RowIndex)
        _codigo = Convert.ToString(fila.Cells("Codigo").Value)
        _nombreAnterior = Convert.ToString(fila.Cells("Categoría").Value)
        txtnombre.Text = _nombreAnterior
        buttonGuardar.Text = "Guardar cambios"
        buttonEliminar.Enabled = True
    End Sub

End Class
