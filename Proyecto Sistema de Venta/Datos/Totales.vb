''' <summary>
''' Cálculo de los totales de una venta. Está separado de la pantalla para que se pueda
''' probar solo (ver el proyecto Pruebas).
''' Orden: subtotal → descuento → impuesto sobre lo que queda → total.
''' </summary>
Public NotInheritable Class TotalesVenta

    Public ReadOnly Property Subtotal As Decimal
    Public ReadOnly Property Descuento As Decimal
    Public ReadOnly Property Impuesto As Decimal
    Public ReadOnly Property Total As Decimal

    Private Sub New(subtotal As Decimal, descuento As Decimal, impuesto As Decimal)
        Me.Subtotal = subtotal
        Me.Descuento = descuento
        Me.Impuesto = impuesto
        Me.Total = subtotal - descuento + impuesto
    End Sub

    ''' <summary>
    ''' Redondea dinero a 2 decimales con la regla comercial (0.005 sube a 0.01).
    ''' Math.Round sin indicar la regla usa el "redondeo bancario" (0.225 → 0.22), que no
    ''' es lo que espera un cliente ni lo que hace una calculadora.
    ''' </summary>
    Public Shared Function Redondear(valor As Decimal) As Decimal
        Return Math.Round(valor, 2, MidpointRounding.AwayFromZero)
    End Function

    ''' <param name="descuentoPorc">Porcentaje de descuento (0 si no se aplica).</param>
    ''' <param name="impuestoPorc">Porcentaje de impuesto.</param>
    Public Shared Function Calcular(lineas As IEnumerable(Of LineaVenta), descuentoPorc As Decimal, impuestoPorc As Decimal) As TotalesVenta
        If descuentoPorc < 0D OrElse descuentoPorc > 100D Then
            Throw New ArgumentOutOfRangeException(NameOf(descuentoPorc), "El descuento debe estar entre 0 y 100 %.")
        End If
        If impuestoPorc < 0D OrElse impuestoPorc > 100D Then
            Throw New ArgumentOutOfRangeException(NameOf(impuestoPorc), "El impuesto debe estar entre 0 y 100 %.")
        End If

        Dim subtotal As Decimal = 0D
        If lineas IsNot Nothing Then
            For Each l As LineaVenta In lineas
                subtotal += l.Importe
            Next
        End If
        Dim descuento As Decimal = Redondear(subtotal * descuentoPorc / 100D)
        Dim impuesto As Decimal = Redondear((subtotal - descuento) * impuestoPorc / 100D)
        Return New TotalesVenta(subtotal, descuento, impuesto)
    End Function

    ''' <summary>Cambio que se entrega al cliente (nunca negativo).</summary>
    Public Shared Function Cambio(recibido As Decimal, total As Decimal) As Decimal
        Return Math.Max(0D, recibido - total)
    End Function

End Class
