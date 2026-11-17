''' <summary>
''' Enciende el lector con celular y muestra el código QR que se escanea con el teléfono.
''' El teléfono abre una página que usa su cámara y envía cada código leído a esta computadora.
''' </summary>
Public Class LectorCelular

    Private Sub LectorCelular_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        lblPasos.Text =
            "1. Conecte el celular al mismo WiFi que esta computadora." & vbCrLf &
            "2. Presione ""Encender lector"". Si Windows pide permiso, elija Permitir." & vbCrLf &
            "3. Lea el código QR con la cámara del celular y abra el enlace." & vbCrLf &
            "4. Si el celular avisa que la conexión no es privada, elija Avanzado y luego Continuar. " &
            "Es seguro: el celular se comunica solo con esta computadora." & vbCrLf &
            "5. Toque ""Iniciar cámara"" y apunte al código de barras." & vbCrLf & vbCrLf &
            "Lo que lea el celular llega a la pantalla abierta: en Ventas agrega el producto y " &
            "en Productos llena el código de barras." & vbCrLf & vbCrLf &
            "Un lector de códigos USB no necesita nada de esto: se conecta y funciona solo."

        For Each ip As String In ServidorEscaner.DireccionesLocales()
            cmbIp.Items.Add(ip)
        Next
        If cmbIp.Items.Count > 0 Then cmbIp.SelectedIndex = 0
        ' La red solo se elige si la computadora tiene más de una (por ejemplo, cable y WiFi).
        lblIp.Text = "Red"
        lblIp.Visible = cmbIp.Items.Count > 1
        cmbIp.Visible = cmbIp.Items.Count > 1
        ' El enlace va en el código QR; escrito no le dice nada a quien lo ve.
        txtUrl.Visible = False
        btnCopiar.Text = "Copiar enlace"

        AddHandler ServidorEscaner.Suceso, AddressOf AlSuceso
        ActualizarVista()
    End Sub

    Private Sub LectorCelular_Disposed(sender As Object, e As EventArgs) Handles Me.Disposed
        RemoveHandler ServidorEscaner.Suceso, AddressOf AlSuceso
        LiberarQr()
    End Sub

    ''' <summary>El servidor avisa desde otro hilo; se pasa al hilo de la pantalla.</summary>
    Private Sub AlSuceso(mensaje As String)
        If IsDisposed OrElse Not IsHandleCreated Then Return
        Try
            BeginInvoke(New Action(Of String)(AddressOf Anotar), mensaje)
        Catch ex As InvalidOperationException
            ' La pantalla se cerró justo en este momento.
        End Try
    End Sub

    Private Sub Anotar(mensaje As String)
        lstSucesos.Items.Insert(0, DateTime.Now.ToString("HH:mm:ss") & "  " & mensaje)
        While lstSucesos.Items.Count > 200
            lstSucesos.Items.RemoveAt(lstSucesos.Items.Count - 1)
        End While
    End Sub

    Private Sub LiberarQr()
        Dim anterior As Image = picQr.Image
        picQr.Image = Nothing
        If anterior IsNot Nothing Then anterior.Dispose()
    End Sub

    Private Sub ActualizarVista()
        Dim activo As Boolean = ServidorEscaner.Activo
        btnIniciar.Enabled = Not activo
        btnDetener.Enabled = activo
        btnCopiar.Enabled = activo
        picQr.Visible = activo
        lblQr.Visible = Not activo
        LiberarQr()

        If cmbIp.Items.Count = 0 Then
            lblEstado.ForeColor = Tema.Peligro
            lblEstado.Text = "Esta computadora no está conectada a ninguna red."
            txtUrl.Text = ""
            btnIniciar.Enabled = False
            Return
        End If

        If activo Then
            Dim direccion As String = ServidorEscaner.Url(cmbIp.SelectedItem.ToString())
            txtUrl.Text = direccion
            picQr.Image = CodigosDeBarras.GenerarQr(direccion, 320)
            lblEstado.ForeColor = Tema.Exito
            lblEstado.Text = "Encendido: lea el código QR con el celular"
        Else
            txtUrl.Text = ""
            lblEstado.ForeColor = Tema.Tenue
            lblEstado.Text = "Apagado"
        End If
    End Sub

    Private Sub btnIniciar_Click(sender As Object, e As EventArgs) Handles btnIniciar.Click
        Try
            Cursor = Cursors.WaitCursor
            ServidorEscaner.Iniciar()
        Catch ex As Exception
            BD.Registrar(ex)
            Util.Advertir("No se pudo encender el lector con celular." & vbCrLf & vbCrLf &
                          "Cierre otros programas que puedan estar usándolo y vuelva a intentarlo. Si sigue sin funcionar, reinicie la computadora.", "Lector con celular")
        Finally
            Cursor = Cursors.Default
        End Try
        ActualizarVista()
    End Sub

    Private Sub btnDetener_Click(sender As Object, e As EventArgs) Handles btnDetener.Click
        ServidorEscaner.Detener()
        ActualizarVista()
    End Sub

    Private Sub cmbIp_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cmbIp.SelectedIndexChanged
        ActualizarVista()
    End Sub

    Private Sub btnCopiar_Click(sender As Object, e As EventArgs) Handles btnCopiar.Click
        If txtUrl.Text <> "" Then
            Clipboard.SetText(txtUrl.Text)
            Anotar("Enlace copiado. Péguelo en el navegador del celular.")
        End If
    End Sub

End Class
