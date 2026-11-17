<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class Categorias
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
        Me.label4 = New System.Windows.Forms.Label()
        Me.txtcodigo = New System.Windows.Forms.TextBox()
        Me.label12 = New System.Windows.Forms.Label()
        Me.txtnombre = New System.Windows.Forms.TextBox()
        Me.buttonGuardar = New System.Windows.Forms.Button()
        Me.buttonNuevo = New System.Windows.Forms.Button()
        Me.buttonEliminar = New System.Windows.Forms.Button()
        Me.PanelLista = New System.Windows.Forms.Panel()
        Me.DataGridView1 = New System.Windows.Forms.DataGridView()
        Me.PanelForm.SuspendLayout()
        Me.PanelLista.SuspendLayout()
        CType(Me.DataGridView1, System.ComponentModel.ISupportInitialize).BeginInit()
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
        Me.label8.Text = "Categorías"
        '
        'PanelForm
        '
        Me.PanelForm.Controls.Add(Me.label4)
        Me.PanelForm.Controls.Add(Me.txtcodigo)
        Me.PanelForm.Controls.Add(Me.label12)
        Me.PanelForm.Controls.Add(Me.txtnombre)
        Me.PanelForm.Controls.Add(Me.buttonGuardar)
        Me.PanelForm.Controls.Add(Me.buttonNuevo)
        Me.PanelForm.Controls.Add(Me.buttonEliminar)
        Me.PanelForm.BackColor = System.Drawing.Color.White
        Me.PanelForm.Tag = "tarjeta"
        Me.PanelForm.Location = New System.Drawing.Point(24, 60)
        Me.PanelForm.Name = "PanelForm"
        Me.PanelForm.Size = New System.Drawing.Size(340, 224)
        Me.PanelForm.TabIndex = 1
        '
        'label4
        '
        Me.label4.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.label4.Location = New System.Drawing.Point(16, 14)
        Me.label4.Name = "label4"
        Me.label4.Size = New System.Drawing.Size(200, 18)
        Me.label4.TabIndex = 2
        Me.label4.Text = "Código"
        '
        'txtcodigo
        '
        Me.txtcodigo.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtcodigo.MaxLength = 20
        Me.txtcodigo.Location = New System.Drawing.Point(16, 34)
        Me.txtcodigo.Name = "txtcodigo"
        Me.txtcodigo.Size = New System.Drawing.Size(308, 25)
        Me.txtcodigo.TabIndex = 3
        '
        'label12
        '
        Me.label12.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.label12.Location = New System.Drawing.Point(16, 68)
        Me.label12.Name = "label12"
        Me.label12.Size = New System.Drawing.Size(200, 18)
        Me.label12.TabIndex = 4
        Me.label12.Text = "Nombre"
        '
        'txtnombre
        '
        Me.txtnombre.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtnombre.MaxLength = 60
        Me.txtnombre.Location = New System.Drawing.Point(16, 88)
        Me.txtnombre.Name = "txtnombre"
        Me.txtnombre.Size = New System.Drawing.Size(308, 25)
        Me.txtnombre.TabIndex = 5
        '
        'buttonGuardar
        '
        Me.buttonGuardar.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.buttonGuardar.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.buttonGuardar.UseVisualStyleBackColor = False
        Me.buttonGuardar.BackColor = System.Drawing.Color.FromArgb(CType(CType(37, Byte), Integer), CType(CType(99, Byte), Integer), CType(CType(235, Byte), Integer))
        Me.buttonGuardar.ForeColor = System.Drawing.Color.White
        Me.buttonGuardar.FlatAppearance.BorderSize = 0
        Me.buttonGuardar.Location = New System.Drawing.Point(16, 132)
        Me.buttonGuardar.Name = "buttonGuardar"
        Me.buttonGuardar.Size = New System.Drawing.Size(150, 36)
        Me.buttonGuardar.TabIndex = 6
        Me.buttonGuardar.Text = "Guardar"
        '
        'buttonNuevo
        '
        Me.buttonNuevo.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.buttonNuevo.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.buttonNuevo.UseVisualStyleBackColor = False
        Me.buttonNuevo.BackColor = System.Drawing.Color.White
        Me.buttonNuevo.ForeColor = System.Drawing.Color.FromArgb(CType(CType(31, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(55, Byte), Integer))
        Me.buttonNuevo.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.buttonNuevo.Location = New System.Drawing.Point(174, 132)
        Me.buttonNuevo.Name = "buttonNuevo"
        Me.buttonNuevo.Size = New System.Drawing.Size(150, 36)
        Me.buttonNuevo.TabIndex = 7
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
        Me.buttonEliminar.Location = New System.Drawing.Point(16, 176)
        Me.buttonEliminar.Name = "buttonEliminar"
        Me.buttonEliminar.Size = New System.Drawing.Size(308, 32)
        Me.buttonEliminar.TabIndex = 8
        Me.buttonEliminar.Text = "Eliminar"
        '
        'PanelLista
        '
        Me.PanelLista.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.PanelLista.Controls.Add(Me.DataGridView1)
        Me.PanelLista.BackColor = System.Drawing.Color.White
        Me.PanelLista.Tag = "tarjeta"
        Me.PanelLista.Location = New System.Drawing.Point(380, 60)
        Me.PanelLista.Name = "PanelLista"
        Me.PanelLista.Size = New System.Drawing.Size(716, 574)
        Me.PanelLista.TabIndex = 9
        '
        'DataGridView1
        '
        Me.DataGridView1.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.DataGridView1.BackgroundColor = System.Drawing.Color.White
        Me.DataGridView1.BorderStyle = System.Windows.Forms.BorderStyle.None
        Me.DataGridView1.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize
        Me.DataGridView1.Location = New System.Drawing.Point(12, 12)
        Me.DataGridView1.Name = "DataGridView1"
        Me.DataGridView1.Size = New System.Drawing.Size(692, 550)
        Me.DataGridView1.TabIndex = 10
        '
        'Categorias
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
        Me.Name = "Categorias"
        Me.Text = "Categorías"
        Me.PanelForm.ResumeLayout(False)
        Me.PanelForm.PerformLayout()
        Me.PanelLista.ResumeLayout(False)
        Me.PanelLista.PerformLayout()
        CType(Me.DataGridView1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub
    Friend WithEvents label8 As System.Windows.Forms.Label
    Friend WithEvents PanelForm As System.Windows.Forms.Panel
    Friend WithEvents label4 As System.Windows.Forms.Label
    Friend WithEvents txtcodigo As System.Windows.Forms.TextBox
    Friend WithEvents label12 As System.Windows.Forms.Label
    Friend WithEvents txtnombre As System.Windows.Forms.TextBox
    Friend WithEvents buttonGuardar As System.Windows.Forms.Button
    Friend WithEvents buttonNuevo As System.Windows.Forms.Button
    Friend WithEvents buttonEliminar As System.Windows.Forms.Button
    Friend WithEvents PanelLista As System.Windows.Forms.Panel
    Friend WithEvents DataGridView1 As System.Windows.Forms.DataGridView
End Class
