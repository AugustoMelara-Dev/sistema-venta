Imports System.Globalization

''' <summary>
''' Pantalla de ventas (punto de venta).
''' - El lector de código de barras USB funciona como un teclado: escribe el código en
'''   la caja "Código" y envía Enter, por eso esa caja siempre recupera el foco.
''' - El celular envía los códigos por la red (ver ServidorEscaner) y llegan a CodigoDesdeCelular.
''' - El carrito vive en memoria; la venta se guarda en MySQL al cobrar.
''' </summary>
Public Class PuntoDeVenta

    Private ReadOnly _carrito As New DataTable()
    Private _subtotal As Decimal
    Private _descuento As Decimal
    Private _impuesto As Decimal
    Private _total As Decimal
    Private _totales As TotalesVenta
    ' Tasas con que se vende: con facturación fiscal salen de la base (iguales en todas las cajas).
    Private _tasaGeneral As Decimal
    ''' <summary>True si los precios ya traen el ISV (Configuración → Precios), leído al abrir Ventas.</summary>
    Private _preciosConIsv As Boolean
    Private _tasaEspecial As Decimal
    Private _ultimoTicket As DatosTicket = Nothing
    ''' <summary>
    ''' Identificador del cobro en curso. Solo cambia cuando la venta se guarda o se empieza
    ''' otra: si "Cobrar" falla por la conexión y se reintenta, no se guarda dos veces.
    ''' </summary>
    Private _ventaUid As String = Guid.NewGuid().ToString()
    Private _metodo As String = "Efectivo"
    Private _botonesPago() As Button
    ''' <summary>Partes del pago mixto que se está cobrando (Nothing = una sola forma de pago).</summary>
    Private _pagosMixtos As List(Of PagoVenta)
    ' Descuento y modo de facturación con que se abrió la pantalla (iguales en todas las cajas).
    ' Si otra caja los cambia, el servidor rechaza el cobro y pide volver a abrir Ventas.
    Private _descuentoPorc As Decimal
    Private _modoFiscal As String = ""
    ''' <summary>Permiso de un administrador para el descuento de esta venta (empleados).</summary>
    Private _autorizacionDescuento As Autorizacion
    Private _cambiandoDescuento As Boolean
    ''' <summary>
    ''' True después de un cobro que falló sin saber si se guardó (se cortó la conexión). El carrito
    ''' queda bloqueado hasta averiguarlo: cambiarlo y cobrar de nuevo podría cobrar otra cosa.
    ''' </summary>
    Private _verificarCobro As Boolean
    Private ReadOnly _rafaga As New DetectorRafaga()
    Private ReadOnly _reloj As Stopwatch = Stopwatch.StartNew()

    Private ReadOnly ColorNormal As Color = Tema.Texto
    Private ReadOnly ColorBien As Color = Tema.Exito
    Private ReadOnly ColorMal As Color = Tema.Peligro

    ' ------------------------------------------------------------------
    ' Inicio
    ' ------------------------------------------------------------------

    Private Sub PuntoDeVenta_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        ' Todo lo que se arma aquí se acomoda una sola vez, al final.
        SuspendLayout()
        PanelTotales.SuspendLayout()
        Try
            ArmarVenta()
        Finally
            PanelTotales.ResumeLayout(False)
            ResumeLayout(True)
        End Try
        TxtCodigoP.Select()
    End Sub

    Private Sub ArmarVenta()
        ' Del ancho de su texto: en 1024x768 las etiquetas ancladas a la derecha (RTN, Cantidad) se acercan y no deben taparlas.
        Label4.AutoSize = True
        Label12.AutoSize = True
        AddHandler GroupBox1.Resize, Sub(s As Object, ev As EventArgs) AcomodarNombreCliente()
        AcomodarNombreCliente()
        ConfigurarCarrito()
        txtcajero.Text = Seguridad.UsuarioActual
        Try
            Fiscal.Recargar()
            _descuentoPorc = Fiscal.DescuentoGuardado
            _modoFiscal = Fiscal.PaisEnMemoria
            _basculaModo = Bascula.Modo()
            _basculaDigitos = Bascula.DigitosProducto()
        Catch ex As Exception
            BD.Registrar(ex)
        End Try
        ' Corto, para que quepa junto al monto en 1024x768; quién lo autoriza se ve al pasar el mouse.
        CheckBox1.Text = "Descuento " & _descuentoPorc.ToString("0.##") & " %"
        _ayudaEstado.SetToolTip(CheckBox1, "Descuento del " & _descuentoPorc.ToString("0.##") & " % (F4)" &
                                If(Seguridad.PuedeSinAutorizacion(Seguridad.AccionDescuento), "", ": lo autoriza un supervisor"))
        CheckBox1.Visible = _descuentoPorc > 0D
        ' Un monto de efectivo nunca tiene más de 12 caracteres: un código escaneado ahí por error no entra entero.
        txtr.MaxLength = 12
        Fiscal.Tasas(_tasaGeneral, _tasaEspecial)
        _preciosConIsv = Fiscal.PreciosConIsv
        If Fiscal.Activo Then
            LabelImpuesto.Text = If(_preciosConIsv, "ISV incluido", "ISV")
            Label3.Text = "RTN"
        ElseIf _tasaGeneral > 0 Then
            LabelImpuesto.Text = "Impuesto (" & _tasaGeneral.ToString("0.##") & "%)" & If(_preciosConIsv, " incluido", "")
        Else
            LabelImpuesto.Text = "Impuesto"
        End If
        chkImprimir.Checked = ImpresorTicket.HayImpresora
        CrearSelectorPago()
        CrearBilletes()
        AcomodarTotales()
        CrearAvisoCarritoVacio()
        CrearBotonEspera()
        TxtDescuento.AccessibleName = "Monto del descuento"
        LectorCodigos.Registrar(Me, AddressOf CodigoDesdeCelular)
        ActualizarEstadoLector()
        MostrarNumeroFactura()
        Recalcular()
    End Sub

    Private Sub AcomodarNombreCliente()
        Const Largo As String = "Nombre o razón social"
        Label4.Text = If(TextRenderer.MeasureText(Largo, Label4.Font).Width + 8 <= Label3.Left - Label4.Left, Largo, "Nombre")
    End Sub

    Private _btnEspera As Button

    ''' <summary>"En espera" junto a "Nueva venta", con el mismo aspecto.</summary>
    Private Sub CrearBotonEspera()
        _btnEspera = New Button() With {.Text = "En espera (F9)", .FlatStyle = buttonNuevo.FlatStyle, .Font = buttonNuevo.Font,
                                        .UseVisualStyleBackColor = False, .BackColor = buttonNuevo.BackColor, .ForeColor = buttonNuevo.ForeColor,
                                        .Anchor = buttonNuevo.Anchor, .TabIndex = buttonNuevo.TabIndex + 1,
                                        .AccessibleName = "Dejar la venta en espera o retomar una"}
        _btnEspera.FlatAppearance.BorderColor = buttonNuevo.FlatAppearance.BorderColor
        _btnEspera.SetBounds(buttonNuevo.Right + (buttonNuevo.Left - btneliminar.Right), buttonNuevo.Top, buttonNuevo.Width + buttonNuevo.Width \ 5, buttonNuevo.Height)
        buttonNuevo.Parent.Controls.Add(_btnEspera)
        AddHandler _btnEspera.Click, Sub(s As Object, ev As EventArgs) Espera()
        Dim tip As New ToolTip()
        tip.SetToolTip(_btnEspera, "Con productos: deja la venta en espera y atiende al siguiente. Sin productos: retoma una venta en espera.")
        Tema.Aplicar(_btnEspera)

        ' "Cotizar / apartar" a su lado: un menú con cotizaciones y apartados.
        _btnMas = New Button() With {.Text = "Cotizar / apartar (F10)", .FlatStyle = buttonNuevo.FlatStyle, .Font = buttonNuevo.Font,
                                     .UseVisualStyleBackColor = False, .BackColor = buttonNuevo.BackColor, .ForeColor = buttonNuevo.ForeColor,
                                     .Anchor = buttonNuevo.Anchor, .TabIndex = buttonNuevo.TabIndex + 2,
                                     .AccessibleName = "Cotizaciones y apartados"}
        _btnMas.FlatAppearance.BorderColor = buttonNuevo.FlatAppearance.BorderColor
        _btnMas.SetBounds(_btnEspera.Right + (buttonNuevo.Left - btneliminar.Right), buttonNuevo.Top, buttonNuevo.Width + buttonNuevo.Width * 3 \ 10, buttonNuevo.Height)
        buttonNuevo.Parent.Controls.Add(_btnMas)
        AddHandler _btnMas.Click, Sub(s As Object, ev As EventArgs) MenuCotizarApartar()
        tip.SetToolTip(_btnMas, "Guardar o cargar una cotización, apartar con anticipo y ver los apartados.")
        Tema.Aplicar(_btnMas)
    End Sub

    Private _btnMas As Button

    ''' <summary>Menú de cotizaciones y apartados (botón o F10).</summary>
    Private Sub MenuCotizarApartar()
        DataGridView1.EndEdit()
        Dim m As New ContextMenuStrip()
        Dim hay As Boolean = _carrito.Rows.Count > 0
        m.Items.Add("Rebajar el precio del producto elegido…", Nothing, Sub() RebajarPrecio()).Enabled = hay
        m.Items.Add(New ToolStripSeparator())
        m.Items.Add("Guardar el carrito como cotización…", Nothing, Sub() GuardarCotizacion()).Enabled = hay
        m.Items.Add("Cargar una cotización…", Nothing, Sub() CargarCotizacion()).Enabled = Not hay
        m.Items.Add(New ToolStripSeparator())
        m.Items.Add("Apartar el carrito con un anticipo…", Nothing, Sub() Apartar()).Enabled = hay
        m.Items.Add("Apartados: abonos, entregas y cancelaciones…", Nothing, Sub()
                                                                              DialogoApartados.Mostrar(Me)
                                                                              MostrarNumeroFactura()
                                                                          End Sub)
        m.Font = New Font("Segoe UI", 10.0F)
        m.Show(_btnMas, New Point(0, _btnMas.Height))
    End Sub

    Private _autorizacionPrecio As Autorizacion

    ''' <summary>
    ''' Vende el producto elegido más barato (por ejemplo, con un defecto). Lo autoriza quien puede
    ''' dar descuentos; queda en la bitácora y en el ticket con su precio de antes.
    ''' </summary>
    Private Sub RebajarPrecio()
        DataGridView1.EndEdit()
        If DataGridView1.CurrentRow Is Nothing OrElse DataGridView1.CurrentRow.Index >= _carrito.Rows.Count Then
            Avisar("Elija en el carrito el producto al que quiere bajarle el precio.", False)
            Return
        End If
        If CarritoBloqueado() Then Return
        Dim fila As DataRow = _carrito.Rows(DataGridView1.CurrentRow.Index)
        Dim nombre As String = Convert.ToString(fila("Producto"))
        Dim lista As Decimal = If(fila.IsNull("PrecioLista"), Convert.ToDecimal(fila("Precio")), Convert.ToDecimal(fila("PrecioLista")))
        Dim nada As String = ""
        Dim monto As Decimal? = Ui.PedirMonto(Me, "Rebajar precio",
            nombre & vbCrLf & "Precio de lista: " & ImpresorTicket.Dinero(lista) & ". Nuevo precio por unidad:", nada, False,
            Convert.ToDecimal(fila("Precio")).ToString("0.00"))
        If Not monto.HasValue Then Return
        Dim nuevo As Decimal = TotalesVenta.Redondear(monto.Value)
        If nuevo > lista Then
            Avisar("El precio rebajado no puede ser mayor que el de lista (" & ImpresorTicket.Dinero(lista) & ").", False)
            Return
        End If
        If nuevo = lista Then
            fila("PrecioLista") = DBNull.Value
            fila("Precio") = lista
            Recalcular()
            Return
        End If
        If _autorizacionPrecio Is Nothing AndAlso Not Seguridad.PuedeSinAutorizacion(Seguridad.AccionDescuento) Then
            Dim cancelado As Boolean
            Dim a As Autorizacion = Ui.PedirAutorizacion(Me, Seguridad.AccionDescuento,
                "Vender " & nombre & " a " & ImpresorTicket.Dinero(nuevo) & " (precio de lista " & ImpresorTicket.Dinero(lista) & ").", cancelado)
            If cancelado Then Return
            _autorizacionPrecio = a
        End If
        fila("PrecioLista") = lista
        fila("Precio") = nuevo
        Recalcular()
        Avisar("Precio rebajado: " & nombre & " a " & ImpresorTicket.Dinero(nuevo) & ".", True)
        TxtCodigoP.Focus()
    End Sub

    Private Function CodigosDelCarrito() As List(Of KeyValuePair(Of String, Decimal))
        If _carrito.AsEnumerable().Any(Function(f) Not f.IsNull("PrecioLista")) Then
            Util.Informar("Los precios rebajados no se guardan: la cotización, el apartado o la venta en espera van con los precios de lista.", "Ventas")
        End If
        Dim lineas As New List(Of KeyValuePair(Of String, Decimal))()
        For Each f As DataRow In _carrito.Rows
            lineas.Add(New KeyValuePair(Of String, Decimal)(Convert.ToString(f("Codigo")), Convert.ToDecimal(f("Cantidad"))))
        Next
        Return lineas
    End Function

    ''' <summary>Imprime en la ticketera (o muestra en pantalla si no hay o no se quiere imprimir).</summary>
    Private Sub ImprimirOMostrar(renglones As List(Of RenglonTicket), Optional abrirCajon As Boolean = False)
        If chkImprimir.Checked Then
            Try
                ImpresorTicket.Imprimir(renglones, abrirCajon)
                Return
            Catch ex As Exception
                Avisar("No se imprimió: " & BD.MensajeError(ex, "Revise la impresora."), False)
            End Try
        End If
        ImpresorTicket.VistaPrevia(Me, renglones)
    End Sub

    Private Sub GuardarCotizacion()
        If CarritoBloqueado() Then Return
        Try
            Dim nota As String = Ui.PedirTexto(Me, "Guardar cotización", "Nota para la cotización (opcional), por ejemplo: precio especial por volumen", 200)
            If nota Is Nothing Then Return
            Dim n As Integer = Cotizaciones.Guardar(CodigosDelCarrito(), TxtCodigoDC.Text, nota)
            ImprimirOMostrar(Cotizaciones.Componer(Cotizaciones.Cargar(n)))
            LimpiarVenta()
            Avisar("Cotización N° " & n & " guardada. Para cobrarla después: Cotizar / apartar → Cargar una cotización.", True)
        Catch ex As Exception
            Avisar(BD.MensajeError(ex), False)
        End Try
        TxtCodigoP.Focus()
    End Sub

    Private Sub CargarCotizacion()
        If CarritoBloqueado() Then Return
        Try
            Dim lista As DataTable = Cotizaciones.Lista()
            If lista.Rows.Count = 0 Then
                Avisar("No hay cotizaciones guardadas.", False)
                Return
            End If
            Dim elegida As DataRow = Ui.ElegirFila(Me, "Cargar cotización", "Elija la cotización que el cliente va a comprar. Se cobra con los precios de hoy.", lista)
            If elegida Is Nothing Then Return
            Dim c As Cotizacion = Cotizaciones.Cargar(Convert.ToInt32(elegida(0)))
            If c Is Nothing Then Return
            Dim problemas As New List(Of String)()
            For Each l As LineaVenta In c.Ticket.Lineas
                Dim r As ResultadoLectura = AgregarProducto(l.Codigo, l.Cantidad)
                If Not r.Ok Then problemas.Add(r.Mensaje)
            Next
            If c.ClienteCodigo <> "" Then
                TxtCodigoDC.Text = c.ClienteCodigo
                BtnBuscar.PerformClick()
            End If
            If _total <> c.Ticket.Total AndAlso problemas.Count = 0 Then
                problemas.Add("El total de hoy es " & ImpresorTicket.Dinero(_total) & "; en la cotización era " & ImpresorTicket.Dinero(c.Ticket.Total) & " (cambió algún precio o impuesto).")
            End If
            If c.Vence < Date.Today Then problemas.Add("La cotización venció el " & c.Vence.ToString("dd/MM/yyyy") & ".")
            If problemas.Count > 0 Then
                Ui.Mensaje("Se cargó la cotización N° " & c.Id & ", pero:" & vbCrLf & String.Join(vbCrLf, problemas), "Cotización",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End If
            Avisar("Cotización N° " & c.Id & " cargada en el carrito.", problemas.Count = 0)
        Catch ex As Exception
            Avisar(BD.MensajeError(ex), False)
        End Try
        TxtCodigoP.Focus()
    End Sub

    Private Sub Apartar()
        If CarritoBloqueado() Then Return
        If TxtCodigoDC.Text.Trim() = "" Then
            Avisar("Para apartar, primero elija el cliente (F3).", False)
            TxtCodigoDC.Focus()
            Return
        End If
        Dim forma As String = If(Ventas.MetodosPago.Contains(_metodo), _metodo, "Efectivo")
        Dim referencia As String = ""
        Dim anticipo As Decimal? = Ui.PedirMonto(Me, "Apartar", "El total es " & ImpresorTicket.Dinero(_total) & ". ¿Cuánto deja de anticipo (" & forma.ToLowerInvariant() & ")?" & vbCrLf &
                                                  "La mercadería se guarda por 30 días con el precio de hoy.", referencia, True, "", "Referencia (opcional)")
        If Not anticipo.HasValue Then Return
        Try
            Dim id As Integer = Apartados.Crear(TxtCodigoDC.Text, CodigosDelCarrito(), anticipo.Value, forma, referencia)
            ImprimirOMostrar(Apartados.Componer(Apartados.Cargar(id)), AppConfig.AbrirCajon AndAlso forma = "Efectivo")
            LimpiarVenta()
            Avisar("Apartado N° " & id & " guardado con un anticipo de " & ImpresorTicket.Dinero(anticipo.Value) & ".", True)
        Catch ex As Exception
            Avisar("No se apartó: " & BD.MensajeError(ex), False)
        End Try
        TxtCodigoP.Focus()
    End Sub

    ''' <summary>
    ''' Con productos en el carrito, lo deja en espera (el cliente fue a buscar algo) y limpia la
    ''' venta. Con el carrito vacío, muestra las ventas en espera para retomar una.
    ''' </summary>
    Private Sub Espera()
        DataGridView1.EndEdit()
        If CarritoBloqueado() Then Return
        Try
            If _carrito.Rows.Count > 0 Then
                Dim nota As String = InputBox("Nombre o seña para reconocer esta venta (opcional):", "Dejar en espera").Trim()
                Dim lineas As New List(Of KeyValuePair(Of String, Decimal))()
                For Each f As DataRow In _carrito.Rows
                    lineas.Add(New KeyValuePair(Of String, Decimal)(Convert.ToString(f("Codigo")), Convert.ToDecimal(f("Cantidad"))))
                Next
                Dim n As Integer = VentasEnEspera.Guardar(lineas, TxtCodigoDC.Text, nota, _total)
                LimpiarVenta()
                Avisar("Venta en espera N° " & n & If(nota <> "", " (" & nota & ")", "") & ". Para retomarla, con el carrito vacío presione F9.", True)
                Return
            End If
            Dim lista As DataTable = VentasEnEspera.Lista()
            If lista.Rows.Count = 0 Then
                Avisar("No hay ventas en espera.", False)
                Return
            End If
            Dim elegida As DataRow = Ui.ElegirFila(Me, "Ventas en espera", "Elija la venta que quiere retomar.", lista)
            If elegida Is Nothing Then Return
            Dim v As VentaEnEspera = VentasEnEspera.Retomar(Convert.ToInt32(elegida(0)))
            If v Is Nothing Then
                Avisar("Esa venta ya la retomó otra caja.", False)
                Return
            End If
            Dim problemas As New List(Of String)()
            For Each l In v.Lineas
                Dim r As ResultadoLectura = AgregarProducto(l.Key, l.Value)
                If Not r.Ok Then problemas.Add(r.Mensaje)
            Next
            If v.ClienteCodigo <> "" Then
                TxtCodigoDC.Text = v.ClienteCodigo
                BtnBuscar.PerformClick()
            End If
            If problemas.Count > 0 Then
                Ui.Mensaje("Se retomó la venta, pero:" & vbCrLf & String.Join(vbCrLf, problemas), "Venta en espera",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End If
            Avisar("Venta en espera N° " & v.Id & " retomada.", problemas.Count = 0)
        Catch ex As Exception
            Avisar(BD.MensajeError(ex), False)
        End Try
        TxtCodigoP.Focus()
    End Sub

    Private Sub PuntoDeVenta_Disposed(sender As Object, e As EventArgs) Handles Me.Disposed
        LectorCodigos.Quitar(Me)
        _ayudaEstado.Dispose()
    End Sub

    ''' <summary>Los montos calculados se leen como texto, no como campos para escribir.</summary>
    Private Sub AcomodarTotales()
        For Each t As TextBox In New TextBox() {TxtSubTotal, TxtDescuento, TxtImpuesto, txtcambio}
            t.BorderStyle = BorderStyle.None
            t.BackColor = PanelTotales.BackColor
            t.TabStop = False
            t.TextAlign = HorizontalAlignment.Right
        Next
        txtcambio.ForeColor = Tema.Exito
    End Sub

    Private _carritoVacio As Label

    ''' <summary>Con el carrito vacío, en lugar de una tabla en blanco se dice qué hacer.</summary>
    Private Sub CrearAvisoCarritoVacio()
        _carritoVacio = New Label()
        _carritoVacio.Text = "Escanee un producto o escriba su código o nombre arriba."
        _carritoVacio.TextAlign = ContentAlignment.MiddleCenter
        _carritoVacio.ForeColor = Tema.Tenue
        _carritoVacio.BackColor = DataGridView1.BackgroundColor
        _carritoVacio.Font = New Font("Segoe UI", 11.0F)
        _carritoVacio.Cursor = Cursors.IBeam
        AddHandler _carritoVacio.Click, Sub(s As Object, ev As EventArgs) TxtCodigoP.Select()
        DataGridView1.Controls.Add(_carritoVacio)
        Tema.MensajeVacia(DataGridView1, "")
        Dim acomodar = Sub()
                           Dim arriba As Integer = DataGridView1.ColumnHeadersHeight
                           _carritoVacio.SetBounds(0, arriba, DataGridView1.ClientSize.Width, Math.Max(0, DataGridView1.ClientSize.Height - arriba))
                       End Sub
        AddHandler DataGridView1.Resize, Sub(s As Object, ev As EventArgs) acomodar()
        acomodar()
    End Sub

    Private Sub ConfigurarCarrito()
        _carrito.Columns.Add("Codigo", GetType(String))
        _carrito.Columns.Add("Producto", GetType(String))
        _carrito.Columns.Add("Cantidad", GetType(Decimal))
        _carrito.Columns.Add("Precio", GetType(Decimal))
        _carrito.Columns.Add("Importe", GetType(Decimal), "Cantidad * Precio")
        _carrito.Columns.Add("Stock", GetType(Decimal))
        _carrito.Columns.Add("Impuesto", GetType(String))
        ' Para el precio por mayor (se cambia solo según la cantidad) y los servicios (sin stock).
        _carrito.Columns.Add("PrecioNormal", GetType(Decimal))
        _carrito.Columns.Add("PrecioMayoreo", GetType(Decimal))
        _carrito.Columns.Add("MayoreoDesde", GetType(Integer))
        _carrito.Columns.Add("ControlaStock", GetType(Boolean))
        ' Precio de lista de un renglón al que se le rebajó el precio (vacío si no).
        _carrito.Columns.Add("PrecioLista", GetType(Decimal))
        ' Si se vende por peso o medida (acepta decimales) y su unidad ("kg", "m"...).
        _carrito.Columns.Add("Fraccionable", GetType(Boolean))
        _carrito.Columns.Add("Unidad", GetType(String))
        ' Precio del producto sin la lista del cliente (para volver a calcular si cambia el cliente).
        _carrito.Columns.Add("PrecioBase", GetType(Decimal))
        ' Productos con número de serie o IMEI: los números de las unidades vendidas (se piden al cobrar).
        _carrito.Columns.Add("ConSerie", GetType(Boolean))
        _carrito.Columns.Add("Series", GetType(String))

        DataGridView1.AutoGenerateColumns = True
        ' Las columnas se configuran con la tabla quieta y se miden una sola vez al final.
        Tema.CargarGrilla(DataGridView1, _carrito, Sub() ConfigurarColumnasCarrito())
    End Sub

    Private Sub ConfigurarColumnasCarrito()
        DataGridView1.Columns("Stock").Visible = False
        For Each oculta As String In {"PrecioNormal", "PrecioMayoreo", "MayoreoDesde", "ControlaStock", "PrecioLista", "Fraccionable", "Unidad", "PrecioBase", "ConSerie", "Series"}
            DataGridView1.Columns(oculta).Visible = False
        Next
        DataGridView1.Columns("Impuesto").Visible = False
        DataGridView1.Columns("Codigo").HeaderText = "Código"
        DataGridView1.Columns("Codigo").FillWeight = 18
        DataGridView1.Columns("Producto").FillWeight = 46
        DataGridView1.Columns("Cantidad").FillWeight = 12
        DataGridView1.Columns("Precio").FillWeight = 12
        DataGridView1.Columns("Importe").FillWeight = 12
        For Each col As DataGridViewColumn In DataGridView1.Columns
            col.ReadOnly = (col.Name <> "Cantidad")
            col.SortMode = DataGridViewColumnSortMode.NotSortable
        Next
        For Each nombre As String In New String() {"Cantidad", "Precio", "Importe"}
            DataGridView1.Columns(nombre).DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
            DataGridView1.Columns(nombre).HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight
        Next
        DataGridView1.Columns("Precio").DefaultCellStyle.Format = "N2"
        DataGridView1.Columns("Importe").DefaultCellStyle.Format = "N2"
        DataGridView1.Columns("Cantidad").DefaultCellStyle.Format = "#,##0.###"
        DataGridView1.Columns("Cantidad").DefaultCellStyle.BackColor = Color.FromArgb(254, 252, 232)
        PrepararCeldasCarrito()
    End Sub

    Private Sub PrepararCeldasCarrito()
        ' Un precio rebajado se ve distinto y dice cuál era el de lista.
        Dim negrita As New Font(DataGridView1.Font, FontStyle.Bold)
        AddHandler DataGridView1.Disposed, Sub(s As Object, ev As EventArgs) negrita.Dispose()
        AddHandler DataGridView1.CellFormatting,
            Sub(s As Object, ev As DataGridViewCellFormattingEventArgs)
                If ev.RowIndex < 0 OrElse ev.RowIndex >= _carrito.Rows.Count Then Return
                If DataGridView1.Columns(ev.ColumnIndex).Name <> "Precio" Then Return
                Dim f As DataRow = _carrito.Rows(ev.RowIndex)
                If f.IsNull("PrecioLista") Then Return
                ev.CellStyle.ForeColor = Tema.Peligro
                ev.CellStyle.Font = negrita
                DataGridView1.Rows(ev.RowIndex).Cells(ev.ColumnIndex).ToolTipText = "Rebajado. Precio de lista: " & ImpresorTicket.Dinero(Convert.ToDecimal(f("PrecioLista")))
            End Sub
        AddHandler DataGridView1.CellDoubleClick,
            Sub(s As Object, ev As DataGridViewCellEventArgs)
                If ev.RowIndex >= 0 AndAlso DataGridView1.Columns(ev.ColumnIndex).Name = "Precio" Then RebajarPrecio()
            End Sub
    End Sub

    ''' <summary>
    ''' Agrega los botones de forma de pago debajo del total y reacomoda el resto del panel.
    ''' Se hace por código para no tocar el diseñador; los tamaños se escalan con el panel.
    ''' </summary>
    Private Sub CrearSelectorPago()
        Dim esc As Double = PanelTotales.Width / 300.0
        Dim px = Function(v As Integer) CInt(Math.Round(v * esc))
        Dim inicio As Integer = LineaPago.Bottom + px(12)
        ' Dos filas de botones de pago: Efectivo, Tarjeta y Transferencia; Crédito y Mixto.
        Dim alto As Integer = px(100)

        For Each c As Control In PanelTotales.Controls
            If c.Top > LineaPago.Top Then c.Top += alto
        Next

        ' Reimprimir y vista previa quedan lado a lado para ganar espacio.
        Dim mitad As Integer = (btnCobrar.Width - px(8)) \ 2
        btnimprimirticket.Width = mitad
        btnimprimirticket.Text = "Reimprimir último"
        btnVistaPrevia.Top = btnimprimirticket.Top
        btnVistaPrevia.Left = btnimprimirticket.Right + px(8)
        btnVistaPrevia.Width = mitad
        btnVistaPrevia.Text = "Vista previa"
        ' El texto de atajos va siempre debajo de los botones. Se recalcula con cada cambio de tamaño
        ' (también cuando Windows cambia la escala), así nunca queda encima de los botones de pago.
        lblEstado.Anchor = AnchorStyles.Top Or AnchorStyles.Left
        AddHandler PanelTotales.Resize, Sub(s As Object, ev As EventArgs) AcomodarEstado()
        AcomodarEstado()

        Dim titulo As New Label()
        titulo.Text = "Forma de pago"
        titulo.ForeColor = Tema.Tenue
        titulo.BackColor = Color.Transparent
        titulo.Font = Label17.Font
        titulo.SetBounds(Label17.Left, inicio, px(200), px(20))
        PanelTotales.Controls.Add(titulo)

        Dim nombres As String() = Ventas.MetodosPago.Concat({Ventas.MetodoCredito, Ventas.MetodoMixto}).ToArray()
        Dim cortos As String() = {"Efectivo", "Tarjeta", "Transf.", "Crédito", "Mixto"}
        Dim teclas As String() = {"F5", "F6", "F7", "F11", "F8"}
        Dim ancho As Integer = (btnCobrar.Width - px(6) * 2) \ 3
        Dim anchoAbajo As Integer = (btnCobrar.Width - px(6)) \ 2
        _botonesPago = New Button(nombres.Length - 1) {}
        Dim tip As New ToolTip()
        For i As Integer = 0 To nombres.Length - 1
            Dim b As New Button()
            b.FlatStyle = FlatStyle.Flat
            b.UseVisualStyleBackColor = False
            b.Font = New Font("Segoe UI Semibold", 9.0F)
            b.Text = cortos(i)
            b.Tag = nombres(i)
            b.AccessibleName = nombres(i)
            b.TabStop = False
            If i < 3 Then
                b.SetBounds(btnCobrar.Left + i * (ancho + px(6)), inicio + px(22), ancho, px(32))
            Else
                b.SetBounds(btnCobrar.Left + (i - 3) * (anchoAbajo + px(6)), inicio + px(60), anchoAbajo, px(32))
            End If
            Dim metodo As String = nombres(i)
            AddHandler b.Click, Sub(snd As Object, ev As EventArgs)
                                    If metodo = Ventas.MetodoMixto Then
                                        PagarMixto()
                                        Return
                                    End If
                                    ElegirPago(metodo)
                                    If metodo = "Efectivo" Then txtr.Focus() Else TxtCodigoP.Focus()
                                End Sub
            tip.SetToolTip(b, If(nombres(i) = Ventas.MetodoMixto, "Pagar con varias formas (F8)",
                              If(nombres(i) = Ventas.MetodoCredito, "Al crédito del cliente elegido (F11)", nombres(i) & " (" & teclas(i) & ")")))
            PanelTotales.Controls.Add(b)
            _botonesPago(i) = b
        Next
        ' Solo lo nuevo: volver a recorrer todo el panel de totales tardaba hasta 60 ms al abrir Ventas.
        Tema.Aplicar(titulo)
        For Each b As Button In _botonesPago
            Tema.Aplicar(b)
        Next
        ElegirPago("Efectivo")
    End Sub

    Private _billetes As Button()

    ''' <summary>
    ''' Debajo de "Recibido", botones con el monto exacto y los billetes redondos siguientes:
    ''' un clic pone ese monto en efectivo (Enter cobra).
    ''' </summary>
    Private Sub CrearBilletes()
        Dim esc As Double = PanelTotales.Width / 300.0
        Dim px = Function(v As Integer) CInt(Math.Round(v * esc))
        Dim alto As Integer = px(30)
        Dim arriba As Integer = txtr.Bottom + px(4)
        For Each c As Control In PanelTotales.Controls
            If c.Top > txtr.Top + px(4) Then c.Top += alto
        Next
        ' "Cobrar" un poco más bajo para que todo siga cabiendo con la ventana al mínimo.
        Dim menos As Integer = px(8)
        btnCobrar.Height -= menos
        For Each c As Control In PanelTotales.Controls
            If c.Top > btnCobrar.Top Then c.Top -= menos
        Next
        AcomodarEstado()
        Const Cuantos As Integer = 4
        Dim ancho As Integer = (btnCobrar.Width - px(4) * (Cuantos - 1)) \ Cuantos
        _billetes = New Button(Cuantos - 1) {}
        For i As Integer = 0 To Cuantos - 1
            Dim b As New Button() With {.FlatStyle = FlatStyle.Flat, .UseVisualStyleBackColor = False, .TabStop = False,
                                        .Font = New Font("Segoe UI", 8.5F), .BackColor = Color.White, .Visible = False}
            b.FlatAppearance.BorderColor = Color.FromArgb(209, 213, 219)
            b.SetBounds(btnCobrar.Left + i * (ancho + px(4)), arriba, ancho, px(26))
            AddHandler b.Click, Sub(snd As Object, ev As EventArgs)
                                    Dim monto As Decimal = CDec(DirectCast(snd, Button).Tag)
                                    If Not EsEfectivo() Then ElegirPago("Efectivo")
                                    txtr.Text = monto.ToString("0.00", Globalization.CultureInfo.CurrentCulture)
                                    txtr.Focus()
                                    txtr.SelectionStart = txtr.Text.Length
                                End Sub
            PanelTotales.Controls.Add(b)
            _billetes(i) = b
        Next
        For Each b As Button In _billetes
            Tema.Aplicar(b)
        Next
    End Sub

    Private Sub ActualizarBilletes()
        If _billetes Is Nothing Then Return
        Dim montos As List(Of Decimal) = TotalesVenta.BilletesSugeridos(If(_carrito.Rows.Count = 0, 0D, _total), _billetes.Length)
        For i As Integer = 0 To _billetes.Length - 1
            Dim b As Button = _billetes(i)
            b.Visible = i < montos.Count
            If Not b.Visible Then Continue For
            b.Tag = montos(i)
            b.Text = If(i = 0, "Exacto", montos(i).ToString("N0"))
            b.AccessibleName = "Recibido " & ImpresorTicket.Dinero(montos(i))
        Next
    End Sub

    Private Sub AcomodarEstado()
        Dim margen As Integer = CInt(Math.Round(12 * PanelTotales.Width / 300.0))
        lblEstado.SetBounds(btnimprimirticket.Left, btnimprimirticket.Bottom + margen,
                            btnVistaPrevia.Right - btnimprimirticket.Left,
                            Math.Max(margen * 3, PanelTotales.ClientSize.Height - btnimprimirticket.Bottom - margen * 2))
        MostrarEstado()
    End Sub

    Private ReadOnly _ayudaEstado As New ToolTip()
    Private _estadoCompleto As String = ""

    ''' <summary>
    ''' Muestra del texto de atajos los renglones que caben enteros (en 1024x768 no caben todos);
    ''' el texto completo se ve al pasar el mouse.
    ''' </summary>
    Private Sub MostrarEstado()
        If _estadoCompleto = "" Then Return
        Dim lineas As New List(Of String)(_estadoCompleto.Split({vbCrLf}, StringSplitOptions.None))
        Dim medida As New Size(Math.Max(1, lblEstado.Width), Integer.MaxValue)
        Do While lineas.Count > 1 AndAlso
                 TextRenderer.MeasureText(String.Join(vbCrLf, lineas), lblEstado.Font, medida, TextFormatFlags.WordBreak).Height > lblEstado.Height
            lineas.RemoveAt(lineas.Count - 1)
        Loop
        lblEstado.Text = String.Join(vbCrLf, lineas)
        _ayudaEstado.SetToolTip(lblEstado, _estadoCompleto)
    End Sub

    ''' <summary>Cobra con varias formas de pago (parte con tarjeta, parte en efectivo…).</summary>
    Private Sub PagarMixto()
        DataGridView1.EndEdit()
        If _carrito.Rows.Count = 0 Then
            Avisar("Agregue al menos un producto antes de cobrar.", False)
            TxtCodigoP.Focus()
            Return
        End If
        Dim pagos As List(Of PagoVenta) = Ui.PedirPagos(Me, _total)
        If pagos Is Nothing Then Return
        ElegirPago(Ventas.MetodoMixto)
        _pagosMixtos = pagos
        Cobrar()
    End Sub

    Private Sub ElegirPago(metodo As String)
        _metodo = metodo
        _pagosMixtos = Nothing
        For Each b As Button In _botonesPago
            Dim activo As Boolean = String.Equals(Convert.ToString(b.Tag), metodo, StringComparison.OrdinalIgnoreCase)
            Tema.MarcarElegido(b, activo)
            If Tema.AltoContraste Then Continue For
            b.BackColor = If(activo, Tema.Acento, Color.White)
            b.ForeColor = If(activo, Color.White, Color.FromArgb(31, 41, 55))
            b.FlatAppearance.BorderColor = Color.FromArgb(209, 213, 219)
            b.FlatAppearance.BorderSize = If(activo, 0, 1)
            b.Invalidate()
        Next
        Dim efectivo As Boolean = EsEfectivo()
        txtr.Enabled = efectivo
        If Not efectivo Then txtr.Clear()
        Label17.Text = If(efectivo, "Recibido", "Recibido (" & metodo.ToLowerInvariant() & ")")
        CalcularCambio()
    End Sub

    Private Function EsEfectivo() As Boolean
        Return String.Equals(_metodo, "Efectivo", StringComparison.OrdinalIgnoreCase)
    End Function

    ''' <summary>Si la caja está cerrada ofrece abrirla. Devuelve False si se debe cancelar el cobro.</summary>
    Private Function CajaLista() As Boolean
        Try
            If Caja.TurnoAbiertoId() > 0 Then Return True
        Catch ex As Exception
            Avisar(BD.MensajeError(ex), False)
            Return False
        End Try
        Dim nada As String = ""
        Dim monto As Decimal? = Ui.PedirMonto(Me, "Abrir caja",
            "La caja está cerrada. Para cobrar, ábrala con el efectivo que hay en el cajón:", nada, False, "0")
        If Not monto.HasValue Then
            Avisar("Venta no cobrada: la caja está cerrada.", False)
            Return False
        End If
        Try
            Caja.Abrir(monto.Value)
            Return True
        Catch ex As Exception
            Avisar(BD.MensajeError(ex), False)
            Return False
        End Try
    End Function

    Private Sub MostrarNumeroFactura()
        Try
            If Fiscal.Activo Then
                Dim siguiente As String = Fiscal.SiguienteNumeroFiscal()
                lblFactura.Text = If(siguiente = "", "Sin CAI vigente", "Factura " & siguiente)
                Return
            End If
            lblFactura.Text = "Ticket N° " & Ventas.SiguienteNumero().ToString("000000")
        Catch ex As Exception
            lblFactura.Text = "Sin conexión"
            Avisar(BD.MensajeError(ex), False)
        End Try
    End Sub

    Private Sub Avisar(mensaje As String, bien As Boolean)
        lblProducto.Text = mensaje
        lblProducto.ForeColor = If(bien, ColorBien, ColorMal)
        If Not bien Then System.Media.SystemSounds.Exclamation.Play()
    End Sub

    ' ------------------------------------------------------------------
    ' Agregar productos (teclado, lector USB o celular)
    ' ------------------------------------------------------------------

    ''' <summary>Qué imprimen las etiquetas de la báscula ("" = no se usa) y cuántas cifras son el producto.</summary>
    Private _basculaModo As String = Bascula.ModoNinguno
    Private _basculaDigitos As Integer = 5

    ''' <summary>Busca el producto por código o código de barras y lo suma al carrito.</summary>
    Private Function AgregarProducto(texto As String, cantidad As Decimal) As ResultadoLectura
        texto = texto.Trim()
        If texto = "" Then Return New ResultadoLectura(False, "Escriba o escanee un código.")
        If CarritoBloqueado() Then Return New ResultadoLectura(False, "Primero hay que saber si el cobro anterior se guardó. Cobre de nuevo cuando vuelva la conexión.")

        Dim p As DataRow
        Try
            ' Por código, código de barras o cualquiera de sus otros códigos.
            p = Catalogo.BuscarParaVender(texto)
        Catch ex As Exception
            Return New ResultadoLectura(False, BD.MensajeError(ex))
        End Try
        ' Una etiqueta de báscula trae el producto y el peso (o el precio) en el mismo código.
        Dim etiqueta As LecturaBascula = If(p Is Nothing, Bascula.Leer(texto, _basculaModo, _basculaDigitos), Nothing)
        If etiqueta IsNot Nothing Then
            Try
                p = Bascula.Producto(etiqueta.Codigo)
            Catch ex As Exception
                Return New ResultadoLectura(False, BD.MensajeError(ex))
            End Try
            If p Is Nothing Then Return New ResultadoLectura(False, "Etiqueta de báscula: no hay un producto con el código " & etiqueta.Codigo & ".")
            If Not Convert.ToBoolean(p("fraccionable")) Then
                Return New ResultadoLectura(False, Convert.ToString(p("descripcion")) & " no está marcado ""por peso o medida"" (Productos → Más opciones).")
            End If
            If etiqueta.EsPrecio Then
                Dim c As Decimal? = Bascula.CantidadPorPrecio(etiqueta.Valor, Convert.ToDecimal(p("precio")))
                If Not c.HasValue Then Return New ResultadoLectura(False, Convert.ToString(p("descripcion")) & " no tiene precio.")
                cantidad = c.Value
            Else
                cantidad = etiqueta.Valor
            End If
        End If
        If p Is Nothing Then Return New ResultadoLectura(False, "No existe un producto con el código " & texto)

        Dim codigo As String = Convert.ToString(p("codigo"))
        Dim descripcion As String = Convert.ToString(p("descripcion"))
        Dim precio As Decimal = Convert.ToDecimal(p("precio"))
        Dim stock As Decimal = Convert.ToDecimal(p("stock"))
        Dim impuesto As String = Impuestos.Normalizar(Convert.ToString(p("impuesto")))
        Dim unidad As String = Convert.ToString(p("unidad"))
        If Not Cantidades.Valida(cantidad) OrElse cantidad <= 0D Then
            Return New ResultadoLectura(False, "La cantidad lleva como máximo " & Cantidades.Decimales & " decimales.")
        End If
        If Not Convert.ToBoolean(p("fraccionable")) AndAlso Not Cantidades.EsEntera(cantidad) Then
            Return New ResultadoLectura(False, descripcion & " se vende por unidades enteras (no acepta " & Cantidades.Texto(cantidad) & ").")
        End If

        Dim fila As DataRow = Nothing
        For Each f As DataRow In _carrito.Rows
            If String.Equals(Convert.ToString(f("Codigo")), codigo, StringComparison.OrdinalIgnoreCase) Then fila = f
        Next
        Dim enCarrito As Decimal = If(fila Is Nothing, 0D, Convert.ToDecimal(fila("Cantidad")))
        Dim controla As Boolean = Convert.ToBoolean(p("controla_stock"))

        If controla Then
            If stock <= 0 Then Return New ResultadoLectura(False, descripcion & ": producto agotado.")
            If enCarrito + cantidad > stock Then
                Return New ResultadoLectura(False, descripcion & ": solo hay " & Cantidades.ConUnidad(stock, unidad) & " en stock.")
            End If
        End If

        If fila Is Nothing Then
            fila = _carrito.Rows.Add(codigo, descripcion, cantidad, precio, Nothing, stock, impuesto)
        Else
            fila("Cantidad") = enCarrito + cantidad
            fila("Stock") = stock
            fila("Impuesto") = impuesto
        End If
        PonerDatosDePrecio(fila, p)
        Recalcular()
        Return New ResultadoLectura(True, descripcion & "  x" & Cantidades.ConUnidad(enCarrito + cantidad, unidad) & "  " & ImpresorTicket.Dinero(Convert.ToDecimal(fila("Precio"))))
    End Function

    ''' <summary>Guarda en la fila del carrito el precio normal, el de mayoreo y si lleva stock.</summary>
    Private Sub PonerDatosDePrecio(fila As DataRow, p As DataRow)
        fila("PrecioBase") = Convert.ToDecimal(p("precio"))
        fila("PrecioNormal") = PrecioDeLista(Convert.ToString(fila("Codigo")), Convert.ToDecimal(p("precio")))
        fila("PrecioMayoreo") = If(p.IsNull("precio_mayoreo"), CObj(DBNull.Value), p("precio_mayoreo"))
        fila("MayoreoDesde") = Convert.ToInt32(p("mayoreo_desde"))
        fila("ControlaStock") = Convert.ToBoolean(p("controla_stock"))
        fila("Fraccionable") = Convert.ToBoolean(p("fraccionable"))
        fila("Unidad") = Convert.ToString(p("unidad"))
        fila("ConSerie") = p.Table.Columns.Contains("usa_series") AndAlso Convert.ToBoolean(p("usa_series"))
        AplicarPrecio(fila)
    End Sub

    ''' <summary>
    ''' Pone el precio que corresponde a la cantidad (el de mayoreo desde cierta cantidad). Un
    ''' precio rebajado se respeta mientras siga siendo menor que el de lista.
    ''' </summary>
    ''' <summary>Lista de precio del cliente elegido (Nothing = precio normal).</summary>
    Private _lista As ListaDePrecio

    Private Function PrecioDeLista(codigo As String, precioNormal As Decimal) As Decimal
        Return If(_lista Is Nothing, precioNormal, _lista.Precio(codigo, precioNormal))
    End Function

    ''' <summary>Vuelve a poner el precio de cada renglón según la lista del cliente.</summary>
    Private Sub AplicarLista()
        For Each fila As DataRow In _carrito.Rows
            If fila.IsNull("PrecioBase") Then Continue For
            fila("PrecioNormal") = PrecioDeLista(Convert.ToString(fila("Codigo")), Convert.ToDecimal(fila("PrecioBase")))
            AplicarPrecio(fila)
        Next
    End Sub

    Private Shared Sub AplicarPrecio(fila As DataRow)
        If fila.IsNull("PrecioNormal") Then Return
        Dim mayoreo As Decimal? = If(fila.IsNull("PrecioMayoreo"), CType(Nothing, Decimal?), Convert.ToDecimal(fila("PrecioMayoreo")))
        Dim cantidad As Decimal = If(fila.IsNull("Cantidad"), 1D, Convert.ToDecimal(fila("Cantidad")))
        Dim precio As Decimal = Catalogo.PrecioPara(Convert.ToDecimal(fila("PrecioNormal")), mayoreo, Convert.ToInt32(fila("MayoreoDesde")), cantidad)
        If Not fila.IsNull("PrecioLista") Then
            If Not fila.IsNull("Precio") AndAlso Convert.ToDecimal(fila("Precio")) < precio Then
                If Convert.ToDecimal(fila("PrecioLista")) <> precio Then fila("PrecioLista") = precio
                Return
            End If
            fila("PrecioLista") = DBNull.Value
        End If
        If fila.IsNull("Precio") OrElse Convert.ToDecimal(fila("Precio")) <> precio Then fila("Precio") = precio
    End Sub

    ''' <summary>Agrega lo que está escrito en la caja de código (Enter, botón Agregar o lector USB).</summary>
    Private Sub AgregarDesdeCaja()
        Dim cantidad As Decimal = CantidadEscrita()

        Dim texto As String = TxtCodigoP.Text.Trim()
        If texto = "" Then
            TxtCodigoP.Focus()
            Return
        End If
        ' "3*código" (o escribir 3* y escanear): agrega 3 de una vez. "1.5*código": kilo y medio.
        Dim m As System.Text.RegularExpressions.Match = System.Text.RegularExpressions.Regex.Match(texto, "^(\d{1,4}(?:[.,]\d{1,3})?)\s*\*\s*(\S.*)$")
        If m.Success Then
            Dim n As Decimal
            If Cantidades.Leer(m.Groups(1).Value, n) AndAlso n > 0D Then
                cantidad = n
                texto = m.Groups(2).Value.Trim()
            End If
        End If

        Dim r As ResultadoLectura = AgregarProducto(texto, cantidad)
        If Not r.Ok AndAlso r.Mensaje.StartsWith("No existe") Then
            ' No es un código: se busca por nombre para elegir de la lista.
            Dim elegido As String = SelectorProducto.Elegir(Me, texto)
            If elegido IsNot Nothing Then r = AgregarProducto(elegido, cantidad)
        End If

        Avisar(r.Mensaje, r.Ok)
        TxtCodigoP.Clear()
        TxtCantidadP.Text = "1"
        TxtCodigoP.Focus()
    End Sub

    ''' <summary>Llega un código leído con la cámara del celular.</summary>
    Private Function CodigoDesdeCelular(codigo As String) As ResultadoLectura
        Dim r As ResultadoLectura = AgregarProducto(codigo, 1)
        Avisar(r.Mensaje, r.Ok)
        Return r
    End Function

    Private Sub TxtCodigoP_KeyDown(sender As Object, e As KeyEventArgs) Handles TxtCodigoP.KeyDown, TxtCantidadP.KeyDown
        If e.KeyCode = Keys.Enter Then
            e.SuppressKeyPress = True
            AgregarDesdeCaja()
        End If
    End Sub

    Private Sub btnAgregar_Click(sender As Object, e As EventArgs) Handles btnAgregar.Click
        AgregarDesdeCaja()
    End Sub

    ''' <summary>La cantidad de la caja (1 si está vacía o no es válida). Acepta decimales: 1.5</summary>
    Private Function CantidadEscrita() As Decimal
        Dim cantidad As Decimal
        If Not Cantidades.Leer(TxtCantidadP.Text, cantidad) OrElse cantidad <= 0D Then cantidad = 1D
        Return cantidad
    End Function

    Private Sub BtnBuscarP_Click(sender As Object, e As EventArgs) Handles BtnBuscarP.Click
        Dim cantidad As Decimal = CantidadEscrita()
        Dim elegido As String = SelectorProducto.Elegir(Me, TxtCodigoP.Text.Trim())
        If elegido IsNot Nothing Then
            Dim r As ResultadoLectura = AgregarProducto(elegido, cantidad)
            Avisar(r.Mensaje, r.Ok)
            TxtCodigoP.Clear()
            TxtCantidadP.Text = "1"
        End If
        TxtCodigoP.Focus()
    End Sub

    Private Sub TxtCantidadP_KeyPress(sender As Object, e As KeyPressEventArgs) Handles TxtCantidadP.KeyPress
        ' Números y un solo separador decimal (punto o coma) para los productos por peso.
        Dim separador As Boolean = (e.KeyChar = "."c OrElse e.KeyChar = ","c)
        If separador AndAlso (TxtCantidadP.Text.Contains(".") OrElse TxtCantidadP.Text.Contains(",")) Then separador = False
        If Not Char.IsDigit(e.KeyChar) AndAlso Not Char.IsControl(e.KeyChar) AndAlso Not separador Then e.Handled = True
    End Sub

    ' ------------------------------------------------------------------
    ' Carrito
    ' ------------------------------------------------------------------

    Private Sub DataGridView1_CellEndEdit(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellEndEdit
        If e.RowIndex < 0 OrElse e.RowIndex >= _carrito.Rows.Count Then Return
        Dim fila As DataRow = _carrito.Rows(e.RowIndex)
        Dim cantidad As Decimal = If(fila.IsNull("Cantidad"), 1D, Convert.ToDecimal(fila("Cantidad")))
        Dim stock As Decimal = Convert.ToDecimal(fila("Stock"))
        Dim unidad As String = If(fila.IsNull("Unidad"), "", Convert.ToString(fila("Unidad")))
        Dim fraccionable As Boolean = Not fila.IsNull("Fraccionable") AndAlso Convert.ToBoolean(fila("Fraccionable"))
        cantidad = Math.Round(cantidad, Cantidades.Decimales)
        If Not fraccionable AndAlso Not Cantidades.EsEntera(cantidad) Then
            cantidad = Math.Max(1D, Math.Round(cantidad))
            Avisar(Convert.ToString(fila("Producto")) & " se vende por unidades enteras.", False)
        End If
        If cantidad <= 0D Then cantidad = 1D
        If (fila.IsNull("ControlaStock") OrElse Convert.ToBoolean(fila("ControlaStock"))) AndAlso cantidad > stock Then
            cantidad = If(fraccionable, stock, Math.Floor(stock))
            Avisar(Convert.ToString(fila("Producto")) & ": solo hay " & Cantidades.ConUnidad(stock, unidad) & " en stock.", False)
        End If
        fila("Cantidad") = cantidad
        Recalcular()
    End Sub

    Private Sub DataGridView1_CellBeginEdit(sender As Object, e As DataGridViewCellCancelEventArgs) Handles DataGridView1.CellBeginEdit
        ' Mientras no se sepa si el cobro anterior se guardó, el carrito no cambia.
        If _verificarCobro AndAlso CarritoBloqueado() Then e.Cancel = True
    End Sub

    Private Sub DataGridView1_DataError(sender As Object, e As DataGridViewDataErrorEventArgs) Handles DataGridView1.DataError
        ' Si escriben letras en Cantidad se cancela la edición en lugar de mostrar un error técnico.
        e.Cancel = False
        DataGridView1.CancelEdit()
    End Sub

    Private Sub btneliminar_Click(sender As Object, e As EventArgs) Handles btneliminar.Click
        QuitarSeleccionado()
    End Sub

    Private Sub QuitarSeleccionado()
        If DataGridView1.CurrentRow Is Nothing Then
            Avisar("Seleccione el producto que quiere quitar.", False)
            Return
        End If
        If CarritoBloqueado() Then Return
        Dim fila As DataRow = _carrito.Rows(DataGridView1.CurrentRow.Index)
        Seguridad.Anotar("Producto quitado", Convert.ToString(fila("Producto")) & " x" & Cantidades.Texto(Convert.ToDecimal(fila("Cantidad"))) & " antes de cobrar", "")
        _carrito.Rows.Remove(fila)
        Recalcular()
        TxtCodigoP.Focus()
    End Sub

    Private Sub buttonNuevo_Click(sender As Object, e As EventArgs) Handles buttonNuevo.Click
        If Not ConfirmarDescartar() Then Return
        LimpiarVenta()
        lblProducto.Text = "Listo para escanear."
        lblProducto.ForeColor = ColorNormal
    End Sub

    ''' <summary>True si hay productos en el carrito sin cobrar (para no perderlos al salir de Ventas).</summary>
    Public ReadOnly Property TieneVentaEnCurso As Boolean
        Get
            Return _carrito.Rows.Count > 0
        End Get
    End Property

    ''' <summary>
    ''' Pregunta antes de descartar el carrito. Si el último cobro quedó en duda, primero averigua si
    ''' se guardó. Devuelve True si se puede seguir (no había nada, o se aceptó descartar).
    ''' </summary>
    Public Function ConfirmarDescartar() As Boolean
        If _carrito.Rows.Count = 0 Then Return True
        If _verificarCobro Then
            Dim numero As Integer
            Try
                numero = Ventas.NumeroPorUid(_ventaUid)
            Catch ex As Exception
                Return Ui.Mensaje("Todavía no se puede saber si el último cobro se guardó (no hay conexión)." & vbCrLf & vbCrLf &
                                       "Si descarta el carrito y sí se guardó, la venta queda hecha: revísela en Reportes cuando vuelva la conexión." & vbCrLf & vbCrLf &
                                       "¿Descartar el carrito de todos modos?", "Venta en duda",
                                       MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) = System.Windows.Forms.DialogResult.Yes
            End Try
            If numero > 0 Then
                ' Sí se guardó: se termina como un cobro normal (ticket, cambio, carrito limpio).
                _verificarCobro = False
                Cobrar()
                Return _carrito.Rows.Count = 0
            End If
            _verificarCobro = False
        End If
        If Ui.Mensaje("Hay " & _carrito.Rows.Count.ToString() & If(_carrito.Rows.Count = 1, " producto", " productos") &
                           " sin cobrar (" & ImpresorTicket.Dinero(_total) & ")." & vbCrLf & "¿Descartar esta venta?", "Venta sin cobrar",
                           MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) <> System.Windows.Forms.DialogResult.Yes Then Return False
        Seguridad.Anotar("Venta descartada", _carrito.Rows.Count.ToString() & " productos por " & ImpresorTicket.Dinero(_total), "")
        Return True
    End Function

    ''' <summary>
    ''' True (y avisa) si el carrito está bloqueado porque no se sabe si el último cobro se guardó.
    ''' Antes de decirlo, lo averigua: si no se guardó, se desbloquea; si se guardó, se termina el cobro.
    ''' </summary>
    Private Function CarritoBloqueado() As Boolean
        If Not _verificarCobro Then Return False
        Dim numero As Integer
        Try
            numero = Ventas.NumeroPorUid(_ventaUid)
        Catch ex As Exception
            Avisar("Sin conexión: no se sabe si el último cobro se guardó. No cambie el carrito; vuelva a cobrar (no se cobra dos veces).", False)
            Return True
        End Try
        _verificarCobro = False
        If numero = 0 Then
            Avisar("El cobro anterior no se guardó. Puede cambiar el carrito.", True)
            Return False
        End If
        Cobrar()                ' se guardó: se termina como un cobro normal
        Return True
    End Function

    ''' <summary>Cuenta de mesa que se está cobrando (0 = venta normal) y el nombre de la mesa.</summary>
    Private _comandaId As Integer
    Private _mesa As String = ""

    ''' <summary>
    ''' Pasa al carrito la cuenta de una mesa (desde Mesas → Cobrar). Al guardar la venta, la
    ''' cuenta se cierra en la misma transacción.
    ''' </summary>
    Public Sub CargarComanda(comandaId As Integer)
        Try
            Dim c As Comanda = Comandas.Cargar(comandaId)
            If c Is Nothing OrElse c.Estado <> Comandas.Abierta Then
                Avisar("Esa cuenta ya no está abierta.", False)
                Return
            End If
            LimpiarVenta()
            Dim problemas As New List(Of String)()
            For Each l In Comandas.ParaCobrar(c)
                Dim r As ResultadoLectura = AgregarProducto(l.Key, l.Value)
                If Not r.Ok Then problemas.Add(r.Mensaje)
            Next
            _comandaId = c.Id
            _mesa = c.Mesa
            If problemas.Count > 0 Then
                Ui.Mensaje("Se pasó la cuenta, pero:" & vbCrLf & String.Join(vbCrLf, problemas), c.Mesa, MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End If
            Avisar("Cuenta de " & c.Mesa & ": revise y cobre. Si no la cobra, la mesa sigue abierta.", problemas.Count = 0)
        Catch ex As Exception
            Avisar(BD.MensajeError(ex), False)
        End Try
        TxtCodigoP.Focus()
    End Sub

    Private Sub LimpiarVenta()
        _comandaId = 0
        _mesa = ""
        _ventaUid = Guid.NewGuid().ToString()
        _verificarCobro = False
        _autorizacionDescuento = Nothing
        _autorizacionPrecio = Nothing
        _rafaga.Reiniciar()
        _carrito.Rows.Clear()
        _exentoDocumento = ""
        _lista = Nothing
        TxtCodigoDC.Clear()
        TxtNombreDC.Clear()
        TxtRucDC.Clear()
        TxtDniDC.Clear()
        TxtCodigoP.Clear()
        TxtCantidadP.Text = "1"
        txtr.Clear()
        txtcambio.Clear()
        CheckBox1.Checked = False
        If _botonesPago IsNot Nothing Then ElegirPago("Efectivo")
        Recalcular()
        MostrarNumeroFactura()
        TxtCodigoP.Focus()
    End Sub

    ' ------------------------------------------------------------------
    ' Totales
    ' ------------------------------------------------------------------

    ''' <summary>Productos del carrito como líneas de venta.</summary>
    ''' <summary>Documento de exoneración del cliente elegido ("" = cobra con ISV).</summary>
    Private _exentoDocumento As String = ""

    ''' <summary>
    ''' Pide el número de serie o IMEI de cada unidad de los productos que lo llevan (se puede
    ''' escanear o elegir de los que hay en la tienda). Devuelve False si el cajero cancela.
    ''' </summary>
    Private Function PedirSeriesDelCarrito() As Boolean
        For Each f As DataRow In _carrito.Rows
            If f.IsNull("ConSerie") OrElse Not Convert.ToBoolean(f("ConSerie")) Then Continue For
            Dim cantidad As Integer = CInt(Convert.ToDecimal(f("Cantidad")))
            Dim escritas As List(Of String) = Series.Separar(If(f.IsNull("Series"), "", Convert.ToString(f("Series"))))
            If escritas.Count = cantidad Then Continue For
            If escritas.Count > cantidad Then escritas = escritas.Take(cantidad).ToList()
            Dim elegidas As List(Of String)
            Try
                elegidas = Ui.PedirSeries(Me, Convert.ToString(f("Producto")), cantidad, Series.Disponibles(Convert.ToString(f("Codigo"))), escritas)
            Catch ex As Exception
                Avisar(BD.MensajeError(ex), False)
                Return False
            End Try
            If elegidas Is Nothing Then
                Avisar("Falta el número de serie de " & Convert.ToString(f("Producto")) & ": no se cobró.", False)
                Return False
            End If
            f("Series") = String.Join(vbCrLf, elegidas)
        Next
        Return True
    End Function

    Private Function LineasDelCarrito() As List(Of LineaVenta)
        Dim lineas As New List(Of LineaVenta)()
        For Each f As DataRow In _carrito.Rows
            Dim l As New LineaVenta()
            l.Codigo = Convert.ToString(f("Codigo"))
            l.Descripcion = Convert.ToString(f("Producto"))
            l.Cantidad = Convert.ToDecimal(f("Cantidad"))
            l.Precio = Convert.ToDecimal(f("Precio"))
            If Not f.IsNull("PrecioLista") Then l.PrecioLista = Convert.ToDecimal(f("PrecioLista"))
            Dim tipo As String = Impuestos.Normalizar(Convert.ToString(f("Impuesto")))
            ' Con precios que incluyen el ISV, el exonerado paga el precio sin ISV (igual que en el servidor).
            If _exentoDocumento <> "" AndAlso _preciosConIsv Then
                l.Precio = TotalesVenta.PrecioSinIsv(l.Precio, tipo, _tasaGeneral, _tasaEspecial)
                If l.PrecioLista > 0D Then l.PrecioLista = TotalesVenta.PrecioSinIsv(l.PrecioLista, tipo, _tasaGeneral, _tasaEspecial)
            End If
            l.Impuesto = If(_exentoDocumento <> "", Impuestos.Exento, tipo)
            If Not f.IsNull("Series") Then l.Series = Series.Separar(Convert.ToString(f("Series")))
            lineas.Add(l)
        Next
        Return lineas
    End Function

    Private Sub Recalcular()
        ' Al cambiar una cantidad, el precio por mayor entra o sale solo.
        For Each fila As DataRow In _carrito.Rows
            AplicarPrecio(fila)
        Next
        Dim t As TotalesVenta = TotalesVenta.Calcular(LineasDelCarrito(),
                                                      If(CheckBox1.Checked, _descuentoPorc, 0D), _tasaGeneral, _tasaEspecial, _preciosConIsv)
        _totales = t
        _subtotal = t.Subtotal
        _descuento = t.Descuento
        _impuesto = t.Impuesto
        _total = t.Total

        TxtSubTotal.Text = _subtotal.ToString("N2")
        TxtDescuento.Text = If(_descuento > 0, "-" & _descuento.ToString("N2"), 0D.ToString("N2"))
        TxtImpuesto.Text = _impuesto.ToString("N2")
        TxtTotal.Text = ImpresorTicket.Dinero(_total)
        If _carritoVacio IsNot Nothing Then _carritoVacio.Visible = (_carrito.Rows.Count = 0)
        ActualizarBilletes()
        CalcularCambio()
    End Sub

    ''' <summary>Convierte el texto de "Total Recibido" a número. Vacío cuenta como pago exacto.</summary>
    Private Function LeerRecibido(ByRef recibido As Decimal) As Boolean
        Dim texto As String = txtr.Text.Trim()
        If texto = "" OrElse Not EsEfectivo() Then
            recibido = _total
            Return True
        End If
        Return Util.LeerDecimal(texto, recibido) AndAlso recibido >= 0
    End Function

    Private Sub CalcularCambio()
        Dim recibido As Decimal
        If txtr.Text.Trim() <> "" AndAlso LeerRecibido(recibido) AndAlso recibido >= _total Then
            txtcambio.Text = TotalesVenta.Cambio(recibido, _total).ToString("N2")
        Else
            txtcambio.Text = ""
        End If
    End Sub

    Private Sub CheckBox1_CheckedChanged(sender As Object, e As EventArgs) Handles CheckBox1.CheckedChanged
        If _cambiandoDescuento Then Return
        If _verificarCobro Then
            _cambiandoDescuento = True
            CheckBox1.Checked = Not CheckBox1.Checked
            _cambiandoDescuento = False
            CarritoBloqueado()
            Return
        End If
        If CheckBox1.Checked AndAlso Not Seguridad.PuedeSinAutorizacion(Seguridad.AccionDescuento) Then
            ' Un empleado da el descuento solo si un administrador lo autoriza en esta caja.
            Dim cancelado As Boolean
            _autorizacionDescuento = Ui.PedirAutorizacion(Me, Seguridad.AccionDescuento,
                                                          "Descuento del " & _descuentoPorc.ToString("0.##") & " % en esta venta.", cancelado)
            If cancelado Then
                _cambiandoDescuento = True
                CheckBox1.Checked = False
                _cambiandoDescuento = False
            End If
        ElseIf Not CheckBox1.Checked Then
            _autorizacionDescuento = Nothing
        End If
        Recalcular()
    End Sub

    Private Sub txtr_TextChanged(sender As Object, e As EventArgs) Handles txtr.TextChanged
        If txtr.Text = "" Then _rafaga.Reiniciar()
        CalcularCambio()
    End Sub

    Private Sub txtr_KeyPress(sender As Object, e As KeyPressEventArgs) Handles txtr.KeyPress
        If Not Char.IsControl(e.KeyChar) Then _rafaga.Tecla(_reloj.ElapsedMilliseconds)
    End Sub

    Private Sub txtr_KeyDown(sender As Object, e As KeyEventArgs) Handles txtr.KeyDown
        If e.KeyCode = Keys.Enter Then
            e.SuppressKeyPress = True
            If _rafaga.PareceLector Then
                ' Se escaneó un producto con el cursor en "Efectivo recibido": no se cobra, se agrega el producto.
                Dim codigo As String = txtr.Text.Trim()
                txtr.Clear()
                _rafaga.Reiniciar()
                TxtCodigoP.Text = codigo
                AgregarDesdeCaja()
                Return
            End If
            Cobrar()
        End If
    End Sub

    ' ------------------------------------------------------------------
    ' Cliente
    ' ------------------------------------------------------------------

    Private Sub BtnBuscar_Click(sender As Object, e As EventArgs) Handles BtnBuscar.Click
        Dim codigo As String = TxtCodigoDC.Text.Trim()
        Dim nombre As String = TxtNombreDC.Text.Trim()
        If codigo = "" AndAlso nombre = "" Then
            Avisar("Escriba el código o parte del nombre del cliente.", False)
            Return
        End If
        Try
            Dim t As DataTable
            If codigo <> "" Then
                t = BD.Consultar("SELECT codigo, nombre, ruc, dni, exento FROM clientes WHERE codigo = @c", "@c", codigo)
            Else
                t = BD.Consultar("SELECT codigo AS 'Código', nombre AS 'Nombre', ruc AS 'RTN', dni AS 'DNI', IF(exento = 1, 'Sí', '') AS 'Exento' FROM clientes " &
                                 "WHERE nombre LIKE @n OR ruc LIKE @n OR dni LIKE @n ORDER BY nombre LIMIT 200", "@n", "%" & nombre & "%")
            End If
            If t.Rows.Count = 0 Then
                Avisar("No se encontró el cliente.", False)
                Return
            End If
            Dim f As DataRow = t.Rows(0)
            If t.Rows.Count > 1 Then
                ' Varios clientes con ese nombre: se elige de la lista (nunca el primero a ciegas).
                f = Ui.ElegirFila(Me, "Elegir cliente", t.Rows.Count.ToString() & " clientes coinciden con """ & nombre & """.", t)
                If f Is Nothing Then Return
            End If
            TxtCodigoDC.Text = Convert.ToString(f(0))
            TxtNombreDC.Text = Convert.ToString(f(1))
            TxtRucDC.Text = Convert.ToString(f(2))
            TxtDniDC.Text = Convert.ToString(f(3))
            ' Cliente exonerado del ISV: se pide el número de su orden de compra exenta o constancia.
            Dim exento As Boolean = Convert.ToString(f(4)) = "Sí" OrElse Convert.ToString(f(4)) = "1" OrElse Convert.ToString(f(4)) = "True"
            _exentoDocumento = ""
            If exento Then
                Dim doc As String = InputBox("Este cliente está exonerado del ISV. Escriba el número de la orden de compra exenta, " &
                                             "constancia o registro (déjelo vacío para cobrar con ISV):", "Cliente exento").Trim()
                _exentoDocumento = doc
            End If
            ' Cliente con lista de precio: el carrito pasa a los precios de su lista.
            _lista = ListasPrecio.Cargar(ListasPrecio.DeCliente(TxtCodigoDC.Text))
            AplicarLista()
            Recalcular()
            Avisar("Cliente: " & TxtNombreDC.Text & If(_exentoDocumento <> "", " (exento, documento " & _exentoDocumento & ")", "") &
                   If(_lista IsNot Nothing, " — precios de la lista " & _lista.Nombre, ""), True)
        Catch ex As Exception
            Avisar(BD.MensajeError(ex), False)
        End Try
    End Sub

    Private Sub TxtCodigoDC_KeyDown(sender As Object, e As KeyEventArgs) Handles TxtCodigoDC.KeyDown
        If e.KeyCode = Keys.Enter Then
            e.SuppressKeyPress = True
            BtnBuscar.PerformClick()
        End If
    End Sub

    ' ------------------------------------------------------------------
    ' Cobro e impresión
    ' ------------------------------------------------------------------

    Private Function ArmarTicket() As DatosTicket
        Dim t As New DatosTicket()
        t.Fecha = DateTime.Now
        t.Cajero = txtcajero.Text.Trim()
        t.ClienteNombre = TxtNombreDC.Text.Trim()
        t.ClienteRuc = TxtRucDC.Text.Trim()
        t.ClienteDocumento = TxtDniDC.Text.Trim()
        t.ExentoDocumento = _exentoDocumento
        t.ComandaId = _comandaId
        t.Mesa = _mesa
        t.Lineas.AddRange(LineasDelCarrito())
        t.DescuentoPorc = If(CheckBox1.Checked, _descuentoPorc, 0D)
        t.AutorizacionDescuento = _autorizacionDescuento
        t.AutorizacionPrecio = _autorizacionPrecio
        t.ModoFiscal = _modoFiscal
        t.PonerTotales(_totales, _tasaGeneral, _tasaEspecial)
        t.PreciosConIsv = _preciosConIsv
        Dim recibido As Decimal
        If Not LeerRecibido(recibido) Then recibido = _total
        t.Recibido = recibido
        t.Cambio = TotalesVenta.Cambio(recibido, _total)
        t.MetodoPago = _metodo
        If _pagosMixtos IsNot Nothing Then
            t.MetodoPago = Ventas.MetodoMixto
            t.Pagos = _pagosMixtos.Select(Function(p) New PagoVenta(p.Metodo, p.Monto, p.Referencia)).ToList()
            t.Recibido = t.Pagos.Sum(Function(p) p.Monto)
            t.Cambio = 0D
        End If
        t.Uid = _ventaUid
        Return t
    End Function

    Private Sub Cobrar()
        DataGridView1.EndEdit()
        If _carrito.Rows.Count = 0 Then
            Avisar("Agregue al menos un producto antes de cobrar.", False)
            TxtCodigoP.Focus()
            Return
        End If
        Dim recibido As Decimal
        If _pagosMixtos Is Nothing AndAlso Not LeerRecibido(recibido) Then
            Avisar("El total recibido no es un número válido.", False)
            txtr.Focus()
            Return
        End If
        If _pagosMixtos Is Nothing AndAlso recibido < _total Then
            Avisar("La cantidad de efectivo no es suficiente. Faltan " & ImpresorTicket.Dinero(_total - recibido), False)
            txtr.Focus()
            Return
        End If
        If _pagosMixtos Is Nothing AndAlso EsEfectivo() AndAlso DetectorRafaga.MontoAbsurdo(recibido, _total) AndAlso
           Ui.Mensaje("¿De verdad recibió " & ImpresorTicket.Dinero(recibido) & " para un total de " & ImpresorTicket.Dinero(_total) & "?" & vbCrLf &
                           "El cambio sería " & ImpresorTicket.Dinero(recibido - _total) & ".", "Revise el efectivo recibido",
                           MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) <> System.Windows.Forms.DialogResult.Yes Then
            txtr.SelectAll()
            txtr.Focus()
            Return
        End If

        If Not CajaLista() Then Return
        If Not PedirSeriesDelCarrito() Then Return

        Dim ticket As DatosTicket = ArmarTicket()
        btnCobrar.Enabled = False
        Cursor = Cursors.WaitCursor
        Try
            Ventas.Guardar(ticket, TxtCodigoDC.Text)
            _verificarCobro = False
        Catch ex As VentaDistintaException
            ' Lo que quedó guardado es lo que vale: el carrito actual no se cobró.
            _verificarCobro = False
            Try
                _ultimoTicket = Ventas.Cargar(ex.Numero)
            Catch ex2 As Exception
                BD.Registrar(ex2)
            End Try
            Ui.Mensaje(ex.Message & vbCrLf & vbCrLf &
                            "El carrito de la pantalla NO se cobró y se va a vaciar. Si el cliente lleva algo más, cóbrelo en una venta nueva." & vbCrLf &
                            "Puede reimprimir el ticket guardado con ""Reimprimir"".",
                            "Este cobro ya estaba guardado", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            LimpiarVenta()
            Avisar("Ticket guardado: " & ex.Numero.ToString("000000") & " por " & ImpresorTicket.Dinero(ex.TotalGuardado) & ".", False)
            Return
        Catch ex As PrecioCambiadoException
            ' Un administrador cambió precios mientras el carrito estaba abierto: se ponen los nuevos.
            ActualizarPrecios()
            Ui.Mensaje(ex.Message & vbCrLf & vbCrLf & "Se pusieron los precios nuevos en el carrito. Revise el total y vuelva a cobrar.",
                            "Cobrar", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        Catch ex As Exception When TypeOf ex Is InvalidOperationException OrElse TypeOf ex Is ArgumentException OrElse TypeOf ex Is UnauthorizedAccessException
            ' El servidor rechazó la venta: no se guardó nada y el carrito se puede corregir.
            If TypeOf ex Is UnauthorizedAccessException Then
                _autorizacionDescuento = Nothing
                _autorizacionPrecio = Nothing
            End If
            ' Un pago mixto rechazado se vuelve a escribir (el total pudo cambiar).
            If _pagosMixtos IsNot Nothing Then ElegirPago("Efectivo")
            Ui.Mensaje("No se cobró la venta." & vbCrLf & BD.MensajeError(ex), "Cobrar", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        Catch ex As Exception
            ' Se cortó la conexión u otro fallo: no se sabe si se guardó. El carrito se bloquea hasta
            ' saberlo y se conserva el identificador del cobro: reintentar no duplica la venta.
            _verificarCobro = True
            Ui.Mensaje("No se pudo confirmar la venta." & vbCrLf & BD.MensajeError(ex) & vbCrLf & vbCrLf &
                            "No cambie el carrito. Vuelva a cobrar cuando vuelva la conexión: si ya se había guardado, no se cobrará dos veces.",
                            "Cobrar", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return
        Finally
            Cursor = Cursors.Default
            btnCobrar.Enabled = True
        End Try

        Dim aviso As String
        If ticket.YaExistia Then
            ' Se había guardado en el intento anterior: se usa la venta guardada, tal como quedó.
            Dim guardada As DatosTicket = Nothing
            Try
                guardada = Ventas.Cargar(ticket.Numero)
            Catch ex As Exception
                BD.Registrar(ex)
            End Try
            If guardada IsNot Nothing Then ticket = guardada
            aviso = "El ticket " & NumeroVisible(ticket) & " ya estaba guardado; no se cobró dos veces. Total " &
                    ImpresorTicket.Dinero(ticket.Total) & "."
        Else
            aviso = If(ticket.Fiscal IsNot Nothing, "Factura ", "Ticket N° ") & NumeroVisible(ticket) & " guardada (" & ticket.MetodoPago.ToLowerInvariant() & "). Total " &
                    ImpresorTicket.Dinero(ticket.Total) & If(ticket.Pagos.Any(Function(p) p.EsEfectivo), ".  Cambio: " & ImpresorTicket.Dinero(ticket.Cambio), ".")
        End If
        _ultimoTicket = ticket
        Dim bien As Boolean = True
        If chkImprimir.Checked Then
            Try
                ' Desde la segunda impresión del mismo ticket, sale como COPIA.
                ticket.EsCopia = Ventas.RegistrarImpresion(ticket.Numero) > 1
                ImpresorTicket.Imprimir(ImpresorTicket.Componer(ticket), AppConfig.AbrirCajon)
            Catch ex As Exception
                ' El comprobante queda en la cola de esta caja y se imprime después (barra de abajo).
                ColaImpresion.Encolar(ColaImpresion.TipoVenta, ticket.Numero, BD.MensajeError(ex))
                aviso &= vbCrLf & "No se imprimió el ticket: quedó en la cola para imprimirlo después. " &
                         BD.MensajeError(ex, "Revise que la impresora esté encendida, conectada y con papel.")
                bien = False
                ' El cajón se abre aparte: el cambio se puede entregar aunque el ticket no salga.
                If AppConfig.AbrirCajon AndAlso ticket.Pagos.Any(Function(p) p.EsEfectivo) Then
                    Try
                        ImpresorTicket.AbrirCajon()
                    Catch ex2 As Exception
                        BD.Registrar(ex2)
                    End Try
                End If
            End Try
        End If

        Dim cambio As Decimal = If(ticket.Pagos.Any(Function(p) p.EsEfectivo), ticket.Cambio, 0D)
        LimpiarVenta()
        If cambio > 0D Then
            ' El cambio queda a la vista, grande, hasta que se empieza la venta siguiente.
            txtcambio.Text = cambio.ToString("N2")
            aviso = "ENTREGUE CAMBIO: " & ImpresorTicket.Dinero(cambio) & vbCrLf & aviso
        End If
        Avisar(aviso, bien)
    End Sub

    ''' <summary>Vuelve a leer precio e impuesto de cada producto del carrito (después de un cambio de precios).</summary>
    Private Sub ActualizarPrecios()
        Try
            For Each f As DataRow In _carrito.Rows
                Dim p As DataTable = BD.Consultar("SELECT " & Catalogo.ColumnasVenta & " FROM productos p WHERE p.codigo = @c", "@c", Convert.ToString(f("Codigo")))
                If p.Rows.Count = 0 Then Continue For
                f("Impuesto") = Impuestos.Normalizar(Convert.ToString(p.Rows(0)("impuesto")))
                f("Stock") = Convert.ToDecimal(p.Rows(0)("stock"))
                PonerDatosDePrecio(f, p.Rows(0))
            Next
        Catch ex As Exception
            Avisar(BD.MensajeError(ex), False)
        End Try
        Recalcular()
    End Sub

    ''' <summary>Número que ve el cliente: el de la factura con CAI, o el de la venta.</summary>
    Private Shared Function NumeroVisible(t As DatosTicket) As String
        If t.Fiscal IsNot Nothing Then Return t.Fiscal.Numero
        Return t.Numero.ToString("000000")
    End Function

    Private Sub btnCobrar_Click(sender As Object, e As EventArgs) Handles btnCobrar.Click
        Cobrar()
    End Sub

    Private Sub btnimprimirticket_Click(sender As Object, e As EventArgs) Handles btnimprimirticket.Click
        Try
            If _ultimoTicket Is Nothing Then
                ' El último de quien usa esta caja: con varias cajas, el último de todos puede ser de otra persona.
                Dim ultimo As Integer = Ventas.UltimoNumeroDe(Seguridad.UsuarioActual)
                If ultimo > 0 Then _ultimoTicket = Ventas.Cargar(ultimo)
            End If
            If _ultimoTicket Is Nothing Then
                Avisar("Usted todavía no tiene ventas para reimprimir.", False)
                Return
            End If
            _ultimoTicket.EsCopia = Ventas.RegistrarImpresion(_ultimoTicket.Numero) > 1
            ImpresorTicket.Imprimir(ImpresorTicket.Componer(_ultimoTicket))
            Avisar("Se reimprimió el ticket " & NumeroVisible(_ultimoTicket), True)
        Catch ex As Exception
            Avisar("No se pudo imprimir: " & BD.MensajeError(ex), False)
        End Try
    End Sub

    Private Sub btnVistaPrevia_Click(sender As Object, e As EventArgs) Handles btnVistaPrevia.Click
        Try
            Dim ticket As DatosTicket
            If _carrito.Rows.Count > 0 Then
                DataGridView1.EndEdit()
                ticket = ArmarTicket()
                ' Sin número: todavía no se cobró y no es un comprobante.
                ticket.EsVistaPrevia = True
            Else
                If _ultimoTicket Is Nothing Then
                    Dim ultimo As Integer = Ventas.UltimoNumeroDe(Seguridad.UsuarioActual)
                    If ultimo > 0 Then _ultimoTicket = Ventas.Cargar(ultimo)
                End If
                ticket = _ultimoTicket
            End If
            If ticket Is Nothing Then
                Avisar("Agregue productos para ver cómo queda el ticket.", False)
                Return
            End If
            ImpresorTicket.VistaPrevia(Me, ImpresorTicket.Componer(ticket))
        Catch ex As Exception
            Avisar(BD.MensajeError(ex), False)
        End Try
    End Sub

    ' ------------------------------------------------------------------
    ' Teclas rápidas y estado del lector
    ' ------------------------------------------------------------------

    Private Sub PuntoDeVenta_KeyDown(sender As Object, e As KeyEventArgs) Handles MyBase.KeyDown
        Select Case e.KeyCode
            Case Keys.F12
                e.Handled = True
                Cobrar()
            Case Keys.F2
                e.Handled = True
                BtnBuscarP.PerformClick()
            Case Keys.F3
                e.Handled = True
                TxtCodigoDC.Focus()
            Case Keys.F4
                e.Handled = True
                If CheckBox1.Visible Then CheckBox1.Checked = Not CheckBox1.Checked
            Case Keys.F9
                e.Handled = True
                Espera()
            Case Keys.F8
                e.SuppressKeyPress = True
                PagarMixto()
            Case Keys.F5, Keys.F6, Keys.F7
                e.Handled = True
                ElegirPago(Ventas.MetodosPago(e.KeyCode - Keys.F5))
                If EsEfectivo() Then txtr.Focus()
            Case Keys.F11
                e.Handled = True
                ElegirPago(Ventas.MetodoCredito)
            Case Keys.F10
                ' F10 activaría el menú de Windows: se usa para cotizar o apartar.
                e.Handled = True
                e.SuppressKeyPress = True
                MenuCotizarApartar()
            Case Keys.Delete
                If DataGridView1.Focused AndAlso Not DataGridView1.IsCurrentCellInEditMode Then
                    e.Handled = True
                    QuitarSeleccionado()
                End If
        End Select
    End Sub

    Private Const Atajos As String = vbCrLf & "F2 buscar · F3 cliente · F4 descuento · F9 espera · F10 cotizar/apartar" & vbCrLf &
                                     "F5 efectivo · F6 tarjeta · F7 transf. · F8 mixto · F11 crédito · F12 cobrar" & vbCrLf & "3*código agrega 3"

    Private Sub ActualizarEstadoLector()
        If ServidorEscaner.Activo Then
            _estadoCompleto = "Lector con celular encendido." & Atajos
            lblEstado.ForeColor = ColorBien
        Else
            _estadoCompleto = Atajos.TrimStart(ChrW(13), ChrW(10))
            lblEstado.ForeColor = Tema.Tenue
        End If
        MostrarEstado()
    End Sub

    Private Sub Timer1_Tick(sender As Object, e As EventArgs) Handles Timer1.Tick
        ActualizarEstadoLector()
    End Sub

End Class
