''' <summary>
''' Facturación fiscal (Honduras, SAR): activarla, tasas de ISV, establecimiento y punto de
''' emisión de esta caja, autorizaciones (CAI con su rango) y libro de ventas. Solo administradores.
''' </summary>
Public Class PantallaFiscal
    Inherits Form

    Private Const TituloPantalla As String = "Facturación"

    Private ReadOnly _chkActivo As New CheckBox()
    Private ReadOnly _txtGeneral As New TextBox()
    Private ReadOnly _txtEspecial As New TextBox()
    Private ReadOnly _txtEstablecimiento As New TextBox()
    Private ReadOnly _txtPunto As New TextBox()
    Private ReadOnly _avisos As Label
    Private ReadOnly _grilla As DataGridView
    Private ReadOnly _desde As New DateTimePicker()
    Private ReadOnly _hasta As New DateTimePicker()

    Public Sub New()
        Ui.IniciarPantalla(Me)
        Text = TituloPantalla

        Dim titulo As Label = Ui.Titulo("Facturación con CAI")
        _avisos = Ui.Etiqueta("", False, 9.5F)
        _avisos.Dock = DockStyle.Top
        _avisos.Height = 44

        ' ---- Tarjeta de ajustes
        Dim tarjeta As Panel = Ui.Tarjeta()
        tarjeta.Dock = DockStyle.Top
        tarjeta.Height = 168
        tarjeta.Padding = New Padding(20, 12, 20, 12)

        _chkActivo.Text = "Facturar con CAI del SAR (Honduras)"
        _chkActivo.AutoSize = False
        _chkActivo.Dock = DockStyle.Top
        _chkActivo.Height = 28
        _chkActivo.Font = New Font("Segoe UI Semibold", 10.0F)

        Dim explica As Label = Ui.Etiqueta(
            "Cada venta recibe el siguiente número del CAI vigente y el ticket sale como factura. El RTN del negocio se pone en Configuración. " &
            "Revise con su contador que la factura cumpla con lo que pide el SAR.", True, 9.0F)
        explica.Dock = DockStyle.Top : explica.Height = 40

        Dim btnGuardar As Button = Ui.Boton("Guardar", Ui.EstiloBoton.Primario, Tema.IcoGuardar, 120)
        AddHandler btnGuardar.Click, AddressOf GuardarAjustes
        Dim campos As FlowLayoutPanel = Ui.Fila(58,
            Campo("ISV general (%)", _txtGeneral, 110),
            Campo("ISV especial (%)", _txtEspecial, 110),
            Campo("Establecimiento", _txtEstablecimiento, 110),
            Campo("Punto de emisión", _txtPunto, 110),
            Abajo(btnGuardar))
        _txtEstablecimiento.MaxLength = 3
        _txtPunto.MaxLength = 3
        Dim nota As Label = Ui.Etiqueta("Establecimiento y punto de emisión son de esta caja; cada caja tiene el suyo.", True, 8.5F)
        nota.Dock = DockStyle.Top : nota.Height = 20

        tarjeta.Controls.Add(nota)
        tarjeta.Controls.Add(campos)
        tarjeta.Controls.Add(explica)
        tarjeta.Controls.Add(_chkActivo)

        ' ---- Autorizaciones
        Dim lista As Panel = Ui.Tarjeta()
        lista.Dock = DockStyle.Fill
        Dim lblLista As Label = Ui.Etiqueta("Autorizaciones (CAI)", False, 10.5F, True)
        lblLista.Dock = DockStyle.Top : lblLista.Height = 28

        Dim btnAgregar As Button = Ui.Boton("Agregar CAI…", Ui.EstiloBoton.Primario, Tema.IcoAgregar, 140)
        Dim btnDesactivar As Button = Ui.Boton("Desactivar", Ui.EstiloBoton.Peligro, Tema.IcoAnular, 130)
        AddHandler btnAgregar.Click, AddressOf AgregarCai
        AddHandler btnDesactivar.Click, AddressOf Desactivar

        _desde.Format = DateTimePickerFormat.Short : _desde.Width = 120
        _hasta.Format = DateTimePickerFormat.Short : _hasta.Width = 120
        _desde.AccessibleName = "Libro de ventas desde"
        _hasta.AccessibleName = "Libro de ventas hasta"
        _desde.Value = New Date(DateTime.Today.Year, DateTime.Today.Month, 1)
        _hasta.Value = DateTime.Today
        _desde.Margin = New Padding(24, 5, 6, 0)
        _hasta.Margin = New Padding(0, 5, 8, 0)
        Dim lblLibro As Label = Ui.Etiqueta("Libro de ventas:", True, 9.0F)
        lblLibro.Width = 110 : lblLibro.Height = 34 : lblLibro.Margin = New Padding(24, 0, 0, 0)
        Dim btnLibro As Button = Ui.Boton("Exportar…", Ui.EstiloBoton.Secundario, Tema.IcoExportar, 120)
        AddHandler btnLibro.Click, AddressOf ExportarLibro
        Dim acciones As FlowLayoutPanel = Ui.Fila(40, btnAgregar, btnDesactivar, lblLibro, _desde, _hasta, btnLibro)

        _grilla = Ui.Grilla()
        _grilla.AccessibleName = "Autorizaciones"
        Tema.MensajeVacia(_grilla, "Todavía no hay autorizaciones. Use ""Agregar CAI"" con los datos que le dio el SAR.")

        lista.Controls.Add(_grilla)
        lista.Controls.Add(Ui.Espacio(6))
        lista.Controls.Add(acciones)
        lista.Controls.Add(lblLista)

        Controls.Add(lista)
        Controls.Add(Ui.Espacio(14))
        Controls.Add(tarjeta)
        Controls.Add(Ui.Espacio(6))
        Controls.Add(_avisos)
        Controls.Add(titulo)
        Ui.TerminarPantalla(Me)
    End Sub

    ''' <summary>Etiqueta encima de un cuadro de texto, como una columna de la fila.</summary>
    Private Shared Function Campo(texto As String, caja As Control, ancho As Integer) As Panel
        Dim p As New Panel() With {.Width = ancho, .Height = 56, .Margin = New Padding(0, 0, 14, 0)}
        Dim l As Label = Ui.Etiqueta(texto, True, 9.0F)
        l.Dock = DockStyle.Top : l.Height = 22
        caja.Dock = DockStyle.Top
        caja.Font = New Font("Segoe UI", 10.0F)
        caja.AccessibleName = texto
        p.Controls.Add(caja)
        p.Controls.Add(l)
        Return p
    End Function

    Private Shared Function Abajo(c As Control) As Panel
        Dim p As New Panel() With {.Width = c.Width, .Height = 56, .Margin = New Padding(6, 0, 0, 0)}
        c.Dock = DockStyle.Bottom
        p.Controls.Add(c)
        Return p
    End Function

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        Try
            Fiscal.Recargar()
            _chkActivo.Checked = Fiscal.Pais = Fiscal.Honduras
            _txtGeneral.Text = Fiscal.TasaGeneralGuardada.ToString("0.##")
            _txtEspecial.Text = Fiscal.TasaEspecialGuardada.ToString("0.##")
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), TituloPantalla)
        End Try
        _txtEstablecimiento.Text = AppConfig.FiscalEstablecimiento
        _txtPunto.Text = AppConfig.FiscalPuntoEmision
        Cargar()
    End Sub

    Private Sub Cargar()
        Try
            Dim t As DataTable = Fiscal.Autorizaciones()
            _grilla.DataSource = t
            Dim titulos As New Dictionary(Of String, String) From {
                {"documento", "Documento"}, {"cai", "CAI"}, {"establecimiento", "Estab."}, {"punto_emision", "Punto"}, {"rango_desde", "Desde"},
                {"rango_hasta", "Hasta"}, {"siguiente", "Siguiente"}, {"fecha_limite", "Fecha límite"},
                {"disponibles", "Quedan"}, {"estado", "Estado"}}
            For Each c As DataGridViewColumn In _grilla.Columns
                Dim texto As String = Nothing
                If titulos.TryGetValue(c.Name, texto) Then c.HeaderText = texto Else c.Visible = False
            Next
            If _grilla.Columns.Contains("cai") Then _grilla.Columns("cai").FillWeight = 260
            If _grilla.Columns.Contains("fecha_limite") Then _grilla.Columns("fecha_limite").DefaultCellStyle.Format = "dd/MM/yyyy"
            Ui.ColumnasNumero(_grilla, "rango_desde", "rango_hasta", "siguiente", "disponibles")
            MostrarAvisos()
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), TituloPantalla)
        End Try
    End Sub

    Private Sub MostrarAvisos()
        Dim prov As IProveedorFiscal = Fiscal.Proveedor()
        If prov Is Nothing Then
            _avisos.Text = "La facturación con CAI está apagada: los tickets salen como comprobante interno."
            _avisos.ForeColor = Tema.Tenue
            Return
        End If
        Dim lista As List(Of String) = prov.Avisos()
        If lista.Count = 0 Then
            Dim siguiente As String = Fiscal.SiguienteNumeroFiscal()
            _avisos.Text = "Todo en orden. Próxima factura de esta caja: " & siguiente
            _avisos.ForeColor = Tema.Exito
        Else
            _avisos.Text = String.Join("  ", lista)
            _avisos.ForeColor = Tema.Peligro
        End If
    End Sub

    Private Sub GuardarAjustes(sender As Object, e As EventArgs)
        Dim general, especial As Decimal
        If Not Util.LeerDecimal(_txtGeneral.Text, general) OrElse Not Util.LeerDecimal(_txtEspecial.Text, especial) Then
            Util.Advertir("Escriba las tasas como números, por ejemplo 15 y 18.", TituloPantalla)
            Return
        End If
        Dim est As String = _txtEstablecimiento.Text.Trim()
        Dim punto As String = _txtPunto.Text.Trim()
        If Not EsTresDigitos(est) OrElse Not EsTresDigitos(punto) Then
            Util.Advertir("El establecimiento y el punto de emisión son de 3 dígitos (por ejemplo 000 y 001).", TituloPantalla)
            Return
        End If
        If _chkActivo.Checked AndAlso Not New FiscalHonduras().IdentificacionValida(AppConfig.NegocioRuc) Then
            Util.Advertir("Antes de facturar, ponga el RTN del negocio (14 dígitos) en Configuración.", TituloPantalla)
            Return
        End If
        Try
            Fiscal.GuardarAjustes(If(_chkActivo.Checked, Fiscal.Honduras, ""), general, especial)
            AppConfig.FiscalEstablecimiento = est
            AppConfig.FiscalPuntoEmision = punto
            AppConfig.Guardar()
            Util.Informar("Guardado. Las cajas que tengan Ventas abierta deben volver a abrirla para usar estos ajustes.", TituloPantalla)
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), TituloPantalla)
        End Try
        Cargar()
    End Sub

    Private Shared Function EsTresDigitos(texto As String) As Boolean
        Return texto.Length = 3 AndAlso texto.All(AddressOf Char.IsDigit)
    End Function

    Private Sub AgregarCai(sender As Object, e As EventArgs)
        Dim datos As DatosCai = PedirCai(_txtEstablecimiento.Text.Trim(), _txtPunto.Text.Trim())
        If datos Is Nothing Then Return
        Try
            Fiscal.AgregarAutorizacion(datos.Cai, datos.Establecimiento, datos.Punto, datos.Desde, datos.Hasta, datos.FechaLimite, datos.Tipo)
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), TituloPantalla)
        End Try
        Cargar()
    End Sub

    Private Sub Desactivar(sender As Object, e As EventArgs)
        If _grilla.CurrentRow Is Nothing Then
            Util.Advertir("Elija en la lista la autorización que quiere desactivar.", TituloPantalla)
            Return
        End If
        Dim id As Integer = Convert.ToInt32(_grilla.CurrentRow.Cells("id").Value)
        Dim cai As String = Convert.ToString(_grilla.CurrentRow.Cells("cai").Value)
        If Not Ui.Confirmar(Me, "Desactivar CAI",
                            "Ya no se emitirán facturas con el CAI " & cai & ". Las facturas ya emitidas no cambian." & vbCrLf & vbCrLf &
                            "Úselo si registró el CAI con un error o si el SAR lo dio de baja.", "Desactivar", True) Then Return
        Try
            Fiscal.DesactivarAutorizacion(id)
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), TituloPantalla)
        End Try
        Cargar()
    End Sub

    Private Sub ExportarLibro(sender As Object, e As EventArgs)
        If _hasta.Value.Date < _desde.Value.Date Then
            Util.Advertir("La fecha final es anterior a la inicial.", TituloPantalla)
            Return
        End If
        Dim t As DataTable
        Try
            t = Fiscal.LibroVentas(_desde.Value.Date, _hasta.Value.Date)
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), TituloPantalla)
            Return
        End Try
        If t.Rows.Count = 0 Then
            Util.Advertir("No hay facturas en esas fechas.", TituloPantalla)
            Return
        End If
        Using d As New SaveFileDialog()
            d.Filter = "Libro de Excel (*.xlsx)|*.xlsx|PDF para imprimir (*.pdf)|*.pdf|Texto separado por comas (*.csv)|*.csv"
            ' Documentos\Sistema de Venta\Libro de ventas\<año>-<mes>, con un nombre que se entiende.
            Dim sugerida As String = Documentos.RutaReporte("Libro de ventas", "Libro de ventas del " & _desde.Value.ToString("dd-MM-yyyy") &
                                                            " al " & _hasta.Value.ToString("dd-MM-yyyy"))
            d.InitialDirectory = IO.Path.GetDirectoryName(sugerida)
            d.FileName = IO.Path.GetFileNameWithoutExtension(sugerida) & ".xlsx"
            If Ui.MostrarModal(d, Me) <> DialogResult.OK Then Return
            Try
                If d.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase) Then
                    Util.GuardarCsv(t, d.FileName)
                Else
                    ' Tres hojas (o tres secciones del PDF): el libro, el resumen para la declaración del ISV y la numeración.
                    Fiscal.ExportarLibro(d.FileName, _desde.Value.Date, _hasta.Value.Date)
                End If
                Util.Informar("Archivo guardado:" & vbCrLf & d.FileName, TituloPantalla)
            Catch ex As Exception
                Util.Advertir("No se pudo guardar el archivo." & vbCrLf & BD.MensajeError(ex, "Si el archivo está abierto en Excel, ciérrelo e intente de nuevo."), TituloPantalla)
            End Try
        End Using
    End Sub

    ' ------------------------------------------------------------------ diálogo "Agregar CAI"

    Private NotInheritable Class DatosCai
        Public Cai As String
        Public Establecimiento As String
        Public Punto As String
        Public Desde As Integer
        Public Hasta As Integer
        Public FechaLimite As Date
        Public Tipo As String = Fiscal.TipoFactura
    End Class

    ''' <summary>Pide los datos de la resolución del SAR. Devuelve Nothing si se cancela.</summary>
    Private Function PedirCai(establecimiento As String, punto As String) As DatosCai
        Using f As New Form()
            f.SuspendLayout()
            f.Text = "Agregar CAI"
            f.FormBorderStyle = FormBorderStyle.FixedDialog
            f.MaximizeBox = False : f.MinimizeBox = False : f.ShowIcon = False : f.ShowInTaskbar = False
            f.StartPosition = FormStartPosition.CenterParent
            f.BackColor = Color.White
            f.Font = New Font("Segoe UI", 10.0F)
            f.ClientSize = New Size(460, 390)
            f.Padding = New Padding(20, 14, 20, 16)

            Dim explica As Label = Ui.Etiqueta("Copie los datos tal como vienen en la resolución del SAR.", True, 9.5F)
            explica.Dock = DockStyle.Top : explica.Height = 30
            Dim txtCai As New TextBox() With {.CharacterCasing = CharacterCasing.Upper, .MaxLength = 37}
            Dim txtEst As New TextBox() With {.Text = establecimiento, .MaxLength = 3}
            Dim txtPun As New TextBox() With {.Text = punto, .MaxLength = 3}
            Dim txtDesde As New TextBox() With {.Text = "1", .MaxLength = 8}
            Dim txtHasta As New TextBox() With {.MaxLength = 8}
            Dim fecha As New DateTimePicker() With {.Format = DateTimePickerFormat.Short, .Value = DateTime.Today.AddMonths(6)}

            Dim cmbTipo As New ComboBox() With {.DropDownStyle = ComboBoxStyle.DropDownList, .AccessibleName = "Tipo de documento"}
            cmbTipo.Items.AddRange(New Object() {"Facturas (01)", "Notas de crédito (06)"})
            cmbTipo.SelectedIndex = 0
            Dim filaTipo As FlowLayoutPanel = Ui.Fila(58, Campo("Documento que autoriza", cmbTipo, 240))
            Dim filaCai As FlowLayoutPanel = Ui.Fila(58, Campo("CAI (XXXXXX-XXXXXX-XXXXXX-XXXXXX-XXXXXX-XX)", txtCai, 410))
            Dim filaPunto As FlowLayoutPanel = Ui.Fila(58, Campo("Establecimiento", txtEst, 120), Campo("Punto de emisión", txtPun, 120))
            Dim panelFecha As New Panel() With {.Width = 140, .Height = 56, .Margin = New Padding(0, 0, 14, 0)}
            Dim lblFecha As Label = Ui.Etiqueta("Fecha límite", True, 9.0F)
            lblFecha.Dock = DockStyle.Top : lblFecha.Height = 22
            fecha.Dock = DockStyle.Top
            fecha.AccessibleName = "Fecha límite de emisión"
            panelFecha.Controls.Add(fecha)
            panelFecha.Controls.Add(lblFecha)
            Dim filaRango As FlowLayoutPanel = Ui.Fila(58, Campo("Número inicial", txtDesde, 120), Campo("Número final", txtHasta, 120), panelFecha)

            Dim ok As Button = Ui.Boton("Agregar", Ui.EstiloBoton.Primario, 0, 110)
            Dim cancelar As Button = Ui.Boton("Cancelar", Ui.EstiloBoton.Secundario, 0, 110)
            ok.DialogResult = DialogResult.OK
            cancelar.DialogResult = DialogResult.Cancel
            Dim botones As New FlowLayoutPanel() With {.Dock = DockStyle.Bottom, .Height = 38, .FlowDirection = FlowDirection.RightToLeft}
            botones.Controls.Add(ok) : botones.Controls.Add(cancelar)
            f.AcceptButton = ok : f.CancelButton = cancelar

            f.Controls.Add(botones)
            f.Controls.Add(filaRango)
            f.Controls.Add(filaPunto)
            f.Controls.Add(filaCai)
            f.Controls.Add(filaTipo)
            f.Controls.Add(explica)
            f.AutoScaleDimensions = New SizeF(96.0F, 96.0F)
            f.AutoScaleMode = AutoScaleMode.Dpi
            f.ResumeLayout(False)
            Tema.Aplicar(f)
            AddHandler f.Shown, Sub(s As Object, ev As EventArgs) txtCai.Focus()

            Do
                If Ui.MostrarModal(f, Me) <> DialogResult.OK Then Return Nothing
                Dim desde, hasta As Integer
                Dim problema As String = ""
                If Not Fiscal.CaiValido(txtCai.Text) Then
                    problema = "El CAI debe tener el formato XXXXXX-XXXXXX-XXXXXX-XXXXXX-XXXXXX-XX (números y letras de la A a la F)."
                ElseIf Not EsTresDigitos(txtEst.Text.Trim()) OrElse Not EsTresDigitos(txtPun.Text.Trim()) Then
                    problema = "El establecimiento y el punto de emisión son de 3 dígitos (por ejemplo 000 y 001)."
                ElseIf Not Integer.TryParse(txtDesde.Text.Trim(), desde) OrElse Not Integer.TryParse(txtHasta.Text.Trim(), hasta) OrElse
                       desde < 1 OrElse hasta < desde Then
                    problema = "Escriba el rango autorizado: solo el número final de 8 dígitos de la primera y la última factura (por ejemplo 1 y 500)."
                ElseIf fecha.Value.Date < DateTime.Today Then
                    problema = "La fecha límite de emisión ya pasó."
                End If
                If problema = "" Then
                    Return New DatosCai() With {.Cai = txtCai.Text.Trim(), .Establecimiento = txtEst.Text.Trim(), .Punto = txtPun.Text.Trim(),
                                                .Desde = desde, .Hasta = hasta, .FechaLimite = fecha.Value.Date,
                                                .Tipo = If(cmbTipo.SelectedIndex = 1, Fiscal.TipoNotaCredito, Fiscal.TipoFactura)}
                End If
                Ui.Mensaje(f, problema, "Agregar CAI", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Loop
        End Using
    End Function

End Class
