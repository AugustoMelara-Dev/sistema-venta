''' <summary>
''' Reconoce cuando lo que se escribió en una caja de texto vino de un lector de código de barras
''' (muchas teclas muy seguidas) y no de una persona. Sirve para que un código escaneado por error
''' en "Efectivo recibido" no cobre la venta con un monto absurdo.
''' Las horas se pasan desde afuera (en milisegundos) para poder probarlo sin esperar.
''' </summary>
Public NotInheritable Class DetectorRafaga

    ''' <summary>Teclas seguidas que hacen falta para sospechar de un lector.</summary>
    Public Property MinimoTeclas As Integer = 6
    ''' <summary>Tiempo máximo entre dos teclas de un lector (una persona tarda más).</summary>
    Public Property MaximoEntreTeclasMs As Long = 35

    Private ReadOnly _tiempos As New List(Of Long)()

    ''' <summary>Anota una tecla escrita en el momento indicado.</summary>
    Public Sub Tecla(momentoMs As Long)
        If _tiempos.Count > 0 AndAlso momentoMs - _tiempos(_tiempos.Count - 1) > MaximoEntreTeclasMs Then _tiempos.Clear()
        _tiempos.Add(momentoMs)
    End Sub

    ''' <summary>True si las últimas teclas llegaron todas seguidas, como las manda un lector.</summary>
    Public ReadOnly Property PareceLector As Boolean
        Get
            Return _tiempos.Count >= MinimoTeclas
        End Get
    End Property

    ''' <summary>Empieza de nuevo (por ejemplo, después de cobrar o de borrar la caja).</summary>
    Public Sub Reiniciar()
        _tiempos.Clear()
    End Sub

    ''' <summary>
    ''' True si el efectivo recibido es tan grande que seguro es un error (un código escaneado o un
    ''' cero de más): más de 20 veces el total y más de 1000 de diferencia.
    ''' </summary>
    Public Shared Function MontoAbsurdo(recibido As Decimal, total As Decimal) As Boolean
        Return recibido > total * 20D AndAlso recibido - total > 1000D
    End Function

End Class
