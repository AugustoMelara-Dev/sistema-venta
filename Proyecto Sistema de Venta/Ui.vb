''' <summary>
''' Piezas para armar pantallas por código con el mismo acabado que las del diseñador
''' (tarjetas blancas, botones planos redondeados, títulos). Los tamaños se escriben a 96 ppp
''' y WinForms los escala solo al terminar (AutoScaleMode.Dpi), igual que las pantallas del diseñador.
''' </summary>
Public Module Ui

    Public ReadOnly TextoBoton As Color = Color.FromArgb(39, 39, 42)
    Public ReadOnly BordeBoton As Color = Color.FromArgb(212, 212, 216)

    Public Enum EstiloBoton
        Primario
        Secundario
        Exito
        Peligro
    End Enum

    ''' <summary>Prepara una pantalla armada por código. Llamar al principio del constructor.</summary>
    Public Sub IniciarPantalla(f As Form)
        f.SuspendLayout()
        f.BackColor = Tema.Fondo
        f.Font = New Font("Segoe UI", 9.0F)
        f.ClientSize = New Size(1120, 650)
        f.Padding = New Padding(24, 16, 24, 16)
    End Sub

    ''' <summary>Termina de armar la pantalla y la escala según los ppp del monitor. Llamar al final del constructor.</summary>
    Public Sub TerminarPantalla(f As Form)
        f.AutoScaleDimensions = New SizeF(96.0F, 96.0F)
        f.AutoScaleMode = AutoScaleMode.Dpi
        f.ResumeLayout(False)
        f.PerformLayout()
    End Sub

    Public Function Titulo(texto As String) As Label
        Dim l As New Label()
        l.Text = texto
        l.Font = New Font("Segoe UI Semibold", 18.0F)
        l.ForeColor = Tema.Texto
        l.Dock = DockStyle.Top
        l.Height = 44
        l.TextAlign = ContentAlignment.MiddleLeft
        Return l
    End Function

    ''' <summary>
    ''' El texto recortado por palabras (con "…") para que entre en el ancho y las líneas dadas.
    ''' Para botones de producto: el nombre completo va en la ayuda emergente y en el nombre accesible.
    ''' </summary>
    Public Function TextoQueCabe(texto As String, letra As Font, ancho As Integer, lineas As Integer) As String
        Dim flags As TextFormatFlags = TextFormatFlags.WordBreak Or TextFormatFlags.TextBoxControl Or TextFormatFlags.NoPrefix
        Dim altoMaximo As Integer = TextRenderer.MeasureText("Ag", letra, New Size(ancho, Integer.MaxValue), flags).Height * lineas
        Dim cabe As Func(Of String, Boolean) =
            Function(s) TextRenderer.MeasureText(s, letra, New Size(ancho, Integer.MaxValue), flags).Height <= altoMaximo AndAlso
                        s.Split(" "c).All(Function(w) TextRenderer.MeasureText(w, letra).Width <= ancho)
        If cabe(texto) Then Return texto
        Dim palabras As List(Of String) = texto.Split({" "c}, StringSplitOptions.RemoveEmptyEntries).ToList()
        Do While palabras.Count > 1
            palabras.RemoveAt(palabras.Count - 1)
            Dim corto As String = String.Join(" ", palabras).TrimEnd(","c, "-"c, "/"c, "("c) & "…"
            If cabe(corto) Then Return corto
        Loop
        ' Una sola palabra que no entra: se corta por letras.
        Dim p As String = If(palabras.Count = 0, "", palabras(0))
        Do While p.Length > 1 AndAlso Not cabe(p & "…")
            p = p.Substring(0, p.Length - 1)
        Loop
        Return p & "…"
    End Function

    Public Function Etiqueta(texto As String, Optional tenue As Boolean = True, Optional tamano As Single = 9.0F,
                             Optional negrita As Boolean = False) As Label
        Dim l As New Label()
        l.Text = texto
        l.AutoSize = False
        l.ForeColor = If(tenue, Tema.Tenue, Tema.Texto)
        l.Font = New Font(If(negrita, "Segoe UI Semibold", "Segoe UI"), tamano)
        l.TextAlign = ContentAlignment.MiddleLeft
        l.BackColor = Color.Transparent
        Return l
    End Function

    ''' <summary>
    ''' Achica la letra de una etiqueta hasta que el texto quepa entero en su ancho (nunca por debajo
    ''' de tamanoMinimo). Si aun así no cabe, termina en "…" y el texto completo queda en el globo de ayuda.
    ''' Para nombres de negocio largos en el menú y en el inicio de sesión.
    ''' </summary>
    Public Sub EncajarTexto(l As Label, tamanoMinimo As Single)
        Dim texto As String = If(l.Text, "")
        If texto = "" OrElse l.Width <= 0 Then Return
        Dim tamano As Single = l.Font.Size
        Dim fuente As Font = l.Font
        While tamano > tamanoMinimo AndAlso
              TextRenderer.MeasureText(texto, fuente, New Size(Integer.MaxValue, l.Height), TextFormatFlags.SingleLine Or TextFormatFlags.NoPadding).Width > l.Width
            tamano -= 0.5F
            fuente = New Font(l.Font.FontFamily, tamano, l.Font.Style)
        End While
        If fuente IsNot l.Font Then l.Font = fuente
        l.AutoEllipsis = True
        Dim ayuda As New ToolTip()
        ayuda.SetToolTip(l, texto)
        l.AccessibleName = texto
    End Sub

    Public Function Tarjeta() As Panel
        Dim p As New Panel()
        p.Tag = "tarjeta"
        p.BackColor = Tema.Tarjeta
        p.Padding = New Padding(16, 12, 16, 12)
        Return p
    End Function

    Public Function Boton(texto As String, estilo As EstiloBoton, Optional icono As Integer = 0, Optional ancho As Integer = 140) As Button
        Dim b As New Button()
        b.Text = texto
        b.FlatStyle = FlatStyle.Flat
        b.UseVisualStyleBackColor = False
        b.Font = New Font("Segoe UI Semibold", 9.5F)
        b.Size = New Size(ancho, 34)
        b.Margin = New Padding(0, 0, 8, 0)
        Select Case estilo
            Case EstiloBoton.Primario
                b.BackColor = Tema.Acento : b.ForeColor = Color.White : b.FlatAppearance.BorderSize = 0
            Case EstiloBoton.Exito
                b.BackColor = Tema.Exito : b.ForeColor = Color.White : b.FlatAppearance.BorderSize = 0
            Case EstiloBoton.Peligro
                b.BackColor = Color.White : b.ForeColor = Tema.Peligro
                b.FlatAppearance.BorderColor = Color.FromArgb(252, 165, 165) : b.FlatAppearance.BorderSize = 1
            Case Else
                b.BackColor = Color.White : b.ForeColor = TextoBoton
                b.FlatAppearance.BorderColor = BordeBoton : b.FlatAppearance.BorderSize = 1
        End Select
        If icono <> 0 Then AddHandler b.HandleCreated, Sub(s As Object, e As EventArgs) Tema.PonerIcono(b, icono)
        Return b
    End Function

    ''' <summary>Fila horizontal de controles (botones, filtros) que se acomoda arriba de su contenedor.</summary>
    Public Function Fila(alto As Integer, ParamArray controles() As Control) As FlowLayoutPanel
        Dim f As New FlowLayoutPanel()
        f.Dock = DockStyle.Top
        f.Height = alto
        f.WrapContents = False
        f.BackColor = Color.Transparent
        f.Padding = New Padding(0, 0, 0, 0)
        f.Controls.AddRange(controles)
        Return f
    End Function

    ''' <summary>Separador transparente de cierto alto (para dar aire entre bloques acoplados arriba).</summary>
    Public Function Espacio(alto As Integer, Optional borde As DockStyle = DockStyle.Top) As Panel
        Dim p As New Panel()
        p.Dock = borde
        p.Height = alto
        p.Width = alto
        p.BackColor = Color.Transparent
        Return p
    End Function

    ''' <summary>Grilla de solo lectura con el estilo del sistema, acoplada a todo el espacio.</summary>
    Public Function Grilla() As DataGridView
        Dim g As New DataGridView()
        g.Dock = DockStyle.Fill
        Util.PrepararGrilla(g)
        Return g
    End Function

    ''' <summary>Formatea columnas de dinero (N2, alineadas a la derecha) si existen.</summary>
    Public Sub ColumnasDinero(g As DataGridView, ParamArray nombres() As String)
        For Each n As String In nombres
            If g.Columns.Contains(n) Then
                g.Columns(n).DefaultCellStyle.Format = "N2"
                g.Columns(n).DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
                g.Columns(n).HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight
            End If
        Next
    End Sub

    ''' <summary>Alinea a la derecha columnas numéricas enteras.</summary>
    Public Sub ColumnasNumero(g As DataGridView, ParamArray nombres() As String)
        For Each n As String In nombres
            If g.Columns.Contains(n) Then
                g.Columns(n).DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
                g.Columns(n).HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight
            End If
        Next
    End Sub

    Private Declare Unicode Function SendMessage Lib "user32" Alias "SendMessageW" (hWnd As IntPtr, msg As Integer, wParam As IntPtr, lParam As String) As IntPtr

    ''' <summary>
    ''' Filas que una lista trae de una vez. Con más (por ejemplo, 100 mil productos), se muestran
    ''' estas y el buscador consulta la base con lo que se escribe.
    ''' </summary>
    Public Const FilasMaximas As Integer = 2000

    ''' <summary>Cambia el texto de ayuda (el que se ve en gris) de un buscador.</summary>
    Public Sub PonerAyuda(t As TextBox, ayuda As String)
        t.AccessibleName = ayuda
        If t.IsHandleCreated Then SendMessage(t.Handle, &H1501, New IntPtr(1), ayuda)
    End Sub

    ''' <summary>
    ''' Al escribir en el buscador, después de una pausa corta, llama a recargar con el texto (para
    ''' buscar en la base cuando la lista no trae todas las filas).
    ''' </summary>
    Public Sub BuscarEnBase(t As TextBox, recargar As Action(Of String))
        Dim reloj As New System.Windows.Forms.Timer() With {.Interval = 400}
        AddHandler reloj.Tick, Sub(s As Object, e As EventArgs)
                                   reloj.Stop()
                                   recargar(t.Text.Trim())
                               End Sub
        AddHandler t.TextChanged, Sub(s As Object, e As EventArgs)
                                      reloj.Stop()
                                      reloj.Start()
                                  End Sub
        AddHandler t.Disposed, Sub(s As Object, e As EventArgs) reloj.Dispose()
    End Sub

    ''' <summary>Condición SQL "alguna de estas columnas contiene @buscar" (vacía si no hay texto).</summary>
    Public Function CondicionBuscar(texto As String, ParamArray columnas() As String) As String
        If String.IsNullOrWhiteSpace(texto) Then Return ""
        Return " AND (" & String.Join(" OR ", columnas.Select(Function(c) "IFNULL(" & c & ", '') LIKE @buscar")) & ")"
    End Function

    ''' <summary>Texto para LIKE con los comodines escapados.</summary>
    Public Function PatronBuscar(texto As String) As String
        Return "%" & If(texto, "").Trim().Replace("\", "\\").Replace("%", "\%").Replace("_", "\_") & "%"
    End Function

    ''' <summary>
    ''' Pone una caja de búsqueda encima de una tabla (en su mismo contenedor) que filtra
    ''' mientras se escribe por las columnas indicadas. Sigue filtrando cuando la tabla se recarga.
    ''' </summary>
    Public Function Buscador(g As DataGridView, ayuda As String, ParamArray columnas() As String) As TextBox
        ' La tabla y la caja van juntas en un contenedor que ocupa el lugar exacto de la tabla:
        ' así nada depende de coordenadas (que Windows reescala después según los DPI).
        Dim padre As Control = g.Parent
        Dim host As New Panel()
        host.BackColor = Color.Transparent
        host.Bounds = g.Bounds
        host.Anchor = g.Anchor
        host.TabIndex = g.TabIndex
        padre.Controls.Remove(g)
        g.Dock = DockStyle.Fill

        Dim t As New TextBox()
        t.Font = New Font("Segoe UI", 10.5F)
        t.AccessibleName = ayuda
        t.Dock = DockStyle.Top
        AddHandler t.HandleCreated, Sub(s As Object, e As EventArgs) SendMessage(t.Handle, &H1501, New IntPtr(1), ayuda)
        Dim separador As New Panel() With {.Dock = DockStyle.Top, .Height = 12, .BackColor = Color.Transparent}
        Dim fila As New Panel() With {.Dock = DockStyle.Top, .Height = t.PreferredHeight, .BackColor = Color.Transparent}
        ' La caja no ocupa todo el ancho: un buscador corto se lee como buscador, no como un campo más.
        t.Dock = DockStyle.Left
        t.Width = 340
        fila.Controls.Add(t)
        host.Controls.Add(g)
        host.Controls.Add(separador)
        host.Controls.Add(fila)
        padre.Controls.Add(host)
        t.TabIndex = 0 : g.TabIndex = 1

        Dim aplicar As Action =
            Sub()
                Dim dt As DataTable = TryCast(g.DataSource, DataTable)
                If dt Is Nothing Then Return
                Dim texto As String = t.Text.Trim()
                If texto = "" Then
                    dt.DefaultView.RowFilter = ""
                    Tema.MensajeVacia(g, "No hay nada para mostrar.")
                    Return
                End If
                Dim seguro As New System.Text.StringBuilder()
                For Each ch As Char In texto
                    Select Case ch
                        Case "'"c : seguro.Append("''")
                        Case "["c, "]"c, "*"c, "%"c : seguro.Append("[").Append(ch).Append("]")
                        Case Else : seguro.Append(ch)
                    End Select
                Next
                Dim partes As New List(Of String)()
                For Each c As String In columnas
                    If dt.Columns.Contains(c) Then partes.Add("CONVERT([" & c & "], 'System.String') LIKE '%" & seguro.ToString() & "%'")
                Next
                dt.DefaultView.RowFilter = String.Join(" OR ", partes)
                Tema.MensajeVacia(g, "Nada coincide con “" & texto & "”.")
            End Sub
        AddHandler t.TextChanged, Sub(s As Object, e As EventArgs) aplicar()
        AddHandler g.DataSourceChanged, Sub(s As Object, e As EventArgs) aplicar()
        AddHandler t.KeyDown, Sub(s As Object, e As KeyEventArgs)
                                  If e.KeyCode = Keys.Escape AndAlso t.Text <> "" Then
                                      t.Clear()
                                      e.SuppressKeyPress = True
                                  End If
                              End Sub
        Return t
    End Function

    ''' <summary>Diálogo de confirmación con el botón nombrado por la acción.</summary>
    Public Function Confirmar(propietario As IWin32Window, titulo As String, mensaje As String,
                              accion As String, peligro As Boolean) As Boolean
        Using f As New Form()
            f.SuspendLayout()
            f.Text = titulo
            f.FormBorderStyle = FormBorderStyle.FixedDialog
            f.MaximizeBox = False : f.MinimizeBox = False : f.ShowIcon = False : f.ShowInTaskbar = False
            f.StartPosition = If(propietario Is Nothing, FormStartPosition.CenterScreen, FormStartPosition.CenterParent)
            f.BackColor = Color.White
            f.Font = New Font("Segoe UI", 10.0F)
            f.Padding = New Padding(24, 20, 24, 18)

            Const anchoTexto As Integer = 400
            Dim alto As Integer
            Using g As Graphics = f.CreateGraphics()
                Dim medida As Size = TextRenderer.MeasureText(g, mensaje, f.Font, New Size(CInt(anchoTexto * g.DpiX / 96.0F), 0),
                                                            TextFormatFlags.WordBreak Or TextFormatFlags.NoPrefix)
                alto = CInt(Math.Ceiling(medida.Height * 96.0F / g.DpiY))
            End Using
            f.ClientSize = New Size(anchoTexto + 48, alto + 20 + 18 + 24 + 38)

            Dim lbl As Label = Etiqueta(mensaje, False, 10.0F)
            lbl.UseMnemonic = False
            lbl.Dock = DockStyle.Fill
            lbl.TextAlign = ContentAlignment.TopLeft

            Dim ok As Button = Boton(accion, If(peligro, EstiloBoton.Peligro, EstiloBoton.Primario), 0, 110)
            ' Ancho según el texto (a 96 ppp; Windows lo escala después) para que nunca se corte.
            Using g As Graphics = f.CreateGraphics()
                Dim textoAncho As Integer = CInt(Math.Ceiling(TextRenderer.MeasureText(g, accion, ok.Font).Width * 96.0F / g.DpiX))
                ok.Width = Math.Max(110, textoAncho + 40)
            End Using
            Dim cancelar As Button = Boton("Cancelar", EstiloBoton.Secundario, 0, 110)
            ok.DialogResult = System.Windows.Forms.DialogResult.OK
            cancelar.DialogResult = System.Windows.Forms.DialogResult.Cancel
            ok.Margin = New Padding(0) : cancelar.Margin = New Padding(0, 0, 8, 0)
            Dim botones As New FlowLayoutPanel()
            botones.Dock = DockStyle.Bottom : botones.Height = 38
            botones.FlowDirection = FlowDirection.RightToLeft
            botones.Controls.Add(ok) : botones.Controls.Add(cancelar)
            f.CancelButton = cancelar
            ' En lo que no se puede deshacer, Enter no confirma: hay que elegir el botón rojo.
            If Not peligro Then f.AcceptButton = ok

            f.Controls.Add(lbl)
            f.Controls.Add(botones)
            f.AutoScaleDimensions = New SizeF(96.0F, 96.0F)
            f.AutoScaleMode = AutoScaleMode.Dpi
            f.ResumeLayout(False)
            Tema.Aplicar(f)
            f.ActiveControl = If(peligro, cancelar, ok)
            Return Ui.MostrarModal(f, propietario) = System.Windows.Forms.DialogResult.OK
        End Using
    End Function

    ''' <summary>
    ''' Pide un número con un pequeño diálogo. Devuelve Nothing si se cancela.
    ''' Si se pasa "concepto", también pide un texto (queda en conceptoEscrito).
    ''' </summary>
    Public Function PedirMonto(propietario As IWin32Window, titulo As String, mensaje As String, ByRef conceptoEscrito As String,
                               Optional pedirConcepto As Boolean = False, Optional valorInicial As String = "",
                               Optional etiquetaConcepto As String = "Concepto", Optional permitirNegativo As Boolean = False,
                               Optional esCantidad As Boolean = False) As Decimal?
        Using f As New Form()
            f.SuspendLayout()
            f.Text = titulo
            f.FormBorderStyle = FormBorderStyle.FixedDialog
            f.MaximizeBox = False : f.MinimizeBox = False : f.ShowIcon = False : f.ShowInTaskbar = False
            f.StartPosition = FormStartPosition.CenterParent
            f.BackColor = Color.White
            f.Font = New Font("Segoe UI", 10.0F)
            f.ClientSize = New Size(380, If(pedirConcepto, 250, 180))
            f.Padding = New Padding(20, 16, 20, 16)

            Dim lbl As Label = Etiqueta(mensaje, False, 10.0F)
            lbl.Dock = DockStyle.Top : lbl.Height = 40
            Dim txt As New TextBox()
            txt.Dock = DockStyle.Top
            txt.Font = New Font("Segoe UI", 14.0F)
            txt.TextAlign = HorizontalAlignment.Right
            txt.Text = valorInicial
            Dim lblC As Label = Etiqueta(etiquetaConcepto, True, 9.0F)
            lblC.Dock = DockStyle.Top : lblC.Height = 30 : lblC.TextAlign = ContentAlignment.BottomLeft
            Dim txtC As New TextBox()
            txtC.Dock = DockStyle.Top
            txtC.MaxLength = 250

            Dim ok As Button = Boton("Aceptar", EstiloBoton.Primario, 0, 110)
            Dim cancelar As Button = Boton("Cancelar", EstiloBoton.Secundario, 0, 110)
            ok.DialogResult = System.Windows.Forms.DialogResult.OK
            cancelar.DialogResult = System.Windows.Forms.DialogResult.Cancel
            Dim botones As New FlowLayoutPanel()
            botones.Dock = DockStyle.Bottom : botones.Height = 38
            botones.FlowDirection = FlowDirection.RightToLeft
            botones.Controls.Add(ok) : botones.Controls.Add(cancelar)
            f.AcceptButton = ok : f.CancelButton = cancelar
            ' Orden del tabulador: monto, concepto, aceptar, cancelar.
            txt.TabIndex = 0 : txtC.TabIndex = 1 : botones.TabIndex = 2
            ok.TabIndex = 0 : cancelar.TabIndex = 1
            lbl.TabStop = False : lblC.TabStop = False

            f.Controls.Add(botones)
            If pedirConcepto Then
                f.Controls.Add(txtC)
                f.Controls.Add(lblC)
            End If
            f.Controls.Add(txt)
            f.Controls.Add(lbl)
            f.AutoScaleDimensions = New SizeF(96.0F, 96.0F)
            f.AutoScaleMode = AutoScaleMode.Dpi
            f.ResumeLayout(False)
            Tema.Aplicar(f)
            AddHandler f.Shown, Sub(s As Object, e As EventArgs)
                                    txt.SelectAll()
                                    txt.Focus()
                                End Sub

            Do
                If Ui.MostrarModal(f, propietario) <> System.Windows.Forms.DialogResult.OK Then Return Nothing
                Dim valor As Decimal
                ' Una cantidad (kilos, metros) no lleva separador de miles: "1.250" es kilo y cuarto.
                Dim leido As Boolean = If(esCantidad, Cantidades.Leer(txt.Text, valor), Util.LeerDecimal(txt.Text, valor))
                If leido AndAlso (permitirNegativo OrElse valor >= 0) Then
                    conceptoEscrito = txtC.Text.Trim()
                    Return valor
                End If
                Ui.Mensaje(f, If(esCantidad, "Escriba una cantidad válida, por ejemplo 3 o 1.5 (hasta 3 decimales).", "Escriba un número válido, por ejemplo 150.50"),
                                titulo, MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Loop
        End Using
    End Function

    ''' <summary>
    ''' Pide una contraseña nueva dos veces. Devuelve Nothing si se cancela.
    ''' "claveActual" evita que se repita la misma clave.
    ''' </summary>
    ''' <summary>
    ''' Pide que un administrador autorice una acción en esta caja con su usuario y contraseña, sin
    ''' cerrar la sesión del empleado. Si quien usa la caja ya es administrador, no pregunta nada y
    ''' devuelve Nothing (la acción se registra a su nombre). Devuelve Nothing también si se cancela:
    ''' en ese caso, cancelado queda en True.
    ''' </summary>
    Public Function PedirAutorizacion(propietario As IWin32Window, accion As String, detalle As String, ByRef cancelado As Boolean) As Autorizacion
        cancelado = False
        If Seguridad.PuedeSinAutorizacion(accion) Then Return Nothing
        Using f As New Form()
            f.SuspendLayout()
            f.Text = "Autorización"
            f.FormBorderStyle = FormBorderStyle.FixedDialog
            f.MaximizeBox = False : f.MinimizeBox = False : f.ShowIcon = False : f.ShowInTaskbar = False
            f.StartPosition = FormStartPosition.CenterParent
            f.BackColor = Color.White
            f.Font = New Font("Segoe UI", 10.0F)
            f.ClientSize = New Size(420, 300)
            f.Padding = New Padding(20, 16, 20, 16)

            Dim lbl As Label = Etiqueta("Para " & accion & " hace falta que un supervisor o un administrador escriba su usuario y su contraseña (o su PIN)." &
                                        If(String.IsNullOrEmpty(detalle), "", vbCrLf & detalle), False, 10.0F)
            lbl.Dock = DockStyle.Top : lbl.Height = 64
            Dim lbl1 As Label = Etiqueta("Usuario de quien autoriza", True, 9.0F)
            lbl1.Dock = DockStyle.Top : lbl1.Height = 26 : lbl1.TextAlign = ContentAlignment.BottomLeft
            Dim txt1 As New TextBox() With {.Dock = DockStyle.Top, .MaxLength = 80, .AccessibleName = "Usuario de quien autoriza"}
            Dim lbl2 As Label = Etiqueta("Contraseña o PIN", True, 9.0F)
            lbl2.Dock = DockStyle.Top : lbl2.Height = 30 : lbl2.TextAlign = ContentAlignment.BottomLeft
            Dim txt2 As New TextBox() With {.Dock = DockStyle.Top, .UseSystemPasswordChar = True, .MaxLength = 100,
                                            .AccessibleName = "Contraseña o PIN de quien autoriza"}
            Dim lblError As Label = Etiqueta("", False, 9.0F)
            lblError.ForeColor = Tema.Peligro
            lblError.Dock = DockStyle.Top : lblError.Height = 30 : lblError.TextAlign = ContentAlignment.MiddleLeft

            Dim ok As Button = Boton("Autorizar", EstiloBoton.Primario, 0, 110)
            Dim cancelar As Button = Boton("Cancelar", EstiloBoton.Secundario, 0, 110)
            cancelar.DialogResult = System.Windows.Forms.DialogResult.Cancel
            Dim botones As New FlowLayoutPanel()
            botones.Dock = DockStyle.Bottom : botones.Height = 38
            botones.FlowDirection = FlowDirection.RightToLeft
            botones.Controls.Add(ok) : botones.Controls.Add(cancelar)
            f.AcceptButton = ok : f.CancelButton = cancelar
            txt1.TabIndex = 0 : txt2.TabIndex = 1 : botones.TabIndex = 2
            ok.TabIndex = 0 : cancelar.TabIndex = 1
            For Each l As Label In {lbl, lbl1, lbl2, lblError}
                l.TabStop = False
            Next

            Dim resultado As Autorizacion = Nothing
            AddHandler ok.Click, Sub(s As Object, e As EventArgs)
                                     Try
                                         resultado = Seguridad.Autorizar(txt1.Text, txt2.Text, accion)
                                         f.DialogResult = System.Windows.Forms.DialogResult.OK
                                     Catch ex As Exception When TypeOf ex Is UnauthorizedAccessException OrElse TypeOf ex Is MySqlConnector.MySqlException
                                         lblError.Text = BD.MensajeError(ex)
                                         txt2.Clear()
                                         txt2.Focus()
                                     End Try
                                 End Sub

            f.Controls.Add(botones)
            f.Controls.Add(lblError)
            f.Controls.Add(txt2)
            f.Controls.Add(lbl2)
            f.Controls.Add(txt1)
            f.Controls.Add(lbl1)
            f.Controls.Add(lbl)
            f.AutoScaleDimensions = New SizeF(96.0F, 96.0F)
            f.AutoScaleMode = AutoScaleMode.Dpi
            f.ResumeLayout(False)
            Tema.Aplicar(f)
            AddHandler f.Shown, Sub(s As Object, e As EventArgs) txt1.Focus()
            ' Con el detalle (por ejemplo, cuánto se saca de la caja) el texto puede necesitar más renglones.
            AddHandler f.Load, Sub(s As Object, e As EventArgs)
                                   Dim falta As Integer = TextRenderer.MeasureText(lbl.Text, lbl.Font, New Size(lbl.ClientSize.Width, Integer.MaxValue),
                                                              TextFormatFlags.WordBreak Or TextFormatFlags.TextBoxControl).Height + 4 - lbl.Height
                                   If falta > 0 Then
                                       lbl.Height += falta
                                       f.Height += falta
                                   End If
                               End Sub

            If Ui.MostrarModal(f, propietario) <> System.Windows.Forms.DialogResult.OK Then
                cancelado = True
                Return Nothing
            End If
            Return resultado
        End Using
    End Function

    ''' <summary>
    ''' Muestra una lista para elegir una fila (doble clic o Enter). Devuelve la fila elegida, o
    ''' Nothing si se cancela. Se usa cuando una búsqueda encuentra varias coincidencias.
    ''' </summary>
    Public Function ElegirFila(propietario As IWin32Window, titulo As String, mensaje As String, tabla As DataTable) As DataRow
        Using f As New Form()
            f.SuspendLayout()
            f.Text = titulo
            f.FormBorderStyle = FormBorderStyle.Sizable
            f.MaximizeBox = False : f.MinimizeBox = False : f.ShowIcon = False : f.ShowInTaskbar = False
            f.StartPosition = FormStartPosition.CenterParent
            f.BackColor = Color.White
            f.Font = New Font("Segoe UI", 10.0F)
            f.ClientSize = New Size(640, 420)
            f.MinimumSize = New Size(420, 300)
            f.Padding = New Padding(16, 12, 16, 12)

            Dim lbl As Label = Etiqueta(mensaje & " Elija uno con doble clic o Enter.", False, 10.0F)
            lbl.Dock = DockStyle.Top : lbl.Height = 44 : lbl.TabStop = False
            Dim g As DataGridView = Grilla()
            g.Dock = DockStyle.Fill
            g.DataSource = tabla
            g.AccessibleName = "Resultados"

            Dim ok As Button = Boton("Elegir", EstiloBoton.Primario, 0, 110)
            Dim cancelar As Button = Boton("Cancelar", EstiloBoton.Secundario, 0, 110)
            cancelar.DialogResult = System.Windows.Forms.DialogResult.Cancel
            Dim botones As New FlowLayoutPanel()
            botones.Dock = DockStyle.Bottom : botones.Height = 44
            botones.FlowDirection = FlowDirection.RightToLeft
            botones.Padding = New Padding(0, 6, 0, 0)
            botones.Controls.Add(ok) : botones.Controls.Add(cancelar)
            f.CancelButton = cancelar

            Dim elegida As DataRow = Nothing
            Dim elegir As Action = Sub()
                                       If g.CurrentRow Is Nothing Then Return
                                       Dim v As DataRowView = TryCast(g.CurrentRow.DataBoundItem, DataRowView)
                                       If v Is Nothing Then Return
                                       elegida = v.Row
                                       f.DialogResult = System.Windows.Forms.DialogResult.OK
                                   End Sub
            AddHandler ok.Click, Sub(s As Object, e As EventArgs) elegir()
            AddHandler g.CellDoubleClick, Sub(s As Object, e As DataGridViewCellEventArgs)
                                              If e.RowIndex >= 0 Then elegir()
                                          End Sub
            AddHandler g.KeyDown, Sub(s As Object, e As KeyEventArgs)
                                      If e.KeyCode = Keys.Enter Then
                                          e.SuppressKeyPress = True
                                          elegir()
                                      End If
                                  End Sub

            f.Controls.Add(g)
            f.Controls.Add(botones)
            f.Controls.Add(lbl)
            f.AutoScaleDimensions = New SizeF(96.0F, 96.0F)
            f.AutoScaleMode = AutoScaleMode.Dpi
            f.ResumeLayout(False)
            Tema.Aplicar(f)
            AddHandler f.Shown, Sub(s As Object, e As EventArgs) g.Focus()

            If Ui.MostrarModal(f, propietario) <> System.Windows.Forms.DialogResult.OK Then Return Nothing
            Return elegida
        End Using
    End Function

    Public Function PedirClaveNueva(propietario As IWin32Window, usuario As String, claveActual As String) As String
        Using f As New Form()
            f.SuspendLayout()
            f.Text = "Cambiar contraseña"
            f.FormBorderStyle = FormBorderStyle.FixedDialog
            f.MaximizeBox = False : f.MinimizeBox = False : f.ShowIcon = False : f.ShowInTaskbar = False
            f.StartPosition = FormStartPosition.CenterParent
            f.BackColor = Color.White
            f.Font = New Font("Segoe UI", 10.0F)
            f.ClientSize = New Size(400, 290)
            f.Padding = New Padding(20, 16, 20, 16)

            Dim lbl As Label = Etiqueta("Hola, " & usuario & ". Por seguridad, elija una contraseña nueva antes de continuar.", False, 10.0F)
            lbl.Dock = DockStyle.Top : lbl.Height = 52
            Dim lbl1 As Label = Etiqueta("Contraseña nueva (mínimo " & Seguridad.LargoMinimoClave & " caracteres)", True, 9.0F)
            lbl1.Dock = DockStyle.Top : lbl1.Height = 26 : lbl1.TextAlign = ContentAlignment.BottomLeft
            Dim txt1 As New TextBox() With {.Dock = DockStyle.Top, .UseSystemPasswordChar = True, .MaxLength = 100,
                                            .AccessibleName = "Contraseña nueva"}
            Dim lbl2 As Label = Etiqueta("Repita la contraseña", True, 9.0F)
            lbl2.Dock = DockStyle.Top : lbl2.Height = 30 : lbl2.TextAlign = ContentAlignment.BottomLeft
            Dim txt2 As New TextBox() With {.Dock = DockStyle.Top, .UseSystemPasswordChar = True, .MaxLength = 100,
                                            .AccessibleName = "Repita la contraseña"}
            Dim lblError As Label = Etiqueta("", False, 9.0F)
            lblError.ForeColor = Tema.Peligro
            lblError.Dock = DockStyle.Top : lblError.Height = 30 : lblError.TextAlign = ContentAlignment.MiddleLeft

            Dim ok As Button = Boton("Guardar", EstiloBoton.Primario, 0, 110)
            Dim cancelar As Button = Boton("Cancelar", EstiloBoton.Secundario, 0, 110)
            cancelar.DialogResult = System.Windows.Forms.DialogResult.Cancel
            Dim botones As New FlowLayoutPanel()
            botones.Dock = DockStyle.Bottom : botones.Height = 38
            botones.FlowDirection = FlowDirection.RightToLeft
            botones.Controls.Add(ok) : botones.Controls.Add(cancelar)
            f.AcceptButton = ok : f.CancelButton = cancelar
            txt1.TabIndex = 0 : txt2.TabIndex = 1 : botones.TabIndex = 2
            ok.TabIndex = 0 : cancelar.TabIndex = 1
            For Each l As Label In {lbl, lbl1, lbl2, lblError}
                l.TabStop = False
            Next

            AddHandler ok.Click, Sub(s As Object, e As EventArgs)
                                     Dim aviso As String = ""
                                     If txt1.Text.Length < Seguridad.LargoMinimoClave Then
                                         aviso = "La contraseña debe tener al menos " & Seguridad.LargoMinimoClave & " caracteres."
                                     ElseIf txt1.Text <> txt2.Text Then
                                         aviso = "Las dos contraseñas no coinciden."
                                     ElseIf txt1.Text = claveActual Then
                                         aviso = "La contraseña nueva debe ser distinta de la actual."
                                     End If
                                     If aviso = "" Then
                                         f.DialogResult = System.Windows.Forms.DialogResult.OK
                                     Else
                                         lblError.Text = aviso
                                         txt1.SelectAll()
                                         txt1.Focus()
                                     End If
                                 End Sub

            f.Controls.Add(botones)
            f.Controls.Add(lblError)
            f.Controls.Add(txt2)
            f.Controls.Add(lbl2)
            f.Controls.Add(txt1)
            f.Controls.Add(lbl1)
            f.Controls.Add(lbl)
            f.AutoScaleDimensions = New SizeF(96.0F, 96.0F)
            f.AutoScaleMode = AutoScaleMode.Dpi
            f.ResumeLayout(False)
            Tema.Aplicar(f)
            AddHandler f.Shown, Sub(s As Object, e As EventArgs) txt1.Focus()
            ' Con el detalle (por ejemplo, cuánto se saca de la caja) el texto puede necesitar más renglones.
            AddHandler f.Load, Sub(s As Object, e As EventArgs)
                                   Dim falta As Integer = TextRenderer.MeasureText(lbl.Text, lbl.Font, New Size(lbl.ClientSize.Width, Integer.MaxValue),
                                                              TextFormatFlags.WordBreak Or TextFormatFlags.TextBoxControl).Height + 4 - lbl.Height
                                   If falta > 0 Then
                                       lbl.Height += falta
                                       f.Height += falta
                                   End If
                               End Sub

            If Ui.MostrarModal(f, propietario) <> System.Windows.Forms.DialogResult.OK Then Return Nothing
            Return txt1.Text
        End Using
    End Function

    ''' <summary>
    ''' Primera vez que se usa el sistema: pide el usuario y la contraseña del administrador
    ''' (no hay usuarios con claves conocidas) y si se cargan datos de ejemplo.
    ''' Devuelve False si se cancela.
    ''' </summary>
    Public Function PedirPrimerAdministrador(propietario As IWin32Window, ByRef nombre As String, ByRef clave As String,
                                             ByRef cargarEjemplos As Boolean) As Boolean
        Using f As New Form()
            f.SuspendLayout()
            f.Text = "Primer uso"
            f.FormBorderStyle = FormBorderStyle.FixedDialog
            f.MaximizeBox = False : f.MinimizeBox = False : f.ShowIcon = False : f.ShowInTaskbar = False
            f.StartPosition = FormStartPosition.CenterParent
            f.BackColor = Color.White
            f.Font = New Font("Segoe UI", 10.0F)
            f.ClientSize = New Size(420, 420)
            f.Padding = New Padding(20, 16, 20, 16)

            Dim lbl As Label = Etiqueta("Bienvenido. Cree el usuario administrador: con él entrará y podrá crear a los demás usuarios.", False, 10.0F)
            lbl.Dock = DockStyle.Top : lbl.Height = 52
            Dim lblN As Label = Etiqueta("Usuario", True, 9.0F)
            lblN.Dock = DockStyle.Top : lblN.Height = 26 : lblN.TextAlign = ContentAlignment.BottomLeft
            Dim txtN As New TextBox() With {.Dock = DockStyle.Top, .MaxLength = 80, .AccessibleName = "Usuario"}
            Dim lbl1 As Label = Etiqueta("Contraseña (mínimo " & Seguridad.LargoMinimoClave & " caracteres)", True, 9.0F)
            lbl1.Dock = DockStyle.Top : lbl1.Height = 30 : lbl1.TextAlign = ContentAlignment.BottomLeft
            Dim txt1 As New TextBox() With {.Dock = DockStyle.Top, .UseSystemPasswordChar = True, .MaxLength = 100,
                                            .AccessibleName = "Contraseña"}
            Dim lbl2 As Label = Etiqueta("Repita la contraseña", True, 9.0F)
            lbl2.Dock = DockStyle.Top : lbl2.Height = 30 : lbl2.TextAlign = ContentAlignment.BottomLeft
            Dim txt2 As New TextBox() With {.Dock = DockStyle.Top, .UseSystemPasswordChar = True, .MaxLength = 100,
                                            .AccessibleName = "Repita la contraseña"}
            Dim chk As New CheckBox() With {.Dock = DockStyle.Top, .Height = 40, .Text = "Cargar productos y clientes de ejemplo para probar el sistema"}
            Dim lblError As Label = Etiqueta("", False, 9.0F)
            lblError.ForeColor = Tema.Peligro
            lblError.Dock = DockStyle.Top : lblError.Height = 30 : lblError.TextAlign = ContentAlignment.MiddleLeft

            Dim ok As Button = Boton("Crear administrador", EstiloBoton.Primario, 0, 170)
            Dim cancelar As Button = Boton("Salir", EstiloBoton.Secundario, 0, 110)
            cancelar.DialogResult = System.Windows.Forms.DialogResult.Cancel
            Dim botones As New FlowLayoutPanel()
            botones.Dock = DockStyle.Bottom : botones.Height = 38
            botones.FlowDirection = FlowDirection.RightToLeft
            botones.Controls.Add(ok) : botones.Controls.Add(cancelar)
            f.AcceptButton = ok : f.CancelButton = cancelar
            txtN.TabIndex = 0 : txt1.TabIndex = 1 : txt2.TabIndex = 2 : chk.TabIndex = 3 : botones.TabIndex = 4
            ok.TabIndex = 0 : cancelar.TabIndex = 1
            For Each l As Label In {lbl, lblN, lbl1, lbl2, lblError}
                l.TabStop = False
            Next

            AddHandler ok.Click, Sub(s As Object, e As EventArgs)
                                     Dim aviso As String = ""
                                     Dim n As String = txtN.Text.Trim()
                                     If n = "" Then
                                         aviso = "Escriba el nombre del usuario."
                                     ElseIf txt1.Text.Length < Seguridad.LargoMinimoClave Then
                                         aviso = "La contraseña debe tener al menos " & Seguridad.LargoMinimoClave & " caracteres."
                                     ElseIf String.Equals(txt1.Text, n, StringComparison.OrdinalIgnoreCase) Then
                                         aviso = "La contraseña no puede ser igual al usuario."
                                     ElseIf txt1.Text <> txt2.Text Then
                                         aviso = "Las dos contraseñas no coinciden."
                                     End If
                                     If aviso = "" Then
                                         f.DialogResult = System.Windows.Forms.DialogResult.OK
                                     Else
                                         lblError.Text = aviso
                                     End If
                                 End Sub

            f.Controls.Add(botones)
            f.Controls.Add(lblError)
            f.Controls.Add(chk)
            f.Controls.Add(txt2)
            f.Controls.Add(lbl2)
            f.Controls.Add(txt1)
            f.Controls.Add(lbl1)
            f.Controls.Add(txtN)
            f.Controls.Add(lblN)
            f.Controls.Add(lbl)
            f.AutoScaleDimensions = New SizeF(96.0F, 96.0F)
            f.AutoScaleMode = AutoScaleMode.Dpi
            f.ResumeLayout(False)
            Tema.Aplicar(f)
            AddHandler f.Shown, Sub(s As Object, e As EventArgs) txtN.Focus()

            If Ui.MostrarModal(f, propietario) <> System.Windows.Forms.DialogResult.OK Then Return False
            nombre = txtN.Text.Trim()
            clave = txt1.Text
            cargarEjemplos = chk.Checked
            Return True
        End Using
    End Function

    ''' <summary>
    ''' Contraseña olvidada: el administrador elige una nueva y lo confirma con la cuenta que administra el
    ''' servidor de datos (la de MySQL o MariaDB, no la del programa). Devuelve el usuario restablecido, o
    ''' Nothing si se cancela.
    ''' </summary>
    Public Function RestablecerClave(propietario As IWin32Window, usuarioSugerido As String) As String
        Using f As New Form()
            f.SuspendLayout()
            f.Text = "Restablecer la contraseña"
            f.FormBorderStyle = FormBorderStyle.FixedDialog
            f.MaximizeBox = False : f.MinimizeBox = False : f.ShowIcon = False : f.ShowInTaskbar = False
            f.StartPosition = FormStartPosition.CenterParent
            f.BackColor = Color.White
            f.Font = New Font("Segoe UI", 10.0F)
            f.ClientSize = New Size(460, 560)
            f.Padding = New Padding(20, 16, 20, 16)

            Dim lbl As Label = Etiqueta("Si olvidó la contraseña del administrador, elija una nueva. Para confirmar que es el dueño, " &
                                        "escriba el usuario y la contraseña del servidor de datos (MySQL o MariaDB). Con XAMPP " &
                                        "suele ser root y sin contraseña, en la computadora donde está instalado.", False, 9.5F)
            lbl.Dock = DockStyle.Top : lbl.Height = 92
            Dim lblN As Label = Etiqueta("Usuario administrador", True, 9.0F)
            lblN.Dock = DockStyle.Top : lblN.Height = 26 : lblN.TextAlign = ContentAlignment.BottomLeft
            Dim txtN As New TextBox() With {.Dock = DockStyle.Top, .MaxLength = 80, .Text = If(usuarioSugerido, ""), .AccessibleName = "Usuario administrador"}
            Dim lbl1 As Label = Etiqueta("Contraseña nueva (mínimo " & Seguridad.LargoMinimoClave & " caracteres)", True, 9.0F)
            lbl1.Dock = DockStyle.Top : lbl1.Height = 30 : lbl1.TextAlign = ContentAlignment.BottomLeft
            Dim txt1 As New TextBox() With {.Dock = DockStyle.Top, .UseSystemPasswordChar = True, .MaxLength = 100, .AccessibleName = "Contraseña nueva"}
            Dim lbl2 As Label = Etiqueta("Repita la contraseña nueva", True, 9.0F)
            lbl2.Dock = DockStyle.Top : lbl2.Height = 30 : lbl2.TextAlign = ContentAlignment.BottomLeft
            Dim txt2 As New TextBox() With {.Dock = DockStyle.Top, .UseSystemPasswordChar = True, .MaxLength = 100, .AccessibleName = "Repita la contraseña nueva"}
            Dim lblS As Label = Etiqueta("Usuario del servidor de datos", True, 9.0F)
            lblS.Dock = DockStyle.Top : lblS.Height = 38 : lblS.TextAlign = ContentAlignment.BottomLeft
            Dim txtS As New TextBox() With {.Dock = DockStyle.Top, .MaxLength = 80, .Text = "root", .AccessibleName = "Usuario del servidor de datos"}
            Dim lblC As Label = Etiqueta("Contraseña del servidor de datos (vacía si no tiene)", True, 9.0F)
            lblC.Dock = DockStyle.Top : lblC.Height = 30 : lblC.TextAlign = ContentAlignment.BottomLeft
            Dim txtC As New TextBox() With {.Dock = DockStyle.Top, .UseSystemPasswordChar = True, .MaxLength = 100, .AccessibleName = "Contraseña del servidor de datos"}
            Dim lblError As Label = Etiqueta("", False, 9.0F)
            lblError.ForeColor = Tema.Peligro
            lblError.Dock = DockStyle.Top : lblError.Height = 48 : lblError.TextAlign = ContentAlignment.MiddleLeft

            Dim ok As Button = Boton("Restablecer", EstiloBoton.Primario, 0, 140)
            Dim cancelar As Button = Boton("Cancelar", EstiloBoton.Secundario, 0, 110)
            cancelar.DialogResult = System.Windows.Forms.DialogResult.Cancel
            Dim botones As New FlowLayoutPanel()
            botones.Dock = DockStyle.Bottom : botones.Height = 38
            botones.FlowDirection = FlowDirection.RightToLeft
            botones.Controls.Add(ok) : botones.Controls.Add(cancelar)
            f.AcceptButton = ok : f.CancelButton = cancelar
            txtN.TabIndex = 0 : txt1.TabIndex = 1 : txt2.TabIndex = 2 : txtS.TabIndex = 3 : txtC.TabIndex = 4 : botones.TabIndex = 5
            ok.TabIndex = 0 : cancelar.TabIndex = 1
            For Each l As Label In {lbl, lblN, lbl1, lbl2, lblS, lblC, lblError}
                l.TabStop = False
            Next

            AddHandler ok.Click, Sub(s As Object, e As EventArgs)
                                     If txt1.Text <> txt2.Text Then
                                         lblError.Text = "Las dos contraseñas nuevas no coinciden."
                                         Return
                                     End If
                                     Try
                                         f.Cursor = Cursors.WaitCursor
                                         Seguridad.RestablecerClaveConServidor(txtS.Text, txtC.Text, txtN.Text, txt1.Text)
                                         f.DialogResult = System.Windows.Forms.DialogResult.OK
                                     Catch ex As UnauthorizedAccessException
                                         lblError.Text = ex.Message
                                         txtC.SelectAll() : txtC.Focus()
                                     Catch ex As ArgumentException
                                         lblError.Text = ex.Message
                                     Catch ex As Exception
                                         BD.Registrar(ex)
                                         lblError.Text = BD.MensajeError(ex)
                                     Finally
                                         f.Cursor = Cursors.Default
                                     End Try
                                 End Sub

            f.Controls.Add(botones)
            f.Controls.Add(lblError)
            f.Controls.Add(txtC)
            f.Controls.Add(lblC)
            f.Controls.Add(txtS)
            f.Controls.Add(lblS)
            f.Controls.Add(txt2)
            f.Controls.Add(lbl2)
            f.Controls.Add(txt1)
            f.Controls.Add(lbl1)
            f.Controls.Add(txtN)
            f.Controls.Add(lblN)
            f.Controls.Add(lbl)
            f.AutoScaleDimensions = New SizeF(96.0F, 96.0F)
            f.AutoScaleMode = AutoScaleMode.Dpi
            f.ResumeLayout(False)
            Tema.Aplicar(f)
            AddHandler f.Shown, Sub(s As Object, e As EventArgs) If txtN.Text = "" Then txtN.Focus() Else txt1.Focus()

            If Ui.MostrarModal(f, propietario) <> System.Windows.Forms.DialogResult.OK Then Return Nothing
            Return txtN.Text.Trim()
        End Using
    End Function

    ''' <summary>
    ''' Pide un texto que no se debe ver al escribirlo (un PIN). Devuelve Nothing si se cancela.
    ''' </summary>
    Public Function PedirSecreto(propietario As IWin32Window, titulo As String, mensaje As String, largoMaximo As Integer) As String
        Return PedirCampo(propietario, titulo, mensaje, largoMaximo, True)
    End Function

    ''' <summary>Pide un texto corto (un nombre, un motivo). Devuelve Nothing si se cancela.</summary>
    ''' <summary>
    ''' Pide el número de lote y la fecha de vencimiento (los dos opcionales) de lo que entra de un
    ''' producto con lotes. False si se cancela.
    ''' </summary>
    Public Function PedirLote(propietario As IWin32Window, descripcion As String, ByRef lote As String, ByRef vence As Date?) As Boolean
        lote = "" : vence = Nothing
        Dim l As String = PedirTexto(propietario, "Lote", """" & descripcion & """ lleva lotes. Número de lote (opcional):", 40)
        If l Is Nothing Then Return False
        Do
            Dim v As String = PedirTexto(propietario, "Vencimiento", "Fecha de vencimiento del lote (día/mes/año, opcional):", 10)
            If v Is Nothing Then Return False
            If v = "" Then Exit Do
            Dim d As Date
            If Date.TryParseExact(v, {"d/M/yyyy", "d/M/yy", "d-M-yyyy", "yyyy-MM-dd"}, Globalization.CultureInfo.InvariantCulture,
                                  Globalization.DateTimeStyles.None, d) Then
                vence = d
                Exit Do
            End If
            Ui.Mensaje("Escriba la fecha como día/mes/año, por ejemplo 31/12/2027.", "Vencimiento", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        Loop
        lote = l
        Return True
    End Function

    ''' <summary>
    ''' Pide los números de serie o IMEI de las unidades de un producto (se escanean uno tras
    ''' otro, cada uno en su renglón). Nothing si se cancela. "sugeridas" son los números que se
    ''' pueden elegir (los disponibles al vender, los vendidos al devolver).
    ''' </summary>
    Public Function PedirSeries(propietario As IWin32Window, descripcion As String, cantidad As Integer,
                                Optional sugeridas As IList(Of String) = Nothing, Optional yaEscritas As IList(Of String) = Nothing) As List(Of String)
        Using f As New Form()
            f.SuspendLayout()
            f.Text = "Números de serie"
            f.FormBorderStyle = FormBorderStyle.FixedDialog
            f.MaximizeBox = False : f.MinimizeBox = False : f.ShowIcon = False : f.ShowInTaskbar = False
            f.StartPosition = FormStartPosition.CenterParent
            f.BackColor = Color.White
            f.Font = New Font("Segoe UI", 10.0F)
            f.Padding = New Padding(20, 16, 20, 14)
            f.ClientSize = New Size(460, 420)
            Dim ayuda As Label = Etiqueta("""" & descripcion & """ lleva número de serie o IMEI. Escanee o escriba el de cada unidad (" &
                                          cantidad & "), uno por renglón." &
                                          If(sugeridas IsNot Nothing AndAlso sugeridas.Count > 0, " Doble clic en la lista para tomar uno.", ""), True, 9.5F)
            ayuda.Dock = DockStyle.Top : ayuda.Height = 64 : ayuda.TextAlign = ContentAlignment.TopLeft
            Dim txt As New TextBox() With {.Multiline = True, .ScrollBars = ScrollBars.Vertical, .Dock = DockStyle.Fill, .AcceptsReturn = True,
                                           .AccessibleName = "Números de serie", .Font = New Font("Consolas", 11.0F)}
            If yaEscritas IsNot Nothing Then txt.Text = String.Join(Environment.NewLine, yaEscritas) & If(yaEscritas.Count > 0, Environment.NewLine, "")
            Dim lista As New ListBox() With {.Dock = DockStyle.Right, .Width = 170, .IntegralHeight = False}
            If sugeridas IsNot Nothing Then
                For Each s As String In sugeridas
                    lista.Items.Add(s)
                Next
            End If
            lista.Visible = sugeridas IsNot Nothing AndAlso sugeridas.Count > 0
            AddHandler lista.DoubleClick, Sub()
                                              If lista.SelectedItem Is Nothing Then Return
                                              Dim s As String = Convert.ToString(lista.SelectedItem)
                                              If Not Series.Separar(txt.Text).Contains(s, StringComparer.OrdinalIgnoreCase) Then
                                                  txt.AppendText(If(txt.Text = "" OrElse txt.Text.EndsWith(Environment.NewLine), "", Environment.NewLine) & s & Environment.NewLine)
                                              End If
                                          End Sub
            Dim cuenta As Label = Etiqueta("", True, 9.5F)
            cuenta.Dock = DockStyle.Bottom : cuenta.Height = 26
            Dim aceptar As Button = Boton("Aceptar", EstiloBoton.Primario, 0, 120)
            Dim cancelar As Button = Boton("Cancelar", EstiloBoton.Secundario, 0, 110)
            cancelar.DialogResult = DialogResult.Cancel
            aceptar.Margin = New Padding(0) : cancelar.Margin = New Padding(0, 0, 8, 0)
            Dim botones As New FlowLayoutPanel() With {.Dock = DockStyle.Bottom, .Height = 50, .Padding = New Padding(0, 12, 0, 0), .FlowDirection = FlowDirection.RightToLeft}
            botones.Controls.Add(aceptar) : botones.Controls.Add(cancelar)
            f.CancelButton = cancelar
            Dim contar As Action = Sub()
                                       Dim n As Integer = Series.Separar(txt.Text).Count
                                       cuenta.Text = n & " de " & cantidad
                                       aceptar.Enabled = (n = cantidad)
                                   End Sub
            AddHandler txt.TextChanged, Sub() contar()
            contar()
            Dim resultado As List(Of String) = Nothing
            AddHandler aceptar.Click, Sub()
                                          resultado = Series.Separar(txt.Text)
                                          f.DialogResult = DialogResult.OK
                                      End Sub
            f.Controls.Add(txt)
            f.Controls.Add(lista)
            f.Controls.Add(cuenta)
            f.Controls.Add(botones)
            f.Controls.Add(ayuda)
            f.AutoScaleDimensions = New SizeF(96.0F, 96.0F)
            f.AutoScaleMode = AutoScaleMode.Dpi
            f.ResumeLayout(False)
            Tema.Aplicar(f)
            AddHandler f.Shown, Sub() txt.Focus()
            If Ui.MostrarModal(f, propietario) <> DialogResult.OK Then Return Nothing
            Return resultado
        End Using
    End Function

    Public Function PedirTexto(propietario As IWin32Window, titulo As String, mensaje As String, largoMaximo As Integer) As String
        Dim t As String = PedirCampo(propietario, titulo, mensaje, largoMaximo, False)
        Return If(t Is Nothing, Nothing, t.Trim())
    End Function

    Private Function PedirCampo(propietario As IWin32Window, titulo As String, mensaje As String, largoMaximo As Integer, oculto As Boolean) As String
        Using f As New Form()
            f.SuspendLayout()
            f.Text = titulo
            f.FormBorderStyle = FormBorderStyle.FixedDialog
            f.MaximizeBox = False : f.MinimizeBox = False : f.ShowIcon = False : f.ShowInTaskbar = False
            f.StartPosition = FormStartPosition.CenterParent
            f.BackColor = Color.White
            f.Font = New Font("Segoe UI", 10.0F)
            f.ClientSize = New Size(400, 190)
            f.Padding = New Padding(20, 16, 20, 16)
            Dim lbl As Label = Etiqueta(mensaje, False, 10.0F)
            lbl.Dock = DockStyle.Top : lbl.Height = 70 : lbl.TabStop = False
            Dim txt As New TextBox() With {.Dock = DockStyle.Top, .UseSystemPasswordChar = oculto, .MaxLength = largoMaximo, .AccessibleName = titulo}
            Dim ok As Button = Boton("Aceptar", EstiloBoton.Primario, 0, 110)
            ok.DialogResult = System.Windows.Forms.DialogResult.OK
            Dim cancelar As Button = Boton("Cancelar", EstiloBoton.Secundario, 0, 110)
            cancelar.DialogResult = System.Windows.Forms.DialogResult.Cancel
            Dim botones As New FlowLayoutPanel()
            botones.Dock = DockStyle.Bottom : botones.Height = 38
            botones.FlowDirection = FlowDirection.RightToLeft
            botones.Controls.Add(ok) : botones.Controls.Add(cancelar)
            f.AcceptButton = ok : f.CancelButton = cancelar
            f.Controls.Add(botones)
            f.Controls.Add(txt)
            f.Controls.Add(lbl)
            f.AutoScaleDimensions = New SizeF(96.0F, 96.0F)
            f.AutoScaleMode = AutoScaleMode.Dpi
            f.ResumeLayout(False)
            Tema.Aplicar(f)
            AddHandler f.Shown, Sub(s As Object, e As EventArgs) txt.Focus()
            If Ui.MostrarModal(f, propietario) <> System.Windows.Forms.DialogResult.OK Then Return Nothing
            Return txt.Text
        End Using
    End Function

    ''' <summary>Resultado del conteo de efectivo al cerrar la caja.</summary>
    Public Class ConteoEfectivo
        Public Contado As Decimal
        Public Conteo As String = ""
        Public Fondo As Decimal
        Public Nota As String = ""
    End Class

    ''' <summary>
    ''' Pide contar el efectivo billete por billete (o escribir el total), cuánto se deja de fondo
    ''' para el turno siguiente y una nota. Devuelve Nothing si se cancela.
    ''' </summary>
    Public Function ContarEfectivo(propietario As IWin32Window, mensaje As String, fondoSugerido As Decimal) As ConteoEfectivo
        Using f As New Form()
            f.SuspendLayout()
            f.Text = "Cerrar caja"
            f.FormBorderStyle = FormBorderStyle.FixedDialog
            f.MaximizeBox = False : f.MinimizeBox = False : f.ShowIcon = False : f.ShowInTaskbar = False
            f.StartPosition = FormStartPosition.CenterParent
            f.BackColor = Color.White
            f.Font = New Font("Segoe UI", 10.0F)
            f.ClientSize = New Size(460, 640)
            f.Padding = New Padding(20, 14, 20, 14)

            Dim lbl As Label = Etiqueta(mensaje, False, 10.0F)
            lbl.Dock = DockStyle.Top : lbl.Height = 60 : lbl.TabStop = False
            Dim tabla As New TableLayoutPanel() With {.Dock = DockStyle.Top, .ColumnCount = 3, .AutoSize = True}
            tabla.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 120))
            tabla.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 110))
            tabla.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
            Dim cantidades As New Dictionary(Of Decimal, NumericUpDown)()
            Dim subtotales As New Dictionary(Of Decimal, Label)()
            Dim fila As Integer = 0
            For Each den As Decimal In Caja.Denominaciones
                Dim l As Label = Etiqueta(ImpresorTicket.Dinero(den), False, 10.0F)
                l.TextAlign = ContentAlignment.MiddleLeft : l.Dock = DockStyle.Fill : l.TabStop = False
                Dim n As New NumericUpDown() With {.Minimum = 0, .Maximum = 100000, .Width = 100, .TextAlign = HorizontalAlignment.Right,
                                                   .AccessibleName = "Cantidad de " & ImpresorTicket.Dinero(den)}
                Dim s As Label = Etiqueta("", True, 10.0F)
                s.TextAlign = ContentAlignment.MiddleRight : s.Dock = DockStyle.Fill : s.TabStop = False
                tabla.RowStyles.Add(New RowStyle(SizeType.Absolute, 30))
                tabla.Controls.Add(l, 0, fila) : tabla.Controls.Add(n, 1, fila) : tabla.Controls.Add(s, 2, fila)
                cantidades(den) = n : subtotales(den) = s
                fila += 1
            Next
            Dim lblTotal As Label = Etiqueta("", False, 12.0F)
            lblTotal.Font = New Font("Segoe UI Semibold", 12.0F)
            lblTotal.Dock = DockStyle.Top : lblTotal.Height = 34 : lblTotal.TextAlign = ContentAlignment.MiddleRight : lblTotal.TabStop = False
            Dim lblFondo As Label = Etiqueta("Dejar de fondo para el turno siguiente (el resto se retira)", True, 9.0F)
            lblFondo.Dock = DockStyle.Top : lblFondo.Height = 24 : lblFondo.TabStop = False
            Dim fondo As New NumericUpDown() With {.Dock = DockStyle.Top, .Minimum = 0, .Maximum = 99999999D, .DecimalPlaces = 2,
                                                   .Value = Math.Min(Math.Max(fondoSugerido, 0D), 99999999D), .AccessibleName = "Fondo que queda"}
            Dim lblNota As Label = Etiqueta("Nota del cierre (opcional)", True, 9.0F)
            lblNota.Dock = DockStyle.Top : lblNota.Height = 24 : lblNota.TabStop = False
            Dim nota As New TextBox() With {.Dock = DockStyle.Top, .MaxLength = 250, .AccessibleName = "Nota del cierre"}
            Dim lblError As Label = Etiqueta("", False, 9.0F)
            lblError.ForeColor = Tema.Peligro : lblError.Dock = DockStyle.Top : lblError.Height = 26 : lblError.TabStop = False

            Dim total As Decimal = 0D
            Dim texto As String = ""
            Dim recalcular As Action = Sub()
                                           Dim d As New Dictionary(Of Decimal, Integer)()
                                           For Each par In cantidades
                                               d(par.Key) = CInt(par.Value.Value)
                                               subtotales(par.Key).Text = If(par.Value.Value = 0, "", ImpresorTicket.Dinero(par.Key * par.Value.Value))
                                           Next
                                           total = Caja.SumarConteo(d, texto)
                                           lblTotal.Text = "Total contado: " & ImpresorTicket.Dinero(total)
                                       End Sub
            For Each n As NumericUpDown In cantidades.Values
                AddHandler n.ValueChanged, Sub(s As Object, e As EventArgs) recalcular()
                AddHandler n.Enter, Sub(s As Object, e As EventArgs) DirectCast(s, NumericUpDown).Select(0, 20)
            Next
            recalcular()

            Dim ok As Button = Boton("Cerrar caja", EstiloBoton.Primario, 0, 130)
            Dim cancelar As Button = Boton("Cancelar", EstiloBoton.Secundario, 0, 110)
            cancelar.DialogResult = System.Windows.Forms.DialogResult.Cancel
            Dim botones As New FlowLayoutPanel()
            botones.Dock = DockStyle.Bottom : botones.Height = 40
            botones.FlowDirection = FlowDirection.RightToLeft
            botones.Controls.Add(ok) : botones.Controls.Add(cancelar)
            f.AcceptButton = ok : f.CancelButton = cancelar
            AddHandler ok.Click, Sub(s As Object, e As EventArgs)
                                     If fondo.Value > total Then
                                         lblError.Text = "No puede dejar de fondo más de lo que contó."
                                         Return
                                     End If
                                     f.DialogResult = System.Windows.Forms.DialogResult.OK
                                 End Sub

            f.Controls.Add(botones)
            f.Controls.Add(lblError)
            f.Controls.Add(nota)
            f.Controls.Add(lblNota)
            f.Controls.Add(fondo)
            f.Controls.Add(lblFondo)
            f.Controls.Add(lblTotal)
            f.Controls.Add(tabla)
            f.Controls.Add(lbl)
            f.AutoScaleDimensions = New SizeF(96.0F, 96.0F)
            f.AutoScaleMode = AutoScaleMode.Dpi
            f.ResumeLayout(False)
            Tema.Aplicar(f)
            AddHandler f.Shown, Sub(s As Object, e As EventArgs) cantidades(Caja.Denominaciones(0)).Focus()
            If Ui.MostrarModal(f, propietario) <> System.Windows.Forms.DialogResult.OK Then Return Nothing
            Return New ConteoEfectivo() With {.Contado = total, .Conteo = texto, .Fondo = fondo.Value, .Nota = nota.Text.Trim()}
        End Using
    End Function

    ''' <summary>
    ''' Pago con varias formas: cuánto con tarjeta y con transferencia (con su referencia) y cuánto
    ''' efectivo entrega el cliente. Muestra lo que falta o el cambio. Devuelve las partes del pago,
    ''' o Nothing si se canceló.
    ''' </summary>
    Public Function PedirPagos(propietario As IWin32Window, total As Decimal) As List(Of PagoVenta)
        Using f As New Form()
            f.SuspendLayout()
            f.Text = "Pago mixto"
            f.FormBorderStyle = FormBorderStyle.FixedDialog
            f.MaximizeBox = False : f.MinimizeBox = False : f.ShowIcon = False : f.ShowInTaskbar = False
            f.StartPosition = FormStartPosition.CenterParent
            f.BackColor = Color.White
            f.Font = New Font("Segoe UI", 10.0F)
            f.ClientSize = New Size(480, 330)
            f.Padding = New Padding(20, 14, 20, 14)

            Dim lbl As Label = Etiqueta("Total a cobrar: " & ImpresorTicket.Dinero(total) & ". Escriba cuánto paga con cada forma.", False, 10.0F)
            lbl.Dock = DockStyle.Top : lbl.Height = 48 : lbl.TabStop = False
            Dim tabla As New TableLayoutPanel() With {.Dock = DockStyle.Top, .ColumnCount = 3, .AutoSize = True}
            tabla.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 130))
            tabla.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 130))
            tabla.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
            Dim montos As New Dictionary(Of String, NumericUpDown)()
            Dim referencias As New Dictionary(Of String, TextBox)()
            Dim fila As Integer = 0
            For Each m As String In Ventas.MetodosPago
                Dim l As Label = Etiqueta(If(m = "Efectivo", "Efectivo recibido", m), False, 10.0F)
                l.TextAlign = ContentAlignment.MiddleLeft : l.Dock = DockStyle.Fill : l.TabStop = False
                Dim n As New NumericUpDown() With {.Minimum = 0, .Maximum = 99999999D, .DecimalPlaces = 2, .Width = 120,
                                                   .TextAlign = HorizontalAlignment.Right, .ThousandsSeparator = True, .AccessibleName = m}
                tabla.RowStyles.Add(New RowStyle(SizeType.Absolute, 34))
                tabla.Controls.Add(l, 0, fila) : tabla.Controls.Add(n, 1, fila)
                montos(m) = n
                If m <> "Efectivo" Then
                    Dim r As New TextBox() With {.MaxLength = 60, .Dock = DockStyle.Fill, .AccessibleName = "Referencia de " & m}
                    tabla.Controls.Add(r, 2, fila)
                    referencias(m) = r
                Else
                    Dim r As Label = Etiqueta("Referencia (voucher o número)", True, 9.0F)
                    r.TextAlign = ContentAlignment.BottomLeft : r.Dock = DockStyle.Fill : r.TabStop = False
                    tabla.Controls.Add(r, 2, fila)
                End If
                AddHandler n.Enter, Sub(s As Object, e As EventArgs) DirectCast(s, NumericUpDown).Select(0, 20)
                fila += 1
            Next
            Dim lblResultado As Label = Etiqueta("", False, 12.0F)
            lblResultado.Font = New Font("Segoe UI Semibold", 12.0F)
            lblResultado.Dock = DockStyle.Top : lblResultado.Height = 40 : lblResultado.TextAlign = ContentAlignment.MiddleRight : lblResultado.TabStop = False

            Dim ok As Button = Boton("Cobrar", EstiloBoton.Primario, 0, 120)
            Dim cancelar As Button = Boton("Cancelar", EstiloBoton.Secundario, 0, 110)
            cancelar.DialogResult = System.Windows.Forms.DialogResult.Cancel
            Dim botones As New FlowLayoutPanel() With {.Dock = DockStyle.Bottom, .Height = 40, .FlowDirection = FlowDirection.RightToLeft}
            botones.Controls.Add(ok) : botones.Controls.Add(cancelar)
            f.AcceptButton = ok : f.CancelButton = cancelar

            Dim armar As Func(Of List(Of PagoVenta)) =
                Function()
                    Dim l As New List(Of PagoVenta)()
                    For Each m As String In Ventas.MetodosPago
                        If montos(m).Value > 0D Then l.Add(New PagoVenta(m, montos(m).Value, If(referencias.ContainsKey(m), referencias(m).Text.Trim(), "")))
                    Next
                    Return l
                End Function
            ' Se revisa con las mismas reglas que el servidor: lo que no es efectivo no pasa del
            ' total y el efectivo cubre el resto.
            Dim revisar As Func(Of Boolean) =
                Function()
                    Dim t As New DatosTicket() With {.Total = total, .Pagos = armar()}
                    If t.Pagos.Count = 0 Then
                        lblResultado.ForeColor = Tema.Peligro
                        lblResultado.Text = "Falta: " & ImpresorTicket.Dinero(total)
                        Return False
                    End If
                    Try
                        Ventas.AplicarPagos(t)
                        lblResultado.ForeColor = Tema.Texto
                        lblResultado.Text = If(t.Cambio > 0D, "Cambio: " & ImpresorTicket.Dinero(t.Cambio), "Cubre el total")
                        Return True
                    Catch ex As InvalidOperationException
                        lblResultado.ForeColor = Tema.Peligro
                        Dim cubierto As Decimal = t.Pagos.Sum(Function(p) p.Monto)
                        lblResultado.Text = If(cubierto < total, "Falta: " & ImpresorTicket.Dinero(total - cubierto), ex.Message)
                        Return False
                    End Try
                End Function
            For Each n As NumericUpDown In montos.Values
                AddHandler n.ValueChanged, Sub(s As Object, e As EventArgs) revisar()
            Next
            revisar()
            AddHandler ok.Click, Sub(s As Object, e As EventArgs)
                                     If revisar() Then f.DialogResult = System.Windows.Forms.DialogResult.OK
                                 End Sub

            f.Controls.Add(botones)
            f.Controls.Add(lblResultado)
            f.Controls.Add(tabla)
            f.Controls.Add(lbl)
            f.AutoScaleDimensions = New SizeF(96.0F, 96.0F)
            f.AutoScaleMode = AutoScaleMode.Dpi
            f.ResumeLayout(False)
            Tema.Aplicar(f)
            AddHandler f.Shown, Sub(s As Object, e As EventArgs) montos("Tarjeta").Focus()
            If Ui.MostrarModal(f, propietario) <> System.Windows.Forms.DialogResult.OK Then Return Nothing
            Return armar()
        End Using
    End Function

    ''' <summary>
    ''' Tabla para elegir qué puede hacer cada rol (el administrador puede todo y no aparece).
    ''' Guarda al presionar Guardar. Devuelve True si se guardó.
    ''' </summary>
    Public Function EditarPermisos(propietario As IWin32Window) As Boolean
        Dim listaRoles As String() = Roles.Todos.Where(Function(r) r <> Roles.Administrador).ToArray()
        Dim actuales As New Dictionary(Of String, HashSet(Of String))()
        For Each r As String In listaRoles
            actuales(r) = New HashSet(Of String)(Seguridad.PermisosDeRol(r))
        Next
        Using f As New Form()
            f.SuspendLayout()
            f.Text = "Permisos por rol"
            f.FormBorderStyle = FormBorderStyle.Sizable
            f.MaximizeBox = False : f.MinimizeBox = False : f.ShowIcon = False : f.ShowInTaskbar = False
            f.StartPosition = FormStartPosition.CenterParent
            f.BackColor = Color.White
            f.Font = New Font("Segoe UI", 10.0F)
            f.ClientSize = New Size(720, 520)
            f.MinimumSize = New Size(560, 400)
            f.Padding = New Padding(16, 12, 16, 12)
            Dim lbl As Label = Etiqueta("Marque lo que puede hacer cada rol. El administrador siempre puede todo. " &
                                        "Lo que un rol no puede hacer solo, lo autoriza un supervisor o un administrador con su PIN.", False, 10.0F)
            lbl.Dock = DockStyle.Top : lbl.Height = 52 : lbl.TabStop = False
            Dim g As New DataGridView()
            g.Dock = DockStyle.Fill
            g.AllowUserToAddRows = False : g.AllowUserToDeleteRows = False : g.AllowUserToResizeRows = False
            g.RowHeadersVisible = False
            g.BackgroundColor = Color.White
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            g.AccessibleName = "Permisos por rol"
            Dim colPermiso As New DataGridViewTextBoxColumn() With {.HeaderText = "Permiso", .ReadOnly = True, .FillWeight = 220}
            g.Columns.Add(colPermiso)
            For Each r As String In listaRoles
                g.Columns.Add(New DataGridViewCheckBoxColumn() With {.HeaderText = Roles.Mostrar(r), .Name = r, .FillWeight = 90})
            Next
            For Each p As KeyValuePair(Of String, String) In Permiso.Todos
                Dim valores As New List(Of Object) From {p.Value}
                For Each r As String In listaRoles
                    valores.Add(actuales(r).Contains(p.Key))
                Next
                Dim i As Integer = g.Rows.Add(valores.ToArray())
                g.Rows(i).Tag = p.Key
            Next

            Dim ok As Button = Boton("Guardar", EstiloBoton.Primario, 0, 110)
            Dim cancelar As Button = Boton("Cancelar", EstiloBoton.Secundario, 0, 110)
            cancelar.DialogResult = System.Windows.Forms.DialogResult.Cancel
            Dim botones As New FlowLayoutPanel()
            botones.Dock = DockStyle.Bottom : botones.Height = 44
            botones.FlowDirection = FlowDirection.RightToLeft
            botones.Padding = New Padding(0, 6, 0, 0)
            botones.Controls.Add(ok) : botones.Controls.Add(cancelar)
            f.CancelButton = cancelar
            AddHandler ok.Click, Sub(s As Object, e As EventArgs)
                                     g.EndEdit()
                                     Try
                                         For Each r As String In listaRoles
                                             Dim lista As New List(Of String)()
                                             For Each fila As DataGridViewRow In g.Rows
                                                 If Convert.ToBoolean(If(fila.Cells(r).Value, False)) Then lista.Add(Convert.ToString(fila.Tag))
                                             Next
                                             If Not actuales(r).SetEquals(lista) Then Seguridad.GuardarPermisos(r, lista)
                                         Next
                                         f.DialogResult = System.Windows.Forms.DialogResult.OK
                                     Catch ex As Exception
                                         Util.Advertir(BD.MensajeError(ex), "Permisos")
                                     End Try
                                 End Sub
            f.Controls.Add(g)
            f.Controls.Add(botones)
            f.Controls.Add(lbl)
            f.AutoScaleDimensions = New SizeF(96.0F, 96.0F)
            f.AutoScaleMode = AutoScaleMode.Dpi
            f.ResumeLayout(False)
            Tema.Aplicar(f)
            Return Ui.MostrarModal(f, propietario) = System.Windows.Forms.DialogResult.OK
        End Using
    End Function

    ' ------------------------------------------------------------------ ventanas modales y mensajes

    ' Todas las ventanas modales y los mensajes del programa pasan por aquí, en lugar de llamar
    ' directo a ShowDialog o a MessageBox.Show. En el programa se comportan igual; las pruebas
    ' ponen un interceptor para revisar cada ventana fuera de la pantalla sin bloquear nada.

    ''' <summary>
    ''' Si no es Nothing, recibe cada ventana modal (un Form o un CommonDialog) en lugar de mostrarla,
    ''' y su resultado es el que devuelve MostrarModal. Solo lo usan las pruebas.
    ''' </summary>
    Public Property InterceptorModal As Func(Of Object, DialogResult)

    ''' <summary>
    ''' Si no es Nothing, recibe cada mensaje (texto, título, botones) en lugar de mostrarlo,
    ''' y su resultado es el que devuelve Mensaje. Solo lo usan las pruebas.
    ''' </summary>
    Public Property InterceptorMensaje As Func(Of String, String, MessageBoxButtons, DialogResult)

    Public Function MostrarModal(f As Form, Optional propietario As IWin32Window = Nothing) As DialogResult
        If InterceptorModal IsNot Nothing Then Return InterceptorModal(f)
        Return If(propietario Is Nothing, f.ShowDialog(), f.ShowDialog(propietario))
    End Function

    Public Function MostrarModal(d As CommonDialog, Optional propietario As IWin32Window = Nothing) As DialogResult
        If InterceptorModal IsNot Nothing Then Return InterceptorModal(d)
        Return If(propietario Is Nothing, d.ShowDialog(), d.ShowDialog(propietario))
    End Function

    Public Function Mensaje(texto As String) As DialogResult
        Return MensajeEn(Nothing, texto, "", MessageBoxButtons.OK, MessageBoxIcon.None, MessageBoxDefaultButton.Button1)
    End Function

    Public Function Mensaje(texto As String, titulo As String, Optional botones As MessageBoxButtons = MessageBoxButtons.OK,
                            Optional icono As MessageBoxIcon = MessageBoxIcon.None,
                            Optional predeterminado As MessageBoxDefaultButton = MessageBoxDefaultButton.Button1) As DialogResult
        Return MensajeEn(Nothing, texto, titulo, botones, icono, predeterminado)
    End Function

    Public Function Mensaje(propietario As IWin32Window, texto As String, Optional titulo As String = "",
                            Optional botones As MessageBoxButtons = MessageBoxButtons.OK,
                            Optional icono As MessageBoxIcon = MessageBoxIcon.None,
                            Optional predeterminado As MessageBoxDefaultButton = MessageBoxDefaultButton.Button1) As DialogResult
        Return MensajeEn(propietario, texto, titulo, botones, icono, predeterminado)
    End Function

    Private Function MensajeEn(propietario As IWin32Window, texto As String, titulo As String, botones As MessageBoxButtons,
                               icono As MessageBoxIcon, predeterminado As MessageBoxDefaultButton) As DialogResult
        If InterceptorMensaje IsNot Nothing Then Return InterceptorMensaje(texto, titulo, botones)
        If propietario Is Nothing Then Return MessageBox.Show(texto, titulo, botones, icono, predeterminado)
        Return MessageBox.Show(propietario, texto, titulo, botones, icono, predeterminado)
    End Function

End Module
