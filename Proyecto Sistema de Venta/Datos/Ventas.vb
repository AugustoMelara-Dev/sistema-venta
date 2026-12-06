Imports MySql.Data.MySqlClient

''' <summary>Guarda, recupera y anula ventas completas (encabezado + detalle).</summary>
Public Module Ventas

    Public ReadOnly MetodosPago As String() = {"Efectivo", "Tarjeta", "Transferencia"}

    ''' <summary>Venta al crédito: el total queda en la cuenta del cliente (ver Credito). No se combina con otras formas.</summary>
    Public Const MetodoCredito As String = "Crédito"

    ''' <summary>
    ''' Entrega de un apartado: el cliente ya lo pagó con sus abonos (que entraron a la caja cuando
    ''' los dio). Solo se usa al entregar (ver Apartados.Entregar) y no se combina con otras formas.
    ''' </summary>
    Public Const MetodoApartado As String = "Apartado"

    ''' <summary>Nombre de la forma de pago como se guarda, o Nothing si no se conoce.</summary>
    Friend Function NombreMetodo(metodo As String) As String
        If String.Equals(metodo, MetodoCredito, StringComparison.OrdinalIgnoreCase) OrElse String.Equals(metodo, "Credito", StringComparison.OrdinalIgnoreCase) Then Return MetodoCredito
        If String.Equals(metodo, MetodoApartado, StringComparison.OrdinalIgnoreCase) Then Return MetodoApartado
        Return MetodosPago.FirstOrDefault(Function(m) String.Equals(m, metodo, StringComparison.OrdinalIgnoreCase))
    End Function

    ''' <summary>Número que tendrá la próxima factura.</summary>
    Public Function SiguienteNumero() As Integer
        Return Convert.ToInt32(BD.Escalar("SELECT IFNULL(MAX(id), 0) + 1 FROM ventas"))
    End Function

    ''' <summary>Stock actual del producto dentro de la transacción (para el kardex).</summary>
    Private Function StockEn(cn As MySqlConnection, tx As MySqlTransaction, codigo As String) As Decimal
        Using cmd As New MySqlCommand("SELECT stock FROM productos WHERE codigo = @c", cn, tx)
            cmd.Parameters.AddWithValue("@c", codigo)
            Dim r As Object = cmd.ExecuteScalar()
            If r Is Nothing OrElse r Is DBNull.Value Then Return 0D
            Return Convert.ToDecimal(r)
        End Using
    End Function

    ''' <summary>Anota un movimiento de inventario dentro de una transacción abierta.</summary>
    Friend Sub RegistrarMovimiento(cn As MySqlConnection, tx As MySqlTransaction, codigo As String, tipo As String,
                                   cantidad As Decimal, referencia As String)
        BD.EjecutarEn(cn, tx,
            "INSERT INTO movimientos_inventario (fecha, producto_codigo, tipo, cantidad, stock_resultante, referencia, usuario) " &
            "VALUES (NOW(), @c, @t, @n, @s, @r, @u)",
            "@c", codigo, "@t", tipo, "@n", cantidad, "@s", StockEn(cn, tx, codigo), "@r", referencia, "@u", Seguridad.UsuarioActual)
    End Sub

    ''' <summary>
    ''' Guarda la venta y descuenta el stock en una sola transacción: si algo falla
    ''' (por ejemplo, ya no hay stock) no se guarda nada. Devuelve el número de factura.
    ''' Si el ticket trae un Uid que ya se guardó (doble clic, o reintento después de perder
    ''' la conexión justo al cobrar), no guarda otra venta: devuelve la que ya existía y
    ''' marca YaExistia.
    ''' </summary>
    Public Function Guardar(t As DatosTicket, clienteCodigo As String) As Integer
        If t Is Nothing Then Throw New ArgumentNullException(NameOf(t))
        clienteCodigo = If(clienteCodigo, "").Trim()
        Dim huella As String = Ventas.Huella(t, clienteCodigo)
        If t.Uid <> "" Then
            Dim previa As Integer = NumeroPorUid(t.Uid)
            If previa > 0 Then Return MarcarExistente(t, previa, huella)
        End If
        Dim intento As Integer = 0
        Do
            intento += 1
            Try
                Return GuardarNueva(t, clienteCodigo, huella)
            Catch ex As MySqlException When ex.Number = 1062 AndAlso t.Uid <> ""
                ' Otra caja (o un reintento) guardó este mismo cobro mientras tanto.
                Dim previa As Integer = NumeroPorUid(t.Uid)
                If previa > 0 Then Return MarcarExistente(t, previa, huella)
                Throw
            Catch ex As MySqlException When BD.EsBloqueo(ex) AndAlso intento < IntentosPorBloqueo
                ' Dos cajas se trabaron (deadlock o espera agotada): MySQL deshizo esta venta
                ' completa, así que se puede volver a intentar sin duplicar nada.
                Threading.Thread.Sleep(50 * intento)
            End Try
        Loop
    End Function

    ''' <summary>Veces que se intenta guardar una venta si choca con otra caja.</summary>
    Private Const IntentosPorBloqueo As Integer = 3

    ''' <summary>Número de la venta guardada con ese identificador de cobro, o 0 si no se guardó.</summary>
    Public Function NumeroPorUid(uid As String) As Integer
        If String.IsNullOrEmpty(uid) Then Return 0
        Dim r As Object = BD.Escalar("SELECT id FROM ventas WHERE uid = @u", "@u", uid)
        If r Is Nothing Then Return 0
        Return Convert.ToInt32(r)
    End Function

    ''' <summary>
    ''' El cobro ya estaba guardado (reintento después de un corte, o doble clic). Si lo que trae la
    ''' caja es distinto de lo guardado (se cambió el carrito después del fallo), no se devuelve como
    ''' si fuera la misma venta: se avisa con el ticket y el total que de verdad quedaron.
    ''' </summary>
    Private Function MarcarExistente(t As DatosTicket, numero As Integer, huella As String) As Integer
        Dim f As DataRow = BD.Consultar("SELECT estado, fecha, total, huella FROM ventas WHERE id = @id", "@id", numero).Rows(0)
        Dim guardada As String = If(f.IsNull("huella"), "", Convert.ToString(f("huella")))
        If guardada <> "" AndAlso Not String.Equals(guardada, huella, StringComparison.Ordinal) Then
            Throw New VentaDistintaException(numero, Convert.ToDecimal(f("total")))
        End If
        t.Numero = numero
        t.YaExistia = True
        t.Estado = Convert.ToString(f("estado"))
        t.Fecha = Convert.ToDateTime(f("fecha"))
        t.Fiscal = Fiscal.Cargar(numero)
        Return numero
    End Function

    ''' <summary>
    ''' Huella del contenido de un cobro (productos, cantidades, precios, descuento, forma de pago,
    ''' cliente y total). Con el mismo identificador de cobro, una huella distinta quiere decir que
    ''' la caja cambió el carrito después de un fallo.
    ''' </summary>
    Friend Function Huella(t As DatosTicket, clienteCodigo As String) As String
        Dim inv As Globalization.CultureInfo = Globalization.CultureInfo.InvariantCulture
        Dim sb As New Text.StringBuilder()
        For Each l As LineaVenta In t.Lineas.OrderBy(Function(x) x.Codigo, StringComparer.Ordinal)
            sb.Append(l.Codigo).Append("|"c).Append(l.Cantidad.ToString("0.###", inv)).Append("|"c).Append(l.Precio.ToString("0.00##", inv)).Append(";"c)
        Next
        sb.Append("d=").Append(t.DescuentoPorc.ToString("0.00##", inv))
        sb.Append(";m=").Append(If(t.MetodoPago, "").ToLowerInvariant())
        For Each p As PagoVenta In t.Pagos
            sb.Append(";p=").Append(If(p.Metodo, "").ToLowerInvariant()).Append("|"c).Append(p.Monto.ToString("0.00", inv)).Append("|"c).Append(If(p.Referencia, "").Trim())
        Next
        sb.Append(";c=").Append(If(clienteCodigo, "").Trim().ToUpperInvariant())
        sb.Append(";t=").Append(t.Total.ToString("0.00", inv))
        Using sha As Security.Cryptography.SHA256 = Security.Cryptography.SHA256.Create()
            Dim bytes() As Byte = sha.ComputeHash(Text.Encoding.UTF8.GetBytes(sb.ToString()))
            Return String.Concat(bytes.Select(Function(b) b.ToString("x2")))
        End Using
    End Function

    ' ------------------------------------------------------------------ ajustes de venta

    ''' <summary>Impuesto que se cobra sin facturación fiscal (igual en todas las cajas: tabla ajustes).</summary>
    Public Function TasaSinFactura() As Decimal
        Return DecimalDe(Fiscal.LeerAjuste("venta.impuesto", "0"))
    End Function

    ''' <summary>Porcentaje del descuento de la pantalla de ventas (igual en todas las cajas: tabla ajustes).</summary>
    Public Function DescuentoPermitido() As Decimal
        Return DecimalDe(Fiscal.LeerAjuste("venta.descuento", "0"))
    End Function

    ''' <summary>Guarda el impuesto sin factura y el descuento para todas las cajas. Solo un administrador.</summary>
    Public Sub GuardarAjustes(impuestoSinFactura As Decimal, descuento As Decimal)
        Seguridad.ExigirAdministrador("cambiar el impuesto y el descuento")
        If impuestoSinFactura < 0D OrElse impuestoSinFactura > 100D Then Throw New ArgumentException("El impuesto debe ser un porcentaje entre 0 y 100.")
        If descuento < 0D OrElse descuento > 100D Then Throw New ArgumentException("El descuento debe ser un porcentaje entre 0 y 100.")
        Dim inv As Globalization.CultureInfo = Globalization.CultureInfo.InvariantCulture
        For Each par In New Dictionary(Of String, String) From {
                {"venta.impuesto", impuestoSinFactura.ToString(inv)}, {"venta.descuento", descuento.ToString(inv)}}
            BD.Ejecutar("INSERT INTO ajustes (clave, valor) VALUES (@c, @v) ON DUPLICATE KEY UPDATE valor = VALUES(valor)", "@c", par.Key, "@v", par.Value)
        Next
        Fiscal.Recargar()
    End Sub

    Private Function DecimalDe(texto As String) As Decimal
        Dim d As Decimal
        If Decimal.TryParse(texto, Globalization.NumberStyles.Number, Globalization.CultureInfo.InvariantCulture, d) Then Return d
        Return 0D
    End Function

    ''' <summary>
    ''' Revisa lo que no depende de la base: que haya líneas, cantidades positivas, una forma de pago
    ''' conocida y que el efectivo alcance. La pantalla ya lo revisa; esto protege los datos aunque
    ''' la venta llegue armada de otra forma.
    ''' </summary>
    Friend Sub Validar(t As DatosTicket)
        If t.Lineas Is Nothing OrElse t.Lineas.Count = 0 Then Throw New ArgumentException("La venta no tiene productos.")
        Dim codigos As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For Each l As LineaVenta In t.Lineas
            If String.IsNullOrWhiteSpace(l.Codigo) Then Throw New ArgumentException("Hay un producto sin código en la venta.")
            If l.Cantidad <= 0 Then Throw New ArgumentException("La cantidad de """ & l.Descripcion & """ debe ser mayor que cero.")
            If Not Cantidades.Valida(l.Cantidad) Then Throw New ArgumentException("La cantidad de """ & l.Descripcion & """ tiene más de 3 decimales.")
            If l.Precio < 0D Then Throw New ArgumentException("El precio de """ & l.Descripcion & """ no puede ser negativo.")
            If Not codigos.Add(l.Codigo) Then Throw New ArgumentException("""" & l.Descripcion & """ está dos veces en la venta. Junte las cantidades en una sola línea.")
        Next
        If t.Pagos Is Nothing Then t.Pagos = New List(Of PagoVenta)()
        If t.Pagos.Count = 0 Then
            If NombreMetodo(t.MetodoPago) Is Nothing Then
                Throw New ArgumentException("Forma de pago desconocida: " & t.MetodoPago)
            End If
        Else
            For Each p As PagoVenta In t.Pagos
                If p Is Nothing OrElse NombreMetodo(p.Metodo) Is Nothing Then
                    Throw New ArgumentException("Forma de pago desconocida: " & If(p Is Nothing, "", p.Metodo))
                End If
                If p.Monto <= 0D Then Throw New ArgumentException("Cada forma de pago debe tener un monto mayor que cero.")
                If If(p.Referencia, "").Trim().Length > 60 Then Throw New ArgumentException("La referencia del pago es muy larga (máximo 60 caracteres).")
            Next
        End If
        If t.DescuentoPorc < 0D OrElse t.DescuentoPorc > 100D Then Throw New ArgumentException("El descuento debe estar entre 0 y 100 %.")
    End Sub

    Private Function GuardarNueva(t As DatosTicket, clienteCodigo As String, huella As String) As Integer
        Validar(t)
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    ' Un programa más viejo que la base no vende: no conoce sus reglas nuevas.
                    BD.ExigirVersionEn(cn, tx)
                    ' Un usuario desactivado mientras tenía la sesión abierta ya no vende.
                    Seguridad.ExigirEn(cn, tx, Permiso.Vender, "vender")
                    ' El turno se lee dentro de la transacción y queda bloqueado (compartido) hasta
                    ' el final: un cierre de caja espera a esta venta, y si la caja ya se cerró,
                    ' la venta no se anota en el turno cerrado.
                    Dim turno As Integer = Caja.TurnoAbiertoEn(cn, tx, False)
                    If turno = 0 Then
                        ' Otra computadora cerró la caja justo antes de cobrar: la venta no se
                        ' guarda, porque no entraría en ningún corte.
                        Throw New InvalidOperationException("La caja se cerró. Ábrala y vuelva a cobrar.")
                    End If
                    ' Fecha y hora del servidor (no de esta computadora): la venta, la factura y el
                    ' ticket llevan la misma, aunque el reloj de Windows esté mal.
                    t.Fecha = HoraDelServidor(cn, tx)

                    ' Siempre en el mismo orden (por código): dos cajas que venden los mismos
                    ' productos no se traban esperando una a la otra. Cada producto se bloquea y su
                    ' precio e impuesto se comparan con los de la caja: si un administrador los cambió
                    ' mientras el carrito estaba abierto, la venta no se hace con los viejos.
                    Dim servicios As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                    Dim conCombo As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                    ' Al entregar un apartado: sus precios son los del día en que se apartó y su
                    ' stock ya se descontó entonces.
                    Dim apartado As Dictionary(Of String, LineaVenta) = Nothing
                    Dim reservados As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                    If t.ApartadoId > 0 Then apartado = Apartados.EntregarEn(cn, tx, t, clienteCodigo, reservados)
                    ' Precios con ISV incluido o sin él: igual en todas las cajas; la venta lo guarda.
                    Dim incluido As Boolean = Fiscal.PreciosConIsvEn(cn, tx)
                    If t.PreciosConIsv.HasValue AndAlso t.PreciosConIsv.Value <> incluido Then
                        Throw New InvalidOperationException("Otra computadora cambió los precios a " & If(incluido, "ISV incluido", "sin ISV") &
                                                            ". Vuelva a abrir Ventas antes de cobrar.")
                    End If
                    t.PreciosConIsv = incluido
                    Dim tasaG, tasaE As Decimal
                    TasasEn(cn, tx, tasaG, tasaE)
                    ' El cliente con lista de precio paga el precio de su lista.
                    Dim listaId As Integer = ListasPrecio.DeClienteEn(cn, tx, clienteCodigo)
                    ' Costo de cada producto al momento de vender (para la utilidad).
                    Dim costos As New Dictionary(Of String, Decimal)(StringComparer.OrdinalIgnoreCase)
                    Dim rebajas As New List(Of String)()
                    For Each l As LineaVenta In t.Lineas.OrderBy(Function(x) x.Codigo, StringComparer.Ordinal)
                        Dim p As DataTable = BD.ConsultarEn(cn, tx,
                            "SELECT precio, impuesto, activo, controla_stock, precio_mayoreo, mayoreo_desde, costo, fraccionable FROM productos WHERE codigo = @c FOR UPDATE", "@c", l.Codigo)
                        If p.Rows.Count = 0 OrElse (apartado Is Nothing AndAlso Not Convert.ToBoolean(p.Rows(0)("activo"))) Then
                            Throw New InvalidOperationException("No se puede vender """ & l.Descripcion & """: ya no existe o se dio de baja.")
                        End If
                        costos(l.Codigo) = Convert.ToDecimal(p.Rows(0)("costo"))
                        ' Con decimales solo lo que se vende por peso o medida.
                        If Not Cantidades.EsEntera(l.Cantidad) AndAlso Not Convert.ToBoolean(p.Rows(0)("fraccionable")) Then
                            Throw New ArgumentException("""" & l.Descripcion & """ se vende por unidades enteras: la cantidad no puede llevar decimales.")
                        End If
                        ' El precio por mayor corresponde desde cierta cantidad: lo decide el servidor.
                        Dim precio As Decimal = If(apartado IsNot Nothing, apartado(l.Codigo).Precio, Catalogo.PrecioParaEn(cn, tx, p.Rows(0), l.Codigo, listaId, l.Cantidad))
                        ' Un renglón con precio rebajado trae su precio de lista: ese es el que se compara.
                        If l.PrecioLista > 0D Then
                            If apartado IsNot Nothing Then Throw New InvalidOperationException("Un apartado se entrega con los precios con que se apartó.")
                            If l.Precio < 0D OrElse l.Precio >= l.PrecioLista OrElse l.Precio <> TotalesVenta.Redondear(l.Precio) Then
                                Throw New ArgumentException("El precio rebajado de """ & l.Descripcion & """ debe ser menor que el de lista.")
                            End If
                            rebajas.Add(l.Descripcion & ": " & ImpresorTicket.Dinero(l.PrecioLista) & " → " & ImpresorTicket.Dinero(l.Precio) &
                                        If(l.Cantidad <> 1, " x" & Cantidades.Texto(l.Cantidad), ""))
                        End If
                        ' En una venta exonerada todas las líneas van exentas (se revisa el cliente más abajo).
                        Dim impuestoVigente As String = If(apartado IsNot Nothing, apartado(l.Codigo).Impuesto, Convert.ToString(p.Rows(0)("impuesto")))
                        ' Con precios que incluyen el ISV, al exonerado se le cobra el precio sin ISV.
                        If incluido AndAlso Not String.IsNullOrWhiteSpace(t.ExentoDocumento) Then
                            precio = TotalesVenta.PrecioSinIsv(precio, impuestoVigente, tasaG, tasaE)
                        End If
                        If precio <> If(l.PrecioLista > 0D, l.PrecioLista, l.Precio) Then
                            Throw New PrecioCambiadoException(l.Codigo, "El precio de """ & l.Descripcion & """ cambió: ahora es " &
                                ImpresorTicket.Dinero(precio) & ". Quítelo y vuelva a agregarlo.")
                        End If
                        If String.IsNullOrWhiteSpace(t.ExentoDocumento) AndAlso
                           Impuestos.Normalizar(impuestoVigente) <> Impuestos.Normalizar(l.Impuesto) Then
                            Throw New PrecioCambiadoException(l.Codigo, "El impuesto de """ & l.Descripcion & """ cambió. Quítelo y vuelva a agregarlo.")
                        End If
                        ' Un servicio (sin control de stock) se vende sin tocar el inventario.
                        ' (Lo apartado ya salió del stock al apartarlo.)
                        If Not Convert.ToBoolean(p.Rows(0)("controla_stock")) OrElse reservados.Contains(l.Codigo) Then
                            servicios.Add(l.Codigo)
                            ' Un combo descuenta sus productos (después de guardar la venta, para anotarlos con su número).
                            If Not reservados.Contains(l.Codigo) AndAlso Combos.EsComboEn(cn, tx, l.Codigo) Then conCombo.Add(l.Codigo)
                            Continue For
                        End If
                        Dim filas As Integer = BD.EjecutarEn(cn, tx,
                            "UPDATE productos SET stock = stock - @n WHERE codigo = @c AND stock >= @n AND activo = 1",
                            "@n", l.Cantidad, "@c", l.Codigo)
                        If filas = 0 Then
                            Throw New InvalidOperationException("No se puede vender """ & l.Descripcion & """: ya no hay suficiente stock.")
                        End If
                        Lotes.CuadrarEn(cn, tx, l.Codigo)
                    Next

                    ' Los totales los calcula el servidor con las reglas vigentes (descuento y tasas
                    ' de la tabla ajustes, iguales en todas las cajas) y deben coincidir con lo que
                    ' vio el cajero.
                    ' El cliente sale de la base: su nombre y RTN no se escriben a mano en la factura.
                    PonerCliente(cn, tx, t, clienteCodigo)
                    Recalcular(cn, tx, t, clienteCodigo)
                    Dim conApartado As Boolean = t.Pagos.Any(Function(x) x.Metodo = MetodoApartado)
                    If apartado IsNot Nothing Then
                        If Not conApartado Then Throw New InvalidOperationException("Un apartado se entrega con la forma de pago Apartado.")
                        Dim pagado As Decimal = Apartados.PagadoEn(cn, tx, t.ApartadoId)
                        If pagado <> t.Total Then
                            Throw New InvalidOperationException("El apartado N° " & t.ApartadoId & " suma " & ImpresorTicket.Dinero(t.Total) & " y el cliente ha pagado " &
                                                                ImpresorTicket.Dinero(pagado) & ". Registre lo que falta antes de entregarlo.")
                        End If
                    ElseIf conApartado Then
                        Throw New InvalidOperationException("La forma de pago Apartado solo sirve para entregar un apartado.")
                    End If

                    Dim numero As Integer
                    Using cmd As New MySqlCommand(
                        "INSERT INTO ventas (fecha, cliente_codigo, cliente_nombre, cliente_ruc, cajero, subtotal, descuento, impuesto, impuesto_porc, total, recibido, cambio, metodo_pago, estado, turno_id, uid, " &
                        "  impuesto_especial_porc, base_general, base_especial, base_exenta, isv_general, isv_especial, " &
                        "  huella, descuento_porc, descuento_autorizado_por, cliente_documento, exento_documento, precios_con_isv) " &
                        "VALUES (@fecha, @ccod, @cnom, @cruc, @cajero, @sub, @desc, @imp, @porc, @total, @rec, @cambio, @metodo, 'Completada', @turno, @uid, " &
                        "  @porce, @bg, @be, @bx, @ig, @ie, @huella, @dporc, @dpor, @cdoc, @exdoc, @conisv)", cn, tx)
                        cmd.Parameters.AddWithValue("@conisv", If(t.PreciosConIsv.GetValueOrDefault(), 1, 0))
                        cmd.Parameters.AddWithValue("@exdoc", If(t.ExentoDocumento, "").Trim())
                        cmd.Parameters.AddWithValue("@huella", huella)
                        cmd.Parameters.AddWithValue("@dporc", t.DescuentoPorc)
                        cmd.Parameters.AddWithValue("@dpor", t.DescuentoAutorizadoPor)
                        cmd.Parameters.AddWithValue("@cdoc", If(t.ClienteDocumento, "").Trim())
                        cmd.Parameters.AddWithValue("@fecha", t.Fecha)
                        cmd.Parameters.AddWithValue("@ccod", If(String.IsNullOrWhiteSpace(clienteCodigo), CObj(DBNull.Value), CObj(clienteCodigo.Trim())))
                        cmd.Parameters.AddWithValue("@cnom", t.ClienteNombre)
                        cmd.Parameters.AddWithValue("@cruc", t.ClienteRuc)
                        cmd.Parameters.AddWithValue("@cajero", t.Cajero)
                        cmd.Parameters.AddWithValue("@sub", t.Subtotal)
                        cmd.Parameters.AddWithValue("@desc", t.Descuento)
                        cmd.Parameters.AddWithValue("@imp", t.Impuesto)
                        cmd.Parameters.AddWithValue("@porc", t.ImpuestoPorc)
                        cmd.Parameters.AddWithValue("@total", t.Total)
                        cmd.Parameters.AddWithValue("@rec", t.Recibido)
                        cmd.Parameters.AddWithValue("@cambio", t.Cambio)
                        cmd.Parameters.AddWithValue("@metodo", t.MetodoPago)
                        cmd.Parameters.AddWithValue("@turno", If(turno > 0, CObj(turno), CObj(DBNull.Value)))
                        cmd.Parameters.AddWithValue("@uid", If(t.Uid = "", CObj(DBNull.Value), CObj(t.Uid)))
                        cmd.Parameters.AddWithValue("@porce", t.ImpuestoEspecialPorc)
                        cmd.Parameters.AddWithValue("@bg", t.BaseGeneral)
                        cmd.Parameters.AddWithValue("@be", t.BaseEspecial)
                        cmd.Parameters.AddWithValue("@bx", t.BaseExenta)
                        cmd.Parameters.AddWithValue("@ig", t.ImpuestoGeneral)
                        cmd.Parameters.AddWithValue("@ie", t.ImpuestoEspecial)
                        cmd.ExecuteNonQuery()
                        numero = CInt(cmd.LastInsertedId)
                    End Using

                    For Each p As PagoVenta In t.Pagos
                        BD.EjecutarEn(cn, tx, "INSERT INTO pagos (venta_id, metodo, monto, referencia) VALUES (@v, @m, @n, @r)",
                                      "@v", numero, "@m", p.Metodo, "@n", p.Monto, "@r", p.Referencia)
                        ' Al crédito: va a la cuenta del cliente, sin pasar de su límite.
                        If p.Metodo = MetodoCredito Then Credito.CargarEn(cn, tx, clienteCodigo, numero, p.Monto, turno)
                    Next
                    If apartado IsNot Nothing Then Apartados.MarcarEntregadoEn(cn, tx, t.ApartadoId, numero)
                    ' La cuenta de la mesa se cierra con esta venta (si otra caja ya la cobró, no se guarda).
                    If t.ComandaId > 0 Then Comandas.CobrarEn(cn, tx, t.ComandaId, numero)

                    For Each l As LineaVenta In t.Lineas
                        BD.EjecutarEn(cn, tx,
                            "INSERT INTO detalle_venta (venta_id, producto_codigo, descripcion, cantidad, precio, importe, impuesto, costo, precio_lista) " &
                            "VALUES (@v, @c, @d, @n, @p, @i, @imp, @costo, @lista)",
                            "@v", numero, "@c", l.Codigo, "@d", l.Descripcion, "@n", l.Cantidad, "@p", l.Precio, "@i", l.Importe, "@imp", Impuestos.Normalizar(l.Impuesto),
                            "@costo", costos(l.Codigo), "@lista", If(l.PrecioLista > 0D, CObj(l.PrecioLista), DBNull.Value))
                        If Not servicios.Contains(l.Codigo) Then RegistrarMovimiento(cn, tx, l.Codigo, "Venta", -l.Cantidad, "Ticket " & numero.ToString("000000"))
                        If conCombo.Contains(l.Codigo) Then Combos.VenderEn(cn, tx, numero, l.Codigo, l.Descripcion, l.Cantidad)
                        ' Los productos con número de serie anotan qué unidades salieron (y su garantía).
                        Series.VenderEn(cn, tx, numero, l.Codigo, l.Series, l.Cantidad, t.Fecha)
                    Next

                    ' Con facturación fiscal, la factura (número con CAI) se emite en esta misma
                    ' transacción: si la venta no se guarda, el número tampoco se gasta.
                    Dim documento As DocumentoFiscal = Fiscal.EmitirEn(cn, tx, numero, t)

                    ' Los precios rebajados siempre quedan en la bitácora, con quién los autorizó.
                    If rebajas.Count > 0 Then
                        Seguridad.AnotarEn(cn, tx, "Precio rebajado", "Ticket " & numero.ToString("000000") & ": " & String.Join("; ", rebajas), t.PrecioAutorizadoPor)
                    End If
                    If t.DescuentoAutorizadoPor <> "" AndAlso Not String.Equals(t.DescuentoAutorizadoPor, Seguridad.UsuarioActual, StringComparison.OrdinalIgnoreCase) Then
                        Seguridad.AnotarEn(cn, tx, "Descuento", "Ticket " & numero.ToString("000000") & ": " & t.DescuentoPorc.ToString("0.##") &
                                           " % (" & ImpresorTicket.Dinero(t.Descuento) & ")", t.DescuentoAutorizadoPor)
                    End If

                    tx.Commit()
                    Seguridad.Gastar(t.AutorizacionDescuento)
                    t.AutorizacionDescuento = Nothing
                    Seguridad.Gastar(t.AutorizacionPrecio)
                    t.AutorizacionPrecio = Nothing
                    t.Numero = numero
                    t.Estado = "Completada"
                    t.Fiscal = documento
                    Return numero
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Function

    ''' <summary>
    ''' Vuelve a calcular la venta en el servidor con el descuento y las tasas de la tabla ajustes
    ''' (o las fiscales), y la rechaza si no coincide con lo que mostró la caja. Un descuento exige
    ''' que lo dé o lo autorice un administrador. Llena los montos de la venta con los calculados.
    ''' </summary>
    ''' <summary>Tasas vigentes en la base (las mismas con que el servidor recalcula cada venta).</summary>
    Friend Function TasasEn(cn As MySqlConnection, tx As MySqlTransaction, ByRef general As Decimal, ByRef especial As Decimal) As String
        Dim pais As String = Fiscal.LeerAjusteEn(cn, tx, "fiscal.pais", "").Trim().ToUpperInvariant()
        If Fiscal.ProveedorPara(pais) IsNot Nothing Then
            general = DecimalDe(Fiscal.LeerAjusteEn(cn, tx, "impuesto.general", "15"))
            especial = DecimalDe(Fiscal.LeerAjusteEn(cn, tx, "impuesto.especial", "18"))
        Else
            general = DecimalDe(Fiscal.LeerAjusteEn(cn, tx, "venta.impuesto", "0"))
            especial = general
        End If
        Return pais
    End Function

    Private Sub Recalcular(cn As MySqlConnection, tx As MySqlTransaction, t As DatosTicket, clienteCodigo As String)
        Dim general, especial As Decimal
        Dim pais As String = TasasEn(cn, tx, general, especial)
        If t.ModoFiscal IsNot Nothing AndAlso Not String.Equals(t.ModoFiscal.Trim(), pais, StringComparison.OrdinalIgnoreCase) Then
            Throw New InvalidOperationException(If(pais = "",
                "Otra computadora apagó la facturación fiscal. Vuelva a abrir Ventas antes de cobrar.",
                "Otra computadora activó la facturación fiscal. Vuelva a abrir Ventas para cobrar con factura."))
        End If

        ' Precios rebajados por renglón: los autoriza quien puede dar descuentos.
        If t.Lineas.Any(Function(l) l.PrecioLista > 0D) Then
            t.PrecioAutorizadoPor = Seguridad.QuienAutoriza(Seguridad.AccionDescuento, t.AutorizacionPrecio)
        Else
            t.PrecioAutorizadoPor = ""
        End If

        If t.DescuentoPorc > 0D Then
            Dim permitido As Decimal = DecimalDe(Fiscal.LeerAjusteEn(cn, tx, "venta.descuento", "0"))
            If t.DescuentoPorc <> permitido Then
                Throw New InvalidOperationException("El descuento cambió: ahora es del " & permitido.ToString("0.##") & " %. Vuelva a abrir Ventas.")
            End If
            t.DescuentoAutorizadoPor = Seguridad.QuienAutoriza(Seguridad.AccionDescuento, t.AutorizacionDescuento)
        Else
            t.DescuentoAutorizadoPor = ""
        End If

        ' Cliente exonerado (orden de compra exenta, constancia o registro): todo va exento. Solo
        ' para un cliente marcado como exento en la base, y con el número del documento.
        t.ExentoDocumento = If(t.ExentoDocumento, "").Trim()
        If t.ExentoDocumento <> "" Then
            If String.IsNullOrWhiteSpace(clienteCodigo) OrElse
               Convert.ToInt64(BD.ConsultarEn(cn, tx, "SELECT COUNT(*) AS n FROM clientes WHERE codigo = @c AND exento = 1",
                                              "@c", clienteCodigo.Trim()).Rows(0)("n")) = 0 Then
                Throw New InvalidOperationException("Solo un cliente marcado como exento puede comprar sin ISV. Revíselo en Clientes.")
            End If
            If t.ExentoDocumento.Length > 60 Then t.ExentoDocumento = t.ExentoDocumento.Substring(0, 60)
            For Each l As LineaVenta In t.Lineas
                l.Impuesto = Impuestos.Exento
            Next
        End If

        Dim calc As TotalesVenta = TotalesVenta.Calcular(t.Lineas, t.DescuentoPorc, general, especial, t.PreciosConIsv.GetValueOrDefault())
        If calc.Subtotal <> t.Subtotal OrElse calc.Descuento <> t.Descuento OrElse calc.Impuesto <> t.Impuesto OrElse calc.Total <> t.Total Then
            Throw New InvalidOperationException("El total de la caja (" & ImpresorTicket.Dinero(t.Total) & ") no coincide con el calculado (" &
                                                ImpresorTicket.Dinero(calc.Total) & "). Las tasas o el descuento cambiaron: vuelva a abrir Ventas.")
        End If
        t.PonerTotales(calc, general, especial)

        ' Con factura fiscal, desde cierto monto la venta debe llevar RTN o documento del cliente.
        If Fiscal.ProveedorPara(pais) IsNot Nothing Then
            Dim tope As Decimal = DecimalDe(Fiscal.LeerAjusteEn(cn, tx, "fiscal.monto_identificar", "10000"))
            If tope > 0D AndAlso t.Total >= tope AndAlso String.IsNullOrWhiteSpace(t.ClienteRuc) AndAlso String.IsNullOrWhiteSpace(t.ClienteDocumento) Then
                Throw New InvalidOperationException("Una venta de " & ImpresorTicket.Dinero(tope) & " o más debe llevar el RTN o el documento del cliente.")
            End If
        End If

        AplicarPagos(t)
    End Sub

    ''' <summary>Forma de pago de una venta pagada con varias.</summary>
    Public Const MetodoMixto As String = "Mixto"

    ''' <summary>
    ''' Reparte el total de la venta entre sus formas de pago. Lo que no es efectivo se aplica tal
    ''' cual (no puede pasar del total: con tarjeta no se da cambio) y el efectivo cubre el resto; lo
    ''' que sobra de efectivo es el cambio. Deja en Pagos lo que se aplicó a la venta (la suma es el
    ''' total), en Recibido lo que entregó el cliente y en MetodoPago la forma, o "Mixto".
    ''' </summary>
    Friend Sub AplicarPagos(t As DatosTicket)
        Dim entrada As New List(Of PagoVenta)()
        If t.Pagos Is Nothing OrElse t.Pagos.Count = 0 Then
            Dim efectivo As Boolean = String.Equals(t.MetodoPago, "Efectivo", StringComparison.OrdinalIgnoreCase)
            entrada.Add(New PagoVenta(t.MetodoPago, If(efectivo, t.Recibido, t.Total)))
        Else
            entrada.AddRange(t.Pagos)
        End If
        ' Nombres como en la lista (Efectivo, Tarjeta, Transferencia), y el efectivo en una sola parte.
        Dim otros As New List(Of PagoVenta)()
        Dim efectivoRecibido As Decimal = 0D
        Dim hayEfectivo As Boolean = False
        If entrada.Count > 1 AndAlso entrada.Any(Function(p) NombreMetodo(p.Metodo) = MetodoCredito) Then
            Throw New InvalidOperationException("El crédito no se combina con otras formas de pago: venda todo al crédito y registre el abono aparte.")
        End If
        If entrada.Count > 1 AndAlso entrada.Any(Function(p) NombreMetodo(p.Metodo) = MetodoApartado) Then
            Throw New InvalidOperationException("Un apartado se entrega con la forma de pago Apartado sola: lo que falte se abona antes.")
        End If
        For Each p As PagoVenta In entrada
            Dim metodo As String = NombreMetodo(p.Metodo)
            If metodo = "Efectivo" Then
                efectivoRecibido += p.Monto
                hayEfectivo = True
            Else
                otros.Add(New PagoVenta(metodo, Math.Round(p.Monto, 2, MidpointRounding.AwayFromZero), If(p.Referencia, "").Trim()))
            End If
        Next
        Dim sinEfectivo As Decimal = otros.Sum(Function(p) p.Monto)
        If sinEfectivo > t.Total Then
            Throw New InvalidOperationException("Con tarjeta o transferencia no se puede pagar más que el total (" & ImpresorTicket.Dinero(t.Total) & ").")
        End If
        Dim faltaEnEfectivo As Decimal = t.Total - sinEfectivo
        If faltaEnEfectivo > 0D AndAlso Not hayEfectivo Then
            Throw New InvalidOperationException("Las formas de pago no cubren el total: faltan " & ImpresorTicket.Dinero(faltaEnEfectivo) & ".")
        End If
        If efectivoRecibido < faltaEnEfectivo Then
            Throw New InvalidOperationException(If(otros.Count = 0, "El efectivo recibido no alcanza para el total.",
                "El efectivo recibido no alcanza: faltan " & ImpresorTicket.Dinero(faltaEnEfectivo - efectivoRecibido) & "."))
        End If
        If hayEfectivo AndAlso faltaEnEfectivo = 0D AndAlso otros.Count > 0 Then
            Throw New InvalidOperationException("La tarjeta o transferencia ya cubre el total: quite el efectivo.")
        End If

        Dim aplicados As New List(Of PagoVenta)()
        If hayEfectivo Then aplicados.Add(New PagoVenta("Efectivo", faltaEnEfectivo))
        aplicados.AddRange(otros)
        t.Pagos = aplicados
        t.Cambio = If(hayEfectivo, TotalesVenta.Cambio(efectivoRecibido, faltaEnEfectivo), 0D)
        t.Recibido = sinEfectivo + If(hayEfectivo, efectivoRecibido, 0D)
        t.MetodoPago = If(aplicados.Count = 1, aplicados(0).Metodo, MetodoMixto)
    End Sub

    ''' <summary>
    ''' Con un código de cliente, el nombre y el RTN salen de la base (un código que no existe se
    ''' rechaza). Sin código, se usa lo escrito. Un RTN siempre lleva nombre o razón social.
    ''' </summary>
    Private Sub PonerCliente(cn As MySqlConnection, tx As MySqlTransaction, t As DatosTicket, clienteCodigo As String)
        If clienteCodigo <> "" Then
            Dim c As DataTable = BD.ConsultarEn(cn, tx, "SELECT nombre, ruc, dni FROM clientes WHERE codigo = @c", "@c", clienteCodigo)
            If c.Rows.Count = 0 Then Throw New InvalidOperationException("El cliente " & clienteCodigo & " no existe. Búsquelo de nuevo o deje el código vacío.")
            t.ClienteNombre = Convert.ToString(c.Rows(0)("nombre"))
            t.ClienteRuc = Convert.ToString(c.Rows(0)("ruc"))
            If String.IsNullOrWhiteSpace(t.ClienteDocumento) Then t.ClienteDocumento = Convert.ToString(c.Rows(0)("dni"))
        End If
        t.ClienteNombre = If(t.ClienteNombre, "").Trim()
        t.ClienteRuc = If(t.ClienteRuc, "").Trim()
        If t.ClienteRuc <> "" AndAlso (t.ClienteNombre = "" OrElse String.Equals(t.ClienteNombre, "Consumidor final", StringComparison.OrdinalIgnoreCase)) Then
            Throw New InvalidOperationException("Con RTN hay que escribir el nombre o la razón social del cliente.")
        End If
    End Sub

    ''' <summary>
    ''' Anota que el comprobante se imprimió (o reimprimió) y devuelve cuántas veces van. Desde la
    ''' segunda, el ticket sale como COPIA. La reimpresión queda en la bitácora.
    ''' </summary>
    Public Function RegistrarImpresion(numero As Integer) As Integer
        If numero <= 0 Then Return 1
        BD.Ejecutar("UPDATE ventas SET impresiones = impresiones + 1 WHERE id = @id", "@id", numero)
        Dim n As Integer = Convert.ToInt32(BD.Escalar("SELECT impresiones FROM ventas WHERE id = @id", "@id", numero))
        If n > 1 Then Seguridad.Anotar("Reimpresión", "Ticket " & numero.ToString("000000") & " (impresión " & n.ToString() & ")", "")
        Return n
    End Function

    ''' <summary>
    ''' Anula una venta: devuelve los productos al stock y la marca como anulada.
    ''' La venta no se borra, así queda en el historial.
    ''' Si era en efectivo y su turno ya se cerró, el dinero devuelto sale del turno abierto
    ''' (una salida "Devolución ticket …") y el corte del turno original no cambia.
    ''' </summary>
    Public Sub Anular(numero As Integer, motivo As String)
        Seguridad.Exigir(Permiso.Anular, "anular ventas")
        If String.IsNullOrWhiteSpace(motivo) Then Throw New ArgumentException("Escriba el motivo de la anulación.")
        motivo = motivo.Trim()
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    ' Turno abierto bloqueado (compartido), igual que al vender: el cierre espera.
                    Dim turnoAbierto As Integer = Caja.TurnoAbiertoEn(cn, tx, False)
                    Dim turnoVenta As Integer = 0
                    Dim total As Decimal = 0D
                    Using cmd As New MySqlCommand("SELECT IFNULL(turno_id, 0), total, estado FROM ventas WHERE id = @id FOR UPDATE", cn, tx)
                        cmd.Parameters.AddWithValue("@id", numero)
                        Using r As MySqlDataReader = cmd.ExecuteReader()
                            If Not r.Read() OrElse String.Equals(r.GetString(2), "Anulada", StringComparison.OrdinalIgnoreCase) Then
                                Throw New InvalidOperationException("La venta no existe o ya estaba anulada.")
                            End If
                            turnoVenta = Convert.ToInt32(r.GetValue(0))
                            total = r.GetDecimal(1)
                        End Using
                    End Using
                    ' Lo que se pagó en efectivo (en una venta mixta, solo esa parte) es lo que sale del cajón.
                    Dim enEfectivo As Decimal = EfectivoDeVentaEn(cn, tx, numero)

                    ' Una venta con devoluciones ya no se anula: lo que queda se devuelve.
                    If Convert.ToDecimal(BD.ConsultarEn(cn, tx, "SELECT COALESCE(SUM(devuelto), 0) AS n FROM detalle_venta WHERE venta_id = @id",
                                                        "@id", numero).Rows(0)("n")) > 0D Then
                        Throw New InvalidOperationException("Esta venta ya tiene devoluciones. Para el resto, haga otra devolución.")
                    End If
                    ' Una factura fiscal solo se anula el mismo día; después se hace una devolución
                    ' (con su nota de crédito), como pide el SAR.
                    If Convert.ToInt64(BD.ConsultarEn(cn, tx,
                        "SELECT COUNT(*) AS n FROM fiscal_documentos WHERE venta_id = @id AND tipo_documento = '01' AND DATE(fecha) < CURDATE()",
                        "@id", numero).Rows(0)("n")) > 0 Then
                        Throw New InvalidOperationException("Una factura solo se puede anular el mismo día. Haga una devolución: se emite una nota de crédito.")
                    End If

                    Dim devolverDeOtroTurno As Boolean =
                        turnoVenta > 0 AndAlso turnoVenta <> turnoAbierto AndAlso enEfectivo > 0D
                    If devolverDeOtroTurno AndAlso turnoAbierto = 0 Then
                        Throw New InvalidOperationException("Esta venta en efectivo es de un turno ya cerrado. Abra la caja para registrar el dinero que devuelve.")
                    End If

                    BD.EjecutarEn(cn, tx,
                        "UPDATE ventas SET estado = 'Anulada', anulada_por = @u, anulada_fecha = NOW(), anulada_motivo = @m, anulada_turno_id = @t " &
                        "WHERE id = @id",
                        "@u", Seguridad.UsuarioActual, "@m", If(motivo, ""), "@t", turnoAbierto, "@id", numero)

                    Fiscal.AnularEn(cn, tx, numero, motivo)

                    ' La entrega de un apartado anulada: el apartado vuelve a quedar pendiente, con
                    ' sus abonos y su mercadería guardada (no vuelve al stock).
                    Dim apartadoReabierto As Integer = Apartados.ReabrirEn(cn, tx, numero)

                    ' Lo que se vendió al crédito sale de la cuenta del cliente.
                    Credito.DescontarEn(cn, tx, numero, Convert.ToDecimal(BD.ConsultarEn(cn, tx,
                        "SELECT COALESCE(SUM(monto), 0) AS n FROM pagos WHERE venta_id = @id AND metodo = @m", "@id", numero, "@m", MetodoCredito).Rows(0)("n")),
                        "Anulación", "Venta " & numero.ToString("000000") & " anulada", turnoAbierto)

                    If devolverDeOtroTurno Then
                        BD.EjecutarEn(cn, tx,
                            "INSERT INTO movimientos_caja (turno_id, fecha, tipo, monto, concepto, usuario) VALUES (@t, NOW(), 'Salida', @m, @c, @u)",
                            "@t", turnoAbierto, "@m", enEfectivo, "@c", "Devolución ticket " & numero.ToString("000000"), "@u", Seguridad.UsuarioActual)
                    End If

                    Dim lineas As New List(Of KeyValuePair(Of String, Decimal))()
                    Using cmd As New MySqlCommand("SELECT producto_codigo, cantidad FROM detalle_venta WHERE venta_id = @id", cn, tx)
                        cmd.Parameters.AddWithValue("@id", numero)
                        Using r As MySqlDataReader = cmd.ExecuteReader()
                            While r.Read()
                                lineas.Add(New KeyValuePair(Of String, Decimal)(r.GetString(0), r.GetDecimal(1)))
                            End While
                        End Using
                    End Using

                    lineas.Sort(Function(a, b) String.CompareOrdinal(a.Key, b.Key))   ' mismo orden que al vender
                    If apartadoReabierto > 0 Then lineas.Clear()
                    For Each l In lineas
                        ' Un producto dado de baja también recibe su stock: la mercadería volvió.
                        ' (Solo si se borró de verdad, de una versión anterior, no hay a dónde devolverlo.)
                        If BD.EjecutarEn(cn, tx, "UPDATE productos SET stock = stock + @n WHERE codigo = @c AND controla_stock = 1", "@n", l.Value, "@c", l.Key) > 0 Then
                            RegistrarMovimiento(cn, tx, l.Key, "Anulación", l.Value, "Ticket " & numero.ToString("000000"))
                            Lotes.CuadrarEn(cn, tx, l.Key)
                        End If
                    Next
                    If apartadoReabierto = 0 Then Combos.DevolverEn(cn, tx, numero, "Anulación", "Ticket " & numero.ToString("000000"))
                    Series.AnularVentaEn(cn, tx, numero)
                    tx.Commit()
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Sub

    ''' <summary>Parte de una venta que se pagó en efectivo (lo aplicado, sin el cambio).</summary>
    Friend Function EfectivoDeVentaEn(cn As MySqlConnection, tx As MySqlTransaction, numero As Integer) As Decimal
        Return Convert.ToDecimal(BD.ConsultarEn(cn, tx,
            "SELECT COALESCE(SUM(monto), 0) AS n FROM pagos WHERE venta_id = @id AND metodo = 'Efectivo'", "@id", numero).Rows(0)("n"))
    End Function

    ''' <summary>Formas de pago de una venta guardada.</summary>
    Public Function PagosDe(numero As Integer) As List(Of PagoVenta)
        Dim l As New List(Of PagoVenta)()
        For Each f As DataRow In BD.Consultar("SELECT metodo, monto, referencia FROM pagos WHERE venta_id = @id ORDER BY id", "@id", numero).Rows
            l.Add(New PagoVenta(Convert.ToString(f("metodo")), Convert.ToDecimal(f("monto")), Convert.ToString(f("referencia"))))
        Next
        Return l
    End Function

    ''' <summary>Hora actual del servidor de datos.</summary>
    Friend Function HoraDelServidor(cn As MySqlConnection, tx As MySqlTransaction) As DateTime
        Using cmd As New MySqlCommand("SELECT NOW()", cn, tx)
            Return Convert.ToDateTime(cmd.ExecuteScalar())
        End Using
    End Function

    ''' <summary>Lee una venta guardada para reimprimir su ticket. Devuelve Nothing si no existe.</summary>
    Public Function Cargar(numero As Integer) As DatosTicket
        Dim v As DataTable = BD.Consultar("SELECT * FROM ventas WHERE id = @id", "@id", numero)
        If v.Rows.Count = 0 Then Return Nothing
        Dim f As DataRow = v.Rows(0)

        Dim t As New DatosTicket()
        t.Numero = numero
        t.Fecha = Convert.ToDateTime(f("fecha"))
        t.Cajero = Convert.ToString(f("cajero"))
        t.ClienteNombre = Convert.ToString(f("cliente_nombre"))
        t.ClienteRuc = Convert.ToString(f("cliente_ruc"))
        t.Subtotal = Convert.ToDecimal(f("subtotal"))
        t.Descuento = Convert.ToDecimal(f("descuento"))
        t.Impuesto = Convert.ToDecimal(f("impuesto"))
        t.ImpuestoPorc = Convert.ToDecimal(f("impuesto_porc"))
        t.Total = Convert.ToDecimal(f("total"))
        t.Recibido = Convert.ToDecimal(f("recibido"))
        t.Cambio = Convert.ToDecimal(f("cambio"))
        t.MetodoPago = Convert.ToString(f("metodo_pago"))
        t.Estado = Convert.ToString(f("estado"))
        t.ImpuestoEspecialPorc = Convert.ToDecimal(f("impuesto_especial_porc"))
        If v.Columns.Contains("exento_documento") Then t.ExentoDocumento = Convert.ToString(f("exento_documento"))
        If v.Columns.Contains("precios_con_isv") Then t.PreciosConIsv = Convert.ToBoolean(f("precios_con_isv"))
        Dim mesa As Object = BD.Escalar("SELECT m.nombre FROM comandas c JOIN mesas m ON m.id = c.mesa_id WHERE c.venta_id = @v LIMIT 1", "@v", numero)
        If mesa IsNot Nothing AndAlso mesa IsNot DBNull.Value Then t.Mesa = Convert.ToString(mesa)
        If f.IsNull("base_general") Then
            ' Venta de antes del desglose por tipo de impuesto: todo era gravado con una sola tasa.
            t.BaseGeneral = t.Subtotal - t.Descuento
            t.ImpuestoGeneral = t.Impuesto
        Else
            t.BaseGeneral = Convert.ToDecimal(f("base_general"))
            t.BaseEspecial = Convert.ToDecimal(f("base_especial"))
            t.BaseExenta = Convert.ToDecimal(f("base_exenta"))
            t.ImpuestoGeneral = Convert.ToDecimal(f("isv_general"))
            t.ImpuestoEspecial = Convert.ToDecimal(f("isv_especial"))
        End If
        t.Fiscal = Fiscal.Cargar(numero)
        t.Pagos = PagosDe(numero)

        Dim conSerie As Dictionary(Of String, List(Of String)) = Series.DeVenta(numero)
        For Each d As DataRow In BD.Consultar("SELECT * FROM detalle_venta WHERE venta_id = @id ORDER BY id", "@id", numero).Rows
            Dim l As New LineaVenta()
            l.Codigo = Convert.ToString(d("producto_codigo"))
            l.Descripcion = Convert.ToString(d("descripcion"))
            l.Cantidad = Convert.ToDecimal(d("cantidad"))
            l.Precio = Convert.ToDecimal(d("precio"))
            l.Impuesto = Impuestos.Normalizar(Convert.ToString(d("impuesto")))
            If d.Table.Columns.Contains("precio_lista") AndAlso Not d.IsNull("precio_lista") Then l.PrecioLista = Convert.ToDecimal(d("precio_lista"))
            If conSerie.ContainsKey(l.Codigo) Then l.Series = conSerie(l.Codigo)
            t.Lineas.Add(l)
        Next
        Return t
    End Function

    ''' <summary>Número de la última venta guardada (0 si no hay ninguna).</summary>
    Public Function UltimoNumero() As Integer
        ' "La más reciente" (ORDER BY id DESC LIMIT 1) y no MAX(id): con un millón de ventas, MAX
        ' con un filtro recorre la tabla (1 s); así lee una o dos filas.
        Return NumeroO0(BD.Escalar("SELECT id FROM ventas WHERE estado <> 'Anulada' ORDER BY id DESC LIMIT 1"))
    End Function

    Private Function NumeroO0(r As Object) As Integer
        Return If(r Is Nothing OrElse r Is DBNull.Value, 0, Convert.ToInt32(r))
    End Function

    ''' <summary>
    ''' Última venta que cobró este usuario en esta caja (0 si no hay). Para reimprimir "el último
    ''' ticket": con varias cajas, el último de todos puede ser de otra persona.
    ''' </summary>
    Public Function UltimoNumeroDe(cajero As String) As Integer
        ' Usa el índice (cajero, id) de atrás hacia adelante (ver UltimoNumero).
        Return NumeroO0(BD.Escalar("SELECT id FROM ventas WHERE cajero = @c AND estado <> 'Anulada' ORDER BY id DESC LIMIT 1", "@c", If(cajero, "")))
    End Function

End Module

''' <summary>
''' El cobro ya se había guardado con este identificador, pero con otro contenido (el carrito se
''' cambió después de un fallo). La venta guardada es la que vale: hay que revisarla.
''' </summary>
Public Class VentaDistintaException
    Inherits InvalidOperationException
    Public ReadOnly Property Numero As Integer
    Public ReadOnly Property TotalGuardado As Decimal

    Public Sub New(numero As Integer, totalGuardado As Decimal)
        MyBase.New("Este cobro ya se había guardado como el ticket " & numero.ToString("000000") & " por " &
                   ImpresorTicket.Dinero(totalGuardado) & ", con otros productos o montos. Revise ese ticket antes de cobrar de nuevo.")
        Me.Numero = numero
        Me.TotalGuardado = totalGuardado
    End Sub
End Class

''' <summary>El precio o el impuesto de un producto cambió mientras estaba en el carrito.</summary>
Public Class PrecioCambiadoException
    Inherits InvalidOperationException
    Public ReadOnly Property Codigo As String

    Public Sub New(codigo As String, mensaje As String)
        MyBase.New(mensaje)
        Me.Codigo = codigo
    End Sub
End Class
