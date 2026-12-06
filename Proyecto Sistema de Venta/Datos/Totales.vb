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
    ''' <param name="incluyeIsv">
    ''' True si los precios ya traen el ISV (el cliente paga lo que dice la etiqueta). Entonces el
    ''' total es la suma de las líneas menos el descuento, y la base y el ISV de cada tasa se sacan
    ''' de adentro hacia afuera (base = importe ÷ 1.15, ISV = importe − base). El subtotal y el
    ''' descuento se informan sin ISV, así Subtotal − Descuento + ISV = Total en los dos modos.
    ''' </param>
    Public Shared Function Calcular(lineas As IEnumerable(Of LineaVenta), descuentoPorc As Decimal,
                                    tasaGeneral As Decimal, tasaEspecial As Decimal, Optional incluyeIsv As Boolean = False) As TotalesVenta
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

        Dim partes() As Decimal = RepartirDescuento(New Decimal() {brutoGeneral, brutoEspecial, brutoExento}, descuento, descuentoPorc)

        If incluyeIsv Then
            ' Lo que paga el cliente por tasa, ya con el descuento; de ahí sale la base.
            Dim pagaGeneral As Decimal = brutoGeneral - partes(0)
            Dim pagaEspecial As Decimal = brutoEspecial - partes(1)
            Dim bG As Decimal = SinIsv(pagaGeneral, tasaGeneral)
            Dim bE As Decimal = SinIsv(pagaEspecial, tasaEspecial)
            Dim bX As Decimal = brutoExento - partes(2)
            Dim subtotalNeto As Decimal = SinIsv(brutoGeneral, tasaGeneral) + SinIsv(brutoEspecial, tasaEspecial) + brutoExento
            Return New TotalesVenta(subtotalNeto, subtotalNeto - bG - bE - bX, bG, bE, bX, pagaGeneral - bG, pagaEspecial - bE)
        End If
        Dim baseGeneral As Decimal = brutoGeneral - partes(0)
        Dim baseEspecial As Decimal = brutoEspecial - partes(1)
        Dim baseExenta As Decimal = brutoExento - partes(2)
        Return New TotalesVenta(subtotal, descuento, baseGeneral, baseEspecial, baseExenta,
                                Redondear(baseGeneral * tasaGeneral / 100D), Redondear(baseEspecial * tasaEspecial / 100D))
    End Function

    ''' <summary>Un monto con ISV incluido, sin el ISV (al centavo): 115 al 15 % es 100.</summary>
    Public Shared Function SinIsv(monto As Decimal, tasa As Decimal) As Decimal
        Return Redondear(monto * 100D / (100D + tasa))
    End Function

    ''' <summary>El precio sin ISV de un producto según su tipo de impuesto (el exento queda igual).</summary>
    Public Shared Function PrecioSinIsv(precio As Decimal, tipo As String, tasaGeneral As Decimal, tasaEspecial As Decimal) As Decimal
        Select Case Impuestos.Normalizar(tipo)
            Case Impuestos.Exento : Return precio
            Case Impuestos.Especial : Return SinIsv(precio, tasaEspecial)
            Case Else : Return SinIsv(precio, tasaGeneral)
        End Select
    End Function

    ''' <summary>
    ''' Reparte el descuento (ya redondeado) entre los tipos de impuesto en proporción a su
    ''' importe, en centavos: cada tipo recibe su parte truncada y los centavos que faltan van a
    ''' los de mayor resto. Así ninguna parte es negativa ni mayor que su importe, y la suma es
    ''' exactamente el descuento. (Antes el último tipo absorbía la diferencia y podía quedar con
    ''' un descuento negativo: 0.04 + 0.04 + 0.01 al 15 % dejaba la base exenta en 0.02.)
    ''' </summary>
    Friend Shared Function RepartirDescuento(brutos() As Decimal, descuento As Decimal, descuentoPorc As Decimal) As Decimal()
        Dim partes(brutos.Length - 1) As Decimal
        Dim restos(brutos.Length - 1) As Decimal
        Dim asignado As Decimal = 0D
        For i As Integer = 0 To brutos.Length - 1
            If brutos(i) <= 0D Then Continue For
            Dim ideal As Decimal = brutos(i) * descuentoPorc / 100D
            partes(i) = Math.Truncate(ideal * 100D) / 100D
            restos(i) = ideal - partes(i)
            asignado += partes(i)
        Next
        Dim faltan As Integer = CInt((descuento - asignado) * 100D)
        Dim orden As IEnumerable(Of Integer) = Enumerable.Range(0, brutos.Length).
            Where(Function(i) brutos(i) > 0D).
            OrderByDescending(Function(i) restos(i)).ThenBy(Function(i) i).ToList()
        Do While faltan > 0
            Dim avanzo As Boolean = False
            For Each i As Integer In orden
                If faltan = 0 Then Exit For
                If partes(i) + 0.01D <= brutos(i) Then
                    partes(i) += 0.01D
                    faltan -= 1
                    avanzo = True
                End If
            Next
            If Not avanzo Then Exit Do
        Loop
        Return partes
    End Function

    ''' <summary>Cambio que se entrega al cliente (nunca negativo).</summary>
    Public Shared Function Cambio(recibido As Decimal, total As Decimal) As Decimal
        Return Math.Max(0D, recibido - total)
    End Function

    ''' <summary>
    ''' Montos con que es probable que el cliente pague en efectivo, para cobrar con un clic:
    ''' el exacto y los siguientes redondos con billetes (50, 100, 500 y 1000), sin repetir.
    ''' Por ejemplo, para 137.50: 137.50, 140, 150 y 200.
    ''' </summary>
    Public Shared Function BilletesSugeridos(total As Decimal, Optional cuantos As Integer = 4) As List(Of Decimal)
        Dim l As New List(Of Decimal)()
        If total <= 0D Then Return l
        l.Add(total)
        For Each paso As Decimal In {20D, 50D, 100D, 200D, 500D, 1000D, 5000D}
            If l.Count >= cuantos Then Exit For
            Dim redondo As Decimal = Math.Ceiling(total / paso) * paso
            If redondo > l(l.Count - 1) Then l.Add(redondo)
        Next
        Return l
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
