Imports System.Drawing.Printing
Imports System.Text

''' <summary>Una línea de la venta (producto, cantidad y precio).</summary>
Public Class LineaVenta
    Public Codigo As String = ""
    Public Descripcion As String = ""
    ''' <summary>Cantidad vendida: entera, o con hasta 3 decimales si el producto se vende fraccionado (1.5 kg).</summary>
    Public Cantidad As Decimal
    Public Precio As Decimal
    ''' <summary>Tipo de impuesto del producto: general, especial o exento (ver Impuestos).</summary>
    Public Impuesto As String = Impuestos.General
    ''' <summary>
    ''' Precio de lista cuando a este renglón se le rebajó el precio (con autorización); 0 si se
    ''' vende al precio de lista. Precio es entonces el rebajado.
    ''' </summary>
    Public PrecioLista As Decimal
    ''' <summary>Números de serie o IMEI de las unidades (solo productos que llevan número de serie).</summary>
    Public Series As New List(Of String)()

    ''' <summary>Cantidad × precio, redondeado a centavos (con 1.255 kg no da un número exacto).</summary>
    Public ReadOnly Property Importe As Decimal
        Get
            Return TotalesVenta.Redondear(Cantidad * Precio)
        End Get
    End Property
End Class

''' <summary>
''' Cantidades de producto. Son enteras salvo en los productos que se venden fraccionados
''' (por peso o por medida), que admiten hasta 3 decimales.
''' </summary>
Public Module Cantidades
    Public Const Decimales As Integer = 3

    ''' <summary>Texto corto de una cantidad: 2 → "2", 1.5 → "1.5", 0.125 → "0.125".</summary>
    Public Function Texto(cantidad As Decimal) As String
        Return cantidad.ToString("#,##0.###", Globalization.CultureInfo.CurrentCulture)
    End Function

    ''' <summary>Cantidad con su unidad, si tiene: "1.5 kg", "3".</summary>
    Public Function ConUnidad(cantidad As Decimal, unidad As String) As String
        Dim u As String = If(unidad, "").Trim()
        Return Texto(cantidad) & If(u = "", "", " " & u)
    End Function

    ''' <summary>True si la cantidad no tiene más decimales de los permitidos.</summary>
    Public Function Valida(cantidad As Decimal) As Boolean
        Return cantidad = Math.Round(cantidad, Decimales)
    End Function

    Public Function EsEntera(cantidad As Decimal) As Boolean
        Return cantidad = Math.Truncate(cantidad)
    End Function

    ''' <summary>
    ''' Lee una cantidad escrita. El punto o la coma son siempre el separador decimal (una cantidad
    ''' no lleva separador de miles): "1.250" y "1,250" son 1.25. False si no es un número válido
    ''' o tiene más de 3 decimales.
    ''' </summary>
    Public Function Leer(texto As String, ByRef cantidad As Decimal) As Boolean
        cantidad = 0D
        Dim t As String = If(texto, "").Trim().Replace(","c, "."c)
        If t = "" OrElse t.Count(Function(ch) ch = "."c) > 1 Then Return False
        If Not Decimal.TryParse(t, Globalization.NumberStyles.AllowDecimalPoint Or Globalization.NumberStyles.AllowLeadingSign,
                                Globalization.CultureInfo.InvariantCulture, cantidad) Then Return False
        Return Valida(cantidad)
    End Function
End Module

''' <summary>
''' Una parte del pago de una venta. En una venta mixta hay varias (por ejemplo, una parte con
''' tarjeta y el resto en efectivo). En efectivo, Monto es lo que se recibió (puede pasar del
''' total: la diferencia es el cambio); al guardarse queda solo lo que se aplicó a la venta.
''' </summary>
Public Class PagoVenta
    Public Metodo As String = "Efectivo"
    Public Monto As Decimal
    ''' <summary>Voucher, últimos dígitos de la tarjeta o número de la transferencia (opcional).</summary>
    Public Referencia As String = ""

    Public Sub New()
    End Sub

    Public Sub New(metodo As String, monto As Decimal, Optional referencia As String = "")
        Me.Metodo = metodo
        Me.Monto = monto
        Me.Referencia = If(referencia, "")
    End Sub

    Public ReadOnly Property EsEfectivo As Boolean
        Get
            Return String.Equals(Metodo, "Efectivo", StringComparison.OrdinalIgnoreCase)
        End Get
    End Property
End Class

''' <summary>Todos los datos que lleva un ticket de venta.</summary>
Public Class DatosTicket
    Public Numero As Integer
    Public Fecha As DateTime = DateTime.Now
    Public Cajero As String = ""
    Public ClienteNombre As String = ""
    Public ClienteRuc As String = ""
    Public Lineas As New List(Of LineaVenta)()
    Public Subtotal As Decimal
    Public Descuento As Decimal
    Public Impuesto As Decimal
    ''' <summary>Tasa general aplicada (en Honduras, el ISV del 15 %).</summary>
    Public ImpuestoPorc As Decimal
    ''' <summary>Tasa especial aplicada (en Honduras, el ISV del 18 %).</summary>
    Public ImpuestoEspecialPorc As Decimal
    Public BaseGeneral As Decimal
    Public BaseEspecial As Decimal
    Public BaseExenta As Decimal
    Public ImpuestoGeneral As Decimal
    Public ImpuestoEspecial As Decimal
    Public Total As Decimal
    Public Recibido As Decimal
    Public Cambio As Decimal
    ''' <summary>Efectivo, Tarjeta, Transferencia o Mixto (si se pagó con varias formas).</summary>
    Public MetodoPago As String = "Efectivo"
    ''' <summary>
    ''' Partes del pago. Vacío = todo con MetodoPago (y en efectivo, lo recibido es Recibido). Al
    ''' guardar, el servidor la llena con lo que se aplicó a la venta.
    ''' </summary>
    Public Pagos As New List(Of PagoVenta)()
    ''' <summary>Completada o Anulada.</summary>
    Public Estado As String = "Completada"
    ''' <summary>
    ''' Identificador del cobro. La caja usa el mismo mientras no se guarde la venta, así un
    ''' reintento nunca la duplica. Vacío = sin control (por ejemplo, ventas viejas).
    ''' </summary>
    Public Uid As String = ""
    ''' <summary>True si la venta ya se había guardado con este mismo identificador.</summary>
    Public YaExistia As Boolean
    ''' <summary>Factura emitida con CAI, o Nothing si no se factura con el SAR.</summary>
    Public Fiscal As DocumentoFiscal
    ''' <summary>
    ''' Número de la orden de compra exenta, constancia o registro con que el cliente está exonerado
    ''' del ISV ("" = venta normal). Con esto, todas las líneas van como exentas.
    ''' </summary>
    Public ExentoDocumento As String = ""
    ''' <summary>DNI u otro documento del cliente (además del RTN).</summary>
    Public ClienteDocumento As String = ""
    ''' <summary>Porcentaje de descuento que se aplicó (0 = sin descuento).</summary>
    Public DescuentoPorc As Decimal
    ''' <summary>Administrador que autorizó el descuento (lo llena Ventas al guardar).</summary>
    Public DescuentoAutorizadoPor As String = ""
    ''' <summary>Autorización que dio un administrador para el descuento, si el cajero no lo es.</summary>
    Public AutorizacionDescuento As Autorizacion
    ''' <summary>Autorización para los renglones con precio rebajado (si el cajero no puede dar descuentos).</summary>
    Public AutorizacionPrecio As Autorizacion
    ''' <summary>Quién autorizó los precios rebajados (lo llena Ventas al guardar; "" si no hay).</summary>
    Public PrecioAutorizadoPor As String = ""
    ''' <summary>
    ''' País de facturación con que la caja calculó la venta ("" = sin facturación fiscal).
    ''' Si al guardar ya es otro (otra caja la prendió o la apagó), la venta se rechaza.
    ''' Nothing = no se revisa (ventas armadas por código, como en las pruebas).
    ''' </summary>
    Public ModoFiscal As String = Nothing
    ''' <summary>
    ''' True si los precios de la venta traen el ISV incluido. La caja lo manda como lo calculó; si
    ''' al guardar ya es otro modo, la venta se rechaza. Nothing = se usa el de la base (pruebas).
    ''' </summary>
    Public PreciosConIsv As Boolean? = Nothing
    ''' <summary>Veces que se imprimió el comprobante (desde la segunda sale como COPIA).</summary>
    Public Impresiones As Integer
    ''' <summary>True para imprimir como copia (reimpresión): el ticket lo dice arriba.</summary>
    Public EsCopia As Boolean
    ''' <summary>True para la vista previa de un carrito que todavía no se cobró.</summary>
    Public EsVistaPrevia As Boolean
    ''' <summary>Apartado que se entrega con esta venta (0 = venta normal). Ver Apartados.Entregar.</summary>
    Public ApartadoId As Integer
    ''' <summary>Cuenta de una mesa que se cobra con esta venta (0 = venta normal). Ver Comandas.</summary>
    Public ComandaId As Integer
    ''' <summary>Nombre de la mesa (para el ticket).</summary>
    Public Mesa As String = ""

    ''' <summary>Copia los montos calculados (incluido el desglose por tipo de impuesto).</summary>
    Public Sub PonerTotales(tot As TotalesVenta, tasaGeneral As Decimal, tasaEspecial As Decimal)
        Subtotal = tot.Subtotal
        Descuento = tot.Descuento
        Impuesto = tot.Impuesto
        Total = tot.Total
        ImpuestoPorc = tasaGeneral
        ImpuestoEspecialPorc = tasaEspecial
        BaseGeneral = tot.BaseGeneral
        BaseEspecial = tot.BaseEspecial
        BaseExenta = tot.BaseExenta
        ImpuestoGeneral = tot.ImpuestoGeneral
        ImpuestoEspecial = tot.ImpuestoEspecial
    End Sub
End Class

''' <summary>Un renglón ya formateado del ticket (texto de ancho fijo o un código de barras).</summary>
Public Class RenglonTicket
    Public Texto As String = ""
    Public Negrita As Boolean
    ''' <summary>Letra de doble ancho y doble alto (caben la mitad de caracteres).</summary>
    Public Doble As Boolean
    ''' <summary>Si tiene valor, el renglón es un código de barras CODE128.</summary>
    Public CodigoBarras As String = Nothing
    ''' <summary>El renglón es el logo del negocio (Logo.vb); el texto no se usa.</summary>
    Public EsLogo As Boolean

    Public Sub New(texto As String, Optional negrita As Boolean = False, Optional doble As Boolean = False)
        Me.Texto = texto
        Me.Negrita = negrita
        Me.Doble = doble
    End Sub
End Class

''' <summary>
''' Arma e imprime tickets. Soporta dos formas de imprimir:
'''  - ESC/POS: comandos directos a la impresora térmica (lo más rápido y confiable).
'''  - WINDOWS: dibuja el ticket con el controlador de Windows (sirve con cualquier impresora o PDF).
''' </summary>
Public NotInheritable Class ImpresorTicket

    Private Sub New()
    End Sub

    ' ------------------------------------------------------------------
    ' Ayudas de texto de ancho fijo
    ' ------------------------------------------------------------------

    Public Shared Function Dinero(valor As Decimal) As String
        Return (AppConfig.Moneda & " " & valor.ToString("N2")).Trim()
    End Function

    Friend Shared Function Centrar(texto As String, columnas As Integer) As String
        If texto.Length >= columnas Then Return texto.Substring(0, columnas)
        Return New String(" "c, (columnas - texto.Length) \ 2) & texto
    End Function

    Friend Shared Function DosColumnas(izquierda As String, derecha As String, columnas As Integer) As String
        Dim espacio As Integer = columnas - derecha.Length - 1
        If espacio < 1 Then Return derecha
        If izquierda.Length > espacio Then izquierda = izquierda.Substring(0, espacio)
        Return izquierda.PadRight(columnas - derecha.Length) & derecha
    End Function

    Private Shared Function Envolver(texto As String, columnas As Integer) As List(Of String)
        Dim lineas As New List(Of String)()
        If String.IsNullOrWhiteSpace(texto) Then Return lineas
        Dim actual As String = ""
        For Each palabra As String In texto.Split(New Char() {" "c}, StringSplitOptions.RemoveEmptyEntries)
            Dim p As String = palabra
            While p.Length > columnas
                If actual <> "" Then
                    lineas.Add(actual)
                    actual = ""
                End If
                lineas.Add(p.Substring(0, columnas))
                p = p.Substring(columnas)
            End While
            If actual = "" Then
                actual = p
            ElseIf actual.Length + 1 + p.Length <= columnas Then
                actual &= " " & p
            Else
                lineas.Add(actual)
                actual = p
            End If
        Next
        If actual <> "" Then lineas.Add(actual)
        Return lineas
    End Function

    Private Shared Sub AgregarCentrado(r As List(Of RenglonTicket), texto As String, columnas As Integer, Optional negrita As Boolean = False, Optional doble As Boolean = False)
        Dim ancho As Integer = If(doble, columnas \ 2, columnas)
        For Each linea As String In Envolver(texto, ancho)
            r.Add(New RenglonTicket(Centrar(linea, ancho), negrita, doble))
        Next
    End Sub

    ' ------------------------------------------------------------------
    ' Composición
    ' ------------------------------------------------------------------

    Friend Shared Sub AgregarEncabezado(r As List(Of RenglonTicket), c As Integer)
        If Logo.Existe Then r.Add(New RenglonTicket("") With {.EsLogo = True})
        AgregarCentrado(r, AppConfig.NegocioNombre, c, True, True)
        AgregarCentrado(r, AppConfig.NegocioDireccion, c)
        If AppConfig.NegocioTelefono <> "" Then AgregarCentrado(r, "Tel: " & AppConfig.NegocioTelefono, c)
        If AppConfig.NegocioRuc <> "" Then AgregarCentrado(r, "RTN: " & AppConfig.NegocioRuc, c)
    End Sub

    Private Shared Sub AgregarEnvuelto(r As List(Of RenglonTicket), texto As String, c As Integer)
        For Each linea As String In Envolver(texto, c)
            r.Add(New RenglonTicket(linea))
        Next
    End Sub

    ''' <summary>
    ''' El CAI (37 caracteres) no cabe en papel de 58 mm: se parte después de un guion,
    ''' nunca a media letra, para que se pueda copiar sin errores.
    ''' </summary>
    Private Shared Sub AgregarCai(r As List(Of RenglonTicket), cai As String, c As Integer)
        If ("CAI: " & cai).Length <= c Then
            r.Add(New RenglonTicket("CAI: " & cai))
            Return
        End If
        r.Add(New RenglonTicket("CAI:"))
        Dim resto As String = cai
        Do While resto.Length > c
            Dim corte As Integer = resto.LastIndexOf("-"c, c - 1)
            If corte < 0 Then corte = c - 1
            r.Add(New RenglonTicket(resto.Substring(0, corte + 1)))
            resto = resto.Substring(corte + 1)
        Loop
        If resto <> "" Then r.Add(New RenglonTicket(resto))
    End Sub

    ''' <summary>Convierte los datos de una venta en los renglones del ticket.</summary>
    Public Shared Function Componer(t As DatosTicket) As List(Of RenglonTicket)
        Dim c As Integer = AppConfig.Columnas
        Dim raya As String = New String("-"c, c)
        Dim r As New List(Of RenglonTicket)()
        Dim f As DocumentoFiscal = t.Fiscal
        Dim fecha As String = t.Fecha.ToString("dd/MM/yyyy HH:mm")

        If f Is Nothing Then
            AgregarEncabezado(r, c)
        Else
            ' La factura muestra los datos del emisor tal como se guardaron al emitirla (el logo es el actual).
            If Logo.Existe Then r.Add(New RenglonTicket("") With {.EsLogo = True})
            AgregarCentrado(r, f.EmisorNombre, c, True, True)
            AgregarCentrado(r, AppConfig.NegocioDireccion, c)
            If AppConfig.NegocioTelefono <> "" Then AgregarCentrado(r, "Tel: " & AppConfig.NegocioTelefono, c)
            AgregarCentrado(r, "RTN: " & f.EmisorRtn, c)
        End If
        r.Add(New RenglonTicket(raya))
        If String.Equals(t.Estado, "Anulada", StringComparison.OrdinalIgnoreCase) Then
            AgregarCentrado(r, If(f Is Nothing, "*** VENTA ANULADA ***", "*** FACTURA ANULADA ***"), c, True)
        End If
        ' Una vista previa no se puede entregar como comprobante, y una reimpresión no se confunde
        ' con el original (por ejemplo, para cobrar o devolver dos veces).
        If t.EsVistaPrevia Then
            AgregarCentrado(r, "*** VISTA PREVIA ***", c, True)
            AgregarCentrado(r, "NO ES UN COMPROBANTE", c, True)
        ElseIf t.EsCopia Then
            AgregarCentrado(r, "*** COPIA ***", c, True)
        End If

        If f IsNot Nothing Then
            AgregarCentrado(r, "FACTURA", c, True)
            AgregarEnvuelto(r, "N° " & f.Numero, c)
            AgregarCai(r, f.Cai, c)
            r.Add(New RenglonTicket("Fecha: " & fecha))
        Else
            ' Sin CAI no es una factura: es un comprobante interno con su propio número.
            Dim factura As String = "Ticket N°: " & t.Numero.ToString("000000")
            If factura.Length + 1 + fecha.Length <= c Then
                r.Add(New RenglonTicket(DosColumnas(factura, fecha, c)))
            Else
                ' En papel de 58 mm no caben juntos: el número nunca se corta.
                r.Add(New RenglonTicket(factura))
                r.Add(New RenglonTicket("Fecha: " & fecha))
            End If
        End If
        If t.Cajero <> "" Then AgregarEnvuelto(r, "Cajero: " & t.Cajero, c)
        If t.Mesa <> "" Then AgregarEnvuelto(r, "Mesa: " & t.Mesa, c)
        If f IsNot Nothing Then
            AgregarEnvuelto(r, "Cliente: " & f.ClienteNombre, c)
            If f.ClienteRtn <> "" Then AgregarEnvuelto(r, "RTN cliente: " & f.ClienteRtn, c)
        Else
            If t.ClienteNombre <> "" Then AgregarEnvuelto(r, "Cliente: " & t.ClienteNombre, c)
            If t.ClienteRuc <> "" Then AgregarEnvuelto(r, "RTN: " & t.ClienteRuc, c)
        End If
        r.Add(New RenglonTicket(raya))

        Dim articulos As Decimal = 0D
        For Each l As LineaVenta In t.Lineas
            AgregarEnvuelto(r, l.Descripcion, c)
            Dim marca As String = ""
            Select Case Impuestos.Normalizar(l.Impuesto)
                Case Impuestos.Exento : marca = " E"
                Case Impuestos.Especial : marca = " *"
            End Select
            r.Add(New RenglonTicket(DosColumnas("  " & Cantidades.Texto(l.Cantidad) & " x " & l.Precio.ToString("N2") & marca, l.Importe.ToString("N2"), c)))
            If l.PrecioLista > l.Precio Then AgregarEnvuelto(r, "  Rebajado, antes " & l.PrecioLista.ToString("N2"), c)
            If l.Series IsNot Nothing AndAlso l.Series.Count > 0 Then AgregarEnvuelto(r, "  Serie: " & String.Join(", ", l.Series), c)
            articulos += l.Cantidad
        Next
        r.Add(New RenglonTicket(raya))

        If t.PreciosConIsv.GetValueOrDefault() Then r.Add(New RenglonTicket("Precios con ISV incluido"))
        r.Add(New RenglonTicket(DosColumnas("Subtotal:", Dinero(t.Subtotal), c)))
        If t.Descuento > 0 Then r.Add(New RenglonTicket(DosColumnas("Descuento:", "-" & Dinero(t.Descuento), c)))
        Dim tasaG As String = t.ImpuestoPorc.ToString("0.##") & "%"
        Dim tasaE As String = t.ImpuestoEspecialPorc.ToString("0.##") & "%"
        If f IsNot Nothing Then
            ' Desglose que pide la factura, aunque algún importe sea cero.
            ' A un cliente exonerado (orden de compra exenta, constancia) todo va como importe exonerado.
            Dim exonerado As Boolean = Not String.IsNullOrWhiteSpace(t.ExentoDocumento)
            r.Add(New RenglonTicket(DosColumnas("Importe exento:", Dinero(If(exonerado, 0D, t.BaseExenta)), c)))
            r.Add(New RenglonTicket(DosColumnas("Importe exonerado:", Dinero(If(exonerado, t.BaseExenta, 0D)), c)))
            r.Add(New RenglonTicket(DosColumnas("Gravado " & tasaG & ":", Dinero(t.BaseGeneral), c)))
            r.Add(New RenglonTicket(DosColumnas("Gravado " & tasaE & ":", Dinero(t.BaseEspecial), c)))
            r.Add(New RenglonTicket(DosColumnas("ISV " & tasaG & ":", Dinero(t.ImpuestoGeneral), c)))
            r.Add(New RenglonTicket(DosColumnas("ISV " & tasaE & ":", Dinero(t.ImpuestoEspecial), c)))
        ElseIf t.BaseEspecial > 0D OrElse t.BaseExenta > 0D Then
            If t.BaseExenta > 0D Then r.Add(New RenglonTicket(DosColumnas(If(String.IsNullOrWhiteSpace(t.ExentoDocumento), "Exento:", "Exonerado:"), Dinero(t.BaseExenta), c)))
            If t.ImpuestoGeneral > 0D Then r.Add(New RenglonTicket(DosColumnas("Impuesto (" & tasaG & "):", Dinero(t.ImpuestoGeneral), c)))
            If t.ImpuestoEspecial > 0D Then r.Add(New RenglonTicket(DosColumnas("Impuesto (" & tasaE & "):", Dinero(t.ImpuestoEspecial), c)))
        ElseIf t.Impuesto > 0 Then
            r.Add(New RenglonTicket(DosColumnas("Impuesto (" & tasaG & "):", Dinero(t.Impuesto), c)))
        End If

        Dim total As String = Dinero(t.Total)
        If ("TOTAL " & total).Length <= c \ 2 Then
            r.Add(New RenglonTicket(DosColumnas("TOTAL", total, c \ 2), True, True))
        Else
            r.Add(New RenglonTicket(DosColumnas("TOTAL", total, c), True, False))
        End If
        If f IsNot Nothing Then AgregarEnvuelto(r, "Son: " & Letras.Monto(t.Total), c)
        If t.Pagos.Count > 1 Then
            ' Pago mixto: cada parte con su forma de pago (y su referencia, si la tiene).
            r.Add(New RenglonTicket("Formas de pago:"))
            For Each p As PagoVenta In t.Pagos
                Dim monto As Decimal = If(p.EsEfectivo, p.Monto + t.Cambio, p.Monto)
                r.Add(New RenglonTicket(DosColumnas("  " & p.Metodo & If(p.Referencia <> "", " " & p.Referencia, ""), Dinero(monto), c)))
            Next
            If t.Pagos.Any(Function(p) p.EsEfectivo) Then r.Add(New RenglonTicket(DosColumnas("Cambio:", Dinero(t.Cambio), c)))
        Else
            Dim referencia As String = If(t.Pagos.Count = 1, t.Pagos(0).Referencia, "")
            r.Add(New RenglonTicket(DosColumnas("Forma de pago:", t.MetodoPago & If(referencia <> "", " " & referencia, ""), c)))
            If String.Equals(t.MetodoPago, "Efectivo", StringComparison.OrdinalIgnoreCase) Then
                r.Add(New RenglonTicket(DosColumnas("Recibido:", Dinero(t.Recibido), c)))
                r.Add(New RenglonTicket(DosColumnas("Cambio:", Dinero(t.Cambio), c)))
            End If
        End If
        r.Add(New RenglonTicket(raya))
        AgregarCentrado(r, "Artículos: " & Cantidades.Texto(articulos), c)
        If t.Lineas.Any(Function(l) Impuestos.Normalizar(l.Impuesto) <> Impuestos.General) Then
            AgregarCentrado(r, "E = exento   * = impuesto " & tasaE, c)
        End If

        If f IsNot Nothing Then
            r.Add(New RenglonTicket(raya))
            r.Add(New RenglonTicket("Rango autorizado:"))
            AgregarEnvuelto(r, "Del " & f.RangoDesde, c)
            AgregarEnvuelto(r, "al  " & f.RangoHasta, c)
            AgregarEnvuelto(r, "Fecha límite de emisión: " & f.FechaLimite.ToString("dd/MM/yyyy"), c)
            AgregarEnvuelto(r, "N° orden de compra exenta: " & If(t.ExentoDocumento, "").Trim(), c)
            AgregarEnvuelto(r, "N° constancia de registro de exonerado:", c)
            AgregarEnvuelto(r, "N° registro SAG:", c)
        ElseIf Not String.IsNullOrWhiteSpace(t.ExentoDocumento) Then
            AgregarEnvuelto(r, "Cliente exonerado. Documento: " & t.ExentoDocumento.Trim(), c)
            AgregarCentrado(r, "Original: cliente  Copia: emisor", c)
            AgregarCentrado(r, "La factura es beneficio de todos. ¡Exíjala!", c)
        End If
        r.Add(New RenglonTicket(""))
        AgregarCentrado(r, AppConfig.TicketMensaje, c, True)
        Return r
    End Function

    ''' <summary>Ticket corto para comprobar que la impresora quedó bien configurada.</summary>
    Public Shared Function ComponerPrueba() As List(Of RenglonTicket)
        Dim c As Integer = AppConfig.Columnas
        Dim r As New List(Of RenglonTicket)()
        AgregarEncabezado(r, c)
        r.Add(New RenglonTicket(New String("-"c, c)))
        AgregarCentrado(r, "PRUEBA DE IMPRESIÓN", c, True)
        r.Add(New RenglonTicket("Papel: " & AppConfig.PapelMm.ToString() & " mm (" & c.ToString() & " columnas)"))
        r.Add(New RenglonTicket("Acentos: á é í ó ú ñ Ñ ¿ ¡"))
        r.Add(New RenglonTicket("1234567890" & New String("."c, c - 20) & "1234567890"))
        r.Add(New RenglonTicket(DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss")))
        Dim barras As New RenglonTicket("")
        barras.CodigoBarras = "PRUEBA-123"
        r.Add(barras)
        Return r
    End Function

    ''' <summary>Etiqueta con descripción, precio y código de barras para pegar en el producto.</summary>
    Public Shared Function ComponerEtiqueta(descripcion As String, precio As Decimal, codigo As String) As List(Of RenglonTicket)
        Dim c As Integer = AppConfig.Columnas
        Dim r As New List(Of RenglonTicket)()
        AgregarCentrado(r, descripcion, c, True)
        AgregarCentrado(r, Dinero(precio), c, True, True)
        Dim barras As New RenglonTicket("")
        barras.CodigoBarras = codigo
        r.Add(barras)
        Return r
    End Function

    ' ------------------------------------------------------------------
    ' ESC/POS (impresora térmica)
    ' ------------------------------------------------------------------

    Private Shared Sub Escribir(destino As List(Of Byte), ParamArray bytes() As Byte)
        destino.AddRange(bytes)
    End Sub

    ''' <summary>Solo se pueden mandar a CODE128 caracteres ASCII imprimibles.</summary>
    Private Shared Function LimpiarCodigo(codigo As String) As String
        Dim sb As New StringBuilder()
        For Each ch As Char In codigo
            If AscW(ch) >= 32 AndAlso AscW(ch) <= 126 Then sb.Append(ch)
        Next
        Return sb.ToString()
    End Function

    ''' <summary>Genera los comandos ESC/POS del ticket.</summary>
    Public Shared Function BytesEscPos(renglones As List(Of RenglonTicket), cortar As Boolean, abrirCajon As Boolean) As Byte()
        Dim b As New List(Of Byte)()
        Dim cp850 As Encoding = Encoding.GetEncoding(850)

        Escribir(b, &H1B, &H40)                         ' ESC @  reinicia la impresora
        Escribir(b, &H1B, &H74, 2)                      ' ESC t 2  tabla de caracteres PC850 (acentos y ñ)
        If abrirCajon Then Escribir(b, &H1B, &H70, 0, 25, 250) ' ESC p  pulso al cajón de dinero

        For Each r As RenglonTicket In renglones
            If r.EsLogo Then
                EscribirLogo(b)
            ElseIf r.CodigoBarras IsNot Nothing Then
                Dim codigo As String = LimpiarCodigo(r.CodigoBarras)
                If codigo.Length = 0 OrElse codigo.Length > 40 Then Continue For
                Dim datos() As Byte = Encoding.ASCII.GetBytes("{B" & codigo)
                Escribir(b, &H1B, &H61, 1)              ' ESC a 1  centrar
                Escribir(b, &H1D, &H68, 70)             ' GS h  alto de las barras
                Escribir(b, &H1D, &H77, 2)              ' GS w  grosor de las barras
                Escribir(b, &H1D, &H48, 2)              ' GS H 2  texto debajo de las barras
                Escribir(b, &H1D, &H6B, 73, CByte(datos.Length)) ' GS k 73 n  CODE128
                b.AddRange(datos)
                Escribir(b, &HA)
                Escribir(b, &H1B, &H61, 0)              ' ESC a 0  alinear a la izquierda
            Else
                Escribir(b, &H1B, &H45, If(r.Negrita, CByte(1), CByte(0)))       ' ESC E  negrita
                Escribir(b, &H1D, &H21, If(r.Doble, CByte(&H11), CByte(0)))      ' GS !  tamaño
                b.AddRange(cp850.GetBytes(r.Texto))
                Escribir(b, &HA)
            End If
        Next

        Escribir(b, &H1B, &H45, 0, &H1D, &H21, 0)
        Escribir(b, &H1B, &H64, 4)                      ' ESC d 4  avanza 4 líneas
        If cortar Then Escribir(b, &H1D, &H56, 66, 0)   ' GS V  corte parcial
        Return b.ToArray()
    End Function

    ''' <summary>Ancho del logo en puntos de la térmica (múltiplo de 8): 60 % del papel, sin pasar de 200 puntos de alto.</summary>
    Friend Shared Function AnchoLogoPuntos(img As Image) As Integer
        Dim ancho As Integer = If(AppConfig.PapelMm = 58, 384, 576) * 6 \ 10
        Dim alto As Double = img.Height * ancho / CDbl(img.Width)
        If alto > 200 Then ancho = CInt(ancho * 200 / alto)
        Return Math.Max(8, ancho - ancho Mod 8)
    End Function

    ''' <summary>El logo como imagen de bits (GS v 0), centrado.</summary>
    Private Shared Sub EscribirLogo(b As List(Of Byte))
        Using img As Bitmap = Logo.Imagen()
            If img Is Nothing Then Return
            Dim ancho As Integer = AnchoLogoPuntos(img)
            Dim alto As Integer
            Dim datos As Byte() = Logo.Monocromo(img, ancho, alto)
            Dim porFila As Integer = ancho \ 8
            Escribir(b, &H1B, &H61, 1)                  ' ESC a 1  centrar
            Escribir(b, &H1D, &H76, &H30, 0, CByte(porFila Mod 256), CByte(porFila \ 256), CByte(alto Mod 256), CByte(alto \ 256)) ' GS v 0
            b.AddRange(datos)
            Escribir(b, &HA)
            Escribir(b, &H1B, &H61, 0)                  ' ESC a 0  alinear a la izquierda
        End Using
    End Sub

    ' ------------------------------------------------------------------
    ' Dibujo (vista previa e impresión con controlador de Windows)
    ' ------------------------------------------------------------------

    ''' <summary>
    ''' Dibuja los renglones desde el índice "desde". Devuelve la posición vertical final
    ''' y en "siguiente" el índice del primer renglón que no cupo (para paginar).
    ''' </summary>
    Private Shared Function Dibujar(g As Graphics, x As Single, y As Single, ancho As Single, altoMaximo As Single,
                                    renglones As List(Of RenglonTicket), desde As Integer, ByRef siguiente As Integer) As Single
        Dim columnas As Integer = AppConfig.Columnas
        Dim fmt As New StringFormat(StringFormat.GenericTypographic)
        fmt.FormatFlags = fmt.FormatFlags Or StringFormatFlags.MeasureTrailingSpaces Or StringFormatFlags.NoWrap

        ' Busca el tamaño de letra con el que caben exactamente las columnas del papel.
        Dim tam As Single
        Using prueba As New Font("Consolas", 10.0F, FontStyle.Regular, GraphicsUnit.Point)
            Dim medido As Single = g.MeasureString(New String("0"c, columnas), prueba, New PointF(0, 0), fmt).Width
            tam = 10.0F * ancho / medido
        End Using

        Using normal As New Font("Consolas", tam, FontStyle.Regular, GraphicsUnit.Point),
              negrita As New Font("Consolas", tam, FontStyle.Bold, GraphicsUnit.Point),
              doble As New Font("Consolas", tam * 2.0F, FontStyle.Bold, GraphicsUnit.Point)

            Dim alto As Single = normal.GetHeight(g)
            siguiente = renglones.Count
            For i As Integer = desde To renglones.Count - 1
                Dim r As RenglonTicket = renglones(i)
                If r.EsLogo Then
                    ' Igual que en la térmica: 60 % del ancho, sin pasar de 200/576 del ancho de alto.
                    Using logoImg As Bitmap = Logo.Imagen()
                        If logoImg Is Nothing Then Continue For
                        Dim logoAncho As Single = ancho * 0.6F
                        Dim logoAlto As Single = logoImg.Height * logoAncho / logoImg.Width
                        Dim tope As Single = ancho * 200.0F / 576.0F
                        If logoAlto > tope Then
                            logoAncho *= tope / logoAlto
                            logoAlto = tope
                        End If
                        If y + logoAlto + alto * 0.5F > altoMaximo AndAlso i > desde Then
                            siguiente = i
                            Exit For
                        End If
                        g.DrawImage(logoImg, x + (ancho - logoAncho) / 2.0F, y, logoAncho, logoAlto)
                        y += logoAlto + alto * 0.5F
                    End Using
                    Continue For
                End If
                Dim necesario As Single = If(r.CodigoBarras IsNot Nothing, alto * 5.0F, If(r.Doble, doble.GetHeight(g), alto))
                If y + necesario > altoMaximo AndAlso i > desde Then
                    siguiente = i
                    Exit For
                End If

                If r.CodigoBarras IsNot Nothing Then
                    Dim codigo As String = LimpiarCodigo(r.CodigoBarras)
                    If codigo.Length > 0 Then
                        Using img As Bitmap = CodigosDeBarras.Generar(codigo, 600, 140)
                            Dim w As Single = ancho * 0.8F
                            g.DrawImage(img, x + (ancho - w) / 2.0F, y + alto * 0.3F, w, alto * 3.2F)
                        End Using
                        Dim rect As New RectangleF(x, y + alto * 3.6F, ancho, alto)
                        Dim centro As New StringFormat(fmt)
                        centro.Alignment = StringAlignment.Center
                        g.DrawString(codigo, normal, Brushes.Black, rect, centro)
                    End If
                Else
                    Dim f As Font = If(r.Doble, doble, If(r.Negrita, negrita, normal))
                    g.DrawString(r.Texto, f, Brushes.Black, x, y, fmt)
                End If
                y += necesario
            Next
        End Using
        Return y
    End Function

    ''' <summary>Imagen del ticket tal como saldrá impreso (para la vista previa).</summary>
    Public Shared Function CrearImagen(renglones As List(Of RenglonTicket)) As Bitmap
        Dim anchoPx As Integer = If(AppConfig.PapelMm = 58, 300, 420)
        Dim margen As Integer = 14
        Dim alto As Single
        Dim siguiente As Integer
        Using medir As New Bitmap(anchoPx, 10)
            Using g As Graphics = Graphics.FromImage(medir)
                alto = Dibujar(g, margen, margen, anchoPx - margen * 2, Single.MaxValue, renglones, 0, siguiente)
            End Using
        End Using
        Dim imagen As New Bitmap(anchoPx, CInt(Math.Ceiling(alto)) + margen * 2)
        Using g As Graphics = Graphics.FromImage(imagen)
            g.Clear(Color.White)
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit
            Dibujar(g, margen, margen, anchoPx - margen * 2, Single.MaxValue, renglones, 0, siguiente)
        End Using
        Return imagen
    End Function

    Private Shared Sub ImprimirConWindows(renglones As List(Of RenglonTicket), impresora As String)
        Dim indice As Integer = 0
        Using doc As New PrintDocument()
            doc.DocumentName = "Ticket de venta"
            doc.PrinterSettings.PrinterName = impresora
            If Not doc.PrinterSettings.IsValid Then
                Throw New InvalidOperationException("La impresora """ & impresora & """ no está disponible.")
            End If
            doc.PrintController = New StandardPrintController() ' sin la ventanita de "Imprimiendo..."
            doc.OriginAtMargins = False
            AddHandler doc.PrintPage,
                Sub(sender As Object, e As PrintPageEventArgs)
                    ' Ancho útil del papel en centésimas de pulgada (72 mm en rollo de 80, 48 mm en rollo de 58).
                    Dim anchoTicket As Single = If(AppConfig.PapelMm = 58, 189.0F, 283.0F)
                    Dim area As RectangleF = e.PageSettings.PrintableArea
                    Dim ancho As Single = Math.Min(area.Width, anchoTicket)
                    Dim siguiente As Integer
                    Dibujar(e.Graphics, 0, 0, ancho, area.Height, renglones, indice, siguiente)
                    indice = siguiente
                    e.HasMorePages = indice < renglones.Count
                End Sub
            doc.Print()
        End Using
    End Sub

    ' ------------------------------------------------------------------
    ' Operaciones públicas
    ' ------------------------------------------------------------------

    Public Shared ReadOnly Property HayImpresora As Boolean
        Get
            Return AppConfig.ImpresoraNombre <> ""
        End Get
    End Property

    ''' <summary>
    ''' Imprime en la impresora de tickets configurada, o en otra (por ejemplo la de la cocina)
    ''' si se da su nombre.
    ''' </summary>
    Public Shared Sub Imprimir(renglones As List(Of RenglonTicket), Optional abrirCajon As Boolean = False, Optional impresora As String = "")
        If String.IsNullOrWhiteSpace(impresora) Then
            If Not HayImpresora Then
                Throw New InvalidOperationException("No hay una impresora de tickets seleccionada. Elíjala en Configuración.")
            End If
            impresora = AppConfig.ImpresoraNombre
        End If
        If AppConfig.ImpresoraModo = "WINDOWS" Then
            ImprimirConWindows(renglones, impresora)
        Else
            RawPrinterHelper.EnviarBytes(impresora, BytesEscPos(renglones, AppConfig.CortarPapel, abrirCajon))
        End If
    End Sub

    ''' <summary>Abre el cajón de dinero conectado a la impresora térmica.</summary>
    Public Shared Sub AbrirCajon()
        RawPrinterHelper.EnviarBytes(AppConfig.ImpresoraNombre, New Byte() {&H1B, &H70, 0, 25, 250}, "Abrir cajón")
    End Sub

    ''' <summary>Muestra el ticket en pantalla, con un botón para imprimirlo.</summary>
    Public Shared Sub VistaPrevia(propietario As IWin32Window, renglones As List(Of RenglonTicket))
        Using f As New Form()
            f.Text = "Vista previa del ticket"
            f.StartPosition = FormStartPosition.CenterParent
            f.BackColor = Tema.Fondo
            f.MinimizeBox = False
            f.ShowIcon = False

            Dim imagen As Bitmap = CrearImagen(renglones)
            Dim caja As New PictureBox()
            caja.Image = imagen
            caja.SizeMode = PictureBoxSizeMode.AutoSize
            caja.Location = New Point(12, 12)

            Dim panel As New Panel()
            panel.Dock = DockStyle.Fill
            panel.AutoScroll = True
            panel.Controls.Add(caja)

            Dim boton As New Button()
            boton.Text = "Imprimir"
            boton.Dock = DockStyle.Bottom
            boton.Height = 42
            boton.FlatStyle = FlatStyle.Flat
            boton.ForeColor = Color.White
            boton.BackColor = Tema.Acento
            boton.FlatAppearance.BorderSize = 0
            boton.Font = New Font("Segoe UI Semibold", 10.0F)
            AddHandler boton.Click,
                Sub(sender As Object, e As EventArgs)
                    Try
                        Imprimir(renglones)
                    Catch ex As Exception
                        Ui.Mensaje(f, "No se pudo imprimir." & vbCrLf & BD.MensajeError(ex, "Revise que la impresora esté encendida, conectada y con papel."), "Impresión", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                    End Try
                End Sub

            ' El mismo documento en PDF, en Documentos\Sistema de Venta\<tipo>\<año>-<mes>.
            Dim pdf As Button = Ui.Boton("Guardar en PDF", Ui.EstiloBoton.Secundario, 0, 0)
            pdf.Dock = DockStyle.Bottom
            pdf.Height = 38
            AddHandler pdf.Click,
                Sub(sender As Object, e As EventArgs)
                    Try
                        Dim ruta As String = Documentos.GuardarPdf(renglones)
                        Ui.Mensaje(f, "Se guardó el PDF en:" & vbCrLf & ruta, "PDF", MessageBoxButtons.OK, MessageBoxIcon.Information)
                    Catch ex As Exception
                        BD.Registrar(ex)
                        Ui.Mensaje(f, "No se pudo guardar el PDF: " & ex.Message, "PDF", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                    End Try
                End Sub

            f.Controls.Add(panel)
            f.Controls.Add(pdf)
            f.Controls.Add(boton)
            Dim altoPantalla As Integer = Screen.FromControl(f).WorkingArea.Height - 80
            f.ClientSize = New Size(Math.Max(imagen.Width + 44, 300), Math.Min(imagen.Height + 24 + boton.Height + pdf.Height, altoPantalla))
            Tema.Aplicar(f)
            Ui.MostrarModal(f, propietario)
            imagen.Dispose()
        End Using
    End Sub

End Class

''' <summary>Genera imágenes de códigos de barras y QR con la librería ZXing.</summary>
Public NotInheritable Class CodigosDeBarras

    Private Sub New()
    End Sub

    Public Shared Function Generar(texto As String, ancho As Integer, alto As Integer) As Bitmap
        Dim w As New ZXing.BarcodeWriter()
        w.Format = ZXing.BarcodeFormat.CODE_128
        w.Options = New ZXing.Common.EncodingOptions() With {.Width = ancho, .Height = alto, .Margin = 4, .PureBarcode = True}
        Return w.Write(texto)
    End Function

    Public Shared Function GenerarQr(texto As String, lado As Integer) As Bitmap
        Dim w As New ZXing.BarcodeWriter()
        w.Format = ZXing.BarcodeFormat.QR_CODE
        w.Options = New ZXing.QrCode.QrCodeEncodingOptions() With {.Width = lado, .Height = lado, .Margin = 2}
        Return w.Write(texto)
    End Function

End Class
