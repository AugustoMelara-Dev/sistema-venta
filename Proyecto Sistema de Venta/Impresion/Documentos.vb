Imports System.IO
Imports System.Text.RegularExpressions

''' <summary>
''' Dónde y con qué nombre se guardan los PDF: Documentos\Sistema de Venta\&lt;tipo&gt;\&lt;año&gt;-&lt;mes&gt;\,
''' con nombres que se entienden ("Factura 000-001-01-00000123.pdf") y sin reemplazar nunca uno que ya existe.
''' </summary>
Public Module Documentos

    ''' <summary>Qué documento es y su número, leídos de los renglones tal como se imprimen.</summary>
    Public Structure Clase
        Public Tipo As String      ' carpeta: "Facturas", "Notas de crédito"…
        Public Nombre As String    ' nombre del archivo sin número: "Factura", "Nota de crédito"…
        Public Numero As String    ' "000-001-01-00000123", "000045"… o ""
    End Structure

    Private ReadOnly Tipos As String()() = {
        New String() {"NOTA DE CRÉDITO", "Notas de crédito", "Nota de crédito"},
        New String() {"FACTURA", "Facturas", "Factura"},
        New String() {"DEVOLUCIÓN", "Devoluciones", "Devolución"},
        New String() {"COTIZACIÓN", "Cotizaciones", "Cotización"},
        New String() {"APARTADO", "Apartados", "Apartado"},
        New String() {"CORTE DE CAJA", "Cortes de caja", "Corte de caja"},
        New String() {"CORTE PARCIAL", "Cortes de caja", "Corte parcial"},
        New String() {"CUENTA - ", "Pre-cuentas", "Pre-cuenta"}}

    Private ReadOnly NumeroEnTexto As New Regex("N°:?\s*([0-9][0-9-]*)", RegexOptions.Compiled)

    Public Function Clasificar(renglones As IList(Of RenglonTicket)) As Clase
        Dim textos As List(Of String) = renglones.Where(Function(r) Not r.EsLogo).Select(Function(r) r.Texto.Trim()).ToList()
        Dim c As New Clase() With {.Tipo = "Tickets", .Nombre = "Ticket", .Numero = ""}
        For Each t As String() In Tipos
            If textos.Any(Function(x) x.StartsWith(t(0), StringComparison.Ordinal)) Then
                c.Tipo = t(1)
                c.Nombre = t(2)
                Exit For
            End If
        Next
        For Each x As String In textos
            Dim m As Match = NumeroEnTexto.Match(x)
            If m.Success Then
                c.Numero = m.Groups(1).Value.TrimEnd("-"c)
                Exit For
            End If
        Next
        If c.Nombre = "Pre-cuenta" Then
            Dim cuenta As String = textos.FirstOrDefault(Function(x) x.StartsWith("Cuenta ", StringComparison.Ordinal))
            If cuenta IsNot Nothing Then c.Numero = cuenta.Substring(7).Split(" "c)(0)
        End If
        Return c
    End Function

    ''' <summary>Carpeta base: Documentos\Sistema de Venta (se puede cambiar para las pruebas con SISTEMAVENTA_DOCUMENTOS).</summary>
    Public ReadOnly Property CarpetaBase As String
        Get
            Dim otra As String = Environment.GetEnvironmentVariable("SISTEMAVENTA_DOCUMENTOS")
            If Not String.IsNullOrWhiteSpace(otra) Then Return otra.Trim()
            Return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Sistema de Venta")
        End Get
    End Property

    ''' <summary>Documentos\Sistema de Venta\&lt;tipo&gt;\&lt;año&gt;-&lt;mes&gt; (la crea si no existe).</summary>
    Public Function Carpeta(tipo As String, fecha As DateTime) As String
        Dim c As String = Path.Combine(CarpetaBase, Limpio(tipo), fecha.ToString("yyyy-MM"))
        Directory.CreateDirectory(c)
        Return c
    End Function

    ''' <summary>Un nombre de archivo válido en Windows.</summary>
    Public Function Limpio(nombre As String) As String
        Dim s As String = If(nombre, "").Trim()
        For Each ch As Char In Path.GetInvalidFileNameChars()
            s = s.Replace(ch, "-"c)
        Next
        s = Regex.Replace(s, "\s+", " ").Trim(" "c, "."c)
        If s = "" Then s = "Documento"
        Return If(s.Length > 120, s.Substring(0, 120).Trim(), s)
    End Function

    ''' <summary>Ruta en la carpeta que no pisa nada: "Factura 123.pdf", si existe "Factura 123 (2).pdf"…</summary>
    Public Function RutaLibre(carpeta As String, nombre As String, extension As String) As String
        Dim baseNombre As String = Limpio(nombre)
        Dim ruta As String = Path.Combine(carpeta, baseNombre & extension)
        Dim n As Integer = 2
        While File.Exists(ruta)
            ruta = Path.Combine(carpeta, baseNombre & " (" & n & ")" & extension)
            n += 1
        End While
        Return ruta
    End Function

    ''' <summary>Guarda el documento en PDF donde corresponde y devuelve la ruta.</summary>
    Public Function GuardarPdf(renglones As IList(Of RenglonTicket), Optional fecha As DateTime? = Nothing) As String
        Dim c As Clase = Clasificar(renglones)
        Dim cuando As DateTime = If(fecha, DateTime.Now)
        Dim nombre As String = c.Nombre & If(c.Numero = "", " " & cuando.ToString("yyyy-MM-dd HHmm"), " " & c.Numero)
        Dim ruta As String = RutaLibre(Carpeta(c.Tipo, cuando), nombre, ".pdf")
        Pdf.GuardarDocumento(ruta, nombre & " · " & AppConfig.NegocioNombre, renglones)
        Return ruta
    End Function

    ''' <summary>Carpeta y nombre sugeridos para un reporte (el usuario todavía puede cambiarlos).</summary>
    Public Function RutaReporte(tipo As String, nombre As String) As String
        Return RutaLibre(Carpeta(tipo, DateTime.Now), nombre, ".pdf")
    End Function

End Module
