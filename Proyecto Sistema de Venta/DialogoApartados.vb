''' <summary>
''' Apartados: la lista de los pendientes (o todos), los abonos del elegido, y registrar un abono,
''' entregarlo (hace la venta y su factura) o cancelarlo.
''' </summary>
Public Module DialogoApartados

    Public Sub Mostrar(propietario As IWin32Window)
        Using f As New Form()
            f.SuspendLayout()
            f.Text = "Apartados"
            f.FormBorderStyle = FormBorderStyle.Sizable
            f.MaximizeBox = True : f.MinimizeBox = False : f.ShowIcon = False : f.ShowInTaskbar = False
            f.StartPosition = FormStartPosition.CenterParent
            f.BackColor = Color.White
            f.Font = New Font("Segoe UI", 10.0F)
            f.Padding = New Padding(20, 16, 20, 16)
            f.ClientSize = New Size(900, 600)
            f.MinimumSize = New Size(760, 480)

            Dim chkTodos As New CheckBox() With {.Text = "Ver también los entregados y cancelados", .AutoSize = True, .Margin = New Padding(0, 8, 0, 0)}
            Dim filaArriba As FlowLayoutPanel = Ui.Fila(36, chkTodos)

            Dim gLista As DataGridView = Ui.Grilla()
            Tema.MensajeVacia(gLista, "No hay apartados pendientes. Para apartar: en Ventas, Cotizar / apartar → Apartar.")
            Dim tLista As Panel = Ui.Tarjeta()
            tLista.Dock = DockStyle.Fill
            tLista.Controls.Add(gLista)

            Dim resumen As Label = Ui.Etiqueta("", False, 10.5F, True)
            resumen.Dock = DockStyle.Top : resumen.Height = 28
            Dim gAbonos As DataGridView = Ui.Grilla()
            Tema.MensajeVacia(gAbonos, "Elija un apartado para ver sus abonos.")
            Dim tAbonos As Panel = Ui.Tarjeta()
            tAbonos.Dock = DockStyle.Bottom
            tAbonos.Height = 170
            tAbonos.Controls.Add(gAbonos)

            Dim txtAbono As New TextBox() With {.Width = 110, .TextAlign = HorizontalAlignment.Right, .Margin = New Padding(0, 4, 8, 0)}
            Dim cmbForma As New ComboBox() With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 130, .Margin = New Padding(0, 4, 8, 0)}
            cmbForma.Items.AddRange(Ventas.MetodosPago)
            cmbForma.SelectedIndex = 0
            Dim txtRef As New TextBox() With {.Width = 130, .Margin = New Padding(0, 4, 8, 0)}
            Dim abonar As Button = Ui.Boton("Registrar abono", Ui.EstiloBoton.Primario, 0, 150)
            Dim filaAbono As FlowLayoutPanel = Ui.Fila(42, Rotulo("Abono"), txtAbono, cmbForma, Rotulo("Referencia"), txtRef, abonar)

            Dim entregar As Button = Ui.Boton("Entregar y facturar", Ui.EstiloBoton.Exito, 0, 170)
            Dim btnImprimir As Button = Ui.Boton("Imprimir comprobante", Ui.EstiloBoton.Secundario, 0, 180)
            Dim cancelar As Button = Ui.Boton("Cancelar apartado", Ui.EstiloBoton.Peligro, 0, 170)
            Dim cerrar As Button = Ui.Boton("Cerrar", Ui.EstiloBoton.Secundario, 0, 100)
            cerrar.DialogResult = System.Windows.Forms.DialogResult.Cancel
            f.CancelButton = cerrar
            Dim botones As New FlowLayoutPanel() With {.Dock = DockStyle.Bottom, .Height = 50, .Padding = New Padding(0, 10, 0, 0), .FlowDirection = FlowDirection.RightToLeft}
            For Each b As Button In {cerrar, entregar, btnImprimir, cancelar}
                b.Margin = New Padding(8, 0, 0, 0)
                botones.Controls.Add(b)
            Next

            Dim elegido As Func(Of Integer) =
                Function()
                    If gLista.CurrentRow Is Nothing OrElse gLista.Columns.Count = 0 Then Return 0
                    Return Convert.ToInt32(gLista.CurrentRow.Cells("N°").Value)
                End Function

            Dim mostrarElegido As Action =
                Sub()
                    Dim id As Integer = elegido()
                    If id = 0 Then
                        resumen.Text = ""
                        gAbonos.DataSource = Nothing
                        Return
                    End If
                    Try
                        Dim a As Apartado = Apartados.Cargar(id)
                        resumen.Text = "N° " & a.Id & " · " & a.ClienteNombre & " · Total " & ImpresorTicket.Dinero(a.Total) &
                                       " · Pagado " & ImpresorTicket.Dinero(a.Pagado) & " · Falta " & ImpresorTicket.Dinero(Math.Max(0D, a.Saldo)) &
                                       If(a.Estado <> Apartados.Pendiente, " · " & a.Estado & If(a.VentaId > 0, " (venta " & a.VentaId.ToString("000000") & ")", ""), "")
                        gAbonos.DataSource = Apartados.Abonos(id)
                        Ui.ColumnasDinero(gAbonos, "Monto")
                        gAbonos.Columns("Fecha").DefaultCellStyle.Format = "dd/MM/yyyy HH:mm"
                        Dim pendiente As Boolean = a.Estado = Apartados.Pendiente
                        abonar.Enabled = pendiente AndAlso a.Saldo > 0D AndAlso Seguridad.Puede(Permiso.Vender)
                        entregar.Enabled = pendiente AndAlso a.Saldo <= 0D AndAlso Seguridad.Puede(Permiso.Vender)
                        cancelar.Enabled = pendiente AndAlso Seguridad.Puede(Permiso.Anular)
                        If pendiente AndAlso a.Saldo > 0D Then txtAbono.Text = a.Saldo.ToString("0.00")
                    Catch ex As Exception
                        Util.Advertir(BD.MensajeError(ex), "Apartados")
                    End Try
                End Sub

            Dim cargar As Action(Of Integer) =
                Sub(elegir As Integer)
                    Try
                        gLista.DataSource = Apartados.Lista(Not chkTodos.Checked)
                        Ui.ColumnasDinero(gLista, "Total", "Pagado", "Falta")
                        gLista.Columns("Fecha").DefaultCellStyle.Format = "dd/MM/yyyy"
                        gLista.Columns("Vence").DefaultCellStyle.Format = "dd/MM/yyyy"
                        For Each r As DataGridViewRow In gLista.Rows
                            If Convert.ToInt32(r.Cells("N°").Value) = elegir Then
                                gLista.CurrentCell = r.Cells(0)
                                Exit For
                            End If
                        Next
                    Catch ex As Exception
                        Util.Advertir(BD.MensajeError(ex), "Apartados")
                    End Try
                    mostrarElegido()
                End Sub

            AddHandler gLista.SelectionChanged, Sub(s As Object, e As EventArgs) mostrarElegido()
            AddHandler chkTodos.CheckedChanged, Sub(s As Object, e As EventArgs) cargar(elegido())

            AddHandler abonar.Click,
                Sub()
                    Dim id As Integer = elegido()
                    Dim monto As Decimal
                    If id = 0 OrElse Not Util.LeerDecimal(txtAbono.Text, monto) OrElse monto <= 0D Then
                        Util.Advertir("Elija el apartado y escriba cuánto abona el cliente.", "Apartados")
                        Return
                    End If
                    Try
                        Dim forma As String = Convert.ToString(cmbForma.SelectedItem)
                        Dim falta As Decimal = Apartados.Abonar(id, monto, forma, txtRef.Text)
                        txtRef.Clear()
                        Imprimir(Apartados.Componer(Apartados.Cargar(id)), AppConfig.AbrirCajon AndAlso forma = "Efectivo")
                        cargar(id)
                        Util.Informar("Abono de " & ImpresorTicket.Dinero(monto) & " registrado." &
                                      If(falta > 0D, " Faltan " & ImpresorTicket.Dinero(falta) & ".", " Ya está pagado: puede entregarlo."), "Apartados")
                    Catch ex As Exception
                        Util.Advertir("No se registró el abono." & vbCrLf & BD.MensajeError(ex), "Apartados")
                    End Try
                End Sub

            AddHandler btnImprimir.Click,
                Sub()
                    Dim id As Integer = elegido()
                    If id = 0 Then Return
                    Try
                        Imprimir(Apartados.Componer(Apartados.Cargar(id)), False)
                    Catch ex As Exception
                        Util.Advertir(BD.MensajeError(ex), "Apartados")
                    End Try
                End Sub

            AddHandler entregar.Click,
                Sub()
                    Dim id As Integer = elegido()
                    If id = 0 Then Return
                    If Not Ui.Confirmar(f, "Entregar apartado", "Se hace la venta del apartado N° " & id & " (con su factura) y se entrega la mercadería.",
                                        "Entregar", False) Then Return
                    Dim t As DatosTicket
                    Try
                        t = Apartados.Entregar(id)
                    Catch ex As Exception
                        Util.Advertir("No se entregó." & vbCrLf & BD.MensajeError(ex), "Apartados")
                        Return
                    End Try
                    Try
                        t.EsCopia = Ventas.RegistrarImpresion(t.Numero) > 1
                        Imprimir(ImpresorTicket.Componer(t), False, True)
                    Catch ex As Exception
                        ColaImpresion.Encolar(ColaImpresion.TipoVenta, t.Numero, BD.MensajeError(ex))
                    End Try
                    cargar(id)
                    Util.Informar("Apartado N° " & id & " entregado: venta " & t.Numero.ToString("000000") & ".", "Apartados")
                End Sub

            AddHandler cancelar.Click,
                Sub()
                    Dim id As Integer = elegido()
                    If id = 0 Then Return
                    Dim a As Apartado = Nothing
                    Try
                        a = Apartados.Cargar(id)
                    Catch ex As Exception
                        Util.Advertir(BD.MensajeError(ex), "Apartados")
                        Return
                    End Try
                    Dim motivo As String = Ui.PedirTexto(f, "Cancelar apartado N° " & id, "Motivo (por ejemplo: el cliente ya no lo quiere, venció el plazo)", 200)
                    If String.IsNullOrWhiteSpace(motivo) Then Return
                    Dim devolver As Boolean = False
                    If a.Pagado > 0D Then
                        Dim r As DialogResult = Ui.Mensaje(
                            "El cliente ha pagado " & ImpresorTicket.Dinero(a.Pagado) & "." & vbCrLf & vbCrLf &
                            "Sí: se le devuelve en efectivo (sale del cajón)." & vbCrLf & "No: la tienda se queda con lo abonado." & vbCrLf & vbCrLf &
                            "¿Se le devuelve el dinero?", "Cancelar apartado", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button3)
                        If r = System.Windows.Forms.DialogResult.Cancel Then Return
                        devolver = r = System.Windows.Forms.DialogResult.Yes
                    End If
                    Try
                        Apartados.Cancelar(id, devolver, motivo)
                        cargar(id)
                        Util.Informar("Apartado N° " & id & " cancelado. La mercadería volvió al stock.", "Apartados")
                    Catch ex As Exception
                        Util.Advertir("No se canceló." & vbCrLf & BD.MensajeError(ex), "Apartados")
                    End Try
                End Sub

            Dim abajo As New Panel() With {.Dock = DockStyle.Bottom, .Height = 170 + 28 + 42 + 8}
            abajo.Controls.Add(tAbonos)
            abajo.Controls.Add(filaAbono)
            abajo.Controls.Add(resumen)
            f.Controls.Add(tLista)
            f.Controls.Add(Ui.Espacio(8, DockStyle.Bottom))
            f.Controls.Add(abajo)
            f.Controls.Add(filaArriba)
            f.Controls.Add(botones)
            f.AutoScaleDimensions = New SizeF(96.0F, 96.0F)
            f.AutoScaleMode = AutoScaleMode.Dpi
            f.ResumeLayout(False)
            Tema.Aplicar(f)
            AddHandler f.Shown, Sub(s As Object, e As EventArgs) cargar(0)
            Ui.MostrarModal(f, propietario)
        End Using
    End Sub

    ''' <summary>A la ticketera si hay una; si no, en pantalla.</summary>
    Private Sub Imprimir(renglones As List(Of RenglonTicket), abrirCajon As Boolean, Optional lanzarSiFalla As Boolean = False)
        If ImpresorTicket.HayImpresora Then
            Try
                ImpresorTicket.Imprimir(renglones, abrirCajon)
                Return
            Catch ex As Exception
                If lanzarSiFalla Then Throw
                Util.Advertir("No se imprimió." & vbCrLf & BD.MensajeError(ex, "Revise la impresora."), "Apartados")
                Return
            End Try
        End If
        ImpresorTicket.VistaPrevia(Nothing, renglones)
    End Sub

    Private Function Rotulo(texto As String) As Label
        Dim l As Label = Ui.Etiqueta(texto, True, 9.5F)
        l.AutoSize = True
        l.Margin = New Padding(0, 9, 6, 0)
        Return l
    End Function

End Module
