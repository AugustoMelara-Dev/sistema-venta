Imports MySql.Data.MySqlClient

''' <summary>Una cotización guardada: productos con sus precios del día y hasta cuándo vale.</summary>
Public Class Cotizacion
    Public Id As Integer
    Public Fecha As DateTime
    Public Vence As DateTime
    Public ClienteCodigo As String = ""
    Public ClienteNombre As String = ""
    Public Nota As String = ""
    Public Usuario As String = ""
    ''' <summary>Líneas y totales (con las tasas del día de la cotización).</summary>
    Public Ticket As New DatosTicket()
End Class

''' <summary>
''' Cotizaciones: el cliente pregunta cuánto le sale y se le da el papel. No toca el stock ni la
''' caja. Se puede volver a cargar en Ventas para cobrarla (con los precios de ese momento).
''' </summary>
Public Module Cotizaciones

    ''' <summary>Guarda una cotización con los precios actuales y devuelve su número.</summary>
    Public Function Guardar(lineas As IEnumerable(Of KeyValuePair(Of String, Decimal)), clienteCodigo As String, nota As String,
                            Optional dias As Integer = 15) As Integer
        Seguridad.Exigir(Permiso.Vender, "hacer cotizaciones")
        Dim lista As List(Of KeyValuePair(Of String, Decimal)) = Apartados.Juntar(lineas)
        If lista.Count = 0 Then Throw New ArgumentException("No hay productos para cotizar.")
        If dias < 1 OrElse dias > 365 Then Throw New ArgumentException("La cotización debe valer de 1 a 365 días.")
        clienteCodigo = If(clienteCodigo, "").Trim()
        nota = Proveedores.Corto(If(nota, "").Trim(), 200)
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    BD.ExigirVersionEn(cn, tx)
                    Dim nombre As String = ""
                    If clienteCodigo <> "" Then
                        Dim c As DataTable = BD.ConsultarEn(cn, tx, "SELECT nombre FROM clientes WHERE codigo = @c", "@c", clienteCodigo)
                        If c.Rows.Count = 0 Then Throw New InvalidOperationException("El cliente " & clienteCodigo & " no existe.")
                        nombre = Convert.ToString(c.Rows(0)("nombre"))
                    End If
                    Dim lv As List(Of LineaVenta) = Apartados.LineasActuales(cn, tx, lista, False, Nothing, ListasPrecio.DeClienteEn(cn, tx, clienteCodigo))
                    Dim g, e As Decimal
                    Ventas.TasasEn(cn, tx, g, e)
                    Dim conIsv As Boolean = Fiscal.PreciosConIsvEn(cn, tx)
                    Dim tot As TotalesVenta = TotalesVenta.Calcular(lv, 0D, g, e, conIsv)
                    Dim id As Integer
                    Using cmd As New MySqlCommand(
                        "INSERT INTO cotizaciones (fecha, vence, cliente_codigo, cliente_nombre, nota, subtotal, impuesto, total, tasa_general, tasa_especial, usuario, precios_con_isv) " &
                        "VALUES (NOW(), DATE_ADD(CURDATE(), INTERVAL @d DAY), @cc, @cn, @n, @s, @i, @t, @g, @e, @u, @conisv)", cn, tx)
                        cmd.Parameters.AddWithValue("@conisv", If(conIsv, 1, 0))
                        cmd.Parameters.AddWithValue("@d", dias)
                        cmd.Parameters.AddWithValue("@cc", If(clienteCodigo = "", CObj(DBNull.Value), CObj(clienteCodigo)))
                        cmd.Parameters.AddWithValue("@cn", nombre)
                        cmd.Parameters.AddWithValue("@n", nota)
                        cmd.Parameters.AddWithValue("@s", tot.Subtotal)
                        cmd.Parameters.AddWithValue("@i", tot.Impuesto)
                        cmd.Parameters.AddWithValue("@t", tot.Total)
                        cmd.Parameters.AddWithValue("@g", g)
                        cmd.Parameters.AddWithValue("@e", e)
                        cmd.Parameters.AddWithValue("@u", Seguridad.UsuarioActual)
                        cmd.ExecuteNonQuery()
                        id = CInt(cmd.LastInsertedId)
                    End Using
                    For Each l As LineaVenta In lv
                        BD.EjecutarEn(cn, tx,
                            "INSERT INTO detalle_cotizacion (cotizacion_id, producto_codigo, descripcion, cantidad, precio, impuesto) VALUES (@c, @p, @d, @n, @pr, @i)",
                            "@c", id, "@p", l.Codigo, "@d", Proveedores.Corto(l.Descripcion, 255), "@n", l.Cantidad, "@pr", l.Precio, "@i", l.Impuesto)
                    Next
                    tx.Commit()
                    Return id
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Function

    ''' <summary>Las últimas 300 cotizaciones, la más nueva primero.</summary>
    Public Function Lista() As DataTable
        Return BD.Consultar(
            "SELECT id AS 'N°', fecha AS 'Fecha', vence AS 'Vale hasta', " &
            "IF(cliente_nombre = '', 'Consumidor final', cliente_nombre) AS 'Cliente', total AS 'Total', nota AS 'Nota', usuario AS 'Usuario', " &
            "IF(vence < CURDATE(), 'Vencida', 'Vigente') AS 'Estado' " &
            "FROM cotizaciones ORDER BY id DESC LIMIT 300")
    End Function

    Public Function Cargar(id As Integer) As Cotizacion
        Dim t As DataTable = BD.Consultar("SELECT * FROM cotizaciones WHERE id = @id", "@id", id)
        If t.Rows.Count = 0 Then Return Nothing
        Dim f As DataRow = t.Rows(0)
        Dim c As New Cotizacion() With {
            .Id = id, .Fecha = Convert.ToDateTime(f("fecha")), .Vence = Convert.ToDateTime(f("vence")),
            .ClienteCodigo = If(f.IsNull("cliente_codigo"), "", Convert.ToString(f("cliente_codigo"))),
            .ClienteNombre = Convert.ToString(f("cliente_nombre")), .Nota = Convert.ToString(f("nota")), .Usuario = Convert.ToString(f("usuario"))}
        For Each d As DataRow In BD.Consultar(
            "SELECT producto_codigo, descripcion, cantidad, precio, impuesto FROM detalle_cotizacion WHERE cotizacion_id = @id ORDER BY id", "@id", id).Rows
            c.Ticket.Lineas.Add(New LineaVenta() With {
                .Codigo = Convert.ToString(d("producto_codigo")), .Descripcion = Convert.ToString(d("descripcion")),
                .Cantidad = Convert.ToDecimal(d("cantidad")), .Precio = Convert.ToDecimal(d("precio")), .Impuesto = Convert.ToString(d("impuesto"))})
        Next
        Dim g As Decimal = Convert.ToDecimal(f("tasa_general")), e As Decimal = Convert.ToDecimal(f("tasa_especial"))
        c.Ticket.PreciosConIsv = Convert.ToBoolean(f("precios_con_isv"))
        c.Ticket.PonerTotales(TotalesVenta.Calcular(c.Ticket.Lineas, 0D, g, e, c.Ticket.PreciosConIsv.Value), g, e)
        c.Ticket.Fecha = c.Fecha
        c.Ticket.Cajero = c.Usuario
        c.Ticket.ClienteNombre = If(c.ClienteNombre = "", "Consumidor final", c.ClienteNombre)
        Return c
    End Function

    ''' <summary>Renglones de la cotización para la ticketera.</summary>
    Public Function Componer(c As Cotizacion) As List(Of RenglonTicket)
        Dim col As Integer = AppConfig.Columnas
        Dim l As New List(Of RenglonTicket)()
        ImpresorTicket.AgregarEncabezado(l, col)
        l.Add(New RenglonTicket(New String("-"c, col)))
        l.Add(New RenglonTicket(ImpresorTicket.Centrar("COTIZACIÓN", col), True))
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Cotización N°:", c.Id.ToString("000000"), col)))
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Fecha:", c.Fecha.ToString("dd/MM/yyyy HH:mm"), col)))
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Vale hasta:", c.Vence.ToString("dd/MM/yyyy"), col)))
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Cliente:", c.Ticket.ClienteNombre, col)))
        If c.Nota <> "" Then l.Add(New RenglonTicket(c.Nota))
        Apartados.AgregarLineasYTotales(l, c.Ticket, col)
        l.Add(New RenglonTicket(""))
        l.Add(New RenglonTicket("Precios sujetos a existencias."))
        l.Add(New RenglonTicket("Este documento no es una factura."))
        l.Add(New RenglonTicket(""))
        Return l
    End Function

End Module

''' <summary>Un apartado: mercadería guardada para un cliente que la va pagando.</summary>
Public Class Apartado
    Public Id As Integer
    Public Fecha As DateTime
    Public Vence As DateTime
    Public ClienteCodigo As String = ""
    Public ClienteNombre As String = ""
    Public Estado As String = ""
    Public Total As Decimal
    Public Pagado As Decimal
    Public VentaId As Integer
    ''' <summary>Líneas y totales con los precios y tasas del día en que se apartó.</summary>
    Public Ticket As New DatosTicket()

    Public ReadOnly Property Saldo As Decimal
        Get
            Return Total - Pagado
        End Get
    End Property
End Class

''' <summary>
''' Apartados (layaway): el cliente deja un anticipo y la mercadería se le guarda (sale del stock
''' disponible) con el precio de ese día. Va abonando; cada abono en efectivo entra a la caja
''' abierta como Entrada. Cuando completa el pago se entrega: ahí se hace la venta (y la factura),
''' pagada con la forma "Apartado", que no vuelve a sumar al efectivo del corte. Si se cancela,
''' la mercadería vuelve al stock y lo abonado se devuelve en efectivo o queda para la tienda.
''' </summary>
Public Module Apartados

    Public Const Pendiente As String = "Pendiente"
    Public Const Entregado As String = "Entregado"
    Public Const Cancelado As String = "Cancelado"

    ''' <summary>Junta las cantidades de un mismo código y quita las vacías.</summary>
    Friend Function Juntar(lineas As IEnumerable(Of KeyValuePair(Of String, Decimal))) As List(Of KeyValuePair(Of String, Decimal))
        Dim d As New Dictionary(Of String, Decimal)(StringComparer.OrdinalIgnoreCase)
        For Each l In If(lineas, Enumerable.Empty(Of KeyValuePair(Of String, Decimal))())
            Dim codigo As String = If(l.Key, "").Trim()
            If codigo = "" OrElse l.Value <= 0 Then Continue For
            Dim n As Decimal = 0D
            d.TryGetValue(codigo, n)
            d(codigo) = n + l.Value
        Next
        Return d.Select(Function(x) New KeyValuePair(Of String, Decimal)(x.Key, x.Value)).ToList()
    End Function

    ''' <summary>
    ''' Lee cada producto (en orden de código) con su precio vigente. Con apartar, lo bloquea y le
    ''' descuenta el stock (si lo controla); el último elemento de cada línea dice si lo controla.
    ''' </summary>
    Friend Function LineasActuales(cn As MySqlConnection, tx As MySqlTransaction, lista As List(Of KeyValuePair(Of String, Decimal)),
                                   apartar As Boolean, Optional controlan As HashSet(Of String) = Nothing, Optional listaId As Integer = 0) As List(Of LineaVenta)
        Dim r As New List(Of LineaVenta)()
        For Each l In lista.OrderBy(Function(x) x.Key, StringComparer.Ordinal)
            Dim p As DataTable = BD.ConsultarEn(cn, tx,
                "SELECT codigo, descripcion, precio, impuesto, activo, controla_stock, precio_mayoreo, mayoreo_desde, fraccionable, usa_series FROM productos WHERE codigo = @c" &
                If(apartar, " FOR UPDATE", ""), "@c", l.Key)
            If p.Rows.Count = 0 OrElse Not Convert.ToBoolean(p.Rows(0)("activo")) Then
                Throw New InvalidOperationException("El producto " & l.Key & " ya no existe o se dio de baja.")
            End If
            Dim f As DataRow = p.Rows(0)
            If Not Cantidades.Valida(l.Value) OrElse (Not Cantidades.EsEntera(l.Value) AndAlso Not Convert.ToBoolean(f("fraccionable"))) Then
                Throw New ArgumentException("""" & Convert.ToString(f("descripcion")) & """: la cantidad " & Cantidades.Texto(l.Value) & " no es válida para este producto.")
            End If
            Dim lv As New LineaVenta() With {
                .Codigo = Convert.ToString(f("codigo")), .Descripcion = Convert.ToString(f("descripcion")), .Cantidad = l.Value,
                .Precio = Catalogo.PrecioParaEn(cn, tx, f, Convert.ToString(f("codigo")), listaId, l.Value), .Impuesto = Impuestos.Normalizar(Convert.ToString(f("impuesto")))}
            If apartar AndAlso Convert.ToBoolean(f("usa_series")) Then
                Throw New InvalidOperationException("""" & lv.Descripcion & """ lleva número de serie: no se aparta (véndalo al entregarlo).")
            End If
            If apartar AndAlso Convert.ToBoolean(f("controla_stock")) Then
                If BD.EjecutarEn(cn, tx, "UPDATE productos SET stock = stock - @n WHERE codigo = @c AND stock >= @n", "@n", l.Value, "@c", lv.Codigo) = 0 Then
                    Throw New InvalidOperationException("No hay suficiente stock de """ & lv.Descripcion & """ para apartar " & Cantidades.Texto(l.Value) & ".")
                End If
                Lotes.CuadrarEn(cn, tx, lv.Codigo)
                If controlan IsNot Nothing Then controlan.Add(lv.Codigo)
            ElseIf apartar AndAlso Combos.EsComboEn(cn, tx, lv.Codigo) Then
                Throw New InvalidOperationException("""" & lv.Descripcion & """ es un combo: los combos no se apartan (aparte sus productos uno por uno).")
            End If
            r.Add(lv)
        Next
        Return r
    End Function

    Private Function FormaDePago(metodo As String) As String
        Dim forma As String = Ventas.MetodosPago.FirstOrDefault(Function(m) String.Equals(m, metodo, StringComparison.OrdinalIgnoreCase))
        If forma Is Nothing Then Throw New ArgumentException("Forma de pago desconocida: " & metodo)
        Return forma
    End Function

    ''' <summary>
    ''' Aparta los productos para el cliente con un anticipo. El stock se descuenta ya (nadie más
    ''' los vende) y el precio queda fijo. Devuelve el número del apartado.
    ''' </summary>
    Public Function Crear(clienteCodigo As String, lineas As IEnumerable(Of KeyValuePair(Of String, Decimal)), anticipo As Decimal,
                          metodo As String, Optional referencia As String = "", Optional dias As Integer = 30) As Integer
        Seguridad.Exigir(Permiso.Vender, "hacer apartados")
        clienteCodigo = If(clienteCodigo, "").Trim()
        If clienteCodigo = "" Then Throw New InvalidOperationException("Para apartar, elija el cliente.")
        Dim lista As List(Of KeyValuePair(Of String, Decimal)) = Juntar(lineas)
        If lista.Count = 0 Then Throw New ArgumentException("No hay productos para apartar.")
        If dias < 1 OrElse dias > 365 Then Throw New ArgumentException("El plazo debe ser de 1 a 365 días.")
        Dim forma As String = FormaDePago(metodo)
        anticipo = Math.Round(anticipo, 2, MidpointRounding.AwayFromZero)
        If anticipo <= 0D Then Throw New ArgumentException("Escriba el anticipo que deja el cliente.")
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    BD.ExigirVersionEn(cn, tx)
                    Seguridad.ExigirEn(cn, tx, Permiso.Vender, "hacer apartados")
                    Dim c As DataTable = BD.ConsultarEn(cn, tx, "SELECT nombre FROM clientes WHERE codigo = @c", "@c", clienteCodigo)
                    If c.Rows.Count = 0 Then Throw New InvalidOperationException("El cliente " & clienteCodigo & " no existe.")
                    Dim nombre As String = Convert.ToString(c.Rows(0)("nombre"))
                    Dim controlan As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                    Dim lv As List(Of LineaVenta) = LineasActuales(cn, tx, lista, True, controlan, ListasPrecio.DeClienteEn(cn, tx, clienteCodigo))
                    Dim g, e As Decimal
                    Ventas.TasasEn(cn, tx, g, e)
                    Dim conIsv As Boolean = Fiscal.PreciosConIsvEn(cn, tx)
                    Dim total As Decimal = TotalesVenta.Calcular(lv, 0D, g, e, conIsv).Total
                    If anticipo > total Then Throw New InvalidOperationException("El anticipo no puede pasar del total (" & ImpresorTicket.Dinero(total) & ").")
                    Dim turno As Integer = 0
                    If forma = "Efectivo" Then
                        turno = Caja.TurnoAbiertoEn(cn, tx, False)
                        If turno = 0 Then Throw New InvalidOperationException("Para recibir el anticipo en efectivo, abra la caja.")
                    End If
                    Dim id As Integer
                    Using cmd As New MySqlCommand(
                        "INSERT INTO apartados (fecha, vence, cliente_codigo, cliente_nombre, total, tasa_general, tasa_especial, estado, usuario, precios_con_isv) " &
                        "VALUES (NOW(), DATE_ADD(CURDATE(), INTERVAL @d DAY), @c, @n, @t, @g, @e, @est, @u, @conisv)", cn, tx)
                        cmd.Parameters.AddWithValue("@conisv", If(conIsv, 1, 0))
                        cmd.Parameters.AddWithValue("@d", dias)
                        cmd.Parameters.AddWithValue("@c", clienteCodigo)
                        cmd.Parameters.AddWithValue("@n", nombre)
                        cmd.Parameters.AddWithValue("@t", total)
                        cmd.Parameters.AddWithValue("@g", g)
                        cmd.Parameters.AddWithValue("@e", e)
                        cmd.Parameters.AddWithValue("@est", Pendiente)
                        cmd.Parameters.AddWithValue("@u", Seguridad.UsuarioActual)
                        cmd.ExecuteNonQuery()
                        id = CInt(cmd.LastInsertedId)
                    End Using
                    For Each l As LineaVenta In lv
                        Dim controla As Boolean = controlan.Contains(l.Codigo)
                        BD.EjecutarEn(cn, tx,
                            "INSERT INTO detalle_apartado (apartado_id, producto_codigo, descripcion, cantidad, precio, impuesto, controla_stock) " &
                            "VALUES (@a, @p, @d, @n, @pr, @i, @cs)",
                            "@a", id, "@p", l.Codigo, "@d", Proveedores.Corto(l.Descripcion, 255), "@n", l.Cantidad, "@pr", l.Precio, "@i", l.Impuesto, "@cs", controla)
                        If controla Then Ventas.RegistrarMovimiento(cn, tx, l.Codigo, "Apartado", -l.Cantidad, "Apartado N° " & id)
                    Next
                    AbonarEn(cn, tx, id, nombre, anticipo, forma, If(String.IsNullOrWhiteSpace(referencia), "Anticipo", referencia.Trim()), turno)
                    tx.Commit()
                    Return id
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Function

    Private Sub AbonarEn(cn As MySqlConnection, tx As MySqlTransaction, id As Integer, nombre As String, monto As Decimal, forma As String,
                         referencia As String, turno As Integer)
        BD.EjecutarEn(cn, tx,
            "INSERT INTO abonos_apartado (apartado_id, fecha, monto, metodo, referencia, usuario, turno_id) VALUES (@a, NOW(), @m, @f, @r, @u, @t)",
            "@a", id, "@m", monto, "@f", forma, "@r", Proveedores.Corto(referencia, 120), "@u", Seguridad.UsuarioActual,
            "@t", If(turno > 0, CObj(turno), CObj(DBNull.Value)))
        If forma = "Efectivo" Then
            BD.EjecutarEn(cn, tx,
                "INSERT INTO movimientos_caja (turno_id, fecha, tipo, monto, concepto, usuario) VALUES (@t, NOW(), 'Entrada', @m, @c, @u)",
                "@t", turno, "@m", monto, "@c", Proveedores.Corto("Apartado N° " & id & " (" & nombre & ")", 120), "@u", Seguridad.UsuarioActual)
        End If
    End Sub

    ''' <summary>Abono a un apartado pendiente. No pasa de lo que falta. Devuelve lo que falta después.</summary>
    Public Function Abonar(id As Integer, monto As Decimal, metodo As String, Optional referencia As String = "") As Decimal
        Seguridad.Exigir(Permiso.Vender, "recibir abonos")
        Dim forma As String = FormaDePago(metodo)
        monto = Math.Round(monto, 2, MidpointRounding.AwayFromZero)
        If monto <= 0D Then Throw New ArgumentException("El abono debe ser mayor que cero.")
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    BD.ExigirVersionEn(cn, tx)
                    Dim a As DataRow = Bloquear(cn, tx, id)
                    Dim falta As Decimal = Convert.ToDecimal(a("total")) - PagadoEn(cn, tx, id)
                    If monto > falta Then Throw New InvalidOperationException("Al apartado N° " & id & " le faltan " & ImpresorTicket.Dinero(falta) & ": no se puede abonar más.")
                    Dim turno As Integer = 0
                    If forma = "Efectivo" Then
                        turno = Caja.TurnoAbiertoEn(cn, tx, False)
                        If turno = 0 Then Throw New InvalidOperationException("Para recibir un abono en efectivo, abra la caja.")
                    End If
                    AbonarEn(cn, tx, id, Convert.ToString(a("cliente_nombre")), monto, forma, If(String.IsNullOrWhiteSpace(referencia), "Abono", referencia.Trim()), turno)
                    tx.Commit()
                    Return falta - monto
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Function

    ''' <summary>Bloquea el apartado y exige que esté pendiente.</summary>
    Private Function Bloquear(cn As MySqlConnection, tx As MySqlTransaction, id As Integer) As DataRow
        Dim t As DataTable = BD.ConsultarEn(cn, tx, "SELECT * FROM apartados WHERE id = @id FOR UPDATE", "@id", id)
        If t.Rows.Count = 0 Then Throw New InvalidOperationException("El apartado N° " & id & " no existe.")
        Dim estado As String = Convert.ToString(t.Rows(0)("estado"))
        If estado <> Pendiente Then Throw New InvalidOperationException("El apartado N° " & id & " ya está " & estado.ToLowerInvariant() & ".")
        Return t.Rows(0)
    End Function

    Friend Function PagadoEn(cn As MySqlConnection, tx As MySqlTransaction, id As Integer) As Decimal
        Return Convert.ToDecimal(BD.ConsultarEn(cn, tx, "SELECT COALESCE(SUM(monto), 0) AS n FROM abonos_apartado WHERE apartado_id = @id", "@id", id).Rows(0)("n"))
    End Function

    ''' <summary>
    ''' Lo llama Ventas al guardar la entrega, dentro de su transacción: revisa que el apartado esté
    ''' pendiente, sea del cliente y lleve exactamente esos productos. Devuelve las líneas apartadas
    ''' (con su precio) y deja en reservados los códigos cuyo stock ya se descontó al apartar.
    ''' </summary>
    Friend Function EntregarEn(cn As MySqlConnection, tx As MySqlTransaction, t As DatosTicket, clienteCodigo As String,
                               reservados As HashSet(Of String)) As Dictionary(Of String, LineaVenta)
        Dim a As DataRow = Bloquear(cn, tx, t.ApartadoId)
        If Not String.Equals(Convert.ToString(a("cliente_codigo")), If(clienteCodigo, "").Trim(), StringComparison.OrdinalIgnoreCase) Then
            Throw New InvalidOperationException("El apartado N° " & t.ApartadoId & " es de otro cliente.")
        End If
        Dim d As New Dictionary(Of String, LineaVenta)(StringComparer.OrdinalIgnoreCase)
        For Each f As DataRow In BD.ConsultarEn(cn, tx,
            "SELECT producto_codigo, cantidad, precio, impuesto, controla_stock FROM detalle_apartado WHERE apartado_id = @id", "@id", t.ApartadoId).Rows
            Dim codigo As String = Convert.ToString(f("producto_codigo"))
            d(codigo) = New LineaVenta() With {.Codigo = codigo, .Cantidad = Convert.ToDecimal(f("cantidad")),
                                               .Precio = Convert.ToDecimal(f("precio")), .Impuesto = Convert.ToString(f("impuesto"))}
            If Convert.ToBoolean(f("controla_stock")) Then reservados.Add(codigo)
        Next
        If t.Lineas.Count <> d.Count OrElse t.Lineas.Any(Function(l) Not d.ContainsKey(l.Codigo) OrElse d(l.Codigo).Cantidad <> l.Cantidad) Then
            Throw New InvalidOperationException("Los productos no son los del apartado N° " & t.ApartadoId & ".")
        End If
        Return d
    End Function

    Friend Sub MarcarEntregadoEn(cn As MySqlConnection, tx As MySqlTransaction, id As Integer, venta As Integer)
        BD.EjecutarEn(cn, tx, "UPDATE apartados SET estado = @e, venta_id = @v, cerrado = NOW() WHERE id = @id", "@e", Entregado, "@v", venta, "@id", id)
    End Sub

    ''' <summary>Si la venta anulada era la entrega de un apartado, lo vuelve a dejar pendiente. Devuelve su número (0 si no).</summary>
    Friend Function ReabrirEn(cn As MySqlConnection, tx As MySqlTransaction, venta As Integer) As Integer
        Dim t As DataTable = BD.ConsultarEn(cn, tx, "SELECT id FROM apartados WHERE venta_id = @v AND estado = @e FOR UPDATE", "@v", venta, "@e", Entregado)
        If t.Rows.Count = 0 Then Return 0
        Dim id As Integer = Convert.ToInt32(t.Rows(0)("id"))
        BD.EjecutarEn(cn, tx, "UPDATE apartados SET estado = @e, venta_id = NULL, cerrado = NULL WHERE id = @id", "@e", Pendiente, "@id", id)
        Return id
    End Function

    ''' <summary>
    ''' Entrega un apartado ya pagado: guarda la venta (con su factura, si se factura) y devuelve el
    ''' ticket para imprimirlo.
    ''' </summary>
    Public Function Entregar(id As Integer) As DatosTicket
        Seguridad.Exigir(Permiso.Vender, "entregar apartados")
        Dim a As Apartado = Cargar(id)
        If a Is Nothing Then Throw New InvalidOperationException("El apartado N° " & id & " no existe.")
        If a.Estado <> Pendiente Then Throw New InvalidOperationException("El apartado N° " & id & " ya está " & a.Estado.ToLowerInvariant() & ".")
        If a.Saldo > 0D Then Throw New InvalidOperationException("Al apartado N° " & id & " le faltan " & ImpresorTicket.Dinero(a.Saldo) & ". Regístrelo como abono y luego entréguelo.")
        Dim t As New DatosTicket() With {.Cajero = Seguridad.UsuarioActual, .Uid = Guid.NewGuid().ToString("N"), .ApartadoId = id, .MetodoPago = Ventas.MetodoApartado}
        For Each l As LineaVenta In a.Ticket.Lineas
            t.Lineas.Add(New LineaVenta() With {.Codigo = l.Codigo, .Descripcion = l.Descripcion, .Cantidad = l.Cantidad, .Precio = l.Precio, .Impuesto = l.Impuesto})
        Next
        ' Las tasas de hoy (las que usa el servidor): si cambiaron desde que se apartó, el total
        ' ya no coincide con lo pagado y el servidor lo dice.
        Dim g, e As Decimal
        Using cn As MySqlConnection = BD.Abrir()
            Ventas.TasasEn(cn, Nothing, g, e)
            t.PreciosConIsv = Fiscal.PreciosConIsvEn(cn, Nothing)
        End Using
        t.PonerTotales(TotalesVenta.Calcular(t.Lineas, 0D, g, e, t.PreciosConIsv.Value), g, e)
        t.Recibido = t.Total
        t.Pagos = New List(Of PagoVenta) From {New PagoVenta(Ventas.MetodoApartado, t.Total)}
        Ventas.Guardar(t, a.ClienteCodigo)
        Return t
    End Function

    ''' <summary>
    ''' Cancela un apartado pendiente: la mercadería vuelve al stock. Con devolver, lo abonado sale
    ''' del cajón en efectivo (con la caja abierta); si no, queda para la tienda (según su política).
    ''' </summary>
    Public Sub Cancelar(id As Integer, devolver As Boolean, motivo As String)
        Seguridad.Exigir(Permiso.Anular, "cancelar apartados")
        If String.IsNullOrWhiteSpace(motivo) Then Throw New ArgumentException("Escriba el motivo de la cancelación.")
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    BD.ExigirVersionEn(cn, tx)
                    Dim a As DataRow = Bloquear(cn, tx, id)
                    Dim pagado As Decimal = PagadoEn(cn, tx, id)
                    If devolver AndAlso pagado > 0D Then
                        Dim turno As Integer = Caja.TurnoAbiertoEn(cn, tx, False)
                        If turno = 0 Then Throw New InvalidOperationException("Para devolver lo abonado en efectivo, abra la caja.")
                        BD.EjecutarEn(cn, tx,
                            "INSERT INTO movimientos_caja (turno_id, fecha, tipo, monto, concepto, usuario) VALUES (@t, NOW(), 'Salida', @m, @c, @u)",
                            "@t", turno, "@m", pagado, "@c", "Devolución del apartado N° " & id, "@u", Seguridad.UsuarioActual)
                        BD.EjecutarEn(cn, tx,
                            "INSERT INTO abonos_apartado (apartado_id, fecha, monto, metodo, referencia, usuario, turno_id) VALUES (@a, NOW(), @m, 'Efectivo', 'Devolución', @u, @t)",
                            "@a", id, "@m", -pagado, "@u", Seguridad.UsuarioActual, "@t", turno)
                    End If
                    For Each f As DataRow In BD.ConsultarEn(cn, tx,
                        "SELECT producto_codigo, cantidad FROM detalle_apartado WHERE apartado_id = @id AND controla_stock = 1 ORDER BY producto_codigo", "@id", id).Rows
                        Dim codigo As String = Convert.ToString(f("producto_codigo"))
                        Dim n As Decimal = Convert.ToDecimal(f("cantidad"))
                        If BD.EjecutarEn(cn, tx, "UPDATE productos SET stock = stock + @n WHERE codigo = @c", "@n", n, "@c", codigo) > 0 Then
                            Ventas.RegistrarMovimiento(cn, tx, codigo, "Apartado cancelado", n, "Apartado N° " & id)
                            Lotes.CuadrarEn(cn, tx, codigo)
                        End If
                    Next
                    BD.EjecutarEn(cn, tx, "UPDATE apartados SET estado = @e, cerrado = NOW(), motivo = @m WHERE id = @id",
                                  "@e", Cancelado, "@m", Proveedores.Corto(motivo.Trim(), 200), "@id", id)
                    Seguridad.AnotarEn(cn, tx, "Apartado cancelado", "Apartado N° " & id & " (" & Convert.ToString(a("cliente_nombre")) & "): " &
                                       If(devolver, "se devolvieron ", "la tienda conserva ") & ImpresorTicket.Dinero(pagado) & " · " & motivo.Trim(), "")
                    tx.Commit()
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Sub

    ''' <summary>Apartados (los pendientes primero), con lo pagado y lo que falta.</summary>
    Public Function Lista(Optional soloPendientes As Boolean = True) As DataTable
        Return BD.Consultar(
            "SELECT a.id AS 'N°', a.fecha AS 'Fecha', a.vence AS 'Vence', a.cliente_nombre AS 'Cliente', a.total AS 'Total', " &
            "COALESCE(SUM(b.monto), 0) AS 'Pagado', a.total - COALESCE(SUM(b.monto), 0) AS 'Falta', " &
            "IF(a.estado = 'Pendiente' AND a.vence < CURDATE(), 'Vencido', a.estado) AS 'Estado' " &
            "FROM apartados a LEFT JOIN abonos_apartado b ON b.apartado_id = a.id " &
            If(soloPendientes, "WHERE a.estado = 'Pendiente' ", "") &
            "GROUP BY a.id ORDER BY a.estado <> 'Pendiente', a.id DESC LIMIT 500")
    End Function

    ''' <summary>Abonos del apartado.</summary>
    Public Function Abonos(id As Integer) As DataTable
        Return BD.Consultar(
            "SELECT fecha AS 'Fecha', monto AS 'Monto', metodo AS 'Forma', referencia AS 'Referencia', usuario AS 'Usuario' " &
            "FROM abonos_apartado WHERE apartado_id = @id ORDER BY id", "@id", id)
    End Function

    Public Function Cargar(id As Integer) As Apartado
        Dim t As DataTable = BD.Consultar("SELECT * FROM apartados WHERE id = @id", "@id", id)
        If t.Rows.Count = 0 Then Return Nothing
        Dim f As DataRow = t.Rows(0)
        Dim a As New Apartado() With {
            .Id = id, .Fecha = Convert.ToDateTime(f("fecha")), .Vence = Convert.ToDateTime(f("vence")),
            .ClienteCodigo = Convert.ToString(f("cliente_codigo")), .ClienteNombre = Convert.ToString(f("cliente_nombre")),
            .Estado = Convert.ToString(f("estado")), .Total = Convert.ToDecimal(f("total")),
            .VentaId = If(f.IsNull("venta_id"), 0, Convert.ToInt32(f("venta_id"))),
            .Pagado = Convert.ToDecimal(BD.Escalar("SELECT COALESCE(SUM(monto), 0) FROM abonos_apartado WHERE apartado_id = @id", "@id", id))}
        For Each d As DataRow In BD.Consultar(
            "SELECT producto_codigo, descripcion, cantidad, precio, impuesto FROM detalle_apartado WHERE apartado_id = @id ORDER BY id", "@id", id).Rows
            a.Ticket.Lineas.Add(New LineaVenta() With {
                .Codigo = Convert.ToString(d("producto_codigo")), .Descripcion = Convert.ToString(d("descripcion")),
                .Cantidad = Convert.ToDecimal(d("cantidad")), .Precio = Convert.ToDecimal(d("precio")), .Impuesto = Convert.ToString(d("impuesto"))})
        Next
        Dim g As Decimal = Convert.ToDecimal(f("tasa_general")), e As Decimal = Convert.ToDecimal(f("tasa_especial"))
        a.Ticket.PreciosConIsv = Convert.ToBoolean(f("precios_con_isv"))
        a.Ticket.PonerTotales(TotalesVenta.Calcular(a.Ticket.Lineas, 0D, g, e, a.Ticket.PreciosConIsv.Value), g, e)
        a.Ticket.Fecha = a.Fecha
        a.Ticket.ClienteNombre = a.ClienteNombre
        Return a
    End Function

    ''' <summary>Comprobante del apartado (al apartar y en cada abono): lo pagado y lo que falta.</summary>
    Public Function Componer(a As Apartado) As List(Of RenglonTicket)
        Dim col As Integer = AppConfig.Columnas
        Dim d = Function(v As Decimal) ImpresorTicket.Dinero(v)
        Dim l As New List(Of RenglonTicket)()
        ImpresorTicket.AgregarEncabezado(l, col)
        l.Add(New RenglonTicket(New String("-"c, col)))
        l.Add(New RenglonTicket(ImpresorTicket.Centrar("APARTADO", col), True))
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Apartado N°:", a.Id.ToString("000000"), col)))
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Fecha:", a.Fecha.ToString("dd/MM/yyyy HH:mm"), col)))
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Vence:", a.Vence.ToString("dd/MM/yyyy"), col)))
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Cliente:", a.ClienteNombre, col)))
        AgregarLineasYTotales(l, a.Ticket, col)
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Pagado:", d(a.Pagado), col)))
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("FALTA:", d(Math.Max(0D, a.Saldo)), col), True))
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Estado:", a.Estado, col)))
        l.Add(New RenglonTicket(""))
        l.Add(New RenglonTicket("Este documento no es una factura: la"))
        l.Add(New RenglonTicket("factura se entrega con la mercadería."))
        l.Add(New RenglonTicket(""))
        Return l
    End Function

    Friend Sub AgregarLineasYTotales(l As List(Of RenglonTicket), t As DatosTicket, col As Integer)
        Dim d = Function(v As Decimal) ImpresorTicket.Dinero(v)
        Dim raya As String = New String("-"c, col)
        l.Add(New RenglonTicket(raya))
        For Each lv As LineaVenta In t.Lineas
            l.Add(New RenglonTicket(lv.Descripcion))
            l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("  " & Cantidades.Texto(lv.Cantidad) & " x " & d(lv.Precio), d(lv.Importe), col)))
        Next
        l.Add(New RenglonTicket(raya))
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Subtotal:", d(t.Subtotal), col)))
        If t.BaseExenta <> 0 Then l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Importe exento:", d(t.BaseExenta), col)))
        If t.ImpuestoGeneral <> 0 Then l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Impuesto " & t.ImpuestoPorc.ToString("0.##") & "%:", d(t.ImpuestoGeneral), col)))
        If t.ImpuestoEspecial <> 0 Then l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Impuesto " & t.ImpuestoEspecialPorc.ToString("0.##") & "%:", d(t.ImpuestoEspecial), col)))
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("TOTAL:", d(t.Total), col), True))
    End Sub

End Module
