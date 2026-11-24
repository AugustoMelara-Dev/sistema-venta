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
        StringAssert.Contains(texto, "Ticket N°: 000042")
        Assert.IsFalse(texto.Contains("Factura"), "Sin CAI no se llama factura.")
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

    Private Shared Function Factura() As DatosTicket
        Dim t As New DatosTicket() With {
            .Numero = 7, .Fecha = New DateTime(2026, 11, 16, 10, 30, 0), .Cajero = "cajero",
            .ClienteNombre = "Cliente de Ejemplo", .MetodoPago = "Efectivo", .Recibido = 300D}
        t.Lineas.Add(New LineaVenta() With {.Codigo = "A", .Descripcion = "Cable HDMI", .Cantidad = 1, .Precio = 100D, .Impuesto = Impuestos.General})
        t.Lineas.Add(New LineaVenta() With {.Codigo = "B", .Descripcion = "Cerveza", .Cantidad = 1, .Precio = 100D, .Impuesto = Impuestos.Especial})
        t.Lineas.Add(New LineaVenta() With {.Codigo = "C", .Descripcion = "Libro de texto", .Cantidad = 1, .Precio = 50D, .Impuesto = Impuestos.Exento})
        t.PonerTotales(TotalesVenta.Calcular(t.Lineas, 10D, 15D, 18D), 15D, 18D)
        t.Cambio = TotalesVenta.Cambio(t.Recibido, t.Total)
        t.Fiscal = New DocumentoFiscal() With {
            .TipoDocumento = "01", .Numero = "000-001-01-00000007", .Correlativo = 7,
            .Cai = "A1B2C3-D4E5F6-012345-6789AB-CDEF01-23", .FechaLimite = New Date(2027, 5, 31),
            .RangoDesde = "000-001-01-00000001", .RangoHasta = "000-001-01-00000500",
            .EmisorNombre = "Tienda de Prueba", .EmisorRtn = "08011999123456",
            .ClienteNombre = "Cliente de Ejemplo", .ClienteRtn = "08011985000123", .Estado = "Emitida"}
        Return t
    End Function

    <DataTestMethod>
    <DataRow(58)>
    <DataRow(80)>
    Public Sub UnaFactura_CabeEnElPapelYLlevaLoQuePideElSar(papel As Integer)
        AppConfig.PapelMm = papel
        Dim renglones As List(Of RenglonTicket) = ImpresorTicket.Componer(Factura())
        For Each r As RenglonTicket In renglones
            Dim ancho As Integer = If(r.Doble, AppConfig.Columnas \ 2, AppConfig.Columnas)
            Assert.IsTrue(r.Texto.Length <= ancho, "Renglón de " & r.Texto.Length & " caracteres (máximo " & ancho & "): """ & r.Texto & """")
        Next
        ' El CAI y el número se envuelven en papel angosto: se revisa el texto sin saltos.
        ' (el CAI se parte después de un guion: "- " vuelve a quedar como "-").
        Dim texto As String = Text.RegularExpressions.Regex.Replace(String.Join(" ", renglones.Select(Function(r) r.Texto)), "\s+", " ").Replace("- ", "-")
        StringAssert.Contains(texto, "RTN: 08011999123456")
        StringAssert.Contains(texto, "000-001-01-00000007")
        StringAssert.Contains(texto, "A1B2C3-D4E5F6-012345-6789AB-CDEF01-23")
        StringAssert.Contains(texto, "08011985000123")
        StringAssert.Contains(texto, "000-001-01-00000500")
        StringAssert.Contains(texto, "31/05/2027")
        StringAssert.Contains(texto, "L 13.50")      ' ISV 15 %
        StringAssert.Contains(texto, "L 16.20")      ' ISV 18 %
        StringAssert.Contains(texto, "L 45.00")      ' exento
        StringAssert.Contains(texto, "DOSCIENTOS CINCUENTA Y CUATRO LEMPIRAS CON 70/100")
        Assert.IsFalse(texto.Contains("Ticket N°"), "La factura fiscal no usa el número interno.")
    End Sub

    <TestMethod>
    Public Sub UnaFacturaAnulada_LoDiceEnElTicket()
        Dim t As DatosTicket = Factura()
        t.Estado = "Anulada"
        StringAssert.Contains(Textos(ImpresorTicket.Componer(t)), "FACTURA ANULADA")
    End Sub

    <TestMethod>
    Public Sub UnTicketSinCai_MarcaLosProductosExentos()
        Dim t As DatosTicket = Factura()
        t.Fiscal = Nothing
        Dim texto As String = Textos(ImpresorTicket.Componer(t))
        StringAssert.Contains(texto, "Ticket N°: 000007")
        StringAssert.Contains(texto, "Exento:")
        StringAssert.Contains(texto, "E = exento")
        Assert.IsFalse(texto.Contains("CAI"))
    End Sub

    <TestMethod>
    Public Sub UnaVentaAnulada_LoDiceEnElTicket()
        Dim t As DatosTicket = Venta()
        t.Estado = "Anulada"
        StringAssert.Contains(Textos(ImpresorTicket.Componer(t)), "VENTA ANULADA")
    End Sub

    <TestMethod>
    Public Sub LaVistaPreviaYLaCopia_LoDicenArriba()
        Dim previa As DatosTicket = Venta()
        previa.EsVistaPrevia = True
        Dim texto As String = Textos(ImpresorTicket.Componer(previa))
        StringAssert.Contains(texto, "VISTA PREVIA")
        StringAssert.Contains(texto, "NO ES UN COMPROBANTE")

        Dim copia As DatosTicket = Venta()
        copia.EsCopia = True
        StringAssert.Contains(Textos(ImpresorTicket.Componer(copia)), "*** COPIA ***")
        Assert.IsFalse(Textos(ImpresorTicket.Componer(Venta())).Contains("COPIA"), "El original no dice COPIA.")
    End Sub

    <TestMethod>
    Public Sub UnLectorEscribeMuyRapido_UnaPersonaNo()
        Dim lector As New DetectorRafaga()
        For i As Integer = 0 To 12
            lector.Tecla(1000 + i * 8)                  ' 8 ms entre teclas: lector de códigos
        Next
        Assert.IsTrue(lector.PareceLector)

        Dim persona As New DetectorRafaga()
        For Each ms As Long In {0L, 180L, 390L, 560L, 800L, 950L, 1200L}
            persona.Tecla(ms)                          ' una persona tarda más de 100 ms por tecla
        Next
        Assert.IsFalse(persona.PareceLector)

        ' Una pausa corta la ráfaga: dos teclas rápidas sueltas no cuentan.
        Dim mezcla As New DetectorRafaga()
        For Each ms As Long In {0L, 5L, 10L, 500L, 505L}
            mezcla.Tecla(ms)
        Next
        Assert.IsFalse(mezcla.PareceLector)
        lector.Reiniciar()
        Assert.IsFalse(lector.PareceLector)
    End Sub

    <TestMethod>
    Public Sub UnEfectivoAbsurdo_SeReconoce()
        Assert.IsTrue(DetectorRafaga.MontoAbsurdo(7501234567890D, 115D))   ' código de barras en el efectivo
        Assert.IsTrue(DetectorRafaga.MontoAbsurdo(50000D, 115D))           ' ceros de más
        Assert.IsFalse(DetectorRafaga.MontoAbsurdo(500D, 115D))            ' billete grande normal
        Assert.IsFalse(DetectorRafaga.MontoAbsurdo(1000D, 10D))            ' pagar 10 con un billete de 1000
    End Sub

End Class
