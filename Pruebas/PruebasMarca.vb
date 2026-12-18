Imports System.Drawing
Imports System.Threading
Imports Microsoft.VisualStudio.TestTools.UnitTesting
Imports Proyecto_Sistema_de_Venta

''' <summary>
''' La identidad de Sistema de Venta (marca/icono.svg) también va dentro del programa: el negro y los
''' grises de la marca, un cian que se lee con texto blanco y el logo en píxeles en la entrada.
''' </summary>
<TestClass>
Public Class PruebasMarca

    Private Shared Sub EnSta(accion As Action)
        Dim falla As Exception = Nothing
        Dim hilo As New Thread(Sub()
                                   Try
                                       accion()
                                   Catch ex As Exception
                                       falla = ex
                                   End Try
                               End Sub)
        hilo.SetApartmentState(ApartmentState.STA)
        hilo.Start()
        hilo.Join()
        If falla IsNot Nothing Then Throw New AssertFailedException(falla.Message, falla)
    End Sub

    <TestMethod>
    Public Sub ElMenuLateralEsElNegroDeLaMarca()
        Assert.AreEqual(Color.FromArgb(11, 11, 13).ToArgb(), Tema.Lateral.ToArgb())
    End Sub

    <TestMethod>
    Public Sub ElAcentoEsCianYSeLeeConTextoBlanco()
        Dim a As Color = Tema.Acento
        Assert.IsTrue(a.GetHue() >= 180 AndAlso a.GetHue() <= 200, "El acento es el cian de la marca (tono " & a.GetHue() & ").")
        Assert.IsTrue(RevisorPantallas.Contraste(Color.White, a) >= 4.5, "Texto blanco sobre el acento: al menos 4,5:1.")
    End Sub

    <TestMethod>
    Public Sub ElLogoSeDibujaConSuEscanerCian()
        Using logo As Bitmap = Tema.Logo(128)
            Assert.AreEqual(128, logo.Width)
            ' El centro de la equis es un cuadro cian (#1EC8F0) y las esquinas de afuera quedan transparentes.
            Dim centro As Color = logo.GetPixel(63, 63)
            Assert.AreEqual(Color.FromArgb(30, 200, 240).ToArgb(), centro.ToArgb(), "Centro: " & centro.ToString())
            Assert.AreEqual(0, logo.GetPixel(0, 0).A)
        End Using
    End Sub

    <TestMethod>
    Public Sub LaEntradaMuestraElLogoSobreElNegroDeLaMarca()
        EnSta(Sub()
                  Using f As New Login()
                      f.PonerMarca()
                      Assert.AreEqual(Tema.Lateral.ToArgb(), f.PanelMarca.BackColor.ToArgb())
                      Dim logo As Windows.Forms.PictureBox = f.PanelMarca.Controls.OfType(Of Windows.Forms.PictureBox)().FirstOrDefault()
                      Assert.IsNotNull(logo, "El panel de la izquierda lleva el logo.")
                      Assert.IsNotNull(logo.Image)
                      Assert.IsTrue(logo.Bottom <= f.lblMarca.Top, "El logo va encima del nombre del negocio, sin taparlo.")
                  End Using
              End Sub)
    End Sub

End Class
