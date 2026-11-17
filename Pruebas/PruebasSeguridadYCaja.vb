Imports Microsoft.VisualStudio.TestTools.UnitTesting
Imports Proyecto_Sistema_de_Venta

''' <summary>Cifrado de contraseñas.</summary>
<TestClass>
Public Class PruebasClaves

    <TestMethod>
    Public Sub LaClaveCorrectaSeAcepta()
        Dim h As String = Seguridad.CrearHash("Cajero#2026")
        Assert.IsTrue(Seguridad.VerificarClave("Cajero#2026", h))
    End Sub

    <TestMethod>
    Public Sub UnaClaveDistintaSeRechaza()
        Dim h As String = Seguridad.CrearHash("Cajero#2026")
        Assert.IsFalse(Seguridad.VerificarClave("cajero#2026", h))
        Assert.IsFalse(Seguridad.VerificarClave("", h))
    End Sub

    <TestMethod>
    Public Sub LaMismaClaveDaHashesDistintos_PorLaSal()
        Assert.AreNotEqual(Seguridad.CrearHash("admin"), Seguridad.CrearHash("admin"))
    End Sub

    <TestMethod>
    Public Sub ElHashNoContieneLaClave()
        Dim h As String = Seguridad.CrearHash("MiClaveSecreta")
        StringAssert.StartsWith(h, "pbkdf2$100000$")
        Assert.IsFalse(h.Contains("MiClaveSecreta"))
    End Sub

    <DataTestMethod>
    <DataRow("")>
    <DataRow("admin")>
    <DataRow("pbkdf2$100000$sal")>
    <DataRow("md5$1$abc$def")>
    <DataRow("pbkdf2$diez$AAAA$AAAA")>
    <DataRow("pbkdf2$100000$esto-no-es-base64!$AAAA")>
    <DataRow("pbkdf2$0$AAAA$AAAA")>
    Public Sub UnHashDañado_SeRechazaSinError(guardado As String)
        Assert.IsFalse(Seguridad.VerificarClave("admin", guardado))
    End Sub

End Class

''' <summary>Arqueo: efectivo que debería haber en el cajón.</summary>
<TestClass>
Public Class PruebasCaja

    <TestMethod>
    Public Sub Esperado_FondoMasEfectivoMasEntradasMenosSalidas()
        Dim r As New ResumenTurno() With {
            .MontoInicial = 2000D, .VentasEfectivo = 5400D, .Entradas = 500D, .Salidas = 350D}
        Assert.AreEqual(7550D, r.Esperado)
    End Sub

    <TestMethod>
    Public Sub TarjetaYTransferencia_NoCuentanEnElCajon()
        Dim r As New ResumenTurno() With {
            .MontoInicial = 1000D, .VentasEfectivo = 200D, .VentasTarjeta = 3000D, .VentasTransferencia = 1500D}
        Assert.AreEqual(1200D, r.Esperado)
        Assert.AreEqual(4700D, r.TotalVentas)
    End Sub

End Class
