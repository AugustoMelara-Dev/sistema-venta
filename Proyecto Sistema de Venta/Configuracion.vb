Imports System.Drawing.Printing

''' <summary>
''' Configuración del sistema: datos del negocio para el ticket e impresora.
''' La conexión con el servidor de datos es un paso de instalación: no se muestra aquí,
''' se abre aparte con "Cambiar conexión" (o desde el inicio de sesión si no hay conexión).
''' Se guarda en un archivo local (ver AppConfig).
''' </summary>
Public Class Configuracion

    ''' <summary>Cuando se abre desde el inicio de sesión solo se muestra la conexión a MySQL.</summary>
    Public Property SoloConexion As Boolean = False

    Private Sub Configuracion_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Tema.Aplicar(Me)
        btnCerrar.Visible = SoloConexion
        lblAyuda.Text = "Impresora de tickets: impresoras térmicas de 58 u 80 mm (Epson, Xprinter, 3nStar, Bixolon...). " &
                        "Impresora normal: cualquier otra impresora, o para guardar el ticket en PDF."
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
        ' El impuesto sin factura y el descuento son iguales en todas las cajas (tabla ajustes).
        _impuestoGuardado = AppConfig.ImpuestoPorc
        _descuentoGuardado = AppConfig.DescuentoPorc
        If Not SoloConexion Then
            Try
                _impuestoGuardado = Ventas.TasaSinFactura()
                _descuentoGuardado = Ventas.DescuentoPermitido()
            Catch ex As Exception
                BD.Registrar(ex)
            End Try
        End If
        txtImpuesto.Text = _impuestoGuardado.ToString("0.##")
        txtDescuento.Text = _descuentoGuardado.ToString("0.##")

        cmbImpresora.Items.Add("(ninguna)")
        For Each nombre As String In PrinterSettings.InstalledPrinters
            cmbImpresora.Items.Add(nombre)
        Next
        cmbImpresora.SelectedIndex = Math.Max(0, cmbImpresora.Items.IndexOf(AppConfig.ImpresoraNombre))
        cmbModo.SelectedIndex = If(AppConfig.ImpresoraModo = "WINDOWS", 1, 0)
        cmbPapel.SelectedIndex = If(AppConfig.PapelMm = 58, 1, 0)
        chkCortar.Checked = AppConfig.CortarPapel
        chkCajon.Checked = AppConfig.AbrirCajon
        lblNota.Text = "El impuesto y el descuento valen para todas las cajas y se aplican al volver a abrir Ventas."

        If Not SoloConexion Then
            ' La conexión no está a la vista: en su lugar va Negocio y, a la derecha, un acceso discreto.
            Dim escN As Double = DeviceDpi / 96.0
            Dim pxN As Func(Of Integer, Integer) = Function(v) CInt(Math.Round(v * escN))
            Dim derecha As Rectangle = gbNegocio.Bounds
            gbBd.Visible = False
            gbNegocio.Location = gbBd.Location
            Dim acceso As Panel = Ui.Tarjeta()
            acceso.SetBounds(derecha.Left, derecha.Top, derecha.Width, pxN(150))
            Dim titulo As Label = Ui.Etiqueta("Conexión con el servidor", False, 11.0F, True)
            titulo.SetBounds(pxN(28), pxN(20), derecha.Width - pxN(56), pxN(26))
            Dim texto As Label = Ui.Etiqueta("Solo se cambia al instalar el sistema o si el servidor cambia de lugar.", True, 9.5F)
            texto.SetBounds(pxN(28), pxN(50), derecha.Width - pxN(56), pxN(40))
            texto.TextAlign = ContentAlignment.TopLeft
            Dim cambiar As Button = Ui.Boton("Cambiar conexión", Ui.EstiloBoton.Secundario)
            cambiar.SetBounds(pxN(28), pxN(96), pxN(180), pxN(36))
            AddHandler cambiar.Click, Sub(s As Object, ev As EventArgs) AbrirConexion()
            acceso.Controls.AddRange(New Control() {titulo, texto, cambiar})
            gbNegocio.Parent.Controls.Add(acceso)
            Tema.Aplicar(acceso)
        End If

        If SoloConexion Then
            gbNegocio.Visible = False
            gbImpresora.Visible = False
            lblNota.Visible = False
            label8.Text = "Conexión con el servidor"
            Text = "Conexión con el servidor"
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

    ''' <summary>Abre la conexión con el servidor en una ventana aparte (solo administradores).</summary>
    Private Sub AbrirConexion()
        Using c As New Configuracion()
            c.SoloConexion = True
            c.StartPosition = FormStartPosition.CenterParent
            c.ShowDialog(Me)
        End Using
    End Sub

    Private Function AplicarBd() As Boolean
        Dim puerto As Integer
        If Not Integer.TryParse(txtPuerto.Text.Trim(), puerto) OrElse puerto < 1 OrElse puerto > 65535 Then
            Util.Advertir("El puerto debe ser un número entre 1 y 65535 (normalmente 3306).", "Conexión con el servidor")
            txtPuerto.Focus()
            Return False
        End If
        If txtServidor.Text.Trim() = "" OrElse txtUsuarioBd.Text.Trim() = "" OrElse txtBase.Text.Trim() = "" Then
            Util.Advertir("Escriba el servidor, el usuario y el nombre de la base.", "Conexión con el servidor")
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
        _impuestoNuevo = impuesto
        _descuentoNuevo = descuento
        Return True
    End Function

    Private _impuestoGuardado, _descuentoGuardado, _impuestoNuevo, _descuentoNuevo As Decimal

    ' ------------------------------------------------------------------
    ' Botones
    ' ------------------------------------------------------------------

    ''' <summary>
    ''' Prueba los datos escritos sin cambiar la conexión del programa: si la prueba falla, o no se
    ''' presiona Guardar, todo sigue conectado como antes.
    ''' </summary>
    Private Sub btnProbar_Click(sender As Object, e As EventArgs) Handles btnProbar.Click
        Dim antes() As String = {AppConfig.BdServidor, AppConfig.BdPuerto.ToString(), AppConfig.BdUsuario, AppConfig.BdClave, AppConfig.BdNombre}
        If Not AplicarBd() Then Return
        Try
            Cursor = Cursors.WaitCursor
            Dim existe As Boolean
            Using cn As New MySql.Data.MySqlClient.MySqlConnection(BD.CadenaConexion(False))
                cn.Open()
                Using cmd As New MySql.Data.MySqlClient.MySqlCommand("SELECT COUNT(*) FROM information_schema.SCHEMATA WHERE SCHEMA_NAME = @b", cn)
                    cmd.Parameters.AddWithValue("@b", AppConfig.BdNombre)
                    existe = Convert.ToInt64(cmd.ExecuteScalar()) > 0
                End Using
            End Using
            lblBd.ForeColor = Tema.Exito
            lblBd.Text = If(existe, "Conexión correcta. Presione Guardar.",
                                    "Conexión correcta. La base """ & AppConfig.BdNombre & """ se creará al guardar y volver a entrar.")
        Catch ex As Exception
            lblBd.ForeColor = Tema.Peligro
            lblBd.Text = BD.MensajeError(ex)
        Finally
            AppConfig.BdServidor = antes(0)
            AppConfig.BdPuerto = Integer.Parse(antes(1))
            AppConfig.BdUsuario = antes(2)
            AppConfig.BdClave = antes(3)
            AppConfig.BdNombre = antes(4)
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
        If SoloConexion AndAlso Not AplicarBd() Then Return
        If Not SoloConexion Then
            If Not AplicarNegocio() Then Return
            AplicarImpresora()
        End If
        Try
            AppConfig.Guardar()
            If Not SoloConexion AndAlso (_impuestoNuevo <> _impuestoGuardado OrElse _descuentoNuevo <> _descuentoGuardado) Then
                Ventas.GuardarAjustes(_impuestoNuevo, _descuentoNuevo)
                _impuestoGuardado = _impuestoNuevo
                _descuentoGuardado = _descuentoNuevo
            End If
            Util.Informar("Configuración guardada.", "Configuración")
            If SoloConexion Then Me.Close()
        Catch ex As Exception
            Util.Advertir("No se pudo guardar la configuración." & vbCrLf & BD.MensajeError(ex), "Configuración")
        End Try
    End Sub

    Private Sub btnPrueba_Click(sender As Object, e As EventArgs) Handles btnPrueba.Click
        If Not AplicarNegocio() Then Return
        AplicarImpresora()
        Try
            ImpresorTicket.Imprimir(ImpresorTicket.ComponerPrueba())
        Catch ex As Exception
            Util.Advertir("No se pudo imprimir." & vbCrLf & BD.MensajeError(ex, "Revise que la impresora esté encendida, conectada y con papel."), "Impresora")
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
            Util.Advertir("No se pudo abrir el cajón." & vbCrLf & BD.MensajeError(ex, "Revise que el cajón esté conectado a la impresora de tickets."), "Impresora")
        End Try
    End Sub

    Private Sub btnCerrar_Click(sender As Object, e As EventArgs) Handles btnCerrar.Click
        Me.Close()
    End Sub

End Class
