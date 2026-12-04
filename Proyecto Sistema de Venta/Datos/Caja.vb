Imports MySql.Data.MySqlClient

''' <summary>Resumen de dinero de un turno de caja.</summary>
Public Class ResumenTurno
    Public Id As Integer
    Public Abierto As DateTime
    Public Cerrado As DateTime? = Nothing
    Public UsuarioApertura As String = ""
    Public UsuarioCierre As String = ""
    Public MontoInicial As Decimal
    Public Ventas As Integer
    Public Anuladas As Integer
    Public VentasEfectivo As Decimal
    Public VentasTarjeta As Decimal
    Public VentasTransferencia As Decimal
    ''' <summary>Ventas al crédito (no entran al cajón: quedan en la cuenta del cliente).</summary>
    Public VentasCredito As Decimal
    ''' <summary>Apartados entregados (se pagaron con abonos, que ya entraron como Entradas).</summary>
    Public VentasApartado As Decimal
    Public Entradas As Decimal
    Public Salidas As Decimal
    Public Contado As Decimal? = Nothing
    Public Nota As String = ""
    Public CajaId As Integer = 1
    Public CajaNombre As String = ""
    ''' <summary>Efectivo devuelto a clientes en este turno (devoluciones).</summary>
    Public Devoluciones As Decimal
    Public CantidadDevoluciones As Integer
    ''' <summary>Efectivo que se deja en el cajón para el turno siguiente (el resto se retira).</summary>
    Public FondoSiguiente As Decimal? = Nothing
    ''' <summary>Conteo por billetes y monedas ("500x2; 100x3"), si se contó así.</summary>
    Public Conteo As String = ""

    ''' <summary>Efectivo que se retira al cerrar (lo contado menos lo que queda de fondo).</summary>
    Public ReadOnly Property Retiro As Decimal
        Get
            If Not Contado.HasValue Then Return 0D
            Return Math.Max(0D, Contado.Value - If(FondoSiguiente, 0D))
        End Get
    End Property

    Public ReadOnly Property TotalVentas As Decimal
        Get
            Return VentasEfectivo + VentasTarjeta + VentasTransferencia + VentasCredito + VentasApartado
        End Get
    End Property

    ''' <summary>Efectivo que debería haber en el cajón.</summary>
    Public ReadOnly Property Esperado As Decimal
        Get
            Return MontoInicial + VentasEfectivo + Entradas - Salidas - Devoluciones
        End Get
    End Property
End Class

''' <summary>
''' Turnos de caja: se abre con un fondo inicial, se registran entradas y salidas de
''' efectivo, y al cerrar se cuenta el dinero (arqueo) para ver si sobra o falta.
''' Cada computadora es una caja (tabla cajas) y cada caja tiene su propio turno: puede haber
''' varios turnos abiertos a la vez, uno por caja.
'''
''' Con varias computadoras vendiendo a la vez, el turno abierto se bloquea en la base:
''' una venta, anulación o movimiento lo comparte (no se estorban entre sí) y el cierre lo
''' toma solo para él. Así el cierre espera a que terminen las ventas en curso, ninguna
''' venta entra en un turno a medio cerrar y el corte siempre cuadra.
''' </summary>
Public Module Caja

    Private _cajaId As Integer
    Private _cajaNombre As String = ""

    ''' <summary>Caja de esta computadora (1 si todavía no se sabe).</summary>
    Public ReadOnly Property CajaActual As Integer
        Get
            Return If(_cajaId > 0, _cajaId, 1)
        End Get
    End Property

    Public ReadOnly Property NombreCajaActual As String
        Get
            Return If(_cajaNombre = "", "Caja " & CajaActual, _cajaNombre)
        End Get
    End Property

    ''' <summary>
    ''' Busca la caja de esta computadora (por su nombre de equipo). La primera computadora se queda
    ''' con la "Caja 1"; cada computadora nueva recibe la siguiente. Se llama al iniciar el programa.
    ''' </summary>
    Public Sub ReconocerCaja()
        Dim equipo As String = Environment.MachineName
        Using cn As MySqlConnection = BD.Abrir()
            Using cmd As New MySqlCommand("SELECT GET_LOCK(CONCAT(DATABASE(), '.cajas'), 10)", cn)
                cmd.ExecuteScalar()
            End Using
            Try
                Dim t As DataTable = BD.ConsultarEn(cn, Nothing, "SELECT id, nombre FROM cajas WHERE equipo = @e ORDER BY id LIMIT 1", "@e", equipo)
                If t.Rows.Count = 0 Then
                    ' La caja 1 (creada al actualizar) todavía no tiene computadora: es de esta.
                    If BD.EjecutarEn(cn, Nothing, "UPDATE cajas SET equipo = @e WHERE id = 1 AND equipo = ''", "@e", equipo) = 0 Then
                        Dim n As Integer = Convert.ToInt32(BD.ConsultarEn(cn, Nothing, "SELECT COALESCE(MAX(id), 0) + 1 AS n FROM cajas").Rows(0)("n"))
                        BD.EjecutarEn(cn, Nothing, "INSERT INTO cajas (nombre, equipo) VALUES (@n, @e)", "@n", "Caja " & n, "@e", equipo)
                    End If
                    t = BD.ConsultarEn(cn, Nothing, "SELECT id, nombre FROM cajas WHERE equipo = @e ORDER BY id LIMIT 1", "@e", equipo)
                End If
                _cajaId = Convert.ToInt32(t.Rows(0)("id"))
                _cajaNombre = Convert.ToString(t.Rows(0)("nombre"))
            Finally
                Using cmd As New MySqlCommand("DO RELEASE_LOCK(CONCAT(DATABASE(), '.cajas'))", cn)
                    cmd.ExecuteNonQuery()
                End Using
            End Try
        End Using
    End Sub

    ''' <summary>Usa otra caja en esta computadora (para pruebas o si se cambió el equipo).</summary>
    Public Sub UsarCaja(id As Integer, Optional nombre As String = "")
        _cajaId = id
        _cajaNombre = If(nombre, "")
    End Sub

    ''' <summary>Id del turno abierto de esta caja, o 0 si la caja está cerrada.</summary>
    Public Function TurnoAbiertoId() As Integer
        Dim r As Object = BD.Escalar("SELECT id FROM turnos_caja WHERE cerrado IS NULL AND caja_id = @c ORDER BY id DESC LIMIT 1", "@c", CajaActual)
        If r Is Nothing Then Return 0
        Return Convert.ToInt32(r)
    End Function

    ''' <summary>Fondo que dejó el último cierre de esta caja para el turno siguiente (0 si no dejó).</summary>
    Public Function FondoSugerido() As Decimal
        Dim r As Object = BD.Escalar("SELECT fondo_siguiente FROM turnos_caja WHERE caja_id = @c AND cerrado IS NOT NULL ORDER BY id DESC LIMIT 1",
                                     "@c", CajaActual)
        If r Is Nothing OrElse r Is DBNull.Value Then Return 0D
        Return Convert.ToDecimal(r)
    End Function

    ''' <summary>
    ''' Turno abierto leído y bloqueado dentro de una transacción (0 si no hay).
    ''' Compartido para vender, anular o registrar movimientos; exclusivo para cerrar.
    ''' El bloqueo dura hasta el final de la transacción.
    ''' </summary>
    Friend Function TurnoAbiertoEn(cn As MySqlConnection, tx As MySqlTransaction, exclusivo As Boolean) As Integer
        Dim sql As String = "SELECT id FROM turnos_caja WHERE cerrado IS NULL AND caja_id = @c ORDER BY id DESC LIMIT 1 " &
                            If(exclusivo, "FOR UPDATE", "LOCK IN SHARE MODE")
        Using cmd As New MySqlCommand(sql, cn, tx)
            cmd.Parameters.AddWithValue("@c", CajaActual)
            Dim r As Object = cmd.ExecuteScalar()
            If r Is Nothing OrElse r Is DBNull.Value Then Return 0
            Return Convert.ToInt32(r)
        End Using
    End Function

    ''' <summary>
    ''' Abre un turno. Si dos computadoras lo intentan a la vez, solo una lo abre:
    ''' la revisión y el alta se hacen bajo un candado con nombre del servidor MySQL.
    ''' </summary>
    Public Function Abrir(montoInicial As Decimal) As Integer
        Using cn As MySqlConnection = BD.Abrir()
            Using cmd As New MySqlCommand("SELECT GET_LOCK(CONCAT(DATABASE(), '.abrir_caja_', @c), 10)", cn)
                cmd.Parameters.AddWithValue("@c", CajaActual)
                Dim r As Object = cmd.ExecuteScalar()
                If r Is Nothing OrElse r Is DBNull.Value OrElse Convert.ToInt64(r) <> 1 Then
                    Throw New InvalidOperationException("Otra caja está abriendo el turno en este momento. Intente de nuevo.")
                End If
            End Using
            Try
                Using tx As MySqlTransaction = cn.BeginTransaction()
                    If TurnoAbiertoEn(cn, tx, True) > 0 Then
                        tx.Rollback()
                        Throw New InvalidOperationException("Ya hay un turno abierto en esta caja.")
                    End If
                    Dim id As Integer
                    Using cmd As New MySqlCommand(
                        "INSERT INTO turnos_caja (abierto, usuario_apertura, monto_inicial, caja_id) VALUES (NOW(), @u, @m, @c)", cn, tx)
                        cmd.Parameters.AddWithValue("@c", CajaActual)
                        cmd.Parameters.AddWithValue("@u", Seguridad.UsuarioActual)
                        cmd.Parameters.AddWithValue("@m", montoInicial)
                        cmd.ExecuteNonQuery()
                        id = CInt(cmd.LastInsertedId)
                    End Using
                    tx.Commit()
                    Return id
                End Using
            Finally
                Using cmd As New MySqlCommand("DO RELEASE_LOCK(CONCAT(DATABASE(), '.abrir_caja_', @c))", cn)
                    cmd.Parameters.AddWithValue("@c", CajaActual)
                    cmd.ExecuteNonQuery()
                End Using
            End Try
        End Using
    End Function

    Public Const Entrada As String = "Entrada"
    Public Const Salida As String = "Salida"

    ''' <summary>
    ''' Registra una entrada o salida de efectivo en el turno abierto. Una salida la hace un
    ''' administrador o un empleado con su autorización, lleva concepto y queda en la bitácora.
    ''' </summary>
    Public Sub Movimiento(tipo As String, monto As Decimal, concepto As String, Optional autorizacion As Autorizacion = Nothing)
        If String.Equals(tipo, Entrada, StringComparison.OrdinalIgnoreCase) Then
            tipo = Entrada
        ElseIf String.Equals(tipo, Salida, StringComparison.OrdinalIgnoreCase) Then
            tipo = Salida
        Else
            Throw New ArgumentException("El movimiento debe ser una entrada o una salida de efectivo.")
        End If
        If monto <= 0 Then Throw New ArgumentException("El monto debe ser mayor que cero.")
        If monto > 99999999D Then Throw New ArgumentException("El monto es demasiado grande.")
        concepto = If(concepto, "").Trim()
        If tipo = Salida AndAlso concepto = "" Then Throw New ArgumentException("Escriba para qué es la salida de efectivo.")
        Dim autorizo As String = If(tipo = Salida, Seguridad.QuienAutoriza(Seguridad.AccionSalidaEfectivo, autorizacion), "")
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    Seguridad.ExigirUsuarioActivoEn(cn, tx)
                    Dim turno As Integer = TurnoAbiertoEn(cn, tx, False)
                    If turno = 0 Then Throw New InvalidOperationException("Primero abra la caja.")
                    BD.EjecutarEn(cn, tx,
                        "INSERT INTO movimientos_caja (turno_id, fecha, tipo, monto, concepto, usuario, autorizado_por) VALUES (@t, NOW(), @tipo, @m, @c, @u, @a)",
                        "@t", turno, "@tipo", tipo, "@m", monto, "@c", concepto, "@u", Seguridad.UsuarioActual, "@a", autorizo)
                    If tipo = Salida Then
                        Seguridad.AnotarEn(cn, tx, "Salida de efectivo", ImpresorTicket.Dinero(monto) & ": " & concepto, autorizo)
                    End If
                    tx.Commit()
                    Seguridad.Gastar(autorizacion)
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Sub

    Public Function Resumen(turnoId As Integer) As ResumenTurno
        Using cn As MySqlConnection = BD.Abrir()
            Return ResumenEn(cn, Nothing, turnoId)
        End Using
    End Function

    Private Function ResumenEn(cn As MySqlConnection, tx As MySqlTransaction, turnoId As Integer) As ResumenTurno
        Dim t As DataTable = BD.ConsultarEn(cn, tx,
            "SELECT t.*, COALESCE(c.nombre, CONCAT('Caja ', t.caja_id)) AS caja_nombre FROM turnos_caja t " &
            "LEFT JOIN cajas c ON c.id = t.caja_id WHERE t.id = @id", "@id", turnoId)
        If t.Rows.Count = 0 Then Return Nothing
        Dim f As DataRow = t.Rows(0)
        Dim r As New ResumenTurno()
        r.Id = turnoId
        r.CajaId = Convert.ToInt32(f("caja_id"))
        r.CajaNombre = Convert.ToString(f("caja_nombre"))
        If Not f.IsNull("fondo_siguiente") Then r.FondoSiguiente = Convert.ToDecimal(f("fondo_siguiente"))
        r.Conteo = Convert.ToString(f("conteo"))
        r.Abierto = Convert.ToDateTime(f("abierto"))
        If Not f.IsNull("cerrado") Then r.Cerrado = Convert.ToDateTime(f("cerrado"))
        r.UsuarioApertura = Convert.ToString(f("usuario_apertura"))
        r.UsuarioCierre = Convert.ToString(f("usuario_cierre"))
        r.MontoInicial = Convert.ToDecimal(f("monto_inicial"))
        If Not f.IsNull("efectivo_contado") Then r.Contado = Convert.ToDecimal(f("efectivo_contado"))
        r.Nota = Convert.ToString(f("nota"))

        ' Una venta anulada en un turno posterior sigue contando como vendida en este: el corte de
        ' un turno cerrado no cambia. La devolución queda en el turno que la anuló.
        Const AnuladaAqui As String = "(v.estado = 'Anulada' AND (v.anulada_turno_id IS NULL OR v.anulada_turno_id = v.turno_id))"
        For Each v As DataRow In BD.ConsultarEn(cn, tx,
            "SELECT " & AnuladaAqui & " AS anulada_aqui, COUNT(*) AS n FROM ventas v WHERE v.turno_id = @id GROUP BY anulada_aqui",
            "@id", turnoId).Rows
            If Convert.ToInt64(v("anulada_aqui")) = 1 Then r.Anuladas += Convert.ToInt32(v("n")) Else r.Ventas += Convert.ToInt32(v("n"))
        Next
        ' Montos por forma de pago (una venta mixta reparte su total entre varias).
        For Each v As DataRow In BD.ConsultarEn(cn, tx,
            "SELECT p.metodo, SUM(p.monto) AS total FROM ventas v JOIN pagos p ON p.venta_id = v.id " &
            "WHERE v.turno_id = @id AND NOT " & AnuladaAqui & " GROUP BY p.metodo",
            "@id", turnoId).Rows
            Dim monto As Decimal = Convert.ToDecimal(v("total"))
            Select Case Convert.ToString(v("metodo")).ToLowerInvariant()
                Case "tarjeta" : r.VentasTarjeta += monto
                Case "transferencia" : r.VentasTransferencia += monto
                Case "crédito", "credito" : r.VentasCredito += monto
                Case "apartado" : r.VentasApartado += monto
                Case Else : r.VentasEfectivo += monto
            End Select
        Next

        For Each m As DataRow In BD.ConsultarEn(cn, tx,
            "SELECT tipo, SUM(monto) AS total FROM movimientos_caja WHERE turno_id = @id GROUP BY tipo", "@id", turnoId).Rows
            If String.Equals(Convert.ToString(m("tipo")), "Salida", StringComparison.OrdinalIgnoreCase) Then
                r.Salidas += Convert.ToDecimal(m("total"))
            Else
                r.Entradas += Convert.ToDecimal(m("total"))
            End If
        Next

        ' Devoluciones pagadas en efectivo desde esta caja en este turno (las de tarjeta o
        ' transferencia se reintegran por ese medio y no salen del cajón).
        Dim dv As DataRow = BD.ConsultarEn(cn, tx,
            "SELECT COUNT(*) AS n, COALESCE(SUM(total), 0) AS total FROM devoluciones WHERE turno_id = @id AND metodo_pago = 'Efectivo'",
            "@id", turnoId).Rows(0)
        r.CantidadDevoluciones = Convert.ToInt32(dv("n"))
        r.Devoluciones = Convert.ToDecimal(dv("total"))
        Return r
    End Function

    ''' <summary>
    ''' Corte consolidado de un día: suma los turnos de todas las cajas que abrieron ese día.
    ''' </summary>
    Public Function ResumenDelDia(dia As Date) As ResumenTurno
        Using cn As MySqlConnection = BD.Abrir()
            Dim total As New ResumenTurno() With {.Id = 0, .Abierto = dia.Date, .CajaNombre = "Todas las cajas"}
            Dim contado As Decimal = 0D
            Dim hayContado As Boolean = False
            For Each f As DataRow In BD.ConsultarEn(cn, Nothing,
                "SELECT id FROM turnos_caja WHERE abierto >= @d AND abierto < @h ORDER BY id",
                "@d", dia.Date, "@h", dia.Date.AddDays(1)).Rows
                Dim r As ResumenTurno = ResumenEn(cn, Nothing, Convert.ToInt32(f("id")))
                total.MontoInicial += r.MontoInicial
                total.Ventas += r.Ventas
                total.Anuladas += r.Anuladas
                total.VentasEfectivo += r.VentasEfectivo
                total.VentasTarjeta += r.VentasTarjeta
                total.VentasTransferencia += r.VentasTransferencia
                total.VentasCredito += r.VentasCredito
                total.VentasApartado += r.VentasApartado
                total.Entradas += r.Entradas
                total.Salidas += r.Salidas
                total.Devoluciones += r.Devoluciones
                total.CantidadDevoluciones += r.CantidadDevoluciones
                If r.Contado.HasValue Then
                    contado += r.Contado.Value
                    hayContado = True
                End If
            Next
            If hayContado Then total.Contado = contado
            Return total
        End Using
    End Function

    ''' <summary>Billetes y monedas para contar el efectivo (lempiras).</summary>
    Public ReadOnly Denominaciones As Decimal() = {500D, 200D, 100D, 50D, 20D, 10D, 5D, 2D, 1D, 0.5D, 0.2D, 0.1D}

    ''' <summary>Suma un conteo por denominaciones y lo devuelve también como texto para guardarlo.</summary>
    Public Function SumarConteo(cantidades As IDictionary(Of Decimal, Integer), ByRef texto As String) As Decimal
        Dim total As Decimal = 0D
        Dim partes As New List(Of String)()
        For Each par In cantidades.OrderByDescending(Function(p) p.Key)
            If par.Value < 0 Then Throw New ArgumentException("Las cantidades no pueden ser negativas.")
            If par.Value = 0 Then Continue For
            total += par.Key * par.Value
            partes.Add(par.Key.ToString("0.##", Globalization.CultureInfo.InvariantCulture) & "x" & par.Value)
        Next
        texto = String.Join("; ", partes)
        Return total
    End Function

    ''' <summary>
    ''' Cierra el turno abierto guardando el arqueo. Devuelve el resumen final.
    ''' Toma el turno en exclusiva: espera a que terminen las ventas en curso y las que lleguen
    ''' después ya no entran en este turno. El resumen se calcula y se guarda en la misma transacción.
    ''' Si a quien cierra se le mostró el efectivo esperado y cambió mientras contaba (otra caja
    ''' vendió o sacó dinero), el cierre se rechaza para que vuelva a contar con el dato nuevo.
    ''' </summary>
    Public Function Cerrar(contado As Decimal, nota As String, Optional esperadoMostrado As Decimal? = Nothing,
                           Optional fondoSiguiente As Decimal = 0D, Optional conteo As String = "") As ResumenTurno
        If contado < 0D Then Throw New ArgumentException("El efectivo contado no puede ser negativo.")
        If fondoSiguiente < 0D Then Throw New ArgumentException("El fondo que queda no puede ser negativo.")
        If fondoSiguiente > contado Then Throw New ArgumentException("No puede dejar de fondo más de lo que contó.")
        Using cn As MySqlConnection = BD.Abrir()
            ' READ COMMITTED: el resumen ve todo lo que se confirmó hasta obtener el bloqueo.
            Using tx As MySqlTransaction = cn.BeginTransaction(IsolationLevel.ReadCommitted)
                Try
                    Dim turno As Integer = TurnoAbiertoEn(cn, tx, True)
                    If turno = 0 Then Throw New InvalidOperationException("No hay un turno de caja abierto.")
                    Dim r As ResumenTurno = ResumenEn(cn, tx, turno)
                    If esperadoMostrado.HasValue AndAlso esperadoMostrado.Value <> r.Esperado Then
                        Throw New InvalidOperationException("Mientras contaba entró o salió dinero: ahora debería haber " &
                                                            ImpresorTicket.Dinero(r.Esperado) & ". Vuelva a cerrar la caja.")
                    End If
                    BD.EjecutarEn(cn, tx,
                        "UPDATE turnos_caja SET cerrado = NOW(), usuario_cierre = @u, efectivo_esperado = @e, efectivo_contado = @c, " &
                        "diferencia = @d, nota = @n, fondo_siguiente = @f, conteo = @k WHERE id = @id",
                        "@u", Seguridad.UsuarioActual, "@e", r.Esperado, "@c", contado, "@d", contado - r.Esperado, "@n", If(nota, ""),
                        "@f", fondoSiguiente, "@k", Left(If(conteo, ""), 500), "@id", turno)
                    tx.Commit()
                    Return ResumenEn(cn, Nothing, turno)
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Function

    ''' <summary>Renglones del corte de caja para imprimir en la ticketera.</summary>
    Public Function ComponerCorte(r As ResumenTurno) As List(Of RenglonTicket)
        Dim c As Integer = AppConfig.Columnas
        Dim raya As String = New String("-"c, c)
        Dim d = Function(v As Decimal) ImpresorTicket.Dinero(v)
        Dim l As New List(Of RenglonTicket)()
        ImpresorTicket.AgregarEncabezado(l, c)
        l.Add(New RenglonTicket(raya))
        l.Add(New RenglonTicket(ImpresorTicket.Centrar(If(r.Cerrado.HasValue, "CORTE DE CAJA", "CORTE PARCIAL (X)"), c), True))
        If r.CajaNombre <> "" Then l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Caja:", r.CajaNombre, c)))
        If r.Id > 0 Then l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Turno N°:", r.Id.ToString("0000"), c)))
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Apertura:", r.Abierto.ToString("dd/MM/yyyy HH:mm"), c)))
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Abrió:", r.UsuarioApertura, c)))
        If r.Cerrado.HasValue Then
            l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Cierre:", r.Cerrado.Value.ToString("dd/MM/yyyy HH:mm"), c)))
            l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Cerró:", r.UsuarioCierre, c)))
        End If
        l.Add(New RenglonTicket(raya))
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Ventas realizadas:", r.Ventas.ToString(), c)))
        If r.Anuladas > 0 Then l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Ventas anuladas:", r.Anuladas.ToString(), c)))
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Efectivo:", d(r.VentasEfectivo), c)))
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Tarjeta:", d(r.VentasTarjeta), c)))
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Transferencia:", d(r.VentasTransferencia), c)))
        If r.VentasCredito <> 0D Then l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Al crédito:", d(r.VentasCredito), c)))
        If r.VentasApartado <> 0D Then l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Apartados entregados:", d(r.VentasApartado), c)))
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("TOTAL VENDIDO:", d(r.TotalVentas), c), True))
        l.Add(New RenglonTicket(raya))
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Fondo inicial:", d(r.MontoInicial), c)))
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("+ Ventas en efectivo:", d(r.VentasEfectivo), c)))
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("+ Entradas:", d(r.Entradas), c)))
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("- Salidas:", d(r.Salidas), c)))
        If r.Devoluciones <> 0 Then l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("- Devoluciones (" & r.CantidadDevoluciones & "):", d(r.Devoluciones), c)))
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("EFECTIVO ESPERADO:", d(r.Esperado), c), True))
        If r.Contado.HasValue Then
            l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Efectivo contado:", d(r.Contado.Value), c)))
            Dim dif As Decimal = r.Contado.Value - r.Esperado
            Dim texto As String = If(dif = 0, "Cuadra", If(dif > 0, "Sobrante ", "Faltante ") & d(Math.Abs(dif)))
            l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Diferencia:", texto, c), True))
            If r.FondoSiguiente.HasValue AndAlso r.FondoSiguiente.Value > 0 Then
                l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Queda de fondo:", d(r.FondoSiguiente.Value), c)))
                l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Retiro:", d(r.Retiro), c), True))
            End If
            If r.Conteo <> "" Then l.Add(New RenglonTicket("Conteo: " & r.Conteo))
        End If
        If r.Nota <> "" Then
            l.Add(New RenglonTicket(raya))
            l.Add(New RenglonTicket("Nota: " & r.Nota))
        End If
        l.Add(New RenglonTicket(""))
        l.Add(New RenglonTicket(ImpresorTicket.Centrar("Impreso " & DateTime.Now.ToString("dd/MM/yyyy HH:mm"), c)))
        Return l
    End Function

End Module
