Imports System.Drawing
Imports System.Threading
Imports Microsoft.VisualStudio.TestTools.UnitTesting
Imports Proyecto_Sistema_de_Venta

''' <summary>
''' Acomodos que dependen del tamaño de la ventana: al achicarla y volver a agrandarla,
''' cada control tiene que recuperar su tamaño. Los formularios se crean sin mostrarse.
''' </summary>
<TestClass>
Public Class PruebasAcomodo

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
    Public Sub Historial_ElResumenRecuperaSuAnchoAlAgrandarLaVentana()
        EnSta(Sub()
                  Using f As New ReporteVentas()
                      Dim ancho As Integer = f.lblResumen.Width
                      f.ClientSize = New Size(950, 650)
                      f.AcomodarResumen()
                      Assert.IsTrue(f.lblResumen.Width < ancho, "En 950 px el resumen debería angostarse para no tapar los filtros.")
                      ' Bien ancha: en 1120 px, con otra letra (la de GitHub Actions) los filtros ocupan más y el resumen no cabe entero.
                      f.ClientSize = New Size(1400, 650)
                      f.AcomodarResumen()
                      Assert.AreEqual(ancho, f.lblResumen.Width, "Con la ventana grande otra vez, el resumen vuelve a su ancho.")
                  End Using
              End Sub)
    End Sub

    <TestMethod>
    Public Sub Login_ElAvisoRecuperaSuAltoCuandoVuelveAHaberLugar()
        EnSta(Sub()
                  Using f As New Login()
                      Dim alto As Integer = f.lblEstado.Height
                      Dim abajo As Integer = f.btnConexion.Top
                      f.btnConexion.Top = f.lblEstado.Top + alto * 2 \ 3
                      f.AlinearAviso()
                      Assert.IsTrue(f.lblEstado.Height < alto, "Con poco lugar, el aviso se achica para no tapar el botón.")
                      f.btnConexion.Top = abajo
                      f.AlinearAviso()
                      Assert.AreEqual(alto, f.lblEstado.Height, "Con lugar otra vez, el aviso vuelve a su alto.")
                  End Using
              End Sub)
    End Sub

    <TestMethod>
    Public Sub Login_OlvidoSuContrasenaSeVeSinTaparNada()
        EnSta(Sub()
                  Using f As New Login()
                      f.AlinearAviso()
                      Dim enlace As Windows.Forms.LinkLabel = f.Olvido
                      Assert.IsNotNull(enlace, "Tiene que haber un enlace para cuando se olvida la contraseña.")
                      Assert.AreEqual("¿Olvidó su contraseña?", enlace.Text)
                      Assert.AreSame(f.btnConexion.Parent, enlace.Parent)
                      Assert.IsFalse(enlace.Bounds.IntersectsWith(f.btnConexion.Bounds), "No tapa «Configurar conexión».")
                      Assert.IsFalse(enlace.Bounds.IntersectsWith(f.lblEstado.Bounds), "No tapa el aviso.")
                      Assert.IsTrue(enlace.Right <= f.BtnIngresar.Right AndAlso enlace.Bottom <= enlace.Parent.ClientSize.Height,
                                    "Queda dentro, alineado con Ingresar.")
                  End Using
              End Sub)
    End Sub

End Class
