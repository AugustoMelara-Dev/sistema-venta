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

    Private Shared ReadOnly BasePruebas As String = Entorno.BasePruebas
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
            ' En GitHub se guarda el detalle completo (dónde falló) para poder arreglarlo sin el servidor a mano.
            _motivo = If(Environment.GetEnvironmentVariable("SISTEMAVENTA_PRUEBAS_EXIGIR") = "1", ex.ToString(), ex.Message)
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
        Using cn As New MySqlConnector.MySqlConnection(BD.CadenaConexion(False))
            cn.Open()
            Using cmd As New MySqlConnector.MySqlCommand("DROP DATABASE IF EXISTS `" & BasePruebas & "`", cn)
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

    Private Shared Function Venta(codigo As String, cantidad As Decimal, precio As Decimal) As DatosTicket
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
    Public Sub ElLogo_SeGuardaEnLaBase_SeReemplazaYSeQuita()
        Dim png As Byte()
        Using b As New Drawing.Bitmap(900, 300)
            Using g As Drawing.Graphics = Drawing.Graphics.FromImage(b)
                g.Clear(Drawing.Color.Navy)
            End Using
            Dim archivo As String = IO.Path.Combine(IO.Path.GetTempPath(), "logo_prueba_" & Guid.NewGuid().ToString("N") & ".png")
            b.Save(archivo, Drawing.Imaging.ImageFormat.Png)
            Try
                Logo.GuardarArchivo(archivo)
            Finally
                IO.File.Delete(archivo)
            End Try
        End Using
        Logo.Olvidar()
        png = Logo.Bytes()
        Assert.IsNotNull(png, "el logo se lee de la base")
        Using img As Drawing.Image = Logo.Imagen()
            Assert.AreEqual(600, img.Width, "se guarda achicado a 600 px")
            Assert.AreEqual(200, img.Height)
        End Using
        ' Otra imagen reemplaza a la anterior: siempre hay un solo logo.
        Using b As New Drawing.Bitmap(100, 100)
            Logo.GuardarImagen(b)
        End Using
        Assert.AreEqual(1L, Contar("SELECT COUNT(*) FROM logo_negocio"))
        Using img As Drawing.Image = Logo.Imagen()
            Assert.AreEqual(100, img.Width)
        End Using
        Logo.Quitar()
        Assert.IsFalse(Logo.Existe)
        Assert.AreEqual(0L, Contar("SELECT COUNT(*) FROM logo_negocio"))
    End Sub

    <TestMethod>
    Public Sub UnArchivoQueNoEsImagen_NoSeAceptaComoLogo()
        Dim archivo As String = IO.Path.Combine(IO.Path.GetTempPath(), "no_es_logo_" & Guid.NewGuid().ToString("N") & ".png")
        IO.File.WriteAllText(archivo, "esto no es una imagen")
        Try
            Dim ex As InvalidOperationException = Assert.ThrowsException(Of InvalidOperationException)(Sub() Logo.GuardarArchivo(archivo))
            StringAssert.Contains(ex.Message, "no es una imagen")
        Finally
            IO.File.Delete(archivo)
        End Try
        Assert.AreEqual(0L, Contar("SELECT COUNT(*) FROM logo_negocio"))
    End Sub

    <TestMethod>
    Public Sub LaBaseQuedaEnLaVersion16()
        Assert.AreEqual(16, BD.VersionEsquema)
        Assert.AreEqual("16", Convert.ToString(BD.Escalar("SELECT valor FROM ajustes WHERE clave = 'esquema.version'")))
        Assert.AreEqual(1L, Contar("SELECT COUNT(*) FROM information_schema.TABLES WHERE TABLE_SCHEMA = @b AND TABLE_NAME = 'logo_negocio'", "@b", BasePruebas))
    End Sub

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

    ' ------------------------------------------------------------------ contraseña olvidada

    ''' <summary>Crea un administrador bloqueado e inactivo con una clave que "se olvidó".</summary>
    Private Shared Function AdministradorOlvidado() As String
        _siguiente += 1
        Dim nombre As String = "olvido" & _siguiente.ToString()
        BD.Ejecutar("INSERT INTO usuarios (codigo, nombre, clave_hash, tipo, activo, intentos_fallidos, bloqueado_hasta) " &
                    "VALUES (@c, @n, @h, 'Administrador', 0, 3, NOW() + INTERVAL 1 HOUR)",
                    "@c", "OLV" & _siguiente.ToString(), "@n", nombre, "@h", Seguridad.CrearHash("clave-olvidada"))
        Return nombre
    End Function

    Private Shared Function ClaveGuardada(nombre As String) As String
        Return Convert.ToString(BD.Escalar("SELECT clave_hash FROM usuarios WHERE nombre = @n", "@n", nombre))
    End Function

    <TestMethod>
    Public Sub ClaveOlvidada_ConLaCuentaDelServidor_ElAdministradorVuelveAEntrar()
        Dim nombre As String = AdministradorOlvidado()
        Seguridad.RestablecerClaveConServidor(AppConfig.BdUsuario, AppConfig.BdClave, nombre, "clave-nueva-1")
        Dim fila As DataRow = BD.Consultar("SELECT clave_hash, activo, intentos_fallidos, bloqueado_hasta, cambiar_clave FROM usuarios WHERE nombre = @n", "@n", nombre).Rows(0)
        Assert.IsTrue(Seguridad.VerificarClave("clave-nueva-1", Convert.ToString(fila("clave_hash"))), "La clave nueva tiene que servir.")
        Assert.IsFalse(Seguridad.VerificarClave("clave-olvidada", Convert.ToString(fila("clave_hash"))), "La clave vieja ya no sirve.")
        Assert.AreEqual(1, Convert.ToInt32(fila("activo")), "Queda activo para poder entrar.")
        Assert.AreEqual(0, Convert.ToInt32(fila("intentos_fallidos")))
        Assert.IsTrue(IsDBNull(fila("bloqueado_hasta")), "Se quita el bloqueo por intentos fallidos.")
        Assert.AreEqual(0, Convert.ToInt32(fila("cambiar_clave")), "La eligió quien la restableció: no se la vuelve a pedir.")
        Dim anotado As Long = Convert.ToInt64(BD.Escalar("SELECT COUNT(*) FROM bitacora WHERE accion = 'Clave restablecida' AND detalle LIKE @d", "@d", "%" & nombre & "%"))
        Assert.AreEqual(1L, anotado, "Queda anotado en la bitácora.")
        Assert.IsNull(Seguridad.VerificarBitacora(), "La bitácora sigue encadenada.")
    End Sub

    <TestMethod>
    Public Sub ClaveOlvidada_ConUnaCuentaDelServidorEquivocada_NoCambiaNada()
        Dim nombre As String = AdministradorOlvidado()
        Dim antes As String = ClaveGuardada(nombre)
        Assert.ThrowsException(Of UnauthorizedAccessException)(
            Sub() Seguridad.RestablecerClaveConServidor(AppConfig.BdUsuario, AppConfig.BdClave & "-equivocada", nombre, "clave-nueva-2"))
        Assert.AreEqual(antes, ClaveGuardada(nombre))
    End Sub

    <TestMethod>
    Public Sub ClaveOlvidada_ConLaCuentaPropiaDelPrograma_SeRechaza()
        ' La cuenta que usa el programa la tiene cualquier caja: no prueba que quien pide sea el dueño del servidor.
        Dim nombre As String = AdministradorOlvidado()
        Dim antes As String = ClaveGuardada(nombre)
        Assert.ThrowsException(Of UnauthorizedAccessException)(
            Sub() Seguridad.RestablecerClaveConServidor(BD.UsuarioPropio, "cualquier-clave", nombre, "clave-nueva-3"))
        Assert.AreEqual(antes, ClaveGuardada(nombre))
    End Sub

    <TestMethod>
    Public Sub ClaveOlvidada_SoloSeRestableceLaDeUnAdministrador()
        Dim antes As String = ClaveGuardada("cajero")
        Assert.ThrowsException(Of ArgumentException)(
            Sub() Seguridad.RestablecerClaveConServidor(AppConfig.BdUsuario, AppConfig.BdClave, "cajero", "clave-nueva-4"))
        Assert.AreEqual(antes, ClaveGuardada("cajero"))
    End Sub

    <TestMethod>
    Public Sub ClaveOlvidada_UnaClaveNuevaCortaSeRechaza()
        Dim nombre As String = AdministradorOlvidado()
        Dim antes As String = ClaveGuardada(nombre)
        Assert.ThrowsException(Of ArgumentException)(
            Sub() Seguridad.RestablecerClaveConServidor(AppConfig.BdUsuario, AppConfig.BdClave, nombre, "corta"))
        Assert.AreEqual(antes, ClaveGuardada(nombre))
    End Sub

    <TestMethod>
    Public Sub MasVendidos_UnaFilaPorProductoConSuNombreActual()
        Dim codigo As String = NuevoProducto(20)
        Dim t1 As DatosTicket = Venta(codigo, 2, 100D)
        t1.Lineas(0).Descripcion = codigo            ' una venta vieja que guardó el código como descripción
        Ventas.Guardar(t1, "")
        Dim t2 As DatosTicket = Venta(codigo, 3, 100D)
        t2.Lineas(0).Descripcion = "Nombre anterior"  ' el producto se llamaba distinto
        Ventas.Guardar(t2, "")
        BD.Ejecutar("UPDATE productos SET descripcion = 'Nombre de hoy' WHERE codigo = @c", "@c", codigo)
        Dim filas = PantallaInicio.MasVendidos(DateTime.Today).Rows.Cast(Of DataRow)().
            Where(Function(f) Convert.ToString(f("Producto")) = "Nombre de hoy" OrElse Convert.ToString(f("Producto")) = codigo OrElse
                              Convert.ToString(f("Producto")) = "Nombre anterior").ToList()
        Assert.AreEqual(1, filas.Count, "un producto, una fila")
        Assert.AreEqual("Nombre de hoy", Convert.ToString(filas(0)("Producto")))
        Assert.AreEqual(5D, Convert.ToDecimal(filas(0)("Unidades")))
    End Sub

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
        Dim b As New MySqlConnector.MySqlConnectionStringBuilder(BD.CadenaConexion())
        Assert.AreEqual(MySqlConnector.MySqlSslMode.Preferred, b.SslMode)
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
    Public Sub UnPrecioRebajado_NecesitaAutorizacionYQuedaAnotado()
        Dim codigo As String = NuevoProducto(10)
        Dim rebajada = Function() As DatosTicket
                           Dim t As DatosTicket = Venta(codigo, 2, 80D)
                           t.Lineas(0).PrecioLista = 100D
                           Return Totalizar(t)
                       End Function
        Seguridad.UsuarioActual = "cajero"
        Seguridad.TipoActual = "Empleado"
        Assert.ThrowsException(Of UnauthorizedAccessException)(Function() Ventas.Guardar(rebajada(), ""))
        Assert.AreEqual(10, Stock(codigo))

        Dim conPermiso As DatosTicket = rebajada()
        conPermiso.AutorizacionPrecio = Seguridad.Autorizar("admin", ClaveAdmin, Seguridad.AccionDescuento)
        Dim numero As Integer = Ventas.Guardar(conPermiso, "")
        Assert.AreEqual(184D, Ventas.Cargar(numero).Total)                        ' 2 x 80 + 15 %
        Assert.AreEqual(100D, Ventas.Cargar(numero).Lineas(0).PrecioLista)
        Assert.AreEqual(1L, Contar("SELECT COUNT(*) FROM bitacora WHERE accion = 'Precio rebajado' AND usuario = 'cajero' AND autorizado_por = 'admin' AND detalle LIKE @d",
                                   "@d", "Ticket " & numero.ToString("000000") & "%"))
        ' El ticket dice cuál era el precio de lista.
        Assert.IsTrue(ImpresorTicket.Componer(Ventas.Cargar(numero)).Any(Function(r) r.Texto.Contains("antes " & 100D.ToString("N2"))))
    End Sub

    <TestMethod>
    Public Sub UnPrecioRebajado_DebeSerMenorYConElPrecioDeListaVerdadero()
        Dim codigo As String = NuevoProducto(10)
        Dim igual As DatosTicket = Venta(codigo, 1, 100D)
        igual.Lineas(0).PrecioLista = 100D
        Assert.ThrowsException(Of ArgumentException)(Function() Ventas.Guardar(Totalizar(igual), ""))
        ' Con un precio de lista inventado (el producto vale 100), no pasa.
        Dim falso As DatosTicket = Venta(codigo, 1, 90D)
        falso.Lineas(0).PrecioLista = 95D
        Assert.ThrowsException(Of PrecioCambiadoException)(Function() Ventas.Guardar(Totalizar(falso), ""))
        Assert.AreEqual(10, Stock(codigo))
    End Sub

    Private Shared Function StockExacto(codigo As String) As Decimal
        Return Convert.ToDecimal(BD.Escalar("SELECT stock FROM productos WHERE codigo = @c", "@c", codigo))
    End Function

    <TestMethod>
    Public Sub UnProductoPorPeso_SeVendeConDecimalesYSeDevuelve()
        CajaNueva(0D)
        Dim codigo As String = NuevoProducto(5, 40D)
        Catalogo.GuardarOpciones(codigo, New OpcionesProducto() With {.Fraccionable = True, .Unidad = "kg"})
        Assert.AreEqual(5.25D, Inventario.Mover(codigo, "Entrada", 0.25D, "Saco abierto"))
        Dim numero As Integer = Ventas.Guardar(Venta(codigo, 1.5D, 40D), "")   ' 60 + 15 % = 69
        Assert.AreEqual(3.75D, StockExacto(codigo))
        Dim t As DatosTicket = Ventas.Cargar(numero)
        Assert.AreEqual(1.5D, t.Lineas(0).Cantidad)
        Assert.AreEqual(69D, t.Total)
        ' Se devuelve medio kilo: vuelve al stock con sus decimales.
        Dim r As ResultadoDevolucion = Devoluciones.Registrar(numero,
            {New LineaDevolucion() With {.DetalleId = Linea(numero, codigo), .Cantidad = 0.5D}}, "Sobró")
        Assert.AreEqual(23D, r.Total)
        Assert.AreEqual(4.25D, StockExacto(codigo))
        Assert.AreEqual(-1.5D, Convert.ToDecimal(BD.Escalar(
            "SELECT cantidad FROM movimientos_inventario WHERE producto_codigo = @c AND tipo = 'Venta'", "@c", codigo)))
        ' Con medio kilo en stock no puede pasar a venderse por unidades enteras.
        Assert.ThrowsException(Of InvalidOperationException)(Sub() Catalogo.GuardarOpciones(codigo, New OpcionesProducto()))
    End Sub

    <TestMethod>
    Public Sub UnProductoPorUnidad_NoAceptaDecimales()
        Dim codigo As String = NuevoProducto(10)
        Assert.ThrowsException(Of ArgumentException)(Function() Ventas.Guardar(Venta(codigo, 1.5D, 100D), ""))
        Assert.ThrowsException(Of ArgumentException)(Function() Inventario.Mover(codigo, "Entrada", 0.5D, "Prueba"))
        ' Más de 3 decimales no se acepta ni en un producto por peso.
        Catalogo.GuardarOpciones(codigo, New OpcionesProducto() With {.Fraccionable = True})
        Assert.ThrowsException(Of ArgumentException)(Function() Inventario.Mover(codigo, "Entrada", 0.0005D, "Prueba"))
        Assert.AreEqual(10, Stock(codigo))
    End Sub

    <TestMethod>
    Public Sub UnaCompraPorPeso_SumaDecimalesAlStock()
        Dim codigo As String = NuevoProducto(2, 40D)
        Catalogo.GuardarOpciones(codigo, New OpcionesProducto() With {.Fraccionable = True, .Unidad = "kg"})
        Dim proveedor As Integer = ProveedorPrueba()
        Compras.Registrar(proveedor, "F-PESO", {New LineaCompra(codigo, 12.5D, 30D)}, "", False)
        Assert.AreEqual(14.5D, StockExacto(codigo))
        Dim otro As String = NuevoProducto(2)
        Assert.ThrowsException(Of ArgumentException)(Function() Compras.Registrar(proveedor, "F-PESO2", {New LineaCompra(otro, 1.5D, 30D)}, "", False))
    End Sub

    <TestMethod>
    Public Sub LaBascula_SeConfiguraParaTodasLasCajasYEncuentraElProductoSinCeros()
        Bascula.Guardar(Bascula.ModoPeso, 5)
        Assert.AreEqual(Bascula.ModoPeso, Bascula.Modo())
        Assert.AreEqual(5, Bascula.DigitosProducto())
        Assert.ThrowsException(Of ArgumentException)(Sub() Bascula.Guardar(Bascula.ModoPeso, 7))
        ' La etiqueta dice 45678 y el producto tiene el código 45678; también con ceros adelante.
        BD.Ejecutar("INSERT INTO productos (codigo, descripcion, nombre, genero, precio, stock, stock_minimo, fraccionable, unidad) " &
                    "VALUES ('45678', 'Queso por libra', '', 'General', 40, 10, 0, 1, 'lb')")
        Dim l As LecturaBascula = Bascula.Leer("2045678009953", Bascula.Modo(), Bascula.DigitosProducto())
        Assert.AreEqual(0.995D, l.Valor)
        Assert.AreEqual("45678", Convert.ToString(Bascula.Producto(l.Codigo)("codigo")))
        Assert.AreEqual("45678", Convert.ToString(Bascula.Producto("045678")("codigo")))
        Assert.IsNull(Bascula.Producto("99999"))
        Bascula.Guardar(Bascula.ModoNinguno, 5)
        Assert.AreEqual(Bascula.ModoNinguno, Bascula.Modo())
        ' Un cajero no cambia la báscula.
        Seguridad.UsuarioActual = "cajero" : Seguridad.TipoActual = "Empleado"
        Assert.ThrowsException(Of UnauthorizedAccessException)(Sub() Bascula.Guardar(Bascula.ModoNinguno, 5))
    End Sub

    <TestMethod>
    Public Sub UnPedido_LlegaPorPartesYCadaEntregaEsUnaCompra()
        Dim a As String = NuevoProducto(0)
        Dim b As String = NuevoProducto(0)
        Dim prov As Integer = ProveedorPrueba()
        Dim pedido As Integer = PedidosCompra.Crear(prov, {New LineaCompra(a, 10, 50D), New LineaCompra(b, 4, 20D)}, "Llega el jueves")
        Assert.AreEqual(0, Stock(a))                                   ' pedir no toca el stock
        Assert.AreEqual(0D, CuentasPorPagar.Saldo(prov))

        ' Primera entrega: 6 de A al crédito.
        Dim c1 As Integer = PedidosCompra.Recibir(pedido, "F-1", {New LineaCompra(a, 6, 50D)}, "", True)
        Assert.AreEqual(6, Stock(a))
        Assert.AreEqual(PedidosCompra.Parcial, PedidosCompra.Cargar(pedido).Estado)
        Assert.AreEqual(300D, CuentasPorPagar.Saldo(prov))
        Assert.AreEqual(pedido, Convert.ToInt32(BD.Escalar("SELECT pedido_id FROM compras WHERE id = @c", "@c", c1)))
        ' No se recibe más de lo que falta ni un producto que no está en el pedido.
        Assert.ThrowsException(Of InvalidOperationException)(Function() PedidosCompra.Recibir(pedido, "F-2", {New LineaCompra(a, 5, 50D)}))
        Dim otro As String = NuevoProducto(0)
        Assert.ThrowsException(Of InvalidOperationException)(Function() PedidosCompra.Recibir(pedido, "F-2", {New LineaCompra(otro, 1, 50D)}))
        Assert.AreEqual(6, Stock(a))

        ' Segunda entrega: el resto. El pedido queda recibido y ya no aparece en pendientes.
        PedidosCompra.Recibir(pedido, "F-2", {New LineaCompra(a, 4, 52D), New LineaCompra(b, 4, 20D)})
        Assert.AreEqual(10, Stock(a))
        Assert.AreEqual(4, Stock(b))
        Assert.AreEqual(PedidosCompra.Recibido, PedidosCompra.Cargar(pedido).Estado)
        Assert.IsFalse(PedidosCompra.Pendientes().Rows.Cast(Of DataRow)().Any(Function(f) Convert.ToInt32(f(0)) = pedido))
        Assert.ThrowsException(Of InvalidOperationException)(Function() PedidosCompra.Recibir(pedido, "F-3", {New LineaCompra(a, 1, 50D)}))

        ' Anular la primera entrega devuelve esas 6 a lo que falta.
        Compras.Anular(c1, "Factura equivocada")
        Dim p As PedidoCompra = PedidosCompra.Cargar(pedido)
        Assert.AreEqual(PedidosCompra.Parcial, p.Estado)
        Assert.AreEqual(6D, p.Lineas.First(Function(l) l.Codigo = a).Falta)
        Assert.AreEqual(0D, CuentasPorPagar.Saldo(prov))
    End Sub

    <TestMethod>
    Public Sub UnPedidoCerrado_YaNoRecibe()
        Dim a As String = NuevoProducto(0)
        Dim pedido As Integer = PedidosCompra.Crear(ProveedorPrueba(), {New LineaCompra(a, 10, 50D)})
        PedidosCompra.Recibir(pedido, "", {New LineaCompra(a, 3, 50D)})
        Assert.ThrowsException(Of ArgumentException)(Sub() PedidosCompra.Cerrar(pedido, " "))
        PedidosCompra.Cerrar(pedido, "El proveedor no tenía más")
        Assert.AreEqual(PedidosCompra.Cerrado, PedidosCompra.Cargar(pedido).Estado)
        Assert.ThrowsException(Of InvalidOperationException)(Function() PedidosCompra.Recibir(pedido, "", {New LineaCompra(a, 1, 50D)}))
        Assert.ThrowsException(Of InvalidOperationException)(Sub() PedidosCompra.Cerrar(pedido, "Otra vez"))
        Assert.AreEqual(3, Stock(a))
        Assert.AreEqual(1L, Contar("SELECT COUNT(*) FROM bitacora WHERE accion = 'Pedido cerrado' AND detalle LIKE @d", "@d", "Pedido N° " & pedido & ":%"))
        ' Un pedido no lleva servicios.
        Dim servicio As String = NuevoProducto(0)
        BD.Ejecutar("UPDATE productos SET controla_stock = 0 WHERE codigo = @c", "@c", servicio)
        Assert.ThrowsException(Of InvalidOperationException)(Function() PedidosCompra.Crear(ProveedorPrueba(), {New LineaCompra(servicio, 1, 5D)}))
    End Sub

    <TestMethod>
    Public Sub UnaCopiaConMuchasFilas_SeEscribeYSeRestauraPorTandas()
        ' 4,500 productos: la copia y la restauración van de a 2,000 filas, así que se cruzan dos cortes.
        ' Números del 1 al 4500 (sirve en MySQL y en MariaDB).
        Const Digitos As String = "(SELECT 0 d UNION ALL SELECT 1 UNION ALL SELECT 2 UNION ALL SELECT 3 UNION ALL SELECT 4 " &
                                  "UNION ALL SELECT 5 UNION ALL SELECT 6 UNION ALL SELECT 7 UNION ALL SELECT 8 UNION ALL SELECT 9)"
        BD.Ejecutar("INSERT INTO productos (codigo, descripcion, nombre, genero, precio, stock, stock_minimo, costo) " &
                    "SELECT CONCAT('T', LPAD(n, 5, '0')), CONCAT('Café <', n, '> & \""x\""', CHAR(10), 'ñ 😀'), '', 'General', n / 100, n, 0, 0 " &
                    "FROM (SELECT 1 + a.d + 10 * b.d + 100 * c.d + 1000 * e.d AS n FROM " & Digitos & " a, " & Digitos & " b, " & Digitos & " c, " & Digitos & " e) x " &
                    "WHERE n <= 4500")
        Dim total As Long = Contar("SELECT COUNT(*) FROM productos")
        Dim archivo As String = Respaldo.CrearEnCarpeta("prueba-tandas")
        Assert.IsTrue(Respaldo.Comprobar(archivo) >= total)

        BD.Ejecutar("DELETE FROM productos WHERE codigo LIKE 'T%'")
        Respaldo.Restaurar(archivo)

        Assert.AreEqual(total, Contar("SELECT COUNT(*) FROM productos"))
        Assert.AreEqual("Café <2001> & ""x""" & vbLf & "ñ 😀", Convert.ToString(BD.Escalar("SELECT descripcion FROM productos WHERE codigo = 'T02001'")))
        Assert.AreEqual(45D, Convert.ToDecimal(BD.Escalar("SELECT precio FROM productos WHERE codigo = 'T04500'")))
    End Sub

    <TestMethod>
    Public Sub UnaCopiaCortada_NoSeRestaura()
        Dim archivo As String = Respaldo.CrearEnCarpeta("prueba-cortada")
        ' Se descomprime, se corta a la mitad y se vuelve a comprimir: el encabezado está bien, el resto no.
        Dim xml As Byte()
        Using fs As New IO.FileStream(archivo, IO.FileMode.Open), gz As New IO.Compression.GZipStream(fs, IO.Compression.CompressionMode.Decompress), ms As New IO.MemoryStream()
            gz.CopyTo(ms)
            xml = ms.ToArray()
        End Using
        Using fs As New IO.FileStream(archivo, IO.FileMode.Create), gz As New IO.Compression.GZipStream(fs, IO.Compression.CompressionMode.Compress)
            gz.Write(xml, 0, CInt(xml.Length * 0.8))
        End Using
        Dim productos As Long = Contar("SELECT COUNT(*) FROM productos")
        NuevoProducto(1)

        Assert.ThrowsException(Of InvalidOperationException)(Function() Respaldo.Comprobar(archivo))
        Assert.ThrowsException(Of InvalidOperationException)(Function() Respaldo.Restaurar(archivo))
        Assert.AreEqual(productos + 1, Contar("SELECT COUNT(*) FROM productos"), "Si la copia falla a la mitad, la base queda como estaba.")
    End Sub

    <TestMethod>
    Public Sub LaPruebaSemanal_LeeLaUltimaCopiaYAvisaSiFalla()
        Dim carpeta As String = IO.Path.Combine(_carpetaCopias, "semanal-" & Guid.NewGuid().ToString("N"))
        IO.Directory.CreateDirectory(carpeta)
        Assert.IsTrue(Respaldo.AvisosEn(carpeta, DateTime.Now).Any(Function(a) a.StartsWith("No hay ninguna copia")))
        Assert.IsFalse(Respaldo.ProbarUltimaEn(carpeta).Ok)

        Dim archivo As String = IO.Path.Combine(carpeta, Respaldo.NombreArchivo("prueba"))
        Respaldo.Crear(archivo)
        Dim r As ResultadoPrueba = Respaldo.ProbarUltimaEn(carpeta)
        Assert.IsTrue(r.Ok, r.Mensaje)
        Assert.AreEqual(IO.Path.GetFileName(archivo), r.Archivo)
        Dim guardada As ResultadoPrueba = Respaldo.UltimaPruebaEn(carpeta)
        Assert.IsTrue(guardada.Ok)
        Assert.AreEqual(0, Respaldo.AvisosEn(carpeta, DateTime.Now).Count)
        ' Dos días sin copia nueva: aviso.
        Assert.IsTrue(Respaldo.AvisosEn(carpeta, DateTime.Now.AddHours(Respaldo.HorasSinCopiaAviso + 1)).Any(Function(a) a.StartsWith("La última copia")))

        ' Una copia dañada no pasa la prueba y el aviso lo dice.
        Dim bytes As Byte() = IO.File.ReadAllBytes(archivo)
        IO.File.WriteAllBytes(archivo, bytes.Take(bytes.Length \ 2).ToArray())
        Assert.IsFalse(Respaldo.ProbarUltimaEn(carpeta).Ok)
        Assert.IsFalse(Respaldo.UltimaPruebaEn(carpeta).Ok)
        Assert.IsTrue(Respaldo.AvisosEn(carpeta, DateTime.Now).Any(Function(a) a.StartsWith("La prueba de la copia")))
        ' El archivo del resultado no cuenta como copia.
        Assert.AreEqual(1, Respaldo.CopiasEn(carpeta).Count)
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

    ' ------------------------------------------------------------------ roles y permisos (versión 3)

    Private Shared Sub Usuario(codigo As String, nombre As String, rol As String)
        BD.Ejecutar("INSERT IGNORE INTO usuarios (codigo, nombre, clave_hash, tipo) VALUES (@c, @n, @h, @t)",
                    "@c", codigo, "@n", nombre, "@h", Seguridad.CrearHash("clave-de-" & nombre), "@t", rol)
    End Sub

    <TestMethod>
    Public Sub CadaRolNaceConSusPermisos()
        CollectionAssert.AreEquivalent(Roles.PorOmision(Roles.Cajero), Seguridad.PermisosDeRol(Roles.Cajero))
        CollectionAssert.AreEquivalent(Roles.PorOmision(Roles.Supervisor), Seguridad.PermisosDeRol(Roles.Supervisor))
        Assert.AreEqual(Permiso.Todos.Count, Seguridad.PermisosDeRol(Roles.Administrador).Count)
        ' Volver a migrar no devuelve un permiso que el administrador quitó.
        Seguridad.GuardarPermisos(Roles.Contador, Roles.PorOmision(Roles.Contador).Where(Function(p) p <> Permiso.Credito))
        Try
            BD.AsegurarEsquema()
            Assert.IsFalse(Seguridad.PermisosDeRol(Roles.Contador).Contains(Permiso.Credito))
        Finally
            Seguridad.UsuarioActual = "admin"
            Seguridad.TipoActual = "Administrador"
            Seguridad.GuardarPermisos(Roles.Contador, Roles.PorOmision(Roles.Contador))
        End Try
    End Sub

    <TestMethod>
    Public Sub UnCajeroNoTocaElInventario_ElDeInventarioSi()
        Dim codigo As String = NuevoProducto(5)
        Usuario("UR201", "bodega", Roles.Inventario)
        Seguridad.UsuarioActual = "cajero"
        Seguridad.TipoActual = Roles.Cajero
        Assert.IsFalse(Seguridad.Puede(Permiso.Inventario))
        Assert.ThrowsException(Of UnauthorizedAccessException)(Sub() Seguridad.Exigir(Permiso.Inventario, "ajustar el stock"))
        Seguridad.UsuarioActual = "bodega"
        Seguridad.TipoActual = Roles.Inventario
        Assert.IsTrue(Seguridad.Puede(Permiso.Inventario))
        Seguridad.Exigir(Permiso.Inventario, "ajustar el stock")
        ' El rol se revisa en la base: si la pantalla cree que es de inventario pero es cajero, no pasa.
        Seguridad.UsuarioActual = "cajero"
        Seguridad.TipoActual = Roles.Inventario
        Assert.ThrowsException(Of UnauthorizedAccessException)(Sub() Seguridad.Exigir(Permiso.Inventario, "ajustar el stock"))
    End Sub

    <TestMethod>
    Public Sub UnContadorNoVende()
        Usuario("UR202", "contadora", Roles.Contador)
        Dim codigo As String = NuevoProducto(5)
        Seguridad.UsuarioActual = "contadora"
        Seguridad.TipoActual = Roles.Contador
        Assert.ThrowsException(Of UnauthorizedAccessException)(Function() Ventas.Guardar(Venta(codigo, 1, 100D), ""))
        Assert.AreEqual(5, Stock(codigo))
    End Sub

    <TestMethod>
    Public Sub UnSupervisorAutorizaConSuPin_UnCajeroNo()
        Usuario("UR203", "supervisora", Roles.Supervisor)
        Dim codigoSup As String = "UR203"
        Seguridad.CambiarPin(codigoSup, "4321")
        ' Con el PIN o con la contraseña.
        Assert.AreEqual("supervisora", Seguridad.Autorizar("supervisora", "4321", Seguridad.AccionDescuento).Administrador)
        Assert.AreEqual("supervisora", Seguridad.Autorizar("supervisora", "clave-de-supervisora", Seguridad.AccionSalidaEfectivo).Administrador)
        ' Un cajero no autoriza aunque sepa su propia clave.
        Assert.ThrowsException(Of UnauthorizedAccessException)(Function() Seguridad.Autorizar("cajero", "clave-del-cajero", Seguridad.AccionDescuento))
        ' Un PIN de letras o muy corto no se acepta.
        Assert.ThrowsException(Of ArgumentException)(Sub() Seguridad.CambiarPin(codigoSup, "12"))
        Assert.ThrowsException(Of ArgumentException)(Sub() Seguridad.CambiarPin(codigoSup, "abcd"))
        ' Un cajero no puede cambiar el PIN de otro.
        Seguridad.UsuarioActual = "cajero"
        Seguridad.TipoActual = Roles.Cajero
        Assert.ThrowsException(Of UnauthorizedAccessException)(Sub() Seguridad.CambiarPin(codigoSup, "9999"))
        ' Si al supervisor le quitan el permiso de descuentos, ya no los autoriza.
        Seguridad.UsuarioActual = "admin"
        Seguridad.TipoActual = "Administrador"
        Dim antes As List(Of String) = Seguridad.PermisosDeRol(Roles.Supervisor)
        Seguridad.GuardarPermisos(Roles.Supervisor, antes.Where(Function(p) p <> Permiso.Descontar))
        Try
            Assert.ThrowsException(Of UnauthorizedAccessException)(Function() Seguridad.Autorizar("supervisora", "4321", Seguridad.AccionDescuento))
        Finally
            Seguridad.GuardarPermisos(Roles.Supervisor, antes)
        End Try
    End Sub

    <TestMethod>
    Public Sub UnSupervisorDescuentaSinPedirAutorizacion()
        Usuario("UR204", "jefa", Roles.Supervisor)
        Dim codigo As String = NuevoProducto(5)
        Seguridad.UsuarioActual = "jefa"
        Seguridad.TipoActual = Roles.Supervisor
        Assert.IsTrue(Seguridad.PuedeSinAutorizacion(Seguridad.AccionDescuento))
        Dim t As DatosTicket = Venta(codigo, 1, 100D)
        t.DescuentoPorc = 15D
        Totalizar(t)
        Dim numero As Integer = Ventas.Guardar(t, "")
        Assert.AreEqual("jefa", Convert.ToString(BD.Escalar("SELECT descuento_autorizado_por FROM ventas WHERE id = @id", "@id", numero)))
    End Sub

    <TestMethod>
    Public Sub LaSesionSigueAlUsuarioAunqueLeCambienElNombre()
        Usuario("UR205", "pedro", Roles.Cajero)
        Dim id As Integer = Convert.ToInt32(BD.Escalar("SELECT id FROM usuarios WHERE codigo = 'UR205'"))
        Seguridad.IniciarSesion(id, "pedro", Roles.Cajero)
        Assert.AreEqual(id, Seguridad.UsuarioId)
        BD.Ejecutar("UPDATE usuarios SET nombre = 'pedro.luis' WHERE codigo = 'UR205'")
        Dim codigo As String = NuevoProducto(5)
        Dim numero As Integer = Ventas.Guardar(Venta(codigo, 1, 100D), "")
        Assert.AreEqual("pedro.luis", Seguridad.UsuarioActual)
        ' Otro usuario que tome el nombre viejo no hereda la sesión.
        Usuario("UR206", "pedro", Roles.Administrador)
        Seguridad.IniciarSesion(id, "pedro.luis", Roles.Cajero)
        BD.Ejecutar("UPDATE usuarios SET activo = 0 WHERE codigo = 'UR205'")
        Assert.ThrowsException(Of UnauthorizedAccessException)(Function() Ventas.Guardar(Venta(codigo, 1, 100D), ""))
        BD.Ejecutar("UPDATE usuarios SET activo = 0 WHERE codigo = 'UR206'")
    End Sub

    ' ------------------------------------------------------------------ bitácora encadenada

    <TestMethod>
    Public Sub LaBitacoraNotaSiAlguienLaCambiaOBorra()
        Seguridad.Anotar("Prueba", "uno", "")
        Seguridad.Anotar("Prueba", "dos", "")
        Seguridad.Anotar("Prueba", "tres", "")
        Assert.IsNull(Seguridad.VerificarBitacora())
        Dim id As Integer = Convert.ToInt32(BD.Escalar("SELECT id FROM bitacora WHERE accion = 'Prueba' AND detalle = 'dos' ORDER BY id DESC LIMIT 1"))
        BD.Ejecutar("UPDATE bitacora SET detalle = 'otro' WHERE id = @id", "@id", id)
        StringAssert.Contains(Seguridad.VerificarBitacora(), "cambiada")
        BD.Ejecutar("UPDATE bitacora SET detalle = 'dos' WHERE id = @id", "@id", id)
        Assert.IsNull(Seguridad.VerificarBitacora())
        ' Borrar una del medio o la última también se nota.
        Dim respaldo As DataTable = BD.Consultar("SELECT * FROM bitacora WHERE id = @id", "@id", id)
        BD.Ejecutar("DELETE FROM bitacora WHERE id = @id", "@id", id)
        StringAssert.Contains(Seguridad.VerificarBitacora(), "borró")
        Dim f As DataRow = respaldo.Rows(0)
        BD.Ejecutar("INSERT INTO bitacora (id, fecha, usuario, accion, detalle, autorizado_por, equipo, anterior, huella) " &
                    "VALUES (@id, @f, @u, @a, @d, @p, @e, @ant, @h)", "@id", f("id"), "@f", f("fecha"), "@u", f("usuario"),
                    "@a", f("accion"), "@d", f("detalle"), "@p", f("autorizado_por"), "@e", f("equipo"), "@ant", f("anterior"), "@h", f("huella"))
        Assert.IsNull(Seguridad.VerificarBitacora())
        Dim ultima As Integer = Convert.ToInt32(BD.Escalar("SELECT MAX(id) FROM bitacora"))
        respaldo = BD.Consultar("SELECT * FROM bitacora WHERE id = @id", "@id", ultima)
        BD.Ejecutar("DELETE FROM bitacora WHERE id = @id", "@id", ultima)
        Try
            StringAssert.Contains(Seguridad.VerificarBitacora(), "últimas")
        Finally
            f = respaldo.Rows(0)
            BD.Ejecutar("INSERT INTO bitacora (id, fecha, usuario, accion, detalle, autorizado_por, equipo, anterior, huella) " &
                        "VALUES (@id, @f, @u, @a, @d, @p, @e, @ant, @h)", "@id", f("id"), "@f", f("fecha"), "@u", f("usuario"),
                        "@a", f("accion"), "@d", f("detalle"), "@p", f("autorizado_por"), "@e", f("equipo"), "@ant", f("anterior"), "@h", f("huella"))
        End Try
        Assert.IsNull(Seguridad.VerificarBitacora())
    End Sub

    <TestMethod>
    Public Sub DosCajasAnotanALaVezSinRomperLaCadena()
        Dim bien As Integer = EnParalelo(8, Sub(i) Seguridad.Anotar("Paralelo", "anotación " & i.ToString(), ""))
        Assert.AreEqual(8, bien)
        Assert.IsNull(Seguridad.VerificarBitacora())
    End Sub

    ' ------------------------------------------------------------------ varias cajas

    <TestMethod>
    Public Sub CadaCajaTieneSuTurno_YElCorteDelDiaLasSuma()
        CajaNueva(100D)
        Dim codigo As String = NuevoProducto(20)
        Ventas.Guardar(Venta(codigo, 1, 100D), "")
        BD.Ejecutar("INSERT IGNORE INTO cajas (id, nombre, equipo) VALUES (2, 'Caja 2', 'OTRA-PC')")
        Caja.UsarCaja(2, "Caja 2")
        Try
            If Caja.TurnoAbiertoId() > 0 Then Caja.Cerrar(0D, "Cierre previo de la prueba")
            Assert.AreEqual(0, Caja.TurnoAbiertoId())
            Caja.Abrir(50D)
            Dim turno2 As Integer = Caja.TurnoAbiertoId()
            Ventas.Guardar(Venta(codigo, 2, 100D), "")
            Dim r2 As ResumenTurno = Caja.Resumen(turno2)
            Assert.AreEqual(2, r2.CajaId)
            Assert.AreEqual(50D + 230D, r2.Esperado)
            ' Cerrar la caja 2 dejando 50 de fondo: se retira el resto y el próximo turno lo sugiere.
            Dim texto As String = ""
            Dim contado As Decimal = Caja.SumarConteo(New Dictionary(Of Decimal, Integer) From {{200D, 1}, {50D, 1}, {20D, 1}, {10D, 1}}, texto)
            Assert.AreEqual(280D, contado)
            Assert.AreEqual("200x1; 50x1; 20x1; 10x1", texto)
            Assert.ThrowsException(Of ArgumentException)(Function() Caja.Cerrar(contado, "", Nothing, 300D, texto))
            Dim cierre As ResumenTurno = Caja.Cerrar(contado, "", Nothing, 50D, texto)
            Assert.AreEqual(230D, cierre.Retiro)
            Assert.AreEqual(50D, Caja.FondoSugerido())
            Assert.AreEqual(texto, cierre.Conteo)
        Finally
            Caja.UsarCaja(1, "Caja 1")
        End Try
        ' La caja 1 sigue abierta con su venta.
        Assert.IsTrue(Caja.TurnoAbiertoId() > 0)
        Dim dia As ResumenTurno = Caja.ResumenDelDia(Date.Today)
        Assert.IsTrue(dia.TotalVentas >= 115D + 230D)
    End Sub

    ' ------------------------------------------------------------------ devoluciones y notas de crédito

    Private Shared Function Linea(numero As Integer, codigo As String) As Integer
        Return Convert.ToInt32(BD.Escalar("SELECT id FROM detalle_venta WHERE venta_id = @v AND producto_codigo = @c", "@v", numero, "@c", codigo))
    End Function

    <TestMethod>
    Public Sub UnaDevolucionParcial_DevuelveStockYSaleDeLaCaja()
        CajaNueva(500D)
        Dim a As String = NuevoProducto(10)
        Dim b As String = NuevoProducto(10, 50D)
        Dim t As DatosTicket = Venta(a, 3, 100D)
        t.Lineas.Add(New LineaVenta() With {.Codigo = b, .Descripcion = "Otro", .Cantidad = 2, .Precio = 50D})
        Totalizar(t)
        Dim numero As Integer = Ventas.Guardar(t, "")            ' 400 + 15 % = 460
        Dim r As ResultadoDevolucion = Devoluciones.Registrar(numero,
            {New LineaDevolucion() With {.DetalleId = Linea(numero, a), .Cantidad = 1},
             New LineaDevolucion() With {.DetalleId = Linea(numero, b), .Cantidad = 2, .AlStock = False}}, "No le quedó")
        Assert.AreEqual(230D, r.Total)                           ' (100 + 100) + 15 %
        Assert.IsNull(r.NotaCredito)
        Assert.AreEqual(8, Stock(a))                             ' 10 - 3 + 1
        Assert.AreEqual(8, Stock(b))                             ' dañados: no vuelven
        Dim corte As ResumenTurno = Caja.Resumen(Caja.TurnoAbiertoId())
        Assert.AreEqual(500D + 460D - 230D, corte.Esperado)
        Assert.AreEqual(1, corte.CantidadDevoluciones)
        ' No se devuelve más de lo vendido, y con devoluciones ya no se anula.
        Assert.ThrowsException(Of InvalidOperationException)(Function() Devoluciones.Registrar(numero,
            {New LineaDevolucion() With {.DetalleId = Linea(numero, a), .Cantidad = 3}}, "Otra vez"))
        Assert.ThrowsException(Of InvalidOperationException)(Sub() Ventas.Anular(numero, "Ya no"))
        Assert.AreEqual(230D, Devoluciones.Cargar(r.Id).Total)
    End Sub

    <TestMethod>
    Public Sub UnaDevolucionReintentada_NoSeRegistraDosVeces()
        Dim a As String = NuevoProducto(10)
        Dim numero As Integer = Ventas.Guardar(Venta(a, 2, 100D), "")
        Dim uid As String = Guid.NewGuid().ToString()
        Dim lineas As LineaDevolucion() = {New LineaDevolucion() With {.DetalleId = Linea(numero, a), .Cantidad = 1}}
        Dim r1 As ResultadoDevolucion = Devoluciones.Registrar(numero, lineas, "Cambio", Nothing, uid)
        Dim r2 As ResultadoDevolucion = Devoluciones.Registrar(numero, lineas, "Cambio", Nothing, uid)
        Assert.AreEqual(r1.Id, r2.Id)
        Assert.AreEqual(9, Stock(a))
    End Sub

    <TestMethod>
    Public Sub UnCajeroDevuelveSoloConAutorizacion()
        Dim a As String = NuevoProducto(10)
        Dim numero As Integer = Ventas.Guardar(Venta(a, 2, 100D), "")
        Dim lineas As LineaDevolucion() = {New LineaDevolucion() With {.DetalleId = Linea(numero, a), .Cantidad = 1}}
        Seguridad.UsuarioActual = "cajero"
        Seguridad.TipoActual = Roles.Cajero
        Assert.ThrowsException(Of UnauthorizedAccessException)(Function() Devoluciones.Registrar(numero, lineas, "Cambio"))
        Dim aut As Autorizacion = Seguridad.Autorizar("admin", ClaveAdmin, Seguridad.AccionDevolver)
        Dim r As ResultadoDevolucion = Devoluciones.Registrar(numero, lineas, "Cambio", aut)
        Assert.AreEqual("admin", Convert.ToString(BD.Escalar("SELECT autorizado_por FROM devoluciones WHERE id = @id", "@id", r.Id)))
    End Sub

    <TestMethod>
    Public Sub ConCai_LaDevolucionEmiteNotaDeCreditoConSuPropioRango()
        PrenderFiscal(1, 100)
        Try
            Fiscal.AgregarAutorizacion(CaiPrueba, "000", AppConfig.FiscalPuntoEmision, 1, 50, DateTime.Today.AddMonths(6), Fiscal.TipoNotaCredito)
            Dim a As String = NuevoProducto(10)
            Dim numero As Integer = Ventas.Guardar(VentaFiscal(a, 2, 100D), "")
            Dim factura As String = Ventas.Cargar(numero).Fiscal.Numero
            Dim lineas As LineaDevolucion() = {New LineaDevolucion() With {.DetalleId = Linea(numero, a), .Cantidad = 1}}
            Dim r As ResultadoDevolucion = Devoluciones.Registrar(numero, lineas, "Defecto")
            Assert.IsNotNull(r.NotaCredito)
            Assert.AreEqual("000-" & AppConfig.FiscalPuntoEmision & "-06-00000001", r.NotaCredito.Numero)
            Assert.AreEqual(factura, r.NotaCredito.DocumentoReferencia)
            Assert.AreEqual(115D, Convert.ToDecimal(BD.Escalar("SELECT total FROM fiscal_documentos WHERE devolucion_id = @d", "@d", r.Id)))
            ' Una segunda devolución de la misma venta lleva otra nota.
            Dim r2 As ResultadoDevolucion = Devoluciones.Registrar(numero, lineas, "Defecto")
            Assert.AreEqual("000-" & AppConfig.FiscalPuntoEmision & "-06-00000002", r2.NotaCredito.Numero)
            Assert.AreEqual(factura, Fiscal.CargarNotaCredito(r2.Id).DocumentoReferencia)
            ' La factura sigue siendo la 01 de la venta.
            Assert.AreEqual(factura, Ventas.Cargar(numero).Fiscal.Numero)
            StringAssert.Contains(String.Join(vbLf, Devoluciones.Componer(Devoluciones.Cargar(r.Id)).Select(Function(x) x.Texto)), "NOTA DE CRÉDITO")
        Finally
            ApagarFiscal()
        End Try
    End Sub

    <TestMethod>
    Public Sub ConCai_SinRangoDeNotasDeCredito_NoDevuelveNada()
        PrenderFiscal(1, 100)
        Try
            Dim a As String = NuevoProducto(10)
            Dim numero As Integer = Ventas.Guardar(VentaFiscal(a, 2, 100D), "")
            Dim lineas As LineaDevolucion() = {New LineaDevolucion() With {.DetalleId = Linea(numero, a), .Cantidad = 1}}
            Assert.ThrowsException(Of InvalidOperationException)(Function() Devoluciones.Registrar(numero, lineas, "Defecto"))
            Assert.AreEqual(8, Stock(a))
            Assert.AreEqual(0L, Contar("SELECT COUNT(*) FROM devoluciones WHERE venta_id = @v", "@v", numero))
        Finally
            ApagarFiscal()
        End Try
    End Sub

    <TestMethod>
    Public Sub ConCai_UnaFacturaDeAyerNoSeAnula()
        PrenderFiscal(1, 100)
        Try
            Dim a As String = NuevoProducto(10)
            Dim numero As Integer = Ventas.Guardar(VentaFiscal(a, 1, 100D), "")
            BD.Ejecutar("UPDATE fiscal_documentos SET fecha = fecha - INTERVAL 1 DAY WHERE venta_id = @v", "@v", numero)
            Assert.ThrowsException(Of InvalidOperationException)(Sub() Ventas.Anular(numero, "Error"))
            Assert.AreEqual("Completada", Ventas.Cargar(numero).Estado)
        Finally
            ApagarFiscal()
        End Try
    End Sub

    <TestMethod>
    Public Sub ConCai_UnaVentaGrandePideIdentificarAlCliente()
        PrenderFiscal(1, 100)
        Try
            Dim a As String = NuevoProducto(10, 9000D)
            Assert.ThrowsException(Of InvalidOperationException)(Function() Ventas.Guardar(VentaFiscal(a, 1, 9000D), ""))
            Dim t As DatosTicket = VentaFiscal(a, 1, 9000D)
            t.ClienteDocumento = "0801199912345"
            Ventas.Guardar(t, "")
        Finally
            ApagarFiscal()
        End Try
    End Sub

    <TestMethod>
    Public Sub UnClienteExentoCompraSinIsv_UnoNormalNo()
        BD.Ejecutar("INSERT IGNORE INTO clientes (codigo, nombre, direccion, ruc, dni, celular, mail, exento, fecha_registro, fecha) " &
                    "VALUES ('CL901', 'Embajada', '', '', '', '', '', 1, CURDATE(), CURDATE())")
        Dim a As String = NuevoProducto(10)
        Dim t As DatosTicket = Venta(a, 1, 100D)
        t.ExentoDocumento = "OCE-2026-001"
        For Each l As LineaVenta In t.Lineas
            l.Impuesto = Impuestos.Exento
        Next
        Totalizar(t)
        Assert.AreEqual(100D, t.Total)
        ' Sin cliente exento, se rechaza.
        Assert.ThrowsException(Of InvalidOperationException)(Function() Ventas.Guardar(t, "CL001"))
        Dim numero As Integer = Ventas.Guardar(t, "CL901")
        Assert.AreEqual("OCE-2026-001", Convert.ToString(BD.Escalar("SELECT exento_documento FROM ventas WHERE id = @id", "@id", numero)))
        Assert.AreEqual(100D, Convert.ToDecimal(BD.Escalar("SELECT base_exenta FROM ventas WHERE id = @id", "@id", numero)))
        ' El número del documento sale en el ticket (también al reimprimir).
        Dim renglones As List(Of RenglonTicket) = ImpresorTicket.Componer(Ventas.Cargar(numero))
        Assert.IsTrue(renglones.Any(Function(x) x.Texto.Contains("OCE-2026-001")))
    End Sub

    ' ------------------------------------------------------------------ cola de impresión y libro en Excel

    <TestMethod>
    Public Sub UnTicketQueNoSeImprimio_QuedaEnLaColaHastaQueSale()
        BD.Ejecutar("UPDATE cola_impresion SET impreso = NOW() WHERE impreso IS NULL")
        Dim a As String = NuevoProducto(5)
        Dim numero As Integer = Ventas.Guardar(Venta(a, 1, 100D), "")
        ColaImpresion.Encolar(ColaImpresion.TipoVenta, numero, "Sin papel")
        Assert.AreEqual(1, ColaImpresion.CantidadPendiente())
        ' Si la impresora sigue fallando, queda pendiente con el error.
        Dim n As Integer = ColaImpresion.Reintentar(Sub(r) Throw New InvalidOperationException("Impresora apagada"))
        Assert.AreEqual(0, n)
        Assert.AreEqual(1, ColaImpresion.CantidadPendiente())
        Assert.AreEqual(1L, Contar("SELECT intentos FROM cola_impresion WHERE referencia = @r AND impreso IS NULL", "@r", numero))
        ' Cuando vuelve, sale (como COPIA si ya se había intentado imprimir).
        Dim impresos As New List(Of List(Of RenglonTicket))()
        n = ColaImpresion.Reintentar(Sub(r) impresos.Add(r))
        Assert.AreEqual(1, n)
        Assert.AreEqual(0, ColaImpresion.CantidadPendiente())
        Assert.IsTrue(impresos(0).Any(Function(x) x.Texto.Contains(numero.ToString("000000"))))
    End Sub

    <TestMethod>
    Public Sub ConCai_ElLibroEnExcelTraeLibroResumenYNumeracion()
        PrenderFiscal(1, 100)
        Dim ruta As String = IO.Path.Combine(IO.Path.GetTempPath(), "libro_" & Guid.NewGuid().ToString("N") & ".xlsx")
        Try
            Fiscal.AgregarAutorizacion(CaiPrueba, "000", AppConfig.FiscalPuntoEmision, 1, 50, DateTime.Today.AddMonths(6), Fiscal.TipoNotaCredito)
            Dim a As String = NuevoProducto(10)
            Dim numero As Integer = Ventas.Guardar(VentaFiscal(a, 2, 100D), "")
            Devoluciones.Registrar(numero, {New LineaDevolucion() With {.DetalleId = Linea(numero, a), .Cantidad = 1}}, "Defecto")
            Dim resumen As DataTable = Fiscal.ResumenIsv(Date.Today, Date.Today)
            Assert.AreEqual(1, resumen.Rows.Count)
            ' Las facturas suman y las notas de crédito restan (de todas las pruebas de hoy, al menos 230 - 115).
            Assert.IsTrue(Convert.ToInt64(resumen.Rows(0)("Notas de crédito")) >= 1)
            Fiscal.ExportarLibro(ruta, Date.Today, Date.Today)
            Using zip As IO.Compression.ZipArchive = IO.Compression.ZipFile.OpenRead(ruta)
                Using r As New IO.StreamReader(zip.GetEntry("xl/workbook.xml").Open())
                    Dim libro As String = r.ReadToEnd()
                    StringAssert.Contains(libro, "Libro de ventas")
                    StringAssert.Contains(libro, "Resumen ISV")
                    StringAssert.Contains(libro, "Numeración")
                End Using
            End Using
            ' Un cajero no exporta el libro.
            Seguridad.UsuarioActual = "cajero"
            Seguridad.TipoActual = Roles.Cajero
            Assert.ThrowsException(Of UnauthorizedAccessException)(Sub() Fiscal.ExportarLibro(ruta, Date.Today, Date.Today))
        Finally
            If IO.File.Exists(ruta) Then IO.File.Delete(ruta)
            ApagarFiscal()
        End Try
    End Sub

    ' ------------------------------------------------------------------ pagos mixtos y ventas en espera

    Private Shared Function VentaMixta(codigo As String, ParamArray pagos() As PagoVenta) As DatosTicket
        Dim t As DatosTicket = Venta(codigo, 2, 100D)          ' total 230
        t.MetodoPago = Ventas.MetodoMixto
        t.Pagos = pagos.ToList()
        t.Recibido = pagos.Sum(Function(p) p.Monto)
        Return t
    End Function

    <TestMethod>
    Public Sub UnPagoMixto_RepartePorFormaYElCorteSoloCuentaElEfectivo()
        CajaNueva(1000D)
        Dim a As String = NuevoProducto(10)
        Dim t As DatosTicket = VentaMixta(a, New PagoVenta("Tarjeta", 150D, "VOU-123"), New PagoVenta("Efectivo", 100D))
        Dim numero As Integer = Ventas.Guardar(t, "")
        Assert.AreEqual(Ventas.MetodoMixto, t.MetodoPago)
        Assert.AreEqual(20D, t.Cambio)                                  ' 100 en efectivo para 80 que faltaban
        Dim guardados As List(Of PagoVenta) = Ventas.PagosDe(numero)
        Assert.AreEqual(2, guardados.Count)
        Assert.AreEqual(80D, guardados.Single(Function(p) p.EsEfectivo).Monto)
        Assert.AreEqual(150D, guardados.Single(Function(p) p.Metodo = "Tarjeta").Monto)
        Assert.AreEqual(230D, guardados.Sum(Function(p) p.Monto))
        Dim r As ResumenTurno = Caja.Resumen(Caja.TurnoAbiertoId())
        Assert.AreEqual(80D, r.VentasEfectivo)
        Assert.AreEqual(150D, r.VentasTarjeta)
        Assert.AreEqual(1080D, r.Esperado)
        ' El ticket muestra cada forma de pago con su referencia y el cambio.
        Dim renglones As List(Of RenglonTicket) = ImpresorTicket.Componer(Ventas.Cargar(numero))
        Assert.IsTrue(renglones.Any(Function(x) x.Texto.Contains("VOU-123")))
        Assert.IsTrue(renglones.Any(Function(x) x.Texto.StartsWith("Cambio:") AndAlso x.Texto.Contains(ImpresorTicket.Dinero(20D))))
    End Sub

    <TestMethod>
    Public Sub UnPagoMixtoMalArmado_SeRechaza()
        CajaNueva(0D)
        Dim a As String = NuevoProducto(10)
        Dim antes As Long = Contar("SELECT COUNT(*) FROM ventas")
        ' Con tarjeta no se paga más que el total.
        Assert.ThrowsException(Of InvalidOperationException)(Sub() Ventas.Guardar(VentaMixta(a, New PagoVenta("Tarjeta", 300D)), ""))
        ' Lo que se paga no cubre el total.
        Assert.ThrowsException(Of InvalidOperationException)(Sub() Ventas.Guardar(VentaMixta(a, New PagoVenta("Tarjeta", 100D), New PagoVenta("Efectivo", 50D)), ""))
        ' Efectivo de más cuando la tarjeta ya cubre todo.
        Assert.ThrowsException(Of InvalidOperationException)(Sub() Ventas.Guardar(VentaMixta(a, New PagoVenta("Tarjeta", 230D), New PagoVenta("Efectivo", 50D)), ""))
        ' Forma de pago desconocida o monto cero.
        Assert.ThrowsException(Of ArgumentException)(Sub() Ventas.Guardar(VentaMixta(a, New PagoVenta("Cheque", 230D)), ""))
        Assert.ThrowsException(Of ArgumentException)(Sub() Ventas.Guardar(VentaMixta(a, New PagoVenta("Tarjeta", 0D), New PagoVenta("Efectivo", 230D)), ""))
        Assert.AreEqual(antes, Contar("SELECT COUNT(*) FROM ventas"))
        Assert.AreEqual(10L, Stock(a))
    End Sub

    <TestMethod>
    Public Sub AlAnularUnaVentaMixtaDeOtroTurno_SoloSaleElEfectivo()
        CajaNueva(500D)
        Dim a As String = NuevoProducto(10)
        Dim numero As Integer = Ventas.Guardar(VentaMixta(a, New PagoVenta("Transferencia", 150D, "TR-9"), New PagoVenta("Efectivo", 80D)), "")
        CajaNueva(200D)
        Ventas.Anular(numero, "Cliente se arrepintió")
        Dim r As ResumenTurno = Caja.Resumen(Caja.TurnoAbiertoId())
        Assert.AreEqual(80D, r.Salidas)
        Assert.AreEqual(120D, r.Esperado)
    End Sub

    <TestMethod>
    Public Sub UnaDevolucionDeVentaMixta_SaleEnEfectivoSiAlcanza()
        CajaNueva(1000D)
        Dim a As String = NuevoProducto(10)
        ' 200 en efectivo y 30 con tarjeta: devolver 115 sale en efectivo.
        Dim v1 As Integer = Ventas.Guardar(VentaMixta(a, New PagoVenta("Tarjeta", 30D), New PagoVenta("Efectivo", 200D)), "")
        Dim d1 As ResultadoDevolucion = Devoluciones.Registrar(v1, {New LineaDevolucion() With {.DetalleId = Linea(v1, a), .Cantidad = 1}}, "Defecto")
        Assert.AreEqual("Efectivo", d1.MetodoPago)
        ' 80 en efectivo y 150 con tarjeta: devolver 115 no alcanza en efectivo, va a la tarjeta.
        Dim v2 As Integer = Ventas.Guardar(VentaMixta(a, New PagoVenta("Tarjeta", 150D), New PagoVenta("Efectivo", 80D)), "")
        Dim d2 As ResultadoDevolucion = Devoluciones.Registrar(v2, {New LineaDevolucion() With {.DetalleId = Linea(v2, a), .Cantidad = 1}}, "Defecto")
        Assert.AreEqual("Tarjeta", d2.MetodoPago)
        Dim r As ResumenTurno = Caja.Resumen(Caja.TurnoAbiertoId())
        Assert.AreEqual(115D, r.Devoluciones)                     ' solo la de efectivo sale del cajón
    End Sub

    <TestMethod>
    Public Sub LasVentasDeAntes_TienenSuFormaDePagoEnLaTablaPagos()
        Dim numero As Integer = Ventas.Guardar(Venta(NuevoProducto(5), 1, 100D), "")
        ' Simula una venta de una versión anterior (sin filas en pagos).
        BD.Ejecutar("DELETE FROM pagos WHERE venta_id = @v", "@v", numero)
        ' Sin subir de versión no se revisa (con un millón de ventas tarda medio minuto en cada arranque).
        Using cn As MySqlConnector.MySqlConnection = BD.Abrir()
            BD.CompletarAjustes(cn)
        End Using
        Assert.AreEqual(0, Ventas.PagosDe(numero).Count)
        ' Al actualizar desde una versión anterior (o restaurar una copia vieja) sí se completan.
        BD.Ejecutar("UPDATE ajustes SET valor = @v WHERE clave = 'esquema.version'", "@v", (BD.VersionEsquema - 1).ToString())
        Using cn As MySqlConnector.MySqlConnection = BD.Abrir()
            BD.CompletarAjustes(cn)
        End Using
        Dim p As List(Of PagoVenta) = Ventas.PagosDe(numero)
        Assert.AreEqual(1, p.Count)
        Assert.AreEqual("Efectivo", p(0).Metodo)
        Assert.AreEqual(115D, p(0).Monto)
    End Sub

    <TestMethod>
    Public Sub UnaVentaEnEspera_SeRetomaUnaSolaVez()
        Dim a As String = NuevoProducto(10)
        Dim b As String = NuevoProducto(10)
        Dim id As Integer = VentasEnEspera.Guardar({New KeyValuePair(Of String, Decimal)(a, 2), New KeyValuePair(Of String, Decimal)(b, 1)}, "", "Señora de azul", 345D)
        Assert.IsTrue(VentasEnEspera.Lista().Rows.Cast(Of DataRow)().Any(Function(f) Convert.ToInt32(f(0)) = id))
        ' Dos cajas la quieren retomar a la vez: solo una la recibe.
        Dim tomadas As Integer = EnParalelo(4, Sub(n) If VentasEnEspera.Retomar(id) Is Nothing Then Throw New InvalidOperationException("ya la tomó otra"))
        Assert.AreEqual(1, tomadas)
        Assert.IsNull(VentasEnEspera.Retomar(id))
        Assert.ThrowsException(Of ArgumentException)(Sub() VentasEnEspera.Guardar({}, "", "", 0D))
        ' Un contador (no vende) no deja ventas en espera.
        Usuario("contador-prueba", "contador-prueba", Roles.Contador)
        Seguridad.UsuarioActual = "contador-prueba"
        Seguridad.TipoActual = Roles.Contador
        Assert.ThrowsException(Of UnauthorizedAccessException)(Sub() VentasEnEspera.Guardar({New KeyValuePair(Of String, Decimal)(a, 1)}, "", "", 0D))
    End Sub

    <TestMethod>
    Public Sub LaVentaEnEsperaGuardaCodigoYCantidad()
        Dim a As String = NuevoProducto(10)
        Dim id As Integer = VentasEnEspera.Guardar({New KeyValuePair(Of String, Decimal)(a, 3)}, "CL001", "", 345D)
        Dim v As VentaEnEspera = VentasEnEspera.Retomar(id)
        Assert.AreEqual("CL001", v.ClienteCodigo)
        Assert.AreEqual(1, v.Lineas.Count)
        Assert.AreEqual(a, v.Lineas(0).Key)
        Assert.AreEqual(3, v.Lineas(0).Value)
    End Sub

    <TestMethod>
    Public Sub CambiarElRolONombre_NoTocaLaContrasena()
        Usuario("UR-ROL", "rol-prueba", Roles.Cajero)
        Dim antes As String = Convert.ToString(BD.Escalar("SELECT clave_hash FROM usuarios WHERE codigo = 'UR-ROL'"))
        Seguridad.ActualizarUsuario("UR-ROL", "rol-prueba-2", "", Roles.Supervisor, True)
        Dim f As DataRow = BD.Consultar("SELECT nombre, tipo, clave_hash FROM usuarios WHERE codigo = 'UR-ROL'").Rows(0)
        Assert.AreEqual("rol-prueba-2", Convert.ToString(f("nombre")))
        Assert.AreEqual(Roles.Supervisor, Convert.ToString(f("tipo")))
        Assert.AreEqual(antes, Convert.ToString(f("clave_hash")))
        ' Una contraseña nueva demasiado corta se rechaza.
        Assert.ThrowsException(Of ArgumentException)(Sub() Seguridad.ActualizarUsuario("UR-ROL", "rol-prueba-2", "corta", Roles.Supervisor, True))
    End Sub

    ' ------------------------------------------------------------------ restaurar con cuidado (lote 4)

    <TestMethod>
    Public Sub UnaCopiaDeOtroNegocio_NoSeRestauraSinConfirmarlo()
        Ventas.Guardar(Venta(NuevoProducto(5), 1, 100D), "")
        Dim copia As String = IO.Path.Combine(_carpetaCopias, "otra-" & Guid.NewGuid().ToString("N") & ".svbak")
        Respaldo.Crear(copia)
        Dim propia As String = Respaldo.TiendaId()
        Assert.AreNotEqual("", propia)
        ' Esta base pasa a ser "otro negocio" que el de la copia.
        BD.Ejecutar("UPDATE ajustes SET valor = 'otra-tienda' WHERE clave = 'tienda.id'")
        Assert.IsTrue(Respaldo.EsDeOtraTienda(Respaldo.Leer(copia)))
        Assert.ThrowsException(Of InvalidOperationException)(Function() Respaldo.Restaurar(copia))
        ' Confirmado, se restaura y la base queda con el negocio de la copia.
        Respaldo.Restaurar(copia, True)
        Assert.AreEqual(propia, Respaldo.TiendaId())
    End Sub

    <TestMethod>
    Public Sub UnaCopiaDeUnaVersionMasNueva_NoSeRestaura()
        Dim copia As String = IO.Path.Combine(_carpetaCopias, "nueva-" & Guid.NewGuid().ToString("N") & ".svbak")
        Respaldo.Crear(copia)
        Dim ds As DataSet = Respaldo.Leer(copia)
        Assert.AreEqual(BD.VersionEsquema, Respaldo.VersionDe(ds))
        ds.ExtendedProperties("esquema") = (BD.VersionEsquema + 1).ToString()
        Using fs As New IO.FileStream(copia, IO.FileMode.Create)
            Using gz As New IO.Compression.GZipStream(fs, IO.Compression.CompressionLevel.Fastest)
                ds.WriteXml(gz, XmlWriteMode.WriteSchema)
            End Using
        End Using
        Assert.ThrowsException(Of InvalidOperationException)(Function() Respaldo.Restaurar(copia))
    End Sub

    <TestMethod>
    Public Sub MientrasSeRestaura_NoSeVende_YLaCopiaDiceQueSePierde()
        Dim a As String = NuevoProducto(5)
        Dim copia As String = IO.Path.Combine(_carpetaCopias, "pierde-" & Guid.NewGuid().ToString("N") & ".svbak")
        Respaldo.Crear(copia)
        Threading.Thread.Sleep(1100)
        Ventas.Guardar(Venta(a, 1, 100D), "")
        StringAssert.Contains(Respaldo.QueSePierde(Respaldo.Leer(copia)), "1 venta")
        BD.Ejecutar("INSERT INTO ajustes (clave, valor) VALUES ('mantenimiento', '1') ON DUPLICATE KEY UPDATE valor = '1'")
        Try
            Assert.ThrowsException(Of InvalidOperationException)(Function() Ventas.Guardar(Venta(a, 1, 100D), ""))
        Finally
            BD.Ejecutar("DELETE FROM ajustes WHERE clave = 'mantenimiento'")
        End Try
        Ventas.Guardar(Venta(a, 1, 100D), "")
        ' Al terminar de restaurar, el modo mantenimiento se quita solo.
        Respaldo.Restaurar(copia)
        Assert.AreEqual(0L, Contar("SELECT COUNT(*) FROM ajustes WHERE clave = 'mantenimiento'"))
    End Sub

    <TestMethod>
    Public Sub ConSegundaCarpeta_LaCopiaQuedaEnLasDos()
        Dim otra As String = IO.Path.Combine(IO.Path.GetTempPath(), "sistema_venta_pruebas_segunda_" & Guid.NewGuid().ToString("N"))
        Try
            AppConfig.RespaldoCarpeta2 = otra
            Dim archivo As String = Respaldo.CrearEnCarpeta("segunda")
            Assert.IsTrue(IO.File.Exists(archivo))
            Assert.IsTrue(IO.File.Exists(IO.Path.Combine(otra, IO.Path.GetFileName(archivo))), "La copia también debe quedar en la segunda carpeta")
            Assert.AreEqual("", Respaldo.ErrorSegundaCarpeta)
            Assert.AreEqual(1, Respaldo.CopiasEn(otra).Count)
        Finally
            AppConfig.RespaldoCarpeta2 = ""
            Try
                If IO.Directory.Exists(otra) Then IO.Directory.Delete(otra, True)
            Catch ex As IO.IOException
            End Try
        End Try
    End Sub

    <TestMethod>
    Public Sub ElDiagnostico_NoLlevaContrasenas()
        Dim limpio As String = Diagnostico.ConfiguracionSinSecretos("bd.servidor=localhost" & vbCrLf & "bd.clave=secreta" & vbCrLf &
                                                                    "bd.cifrado=AQAAAN" & vbCrLf & "escaner.token=abc123" & vbCrLf & "negocio.nombre=Tienda")
        StringAssert.Contains(limpio, "bd.servidor=localhost")
        StringAssert.Contains(limpio, "negocio.nombre=Tienda")
        Assert.IsFalse(limpio.Contains("secreta"))
        Assert.IsFalse(limpio.Contains("AQAAAN"))
        Assert.IsFalse(limpio.Contains("abc123"))
    End Sub

    <TestMethod>
    Public Sub ElDiagnostico_SeGuardaEnUnZipConElResumen()
        Dim archivo As String = IO.Path.Combine(_carpetaCopias, "diagnostico-" & Guid.NewGuid().ToString("N") & ".zip")
        IO.Directory.CreateDirectory(_carpetaCopias)
        Diagnostico.Guardar(archivo)
        Using zip As IO.Compression.ZipArchive = New IO.Compression.ZipArchive(IO.File.OpenRead(archivo), IO.Compression.ZipArchiveMode.Read)
            Dim entrada As IO.Compression.ZipArchiveEntry = zip.GetEntry("resumen.txt")
            Assert.IsNotNull(entrada)
            Using r As New IO.StreamReader(entrada.Open())
                Dim texto As String = r.ReadToEnd()
                StringAssert.Contains(texto, "Programa: " & Diagnostico.VersionPrograma())
                StringAssert.Contains(texto, "Base de datos: versión " & BD.VersionEsquema)
            End Using
        End Using
    End Sub

    ' ------------------------------------------------------------------ catálogo (lote 5)

    <TestMethod>
    Public Sub UnServicio_SeVendeSinStock_YNoTocaElKardex()
        CajaNueva(0D)
        Dim s As String = NuevoProducto(0)
        Catalogo.GuardarOpciones(s, New OpcionesProducto() With {.ControlaStock = False})
        Dim numero As Integer = Ventas.Guardar(Venta(s, 3, 100D), "")
        Assert.AreEqual(0, Stock(s))
        Assert.AreEqual(0L, Contar("SELECT COUNT(*) FROM movimientos_inventario WHERE producto_codigo = @c", "@c", s))
        Ventas.Anular(numero, "Prueba de servicio")
        Assert.AreEqual(0, Stock(s), "Anular un servicio no le suma stock")
        Assert.ThrowsException(Of InvalidOperationException)(Sub() Inventario.Mover(s, "Entrada", 5, "No lleva stock"))
    End Sub

    <TestMethod>
    Public Sub UnProductoConStock_NoPasaAServicio()
        Dim a As String = NuevoProducto(5)
        Assert.ThrowsException(Of InvalidOperationException)(Sub() Catalogo.GuardarOpciones(a, New OpcionesProducto() With {.ControlaStock = False}))
        Assert.IsTrue(Catalogo.Opciones(a).ControlaStock)
    End Sub

    <TestMethod>
    Public Sub ElPrecioPorMayor_LoDecideElServidor()
        CajaNueva(0D)
        Dim a As String = NuevoProducto(100)
        Catalogo.GuardarOpciones(a, New OpcionesProducto() With {.PrecioMayoreo = 80D, .MayoreoDesde = 10, .Costo = 50D})
        Dim o As OpcionesProducto = Catalogo.Opciones(a)
        Assert.AreEqual(80D, o.PrecioMayoreo.Value)
        Assert.AreEqual(10, o.MayoreoDesde)
        Assert.AreEqual(50D, o.Costo)
        ' Desde 10 unidades, a 80.
        Ventas.Guardar(Venta(a, 10, 80D), "")
        Assert.AreEqual(90, Stock(a))
        ' Con menos, el precio por mayor no vale; con más, el normal tampoco.
        Assert.ThrowsException(Of PrecioCambiadoException)(Sub() Ventas.Guardar(Venta(a, 5, 80D), ""))
        Assert.ThrowsException(Of PrecioCambiadoException)(Sub() Ventas.Guardar(Venta(a, 12, 100D), ""))
        Ventas.Guardar(Venta(a, 9, 100D), "")
        Assert.AreEqual(81, Stock(a))
        Assert.ThrowsException(Of ArgumentException)(Sub() Catalogo.GuardarOpciones(a, New OpcionesProducto() With {.PrecioMayoreo = 80D, .MayoreoDesde = 1}))
    End Sub

    <TestMethod>
    Public Sub OtroCodigoDeBarras_EncuentraElProducto_YNoSeRepite()
        Dim a As String = NuevoProducto(5)
        Dim b As String = NuevoProducto(5)
        Dim alterno As String = "ALT" & Guid.NewGuid().ToString("N").Substring(0, 10)
        Dim o As New OpcionesProducto()
        o.CodigosExtra.Add(alterno)
        o.CodigosExtra.Add("  ")
        Catalogo.GuardarOpciones(a, o)
        Assert.AreEqual(a, Convert.ToString(Catalogo.BuscarParaVender(alterno)("codigo")))
        Assert.AreEqual(a, Convert.ToString(Catalogo.BuscarParaVender(a)("codigo")))
        Assert.IsNull(Catalogo.BuscarParaVender("NO-EXISTE-" & alterno))
        ' Otro producto no puede usar el mismo código, ni como otro código ni como código de barras principal.
        Dim o2 As New OpcionesProducto()
        o2.CodigosExtra.Add(alterno)
        Assert.ThrowsException(Of InvalidOperationException)(Sub() Catalogo.GuardarOpciones(b, o2))
        Assert.ThrowsException(Of InvalidOperationException)(
            Sub() Inventario.GuardarProducto(False, b, alterno, "Producto de prueba " & b, "", "Accesorios", 100D, 0, 0))
        ' Al eliminar el producto, su código queda libre.
        Inventario.EliminarProducto(a)
        Assert.IsNull(Catalogo.BuscarParaVender(alterno))
        Catalogo.GuardarOpciones(b, o2)
        Assert.AreEqual(b, Convert.ToString(Catalogo.BuscarParaVender(alterno)("codigo")))
    End Sub

    <TestMethod>
    Public Sub ImportarDesdeCsv_CreaActualizaYAvisaLosErrores()
        Dim existente As String = NuevoProducto(7)
        Dim nuevo As String = "IMP" & Guid.NewGuid().ToString("N").Substring(0, 8)
        Dim csv As String =
            "Código;Descripción;Precio;Costo;Stock;Categoría;Impuesto" & vbCrLf &
            nuevo & ";""Café; molido 500 g"";120,50;90;12;Abarrotes;exento" & vbCrLf &
            existente & ";Producto renombrado;150.00;;99;;" & vbCrLf &
            ";Sin código;10;;;;" & vbCrLf &
            "MAL1;Precio malo;diez;;;;" & vbCrLf &
            "MAL2;Impuesto malo;10;;;;raro" & vbCrLf &
            "" & vbCrLf
        Dim r As ResultadoImportacion = Catalogo.Importar(Catalogo.LeerCsv(csv))
        Assert.AreEqual(1, r.Creados)
        Assert.AreEqual(1, r.Actualizados)
        Assert.AreEqual(3, r.Errores.Count, String.Join(" | ", r.Errores))
        Dim f As DataRow = BD.Consultar("SELECT descripcion, precio, costo, stock, impuesto, genero FROM productos WHERE codigo = @c", "@c", nuevo).Rows(0)
        Assert.AreEqual("Café; molido 500 g", Convert.ToString(f("descripcion")))
        Assert.AreEqual(120.5D, Convert.ToDecimal(f("precio")))
        Assert.AreEqual(90D, Convert.ToDecimal(f("costo")))
        Assert.AreEqual(12, Convert.ToInt32(f("stock")))
        Assert.AreEqual("exento", Convert.ToString(f("impuesto")))
        Assert.AreEqual(1L, Contar("SELECT COUNT(*) FROM genero WHERE nombre = 'Abarrotes'"))
        Assert.AreEqual(1L, Contar("SELECT COUNT(*) FROM movimientos_inventario WHERE producto_codigo = @c AND tipo = 'Entrada'", "@c", nuevo))
        ' El que ya existía cambia de precio y descripción, pero no de stock.
        Dim g As DataRow = BD.Consultar("SELECT descripcion, precio, stock FROM productos WHERE codigo = @c", "@c", existente).Rows(0)
        Assert.AreEqual("Producto renombrado", Convert.ToString(g("descripcion")))
        Assert.AreEqual(150D, Convert.ToDecimal(g("precio")))
        Assert.AreEqual(7, Convert.ToInt32(g("stock")))
        ' Sin las columnas necesarias no importa nada.
        Assert.ThrowsException(Of ArgumentException)(Sub() Catalogo.Importar(Catalogo.LeerCsv("nombre,precio" & vbCrLf & "x,1")))
    End Sub

    <TestMethod>
    Public Sub LaPlantillaDeExcel_SeLeeDeVuelta()
        Dim archivo As String = IO.Path.Combine(_carpetaCopias, "plantilla-" & Guid.NewGuid().ToString("N") & ".xlsx")
        IO.Directory.CreateDirectory(_carpetaCopias)
        Catalogo.GuardarPlantilla(archivo)
        Dim filas As List(Of String()) = Catalogo.LeerArchivo(archivo)
        Assert.AreEqual(2, filas.Count)
        CollectionAssert.AreEqual(Catalogo.ColumnasImportacion, filas(0))
        Assert.AreEqual("P001", filas(1)(0))
        Assert.AreEqual("Gaseosa 600 ml", filas(1)(2))
    End Sub

    ' ------------------------------------------------------------------ compras y utilidad (lote 6)

    Private Shared Function ProveedorPrueba() As Integer
        Return Proveedores.Guardar(0, "Proveedor " & Guid.NewGuid().ToString("N").Substring(0, 8), "08011999000001", "", "")
    End Function

    <TestMethod>
    Public Sub UnaCompra_SumaStockYPromediaElCosto()
        Dim a As String = NuevoProducto(10)
        Catalogo.GuardarOpciones(a, New OpcionesProducto() With {.Costo = 50D})
        Dim prov As Integer = ProveedorPrueba()
        Dim numero As Integer = Compras.Registrar(prov, "001-001-01-00000123", New List(Of LineaCompra) From {New LineaCompra(a, 10, 70D)})
        Assert.AreEqual(20, Stock(a))
        Assert.AreEqual(60D, Catalogo.Opciones(a).Costo, "(10 × 50 + 10 × 70) / 20")
        Assert.AreEqual(700D, Convert.ToDecimal(BD.Escalar("SELECT total FROM compras WHERE id = @id", "@id", numero)))
        Assert.AreEqual(1L, Contar("SELECT COUNT(*) FROM movimientos_inventario WHERE producto_codigo = @c AND tipo = 'Compra' AND cantidad = 10", "@c", a))
        ' Sin existencias, el costo es el de la compra.
        Dim b As String = NuevoProducto(0)
        Compras.Registrar(prov, "", New List(Of LineaCompra) From {New LineaCompra(b, 3, 12.5D)})
        Assert.AreEqual(12.5D, Catalogo.Opciones(b).Costo)
        Assert.AreEqual(60D, Compras.CostoPromedio(10, 50D, 10, 70D))
        Assert.AreEqual(70D, Compras.CostoPromedio(0, 50D, 10, 70D))
    End Sub

    <TestMethod>
    Public Sub UnaCompraMalArmada_NoGuardaNada()
        Dim a As String = NuevoProducto(5)
        Dim s As String = NuevoProducto(0)
        Catalogo.GuardarOpciones(s, New OpcionesProducto() With {.ControlaStock = False})
        Dim prov As Integer = ProveedorPrueba()
        Dim antes As Long = Contar("SELECT COUNT(*) FROM compras")
        Assert.ThrowsException(Of InvalidOperationException)(Sub() Compras.Registrar(prov, "", New List(Of LineaCompra) From {New LineaCompra(a, 2, 10D), New LineaCompra(s, 1, 10D)}))
        Assert.ThrowsException(Of InvalidOperationException)(Sub() Compras.Registrar(-1, "", New List(Of LineaCompra) From {New LineaCompra(a, 2, 10D)}))
        Assert.ThrowsException(Of ArgumentException)(Sub() Compras.Registrar(prov, "", New List(Of LineaCompra) From {New LineaCompra(a, 0, 10D)}))
        Assert.ThrowsException(Of ArgumentException)(Sub() Compras.Registrar(prov, "", New List(Of LineaCompra) From {New LineaCompra(a, 1, 10D), New LineaCompra(a, 1, 10D)}))
        Assert.AreEqual(antes, Contar("SELECT COUNT(*) FROM compras"))
        Assert.AreEqual(5, Stock(a))
        ' Un cajero no registra compras.
        Seguridad.UsuarioActual = "cajero"
        Seguridad.TipoActual = Roles.Cajero
        Assert.ThrowsException(Of UnauthorizedAccessException)(Sub() Compras.Registrar(prov, "", New List(Of LineaCompra) From {New LineaCompra(a, 1, 10D)}))
    End Sub

    <TestMethod>
    Public Sub AnularUnaCompra_SacaElStock_SoloSiTodaviaEsta()
        CajaNueva(0D)
        Dim prov As Integer = ProveedorPrueba()
        Dim a As String = NuevoProducto(0)
        Dim primera As Integer = Compras.Registrar(prov, "", New List(Of LineaCompra) From {New LineaCompra(a, 5, 10D)})
        Compras.Anular(primera, "Se registró dos veces")
        Assert.AreEqual(0, Stock(a))
        Assert.AreEqual("Anulada", Convert.ToString(BD.Escalar("SELECT estado FROM compras WHERE id = @id", "@id", primera)))
        Assert.ThrowsException(Of InvalidOperationException)(Sub() Compras.Anular(primera, "Otra vez"))
        ' Si ya se vendió lo que entró, no se puede anular.
        Dim segunda As Integer = Compras.Registrar(prov, "", New List(Of LineaCompra) From {New LineaCompra(a, 3, 10D)})
        Ventas.Guardar(Venta(a, 2, 100D), "")
        Assert.ThrowsException(Of InvalidOperationException)(Sub() Compras.Anular(segunda, "Error"))
        Assert.AreEqual(1, Stock(a))
        Assert.ThrowsException(Of ArgumentException)(Sub() Compras.Anular(segunda, "  "))
    End Sub

    <TestMethod>
    Public Sub LaVentaGuardaSuCosto_YLaUtilidadLoUsa()
        CajaNueva(0D)
        Dim a As String = NuevoProducto(10)
        Catalogo.GuardarOpciones(a, New OpcionesProducto() With {.Costo = 60D})
        Dim numero As Integer = Ventas.Guardar(Venta(a, 2, 100D), "")
        Assert.AreEqual(60D, Convert.ToDecimal(BD.Escalar("SELECT costo FROM detalle_venta WHERE venta_id = @v", "@v", numero)))
        ' Un costo nuevo no cambia el de la venta ya hecha.
        Catalogo.GuardarOpciones(a, New OpcionesProducto() With {.Costo = 90D})
        Dim fila As DataRow = Reportes.Utilidad(DateTime.Today, DateTime.Today).Rows.Cast(Of DataRow)().
            Single(Function(f) Convert.ToString(f("Código")) = a)
        Assert.AreEqual(2D, Convert.ToDecimal(fila("Unidades")))
        Assert.AreEqual(200D, Convert.ToDecimal(fila("Ventas")))
        Assert.AreEqual(120D, Convert.ToDecimal(fila("Costo")))
        Assert.AreEqual(80D, Convert.ToDecimal(fila("Utilidad")))
        Assert.AreEqual(40D, Convert.ToDecimal(fila("Margen %")))
        ' Una venta anulada no cuenta.
        Ventas.Anular(numero, "Prueba")
        Assert.IsFalse(Reportes.Utilidad(DateTime.Today, DateTime.Today).Rows.Cast(Of DataRow)().Any(Function(f) Convert.ToString(f("Código")) = a))
    End Sub

    <TestMethod>
    Public Sub ElLibroDeReportes_TraeSusNueveHojas()
        Dim archivo As String = IO.Path.Combine(_carpetaCopias, "reportes-" & Guid.NewGuid().ToString("N") & ".xlsx")
        IO.Directory.CreateDirectory(_carpetaCopias)
        Reportes.GuardarExcel(archivo, DateTime.Today.AddDays(-7), DateTime.Today)
        Using zip As New IO.Compression.ZipArchive(IO.File.OpenRead(archivo), IO.Compression.ZipArchiveMode.Read)
            For i As Integer = 1 To 9
                Assert.IsNotNull(zip.GetEntry("xl/worksheets/sheet" & i & ".xml"), "Falta la hoja " & i)
            Next
        End Using
        Seguridad.UsuarioActual = "cajero"
        Seguridad.TipoActual = Roles.Cajero
        Assert.ThrowsException(Of UnauthorizedAccessException)(Function() Reportes.Utilidad(DateTime.Today, DateTime.Today))
    End Sub

    ' ------------------------------------------------------------------ crédito a clientes (lote 6)

    Private Shared Function ClienteCredito(limite As Decimal) As String
        Dim codigo As String = "CR" & Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant()
        BD.Ejecutar("INSERT INTO clientes (codigo, nombre, fecha_registro, fecha) VALUES (@c, @n, CURDATE(), CURDATE())", "@c", codigo, "@n", "Cliente " & codigo)
        If limite > 0D Then Credito.PonerLimite(codigo, limite)
        Return codigo
    End Function

    Private Shared Function VentaAlCredito(codigo As String) As DatosTicket
        Dim t As DatosTicket = Venta(codigo, 2, 100D)    ' total 230
        t.MetodoPago = Ventas.MetodoCredito
        Return t
    End Function

    <TestMethod>
    Public Sub VentaAlCredito_RespetaElLimite_YNoEntraAlCajon()
        CajaNueva(100D)
        Dim a As String = NuevoProducto(20)
        Dim cliente As String = ClienteCredito(500D)
        Ventas.Guardar(VentaAlCredito(a), cliente)
        Ventas.Guardar(VentaAlCredito(a), cliente)
        Assert.AreEqual(460D, Credito.Saldo(cliente))
        ' La tercera pasa del límite: no se guarda nada.
        Dim antes As Long = Contar("SELECT COUNT(*) FROM ventas")
        Assert.ThrowsException(Of InvalidOperationException)(Function() Ventas.Guardar(VentaAlCredito(a), cliente))
        Assert.AreEqual(antes, Contar("SELECT COUNT(*) FROM ventas"))
        Assert.AreEqual(16, Stock(a))
        ' Sin cliente, o a un cliente sin crédito, no se vende al crédito.
        Assert.ThrowsException(Of InvalidOperationException)(Function() Ventas.Guardar(VentaAlCredito(a), ""))
        Assert.ThrowsException(Of InvalidOperationException)(Function() Ventas.Guardar(VentaAlCredito(a), ClienteCredito(0D)))
        ' El crédito no se combina con otras formas.
        Dim mixta As DatosTicket = VentaAlCredito(a)
        mixta.MetodoPago = Ventas.MetodoMixto
        mixta.Pagos = New List(Of PagoVenta) From {New PagoVenta(Ventas.MetodoCredito, 130D), New PagoVenta("Efectivo", 100D)}
        Assert.ThrowsException(Of InvalidOperationException)(Function() Ventas.Guardar(mixta, cliente))
        ' En el corte cuenta como venta al crédito, no como efectivo.
        Dim r As ResumenTurno = Caja.Resumen(Caja.TurnoAbiertoId())
        Assert.AreEqual(460D, r.VentasCredito)
        Assert.AreEqual(0D, r.VentasEfectivo)
        Assert.AreEqual(100D, r.Esperado)
    End Sub

    <TestMethod>
    Public Sub UnAbonoEnEfectivo_EntraALaCaja_YNoPasaDeLoQueDebe()
        CajaNueva(0D)
        Dim a As String = NuevoProducto(10)
        Dim cliente As String = ClienteCredito(1000D)
        Ventas.Guardar(VentaAlCredito(a), cliente)
        Assert.AreEqual(130D, Credito.Abonar(cliente, 100D, "Efectivo"))
        Assert.AreEqual(100D, Caja.Resumen(Caja.TurnoAbiertoId()).Esperado)
        Assert.AreEqual(80D, Credito.Abonar(cliente, 50D, "Tarjeta", "VOU-9"))
        Assert.AreEqual(100D, Caja.Resumen(Caja.TurnoAbiertoId()).Esperado, "Con tarjeta no entra al cajón")
        Assert.ThrowsException(Of InvalidOperationException)(Function() Credito.Abonar(cliente, 80.01D, "Efectivo"))
        Assert.ThrowsException(Of ArgumentException)(Function() Credito.Abonar(cliente, 0D, "Efectivo"))
        Dim estado As DataTable = Credito.EstadoDeCuenta(cliente)
        Assert.AreEqual(3, estado.Rows.Count)
        Assert.AreEqual(80D, Convert.ToDecimal(estado.Rows(2)("Saldo")))
        ' Sin caja abierta no se recibe efectivo.
        Caja.Cerrar(0D, "Fin de la prueba")
        Assert.ThrowsException(Of InvalidOperationException)(Function() Credito.Abonar(cliente, 10D, "Efectivo"))
    End Sub

    <TestMethod>
    Public Sub AnularODevolverUnaVentaAlCredito_BajaElSaldo()
        CajaNueva(0D)
        Dim a As String = NuevoProducto(10)
        Dim cliente As String = ClienteCredito(1000D)
        Dim primera As Integer = Ventas.Guardar(VentaAlCredito(a), cliente)
        Dim segunda As Integer = Ventas.Guardar(VentaAlCredito(a), cliente)
        Ventas.Anular(primera, "Se equivocó de cliente")
        Assert.AreEqual(230D, Credito.Saldo(cliente))
        Dim r As ResultadoDevolucion = Devoluciones.Registrar(segunda, {New LineaDevolucion() With {.DetalleId = Linea(segunda, a), .Cantidad = 1}}, "No le sirvió")
        Assert.AreEqual(Ventas.MetodoCredito, r.MetodoPago)
        Assert.AreEqual(115D, Credito.Saldo(cliente))
        Assert.AreEqual(0D, Caja.Resumen(Caja.TurnoAbiertoId()).Devoluciones, "No sale efectivo del cajón")
    End Sub

    <TestMethod>
    Public Sub LaAntiguedadDeSaldos_CubrePrimeroLoMasViejo()
        CajaNueva(0D)
        Dim a As String = NuevoProducto(10)
        Dim cliente As String = ClienteCredito(1000D)
        Dim vieja As Integer = Ventas.Guardar(VentaAlCredito(a), cliente)
        Ventas.Guardar(VentaAlCredito(a), cliente)
        ' El primer cargo es de hace 45 días.
        BD.Ejecutar("UPDATE cuenta_cliente SET fecha = DATE_SUB(NOW(), INTERVAL 45 DAY) WHERE venta_id = @v", "@v", vieja)
        Credito.Abonar(cliente, 30D, "Tarjeta")
        Dim fila As DataRow = Credito.Antiguedad().Rows.Cast(Of DataRow)().Single(Function(f) Convert.ToString(f("Código")) = cliente)
        Assert.AreEqual(430D, Convert.ToDecimal(fila("Saldo")))
        Assert.AreEqual(230D, Convert.ToDecimal(fila("0 a 30 días")))
        Assert.AreEqual(200D, Convert.ToDecimal(fila("31 a 60 días")))
        Assert.AreEqual(0D, Convert.ToDecimal(fila("Más de 90 días")))
        ' Un cajero no da crédito.
        Seguridad.UsuarioActual = "cajero"
        Seguridad.TipoActual = Roles.Cajero
        Assert.ThrowsException(Of UnauthorizedAccessException)(Sub() Credito.PonerLimite(cliente, 5000D))
    End Sub

    ' ------------------------------------------------------------------ cotizaciones, apartados y cuentas por pagar (lote 6)

    Private Shared Function Lineas(codigo As String, cantidad As Decimal) As List(Of KeyValuePair(Of String, Decimal))
        Return New List(Of KeyValuePair(Of String, Decimal)) From {New KeyValuePair(Of String, Decimal)(codigo, cantidad)}
    End Function

    <TestMethod>
    Public Sub UnaCotizacion_GuardaLosPreciosDelDia_YNoTocaElStock()
        Dim a As String = NuevoProducto(5)
        Dim cliente As String = ClienteCredito(0D)
        Dim n As Integer = Cotizaciones.Guardar(Lineas(a, 2), cliente, "Precio por volumen")
        Assert.AreEqual(5, Stock(a))
        BD.Ejecutar("UPDATE productos SET precio = 150 WHERE codigo = @c", "@c", a)
        Dim c As Cotizacion = Cotizaciones.Cargar(n)
        Assert.AreEqual(230D, c.Ticket.Total, "La cotización conserva el precio del día")
        Assert.AreEqual(100D, c.Ticket.Lineas(0).Precio)
        Assert.AreEqual(cliente, c.ClienteCodigo)
        Assert.AreEqual(DateTime.Today.AddDays(15), c.Vence)
        Assert.IsTrue(Cotizaciones.Componer(c).Any(Function(r) r.Texto.Contains("COTIZACIÓN")))
        Assert.ThrowsException(Of ArgumentException)(Function() Cotizaciones.Guardar(Lineas(a, 0), "", ""))
        Assert.ThrowsException(Of InvalidOperationException)(Function() Cotizaciones.Guardar(Lineas(a, 1), "NOEXISTE", ""))
    End Sub

    <TestMethod>
    Public Sub UnApartado_GuardaLaMercaderia_LosAbonosEntranALaCaja_YAlEntregarSeVende()
        CajaNueva(0D)
        Dim a As String = NuevoProducto(10)
        Dim cliente As String = ClienteCredito(0D)
        Dim id As Integer = Apartados.Crear(cliente, Lineas(a, 2), 100D, "Efectivo")
        Assert.AreEqual(8, Stock(a), "Lo apartado ya no está disponible")
        Assert.AreEqual(1L, Contar("SELECT COUNT(*) FROM movimientos_inventario WHERE producto_codigo = @c AND tipo = 'Apartado' AND cantidad = -2", "@c", a))
        Assert.AreEqual(100D, Caja.Resumen(Caja.TurnoAbiertoId()).Esperado, "El anticipo en efectivo entra al cajón")
        ' Con un precio nuevo, el apartado conserva el suyo.
        BD.Ejecutar("UPDATE productos SET precio = 150 WHERE codigo = @c", "@c", a)
        Dim ap As Apartado = Apartados.Cargar(id)
        Assert.AreEqual(230D, ap.Total)
        Assert.AreEqual(130D, ap.Saldo)
        ' No se entrega sin pagar todo, ni se abona de más.
        Assert.ThrowsException(Of InvalidOperationException)(Function() Apartados.Entregar(id))
        Assert.ThrowsException(Of InvalidOperationException)(Function() Apartados.Abonar(id, 130.01D, "Efectivo"))
        Assert.AreEqual(30D, Apartados.Abonar(id, 100D, "Tarjeta", "VOU-1"))
        Assert.AreEqual(0D, Apartados.Abonar(id, 30D, "Efectivo"))
        Assert.AreEqual(130D, Caja.Resumen(Caja.TurnoAbiertoId()).Esperado, "Con tarjeta no entra al cajón")
        Dim t As DatosTicket = Apartados.Entregar(id)
        Assert.IsTrue(t.Numero > 0)
        Assert.AreEqual(230D, t.Total)
        Assert.AreEqual(8, Stock(a), "No se descuenta dos veces")
        Assert.AreEqual(0L, Contar("SELECT COUNT(*) FROM movimientos_inventario WHERE producto_codigo = @c AND tipo = 'Venta'", "@c", a))
        Assert.AreEqual(Ventas.MetodoApartado, Convert.ToString(BD.Escalar("SELECT metodo FROM pagos WHERE venta_id = @v", "@v", t.Numero)))
        Assert.AreEqual(Apartados.Entregado, Apartados.Cargar(id).Estado)
        Assert.ThrowsException(Of InvalidOperationException)(Function() Apartados.Entregar(id))
        Dim r As ResumenTurno = Caja.Resumen(Caja.TurnoAbiertoId())
        Assert.AreEqual(230D, r.VentasApartado)
        Assert.AreEqual(0D, r.VentasEfectivo)
        Assert.AreEqual(130D, r.Esperado, "La entrega no vuelve a sumar efectivo")
        ' Sin cliente, sin anticipo o sin stock, no se aparta.
        Assert.ThrowsException(Of InvalidOperationException)(Function() Apartados.Crear("", Lineas(a, 1), 10D, "Efectivo"))
        Assert.ThrowsException(Of ArgumentException)(Function() Apartados.Crear(cliente, Lineas(a, 1), 0D, "Efectivo"))
        Assert.ThrowsException(Of InvalidOperationException)(Function() Apartados.Crear(cliente, Lineas(a, 9), 10D, "Efectivo"))
        Assert.AreEqual(8, Stock(a))
        ' La forma "Apartado" no sirve para una venta normal.
        Dim normal As DatosTicket = Venta(a, 1, 150D)
        normal.MetodoPago = Ventas.MetodoApartado
        Assert.ThrowsException(Of InvalidOperationException)(Function() Ventas.Guardar(normal, cliente))
    End Sub

    <TestMethod>
    Public Sub AnularLaEntrega_ReabreElApartado_YCancelarloDevuelveStockYDinero()
        CajaNueva(0D)
        Dim a As String = NuevoProducto(10)
        Dim cliente As String = ClienteCredito(0D)
        Dim id As Integer = Apartados.Crear(cliente, Lineas(a, 2), 230D, "Efectivo")
        Dim t As DatosTicket = Apartados.Entregar(id)
        Ventas.Anular(t.Numero, "Se entregó al cliente equivocado")
        Assert.AreEqual(Apartados.Pendiente, Apartados.Cargar(id).Estado)
        Assert.AreEqual(8, Stock(a), "La mercadería vuelve a quedar apartada")
        ' Cancelar devolviendo el dinero: vuelve el stock y sale el efectivo.
        Apartados.Cancelar(id, True, "Ya no lo quiere")
        Assert.AreEqual(10, Stock(a))
        Assert.AreEqual(Apartados.Cancelado, Apartados.Cargar(id).Estado)
        Assert.AreEqual(0D, Apartados.Cargar(id).Pagado)
        Assert.AreEqual(0D, Caja.Resumen(Caja.TurnoAbiertoId()).Esperado)
        Assert.ThrowsException(Of InvalidOperationException)(Sub() Apartados.Cancelar(id, True, "Otra vez"))
        ' Cancelar sin devolver: la tienda conserva el anticipo.
        Dim otro As Integer = Apartados.Crear(cliente, Lineas(a, 1), 50D, "Efectivo")
        Apartados.Cancelar(otro, False, "Venció el plazo")
        Assert.AreEqual(10, Stock(a))
        Assert.AreEqual(50D, Caja.Resumen(Caja.TurnoAbiertoId()).Esperado)
        ' Un cajero no cancela apartados.
        Dim tercero As Integer = Apartados.Crear(cliente, Lineas(a, 1), 10D, "Efectivo")
        Seguridad.UsuarioActual = "cajero"
        Seguridad.TipoActual = Roles.Cajero
        Assert.ThrowsException(Of UnauthorizedAccessException)(Sub() Apartados.Cancelar(tercero, False, "x"))
    End Sub

    <TestMethod>
    Public Sub UnaCompraAlCredito_QuedaPorPagar_YElPagoEnEfectivoSaleDelCajon()
        CajaNueva(500D)
        Dim prov As Integer = ProveedorPrueba()
        Dim a As String = NuevoProducto(0)
        Compras.Registrar(prov, "F-1", New List(Of LineaCompra) From {New LineaCompra(a, 10, 30D)}, "", True)
        Dim contado As Integer = Compras.Registrar(prov, "F-2", New List(Of LineaCompra) From {New LineaCompra(a, 1, 30D)})
        Dim anulada As Integer = Compras.Registrar(prov, "F-3", New List(Of LineaCompra) From {New LineaCompra(a, 2, 50D)}, "", True)
        Assert.AreEqual(400D, CuentasPorPagar.Saldo(prov))
        Compras.Anular(anulada, "Factura repetida")
        Assert.AreEqual(300D, CuentasPorPagar.Saldo(prov), "Lo de contado y lo anulado no se debe")
        Assert.AreEqual(200D, CuentasPorPagar.Pagar(prov, 100D, "Efectivo"))
        Assert.AreEqual(400D, Caja.Resumen(Caja.TurnoAbiertoId()).Esperado, "El pago en efectivo sale del cajón")
        Assert.AreEqual(0D, CuentasPorPagar.Pagar(prov, 200D, "Transferencia", "TR-55"))
        Assert.AreEqual(400D, Caja.Resumen(Caja.TurnoAbiertoId()).Esperado)
        Assert.ThrowsException(Of InvalidOperationException)(Function() CuentasPorPagar.Pagar(prov, 1D, "Transferencia"))
        Dim estado As DataTable = CuentasPorPagar.EstadoDeCuenta(prov)
        Assert.AreEqual(3, estado.Rows.Count)
        Assert.AreEqual(0D, Convert.ToDecimal(estado.Rows(2)("Saldo")))
        Assert.IsFalse(CuentasPorPagar.Resumen().Rows.Cast(Of DataRow)().Any(Function(f) Convert.ToInt32(f("Id")) = prov))
        Assert.IsTrue(Contar("SELECT COUNT(*) FROM compras WHERE id = @id AND al_credito = 0", "@id", contado) = 1)
        Seguridad.UsuarioActual = "cajero"
        Seguridad.TipoActual = Roles.Cajero
        Assert.ThrowsException(Of UnauthorizedAccessException)(Function() CuentasPorPagar.Pagar(prov, 1D, "Efectivo"))
    End Sub

    ' ------------------------------------------------------------------ combos, lotes y variantes

    Private Shared Function Combo(precio As Decimal, ParamArray partes As Object()) As String
        Dim codigo As String = NuevoProducto(0, precio)
        Dim o As New OpcionesProducto() With {.ControlaStock = False}
        For i As Integer = 0 To partes.Length - 1 Step 2
            o.Componentes.Add(New KeyValuePair(Of String, Decimal)(CStr(partes(i)), CDec(partes(i + 1))))
        Next
        Catalogo.GuardarOpciones(codigo, o)
        Return codigo
    End Function

    Private Shared Function SumaLotes(codigo As String) As Decimal
        Return Convert.ToDecimal(BD.Escalar("SELECT IFNULL(SUM(cantidad), 0) FROM lotes WHERE producto_codigo = @c", "@c", codigo))
    End Function

    Private Shared Function EnLote(codigo As String, lote As String) As Decimal
        Return Convert.ToDecimal(BD.Escalar("SELECT IFNULL(SUM(cantidad), 0) FROM lotes WHERE producto_codigo = @c AND lote = @l", "@c", codigo, "@l", lote))
    End Function

    <TestMethod>
    Public Sub UnCombo_DescuentaSusProductos_YLosRegresaAlDevolverYAnular()
        CajaNueva(0D)
        Dim a As String = NuevoProducto(10)
        Dim b As String = NuevoProducto(10)
        Dim c As String = Combo(150D, a, 2D, b, 1D)
        Assert.AreEqual(2, Combos.Componentes(c).Count)
        ' Se venden 2 combos: salen 4 de A y 2 de B; el combo no tiene stock propio.
        Dim numero As Integer = Ventas.Guardar(Venta(c, 2, 150D), "")
        Assert.AreEqual(6, Stock(a))
        Assert.AreEqual(8, Stock(b))
        StringAssert.Contains(Convert.ToString(BD.Escalar(
            "SELECT referencia FROM movimientos_inventario WHERE producto_codigo = @c AND tipo = 'Venta'", "@c", a)), "(combo " & c & ")")
        ' Se devuelve un combo: vuelven 2 de A y 1 de B.
        Devoluciones.Registrar(numero, {New LineaDevolucion() With {.DetalleId = Linea(numero, c), .Cantidad = 1}}, "No lo quiso")
        Assert.AreEqual(8, Stock(a))
        Assert.AreEqual(9, Stock(b))
        ' Otra venta anulada regresa todo lo que salió.
        Dim otra As Integer = Ventas.Guardar(Venta(c, 3, 150D), "")
        Assert.AreEqual(2, Stock(a))
        Assert.AreEqual(6, Stock(b))
        Ventas.Anular(otra, "Prueba de combo")
        Assert.AreEqual(8, Stock(a))
        Assert.AreEqual(9, Stock(b))
        ' Si no alcanzan sus productos, el combo no se vende y nada cambia.
        Assert.ThrowsException(Of InvalidOperationException)(Function() Ventas.Guardar(Venta(c, 5, 150D), ""))
        Assert.AreEqual(8, Stock(a))
        Assert.AreEqual(9, Stock(b))
    End Sub

    <TestMethod>
    Public Sub UnCombo_SeRevisaAlGuardarYNoSeAparta()
        Dim a As String = NuevoProducto(10)
        Dim p As String = NuevoProducto(0)
        ' Un combo no lleva stock propio, no se lleva a sí mismo ni a un servicio.
        Assert.ThrowsException(Of ArgumentException)(Sub() Catalogo.GuardarOpciones(p, New OpcionesProducto() With {
            .Componentes = New List(Of KeyValuePair(Of String, Decimal)) From {New KeyValuePair(Of String, Decimal)(a, 1D)}}))
        Assert.ThrowsException(Of ArgumentException)(Sub() Catalogo.GuardarOpciones(p, New OpcionesProducto() With {.ControlaStock = False,
            .Componentes = New List(Of KeyValuePair(Of String, Decimal)) From {New KeyValuePair(Of String, Decimal)(p, 1D)}}))
        Assert.ThrowsException(Of ArgumentException)(Sub() Catalogo.GuardarOpciones(p, New OpcionesProducto() With {.ControlaStock = False,
            .Componentes = New List(Of KeyValuePair(Of String, Decimal)) From {New KeyValuePair(Of String, Decimal)(a, 1.5D)}}))
        Dim c As String = Combo(80D, a, 1D)
        Assert.ThrowsException(Of ArgumentException)(Sub() Combo(90D, c, 1D))
        ' Lo que va dentro de un combo no pasa a servicio.
        Inventario.AjustarA(a, 0D, 10D, "Prueba")
        Assert.ThrowsException(Of InvalidOperationException)(Sub() Catalogo.GuardarOpciones(a, New OpcionesProducto() With {.ControlaStock = False}))
        Inventario.Mover(a, "Entrada", 5D, "Prueba")
        CajaNueva(0D)
        Assert.ThrowsException(Of InvalidOperationException)(Function() Apartados.Crear(ClienteCredito(0D), Lineas(c, 1D), 10D, "Efectivo"))
        Assert.AreEqual(5, Stock(a))
        ' Al dejar de ser combo (sin productos), vuelve a ser un servicio normal.
        Catalogo.GuardarOpciones(c, New OpcionesProducto() With {.ControlaStock = False})
        Assert.AreEqual(0, Combos.Componentes(c).Count)
    End Sub

    <TestMethod>
    Public Sub LosLotes_SaleElQueVenceAntes_YAvisanLosVencidos()
        CajaNueva(0D)
        Dim p As String = NuevoProducto(5)
        Assert.ThrowsException(Of ArgumentException)(Sub() Catalogo.GuardarOpciones(p, New OpcionesProducto() With {.UsaLotes = True, .ControlaStock = False}))
        ' Al activar lotes, lo que ya hay queda "sin lote".
        Catalogo.GuardarOpciones(p, New OpcionesProducto() With {.UsaLotes = True})
        Assert.AreEqual(5D, EnLote(p, ""))
        Inventario.Mover(p, "Entrada", 10D, "Llegó", "L-A", Date.Today.AddDays(10))
        Compras.Registrar(ProveedorPrueba(), "F-LOTE", {New LineaCompra(p, 4D, 30D) With {.Lote = "L-B", .Vence = Date.Today.AddDays(100)}}, "", False)
        Assert.AreEqual(19D, SumaLotes(p))
        Assert.AreEqual(19, Stock(p))
        ' Se venden 12: primero el que vence antes (L-A), luego L-B; lo "sin lote" queda al final.
        Dim numero As Integer = Ventas.Guardar(Venta(p, 12, 100D), "")
        Assert.AreEqual(0D, EnLote(p, "L-A"))
        Assert.AreEqual(2D, EnLote(p, "L-B"))
        Assert.AreEqual(5D, EnLote(p, ""))
        ' Por vencer: L-B (100 días) solo aparece al mirar 120 días.
        Dim filas = Function(t As DataTable) t.Rows.Cast(Of DataRow)().Where(Function(f) Convert.ToString(f("Código")) = p).ToList()
        Assert.AreEqual(0, filas(Lotes.PorVencer()).Count)
        Assert.AreEqual(1, filas(Lotes.PorVencer(120)).Count)
        Inventario.Mover(p, "Entrada", 3D, "Llegó vencido", "L-V", Date.Today.AddDays(-1))
        Dim vencidos = filas(Lotes.PorVencer())
        Assert.AreEqual(1, vencidos.Count)
        Assert.AreEqual("Vencido", Convert.ToString(vencidos(0)("Estado")))
        ' Al anular, lo que vuelve queda "sin lote" y la suma de los lotes sigue igual al stock.
        Ventas.Anular(numero, "Prueba de lotes")
        Assert.AreEqual(17D, EnLote(p, ""))
        Assert.AreEqual(CDec(Stock(p)), SumaLotes(p))
        ' Un ajuste hacia abajo también sale del que vence antes (el vencido).
        Inventario.AjustarA(p, 19D, 22D, "Se botó lo vencido")
        Assert.AreEqual(0D, EnLote(p, "L-V"))
        Assert.AreEqual(19D, SumaLotes(p))
        Assert.AreEqual(3, Lotes.DeProducto(p).Rows.Count)
    End Sub

    <TestMethod>
    Public Sub LasVariantes_CopianElProductoSinStock()
        Dim base As String = NuevoProducto(5, 250D)
        Catalogo.GuardarOpciones(base, New OpcionesProducto() With {.Costo = 100D})
        Dim creados As List(Of String) = Catalogo.CrearVariantes(base, {"S", " M ", "s", ""})
        CollectionAssert.AreEqual({base & "-1", base & "-2"}, creados.ToArray())
        Dim v As DataTable = BD.Consultar("SELECT descripcion, precio, costo, stock, genero FROM productos WHERE codigo = @c", "@c", base & "-2")
        Assert.AreEqual("Producto de prueba " & base & " M", Convert.ToString(v.Rows(0)("descripcion")))
        Assert.AreEqual(250D, Convert.ToDecimal(v.Rows(0)("precio")))
        Assert.AreEqual(100D, Convert.ToDecimal(v.Rows(0)("costo")))
        Assert.AreEqual(0D, Convert.ToDecimal(v.Rows(0)("stock")))
        Assert.AreEqual("Accesorios", Convert.ToString(v.Rows(0)("genero")))
        ' La siguiente variante toma el siguiente número libre; una repetida no se crea.
        CollectionAssert.AreEqual({base & "-3"}, Catalogo.CrearVariantes(base, {"L"}).ToArray())
        Assert.ThrowsException(Of InvalidOperationException)(Function() Catalogo.CrearVariantes(base, {"S"}))
        Assert.ThrowsException(Of ArgumentException)(Function() Catalogo.CrearVariantes(base, {" "}))
        Assert.AreEqual(0L, Contar("SELECT COUNT(*) FROM productos WHERE codigo = '" & base & "-4'"))
        Seguridad.UsuarioActual = "cajero" : Seguridad.TipoActual = Roles.Cajero
        Assert.ThrowsException(Of UnauthorizedAccessException)(Function() Catalogo.CrearVariantes(base, {"XL"}))
    End Sub

    ' ------------------------------------------------------------------ precios con ISV incluido

    <TestMethod>
    Public Sub ConPreciosConIsv_ElClientePagaLaEtiqueta_YLasDevolucionesYLaUtilidadCuadran()
        CajaNueva(0D)
        Dim a As String = NuevoProducto(10, 100D)
        Dim x As String = NuevoProducto(10, 50D)
        BD.Ejecutar("UPDATE productos SET impuesto = 'exento' WHERE codigo = @c", "@c", x)
        BD.Ejecutar("UPDATE productos SET precio_mayoreo = 90, mayoreo_desde = 5 WHERE codigo = @c", "@c", a)
        ' Con un apartado pendiente no se cambia (se apartó con los precios de ahora).
        Dim ap As Integer = Apartados.Crear(ClienteCredito(0D), Lineas(a, 1D), 10D, "Efectivo")
        Assert.ThrowsException(Of InvalidOperationException)(Function() Fiscal.CambiarPreciosConIsv(True))
        BD.Ejecutar("UPDATE apartados SET estado = 'Cancelado' WHERE estado = 'Pendiente'")
        BD.Ejecutar("UPDATE productos SET stock = 10 WHERE codigo = @c", "@c", a)
        Assert.IsTrue(Fiscal.CambiarPreciosConIsv(True) > 0)
        Try
            Assert.IsTrue(Fiscal.PreciosConIsv)
            Assert.AreEqual(115D, Convert.ToDecimal(BD.Escalar("SELECT precio FROM productos WHERE codigo = @c", "@c", a)))
            Assert.AreEqual(103.5D, Convert.ToDecimal(BD.Escalar("SELECT precio_mayoreo FROM productos WHERE codigo = @c", "@c", a)))
            Assert.AreEqual(50D, Convert.ToDecimal(BD.Escalar("SELECT precio FROM productos WHERE codigo = @c", "@c", x)))
            ' Una caja que calculó sin ISV incluido no cobra.
            Dim vieja As DatosTicket = Venta(a, 2, 115D)
            vieja.PreciosConIsv = False
            Assert.ThrowsException(Of InvalidOperationException)(Function() Ventas.Guardar(vieja, ""))
            ' 2 x 115 = 230: eso paga el cliente; la base es 200 y el ISV 30.
            Dim t As DatosTicket = Venta(a, 2, 115D)
            t.PonerTotales(TotalesVenta.Calcular(t.Lineas, 0D, 15D, 15D, True), 15D, 15D)
            t.Recibido = t.Total
            t.PreciosConIsv = True
            Dim numero As Integer = Ventas.Guardar(t, "")
            Assert.AreEqual(230D, Convert.ToDecimal(BD.Escalar("SELECT total FROM ventas WHERE id = @id", "@id", numero)))
            Assert.AreEqual(200D, Convert.ToDecimal(BD.Escalar("SELECT base_general FROM ventas WHERE id = @id", "@id", numero)))
            Assert.AreEqual(30D, Convert.ToDecimal(BD.Escalar("SELECT isv_general FROM ventas WHERE id = @id", "@id", numero)))
            Assert.IsTrue(Ventas.Cargar(numero).PreciosConIsv.Value)
            Assert.IsTrue(ImpresorTicket.Componer(Ventas.Cargar(numero)).Any(Function(rg) rg.Texto.Contains("ISV incluido")))
            ' Se devuelve uno: vuelven 115.
            Dim r As ResultadoDevolucion = Devoluciones.Registrar(numero, {New LineaDevolucion() With {.DetalleId = Linea(numero, a), .Cantidad = 1}}, "Prueba")
            Assert.AreEqual(115D, r.Total)
            ' Un cliente exonerado paga el precio sin ISV.
            BD.Ejecutar("INSERT IGNORE INTO clientes (codigo, nombre, direccion, ruc, dni, celular, mail, exento, fecha_registro, fecha) " &
                        "VALUES ('CL901', 'Embajada', '', '', '', '', '', 1, CURDATE(), CURDATE())")
            Dim ex As DatosTicket = Venta(a, 1, 100D)
            ex.ExentoDocumento = "OCE-2026-002"
            ex.Lineas(0).Impuesto = Impuestos.Exento
            ex.PonerTotales(TotalesVenta.Calcular(ex.Lineas, 0D, 15D, 15D, True), 15D, 15D)
            ex.Recibido = ex.Total
            ex.PreciosConIsv = True
            Assert.AreEqual(100D, Convert.ToDecimal(BD.Escalar("SELECT total FROM ventas WHERE id = @id", "@id", Ventas.Guardar(ex, "CL901"))))
            ' La utilidad cuenta las ventas sin ISV: 100 de la que quedó y 100 de la exonerada.
            Dim fila As DataRow = Reportes.Utilidad(Date.Today, Date.Today).Rows.Cast(Of DataRow)().First(Function(f) Convert.ToString(f("Código")) = a)
            Assert.AreEqual(200D, Convert.ToDecimal(fila("Ventas")))
        Finally
            Fiscal.CambiarPreciosConIsv(False)
        End Try
        Assert.IsFalse(Fiscal.PreciosConIsv)
        Assert.AreEqual(100D, Convert.ToDecimal(BD.Escalar("SELECT precio FROM productos WHERE codigo = @c", "@c", a)))
        Assert.AreEqual(90D, Convert.ToDecimal(BD.Escalar("SELECT precio_mayoreo FROM productos WHERE codigo = @c", "@c", a)))
        ' Un cajero no lo cambia.
        Seguridad.UsuarioActual = "cajero" : Seguridad.TipoActual = Roles.Cajero
        Assert.ThrowsException(Of UnauthorizedAccessException)(Function() Fiscal.CambiarPreciosConIsv(True))
    End Sub

    ' ------------------------------------------------------------------ listas de precio y recetas

    <TestMethod>
    Public Sub UnClienteConLista_PagaElPrecioDeSuLista()
        CajaNueva(0D)
        Dim a As String = NuevoProducto(20, 100D)
        Dim b As String = NuevoProducto(20, 80D)
        BD.Ejecutar("UPDATE productos SET precio_mayoreo = 85, mayoreo_desde = 10 WHERE codigo = @c", "@c", a)
        Dim lista As Integer = ListasPrecio.Guardar(0, "Mayorista " & a, 10D)
        Assert.ThrowsException(Of InvalidOperationException)(Function() ListasPrecio.Guardar(0, "Mayorista " & a, 5D))
        Assert.ThrowsException(Of ArgumentException)(Function() ListasPrecio.Guardar(0, "Otra " & a, 100D))
        ListasPrecio.PonerPrecio(lista, b, 70D)
        Dim cliente As String = ClienteCredito(0D)
        ListasPrecio.AsignarCliente(cliente, lista)
        Assert.AreEqual(lista, ListasPrecio.DeCliente(cliente))
        Dim l As ListaDePrecio = ListasPrecio.Cargar(lista)
        Assert.AreEqual(90D, l.Precio(a, 100D))
        Assert.AreEqual(70D, l.Precio(b, 80D))
        ' Con el cliente: 90 (10 % menos) y 70 (precio fijo).
        Dim t As DatosTicket = Venta(a, 1, 90D)
        t.Lineas.Add(New LineaVenta() With {.Codigo = b, .Descripcion = "B", .Cantidad = 1, .Precio = 70D})
        Totalizar(t)
        Ventas.Guardar(t, cliente)
        ' Sin el cliente, ese precio no vale.
        Assert.ThrowsException(Of PrecioCambiadoException)(Function() Ventas.Guardar(Venta(a, 1, 90D), ""))
        ' Desde 10 unidades el precio por mayor (85) gana porque es menor que el de la lista (90).
        Ventas.Guardar(Venta(a, 10, 85D), cliente)
        ' Una cotización para el cliente lleva los precios de su lista.
        Dim cot As Integer = Cotizaciones.Guardar(Lineas(a, 2D), cliente, "")
        Assert.AreEqual(180D, Cotizaciones.Cargar(cot).Ticket.Subtotal)
        ' Al borrar la lista, el cliente vuelve al precio normal.
        ListasPrecio.Eliminar(lista)
        Assert.AreEqual(0, ListasPrecio.DeCliente(cliente))
        Assert.ThrowsException(Of PrecioCambiadoException)(Function() Ventas.Guardar(Venta(a, 1, 90D), cliente))
        Seguridad.UsuarioActual = "cajero" : Seguridad.TipoActual = Roles.Cajero
        Assert.ThrowsException(Of UnauthorizedAccessException)(Function() ListasPrecio.Guardar(0, "Cajero " & a, 5D))
    End Sub

    <TestMethod>
    Public Sub UnaReceta_DescuentaSusIngredientesConDecimales()
        CajaNueva(0D)
        Dim carne As String = NuevoProducto(2)
        Catalogo.GuardarOpciones(carne, New OpcionesProducto() With {.Fraccionable = True, .Unidad = "kg"})
        Dim pan As String = NuevoProducto(10)
        Dim hamburguesa As String = Combo(120D, carne, 0.15D, pan, 1D)
        Ventas.Guardar(Venta(hamburguesa, 3, 120D), "")
        Assert.AreEqual(1.55D, StockExacto(carne))
        Assert.AreEqual(7, Stock(pan))
    End Sub

    ' ---------------- Números de serie e IMEI ----------------

    Private Shared Function ConSeries(Optional garantiaMeses As Integer = 0) As String
        Dim p As String = NuevoProducto(0, 5000D)
        Catalogo.GuardarOpciones(p, New OpcionesProducto() With {.UsaSeries = True, .GarantiaMeses = garantiaMeses})
        Return p
    End Function

    Private Shared Function EstadoSerie(codigo As String, serie As String) As String
        Return Convert.ToString(BD.Escalar("SELECT estado FROM series WHERE producto_codigo = @c AND serie = @s", "@c", codigo, "@s", serie))
    End Function

    Private Shared Function VentaConSeries(codigo As String, ParamArray numeros() As String) As DatosTicket
        Dim t As DatosTicket = Venta(codigo, numeros.Length, 5000D)
        t.Lineas(0).Series = numeros.ToList()
        Return t
    End Function

    <TestMethod>
    Public Sub LosProductosConSerie_EntranYSalenConSuNumero_YLlevanGarantia()
        Dim p As String = ConSeries(12)
        ' La compra exige un número por unidad, sin repetir.
        Assert.ThrowsException(Of ArgumentException)(Function() Compras.Registrar(ProveedorPrueba(), "F-S1", {New LineaCompra(p, 2D, 3000D)}, "", False))
        Assert.ThrowsException(Of ArgumentException)(Function() Compras.Registrar(ProveedorPrueba(), "F-S1",
            {New LineaCompra(p, 2D, 3000D) With {.Series = New List(Of String) From {"IMEI-1", "imei-1"}}}, "", False))
        Assert.AreEqual(0, Stock(p))
        Compras.Registrar(ProveedorPrueba(), "F-S1", {New LineaCompra(p, 2D, 3000D) With {.Series = New List(Of String) From {"IMEI-1", "IMEI-2"}}}, "", False)
        Inventario.Mover(p, "Entrada", 1D, "Prueba", "", Nothing, New List(Of String) From {"IMEI-3"})
        Assert.AreEqual(3, Stock(p))
        CollectionAssert.AreEqual(New List(Of String) From {"IMEI-1", "IMEI-2", "IMEI-3"}, Series.Disponibles(p))
        ' Un número que ya está registrado no vuelve a entrar.
        Assert.ThrowsException(Of InvalidOperationException)(Function() Inventario.Mover(p, "Entrada", 1D, "Prueba", "", Nothing, New List(Of String) From {"IMEI-2"}))

        ' La venta exige los números, y que estén disponibles.
        Assert.ThrowsException(Of ArgumentException)(Function() Ventas.Guardar(Venta(p, 1D, 5000D), ""))
        Assert.ThrowsException(Of InvalidOperationException)(Function() Ventas.Guardar(VentaConSeries(p, "NO-EXISTE"), ""))
        Assert.AreEqual(3, Stock(p))
        Dim numero As Integer = Ventas.Guardar(VentaConSeries(p, "IMEI-2"), "")
        Assert.AreEqual(Series.Vendida, EstadoSerie(p, "IMEI-2"))
        Assert.AreEqual(Date.Today.AddMonths(12), Convert.ToDateTime(BD.Escalar("SELECT garantia_hasta FROM series WHERE serie = 'IMEI-2' AND producto_codigo = @c", "@c", p)))
        CollectionAssert.AreEqual(New List(Of String) From {"IMEI-2"}, Ventas.Cargar(numero).Lineas(0).Series)
        Assert.ThrowsException(Of InvalidOperationException)(Function() Ventas.Guardar(VentaConSeries(p, "IMEI-2"), ""))
        ' Se busca por parte del número.
        Dim hallado As DataTable = Series.Buscar("MEI-2")
        Assert.AreEqual(1, hallado.Rows.Count)
        Assert.AreEqual("En garantía", Convert.ToString(hallado.Rows(0)("Garantía")))

        ' Anular la venta la deja disponible otra vez.
        Ventas.Anular(numero, "Prueba")
        Assert.AreEqual(Series.Disponible, EstadoSerie(p, "IMEI-2"))
        Assert.AreEqual(3, Stock(p))
        ' No se aparta un producto con número de serie.
        Assert.ThrowsException(Of InvalidOperationException)(Function() Apartados.Crear(ClienteCredito(0D), Lineas(p, 1), 100D, "Efectivo"))
    End Sub

    <TestMethod>
    Public Sub UnaDevolucion_RegresaLosNumerosQueVuelven()
        Dim p As String = ConSeries()
        Inventario.Mover(p, "Entrada", 3D, "Prueba", "", Nothing, New List(Of String) From {"S-A", "S-B", "S-C"})
        Dim numero As Integer = Ventas.Guardar(VentaConSeries(p, "S-A", "S-B"), "")
        Assert.IsTrue(Series.DeVenta(numero)(p).SequenceEqual({"S-A", "S-B"}))
        ' Si no vuelven todas, hay que decir cuáles, y deben ser de esta venta.
        Assert.ThrowsException(Of ArgumentException)(Function() Devoluciones.Registrar(numero,
            {New LineaDevolucion() With {.DetalleId = Linea(numero, p), .Cantidad = 1D}}, "Falla"))
        Assert.ThrowsException(Of InvalidOperationException)(Function() Devoluciones.Registrar(numero,
            {New LineaDevolucion() With {.DetalleId = Linea(numero, p), .Cantidad = 1D, .Series = New List(Of String) From {"S-C"}}}, "Falla"))
        ' Vuelve dañado: queda de baja.
        Devoluciones.Registrar(numero, {New LineaDevolucion() With {.DetalleId = Linea(numero, p), .Cantidad = 1D, .AlStock = False,
                                                                   .Series = New List(Of String) From {"S-B"}}}, "Falla")
        Assert.AreEqual(Series.Baja, EstadoSerie(p, "S-B"))
        Assert.AreEqual(Series.Vendida, EstadoSerie(p, "S-A"))
        ' La última unidad vuelve sin decir el número: es la que queda.
        Devoluciones.Registrar(numero, {New LineaDevolucion() With {.DetalleId = Linea(numero, p), .Cantidad = 1D}}, "Ya no la quiere")
        Assert.AreEqual(Series.Disponible, EstadoSerie(p, "S-A"))
        Assert.AreEqual(2, Stock(p))
        ' Un producto con stock no pasa a llevar números de serie; ni uno por peso.
        Dim otro As String = NuevoProducto(4)
        Assert.ThrowsException(Of InvalidOperationException)(Sub() Catalogo.GuardarOpciones(otro, New OpcionesProducto() With {.UsaSeries = True}))
        Dim vacio As String = NuevoProducto(0)
        Assert.ThrowsException(Of ArgumentException)(Sub() Catalogo.GuardarOpciones(vacio, New OpcionesProducto() With {.UsaSeries = True, .Fraccionable = True, .Unidad = "kg"}))
    End Sub

    ' ---------------- Mesas y comandas ----------------

    ''' <summary>Producto de una categoría que se prepara en la estación dada ("" = no se prepara).</summary>
    Private Shared Function Plato(estacion As String, Optional precio As Decimal = 100D) As String
        Dim p As String = NuevoProducto(50, precio)
        Dim categoria As String = "Cat " & p
        BD.Ejecutar("INSERT INTO genero (codigo, nombre) VALUES (@c, @n)", "@c", "G" & p, "@n", categoria)
        BD.Ejecutar("UPDATE productos SET genero = @n WHERE codigo = @c", "@n", categoria, "@c", p)
        If estacion <> "" Then Comandas.PonerEstacion("G" & p, estacion)
        Return p
    End Function

    <TestMethod>
    Public Sub UnaMesa_TomaElPedido_LoMandaACadaEstacion_YAvisaLoQueYaNo()
        Dim hamburguesa As String = Plato("Cocina")
        Dim cerveza As String = Plato("Bar", 50D)
        Dim lata As String = Plato("")
        Dim mesa As Integer = Comandas.GuardarMesa(0, "Mesa " & hamburguesa, "Terraza")
        Assert.ThrowsException(Of InvalidOperationException)(Function() Comandas.GuardarMesa(0, "Mesa " & hamburguesa, ""))
        Dim c As Integer = Comandas.Abrir(mesa, 3)
        ' Dos meseros no abren dos cuentas en la misma mesa.
        Assert.AreEqual(c, Comandas.Abrir(mesa))
        Comandas.Agregar(c, hamburguesa, 1D)
        Comandas.Agregar(c, hamburguesa, 1D)
        Comandas.Agregar(c, hamburguesa, 1D, "sin cebolla")
        Comandas.Agregar(c, cerveza, 2D)
        Comandas.Agregar(c, lata, 1D)
        Dim cuenta As Comanda = Comandas.Cargar(c)
        Assert.AreEqual(4, cuenta.Lineas.Count)
        Assert.AreEqual(2D, cuenta.Lineas(0).Cantidad)
        Assert.AreEqual(500D, cuenta.Total)   ' 3 x 100 + 2 x 50 + 100
        ' Cada estación recibe lo suyo; lo que no se prepara no se manda.
        Dim porEnviar As Dictionary(Of String, List(Of LineaComanda)) = Comandas.PorEnviar(c)
        Assert.AreEqual(2, porEnviar.Count)
        Assert.AreEqual(2, porEnviar("Cocina").Count)
        Assert.AreEqual(1, porEnviar("Bar").Count)
        Dim papel As String = String.Join(vbLf, Comandas.Componer(cuenta, "Cocina", porEnviar("Cocina")).Select(Function(r) r.Texto))
        StringAssert.Contains(papel, "2 x Producto de prueba " & hamburguesa)
        StringAssert.Contains(papel, "* sin cebolla")
        Comandas.MarcarEnviado(porEnviar("Cocina"))
        Comandas.MarcarEnviado(porEnviar("Bar"))
        Assert.AreEqual(0, Comandas.PorEnviar(c).Count)
        ' Una más se suma en un renglón nuevo (la otra ya está en la cocina).
        Comandas.Agregar(c, hamburguesa, 1D)
        Assert.AreEqual(1D, Comandas.PorEnviar(c)("Cocina").Single().PorEnviar)
        ' Bajar lo que ya se mandó: un cajero necesita autorización; la cocina recibe "YA NO".
        Dim cerv As LineaComanda = Comandas.Cargar(c).Lineas.First(Function(l) l.Codigo = cerveza)
        Seguridad.UsuarioActual = "cajero" : Seguridad.TipoActual = Roles.Cajero
        Assert.ThrowsException(Of UnauthorizedAccessException)(Sub() Comandas.CambiarCantidad(cerv.Id, 1D))
        Seguridad.UsuarioActual = "admin" : Seguridad.TipoActual = Roles.Administrador
        Comandas.CambiarCantidad(cerv.Id, 1D)
        Dim bar As List(Of LineaComanda) = Comandas.PorEnviar(c)("Bar")
        Assert.AreEqual(-1D, bar.Single().PorEnviar)
        StringAssert.Contains(String.Join(vbLf, Comandas.Componer(Comandas.Cargar(c), "Bar", bar).Select(Function(r) r.Texto)), "YA NO: 1 x")
        Assert.AreEqual(1L, Contar("SELECT COUNT(*) FROM bitacora WHERE accion = 'Comanda' AND detalle LIKE @d", "@d", "Cuenta " & c & ":%"))
        ' Lo que no se mandó se borra al quitarlo.
        Dim nueva As LineaComanda = Comandas.Cargar(c).Lineas.Last(Function(l) l.Codigo = hamburguesa)
        Comandas.CambiarCantidad(nueva.Id, 0D)
        Assert.IsFalse(Comandas.Cargar(c).Lineas.Any(Function(l) l.Id = nueva.Id))

        ' Pasar a otra mesa: solo a una libre.
        Dim otra As Integer = Comandas.GuardarMesa(0, "Barra " & hamburguesa, "")
        Dim ocupada As Integer = Comandas.GuardarMesa(0, "Ocupada " & hamburguesa, "")
        Comandas.Abrir(ocupada)
        Assert.ThrowsException(Of InvalidOperationException)(Sub() Comandas.CambiarMesa(c, ocupada))
        Comandas.CambiarMesa(c, otra)
        Assert.AreEqual(otra, Comandas.Cargar(c).MesaId)
        ' Una mesa con cuenta abierta no se quita.
        Assert.ThrowsException(Of InvalidOperationException)(Sub() Comandas.EliminarMesa(otra))
        Comandas.EliminarMesa(mesa)
        Assert.IsFalse(Comandas.Mesas().Rows.Cast(Of DataRow)().Any(Function(f) Convert.ToInt32(f("id")) = mesa))
    End Sub

    <TestMethod>
    Public Sub LaCuentaDeLaMesa_SeCobraUnaSolaVez_YSeCancelaConMotivo()
        Dim plato1 As String = Plato("Cocina", 150D)
        Dim mesa As Integer = Comandas.GuardarMesa(0, "Mesa " & plato1, "")
        Dim c As Integer = Comandas.Abrir(mesa)
        Comandas.Agregar(c, plato1, 2D)
        Dim cuenta As Comanda = Comandas.Cargar(c)
        Dim t As DatosTicket = Venta(plato1, 2D, 150D)
        t.ComandaId = c
        Dim numero As Integer = Ventas.Guardar(t, "")
        Assert.AreEqual(Comandas.Cobrada, Comandas.Cargar(c).Estado)
        Assert.AreEqual(CLng(numero), Contar("SELECT venta_id FROM comandas WHERE id = @c", "@c", c))
        Assert.AreEqual("Mesa " & plato1, Ventas.Cargar(numero).Mesa)
        Assert.IsTrue(Comandas.Mesas().Rows.Cast(Of DataRow)().Single(Function(f) Convert.ToInt32(f("id")) = mesa).IsNull("comanda_id"))
        ' Otra caja que intente cobrar la misma cuenta no guarda nada.
        Dim antes As Integer = Stock(plato1)
        Dim t2 As DatosTicket = Venta(plato1, 2D, 150D)
        t2.ComandaId = c
        Assert.ThrowsException(Of InvalidOperationException)(Function() Ventas.Guardar(t2, ""))
        Assert.AreEqual(antes, Stock(plato1))
        ' Ya cobrada, no se le agrega nada.
        Assert.ThrowsException(Of InvalidOperationException)(Sub() Comandas.Agregar(c, plato1, 1D))

        ' Cancelar: hace falta el motivo; con algo ya en la cocina, el cajero necesita autorización.
        Dim c2 As Integer = Comandas.Abrir(mesa)
        Assert.AreNotEqual(c, c2)
        Comandas.Agregar(c2, plato1, 1D)
        Comandas.MarcarEnviado(Comandas.PorEnviar(c2)("Cocina"))
        Assert.ThrowsException(Of ArgumentException)(Sub() Comandas.Cancelar(c2, " "))
        Seguridad.UsuarioActual = "cajero" : Seguridad.TipoActual = Roles.Cajero
        Assert.ThrowsException(Of UnauthorizedAccessException)(Sub() Comandas.Cancelar(c2, "Se fueron"))
        Seguridad.UsuarioActual = "admin" : Seguridad.TipoActual = Roles.Administrador
        Comandas.Cancelar(c2, "Se fueron")
        Assert.AreEqual(Comandas.Cancelada, Comandas.Cargar(c2).Estado)
        Assert.AreEqual(1L, Contar("SELECT COUNT(*) FROM bitacora WHERE accion = 'Comanda cancelada' AND detalle = @d", "@d", "Cuenta " & c2 & ": Se fueron"))
        Dim t3 As DatosTicket = Venta(plato1, 1D, 150D)
        t3.ComandaId = c2
        Assert.ThrowsException(Of InvalidOperationException)(Function() Ventas.Guardar(t3, ""))
    End Sub

End Class
