<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class VentanaPrincipal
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
        Me.PanelContenedor = New System.Windows.Forms.Panel()
        Me.PanelEstado = New System.Windows.Forms.Panel()
        Me.lblEstado = New System.Windows.Forms.Label()
        Me.PanelMenu = New System.Windows.Forms.Panel()
        Me.lblMarca = New System.Windows.Forms.Label()
        Me.lblSub = New System.Windows.Forms.Label()
        Me.btnVentas = New System.Windows.Forms.Button()
        Me.btnProductos = New System.Windows.Forms.Button()
        Me.btnClientes = New System.Windows.Forms.Button()
        Me.btnCategorias = New System.Windows.Forms.Button()
        Me.btnLista = New System.Windows.Forms.Button()
        Me.btnLector = New System.Windows.Forms.Button()
        Me.lblAdmin = New System.Windows.Forms.Label()
        Me.btnReportes = New System.Windows.Forms.Button()
        Me.btnUsuarios = New System.Windows.Forms.Button()
        Me.btnConfig = New System.Windows.Forms.Button()
        Me.lblUsuario = New System.Windows.Forms.Label()
        Me.lblRol = New System.Windows.Forms.Label()
        Me.btnCerrarSesion = New System.Windows.Forms.Button()
        Me.PanelContenedor.SuspendLayout()
        Me.PanelEstado.SuspendLayout()
        Me.PanelMenu.SuspendLayout()
        Me.SuspendLayout()
        '
        'PanelContenedor
        '
        Me.PanelContenedor.BackColor = System.Drawing.Color.FromArgb(CType(CType(243, Byte), Integer), CType(CType(244, Byte), Integer), CType(CType(246, Byte), Integer))
        Me.PanelContenedor.Dock = System.Windows.Forms.DockStyle.Fill
        Me.PanelContenedor.Location = New System.Drawing.Point(220, 0)
        Me.PanelContenedor.Name = "PanelContenedor"
        Me.PanelContenedor.Size = New System.Drawing.Size(1060, 692)
        Me.PanelContenedor.TabIndex = 0
        '
        'PanelEstado
        '
        Me.PanelEstado.Controls.Add(Me.lblEstado)
        Me.PanelEstado.BackColor = System.Drawing.Color.White
        Me.PanelEstado.Dock = System.Windows.Forms.DockStyle.Bottom
        Me.PanelEstado.Location = New System.Drawing.Point(220, 692)
        Me.PanelEstado.Name = "PanelEstado"
        Me.PanelEstado.Size = New System.Drawing.Size(1060, 28)
        Me.PanelEstado.TabIndex = 1
        '
        'lblEstado
        '
        Me.lblEstado.ForeColor = System.Drawing.Color.FromArgb(CType(CType(107, Byte), Integer), CType(CType(114, Byte), Integer), CType(CType(128, Byte), Integer))
        Me.lblEstado.Dock = System.Windows.Forms.DockStyle.Fill
        Me.lblEstado.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
        Me.lblEstado.Padding = New System.Windows.Forms.Padding(16, 0, 0, 0)
        Me.lblEstado.Location = New System.Drawing.Point(0, 0)
        Me.lblEstado.Name = "lblEstado"
        Me.lblEstado.Size = New System.Drawing.Size(1060, 28)
        Me.lblEstado.TabIndex = 2
        '
        'PanelMenu
        '
        Me.PanelMenu.Controls.Add(Me.lblMarca)
        Me.PanelMenu.Controls.Add(Me.lblSub)
        Me.PanelMenu.Controls.Add(Me.btnVentas)
        Me.PanelMenu.Controls.Add(Me.btnProductos)
        Me.PanelMenu.Controls.Add(Me.btnClientes)
        Me.PanelMenu.Controls.Add(Me.btnCategorias)
        Me.PanelMenu.Controls.Add(Me.btnLista)
        Me.PanelMenu.Controls.Add(Me.btnLector)
        Me.PanelMenu.Controls.Add(Me.lblAdmin)
        Me.PanelMenu.Controls.Add(Me.btnReportes)
        Me.PanelMenu.Controls.Add(Me.btnUsuarios)
        Me.PanelMenu.Controls.Add(Me.btnConfig)
        Me.PanelMenu.Controls.Add(Me.lblUsuario)
        Me.PanelMenu.Controls.Add(Me.lblRol)
        Me.PanelMenu.Controls.Add(Me.btnCerrarSesion)
        Me.PanelMenu.BackColor = System.Drawing.Color.FromArgb(CType(CType(17, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(39, Byte), Integer))
        Me.PanelMenu.Dock = System.Windows.Forms.DockStyle.Left
        Me.PanelMenu.Location = New System.Drawing.Point(0, 0)
        Me.PanelMenu.Name = "PanelMenu"
        Me.PanelMenu.Size = New System.Drawing.Size(220, 720)
        Me.PanelMenu.TabIndex = 3
        '
        'lblMarca
        '
        Me.lblMarca.Font = New System.Drawing.Font("Segoe UI Semibold", 14.0!)
        Me.lblMarca.ForeColor = System.Drawing.Color.White
        Me.lblMarca.Location = New System.Drawing.Point(20, 22)
        Me.lblMarca.Name = "lblMarca"
        Me.lblMarca.Size = New System.Drawing.Size(190, 30)
        Me.lblMarca.TabIndex = 4
        Me.lblMarca.Text = "PcPlanet"
        '
        'lblSub
        '
        Me.lblSub.ForeColor = System.Drawing.Color.FromArgb(CType(CType(156, Byte), Integer), CType(CType(163, Byte), Integer), CType(CType(175, Byte), Integer))
        Me.lblSub.Location = New System.Drawing.Point(21, 52)
        Me.lblSub.Name = "lblSub"
        Me.lblSub.Size = New System.Drawing.Size(190, 18)
        Me.lblSub.TabIndex = 5
        Me.lblSub.Text = "Sistema de venta"
        '
        'btnVentas
        '
        Me.btnVentas.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnVentas.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnVentas.UseVisualStyleBackColor = False
        Me.btnVentas.BackColor = System.Drawing.Color.FromArgb(CType(CType(17, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(39, Byte), Integer))
        Me.btnVentas.ForeColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.btnVentas.FlatAppearance.BorderSize = 0
        Me.btnVentas.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
        Me.btnVentas.Padding = New System.Windows.Forms.Padding(14, 0, 0, 0)
        Me.btnVentas.Location = New System.Drawing.Point(10, 96)
        Me.btnVentas.Name = "btnVentas"
        Me.btnVentas.Size = New System.Drawing.Size(200, 40)
        Me.btnVentas.TabIndex = 6
        Me.btnVentas.Text = "Ventas"
        '
        'btnProductos
        '
        Me.btnProductos.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnProductos.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnProductos.UseVisualStyleBackColor = False
        Me.btnProductos.BackColor = System.Drawing.Color.FromArgb(CType(CType(17, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(39, Byte), Integer))
        Me.btnProductos.ForeColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.btnProductos.FlatAppearance.BorderSize = 0
        Me.btnProductos.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
        Me.btnProductos.Padding = New System.Windows.Forms.Padding(14, 0, 0, 0)
        Me.btnProductos.Location = New System.Drawing.Point(10, 140)
        Me.btnProductos.Name = "btnProductos"
        Me.btnProductos.Size = New System.Drawing.Size(200, 40)
        Me.btnProductos.TabIndex = 7
        Me.btnProductos.Text = "Productos"
        '
        'btnClientes
        '
        Me.btnClientes.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnClientes.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnClientes.UseVisualStyleBackColor = False
        Me.btnClientes.BackColor = System.Drawing.Color.FromArgb(CType(CType(17, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(39, Byte), Integer))
        Me.btnClientes.ForeColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.btnClientes.FlatAppearance.BorderSize = 0
        Me.btnClientes.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
        Me.btnClientes.Padding = New System.Windows.Forms.Padding(14, 0, 0, 0)
        Me.btnClientes.Location = New System.Drawing.Point(10, 184)
        Me.btnClientes.Name = "btnClientes"
        Me.btnClientes.Size = New System.Drawing.Size(200, 40)
        Me.btnClientes.TabIndex = 8
        Me.btnClientes.Text = "Clientes"
        '
        'btnCategorias
        '
        Me.btnCategorias.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnCategorias.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnCategorias.UseVisualStyleBackColor = False
        Me.btnCategorias.BackColor = System.Drawing.Color.FromArgb(CType(CType(17, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(39, Byte), Integer))
        Me.btnCategorias.ForeColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.btnCategorias.FlatAppearance.BorderSize = 0
        Me.btnCategorias.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
        Me.btnCategorias.Padding = New System.Windows.Forms.Padding(14, 0, 0, 0)
        Me.btnCategorias.Location = New System.Drawing.Point(10, 228)
        Me.btnCategorias.Name = "btnCategorias"
        Me.btnCategorias.Size = New System.Drawing.Size(200, 40)
        Me.btnCategorias.TabIndex = 9
        Me.btnCategorias.Text = "Categorías"
        '
        'btnLista
        '
        Me.btnLista.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnLista.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnLista.UseVisualStyleBackColor = False
        Me.btnLista.BackColor = System.Drawing.Color.FromArgb(CType(CType(17, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(39, Byte), Integer))
        Me.btnLista.ForeColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.btnLista.FlatAppearance.BorderSize = 0
        Me.btnLista.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
        Me.btnLista.Padding = New System.Windows.Forms.Padding(14, 0, 0, 0)
        Me.btnLista.Location = New System.Drawing.Point(10, 272)
        Me.btnLista.Name = "btnLista"
        Me.btnLista.Size = New System.Drawing.Size(200, 40)
        Me.btnLista.TabIndex = 10
        Me.btnLista.Text = "Existencias"
        '
        'btnLector
        '
        Me.btnLector.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnLector.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnLector.UseVisualStyleBackColor = False
        Me.btnLector.BackColor = System.Drawing.Color.FromArgb(CType(CType(17, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(39, Byte), Integer))
        Me.btnLector.ForeColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.btnLector.FlatAppearance.BorderSize = 0
        Me.btnLector.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
        Me.btnLector.Padding = New System.Windows.Forms.Padding(14, 0, 0, 0)
        Me.btnLector.Location = New System.Drawing.Point(10, 316)
        Me.btnLector.Name = "btnLector"
        Me.btnLector.Size = New System.Drawing.Size(200, 40)
        Me.btnLector.TabIndex = 11
        Me.btnLector.Text = "Lector con celular"
        '
        'lblAdmin
        '
        Me.lblAdmin.Font = New System.Drawing.Font("Segoe UI Semibold", 7.5!)
        Me.lblAdmin.ForeColor = System.Drawing.Color.FromArgb(CType(CType(107, Byte), Integer), CType(CType(114, Byte), Integer), CType(CType(128, Byte), Integer))
        Me.lblAdmin.Location = New System.Drawing.Point(24, 374)
        Me.lblAdmin.Name = "lblAdmin"
        Me.lblAdmin.Size = New System.Drawing.Size(180, 16)
        Me.lblAdmin.TabIndex = 12
        Me.lblAdmin.Text = "ADMINISTRACIÓN"
        '
        'btnReportes
        '
        Me.btnReportes.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnReportes.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnReportes.UseVisualStyleBackColor = False
        Me.btnReportes.BackColor = System.Drawing.Color.FromArgb(CType(CType(17, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(39, Byte), Integer))
        Me.btnReportes.ForeColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.btnReportes.FlatAppearance.BorderSize = 0
        Me.btnReportes.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
        Me.btnReportes.Padding = New System.Windows.Forms.Padding(14, 0, 0, 0)
        Me.btnReportes.Location = New System.Drawing.Point(10, 396)
        Me.btnReportes.Name = "btnReportes"
        Me.btnReportes.Size = New System.Drawing.Size(200, 40)
        Me.btnReportes.TabIndex = 13
        Me.btnReportes.Text = "Reportes"
        '
        'btnUsuarios
        '
        Me.btnUsuarios.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnUsuarios.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnUsuarios.UseVisualStyleBackColor = False
        Me.btnUsuarios.BackColor = System.Drawing.Color.FromArgb(CType(CType(17, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(39, Byte), Integer))
        Me.btnUsuarios.ForeColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.btnUsuarios.FlatAppearance.BorderSize = 0
        Me.btnUsuarios.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
        Me.btnUsuarios.Padding = New System.Windows.Forms.Padding(14, 0, 0, 0)
        Me.btnUsuarios.Location = New System.Drawing.Point(10, 440)
        Me.btnUsuarios.Name = "btnUsuarios"
        Me.btnUsuarios.Size = New System.Drawing.Size(200, 40)
        Me.btnUsuarios.TabIndex = 14
        Me.btnUsuarios.Text = "Usuarios"
        '
        'btnConfig
        '
        Me.btnConfig.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnConfig.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnConfig.UseVisualStyleBackColor = False
        Me.btnConfig.BackColor = System.Drawing.Color.FromArgb(CType(CType(17, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(39, Byte), Integer))
        Me.btnConfig.ForeColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.btnConfig.FlatAppearance.BorderSize = 0
        Me.btnConfig.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
        Me.btnConfig.Padding = New System.Windows.Forms.Padding(14, 0, 0, 0)
        Me.btnConfig.Location = New System.Drawing.Point(10, 484)
        Me.btnConfig.Name = "btnConfig"
        Me.btnConfig.Size = New System.Drawing.Size(200, 40)
        Me.btnConfig.TabIndex = 15
        Me.btnConfig.Text = "Configuración"
        '
        'lblUsuario
        '
        Me.lblUsuario.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Left), System.Windows.Forms.AnchorStyles)
        Me.lblUsuario.Font = New System.Drawing.Font("Segoe UI Semibold", 10.0!)
        Me.lblUsuario.ForeColor = System.Drawing.Color.White
        Me.lblUsuario.Location = New System.Drawing.Point(24, 622)
        Me.lblUsuario.Name = "lblUsuario"
        Me.lblUsuario.Size = New System.Drawing.Size(186, 20)
        Me.lblUsuario.TabIndex = 16
        Me.lblUsuario.Text = "Usuario"
        '
        'lblRol
        '
        Me.lblRol.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Left), System.Windows.Forms.AnchorStyles)
        Me.lblRol.ForeColor = System.Drawing.Color.FromArgb(CType(CType(156, Byte), Integer), CType(CType(163, Byte), Integer), CType(CType(175, Byte), Integer))
        Me.lblRol.Location = New System.Drawing.Point(24, 642)
        Me.lblRol.Name = "lblRol"
        Me.lblRol.Size = New System.Drawing.Size(186, 18)
        Me.lblRol.TabIndex = 17
        Me.lblRol.Text = "Rol"
        '
        'btnCerrarSesion
        '
        Me.btnCerrarSesion.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Left), System.Windows.Forms.AnchorStyles)
        Me.btnCerrarSesion.FlatStyle = System.Windows.Forms.FlatStyle.Flat
        Me.btnCerrarSesion.Font = New System.Drawing.Font("Segoe UI", 10!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnCerrarSesion.UseVisualStyleBackColor = False
        Me.btnCerrarSesion.BackColor = System.Drawing.Color.FromArgb(CType(CType(17, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(39, Byte), Integer))
        Me.btnCerrarSesion.ForeColor = System.Drawing.Color.FromArgb(CType(CType(209, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(219, Byte), Integer))
        Me.btnCerrarSesion.FlatAppearance.BorderSize = 0
        Me.btnCerrarSesion.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
        Me.btnCerrarSesion.Padding = New System.Windows.Forms.Padding(14, 0, 0, 0)
        Me.btnCerrarSesion.Location = New System.Drawing.Point(10, 670)
        Me.btnCerrarSesion.Name = "btnCerrarSesion"
        Me.btnCerrarSesion.Size = New System.Drawing.Size(200, 38)
        Me.btnCerrarSesion.TabIndex = 18
        Me.btnCerrarSesion.Text = "Cerrar sesión"
        '
        'VentanaPrincipal
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.BackColor = System.Drawing.Color.FromArgb(CType(CType(243, Byte), Integer), CType(CType(244, Byte), Integer), CType(CType(246, Byte), Integer))
        Me.ClientSize = New System.Drawing.Size(1280, 720)
        Me.Controls.Add(Me.PanelContenedor)
        Me.Controls.Add(Me.PanelEstado)
        Me.Controls.Add(Me.PanelMenu)
        Me.Font = New System.Drawing.Font("Segoe UI", 9!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.ForeColor = System.Drawing.Color.FromArgb(CType(CType(17, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(39, Byte), Integer))
        Me.MinimumSize = New System.Drawing.Size(1120, 680)
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.WindowState = System.Windows.Forms.FormWindowState.Maximized
        Me.Name = "VentanaPrincipal"
        Me.Text = "Sistema de Venta"
        Me.PanelContenedor.ResumeLayout(False)
        Me.PanelContenedor.PerformLayout()
        Me.PanelEstado.ResumeLayout(False)
        Me.PanelEstado.PerformLayout()
        Me.PanelMenu.ResumeLayout(False)
        Me.PanelMenu.PerformLayout()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub
    Friend WithEvents PanelContenedor As System.Windows.Forms.Panel
    Friend WithEvents PanelEstado As System.Windows.Forms.Panel
    Friend WithEvents lblEstado As System.Windows.Forms.Label
    Friend WithEvents PanelMenu As System.Windows.Forms.Panel
    Friend WithEvents lblMarca As System.Windows.Forms.Label
    Friend WithEvents lblSub As System.Windows.Forms.Label
    Friend WithEvents btnVentas As System.Windows.Forms.Button
    Friend WithEvents btnProductos As System.Windows.Forms.Button
    Friend WithEvents btnClientes As System.Windows.Forms.Button
    Friend WithEvents btnCategorias As System.Windows.Forms.Button
    Friend WithEvents btnLista As System.Windows.Forms.Button
    Friend WithEvents btnLector As System.Windows.Forms.Button
    Friend WithEvents lblAdmin As System.Windows.Forms.Label
    Friend WithEvents btnReportes As System.Windows.Forms.Button
    Friend WithEvents btnUsuarios As System.Windows.Forms.Button
    Friend WithEvents btnConfig As System.Windows.Forms.Button
    Friend WithEvents lblUsuario As System.Windows.Forms.Label
    Friend WithEvents lblRol As System.Windows.Forms.Label
    Friend WithEvents btnCerrarSesion As System.Windows.Forms.Button
End Class
