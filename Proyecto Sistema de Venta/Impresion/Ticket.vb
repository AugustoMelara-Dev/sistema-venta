Imports System.Drawing.Printing
Imports System.Text

''' <summary>Una línea de la venta (producto, cantidad y precio).</summary>
Public Class LineaVenta
    Public Codigo As String = ""
    Public Descripcion As String = ""
    Public Cantidad As Integer
    Public Precio As Decimal

    Public ReadOnly Property Importe As Decimal
        Get
            Return Cantidad * Precio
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
    Public ImpuestoPorc As Decimal
    Public Total As Decimal
    Public Recibido As Decimal
    Public Cambio As Decimal
    ''' <summary>Efectivo, Tarjeta o Transferencia.</summary>
    Public MetodoPago As String = "Efectivo"
    ''' <summary>Completada o Anulada.</summary>
    Public Estado As String = "Completada"
    ''' <summary>
    ''' Identificador del cobro. La caja usa el mismo mientras no se guarde la venta, así un
    ''' reintento nunca la duplica. Vacío = sin control (por ejemplo, ventas viejas).
    ''' </summary>
    Public Uid As String = ""
    ''' <summary>True si la venta ya se había guardado con este mismo identificador.</summary>
    Public YaExistia As Boolean
End Class

''' <summary>Un renglón ya formateado del ticket (texto de ancho fijo o un código de barras).</summary>
Public Class RenglonTicket
    Public Texto As String = ""
    Public Negrita As Boolean
    ''' <summary>Letra de doble ancho y doble alto (caben la mitad de caracteres).</summary>
    Public Doble As Boolean
    ''' <summary>Si tiene valor, el renglón es un código de barras CODE128.</summary>
    Public CodigoBarras As String = Nothing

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
        AgregarCentrado(r, AppConfig.NegocioNombre, c, True, True)
        AgregarCentrado(r, AppConfig.NegocioDireccion, c)
        If AppConfig.NegocioTelefono <> "" Then AgregarCentrado(r, "Tel: " & AppConfig.NegocioTelefono, c)
        If AppConfig.NegocioRuc <> "" Then AgregarCentrado(r, "RUC: " & AppConfig.NegocioRuc, c)
    End Sub

    ''' <summary>Convierte los datos de una venta en los renglones del ticket.</summary>
    Public Shared Function Componer(t As DatosTicket) As List(Of RenglonTicket)
        Dim c As Integer = AppConfig.Columnas
        Dim raya As String = New String("-"c, c)
        Dim r As New List(Of RenglonTicket)()

        AgregarEncabezado(r, c)
        r.Add(New RenglonTicket(raya))
        If String.Equals(t.Estado, "Anulada", StringComparison.OrdinalIgnoreCase) Then
            AgregarCentrado(r, "*** VENTA ANULADA ***", c, True)
        End If
        Dim factura As String = "Factura N°: " & t.Numero.ToString("000000")
        Dim fecha As String = t.Fecha.ToString("dd/MM/yyyy HH:mm")
        If factura.Length + 1 + fecha.Length <= c Then
            r.Add(New RenglonTicket(DosColumnas(factura, fecha, c)))
        Else
            ' En papel de 58 mm no caben juntos: el número nunca se corta.
            r.Add(New RenglonTicket(factura))
            r.Add(New RenglonTicket("Fecha: " & fecha))
        End If
        If t.Cajero <> "" Then
            For Each linea As String In Envolver("Cajero: " & t.Cajero, c)
                r.Add(New RenglonTicket(linea))
            Next
        End If
        If t.ClienteNombre <> "" Then
            For Each linea As String In Envolver("Cliente: " & t.ClienteNombre, c)
                r.Add(New RenglonTicket(linea))
            Next
        End If
        If t.ClienteRuc <> "" Then
            For Each linea As String In Envolver("RUC: " & t.ClienteRuc, c)
                r.Add(New RenglonTicket(linea))
            Next
        End If
        r.Add(New RenglonTicket(raya))

        Dim articulos As Integer = 0
        For Each l As LineaVenta In t.Lineas
            For Each linea As String In Envolver(l.Descripcion, c)
                r.Add(New RenglonTicket(linea))
            Next
            r.Add(New RenglonTicket(DosColumnas("  " & l.Cantidad.ToString() & " x " & l.Precio.ToString("N2"), l.Importe.ToString("N2"), c)))
            articulos += l.Cantidad
        Next
        r.Add(New RenglonTicket(raya))

        r.Add(New RenglonTicket(DosColumnas("Subtotal:", Dinero(t.Subtotal), c)))
        If t.Descuento > 0 Then r.Add(New RenglonTicket(DosColumnas("Descuento:", "-" & Dinero(t.Descuento), c)))
        If t.Impuesto > 0 Then r.Add(New RenglonTicket(DosColumnas("Impuesto (" & t.ImpuestoPorc.ToString("0.##") & "%):", Dinero(t.Impuesto), c)))

        Dim total As String = Dinero(t.Total)
        If ("TOTAL " & total).Length <= c \ 2 Then
            r.Add(New RenglonTicket(DosColumnas("TOTAL", total, c \ 2), True, True))
        Else
            r.Add(New RenglonTicket(DosColumnas("TOTAL", total, c), True, False))
        End If
        r.Add(New RenglonTicket(DosColumnas("Forma de pago:", t.MetodoPago, c)))
        If String.Equals(t.MetodoPago, "Efectivo", StringComparison.OrdinalIgnoreCase) Then
            r.Add(New RenglonTicket(DosColumnas("Recibido:", Dinero(t.Recibido), c)))
            r.Add(New RenglonTicket(DosColumnas("Cambio:", Dinero(t.Cambio), c)))
        End If
        r.Add(New RenglonTicket(raya))
        AgregarCentrado(r, "Artículos: " & articulos.ToString(), c)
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
            If r.CodigoBarras IsNot Nothing Then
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

    Private Shared Sub ImprimirConWindows(renglones As List(Of RenglonTicket))
        Dim indice As Integer = 0
        Using doc As New PrintDocument()
            doc.DocumentName = "Ticket de venta"
            doc.PrinterSettings.PrinterName = AppConfig.ImpresoraNombre
            If Not doc.PrinterSettings.IsValid Then
                Throw New InvalidOperationException("La impresora """ & AppConfig.ImpresoraNombre & """ no está disponible.")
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

    ''' <summary>Imprime en la impresora de tickets configurada.</summary>
    Public Shared Sub Imprimir(renglones As List(Of RenglonTicket), Optional abrirCajon As Boolean = False)
        If Not HayImpresora Then
            Throw New InvalidOperationException("No hay una impresora de tickets seleccionada. Elíjala en Configuración.")
        End If
        If AppConfig.ImpresoraModo = "WINDOWS" Then
            ImprimirConWindows(renglones)
        Else
            RawPrinterHelper.EnviarBytes(AppConfig.ImpresoraNombre, BytesEscPos(renglones, AppConfig.CortarPapel, abrirCajon))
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
                        MessageBox.Show(f, "No se pudo imprimir." & vbCrLf & BD.MensajeError(ex, "Revise que la impresora esté encendida, conectada y con papel."), "Impresión", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                    End Try
                End Sub

            f.Controls.Add(panel)
            f.Controls.Add(boton)
            Dim altoPantalla As Integer = Screen.FromControl(f).WorkingArea.Height - 80
            f.ClientSize = New Size(imagen.Width + 44, Math.Min(imagen.Height + 24 + boton.Height, altoPantalla))
            Tema.Aplicar(f)
            f.ShowDialog(propietario)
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
