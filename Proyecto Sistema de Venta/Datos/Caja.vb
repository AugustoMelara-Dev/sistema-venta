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
    Public Entradas As Decimal
    Public Salidas As Decimal
    Public Contado As Decimal? = Nothing
    Public Nota As String = ""

    Public ReadOnly Property TotalVentas As Decimal
        Get
            Return VentasEfectivo + VentasTarjeta + VentasTransferencia
        End Get
    End Property

    ''' <summary>Efectivo que debería haber en el cajón.</summary>
    Public ReadOnly Property Esperado As Decimal
        Get
            Return MontoInicial + VentasEfectivo + Entradas - Salidas
        End Get
    End Property
End Class

''' <summary>
''' Turnos de caja: se abre con un fondo inicial, se registran entradas y salidas de
''' efectivo, y al cerrar se cuenta el dinero (arqueo) para ver si sobra o falta.
''' Solo hay un turno abierto a la vez (una caja por negocio).
'''
''' Con varias computadoras vendiendo a la vez, el turno abierto se bloquea en la base:
''' una venta, anulación o movimiento lo comparte (no se estorban entre sí) y el cierre lo
''' toma solo para él. Así el cierre espera a que terminen las ventas en curso, ninguna
''' venta entra en un turno a medio cerrar y el corte siempre cuadra.
''' </summary>
Public Module Caja

    ''' <summary>Id del turno abierto, o 0 si la caja está cerrada.</summary>
    Public Function TurnoAbiertoId() As Integer
        Dim r As Object = BD.Escalar("SELECT id FROM turnos_caja WHERE cerrado IS NULL ORDER BY id DESC LIMIT 1")
        If r Is Nothing Then Return 0
        Return Convert.ToInt32(r)
    End Function

    ''' <summary>
    ''' Turno abierto leído y bloqueado dentro de una transacción (0 si no hay).
    ''' Compartido para vender, anular o registrar movimientos; exclusivo para cerrar.
    ''' El bloqueo dura hasta el final de la transacción.
    ''' </summary>
    Friend Function TurnoAbiertoEn(cn As MySqlConnection, tx As MySqlTransaction, exclusivo As Boolean) As Integer
        Dim sql As String = "SELECT id FROM turnos_caja WHERE cerrado IS NULL ORDER BY id DESC LIMIT 1 " &
                            If(exclusivo, "FOR UPDATE", "LOCK IN SHARE MODE")
        Using cmd As New MySqlCommand(sql, cn, tx)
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
            Using cmd As New MySqlCommand("SELECT GET_LOCK(CONCAT(DATABASE(), '.abrir_caja'), 10)", cn)
                Dim r As Object = cmd.ExecuteScalar()
                If r Is Nothing OrElse r Is DBNull.Value OrElse Convert.ToInt64(r) <> 1 Then
                    Throw New InvalidOperationException("Otra caja está abriendo el turno en este momento. Intente de nuevo.")
                End If
            End Using
            Try
                Using tx As MySqlTransaction = cn.BeginTransaction()
                    If TurnoAbiertoEn(cn, tx, True) > 0 Then
                        tx.Rollback()
                        Throw New InvalidOperationException("Ya hay un turno de caja abierto.")
                    End If
                    Dim id As Integer
                    Using cmd As New MySqlCommand(
                        "INSERT INTO turnos_caja (abierto, usuario_apertura, monto_inicial) VALUES (NOW(), @u, @m)", cn, tx)
                        cmd.Parameters.AddWithValue("@u", Seguridad.UsuarioActual)
                        cmd.Parameters.AddWithValue("@m", montoInicial)
                        cmd.ExecuteNonQuery()
                        id = CInt(cmd.LastInsertedId)
                    End Using
                    tx.Commit()
                    Return id
                End Using
            Finally
                Using cmd As New MySqlCommand("DO RELEASE_LOCK(CONCAT(DATABASE(), '.abrir_caja'))", cn)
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
        Dim t As DataTable = BD.ConsultarEn(cn, tx, "SELECT * FROM turnos_caja WHERE id = @id", "@id", turnoId)
        If t.Rows.Count = 0 Then Return Nothing
        Dim f As DataRow = t.Rows(0)
        Dim r As New ResumenTurno()
        r.Id = turnoId
        r.Abierto = Convert.ToDateTime(f("abierto"))
        If Not f.IsNull("cerrado") Then r.Cerrado = Convert.ToDateTime(f("cerrado"))
        r.UsuarioApertura = Convert.ToString(f("usuario_apertura"))
        r.UsuarioCierre = Convert.ToString(f("usuario_cierre"))
        r.MontoInicial = Convert.ToDecimal(f("monto_inicial"))
        If Not f.IsNull("efectivo_contado") Then r.Contado = Convert.ToDecimal(f("efectivo_contado"))
        r.Nota = Convert.ToString(f("nota"))

        For Each v As DataRow In BD.ConsultarEn(cn, tx,
            "SELECT metodo_pago, " &
            "  (estado = 'Anulada' AND (anulada_turno_id IS NULL OR anulada_turno_id = turno_id)) AS anulada_aqui, " &
            "  COUNT(*) AS n, SUM(total) AS total " &
            "FROM ventas WHERE turno_id = @id GROUP BY metodo_pago, anulada_aqui",
            "@id", turnoId).Rows
            ' Una venta anulada en un turno posterior sigue contando como vendida en este:
            ' el corte de un turno cerrado no cambia. La devolución queda en el turno que la anuló.
            Dim n As Integer = Convert.ToInt32(v("n"))
            If Convert.ToInt64(v("anulada_aqui")) = 1 Then
                r.Anuladas += n
                Continue For
            End If
            r.Ventas += n
            Dim monto As Decimal = Convert.ToDecimal(v("total"))
            Select Case Convert.ToString(v("metodo_pago")).ToLowerInvariant()
                Case "tarjeta" : r.VentasTarjeta += monto
                Case "transferencia" : r.VentasTransferencia += monto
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
        Return r
    End Function

    ''' <summary>
    ''' Cierra el turno abierto guardando el arqueo. Devuelve el resumen final.
    ''' Toma el turno en exclusiva: espera a que terminen las ventas en curso y las que lleguen
    ''' después ya no entran en este turno. El resumen se calcula y se guarda en la misma transacción.
    ''' Si a quien cierra se le mostró el efectivo esperado y cambió mientras contaba (otra caja
    ''' vendió o sacó dinero), el cierre se rechaza para que vuelva a contar con el dato nuevo.
    ''' </summary>
    Public Function Cerrar(contado As Decimal, nota As String, Optional esperadoMostrado As Decimal? = Nothing) As ResumenTurno
        If contado < 0D Then Throw New ArgumentException("El efectivo contado no puede ser negativo.")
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
                        "diferencia = @d, nota = @n WHERE id = @id",
                        "@u", Seguridad.UsuarioActual, "@e", r.Esperado, "@c", contado, "@d", contado - r.Esperado, "@n", If(nota, ""), "@id", turno)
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
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Turno N°:", r.Id.ToString("0000"), c)))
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
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("TOTAL VENDIDO:", d(r.TotalVentas), c), True))
        l.Add(New RenglonTicket(raya))
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Fondo inicial:", d(r.MontoInicial), c)))
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("+ Ventas en efectivo:", d(r.VentasEfectivo), c)))
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("+ Entradas:", d(r.Entradas), c)))
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("- Salidas:", d(r.Salidas), c)))
        l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("EFECTIVO ESPERADO:", d(r.Esperado), c), True))
        If r.Contado.HasValue Then
            l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Efectivo contado:", d(r.Contado.Value), c)))
            Dim dif As Decimal = r.Contado.Value - r.Esperado
            Dim texto As String = If(dif = 0, "Cuadra", If(dif > 0, "Sobrante ", "Faltante ") & d(Math.Abs(dif)))
            l.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Diferencia:", texto, c), True))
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
