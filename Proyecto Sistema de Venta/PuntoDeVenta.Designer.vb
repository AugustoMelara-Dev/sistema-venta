<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class PuntoDeVenta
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
        Me.components = New System.ComponentModel.Container()
        Me.label8 = New System.Windows.Forms.Label()
        Me.lblFactura = New System.Windows.Forms.Label()
        Me.GroupBox3 = New System.Windows.Forms.Panel()
        Me.Label12 = New System.Windows.Forms.Label()
        Me.TxtCodigoP = New System.Windows.Forms.TextBox()
        Me.Label10 = New System.Windows.Forms.Label()
        Me.TxtCantidadP = New System.Windows.Forms.TextBox()
        Me.btnAgregar = New System.Windows.Forms.Button()
        Me.BtnBuscarP = New System.Windows.Forms.Button()
        Me.lblProducto = New System.Windows.Forms.Label()
        Me.PanelCarrito = New System.Windows.Forms.Panel()
        Me.DataGridView1 = New System.Windows.Forms.DataGridView()
        Me.btneliminar = New System.Windows.Forms.Button()
        Me.buttonNuevo = New System.Windows.Forms.Button()
        Me.GroupBox1 = New System.Windows.Forms.Panel()
        Me.Label1 = New System.Windows.Forms.Label()
        Me.TxtCodigoDC = New System.Windows.Forms.TextBox()
        Me.BtnBuscar = New System.Windows.Forms.Button()
        Me.Label4 = New System.Windows.Forms.Label()
        Me.TxtNombreDC = New System.Windows.Forms.TextBox()
        Me.Label3 = New System.Windows.Forms.Label()
        Me.TxtRucDC = New System.Windows.Forms.TextBox()
        Me.Label2 = New System.Windows.Forms.Label()
        Me.TxtDniDC = New System.Windows.Forms.TextBox()
        Me.Label15 = New System.Windows.Forms.Label()
        Me.txtcajero = New System.Windows.Forms.TextBox()
        Me.PanelTotales = New System.Windows.Forms.Panel()
        Me.Label16 = New System.Windows.Forms.Label()
        Me.TxtSubTotal = New System.Windows.Forms.TextBox()
        Me.CheckBox1 = New System.Windows.Forms.CheckBox()
        Me.TxtDescuento = New System.Windows.Forms.TextBox()
        Me.LabelImpuesto = New System.Windows.Forms.Label()
        Me.TxtImpuesto = New System.Windows.Forms.TextBox()
        Me.LineaTotal = New System.Windows.Forms.Panel()
        Me.Label14 = New System.Windows.Forms.Label()
        Me.TxtTotal = New System.Windows.Forms.TextBox()
        Me.LineaPago = New System.Windows.Forms.Panel()
        Me.Label17 = New System.Windows.Forms.Label()
        Me.txtr = New System.Windows.Forms.TextBox()
        Me.Label18 = New System.Windows.Forms.Label()
        Me.txtcambio = New System.Windows.Forms.TextBox()
        Me.chkImprimir = New System.Windows.Forms.CheckBox()
        Me.btnCobrar = New System.Windows.Forms.Button()
        Me.btnimprimirticket = New System.Windows.Forms.Button()
        Me.btnVistaPrevia = New System.Windows.Forms.Button()
        Me.lblEstado = New System.Windows.Forms.Label()
        Me.Timer1 = New System.Windows.Forms.Timer(Me.components)
        Me.GroupBox3.SuspendLayout()
        Me.PanelCarrito.SuspendLayout()
        Me.GroupBox1.SuspendLayout()
        Me.PanelTotales.SuspendLayout()
        Me.LineaTotal.SuspendLayout()
        Me.LineaPago.SuspendLayout()
        CType(Me.DataGridView1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'label8
        '
        Me.label8.Font = New System.Drawing.Font("Segoe UI Semibold", 16!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.label8.ForeColor = System.Drawing.Color.FromArgb(CType(CType(17, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(39, Byte), Integer))
        Me.label8.Location = New System.Drawing.Point(24, 16)
        Me.label8.Name = "label8"
        Me.label8.Size = New System.Drawing.Size(300, 34)
        Me.label8.TabIndex = 0
        Me.label8.Text = "Ventas"
        '
        'lblFactura
        '
        Me.lblFactura.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.lblFactura.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblFactura.ForeColor = System.Drawing.Color.FromArgb(CType(CType(90, Byte), Integer), CType(CType(98, Byte), Integer), CType(CType(112, Byte), Integer))
        Me.lblFactura.TextAlign = System.Drawing.ContentAlignment.MiddleRight
        Me.lblFactura.Location = New System.Drawing.Point(796, 22)
        Me.lblFactura.Name = "lblFactura"
        Me.lblFactura.Size = New System.Drawing.Size(300, 24)
        Me.lblFactura.TabIndex = 1
        Me.lblFactura.Text = "Ticket N° 000001"
        '
        'GroupBox3
        '
        Me.GroupBox3.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.GroupBox3.Controls.Add(Me.Label12)
        Me.GroupBox3.Controls.Add(Me.TxtCodigoP)
        Me.GroupBox3.Controls.Add(Me.Label10)
        Me.GroupBox3.Controls.Add(Me.TxtCantidadP)
        Me.GroupBox3.Controls.Add(Me.btnAgregar)
        Me.GroupBox3.Controls.Add(Me.BtnBuscarP)
        Me.GroupBox3.Controls.Add(Me.lblProducto)
        Me.GroupBox3.BackColor = System.Drawing.Color.White
        Me.GroupBox3.Tag = "tarjeta"
        Me.GroupBox3.Location = New System.Drawing.Point(24, 60)
        Me.GroupBox3.Name = "GroupBox3"
        Me.GroupBox3.Size = New System.Drawing.Size(756, 98)
        Me.GroupBox3.TabIndex = 2
        '
        'Label12
        '
        Me.Label12.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.Label12.Location = New System.Drawing.Point(16, 12)
        Me.Label12.Name = "Label12"
        Me.Label12.Size = New System.Drawing.Size(330, 18)
        Me.Label12.TabIndex = 3
        Me.Label12.Text = "Código, código de barras o nombre"
        '
        'TxtCodigoP
        '
        Me.TxtCodigoP.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.TxtCodigoP.Font = New System.Drawing.Font("Segoe UI", 13!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.TxtCodigoP.MaxLength = 80
        Me.TxtCodigoP.Location = New System.Drawing.Point(16, 33)
        Me.TxtCodigoP.Name = "TxtCodigoP"
        Me.TxtCodigoP.Size = New System.Drawing.Size(360, 31)
        Me.TxtCodigoP.TabIndex = 4
        '
        'Label10
        '
        Me.Label10.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.Label10.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.Label10.Location = New System.Drawing.Point(388, 12)
        Me.Label10.Name = "Label10"
        Me.Label10.Size = New System.Drawing.Size(80, 18)
        Me.Label10.TabIndex = 5
        Me.Label10.Text = "Cantidad"
        '
        'TxtCantidadP
        '
        Me.TxtCantidadP.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.TxtCantidadP.Font = New System.Drawing.Font("Segoe UI", 13!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.TxtCantidadP.MaxLength = 5
        Me.TxtCantidadP.TextAlign = System.Windows.Forms.HorizontalAlignment.Center
        Me.TxtCantidadP.Location = New System.Drawing.Point(388, 33)
        Me.TxtCantidadP.Name = "TxtCantidadP"
        Me.TxtCantidadP.Size = New System.Drawing.Size(70, 31)
        Me.TxtCantidadP.TabIndex = 6
        Me.TxtCantidadP.Text = "1"
        '
        'btnAgregar
        '
        Me.btnAgregar.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.btnAgregar.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnAgregar.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnAgregar.UseVisualStyleBackColor = False
        Me.btnAgregar.BackColor = System.Drawing.Color.White
        Me.btnAgregar.ForeColor = System.Drawing.Color.FromArgb(CType(CType(31, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(55, Byte), Integer))
        Me.btnAgregar.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.btnAgregar.FlatAppearance.BorderSize = 1
        Me.btnAgregar.Location = New System.Drawing.Point(470, 32)
        Me.btnAgregar.Name = "btnAgregar"
        Me.btnAgregar.Size = New System.Drawing.Size(120, 33)
        Me.btnAgregar.TabIndex = 7
        Me.btnAgregar.Text = "Agregar"
        '
        'BtnBuscarP
        '
        Me.BtnBuscarP.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.BtnBuscarP.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.BtnBuscarP.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.BtnBuscarP.UseVisualStyleBackColor = False
        Me.BtnBuscarP.BackColor = System.Drawing.Color.White
        Me.BtnBuscarP.ForeColor = System.Drawing.Color.FromArgb(CType(CType(31, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(55, Byte), Integer))
        Me.BtnBuscarP.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.BtnBuscarP.Location = New System.Drawing.Point(598, 32)
        Me.BtnBuscarP.Name = "BtnBuscarP"
        Me.BtnBuscarP.Size = New System.Drawing.Size(142, 33)
        Me.BtnBuscarP.TabIndex = 8
        Me.BtnBuscarP.Text = "Buscar (F2)"
        '
        'lblProducto
        '
        Me.lblProducto.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.lblProducto.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblProducto.ForeColor = System.Drawing.Color.FromArgb(CType(CType(90, Byte), Integer), CType(CType(98, Byte), Integer), CType(CType(112, Byte), Integer))
        Me.lblProducto.Location = New System.Drawing.Point(16, 70)
        Me.lblProducto.Name = "lblProducto"
        Me.lblProducto.Size = New System.Drawing.Size(724, 20)
        Me.lblProducto.TabIndex = 9
        Me.lblProducto.Text = "Listo para escanear."
        '
        'PanelCarrito
        '
        Me.PanelCarrito.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.PanelCarrito.Controls.Add(Me.DataGridView1)
        Me.PanelCarrito.BackColor = System.Drawing.Color.White
        Me.PanelCarrito.Tag = "tarjeta"
        Me.PanelCarrito.Location = New System.Drawing.Point(24, 170)
        Me.PanelCarrito.Name = "PanelCarrito"
        Me.PanelCarrito.Size = New System.Drawing.Size(756, 318)
        Me.PanelCarrito.TabIndex = 10
        '
        'DataGridView1
        '
        Me.DataGridView1.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.DataGridView1.BackgroundColor = System.Drawing.Color.White
        Me.DataGridView1.BorderStyle = System.Windows.Forms.BorderStyle.None
        Me.DataGridView1.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize
        Me.DataGridView1.AllowUserToAddRows = False
        Me.DataGridView1.AllowUserToDeleteRows = False
        Me.DataGridView1.MultiSelect = False
        Me.DataGridView1.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect
        Me.DataGridView1.Location = New System.Drawing.Point(12, 12)
        Me.DataGridView1.Name = "DataGridView1"
        Me.DataGridView1.Size = New System.Drawing.Size(732, 294)
        Me.DataGridView1.TabIndex = 11
        '
        'btneliminar
        '
        Me.btneliminar.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Left), System.Windows.Forms.AnchorStyles)
        Me.btneliminar.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btneliminar.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btneliminar.UseVisualStyleBackColor = False
        Me.btneliminar.BackColor = System.Drawing.Color.White
        Me.btneliminar.ForeColor = System.Drawing.Color.FromArgb(CType(CType(31, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(55, Byte), Integer))
        Me.btneliminar.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.btneliminar.Location = New System.Drawing.Point(24, 498)
        Me.btneliminar.Name = "btneliminar"
        Me.btneliminar.Size = New System.Drawing.Size(170, 34)
        Me.btneliminar.TabIndex = 12
        Me.btneliminar.Text = "Quitar producto (Supr)"
        '
        'buttonNuevo
        '
        Me.buttonNuevo.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Left), System.Windows.Forms.AnchorStyles)
        Me.buttonNuevo.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.buttonNuevo.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.buttonNuevo.UseVisualStyleBackColor = False
        Me.buttonNuevo.BackColor = System.Drawing.Color.White
        Me.buttonNuevo.ForeColor = System.Drawing.Color.FromArgb(CType(CType(31, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(55, Byte), Integer))
        Me.buttonNuevo.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.buttonNuevo.Location = New System.Drawing.Point(202, 498)
        Me.buttonNuevo.Name = "buttonNuevo"
        Me.buttonNuevo.Size = New System.Drawing.Size(130, 34)
        Me.buttonNuevo.TabIndex = 13
        Me.buttonNuevo.Text = "Nueva venta"
        '
        'GroupBox1
        '
        Me.GroupBox1.Anchor = CType(((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.GroupBox1.Controls.Add(Me.Label1)
        Me.GroupBox1.Controls.Add(Me.TxtCodigoDC)
        Me.GroupBox1.Controls.Add(Me.BtnBuscar)
        Me.GroupBox1.Controls.Add(Me.Label4)
        Me.GroupBox1.Controls.Add(Me.TxtNombreDC)
        Me.GroupBox1.Controls.Add(Me.Label3)
        Me.GroupBox1.Controls.Add(Me.TxtRucDC)
        Me.GroupBox1.Controls.Add(Me.Label2)
        Me.GroupBox1.Controls.Add(Me.TxtDniDC)
        Me.GroupBox1.Controls.Add(Me.Label15)
        Me.GroupBox1.Controls.Add(Me.txtcajero)
        Me.GroupBox1.BackColor = System.Drawing.Color.White
        Me.GroupBox1.Tag = "tarjeta"
        Me.GroupBox1.Location = New System.Drawing.Point(24, 542)
        Me.GroupBox1.Name = "GroupBox1"
        Me.GroupBox1.Size = New System.Drawing.Size(756, 92)
        Me.GroupBox1.TabIndex = 14
        '
        'Label1
        '
        Me.Label1.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.Label1.Location = New System.Drawing.Point(16, 10)
        Me.Label1.Name = "Label1"
        Me.Label1.Size = New System.Drawing.Size(170, 18)
        Me.Label1.TabIndex = 15
        Me.Label1.Text = "Cliente (opcional) · código"
        '
        'TxtCodigoDC
        '
        Me.TxtCodigoDC.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.TxtCodigoDC.MaxLength = 20
        Me.TxtCodigoDC.Location = New System.Drawing.Point(16, 31)
        Me.TxtCodigoDC.Name = "TxtCodigoDC"
        Me.TxtCodigoDC.Size = New System.Drawing.Size(96, 25)
        Me.TxtCodigoDC.TabIndex = 16
        '
        'BtnBuscar
        '
        Me.BtnBuscar.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.BtnBuscar.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.BtnBuscar.UseVisualStyleBackColor = False
        Me.BtnBuscar.BackColor = System.Drawing.Color.White
        Me.BtnBuscar.ForeColor = System.Drawing.Color.FromArgb(CType(CType(31, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(55, Byte), Integer))
        Me.BtnBuscar.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.BtnBuscar.Location = New System.Drawing.Point(118, 30)
        Me.BtnBuscar.Name = "BtnBuscar"
        Me.BtnBuscar.Size = New System.Drawing.Size(72, 27)
        Me.BtnBuscar.TabIndex = 17
        Me.BtnBuscar.Text = "Buscar"
        '
        'Label4
        '
        Me.Label4.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.Label4.Location = New System.Drawing.Point(202, 10)
        Me.Label4.Name = "Label4"
        Me.Label4.Size = New System.Drawing.Size(200, 18)
        Me.Label4.TabIndex = 18
        Me.Label4.Text = "Nombre o razón social"
        '
        'TxtNombreDC
        '
        Me.TxtNombreDC.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.TxtNombreDC.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.TxtNombreDC.MaxLength = 120
        Me.TxtNombreDC.Location = New System.Drawing.Point(202, 31)
        Me.TxtNombreDC.Name = "TxtNombreDC"
        Me.TxtNombreDC.Size = New System.Drawing.Size(250, 25)
        Me.TxtNombreDC.TabIndex = 19
        '
        'Label3
        '
        Me.Label3.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.Label3.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.Label3.Location = New System.Drawing.Point(464, 10)
        Me.Label3.Name = "Label3"
        Me.Label3.Size = New System.Drawing.Size(100, 18)
        Me.Label3.TabIndex = 20
        Me.Label3.Text = "RTN"
        '
        'TxtRucDC
        '
        Me.TxtRucDC.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.TxtRucDC.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.TxtRucDC.MaxLength = 30
        Me.TxtRucDC.Location = New System.Drawing.Point(464, 31)
        Me.TxtRucDC.Name = "TxtRucDC"
        Me.TxtRucDC.Size = New System.Drawing.Size(130, 25)
        Me.TxtRucDC.TabIndex = 21
        '
        'Label2
        '
        Me.Label2.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.Label2.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.Label2.Location = New System.Drawing.Point(606, 10)
        Me.Label2.Name = "Label2"
        Me.Label2.Size = New System.Drawing.Size(100, 18)
        Me.Label2.TabIndex = 22
        Me.Label2.Text = "DNI"
        '
        'TxtDniDC
        '
        Me.TxtDniDC.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.TxtDniDC.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.TxtDniDC.MaxLength = 30
        Me.TxtDniDC.Location = New System.Drawing.Point(606, 31)
        Me.TxtDniDC.Name = "TxtDniDC"
        Me.TxtDniDC.Size = New System.Drawing.Size(134, 25)
        Me.TxtDniDC.TabIndex = 23
        '
        'Label15
        '
        Me.Label15.ForeColor = System.Drawing.Color.FromArgb(CType(CType(90, Byte), Integer), CType(CType(98, Byte), Integer), CType(CType(112, Byte), Integer))
        Me.Label15.Location = New System.Drawing.Point(16, 66)
        Me.Label15.Name = "Label15"
        Me.Label15.Size = New System.Drawing.Size(84, 18)
        Me.Label15.TabIndex = 24
        Me.Label15.Text = "Atendido por"
        '
        'txtcajero
        '
        Me.txtcajero.ReadOnly = True
        Me.txtcajero.BorderStyle = System.Windows.Forms.BorderStyle.None
        Me.txtcajero.BackColor = System.Drawing.Color.White
        Me.txtcajero.ForeColor = System.Drawing.Color.FromArgb(CType(CType(17, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(39, Byte), Integer))
        Me.txtcajero.TabStop = False
        Me.txtcajero.Location = New System.Drawing.Point(100, 66)
        Me.txtcajero.Name = "txtcajero"
        Me.txtcajero.Size = New System.Drawing.Size(300, 18)
        Me.txtcajero.TabIndex = 25
        '
        'PanelTotales
        '
        Me.PanelTotales.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.PanelTotales.Controls.Add(Me.Label16)
        Me.PanelTotales.Controls.Add(Me.TxtSubTotal)
        Me.PanelTotales.Controls.Add(Me.CheckBox1)
        Me.PanelTotales.Controls.Add(Me.TxtDescuento)
        Me.PanelTotales.Controls.Add(Me.LabelImpuesto)
        Me.PanelTotales.Controls.Add(Me.TxtImpuesto)
        Me.PanelTotales.Controls.Add(Me.LineaTotal)
        Me.PanelTotales.Controls.Add(Me.Label14)
        Me.PanelTotales.Controls.Add(Me.TxtTotal)
        Me.PanelTotales.Controls.Add(Me.LineaPago)
        Me.PanelTotales.Controls.Add(Me.Label17)
        Me.PanelTotales.Controls.Add(Me.txtr)
        Me.PanelTotales.Controls.Add(Me.Label18)
        Me.PanelTotales.Controls.Add(Me.txtcambio)
        Me.PanelTotales.Controls.Add(Me.chkImprimir)
        Me.PanelTotales.Controls.Add(Me.btnCobrar)
        Me.PanelTotales.Controls.Add(Me.btnimprimirticket)
        Me.PanelTotales.Controls.Add(Me.btnVistaPrevia)
        Me.PanelTotales.Controls.Add(Me.lblEstado)
        Me.PanelTotales.BackColor = System.Drawing.Color.White
        Me.PanelTotales.Tag = "tarjeta"
        Me.PanelTotales.Location = New System.Drawing.Point(796, 60)
        Me.PanelTotales.Name = "PanelTotales"
        Me.PanelTotales.Size = New System.Drawing.Size(300, 574)
        Me.PanelTotales.TabIndex = 26
        '
        'Label16
        '
        Me.Label16.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.Label16.Location = New System.Drawing.Point(20, 24)
        Me.Label16.Name = "Label16"
        Me.Label16.Size = New System.Drawing.Size(120, 20)
        Me.Label16.TabIndex = 27
        Me.Label16.Text = "Subtotal"
        '
        'TxtSubTotal
        '
        Me.TxtSubTotal.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.TxtSubTotal.ReadOnly = True
        Me.TxtSubTotal.BackColor = System.Drawing.Color.FromArgb(CType(CType(249, Byte), Integer), CType(CType(250, Byte), Integer), CType(CType(251, Byte), Integer))
        Me.TxtSubTotal.BorderStyle = System.Windows.Forms.BorderStyle.None
        Me.TxtSubTotal.TabStop = False
        Me.TxtSubTotal.TextAlign = System.Windows.Forms.HorizontalAlignment.Right
        Me.TxtSubTotal.Location = New System.Drawing.Point(150, 21)
        Me.TxtSubTotal.Name = "TxtSubTotal"
        Me.TxtSubTotal.Size = New System.Drawing.Size(130, 25)
        Me.TxtSubTotal.TabIndex = 28
        '
        'CheckBox1
        '
        Me.CheckBox1.ForeColor = System.Drawing.Color.FromArgb(CType(CType(17, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(39, Byte), Integer))
        Me.CheckBox1.UseVisualStyleBackColor = True
        Me.CheckBox1.Location = New System.Drawing.Point(20, 56)
        Me.CheckBox1.Name = "CheckBox1"
        Me.CheckBox1.Size = New System.Drawing.Size(128, 22)
        Me.CheckBox1.TabIndex = 29
        Me.CheckBox1.Text = "Descuento"
        '
        'TxtDescuento
        '
        Me.TxtDescuento.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.TxtDescuento.ReadOnly = True
        Me.TxtDescuento.BackColor = System.Drawing.Color.FromArgb(CType(CType(249, Byte), Integer), CType(CType(250, Byte), Integer), CType(CType(251, Byte), Integer))
        Me.TxtDescuento.BorderStyle = System.Windows.Forms.BorderStyle.None
        Me.TxtDescuento.TabStop = False
        Me.TxtDescuento.TextAlign = System.Windows.Forms.HorizontalAlignment.Right
        Me.TxtDescuento.Location = New System.Drawing.Point(150, 54)
        Me.TxtDescuento.Name = "TxtDescuento"
        Me.TxtDescuento.Size = New System.Drawing.Size(130, 25)
        Me.TxtDescuento.TabIndex = 30
        '
        'LabelImpuesto
        '
        Me.LabelImpuesto.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.LabelImpuesto.Location = New System.Drawing.Point(20, 90)
        Me.LabelImpuesto.Name = "LabelImpuesto"
        Me.LabelImpuesto.Size = New System.Drawing.Size(128, 20)
        Me.LabelImpuesto.TabIndex = 31
        Me.LabelImpuesto.Text = "Impuesto"
        '
        'TxtImpuesto
        '
        Me.TxtImpuesto.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.TxtImpuesto.ReadOnly = True
        Me.TxtImpuesto.BackColor = System.Drawing.Color.FromArgb(CType(CType(249, Byte), Integer), CType(CType(250, Byte), Integer), CType(CType(251, Byte), Integer))
        Me.TxtImpuesto.BorderStyle = System.Windows.Forms.BorderStyle.None
        Me.TxtImpuesto.TabStop = False
        Me.TxtImpuesto.TextAlign = System.Windows.Forms.HorizontalAlignment.Right
        Me.TxtImpuesto.Location = New System.Drawing.Point(150, 87)
        Me.TxtImpuesto.Name = "TxtImpuesto"
        Me.TxtImpuesto.Size = New System.Drawing.Size(130, 25)
        Me.TxtImpuesto.TabIndex = 32
        '
        'LineaTotal
        '
        Me.LineaTotal.BackColor = System.Drawing.Color.FromArgb(CType(CType(229, Byte), Integer), CType(CType(231, Byte), Integer), CType(CType(235, Byte), Integer))
        Me.LineaTotal.Location = New System.Drawing.Point(20, 126)
        Me.LineaTotal.Name = "LineaTotal"
        Me.LineaTotal.Size = New System.Drawing.Size(260, 1)
        Me.LineaTotal.TabIndex = 33
        '
        'Label14
        '
        Me.Label14.Font = New System.Drawing.Font("Segoe UI Semibold", 8.5!)
        Me.Label14.ForeColor = System.Drawing.Color.FromArgb(CType(CType(90, Byte), Integer), CType(CType(98, Byte), Integer), CType(CType(112, Byte), Integer))
        Me.Label14.Location = New System.Drawing.Point(20, 138)
        Me.Label14.Name = "Label14"
        Me.Label14.Size = New System.Drawing.Size(120, 20)
        Me.Label14.TabIndex = 34
        Me.Label14.Text = "TOTAL A PAGAR"
        '
        'TxtTotal
        '
        Me.TxtTotal.ReadOnly = True
        Me.TxtTotal.BorderStyle = System.Windows.Forms.BorderStyle.None
        Me.TxtTotal.BackColor = System.Drawing.Color.White
        Me.TxtTotal.ForeColor = System.Drawing.Color.FromArgb(CType(CType(17, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(39, Byte), Integer))
        Me.TxtTotal.Font = New System.Drawing.Font("Segoe UI Semibold", 26.0!)
        Me.TxtTotal.TextAlign = System.Windows.Forms.HorizontalAlignment.Right
        Me.TxtTotal.TabStop = False
        Me.TxtTotal.Location = New System.Drawing.Point(20, 158)
        Me.TxtTotal.Name = "TxtTotal"
        Me.TxtTotal.Size = New System.Drawing.Size(260, 47)
        Me.TxtTotal.TabIndex = 35
        Me.TxtTotal.Text = "0,00"
        '
        'LineaPago
        '
        Me.LineaPago.BackColor = System.Drawing.Color.FromArgb(CType(CType(229, Byte), Integer), CType(CType(231, Byte), Integer), CType(CType(235, Byte), Integer))
        Me.LineaPago.Location = New System.Drawing.Point(20, 214)
        Me.LineaPago.Name = "LineaPago"
        Me.LineaPago.Size = New System.Drawing.Size(260, 1)
        Me.LineaPago.TabIndex = 36
        '
        'Label17
        '
        Me.Label17.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.Label17.Location = New System.Drawing.Point(20, 234)
        Me.Label17.Name = "Label17"
        Me.Label17.Size = New System.Drawing.Size(120, 20)
        Me.Label17.TabIndex = 37
        Me.Label17.Text = "Recibido"
        '
        'txtr
        '
        Me.txtr.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtr.Font = New System.Drawing.Font("Segoe UI", 11.0!)
        Me.txtr.TextAlign = System.Windows.Forms.HorizontalAlignment.Right
        Me.txtr.MaxLength = 14
        Me.txtr.Location = New System.Drawing.Point(150, 230)
        Me.txtr.Name = "txtr"
        Me.txtr.Size = New System.Drawing.Size(130, 27)
        Me.txtr.TabIndex = 38
        '
        'Label18
        '
        Me.Label18.ForeColor = System.Drawing.Color.FromArgb(CType(CType(75, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(99, Byte), Integer))
        Me.Label18.Location = New System.Drawing.Point(20, 270)
        Me.Label18.Name = "Label18"
        Me.Label18.Size = New System.Drawing.Size(120, 20)
        Me.Label18.TabIndex = 39
        Me.Label18.Text = "Cambio"
        '
        'txtcambio
        '
        Me.txtcambio.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtcambio.ReadOnly = True
        Me.txtcambio.BackColor = System.Drawing.Color.FromArgb(CType(CType(249, Byte), Integer), CType(CType(250, Byte), Integer), CType(CType(251, Byte), Integer))
        Me.txtcambio.BorderStyle = System.Windows.Forms.BorderStyle.None
        Me.txtcambio.TabStop = False
        Me.txtcambio.Font = New System.Drawing.Font("Segoe UI Semibold", 11.0!)
        Me.txtcambio.TextAlign = System.Windows.Forms.HorizontalAlignment.Right
        Me.txtcambio.Location = New System.Drawing.Point(150, 266)
        Me.txtcambio.Name = "txtcambio"
        Me.txtcambio.Size = New System.Drawing.Size(130, 27)
        Me.txtcambio.TabIndex = 40
        '
        'chkImprimir
        '
        Me.chkImprimir.ForeColor = System.Drawing.Color.FromArgb(CType(CType(17, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(39, Byte), Integer))
        Me.chkImprimir.UseVisualStyleBackColor = True
        Me.chkImprimir.Location = New System.Drawing.Point(20, 308)
        Me.chkImprimir.Name = "chkImprimir"
        Me.chkImprimir.Size = New System.Drawing.Size(260, 22)
        Me.chkImprimir.TabIndex = 41
        Me.chkImprimir.Text = "Imprimir ticket al cobrar"
        '
        'btnCobrar
        '
        Me.btnCobrar.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnCobrar.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnCobrar.UseVisualStyleBackColor = False
        Me.btnCobrar.BackColor = System.Drawing.Color.FromArgb(CType(CType(21, Byte), Integer), CType(CType(128, Byte), Integer), CType(CType(61, Byte), Integer))
        Me.btnCobrar.ForeColor = System.Drawing.Color.White
        Me.btnCobrar.FlatAppearance.BorderSize = 0
        Me.btnCobrar.Font = New System.Drawing.Font("Segoe UI Semibold", 13.0!)
        Me.btnCobrar.Location = New System.Drawing.Point(20, 340)
        Me.btnCobrar.Name = "btnCobrar"
        Me.btnCobrar.Size = New System.Drawing.Size(260, 52)
        Me.btnCobrar.TabIndex = 42
        Me.btnCobrar.Text = "Cobrar (F12)"
        '
        'btnimprimirticket
        '
        Me.btnimprimirticket.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnimprimirticket.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnimprimirticket.UseVisualStyleBackColor = False
        Me.btnimprimirticket.BackColor = System.Drawing.Color.White
        Me.btnimprimirticket.ForeColor = System.Drawing.Color.FromArgb(CType(CType(31, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(55, Byte), Integer))
        Me.btnimprimirticket.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.btnimprimirticket.Location = New System.Drawing.Point(20, 402)
        Me.btnimprimirticket.Name = "btnimprimirticket"
        Me.btnimprimirticket.Size = New System.Drawing.Size(260, 34)
        Me.btnimprimirticket.TabIndex = 43
        Me.btnimprimirticket.Text = "Reimprimir último ticket"
        '
        'btnVistaPrevia
        '
        Me.btnVistaPrevia.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnVistaPrevia.Font = New System.Drawing.Font("Segoe UI Semibold", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnVistaPrevia.UseVisualStyleBackColor = False
        Me.btnVistaPrevia.BackColor = System.Drawing.Color.White
        Me.btnVistaPrevia.ForeColor = System.Drawing.Color.FromArgb(CType(CType(31, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(55, Byte), Integer))
        Me.btnVistaPrevia.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.btnVistaPrevia.Location = New System.Drawing.Point(20, 444)
        Me.btnVistaPrevia.Name = "btnVistaPrevia"
        Me.btnVistaPrevia.Size = New System.Drawing.Size(260, 34)
        Me.btnVistaPrevia.TabIndex = 44
        Me.btnVistaPrevia.Text = "Vista previa del ticket"
        '
        'lblEstado
        '
        Me.lblEstado.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.lblEstado.ForeColor = System.Drawing.Color.FromArgb(CType(CType(90, Byte), Integer), CType(CType(98, Byte), Integer), CType(CType(112, Byte), Integer))
        Me.lblEstado.Location = New System.Drawing.Point(20, 490)
        Me.lblEstado.Name = "lblEstado"
        Me.lblEstado.Size = New System.Drawing.Size(260, 72)
        Me.lblEstado.TabIndex = 45
        '
        'Timer1
        '
        Me.Timer1.Enabled = True
        Me.Timer1.Interval = 2000
        '
        'PuntoDeVenta
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.BackColor = System.Drawing.Color.FromArgb(CType(CType(243, Byte), Integer), CType(CType(244, Byte), Integer), CType(CType(246, Byte), Integer))
        Me.ClientSize = New System.Drawing.Size(1120, 650)
        Me.Controls.Add(Me.label8)
        Me.Controls.Add(Me.lblFactura)
        Me.Controls.Add(Me.GroupBox3)
        Me.Controls.Add(Me.PanelCarrito)
        Me.Controls.Add(Me.btneliminar)
        Me.Controls.Add(Me.buttonNuevo)
        Me.Controls.Add(Me.GroupBox1)
        Me.Controls.Add(Me.PanelTotales)
        Me.Font = New System.Drawing.Font("Segoe UI", 9!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.ForeColor = System.Drawing.Color.FromArgb(CType(CType(17, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(39, Byte), Integer))
        Me.KeyPreview = True
        Me.Name = "PuntoDeVenta"
        Me.Text = "Ventas"
        Me.GroupBox3.ResumeLayout(False)
        Me.GroupBox3.PerformLayout()
        Me.PanelCarrito.ResumeLayout(False)
        Me.PanelCarrito.PerformLayout()
        Me.GroupBox1.ResumeLayout(False)
        Me.GroupBox1.PerformLayout()
        Me.PanelTotales.ResumeLayout(False)
        Me.PanelTotales.PerformLayout()
        Me.LineaTotal.ResumeLayout(False)
        Me.LineaTotal.PerformLayout()
        Me.LineaPago.ResumeLayout(False)
        Me.LineaPago.PerformLayout()
        CType(Me.DataGridView1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub
    Friend WithEvents label8 As System.Windows.Forms.Label
    Friend WithEvents lblFactura As System.Windows.Forms.Label
    Friend WithEvents GroupBox3 As System.Windows.Forms.Panel
    Friend WithEvents Label12 As System.Windows.Forms.Label
    Friend WithEvents TxtCodigoP As System.Windows.Forms.TextBox
    Friend WithEvents Label10 As System.Windows.Forms.Label
    Friend WithEvents TxtCantidadP As System.Windows.Forms.TextBox
    Friend WithEvents btnAgregar As System.Windows.Forms.Button
    Friend WithEvents BtnBuscarP As System.Windows.Forms.Button
    Friend WithEvents lblProducto As System.Windows.Forms.Label
    Friend WithEvents PanelCarrito As System.Windows.Forms.Panel
    Friend WithEvents DataGridView1 As System.Windows.Forms.DataGridView
    Friend WithEvents btneliminar As System.Windows.Forms.Button
    Friend WithEvents buttonNuevo As System.Windows.Forms.Button
    Friend WithEvents GroupBox1 As System.Windows.Forms.Panel
    Friend WithEvents Label1 As System.Windows.Forms.Label
    Friend WithEvents TxtCodigoDC As System.Windows.Forms.TextBox
    Friend WithEvents BtnBuscar As System.Windows.Forms.Button
    Friend WithEvents Label4 As System.Windows.Forms.Label
    Friend WithEvents TxtNombreDC As System.Windows.Forms.TextBox
    Friend WithEvents Label3 As System.Windows.Forms.Label
    Friend WithEvents TxtRucDC As System.Windows.Forms.TextBox
    Friend WithEvents Label2 As System.Windows.Forms.Label
    Friend WithEvents TxtDniDC As System.Windows.Forms.TextBox
    Friend WithEvents Label15 As System.Windows.Forms.Label
    Friend WithEvents txtcajero As System.Windows.Forms.TextBox
    Friend WithEvents PanelTotales As System.Windows.Forms.Panel
    Friend WithEvents Label16 As System.Windows.Forms.Label
    Friend WithEvents TxtSubTotal As System.Windows.Forms.TextBox
    Friend WithEvents CheckBox1 As System.Windows.Forms.CheckBox
    Friend WithEvents TxtDescuento As System.Windows.Forms.TextBox
    Friend WithEvents LabelImpuesto As System.Windows.Forms.Label
    Friend WithEvents TxtImpuesto As System.Windows.Forms.TextBox
    Friend WithEvents LineaTotal As System.Windows.Forms.Panel
    Friend WithEvents Label14 As System.Windows.Forms.Label
    Friend WithEvents TxtTotal As System.Windows.Forms.TextBox
    Friend WithEvents LineaPago As System.Windows.Forms.Panel
    Friend WithEvents Label17 As System.Windows.Forms.Label
    Friend WithEvents txtr As System.Windows.Forms.TextBox
    Friend WithEvents Label18 As System.Windows.Forms.Label
    Friend WithEvents txtcambio As System.Windows.Forms.TextBox
    Friend WithEvents chkImprimir As System.Windows.Forms.CheckBox
    Friend WithEvents btnCobrar As System.Windows.Forms.Button
    Friend WithEvents btnimprimirticket As System.Windows.Forms.Button
    Friend WithEvents btnVistaPrevia As System.Windows.Forms.Button
    Friend WithEvents lblEstado As System.Windows.Forms.Label
    Friend WithEvents Timer1 As System.Windows.Forms.Timer
End Class
