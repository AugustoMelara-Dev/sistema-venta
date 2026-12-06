Imports Microsoft.VisualStudio.TestTools.UnitTesting
Imports Proyecto_Sistema_de_Venta

''' <summary>Cálculo de subtotal, descuento, impuesto, total y cambio.</summary>
<TestClass>
Public Class PruebasTotales

    ' ------------------------------------------------------------------ ISV por tipo

    Private Shared Function LineaDe(impuesto As String, precio As Decimal) As LineaVenta
        Return New LineaVenta() With {.Codigo = "X", .Descripcion = "Producto", .Cantidad = 1, .Precio = precio, .Impuesto = impuesto}
    End Function

    <TestMethod>
    Public Sub TasasMixtasConDescuento_DesglosaCadaTipo()
        Dim t = TotalesVenta.Calcular({LineaDe(Impuestos.General, 100D), LineaDe(Impuestos.Especial, 100D), LineaDe(Impuestos.Exento, 50D)},
                                      10D, 15D, 18D)
        Assert.AreEqual(250D, t.Subtotal)
        Assert.AreEqual(25D, t.Descuento)
        Assert.AreEqual(90D, t.BaseGeneral)
        Assert.AreEqual(90D, t.BaseEspecial)
        Assert.AreEqual(45D, t.BaseExenta)
        Assert.AreEqual(13.5D, t.ImpuestoGeneral)
        Assert.AreEqual(16.2D, t.ImpuestoEspecial)
        Assert.AreEqual(29.7D, t.Impuesto)
        Assert.AreEqual(254.7D, t.Total)
    End Sub

    <TestMethod>
    Public Sub ElDescuentoRepartido_SumaExactamenteElDescuento()
        ' Tres tipos con importes que no se dividen exacto: las partes deben sumar el descuento.
        Dim t = TotalesVenta.Calcular({LineaDe(Impuestos.General, 33.33D), LineaDe(Impuestos.Especial, 33.33D), LineaDe(Impuestos.Exento, 33.34D)},
                                      7.5D, 15D, 18D)
        Assert.AreEqual(t.Subtotal - t.Descuento, t.BaseGeneral + t.BaseEspecial + t.BaseExenta)
        Assert.AreEqual(t.Subtotal - t.Descuento + t.Impuesto, t.Total)
    End Sub

    <TestMethod>
    Public Sub ElDescuentoRepartido_NuncaDejaUnaParteNegativa()
        ' 0.04 + 0.04 + 0.01 al 15 %: antes el exento recibía -0.01 y su base subía a 0.02.
        Dim t = TotalesVenta.Calcular({LineaDe(Impuestos.General, 0.04D), LineaDe(Impuestos.Especial, 0.04D), LineaDe(Impuestos.Exento, 0.01D)},
                                      15D, 15D, 18D)
        Assert.AreEqual(0.01D, t.Descuento)
        Assert.IsTrue(t.BaseGeneral <= 0.04D AndAlso t.BaseEspecial <= 0.04D AndAlso t.BaseExenta <= 0.01D)
        Assert.IsTrue(t.BaseGeneral >= 0D AndAlso t.BaseEspecial >= 0D AndAlso t.BaseExenta >= 0D)
        Assert.AreEqual(t.Subtotal - t.Descuento, t.BaseGeneral + t.BaseEspecial + t.BaseExenta)
    End Sub

    <TestMethod>
    Public Sub ElDescuentoRepartido_CadaParteEntreCeroYSuImporte_ConMuchasCombinaciones()
        ' Barrido de importes y porcentajes: ninguna base sale negativa ni mayor que su importe.
        For Each g As Decimal In {0D, 0.01D, 0.04D, 0.33D, 1.07D, 99.99D}
            For Each e As Decimal In {0D, 0.01D, 0.05D, 2.5D, 33.34D}
                For Each x As Decimal In {0D, 0.01D, 0.02D, 7.77D}
                    For Each p As Decimal In {1D, 7.5D, 15D, 33.33D, 50D, 99D, 100D}
                        Dim lineas As New List(Of LineaVenta)()
                        If g > 0 Then lineas.Add(LineaDe(Impuestos.General, g))
                        If e > 0 Then lineas.Add(LineaDe(Impuestos.Especial, e))
                        If x > 0 Then lineas.Add(LineaDe(Impuestos.Exento, x))
                        Dim t = TotalesVenta.Calcular(lineas, p, 15D, 18D)
                        Dim caso As String = g & "/" & e & "/" & x & " al " & p & "%"
                        Assert.IsTrue(t.BaseGeneral >= 0D AndAlso t.BaseGeneral <= g, "general " & caso)
                        Assert.IsTrue(t.BaseEspecial >= 0D AndAlso t.BaseEspecial <= e, "especial " & caso)
                        Assert.IsTrue(t.BaseExenta >= 0D AndAlso t.BaseExenta <= x, "exento " & caso)
                        Assert.AreEqual(t.Subtotal - t.Descuento, t.BaseGeneral + t.BaseEspecial + t.BaseExenta, caso)
                    Next
                Next
            Next
        Next
    End Sub

    <TestMethod>
    Public Sub SoloExento_NoLlevaImpuesto()
        Dim t = TotalesVenta.Calcular({LineaDe(Impuestos.Exento, 80D)}, 0D, 15D, 18D)
        Assert.AreEqual(0D, t.Impuesto)
        Assert.AreEqual(80D, t.Total)
        Assert.AreEqual(80D, t.BaseExenta)
    End Sub

    <TestMethod>
    Public Sub UnTipoDesconocido_CuentaComoGeneral()
        Assert.AreEqual(Impuestos.General, Impuestos.Normalizar("otro"))
        Assert.AreEqual(Impuestos.General, Impuestos.Normalizar(Nothing))
        Assert.AreEqual(Impuestos.Exento, Impuestos.Normalizar(" EXENTO "))
    End Sub

    ' ------------------------------------------------------------------ montos en letras

    <DataTestMethod>
    <DataRow(1.0, "UN LEMPIRA CON 00/100")>
    <DataRow(21.0, "VEINTIÚN LEMPIRAS CON 00/100")>
    <DataRow(100.0, "CIEN LEMPIRAS CON 00/100")>
    <DataRow(101.5, "CIENTO UN LEMPIRAS CON 50/100")>
    <DataRow(254.7, "DOSCIENTOS CINCUENTA Y CUATRO LEMPIRAS CON 70/100")>
    <DataRow(1000.0, "MIL LEMPIRAS CON 00/100")>
    <DataRow(15999.99, "QUINCE MIL NOVECIENTOS NOVENTA Y NUEVE LEMPIRAS CON 99/100")>
    <DataRow(1000000.0, "UN MILLÓN DE LEMPIRAS CON 00/100")>
    <DataRow(2500000.0, "DOS MILLONES QUINIENTOS MIL LEMPIRAS CON 00/100")>
    <DataRow(0.35, "CERO LEMPIRAS CON 35/100")>
    Public Sub MontoEnLetras(valor As Double, esperado As String)
        Assert.AreEqual(esperado, Letras.Monto(CDec(valor)))
    End Sub

    ' ------------------------------------------------------------------ Honduras

    <DataTestMethod>
    <DataRow("08011999123456", True)>
    <DataRow("0801-1999-123456", True)>
    <DataRow("0801199912345", False)>
    <DataRow("080119991234567", False)>
    <DataRow("", False)>
    Public Sub RtnDe14Digitos(rtn As String, valido As Boolean)
        Assert.AreEqual(valido, New FiscalHonduras().IdentificacionValida(rtn))
    End Sub

    <TestMethod>
    Public Sub NumeroDeFactura_TieneDieciseisDigitos()
        Dim n As String = Fiscal.NumeroCompleto("000", "001", "01", 15)
        Assert.AreEqual("000-001-01-00000015", n)
        Assert.AreEqual(16, n.Replace("-", "").Length)
    End Sub

    <DataTestMethod>
    <DataRow("A1B2C3-D4E5F6-012345-6789AB-CDEF01-23", True)>
    <DataRow("a1b2c3-d4e5f6-012345-6789ab-cdef01-23", True)>
    <DataRow("A1B2C3-D4E5F6-012345-6789AB-CDEF01", False)>
    <DataRow("G1B2C3-D4E5F6-012345-6789AB-CDEF01-23", False)>
    Public Sub FormatoDelCai(cai As String, valido As Boolean)
        Assert.AreEqual(valido, Fiscal.CaiValido(cai))
    End Sub

    ' ------------------------------------------------------------------ una sola tasa

    Private Shared Function Linea(cantidad As Integer, precio As Decimal) As LineaVenta
        Return New LineaVenta() With {.Codigo = "X", .Descripcion = "Producto", .Cantidad = cantidad, .Precio = precio}
    End Function

    <TestMethod>
    Public Sub SinDescuentoNiImpuesto_ElTotalEsElSubtotal()
        Dim t = TotalesVenta.Calcular({Linea(2, 150D), Linea(1, 49.5D)}, 0D, 0D)
        Assert.AreEqual(349.5D, t.Subtotal)
        Assert.AreEqual(0D, t.Descuento)
        Assert.AreEqual(0D, t.Impuesto)
        Assert.AreEqual(349.5D, t.Total)
    End Sub

    <TestMethod>
    Public Sub Impuesto15_SobreCien()
        Dim t = TotalesVenta.Calcular({Linea(1, 100D)}, 0D, 15D)
        Assert.AreEqual(15D, t.Impuesto)
        Assert.AreEqual(115D, t.Total)
    End Sub

    <TestMethod>
    Public Sub ElDescuentoSeRestaAntesDelImpuesto()
        ' 200 - 10 % = 180; 15 % de 180 = 27; total 207.
        Dim t = TotalesVenta.Calcular({Linea(2, 100D)}, 10D, 15D)
        Assert.AreEqual(200D, t.Subtotal)
        Assert.AreEqual(20D, t.Descuento)
        Assert.AreEqual(27D, t.Impuesto)
        Assert.AreEqual(207D, t.Total)
    End Sub

    <TestMethod>
    Public Sub RedondeoComercial_LaMitadSube()
        ' 15 % de 1.50 = 0.225. El redondeo bancario de Math.Round daría 0.22.
        Dim t = TotalesVenta.Calcular({Linea(1, 1.5D)}, 0D, 15D)
        Assert.AreEqual(0.23D, t.Impuesto)
        Assert.AreEqual(1.73D, t.Total)
    End Sub

    <TestMethod>
    Public Sub VariasLineas_SumaCantidadPorPrecio()
        Dim t = TotalesVenta.Calcular({Linea(3, 349D), Linea(1, 15999D), Linea(10, 149D)}, 0D, 15D)
        Assert.AreEqual(3 * 349D + 15999D + 10 * 149D, t.Subtotal)
        Assert.AreEqual(t.Subtotal - t.Descuento + t.Impuesto, t.Total)
    End Sub

    <TestMethod>
    Public Sub CarritoVacio_TodoEnCero()
        Dim t = TotalesVenta.Calcular(New List(Of LineaVenta)(), 10D, 15D)
        Assert.AreEqual(0D, t.Subtotal)
        Assert.AreEqual(0D, t.Total)
    End Sub

    <TestMethod>
    Public Sub DescuentoTotal_NoQuedaImpuesto()
        Dim t = TotalesVenta.Calcular({Linea(1, 80D)}, 100D, 15D)
        Assert.AreEqual(80D, t.Descuento)
        Assert.AreEqual(0D, t.Impuesto)
        Assert.AreEqual(0D, t.Total)
    End Sub

    <DataTestMethod>
    <DataRow(-1.0, 15.0)>
    <DataRow(101.0, 15.0)>
    <DataRow(0.0, -5.0)>
    <DataRow(0.0, 150.0)>
    Public Sub PorcentajeFueraDeRango_Falla(descuento As Double, impuesto As Double)
        Assert.ThrowsException(Of ArgumentOutOfRangeException)(
            Sub() TotalesVenta.Calcular({Linea(1, 10D)}, CDec(descuento), CDec(impuesto)))
    End Sub

    <TestMethod>
    Public Sub Cambio_EsLaDiferencia()
        Assert.AreEqual(35.5D, TotalesVenta.Cambio(500D, 464.5D))
    End Sub

    <TestMethod>
    Public Sub LosBilletesSugeridos_SonElExactoYLosRedondosSiguientes()
        CollectionAssert.AreEqual(New List(Of Decimal) From {137.5D, 140D, 150D, 200D}, TotalesVenta.BilletesSugeridos(137.5D))
        CollectionAssert.AreEqual(New List(Of Decimal) From {100D, 200D, 500D, 1000D}, TotalesVenta.BilletesSugeridos(100D))
        CollectionAssert.AreEqual(New List(Of Decimal) From {1250D, 1260D, 1300D, 1400D}, TotalesVenta.BilletesSugeridos(1250D))
        Assert.AreEqual(0, TotalesVenta.BilletesSugeridos(0D).Count)
    End Sub

    <TestMethod>
    Public Sub Cambio_NuncaEsNegativo()
        Assert.AreEqual(0D, TotalesVenta.Cambio(100D, 115D))
    End Sub

    <TestMethod>
    Public Sub UnaEtiquetaDeBascula_TraeElProductoYElPesoOElPrecio()
        ' 2 0 00123 01500 2: producto 00123 con 1.500 kg (o 15.00 de precio).
        Dim peso As LecturaBascula = Bascula.Leer("2000123015002", Bascula.ModoPeso, 5)
        Assert.AreEqual("00123", peso.Codigo)
        Assert.AreEqual(1.5D, peso.Valor)
        Assert.IsFalse(peso.EsPrecio)
        Dim precio As LecturaBascula = Bascula.Leer("2000123015002", Bascula.ModoPrecio, 5)
        Assert.AreEqual(15D, precio.Valor)
        Assert.IsTrue(precio.EsPrecio)
        ' Con 6 cifras de producto no queda marca: 2 123456 02500 2.
        Assert.AreEqual("123456", Bascula.Leer("2123456025002", Bascula.ModoPeso, 6).Codigo)
        Assert.AreEqual("3456", Bascula.Leer("2123456025002", Bascula.ModoPeso, 4).Codigo)
        ' No son etiquetas: dígito de control malo, no empieza con 2, largo distinto, sin configurar o sin peso.
        Assert.IsNull(Bascula.Leer("2000123015003", Bascula.ModoPeso, 5))
        Assert.IsNull(Bascula.Leer("7501234567893", Bascula.ModoPeso, 5))
        Assert.IsNull(Bascula.Leer("200012301500", Bascula.ModoPeso, 5))
        Assert.IsNull(Bascula.Leer("2000123015002", Bascula.ModoNinguno, 5))
        Assert.IsNull(Bascula.Leer("2000000000008", Bascula.ModoPeso, 5))
        ' Con precio, la cantidad es el precio de la etiqueta entre el precio por kilo.
        Assert.AreEqual(1.5D, Bascula.CantidadPorPrecio(60D, 40D).Value)
        Assert.AreEqual(1.235D, Bascula.CantidadPorPrecio(56.19D, 45.5D).Value)
        Assert.IsFalse(Bascula.CantidadPorPrecio(10D, 0D).HasValue)
    End Sub

    <TestMethod>
    Public Sub UnaCantidadEscrita_UsaPuntoOComaComoDecimal()
        Dim c As Decimal
        Assert.IsTrue(Cantidades.Leer("1.250", c)) : Assert.AreEqual(1.25D, c)   ' kilo y cuarto, no mil doscientos cincuenta
        Assert.IsTrue(Cantidades.Leer("1,5", c)) : Assert.AreEqual(1.5D, c)
        Assert.IsTrue(Cantidades.Leer(" 3 ", c)) : Assert.AreEqual(3D, c)
        Assert.IsFalse(Cantidades.Leer("1.2345", c))                             ' más de 3 decimales
        Assert.IsFalse(Cantidades.Leer("1.000,5", c))
        Assert.IsFalse(Cantidades.Leer("", c))
        Assert.IsFalse(Cantidades.Leer("dos", c))
        ' El importe de una línea por peso se redondea al centavo.
        Dim l As New LineaVenta() With {.Cantidad = 1.235D, .Precio = 45.5D}
        Assert.AreEqual(56.19D, l.Importe)
    End Sub

    ' ------------------------------------------------------------------ precios con ISV incluido

    <TestMethod>
    Public Sub ConIsvIncluido_ElTotalEsLoQueDiceLaEtiqueta()
        Dim lineas As New List(Of LineaVenta) From {
            LineaDe(Impuestos.General, 115D), LineaDe(Impuestos.Especial, 118D), LineaDe(Impuestos.Exento, 50D)}
        Dim t As TotalesVenta = TotalesVenta.Calcular(lineas, 0D, 15D, 18D, True)
        Assert.AreEqual(283D, t.Total)
        Assert.AreEqual(100D, t.BaseGeneral)
        Assert.AreEqual(15D, t.ImpuestoGeneral)
        Assert.AreEqual(100D, t.BaseEspecial)
        Assert.AreEqual(18D, t.ImpuestoEspecial)
        Assert.AreEqual(50D, t.BaseExenta)
        Assert.AreEqual(250D, t.Subtotal)
        Assert.AreEqual(0D, t.Descuento)
        ' Con 10 % de descuento: se paga el 90 % de la etiqueta y el desglose sigue cuadrando.
        Dim d As TotalesVenta = TotalesVenta.Calcular(lineas, 10D, 15D, 18D, True)
        Assert.AreEqual(254.7D, d.Total)
        Assert.AreEqual(90D, d.BaseGeneral)
        Assert.AreEqual(13.5D, d.ImpuestoGeneral)
        Assert.AreEqual(90D, d.BaseEspecial)
        Assert.AreEqual(16.2D, d.ImpuestoEspecial)
        Assert.AreEqual(45D, d.BaseExenta)
        Assert.AreEqual(25D, d.Descuento)
        Assert.AreEqual(d.Total, d.Subtotal - d.Descuento + d.Impuesto)
    End Sub

    <TestMethod>
    Public Sub ConIsvIncluido_NuncaSeCobraUnCentavoDeMas()
        ' Para cualquier precio y cantidad, el total es exactamente la suma de las etiquetas
        ' (menos el descuento) y base + ISV = lo pagado en cada tasa.
        For centavos As Integer = 1 To 3000 Step 7
            For Each cantidad As Integer In {1, 3, 10, 37}
                For Each desc As Decimal In {0D, 5D, 12.5D}
                    Dim precio As Decimal = centavos / 100D
                    Dim l As New LineaVenta() With {.Codigo = "X", .Descripcion = "P", .Cantidad = cantidad, .Precio = precio, .Impuesto = Impuestos.General}
                    Dim t As TotalesVenta = TotalesVenta.Calcular({l}, desc, 15D, 18D, True)
                    Dim etiqueta As Decimal = l.Importe
                    Assert.AreEqual(etiqueta - TotalesVenta.Redondear(etiqueta * desc / 100D), t.Total, "precio " & precio & " x" & cantidad & " desc " & desc)
                    Assert.AreEqual(t.Total, t.BaseGeneral + t.ImpuestoGeneral)
                    Assert.AreEqual(t.Total, t.Subtotal - t.Descuento + t.Impuesto)
                    Assert.IsTrue(t.Descuento >= 0D AndAlso t.ImpuestoGeneral >= 0D)
                Next
            Next
        Next
        Assert.AreEqual(86.96D, TotalesVenta.SinIsv(100D, 15D))
        Assert.AreEqual(50D, TotalesVenta.PrecioSinIsv(50D, Impuestos.Exento, 15D, 18D))
        Assert.AreEqual(100D, TotalesVenta.PrecioSinIsv(118D, Impuestos.Especial, 15D, 18D))
    End Sub

End Class
