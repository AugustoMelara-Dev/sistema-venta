Imports System.Globalization
Imports System.IO
Imports System.Net
Imports System.Security.Cryptography
Imports System.Text
Imports System.Web.Script.Serialization

''' <summary>Una versión publicada en GitHub (Releases) más nueva que la instalada.</summary>
Public Class VersionDisponible
    Public Version As Version
    Public Etiqueta As String = ""
    Public Notas As String = ""
    Public Pagina As String = ""
    ''' <summary>Instalador (SistemaDeVenta-Setup-x.y.z.exe) y el archivo con su suma SHA-256.</summary>
    Public NombreInstalador As String = ""
    Public UrlInstalador As String = ""
    Public UrlSuma As String = ""
End Class

''' <summary>
''' Actualización automática desde la página Releases del repositorio en GitHub. Se baja el
''' instalador y su suma SHA-256 (publicada junto a él); si la suma no coincide, el archivo se
''' borra y no se instala. El instalador se corre en silencio sobre la misma carpeta y vuelve a
''' abrir el programa. No se manda ningún dato de la tienda: solo se pregunta cuál es la última versión.
''' </summary>
Public Module Actualizaciones

    ' Repositorio público solo de instaladores (el código está en otro, privado). Las versiones 1.3.0
    ' y 1.4.0 ya instaladas también buscan aquí: no cambiar este nombre.
    Public Const Repositorio As String = "AugustoMelara-Dev/sistema-venta-pos"
    Private Const AgenteHttp As String = "SistemaDeVenta-actualizador"

    ''' <summary>Versión nueva encontrada al abrir el programa (Nothing si no hay o no se buscó).</summary>
    Public Property Disponible As VersionDisponible

    Public Function VersionActual() As Version
        Dim v As Version = GetType(Actualizaciones).Assembly.GetName().Version
        Return New Version(v.Major, v.Minor, Math.Max(0, v.Build))
    End Function

    ''' <summary>"v1.3.0" o "1.3" → 1.3.0 (Nothing si no es una versión).</summary>
    Friend Function LeerVersion(etiqueta As String) As Version
        Dim t As String = If(etiqueta, "").Trim().TrimStart("v"c, "V"c)
        Dim guion As Integer = t.IndexOfAny(New Char() {"-"c, "+"c, " "c})
        If guion >= 0 Then t = t.Substring(0, guion)
        Dim partes As String() = t.Split("."c)
        If partes.Length < 2 OrElse partes.Length > 4 Then Return Nothing
        Dim n(2) As Integer
        For i As Integer = 0 To Math.Min(2, partes.Length - 1)
            If Not Integer.TryParse(partes(i), NumberStyles.None, CultureInfo.InvariantCulture, n(i)) Then Return Nothing
        Next
        Return New Version(n(0), n(1), n(2))
    End Function

    ''' <summary>
    ''' True si al instalar se desmarcó "Buscar versiones nuevas al abrir el programa": el instalador
    ''' deja buscar=0 en instalacion.ini, junto al programa. Buscar a mano (F1) sigue funcionando.
    ''' </summary>
    Friend Function ApagadaAlInstalar(carpeta As String) As Boolean
        Dim ruta As String = Path.Combine(carpeta, "instalacion.ini")
        If Not File.Exists(ruta) Then Return False
        Try
            For Each r As String In File.ReadAllLines(ruta)
                Dim t As String = r.Replace(" ", "").Replace(ControlChars.Tab, "").ToLowerInvariant()
                If t = "buscar=0" Then Return True
            Next
        Catch ex As IOException
        Catch ex As UnauthorizedAccessException
        End Try
        Return False
    End Function

    ''' <summary>Solo descargas por https desde GitHub.</summary>
    Friend Function HostPermitido(url As String) As Boolean
        Dim u As Uri = Nothing
        If Not Uri.TryCreate(url, UriKind.Absolute, u) OrElse u.Scheme <> Uri.UriSchemeHttps Then Return False
        Dim h As String = u.Host.ToLowerInvariant()
        Return h = "github.com" OrElse h = "api.github.com" OrElse h.EndsWith(".githubusercontent.com")
    End Function

    ''' <summary>Lee la respuesta de GitHub (releases/latest): versión, notas, instalador y su suma.</summary>
    Friend Function Interpretar(json As String) As VersionDisponible
        Dim js As New JavaScriptSerializer() With {.MaxJsonLength = 8 * 1024 * 1024}
        Dim d As Dictionary(Of String, Object) = js.Deserialize(Of Dictionary(Of String, Object))(json)
        Dim texto As Func(Of String, String) = Function(k) If(d.ContainsKey(k) AndAlso d(k) IsNot Nothing, Convert.ToString(d(k)), "")
        If texto("draft") = "True" OrElse texto("prerelease") = "True" Then Return Nothing
        Dim v As New VersionDisponible() With {.Etiqueta = texto("tag_name"), .Notas = texto("body"), .Pagina = texto("html_url")}
        v.Version = LeerVersion(v.Etiqueta)
        If v.Version Is Nothing Then Return Nothing
        Dim archivos As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
        If d.ContainsKey("assets") AndAlso TypeOf d("assets") Is ArrayList Then
            For Each a As Object In DirectCast(d("assets"), ArrayList)
                Dim x As Dictionary(Of String, Object) = TryCast(a, Dictionary(Of String, Object))
                If x Is Nothing OrElse Not x.ContainsKey("name") OrElse Not x.ContainsKey("browser_download_url") Then Continue For
                archivos(Convert.ToString(x("name"))) = Convert.ToString(x("browser_download_url"))
            Next
        End If
        Dim instalador As String = archivos.Keys.Where(Function(n) n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) AndAlso
                                                             n.IndexOf("setup", StringComparison.OrdinalIgnoreCase) >= 0).
                                                 OrderBy(Function(n) n.Length).FirstOrDefault()
        If instalador IsNot Nothing Then
            v.NombreInstalador = instalador
            v.UrlInstalador = archivos(instalador)
            If archivos.ContainsKey(instalador & ".sha256") Then
                v.UrlSuma = archivos(instalador & ".sha256")
            ElseIf archivos.ContainsKey("SHA256SUMS.txt") Then
                v.UrlSuma = archivos("SHA256SUMS.txt")
            End If
        End If
        Return v
    End Function

    ''' <summary>
    ''' Saca la suma SHA-256 del archivo de sumas: una sola suma, o renglones "suma  nombre" (o "suma *nombre").
    ''' Devuelve "" si no la encuentra.
    ''' </summary>
    Friend Function LeerSuma(texto As String, nombreArchivo As String) As String
        Dim renglones As String() = If(texto, "").Split(New Char() {ControlChars.Cr, ControlChars.Lf}, StringSplitOptions.RemoveEmptyEntries)
        For Each r As String In renglones
            Dim partes As String() = r.Trim().Split(New Char() {" "c, ControlChars.Tab}, StringSplitOptions.RemoveEmptyEntries)
            If partes.Length = 0 OrElse Not EsSuma(partes(0)) Then Continue For
            If partes.Length = 1 AndAlso renglones.Length = 1 Then Return partes(0).ToLowerInvariant()
            If partes.Length >= 2 AndAlso String.Equals(partes(1).TrimStart("*"c), nombreArchivo, StringComparison.OrdinalIgnoreCase) Then Return partes(0).ToLowerInvariant()
        Next
        Return ""
    End Function

    Private Function EsSuma(s As String) As Boolean
        Return s.Length = 64 AndAlso s.All(Function(c) Uri.IsHexDigit(c))
    End Function

    Friend Function Sha256De(ruta As String) As String
        Using sha As SHA256 = SHA256.Create()
            Using fs As FileStream = File.OpenRead(ruta)
                Return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "").ToLowerInvariant()
            End Using
        End Using
    End Function

    Private Function Cliente() As WebClient
        ServicePointManager.SecurityProtocol = ServicePointManager.SecurityProtocol Or SecurityProtocolType.Tls12
        Dim w As New WebClient() With {.Encoding = Encoding.UTF8}
        w.Headers(HttpRequestHeader.UserAgent) = AgenteHttp
        Return w
    End Function

    ''' <summary>Pregunta a GitHub por la última versión. Devuelve Nothing si la instalada ya es la última.</summary>
    Public Function Buscar() As VersionDisponible
        Dim json As String
        Using w As WebClient = Cliente()
            w.Headers(HttpRequestHeader.Accept) = "application/vnd.github+json"
            json = w.DownloadString("https://api.github.com/repos/" & Repositorio & "/releases/latest")
        End Using
        Dim v As VersionDisponible = Interpretar(json)
        If v Is Nothing OrElse v.Version <= VersionActual() Then Return Nothing
        Return v
    End Function

    ''' <summary>
    ''' Al abrir el programa (en segundo plano): si hay una versión nueva queda en
    ''' <see cref="Disponible"/> para avisar en Inicio. Sin conexión no pasa nada.
    ''' </summary>
    Public Sub BuscarAlIniciar()
        If Not AppConfig.BuscarActualizaciones Then Return
        If ApagadaAlInstalar(Application.StartupPath) Then Return
        Try
            Disponible = Buscar()
        Catch ex As Exception
            ' Sin internet o GitHub no responde: se vuelve a intentar la próxima vez.
        End Try
    End Sub

    ''' <summary>
    ''' Baja el instalador y comprueba su suma SHA-256. Devuelve la ruta del instalador listo para
    ''' correr. Si falta la suma o no coincide, lanza un error y no deja el archivo.
    ''' </summary>
    Public Function Descargar(v As VersionDisponible) As String
        If v Is Nothing OrElse v.UrlInstalador = "" Then Throw New InvalidOperationException("Esa versión no trae instalador: descárguela desde la página de GitHub.")
        If v.UrlSuma = "" Then Throw New InvalidOperationException("Esa versión no trae su suma SHA-256: por seguridad no se instala sola. Descárguela desde la página de GitHub.")
        If Not HostPermitido(v.UrlInstalador) OrElse Not HostPermitido(v.UrlSuma) Then Throw New InvalidOperationException("La descarga no viene de GitHub: no se instala.")
        Dim carpeta As String = Path.Combine(Path.GetTempPath(), "SistemaDeVenta-actualizacion")
        Directory.CreateDirectory(carpeta)
        Dim destino As String = Path.Combine(carpeta, Path.GetFileName(v.NombreInstalador))
        Dim esperada As String
        Using w As WebClient = Cliente()
            esperada = LeerSuma(w.DownloadString(v.UrlSuma), v.NombreInstalador)
            If esperada = "" Then Throw New InvalidOperationException("No se pudo leer la suma SHA-256 de la versión nueva.")
            If File.Exists(destino) Then File.Delete(destino)
            w.DownloadFile(v.UrlInstalador, destino)
        End Using
        Dim real As String = Sha256De(destino)
        If Not String.Equals(real, esperada, StringComparison.OrdinalIgnoreCase) Then
            File.Delete(destino)
            Throw New InvalidOperationException("El instalador descargado no coincide con su suma SHA-256 (puede estar dañado o alterado). Se borró y no se instaló.")
        End If
        Return destino
    End Function

    ''' <summary>
    ''' Corre el instalador en silencio sobre la carpeta actual del programa (con permisos de
    ''' administrador si está en Archivos de programa). Al terminar, el instalador abre el programa.
    ''' </summary>
    Public Sub Instalar(instalador As String)
        Dim carpeta As String = Application.StartupPath.TrimEnd("\"c)
        Dim enProgramas As Boolean =
            carpeta.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), StringComparison.OrdinalIgnoreCase) OrElse
            carpeta.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), StringComparison.OrdinalIgnoreCase)
        Dim argumentos As String = "/SILENT /SUPPRESSMSGBOXES /NORESTART /CLOSEAPPLICATIONS " &
                                   If(enProgramas, "/ALLUSERS", "/CURRENTUSER") & " /DIR=""" & carpeta & """"
        Process.Start(New ProcessStartInfo(instalador, argumentos) With {.UseShellExecute = True})
    End Sub

End Module
