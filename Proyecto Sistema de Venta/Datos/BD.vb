Imports System.IO
Imports System.Reflection
Imports System.Text.RegularExpressions
Imports MySqlConnector

''' <summary>
''' Acceso a la base de datos MySQL. Todas las pantallas usan estas funciones,
''' así la cadena de conexión vive en un solo lugar (Configuración).
''' Los parámetros se pasan en pares: "@nombre", valor, "@otro", valor...
''' </summary>
Public Module BD

    Public Function CadenaConexion(Optional conBase As Boolean = True) As String
        Dim b As New MySqlConnectionStringBuilder()
        b.Server = AppConfig.BdServidor
        b.Port = CUInt(AppConfig.BdPuerto)
        b.UserID = AppConfig.BdUsuario
        b.Password = AppConfig.BdClave
        If conBase Then b.Database = AppConfig.BdNombre
        b.CharacterSet = "utf8mb4"
        ' Con varias cajas los datos viajan por la red local: se cifran si el servidor lo permite.
        Select Case AppConfig.BdCifrado
            Case "requerido" : b.SslMode = MySqlSslMode.Required
            Case "ninguno" : b.SslMode = MySqlSslMode.None
            Case Else : b.SslMode = MySqlSslMode.Preferred
        End Select
        ' MySQL 8 sin cifrado necesita pedir la llave pública del servidor para mandar la contraseña
        ' (caching_sha2_password). Con "requerido" siempre hay cifrado y no hace falta.
        b.AllowPublicKeyRetrieval = AppConfig.BdCifrado <> "requerido"
        b.ConnectionTimeout = 8
        Return b.ConnectionString
    End Function

    Public Function Abrir() As MySqlConnection
        Dim cn As New MySqlConnection(CadenaConexion())
        cn.Open()
        Return cn
    End Function

    Private Sub AgregarParametros(cmd As MySqlCommand, parametros() As Object)
        If parametros Is Nothing Then Return
        If parametros.Length Mod 2 <> 0 Then Throw New ArgumentException("Los parámetros van en pares: nombre, valor.")
        For i As Integer = 0 To parametros.Length - 1 Step 2
            Dim valor As Object = parametros(i + 1)
            If valor Is Nothing Then valor = DBNull.Value
            cmd.Parameters.AddWithValue(CStr(parametros(i)), valor)
        Next
    End Sub

    ''' <summary>Ejecuta un SELECT y devuelve las filas.</summary>
    Public Function Consultar(sql As String, ParamArray parametros() As Object) As DataTable
        Using cn As MySqlConnection = Abrir()
            Using cmd As New MySqlCommand(sql, cn)
                AgregarParametros(cmd, parametros)
                Using da As New MySqlDataAdapter(cmd)
                    Dim tabla As New DataTable()
                    da.Fill(tabla)
                    Return tabla
                End Using
            End Using
        End Using
    End Function

    ''' <summary>Ejecuta INSERT, UPDATE o DELETE y devuelve las filas afectadas.</summary>
    Public Function Ejecutar(sql As String, ParamArray parametros() As Object) As Integer
        Using cn As MySqlConnection = Abrir()
            Using cmd As New MySqlCommand(sql, cn)
                AgregarParametros(cmd, parametros)
                Return cmd.ExecuteNonQuery()
            End Using
        End Using
    End Function

    ''' <summary>Devuelve el primer valor del resultado (o Nothing si no hay filas).</summary>
    Public Function Escalar(sql As String, ParamArray parametros() As Object) As Object
        Using cn As MySqlConnection = Abrir()
            Using cmd As New MySqlCommand(sql, cn)
                AgregarParametros(cmd, parametros)
                Dim r As Object = cmd.ExecuteScalar()
                If r Is DBNull.Value Then Return Nothing
                Return r
            End Using
        End Using
    End Function

    ''' <summary>Igual que Ejecutar pero dentro de una transacción ya abierta.</summary>
    Public Function EjecutarEn(cn As MySqlConnection, tx As MySqlTransaction, sql As String, ParamArray parametros() As Object) As Integer
        Using cmd As New MySqlCommand(sql, cn, tx)
            AgregarParametros(cmd, parametros)
            Return cmd.ExecuteNonQuery()
        End Using
    End Function

    ''' <summary>Igual que Consultar pero dentro de una transacción ya abierta.</summary>
    Public Function ConsultarEn(cn As MySqlConnection, tx As MySqlTransaction, sql As String, ParamArray parametros() As Object) As DataTable
        Using cmd As New MySqlCommand(sql, cn, tx)
            AgregarParametros(cmd, parametros)
            Using da As New MySqlDataAdapter(cmd)
                Dim tabla As New DataTable()
                da.Fill(tabla)
                Return tabla
            End Using
        End Using
    End Function

    ''' <summary>Mensaje para cuando no hay conexión con el servidor de datos.</summary>
    Public Const SinConexion As String = "No hay conexión con el servidor. Revise que esté encendido e intente de nuevo."

    ''' <summary>
    ''' Convierte cualquier error en un mensaje que entiende quien usa el programa.
    ''' Nunca muestra textos técnicos: el detalle queda en el registro de errores
    ''' (%AppData%\SistemaVentaPcPlanet\errores.log) para quien dé soporte.
    ''' </summary>
    ''' <param name="siNoSeSabe">Mensaje para un error inesperado (por ejemplo, uno de la impresora).</param>
    Public Function MensajeError(ex As Exception, Optional siNoSeSabe As String = Nothing) As String
        Dim errorSql As MySqlException = TryCast(ex, MySqlException)
        If errorSql IsNot Nothing Then
            Select Case errorSql.Number
                Case 1062
                    Return "Ya existe un registro con ese código o ese código de barras."
                Case 1451
                    Return "No se puede eliminar porque ya se usó en ventas u otros registros."
                Case 1213, 1205
                    Registrar(ex)
                    Return "Otra caja estaba guardando lo mismo en ese momento. Intente de nuevo."
                Case 1042, 1045, 0, 2002, 2003, 2006, 2013
                    Registrar(ex)
                    Return SinConexion
            End Select
        End If
        ' Los avisos que lanza el propio programa ya están escritos para el usuario.
        If (TypeOf ex Is InvalidOperationException OrElse TypeOf ex Is ArgumentException OrElse TypeOf ex Is UnauthorizedAccessException) AndAlso
           ex.TargetSite IsNot Nothing AndAlso ex.TargetSite.DeclaringType IsNot Nothing AndAlso
           ex.TargetSite.DeclaringType.Assembly Is GetType(BD).Assembly Then
            Return ex.Message.Split({vbCr, vbLf}, StringSplitOptions.RemoveEmptyEntries)(0)
        End If
        Registrar(ex)
        Return If(siNoSeSabe, "Ocurrió un problema inesperado. Intente de nuevo; si se repite, avise al administrador.")
    End Function

    ''' <summary>Deadlock (1213) o espera de bloqueo agotada (1205): MySQL deshizo la transacción y se puede repetir.</summary>
    Public Function EsBloqueo(ex As MySqlException) As Boolean
        Return ex.Number = 1213 OrElse ex.Number = 1205
    End Function

    ''' <summary>Diferencia entre el reloj de esta computadora y el del servidor (positiva si esta va adelantada).</summary>
    Public Function DesfaseReloj() As TimeSpan
        Dim servidor As DateTime = Convert.ToDateTime(Escalar("SELECT NOW()"))
        Return DateTime.Now - servidor
    End Function

    ''' <summary>Anota el detalle técnico de un error en errores.log (sin interrumpir nunca al usuario).</summary>
    Public Sub Registrar(ex As Exception)
        Try
            Dim archivo As String = Path.Combine(AppConfig.Carpeta, "errores.log")
            If File.Exists(archivo) AndAlso New FileInfo(archivo).Length > 1024 * 1024 Then
                File.Copy(archivo, archivo & ".anterior", True)
                File.Delete(archivo)
            End If
            File.AppendAllText(archivo, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") & "  " & ex.ToString() & Environment.NewLine & Environment.NewLine)
        Catch
            ' Si ni siquiera se puede escribir el registro, no hay nada más que hacer.
        End Try
    End Sub

    ' ------------------------------------------------------------------
    ' Creación automática de la base de datos
    ' ------------------------------------------------------------------

    Private Function LeerRecurso(nombre As String) As String
        Dim asm As Assembly = Assembly.GetExecutingAssembly()
        Using s As Stream = asm.GetManifestResourceStream(nombre)
            If s Is Nothing Then Throw New InvalidOperationException("Falta el recurso incrustado " & nombre)
            Using r As New StreamReader(s, System.Text.Encoding.UTF8)
                Return r.ReadToEnd()
            End Using
        End Using
    End Function

    Private Sub EjecutarScript(cn As MySqlConnection, script As String)
        ' Quita los comentarios "-- ..." y separa por punto y coma al final de línea.
        Dim limpio As String = Regex.Replace(script, "^\s*--.*$", "", RegexOptions.Multiline)
        For Each sentencia As String In Regex.Split(limpio, ";\s*(?:\r?\n|$)")
            If sentencia.Trim() = "" Then Continue For
            Using cmd As New MySqlCommand(sentencia, cn)
                cmd.ExecuteNonQuery()
            End Using
        Next
    End Sub

    ''' <summary>
    ''' Crea la base de datos y las tablas si no existen. La primera vez carga
    ''' los datos que tenía el sistema original en Access.
    ''' </summary>
    Public Sub AsegurarEsquema()
        Dim nombreBd As String = AppConfig.BdNombre
        If Not Regex.IsMatch(nombreBd, "^[A-Za-z0-9_]{1,60}$") Then
            Throw New InvalidOperationException("El nombre de la base de datos solo puede tener letras, números y guion bajo.")
        End If

        Using cn As New MySqlConnection(CadenaConexion(False))
            cn.Open()
            Using cmd As New MySqlCommand("CREATE DATABASE IF NOT EXISTS `" & nombreBd & "` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci", cn)
                cmd.ExecuteNonQuery()
            End Using
            cn.ChangeDatabase(nombreBd)
            ' Una sola caja migra a la vez: dos programas que abren juntos después de actualizar
            ' no agregan la misma columna dos veces ni se pisan.
            ' El nombre de un candado tiene como máximo 64 caracteres.
            Dim candado As String = "migrar_" & If(nombreBd.Length > 50, nombreBd.Substring(0, 50), nombreBd)
            Using cmd As New MySqlCommand("SELECT GET_LOCK(@l, 60)", cn)
                cmd.Parameters.AddWithValue("@l", candado)
                If Convert.ToInt64(If(cmd.ExecuteScalar(), 0L)) <> 1 Then
                    Throw New InvalidOperationException("Otra computadora está actualizando la base de datos. Espere un minuto y vuelva a abrir el programa.")
                End If
            End Using
            Try
                EjecutarScript(cn, LeerRecurso("esquema.sql"))
                ' Un programa viejo no toca una base que ya actualizó uno más nuevo.
                Dim guardada As Integer = VersionGuardada(cn, Nothing)
                If guardada > VersionEsquema Then Throw New InvalidOperationException(MensajeVersionVieja)
                Migrar(cn, nombreBd)
                CompletarAjustes(cn)
            Finally
                Using cmd As New MySqlCommand("SELECT RELEASE_LOCK(@l)", cn)
                    cmd.Parameters.AddWithValue("@l", candado)
                    cmd.ExecuteScalar()
                End Using
            End Try

            ' "Consumidor final" se usa en cada venta sin cliente: siempre tiene que existir.
            Using cmd As New MySqlCommand(
                "INSERT IGNORE INTO clientes (codigo, nombre, direccion, ruc, dni, celular, mail, fecha_registro, fecha) " &
                "VALUES ('CL001', 'Consumidor final', '', '', '', '', '', CURDATE(), CURDATE())", cn)
                cmd.ExecuteNonQuery()
            End Using
            ' No se crean usuarios con claves conocidas: el primer administrador lo crea
            ' quien instala (ver CrearPrimerAdministrador).
        End Using
    End Sub

    ''' <summary>True si todavía no hay ningún usuario (primera vez que se usa el sistema).</summary>
    Public Function FaltaPrimerUsuario() As Boolean
        Return Convert.ToInt64(Escalar("SELECT COUNT(*) FROM usuarios")) = 0
    End Function

    ''' <summary>
    ''' Crea el primer administrador con la contraseña que eligió quien instala.
    ''' Solo funciona si no hay ningún usuario (si otra caja lo creó antes, lanza un aviso).
    ''' Si se pide, carga además los productos y clientes de ejemplo.
    ''' </summary>
    Public Sub CrearPrimerAdministrador(nombre As String, clave As String, cargarEjemplos As Boolean)
        nombre = If(nombre, "").Trim()
        If nombre = "" Then Throw New ArgumentException("Escriba el nombre del usuario.")
        If If(clave, "").Length < Seguridad.LargoMinimoClave Then
            Throw New ArgumentException("La contraseña debe tener al menos " & Seguridad.LargoMinimoClave & " caracteres.")
        End If
        Using cn As MySqlConnection = Abrir()
            ' Un solo INSERT que solo agrega si la tabla está vacía: dos cajas a la vez no crean dos.
            Using cmd As New MySqlCommand(
                "INSERT INTO usuarios (codigo, nombre, clave_hash, tipo, cambiar_clave) " &
                "SELECT 'UR001', @n, @h, 'Administrador', 0 FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM usuarios)", cn)
                cmd.Parameters.AddWithValue("@n", nombre)
                cmd.Parameters.AddWithValue("@h", Seguridad.CrearHash(clave))
                If cmd.ExecuteNonQuery() = 0 Then
                    Throw New InvalidOperationException("El administrador ya fue creado. Inicie sesión con ese usuario.")
                End If
            End Using
            If cargarEjemplos Then EjecutarScript(cn, LeerRecurso("datos_iniciales.sql"))
        End Using
    End Sub

    ''' <summary>
    ''' Agrega columnas nuevas a tablas que ya existían en versiones anteriores del programa.
    ''' Se revisa information_schema para que funcione igual en MySQL y en MariaDB.
    ''' </summary>
    Private Sub Migrar(cn As MySqlConnection, nombreBd As String)
        AsegurarColumna(cn, nombreBd, "ventas", "metodo_pago", "VARCHAR(20) NOT NULL DEFAULT 'Efectivo'")
        AsegurarColumna(cn, nombreBd, "ventas", "estado", "VARCHAR(12) NOT NULL DEFAULT 'Completada'")
        AsegurarColumna(cn, nombreBd, "ventas", "turno_id", "INT NULL")
        AsegurarColumna(cn, nombreBd, "ventas", "anulada_por", "VARCHAR(80) NOT NULL DEFAULT ''")
        AsegurarColumna(cn, nombreBd, "ventas", "anulada_fecha", "DATETIME NULL")
        AsegurarColumna(cn, nombreBd, "ventas", "anulada_motivo", "VARCHAR(255) NOT NULL DEFAULT ''")
        AsegurarColumna(cn, nombreBd, "productos", "costo", "DECIMAL(12,2) NOT NULL DEFAULT 0")
        AsegurarColumna(cn, nombreBd, "usuarios", "cambiar_clave", "TINYINT(1) NOT NULL DEFAULT 0")
        AsegurarColumna(cn, nombreBd, "usuarios", "intentos_fallidos", "INT NOT NULL DEFAULT 0")
        AsegurarColumna(cn, nombreBd, "usuarios", "bloqueado_hasta", "DATETIME NULL")
        ' Identificador único que pone la caja a cada cobro: si se repite (doble clic, o reintento
        ' después de perder la conexión), la venta no se guarda dos veces.
        AsegurarColumna(cn, nombreBd, "ventas", "uid", "VARCHAR(36) NULL")
        AsegurarIndice(cn, nombreBd, "ventas", "ux_ventas_uid", "UNIQUE KEY `ux_ventas_uid` (`uid`)")
        ' Turno en que se anuló la venta (0 = con la caja cerrada). Así anular una venta de un
        ' turno ya cerrado no cambia el corte de ese turno.
        AsegurarColumna(cn, nombreBd, "ventas", "anulada_turno_id", "INT NULL")
        ' Impuesto por producto (general, especial o exento) y desglose por tasa en cada venta.
        AsegurarColumna(cn, nombreBd, "productos", "impuesto", "VARCHAR(10) NOT NULL DEFAULT 'general'")
        AsegurarColumna(cn, nombreBd, "detalle_venta", "impuesto", "VARCHAR(10) NOT NULL DEFAULT 'general'")
        AsegurarColumna(cn, nombreBd, "ventas", "impuesto_especial_porc", "DECIMAL(5,2) NOT NULL DEFAULT 0")
        AsegurarColumna(cn, nombreBd, "ventas", "base_general", "DECIMAL(12,2) NULL")
        AsegurarColumna(cn, nombreBd, "ventas", "base_especial", "DECIMAL(12,2) NULL")
        AsegurarColumna(cn, nombreBd, "ventas", "base_exenta", "DECIMAL(12,2) NULL")
        AsegurarColumna(cn, nombreBd, "ventas", "isv_general", "DECIMAL(12,2) NULL")
        AsegurarColumna(cn, nombreBd, "ventas", "isv_especial", "DECIMAL(12,2) NULL")
        ' Una factura emitida no se puede borrar aunque se restaure una copia anterior a su venta,
        ' así que fiscal_documentos ya no exige que la venta exista (venta_id queda como referencia).
        QuitarLlaveForanea(cn, nombreBd, "fiscal_documentos", "fk_fiscal_venta")
        ' Un producto con historial no se borra: se da de baja (deja de venderse y de listarse).
        AsegurarColumna(cn, nombreBd, "productos", "activo", "TINYINT(1) NOT NULL DEFAULT 1")
        ' Para que cada caja bloquee solo la autorización de su punto de emisión al facturar.
        AsegurarIndice(cn, nombreBd, "fiscal_autorizaciones", "ix_fiscal_aut_punto",
                       "KEY `ix_fiscal_aut_punto` (`tipo_documento`, `establecimiento`, `punto_emision`, `activa`)")
        ' Versión 2: la venta se revisa en el servidor.
        ' Huella del contenido del cobro: un reintento con el carrito cambiado no pasa por el mismo.
        AsegurarColumna(cn, nombreBd, "ventas", "huella", "CHAR(64) NULL")
        AsegurarColumna(cn, nombreBd, "ventas", "descuento_porc", "DECIMAL(5,2) NOT NULL DEFAULT 0")
        AsegurarColumna(cn, nombreBd, "ventas", "descuento_autorizado_por", "VARCHAR(80) NOT NULL DEFAULT ''")
        AsegurarColumna(cn, nombreBd, "ventas", "cliente_documento", "VARCHAR(30) NOT NULL DEFAULT ''")
        AsegurarColumna(cn, nombreBd, "ventas", "impresiones", "INT NOT NULL DEFAULT 0")
        AsegurarColumna(cn, nombreBd, "movimientos_caja", "autorizado_por", "VARCHAR(80) NOT NULL DEFAULT ''")
        ' El corte de caja y los reportes filtran por turno, estado y forma de pago; el historial
        ' de un producto, por código.
        AsegurarIndice(cn, nombreBd, "ventas", "ix_ventas_turno", "KEY `ix_ventas_turno` (`turno_id`, `estado`, `metodo_pago`)")
        AsegurarIndice(cn, nombreBd, "detalle_venta", "ix_detalle_producto", "KEY `ix_detalle_producto` (`producto_codigo`, `venta_id`)")
        ' Bitácora: quién hizo (y quién autorizó) lo delicado: descuentos, salidas de efectivo,
        ' líneas quitadas, carritos descartados y reimpresiones.
        Using cmd As New MySqlCommand(
            "CREATE TABLE IF NOT EXISTS bitacora (" &
            "  id INT AUTO_INCREMENT PRIMARY KEY," &
            "  fecha DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP," &
            "  usuario VARCHAR(80) NOT NULL DEFAULT ''," &
            "  accion VARCHAR(40) NOT NULL," &
            "  detalle VARCHAR(500) NOT NULL DEFAULT ''," &
            "  autorizado_por VARCHAR(80) NOT NULL DEFAULT ''," &
            "  equipo VARCHAR(80) NOT NULL DEFAULT ''," &
            "  KEY ix_bitacora_fecha (fecha)" &
            ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci", cn)
            cmd.ExecuteNonQuery()
        End Using
        MigrarVersion3(cn, nombreBd)
        MigrarVersion4(cn)
        MigrarVersion5(cn, nombreBd)
        MigrarVersion6(cn, nombreBd)
        MigrarVersion7(cn, nombreBd)
        MigrarVersion8(cn, nombreBd)
        MigrarVersion9(cn, nombreBd)
        MigrarVersion10(cn, nombreBd)
        MigrarVersion11(cn, nombreBd)
        MigrarVersion12(cn, nombreBd)
        MigrarVersion13(cn, nombreBd)
        MigrarVersion14(cn, nombreBd)
        MigrarVersion15(cn, nombreBd)
    End Sub

    ''' <summary>
    ''' Versión 15: restaurante. Mesas, la cuenta (comanda) abierta de cada mesa con lo que se
    ''' pidió y cuánto ya se mandó a preparar, y la estación (cocina o bar) de cada categoría.
    ''' </summary>
    Private Sub MigrarVersion15(cn As MySqlConnection, nombreBd As String)
        For Each sql As String In {
            "CREATE TABLE IF NOT EXISTS mesas (" &
            "  id INT AUTO_INCREMENT PRIMARY KEY," &
            "  nombre VARCHAR(40) NOT NULL," &
            "  area VARCHAR(40) NOT NULL DEFAULT ''," &
            "  orden INT NOT NULL DEFAULT 0," &
            "  activo TINYINT(1) NOT NULL DEFAULT 1" &
            ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4",
            "CREATE TABLE IF NOT EXISTS comandas (" &
            "  id INT AUTO_INCREMENT PRIMARY KEY," &
            "  mesa_id INT NOT NULL," &
            "  estado VARCHAR(12) NOT NULL DEFAULT 'Abierta'," &
            "  abierta DATETIME NOT NULL," &
            "  mesero VARCHAR(80) NOT NULL DEFAULT ''," &
            "  personas INT NOT NULL DEFAULT 0," &
            "  venta_id INT NULL," &
            "  cerrada DATETIME NULL," &
            "  motivo VARCHAR(200) NOT NULL DEFAULT ''," &
            "  KEY ix_comandas_mesa (mesa_id, estado)," &
            "  KEY ix_comandas_venta (venta_id)" &
            ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4",
            "CREATE TABLE IF NOT EXISTS detalle_comanda (" &
            "  id INT AUTO_INCREMENT PRIMARY KEY," &
            "  comanda_id INT NOT NULL," &
            "  producto_codigo VARCHAR(30) NOT NULL," &
            "  descripcion VARCHAR(255) NOT NULL DEFAULT ''," &
            "  cantidad DECIMAL(12,3) NOT NULL," &
            "  enviado DECIMAL(12,3) NOT NULL DEFAULT 0," &
            "  nota VARCHAR(120) NOT NULL DEFAULT ''," &
            "  estacion VARCHAR(20) NOT NULL DEFAULT ''," &
            "  agregado DATETIME NOT NULL," &
            "  usuario VARCHAR(80) NOT NULL DEFAULT ''," &
            "  KEY ix_detalle_comanda (comanda_id)" &
            ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4"}
            Using cmd As New MySqlCommand(sql, cn)
                cmd.ExecuteNonQuery()
            End Using
        Next
        AsegurarColumna(cn, nombreBd, "genero", "estacion", "VARCHAR(20) NOT NULL DEFAULT ''")
    End Sub

    ''' <summary>
    ''' Versión 14: precios con ISV incluido (cada venta, cotización y apartado guarda con qué modo
    ''' se calculó, así una devolución o una reimpresión da lo mismo aunque después se cambie) y
    ''' listas de precio por cliente, y números de serie e IMEI con garantía.
    ''' </summary>
    Private Sub MigrarVersion14(cn As MySqlConnection, nombreBd As String)
        For Each tabla As String In {"ventas", "cotizaciones", "apartados"}
            AsegurarColumna(cn, nombreBd, tabla, "precios_con_isv", "TINYINT(1) NOT NULL DEFAULT 0")
        Next
        For Each sql As String In {
            "CREATE TABLE IF NOT EXISTS listas_precio (" &
            "  id INT AUTO_INCREMENT PRIMARY KEY," &
            "  nombre VARCHAR(60) NOT NULL," &
            "  porcentaje DECIMAL(5,2) NOT NULL DEFAULT 0," &
            "  UNIQUE KEY ux_listas_nombre (nombre)" &
            ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4",
            "CREATE TABLE IF NOT EXISTS precios_lista (" &
            "  lista_id INT NOT NULL," &
            "  producto_codigo VARCHAR(30) NOT NULL," &
            "  precio DECIMAL(12,2) NOT NULL," &
            "  PRIMARY KEY (lista_id, producto_codigo)" &
            ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4"}
            Using cmd As New MySqlCommand(sql, cn)
                cmd.ExecuteNonQuery()
            End Using
        Next
        AsegurarColumna(cn, nombreBd, "clientes", "lista_id", "INT NULL")
        ' Números de serie e IMEI con garantía.
        Using cmd As New MySqlCommand(
            "CREATE TABLE IF NOT EXISTS series (" &
            "  id INT AUTO_INCREMENT PRIMARY KEY," &
            "  producto_codigo VARCHAR(30) NOT NULL," &
            "  serie VARCHAR(60) NOT NULL," &
            "  estado VARCHAR(12) NOT NULL DEFAULT 'Disponible'," &
            "  entrada DATETIME NOT NULL," &
            "  referencia VARCHAR(120) NOT NULL DEFAULT ''," &
            "  venta_id INT NULL," &
            "  vendida DATETIME NULL," &
            "  garantia_hasta DATE NULL," &
            "  UNIQUE KEY ux_series_producto (producto_codigo, serie)," &
            "  KEY ix_series_serie (serie)," &
            "  KEY ix_series_venta (venta_id)" &
            ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4", cn)
            cmd.ExecuteNonQuery()
        End Using
        AsegurarColumna(cn, nombreBd, "productos", "usa_series", "TINYINT(1) NOT NULL DEFAULT 0")
        AsegurarColumna(cn, nombreBd, "productos", "garantia_meses", "INT NOT NULL DEFAULT 0")
    End Sub

    ''' <summary>
    ''' Versión 13: combos (un producto sin stock propio que al venderse descuenta los productos
    ''' que lleva, anotados por venta para devolverlos igual) y lotes con vencimiento (lo que sale
    ''' se descuenta primero del lote que vence antes).
    ''' </summary>
    Private Sub MigrarVersion13(cn As MySqlConnection, nombreBd As String)
        For Each sql As String In {
            "CREATE TABLE IF NOT EXISTS componentes_producto (" &
            "  producto_codigo VARCHAR(30) NOT NULL," &
            "  componente_codigo VARCHAR(30) NOT NULL," &
            "  cantidad DECIMAL(12,3) NOT NULL," &
            "  PRIMARY KEY (producto_codigo, componente_codigo)" &
            ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4",
            "CREATE TABLE IF NOT EXISTS componentes_vendidos (" &
            "  id INT AUTO_INCREMENT PRIMARY KEY," &
            "  venta_id INT NOT NULL," &
            "  producto_codigo VARCHAR(30) NOT NULL," &
            "  componente_codigo VARCHAR(30) NOT NULL," &
            "  cantidad DECIMAL(12,3) NOT NULL," &
            "  devuelto DECIMAL(12,3) NOT NULL DEFAULT 0," &
            "  KEY ix_componentes_vendidos (venta_id)" &
            ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4",
            "CREATE TABLE IF NOT EXISTS lotes (" &
            "  id INT AUTO_INCREMENT PRIMARY KEY," &
            "  producto_codigo VARCHAR(30) NOT NULL," &
            "  lote VARCHAR(40) NOT NULL DEFAULT ''," &
            "  vence DATE NULL," &
            "  cantidad DECIMAL(12,3) NOT NULL," &
            "  inicial DECIMAL(12,3) NOT NULL," &
            "  fecha DATETIME NOT NULL," &
            "  referencia VARCHAR(120) NOT NULL DEFAULT ''," &
            "  KEY ix_lotes_producto (producto_codigo, cantidad)," &
            "  KEY ix_lotes_vence (vence)" &
            ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4"}
            Using cmd As New MySqlCommand(sql, cn)
                cmd.ExecuteNonQuery()
            End Using
        Next
        AsegurarColumna(cn, nombreBd, "productos", "usa_lotes", "TINYINT(1) NOT NULL DEFAULT 0")
    End Sub

    ''' <summary>
    ''' Versión 12: pedidos a proveedores que llegan por partes. El pedido guarda lo pedido y lo
    ''' recibido de cada producto; cada entrega se registra como una compra (compras.pedido_id).
    ''' </summary>
    Private Sub MigrarVersion12(cn As MySqlConnection, nombreBd As String)
        For Each sql As String In {
            "CREATE TABLE IF NOT EXISTS pedidos_compra (" &
            "  id INT AUTO_INCREMENT PRIMARY KEY," &
            "  fecha DATETIME NOT NULL," &
            "  proveedor_id INT NOT NULL," &
            "  usuario VARCHAR(80) NOT NULL DEFAULT ''," &
            "  nota VARCHAR(255) NOT NULL DEFAULT ''," &
            "  estado VARCHAR(12) NOT NULL DEFAULT 'Pendiente'," &
            "  cerrado_por VARCHAR(80) NULL," &
            "  cerrado_fecha DATETIME NULL," &
            "  cerrado_motivo VARCHAR(255) NULL," &
            "  KEY ix_pedidos_estado (estado, fecha)" &
            ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4",
            "CREATE TABLE IF NOT EXISTS detalle_pedido (" &
            "  id INT AUTO_INCREMENT PRIMARY KEY," &
            "  pedido_id INT NOT NULL," &
            "  producto_codigo VARCHAR(30) NOT NULL," &
            "  descripcion VARCHAR(255) NOT NULL DEFAULT ''," &
            "  cantidad DECIMAL(12,3) NOT NULL," &
            "  recibido DECIMAL(12,3) NOT NULL DEFAULT 0," &
            "  costo DECIMAL(12,2) NOT NULL DEFAULT 0," &
            "  KEY ix_detalle_pedido (pedido_id)" &
            ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4"}
            Using cmd As New MySqlCommand(sql, cn)
                cmd.ExecuteNonQuery()
            End Using
        Next
        AsegurarColumna(cn, nombreBd, "compras", "pedido_id", "INT NULL")
    End Sub

    ''' <summary>
    ''' Versión 11: cantidades con decimales (se vende por peso o por medida). Las cantidades y el
    ''' stock pasan a DECIMAL(12,3) y cada producto dice su unidad y si se vende fraccionado. Un
    ''' producto que no es fraccionado se sigue vendiendo solo por unidades enteras.
    ''' </summary>
    Private Sub MigrarVersion11(cn As MySqlConnection, nombreBd As String)
        Const Cantidad As String = "DECIMAL(12,3) NOT NULL"
        AsegurarDecimales(cn, nombreBd, "productos", {"stock", Cantidad & " DEFAULT 0"}, {"stock_minimo", Cantidad & " DEFAULT 5"})
        AsegurarDecimales(cn, nombreBd, "detalle_venta", {"cantidad", Cantidad}, {"devuelto", Cantidad & " DEFAULT 0"})
        AsegurarDecimales(cn, nombreBd, "movimientos_inventario", {"cantidad", Cantidad}, {"stock_resultante", Cantidad})
        For Each tabla As String In {"detalle_devolucion", "detalle_compra", "detalle_cotizacion", "detalle_apartado"}
            AsegurarDecimales(cn, nombreBd, tabla, {"cantidad", Cantidad})
        Next
        AsegurarColumna(cn, nombreBd, "productos", "unidad", "VARCHAR(10) NOT NULL DEFAULT ''")
        AsegurarColumna(cn, nombreBd, "productos", "fraccionable", "TINYINT(1) NOT NULL DEFAULT 0")
    End Sub

    ''' <summary>
    ''' Cambia a decimal las columnas que todavía son enteras, todas las de una tabla en un solo
    ''' ALTER (con un millón de ventas, cada ALTER copia la tabla entera una vez).
    ''' </summary>
    Private Sub AsegurarDecimales(cn As MySqlConnection, nombreBd As String, tabla As String, ParamArray columnas()() As String)
        Dim cambios As New List(Of String)()
        For Each c As String() In columnas
            Using cmd As New MySqlCommand(
                "SELECT DATA_TYPE FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = @b AND TABLE_NAME = @t AND COLUMN_NAME = @c", cn)
                cmd.Parameters.AddWithValue("@b", nombreBd)
                cmd.Parameters.AddWithValue("@t", tabla)
                cmd.Parameters.AddWithValue("@c", c(0))
                Dim tipo As String = Convert.ToString(cmd.ExecuteScalar())
                If tipo <> "" AndAlso Not String.Equals(tipo, "decimal", StringComparison.OrdinalIgnoreCase) Then
                    cambios.Add("MODIFY COLUMN `" & c(0) & "` " & c(1))
                End If
            End Using
        Next
        If cambios.Count = 0 Then Return
        ' Los nombres vienen de este archivo (no del usuario), por eso se pueden concatenar.
        Using cmd As New MySqlCommand("ALTER TABLE `" & tabla & "` " & String.Join(", ", cambios), cn)
            cmd.CommandTimeout = 0
            cmd.ExecuteNonQuery()
        End Using
    End Sub

    ''' <summary>
    ''' Versión 10: precio rebajado por renglón. detalle_venta.precio_lista guarda el precio de
    ''' lista cuando el renglón se vendió más barato con autorización (NULL si no).
    ''' </summary>
    Private Sub MigrarVersion10(cn As MySqlConnection, nombreBd As String)
        AsegurarColumna(cn, nombreBd, "detalle_venta", "precio_lista", "DECIMAL(12,2) NULL")
    End Sub

    ''' <summary>
    ''' Versión 9: índices para bases grandes (probado con 100 mil productos y un millón de ventas).
    ''' La última venta de un cajero, los totales por fechas (cubren estado y total, y en pagos el
    ''' monto), los listados por nombre o descripción y las salidas de caja por fecha.
    ''' </summary>
    Private Sub MigrarVersion9(cn As MySqlConnection, nombreBd As String)
        AsegurarIndice(cn, nombreBd, "ventas", "ix_ventas_cajero", "KEY ix_ventas_cajero (cajero, id)")
        AsegurarIndice(cn, nombreBd, "ventas", "ix_ventas_fecha_estado", "KEY ix_ventas_fecha_estado (fecha, estado, total)")
        QuitarIndice(cn, nombreBd, "ventas", "ix_ventas_fecha")
        AsegurarIndice(cn, nombreBd, "pagos", "ix_pagos_venta_monto", "KEY ix_pagos_venta_monto (venta_id, metodo, monto)")
        QuitarIndice(cn, nombreBd, "pagos", "ix_pagos_venta")
        AsegurarIndice(cn, nombreBd, "productos", "ix_productos_descripcion", "KEY ix_productos_descripcion (descripcion)")
        AsegurarIndice(cn, nombreBd, "clientes", "ix_clientes_nombre", "KEY ix_clientes_nombre (nombre)")
        AsegurarIndice(cn, nombreBd, "movimientos_caja", "ix_movcaja_fecha", "KEY ix_movcaja_fecha (fecha)")
    End Sub

    ''' <summary>Versión 8: cotizaciones, apartados y cuentas por pagar a proveedores.</summary>
    Private Sub MigrarVersion8(cn As MySqlConnection, nombreBd As String)
        AsegurarColumna(cn, nombreBd, "compras", "al_credito", "TINYINT(1) NOT NULL DEFAULT 0")
        For Each sql As String In {
            "CREATE TABLE IF NOT EXISTS cotizaciones (" &
            "  id INT AUTO_INCREMENT PRIMARY KEY," &
            "  fecha DATETIME NOT NULL," &
            "  vence DATE NOT NULL," &
            "  cliente_codigo VARCHAR(20) NULL," &
            "  cliente_nombre VARCHAR(150) NOT NULL DEFAULT ''," &
            "  nota VARCHAR(200) NOT NULL DEFAULT ''," &
            "  subtotal DECIMAL(12,2) NOT NULL DEFAULT 0," &
            "  impuesto DECIMAL(12,2) NOT NULL DEFAULT 0," &
            "  total DECIMAL(12,2) NOT NULL DEFAULT 0," &
            "  tasa_general DECIMAL(5,2) NOT NULL DEFAULT 0," &
            "  tasa_especial DECIMAL(5,2) NOT NULL DEFAULT 0," &
            "  usuario VARCHAR(80) NOT NULL DEFAULT ''," &
            "  KEY ix_cotizaciones_fecha (fecha)" &
            ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4",
            "CREATE TABLE IF NOT EXISTS detalle_cotizacion (" &
            "  id INT AUTO_INCREMENT PRIMARY KEY," &
            "  cotizacion_id INT NOT NULL," &
            "  producto_codigo VARCHAR(50) NOT NULL," &
            "  descripcion VARCHAR(255) NOT NULL DEFAULT ''," &
            "  cantidad DECIMAL(12,3) NOT NULL," &
            "  precio DECIMAL(12,2) NOT NULL," &
            "  impuesto VARCHAR(20) NOT NULL DEFAULT 'general'," &
            "  KEY ix_detalle_cotizacion (cotizacion_id)" &
            ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4",
            "CREATE TABLE IF NOT EXISTS apartados (" &
            "  id INT AUTO_INCREMENT PRIMARY KEY," &
            "  fecha DATETIME NOT NULL," &
            "  vence DATE NOT NULL," &
            "  cliente_codigo VARCHAR(20) NOT NULL," &
            "  cliente_nombre VARCHAR(150) NOT NULL DEFAULT ''," &
            "  total DECIMAL(12,2) NOT NULL," &
            "  tasa_general DECIMAL(5,2) NOT NULL DEFAULT 0," &
            "  tasa_especial DECIMAL(5,2) NOT NULL DEFAULT 0," &
            "  estado VARCHAR(12) NOT NULL DEFAULT 'Pendiente'," &
            "  usuario VARCHAR(80) NOT NULL DEFAULT ''," &
            "  venta_id INT NULL," &
            "  cerrado DATETIME NULL," &
            "  motivo VARCHAR(200) NOT NULL DEFAULT ''," &
            "  KEY ix_apartados_estado (estado, id)," &
            "  KEY ix_apartados_cliente (cliente_codigo)," &
            "  KEY ix_apartados_venta (venta_id)" &
            ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4",
            "CREATE TABLE IF NOT EXISTS detalle_apartado (" &
            "  id INT AUTO_INCREMENT PRIMARY KEY," &
            "  apartado_id INT NOT NULL," &
            "  producto_codigo VARCHAR(50) NOT NULL," &
            "  descripcion VARCHAR(255) NOT NULL DEFAULT ''," &
            "  cantidad DECIMAL(12,3) NOT NULL," &
            "  precio DECIMAL(12,2) NOT NULL," &
            "  impuesto VARCHAR(20) NOT NULL DEFAULT 'general'," &
            "  controla_stock TINYINT(1) NOT NULL DEFAULT 1," &
            "  KEY ix_detalle_apartado (apartado_id)" &
            ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4",
            "CREATE TABLE IF NOT EXISTS abonos_apartado (" &
            "  id INT AUTO_INCREMENT PRIMARY KEY," &
            "  apartado_id INT NOT NULL," &
            "  fecha DATETIME NOT NULL," &
            "  monto DECIMAL(12,2) NOT NULL," &
            "  metodo VARCHAR(20) NOT NULL DEFAULT ''," &
            "  referencia VARCHAR(120) NOT NULL DEFAULT ''," &
            "  usuario VARCHAR(80) NOT NULL DEFAULT ''," &
            "  turno_id INT NULL," &
            "  KEY ix_abonos_apartado (apartado_id)" &
            ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4",
            "CREATE TABLE IF NOT EXISTS pagos_proveedor (" &
            "  id INT AUTO_INCREMENT PRIMARY KEY," &
            "  proveedor_id INT NOT NULL," &
            "  fecha DATETIME NOT NULL," &
            "  monto DECIMAL(12,2) NOT NULL," &
            "  metodo VARCHAR(20) NOT NULL DEFAULT ''," &
            "  referencia VARCHAR(120) NOT NULL DEFAULT ''," &
            "  usuario VARCHAR(80) NOT NULL DEFAULT ''," &
            "  turno_id INT NULL," &
            "  KEY ix_pagos_proveedor (proveedor_id, fecha)" &
            ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4"}
            Using cmd As New MySqlCommand(sql, cn)
                cmd.ExecuteNonQuery()
            End Using
        Next
    End Sub

    ''' <summary>Versión 7: crédito a clientes (límite y cuenta con cargos y abonos).</summary>
    Private Sub MigrarVersion7(cn As MySqlConnection, nombreBd As String)
        AsegurarColumna(cn, nombreBd, "clientes", "limite_credito", "DECIMAL(12,2) NOT NULL DEFAULT 0")
        Using cmd As New MySqlCommand(
            "CREATE TABLE IF NOT EXISTS cuenta_cliente (" &
            "  id INT AUTO_INCREMENT PRIMARY KEY," &
            "  cliente_codigo VARCHAR(20) NOT NULL," &
            "  fecha DATETIME NOT NULL," &
            "  tipo VARCHAR(20) NOT NULL," &
            "  monto DECIMAL(12,2) NOT NULL," &
            "  venta_id INT NULL," &
            "  referencia VARCHAR(120) NOT NULL DEFAULT ''," &
            "  metodo VARCHAR(20) NOT NULL DEFAULT ''," &
            "  usuario VARCHAR(80) NOT NULL DEFAULT ''," &
            "  turno_id INT NULL," &
            "  KEY ix_cuenta_cliente (cliente_codigo, fecha)," &
            "  KEY ix_cuenta_venta (venta_id)" &
            ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4", cn)
            cmd.ExecuteNonQuery()
        End Using
    End Sub

    ''' <summary>Versión 6: proveedores, compras con su costo y el costo de cada línea vendida.</summary>
    Private Sub MigrarVersion6(cn As MySqlConnection, nombreBd As String)
        AsegurarColumna(cn, nombreBd, "detalle_venta", "costo", "DECIMAL(12,2) NULL")
        For Each sql As String In {
            "CREATE TABLE IF NOT EXISTS proveedores (" &
            "  id INT AUTO_INCREMENT PRIMARY KEY," &
            "  nombre VARCHAR(150) NOT NULL," &
            "  rtn VARCHAR(30) NOT NULL DEFAULT ''," &
            "  telefono VARCHAR(30) NOT NULL DEFAULT ''," &
            "  contacto VARCHAR(120) NOT NULL DEFAULT ''," &
            "  activo TINYINT(1) NOT NULL DEFAULT 1," &
            "  KEY ix_proveedores_nombre (nombre)" &
            ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4",
            "CREATE TABLE IF NOT EXISTS compras (" &
            "  id INT AUTO_INCREMENT PRIMARY KEY," &
            "  fecha DATETIME NOT NULL," &
            "  proveedor_id INT NOT NULL," &
            "  factura VARCHAR(40) NOT NULL DEFAULT ''," &
            "  usuario VARCHAR(80) NOT NULL DEFAULT ''," &
            "  total DECIMAL(12,2) NOT NULL DEFAULT 0," &
            "  nota VARCHAR(255) NOT NULL DEFAULT ''," &
            "  estado VARCHAR(12) NOT NULL DEFAULT 'Recibida'," &
            "  anulada_por VARCHAR(80) NOT NULL DEFAULT ''," &
            "  anulada_motivo VARCHAR(255) NOT NULL DEFAULT ''," &
            "  KEY ix_compras_fecha (fecha)," &
            "  KEY ix_compras_proveedor (proveedor_id)" &
            ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4",
            "CREATE TABLE IF NOT EXISTS detalle_compra (" &
            "  id INT AUTO_INCREMENT PRIMARY KEY," &
            "  compra_id INT NOT NULL," &
            "  producto_codigo VARCHAR(30) NOT NULL," &
            "  descripcion VARCHAR(255) NOT NULL DEFAULT ''," &
            "  cantidad DECIMAL(12,3) NOT NULL," &
            "  costo DECIMAL(12,2) NOT NULL," &
            "  importe DECIMAL(12,2) NOT NULL," &
            "  KEY ix_detalle_compra (compra_id)," &
            "  KEY ix_detalle_compra_producto (producto_codigo)" &
            ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4"}
            Using cmd As New MySqlCommand(sql, cn)
                cmd.ExecuteNonQuery()
            End Using
        Next
    End Sub

    ''' <summary>
    ''' Versión 5: servicios (sin control de stock), precio por mayor desde cierta cantidad y otros
    ''' códigos de barras por producto.
    ''' </summary>
    Private Sub MigrarVersion5(cn As MySqlConnection, nombreBd As String)
        AsegurarColumna(cn, nombreBd, "productos", "controla_stock", "TINYINT(1) NOT NULL DEFAULT 1")
        AsegurarColumna(cn, nombreBd, "productos", "precio_mayoreo", "DECIMAL(12,2) NULL")
        AsegurarColumna(cn, nombreBd, "productos", "mayoreo_desde", "INT NOT NULL DEFAULT 0")
        Using cmd As New MySqlCommand(
            "CREATE TABLE IF NOT EXISTS codigos_producto (" &
            "  codigo VARCHAR(64) NOT NULL PRIMARY KEY," &
            "  producto_codigo VARCHAR(30) NOT NULL," &
            "  KEY ix_codigos_producto (producto_codigo)" &
            ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4", cn)   ' La misma intercalación que productos (se juntan por código).
            cmd.ExecuteNonQuery()
        End Using
    End Sub

    ''' <summary>Versión 4: pagos mixtos (tabla pagos) y ventas en espera.</summary>
    Private Sub MigrarVersion4(cn As MySqlConnection)
        For Each sql As String In {
            "CREATE TABLE IF NOT EXISTS pagos (" &
            "  id INT AUTO_INCREMENT PRIMARY KEY," &
            "  venta_id INT NOT NULL," &
            "  metodo VARCHAR(20) NOT NULL," &
            "  monto DECIMAL(12,2) NOT NULL," &
            "  referencia VARCHAR(60) NOT NULL DEFAULT ''," &
            "  KEY ix_pagos_venta (venta_id, metodo)" &
            ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci",
            "CREATE TABLE IF NOT EXISTS ventas_espera (" &
            "  id INT AUTO_INCREMENT PRIMARY KEY," &
            "  equipo VARCHAR(80) NOT NULL DEFAULT ''," &
            "  usuario VARCHAR(80) NOT NULL DEFAULT ''," &
            "  creado DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP," &
            "  nota VARCHAR(100) NOT NULL DEFAULT ''," &
            "  cliente_codigo VARCHAR(20) NOT NULL DEFAULT ''," &
            "  lineas TEXT NOT NULL," &
            "  total DECIMAL(12,2) NOT NULL DEFAULT 0" &
            ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci"}
            Using cmd As New MySqlCommand(sql, cn)
                cmd.ExecuteNonQuery()
            End Using
        Next
    End Sub

    ''' <summary>
    ''' Las ventas que no tienen sus formas de pago en la tabla pagos (las de antes de la versión 4, o
    ''' las de una copia vieja recién restaurada) se pagaron con una sola: se anota con su total.
    ''' </summary>
    Friend Sub CompletarPagos(cn As MySqlConnection)
        Using cmd As New MySqlCommand(
            "INSERT INTO pagos (venta_id, metodo, monto) " &
            "SELECT v.id, v.metodo_pago, v.total FROM ventas v WHERE NOT EXISTS (SELECT 1 FROM pagos p WHERE p.venta_id = v.id)", cn)
            cmd.CommandTimeout = 600
            cmd.ExecuteNonQuery()
        End Using
    End Sub

    ''' <summary>
    ''' Versión 3: roles con permisos, PIN de autorización, bitácora encadenada, varias cajas,
    ''' devoluciones (notas de crédito), clientes exentos y cola de impresión.
    ''' </summary>
    Private Sub MigrarVersion3(cn As MySqlConnection, nombreBd As String)
        AsegurarColumna(cn, nombreBd, "usuarios", "pin_hash", "VARCHAR(200) NOT NULL DEFAULT ''")
        AsegurarColumna(cn, nombreBd, "bitacora", "anterior", "CHAR(64) NULL")
        AsegurarColumna(cn, nombreBd, "bitacora", "huella", "CHAR(64) NULL")
        For Each sql As String In {
            "CREATE TABLE IF NOT EXISTS roles_permisos (" &
            "  rol VARCHAR(20) NOT NULL," &
            "  permiso VARCHAR(30) NOT NULL," &
            "  PRIMARY KEY (rol, permiso)" &
            ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci",
            "CREATE TABLE IF NOT EXISTS bitacora_cadena (" &
            "  id INT NOT NULL PRIMARY KEY," &
            "  ultima CHAR(64) NOT NULL DEFAULT ''" &
            ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci",
            "CREATE TABLE IF NOT EXISTS cajas (" &
            "  id INT AUTO_INCREMENT PRIMARY KEY," &
            "  nombre VARCHAR(60) NOT NULL," &
            "  equipo VARCHAR(80) NOT NULL DEFAULT ''," &
            "  activa TINYINT(1) NOT NULL DEFAULT 1," &
            "  UNIQUE KEY ux_cajas_nombre (nombre)" &
            ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci",
            "CREATE TABLE IF NOT EXISTS devoluciones (" &
            "  id INT AUTO_INCREMENT PRIMARY KEY," &
            "  venta_id INT NOT NULL," &
            "  fecha DATETIME NOT NULL," &
            "  usuario VARCHAR(80) NOT NULL DEFAULT ''," &
            "  autorizado_por VARCHAR(80) NOT NULL DEFAULT ''," &
            "  motivo VARCHAR(255) NOT NULL DEFAULT ''," &
            "  turno_id INT NULL," &
            "  metodo_pago VARCHAR(20) NOT NULL DEFAULT 'Efectivo'," &
            "  subtotal DECIMAL(12,2) NOT NULL DEFAULT 0," &
            "  descuento DECIMAL(12,2) NOT NULL DEFAULT 0," &
            "  impuesto DECIMAL(12,2) NOT NULL DEFAULT 0," &
            "  total DECIMAL(12,2) NOT NULL DEFAULT 0," &
            "  base_general DECIMAL(12,2) NOT NULL DEFAULT 0," &
            "  base_especial DECIMAL(12,2) NOT NULL DEFAULT 0," &
            "  base_exenta DECIMAL(12,2) NOT NULL DEFAULT 0," &
            "  isv_general DECIMAL(12,2) NOT NULL DEFAULT 0," &
            "  isv_especial DECIMAL(12,2) NOT NULL DEFAULT 0," &
            "  uid VARCHAR(36) NULL," &
            "  UNIQUE KEY ux_devoluciones_uid (uid)," &
            "  KEY ix_devoluciones_venta (venta_id)," &
            "  KEY ix_devoluciones_turno (turno_id)" &
            ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci",
            "CREATE TABLE IF NOT EXISTS detalle_devolucion (" &
            "  id INT AUTO_INCREMENT PRIMARY KEY," &
            "  devolucion_id INT NOT NULL," &
            "  detalle_id INT NOT NULL," &
            "  producto_codigo VARCHAR(50) NOT NULL," &
            "  descripcion VARCHAR(200) NOT NULL DEFAULT ''," &
            "  cantidad DECIMAL(12,3) NOT NULL," &
            "  precio DECIMAL(12,2) NOT NULL," &
            "  impuesto VARCHAR(10) NOT NULL DEFAULT 'general'," &
            "  importe DECIMAL(12,2) NOT NULL," &
            "  devuelto_al_stock TINYINT(1) NOT NULL DEFAULT 1," &
            "  KEY ix_detalle_devolucion (devolucion_id)," &
            "  KEY ix_detalle_devolucion_linea (detalle_id)" &
            ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci",
            "CREATE TABLE IF NOT EXISTS cola_impresion (" &
            "  id INT AUTO_INCREMENT PRIMARY KEY," &
            "  equipo VARCHAR(80) NOT NULL," &
            "  tipo VARCHAR(20) NOT NULL," &
            "  referencia INT NOT NULL," &
            "  creado DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP," &
            "  intentos INT NOT NULL DEFAULT 0," &
            "  ultimo_error VARCHAR(255) NOT NULL DEFAULT ''," &
            "  impreso DATETIME NULL," &
            "  KEY ix_cola_pendiente (equipo, impreso)" &
            ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci",
            "CREATE TABLE IF NOT EXISTS logo_negocio (" &
            "  id TINYINT NOT NULL PRIMARY KEY," &
            "  imagen MEDIUMBLOB NOT NULL," &
            "  actualizado DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP" &
            ") ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci"}
            Using cmd As New MySqlCommand(sql, cn)
                cmd.ExecuteNonQuery()
            End Using
        Next
        ' Varias cajas: cada turno es de una caja (los de antes quedan en la caja 1).
        AsegurarColumna(cn, nombreBd, "turnos_caja", "caja_id", "INT NOT NULL DEFAULT 1")
        AsegurarColumna(cn, nombreBd, "turnos_caja", "fondo_siguiente", "DECIMAL(12,2) NULL")
        AsegurarColumna(cn, nombreBd, "turnos_caja", "conteo", "VARCHAR(500) NOT NULL DEFAULT ''")
        AsegurarIndice(cn, nombreBd, "turnos_caja", "ix_turnos_caja", "KEY `ix_turnos_caja` (`caja_id`, `cerrado`)")
        Using cmd As New MySqlCommand("INSERT IGNORE INTO cajas (id, nombre, equipo) VALUES (1, 'Caja 1', '')", cn)
            cmd.ExecuteNonQuery()
        End Using
        ' Clientes exentos de ISV (con orden de compra exenta, constancia o registro).
        AsegurarColumna(cn, nombreBd, "clientes", "exento", "TINYINT(1) NOT NULL DEFAULT 0")
        AsegurarColumna(cn, nombreBd, "ventas", "exento_documento", "VARCHAR(60) NOT NULL DEFAULT ''")
        AsegurarColumna(cn, nombreBd, "detalle_venta", "devuelto", "DECIMAL(12,3) NOT NULL DEFAULT 0")
        ' Notas de crédito: una venta puede tener varias (una por devolución), así que la llave
        ' única de fiscal_documentos pasa a incluir la devolución (0 en la factura).
        AsegurarColumna(cn, nombreBd, "fiscal_documentos", "devolucion_id", "INT NOT NULL DEFAULT 0")
        AsegurarColumna(cn, nombreBd, "fiscal_documentos", "documento_referencia", "VARCHAR(30) NOT NULL DEFAULT ''")
        AsegurarIndice(cn, nombreBd, "fiscal_documentos", "uq_fiscal_documento",
                       "UNIQUE KEY `uq_fiscal_documento` (`venta_id`, `tipo_documento`, `devolucion_id`)")
        QuitarIndice(cn, nombreBd, "fiscal_documentos", "uq_fiscal_venta")
        ' Permisos con que nace cada rol: solo la primera vez (después los cambia el administrador).
        Using cmd As New MySqlCommand("SELECT COUNT(*) FROM ajustes WHERE clave = 'permisos.iniciales'", cn)
            If Convert.ToInt64(cmd.ExecuteScalar()) = 0 Then
                For Each rol As String In Roles.Todos
                    For Each p As String In Roles.PorOmision(rol)
                        Using ins As New MySqlCommand("INSERT IGNORE INTO roles_permisos (rol, permiso) VALUES (@r, @p)", cn)
                            ins.Parameters.AddWithValue("@r", rol)
                            ins.Parameters.AddWithValue("@p", p)
                            ins.ExecuteNonQuery()
                        End Using
                    Next
                Next
                Using ins As New MySqlCommand("INSERT IGNORE INTO ajustes (clave, valor) VALUES ('permisos.iniciales', '1')", cn)
                    ins.ExecuteNonQuery()
                End Using
            End If
        End Using
    End Sub

    ''' <summary>
    ''' Versión de las reglas de la base. Sube cuando un cambio hace que un programa más viejo
    ''' guarde datos mal (por ejemplo, ventas sin revisar en el servidor).
    ''' </summary>
    Public Const VersionEsquema As Integer = 16

    Private Const MensajeVersionVieja As String =
        "Este programa es más viejo que la base de datos (otra computadora ya se actualizó). Instale la versión nueva en esta computadora."

    Private Function VersionGuardada(cn As MySqlConnection, tx As MySqlTransaction) As Integer
        Using cmd As New MySqlCommand("SELECT valor FROM ajustes WHERE clave = 'esquema.version'", cn, tx)
            Dim r As Object = cmd.ExecuteScalar()
            Dim n As Integer
            If r Is Nothing OrElse r Is DBNull.Value OrElse Not Integer.TryParse(Convert.ToString(r), n) Then Return 0
            Return n
        End Using
    End Function

    ''' <summary>Falla si la base es de una versión más nueva que este programa (dentro de una transacción).</summary>
    Public Sub ExigirVersionEn(cn As MySqlConnection, tx As MySqlTransaction)
        If VersionGuardada(cn, tx) > VersionEsquema Then Throw New InvalidOperationException(MensajeVersionVieja)
        ' Mientras se restaura una copia, ninguna caja vende (la venta se perdería al terminar).
        Using cmd As New MySqlCommand("SELECT valor FROM ajustes WHERE clave = 'mantenimiento'", cn, tx)
            If Convert.ToString(cmd.ExecuteScalar()) = "1" Then
                Throw New InvalidOperationException("Se está restaurando una copia de seguridad. Espere a que termine y vuelva a intentar.")
            End If
        End Using
    End Sub

    ''' <summary>
    ''' Pone los ajustes que tienen que existir (impuesto sin factura y descuento, que antes iban en
    ''' el config.ini de cada caja) y anota la versión de la base. También se llama después de
    ''' restaurar una copia vieja.
    ''' </summary>
    Public Sub CompletarAjustes(cn As MySqlConnection)
        Dim inv As Globalization.CultureInfo = Globalization.CultureInfo.InvariantCulture
        ' Versión antes de anotar la nueva: si la base sube de versión (o se restauró una copia vieja)
        ' se completan los pagos de las ventas antiguas.
        Dim anterior As Integer = VersionGuardada(cn, Nothing)
        For Each par In New Dictionary(Of String, String) From {
                {"venta.impuesto", AppConfig.ImpuestoPorc.ToString(inv)},
                {"venta.descuento", AppConfig.DescuentoPorc.ToString(inv)}}
            Using cmd As New MySqlCommand("INSERT IGNORE INTO ajustes (clave, valor) VALUES (@c, @v)", cn)
                cmd.Parameters.AddWithValue("@c", par.Key)
                cmd.Parameters.AddWithValue("@v", par.Value)
                cmd.ExecuteNonQuery()
            End Using
        Next
        Using cmd As New MySqlCommand(
            "INSERT INTO ajustes (clave, valor) VALUES ('esquema.version', @v) " &
            "ON DUPLICATE KEY UPDATE valor = IF(CAST(valor AS UNSIGNED) > @n, valor, VALUES(valor))", cn)
            cmd.Parameters.AddWithValue("@v", VersionEsquema.ToString(inv))
            cmd.Parameters.AddWithValue("@n", VersionEsquema)
            cmd.ExecuteNonQuery()
        End Using
        ' Identificador de este negocio: una copia de otro negocio no se restaura por error.
        Using cmd As New MySqlCommand("INSERT IGNORE INTO ajustes (clave, valor) VALUES ('tienda.id', UUID())", cn)
            cmd.ExecuteNonQuery()
        End Using
        ' Solo entonces: con un millón de ventas, revisar cuáles no tienen pagos tarda medio minuto
        ' y no debe hacerse en cada arranque de cada caja.
        If anterior < VersionEsquema Then CompletarPagos(cn)
    End Sub

    Private Sub QuitarLlaveForanea(cn As MySqlConnection, nombreBd As String, tabla As String, llave As String)
        Using cmd As New MySqlCommand(
            "SELECT COUNT(*) FROM information_schema.TABLE_CONSTRAINTS WHERE CONSTRAINT_SCHEMA = @b AND TABLE_NAME = @t " &
            "AND CONSTRAINT_NAME = @k AND CONSTRAINT_TYPE = 'FOREIGN KEY'", cn)
            cmd.Parameters.AddWithValue("@b", nombreBd)
            cmd.Parameters.AddWithValue("@t", tabla)
            cmd.Parameters.AddWithValue("@k", llave)
            If Convert.ToInt64(cmd.ExecuteScalar()) = 0 Then Return
        End Using
        Using cmd As New MySqlCommand("ALTER TABLE `" & tabla & "` DROP FOREIGN KEY `" & llave & "`", cn)
            cmd.ExecuteNonQuery()
        End Using
    End Sub

    Private Sub QuitarIndice(cn As MySqlConnection, nombreBd As String, tabla As String, indice As String)
        Using cmd As New MySqlCommand(
            "SELECT COUNT(*) FROM information_schema.STATISTICS WHERE TABLE_SCHEMA = @b AND TABLE_NAME = @t AND INDEX_NAME = @i", cn)
            cmd.Parameters.AddWithValue("@b", nombreBd)
            cmd.Parameters.AddWithValue("@t", tabla)
            cmd.Parameters.AddWithValue("@i", indice)
            If Convert.ToInt64(cmd.ExecuteScalar()) = 0 Then Return
        End Using
        Using cmd As New MySqlCommand("ALTER TABLE `" & tabla & "` DROP INDEX `" & indice & "`", cn)
            cmd.ExecuteNonQuery()
        End Using
    End Sub

    Private Sub AsegurarIndice(cn As MySqlConnection, nombreBd As String, tabla As String, indice As String, definicion As String)
        Using cmd As New MySqlCommand(
            "SELECT COUNT(*) FROM information_schema.STATISTICS WHERE TABLE_SCHEMA = @b AND TABLE_NAME = @t AND INDEX_NAME = @i", cn)
            cmd.Parameters.AddWithValue("@b", nombreBd)
            cmd.Parameters.AddWithValue("@t", tabla)
            cmd.Parameters.AddWithValue("@i", indice)
            If Convert.ToInt64(cmd.ExecuteScalar()) > 0 Then Return
        End Using
        Using cmd As New MySqlCommand("ALTER TABLE `" & tabla & "` ADD " & definicion, cn)
            cmd.ExecuteNonQuery()
        End Using
    End Sub

    Private Sub AsegurarColumna(cn As MySqlConnection, nombreBd As String, tabla As String, columna As String, definicion As String)
        Using cmd As New MySqlCommand(
            "SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = @b AND TABLE_NAME = @t AND COLUMN_NAME = @c", cn)
            cmd.Parameters.AddWithValue("@b", nombreBd)
            cmd.Parameters.AddWithValue("@t", tabla)
            cmd.Parameters.AddWithValue("@c", columna)
            If Convert.ToInt64(cmd.ExecuteScalar()) > 0 Then Return
        End Using
        ' Los nombres vienen de este archivo (no del usuario), por eso se pueden concatenar.
        Using cmd As New MySqlCommand("ALTER TABLE `" & tabla & "` ADD COLUMN `" & columna & "` " & definicion, cn)
            cmd.ExecuteNonQuery()
        End Using
    End Sub

    ''' <summary>Usuario de MySQL que crea el programa para no trabajar con root.</summary>
    Public Const UsuarioPropio As String = "pos_app"

    ''' <summary>Con False, UsarUsuarioPropio no crea usuarios en el servidor. Las pruebas lo apagan.</summary>
    Public Property PermitirUsuarioPropio As Boolean = True

    ''' <summary>
    ''' Si el programa se conecta como root a un MySQL de esta misma computadora, crea el usuario
    ''' "pos_app" con una clave aleatoria y permisos solo sobre la base del sistema (no puede borrar
    ''' la base, ver otras bases ni crear usuarios), y desde ahí se conecta con él.
    ''' Si "pos_app" ya existe (por ejemplo, lo creó otra caja) no se toca, para no romper esa caja.
    ''' Devuelve True si se cambió la conexión.
    ''' </summary>
    Public Function UsarUsuarioPropio() As Boolean
        If Not PermitirUsuarioPropio Then Return False
        If Not String.Equals(AppConfig.BdUsuario, "root", StringComparison.OrdinalIgnoreCase) Then Return False
        Dim servidor As String = AppConfig.BdServidor.Trim().ToLowerInvariant()
        If servidor <> "localhost" AndAlso servidor <> "127.0.0.1" AndAlso servidor <> "::1" Then Return False

        Dim nombreBd As String = AppConfig.BdNombre
        Dim hosts() As String = {"localhost", "127.0.0.1", "::1"}
        Dim clave As String = ClaveAleatoria(24)
        Using cn As New MySqlConnection(CadenaConexion(False))
            cn.Open()
            Using cmd As New MySqlCommand("SELECT COUNT(*) FROM mysql.user WHERE User = @u", cn)
                cmd.Parameters.AddWithValue("@u", UsuarioPropio)
                If Convert.ToInt64(cmd.ExecuteScalar()) > 0 Then Return False
            End Using
            ' nombreBd ya se validó en AsegurarEsquema (solo letras, números y guion bajo).
            ' Se usa el método de contraseña de fábrica del servidor (en MySQL 8, caching_sha2_password).
            For Each h As String In hosts
                Using cmd As New MySqlCommand("CREATE USER '" & UsuarioPropio & "'@'" & h & "' IDENTIFIED BY @p", cn)
                    cmd.Parameters.AddWithValue("@p", clave)
                    cmd.ExecuteNonQuery()
                End Using
                Using cmd As New MySqlCommand(
                    "GRANT SELECT, INSERT, UPDATE, DELETE, CREATE, ALTER, INDEX, REFERENCES ON `" & nombreBd.Replace("_", "\_") & "`.* TO '" &
                    UsuarioPropio & "'@'" & h & "'", cn)
                    cmd.ExecuteNonQuery()
                End Using
            Next
        End Using

        ' Se prueba la conexión nueva antes de guardarla; si falla, se deshace todo.
        Dim claveRoot As String = AppConfig.BdClave
        AppConfig.BdUsuario = UsuarioPropio
        AppConfig.BdClave = clave
        Try
            Using prueba As MySqlConnection = Abrir()
            End Using
            AppConfig.Guardar()
            Return True
        Catch
            AppConfig.BdUsuario = "root"
            AppConfig.BdClave = claveRoot
            Using cn As New MySqlConnection(CadenaConexion(False))
                cn.Open()
                For Each h As String In hosts
                    Using cmd As New MySqlCommand("DROP USER IF EXISTS '" & UsuarioPropio & "'@'" & h & "'", cn)
                        cmd.ExecuteNonQuery()
                    End Using
                Next
            End Using
            Throw
        End Try
    End Function

    Private Function ClaveAleatoria(largo As Integer) As String
        Const letras As String = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789"
        Dim datos(largo - 1) As Byte
        Using rng As System.Security.Cryptography.RandomNumberGenerator = System.Security.Cryptography.RandomNumberGenerator.Create()
            rng.GetBytes(datos)
        End Using
        Dim sb As New System.Text.StringBuilder()
        For Each b As Byte In datos
            sb.Append(letras(b Mod letras.Length))
        Next
        Return sb.ToString()
    End Function

End Module
