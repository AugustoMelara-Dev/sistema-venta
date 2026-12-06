Imports MySql.Data.MySqlClient

''' <summary>
''' Números de serie e IMEI de los productos marcados "lleva número de serie" (celulares,
''' electrodomésticos, herramientas). Cada unidad que entra (compra o entrada de mercadería) se
''' registra con su número; al venderla se anota en qué venta salió y hasta cuándo tiene
''' garantía; una anulación o devolución la regresa. Así se puede buscar un número y ver de
''' quién es, cuándo se vendió y si sigue en garantía.
''' </summary>
Public Module Series

    Public Const Disponible As String = "Disponible"
    Public Const Vendida As String = "Vendida"
    ''' <summary>Salió del inventario sin venderse (devuelta dañada o compra anulada).</summary>
    Public Const Baja As String = "Baja"

    ''' <summary>Separa los números escritos o escaneados (uno por renglón, o con comas o espacios).</summary>
    Public Function Separar(texto As String) As List(Of String)
        Return If(texto, "").Split(New Char() {ControlChars.Cr, ControlChars.Lf, ","c, ";"c, " "c, ControlChars.Tab}, StringSplitOptions.RemoveEmptyEntries).
            Select(Function(s) s.Trim()).Where(Function(s) s <> "").ToList()
    End Function

    Friend Function UsaSeriesEn(cn As MySqlConnection, tx As MySqlTransaction, codigo As String) As Boolean
        Dim t As DataTable = BD.ConsultarEn(cn, tx, "SELECT usa_series FROM productos WHERE codigo = @c", "@c", codigo)
        Return t.Rows.Count > 0 AndAlso Convert.ToBoolean(t.Rows(0)(0))
    End Function

    Public Function UsaSeries(codigo As String) As Boolean
        Dim v As Object = BD.Escalar("SELECT usa_series FROM productos WHERE codigo = @c", "@c", codigo)
        Return v IsNot Nothing AndAlso v IsNot DBNull.Value AndAlso Convert.ToBoolean(v)
    End Function

    ''' <summary>Revisa que vengan tantos números como unidades, sin repetir y no muy largos.</summary>
    Private Function Revisar(codigo As String, series As IList(Of String), cantidad As Decimal) As List(Of String)
        Dim lista As List(Of String) = If(series, New List(Of String)()).Select(Function(s) If(s, "").Trim()).Where(Function(s) s <> "").ToList()
        If cantidad <> Math.Truncate(cantidad) OrElse lista.Count <> CInt(cantidad) Then
            Throw New ArgumentException("El producto " & codigo & " lleva número de serie: escriba " & Cantidades.Texto(cantidad) &
                                        " número(s) de serie o IMEI, uno por unidad (hay " & lista.Count & ").")
        End If
        Dim repetida As String = lista.GroupBy(Function(s) s, StringComparer.OrdinalIgnoreCase).Where(Function(g) g.Count() > 1).Select(Function(g) g.Key).FirstOrDefault()
        If repetida IsNot Nothing Then Throw New ArgumentException("El número de serie " & repetida & " está dos veces.")
        Dim largo As String = lista.FirstOrDefault(Function(s) s.Length > 60)
        If largo IsNot Nothing Then Throw New ArgumentException("El número de serie " & largo & " es muy largo (máximo 60 caracteres).")
        Return lista
    End Function

    ''' <summary>Registra los números de las unidades que entran (no hace nada si el producto no lleva series).</summary>
    Friend Sub EntrarEn(cn As MySqlConnection, tx As MySqlTransaction, codigo As String, series As IList(Of String), cantidad As Decimal, referencia As String)
        If Not UsaSeriesEn(cn, tx, codigo) Then Return
        For Each s As String In Revisar(codigo, series, cantidad)
            Dim ya As DataTable = BD.ConsultarEn(cn, tx, "SELECT id, estado FROM series WHERE producto_codigo = @c AND serie = @s FOR UPDATE", "@c", codigo, "@s", s)
            If ya.Rows.Count > 0 Then
                If Convert.ToString(ya.Rows(0)("estado")) <> Baja Then Throw New InvalidOperationException("El número de serie " & s & " ya está registrado en este producto.")
                BD.EjecutarEn(cn, tx, "UPDATE series SET estado = @e, entrada = NOW(), referencia = @r, venta_id = NULL, vendida = NULL, garantia_hasta = NULL WHERE id = @id",
                              "@e", Disponible, "@r", Proveedores.Corto(referencia, 120), "@id", ya.Rows(0)("id"))
            Else
                BD.EjecutarEn(cn, tx, "INSERT INTO series (producto_codigo, serie, estado, entrada, referencia) VALUES (@c, @s, @e, NOW(), @r)",
                              "@c", codigo, "@s", s, "@e", Disponible, "@r", Proveedores.Corto(referencia, 120))
            End If
        Next
    End Sub

    ''' <summary>Las unidades de una entrada que se anula salen del registro (si todavía no se vendieron).</summary>
    Friend Sub AnularEntradaEn(cn As MySqlConnection, tx As MySqlTransaction, codigo As String, referencia As String)
        BD.EjecutarEn(cn, tx, "UPDATE series SET estado = @b WHERE producto_codigo = @c AND referencia = @r AND estado = @d",
                      "@b", Baja, "@c", codigo, "@r", Proveedores.Corto(referencia, 120), "@d", Disponible)
    End Sub

    ''' <summary>Anota las unidades vendidas: en qué venta salieron y hasta cuándo tienen garantía.</summary>
    Friend Sub VenderEn(cn As MySqlConnection, tx As MySqlTransaction, ventaId As Integer, codigo As String, series As IList(Of String), cantidad As Decimal, fecha As DateTime)
        Dim p As DataTable = BD.ConsultarEn(cn, tx, "SELECT usa_series, garantia_meses, descripcion FROM productos WHERE codigo = @c", "@c", codigo)
        If p.Rows.Count = 0 OrElse Not Convert.ToBoolean(p.Rows(0)("usa_series")) Then Return
        Dim meses As Integer = Convert.ToInt32(p.Rows(0)("garantia_meses"))
        For Each s As String In Revisar(Convert.ToString(p.Rows(0)("descripcion")), series, cantidad)
            Dim n As Integer = BD.EjecutarEn(cn, tx,
                "UPDATE series SET estado = @v, venta_id = @id, vendida = @f, garantia_hasta = IF(@m > 0, DATE_ADD(DATE(@f), INTERVAL @m MONTH), NULL) " &
                "WHERE producto_codigo = @c AND serie = @s AND estado = @d",
                "@v", Vendida, "@id", ventaId, "@f", fecha, "@m", meses, "@c", codigo, "@s", s, "@d", Disponible)
            If n = 0 Then
                Throw New InvalidOperationException("El número de serie " & s & " de """ & Convert.ToString(p.Rows(0)("descripcion")) &
                                                    """ no está disponible (no se registró al entrar o ya se vendió).")
            End If
        Next
    End Sub

    ''' <summary>Al anular una venta, sus unidades vuelven a estar disponibles.</summary>
    Friend Sub AnularVentaEn(cn As MySqlConnection, tx As MySqlTransaction, ventaId As Integer)
        BD.EjecutarEn(cn, tx, "UPDATE series SET estado = @d, venta_id = NULL, vendida = NULL, garantia_hasta = NULL WHERE venta_id = @v AND estado = @s",
                      "@d", Disponible, "@v", ventaId, "@s", Vendida)
    End Sub

    ''' <summary>
    ''' Unidades devueltas: vuelven a estar disponibles (o de baja si vienen dañadas). Si no se
    ''' dice cuáles y se devuelve todo lo que queda de ese producto en la venta, son esas.
    ''' </summary>
    Friend Sub DevolverEn(cn As MySqlConnection, tx As MySqlTransaction, ventaId As Integer, codigo As String, series As IList(Of String),
                          cantidad As Decimal, alStock As Boolean)
        If Not UsaSeriesEn(cn, tx, codigo) Then Return
        Dim vendidas As List(Of String) = BD.ConsultarEn(cn, tx, "SELECT serie FROM series WHERE venta_id = @v AND producto_codigo = @c AND estado = @s FOR UPDATE",
                                                         "@v", ventaId, "@c", codigo, "@s", Vendida).Rows.Cast(Of DataRow)().Select(Function(f) Convert.ToString(f(0))).ToList()
        Dim lista As List(Of String)
        If (series Is Nothing OrElse series.Count = 0) AndAlso vendidas.Count = CInt(cantidad) Then
            lista = vendidas
        Else
            lista = Revisar(codigo, series, cantidad)
        End If
        For Each s As String In lista
            If Not vendidas.Contains(s, StringComparer.OrdinalIgnoreCase) Then
                Throw New InvalidOperationException("El número de serie " & s & " no salió en esta venta.")
            End If
            BD.EjecutarEn(cn, tx, "UPDATE series SET estado = @e, venta_id = NULL, vendida = NULL, garantia_hasta = NULL WHERE venta_id = @v AND producto_codigo = @c AND serie = @s",
                          "@e", If(alStock, Disponible, Baja), "@v", ventaId, "@c", codigo, "@s", s)
        Next
    End Sub

    ''' <summary>Números disponibles de un producto (para elegir al vender).</summary>
    Public Function Disponibles(codigo As String) As List(Of String)
        Return BD.Consultar("SELECT serie FROM series WHERE producto_codigo = @c AND estado = @d ORDER BY entrada, id", "@c", codigo, "@d", Disponible).
            Rows.Cast(Of DataRow)().Select(Function(f) Convert.ToString(f(0))).ToList()
    End Function

    ''' <summary>Números que salieron en una venta, por producto (para el ticket y las devoluciones).</summary>
    Public Function DeVenta(ventaId As Integer) As Dictionary(Of String, List(Of String))
        Dim r As New Dictionary(Of String, List(Of String))(StringComparer.OrdinalIgnoreCase)
        For Each f As DataRow In BD.Consultar("SELECT producto_codigo, serie FROM series WHERE venta_id = @v ORDER BY id", "@v", ventaId).Rows
            Dim c As String = Convert.ToString(f(0))
            If Not r.ContainsKey(c) Then r(c) = New List(Of String)()
            r(c).Add(Convert.ToString(f(1)))
        Next
        Return r
    End Function

    ''' <summary>Busca un número de serie o IMEI (o parte): producto, estado, venta, cliente y garantía.</summary>
    Public Function Buscar(texto As String) As DataTable
        Return BD.Consultar(
            "SELECT s.serie AS 'Serie / IMEI', p.descripcion AS 'Producto', s.estado AS 'Estado', s.vendida AS 'Vendida', " &
            "LPAD(s.venta_id, 6, '0') AS 'Ticket', v.cliente_nombre AS 'Cliente', s.garantia_hasta AS 'Garantía hasta', " &
            "CASE WHEN s.estado <> 'Vendida' THEN '' WHEN s.garantia_hasta IS NULL THEN 'Sin garantía' WHEN s.garantia_hasta >= CURDATE() THEN 'En garantía' ELSE 'Vencida' END AS 'Garantía', " &
            "s.entrada AS 'Entró', s.referencia AS 'Referencia' " &
            "FROM series s JOIN productos p ON p.codigo = s.producto_codigo LEFT JOIN ventas v ON v.id = s.venta_id " &
            "WHERE s.serie LIKE @b ORDER BY s.serie LIMIT 200", "@b", Ui.PatronBuscar(texto))
    End Function

End Module
