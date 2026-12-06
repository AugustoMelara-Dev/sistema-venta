Imports System.Globalization
Imports System.IO
Imports System.IO.Compression
Imports System.Xml
Imports MySql.Data.MySqlClient

''' <summary>Lo que un producto tiene además de los datos básicos.</summary>
Public Class OpcionesProducto
    ''' <summary>False para servicios (mano de obra, recargas, envíos): se venden sin stock.</summary>
    Public ControlaStock As Boolean = True
    Public Costo As Decimal
    ''' <summary>Precio por mayor (Nothing = no tiene).</summary>
    Public PrecioMayoreo As Decimal?
    ''' <summary>Desde cuántas unidades se cobra el precio por mayor.</summary>
    Public MayoreoDesde As Integer
    ''' <summary>True si se vende por peso o medida: acepta cantidades con decimales (1.5 kg).</summary>
    Public Fraccionable As Boolean
    ''' <summary>Unidad para mostrar junto a la cantidad: kg, lb, m, l... ("" = unidades).</summary>
    Public Unidad As String = ""
    ''' <summary>True si el producto lleva lotes con vencimiento.</summary>
    Public UsaLotes As Boolean
    ''' <summary>True si cada unidad lleva número de serie o IMEI (se pide al comprar y al vender).</summary>
    Public UsaSeries As Boolean
    ''' <summary>Meses de garantía desde la venta (0 = sin garantía).</summary>
    Public GarantiaMeses As Integer
    ''' <summary>Si es un combo: los productos que lleva y cuántos de cada uno por combo.</summary>
    Public Componentes As New List(Of KeyValuePair(Of String, Decimal))()
    ''' <summary>Otros códigos de barras del mismo producto (por ejemplo, el de otro proveedor).</summary>
    Public CodigosExtra As New List(Of String)()
End Class

''' <summary>Resultado de importar productos desde un archivo.</summary>
Public Class ResultadoImportacion
    Public Creados As Integer
    Public Actualizados As Integer
    ''' <summary>Renglones que no se importaron, con el motivo ("Renglón 7: …").</summary>
    Public Errores As New List(Of String)()
End Class

''' <summary>
''' Catálogo: servicios sin stock, varios códigos de barras por producto, precio por mayor e
''' importación de productos desde Excel o CSV.
''' </summary>
Public Module Catalogo

    ''' <summary>
    ''' Precio que corresponde a la cantidad: el de mayoreo desde la cantidad indicada (si es menor
    ''' que el precio, que puede ser el de la lista del cliente).
    ''' </summary>
    Public Function PrecioPara(precio As Decimal, mayoreo As Decimal?, desde As Integer, cantidad As Decimal) As Decimal
        If mayoreo.HasValue AndAlso desde > 0 AndAlso cantidad >= desde Then Return Math.Min(mayoreo.Value, precio)
        Return precio
    End Function

    ''' <summary>Igual, con el precio de la lista de precio del cliente (0 = sin lista).</summary>
    Friend Function PrecioParaEn(cn As MySqlConnection, tx As MySqlTransaction, fila As DataRow, codigo As String, listaId As Integer, cantidad As Decimal) As Decimal
        Dim normal As Decimal = ListasPrecio.PrecioEn(cn, tx, listaId, codigo, Convert.ToDecimal(fila("precio")))
        Return PrecioPara(normal, MayoreoDe(fila), Convert.ToInt32(fila("mayoreo_desde")), cantidad)
    End Function

    ''' <summary>Igual, con los datos leídos de la base (precio_mayoreo puede ser NULL).</summary>
    Friend Function PrecioPara(fila As DataRow, cantidad As Decimal) As Decimal
        Return PrecioPara(Convert.ToDecimal(fila("precio")), MayoreoDe(fila), Convert.ToInt32(fila("mayoreo_desde")), cantidad)
    End Function

    Friend Function MayoreoDe(fila As DataRow) As Decimal?
        If fila.IsNull("precio_mayoreo") Then Return Nothing
        Return Convert.ToDecimal(fila("precio_mayoreo"))
    End Function

    ''' <summary>Columnas que la caja necesita de un producto.</summary>
    Friend Const ColumnasVenta As String =
        "p.codigo, p.descripcion, p.precio, p.stock, p.impuesto, p.controla_stock, p.precio_mayoreo, p.mayoreo_desde, p.unidad, p.fraccionable, p.usa_lotes, p.usa_series"

    ''' <summary>
    ''' Producto activo con ese código, código de barras principal o uno de sus otros códigos.
    ''' Nothing si no existe.
    ''' </summary>
    Public Function BuscarParaVender(texto As String) As DataRow
        texto = If(texto, "").Trim()
        If texto = "" Then Return Nothing
        ' Dos consultas en vez de un JOIN: así no importa la intercalación de cada tabla en bases viejas.
        Dim t As DataTable = BD.Consultar(
            "SELECT " & ColumnasVenta & " FROM productos p WHERE (p.codigo = @c OR p.codigo_barras = @c) AND p.activo = 1 LIMIT 1", "@c", texto)
        If t.Rows.Count > 0 Then Return t.Rows(0)
        Dim duenio As Object = BD.Escalar("SELECT producto_codigo FROM codigos_producto WHERE codigo = @c", "@c", texto)
        If duenio Is Nothing OrElse duenio Is DBNull.Value Then Return Nothing
        t = BD.Consultar("SELECT " & ColumnasVenta & " FROM productos p WHERE p.codigo = @c AND p.activo = 1", "@c", Convert.ToString(duenio))
        Return If(t.Rows.Count = 0, Nothing, t.Rows(0))
    End Function

    ''' <summary>Lee las opciones de un producto.</summary>
    Public Function Opciones(codigo As String) As OpcionesProducto
        Dim t As DataTable = BD.Consultar("SELECT controla_stock, costo, precio_mayoreo, mayoreo_desde, fraccionable, unidad, usa_lotes, usa_series, garantia_meses FROM productos WHERE codigo = @c", "@c", codigo)
        If t.Rows.Count = 0 Then Throw New InvalidOperationException("El producto ya no existe.")
        Dim f As DataRow = t.Rows(0)
        Dim o As New OpcionesProducto() With {
            .ControlaStock = Convert.ToBoolean(f("controla_stock")),
            .Costo = Convert.ToDecimal(f("costo")),
            .PrecioMayoreo = MayoreoDe(f),
            .MayoreoDesde = Convert.ToInt32(f("mayoreo_desde")),
            .Fraccionable = Convert.ToBoolean(f("fraccionable")),
            .Unidad = Convert.ToString(f("unidad")),
            .UsaLotes = Convert.ToBoolean(f("usa_lotes")),
            .UsaSeries = Convert.ToBoolean(f("usa_series")),
            .GarantiaMeses = Convert.ToInt32(f("garantia_meses"))}
        o.Componentes.AddRange(Combos.Componentes(codigo))
        For Each r As DataRow In BD.Consultar("SELECT codigo FROM codigos_producto WHERE producto_codigo = @c ORDER BY codigo", "@c", codigo).Rows
            o.CodigosExtra.Add(Convert.ToString(r("codigo")))
        Next
        Return o
    End Function

    ''' <summary>Guarda las opciones de un producto (quien maneja el inventario).</summary>
    Public Sub GuardarOpciones(codigo As String, o As OpcionesProducto)
        If o Is Nothing Then Throw New ArgumentNullException(NameOf(o))
        Seguridad.Exigir(Permiso.Inventario, "modificar productos")
        If o.Costo < 0D Then Throw New ArgumentException("El costo no puede ser negativo.")
        If o.PrecioMayoreo.HasValue Then
            If o.PrecioMayoreo.Value <= 0D Then Throw New ArgumentException("El precio por mayor debe ser mayor que cero.")
            If o.MayoreoDesde < 2 Then Throw New ArgumentException("El precio por mayor se cobra desde 2 unidades o más.")
        End If
        Dim unidad As String = If(o.Unidad, "").Trim()
        Dim esCombo As Boolean = o.Componentes IsNot Nothing AndAlso o.Componentes.Any(Function(c) Not String.IsNullOrWhiteSpace(c.Key))
        If esCombo AndAlso o.ControlaStock Then Throw New ArgumentException("Un combo no lleva stock propio (descuenta el de sus productos): desmarque ""Lleva stock"".")
        If o.UsaLotes AndAlso Not o.ControlaStock Then Throw New ArgumentException("Solo un producto que lleva stock puede llevar lotes.")
        If o.UsaSeries AndAlso (Not o.ControlaStock OrElse o.Fraccionable) Then
            Throw New ArgumentException("Solo un producto que lleva stock y se vende por unidades enteras puede llevar número de serie.")
        End If
        If o.GarantiaMeses < 0 OrElse o.GarantiaMeses > 120 Then Throw New ArgumentException("La garantía va de 0 a 120 meses.")
        If unidad.Length > 10 Then Throw New ArgumentException("La unidad es muy larga (máximo 10 letras: kg, lb, m, l...).")
        Dim codigos As List(Of String) = If(o.CodigosExtra, New List(Of String)()).
            Select(Function(c) If(c, "").Trim()).Where(Function(c) c <> "").Distinct(StringComparer.OrdinalIgnoreCase).ToList()
        For Each c As String In codigos
            If c.Length > 64 Then Throw New ArgumentException("El código """ & c & """ es muy largo (máximo 64 caracteres).")
        Next
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    Dim p As DataTable = BD.ConsultarEn(cn, tx, "SELECT codigo_barras, stock, usa_series FROM productos WHERE codigo = @c AND activo = 1 FOR UPDATE", "@c", codigo)
                    If p.Rows.Count = 0 Then Throw New InvalidOperationException("El producto ya no existe.")
                    ' Las unidades que ya hay no tienen número: para empezar a llevarlos, el stock está en cero
                    ' y lo que llega se registra con sus números.
                    If o.UsaSeries AndAlso Not Convert.ToBoolean(p.Rows(0)("usa_series")) AndAlso Convert.ToDecimal(p.Rows(0)("stock")) <> 0D Then
                        Throw New InvalidOperationException("Para llevar número de serie, primero ajuste el stock a cero en Inventario y luego registre la entrada con el número de cada unidad.")
                    End If
                    ' Un producto con existencias no pasa a servicio: primero se ajusta el stock a cero.
                    Dim stock As Decimal = Convert.ToDecimal(p.Rows(0)("stock"))
                    If Not o.ControlaStock AndAlso stock <> 0D Then
                        Throw New InvalidOperationException("Para venderlo sin stock (servicio), primero ajuste su stock a cero en Inventario.")
                    End If
                    If Not o.ControlaStock AndAlso BD.ConsultarEn(cn, tx, "SELECT 1 FROM componentes_producto WHERE componente_codigo = @c LIMIT 1", "@c", codigo).Rows.Count > 0 Then
                        Throw New InvalidOperationException("Este producto va dentro de un combo: tiene que llevar stock.")
                    End If
                    ' Un producto con medio kilo en stock no puede pasar a venderse solo por unidades.
                    If Not o.Fraccionable AndAlso Not Cantidades.EsEntera(stock) Then
                        Throw New InvalidOperationException("Su stock tiene decimales (" & Cantidades.Texto(stock) & "): para venderlo por unidades enteras, primero ajuste el stock a un número entero en Inventario.")
                    End If
                    For Each c As String In codigos
                        Dim duenio As String = DuenioDelCodigo(cn, tx, c)
                        If duenio <> "" AndAlso Not String.Equals(duenio, codigo, StringComparison.OrdinalIgnoreCase) Then
                            Throw New InvalidOperationException("El código """ & c & """ ya es del producto " & duenio & ".")
                        End If
                        If String.Equals(c, Convert.ToString(p.Rows(0)("codigo_barras")), StringComparison.OrdinalIgnoreCase) Then
                            Throw New ArgumentException("El código """ & c & """ ya es el código de barras principal de este producto.")
                        End If
                    Next
                    BD.EjecutarEn(cn, tx,
                        "UPDATE productos SET controla_stock = @s, costo = @costo, precio_mayoreo = @pm, mayoreo_desde = @md, " &
                        "fraccionable = @fr, unidad = @u, usa_lotes = @lo, usa_series = @se, garantia_meses = @ga WHERE codigo = @c",
                        "@s", If(o.ControlaStock, 1, 0), "@costo", o.Costo, "@fr", If(o.Fraccionable, 1, 0), "@u", unidad, "@lo", If(o.UsaLotes, 1, 0),
                        "@se", If(o.UsaSeries, 1, 0), "@ga", o.GarantiaMeses,
                        "@pm", If(o.PrecioMayoreo.HasValue, CObj(o.PrecioMayoreo.Value), CObj(DBNull.Value)),
                        "@md", If(o.PrecioMayoreo.HasValue, o.MayoreoDesde, 0), "@c", codigo)
                    Combos.GuardarEn(cn, tx, codigo, o.Componentes)
                    ' Al empezar a llevar lotes, lo que ya hay queda como "sin lote".
                    Lotes.CuadrarEn(cn, tx, codigo, "", Nothing, "Existencia al activar lotes")
                    BD.EjecutarEn(cn, tx, "DELETE FROM codigos_producto WHERE producto_codigo = @c", "@c", codigo)
                    For Each c As String In codigos
                        BD.EjecutarEn(cn, tx, "INSERT INTO codigos_producto (codigo, producto_codigo) VALUES (@x, @c)", "@x", c, "@c", codigo)
                    Next
                    tx.Commit()
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Sub

    ''' <summary>
    ''' Crea las variantes de un producto (tallas, colores, sabores): un producto por variante, con
    ''' el código del producto base más "-1", "-2"… (el siguiente libre), la descripción del base más
    ''' la variante, y el mismo precio, costo, categoría, impuesto y opciones. Empiezan sin stock:
    ''' lo que llega se registra con una compra o una entrada. Devuelve los códigos creados.
    ''' </summary>
    Public Function CrearVariantes(codigoBase As String, variantes As IEnumerable(Of String)) As List(Of String)
        Seguridad.Exigir(Permiso.Inventario, "crear productos")
        Dim nombres As List(Of String) = If(variantes, Enumerable.Empty(Of String)()).
            Select(Function(v) If(v, "").Trim()).Where(Function(v) v <> "").Distinct(StringComparer.OrdinalIgnoreCase).ToList()
        If nombres.Count = 0 Then Throw New ArgumentException("Escriba al menos una variante (por ejemplo: Rojo, Azul, Talla S).")
        If nombres.Count > 50 Then Throw New ArgumentException("Son demasiadas variantes de una vez (máximo 50).")
        Dim creados As New List(Of String)()
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    Dim b As DataTable = BD.ConsultarEn(cn, tx, "SELECT codigo, descripcion FROM productos WHERE codigo = @c AND activo = 1", "@c", codigoBase)
                    If b.Rows.Count = 0 Then Throw New InvalidOperationException("El producto base ya no existe.")
                    If Combos.EsComboEn(cn, tx, codigoBase) Then Throw New InvalidOperationException("Un combo no tiene variantes.")
                    Dim baseCodigo As String = Convert.ToString(b.Rows(0)("codigo"))
                    Dim baseDescripcion As String = Convert.ToString(b.Rows(0)("descripcion"))
                    Dim n As Integer = 0
                    For Each v As String In nombres
                        Dim codigo As String
                        Do
                            n += 1
                            codigo = baseCodigo & "-" & n.ToString(CultureInfo.InvariantCulture)
                            If codigo.Length > 30 Then Throw New ArgumentException("El código del producto base es muy largo para agregarle ""-" & n & """ (máximo 30 caracteres).")
                        Loop While DuenioDelCodigo(cn, tx, codigo) <> "" OrElse
                                   BD.ConsultarEn(cn, tx, "SELECT 1 FROM productos WHERE codigo = @c", "@c", codigo).Rows.Count > 0
                        Dim descripcion As String = Proveedores.Corto(baseDescripcion & " " & v, 255)
                        If BD.ConsultarEn(cn, tx, "SELECT 1 FROM productos WHERE descripcion = @d AND activo = 1", "@d", descripcion).Rows.Count > 0 Then
                            Throw New InvalidOperationException("Ya existe un producto """ & descripcion & """.")
                        End If
                        BD.EjecutarEn(cn, tx,
                            "INSERT INTO productos (codigo, codigo_barras, descripcion, nombre, genero, precio, stock, stock_minimo, costo, impuesto, activo, " &
                            "controla_stock, precio_mayoreo, mayoreo_desde, unidad, fraccionable, usa_lotes, usa_series, garantia_meses) " &
                            "SELECT @n, NULL, @d, nombre, genero, precio, 0, stock_minimo, costo, impuesto, 1, " &
                            "controla_stock, precio_mayoreo, mayoreo_desde, unidad, fraccionable, usa_lotes, usa_series, garantia_meses FROM productos WHERE codigo = @c",
                            "@n", codigo, "@d", descripcion, "@c", baseCodigo)
                        creados.Add(codigo)
                    Next
                    tx.Commit()
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
        Return creados
    End Function

    ''' <summary>Producto que ya usa ese código (como código, código de barras u otro código), o "".</summary>
    Friend Function DuenioDelCodigo(cn As MySqlConnection, tx As MySqlTransaction, texto As String) As String
        Dim t As DataTable = BD.ConsultarEn(cn, tx, "SELECT codigo FROM productos WHERE codigo = @c OR codigo_barras = @c LIMIT 1", "@c", texto)
        If t.Rows.Count = 0 Then t = BD.ConsultarEn(cn, tx, "SELECT producto_codigo FROM codigos_producto WHERE codigo = @c", "@c", texto)
        Return If(t.Rows.Count = 0, "", Convert.ToString(t.Rows(0)(0)))
    End Function

    ' ------------------------------------------------------------------ importación

    ''' <summary>Columnas que entiende la importación (la primera fila del archivo las nombra).</summary>
    Public ReadOnly ColumnasImportacion As String() =
        {"codigo", "codigo_barras", "descripcion", "nombre", "categoria", "precio", "costo", "stock", "stock_minimo", "impuesto"}

    ''' <summary>Plantilla vacía para llenar en Excel.</summary>
    Public Sub GuardarPlantilla(ruta As String)
        Dim t As New DataTable("Productos")
        For Each c As String In ColumnasImportacion
            t.Columns.Add(c, GetType(String))
        Next
        t.Rows.Add("P001", "7501234567890", "Gaseosa 600 ml", "Gaseosa", "Bebidas", "25.00", "18.50", "24", "6", "general")
        Xlsx.Guardar(ruta, New List(Of KeyValuePair(Of String, DataTable)) From {New KeyValuePair(Of String, DataTable)("Productos", t)})
    End Sub

    ''' <summary>Lee un .xlsx (la primera hoja) o un .csv como filas de texto.</summary>
    Public Function LeerArchivo(ruta As String) As List(Of String())
        If String.Equals(Path.GetExtension(ruta), ".xlsx", StringComparison.OrdinalIgnoreCase) Then Return LeerXlsx(ruta)
        Return LeerCsv(File.ReadAllText(ruta))
    End Function

    ''' <summary>
    ''' Crea los productos que no existen y actualiza los que ya están (por código). Al actualizar,
    ''' el stock no se toca (se cambia con una entrada o un ajuste); al crear, el stock inicial va
    ''' al kardex. Los renglones con errores se saltan y se informan.
    ''' </summary>
    Public Function Importar(filas As IList(Of String())) As ResultadoImportacion
        Seguridad.Exigir(Permiso.Inventario, "importar productos")
        Dim r As New ResultadoImportacion()
        If filas Is Nothing OrElse filas.Count = 0 Then Throw New ArgumentException("El archivo está vacío.")
        Dim encabezado As String() = filas(0).Select(Function(c) NormalizarEncabezado(c)).ToArray()
        Dim col As New Dictionary(Of String, Integer)()
        For i As Integer = 0 To encabezado.Length - 1
            If ColumnasImportacion.Contains(encabezado(i)) AndAlso Not col.ContainsKey(encabezado(i)) Then col(encabezado(i)) = i
        Next
        For Each necesaria As String In {"codigo", "descripcion", "precio"}
            If Not col.ContainsKey(necesaria) Then
                Throw New ArgumentException("Falta la columna """ & necesaria & """. La primera fila debe tener los nombres: " & String.Join(", ", ColumnasImportacion) & ".")
            End If
        Next
        Dim valor As Func(Of String(), String, String) = Function(fila As String(), nombre As String) As String
                        Dim i As Integer
                        If Not col.TryGetValue(nombre, i) OrElse i >= fila.Length Then Return ""
                        Return If(fila(i), "").Trim()
                    End Function
        Dim vistos As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For n As Integer = 1 To filas.Count - 1
            Dim fila As String() = filas(n)
            If fila.All(Function(c) String.IsNullOrWhiteSpace(c)) Then Continue For
            Dim renglon As String = "Renglón " & (n + 1).ToString() & ": "
            Try
                Dim codigo As String = valor(fila, "codigo")
                Dim descripcion As String = valor(fila, "descripcion")
                If codigo = "" Then Throw New ArgumentException("falta el código.")
                If codigo.Length > 30 Then Throw New ArgumentException("el código pasa de 30 caracteres.")
                If descripcion = "" Then Throw New ArgumentException("falta la descripción.")
                If Not vistos.Add(codigo) Then Throw New ArgumentException("el código " & codigo & " está repetido en el archivo.")
                Dim precio As Decimal = Numero(valor(fila, "precio"), "precio")
                If precio < 0D Then Throw New ArgumentException("el precio no puede ser negativo.")
                Dim costo As Decimal = If(valor(fila, "costo") = "", 0D, Numero(valor(fila, "costo"), "costo"))
                If costo < 0D Then Throw New ArgumentException("el costo no puede ser negativo.")
                Dim stock As Integer = If(valor(fila, "stock") = "", 0, Entero(valor(fila, "stock"), "stock"))
                Dim minimo As Integer = If(valor(fila, "stock_minimo") = "", 5, Entero(valor(fila, "stock_minimo"), "stock_minimo"))
                If stock < 0 OrElse minimo < 0 Then Throw New ArgumentException("el stock no puede ser negativo.")
                Dim barras As String = valor(fila, "codigo_barras")
                If barras.Length > 64 Then Throw New ArgumentException("el código de barras pasa de 64 caracteres.")
                Dim nombre As String = valor(fila, "nombre")
                Dim categoria As String = valor(fila, "categoria")
                Dim impuesto As String = If(valor(fila, "impuesto") = "", Impuestos.General, valor(fila, "impuesto").ToLowerInvariant())
                If impuesto <> Impuestos.General AndAlso impuesto <> Impuestos.Especial AndAlso impuesto <> Impuestos.Exento Then
                    Throw New ArgumentException("el impuesto debe ser general, especial o exento.")
                End If
                If ImportarUno(codigo, If(barras = "", Nothing, barras), Limitar(descripcion, 255), Limitar(nombre, 150), Limitar(categoria, 80),
                               precio, costo, stock, minimo, impuesto) Then
                    r.Creados += 1
                Else
                    r.Actualizados += 1
                End If
            Catch ex As Exception When TypeOf ex Is ArgumentException OrElse TypeOf ex Is InvalidOperationException
                r.Errores.Add(renglon & ex.Message)
            Catch ex As MySqlException When ex.Number = 1062
                r.Errores.Add(renglon & "el código de barras ya es de otro producto.")
            End Try
        Next
        If r.Creados + r.Actualizados > 0 Then
            Seguridad.Anotar("Importación", r.Creados & " productos creados y " & r.Actualizados & " actualizados desde un archivo", "")
        End If
        Return r
    End Function

    ''' <summary>Crea (True) o actualiza (False) un producto importado, en su propia transacción.</summary>
    Private Function ImportarUno(codigo As String, barras As String, descripcion As String, nombre As String, categoria As String,
                                 precio As Decimal, costo As Decimal, stock As Integer, minimo As Integer, impuesto As String) As Boolean
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    If barras IsNot Nothing Then
                        Dim duenio As String = DuenioDelCodigo(cn, tx, barras)
                        If duenio <> "" AndAlso Not String.Equals(duenio, codigo, StringComparison.OrdinalIgnoreCase) Then
                            Throw New InvalidOperationException("el código de barras " & barras & " ya es del producto " & duenio & ".")
                        End If
                    End If
                    If categoria <> "" Then
                        If BD.ConsultarEn(cn, tx, "SELECT 1 FROM genero WHERE nombre = @n", "@n", categoria).Rows.Count = 0 Then
                            BD.EjecutarEn(cn, tx, "INSERT INTO genero (codigo, nombre) VALUES (@c, @n)",
                                          "@c", "C" & Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant(), "@n", categoria)
                        End If
                    End If
                    Dim existe As DataTable = BD.ConsultarEn(cn, tx, "SELECT activo FROM productos WHERE codigo = @c FOR UPDATE", "@c", codigo)
                    Dim creado As Boolean = existe.Rows.Count = 0
                    If creado Then
                        BD.EjecutarEn(cn, tx,
                            "INSERT INTO productos (codigo, codigo_barras, descripcion, nombre, genero, precio, costo, stock, stock_minimo, impuesto) " &
                            "VALUES (@c, @b, @d, @n, @g, @p, @costo, @s, @m, @i)",
                            "@c", codigo, "@b", If(barras Is Nothing, CObj(DBNull.Value), CObj(barras)), "@d", descripcion, "@n", nombre,
                            "@g", categoria, "@p", precio, "@costo", costo, "@s", stock, "@m", minimo, "@i", impuesto)
                        If stock <> 0 Then Ventas.RegistrarMovimiento(cn, tx, codigo, "Entrada", stock, "Importación")
                    Else
                        If Not Convert.ToBoolean(existe.Rows(0)("activo")) Then
                            Throw New InvalidOperationException("el producto " & codigo & " está dado de baja.")
                        End If
                        BD.EjecutarEn(cn, tx,
                            "UPDATE productos SET codigo_barras = IFNULL(@b, codigo_barras), descripcion = @d, nombre = @n, " &
                            "genero = IF(@g = '', genero, @g), precio = @p, costo = IF(@costo > 0, @costo, costo), stock_minimo = @m, impuesto = @i WHERE codigo = @c",
                            "@b", If(barras Is Nothing, CObj(DBNull.Value), CObj(barras)), "@d", descripcion, "@n", nombre, "@g", categoria,
                            "@p", precio, "@costo", costo, "@m", minimo, "@i", impuesto, "@c", codigo)
                    End If
                    tx.Commit()
                    Return creado
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Function

    Private Function Limitar(texto As String, largo As Integer) As String
        Return If(texto.Length > largo, texto.Substring(0, largo), texto)
    End Function

    Private Function NormalizarEncabezado(texto As String) As String
        Dim t As String = If(texto, "").Trim().ToLowerInvariant().Replace(" ", "_")
        Dim sinTildes As New Text.StringBuilder()
        For Each c As Char In t.Normalize(Text.NormalizationForm.FormD)
            If CharUnicodeInfo.GetUnicodeCategory(c) <> UnicodeCategory.NonSpacingMark Then sinTildes.Append(c)
        Next
        t = sinTildes.ToString()
        Select Case t
            Case "codigo_de_barras", "barras" : Return "codigo_barras"
            Case "genero", "categoría" : Return "categoria"
            Case "minimo", "stock_min" : Return "stock_minimo"
            Case Else : Return t
        End Select
    End Function

    ''' <summary>Número escrito con punto decimal (y, si hace falta, coma de miles), o con coma decimal.</summary>
    Friend Function Numero(texto As String, nombre As String) As Decimal
        Dim t As String = texto.Replace("L", "").Replace("$", "").Replace(" ", "").Trim()
        Dim d As Decimal
        If t.Contains(",") AndAlso Not t.Contains(".") AndAlso t.IndexOf(","c) = t.LastIndexOf(","c) AndAlso t.Length - t.IndexOf(","c) - 1 <> 3 Then
            t = t.Replace(","c, "."c)
        End If
        If Decimal.TryParse(t, NumberStyles.Number, CultureInfo.InvariantCulture, d) Then Return Math.Round(d, 2, MidpointRounding.AwayFromZero)
        Throw New ArgumentException(nombre & " no es un número: """ & texto & """.")
    End Function

    Private Function Entero(texto As String, nombre As String) As Integer
        Dim d As Decimal = Numero(texto, nombre)
        If d <> Decimal.Truncate(d) Then Throw New ArgumentException(nombre & " debe ser un número entero: """ & texto & """.")
        If d > Integer.MaxValue OrElse d < Integer.MinValue Then Throw New ArgumentException(nombre & " es demasiado grande.")
        Return CInt(d)
    End Function

    ''' <summary>CSV con coma o punto y coma (el que use el encabezado), con comillas dobles.</summary>
    Friend Function LeerCsv(texto As String) As List(Of String())
        Dim filas As New List(Of String())()
        texto = If(texto, "").TrimStart(ChrW(&HFEFF))
        Dim primera As String = texto.Split({vbLf}, 2, StringSplitOptions.None)(0)
        Dim sep As Char = If(primera.Count(Function(c) c = ";"c) > primera.Count(Function(c) c = ","c), ";"c, ","c)
        Dim actual As New List(Of String)()
        Dim campo As New Text.StringBuilder()
        Dim enComillas As Boolean = False
        Dim i As Integer = 0
        While i < texto.Length
            Dim c As Char = texto(i)
            If enComillas Then
                If c = """"c Then
                    If i + 1 < texto.Length AndAlso texto(i + 1) = """"c Then
                        campo.Append(""""c)
                        i += 1
                    Else
                        enComillas = False
                    End If
                Else
                    campo.Append(c)
                End If
            ElseIf c = """"c Then
                enComillas = True
            ElseIf c = sep Then
                actual.Add(campo.ToString()) : campo.Clear()
            ElseIf c = ControlChars.Lf OrElse c = ControlChars.Cr Then
                If c = ControlChars.Cr AndAlso i + 1 < texto.Length AndAlso texto(i + 1) = ControlChars.Lf Then i += 1
                actual.Add(campo.ToString()) : campo.Clear()
                filas.Add(actual.ToArray()) : actual.Clear()
            Else
                campo.Append(c)
            End If
            i += 1
        End While
        If campo.Length > 0 OrElse actual.Count > 0 Then
            actual.Add(campo.ToString())
            filas.Add(actual.ToArray())
        End If
        Return filas
    End Function

    ''' <summary>Primera hoja de un .xlsx como texto (textos compartidos, en línea, números y fórmulas ya calculadas).</summary>
    Friend Function LeerXlsx(ruta As String) As List(Of String())
        Using fs As New FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite), zip As New ZipArchive(fs, ZipArchiveMode.Read)
            Dim compartidos As New List(Of String)()
            Dim ss As ZipArchiveEntry = zip.GetEntry("xl/sharedStrings.xml")
            Dim ns As String = "http://schemas.openxmlformats.org/spreadsheetml/2006/main"
            If ss IsNot Nothing Then
                Dim doc As New XmlDocument() With {.XmlResolver = Nothing}
                Using s As Stream = ss.Open()
                    doc.Load(s)
                End Using
                Dim m As New XmlNamespaceManager(doc.NameTable)
                m.AddNamespace("x", ns)
                For Each si As XmlNode In doc.SelectNodes("//x:si", m)
                    compartidos.Add(String.Concat(si.SelectNodes(".//x:t", m).Cast(Of XmlNode)().Select(Function(n) n.InnerText)))
                Next
            End If
            Dim hoja As ZipArchiveEntry = PrimeraHoja(zip)
            If hoja Is Nothing Then Throw New InvalidDataException("El archivo de Excel no tiene hojas.")
            Dim d As New XmlDocument() With {.XmlResolver = Nothing}
            Using s As Stream = hoja.Open()
                d.Load(s)
            End Using
            Dim mg As New XmlNamespaceManager(d.NameTable)
            mg.AddNamespace("x", ns)
            Dim filas As New List(Of String())()
            For Each row As XmlNode In d.SelectNodes("//x:sheetData/x:row", mg)
                Dim celdas As New List(Of String)()
                Dim siguiente As Integer = 0
                For Each c As XmlElement In row.SelectNodes("x:c", mg)
                    Dim columna As Integer = ColumnaDe(c.GetAttribute("r"), siguiente)
                    While celdas.Count < columna
                        celdas.Add("")
                    End While
                    Dim tipo As String = c.GetAttribute("t")
                    Dim v As XmlNode = c.SelectSingleNode("x:v", mg)
                    Dim texto As String
                    Select Case tipo
                        Case "s"
                            Dim k As Integer
                            texto = If(v IsNot Nothing AndAlso Integer.TryParse(v.InnerText, k) AndAlso k >= 0 AndAlso k < compartidos.Count, compartidos(k), "")
                        Case "inlineStr"
                            texto = String.Concat(c.SelectNodes(".//x:t", mg).Cast(Of XmlNode)().Select(Function(n) n.InnerText))
                        Case Else
                            texto = If(v Is Nothing, "", v.InnerText)
                    End Select
                    celdas.Add(texto)
                    siguiente = columna + 1
                Next
                filas.Add(celdas.ToArray())
            Next
            Return filas
        End Using
    End Function

    Private Function PrimeraHoja(zip As ZipArchive) As ZipArchiveEntry
        Dim e As ZipArchiveEntry = zip.GetEntry("xl/worksheets/sheet1.xml")
        If e IsNot Nothing Then Return e
        Return zip.Entries.Where(Function(x) x.FullName.StartsWith("xl/worksheets/", StringComparison.OrdinalIgnoreCase) AndAlso
                                             x.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)).
                           OrderBy(Function(x) x.FullName, StringComparer.Ordinal).FirstOrDefault()
    End Function

    ''' <summary>Columna (desde 0) de una referencia como "C7"; sin referencia, la siguiente.</summary>
    Private Function ColumnaDe(referencia As String, siguiente As Integer) As Integer
        If String.IsNullOrEmpty(referencia) Then Return siguiente
        Dim n As Integer = 0
        For Each ch As Char In referencia.ToUpperInvariant()
            If ch < "A"c OrElse ch > "Z"c Then Exit For
            n = n * 26 + (AscW(ch) - AscW("A"c) + 1)
        Next
        Return If(n = 0, siguiente, n - 1)
    End Function

End Module
