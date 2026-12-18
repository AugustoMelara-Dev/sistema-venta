''' <summary>
''' Listas de precio (Mayorista, Distribuidor...): su rebaja sobre el precio normal, los precios
''' fijos de algunos productos y la lista del cliente elegido en Clientes.
''' </summary>
Public Module DialogoListasPrecio

    Public Sub Mostrar(propietario As IWin32Window, clienteCodigo As String, clienteNombre As String)
        Using f As New Form()
            f.SuspendLayout()
            f.Text = "Listas de precio"
            f.FormBorderStyle = FormBorderStyle.Sizable
            f.MaximizeBox = False : f.MinimizeBox = False : f.ShowIcon = False : f.ShowInTaskbar = False
            f.StartPosition = FormStartPosition.CenterParent
            f.BackColor = Color.White
            f.Font = New Font("Segoe UI", 10.0F)
            f.Padding = New Padding(20, 16, 20, 16)
            f.ClientSize = New Size(780, 540)
            f.MinimumSize = New Size(660, 440)

            Dim hayCliente As Boolean = Not String.IsNullOrWhiteSpace(clienteCodigo)
            Dim resumen As Label = Ui.Etiqueta("", False, 11.0F, True)
            resumen.Dock = DockStyle.Top : resumen.Height = 30

            ' ---- La lista
            Dim cmbListas As New ComboBox() With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 260, .Margin = New Padding(0, 4, 8, 0)}
            Dim nueva As Button = Ui.Boton("Nueva…", Ui.EstiloBoton.Secundario, 0, 100)
            Dim cambiar As Button = Ui.Boton("Nombre y rebaja…", Ui.EstiloBoton.Secundario, 0, 160)
            Dim borrar As Button = Ui.Boton("Borrar", Ui.EstiloBoton.Secundario, 0, 90)
            Dim filaLista As FlowLayoutPanel = Ui.Fila(42, Rotulo("Lista"), cmbListas, nueva, cambiar, borrar)
            Dim detalle As Label = Ui.Etiqueta("", True, 9.5F)
            detalle.Dock = DockStyle.Top : detalle.Height = 26

            ' ---- Precios fijos
            Dim fijo As Button = Ui.Boton("Precio fijo de un producto…", Ui.EstiloBoton.Secundario, 0, 230)
            Dim quitarFijo As Button = Ui.Boton("Quitar precio fijo", Ui.EstiloBoton.Secundario, 0, 160)
            Dim filaFijos As FlowLayoutPanel = Ui.Fila(42, fijo, quitarFijo)
            Dim grilla As DataGridView = Ui.Grilla()
            Tema.MensajeVacia(grilla, "Sin precios fijos: todos los productos llevan la rebaja de la lista.")
            Dim tarjeta As Panel = Ui.Tarjeta()
            tarjeta.Dock = DockStyle.Fill
            tarjeta.Controls.Add(grilla)

            ' ---- Cliente
            Dim asignar As Button = Ui.Boton("Darle esta lista al cliente", Ui.EstiloBoton.Primario, 0, 230)
            Dim sinLista As Button = Ui.Boton("Cliente sin lista", Ui.EstiloBoton.Secundario, 0, 160)
            asignar.Visible = hayCliente : sinLista.Visible = hayCliente
            Dim cerrar As Button = Ui.Boton("Cerrar", Ui.EstiloBoton.Secundario, 0, 110)
            cerrar.DialogResult = System.Windows.Forms.DialogResult.Cancel
            Dim botones As New FlowLayoutPanel() With {.Dock = DockStyle.Bottom, .Height = 50, .Padding = New Padding(0, 12, 0, 0), .FlowDirection = FlowDirection.RightToLeft}
            cerrar.Margin = New Padding(0) : asignar.Margin = New Padding(0, 0, 8, 0) : sinLista.Margin = New Padding(0, 0, 8, 0)
            botones.Controls.Add(cerrar) : botones.Controls.Add(asignar) : botones.Controls.Add(sinLista)
            f.CancelButton = cerrar

            Dim listas As DataTable = Nothing
            Dim elegida As Func(Of Integer) = Function() If(cmbListas.SelectedIndex < 0 OrElse listas Is Nothing, 0, Convert.ToInt32(listas.Rows(cmbListas.SelectedIndex)("id")))

            Dim mostrarLista As Action =
                Sub()
                    Dim id As Integer = elegida()
                    Dim hay As Boolean = id <> 0
                    cambiar.Enabled = hay : borrar.Enabled = hay : fijo.Enabled = hay : quitarFijo.Enabled = hay : asignar.Enabled = hay
                    If Not hay Then
                        detalle.Text = "Cree una lista (por ejemplo ""Mayorista"" con 10 % de rebaja) y désela a los clientes que la usan."
                        grilla.DataSource = Nothing
                        Return
                    End If
                    Dim fl As DataRow = listas.Rows(cmbListas.SelectedIndex)
                    detalle.Text = Convert.ToDecimal(fl("Rebaja %")).ToString("0.##") & " % menos que el precio normal en todos los productos, salvo los de precio fijo. " &
                                   Convert.ToInt32(fl("Clientes")) & " cliente(s) la usan."
                    Try
                        grilla.DataSource = ListasPrecio.Precios(id)
                        Ui.ColumnasDinero(grilla, "Precio normal", "Precio en la lista")
                    Catch ex As Exception
                        Util.Advertir(BD.MensajeError(ex), "Listas de precio")
                    End Try
                End Sub

            Dim cargar As Action(Of Integer) =
                Sub(elegirId As Integer)
                    Try
                        listas = ListasPrecio.Lista()
                        cmbListas.Items.Clear()
                        For Each fl As DataRow In listas.Rows
                            cmbListas.Items.Add(Convert.ToString(fl("Lista")))
                        Next
                        Dim delCliente As Integer = If(hayCliente, ListasPrecio.DeCliente(clienteCodigo), 0)
                        If elegirId = 0 Then elegirId = delCliente
                        Dim indice As Integer = -1
                        For i As Integer = 0 To listas.Rows.Count - 1
                            If Convert.ToInt32(listas.Rows(i)("id")) = elegirId Then indice = i
                        Next
                        If indice < 0 AndAlso listas.Rows.Count > 0 Then indice = 0
                        cmbListas.SelectedIndex = indice
                        If hayCliente Then
                            Dim nombreLista As String = listas.Rows.Cast(Of DataRow)().Where(Function(x) Convert.ToInt32(x("id")) = delCliente).
                                Select(Function(x) Convert.ToString(x("Lista"))).FirstOrDefault()
                            resumen.Text = clienteNombre & ": " & If(nombreLista Is Nothing, "precio normal (sin lista)", "lista " & nombreLista)
                        Else
                            resumen.Text = "Elija un cliente en la lista de Clientes para darle una lista."
                        End If
                        mostrarLista()
                    Catch ex As Exception
                        Util.Advertir(BD.MensajeError(ex), "Listas de precio")
                    End Try
                End Sub

            AddHandler cmbListas.SelectedIndexChanged, Sub(s As Object, e As EventArgs) mostrarLista()

            Dim pedirLista As Func(Of Integer, String, Decimal, Integer) =
                Function(id As Integer, nombre As String, porcentaje As Decimal) As Integer
                    Dim n As String = Ui.PedirTexto(f, "Lista de precio", "Nombre de la lista (por ejemplo: Mayorista):", 60)
                    If n Is Nothing Then Return -1
                    If n = "" Then n = nombre
                    Dim nada As String = ""
                    Dim p As Decimal? = Ui.PedirMonto(f, "Lista de precio", "¿Cuánto % menos que el precio normal? (0 si solo lleva precios fijos)", nada,
                                                      False, porcentaje.ToString("0.##"))
                    If Not p.HasValue Then Return -1
                    Try
                        Return ListasPrecio.Guardar(id, n, p.Value)
                    Catch ex As Exception
                        Util.Advertir(BD.MensajeError(ex), "Listas de precio")
                        Return -1
                    End Try
                End Function

            AddHandler nueva.Click,
                Sub()
                    Dim id As Integer = pedirLista(0, "", 0D)
                    If id > 0 Then cargar(id)
                End Sub
            AddHandler cambiar.Click,
                Sub()
                    Dim fl As DataRow = listas.Rows(cmbListas.SelectedIndex)
                    Dim id As Integer = pedirLista(elegida(), Convert.ToString(fl("Lista")), Convert.ToDecimal(fl("Rebaja %")))
                    If id > 0 Then cargar(id)
                End Sub
            AddHandler borrar.Click,
                Sub()
                    If Not Ui.Confirmar(f, "Borrar lista", "¿Borrar la lista """ & Convert.ToString(cmbListas.SelectedItem) & """? Sus clientes vuelven al precio normal.", "Borrar", True) Then Return
                    Try
                        ListasPrecio.Eliminar(elegida())
                        cargar(0)
                    Catch ex As Exception
                        Util.Advertir(BD.MensajeError(ex), "Listas de precio")
                    End Try
                End Sub
            AddHandler fijo.Click,
                Sub()
                    Dim codigo As String = Ui.PedirTexto(f, "Precio fijo", "Código o código de barras del producto:", 64)
                    If String.IsNullOrWhiteSpace(codigo) Then Return
                    Try
                        Dim p As DataRow = Catalogo.BuscarParaVender(codigo)
                        If p Is Nothing Then
                            Util.Advertir("No existe un producto con el código " & codigo & ".", "Precio fijo")
                            Return
                        End If
                        Dim nada As String = ""
                        Dim precio As Decimal? = Ui.PedirMonto(f, "Precio fijo", "Precio de """ & Convert.ToString(p("descripcion")) & """ en esta lista (normal: " &
                                                               ImpresorTicket.Dinero(Convert.ToDecimal(p("precio"))) & "):", nada)
                        If Not precio.HasValue Then Return
                        ListasPrecio.PonerPrecio(elegida(), Convert.ToString(p("codigo")), precio.Value)
                        cargar(elegida())
                    Catch ex As Exception
                        Util.Advertir(BD.MensajeError(ex), "Precio fijo")
                    End Try
                End Sub
            AddHandler quitarFijo.Click,
                Sub()
                    If grilla.CurrentRow Is Nothing Then
                        Util.Advertir("Elija en la lista el producto al que le quita el precio fijo.", "Precio fijo")
                        Return
                    End If
                    Try
                        ListasPrecio.PonerPrecio(elegida(), Convert.ToString(grilla.CurrentRow.Cells("Código").Value), Nothing)
                        cargar(elegida())
                    Catch ex As Exception
                        Util.Advertir(BD.MensajeError(ex), "Precio fijo")
                    End Try
                End Sub
            AddHandler asignar.Click,
                Sub()
                    Try
                        ListasPrecio.AsignarCliente(clienteCodigo, elegida())
                        cargar(elegida())
                    Catch ex As Exception
                        Util.Advertir(BD.MensajeError(ex), "Listas de precio")
                    End Try
                End Sub
            AddHandler sinLista.Click,
                Sub()
                    Try
                        ListasPrecio.AsignarCliente(clienteCodigo, 0)
                        cargar(elegida())
                    Catch ex As Exception
                        Util.Advertir(BD.MensajeError(ex), "Listas de precio")
                    End Try
                End Sub

            f.Controls.Add(tarjeta)
            f.Controls.Add(Ui.Espacio(8))
            f.Controls.Add(filaFijos)
            f.Controls.Add(detalle)
            f.Controls.Add(filaLista)
            f.Controls.Add(resumen)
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
