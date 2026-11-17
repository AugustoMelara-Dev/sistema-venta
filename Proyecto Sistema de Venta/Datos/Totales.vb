''' <summary>
''' Tipos de impuesto de un producto. Cada país les pone su tasa (en Honduras, ISV del
''' 15 % para el general y del 18 % para el especial, como bebidas alcohólicas y tabaco).
''' </summary>
Public Module Impuestos
    Public Const General As String = "general"
    Public Const Especial As String = "especial"
    Public Const Exento As String = "exento"

    ''' <summary>Devuelve un tipo válido; cualquier otro valor cuenta como general.</summary>
    Public Function Normalizar(tipo As String) As String
        Dim t As String = If(tipo, "").Trim().ToLowerInvariant()
        If t = Especial OrElse t = Exento Then Return t
        Return General
    End Function
End Module

''' <summary>
''' Cálculo de los totales de una venta. Está separado de la pantalla para que se pueda
''' probar solo (ver el proyecto Pruebas).
''' Orden: subtotal → descuento → impuesto sobre lo que queda → total.
''' Cada línea tiene su tipo de impuesto (general, especial o exento): el descuento se reparte
''' entre los tipos en proporción a su importe y el impuesto se calcula por tipo, como pide
''' una factura con desglose (importe exento, gravado 15 %, gravado 18 %, ISV 15 %, ISV 18 %).
''' </summary>
Public NotInheritable Class TotalesVenta

    Public ReadOnly Property Subtotal As Decimal
    Public ReadOnly Property Descuento As Decimal
    Public ReadOnly Property Impuesto As Decimal
    Public ReadOnly Property Total As Decimal

    ''' <summary>Importe gravado con la tasa general, ya con el descuento.</summary>
    Public ReadOnly Property BaseGeneral As Decimal
    ''' <summary>Importe gravado con la tasa especial, ya con el descuento.</summary>
    Public ReadOnly Property BaseEspecial As Decimal
    ''' <summary>Importe exento, ya con el descuento.</summary>
    Public ReadOnly Property BaseExenta As Decimal
    Public ReadOnly Property ImpuestoGeneral As Decimal
    Public ReadOnly Property ImpuestoEspecial As Decimal

    Private Sub New(subtotal As Decimal, descuento As Decimal,
                    baseGeneral As Decimal, baseEspecial As Decimal, baseExenta As Decimal,
                    impuestoGeneral As Decimal, impuestoEspecial As Decimal)
        Me.Subtotal = subtotal
        Me.Descuento = descuento
        Me.BaseGeneral = baseGeneral
        Me.BaseEspecial = baseEspecial
        Me.BaseExenta = baseExenta
        Me.ImpuestoGeneral = impuestoGeneral
        Me.ImpuestoEspecial = impuestoEspecial
        Me.Impuesto = impuestoGeneral + impuestoEspecial
        Me.Total = subtotal - descuento + Me.Impuesto
    End Sub

    ''' <summary>
    ''' Redondea dinero a 2 decimales con la regla comercial (0.005 sube a 0.01).
    ''' Math.Round sin indicar la regla usa el "redondeo bancario" (0.225 → 0.22), que no
    ''' es lo que espera un cliente ni lo que hace una calculadora.
    ''' </summary>
    Public Shared Function Redondear(valor As Decimal) As Decimal
        Return Math.Round(valor, 2, MidpointRounding.AwayFromZero)
    End Function

    ''' <summary>Todas las líneas con la misma tasa (sin distinguir tipos de impuesto).</summary>
    ''' <param name="descuentoPorc">Porcentaje de descuento (0 si no se aplica).</param>
    ''' <param name="impuestoPorc">Porcentaje de impuesto.</param>
    Public Shared Function Calcular(lineas As IEnumerable(Of LineaVenta), descuentoPorc As Decimal, impuestoPorc As Decimal) As TotalesVenta
        Return Calcular(lineas, descuentoPorc, impuestoPorc, impuestoPorc)
    End Function

    ''' <param name="tasaGeneral">Porcentaje para las líneas de impuesto general.</param>
    ''' <param name="tasaEspecial">Porcentaje para las líneas de impuesto especial.</param>
    Public Shared Function Calcular(lineas As IEnumerable(Of LineaVenta), descuentoPorc As Decimal,
                                    tasaGeneral As Decimal, tasaEspecial As Decimal) As TotalesVenta
        If descuentoPorc < 0D OrElse descuentoPorc > 100D Then
            Throw New ArgumentOutOfRangeException(NameOf(descuentoPorc), "El descuento debe estar entre 0 y 100 %.")
        End If
        If tasaGeneral < 0D OrElse tasaGeneral > 100D OrElse tasaEspecial < 0D OrElse tasaEspecial > 100D Then
            Throw New ArgumentOutOfRangeException(NameOf(tasaGeneral), "El impuesto debe estar entre 0 y 100 %.")
        End If

        Dim brutoGeneral, brutoEspecial, brutoExento As Decimal
        If lineas IsNot Nothing Then
            For Each l As LineaVenta In lineas
                Select Case Impuestos.Normalizar(l.Impuesto)
                    Case Impuestos.Especial : brutoEspecial += l.Importe
                    Case Impuestos.Exento : brutoExento += l.Importe
                    Case Else : brutoGeneral += l.Importe
                End Select
            Next
        End If
        Dim subtotal As Decimal = brutoGeneral + brutoEspecial + brutoExento
        Dim descuento As Decimal = Redondear(subtotal * descuentoPorc / 100D)

        ' El descuento se reparte en proporción; el último tipo con importe se queda con los
        ' centavos que sobren del redondeo, así la suma de las partes es exactamente el descuento.
        Dim brutos() As Decimal = {brutoGeneral, brutoEspecial, brutoExento}
        Dim partes(2) As Decimal
        Dim ultimo As Integer = -1
        For i As Integer = 0 To 2
            If brutos(i) > 0D Then ultimo = i
        Next
        Dim repartido As Decimal = 0D
        For i As Integer = 0 To 2
            If brutos(i) <= 0D Then Continue For
            If i = ultimo Then
                partes(i) = descuento - repartido
            Else
                partes(i) = Redondear(brutos(i) * descuentoPorc / 100D)
                repartido += partes(i)
            End If
        Next

        Dim baseGeneral As Decimal = brutoGeneral - partes(0)
        Dim baseEspecial As Decimal = brutoEspecial - partes(1)
        Dim baseExenta As Decimal = brutoExento - partes(2)
        Return New TotalesVenta(subtotal, descuento, baseGeneral, baseEspecial, baseExenta,
                                Redondear(baseGeneral * tasaGeneral / 100D), Redondear(baseEspecial * tasaEspecial / 100D))
    End Function

    ''' <summary>Cambio que se entrega al cliente (nunca negativo).</summary>
    Public Shared Function Cambio(recibido As Decimal, total As Decimal) As Decimal
        Return Math.Max(0D, recibido - total)
    End Function

End Class

''' <summary>Montos en letras, como los pide una factura ("CIENTO DIEZ LEMPIRAS CON 50/100").</summary>
Public Module Letras

    Private ReadOnly Unidades As String() = {"", "UN", "DOS", "TRES", "CUATRO", "CINCO", "SEIS", "SIETE", "OCHO", "NUEVE",
        "DIEZ", "ONCE", "DOCE", "TRECE", "CATORCE", "QUINCE", "DIECISÉIS", "DIECISIETE", "DIECIOCHO", "DIECINUEVE",
        "VEINTE", "VEINTIÚN", "VEINTIDÓS", "VEINTITRÉS", "VEINTICUATRO", "VEINTICINCO", "VEINTISÉIS", "VEINTISIETE", "VEINTIOCHO", "VEINTINUEVE"}
    Private ReadOnly Decenas As String() = {"", "", "", "TREINTA", "CUARENTA", "CINCUENTA", "SESENTA", "SETENTA", "OCHENTA", "NOVENTA"}
    Private ReadOnly Centenas As String() = {"", "CIENTO", "DOSCIENTOS", "TRESCIENTOS", "CUATROCIENTOS", "QUINIENTOS",
        "SEISCIENTOS", "SETECIENTOS", "OCHOCIENTOS", "NOVECIENTOS"}

    ''' <summary>Un número entero en letras (0 a 999 999 999 999).</summary>
    Public Function Numero(n As Long) As String
        If n < 0 Then Throw New ArgumentOutOfRangeException(NameOf(n))
        If n = 0 Then Return "CERO"
        Dim partes As New List(Of String)()
        Dim millones As Long = n \ 1000000L
        Dim resto As Long = n Mod 1000000L
        If millones > 0 Then
            partes.Add(If(millones = 1, "UN MILLÓN", Miles(millones) & " MILLONES"))
        End If
        If resto > 0 Then partes.Add(Miles(resto))
        Return String.Join(" ", partes)
    End Function

    ''' <summary>De 1 a 999 999.</summary>
    Private Function Miles(n As Long) As String
        Dim m As Integer = CInt(n \ 1000L)
        Dim r As Integer = CInt(n Mod 1000L)
        Dim partes As New List(Of String)()
        If m = 1 Then
            partes.Add("MIL")
        ElseIf m > 1 Then
            partes.Add(Cientos(m) & " MIL")
        End If
        If r > 0 Then partes.Add(Cientos(r))
        Return String.Join(" ", partes)
    End Function

    ''' <summary>De 1 a 999.</summary>
    Private Function Cientos(n As Integer) As String
        If n = 100 Then Return "CIEN"
        Dim c As Integer = n \ 100
        Dim r As Integer = n Mod 100
        Dim partes As New List(Of String)()
        If c > 0 Then partes.Add(Centenas(c))
        If r > 0 Then
            If r < 30 Then
                partes.Add(Unidades(r))
            Else
                Dim u As Integer = r Mod 10
                partes.Add(If(u = 0, Decenas(r \ 10), Decenas(r \ 10) & " Y " & Unidades(u)))
            End If
        End If
        Return String.Join(" ", partes)
    End Function

    ''' <summary>
    ''' Total en letras con la moneda: "UN LEMPIRA CON 00/100", "CIEN LEMPIRAS CON 50/100",
    ''' "UN MILLÓN DE LEMPIRAS CON 00/100".
    ''' </summary>
    Public Function Monto(valor As Decimal, Optional monedaSingular As String = "LEMPIRA", Optional monedaPlural As String = "LEMPIRAS") As String
        If valor < 0D Then Throw New ArgumentOutOfRangeException(NameOf(valor))
        valor = TotalesVenta.Redondear(valor)
        Dim entero As Long = CLng(Math.Truncate(valor))
        Dim centavos As Integer = CInt((valor - entero) * 100D)
        Dim moneda As String
        If entero = 1 Then
            moneda = monedaSingular
        ElseIf entero > 0 AndAlso entero Mod 1000000L = 0 Then
            moneda = "DE " & monedaPlural            ' "UN MILLÓN DE LEMPIRAS"
        Else
            moneda = monedaPlural
        End If
        Return Numero(entero) & " " & moneda & " CON " & centavos.ToString("00") & "/100"
    End Function

End Module
