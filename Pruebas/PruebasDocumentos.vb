Imports System.Drawing
Imports System.Globalization
Imports System.IO
Imports Microsoft.VisualStudio.TestTools.UnitTesting
Imports Proyecto_Sistema_de_Venta

''' <summary>
''' Documentos que salen del programa: renglones del ticket y la factura, comandos ESC/POS de la
''' térmica, piezas del PDF, carpeta y nombre de cada PDF, y el arqueo de caja.
''' La configuración solo se cambia en memoria (en la carpeta temporal de las pruebas).
''' </summary>
<TestClass>
Public Class PruebasDocumentos

    Private _cultura As CultureInfo

    <TestInitialize>
    Public Sub Preparar()
        _cultura = Threading.Thread.CurrentThread.CurrentCulture
        Threading.Thread.CurrentThread.CurrentCulture = New CultureInfo("es-HN")
        AppConfig.Moneda = "L"
        AppConfig.NegocioNombre = "Tienda de Prueba"
        AppConfig.NegocioDireccion = "Dirección de prueba"
        AppConfig.NegocioTelefono = ""
        AppConfig.NegocioRuc = ""
        AppConfig.TicketMensaje = "Gracias por su compra"
        AppConfig.PapelMm = 80
    End Sub

    <TestCleanup>
    Public Sub Limpiar()
        AppConfig.NegocioTelefono = ""
        AppConfig.NegocioRuc = ""
        AppConfig.PapelMm = 80
        Threading.Thread.CurrentThread.CurrentCulture = _cultura
    End Sub

    Private Shared Function D(texto As String) As Decimal
        Return Decimal.Parse(texto, NumberStyles.Number Or NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture)
    End Function

    ''' <summary>Venta sin factura de 2 productos, pagada en efectivo.</summary>
    Private Shared Function Venta() As DatosTicket
        Dim t As New DatosTicket() With {
            .Numero = 42, .Fecha = New DateTime(2026, 11, 16, 10, 30, 0), .Cajero = "cajero",
            .ClienteNombre = "Cliente de Ejemplo", .Subtotal = 16348D, .Impuesto = 2452.2D, .ImpuestoPorc = 15D,
            .ImpuestoEspecialPorc = 18D, .Total = 18800.2D, .Recibido = 19000D, .Cambio = 199.8D, .MetodoPago = "Efectivo"}
        t.Lineas.Add(New LineaVenta() With {.Codigo = "LP001", .Descripcion = "Laptop HP Pavilion", .Cantidad = 1, .Precio = 15999D})
        t.Lineas.Add(New LineaVenta() With {.Codigo = "AC001", .Descripcion = "Mouse inalámbrico", .Cantidad = 1, .Precio = 349D})
        Return t
    End Function

    ''' <summary>Venta con los tres tipos de impuesto (100 al 15 %, 100 al 18 %, 50 exento) y 10 % de descuento.</summary>
    Private Shared Function VentaMixta() As DatosTicket
        Dim t As New DatosTicket() With {
            .Numero = 7, .Fecha = New DateTime(2026, 11, 16, 10, 30, 0), .Cajero = "cajero", .MetodoPago = "Efectivo", .Recibido = 300D}
        t.Lineas.Add(New LineaVenta() With {.Codigo = "A", .Descripcion = "Cable HDMI", .Cantidad = 1, .Precio = 100D, .Impuesto = Impuestos.General})
        t.Lineas.Add(New LineaVenta() With {.Codigo = "B", .Descripcion = "Cerveza", .Cantidad = 1, .Precio = 100D, .Impuesto = Impuestos.Especial})
        t.Lineas.Add(New LineaVenta() With {.Codigo = "C", .Descripcion = "Libro de texto", .Cantidad = 1, .Precio = 50D, .Impuesto = Impuestos.Exento})
        t.PonerTotales(TotalesVenta.Calcular(t.Lineas, 10D, 15D, 18D), 15D, 18D)
        t.Cambio = TotalesVenta.Cambio(t.Recibido, t.Total)
        Return t
    End Function

    Private Shared Function Factura() As DatosTicket
        Dim t As DatosTicket = VentaMixta()
        t.Fiscal = New DocumentoFiscal() With {
            .TipoDocumento = "01", .Numero = "000-001-01-00000007", .Correlativo = 7,
            .Cai = "A1B2C3-D4E5F6-012345-6789AB-CDEF01-23", .FechaLimite = New Date(2027, 5, 31),
            .RangoDesde = "000-001-01-00000001", .RangoHasta = "000-001-01-00000500",
            .EmisorNombre = "Tienda de Prueba", .EmisorRtn = "08011999123456",
            .ClienteNombre = "Cliente de Ejemplo", .ClienteRtn = "08011985000123", .Estado = "Emitida"}
        Return t
    End Function

    ''' <summary>Los renglones de texto (sin el logo, si el negocio tiene uno).</summary>
    Private Shared Function Renglones(t As DatosTicket) As List(Of RenglonTicket)
        Return ImpresorTicket.Componer(t).Where(Function(r) Not r.EsLogo).ToList()
    End Function

    Private Shared Function TextosDe(t As DatosTicket) As List(Of String)
        Return Renglones(t).Select(Function(r) r.Texto).ToList()
    End Function

    Private Shared Function Dos(izquierda As String, derecha As String) As String
        Return ImpresorTicket.DosColumnas(izquierda, derecha, AppConfig.Columnas)
    End Function

    ' ------------------------------------------------------------------ ticket: total, número y fecha

    <DataTestMethod>
    <DataRow(80, "18800.20", True, 24)>
    <DataRow(80, "1234567.89", True, 24)>
    <DataRow(58, "18800.20", False, 32)>
    <DataRow(58, "5", True, 16)>
    <DataRow(58, "1000", True, 16)>
    <DataRow(58, "10000", False, 32)>
    Public Sub ElTotal_VaEnLetraDobleSoloSiCabeEnMedioRenglon(papel As Integer, total As String, doble As Boolean, largo As Integer)
        ' En letra doble caben la mitad de las columnas: "TOTAL L 1,000.00" (16) justo cabe en 58 mm.
        AppConfig.PapelMm = papel
        Dim t As DatosTicket = Venta()
        t.Total = D(total)
        Dim r As RenglonTicket = Renglones(t).Single(Function(x) x.Texto.StartsWith("TOTAL", StringComparison.Ordinal))
        Assert.AreEqual(doble, r.Doble)
        Assert.IsTrue(r.Negrita)
        Assert.AreEqual(largo, r.Texto.Length)
        StringAssert.EndsWith(r.Texto, ImpresorTicket.Dinero(D(total)))
    End Sub

    <TestMethod>
    Public Sub NumeroYFecha_EnUnRenglonEn80mm()
        Dim textos As List(Of String) = TextosDe(Venta())
        CollectionAssert.Contains(textos, Dos("Ticket N°: 000042", "16/11/2026 10:30"))
    End Sub

    <TestMethod>
    Public Sub NumeroYFecha_EnDosRenglonesEn58mm_SinCortarElNumero()
        AppConfig.PapelMm = 58
        Dim textos As List(Of String) = TextosDe(Venta())
        Dim i As Integer = textos.IndexOf("Ticket N°: 000042")
        Assert.IsTrue(i >= 0)
        Assert.AreEqual("Fecha: 16/11/2026 10:30", textos(i + 1))
    End Sub

    <TestMethod>
    Public Sub NumeroDeMasDeSeisCifras_SeEscribeCompleto()
        Dim t As DatosTicket = Venta()
        t.Numero = 1234567
        Assert.IsTrue(TextosDe(t).Any(Function(x) x.StartsWith("Ticket N°: 1234567 ", StringComparison.Ordinal)))
    End Sub

    ' ------------------------------------------------------------------ ticket: líneas

    <TestMethod>
    Public Sub UnaLineaConDescuentoDePrecio_DiceElPrecioDeLista()
        Dim t As DatosTicket = Venta()
        t.Lineas(0).PrecioLista = 17999D
        ' Se compara sin la sangría: el renglón se envuelve por palabras y pierde los espacios de adelante.
        CollectionAssert.Contains(TextosDe(t).Select(Function(x) x.Trim()).ToList(), "Rebajado, antes 17,999.00")
    End Sub

    <TestMethod>
    Public Sub UnaLineaAlPrecioDeLista_NoDiceRebajado()
        Dim t As DatosTicket = Venta()
        t.Lineas(0).PrecioLista = t.Lineas(0).Precio
        Assert.IsFalse(TextosDe(t).Any(Function(x) x.Contains("Rebajado")))
    End Sub

    <TestMethod>
    Public Sub UnaLineaConSeries_LasListaTodas()
        Dim t As DatosTicket = Venta()
        t.Lineas(0).Series.AddRange({"356938035643809", "356938035643817"})
        CollectionAssert.Contains(TextosDe(t).Select(Function(x) x.Trim()).ToList(), "Serie: 356938035643809, 356938035643817")
    End Sub

    <TestMethod>
    Public Sub CadaLinea_CantidadPorPrecioConMarcaDeImpuestoEImporte()
        Dim textos As List(Of String) = TextosDe(VentaMixta())
        CollectionAssert.Contains(textos, Dos("  1 x 100.00", "100.00"))
        CollectionAssert.Contains(textos, Dos("  1 x 100.00 *", "100.00"))
        CollectionAssert.Contains(textos, Dos("  1 x 50.00 E", "50.00"))
        Dim leyenda As String = textos.Single(Function(x) x.Contains("E = exento"))
        StringAssert.Contains(leyenda, "* = impuesto 18%")
    End Sub

    <TestMethod>
    Public Sub CantidadesFraccionadas_SeSumanEnArticulos()
        Dim t As DatosTicket = Venta()
        t.Lineas(0).Cantidad = 1.5D
        t.Lineas(1).Cantidad = 2D
        Assert.AreEqual("Artículos: 3.5", TextosDe(t).Single(Function(x) x.Contains("Artículos:")).Trim())
        CollectionAssert.Contains(TextosDe(t), Dos("  1.5 x 15,999.00", "23,998.50"))
    End Sub

    <DataTestMethod>
    <DataRow(58)>
    <DataRow(80)>
    Public Sub UnaDescripcionLarga_SeEnvuelvePorPalabrasSinPerderNada(papel As Integer)
        AppConfig.PapelMm = papel
        Dim descripcion As String = "Cable HDMI 2.1 de 3 metros con conectores bañados en oro compatible con televisores 8K y consolas"
        Dim t As DatosTicket = Venta()
        t.Lineas(0).Descripcion = descripcion
        Dim textos As List(Of String) = TextosDe(t)
        Dim i As Integer = textos.FindIndex(Function(x) x.StartsWith("Cable HDMI", StringComparison.Ordinal))
        Dim partes As New List(Of String)()
        While Not textos(i).StartsWith("  ", StringComparison.Ordinal)
            Assert.IsTrue(textos(i).Length <= AppConfig.Columnas, textos(i))
            partes.Add(textos(i))
            i += 1
        End While
        Assert.IsTrue(partes.Count >= 2)
        Assert.AreEqual(descripcion, String.Join(" ", partes))
    End Sub

    <TestMethod>
    Public Sub UnaPalabraMasLargaQueElPapel_SeParteALoAncho()
        AppConfig.PapelMm = 58
        Dim t As DatosTicket = Venta()
        t.Lineas(0).Descripcion = New String("X"c, 60)
        Dim textos As List(Of String) = TextosDe(t)
        Dim i As Integer = textos.IndexOf(New String("X"c, 32))
        Assert.IsTrue(i >= 0)
        Assert.AreEqual(New String("X"c, 28), textos(i + 1))
    End Sub

    ' ------------------------------------------------------------------ ticket: totales y pago

    <TestMethod>
    Public Sub ConDescuento_LoRestaConSigno()
        Dim t As DatosTicket = Venta()
        t.Descuento = 25D
        CollectionAssert.Contains(TextosDe(t), Dos("Descuento:", "-L 25.00"))
    End Sub

    <TestMethod>
    Public Sub SinDescuento_NoHayRenglonDeDescuento()
        Assert.IsFalse(TextosDe(Venta()).Any(Function(x) x.StartsWith("Descuento:", StringComparison.Ordinal)))
    End Sub

    <DataTestMethod>
    <DataRow("15", "Impuesto (15%):")>
    <DataRow("12.5", "Impuesto (12.5%):")>
    Public Sub ElImpuestoDiceSuTasaSinCerosDeMas(tasa As String, etiqueta As String)
        Dim t As DatosTicket = Venta()
        t.ImpuestoPorc = D(tasa)
        CollectionAssert.Contains(TextosDe(t), Dos(etiqueta, "L 2,452.20"))
    End Sub

    <TestMethod>
    Public Sub PreciosConIsvIncluido_LoDiceAntesDelSubtotal()
        Dim t As DatosTicket = Venta()
        t.PreciosConIsv = True
        Dim textos As List(Of String) = TextosDe(t)
        Dim i As Integer = textos.IndexOf("Precios con ISV incluido")
        Assert.IsTrue(i >= 0)
        StringAssert.StartsWith(textos(i + 1), "Subtotal:")
        t.PreciosConIsv = False
        Assert.IsFalse(TextosDe(t).Contains("Precios con ISV incluido"))
    End Sub

    <TestMethod>
    Public Sub PagoMixto_CadaFormaConSuMontoYElCambioSaleDelEfectivo()
        Dim t As DatosTicket = Venta()
        t.MetodoPago = "Mixto"
        t.Cambio = 10D
        t.Pagos.Add(New PagoVenta("Tarjeta", 100D, "1234"))
        t.Pagos.Add(New PagoVenta("Efectivo", 50D))
        Dim textos As List(Of String) = TextosDe(t)
        CollectionAssert.Contains(textos, "Formas de pago:")
        CollectionAssert.Contains(textos, Dos("  Tarjeta 1234", "L 100.00"))
        CollectionAssert.Contains(textos, Dos("  Efectivo", "L 60.00"))     ' lo que entregó el cliente
        CollectionAssert.Contains(textos, Dos("Cambio:", "L 10.00"))
        Assert.IsFalse(textos.Any(Function(x) x.StartsWith("Recibido:", StringComparison.Ordinal)))
    End Sub

    <TestMethod>
    Public Sub PagoMixtoSinEfectivo_NoHayCambio()
        Dim t As DatosTicket = Venta()
        t.MetodoPago = "Mixto"
        t.Pagos.Add(New PagoVenta("Tarjeta", 10000D))
        t.Pagos.Add(New PagoVenta("Transferencia", 8800.2D, "TRF-1"))
        Dim textos As List(Of String) = TextosDe(t)
        CollectionAssert.Contains(textos, Dos("  Transferencia TRF-1", "L 8,800.20"))
        Assert.IsFalse(textos.Any(Function(x) x.StartsWith("Cambio:", StringComparison.Ordinal)))
    End Sub

    <TestMethod>
    Public Sub UnSoloPagoConReferencia_LaPoneJuntoALaForma()
        Dim t As DatosTicket = Venta()
        t.MetodoPago = "Transferencia"
        t.Pagos.Add(New PagoVenta("Transferencia", 18800.2D, "REF-99"))
        Dim textos As List(Of String) = TextosDe(t)
        CollectionAssert.Contains(textos, Dos("Forma de pago:", "Transferencia REF-99"))
        Assert.IsFalse(textos.Any(Function(x) x.StartsWith("Recibido:", StringComparison.Ordinal)))
    End Sub

    <TestMethod>
    Public Sub ClienteExoneradoSinFactura_LoDiceConSuDocumento()
        Dim t As DatosTicket = VentaMixta()
        t.ExentoDocumento = "OCE-123"
        Dim textos As List(Of String) = TextosDe(t)
        CollectionAssert.Contains(textos, Dos("Exonerado:", "L 45.00"))
        CollectionAssert.Contains(textos, "Cliente exonerado. Documento: OCE-123")
        Assert.IsFalse(textos.Any(Function(x) x.StartsWith("Exento:", StringComparison.Ordinal)))
    End Sub

    ' ------------------------------------------------------------------ factura

    <TestMethod>
    Public Sub Factura_ElImporteExentoYElExoneradoSonExcluyentes()
        Dim normal As List(Of String) = TextosDe(Factura())
        CollectionAssert.Contains(normal, Dos("Importe exento:", "L 45.00"))
        CollectionAssert.Contains(normal, Dos("Importe exonerado:", "L 0.00"))

        Dim t As DatosTicket = Factura()
        t.ExentoDocumento = " OCE-9 "
        Dim exonerada As List(Of String) = TextosDe(t)
        CollectionAssert.Contains(exonerada, Dos("Importe exento:", "L 0.00"))
        CollectionAssert.Contains(exonerada, Dos("Importe exonerado:", "L 45.00"))
        CollectionAssert.Contains(exonerada, "N° orden de compra exenta: OCE-9")
    End Sub

    <TestMethod>
    Public Sub Factura_DesglosaGravadoEIsvPorTasa()
        Dim textos As List(Of String) = TextosDe(Factura())
        CollectionAssert.Contains(textos, Dos("Gravado 15%:", "L 90.00"))
        CollectionAssert.Contains(textos, Dos("Gravado 18%:", "L 90.00"))
        CollectionAssert.Contains(textos, Dos("ISV 15%:", "L 13.50"))
        CollectionAssert.Contains(textos, Dos("ISV 18%:", "L 16.20"))
    End Sub

    <TestMethod>
    Public Sub Factura_En80mm_ElCaiVaEnUnRenglon()
        CollectionAssert.Contains(TextosDe(Factura()), "CAI: A1B2C3-D4E5F6-012345-6789AB-CDEF01-23")
    End Sub

    <TestMethod>
    Public Sub Factura_En58mm_ElCaiSeParteDespuesDeUnGuion()
        AppConfig.PapelMm = 58
        Dim textos As List(Of String) = TextosDe(Factura())
        Dim i As Integer = textos.IndexOf("CAI:")
        Assert.IsTrue(i >= 0)
        Assert.AreEqual("A1B2C3-D4E5F6-012345-6789AB-", textos(i + 1))
        Assert.AreEqual("CDEF01-23", textos(i + 2))
        StringAssert.StartsWith(textos(i + 3), "Fecha:")
    End Sub

    <TestMethod>
    Public Sub Factura_NoUsaElEncabezadoDeLaConfiguracionSinoElDelEmisor()
        ' Si después cambian el nombre del negocio, la factura guardada sigue con el del emisor.
        AppConfig.NegocioNombre = "Otro Nombre"
        Dim textos As List(Of String) = TextosDe(Factura())
        Assert.IsTrue(textos.Any(Function(x) x.Trim() = "Tienda de Prueba"))
        Assert.IsFalse(textos.Any(Function(x) x.Contains("Otro Nombre")))
        Assert.IsTrue(textos.Any(Function(x) x.Trim() = "RTN: 08011999123456"))
    End Sub

    ' ------------------------------------------------------------------ encabezado y pie

    <TestMethod>
    Public Sub Encabezado_TelefonoYRtnSoloSiEstanConfigurados()
        Assert.IsFalse(TextosDe(Venta()).Any(Function(x) x.Trim().StartsWith("Tel:", StringComparison.Ordinal)))
        AppConfig.NegocioTelefono = "2222-3333"
        AppConfig.NegocioRuc = "08011999123456"
        Dim textos As List(Of String) = TextosDe(Venta())
        CollectionAssert.Contains(textos, ImpresorTicket.Centrar("Tel: 2222-3333", AppConfig.Columnas))
        CollectionAssert.Contains(textos, ImpresorTicket.Centrar("RTN: 08011999123456", AppConfig.Columnas))
    End Sub

    <TestMethod>
    Public Sub ElNombreDelNegocio_VaPrimeroEnLetraDobleYNegrita()
        Dim r As RenglonTicket = Renglones(Venta())(0)
        Assert.AreEqual("Tienda de Prueba", r.Texto.Trim())
        Assert.IsTrue(r.Doble)
        Assert.IsTrue(r.Negrita)
        Assert.IsTrue(r.Texto.Length <= AppConfig.Columnas \ 2)
    End Sub

    <TestMethod>
    Public Sub ElMensajeFinal_CentradoEnNegritaDespuesDeUnRenglonEnBlanco()
        Dim r As List(Of RenglonTicket) = Renglones(Venta())
        Assert.AreEqual("Gracias por su compra", r(r.Count - 1).Texto.Trim())
        Assert.IsTrue(r(r.Count - 1).Negrita)
        Assert.AreEqual("", r(r.Count - 2).Texto)
    End Sub

    ' ------------------------------------------------------------------ etiqueta y ticket de prueba

    <TestMethod>
    Public Sub Etiqueta_DescripcionPrecioDobleYCodigoDeBarras()
        Dim r As List(Of RenglonTicket) = ImpresorTicket.ComponerEtiqueta("Arroz Progreso 1 lb", 19.9D, "7501234567893")
        Assert.AreEqual(3, r.Count)
        Assert.AreEqual("Arroz Progreso 1 lb", r(0).Texto.Trim())
        Assert.IsTrue(r(0).Negrita)
        Assert.AreEqual(ImpresorTicket.Centrar("L 19.90", 24), r(1).Texto)
        Assert.IsTrue(r(1).Doble)
        Assert.AreEqual("7501234567893", r(2).CodigoBarras)
    End Sub

    <TestMethod>
    Public Sub Etiqueta_UnaDescripcionLargaSeEnvuelveAlAnchoDel58mm()
        AppConfig.PapelMm = 58
        Dim r As List(Of RenglonTicket) = ImpresorTicket.ComponerEtiqueta(
            "Aceite vegetal de soya para cocinar marca de la casa botella de 1 litro", 120D, "123")
        Dim descripcion As List(Of RenglonTicket) = r.TakeWhile(Function(x) Not x.Doble AndAlso x.CodigoBarras Is Nothing).ToList()
        Assert.IsTrue(descripcion.Count >= 2)
        Assert.IsTrue(descripcion.All(Function(x) x.Texto.Length <= 32))
    End Sub

    <DataTestMethod>
    <DataRow(58, 32)>
    <DataRow(80, 48)>
    Public Sub TicketDePrueba_DiceElPapelYTraeUnaReglaDelAncho(papel As Integer, columnas As Integer)
        AppConfig.PapelMm = papel
        Dim r As List(Of RenglonTicket) = ImpresorTicket.ComponerPrueba().Where(Function(x) Not x.EsLogo).ToList()
        CollectionAssert.Contains(r.Select(Function(x) x.Texto).ToList(), "Papel: " & papel & " mm (" & columnas & " columnas)")
        Dim regla As RenglonTicket = r.Single(Function(x) x.Texto.StartsWith("1234567890", StringComparison.Ordinal))
        Assert.AreEqual(columnas, regla.Texto.Length)
        StringAssert.EndsWith(regla.Texto, "1234567890")
        Assert.AreEqual("PRUEBA-123", r(r.Count - 1).CodigoBarras)
    End Sub

    ' ------------------------------------------------------------------ ESC/POS

    Private Shared ReadOnly Inicio As Byte() = {&H1B, &H40, &H1B, &H74, 2}
    Private Shared ReadOnly Final As Byte() = {&H1B, &H45, 0, &H1D, &H21, 0, &H1B, &H64, 4}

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

    <TestMethod>
    Public Sub EscPos_SinRenglones_ReiniciaEligePc850YAvanza()
        CollectionAssert.AreEqual(Inicio.Concat(Final).ToArray(), ImpresorTicket.BytesEscPos(New List(Of RenglonTicket)(), False, False))
    End Sub

    <TestMethod>
    Public Sub EscPos_ConCorte_TerminaEnCorteParcial()
        Dim b As Byte() = ImpresorTicket.BytesEscPos(New List(Of RenglonTicket)(), True, False)
        Assert.AreEqual(Inicio.Length + Final.Length + 4, b.Length)
        CollectionAssert.AreEqual(New Byte() {&H1D, &H56, 66, 0}, b.Skip(b.Length - 4).ToArray())
    End Sub

    <TestMethod>
    Public Sub EscPos_ConCajon_MandaElPulsoAntesDeImprimir()
        Dim b As Byte() = ImpresorTicket.BytesEscPos(New List(Of RenglonTicket) From {New RenglonTicket("x")}, False, True)
        CollectionAssert.AreEqual(New Byte() {&H1B, &H70, 0, 25, 250}, b.Skip(Inicio.Length).Take(5).ToArray())
    End Sub

    <TestMethod>
    Public Sub EscPos_NegritaYDobleSeEncienden_PorRenglon()
        Dim r As New List(Of RenglonTicket) From {New RenglonTicket("A", True, False), New RenglonTicket("B", False, True)}
        Dim b As Byte() = ImpresorTicket.BytesEscPos(r, False, False)
        CollectionAssert.AreEqual(New Byte() {&H1B, &H45, 1, &H1D, &H21, 0, &H41, &HA, &H1B, &H45, 0, &H1D, &H21, &H11, &H42, &HA},
                                  b.Skip(Inicio.Length).Take(16).ToArray())
    End Sub

    <DataTestMethod>
    <DataRow("á", &HA0)>
    <DataRow("é", &H82)>
    <DataRow("í", &HA1)>
    <DataRow("ó", &HA2)>
    <DataRow("ú", &HA3)>
    <DataRow("ñ", &HA4)>
    <DataRow("Ñ", &HA5)>
    <DataRow("ü", &H81)>
    <DataRow("¿", &HA8)>
    <DataRow("¡", &HAD)>
    <DataRow("°", &HF8)>
    Public Sub EscPos_LosAcentosVanEnPc850(letra As String, codigo As Integer)
        ' "N°", "Artículos" y "¡Exíjala!" salen en cada ticket: con otra tabla se imprimen mal.
        Dim b As Byte() = ImpresorTicket.BytesEscPos(New List(Of RenglonTicket) From {New RenglonTicket(letra)}, False, False)
        CollectionAssert.AreEqual(New Byte() {&H1D, &H21, 0, CByte(codigo), &HA}, b.Skip(Inicio.Length + 3).Take(5).ToArray())
    End Sub

    Private Shared Function Barras(codigo As String) As RenglonTicket
        Return New RenglonTicket("") With {.CodigoBarras = codigo}
    End Function

    <TestMethod>
    Public Sub EscPos_CodigoDeBarras_Code128ConjuntoB()
        Dim b As Byte() = ImpresorTicket.BytesEscPos(New List(Of RenglonTicket) From {Barras("ABC")}, False, False)
        Assert.IsTrue(IndiceDe(b, New Byte() {&H1D, &H6B, 73, 5, &H7B, &H42, &H41, &H42, &H43, &HA}) > 0)
        Assert.IsTrue(IndiceDe(b, New Byte() {&H1B, &H61, 1}) > 0, "centrado")
    End Sub

    <TestMethod>
    Public Sub EscPos_CodigoDeBarras_QuitaLoQueNoEsAsciiImprimible()
        Dim b As Byte() = ImpresorTicket.BytesEscPos(New List(Of RenglonTicket) From {Barras("Ñ-12" & vbTab)}, False, False)
        Assert.IsTrue(IndiceDe(b, New Byte() {&H1D, &H6B, 73, 5, &H7B, &H42, &H2D, &H31, &H32, &HA}) > 0)
    End Sub

    <DataTestMethod>
    <DataRow(0, False)>
    <DataRow(1, True)>
    <DataRow(40, True)>
    <DataRow(41, False)>
    Public Sub EscPos_CodigoDeBarras_DeUnoACuarentaCaracteres(largo As Integer, seImprime As Boolean)
        Dim b As Byte() = ImpresorTicket.BytesEscPos(New List(Of RenglonTicket) From {Barras(New String("7"c, largo))}, False, False)
        Assert.AreEqual(seImprime, IndiceDe(b, New Byte() {&H1D, &H6B, 73}) >= 0)
        If seImprime Then Assert.IsTrue(IndiceDe(b, New Byte() {&H1D, &H6B, 73, CByte(largo + 2)}) >= 0)
    End Sub

    <TestMethod>
    Public Sub EscPos_CodigoDeBarrasSoloConAcentos_NoSeImprime()
        Dim b As Byte() = ImpresorTicket.BytesEscPos(New List(Of RenglonTicket) From {Barras("ÑÁÉ")}, False, False)
        Assert.AreEqual(-1, IndiceDe(b, New Byte() {&H1D, &H6B}))
    End Sub

    <DataTestMethod>
    <DataRow(80, 300, 50, 344)>
    <DataRow(58, 300, 50, 224)>
    <DataRow(80, 100, 100, 200)>
    <DataRow(80, 100, 58, 344)>
    <DataRow(80, 1, 1000, 8)>
    Public Sub AnchoDelLogo_MultiploDe8SinPasarDe200DeAlto(papel As Integer, ancho As Integer, alto As Integer, esperado As Integer)
        ' 60 % del papel (576 o 384 puntos), y más angosto si el logo es alto.
        AppConfig.PapelMm = papel
        Using img As New Bitmap(ancho, alto)
            Dim puntos As Integer = ImpresorTicket.AnchoLogoPuntos(img)
            Assert.AreEqual(esperado, puntos)
            Assert.AreEqual(0, puntos Mod 8)
        End Using
    End Sub

    ' ------------------------------------------------------------------ PDF

    <DataTestMethod>
    <DataRow("(a)", "\(a\)")>
    <DataRow("c:\x", "c:\\x")>
    <DataRow("ñandú ÁÉÍÓÚ", "ñandú ÁÉÍÓÚ")>
    <DataRow("€ 5", "€ 5")>
    <DataRow("Ω", "?")>
    <DataRow("✓ listo", "? listo")>
    <DataRow("a" & vbTab & "b" & vbLf & "c", "a b c")>
    <DataRow("L 1,234.50", "L 1,234.50")>
    <DataRow("", "")>
    Public Sub Pdf_EscaparTextoParaWindows1252(texto As String, esperado As String)
        Assert.AreEqual(esperado, Pdf.Escapar(texto))
    End Sub

    <DataTestMethod>
    <DataRow("", 10.0, 0.0)>
    <DataRow(" ", 10.0, 2.78)>
    <DataRow("A", 10.0, 6.67)>
    <DataRow("i", 1000.0, 222.0)>
    <DataRow("W", 12.0, 11.328)>
    <DataRow("Hola", 10.0, 20.56)>
    <DataRow("á", 10.0, 5.56)>
    <DataRow("Ω", 10.0, 6.0)>
    Public Sub Pdf_AnchoDeTextoConLasMedidasDeHelvetica(texto As String, tamano As Double, esperado As Double)
        Assert.AreEqual(esperado, CDbl(Pdf.AnchoTexto(texto, CSng(tamano))), 0.001)
    End Sub

    <TestMethod>
    Public Sub Pdf_AnchoDeTexto_LaNegritaEsUn6PorCientoMasAncha()
        Assert.AreEqual(6.67 * 1.06, CDbl(Pdf.AnchoTexto("A", 10.0F, True)), 0.001)
        Assert.AreEqual(0.0, CDbl(Pdf.AnchoTexto(Nothing, 10.0F)), 0.001)
    End Sub

    <TestMethod>
    Public Sub Pdf_TextoDeCelda_DineroConComaDeMilesAunqueWindowsUseOtraCultura()
        Threading.Thread.CurrentThread.CurrentCulture = New CultureInfo("de-DE")
        Assert.AreEqual("1,234.50", Pdf.TextoCelda(1234.5D))
        Assert.AreEqual("1,234.57", Pdf.TextoCelda(1234.567R))
        Assert.AreEqual("-0.50", Pdf.TextoCelda(-0.5D))
    End Sub

    <TestMethod>
    Public Sub Pdf_TextoDeCelda_FechaSinHoraSiEsMedianoche()
        Assert.AreEqual("17/12/2026", Pdf.TextoCelda(New DateTime(2026, 12, 17)))
        Assert.AreEqual("17/12/2026 10:05", Pdf.TextoCelda(New DateTime(2026, 12, 17, 10, 5, 0)))
    End Sub

    <TestMethod>
    Public Sub Pdf_TextoDeCelda_SiNoYVacios()
        Assert.AreEqual("Sí", Pdf.TextoCelda(True))
        Assert.AreEqual("No", Pdf.TextoCelda(False))
        Assert.AreEqual("", Pdf.TextoCelda(Nothing))
        Assert.AreEqual("", Pdf.TextoCelda(DBNull.Value))
        Assert.AreEqual("42", Pdf.TextoCelda(42))
    End Sub

    <TestMethod>
    Public Sub Pdf_TextoDeCelda_SinSaltosDeLinea()
        Assert.AreEqual("Calle 1  Casa 2", Pdf.TextoCelda("Calle 1" & vbCrLf & "Casa 2"))
    End Sub

    ' ------------------------------------------------------------------ dónde se guarda cada PDF

    <DataTestMethod>
    <DataRow("", "Tickets", "Ticket", "")>
    <DataRow("DEVOLUCIÓN|Devolución N°: 000012", "Devoluciones", "Devolución", "000012")>
    <DataRow("CORTE PARCIAL|Turno N°: 7", "Cortes de caja", "Corte parcial", "7")>
    <DataRow("FACTURA|NOTA DE CRÉDITO|N° 000-001-06-00000009", "Notas de crédito", "Nota de crédito", "000-001-06-00000009")>
    <DataRow("Factura: 000-001-01-00000001", "Tickets", "Ticket", "")>
    <DataRow("FACTURA|N° 000-001-", "Facturas", "Factura", "000-001")>
    <DataRow("  COTIZACIÓN  |Válida por 15 días", "Cotizaciones", "Cotización", "")>
    Public Sub Clasificar_TipoNombreYNumeroDelDocumento(renglones As String, tipo As String, nombre As String, numero As String)
        Dim r As List(Of RenglonTicket) = If(renglones = "", New List(Of RenglonTicket)(),
                                              renglones.Split("|"c).Select(Function(s) New RenglonTicket(s)).ToList())
        Dim c As Documentos.Clase = Documentos.Clasificar(r)
        Assert.AreEqual(tipo, c.Tipo)
        Assert.AreEqual(nombre, c.Nombre)
        Assert.AreEqual(numero, c.Numero)
    End Sub

    <TestMethod>
    Public Sub Clasificar_ElLogoNoCuenta()
        Dim r As New List(Of RenglonTicket) From {New RenglonTicket("FACTURA") With {.EsLogo = True}, New RenglonTicket("Ticket N°: 000005")}
        Dim c As Documentos.Clase = Documentos.Clasificar(r)
        Assert.AreEqual("Ticket", c.Nombre)
        Assert.AreEqual("000005", c.Numero)
    End Sub

    <TestMethod>
    Public Sub RutaLibre_NuncaPisaUnArchivoQueYaExiste()
        Dim carpeta As String = Path.Combine(Path.GetTempPath(), "prueba_docs_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(carpeta)
        Try
            Assert.AreEqual(Path.Combine(carpeta, "Reporte.pdf"), Documentos.RutaLibre(carpeta, "Reporte", ".pdf"))
            File.WriteAllText(Path.Combine(carpeta, "Reporte.pdf"), "")
            File.WriteAllText(Path.Combine(carpeta, "Reporte (2).pdf"), "")
            File.WriteAllText(Path.Combine(carpeta, "Otro.xlsx"), "")
            Assert.AreEqual(Path.Combine(carpeta, "Reporte (3).pdf"), Documentos.RutaLibre(carpeta, "Reporte", ".pdf"))
            Assert.AreEqual(Path.Combine(carpeta, "Reporte.xlsx"), Documentos.RutaLibre(carpeta, "Reporte", ".xlsx"))
            Assert.AreEqual(Path.Combine(carpeta, "Otro.pdf"), Documentos.RutaLibre(carpeta, "Otro", ".pdf"))
            Assert.AreEqual(Path.Combine(carpeta, "Ventas 01-12.pdf"), Documentos.RutaLibre(carpeta, "Ventas 01/12", ".pdf"))
        Finally
            Directory.Delete(carpeta, True)
        End Try
    End Sub

    <TestMethod>
    Public Sub Carpeta_TipoYMesDentroDeLaCarpetaDeLasPruebas()
        Dim c As String = Documentos.Carpeta("Notas: crédito", New DateTime(2027, 1, 5))
        Assert.AreEqual(Path.Combine(Documentos.CarpetaBase, "Notas- crédito", "2027-01"), c)
        Assert.IsTrue(Directory.Exists(c))
        Assert.IsFalse(c.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), StringComparison.OrdinalIgnoreCase))
    End Sub

    ' ------------------------------------------------------------------ arqueo de caja

    <TestMethod>
    Public Sub Arqueo_ElEsperadoRestaLasDevolucionesEnEfectivo()
        Dim r As New ResumenTurno() With {.MontoInicial = 500D, .VentasEfectivo = 1200D, .Entradas = 100D, .Salidas = 300D,
                                          .Devoluciones = 50D, .VentasCredito = 999D, .VentasApartado = 400D}
        Assert.AreEqual(1450D, r.Esperado)
    End Sub

    <TestMethod>
    Public Sub Arqueo_TotalDeVentasIncluyeCreditoYApartados()
        Dim r As New ResumenTurno() With {.VentasEfectivo = 1D, .VentasTarjeta = 2D, .VentasTransferencia = 4D, .VentasCredito = 8D, .VentasApartado = 16D}
        Assert.AreEqual(31D, r.TotalVentas)
    End Sub

    <DataTestMethod>
    <DataRow("", "", "0")>
    <DataRow("1500", "500", "1000")>
    <DataRow("300", "500", "0")>
    <DataRow("1500", "", "1500")>
    <DataRow("1500", "0", "1500")>
    Public Sub Arqueo_SeRetiraLoContadoMenosElFondoQueQueda(contado As String, fondo As String, esperado As String)
        Dim r As New ResumenTurno() With {
            .Contado = If(contado = "", CType(Nothing, Decimal?), D(contado)),
            .FondoSiguiente = If(fondo = "", CType(Nothing, Decimal?), D(fondo))}
        Assert.AreEqual(D(esperado), r.Retiro)
    End Sub

    <TestMethod>
    Public Sub Conteo_SumaYDejaElDetalleDeMayorAMenor()
        Dim texto As String = Nothing
        Dim total As Decimal = Caja.SumarConteo(New Dictionary(Of Decimal, Integer) From {{100D, 3}, {500D, 2}, {20D, 0}}, texto)
        Assert.AreEqual(1300D, total)
        Assert.AreEqual("500x2; 100x3", texto)
    End Sub

    <TestMethod>
    Public Sub Conteo_MonedasConDecimalesConPunto()
        Dim texto As String = Nothing
        Assert.AreEqual(1.9D, Caja.SumarConteo(New Dictionary(Of Decimal, Integer) From {{0.1D, 4}, {0.5D, 3}}, texto))
        Assert.AreEqual("0.5x3; 0.1x4", texto)
    End Sub

    <TestMethod>
    Public Sub Conteo_Vacio_EsCero()
        Dim texto As String = "x"
        Assert.AreEqual(0D, Caja.SumarConteo(New Dictionary(Of Decimal, Integer)(), texto))
        Assert.AreEqual("", texto)
    End Sub

    <TestMethod>
    Public Sub Conteo_UnaCantidadNegativa_NoSeAcepta()
        Dim texto As String = Nothing
        Assert.ThrowsException(Of ArgumentException)(Function() Caja.SumarConteo(New Dictionary(Of Decimal, Integer) From {{100D, -1}}, texto))
    End Sub

    <TestMethod>
    Public Sub Apartado_ElSaldoEsLoQueFaltaPagar()
        Assert.AreEqual(650D, New Apartado() With {.Total = 1000D, .Pagado = 350D}.Saldo)
    End Sub

End Class
