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
        Try
            BorrarBase()
            BD.AsegurarEsquema()
            _hayMySql = True
        Catch ex As Exception
            _hayMySql = False
            _motivo = ex.Message
        End Try
    End Sub

    <ClassCleanup>
    Public Shared Sub Terminar()
        If _hayMySql Then BorrarBase()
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
        If Not _hayMySql Then Assert.Inconclusive("No hay MySQL para las pruebas: " & _motivo)
        Seguridad.UsuarioActual = "admin"
        Seguridad.TipoActual = "Administrador"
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
        Dim tot As TotalesVenta = TotalesVenta.Calcular(t.Lineas, 0D, 15D)
        t.Subtotal = tot.Subtotal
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
    Public Sub LosUsuariosDeDemostracionDebenCambiarLaClave()
        Assert.AreEqual(2L, Contar("SELECT COUNT(*) FROM usuarios WHERE cambiar_clave = 1 AND nombre IN ('admin', 'cajero')"))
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
        t.Lineas.Add(New LineaVenta() With {.Codigo = sinStock, .Descripcion = "Sin stock", .Cantidad = 2, .Precio = 50D})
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

        Assert.ThrowsException(Of UnauthorizedAccessException)(Sub() Ventas.Anular(numero, ""))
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
    Public Sub EditarElStockDeUnProducto_QuedaEnElKardex()
        Dim codigo As String = NuevoProducto(8)
        Assert.IsTrue(Inventario.GuardarProducto(False, codigo, DBNull.Value, "Producto editado", "Editado", "Accesorios", 120D, 11, 2))

        Assert.AreEqual(11, Stock(codigo))
        Assert.AreEqual(1L, Contar("SELECT COUNT(*) FROM movimientos_inventario WHERE producto_codigo = @c AND tipo = 'Ajuste' AND cantidad = 3 AND stock_resultante = 11", "@c", codigo))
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

End Class
