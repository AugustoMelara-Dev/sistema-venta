Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.Reflection
Imports System.Runtime.InteropServices
Imports System.Text
Imports System.Threading
Imports System.Windows.Forms
Imports Microsoft.VisualStudio.TestTools.UnitTesting
Imports Proyecto_Sistema_de_Venta

''' <summary>
''' Recorre todas las pantallas y diálogos del programa como lo haría un usuario, pero fuera de la
''' pantalla: la ventana principal se abre lejos del monitor, sin barra de tareas, y se pulsa cada botón
''' del menú; los diálogos se abren por su función y el interceptor de Ui los revisa en lugar de mostrarlos.
''' Se hace con una base vacía y con una con los datos de demostración, en 1024×768, 1366×768 y 1920×1080.
'''
''' Deja capturas, un index.html para mirarlas y un resumen en docs/consolidacion/capturas/ (no van a git).
''' Lo que encuentra el revisor se compara con Pruebas/PantallasPendientes.txt: un problema nuevo
''' hace fallar la prueba, y uno que ya se arregló pide que se borre de la lista (la lista solo baja).
''' </summary>
<TestClass>
Public Class PruebasPantallas

    ' ------------------------------------------------------------------ datos del recorrido

    Public Class Revision
        Public Pantalla As String = ""
        Public Estado As String = ""
        Public Tamano As String = ""
        Public Milisegundos As Long
        Public Captura As String = ""
        Public Problemas As New List(Of ProblemaPantalla)()
        ''' <summary>Excepciones, errores guardados en errores.log y mensajes de error al abrir.</summary>
        Public Errores As New List(Of String)()
    End Class

    Private Shared ReadOnly Tamanos As Size() = {New Size(1024, 768), New Size(1366, 768), New Size(1920, 1080)}

    ''' <summary>Los botones del menú lateral, en el orden en que aparecen.</summary>
    Private Shared ReadOnly BotonesMenu As String() = {"btnInicio", "btnVentas", "btnMesas", "btnCaja", "btnProductos", "btnLista", "btnCompras",
                                                       "btnClientes", "btnCategorias", "btnLector", "btnReportes", "btnUsuarios", "btnFiscal",
                                                       "btnCopias", "btnConfig"}

    Private Const ClaveAdmin As String = "clave-de-prueba"
    Private Shared _hayMySql As Boolean
    Private Shared _motivo As String = ""
    Private Shared _carpetaCopias As String = ""
    Private Shared _carpetaCapturas As String = ""
    Private Shared _raiz As String = ""

    Private Shared _revisiones As List(Of Revision)
    Private Shared _mensajes As New List(Of String)()
    Private Shared _focoRobado As New List(Of String)()
    Private Shared _actual As Revision
    Private Shared _fallaRecorrido As String = Nothing
    Private Shared _ultimoPaso As String = "(ninguno)"

    ''' <summary>Anota qué está haciendo el recorrido, para saber dónde quedó si se cuelga.</summary>
    Private Shared Sub Paso(texto As String)
        _ultimoPaso = DateTime.Now.ToString("HH:mm:ss") & " " & texto & If(_actual Is Nothing, "", " · " & _actual.Pantalla & " [" & _actual.Estado & " " & _actual.Tamano & "]")
    End Sub

    Private Shared Function Variable(nombre As String, defecto As String) As String
        Dim v As String = Environment.GetEnvironmentVariable("SISTEMAVENTA_PRUEBAS_" & nombre)
        Return If(String.IsNullOrEmpty(v), defecto, v)
    End Function

    Private Shared Function Base(estado As String) As String
        Return Entorno.BasePruebas & "_pantallas_" & estado
    End Function

    ' ------------------------------------------------------------------ preparar

    <ClassInitialize>
    Public Shared Sub Iniciar(contexto As TestContext)
        _raiz = BuscarRaiz()
        _carpetaCapturas = IO.Path.Combine(_raiz, "docs", "consolidacion", "capturas")
        AppConfig.BdServidor = Variable("SERVIDOR", "localhost")
        AppConfig.BdPuerto = Integer.Parse(Variable("PUERTO", "3306"))
        AppConfig.BdUsuario = Variable("USUARIO", "root")
        AppConfig.BdClave = Variable("CLAVE", "")
        _carpetaCopias = IO.Path.Combine(IO.Path.GetTempPath(), "sistema_venta_pantallas_copias_" & Guid.NewGuid().ToString("N"))
        AppConfig.RespaldoCarpeta = _carpetaCopias
        AppConfig.BuscarActualizaciones = False
        Try
            For Each estado As String In {"vacia", "demo"}
                AppConfig.BdNombre = Base(estado)
                BorrarBase(AppConfig.BdNombre)
                BD.AsegurarEsquema()
                BD.Ejecutar("UPDATE ajustes SET valor = '15' WHERE clave = 'venta.impuesto'")
                Fiscal.Recargar()
                BD.CrearPrimerAdministrador("admin", ClaveAdmin, estado = "demo")
                If estado = "demo" Then CargarMovimientosDeDemostracion()
            Next
            _hayMySql = True
        Catch ex As Exception
            _hayMySql = False
            _motivo = If(Environment.GetEnvironmentVariable("SISTEMAVENTA_PRUEBAS_EXIGIR") = "1", ex.ToString(), ex.Message)
        End Try
    End Sub

    <ClassCleanup>
    Public Shared Sub Terminar()
        If _hayMySql Then
            For Each estado As String In {"vacia", "demo"}
                Try
                    BorrarBase(Base(estado))
                Catch ex As Exception
                End Try
            Next
        End If
        Try
            If IO.Directory.Exists(_carpetaCopias) Then IO.Directory.Delete(_carpetaCopias, True)
        Catch ex As IO.IOException
        End Try
    End Sub

    Private Shared Function BuscarRaiz() As String
        Dim d As New IO.DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory)
        While d IsNot Nothing
            If IO.File.Exists(IO.Path.Combine(d.FullName, "verificar.ps1")) Then Return d.FullName
            d = d.Parent
        End While
        Throw New InvalidOperationException("No se encontró la raíz del repositorio (verificar.ps1).")
    End Function

    Private Shared Sub BorrarBase(nombre As String)
        Using cn As New MySqlConnector.MySqlConnection(BD.CadenaConexion(False))
            cn.Open()
            Using cmd As New MySqlConnector.MySqlCommand("DROP DATABASE IF EXISTS `" & nombre & "`", cn)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    ''' <summary>Un día de tienda ficticio: caja abierta, algunas ventas y mesas encendidas.</summary>
    Private Shared Sub CargarMovimientosDeDemostracion()
        Seguridad.UsuarioActual = "admin"
        Seguridad.TipoActual = "Administrador"
        Comandas.Activar(True)
        BD.Ejecutar("INSERT INTO usuarios (codigo, nombre, clave_hash, tipo) VALUES ('UR002', 'cajero', @h, 'Cajero')", "@h", Seguridad.CrearHash("clave-del-cajero"))
        If Caja.TurnoAbiertoId() = 0 Then Caja.Abrir(500D)
        ' Un logo de ejemplo, para ver en las capturas cómo sale en Configuración y en los tickets.
        Using b As New Bitmap(480, 160)
            Using g As Graphics = Graphics.FromImage(b)
                g.Clear(Color.White)
                g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
                g.FillEllipse(New SolidBrush(Color.FromArgb(37, 99, 235)), 8, 8, 144, 144)
                Using f As New Font("Segoe UI", 54, FontStyle.Bold, GraphicsUnit.Pixel), f2 As New Font("Segoe UI", 64, FontStyle.Bold, GraphicsUnit.Pixel)
                    g.DrawString("PC", f, Brushes.White, 26, 36)
                    g.DrawString("Planet", f2, New SolidBrush(Color.FromArgb(17, 24, 39)), 160, 36)
                End Using
            End Using
            Logo.GuardarImagen(b)
        End Using
        Vender("AC001", 2D, 349D, "Efectivo", "CL001")
        Vender("MN001", 1D, 3299D, "Tarjeta", "CL002")
        Vender("AL001", 3D, 229D, "Efectivo", "CL001")
        Vender("GM003", 1D, 1599D, "Transferencia", "CL004")
    End Sub

    Private Shared Sub Vender(codigo As String, cantidad As Decimal, precio As Decimal, metodo As String, cliente As String)
        Dim t As New DatosTicket() With {.Cajero = "admin", .ClienteNombre = "Consumidor final", .MetodoPago = metodo}
        t.Lineas.Add(New LineaVenta() With {.Codigo = codigo, .Descripcion = codigo, .Cantidad = cantidad, .Precio = precio})
        Dim tot As TotalesVenta = TotalesVenta.Calcular(t.Lineas, t.DescuentoPorc, 15D)
        t.Subtotal = tot.Subtotal
        t.Descuento = tot.Descuento
        t.Impuesto = tot.Impuesto
        t.ImpuestoPorc = 15D
        t.Total = tot.Total
        t.Recibido = tot.Total
        Ventas.Guardar(t, cliente)
    End Sub

    Private Sub ExigirMySql()
        If _hayMySql Then Return
        If Environment.GetEnvironmentVariable("SISTEMAVENTA_PRUEBAS_EXIGIR") = "1" Then Assert.Fail("No hay MySQL para las pruebas de pantallas: " & _motivo)
        Assert.Inconclusive("No hay MySQL para las pruebas de pantallas: " & _motivo)
    End Sub

    ' ------------------------------------------------------------------ pruebas

    <TestMethod>
    Public Sub TodasLasPantallasYDialogosAbrenSinErrores()
        ExigirMySql()
        Dim rev As List(Of Revision) = Recorrido()
        Dim conErrores = rev.Where(Function(r) r.Errores.Count > 0).ToList()
        Dim detalle As New StringBuilder()
        For Each r As Revision In conErrores
            detalle.AppendLine(r.Estado & " " & r.Tamano & " " & r.Pantalla & ":")
            For Each e As String In r.Errores
                detalle.AppendLine("   " & e)
            Next
        Next
        Assert.AreEqual(0, conErrores.Count, "Pantallas con errores al abrir:" & Environment.NewLine & detalle.ToString())
    End Sub

    <TestMethod>
    Public Sub NingunaPantallaTomaElFoco()
        ExigirMySql()
        Recorrido()
        Assert.AreEqual(0, _focoRobado.Count, "Una ventana de las pruebas quedó en primer plano: " & String.Join("; ", _focoRobado.Distinct()))
    End Sub

    ''' <summary>
    ''' Meta: cada pantalla abre (carga y se pinta) en menos de 300 ms, medida como la mediana de cinco aperturas
    ''' (resumen.md trae la tabla y el uso del procesador). La prueba corta en el doble, 600 ms: con el equipo
    ''' al 76-100 % por otros programas las mismas pantallas midieron hasta 585 ms, y una prueba que falla por
    ''' lo que hace el resto del equipo no avisa de nada. Un cambio que de verdad la haga lenta sí la hace fallar.
    ''' </summary>
    <TestMethod>
    Public Sub NingunaPantallaTardaElDobleDeLaMeta()
        ExigirMySql()
        Recorrido()
        Assert.IsTrue(Tiempos.Count >= 8, "Se midieron " & Tiempos.Count & " pantallas.")
        Dim lentas = Tiempos.Where(Function(t) Mediana(t.Value) >= 600).Select(Function(t) t.Key & " " & Mediana(t.Value) & " ms").ToList()
        Assert.AreEqual(0, lentas.Count, "Mediana de 600 ms o más (meta: 300; procesador " & CargaEquipo & "): " & String.Join(", ", lentas))
    End Sub

    <TestMethod>
    Public Sub LaCalidadDeLasPantallasNoEmpeora()
        ExigirMySql()
        Dim rev As List(Of Revision) = Recorrido()
        Dim encontrados As New SortedSet(Of String)(StringComparer.Ordinal)
        For Each r As Revision In rev
            For Each p As ProblemaPantalla In r.Problemas
                encontrados.Add(p.Clave(r.Pantalla & " [" & r.Estado & " " & r.Tamano & "]"))
            Next
        Next
        Dim archivo As String = IO.Path.Combine(_raiz, "Pruebas", "PantallasPendientes.txt")
        Dim pendientes As New SortedSet(Of String)(StringComparer.Ordinal)
        If IO.File.Exists(archivo) Then
            For Each l As String In IO.File.ReadAllLines(archivo, Encoding.UTF8)
                If l.Trim() <> "" AndAlso Not l.StartsWith("#") Then pendientes.Add(l.Trim())
            Next
        End If
        ' Lo que encontró esta corrida, para copiarlo a la lista si hace falta.
        IO.File.WriteAllLines(IO.Path.Combine(_carpetaCapturas, "encontrados.txt"), encontrados, New UTF8Encoding(True))

        Dim nuevos As List(Of String) = encontrados.Where(Function(x) Not pendientes.Contains(x)).ToList()
        Dim arreglados As List(Of String) = pendientes.Where(Function(x) Not encontrados.Contains(x)).ToList()
        Dim m As New StringBuilder()
        If nuevos.Count > 0 Then
            m.AppendLine(nuevos.Count & " problemas nuevos (no están en Pruebas/PantallasPendientes.txt):")
            For Each x As String In nuevos.Take(60)
                m.AppendLine("   + " & x)
            Next
        End If
        If arreglados.Count > 0 Then
            m.AppendLine(arreglados.Count & " problemas ya no aparecen: bórrelos de Pruebas/PantallasPendientes.txt:")
            For Each x As String In arreglados.Take(60)
                m.AppendLine("   - " & x)
            Next
        End If
        Assert.IsTrue(nuevos.Count = 0 AndAlso arreglados.Count = 0, m.ToString())
    End Sub

    ' ------------------------------------------------------------------ recorrido

    Private Shared ReadOnly _candado As New Object()

    ''' <summary>Hace el recorrido una sola vez por corrida y lo comparte entre las pruebas.</summary>
    Private Shared Function Recorrido() As List(Of Revision)
        SyncLock _candado
            If _revisiones Is Nothing Then
                _revisiones = New List(Of Revision)()
                EnSta(Pasos())
                Informe.Escribir(_carpetaCapturas, _revisiones, _mensajes, _focoRobado)
            End If
        End SyncLock
        If _fallaRecorrido IsNot Nothing Then Assert.Fail("El recorrido de pantallas se cortó: " & _fallaRecorrido)
        Return _revisiones
    End Function

    <DllImport("user32.dll", SetLastError:=True, CharSet:=CharSet.Unicode)>
    Private Shared Function CreateDesktop(nombre As String, dispositivo As IntPtr, modo As IntPtr, opciones As Integer, acceso As UInteger, seguridad As IntPtr) As IntPtr
    End Function

    <DllImport("user32.dll", SetLastError:=True)>
    Private Shared Function SetThreadDesktop(escritorio As IntPtr) As Boolean
    End Function

    <DllImport("user32.dll", SetLastError:=True)>
    Private Shared Function CloseDesktop(escritorio As IntPtr) As Boolean
    End Function

    Private Const AccesoEscritorioCompleto As UInteger = &H1FFUI

    <DllImport("user32.dll", SetLastError:=True)>
    Private Shared Function SetThreadDpiAwarenessContext(contexto As IntPtr) As IntPtr
    End Function

    ''' <summary>
    ''' Las ventanas que se crean después en este hilo usan ese escalado. Con 1024×768 y 1366×768 se prueba
    ''' al 100 % (96 ppp, como una caja con ese monitor); con 1920×1080, con el escalado real de esta
    ''' pantalla (el programa es PerMonitorV2), que en una laptop Full HD suele ser 125 %.
    ''' </summary>
    Private Shared Sub Escalado(alCien As Boolean)
        Try
            ' DPI_AWARENESS_CONTEXT_UNAWARE = -1, DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = -4
            SetThreadDpiAwarenessContext(New IntPtr(If(alCien, -1, -4)))
        Catch ex As EntryPointNotFoundException
        End Try
    End Sub

    ''' <summary>
    ''' Corre la acción en un hilo STA que vive en un escritorio de Windows aparte: sus ventanas nunca
    ''' aparecen en la pantalla del usuario ni le quitan el foco a lo que está usando.
    ''' Si el escritorio aparte no se puede crear, no corre nada (no se arriesga a molestar).
    ''' </summary>
    Private Shared Sub EnSta(pasos As IEnumerable(Of Action))
        Dim escritorio As IntPtr = CreateDesktop("SistemaVentaPruebas_" & Guid.NewGuid().ToString("N"), IntPtr.Zero, IntPtr.Zero, 0, AccesoEscritorioCompleto, IntPtr.Zero)
        If escritorio = IntPtr.Zero Then
            _fallaRecorrido = "No se pudo crear el escritorio aparte para las pruebas (error " & Marshal.GetLastWin32Error() & ")."
            Return
        End If
        Dim limite As DateTime = DateTime.Now.AddMinutes(6)
        For Each paso As Action In pasos
            Dim falla As Exception = Nothing
            Dim accion As Action = paso
            Dim hilo As New Thread(Sub()
                                       Try
                                           If Not SetThreadDesktop(escritorio) Then
                                               Throw New InvalidOperationException("No se pudo pasar el hilo al escritorio aparte (error " & Marshal.GetLastWin32Error() & ").")
                                           End If
                                           accion()
                                       Catch ex As Exception
                                           falla = ex
                                       End Try
                                   End Sub)
            hilo.SetApartmentState(ApartmentState.STA)
            ' Si algo se queda esperando en el escritorio aparte (nadie lo ve para cerrarlo), la prueba
            ' no puede colgarse: a los 6 minutos en total falla diciendo el último paso.
            hilo.IsBackground = True
            hilo.Start()
            Dim resta As TimeSpan = limite - DateTime.Now
            If resta < TimeSpan.Zero OrElse Not hilo.Join(resta) Then
                _fallaRecorrido = "El recorrido no terminó en 6 minutos. Último paso: " & _ultimoPaso
                Return
            End If
            If falla IsNot Nothing Then
                _fallaRecorrido = falla.ToString()
                Exit For
            End If
        Next
        CloseDesktop(escritorio)
    End Sub

    ''' <summary>
    ''' Los pasos del recorrido. Cada tamaño corre en un hilo nuevo, como el programa real, que vive
    ''' entero en un solo escalado: Windows Forms guarda por hilo las letras ya medidas, y si 1024x768
    ''' (al 100 %) corre en el mismo hilo después de 1920x1080 (al 125 %) mide con letras de otro escalado
    ''' y anota textos cortados que en una caja no pasan (H-010).
    ''' </summary>
    Private Shared Function Pasos() As List(Of Action)
        IO.Directory.CreateDirectory(_carpetaCapturas)
        For Each viejo As String In IO.Directory.GetFiles(_carpetaCapturas, "*.png")
            IO.File.Delete(viejo)
        Next
        Dim lista As New List(Of Action)()
        For Each e As String In {"vacia", "demo"}
            Dim estado As String = e
            lista.Add(Sub() EnHilo(estado, Sub() RevisarLogin(estado)))
            For Each t As Size In Tamanos
                Dim tam As Size = t
                lista.Add(Sub() EnHilo(estado, Sub() RevisarMenu(estado, tam)))
            Next
        Next
        lista.Add(Sub() EnHilo("demo", AddressOf MedirTiempos))
        lista.Add(Sub() EnHilo("demo", AddressOf RevisarDialogos))
        Return lista
    End Function

    Private Shared Sub EnHilo(estado As String, accion As Action)
        Try
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException)
        Catch ex As InvalidOperationException
            ' Ya se fijó antes en este proceso; los errores igual llegan a ThreadException.
        End Try
        Dim alFallar As ThreadExceptionEventHandler = Sub(s, e) AnotarError("excepción: " & e.Exception.GetType().Name & ": " & e.Exception.Message)
        AddHandler Application.ThreadException, alFallar
        ' Lo mismo que hace el programa al arrancar (ApplicationEvents): números y moneda de Honduras.
        AppConfig.AplicarFormatoRegional()
        Ui.InterceptorMensaje = AddressOf InterceptarMensaje
        Ui.InterceptorModal = AddressOf InterceptarModal
        Try
            AppConfig.BdNombre = Base(estado)
            Fiscal.Recargar()
            Seguridad.UsuarioActual = "admin"
            Seguridad.TipoActual = "Administrador"
            accion()
        Finally
            Ui.InterceptorMensaje = Nothing
            Ui.InterceptorModal = Nothing
            RemoveHandler Application.ThreadException, alFallar
        End Try
    End Sub

    Private Shared Sub RevisarLogin(estado As String)
        Escalado(False)
        Using f As New Login()
            Dim r As Revision = Empezar("Login", estado, "")
            Dim reloj As Stopwatch = Stopwatch.StartNew()
            FueraDePantalla(f, Nothing)
            Dim largoLog As Long = LargoErrores()
            f.Show()
            Bombear()
            reloj.Stop()
            Terminar(r, f, f, reloj.ElapsedMilliseconds, largoLog)
            f.Hide()
        End Using
    End Sub

    Private Shared Sub RevisarMenu(estado As String, tam As Size)
        Dim nombreTam As String = tam.Width & "x" & tam.Height
        Escalado(tam.Width < 1600)
        Using v As New VentanaPrincipal()
            _actual = Empezar("VentanaPrincipal", estado, nombreTam)
            FueraDePantalla(v, tam)
            Dim largoInicio As Long = LargoErrores()
            v.Show()
            Bombear()
            ' El diseñador fija 1280×720 al mostrarse: el tamaño se vuelve a poner con la ventana ya abierta.
            v.Size = tam
            Bombear()
            If v.Size <> tam Then _actual.Errores.Add("la ventana quedó de " & v.Width & "x" & v.Height & " y no de " & nombreTam)
            ' En un monitor de menos de 1280 de ancho el programa empieza con el menú plegado (VentanaPrincipal_Load);
            ' aquí el escritorio aparte mide lo que la pantalla real, así que se hace lo mismo a mano.
            If tam.Width < 1280 Then
                v.GetType().GetMethod("PlegarMenu", BindingFlags.Instance Or BindingFlags.NonPublic).Invoke(v, New Object() {True})
                Bombear()
            End If
            For Each nombre As String In BotonesMenu
                Dim b As Button = BotonDelMenu(v, nombre)
                ' Mesas solo aparece con el restaurante encendido (en la base con datos).
                If nombre = "btnMesas" AndAlso Not Comandas.Activo() Then Continue For
                If b Is Nothing OrElse Not b.Visible Then
                    Dim falta As Revision = Empezar(nombre, estado, nombreTam)
                    falta.Errores.Add("el botón " & nombre & " no se ve en el menú del administrador")
                    Continue For
                End If
                Dim r As Revision = Empezar(Pantalla(nombre), estado, nombreTam)
                Dim largoLog As Long = LargoErrores()
                Dim reloj As Stopwatch = Stopwatch.StartNew()
                b.PerformClick()
                ' El tiempo es hasta que la pantalla cargó y se pintó (sin las pausas del recorrido).
                Application.DoEvents()
                reloj.Stop()
                Bombear()
                Dim contenido As Form = PantallaActual(v)
                If contenido Is Nothing Then
                    r.Errores.Add("al pulsar " & nombre & " no se abrió ninguna pantalla")
                    Continue For
                End If
                Terminar(r, v, contenido, reloj.ElapsedMilliseconds, largoLog)
            Next
        End Using
    End Sub

    ''' <summary>Tiempos de apertura de cada pantalla en 1366x768 con datos: la primera vez y cinco más.</summary>
    Public Shared ReadOnly Tiempos As New Dictionary(Of String, List(Of Long))()
    ''' <summary>Uso del procesador (todo el equipo) mientras se midió: con otros programas ocupándolo, los tiempos suben.</summary>
    Public Shared CargaEquipo As String = ""

    Private Shared Function UsoProcesador() As Integer
        Try
            Using contador As New PerformanceCounter("Processor", "% Processor Time", "_Total")
                contador.NextValue()
                Thread.Sleep(500)
                Return CInt(contador.NextValue())
            End Using
        Catch ex As Exception
            Return -1
        End Try
    End Function
    Private Const Rondas As Integer = 6

    ''' <summary>
    ''' Abre cada pantalla del menú seis veces seguidas (cada clic crea la pantalla de nuevo, como en el
    ''' programa). La primera incluye compilar su código (JIT); la mediana de las otras cinco es lo que
    ''' espera el cajero en el día y casi no cambia con lo ocupado que esté el equipo.
    ''' </summary>
    Private Shared Sub MedirTiempos()
        Dim tam As New Size(1366, 768)
        Dim antes As Integer = UsoProcesador()
        Escalado(True)
        Using v As New VentanaPrincipal()
            _actual = Empezar("Tiempos", "demo", "1366x768")
            FueraDePantalla(v, tam)
            v.Show()
            Bombear()
            v.Size = tam
            Bombear()
            For ronda As Integer = 1 To Rondas
                For Each nombre As String In BotonesMenu
                    If nombre = "btnMesas" AndAlso Not Comandas.Activo() Then Continue For
                    Dim b As Button = BotonDelMenu(v, nombre)
                    If b Is Nothing OrElse Not b.Visible Then Continue For
                    Dim reloj As Stopwatch = Stopwatch.StartNew()
                    b.PerformClick()
                    Application.DoEvents()
                    reloj.Stop()
                    Bombear()
                    Dim lista As List(Of Long) = Nothing
                    If Not Tiempos.TryGetValue(Pantalla(nombre), lista) Then
                        lista = New List(Of Long)()
                        Tiempos(Pantalla(nombre)) = lista
                    End If
                    lista.Add(reloj.ElapsedMilliseconds)
                Next
            Next
        End Using
        _revisiones.Remove(_actual)
        Dim despues As Integer = UsoProcesador()
        If antes >= 0 Then CargaEquipo = antes & " % antes y " & despues & " % después"
    End Sub

    ''' <summary>La mediana de las aperturas después de la primera.</summary>
    Public Shared Function Mediana(medidas As List(Of Long)) As Long
        Dim resto As List(Of Long) = medidas.Skip(1).OrderBy(Function(x) x).ToList()
        If resto.Count = 0 Then Return medidas(0)
        Return resto(resto.Count \ 2)
    End Function

    ''' <summary>Nombre legible de la pantalla que abre cada botón.</summary>
    Private Shared Function Pantalla(boton As String) As String
        Select Case boton
            Case "btnInicio" : Return "Inicio"
            Case "btnVentas" : Return "Ventas"
            Case "btnMesas" : Return "Mesas"
            Case "btnCaja" : Return "Caja"
            Case "btnProductos" : Return "Productos"
            Case "btnLista" : Return "Inventario"
            Case "btnCompras" : Return "Compras"
            Case "btnClientes" : Return "Clientes"
            Case "btnCategorias" : Return "Categorias"
            Case "btnLector" : Return "LectorCelular"
            Case "btnReportes" : Return "Historial"
            Case "btnUsuarios" : Return "Usuarios"
            Case "btnFiscal" : Return "Facturacion"
            Case "btnCopias" : Return "Copias"
            Case "btnConfig" : Return "Configuracion"
        End Select
        Return boton
    End Function

    ''' <summary>Un botón del menú: los del diseñador son propiedades (WithEvents); los armados por código, campos privados sin nombre.</summary>
    Private Shared Function BotonDelMenu(v As Form, nombre As String) As Button
        Dim banderas As BindingFlags = BindingFlags.Instance Or BindingFlags.NonPublic Or BindingFlags.Public
        Dim p As PropertyInfo = v.GetType().GetProperty(nombre, banderas)
        If p IsNot Nothing Then Return TryCast(p.GetValue(v), Button)
        Dim c As FieldInfo = v.GetType().GetField(nombre, banderas)
        If c IsNot Nothing Then Return TryCast(c.GetValue(v), Button)
        Return Nothing
    End Function

    Private Shared Function PantallaActual(v As Form) As Form
        Dim contenedor As Control = v.Controls.Find("PanelContenedor", True).FirstOrDefault()
        If contenedor Is Nothing Then Return Nothing
        Return contenedor.Controls.OfType(Of Form)().FirstOrDefault()
    End Function

    ''' <summary>Los diálogos que no se abren desde el menú, cada uno por su función de entrada.</summary>
    Private Shared Sub RevisarDialogos()
        Escalado(False)
        AppConfig.BdNombre = Base("demo")
        Fiscal.Recargar()
        Dim lista As New List(Of KeyValuePair(Of String, Action)) From {
            Par("Confirmar", Sub() Ui.Confirmar(Nothing, "Eliminar producto", "Se va a eliminar el producto Logitech M185. Esta acción no se puede deshacer.", "Eliminar producto", True)),
            Par("PedirMonto", Sub()
                                  Dim concepto As String = ""
                                  Ui.PedirMonto(Nothing, "Entrada de efectivo", "Monto que entra a la caja", concepto, True)
                              End Sub),
            Par("PedirAutorizacion", Sub()
                                         ' Al administrador no se le pide: se prueba como cajero.
                                         Dim cancelado As Boolean
                                         Seguridad.UsuarioActual = "cajero"
                                         Seguridad.TipoActual = "Cajero"
                                         Try
                                             Ui.PedirAutorizacion(Nothing, Seguridad.AccionSalidaEfectivo, "Salida de L 200.00 para pagar el agua.", cancelado)
                                         Finally
                                             Seguridad.UsuarioActual = "admin"
                                             Seguridad.TipoActual = "Administrador"
                                         End Try
                                     End Sub),
            Par("ElegirFila", Sub() Ui.ElegirFila(Nothing, "Elegir cliente", "Elija el cliente de la venta.", BD.Consultar("SELECT codigo AS 'Código', nombre AS 'Nombre' FROM clientes"))),
            Par("PedirClaveNueva", Sub() Ui.PedirClaveNueva(Nothing, "admin", ClaveAdmin)),
            Par("PedirPrimerAdministrador", Sub()
                                                Dim n As String = "", k As String = "", ejemplos As Boolean
                                                Ui.PedirPrimerAdministrador(Nothing, n, k, ejemplos)
                                            End Sub),
            Par("RestablecerClave", Sub() Ui.RestablecerClave(Nothing, "admin")),
            Par("PedirSecreto", Sub() Ui.PedirSecreto(Nothing, "PIN del supervisor", "Escriba su PIN.", 8)),
            Par("PedirLote", Sub()
                                 Dim lote As String = "", vence As Date? = Nothing
                                 Ui.PedirLote(Nothing, "SSD Kingston NV2 1 TB", lote, vence)
                             End Sub),
            Par("PedirSeries", Sub() Ui.PedirSeries(Nothing, "Laptop HP Pavilion 15", 2)),
            Par("PedirTexto", Sub() Ui.PedirTexto(Nothing, "Motivo", "Escriba el motivo de la anulación.", 120)),
            Par("ContarEfectivo", Sub() Ui.ContarEfectivo(Nothing, "Cuente el efectivo del cajón.", 500D)),
            Par("PedirPagos", Sub() Ui.PedirPagos(Nothing, 1500D)),
            Par("EditarPermisos", Sub() Ui.EditarPermisos(Nothing)),
            Par("AcercaDe", Sub() AcercaDe.Mostrar(Nothing)),
            Par("Apartados", Sub() DialogoApartados.Mostrar(Nothing)),
            Par("Credito", Sub() DialogoCredito.Mostrar(Nothing, "CL002", "Cliente de Ejemplo Uno")),
            Par("CuentasPorPagar", Sub() DialogoCuentasPorPagar.Mostrar(Nothing)),
            Par("ListasPrecio", Sub() DialogoListasPrecio.Mostrar(Nothing, "CL002", "Cliente de Ejemplo Uno")),
            Par("OpcionesProducto", Sub() DialogoOpcionesProducto.Editar(Nothing, "LP001", "Laptop HP Pavilion 15")),
            Par("SelectorProducto", Sub() SelectorProducto.Elegir(Nothing)),
            Par("VistaPreviaTicket", Sub() ImpresorTicket.VistaPrevia(Nothing, ImpresorTicket.ComponerPrueba())),
            Par("ConexionMySql", Sub()
                                     Using c As New Configuracion()
                                         c.SoloConexion = True
                                         Ui.MostrarModal(c)
                                     End Using
                                 End Sub),
            Par("Bascula", Sub() Privado(New Configuracion(), "ConfigurarBascula")),
            Par("AgregarCai", Sub() Privado(New PantallaFiscal(), "PedirCai", "000", "001")),
            Par("CocinaYBar", Sub() Privado(New PantallaMesas(), "ConfigurarEstaciones", Nothing, EventArgs.Empty))
        }
        For Each d In lista
            Dim antes As Integer = _revisiones.Count
            _actual = Empezar("Dialogo " & d.Key, "demo", "")
            Dim largoLog As Long = LargoErrores()
            Try
                d.Value.Invoke()
            Catch ex As TargetInvocationException
                _actual.Errores.Add("excepción: " & ex.InnerException.GetType().Name & ": " & ex.InnerException.Message)
            Catch ex As Exception
                _actual.Errores.Add("excepción: " & ex.GetType().Name & ": " & ex.Message)
            End Try
            Dim nuevoLog As String = ErroresDesde(largoLog)
            If nuevoLog <> "" Then _actual.Errores.Add("error guardado en errores.log: " & nuevoLog)
            ' Si el diálogo se abrió, el interceptor ya dejó su propia revisión y esta sobra.
            Dim abiertas As Integer = _revisiones.Count - antes - 1
            If abiertas = 0 AndAlso _actual.Errores.Count = 0 Then
                _actual.Errores.Add("no se abrió ninguna ventana")
            ElseIf abiertas > 0 AndAlso _actual.Errores.Count = 0 Then
                _revisiones.Remove(_actual)
            End If
        Next
    End Sub

    Private Shared Function Par(nombre As String, accion As Action) As KeyValuePair(Of String, Action)
        Return New KeyValuePair(Of String, Action)(nombre, accion)
    End Function

    ''' <summary>Llama a un método privado de una pantalla (los diálogos que se abren desde un botón de adentro).</summary>
    Private Shared Sub Privado(dueno As Form, metodo As String, ParamArray argumentos() As Object)
        Try
            Dim m As MethodInfo = dueno.GetType().GetMethod(metodo, BindingFlags.Instance Or BindingFlags.NonPublic Or BindingFlags.Public)
            If m Is Nothing Then Throw New MissingMethodException(dueno.GetType().Name, metodo)
            m.Invoke(dueno, argumentos)
        Finally
            dueno.Dispose()
        End Try
    End Sub

    ' ------------------------------------------------------------------ interceptores

    Private Shared Function InterceptarMensaje(texto As String, titulo As String, botones As MessageBoxButtons) As DialogResult
        Dim donde As String = If(_actual Is Nothing, "", _actual.Pantalla & " [" & _actual.Estado & " " & _actual.Tamano & "]")
        _mensajes.Add(donde & ": «" & titulo & "» " & texto.Replace(vbCrLf, " / ").Replace(vbLf, " / "))
        Select Case botones
            Case MessageBoxButtons.YesNo : Return DialogResult.No
            Case MessageBoxButtons.OKCancel, MessageBoxButtons.YesNoCancel, MessageBoxButtons.RetryCancel : Return DialogResult.Cancel
            Case MessageBoxButtons.AbortRetryIgnore : Return DialogResult.Abort
        End Select
        Return DialogResult.OK
    End Function

    Private Shared Function InterceptarModal(o As Object) As DialogResult
        Dim f As Form = TryCast(o, Form)
        If f Is Nothing Then
            _mensajes.Add(If(_actual Is Nothing, "", _actual.Pantalla) & ": diálogo de Windows " & o.GetType().Name & " (no se revisa)")
            Return DialogResult.Cancel
        End If
        Dim padre As Revision = _actual
        Dim nombre As String = If(padre Is Nothing, "", padre.Pantalla & " > ") & If(f.Text = "", f.GetType().Name, RevisorPantallas.SinNumeros(f.Text))
        Dim r As Revision = Empezar(nombre, If(padre Is Nothing, "", padre.Estado), "")
        Dim largoLog As Long = LargoErrores()
        Dim reloj As Stopwatch = Stopwatch.StartNew()
        FueraDePantalla(f, Nothing)
        f.Show()
        Bombear()
        reloj.Stop()
        Terminar(r, f, f, reloj.ElapsedMilliseconds, largoLog)
        f.Hide()
        _actual = padre
        Return DialogResult.Cancel
    End Function

    ' ------------------------------------------------------------------ ayudas

    Private Shared Function Empezar(pantalla As String, estado As String, tamano As String) As Revision
        Dim r As New Revision() With {.Pantalla = pantalla, .Estado = estado, .Tamano = tamano}
        _revisiones.Add(r)
        _actual = r
        Paso("abre")
        Return r
    End Function

    ''' <summary>Revisa, captura y anota lo que quedó en errores.log desde que se abrió.</summary>
    Private Shared Sub Terminar(r As Revision, ventana As Form, contenido As Control, ms As Long, largoLog As Long)
        r.Milisegundos = ms
        Paso("revisa")
        Try
            r.Problemas = RevisorPantallas.Revisar(contenido)
        Catch ex As Exception
            r.Errores.Add("el revisor falló: " & ex.Message)
        End Try
        Dim nuevo As String = ErroresDesde(largoLog)
        If nuevo <> "" Then r.Errores.Add("error guardado en errores.log: " & nuevo)
        Paso("captura")
        r.Captura = Capturar(ventana, r)
        Paso("capturada")
    End Sub

    Private Shared Sub AnotarError(texto As String)
        If _actual IsNot Nothing Then _actual.Errores.Add(texto)
    End Sub

    Private Shared Sub FueraDePantalla(f As Form, tam As Size?)
        f.StartPosition = FormStartPosition.Manual
        f.WindowState = FormWindowState.Normal
        f.ShowInTaskbar = False
        f.Location = New Point(-20000, -20000)
        If tam.HasValue Then f.Size = tam.Value
    End Sub

    <DllImport("user32.dll")>
    Private Shared Function GetForegroundWindow() As IntPtr
    End Function

    <DllImport("user32.dll")>
    Private Shared Function GetWindowThreadProcessId(ventana As IntPtr, ByRef proceso As Integer) As Integer
    End Function

    ''' <summary>Deja que la pantalla termine de cargar y de dibujarse, y revisa que no haya tomado el foco.</summary>
    Private Shared Sub Bombear()
        Paso("bombea")
        For i As Integer = 1 To 8
            Application.DoEvents()
            Thread.Sleep(10)
        Next
        Dim proceso As Integer
        GetWindowThreadProcessId(GetForegroundWindow(), proceso)
        If proceso = Process.GetCurrentProcess().Id AndAlso _actual IsNot Nothing Then _focoRobado.Add(_actual.Pantalla)
    End Sub

    Private Shared Function ArchivoErrores() As String
        Return IO.Path.Combine(AppConfig.Carpeta, "errores.log")
    End Function

    Private Shared Function LargoErrores() As Long
        Dim a As String = ArchivoErrores()
        Return If(IO.File.Exists(a), New IO.FileInfo(a).Length, 0L)
    End Function

    ''' <summary>La primera línea de lo que se agregó a errores.log desde la posición dada.</summary>
    Private Shared Function ErroresDesde(largo As Long) As String
        Dim a As String = ArchivoErrores()
        If Not IO.File.Exists(a) OrElse New IO.FileInfo(a).Length <= largo Then Return ""
        Using s As New IO.FileStream(a, IO.FileMode.Open, IO.FileAccess.Read, IO.FileShare.ReadWrite)
            s.Seek(largo, IO.SeekOrigin.Begin)
            Using lector As New IO.StreamReader(s, Encoding.UTF8)
                Dim texto As String = lector.ReadToEnd().Trim()
                Dim primera As String = texto.Split({vbCrLf, vbLf}, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()
                Return If(primera, "")
            End Using
        End Using
    End Function

    Private Shared Function Capturar(f As Form, r As Revision) As String
        If f.Width <= 0 OrElse f.Height <= 0 Then Return ""
        Dim nombre As String = (r.Estado & "-" & r.Pantalla & If(r.Tamano = "", "", "-" & r.Tamano)).ToLowerInvariant()
        For Each c As Char In IO.Path.GetInvalidFileNameChars().Concat({" "c, ">"c})
            nombre = nombre.Replace(c, "-"c)
        Next
        While nombre.Contains("--")
            nombre = nombre.Replace("--", "-")
        End While
        Dim archivo As String = IO.Path.Combine(_carpetaCapturas, nombre.Trim("-"c) & ".png")
        Try
            Using bmp As New Bitmap(f.Width, f.Height)
                f.DrawToBitmap(bmp, New Rectangle(0, 0, f.Width, f.Height))
                bmp.Save(archivo, ImageFormat.Png)
            End Using
            Return IO.Path.GetFileName(archivo)
        Catch ex As Exception
            r.Errores.Add("no se pudo capturar: " & ex.Message)
            Return ""
        End Try
    End Function

End Class
