Imports MySql.Data.MySqlClient

''' <summary>Guarda, recupera y anula ventas completas (encabezado + detalle).</summary>
Public Module Ventas

    Public ReadOnly MetodosPago As String() = {"Efectivo", "Tarjeta", "Transferencia"}

    ''' <summary>Número que tendrá la próxima factura.</summary>
    Public Function SiguienteNumero() As Integer
        Return Convert.ToInt32(BD.Escalar("SELECT IFNULL(MAX(id), 0) + 1 FROM ventas"))
    End Function

    ''' <summary>Stock actual del producto dentro de la transacción (para el kardex).</summary>
    Private Function StockEn(cn As MySqlConnection, tx As MySqlTransaction, codigo As String) As Integer
        Using cmd As New MySqlCommand("SELECT stock FROM productos WHERE codigo = @c", cn, tx)
            cmd.Parameters.AddWithValue("@c", codigo)
            Dim r As Object = cmd.ExecuteScalar()
            If r Is Nothing OrElse r Is DBNull.Value Then Return 0
            Return Convert.ToInt32(r)
        End Using
    End Function

    ''' <summary>Anota un movimiento de inventario dentro de una transacción abierta.</summary>
    Friend Sub RegistrarMovimiento(cn As MySqlConnection, tx As MySqlTransaction, codigo As String, tipo As String,
                                   cantidad As Integer, referencia As String)
        BD.EjecutarEn(cn, tx,
            "INSERT INTO movimientos_inventario (fecha, producto_codigo, tipo, cantidad, stock_resultante, referencia, usuario) " &
            "VALUES (NOW(), @c, @t, @n, @s, @r, @u)",
            "@c", codigo, "@t", tipo, "@n", cantidad, "@s", StockEn(cn, tx, codigo), "@r", referencia, "@u", Seguridad.UsuarioActual)
    End Sub

    ''' <summary>
    ''' Guarda la venta y descuenta el stock en una sola transacción: si algo falla
    ''' (por ejemplo, ya no hay stock) no se guarda nada. Devuelve el número de factura.
    ''' </summary>
    Public Function Guardar(t As DatosTicket, clienteCodigo As String) As Integer
        Dim turno As Integer = Caja.TurnoAbiertoId()
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    For Each l As LineaVenta In t.Lineas
                        Dim filas As Integer = BD.EjecutarEn(cn, tx,
                            "UPDATE productos SET stock = stock - @n WHERE codigo = @c AND stock >= @n",
                            "@n", l.Cantidad, "@c", l.Codigo)
                        If filas = 0 Then
                            Throw New InvalidOperationException("Ya no hay suficiente stock de """ & l.Descripcion & """.")
                        End If
                    Next

                    Dim numero As Integer
                    Using cmd As New MySqlCommand(
                        "INSERT INTO ventas (fecha, cliente_codigo, cliente_nombre, cliente_ruc, cajero, subtotal, descuento, impuesto, impuesto_porc, total, recibido, cambio, metodo_pago, estado, turno_id) " &
                        "VALUES (@fecha, @ccod, @cnom, @cruc, @cajero, @sub, @desc, @imp, @porc, @total, @rec, @cambio, @metodo, 'Completada', @turno)", cn, tx)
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
                        cmd.ExecuteNonQuery()
                        numero = CInt(cmd.LastInsertedId)
                    End Using

                    For Each l As LineaVenta In t.Lineas
                        BD.EjecutarEn(cn, tx,
                            "INSERT INTO detalle_venta (venta_id, producto_codigo, descripcion, cantidad, precio, importe) VALUES (@v, @c, @d, @n, @p, @i)",
                            "@v", numero, "@c", l.Codigo, "@d", l.Descripcion, "@n", l.Cantidad, "@p", l.Precio, "@i", l.Importe)
                        RegistrarMovimiento(cn, tx, l.Codigo, "Venta", -l.Cantidad, "Factura " & numero.ToString("000000"))
                    Next

                    tx.Commit()
                    t.Numero = numero
                    t.Estado = "Completada"
                    Return numero
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Function

    ''' <summary>
    ''' Anula una venta: devuelve los productos al stock y la marca como anulada.
    ''' La venta no se borra, así queda en el historial.
    ''' </summary>
    Public Sub Anular(numero As Integer, motivo As String)
        Seguridad.ExigirAdministrador("anular ventas")
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    Dim filas As Integer = BD.EjecutarEn(cn, tx,
                        "UPDATE ventas SET estado = 'Anulada', anulada_por = @u, anulada_fecha = NOW(), anulada_motivo = @m " &
                        "WHERE id = @id AND estado <> 'Anulada'",
                        "@u", Seguridad.UsuarioActual, "@m", If(motivo, ""), "@id", numero)
                    If filas = 0 Then Throw New InvalidOperationException("La venta no existe o ya estaba anulada.")

                    Dim lineas As New List(Of KeyValuePair(Of String, Integer))()
                    Using cmd As New MySqlCommand("SELECT producto_codigo, cantidad FROM detalle_venta WHERE venta_id = @id", cn, tx)
                        cmd.Parameters.AddWithValue("@id", numero)
                        Using r As MySqlDataReader = cmd.ExecuteReader()
                            While r.Read()
                                lineas.Add(New KeyValuePair(Of String, Integer)(r.GetString(0), r.GetInt32(1)))
                            End While
                        End Using
                    End Using

                    For Each l In lineas
                        ' Si el producto ya fue eliminado del catálogo no hay stock que devolver.
                        If BD.EjecutarEn(cn, tx, "UPDATE productos SET stock = stock + @n WHERE codigo = @c", "@n", l.Value, "@c", l.Key) > 0 Then
                            RegistrarMovimiento(cn, tx, l.Key, "Anulación", l.Value, "Factura " & numero.ToString("000000"))
                        End If
                    Next
                    tx.Commit()
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Sub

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

        For Each d As DataRow In BD.Consultar("SELECT * FROM detalle_venta WHERE venta_id = @id ORDER BY id", "@id", numero).Rows
            Dim l As New LineaVenta()
            l.Codigo = Convert.ToString(d("producto_codigo"))
            l.Descripcion = Convert.ToString(d("descripcion"))
            l.Cantidad = Convert.ToInt32(d("cantidad"))
            l.Precio = Convert.ToDecimal(d("precio"))
            t.Lineas.Add(l)
        Next
        Return t
    End Function

    ''' <summary>Número de la última venta guardada (0 si no hay ninguna).</summary>
    Public Function UltimoNumero() As Integer
        Return Convert.ToInt32(BD.Escalar("SELECT IFNULL(MAX(id), 0) FROM ventas WHERE estado <> 'Anulada'"))
    End Function

End Module
