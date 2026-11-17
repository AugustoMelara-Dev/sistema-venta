Imports Microsoft.VisualStudio.TestTools.UnitTesting
Imports Proyecto_Sistema_de_Venta

''' <summary>Cálculo de subtotal, descuento, impuesto, total y cambio.</summary>
<TestClass>
Public Class PruebasTotales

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
    Public Sub Cambio_NuncaEsNegativo()
        Assert.AreEqual(0D, TotalesVenta.Cambio(100D, 115D))
    End Sub

End Class
