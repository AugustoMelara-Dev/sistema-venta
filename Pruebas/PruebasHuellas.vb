Imports System.Globalization
Imports System.Security.Cryptography
Imports Microsoft.VisualStudio.TestTools.UnitTesting
Imports Proyecto_Sistema_de_Venta

''' <summary>
''' Huellas y comprobaciones sin base de datos: claves PBKDF2, huella de un cobro (para no
''' duplicar ventas), cadena de la bitácora, versiones y sumas de las actualizaciones, y los
''' mensajes de error que ve el usuario.
''' </summary>
<TestClass>
Public Class PruebasHuellas

    ' ------------------------------------------------------------------ claves

    <TestMethod>
    Public Sub CrearHash_TieneElFormatoPbkdf2ConSalDe16YHashDe32()
        Dim h As String = Seguridad.CrearHash("contraseña-de-prueba")
        Dim partes As String() = h.Split("$"c)
        Assert.AreEqual(4, partes.Length)
        Assert.AreEqual("pbkdf2", partes(0))
        Assert.IsTrue(Integer.Parse(partes(1), CultureInfo.InvariantCulture) >= 100000, "Muy pocas iteraciones: " & partes(1))
        Assert.AreEqual(16, Convert.FromBase64String(partes(2)).Length)
        Assert.AreEqual(32, Convert.FromBase64String(partes(3)).Length)
    End Sub

    <TestMethod>
    Public Sub CrearHash_LaMismaClaveDaHashesDistintosYAmbosSeVerifican()
        Dim a As String = Seguridad.CrearHash("contraseña-ñandú")
        Dim b As String = Seguridad.CrearHash("contraseña-ñandú")
        Assert.AreNotEqual(a, b, "Cada hash lleva su propia sal.")
        Assert.IsTrue(Seguridad.VerificarClave("contraseña-ñandú", a))
        Assert.IsTrue(Seguridad.VerificarClave("contraseña-ñandú", b))
        Assert.IsFalse(Seguridad.VerificarClave("contrasena-nandu", a), "Sin acentos es otra clave.")
    End Sub

    ''' <summary>Hash armado aquí con pocas iteraciones, en el mismo formato que guarda el programa.</summary>
    Private Shared Function HashConocido(clave As String, iteraciones As Integer) As String
        Dim sal As Byte() = Enumerable.Range(1, 16).Select(Function(i) CByte(i)).ToArray()
        Using k As New Rfc2898DeriveBytes(clave, sal, iteraciones, HashAlgorithmName.SHA256)
            Return "pbkdf2$" & iteraciones & "$" & Convert.ToBase64String(sal) & "$" & Convert.ToBase64String(k.GetBytes(32))
        End Using
    End Function

    <TestMethod>
    Public Sub VerificarClave_RespetaLasIteracionesGuardadas()
        ' Un hash viejo con otra cantidad de iteraciones se sigue pudiendo verificar.
        Dim h As String = HashConocido("clave-del-cajero", 10)
        Assert.IsTrue(Seguridad.VerificarClave("clave-del-cajero", h))
        Assert.IsFalse(Seguridad.VerificarClave("Clave-del-cajero", h), "Distingue mayúsculas.")
        Assert.IsFalse(Seguridad.VerificarClave("clave-del-cajero ", h))
        Assert.IsFalse(Seguridad.VerificarClave("", h))
    End Sub

    <DataTestMethod>
    <DataRow("PBKDF2$1$AQIDBAUGBwgJCgsMDQ4PEA==$QUJD")>
    <DataRow("pbkdf2$-5$AQIDBAUGBwgJCgsMDQ4PEA==$QUJD")>
    <DataRow("pbkdf2$1$$QUJD")>
    <DataRow("pbkdf2$1$QUJD$QUJD")>
    <DataRow("pbkdf2$1$AQIDBAUGBw==$QUJD")>
    <DataRow("pbkdf2$1$AQIDBAUGBwgJCgsMDQ4PEA==$")>
    <DataRow("pbkdf2$1$AQIDBAUGBwgJCgsMDQ4PEA==$QUJD$extra")>
    <DataRow("pbkdf2$1$AQIDBAUGBwgJCgsMDQ4PEA==$QUJD")>
    Public Sub VerificarClave_UnHashMalFormadoNuncaAbre(guardado As String)
        Assert.IsFalse(Seguridad.VerificarClave("cualquiera", guardado))
    End Sub

    <TestMethod>
    Public Sub VerificarClave_SinHashGuardado_NoAbre()
        Assert.IsFalse(Seguridad.VerificarClave("cualquiera", Nothing))
    End Sub

    ' ------------------------------------------------------------------ huella de un cobro

    Private Shared Function Cobro() As DatosTicket
        Dim t As New DatosTicket() With {.MetodoPago = "Efectivo", .Total = 230D, .DescuentoPorc = 0D}
        t.Lineas.Add(New LineaVenta() With {.Codigo = "A1", .Cantidad = 1D, .Precio = 100D})
        t.Lineas.Add(New LineaVenta() With {.Codigo = "B2", .Cantidad = 1.5D, .Precio = 86.67D})
        Return t
    End Function

    <TestMethod>
    Public Sub HuellaDelCobro_Sha256EnMinusculas()
        Dim h As String = Ventas.Huella(Cobro(), "CL001")
        Assert.AreEqual(64, h.Length)
        Assert.IsTrue(h.All(Function(c) "0123456789abcdef".IndexOf(c) >= 0), h)
    End Sub

    <TestMethod>
    Public Sub HuellaDelCobro_NoDependeDelOrdenDeLasLineasNiDelFormatoDelCliente()
        Dim a As DatosTicket = Cobro()
        Dim b As DatosTicket = Cobro()
        b.Lineas.Reverse()
        b.MetodoPago = "EFECTIVO"
        b.Lineas(0).Precio = 86.6700D
        Assert.AreEqual(Ventas.Huella(a, "CL001"), Ventas.Huella(b, " cl001 "))
    End Sub

    <TestMethod>
    Public Sub HuellaDelCobro_NoDependeDeLaCulturaDeWindows()
        Dim antes As CultureInfo = Threading.Thread.CurrentThread.CurrentCulture
        Try
            Threading.Thread.CurrentThread.CurrentCulture = New CultureInfo("es-HN")
            Dim hn As String = Ventas.Huella(Cobro(), "CL001")
            Threading.Thread.CurrentThread.CurrentCulture = New CultureInfo("de-DE")   ' coma decimal
            Assert.AreEqual(hn, Ventas.Huella(Cobro(), "CL001"))
        Finally
            Threading.Thread.CurrentThread.CurrentCulture = antes
        End Try
    End Sub

    <TestMethod>
    Public Sub HuellaDelCobro_CambiaConCualquierDatoDelCobro()
        Dim base As String = Ventas.Huella(Cobro(), "CL001")
        Dim cambios As New List(Of Action(Of DatosTicket)) From {
            Sub(t) t.Lineas(0).Cantidad = 2D,
            Sub(t) t.Lineas(1).Precio = 86.66D,
            Sub(t) t.Lineas(0).Codigo = "A2",
            Sub(t) t.DescuentoPorc = 5D,
            Sub(t) t.MetodoPago = "Tarjeta",
            Sub(t) t.Total = 230.01D,
            Sub(t) t.Pagos.Add(New PagoVenta("Tarjeta", 230D, "1234"))}
        For i As Integer = 0 To cambios.Count - 1
            Dim t As DatosTicket = Cobro()
            cambios(i)(t)
            Assert.AreNotEqual(base, Ventas.Huella(t, "CL001"), "cambio " & i)
        Next
        Assert.AreNotEqual(base, Ventas.Huella(Cobro(), "CL002"), "otro cliente")
        Assert.AreNotEqual(base, Ventas.Huella(Cobro(), ""), "sin cliente")
    End Sub

    ' ------------------------------------------------------------------ bitácora encadenada

    Private Shared ReadOnly Fecha As New DateTime(2026, 12, 18, 9, 30, 15)

    Private Shared Function Huella(anterior As String, Optional usuario As String = "admin", Optional accion As String = "Anular venta",
                                   Optional detalle As String = "Ticket 000042", Optional autorizadoPor As String = "",
                                   Optional equipo As String = "CAJA-1") As String
        Return Seguridad.HuellaBitacora(anterior, Fecha, usuario, accion, detalle, autorizadoPor, equipo)
    End Function

    <TestMethod>
    Public Sub HuellaBitacora_EsSha256EnMinusculasYSiempreLaMisma()
        Dim h As String = Huella("")
        Assert.AreEqual(64, h.Length)
        Assert.IsTrue(h.All(Function(c) "0123456789abcdef".IndexOf(c) >= 0), h)
        Assert.AreEqual(h, Huella(""))
    End Sub

    <TestMethod>
    Public Sub HuellaBitacora_CambiaConCadaCampo()
        Dim base As String = Huella("")
        Dim otras As String() = {
            Huella("x"), Huella("", usuario:="cajero"), Huella("", accion:="Descuento"), Huella("", detalle:="Ticket 000043"),
            Huella("", autorizadoPor:="admin"), Huella("", equipo:="CAJA-2"),
            Seguridad.HuellaBitacora("", Fecha.AddSeconds(1), "admin", "Anular venta", "Ticket 000042", "", "CAJA-1")}
        For i As Integer = 0 To otras.Length - 1
            Assert.AreNotEqual(base, otras(i), "campo " & i)
        Next
        Assert.AreEqual(otras.Length, otras.Distinct().Count())
    End Sub

    <TestMethod>
    Public Sub HuellaBitacora_LosCamposNoSePuedenCorrer()
        ' Mover texto de un campo al siguiente da otra huella: los campos van separados.
        Assert.AreNotEqual(Huella("", usuario:="admin", accion:="Anular venta"), Huella("", usuario:="adminAnular", accion:=" venta"))
    End Sub

    <TestMethod>
    Public Sub HuellaBitacora_LaFechaNoDependeDelCalendarioDeWindows()
        Dim antes As CultureInfo = Threading.Thread.CurrentThread.CurrentCulture
        Try
            Threading.Thread.CurrentThread.CurrentCulture = New CultureInfo("es-HN")
            Dim hn As String = Huella("abc")
            Threading.Thread.CurrentThread.CurrentCulture = New CultureInfo("th-TH")   ' calendario budista: año 2569
            Assert.AreEqual(hn, Huella("abc"))
        Finally
            Threading.Thread.CurrentThread.CurrentCulture = antes
        End Try
    End Sub

    <TestMethod>
    Public Sub HuellaBitacora_SeEncadenaConLaAnterior()
        Dim primera As String = Huella("")
        Dim segunda As String = Huella(primera)
        Assert.AreNotEqual(primera, segunda)
        Assert.AreNotEqual(segunda, Huella(Huella("", detalle:="cambiado")), "Cambiar una anotación cambia las siguientes.")
    End Sub

    ' ------------------------------------------------------------------ actualizaciones

    <DataTestMethod>
    <DataRow("  v3.0.0+build ", "3.0.0")>
    <DataRow("V10.20.30", "10.20.30")>
    <DataRow("1.2 beta", "1.2.0")>
    <DataRow("1.2.3.x", "1.2.3")>
    Public Sub LeerVersion_EtiquetasValidas(etiqueta As String, esperada As String)
        Assert.AreEqual(Version.Parse(esperada), Actualizaciones.LeerVersion(etiqueta))
    End Sub

    <DataTestMethod>
    <DataRow("1.2.3.4.5")>
    <DataRow("1.a")>
    <DataRow("1.2.x")>
    <DataRow("+1.2")>
    <DataRow("1..2")>
    <DataRow("vv")>
    Public Sub LeerVersion_LoQueNoEsVersionEsNada(etiqueta As String)
        Assert.IsNull(Actualizaciones.LeerVersion(etiqueta))
    End Sub

    <TestMethod>
    Public Sub LeerVersion_SinEtiqueta_EsNada()
        Assert.IsNull(Actualizaciones.LeerVersion(Nothing))
    End Sub

    <DataTestMethod>
    <DataRow("https://GITHUB.COM/x", True)>
    <DataRow("https://raw.githubusercontent.com/x", True)>
    <DataRow("https://api.github.com:443/x", True)>
    <DataRow("https://githubusercontent.com/x", False)>
    <DataRow("ftp://github.com/x", False)>
    <DataRow("https://evil.com/github.com", False)>
    <DataRow("https://evil.com/?u=https://github.com", False)>
    <DataRow("", False)>
    Public Sub HostPermitido_SoloGitHubPorHttps(url As String, permitido As Boolean)
        Assert.AreEqual(permitido, Actualizaciones.HostPermitido(url))
    End Sub

    <TestMethod>
    Public Sub LeerSuma_SeparadaPorTabYSinDistinguirMayusculasEnElNombre()
        Dim suma As String = New String("c"c, 64)
        Assert.AreEqual(suma, Actualizaciones.LeerSuma(suma & vbTab & "Setup.exe", "setup.EXE"))
    End Sub

    <TestMethod>
    Public Sub LeerSuma_UnaSumaSolaEntreVariosRenglones_NoSeToma()
        ' Si hay más de un renglón, la suma tiene que decir de qué archivo es.
        Dim suma As String = New String("d"c, 64)
        Assert.AreEqual("", Actualizaciones.LeerSuma(suma & vbLf & "otra cosa", "x.exe"))
    End Sub

    <TestMethod>
    Public Sub LeerSuma_DeLargoDistintoOConLetrasNoHexadecimales_NoSeToma()
        Assert.AreEqual("", Actualizaciones.LeerSuma(New String("a"c, 63), "x.exe"))
        Assert.AreEqual("", Actualizaciones.LeerSuma(New String("a"c, 65), "x.exe"))
        Assert.AreEqual("", Actualizaciones.LeerSuma(New String("g"c, 64), "x.exe"))
        Assert.AreEqual("", Actualizaciones.LeerSuma(Nothing, "x.exe"))
    End Sub

    ' ------------------------------------------------------------------ mensajes de error

    <TestMethod>
    Public Sub MensajeError_UnAvisoDelProgramaSeMuestraSinElDetalleTecnico()
        ' ArgumentOutOfRangeException agrega "Parameter name: ..." en otro renglón: no se muestra.
        Dim ex As Exception = Nothing
        Try
            TotalesVenta.Calcular(New List(Of LineaVenta)(), 150D, 15D)
        Catch e As ArgumentOutOfRangeException
            ex = e
        End Try
        Assert.IsNotNull(ex)
        Assert.AreEqual("El descuento debe estar entre 0 y 100 %.", BD.MensajeError(ex))
    End Sub

    <TestMethod>
    Public Sub MensajeError_UnErrorAjenoAlPrograma_DaElMensajeGeneral()
        Dim ex As Exception = Nothing
        Try
            Throw New InvalidOperationException("Detalle técnico que el usuario no debe ver")
        Catch e As InvalidOperationException
            ex = e
        End Try
        Dim m As String = BD.MensajeError(ex)
        Assert.IsFalse(m.Contains("Detalle técnico"), m)
        StringAssert.StartsWith(m, "Ocurrió un problema inesperado")
    End Sub

    <TestMethod>
    Public Sub MensajeError_ConMensajeParaLoInesperado_UsaEseMensaje()
        Assert.AreEqual("No se pudo imprimir. Revise la impresora.",
                        BD.MensajeError(New IO.IOException("puerto USB001"), "No se pudo imprimir. Revise la impresora."))
    End Sub

End Class
