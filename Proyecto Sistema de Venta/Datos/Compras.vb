Imports MySql.Data.MySqlClient

''' <summary>Un producto comprado: cuántas unidades y a qué costo cada una (sin ISV).</summary>
Public Class LineaCompra
    Public Codigo As String = ""
    Public Cantidad As Integer
    Public Costo As Decimal

    Public Sub New()
    End Sub

    Public Sub New(codigo As String, cantidad As Integer, costo As Decimal)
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
    Public Function Registrar(proveedorId As Integer, factura As String, lineas As IList(Of LineaCompra), Optional nota As String = "") As Integer
        Seguridad.Exigir(Permiso.Compras, "registrar compras")
        If lineas Is Nothing OrElse lineas.Count = 0 Then Throw New ArgumentException("La compra no tiene productos.")
        Dim codigos As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For Each l As LineaCompra In lineas
            If l Is Nothing OrElse String.IsNullOrWhiteSpace(l.Codigo) Then Throw New ArgumentException("Hay un producto sin código en la compra.")
            If l.Cantidad <= 0 Then Throw New ArgumentException("La cantidad de " & l.Codigo & " debe ser mayor que cero.")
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
                        "INSERT INTO compras (fecha, proveedor_id, factura, usuario, total, nota) VALUES (NOW(), @p, @f, @u, @t, @n)", cn, tx)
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
                        Dim stock As Integer = Convert.ToInt32(p.Rows(0)("stock"))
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
    Public Function CostoPromedio(stock As Integer, costo As Decimal, cantidad As Integer, costoCompra As Decimal) As Decimal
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
                        Dim n As Integer = Convert.ToInt32(l("cantidad"))
                        If BD.EjecutarEn(cn, tx, "UPDATE productos SET stock = stock - @n WHERE codigo = @c AND stock >= @n", "@n", n, "@c", codigo) = 0 Then
                            Throw New InvalidOperationException("No se puede anular: de " & Convert.ToString(l("descripcion")) &
                                                                " ya no quedan las " & n & " unidades que entraron (se vendieron o se ajustaron).")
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
            "c.usuario AS 'Usuario', c.estado AS 'Estado' FROM compras c LEFT JOIN proveedores p ON p.id = c.proveedor_id " &
            "WHERE c.fecha >= @d AND c.fecha < @h ORDER BY c.id DESC", "@d", desde.Date, "@h", hasta.Date.AddDays(1))
    End Function

    ''' <summary>Libro de compras: cada compra recibida con su proveedor, RTN, factura y total.</summary>
    Public Function Libro(desde As Date, hasta As Date) As DataTable
        Return BD.Consultar(
            "SELECT c.fecha AS 'Fecha', c.id AS 'Compra', p.nombre AS 'Proveedor', p.rtn AS 'RTN', c.factura AS 'Factura', " &
            "c.total AS 'Total', c.estado AS 'Estado' FROM compras c LEFT JOIN proveedores p ON p.id = c.proveedor_id " &
            "WHERE c.fecha >= @d AND c.fecha < @h ORDER BY c.fecha, c.id", "@d", desde.Date, "@h", hasta.Date.AddDays(1))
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
            New KeyValuePair(Of String, DataTable)("Cuentas por cobrar", Credito.Antiguedad())})
    End Sub

End Module
