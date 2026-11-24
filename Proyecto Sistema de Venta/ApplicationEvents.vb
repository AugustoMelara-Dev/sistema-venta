Imports Microsoft.VisualBasic.ApplicationServices

Namespace My

    Partial Friend Class MyApplication

        ''' <summary>
        ''' Antes de abrir cualquier ventana: números, fechas y moneda con el formato del negocio
        ''' (por omisión Honduras: L 1,234.50 y 17/11/2026), sin importar cómo esté configurado Windows.
        ''' </summary>
        Private Sub MyApplication_Startup(sender As Object, e As StartupEventArgs) Handles Me.Startup
            AppConfig.AplicarFormatoRegional()
            ' Errores de hilos en segundo plano (copias, lector del celular): quedan en el registro
            ' en lugar de cerrar el programa sin decir nada.
            AddHandler AppDomain.CurrentDomain.UnhandledException,
                Sub(s As Object, a As System.UnhandledExceptionEventArgs)
                    Dim ex As Exception = TryCast(a.ExceptionObject, Exception)
                    If ex IsNot Nothing Then BD.Registrar(ex)
                End Sub
            AddHandler Threading.Tasks.TaskScheduler.UnobservedTaskException,
                Sub(s As Object, a As Threading.Tasks.UnobservedTaskExceptionEventArgs)
                    BD.Registrar(a.Exception)
                    a.SetObserved()
                End Sub
        End Sub

        ''' <summary>
        ''' Último recurso para un error que ninguna pantalla atrapó: se anota en el registro, se
        ''' muestra un aviso entendible y el programa sigue abierto (no se pierde la venta en curso).
        ''' </summary>
        Private Sub MyApplication_UnhandledException(sender As Object, e As UnhandledExceptionEventArgs) Handles Me.UnhandledException
            e.ExitApplication = False
            Try
                MessageBox.Show(BD.MensajeError(e.Exception) & vbCrLf & vbCrLf &
                                "El programa sigue abierto. Si el problema se repite, avise al administrador.",
                                "Sistema de ventas", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Catch
                ' Si ni el aviso se puede mostrar, al menos que quede anotado.
                BD.Registrar(e.Exception)
            End Try
        End Sub

    End Class

End Namespace
