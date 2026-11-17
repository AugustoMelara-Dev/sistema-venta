<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class Usuarios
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
        Me.PanelForm = New System.Windows.Forms.Panel()
        Me.Label7 = New System.Windows.Forms.Label()
        Me.txtcodigousuario = New System.Windows.Forms.TextBox()
        Me.label12 = New System.Windows.Forms.Label()
        Me.txtnombreusuario = New System.Windows.Forms.TextBox()
        Me.label5 = New System.Windows.Forms.Label()
        Me.txtclaveusuario = New System.Windows.Forms.TextBox()
        Me.lblTipo = New System.Windows.Forms.Label()
        Me.cmbtipousuario = New System.Windows.Forms.ComboBox()
        Me.btnGuardar = New System.Windows.Forms.Button()
        Me.btnnuevo = New System.Windows.Forms.Button()
        Me.lblAyuda = New System.Windows.Forms.Label()
        Me.PanelLista = New System.Windows.Forms.Panel()
        Me.btnEstado = New System.Windows.Forms.Button()
        Me.dgvUsuarios = New System.Windows.Forms.DataGridView()
        Me.PanelForm.SuspendLayout()
        Me.PanelLista.SuspendLayout()
        CType(Me.dgvUsuarios, System.ComponentModel.ISupportInitialize).BeginInit()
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
        Me.label8.Text = "Usuarios"
        '
        'PanelForm
        '
        Me.PanelForm.Controls.Add(Me.Label7)
        Me.PanelForm.Controls.Add(Me.txtcodigousuario)
        Me.PanelForm.Controls.Add(Me.label12)
        Me.PanelForm.Controls.Add(Me.txtnombreusuario)
        Me.PanelForm.Controls.Add(Me.label5)
        Me.PanelForm.Controls.Add(Me.txtclaveusuario)
        Me.PanelForm.Controls.Add(Me.lblTipo)
        Me.PanelForm.Controls.Add(Me.cmbtipousuario)
        Me.PanelForm.Controls.Add(Me.btnGuardar)
        Me.PanelForm.Controls.Add(Me.btnnuevo)
        Me.PanelForm.Controls.Add(Me.lblAyuda)
        Me.PanelForm.BackColor = System.Drawing.Color.White
        Me.PanelForm.Tag = "tarjeta"
        Me.PanelForm.Location = New System.Drawing.Point(24, 60)
        Me.PanelForm.Name = "PanelForm"
        Me.PanelForm.Size = New System.Drawing.Size(340, 350)
        Me.PanelForm.TabIndex = 1
        '
        'Label7
        '
        Me.Label7.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.Label7.Location = New System.Drawing.Point(16, 14)
        Me.Label7.Name = "Label7"
        Me.Label7.Size = New System.Drawing.Size(200, 18)
        Me.Label7.TabIndex = 2
        Me.Label7.Text = "Código"
        '
        'txtcodigousuario
        '
        Me.txtcodigousuario.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtcodigousuario.MaxLength = 20
        Me.txtcodigousuario.Location = New System.Drawing.Point(16, 34)
        Me.txtcodigousuario.Name = "txtcodigousuario"
        Me.txtcodigousuario.Size = New System.Drawing.Size(308, 25)
        Me.txtcodigousuario.TabIndex = 3
        '
        'label12
        '
        Me.label12.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.label12.Location = New System.Drawing.Point(16, 68)
        Me.label12.Name = "label12"
        Me.label12.Size = New System.Drawing.Size(200, 18)
        Me.label12.TabIndex = 4
        Me.label12.Text = "Nombre de usuario"
        '
        'txtnombreusuario
        '
        Me.txtnombreusuario.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtnombreusuario.MaxLength = 60
        Me.txtnombreusuario.Location = New System.Drawing.Point(16, 88)
        Me.txtnombreusuario.Name = "txtnombreusuario"
        Me.txtnombreusuario.Size = New System.Drawing.Size(308, 25)
        Me.txtnombreusuario.TabIndex = 5
        '
        'label5
        '
        Me.label5.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.label5.Location = New System.Drawing.Point(16, 122)
        Me.label5.Name = "label5"
        Me.label5.Size = New System.Drawing.Size(200, 18)
        Me.label5.TabIndex = 6
        Me.label5.Text = "Contraseña"
        '
        'txtclaveusuario
        '
        Me.txtclaveusuario.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtclaveusuario.MaxLength = 100
        Me.txtclaveusuario.UseSystemPasswordChar = True
        Me.txtclaveusuario.Location = New System.Drawing.Point(16, 142)
        Me.txtclaveusuario.Name = "txtclaveusuario"
        Me.txtclaveusuario.Size = New System.Drawing.Size(308, 25)
        Me.txtclaveusuario.TabIndex = 7
        '
        'lblTipo
        '
        Me.lblTipo.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.lblTipo.Location = New System.Drawing.Point(16, 176)
        Me.lblTipo.Name = "lblTipo"
        Me.lblTipo.Size = New System.Drawing.Size(200, 18)
        Me.lblTipo.TabIndex = 8
        Me.lblTipo.Text = "Rol"
        '
        'cmbtipousuario
        '
        Me.cmbtipousuario.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.cmbtipousuario.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cmbtipousuario.FormattingEnabled = True
        Me.cmbtipousuario.Items.AddRange(New Object() {"Administrador", "Empleado"})
        Me.cmbtipousuario.Location = New System.Drawing.Point(16, 196)
        Me.cmbtipousuario.Name = "cmbtipousuario"
        Me.cmbtipousuario.Size = New System.Drawing.Size(308, 25)
        Me.cmbtipousuario.TabIndex = 9
        '
        'btnGuardar
        '
        Me.btnGuardar.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnGuardar.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnGuardar.UseVisualStyleBackColor = False
        Me.btnGuardar.BackColor = System.Drawing.Color.FromArgb(CType(CType(37, Byte), Integer), CType(CType(99, Byte), Integer), CType(CType(235, Byte), Integer))
        Me.btnGuardar.ForeColor = System.Drawing.Color.White
        Me.btnGuardar.FlatAppearance.BorderSize = 0
        Me.btnGuardar.Location = New System.Drawing.Point(16, 242)
        Me.btnGuardar.Name = "btnGuardar"
        Me.btnGuardar.Size = New System.Drawing.Size(150, 36)
        Me.btnGuardar.TabIndex = 10
        Me.btnGuardar.Text = "Guardar"
        '
        'btnnuevo
        '
        Me.btnnuevo.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnnuevo.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnnuevo.UseVisualStyleBackColor = False
        Me.btnnuevo.BackColor = System.Drawing.Color.White
        Me.btnnuevo.ForeColor = System.Drawing.Color.FromArgb(CType(CType(31, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(55, Byte), Integer))
        Me.btnnuevo.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.btnnuevo.Location = New System.Drawing.Point(174, 242)
        Me.btnnuevo.Name = "btnnuevo"
        Me.btnnuevo.Size = New System.Drawing.Size(150, 36)
        Me.btnnuevo.TabIndex = 11
        Me.btnnuevo.Text = "Nuevo"
        '
        'lblAyuda
        '
        Me.lblAyuda.ForeColor = System.Drawing.Color.FromArgb(CType(CType(90, Byte), Integer), CType(CType(98, Byte), Integer), CType(CType(112, Byte), Integer))
        Me.lblAyuda.Location = New System.Drawing.Point(16, 290)
        Me.lblAyuda.Name = "lblAyuda"
        Me.lblAyuda.Size = New System.Drawing.Size(308, 48)
        Me.lblAyuda.TabIndex = 12
        Me.lblAyuda.Text = "Para cambiar una contraseña, elija el usuario en la lista, escriba la nueva y presione Guardar. La persona deberá cambiarla al entrar."
        '
        'PanelLista
        '
        Me.PanelLista.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.PanelLista.Controls.Add(Me.btnEstado)
        Me.PanelLista.Controls.Add(Me.dgvUsuarios)
        Me.PanelLista.BackColor = System.Drawing.Color.White
        Me.PanelLista.Tag = "tarjeta"
        Me.PanelLista.Location = New System.Drawing.Point(380, 60)
        Me.PanelLista.Name = "PanelLista"
        Me.PanelLista.Size = New System.Drawing.Size(716, 574)
        Me.PanelLista.TabIndex = 13
        '
        'btnEstado
        '
        Me.btnEstado.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnEstado.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnEstado.UseVisualStyleBackColor = False
        Me.btnEstado.BackColor = System.Drawing.Color.White
        Me.btnEstado.ForeColor = System.Drawing.Color.FromArgb(CType(CType(31, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(55, Byte), Integer))
        Me.btnEstado.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.btnEstado.Location = New System.Drawing.Point(12, 12)
        Me.btnEstado.Name = "btnEstado"
        Me.btnEstado.Size = New System.Drawing.Size(190, 32)
        Me.btnEstado.TabIndex = 14
        Me.btnEstado.Text = "Desactivar usuario"
        '
        'dgvUsuarios
        '
        Me.dgvUsuarios.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.dgvUsuarios.BackgroundColor = System.Drawing.Color.White
        Me.dgvUsuarios.BorderStyle = System.Windows.Forms.BorderStyle.None
        Me.dgvUsuarios.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize
        Me.dgvUsuarios.Location = New System.Drawing.Point(12, 56)
        Me.dgvUsuarios.Name = "dgvUsuarios"
        Me.dgvUsuarios.Size = New System.Drawing.Size(692, 506)
        Me.dgvUsuarios.TabIndex = 15
        '
        'Usuarios
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.BackColor = System.Drawing.Color.FromArgb(CType(CType(243, Byte), Integer), CType(CType(244, Byte), Integer), CType(CType(246, Byte), Integer))
        Me.ClientSize = New System.Drawing.Size(1120, 650)
        Me.Controls.Add(Me.label8)
        Me.Controls.Add(Me.PanelForm)
        Me.Controls.Add(Me.PanelLista)
        Me.Font = New System.Drawing.Font("Segoe UI", 9!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.ForeColor = System.Drawing.Color.FromArgb(CType(CType(17, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(39, Byte), Integer))
        Me.Name = "Usuarios"
        Me.Text = "Usuarios"
        Me.PanelForm.ResumeLayout(False)
        Me.PanelForm.PerformLayout()
        Me.PanelLista.ResumeLayout(False)
        Me.PanelLista.PerformLayout()
        CType(Me.dgvUsuarios, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub
    Friend WithEvents label8 As System.Windows.Forms.Label
    Friend WithEvents PanelForm As System.Windows.Forms.Panel
    Friend WithEvents Label7 As System.Windows.Forms.Label
    Friend WithEvents txtcodigousuario As System.Windows.Forms.TextBox
    Friend WithEvents label12 As System.Windows.Forms.Label
    Friend WithEvents txtnombreusuario As System.Windows.Forms.TextBox
    Friend WithEvents label5 As System.Windows.Forms.Label
    Friend WithEvents txtclaveusuario As System.Windows.Forms.TextBox
    Friend WithEvents lblTipo As System.Windows.Forms.Label
    Friend WithEvents cmbtipousuario As System.Windows.Forms.ComboBox
    Friend WithEvents btnGuardar As System.Windows.Forms.Button
    Friend WithEvents btnnuevo As System.Windows.Forms.Button
    Friend WithEvents lblAyuda As System.Windows.Forms.Label
    Friend WithEvents PanelLista As System.Windows.Forms.Panel
    Friend WithEvents btnEstado As System.Windows.Forms.Button
    Friend WithEvents dgvUsuarios As System.Windows.Forms.DataGridView
End Class
