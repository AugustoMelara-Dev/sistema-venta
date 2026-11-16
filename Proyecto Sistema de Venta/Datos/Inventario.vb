Imports MySql.Data.MySqlClient

''' <summary>Entradas de mercadería y ajustes de stock, siempre anotados en el kardex.</summary>
Public Module Inventario

    ''' <summary>
    ''' Suma (cantidad positiva) o resta (negativa) unidades al stock de un producto.
    ''' tipo: "Entrada" o "Ajuste". Devuelve el stock resultante.
    ''' </summary>
    Public Function Mover(codigo As String, tipo As String, cantidad As Integer, referencia As String) As Integer
        If cantidad = 0 Then Throw New ArgumentException("La cantidad no puede ser cero.")
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    Dim filas As Integer = BD.EjecutarEn(cn, tx,
                        "UPDATE productos SET stock = stock + @n WHERE codigo = @c AND stock + @n >= 0",
                        "@n", cantidad, "@c", codigo)
                    If filas = 0 Then
                        Throw New InvalidOperationException("No se puede: el producto no existe o el stock quedaría negativo.")
                    End If
                    Ventas.RegistrarMovimiento(cn, tx, codigo, tipo, cantidad, referencia)
                    tx.Commit()
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
        Return Convert.ToInt32(BD.Escalar("SELECT stock FROM productos WHERE codigo = @c", "@c", codigo))
    End Function

End Module
