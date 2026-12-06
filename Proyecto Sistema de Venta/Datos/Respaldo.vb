Imports System.IO
Imports System.IO.Compression
Imports MySql.Data.MySqlClient

''' <summary>
''' Copias de seguridad de la base de datos, sin depender de mysqldump ni de XAMPP.
''' Una copia es un archivo .respaldo (XML comprimido) con todas las tablas y sus datos; se escribe
''' y se lee de a tandas, así que sirve para bases con millones de filas.
''' El programa hace una copia automática al día y otra al cerrar la caja, y conserva
''' las últimas N (Configuración → Copias de seguridad).
''' </summary>
Public Module Respaldo

    Private Const Marca As String = "SistemaVentaPcPlanet"
    Private Const Version As String = "1"
    Public Const Extension As String = ".respaldo"

    ''' <summary>Horas que pueden pasar sin copia antes de que se haga una automática.</summary>
    Public Const HorasEntreCopias As Integer = 20

    ''' <summary>Tablas del sistema, en orden (las que dependen de otras van después).</summary>
    Private ReadOnly Tablas As String() = {
        "usuarios", "roles_permisos", "cajas", "genero", "productos", "codigos_producto", "componentes_producto", "lotes", "listas_precio", "precios_lista", "clientes", "turnos_caja", "ventas",
        "detalle_venta", "componentes_vendidos", "series", "mesas", "comandas", "detalle_comanda", "pagos", "devoluciones", "detalle_devolucion", "movimientos_caja", "movimientos_inventario",
        "proveedores", "pedidos_compra", "detalle_pedido", "compras", "detalle_compra", "cuenta_cliente", "pagos_proveedor",
        "cotizaciones", "detalle_cotizacion", "apartados", "detalle_apartado", "abonos_apartado",
        "ajustes", "fiscal_autorizaciones", "fiscal_documentos", "bitacora"}

    ''' <summary>
    ''' Configuración que se deja como está si la copia es de una versión que no la tenía (así una
    ''' copia vieja no deja a los cajeros sin permiso de vender ni a las computadoras sin caja).
    ''' </summary>
    Private ReadOnly ConservarSiFalta As String() = {"roles_permisos", "cajas"}

    ''' <summary>Filas que se leen y se escriben de una vez al copiar o restaurar.</summary>
    Private Const FilasPorTanda As Integer = 2000

    ''' <summary>
    ''' Guarda una copia completa en el archivo indicado. Va tabla por tabla y de a
    ''' <see cref="FilasPorTanda"/> filas: con un millón de ventas no carga la base entera en memoria.
    ''' El archivo es el mismo XML de siempre (el de DataSet.WriteXml con su esquema): las copias
    ''' nuevas se restauran también con versiones anteriores del programa.
    ''' </summary>
    Public Sub Crear(archivo As String)
        Dim ds As New DataSet("respaldo")
        ds.ExtendedProperties("sistema") = Marca
        ds.ExtendedProperties("version") = Version
        ds.ExtendedProperties("fecha") = DateTime.Now.ToString("o")
        ds.ExtendedProperties("base") = AppConfig.BdNombre
        ds.ExtendedProperties("esquema") = BD.VersionEsquema.ToString(Globalization.CultureInfo.InvariantCulture)
        ds.ExtendedProperties("tienda") = TiendaId()

        Dim carpeta As String = Path.GetDirectoryName(archivo)
        If carpeta <> "" AndAlso Not Directory.Exists(carpeta) Then Directory.CreateDirectory(carpeta)
        ' Se escribe en un temporal y luego se renombra: una copia a medias nunca queda con el nombre final.
        Dim temporal As String = archivo & ".tmp"
        Try
            Using cn As MySqlConnection = BD.Abrir()
                ' Una sola transacción de lectura: todas las tablas salen del mismo momento.
                Using cmd As New MySqlCommand("START TRANSACTION WITH CONSISTENT SNAPSHOT", cn)
                    cmd.ExecuteNonQuery()
                End Using
                ' Primero la forma de cada tabla (columnas y tipos, sin filas): es el esquema del archivo.
                For Each tabla As String In Tablas
                    Using da As New MySqlDataAdapter("SELECT * FROM `" & tabla & "` LIMIT 0", cn)
                        Dim t As New DataTable(tabla)
                        da.Fill(t)
                        ds.Tables.Add(t)
                    End Using
                Next

                ' Sin tocar los saltos de línea de los datos y sin declaración: igual que DataSet.WriteXml.
                Dim ajustes As New Xml.XmlWriterSettings() With {
                    .Encoding = New Text.UTF8Encoding(False), .Indent = False,
                    .NewLineHandling = Xml.NewLineHandling.None, .OmitXmlDeclaration = True}
                Using fs As New FileStream(temporal, FileMode.Create, FileAccess.Write)
                    Using gz As New GZipStream(fs, CompressionLevel.Optimal)
                        Using w As Xml.XmlWriter = Xml.XmlWriter.Create(gz, ajustes)
                            w.WriteStartElement(ds.DataSetName)
                            w.WriteRaw(SinDeclaracion(ds.GetXmlSchema()))
                            For Each t As DataTable In ds.Tables
                                Using cmd As New MySqlCommand("SELECT * FROM `" & t.TableName & "`", cn)
                                    cmd.CommandTimeout = 0
                                    Using r As MySqlDataReader = cmd.ExecuteReader()
                                        Dim valores(r.FieldCount - 1) As Object
                                        t.BeginLoadData()
                                        While r.Read()
                                            r.GetValues(valores)
                                            t.LoadDataRow(valores, True)
                                            If t.Rows.Count >= FilasPorTanda Then EscribirFilas(w, ds, t)
                                        End While
                                        EscribirFilas(w, ds, t)
                                        t.EndLoadData()
                                    End Using
                                End Using
                            Next
                            w.WriteEndElement()
                        End Using
                    End Using
                End Using

                Using cmd As New MySqlCommand("COMMIT", cn)
                    cmd.ExecuteNonQuery()
                End Using
            End Using
            If File.Exists(archivo) Then File.Delete(archivo)
            File.Move(temporal, archivo)
        Catch
            Try
                If File.Exists(temporal) Then File.Delete(temporal)
            Catch
            End Try
            Throw
        End Try
    End Sub

    ''' <summary>
    ''' Escribe las filas que tiene ahora la tabla con el mismo formato que DataSet.WriteXml
    ''' (las demás tablas están vacías) y la vacía.
    ''' </summary>
    Private Sub EscribirFilas(w As Xml.XmlWriter, ds As DataSet, t As DataTable)
        If t.Rows.Count = 0 Then Return
        Dim xml As String = ds.GetXml()
        Dim desde As Integer = xml.IndexOf(">"c) + 1                    ' después de <respaldo>
        Dim hasta As Integer = xml.LastIndexOf("</", StringComparison.Ordinal)
        w.WriteRaw(xml.Substring(desde, hasta - desde))
        t.Clear()
    End Sub

    Private Function SinDeclaracion(xml As String) As String
        If xml.StartsWith("<?xml", StringComparison.Ordinal) Then Return xml.Substring(xml.IndexOf("?>", StringComparison.Ordinal) + 2)
        Return xml
    End Function

    Private Function LectorXml(gz As Stream) As Xml.XmlReader
        Return Xml.XmlReader.Create(gz, New Xml.XmlReaderSettings() With {
            .IgnoreWhitespace = True, .IgnoreComments = True, .DtdProcessing = Xml.DtdProcessing.Prohibit, .XmlResolver = Nothing})
    End Function

    Private Function EsEsquema(r As Xml.XmlReader) As Boolean
        Return r.NodeType = Xml.XmlNodeType.Element AndAlso r.LocalName = "schema" AndAlso r.NamespaceURI = "http://www.w3.org/2001/XMLSchema"
    End Function

    Private Function Danado() As InvalidOperationException
        Return New InvalidOperationException("El archivo no es una copia de seguridad de este sistema o está dañado.")
    End Function

    ''' <summary>
    ''' Lee el encabezado de un archivo de copia (fecha, versión, negocio y las tablas que trae,
    ''' sin sus filas) y comprueba que sea de este sistema. Es rápido aunque la copia sea enorme.
    ''' </summary>
    Public Function Leer(archivo As String) As DataSet
        Dim ds As New DataSet()
        Try
            Using fs As New FileStream(archivo, FileMode.Open, FileAccess.Read)
                Using gz As New GZipStream(fs, CompressionMode.Decompress)
                    Using r As Xml.XmlReader = LectorXml(gz)
                        r.MoveToContent()
                        r.Read()
                        While Not r.EOF AndAlso r.NodeType <> Xml.XmlNodeType.Element
                            r.Read()
                        End While
                        If Not EsEsquema(r) Then Throw Danado()
                        Using esquema As Xml.XmlReader = r.ReadSubtree()
                            ds.ReadXmlSchema(esquema)
                        End Using
                    End Using
                End Using
            End Using
        Catch ex As Exception When TypeOf ex Is InvalidDataException OrElse TypeOf ex Is Xml.XmlException OrElse
                                   TypeOf ex Is Xml.Schema.XmlSchemaException OrElse TypeOf ex Is ArgumentException
            Throw Danado()
        End Try
        If Not String.Equals(Convert.ToString(ds.ExtendedProperties("sistema")), Marca, StringComparison.Ordinal) OrElse
           Not ds.Tables.Contains("usuarios") OrElse Not ds.Tables.Contains("ventas") Then
            Throw Danado()
        End If
        Return ds
    End Function

    ''' <summary>
    ''' Lee la copia entera para comprobar que el archivo está completo (un archivo cortado o
    ''' dañado falla al descomprimir o al leer el XML). Devuelve cuántas filas trae.
    ''' </summary>
    Public Function Comprobar(archivo As String) As Long
        Dim esquema As DataSet = Leer(archivo)
        Dim filas As Long = 0
        Try
            Using fs As New FileStream(archivo, FileMode.Open, FileAccess.Read)
                Using gz As New GZipStream(fs, CompressionMode.Decompress)
                    Using r As Xml.XmlReader = LectorXml(gz)
                        r.MoveToContent()
                        r.Read()
                        While Not r.EOF
                            If r.NodeType = Xml.XmlNodeType.EndElement AndAlso r.Depth = 0 Then Return filas
                            If r.NodeType <> Xml.XmlNodeType.Element Then
                                r.Read()
                            Else
                                If Not EsEsquema(r) AndAlso esquema.Tables.Contains(r.LocalName) Then filas += 1
                                r.Skip()
                            End If
                        End While
                    End Using
                End Using
            End Using
        Catch ex As Exception When TypeOf ex Is InvalidDataException OrElse TypeOf ex Is Xml.XmlException
            Throw Danado()
        End Try
        Throw Danado()                                          ' terminó sin cerrar: está cortado
    End Function

    ''' <summary>
    ''' Recorre las filas de la copia de a <see cref="FilasPorTanda"/>: por cada tanda llama a
    ''' cargar con la tabla del encabezado llena (después la vacía). Así restaurar no carga el archivo entero.
    ''' </summary>
    Private Sub RecorrerFilas(archivo As String, esquema As DataSet, cargar As Action(Of DataTable))
        Dim actual As String = Nothing
        Dim tanda As New Text.StringBuilder()
        Dim n As Integer = 0
        Dim vaciar As Action =
            Sub()
                If n = 0 Then Return
                Dim t As DataTable = esquema.Tables(actual)
                t.BeginLoadData()
                Using sr As New StringReader("<" & esquema.DataSetName & ">" & tanda.ToString() & "</" & esquema.DataSetName & ">")
                    esquema.ReadXml(sr, XmlReadMode.IgnoreSchema)
                End Using
                t.EndLoadData()
                cargar(t)
                t.Clear()
                tanda.Clear()
                n = 0
            End Sub
        Try
            Using fs As New FileStream(archivo, FileMode.Open, FileAccess.Read)
                Using gz As New GZipStream(fs, CompressionMode.Decompress)
                    Using r As Xml.XmlReader = LectorXml(gz)
                        r.MoveToContent()
                        r.Read()
                        While Not r.EOF
                            If r.NodeType = Xml.XmlNodeType.EndElement AndAlso r.Depth = 0 Then Exit While
                            If r.NodeType <> Xml.XmlNodeType.Element Then
                                r.Read()
                            ElseIf EsEsquema(r) OrElse Not esquema.Tables.Contains(r.LocalName) Then
                                r.Skip()
                            Else
                                If actual IsNot Nothing AndAlso Not String.Equals(actual, r.LocalName, StringComparison.Ordinal) Then vaciar()
                                actual = r.LocalName
                                tanda.Append(r.ReadOuterXml())
                                n += 1
                                If n >= FilasPorTanda Then vaciar()
                            End If
                        End While
                    End Using
                End Using
            End Using
            vaciar()
        Catch ex As Exception When TypeOf ex Is InvalidDataException OrElse TypeOf ex Is Xml.XmlException
            Throw Danado()
        End Try
    End Sub

    ''' <summary>Fecha en que se hizo una copia (la que guarda el propio archivo).</summary>
    Public Function FechaDe(ds As DataSet) As DateTime
        Dim f As DateTime
        If DateTime.TryParse(Convert.ToString(ds.ExtendedProperties("fecha")), Nothing, Globalization.DateTimeStyles.RoundtripKind, f) Then Return f
        Return DateTime.MinValue
    End Function

    ''' <summary>
    ''' Reemplaza TODOS los datos de la base por los de la copia. Solo un administrador.
    ''' Antes guarda una copia del estado actual ("antes-de-restaurar"), por si se eligió mal el archivo.
    ''' Todo va en una transacción: si algo falla, la base queda como estaba.
    ''' Devuelve la ruta de la copia de seguridad previa.
    ''' </summary>
    Public Function Restaurar(archivo As String, Optional otraTienda As Boolean = False) As String
        Seguridad.ExigirAdministrador("restaurar una copia de seguridad")
        Dim ds As DataSet = Leer(archivo)
        BD.AsegurarEsquema()
        Revisar(ds, otraTienda)

        Dim previa As String = Path.Combine(AppConfig.RespaldoCarpeta, NombreArchivo("antes-de-restaurar"))
        Crear(previa)

        ' Modo mantenimiento: mientras dura, ninguna caja vende (BD.ExigirVersionEn lo revisa).
        BD.Ejecutar("INSERT INTO ajustes (clave, valor) VALUES ('mantenimiento', '1') ON DUPLICATE KEY UPDATE valor = '1'")
        Try
            RestaurarDatos(ds, archivo)
        Finally
            BD.Ejecutar("DELETE FROM ajustes WHERE clave = 'mantenimiento'")
        End Try
        Return previa
    End Function

    ''' <summary>Identificador del negocio de esta base (tabla ajustes).</summary>
    Public Function TiendaId() As String
        Return Convert.ToString(If(BD.Escalar("SELECT valor FROM ajustes WHERE clave = 'tienda.id'"), ""))
    End Function

    ''' <summary>Versión de la base con que se hizo la copia (0 si es de antes de guardarla).</summary>
    Public Function VersionDe(ds As DataSet) As Integer
        Dim n As Integer
        Integer.TryParse(Convert.ToString(ds.ExtendedProperties("esquema")), n)
        Return n
    End Function

    ''' <summary>True si la copia es de otro negocio y esta base ya tiene ventas propias.</summary>
    Public Function EsDeOtraTienda(ds As DataSet) As Boolean
        Dim suya As String = Convert.ToString(ds.ExtendedProperties("tienda"))
        If suya = "" Then Return False
        Dim actual As String = TiendaId()
        If actual = "" OrElse String.Equals(suya, actual, StringComparison.OrdinalIgnoreCase) Then Return False
        Return Convert.ToInt64(BD.Escalar("SELECT COUNT(*) FROM ventas")) > 0
    End Function

    ''' <summary>
    ''' Lo que se pierde al restaurar: ventas y movimientos de caja hechos después de la copia.
    ''' Texto para mostrar antes de confirmar ("" si no se pierde nada).
    ''' </summary>
    Public Function QueSePierde(ds As DataSet) As String
        Dim fecha As DateTime = FechaDe(ds)
        If fecha = DateTime.MinValue Then Return ""
        Dim f As DataRow = BD.Consultar("SELECT COUNT(*) AS n, COALESCE(SUM(total), 0) AS total FROM ventas WHERE fecha > @f AND estado <> 'Anulada'",
                                        "@f", fecha).Rows(0)
        Dim n As Long = Convert.ToInt64(f("n"))
        Dim movs As Long = Convert.ToInt64(BD.Escalar("SELECT COUNT(*) FROM movimientos_inventario WHERE fecha > @f", "@f", fecha))
        If n = 0 AndAlso movs = 0 Then Return ""
        Return "Se perderán " & n & If(n = 1, " venta", " ventas") & " (" & ImpresorTicket.Dinero(Convert.ToDecimal(f("total"))) & ") y " &
               movs & If(movs = 1, " movimiento", " movimientos") & " de inventario hechos después de la copia." &
               " Las facturas emitidas se conservan en el libro de ventas."
    End Function

    ''' <summary>Rechaza una copia de una versión más nueva, o de otro negocio sin confirmarlo.</summary>
    Private Sub Revisar(ds As DataSet, otraTienda As Boolean)
        If VersionDe(ds) > BD.VersionEsquema Then
            Throw New InvalidOperationException("La copia es de una versión más nueva del programa. Instale esa versión antes de restaurarla.")
        End If
        If Not otraTienda AndAlso EsDeOtraTienda(ds) Then
            Throw New InvalidOperationException("La copia es de otro negocio (no de esta base de datos). Si de verdad quiere reemplazar todo con ella, confírmelo.")
        End If
    End Sub

    Private Sub RestaurarDatos(ds As DataSet, archivo As String)
        Using cn As MySqlConnection = BD.Abrir()
            Using cmd As New MySqlCommand("SET FOREIGN_KEY_CHECKS = 0", cn)
                cmd.ExecuteNonQuery()
            End Using
            Try
                Using tx As MySqlTransaction = cn.BeginTransaction()
                    Try
                        ' Las autorizaciones fiscales de hoy se guardan aparte: los números de
                        ' factura que ya se usaron nunca se pueden volver a usar, aunque la copia
                        ' sea de antes de emitirlos.
                        Dim autorizaciones As DataTable = BD.ConsultarEn(cn, tx, "SELECT * FROM fiscal_autorizaciones")
                        ' Igual las facturas: las emitidas después de la copia ya las tiene el cliente
                        ' y van en el libro de ventas, así que no se pierden.
                        Dim facturas As DataTable = BD.ConsultarEn(cn, tx, "SELECT * FROM fiscal_documentos")

                        ' Se borra en orden inverso y se carga en orden normal.
                        ' La bitácora no se reemplaza: lo que pasó hasta hoy (incluida esta
                        ' restauración) no se borra con una copia vieja.
                        For i As Integer = Tablas.Length - 1 To 0 Step -1
                            If Tablas(i) = "bitacora" Then Continue For
                            If ConservarSiFalta.Contains(Tablas(i)) AndAlso Not ds.Tables.Contains(Tablas(i)) Then Continue For
                            ' Sin límite de tiempo: borrar un millón de ventas tarda más de los 30 s de siempre.
                            Using cmd As New MySqlCommand("DELETE FROM `" & Tablas(i) & "`", cn, tx) With {.CommandTimeout = 0}
                                cmd.ExecuteNonQuery()
                            End Using
                        Next
                        ' Las filas se leen del archivo de a poco, en el orden en que están.
                        Dim columnas As New Dictionary(Of String, List(Of DataColumn))(StringComparer.OrdinalIgnoreCase)
                        RecorrerFilas(archivo, ds,
                            Sub(t As DataTable)
                                If t.TableName = "bitacora" OrElse Not Tablas.Contains(t.TableName) Then Return
                                If Not columnas.ContainsKey(t.TableName) Then columnas(t.TableName) = ColumnasQueExisten(cn, tx, t)
                                CargarTabla(cn, tx, t, columnas(t.TableName))
                            End Sub)
                        Seguridad.AnotarEn(cn, tx, "Restauración", "Copia del " & FechaDe(ds).ToString("g") & " (" & Path.GetFileName(archivo) & ")", "")
                        ConservarNumeracion(cn, tx, autorizaciones)
                        ConservarFacturas(cn, tx, facturas)
                        tx.Commit()
                        ' Una copia vieja puede no tener los ajustes nuevos ni la versión de la base.
                        BD.CompletarAjustes(cn)
                    Catch
                        ' Si la conexión se cortó, el servidor ya deshizo todo; el error que importa es el primero.
                        Try
                            tx.Rollback()
                        Catch
                        End Try
                        Throw
                    End Try
                End Using
                ' Las ventas nuevas no reciben el número de una venta facturada que la copia no tenía.
                Dim mayor As Object = BD.Escalar("SELECT GREATEST(COALESCE((SELECT MAX(venta_id) FROM fiscal_documentos), 0), COALESCE((SELECT MAX(id) FROM ventas), 0))")
                Using cmd As New MySqlCommand("ALTER TABLE ventas AUTO_INCREMENT = " & (Convert.ToInt64(mayor) + 1).ToString(), cn)
                    cmd.ExecuteNonQuery()
                End Using
                ' Igual las devoluciones: una nueva no toma el número de una que ya tiene nota de crédito.
                mayor = BD.Escalar("SELECT GREATEST(COALESCE((SELECT MAX(devolucion_id) FROM fiscal_documentos), 0), COALESCE((SELECT MAX(id) FROM devoluciones), 0))")
                Using cmd As New MySqlCommand("ALTER TABLE devoluciones AUTO_INCREMENT = " & (Convert.ToInt64(mayor) + 1).ToString(), cn)
                    cmd.ExecuteNonQuery()
                End Using
            Finally
                Using cmd As New MySqlCommand("SET FOREIGN_KEY_CHECKS = 1", cn)
                    cmd.ExecuteNonQuery()
                End Using
            End Try
        End Using
    End Sub

    ''' <summary>
    ''' Columnas de la tabla de la copia que existen hoy en la base (una copia de una versión
    ''' anterior puede no tener las columnas nuevas, y está bien).
    ''' </summary>
    Private Function ColumnasQueExisten(cn As MySqlConnection, tx As MySqlTransaction, t As DataTable) As List(Of DataColumn)
        Dim existentes As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Using cmd As New MySqlCommand(
            "SELECT COLUMN_NAME FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @t", cn, tx)
            cmd.Parameters.AddWithValue("@t", t.TableName)
            Using r As MySqlDataReader = cmd.ExecuteReader()
                While r.Read()
                    existentes.Add(r.GetString(0))
                End While
            End Using
        End Using
        Dim columnas As New List(Of DataColumn)()
        For Each c As DataColumn In t.Columns
            If existentes.Contains(c.ColumnName) Then columnas.Add(c)
        Next
        Return columnas
    End Function

    ''' <summary>Filas por cada INSERT al restaurar (uno por fila era muy lento con millones).</summary>
    Private Const FilasPorInsert As Integer = 200

    ''' <summary>Inserta las filas de una tanda de la copia, solo en las columnas indicadas.</summary>
    Private Sub CargarTabla(cn As MySqlConnection, tx As MySqlTransaction, t As DataTable, columnas As List(Of DataColumn))
        If t.Rows.Count = 0 OrElse columnas.Count = 0 Then Return
        ' Los nombres de tabla y columna vienen de la base (information_schema), no del archivo.
        Dim inicio As String = "INSERT INTO `" & t.TableName & "` (" &
            String.Join(", ", columnas.Select(Function(c) "`" & c.ColumnName & "`")) & ") VALUES "
        Dim desde As Integer = 0
        While desde < t.Rows.Count
            Dim cuantas As Integer = Math.Min(FilasPorInsert, t.Rows.Count - desde)
            Dim sql As New Text.StringBuilder(inicio)
            Using cmd As New MySqlCommand() With {.Connection = cn, .Transaction = tx, .CommandTimeout = 0}
                For f As Integer = 0 To cuantas - 1
                    If f > 0 Then sql.Append(", ")
                    sql.Append("(")
                    For i As Integer = 0 To columnas.Count - 1
                        Dim nombre As String = "@p" & f.ToString() & "_" & i.ToString()
                        If i > 0 Then sql.Append(", ")
                        sql.Append(nombre)
                        ' Sin tipo fijo: se toma de cada valor.
                        cmd.Parameters.Add(New MySqlParameter() With {.ParameterName = nombre, .Value = t.Rows(desde + f)(columnas(i))})
                    Next
                    sql.Append(")")
                Next
                cmd.CommandText = sql.ToString()
                cmd.ExecuteNonQuery()
            End Using
            desde += cuantas
        End While
    End Sub

    ''' <summary>
    ''' Vuelve a poner las autorizaciones fiscales que había antes de restaurar: las que la copia
    ''' no tenía se agregan, y en las demás el siguiente número es el mayor de los dos y queda
    ''' activa o desactivada como estaba hoy (una autorización que se desactivó no revive con la copia).
    ''' </summary>
    Private Sub ConservarNumeracion(cn As MySqlConnection, tx As MySqlTransaction, antes As DataTable)
        For Each f As DataRow In antes.Rows
            BD.EjecutarEn(cn, tx,
                "INSERT INTO fiscal_autorizaciones (id, tipo_documento, cai, establecimiento, punto_emision, rango_desde, rango_hasta, siguiente, fecha_limite, activa, creada, usuario) " &
                "VALUES (@id, @t, @cai, @e, @p, @d, @h, @s, @f, @a, @c, @u) " &
                "ON DUPLICATE KEY UPDATE siguiente = GREATEST(siguiente, VALUES(siguiente)), activa = VALUES(activa)",
                "@id", f("id"), "@t", f("tipo_documento"), "@cai", f("cai"), "@e", f("establecimiento"), "@p", f("punto_emision"),
                "@d", f("rango_desde"), "@h", f("rango_hasta"), "@s", f("siguiente"), "@f", f("fecha_limite"), "@a", f("activa"),
                "@c", f("creada"), "@u", f("usuario"))
        Next
    End Sub

    ''' <summary>
    ''' Vuelve a poner las facturas que había antes de restaurar y que la copia no tenía
    ''' (mismo CAI y correlativo). Quedan con la venta_id original como referencia.
    ''' </summary>
    Private Sub ConservarFacturas(cn As MySqlConnection, tx As MySqlTransaction, antes As DataTable)
        If antes.Rows.Count = 0 Then Return
        Dim columnas As List(Of String) = antes.Columns.Cast(Of DataColumn)().Select(Function(c) c.ColumnName).Where(Function(c) c <> "id").ToList()
        ' Los nombres de columna vienen de la base (SELECT *), no del archivo.
        Dim sql As String = "INSERT IGNORE INTO fiscal_documentos (" & String.Join(", ", columnas.Select(Function(c) "`" & c & "`")) & ") " &
            "SELECT " & String.Join(", ", columnas.Select(Function(c, i) "@p" & i.ToString())) & " FROM DUAL " &
            "WHERE NOT EXISTS (SELECT 1 FROM fiscal_documentos WHERE autorizacion_id = @a AND correlativo = @c)"
        For Each f As DataRow In antes.Rows
            Using cmd As New MySqlCommand(sql, cn, tx)
                For i As Integer = 0 To columnas.Count - 1
                    cmd.Parameters.AddWithValue("@p" & i.ToString(), f(columnas(i)))
                Next
                cmd.Parameters.AddWithValue("@a", f("autorizacion_id"))
                cmd.Parameters.AddWithValue("@c", f("correlativo"))
                cmd.ExecuteNonQuery()
            End Using
            If String.Equals(Convert.ToString(f("estado")), "Anulada", StringComparison.OrdinalIgnoreCase) Then ConservarAnulacion(cn, tx, f)
        Next
    End Sub

    ''' <summary>
    ''' Una factura anulada después de la copia sigue anulada: su número ya no vale. Si la copia
    ''' tiene esa venta como completada, se anula también y el stock vuelve, con su movimiento
    ''' en el kardex (la mercadería ya se había devuelto).
    ''' </summary>
    Private Sub ConservarAnulacion(cn As MySqlConnection, tx As MySqlTransaction, f As DataRow)
        BD.EjecutarEn(cn, tx,
            "UPDATE fiscal_documentos SET estado = 'Anulada', anulada_por = @u, anulada_fecha = @f, anulada_motivo = @m " &
            "WHERE autorizacion_id = @a AND correlativo = @c AND estado <> 'Anulada'",
            "@u", f("anulada_por"), "@f", f("anulada_fecha"), "@m", f("anulada_motivo"), "@a", f("autorizacion_id"), "@c", f("correlativo"))
        Dim venta As Integer = Convert.ToInt32(f("venta_id"))
        If BD.EjecutarEn(cn, tx,
            "UPDATE ventas SET estado = 'Anulada', anulada_por = @u, anulada_fecha = @f, anulada_motivo = @m, anulada_turno_id = 0 " &
            "WHERE id = @v AND estado <> 'Anulada'",
            "@u", f("anulada_por"), "@f", f("anulada_fecha"), "@m", f("anulada_motivo"), "@v", venta) = 0 Then Return
        Dim lineas As DataTable = BD.ConsultarEn(cn, tx,
            "SELECT producto_codigo, cantidad FROM detalle_venta WHERE venta_id = @v ORDER BY producto_codigo", "@v", venta)
        For Each l As DataRow In lineas.Rows
            Dim codigo As String = Convert.ToString(l("producto_codigo"))
            Dim cantidad As Decimal = Convert.ToDecimal(l("cantidad"))
            If BD.EjecutarEn(cn, tx, "UPDATE productos SET stock = stock + @n WHERE codigo = @c AND controla_stock = 1", "@n", cantidad, "@c", codigo) > 0 Then
                Ventas.RegistrarMovimiento(cn, tx, codigo, "Anulación", cantidad, "Ticket " & venta.ToString("000000") & " (anulada después de la copia)")
                Lotes.CuadrarEn(cn, tx, codigo)
            End If
        Next
        Combos.DevolverEn(cn, tx, venta, "Anulación", "Ticket " & venta.ToString("000000") & " (anulada después de la copia)")
    End Sub

    ''' <summary>Nombre de archivo con la fecha y la hora, por ejemplo "2026-11-17_2130_diaria.respaldo".</summary>
    Public Function NombreArchivo(motivo As String) As String
        Return DateTime.Now.ToString("yyyy-MM-dd_HHmmss") & "_" & motivo & Extension
    End Function

    ''' <summary>Copias de la carpeta configurada, de la más nueva a la más vieja.</summary>
    Public Function Copias() As List(Of FileInfo)
        Return CopiasEn(AppConfig.RespaldoCarpeta)
    End Function

    ''' <summary>Copias de una carpeta, la más nueva primero.</summary>
    Public Function CopiasEn(carpeta As String) As List(Of FileInfo)
        Dim lista As New List(Of FileInfo)()
        If Directory.Exists(carpeta) Then
            lista.AddRange(New DirectoryInfo(carpeta).GetFiles("*" & Extension))
        End If
        lista.Sort(Function(a, b) b.LastWriteTime.CompareTo(a.LastWriteTime))
        Return lista
    End Function

    ''' <summary>Fecha de la última copia, o Nothing si no hay ninguna.</summary>
    Public Function UltimaCopia() As DateTime?
        Dim l As List(Of FileInfo) = Copias()
        If l.Count = 0 Then Return Nothing
        Return l(0).LastWriteTime
    End Function

    ''' <summary>Hace una copia en la carpeta configurada y borra las que sobran. Devuelve la ruta.</summary>
    Public Function CrearEnCarpeta(motivo As String) As String
        Dim archivo As String = Path.Combine(AppConfig.RespaldoCarpeta, NombreArchivo(motivo))
        Crear(archivo)
        ' Se vuelve a leer entera: una copia que no se puede leer no sirve, y es mejor saberlo hoy.
        Comprobar(archivo)
        Limpiar(AppConfig.RespaldoCarpeta)
        CopiarASegunda(archivo)
        Return archivo
    End Function

    ''' <summary>Error de la última vez que se intentó repetir la copia en la segunda carpeta ("" si salió bien).</summary>
    Public Property ErrorSegundaCarpeta As String = ""

    ''' <summary>Repite la copia en la segunda carpeta, si hay. Si falla, la copia principal ya quedó.</summary>
    Private Sub CopiarASegunda(archivo As String)
        Dim otra As String = AppConfig.RespaldoCarpeta2
        If otra = "" OrElse String.Equals(Path.GetFullPath(otra).TrimEnd("\"c), Path.GetFullPath(AppConfig.RespaldoCarpeta).TrimEnd("\"c), StringComparison.OrdinalIgnoreCase) Then
            ErrorSegundaCarpeta = ""
            Return
        End If
        Try
            If Not Directory.Exists(otra) Then Directory.CreateDirectory(otra)
            Dim destino As String = Path.Combine(otra, Path.GetFileName(archivo))
            File.Copy(archivo, destino & ".tmp", True)
            If File.Exists(destino) Then File.Delete(destino)
            File.Move(destino & ".tmp", destino)
            Limpiar(otra)
            ErrorSegundaCarpeta = ""
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException OrElse TypeOf ex Is ArgumentException OrElse TypeOf ex Is NotSupportedException
            ErrorSegundaCarpeta = "No se pudo guardar la segunda copia en " & otra & ": " & ex.Message
            BD.Registrar(ex)
        End Try
    End Sub

    Private Sub Limpiar(carpeta As String)
        Dim l As List(Of FileInfo) = CopiasEn(carpeta)
        For i As Integer = AppConfig.RespaldoConservar To l.Count - 1
            Try
                l(i).Delete()
            Catch ex As IOException
                BD.Registrar(ex)
            End Try
        Next
    End Sub

    ''' <summary>
    ''' Si pasaron más de <see cref="HorasEntreCopias"/> horas desde la última copia, hace una.
    ''' Nunca interrumpe a quien usa el programa: si falla, queda en el registro de errores.
    ''' </summary>
    Public Sub CopiaDiariaSiToca()
        Try
            Dim ultima As DateTime? = UltimaCopia()
            If Not ultima.HasValue OrElse (DateTime.Now - ultima.Value).TotalHours >= HorasEntreCopias Then CrearEnCarpeta("diaria")
        Catch ex As Exception
            BD.Registrar(ex)
        End Try
        PruebaSemanalSiToca()
    End Sub

    ' ------------------------------------------------------------------ prueba semanal

    ''' <summary>Días entre una prueba de la última copia y la siguiente.</summary>
    Public Const DiasEntrePruebas As Integer = 7
    ''' <summary>Sin copia nueva en este tiempo, el inicio avisa en rojo (la automática es cada 20 horas).</summary>
    Public Const HorasSinCopiaAviso As Integer = 48
    Private Const ArchivoPrueba As String = "ultima-prueba.txt"

    ''' <summary>
    ''' Prueba una copia como si se fuera a restaurar, sin tocar la base: lee el encabezado, revisa
    ''' la versión y que estén las tablas principales y carga cada fila con su tipo de dato.
    ''' Devuelve cuántas filas trae; si la copia no sirve, lanza la excepción con el motivo.
    ''' </summary>
    Public Function Probar(archivo As String) As Long
        Dim esquema As DataSet = Leer(archivo)
        If VersionDe(esquema) > BD.VersionEsquema Then
            Throw New InvalidOperationException("La copia es de una versión más nueva del programa.")
        End If
        For Each t As String In {"usuarios", "productos", "ventas", "detalle_venta", "ajustes"}
            If Not esquema.Tables.Contains(t) Then Throw New InvalidDataException("A la copia le falta la tabla " & t & ".")
        Next
        Dim filas As Long = 0
        Dim usuarios As Long = 0
        RecorrerFilas(archivo, esquema,
                      Sub(t As DataTable)
                          filas += t.Rows.Count
                          If t.TableName = "usuarios" Then usuarios += t.Rows.Count
                      End Sub)
        If usuarios = 0 Then Throw New InvalidDataException("La copia no trae usuarios: al restaurarla nadie podría entrar.")
        Return filas
    End Function

    ''' <summary>Resultado de la última prueba de una copia en la carpeta configurada (Nothing si nunca se probó).</summary>
    Public Function UltimaPrueba() As ResultadoPrueba
        Return UltimaPruebaEn(AppConfig.RespaldoCarpeta)
    End Function

    Friend Function UltimaPruebaEn(carpeta As String) As ResultadoPrueba
        Try
            Dim ruta As String = Path.Combine(carpeta, ArchivoPrueba)
            If Not File.Exists(ruta) Then Return Nothing
            Dim lineas As String() = File.ReadAllLines(ruta, Text.Encoding.UTF8)
            Dim fecha As DateTime
            If lineas.Length < 3 OrElse Not DateTime.TryParseExact(lineas(0), "o", Globalization.CultureInfo.InvariantCulture,
                                                                    Globalization.DateTimeStyles.RoundtripKind, fecha) Then Return Nothing
            Return New ResultadoPrueba() With {.Fecha = fecha, .Ok = (lineas(1) = "OK"), .Archivo = lineas(2),
                                               .Mensaje = If(lineas.Length > 3, lineas(3), "")}
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
            BD.Registrar(ex)
            Return Nothing
        End Try
    End Function

    ''' <summary>Prueba la copia más nueva de la carpeta configurada y anota el resultado. Nunca lanza.</summary>
    Public Function ProbarUltima() As ResultadoPrueba
        Return ProbarUltimaEn(AppConfig.RespaldoCarpeta)
    End Function

    Friend Function ProbarUltimaEn(carpeta As String) As ResultadoPrueba
        Dim r As New ResultadoPrueba() With {.Fecha = DateTime.Now}
        Dim copias As List(Of FileInfo) = CopiasEn(carpeta)
        If copias.Count = 0 Then
            r.Mensaje = "No hay ninguna copia para probar."
        Else
            r.Archivo = copias(0).Name
            Try
                Dim filas As Long = Probar(copias(0).FullName)
                r.Ok = True
                r.Mensaje = filas.ToString("N0") & " filas leídas: se puede restaurar."
            Catch ex As Exception
                BD.Registrar(ex)
                r.Mensaje = BD.MensajeError(ex)
            End Try
        End If
        Try
            If Not Directory.Exists(carpeta) Then Directory.CreateDirectory(carpeta)
            AppConfig.EscribirSeguro(Path.Combine(carpeta, ArchivoPrueba),
                                     r.Fecha.ToString("o", Globalization.CultureInfo.InvariantCulture) & vbCrLf & If(r.Ok, "OK", "FALLO") & vbCrLf &
                                     r.Archivo & vbCrLf & r.Mensaje.Replace(vbCr, " ").Replace(vbLf, " ") & vbCrLf)
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
            BD.Registrar(ex)
        End Try
        Return r
    End Function

    ''' <summary>Una vez por semana, prueba la copia más nueva. Nunca interrumpe a quien usa el programa.</summary>
    Public Sub PruebaSemanalSiToca()
        Try
            Dim ultima As ResultadoPrueba = UltimaPrueba()
            If ultima IsNot Nothing AndAlso ultima.Ok AndAlso (DateTime.Now - ultima.Fecha).TotalDays < DiasEntrePruebas Then Return
            ' Si la última falló, se vuelve a probar (con la copia de hoy) para no avisar de algo ya resuelto.
            If ultima IsNot Nothing AndAlso Not ultima.Ok AndAlso (DateTime.Now - ultima.Fecha).TotalHours < HorasEntreCopias Then Return
            ProbarUltima()
        Catch ex As Exception
            BD.Registrar(ex)
        End Try
    End Sub

    ''' <summary>
    ''' Problemas de las copias que el administrador tiene que ver (en rojo en Inicio y en Copias
    ''' de seguridad): no hay copias, la última es vieja, la última prueba falló o la segunda carpeta falla.
    ''' </summary>
    Public Function Avisos() As List(Of String)
        Return AvisosEn(AppConfig.RespaldoCarpeta, DateTime.Now)
    End Function

    Friend Function AvisosEn(carpeta As String, ahora As DateTime) As List(Of String)
        Dim avisos As New List(Of String)()
        Dim copias As List(Of FileInfo) = CopiasEn(carpeta)
        If copias.Count = 0 Then
            avisos.Add("No hay ninguna copia de seguridad: haga una en Copias de seguridad.")
        ElseIf (ahora - copias(0).LastWriteTime).TotalHours >= HorasSinCopiaAviso Then
            avisos.Add("La última copia de seguridad es del " & copias(0).LastWriteTime.ToString("dd/MM/yyyy") &
                       ": las copias automáticas no se están haciendo. Revise la carpeta en Copias de seguridad.")
        End If
        Dim prueba As ResultadoPrueba = UltimaPruebaEn(carpeta)
        If prueba IsNot Nothing AndAlso Not prueba.Ok Then
            avisos.Add("La prueba de la copia del " & prueba.Fecha.ToString("dd/MM/yyyy") & " falló (" & prueba.Mensaje &
                       "). Haga una copia nueva y pruébela en Copias de seguridad.")
        End If
        If ErrorSegundaCarpeta <> "" Then avisos.Add(ErrorSegundaCarpeta)
        Return avisos
    End Function

End Module

''' <summary>Resultado de probar una copia de seguridad.</summary>
Public Class ResultadoPrueba
    Public Fecha As DateTime
    Public Ok As Boolean
    ''' <summary>Nombre del archivo probado ("" si no había copias).</summary>
    Public Archivo As String = ""
    Public Mensaje As String = ""
End Class
