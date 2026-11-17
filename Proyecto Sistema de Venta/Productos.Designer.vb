<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class Productos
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
        Me.btnBuscar = New System.Windows.Forms.Button()
        Me.lblBarras = New System.Windows.Forms.Label()
        Me.txtcodigobarras = New System.Windows.Forms.TextBox()
        Me.Label6 = New System.Windows.Forms.Label()
        Me.txtdescripcion = New System.Windows.Forms.TextBox()
        Me.Label9 = New System.Windows.Forms.Label()
        Me.txtnombre = New System.Windows.Forms.TextBox()
        Me.Label1 = New System.Windows.Forms.Label()
        Me.cmbgenero = New System.Windows.Forms.ComboBox()
        Me.label4 = New System.Windows.Forms.Label()
        Me.txtprecio = New System.Windows.Forms.TextBox()
        Me.label12 = New System.Windows.Forms.Label()
        Me.txtstock = New System.Windows.Forms.TextBox()
        Me.lblMinimo = New System.Windows.Forms.Label()
        Me.txtstockminimo = New System.Windows.Forms.TextBox()
        Me.buttonGuardar = New System.Windows.Forms.Button()
        Me.BTNACTUALIZAR = New System.Windows.Forms.Button()
        Me.buttonNuevo = New System.Windows.Forms.Button()
        Me.buttonEliminar = New System.Windows.Forms.Button()
        Me.btnEtiqueta = New System.Windows.Forms.Button()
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
        Me.label8.Text = "Productos"
        '
        'PanelForm
        '
        Me.PanelForm.Controls.Add(Me.Label7)
        Me.PanelForm.Controls.Add(Me.txtcodigo)
        Me.PanelForm.Controls.Add(Me.btnBuscar)
        Me.PanelForm.Controls.Add(Me.lblBarras)
        Me.PanelForm.Controls.Add(Me.txtcodigobarras)
        Me.PanelForm.Controls.Add(Me.Label6)
        Me.PanelForm.Controls.Add(Me.txtdescripcion)
        Me.PanelForm.Controls.Add(Me.Label9)
        Me.PanelForm.Controls.Add(Me.txtnombre)
        Me.PanelForm.Controls.Add(Me.Label1)
        Me.PanelForm.Controls.Add(Me.cmbgenero)
        Me.PanelForm.Controls.Add(Me.label4)
        Me.PanelForm.Controls.Add(Me.txtprecio)
        Me.PanelForm.Controls.Add(Me.label12)
        Me.PanelForm.Controls.Add(Me.txtstock)
        Me.PanelForm.Controls.Add(Me.lblMinimo)
        Me.PanelForm.Controls.Add(Me.txtstockminimo)
        Me.PanelForm.Controls.Add(Me.buttonGuardar)
        Me.PanelForm.Controls.Add(Me.BTNACTUALIZAR)
        Me.PanelForm.Controls.Add(Me.buttonNuevo)
        Me.PanelForm.Controls.Add(Me.buttonEliminar)
        Me.PanelForm.Controls.Add(Me.btnEtiqueta)
        Me.PanelForm.BackColor = System.Drawing.Color.White
        Me.PanelForm.Tag = "tarjeta"
        Me.PanelForm.Location = New System.Drawing.Point(24, 60)
        Me.PanelForm.Name = "PanelForm"
        Me.PanelForm.Size = New System.Drawing.Size(340, 544)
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
        'txtcodigo
        '
        Me.txtcodigo.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtcodigo.MaxLength = 20
        Me.txtcodigo.Location = New System.Drawing.Point(16, 34)
        Me.txtcodigo.Name = "txtcodigo"
        Me.txtcodigo.Size = New System.Drawing.Size(218, 25)
        Me.txtcodigo.TabIndex = 3
        '
        'btnBuscar
        '
        Me.btnBuscar.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnBuscar.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnBuscar.UseVisualStyleBackColor = False
        Me.btnBuscar.BackColor = System.Drawing.Color.White
        Me.btnBuscar.ForeColor = System.Drawing.Color.FromArgb(CType(CType(31, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(55, Byte), Integer))
        Me.btnBuscar.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.btnBuscar.Location = New System.Drawing.Point(242, 33)
        Me.btnBuscar.Name = "btnBuscar"
        Me.btnBuscar.Size = New System.Drawing.Size(82, 27)
        Me.btnBuscar.TabIndex = 4
        Me.btnBuscar.Text = "Buscar"
        '
        'lblBarras
        '
        Me.lblBarras.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.lblBarras.Location = New System.Drawing.Point(16, 68)
        Me.lblBarras.Name = "lblBarras"
        Me.lblBarras.Size = New System.Drawing.Size(308, 18)
        Me.lblBarras.TabIndex = 5
        Me.lblBarras.Text = "Código de barras (escanéelo aquí)"
        '
        'txtcodigobarras
        '
        Me.txtcodigobarras.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtcodigobarras.MaxLength = 60
        Me.txtcodigobarras.Location = New System.Drawing.Point(16, 88)
        Me.txtcodigobarras.Name = "txtcodigobarras"
        Me.txtcodigobarras.Size = New System.Drawing.Size(308, 25)
        Me.txtcodigobarras.TabIndex = 6
        '
        'Label6
        '
        Me.Label6.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.Label6.Location = New System.Drawing.Point(16, 122)
        Me.Label6.Name = "Label6"
        Me.Label6.Size = New System.Drawing.Size(200, 18)
        Me.Label6.TabIndex = 7
        Me.Label6.Text = "Descripción"
        '
        'txtdescripcion
        '
        Me.txtdescripcion.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtdescripcion.MaxLength = 150
        Me.txtdescripcion.Location = New System.Drawing.Point(16, 142)
        Me.txtdescripcion.Name = "txtdescripcion"
        Me.txtdescripcion.Size = New System.Drawing.Size(308, 25)
        Me.txtdescripcion.TabIndex = 8
        '
        'Label9
        '
        Me.Label9.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.Label9.Location = New System.Drawing.Point(16, 176)
        Me.Label9.Name = "Label9"
        Me.Label9.Size = New System.Drawing.Size(200, 18)
        Me.Label9.TabIndex = 9
        Me.Label9.Text = "Nombre o modelo"
        '
        'txtnombre
        '
        Me.txtnombre.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtnombre.MaxLength = 100
        Me.txtnombre.Location = New System.Drawing.Point(16, 196)
        Me.txtnombre.Name = "txtnombre"
        Me.txtnombre.Size = New System.Drawing.Size(308, 25)
        Me.txtnombre.TabIndex = 10
        '
        'Label1
        '
        Me.Label1.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.Label1.Location = New System.Drawing.Point(16, 230)
        Me.Label1.Name = "Label1"
        Me.Label1.Size = New System.Drawing.Size(200, 18)
        Me.Label1.TabIndex = 11
        Me.Label1.Text = "Categoría"
        '
        'cmbgenero
        '
        Me.cmbgenero.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.cmbgenero.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cmbgenero.FormattingEnabled = True
        Me.cmbgenero.Location = New System.Drawing.Point(16, 250)
        Me.cmbgenero.Name = "cmbgenero"
        Me.cmbgenero.Size = New System.Drawing.Size(308, 25)
        Me.cmbgenero.TabIndex = 12
        '
        'label4
        '
        Me.label4.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.label4.Location = New System.Drawing.Point(16, 284)
        Me.label4.Name = "label4"
        Me.label4.Size = New System.Drawing.Size(200, 18)
        Me.label4.TabIndex = 13
        Me.label4.Text = "Precio"
        '
        'txtprecio
        '
        Me.txtprecio.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtprecio.MaxLength = 14
        Me.txtprecio.Location = New System.Drawing.Point(16, 304)
        Me.txtprecio.Name = "txtprecio"
        Me.txtprecio.Size = New System.Drawing.Size(308, 25)
        Me.txtprecio.TabIndex = 14
        '
        'label12
        '
        Me.label12.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.label12.Location = New System.Drawing.Point(16, 338)
        Me.label12.Name = "label12"
        Me.label12.Size = New System.Drawing.Size(140, 18)
        Me.label12.TabIndex = 15
        Me.label12.Text = "Stock"
        '
        'txtstock
        '
        Me.txtstock.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtstock.MaxLength = 7
        Me.txtstock.Location = New System.Drawing.Point(16, 358)
        Me.txtstock.Name = "txtstock"
        Me.txtstock.Size = New System.Drawing.Size(148, 25)
        Me.txtstock.TabIndex = 16
        '
        'lblMinimo
        '
        Me.lblMinimo.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.lblMinimo.Location = New System.Drawing.Point(176, 338)
        Me.lblMinimo.Name = "lblMinimo"
        Me.lblMinimo.Size = New System.Drawing.Size(140, 18)
        Me.lblMinimo.TabIndex = 17
        Me.lblMinimo.Text = "Stock mínimo"
        '
        'txtstockminimo
        '
        Me.txtstockminimo.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtstockminimo.MaxLength = 7
        Me.txtstockminimo.Location = New System.Drawing.Point(176, 358)
        Me.txtstockminimo.Name = "txtstockminimo"
        Me.txtstockminimo.Size = New System.Drawing.Size(148, 25)
        Me.txtstockminimo.TabIndex = 18
        Me.txtstockminimo.Text = "5"
        '
        'buttonGuardar
        '
        Me.buttonGuardar.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.buttonGuardar.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.buttonGuardar.UseVisualStyleBackColor = False
        Me.buttonGuardar.BackColor = System.Drawing.Color.FromArgb(CType(CType(37, Byte), Integer), CType(CType(99, Byte), Integer), CType(CType(235, Byte), Integer))
        Me.buttonGuardar.ForeColor = System.Drawing.Color.White
        Me.buttonGuardar.FlatAppearance.BorderSize = 0
        Me.buttonGuardar.Location = New System.Drawing.Point(16, 404)
        Me.buttonGuardar.Name = "buttonGuardar"
        Me.buttonGuardar.Size = New System.Drawing.Size(150, 36)
        Me.buttonGuardar.TabIndex = 19
        Me.buttonGuardar.Text = "Agregar"
        '
        'BTNACTUALIZAR
        '
        Me.BTNACTUALIZAR.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.BTNACTUALIZAR.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.BTNACTUALIZAR.UseVisualStyleBackColor = False
        Me.BTNACTUALIZAR.BackColor = System.Drawing.Color.White
        Me.BTNACTUALIZAR.ForeColor = System.Drawing.Color.FromArgb(CType(CType(31, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(55, Byte), Integer))
        Me.BTNACTUALIZAR.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.BTNACTUALIZAR.Location = New System.Drawing.Point(174, 404)
        Me.BTNACTUALIZAR.Name = "BTNACTUALIZAR"
        Me.BTNACTUALIZAR.Size = New System.Drawing.Size(150, 36)
        Me.BTNACTUALIZAR.TabIndex = 20
        Me.BTNACTUALIZAR.Text = "Actualizar"
        '
        'buttonNuevo
        '
        Me.buttonNuevo.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.buttonNuevo.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.buttonNuevo.UseVisualStyleBackColor = False
        Me.buttonNuevo.BackColor = System.Drawing.Color.White
        Me.buttonNuevo.ForeColor = System.Drawing.Color.FromArgb(CType(CType(31, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(55, Byte), Integer))
        Me.buttonNuevo.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.buttonNuevo.Location = New System.Drawing.Point(16, 448)
        Me.buttonNuevo.Name = "buttonNuevo"
        Me.buttonNuevo.Size = New System.Drawing.Size(150, 36)
        Me.buttonNuevo.TabIndex = 21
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
        Me.buttonEliminar.Location = New System.Drawing.Point(174, 448)
        Me.buttonEliminar.Name = "buttonEliminar"
        Me.buttonEliminar.Size = New System.Drawing.Size(150, 36)
        Me.buttonEliminar.TabIndex = 22
        Me.buttonEliminar.Text = "Eliminar"
        '
        'btnEtiqueta
        '
        Me.btnEtiqueta.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnEtiqueta.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnEtiqueta.UseVisualStyleBackColor = False
        Me.btnEtiqueta.BackColor = System.Drawing.Color.White
        Me.btnEtiqueta.ForeColor = System.Drawing.Color.FromArgb(CType(CType(31, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(55, Byte), Integer))
        Me.btnEtiqueta.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.btnEtiqueta.Location = New System.Drawing.Point(16, 492)
        Me.btnEtiqueta.Name = "btnEtiqueta"
        Me.btnEtiqueta.Size = New System.Drawing.Size(308, 36)
        Me.btnEtiqueta.TabIndex = 23
        Me.btnEtiqueta.Text = "Imprimir etiqueta con código de barras"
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
        Me.PanelLista.TabIndex = 24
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
        Me.DataGridView1.TabIndex = 25
        '
        'Productos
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
        Me.Name = "Productos"
        Me.Text = "Productos"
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
    Friend WithEvents Label7 As System.Windows.Forms.Label
    Friend WithEvents txtcodigo As System.Windows.Forms.TextBox
    Friend WithEvents btnBuscar As System.Windows.Forms.Button
    Friend WithEvents lblBarras As System.Windows.Forms.Label
    Friend WithEvents txtcodigobarras As System.Windows.Forms.TextBox
    Friend WithEvents Label6 As System.Windows.Forms.Label
    Friend WithEvents txtdescripcion As System.Windows.Forms.TextBox
    Friend WithEvents Label9 As System.Windows.Forms.Label
    Friend WithEvents txtnombre As System.Windows.Forms.TextBox
    Friend WithEvents Label1 As System.Windows.Forms.Label
    Friend WithEvents cmbgenero As System.Windows.Forms.ComboBox
    Friend WithEvents label4 As System.Windows.Forms.Label
    Friend WithEvents txtprecio As System.Windows.Forms.TextBox
    Friend WithEvents label12 As System.Windows.Forms.Label
    Friend WithEvents txtstock As System.Windows.Forms.TextBox
    Friend WithEvents lblMinimo As System.Windows.Forms.Label
    Friend WithEvents txtstockminimo As System.Windows.Forms.TextBox
    Friend WithEvents buttonGuardar As System.Windows.Forms.Button
    Friend WithEvents BTNACTUALIZAR As System.Windows.Forms.Button
    Friend WithEvents buttonNuevo As System.Windows.Forms.Button
    Friend WithEvents buttonEliminar As System.Windows.Forms.Button
    Friend WithEvents btnEtiqueta As System.Windows.Forms.Button
    Friend WithEvents PanelLista As System.Windows.Forms.Panel
    Friend WithEvents DataGridView1 As System.Windows.Forms.DataGridView
End Class
