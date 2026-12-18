Imports System.Drawing
Imports System.Text.RegularExpressions
Imports System.Windows.Forms

''' <summary>Un problema que encontró el revisor en una pantalla.</summary>
Public Class ProblemaPantalla
    ''' <summary>Tipo de problema: texto cortado, se sale, encimados, sin nombre, contraste, tabulación, texto de relleno.</summary>
    Public Tipo As String = ""
    ''' <summary>Dónde: la cadena de controles desde la pantalla (sin números que cambien entre corridas).</summary>
    Public Donde As String = ""
    ''' <summary>Detalle con números (para leer, no para comparar).</summary>
    Public Detalle As String = ""

    ''' <summary>Clave estable para la lista de pendientes: no cambia de una corrida a otra.</summary>
    Public Function Clave(pantalla As String) As String
        Return pantalla & " | " & Tipo & " | " & Donde
    End Function
End Class

''' <summary>
''' Revisa el árbol de controles de una pantalla ya mostrada y lista lo que un usuario notaría:
''' texto cortado, controles que se salen o se tapan, campos sin nombre para el lector de pantalla,
''' contraste bajo, orden de tabulación que sube y textos de relleno ("Label1", "lorem").
''' </summary>
Public NotInheritable Class RevisorPantallas

    Private Sub New()
    End Sub

    Public Shared Function Revisar(raiz As Control) As List(Of ProblemaPantalla)
        Dim lista As New List(Of ProblemaPantalla)()
        Recorrer(raiz, raiz, lista)
        ' Un mismo problema en el mismo lugar se cuenta una vez.
        Return lista.GroupBy(Function(p) p.Tipo & "|" & p.Donde).Select(Function(g) g.First()).ToList()
    End Function

    Private Shared Sub Recorrer(raiz As Control, c As Control, lista As List(Of ProblemaPantalla))
        If Not c.Visible Then Return
        If c IsNot raiz Then
            RevisarTextoCortado(raiz, c, lista)
            RevisarDentroDelContenedor(raiz, c, lista)
            RevisarNombreAccesible(raiz, c, lista)
            RevisarContraste(raiz, c, lista)
            RevisarRelleno(raiz, c, lista)
            RevisarColumnas(raiz, c, lista)
        End If
        RevisarEncimados(raiz, c, lista)
        RevisarTabulacion(raiz, c, lista)
        For Each h As Control In c.Controls
            Recorrer(raiz, h, lista)
        Next
    End Sub

    ' ------------------------------------------------------------------ dónde

    ''' <summary>Nombre corto y estable de un control: su Name, o su tipo y su texto sin números.</summary>
    Public Shared Function Nombre(c As Control) As String
        If Not String.IsNullOrEmpty(c.Name) Then Return c.Name
        Dim texto As String = SinNumeros(If(c.Text, "")).Trim()
        If texto.Length > 30 Then texto = texto.Substring(0, 30)
        Return c.GetType().Name & If(texto = "", "", "«" & texto & "»")
    End Function

    Public Shared Function Ruta(raiz As Control, c As Control) As String
        Dim partes As New List(Of String)()
        Dim x As Control = c
        While x IsNot Nothing AndAlso x IsNot raiz
            ' Los contenedores sin nombre ni texto no ayudan a encontrar el control: se saltan.
            Dim n As String = Nombre(x)
            If x Is c OrElse Not String.IsNullOrEmpty(x.Name) OrElse n.Contains("«") Then partes.Insert(0, n)
            x = x.Parent
        End While
        Return String.Join(" > ", partes)
    End Function

    Public Shared Function SinNumeros(texto As String) As String
        Return Regex.Replace(Regex.Replace(texto, "[0-9]+([.,][0-9]+)*", "#"), "\s+", " ")
    End Function

    Private Shared Sub Agregar(lista As List(Of ProblemaPantalla), tipo As String, raiz As Control, c As Control, detalle As String)
        lista.Add(New ProblemaPantalla() With {.Tipo = tipo, .Donde = Ruta(raiz, c), .Detalle = detalle})
    End Sub

    ' ------------------------------------------------------------------ texto cortado

    ''' <summary>
    ''' En una tabla, el título de cada columna visible tiene que leerse entero: una columna más angosta
    ''' que su título («Descripció», «Cate») es una tabla con demasiadas columnas para ese ancho.
    ''' </summary>
    Private Shared Sub RevisarColumnas(raiz As Control, c As Control, lista As List(Of ProblemaPantalla))
        Dim g As DataGridView = TryCast(c, DataGridView)
        If g Is Nothing OrElse Not g.ColumnHeadersVisible Then Return
        Dim letra As Font = If(g.ColumnHeadersDefaultCellStyle.Font, g.Font)
        For Each col As DataGridViewColumn In g.Columns
            If Not col.Visible OrElse String.IsNullOrWhiteSpace(col.HeaderText) Then Continue For
            Dim estilo As DataGridViewCellStyle = col.HeaderCell.InheritedStyle
            Dim relleno As Integer = If(estilo Is Nothing, 0, estilo.Padding.Horizontal)
            Dim ajuste As Boolean = estilo IsNot Nothing AndAlso estilo.WrapMode = DataGridViewTriState.True
            Dim disponible As Integer = col.Width - relleno - 4 - If(col.SortMode = DataGridViewColumnSortMode.NotSortable, 0, CInt(12 * g.DeviceDpi / 96.0))
            Dim palabras As String() = col.HeaderText.Split({" "c}, StringSplitOptions.RemoveEmptyEntries)
            ' Con ajuste de línea alcanza con que entre la palabra más larga; sin ajuste, el título entero.
            Dim necesita As Integer = If(ajuste, palabras.Select(Function(p) TextRenderer.MeasureText(p, letra).Width).DefaultIfEmpty(0).Max(),
                                         TextRenderer.MeasureText(col.HeaderText, letra).Width)
            If necesita > disponible Then
                lista.Add(New ProblemaPantalla() With {.Tipo = "texto cortado", .Donde = Ruta(raiz, g) & " > columna «" & SinNumeros(col.HeaderText) & "»",
                                                       .Detalle = "el título necesita " & necesita & " px y la columna deja " & disponible & " px"})
            End If
        Next
    End Sub

    Private Shared Sub RevisarTextoCortado(raiz As Control, c As Control, lista As List(Of ProblemaPantalla))
        Dim texto As String = If(c.Text, "")
        If texto.Trim() = "" Then Return
        If c.Width <= 0 OrElse c.Height <= 0 Then Return
        If TypeOf c Is TextBoxBase OrElse TypeOf c Is ComboBox OrElse TypeOf c Is NumericUpDown OrElse TypeOf c Is DateTimePicker Then Return
        If TypeOf c Is Form OrElse TypeOf c Is Panel OrElse TypeOf c Is DataGridView OrElse TypeOf c Is TabControl Then Return

        Dim l As Label = TryCast(c, Label)
        Dim b As ButtonBase = TryCast(c, ButtonBase)
        If l Is Nothing AndAlso b Is Nothing AndAlso Not TypeOf c Is GroupBox Then Return

        Dim disponible As Size = c.ClientSize
        Dim relleno As Padding = c.Padding
        Dim ancho As Integer = disponible.Width - relleno.Horizontal
        Dim alto As Integer = disponible.Height - relleno.Vertical

        If TypeOf c Is GroupBox Then
            Dim w As Integer = TextRenderer.MeasureText(texto, c.Font).Width
            If w > c.Width - 12 Then Agregar(lista, "texto cortado", raiz, c, "título de " & w & " px en un grupo de " & c.Width & " px")
            Return
        End If

        If b IsNot Nothing Then
            ' Lo que ocupa la imagen al lado del texto.
            If b.Image IsNot Nothing AndAlso (b.TextImageRelation = TextImageRelation.ImageBeforeText OrElse b.TextImageRelation = TextImageRelation.TextBeforeImage) Then
                ancho -= b.Image.Width + 4
            End If
            If TypeOf c Is CheckBox OrElse TypeOf c Is RadioButton Then ancho -= 18
            ancho -= 6 ' borde y margen interno del botón
        End If
        If ancho <= 0 Then
            Agregar(lista, "texto cortado", raiz, c, "no queda lugar para el texto (" & c.Width & " px)")
            Return
        End If

        If l IsNot Nothing AndAlso l.AutoSize Then
            ' Una etiqueta que crece sola no se corta, pero se puede salir de su contenedor (lo ve RevisarDentroDelContenedor).
            Return
        End If
        If b IsNot Nothing AndAlso TypeOf b Is Button AndAlso Not b.AutoSize AndAlso Not texto.Contains(vbLf) Then
            ' Los botones del tema se dibujan en un solo renglón (con «…» si no entra).
            Dim w As Integer = TextRenderer.MeasureText(texto, c.Font).Width
            If w > ancho + 2 Then
                Agregar(lista, "texto cortado", raiz, c, "el texto necesita " & w & " px en un renglón y el botón deja " & ancho & " px")
            End If
            Return
        End If
        If b IsNot Nothing AndAlso b.AutoSize AndAlso b.MaximumSize.IsEmpty Then
            ' Igual una casilla o un botón de tamaño automático sin tope: Windows Forms lo hace del tamaño
            ' del texto con su escala real, que esta medida aproximada (casilla de 18 px) no conoce.
            Return
        End If

        Dim flags As TextFormatFlags = TextFormatFlags.WordBreak Or TextFormatFlags.TextBoxControl
        If l IsNot Nothing AndAlso l.UseMnemonic Then flags = flags Or TextFormatFlags.HidePrefix
        Dim medida As Size = TextRenderer.MeasureText(texto, c.Font, New Size(ancho, Integer.MaxValue), flags)
        ' Una palabra sola más ancha que el control también se corta.
        Dim palabraMasLarga As Integer = texto.Split({" "c, ControlChars.Lf, ControlChars.Cr}, StringSplitOptions.RemoveEmptyEntries).
            Select(Function(p) TextRenderer.MeasureText(p, c.Font).Width).DefaultIfEmpty(0).Max()
        If medida.Height > alto + 2 OrElse palabraMasLarga > ancho + 2 Then
            Dim conPuntos As Boolean = l IsNot Nothing AndAlso l.AutoEllipsis
            Agregar(lista, If(conPuntos, "texto con puntos suspensivos", "texto cortado"), raiz, c,
                    "necesita " & medida.Width & "×" & medida.Height & " px y tiene " & ancho & "×" & alto & " px")
        End If
    End Sub

    ' ------------------------------------------------------------------ dentro del contenedor

    Private Shared Sub RevisarDentroDelContenedor(raiz As Control, c As Control, lista As List(Of ProblemaPantalla))
        Dim p As Control = c.Parent
        If p Is Nothing Then Return
        Dim desplazable As ScrollableControl = TryCast(p, ScrollableControl)
        If desplazable IsNot Nothing AndAlso desplazable.AutoScroll Then Return
        If TypeOf p Is DataGridView OrElse TypeOf p Is UpDownBase OrElse TypeOf p Is ComboBox OrElse TypeOf p Is TabControl Then Return
        If c.Dock = DockStyle.Fill Then Return
        Dim area As Rectangle = p.ClientRectangle
        Dim r As Rectangle = c.Bounds
        Dim sobra As Integer = Math.Max(Math.Max(area.Left - r.Left, r.Right - area.Right), Math.Max(area.Top - r.Top, r.Bottom - area.Bottom))
        If sobra > 2 Then
            Agregar(lista, "se sale del contenedor", raiz, c, "se sale " & sobra & " px de " & Nombre(p) & " (está en " & r.X & "," & r.Y & " " & r.Width & "×" & r.Height & ", el área mide " & area.Width & "×" & area.Height & ")")
        End If
    End Sub

    ' ------------------------------------------------------------------ encimados

    Private Shared Function EsContenido(c As Control) As Boolean
        If Not c.Visible OrElse c.Width <= 0 OrElse c.Height <= 0 Then Return False
        If c.Dock = DockStyle.Fill Then Return False
        Return TypeOf c Is Label OrElse TypeOf c Is ButtonBase OrElse TypeOf c Is TextBoxBase OrElse TypeOf c Is ComboBox OrElse
               TypeOf c Is NumericUpDown OrElse TypeOf c Is DateTimePicker OrElse TypeOf c Is DataGridView OrElse TypeOf c Is ListBox
    End Function

    Private Shared Sub RevisarEncimados(raiz As Control, contenedor As Control, lista As List(Of ProblemaPantalla))
        Dim hijos As List(Of Control) = contenedor.Controls.Cast(Of Control)().Where(AddressOf EsContenido).ToList()
        For i As Integer = 0 To hijos.Count - 1
            For j As Integer = i + 1 To hijos.Count - 1
                Dim cruce As Rectangle = Rectangle.Intersect(hijos(i).Bounds, hijos(j).Bounds)
                If cruce.Width > 3 AndAlso cruce.Height > 3 Then
                    Agregar(lista, "encimados", raiz, hijos(j), "tapa a " & Nombre(hijos(i)) & " en " & cruce.Width & "×" & cruce.Height & " px")
                End If
            Next
        Next
    End Sub

    ' ------------------------------------------------------------------ nombre accesible

    Private Shared Sub RevisarNombreAccesible(raiz As Control, c As Control, lista As List(Of ProblemaPantalla))
        Dim esCampo As Boolean = TypeOf c Is TextBoxBase OrElse TypeOf c Is ComboBox OrElse TypeOf c Is NumericUpDown OrElse
                                 TypeOf c Is DateTimePicker OrElse TypeOf c Is DataGridView OrElse TypeOf c Is ListBox
        If Not esCampo Then Return
        If TypeOf c.Parent Is UpDownBase OrElse TypeOf c.Parent Is DataGridView Then Return
        If String.IsNullOrWhiteSpace(c.AccessibleName) Then
            Agregar(lista, "campo sin nombre accesible", raiz, c, "el lector de pantalla no sabe qué es este campo")
        End If
    End Sub

    ' ------------------------------------------------------------------ contraste

    Private Shared Function Lineal(v As Integer) As Double
        Dim s As Double = v / 255.0
        Return If(s <= 0.03928, s / 12.92, Math.Pow((s + 0.055) / 1.055, 2.4))
    End Function

    Public Shared Function Luminancia(c As Color) As Double
        Return 0.2126 * Lineal(c.R) + 0.7152 * Lineal(c.G) + 0.0722 * Lineal(c.B)
    End Function

    Public Shared Function Contraste(a As Color, b As Color) As Double
        Dim la As Double = Luminancia(a), lb As Double = Luminancia(b)
        Return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05)
    End Function

    ''' <summary>El color de fondo que se ve detrás del control (sube mientras el fondo sea transparente).</summary>
    Public Shared Function FondoVisible(c As Control) As Color
        Dim x As Control = c
        While x IsNot Nothing
            Dim f As Color = x.BackColor
            If f.A = 255 Then Return f
            x = x.Parent
        End While
        Return SystemColors.Control
    End Function

    Private Shared Function Minimo(f As Font) As Double
        ' WCAG: texto grande (18 pt, o 14 pt en negrita) pide 3:1; el resto, 4,5:1.
        Return If(f.SizeInPoints >= 18.0F OrElse (f.Bold AndAlso f.SizeInPoints >= 14.0F), 3.0, 4.5)
    End Function

    Private Shared Sub RevisarContraste(raiz As Control, c As Control, lista As List(Of ProblemaPantalla))
        If Not c.Enabled Then Return
        Dim g As DataGridView = TryCast(c, DataGridView)
        If g IsNot Nothing Then
            RevisarPar(lista, raiz, c, "celdas", g.DefaultCellStyle.ForeColor, If(g.DefaultCellStyle.BackColor.A = 255, g.DefaultCellStyle.BackColor, g.BackgroundColor), g.Font)
            If g.ColumnHeadersVisible AndAlso Not g.EnableHeadersVisualStyles Then
                RevisarPar(lista, raiz, c, "encabezados", g.ColumnHeadersDefaultCellStyle.ForeColor, g.ColumnHeadersDefaultCellStyle.BackColor, g.Font)
            End If
            If g.AlternatingRowsDefaultCellStyle.BackColor.A = 255 Then
                Dim frente As Color = If(g.AlternatingRowsDefaultCellStyle.ForeColor.A = 255, g.AlternatingRowsDefaultCellStyle.ForeColor, g.DefaultCellStyle.ForeColor)
                RevisarPar(lista, raiz, c, "filas alternas", frente, g.AlternatingRowsDefaultCellStyle.BackColor, g.Font)
            End If
            Return
        End If
        If String.IsNullOrWhiteSpace(c.Text) Then Return
        Dim textual As Boolean = TypeOf c Is Label OrElse TypeOf c Is ButtonBase OrElse TypeOf c Is TextBoxBase OrElse TypeOf c Is GroupBox
        If Not textual Then Return
        Dim ll As LinkLabel = TryCast(c, LinkLabel)
        Dim frenteTexto As Color = If(ll IsNot Nothing, ll.LinkColor, c.ForeColor)
        RevisarPar(lista, raiz, c, "", frenteTexto, FondoVisible(c), c.Font)
    End Sub

    Private Shared Sub RevisarPar(lista As List(Of ProblemaPantalla), raiz As Control, c As Control, parte As String, frente As Color, fondo As Color, letra As Font)
        If frente.A < 255 OrElse fondo.A < 255 Then Return
        Dim r As Double = Contraste(frente, fondo)
        If r < Minimo(letra) Then
            lista.Add(New ProblemaPantalla() With {
                .Tipo = "contraste bajo" & If(parte = "", "", " (" & parte & ")"),
                .Donde = Ruta(raiz, c),
                .Detalle = r.ToString("0.00") & ":1, pide " & Minimo(letra).ToString("0.0") & ":1 (" & ColorTexto(frente) & " sobre " & ColorTexto(fondo) & ")"})
        End If
    End Sub

    Private Shared Function ColorTexto(c As Color) As String
        Return "#" & c.R.ToString("X2") & c.G.ToString("X2") & c.B.ToString("X2")
    End Function

    ' ------------------------------------------------------------------ tabulación

    Private Shared Function Enfocable(c As Control) As Boolean
        If Not c.Visible OrElse Not c.Enabled OrElse Not c.TabStop Then Return False
        Return TypeOf c Is ButtonBase OrElse TypeOf c Is TextBoxBase OrElse TypeOf c Is ComboBox OrElse TypeOf c Is NumericUpDown OrElse
               TypeOf c Is DateTimePicker OrElse TypeOf c Is DataGridView OrElse TypeOf c Is ListBox
    End Function

    Private Shared Sub RevisarTabulacion(raiz As Control, contenedor As Control, lista As List(Of ProblemaPantalla))
        If TypeOf contenedor Is FlowLayoutPanel OrElse TypeOf contenedor Is TableLayoutPanel Then Return ' el orden lo da la colocación
        Dim enOrden As List(Of Control) = contenedor.Controls.Cast(Of Control)().Where(AddressOf Enfocable).OrderBy(Function(x) x.TabIndex).ToList()
        For i As Integer = 1 To enOrden.Count - 1
            Dim a As Control = enOrden(i - 1), b As Control = enOrden(i)
            ' Sube de fila: el siguiente con Tab está claramente más arriba que el anterior.
            If b.Bottom <= a.Top Then
                Agregar(lista, "tabulación sube", raiz, b, "después de " & Nombre(a) & " el Tab va más arriba")
                Return
            End If
        Next
    End Sub

    ' ------------------------------------------------------------------ texto de relleno

    Private Shared ReadOnly Relleno As New Regex("^(?i:label|button|textbox|checkbox|radiobutton|groupbox|combobox)[0-9]+$|(?i:lorem|ipsum)|\bTODO\b|\bFIXME\b")

    Private Shared Sub RevisarRelleno(raiz As Control, c As Control, lista As List(Of ProblemaPantalla))
        Dim t As String = If(c.Text, "").Trim()
        If t <> "" AndAlso Relleno.IsMatch(t) Then Agregar(lista, "texto de relleno", raiz, c, "dice «" & t & "»")
    End Sub

End Class
