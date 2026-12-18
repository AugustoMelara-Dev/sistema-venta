Imports System.Drawing
Imports System.IO
Imports System.Text
Imports Microsoft.VisualStudio.TestTools.UnitTesting
Imports Proyecto_Sistema_de_Venta

''' <summary>
''' Logo del negocio en tickets y PDF, y dónde se guardan los PDF. Sin base de datos: el logo se
''' fija en memoria con Logo.FijarParaPruebas (la base de estas pruebas no existe y nunca se consulta).
''' </summary>
<TestClass>
Public Class PruebasLogo

    Private _baseAntes As String
    Private _papelAntes As Integer

    <TestInitialize>
    Public Sub Preparar()
        _baseAntes = AppConfig.BdNombre
        _papelAntes = AppConfig.PapelMm
        AppConfig.BdNombre = "sin_base_pruebas_logo"
        Logo.FijarParaPruebas(Nothing)
    End Sub

    <TestCleanup>
    Public Sub Limpiar()
        Logo.Olvidar()
        AppConfig.BdNombre = _baseAntes
        AppConfig.PapelMm = _papelAntes
    End Sub

    ''' <summary>Un logo de prueba: rectángulo negro sobre blanco, con transparencia en una esquina.</summary>
    Private Shared Function LogoDePrueba(ancho As Integer, alto As Integer) As Byte()
        Using b As New Bitmap(ancho, alto)
            Using g As Graphics = Graphics.FromImage(b)
                g.Clear(Color.Transparent)
                g.FillRectangle(Brushes.Black, ancho \ 4, alto \ 4, ancho \ 2, alto \ 2)
            End Using
            Return Logo.Preparar(b)
        End Using
    End Function

    Private Shared Function Ascii(bytes As Byte()) As String
        Return Encoding.GetEncoding(1252).GetString(bytes)
    End Function

    ' ------------------------------------------------------------------ preparar y blanco y negro

    <TestMethod>
    Public Sub Preparar_AchicaA600YPoneFondoBlanco()
        Dim png As Byte() = LogoDePrueba(1200, 300)
        Using ms As New MemoryStream(png), img As New Bitmap(ms)
            Assert.AreEqual(600, img.Width)
            Assert.AreEqual(150, img.Height)
            ' Lo transparente quedó blanco (en el papel no hay transparencia).
            Assert.AreEqual(Color.White.ToArgb(), img.GetPixel(2, 2).ToArgb())
            Assert.AreEqual(Color.Black.ToArgb(), img.GetPixel(300, 75).ToArgb())
        End Using
    End Sub

    <TestMethod>
    Public Sub Monocromo_NegroEsUnoYBlancoEsCero()
        Using b As New Bitmap(16, 2)
            Using g As Graphics = Graphics.FromImage(b)
                g.Clear(Color.White)
                g.FillRectangle(Brushes.Black, 0, 0, 8, 2)
            End Using
            Dim alto As Integer
            Dim datos As Byte() = Logo.Monocromo(b, 16, alto)
            Assert.AreEqual(2, alto)
            CollectionAssert.AreEqual(New Byte() {&HFF, 0, &HFF, 0}, datos)
        End Using
    End Sub

    ' ------------------------------------------------------------------ tickets

    <TestMethod>
    Public Sub SinLogo_ElTicketNoCambia()
        Dim r As New List(Of RenglonTicket)()
        ImpresorTicket.AgregarEncabezado(r, 48)
        Assert.IsFalse(r.Any(Function(x) x.EsLogo))
        Dim escpos As Byte() = ImpresorTicket.BytesEscPos(r, False, False)
        Assert.AreEqual(-1, IndiceDe(escpos, New Byte() {&H1D, &H76, &H30}), "sin logo no hay imagen de bits")
    End Sub

    <TestMethod>
    Public Sub ConLogo_ElEncabezadoEmpiezaConElLogo_YLaTermicaRecibeGSv0()
        Logo.FijarParaPruebas(LogoDePrueba(300, 100))
        For Each papel As Integer In {58, 80}
            AppConfig.PapelMm = papel
            Dim r As New List(Of RenglonTicket)()
            ImpresorTicket.AgregarEncabezado(r, If(papel = 58, 32, 48))
            Assert.IsTrue(r(0).EsLogo, "el logo va primero")
            Dim escpos As Byte() = ImpresorTicket.BytesEscPos(r, False, False)
            Dim i As Integer = IndiceDe(escpos, New Byte() {&H1D, &H76, &H30, 0})
            Assert.IsTrue(i > 0, "falta GS v 0")
            Dim porFila As Integer = escpos(i + 4) + escpos(i + 5) * 256
            Dim alto As Integer = escpos(i + 6) + escpos(i + 7) * 256
            ' 60 % del papel: 384 puntos en 58 mm, 576 en 80 mm; proporción 3:1.
            Dim ancho As Integer = If(papel = 58, 384, 576) * 6 \ 10
            Assert.AreEqual((ancho - ancho Mod 8) \ 8, porFila, "ancho en " & papel & " mm")
            Assert.AreEqual(CInt(Math.Round((ancho - ancho Mod 8) / 3.0)), alto, 1, "alto en " & papel & " mm")
            Assert.IsTrue(escpos.Length >= i + 8 + porFila * alto, "faltan los datos de la imagen")
        Next
    End Sub

    <TestMethod>
    Public Sub ConLogo_LaVistaPreviaEsMasAlta()
        Dim sin As New List(Of RenglonTicket)()
        ImpresorTicket.AgregarEncabezado(sin, 48)
        Logo.FijarParaPruebas(LogoDePrueba(300, 100))
        Dim con As New List(Of RenglonTicket)()
        ImpresorTicket.AgregarEncabezado(con, 48)
        Using a As Bitmap = ImpresorTicket.CrearImagen(sin), b As Bitmap = ImpresorTicket.CrearImagen(con)
            Assert.IsTrue(b.Height > a.Height + 40, "la imagen del ticket debe incluir el logo")
        End Using
    End Sub

    ' ------------------------------------------------------------------ PDF

    <TestMethod>
    Public Sub Zlib_SeDescomprimeIgual()
        Dim datos As Byte() = Encoding.ASCII.GetBytes(String.Join(",", Enumerable.Range(0, 2000)))
        Dim z As Byte() = Pdf.Zlib(datos)
        Assert.AreEqual(&H78, CInt(z(0)))
        Using ms As New MemoryStream(z, 2, z.Length - 6), d As New Compression.DeflateStream(ms, Compression.CompressionMode.Decompress), salida As New MemoryStream()
            d.CopyTo(salida)
            CollectionAssert.AreEqual(datos, salida.ToArray())
        End Using
    End Sub

    <TestMethod>
    Public Sub PdfDeDocumento_TieneLogoMetadatosYUnXrefCorrecto()
        Logo.FijarParaPruebas(LogoDePrueba(300, 100))
        Dim r As New List(Of RenglonTicket)()
        ImpresorTicket.AgregarEncabezado(r, 48)
        r.Add(New RenglonTicket("FACTURA", True))
        r.Add(New RenglonTicket("N° 000-001-01-00000123"))
        Dim texto As String = Ascii(Pdf.GenerarDocumento("Factura 000-001-01-00000123", r))
        StringAssert.StartsWith(texto, "%PDF-1.4")
        StringAssert.Contains(texto, "/Subtype /Image")
        StringAssert.Contains(texto, "/Filter /FlateDecode")
        StringAssert.Contains(texto, "/Logo Do")
        StringAssert.Contains(texto, "/Title (Factura 000-001-01-00000123)")
        StringAssert.Contains(texto, "/Author (" & AppConfig.NegocioNombre & ")")
        StringAssert.Contains(texto, "/Producer (Sistema de Venta ")
        StringAssert.Contains(texto, "/Info 7 0 R")
        StringAssert.Contains(texto, "(FACTURA) Tj")
        RevisarXref(texto)
    End Sub

    <TestMethod>
    Public Sub PdfDeReporte_LlevaElLogoArriba_YSinLogoNoLoPide()
        Dim t As New DataTable()
        t.Columns.Add("Producto", GetType(String))
        t.Columns.Add("Total", GetType(Decimal))
        t.Rows.Add("Laptop", 1500D)
        Dim secciones As New List(Of KeyValuePair(Of String, DataTable)) From {New KeyValuePair(Of String, DataTable)("Ventas", t)}
        Dim sinLogo As String = Ascii(Pdf.Generar("Ventas", "Del 01/12/2026 al 17/12/2026", secciones))
        Assert.IsFalse(sinLogo.Contains("/XObject"), "sin logo no se declara la imagen")
        RevisarXref(sinLogo)
        Logo.FijarParaPruebas(LogoDePrueba(300, 100))
        Dim conLogo As String = Ascii(Pdf.Generar("Ventas", "Del 01/12/2026 al 17/12/2026", secciones))
        StringAssert.Contains(conLogo, "/XObject << /Logo 8 0 R >>")
        StringAssert.Contains(conLogo, "/Logo Do")
        RevisarXref(conLogo)
    End Sub

    ''' <summary>Cada entrada del índice apunta exactamente a "n 0 obj" (si no, los lectores dicen que el PDF está dañado).</summary>
    Private Shared Sub RevisarXref(texto As String)
        Dim inicio As Integer = Integer.Parse(texto.Substring(texto.LastIndexOf("startxref") + 10).Split(ChrW(10))(0))
        StringAssert.StartsWith(texto.Substring(inicio), "xref")
        Dim lineas As String() = texto.Substring(inicio).Split(ChrW(10))
        Dim cuantos As Integer = Integer.Parse(lineas(1).Split(" "c)(1))
        For n As Integer = 1 To cuantos - 1
            Dim pos As Integer = Integer.Parse(lineas(2 + n).Substring(0, 10))
            StringAssert.StartsWith(texto.Substring(pos), n & " 0 obj", "objeto " & n)
        Next
    End Sub

    ' ------------------------------------------------------------------ dónde se guardan

    <TestMethod>
    Public Sub Clasificar_ReconoceCadaDocumento()
        Dim casos As New List(Of Tuple(Of String(), String, String, String)) From {
            Tuple.Create({"PcPlanet", "FACTURA", "N° 000-001-01-00000123", "CAI: ABC"}, "Facturas", "Factura", "000-001-01-00000123"),
            Tuple.Create({"NOTA DE CRÉDITO", "N° 000-001-06-00000004", "Factura: 000-001-01-00000123"}, "Notas de crédito", "Nota de crédito", "000-001-06-00000004"),
            Tuple.Create({"COTIZACIÓN", "Cotización N°:            000045"}, "Cotizaciones", "Cotización", "000045"),
            Tuple.Create({"APARTADO", "Apartado N°:              000007"}, "Apartados", "Apartado", "000007"),
            Tuple.Create({"CORTE DE CAJA", "Turno N°: 12"}, "Cortes de caja", "Corte de caja", "12"),
            Tuple.Create({"CUENTA - Mesa 4", "No es factura", "Cuenta 15     17/12/2026 21:30"}, "Pre-cuentas", "Pre-cuenta", "15"),
            Tuple.Create({"PcPlanet", "Ticket N°: 000321   17/12/2026 10:00"}, "Tickets", "Ticket", "000321")}
        For Each c In casos
            Dim r As List(Of RenglonTicket) = c.Item1.Select(Function(s) New RenglonTicket(s)).ToList()
            Dim k As Documentos.Clase = Documentos.Clasificar(r)
            Assert.AreEqual(c.Item2, k.Tipo, c.Item1(0))
            Assert.AreEqual(c.Item3, k.Nombre, c.Item1(0))
            Assert.AreEqual(c.Item4, k.Numero, c.Item1(0))
        Next
    End Sub

    <TestMethod>
    Public Sub GuardarPdf_VaASuCarpetaDelMes_YNuncaPisaOtro()
        Dim r As New List(Of RenglonTicket) From {New RenglonTicket("FACTURA"), New RenglonTicket("N° 000-001-01-00000777")}
        Dim fecha As New DateTime(2026, 12, 17, 10, 30, 0)
        Dim primero As String = Documentos.GuardarPdf(r, fecha)
        Dim segundo As String = Documentos.GuardarPdf(r, fecha)
        Dim esperada As String = Path.Combine(Documentos.CarpetaBase, "Facturas", "2026-12")
        Assert.AreEqual(esperada, Path.GetDirectoryName(primero))
        Assert.AreEqual("Factura 000-001-01-00000777.pdf", Path.GetFileName(primero))
        Assert.AreEqual("Factura 000-001-01-00000777 (2).pdf", Path.GetFileName(segundo))
        Assert.IsTrue(File.Exists(primero) AndAlso File.Exists(segundo))
        ' Las pruebas nunca escriben en los Documentos del usuario.
        Assert.IsFalse(primero.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), StringComparison.OrdinalIgnoreCase))
        File.Delete(primero)
        File.Delete(segundo)
    End Sub

    <TestMethod>
    Public Sub Limpio_QuitaLoQueWindowsNoAcepta()
        Assert.AreEqual("Ventas del 01-12-2026 al 17-12-2026", Documentos.Limpio("Ventas del 01/12/2026 al 17/12/2026"))
        Assert.AreEqual("Cliente- Juan -Pérez-", Documentos.Limpio("Cliente: Juan ""Pérez"""))
        Assert.AreEqual("Documento", Documentos.Limpio("  ...  "))
    End Sub

    Private Shared Function IndiceDe(datos As Byte(), buscado As Byte()) As Integer
        For i As Integer = 0 To datos.Length - buscado.Length
            Dim igual As Boolean = True
            For j As Integer = 0 To buscado.Length - 1
                If datos(i + j) <> buscado(j) Then
                    igual = False
                    Exit For
                End If
            Next
            If igual Then Return i
        Next
        Return -1
    End Function

End Class
