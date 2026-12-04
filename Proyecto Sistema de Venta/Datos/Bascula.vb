Imports System.Globalization

''' <summary>Lo que trae una etiqueta de báscula: el código del producto y el peso o el precio.</summary>
Public Class LecturaBascula
    ''' <summary>Código del producto en la báscula (PLU), con los ceros de la etiqueta.</summary>
    Public Codigo As String = ""
    ''' <summary>Kilos (si la báscula imprime el peso) o dinero (si imprime el precio).</summary>
    Public Valor As Decimal
    ''' <summary>True si Valor es el precio a cobrar; False si es el peso.</summary>
    Public EsPrecio As Boolean
End Class

''' <summary>
''' Etiquetas de báscula: código EAN-13 que empieza con 2 (uso interno de la tienda). La báscula
''' imprime "2", el código del producto, el peso en gramos o el precio en centavos (5 cifras) y
''' el dígito verificador. Por ejemplo, con 5 cifras de código: 2 0 00123 01500 C es el producto
''' 123 con 1.500 kg (o con 15.00 de precio). Se configura una vez para todas las cajas.
''' </summary>
Public Module Bascula

    Public Const ModoNinguno As String = ""
    Public Const ModoPeso As String = "peso"
    Public Const ModoPrecio As String = "precio"

    ''' <summary>Qué imprime la báscula: "" (no se usa), "peso" o "precio".</summary>
    Public Function Modo() As String
        Return Normalizar(Fiscal.LeerAjuste("bascula.modo", ""))
    End Function

    ''' <summary>Cuántas cifras del código son el producto (4, 5 o 6).</summary>
    Public Function DigitosProducto() As Integer
        Dim n As Integer
        If Integer.TryParse(Fiscal.LeerAjuste("bascula.digitos", "5"), n) AndAlso n >= 4 AndAlso n <= 6 Then Return n
        Return 5
    End Function

    ''' <summary>Guarda la configuración para todas las cajas. Solo un administrador.</summary>
    Public Sub Guardar(modo As String, digitosProducto As Integer)
        Seguridad.ExigirAdministrador("configurar la báscula")
        modo = Normalizar(modo)
        If digitosProducto < 4 OrElse digitosProducto > 6 Then Throw New ArgumentException("El código del producto en la etiqueta lleva 4, 5 o 6 cifras.")
        For Each par In New Dictionary(Of String, String) From {
                {"bascula.modo", modo}, {"bascula.digitos", digitosProducto.ToString(CultureInfo.InvariantCulture)}}
            BD.Ejecutar("INSERT INTO ajustes (clave, valor) VALUES (@c, @v) ON DUPLICATE KEY UPDATE valor = VALUES(valor)", "@c", par.Key, "@v", par.Value)
        Next
    End Sub

    Private Function Normalizar(modo As String) As String
        Select Case If(modo, "").Trim().ToLowerInvariant()
            Case ModoPeso : Return ModoPeso
            Case ModoPrecio : Return ModoPrecio
            Case Else : Return ModoNinguno
        End Select
    End Function

    ''' <summary>
    ''' Lee una etiqueta. Devuelve Nothing si no es de báscula (no tiene 13 cifras, no empieza con
    ''' 2, el dígito verificador no coincide o la báscula no está configurada).
    ''' </summary>
    Public Function Leer(texto As String, modo As String, digitosProducto As Integer) As LecturaBascula
        modo = Normalizar(modo)
        If modo = ModoNinguno OrElse digitosProducto < 4 OrElse digitosProducto > 6 Then Return Nothing
        Dim t As String = If(texto, "").Trim()
        If t.Length <> 13 OrElse t(0) <> "2"c OrElse Not t.All(Function(c) c >= "0"c AndAlso c <= "9"c) Then Return Nothing
        If Not VerificadorValido(t) Then Return Nothing
        ' Cifras 2 a 7 (6 en total): la marca de la báscula (si sobra lugar) y el código del producto.
        Dim codigo As String = t.Substring(7 - digitosProducto, digitosProducto)
        Dim valor As Integer = Integer.Parse(t.Substring(7, 5), CultureInfo.InvariantCulture)
        If valor = 0 Then Return Nothing
        Dim l As New LecturaBascula() With {.Codigo = codigo, .EsPrecio = (modo = ModoPrecio)}
        l.Valor = If(l.EsPrecio, valor / 100D, valor / 1000D)
        Return l
    End Function

    ''' <summary>
    ''' Producto de una etiqueta: el que tenga ese código (o código de barras, o uno de sus otros
    ''' códigos), con los ceros de la etiqueta o sin ellos ("00123" o "123"). Nothing si no hay.
    ''' </summary>
    Public Function Producto(codigo As String) As DataRow
        Dim p As DataRow = Catalogo.BuscarParaVender(codigo)
        Dim sinCeros As String = codigo.TrimStart("0"c)
        If p Is Nothing AndAlso sinCeros <> "" AndAlso sinCeros <> codigo Then p = Catalogo.BuscarParaVender(sinCeros)
        Return p
    End Function

    ''' <summary>Dígito verificador de un EAN-13 (las 12 primeras cifras con pesos 1 y 3).</summary>
    Public Function VerificadorValido(ean13 As String) As Boolean
        If ean13 Is Nothing OrElse ean13.Length <> 13 Then Return False
        Dim suma As Integer = 0
        For i As Integer = 0 To 11
            Dim d As Integer = AscW(ean13(i)) - AscW("0"c)
            suma += If(i Mod 2 = 0, d, d * 3)
        Next
        Return (10 - suma Mod 10) Mod 10 = AscW(ean13(12)) - AscW("0"c)
    End Function

    ''' <summary>
    ''' Cantidad que corresponde a una etiqueta con precio: el precio de la etiqueta entre el precio
    ''' por unidad, con 3 decimales. Nothing si el producto no tiene precio.
    ''' </summary>
    Public Function CantidadPorPrecio(importe As Decimal, precioUnitario As Decimal) As Decimal?
        If precioUnitario <= 0D OrElse importe <= 0D Then Return Nothing
        Dim c As Decimal = Math.Round(importe / precioUnitario, Cantidades.Decimales, MidpointRounding.AwayFromZero)
        If c <= 0D Then Return Nothing
        Return c
    End Function
End Module
