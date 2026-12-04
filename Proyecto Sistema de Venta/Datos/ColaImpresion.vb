''' <summary>
''' Comprobantes que no se pudieron imprimir (impresora apagada, sin papel…). Quedan guardados en
''' la base por computadora y se reimprimen después con un clic: ningún cliente se queda sin su
''' factura aunque la impresora falle en plena venta.
''' </summary>
Public Module ColaImpresion

    Public Const TipoVenta As String = "venta"
    Public Const TipoDevolucion As String = "devolucion"

    ''' <summary>Anota un comprobante que falta imprimir en esta computadora.</summary>
    Public Sub Encolar(tipo As String, referencia As Integer, motivo As String)
        Try
            motivo = If(motivo, "")
            If motivo.Length > 255 Then motivo = motivo.Substring(0, 255)
            BD.Ejecutar("INSERT INTO cola_impresion (equipo, tipo, referencia, ultimo_error) VALUES (@e, @t, @r, @m)",
                        "@e", Environment.MachineName, "@t", tipo, "@r", referencia, "@m", motivo)
        Catch ex As Exception
            ' Si ni siquiera se pudo anotar, queda en el registro de errores; la venta ya está guardada.
            BD.Registrar(ex)
        End Try
    End Sub

    ''' <summary>Cuántos comprobantes faltan imprimir en esta computadora.</summary>
    Public Function CantidadPendiente() As Integer
        Return Convert.ToInt32(BD.Escalar("SELECT COUNT(*) FROM cola_impresion WHERE equipo = @e AND impreso IS NULL", "@e", Environment.MachineName))
    End Function

    Public Function Pendientes() As DataTable
        Return BD.Consultar(
            "SELECT id, tipo, referencia, creado, intentos, ultimo_error FROM cola_impresion " &
            "WHERE equipo = @e AND impreso IS NULL ORDER BY id", "@e", Environment.MachineName)
    End Function

    ''' <summary>Renglones del comprobante pendiente (Nothing si ya no existe).</summary>
    Public Function Componer(tipo As String, referencia As Integer) As List(Of RenglonTicket)
        Select Case tipo
            Case TipoVenta
                Dim t As DatosTicket = Ventas.Cargar(referencia)
                If t Is Nothing Then Return Nothing
                t.EsCopia = Ventas.RegistrarImpresion(referencia) > 1
                Return ImpresorTicket.Componer(t)
            Case TipoDevolucion
                Dim d As ResultadoDevolucion = Devoluciones.Cargar(referencia)
                If d Is Nothing Then Return Nothing
                Return Devoluciones.Componer(d)
            Case Else
                Return Nothing
        End Select
    End Function

    ''' <summary>
    ''' Intenta imprimir todo lo pendiente de esta computadora, en orden. Se detiene en el primer
    ''' error (si la impresora sigue mal, no tiene sentido seguir). Devuelve cuántos se imprimieron.
    ''' </summary>
    Public Function Reintentar(Optional imprimir As Action(Of List(Of RenglonTicket)) = Nothing) As Integer
        If imprimir Is Nothing Then imprimir = Sub(r) ImpresorTicket.Imprimir(r)
        Dim impresos As Integer = 0
        For Each f As DataRow In Pendientes().Rows
            Dim id As Integer = Convert.ToInt32(f("id"))
            Try
                Dim renglones As List(Of RenglonTicket) = Componer(Convert.ToString(f("tipo")), Convert.ToInt32(f("referencia")))
                If renglones IsNot Nothing Then imprimir(renglones)
                BD.Ejecutar("UPDATE cola_impresion SET impreso = NOW() WHERE id = @id", "@id", id)
                impresos += 1
            Catch ex As Exception
                Dim m As String = BD.MensajeError(ex)
                BD.Ejecutar("UPDATE cola_impresion SET intentos = intentos + 1, ultimo_error = @m WHERE id = @id",
                            "@m", If(m.Length > 255, m.Substring(0, 255), m), "@id", id)
                Exit For
            End Try
        Next
        Return impresos
    End Function

    ''' <summary>Quita de la cola un comprobante que ya no hace falta imprimir.</summary>
    Public Sub Descartar(id As Integer)
        BD.Ejecutar("UPDATE cola_impresion SET impreso = NOW(), ultimo_error = 'Descartado' WHERE id = @id AND equipo = @e",
                    "@id", id, "@e", Environment.MachineName)
        Seguridad.Anotar("Cola de impresión", "Descartó el comprobante pendiente " & id, "")
    End Sub

End Module
