''' <summary>
''' Piezas para armar pantallas por código con el mismo acabado que las del diseñador
''' (tarjetas blancas, botones planos redondeados, títulos). Los tamaños se escriben a 96 ppp
''' y WinForms los escala solo al terminar (AutoScaleMode.Font), igual que en el diseñador.
''' </summary>
Public Module Ui

    Public ReadOnly TextoBoton As Color = Color.FromArgb(31, 41, 55)
    Public ReadOnly BordeBoton As Color = Color.FromArgb(209, 213, 219)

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
        f.AutoScaleDimensions = New SizeF(7.0F, 15.0F)
        f.AutoScaleMode = AutoScaleMode.Font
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

    ''' <summary>
    ''' Pide un número con un pequeño diálogo. Devuelve Nothing si se cancela.
    ''' Si se pasa "concepto", también pide un texto (queda en conceptoEscrito).
    ''' </summary>
    Public Function PedirMonto(propietario As IWin32Window, titulo As String, mensaje As String, ByRef conceptoEscrito As String,
                               Optional pedirConcepto As Boolean = False, Optional valorInicial As String = "",
                               Optional etiquetaConcepto As String = "Concepto", Optional permitirNegativo As Boolean = False) As Decimal?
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
                If f.ShowDialog(propietario) <> System.Windows.Forms.DialogResult.OK Then Return Nothing
                Dim valor As Decimal
                If Util.LeerDecimal(txt.Text, valor) AndAlso (permitirNegativo OrElse valor >= 0) Then
                    conceptoEscrito = txtC.Text.Trim()
                    Return valor
                End If
                MessageBox.Show(f, "Escriba un número válido, por ejemplo 150.50", titulo, MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Loop
        End Using
    End Function

End Module
