''' <summary>
''' Cuentas por pagar: lo que se le debe a cada proveedor por compras al crédito, su estado de
''' cuenta y registrar pagos (en efectivo salen del cajón de la caja abierta).
''' </summary>
Public Module DialogoCuentasPorPagar

    Public Sub Mostrar(propietario As IWin32Window)
        Using f As New Form()
            f.SuspendLayout()
            f.Text = "Cuentas por pagar a proveedores"
            f.FormBorderStyle = FormBorderStyle.Sizable
            f.MaximizeBox = True : f.MinimizeBox = False : f.ShowIcon = False : f.ShowInTaskbar = False
            f.StartPosition = FormStartPosition.CenterParent
            f.BackColor = Color.White
            f.Font = New Font("Segoe UI", 10.0F)
            f.Padding = New Padding(20, 16, 20, 16)
            f.ClientSize = New Size(860, 580)
            f.MinimumSize = New Size(700, 460)

            Dim gResumen As DataGridView = Ui.Grilla()
            Tema.MensajeVacia(gResumen, "No se le debe nada a ningún proveedor. Las compras al crédito aparecen aquí.")
            Dim tResumen As Panel = Ui.Tarjeta()
            tResumen.Dock = DockStyle.Fill
            tResumen.Controls.Add(gResumen)

            Dim gCuenta As DataGridView = Ui.Grilla()
            Tema.MensajeVacia(gCuenta, "Elija un proveedor para ver su estado de cuenta.")
            Dim tCuenta As Panel = Ui.Tarjeta()
            tCuenta.Dock = DockStyle.Bottom
            tCuenta.Height = 200
            tCuenta.Controls.Add(gCuenta)

            Dim txtMonto As New TextBox() With {.Width = 110, .TextAlign = HorizontalAlignment.Right, .Margin = New Padding(0, 4, 8, 0)}
            Dim cmbForma As New ComboBox() With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 130, .Margin = New Padding(0, 4, 8, 0)}
            cmbForma.Items.AddRange(Ventas.MetodosPago)
            cmbForma.SelectedIndex = If(Ventas.MetodosPago.Length > 2, 2, 0)
            Dim txtRef As New TextBox() With {.Width = 150, .Margin = New Padding(0, 4, 8, 0)}
            Dim pagar As Button = Ui.Boton("Registrar pago", Ui.EstiloBoton.Primario, 0, 150)
            pagar.Enabled = Seguridad.Puede(Permiso.Compras)
            Dim filaPago As FlowLayoutPanel = Ui.Fila(42, Rotulo("Pago"), txtMonto, cmbForma, Rotulo("Referencia"), txtRef, pagar)

            Dim cerrar As Button = Ui.Boton("Cerrar", Ui.EstiloBoton.Secundario, 0, 100)
            cerrar.DialogResult = System.Windows.Forms.DialogResult.Cancel
            cerrar.Margin = New Padding(0)
            f.CancelButton = cerrar
            Dim botones As New FlowLayoutPanel() With {.Dock = DockStyle.Bottom, .Height = 48, .Padding = New Padding(0, 10, 0, 0), .FlowDirection = FlowDirection.RightToLeft}
            botones.Controls.Add(cerrar)

            Dim elegido As Func(Of Integer) =
                Function()
                    If gResumen.CurrentRow Is Nothing OrElse gResumen.Columns.Count = 0 Then Return 0
                    Return Convert.ToInt32(gResumen.CurrentRow.Cells("Id").Value)
                End Function
            Dim mostrarCuenta As Action =
                Sub()
                    Dim id As Integer = elegido()
                    If id = 0 Then
                        gCuenta.DataSource = Nothing
                        Return
                    End If
                    Try
                        gCuenta.DataSource = CuentasPorPagar.EstadoDeCuenta(id)
                        Ui.ColumnasDinero(gCuenta, "Cargo", "Pago", "Saldo")
                        gCuenta.Columns("Fecha").DefaultCellStyle.Format = "dd/MM/yyyy HH:mm"
                        If gCuenta.Rows.Count > 0 Then gCuenta.FirstDisplayedScrollingRowIndex = gCuenta.Rows.Count - 1
                        txtMonto.Text = Convert.ToDecimal(gResumen.CurrentRow.Cells("Saldo").Value).ToString("0.00")
                    Catch ex As Exception
                        Util.Advertir(BD.MensajeError(ex), "Cuentas por pagar")
                    End Try
                End Sub
            Dim cargar As Action(Of Integer) =
                Sub(elegir As Integer)
                    Try
                        gResumen.DataSource = CuentasPorPagar.Resumen()
                        gResumen.Columns("Id").Visible = False
                        Ui.ColumnasDinero(gResumen, "Comprado al crédito", "Pagado", "Saldo")
                        For Each r As DataGridViewRow In gResumen.Rows
                            If Convert.ToInt32(r.Cells("Id").Value) = elegir Then
                                gResumen.CurrentCell = r.Cells("Proveedor")
                                Exit For
                            End If
                        Next
                    Catch ex As Exception
                        Util.Advertir(BD.MensajeError(ex), "Cuentas por pagar")
                    End Try
                    mostrarCuenta()
                End Sub
            AddHandler gResumen.SelectionChanged, Sub(s As Object, e As EventArgs) mostrarCuenta()

            AddHandler pagar.Click,
                Sub()
                    Dim id As Integer = elegido()
                    Dim monto As Decimal
                    If id = 0 OrElse Not Util.LeerDecimal(txtMonto.Text, monto) OrElse monto <= 0D Then
                        Util.Advertir("Elija el proveedor y escriba cuánto le paga.", "Cuentas por pagar")
                        Return
                    End If
                    Try
                        Dim queda As Decimal = CuentasPorPagar.Pagar(id, monto, Convert.ToString(cmbForma.SelectedItem), txtRef.Text)
                        txtRef.Clear()
                        cargar(id)
                        Util.Informar("Pago de " & ImpresorTicket.Dinero(monto) & " registrado. Se le sigue debiendo " & ImpresorTicket.Dinero(Math.Max(0D, queda)) & ".", "Cuentas por pagar")
                    Catch ex As Exception
                        Util.Advertir("No se registró el pago." & vbCrLf & BD.MensajeError(ex), "Cuentas por pagar")
                    End Try
                End Sub

            Dim abajo As New Panel() With {.Dock = DockStyle.Bottom, .Height = 200 + 42 + 8}
            abajo.Controls.Add(tCuenta)
            abajo.Controls.Add(filaPago)
            f.Controls.Add(tResumen)
            f.Controls.Add(Ui.Espacio(8, DockStyle.Bottom))
            f.Controls.Add(abajo)
            f.Controls.Add(botones)
            f.AutoScaleDimensions = New SizeF(96.0F, 96.0F)
            f.AutoScaleMode = AutoScaleMode.Dpi
            f.ResumeLayout(False)
            Tema.Aplicar(f)
            AddHandler f.Shown, Sub(s As Object, e As EventArgs) cargar(0)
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
