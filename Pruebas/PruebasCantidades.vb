Imports System.Globalization
Imports Microsoft.VisualStudio.TestTools.UnitTesting
Imports Proyecto_Sistema_de_Venta

''' <summary>
''' Cantidades (enteras o con hasta 3 decimales), etiquetas de báscula EAN-13 y datos fiscales del
''' SAR (número de factura, CAI y RTN). Nada de esto toca la base de datos.
''' </summary>
<TestClass>
Public Class PruebasCantidades

    Private _cultura As CultureInfo

    <TestInitialize>
    Public Sub Preparar()
        ' Formato de números de Honduras (1,234.5), igual en cualquier computadora.
        _cultura = Threading.Thread.CurrentThread.CurrentCulture
        Threading.Thread.CurrentThread.CurrentCulture = New CultureInfo("es-HN")
    End Sub

    <TestCleanup>
    Public Sub Limpiar()
        Threading.Thread.CurrentThread.CurrentCulture = _cultura
    End Sub

    Private Shared Function D(texto As String) As Decimal
        Return Decimal.Parse(texto, NumberStyles.Number Or NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture)
    End Function

    ' ------------------------------------------------------------------ cantidades

    <DataTestMethod>
    <DataRow("2", "2")>
    <DataRow("1.5", "1.5")>
    <DataRow("0.125", "0.125")>
    <DataRow("2.500", "2.5")>
    <DataRow("1234.5", "1,234.5")>
    <DataRow("1000000", "1,000,000")>
    <DataRow("0", "0")>
    <DataRow("-1.25", "-1.25")>
    Public Sub Texto_SinCerosDeMasYConMiles(cantidad As String, esperado As String)
        Assert.AreEqual(esperado, Cantidades.Texto(D(cantidad)))
    End Sub

    <DataTestMethod>
    <DataRow("1.5", "kg", "1.5 kg")>
    <DataRow("3", "", "3")>
    <DataRow("3", " lb ", "3 lb")>
    <DataRow("1250", "g", "1,250 g")>
    Public Sub ConUnidad_PoneLaUnidadSoloSiHay(cantidad As String, unidad As String, esperado As String)
        Assert.AreEqual(esperado, Cantidades.ConUnidad(D(cantidad), unidad))
    End Sub

    <TestMethod>
    Public Sub ConUnidad_SinUnidad_SoloElNumero()
        Assert.AreEqual("2", Cantidades.ConUnidad(2D, Nothing))
    End Sub

    <DataTestMethod>
    <DataRow("1.123", True)>
    <DataRow("1.1234", False)>
    <DataRow("0.0001", False)>
    <DataRow("0", True)>
    <DataRow("-1.5", True)>
    <DataRow("1000000.001", True)>
    Public Sub Valida_HastaTresDecimales(cantidad As String, valida As Boolean)
        Assert.AreEqual(valida, Cantidades.Valida(D(cantidad)))
    End Sub

    <DataTestMethod>
    <DataRow("3", True)>
    <DataRow("3.000", True)>
    <DataRow("3.001", False)>
    <DataRow("-2", True)>
    <DataRow("-2.5", False)>
    <DataRow("0", True)>
    Public Sub EsEntera_SinParteDecimal(cantidad As String, entera As Boolean)
        Assert.AreEqual(entera, Cantidades.EsEntera(D(cantidad)))
    End Sub

    <DataTestMethod>
    <DataRow("1.", "1")>
    <DataRow(".5", "0.5")>
    <DataRow("1,000", "1")>
    <DataRow("0.001", "0.001")>
    <DataRow("+2", "2")>
    <DataRow("-1.5", "-1.5")>
    Public Sub Leer_AceptaPuntoOComaComoDecimal(texto As String, esperado As String)
        ' "1,000" es un kilo con tres decimales, no mil: una cantidad no lleva separador de miles.
        Dim c As Decimal
        Assert.IsTrue(Cantidades.Leer(texto, c), texto)
        Assert.AreEqual(D(esperado), c)
    End Sub

    <DataTestMethod>
    <DataRow("1.2.3")>
    <DataRow("1,2,3")>
    <DataRow("1e3")>
    <DataRow("   ")>
    <DataRow("1 000")>
    <DataRow("$5")>
    <DataRow("0.0005")>
    Public Sub Leer_RechazaLoQueNoEsUnaCantidad(texto As String)
        Dim c As Decimal
        Assert.IsFalse(Cantidades.Leer(texto, c), texto)
    End Sub

    <TestMethod>
    Public Sub Leer_SinTexto_EsFalsoYCero()
        Dim c As Decimal = 7D
        Assert.IsFalse(Cantidades.Leer(Nothing, c))
        Assert.AreEqual(0D, c)
    End Sub

    <DataTestMethod>
    <DataRow("1.255", "10", "12.55")>
    <DataRow("0.333", "3", "1.00")>
    <DataRow("3", "33.335", "100.01")>
    <DataRow("2", "0.005", "0.01")>
    <DataRow("1", "0", "0")>
    <DataRow("0.001", "0.004", "0.00")>
    <DataRow("12", "15999.99", "191999.88")>
    Public Sub ImporteDeLinea_CantidadPorPrecioAlCentavo(cantidad As String, precio As String, esperado As String)
        Dim l As New LineaVenta() With {.Cantidad = D(cantidad), .Precio = D(precio)}
        Assert.AreEqual(D(esperado), l.Importe)
    End Sub

    ' ------------------------------------------------------------------ báscula

    <DataTestMethod>
    <DataRow("7501234567893", True)>
    <DataRow("4006381333931", True)>
    <DataRow("0000000000000", True)>
    <DataRow("2000123999999", True)>
    <DataRow("7501234567890", False)>
    <DataRow("4006381333932", False)>
    <DataRow("", False)>
    <DataRow("750123456789", False)>
    <DataRow("75012345678931", False)>
    Public Sub VerificadorEan13_PesosUnoYTres(ean As String, valido As Boolean)
        Assert.AreEqual(valido, Bascula.VerificadorValido(ean))
    End Sub

    <TestMethod>
    Public Sub VerificadorEan13_SinTexto_NoEsValido()
        Assert.IsFalse(Bascula.VerificadorValido(Nothing))
    End Sub

    <DataTestMethod>
    <DataRow("2000123999999", "peso", 5, "00123", "99.999", False)>
    <DataRow("2000123999999", "precio", 5, "00123", "999.99", True)>
    <DataRow("2000123999999", "peso", 4, "0123", "99.999", False)>
    <DataRow("2999999000017", "peso", 5, "99999", "0.001", False)>
    <DataRow("2999999000017", "precio", 5, "99999", "0.01", True)>
    <DataRow("2123456002508", "peso", 6, "123456", "0.25", False)>
    <DataRow("2000456007507", " PESO ", 5, "00456", "0.75", False)>
    <DataRow(" 2000456007507 ", "Precio", 5, "00456", "7.5", True)>
    Public Sub EtiquetaDeBascula_ProductoYGramosOCentavos(texto As String, modo As String, digitos As Integer,
                                                        codigo As String, valor As String, esPrecio As Boolean)
        Dim l As LecturaBascula = Bascula.Leer(texto, modo, digitos)
        Assert.IsNotNull(l)
        Assert.AreEqual(codigo, l.Codigo)
        Assert.AreEqual(D(valor), l.Valor)
        Assert.AreEqual(esPrecio, l.EsPrecio)
    End Sub

    <DataTestMethod>
    <DataRow("2000456007507", "peso", 3)>
    <DataRow("2000456007507", "peso", 7)>
    <DataRow("2000456007507", "kilos", 5)>
    <DataRow("2000456007508", "peso", 5)>
    <DataRow("4006381333931", "peso", 5)>
    <DataRow("20004560075A7", "peso", 5)>
    <DataRow("20004560075071", "peso", 5)>
    <DataRow("", "precio", 5)>
    <DataRow("2000000000008", "precio", 5)>
    Public Sub EtiquetaDeBascula_LoQueNoEsEtiquetaDevuelveNada(texto As String, modo As String, digitos As Integer)
        ' Cifras del producto fuera de 4 a 6, modo desconocido, verificador malo, no empieza con 2,
        ' letras, largo distinto, vacío o valor cero.
        Assert.IsNull(Bascula.Leer(texto, modo, digitos))
    End Sub

    <TestMethod>
    Public Sub EtiquetaDeBascula_SinTexto_DevuelveNada()
        Assert.IsNull(Bascula.Leer(Nothing, Bascula.ModoPeso, 5))
    End Sub

    <DataTestMethod>
    <DataRow("60", "40", "1.5")>
    <DataRow("10", "3", "3.333")>
    <DataRow("20", "3", "6.667")>
    <DataRow("0.0005", "1", "0.001")>
    <DataRow("100", "0.01", "10000")>
    Public Sub CantidadPorPrecio_ElImporteEntreElPrecioConTresDecimales(importe As String, precio As String, esperado As String)
        Dim c As Decimal? = Bascula.CantidadPorPrecio(D(importe), D(precio))
        Assert.IsTrue(c.HasValue)
        Assert.AreEqual(D(esperado), c.Value)
    End Sub

    <DataTestMethod>
    <DataRow("0.0004", "1")>
    <DataRow("0", "10")>
    <DataRow("-5", "10")>
    <DataRow("10", "-1")>
    Public Sub CantidadPorPrecio_SinCantidadPosibleDevuelveNada(importe As String, precio As String)
        Assert.IsFalse(Bascula.CantidadPorPrecio(D(importe), D(precio)).HasValue)
    End Sub

    ' ------------------------------------------------------------------ SAR: número, CAI y RTN

    <DataTestMethod>
    <DataRow("000", "001", "01", 1, "000-001-01-00000001")>
    <DataRow("001", "002", "06", 12345678, "001-002-06-12345678")>
    <DataRow("000", "001", "01", 0, "000-001-01-00000000")>
    <DataRow("010", "100", "01", 500, "010-100-01-00000500")>
    Public Sub NumeroFiscal_EstablecimientoPuntoTipoYOchoCifras(establecimiento As String, punto As String, tipo As String, correlativo As Integer, esperado As String)
        Assert.AreEqual(esperado, Fiscal.NumeroCompleto(establecimiento, punto, tipo, correlativo))
        Assert.AreEqual(19, esperado.Length)
    End Sub

    <DataTestMethod>
    <DataRow(" a1b2c3-d4e5f6-012345-6789ab-cdef01-23 ", True)>
    <DataRow("000000-000000-000000-000000-000000-00", True)>
    <DataRow("A1B2C3D4E5F6012345 6789ABCDEF0123", False)>
    <DataRow("A1B2C3-D4E5F6-012345-6789AB-CDEF01-234", False)>
    <DataRow("A1B2C3-D4E5F6-012345-6789AB-CDEF0-123", False)>
    <DataRow("A1B2C3_D4E5F6_012345_6789AB_CDEF01_23", False)>
    <DataRow("", False)>
    Public Sub Cai_SeisGruposHexadecimalesSeparadosPorGuion(cai As String, valido As Boolean)
        Assert.AreEqual(valido, Fiscal.CaiValido(cai))
    End Sub

    <TestMethod>
    Public Sub Cai_SinTexto_NoEsValido()
        Assert.IsFalse(Fiscal.CaiValido(Nothing))
    End Sub

    <DataTestMethod>
    <DataRow("0801 1999 123456", True)>
    <DataRow(" 0801-1999-123456 ", True)>
    <DataRow("0801-1999-12345A", False)>
    <DataRow("RTN08011999123456", False)>
    <DataRow("0801.1999.123456", False)>
    Public Sub Rtn_CatorceDigitosConGuionesOEspacios(rtn As String, valido As Boolean)
        Assert.AreEqual(valido, New FiscalHonduras().IdentificacionValida(rtn))
    End Sub

    <TestMethod>
    Public Sub Rtn_SinTexto_NoEsValido()
        Assert.IsFalse(New FiscalHonduras().IdentificacionValida(Nothing))
    End Sub

    <DataTestMethod>
    <DataRow("0801-1999-123456", "08011999123456")>
    <DataRow("RTN: 08 01", "0801")>
    <DataRow("abc", "")>
    <DataRow("", "")>
    Public Sub SoloDigitos_QuitaTodoLoDemas(texto As String, esperado As String)
        Assert.AreEqual(esperado, FiscalHonduras.SoloDigitos(texto))
    End Sub

    <TestMethod>
    Public Sub SoloDigitos_SinTexto_EsVacio()
        Assert.AreEqual("", FiscalHonduras.SoloDigitos(Nothing))
    End Sub

End Class
