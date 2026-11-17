Imports MySql.Data.MySqlClient

''' <summary>Entradas de mercadería y ajustes de stock, siempre anotados en el kardex.</summary>
Public Module Inventario

    ''' <summary>
    ''' Suma (cantidad positiva) o resta (negativa) unidades al stock de un producto.
    ''' tipo: "Entrada" o "Ajuste". Devuelve el stock resultante.
    ''' </summary>
    Public Function Mover(codigo As String, tipo As String, cantidad As Integer, referencia As String) As Integer
        If cantidad = 0 Then Throw New ArgumentException("La cantidad no puede ser cero.")
        If Not String.Equals(tipo, "Entrada", StringComparison.OrdinalIgnoreCase) Then
            Seguridad.ExigirAdministrador("ajustar el stock")
        End If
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

    ''' <summary>
    ''' Crea o actualiza un producto (solo administradores). Si cambia el stock, la diferencia
    ''' queda en el kardex como "Ajuste", igual que un conteo físico: así nunca cambia el stock
    ''' sin dejar rastro. Devuelve False si se pidió actualizar un producto que no existe.
    ''' </summary>
    ''' <param name="impuesto">Tipo de impuesto del producto (ver el módulo Impuestos).</param>
    Public Function GuardarProducto(esNuevo As Boolean, codigo As String, barras As Object, descripcion As String,
                                    nombre As String, genero As String, precio As Decimal, stock As Integer, minimo As Integer,
                                    Optional impuesto As String = Impuestos.General) As Boolean
        Seguridad.ExigirAdministrador(If(esNuevo, "crear productos", "modificar productos"))
        impuesto = Impuestos.Normalizar(impuesto)
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    Dim anterior As Integer = 0
                    If esNuevo Then
                        BD.EjecutarEn(cn, tx,
                            "INSERT INTO productos (codigo, codigo_barras, descripcion, nombre, genero, precio, stock, stock_minimo, impuesto) " &
                            "VALUES (@codigo, @barras, @descripcion, @nombre, @genero, @precio, @stock, @minimo, @impuesto)",
                            "@codigo", codigo, "@barras", barras, "@descripcion", descripcion, "@nombre", nombre,
                            "@genero", genero, "@precio", precio, "@stock", stock, "@minimo", minimo, "@impuesto", impuesto)
                    Else
                        ' FOR UPDATE bloquea la fila: si alguien vende ese producto ahora, espera a que terminemos.
                        Using cmd As New MySqlCommand("SELECT stock FROM productos WHERE codigo = @c FOR UPDATE", cn, tx)
                            cmd.Parameters.AddWithValue("@c", codigo)
                            Dim r As Object = cmd.ExecuteScalar()
                            If r Is Nothing OrElse r Is DBNull.Value Then
                                tx.Rollback()
                                Return False
                            End If
                            anterior = Convert.ToInt32(r)
                        End Using
                        BD.EjecutarEn(cn, tx,
                            "UPDATE productos SET codigo_barras = @barras, descripcion = @descripcion, nombre = @nombre, genero = @genero, " &
                            "precio = @precio, stock = @stock, stock_minimo = @minimo, impuesto = @impuesto WHERE codigo = @codigo",
                            "@barras", barras, "@descripcion", descripcion, "@nombre", nombre, "@genero", genero,
                            "@precio", precio, "@stock", stock, "@minimo", minimo, "@impuesto", impuesto, "@codigo", codigo)
                    End If
                    Dim diferencia As Integer = stock - anterior
                    If diferencia <> 0 Then
                        Ventas.RegistrarMovimiento(cn, tx, codigo, If(esNuevo, "Entrada", "Ajuste"), diferencia,
                                                   If(esNuevo, "Alta del producto", "Edición del producto"))
                    End If
                    tx.Commit()
                    Return True
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Function

End Module
