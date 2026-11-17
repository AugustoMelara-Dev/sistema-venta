Imports Microsoft.VisualStudio.TestTools.UnitTesting
Imports Proyecto_Sistema_de_Venta

''' <summary>Armado del ticket de ancho fijo para impresoras térmicas.</summary>
<TestClass>
Public Class PruebasTicket

    ' La configuración solo se cambia en memoria: nunca se guarda en config.ini.
    <TestInitialize>
    Public Sub Preparar()
        ' Formato de números de Honduras (1,234.50), igual en cualquier computadora.
        Threading.Thread.CurrentThread.CurrentCulture = New Globalization.CultureInfo("es-HN")
        AppConfig.Moneda = "L"
        AppConfig.NegocioNombre = "Tienda de Prueba"
        AppConfig.NegocioDireccion = "Dirección de prueba"
        AppConfig.TicketMensaje = "Gracias por su compra"
    End Sub

    Private Shared Function Venta() As DatosTicket
        Dim t As New DatosTicket() With {
            .Numero = 42, .Fecha = New DateTime(2026, 11, 16, 10, 30, 0), .Cajero = "cajero",
            .ClienteNombre = "Cliente de Ejemplo", .Subtotal = 16348D, .Impuesto = 2452.2D, .ImpuestoPorc = 15D,
            .Total = 18800.2D, .Recibido = 19000D, .Cambio = 199.8D, .MetodoPago = "Efectivo"}
        t.Lineas.Add(New LineaVenta() With {.Codigo = "LP001", .Descripcion = "Laptop HP Pavilion 15.6"" Ryzen 5 / 16 GB / 512 GB SSD", .Cantidad = 1, .Precio = 15999D})
        t.Lineas.Add(New LineaVenta() With {.Codigo = "AC001", .Descripcion = "Mouse inalámbrico", .Cantidad = 1, .Precio = 349D})
        Return t
    End Function

    Private Shared Function Textos(renglones As List(Of RenglonTicket)) As String
        Return String.Join(vbLf, renglones.Select(Function(r) r.Texto))
    End Function

    <TestMethod>
    Public Sub DosColumnas_OcupaExactamenteElAncho()
        Dim s As String = ImpresorTicket.DosColumnas("Subtotal:", "L 1,234.50", 32)
        Assert.AreEqual(32, s.Length)
        StringAssert.StartsWith(s, "Subtotal:")
        StringAssert.EndsWith(s, "L 1,234.50")
    End Sub

    <TestMethod>
    Public Sub DosColumnas_CortaElTextoIzquierdoSiNoCabe()
        Dim s As String = ImpresorTicket.DosColumnas(New String("x"c, 40), "99.00", 32)
        Assert.AreEqual(32, s.Length)
        StringAssert.EndsWith(s, " 99.00")
    End Sub

    <TestMethod>
    Public Sub Centrar_NoPasaDelAncho()
        Assert.AreEqual("  hola", ImpresorTicket.Centrar("hola", 8))
        Assert.AreEqual("abcd", ImpresorTicket.Centrar("abcdefgh", 4))
    End Sub

    <DataTestMethod>
    <DataRow(58)>
    <DataRow(80)>
    Public Sub NingunRenglonPasaDelAnchoDelPapel(papel As Integer)
        AppConfig.PapelMm = papel
        Dim t As DatosTicket = Venta()
        t.Cajero = "Usuario con un nombre larguísimo para ver si el ticket lo corta bien"
        t.ClienteRuc = "08011999123456 / 08011999654321 / 08011999000000"
        For Each r As RenglonTicket In ImpresorTicket.Componer(t)
            Dim ancho As Integer = If(r.Doble, AppConfig.Columnas \ 2, AppConfig.Columnas)
            Assert.IsTrue(r.Texto.Length <= ancho, "Renglón de " & r.Texto.Length & " caracteres (máximo " & ancho & "): """ & r.Texto & """")
        Next
    End Sub

    <DataTestMethod>
    <DataRow(58)>
    <DataRow(80)>
    Public Sub LlevaNumeroTotalYCambio(papel As Integer)
        AppConfig.PapelMm = papel
        Dim texto As String = Textos(ImpresorTicket.Componer(Venta()))
        StringAssert.Contains(texto, "Factura N°: 000042")
        StringAssert.Contains(texto, "L 18,800.20")
        StringAssert.Contains(texto, "Cambio:")
        StringAssert.Contains(texto, "L 199.80")
        StringAssert.Contains(texto, "Artículos: 2")
    End Sub

    <TestMethod>
    Public Sub ConTarjeta_NoMuestraRecibidoNiCambio()
        Dim t As DatosTicket = Venta()
        t.MetodoPago = "Tarjeta"
        Dim texto As String = Textos(ImpresorTicket.Componer(t))
        Assert.IsFalse(texto.Contains("Cambio:"))
        Assert.IsFalse(texto.Contains("Recibido:"))
    End Sub

    <TestMethod>
    Public Sub UnaVentaAnulada_LoDiceEnElTicket()
        Dim t As DatosTicket = Venta()
        t.Estado = "Anulada"
        StringAssert.Contains(Textos(ImpresorTicket.Componer(t)), "VENTA ANULADA")
    End Sub

End Class
