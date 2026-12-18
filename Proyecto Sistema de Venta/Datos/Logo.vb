Imports System.Drawing.Drawing2D
Imports System.Drawing.Imaging
Imports System.IO

''' <summary>
''' Logo del negocio. Se guarda en la base (tabla logo_negocio) y no en cada computadora: todas las
''' cajas imprimen el mismo en tickets, facturas, notas de crédito, cortes, cotizaciones, apartados,
''' pre-cuentas y PDF. Se guarda ya preparado: PNG de 600 px como máximo, sobre fondo blanco.
''' </summary>
Public Module Logo

    ''' <summary>Lado mayor del logo guardado, en píxeles (alcanza para 80 mm a 203 ppp y para PDF).</summary>
    Public Const LadoMaximo As Integer = 600
    ''' <summary>Tamaño máximo del archivo que se puede elegir.</summary>
    Public Const ArchivoMaximo As Integer = 5 * 1024 * 1024

    Private ReadOnly Candado As New Object()
    Private _bytes As Byte()
    Private _base As String = Nothing

    ''' <summary>El logo guardado (PNG), o Nothing si el negocio no tiene. Se lee una vez por base.</summary>
    Public Function Bytes() As Byte()
        SyncLock Candado
            If _base IsNot Nothing AndAlso _base = AppConfig.BdNombre Then Return _bytes
        End SyncLock
        Dim leido As Byte() = Nothing
        Try
            Dim r As Object = BD.Escalar("SELECT imagen FROM logo_negocio WHERE id = 1")
            If r IsNot Nothing AndAlso r IsNot DBNull.Value Then leido = DirectCast(r, Byte())
        Catch ex As Exception
            ' Sin base o sin la tabla todavía: los documentos salen sin logo, nunca sin imprimirse.
            BD.Registrar(ex)
            Return Nothing
        End Try
        SyncLock Candado
            _bytes = leido
            _base = AppConfig.BdNombre
        End SyncLock
        Return leido
    End Function

    Public ReadOnly Property Existe As Boolean
        Get
            Dim b As Byte() = Bytes()
            Return b IsNot Nothing AndAlso b.Length > 0
        End Get
    End Property

    ''' <summary>Una copia del logo para dibujarla (quien la pide la libera), o Nothing.</summary>
    Public Function Imagen() As Bitmap
        Dim b As Byte() = Bytes()
        If b Is Nothing OrElse b.Length = 0 Then Return Nothing
        Using ms As New MemoryStream(b)
            Using img As Image = Image.FromStream(ms)
                Return New Bitmap(img)
            End Using
        End Using
    End Function

    ''' <summary>Para las pruebas sin base: el logo de la base actual pasa a ser este (Nothing = sin logo).</summary>
    Friend Sub FijarParaPruebas(png As Byte())
        SyncLock Candado
            _bytes = png
            _base = AppConfig.BdNombre
        End SyncLock
    End Sub

    ''' <summary>Vuelve a leer el logo la próxima vez (otra caja pudo cambiarlo).</summary>
    Public Sub Olvidar()
        SyncLock Candado
            _base = Nothing
            _bytes = Nothing
        End SyncLock
    End Sub

    ''' <summary>Guarda como logo una imagen del disco (PNG, JPG, BMP o GIF).</summary>
    Public Sub GuardarArchivo(archivo As String)
        Dim info As New FileInfo(archivo)
        If Not info.Exists Then Throw New InvalidOperationException("No se encontró el archivo " & archivo & ".")
        If info.Length > ArchivoMaximo Then Throw New InvalidOperationException("La imagen pesa más de 5 MB. Elija una más liviana.")
        Dim img As Image
        Try
            ' Sin dejar el archivo abierto (Image.FromFile lo bloquea hasta que se libera).
            Using ms As New MemoryStream(File.ReadAllBytes(archivo))
                img = New Bitmap(Image.FromStream(ms))
            End Using
        Catch ex As ArgumentException
            Throw New InvalidOperationException("Ese archivo no es una imagen que se pueda usar. Elija un PNG, JPG, BMP o GIF.")
        End Try
        Using img
            GuardarImagen(img)
        End Using
    End Sub

    Public Sub GuardarImagen(img As Image)
        Dim datos As Byte() = Preparar(img)
        BD.Ejecutar("INSERT INTO logo_negocio (id, imagen, actualizado) VALUES (1, @i, NOW()) " &
                    "ON DUPLICATE KEY UPDATE imagen = VALUES(imagen), actualizado = NOW()", "@i", datos)
        Olvidar()
    End Sub

    Public Sub Quitar()
        BD.Ejecutar("DELETE FROM logo_negocio WHERE id = 1")
        Olvidar()
    End Sub

    ''' <summary>Achica a LadoMaximo, pone fondo blanco donde era transparente y lo pasa a PNG.</summary>
    Friend Function Preparar(img As Image) As Byte()
        If img.Width < 1 OrElse img.Height < 1 Then Throw New InvalidOperationException("La imagen está vacía.")
        Dim escala As Double = Math.Min(1.0, LadoMaximo / CDbl(Math.Max(img.Width, img.Height)))
        Dim w As Integer = Math.Max(1, CInt(Math.Round(img.Width * escala)))
        Dim h As Integer = Math.Max(1, CInt(Math.Round(img.Height * escala)))
        Using lienzo As New Bitmap(w, h, PixelFormat.Format24bppRgb)
            Using g As Graphics = Graphics.FromImage(lienzo)
                g.Clear(Color.White)
                g.InterpolationMode = InterpolationMode.HighQualityBicubic
                g.PixelOffsetMode = PixelOffsetMode.HighQuality
                g.DrawImage(img, 0, 0, w, h)
            End Using
            Using ms As New MemoryStream()
                lienzo.Save(ms, ImageFormat.Png)
                Return ms.ToArray()
            End Using
        End Using
    End Function

    ''' <summary>
    ''' El logo en blanco y negro para una impresora térmica: <paramref name="anchoPuntos"/> de ancho
    ''' (múltiplo de 8), 1 bit por punto, filas de arriba abajo, el bit más alto a la izquierda.
    ''' Lo claro queda en blanco (umbral con difusión de error, para que los grises no salgan negros).
    ''' </summary>
    Friend Function Monocromo(img As Image, anchoPuntos As Integer, ByRef altoPuntos As Integer) As Byte()
        anchoPuntos = Math.Max(8, anchoPuntos - anchoPuntos Mod 8)
        altoPuntos = Math.Max(1, CInt(Math.Round(img.Height * anchoPuntos / CDbl(img.Width))))
        Dim gris(anchoPuntos * altoPuntos - 1) As Single
        Using b As New Bitmap(anchoPuntos, altoPuntos, PixelFormat.Format24bppRgb)
            Using g As Graphics = Graphics.FromImage(b)
                g.Clear(Color.White)
                g.InterpolationMode = InterpolationMode.HighQualityBicubic
                g.DrawImage(img, 0, 0, anchoPuntos, altoPuntos)
            End Using
            For y As Integer = 0 To altoPuntos - 1
                For x As Integer = 0 To anchoPuntos - 1
                    Dim c As Color = b.GetPixel(x, y)
                    gris(y * anchoPuntos + x) = (c.R * 0.299F + c.G * 0.587F + c.B * 0.114F)
                Next
            Next
        End Using
        Dim porFila As Integer = anchoPuntos \ 8
        Dim datos(porFila * altoPuntos - 1) As Byte
        For y As Integer = 0 To altoPuntos - 1
            For x As Integer = 0 To anchoPuntos - 1
                Dim i As Integer = y * anchoPuntos + x
                Dim viejo As Single = gris(i)
                Dim negro As Boolean = viejo < 128.0F
                If negro Then datos(y * porFila + x \ 8) = datos(y * porFila + x \ 8) Or CByte(&H80 >> (x Mod 8))
                Dim err As Single = viejo - If(negro, 0.0F, 255.0F)
                ' Floyd–Steinberg.
                If x + 1 < anchoPuntos Then gris(i + 1) += err * 7 / 16
                If y + 1 < altoPuntos Then
                    If x > 0 Then gris(i + anchoPuntos - 1) += err * 3 / 16
                    gris(i + anchoPuntos) += err * 5 / 16
                    If x + 1 < anchoPuntos Then gris(i + anchoPuntos + 1) += err * 1 / 16
                End If
            Next
        Next
        Return datos
    End Function

End Module
