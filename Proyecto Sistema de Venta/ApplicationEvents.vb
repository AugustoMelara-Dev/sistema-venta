Imports Microsoft.VisualBasic.ApplicationServices

Namespace My

    Partial Friend Class MyApplication

        ''' <summary>
        ''' Antes de abrir cualquier ventana: números, fechas y moneda con el formato del negocio
        ''' (por omisión Honduras: L 1,234.50 y 17/11/2026), sin importar cómo esté configurado Windows.
        ''' </summary>
        Private Sub MyApplication_Startup(sender As Object, e As StartupEventArgs) Handles Me.Startup
            AppConfig.AplicarFormatoRegional()
        End Sub

    End Class

End Namespace
