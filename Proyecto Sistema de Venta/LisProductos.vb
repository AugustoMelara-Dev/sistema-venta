''' <summary>Listado de productos con su stock y precio.</summary>
Public Class ListaDeProductos

    Private Const Columnas As String =
        "SELECT codigo AS 'Código', descripcion AS 'Descripción', nombre AS 'Nombre', stock AS 'Stock', " &
        "stock_minimo AS 'Mínimo', precio AS 'Precio' FROM productos "

    Private Sub ListaDeProductosForm_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Util.PrepararGrilla(DataGridView1)
        CargarDatos("")
    End Sub

    Private Sub CargarDatos(condicion As String)
        Try
            DataGridView1.DataSource = BD.Consultar(Columnas & condicion & " ORDER BY descripcion")
            DataGridView1.Columns("Precio").DefaultCellStyle.Format = "N2"
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Lista de Productos")
        End Try
    End Sub

    ''' <summary>Rojo claro = agotado, amarillo = llegó al stock mínimo.</summary>
    Private Sub DataGridView1_DataBindingComplete(sender As Object, e As DataGridViewBindingCompleteEventArgs) Handles DataGridView1.DataBindingComplete
        For Each fila As DataGridViewRow In DataGridView1.Rows
            Dim stock As Integer = Convert.ToInt32(fila.Cells("Stock").Value)
            Dim minimo As Integer = Convert.ToInt32(fila.Cells("Mínimo").Value)
            If stock <= 0 Then
                fila.DefaultCellStyle.BackColor = Tema.FilaAgotada
            ElseIf stock <= minimo Then
                fila.DefaultCellStyle.BackColor = Tema.FilaBaja
            End If
        Next
    End Sub

    ''' <summary>Resalta el filtro que está aplicado.</summary>
    Private Sub Marcar(elegido As Button)
        For Each b As Button In New Button() {btnTodos, btnstock, btnagotadostock}
            Dim activo As Boolean = (b Is elegido)
            b.BackColor = If(activo, Tema.Acento, Color.White)
            b.ForeColor = If(activo, Color.White, Color.FromArgb(31, 41, 55))
            b.FlatAppearance.BorderSize = If(activo, 0, 1)
        Next
    End Sub

    Private Sub btnTodos_Click(sender As Object, e As EventArgs) Handles btnTodos.Click
        Marcar(btnTodos)
        CargarDatos("")
    End Sub

    Private Sub btnstock_Click(sender As Object, e As EventArgs) Handles btnstock.Click
        Marcar(btnstock)
        CargarDatos("WHERE stock > 0")
    End Sub

    Private Sub btnagotadostock_Click(sender As Object, e As EventArgs) Handles btnagotadostock.Click
        Marcar(btnagotadostock)
        CargarDatos("WHERE stock <= 0")
    End Sub

End Class
