Imports Microsoft.VisualStudio.TestTools.UnitTesting

''' <summary>
''' Preparación común a todas las pruebas: la configuración va a una carpeta temporal propia,
''' así ninguna prueba lee ni escribe el config.ini real de la computadora.
''' </summary>
<TestClass>
Public Class Entorno

    Private Shared _carpeta As String = ""

    ''' <summary>Base temporal de las pruebas de MySQL. SISTEMAVENTA_PRUEBAS_BASE la cambia (una por worktree).</summary>
    Public Shared ReadOnly Property BasePruebas As String
        Get
            Dim v As String = Environment.GetEnvironmentVariable("SISTEMAVENTA_PRUEBAS_BASE")
            Return If(String.IsNullOrWhiteSpace(v), "sistema_venta_pruebas", v.Trim())
        End Get
    End Property

    <AssemblyInitialize>
    Public Shared Sub Iniciar(contexto As TestContext)
        If String.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("SISTEMAVENTA_CONFIG")) Then
            _carpeta = IO.Path.Combine(IO.Path.GetTempPath(), "sistema_venta_config_pruebas_" & Guid.NewGuid().ToString("N"))
            IO.Directory.CreateDirectory(_carpeta)
            Environment.SetEnvironmentVariable("SISTEMAVENTA_CONFIG", _carpeta)
        End If
        ' Las pruebas no crean el usuario pos_app en el servidor (ver LasPruebasNoCreanUsuariosEnElServidor).
        Proyecto_Sistema_de_Venta.BD.PermitirUsuarioPropio = False
        ' Los PDF de las pruebas tampoco van a Documentos\Sistema de Venta del usuario.
        If String.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("SISTEMAVENTA_DOCUMENTOS")) Then
            Dim docs As String = IO.Path.Combine(If(_carpeta = "", IO.Path.GetTempPath(), _carpeta), "documentos")
            IO.Directory.CreateDirectory(docs)
            Environment.SetEnvironmentVariable("SISTEMAVENTA_DOCUMENTOS", docs)
        End If
    End Sub

    <AssemblyCleanup>
    Public Shared Sub Terminar()
        If _carpeta = "" Then Return
        Environment.SetEnvironmentVariable("SISTEMAVENTA_CONFIG", Nothing)
        Try
            IO.Directory.Delete(_carpeta, True)
        Catch ex As IO.IOException
        End Try
    End Sub

End Class

<TestClass>
Public Class PruebasEntorno

    <TestMethod>
    Public Sub LasPruebasNoUsanLaConfiguracionReal()
        Dim real As String = IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SistemaVentaPcPlanet")
        Dim usada As String = IO.Path.GetDirectoryName(Proyecto_Sistema_de_Venta.AppConfig.Archivo)
        Assert.IsFalse(String.Equals(IO.Path.GetFullPath(real).TrimEnd("\"c), IO.Path.GetFullPath(usada).TrimEnd("\"c), StringComparison.OrdinalIgnoreCase),
                       "Las pruebas no deben leer ni escribir el config.ini real: " & usada)
        StringAssert.StartsWith(IO.Path.GetFullPath(usada), IO.Path.GetFullPath(IO.Path.GetTempPath()))
    End Sub

    ''' <summary>
    ''' Al entrar, el programa crea su usuario de MySQL (pos_app) si no existe, con permisos solo sobre la
    ''' base de ese momento. En las pruebas eso no debe pasar: en un servidor nuevo (el de GitHub Actions)
    ''' las pruebas siguientes quedaban conectadas como pos_app y sin permiso sobre sus propias bases.
    ''' </summary>
    <TestMethod>
    Public Sub LasPruebasNoCreanUsuariosEnElServidor()
        Dim servidor = Proyecto_Sistema_de_Venta.AppConfig.BdServidor, puerto = Proyecto_Sistema_de_Venta.AppConfig.BdPuerto
        Dim usuario = Proyecto_Sistema_de_Venta.AppConfig.BdUsuario, clave = Proyecto_Sistema_de_Venta.AppConfig.BdClave
        ' Un puerto donde no hay nada: si intentara crear el usuario, fallaría al conectarse.
        Proyecto_Sistema_de_Venta.AppConfig.BdServidor = "127.0.0.1"
        Proyecto_Sistema_de_Venta.AppConfig.BdPuerto = 1
        Proyecto_Sistema_de_Venta.AppConfig.BdUsuario = "root"
        Proyecto_Sistema_de_Venta.AppConfig.BdClave = ""
        Try
            Assert.IsFalse(Proyecto_Sistema_de_Venta.BD.UsarUsuarioPropio(), "En las pruebas no se crea pos_app.")
            Assert.AreEqual("root", Proyecto_Sistema_de_Venta.AppConfig.BdUsuario)
        Finally
            Proyecto_Sistema_de_Venta.AppConfig.BdServidor = servidor
            Proyecto_Sistema_de_Venta.AppConfig.BdPuerto = puerto
            Proyecto_Sistema_de_Venta.AppConfig.BdUsuario = usuario
            Proyecto_Sistema_de_Venta.AppConfig.BdClave = clave
        End Try
    End Sub

End Class
