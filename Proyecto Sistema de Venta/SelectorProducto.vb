''' <summary>
''' Ventana para buscar un producto por nombre y elegirlo de una lista.
''' Se arma por código (no tiene diseñador) porque solo es una caja de texto y una grilla.
''' </summary>
Public Class SelectorProducto
    Inherits Form

    Private ReadOnly _filtro As New TextBox()
    Private ReadOnly _grilla As New DataGridView()
    Private _codigo As String = Nothing

    Private Sub New(filtroInicial As String)
        SuspendLayout()
        Text = "Buscar producto"
        StartPosition = FormStartPosition.CenterParent
        ClientSize = New Size(760, 460)
        MinimizeBox = False
        ShowIcon = False
        ShowInTaskbar = False
        KeyPreview = True
        BackColor = Tema.Fondo
        Font = New Font("Segoe UI", 11.0F)
        Padding = New Padding(12)

        _filtro.Dock = DockStyle.Top
        _filtro.AccessibleName = "Buscar producto por código o nombre"
        _filtro.Text = filtroInicial

        _grilla.Dock = DockStyle.Fill
        _grilla.ReadOnly = True
        _grilla.AllowUserToAddRows = False
        _grilla.AllowUserToDeleteRows = False
        _grilla.RowHeadersVisible = False
        _grilla.MultiSelect = False
        _grilla.SelectionMode = DataGridViewSelectionMode.FullRowSelect
        _grilla.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        Tema.Grilla(_grilla)
        _grilla.AccessibleName = "Productos encontrados"

        Controls.Add(_grilla)
        Controls.Add(_filtro)
        ' Primero se escribe y después se elige: el Tab va del buscador a la lista.
        _filtro.TabIndex = 0
        _grilla.TabIndex = 1
        AutoScaleDimensions = New SizeF(96.0F, 96.0F)
        AutoScaleMode = AutoScaleMode.Dpi
        ResumeLayout(False)

        AddHandler _filtro.TextChanged, Sub(s As Object, e As EventArgs) Cargar()
        AddHandler _grilla.CellDoubleClick, Sub(s As Object, e As DataGridViewCellEventArgs) Aceptar()
        Cargar()
    End Sub

    Private Sub Cargar()
        Try
            Dim f As String = "%" & _filtro.Text.Trim() & "%"
            _grilla.DataSource = BD.Consultar(
                "SELECT codigo AS 'Código', descripcion AS 'Descripción', precio AS 'Precio', stock AS 'Stock' " &
                "FROM productos WHERE activo = 1 AND (descripcion LIKE @f OR nombre LIKE @f OR codigo LIKE @f OR codigo_barras LIKE @f) " &
                "ORDER BY descripcion LIMIT 200", "@f", f)
        Catch ex As Exception
            Ui.Mensaje(Me, BD.MensajeError(ex), "Buscar producto", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
    End Sub

    Private Sub Aceptar()
        If _grilla.CurrentRow Is Nothing Then Return
        _codigo = Convert.ToString(_grilla.CurrentRow.Cells(0).Value)
        DialogResult = System.Windows.Forms.DialogResult.OK
        Close()
    End Sub

    Protected Overrides Sub OnKeyDown(e As KeyEventArgs)
        MyBase.OnKeyDown(e)
        If e.KeyCode = Keys.Enter Then
            e.SuppressKeyPress = True
            Aceptar()
        ElseIf e.KeyCode = Keys.Escape Then
            Close()
        ElseIf (e.KeyCode = Keys.Down OrElse e.KeyCode = Keys.Up) AndAlso _filtro.Focused Then
            _grilla.Focus()
        End If
    End Sub

    ''' <summary>Muestra la ventana y devuelve el código elegido, o Nothing si se canceló.</summary>
    Public Shared Function Elegir(propietario As IWin32Window, Optional filtroInicial As String = "") As String
        Using f As New SelectorProducto(filtroInicial)
            If Ui.MostrarModal(f, propietario) = System.Windows.Forms.DialogResult.OK Then Return f._codigo
            Return Nothing
        End Using
    End Function

End Class
