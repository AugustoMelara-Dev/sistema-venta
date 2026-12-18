Imports System.Globalization
Imports Microsoft.VisualStudio.TestTools.UnitTesting
Imports Proyecto_Sistema_de_Venta

''' <summary>
''' Cálculos de dinero sin base de datos: redondeo comercial, ISV del 15 % y del 18 %, precios con
''' ISV incluido, reparto del descuento, billetes sugeridos, cambio, montos en letras, costo
''' promedio, listas de precio y precio por mayoreo.
''' Los montos van como texto en los DataRow para que no pasen por Double.
''' </summary>
<TestClass>
Public Class PruebasCalculos

    Private Shared Function D(texto As String) As Decimal
        Return Decimal.Parse(texto, NumberStyles.Number Or NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture)
    End Function

    Private Shared Function Lista(texto As String) As List(Of Decimal)
        If texto = "" Then Return New List(Of Decimal)()
        Return texto.Split(";"c).Select(Function(s) D(s)).ToList()
    End Function

    Private Shared Function Linea(tipo As String, precio As Decimal, Optional cantidad As Decimal = 1D) As LineaVenta
        Return New LineaVenta() With {.Codigo = "X", .Descripcion = "Producto", .Cantidad = cantidad, .Precio = precio, .Impuesto = tipo}
    End Function

    ' ------------------------------------------------------------------ redondeo

    <DataTestMethod>
    <DataRow("0.005", "0.01")>
    <DataRow("0.015", "0.02")>
    <DataRow("0.025", "0.03")>
    <DataRow("0.125", "0.13")>
    <DataRow("2.675", "2.68")>
    <DataRow("-0.005", "-0.01")>
    <DataRow("-2.675", "-2.68")>
    <DataRow("1.004", "1.00")>
    <DataRow("1.0049999", "1.00")>
    <DataRow("9.995", "10.00")>
    <DataRow("0", "0")>
    <DataRow("123456789.125", "123456789.13")>
    Public Sub Redondear_LaMitadSiempreSeAlejaDelCero(valor As String, esperado As String)
        ' El redondeo bancario daría 0.02 para 0.025 y 0.12 para 0.125: un cliente espera 0.03 y 0.13.
        Assert.AreEqual(D(esperado), TotalesVenta.Redondear(D(valor)))
    End Sub

    ' ------------------------------------------------------------------ ISV incluido en el precio

    <DataTestMethod>
    <DataRow("115", "15", "100")>
    <DataRow("118", "18", "100")>
    <DataRow("100", "15", "86.96")>
    <DataRow("1", "15", "0.87")>
    <DataRow("0.01", "15", "0.01")>
    <DataRow("0", "15", "0")>
    <DataRow("100", "0", "100")>
    <DataRow("230", "15", "200")>
    <DataRow("50", "18", "42.37")>
    <DataRow("11.5", "15", "10")>
    <DataRow("-115", "15", "-100")>
    Public Sub SinIsv_SacaLaBaseDeUnMontoConIsv(monto As String, tasa As String, esperado As String)
        Assert.AreEqual(D(esperado), TotalesVenta.SinIsv(D(monto), D(tasa)))
    End Sub

    <DataTestMethod>
    <DataRow("general", "115", "100")>
    <DataRow("GENERAL ", "115", "100")>
    <DataRow("especial", "118", "100")>
    <DataRow(" Especial", "59", "50")>
    <DataRow("exento", "115", "115")>
    <DataRow("EXENTO", "0.99", "0.99")>
    <DataRow("", "115", "100")>
    <DataRow("alcohol", "118", "102.61")>
    Public Sub PrecioSinIsv_UsaLaTasaDeSuTipo(tipo As String, precio As String, esperado As String)
        ' Un tipo desconocido cuenta como general (15 %): 118 / 1.15 = 102.61.
        Assert.AreEqual(D(esperado), TotalesVenta.PrecioSinIsv(D(precio), tipo, 15D, 18D))
    End Sub

    <DataTestMethod>
    <DataRow("general", "general")>
    <DataRow("Especial", "especial")>
    <DataRow(" EXENTO ", "exento")>
    <DataRow("ESPECIAL" & vbTab, "especial")>
    <DataRow("", "general")>
    <DataRow("exenta", "general")>
    <DataRow("isv18", "general")>
    Public Sub Impuestos_NormalizarDevuelveUnTipoValido(tipo As String, esperado As String)
        Assert.AreEqual(esperado, Impuestos.Normalizar(tipo))
    End Sub

    <TestMethod>
    Public Sub Impuestos_NormalizarSinTipo_EsGeneral()
        Assert.AreEqual(Impuestos.General, Impuestos.Normalizar(Nothing))
    End Sub

    ' ------------------------------------------------------------------ totales con una sola tasa

    <DataTestMethod>
    <DataRow("99.99", "3", "0", "15", "299.97", "0", "45.00", "344.97")>
    <DataRow("0.01", "1", "0", "15", "0.01", "0", "0.00", "0.01")>
    <DataRow("0.03", "1", "0", "15", "0.03", "0", "0.00", "0.03")>
    <DataRow("0.04", "1", "0", "15", "0.04", "0", "0.01", "0.05")>
    <DataRow("0.1", "3", "0", "15", "0.30", "0", "0.05", "0.35")>
    <DataRow("33.33", "1", "10", "15", "33.33", "3.33", "4.50", "34.50")>
    <DataRow("45.5", "1.5", "0", "15", "68.25", "0", "10.24", "78.49")>
    <DataRow("100", "1", "100", "15", "100", "100", "0", "0")>
    <DataRow("200", "1", "12.5", "18", "200", "25", "31.50", "206.50")>
    <DataRow("19.99", "7", "5", "15", "139.93", "7.00", "19.94", "152.87")>
    Public Sub Calcular_UnaTasa_SubtotalDescuentoImpuestoYTotal(precio As String, cantidad As String, descuento As String, tasa As String,
                                                               subtotal As String, desc As String, impuesto As String, total As String)
        Dim t As TotalesVenta = TotalesVenta.Calcular({Linea(Impuestos.General, D(precio), D(cantidad))}, D(descuento), D(tasa))
        Assert.AreEqual(D(subtotal), t.Subtotal, "subtotal")
        Assert.AreEqual(D(desc), t.Descuento, "descuento")
        Assert.AreEqual(D(impuesto), t.Impuesto, "impuesto")
        Assert.AreEqual(D(total), t.Total, "total")
        Assert.AreEqual(t.Subtotal - t.Descuento + t.Impuesto, t.Total, "el total cuadra")
    End Sub

    <TestMethod>
    Public Sub Calcular_ConLaSobrecargaDeUnaTasa_ElEspecialUsaEsaMismaTasa()
        Dim t As TotalesVenta = TotalesVenta.Calcular({Linea(Impuestos.Especial, 100D)}, 0D, 15D)
        Assert.AreEqual(15D, t.ImpuestoEspecial)
        Assert.AreEqual(0D, t.ImpuestoGeneral)
        Assert.AreEqual(115D, t.Total)
    End Sub

    <TestMethod>
    Public Sub Calcular_SinLineas_TodoEnCero()
        Dim t As TotalesVenta = TotalesVenta.Calcular(Nothing, 10D, 15D, 18D)
        Assert.AreEqual(0D, t.Subtotal)
        Assert.AreEqual(0D, t.Descuento)
        Assert.AreEqual(0D, t.Impuesto)
        Assert.AreEqual(0D, t.Total)
    End Sub

    <DataTestMethod>
    <DataRow("general", "1.00", "0.87", "0.13")>
    <DataRow("general", "100", "86.96", "13.04")>
    <DataRow("general", "0.01", "0.01", "0.00")>
    <DataRow("especial", "59", "50.00", "9.00")>
    <DataRow("especial", "1", "0.85", "0.15")>
    <DataRow("exento", "80", "80", "0")>
    Public Sub ConIsvIncluido_ElClientePagaLaEtiquetaYSeDesglosaAdentro(tipo As String, precio As String, base As String, isv As String)
        Dim t As TotalesVenta = TotalesVenta.Calcular({Linea(tipo, D(precio))}, 0D, 15D, 18D, True)
        Assert.AreEqual(D(precio), t.Total, "se cobra lo que dice la etiqueta")
        Assert.AreEqual(D(base), t.BaseGeneral + t.BaseEspecial + t.BaseExenta, "base")
        Assert.AreEqual(D(isv), t.Impuesto, "ISV")
        Assert.AreEqual(t.Total, t.Subtotal - t.Descuento + t.Impuesto)
    End Sub

    ' ------------------------------------------------------------------ reparto del descuento

    <DataTestMethod>
    <DataRow("100;0;0", "10", "10", "10;0;0")>
    <DataRow("0.04;0.04;0.01", "0.01", "15", "0.01;0;0")>
    <DataRow("50;50;0", "33.33", "33.33", "16.67;16.66;0")>
    <DataRow("10;20;30", "60", "100", "10;20;30")>
    <DataRow("0;0;0", "0", "10", "0;0;0")>
    <DataRow("0.01;0.01;0.01", "0", "10", "0;0;0")>
    <DataRow("33.33;33.33;33.34", "7.50", "7.5", "2.50;2.50;2.50")>
    Public Sub RepartirDescuento_PorCentavosYAlMayorResto(brutos As String, descuento As String, porcentaje As String, esperado As String)
        ' Cada tipo recibe su parte truncada; los centavos que faltan van al de mayor resto (y, si
        ' empatan, al primero). La suma siempre es exactamente el descuento.
        Dim partes() As Decimal = TotalesVenta.RepartirDescuento(Lista(brutos).ToArray(), D(descuento), D(porcentaje))
        CollectionAssert.AreEqual(Lista(esperado), partes.ToList())
        Assert.AreEqual(D(descuento), partes.Sum())
    End Sub

    ' ------------------------------------------------------------------ cobro en efectivo

    <DataTestMethod>
    <DataRow("0.5", 4, "0.5;20;50;100")>
    <DataRow("20", 4, "20;50;100;200")>
    <DataRow("115", 4, "115;120;150;200")>
    <DataRow("59.99", 4, "59.99;60;100;200")>
    <DataRow("1000", 4, "1000;5000")>
    <DataRow("4999.99", 4, "4999.99;5000")>
    <DataRow("6000", 4, "6000;10000")>
    <DataRow("137.5", 2, "137.5;140")>
    <DataRow("115", 1, "115")>
    <DataRow("-5", 4, "")>
    Public Sub BilletesSugeridos_ExactoYRedondosSinRepetir(total As String, cuantos As Integer, esperado As String)
        CollectionAssert.AreEqual(Lista(esperado), TotalesVenta.BilletesSugeridos(D(total), cuantos))
    End Sub

    <DataTestMethod>
    <DataRow("100", "100", "0")>
    <DataRow("0", "50", "0")>
    <DataRow("1000", "999.99", "0.01")>
    <DataRow("200.5", "0", "200.5")>
    <DataRow("-10", "5", "0")>
    <DataRow("500", "115", "385")>
    Public Sub Cambio_EsLoQueSobraYNuncaNegativo(recibido As String, total As String, esperado As String)
        Assert.AreEqual(D(esperado), TotalesVenta.Cambio(D(recibido), D(total)))
    End Sub

    ' ------------------------------------------------------------------ montos en letras

    <DataTestMethod>
    <DataRow(0L, "CERO")>
    <DataRow(1L, "UN")>
    <DataRow(9L, "NUEVE")>
    <DataRow(10L, "DIEZ")>
    <DataRow(15L, "QUINCE")>
    <DataRow(16L, "DIECISÉIS")>
    <DataRow(20L, "VEINTE")>
    <DataRow(22L, "VEINTIDÓS")>
    <DataRow(29L, "VEINTINUEVE")>
    <DataRow(30L, "TREINTA")>
    <DataRow(31L, "TREINTA Y UN")>
    <DataRow(45L, "CUARENTA Y CINCO")>
    <DataRow(99L, "NOVENTA Y NUEVE")>
    <DataRow(101L, "CIENTO UN")>
    <DataRow(110L, "CIENTO DIEZ")>
    <DataRow(116L, "CIENTO DIECISÉIS")>
    <DataRow(200L, "DOSCIENTOS")>
    <DataRow(555L, "QUINIENTOS CINCUENTA Y CINCO")>
    <DataRow(777L, "SETECIENTOS SETENTA Y SIETE")>
    <DataRow(999L, "NOVECIENTOS NOVENTA Y NUEVE")>
    <DataRow(1001L, "MIL UN")>
    <DataRow(1100L, "MIL CIEN")>
    <DataRow(2000L, "DOS MIL")>
    <DataRow(21000L, "VEINTIÚN MIL")>
    <DataRow(100000L, "CIEN MIL")>
    <DataRow(101000L, "CIENTO UN MIL")>
    <DataRow(999999L, "NOVECIENTOS NOVENTA Y NUEVE MIL NOVECIENTOS NOVENTA Y NUEVE")>
    <DataRow(1000001L, "UN MILLÓN UN")>
    <DataRow(2000000L, "DOS MILLONES")>
    <DataRow(21000000L, "VEINTIÚN MILLONES")>
    <DataRow(100000000L, "CIEN MILLONES")>
    <DataRow(1000000000L, "MIL MILLONES")>
    <DataRow(999999999999L, "NOVECIENTOS NOVENTA Y NUEVE MIL NOVECIENTOS NOVENTA Y NUEVE MILLONES NOVECIENTOS NOVENTA Y NUEVE MIL NOVECIENTOS NOVENTA Y NUEVE")>
    Public Sub Numero_EnLetrasComoEnUnaFactura(n As Long, esperado As String)
        Assert.AreEqual(esperado, Letras.Numero(n))
    End Sub

    <TestMethod>
    Public Sub Numero_NegativoNoSeEscribe()
        Assert.ThrowsException(Of ArgumentOutOfRangeException)(Function() Letras.Numero(-1L))
    End Sub

    <DataTestMethod>
    <DataRow("0", "CERO LEMPIRAS CON 00/100")>
    <DataRow("0.005", "CERO LEMPIRAS CON 01/100")>
    <DataRow("0.994", "CERO LEMPIRAS CON 99/100")>
    <DataRow("0.995", "UN LEMPIRA CON 00/100")>
    <DataRow("1.5", "UN LEMPIRA CON 50/100")>
    <DataRow("1.999", "DOS LEMPIRAS CON 00/100")>
    <DataRow("21.21", "VEINTIÚN LEMPIRAS CON 21/100")>
    <DataRow("3150.75", "TRES MIL CIENTO CINCUENTA LEMPIRAS CON 75/100")>
    <DataRow("1000000.5", "UN MILLÓN DE LEMPIRAS CON 50/100")>
    <DataRow("1000001", "UN MILLÓN UN LEMPIRAS CON 00/100")>
    <DataRow("2000000", "DOS MILLONES DE LEMPIRAS CON 00/100")>
    <DataRow("1000000000", "MIL MILLONES DE LEMPIRAS CON 00/100")>
    Public Sub Monto_RedondeaAlCentavoYConcuerdaLaMoneda(valor As String, esperado As String)
        Assert.AreEqual(esperado, Letras.Monto(D(valor)))
    End Sub

    <TestMethod>
    Public Sub Monto_NegativoNoSeEscribe()
        Assert.ThrowsException(Of ArgumentOutOfRangeException)(Function() Letras.Monto(-0.01D))
    End Sub

    ' ------------------------------------------------------------------ costo promedio ponderado

    <DataTestMethod>
    <DataRow("10", "50", "10", "70", "60")>
    <DataRow("0", "50", "5", "70", "70")>
    <DataRow("-3", "50", "5", "70", "70")>
    <DataRow("10", "0", "5", "70", "70")>
    <DataRow("3", "10", "1", "11", "10.25")>
    <DataRow("3", "10", "0", "99", "10")>
    <DataRow("1", "1", "2", "0", "0.33")>
    <DataRow("2", "10.005", "0", "0", "10.01")>
    <DataRow("0", "0", "1", "12.345", "12.35")>
    <DataRow("1.5", "40", "0.5", "48", "42")>
    Public Sub CostoPromedio_PonderaLoQueHabiaConLoQueEntra(stock As String, costo As String, cantidad As String, costoCompra As String, esperado As String)
        Assert.AreEqual(D(esperado), Compras.CostoPromedio(D(stock), D(costo), D(cantidad), D(costoCompra)))
    End Sub

    ' ------------------------------------------------------------------ listas de precio y mayoreo

    <DataTestMethod>
    <DataRow("100", "10", "90")>
    <DataRow("100", "0", "100")>
    <DataRow("100", "-5", "100")>
    <DataRow("99.99", "15", "84.99")>
    <DataRow("0.05", "50", "0.03")>
    <DataRow("100", "100", "0")>
    <DataRow("10.10", "33.33", "6.73")>
    <DataRow("1", "12.5", "0.88")>
    Public Sub ListaDePrecio_RebajaAlCentavo(precio As String, porcentaje As String, esperado As String)
        Assert.AreEqual(D(esperado), ListasPrecio.ConRebaja(D(precio), D(porcentaje)))
    End Sub

    <DataTestMethod>
    <DataRow("100", "80", 10, "9", "100")>
    <DataRow("100", "80", 10, "10", "80")>
    <DataRow("100", "80", 10, "10.5", "80")>
    <DataRow("100", "80", 10, "9.999", "100")>
    <DataRow("100", "120", 5, "10", "100")>
    <DataRow("100", "", 10, "50", "100")>
    <DataRow("100", "80", 0, "50", "100")>
    <DataRow("90", "80", 3, "3", "80")>
    Public Sub PrecioPorMayoreo_DesdeLaCantidadYNuncaMasCaro(precio As String, mayoreo As String, desde As Integer, cantidad As String, esperado As String)
        Dim m As Decimal? = If(mayoreo = "", CType(Nothing, Decimal?), D(mayoreo))
        Assert.AreEqual(D(esperado), Catalogo.PrecioPara(D(precio), m, desde, D(cantidad)))
    End Sub

End Class
