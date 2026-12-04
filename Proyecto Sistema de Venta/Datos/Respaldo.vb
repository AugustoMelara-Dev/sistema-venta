Imports System.IO
Imports System.IO.Compression
Imports MySql.Data.MySqlClient

''' <summary>
''' Copias de seguridad de la base de datos, sin depender de mysqldump ni de XAMPP.
''' Una copia es un archivo .respaldo (XML comprimido) con todas las tablas y sus datos.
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
        "usuarios", "roles_permisos", "cajas", "genero", "productos", "codigos_producto", "clientes", "turnos_caja", "ventas",
        "detalle_venta", "pagos", "devoluciones", "detalle_devolucion", "movimientos_caja", "movimientos_inventario",
        "proveedores", "compras", "detalle_compra", "cuenta_cliente", "pagos_proveedor",
        "cotizaciones", "detalle_cotizacion", "apartados", "detalle_apartado", "abonos_apartado",
        "ajustes", "fiscal_autorizaciones", "fiscal_documentos", "bitacora"}

    ''' <summary>
    ''' Configuración que se deja como está si la copia es de una versión que no la tenía (así una
    ''' copia vieja no deja a los cajeros sin permiso de vender ni a las computadoras sin caja).
    ''' </summary>
    Private ReadOnly ConservarSiFalta As String() = {"roles_permisos", "cajas"}

    ''' <summary>Guarda una copia completa en el archivo indicado.</summary>
    Public Sub Crear(archivo As String)
        Dim ds As New DataSet("respaldo")
        ds.ExtendedProperties("sistema") = Marca
        ds.ExtendedProperties("version") = Version
        ds.ExtendedProperties("fecha") = DateTime.Now.ToString("o")
        ds.ExtendedProperties("base") = AppConfig.BdNombre
        ds.ExtendedProperties("esquema") = BD.VersionEsquema.ToString(Globalization.CultureInfo.InvariantCulture)
        ds.ExtendedProperties("tienda") = TiendaId()

        Using cn As MySqlConnection = BD.Abrir()
            ' Una sola transacción de lectura: todas las tablas salen del mismo momento.
            Using cmd As New MySqlCommand("START TRANSACTION WITH CONSISTENT SNAPSHOT", cn)
                cmd.ExecuteNonQuery()
            End Using
            For Each tabla As String In Tablas
                Using cmd As New MySqlCommand("SELECT * FROM `" & tabla & "`", cn)
                    Using da As New MySqlDataAdapter(cmd)
                        Dim t As New DataTable(tabla)
                        da.Fill(t)
                        ds.Tables.Add(t)
                    End Using
                End Using
            Next
            Using cmd As New MySqlCommand("COMMIT", cn)
                cmd.ExecuteNonQuery()
            End Using
        End Using

        Dim carpeta As String = Path.GetDirectoryName(archivo)
        If carpeta <> "" AndAlso Not Directory.Exists(carpeta) Then Directory.CreateDirectory(carpeta)
        ' Se escribe en un temporal y luego se renombra: una copia a medias nunca queda con el nombre final.
        Dim temporal As String = archivo & ".tmp"
        Using fs As New FileStream(temporal, FileMode.Create, FileAccess.Write)
            Using gz As New GZipStream(fs, CompressionLevel.Optimal)
                ds.WriteXml(gz, XmlWriteMode.WriteSchema)
            End Using
        End Using
        If File.Exists(archivo) Then File.Delete(archivo)
        File.Move(temporal, archivo)
    End Sub

    ''' <summary>Lee un archivo de copia y comprueba que sea de este sistema.</summary>
    Public Function Leer(archivo As String) As DataSet
        Dim ds As New DataSet()
        Try
            Using fs As New FileStream(archivo, FileMode.Open, FileAccess.Read)
                Using gz As New GZipStream(fs, CompressionMode.Decompress)
                    ds.ReadXml(gz, XmlReadMode.ReadSchema)
                End Using
            End Using
        Catch ex As Exception When TypeOf ex Is InvalidDataException OrElse TypeOf ex Is System.Xml.XmlException
            Throw New InvalidOperationException("El archivo no es una copia de seguridad de este sistema o está dañado.")
        End Try
        If Not String.Equals(Convert.ToString(ds.ExtendedProperties("sistema")), Marca, StringComparison.Ordinal) OrElse
           Not ds.Tables.Contains("usuarios") OrElse Not ds.Tables.Contains("ventas") Then
            Throw New InvalidOperationException("El archivo no es una copia de seguridad de este sistema o está dañado.")
        End If
        Return ds
    End Function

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
                            BD.EjecutarEn(cn, tx, "DELETE FROM `" & Tablas(i) & "`")
                        Next
                        For Each tabla As String In Tablas
                            If tabla = "bitacora" Then Continue For
                            If ds.Tables.Contains(tabla) Then CargarTabla(cn, tx, ds.Tables(tabla))
                        Next
                        Seguridad.AnotarEn(cn, tx, "Restauración", "Copia del " & FechaDe(ds).ToString("g") & " (" & Path.GetFileName(archivo) & ")", "")
                        ConservarNumeracion(cn, tx, autorizaciones)
                        ConservarFacturas(cn, tx, facturas)
                        tx.Commit()
                        ' Una copia vieja puede no tener los ajustes nuevos ni la versión de la base.
                        BD.CompletarAjustes(cn)
                    Catch
                        tx.Rollback()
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
    ''' Inserta las filas de una tabla de la copia. Solo usa las columnas que existen hoy en la
    ''' base (una copia de una versión anterior puede no tener las columnas nuevas, y está bien).
    ''' </summary>
    Private Sub CargarTabla(cn As MySqlConnection, tx As MySqlTransaction, t As DataTable)
        If t.Rows.Count = 0 Then Return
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
        If columnas.Count = 0 Then Return

        ' Los nombres de tabla y columna vienen de la base (information_schema), no del archivo.
        Dim sql As String = "INSERT INTO `" & t.TableName & "` (" &
            String.Join(", ", columnas.Select(Function(c) "`" & c.ColumnName & "`")) & ") VALUES (" &
            String.Join(", ", columnas.Select(Function(c, i) "@p" & i.ToString())) & ")"
        Using cmd As New MySqlCommand(sql, cn, tx)
            For i As Integer = 0 To columnas.Count - 1
                cmd.Parameters.Add(New MySqlParameter() With {.ParameterName = "@p" & i.ToString()})  ' sin tipo fijo: se toma de cada valor
            Next
            For Each fila As DataRow In t.Rows
                For i As Integer = 0 To columnas.Count - 1
                    cmd.Parameters(i).Value = fila(columnas(i))
                Next
                cmd.ExecuteNonQuery()
            Next
        End Using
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
            Dim cantidad As Integer = Convert.ToInt32(l("cantidad"))
            If BD.EjecutarEn(cn, tx, "UPDATE productos SET stock = stock + @n WHERE codigo = @c AND controla_stock = 1", "@n", cantidad, "@c", codigo) > 0 Then
                Ventas.RegistrarMovimiento(cn, tx, codigo, "Anulación", cantidad, "Ticket " & venta.ToString("000000") & " (anulada después de la copia)")
            End If
        Next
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
        ' Se vuelve a leer: una copia que no se puede leer no sirve, y es mejor saberlo hoy.
        Leer(archivo)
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
            If ultima.HasValue AndAlso (DateTime.Now - ultima.Value).TotalHours < HorasEntreCopias Then Return
            CrearEnCarpeta("diaria")
        Catch ex As Exception
            BD.Registrar(ex)
        End Try
    End Sub

End Module
