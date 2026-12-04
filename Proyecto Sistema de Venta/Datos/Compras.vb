Imports MySql.Data.MySqlClient

''' <summary>Un producto comprado: cuántas unidades y a qué costo cada una (sin ISV).</summary>
Public Class LineaCompra
    Public Codigo As String = ""
    Public Cantidad As Decimal
    Public Costo As Decimal

    Public Sub New()
    End Sub

    Public Sub New(codigo As String, cantidad As Decimal, costo As Decimal)
        Me.Codigo = codigo
        Me.Cantidad = cantidad
        Me.Costo = costo
    End Sub
End Class

''' <summary>Proveedores a los que se les compra la mercadería.</summary>
Public Module Proveedores

    ''' <summary>Crea (id = 0) o actualiza un proveedor. Devuelve su número.</summary>
    Public Function Guardar(id As Integer, nombre As String, rtn As String, telefono As String, contacto As String) As Integer
        Seguridad.Exigir(Permiso.Compras, "registrar proveedores")
        nombre = If(nombre, "").Trim()
        If nombre = "" Then Throw New ArgumentException("Escriba el nombre del proveedor.")
        If nombre.Length > 150 Then Throw New ArgumentException("El nombre del proveedor es muy largo (máximo 150 caracteres).")
        Dim otro As Object = BD.Escalar("SELECT id FROM proveedores WHERE nombre = @n AND id <> @id AND activo = 1", "@n", nombre, "@id", id)
        If otro IsNot Nothing Then Throw New InvalidOperationException("Ya hay un proveedor con ese nombre.")
        If id = 0 Then
            BD.Ejecutar("INSERT INTO proveedores (nombre, rtn, telefono, contacto) VALUES (@n, @r, @t, @c)",
                        "@n", nombre, "@r", Corto(rtn, 30), "@t", Corto(telefono, 30), "@c", Corto(contacto, 120))
            Return Convert.ToInt32(BD.Escalar("SELECT id FROM proveedores WHERE nombre = @n AND activo = 1", "@n", nombre))
        End If
        BD.Ejecutar("UPDATE proveedores SET nombre = @n, rtn = @r, telefono = @t, contacto = @c WHERE id = @id",
                    "@n", nombre, "@r", Corto(rtn, 30), "@t", Corto(telefono, 30), "@c", Corto(contacto, 120), "@id", id)
        Return id
    End Function

    Public Function Lista() As DataTable
        Return BD.Consultar("SELECT id, nombre, rtn, telefono, contacto FROM proveedores WHERE activo = 1 ORDER BY nombre")
    End Function

    Friend Function Corto(texto As String, largo As Integer) As String
        Dim t As String = If(texto, "").Trim()
        Return If(t.Length > largo, t.Substring(0, largo), t)
    End Function

End Module

''' <summary>
''' Compras (recepción de mercadería con su costo). Cada compra suma el stock, queda en el kardex
''' y actualiza el costo promedio ponderado del producto, que se guarda en cada venta para
''' calcular la utilidad.
''' </summary>
Public Module Compras

    ''' <summary>Registra una compra recibida y devuelve su número.</summary>
    ''' <param name="alCredito">True si se compró al crédito: queda en las cuentas por pagar al proveedor.</param>
    Public Function Registrar(proveedorId As Integer, factura As String, lineas As IList(Of LineaCompra), Optional nota As String = "",
                              Optional alCredito As Boolean = False) As Integer
        Seguridad.Exigir(Permiso.Compras, "registrar compras")
        If lineas Is Nothing OrElse lineas.Count = 0 Then Throw New ArgumentException("La compra no tiene productos.")
        Dim codigos As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For Each l As LineaCompra In lineas
            If l Is Nothing OrElse String.IsNullOrWhiteSpace(l.Codigo) Then Throw New ArgumentException("Hay un producto sin código en la compra.")
            If l.Cantidad <= 0 Then Throw New ArgumentException("La cantidad de " & l.Codigo & " debe ser mayor que cero.")
            If Not Cantidades.Valida(l.Cantidad) Then Throw New ArgumentException("La cantidad de " & l.Codigo & " tiene más de 3 decimales.")
            If l.Costo < 0D Then Throw New ArgumentException("El costo de " & l.Codigo & " no puede ser negativo.")
            If Not codigos.Add(l.Codigo.Trim()) Then Throw New ArgumentException(l.Codigo & " está dos veces en la compra. Junte las cantidades en una sola línea.")
        Next
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    BD.ExigirVersionEn(cn, tx)
                    If BD.ConsultarEn(cn, tx, "SELECT 1 FROM proveedores WHERE id = @p AND activo = 1", "@p", proveedorId).Rows.Count = 0 Then
                        Throw New InvalidOperationException("Elija un proveedor.")
                    End If
                    Dim total As Decimal = lineas.Sum(Function(l) Math.Round(l.Cantidad * l.Costo, 2, MidpointRounding.AwayFromZero))
                    Dim numero As Integer
                    Using cmd As New MySqlCommand(
                        "INSERT INTO compras (fecha, proveedor_id, factura, usuario, total, nota, al_credito) VALUES (NOW(), @p, @f, @u, @t, @n, @cr)", cn, tx)
                        cmd.Parameters.AddWithValue("@cr", alCredito)
                        cmd.Parameters.AddWithValue("@p", proveedorId)
                        cmd.Parameters.AddWithValue("@f", Proveedores.Corto(factura, 40))
                        cmd.Parameters.AddWithValue("@u", Seguridad.UsuarioActual)
                        cmd.Parameters.AddWithValue("@t", total)
                        cmd.Parameters.AddWithValue("@n", Proveedores.Corto(nota, 255))
                        cmd.ExecuteNonQuery()
                        numero = CInt(cmd.LastInsertedId)
                    End Using
                    ' En orden de código, como las ventas: dos operaciones no se traban.
                    For Each l As LineaCompra In lineas.OrderBy(Function(x) x.Codigo.Trim(), StringComparer.Ordinal)
                        Dim codigo As String = l.Codigo.Trim()
                        Dim p As DataTable = BD.ConsultarEn(cn, tx,
                            "SELECT descripcion, stock, costo, controla_stock, activo FROM productos WHERE codigo = @c FOR UPDATE", "@c", codigo)
                        If p.Rows.Count = 0 OrElse Not Convert.ToBoolean(p.Rows(0)("activo")) Then
                            Throw New InvalidOperationException("El producto " & codigo & " no existe o se dio de baja.")
                        End If
                        If Not Convert.ToBoolean(p.Rows(0)("controla_stock")) Then
                            Throw New InvalidOperationException(Convert.ToString(p.Rows(0)("descripcion")) & " es un servicio: no se compra para el inventario.")
                        End If
                        Inventario.ExigirCantidadEn(cn, tx, codigo, l.Cantidad)
                        Dim stock As Decimal = Convert.ToDecimal(p.Rows(0)("stock"))
                        Dim costoNuevo As Decimal = CostoPromedio(stock, Convert.ToDecimal(p.Rows(0)("costo")), l.Cantidad, l.Costo)
                        BD.EjecutarEn(cn, tx, "UPDATE productos SET stock = stock + @n, costo = @costo WHERE codigo = @c",
                                      "@n", l.Cantidad, "@costo", costoNuevo, "@c", codigo)
                        BD.EjecutarEn(cn, tx,
                            "INSERT INTO detalle_compra (compra_id, producto_codigo, descripcion, cantidad, costo, importe) VALUES (@v, @c, @d, @n, @costo, @i)",
                            "@v", numero, "@c", codigo, "@d", Convert.ToString(p.Rows(0)("descripcion")), "@n", l.Cantidad, "@costo", l.Costo,
                            "@i", Math.Round(l.Cantidad * l.Costo, 2, MidpointRounding.AwayFromZero))
                        Ventas.RegistrarMovimiento(cn, tx, codigo, "Compra", l.Cantidad, "Compra N° " & numero & If(String.IsNullOrWhiteSpace(factura), "", " (factura " & factura.Trim() & ")"))
                    Next
                    tx.Commit()
                    Return numero
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Function

    ''' <summary>
    ''' Costo promedio ponderado: lo que valía lo que había más lo que entra, entre todas las unidades.
    ''' Si no había existencias (o el stock estaba en negativo por un ajuste), vale el costo nuevo.
    ''' </summary>
    Public Function CostoPromedio(stock As Decimal, costo As Decimal, cantidad As Decimal, costoCompra As Decimal) As Decimal
        If stock <= 0 OrElse costo <= 0D Then Return Math.Round(costoCompra, 2, MidpointRounding.AwayFromZero)
        Return Math.Round((stock * costo + cantidad * costoCompra) / (stock + cantidad), 2, MidpointRounding.AwayFromZero)
    End Function

    ''' <summary>
    ''' Anula una compra mal registrada: saca del stock lo que había entrado (si todavía está). El
    ''' costo promedio no se recalcula hacia atrás; corríjalo en Productos → Más opciones si hace falta.
    ''' </summary>
    Public Sub Anular(numero As Integer, motivo As String)
        Seguridad.Exigir(Permiso.Compras, "anular compras")
        If String.IsNullOrWhiteSpace(motivo) Then Throw New ArgumentException("Escriba el motivo de la anulación.")
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    Dim c As DataTable = BD.ConsultarEn(cn, tx, "SELECT estado FROM compras WHERE id = @id FOR UPDATE", "@id", numero)
                    If c.Rows.Count = 0 Then Throw New InvalidOperationException("La compra no existe.")
                    If Convert.ToString(c.Rows(0)("estado")) = "Anulada" Then Throw New InvalidOperationException("La compra ya estaba anulada.")
                    Dim lineas As DataTable = BD.ConsultarEn(cn, tx,
                        "SELECT producto_codigo, descripcion, cantidad FROM detalle_compra WHERE compra_id = @id ORDER BY producto_codigo", "@id", numero)
                    For Each l As DataRow In lineas.Rows
                        Dim codigo As String = Convert.ToString(l("producto_codigo"))
                        Dim n As Decimal = Convert.ToDecimal(l("cantidad"))
                        If BD.EjecutarEn(cn, tx, "UPDATE productos SET stock = stock - @n WHERE codigo = @c AND stock >= @n", "@n", n, "@c", codigo) = 0 Then
                            Throw New InvalidOperationException("No se puede anular: de " & Convert.ToString(l("descripcion")) &
                                                                " ya no quedan las " & Cantidades.Texto(n) & " unidades que entraron (se vendieron o se ajustaron).")
                        End If
                        Ventas.RegistrarMovimiento(cn, tx, codigo, "Anulación compra", -n, "Compra N° " & numero)
                    Next
                    BD.EjecutarEn(cn, tx, "UPDATE compras SET estado = 'Anulada', anulada_por = @u, anulada_motivo = @m WHERE id = @id",
                                  "@u", Seguridad.UsuarioActual, "@m", Proveedores.Corto(motivo, 255), "@id", numero)
                    Seguridad.AnotarEn(cn, tx, "Compra anulada", "Compra N° " & numero & ": " & motivo.Trim(), "")
                    tx.Commit()
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Sub

    ''' <summary>Compras entre dos fechas (la más nueva primero).</summary>
    Public Function Lista(desde As Date, hasta As Date) As DataTable
        Return BD.Consultar(
            "SELECT c.id AS 'N°', c.fecha AS 'Fecha', p.nombre AS 'Proveedor', c.factura AS 'Factura', c.total AS 'Total', " &
            "IF(c.al_credito = 1, 'Crédito', 'Contado') AS 'Pago', " &
            "c.usuario AS 'Usuario', c.estado AS 'Estado' FROM compras c LEFT JOIN proveedores p ON p.id = c.proveedor_id " &
            "WHERE c.fecha >= @d AND c.fecha < @h ORDER BY c.id DESC", "@d", desde.Date, "@h", hasta.Date.AddDays(1))
    End Function

    ''' <summary>Libro de compras: cada compra recibida con su proveedor, RTN, factura y total.</summary>
    Public Function Libro(desde As Date, hasta As Date) As DataTable
        Return BD.Consultar(
            "SELECT c.fecha AS 'Fecha', c.id AS 'Compra', p.nombre AS 'Proveedor', p.rtn AS 'RTN', c.factura AS 'Factura', " &
            "c.total AS 'Total', IF(c.al_credito = 1, 'Crédito', 'Contado') AS 'Pago', c.estado AS 'Estado' FROM compras c LEFT JOIN proveedores p ON p.id = c.proveedor_id " &
            "WHERE c.fecha >= @d AND c.fecha < @h ORDER BY c.fecha, c.id", "@d", desde.Date, "@h", hasta.Date.AddDays(1))
    End Function

End Module

''' <summary>
''' Cuentas por pagar: lo que se le debe a cada proveedor por las compras al crédito (recibidas,
''' no anuladas) menos lo que se le ha pagado.
''' </summary>
Public Module CuentasPorPagar

    Private Const Comprado As String = "SELECT COALESCE(SUM(total), 0) FROM compras WHERE proveedor_id = @p AND al_credito = 1 AND estado <> 'Anulada'"
    Private Const Pagado As String = "SELECT COALESCE(SUM(monto), 0) FROM pagos_proveedor WHERE proveedor_id = @p"

    ''' <summary>Lo que se le debe al proveedor (negativo = saldo a favor de la tienda).</summary>
    Public Function Saldo(proveedorId As Integer) As Decimal
        Return Convert.ToDecimal(BD.Escalar("SELECT (" & Comprado & ") - (" & Pagado & ")", "@p", proveedorId))
    End Function

    ''' <summary>
    ''' Registra un pago al proveedor. En efectivo sale del cajón de la caja abierta (como una
    ''' salida); por transferencia o tarjeta, solo baja la deuda. No se paga más de lo que se debe.
    ''' Devuelve lo que se sigue debiendo.
    ''' </summary>
    Public Function Pagar(proveedorId As Integer, monto As Decimal, metodo As String, Optional referencia As String = "") As Decimal
        Seguridad.Exigir(Permiso.Compras, "pagar a proveedores")
        monto = Math.Round(monto, 2, MidpointRounding.AwayFromZero)
        If monto <= 0D Then Throw New ArgumentException("El pago debe ser mayor que cero.")
        Dim forma As String = Ventas.MetodosPago.FirstOrDefault(Function(m) String.Equals(m, metodo, StringComparison.OrdinalIgnoreCase))
        If forma Is Nothing Then Throw New ArgumentException("Forma de pago desconocida: " & metodo)
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    BD.ExigirVersionEn(cn, tx)
                    Dim p As DataTable = BD.ConsultarEn(cn, tx, "SELECT nombre FROM proveedores WHERE id = @p FOR UPDATE", "@p", proveedorId)
                    If p.Rows.Count = 0 Then Throw New InvalidOperationException("El proveedor no existe.")
                    Dim nombre As String = Convert.ToString(p.Rows(0)("nombre"))
                    Dim debe As Decimal = Convert.ToDecimal(BD.ConsultarEn(cn, tx, "SELECT (" & Comprado & ") - (" & Pagado & ") AS n", "@p", proveedorId).Rows(0)("n"))
                    If monto > debe Then Throw New InvalidOperationException("A " & nombre & " se le deben " & ImpresorTicket.Dinero(Math.Max(0D, debe)) & ": no se puede pagar más.")
                    Dim turno As Integer = 0
                    If forma = "Efectivo" Then
                        turno = Caja.TurnoAbiertoEn(cn, tx, False)
                        If turno = 0 Then Throw New InvalidOperationException("Para pagar en efectivo desde el cajón, abra la caja.")
                        BD.EjecutarEn(cn, tx,
                            "INSERT INTO movimientos_caja (turno_id, fecha, tipo, monto, concepto, usuario) VALUES (@t, NOW(), 'Salida', @m, @c, @u)",
                            "@t", turno, "@m", monto, "@c", Proveedores.Corto("Pago a " & nombre, 120), "@u", Seguridad.UsuarioActual)
                    End If
                    BD.EjecutarEn(cn, tx,
                        "INSERT INTO pagos_proveedor (proveedor_id, fecha, monto, metodo, referencia, usuario, turno_id) VALUES (@p, NOW(), @m, @f, @r, @u, @t)",
                        "@p", proveedorId, "@m", monto, "@f", forma, "@r", Proveedores.Corto(If(referencia, "").Trim(), 120), "@u", Seguridad.UsuarioActual,
                        "@t", If(turno > 0, CObj(turno), CObj(DBNull.Value)))
                    Seguridad.AnotarEn(cn, tx, "Pago a proveedor", nombre & ": " & ImpresorTicket.Dinero(monto) & " (" & forma.ToLowerInvariant() & ")", "")
                    tx.Commit()
                    Return debe - monto
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Function

    ''' <summary>Compras al crédito y pagos del proveedor, con lo que se debe después de cada uno.</summary>
    Public Function EstadoDeCuenta(proveedorId As Integer) As DataTable
        Dim t As DataTable = BD.Consultar(
            "SELECT fecha AS 'Fecha', CONCAT('Compra N° ', id, IF(factura = '', '', CONCAT(' (factura ', factura, ')'))) AS 'Movimiento', " &
            "total AS 'Cargo', CAST(NULL AS DECIMAL(12,2)) AS 'Pago', '' AS 'Forma' " &
            "FROM compras WHERE proveedor_id = @p AND al_credito = 1 AND estado <> 'Anulada' " &
            "UNION ALL SELECT fecha, IF(referencia = '', 'Pago', CONCAT('Pago: ', referencia)), NULL, monto, metodo " &
            "FROM pagos_proveedor WHERE proveedor_id = @p ORDER BY 1", "@p", proveedorId)
        t.Columns.Add("Saldo", GetType(Decimal))
        Dim saldo As Decimal = 0D
        For Each f As DataRow In t.Rows
            If Not f.IsNull("Cargo") Then saldo += Convert.ToDecimal(f("Cargo"))
            If Not f.IsNull("Pago") Then saldo -= Convert.ToDecimal(f("Pago"))
            f("Saldo") = saldo
        Next
        Return t
    End Function

    ''' <summary>Lo que se le debe a cada proveedor (solo los que tienen saldo).</summary>
    Public Function Resumen() As DataTable
        Dim t As DataTable = BD.Consultar(
            "SELECT p.id AS 'Id', p.nombre AS 'Proveedor', p.rtn AS 'RTN', " &
            "(SELECT COALESCE(SUM(c.total), 0) FROM compras c WHERE c.proveedor_id = p.id AND c.al_credito = 1 AND c.estado <> 'Anulada') AS 'Comprado al crédito', " &
            "(SELECT COALESCE(SUM(g.monto), 0) FROM pagos_proveedor g WHERE g.proveedor_id = p.id) AS 'Pagado' " &
            "FROM proveedores p ORDER BY p.nombre")
        t.Columns.Add("Saldo", GetType(Decimal))
        For i As Integer = t.Rows.Count - 1 To 0 Step -1
            Dim f As DataRow = t.Rows(i)
            Dim s As Decimal = Convert.ToDecimal(f("Comprado al crédito")) - Convert.ToDecimal(f("Pagado"))
            If s = 0D Then
                t.Rows.RemoveAt(i)
            Else
                f("Saldo") = s
            End If
        Next
        Return t
    End Function

End Module

''' <summary>Reportes de utilidad e inventario a costo (también en Excel).</summary>
Public Module Reportes

    ''' <summary>
    ''' Utilidad por producto entre dos fechas: lo vendido (sin impuesto, después del descuento y
    ''' sin lo devuelto) menos su costo. El costo es el que tenía el producto al venderse; las ventas
    ''' de antes de la versión 6 no lo tienen y se calculan con el costo actual.
    ''' </summary>
    Public Function Utilidad(desde As Date, hasta As Date) As DataTable
        Seguridad.Exigir(Permiso.Reportes, "ver la utilidad")
        Dim t As DataTable = BD.Consultar(
            "SELECT d.producto_codigo AS 'Código', MAX(d.descripcion) AS 'Producto', " &
            "SUM(d.cantidad - d.devuelto) AS 'Unidades', " &
            "ROUND(SUM((d.cantidad - d.devuelto) * d.precio * (1 - v.descuento_porc / 100)), 2) AS 'Ventas', " &
            "ROUND(SUM((d.cantidad - d.devuelto) * COALESCE(d.costo, p.costo, 0)), 2) AS 'Costo' " &
            "FROM detalle_venta d JOIN ventas v ON v.id = d.venta_id LEFT JOIN productos p ON p.codigo = d.producto_codigo " &
            "WHERE v.estado = 'Completada' AND v.fecha >= @d AND v.fecha < @h " &
            "GROUP BY d.producto_codigo HAVING SUM(d.cantidad - d.devuelto) > 0", "@d", desde.Date, "@h", hasta.Date.AddDays(1))
        t.Columns.Add("Utilidad", GetType(Decimal))
        t.Columns.Add("Margen %", GetType(Decimal))
        For Each f As DataRow In t.Rows
            Dim ventas As Decimal = Convert.ToDecimal(f("Ventas"))
            Dim ganancia As Decimal = ventas - Convert.ToDecimal(f("Costo"))
            f("Utilidad") = ganancia
            If ventas <> 0D Then f("Margen %") = Math.Round(ganancia * 100D / ventas, 1)
        Next
        Dim ordenada As DataView = t.DefaultView
        ordenada.Sort = "Utilidad DESC"
        Return ordenada.ToTable()
    End Function

    ''' <summary>Existencias valoradas al costo y al precio de venta.</summary>
    Public Function InventarioACosto() As DataTable
        Seguridad.Exigir(Permiso.Reportes, "ver el inventario a costo")
        Return BD.Consultar(
            "SELECT codigo AS 'Código', descripcion AS 'Producto', genero AS 'Categoría', stock AS 'Stock', costo AS 'Costo', " &
            "ROUND(stock * costo, 2) AS 'Valor a costo', precio AS 'Precio', ROUND(stock * precio, 2) AS 'Valor a precio' " &
            "FROM productos WHERE activo = 1 AND controla_stock = 1 AND stock > 0 ORDER BY descripcion")
    End Function

    ''' <summary>Productos con existencias que no se vendieron en los últimos días.</summary>
    Public Function SinMovimiento(dias As Integer) As DataTable
        Seguridad.Exigir(Permiso.Reportes, "ver los productos sin movimiento")
        Return BD.Consultar(
            "SELECT p.codigo AS 'Código', p.descripcion AS 'Producto', p.stock AS 'Stock', ROUND(p.stock * p.costo, 2) AS 'Valor a costo', " &
            "(SELECT MAX(v.fecha) FROM detalle_venta d JOIN ventas v ON v.id = d.venta_id WHERE d.producto_codigo = p.codigo AND v.estado = 'Completada') AS 'Última venta' " &
            "FROM productos p WHERE p.activo = 1 AND p.controla_stock = 1 AND p.stock > 0 AND NOT EXISTS (" &
            "  SELECT 1 FROM detalle_venta d JOIN ventas v ON v.id = d.venta_id " &
            "  WHERE d.producto_codigo = p.codigo AND v.estado = 'Completada' AND v.fecha >= @desde) " &
            "ORDER BY p.stock * p.costo DESC", "@desde", DateTime.Today.AddDays(-Math.Max(1, dias)))
    End Function

    ''' <summary>Ventas por cajero entre dos fechas (sin las anuladas).</summary>
    Public Function PorCajero(desde As Date, hasta As Date) As DataTable
        Seguridad.Exigir(Permiso.Reportes, "ver las ventas por cajero")
        Return BD.Consultar(
            "SELECT cajero AS 'Cajero', COUNT(*) AS 'Ventas', SUM(total) AS 'Total', ROUND(AVG(total), 2) AS 'Promedio', SUM(descuento) AS 'Descuentos' " &
            "FROM ventas WHERE estado = 'Completada' AND fecha >= @d AND fecha < @h GROUP BY cajero ORDER BY SUM(total) DESC",
            "@d", desde.Date, "@h", hasta.Date.AddDays(1))
    End Function

    ''' <summary>Libro de Excel con utilidad, inventario a costo, sin movimiento (90 días), cajeros, compras y cuentas por cobrar.</summary>
    Public Sub GuardarExcel(ruta As String, desde As Date, hasta As Date)
        Xlsx.Guardar(ruta, New List(Of KeyValuePair(Of String, DataTable)) From {
            New KeyValuePair(Of String, DataTable)("Utilidad", Utilidad(desde, hasta)),
            New KeyValuePair(Of String, DataTable)("Inventario a costo", InventarioACosto()),
            New KeyValuePair(Of String, DataTable)("Sin movimiento", SinMovimiento(90)),
            New KeyValuePair(Of String, DataTable)("Por cajero", PorCajero(desde, hasta)),
            New KeyValuePair(Of String, DataTable)("Libro de compras", Compras.Libro(desde, hasta)),
            New KeyValuePair(Of String, DataTable)("Cuentas por cobrar", Credito.Antiguedad()),
            New KeyValuePair(Of String, DataTable)("Cuentas por pagar", CuentasPorPagar.Resumen()),
            New KeyValuePair(Of String, DataTable)("Salidas de caja", SalidasDeCaja(desde, hasta)),
            New KeyValuePair(Of String, DataTable)("Auditoría", Auditoria(desde, hasta))})
    End Sub

    ''' <summary>Salidas de efectivo del cajón (gastos, retiros, pagos a proveedores, devoluciones de apartados).</summary>
    Public Function SalidasDeCaja(desde As Date, hasta As Date) As DataTable
        Seguridad.Exigir(Permiso.Reportes, "ver las salidas de caja")
        Return BD.Consultar(
            "SELECT fecha AS 'Fecha', turno_id AS 'Turno', monto AS 'Monto', concepto AS 'Concepto', usuario AS 'Usuario' " &
            "FROM movimientos_caja WHERE tipo = 'Salida' AND fecha >= @d AND fecha < @h ORDER BY fecha, id",
            "@d", desde.Date, "@h", hasta.Date.AddDays(1))
    End Function

    ''' <summary>Bitácora de auditoría (anulaciones, descuentos, cambios de precio, permisos...).</summary>
    Public Function Auditoria(desde As Date, hasta As Date) As DataTable
        Seguridad.Exigir(Permiso.Reportes, "ver la bitácora")
        Return BD.Consultar(
            "SELECT fecha AS 'Fecha', usuario AS 'Usuario', accion AS 'Acción', detalle AS 'Detalle', autorizado_por AS 'Autorizó', equipo AS 'Equipo' " &
            "FROM bitacora WHERE fecha >= @d AND fecha < @h ORDER BY fecha, id",
            "@d", desde.Date, "@h", hasta.Date.AddDays(1))
    End Function

End Module
