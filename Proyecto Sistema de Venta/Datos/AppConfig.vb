Imports System.IO
Imports System.Text
Imports System.Globalization
Imports System.Security.Cryptography

''' <summary>
''' Configuración local del sistema. Se guarda en
''' %AppData%\SistemaVentaPcPlanet\config.ini (una línea "clave=valor" por dato).
''' </summary>
Public NotInheritable Class AppConfig

    Private Shared ReadOnly _valores As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
    Private Shared _cargado As Boolean = False

    Private Sub New()
    End Sub

    ''' <summary>
    ''' Carpeta de config.ini. La variable de entorno SISTEMAVENTA_CONFIG la cambia (las pruebas la
    ''' usan para no leer ni escribir nunca la configuración real de la computadora).
    ''' </summary>
    Public Shared ReadOnly Property Carpeta As String
        Get
            Dim otra As String = Environment.GetEnvironmentVariable("SISTEMAVENTA_CONFIG")
            Dim c As String = If(String.IsNullOrWhiteSpace(otra),
                                 Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SistemaVentaPcPlanet"),
                                 otra.Trim())
            If Not Directory.Exists(c) Then Directory.CreateDirectory(c)
            Return c
        End Get
    End Property

    Public Shared ReadOnly Property Archivo As String
        Get
            Return Path.Combine(Carpeta, "config.ini")
        End Get
    End Property

    Private Shared Sub Cargar()
        If _cargado Then Return
        _cargado = True
        _valores.Clear()
        If Not File.Exists(Archivo) Then Return
        For Each linea As String In File.ReadAllLines(Archivo, Encoding.UTF8)
            Dim i As Integer = linea.IndexOf("="c)
            If i <= 0 OrElse linea.StartsWith("#") Then Continue For
            _valores(linea.Substring(0, i).Trim()) = linea.Substring(i + 1)
        Next
    End Sub

    Public Shared Sub Guardar()
        Cargar()
        Dim sb As New StringBuilder()
        sb.AppendLine("# Configuración del Sistema de Venta (no editar mientras el programa está abierto)")
        For Each par In _valores
            sb.AppendLine(par.Key & "=" & par.Value)
        Next
        EscribirSeguro(Archivo, sb.ToString())
    End Sub

    ''' <summary>
    ''' Escribe el archivo completo sin dejarlo nunca a medias: primero en un temporal y después lo
    ''' reemplaza de una vez (si se va la luz a mitad, queda el config.ini anterior entero).
    ''' </summary>
    Friend Shared Sub EscribirSeguro(destino As String, contenido As String)
        Dim temporal As String = destino & ".tmp"
        File.WriteAllText(temporal, contenido, New UTF8Encoding(True))
        If File.Exists(destino) Then
            File.Replace(temporal, destino, Nothing, True)
        Else
            File.Move(temporal, destino)
        End If
    End Sub

    ''' <summary>
    ''' Guarda un solo dato en el archivo sin tocar los demás: así no se guardan por accidente
    ''' cambios que el usuario escribió en Configuración pero todavía no confirmó.
    ''' </summary>
    Private Shared Sub GuardarSolo(clave As String, valor As String)
        Dim lineas As New List(Of String)()
        If File.Exists(Archivo) Then lineas.AddRange(File.ReadAllLines(Archivo, Encoding.UTF8))
        lineas.RemoveAll(Function(l) l.StartsWith(clave & "=", StringComparison.OrdinalIgnoreCase))
        lineas.Add(clave & "=" & valor)
        EscribirSeguro(Archivo, String.Join(Environment.NewLine, lineas) & Environment.NewLine)
    End Sub

    Private Shared Function Leer(clave As String, defecto As String) As String
        Cargar()
        Dim v As String = Nothing
        If _valores.TryGetValue(clave, v) Then Return v
        Return defecto
    End Function

    Private Shared Sub Escribir(clave As String, valor As String)
        Cargar()
        If valor Is Nothing Then valor = ""
        _valores(clave) = valor.Replace(vbCr, " ").Replace(vbLf, " ")
    End Sub

    Private Shared Function LeerEntero(clave As String, defecto As Integer) As Integer
        Dim n As Integer
        If Integer.TryParse(Leer(clave, ""), n) Then Return n
        Return defecto
    End Function

    Private Shared Function LeerDecimal(clave As String, defecto As Decimal) As Decimal
        Dim n As Decimal
        If Decimal.TryParse(Leer(clave, ""), NumberStyles.Number, CultureInfo.InvariantCulture, n) Then Return n
        Return defecto
    End Function

    Private Shared Function LeerBool(clave As String, defecto As Boolean) As Boolean
        Dim v As String = Leer(clave, "")
        If v = "1" Then Return True
        If v = "0" Then Return False
        Return defecto
    End Function

    ' ------------------------------------------------------------------ MySQL
    Public Shared Property BdServidor As String
        Get
            Return Leer("bd.servidor", "localhost")
        End Get
        Set(value As String)
            Escribir("bd.servidor", value)
        End Set
    End Property

    Public Shared Property BdPuerto As Integer
        Get
            Return LeerEntero("bd.puerto", 3306)
        End Get
        Set(value As Integer)
            Escribir("bd.puerto", value.ToString())
        End Set
    End Property

    Public Shared Property BdUsuario As String
        Get
            Return Leer("bd.usuario", "root")
        End Get
        Set(value As String)
            Escribir("bd.usuario", value)
        End Set
    End Property

    ''' <summary>La clave de MySQL se guarda cifrada para el usuario de Windows actual.</summary>
    Public Shared Property BdClave As String
        Get
            Dim cifrada As String = Leer("bd.clave", "")
            If cifrada = "" Then Return ""
            Try
                Dim datos() As Byte = ProtectedData.Unprotect(Convert.FromBase64String(cifrada), Nothing, DataProtectionScope.CurrentUser)
                Return Encoding.UTF8.GetString(datos)
            Catch ex As Exception
                Return ""
            End Try
        End Get
        Set(value As String)
            If String.IsNullOrEmpty(value) Then
                Escribir("bd.clave", "")
            Else
                Dim datos() As Byte = ProtectedData.Protect(Encoding.UTF8.GetBytes(value), Nothing, DataProtectionScope.CurrentUser)
                Escribir("bd.clave", Convert.ToBase64String(datos))
            End If
        End Set
    End Property

    Public Shared Property BdNombre As String
        Get
            Return Leer("bd.nombre", "sistema_venta")
        End Get
        Set(value As String)
            Escribir("bd.nombre", value)
        End Set
    End Property

    ''' <summary>
    ''' Cifrado (TLS) de la conexión con MySQL: "preferido" (por omisión: se cifra si el servidor
    ''' lo permite), "requerido" (no conecta sin cifrado; recomendado con varias cajas en red)
    ''' o "ninguno".
    ''' </summary>
    Public Shared ReadOnly Property BdCifrado As String
        Get
            Dim v As String = Leer("bd.cifrado", "preferido").Trim().ToLowerInvariant()
            If v <> "requerido" AndAlso v <> "ninguno" Then v = "preferido"
            Return v
        End Get
    End Property

    ' ---------------------------------------------------------------- Facturación
    ''' <summary>Establecimiento de esta caja para la numeración fiscal (3 dígitos, por ejemplo 000).</summary>
    Public Shared Property FiscalEstablecimiento As String
        Get
            Return TresDigitos(Leer("fiscal.establecimiento", "000"), "000")
        End Get
        Set(value As String)
            Escribir("fiscal.establecimiento", TresDigitos(value, "000"))
        End Set
    End Property

    ''' <summary>Punto de emisión de esta caja (3 dígitos, por ejemplo 001). Cada caja que factura tiene el suyo.</summary>
    Public Shared Property FiscalPuntoEmision As String
        Get
            Return TresDigitos(Leer("fiscal.punto_emision", "001"), "001")
        End Get
        Set(value As String)
            Escribir("fiscal.punto_emision", TresDigitos(value, "001"))
        End Set
    End Property

    Private Shared Function TresDigitos(valor As String, defecto As String) As String
        Dim v As String = If(valor, "").Trim()
        If v.Length = 3 AndAlso v.All(Function(ch) Char.IsDigit(ch)) Then Return v
        Return defecto
    End Function

    ' ---------------------------------------------------------------- Negocio
    Public Shared Property NegocioNombre As String
        Get
            Return Leer("negocio.nombre", "PcPlanet")
        End Get
        Set(value As String)
            Escribir("negocio.nombre", value)
        End Set
    End Property

    Public Shared Property NegocioDireccion As String
        Get
            Return Leer("negocio.direccion", "")
        End Get
        Set(value As String)
            Escribir("negocio.direccion", value)
        End Set
    End Property

    Public Shared Property NegocioTelefono As String
        Get
            Return Leer("negocio.telefono", "")
        End Get
        Set(value As String)
            Escribir("negocio.telefono", value)
        End Set
    End Property

    Public Shared Property NegocioRuc As String
        Get
            Return Leer("negocio.ruc", "")
        End Get
        Set(value As String)
            Escribir("negocio.ruc", value)
        End Set
    End Property

    ''' <summary>
    ''' Formato de números, fechas y moneda (una cultura de .NET, por omisión "es-HN":
    ''' L 1,234.50). Así el ticket y los reportes salen igual en cualquier Windows.
    ''' </summary>
    Public Shared Property FormatoRegional As String
        Get
            Return Leer("negocio.formato", "es-HN")
        End Get
        Set(value As String)
            Escribir("negocio.formato", value)
        End Set
    End Property

    ''' <summary>Aplica FormatoRegional a todo el programa (si no existe, se queda el de Windows).</summary>
    Public Shared Sub AplicarFormatoRegional()
        Dim cultura As CultureInfo
        Try
            cultura = CultureInfo.GetCultureInfo(FormatoRegional)
        Catch ex As CultureNotFoundException
            Return
        End Try
        CultureInfo.DefaultThreadCurrentCulture = cultura
        Threading.Thread.CurrentThread.CurrentCulture = cultura
    End Sub

    Public Shared Property TicketMensaje As String
        Get
            Return Leer("ticket.mensaje", "¡Gracias por su compra!")
        End Get
        Set(value As String)
            Escribir("ticket.mensaje", value)
        End Set
    End Property

    Public Shared Property Moneda As String
        Get
            Return Leer("negocio.moneda", NumberFormatInfo.CurrentInfo.CurrencySymbol)
        End Get
        Set(value As String)
            Escribir("negocio.moneda", value)
        End Set
    End Property

    ''' <summary>Porcentaje de impuesto que se suma a la venta (0 = sin impuesto).</summary>
    Public Shared Property ImpuestoPorc As Decimal
        Get
            Return LeerDecimal("venta.impuesto", 0D)
        End Get
        Set(value As Decimal)
            Escribir("venta.impuesto", value.ToString(CultureInfo.InvariantCulture))
        End Set
    End Property

    ''' <summary>Porcentaje del descuento opcional de la pantalla de ventas.</summary>
    Public Shared Property DescuentoPorc As Decimal
        Get
            Return LeerDecimal("venta.descuento", 15D)
        End Get
        Set(value As Decimal)
            Escribir("venta.descuento", value.ToString(CultureInfo.InvariantCulture))
        End Set
    End Property

    ' -------------------------------------------------------------- Actualizaciones
    ''' <summary>Si al abrir el programa se pregunta a GitHub si hay una versión nueva (actualizaciones.buscar=0 lo apaga).</summary>
    Public Shared Property BuscarActualizaciones As Boolean
        Get
            Return Leer("actualizaciones.buscar", "1") <> "0"
        End Get
        Set(value As Boolean)
            Escribir("actualizaciones.buscar", If(value, "1", "0"))
        End Set
    End Property

    ' -------------------------------------------------------------- Impresora
    Public Shared Property ImpresoraNombre As String
        Get
            Return Leer("impresora.nombre", "")
        End Get
        Set(value As String)
            Escribir("impresora.nombre", value)
        End Set
    End Property

    ''' <summary>
    ''' Impresora de una estación del restaurante ("Cocina", "Bar") en esta computadora.
    ''' "" = la misma impresora de tickets.
    ''' </summary>
    Public Shared Function ImpresoraDe(estacion As String) As String
        Return Leer("impresora." & estacion.ToLowerInvariant(), "")
    End Function

    Public Shared Sub PonerImpresoraDe(estacion As String, nombre As String)
        Escribir("impresora." & estacion.ToLowerInvariant(), If(nombre, ""))
    End Sub

    ''' <summary>"ESCPOS" = envío directo a impresora térmica. "WINDOWS" = usa el controlador de Windows.</summary>
    Public Shared Property ImpresoraModo As String
        Get
            Return Leer("impresora.modo", "ESCPOS")
        End Get
        Set(value As String)
            Escribir("impresora.modo", value)
        End Set
    End Property

    ''' <summary>Ancho del papel en milímetros (80 o 58).</summary>
    Public Shared Property PapelMm As Integer
        Get
            Dim n As Integer = LeerEntero("impresora.papel", 80)
            If n <> 58 Then n = 80
            Return n
        End Get
        Set(value As Integer)
            Escribir("impresora.papel", value.ToString())
        End Set
    End Property

    ''' <summary>Caracteres por línea según el ancho del papel.</summary>
    Public Shared ReadOnly Property Columnas As Integer
        Get
            If PapelMm = 58 Then Return 32
            Return 48
        End Get
    End Property

    Public Shared Property CortarPapel As Boolean
        Get
            Return LeerBool("impresora.cortar", True)
        End Get
        Set(value As Boolean)
            Escribir("impresora.cortar", If(value, "1", "0"))
        End Set
    End Property

    Public Shared Property AbrirCajon As Boolean
        Get
            Return LeerBool("impresora.cajon", False)
        End Get
        Set(value As Boolean)
            Escribir("impresora.cajon", If(value, "1", "0"))
        End Set
    End Property

    ' ------------------------------------------------------ Lector con celular
    Public Shared Property EscanerPuerto As Integer
        Get
            Return LeerEntero("escaner.puerto", 8443)
        End Get
        Set(value As Integer)
            Escribir("escaner.puerto", value.ToString())
        End Set
    End Property

    ''' <summary>Clave que va en el enlace del celular para que nadie más en la red envíe códigos.</summary>
    Public Shared ReadOnly Property EscanerToken As String
        Get
            Dim t As String = Leer("escaner.token", "")
            If t.Length < 8 Then
                Dim b(8) As Byte
                Using rng As RandomNumberGenerator = RandomNumberGenerator.Create()
                    rng.GetBytes(b)
                End Using
                t = BitConverter.ToString(b).Replace("-", "").ToLowerInvariant()
                Escribir("escaner.token", t)
                GuardarSolo("escaner.token", t)
            End If
            Return t
        End Get
    End Property

    ' ------------------------------------------------------ Copias de seguridad
    ''' <summary>
    ''' Carpeta de las copias automáticas. Conviene que sea otro disco, una memoria USB o una
    ''' carpeta que se sincronice con la nube, para no perderlas si falla esta computadora.
    ''' </summary>
    Public Shared Property RespaldoCarpeta As String
        Get
            Dim c As String = Leer("respaldo.carpeta", "")
            If c.Trim() = "" Then c = Path.Combine(Carpeta, "respaldos")
            Return c
        End Get
        Set(value As String)
            Escribir("respaldo.carpeta", If(value, "").Trim())
        End Set
    End Property

    ''' <summary>
    ''' Segunda carpeta (opcional) donde se repite cada copia: una memoria USB, otro disco o una
    ''' carpeta de la nube. Vacía = sin segunda copia.
    ''' </summary>
    Public Shared Property RespaldoCarpeta2 As String
        Get
            Return Leer("respaldo.carpeta2", "").Trim()
        End Get
        Set(value As String)
            Escribir("respaldo.carpeta2", If(value, "").Trim())
        End Set
    End Property

    ''' <summary>Copias que se conservan; las más viejas se borran.</summary>
    Public Shared Property RespaldoConservar As Integer
        Get
            Dim n As Integer = LeerEntero("respaldo.conservar", 30)
            Return If(n < 1, 30, n)
        End Get
        Set(value As Integer)
            Escribir("respaldo.conservar", value.ToString())
        End Set
    End Property

End Class
