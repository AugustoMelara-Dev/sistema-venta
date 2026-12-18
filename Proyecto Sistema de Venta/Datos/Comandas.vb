Imports MySqlConnector

''' <summary>Un renglón de una comanda: lo que pidió la mesa y cuánto ya se mandó a preparar.</summary>
Public Class LineaComanda
    Public Id As Integer
    Public Codigo As String = ""
    Public Descripcion As String = ""
    Public Cantidad As Decimal
    ''' <summary>Cuánto ya salió impreso en la cocina o el bar.</summary>
    Public Enviado As Decimal
    ''' <summary>Indicación para la cocina ("sin cebolla", "término medio").</summary>
    Public Nota As String = ""
    ''' <summary>Dónde se prepara ("Cocina", "Bar") o "" si no se manda a preparar.</summary>
    Public Estacion As String = ""
    ''' <summary>Precio actual del producto (solo para mostrar la cuenta).</summary>
    Public Precio As Decimal
    Public Impuesto As String = ""

    ''' <summary>Lo que falta mandar: positivo = preparar; negativo = ya no lo preparen.</summary>
    Public ReadOnly Property PorEnviar As Decimal
        Get
            Return Cantidad - Enviado
        End Get
    End Property
End Class

''' <summary>La cuenta abierta de una mesa.</summary>
Public Class Comanda
    Public Id As Integer
    Public MesaId As Integer
    Public Mesa As String = ""
    Public Mesero As String = ""
    Public Personas As Integer
    Public Abierta As DateTime
    Public Estado As String = ""
    Public Lineas As New List(Of LineaComanda)()

    ''' <summary>Suma de lo pedido a los precios de hoy (la venta lo vuelve a calcular al cobrar).</summary>
    Public ReadOnly Property Total As Decimal
        Get
            Return Lineas.Sum(Function(l) TotalesVenta.Redondear(l.Cantidad * l.Precio))
        End Get
    End Property
End Class

''' <summary>
''' Restaurante: mesas, la comanda abierta de cada mesa y lo que se manda a preparar a la cocina
''' o al bar. Al cobrar, la comanda pasa a la caja como una venta normal y se cierra en la misma
''' transacción que guarda la venta (así no se cobra dos veces).
''' </summary>
Public Module Comandas

    Public Const Abierta As String = "Abierta"
    Public Const Cobrada As String = "Cobrada"
    Public Const Cancelada As String = "Cancelada"
    ''' <summary>Dónde se preparan los productos, según su categoría.</summary>
    Public ReadOnly Estaciones As String() = {"Cocina", "Bar"}

    ''' <summary>True si la tienda usa mesas (Configuración → Restaurante).</summary>
    Public Function Activo() As Boolean
        Return Fiscal.LeerAjuste("restaurante.activo", "0") = "1"
    End Function

    Public Sub Activar(activar As Boolean)
        Seguridad.ExigirAdministrador("prender o apagar las mesas")
        BD.Ejecutar("INSERT INTO ajustes (clave, valor) VALUES ('restaurante.activo', @v) ON DUPLICATE KEY UPDATE valor = VALUES(valor)", "@v", If(activar, "1", "0"))
        Seguridad.Anotar("Restaurante", If(activar, "Mesas y comandas encendidas", "Mesas y comandas apagadas"), "")
    End Sub

    ' ------------------------------------------------------------------ Mesas

    ''' <summary>Mesas con su comanda abierta (si hay), lo que suma y si hay algo sin mandar a preparar.</summary>
    Public Function Mesas() As DataTable
        Return BD.Consultar(
            "SELECT m.id, m.nombre, m.area, c.id AS comanda_id, c.mesero, c.abierta, c.personas, " &
            "IFNULL((SELECT SUM(ROUND(d.cantidad * p.precio, 2)) FROM detalle_comanda d JOIN productos p ON p.codigo = d.producto_codigo WHERE d.comanda_id = c.id), 0) AS total, " &
            "IFNULL((SELECT COUNT(*) FROM detalle_comanda d WHERE d.comanda_id = c.id AND d.cantidad <> d.enviado AND d.estacion <> ''), 0) AS sin_enviar " &
            "FROM mesas m LEFT JOIN comandas c ON c.mesa_id = m.id AND c.estado = 'Abierta' " &
            "WHERE m.activo = 1 ORDER BY m.area, m.orden, m.nombre")
    End Function

    ''' <summary>Crea (id = 0) o renombra una mesa. Devuelve su id.</summary>
    Public Function GuardarMesa(id As Integer, nombre As String, area As String) As Integer
        Seguridad.Exigir(Permiso.Inventario, "manejar las mesas")
        nombre = If(nombre, "").Trim()
        area = If(area, "").Trim()
        If nombre = "" Then Throw New ArgumentException("Escriba el nombre de la mesa (por ejemplo: Mesa 1, Barra 2, Terraza 3).")
        If nombre.Length > 40 OrElse area.Length > 40 Then Throw New ArgumentException("El nombre y el área llevan hasta 40 letras.")
        If BD.Consultar("SELECT 1 FROM mesas WHERE nombre = @n AND activo = 1 AND id <> @id", "@n", nombre, "@id", id).Rows.Count > 0 Then
            Throw New InvalidOperationException("Ya hay una mesa llamada """ & nombre & """.")
        End If
        If id = 0 Then
            Dim orden As Integer = Convert.ToInt32(BD.Escalar("SELECT IFNULL(MAX(orden), 0) + 1 FROM mesas"))
            BD.Ejecutar("INSERT INTO mesas (nombre, area, orden) VALUES (@n, @a, @o)", "@n", nombre, "@a", area, "@o", orden)
            Return Convert.ToInt32(BD.Escalar("SELECT MAX(id) FROM mesas WHERE nombre = @n", "@n", nombre))
        End If
        If BD.Ejecutar("UPDATE mesas SET nombre = @n, area = @a WHERE id = @id AND activo = 1", "@n", nombre, "@a", area, "@id", id) = 0 AndAlso
           BD.Consultar("SELECT 1 FROM mesas WHERE id = @id AND activo = 1", "@id", id).Rows.Count = 0 Then
            Throw New InvalidOperationException("La mesa ya no existe.")
        End If
        Return id
    End Function

    ''' <summary>Quita una mesa (si no tiene una cuenta abierta). Sus comandas viejas se conservan.</summary>
    Public Sub EliminarMesa(id As Integer)
        Seguridad.Exigir(Permiso.Inventario, "manejar las mesas")
        If BD.Consultar("SELECT 1 FROM comandas WHERE mesa_id = @id AND estado = 'Abierta'", "@id", id).Rows.Count > 0 Then
            Throw New InvalidOperationException("La mesa tiene una cuenta abierta: cóbrela o cancélela primero.")
        End If
        BD.Ejecutar("UPDATE mesas SET activo = 0 WHERE id = @id", "@id", id)
    End Sub

    ''' <summary>Categorías de productos con la estación donde se preparan.</summary>
    Public Function EstacionesPorCategoria() As DataTable
        Return BD.Consultar("SELECT codigo, nombre AS 'Categoría', estacion AS 'Se prepara en' FROM genero ORDER BY nombre")
    End Function

    ''' <summary>Dice dónde se preparan los productos de una categoría ("" = no se mandan a preparar).</summary>
    Public Sub PonerEstacion(categoriaCodigo As String, estacion As String)
        Seguridad.Exigir(Permiso.Inventario, "decir dónde se prepara cada categoría")
        estacion = If(estacion, "").Trim()
        If estacion <> "" AndAlso Not Estaciones.Contains(estacion) Then Throw New ArgumentException("La estación es Cocina, Bar o ninguna.")
        BD.Ejecutar("UPDATE genero SET estacion = @e WHERE codigo = @c", "@e", estacion, "@c", categoriaCodigo)
    End Sub

    ' ------------------------------------------------------------------ Comandas

    ''' <summary>
    ''' Abre la cuenta de una mesa (o devuelve la que ya está abierta: dos meseros no abren dos
    ''' cuentas en la misma mesa).
    ''' </summary>
    Public Function Abrir(mesaId As Integer, Optional personas As Integer = 0) As Integer
        Seguridad.Exigir(Permiso.Vender, "abrir mesas")
        If personas < 0 OrElse personas > 999 Then Throw New ArgumentException("Revise cuántas personas hay en la mesa.")
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    If BD.ConsultarEn(cn, tx, "SELECT id FROM mesas WHERE id = @m AND activo = 1 FOR UPDATE", "@m", mesaId).Rows.Count = 0 Then
                        Throw New InvalidOperationException("La mesa ya no existe.")
                    End If
                    Dim ya As DataTable = BD.ConsultarEn(cn, tx, "SELECT id FROM comandas WHERE mesa_id = @m AND estado = 'Abierta'", "@m", mesaId)
                    Dim id As Integer
                    If ya.Rows.Count > 0 Then
                        id = Convert.ToInt32(ya.Rows(0)(0))
                    Else
                        BD.EjecutarEn(cn, tx, "INSERT INTO comandas (mesa_id, estado, abierta, mesero, personas) VALUES (@m, 'Abierta', NOW(), @u, @p)",
                                      "@m", mesaId, "@u", Seguridad.UsuarioActual, "@p", personas)
                        id = Convert.ToInt32(BD.ConsultarEn(cn, tx, "SELECT LAST_INSERT_ID()").Rows(0)(0))
                    End If
                    tx.Commit()
                    Return id
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Function

    Public Function Cargar(id As Integer) As Comanda
        Dim t As DataTable = BD.Consultar(
            "SELECT c.id, c.mesa_id, m.nombre, c.mesero, c.personas, c.abierta, c.estado FROM comandas c JOIN mesas m ON m.id = c.mesa_id WHERE c.id = @id", "@id", id)
        If t.Rows.Count = 0 Then Return Nothing
        Dim f As DataRow = t.Rows(0)
        Dim c As New Comanda() With {.Id = id, .MesaId = Convert.ToInt32(f("mesa_id")), .Mesa = Convert.ToString(f("nombre")), .Mesero = Convert.ToString(f("mesero")),
                                     .Personas = Convert.ToInt32(f("personas")), .Abierta = Convert.ToDateTime(f("abierta")), .Estado = Convert.ToString(f("estado"))}
        For Each d As DataRow In BD.Consultar(
            "SELECT d.id, d.producto_codigo, d.descripcion, d.cantidad, d.enviado, d.nota, d.estacion, IFNULL(p.precio, 0) AS precio, IFNULL(p.impuesto, '') AS impuesto " &
            "FROM detalle_comanda d LEFT JOIN productos p ON p.codigo = d.producto_codigo WHERE d.comanda_id = @id ORDER BY d.id", "@id", id).Rows
            c.Lineas.Add(New LineaComanda() With {.Id = Convert.ToInt32(d("id")), .Codigo = Convert.ToString(d("producto_codigo")),
                                                  .Descripcion = Convert.ToString(d("descripcion")), .Cantidad = Convert.ToDecimal(d("cantidad")),
                                                  .Enviado = Convert.ToDecimal(d("enviado")), .Nota = Convert.ToString(d("nota")),
                                                  .Estacion = Convert.ToString(d("estacion")), .Precio = Convert.ToDecimal(d("precio")),
                                                  .Impuesto = Convert.ToString(d("impuesto"))})
        Next
        Return c
    End Function

    ''' <summary>Revisa que la comanda siga abierta (dentro de la transacción, bloqueándola).</summary>
    Private Sub ExigirAbiertaEn(cn As MySqlConnection, tx As MySqlTransaction, comandaId As Integer)
        Dim t As DataTable = BD.ConsultarEn(cn, tx, "SELECT estado FROM comandas WHERE id = @id FOR UPDATE", "@id", comandaId)
        If t.Rows.Count = 0 Then Throw New InvalidOperationException("La cuenta ya no existe.")
        If Convert.ToString(t.Rows(0)(0)) <> Abierta Then Throw New InvalidOperationException("Esta cuenta ya se " & Convert.ToString(t.Rows(0)(0)).ToLowerInvariant() & ".")
    End Sub

    ''' <summary>
    ''' Agrega un producto a la comanda. Si ya está con la misma indicación y todavía no se mandó
    ''' a preparar, suma la cantidad en ese renglón.
    ''' </summary>
    Public Sub Agregar(comandaId As Integer, codigo As String, cantidad As Decimal, Optional nota As String = "")
        Seguridad.Exigir(Permiso.Vender, "tomar pedidos")
        nota = If(nota, "").Trim()
        If nota.Length > 120 Then Throw New ArgumentException("La indicación para la cocina lleva hasta 120 letras.")
        If cantidad <= 0D OrElse Not Cantidades.Valida(cantidad) Then Throw New ArgumentException("La cantidad debe ser mayor que cero.")
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    ExigirAbiertaEn(cn, tx, comandaId)
                    Dim p As DataTable = BD.ConsultarEn(cn, tx, "SELECT codigo, descripcion, genero, fraccionable, usa_series FROM productos WHERE (codigo = @c OR codigo_barras = @c) AND activo = 1", "@c", If(codigo, "").Trim())
                    If p.Rows.Count = 0 Then Throw New InvalidOperationException("No existe el producto " & codigo & ".")
                    Dim f As DataRow = p.Rows(0)
                    If Not Convert.ToBoolean(f("fraccionable")) AndAlso Not Cantidades.EsEntera(cantidad) Then
                        Throw New ArgumentException(Convert.ToString(f("descripcion")) & " va por unidades enteras.")
                    End If
                    codigo = Convert.ToString(f("codigo"))
                    Dim est As DataTable = BD.ConsultarEn(cn, tx, "SELECT estacion FROM genero WHERE nombre = @g", "@g", Convert.ToString(f("genero")))
                    Dim estacion As String = If(est.Rows.Count = 0, "", Convert.ToString(est.Rows(0)(0)))
                    Dim igual As DataTable = BD.ConsultarEn(cn, tx,
                        "SELECT id FROM detalle_comanda WHERE comanda_id = @c AND producto_codigo = @p AND nota = @n AND enviado = 0 ORDER BY id DESC LIMIT 1",
                        "@c", comandaId, "@p", codigo, "@n", nota)
                    If igual.Rows.Count > 0 Then
                        BD.EjecutarEn(cn, tx, "UPDATE detalle_comanda SET cantidad = cantidad + @q WHERE id = @id", "@q", cantidad, "@id", igual.Rows(0)(0))
                    Else
                        BD.EjecutarEn(cn, tx,
                            "INSERT INTO detalle_comanda (comanda_id, producto_codigo, descripcion, cantidad, enviado, nota, estacion, agregado, usuario) " &
                            "VALUES (@c, @p, @d, @q, 0, @n, @e, NOW(), @u)",
                            "@c", comandaId, "@p", codigo, "@d", Convert.ToString(f("descripcion")), "@q", cantidad, "@n", nota, "@e", estacion, "@u", Seguridad.UsuarioActual)
                    End If
                    tx.Commit()
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Sub

    ''' <summary>
    ''' Cambia la cantidad de un renglón. Bajar lo que ya se mandó a preparar necesita el permiso
    ''' de anular (o la autorización de un supervisor) y la cocina recibe el aviso al mandar.
    ''' </summary>
    Public Sub CambiarCantidad(lineaId As Integer, cantidad As Decimal, Optional autorizacion As Autorizacion = Nothing)
        Seguridad.Exigir(Permiso.Vender, "tomar pedidos")
        If cantidad < 0D OrElse Not Cantidades.Valida(cantidad) Then Throw New ArgumentException("Revise la cantidad.")
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    Dim t As DataTable = BD.ConsultarEn(cn, tx,
                        "SELECT d.comanda_id, d.enviado, d.descripcion, d.cantidad, p.fraccionable FROM detalle_comanda d LEFT JOIN productos p ON p.codigo = d.producto_codigo WHERE d.id = @id",
                        "@id", lineaId)
                    If t.Rows.Count = 0 Then Throw New InvalidOperationException("Ese renglón ya no está en la cuenta.")
                    Dim f As DataRow = t.Rows(0)
                    ExigirAbiertaEn(cn, tx, Convert.ToInt32(f("comanda_id")))
                    If Not f.IsNull("fraccionable") AndAlso Not Convert.ToBoolean(f("fraccionable")) AndAlso Not Cantidades.EsEntera(cantidad) Then
                        Throw New ArgumentException(Convert.ToString(f("descripcion")) & " va por unidades enteras.")
                    End If
                    Dim enviado As Decimal = Convert.ToDecimal(f("enviado"))
                    If cantidad < enviado Then
                        Dim quien As String = Seguridad.QuienAutoriza(Seguridad.AccionQuitarLinea, autorizacion)
                        Seguridad.AnotarEn(cn, tx, "Comanda", "Cuenta " & Convert.ToString(f("comanda_id")) & ": " & Convert.ToString(f("descripcion")) & " de " &
                                           Cantidades.Texto(Convert.ToDecimal(f("cantidad"))) & " a " & Cantidades.Texto(cantidad) & " (ya se había mandado a preparar)", quien)
                    End If
                    If cantidad = 0D AndAlso enviado = 0D Then
                        BD.EjecutarEn(cn, tx, "DELETE FROM detalle_comanda WHERE id = @id", "@id", lineaId)
                    Else
                        ' Si ya se mandó, el renglón queda (aunque sea en 0) para avisarle a la cocina.
                        BD.EjecutarEn(cn, tx, "UPDATE detalle_comanda SET cantidad = @q WHERE id = @id", "@q", cantidad, "@id", lineaId)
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

    ''' <summary>
    ''' Lo que falta mandar a cada estación (solo los productos que se preparan). Se imprime y
    ''' después se marca con <see cref="MarcarEnviado"/>, así un papel que no salió se vuelve a
    ''' mandar en vez de perderse.
    ''' </summary>
    Public Function PorEnviar(comandaId As Integer) As Dictionary(Of String, List(Of LineaComanda))
        Dim r As New Dictionary(Of String, List(Of LineaComanda))(StringComparer.OrdinalIgnoreCase)
        Dim c As Comanda = Cargar(comandaId)
        If c Is Nothing Then Return r
        For Each l As LineaComanda In c.Lineas
            If l.Estacion = "" OrElse l.PorEnviar = 0D Then Continue For
            If Not r.ContainsKey(l.Estacion) Then r(l.Estacion) = New List(Of LineaComanda)()
            r(l.Estacion).Add(l)
        Next
        Return r
    End Function

    ''' <summary>Anota que los renglones ya salieron impresos con esa cantidad (los que quedaron en 0 se borran).</summary>
    Public Sub MarcarEnviado(lineas As IEnumerable(Of LineaComanda))
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    For Each l As LineaComanda In lineas
                        BD.EjecutarEn(cn, tx, "UPDATE detalle_comanda SET enviado = @q WHERE id = @id", "@q", l.Cantidad, "@id", l.Id)
                        BD.EjecutarEn(cn, tx, "DELETE FROM detalle_comanda WHERE id = @id AND cantidad = 0 AND enviado = 0", "@id", l.Id)
                    Next
                    tx.Commit()
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Sub

    ''' <summary>El papel para la cocina o el bar: mesa, mesero, hora y lo que hay que preparar (o ya no).</summary>
    Public Function Componer(c As Comanda, estacion As String, lineas As IEnumerable(Of LineaComanda)) As List(Of RenglonTicket)
        Dim col As Integer = AppConfig.Columnas
        Dim r As New List(Of RenglonTicket)()
        r.Add(New RenglonTicket(ImpresorTicket.Centrar(estacion.ToUpperInvariant(), col \ 2), True, True))
        r.Add(New RenglonTicket(ImpresorTicket.Centrar(c.Mesa, col \ 2), True, True))
        r.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Cuenta " & c.Id, DateTime.Now.ToString("HH:mm"), col)))
        r.Add(New RenglonTicket("Mesero: " & Seguridad.UsuarioActual))
        r.Add(New RenglonTicket(New String("-"c, col)))
        For Each l As LineaComanda In lineas
            Dim n As Decimal = l.PorEnviar
            If n > 0D Then
                r.Add(New RenglonTicket(Cantidades.Texto(n) & " x " & l.Descripcion, True))
            Else
                r.Add(New RenglonTicket("YA NO: " & Cantidades.Texto(-n) & " x " & l.Descripcion, True))
            End If
            If l.Nota <> "" Then r.Add(New RenglonTicket("   * " & l.Nota))
        Next
        r.Add(New RenglonTicket(New String("-"c, col)))
        r.Add(New RenglonTicket(""))
        Return r
    End Function

    ''' <summary>Pre-cuenta para la mesa (no es factura): lo pedido y el total a pagar.</summary>
    Public Function PreCuenta(c As Comanda, totales As TotalesVenta) As List(Of RenglonTicket)
        Dim col As Integer = AppConfig.Columnas
        Dim r As New List(Of RenglonTicket)()
        ' El mismo encabezado que los demás documentos: logo, nombre, dirección, teléfono y RTN.
        ImpresorTicket.AgregarEncabezado(r, col)
        r.Add(New RenglonTicket(ImpresorTicket.Centrar("CUENTA - " & c.Mesa, col), True))
        r.Add(New RenglonTicket(ImpresorTicket.Centrar("No es factura", col)))
        r.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Cuenta " & c.Id, DateTime.Now.ToString("dd/MM/yyyy HH:mm"), col)))
        r.Add(New RenglonTicket(New String("-"c, col)))
        For Each l As LineaComanda In c.Lineas.Where(Function(x) x.Cantidad > 0D)
            r.Add(New RenglonTicket(l.Descripcion))
            r.Add(New RenglonTicket(ImpresorTicket.DosColumnas("  " & Cantidades.Texto(l.Cantidad) & " x " & l.Precio.ToString("N2"),
                                                               TotalesVenta.Redondear(l.Cantidad * l.Precio).ToString("N2"), col)))
        Next
        r.Add(New RenglonTicket(New String("-"c, col)))
        If totales IsNot Nothing Then
            r.Add(New RenglonTicket(ImpresorTicket.DosColumnas("Subtotal:", ImpresorTicket.Dinero(totales.Subtotal), col)))
            If totales.Impuesto > 0D Then r.Add(New RenglonTicket(ImpresorTicket.DosColumnas("ISV:", ImpresorTicket.Dinero(totales.Impuesto), col)))
            r.Add(New RenglonTicket(ImpresorTicket.DosColumnas("TOTAL:", ImpresorTicket.Dinero(totales.Total), col), True))
        End If
        r.Add(New RenglonTicket(""))
        Return r
    End Function

    ''' <summary>Pasa la cuenta a otra mesa libre.</summary>
    Public Sub CambiarMesa(comandaId As Integer, mesaId As Integer)
        Seguridad.Exigir(Permiso.Vender, "cambiar de mesa")
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    If BD.ConsultarEn(cn, tx, "SELECT id FROM mesas WHERE id = @m AND activo = 1 FOR UPDATE", "@m", mesaId).Rows.Count = 0 Then
                        Throw New InvalidOperationException("La mesa ya no existe.")
                    End If
                    ExigirAbiertaEn(cn, tx, comandaId)
                    If BD.ConsultarEn(cn, tx, "SELECT 1 FROM comandas WHERE mesa_id = @m AND estado = 'Abierta' AND id <> @c", "@m", mesaId, "@c", comandaId).Rows.Count > 0 Then
                        Throw New InvalidOperationException("Esa mesa ya tiene una cuenta abierta.")
                    End If
                    BD.EjecutarEn(cn, tx, "UPDATE comandas SET mesa_id = @m WHERE id = @c", "@m", mesaId, "@c", comandaId)
                    tx.Commit()
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Sub

    ''' <summary>
    ''' Cancela la cuenta (la mesa se fue sin pedir, o fue un error). Si ya se mandó algo a
    ''' preparar hace falta el permiso de anular o la autorización de un supervisor; queda en la bitácora.
    ''' </summary>
    Public Sub Cancelar(comandaId As Integer, motivo As String, Optional autorizacion As Autorizacion = Nothing)
        Seguridad.Exigir(Permiso.Vender, "cancelar cuentas")
        motivo = If(motivo, "").Trim()
        If motivo = "" Then Throw New ArgumentException("Escriba por qué se cancela la cuenta.")
        If motivo.Length > 200 Then motivo = motivo.Substring(0, 200)
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    ExigirAbiertaEn(cn, tx, comandaId)
                    Dim enviado As Decimal = Convert.ToDecimal(BD.ConsultarEn(cn, tx, "SELECT IFNULL(SUM(enviado), 0) FROM detalle_comanda WHERE comanda_id = @c", "@c", comandaId).Rows(0)(0))
                    Dim quien As String = ""
                    If enviado > 0D Then quien = Seguridad.QuienAutoriza(Seguridad.AccionQuitarLinea, autorizacion)
                    BD.EjecutarEn(cn, tx, "UPDATE comandas SET estado = 'Cancelada', cerrada = NOW(), motivo = @m WHERE id = @c", "@m", motivo, "@c", comandaId)
                    Seguridad.AnotarEn(cn, tx, "Comanda cancelada", "Cuenta " & comandaId & ": " & motivo, quien)
                    tx.Commit()
                    Seguridad.Gastar(autorizacion)
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Sub

    ''' <summary>Productos y cantidades para pasar la cuenta a la caja (sin los renglones en 0).</summary>
    Public Function ParaCobrar(c As Comanda) As List(Of KeyValuePair(Of String, Decimal))
        Return c.Lineas.Where(Function(l) l.Cantidad > 0D).GroupBy(Function(l) l.Codigo, StringComparer.OrdinalIgnoreCase).
            Select(Function(g) New KeyValuePair(Of String, Decimal)(g.First().Codigo, g.Sum(Function(l) l.Cantidad))).ToList()
    End Function

    ''' <summary>Cierra la cuenta con la venta que la cobró (en la transacción de la venta).</summary>
    Friend Sub CobrarEn(cn As MySqlConnection, tx As MySqlTransaction, comandaId As Integer, ventaId As Integer)
        If BD.EjecutarEn(cn, tx, "UPDATE comandas SET estado = 'Cobrada', venta_id = @v, cerrada = NOW() WHERE id = @c AND estado = 'Abierta'",
                         "@v", ventaId, "@c", comandaId) = 0 Then
            Throw New InvalidOperationException("La cuenta de esa mesa ya se cobró o se canceló en otra caja.")
        End If
    End Sub

End Module
