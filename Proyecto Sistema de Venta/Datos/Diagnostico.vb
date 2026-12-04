Imports System.IO
Imports System.IO.Compression

''' <summary>
''' Información para soporte técnico: versión del programa y de la base, Windows, configuración
''' (sin contraseñas) y el registro de errores. Se guarda en un .zip que el usuario envía si quiere;
''' el programa no manda nada por su cuenta.
''' </summary>
Public Module Diagnostico

    ''' <summary>Versión del programa (la del ensamblado).</summary>
    Public Function VersionPrograma() As String
        Dim v As Version = GetType(Diagnostico).Assembly.GetName().Version
        Return v.Major & "." & v.Minor & "." & v.Build
    End Function

    ''' <summary>Resumen en texto, sin datos de ventas ni contraseñas.</summary>
    Public Function Resumen() As String
        Dim sb As New Text.StringBuilder()
        sb.AppendLine("Programa: " & VersionPrograma())
        sb.AppendLine("Versión de la base que espera: " & BD.VersionEsquema)
        sb.AppendLine("Windows: " & Environment.OSVersion.VersionString & If(Environment.Is64BitOperatingSystem, " (64 bits)", " (32 bits)"))
        sb.AppendLine(".NET: " & Environment.Version.ToString())
        sb.AppendLine("Equipo: " & Environment.MachineName)
        sb.AppendLine("Fecha: " & DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"))
        Try
            sb.AppendLine("Base de datos: versión " & Convert.ToString(BD.Escalar("SELECT valor FROM ajustes WHERE clave = 'esquema.version'")) &
                          ", servidor " & Convert.ToString(BD.Escalar("SELECT VERSION()")))
            sb.AppendLine("Caja: " & Caja.NombreCajaActual)
            sb.AppendLine("Productos: " & Convert.ToString(BD.Escalar("SELECT COUNT(*) FROM productos")) &
                          ", ventas: " & Convert.ToString(BD.Escalar("SELECT COUNT(*) FROM ventas")))
            sb.AppendLine("Facturación fiscal: " & If(Fiscal.Activo, "sí", "no"))
            sb.AppendLine("Comprobantes sin imprimir: " & ColaImpresion.CantidadPendiente())
        Catch ex As Exception
            sb.AppendLine("Sin conexión con la base: " & BD.MensajeError(ex))
        End Try
        sb.AppendLine("Impresora: " & If(AppConfig.ImpresoraNombre = "", "(ninguna)", AppConfig.ImpresoraNombre))
        sb.AppendLine("Copias en: " & AppConfig.RespaldoCarpeta & If(AppConfig.RespaldoCarpeta2 <> "", " y " & AppConfig.RespaldoCarpeta2, ""))
        Try
            Dim ultima As DateTime? = Respaldo.UltimaCopia()
            sb.AppendLine("Última copia: " & If(ultima.HasValue, ultima.Value.ToString("yyyy-MM-dd HH:mm"), "ninguna"))
        Catch ex As Exception
            sb.AppendLine("Copias: " & ex.Message)
        End Try
        Return sb.ToString()
    End Function

    ''' <summary>Configuración sin contraseñas ni claves.</summary>
    Friend Function ConfiguracionSinSecretos(texto As String) As String
        Dim sb As New Text.StringBuilder()
        For Each linea As String In If(texto, "").Replace(vbCr, "").Split({vbLf}, StringSplitOptions.None)
            Dim i As Integer = linea.IndexOf("="c)
            If i > 0 Then
                Dim clave As String = linea.Substring(0, i).Trim().ToLowerInvariant()
                If clave.Contains("clave") OrElse clave.Contains("password") OrElse clave.Contains("pass") OrElse clave.Contains("pwd") OrElse
                   clave.Contains("secreto") OrElse clave.Contains("token") OrElse clave.Contains("cifrad") Then
                    sb.AppendLine(linea.Substring(0, i + 1) & "(oculta)")
                    Continue For
                End If
            End If
            sb.AppendLine(linea)
        Next
        Return sb.ToString()
    End Function

    ''' <summary>Guarda el diagnóstico en un .zip (resumen, configuración sin secretos y registro de errores).</summary>
    Public Sub Guardar(archivo As String)
        If File.Exists(archivo) Then File.Delete(archivo)
        Using fs As New FileStream(archivo, FileMode.CreateNew), zip As New ZipArchive(fs, ZipArchiveMode.Create)
            Agregar(zip, "resumen.txt", Resumen())
            Dim ini As String = AppConfig.Archivo
            If File.Exists(ini) Then Agregar(zip, "config.txt", ConfiguracionSinSecretos(File.ReadAllText(ini)))
            For Each nombre As String In {"errores.log", "errores.log.anterior"}
                Dim ruta As String = Path.Combine(AppConfig.Carpeta, nombre)
                If File.Exists(ruta) Then
                    Try
                        Agregar(zip, nombre & ".txt", File.ReadAllText(ruta))
                    Catch ex As IOException
                        Agregar(zip, nombre & ".txt", "No se pudo leer: " & ex.Message)
                    End Try
                End If
            Next
        End Using
    End Sub

    Private Sub Agregar(zip As ZipArchive, nombre As String, contenido As String)
        Using w As New StreamWriter(zip.CreateEntry(nombre).Open(), New Text.UTF8Encoding(True))
            w.Write(contenido)
        End Using
    End Sub

End Module
