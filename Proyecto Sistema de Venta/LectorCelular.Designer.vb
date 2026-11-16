<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class LectorCelular
    Inherits System.Windows.Forms.Form

    'Form reemplaza a Dispose para limpiar la lista de componentes.
    <System.Diagnostics.DebuggerNonUserCode()> _
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing AndAlso components IsNot Nothing Then
                components.Dispose()
            End If
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    'Requerido por el Diseñador de Windows Forms
    Private components As System.ComponentModel.IContainer

    'NOTA: el Diseñador de Windows Forms necesita el siguiente procedimiento
    'Se puede modificar usando el Diseñador de Windows Forms.  
    'No lo modifique con el editor de código.
    <System.Diagnostics.DebuggerStepThrough()> _
    Private Sub InitializeComponent()
        Me.label8 = New System.Windows.Forms.Label()
        Me.PanelIzq = New System.Windows.Forms.Panel()
        Me.lblEstado = New System.Windows.Forms.Label()
        Me.btnIniciar = New System.Windows.Forms.Button()
        Me.btnDetener = New System.Windows.Forms.Button()
        Me.lblIp = New System.Windows.Forms.Label()
        Me.cmbIp = New System.Windows.Forms.ComboBox()
        Me.lblQr = New System.Windows.Forms.Label()
        Me.picQr = New System.Windows.Forms.PictureBox()
        Me.txtUrl = New System.Windows.Forms.TextBox()
        Me.btnCopiar = New System.Windows.Forms.Button()
        Me.PanelDer = New System.Windows.Forms.Panel()
        Me.lblPasosTitulo = New System.Windows.Forms.Label()
        Me.lblPasos = New System.Windows.Forms.Label()
        Me.lblRegistro = New System.Windows.Forms.Label()
        Me.lstSucesos = New System.Windows.Forms.ListBox()
        Me.PanelIzq.SuspendLayout()
        Me.PanelDer.SuspendLayout()
        CType(Me.picQr, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'label8
        '
        Me.label8.Font = New System.Drawing.Font("Segoe UI Semibold", 16!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.label8.ForeColor = System.Drawing.Color.FromArgb(CType(CType(17, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(39, Byte), Integer))
        Me.label8.Location = New System.Drawing.Point(24, 16)
        Me.label8.Name = "label8"
        Me.label8.Size = New System.Drawing.Size(400, 34)
        Me.label8.TabIndex = 0
        Me.label8.Text = "Lector con celular"
        '
        'PanelIzq
        '
        Me.PanelIzq.Controls.Add(Me.lblEstado)
        Me.PanelIzq.Controls.Add(Me.btnIniciar)
        Me.PanelIzq.Controls.Add(Me.btnDetener)
        Me.PanelIzq.Controls.Add(Me.lblIp)
        Me.PanelIzq.Controls.Add(Me.cmbIp)
        Me.PanelIzq.Controls.Add(Me.lblQr)
        Me.PanelIzq.Controls.Add(Me.picQr)
        Me.PanelIzq.Controls.Add(Me.txtUrl)
        Me.PanelIzq.Controls.Add(Me.btnCopiar)
        Me.PanelIzq.BackColor = System.Drawing.Color.White
        Me.PanelIzq.Tag = "tarjeta"
        Me.PanelIzq.Location = New System.Drawing.Point(24, 60)
        Me.PanelIzq.Name = "PanelIzq"
        Me.PanelIzq.Size = New System.Drawing.Size(400, 544)
        Me.PanelIzq.TabIndex = 1
        '
        'lblEstado
        '
        Me.lblEstado.Font = New System.Drawing.Font("Segoe UI Semibold", 10.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblEstado.ForeColor = System.Drawing.Color.FromArgb(CType(CType(17, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(39, Byte), Integer))
        Me.lblEstado.Location = New System.Drawing.Point(20, 16)
        Me.lblEstado.Name = "lblEstado"
        Me.lblEstado.Size = New System.Drawing.Size(360, 24)
        Me.lblEstado.TabIndex = 2
        Me.lblEstado.Text = "Apagado"
        '
        'btnIniciar
        '
        Me.btnIniciar.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnIniciar.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnIniciar.UseVisualStyleBackColor = False
        Me.btnIniciar.BackColor = System.Drawing.Color.FromArgb(CType(CType(22, Byte), Integer), CType(CType(163, Byte), Integer), CType(CType(74, Byte), Integer))
        Me.btnIniciar.ForeColor = System.Drawing.Color.White
        Me.btnIniciar.FlatAppearance.BorderSize = 0
        Me.btnIniciar.Location = New System.Drawing.Point(20, 50)
        Me.btnIniciar.Name = "btnIniciar"
        Me.btnIniciar.Size = New System.Drawing.Size(176, 40)
        Me.btnIniciar.TabIndex = 3
        Me.btnIniciar.Text = "Encender lector"
        '
        'btnDetener
        '
        Me.btnDetener.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnDetener.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnDetener.UseVisualStyleBackColor = False
        Me.btnDetener.BackColor = System.Drawing.Color.White
        Me.btnDetener.ForeColor = System.Drawing.Color.FromArgb(CType(CType(31, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(55, Byte), Integer))
        Me.btnDetener.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.btnDetener.Location = New System.Drawing.Point(204, 50)
        Me.btnDetener.Name = "btnDetener"
        Me.btnDetener.Size = New System.Drawing.Size(176, 40)
        Me.btnDetener.TabIndex = 4
        Me.btnDetener.Text = "Apagar"
        '
        'lblIp
        '
        Me.lblIp.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.lblIp.Location = New System.Drawing.Point(20, 104)
        Me.lblIp.Name = "lblIp"
        Me.lblIp.Size = New System.Drawing.Size(360, 18)
        Me.lblIp.TabIndex = 5
        Me.lblIp.Text = "Red de esta computadora"
        '
        'cmbIp
        '
        Me.cmbIp.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.cmbIp.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cmbIp.FormattingEnabled = True
        Me.cmbIp.Location = New System.Drawing.Point(20, 124)
        Me.cmbIp.Name = "cmbIp"
        Me.cmbIp.Size = New System.Drawing.Size(360, 25)
        Me.cmbIp.TabIndex = 6
        '
        'lblQr
        '
        Me.lblQr.ForeColor = System.Drawing.Color.FromArgb(CType(CType(107, Byte), Integer), CType(CType(114, Byte), Integer), CType(CType(128, Byte), Integer))
        Me.lblQr.TextAlign = System.Drawing.ContentAlignment.MiddleCenter
        Me.lblQr.BackColor = System.Drawing.Color.FromArgb(CType(CType(249, Byte), Integer), CType(CType(250, Byte), Integer), CType(CType(251, Byte), Integer))
        Me.lblQr.Location = New System.Drawing.Point(60, 164)
        Me.lblQr.Name = "lblQr"
        Me.lblQr.Size = New System.Drawing.Size(280, 280)
        Me.lblQr.TabIndex = 7
        Me.lblQr.Text = "El código QR aparece aquí" & Global.Microsoft.VisualBasic.ChrW(13) & Global.Microsoft.VisualBasic.ChrW(10) & "al encender el lector."
        '
        'picQr
        '
        Me.picQr.BackColor = System.Drawing.Color.White
        Me.picQr.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom
        Me.picQr.TabStop = False
        Me.picQr.Location = New System.Drawing.Point(60, 164)
        Me.picQr.Name = "picQr"
        Me.picQr.Size = New System.Drawing.Size(280, 280)
        Me.picQr.TabIndex = 8
        '
        'txtUrl
        '
        Me.txtUrl.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtUrl.ReadOnly = True
        Me.txtUrl.BackColor = System.Drawing.Color.FromArgb(CType(CType(249, Byte), Integer), CType(CType(250, Byte), Integer), CType(CType(251, Byte), Integer))
        Me.txtUrl.TabStop = False
        Me.txtUrl.Location = New System.Drawing.Point(20, 458)
        Me.txtUrl.Name = "txtUrl"
        Me.txtUrl.Size = New System.Drawing.Size(360, 25)
        Me.txtUrl.TabIndex = 9
        '
        'btnCopiar
        '
        Me.btnCopiar.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnCopiar.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnCopiar.UseVisualStyleBackColor = False
        Me.btnCopiar.BackColor = System.Drawing.Color.White
        Me.btnCopiar.ForeColor = System.Drawing.Color.FromArgb(CType(CType(31, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(55, Byte), Integer))
        Me.btnCopiar.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.btnCopiar.Location = New System.Drawing.Point(20, 492)
        Me.btnCopiar.Name = "btnCopiar"
        Me.btnCopiar.Size = New System.Drawing.Size(360, 34)
        Me.btnCopiar.TabIndex = 10
        Me.btnCopiar.Text = "Copiar dirección"
        '
        'PanelDer
        '
        Me.PanelDer.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.PanelDer.Controls.Add(Me.lblPasosTitulo)
        Me.PanelDer.Controls.Add(Me.lblPasos)
        Me.PanelDer.Controls.Add(Me.lblRegistro)
        Me.PanelDer.Controls.Add(Me.lstSucesos)
        Me.PanelDer.BackColor = System.Drawing.Color.White
        Me.PanelDer.Tag = "tarjeta"
        Me.PanelDer.Location = New System.Drawing.Point(440, 60)
        Me.PanelDer.Name = "PanelDer"
        Me.PanelDer.Size = New System.Drawing.Size(656, 574)
        Me.PanelDer.TabIndex = 11
        '
        'lblPasosTitulo
        '
        Me.lblPasosTitulo.Font = New System.Drawing.Font("Segoe UI Semibold", 10.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblPasosTitulo.ForeColor = System.Drawing.Color.FromArgb(CType(CType(17, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(39, Byte), Integer))
        Me.lblPasosTitulo.Location = New System.Drawing.Point(20, 16)
        Me.lblPasosTitulo.Name = "lblPasosTitulo"
        Me.lblPasosTitulo.Size = New System.Drawing.Size(600, 22)
        Me.lblPasosTitulo.TabIndex = 12
        Me.lblPasosTitulo.Text = "Cómo usar el celular como lector"
        '
        'lblPasos
        '
        Me.lblPasos.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.lblPasos.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.lblPasos.Location = New System.Drawing.Point(20, 46)
        Me.lblPasos.Name = "lblPasos"
        Me.lblPasos.Size = New System.Drawing.Size(616, 230)
        Me.lblPasos.TabIndex = 13
        Me.lblPasos.Text = "Pasos"
        '
        'lblRegistro
        '
        Me.lblRegistro.Font = New System.Drawing.Font("Segoe UI Semibold", 10.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblRegistro.ForeColor = System.Drawing.Color.FromArgb(CType(CType(17, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(39, Byte), Integer))
        Me.lblRegistro.Location = New System.Drawing.Point(20, 286)
        Me.lblRegistro.Name = "lblRegistro"
        Me.lblRegistro.Size = New System.Drawing.Size(300, 22)
        Me.lblRegistro.TabIndex = 14
        Me.lblRegistro.Text = "Lecturas recibidas"
        '
        'lstSucesos
        '
        Me.lstSucesos.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.lstSucesos.Font = New System.Drawing.Font("Segoe UI", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lstSucesos.BorderStyle = System.Windows.Forms.BorderStyle.None
        Me.lstSucesos.IntegralHeight = False
        Me.lstSucesos.FormattingEnabled = True
        Me.lstSucesos.Location = New System.Drawing.Point(20, 314)
        Me.lstSucesos.Name = "lstSucesos"
        Me.lstSucesos.Size = New System.Drawing.Size(616, 244)
        Me.lstSucesos.TabIndex = 15
        '
        'LectorCelular
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.BackColor = System.Drawing.Color.FromArgb(CType(CType(243, Byte), Integer), CType(CType(244, Byte), Integer), CType(CType(246, Byte), Integer))
        Me.ClientSize = New System.Drawing.Size(1120, 650)
        Me.Controls.Add(Me.label8)
        Me.Controls.Add(Me.PanelIzq)
        Me.Controls.Add(Me.PanelDer)
        Me.Font = New System.Drawing.Font("Segoe UI", 9!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.ForeColor = System.Drawing.Color.FromArgb(CType(CType(17, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(39, Byte), Integer))
        Me.Name = "LectorCelular"
        Me.Text = "Lector con celular"
        Me.PanelIzq.ResumeLayout(False)
        Me.PanelIzq.PerformLayout()
        Me.PanelDer.ResumeLayout(False)
        Me.PanelDer.PerformLayout()
        CType(Me.picQr, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub
    Friend WithEvents label8 As System.Windows.Forms.Label
    Friend WithEvents PanelIzq As System.Windows.Forms.Panel
    Friend WithEvents lblEstado As System.Windows.Forms.Label
    Friend WithEvents btnIniciar As System.Windows.Forms.Button
    Friend WithEvents btnDetener As System.Windows.Forms.Button
    Friend WithEvents lblIp As System.Windows.Forms.Label
    Friend WithEvents cmbIp As System.Windows.Forms.ComboBox
    Friend WithEvents lblQr As System.Windows.Forms.Label
    Friend WithEvents picQr As System.Windows.Forms.PictureBox
    Friend WithEvents txtUrl As System.Windows.Forms.TextBox
    Friend WithEvents btnCopiar As System.Windows.Forms.Button
    Friend WithEvents PanelDer As System.Windows.Forms.Panel
    Friend WithEvents lblPasosTitulo As System.Windows.Forms.Label
    Friend WithEvents lblPasos As System.Windows.Forms.Label
    Friend WithEvents lblRegistro As System.Windows.Forms.Label
    Friend WithEvents lstSucesos As System.Windows.Forms.ListBox
End Class
