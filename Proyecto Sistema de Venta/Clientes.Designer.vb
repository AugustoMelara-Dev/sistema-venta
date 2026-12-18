<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class Clientes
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
        Me.txtcodigo = New System.Windows.Forms.TextBox()
        Me.btnbuscar = New System.Windows.Forms.Button()
        Me.Label6 = New System.Windows.Forms.Label()
        Me.txtnombre = New System.Windows.Forms.TextBox()
        Me.Label9 = New System.Windows.Forms.Label()
        Me.txtdireccion = New System.Windows.Forms.TextBox()
        Me.label4 = New System.Windows.Forms.Label()
        Me.txtruc = New System.Windows.Forms.TextBox()
        Me.label12 = New System.Windows.Forms.Label()
        Me.txtdni = New System.Windows.Forms.TextBox()
        Me.label5 = New System.Windows.Forms.Label()
        Me.txtcelular = New System.Windows.Forms.TextBox()
        Me.Label1 = New System.Windows.Forms.Label()
        Me.txtmail = New System.Windows.Forms.TextBox()
        Me.Label2 = New System.Windows.Forms.Label()
        Me.fechar = New System.Windows.Forms.DateTimePicker()
        Me.Label3 = New System.Windows.Forms.Label()
        Me.fecha = New System.Windows.Forms.DateTimePicker()
        Me.buttonGuardar = New System.Windows.Forms.Button()
        Me.BTNACTUALIZAR = New System.Windows.Forms.Button()
        Me.buttonNuevo = New System.Windows.Forms.Button()
        Me.buttonEliminar = New System.Windows.Forms.Button()
        Me.PanelLista = New System.Windows.Forms.Panel()
        Me.DTCLIENTES = New System.Windows.Forms.DataGridView()
        Me.PanelForm.SuspendLayout()
        Me.PanelLista.SuspendLayout()
        CType(Me.DTCLIENTES, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'label8
        '
        Me.label8.Font = New System.Drawing.Font("Segoe UI Semibold", 16!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.label8.ForeColor = System.Drawing.Color.FromArgb(CType(CType(24, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(27, Byte), Integer))
        Me.label8.Location = New System.Drawing.Point(24, 16)
        Me.label8.Name = "label8"
        Me.label8.Size = New System.Drawing.Size(400, 34)
        Me.label8.TabIndex = 0
        Me.label8.Text = "Clientes"
        '
        'PanelForm
        '
        Me.PanelForm.Controls.Add(Me.Label7)
        Me.PanelForm.Controls.Add(Me.txtcodigo)
        Me.PanelForm.Controls.Add(Me.btnbuscar)
        Me.PanelForm.Controls.Add(Me.Label6)
        Me.PanelForm.Controls.Add(Me.txtnombre)
        Me.PanelForm.Controls.Add(Me.Label9)
        Me.PanelForm.Controls.Add(Me.txtdireccion)
        Me.PanelForm.Controls.Add(Me.label4)
        Me.PanelForm.Controls.Add(Me.txtruc)
        Me.PanelForm.Controls.Add(Me.label12)
        Me.PanelForm.Controls.Add(Me.txtdni)
        Me.PanelForm.Controls.Add(Me.label5)
        Me.PanelForm.Controls.Add(Me.txtcelular)
        Me.PanelForm.Controls.Add(Me.Label1)
        Me.PanelForm.Controls.Add(Me.txtmail)
        Me.PanelForm.Controls.Add(Me.Label2)
        Me.PanelForm.Controls.Add(Me.fechar)
        Me.PanelForm.Controls.Add(Me.Label3)
        Me.PanelForm.Controls.Add(Me.fecha)
        Me.PanelForm.Controls.Add(Me.buttonGuardar)
        Me.PanelForm.Controls.Add(Me.BTNACTUALIZAR)
        Me.PanelForm.Controls.Add(Me.buttonNuevo)
        Me.PanelForm.Controls.Add(Me.buttonEliminar)
        Me.PanelForm.BackColor = System.Drawing.Color.White
        Me.PanelForm.Tag = "tarjeta"
        Me.PanelForm.Location = New System.Drawing.Point(24, 60)
        Me.PanelForm.Name = "PanelForm"
        Me.PanelForm.Size = New System.Drawing.Size(340, 446)
        Me.PanelForm.TabIndex = 1
        '
        'Label7
        '
        Me.Label7.ForeColor = System.Drawing.Color.FromArgb(CType(CType(82, Byte), Integer), CType(CType(82, Byte), Integer), CType(CType(91, Byte), Integer))
        Me.Label7.Location = New System.Drawing.Point(16, 14)
        Me.Label7.Name = "Label7"
        Me.Label7.Size = New System.Drawing.Size(200, 18)
        Me.Label7.TabIndex = 2
        Me.Label7.Text = "Código"
        '
        'txtcodigo
        '
        Me.txtcodigo.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtcodigo.MaxLength = 20
        Me.txtcodigo.Location = New System.Drawing.Point(16, 34)
        Me.txtcodigo.Name = "txtcodigo"
        Me.txtcodigo.Size = New System.Drawing.Size(218, 25)
        Me.txtcodigo.TabIndex = 3
        '
        'btnbuscar
        '
        Me.btnbuscar.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnbuscar.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnbuscar.UseVisualStyleBackColor = False
        Me.btnbuscar.BackColor = System.Drawing.Color.White
        Me.btnbuscar.ForeColor = System.Drawing.Color.FromArgb(CType(CType(39, Byte), Integer), CType(CType(39, Byte), Integer), CType(CType(42, Byte), Integer))
        Me.btnbuscar.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(212, Byte), Integer), CType(CType(212, Byte), Integer), CType(CType(216, Byte), Integer))
        Me.btnbuscar.Location = New System.Drawing.Point(242, 33)
        Me.btnbuscar.Name = "btnbuscar"
        Me.btnbuscar.Size = New System.Drawing.Size(82, 27)
        Me.btnbuscar.TabIndex = 4
        Me.btnbuscar.Text = "Buscar"
        '
        'Label6
        '
        Me.Label6.ForeColor = System.Drawing.Color.FromArgb(CType(CType(82, Byte), Integer), CType(CType(82, Byte), Integer), CType(CType(91, Byte), Integer))
        Me.Label6.Location = New System.Drawing.Point(16, 68)
        Me.Label6.Name = "Label6"
        Me.Label6.Size = New System.Drawing.Size(200, 18)
        Me.Label6.TabIndex = 5
        Me.Label6.Text = "Nombre y apellido"
        '
        'txtnombre
        '
        Me.txtnombre.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtnombre.MaxLength = 120
        Me.txtnombre.Location = New System.Drawing.Point(16, 88)
        Me.txtnombre.Name = "txtnombre"
        Me.txtnombre.Size = New System.Drawing.Size(308, 25)
        Me.txtnombre.TabIndex = 6
        '
        'Label9
        '
        Me.Label9.ForeColor = System.Drawing.Color.FromArgb(CType(CType(82, Byte), Integer), CType(CType(82, Byte), Integer), CType(CType(91, Byte), Integer))
        Me.Label9.Location = New System.Drawing.Point(16, 122)
        Me.Label9.Name = "Label9"
        Me.Label9.Size = New System.Drawing.Size(200, 18)
        Me.Label9.TabIndex = 7
        Me.Label9.Text = "Dirección"
        '
        'txtdireccion
        '
        Me.txtdireccion.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtdireccion.MaxLength = 150
        Me.txtdireccion.Location = New System.Drawing.Point(16, 142)
        Me.txtdireccion.Name = "txtdireccion"
        Me.txtdireccion.Size = New System.Drawing.Size(308, 25)
        Me.txtdireccion.TabIndex = 8
        '
        'label4
        '
        Me.label4.ForeColor = System.Drawing.Color.FromArgb(CType(CType(82, Byte), Integer), CType(CType(82, Byte), Integer), CType(CType(91, Byte), Integer))
        Me.label4.Location = New System.Drawing.Point(16, 176)
        Me.label4.Name = "label4"
        Me.label4.Size = New System.Drawing.Size(140, 18)
        Me.label4.TabIndex = 9
        Me.label4.Text = "RTN"
        '
        'txtruc
        '
        Me.txtruc.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtruc.MaxLength = 30
        Me.txtruc.Location = New System.Drawing.Point(16, 196)
        Me.txtruc.Name = "txtruc"
        Me.txtruc.Size = New System.Drawing.Size(148, 25)
        Me.txtruc.TabIndex = 10
        '
        'label12
        '
        Me.label12.ForeColor = System.Drawing.Color.FromArgb(CType(CType(82, Byte), Integer), CType(CType(82, Byte), Integer), CType(CType(91, Byte), Integer))
        Me.label12.Location = New System.Drawing.Point(176, 176)
        Me.label12.Name = "label12"
        Me.label12.Size = New System.Drawing.Size(140, 18)
        Me.label12.TabIndex = 11
        Me.label12.Text = "DNI"
        '
        'txtdni
        '
        Me.txtdni.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtdni.MaxLength = 30
        Me.txtdni.Location = New System.Drawing.Point(176, 196)
        Me.txtdni.Name = "txtdni"
        Me.txtdni.Size = New System.Drawing.Size(148, 25)
        Me.txtdni.TabIndex = 12
        '
        'label5
        '
        Me.label5.ForeColor = System.Drawing.Color.FromArgb(CType(CType(82, Byte), Integer), CType(CType(82, Byte), Integer), CType(CType(91, Byte), Integer))
        Me.label5.Location = New System.Drawing.Point(16, 230)
        Me.label5.Name = "label5"
        Me.label5.Size = New System.Drawing.Size(100, 18)
        Me.label5.TabIndex = 13
        Me.label5.Text = "Celular"
        '
        'txtcelular
        '
        Me.txtcelular.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtcelular.MaxLength = 20
        Me.txtcelular.Location = New System.Drawing.Point(16, 250)
        Me.txtcelular.Name = "txtcelular"
        Me.txtcelular.Size = New System.Drawing.Size(110, 25)
        Me.txtcelular.TabIndex = 14
        '
        'Label1
        '
        Me.Label1.ForeColor = System.Drawing.Color.FromArgb(CType(CType(82, Byte), Integer), CType(CType(82, Byte), Integer), CType(CType(91, Byte), Integer))
        Me.Label1.Location = New System.Drawing.Point(134, 230)
        Me.Label1.Name = "Label1"
        Me.Label1.Size = New System.Drawing.Size(180, 18)
        Me.Label1.TabIndex = 15
        Me.Label1.Text = "Correo"
        '
        'txtmail
        '
        Me.txtmail.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtmail.MaxLength = 100
        Me.txtmail.Location = New System.Drawing.Point(134, 250)
        Me.txtmail.Name = "txtmail"
        Me.txtmail.Size = New System.Drawing.Size(190, 25)
        Me.txtmail.TabIndex = 16
        '
        'Label2
        '
        Me.Label2.ForeColor = System.Drawing.Color.FromArgb(CType(CType(82, Byte), Integer), CType(CType(82, Byte), Integer), CType(CType(91, Byte), Integer))
        Me.Label2.Location = New System.Drawing.Point(16, 284)
        Me.Label2.Name = "Label2"
        Me.Label2.Size = New System.Drawing.Size(140, 18)
        Me.Label2.TabIndex = 17
        Me.Label2.Text = "Fecha de registro"
        '
        'fechar
        '
        Me.fechar.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.fechar.Format = System.Windows.Forms.DateTimePickerFormat.[Short]
        Me.fechar.Location = New System.Drawing.Point(16, 304)
        Me.fechar.Name = "fechar"
        Me.fechar.Size = New System.Drawing.Size(148, 25)
        Me.fechar.TabIndex = 18
        '
        'Label3
        '
        Me.Label3.ForeColor = System.Drawing.Color.FromArgb(CType(CType(82, Byte), Integer), CType(CType(82, Byte), Integer), CType(CType(91, Byte), Integer))
        Me.Label3.Location = New System.Drawing.Point(176, 284)
        Me.Label3.Name = "Label3"
        Me.Label3.Size = New System.Drawing.Size(140, 18)
        Me.Label3.TabIndex = 19
        Me.Label3.Text = "Fecha"
        '
        'fecha
        '
        Me.fecha.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.fecha.Format = System.Windows.Forms.DateTimePickerFormat.[Short]
        Me.fecha.Location = New System.Drawing.Point(176, 304)
        Me.fecha.Name = "fecha"
        Me.fecha.Size = New System.Drawing.Size(148, 25)
        Me.fecha.TabIndex = 20
        '
        'buttonGuardar
        '
        Me.buttonGuardar.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.buttonGuardar.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.buttonGuardar.UseVisualStyleBackColor = False
        Me.buttonGuardar.BackColor = System.Drawing.Color.FromArgb(CType(CType(14, Byte), Integer), CType(CType(116, Byte), Integer), CType(CType(144, Byte), Integer))
        Me.buttonGuardar.ForeColor = System.Drawing.Color.White
        Me.buttonGuardar.FlatAppearance.BorderSize = 0
        Me.buttonGuardar.Location = New System.Drawing.Point(16, 350)
        Me.buttonGuardar.Name = "buttonGuardar"
        Me.buttonGuardar.Size = New System.Drawing.Size(150, 36)
        Me.buttonGuardar.TabIndex = 21
        Me.buttonGuardar.Text = "Agregar"
        '
        'BTNACTUALIZAR
        '
        Me.BTNACTUALIZAR.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.BTNACTUALIZAR.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.BTNACTUALIZAR.UseVisualStyleBackColor = False
        Me.BTNACTUALIZAR.BackColor = System.Drawing.Color.White
        Me.BTNACTUALIZAR.ForeColor = System.Drawing.Color.FromArgb(CType(CType(39, Byte), Integer), CType(CType(39, Byte), Integer), CType(CType(42, Byte), Integer))
        Me.BTNACTUALIZAR.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(212, Byte), Integer), CType(CType(212, Byte), Integer), CType(CType(216, Byte), Integer))
        Me.BTNACTUALIZAR.Location = New System.Drawing.Point(174, 350)
        Me.BTNACTUALIZAR.Name = "BTNACTUALIZAR"
        Me.BTNACTUALIZAR.Size = New System.Drawing.Size(150, 36)
        Me.BTNACTUALIZAR.TabIndex = 22
        Me.BTNACTUALIZAR.Text = "Actualizar"
        '
        'buttonNuevo
        '
        Me.buttonNuevo.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.buttonNuevo.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.buttonNuevo.UseVisualStyleBackColor = False
        Me.buttonNuevo.BackColor = System.Drawing.Color.White
        Me.buttonNuevo.ForeColor = System.Drawing.Color.FromArgb(CType(CType(39, Byte), Integer), CType(CType(39, Byte), Integer), CType(CType(42, Byte), Integer))
        Me.buttonNuevo.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(212, Byte), Integer), CType(CType(212, Byte), Integer), CType(CType(216, Byte), Integer))
        Me.buttonNuevo.Location = New System.Drawing.Point(16, 394)
        Me.buttonNuevo.Name = "buttonNuevo"
        Me.buttonNuevo.Size = New System.Drawing.Size(150, 36)
        Me.buttonNuevo.TabIndex = 23
        Me.buttonNuevo.Text = "Limpiar"
        '
        'buttonEliminar
        '
        Me.buttonEliminar.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.buttonEliminar.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.buttonEliminar.UseVisualStyleBackColor = False
        Me.buttonEliminar.BackColor = System.Drawing.Color.White
        Me.buttonEliminar.ForeColor = System.Drawing.Color.FromArgb(CType(CType(220, Byte), Integer), CType(CType(38, Byte), Integer), CType(CType(38, Byte), Integer))
        Me.buttonEliminar.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(252, Byte), Integer), CType(CType(165, Byte), Integer), CType(CType(165, Byte), Integer))
        Me.buttonEliminar.Location = New System.Drawing.Point(174, 394)
        Me.buttonEliminar.Name = "buttonEliminar"
        Me.buttonEliminar.Size = New System.Drawing.Size(150, 36)
        Me.buttonEliminar.TabIndex = 24
        Me.buttonEliminar.Text = "Eliminar"
        '
        'PanelLista
        '
        Me.PanelLista.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.PanelLista.Controls.Add(Me.DTCLIENTES)
        Me.PanelLista.BackColor = System.Drawing.Color.White
        Me.PanelLista.Tag = "tarjeta"
        Me.PanelLista.Location = New System.Drawing.Point(380, 60)
        Me.PanelLista.Name = "PanelLista"
        Me.PanelLista.Size = New System.Drawing.Size(716, 574)
        Me.PanelLista.TabIndex = 25
        '
        'DTCLIENTES
        '
        Me.DTCLIENTES.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.DTCLIENTES.BackgroundColor = System.Drawing.Color.White
        Me.DTCLIENTES.BorderStyle = System.Windows.Forms.BorderStyle.None
        Me.DTCLIENTES.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize
        Me.DTCLIENTES.Location = New System.Drawing.Point(12, 12)
        Me.DTCLIENTES.Name = "DTCLIENTES"
        Me.DTCLIENTES.Size = New System.Drawing.Size(692, 550)
        Me.DTCLIENTES.TabIndex = 26
        '
        'Clientes
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.BackColor = System.Drawing.Color.FromArgb(CType(CType(244, Byte), Integer), CType(CType(244, Byte), Integer), CType(CType(245, Byte), Integer))
        Me.ClientSize = New System.Drawing.Size(1120, 650)
        Me.Controls.Add(Me.label8)
        Me.Controls.Add(Me.PanelForm)
        Me.Controls.Add(Me.PanelLista)
        Me.Font = New System.Drawing.Font("Segoe UI", 9!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.ForeColor = System.Drawing.Color.FromArgb(CType(CType(24, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(27, Byte), Integer))
        Me.Name = "Clientes"
        Me.Text = "Clientes"
        Me.PanelForm.ResumeLayout(False)
        Me.PanelForm.PerformLayout()
        Me.PanelLista.ResumeLayout(False)
        Me.PanelLista.PerformLayout()
        CType(Me.DTCLIENTES, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub
    Friend WithEvents label8 As System.Windows.Forms.Label
    Friend WithEvents PanelForm As System.Windows.Forms.Panel
    Friend WithEvents Label7 As System.Windows.Forms.Label
    Friend WithEvents txtcodigo As System.Windows.Forms.TextBox
    Friend WithEvents btnbuscar As System.Windows.Forms.Button
    Friend WithEvents Label6 As System.Windows.Forms.Label
    Friend WithEvents txtnombre As System.Windows.Forms.TextBox
    Friend WithEvents Label9 As System.Windows.Forms.Label
    Friend WithEvents txtdireccion As System.Windows.Forms.TextBox
    Friend WithEvents label4 As System.Windows.Forms.Label
    Friend WithEvents txtruc As System.Windows.Forms.TextBox
    Friend WithEvents label12 As System.Windows.Forms.Label
    Friend WithEvents txtdni As System.Windows.Forms.TextBox
    Friend WithEvents label5 As System.Windows.Forms.Label
    Friend WithEvents txtcelular As System.Windows.Forms.TextBox
    Friend WithEvents Label1 As System.Windows.Forms.Label
    Friend WithEvents txtmail As System.Windows.Forms.TextBox
    Friend WithEvents Label2 As System.Windows.Forms.Label
    Friend WithEvents fechar As System.Windows.Forms.DateTimePicker
    Friend WithEvents Label3 As System.Windows.Forms.Label
    Friend WithEvents fecha As System.Windows.Forms.DateTimePicker
    Friend WithEvents buttonGuardar As System.Windows.Forms.Button
    Friend WithEvents BTNACTUALIZAR As System.Windows.Forms.Button
    Friend WithEvents buttonNuevo As System.Windows.Forms.Button
    Friend WithEvents buttonEliminar As System.Windows.Forms.Button
    Friend WithEvents PanelLista As System.Windows.Forms.Panel
    Friend WithEvents DTCLIENTES As System.Windows.Forms.DataGridView
End Class
