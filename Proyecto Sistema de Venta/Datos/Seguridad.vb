Imports System.Security.Cryptography
Imports MySql.Data.MySqlClient

''' <summary>Claves cifradas (PBKDF2) y datos del usuario que inició sesión.</summary>
Public Module Seguridad

    Private Const Iteraciones As Integer = 100000

    ''' <summary>Largo mínimo de una contraseña nueva.</summary>
    Public Const LargoMinimoClave As Integer = 8

    ' ---- Sesión actual ----
    Public UsuarioActual As String = ""
    Public TipoActual As String = ""

    Public ReadOnly Property EsAdministrador As Boolean
        Get
            Return String.Equals(TipoActual, "Administrador", StringComparison.OrdinalIgnoreCase)
        End Get
    End Property

    ''' <summary>
    ''' Revisa en la base de datos (no en la pantalla) que el usuario de la sesión siga activo
    ''' y sea administrador. Si no, lanza un error y la acción no se hace.
    ''' Así un empleado no puede saltarse un botón oculto, y un administrador que fue
    ''' desactivado o cambiado a empleado pierde el permiso al momento.
    ''' </summary>
    Public Sub ExigirAdministrador(accion As String)
        Dim t As DataTable = Nothing
        If UsuarioActual <> "" Then
            t = BD.Consultar("SELECT tipo, activo FROM usuarios WHERE nombre = @n", "@n", UsuarioActual)
        End If
        If t Is Nothing OrElse t.Rows.Count = 0 OrElse Not Convert.ToBoolean(t.Rows(0)("activo")) OrElse
           Not String.Equals(Convert.ToString(t.Rows(0)("tipo")), "Administrador", StringComparison.OrdinalIgnoreCase) Then
            Throw New UnauthorizedAccessException("Solo un administrador puede " & accion & ".")
        End If
    End Sub

    ''' <summary>
    ''' Falla si el usuario de la sesión ya no existe o fue desactivado (se revisa en la base, dentro
    ''' de la transacción). Así un empleado desactivado no sigue vendiendo con la sesión abierta.
    ''' </summary>
    Friend Sub ExigirUsuarioActivoEn(cn As MySqlConnection, tx As MySqlTransaction)
        Dim t As DataTable = BD.ConsultarEn(cn, tx, "SELECT activo FROM usuarios WHERE nombre = @n", "@n", UsuarioActual)
        If UsuarioActual = "" OrElse t.Rows.Count = 0 OrElse Not Convert.ToBoolean(t.Rows(0)("activo")) Then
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
            "SELECT nombre, clave_hash, tipo, activo, (bloqueado_hasta IS NOT NULL AND bloqueado_hasta > NOW()) AS bloqueado " &
            "FROM usuarios WHERE nombre = @n", "@n", usuario)
        ' Un usuario bloqueado por intentos fallidos no puede autorizar (ni seguir probando claves).
        If t.Rows.Count = 1 AndAlso Convert.ToInt64(t.Rows(0)("bloqueado")) = 1 Then
            Throw New UnauthorizedAccessException("Ese usuario está bloqueado por intentos fallidos. Espere unos minutos.")
        End If
        Dim valido As Boolean = t.Rows.Count = 1 AndAlso VerificarClave(If(clave, ""), Convert.ToString(t.Rows(0)("clave_hash")))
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
        If Not Convert.ToBoolean(f("activo")) OrElse
           Not String.Equals(Convert.ToString(f("tipo")), "Administrador", StringComparison.OrdinalIgnoreCase) Then
            Throw New UnauthorizedAccessException("Solo un administrador activo puede autorizar " & accion & ".")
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
            ExigirAdministrador(accion)
        Catch ex As UnauthorizedAccessException
            Throw New UnauthorizedAccessException("Para " & accion & " hace falta la autorización de un administrador.")
        End Try
        Return UsuarioActual
    End Function

    ''' <summary>Acciones que un empleado solo hace con la autorización de un administrador.</summary>
    Public Const AccionDescuento As String = "dar descuentos"
    Public Const AccionSalidaEfectivo As String = "sacar efectivo de la caja"
    Public Const AccionQuitarLinea As String = "quitar productos ya marcados"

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
        BD.EjecutarEn(cn, tx,
            "INSERT INTO bitacora (usuario, accion, detalle, autorizado_por, equipo) VALUES (@u, @a, @d, @p, @e)",
            "@u", UsuarioActual, "@a", accion, "@d", detalle, "@p", If(autorizadoPor, ""), "@e", Environment.MachineName)
    End Sub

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
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    If Not String.Equals(tipo, "Administrador", StringComparison.OrdinalIgnoreCase) Then ExigirOtroAdministrador(cn, tx, codigo)
                    BD.EjecutarEn(cn, tx, "UPDATE usuarios SET nombre = @n, clave_hash = @h, tipo = @t, cambiar_clave = @x WHERE codigo = @c",
                                  "@n", nombre, "@h", CrearHash(clave), "@t", tipo, "@x", If(cambiarClave, 1, 0), "@c", codigo)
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
        If sal.Length = 0 OrElse esperado.Length = 0 Then Return False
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
