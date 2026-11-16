''' <summary>
''' Enciende el lector con celular y muestra el código QR que se escanea con el teléfono.
''' El teléfono abre una página que usa su cámara y envía cada código leído a esta computadora.
''' </summary>
Public Class LectorCelular

    Private Sub LectorCelular_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        lblPasos.Text =
            "1. Conecte el celular a la MISMA red WiFi que esta computadora." & vbCrLf &
            "2. Presione ""Encender lector"". Si Windows pregunta por el Firewall, elija Permitir." & vbCrLf &
            "3. Con la cámara del celular lea el código QR de la izquierda y abra el enlace." & vbCrLf &
            "4. El celular mostrará un aviso de ""conexión no privada"": elija Avanzado o Detalles " &
            "y luego Continuar. Es normal: la conexión es directa con esta computadora." & vbCrLf &
            "5. Toque ""Iniciar cámara"", permita el uso de la cámara y apunte al código de barras." & vbCrLf & vbCrLf &
            "Lo que lea el celular llega a la pantalla que esté abierta: en Ventas agrega el producto, " &
            "en Productos llena el código de barras." & vbCrLf & vbCrLf &
            "Un lector USB no necesita nada de esto: se conecta y funciona como un teclado."

        For Each ip As String In ServidorEscaner.DireccionesLocales()
            cmbIp.Items.Add(ip)
        Next
        If cmbIp.Items.Count > 0 Then cmbIp.SelectedIndex = 0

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
            lblEstado.Text = "ENCENDIDO - lea el código QR con el celular"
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
            Util.Advertir("No se pudo encender el lector con celular." & vbCrLf & ex.Message & vbCrLf & vbCrLf &
                          "Si otro programa usa el puerto " & AppConfig.EscanerPuerto.ToString() &
                          ", ciérrelo e intente de nuevo.", "Lector con celular")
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
            Anotar("Dirección copiada.")
        End If
    End Sub

End Class
