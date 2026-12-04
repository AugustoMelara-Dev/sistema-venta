Imports System.IO

''' <summary>
''' "Acerca de": versión del programa y de la base, y un botón para guardar el diagnóstico (.zip)
''' que se le manda a soporte. Se abre con F1 o tocando el nombre del negocio en el menú.
''' </summary>
Public Module AcercaDe

    Public Sub Mostrar(propietario As IWin32Window)
        Dim resumen As String
        Try
            resumen = Diagnostico.Resumen()
        Catch ex As Exception
            resumen = "No se pudo leer toda la información: " & ex.Message
        End Try
        Using f As New Form()
            f.SuspendLayout()
            f.Text = "Acerca del sistema"
            f.FormBorderStyle = FormBorderStyle.FixedDialog
            f.MaximizeBox = False : f.MinimizeBox = False : f.ShowIcon = False : f.ShowInTaskbar = False
            f.StartPosition = If(propietario Is Nothing, FormStartPosition.CenterScreen, FormStartPosition.CenterParent)
            f.BackColor = Color.White
            f.Font = New Font("Segoe UI", 10.0F)
            f.Padding = New Padding(24, 20, 24, 18)
            f.ClientSize = New Size(560, 430)

            Dim titulo As Label = Ui.Etiqueta("Sistema de venta " & Diagnostico.VersionPrograma(), False, 14.0F, True)
            titulo.Dock = DockStyle.Top
            titulo.Height = 34
            Dim nota As Label = Ui.Etiqueta("Si algo falla, pulse ""Guardar diagnóstico…"" y mande el archivo a quien le da soporte. " &
                                            "No lleva contraseñas ni ventas.", True, 9.0F)
            nota.Dock = DockStyle.Top
            nota.Height = 42

            Dim texto As New TextBox()
            texto.Multiline = True
            texto.ReadOnly = True
            texto.ScrollBars = ScrollBars.Vertical
            texto.BackColor = Color.FromArgb(248, 249, 251)
            texto.BorderStyle = BorderStyle.FixedSingle
            texto.Font = New Font("Consolas", 9.5F)
            texto.Text = resumen.TrimEnd()
            texto.Dock = DockStyle.Fill

            Dim guardar As Button = Ui.Boton("Guardar diagnóstico…", EstiloBoton.Primario, 0, 190)
            Dim cerrar As Button = Ui.Boton("Cerrar", EstiloBoton.Secundario, 0, 110)
            cerrar.DialogResult = System.Windows.Forms.DialogResult.Cancel
            guardar.Margin = New Padding(0) : cerrar.Margin = New Padding(0, 0, 8, 0)
            AddHandler guardar.Click, Sub() GuardarDiagnostico(f)
            Dim botones As New FlowLayoutPanel()
            botones.Dock = DockStyle.Bottom : botones.Height = 52
            botones.Padding = New Padding(0, 14, 0, 0)
            botones.FlowDirection = FlowDirection.RightToLeft
            botones.Controls.Add(guardar) : botones.Controls.Add(cerrar)
            f.CancelButton = cerrar

            f.Controls.Add(texto)
            f.Controls.Add(nota)
            f.Controls.Add(titulo)
            f.Controls.Add(botones)
            f.AutoScaleDimensions = New SizeF(96.0F, 96.0F)
            f.AutoScaleMode = AutoScaleMode.Dpi
            f.ResumeLayout(False)
            Tema.Aplicar(f)
            f.ActiveControl = cerrar
            f.ShowDialog(propietario)
        End Using
    End Sub

    Private Sub GuardarDiagnostico(propietario As Form)
        Using d As New SaveFileDialog()
            d.Title = "Guardar diagnóstico"
            d.Filter = "Archivo comprimido (*.zip)|*.zip"
            d.FileName = "diagnostico-" & Environment.MachineName & "-" & DateTime.Now.ToString("yyyyMMdd-HHmm") & ".zip"
            d.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop)
            If d.ShowDialog(propietario) <> DialogResult.OK Then Return
            Try
                propietario.Cursor = Cursors.WaitCursor
                Diagnostico.Guardar(d.FileName)
                propietario.Cursor = Cursors.Default
                MessageBox.Show(propietario, "Diagnóstico guardado en:" & Environment.NewLine & d.FileName, "Diagnóstico",
                                MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                propietario.Cursor = Cursors.Default
                BD.Registrar(ex)
                MessageBox.Show(propietario, "No se pudo guardar el diagnóstico: " & ex.Message, "Diagnóstico",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End Try
        End Using
    End Sub

End Module
