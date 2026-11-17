Imports System.Drawing.Printing

''' <summary>
''' Configuración del sistema: conexión a MySQL, datos del negocio para el ticket
''' e impresora térmica. Se guarda en un archivo local (ver AppConfig).
''' </summary>
Public Class Configuracion

    ''' <summary>Cuando se abre desde el inicio de sesión solo se muestra la conexión a MySQL.</summary>
    Public Property SoloConexion As Boolean = False

    Private Sub Configuracion_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Tema.Aplicar(Me)
        btnCerrar.Visible = SoloConexion
        lblAyuda.Text = "Térmica directa (ESC/POS): para impresoras de tickets de 58 u 80 mm (Epson TM, Xprinter, 3nStar, Bixolon...). Es la opción recomendada. " &
                        "Controlador de Windows: para cualquier otra impresora o para guardar en PDF."
        txtServidor.Text = AppConfig.BdServidor
        txtPuerto.Text = AppConfig.BdPuerto.ToString()
        txtUsuarioBd.Text = AppConfig.BdUsuario
        txtClaveBd.Text = AppConfig.BdClave
        txtBase.Text = AppConfig.BdNombre

        txtNegocio.Text = AppConfig.NegocioNombre
        txtDireccion.Text = AppConfig.NegocioDireccion
        txtTelefono.Text = AppConfig.NegocioTelefono
        txtRuc.Text = AppConfig.NegocioRuc
        txtMensaje.Text = AppConfig.TicketMensaje
        txtMoneda.Text = AppConfig.Moneda
        txtImpuesto.Text = AppConfig.ImpuestoPorc.ToString("0.##")
        txtDescuento.Text = AppConfig.DescuentoPorc.ToString("0.##")

        cmbImpresora.Items.Add("(ninguna)")
        For Each nombre As String In PrinterSettings.InstalledPrinters
            cmbImpresora.Items.Add(nombre)
        Next
        cmbImpresora.SelectedIndex = Math.Max(0, cmbImpresora.Items.IndexOf(AppConfig.ImpresoraNombre))
        cmbModo.SelectedIndex = If(AppConfig.ImpresoraModo = "WINDOWS", 1, 0)
        cmbPapel.SelectedIndex = If(AppConfig.PapelMm = 58, 1, 0)
        chkCortar.Checked = AppConfig.CortarPapel
        chkCajon.Checked = AppConfig.AbrirCajon
        lblNota.Text = "La configuración se guarda solo en esta computadora, en:" & vbCrLf & AppConfig.Archivo &
                       vbCrLf & vbCrLf & "Los cambios de impuesto y descuento se aplican al volver a abrir la pantalla de Ventas."

        If SoloConexion Then
            gbNegocio.Visible = False
            gbImpresora.Visible = False
            lblNota.Visible = False
            label8.Text = "CONEXIÓN A MYSQL"
            Dim esc As Double = DeviceDpi / 96.0
            Dim px As Func(Of Integer, Integer) = Function(v) CInt(Math.Round(v * esc))
            btnGuardar.Location = New Point(gbBd.Left, gbBd.Bottom + px(12))
            btnCerrar.Location = New Point(btnGuardar.Right + px(14), gbBd.Bottom + px(12))
            ClientSize = New Size(gbBd.Right + px(20), btnGuardar.Bottom + px(16))
            FormBorderStyle = FormBorderStyle.FixedDialog
            MaximizeBox = False
            MinimizeBox = False
            AutoScroll = False
        End If
    End Sub

    ' ------------------------------------------------------------------
    ' Pasar lo escrito en pantalla a la configuración en memoria
    ' ------------------------------------------------------------------

    Private Function AplicarBd() As Boolean
        Dim puerto As Integer
        If Not Integer.TryParse(txtPuerto.Text.Trim(), puerto) OrElse puerto < 1 OrElse puerto > 65535 Then
            Util.Advertir("El puerto debe ser un número (normalmente 3306).", "Configuración")
            txtPuerto.Focus()
            Return False
        End If
        If txtServidor.Text.Trim() = "" OrElse txtUsuarioBd.Text.Trim() = "" OrElse txtBase.Text.Trim() = "" Then
            Util.Advertir("Servidor, usuario y nombre de la base son obligatorios.", "Configuración")
            Return False
        End If
        AppConfig.BdServidor = txtServidor.Text.Trim()
        AppConfig.BdPuerto = puerto
        AppConfig.BdUsuario = txtUsuarioBd.Text.Trim()
        AppConfig.BdClave = txtClaveBd.Text
        AppConfig.BdNombre = txtBase.Text.Trim()
        Return True
    End Function

    Private Sub AplicarImpresora()
        AppConfig.ImpresoraNombre = If(cmbImpresora.SelectedIndex <= 0, "", cmbImpresora.SelectedItem.ToString())
        AppConfig.ImpresoraModo = If(cmbModo.SelectedIndex = 1, "WINDOWS", "ESCPOS")
        AppConfig.PapelMm = If(cmbPapel.SelectedIndex = 1, 58, 80)
        AppConfig.CortarPapel = chkCortar.Checked
        AppConfig.AbrirCajon = chkCajon.Checked
    End Sub

    Private Function AplicarNegocio() As Boolean
        Dim impuesto As Decimal, descuento As Decimal
        If Not Util.LeerDecimal(txtImpuesto.Text, impuesto) OrElse impuesto < 0 OrElse impuesto > 100 Then
            Util.Advertir("El impuesto debe ser un porcentaje entre 0 y 100.", "Configuración")
            txtImpuesto.Focus()
            Return False
        End If
        If Not Util.LeerDecimal(txtDescuento.Text, descuento) OrElse descuento < 0 OrElse descuento > 100 Then
            Util.Advertir("El descuento debe ser un porcentaje entre 0 y 100.", "Configuración")
            txtDescuento.Focus()
            Return False
        End If
        AppConfig.NegocioNombre = txtNegocio.Text.Trim()
        AppConfig.NegocioDireccion = txtDireccion.Text.Trim()
        AppConfig.NegocioTelefono = txtTelefono.Text.Trim()
        AppConfig.NegocioRuc = txtRuc.Text.Trim()
        AppConfig.TicketMensaje = txtMensaje.Text.Trim()
        AppConfig.Moneda = txtMoneda.Text.Trim()
        AppConfig.ImpuestoPorc = impuesto
        AppConfig.DescuentoPorc = descuento
        Return True
    End Function

    ' ------------------------------------------------------------------
    ' Botones
    ' ------------------------------------------------------------------

    Private Sub btnProbar_Click(sender As Object, e As EventArgs) Handles btnProbar.Click
        If Not AplicarBd() Then Return
        Try
            Cursor = Cursors.WaitCursor
            BD.AsegurarEsquema()
            lblBd.ForeColor = Tema.Exito
            lblBd.Text = "Conexión correcta. La base """ & AppConfig.BdNombre & """ está lista. Presione Guardar."
        Catch ex As Exception
            lblBd.ForeColor = Tema.Peligro
            lblBd.Text = BD.MensajeError(ex)
        Finally
            Cursor = Cursors.Default
        End Try
    End Sub

    Private Sub btnGuardar_Click(sender As Object, e As EventArgs) Handles btnGuardar.Click
        If Not SoloConexion Then
            Try
                Seguridad.ExigirAdministrador("cambiar la configuración")
            Catch ex As Exception
                Util.Advertir(BD.MensajeError(ex), "Configuración")
                Return
            End Try
        End If
        If Not AplicarBd() Then Return
        If Not SoloConexion Then
            If Not AplicarNegocio() Then Return
            AplicarImpresora()
        End If
        Try
            AppConfig.Guardar()
            Util.Informar("Configuración guardada.", "Configuración")
            If SoloConexion Then Me.Close()
        Catch ex As Exception
            Util.Advertir("No se pudo guardar la configuración." & vbCrLf & ex.Message, "Configuración")
        End Try
    End Sub

    Private Sub btnPrueba_Click(sender As Object, e As EventArgs) Handles btnPrueba.Click
        If Not AplicarNegocio() Then Return
        AplicarImpresora()
        Try
            ImpresorTicket.Imprimir(ImpresorTicket.ComponerPrueba())
        Catch ex As Exception
            Util.Advertir("No se pudo imprimir." & vbCrLf & ex.Message, "Impresora")
        End Try
    End Sub

    Private Sub btnVista_Click(sender As Object, e As EventArgs) Handles btnVista.Click
        If Not AplicarNegocio() Then Return
        AplicarImpresora()
        ImpresorTicket.VistaPrevia(Me, ImpresorTicket.ComponerPrueba())
    End Sub

    Private Sub btnCajon_Click(sender As Object, e As EventArgs) Handles btnCajon.Click
        AplicarImpresora()
        Try
            ImpresorTicket.AbrirCajon()
        Catch ex As Exception
            Util.Advertir("No se pudo abrir el cajón." & vbCrLf & ex.Message, "Impresora")
        End Try
    End Sub

    Private Sub btnCerrar_Click(sender As Object, e As EventArgs) Handles btnCerrar.Click
        Me.Close()
    End Sub

End Class
