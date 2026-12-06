Imports MySql.Data.MySqlClient

''' <summary>Producto que el cliente devuelve: una línea de la venta y cuántas unidades.</summary>
Public Class LineaDevolucion
    ''' <summary>Id de la línea en detalle_venta.</summary>
    Public DetalleId As Integer
    Public Cantidad As Decimal
    ''' <summary>False si el producto vuelve dañado y no se puede volver a vender.</summary>
    Public AlStock As Boolean = True
    ''' <summary>Números de serie de las unidades que vuelven (productos con número de serie).</summary>
    Public Series As List(Of String)
End Class

''' <summary>Resultado de una devolución.</summary>
Public Class ResultadoDevolucion
    Public Id As Integer
    Public VentaId As Integer
    Public Total As Decimal
    Public MetodoPago As String = ""
    ''' <summary>Nota de crédito emitida (solo con facturación fiscal).</summary>
    Public NotaCredito As DocumentoFiscal
    Public Ticket As DatosTicket
End Class

''' <summary>
''' Devoluciones parciales o totales de una venta. A diferencia de anular, la venta queda como se
''' hizo y la devolución es un documento aparte: con facturación fiscal se emite una nota de
''' crédito que hace referencia a la factura. Se devuelve con la misma forma de pago; si fue en
''' efectivo, sale del turno abierto de esta caja y se descuenta en su corte.
''' </summary>
Public Module Devoluciones

    ''' <summary>Líneas de la venta con lo que todavía se puede devolver de cada una.</summary>
    Public Function LineasDevolvibles(ventaId As Integer) As DataTable
        Return BD.Consultar(
            "SELECT id, producto_codigo AS codigo, descripcion, cantidad, devuelto, cantidad - devuelto AS disponible, precio, impuesto " &
            "FROM detalle_venta WHERE venta_id = @v ORDER BY id", "@v", ventaId)
    End Function

    ''' <summary>
    ''' Registra la devolución. Hace falta el permiso de devolver (o la autorización de quien lo
    ''' tenga). El uid evita registrarla dos veces si se reintenta después de un fallo.
    ''' </summary>
    Public Function Registrar(ventaId As Integer, lineas As IList(Of LineaDevolucion), motivo As String,
                              Optional autorizacion As Autorizacion = Nothing, Optional uid As String = "") As ResultadoDevolucion
        motivo = If(motivo, "").Trim()
        If motivo = "" Then Throw New ArgumentException("Escriba el motivo de la devolución.")
        If lineas Is Nothing OrElse lineas.Count = 0 OrElse lineas.All(Function(l) l.Cantidad = 0) Then
            Throw New ArgumentException("Elija al menos un producto para devolver.")
        End If
        If lineas.Any(Function(l) l.Cantidad < 0) Then Throw New ArgumentException("Las cantidades no pueden ser negativas.")
        If lineas.GroupBy(Function(l) l.DetalleId).Any(Function(g) g.Count() > 1) Then Throw New ArgumentException("Una línea está repetida.")
        uid = If(uid, "").Trim()

        If uid <> "" Then
            Dim previa As Object = BD.Escalar("SELECT id FROM devoluciones WHERE uid = @u", "@u", uid)
            If previa IsNot Nothing Then Return Cargar(Convert.ToInt32(previa))
        End If

        Dim autorizo As String = Seguridad.QuienAutoriza(Seguridad.AccionDevolver, autorizacion)
        Dim resultado As New ResultadoDevolucion() With {.VentaId = ventaId}
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    BD.ExigirVersionEn(cn, tx)
                    Seguridad.ExigirUsuarioActivoEn(cn, tx)
                    Dim turno As Integer = Caja.TurnoAbiertoEn(cn, tx, False)
                    If turno = 0 Then Throw New InvalidOperationException("Primero abra la caja: la devolución sale del turno abierto.")

                    Dim v As DataTable = BD.ConsultarEn(cn, tx,
                        "SELECT estado, metodo_pago, descuento_porc, impuesto_porc, impuesto_especial_porc, cliente_nombre, cliente_ruc, " &
                        "  exento_documento, precios_con_isv FROM ventas WHERE id = @id FOR UPDATE", "@id", ventaId)
                    If v.Rows.Count = 0 Then Throw New InvalidOperationException("La venta no existe.")
                    Dim fv As DataRow = v.Rows(0)
                    If String.Equals(Convert.ToString(fv("estado")), "Anulada", StringComparison.OrdinalIgnoreCase) Then
                        Throw New InvalidOperationException("La venta está anulada: no se puede devolver.")
                    End If

                    ' Las líneas se leen bloqueadas y en orden: dos devoluciones de la misma venta
                    ' a la vez no devuelven más de lo vendido.
                    Dim devueltas As New List(Of LineaVenta)()
                    Dim filas As New List(Of Tuple(Of LineaDevolucion, LineaVenta))()
                    For Each l As LineaDevolucion In lineas.Where(Function(x) x.Cantidad > 0).OrderBy(Function(x) x.DetalleId)
                        Dim d As DataTable = BD.ConsultarEn(cn, tx,
                            "SELECT producto_codigo, descripcion, cantidad, devuelto, precio, impuesto FROM detalle_venta " &
                            "WHERE id = @id AND venta_id = @v FOR UPDATE", "@id", l.DetalleId, "@v", ventaId)
                        If d.Rows.Count = 0 Then Throw New InvalidOperationException("Ese producto no es de esta venta.")
                        Dim fd As DataRow = d.Rows(0)
                        Dim disponible As Decimal = Convert.ToDecimal(fd("cantidad")) - Convert.ToDecimal(fd("devuelto"))
                        If Not Cantidades.Valida(l.Cantidad) Then Throw New ArgumentException("La cantidad a devolver tiene más de 3 decimales.")
                        Inventario.ExigirCantidadEn(cn, tx, Convert.ToString(fd("producto_codigo")), l.Cantidad)
                        If l.Cantidad > disponible Then
                            Throw New InvalidOperationException("De """ & Convert.ToString(fd("descripcion")) & """ solo se pueden devolver " &
                                                                Cantidades.Texto(disponible) & " (el resto ya se devolvió).")
                        End If
                        Dim lv As New LineaVenta() With {
                            .Codigo = Convert.ToString(fd("producto_codigo")),
                            .Descripcion = Convert.ToString(fd("descripcion")),
                            .Cantidad = l.Cantidad,
                            .Precio = Convert.ToDecimal(fd("precio")),
                            .Impuesto = Impuestos.Normalizar(Convert.ToString(fd("impuesto")))}
                        devueltas.Add(lv)
                        filas.Add(Tuple.Create(l, lv))
                    Next

                    ' Se devuelve lo que se cobró: mismo descuento y mismas tasas que la venta.
                    Dim descPorc As Decimal = Convert.ToDecimal(fv("descuento_porc"))
                    Dim tasaG As Decimal = Convert.ToDecimal(fv("impuesto_porc"))
                    Dim tasaE As Decimal = Convert.ToDecimal(fv("impuesto_especial_porc"))
                    Dim conIsv As Boolean = Convert.ToBoolean(fv("precios_con_isv"))
                    Dim tot As TotalesVenta = TotalesVenta.Calcular(devueltas, descPorc, tasaG, tasaE, conIsv)
                    Dim metodo As String = Convert.ToString(fv("metodo_pago"))
                    ' Un apartado entregado se pagó con abonos: se devuelve en efectivo.
                    If String.Equals(metodo, Ventas.MetodoApartado, StringComparison.OrdinalIgnoreCase) Then metodo = "Efectivo"
                    If String.Equals(metodo, Ventas.MetodoMixto, StringComparison.OrdinalIgnoreCase) Then
                        ' Venta pagada con varias formas: se devuelve en efectivo mientras alcance lo
                        ' que se pagó en efectivo (menos lo ya devuelto así); si no, por la otra forma
                        ' de pago con que se pagó más.
                        Dim efectivoLibre As Decimal = Ventas.EfectivoDeVentaEn(cn, tx, ventaId) - Convert.ToDecimal(BD.ConsultarEn(cn, tx,
                            "SELECT COALESCE(SUM(total), 0) AS n FROM devoluciones WHERE venta_id = @v AND metodo_pago = 'Efectivo'",
                            "@v", ventaId).Rows(0)("n"))
                        If tot.Total <= efectivoLibre Then
                            metodo = "Efectivo"
                        Else
                            Dim otro As DataTable = BD.ConsultarEn(cn, tx,
                                "SELECT metodo FROM pagos WHERE venta_id = @v AND metodo <> 'Efectivo' ORDER BY monto DESC, id LIMIT 1", "@v", ventaId)
                            metodo = If(otro.Rows.Count > 0, Convert.ToString(otro.Rows(0)("metodo")), "Efectivo")
                        End If
                    End If
                    Dim fecha As DateTime = Ventas.HoraDelServidor(cn, tx)

                    Dim id As Integer
                    Using cmd As New MySqlCommand(
                        "INSERT INTO devoluciones (venta_id, fecha, usuario, autorizado_por, motivo, turno_id, metodo_pago, subtotal, descuento, impuesto, total, " &
                        "  base_general, base_especial, base_exenta, isv_general, isv_especial, uid) " &
                        "VALUES (@v, @f, @u, @a, @m, @t, @mp, @s, @d, @i, @tot, @bg, @be, @bx, @ig, @ie, @uid)", cn, tx)
                        cmd.Parameters.AddWithValue("@v", ventaId)
                        cmd.Parameters.AddWithValue("@f", fecha)
                        cmd.Parameters.AddWithValue("@u", Seguridad.UsuarioActual)
                        cmd.Parameters.AddWithValue("@a", If(String.Equals(autorizo, Seguridad.UsuarioActual, StringComparison.OrdinalIgnoreCase), "", autorizo))
                        cmd.Parameters.AddWithValue("@m", If(motivo.Length > 255, motivo.Substring(0, 255), motivo))
                        cmd.Parameters.AddWithValue("@t", turno)
                        cmd.Parameters.AddWithValue("@mp", metodo)
                        cmd.Parameters.AddWithValue("@s", tot.Subtotal)
                        cmd.Parameters.AddWithValue("@d", tot.Descuento)
                        cmd.Parameters.AddWithValue("@i", tot.Impuesto)
                        cmd.Parameters.AddWithValue("@tot", tot.Total)
                        cmd.Parameters.AddWithValue("@bg", tot.BaseGeneral)
                        cmd.Parameters.AddWithValue("@be", tot.BaseEspecial)
                        cmd.Parameters.AddWithValue("@bx", tot.BaseExenta)
                        cmd.Parameters.AddWithValue("@ig", tot.ImpuestoGeneral)
                        cmd.Parameters.AddWithValue("@ie", tot.ImpuestoEspecial)
                        cmd.Parameters.AddWithValue("@uid", If(uid = "", CObj(DBNull.Value), CObj(uid)))
                        cmd.ExecuteNonQuery()
                        id = CInt(cmd.LastInsertedId)
                    End Using
                    ' Una venta al crédito se devuelve bajando lo que debe el cliente (o queda a su favor).
                    If String.Equals(metodo, Ventas.MetodoCredito, StringComparison.OrdinalIgnoreCase) Then
                        Credito.DescontarEn(cn, tx, ventaId, tot.Total, "Devolución", "Devolución N° " & id & " de la venta " & ventaId.ToString("000000"), turno)
                    End If

                    Dim referencia As String = "Devolución " & id.ToString("000000") & " (ticket " & ventaId.ToString("000000") & ")"
                    ' El stock se toca en el mismo orden que al vender (por código).
                    For Each par In filas.OrderBy(Function(x) x.Item2.Codigo, StringComparer.Ordinal)
                        Dim l As LineaDevolucion = par.Item1
                        Dim lv As LineaVenta = par.Item2
                        BD.EjecutarEn(cn, tx,
                            "INSERT INTO detalle_devolucion (devolucion_id, detalle_id, producto_codigo, descripcion, cantidad, precio, impuesto, importe, devuelto_al_stock) " &
                            "VALUES (@d, @det, @c, @desc, @n, @p, @imp, @i, @s)",
                            "@d", id, "@det", l.DetalleId, "@c", lv.Codigo, "@desc", lv.Descripcion, "@n", lv.Cantidad, "@p", lv.Precio,
                            "@imp", lv.Impuesto, "@i", lv.Importe, "@s", If(l.AlStock, 1, 0))
                        BD.EjecutarEn(cn, tx, "UPDATE detalle_venta SET devuelto = devuelto + @n WHERE id = @id", "@n", lv.Cantidad, "@id", l.DetalleId)
                        If l.AlStock AndAlso BD.EjecutarEn(cn, tx, "UPDATE productos SET stock = stock + @n WHERE codigo = @c AND controla_stock = 1", "@n", lv.Cantidad, "@c", lv.Codigo) > 0 Then
                            Ventas.RegistrarMovimiento(cn, tx, lv.Codigo, "Devolución", lv.Cantidad, referencia)
                            Lotes.CuadrarEn(cn, tx, lv.Codigo)
                        End If
                        ' Un combo devuelve los productos que llevaba (en proporción a lo devuelto).
                        If l.AlStock Then
                            Dim vendidos As Decimal = Convert.ToDecimal(BD.ConsultarEn(cn, tx, "SELECT cantidad FROM detalle_venta WHERE id = @id", "@id", l.DetalleId).Rows(0)(0))
                            Combos.DevolverEn(cn, tx, ventaId, "Devolución", referencia, lv.Codigo, lv.Cantidad, vendidos)
                        End If
                        ' Las unidades con número de serie vuelven a estar disponibles (o de baja si vienen dañadas).
                        Series.DevolverEn(cn, tx, ventaId, lv.Codigo, l.Series, lv.Cantidad, l.AlStock)
                    Next

                    ' Con factura fiscal, la devolución lleva su nota de crédito.
                    Dim ticket As New DatosTicket() With {
                        .Numero = ventaId, .Fecha = fecha, .Cajero = Seguridad.UsuarioActual,
                        .ClienteNombre = Convert.ToString(fv("cliente_nombre")), .ClienteRuc = Convert.ToString(fv("cliente_ruc")),
                        .MetodoPago = metodo, .DescuentoPorc = descPorc, .PreciosConIsv = conIsv}
                    ticket.Lineas.AddRange(devueltas)
                    ticket.PonerTotales(tot, tasaG, tasaE)
                    resultado.NotaCredito = Fiscal.EmitirNotaCreditoEn(cn, tx, ventaId, id, ticket)

                    Seguridad.AnotarEn(cn, tx, "Devolución", referencia & ": " & ImpresorTicket.Dinero(tot.Total) & " · " & motivo,
                                       If(String.Equals(autorizo, Seguridad.UsuarioActual, StringComparison.OrdinalIgnoreCase), "", autorizo))
                    tx.Commit()
                    Seguridad.Gastar(autorizacion)
                    resultado.Id = id
                    resultado.Total = tot.Total
                    resultado.MetodoPago = metodo
                    resultado.Ticket = ticket
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
        Return resultado
    End Function

    ''' <summary>Lee una devolución guardada (para reimprimirla).</summary>
    Public Function Cargar(id As Integer) As ResultadoDevolucion
        Dim t As DataTable = BD.Consultar(
            "SELECT d.*, v.cliente_nombre, v.cliente_ruc, v.descuento_porc, v.impuesto_porc, v.impuesto_especial_porc, v.precios_con_isv " &
            "FROM devoluciones d JOIN ventas v ON v.id = d.venta_id WHERE d.id = @id", "@id", id)
        If t.Rows.Count = 0 Then Return Nothing
        Dim f As DataRow = t.Rows(0)
        Dim r As New ResultadoDevolucion() With {
            .Id = id, .VentaId = Convert.ToInt32(f("venta_id")), .Total = Convert.ToDecimal(f("total")),
            .MetodoPago = Convert.ToString(f("metodo_pago"))}
        Dim ticket As New DatosTicket() With {
            .Numero = r.VentaId, .Fecha = Convert.ToDateTime(f("fecha")), .Cajero = Convert.ToString(f("usuario")),
            .ClienteNombre = Convert.ToString(f("cliente_nombre")), .ClienteRuc = Convert.ToString(f("cliente_ruc")),
            .MetodoPago = r.MetodoPago, .DescuentoPorc = Convert.ToDecimal(f("descuento_porc")),
            .Subtotal = Convert.ToDecimal(f("subtotal")), .Descuento = Convert.ToDecimal(f("descuento")),
            .Impuesto = Convert.ToDecimal(f("impuesto")), .Total = r.Total,
            .ImpuestoPorc = Convert.ToDecimal(f("impuesto_porc")), .ImpuestoEspecialPorc = Convert.ToDecimal(f("impuesto_especial_porc")),
            .BaseGeneral = Convert.ToDecimal(f("base_general")), .BaseEspecial = Convert.ToDecimal(f("base_especial")),
            .BaseExenta = Convert.ToDecimal(f("base_exenta")), .ImpuestoGeneral = Convert.ToDecimal(f("isv_general")),
            .ImpuestoEspecial = Convert.ToDecimal(f("isv_especial")), .PreciosConIsv = Convert.ToBoolean(f("precios_con_isv"))}
        For Each d As DataRow In BD.Consultar("SELECT * FROM detalle_devolucion WHERE devolucion_id = @id ORDER BY id", "@id", id).Rows
            ticket.Lineas.Add(New LineaVenta() With {
                .Codigo = Convert.ToString(d("producto_codigo")), .Descripcion = Convert.ToString(d("descripcion")),
                .Cantidad = Convert.ToDecimal(d("cantidad")), .Precio = Convert.ToDecimal(d("precio")),
                .Impuesto = Impuestos.Normalizar(Convert.ToString(d("impuesto")))})
        Next
        r.Ticket = ticket
        r.NotaCredito = Fiscal.CargarNotaCredito(id)
        Return r
    End Function

    ''' <summary>Renglones del comprobante de devolución (o de la nota de crédito) para la ticketera.</summary>
    Public Function Componer(r As ResultadoDevolucion) As List(Of RenglonTicket)
        Dim c As Integer = AppConfig.Columnas
        Dim raya As String = New String("-"c, c)
        Dim d = Function(v As Decimal) ImpresorTicket.Dinero(v)
        Dim l As New List(Of RenglonTicket)()
        ImpresorTicket.AgregarEncabezado(l, c)
        l.Add(New RenglonTicket(raya))
        If r.NotaCredito IsNot Nothing Then
            l.Add(New RenglonTicket(ImpresorTicket.Centrar("NOTA DE CRÉDITO", c), True))
            l.Add(New RenglonTicket("N° " & r.NotaCredito.Numero))
            l.Add(New RenglonTicket("CAI: " & r.NotaCredito.Cai))
            l.Add(New RenglonTicket("Factura que modifica: " & r.NotaCredito.DocumentoReferencia))
        Else
            l.Add(New RenglonTicket(ImpresorTicket.Centrar("DEVOLUCIÓN", c), True))
            l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Devolución N°:", r.Id.ToString("000000"), c)))
            l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Ticket original:", r.VentaId.ToString("000000"), c)))
        End If
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Fecha:", r.Ticket.Fecha.ToString("dd/MM/yyyy HH:mm"), c)))
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Cliente:", r.Ticket.ClienteNombre, c)))
        If r.Ticket.ClienteRuc <> "" Then l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("RTN:", r.Ticket.ClienteRuc, c)))
        l.Add(New RenglonTicket(raya))
        For Each lv As LineaVenta In r.Ticket.Lineas
            l.Add(New RenglonTicket(lv.Descripcion))
            l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("  " & Cantidades.Texto(lv.Cantidad) & " x " & d(lv.Precio), d(lv.Importe), c)))
        Next
        l.Add(New RenglonTicket(raya))
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Subtotal:", d(r.Ticket.Subtotal), c)))
        If r.Ticket.Descuento <> 0 Then l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Descuento:", "-" & d(r.Ticket.Descuento), c)))
        If r.Ticket.BaseExenta <> 0 Then l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Importe exento:", d(r.Ticket.BaseExenta), c)))
        If r.Ticket.ImpuestoGeneral <> 0 Then l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("ISV " & r.Ticket.ImpuestoPorc.ToString("0.##") & "%:", d(r.Ticket.ImpuestoGeneral), c)))
        If r.Ticket.ImpuestoEspecial <> 0 Then l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("ISV " & r.Ticket.ImpuestoEspecialPorc.ToString("0.##") & "%:", d(r.Ticket.ImpuestoEspecial), c)))
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("TOTAL DEVUELTO:", d(r.Total), c), True))
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Forma de pago:", r.MetodoPago, c)))
        l.Add(New RenglonTicket(""))
        l.Add(New RenglonTicket("Firma del cliente: ____________________"))
        l.Add(New RenglonTicket(""))
        Return l
    End Function

End Module
