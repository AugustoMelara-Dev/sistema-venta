<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class ListaDeProductos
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
        Me.btnTodos = New System.Windows.Forms.Button()
        Me.btnstock = New System.Windows.Forms.Button()
        Me.btnagotadostock = New System.Windows.Forms.Button()
        Me.Label1 = New System.Windows.Forms.Label()
        Me.PanelLista = New System.Windows.Forms.Panel()
        Me.DataGridView1 = New System.Windows.Forms.DataGridView()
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
        Me.label8.Text = "Existencias"
        '
        'btnTodos
        '
        Me.btnTodos.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnTodos.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnTodos.UseVisualStyleBackColor = False
        Me.btnTodos.BackColor = System.Drawing.Color.FromArgb(CType(CType(37, Byte), Integer), CType(CType(99, Byte), Integer), CType(CType(235, Byte), Integer))
        Me.btnTodos.ForeColor = System.Drawing.Color.White
        Me.btnTodos.FlatAppearance.BorderSize = 0
        Me.btnTodos.Location = New System.Drawing.Point(24, 62)
        Me.btnTodos.Name = "btnTodos"
        Me.btnTodos.Size = New System.Drawing.Size(100, 34)
        Me.btnTodos.TabIndex = 1
        Me.btnTodos.Text = "Todos"
        '
        'btnstock
        '
        Me.btnstock.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnstock.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnstock.UseVisualStyleBackColor = False
        Me.btnstock.BackColor = System.Drawing.Color.White
        Me.btnstock.ForeColor = System.Drawing.Color.FromArgb(CType(CType(31, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(55, Byte), Integer))
        Me.btnstock.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.btnstock.Location = New System.Drawing.Point(132, 62)
        Me.btnstock.Name = "btnstock"
        Me.btnstock.Size = New System.Drawing.Size(140, 34)
        Me.btnstock.TabIndex = 2
        Me.btnstock.Text = "Con existencia"
        '
        'btnagotadostock
        '
        Me.btnagotadostock.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnagotadostock.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnagotadostock.UseVisualStyleBackColor = False
        Me.btnagotadostock.BackColor = System.Drawing.Color.White
        Me.btnagotadostock.ForeColor = System.Drawing.Color.FromArgb(CType(CType(31, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(55, Byte), Integer))
        Me.btnagotadostock.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.btnagotadostock.Location = New System.Drawing.Point(280, 62)
        Me.btnagotadostock.Name = "btnagotadostock"
        Me.btnagotadostock.Size = New System.Drawing.Size(110, 34)
        Me.btnagotadostock.TabIndex = 3
        Me.btnagotadostock.Text = "Agotados"
        '
        'Label1
        '
        Me.Label1.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.Label1.ForeColor = System.Drawing.Color.FromArgb(CType(CType(107, Byte), Integer), CType(CType(114, Byte), Integer), CType(CType(128, Byte), Integer))
        Me.Label1.TextAlign = System.Drawing.ContentAlignment.MiddleRight
        Me.Label1.Location = New System.Drawing.Point(500, 70)
        Me.Label1.Name = "Label1"
        Me.Label1.Size = New System.Drawing.Size(596, 20)
        Me.Label1.TabIndex = 4
        Me.Label1.Text = "Rojo: agotado   ·   Amarillo: llegó al stock mínimo"
        '
        'PanelLista
        '
        Me.PanelLista.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.PanelLista.Controls.Add(Me.DataGridView1)
        Me.PanelLista.BackColor = System.Drawing.Color.White
        Me.PanelLista.Tag = "tarjeta"
        Me.PanelLista.Location = New System.Drawing.Point(24, 108)
        Me.PanelLista.Name = "PanelLista"
        Me.PanelLista.Size = New System.Drawing.Size(1072, 526)
        Me.PanelLista.TabIndex = 5
        '
        'DataGridView1
        '
        Me.DataGridView1.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.DataGridView1.BackgroundColor = System.Drawing.Color.White
        Me.DataGridView1.BorderStyle = System.Windows.Forms.BorderStyle.None
        Me.DataGridView1.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize
        Me.DataGridView1.Location = New System.Drawing.Point(12, 12)
        Me.DataGridView1.Name = "DataGridView1"
        Me.DataGridView1.Size = New System.Drawing.Size(1048, 502)
        Me.DataGridView1.TabIndex = 6
        '
        'ListaDeProductos
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.BackColor = System.Drawing.Color.FromArgb(CType(CType(243, Byte), Integer), CType(CType(244, Byte), Integer), CType(CType(246, Byte), Integer))
        Me.ClientSize = New System.Drawing.Size(1120, 650)
        Me.Controls.Add(Me.label8)
        Me.Controls.Add(Me.btnTodos)
        Me.Controls.Add(Me.btnstock)
        Me.Controls.Add(Me.btnagotadostock)
        Me.Controls.Add(Me.Label1)
        Me.Controls.Add(Me.PanelLista)
        Me.Font = New System.Drawing.Font("Segoe UI", 9!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.ForeColor = System.Drawing.Color.FromArgb(CType(CType(17, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(39, Byte), Integer))
        Me.Name = "ListaDeProductos"
        Me.Text = "Existencias"
        Me.PanelLista.ResumeLayout(False)
        Me.PanelLista.PerformLayout()
        CType(Me.DataGridView1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub
    Friend WithEvents label8 As System.Windows.Forms.Label
    Friend WithEvents btnTodos As System.Windows.Forms.Button
    Friend WithEvents btnstock As System.Windows.Forms.Button
    Friend WithEvents btnagotadostock As System.Windows.Forms.Button
    Friend WithEvents Label1 As System.Windows.Forms.Label
    Friend WithEvents PanelLista As System.Windows.Forms.Panel
    Friend WithEvents DataGridView1 As System.Windows.Forms.DataGridView
End Class
