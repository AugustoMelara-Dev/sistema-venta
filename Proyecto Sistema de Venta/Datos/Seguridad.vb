Imports System.Security.Cryptography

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
