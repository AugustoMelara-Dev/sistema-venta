''' <summary>
''' Clientes. El código se asigna solo y la fecha de registro se guarda sola;
''' un solo botón "Guardar" crea o actualiza según el cliente esté en la lista o no.
''' </summary>
Public Class Clientes

    ''' <summary>True si el formulario muestra un cliente que ya existe.</summary>
    Private _editando As Boolean = False

    Private Sub Clientes_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Util.PrepararGrilla(DTCLIENTES)
        Tema.SinSeleccionInicial(DTCLIENTES, Function() Not _editando)
        _buscador = Ui.Buscador(DTCLIENTES, AyudaBuscar, "Nombre", "RTN", "Celular", "Correo", "Código")
        Ui.BuscarEnBase(_buscador, Sub(texto As String)
                                       If _muchos Then ActualizarDataGridView()
                                   End Sub)
        AcomodarFormulario()
        ActualizarDataGridView()
        Limpiar()
    End Sub

    ''' <summary>Quita del formulario lo que el sistema ya resuelve solo (código y fechas).</summary>
    Private Sub AcomodarFormulario()
        txtcodigo.ReadOnly = True
        txtcodigo.TabStop = False
        btnbuscar.Visible = False
        txtcodigo.Width = btnbuscar.Right - txtcodigo.Left

        Dim delta As Integer = buttonGuardar.Top - Label2.Top
        For Each c As Control In New Control() {Label2, fechar, Label3, fecha}
            c.Visible = False
        Next
        For Each c As Control In New Control() {buttonGuardar, BTNACTUALIZAR, buttonNuevo, buttonEliminar}
            c.Top -= delta
        Next
        PanelForm.Height -= delta

        ' Exonerados del ISV (orden de compra exenta, constancia o registro): al venderles se pide el número.
        Dim alto As Integer = CInt(Math.Round(30 * DeviceDpi / 96.0))
        _chkExento = New CheckBox() With {.Text = "Cliente exento de ISV", .AutoSize = False,
                                          .Width = txtmail.Right - txtcelular.Left, .Height = alto, .Left = txtcelular.Left, .Top = txtmail.Bottom + alto \ 4,
                                          .Font = txtmail.Font, .TabIndex = txtmail.TabIndex + 1}
        txtmail.Parent.Controls.Add(_chkExento)
        _chkExento.AccessibleDescription = "Con orden de compra exenta, constancia o registro de exonerado"
        Dim ayuda As New ToolTip()
        ayuda.SetToolTip(_chkExento, "Con orden de compra exenta, constancia o registro de exonerado: al venderle se pide el número.")
        AddHandler Me.Disposed, Sub(s As Object, ev As EventArgs) ayuda.Dispose()
        For Each c As Control In New Control() {buttonGuardar, BTNACTUALIZAR, buttonNuevo, buttonEliminar}
            c.Top += alto
        Next
        PanelForm.Height += alto

        BTNACTUALIZAR.Visible = False
        buttonGuardar.Text = "Guardar"
        buttonNuevo.Text = "Nuevo"
        buttonNuevo.Location = BTNACTUALIZAR.Location
        buttonEliminar.SetBounds(buttonGuardar.Left, buttonEliminar.Top, BTNACTUALIZAR.Right - buttonGuardar.Left, buttonEliminar.Height)
        ' Se decide con los permisos: Visible vale False mientras el formulario no se muestra (H-002).
        Dim puedeEliminar As Boolean = Seguridad.Puede(Permiso.EliminarClientes)
        buttonEliminar.Visible = puedeEliminar
        If Not puedeEliminar Then PanelForm.Height -= (buttonEliminar.Bottom - buttonNuevo.Bottom)
        _ultimoBoton = If(puedeEliminar, CType(buttonEliminar, Control), buttonNuevo)
        ' Espacio entre filas de botones: Nuevo ya subió a la fila de Guardar, Eliminar sigue en la segunda.
        _separacion = buttonEliminar.Top - buttonGuardar.Bottom

        ' Crédito: límite, estado de cuenta y abonos (debajo de los demás botones).
        If Seguridad.Puede(Permiso.Credito) OrElse Seguridad.Puede(Permiso.Vender) Then
            Dim ultimo As Control = _ultimoBoton
            Dim separacion As Integer = _separacion
            Dim btnCredito As Button = Ui.Boton("Crédito y abonos…", Ui.EstiloBoton.Secundario, 0, BTNACTUALIZAR.Right - buttonGuardar.Left)
            btnCredito.SetBounds(buttonGuardar.Left, ultimo.Bottom + separacion, BTNACTUALIZAR.Right - buttonGuardar.Left, buttonGuardar.Height)
            ultimo.Parent.Controls.Add(btnCredito)
            PanelForm.Height += btnCredito.Height + separacion
            _ultimoBoton = btnCredito
            AddHandler btnCredito.Click, AddressOf AbrirCredito
        End If

        ' Listas de precio (Mayorista, Distribuidor...): quien maneja el inventario.
        If Seguridad.Puede(Permiso.Inventario) Then
            Dim ultimo As Control = _ultimoBoton
            Dim separacion As Integer = _separacion
            Dim btnListas As Button = Ui.Boton("Lista de precios…", Ui.EstiloBoton.Secundario, 0, BTNACTUALIZAR.Right - buttonGuardar.Left)
            btnListas.SetBounds(buttonGuardar.Left, ultimo.Bottom + separacion, BTNACTUALIZAR.Right - buttonGuardar.Left, buttonGuardar.Height)
            ultimo.Parent.Controls.Add(btnListas)
            PanelForm.Height += btnListas.Height + separacion
            AddHandler btnListas.Click, AddressOf AbrirListas
        End If
    End Sub

    ''' <summary>El botón más bajo del formulario, para poner otro debajo.</summary>
    Private _ultimoBoton As Control
    Private _separacion As Integer

    Private Sub AbrirListas(sender As Object, e As EventArgs)
        DialogoListasPrecio.Mostrar(Me, If(_editando, txtcodigo.Text.Trim(), ""), txtnombre.Text.Trim())
        ActualizarDataGridView()
    End Sub

    Private Sub AbrirCredito(sender As Object, e As EventArgs)
        If Not _editando OrElse txtcodigo.Text.Trim() = "" Then
            Util.Advertir("Elija primero un cliente de la lista.", "Crédito")
            Return
        End If
        DialogoCredito.Mostrar(Me, txtcodigo.Text.Trim(), txtnombre.Text.Trim())
    End Sub

    Private Const AyudaBuscar As String = "Buscar por nombre, RTN, celular o correo"
    Private _buscador As TextBox
    ''' <summary>True si hay más clientes de los que la lista trae de una vez: el buscador consulta la base.</summary>
    Private _muchos As Boolean

    Private Sub ActualizarDataGridView()
        Try
            Dim filtro As String = If(_muchos AndAlso _buscador IsNot Nothing, _buscador.Text.Trim(), "")
            Dim t As DataTable = BD.Consultar(
                "SELECT c.codigo AS 'Código', c.nombre AS 'Nombre', c.ruc AS 'RTN', c.celular AS 'Celular', c.mail AS 'Correo', IFNULL(l.nombre, '') AS 'Lista' " &
                "FROM clientes c LEFT JOIN listas_precio l ON l.id = c.lista_id WHERE 1 = 1" & Ui.CondicionBuscar(filtro, "c.codigo", "c.nombre", "c.ruc", "c.celular", "c.mail") &
                " ORDER BY c.nombre LIMIT " & (Ui.FilasMaximas + 1), "@buscar", Ui.PatronBuscar(filtro))
            Dim hayMas As Boolean = t.Rows.Count > Ui.FilasMaximas
            If hayMas Then t.Rows.RemoveAt(t.Rows.Count - 1)
            If filtro = "" Then _muchos = hayMas
            If _buscador IsNot Nothing Then
                Ui.PonerAyuda(_buscador, If(_muchos, "Se muestran los primeros " & Ui.FilasMaximas.ToString("N0") & " clientes: escriba para buscar entre todos", AyudaBuscar))
            End If
            DTCLIENTES.DataSource = t
            DTCLIENTES.Columns("Código").FillWeight = 60
            DTCLIENTES.Columns("Nombre").FillWeight = 170
            DTCLIENTES.Columns("Correo").FillWeight = 160
        Catch ex As Exception
            Util.Advertir("No se pudieron cargar los clientes." & vbCrLf & BD.MensajeError(ex), "Clientes")
        End Try
    End Sub

    Private Sub MostrarCliente(codigo As String)
        Dim t As DataTable = BD.Consultar("SELECT * FROM clientes WHERE codigo = @c", "@c", codigo)
        If t.Rows.Count = 0 Then Return
        Dim f As DataRow = t.Rows(0)
        txtcodigo.Text = Convert.ToString(f("codigo"))
        txtnombre.Text = Convert.ToString(f("nombre"))
        txtdireccion.Text = Convert.ToString(f("direccion"))
        txtruc.Text = Convert.ToString(f("ruc"))
        txtdni.Text = Convert.ToString(f("dni"))
        txtcelular.Text = Convert.ToString(f("celular"))
        txtmail.Text = Convert.ToString(f("mail"))
        _chkExento.Checked = Convert.ToBoolean(f("exento"))
        _editando = True
    End Sub

    Private Sub buttonGuardar_Click(sender As Object, e As EventArgs) Handles buttonGuardar.Click
        If txtnombre.Text.Trim() = "" Then
            Util.Advertir("Escriba el nombre del cliente.", "Clientes")
            txtnombre.Focus()
            Return
        End If
        Dim rtn As String = txtruc.Text.Trim()
        If rtn <> "" Then
            Try
                ' Con facturación fiscal, un RTN mal escrito haría rechazar la factura al cobrar.
                Dim proveedor As IProveedorFiscal = Fiscal.Proveedor()
                If proveedor IsNot Nothing AndAlso Not proveedor.IdentificacionValida(rtn) Then
                    Util.Advertir("El RTN debe tener 14 dígitos (sin guiones). Revíselo o déjelo vacío.", "Clientes")
                    txtruc.Focus()
                    Return
                End If
            Catch ex As MySqlConnector.MySqlException
                BD.Registrar(ex)
            End Try
        End If
        Try
            If _editando Then
                BD.Ejecutar(
                    "UPDATE clientes SET nombre = @nombre, direccion = @direccion, ruc = @ruc, dni = @dni, celular = @celular, mail = @mail, " &
                    "exento = @exento WHERE codigo = @codigo", "@exento", If(_chkExento.Checked, 1, 0),
                    "@nombre", txtnombre.Text.Trim(), "@direccion", txtdireccion.Text.Trim(), "@ruc", txtruc.Text.Trim(),
                    "@dni", txtdni.Text.Trim(), "@celular", txtcelular.Text.Trim(), "@mail", txtmail.Text.Trim(), "@codigo", txtcodigo.Text)
            Else
                txtcodigo.Text = Util.SiguienteCodigo("clientes", "CL")
                BD.Ejecutar(
                    "INSERT INTO clientes (codigo, nombre, direccion, ruc, dni, celular, mail, exento, fecha_registro, fecha) " &
                    "VALUES (@codigo, @nombre, @direccion, @ruc, @dni, @celular, @mail, @exento, CURDATE(), CURDATE())",
                    "@exento", If(_chkExento.Checked, 1, 0),
                    "@codigo", txtcodigo.Text, "@nombre", txtnombre.Text.Trim(), "@direccion", txtdireccion.Text.Trim(),
                    "@ruc", txtruc.Text.Trim(), "@dni", txtdni.Text.Trim(), "@celular", txtcelular.Text.Trim(), "@mail", txtmail.Text.Trim())
                _editando = True
            End If
            ActualizarDataGridView()
            SeleccionarEnLista(txtcodigo.Text)
        Catch ex As Exception
            Util.Advertir("No se pudo guardar el cliente." & vbCrLf & BD.MensajeError(ex), "Clientes")
        End Try
    End Sub

    Private Sub SeleccionarEnLista(codigo As String)
        For Each fila As DataGridViewRow In DTCLIENTES.Rows
            If Convert.ToString(fila.Cells("Código").Value) = codigo Then
                DTCLIENTES.CurrentCell = fila.Cells("Nombre")
                Return
            End If
        Next
    End Sub

    Private Sub buttonEliminar_Click(sender As Object, e As EventArgs) Handles buttonEliminar.Click
        If Not _editando Then
            Util.Advertir("Elija en la lista el cliente que quiere eliminar.", "Clientes")
            Return
        End If
        If Not Util.Confirmar("¿Eliminar al cliente “" & txtnombre.Text.Trim() & "”?", "Clientes", "Eliminar cliente", True) Then Return
        Try
            Seguridad.Exigir(Permiso.EliminarClientes, "eliminar clientes")
            BD.Ejecutar("DELETE FROM clientes WHERE codigo = @c", "@c", txtcodigo.Text)
            ActualizarDataGridView()
            Limpiar()
        Catch ex As Exception
            Util.Advertir("No se pudo eliminar el cliente." & vbCrLf & BD.MensajeError(ex), "Clientes")
        End Try
    End Sub

    Private Sub DTCLIENTES_CellClick(sender As Object, e As DataGridViewCellEventArgs) Handles DTCLIENTES.CellClick
        If e.RowIndex < 0 Then Return
        Try
            MostrarCliente(Convert.ToString(DTCLIENTES.Rows(e.RowIndex).Cells("Código").Value))
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Clientes")
        End Try
    End Sub

    Private _chkExento As CheckBox

    Private Sub Limpiar()
        _editando = False
        For Each t As TextBox In New TextBox() {txtcelular, txtdireccion, txtdni, txtmail, txtnombre, txtruc}
            t.Text = ""
        Next
        If _chkExento IsNot Nothing Then _chkExento.Checked = False
        Try
            txtcodigo.Text = Util.SiguienteCodigo("clientes", "CL")
        Catch ex As Exception
            txtcodigo.Text = ""
        End Try
        DTCLIENTES.ClearSelection()
        txtnombre.Focus()
    End Sub

    Private Sub buttonNuevo_Click(sender As Object, e As EventArgs) Handles buttonNuevo.Click
        Limpiar()
    End Sub

    Private Sub SoloNumeros_KeyPress(sender As Object, e As KeyPressEventArgs) Handles txtdni.KeyPress, txtcelular.KeyPress, txtruc.KeyPress
        If Not Char.IsDigit(e.KeyChar) AndAlso Not Char.IsControl(e.KeyChar) AndAlso e.KeyChar <> "-"c Then e.Handled = True
    End Sub

End Class
