''' <summary>Resultado de procesar un código leído (lo que se le contesta al celular).</summary>
Public Class ResultadoLectura
    Public Ok As Boolean
    Public Mensaje As String = ""

    Public Sub New(ok As Boolean, mensaje As String)
        Me.Ok = ok
        Me.Mensaje = mensaje
    End Sub
End Class

Public Delegate Function ManejadorCodigo(codigo As String) As ResultadoLectura

''' <summary>
''' Punto central por donde pasan los códigos que llegan desde el celular.
''' La pantalla que está abierta (Ventas o Productos) se registra aquí para recibirlos.
''' </summary>
Public NotInheritable Class LectorCodigos

    Private Shared _control As Control
    Private Shared _manejador As ManejadorCodigo
    Private Shared ReadOnly _candado As New Object()

    Private Sub New()
    End Sub

    ''' <summary>La pantalla indicada recibirá los códigos a partir de ahora.</summary>
    Public Shared Sub Registrar(control As Control, manejador As ManejadorCodigo)
        SyncLock _candado
            _control = control
            _manejador = manejador
        End SyncLock
    End Sub

    Public Shared Sub Quitar(control As Control)
        SyncLock _candado
            If _control Is control Then
                _control = Nothing
                _manejador = Nothing
            End If
        End SyncLock
    End Sub

    ''' <summary>Entrega el código a la pantalla activa. Se puede llamar desde cualquier hilo.</summary>
    Public Shared Function Procesar(codigo As String) As ResultadoLectura
        Dim control As Control
        Dim manejador As ManejadorCodigo
        SyncLock _candado
            control = _control
            manejador = _manejador
        End SyncLock

        If control Is Nothing OrElse manejador Is Nothing OrElse control.IsDisposed OrElse Not control.IsHandleCreated Then
            Return New ResultadoLectura(False, "Abra la pantalla de Ventas o de Productos en la computadora.")
        End If
        Try
            Return DirectCast(control.Invoke(manejador, codigo), ResultadoLectura)
        Catch ex As Exception
            Return New ResultadoLectura(False, BD.MensajeError(ex, "No se pudo agregar. Intente de nuevo."))
        End Try
    End Function

End Class
