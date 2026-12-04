Imports MySql.Data.MySqlClient

''' <summary>
''' Combos: un producto sin stock propio (por ejemplo "Combo escolar") que al venderse descuenta
''' los productos que lleva. Lo que se descontó en cada venta queda anotado
''' (componentes_vendidos), así una anulación o una devolución regresa exactamente eso aunque
''' después se cambie el combo.
''' </summary>
Public Module Combos

    ''' <summary>Productos que lleva un combo, con su cantidad por combo (vacía si no es combo).</summary>
    Public Function Componentes(codigo As String) As List(Of KeyValuePair(Of String, Decimal))
        Dim lista As New List(Of KeyValuePair(Of String, Decimal))()
        For Each f As DataRow In BD.Consultar(
                "SELECT componente_codigo, cantidad FROM componentes_producto WHERE producto_codigo = @c ORDER BY componente_codigo", "@c", codigo).Rows
            lista.Add(New KeyValuePair(Of String, Decimal)(Convert.ToString(f(0)), Convert.ToDecimal(f(1))))
        Next
        Return lista
    End Function

    Friend Function EsComboEn(cn As MySqlConnection, tx As MySqlTransaction, codigo As String) As Boolean
        Return BD.ConsultarEn(cn, tx, "SELECT 1 FROM componentes_producto WHERE producto_codigo = @c LIMIT 1", "@c", codigo).Rows.Count > 0
    End Function

    ''' <summary>
    ''' Revisa y guarda los productos de un combo dentro de la transacción de Más opciones. Cada uno
    ''' tiene que existir, llevar stock (no ser otro combo ni un servicio) y no ser el mismo combo.
    ''' </summary>
    Friend Sub GuardarEn(cn As MySqlConnection, tx As MySqlTransaction, codigo As String, componentes As IList(Of KeyValuePair(Of String, Decimal)))
        BD.EjecutarEn(cn, tx, "DELETE FROM componentes_producto WHERE producto_codigo = @c", "@c", codigo)
        If componentes Is Nothing Then Return
        Dim vistos As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For Each c In componentes
            Dim comp As String = If(c.Key, "").Trim()
            If comp = "" Then Continue For
            If String.Equals(comp, codigo, StringComparison.OrdinalIgnoreCase) Then Throw New ArgumentException("Un combo no puede llevarse a sí mismo.")
            If Not vistos.Add(comp) Then Throw New ArgumentException(comp & " está dos veces en el combo.")
            If c.Value <= 0D OrElse Not Cantidades.Valida(c.Value) Then Throw New ArgumentException("La cantidad de " & comp & " en el combo debe ser mayor que cero (hasta 3 decimales).")
            Dim p As DataTable = BD.ConsultarEn(cn, tx, "SELECT codigo, descripcion, controla_stock, activo, fraccionable FROM productos WHERE codigo = @c", "@c", comp)
            If p.Rows.Count = 0 OrElse Not Convert.ToBoolean(p.Rows(0)("activo")) Then Throw New ArgumentException("El producto " & comp & " del combo no existe.")
            If Not Convert.ToBoolean(p.Rows(0)("controla_stock")) Then
                Throw New ArgumentException(Convert.ToString(p.Rows(0)("descripcion")) & " no lleva stock (es un servicio u otro combo): no puede ir dentro de un combo.")
            End If
            If Not Cantidades.EsEntera(c.Value) AndAlso Not Convert.ToBoolean(p.Rows(0)("fraccionable")) Then
                Throw New ArgumentException(Convert.ToString(p.Rows(0)("descripcion")) & " se maneja por unidades enteras.")
            End If
            BD.EjecutarEn(cn, tx, "INSERT INTO componentes_producto (producto_codigo, componente_codigo, cantidad) VALUES (@p, @c, @n)",
                          "@p", codigo, "@c", Convert.ToString(p.Rows(0)("codigo")), "@n", c.Value)
        Next
    End Sub

    ''' <summary>Descuenta los productos de un combo vendido y los anota con la venta.</summary>
    Friend Sub VenderEn(cn As MySqlConnection, tx As MySqlTransaction, ventaId As Integer, combo As String, descripcion As String, cantidad As Decimal)
        Dim partes As DataTable = BD.ConsultarEn(cn, tx,
            "SELECT c.componente_codigo, c.cantidad, p.descripcion FROM componentes_producto c JOIN productos p ON p.codigo = c.componente_codigo " &
            "WHERE c.producto_codigo = @c ORDER BY c.componente_codigo", "@c", combo)
        For Each f As DataRow In partes.Rows
            Dim comp As String = Convert.ToString(f("componente_codigo"))
            Dim n As Decimal = Math.Round(Convert.ToDecimal(f("cantidad")) * cantidad, Cantidades.Decimales, MidpointRounding.AwayFromZero)
            If BD.EjecutarEn(cn, tx, "UPDATE productos SET stock = stock - @n WHERE codigo = @c AND stock >= @n AND controla_stock = 1",
                             "@n", n, "@c", comp) = 0 Then
                Throw New InvalidOperationException("No se puede vender """ & descripcion & """: no hay suficiente " & Convert.ToString(f("descripcion")) & ".")
            End If
            Ventas.RegistrarMovimiento(cn, tx, comp, "Venta", -n, "Ticket " & ventaId.ToString("000000") & " (combo " & combo & ")")
            BD.EjecutarEn(cn, tx, "INSERT INTO componentes_vendidos (venta_id, producto_codigo, componente_codigo, cantidad) VALUES (@v, @p, @c, @n)",
                          "@v", ventaId, "@p", combo, "@c", comp, "@n", n)
            Lotes.CuadrarEn(cn, tx, comp)
        Next
    End Sub

    ''' <summary>
    ''' Regresa al stock lo que salió por los combos de una venta: todo (anulación, parte = Nothing)
    ''' o la parte devuelta de un combo (devueltos de vendidos).
    ''' </summary>
    Friend Sub DevolverEn(cn As MySqlConnection, tx As MySqlTransaction, ventaId As Integer, tipo As String, referencia As String,
                          Optional combo As String = Nothing, Optional devueltos As Decimal = 0D, Optional vendidos As Decimal = 0D)
        Dim filas As DataTable = BD.ConsultarEn(cn, tx,
            "SELECT id, producto_codigo, componente_codigo, cantidad, devuelto FROM componentes_vendidos WHERE venta_id = @v ORDER BY componente_codigo FOR UPDATE",
            "@v", ventaId)
        For Each f As DataRow In filas.Rows
            If combo IsNot Nothing AndAlso Not String.Equals(Convert.ToString(f("producto_codigo")), combo, StringComparison.OrdinalIgnoreCase) Then Continue For
            Dim pendiente As Decimal = Convert.ToDecimal(f("cantidad")) - Convert.ToDecimal(f("devuelto"))
            Dim n As Decimal = pendiente
            If combo IsNot Nothing AndAlso vendidos > 0D Then
                n = Math.Min(pendiente, Math.Round(Convert.ToDecimal(f("cantidad")) * devueltos / vendidos, Cantidades.Decimales, MidpointRounding.AwayFromZero))
            End If
            If n <= 0D Then Continue For
            Dim comp As String = Convert.ToString(f("componente_codigo"))
            If BD.EjecutarEn(cn, tx, "UPDATE productos SET stock = stock + @n WHERE codigo = @c AND controla_stock = 1", "@n", n, "@c", comp) > 0 Then
                Ventas.RegistrarMovimiento(cn, tx, comp, tipo, n, referencia & " (combo " & Convert.ToString(f("producto_codigo")) & ")")
                Lotes.CuadrarEn(cn, tx, comp)
            End If
            BD.EjecutarEn(cn, tx, "UPDATE componentes_vendidos SET devuelto = devuelto + @n WHERE id = @id", "@n", n, "@id", f("id"))
        Next
    End Sub

End Module

''' <summary>
''' Lotes con vencimiento, para los productos marcados "lleva lotes". Cada entrada (compra o
''' entrada de mercadería) crea un lote con su número y su fecha de vencimiento. Lo que sale
''' (ventas, ajustes, mermas) se descuenta primero del lote que vence antes; lo que vuelve
''' (anulaciones, devoluciones, ajustes hacia arriba) queda como "sin lote". Así la suma de los
''' lotes siempre es igual al stock.
''' </summary>
Public Module Lotes

    ''' <summary>Días antes del vencimiento en que un lote aparece como "por vencer".</summary>
    Public Const DiasAviso As Integer = 30

    ''' <summary>
    ''' Deja la suma de los lotes del producto igual a su stock: si sobra, descuenta del lote que
    ''' vence antes; si falta, crea un lote con lo que entró (con el número y el vencimiento dados,
    ''' o "sin lote"). No hace nada con los productos que no llevan lotes.
    ''' </summary>
    Friend Sub CuadrarEn(cn As MySqlConnection, tx As MySqlTransaction, codigo As String,
                         Optional lote As String = "", Optional vence As Date? = Nothing, Optional referencia As String = "")
        Dim p As DataTable = BD.ConsultarEn(cn, tx, "SELECT stock, usa_lotes FROM productos WHERE codigo = @c", "@c", codigo)
        If p.Rows.Count = 0 OrElse Not Convert.ToBoolean(p.Rows(0)("usa_lotes")) Then Return
        Dim stock As Decimal = Math.Max(0D, Convert.ToDecimal(p.Rows(0)("stock")))
        Dim lotes As DataTable = BD.ConsultarEn(cn, tx,
            "SELECT id, cantidad FROM lotes WHERE producto_codigo = @c AND cantidad > 0 ORDER BY vence IS NULL, vence, id FOR UPDATE", "@c", codigo)
        Dim suma As Decimal = lotes.Rows.Cast(Of DataRow)().Sum(Function(f) Convert.ToDecimal(f("cantidad")))
        If suma < stock Then
            Dim n As Decimal = stock - suma
            BD.EjecutarEn(cn, tx,
                "INSERT INTO lotes (producto_codigo, lote, vence, cantidad, inicial, fecha, referencia) VALUES (@c, @l, @v, @n, @n, NOW(), @r)",
                "@c", codigo, "@l", Proveedores.Corto(If(lote, "").Trim(), 40), "@v", If(vence.HasValue, CObj(vence.Value.Date), DBNull.Value),
                "@n", n, "@r", Proveedores.Corto(referencia, 120))
        ElseIf suma > stock Then
            Dim sobra As Decimal = suma - stock
            For Each f As DataRow In lotes.Rows
                If sobra <= 0D Then Exit For
                Dim quita As Decimal = Math.Min(sobra, Convert.ToDecimal(f("cantidad")))
                BD.EjecutarEn(cn, tx, "UPDATE lotes SET cantidad = cantidad - @n WHERE id = @id", "@n", quita, "@id", f("id"))
                sobra -= quita
            Next
        End If
    End Sub

    ''' <summary>Lotes con existencias de un producto, el que vence antes primero.</summary>
    Public Function DeProducto(codigo As String) As DataTable
        Return BD.Consultar(
            "SELECT IF(lote = '', '(sin lote)', lote) AS 'Lote', vence AS 'Vence', cantidad AS 'Cantidad', fecha AS 'Entró', referencia AS 'Referencia' " &
            "FROM lotes WHERE producto_codigo = @c AND cantidad > 0 ORDER BY vence IS NULL, vence, id", "@c", codigo)
    End Function

    ''' <summary>Lotes con existencias vencidos o que vencen en los próximos días.</summary>
    Public Function PorVencer(Optional dias As Integer = DiasAviso) As DataTable
        Return BD.Consultar(
            "SELECT l.vence AS 'Vence', p.codigo AS 'Código', p.descripcion AS 'Producto', IF(l.lote = '', '(sin lote)', l.lote) AS 'Lote', " &
            "l.cantidad AS 'Cantidad', IF(l.vence < CURDATE(), 'Vencido', 'Por vencer') AS 'Estado' " &
            "FROM lotes l JOIN productos p ON p.codigo = l.producto_codigo " &
            "WHERE l.cantidad > 0 AND l.vence IS NOT NULL AND l.vence <= @h AND p.activo = 1 AND p.usa_lotes = 1 ORDER BY l.vence, p.descripcion",
            "@h", Date.Today.AddDays(dias))
    End Function

End Module
