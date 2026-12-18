Imports System.Security.Cryptography
Imports MySqlConnector

''' <summary>Claves cifradas (PBKDF2) y datos del usuario que inició sesión.</summary>
Public Module Seguridad

    Private Const Iteraciones As Integer = 100000

    ''' <summary>Largo mínimo de una contraseña nueva.</summary>
    Public Const LargoMinimoClave As Integer = 8

    ' ---- Sesión actual ----
    Private _usuarioActual As String = ""
    Private _usuarioId As Integer

    ''' <summary>
    ''' Nombre del usuario de la sesión. Si se cambia a mano (sin IniciarSesion), la sesión deja de
    ''' estar atada al número del usuario y se busca por nombre.
    ''' </summary>
    Public Property UsuarioActual As String
        Get
            Return _usuarioActual
        End Get
        Set(value As String)
            _usuarioActual = If(value, "")
            _usuarioId = 0
        End Set
    End Property

    ''' <summary>
    ''' Número (id) del usuario de la sesión, o 0 si no se sabe. La sesión se revisa por número:
    ''' si un administrador le cambia el nombre a otro usuario, no se confunden.
    ''' </summary>
    Public ReadOnly Property UsuarioId As Integer
        Get
            Return _usuarioId
        End Get
    End Property

    Public TipoActual As String = ""

    ''' <summary>Empieza la sesión del usuario que acaba de entrar.</summary>
    Public Sub IniciarSesion(id As Integer, nombre As String, tipo As String)
        UsuarioActual = nombre
        _usuarioId = id
        TipoActual = If(tipo, "")
        _rolCargado = Nothing
    End Sub

    Public Sub CerrarSesion()
        UsuarioActual = ""
        TipoActual = ""
        _rolCargado = Nothing
        SyncLock _autorizaciones
            _autorizaciones.Clear()
        End SyncLock
    End Sub

    Public ReadOnly Property EsAdministrador As Boolean
        Get
            Return String.Equals(TipoActual, Roles.Administrador, StringComparison.OrdinalIgnoreCase)
        End Get
    End Property

    ' ---- Permisos ----

    Private _rolCargado As String
    Private _permisos As New HashSet(Of String)(StringComparer.Ordinal)

    ''' <summary>
    ''' True si el rol de la sesión tiene el permiso. Sirve para mostrar u ocultar botones; lo que
    ''' de verdad decide es Exigir, que se revisa en la base.
    ''' </summary>
    Public Function Puede(permiso As String) As Boolean
        If EsAdministrador Then Return True
        If Not String.Equals(_rolCargado, TipoActual, StringComparison.Ordinal) Then
            Dim nuevos As New HashSet(Of String)(StringComparer.Ordinal)
            Try
                For Each p As String In PermisosDeRol(TipoActual)
                    nuevos.Add(p)
                Next
            Catch ex As MySqlException
                BD.Registrar(ex)
            End Try
            _permisos = nuevos
            _rolCargado = TipoActual
        End If
        Return _permisos.Contains(permiso)
    End Function

    ''' <summary>Vuelve a leer los permisos del rol (después de cambiarlos).</summary>
    Public Sub OlvidarPermisos()
        _rolCargado = Nothing
    End Sub

    ''' <summary>Permisos guardados para un rol (el administrador los tiene todos).</summary>
    Public Function PermisosDeRol(rol As String) As List(Of String)
        If String.Equals(rol, Roles.Administrador, StringComparison.OrdinalIgnoreCase) Then
            Return Permiso.Todos.Select(Function(p) p.Key).ToList()
        End If
        Dim lista As New List(Of String)()
        For Each f As DataRow In BD.Consultar("SELECT permiso FROM roles_permisos WHERE rol = @r", "@r", If(rol, "")).Rows
            lista.Add(Convert.ToString(f("permiso")))
        Next
        Return lista
    End Function

    ''' <summary>Cambia los permisos de un rol. El administrador no se puede cambiar (los tiene todos).</summary>
    Public Sub GuardarPermisos(rol As String, permisos As IEnumerable(Of String))
        ExigirAdministrador("cambiar los permisos")
        If String.Equals(rol, Roles.Administrador, StringComparison.OrdinalIgnoreCase) Then
            Throw New InvalidOperationException("El administrador siempre puede hacer todo.")
        End If
        If Not Roles.Todos.Contains(rol) Then Throw New ArgumentException("Ese rol no existe.")
        Dim validos As New HashSet(Of String)(Permiso.Todos.Select(Function(p) p.Key))
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    BD.EjecutarEn(cn, tx, "DELETE FROM roles_permisos WHERE rol = @r", "@r", rol)
                    For Each p As String In permisos.Distinct()
                        If Not validos.Contains(p) Then Throw New ArgumentException("Permiso desconocido: " & p)
                        BD.EjecutarEn(cn, tx, "INSERT INTO roles_permisos (rol, permiso) VALUES (@r, @p)", "@r", rol, "@p", p)
                    Next
                    AnotarEn(cn, tx, "Permisos", Roles.Mostrar(rol) & ": " & String.Join(", ", permisos), "")
                    tx.Commit()
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
        OlvidarPermisos()
    End Sub

    ''' <summary>
    ''' Lee de la base el usuario de la sesión (por número si se sabe, si no por nombre).
    ''' Devuelve Nothing si ya no existe.
    ''' </summary>
    Private Function FilaSesionEn(cn As MySqlConnection, tx As MySqlTransaction) As DataRow
        If _usuarioActual = "" AndAlso _usuarioId = 0 Then Return Nothing
        Dim sql As String = "SELECT id, nombre, tipo, activo FROM usuarios WHERE " & If(_usuarioId > 0, "id = @k", "nombre = @k")
        Dim clave As Object = If(_usuarioId > 0, CObj(_usuarioId), CObj(_usuarioActual))
        Dim t As DataTable = If(cn Is Nothing, BD.Consultar(sql, "@k", clave), BD.ConsultarEn(cn, tx, sql, "@k", clave))
        If t.Rows.Count = 0 Then Return Nothing
        Dim f As DataRow = t.Rows(0)
        ' Si un administrador le cambió el nombre, la bitácora usa el nombre nuevo.
        If _usuarioId > 0 Then _usuarioActual = Convert.ToString(f("nombre"))
        Return f
    End Function

    Private Function TienePermisoEn(cn As MySqlConnection, tx As MySqlTransaction, rol As String, permiso As String) As Boolean
        If String.Equals(rol, Roles.Administrador, StringComparison.OrdinalIgnoreCase) Then Return True
        Const sql As String = "SELECT COUNT(*) FROM roles_permisos WHERE rol = @r AND permiso = @p"
        Dim n As Object
        If cn Is Nothing Then
            n = BD.Escalar(sql, "@r", rol, "@p", permiso)
        Else
            Using cmd As New MySqlCommand(sql, cn, tx)
                cmd.Parameters.AddWithValue("@r", rol)
                cmd.Parameters.AddWithValue("@p", permiso)
                n = cmd.ExecuteScalar()
            End Using
        End If
        Return Convert.ToInt64(n) > 0
    End Function

    ''' <summary>
    ''' Revisa en la base de datos (no en la pantalla) que el usuario de la sesión siga activo
    ''' y sea administrador. Si no, lanza un error y la acción no se hace.
    ''' Así nadie se salta un botón oculto, y un administrador que fue desactivado o cambiado
    ''' de rol pierde el permiso al momento.
    ''' </summary>
    Public Sub ExigirAdministrador(accion As String)
        Dim f As DataRow = FilaSesionEn(Nothing, Nothing)
        If f Is Nothing OrElse Not Convert.ToBoolean(f("activo")) OrElse
           Not String.Equals(Convert.ToString(f("tipo")), Roles.Administrador, StringComparison.OrdinalIgnoreCase) Then
            Throw New UnauthorizedAccessException("Solo un administrador puede " & accion & ".")
        End If
    End Sub

    ''' <summary>
    ''' Revisa en la base que el usuario de la sesión siga activo y que su rol tenga el permiso.
    ''' Si no, lanza un error y la acción no se hace.
    ''' </summary>
    Public Sub Exigir(permiso As String, accion As String)
        ExigirEn(Nothing, Nothing, permiso, accion)
    End Sub

    ''' <summary>Igual que Exigir, dentro de una transacción.</summary>
    Public Sub ExigirEn(cn As MySqlConnection, tx As MySqlTransaction, permiso As String, accion As String)
        Dim f As DataRow = FilaSesionEn(cn, tx)
        If f Is Nothing OrElse Not Convert.ToBoolean(f("activo")) Then
            Throw New UnauthorizedAccessException("Su usuario ya no está activo. Cierre sesión y pida ayuda a un administrador.")
        End If
        If Not TienePermisoEn(cn, tx, Convert.ToString(f("tipo")), permiso) Then
            Throw New UnauthorizedAccessException("Su usuario no tiene permiso para " & accion & ". Pídalo a un administrador.")
        End If
    End Sub

    ''' <summary>
    ''' Falla si el usuario de la sesión ya no existe o fue desactivado (se revisa en la base, dentro
    ''' de la transacción). Así un empleado desactivado no sigue vendiendo con la sesión abierta.
    ''' </summary>
    Friend Sub ExigirUsuarioActivoEn(cn As MySqlConnection, tx As MySqlTransaction)
        Dim f As DataRow = FilaSesionEn(cn, tx)
        If f Is Nothing OrElse Not Convert.ToBoolean(f("activo")) Then
            Throw New UnauthorizedAccessException("Su usuario ya no está activo. Cierre sesión y pida ayuda a un administrador.")
        End If
    End Sub

    ' ---- Autorizaciones de un administrador en la caja de un empleado ----

    Private ReadOnly _autorizaciones As New List(Of Autorizacion)()

    ''' <summary>Intentos fallidos seguidos antes de bloquear un usuario (igual que al iniciar sesión).</summary>
    Public Const IntentosMaximos As Integer = 5
    ''' <summary>Minutos que dura el bloqueo.</summary>
    Public Const MinutosBloqueo As Integer = 5

    ''' <summary>Minutos que dura una autorización sin usarse.</summary>
    Public Const MinutosAutorizacion As Integer = 10

    ''' <summary>
    ''' Un administrador autoriza una acción en esta caja escribiendo su usuario y su clave (sin
    ''' cerrar la sesión del empleado). La clave se revisa en la base y un usuario bloqueado por
    ''' intentos fallidos no puede autorizar. Devuelve la autorización, que vale para esa acción
    ''' durante unos minutos y se gasta al usarla.
    ''' </summary>
    Public Function Autorizar(usuario As String, clave As String, accion As String) As Autorizacion
        usuario = If(usuario, "").Trim()
        Dim t As DataTable = BD.Consultar(
            "SELECT nombre, clave_hash, pin_hash, tipo, activo, (bloqueado_hasta IS NOT NULL AND bloqueado_hasta > NOW()) AS bloqueado " &
            "FROM usuarios WHERE nombre = @n", "@n", usuario)
        ' Un usuario bloqueado por intentos fallidos no puede autorizar (ni seguir probando claves).
        If t.Rows.Count = 1 AndAlso Convert.ToInt64(t.Rows(0)("bloqueado")) = 1 Then
            Throw New UnauthorizedAccessException("Ese usuario está bloqueado por intentos fallidos. Espere unos minutos.")
        End If
        ' Vale la contraseña o el PIN de autorización (más rápido de escribir en la caja).
        Dim valido As Boolean = t.Rows.Count = 1 AndAlso
            (VerificarClave(If(clave, ""), Convert.ToString(t.Rows(0)("clave_hash"))) OrElse
             VerificarClave(If(clave, ""), Convert.ToString(t.Rows(0)("pin_hash"))))
        If Not valido Then
            If t.Rows.Count = 1 Then
                ' Cuenta como intento fallido, igual que al iniciar sesión: al quinto, el usuario
                ' queda bloqueado unos minutos (así no se puede adivinar la clave desde la caja).
                BD.Ejecutar("UPDATE usuarios SET " &
                            "bloqueado_hasta = IF(intentos_fallidos + 1 >= @max, NOW() + INTERVAL @min MINUTE, NULL), " &
                            "intentos_fallidos = IF(intentos_fallidos + 1 >= @max, 0, intentos_fallidos + 1) WHERE nombre = @n",
                            "@max", IntentosMaximos, "@min", MinutosBloqueo, "@n", usuario)
            End If
            Throw New UnauthorizedAccessException("Usuario o contraseña incorrectos.")
        End If
        BD.Ejecutar("UPDATE usuarios SET intentos_fallidos = 0 WHERE nombre = @n", "@n", usuario)
        Dim f As DataRow = t.Rows(0)
        Dim rol As String = Convert.ToString(f("tipo"))
        ' Autoriza un administrador, o quien tenga permiso de autorizar y de hacer esa acción
        ' (por ejemplo, un supervisor).
        If Not Convert.ToBoolean(f("activo")) OrElse
           Not (TienePermisoEn(Nothing, Nothing, rol, Permiso.Autorizar) AndAlso
                TienePermisoEn(Nothing, Nothing, rol, PermisoDeAccion(accion))) Then
            Throw New UnauthorizedAccessException("Ese usuario no puede autorizar " & accion & ". Debe hacerlo un supervisor o un administrador.")
        End If
        Dim a As New Autorizacion(Convert.ToString(f("nombre")), accion, DateTime.UtcNow.AddMinutes(MinutosAutorizacion))
        SyncLock _autorizaciones
            _autorizaciones.RemoveAll(Function(x) x.Vence < DateTime.UtcNow)
            _autorizaciones.Add(a)
        End SyncLock
        Return a
    End Function

    ''' <summary>
    ''' Nombre de quien autoriza la acción: el usuario de la sesión si es administrador (revisado
    ''' en la base); si no, el administrador de una autorización vigente para esa misma acción.
    ''' Si no hay ninguna de las dos, lanza un error y la acción no se hace.
    ''' </summary>
    Public Function QuienAutoriza(accion As String, autorizacion As Autorizacion) As String
        If autorizacion IsNot Nothing Then
            SyncLock _autorizaciones
                If _autorizaciones.Contains(autorizacion) AndAlso autorizacion.Vence >= DateTime.UtcNow AndAlso
                   String.Equals(autorizacion.Accion, accion, StringComparison.Ordinal) Then
                    Return autorizacion.Administrador
                End If
            End SyncLock
            Throw New UnauthorizedAccessException("La autorización para " & accion & " ya venció o se usó. Pídala de nuevo.")
        End If
        Try
            Exigir(PermisoDeAccion(accion), accion)
        Catch ex As UnauthorizedAccessException
            Throw New UnauthorizedAccessException("Para " & accion & " hace falta la autorización de un supervisor o un administrador.")
        End Try
        Return UsuarioActual
    End Function

    ''' <summary>Acciones que un cajero solo hace con la autorización de un supervisor o administrador.</summary>
    Public Const AccionDescuento As String = "dar descuentos"
    Public Const AccionSalidaEfectivo As String = "sacar efectivo de la caja"
    Public Const AccionQuitarLinea As String = "quitar productos ya marcados"
    Public Const AccionAnular As String = "anular ventas"
    Public Const AccionDevolver As String = "hacer devoluciones"

    ''' <summary>Permiso que hace falta para cada acción que se puede autorizar.</summary>
    Public Function PermisoDeAccion(accion As String) As String
        Select Case accion
            Case AccionDescuento : Return Permiso.Descontar
            Case AccionSalidaEfectivo : Return Permiso.SacarEfectivo
            Case AccionQuitarLinea, AccionAnular : Return Permiso.Anular
            Case AccionDevolver : Return Permiso.Devolver
            Case Else : Return Permiso.Autorizar
        End Select
    End Function

    ''' <summary>True si el usuario de la sesión puede hacer la acción sin pedir autorización.</summary>
    Public Function PuedeSinAutorizacion(accion As String) As Boolean
        Return Puede(PermisoDeAccion(accion))
    End Function

    ''' <summary>Largo mínimo y máximo del PIN de autorización.</summary>
    Public Const LargoMinimoPin As Integer = 4
    Public Const LargoMaximoPin As Integer = 8

    ''' <summary>
    ''' Pone (o quita, con un PIN vacío) el PIN con que un supervisor autoriza en la caja. Lo cambia
    ''' un administrador o el mismo usuario. Son solo números, de 4 a 8.
    ''' </summary>
    Public Sub CambiarPin(codigo As String, pin As String)
        pin = If(pin, "").Trim()
        If pin <> "" AndAlso (pin.Length < LargoMinimoPin OrElse pin.Length > LargoMaximoPin OrElse Not pin.All(AddressOf Char.IsDigit)) Then
            Throw New ArgumentException("El PIN debe tener de " & LargoMinimoPin & " a " & LargoMaximoPin & " números.")
        End If
        Dim f As DataRow = FilaSesionEn(Nothing, Nothing)
        Dim propio As Boolean = f IsNot Nothing AndAlso
            String.Equals(Convert.ToString(BD.Escalar("SELECT nombre FROM usuarios WHERE codigo = @c", "@c", codigo)),
                          Convert.ToString(f("nombre")), StringComparison.OrdinalIgnoreCase)
        If Not propio Then ExigirAdministrador("cambiar el PIN de otro usuario")
        BD.Ejecutar("UPDATE usuarios SET pin_hash = @h WHERE codigo = @c", "@h", If(pin = "", "", CrearHash(pin)), "@c", codigo)
        Anotar("PIN", If(pin = "", "Quitó", "Cambió") & " el PIN de " & codigo, "")
    End Sub

    ' ---- Bitácora ----

    ''' <summary>Anota en la bitácora lo que hizo el usuario de la sesión (y quién lo autorizó).</summary>
    Public Sub Anotar(accion As String, detalle As String, autorizadoPor As String)
        Try
            Using cn As MySqlConnection = BD.Abrir()
                AnotarEn(cn, Nothing, accion, detalle, autorizadoPor)
            End Using
        Catch ex As MySqlException
            ' La bitácora nunca impide trabajar: si no se pudo anotar, queda en el registro de errores.
            BD.Registrar(ex)
        End Try
    End Sub

    ''' <summary>Igual que Anotar, dentro de una transacción: queda escrito solo si lo demás se guarda.</summary>
    Public Sub AnotarEn(cn As MySqlConnection, tx As MySqlTransaction, accion As String, detalle As String, autorizadoPor As String)
        detalle = If(detalle, "")
        If detalle.Length > 500 Then detalle = detalle.Substring(0, 500)
        accion = If(accion, "")
        If accion.Length > 40 Then accion = accion.Substring(0, 40)
        autorizadoPor = If(autorizadoPor, "")
        Dim usuario As String = UsuarioActual
        Dim equipo As String = Environment.MachineName
        ' Cada anotación lleva la huella de la anterior (una cadena): si alguien borra o cambia una
        ' fila directo en la base, VerificarBitacora lo nota. La fila de bitacora_cadena se bloquea
        ' para que dos cajas no anoten a la vez con la misma huella anterior.
        Dim propia As MySqlTransaction = If(tx Is Nothing, cn.BeginTransaction(), Nothing)
        Dim t As MySqlTransaction = If(tx, propia)
        Try
            BD.EjecutarEn(cn, t, "INSERT IGNORE INTO bitacora_cadena (id, ultima) VALUES (1, '')")
            Dim anterior As String = Convert.ToString(BD.ConsultarEn(cn, t, "SELECT ultima FROM bitacora_cadena WHERE id = 1 FOR UPDATE").Rows(0)("ultima"))
            Dim fecha As DateTime = Convert.ToDateTime(BD.ConsultarEn(cn, t, "SELECT NOW() AS ahora").Rows(0)("ahora"))
            Dim huella As String = HuellaBitacora(anterior, fecha, usuario, accion, detalle, autorizadoPor, equipo)
            BD.EjecutarEn(cn, t,
                "INSERT INTO bitacora (fecha, usuario, accion, detalle, autorizado_por, equipo, anterior, huella) " &
                "VALUES (@f, @u, @a, @d, @p, @e, @ant, @h)",
                "@f", fecha, "@u", usuario, "@a", accion, "@d", detalle, "@p", autorizadoPor, "@e", equipo,
                "@ant", anterior, "@h", huella)
            BD.EjecutarEn(cn, t, "UPDATE bitacora_cadena SET ultima = @h WHERE id = 1", "@h", huella)
            If propia IsNot Nothing Then propia.Commit()
        Catch
            If propia IsNot Nothing Then propia.Rollback()
            Throw
        Finally
            If propia IsNot Nothing Then propia.Dispose()
        End Try
    End Sub

    ''' <summary>Huella (SHA-256) de una anotación, encadenada con la huella de la anterior.</summary>
    Friend Function HuellaBitacora(anterior As String, fecha As DateTime, usuario As String, accion As String,
                                   detalle As String, autorizadoPor As String, equipo As String) As String
        Dim texto As String = String.Join(ChrW(10), {anterior, fecha.ToString("yyyy-MM-dd HH:mm:ss", Globalization.CultureInfo.InvariantCulture),
                                                     usuario, accion, detalle, autorizadoPor, equipo})
        Using sha As SHA256 = SHA256.Create()
            Dim b() As Byte = sha.ComputeHash(Text.Encoding.UTF8.GetBytes(texto))
            Return BitConverter.ToString(b).Replace("-", "").ToLowerInvariant()
        End Using
    End Function

    ''' <summary>
    ''' Revisa que nadie haya cambiado ni borrado anotaciones de la bitácora. Devuelve Nothing si
    ''' está bien; si no, un texto que dice dónde se rompió la cadena.
    ''' </summary>
    Public Function VerificarBitacora() As String
        ExigirAdministrador("revisar la bitácora")
        Dim anterior As String = Nothing
        Using cn As MySqlConnection = BD.Abrir()
            Using cmd As New MySqlCommand(
                "SELECT id, fecha, usuario, accion, detalle, autorizado_por, equipo, anterior, huella FROM bitacora ORDER BY id", cn)
                Using r As MySqlDataReader = cmd.ExecuteReader()
                    While r.Read()
                        Dim id As Integer = r.GetInt32(0)
                        Dim huella As String = If(r.IsDBNull(8), "", r.GetString(8))
                        If huella = "" Then
                            ' Las anotaciones de antes de la versión 3 no tienen huella; después de la
                            ' primera con huella, todas deben tenerla.
                            If anterior IsNot Nothing Then Return "La anotación " & id & " no tiene huella (se agregó directo en la base)."
                            Continue While
                        End If
                        Dim ant As String = If(r.IsDBNull(7), "", r.GetString(7))
                        If anterior IsNot Nothing AndAlso ant <> anterior Then
                            Return "Falta una anotación antes de la " & id & " (alguien la borró)."
                        End If
                        Dim calculada As String = HuellaBitacora(ant, r.GetDateTime(1), r.GetString(2), r.GetString(3), r.GetString(4), r.GetString(5), r.GetString(6))
                        If calculada <> huella Then Return "La anotación " & id & " fue cambiada después de escrita."
                        anterior = huella
                    End While
                End Using
            End Using
            Dim tu As DataTable = BD.ConsultarEn(cn, Nothing, "SELECT ultima FROM bitacora_cadena WHERE id = 1")
            If anterior IsNot Nothing AndAlso tu.Rows.Count = 1 AndAlso Convert.ToString(tu.Rows(0)("ultima")) <> anterior Then
                Return "Faltan las últimas anotaciones de la bitácora (alguien las borró)."
            End If
        End Using
        Return Nothing
    End Function

    ''' <summary>Gasta la autorización (después de guardar lo que autorizó): no se puede volver a usar.</summary>
    Public Sub Gastar(autorizacion As Autorizacion)
        If autorizacion Is Nothing Then Return
        SyncLock _autorizaciones
            _autorizaciones.Remove(autorizacion)
        End SyncLock
    End Sub

    ''' <summary>Activa o desactiva un usuario. Nunca deja el sistema sin un administrador activo.</summary>
    Public Sub CambiarEstadoUsuario(codigo As String, activo As Boolean)
        ExigirAdministrador("administrar usuarios")
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    If Not activo Then ExigirOtroAdministrador(cn, tx, codigo)
                    ' Al activar también se quita un bloqueo por intentos fallidos.
                    BD.EjecutarEn(cn, tx, "UPDATE usuarios SET activo = @a, intentos_fallidos = 0, bloqueado_hasta = NULL WHERE codigo = @c",
                                  "@a", If(activo, 1, 0), "@c", codigo)
                    tx.Commit()
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Sub

    ''' <summary>Cambia nombre, clave y rol de un usuario. Nunca deja el sistema sin un administrador activo.</summary>
    Public Sub ActualizarUsuario(codigo As String, nombre As String, clave As String, tipo As String, cambiarClave As Boolean)
        ExigirAdministrador("administrar usuarios")
        If Not Roles.Todos.Contains(tipo) Then Throw New ArgumentException("Elija un rol de la lista.")
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    If Not String.Equals(tipo, Roles.Administrador, StringComparison.OrdinalIgnoreCase) Then ExigirOtroAdministrador(cn, tx, codigo)
                    If String.IsNullOrEmpty(clave) Then
                        ' Sin contraseña nueva: solo cambian el nombre y el rol.
                        BD.EjecutarEn(cn, tx, "UPDATE usuarios SET nombre = @n, tipo = @t WHERE codigo = @c",
                                      "@n", nombre, "@t", tipo, "@c", codigo)
                    Else
                        If clave.Length < LargoMinimoClave Then Throw New ArgumentException("La contraseña debe tener al menos " & LargoMinimoClave & " caracteres.")
                        BD.EjecutarEn(cn, tx, "UPDATE usuarios SET nombre = @n, clave_hash = @h, tipo = @t, cambiar_clave = @x WHERE codigo = @c",
                                      "@n", nombre, "@h", CrearHash(clave), "@t", tipo, "@x", If(cambiarClave, 1, 0), "@c", codigo)
                    End If
                    AnotarEn(cn, tx, "Usuario", "Cambió " & nombre & " (" & Roles.Mostrar(tipo) & If(String.IsNullOrEmpty(clave), "", ", contraseña nueva") & ")", "")
                    tx.Commit()
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Sub

    ''' <summary>
    ''' Falla si, sin el usuario indicado, no queda ningún administrador activo. Bloquea las filas
    ''' de los administradores: dos cambios a la vez no pueden dejar el sistema sin ninguno.
    ''' </summary>
    Private Sub ExigirOtroAdministrador(cn As MySqlConnection, tx As MySqlTransaction, codigo As String)
        Using cmd As New MySqlCommand("SELECT codigo FROM usuarios WHERE tipo = 'Administrador' AND activo = 1 FOR UPDATE", cn, tx)
            Dim otros As Integer = 0
            Using r As MySqlDataReader = cmd.ExecuteReader()
                While r.Read()
                    If Not String.Equals(r.GetString(0), codigo, StringComparison.OrdinalIgnoreCase) Then otros += 1
                End While
            End Using
            If otros = 0 Then
                Throw New InvalidOperationException("Debe quedar al menos un administrador activo. Nombre otro administrador antes de hacer este cambio.")
            End If
        End Using
    End Sub

    ''' <summary>
    ''' Para cuando se olvida la contraseña: restablece la de un administrador con la cuenta que administra
    ''' el servidor de datos (por ejemplo, root de MySQL). Quien tiene esa cuenta ya puede cambiar cualquier
    ''' dato de la base, así que no abre ninguna puerta nueva; además queda anotado en la bitácora.
    ''' La cuenta propia del programa (pos_app) no sirve: la tiene guardada cualquier caja.
    ''' </summary>
    Public Sub RestablecerClaveConServidor(usuarioServidor As String, claveServidor As String, administrador As String, nuevaClave As String)
        usuarioServidor = If(usuarioServidor, "").Trim()
        administrador = If(administrador, "").Trim()
        If usuarioServidor = "" OrElse String.Equals(usuarioServidor, BD.UsuarioPropio, StringComparison.OrdinalIgnoreCase) Then
            Throw New UnauthorizedAccessException("Use la cuenta que administra el servidor de datos (por ejemplo, root de MySQL), no la del programa.")
        End If
        If administrador = "" Then Throw New ArgumentException("Escriba el nombre del usuario administrador.")
        If If(nuevaClave, "").Length < LargoMinimoClave Then
            Throw New ArgumentException("La contraseña debe tener al menos " & LargoMinimoClave & " caracteres.")
        End If

        Dim b As New MySqlConnectionStringBuilder(BD.CadenaConexion()) With {.UserID = usuarioServidor, .Password = If(claveServidor, "")}
        Using cn As New MySqlConnection(b.ConnectionString)
            Try
                cn.Open()
            Catch ex As MySqlException When ex.Number = 1045 OrElse ex.Number = 1044
                Throw New UnauthorizedAccessException("El usuario o la contraseña del servidor de datos no son correctos.", ex)
            End Try
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Dim esAdministrador As Long = Convert.ToInt64(BD.ConsultarEn(cn, tx,
                    "SELECT COUNT(*) AS n FROM usuarios WHERE nombre = @n AND tipo = 'Administrador'", "@n", administrador).Rows(0)("n"))
                If esAdministrador = 0 Then
                    Throw New ArgumentException("No hay un usuario administrador con ese nombre. Solo se restablece la contraseña de un administrador; " &
                                                "las de los demás las cambia él en Usuarios.")
                End If
                Try
                    BD.EjecutarEn(cn, tx,
                        "UPDATE usuarios SET clave_hash = @h, activo = 1, intentos_fallidos = 0, bloqueado_hasta = NULL, cambiar_clave = 0 " &
                        "WHERE nombre = @n AND tipo = 'Administrador'", "@h", CrearHash(nuevaClave), "@n", administrador)
                Catch ex As MySqlException When ex.Number = 1142
                    Throw New UnauthorizedAccessException("Esa cuenta del servidor de datos no tiene permiso para cambiar usuarios.", ex)
                End Try
                AnotarEn(cn, tx, "Clave restablecida", "Administrador " & administrador & ", con la cuenta del servidor " & usuarioServidor &
                         " desde el equipo " & Environment.MachineName, "")
                tx.Commit()
            End Using
        End Using
    End Sub

    ''' <summary>Devuelve la clave cifrada en el formato pbkdf2$iteraciones$sal$hash.</summary>
    Public Function CrearHash(clave As String) As String
        Dim sal(15) As Byte
        Using rng As RandomNumberGenerator = RandomNumberGenerator.Create()
            rng.GetBytes(sal)
        End Using
        Using k As New Rfc2898DeriveBytes(clave, sal, Iteraciones, HashAlgorithmName.SHA256)
            Return "pbkdf2$" & Iteraciones.ToString() & "$" & Convert.ToBase64String(sal) & "$" & Convert.ToBase64String(k.GetBytes(32))
        End Using
    End Function

    Public Function VerificarClave(clave As String, guardado As String) As Boolean
        If String.IsNullOrEmpty(guardado) Then Return False
        Dim partes() As String = guardado.Split("$"c)
        If partes.Length <> 4 OrElse partes(0) <> "pbkdf2" Then Return False
        Dim n As Integer
        If Not Integer.TryParse(partes(1), n) OrElse n < 1 Then Return False
        Dim sal() As Byte, esperado() As Byte
        Try
            sal = Convert.FromBase64String(partes(2))
            esperado = Convert.FromBase64String(partes(3))
        Catch ex As FormatException
            Return False
        End Try
        ' PBKDF2 exige una sal de 8 bytes o más: una más corta es un hash dañado, no un error del sistema.
        If sal.Length < 8 OrElse esperado.Length = 0 Then Return False
        Using k As New Rfc2898DeriveBytes(clave, sal, n, HashAlgorithmName.SHA256)
            Dim calculado() As Byte = k.GetBytes(esperado.Length)
            Dim diferencia As Integer = 0
            For i As Integer = 0 To esperado.Length - 1
                diferencia = diferencia Or (calculado(i) Xor esperado(i))
            Next
            Return diferencia = 0
        End Using
    End Function

End Module

''' <summary>Permiso que un administrador dio en la caja de un empleado para una sola acción.</summary>
Public NotInheritable Class Autorizacion
    Public ReadOnly Property Administrador As String
    Public ReadOnly Property Accion As String
    Friend ReadOnly Property Vence As DateTime

    Friend Sub New(administrador As String, accion As String, vence As DateTime)
        Me.Administrador = administrador
        Me.Accion = accion
        Me.Vence = vence
    End Sub
End Class
