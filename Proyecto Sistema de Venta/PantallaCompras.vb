''' <summary>
''' Compras: se elige el proveedor, se agregan los productos con su cantidad y su costo, y al
''' guardar entra el stock y se actualiza el costo promedio. Abajo, las compras recientes.
''' </summary>
Public Class PantallaCompras
    Inherits Form

    Private ReadOnly _proveedor As New ComboBox() With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 260}
    Private ReadOnly _factura As New TextBox() With {.Width = 150}
    Private ReadOnly _alCredito As New CheckBox() With {.Text = "Al crédito (queda en cuentas por pagar)", .AutoSize = True, .Margin = New Padding(6, 8, 0, 0)}
    Private ReadOnly _codigo As New TextBox() With {.Width = 200}
    Private ReadOnly _cantidad As New TextBox() With {.Width = 70, .Text = "1", .TextAlign = HorizontalAlignment.Right}
    Private ReadOnly _costo As New TextBox() With {.Width = 100, .TextAlign = HorizontalAlignment.Right}
    Private ReadOnly _lineas As New DataTable()
    Private ReadOnly _gLineas As DataGridView
    Private ReadOnly _gCompras As DataGridView
    Private ReadOnly _total As Label

    Public Sub New()
        Ui.IniciarPantalla(Me)
        Text = "Compras"
        Dim titulo As Label = Ui.Titulo("Compras")
        Dim sub1 As Label = Ui.Etiqueta("Mercadería recibida de proveedores: suma el stock y actualiza el costo promedio de cada producto.", True, 9.5F)
        sub1.Dock = DockStyle.Top : sub1.Height = 22

        For Each t As TextBox In {_factura, _codigo, _cantidad, _costo}
            t.Font = New Font("Segoe UI", 10.5F)
            t.Margin = New Padding(0, 4, 10, 0)
        Next
        _proveedor.Font = New Font("Segoe UI", 10.5F)
        _proveedor.Margin = New Padding(0, 4, 6, 0)
        _proveedor.AccessibleName = "Proveedor"
        _factura.AccessibleName = "Número de factura del proveedor"
        _codigo.AccessibleName = "Código o código de barras"
        _cantidad.AccessibleName = "Cantidad"
        _costo.AccessibleName = "Costo por unidad"

        Dim btnProveedor As Button = Ui.Boton("Nuevo proveedor…", Ui.EstiloBoton.Secundario, Tema.IcoAgregar, 160)
        AddHandler btnProveedor.Click, AddressOf NuevoProveedor
        Dim fila1 As FlowLayoutPanel = Ui.Fila(42, Rotulo("Proveedor"), _proveedor, btnProveedor, Rotulo("Factura N°"), _factura, _alCredito)

        Dim agregar As Button = Ui.Boton("Agregar", Ui.EstiloBoton.Primario, Tema.IcoAgregar, 110)
        AddHandler agregar.Click, AddressOf AgregarLinea
        Dim buscar As Button = Ui.Boton("Buscar…", Ui.EstiloBoton.Secundario, Tema.IcoBuscar, 110)
        AddHandler buscar.Click, Sub()
                                     Dim elegido As String = SelectorProducto.Elegir(Me, _codigo.Text.Trim())
                                     If elegido IsNot Nothing Then
                                         _codigo.Text = elegido
                                         PonerCostoActual()
                                         _cantidad.Focus()
                                     End If
                                 End Sub
        For Each t As TextBox In {_codigo, _cantidad, _costo}
            AddHandler t.KeyDown, Sub(s As Object, e As KeyEventArgs)
                                      If e.KeyCode <> Keys.Enter Then Return
                                      e.SuppressKeyPress = True
                                      If s Is _codigo Then
                                          PonerCostoActual()
                                          _cantidad.Focus()
                                          _cantidad.SelectAll()
                                      ElseIf s Is _cantidad Then
                                          _costo.Focus()
                                          _costo.SelectAll()
                                      Else
                                          AgregarLinea(s, EventArgs.Empty)
                                      End If
                                  End Sub
        Next
        Dim fila2 As FlowLayoutPanel = Ui.Fila(42, Rotulo("Producto"), _codigo, buscar, Rotulo("Cantidad"), _cantidad, Rotulo("Costo c/u"), _costo, agregar)

        _lineas.Columns.Add("Código", GetType(String))
        _lineas.Columns.Add("Producto", GetType(String))
        _lineas.Columns.Add("Cantidad", GetType(Decimal))
        _lineas.Columns.Add("Costo", GetType(Decimal))
        _lineas.Columns.Add("Importe", GetType(Decimal), "Cantidad * Costo")
        _gLineas = Ui.Grilla()
        _gLineas.ReadOnly = False
        _gLineas.DataSource = _lineas
        Tema.MensajeVacia(_gLineas, "Agregue los productos de la factura del proveedor.")
        AddHandler _gLineas.DataBindingComplete, Sub(s As Object, e As DataGridViewBindingCompleteEventArgs)
                                                     For Each c As DataGridViewColumn In _gLineas.Columns
                                                         c.ReadOnly = Not (c.Name = "Cantidad" OrElse c.Name = "Costo")
                                                     Next
                                                     Ui.ColumnasDinero(_gLineas, "Costo", "Importe")
                                                     Ui.ColumnasNumero(_gLineas, "Cantidad")
                                                 End Sub
        AddHandler _gLineas.CellEndEdit, Sub(s As Object, e As DataGridViewCellEventArgs) ActualizarTotal()
        AddHandler _gLineas.DataError, Sub(s As Object, e As DataGridViewDataErrorEventArgs)
                                           e.Cancel = False
                                           _gLineas.CancelEdit()
                                       End Sub

        Dim quitar As Button = Ui.Boton("Quitar línea", Ui.EstiloBoton.Secundario, Tema.IcoQuitar, 140)
        AddHandler quitar.Click, Sub()
                                     If _gLineas.CurrentRow Is Nothing OrElse _gLineas.CurrentRow.Index >= _lineas.Rows.Count Then Return
                                     _lineas.Rows.RemoveAt(_gLineas.CurrentRow.Index)
                                     ActualizarTotal()
                                 End Sub
        Dim guardar As Button = Ui.Boton("Guardar compra", Ui.EstiloBoton.Exito, Tema.IcoGuardar, 170)
        AddHandler guardar.Click, AddressOf GuardarCompra
        _total = Ui.Etiqueta("Total: " & ImpresorTicket.Dinero(0D), False, 12.0F, True)
        _total.AutoSize = True
        _total.Margin = New Padding(0, 6, 16, 0)
        Dim acciones As New FlowLayoutPanel() With {.Dock = DockStyle.Bottom, .Height = 46, .FlowDirection = FlowDirection.RightToLeft,
                                                    .Padding = New Padding(0, 8, 0, 0)}
        guardar.Margin = New Padding(0)
        acciones.Controls.Add(guardar)
        acciones.Controls.Add(_total)
        acciones.Controls.Add(quitar)

        Dim tLineas As Panel = Ui.Tarjeta()
        tLineas.Dock = DockStyle.Fill
        tLineas.Controls.Add(_gLineas)
        tLineas.Controls.Add(acciones)

        ' ---- Compras recientes
        _gCompras = Ui.Grilla()
        Tema.MensajeVacia(_gCompras, "No hay compras en los últimos 30 días.")
        Dim anular As Button = Ui.Boton("Anular compra", Ui.EstiloBoton.Peligro, Tema.IcoAnular, 150)
        AddHandler anular.Click, AddressOf AnularCompra
        Dim tituloRecientes As Label = Ui.Etiqueta("Compras de los últimos 30 días", False, 10.5F, True)
        tituloRecientes.Dock = DockStyle.Fill
        Dim cabecera As New Panel() With {.Dock = DockStyle.Top, .Height = 38}
        Dim porPagar As Button = Ui.Boton("Cuentas por pagar…", Ui.EstiloBoton.Secundario, 0, 180)
        AddHandler porPagar.Click, Sub()
                                       DialogoCuentasPorPagar.Mostrar(Me)
                                   End Sub
        Dim derecha As New FlowLayoutPanel() With {.Dock = DockStyle.Right, .Width = 350, .FlowDirection = FlowDirection.RightToLeft}
        anular.Margin = New Padding(0)
        porPagar.Margin = New Padding(0, 0, 10, 0)
        derecha.Controls.Add(anular)
        derecha.Controls.Add(porPagar)
        cabecera.Controls.Add(tituloRecientes)
        cabecera.Controls.Add(derecha)
        Dim tCompras As Panel = Ui.Tarjeta()
        tCompras.Dock = DockStyle.Bottom
        tCompras.Height = 230
        tCompras.Controls.Add(_gCompras)
        tCompras.Controls.Add(cabecera)

        Dim cuerpo As New Panel() With {.Dock = DockStyle.Fill}
        cuerpo.Controls.Add(tLineas)
        cuerpo.Controls.Add(Ui.Espacio(12, DockStyle.Bottom))
        cuerpo.Controls.Add(tCompras)

        Controls.Add(cuerpo)
        Controls.Add(fila2)
        Controls.Add(fila1)
        Controls.Add(Ui.Espacio(8))
        Controls.Add(sub1)
        Controls.Add(titulo)
        Ui.TerminarPantalla(Me)
    End Sub

    Private Shared Function Rotulo(texto As String) As Label
        Dim l As Label = Ui.Etiqueta(texto, True, 9.5F)
        l.AutoSize = True
        l.Margin = New Padding(0, 9, 6, 0)
        Return l
    End Function

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        CargarProveedores()
        CargarCompras()
        _codigo.Focus()
    End Sub

    Private Sub CargarProveedores(Optional elegir As Integer = 0)
        Try
            Dim t As DataTable = Proveedores.Lista()
            _proveedor.DisplayMember = "nombre"
            _proveedor.ValueMember = "id"
            _proveedor.DataSource = t
            If elegir > 0 Then _proveedor.SelectedValue = elegir
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Compras")
        End Try
    End Sub

    Private Sub CargarCompras()
        Try
            _gCompras.DataSource = Compras.Lista(DateTime.Today.AddDays(-30), DateTime.Today)
            Ui.ColumnasDinero(_gCompras, "Total")
            _gCompras.Columns("Fecha").DefaultCellStyle.Format = "dd/MM/yyyy HH:mm"
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Compras")
        End Try
    End Sub

    Private Sub NuevoProveedor(sender As Object, e As EventArgs)
        Dim nombre As String = Ui.PedirTexto(Me, "Nuevo proveedor", "Nombre del proveedor", 150)
        If nombre Is Nothing Then Return
        Dim rtn As String = Ui.PedirTexto(Me, "Nuevo proveedor", "RTN del proveedor (puede dejarlo en blanco)", 30)
        If rtn Is Nothing Then Return
        Try
            CargarProveedores(Proveedores.Guardar(0, nombre, rtn, "", ""))
        Catch ex As Exception
            Util.Advertir("No se guardó el proveedor." & vbCrLf & BD.MensajeError(ex), "Compras")
        End Try
    End Sub

    ''' <summary>Propone el costo actual del producto (el usuario lo cambia por el de la factura).</summary>
    Private Sub PonerCostoActual()
        If _codigo.Text.Trim() = "" Then Return
        Try
            Dim p As DataRow = Catalogo.BuscarParaVender(_codigo.Text.Trim())
            If p Is Nothing Then Return
            _codigo.Text = Convert.ToString(p("codigo"))
            Dim costo As Object = BD.Escalar("SELECT costo FROM productos WHERE codigo = @c", "@c", _codigo.Text)
            If costo IsNot Nothing AndAlso Convert.ToDecimal(costo) > 0D Then _costo.Text = Convert.ToDecimal(costo).ToString("0.00")
        Catch ex As Exception
            BD.Registrar(ex)
        End Try
    End Sub

    Private Sub AgregarLinea(sender As Object, e As EventArgs)
        Dim texto As String = _codigo.Text.Trim()
        If texto = "" Then
            _codigo.Focus()
            Return
        End If
        Dim cantidad As Decimal, costo As Decimal
        If Not Cantidades.Leer(_cantidad.Text, cantidad) OrElse cantidad <= 0D Then
            Util.Advertir("Escriba una cantidad mayor que cero (por ejemplo 12, o 2.5 si se compra por peso).", "Compras")
            _cantidad.Focus()
            Return
        End If
        If Not Util.LeerDecimal(_costo.Text, costo) OrElse costo < 0D Then
            Util.Advertir("Escriba el costo por unidad que dice la factura (sin ISV), por ejemplo 18.50", "Compras")
            _costo.Focus()
            Return
        End If
        Try
            Dim p As DataRow = Catalogo.BuscarParaVender(texto)
            If p Is Nothing Then
                Util.Advertir("No existe un producto con el código " & texto & ". Créelo primero en Productos.", "Compras")
                Return
            End If
            If Not Convert.ToBoolean(p("controla_stock")) Then
                Util.Advertir(Convert.ToString(p("descripcion")) & " es un servicio: no lleva stock.", "Compras")
                Return
            End If
            If Not Convert.ToBoolean(p("fraccionable")) AndAlso Not Cantidades.EsEntera(cantidad) Then
                Util.Advertir(Convert.ToString(p("descripcion")) & " se maneja por unidades enteras.", "Compras")
                Return
            End If
            Dim codigo As String = Convert.ToString(p("codigo"))
            Dim fila As DataRow = _lineas.Rows.Cast(Of DataRow)().FirstOrDefault(Function(f) String.Equals(Convert.ToString(f("Código")), codigo, StringComparison.OrdinalIgnoreCase))
            If fila Is Nothing Then
                _lineas.Rows.Add(codigo, Convert.ToString(p("descripcion")), cantidad, costo)
            Else
                fila("Cantidad") = Convert.ToDecimal(fila("Cantidad")) + cantidad
                fila("Costo") = costo
            End If
            ActualizarTotal()
            _codigo.Clear()
            _cantidad.Text = "1"
            _costo.Clear()
            _codigo.Focus()
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Compras")
        End Try
    End Sub

    Private Sub ActualizarTotal()
        Dim total As Decimal = 0D
        For Each f As DataRow In _lineas.Rows
            If Not f.IsNull("Importe") Then total += Convert.ToDecimal(f("Importe"))
        Next
        _total.Text = "Total: " & ImpresorTicket.Dinero(total)
    End Sub

    Private Sub GuardarCompra(sender As Object, e As EventArgs)
        If _lineas.Rows.Count = 0 Then
            Util.Advertir("Agregue los productos de la compra.", "Compras")
            Return
        End If
        If _proveedor.SelectedValue Is Nothing Then
            Util.Advertir("Elija el proveedor (o cree uno con Nuevo proveedor…).", "Compras")
            Return
        End If
        Dim lineas As New List(Of LineaCompra)()
        For Each f As DataRow In _lineas.Rows
            lineas.Add(New LineaCompra(Convert.ToString(f("Código")), If(f.IsNull("Cantidad"), 0D, Convert.ToDecimal(f("Cantidad"))),
                                       If(f.IsNull("Costo"), 0D, Convert.ToDecimal(f("Costo")))))
        Next
        Try
            Dim numero As Integer = Compras.Registrar(Convert.ToInt32(_proveedor.SelectedValue), _factura.Text, lineas, "", _alCredito.Checked)
            _lineas.Rows.Clear()
            _factura.Clear()
            _alCredito.Checked = False
            ActualizarTotal()
            CargarCompras()
            Util.Informar("Compra N° " & numero & " guardada. El stock y el costo de los productos ya están actualizados.", "Compras")
        Catch ex As Exception
            Util.Advertir("No se guardó la compra." & vbCrLf & BD.MensajeError(ex), "Compras")
        End Try
    End Sub

    Private Sub AnularCompra(sender As Object, e As EventArgs)
        If _gCompras.CurrentRow Is Nothing Then
            Util.Advertir("Elija la compra que quiere anular.", "Compras")
            Return
        End If
        Dim numero As Integer = Convert.ToInt32(_gCompras.CurrentRow.Cells("N°").Value)
        Dim motivo As String = Ui.PedirTexto(Me, "Anular compra N° " & numero, "Motivo (por ejemplo: se registró dos veces)", 255)
        If String.IsNullOrWhiteSpace(motivo) Then Return
        Try
            Compras.Anular(numero, motivo)
            CargarCompras()
        Catch ex As Exception
            Util.Advertir("No se anuló la compra." & vbCrLf & BD.MensajeError(ex), "Compras")
        End Try
    End Sub

End Class
