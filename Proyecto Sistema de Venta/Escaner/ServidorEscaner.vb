Imports System.IO
Imports System.Net
Imports System.Net.NetworkInformation
Imports System.Net.Security
Imports System.Net.Sockets
Imports System.Reflection
Imports System.Security.Authentication
Imports System.Security.Cryptography
Imports System.Security.Cryptography.X509Certificates
Imports System.Text
Imports System.Threading

''' <summary>
''' Servidor web pequeño (HTTPS) que corre dentro del programa para usar el celular
''' como lector de códigos de barras. El celular abre la página, usa su cámara y
''' manda cada código leído a esta computadora por la red WiFi local.
''' Se usa HTTPS porque los navegadores solo permiten la cámara en páginas seguras;
''' el certificado se genera solo, por eso el celular muestra un aviso la primera vez.
''' </summary>
Public NotInheritable Class ServidorEscaner

    Private Class Peticion
        Public Metodo As String = ""
        Public Ruta As String = ""
        Public Consulta As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
        Public Cuerpo() As Byte = New Byte() {}
    End Class

    Private Class Respuesta
        Public Estado As String = "200 OK"
        Public Tipo As String = "application/json; charset=utf-8"
        Public Cuerpo() As Byte = New Byte() {}
    End Class

    Private Const MaximoCuerpo As Integer = 4 * 1024 * 1024

    Private Shared _escucha As TcpListener
    Private Shared _certificado As X509Certificate2
    Private Shared _activo As Boolean = False
    Private Shared _ultimoCodigo As String = ""
    Private Shared _ultimaVista As DateTime = DateTime.MinValue
    Private Shared ReadOnly _candado As New Object()

    ''' <summary>Avisa de cada lectura o error (llega desde otro hilo: use BeginInvoke en la pantalla).</summary>
    Public Shared Event Suceso(mensaje As String)

    Private Sub New()
    End Sub

    Public Shared ReadOnly Property Activo As Boolean
        Get
            Return _activo
        End Get
    End Property

    ' ------------------------------------------------------------------
    ' Arranque y parada
    ' ------------------------------------------------------------------

    Public Shared Sub Iniciar()
        If _activo Then Return
        _certificado = ObtenerCertificado()
        _escucha = New TcpListener(IPAddress.Any, AppConfig.EscanerPuerto)
        _escucha.Start()
        _activo = True
        Dim hilo As New Thread(AddressOf Aceptar)
        hilo.IsBackground = True
        hilo.Name = "Lector celular"
        hilo.Start()
    End Sub

    Public Shared Sub Detener()
        If Not _activo Then Return
        _activo = False
        Try
            _escucha.Stop()
        Catch ex As Exception
        End Try
    End Sub

    ''' <summary>Direcciones IPv4 de esta computadora en la red local (primero la que tiene salida a internet).</summary>
    Public Shared Function DireccionesLocales() As List(Of String)
        Dim conPuerta As New List(Of String)()
        Dim sinPuerta As New List(Of String)()
        For Each ni As NetworkInterface In NetworkInterface.GetAllNetworkInterfaces()
            If ni.OperationalStatus <> OperationalStatus.Up Then Continue For
            If ni.NetworkInterfaceType = NetworkInterfaceType.Loopback OrElse ni.NetworkInterfaceType = NetworkInterfaceType.Tunnel Then Continue For
            Dim props As IPInterfaceProperties = ni.GetIPProperties()
            Dim tienePuerta As Boolean = False
            For Each gw As GatewayIPAddressInformation In props.GatewayAddresses
                If gw.Address.AddressFamily = AddressFamily.InterNetwork AndAlso Not gw.Address.Equals(IPAddress.Any) Then tienePuerta = True
            Next
            For Each ua As UnicastIPAddressInformation In props.UnicastAddresses
                If ua.Address.AddressFamily <> AddressFamily.InterNetwork Then Continue For
                Dim ip As String = ua.Address.ToString()
                If ip.StartsWith("169.254.") Then Continue For
                If tienePuerta Then conPuerta.Add(ip) Else sinPuerta.Add(ip)
            Next
        Next
        conPuerta.AddRange(sinPuerta)
        Return conPuerta
    End Function

    ''' <summary>Enlace que debe abrir el celular.</summary>
    Public Shared Function Url(ip As String) As String
        Return "https://" & ip & ":" & AppConfig.EscanerPuerto.ToString() & "/?k=" & AppConfig.EscanerToken
    End Function

    ' ------------------------------------------------------------------
    ' Certificado HTTPS (se genera una vez y se guarda en la carpeta de configuración)
    ' ------------------------------------------------------------------

    Private Shared Function ObtenerCertificado() As X509Certificate2
        Dim ruta As String = Path.Combine(AppConfig.Carpeta, "lector-celular.pfx")
        Dim clave As String = AppConfig.EscanerToken

        If File.Exists(ruta) Then
            Try
                Dim guardado As New X509Certificate2(ruta, clave)
                If guardado.NotAfter > DateTime.Now.AddDays(7) AndAlso guardado.HasPrivateKey Then Return guardado
            Catch ex As Exception
                ' Si está dañado se vuelve a crear.
            End Try
        End If

        Using rsa As New RSACng(2048)
            Dim solicitud As New CertificateRequest("CN=Sistema de Venta - Lector", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)
            Dim nombres As New SubjectAlternativeNameBuilder()
            nombres.AddDnsName("localhost")
            nombres.AddDnsName(Environment.MachineName)
            For Each ip As String In DireccionesLocales()
                nombres.AddIpAddress(IPAddress.Parse(ip))
            Next
            solicitud.CertificateExtensions.Add(nombres.Build())
            solicitud.CertificateExtensions.Add(New X509BasicConstraintsExtension(False, False, 0, False))
            solicitud.CertificateExtensions.Add(New X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature Or X509KeyUsageFlags.KeyEncipherment, False))
            Dim usos As New OidCollection()
            usos.Add(New Oid("1.3.6.1.5.5.7.3.1")) ' autenticación de servidor
            solicitud.CertificateExtensions.Add(New X509EnhancedKeyUsageExtension(usos, False))

            Using creado As X509Certificate2 = solicitud.CreateSelfSigned(DateTimeOffset.Now.AddDays(-1), DateTimeOffset.Now.AddYears(2))
                File.WriteAllBytes(ruta, creado.Export(X509ContentType.Pfx, clave))
            End Using
        End Using
        ' Se vuelve a cargar desde el archivo: así Windows guarda la llave donde SslStream puede usarla.
        Return New X509Certificate2(ruta, clave)
    End Function

    ' ------------------------------------------------------------------
    ' Atención de conexiones
    ' ------------------------------------------------------------------

    Private Shared Sub Aceptar()
        While _activo
            Try
                Dim cliente As TcpClient = _escucha.AcceptTcpClient()
                ThreadPool.QueueUserWorkItem(AddressOf Atender, cliente)
            Catch ex As Exception
                If Not _activo Then Exit While
            End Try
        End While
    End Sub

    Private Shared Sub Atender(estado As Object)
        Dim cliente As TcpClient = DirectCast(estado, TcpClient)
        Try
            cliente.ReceiveTimeout = 20000
            cliente.SendTimeout = 20000
            Using ssl As New SslStream(cliente.GetStream(), False)
                ssl.AuthenticateAsServer(_certificado, False, SslProtocols.Tls12, False)
                While _activo
                    Dim p As Peticion = LeerPeticion(ssl)
                    If p Is Nothing Then Exit While
                    EscribirRespuesta(ssl, Responder(p))
                End While
            End Using
        Catch ex As Exception
            ' El celular cerró la conexión o todavía no aceptó el certificado: no es un error del programa.
        Finally
            cliente.Close()
        End Try
    End Sub

    Private Shared Function LeerPeticion(s As Stream) As Peticion
        ' Encabezados: se leen hasta la línea en blanco.
        Dim cabecera As New MemoryStream()
        Dim fin As Integer = 0
        While fin < 4
            Dim b As Integer = s.ReadByte()
            If b < 0 Then Return Nothing
            cabecera.WriteByte(CByte(b))
            If (fin Mod 2 = 0 AndAlso b = 13) OrElse (fin Mod 2 = 1 AndAlso b = 10) Then
                fin += 1
            ElseIf b = 13 Then
                fin = 1
            Else
                fin = 0
            End If
            If cabecera.Length > 16384 Then Return Nothing
        End While

        Dim lineas() As String = Encoding.ASCII.GetString(cabecera.ToArray()).Split(New String() {vbCrLf}, StringSplitOptions.RemoveEmptyEntries)
        If lineas.Length = 0 Then Return Nothing
        Dim partes() As String = lineas(0).Split(" "c)
        If partes.Length < 2 Then Return Nothing

        Dim p As New Peticion()
        p.Metodo = partes(0).ToUpperInvariant()
        Dim destino As String = partes(1)
        Dim q As Integer = destino.IndexOf("?"c)
        If q >= 0 Then
            For Each par As String In destino.Substring(q + 1).Split("&"c)
                Dim i As Integer = par.IndexOf("="c)
                If i > 0 Then p.Consulta(Uri.UnescapeDataString(par.Substring(0, i))) = Uri.UnescapeDataString(par.Substring(i + 1))
            Next
            destino = destino.Substring(0, q)
        End If
        p.Ruta = destino

        Dim largo As Integer = 0
        For i As Integer = 1 To lineas.Length - 1
            If lineas(i).StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase) Then
                Integer.TryParse(lineas(i).Substring(15).Trim(), largo)
            End If
        Next
        If largo < 0 OrElse largo > MaximoCuerpo Then Return Nothing
        If largo > 0 Then
            Dim cuerpo(largo - 1) As Byte
            Dim leidos As Integer = 0
            While leidos < largo
                Dim n As Integer = s.Read(cuerpo, leidos, largo - leidos)
                If n <= 0 Then Return Nothing
                leidos += n
            End While
            p.Cuerpo = cuerpo
        End If
        Return p
    End Function

    Private Shared Sub EscribirRespuesta(s As Stream, r As Respuesta)
        Dim cabecera As String =
            "HTTP/1.1 " & r.Estado & vbCrLf &
            "Content-Type: " & r.Tipo & vbCrLf &
            "Content-Length: " & r.Cuerpo.Length.ToString() & vbCrLf &
            "Cache-Control: no-store" & vbCrLf &
            "Connection: keep-alive" & vbCrLf & vbCrLf
        Dim bytes() As Byte = Encoding.ASCII.GetBytes(cabecera)
        s.Write(bytes, 0, bytes.Length)
        If r.Cuerpo.Length > 0 Then s.Write(r.Cuerpo, 0, r.Cuerpo.Length)
        s.Flush()
    End Sub

    ' ------------------------------------------------------------------
    ' Rutas
    ' ------------------------------------------------------------------

    Private Shared Function Texto(estado As String, tipo As String, contenido As String) As Respuesta
        Dim r As New Respuesta()
        r.Estado = estado
        r.Tipo = tipo
        r.Cuerpo = Encoding.UTF8.GetBytes(contenido)
        Return r
    End Function

    Private Shared Function Json(ok As Boolean, codigo As String, mensaje As String, Optional extra As String = "") As Respuesta
        Dim sb As New StringBuilder()
        sb.Append("{""ok"":").Append(If(ok, "true", "false"))
        sb.Append(",""codigo"":").Append(Comillas(codigo))
        sb.Append(",""mensaje"":").Append(Comillas(mensaje))
        sb.Append(extra).Append("}")
        Return Texto("200 OK", "application/json; charset=utf-8", sb.ToString())
    End Function

    Private Shared Function Comillas(texto As String) As String
        If texto Is Nothing Then Return "null"
        Dim sb As New StringBuilder("""")
        For Each ch As Char In texto
            Select Case ch
                Case """"c
                    sb.Append("\""")
                Case "\"c
                    sb.Append("\\")
                Case Else
                    If AscW(ch) < 32 Then
                        sb.Append("\u").Append(AscW(ch).ToString("x4"))
                    Else
                        sb.Append(ch)
                    End If
            End Select
        Next
        Return sb.Append("""").ToString()
    End Function

    Private Shared Function TokenValido(p As Peticion) As Boolean
        Dim k As String = Nothing
        Return p.Consulta.TryGetValue("k", k) AndAlso k = AppConfig.EscanerToken
    End Function

    Private Shared Function Responder(p As Peticion) As Respuesta
        Try
            Select Case p.Ruta
                Case "/", "/index.html"
                    If Not TokenValido(p) Then
                        Return Texto("403 Forbidden", "text/html; charset=utf-8",
                                     "<meta charset='utf-8'><meta name='viewport' content='width=device-width,initial-scale=1'>" &
                                     "<body style='font-family:sans-serif;padding:24px'><h2>Enlace no válido</h2>" &
                                     "<p>Escanee de nuevo el código QR que muestra el programa en la computadora.</p></body>")
                    End If
                    Return Texto("200 OK", "text/html; charset=utf-8", LeerPagina())

                Case "/api/ping"
                    Return Json(True, Nothing, "listo")

                Case "/api/codigo"
                    If p.Metodo <> "POST" Then Return Texto("405 Method Not Allowed", "text/plain", "POST")
                    If Not TokenValido(p) Then Return Texto("403 Forbidden", "text/plain", "token")
                    Return ProcesarCodigo(Encoding.UTF8.GetString(p.Cuerpo).Trim())

                Case "/api/imagen"
                    If p.Metodo <> "POST" Then Return Texto("405 Method Not Allowed", "text/plain", "POST")
                    If Not TokenValido(p) Then Return Texto("403 Forbidden", "text/plain", "token")
                    Dim leido As String = Decodificar(p.Cuerpo)
                    If leido Is Nothing Then Return Json(False, Nothing, "", ",""vacio"":true")
                    Return ProcesarCodigo(leido)

                Case Else
                    Return Texto("404 Not Found", "text/plain", "No existe")
            End Select
        Catch ex As Exception
            BD.Registrar(ex)
            Return Json(False, Nothing, "No se pudo leer. Intente de nuevo.")
        End Try
    End Function

    Private Shared Function LeerPagina() As String
        Using s As Stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("pagina.html")
            Using r As New StreamReader(s, Encoding.UTF8)
                Return r.ReadToEnd()
            End Using
        End Using
    End Function

    ''' <summary>Busca un código de barras o QR en una foto enviada por el celular.</summary>
    Public Shared Function Decodificar(imagen() As Byte) As String
        If imagen Is Nothing OrElse imagen.Length = 0 Then Return Nothing
        Using ms As New MemoryStream(imagen)
            Using bmp As New Bitmap(ms)
                Dim lector As New ZXing.BarcodeReader()
                lector.AutoRotate = True
                lector.Options.TryHarder = True
                lector.Options.PossibleFormats = New List(Of ZXing.BarcodeFormat) From {
                    ZXing.BarcodeFormat.EAN_13, ZXing.BarcodeFormat.EAN_8, ZXing.BarcodeFormat.UPC_A, ZXing.BarcodeFormat.UPC_E,
                    ZXing.BarcodeFormat.CODE_128, ZXing.BarcodeFormat.CODE_39, ZXing.BarcodeFormat.ITF, ZXing.BarcodeFormat.CODABAR,
                    ZXing.BarcodeFormat.QR_CODE}
                Dim resultado As ZXing.Result = lector.Decode(bmp)
                If resultado Is Nothing OrElse String.IsNullOrWhiteSpace(resultado.Text) Then Return Nothing
                Return resultado.Text.Trim()
            End Using
        End Using
    End Function

    Private Shared Function ProcesarCodigo(codigo As String) As Respuesta
        If codigo = "" OrElse codigo.Length > 80 Then Return Json(False, Nothing, "Código vacío")

        ' Mientras la cámara siga viendo el mismo código no se vuelve a agregar.
        ' Para sumar otra unidad hay que apartar el celular un par de segundos y volver a leer.
        SyncLock _candado
            Dim ahora As DateTime = DateTime.Now
            Dim repetido As Boolean = (codigo = _ultimoCodigo AndAlso (ahora - _ultimaVista).TotalSeconds < 2.5)
            _ultimoCodigo = codigo
            _ultimaVista = ahora
            If repetido Then Return Json(True, codigo, "", ",""repetido"":true")
        End SyncLock

        Dim r As ResultadoLectura = LectorCodigos.Procesar(codigo)
        RaiseEvent Suceso(DateTime.Now.ToString("HH:mm:ss") & "  " & codigo & "  →  " & r.Mensaje)
        Return Json(r.Ok, codigo, r.Mensaje)
    End Function

End Class
