''' <summary>
''' Opciones de un producto que no caben en el formulario principal: si lleva stock (o es un
''' servicio), costo, precio por mayor y otros códigos de barras.
''' </summary>
Public Module DialogoOpcionesProducto

    ''' <summary>Muestra y guarda las opciones. Devuelve True si se guardaron.</summary>
    Public Function Editar(propietario As IWin32Window, codigo As String, descripcion As String) As Boolean
        Dim o As OpcionesProducto
        Try
            o = Catalogo.Opciones(codigo)
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Más opciones")
            Return False
        End Try

        Using f As New Form()
            f.SuspendLayout()
            f.Text = "Más opciones: " & descripcion
            f.FormBorderStyle = FormBorderStyle.FixedDialog
            f.MaximizeBox = False : f.MinimizeBox = False : f.ShowIcon = False : f.ShowInTaskbar = False
            f.StartPosition = FormStartPosition.CenterParent
            f.BackColor = Color.White
            f.Font = New Font("Segoe UI", 10.0F)
            f.Padding = New Padding(24, 18, 24, 16)
            f.ClientSize = New Size(460, 680)

            Dim tabla As New TableLayoutPanel() With {.Dock = DockStyle.Fill, .ColumnCount = 2, .AutoSize = False}
            tabla.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50.0F))
            tabla.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50.0F))

            Dim chkStock As New CheckBox() With {.Text = "Lleva stock (desmárquelo para servicios: mano de obra, envíos, recargas)",
                                                 .Checked = o.ControlaStock, .AutoSize = False, .Dock = DockStyle.Fill, .Height = 44}
            Dim txtCosto As New TextBox() With {.Text = o.Costo.ToString("0.00"), .Dock = DockStyle.Fill, .TextAlign = HorizontalAlignment.Right}
            Dim txtMayoreo As New TextBox() With {.Text = If(o.PrecioMayoreo.HasValue, o.PrecioMayoreo.Value.ToString("0.00"), ""), .Dock = DockStyle.Fill, .TextAlign = HorizontalAlignment.Right}
            Dim txtDesde As New TextBox() With {.Text = If(o.MayoreoDesde > 0, o.MayoreoDesde.ToString(), ""), .Dock = DockStyle.Fill, .TextAlign = HorizontalAlignment.Right}
            Dim txtCodigos As New TextBox() With {.Multiline = True, .ScrollBars = ScrollBars.Vertical, .Dock = DockStyle.Fill,
                                                  .Text = String.Join(Environment.NewLine, o.CodigosExtra)}
            Dim chkFraccion As New CheckBox() With {.Text = "Se vende por peso o medida (acepta decimales: 1.5 kg)",
                                                    .Checked = o.Fraccionable, .AutoSize = False, .Dock = DockStyle.Fill}
            Dim txtUnidad As New TextBox() With {.Text = o.Unidad, .Dock = DockStyle.Fill, .MaxLength = 10}
            Dim chkLotes As New CheckBox() With {.Text = "Lleva lotes con vencimiento (medicinas, alimentos)",
                                                 .Checked = o.UsaLotes, .AutoSize = False, .Dock = DockStyle.Fill}
            Dim chkSeries As New CheckBox() With {.Text = "Lleva número de serie o IMEI", .Checked = o.UsaSeries, .AutoSize = False, .Dock = DockStyle.Fill}
            Dim txtGarantia As New TextBox() With {.Text = If(o.GarantiaMeses > 0, o.GarantiaMeses.ToString(), ""), .Width = 60,
                                                   .TextAlign = HorizontalAlignment.Right, .MaxLength = 3, .Margin = New Padding(0, 4, 0, 0)}
            Dim lblGarantia As Label = Ui.Etiqueta("Garantía (meses)", True, 9.0F)
            lblGarantia.AutoSize = True : lblGarantia.Margin = New Padding(0, 8, 6, 0)
            Dim filaGarantia As New FlowLayoutPanel() With {.Dock = DockStyle.Fill, .WrapContents = False, .Margin = New Padding(0)}
            filaGarantia.Controls.Add(lblGarantia) : filaGarantia.Controls.Add(txtGarantia)
            Dim txtCombo As New TextBox() With {.Multiline = True, .ScrollBars = ScrollBars.Vertical, .Dock = DockStyle.Fill,
                                                .Text = String.Join(Environment.NewLine, o.Componentes.Select(Function(c) c.Key & " " & c.Value.ToString("0.###", Globalization.CultureInfo.InvariantCulture)))}
            ' Un combo no lleva stock propio: al escribir sus productos se desmarca "Lleva stock".
            AddHandler txtCombo.TextChanged, Sub()
                                                 If txtCombo.Text.Trim() <> "" Then chkStock.Checked = False : chkLotes.Checked = False : chkSeries.Checked = False
                                             End Sub

            tabla.Controls.Add(chkStock, 0, 0) : tabla.SetColumnSpan(chkStock, 2)
            tabla.Controls.Add(Ui.Etiqueta("Costo", True, 9.0F), 0, 1)
            tabla.Controls.Add(Ui.Etiqueta("Unidad (kg, lb, m, l… opcional)", True, 9.0F), 1, 1)
            tabla.Controls.Add(txtCosto, 0, 2)
            tabla.Controls.Add(txtUnidad, 1, 2)
            tabla.Controls.Add(chkFraccion, 0, 3) : tabla.SetColumnSpan(chkFraccion, 2)
            tabla.Controls.Add(Ui.Etiqueta("Precio por mayor", True, 9.0F), 0, 4)
            tabla.Controls.Add(Ui.Etiqueta("Desde (unidades)", True, 9.0F), 1, 4)
            tabla.Controls.Add(txtMayoreo, 0, 5)
            tabla.Controls.Add(txtDesde, 1, 5)
            Dim lblCodigos As Label = Ui.Etiqueta("Otros códigos de barras (uno por renglón)", True, 9.0F)
            tabla.Controls.Add(lblCodigos, 0, 6) : tabla.SetColumnSpan(lblCodigos, 2)
            tabla.Controls.Add(txtCodigos, 0, 7) : tabla.SetColumnSpan(txtCodigos, 2)
            tabla.Controls.Add(chkLotes, 0, 8) : tabla.SetColumnSpan(chkLotes, 2)
            Dim lblCombo As Label = Ui.Etiqueta("Si es un combo o una receta: productos que lleva (código y cantidad por renglón, por ejemplo: AC001 2 o CARNE 0.150)", True, 9.0F)
            tabla.Controls.Add(chkSeries, 0, 9)
            tabla.Controls.Add(filaGarantia, 1, 9)
            tabla.Controls.Add(lblCombo, 0, 10) : tabla.SetColumnSpan(lblCombo, 2)
            tabla.Controls.Add(txtCombo, 0, 11) : tabla.SetColumnSpan(txtCombo, 2)
            For Each fila As Single In {50.0F, 24.0F, 34.0F, 36.0F, 24.0F, 34.0F, 24.0F, 80.0F, 32.0F, 36.0F, 40.0F}
                tabla.RowStyles.Add(New RowStyle(SizeType.Absolute, fila))
            Next
            tabla.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
            lblCombo.TextAlign = ContentAlignment.BottomLeft
            For Each c As Control In tabla.Controls
                If TypeOf c Is Label Then c.Dock = DockStyle.Bottom
            Next

            Dim guardar As Button = Ui.Boton("Guardar", EstiloBoton.Primario, 0, 120)
            Dim cancelar As Button = Ui.Boton("Cancelar", EstiloBoton.Secundario, 0, 110)
            cancelar.DialogResult = System.Windows.Forms.DialogResult.Cancel
            guardar.Margin = New Padding(0) : cancelar.Margin = New Padding(0, 0, 8, 0)
            Dim botones As New FlowLayoutPanel() With {.Dock = DockStyle.Bottom, .Height = 50, .Padding = New Padding(0, 12, 0, 0),
                                                       .FlowDirection = FlowDirection.RightToLeft}
            botones.Controls.Add(guardar) : botones.Controls.Add(cancelar)
            f.CancelButton = cancelar

            AddHandler guardar.Click,
                Sub()
                    Dim nuevo As New OpcionesProducto() With {.ControlaStock = chkStock.Checked,
                                                              .Fraccionable = chkFraccion.Checked, .Unidad = txtUnidad.Text.Trim()}
                    Dim costo As Decimal
                    If txtCosto.Text.Trim() = "" Then
                        nuevo.Costo = 0D
                    ElseIf Util.LeerDecimal(txtCosto.Text, costo) Then
                        nuevo.Costo = costo
                    Else
                        Util.Advertir("Escriba el costo como número, por ejemplo 18.50", "Más opciones")
                        Return
                    End If
                    If txtMayoreo.Text.Trim() <> "" Then
                        Dim pm As Decimal, desde As Integer
                        If Not Util.LeerDecimal(txtMayoreo.Text, pm) OrElse Not Integer.TryParse(txtDesde.Text.Trim(), desde) Then
                            Util.Advertir("Escriba el precio por mayor y desde cuántas unidades se cobra (por ejemplo, 22.00 desde 12).", "Más opciones")
                            Return
                        End If
                        nuevo.PrecioMayoreo = pm
                        nuevo.MayoreoDesde = desde
                    End If
                    nuevo.CodigosExtra.AddRange(txtCodigos.Lines)
                    nuevo.UsaLotes = chkLotes.Checked
                    nuevo.UsaSeries = chkSeries.Checked
                    If txtGarantia.Text.Trim() <> "" AndAlso Not Integer.TryParse(txtGarantia.Text.Trim(), nuevo.GarantiaMeses) Then
                        Util.Advertir("Escriba la garantía en meses (por ejemplo 12), o déjela vacía.", "Más opciones")
                        Return
                    End If
                    For Each renglon As String In txtCombo.Lines
                        Dim partes As String() = renglon.Trim().Split(New Char() {" "c, ControlChars.Tab, "*"c}, StringSplitOptions.RemoveEmptyEntries)
                        If partes.Length = 0 Then Continue For
                        Dim cant As Decimal = 1D
                        If partes.Length > 1 AndAlso Not Cantidades.Leer(partes(partes.Length - 1), cant) Then
                            Util.Advertir("En el combo, escriba el código y la cantidad, por ejemplo: AC001 2", "Más opciones")
                            Return
                        End If
                        nuevo.Componentes.Add(New KeyValuePair(Of String, Decimal)(partes(0), cant))
                    Next
                    Try
                        Catalogo.GuardarOpciones(codigo, nuevo)
                        f.DialogResult = System.Windows.Forms.DialogResult.OK
                    Catch ex As Exception
                        Util.Advertir("No se guardó." & vbCrLf & BD.MensajeError(ex), "Más opciones")
                    End Try
                End Sub

            f.Controls.Add(tabla)
            f.Controls.Add(botones)
            f.AutoScaleDimensions = New SizeF(96.0F, 96.0F)
            f.AutoScaleMode = AutoScaleMode.Dpi
            f.ResumeLayout(False)
            Tema.Aplicar(f)
            f.ActiveControl = txtCosto
            Return Ui.MostrarModal(f, propietario) = System.Windows.Forms.DialogResult.OK
        End Using
    End Function

End Module
