<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class Login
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
        Me.PanelMarca = New System.Windows.Forms.Panel()
        Me.lblMarca = New System.Windows.Forms.Label()
        Me.lblLema = New System.Windows.Forms.Label()
        Me.lblTitulo = New System.Windows.Forms.Label()
        Me.lblSub = New System.Windows.Forms.Label()
        Me.Label2 = New System.Windows.Forms.Label()
        Me.Txtnombre = New System.Windows.Forms.TextBox()
        Me.Label3 = New System.Windows.Forms.Label()
        Me.txtclave = New System.Windows.Forms.TextBox()
        Me.BtnIngresar = New System.Windows.Forms.Button()
        Me.lblEstado = New System.Windows.Forms.Label()
        Me.btnConexion = New System.Windows.Forms.Button()
        Me.PanelMarca.SuspendLayout()
        Me.SuspendLayout()
        '
        'PanelMarca
        '
        Me.PanelMarca.Controls.Add(Me.lblMarca)
        Me.PanelMarca.Controls.Add(Me.lblLema)
        Me.PanelMarca.BackColor = System.Drawing.Color.FromArgb(CType(CType(37, Byte), Integer), CType(CType(99, Byte), Integer), CType(CType(235, Byte), Integer))
        Me.PanelMarca.Location = New System.Drawing.Point(0, 0)
        Me.PanelMarca.Name = "PanelMarca"
        Me.PanelMarca.Size = New System.Drawing.Size(320, 440)
        Me.PanelMarca.TabIndex = 0
        '
        'lblMarca
        '
        Me.lblMarca.Font = New System.Drawing.Font("Segoe UI Semibold", 22.0!)
        Me.lblMarca.ForeColor = System.Drawing.Color.White
        Me.lblMarca.Location = New System.Drawing.Point(36, 150)
        Me.lblMarca.Name = "lblMarca"
        Me.lblMarca.Size = New System.Drawing.Size(260, 44)
        Me.lblMarca.TabIndex = 1
        Me.lblMarca.Text = "PcPlanet"
        '
        'lblLema
        '
        Me.lblLema.Font = New System.Drawing.Font("Segoe UI", 10.0!)
        Me.lblLema.ForeColor = System.Drawing.Color.FromArgb(CType(CType(219, Byte), Integer), CType(CType(234, Byte), Integer), CType(CType(254, Byte), Integer))
        Me.lblLema.Location = New System.Drawing.Point(38, 200)
        Me.lblLema.Name = "lblLema"
        Me.lblLema.Size = New System.Drawing.Size(250, 44)
        Me.lblLema.TabIndex = 2
        Me.lblLema.Text = "Ventas, inventario y tickets" & Global.Microsoft.VisualBasic.ChrW(13) & Global.Microsoft.VisualBasic.ChrW(10) & "en un solo lugar."
        '
        'lblTitulo
        '
        Me.lblTitulo.Font = New System.Drawing.Font("Segoe UI Semibold", 16!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblTitulo.ForeColor = System.Drawing.Color.FromArgb(CType(CType(17, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(39, Byte), Integer))
        Me.lblTitulo.Location = New System.Drawing.Point(372, 62)
        Me.lblTitulo.Name = "lblTitulo"
        Me.lblTitulo.Size = New System.Drawing.Size(340, 36)
        Me.lblTitulo.TabIndex = 3
        Me.lblTitulo.Text = "Iniciar sesión"
        '
        'lblSub
        '
        Me.lblSub.ForeColor = System.Drawing.Color.FromArgb(CType(CType(90, Byte), Integer), CType(CType(98, Byte), Integer), CType(CType(112, Byte), Integer))
        Me.lblSub.Location = New System.Drawing.Point(374, 100)
        Me.lblSub.Name = "lblSub"
        Me.lblSub.Size = New System.Drawing.Size(340, 20)
        Me.lblSub.TabIndex = 4
        Me.lblSub.Text = "Escribe tu usuario y tu contraseña."
        '
        'Label2
        '
        Me.Label2.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.Label2.Location = New System.Drawing.Point(374, 146)
        Me.Label2.Name = "Label2"
        Me.Label2.Size = New System.Drawing.Size(200, 18)
        Me.Label2.TabIndex = 5
        Me.Label2.Text = "Usuario"
        '
        'Txtnombre
        '
        Me.Txtnombre.Font = New System.Drawing.Font("Segoe UI", 13!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.Txtnombre.MaxLength = 60
        Me.Txtnombre.Location = New System.Drawing.Point(374, 168)
        Me.Txtnombre.Name = "Txtnombre"
        Me.Txtnombre.Size = New System.Drawing.Size(330, 27)
        Me.Txtnombre.TabIndex = 6
        '
        'Label3
        '
        Me.Label3.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.Label3.Location = New System.Drawing.Point(374, 214)
        Me.Label3.Name = "Label3"
        Me.Label3.Size = New System.Drawing.Size(200, 18)
        Me.Label3.TabIndex = 7
        Me.Label3.Text = "Contraseña"
        '
        'txtclave
        '
        Me.txtclave.Font = New System.Drawing.Font("Segoe UI", 13!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtclave.MaxLength = 100
        Me.txtclave.UseSystemPasswordChar = True
        Me.txtclave.Location = New System.Drawing.Point(374, 236)
        Me.txtclave.Name = "txtclave"
        Me.txtclave.Size = New System.Drawing.Size(330, 27)
        Me.txtclave.TabIndex = 8
        '
        'BtnIngresar
        '
        Me.BtnIngresar.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.BtnIngresar.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.BtnIngresar.UseVisualStyleBackColor = False
        Me.BtnIngresar.BackColor = System.Drawing.Color.FromArgb(CType(CType(37, Byte), Integer), CType(CType(99, Byte), Integer), CType(CType(235, Byte), Integer))
        Me.BtnIngresar.ForeColor = System.Drawing.Color.White
        Me.BtnIngresar.FlatAppearance.BorderSize = 0
        Me.BtnIngresar.Location = New System.Drawing.Point(374, 292)
        Me.BtnIngresar.Name = "BtnIngresar"
        Me.BtnIngresar.Size = New System.Drawing.Size(330, 42)
        Me.BtnIngresar.TabIndex = 9
        Me.BtnIngresar.Text = "Ingresar"
        '
        'lblEstado
        '
        Me.lblEstado.ForeColor = System.Drawing.Color.FromArgb(CType(CType(220, Byte), Integer), CType(CType(38, Byte), Integer), CType(CType(38, Byte), Integer))
        Me.lblEstado.Location = New System.Drawing.Point(374, 342)
        Me.lblEstado.Name = "lblEstado"
        Me.lblEstado.Size = New System.Drawing.Size(330, 38)
        Me.lblEstado.TabIndex = 10
        '
        'btnConexion
        '
        Me.btnConexion.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnConexion.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnConexion.UseVisualStyleBackColor = False
        Me.btnConexion.BackColor = System.Drawing.Color.White
        Me.btnConexion.ForeColor = System.Drawing.Color.FromArgb(CType(CType(31, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(55, Byte), Integer))
        Me.btnConexion.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.btnConexion.Location = New System.Drawing.Point(374, 390)
        Me.btnConexion.Name = "btnConexion"
        Me.btnConexion.Size = New System.Drawing.Size(170, 30)
        Me.btnConexion.TabIndex = 11
        Me.btnConexion.Text = "Configurar conexión"
        '
        'Login
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.BackColor = System.Drawing.Color.FromArgb(CType(CType(243, Byte), Integer), CType(CType(244, Byte), Integer), CType(CType(246, Byte), Integer))
        Me.ClientSize = New System.Drawing.Size(760, 440)
        Me.Controls.Add(Me.PanelMarca)
        Me.Controls.Add(Me.lblTitulo)
        Me.Controls.Add(Me.lblSub)
        Me.Controls.Add(Me.Label2)
        Me.Controls.Add(Me.Txtnombre)
        Me.Controls.Add(Me.Label3)
        Me.Controls.Add(Me.txtclave)
        Me.Controls.Add(Me.BtnIngresar)
        Me.Controls.Add(Me.lblEstado)
        Me.Controls.Add(Me.btnConexion)
        Me.Font = New System.Drawing.Font("Segoe UI", 9!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.ForeColor = System.Drawing.Color.FromArgb(CType(CType(17, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(39, Byte), Integer))
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle
        Me.MaximizeBox = False
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.BackColor = System.Drawing.Color.White
        Me.AcceptButton = Me.BtnIngresar
        Me.Name = "Login"
        Me.Text = "Iniciar sesión"
        Me.PanelMarca.ResumeLayout(False)
        Me.PanelMarca.PerformLayout()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub
    Friend WithEvents PanelMarca As System.Windows.Forms.Panel
    Friend WithEvents lblMarca As System.Windows.Forms.Label
    Friend WithEvents lblLema As System.Windows.Forms.Label
    Friend WithEvents lblTitulo As System.Windows.Forms.Label
    Friend WithEvents lblSub As System.Windows.Forms.Label
    Friend WithEvents Label2 As System.Windows.Forms.Label
    Friend WithEvents Txtnombre As System.Windows.Forms.TextBox
    Friend WithEvents Label3 As System.Windows.Forms.Label
    Friend WithEvents txtclave As System.Windows.Forms.TextBox
    Friend WithEvents BtnIngresar As System.Windows.Forms.Button
    Friend WithEvents lblEstado As System.Windows.Forms.Label
    Friend WithEvents btnConexion As System.Windows.Forms.Button
End Class
