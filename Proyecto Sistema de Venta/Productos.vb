''' <summary>
''' Mantenimiento de productos (inventario). El campo "Código de barras" se puede llenar
''' con el lector USB o con el celular; con ese código se vende luego en la pantalla de Ventas.
''' </summary>
Public Class Productos

    ''' <summary>True si el formulario muestra un producto que ya existe (Guardar actualiza).</summary>
    Private _editando As Boolean = False

    ''' <summary>Tipo de impuesto del producto; se crea aquí para no tocar el diseñador.</summary>
    Private ReadOnly cmbImpuesto As New ComboBox() With {.DropDownStyle = ComboBoxStyle.DropDownList}

    Private Sub Productos_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Util.PrepararGrilla(DataGridView1)
        Tema.SinSeleccionInicial(DataGridView1, Function() Not _editando)
        _buscador = Ui.Buscador(DataGridView1, AyudaBuscar, "Código", "Código de barras", "Descripción", "Nombre", "Género")
        Ui.BuscarEnBase(_buscador, Sub(texto As String)
                                       If _catalogoGrande Then CargarDatos()
                                   End Sub)
        ' Un solo "Guardar" crea o actualiza; "Nuevo" deja el formulario en blanco.
        BTNACTUALIZAR.Visible = False
        buttonGuardar.Text = "Guardar"
        buttonNuevo.Text = "Nuevo"
        buttonNuevo.Location = BTNACTUALIZAR.Location
        buttonEliminar.SetBounds(buttonGuardar.Left, buttonEliminar.Top, BTNACTUALIZAR.Right - buttonGuardar.Left, buttonEliminar.Height)
        ' Los empleados consultan productos e imprimen etiquetas, pero no cambian precios ni stock.
        Dim admin As Boolean = Seguridad.Puede(Permiso.Inventario)
        buttonGuardar.Visible = admin
        buttonEliminar.Visible = admin
        If admin Then PrepararBotonesCatalogo()
        PrepararImpuesto()
        LlenarCombo()
        CargarDatos()
        LectorCodigos.Registrar(Me, AddressOf CodigoDesdeCelular)
    End Sub

    Private Sub Productos_Disposed(sender As Object, e As EventArgs) Handles Me.Disposed
        LectorCodigos.Quitar(Me)
    End Sub

    ' ------------------------------------------------------------------
    ' Carga de datos
    ' ------------------------------------------------------------------

    Private Const AyudaBuscar As String = "Buscar por nombre, código o categoría"
    Private _buscador As TextBox
    ''' <summary>True si hay más productos de los que la lista trae de una vez: el buscador consulta la base.</summary>
    Private _catalogoGrande As Boolean

    Private Sub CargarDatos()
        Try
            Dim filtro As String = If(_catalogoGrande AndAlso _buscador IsNot Nothing, _buscador.Text.Trim(), "")
            ' El margen se saca del precio sin ISV (el costo de compra va sin ISV).
            Dim tg As Decimal = 0D, te As Decimal = 0D
            If Fiscal.PreciosConIsv Then Fiscal.Tasas(tg, te)
            Dim neto As String = "(precio * 100 / (100 + CASE impuesto WHEN 'exento' THEN 0 WHEN 'especial' THEN " &
                                 te.ToString(Globalization.CultureInfo.InvariantCulture) & " ELSE " & tg.ToString(Globalization.CultureInfo.InvariantCulture) & " END))"
            Dim t As DataTable = BD.Consultar(
                "SELECT codigo AS 'Código', codigo_barras AS 'Código de barras', descripcion AS 'Descripción', nombre AS 'Nombre', " &
                "genero AS 'Género', precio AS 'Precio', costo AS 'Costo', " &
                "IF(costo > 0 AND precio > 0, ROUND((" & neto & " - costo) * 100 / " & neto & ", 1), NULL) AS 'Margen %', stock AS 'Stock', stock_minimo AS 'Mínimo', " &
                "CASE WHEN controla_stock = 0 THEN 'Servicio' WHEN stock <= 0 THEN 'Agotado' WHEN stock <= stock_minimo THEN 'Bajo mínimo' ELSE 'Disponible' END AS 'Estado' " &
                "FROM productos WHERE activo = 1" & Ui.CondicionBuscar(filtro, "codigo", "codigo_barras", "descripcion", "nombre", "genero") &
                " ORDER BY codigo LIMIT " & (Ui.FilasMaximas + 1), "@buscar", Ui.PatronBuscar(filtro))
            Dim hayMas As Boolean = t.Rows.Count > Ui.FilasMaximas
            If hayMas Then t.Rows.RemoveAt(t.Rows.Count - 1)
            If filtro = "" Then _catalogoGrande = hayMas
            If _buscador IsNot Nothing Then
                Ui.PonerAyuda(_buscador, If(_catalogoGrande, "Se muestran los primeros " & Ui.FilasMaximas.ToString("N0") & " productos: escriba para buscar entre todos", AyudaBuscar))
            End If
            If Not _columnasAlCambiarAncho Then
                _columnasAlCambiarAncho = True
                AddHandler DataGridView1.SizeChanged, Sub(s As Object, ev As EventArgs) ColumnasSegunAncho()
            End If
            Tema.CargarGrilla(DataGridView1, t, Sub()
                DataGridView1.Columns("Precio").DefaultCellStyle.Format = "N2"
                DataGridView1.Columns("Género").HeaderText = "Categoría"
                DataGridView1.Columns("Código de barras").HeaderText = "Cód. barras"
                DataGridView1.Columns("Mínimo").Visible = False
                ' Costo y margen (sobre el precio de venta) solo para quien maneja el inventario.
                Dim veCostos As Boolean = Seguridad.Puede(Permiso.Inventario)
                DataGridView1.Columns("Costo").Visible = veCostos
                DataGridView1.Columns("Margen %").Visible = veCostos
                DataGridView1.Columns("Costo").DefaultCellStyle.Format = "N2"
                DataGridView1.Columns("Margen %").DefaultCellStyle.Format = "0.0"
                DataGridView1.Columns("Costo").FillWeight = 70
                DataGridView1.Columns("Margen %").FillWeight = 60
                DataGridView1.Columns("Código").FillWeight = 60
                DataGridView1.Columns("Descripción").FillWeight = 200
                DataGridView1.Columns("Nombre").FillWeight = 120
                DataGridView1.Columns("Precio").FillWeight = 70
                DataGridView1.Columns("Stock").FillWeight = 50
                DataGridView1.Columns("Estado").FillWeight = 90
                ColumnasSegunAncho()
                For Each numerica As String In New String() {"Precio", "Costo", "Margen %", "Stock"}
                    DataGridView1.Columns(numerica).DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
                    DataGridView1.Columns(numerica).HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight
                Next
                                                End Sub)
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Productos")
        End Try
    End Sub

    ''' <summary>Pone el tipo de impuesto a la derecha del precio.</summary>
    Private Sub PrepararImpuesto()
        Dim g As Decimal = AppConfig.ImpuestoPorc, e As Decimal = AppConfig.ImpuestoPorc
        Dim nombre As String = "Impuesto"
        Try
            Fiscal.Recargar()
            Fiscal.Tasas(g, e)
            If Fiscal.Activo Then nombre = "ISV"
            label4.Text = If(Fiscal.PreciosConIsv, "Precio con ISV", "Precio")
        Catch ex As Exception
            BD.Registrar(ex)
        End Try
        cmbImpuesto.DisplayMember = "Value"
        cmbImpuesto.ValueMember = "Key"
        cmbImpuesto.DataSource = New List(Of KeyValuePair(Of String, String)) From {
            New KeyValuePair(Of String, String)(Impuestos.General, nombre & " " & g.ToString("0.##") & " %"),
            New KeyValuePair(Of String, String)(Impuestos.Especial, nombre & " " & e.ToString("0.##") & " % (especial)"),
            New KeyValuePair(Of String, String)(Impuestos.Exento, "Exento")}
        txtprecio.Width = txtstock.Width
        label4.Width = lblMinimo.Width
        cmbImpuesto.Font = txtprecio.Font
        cmbImpuesto.SetBounds(txtstockminimo.Left, txtprecio.Top, txtstockminimo.Width, txtprecio.Height)
        Dim etiqueta As New Label() With {.Text = "Impuesto", .AutoSize = False, .Font = label4.Font, .ForeColor = label4.ForeColor}
        etiqueta.SetBounds(lblMinimo.Left, label4.Top, lblMinimo.Width, label4.Height)
        cmbImpuesto.TabIndex = txtprecio.TabIndex + 1
        txtprecio.Parent.Controls.Add(etiqueta)
        txtprecio.Parent.Controls.Add(cmbImpuesto)
        cmbImpuesto.SelectedValue = Impuestos.General
    End Sub

    Private Sub LlenarCombo()
        Try
            Dim seleccionado As String = cmbgenero.Text
            cmbgenero.DataSource = BD.Consultar("SELECT nombre FROM genero ORDER BY nombre")
            cmbgenero.DisplayMember = "nombre"
            cmbgenero.ValueMember = "nombre"
            If seleccionado <> "" Then cmbgenero.SelectedValue = seleccionado
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Productos")
        End Try
    End Sub

    ''' <summary>Pinta de rojo claro los productos agotados y de amarillo los que están por agotarse.</summary>
    Private Sub DataGridView1_DataBindingComplete(sender As Object, e As DataGridViewBindingCompleteEventArgs) Handles DataGridView1.DataBindingComplete
        For Each fila As DataGridViewRow In DataGridView1.Rows
            If Convert.ToString(fila.Cells("Estado").Value) = "Servicio" Then Continue For
            Dim stock As Decimal = Convert.ToDecimal(fila.Cells("Stock").Value)
            Dim minimo As Decimal = Convert.ToDecimal(fila.Cells("Mínimo").Value)
            If stock <= 0 Then
                fila.DefaultCellStyle.BackColor = Tema.FilaAgotada
            ElseIf stock <= minimo Then
                fila.DefaultCellStyle.BackColor = Tema.FilaBaja
            End If
        Next
    End Sub

    Private Sub MostrarProducto(codigoOBarras As String)
        Dim t As DataTable = BD.Consultar("SELECT * FROM productos WHERE (codigo = @c OR codigo_barras = @c) AND activo = 1 LIMIT 1", "@c", codigoOBarras)
        If t.Rows.Count = 0 Then
            Util.Informar("No hay ningún producto con ese código.", "Productos")
            Return
        End If
        Dim f As DataRow = t.Rows(0)
        txtcodigo.Text = Convert.ToString(f("codigo"))
        txtcodigobarras.Text = Convert.ToString(f("codigo_barras"))
        txtdescripcion.Text = Convert.ToString(f("descripcion"))
        txtnombre.Text = Convert.ToString(f("nombre"))
        cmbgenero.SelectedValue = Convert.ToString(f("genero"))
        txtprecio.Text = Convert.ToDecimal(f("precio")).ToString("0.00")
        txtstock.Text = Convert.ToDecimal(f("stock")).ToString("0.###", Globalization.CultureInfo.InvariantCulture)
        txtstockminimo.Text = Convert.ToDecimal(f("stock_minimo")).ToString("0.###", Globalization.CultureInfo.InvariantCulture)
        cmbImpuesto.SelectedValue = Impuestos.Normalizar(Convert.ToString(f("impuesto")))
        _editando = True
        txtcodigo.ReadOnly = True
        ' El stock de un producto existente se cambia en Inventario (entrada o ajuste), con su motivo.
        txtstock.ReadOnly = True
    End Sub

    Private Sub DataGridView1_CellClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellClick
        If e.RowIndex < 0 Then Return
        Try
            MostrarProducto(Convert.ToString(DataGridView1.Rows(e.RowIndex).Cells(0).Value))
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Productos")
        End Try
    End Sub

    ' ------------------------------------------------------------------
    ' Validación
    ' ------------------------------------------------------------------

    ''' <summary>Revisa los campos y devuelve los valores numéricos ya convertidos.</summary>
    Private Function Validar(ByRef precio As Decimal, ByRef stock As Decimal, ByRef minimo As Decimal) As Boolean
        If txtcodigo.Text.Trim() = "" Then
            Util.Advertir("Escriba el código del producto.", "Productos")
            txtcodigo.Focus()
            Return False
        End If
        If txtdescripcion.Text.Trim() = "" Then
            Util.Advertir("Escriba la descripción del producto.", "Productos")
            txtdescripcion.Focus()
            Return False
        End If
        If Not Util.LeerDecimal(txtprecio.Text, precio) OrElse precio < 0 Then
            Util.Advertir("El precio debe ser un número, por ejemplo 150.50", "Productos")
            txtprecio.Focus()
            Return False
        End If
        ' Al editar, el stock no se cambia aquí (se cambia en Inventario) y puede tener decimales.
        If Not Cantidades.Leer(txtstock.Text, stock) OrElse stock < 0D OrElse (Not _editando AndAlso Not Cantidades.EsEntera(stock)) Then
            Util.Advertir("El stock debe ser un número entero (0 o más).", "Productos")
            txtstock.Focus()
            Return False
        End If
        If Not Cantidades.Leer(txtstockminimo.Text, minimo) OrElse minimo < 0D Then minimo = 0D
        Return True
    End Function

    Private Function BarrasONulo() As Object
        Dim b As String = txtcodigobarras.Text.Trim()
        If b = "" Then Return DBNull.Value
        Return b
    End Function

    ' ------------------------------------------------------------------
    ' Botones
    ' ------------------------------------------------------------------

    Private Sub buttonGuardar_Click(sender As Object, e As EventArgs) Handles buttonGuardar.Click
        Dim precio As Decimal, stock As Decimal, minimo As Decimal
        If Not Validar(precio, stock, minimo) Then Return
        Try
            If Not Inventario.GuardarProducto(Not _editando, txtcodigo.Text.Trim(), BarrasONulo(), txtdescripcion.Text.Trim(),
                                              txtnombre.Text.Trim(), cmbgenero.Text, precio, stock, minimo,
                                              Convert.ToString(cmbImpuesto.SelectedValue)) Then
                Util.Advertir("Ese producto ya no existe. Presione Nuevo para crearlo otra vez.", "Productos")
                Return
            End If
            _editando = True
            txtcodigo.ReadOnly = True
            CargarDatos()
        Catch ex As Exception
            Util.Advertir("No se pudo guardar el producto." & vbCrLf & BD.MensajeError(ex), "Productos")
        End Try
    End Sub

    ''' <summary>
    ''' "Más opciones…" (servicio, costo, precio por mayor, otros códigos) e "Importar…" (Excel o
    ''' CSV). Ocupan la mitad derecha de las filas de Eliminar y Etiqueta, que se angostan.
    ''' </summary>
    Private Sub PrepararBotonesCatalogo()
        Dim ancho As Integer = buttonGuardar.Width
        buttonEliminar.Width = ancho
        btnEtiqueta.Width = ancho
        Dim opciones As Button = Ui.Boton("Más opciones…", EstiloBoton.Secundario, 0, ancho)
        opciones.SetBounds(buttonNuevo.Left, buttonEliminar.Top, ancho, buttonEliminar.Height)
        Dim importar As Button = Ui.Boton("Importar…", EstiloBoton.Secundario, 0, ancho)
        importar.SetBounds(buttonNuevo.Left, btnEtiqueta.Top, ancho, btnEtiqueta.Height)
        buttonEliminar.Parent.Controls.Add(opciones)
        buttonEliminar.Parent.Controls.Add(importar)
        AddHandler opciones.Click, AddressOf MasOpciones
        Dim menu As New ContextMenuStrip()
        menu.Items.Add("Importar productos desde Excel o CSV…", Nothing, AddressOf ImportarArchivo)
        menu.Items.Add("Guardar plantilla de Excel…", Nothing, AddressOf GuardarPlantilla)
        menu.Items.Add(New ToolStripSeparator())
        menu.Items.Add("Crear variantes del producto elegido (tallas, colores)…", Nothing, AddressOf CrearVariantes)
        AddHandler importar.Click, Sub() menu.Show(importar, New Point(0, importar.Height))
    End Sub

    Private Sub MasOpciones(sender As Object, e As EventArgs)
        If Not _editando Then
            Util.Advertir("Elija primero un producto de la lista (o guárdelo si es nuevo).", "Más opciones")
            Return
        End If
        If DialogoOpcionesProducto.Editar(Me, txtcodigo.Text.Trim(), txtdescripcion.Text.Trim()) Then CargarDatos()
    End Sub

    ''' <summary>Crea un producto por talla, color o sabor a partir del producto elegido.</summary>
    Private Sub CrearVariantes(sender As Object, e As EventArgs)
        If Not _editando Then
            Util.Advertir("Elija primero en la lista el producto base (por ejemplo ""Camisa polo"").", "Variantes")
            Return
        End If
        Dim texto As String = Ui.PedirTexto(Me, "Variantes",
            "Variantes de """ & txtdescripcion.Text.Trim() & """, separadas por comas (por ejemplo: S, M, L o Rojo, Azul):", 500)
        If String.IsNullOrWhiteSpace(texto) Then Return
        Try
            Dim creados As List(Of String) = Catalogo.CrearVariantes(txtcodigo.Text.Trim(), texto.Split(","c))
            CargarDatos()
            Util.Informar("Se crearon " & creados.Count & " productos (" & String.Join(", ", creados) & ") con el mismo precio y sin stock." & vbCrLf &
                          "Registre lo que tiene de cada uno con una compra o una entrada en Inventario, y ponga su código de barras si lo tienen.", "Variantes")
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Variantes")
        End Try
    End Sub

    Private Sub GuardarPlantilla(sender As Object, e As EventArgs)
        Using d As New SaveFileDialog() With {.Title = "Guardar plantilla", .Filter = "Libro de Excel (*.xlsx)|*.xlsx", .FileName = "plantilla-productos.xlsx"}
            If Ui.MostrarModal(d, Me) <> DialogResult.OK Then Return
            Try
                Catalogo.GuardarPlantilla(d.FileName)
                Util.Informar("Plantilla guardada. Llénela en Excel (una fila por producto) y luego use Importar.", "Importar")
            Catch ex As Exception
                Util.Advertir("No se pudo guardar la plantilla." & vbCrLf & ex.Message, "Importar")
            End Try
        End Using
    End Sub

    Private Sub ImportarArchivo(sender As Object, e As EventArgs)
        Using d As New OpenFileDialog() With {.Title = "Importar productos", .Filter = "Excel o CSV (*.xlsx;*.csv)|*.xlsx;*.csv"}
            If Ui.MostrarModal(d, Me) <> DialogResult.OK Then Return
            Try
                Cursor = Cursors.WaitCursor
                Dim filas As List(Of String()) = Catalogo.LeerArchivo(d.FileName)
                If Not Util.Confirmar("El archivo tiene " & Math.Max(0, filas.Count - 1).ToString() & " renglones." & vbCrLf &
                                      "Los productos nuevos se crean con su stock; los que ya existen (mismo código) se actualizan, sin tocar su stock.",
                                      "Importar", "Importar", False) Then Return
                Dim r As ResultadoImportacion = Catalogo.Importar(filas)
                CargarDatos()
                LlenarCombo()
                Dim texto As String = r.Creados.ToString() & " productos creados y " & r.Actualizados.ToString() & " actualizados."
                If r.Errores.Count > 0 Then
                    texto &= vbCrLf & vbCrLf & r.Errores.Count.ToString() & " renglones no se importaron:" & vbCrLf &
                             String.Join(vbCrLf, r.Errores.Take(15)) & If(r.Errores.Count > 15, vbCrLf & "…", "")
                    Util.Advertir(texto, "Importar")
                Else
                    Util.Informar(texto, "Importar")
                End If
            Catch ex As Exception
                Util.Advertir("No se pudo importar." & vbCrLf & BD.MensajeError(ex), "Importar")
            Finally
                Cursor = Cursors.Default
            End Try
        End Using
    End Sub

    Private Sub buttonEliminar_Click(sender As Object, e As EventArgs) Handles buttonEliminar.Click
        If Not _editando Then
            Util.Advertir("Elija en la lista el producto que quiere eliminar.", "Productos")
            Return
        End If
        Dim codigo As String = txtcodigo.Text.Trim()
        If Not Util.Confirmar("¿Eliminar “" & txtdescripcion.Text.Trim() & "”?" & vbCrLf &
                              "Si ya tiene ventas o movimientos, se da de baja: deja de venderse, pero su historial se conserva.",
                              "Productos", "Eliminar producto", True) Then Return
        Try
            Dim borrado As Boolean = Inventario.EliminarProducto(codigo)
            CargarDatos()
            Limpiar()
            If Not borrado Then Util.Informar("El producto tenía historial: se dio de baja y ya no aparece para vender.", "Productos")
        Catch ex As Exception
            Util.Advertir("No se pudo eliminar el producto." & vbCrLf & BD.MensajeError(ex), "Productos")
        End Try
    End Sub

    Private Sub btnBuscar_Click(sender As Object, e As EventArgs) Handles btnBuscar.Click
        Dim codigo As String = txtcodigo.Text.Trim()
        If codigo = "" Then codigo = txtcodigobarras.Text.Trim()
        If codigo = "" Then
            Util.Advertir("Escriba o escanee un código para buscar.", "Productos")
            Return
        End If
        Try
            MostrarProducto(codigo)
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Productos")
        End Try
    End Sub

    Private Sub Limpiar()
        _editando = False
        txtcodigo.ReadOnly = False
        txtstock.ReadOnly = False
        DataGridView1.ClearSelection()
        txtcodigo.Text = ""
        txtcodigobarras.Text = ""
        txtdescripcion.Text = ""
        txtnombre.Text = ""
        txtprecio.Text = ""
        txtstock.Text = ""
        txtstockminimo.Text = "5"
        cmbImpuesto.SelectedValue = Impuestos.General
        txtcodigo.Focus()
    End Sub

    Private Sub buttonNuevo_Click(sender As Object, e As EventArgs) Handles buttonNuevo.Click
        Limpiar()
    End Sub

    Private Sub btnEtiqueta_Click(sender As Object, e As EventArgs) Handles btnEtiqueta.Click
        Dim codigo As String = txtcodigobarras.Text.Trim()
        If codigo = "" Then codigo = txtcodigo.Text.Trim()
        Dim precio As Decimal
        If codigo = "" OrElse txtdescripcion.Text.Trim() = "" OrElse Not Util.LeerDecimal(txtprecio.Text, precio) Then
            Util.Advertir("Seleccione primero un producto de la lista.", "Etiqueta")
            Return
        End If
        Dim etiqueta As List(Of RenglonTicket) = ImpresorTicket.ComponerEtiqueta(txtdescripcion.Text.Trim(), precio, codigo)
        If ImpresorTicket.HayImpresora Then
            Try
                ImpresorTicket.Imprimir(etiqueta)
            Catch ex As Exception
                Util.Advertir("No se pudo imprimir la etiqueta." & vbCrLf & BD.MensajeError(ex, "Revise que la impresora esté encendida, conectada y con papel."), "Etiqueta")
            End Try
        Else
            ' Sin impresora configurada se muestra en pantalla.
            ImpresorTicket.VistaPrevia(Me, etiqueta)
        End If
    End Sub

    ' ------------------------------------------------------------------
    ' Lectores de código de barras
    ' ------------------------------------------------------------------

    ''' <summary>El lector USB escribe el código y envía Enter: se evita que ese Enter haga otra cosa.</summary>
    Private Sub txtcodigobarras_KeyDown(sender As Object, e As KeyEventArgs) Handles txtcodigobarras.KeyDown
        If e.KeyCode <> Keys.Enter Then Return
        e.SuppressKeyPress = True
        RevisarBarras(txtcodigobarras.Text.Trim())
    End Sub

    ''' <summary>Si el código de barras ya pertenece a un producto lo muestra; si no, queda listo para guardarlo.</summary>
    Private Function RevisarBarras(barras As String) As ResultadoLectura
        If barras = "" Then Return New ResultadoLectura(False, "Código vacío")
        Try
            Dim existente As Object = BD.Escalar("SELECT codigo FROM productos WHERE codigo_barras = @b", "@b", barras)
            If existente IsNot Nothing AndAlso Not String.Equals(Convert.ToString(existente), txtcodigo.Text.Trim(), StringComparison.OrdinalIgnoreCase) Then
                MostrarProducto(barras)
                Return New ResultadoLectura(True, "Ese código ya es de: " & txtdescripcion.Text)
            End If
        Catch ex As Exception
            Return New ResultadoLectura(False, BD.MensajeError(ex))
        End Try
        txtcodigobarras.Text = barras
        txtdescripcion.Focus()
        Return New ResultadoLectura(True, "Código puesto en el producto. Presione Agregar o Actualizar en la computadora.")
    End Function

    Private Function CodigoDesdeCelular(codigo As String) As ResultadoLectura
        Return RevisarBarras(codigo.Trim())
    End Function

    Private Sub txtstock_KeyPress(sender As Object, e As KeyPressEventArgs) Handles txtstock.KeyPress
        Util.SoloDigitos(e)
    End Sub

    Private Sub txtstockminimo_KeyPress(sender As Object, e As KeyPressEventArgs) Handles txtstockminimo.KeyPress
        ' El mínimo de un producto por peso puede llevar decimales (2.5 kg).
        If e.KeyChar = "."c OrElse e.KeyChar = ","c Then
            If txtstockminimo.Text.Contains(".") OrElse txtstockminimo.Text.Contains(",") Then e.Handled = True
            Return
        End If
        Util.SoloDigitos(e)
    End Sub

    ''' <summary>
    ''' El código de barras, el nombre o modelo y la categoría se ven solo si la tabla tiene lugar (en 1366x768,
    ''' la descripción va primero): están en la ficha de la izquierda al elegir el producto y la búsqueda los encuentra igual.
    ''' </summary>
    Private _columnasAlCambiarAncho As Boolean

    Private Sub ColumnasSegunAncho()
        If Not DataGridView1.Columns.Contains("Código de barras") Then Return
        Dim ancho As Integer = DataGridView1.ClientSize.Width
        Dim esc As Double = DeviceDpi / 96.0
        Dim conBarras As Boolean = ancho >= CInt(1100 * esc)
        Dim conNombre As Boolean = ancho >= CInt(980 * esc)
        Dim conCategoria As Boolean = ancho >= CInt(860 * esc)
        If DataGridView1.Columns("Código de barras").Visible <> conBarras Then DataGridView1.Columns("Código de barras").Visible = conBarras
        If DataGridView1.Columns("Nombre").Visible <> conNombre Then DataGridView1.Columns("Nombre").Visible = conNombre
        If DataGridView1.Columns("Género").Visible <> conCategoria Then DataGridView1.Columns("Género").Visible = conCategoria
    End Sub

End Class
