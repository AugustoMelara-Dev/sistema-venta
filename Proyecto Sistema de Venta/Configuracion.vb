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

    Private _logoVista As PictureBox
    Private _logoQuitar As Button

    ''' <summary>
    ''' Logo del negocio, al lado de Moneda/Impuesto/Descuento. Se guarda en la base en el momento
    ''' (vale para todas las cajas) y sale en tickets, facturas, cortes, cotizaciones, apartados y PDF.
    ''' </summary>
    Private Sub PonerLogo(px As Func(Of Integer, Integer))
        Dim x As Integer = txtMoneda.Right + px(28)
        Dim ancho As Integer = txtNegocio.Right - x
        Dim titulo As Label = Ui.Etiqueta("Logo (tickets y PDF)", True, 9.0F)
        titulo.SetBounds(x, txtMoneda.Top - px(2), ancho, px(20))
        _logoVista = New PictureBox() With {.SizeMode = PictureBoxSizeMode.Zoom, .BorderStyle = BorderStyle.FixedSingle,
                                            .BackColor = Color.White, .AccessibleName = "Logo del negocio"}
        _logoVista.SetBounds(x, titulo.Bottom + px(2), px(110), txtDescuento.Bottom - titulo.Bottom - px(2))
        ' Los botones van en la fila de Impuesto y en la de Descuento, y el Tab los visita en ese orden.
        Dim elegir As Button = Ui.Boton("Elegir logo…", Ui.EstiloBoton.Secundario)
        Dim altoBoton As Integer = Math.Max(txtImpuesto.Height, px(30))
        elegir.SetBounds(_logoVista.Right + px(8), txtImpuesto.Top - (altoBoton - txtImpuesto.Height) \ 2, ancho - _logoVista.Width - px(8), altoBoton)
        _logoQuitar = Ui.Boton("Quitar logo", Ui.EstiloBoton.Secundario)
        _logoQuitar.SetBounds(elegir.Left, txtDescuento.Top - (altoBoton - txtDescuento.Height) \ 2, elegir.Width, altoBoton)
        For Each c As Control In gbNegocio.Controls
            If c.TabIndex > txtImpuesto.TabIndex Then c.TabIndex += 2
        Next
        elegir.TabIndex = txtImpuesto.TabIndex + 1
        txtDescuento.TabIndex = txtImpuesto.TabIndex + 2
        For Each c As Control In gbNegocio.Controls
            If c IsNot txtDescuento AndAlso c IsNot elegir AndAlso c.TabIndex > txtDescuento.TabIndex Then c.TabIndex += 1
        Next
        _logoQuitar.TabIndex = txtDescuento.TabIndex + 1
        AddHandler elegir.Click, Sub(s As Object, ev As EventArgs) ElegirLogo()
        AddHandler _logoQuitar.Click, Sub(s As Object, ev As EventArgs)
                                          If Ui.Mensaje(Me, "¿Quitar el logo de los tickets y los PDF de todas las cajas?", "Logo",
                                                        MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return
                                          Try
                                              Logo.Quitar()
                                              MostrarLogo()
                                          Catch ex As Exception
                                              Util.Advertir(BD.MensajeError(ex), "Logo")
                                          End Try
                                      End Sub
        gbNegocio.Controls.AddRange(New Control() {titulo, _logoVista, elegir, _logoQuitar})
        MostrarLogo()
    End Sub

    Private Sub MostrarLogo()
        If _logoVista Is Nothing Then Return
        Dim anterior As Image = _logoVista.Image
        Try
            Logo.Olvidar()
            _logoVista.Image = Logo.Imagen()
        Catch ex As Exception
            BD.Registrar(ex)
            _logoVista.Image = Nothing
        End Try
        If anterior IsNot Nothing Then anterior.Dispose()
        _logoQuitar.Enabled = _logoVista.Image IsNot Nothing
    End Sub

    Private Sub ElegirLogo()
        Using d As New OpenFileDialog()
            d.Title = "Elegir el logo del negocio"
            d.Filter = "Imágenes (*.png; *.jpg; *.jpeg; *.bmp; *.gif)|*.png;*.jpg;*.jpeg;*.bmp;*.gif"
            If Ui.MostrarModal(d, Me) <> DialogResult.OK Then Return
            Try
                Logo.GuardarArchivo(d.FileName)
                MostrarLogo()
            Catch ex As Exception
                Util.Advertir(If(TypeOf ex Is InvalidOperationException, ex.Message, BD.MensajeError(ex)), "Logo")
            End Try
        End Using
    End Sub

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
            acceso.SetBounds(derecha.Left, derecha.Top, derecha.Width, pxN(136))
            Dim titulo As Label = Ui.Etiqueta("Conexión con el servidor", False, 11.0F, True)
            titulo.SetBounds(pxN(28), pxN(16), derecha.Width - pxN(56), pxN(26))
            Dim texto As Label = Ui.Etiqueta("Solo se cambia al instalar el sistema o si el servidor cambia de lugar.", True, 9.5F)
            texto.SetBounds(pxN(28), pxN(44), derecha.Width - pxN(56), pxN(36))
            texto.TextAlign = ContentAlignment.TopLeft
            Dim cambiar As Button = Ui.Boton("Cambiar conexión", Ui.EstiloBoton.Secundario)
            cambiar.SetBounds(pxN(28), pxN(84), pxN(180), pxN(34))
            AddHandler cambiar.Click, Sub(s As Object, ev As EventArgs) AbrirConexion()
            acceso.Controls.AddRange(New Control() {titulo, texto, cambiar})
            gbNegocio.Parent.Controls.Add(acceso)
            Tema.Aplicar(acceso)

            ' Debajo, la báscula de etiquetas (vale para todas las cajas). Todo junto para que entre en 1024x768.
            Dim bascula As Panel = Ui.Tarjeta()
            bascula.SetBounds(derecha.Left, derecha.Top + pxN(148), derecha.Width, derecha.Height - pxN(148))
            Dim tituloB As Label = Ui.Etiqueta("Báscula, precios y restaurante", False, 11.0F, True)
            tituloB.SetBounds(pxN(28), pxN(16), derecha.Width - pxN(56), pxN(26))
            _estadoBascula = Ui.Etiqueta("", True, 9.5F)
            _estadoBascula.SetBounds(pxN(28), pxN(42), derecha.Width - pxN(56), pxN(40))
            _estadoBascula.TextAlign = ContentAlignment.TopLeft
            Dim configurar As Button = Ui.Boton("Configurar báscula…", Ui.EstiloBoton.Secundario)
            configurar.SetBounds(pxN(28), pxN(86), pxN(200), pxN(32))
            AddHandler configurar.Click, Sub(s As Object, ev As EventArgs) ConfigurarBascula()
            ' Al lado, precios con o sin ISV (también para todas las cajas).
            Dim btnPrecios As Button = Ui.Boton("Precios con o sin ISV…", Ui.EstiloBoton.Secundario)
            btnPrecios.SetBounds(pxN(240), pxN(86), pxN(220), pxN(32))
            AddHandler btnPrecios.Click, Sub(s As Object, ev As EventArgs) CambiarPrecios()
            ' Abajo, el restaurante: mesas y comandas (para todas las cajas).
            Dim chkMesas As New CheckBox() With {.Text = "Restaurante: mesas y comandas", .AutoSize = False,
                                                 .Size = New Size(derecha.Width - pxN(56), pxN(26)),
                                                 .Font = New Font("Segoe UI", 9.5F), .Location = New Point(pxN(28), pxN(124))}
            Try
                chkMesas.Checked = Comandas.Activo()
            Catch ex As Exception
                BD.Registrar(ex)
            End Try
            AddHandler chkMesas.CheckedChanged, Sub(s As Object, ev As EventArgs)
                                                    Try
                                                        Comandas.Activar(chkMesas.Checked)
                                                        Util.Informar(If(chkMesas.Checked, "El botón Mesas aparece en el menú al volver a iniciar sesión.",
                                                                         "El botón Mesas deja de verse al volver a iniciar sesión."), "Restaurante")
                                                    Catch ex As Exception
                                                        Util.Advertir(BD.MensajeError(ex), "Restaurante")
                                                    End Try
                                                End Sub
            PonerLogo(pxN)

            bascula.Controls.AddRange(New Control() {tituloB, _estadoBascula, configurar, btnPrecios, chkMesas})
            gbNegocio.Parent.Controls.Add(bascula)
            Tema.Aplicar(bascula)
            MostrarBascula()
        End If

        If SoloConexion Then
            gbNegocio.Visible = False
            gbImpresora.Visible = False
            lblNota.Visible = False
            label8.Text = "Conexión con el servidor"
            Text = "Conexión con el servidor"
            Dim esc As Double = DeviceDpi / 96.0
            Dim px As Func(Of Integer, Integer) = Function(v) CInt(Math.Round(v * esc))
            lblBd.Width = Math.Min(lblBd.Width, gbBd.ClientSize.Width - lblBd.Left - px(12))
            lblBd.Height = lblBd.GetPreferredSize(New Size(lblBd.Width, 0)).Height
            gbBd.Height = Math.Max(gbBd.Height, lblBd.Bottom + px(12))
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

    Private _estadoBascula As Label
    ''' <summary>Pasa todos los precios a "con ISV incluido" o de vuelta (solo administradores).</summary>
    Private Sub CambiarPrecios()
        Dim incluir As Boolean
        Try
            Fiscal.Recargar()
            incluir = Not Fiscal.PreciosConIsv
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Precios")
            Return
        End Try
        Dim pregunta As String = If(incluir,
            "Hoy los precios se escriben sin ISV y el ISV se suma al cobrar." & vbCrLf & vbCrLf &
            "¿Pasar todos los precios a ""ISV incluido""?" & vbCrLf & vbCrLf &
            "Cada precio (y precio por mayor) de los productos con ISV se multiplica por 1 + su tasa: uno de 100.00 al 15 % pasa a 115.00. " &
            "El cliente pagará lo mismo que antes; la diferencia es que la etiqueta ya dice el total.",
            "Hoy los precios de los productos ya traen el ISV (el cliente paga lo que dice la etiqueta)." & vbCrLf & vbCrLf &
            "¿Volver a escribir los precios sin ISV?" & vbCrLf & vbCrLf &
            "Cada precio de los productos con ISV se divide entre 1 + su tasa: uno de 115.00 al 15 % pasa a 100.00, y el ISV se suma al cobrar.")
        If Ui.Mensaje(Me, pregunta & vbCrLf & vbCrLf & "Vale para todas las cajas: vuelvan a abrir Ventas después del cambio.", "Precios",
                           MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) <> DialogResult.Yes Then Return
        Try
            Dim n As Integer = Fiscal.CambiarPreciosConIsv(incluir)
            Util.Informar("Listo: se cambiaron los precios de " & n & " productos.", "Precios")
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Precios")
        End Try
    End Sub

    Private Sub MostrarBascula()
        Try
            Dim modo As String = Bascula.Modo()
            _estadoBascula.Text = If(modo = Bascula.ModoNinguno, "No se usa. Sirve para las etiquetas con código de barras que imprime la báscula de la carnicería, la verdulería o la tienda a granel.",
                                     "Las etiquetas traen el " & modo & " y un código de producto de " & Bascula.DigitosProducto() & " cifras.")
        Catch ex As Exception
            _estadoBascula.Text = BD.MensajeError(ex)
        End Try
    End Sub

    ''' <summary>Qué imprime la báscula en sus etiquetas, con una caja para probar una etiqueta.</summary>
    Private Sub ConfigurarBascula()
        Using f As New Form()
            f.SuspendLayout()
            f.Text = "Báscula de etiquetas"
            f.FormBorderStyle = FormBorderStyle.FixedDialog
            f.MaximizeBox = False : f.MinimizeBox = False : f.ShowIcon = False : f.ShowInTaskbar = False
            f.StartPosition = FormStartPosition.CenterParent
            f.BackColor = Color.White
            f.Font = New Font("Segoe UI", 10.0F)
            f.Padding = New Padding(24, 18, 24, 16)
            f.ClientSize = New Size(520, 430)

            Dim ayuda As Label = Ui.Etiqueta("La báscula imprime un código de 13 cifras que empieza con 2: el código del producto, " &
                                             "el peso en gramos o el precio en centavos (5 cifras) y un dígito de control. " &
                                             "El producto tiene que estar marcado ""por peso o medida"" y su código (o código de barras) " &
                                             "tiene que ser el mismo que tiene en la báscula.", True, 9.5F)
            ayuda.Dock = DockStyle.Top : ayuda.Height = 96 : ayuda.TextAlign = ContentAlignment.TopLeft
            Dim cmbModo As New ComboBox() With {.DropDownStyle = ComboBoxStyle.DropDownList, .Dock = DockStyle.Top}
            cmbModo.Items.AddRange(New Object() {"No uso báscula", "Las etiquetas traen el peso", "Las etiquetas traen el precio"})
            Dim cmbDigitos As New ComboBox() With {.DropDownStyle = ComboBoxStyle.DropDownList, .Dock = DockStyle.Top}
            cmbDigitos.Items.AddRange(New Object() {"4 cifras", "5 cifras (lo más común)", "6 cifras"})
            Dim txtPrueba As New TextBox() With {.Dock = DockStyle.Top, .MaxLength = 20, .AccessibleName = "Etiqueta de prueba"}
            Dim lblPrueba As Label = Ui.Etiqueta("", True, 9.5F)
            lblPrueba.Dock = DockStyle.Top : lblPrueba.Height = 44 : lblPrueba.TextAlign = ContentAlignment.TopLeft
            Try
                Dim modo As String = Bascula.Modo()
                cmbModo.SelectedIndex = If(modo = Bascula.ModoPeso, 1, If(modo = Bascula.ModoPrecio, 2, 0))
                cmbDigitos.SelectedIndex = Bascula.DigitosProducto() - 4
            Catch ex As Exception
                Util.Advertir(BD.MensajeError(ex), "Báscula")
                Return
            End Try
            Dim modoElegido As Func(Of String) = Function() If(cmbModo.SelectedIndex = 1, Bascula.ModoPeso, If(cmbModo.SelectedIndex = 2, Bascula.ModoPrecio, Bascula.ModoNinguno))
            Dim probar As Action =
                Sub()
                    If txtPrueba.Text.Trim() = "" Then
                        lblPrueba.Text = "Escanee aquí una etiqueta para ver qué entiende el sistema."
                        Return
                    End If
                    Dim l As LecturaBascula = Bascula.Leer(txtPrueba.Text, modoElegido(), cmbDigitos.SelectedIndex + 4)
                    If l Is Nothing Then
                        lblPrueba.Text = "No es una etiqueta de báscula con este formato (13 cifras, empieza con 2, dígito de control correcto)."
                        Return
                    End If
                    Dim p As DataRow = Nothing
                    Try
                        p = Bascula.Producto(l.Codigo)
                    Catch ex As Exception
                        BD.Registrar(ex)
                    End Try
                    lblPrueba.Text = "Producto " & l.Codigo & If(p Is Nothing, " (no existe en el sistema)", " = " & Convert.ToString(p("descripcion"))) &
                                     ", " & If(l.EsPrecio, "precio " & ImpresorTicket.Dinero(l.Valor), Cantidades.Texto(l.Valor) & " kg") & "."
                End Sub
            AddHandler txtPrueba.TextChanged, Sub(s As Object, ev As EventArgs) probar()
            AddHandler cmbModo.SelectedIndexChanged, Sub(s As Object, ev As EventArgs) probar()
            AddHandler cmbDigitos.SelectedIndexChanged, Sub(s As Object, ev As EventArgs) probar()
            probar()

            Dim guardar As Button = Ui.Boton("Guardar", Ui.EstiloBoton.Primario, 0, 120)
            Dim cancelar As Button = Ui.Boton("Cancelar", Ui.EstiloBoton.Secundario, 0, 110)
            cancelar.DialogResult = System.Windows.Forms.DialogResult.Cancel
            guardar.Margin = New Padding(0) : cancelar.Margin = New Padding(0, 0, 8, 0)
            Dim botones As New FlowLayoutPanel() With {.Dock = DockStyle.Bottom, .Height = 50, .Padding = New Padding(0, 12, 0, 0),
                                                       .FlowDirection = FlowDirection.RightToLeft}
            botones.Controls.Add(guardar) : botones.Controls.Add(cancelar)
            f.CancelButton = cancelar
            AddHandler guardar.Click,
                Sub(s As Object, ev As EventArgs)
                    Try
                        Bascula.Guardar(modoElegido(), cmbDigitos.SelectedIndex + 4)
                        f.DialogResult = System.Windows.Forms.DialogResult.OK
                    Catch ex As Exception
                        Util.Advertir("No se guardó." & vbCrLf & BD.MensajeError(ex), "Báscula")
                    End Try
                End Sub

            ' Dock Top apila de abajo hacia arriba: se agregan en orden inverso.
            Dim controles As Control() = {ayuda, Ui.Etiqueta("Qué imprime la báscula", True, 9.0F), cmbModo,
                                          Ui.Etiqueta("Cifras del código del producto en la etiqueta", True, 9.0F), cmbDigitos,
                                          Ui.Etiqueta("Probar una etiqueta (escanéela aquí)", True, 9.0F), txtPrueba, lblPrueba}
            For Each c As Control In controles
                If TypeOf c Is Label AndAlso c IsNot ayuda AndAlso c IsNot lblPrueba Then
                    c.Dock = DockStyle.Top : c.Height = 30 : DirectCast(c, Label).TextAlign = ContentAlignment.BottomLeft
                End If
            Next
            For i As Integer = controles.Length - 1 To 0 Step -1
                f.Controls.Add(controles(i))
            Next
            f.Controls.Add(botones)
            f.AutoScaleDimensions = New SizeF(96.0F, 96.0F)
            f.AutoScaleMode = AutoScaleMode.Dpi
            f.ResumeLayout(False)
            Tema.Aplicar(f)
            f.ActiveControl = cmbModo
            If Ui.MostrarModal(f, Me) = System.Windows.Forms.DialogResult.OK Then MostrarBascula()
        End Using
    End Sub

    ''' <summary>Abre la conexión con el servidor en una ventana aparte (solo administradores).</summary>
    Private Sub AbrirConexion()
        Using c As New Configuracion()
            c.SoloConexion = True
            c.StartPosition = FormStartPosition.CenterParent
            Ui.MostrarModal(c, Me)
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
            Using cn As New MySqlConnector.MySqlConnection(BD.CadenaConexion(False))
                cn.Open()
                Using cmd As New MySqlConnector.MySqlCommand("SELECT COUNT(*) FROM information_schema.SCHEMATA WHERE SCHEMA_NAME = @b", cn)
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
