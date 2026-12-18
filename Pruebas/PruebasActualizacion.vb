Imports Microsoft.VisualStudio.TestTools.UnitTesting
Imports Proyecto_Sistema_de_Venta

''' <summary>
''' Una caja con la 1.4.0 que se actualiza a la 1.5.0 no pierde nada. La base de partida
''' (Pruebas/Datos/base-1.4.0.sql) la armó el código de la etiqueta v1.4.0, no una copia a mano:
''' esquema 15, 12 productos, 2 clientes, 1 usuario y 5 ventas con su caja abierta.
''' Se carga en una base temporal propia y se borra al terminar.
''' </summary>
<TestClass>
Public Class PruebasActualizacion

    Private Shared ReadOnly Base As String = Entorno.BasePruebas & "_140"
    Private Shared _hayMySql As Boolean
    Private Shared _motivo As String = ""
    Private Shared _baseAntes As String

    Private Shared Function Variable(nombre As String, defecto As String) As String
        Dim v As String = Environment.GetEnvironmentVariable("SISTEMAVENTA_PRUEBAS_" & nombre)
        Return If(String.IsNullOrEmpty(v), defecto, v)
    End Function

    <ClassInitialize>
    Public Shared Sub Iniciar(contexto As TestContext)
        _baseAntes = AppConfig.BdNombre
        AppConfig.BdServidor = Variable("SERVIDOR", "localhost")
        AppConfig.BdPuerto = Integer.Parse(Variable("PUERTO", "3306"))
        AppConfig.BdUsuario = Variable("USUARIO", "root")
        AppConfig.BdClave = Variable("CLAVE", "")
        Try
            Using cn As New MySqlConnector.MySqlConnection(BD.CadenaConexion(False))
                cn.Open()
            End Using
            _hayMySql = True
        Catch ex As Exception
            _hayMySql = False
            _motivo = ex.Message
        End Try
    End Sub

    <ClassCleanup>
    Public Shared Sub Terminar()
        If _hayMySql Then
            Using cn As New MySqlConnector.MySqlConnection(BD.CadenaConexion(False))
                cn.Open()
                Ejecutar(cn, "DROP DATABASE IF EXISTS `" & Base & "`")
            End Using
        End If
        AppConfig.BdNombre = _baseAntes
        Logo.Olvidar()
    End Sub

    Private Shared Sub Ejecutar(cn As MySqlConnector.MySqlConnection, sql As String)
        Using cmd As New MySqlConnector.MySqlCommand(sql, cn)
            cmd.CommandTimeout = 120
            cmd.ExecuteNonQuery()
        End Using
    End Sub

    <TestInitialize>
    Public Sub Preparar()
        If Not _hayMySql Then
            If Environment.GetEnvironmentVariable("SISTEMAVENTA_PRUEBAS_EXIGIR") = "1" Then Assert.Fail("No hay MySQL para las pruebas: " & _motivo)
            Assert.Inconclusive("No hay MySQL para las pruebas: " & _motivo)
        End If
        ' Cada prueba parte de la base de la 1.4.0 recién cargada: no depende del orden en que corren.
        CargarBase140()
        AppConfig.BdNombre = Base
    End Sub

    Private Shared Sub CargarBase140()
        Using cn As New MySqlConnector.MySqlConnection(BD.CadenaConexion(False))
            cn.Open()
            Ejecutar(cn, "DROP DATABASE IF EXISTS `" & Base & "`")
            Ejecutar(cn, "CREATE DATABASE `" & Base & "` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci")
            cn.ChangeDatabase(Base)
            Dim volcado As String = IO.File.ReadAllText(IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Datos", "base-1.4.0.sql"))
            Ejecutar(cn, volcado)
        End Using
    End Sub

    <TestCleanup>
    Public Sub Limpiar()
        AppConfig.BdNombre = _baseAntes
    End Sub

    Private Shared Function Numero(sql As String, ParamArray p() As Object) As Decimal
        Return Convert.ToDecimal(BD.Escalar(sql, p))
    End Function

    <TestMethod>
    Public Sub DeLa140ALa150_NoSePierdeNada()
        Assert.AreEqual(15D, Numero("SELECT valor FROM ajustes WHERE clave = 'esquema.version'"), "la base de partida es de la 1.4.0")
        Dim totalAntes As Decimal = Numero("SELECT SUM(total) FROM ventas")
        Dim stockAntes As Decimal = Numero("SELECT SUM(stock) FROM productos")
        Dim detalleAntes As Decimal = Numero("SELECT COUNT(*) FROM detalle_venta")

        BD.AsegurarEsquema()

        Assert.AreEqual(CDec(BD.VersionEsquema), Numero("SELECT valor FROM ajustes WHERE clave = 'esquema.version'"))
        Assert.AreEqual(12D, Numero("SELECT COUNT(*) FROM productos"))
        Assert.AreEqual(2D, Numero("SELECT COUNT(*) FROM clientes"))
        Assert.AreEqual(1D, Numero("SELECT COUNT(*) FROM usuarios"))
        Assert.AreEqual(5D, Numero("SELECT COUNT(*) FROM ventas"))
        Assert.AreEqual(detalleAntes, Numero("SELECT COUNT(*) FROM detalle_venta"))
        Assert.AreEqual(totalAntes, Numero("SELECT SUM(total) FROM ventas"), "los totales de las ventas no cambian")
        Assert.AreEqual(stockAntes, Numero("SELECT SUM(stock) FROM productos"), "el stock no cambia")
        Assert.AreEqual("Cliente de la 1.4.0", Convert.ToString(BD.Escalar("SELECT nombre FROM clientes WHERE codigo = 'CL900'")), "los acentos y la ñ siguen bien")
        Assert.AreEqual("Producto de 1.4.0 número 7", Convert.ToString(BD.Escalar("SELECT descripcion FROM productos WHERE codigo = 'P007'")))
        ' El administrador de la 1.4.0 sigue entrando con su clave.
        Dim hash As String = Convert.ToString(BD.Escalar("SELECT clave_hash FROM usuarios WHERE nombre = 'admin'"))
        Assert.IsTrue(Seguridad.VerificarClave("clave-de-prueba-140", hash))
        ' La caja que quedó abierta en la 1.4.0 sigue abierta.
        Assert.IsTrue(Caja.TurnoAbiertoId() > 0)
        ' Lo nuevo de la 1.5.0 está y empieza vacío.
        Assert.AreEqual(0D, Numero("SELECT COUNT(*) FROM logo_negocio"))
        Logo.Olvidar()
        Assert.IsFalse(Logo.Existe)
    End Sub

    <TestMethod>
    Public Sub DespuesDeActualizar_SeVendeComoSiempre()
        BD.AsegurarEsquema()
        Seguridad.UsuarioActual = "admin"
        Seguridad.TipoActual = "Administrador"
        Dim t As New DatosTicket() With {.Cajero = "admin", .ClienteNombre = "Cliente de la 1.4.0", .MetodoPago = "Efectivo"}
        t.Lineas.Add(New LineaVenta() With {.Codigo = "P010", .Descripcion = "Producto", .Cantidad = 2D, .Precio = 110D})
        Dim tot As TotalesVenta = TotalesVenta.Calcular(t.Lineas, 0D, 15D)
        t.Subtotal = tot.Subtotal : t.Descuento = tot.Descuento : t.Impuesto = tot.Impuesto
        t.ImpuestoPorc = 15D : t.Total = tot.Total : t.Recibido = tot.Total
        Dim antes As Decimal = Numero("SELECT stock FROM productos WHERE codigo = 'P010'")
        Dim nuevaVenta As Integer = Ventas.Guardar(t, "CL900")
        Assert.IsTrue(nuevaVenta > 5, "la numeración sigue después de las ventas de la 1.4.0")
        Assert.AreEqual(antes - 2D, Numero("SELECT stock FROM productos WHERE codigo = 'P010'"))
    End Sub

End Class
