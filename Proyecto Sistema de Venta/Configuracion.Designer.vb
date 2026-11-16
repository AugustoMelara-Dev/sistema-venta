<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class Configuracion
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
        Me.gbBd = New System.Windows.Forms.Panel()
        Me.lblTituloBd = New System.Windows.Forms.Label()
        Me.lblServidor = New System.Windows.Forms.Label()
        Me.txtServidor = New System.Windows.Forms.TextBox()
        Me.lblPuerto = New System.Windows.Forms.Label()
        Me.txtPuerto = New System.Windows.Forms.TextBox()
        Me.lblUsuarioBd = New System.Windows.Forms.Label()
        Me.txtUsuarioBd = New System.Windows.Forms.TextBox()
        Me.lblClaveBd = New System.Windows.Forms.Label()
        Me.txtClaveBd = New System.Windows.Forms.TextBox()
        Me.lblBase = New System.Windows.Forms.Label()
        Me.txtBase = New System.Windows.Forms.TextBox()
        Me.btnProbar = New System.Windows.Forms.Button()
        Me.lblBd = New System.Windows.Forms.Label()
        Me.gbNegocio = New System.Windows.Forms.Panel()
        Me.lblTituloNegocio = New System.Windows.Forms.Label()
        Me.lblNegocio = New System.Windows.Forms.Label()
        Me.txtNegocio = New System.Windows.Forms.TextBox()
        Me.lblDireccion = New System.Windows.Forms.Label()
        Me.txtDireccion = New System.Windows.Forms.TextBox()
        Me.lblTelefono = New System.Windows.Forms.Label()
        Me.txtTelefono = New System.Windows.Forms.TextBox()
        Me.lblRuc = New System.Windows.Forms.Label()
        Me.txtRuc = New System.Windows.Forms.TextBox()
        Me.lblMensaje = New System.Windows.Forms.Label()
        Me.txtMensaje = New System.Windows.Forms.TextBox()
        Me.lblMoneda = New System.Windows.Forms.Label()
        Me.txtMoneda = New System.Windows.Forms.TextBox()
        Me.lblImpuesto = New System.Windows.Forms.Label()
        Me.txtImpuesto = New System.Windows.Forms.TextBox()
        Me.lblDescuento = New System.Windows.Forms.Label()
        Me.txtDescuento = New System.Windows.Forms.TextBox()
        Me.gbImpresora = New System.Windows.Forms.Panel()
        Me.lblTituloImp = New System.Windows.Forms.Label()
        Me.lblImpresora = New System.Windows.Forms.Label()
        Me.cmbImpresora = New System.Windows.Forms.ComboBox()
        Me.lblModo = New System.Windows.Forms.Label()
        Me.cmbModo = New System.Windows.Forms.ComboBox()
        Me.lblPapel = New System.Windows.Forms.Label()
        Me.cmbPapel = New System.Windows.Forms.ComboBox()
        Me.chkCortar = New System.Windows.Forms.CheckBox()
        Me.chkCajon = New System.Windows.Forms.CheckBox()
        Me.btnPrueba = New System.Windows.Forms.Button()
        Me.btnVista = New System.Windows.Forms.Button()
        Me.btnCajon = New System.Windows.Forms.Button()
        Me.lblAyuda = New System.Windows.Forms.Label()
        Me.btnGuardar = New System.Windows.Forms.Button()
        Me.btnCerrar = New System.Windows.Forms.Button()
        Me.lblNota = New System.Windows.Forms.Label()
        Me.gbBd.SuspendLayout()
        Me.gbNegocio.SuspendLayout()
        Me.gbImpresora.SuspendLayout()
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
        Me.label8.Text = "Configuración"
        '
        'gbBd
        '
        Me.gbBd.Controls.Add(Me.lblTituloBd)
        Me.gbBd.Controls.Add(Me.lblServidor)
        Me.gbBd.Controls.Add(Me.txtServidor)
        Me.gbBd.Controls.Add(Me.lblPuerto)
        Me.gbBd.Controls.Add(Me.txtPuerto)
        Me.gbBd.Controls.Add(Me.lblUsuarioBd)
        Me.gbBd.Controls.Add(Me.txtUsuarioBd)
        Me.gbBd.Controls.Add(Me.lblClaveBd)
        Me.gbBd.Controls.Add(Me.txtClaveBd)
        Me.gbBd.Controls.Add(Me.lblBase)
        Me.gbBd.Controls.Add(Me.txtBase)
        Me.gbBd.Controls.Add(Me.btnProbar)
        Me.gbBd.Controls.Add(Me.lblBd)
        Me.gbBd.BackColor = System.Drawing.Color.White
        Me.gbBd.Tag = "tarjeta"
        Me.gbBd.Location = New System.Drawing.Point(24, 60)
        Me.gbBd.Name = "gbBd"
        Me.gbBd.Size = New System.Drawing.Size(528, 312)
        Me.gbBd.TabIndex = 1
        '
        'lblTituloBd
        '
        Me.lblTituloBd.Font = New System.Drawing.Font("Segoe UI Semibold", 10.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblTituloBd.ForeColor = System.Drawing.Color.FromArgb(CType(CType(17, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(39, Byte), Integer))
        Me.lblTituloBd.Location = New System.Drawing.Point(20, 14)
        Me.lblTituloBd.Name = "lblTituloBd"
        Me.lblTituloBd.Size = New System.Drawing.Size(400, 22)
        Me.lblTituloBd.TabIndex = 2
        Me.lblTituloBd.Text = "Base de datos MySQL"
        '
        'lblServidor
        '
        Me.lblServidor.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.lblServidor.Location = New System.Drawing.Point(20, 54)
        Me.lblServidor.Name = "lblServidor"
        Me.lblServidor.Size = New System.Drawing.Size(150, 18)
        Me.lblServidor.TabIndex = 3
        Me.lblServidor.Text = "Servidor"
        '
        'txtServidor
        '
        Me.txtServidor.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtServidor.MaxLength = 100
        Me.txtServidor.Location = New System.Drawing.Point(180, 50)
        Me.txtServidor.Name = "txtServidor"
        Me.txtServidor.Size = New System.Drawing.Size(328, 25)
        Me.txtServidor.TabIndex = 4
        '
        'lblPuerto
        '
        Me.lblPuerto.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.lblPuerto.Location = New System.Drawing.Point(20, 88)
        Me.lblPuerto.Name = "lblPuerto"
        Me.lblPuerto.Size = New System.Drawing.Size(150, 18)
        Me.lblPuerto.TabIndex = 5
        Me.lblPuerto.Text = "Puerto"
        '
        'txtPuerto
        '
        Me.txtPuerto.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtPuerto.MaxLength = 5
        Me.txtPuerto.Location = New System.Drawing.Point(180, 84)
        Me.txtPuerto.Name = "txtPuerto"
        Me.txtPuerto.Size = New System.Drawing.Size(90, 25)
        Me.txtPuerto.TabIndex = 6
        '
        'lblUsuarioBd
        '
        Me.lblUsuarioBd.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.lblUsuarioBd.Location = New System.Drawing.Point(20, 122)
        Me.lblUsuarioBd.Name = "lblUsuarioBd"
        Me.lblUsuarioBd.Size = New System.Drawing.Size(150, 18)
        Me.lblUsuarioBd.TabIndex = 7
        Me.lblUsuarioBd.Text = "Usuario de MySQL"
        '
        'txtUsuarioBd
        '
        Me.txtUsuarioBd.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtUsuarioBd.MaxLength = 60
        Me.txtUsuarioBd.Location = New System.Drawing.Point(180, 118)
        Me.txtUsuarioBd.Name = "txtUsuarioBd"
        Me.txtUsuarioBd.Size = New System.Drawing.Size(328, 25)
        Me.txtUsuarioBd.TabIndex = 8
        '
        'lblClaveBd
        '
        Me.lblClaveBd.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.lblClaveBd.Location = New System.Drawing.Point(20, 156)
        Me.lblClaveBd.Name = "lblClaveBd"
        Me.lblClaveBd.Size = New System.Drawing.Size(150, 18)
        Me.lblClaveBd.TabIndex = 9
        Me.lblClaveBd.Text = "Clave de MySQL"
        '
        'txtClaveBd
        '
        Me.txtClaveBd.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtClaveBd.MaxLength = 100
        Me.txtClaveBd.UseSystemPasswordChar = True
        Me.txtClaveBd.Location = New System.Drawing.Point(180, 152)
        Me.txtClaveBd.Name = "txtClaveBd"
        Me.txtClaveBd.Size = New System.Drawing.Size(328, 25)
        Me.txtClaveBd.TabIndex = 10
        '
        'lblBase
        '
        Me.lblBase.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.lblBase.Location = New System.Drawing.Point(20, 190)
        Me.lblBase.Name = "lblBase"
        Me.lblBase.Size = New System.Drawing.Size(150, 18)
        Me.lblBase.TabIndex = 11
        Me.lblBase.Text = "Nombre de la base"
        '
        'txtBase
        '
        Me.txtBase.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtBase.MaxLength = 60
        Me.txtBase.Location = New System.Drawing.Point(180, 186)
        Me.txtBase.Name = "txtBase"
        Me.txtBase.Size = New System.Drawing.Size(328, 25)
        Me.txtBase.TabIndex = 12
        '
        'btnProbar
        '
        Me.btnProbar.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnProbar.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnProbar.UseVisualStyleBackColor = False
        Me.btnProbar.BackColor = System.Drawing.Color.White
        Me.btnProbar.ForeColor = System.Drawing.Color.FromArgb(CType(CType(31, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(55, Byte), Integer))
        Me.btnProbar.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.btnProbar.Location = New System.Drawing.Point(180, 224)
        Me.btnProbar.Name = "btnProbar"
        Me.btnProbar.Size = New System.Drawing.Size(328, 34)
        Me.btnProbar.TabIndex = 13
        Me.btnProbar.Text = "Probar conexión y crear la base"
        '
        'lblBd
        '
        Me.lblBd.ForeColor = System.Drawing.Color.FromArgb(CType(CType(107, Byte), Integer), CType(CType(114, Byte), Integer), CType(CType(128, Byte), Integer))
        Me.lblBd.Location = New System.Drawing.Point(20, 268)
        Me.lblBd.Name = "lblBd"
        Me.lblBd.Size = New System.Drawing.Size(488, 36)
        Me.lblBd.TabIndex = 14
        Me.lblBd.Text = "Con XAMPP: servidor localhost, puerto 3306, usuario root y clave vacía."
        '
        'gbNegocio
        '
        Me.gbNegocio.Controls.Add(Me.lblTituloNegocio)
        Me.gbNegocio.Controls.Add(Me.lblNegocio)
        Me.gbNegocio.Controls.Add(Me.txtNegocio)
        Me.gbNegocio.Controls.Add(Me.lblDireccion)
        Me.gbNegocio.Controls.Add(Me.txtDireccion)
        Me.gbNegocio.Controls.Add(Me.lblTelefono)
        Me.gbNegocio.Controls.Add(Me.txtTelefono)
        Me.gbNegocio.Controls.Add(Me.lblRuc)
        Me.gbNegocio.Controls.Add(Me.txtRuc)
        Me.gbNegocio.Controls.Add(Me.lblMensaje)
        Me.gbNegocio.Controls.Add(Me.txtMensaje)
        Me.gbNegocio.Controls.Add(Me.lblMoneda)
        Me.gbNegocio.Controls.Add(Me.txtMoneda)
        Me.gbNegocio.Controls.Add(Me.lblImpuesto)
        Me.gbNegocio.Controls.Add(Me.txtImpuesto)
        Me.gbNegocio.Controls.Add(Me.lblDescuento)
        Me.gbNegocio.Controls.Add(Me.txtDescuento)
        Me.gbNegocio.BackColor = System.Drawing.Color.White
        Me.gbNegocio.Tag = "tarjeta"
        Me.gbNegocio.Location = New System.Drawing.Point(568, 60)
        Me.gbNegocio.Name = "gbNegocio"
        Me.gbNegocio.Size = New System.Drawing.Size(528, 312)
        Me.gbNegocio.TabIndex = 15
        '
        'lblTituloNegocio
        '
        Me.lblTituloNegocio.Font = New System.Drawing.Font("Segoe UI Semibold", 10.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblTituloNegocio.ForeColor = System.Drawing.Color.FromArgb(CType(CType(17, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(39, Byte), Integer))
        Me.lblTituloNegocio.Location = New System.Drawing.Point(20, 14)
        Me.lblTituloNegocio.Name = "lblTituloNegocio"
        Me.lblTituloNegocio.Size = New System.Drawing.Size(480, 22)
        Me.lblTituloNegocio.TabIndex = 16
        Me.lblTituloNegocio.Text = "Negocio y venta (lo que sale en el ticket)"
        '
        'lblNegocio
        '
        Me.lblNegocio.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.lblNegocio.Location = New System.Drawing.Point(20, 54)
        Me.lblNegocio.Name = "lblNegocio"
        Me.lblNegocio.Size = New System.Drawing.Size(150, 18)
        Me.lblNegocio.TabIndex = 17
        Me.lblNegocio.Text = "Nombre del negocio"
        '
        'txtNegocio
        '
        Me.txtNegocio.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtNegocio.MaxLength = 60
        Me.txtNegocio.Location = New System.Drawing.Point(180, 50)
        Me.txtNegocio.Name = "txtNegocio"
        Me.txtNegocio.Size = New System.Drawing.Size(328, 25)
        Me.txtNegocio.TabIndex = 18
        '
        'lblDireccion
        '
        Me.lblDireccion.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.lblDireccion.Location = New System.Drawing.Point(20, 85)
        Me.lblDireccion.Name = "lblDireccion"
        Me.lblDireccion.Size = New System.Drawing.Size(150, 18)
        Me.lblDireccion.TabIndex = 19
        Me.lblDireccion.Text = "Dirección"
        '
        'txtDireccion
        '
        Me.txtDireccion.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtDireccion.MaxLength = 120
        Me.txtDireccion.Location = New System.Drawing.Point(180, 81)
        Me.txtDireccion.Name = "txtDireccion"
        Me.txtDireccion.Size = New System.Drawing.Size(328, 25)
        Me.txtDireccion.TabIndex = 20
        '
        'lblTelefono
        '
        Me.lblTelefono.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.lblTelefono.Location = New System.Drawing.Point(20, 116)
        Me.lblTelefono.Name = "lblTelefono"
        Me.lblTelefono.Size = New System.Drawing.Size(150, 18)
        Me.lblTelefono.TabIndex = 21
        Me.lblTelefono.Text = "Teléfono"
        '
        'txtTelefono
        '
        Me.txtTelefono.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtTelefono.MaxLength = 40
        Me.txtTelefono.Location = New System.Drawing.Point(180, 112)
        Me.txtTelefono.Name = "txtTelefono"
        Me.txtTelefono.Size = New System.Drawing.Size(328, 25)
        Me.txtTelefono.TabIndex = 22
        '
        'lblRuc
        '
        Me.lblRuc.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.lblRuc.Location = New System.Drawing.Point(20, 147)
        Me.lblRuc.Name = "lblRuc"
        Me.lblRuc.Size = New System.Drawing.Size(150, 18)
        Me.lblRuc.TabIndex = 23
        Me.lblRuc.Text = "RUC del negocio"
        '
        'txtRuc
        '
        Me.txtRuc.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtRuc.MaxLength = 30
        Me.txtRuc.Location = New System.Drawing.Point(180, 143)
        Me.txtRuc.Name = "txtRuc"
        Me.txtRuc.Size = New System.Drawing.Size(328, 25)
        Me.txtRuc.TabIndex = 24
        '
        'lblMensaje
        '
        Me.lblMensaje.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.lblMensaje.Location = New System.Drawing.Point(20, 178)
        Me.lblMensaje.Name = "lblMensaje"
        Me.lblMensaje.Size = New System.Drawing.Size(150, 18)
        Me.lblMensaje.TabIndex = 25
        Me.lblMensaje.Text = "Mensaje al pie"
        '
        'txtMensaje
        '
        Me.txtMensaje.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtMensaje.MaxLength = 120
        Me.txtMensaje.Location = New System.Drawing.Point(180, 174)
        Me.txtMensaje.Name = "txtMensaje"
        Me.txtMensaje.Size = New System.Drawing.Size(328, 25)
        Me.txtMensaje.TabIndex = 26
        '
        'lblMoneda
        '
        Me.lblMoneda.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.lblMoneda.Location = New System.Drawing.Point(20, 209)
        Me.lblMoneda.Name = "lblMoneda"
        Me.lblMoneda.Size = New System.Drawing.Size(150, 18)
        Me.lblMoneda.TabIndex = 27
        Me.lblMoneda.Text = "Símbolo de moneda"
        '
        'txtMoneda
        '
        Me.txtMoneda.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtMoneda.MaxLength = 5
        Me.txtMoneda.Location = New System.Drawing.Point(180, 205)
        Me.txtMoneda.Name = "txtMoneda"
        Me.txtMoneda.Size = New System.Drawing.Size(90, 25)
        Me.txtMoneda.TabIndex = 28
        '
        'lblImpuesto
        '
        Me.lblImpuesto.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.lblImpuesto.Location = New System.Drawing.Point(20, 240)
        Me.lblImpuesto.Name = "lblImpuesto"
        Me.lblImpuesto.Size = New System.Drawing.Size(150, 18)
        Me.lblImpuesto.TabIndex = 29
        Me.lblImpuesto.Text = "Impuesto %"
        '
        'txtImpuesto
        '
        Me.txtImpuesto.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtImpuesto.MaxLength = 6
        Me.txtImpuesto.Location = New System.Drawing.Point(180, 236)
        Me.txtImpuesto.Name = "txtImpuesto"
        Me.txtImpuesto.Size = New System.Drawing.Size(90, 25)
        Me.txtImpuesto.TabIndex = 30
        '
        'lblDescuento
        '
        Me.lblDescuento.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.lblDescuento.Location = New System.Drawing.Point(20, 271)
        Me.lblDescuento.Name = "lblDescuento"
        Me.lblDescuento.Size = New System.Drawing.Size(150, 18)
        Me.lblDescuento.TabIndex = 31
        Me.lblDescuento.Text = "Descuento opcional %"
        '
        'txtDescuento
        '
        Me.txtDescuento.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtDescuento.MaxLength = 6
        Me.txtDescuento.Location = New System.Drawing.Point(180, 267)
        Me.txtDescuento.Name = "txtDescuento"
        Me.txtDescuento.Size = New System.Drawing.Size(90, 25)
        Me.txtDescuento.TabIndex = 32
        '
        'gbImpresora
        '
        Me.gbImpresora.Controls.Add(Me.lblTituloImp)
        Me.gbImpresora.Controls.Add(Me.lblImpresora)
        Me.gbImpresora.Controls.Add(Me.cmbImpresora)
        Me.gbImpresora.Controls.Add(Me.lblModo)
        Me.gbImpresora.Controls.Add(Me.cmbModo)
        Me.gbImpresora.Controls.Add(Me.lblPapel)
        Me.gbImpresora.Controls.Add(Me.cmbPapel)
        Me.gbImpresora.Controls.Add(Me.chkCortar)
        Me.gbImpresora.Controls.Add(Me.chkCajon)
        Me.gbImpresora.Controls.Add(Me.btnPrueba)
        Me.gbImpresora.Controls.Add(Me.btnVista)
        Me.gbImpresora.Controls.Add(Me.btnCajon)
        Me.gbImpresora.Controls.Add(Me.lblAyuda)
        Me.gbImpresora.BackColor = System.Drawing.Color.White
        Me.gbImpresora.Tag = "tarjeta"
        Me.gbImpresora.Location = New System.Drawing.Point(24, 388)
        Me.gbImpresora.Name = "gbImpresora"
        Me.gbImpresora.Size = New System.Drawing.Size(1072, 196)
        Me.gbImpresora.TabIndex = 33
        '
        'lblTituloImp
        '
        Me.lblTituloImp.Font = New System.Drawing.Font("Segoe UI Semibold", 10.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblTituloImp.ForeColor = System.Drawing.Color.FromArgb(CType(CType(17, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(39, Byte), Integer))
        Me.lblTituloImp.Location = New System.Drawing.Point(20, 14)
        Me.lblTituloImp.Name = "lblTituloImp"
        Me.lblTituloImp.Size = New System.Drawing.Size(400, 22)
        Me.lblTituloImp.TabIndex = 34
        Me.lblTituloImp.Text = "Impresora de tickets"
        '
        'lblImpresora
        '
        Me.lblImpresora.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.lblImpresora.Location = New System.Drawing.Point(20, 54)
        Me.lblImpresora.Name = "lblImpresora"
        Me.lblImpresora.Size = New System.Drawing.Size(150, 18)
        Me.lblImpresora.TabIndex = 35
        Me.lblImpresora.Text = "Impresora"
        '
        'cmbImpresora
        '
        Me.cmbImpresora.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.cmbImpresora.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cmbImpresora.FormattingEnabled = True
        Me.cmbImpresora.Location = New System.Drawing.Point(180, 50)
        Me.cmbImpresora.Name = "cmbImpresora"
        Me.cmbImpresora.Size = New System.Drawing.Size(328, 25)
        Me.cmbImpresora.TabIndex = 36
        '
        'lblModo
        '
        Me.lblModo.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.lblModo.Location = New System.Drawing.Point(20, 88)
        Me.lblModo.Name = "lblModo"
        Me.lblModo.Size = New System.Drawing.Size(150, 18)
        Me.lblModo.TabIndex = 37
        Me.lblModo.Text = "Forma de imprimir"
        '
        'cmbModo
        '
        Me.cmbModo.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.cmbModo.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cmbModo.FormattingEnabled = True
        Me.cmbModo.Items.AddRange(New Object() {"Térmica directa (ESC/POS)", "Controlador de Windows"})
        Me.cmbModo.Location = New System.Drawing.Point(180, 84)
        Me.cmbModo.Name = "cmbModo"
        Me.cmbModo.Size = New System.Drawing.Size(328, 25)
        Me.cmbModo.TabIndex = 38
        '
        'lblPapel
        '
        Me.lblPapel.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.lblPapel.Location = New System.Drawing.Point(20, 122)
        Me.lblPapel.Name = "lblPapel"
        Me.lblPapel.Size = New System.Drawing.Size(150, 18)
        Me.lblPapel.TabIndex = 39
        Me.lblPapel.Text = "Ancho del papel"
        '
        'cmbPapel
        '
        Me.cmbPapel.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.cmbPapel.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cmbPapel.FormattingEnabled = True
        Me.cmbPapel.Items.AddRange(New Object() {"80 mm", "58 mm"})
        Me.cmbPapel.Location = New System.Drawing.Point(180, 118)
        Me.cmbPapel.Name = "cmbPapel"
        Me.cmbPapel.Size = New System.Drawing.Size(120, 25)
        Me.cmbPapel.TabIndex = 40
        '
        'chkCortar
        '
        Me.chkCortar.ForeColor = System.Drawing.Color.FromArgb(CType(CType(17, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(39, Byte), Integer))
        Me.chkCortar.UseVisualStyleBackColor = True
        Me.chkCortar.Location = New System.Drawing.Point(564, 50)
        Me.chkCortar.Name = "chkCortar"
        Me.chkCortar.Size = New System.Drawing.Size(480, 22)
        Me.chkCortar.TabIndex = 41
        Me.chkCortar.Text = "Cortar el papel al terminar (si tiene cuchilla)"
        '
        'chkCajon
        '
        Me.chkCajon.ForeColor = System.Drawing.Color.FromArgb(CType(CType(17, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(39, Byte), Integer))
        Me.chkCajon.UseVisualStyleBackColor = True
        Me.chkCajon.Location = New System.Drawing.Point(564, 78)
        Me.chkCajon.Name = "chkCajon"
        Me.chkCajon.Size = New System.Drawing.Size(480, 22)
        Me.chkCajon.TabIndex = 42
        Me.chkCajon.Text = "Abrir el cajón de dinero al cobrar"
        '
        'btnPrueba
        '
        Me.btnPrueba.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnPrueba.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnPrueba.UseVisualStyleBackColor = False
        Me.btnPrueba.BackColor = System.Drawing.Color.White
        Me.btnPrueba.ForeColor = System.Drawing.Color.FromArgb(CType(CType(31, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(55, Byte), Integer))
        Me.btnPrueba.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.btnPrueba.Location = New System.Drawing.Point(564, 112)
        Me.btnPrueba.Name = "btnPrueba"
        Me.btnPrueba.Size = New System.Drawing.Size(156, 34)
        Me.btnPrueba.TabIndex = 43
        Me.btnPrueba.Text = "Imprimir prueba"
        '
        'btnVista
        '
        Me.btnVista.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnVista.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnVista.UseVisualStyleBackColor = False
        Me.btnVista.BackColor = System.Drawing.Color.White
        Me.btnVista.ForeColor = System.Drawing.Color.FromArgb(CType(CType(31, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(55, Byte), Integer))
        Me.btnVista.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.btnVista.Location = New System.Drawing.Point(728, 112)
        Me.btnVista.Name = "btnVista"
        Me.btnVista.Size = New System.Drawing.Size(156, 34)
        Me.btnVista.TabIndex = 44
        Me.btnVista.Text = "Ver en pantalla"
        '
        'btnCajon
        '
        Me.btnCajon.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnCajon.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnCajon.UseVisualStyleBackColor = False
        Me.btnCajon.BackColor = System.Drawing.Color.White
        Me.btnCajon.ForeColor = System.Drawing.Color.FromArgb(CType(CType(31, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(55, Byte), Integer))
        Me.btnCajon.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.btnCajon.Location = New System.Drawing.Point(892, 112)
        Me.btnCajon.Name = "btnCajon"
        Me.btnCajon.Size = New System.Drawing.Size(156, 34)
        Me.btnCajon.TabIndex = 45
        Me.btnCajon.Text = "Abrir cajón"
        '
        'lblAyuda
        '
        Me.lblAyuda.ForeColor = System.Drawing.Color.FromArgb(CType(CType(107, Byte), Integer), CType(CType(114, Byte), Integer), CType(CType(128, Byte), Integer))
        Me.lblAyuda.Location = New System.Drawing.Point(20, 156)
        Me.lblAyuda.Name = "lblAyuda"
        Me.lblAyuda.Size = New System.Drawing.Size(1032, 34)
        Me.lblAyuda.TabIndex = 46
        Me.lblAyuda.Text = "Ayuda"
        '
        'btnGuardar
        '
        Me.btnGuardar.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnGuardar.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnGuardar.UseVisualStyleBackColor = False
        Me.btnGuardar.BackColor = System.Drawing.Color.FromArgb(CType(CType(37, Byte), Integer), CType(CType(99, Byte), Integer), CType(CType(235, Byte), Integer))
        Me.btnGuardar.ForeColor = System.Drawing.Color.White
        Me.btnGuardar.FlatAppearance.BorderSize = 0
        Me.btnGuardar.Location = New System.Drawing.Point(24, 598)
        Me.btnGuardar.Name = "btnGuardar"
        Me.btnGuardar.Size = New System.Drawing.Size(220, 40)
        Me.btnGuardar.TabIndex = 47
        Me.btnGuardar.Text = "Guardar configuración"
        '
        'btnCerrar
        '
        Me.btnCerrar.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnCerrar.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnCerrar.UseVisualStyleBackColor = False
        Me.btnCerrar.BackColor = System.Drawing.Color.White
        Me.btnCerrar.ForeColor = System.Drawing.Color.FromArgb(CType(CType(31, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(55, Byte), Integer))
        Me.btnCerrar.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.btnCerrar.Location = New System.Drawing.Point(252, 598)
        Me.btnCerrar.Name = "btnCerrar"
        Me.btnCerrar.Size = New System.Drawing.Size(120, 40)
        Me.btnCerrar.TabIndex = 48
        Me.btnCerrar.Text = "Cerrar"
        '
        'lblNota
        '
        Me.lblNota.ForeColor = System.Drawing.Color.FromArgb(CType(CType(107, Byte), Integer), CType(CType(114, Byte), Integer), CType(CType(128, Byte), Integer))
        Me.lblNota.Location = New System.Drawing.Point(390, 598)
        Me.lblNota.Name = "lblNota"
        Me.lblNota.Size = New System.Drawing.Size(706, 40)
        Me.lblNota.TabIndex = 49
        Me.lblNota.Text = "La configuración se guarda en esta computadora."
        '
        'Configuracion
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.BackColor = System.Drawing.Color.FromArgb(CType(CType(243, Byte), Integer), CType(CType(244, Byte), Integer), CType(CType(246, Byte), Integer))
        Me.ClientSize = New System.Drawing.Size(1120, 650)
        Me.Controls.Add(Me.label8)
        Me.Controls.Add(Me.gbBd)
        Me.Controls.Add(Me.gbNegocio)
        Me.Controls.Add(Me.gbImpresora)
        Me.Controls.Add(Me.btnGuardar)
        Me.Controls.Add(Me.btnCerrar)
        Me.Controls.Add(Me.lblNota)
        Me.Font = New System.Drawing.Font("Segoe UI", 9!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.ForeColor = System.Drawing.Color.FromArgb(CType(CType(17, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(39, Byte), Integer))
        Me.AutoScroll = True
        Me.Name = "Configuracion"
        Me.Text = "Configuración"
        Me.gbBd.ResumeLayout(False)
        Me.gbBd.PerformLayout()
        Me.gbNegocio.ResumeLayout(False)
        Me.gbNegocio.PerformLayout()
        Me.gbImpresora.ResumeLayout(False)
        Me.gbImpresora.PerformLayout()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub
    Friend WithEvents label8 As System.Windows.Forms.Label
    Friend WithEvents gbBd As System.Windows.Forms.Panel
    Friend WithEvents lblTituloBd As System.Windows.Forms.Label
    Friend WithEvents lblServidor As System.Windows.Forms.Label
    Friend WithEvents txtServidor As System.Windows.Forms.TextBox
    Friend WithEvents lblPuerto As System.Windows.Forms.Label
    Friend WithEvents txtPuerto As System.Windows.Forms.TextBox
    Friend WithEvents lblUsuarioBd As System.Windows.Forms.Label
    Friend WithEvents txtUsuarioBd As System.Windows.Forms.TextBox
    Friend WithEvents lblClaveBd As System.Windows.Forms.Label
    Friend WithEvents txtClaveBd As System.Windows.Forms.TextBox
    Friend WithEvents lblBase As System.Windows.Forms.Label
    Friend WithEvents txtBase As System.Windows.Forms.TextBox
    Friend WithEvents btnProbar As System.Windows.Forms.Button
    Friend WithEvents lblBd As System.Windows.Forms.Label
    Friend WithEvents gbNegocio As System.Windows.Forms.Panel
    Friend WithEvents lblTituloNegocio As System.Windows.Forms.Label
    Friend WithEvents lblNegocio As System.Windows.Forms.Label
    Friend WithEvents txtNegocio As System.Windows.Forms.TextBox
    Friend WithEvents lblDireccion As System.Windows.Forms.Label
    Friend WithEvents txtDireccion As System.Windows.Forms.TextBox
    Friend WithEvents lblTelefono As System.Windows.Forms.Label
    Friend WithEvents txtTelefono As System.Windows.Forms.TextBox
    Friend WithEvents lblRuc As System.Windows.Forms.Label
    Friend WithEvents txtRuc As System.Windows.Forms.TextBox
    Friend WithEvents lblMensaje As System.Windows.Forms.Label
    Friend WithEvents txtMensaje As System.Windows.Forms.TextBox
    Friend WithEvents lblMoneda As System.Windows.Forms.Label
    Friend WithEvents txtMoneda As System.Windows.Forms.TextBox
    Friend WithEvents lblImpuesto As System.Windows.Forms.Label
    Friend WithEvents txtImpuesto As System.Windows.Forms.TextBox
    Friend WithEvents lblDescuento As System.Windows.Forms.Label
    Friend WithEvents txtDescuento As System.Windows.Forms.TextBox
    Friend WithEvents gbImpresora As System.Windows.Forms.Panel
    Friend WithEvents lblTituloImp As System.Windows.Forms.Label
    Friend WithEvents lblImpresora As System.Windows.Forms.Label
    Friend WithEvents cmbImpresora As System.Windows.Forms.ComboBox
    Friend WithEvents lblModo As System.Windows.Forms.Label
    Friend WithEvents cmbModo As System.Windows.Forms.ComboBox
    Friend WithEvents lblPapel As System.Windows.Forms.Label
    Friend WithEvents cmbPapel As System.Windows.Forms.ComboBox
    Friend WithEvents chkCortar As System.Windows.Forms.CheckBox
    Friend WithEvents chkCajon As System.Windows.Forms.CheckBox
    Friend WithEvents btnPrueba As System.Windows.Forms.Button
    Friend WithEvents btnVista As System.Windows.Forms.Button
    Friend WithEvents btnCajon As System.Windows.Forms.Button
    Friend WithEvents lblAyuda As System.Windows.Forms.Label
    Friend WithEvents btnGuardar As System.Windows.Forms.Button
    Friend WithEvents btnCerrar As System.Windows.Forms.Button
    Friend WithEvents lblNota As System.Windows.Forms.Label
End Class
