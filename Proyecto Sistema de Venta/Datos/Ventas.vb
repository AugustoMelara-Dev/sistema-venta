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
    ''' Si el ticket trae un Uid que ya se guardó (doble clic, o reintento después de perder
    ''' la conexión justo al cobrar), no guarda otra venta: devuelve la que ya existía y
    ''' marca YaExistia.
    ''' </summary>
    Public Function Guardar(t As DatosTicket, clienteCodigo As String) As Integer
        If t.Uid <> "" Then
            Dim previa As Integer = NumeroPorUid(t.Uid)
            If previa > 0 Then Return MarcarExistente(t, previa)
        End If
        Dim intento As Integer = 0
        Do
            intento += 1
            Try
                Return GuardarNueva(t, clienteCodigo)
            Catch ex As MySqlException When ex.Number = 1062 AndAlso t.Uid <> ""
                ' Otra caja (o un reintento) guardó este mismo cobro mientras tanto.
                Dim previa As Integer = NumeroPorUid(t.Uid)
                If previa > 0 Then Return MarcarExistente(t, previa)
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

    Private Function NumeroPorUid(uid As String) As Integer
        Dim r As Object = BD.Escalar("SELECT id FROM ventas WHERE uid = @u", "@u", uid)
        If r Is Nothing Then Return 0
        Return Convert.ToInt32(r)
    End Function

    Private Function MarcarExistente(t As DatosTicket, numero As Integer) As Integer
        t.Numero = numero
        t.YaExistia = True
        t.Estado = Convert.ToString(BD.Escalar("SELECT estado FROM ventas WHERE id = @id", "@id", numero))
        t.Fecha = Convert.ToDateTime(BD.Escalar("SELECT fecha FROM ventas WHERE id = @id", "@id", numero))
        t.Fiscal = Fiscal.Cargar(numero)
        Return numero
    End Function

    Private Function GuardarNueva(t As DatosTicket, clienteCodigo As String) As Integer
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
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
                    ' productos no se traban esperando una a la otra.
                    For Each l As LineaVenta In t.Lineas.OrderBy(Function(x) x.Codigo, StringComparer.Ordinal)
                        Dim filas As Integer = BD.EjecutarEn(cn, tx,
                            "UPDATE productos SET stock = stock - @n WHERE codigo = @c AND stock >= @n AND activo = 1",
                            "@n", l.Cantidad, "@c", l.Codigo)
                        If filas = 0 Then
                            Throw New InvalidOperationException("No se puede vender """ & l.Descripcion & """: ya no hay suficiente stock o se dio de baja.")
                        End If
                    Next

                    Dim numero As Integer
                    Using cmd As New MySqlCommand(
                        "INSERT INTO ventas (fecha, cliente_codigo, cliente_nombre, cliente_ruc, cajero, subtotal, descuento, impuesto, impuesto_porc, total, recibido, cambio, metodo_pago, estado, turno_id, uid, " &
                        "  impuesto_especial_porc, base_general, base_especial, base_exenta, isv_general, isv_especial) " &
                        "VALUES (@fecha, @ccod, @cnom, @cruc, @cajero, @sub, @desc, @imp, @porc, @total, @rec, @cambio, @metodo, 'Completada', @turno, @uid, " &
                        "  @porce, @bg, @be, @bx, @ig, @ie)", cn, tx)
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

                    For Each l As LineaVenta In t.Lineas
                        BD.EjecutarEn(cn, tx,
                            "INSERT INTO detalle_venta (venta_id, producto_codigo, descripcion, cantidad, precio, importe, impuesto) VALUES (@v, @c, @d, @n, @p, @i, @imp)",
                            "@v", numero, "@c", l.Codigo, "@d", l.Descripcion, "@n", l.Cantidad, "@p", l.Precio, "@i", l.Importe, "@imp", Impuestos.Normalizar(l.Impuesto))
                        RegistrarMovimiento(cn, tx, l.Codigo, "Venta", -l.Cantidad, "Ticket " & numero.ToString("000000"))
                    Next

                    ' Con facturación fiscal, la factura (número con CAI) se emite en esta misma
                    ' transacción: si la venta no se guarda, el número tampoco se gasta.
                    Dim documento As DocumentoFiscal = Fiscal.EmitirEn(cn, tx, numero, t)

                    tx.Commit()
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
    ''' Anula una venta: devuelve los productos al stock y la marca como anulada.
    ''' La venta no se borra, así queda en el historial.
    ''' Si era en efectivo y su turno ya se cerró, el dinero devuelto sale del turno abierto
    ''' (una salida "Devolución ticket …") y el corte del turno original no cambia.
    ''' </summary>
    Public Sub Anular(numero As Integer, motivo As String)
        Seguridad.ExigirAdministrador("anular ventas")
        If String.IsNullOrWhiteSpace(motivo) Then Throw New ArgumentException("Escriba el motivo de la anulación.")
        motivo = motivo.Trim()
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    ' Turno abierto bloqueado (compartido), igual que al vender: el cierre espera.
                    Dim turnoAbierto As Integer = Caja.TurnoAbiertoEn(cn, tx, False)
                    Dim turnoVenta As Integer = 0
                    Dim metodo As String = ""
                    Dim total As Decimal = 0D
                    Using cmd As New MySqlCommand("SELECT IFNULL(turno_id, 0), metodo_pago, total, estado FROM ventas WHERE id = @id FOR UPDATE", cn, tx)
                        cmd.Parameters.AddWithValue("@id", numero)
                        Using r As MySqlDataReader = cmd.ExecuteReader()
                            If Not r.Read() OrElse String.Equals(r.GetString(3), "Anulada", StringComparison.OrdinalIgnoreCase) Then
                                Throw New InvalidOperationException("La venta no existe o ya estaba anulada.")
                            End If
                            turnoVenta = Convert.ToInt32(r.GetValue(0))
                            metodo = r.GetString(1)
                            total = r.GetDecimal(2)
                        End Using
                    End Using

                    Dim devolverDeOtroTurno As Boolean =
                        turnoVenta > 0 AndAlso turnoVenta <> turnoAbierto AndAlso
                        String.Equals(metodo, "Efectivo", StringComparison.OrdinalIgnoreCase) AndAlso total > 0D
                    If devolverDeOtroTurno AndAlso turnoAbierto = 0 Then
                        Throw New InvalidOperationException("Esta venta en efectivo es de un turno ya cerrado. Abra la caja para registrar el dinero que devuelve.")
                    End If

                    BD.EjecutarEn(cn, tx,
                        "UPDATE ventas SET estado = 'Anulada', anulada_por = @u, anulada_fecha = NOW(), anulada_motivo = @m, anulada_turno_id = @t " &
                        "WHERE id = @id",
                        "@u", Seguridad.UsuarioActual, "@m", If(motivo, ""), "@t", turnoAbierto, "@id", numero)

                    Fiscal.AnularEn(cn, tx, numero, motivo)

                    If devolverDeOtroTurno Then
                        BD.EjecutarEn(cn, tx,
                            "INSERT INTO movimientos_caja (turno_id, fecha, tipo, monto, concepto, usuario) VALUES (@t, NOW(), 'Salida', @m, @c, @u)",
                            "@t", turnoAbierto, "@m", total, "@c", "Devolución ticket " & numero.ToString("000000"), "@u", Seguridad.UsuarioActual)
                    End If

                    Dim lineas As New List(Of KeyValuePair(Of String, Integer))()
                    Using cmd As New MySqlCommand("SELECT producto_codigo, cantidad FROM detalle_venta WHERE venta_id = @id", cn, tx)
                        cmd.Parameters.AddWithValue("@id", numero)
                        Using r As MySqlDataReader = cmd.ExecuteReader()
                            While r.Read()
                                lineas.Add(New KeyValuePair(Of String, Integer)(r.GetString(0), r.GetInt32(1)))
                            End While
                        End Using
                    End Using

                    lineas.Sort(Function(a, b) String.CompareOrdinal(a.Key, b.Key))   ' mismo orden que al vender
                    For Each l In lineas
                        ' Un producto dado de baja también recibe su stock: la mercadería volvió.
                        ' (Solo si se borró de verdad, de una versión anterior, no hay a dónde devolverlo.)
                        If BD.EjecutarEn(cn, tx, "UPDATE productos SET stock = stock + @n WHERE codigo = @c", "@n", l.Value, "@c", l.Key) > 0 Then
                            RegistrarMovimiento(cn, tx, l.Key, "Anulación", l.Value, "Ticket " & numero.ToString("000000"))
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

        For Each d As DataRow In BD.Consultar("SELECT * FROM detalle_venta WHERE venta_id = @id ORDER BY id", "@id", numero).Rows
            Dim l As New LineaVenta()
            l.Codigo = Convert.ToString(d("producto_codigo"))
            l.Descripcion = Convert.ToString(d("descripcion"))
            l.Cantidad = Convert.ToInt32(d("cantidad"))
            l.Precio = Convert.ToDecimal(d("precio"))
            l.Impuesto = Impuestos.Normalizar(Convert.ToString(d("impuesto")))
            t.Lineas.Add(l)
        Next
        Return t
    End Function

    ''' <summary>Número de la última venta guardada (0 si no hay ninguna).</summary>
    Public Function UltimoNumero() As Integer
        Return Convert.ToInt32(BD.Escalar("SELECT IFNULL(MAX(id), 0) FROM ventas WHERE estado <> 'Anulada'"))
    End Function

End Module
