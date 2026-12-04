''' <summary>
''' Permisos que se pueden dar a un rol. El administrador los tiene todos siempre (así nunca queda
''' el sistema sin quien lo administre); los demás roles tienen los de la tabla roles_permisos.
''' </summary>
Public NotInheritable Class Permiso

    Private Sub New()
    End Sub

    Public Const Vender As String = "vender"
    Public Const Descontar As String = "descontar"
    Public Const SacarEfectivo As String = "sacar_efectivo"
    Public Const Anular As String = "anular"
    Public Const Devolver As String = "devolver"
    ''' <summary>Ver el efectivo esperado de la caja (sin esto, el cierre es a ciegas).</summary>
    Public Const VerEsperado As String = "ver_esperado"
    ''' <summary>Autorizar con su usuario y clave (o PIN) lo que otro no puede hacer solo.</summary>
    Public Const Autorizar As String = "autorizar"
    ''' <summary>Productos, categorías, entradas y ajustes de stock.</summary>
    Public Const Inventario As String = "inventario"
    Public Const EliminarClientes As String = "eliminar_clientes"
    Public Const Reportes As String = "reportes"
    ''' <summary>Facturación fiscal: autorizaciones (CAI), libro de ventas y notas de crédito.</summary>
    Public Const Fiscal As String = "fiscal"
    Public Const Compras As String = "compras"
    Public Const Credito As String = "credito"

    ''' <summary>Todos los permisos con su descripción, en el orden en que se muestran.</summary>
    Public Shared ReadOnly Todos As IReadOnlyList(Of KeyValuePair(Of String, String)) = New List(Of KeyValuePair(Of String, String)) From {
        New KeyValuePair(Of String, String)(Vender, "Vender"),
        New KeyValuePair(Of String, String)(Descontar, "Dar descuentos"),
        New KeyValuePair(Of String, String)(SacarEfectivo, "Sacar efectivo de la caja"),
        New KeyValuePair(Of String, String)(Anular, "Anular ventas"),
        New KeyValuePair(Of String, String)(Devolver, "Hacer devoluciones"),
        New KeyValuePair(Of String, String)(VerEsperado, "Ver el efectivo esperado"),
        New KeyValuePair(Of String, String)(Autorizar, "Autorizar a otros en su caja"),
        New KeyValuePair(Of String, String)(Inventario, "Productos e inventario"),
        New KeyValuePair(Of String, String)(EliminarClientes, "Eliminar clientes"),
        New KeyValuePair(Of String, String)(Reportes, "Ver reportes"),
        New KeyValuePair(Of String, String)(Fiscal, "Facturación y libro de ventas"),
        New KeyValuePair(Of String, String)(Compras, "Compras y proveedores"),
        New KeyValuePair(Of String, String)(Credito, "Crédito a clientes")}

End Class

''' <summary>Roles de usuario y lo que puede hacer cada uno si nadie lo cambia.</summary>
Public NotInheritable Class Roles

    Private Sub New()
    End Sub

    Public Const Administrador As String = "Administrador"
    Public Const Supervisor As String = "Supervisor"
    ''' <summary>El cajero. Se llama "Empleado" por compatibilidad con las bases anteriores.</summary>
    Public Const Cajero As String = "Empleado"
    Public Const Inventario As String = "Inventario"
    Public Const Contador As String = "Contador"

    Public Shared ReadOnly Todos As String() = {Administrador, Supervisor, Cajero, Inventario, Contador}

    ''' <summary>Permisos con que nace cada rol (el administrador no se lista: los tiene todos).</summary>
    Public Shared Function PorOmision(rol As String) As String()
        Select Case rol
            Case Supervisor
                Return {Permiso.Vender, Permiso.Descontar, Permiso.SacarEfectivo, Permiso.Anular, Permiso.Devolver,
                        Permiso.VerEsperado, Permiso.Autorizar, Permiso.Reportes, Permiso.Credito}
            Case Cajero
                Return {Permiso.Vender}
            Case Inventario
                Return {Permiso.Vender, Permiso.Inventario, Permiso.Compras}
            Case Contador
                Return {Permiso.Reportes, Permiso.Fiscal, Permiso.Compras, Permiso.Credito}
            Case Else
                Return {}
        End Select
    End Function

    ''' <summary>Nombre que se muestra (el rol "Empleado" se presenta como Cajero).</summary>
    Public Shared Function Mostrar(rol As String) As String
        Return If(String.Equals(rol, Cajero, StringComparison.OrdinalIgnoreCase), "Cajero", rol)
    End Function

    Public Shared Function DesdeTexto(texto As String) As String
        If String.Equals(texto, "Cajero", StringComparison.OrdinalIgnoreCase) Then Return Cajero
        For Each r As String In Todos
            If String.Equals(r, texto, StringComparison.OrdinalIgnoreCase) Then Return r
        Next
        Return Cajero
    End Function

End Class
