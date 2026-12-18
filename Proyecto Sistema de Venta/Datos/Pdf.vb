Imports System.Globalization
Imports System.IO
Imports System.Text

''' <summary>
''' Escribe reportes en PDF sin instalar nada: cada DataTable es una sección con su título y una
''' tabla que sigue en las páginas que haga falta (con los nombres de las columnas arriba de cada
''' página). Usa las letras Helvetica que trae todo lector de PDF, con acentos y eñes. Si la tabla
''' es ancha, la hoja va acostada.
''' </summary>
Public Module Pdf

    ' Carta: 612 × 792 puntos (1 punto = 1/72 de pulgada).
    Private Const AnchoCarta As Single = 612.0F
    Private Const AltoCarta As Single = 792.0F
    Private Const Margen As Single = 36.0F
    Private Const LetraTabla As Single = 8.0F
    Private Const AltoFila As Single = 13.0F
    Private Const Relleno As Single = 3.0F
    Private Const AnchoMaximoColumna As Single = 220.0F

    ''' <summary>Anchos de Helvetica (milésimas del tamaño de la letra) para los caracteres 32 a 126.</summary>
    Private ReadOnly AnchosHelvetica As Integer() = {
        278, 278, 355, 556, 556, 889, 667, 191, 333, 333, 389, 584, 278, 333, 278, 278,
        556, 556, 556, 556, 556, 556, 556, 556, 556, 556, 278, 278, 584, 584, 584, 556,
        1015, 667, 667, 722, 722, 667, 611, 778, 722, 278, 500, 667, 556, 833, 722, 778,
        667, 778, 722, 667, 611, 722, 667, 944, 667, 667, 611, 278, 278, 278, 469, 556,
        333, 556, 556, 500, 556, 556, 278, 556, 556, 222, 222, 500, 222, 833, 556, 556,
        556, 556, 333, 500, 278, 556, 500, 722, 500, 500, 500, 334, 260, 334, 584}

    Private ReadOnly Ansi As Encoding = Encoding.GetEncoding(1252)
    Private ReadOnly Inv As CultureInfo = CultureInfo.InvariantCulture

    ''' <summary>Ancho de un texto en puntos.</summary>
    Friend Function AnchoTexto(texto As String, tamano As Single, Optional negrita As Boolean = False) As Single
        Dim total As Integer = 0
        For Each c As Char In If(texto, "")
            Dim n As Integer = AscW(c)
            Dim w As Integer
            If n >= 32 AndAlso n <= 126 Then
                w = AnchosHelvetica(n - 32)
            ElseIf "áéíóúñü".IndexOf(c) >= 0 Then
                w = 556
            Else
                w = 600
            End If
            total += w
        Next
        Return total * tamano / 1000.0F * If(negrita, 1.06F, 1.0F)
    End Function

    ''' <summary>Texto de una celda: dinero con 2 decimales, fechas como día/mes/año (y hora si la tiene).</summary>
    Friend Function TextoCelda(valor As Object) As String
        If valor Is Nothing OrElse valor Is DBNull.Value Then Return ""
        Select Case True
            Case TypeOf valor Is Decimal OrElse TypeOf valor Is Double OrElse TypeOf valor Is Single
                Return Convert.ToDecimal(valor).ToString("N2", CultureInfo.GetCultureInfo("en-US"))
            Case TypeOf valor Is DateTime
                Dim d As DateTime = CDate(valor)
                Return If(d.TimeOfDay = TimeSpan.Zero, d.ToString("dd/MM/yyyy"), d.ToString("dd/MM/yyyy HH:mm"))
            Case TypeOf valor Is Boolean
                Return If(CBool(valor), "Sí", "No")
            Case Else
                Return Convert.ToString(valor, CultureInfo.CurrentCulture).Replace(vbCr, " ").Replace(vbLf, " ")
        End Select
    End Function

    Private Function EsNumero(t As Type) As Boolean
        Return t Is GetType(Decimal) OrElse t Is GetType(Double) OrElse t Is GetType(Single) OrElse
               t Is GetType(Integer) OrElse t Is GetType(Long) OrElse t Is GetType(Short) OrElse
               t Is GetType(UInteger) OrElse t Is GetType(ULong) OrElse t Is GetType(Byte)
    End Function

    ''' <summary>Corta el texto para que quepa en el ancho (con "…" al final).</summary>
    Private Function Recortar(texto As String, ancho As Single, tamano As Single, negrita As Boolean) As String
        If AnchoTexto(texto, tamano, negrita) <= ancho Then Return texto
        Dim puntos As String = ChrW(&H2026)
        Dim n As Integer = texto.Length
        While n > 0 AndAlso AnchoTexto(texto.Substring(0, n) & puntos, tamano, negrita) > ancho
            n -= 1
        End While
        Return texto.Substring(0, n) & puntos
    End Function

    ''' <summary>Una página ya armada: los comandos de dibujo del PDF.</summary>
    Private NotInheritable Class Pagina
        Public Ancho As Single
        Public Alto As Single
        Public ReadOnly Dibujo As New StringBuilder()
    End Class

    ''' <summary>
    ''' Guarda el reporte en un .pdf (lo reemplaza si existe). <paramref name="titulo"/> va arriba
    ''' de la primera página; cada sección lleva su nombre y su tabla.
    ''' </summary>
    Public Sub Guardar(ruta As String, titulo As String, subtitulo As String, secciones As IList(Of KeyValuePair(Of String, DataTable)))
        If secciones Is Nothing OrElse secciones.Count = 0 Then Throw New ArgumentException("No hay nada para guardar.")
        EscribirArchivo(ruta, Generar(titulo, subtitulo, secciones))
    End Sub

    ''' <summary>Arma el PDF en memoria.</summary>
    Friend Function Generar(titulo As String, subtitulo As String, secciones As IList(Of KeyValuePair(Of String, DataTable))) As Byte()
        Dim paginas As New List(Of Pagina)()
        Dim primera As Boolean = True
        Dim logo As ImagenPdf = ImagenDelLogo()
        For Each s In secciones
            Armar(paginas, If(primera, titulo, ""), If(primera, subtitulo, ""), s.Key, If(s.Value, New DataTable()), logo)
            primera = False
        Next
        PonerPie(paginas)
        Return Escribir(paginas, titulo, logo)
    End Function

    ''' <summary>Agrega las páginas de una sección (empieza en una página nueva).</summary>
    Private Sub Armar(paginas As List(Of Pagina), titulo As String, subtitulo As String, nombre As String, t As DataTable, logo As ImagenPdf)
        Dim columnas As List(Of DataColumn) = t.Columns.Cast(Of DataColumn)().ToList()
        Dim filas As List(Of DataRow) = t.Rows.Cast(Of DataRow)().Where(Function(r) r.RowState <> DataRowState.Deleted).ToList()
        Dim textos As New List(Of String())(filas.Count)
        For Each r As DataRow In filas
            textos.Add(columnas.Select(Function(c) TextoCelda(r(c))).ToArray())
        Next

        ' Ancho que pide cada columna (el más largo de los primeros 500 renglones y el encabezado).
        Dim pide(columnas.Count - 1) As Single
        For j As Integer = 0 To columnas.Count - 1
            Dim w As Single = AnchoTexto(columnas(j).ColumnName, LetraTabla, True)
            For i As Integer = 0 To Math.Min(textos.Count, 500) - 1
                w = Math.Max(w, AnchoTexto(textos(i)(j), LetraTabla))
            Next
            pide(j) = Math.Min(AnchoMaximoColumna, w + 2 * Relleno)
        Next
        Dim total As Single = If(pide.Length = 0, 0.0F, pide.Sum())
        ' Si no cabe parada, la hoja va acostada; si tampoco cabe, las columnas se achican.
        Dim acostada As Boolean = total > AnchoCarta - 2 * Margen
        Dim anchoPagina As Single = If(acostada, AltoCarta, AnchoCarta)
        Dim altoPagina As Single = If(acostada, AnchoCarta, AltoCarta)
        Dim util As Single = anchoPagina - 2 * Margen
        If total > util Then
            Dim factor As Single = util / total
            For j As Integer = 0 To pide.Length - 1
                pide(j) = Math.Max(28.0F, pide(j) * factor)
            Next
            ' Por los mínimos puede pasarse un poco: se reparte de nuevo.
            Dim exceso As Single = pide.Sum() - util
            If exceso > 0 Then
                Dim grandes As Single = pide.Where(Function(w) w > 28.0F).Sum()
                For j As Integer = 0 To pide.Length - 1
                    If pide(j) > 28.0F AndAlso grandes > 0 Then pide(j) -= exceso * pide(j) / grandes
                Next
            End If
        End If
        Dim numericas As Boolean() = columnas.Select(Function(c) EsNumero(c.DataType)).ToArray()
        Dim anchoTabla As Single = Math.Max(120.0F, Math.Min(util, If(pide.Length = 0, util, pide.Sum())))

        Dim p As Pagina = Nothing
        Dim y As Single = 0
        Dim nuevaPagina As Action(Of Boolean) =
            Sub(conTitulo As Boolean)
                p = New Pagina() With {.Ancho = anchoPagina, .Alto = altoPagina}
                paginas.Add(p)
                y = altoPagina - Margen
                If conTitulo AndAlso titulo <> "" Then
                    ' El logo arriba a la derecha, a la altura del título (40 pt de alto, 160 de ancho como mucho).
                    If logo IsNot Nothing Then
                        Dim h As Single = 40.0F
                        Dim w As Single = logo.Ancho * h / logo.Alto
                        If w > 160.0F Then
                            h *= 160.0F / w
                            w = 160.0F
                        End If
                        DibujarLogo(p.Dibujo, anchoPagina - Margen - w, altoPagina - Margen - h, w, h)
                    End If
                    Texto(p.Dibujo, titulo, Margen, y - 16.0F, 16.0F, True, 0.0F)
                    y -= 24.0F
                    If subtitulo <> "" Then
                        Texto(p.Dibujo, subtitulo, Margen, y - 10.0F, 9.5F, False, 0.35F)
                        y -= 18.0F
                    End If
                    y -= 6.0F
                End If
                Texto(p.Dibujo, nombre & If(conTitulo, "", " (sigue)"), Margen, y - 12.0F, 12.0F, True, 0.0F)
                y -= 22.0F
                ' Encabezado de la tabla.
                Rectangulo(p.Dibujo, Margen, y - AltoFila, anchoTabla, AltoFila, 0.86F)
                Dim x As Single = Margen
                For j As Integer = 0 To columnas.Count - 1
                    Dim nombreCol As String = Recortar(columnas(j).ColumnName, pide(j) - 2 * Relleno, LetraTabla, True)
                    Dim xt As Single = If(numericas(j), x + pide(j) - Relleno - AnchoTexto(nombreCol, LetraTabla, True), x + Relleno)
                    Texto(p.Dibujo, nombreCol, xt, y - AltoFila + 4.0F, LetraTabla, True, 0.0F)
                    x += pide(j)
                Next
                y -= AltoFila
            End Sub

        nuevaPagina(True)
        If textos.Count = 0 Then
            Texto(p.Dibujo, "Sin datos en estas fechas.", Margen + Relleno, y - AltoFila + 4.0F, LetraTabla, False, 0.45F)
            Return
        End If
        For i As Integer = 0 To textos.Count - 1
            If y - AltoFila < Margen Then nuevaPagina(False)
            If i Mod 2 = 1 Then Rectangulo(p.Dibujo, Margen, y - AltoFila, anchoTabla, AltoFila, 0.96F)
            Dim x As Single = Margen
            For j As Integer = 0 To columnas.Count - 1
                Dim celda As String = Recortar(textos(i)(j), pide(j) - 2 * Relleno, LetraTabla, False)
                Dim xt As Single = If(numericas(j), x + pide(j) - Relleno - AnchoTexto(celda, LetraTabla), x + Relleno)
                Texto(p.Dibujo, celda, xt, y - AltoFila + 4.0F, LetraTabla, False, 0.0F)
                x += pide(j)
            Next
            y -= AltoFila
        Next
        ' Cuántos renglones tiene la sección.
        If y - AltoFila < Margen Then nuevaPagina(False)
        Texto(p.Dibujo, filas.Count & If(filas.Count = 1, " renglón", " renglones"), Margen + Relleno, y - AltoFila + 2.0F, 7.5F, False, 0.45F)
    End Sub

    Private Function Num(v As Single) As String
        Return Math.Round(v, 2).ToString("0.##", Inv)
    End Function

    ''' <summary>Escribe un texto (gris = 0 negro … 1 blanco).</summary>
    Private Sub Texto(sb As StringBuilder, texto As String, x As Single, y As Single, tamano As Single, negrita As Boolean, gris As Single)
        If String.IsNullOrEmpty(texto) Then Return
        sb.Append(Num(gris)).Append(" g BT /").Append(If(negrita, "F2", "F1")).Append(" "c).Append(Num(tamano)).Append(" Tf ").
           Append(Num(x)).Append(" "c).Append(Num(y)).Append(" Td (").Append(Escapar(texto)).Append(") Tj ET").Append(vbLf)
    End Sub

    Private Sub Rectangulo(sb As StringBuilder, x As Single, y As Single, ancho As Single, alto As Single, gris As Single)
        sb.Append(Num(gris)).Append(" g ").Append(Num(x)).Append(" "c).Append(Num(y)).Append(" "c).Append(Num(ancho)).Append(" "c).
           Append(Num(alto)).Append(" re f").Append(vbLf)
    End Sub

    ''' <summary>Texto para un string del PDF: se escapan \ ( ) y lo que no está en Windows-1252 queda como "?".</summary>
    Friend Function Escapar(texto As String) As String
        Dim sb As New StringBuilder(texto.Length + 8)
        For Each c As Char In texto
            Select Case c
                Case "\"c, "("c, ")"c
                    sb.Append("\"c).Append(c)
                Case Else
                    If AscW(c) < 32 Then
                        sb.Append(" "c)
                    ElseIf Ansi.GetString(Ansi.GetBytes(c.ToString())) <> c.ToString() Then
                        sb.Append("?"c)
                    Else
                        sb.Append(c)
                    End If
            End Select
        Next
        Return sb.ToString()
    End Function

    ' ------------------------------------------------------------------ documentos (tickets, facturas, cortes…)

    Private Const LetraDocumento As Single = 9.5F

    ''' <summary>
    ''' Arma un PDF carta con los mismos renglones que salen en la impresora (factura, nota de crédito,
    ''' corte, cotización, apartado, pre-cuenta…), en letra de ancho fijo, centrado y con el logo.
    ''' Así el PDF dice exactamente lo que dice el papel.
    ''' </summary>
    Friend Function GenerarDocumento(titulo As String, renglones As IList(Of RenglonTicket)) As Byte()
        Dim columnas As Integer = Math.Max(20, renglones.Where(Function(r) Not r.EsLogo).Select(Function(r) If(r.Doble, r.Texto.Length * 2, r.Texto.Length)).DefaultIfEmpty(0).Max())
        Dim anchoLetra As Single = LetraDocumento * 0.6F
        Dim anchoBloque As Single = columnas * anchoLetra
        Dim x0 As Single = (AnchoCarta - anchoBloque) / 2.0F
        Dim alto As Single = LetraDocumento * 1.3F
        Dim paginas As New List(Of Pagina)()
        Dim p As Pagina = Nothing
        Dim y As Single = 0
        Dim nueva As Action = Sub()
                                  p = New Pagina() With {.Ancho = AnchoCarta, .Alto = AltoCarta}
                                  paginas.Add(p)
                                  y = AltoCarta - Margen
                              End Sub
        nueva()
        Dim logo As ImagenPdf = ImagenDelLogo()
        For Each r As RenglonTicket In renglones
            If r.EsLogo Then
                If logo Is Nothing Then Continue For
                Dim w As Single = anchoBloque * 0.6F
                Dim h As Single = logo.Alto * w / logo.Ancho
                If h > 90.0F Then
                    w *= 90.0F / h
                    h = 90.0F
                End If
                If y - h < Margen Then nueva()
                DibujarLogo(p.Dibujo, x0 + (anchoBloque - w) / 2.0F, y - h, w, h)
                y -= h + alto * 0.5F
                Continue For
            End If
            Dim tam As Single = If(r.Doble, LetraDocumento * 2.0F, LetraDocumento)
            Dim paso As Single = If(r.Doble, alto * 2.0F, alto)
            If y - paso < Margen Then nueva()
            Dim texto As String = If(r.CodigoBarras IsNot Nothing, r.CodigoBarras, r.Texto)
            TextoFijo(p.Dibujo, texto, x0, y - tam, tam, r.Negrita OrElse r.Doble)
            y -= paso
        Next
        PonerPie(paginas)
        Return Escribir(paginas, titulo, logo)
    End Function

    ''' <summary>Guarda un documento hecho de renglones de ticket.</summary>
    Public Sub GuardarDocumento(ruta As String, titulo As String, renglones As IList(Of RenglonTicket))
        EscribirArchivo(ruta, GenerarDocumento(titulo, renglones))
    End Sub

    Private Sub EscribirArchivo(ruta As String, bytes As Byte())
        Dim carpeta As String = Path.GetDirectoryName(ruta)
        If carpeta <> "" Then Directory.CreateDirectory(carpeta)
        Dim temporal As String = ruta & ".tmp"
        File.WriteAllBytes(temporal, bytes)
        If File.Exists(ruta) Then File.Delete(ruta)
        File.Move(temporal, ruta)
    End Sub

    Private Sub TextoFijo(sb As StringBuilder, texto As String, x As Single, y As Single, tamano As Single, negrita As Boolean)
        If String.IsNullOrEmpty(texto) OrElse texto.Trim() = "" Then Return
        sb.Append("0 g BT /").Append(If(negrita, "F4", "F3")).Append(" "c).Append(Num(tamano)).Append(" Tf ").
           Append(Num(x)).Append(" "c).Append(Num(y)).Append(" Td (").Append(Escapar(texto)).Append(") Tj ET").Append(vbLf)
    End Sub

    ' ------------------------------------------------------------------ logo

    ''' <summary>El logo listo para el PDF: píxeles RGB comprimidos con zlib (FlateDecode).</summary>
    Private NotInheritable Class ImagenPdf
        Public Ancho As Integer
        Public Alto As Integer
        Public Datos As Byte()
    End Class

    Private Function ImagenDelLogo() As ImagenPdf
        Dim img As Bitmap
        Try
            img = Logo.Imagen()
        Catch ex As Exception
            BD.Registrar(ex)
            Return Nothing
        End Try
        If img Is Nothing Then Return Nothing
        Using img
            Dim rgb(img.Width * img.Height * 3 - 1) As Byte
            Dim i As Integer = 0
            For y As Integer = 0 To img.Height - 1
                For x As Integer = 0 To img.Width - 1
                    Dim c As Color = img.GetPixel(x, y)
                    rgb(i) = c.R : rgb(i + 1) = c.G : rgb(i + 2) = c.B
                    i += 3
                Next
            Next
            Return New ImagenPdf() With {.Ancho = img.Width, .Alto = img.Height, .Datos = Zlib(rgb)}
        End Using
    End Function

    ''' <summary>Comprime en formato zlib (lo que pide FlateDecode): cabecera, deflate y suma Adler-32.</summary>
    Friend Function Zlib(datos As Byte()) As Byte()
        Using ms As New MemoryStream()
            ms.WriteByte(&H78) : ms.WriteByte(&H9C)
            Using d As New Compression.DeflateStream(ms, Compression.CompressionLevel.Optimal, True)
                d.Write(datos, 0, datos.Length)
            End Using
            Dim a As UInteger = 1, b As UInteger = 0
            For Each v As Byte In datos
                a = (a + v) Mod 65521UI
                b = (b + a) Mod 65521UI
            Next
            Dim suma As UInteger = (b << 16) Or a
            ms.WriteByte(CByte((suma >> 24) And &HFF)) : ms.WriteByte(CByte((suma >> 16) And &HFF))
            ms.WriteByte(CByte((suma >> 8) And &HFF)) : ms.WriteByte(CByte(suma And &HFF))
            Return ms.ToArray()
        End Using
    End Function

    Private Sub DibujarLogo(sb As StringBuilder, x As Single, y As Single, ancho As Single, alto As Single)
        sb.Append("q ").Append(Num(ancho)).Append(" 0 0 ").Append(Num(alto)).Append(" "c).Append(Num(x)).Append(" "c).Append(Num(y)).
           Append(" cm /Logo Do Q").Append(vbLf)
    End Sub

    ''' <summary>Pie de cada página: el negocio, cuándo se hizo y el número de página.</summary>
    Private Sub PonerPie(paginas As List(Of Pagina))
        Dim pie As String = AppConfig.NegocioNombre & " · " & DateTime.Now.ToString("dd/MM/yyyy HH:mm")
        For i As Integer = 0 To paginas.Count - 1
            Dim p As Pagina = paginas(i)
            Texto(p.Dibujo, pie, Margen, Margen - 18.0F, 7.5F, False, 0.45F)
            Dim numero As String = "Página " & (i + 1) & " de " & paginas.Count
            Texto(p.Dibujo, numero, p.Ancho - Margen - AnchoTexto(numero, 7.5F), Margen - 18.0F, 7.5F, False, 0.45F)
        Next
    End Sub

    ' ------------------------------------------------------------------ archivo

    ''' <summary>
    ''' Arma el archivo. Objetos: 1 catálogo, 2 páginas, 3 a 6 letras (Helvetica, Helvetica negrita,
    ''' Courier, Courier negrita), 7 datos del documento (título, autor, programa, fecha), 8 el logo
    ''' (si hay); después, cada página y su dibujo.
    ''' </summary>
    Private Function Escribir(paginas As List(Of Pagina), titulo As String, logo As ImagenPdf) As Byte()
        Using ms As New MemoryStream()
            Dim posiciones As New List(Of Long)()
            Dim poner As Action(Of String) = Sub(s As String)
                                                 Dim b As Byte() = Ansi.GetBytes(s)
                                                 ms.Write(b, 0, b.Length)
                                             End Sub
            Dim objeto As Action(Of String) = Sub(cuerpo As String)
                                                  posiciones.Add(ms.Position)
                                                  poner(posiciones.Count & " 0 obj" & vbLf & cuerpo & vbLf & "endobj" & vbLf)
                                              End Sub
            Dim flujo As Action(Of String, Byte()) = Sub(diccionario As String, datos As Byte())
                                                         posiciones.Add(ms.Position)
                                                         poner(posiciones.Count & " 0 obj" & vbLf & "<< " & diccionario & " /Length " & datos.Length & " >>" & vbLf & "stream" & vbLf)
                                                         ms.Write(datos, 0, datos.Length)
                                                         poner(vbLf & "endstream" & vbLf & "endobj" & vbLf)
                                                     End Sub
            poner("%PDF-1.4" & vbLf)
            ms.Write(New Byte() {&H25, &HE2, &HE3, &HCF, &HD3, &HA}, 0, 6)

            Const PrimeraPagina As Integer = 9
            Dim hijos As New StringBuilder()
            For i As Integer = 0 To paginas.Count - 1
                hijos.Append(PrimeraPagina + i * 2).Append(" 0 R ")
            Next
            objeto("<< /Type /Catalog /Pages 2 0 R >>")
            objeto("<< /Type /Pages /Kids [" & hijos.ToString().Trim() & "] /Count " & paginas.Count & " >>")
            objeto("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>")
            objeto("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>")
            objeto("<< /Type /Font /Subtype /Type1 /BaseFont /Courier /Encoding /WinAnsiEncoding >>")
            objeto("<< /Type /Font /Subtype /Type1 /BaseFont /Courier-Bold /Encoding /WinAnsiEncoding >>")
            objeto("<< /Title (" & Escapar(If(titulo, "")) & ") /Author (" & Escapar(AppConfig.NegocioNombre) & ")" &
                   " /Creator (Sistema de Venta) /Producer (Sistema de Venta " & Escapar(Diagnostico.VersionPrograma()) & ")" &
                   " /CreationDate (D:" & DateTime.Now.ToString("yyyyMMddHHmmss", Inv) & ") >>")
            If logo IsNot Nothing Then
                flujo("/Type /XObject /Subtype /Image /Width " & logo.Ancho & " /Height " & logo.Alto &
                      " /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /FlateDecode", logo.Datos)
            Else
                ' El número 8 queda ocupado igual, para que las páginas empiecen siempre en el 9.
                objeto("null")
            End If
            Dim recursos As String = "/Resources << /Font << /F1 3 0 R /F2 4 0 R /F3 5 0 R /F4 6 0 R >>" &
                                     If(logo IsNot Nothing, " /XObject << /Logo 8 0 R >>", "") & " >>"
            For i As Integer = 0 To paginas.Count - 1
                Dim p As Pagina = paginas(i)
                objeto("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 " & Num(p.Ancho) & " " & Num(p.Alto) & "] " &
                       recursos & " /Contents " & (PrimeraPagina + 1 + i * 2) & " 0 R >>")
                flujo("", Ansi.GetBytes(p.Dibujo.ToString()))
            Next

            Dim inicioXref As Long = ms.Position
            Dim xref As New StringBuilder()
            xref.Append("xref" & vbLf & "0 ").Append(posiciones.Count + 1).Append(vbLf)
            xref.Append("0000000000 65535 f " & vbLf)
            For Each pos As Long In posiciones
                xref.Append(pos.ToString("0000000000", Inv)).Append(" 00000 n " & vbLf)
            Next
            xref.Append("trailer" & vbLf & "<< /Size ").Append(posiciones.Count + 1).Append(" /Root 1 0 R /Info 7 0 R >>" & vbLf)
            xref.Append("startxref" & vbLf).Append(inicioXref).Append(vbLf & "%%EOF" & vbLf)
            poner(xref.ToString())
            Return ms.ToArray()
        End Using
    End Function
End Module
