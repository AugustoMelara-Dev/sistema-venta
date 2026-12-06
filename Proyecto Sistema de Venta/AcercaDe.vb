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
        Dim instalador As String = ""
        Using f As New Form()
            f.SuspendLayout()
            f.Text = "Acerca del sistema"
            f.FormBorderStyle = FormBorderStyle.FixedDialog
            f.MaximizeBox = False : f.MinimizeBox = False : f.ShowIcon = False : f.ShowInTaskbar = False
            f.StartPosition = If(propietario Is Nothing, FormStartPosition.CenterScreen, FormStartPosition.CenterParent)
            f.BackColor = Color.White
            f.Font = New Font("Segoe UI", 10.0F)
            f.Padding = New Padding(24, 20, 24, 18)
            f.ClientSize = New Size(620, 430)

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
            ' Solo el administrador puede actualizar el programa.
            Dim actualizar As Button = Ui.Boton("Buscar actualizaciones…", EstiloBoton.Secundario, 0, 200)
            actualizar.Margin = New Padding(0, 0, 8, 0)
            actualizar.Visible = Seguridad.EsAdministrador
            AddHandler actualizar.Click, Sub()
                                             instalador = BuscarActualizacion(f)
                                             If instalador <> "" Then f.Close()
                                         End Sub
            Dim botones As New FlowLayoutPanel()
            botones.Dock = DockStyle.Bottom : botones.Height = 52
            botones.Padding = New Padding(0, 14, 0, 0)
            botones.FlowDirection = FlowDirection.RightToLeft
            botones.Controls.Add(guardar) : botones.Controls.Add(cerrar) : botones.Controls.Add(actualizar)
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
            If instalador = "" Then Return
        End Using
        ' Se cierra el programa (si queda una venta a medias, el cajero puede cancelar) y se instala.
        Dim salir As New System.ComponentModel.CancelEventArgs()
        Application.Exit(salir)
        If salir.Cancel Then
            MessageBox.Show(propietario, "La actualización quedó descargada; se instalará la próxima vez que la pida.",
                            "Actualización", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If
        Try
            Actualizaciones.Instalar(instalador)
        Catch ex As Exception
            BD.Registrar(ex)
            MessageBox.Show("No se pudo abrir el instalador: " & ex.Message & Environment.NewLine & instalador,
                            "Actualización", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
    End Sub

    ''' <summary>
    ''' Pregunta a GitHub, muestra qué trae la versión nueva y, si el administrador acepta, baja el
    ''' instalador y comprueba su suma. Devuelve la ruta del instalador, o "" si no se va a instalar.
    ''' </summary>
    Private Function BuscarActualizacion(f As Form) As String
        Dim nueva As VersionDisponible
        f.Cursor = Cursors.WaitCursor
        Try
            nueva = Actualizaciones.Buscar()
        Catch ex As Exception
            f.Cursor = Cursors.Default
            MessageBox.Show(f, "No se pudo preguntar por versiones nuevas (¿hay internet?)." & Environment.NewLine & ex.Message,
                            "Actualizaciones", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return ""
        End Try
        f.Cursor = Cursors.Default
        Actualizaciones.Disponible = nueva
        If nueva Is Nothing Then
            MessageBox.Show(f, "Ya tiene la última versión (" & Actualizaciones.VersionActual().ToString(3) & ").",
                            "Actualizaciones", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return ""
        End If
        Dim notas As String = nueva.Notas.Trim()
        If notas.Length > 900 Then notas = notas.Substring(0, 900) & "…"
        Dim pregunta As String = "Hay una versión nueva: " & nueva.Version.ToString(3) &
                                 " (tiene la " & Actualizaciones.VersionActual().ToString(3) & ")." & Environment.NewLine & Environment.NewLine &
                                 If(notas = "", "", notas & Environment.NewLine & Environment.NewLine) &
                                 "Antes de actualizar conviene sacar una copia de seguridad. Al instalar, el programa se cierra y vuelve a abrir solo." &
                                 Environment.NewLine & Environment.NewLine & "¿Descargar e instalar ahora?"
        If MessageBox.Show(f, pregunta, "Actualizaciones", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return ""
        f.Cursor = Cursors.WaitCursor
        f.Enabled = False
        Try
            Return Actualizaciones.Descargar(nueva)
        Catch ex As Exception
            BD.Registrar(ex)
            f.Enabled = True
            f.Cursor = Cursors.Default
            Dim mas As String = If(nueva.Pagina <> "", Environment.NewLine & Environment.NewLine & "Página de la versión: " & nueva.Pagina, "")
            MessageBox.Show(f, ex.Message & mas, "Actualizaciones", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return ""
        Finally
            f.Enabled = True
            f.Cursor = Cursors.Default
        End Try
    End Function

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
