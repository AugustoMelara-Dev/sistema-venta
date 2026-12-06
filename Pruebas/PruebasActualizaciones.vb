Imports System.IO
Imports Microsoft.VisualStudio.TestTools.UnitTesting
Imports Proyecto_Sistema_de_Venta

''' <summary>La actualización automática: solo se instala lo que viene de GitHub y cuadra con su suma SHA-256.</summary>
<TestClass>
Public Class PruebasActualizaciones

    <TestMethod>
    Public Sub LasEtiquetasSeLeenComoVersiones()
        Assert.AreEqual(New Version(1, 3, 0), Actualizaciones.LeerVersion("v1.3.0"))
        Assert.AreEqual(New Version(1, 3, 0), Actualizaciones.LeerVersion("1.3"))
        Assert.AreEqual(New Version(2, 0, 1), Actualizaciones.LeerVersion("V2.0.1-beta"))
        Assert.AreEqual(New Version(1, 10, 2), Actualizaciones.LeerVersion("v1.10.2.7"))
        Assert.IsNull(Actualizaciones.LeerVersion("ultima"))
        Assert.IsNull(Actualizaciones.LeerVersion("v1"))
        Assert.IsNull(Actualizaciones.LeerVersion(""))
        Assert.IsNull(Actualizaciones.LeerVersion("v1.-2.0"))
        Assert.IsTrue(Actualizaciones.LeerVersion("v1.10.0") > Actualizaciones.LeerVersion("v1.9.9"))
    End Sub

    <TestMethod>
    Public Sub SoloSeBajaDeGitHubPorHttps()
        Assert.IsTrue(Actualizaciones.HostPermitido("https://github.com/x/y/releases/download/v1.3.0/SistemaDeVenta-Setup-1.3.0.exe"))
        Assert.IsTrue(Actualizaciones.HostPermitido("https://objects.githubusercontent.com/abc"))
        Assert.IsTrue(Actualizaciones.HostPermitido("https://api.github.com/repos/x/y/releases/latest"))
        Assert.IsFalse(Actualizaciones.HostPermitido("http://github.com/x"))
        Assert.IsFalse(Actualizaciones.HostPermitido("https://github.com.malo.net/x"))
        Assert.IsFalse(Actualizaciones.HostPermitido("https://malogithubusercontent.com/x"))
        Assert.IsFalse(Actualizaciones.HostPermitido("file:///C:/setup.exe"))
        Assert.IsFalse(Actualizaciones.HostPermitido("no es una dirección"))
    End Sub

    <TestMethod>
    Public Sub LaRespuestaDeGitHub_DaVersionInstaladorYSuma()
        Dim json As String = "{""tag_name"":""v1.3.0"",""draft"":false,""prerelease"":false," &
            """html_url"":""https://github.com/a/b/releases/tag/v1.3.0"",""body"":""- Mesas y comandas\r\n- PDF""," &
            """assets"":[" &
            "{""name"":""SistemaDeVenta-1.3.0.zip"",""browser_download_url"":""https://github.com/a/b/releases/download/v1.3.0/SistemaDeVenta-1.3.0.zip""}," &
            "{""name"":""SistemaDeVenta-Setup-1.3.0.exe"",""browser_download_url"":""https://github.com/a/b/releases/download/v1.3.0/SistemaDeVenta-Setup-1.3.0.exe""}," &
            "{""name"":""SistemaDeVenta-Setup-1.3.0.exe.sha256"",""browser_download_url"":""https://github.com/a/b/releases/download/v1.3.0/SistemaDeVenta-Setup-1.3.0.exe.sha256""}]}"
        Dim v As VersionDisponible = Actualizaciones.Interpretar(json)
        Assert.IsNotNull(v)
        Assert.AreEqual(New Version(1, 3, 0), v.Version)
        Assert.AreEqual("SistemaDeVenta-Setup-1.3.0.exe", v.NombreInstalador)
        StringAssert.EndsWith(v.UrlInstalador, "/SistemaDeVenta-Setup-1.3.0.exe")
        StringAssert.EndsWith(v.UrlSuma, ".exe.sha256")
        StringAssert.Contains(v.Notas, "Mesas y comandas")
        ' Una versión de prueba (prerelease) o un borrador no se ofrecen.
        Assert.IsNull(Actualizaciones.Interpretar(json.Replace("""prerelease"":false", """prerelease"":true")))
        Assert.IsNull(Actualizaciones.Interpretar(json.Replace("""draft"":false", """draft"":true")))
        ' Sin instalador: se avisa con la página, no se descarga nada.
        Dim sinNada As VersionDisponible = Actualizaciones.Interpretar("{""tag_name"":""v1.4.0"",""assets"":[]}")
        Assert.AreEqual("", sinNada.UrlInstalador)
        ' La suma también puede venir en SHA256SUMS.txt.
        Dim conLista As VersionDisponible = Actualizaciones.Interpretar(
            "{""tag_name"":""v1.4.0"",""assets"":[{""name"":""SistemaDeVenta-Setup-1.4.0.exe"",""browser_download_url"":""https://github.com/i""}," &
            "{""name"":""SHA256SUMS.txt"",""browser_download_url"":""https://github.com/s""}]}")
        Assert.AreEqual("https://github.com/s", conLista.UrlSuma)
    End Sub

    <TestMethod>
    Public Sub LaSumaSeLeeYSeCompara()
        Dim suma As String = New String("a"c, 63) & "F"
        Assert.AreEqual(suma.ToLowerInvariant(), Actualizaciones.LeerSuma(suma & vbLf, "x.exe"))
        Assert.AreEqual(suma.ToLowerInvariant(), Actualizaciones.LeerSuma(New String("b"c, 64) & "  otro.exe" & vbCrLf & suma & " *x.exe", "x.exe"))
        Assert.AreEqual("", Actualizaciones.LeerSuma(New String("b"c, 64) & "  otro.exe", "x.exe"))
        Assert.AreEqual("", Actualizaciones.LeerSuma("no es una suma", "x.exe"))
        Dim ruta As String = Path.Combine(Path.GetTempPath(), "prueba_" & Guid.NewGuid().ToString("N") & ".txt")
        Try
            File.WriteAllText(ruta, "abc", New System.Text.UTF8Encoding(False))
            ' SHA-256 de "abc" (valor conocido).
            Assert.AreEqual("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", Actualizaciones.Sha256De(ruta))
        Finally
            File.Delete(ruta)
        End Try
    End Sub

    <TestMethod>
    Public Sub ElInstaladorPuedeApagarLaBusqueda()
        Dim carpeta As String = Path.Combine(Path.GetTempPath(), "prueba_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(carpeta)
        Try
            Dim ini As String = Path.Combine(carpeta, "instalacion.ini")
            ' Sin archivo (instalado a mano o versión anterior): se busca.
            Assert.IsFalse(Actualizaciones.ApagadaAlInstalar(carpeta))
            ' Así lo escribe Inno Setup cuando se desmarca la casilla.
            File.WriteAllText(ini, "[Actualizaciones]" & vbCrLf & "buscar=0" & vbCrLf)
            Assert.IsTrue(Actualizaciones.ApagadaAlInstalar(carpeta))
            File.WriteAllText(ini, "[Actualizaciones]" & vbCrLf & "Buscar = 0" & vbCrLf)
            Assert.IsTrue(Actualizaciones.ApagadaAlInstalar(carpeta))
            File.WriteAllText(ini, "[Actualizaciones]" & vbCrLf & "buscar=1" & vbCrLf)
            Assert.IsFalse(Actualizaciones.ApagadaAlInstalar(carpeta))
        Finally
            Directory.Delete(carpeta, True)
        End Try
    End Sub

End Class
