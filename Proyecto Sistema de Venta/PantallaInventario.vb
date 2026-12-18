''' <summary>
''' Inventario: existencias con filtros, entrada de mercadería, ajuste por conteo físico
''' y el kardex (historial de movimientos) del producto elegido.
''' </summary>
Public Class PantallaInventario
    Inherits Form

    Private ReadOnly _buscar As New TextBox()
    Private ReadOnly _filtros As Button()
    Private ReadOnly _resumen As Label
    Private ReadOnly _gProductos As DataGridView
    Private ReadOnly _gKardex As DataGridView
    Private ReadOnly _tituloKardex As Label
    Private _filtro As Integer = 0
    Private ReadOnly _espera As New Timer()

    Public Sub New()
        Ui.IniciarPantalla(Me)
        Text = "Inventario"

        Dim titulo As Label = Ui.Titulo("Inventario")
        Dim sub1 As Label = Ui.Etiqueta("Existencias, entradas de mercadería, ajustes por conteo y movimientos de cada producto.", True, 9.5F)
        sub1.Dock = DockStyle.Top : sub1.Height = 22

        ' ---- Barra de herramientas
        _buscar.Width = 300
        _buscar.Font = New Font("Segoe UI", 10.5F)
        _buscar.Margin = New Padding(0, 4, 12, 0)
        SetCue(_buscar, "Buscar producto o código")
        _buscar.AccessibleName = "Buscar producto o código"
        AddHandler _buscar.TextChanged, Sub(s As Object, e As EventArgs)
                                            _espera.Stop()
                                            _espera.Start()
                                        End Sub
        _espera.Interval = 300
        AddHandler _espera.Tick, Sub(s As Object, e As EventArgs)
                                     _espera.Stop()
                                     CargarProductos()
                                 End Sub

        Dim nombres As String() = {"Todos", "Con stock", "Bajo mínimo", "Agotados"}
        _filtros = New Button(nombres.Length - 1) {}
        For i As Integer = 0 To nombres.Length - 1
            Dim indice As Integer = i
            _filtros(i) = Ui.Boton(nombres(i), Ui.EstiloBoton.Secundario, 0, 104)
            _filtros(i).Margin = New Padding(0, 0, 6, 0)
            AddHandler _filtros(i).Click, Sub(s As Object, e As EventArgs)
                                              _filtro = indice
                                              MarcarFiltro()
                                              CargarProductos()
                                          End Sub
        Next

        Dim entrada As Button = Ui.Boton("Entrada de mercadería", Ui.EstiloBoton.Primario, Tema.IcoAgregar, 196)
        Dim ajuste As Button = Ui.Boton("Ajustar por conteo", Ui.EstiloBoton.Secundario, Tema.IcoEditar, 170)
        AddHandler entrada.Click, AddressOf RegistrarEntrada
        AddHandler ajuste.Click, AddressOf AjustarStock
        ajuste.Visible = Seguridad.Puede(Permiso.Inventario)
        Dim vencer As Button = Ui.Boton("Por vencer…", Ui.EstiloBoton.Secundario, 0, 130)
        AddHandler vencer.Click, AddressOf VerPorVencer
        Dim btnSerie As Button = Ui.Boton("Series / IMEI…", Ui.EstiloBoton.Secundario, 0, 130)
        AddHandler btnSerie.Click, AddressOf BuscarSerie

        Dim barra As New Panel()
        barra.Dock = DockStyle.Top
        barra.Height = 40
        Dim izq As FlowLayoutPanel = Ui.Fila(40, _buscar)
        izq.Dock = DockStyle.Fill
        izq.Controls.AddRange(_filtros)
        Dim der As New FlowLayoutPanel()
        der.Dock = DockStyle.Right
        der.Width = 660
        der.FlowDirection = FlowDirection.RightToLeft
        der.WrapContents = False
        der.Controls.Add(entrada)
        der.Controls.Add(ajuste)
        der.Controls.Add(vencer)
        der.Controls.Add(btnSerie)
        entrada.Margin = New Padding(0)
        barra.Controls.Add(izq)
        barra.Controls.Add(der)
        ' Si los filtros y los botones no caben en una fila, los botones bajan a una segunda (H-003).
        ' Se cuenta con los permisos: Visible vale False mientras la pantalla no se muestra.
        Dim derBotones As New List(Of Button) From {entrada, vencer, btnSerie}
        If Seguridad.Puede(Permiso.Inventario) Then derBotones.Insert(1, ajuste)
        AddHandler barra.Resize, Sub(s As Object, ev As EventArgs) AcomodarBarra(barra, izq, der, derBotones)

        _resumen = Ui.Etiqueta("", True, 9.5F)
        _resumen.Dock = DockStyle.Top
        _resumen.Height = 30

        ' ---- Productos y kardex
        _gProductos = Ui.Grilla()
        _gKardex = Ui.Grilla()
        Tema.MensajeVacia(_gProductos, "Ningún producto coincide con la búsqueda.")
        Tema.MensajeVacia(_gKardex, "Elija un producto para ver sus movimientos.")
        AddHandler _gProductos.DataBindingComplete, AddressOf PintarProductos
        AddHandler _gProductos.SelectionChanged, Sub(s As Object, e As EventArgs) CargarKardex()
        AddHandler _gKardex.DataBindingComplete, AddressOf PintarKardex

        Dim tProductos As Panel = Ui.Tarjeta()
        tProductos.Dock = DockStyle.Fill
        tProductos.Controls.Add(_gProductos)

        Dim tKardex As Panel = Ui.Tarjeta()
        tKardex.Dock = DockStyle.Right
        tKardex.Width = 520
        _tituloKardex = Ui.Etiqueta("Movimientos", False, 10.5F, True)
        _tituloKardex.Dock = DockStyle.Top : _tituloKardex.Height = 30
        _tituloKardex.AutoEllipsis = True
        tKardex.Controls.Add(_gKardex)
        tKardex.Controls.Add(_tituloKardex)

        Dim cuerpo As New Panel()
        cuerpo.Dock = DockStyle.Fill
        cuerpo.Controls.Add(tProductos)
        cuerpo.Controls.Add(Ui.Espacio(12, DockStyle.Right))
        cuerpo.Controls.Add(tKardex)

        Controls.Add(cuerpo)
        Controls.Add(_resumen)
        Controls.Add(barra)
        Controls.Add(Ui.Espacio(8))
        Controls.Add(sub1)
        Controls.Add(titulo)
        Ui.TerminarPantalla(Me)
    End Sub

    Private Declare Unicode Function SendMessage Lib "user32" Alias "SendMessageW" (hWnd As IntPtr, msg As Integer, wParam As IntPtr, lParam As String) As IntPtr

    ''' <summary>Texto gris de ayuda dentro de la caja de búsqueda.</summary>
    Private Shared Sub SetCue(t As TextBox, texto As String)
        t.AccessibleName = texto
        AddHandler t.HandleCreated, Sub(s As Object, e As EventArgs) SendMessage(t.Handle, &H1501, New IntPtr(1), texto)
    End Sub

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        MarcarFiltro()
        CargarProductos()
        _buscar.Focus()
    End Sub

    ''' <summary>Una fila si caben la búsqueda, los filtros y los botones; si no, los botones van en una segunda fila.</summary>
    Private Shared Sub AcomodarBarra(barra As Panel, izq As FlowLayoutPanel, der As FlowLayoutPanel, botones As List(Of Button))
        Dim fila As Integer = CInt(Math.Round(40 * barra.DeviceDpi / 96.0))
        Dim espacio As Integer = CInt(Math.Round(16 * barra.DeviceDpi / 96.0))
        Dim anchoDer As Integer = botones.Sum(Function(b) b.Width + b.Margin.Horizontal)
        Dim anchoIzq As Integer = izq.Controls.Cast(Of Control)().Sum(Function(c) c.Width + c.Margin.Horizontal)
        der.Width = anchoDer + 2
        If anchoIzq + espacio + anchoDer <= barra.ClientSize.Width Then
            If der.Dock <> DockStyle.Right Then der.Dock = DockStyle.Right
            If barra.Height <> fila Then barra.Height = fila
        Else
            If der.Dock <> DockStyle.Bottom Then der.Dock = DockStyle.Bottom
            der.Height = fila
            If barra.Height <> fila * 2 + espacio \ 2 Then barra.Height = fila * 2 + espacio \ 2
        End If
    End Sub

    Private Sub MarcarFiltro()
        For i As Integer = 0 To _filtros.Length - 1
            Dim activo As Boolean = (i = _filtro)
            Tema.MarcarElegido(_filtros(i), activo)
            If Tema.AltoContraste Then Continue For
            _filtros(i).BackColor = If(activo, Tema.Acento, Color.White)
            _filtros(i).ForeColor = If(activo, Color.White, Ui.TextoBoton)
            _filtros(i).FlatAppearance.BorderSize = If(activo, 0, 1)
        Next
    End Sub

    ' ------------------------------------------------------------------ Datos

    Private Function CodigoElegido() As String
        If _gProductos.CurrentRow Is Nothing Then Return Nothing
        Return Convert.ToString(_gProductos.CurrentRow.Cells("Código").Value)
    End Function

    Private Sub CargarProductos(Optional mantener As String = Nothing)
        If mantener Is Nothing Then mantener = CodigoElegido()
        Dim condicion As String
        Select Case _filtro
            Case 1 : condicion = "stock > 0"
            Case 2 : condicion = "stock > 0 AND stock <= stock_minimo"
            Case 3 : condicion = "stock <= 0"
            Case Else : condicion = "1 = 1"
        End Select
        Try
            Dim f As String = Ui.PatronBuscar(_buscar.Text)
            Dim donde As String = "WHERE activo = 1 AND controla_stock = 1 AND " & condicion &
                                  " AND (codigo LIKE @f OR descripcion LIKE @f OR nombre LIKE @f OR IFNULL(codigo_barras, '') LIKE @f) "
            ' Con un catálogo muy grande se muestran los primeros; los totales son de todos.
            Dim t As DataTable = BD.Consultar(
                "SELECT codigo AS 'Código', descripcion AS 'Descripción', genero AS 'Categoría', precio AS 'Precio', " &
                "stock AS 'Stock', stock_minimo AS 'Mínimo', " &
                "CASE WHEN stock <= 0 THEN 'Agotado' WHEN stock <= stock_minimo THEN 'Bajo mínimo' ELSE 'Disponible' END AS 'Estado', precio * stock AS 'Valor' FROM productos " &
                donde & "ORDER BY descripcion LIMIT " & (Ui.FilasMaximas + 1), "@f", f)
            Dim hayMas As Boolean = t.Rows.Count > Ui.FilasMaximas
            If hayMas Then t.Rows.RemoveAt(t.Rows.Count - 1)
            Tema.CargarGrilla(_gProductos, t, Sub()
                                                  Ui.ColumnasDinero(_gProductos, "Precio", "Valor")
                                                  Ui.ColumnasNumero(_gProductos, "Stock", "Mínimo")
                                                  _gProductos.Columns("Código").FillWeight = 95
                                                  _gProductos.Columns("Descripción").FillWeight = 220
                                                  _gProductos.Columns("Categoría").FillWeight = 125
                                                  _gProductos.Columns("Estado").FillWeight = 124
                                                  _gProductos.Columns("Mínimo").FillWeight = 76
                                              End Sub)

            Dim suma As DataRow = BD.Consultar("SELECT COUNT(*) AS n, COALESCE(SUM(stock), 0) AS u, COALESCE(SUM(precio * stock), 0) AS v FROM productos " & donde, "@f", f).Rows(0)
            Dim cuantos As Long = Convert.ToInt64(suma("n"))
            Dim unidades As Decimal = Convert.ToDecimal(suma("u"))
            Dim valor As Decimal = Convert.ToDecimal(suma("v"))
            Dim totales As DataTable = BD.Consultar(
                "SELECT SUM(stock <= 0) AS agotados, SUM(stock > 0 AND stock <= stock_minimo) AS bajos FROM productos WHERE activo = 1 AND controla_stock = 1")
            _resumen.ForeColor = Tema.Tenue
            _resumen.Text = cuantos.ToString("N0") & " productos" & If(hayMas, " (se muestran " & Ui.FilasMaximas.ToString("N0") & ": busque para ver otros)", "") &
                            "  ·  " & Cantidades.Texto(unidades) & " unidades  ·  Valor a precio de venta: " &
                            ImpresorTicket.Dinero(valor) & "      |      Agotados: " & Convert.ToString(totales.Rows(0)("agotados")) &
                            "  ·  Bajo mínimo: " & Convert.ToString(totales.Rows(0)("bajos"))

            If mantener IsNot Nothing Then
                For Each fila As DataGridViewRow In _gProductos.Rows
                    If String.Equals(Convert.ToString(fila.Cells("Código").Value), mantener, StringComparison.OrdinalIgnoreCase) Then
                        _gProductos.CurrentCell = fila.Cells("Descripción")
                        Exit For
                    End If
                Next
            End If
            CargarKardex()
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Inventario")
        End Try
    End Sub

    Private Sub CargarKardex()
        Dim codigo As String = CodigoElegido()
        If codigo Is Nothing Then
            _tituloKardex.Text = "Movimientos"
            _gKardex.DataSource = Nothing
            Return
        End If
        _tituloKardex.Text = "Movimientos · " & Convert.ToString(_gProductos.CurrentRow.Cells("Descripción").Value)
        Try
            Dim movimientos As DataTable = BD.Consultar(
                "SELECT fecha AS 'Fecha', tipo AS 'Tipo', cantidad AS 'Cant.', stock_resultante AS 'Saldo', referencia AS 'Referencia', usuario AS 'Usuario' " &
                "FROM movimientos_inventario WHERE producto_codigo = @c ORDER BY id DESC LIMIT 300", "@c", codigo)
            Tema.CargarGrilla(_gKardex, movimientos, Sub()
                                                         _gKardex.Columns("Fecha").DefaultCellStyle.Format = "dd/MM HH:mm"
                                                         _gKardex.Columns("Fecha").FillWeight = 92
                                                         _gKardex.Columns("Tipo").FillWeight = 74
                                                         _gKardex.Columns("Cant.").FillWeight = 48
                                                         _gKardex.Columns("Saldo").FillWeight = 50
                                                         _gKardex.Columns("Referencia").FillWeight = 130
                                                         _gKardex.Columns("Usuario").FillWeight = 66
                                                         Ui.ColumnasNumero(_gKardex, "Cant.", "Saldo")
                                                     End Sub)
        Catch ex As Exception
            _gKardex.DataSource = Nothing
        End Try
    End Sub

    Private Sub PintarProductos(sender As Object, e As DataGridViewBindingCompleteEventArgs)
        For Each fila As DataGridViewRow In _gProductos.Rows
            Dim stock As Decimal = Convert.ToDecimal(fila.Cells("Stock").Value)
            Dim minimo As Decimal = Convert.ToDecimal(fila.Cells("Mínimo").Value)
            If stock <= 0 Then
                fila.DefaultCellStyle.BackColor = Tema.FilaAgotada
            ElseIf stock <= minimo Then
                fila.DefaultCellStyle.BackColor = Tema.FilaBaja
            End If
        Next
    End Sub

    Private Sub PintarKardex(sender As Object, e As DataGridViewBindingCompleteEventArgs)
        For Each fila As DataGridViewRow In _gKardex.Rows
            Dim n As Decimal = Convert.ToDecimal(fila.Cells("Cant.").Value)
            fila.Cells("Cant.").Style.ForeColor = If(n < 0, Tema.Peligro, Tema.Exito)
        Next
    End Sub

    ' ------------------------------------------------------------------ Acciones

    Private Function ProductoParaMover(accion As String) As String
        Dim codigo As String = CodigoElegido()
        If codigo Is Nothing Then
            ' Si no hay uno marcado se puede buscar.
            codigo = SelectorProducto.Elegir(Me, _buscar.Text.Trim())
        End If
        If codigo Is Nothing Then Util.Advertir("Seleccione el producto para " & accion & ".", "Inventario")
        Return codigo
    End Function

    Private Sub RegistrarEntrada(sender As Object, e As EventArgs)
        Dim codigo As String = ProductoParaMover("registrar la entrada")
        If codigo Is Nothing Then Return
        Dim datos As DataTable = BD.Consultar("SELECT descripcion, unidad, fraccionable, usa_lotes, usa_series FROM productos WHERE codigo = @c", "@c", codigo)
        If datos.Rows.Count = 0 Then Return
        Dim descripcion As String = Convert.ToString(datos.Rows(0)("descripcion"))
        Dim unidad As String = Convert.ToString(datos.Rows(0)("unidad"))
        Dim fraccionable As Boolean = Convert.ToBoolean(datos.Rows(0)("fraccionable"))
        Dim referencia As String = ""
        Dim cantidad As Decimal? = Ui.PedirMonto(Me, "Entrada de mercadería",
            "¿Cuánto llegó de """ & descripcion & """" & If(unidad = "", "", " (en " & unidad & ")") & "?", referencia, True, "", "Referencia (proveedor, factura de compra...)",
            esCantidad:=True)
        If Not cantidad.HasValue Then Return
        If cantidad.Value <= 0 OrElse (Not fraccionable AndAlso Not Cantidades.EsEntera(cantidad.Value)) Then
            Util.Advertir(If(fraccionable, "La cantidad debe ser mayor que cero.", "La cantidad debe ser un número entero mayor que cero (este producto no se vende por peso o medida)."), "Inventario")
            Return
        End If
        Dim lote As String = ""
        Dim vence As Date? = Nothing
        If Convert.ToBoolean(datos.Rows(0)("usa_lotes")) AndAlso Not Ui.PedirLote(Me, descripcion, lote, vence) Then Return
        Dim numeros As List(Of String) = Nothing
        If Convert.ToBoolean(datos.Rows(0)("usa_series")) Then
            numeros = Ui.PedirSeries(Me, descripcion, CInt(cantidad.Value))
            If numeros Is Nothing Then Return
        End If
        Try
            Dim nuevo As Decimal = Inventario.Mover(codigo, "Entrada", cantidad.Value, If(referencia = "", "Entrada de mercadería", referencia), lote, vence, numeros)
            CargarProductos(codigo)
            _resumen.Text = "Entrada registrada: +" & Cantidades.ConUnidad(cantidad.Value, unidad) & " de " & descripcion & ". Stock ahora: " & Cantidades.ConUnidad(nuevo, unidad) & "."
            _resumen.ForeColor = Tema.Exito
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Inventario")
        End Try
    End Sub

    ''' <summary>Busca un número de serie o IMEI: de qué producto es, si se vendió, a quién y si sigue en garantía.</summary>
    Private Sub BuscarSerie(sender As Object, e As EventArgs)
        Dim texto As String = Ui.PedirTexto(Me, "Series / IMEI", "Número de serie o IMEI (o parte de él):", 60)
        If String.IsNullOrWhiteSpace(texto) Then Return
        Try
            Dim t As DataTable = Series.Buscar(texto.Trim())
            If t.Rows.Count = 0 Then
                Util.Informar("No hay ningún número de serie o IMEI que contenga """ & texto.Trim() & """.", "Series / IMEI")
                Return
            End If
            Ui.ElegirFila(Me, "Series / IMEI", "Números que contienen """ & texto.Trim() & """: producto, estado, venta y garantía.", t)
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Series / IMEI")
        End Try
    End Sub

    ''' <summary>Lotes vencidos o que vencen en los próximos 30 días, y los lotes del producto elegido.</summary>
    Private Sub VerPorVencer(sender As Object, e As EventArgs)
        Try
            Dim t As DataTable = Lotes.PorVencer()
            If t.Rows.Count = 0 Then
                Dim codigo As String = CodigoElegido()
                If codigo IsNot Nothing AndAlso Lotes.DeProducto(codigo).Rows.Count > 0 Then
                    Ui.ElegirFila(Me, "Lotes del producto", "Ningún lote vence en los próximos " & Lotes.DiasAviso & " días. Estos son los lotes del producto elegido.", Lotes.DeProducto(codigo))
                Else
                    Util.Informar("Ningún lote vence en los próximos " & Lotes.DiasAviso & " días.", "Inventario")
                End If
                Return
            End If
            Ui.ElegirFila(Me, "Por vencer", "Lotes vencidos o que vencen en los próximos " & Lotes.DiasAviso & " días (lo que se vende sale primero del que vence antes).", t)
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Inventario")
        End Try
    End Sub

    Private Sub AjustarStock(sender As Object, e As EventArgs)
        If Not Seguridad.Puede(Permiso.Inventario) Then Return
        Dim codigo As String = ProductoParaMover("ajustar")
        If codigo Is Nothing Then Return
        Dim t As DataTable = BD.Consultar("SELECT descripcion, stock, unidad, fraccionable FROM productos WHERE codigo = @c", "@c", codigo)
        If t.Rows.Count = 0 Then Return
        Dim descripcion As String = Convert.ToString(t.Rows(0)("descripcion"))
        Dim actual As Decimal = Convert.ToDecimal(t.Rows(0)("stock"))
        Dim unidad As String = Convert.ToString(t.Rows(0)("unidad"))
        Dim fraccionable As Boolean = Convert.ToBoolean(t.Rows(0)("fraccionable"))
        Dim motivo As String = ""
        Dim contado As Decimal? = Ui.PedirMonto(Me, "Ajustar por conteo",
            """" & descripcion & """: el sistema dice " & Cantidades.ConUnidad(actual, unidad) & ". ¿Cuánto contó?", motivo, True,
            actual.ToString("0.###", Globalization.CultureInfo.InvariantCulture), "Motivo (conteo físico, merma, daño...)", esCantidad:=True)
        If Not contado.HasValue Then Return
        If contado.Value < 0 OrElse (Not fraccionable AndAlso Not Cantidades.EsEntera(contado.Value)) Then
            Util.Advertir(If(fraccionable, "La cantidad contada no puede ser negativa.", "La cantidad contada debe ser un número entero (0 o más)."), "Inventario")
            Return
        End If
        Dim diferencia As Decimal = contado.Value - actual
        If diferencia = 0 Then
            Util.Informar("El stock ya coincide con el conteo. No se hizo ningún cambio.", "Inventario")
            Return
        End If
        Try
            ' La diferencia se calcula de nuevo al guardar: si el stock cambió mientras se contaba, se avisa.
            Inventario.AjustarA(codigo, contado.Value, actual, If(motivo = "", "Ajuste por conteo", motivo))
            CargarProductos(codigo)
            _resumen.Text = "Ajuste registrado en " & descripcion & ": " & If(diferencia > 0, "+", "") & Cantidades.Texto(diferencia) & " (stock ahora " & Cantidades.ConUnidad(contado.Value, unidad) & ")."
            _resumen.ForeColor = Tema.Exito
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Inventario")
        End Try
    End Sub

End Class
