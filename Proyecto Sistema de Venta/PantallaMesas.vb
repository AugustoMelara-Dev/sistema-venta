Imports System.Drawing.Printing

''' <summary>
''' Restaurante: las mesas con su cuenta abierta, lo que pidió cada una (con botones rápidos por
''' categoría), lo que se manda a preparar a la cocina o al bar, la pre-cuenta y el cobro.
''' </summary>
Public Class PantallaMesas
    Inherits Form

    ''' <summary>Se pide cobrar la cuenta: la ventana principal abre Ventas con ella.</summary>
    Public Event CobrarCuenta(comandaId As Integer)

    ''' <summary>El nombre completo de cada producto rápido (en el botón puede ir recortado).</summary>
    Private ReadOnly _ayudaRapidos As New ToolTip()

    Private ReadOnly _mesas As New FlowLayoutPanel()
    Private ReadOnly _titulo As Label
    Private ReadOnly _detalle As Label
    Private ReadOnly _grilla As DataGridView
    Private ReadOnly _lineas As New DataTable()
    Private ReadOnly _codigo As New TextBox()
    Private ReadOnly _categorias As New ComboBox()
    Private ReadOnly _rapidos As New FlowLayoutPanel()
    Private ReadOnly _total As Label
    Private ReadOnly _acciones As Control()
    Private ReadOnly _refresco As New Timer()

    Private _mesaId As Integer
    Private _comanda As Comanda

    Public Sub New()
        Ui.IniciarPantalla(Me)
        Text = "Mesas"

        Dim titulo As Label = Ui.Titulo("Mesas")
        Dim sub1 As Label = Ui.Etiqueta("Elija una mesa para tomar el pedido, mandarlo a la cocina o al bar y cobrar.", True, 9.5F)
        sub1.Dock = DockStyle.Top : sub1.Height = 22

        ' ---- Barra: manejo de mesas
        Dim nueva As Button = Ui.Boton("Nueva mesa…", Ui.EstiloBoton.Secundario, Tema.IcoAgregar, 140)
        Dim renombrar As Button = Ui.Boton("Cambiar nombre…", Ui.EstiloBoton.Secundario, Tema.IcoEditar, 160)
        Dim quitar As Button = Ui.Boton("Quitar mesa", Ui.EstiloBoton.Secundario, Tema.IcoEliminar, 130)
        Dim estaciones As Button = Ui.Boton("Cocina y bar…", Ui.EstiloBoton.Secundario, 0, 140)
        Dim actualizar As Button = Ui.Boton("Actualizar", Ui.EstiloBoton.Secundario, Tema.IcoActualizar, 120)
        Dim maneja As Boolean = Seguridad.Puede(Permiso.Inventario)
        nueva.Visible = maneja : renombrar.Visible = maneja : quitar.Visible = maneja : estaciones.Visible = maneja
        AddHandler nueva.Click, Sub() EditarMesa(0)
        AddHandler renombrar.Click, Sub()
                                        If _mesaId = 0 Then
                                            Util.Advertir("Elija la mesa a la que le cambia el nombre.", "Mesas")
                                        Else
                                            EditarMesa(_mesaId)
                                        End If
                                    End Sub
        AddHandler quitar.Click, AddressOf QuitarMesa
        AddHandler estaciones.Click, AddressOf ConfigurarEstaciones
        AddHandler actualizar.Click, Sub() CargarMesas()
        Dim barra As FlowLayoutPanel = Ui.Fila(42, nueva, renombrar, quitar, estaciones, actualizar)

        ' ---- Las mesas
        _mesas.Dock = DockStyle.Fill
        _mesas.AutoScroll = True
        _mesas.Padding = New Padding(4)
        Dim tMesas As Panel = Ui.Tarjeta()
        tMesas.Dock = DockStyle.Fill
        tMesas.Controls.Add(_mesas)

        ' ---- La cuenta de la mesa elegida
        Dim tCuenta As Panel = Ui.Tarjeta()
        tCuenta.Dock = DockStyle.Right
        tCuenta.Width = 520
        _titulo = Ui.Etiqueta("Elija una mesa", False, 12.0F, True)
        _titulo.Dock = DockStyle.Top : _titulo.Height = 30
        _detalle = Ui.Etiqueta("", True, 9.5F)
        _detalle.Dock = DockStyle.Top : _detalle.Height = 22

        _lineas.Columns.Add("Id", GetType(Integer))
        _lineas.Columns.Add("Producto", GetType(String))
        _lineas.Columns.Add("Cant.", GetType(String))
        _lineas.Columns.Add("Importe", GetType(Decimal))
        _lineas.Columns.Add("Nota", GetType(String))
        _lineas.Columns.Add("Estado", GetType(String))
        _grilla = Ui.Grilla()
        _grilla.DataSource = _lineas
        Tema.MensajeVacia(_grilla, "La cuenta está vacía: agregue lo que pide la mesa.")
        AddHandler _grilla.DataBindingComplete, Sub(s As Object, e As DataGridViewBindingCompleteEventArgs)
                                                    If _grilla.Columns.Contains("Id") Then _grilla.Columns("Id").Visible = False
                                                    Ui.ColumnasDinero(_grilla, "Importe")
                                                    For Each r As DataGridViewRow In _grilla.Rows
                                                        Dim estado As String = Convert.ToString(r.Cells("Estado").Value)
                                                        If estado.StartsWith("Por mandar") Then r.DefaultCellStyle.ForeColor = Tema.Acento
                                                        If estado.StartsWith("Ya no") Then r.DefaultCellStyle.ForeColor = Tema.Peligro
                                                    Next
                                                End Sub

        ' Producto por código o nombre, y botones rápidos por categoría.
        _codigo.Width = 210
        _codigo.Font = New Font("Segoe UI", 10.5F)
        _codigo.Margin = New Padding(0, 4, 8, 0)
        _codigo.AccessibleName = "Código o nombre del producto"
        AddHandler _codigo.KeyDown, Sub(s As Object, e As KeyEventArgs)
                                        If e.KeyCode = Keys.Enter Then
                                            e.SuppressKeyPress = True
                                            AgregarEscrito()
                                        End If
                                    End Sub
        Dim agregar As Button = Ui.Boton("Agregar", Ui.EstiloBoton.Primario, Tema.IcoAgregar, 110)
        AddHandler agregar.Click, Sub() AgregarEscrito()
        _categorias.DropDownStyle = ComboBoxStyle.DropDownList
        _categorias.Width = 150
        _categorias.Margin = New Padding(0, 4, 0, 0)
        _categorias.AccessibleName = "Categoría de los botones rápidos"
        AddHandler _categorias.SelectedIndexChanged, Sub() CargarRapidos()
        Dim filaProducto As FlowLayoutPanel = Ui.Fila(42, _codigo, agregar, _categorias)
        _rapidos.Dock = DockStyle.Bottom
        _rapidos.Height = 150
        _rapidos.AutoScroll = True

        ' Lo que se hace con la cuenta.
        Dim mas As Button = Ui.Boton("+1", Ui.EstiloBoton.Secundario, 0, 50)
        Dim menos As Button = Ui.Boton("−1", Ui.EstiloBoton.Secundario, 0, 50)
        Dim nota As Button = Ui.Boton("Nota…", Ui.EstiloBoton.Secundario, 0, 80)
        Dim mandar As Button = Ui.Boton("Mandar a preparar", Ui.EstiloBoton.Primario, Tema.IcoImprimir, 180)
        Dim filaLinea As FlowLayoutPanel = Ui.Fila(42, mas, menos, nota, mandar)
        filaLinea.Dock = DockStyle.Bottom
        AddHandler mas.Click, Sub() SumarALinea(1D)
        AddHandler menos.Click, Sub() SumarALinea(-1D)
        AddHandler nota.Click, AddressOf PonerNota
        AddHandler mandar.Click, Sub() MandarAPreparar(True)

        Dim precuenta As Button = Ui.Boton("Cuenta", Ui.EstiloBoton.Secundario, Tema.IcoImprimir, 100)
        Dim mover As Button = Ui.Boton("Otra mesa…", Ui.EstiloBoton.Secundario, 0, 120)
        Dim cancelar As Button = Ui.Boton("Cancelar…", Ui.EstiloBoton.Peligro, 0, 110)
        Dim btnCobrar As Button = Ui.Boton("Cobrar", Ui.EstiloBoton.Exito, Tema.IcoCobrar, 120)
        Dim filaCuenta As FlowLayoutPanel = Ui.Fila(42, precuenta, mover, cancelar, btnCobrar)
        filaCuenta.Dock = DockStyle.Bottom
        AddHandler precuenta.Click, AddressOf ImprimirPreCuenta
        AddHandler mover.Click, AddressOf PasarAOtraMesa
        AddHandler cancelar.Click, AddressOf CancelarCuenta
        AddHandler btnCobrar.Click, AddressOf Cobrar
        _total = Ui.Etiqueta("", False, 12.0F, True)
        _total.Dock = DockStyle.Bottom : _total.Height = 30
        _total.TextAlign = ContentAlignment.MiddleRight
        _acciones = New Control() {_codigo, agregar, _categorias, mas, menos, nota, mandar, precuenta, mover, cancelar, btnCobrar}

        tCuenta.Controls.Add(_grilla)
        tCuenta.Controls.Add(_total)
        tCuenta.Controls.Add(filaLinea)
        tCuenta.Controls.Add(_rapidos)
        tCuenta.Controls.Add(filaCuenta)
        tCuenta.Controls.Add(filaProducto)
        tCuenta.Controls.Add(_detalle)
        tCuenta.Controls.Add(_titulo)

        Dim cuerpo As New Panel()
        cuerpo.Dock = DockStyle.Fill
        cuerpo.Controls.Add(tMesas)
        cuerpo.Controls.Add(Ui.Espacio(12, DockStyle.Right))
        cuerpo.Controls.Add(tCuenta)

        Controls.Add(cuerpo)
        Controls.Add(Ui.Espacio(8))
        Controls.Add(barra)
        Controls.Add(Ui.Espacio(8))
        Controls.Add(sub1)
        Controls.Add(titulo)
        Ui.TerminarPantalla(Me)

        ' Otros meseros también toman pedidos: las mesas se refrescan solas.
        _refresco.Interval = 20000
        AddHandler _refresco.Tick, Sub() CargarMesas()
    End Sub

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        Try
            _categorias.Items.Add("(todas)")
            For Each f As DataRow In BD.Consultar("SELECT DISTINCT genero FROM productos WHERE activo = 1 AND genero <> '' ORDER BY genero").Rows
                _categorias.Items.Add(Convert.ToString(f(0)))
            Next
            _categorias.SelectedIndex = 0
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Mesas")
        End Try
        CargarMesas()
        MostrarCuenta()
        _refresco.Start()
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then
            _refresco.Dispose()
            _ayudaRapidos.Dispose()
        End If
        MyBase.Dispose(disposing)
    End Sub

    ' ------------------------------------------------------------------ Mesas

    Private Sub CargarMesas()
        Dim t As DataTable
        Try
            t = Comandas.Mesas()
        Catch ex As Exception
            BD.Registrar(ex)
            Return
        End Try
        _mesas.SuspendLayout()
        For Each c As Control In _mesas.Controls.Cast(Of Control)().ToList()
            c.Dispose()
        Next
        _mesas.Controls.Clear()
        If t.Rows.Count = 0 Then
            Dim vacio As Label = Ui.Etiqueta(If(Seguridad.Puede(Permiso.Inventario), "Todavía no hay mesas: créelas con ""Nueva mesa…"".",
                                                "Todavía no hay mesas: pídale al encargado que las cree."), True, 10.5F)
            vacio.AutoSize = True
            vacio.Margin = New Padding(8)
            _mesas.Controls.Add(vacio)
        End If
        Dim area As String = Nothing
        For Each f As DataRow In t.Rows
            Dim a As String = Convert.ToString(f("area"))
            If a <> area AndAlso a <> "" Then
                ' Cada área empieza en su propio renglón, con su nombre.
                If _mesas.Controls.Count > 0 Then _mesas.SetFlowBreak(_mesas.Controls(_mesas.Controls.Count - 1), True)
                Dim rotulo As Label = Ui.Etiqueta(a, False, 10.5F, True)
                rotulo.AutoSize = False
                rotulo.Size = New Size(Math.Max(200, _mesas.ClientSize.Width - 30), 26)
                _mesas.Controls.Add(rotulo)
                _mesas.SetFlowBreak(rotulo, True)
            End If
            area = a
            _mesas.Controls.Add(BotonMesa(f))
        Next
        _mesas.ResumeLayout()
        ' Si la cuenta abierta en pantalla cambió en otra caja, se vuelve a leer.
        If _mesaId <> 0 Then
            Dim fila As DataRow = t.Rows.Cast(Of DataRow)().FirstOrDefault(Function(x) Convert.ToInt32(x("id")) = _mesaId)
            If fila Is Nothing Then
                _mesaId = 0
                _comanda = Nothing
                MostrarCuenta()
            ElseIf (_comanda Is Nothing) <> fila.IsNull("comanda_id") OrElse (_comanda IsNot Nothing AndAlso _comanda.Id <> Convert.ToInt32(fila("comanda_id"))) Then
                ElegirMesa(_mesaId)
            End If
        End If
    End Sub

    Private Function BotonMesa(f As DataRow) As Button
        Dim id As Integer = Convert.ToInt32(f("id"))
        Dim ocupada As Boolean = Not f.IsNull("comanda_id")
        Dim b As New Button() With {.FlatStyle = FlatStyle.Flat, .UseVisualStyleBackColor = False, .Size = New Size(150, 92),
                                    .Margin = New Padding(6), .TextAlign = ContentAlignment.MiddleCenter, .Font = New Font("Segoe UI", 9.5F),
                                    .Cursor = Cursors.Hand, .Tag = id}
        Dim texto As String = Convert.ToString(f("nombre"))
        If ocupada Then
            Dim minutos As Integer = CInt(Math.Max(0, (DateTime.Now - Convert.ToDateTime(f("abierta"))).TotalMinutes))
            texto &= vbCrLf & ImpresorTicket.Dinero(Convert.ToDecimal(f("total"))) & vbCrLf & minutos & " min · " & Convert.ToString(f("mesero"))
            If Convert.ToInt32(f("sin_enviar")) > 0 Then texto &= vbCrLf & "Sin mandar a preparar"
            b.BackColor = If(Convert.ToInt32(f("sin_enviar")) > 0, Color.FromArgb(255, 237, 213), Color.FromArgb(207, 250, 254))
            b.ForeColor = Tema.Texto
            b.FlatAppearance.BorderColor = Tema.Acento
        Else
            texto &= vbCrLf & "Libre"
            b.BackColor = Color.White
            b.ForeColor = Tema.Texto
            b.FlatAppearance.BorderColor = Tema.Borde
        End If
        b.FlatAppearance.BorderSize = If(id = _mesaId, 3, 1)
        b.Text = texto
        b.AccessibleName = texto.Replace(vbCrLf, ", ")
        AddHandler b.Click, Sub() ElegirMesa(id)
        Return b
    End Function

    Private Sub ElegirMesa(id As Integer)
        _mesaId = id
        Try
            Dim abierta As Object = BD.Escalar("SELECT id FROM comandas WHERE mesa_id = @m AND estado = 'Abierta' LIMIT 1", "@m", id)
            _comanda = If(abierta Is Nothing OrElse abierta Is DBNull.Value, Nothing, Comandas.Cargar(Convert.ToInt32(abierta)))
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Mesas")
            _comanda = Nothing
        End Try
        For Each b As Button In _mesas.Controls.OfType(Of Button)()
            b.FlatAppearance.BorderSize = If(TypeOf b.Tag Is Integer AndAlso CInt(b.Tag) = id, 3, 1)
        Next
        MostrarCuenta()
        _codigo.Focus()
    End Sub

    Private Function NombreMesa(id As Integer) As String
        Return Convert.ToString(BD.Escalar("SELECT nombre FROM mesas WHERE id = @id", "@id", id))
    End Function

    ''' <summary>Muestra la cuenta de la mesa elegida (o que está libre).</summary>
    Private Sub MostrarCuenta()
        _lineas.Rows.Clear()
        Dim hayMesa As Boolean = _mesaId <> 0
        For Each c As Control In _acciones
            c.Enabled = hayMesa
        Next
        If Not hayMesa Then
            _titulo.Text = "Elija una mesa"
            _detalle.Text = ""
            _total.Text = ""
            Return
        End If
        Dim nombre As String = NombreMesa(_mesaId)
        If _comanda Is Nothing Then
            _titulo.Text = nombre & " · libre"
            _detalle.Text = "Agregue un producto para abrir la cuenta."
            _total.Text = ""
            Return
        End If
        _titulo.Text = nombre & " · cuenta " & _comanda.Id
        _detalle.Text = "Abierta a las " & _comanda.Abierta.ToString("HH:mm") & " por " & _comanda.Mesero &
                        If(_comanda.Personas > 0, " · " & _comanda.Personas & " personas", "")
        For Each l As LineaComanda In _comanda.Lineas
            Dim estado As String
            If l.Estacion = "" Then
                estado = ""
            ElseIf l.PorEnviar > 0D Then
                estado = "Por mandar (" & l.Estacion & ")"
            ElseIf l.PorEnviar < 0D Then
                estado = "Ya no: avisar a " & l.Estacion
            Else
                estado = "En " & l.Estacion
            End If
            _lineas.Rows.Add(l.Id, l.Descripcion, Cantidades.Texto(l.Cantidad), TotalesVenta.Redondear(l.Cantidad * l.Precio), l.Nota, estado)
        Next
        _total.Text = "Total aproximado: " & ImpresorTicket.Dinero(_comanda.Total)
    End Sub

    Private Sub Recargar()
        If _comanda IsNot Nothing Then _comanda = Comandas.Cargar(_comanda.Id)
        If _comanda IsNot Nothing AndAlso _comanda.Estado <> Comandas.Abierta Then _comanda = Nothing
        MostrarCuenta()
        CargarMesas()
    End Sub

    Private Sub EditarMesa(id As Integer)
        Dim nombre As String = Ui.PedirTexto(Me, If(id = 0, "Nueva mesa", "Cambiar nombre"), "Nombre de la mesa (por ejemplo: Mesa 1, Barra 2):", 40)
        If String.IsNullOrWhiteSpace(nombre) Then Return
        Dim area As String = Ui.PedirTexto(Me, "Área", "Área o salón (opcional, por ejemplo: Terraza). Las mesas se agrupan por área.", 40)
        If area Is Nothing Then Return
        Try
            Dim nuevoId As Integer = Comandas.GuardarMesa(id, nombre, area)
            If id = 0 Then _mesaId = nuevoId
            CargarMesas()
            ElegirMesa(_mesaId)
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Mesas")
        End Try
    End Sub

    Private Sub QuitarMesa(sender As Object, e As EventArgs)
        If _mesaId = 0 Then
            Util.Advertir("Elija la mesa que quiere quitar.", "Mesas")
            Return
        End If
        If Not Ui.Confirmar(Me, "Quitar mesa", "¿Quitar """ & NombreMesa(_mesaId) & """? Sus cuentas ya cobradas se conservan.", "Quitar", True) Then Return
        Try
            Comandas.EliminarMesa(_mesaId)
            _mesaId = 0
            _comanda = Nothing
            CargarMesas()
            MostrarCuenta()
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Mesas")
        End Try
    End Sub

    ' ------------------------------------------------------------------ Pedido

    ''' <summary>Abre la cuenta de la mesa si todavía no tiene una.</summary>
    Private Function AsegurarCuenta() As Boolean
        If _mesaId = 0 Then Return False
        If _comanda IsNot Nothing Then Return True
        Dim nada As String = ""
        Dim personas As Decimal? = Ui.PedirMonto(Me, "Abrir mesa", "¿Cuántas personas hay en " & NombreMesa(_mesaId) & "? (0 si no importa)", nada, False, "0",
                                                 esCantidad:=True)
        If Not personas.HasValue Then Return False
        Try
            _comanda = Comandas.Cargar(Comandas.Abrir(_mesaId, CInt(Math.Max(0D, Math.Min(999D, personas.Value)))))
            Return _comanda IsNot Nothing
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Mesas")
            Return False
        End Try
    End Function

    Private Sub Agregar(codigo As String, cantidad As Decimal)
        If _mesaId = 0 Then
            Util.Advertir("Elija primero la mesa.", "Mesas")
            Return
        End If
        If Not AsegurarCuenta() Then Return
        Try
            Comandas.Agregar(_comanda.Id, codigo, cantidad)
            Recargar()
            If _grilla.Rows.Count > 0 Then _grilla.CurrentCell = _grilla.Rows(_grilla.Rows.Count - 1).Cells("Producto")
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Mesas")
            Recargar()
        End Try
    End Sub

    Private Sub AgregarEscrito()
        Dim texto As String = _codigo.Text.Trim()
        If texto = "" OrElse _mesaId = 0 Then Return
        Dim cantidad As Decimal = 1D
        Dim m As System.Text.RegularExpressions.Match = System.Text.RegularExpressions.Regex.Match(texto, "^(\d{1,3}(?:[.,]\d{1,3})?)\s*\*\s*(\S.*)$")
        If m.Success AndAlso Cantidades.Leer(m.Groups(1).Value, cantidad) AndAlso cantidad > 0D Then texto = m.Groups(2).Value.Trim() Else cantidad = 1D
        Try
            If Catalogo.BuscarParaVender(texto) Is Nothing Then
                Dim elegido As String = SelectorProducto.Elegir(Me, texto)
                If elegido Is Nothing Then Return
                texto = elegido
            End If
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Mesas")
            Return
        End Try
        Agregar(texto, cantidad)
        _codigo.Clear()
        _codigo.Focus()
    End Sub

    Private Sub CargarRapidos()
        _rapidos.SuspendLayout()
        For Each c As Control In _rapidos.Controls.Cast(Of Control)().ToList()
            c.Dispose()
        Next
        _rapidos.Controls.Clear()
        Try
            Dim categoria As String = If(_categorias.SelectedIndex <= 0, "", Convert.ToString(_categorias.SelectedItem))
            Dim t As DataTable = BD.Consultar(
                "SELECT codigo, descripcion, precio FROM productos WHERE activo = 1 AND usa_series = 0 AND (@g = '' OR genero = @g) " &
                "ORDER BY descripcion LIMIT 80", "@g", categoria)
            For Each f As DataRow In t.Rows
                Dim codigo As String = Convert.ToString(f("codigo"))
                Dim b As New Button() With {.FlatStyle = FlatStyle.Flat, .UseVisualStyleBackColor = False, .Size = New Size(CInt(122 * _rapidos.DeviceDpi / 96.0), CInt(58 * _rapidos.DeviceDpi / 96.0)),
                                            .Margin = New Padding(0, 0, 6, 6), .BackColor = Color.White, .ForeColor = Tema.Texto,
                                            .Font = New Font("Segoe UI", 8.5F), .Cursor = Cursors.Hand,
                                            .Text = ""}
                ' Dos líneas para el nombre (recortado con «…» si no cabe) y una para el precio.
                b.Text = Ui.TextoQueCabe(Convert.ToString(f("descripcion")), b.Font, b.Width - 12, 2) & vbCrLf & Convert.ToDecimal(f("precio")).ToString("N2")
                _ayudaRapidos.SetToolTip(b, Convert.ToString(f("descripcion")))
                b.FlatAppearance.BorderColor = Tema.Borde
                b.AccessibleName = Convert.ToString(f("descripcion"))
                AddHandler b.Click, Sub() Agregar(codigo, 1D)
                _rapidos.Controls.Add(b)
            Next
        Catch ex As Exception
            BD.Registrar(ex)
        End Try
        _rapidos.ResumeLayout()
    End Sub

    Private Function LineaElegida() As LineaComanda
        If _comanda Is Nothing OrElse _grilla.CurrentRow Is Nothing Then
            Util.Advertir("Elija en la cuenta el producto.", "Mesas")
            Return Nothing
        End If
        Dim id As Integer = Convert.ToInt32(_grilla.CurrentRow.Cells("Id").Value)
        Return _comanda.Lineas.FirstOrDefault(Function(l) l.Id = id)
    End Function

    Private Sub SumarALinea(cambio As Decimal)
        Dim l As LineaComanda = LineaElegida()
        If l Is Nothing Then Return
        Dim nueva As Decimal = Math.Max(0D, l.Cantidad + cambio)
        Dim autorizacion As Autorizacion = Nothing
        If nueva < l.Enviado Then
            Dim cancelado As Boolean
            autorizacion = Ui.PedirAutorizacion(Me, Seguridad.AccionQuitarLinea, l.Descripcion & " ya se mandó a preparar.", cancelado)
            If cancelado Then Return
        End If
        Dim fila As Integer = If(_grilla.CurrentRow Is Nothing, 0, _grilla.CurrentRow.Index)
        Try
            Comandas.CambiarCantidad(l.Id, nueva, autorizacion)
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Mesas")
        End Try
        Recargar()
        If fila < _grilla.Rows.Count Then _grilla.CurrentCell = _grilla.Rows(fila).Cells("Producto")
    End Sub

    ''' <summary>Indicación para la cocina: se agrega uno más con esa nota (o se cambia la del renglón sin mandar).</summary>
    Private Sub PonerNota(sender As Object, e As EventArgs)
        Dim l As LineaComanda = LineaElegida()
        If l Is Nothing Then Return
        Dim texto As String = Ui.PedirTexto(Me, "Nota para la cocina", "Indicación para """ & l.Descripcion & """ (por ejemplo: sin cebolla, término medio):", 120)
        If String.IsNullOrWhiteSpace(texto) Then Return
        Try
            If l.Enviado = 0D AndAlso l.Cantidad = 1D Then
                ' El renglón todavía no se mandó: se cambia por uno con la nota.
                Comandas.CambiarCantidad(l.Id, 0D)
                Comandas.Agregar(_comanda.Id, l.Codigo, 1D, texto)
            Else
                ' Uno de los pedidos lleva la indicación: se separa en su propio renglón.
                If l.Enviado = 0D AndAlso l.Cantidad > 1D Then Comandas.CambiarCantidad(l.Id, l.Cantidad - 1D)
                Comandas.Agregar(_comanda.Id, l.Codigo, 1D, texto)
            End If
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Mesas")
        End Try
        Recargar()
    End Sub

    ' ------------------------------------------------------------------ Cocina, cuenta y cobro

    ''' <summary>
    ''' Imprime lo que falta preparar en la impresora de cada estación (o la de tickets) y lo
    ''' marca como mandado. Si una impresora falla, lo de esa estación queda por mandar.
    ''' </summary>
    Private Function MandarAPreparar(avisarSiNada As Boolean) As Boolean
        If _comanda Is Nothing Then Return True
        Dim porEstacion As Dictionary(Of String, List(Of LineaComanda))
        Try
            porEstacion = Comandas.PorEnviar(_comanda.Id)
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Mesas")
            Return False
        End Try
        If porEstacion.Count = 0 Then
            If avisarSiNada Then Util.Informar("No hay nada nuevo para mandar a preparar.", "Mesas")
            Return True
        End If
        Dim fallas As New List(Of String)()
        For Each par In porEstacion
            Dim renglones As List(Of RenglonTicket) = Comandas.Componer(_comanda, par.Key, par.Value)
            Try
                Dim impresora As String = AppConfig.ImpresoraDe(par.Key)
                If impresora = "" AndAlso Not ImpresorTicket.HayImpresora Then
                    ImpresorTicket.VistaPrevia(Me, renglones)
                Else
                    ImpresorTicket.Imprimir(renglones, False, impresora)
                End If
                Comandas.MarcarEnviado(par.Value)
            Catch ex As Exception
                fallas.Add(par.Key & ": " & BD.MensajeError(ex))
            End Try
        Next
        Recargar()
        If fallas.Count > 0 Then
            Util.Advertir("No se pudo mandar a:" & vbCrLf & String.Join(vbCrLf, fallas) & vbCrLf & "Quedó por mandar; revise la impresora y vuelva a intentar.", "Mesas")
            Return False
        End If
        Return True
    End Function

    Private Function TotalesDe(c As Comanda) As TotalesVenta
        Dim lineas As List(Of LineaVenta) = c.Lineas.Where(Function(l) l.Cantidad > 0D).
            Select(Function(l) New LineaVenta() With {.Codigo = l.Codigo, .Descripcion = l.Descripcion, .Cantidad = l.Cantidad, .Precio = l.Precio,
                                                     .Impuesto = Impuestos.Normalizar(l.Impuesto)}).ToList()
        Dim general, especial As Decimal
        Fiscal.Tasas(general, especial)
        Return TotalesVenta.Calcular(lineas, 0D, general, especial, Fiscal.PreciosConIsv)
    End Function

    Private Sub ImprimirPreCuenta(sender As Object, e As EventArgs)
        If _comanda Is Nothing OrElse _comanda.Lineas.All(Function(l) l.Cantidad = 0D) Then
            Util.Advertir("La cuenta está vacía.", "Mesas")
            Return
        End If
        Try
            Dim renglones As List(Of RenglonTicket) = Comandas.PreCuenta(_comanda, TotalesDe(_comanda))
            If ImpresorTicket.HayImpresora Then
                ImpresorTicket.Imprimir(renglones)
            Else
                ImpresorTicket.VistaPrevia(Me, renglones)
            End If
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Mesas")
        End Try
    End Sub

    Private Sub PasarAOtraMesa(sender As Object, e As EventArgs)
        If _comanda Is Nothing Then
            Util.Advertir("Esta mesa no tiene una cuenta abierta.", "Mesas")
            Return
        End If
        Try
            Dim libres As DataTable = BD.Consultar(
                "SELECT m.id, m.nombre AS 'Mesa', m.area AS 'Área' FROM mesas m WHERE m.activo = 1 AND NOT EXISTS " &
                "(SELECT 1 FROM comandas c WHERE c.mesa_id = m.id AND c.estado = 'Abierta') ORDER BY m.area, m.orden, m.nombre")
            If libres.Rows.Count = 0 Then
                Util.Informar("No hay mesas libres.", "Mesas")
                Return
            End If
            Dim elegida As DataRow = Ui.ElegirFila(Me, "Pasar a otra mesa", "Elija la mesa libre a la que pasa la cuenta de " & _comanda.Mesa & ".", libres)
            If elegida Is Nothing Then Return
            Dim destino As Integer = Convert.ToInt32(elegida("id"))
            Comandas.CambiarMesa(_comanda.Id, destino)
            _mesaId = destino
            Recargar()
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Mesas")
        End Try
    End Sub

    Private Sub CancelarCuenta(sender As Object, e As EventArgs)
        If _comanda Is Nothing Then
            Util.Advertir("Esta mesa no tiene una cuenta abierta.", "Mesas")
            Return
        End If
        Dim motivo As String = Ui.PedirTexto(Me, "Cancelar cuenta", "¿Por qué se cancela la cuenta de " & _comanda.Mesa & "? (queda en la bitácora)", 200)
        If String.IsNullOrWhiteSpace(motivo) Then Return
        Dim autorizacion As Autorizacion = Nothing
        If _comanda.Lineas.Any(Function(l) l.Enviado > 0D) Then
            Dim cancelado As Boolean
            autorizacion = Ui.PedirAutorizacion(Me, Seguridad.AccionQuitarLinea, "La cuenta ya tiene productos mandados a preparar.", cancelado)
            If cancelado Then Return
        End If
        Try
            Comandas.Cancelar(_comanda.Id, motivo, autorizacion)
            _comanda = Nothing
            Recargar()
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Mesas")
        End Try
    End Sub

    Private Sub Cobrar(sender As Object, e As EventArgs)
        If _comanda Is Nothing OrElse _comanda.Lineas.All(Function(l) l.Cantidad = 0D) Then
            Util.Advertir("La cuenta está vacía.", "Mesas")
            Return
        End If
        ' Lo que falte preparar sale antes de cobrar (si la impresora falla, se pregunta).
        If Not MandarAPreparar(False) AndAlso
           Not Ui.Confirmar(Me, "Cobrar", "No se pudo mandar todo a preparar. ¿Cobrar de todos modos?", "Cobrar", False) Then Return
        If _comanda Is Nothing Then Return
        RaiseEvent CobrarCuenta(_comanda.Id)
    End Sub

    ' ------------------------------------------------------------------ Cocina y bar

    ''' <summary>Qué categorías se preparan en la cocina o el bar, y la impresora de cada uno en esta computadora.</summary>
    Private Sub ConfigurarEstaciones(sender As Object, e As EventArgs)
        Using f As New Form()
            f.SuspendLayout()
            f.Text = "Cocina y bar"
            f.FormBorderStyle = FormBorderStyle.Sizable
            f.MaximizeBox = False : f.MinimizeBox = False : f.ShowIcon = False : f.ShowInTaskbar = False
            f.StartPosition = FormStartPosition.CenterParent
            f.BackColor = Color.White
            f.Font = New Font("Segoe UI", 10.0F)
            f.Padding = New Padding(20, 16, 20, 16)
            f.ClientSize = New Size(620, 520)
            f.MinimumSize = New Size(520, 420)

            Dim ayuda As Label = Ui.Etiqueta("Elija dónde se prepara cada categoría (doble clic para cambiarla). Lo que no se prepara (por ejemplo, bebidas en lata) no se manda.", True, 9.5F)
            ayuda.Dock = DockStyle.Top : ayuda.Height = 44
            Dim g As DataGridView = Ui.Grilla()
            Dim tarjeta As Panel = Ui.Tarjeta()
            tarjeta.Dock = DockStyle.Fill
            tarjeta.Controls.Add(g)

            Dim impresoras As New List(Of String) From {"(la de tickets)"}
            For Each nombre As String In PrinterSettings.InstalledPrinters
                impresoras.Add(nombre)
            Next
            Dim combos As New Dictionary(Of String, ComboBox)()
            Dim filas As New List(Of Control)()
            For Each est As String In Comandas.Estaciones
                Dim cmb As New ComboBox() With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 300, .Margin = New Padding(0, 4, 0, 0),
                                                .AccessibleName = "Impresora de " & est}
                cmb.Items.AddRange(impresoras.ToArray())
                Dim actual As String = AppConfig.ImpresoraDe(est)
                cmb.SelectedIndex = Math.Max(0, cmb.Items.IndexOf(actual))
                combos(est) = cmb
                Dim rot As Label = Ui.Etiqueta("Impresora de " & est.ToLowerInvariant() & ":", True, 9.5F)
                rot.AutoSize = False : rot.Width = 170 : rot.Margin = New Padding(0, 8, 6, 0)
                filas.Add(Ui.Fila(40, rot, cmb))
            Next
            Dim notaImp As Label = Ui.Etiqueta("Las impresoras son de esta computadora.", True, 9.0F)
            notaImp.Dock = DockStyle.Bottom : notaImp.Height = 24

            Dim guardar As Button = Ui.Boton("Guardar", Ui.EstiloBoton.Primario, 0, 110)
            Dim cerrar As Button = Ui.Boton("Cerrar", Ui.EstiloBoton.Secundario, 0, 110)
            cerrar.DialogResult = DialogResult.Cancel
            Dim botones As New FlowLayoutPanel() With {.Dock = DockStyle.Bottom, .Height = 50, .Padding = New Padding(0, 12, 0, 0), .FlowDirection = FlowDirection.RightToLeft}
            cerrar.Margin = New Padding(0) : guardar.Margin = New Padding(0, 0, 8, 0)
            botones.Controls.Add(cerrar) : botones.Controls.Add(guardar)
            f.CancelButton = cerrar

            Dim cargar As Action = Sub()
                                       Try
                                           g.DataSource = Comandas.EstacionesPorCategoria()
                                           If g.Columns.Contains("codigo") Then g.Columns("codigo").Visible = False
                                       Catch ex As Exception
                                           Util.Advertir(BD.MensajeError(ex), "Cocina y bar")
                                       End Try
                                   End Sub
            AddHandler g.CellDoubleClick, Sub(s As Object, ev As DataGridViewCellEventArgs)
                                              If ev.RowIndex < 0 Then Return
                                              Dim codigo As String = Convert.ToString(g.Rows(ev.RowIndex).Cells("codigo").Value)
                                              Dim actual As String = Convert.ToString(g.Rows(ev.RowIndex).Cells("Se prepara en").Value)
                                              ' Ninguna → Cocina → Bar → ninguna.
                                              Dim opciones As New List(Of String) From {""}
                                              opciones.AddRange(Comandas.Estaciones)
                                              Dim siguiente As String = opciones((opciones.IndexOf(actual) + 1) Mod opciones.Count)
                                              Try
                                                  Comandas.PonerEstacion(codigo, siguiente)
                                                  cargar()
                                                  If ev.RowIndex < g.Rows.Count Then g.CurrentCell = g.Rows(ev.RowIndex).Cells("Categoría")
                                              Catch ex As Exception
                                                  Util.Advertir(BD.MensajeError(ex), "Cocina y bar")
                                              End Try
                                          End Sub
            AddHandler guardar.Click, Sub()
                                          For Each par In combos
                                              AppConfig.PonerImpresoraDe(par.Key, If(par.Value.SelectedIndex <= 0, "", Convert.ToString(par.Value.SelectedItem)))
                                          Next
                                          Try
                                              AppConfig.Guardar()
                                              f.DialogResult = DialogResult.OK
                                          Catch ex As Exception
                                              Util.Advertir(BD.MensajeError(ex), "Cocina y bar")
                                          End Try
                                      End Sub

            f.Controls.Add(tarjeta)
            For i As Integer = filas.Count - 1 To 0 Step -1
                filas(i).Dock = DockStyle.Bottom
                f.Controls.Add(filas(i))
            Next
            f.Controls.Add(notaImp)
            f.Controls.Add(ayuda)
            f.Controls.Add(botones)
            notaImp.SendToBack() : botones.SendToBack()
            f.AutoScaleDimensions = New SizeF(96.0F, 96.0F)
            f.AutoScaleMode = AutoScaleMode.Dpi
            f.ResumeLayout(False)
            Tema.Aplicar(f)
            AddHandler f.Shown, Sub() cargar()
            Ui.MostrarModal(f, Me)
        End Using
    End Sub

End Class
