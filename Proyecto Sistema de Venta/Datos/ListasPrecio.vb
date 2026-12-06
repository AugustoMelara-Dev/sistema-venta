Imports MySql.Data.MySqlClient

''' <summary>
''' Listas de precio por cliente (por ejemplo "Mayorista" o "Distribuidor"). Cada lista tiene un
''' porcentaje de rebaja sobre el precio normal de todos los productos y, si hace falta, un precio
''' fijo para algunos productos. Al cliente con lista se le cobra el precio de su lista; el precio
''' por mayor se sigue aplicando si es menor. El servidor vuelve a calcularlo al guardar la venta.
''' </summary>
Public Module ListasPrecio

    ''' <summary>Listas con su porcentaje, cuántos precios fijos tienen y cuántos clientes las usan.</summary>
    Public Function Lista() As DataTable
        Return BD.Consultar(
            "SELECT l.id, l.nombre AS 'Lista', l.porcentaje AS 'Rebaja %', " &
            "(SELECT COUNT(*) FROM precios_lista p WHERE p.lista_id = l.id) AS 'Precios fijos', " &
            "(SELECT COUNT(*) FROM clientes c WHERE c.lista_id = l.id) AS 'Clientes' " &
            "FROM listas_precio l ORDER BY l.nombre")
    End Function

    ''' <summary>Crea (id = 0) o cambia una lista. Devuelve su id.</summary>
    Public Function Guardar(id As Integer, nombre As String, porcentaje As Decimal) As Integer
        Seguridad.Exigir(Permiso.Inventario, "manejar las listas de precio")
        nombre = If(nombre, "").Trim()
        If nombre = "" Then Throw New ArgumentException("Escriba el nombre de la lista (por ejemplo: Mayorista).")
        If nombre.Length > 60 Then Throw New ArgumentException("El nombre de la lista es muy largo (máximo 60 letras).")
        If porcentaje < 0D OrElse porcentaje >= 100D Then Throw New ArgumentException("La rebaja de la lista va de 0 a 99.99 %.")
        If BD.Consultar("SELECT 1 FROM listas_precio WHERE nombre = @n AND id <> @id", "@n", nombre, "@id", id).Rows.Count > 0 Then
            Throw New InvalidOperationException("Ya hay una lista llamada """ & nombre & """.")
        End If
        If id = 0 Then
            BD.Ejecutar("INSERT INTO listas_precio (nombre, porcentaje) VALUES (@n, @p)", "@n", nombre, "@p", porcentaje)
            id = Convert.ToInt32(BD.Escalar("SELECT id FROM listas_precio WHERE nombre = @n", "@n", nombre))
        ElseIf BD.Ejecutar("UPDATE listas_precio SET nombre = @n, porcentaje = @p WHERE id = @id", "@n", nombre, "@p", porcentaje, "@id", id) = 0 AndAlso
               BD.Consultar("SELECT 1 FROM listas_precio WHERE id = @id", "@id", id).Rows.Count = 0 Then
            Throw New InvalidOperationException("La lista ya no existe.")
        End If
        Seguridad.Anotar("Listas de precio", "Lista """ & nombre & """ con " & porcentaje.ToString("0.##") & " % de rebaja", "")
        Return id
    End Function

    ''' <summary>Borra una lista: sus clientes vuelven al precio normal.</summary>
    Public Sub Eliminar(id As Integer)
        Seguridad.Exigir(Permiso.Inventario, "manejar las listas de precio")
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    BD.EjecutarEn(cn, tx, "UPDATE clientes SET lista_id = NULL WHERE lista_id = @id", "@id", id)
                    BD.EjecutarEn(cn, tx, "DELETE FROM precios_lista WHERE lista_id = @id", "@id", id)
                    BD.EjecutarEn(cn, tx, "DELETE FROM listas_precio WHERE id = @id", "@id", id)
                    tx.Commit()
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Sub

    ''' <summary>Precios fijos de una lista, con el precio normal para comparar.</summary>
    Public Function Precios(listaId As Integer) As DataTable
        Return BD.Consultar(
            "SELECT p.codigo AS 'Código', p.descripcion AS 'Producto', p.precio AS 'Precio normal', l.precio AS 'Precio en la lista' " &
            "FROM precios_lista l JOIN productos p ON p.codigo = l.producto_codigo WHERE l.lista_id = @l ORDER BY p.descripcion", "@l", listaId)
    End Function

    ''' <summary>Pone (o quita, con Nothing) el precio fijo de un producto en una lista.</summary>
    Public Sub PonerPrecio(listaId As Integer, codigo As String, precio As Decimal?)
        Seguridad.Exigir(Permiso.Inventario, "manejar las listas de precio")
        If precio.HasValue AndAlso (precio.Value <= 0D OrElse precio.Value <> TotalesVenta.Redondear(precio.Value)) Then
            Throw New ArgumentException("El precio en la lista debe ser mayor que cero, con hasta 2 decimales.")
        End If
        Dim p As DataTable = BD.Consultar("SELECT codigo FROM productos WHERE codigo = @c AND activo = 1", "@c", If(codigo, "").Trim())
        If p.Rows.Count = 0 Then Throw New InvalidOperationException("No existe el producto " & codigo & ".")
        If BD.Consultar("SELECT 1 FROM listas_precio WHERE id = @id", "@id", listaId).Rows.Count = 0 Then Throw New InvalidOperationException("La lista ya no existe.")
        codigo = Convert.ToString(p.Rows(0)(0))
        If precio.HasValue Then
            BD.Ejecutar("INSERT INTO precios_lista (lista_id, producto_codigo, precio) VALUES (@l, @c, @p) ON DUPLICATE KEY UPDATE precio = VALUES(precio)",
                        "@l", listaId, "@c", codigo, "@p", precio.Value)
        Else
            BD.Ejecutar("DELETE FROM precios_lista WHERE lista_id = @l AND producto_codigo = @c", "@l", listaId, "@c", codigo)
        End If
    End Sub

    ''' <summary>Le pone una lista a un cliente (0 = precio normal).</summary>
    Public Sub AsignarCliente(clienteCodigo As String, listaId As Integer)
        Seguridad.Exigir(Permiso.Inventario, "asignar listas de precio")
        If listaId <> 0 AndAlso BD.Consultar("SELECT 1 FROM listas_precio WHERE id = @id", "@id", listaId).Rows.Count = 0 Then
            Throw New InvalidOperationException("La lista ya no existe.")
        End If
        If BD.Ejecutar("UPDATE clientes SET lista_id = @l WHERE codigo = @c", "@l", If(listaId = 0, CObj(DBNull.Value), CObj(listaId)), "@c", clienteCodigo) = 0 AndAlso
           BD.Consultar("SELECT 1 FROM clientes WHERE codigo = @c", "@c", clienteCodigo).Rows.Count = 0 Then
            Throw New InvalidOperationException("El cliente no existe.")
        End If
    End Sub

    ''' <summary>Lista del cliente (0 si no tiene o no hay cliente).</summary>
    Public Function DeCliente(clienteCodigo As String) As Integer
        If String.IsNullOrWhiteSpace(clienteCodigo) Then Return 0
        Dim v As Object = BD.Escalar("SELECT IFNULL(lista_id, 0) FROM clientes WHERE codigo = @c", "@c", clienteCodigo.Trim())
        Return If(v Is Nothing OrElse v Is DBNull.Value, 0, Convert.ToInt32(v))
    End Function

    Friend Function DeClienteEn(cn As MySqlConnection, tx As MySqlTransaction, clienteCodigo As String) As Integer
        If String.IsNullOrWhiteSpace(clienteCodigo) Then Return 0
        Dim t As DataTable = BD.ConsultarEn(cn, tx, "SELECT IFNULL(lista_id, 0) FROM clientes WHERE codigo = @c", "@c", clienteCodigo.Trim())
        Return If(t.Rows.Count = 0, 0, Convert.ToInt32(t.Rows(0)(0)))
    End Function

    ''' <summary>Lo que la caja necesita de una lista: su nombre, su rebaja y sus precios fijos.</summary>
    Public Function Cargar(listaId As Integer) As ListaDePrecio
        If listaId = 0 Then Return Nothing
        Dim t As DataTable = BD.Consultar("SELECT nombre, porcentaje FROM listas_precio WHERE id = @id", "@id", listaId)
        If t.Rows.Count = 0 Then Return Nothing
        Dim l As New ListaDePrecio() With {.Id = listaId, .Nombre = Convert.ToString(t.Rows(0)(0)), .Porcentaje = Convert.ToDecimal(t.Rows(0)(1))}
        For Each f As DataRow In BD.Consultar("SELECT producto_codigo, precio FROM precios_lista WHERE lista_id = @id", "@id", listaId).Rows
            l.Fijos(Convert.ToString(f(0))) = Convert.ToDecimal(f(1))
        Next
        Return l
    End Function

    ''' <summary>Precio de un producto para la lista, dentro de la transacción de la venta.</summary>
    Friend Function PrecioEn(cn As MySqlConnection, tx As MySqlTransaction, listaId As Integer, codigo As String, precioNormal As Decimal) As Decimal
        If listaId = 0 Then Return precioNormal
        Dim fijo As DataTable = BD.ConsultarEn(cn, tx, "SELECT precio FROM precios_lista WHERE lista_id = @l AND producto_codigo = @c", "@l", listaId, "@c", codigo)
        If fijo.Rows.Count > 0 Then Return Convert.ToDecimal(fijo.Rows(0)(0))
        Dim l As DataTable = BD.ConsultarEn(cn, tx, "SELECT porcentaje FROM listas_precio WHERE id = @l", "@l", listaId)
        If l.Rows.Count = 0 Then Return precioNormal
        Return ConRebaja(precioNormal, Convert.ToDecimal(l.Rows(0)(0)))
    End Function

    ''' <summary>Precio normal con la rebaja de la lista, al centavo.</summary>
    Public Function ConRebaja(precio As Decimal, porcentaje As Decimal) As Decimal
        If porcentaje <= 0D Then Return precio
        Return TotalesVenta.Redondear(precio * (100D - porcentaje) / 100D)
    End Function

End Module

''' <summary>Una lista de precio ya leída (la caja la guarda mientras el cliente esté elegido).</summary>
Public Class ListaDePrecio
    Public Id As Integer
    Public Nombre As String = ""
    Public Porcentaje As Decimal
    Public Fijos As New Dictionary(Of String, Decimal)(StringComparer.OrdinalIgnoreCase)

    ''' <summary>Precio de un producto en esta lista: el fijo, o el normal con la rebaja.</summary>
    Public Function Precio(codigo As String, precioNormal As Decimal) As Decimal
        Dim fijo As Decimal
        If Fijos.TryGetValue(codigo, fijo) Then Return fijo
        Return ListasPrecio.ConRebaja(precioNormal, Porcentaje)
    End Function
End Class
