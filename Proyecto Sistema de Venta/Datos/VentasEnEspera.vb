Imports MySql.Data.MySqlClient

''' <summary>Una venta dejada en espera: qué productos llevaba y para qué cliente.</summary>
Public Class VentaEnEspera
    Public Id As Integer
    Public Nota As String = ""
    Public ClienteCodigo As String = ""
    ''' <summary>Código del producto y cantidad, en el orden en que se agregaron.</summary>
    Public Lineas As New List(Of KeyValuePair(Of String, Decimal))()
End Class

''' <summary>
''' Ventas en espera: el cliente se fue a buscar algo más y la caja atiende al siguiente. Se guardan
''' en la base (no se pierden si se cierra el programa) y cualquier caja las puede retomar. Solo se
''' guardan los códigos y las cantidades: al retomarla, los precios son los de ese momento.
''' </summary>
Public Module VentasEnEspera

    ''' <summary>Deja el carrito en espera y devuelve su número.</summary>
    Public Function Guardar(lineas As IEnumerable(Of KeyValuePair(Of String, Decimal)), clienteCodigo As String, nota As String, total As Decimal) As Integer
        Dim lista As List(Of KeyValuePair(Of String, Decimal)) = If(lineas, Enumerable.Empty(Of KeyValuePair(Of String, Decimal))()).
            Where(Function(l) Not String.IsNullOrWhiteSpace(l.Key) AndAlso l.Value > 0).ToList()
        If lista.Count = 0 Then Throw New ArgumentException("No hay productos para dejar en espera.")
        Seguridad.Exigir(Permiso.Vender, "dejar ventas en espera")
        Dim texto As New Text.StringBuilder()
        For Each l In lista
            If l.Key.Contains(vbTab) OrElse l.Key.Contains(vbLf) Then Throw New ArgumentException("Código de producto inválido.")
            texto.Append(l.Key.Trim()).Append(vbTab).Append(l.Value.ToString(Globalization.CultureInfo.InvariantCulture)).Append(vbLf)
        Next
        nota = If(nota, "").Trim()
        If nota.Length > 100 Then nota = nota.Substring(0, 100)
        Using cn As MySqlConnection = BD.Abrir()
            Using cmd As New MySqlCommand(
                "INSERT INTO ventas_espera (equipo, usuario, nota, cliente_codigo, lineas, total) VALUES (@e, @u, @n, @c, @l, @t)", cn)
                cmd.Parameters.AddWithValue("@e", Environment.MachineName)
                cmd.Parameters.AddWithValue("@u", Seguridad.UsuarioActual)
                cmd.Parameters.AddWithValue("@n", nota)
                cmd.Parameters.AddWithValue("@c", If(clienteCodigo, "").Trim())
                cmd.Parameters.AddWithValue("@l", texto.ToString())
                cmd.Parameters.AddWithValue("@t", total)
                cmd.ExecuteNonQuery()
                Return CInt(cmd.LastInsertedId)
            End Using
        End Using
    End Function

    ''' <summary>Ventas en espera de todas las cajas, la más vieja primero.</summary>
    Public Function Lista() As DataTable
        Return BD.Consultar(
            "SELECT id AS 'N°', DATE_FORMAT(creado, '%H:%i') AS 'Hora', nota AS 'Nota', total AS 'Total', usuario AS 'Usuario', equipo AS 'Caja' " &
            "FROM ventas_espera ORDER BY id")
    End Function

    Public Function Cantidad() As Integer
        Return Convert.ToInt32(BD.Escalar("SELECT COUNT(*) FROM ventas_espera"))
    End Function

    ''' <summary>
    ''' Retoma una venta en espera y la quita de la lista. Si otra caja ya la retomó, devuelve
    ''' Nothing (dos cajas no cobran la misma).
    ''' </summary>
    Public Function Retomar(id As Integer) As VentaEnEspera
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    Dim t As DataTable = BD.ConsultarEn(cn, tx, "SELECT id, nota, cliente_codigo, lineas FROM ventas_espera WHERE id = @id FOR UPDATE", "@id", id)
                    If t.Rows.Count = 0 Then
                        tx.Rollback()
                        Return Nothing
                    End If
                    BD.EjecutarEn(cn, tx, "DELETE FROM ventas_espera WHERE id = @id", "@id", id)
                    tx.Commit()
                    Dim f As DataRow = t.Rows(0)
                    Dim v As New VentaEnEspera() With {.Id = id, .Nota = Convert.ToString(f("nota")), .ClienteCodigo = Convert.ToString(f("cliente_codigo"))}
                    For Each renglon As String In Convert.ToString(f("lineas")).Split({vbLf}, StringSplitOptions.RemoveEmptyEntries)
                        Dim partes As String() = renglon.Split(CChar(vbTab))
                        Dim n As Decimal
                        If partes.Length = 2 AndAlso Decimal.TryParse(partes(1), Globalization.NumberStyles.AllowDecimalPoint, Globalization.CultureInfo.InvariantCulture, n) AndAlso n > 0 Then
                            v.Lineas.Add(New KeyValuePair(Of String, Decimal)(partes(0), n))
                        End If
                    Next
                    Return v
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Function

    ''' <summary>Borra una venta en espera que ya no se va a cobrar.</summary>
    Public Sub Descartar(id As Integer)
        If BD.Ejecutar("DELETE FROM ventas_espera WHERE id = @id", "@id", id) > 0 Then
            Seguridad.Anotar("Venta descartada", "Venta en espera N° " & id & " descartada", "")
        End If
    End Sub

End Module
