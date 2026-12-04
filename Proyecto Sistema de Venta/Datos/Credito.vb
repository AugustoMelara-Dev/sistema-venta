Imports MySql.Data.MySqlClient

''' <summary>
''' Crédito a clientes. Cada cliente tiene un límite (0 = no compra al crédito) y una cuenta
''' (tabla cuenta_cliente) donde las ventas al crédito son cargos y los abonos, anulaciones y
''' devoluciones restan. El saldo es la suma de la cuenta.
''' </summary>
Public Module Credito

    Public Const Cargo As String = "Cargo"
    Public Const Abono As String = "Abono"

    ''' <summary>Lo que debe el cliente (negativo = saldo a favor).</summary>
    Public Function Saldo(clienteCodigo As String) As Decimal
        Return Convert.ToDecimal(BD.Escalar("SELECT COALESCE(SUM(monto), 0) FROM cuenta_cliente WHERE cliente_codigo = @c", "@c", clienteCodigo))
    End Function

    Public Function Limite(clienteCodigo As String) As Decimal
        Dim r As Object = BD.Escalar("SELECT limite_credito FROM clientes WHERE codigo = @c", "@c", clienteCodigo)
        Return If(r Is Nothing OrElse r Is DBNull.Value, 0D, Convert.ToDecimal(r))
    End Function

    ''' <summary>Pone el límite de crédito de un cliente (0 = sin crédito).</summary>
    Public Sub PonerLimite(clienteCodigo As String, limite As Decimal)
        Seguridad.Exigir(Permiso.Credito, "dar crédito a clientes")
        If limite < 0D Then Throw New ArgumentException("El límite no puede ser negativo.")
        If BD.Ejecutar("UPDATE clientes SET limite_credito = @l WHERE codigo = @c", "@l", limite, "@c", clienteCodigo) = 0 Then
            Throw New InvalidOperationException("El cliente no existe.")
        End If
        Seguridad.Anotar("Límite de crédito", "Cliente " & clienteCodigo & ": " & ImpresorTicket.Dinero(limite), "")
    End Sub

    ''' <summary>
    ''' Anota el cargo de una venta al crédito, dentro de la transacción de la venta. El cliente se
    ''' bloquea: dos cajas que le venden a la vez no pasan juntas del límite.
    ''' </summary>
    Friend Sub CargarEn(cn As MySqlConnection, tx As MySqlTransaction, clienteCodigo As String, venta As Integer, monto As Decimal, turno As Integer)
        If String.IsNullOrWhiteSpace(clienteCodigo) Then Throw New InvalidOperationException("Para vender al crédito elija el cliente.")
        Dim c As DataTable = BD.ConsultarEn(cn, tx, "SELECT nombre, limite_credito FROM clientes WHERE codigo = @c FOR UPDATE", "@c", clienteCodigo)
        If c.Rows.Count = 0 Then Throw New InvalidOperationException("El cliente no existe.")
        Dim limite As Decimal = Convert.ToDecimal(c.Rows(0)("limite_credito"))
        If limite <= 0D Then Throw New InvalidOperationException(Convert.ToString(c.Rows(0)("nombre")) & " no tiene crédito. Se le da en Clientes → Crédito.")
        Dim saldo As Decimal = Convert.ToDecimal(BD.ConsultarEn(cn, tx,
            "SELECT COALESCE(SUM(monto), 0) AS s FROM cuenta_cliente WHERE cliente_codigo = @c", "@c", clienteCodigo).Rows(0)("s"))
        If saldo + monto > limite Then
            Throw New InvalidOperationException("Pasa del límite de crédito de " & Convert.ToString(c.Rows(0)("nombre")) & ": debe " & ImpresorTicket.Dinero(saldo) &
                                                " y su límite es " & ImpresorTicket.Dinero(limite) & " (le quedan " & ImpresorTicket.Dinero(Math.Max(0D, limite - saldo)) & ").")
        End If
        Anotar(cn, tx, clienteCodigo, Cargo, monto, venta, "Venta " & venta.ToString("000000"), "", turno)
    End Sub

    ''' <summary>Resta de la cuenta lo que se anuló o devolvió de una venta al crédito.</summary>
    Friend Sub DescontarEn(cn As MySqlConnection, tx As MySqlTransaction, venta As Integer, monto As Decimal, tipo As String, referencia As String, turno As Integer)
        If monto <= 0D Then Return
        Dim c As DataTable = BD.ConsultarEn(cn, tx, "SELECT cliente_codigo FROM cuenta_cliente WHERE venta_id = @v AND tipo = 'Cargo' LIMIT 1", "@v", venta)
        If c.Rows.Count = 0 Then Return
        Anotar(cn, tx, Convert.ToString(c.Rows(0)("cliente_codigo")), tipo, -monto, venta, referencia, "", turno)
    End Sub

    Private Sub Anotar(cn As MySqlConnection, tx As MySqlTransaction, cliente As String, tipo As String, monto As Decimal, venta As Integer,
                       referencia As String, metodo As String, turno As Integer)
        BD.EjecutarEn(cn, tx,
            "INSERT INTO cuenta_cliente (cliente_codigo, fecha, tipo, monto, venta_id, referencia, metodo, usuario, turno_id) " &
            "VALUES (@c, NOW(), @t, @m, @v, @r, @mp, @u, @turno)",
            "@c", cliente, "@t", tipo, "@m", monto, "@v", If(venta > 0, CObj(venta), CObj(DBNull.Value)), "@r", Proveedores.Corto(referencia, 120),
            "@mp", metodo, "@u", Seguridad.UsuarioActual, "@turno", If(turno > 0, CObj(turno), CObj(DBNull.Value)))
    End Sub

    ''' <summary>
    ''' Registra un abono del cliente. En efectivo, entra a la caja abierta de esta computadora
    ''' (cuenta en el corte); con tarjeta o transferencia, solo baja el saldo. No se abona más de lo
    ''' que debe. Devuelve el saldo que queda.
    ''' </summary>
    Public Function Abonar(clienteCodigo As String, monto As Decimal, metodo As String, Optional referencia As String = "") As Decimal
        Seguridad.Exigir(Permiso.Vender, "recibir abonos")
        monto = Math.Round(monto, 2, MidpointRounding.AwayFromZero)
        If monto <= 0D Then Throw New ArgumentException("El abono debe ser mayor que cero.")
        Dim forma As String = Ventas.MetodosPago.FirstOrDefault(Function(m) String.Equals(m, metodo, StringComparison.OrdinalIgnoreCase))
        If forma Is Nothing Then Throw New ArgumentException("Forma de pago desconocida: " & metodo)
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    BD.ExigirVersionEn(cn, tx)
                    Dim c As DataTable = BD.ConsultarEn(cn, tx, "SELECT nombre FROM clientes WHERE codigo = @c FOR UPDATE", "@c", clienteCodigo)
                    If c.Rows.Count = 0 Then Throw New InvalidOperationException("El cliente no existe.")
                    Dim nombre As String = Convert.ToString(c.Rows(0)("nombre"))
                    Dim saldo As Decimal = Convert.ToDecimal(BD.ConsultarEn(cn, tx,
                        "SELECT COALESCE(SUM(monto), 0) AS s FROM cuenta_cliente WHERE cliente_codigo = @c", "@c", clienteCodigo).Rows(0)("s"))
                    If monto > saldo Then
                        Throw New InvalidOperationException(nombre & " debe " & ImpresorTicket.Dinero(Math.Max(0D, saldo)) & ": no se puede abonar más.")
                    End If
                    Dim turno As Integer = 0
                    If forma = "Efectivo" Then
                        turno = Caja.TurnoAbiertoEn(cn, tx, False)
                        If turno = 0 Then Throw New InvalidOperationException("Para recibir un abono en efectivo, abra la caja.")
                        BD.EjecutarEn(cn, tx,
                            "INSERT INTO movimientos_caja (turno_id, fecha, tipo, monto, concepto, usuario) VALUES (@t, NOW(), 'Entrada', @m, @c, @u)",
                            "@t", turno, "@m", monto, "@c", Proveedores.Corto("Abono de " & nombre, 120), "@u", Seguridad.UsuarioActual)
                    End If
                    Anotar(cn, tx, clienteCodigo, Abono, -monto, 0, If(String.IsNullOrWhiteSpace(referencia), "Abono", referencia.Trim()), forma, turno)
                    tx.Commit()
                    Return saldo - monto
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Function

    ''' <summary>Movimientos de la cuenta del cliente, con el saldo después de cada uno.</summary>
    Public Function EstadoDeCuenta(clienteCodigo As String) As DataTable
        Dim t As DataTable = BD.Consultar(
            "SELECT fecha AS 'Fecha', tipo AS 'Movimiento', referencia AS 'Referencia', metodo AS 'Forma', " &
            "IF(monto > 0, monto, NULL) AS 'Cargo', IF(monto < 0, -monto, NULL) AS 'Abono' " &
            "FROM cuenta_cliente WHERE cliente_codigo = @c ORDER BY fecha, id", "@c", clienteCodigo)
        t.Columns.Add("Saldo", GetType(Decimal))
        Dim saldo As Decimal = 0D
        For Each f As DataRow In t.Rows
            If Not f.IsNull("Cargo") Then saldo += Convert.ToDecimal(f("Cargo"))
            If Not f.IsNull("Abono") Then saldo -= Convert.ToDecimal(f("Abono"))
            f("Saldo") = saldo
        Next
        Return t
    End Function

    ''' <summary>
    ''' Cuentas por cobrar con la antigüedad del saldo: lo pagado cubre primero los cargos más viejos
    ''' y lo que queda se reparte por días desde cada cargo (0–30, 31–60, 61–90, más de 90).
    ''' </summary>
    Public Function Antiguedad(Optional hoy As Date? = Nothing) As DataTable
        Dim dia As Date = If(hoy, DateTime.Today)
        Dim t As New DataTable("Cuentas por cobrar")
        For Each c As String In {"Código", "Cliente", "Límite", "Saldo", "0 a 30 días", "31 a 60 días", "61 a 90 días", "Más de 90 días"}
            t.Columns.Add(c, If(c = "Código" OrElse c = "Cliente", GetType(String), GetType(Decimal)))
        Next
        Dim movimientos As DataTable = BD.Consultar(
            "SELECT m.cliente_codigo, m.fecha, m.monto FROM cuenta_cliente m ORDER BY m.cliente_codigo, m.fecha, m.id")
        Dim clientes As New Dictionary(Of String, DataRow)(StringComparer.OrdinalIgnoreCase)
        For Each f As DataRow In BD.Consultar("SELECT codigo, nombre, limite_credito FROM clientes").Rows
            clientes(Convert.ToString(f("codigo"))) = f
        Next
        For Each grupo In movimientos.Rows.Cast(Of DataRow)().GroupBy(Function(f) Convert.ToString(f("cliente_codigo")), StringComparer.OrdinalIgnoreCase)
            Dim cargos As New List(Of KeyValuePair(Of Date, Decimal))()
            Dim pagado As Decimal = 0D
            For Each m As DataRow In grupo
                Dim monto As Decimal = Convert.ToDecimal(m("monto"))
                If monto > 0D Then cargos.Add(New KeyValuePair(Of Date, Decimal)(Convert.ToDateTime(m("fecha")), monto)) Else pagado -= monto
            Next
            Dim saldo As Decimal = cargos.Sum(Function(x) x.Value) - pagado
            If saldo <= 0D Then Continue For
            Dim tramos(3) As Decimal
            For Each cg In cargos
                Dim cubierto As Decimal = Math.Min(pagado, cg.Value)
                pagado -= cubierto
                Dim pendiente As Decimal = cg.Value - cubierto
                If pendiente <= 0D Then Continue For
                Dim dias As Integer = CInt((dia - cg.Key.Date).TotalDays)
                tramos(If(dias <= 30, 0, If(dias <= 60, 1, If(dias <= 90, 2, 3)))) += pendiente
            Next
            Dim cli As DataRow = Nothing
            clientes.TryGetValue(grupo.Key, cli)
            t.Rows.Add(grupo.Key, If(cli Is Nothing, "", Convert.ToString(cli("nombre"))),
                       If(cli Is Nothing, 0D, Convert.ToDecimal(cli("limite_credito"))), saldo, tramos(0), tramos(1), tramos(2), tramos(3))
        Next
        Dim v As DataView = t.DefaultView
        v.Sort = "Saldo DESC"
        Return v.ToTable()
    End Function

End Module
