''' <summary>
''' Crédito de un cliente: su límite, lo que debe, el estado de cuenta y los abonos.
''' </summary>
Public Module DialogoCredito

    Public Sub Mostrar(propietario As IWin32Window, clienteCodigo As String, nombre As String)
        Using f As New Form()
            f.SuspendLayout()
            f.Text = "Crédito: " & nombre
            f.FormBorderStyle = FormBorderStyle.Sizable
            f.MaximizeBox = False : f.MinimizeBox = False : f.ShowIcon = False : f.ShowInTaskbar = False
            f.StartPosition = FormStartPosition.CenterParent
            f.BackColor = Color.White
            f.Font = New Font("Segoe UI", 10.0F)
            f.Padding = New Padding(20, 16, 20, 16)
            f.ClientSize = New Size(760, 520)
            f.MinimumSize = New Size(640, 420)

            Dim resumen As Label = Ui.Etiqueta("", False, 11.0F, True)
            resumen.Dock = DockStyle.Top : resumen.Height = 30

            ' ---- Límite
            Dim txtLimite As New TextBox() With {.Width = 110, .TextAlign = HorizontalAlignment.Right, .Margin = New Padding(0, 4, 8, 0)}
            Dim guardarLimite As Button = Ui.Boton("Guardar límite", Ui.EstiloBoton.Secundario, 0, 140)
            Dim puedeDar As Boolean = Seguridad.Puede(Permiso.Credito)
            txtLimite.Enabled = puedeDar : guardarLimite.Enabled = puedeDar
            Dim filaLimite As FlowLayoutPanel = Ui.Fila(40, Rotulo("Límite de crédito"), txtLimite, guardarLimite)

            ' ---- Abono
            Dim txtAbono As New TextBox() With {.Width = 110, .TextAlign = HorizontalAlignment.Right, .Margin = New Padding(0, 4, 8, 0)}
            Dim cmbForma As New ComboBox() With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 140, .Margin = New Padding(0, 4, 8, 0)}
            cmbForma.Items.AddRange(Ventas.MetodosPago)
            cmbForma.SelectedIndex = 0
            Dim txtRef As New TextBox() With {.Width = 150, .Margin = New Padding(0, 4, 8, 0)}
            Dim abonar As Button = Ui.Boton("Registrar abono", Ui.EstiloBoton.Primario, 0, 150)
            abonar.Enabled = Seguridad.Puede(Permiso.Vender)
            Dim filaAbono As FlowLayoutPanel = Ui.Fila(40, Rotulo("Abono"), txtAbono, cmbForma, Rotulo("Referencia"), txtRef, abonar)

            Dim grilla As DataGridView = Ui.Grilla()
            Tema.MensajeVacia(grilla, "Este cliente no tiene movimientos de crédito.")
            Dim tarjeta As Panel = Ui.Tarjeta()
            tarjeta.Dock = DockStyle.Fill
            tarjeta.Controls.Add(grilla)

            Dim cerrar As Button = Ui.Boton("Cerrar", Ui.EstiloBoton.Secundario, 0, 110)
            cerrar.DialogResult = System.Windows.Forms.DialogResult.Cancel
            Dim botones As New FlowLayoutPanel() With {.Dock = DockStyle.Bottom, .Height = 48, .Padding = New Padding(0, 10, 0, 0), .FlowDirection = FlowDirection.RightToLeft}
            cerrar.Margin = New Padding(0)
            botones.Controls.Add(cerrar)
            f.CancelButton = cerrar

            Dim cargar As Action =
                Sub()
                    Try
                        Dim limite As Decimal = Credito.Limite(clienteCodigo)
                        Dim saldo As Decimal = Credito.Saldo(clienteCodigo)
                        txtLimite.Text = limite.ToString("0.00")
                        resumen.Text = If(saldo >= 0D, "Debe " & ImpresorTicket.Dinero(saldo), "Saldo a favor " & ImpresorTicket.Dinero(-saldo)) &
                                       "   ·   Límite " & ImpresorTicket.Dinero(limite) &
                                       If(limite > 0D, "   ·   Disponible " & ImpresorTicket.Dinero(Math.Max(0D, limite - saldo)), "   ·   Sin crédito")
                        grilla.DataSource = Credito.EstadoDeCuenta(clienteCodigo)
                        Ui.ColumnasDinero(grilla, "Cargo", "Abono", "Saldo")
                        grilla.Columns("Fecha").DefaultCellStyle.Format = "dd/MM/yyyy HH:mm"
                        If grilla.Rows.Count > 0 Then grilla.FirstDisplayedScrollingRowIndex = grilla.Rows.Count - 1
                    Catch ex As Exception
                        Util.Advertir(BD.MensajeError(ex), "Crédito")
                    End Try
                End Sub

            AddHandler guardarLimite.Click,
                Sub()
                    Dim limite As Decimal
                    If Not Util.LeerDecimal(txtLimite.Text, limite) Then
                        Util.Advertir("Escriba el límite como número (0 = sin crédito).", "Crédito")
                        Return
                    End If
                    Try
                        Credito.PonerLimite(clienteCodigo, limite)
                        cargar()
                    Catch ex As Exception
                        Util.Advertir(BD.MensajeError(ex), "Crédito")
                    End Try
                End Sub
            AddHandler abonar.Click,
                Sub()
                    Dim monto As Decimal
                    If Not Util.LeerDecimal(txtAbono.Text, monto) OrElse monto <= 0D Then
                        Util.Advertir("Escriba cuánto abona el cliente.", "Crédito")
                        Return
                    End If
                    Try
                        Dim queda As Decimal = Credito.Abonar(clienteCodigo, monto, Convert.ToString(cmbForma.SelectedItem), txtRef.Text)
                        txtAbono.Clear() : txtRef.Clear()
                        cargar()
                        Util.Informar("Abono de " & ImpresorTicket.Dinero(monto) & " registrado. Queda debiendo " & ImpresorTicket.Dinero(Math.Max(0D, queda)) & ".", "Crédito")
                    Catch ex As Exception
                        Util.Advertir("No se registró el abono." & vbCrLf & BD.MensajeError(ex), "Crédito")
                    End Try
                End Sub

            f.Controls.Add(tarjeta)
            f.Controls.Add(Ui.Espacio(8))
            f.Controls.Add(filaAbono)
            f.Controls.Add(filaLimite)
            f.Controls.Add(resumen)
            f.Controls.Add(botones)
            f.AutoScaleDimensions = New SizeF(96.0F, 96.0F)
            f.AutoScaleMode = AutoScaleMode.Dpi
            f.ResumeLayout(False)
            Tema.Aplicar(f)
            AddHandler f.Shown, Sub(s As Object, e As EventArgs)
                                    cargar()
                                    txtAbono.Focus()
                                End Sub
            Ui.MostrarModal(f, propietario)
        End Using
    End Sub

    Private Function Rotulo(texto As String) As Label
        Dim l As Label = Ui.Etiqueta(texto, True, 9.5F)
        l.AutoSize = True
        l.Margin = New Padding(0, 9, 6, 0)
        Return l
    End Function

End Module
