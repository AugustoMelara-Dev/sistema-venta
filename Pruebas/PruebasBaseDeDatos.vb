Imports Microsoft.VisualStudio.TestTools.UnitTesting
Imports Proyecto_Sistema_de_Venta

''' <summary>
''' Pruebas contra un MySQL de verdad, en una base temporal "sistema_venta_pruebas"
''' que se crea al empezar y se borra al terminar. Si no hay MySQL, quedan como
''' "no concluyentes" en lugar de fallar.
''' Conexión: variables de entorno SISTEMAVENTA_PRUEBAS_SERVIDOR, _PUERTO, _USUARIO y _CLAVE
''' (por omisión localhost, 3306, root y sin clave, como XAMPP).
''' </summary>
<TestClass>
Public Class PruebasBaseDeDatos

    Private Const BasePruebas As String = "sistema_venta_pruebas"
    Private Shared _hayMySql As Boolean
    Private Shared _motivo As String = ""

    Private Shared Function Variable(nombre As String, defecto As String) As String
        Dim v As String = Environment.GetEnvironmentVariable("SISTEMAVENTA_PRUEBAS_" & nombre)
        Return If(String.IsNullOrEmpty(v), defecto, v)
    End Function

    <ClassInitialize>
    Public Shared Sub Iniciar(contexto As TestContext)
        ' Todo esto cambia la configuración solo en memoria; config.ini no se toca.
        AppConfig.BdServidor = Variable("SERVIDOR", "localhost")
        AppConfig.BdPuerto = Integer.Parse(Variable("PUERTO", "3306"))
        AppConfig.BdUsuario = Variable("USUARIO", "root")
        AppConfig.BdClave = Variable("CLAVE", "")
        AppConfig.BdNombre = BasePruebas
        _carpetaCopias = IO.Path.Combine(IO.Path.GetTempPath(), "sistema_venta_pruebas_copias_" & Guid.NewGuid().ToString("N"))
        AppConfig.RespaldoCarpeta = _carpetaCopias
        Try
            BorrarBase()
            BD.AsegurarEsquema()
            ' Las ventas de prueba van sin facturación con el 15 % (ajuste común a todas las cajas).
            BD.Ejecutar("UPDATE ajustes SET valor = '15' WHERE clave = 'venta.impuesto'")
            BD.Ejecutar("UPDATE ajustes SET valor = '15' WHERE clave = 'venta.descuento'")
            Fiscal.Recargar()
            _sinUsuariosAlEmpezar = BD.FaltaPrimerUsuario()
            BD.CrearPrimerAdministrador("admin", ClaveAdmin, False)
            BD.Ejecutar("INSERT INTO usuarios (codigo, nombre, clave_hash, tipo) VALUES ('UR002', 'cajero', @h, 'Empleado')",
                        "@h", Seguridad.CrearHash("clave-del-cajero"))
            _hayMySql = True
        Catch ex As Exception
            _hayMySql = False
            _motivo = ex.Message
        End Try
    End Sub

    Private Const ClaveAdmin As String = "clave-de-prueba"
    Private Shared _sinUsuariosAlEmpezar As Boolean
    Private Shared _carpetaCopias As String = ""

    <ClassCleanup>
    Public Shared Sub Terminar()
        If _hayMySql Then BorrarBase()
        Try
            If IO.Directory.Exists(_carpetaCopias) Then IO.Directory.Delete(_carpetaCopias, True)
        Catch ex As IO.IOException
        End Try
    End Sub

    Private Shared Sub BorrarBase()
        ' Se conecta sin elegir base para poder borrarla.
        Using cn As New MySql.Data.MySqlClient.MySqlConnection(BD.CadenaConexion(False))
            cn.Open()
            Using cmd As New MySql.Data.MySqlClient.MySqlCommand("DROP DATABASE IF EXISTS `" & BasePruebas & "`", cn)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    <TestInitialize>
    Public Sub Preparar()
        If Not _hayMySql Then
            ' En el servidor de integración continua MySQL es obligatorio: ahí "sin MySQL" es un fallo.
            If Environment.GetEnvironmentVariable("SISTEMAVENTA_PRUEBAS_EXIGIR") = "1" Then Assert.Fail("No hay MySQL para las pruebas: " & _motivo)
            Assert.Inconclusive("No hay MySQL para las pruebas: " & _motivo)
        End If
        Seguridad.UsuarioActual = "admin"
        Seguridad.TipoActual = "Administrador"
        ' Sin caja abierta no se puede vender: cada prueba empieza con una.
        If Caja.TurnoAbiertoId() = 0 Then Caja.Abrir(0D)
    End Sub

    ' ------------------------------------------------------------------ ayudas

    Private Shared _siguiente As Integer = 0

    ''' <summary>Crea un producto nuevo (código único por prueba) con el stock indicado.</summary>
    Private Shared Function NuevoProducto(stock As Integer, Optional precio As Decimal = 100D) As String
        _siguiente += 1
        Dim codigo As String = "PRB" & _siguiente.ToString("000")
        BD.Ejecutar("INSERT INTO productos (codigo, descripcion, nombre, genero, precio, stock, stock_minimo) " &
                    "VALUES (@c, @d, @d, 'Accesorios', @p, @s, 0)", "@c", codigo, "@d", "Producto de prueba " & codigo, "@p", precio, "@s", stock)
        Return codigo
    End Function

    Private Shared Function Stock(codigo As String) As Integer
        Return Convert.ToInt32(BD.Escalar("SELECT stock FROM productos WHERE codigo = @c", "@c", codigo))
    End Function

    Private Shared Function Contar(sql As String, ParamArray parametros() As Object) As Long
        Return Convert.ToInt64(BD.Escalar(sql, parametros))
    End Function

    Private Shared Function Venta(codigo As String, cantidad As Integer, precio As Decimal) As DatosTicket
        Dim t As New DatosTicket() With {.Cajero = "admin", .ClienteNombre = "Consumidor final", .MetodoPago = "Efectivo"}
        t.Lineas.Add(New LineaVenta() With {.Codigo = codigo, .Descripcion = "Producto de prueba", .Cantidad = cantidad, .Precio = precio})
        Return Totalizar(t)
    End Function

    ''' <summary>Vuelve a calcular los totales (sin factura, 15 %) después de cambiar las líneas.</summary>
    Private Shared Function Totalizar(t As DatosTicket) As DatosTicket
        Dim tot As TotalesVenta = TotalesVenta.Calcular(t.Lineas, t.DescuentoPorc, 15D)
        t.Subtotal = tot.Subtotal
        t.Descuento = tot.Descuento
        t.Impuesto = tot.Impuesto
        t.ImpuestoPorc = 15D
        t.Total = tot.Total
        t.Recibido = tot.Total
        Return t
    End Function

    ' ------------------------------------------------------------------ esquema

    <TestMethod>
    Public Sub ElEsquemaSePuedeAplicarDosVeces()
        BD.AsegurarEsquema()
        Assert.AreEqual(1L, Contar("SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = @b AND TABLE_NAME = 'usuarios' AND COLUMN_NAME = 'bloqueado_hasta'", "@b", BasePruebas))
    End Sub

    <TestMethod>
    Public Sub UnaBaseNueva_NoTraeUsuariosConClavesConocidas()
        Assert.IsTrue(_sinUsuariosAlEmpezar, "Una base recién creada no debe traer usuarios.")
        Assert.AreEqual(1L, Contar("SELECT COUNT(*) FROM clientes WHERE codigo = 'CL001'"), "Consumidor final siempre existe.")
        For Each f As DataRow In BD.Consultar("SELECT clave_hash FROM usuarios").Rows
            Dim h As String = Convert.ToString(f("clave_hash"))
            For Each conocida As String In {"admin", "cajero", "1234", "123456"}
                Assert.IsFalse(Seguridad.VerificarClave(conocida, h))
            Next
        Next
    End Sub

    <TestMethod>
    Public Sub ElPrimerAdministrador_SoloSeCreaUnaVez()
        Assert.ThrowsException(Of InvalidOperationException)(Sub() BD.CrearPrimerAdministrador("otro", "otra-clave-larga", False))
        Assert.AreEqual(0L, Contar("SELECT COUNT(*) FROM usuarios WHERE nombre = 'otro'"))
        Assert.AreEqual(1L, Contar("SELECT COUNT(*) FROM usuarios WHERE nombre = 'admin' AND tipo = 'Administrador' AND cambiar_clave = 0"))
    End Sub

    <TestMethod>
    Public Sub ElPrimerAdministrador_ExigeUnaClaveLarga()
        Assert.ThrowsException(Of ArgumentException)(Sub() BD.CrearPrimerAdministrador("x", "corta", False))
    End Sub

    ' ------------------------------------------------------------------ ventas

    <TestMethod>
    Public Sub GuardarVenta_DescuentaStockYAnotaElKardex()
        Dim codigo As String = NuevoProducto(10)
        Dim numero As Integer = Ventas.Guardar(Venta(codigo, 3, 100D), "CL001")

        Assert.IsTrue(numero > 0)
        Assert.AreEqual(7, Stock(codigo))
        Assert.AreEqual(1L, Contar("SELECT COUNT(*) FROM movimientos_inventario WHERE producto_codigo = @c AND tipo = 'Venta' AND cantidad = -3 AND stock_resultante = 7", "@c", codigo))

        Dim guardada As DatosTicket = Ventas.Cargar(numero)
        Assert.AreEqual(345D, guardada.Total)
        Assert.AreEqual(1, guardada.Lineas.Count)
        Assert.AreEqual("Completada", guardada.Estado)
    End Sub

    <TestMethod>
    Public Sub SinStockSuficiente_NoSeGuardaNada()
        Dim conStock As String = NuevoProducto(5)
        Dim sinStock As String = NuevoProducto(1)
        Dim t As DatosTicket = Venta(conStock, 2, 100D)
        t.Lineas.Add(New LineaVenta() With {.Codigo = sinStock, .Descripcion = "Sin stock", .Cantidad = 2, .Precio = 100D})
        Dim ventasAntes As Long = Contar("SELECT COUNT(*) FROM ventas")

        Assert.ThrowsException(Of InvalidOperationException)(Sub() Ventas.Guardar(t, ""))

        ' La transacción se deshizo completa: ni la primera línea descontó stock.
        Assert.AreEqual(5, Stock(conStock))
        Assert.AreEqual(1, Stock(sinStock))
        Assert.AreEqual(ventasAntes, Contar("SELECT COUNT(*) FROM ventas"))
    End Sub

    <TestMethod>
    Public Sub DosVentas_TienenNumerosDistintos()
        Dim codigo As String = NuevoProducto(10)
        Dim a As Integer = Ventas.Guardar(Venta(codigo, 1, 100D), "")
        Dim b As Integer = Ventas.Guardar(Venta(codigo, 1, 100D), "")
        Assert.AreNotEqual(a, b)
    End Sub

    <TestMethod>
    Public Sub Anular_DevuelveElStockYNoSePuedeRepetir()
        Dim codigo As String = NuevoProducto(10)
        Dim numero As Integer = Ventas.Guardar(Venta(codigo, 4, 100D), "")

        Ventas.Anular(numero, "Prueba")

        Assert.AreEqual(10, Stock(codigo))
        Assert.AreEqual("Anulada", Ventas.Cargar(numero).Estado)
        Assert.AreEqual(1L, Contar("SELECT COUNT(*) FROM movimientos_inventario WHERE producto_codigo = @c AND tipo = 'Anulación' AND cantidad = 4", "@c", codigo))
        Assert.ThrowsException(Of InvalidOperationException)(Sub() Ventas.Anular(numero, "Otra vez"))
        Assert.AreEqual(10, Stock(codigo))
    End Sub

    ' ------------------------------------------------------------------ permisos

    <TestMethod>
    Public Sub UnEmpleado_NoPuedeAnular()
        Dim codigo As String = NuevoProducto(10)
        Dim numero As Integer = Ventas.Guardar(Venta(codigo, 2, 100D), "")
        Seguridad.UsuarioActual = "cajero"
        Seguridad.TipoActual = "Empleado"

        Assert.ThrowsException(Of UnauthorizedAccessException)(Sub() Ventas.Anular(numero, "Sin permiso"))
        Assert.AreEqual("Completada", Ventas.Cargar(numero).Estado)
        Assert.AreEqual(8, Stock(codigo))
    End Sub

    <TestMethod>
    Public Sub ElRolSeLeeDeLaBase_NoDeLaMemoria()
        ' Aunque en memoria diga "Administrador", en la base "cajero" es empleado.
        Seguridad.UsuarioActual = "cajero"
        Seguridad.TipoActual = "Administrador"
        Assert.ThrowsException(Of UnauthorizedAccessException)(Sub() Seguridad.ExigirAdministrador("probar"))
    End Sub

    <TestMethod>
    Public Sub UnAdministradorDesactivado_PierdeElPermiso()
        BD.Ejecutar("INSERT INTO usuarios (codigo, nombre, clave_hash, tipo, activo) VALUES ('PRB_A', 'admin_inactivo', 'x', 'Administrador', 0)")
        Seguridad.UsuarioActual = "admin_inactivo"
        Assert.ThrowsException(Of UnauthorizedAccessException)(Sub() Seguridad.ExigirAdministrador("probar"))
    End Sub

    <TestMethod>
    Public Sub UnEmpleado_PuedeRecibirMercaderiaPeroNoAjustar()
        Dim codigo As String = NuevoProducto(5)
        Seguridad.UsuarioActual = "cajero"

        Assert.AreEqual(8, Inventario.Mover(codigo, "Entrada", 3, "Compra"))
        Assert.ThrowsException(Of UnauthorizedAccessException)(Sub() Inventario.Mover(codigo, "Ajuste", -2, "Conteo"))
        Assert.AreEqual(8, Stock(codigo))
    End Sub

    <TestMethod>
    Public Sub UnAjuste_NoPuedeDejarStockNegativo()
        Dim codigo As String = NuevoProducto(2)
        Assert.ThrowsException(Of InvalidOperationException)(Sub() Inventario.Mover(codigo, "Ajuste", -3, "Conteo"))
        Assert.AreEqual(2, Stock(codigo))
    End Sub

    <TestMethod>
    Public Sub EditarUnProducto_NoCambiaElStock()
        Dim codigo As String = NuevoProducto(8)
        ' Mientras el administrador editaba (con 8 en pantalla), se vendieron 3.
        Ventas.Guardar(Venta(codigo, 3, 100D), "")
        Assert.IsTrue(Inventario.GuardarProducto(False, codigo, DBNull.Value, "Producto editado", "Editado", "Accesorios", 120D, 8, 2))

        Assert.AreEqual(5, Stock(codigo), "La venta hecha durante la edición no se deshace.")
        Assert.AreEqual(120D, Convert.ToDecimal(BD.Escalar("SELECT precio FROM productos WHERE codigo = @c", "@c", codigo)))
        Assert.AreEqual(0L, Contar("SELECT COUNT(*) FROM movimientos_inventario WHERE producto_codigo = @c AND tipo = 'Ajuste'", "@c", codigo))
    End Sub

    <TestMethod>
    Public Sub UnProductoNuevo_SuStockInicialQuedaComoEntrada()
        Dim codigo As String = "PRN" & Guid.NewGuid().ToString("N").Substring(0, 8)
        Assert.IsTrue(Inventario.GuardarProducto(True, codigo, DBNull.Value, "Nuevo", "Nuevo", "Accesorios", 10D, 7, 1))
        Assert.AreEqual(1L, Contar("SELECT COUNT(*) FROM movimientos_inventario WHERE producto_codigo = @c AND tipo = 'Entrada' AND cantidad = 7", "@c", codigo))
    End Sub

    <TestMethod>
    Public Sub AjustarPorConteo_SiElStockCambioMientrasSeContaba_NoAjusta()
        Dim codigo As String = NuevoProducto(8)
        Ventas.Guardar(Venta(codigo, 1, 100D), "")          ' se vendió uno mientras se contaba (se leyó 8)
        Assert.ThrowsException(Of InvalidOperationException)(Function() Inventario.AjustarA(codigo, 6, 8, "Conteo"))
        Assert.AreEqual(7, Stock(codigo))

        Assert.AreEqual(-1, Inventario.AjustarA(codigo, 6, 7, "Conteo"))
        Assert.AreEqual(6, Stock(codigo))
        Assert.AreEqual(1L, Contar("SELECT COUNT(*) FROM movimientos_inventario WHERE producto_codigo = @c AND tipo = 'Ajuste' AND cantidad = -1 AND stock_resultante = 6", "@c", codigo))
    End Sub

    <TestMethod>
    Public Sub UnaEntradaNegativa_SeRechaza()
        Dim codigo As String = NuevoProducto(5)
        Seguridad.UsuarioActual = "cajero"
        Seguridad.TipoActual = "Empleado"
        Assert.ThrowsException(Of ArgumentException)(Function() Inventario.Mover(codigo, "Entrada", -3, "Prueba"))
        Assert.AreEqual(5, Stock(codigo))
    End Sub

    <TestMethod>
    Public Sub EliminarUnProductoConVentas_LoDaDeBajaYLasDevolucionesFuncionan()
        Dim codigo As String = NuevoProducto(5)
        BD.Ejecutar("UPDATE productos SET codigo_barras = @b WHERE codigo = @c", "@b", "BAR" & codigo, "@c", codigo)
        Dim numero As Integer = Ventas.Guardar(Venta(codigo, 2, 100D), "")

        Assert.IsFalse(Inventario.EliminarProducto(codigo), "Con historial no se borra.")
        Assert.AreEqual(0L, Contar("SELECT activo FROM productos WHERE codigo = @c", "@c", codigo))
        Assert.AreEqual(0L, Contar("SELECT COUNT(*) FROM productos WHERE codigo_barras = @b", "@b", "BAR" & codigo), "El código de barras queda libre.")
        Assert.ThrowsException(Of InvalidOperationException)(Function() Ventas.Guardar(Venta(codigo, 1, 100D), ""), "Ya no se vende.")

        Ventas.Anular(numero, "Devolución")
        Assert.AreEqual(5, Stock(codigo), "La devolución regresa el stock aunque esté de baja.")

        Dim sinHistorial As String = "PRS" & Guid.NewGuid().ToString("N").Substring(0, 8)
        BD.Ejecutar("INSERT INTO productos (codigo, descripcion, precio, stock) VALUES (@c, 'Sin uso', 1, 0)", "@c", sinHistorial)
        Assert.IsTrue(Inventario.EliminarProducto(sinHistorial))
        Assert.AreEqual(0L, Contar("SELECT COUNT(*) FROM productos WHERE codigo = @c", "@c", sinHistorial))
    End Sub

    <TestMethod>
    Public Sub EditarUnProductoQueNoExiste_DevuelveFalse()
        Assert.IsFalse(Inventario.GuardarProducto(False, "NO_EXISTE", DBNull.Value, "x", "x", "Accesorios", 1D, 1, 0))
    End Sub

    ' ------------------------------------------------------------------ caja

    <TestMethod>
    Public Sub Caja_ElEsperadoSumaSoloElEfectivoDelTurno()
        If Caja.TurnoAbiertoId() > 0 Then Caja.Cerrar(0D, "Cierre previo de la prueba")
        Caja.Abrir(1000D)
        Dim codigo As String = NuevoProducto(10)
        Ventas.Guardar(Venta(codigo, 1, 100D), "")                ' 115 en efectivo
        Dim tarjeta As DatosTicket = Venta(codigo, 2, 100D)
        tarjeta.MetodoPago = "Tarjeta"
        Ventas.Guardar(tarjeta, "")                               ' 230 con tarjeta
        Caja.Movimiento("Salida", 50D, "Compra de bolsas")

        Dim r As ResumenTurno = Caja.Cerrar(1060D, "")
        Assert.AreEqual(115D, r.VentasEfectivo)
        Assert.AreEqual(230D, r.VentasTarjeta)
        Assert.AreEqual(1065D, r.Esperado)                        ' 1000 + 115 - 50
        Assert.AreEqual(0, Caja.TurnoAbiertoId())
    End Sub

    ' ------------------------------------------------------------------ concurrencia y reintentos

    ''' <summary>Corre la misma acción en varios hilos a la vez y devuelve cuántas terminaron bien.</summary>
    Private Shared Function EnParalelo(veces As Integer, accion As Action(Of Integer)) As Integer
        Dim bien As Integer = 0
        Dim inesperados As New Concurrent.ConcurrentBag(Of Exception)()
        Dim salida As New Threading.Barrier(veces)
        Dim hilos As New List(Of Threading.Thread)()
        For i As Integer = 0 To veces - 1
            Dim n As Integer = i
            Dim h As New Threading.Thread(Sub()
                                              salida.SignalAndWait()   ' todos arrancan juntos
                                              Try
                                                  accion(n)
                                                  Threading.Interlocked.Increment(bien)
                                              Catch ex As InvalidOperationException
                                                  ' Rechazo esperado (por ejemplo, ya no hay stock).
                                              Catch ex As Exception
                                                  inesperados.Add(ex)
                                              End Try
                                          End Sub)
            hilos.Add(h)
            h.Start()
        Next
        For Each h As Threading.Thread In hilos
            h.Join()
        Next
        If Not inesperados.IsEmpty Then Assert.Fail("Error inesperado en paralelo: " & inesperados.First().ToString())
        Return bien
    End Function

    <TestMethod>
    Public Sub VariasCajasVendenElUltimo_SoloUnaLoLogra()
        Dim codigo As String = NuevoProducto(1)
        Dim lograron As Integer = EnParalelo(6, Sub(n) Ventas.Guardar(Venta(codigo, 1, 100D), ""))

        Assert.AreEqual(1, lograron)
        Assert.AreEqual(0, Stock(codigo))
        Assert.AreEqual(1L, Contar("SELECT COUNT(*) FROM detalle_venta WHERE producto_codigo = @c", "@c", codigo))
        Assert.AreEqual(1L, Contar("SELECT COUNT(*) FROM movimientos_inventario WHERE producto_codigo = @c AND tipo = 'Venta'", "@c", codigo))
    End Sub

    <TestMethod>
    Public Sub MuchasVentasALaVez_ElStockCuadraConElKardex()
        Dim codigo As String = NuevoProducto(50, 10D)
        Dim lograron As Integer = EnParalelo(8, Sub(n) Ventas.Guardar(Venta(codigo, 3, 10D), ""))

        Assert.AreEqual(8, lograron)
        Assert.AreEqual(50 - 8 * 3, Stock(codigo))
        ' El último movimiento del kardex deja el mismo stock que tiene el producto.
        Assert.AreEqual(CLng(Stock(codigo)), Contar(
            "SELECT stock_resultante FROM movimientos_inventario WHERE producto_codigo = @c ORDER BY id DESC LIMIT 1", "@c", codigo))
        Assert.AreEqual(8L, Contar("SELECT COUNT(DISTINCT venta_id) FROM detalle_venta WHERE producto_codigo = @c", "@c", codigo))
    End Sub

    <TestMethod>
    Public Sub VariasCajasAbrenALaVez_SoloSeAbreUnTurno()
        If Caja.TurnoAbiertoId() > 0 Then Caja.Cerrar(0D, "Cierre previo de la prueba")
        Dim lograron As Integer = EnParalelo(6, Sub(n) Caja.Abrir(100D))

        Assert.AreEqual(1, lograron)
        Assert.AreEqual(1L, Contar("SELECT COUNT(*) FROM turnos_caja WHERE cerrado IS NULL"))
        Caja.Cerrar(100D, "")
    End Sub

    <TestMethod>
    Public Sub CerrarMientrasSeVende_ElCorteCuadraConLasVentasDelTurno()
        If Caja.TurnoAbiertoId() > 0 Then Caja.Cerrar(0D, "Cierre previo de la prueba")
        Dim turno As Integer = Caja.Abrir(0D)
        Dim codigo As String = NuevoProducto(100, 10D)
        Dim cierre As ResumenTurno = Nothing
        Dim lograron As Integer = EnParalelo(13, Sub(n)
                                                     If n = 6 Then
                                                         cierre = Caja.Cerrar(0D, "")
                                                     Else
                                                         Ventas.Guardar(Venta(codigo, 1, 10D), "")
                                                     End If
                                                 End Sub)
        Assert.IsNotNull(cierre)

        ' Las ventas que llegaron después del cierre se rechazaron (la caja estaba cerrada):
        ' todas las que se guardaron están en el turno, y el corte es exactamente su suma.
        Dim vendidas As Long = Contar("SELECT COUNT(DISTINCT venta_id) FROM detalle_venta WHERE producto_codigo = @c", "@c", codigo)
        Assert.AreEqual(CLng(lograron - 1), vendidas)
        Assert.AreEqual(0L, Contar("SELECT COUNT(*) FROM ventas v JOIN detalle_venta d ON d.venta_id = v.id " &
                                   "WHERE d.producto_codigo = @c AND (v.turno_id IS NULL OR v.turno_id <> @t)", "@c", codigo, "@t", turno),
                        "Ninguna venta queda fuera del turno.")
        Assert.AreEqual(CLng(100 - vendidas), CLng(Stock(codigo)))
        Dim enElTurno As Decimal = Convert.ToDecimal(BD.Escalar("SELECT IFNULL(SUM(total), 0) FROM ventas WHERE turno_id = @t", "@t", turno))
        Assert.AreEqual(enElTurno, cierre.VentasEfectivo)
        Assert.AreEqual(enElTurno, Convert.ToDecimal(BD.Escalar("SELECT efectivo_esperado FROM turnos_caja WHERE id = @t", "@t", turno)))
        Assert.AreEqual(0, Caja.TurnoAbiertoId())
    End Sub

    <TestMethod>
    Public Sub VenderConLaCajaCerrada_SeRechazaSinGuardarNada()
        If Caja.TurnoAbiertoId() > 0 Then Caja.Cerrar(0D, "Cierre previo de la prueba")
        Dim codigo As String = NuevoProducto(5)
        Dim antes As Long = Contar("SELECT COUNT(*) FROM ventas")
        Assert.ThrowsException(Of InvalidOperationException)(Function() Ventas.Guardar(Venta(codigo, 1, 100D), ""))
        Assert.AreEqual(antes, Contar("SELECT COUNT(*) FROM ventas"))
        Assert.AreEqual(5, Stock(codigo))
    End Sub

    <TestMethod>
    Public Sub LaVentaLlevaLaHoraDelServidor_AunqueLaPcTengaOtra()
        Dim t As DatosTicket = Venta(NuevoProducto(5), 1, 100D)
        t.Fecha = New DateTime(2001, 1, 1)                  ' reloj de la PC muy atrasado
        Dim numero As Integer = Ventas.Guardar(t, "")
        Dim guardada As DateTime = Convert.ToDateTime(BD.Escalar("SELECT fecha FROM ventas WHERE id = @id", "@id", numero))
        Dim servidor As DateTime = Convert.ToDateTime(BD.Escalar("SELECT NOW()"))
        Assert.IsTrue(Math.Abs((servidor - guardada).TotalMinutes) < 1, "Fecha guardada: " & guardada.ToString("s"))
        Assert.AreEqual(guardada, t.Fecha, "El ticket se imprime con la misma fecha.")
    End Sub

    <TestMethod>
    Public Sub DosCajasVendenLosMismosProductosEnOrdenInverso_NingunaFalla()
        Dim a As String = NuevoProducto(100, 10D)
        Dim b As String = NuevoProducto(100, 10D)
        Dim lograron As Integer = EnParalelo(12, Sub(n)
                                                     Dim t As DatosTicket = Venta(If(n Mod 2 = 0, a, b), 1, 10D)
                                                     t.Lineas.Add(New LineaVenta() With {.Codigo = If(n Mod 2 = 0, b, a), .Descripcion = "Otro", .Cantidad = 1, .Precio = 10D})
                                                     Ventas.Guardar(Totalizar(t), "")
                                                 End Sub)
        Assert.AreEqual(12, lograron)
        Assert.AreEqual(88, Stock(a))
        Assert.AreEqual(88, Stock(b))
    End Sub

    <TestMethod>
    Public Sub UnMovimientoConLaCajaCerrada_SeRechaza()
        If Caja.TurnoAbiertoId() > 0 Then Caja.Cerrar(0D, "Cierre previo de la prueba")
        Assert.ThrowsException(Of InvalidOperationException)(Sub() Caja.Movimiento("Entrada", 10D, "Prueba"))
    End Sub

    <TestMethod>
    Public Sub LaConexionSeCifraSiElServidorLoPermite()
        Dim b As New MySql.Data.MySqlClient.MySqlConnectionStringBuilder(BD.CadenaConexion())
        Assert.AreEqual(MySql.Data.MySqlClient.MySqlSslMode.Preferred, b.SslMode)
    End Sub

    <TestMethod>
    Public Sub CobrarDosVecesElMismoCarrito_GuardaUnaSolaVenta()
        Dim codigo As String = NuevoProducto(10)
        Dim uid As String = Guid.NewGuid().ToString()
        Dim primera As DatosTicket = Venta(codigo, 2, 100D)
        primera.Uid = uid
        Dim segunda As DatosTicket = Venta(codigo, 2, 100D)
        segunda.Uid = uid

        Dim a As Integer = Ventas.Guardar(primera, "")
        Dim b As Integer = Ventas.Guardar(segunda, "")       ' reintento: por ejemplo, se cortó la red al confirmar

        Assert.AreEqual(a, b)
        Assert.IsFalse(primera.YaExistia)
        Assert.IsTrue(segunda.YaExistia)
        Assert.AreEqual(8, Stock(codigo))
        Assert.AreEqual(1L, Contar("SELECT COUNT(*) FROM ventas WHERE uid = @u", "@u", uid))
    End Sub

    <TestMethod>
    Public Sub ElMismoCobroDesdeVariosHilos_GuardaUnaSolaVenta()
        Dim codigo As String = NuevoProducto(10)
        Dim uid As String = Guid.NewGuid().ToString()
        Dim numeros As New Concurrent.ConcurrentBag(Of Integer)()
        Dim lograron As Integer = EnParalelo(5, Sub(n)
                                                    Dim t As DatosTicket = Venta(codigo, 1, 100D)
                                                    t.Uid = uid
                                                    numeros.Add(Ventas.Guardar(t, ""))
                                                End Sub)

        Assert.AreEqual(5, lograron)
        Assert.AreEqual(1, numeros.Distinct().Count())
        Assert.AreEqual(9, Stock(codigo))
        Assert.AreEqual(1L, Contar("SELECT COUNT(*) FROM ventas WHERE uid = @u", "@u", uid))
    End Sub

    ' ------------------------------------------------------------------ anulaciones y cierres

    Private Shared Sub CajaNueva(fondo As Decimal)
        If Caja.TurnoAbiertoId() > 0 Then Caja.Cerrar(0D, "Cierre previo de la prueba")
        Caja.Abrir(fondo)
    End Sub

    <TestMethod>
    Public Sub AnularSinMotivo_NoAnula()
        Dim numero As Integer = Ventas.Guardar(Venta(NuevoProducto(5), 1, 100D), "")
        Assert.ThrowsException(Of ArgumentException)(Sub() Ventas.Anular(numero, "  "))
        Assert.AreEqual("Completada", Ventas.Cargar(numero).Estado)
    End Sub

    <TestMethod>
    Public Sub NuncaQuedaElSistemaSinAdministrador()
        Dim admin As String = Convert.ToString(BD.Escalar("SELECT codigo FROM usuarios WHERE nombre = 'admin'"))
        BD.Ejecutar("UPDATE usuarios SET activo = 0 WHERE tipo = 'Administrador' AND nombre <> 'admin'")
        Assert.ThrowsException(Of InvalidOperationException)(Sub() Seguridad.CambiarEstadoUsuario(admin, False))
        Assert.ThrowsException(Of InvalidOperationException)(Sub() Seguridad.ActualizarUsuario(admin, "admin", ClaveAdmin, "Empleado", False))
        Assert.AreEqual(1L, Contar("SELECT activo FROM usuarios WHERE codigo = @c", "@c", admin))
        Assert.AreEqual("Administrador", Convert.ToString(BD.Escalar("SELECT tipo FROM usuarios WHERE codigo = @c", "@c", admin)))

        ' Con otro administrador activo, sí se puede.
        Dim otro As String = "UR9" & (_siguiente + 100).ToString()
        BD.Ejecutar("INSERT INTO usuarios (codigo, nombre, clave_hash, tipo) VALUES (@c, @n, @h, 'Administrador')",
                    "@c", otro, "@n", "admin2_" & otro, "@h", Seguridad.CrearHash("otra-clave-larga"))
        Try
            Seguridad.CambiarEstadoUsuario(otro, False)
            Assert.AreEqual(0L, Contar("SELECT activo FROM usuarios WHERE codigo = @c", "@c", otro))
        Finally
            BD.Ejecutar("DELETE FROM usuarios WHERE codigo = @c", "@c", otro)
        End Try
    End Sub

    <TestMethod>
    Public Sub AnularEnElMismoTurno_SaleDelCorte()
        CajaNueva(500D)
        Dim codigo As String = NuevoProducto(10)
        Dim numero As Integer = Ventas.Guardar(Venta(codigo, 1, 100D), "")   ' 115 en efectivo
        Ventas.Anular(numero, "Error del cajero")

        Dim r As ResumenTurno = Caja.Resumen(Caja.TurnoAbiertoId())
        Assert.AreEqual(0D, r.VentasEfectivo)
        Assert.AreEqual(1, r.Anuladas)
        Assert.AreEqual(0D, r.Salidas)
        Assert.AreEqual(500D, r.Esperado)
        Caja.Cerrar(500D, "")
    End Sub

    <TestMethod>
    Public Sub AnularDespuesDelCierre_NoCambiaElCorteYDevuelveDelTurnoAbierto()
        CajaNueva(1000D)
        Dim turnoViejo As Integer = Caja.TurnoAbiertoId()
        Dim codigo As String = NuevoProducto(10)
        Dim numero As Integer = Ventas.Guardar(Venta(codigo, 1, 100D), "")   ' 115 en efectivo
        Dim cierre As ResumenTurno = Caja.Cerrar(1115D, "")

        ' Con la caja cerrada no se puede devolver efectivo.
        Assert.ThrowsException(Of InvalidOperationException)(Sub() Ventas.Anular(numero, "Devolución"))
        Assert.AreEqual("Completada", Ventas.Cargar(numero).Estado)

        Caja.Abrir(200D)
        Ventas.Anular(numero, "Devolución")

        Dim viejo As ResumenTurno = Caja.Resumen(turnoViejo)
        Assert.AreEqual(cierre.VentasEfectivo, viejo.VentasEfectivo, "El corte del turno cerrado no cambia.")
        Assert.AreEqual(cierre.Esperado, viejo.Esperado)
        Assert.AreEqual(0, viejo.Anuladas)

        Dim nuevo As ResumenTurno = Caja.Resumen(Caja.TurnoAbiertoId())
        Assert.AreEqual(115D, nuevo.Salidas, "El efectivo devuelto sale del turno abierto.")
        Assert.AreEqual(85D, nuevo.Esperado)                                ' 200 - 115
        Assert.AreEqual(1L, Contar("SELECT COUNT(*) FROM movimientos_caja WHERE concepto = @c", "@c", "Devolución ticket " & numero.ToString("000000")))
        Assert.AreEqual(10, Stock(codigo))
        Caja.Cerrar(85D, "")
    End Sub

    <TestMethod>
    Public Sub AnularConTarjetaDespuesDelCierre_NoMueveEfectivo()
        CajaNueva(0D)
        Dim codigo As String = NuevoProducto(10)
        Dim t As DatosTicket = Venta(codigo, 1, 100D)
        t.MetodoPago = "Tarjeta"
        Dim numero As Integer = Ventas.Guardar(t, "")
        Caja.Cerrar(0D, "")

        ' Sin caja abierta también se puede: no hay efectivo que devolver.
        Ventas.Anular(numero, "Devolución con tarjeta")
        Assert.AreEqual("Anulada", Ventas.Cargar(numero).Estado)
        Assert.AreEqual(0L, Contar("SELECT COUNT(*) FROM movimientos_caja WHERE concepto = @c", "@c", "Devolución ticket " & numero.ToString("000000")))
    End Sub

    ' ------------------------------------------------------------------ copias de seguridad

    ' ------------------------------------------------------------------ facturación fiscal (Honduras)

    Private Shared _punto As Integer = 100
    Private Const CaiPrueba As String = "A1B2C3-D4E5F6-012345-6789AB-CDEF01-23"

    ''' <summary>
    ''' Activa la facturación con un punto de emisión propio de la prueba (así los rangos no se
    ''' cruzan entre pruebas) y una autorización del rango indicado. Llamar a ApagarFiscal en un Finally.
    ''' </summary>
    Private Shared Function PrenderFiscal(desde As Integer, hasta As Integer) As Integer
        _punto += 1
        AppConfig.NegocioRuc = "08011999123456"
        AppConfig.FiscalEstablecimiento = "000"
        AppConfig.FiscalPuntoEmision = _punto.ToString("000")
        Fiscal.GuardarAjustes(Fiscal.Honduras, 15D, 18D)
        Return Fiscal.AgregarAutorizacion(CaiPrueba, "000", AppConfig.FiscalPuntoEmision, desde, hasta, DateTime.Today.AddMonths(6))
    End Function

    Private Shared Sub ApagarFiscal()
        Seguridad.UsuarioActual = "admin"
        Seguridad.TipoActual = "Administrador"
        Fiscal.GuardarAjustes("", 15D, 18D)
    End Sub

    ''' <summary>Venta con el desglose de ISV calculado como en la pantalla de Ventas.</summary>
    Private Shared Function VentaFiscal(codigo As String, cantidad As Integer, precio As Decimal) As DatosTicket
        Dim t As DatosTicket = Venta(codigo, cantidad, precio)
        t.PonerTotales(TotalesVenta.Calcular(t.Lineas, 0D, 15D, 18D), 15D, 18D)
        t.Recibido = t.Total
        Return t
    End Function

    <TestMethod>
    Public Sub ConCai_LasFacturasSeNumeranSeguidas()
        PrenderFiscal(1, 100)
        Try
            Dim codigo As String = NuevoProducto(10)
            Dim primera As DatosTicket = VentaFiscal(codigo, 1, 100D)
            Dim a As Integer = Ventas.Guardar(primera, "")
            Dim b As Integer = Ventas.Guardar(VentaFiscal(codigo, 1, 100D), "")
            Dim punto As String = AppConfig.FiscalPuntoEmision

            Assert.AreEqual("000-" & punto & "-01-00000001", primera.Fiscal.Numero, "El ticket recibe su documento al guardar.")
            Dim fa As DocumentoFiscal = Ventas.Cargar(a).Fiscal
            Dim fb As DocumentoFiscal = Ventas.Cargar(b).Fiscal
            Assert.AreEqual("000-" & punto & "-01-00000001", fa.Numero)
            Assert.AreEqual("000-" & punto & "-01-00000002", fb.Numero)
            Assert.AreEqual(CaiPrueba, fa.Cai)
            Assert.AreEqual("08011999123456", fa.EmisorRtn)
            Assert.AreEqual(115D, Convert.ToDecimal(BD.Escalar("SELECT total FROM fiscal_documentos WHERE venta_id = @v", "@v", a)))
            Assert.AreEqual(15D, Convert.ToDecimal(BD.Escalar("SELECT isv_general FROM fiscal_documentos WHERE venta_id = @v", "@v", a)))
            Assert.AreEqual("000-" & punto & "-01-00000003", Fiscal.SiguienteNumeroFiscal())
        Finally
            ApagarFiscal()
        End Try
    End Sub

    <TestMethod>
    Public Sub ConCai_UnaVentaQueFalla_NoGastaNumero()
        PrenderFiscal(1, 100)
        Try
            Dim sinStock As String = NuevoProducto(1)
            Assert.ThrowsException(Of InvalidOperationException)(Function() Ventas.Guardar(VentaFiscal(sinStock, 5, 100D), ""))
            Dim n As Integer = Ventas.Guardar(VentaFiscal(sinStock, 1, 100D), "")
            Assert.AreEqual(1, Ventas.Cargar(n).Fiscal.Correlativo, "El número de la venta fallida se usa en la siguiente.")
        Finally
            ApagarFiscal()
        End Try
    End Sub

    <TestMethod>
    Public Sub ConCai_UnRangoAgotado_RechazaLaVentaSinGuardarNada()
        PrenderFiscal(1, 1)
        Try
            Dim codigo As String = NuevoProducto(10)
            Ventas.Guardar(VentaFiscal(codigo, 1, 100D), "")
            Dim ventasAntes As Long = Contar("SELECT COUNT(*) FROM ventas")
            Assert.ThrowsException(Of InvalidOperationException)(Function() Ventas.Guardar(VentaFiscal(codigo, 1, 100D), ""))
            Assert.AreEqual(ventasAntes, Contar("SELECT COUNT(*) FROM ventas"))
            Assert.AreEqual(9, Stock(codigo))
            Assert.AreEqual("", Fiscal.SiguienteNumeroFiscal())
        Finally
            ApagarFiscal()
        End Try
    End Sub

    <TestMethod>
    Public Sub ConCai_UnCaiVencido_RechazaLaVenta()
        Dim id As Integer = PrenderFiscal(1, 100)
        Try
            BD.Ejecutar("UPDATE fiscal_autorizaciones SET fecha_limite = @f WHERE id = @id", "@f", DateTime.Today.AddDays(-1), "@id", id)
            Dim codigo As String = NuevoProducto(10)
            Assert.ThrowsException(Of InvalidOperationException)(Function() Ventas.Guardar(VentaFiscal(codigo, 1, 100D), ""))
            Assert.AreEqual(10, Stock(codigo))
            Assert.IsTrue(New FiscalHonduras().Avisos().Any(Function(a) a.Contains("No hay un CAI vigente")))
        Finally
            ApagarFiscal()
        End Try
    End Sub

    <TestMethod>
    Public Sub ConCai_SinRtnDelNegocio_NoSeFactura()
        PrenderFiscal(1, 100)
        Try
            AppConfig.NegocioRuc = ""
            Dim codigo As String = NuevoProducto(10)
            Assert.ThrowsException(Of InvalidOperationException)(Function() Ventas.Guardar(VentaFiscal(codigo, 1, 100D), ""))
            Assert.AreEqual(10, Stock(codigo))
        Finally
            ApagarFiscal()
        End Try
    End Sub

    <TestMethod>
    Public Sub ConCai_VariasCajasALaVez_NumerosDistintosYSinHuecos()
        PrenderFiscal(1, 1000)
        Try
            Dim codigo As String = NuevoProducto(100)
            Dim bien As Integer = EnParalelo(12, Sub(i) Ventas.Guardar(VentaFiscal(codigo, 1, 100D), ""))
            Assert.AreEqual(12, bien)
            Dim t As DataTable = BD.Consultar(
                "SELECT d.correlativo FROM fiscal_documentos d JOIN fiscal_autorizaciones a ON a.id = d.autorizacion_id " &
                "WHERE a.punto_emision = @p ORDER BY d.correlativo", "@p", AppConfig.FiscalPuntoEmision)
            Assert.AreEqual(12, t.Rows.Count)
            For i As Integer = 0 To 11
                Assert.AreEqual(i + 1, Convert.ToInt32(t.Rows(i)(0)), "Sin huecos ni repetidos.")
            Next
        Finally
            ApagarFiscal()
        End Try
    End Sub

    <TestMethod>
    Public Sub ConCai_AnularMarcaLaFacturaYNoReusaElNumero()
        PrenderFiscal(1, 100)
        Try
            Dim codigo As String = NuevoProducto(10)
            Dim a As Integer = Ventas.Guardar(VentaFiscal(codigo, 1, 100D), "")
            Ventas.Anular(a, "Error")
            Assert.AreEqual("Anulada", Ventas.Cargar(a).Fiscal.Estado)
            Dim b As Integer = Ventas.Guardar(VentaFiscal(codigo, 1, 100D), "")
            Assert.AreEqual(2, Ventas.Cargar(b).Fiscal.Correlativo)
        Finally
            ApagarFiscal()
        End Try
    End Sub

    <TestMethod>
    Public Sub ConCai_LasTasasCambiadasEnOtraCaja_RechazanLaVenta()
        PrenderFiscal(1, 100)
        Try
            Dim t As DatosTicket = VentaFiscal(NuevoProducto(10), 1, 100D)
            Fiscal.GuardarAjustes(Fiscal.Honduras, 16D, 18D)
            Assert.ThrowsException(Of InvalidOperationException)(Function() Ventas.Guardar(t, ""))
        Finally
            ApagarFiscal()
        End Try
    End Sub

    <TestMethod>
    Public Sub ConCai_ElRtnDelClienteDebeSerValido()
        PrenderFiscal(1, 100)
        Try
            Dim t As DatosTicket = VentaFiscal(NuevoProducto(10), 1, 100D)
            t.ClienteRuc = "123"
            Assert.ThrowsException(Of InvalidOperationException)(Function() Ventas.Guardar(t, ""))
        Finally
            ApagarFiscal()
        End Try
    End Sub

    <TestMethod>
    Public Sub UnRangoQueSeCruza_NoSeRegistra()
        PrenderFiscal(1, 100)
        Try
            Assert.ThrowsException(Of ArgumentException)(
                Function() Fiscal.AgregarAutorizacion(CaiPrueba, "000", AppConfig.FiscalPuntoEmision, 50, 150, DateTime.Today.AddMonths(1)))
            Assert.ThrowsException(Of ArgumentException)(
                Function() Fiscal.AgregarAutorizacion("NO-ES-UN-CAI", "000", "999", 1, 10, DateTime.Today.AddMonths(1)))
        Finally
            ApagarFiscal()
        End Try
    End Sub

    <TestMethod>
    Public Sub ConCai_UnRangoNuevoDebeSeguirAlAnterior()
        PrenderFiscal(101, 200)
        Try
            Dim punto As String = AppConfig.FiscalPuntoEmision
            Assert.ThrowsException(Of ArgumentException)(
                Function() Fiscal.AgregarAutorizacion(CaiPrueba, "000", punto, 1, 50, DateTime.Today.AddMonths(12)),
                "Un rango anterior al último no se acepta aunque no se cruce.")
            Fiscal.AgregarAutorizacion(CaiPrueba, "000", punto, 201, 300, DateTime.Today.AddMonths(1))
            ' Aunque el segundo vence antes, se usa primero el rango más bajo: los números van en orden.
            Assert.AreEqual("000-" & punto & "-01-00000101", Fiscal.SiguienteNumeroFiscal())
        Finally
            ApagarFiscal()
        End Try
    End Sub

    <TestMethod>
    Public Sub ConCai_ConElSiguienteYaRegistrado_NoAvisaQueVence()
        Dim id As Integer = PrenderFiscal(1, 1000)
        Try
            BD.Ejecutar("UPDATE fiscal_autorizaciones SET fecha_limite = @f WHERE id = @id", "@f", DateTime.Today.AddDays(5), "@id", id)
            Assert.IsTrue(New FiscalHonduras().Avisos().Any(Function(a) a.Contains("vence")), "Sin otro CAI, avisa.")
            Fiscal.AgregarAutorizacion(CaiPrueba, "000", AppConfig.FiscalPuntoEmision, 1001, 2000, DateTime.Today.AddMonths(6))
            Assert.IsFalse(New FiscalHonduras().Avisos().Any(Function(a) a.Contains("vence")), "Con el siguiente registrado, no.")
        Finally
            ApagarFiscal()
        End Try
    End Sub

    <TestMethod>
    Public Sub UnEmpleado_NoPuedeRegistrarCaiNiActivarLaFacturacion()
        Seguridad.UsuarioActual = "cajero"
        Seguridad.TipoActual = "Empleado"
        Try
            Assert.ThrowsException(Of UnauthorizedAccessException)(
                Function() Fiscal.AgregarAutorizacion(CaiPrueba, "000", "998", 1, 10, DateTime.Today.AddMonths(1)))
            Assert.ThrowsException(Of UnauthorizedAccessException)(Sub() Fiscal.GuardarAjustes(Fiscal.Honduras, 15D, 18D))
        Finally
            Seguridad.UsuarioActual = "admin"
            Seguridad.TipoActual = "Administrador"
        End Try
        Assert.AreEqual(0L, Contar("SELECT COUNT(*) FROM fiscal_autorizaciones WHERE punto_emision = '998'"))
    End Sub

    <TestMethod>
    Public Sub ElImpuestoDelProducto_SeGuardaYPasaAlDetalle()
        Dim codigo As String = NuevoProducto(10)
        Assert.IsTrue(Inventario.GuardarProducto(False, codigo, DBNull.Value, "Cerveza", "Cerveza", "Accesorios", 30D, 10, 0, Impuestos.Especial))
        Assert.AreEqual(Impuestos.Especial, Convert.ToString(BD.Escalar("SELECT impuesto FROM productos WHERE codigo = @c", "@c", codigo)))
        Dim t As DatosTicket = Venta(codigo, 1, 30D)
        t.Lineas(0).Impuesto = Impuestos.Especial
        Dim n As Integer = Ventas.Guardar(t, "")
        Assert.AreEqual(Impuestos.Especial, Ventas.Cargar(n).Lineas(0).Impuesto)
    End Sub

    <TestMethod>
    Public Sub RestaurarUnaCopiaVieja_NoRetrocedeLaNumeracion()
        PrenderFiscal(1, 100)
        Try
            Dim codigo As String = NuevoProducto(10)
            Ventas.Guardar(VentaFiscal(codigo, 1, 100D), "")
            Dim archivo As String = Respaldo.CrearEnCarpeta("prueba-fiscal")
            Ventas.Guardar(VentaFiscal(codigo, 1, 100D), "")
            Ventas.Guardar(VentaFiscal(codigo, 1, 100D), "")   ' las facturas 2 y 3 ya se entregaron

            Respaldo.Restaurar(archivo)

            ' Las ventas 2 y 3 se pierden con la copia, pero sus números ya los tiene el cliente: no se repiten.
            Dim n As Integer = Ventas.Guardar(VentaFiscal(codigo, 1, 100D), "")
            Assert.AreEqual(4, Ventas.Cargar(n).Fiscal.Correlativo)
            ' Y sus facturas siguen en el libro de ventas.
            Dim correlativos As DataTable = BD.Consultar(
                "SELECT d.correlativo FROM fiscal_documentos d JOIN fiscal_autorizaciones a ON a.id = d.autorizacion_id " &
                "WHERE a.punto_emision = @p ORDER BY d.correlativo", "@p", AppConfig.FiscalPuntoEmision)
            CollectionAssert.AreEqual(New Integer() {1, 2, 3, 4}, correlativos.Rows.Cast(Of DataRow)().Select(Function(r) Convert.ToInt32(r(0))).ToArray())
            Assert.AreEqual(1L, Contar("SELECT COUNT(*) FROM fiscal_documentos WHERE venta_id = @v", "@v", n), "La venta nueva no toma el número de otra ya facturada.")
        Finally
            ApagarFiscal()
        End Try
    End Sub

    <TestMethod>
    Public Sub RestaurarUnaCopiaVieja_UnaFacturaAnuladaSigueAnulada()
        PrenderFiscal(1, 100)
        Try
            Dim codigo As String = NuevoProducto(10)
            Dim numero As Integer = Ventas.Guardar(VentaFiscal(codigo, 2, 100D), "")
            Dim archivo As String = Respaldo.CrearEnCarpeta("prueba-anulada")
            Ventas.Anular(numero, "Devolución")              ' después de la copia

            Respaldo.Restaurar(archivo)

            Assert.AreEqual("Anulada", Ventas.Cargar(numero).Fiscal.Estado, "El número anulado no vuelve a valer.")
            Assert.AreEqual("Anulada", Ventas.Cargar(numero).Estado)
            Assert.AreEqual(10, Stock(codigo), "La mercadería devuelta vuelve al stock.")
            Assert.AreEqual(CLng(Stock(codigo)), Contar(
                "SELECT stock_resultante FROM movimientos_inventario WHERE producto_codigo = @c ORDER BY id DESC LIMIT 1", "@c", codigo))
        Finally
            ApagarFiscal()
        End Try
    End Sub

    <TestMethod>
    Public Sub UnaCopia_SeRestauraTalCual()
        Dim codigo As String = NuevoProducto(7)
        Dim numero As Integer = Ventas.Guardar(Venta(codigo, 2, 100D), "")
        Dim ventasAntes As Long = Contar("SELECT COUNT(*) FROM ventas")
        Dim archivo As String = Respaldo.CrearEnCarpeta("prueba")

        ' Cambios después de la copia: se tienen que perder al restaurar.
        Dim despues As String = NuevoProducto(3)
        Ventas.Guardar(Venta(codigo, 1, 100D), "")
        BD.Ejecutar("UPDATE productos SET descripcion = 'cambiada' WHERE codigo = @c", "@c", codigo)

        Dim previa As String = Respaldo.Restaurar(archivo)

        Assert.IsTrue(IO.File.Exists(previa), "Antes de restaurar se guarda el estado actual.")
        Assert.AreEqual(0L, Contar("SELECT COUNT(*) FROM productos WHERE codigo = @c", "@c", despues))
        Assert.AreEqual(5, Stock(codigo))
        Assert.AreEqual("Producto de prueba " & codigo, Convert.ToString(BD.Escalar("SELECT descripcion FROM productos WHERE codigo = @c", "@c", codigo)))
        Assert.AreEqual(ventasAntes, Contar("SELECT COUNT(*) FROM ventas"))
        Assert.AreEqual(1, Ventas.Cargar(numero).Lineas.Count)
        Assert.IsTrue(Seguridad.VerificarClave(ClaveAdmin, Convert.ToString(BD.Escalar("SELECT clave_hash FROM usuarios WHERE nombre = 'admin'"))))
        ' El autoincremento sigue después de la última venta restaurada: no se repiten números.
        Dim siguiente As Integer = Ventas.Guardar(Venta(codigo, 1, 100D), "")
        Assert.IsTrue(siguiente > numero)
    End Sub

    <TestMethod>
    Public Sub UnArchivoQueNoEsCopia_NoSeRestaura()
        Dim falso As String = IO.Path.Combine(_carpetaCopias, "falso" & Respaldo.Extension)
        IO.Directory.CreateDirectory(_carpetaCopias)
        IO.File.WriteAllText(falso, "esto no es una copia")
        Dim productos As Long = Contar("SELECT COUNT(*) FROM productos")

        Assert.ThrowsException(Of InvalidOperationException)(Function() Respaldo.Restaurar(falso))
        Assert.AreEqual(productos, Contar("SELECT COUNT(*) FROM productos"))
    End Sub

    <TestMethod>
    Public Sub UnEmpleado_NoPuedeRestaurar()
        Dim archivo As String = Respaldo.CrearEnCarpeta("prueba")
        Seguridad.UsuarioActual = "cajero"
        Seguridad.TipoActual = "Empleado"
        Assert.ThrowsException(Of UnauthorizedAccessException)(Function() Respaldo.Restaurar(archivo))
    End Sub

    <TestMethod>
    Public Sub LasCopiasViejasSeBorran()
        Dim conservar As Integer = AppConfig.RespaldoConservar
        Try
            AppConfig.RespaldoConservar = 2
            For i As Integer = 1 To 3
                Respaldo.CrearEnCarpeta("prueba" & i.ToString())
                Threading.Thread.Sleep(1100)                       ' nombres con segundos distintos
            Next
            Assert.AreEqual(2, Respaldo.Copias().Count)
        Finally
            AppConfig.RespaldoConservar = conservar
        End Try
    End Sub

    ' ------------------------------------------------------------------ la venta se revisa en el servidor

    <TestMethod>
    Public Sub UnPrecioQueNoEsElDeLaBase_SeRechazaSinGuardarNada()
        Dim codigo As String = NuevoProducto(10, 100D)
        Dim antes As Long = Contar("SELECT COUNT(*) FROM ventas")
        Assert.ThrowsException(Of PrecioCambiadoException)(Function() Ventas.Guardar(Venta(codigo, 1, 90D), ""))
        Assert.AreEqual(antes, Contar("SELECT COUNT(*) FROM ventas"))
        Assert.AreEqual(10, Stock(codigo))
    End Sub

    <TestMethod>
    Public Sub UnTotalAlterado_SeRechaza()
        Dim codigo As String = NuevoProducto(10)
        Dim t As DatosTicket = Venta(codigo, 2, 100D)
        t.Total -= 1D
        Assert.ThrowsException(Of InvalidOperationException)(Function() Ventas.Guardar(t, ""))
        Assert.AreEqual(10, Stock(codigo))
    End Sub

    <TestMethod>
    Public Sub ElEfectivoQueNoAlcanza_SeRechazaYElCambioLoCalculaElServidor()
        Dim codigo As String = NuevoProducto(10)
        Dim corto As DatosTicket = Venta(codigo, 1, 100D)
        corto.Recibido = corto.Total - 0.01D
        Assert.ThrowsException(Of InvalidOperationException)(Function() Ventas.Guardar(corto, ""))

        Dim bien As DatosTicket = Venta(codigo, 1, 100D)
        bien.Recibido = 200D
        bien.Cambio = 999D                                  ' lo que diga la caja no importa
        Ventas.Guardar(bien, "")
        Assert.AreEqual(200D - 115D, bien.Cambio)
    End Sub

    <TestMethod>
    Public Sub UnaVentaMalArmada_SeRechaza()
        Dim codigo As String = NuevoProducto(10)
        Dim vacia As New DatosTicket() With {.MetodoPago = "Efectivo"}
        Assert.ThrowsException(Of ArgumentException)(Function() Ventas.Guardar(vacia, ""))

        Dim cero As DatosTicket = Venta(codigo, 1, 100D)
        cero.Lineas(0).Cantidad = 0
        Assert.ThrowsException(Of ArgumentException)(Function() Ventas.Guardar(cero, ""))

        Dim negativa As DatosTicket = Venta(codigo, 1, 100D)
        negativa.Lineas(0).Cantidad = -3
        Assert.ThrowsException(Of ArgumentException)(Function() Ventas.Guardar(negativa, ""))

        Dim rara As DatosTicket = Venta(codigo, 1, 100D)
        rara.MetodoPago = "Bitcoin"
        Assert.ThrowsException(Of ArgumentException)(Function() Ventas.Guardar(rara, ""))
        Assert.AreEqual(10, Stock(codigo))
    End Sub

    <TestMethod>
    Public Sub UnEmpleado_SinAutorizacionNoDaDescuento_ConAutorizacionSiYQuedaAnotado()
        Dim codigo As String = NuevoProducto(10)
        Seguridad.UsuarioActual = "cajero"
        Seguridad.TipoActual = "Empleado"
        Dim sinPermiso As DatosTicket = Venta(codigo, 1, 100D)
        sinPermiso.DescuentoPorc = 15D
        Totalizar(sinPermiso)
        Assert.ThrowsException(Of UnauthorizedAccessException)(Function() Ventas.Guardar(sinPermiso, ""))
        Assert.AreEqual(10, Stock(codigo))

        ' Un empleado no puede autorizarse a sí mismo.
        Assert.ThrowsException(Of UnauthorizedAccessException)(Function() Seguridad.Autorizar("cajero", "clave-del-cajero", Seguridad.AccionDescuento))

        Dim permiso As Autorizacion = Seguridad.Autorizar("admin", ClaveAdmin, Seguridad.AccionDescuento)
        Dim conPermiso As DatosTicket = Venta(codigo, 1, 100D)
        conPermiso.DescuentoPorc = 15D
        conPermiso.AutorizacionDescuento = permiso
        Totalizar(conPermiso)
        Dim numero As Integer = Ventas.Guardar(conPermiso, "")
        Assert.AreEqual("admin", Convert.ToString(BD.Escalar("SELECT descuento_autorizado_por FROM ventas WHERE id = @id", "@id", numero)))
        Assert.AreEqual(1L, Contar("SELECT COUNT(*) FROM bitacora WHERE accion = 'Descuento' AND usuario = 'cajero' AND autorizado_por = 'admin' AND detalle LIKE @d",
                                   "@d", "Ticket " & numero.ToString("000000") & "%"))

        ' La autorización se gastó: no sirve para otra venta.
        Dim otra As DatosTicket = Venta(codigo, 1, 100D)
        otra.DescuentoPorc = 15D
        otra.AutorizacionDescuento = permiso
        Totalizar(otra)
        Assert.ThrowsException(Of UnauthorizedAccessException)(Function() Ventas.Guardar(otra, ""))
    End Sub

    <TestMethod>
    Public Sub UnaAutorizacion_SoloSirveParaSuAccion()
        Dim codigo As String = NuevoProducto(10)
        Dim paraSalida As Autorizacion = Seguridad.Autorizar("admin", ClaveAdmin, Seguridad.AccionSalidaEfectivo)
        Seguridad.UsuarioActual = "cajero"
        Seguridad.TipoActual = "Empleado"
        Dim t As DatosTicket = Venta(codigo, 1, 100D)
        t.DescuentoPorc = 15D
        t.AutorizacionDescuento = paraSalida
        Totalizar(t)
        Assert.ThrowsException(Of UnauthorizedAccessException)(Function() Ventas.Guardar(t, ""))
    End Sub

    <TestMethod>
    Public Sub UnDescuentoDistintoDelConfigurado_SeRechaza()
        Dim codigo As String = NuevoProducto(10)
        Dim t As DatosTicket = Venta(codigo, 1, 100D)
        t.DescuentoPorc = 50D
        Totalizar(t)
        Assert.ThrowsException(Of InvalidOperationException)(Function() Ventas.Guardar(t, ""))
        Assert.AreEqual(10, Stock(codigo))
    End Sub

    <TestMethod>
    Public Sub UnUsuarioDesactivado_YaNoVende()
        BD.Ejecutar("INSERT IGNORE INTO usuarios (codigo, nombre, clave_hash, tipo, activo) VALUES ('UR090', 'despedido', @h, 'Empleado', 0)",
                    "@h", Seguridad.CrearHash("clave-cualquiera"))
        Dim codigo As String = NuevoProducto(10)
        Seguridad.UsuarioActual = "despedido"
        Seguridad.TipoActual = "Empleado"
        Assert.ThrowsException(Of UnauthorizedAccessException)(Function() Ventas.Guardar(Venta(codigo, 1, 100D), ""))
        Assert.AreEqual(10, Stock(codigo))
    End Sub

    <TestMethod>
    Public Sub ElMismoCobroConOtroCarrito_NoSeDaPorGuardado()
        Dim codigo As String = NuevoProducto(10)
        Dim uid As String = Guid.NewGuid().ToString()
        Dim primera As DatosTicket = Venta(codigo, 1, 100D)
        primera.Uid = uid
        Dim numero As Integer = Ventas.Guardar(primera, "")

        ' Falló la red al confirmar, el cajero agregó otro producto y volvió a cobrar con el mismo cobro.
        Dim cambiada As DatosTicket = Venta(codigo, 3, 100D)
        cambiada.Uid = uid
        Dim ex As VentaDistintaException = Assert.ThrowsException(Of VentaDistintaException)(Function() Ventas.Guardar(cambiada, ""))
        Assert.AreEqual(numero, ex.Numero)
        Assert.AreEqual(115D, ex.TotalGuardado)
        Assert.AreEqual(9, Stock(codigo))
    End Sub

    <TestMethod>
    Public Sub ElClienteSaleDeLaBase_YUnCodigoQueNoExisteSeRechaza()
        BD.Ejecutar("INSERT IGNORE INTO clientes (codigo, nombre, direccion, ruc, dni, celular, mail, fecha_registro, fecha) " &
                    "VALUES ('CLPRB', 'Ferretería La Prueba', '', '08019999000011', '0801199900001', '', '', CURDATE(), CURDATE())")
        Dim codigo As String = NuevoProducto(10)
        Dim t As DatosTicket = Venta(codigo, 1, 100D)
        t.ClienteNombre = "Escrito a mano"
        t.ClienteRuc = "99999999999999"
        Dim numero As Integer = Ventas.Guardar(t, "CLPRB")
        Dim f As DataRow = BD.Consultar("SELECT cliente_nombre, cliente_ruc, cliente_documento FROM ventas WHERE id = @id", "@id", numero).Rows(0)
        Assert.AreEqual("Ferretería La Prueba", Convert.ToString(f("cliente_nombre")))
        Assert.AreEqual("08019999000011", Convert.ToString(f("cliente_ruc")))
        Assert.AreEqual("0801199900001", Convert.ToString(f("cliente_documento")))

        Assert.ThrowsException(Of InvalidOperationException)(Function() Ventas.Guardar(Venta(codigo, 1, 100D), "NO-EXISTE"))

        Dim sinNombre As DatosTicket = Venta(codigo, 1, 100D)
        sinNombre.ClienteRuc = "08019999000011"
        Assert.ThrowsException(Of InvalidOperationException)(Function() Ventas.Guardar(sinNombre, ""))
    End Sub

    <TestMethod>
    Public Sub SiOtraCajaCambioLaFacturacion_LaVentaSeRechaza()
        Dim codigo As String = NuevoProducto(10)
        Dim t As DatosTicket = Venta(codigo, 1, 100D)
        t.ModoFiscal = Fiscal.Honduras            ' la caja creía que se facturaba con el SAR
        Assert.ThrowsException(Of InvalidOperationException)(Function() Ventas.Guardar(t, ""))
        Dim bien As DatosTicket = Venta(codigo, 1, 100D)
        bien.ModoFiscal = ""
        Assert.IsTrue(Ventas.Guardar(bien, "") > 0)
    End Sub

    <TestMethod>
    Public Sub UnProgramaMasViejoQueLaBase_NoVende()
        Dim codigo As String = NuevoProducto(10)
        BD.Ejecutar("UPDATE ajustes SET valor = '99' WHERE clave = 'esquema.version'")
        Try
            Assert.ThrowsException(Of InvalidOperationException)(Function() Ventas.Guardar(Venta(codigo, 1, 100D), ""))
            Assert.ThrowsException(Of InvalidOperationException)(Sub() BD.AsegurarEsquema())
        Finally
            BD.Ejecutar("UPDATE ajustes SET valor = @v WHERE clave = 'esquema.version'", "@v", BD.VersionEsquema.ToString())
        End Try
        Assert.AreEqual(10, Stock(codigo))
    End Sub

    <TestMethod>
    Public Sub LaReimpresion_SeCuentaYQuedaEnLaBitacora()
        Dim numero As Integer = Ventas.Guardar(Venta(NuevoProducto(10), 1, 100D), "")
        Assert.AreEqual(1, Ventas.RegistrarImpresion(numero))
        Assert.AreEqual(2, Ventas.RegistrarImpresion(numero))
        Assert.AreEqual(1L, Contar("SELECT COUNT(*) FROM bitacora WHERE accion = 'Reimpresión' AND detalle LIKE @d", "@d", "Ticket " & numero.ToString("000000") & "%"))
    End Sub

    <TestMethod>
    Public Sub ElUltimoTicketDeUnCajero_NoEsElDeOtraCaja()
        Dim codigo As String = NuevoProducto(10)
        Dim mio As Integer = Ventas.Guardar(Venta(codigo, 1, 100D), "")
        Seguridad.UsuarioActual = "cajero"
        Seguridad.TipoActual = "Empleado"
        Dim t As DatosTicket = Venta(codigo, 1, 100D)
        t.Cajero = "cajero"
        Ventas.Guardar(t, "")
        Assert.AreEqual(mio, Ventas.UltimoNumeroDe("admin"))
    End Sub

    ' ------------------------------------------------------------------ caja: autorizaciones y arqueo ciego

    <TestMethod>
    Public Sub UnaSalidaDeEfectivo_ExigeAutorizacionYConcepto()
        Seguridad.UsuarioActual = "cajero"
        Seguridad.TipoActual = "Empleado"
        Dim turno As Integer = Caja.TurnoAbiertoId()
        Dim antes As Long = Contar("SELECT COUNT(*) FROM movimientos_caja WHERE turno_id = @t", "@t", turno)
        Assert.ThrowsException(Of UnauthorizedAccessException)(Sub() Caja.Movimiento(Caja.Salida, 20D, "Almuerzo"))
        Assert.ThrowsException(Of ArgumentException)(Sub() Caja.Movimiento(Caja.Salida, 20D, ""))
        Assert.ThrowsException(Of ArgumentException)(Sub() Caja.Movimiento("Regalo", 20D, "Raro"))
        Assert.AreEqual(antes, Contar("SELECT COUNT(*) FROM movimientos_caja WHERE turno_id = @t", "@t", turno))

        ' Una entrada no necesita permiso.
        Caja.Movimiento(Caja.Entrada, 5D, "Cambio extra")

        Dim permiso As Autorizacion = Seguridad.Autorizar("admin", ClaveAdmin, Seguridad.AccionSalidaEfectivo)
        Caja.Movimiento(Caja.Salida, 20D, "Pago de agua", permiso)
        Assert.AreEqual(1L, Contar("SELECT COUNT(*) FROM movimientos_caja WHERE turno_id = @t AND tipo = 'Salida' AND usuario = 'cajero' AND autorizado_por = 'admin'", "@t", turno))
        Assert.AreEqual(1L, Contar("SELECT COUNT(*) FROM bitacora WHERE accion = 'Salida de efectivo' AND usuario = 'cajero' AND autorizado_por = 'admin' AND detalle LIKE '%Pago de agua%'"))
        ' La autorización ya se usó.
        Assert.ThrowsException(Of UnauthorizedAccessException)(Sub() Caja.Movimiento(Caja.Salida, 20D, "Otra vez", permiso))
    End Sub

    <TestMethod>
    Public Sub SiElEsperadoCambioMientrasSeContaba_NoSeCierra()
        If Caja.TurnoAbiertoId() > 0 Then Caja.Cerrar(0D, "Cierre previo de la prueba")
        Caja.Abrir(100D)
        Dim visto As Decimal = Caja.Resumen(Caja.TurnoAbiertoId()).Esperado
        Ventas.Guardar(Venta(NuevoProducto(10), 1, 100D), "")       ' otra caja vende mientras se cuenta
        Assert.ThrowsException(Of InvalidOperationException)(Function() Caja.Cerrar(visto, "", visto))
        Assert.IsTrue(Caja.TurnoAbiertoId() > 0)
        Dim r As ResumenTurno = Caja.Cerrar(215D, "", 215D)
        Assert.AreEqual(0D, r.Contado.Value - r.Esperado)
    End Sub

    <TestMethod>
    Public Sub AlRestaurar_UnaAutorizacionDesactivadaNoRevive()
        Dim copia As String = IO.Path.Combine(_carpetaCopias, "prueba-cai-" & Guid.NewGuid().ToString("N") & ".svbak")
        PrenderFiscal(5001, 5100)
        Try
            Dim id As Integer = Convert.ToInt32(BD.Escalar("SELECT MAX(id) FROM fiscal_autorizaciones"))
            Respaldo.Crear(copia)                                       ' la copia la tiene activa
            BD.Ejecutar("UPDATE fiscal_autorizaciones SET activa = 0 WHERE id = @id", "@id", id)
            Respaldo.Restaurar(copia)
            Assert.AreEqual(0L, Contar("SELECT activa FROM fiscal_autorizaciones WHERE id = @id", "@id", id))
            Assert.IsTrue(Contar("SELECT COUNT(*) FROM bitacora WHERE accion = 'Restauración'") >= 1)
            Assert.AreEqual(CLng(BD.VersionEsquema), Contar("SELECT CAST(valor AS UNSIGNED) FROM ajustes WHERE clave = 'esquema.version'"))
        Finally
            ApagarFiscal()
        End Try
    End Sub

    <TestMethod>
    Public Sub AdivinarLaClaveDeUnAdministradorDesdeLaCaja_LoBloquea()
        BD.Ejecutar("INSERT IGNORE INTO usuarios (codigo, nombre, clave_hash, tipo) VALUES ('UR091', 'jefe', @h, 'Administrador')",
                    "@h", Seguridad.CrearHash("clave-del-jefe"))
        For i As Integer = 1 To Seguridad.IntentosMaximos
            Dim intento As String = "intento-" & i.ToString()
            Assert.ThrowsException(Of UnauthorizedAccessException)(Function() Seguridad.Autorizar("jefe", intento, Seguridad.AccionDescuento))
        Next
        ' Bloqueado: ni con la clave correcta autoriza hasta que pase el tiempo.
        Assert.ThrowsException(Of UnauthorizedAccessException)(Function() Seguridad.Autorizar("jefe", "clave-del-jefe", Seguridad.AccionDescuento))
        BD.Ejecutar("UPDATE usuarios SET bloqueado_hasta = NULL WHERE nombre = 'jefe'")
        Assert.AreEqual("jefe", Seguridad.Autorizar("jefe", "clave-del-jefe", Seguridad.AccionDescuento).Administrador)
    End Sub

End Class
