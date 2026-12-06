Imports MySql.Data.MySqlClient

''' <summary>Entradas de mercadería y ajustes de stock, siempre anotados en el kardex.</summary>
Public Module Inventario

    ''' <summary>
    ''' Suma (cantidad positiva) o resta (negativa) unidades al stock de un producto.
    ''' tipo: "Entrada" o "Ajuste". Devuelve el stock resultante.
    ''' </summary>
    Public Function Mover(codigo As String, tipo As String, cantidad As Decimal, referencia As String,
                          Optional lote As String = "", Optional vence As Date? = Nothing, Optional numerosSerie As IList(Of String) = Nothing) As Decimal
        If cantidad = 0 Then Throw New ArgumentException("La cantidad no puede ser cero.")
        If Not Cantidades.Valida(cantidad) Then Throw New ArgumentException("La cantidad tiene más de 3 decimales.")
        Dim esEntrada As Boolean = String.Equals(tipo, "Entrada", StringComparison.OrdinalIgnoreCase)
        ' Una entrada solo suma: restar es un ajuste, y eso lo hace un administrador.
        If esEntrada AndAlso cantidad < 0 Then Throw New ArgumentException("Una entrada de mercadería debe ser mayor que cero.")
        If Not esEntrada Then
            Seguridad.Exigir(Permiso.Inventario, "ajustar el stock")
        End If
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    ExigirCantidadEn(cn, tx, codigo, cantidad)
                    Dim filas As Integer = BD.EjecutarEn(cn, tx,
                        "UPDATE productos SET stock = stock + @n WHERE codigo = @c AND stock + @n >= 0 AND controla_stock = 1",
                        "@n", cantidad, "@c", codigo)
                    If filas = 0 Then
                        Throw New InvalidOperationException("No se puede: el producto no existe, es un servicio (no lleva stock) o el stock quedaría negativo.")
                    End If
                    Ventas.RegistrarMovimiento(cn, tx, codigo, tipo, cantidad, referencia)
                    Lotes.CuadrarEn(cn, tx, codigo, lote, vence, referencia)
                    ' Una entrada de un producto con número de serie trae el número de cada unidad.
                    If esEntrada Then Series.EntrarEn(cn, tx, codigo, numerosSerie, cantidad, referencia)
                    tx.Commit()
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
        Return Convert.ToDecimal(BD.Escalar("SELECT stock FROM productos WHERE codigo = @c", "@c", codigo))
    End Function

    ''' <summary>
    ''' Rechaza una cantidad con decimales para un producto que se vende por unidades enteras
    ''' (dentro de la transacción, con lo que dice la base).
    ''' </summary>
    Friend Sub ExigirCantidadEn(cn As MySqlConnection, tx As MySqlTransaction, codigo As String, cantidad As Decimal)
        If Cantidades.EsEntera(cantidad) Then Return
        Dim t As DataTable = BD.ConsultarEn(cn, tx, "SELECT descripcion, fraccionable FROM productos WHERE codigo = @c", "@c", codigo)
        If t.Rows.Count > 0 AndAlso Not Convert.ToBoolean(t.Rows(0)("fraccionable")) Then
            Throw New ArgumentException("""" & Convert.ToString(t.Rows(0)("descripcion")) & """ se maneja por unidades enteras: la cantidad no puede llevar decimales.")
        End If
    End Sub

    ''' <summary>
    ''' Ajuste por conteo físico (solo administradores): deja el stock en lo que se contó.
    ''' "leido" es el stock que se mostró al empezar a contar; si cambió mientras tanto (se
    ''' vendió o entró mercadería), no se ajusta y hay que volver a contar. Devuelve la diferencia.
    ''' </summary>
    Public Function AjustarA(codigo As String, contado As Decimal, leido As Decimal, referencia As String) As Decimal
        Seguridad.Exigir(Permiso.Inventario, "ajustar el stock")
        If contado < 0 Then Throw New ArgumentException("La cantidad contada no puede ser negativa.")
        If Not Cantidades.Valida(contado) Then Throw New ArgumentException("La cantidad contada tiene más de 3 decimales.")
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    Dim actual As Decimal
                    Dim p As DataTable = BD.ConsultarEn(cn, tx, "SELECT stock, controla_stock FROM productos WHERE codigo = @c FOR UPDATE", "@c", codigo)
                    If p.Rows.Count = 0 Then Throw New InvalidOperationException("El producto ya no existe.")
                    If Not Convert.ToBoolean(p.Rows(0)("controla_stock")) Then Throw New InvalidOperationException("Es un servicio: no lleva stock.")
                    ExigirCantidadEn(cn, tx, codigo, contado)
                    actual = Convert.ToDecimal(p.Rows(0)("stock"))
                    If actual <> leido Then
                        Throw New InvalidOperationException("El stock cambió mientras contaba (ahora el sistema dice " & Cantidades.Texto(actual) &
                                                            "). Vuelva a contar para no descuadrar el inventario.")
                    End If
                    Dim diferencia As Decimal = contado - actual
                    If diferencia <> 0 Then
                        BD.EjecutarEn(cn, tx, "UPDATE productos SET stock = @s WHERE codigo = @c", "@s", contado, "@c", codigo)
                        Ventas.RegistrarMovimiento(cn, tx, codigo, "Ajuste", diferencia, referencia)
                        Lotes.CuadrarEn(cn, tx, codigo, "", Nothing, referencia)
                    End If
                    tx.Commit()
                    Return diferencia
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Function

    ''' <summary>
    ''' Quita un producto del catálogo (solo administradores). Si ya tiene ventas o movimientos,
    ''' no se borra: se da de baja (no se vende ni se lista, pero su historial y las devoluciones
    ''' siguen funcionando) y su código de barras queda libre. Devuelve True si se borró del todo.
    ''' </summary>
    Public Function EliminarProducto(codigo As String) As Boolean
        Seguridad.Exigir(Permiso.Inventario, "eliminar productos")
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    ' El producto se bloquea primero: una venta que lo esté cobrando en otra caja
                    ' termina antes (y cuenta como historial) o espera a que se dé de baja.
                    BD.ConsultarEn(cn, tx, "SELECT codigo FROM productos WHERE codigo = @c FOR UPDATE", "@c", codigo)
                    Dim historial As Long = Convert.ToInt64(BD.ConsultarEn(cn, tx,
                        "SELECT (SELECT COUNT(*) FROM detalle_venta WHERE producto_codigo = @c) + " &
                        "(SELECT COUNT(*) FROM movimientos_inventario WHERE producto_codigo = @c) AS n", "@c", codigo).Rows(0)("n"))
                    Dim borrado As Boolean = (historial = 0)
                    ' Sus otros códigos de barras quedan libres para otro producto.
                    BD.EjecutarEn(cn, tx, "DELETE FROM codigos_producto WHERE producto_codigo = @c", "@c", codigo)
                    If borrado Then
                        BD.EjecutarEn(cn, tx, "DELETE FROM productos WHERE codigo = @c", "@c", codigo)
                    Else
                        BD.EjecutarEn(cn, tx, "UPDATE productos SET activo = 0, codigo_barras = NULL WHERE codigo = @c", "@c", codigo)
                    End If
                    tx.Commit()
                    Return borrado
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Function

    ''' <summary>
    ''' Crea o actualiza un producto (solo administradores). Al crearlo, el stock inicial queda en
    ''' el kardex como "Entrada". Al editarlo, el stock no se toca: se cambia con una entrada o un
    ''' ajuste en Inventario (así una venta hecha mientras se editaba no se pierde).
    ''' Devuelve False si se pidió actualizar un producto que no existe.
    ''' </summary>
    ''' <param name="impuesto">Tipo de impuesto del producto (ver el módulo Impuestos).</param>
    Public Function GuardarProducto(esNuevo As Boolean, codigo As String, barras As Object, descripcion As String,
                                    nombre As String, genero As String, precio As Decimal, stock As Decimal, minimo As Decimal,
                                    Optional impuesto As String = Impuestos.General) As Boolean
        Seguridad.Exigir(Permiso.Inventario, If(esNuevo, "crear productos", "modificar productos"))
        impuesto = Impuestos.Normalizar(impuesto)
        If stock < 0D OrElse minimo < 0D OrElse Not Cantidades.Valida(stock) OrElse Not Cantidades.Valida(minimo) Then
            Throw New ArgumentException("El stock y el mínimo deben ser 0 o más, con hasta " & Cantidades.Decimales & " decimales.")
        End If
        ' Un producto nuevo todavía no está marcado "por peso o medida": su stock inicial es entero.
        If esNuevo AndAlso Not Cantidades.EsEntera(stock) Then
            Throw New ArgumentException("El stock inicial debe ser entero. Para vender por peso, guarde el producto, márquelo en Más opciones y registre la entrada en Inventario.")
        End If
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    ' El código de barras no puede ser uno de los otros códigos de otro producto.
                    If barras IsNot Nothing AndAlso barras IsNot DBNull.Value AndAlso Convert.ToString(barras).Trim() <> "" Then
                        Dim otro As DataTable = BD.ConsultarEn(cn, tx, "SELECT producto_codigo FROM codigos_producto WHERE codigo = @b AND producto_codigo <> @c",
                                                               "@b", Convert.ToString(barras).Trim(), "@c", codigo)
                        If otro.Rows.Count > 0 Then
                            Throw New InvalidOperationException("El código de barras ya es de otro producto (" & Convert.ToString(otro.Rows(0)(0)) & ").")
                        End If
                    End If
                    If esNuevo Then
                        BD.EjecutarEn(cn, tx,
                            "INSERT INTO productos (codigo, codigo_barras, descripcion, nombre, genero, precio, stock, stock_minimo, impuesto) " &
                            "VALUES (@codigo, @barras, @descripcion, @nombre, @genero, @precio, @stock, @minimo, @impuesto)",
                            "@codigo", codigo, "@barras", barras, "@descripcion", descripcion, "@nombre", nombre,
                            "@genero", genero, "@precio", precio, "@stock", stock, "@minimo", minimo, "@impuesto", impuesto)
                        If stock <> 0 Then Ventas.RegistrarMovimiento(cn, tx, codigo, "Entrada", stock, "Alta del producto")
                    Else
                        Dim filas As Integer = BD.EjecutarEn(cn, tx,
                            "UPDATE productos SET codigo_barras = @barras, descripcion = @descripcion, nombre = @nombre, genero = @genero, " &
                            "precio = @precio, stock_minimo = @minimo, impuesto = @impuesto WHERE codigo = @codigo AND activo = 1",
                            "@barras", barras, "@descripcion", descripcion, "@nombre", nombre, "@genero", genero,
                            "@precio", precio, "@minimo", minimo, "@impuesto", impuesto, "@codigo", codigo)
                        If filas = 0 AndAlso BD.ConsultarEn(cn, tx, "SELECT 1 FROM productos WHERE codigo = @c AND activo = 1", "@c", codigo).Rows.Count = 0 Then
                            tx.Rollback()
                            Return False
                        End If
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
