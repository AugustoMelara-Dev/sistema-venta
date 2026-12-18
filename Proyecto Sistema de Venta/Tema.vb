Imports System.Drawing.Drawing2D
Imports System.Drawing.Text
Imports System.Reflection

''' <summary>
''' Aspecto visual de todo el sistema: colores, botones redondeados, tarjetas, tablas e iconos.
''' Cada pantalla define su distribución en el diseñador; aquí se le da el acabado al mostrarla
''' (Tema.Aplicar). Para cambiar un color en todo el programa basta cambiarlo aquí.
''' </summary>
Public NotInheritable Class Tema

    Private Sub New()
    End Sub

    ' ------------------------------------------------------------------ Colores
    Public Shared ReadOnly Property Fondo As Color
        Get
            Return If(AltoContraste, SystemColors.Window, Color.FromArgb(244, 244, 245))
        End Get
    End Property
    Public Shared ReadOnly Property Tarjeta As Color
        Get
            Return If(AltoContraste, SystemColors.Window, Color.White)
        End Get
    End Property
    Public Shared ReadOnly Property Texto As Color
        Get
            Return If(AltoContraste, SystemColors.WindowText, Color.FromArgb(24, 24, 27))
        End Get
    End Property
    Public Shared ReadOnly Property Tenue As Color       ' 5,6:1 sobre el fondo (WCAG AA)
        Get
            Return If(AltoContraste, SystemColors.WindowText, Color.FromArgb(82, 82, 91))
        End Get
    End Property
    Public Shared ReadOnly Property Borde As Color
        Get
            Return If(AltoContraste, SystemColors.WindowFrame, Color.FromArgb(228, 228, 231))
        End Get
    End Property
    Public Shared ReadOnly Property Acento As Color
        Get
            Return If(AltoContraste, SystemColors.Highlight, Color.FromArgb(14, 116, 144))
        End Get
    End Property
    Public Shared ReadOnly Property Exito As Color       ' 5:1 sobre blanco, también como texto
        Get
            Return If(AltoContraste, SystemColors.WindowText, Color.FromArgb(21, 128, 61))
        End Get
    End Property
    Public Shared ReadOnly Property Peligro As Color
        Get
            Return If(AltoContraste, SystemColors.WindowText, Color.FromArgb(220, 38, 38))
        End Get
    End Property
    Public Shared ReadOnly Property Lateral As Color
        Get
            Return If(AltoContraste, SystemColors.Window, Color.FromArgb(11, 11, 13))   ' negro de la marca
        End Get
    End Property
    Public Shared ReadOnly Property FilaAgotada As Color
        Get
            Return If(AltoContraste, SystemColors.Window, Color.FromArgb(254, 226, 226))
        End Get
    End Property
    Public Shared ReadOnly Property FilaBaja As Color
        Get
            Return If(AltoContraste, SystemColors.Window, Color.FromArgb(254, 243, 199))
        End Get
    End Property

    ' ------------------------------------------------------------------ Logo (marca/icono.svg)

    ' Cuadros de 5 unidades sobre una cuadrícula de 6, en un icono de 128 (columna, fila desde el 25).
    Private Const LogoEsquinas As String = "0,0 0,1 0,2 0,10 0,11 0,12 1,0 1,12 2,0 2,12 10,0 10,12 11,0 11,12 12,0 12,1 12,2 12,10 12,11 12,12"
    Private Const LogoBarras As String = "2,3 2,4 2,5 2,6 2,7 2,8 2,9 3,3 3,4 3,5 3,6 3,7 3,8 3,9 5,3 5,4 5,8 5,9 7,3 7,4 7,8 7,9 9,3 9,4 9,5 9,6 9,7 9,8 9,9 10,3 10,4 10,5 10,6 10,7 10,8 10,9"
    Private Const LogoEscaner As String = "5,5 5,7 6,6 7,5 7,7"

    ''' <summary>El logo de Sistema de Venta (el lector con la equis cian) en un cuadrado de <paramref name="lado"/> px.</summary>
    Public Shared Function Logo(lado As Integer) As Bitmap
        Dim bmp As New Bitmap(lado, lado, Imaging.PixelFormat.Format32bppArgb)
        Dim k As Single = lado / 128.0F
        Using g As Graphics = Graphics.FromImage(bmp)
            g.Clear(Color.Transparent)
            g.SmoothingMode = SmoothingMode.AntiAlias
            Using ruta As GraphicsPath = Redondeado(New RectangleF(1 * k, 1 * k, 126 * k, 126 * k), 28 * k)
                Using br As New SolidBrush(Color.FromArgb(11, 11, 13))
                    g.FillPath(br, ruta)
                End Using
                Using pl As New Pen(Color.FromArgb(39, 39, 42), Math.Max(1.0F, 1.5F * k))
                    g.DrawPath(pl, ruta)
                End Using
            End Using
            g.SmoothingMode = SmoothingMode.None
            g.PixelOffsetMode = PixelOffsetMode.Half
            For Each capa As (Cuadros As String, Tinta As Color) In {(LogoEsquinas, Color.FromArgb(82, 82, 91)),
                                                                      (LogoBarras, Color.FromArgb(212, 212, 216)),
                                                                      (LogoEscaner, Color.FromArgb(30, 200, 240))}
                Using br As New SolidBrush(capa.Tinta)
                    For Each par As String In capa.Cuadros.Split(" "c)
                        Dim xy() As String = par.Split(","c)
                        g.FillRectangle(br, (25 + 6 * CInt(xy(0))) * k, (25 + 6 * CInt(xy(1))) * k, 5 * k, 5 * k)
                    Next
                End Using
            Next
        End Using
        Return bmp
    End Function

    ' ------------------------------------------------------------------ Iconos (fuente de iconos de Windows)
    Public Const IcoVentas As Integer = &HE7BF
    Public Const IcoProductos As Integer = &HE7B8
    Public Const IcoClientes As Integer = &HE716
    Public Const IcoCategorias As Integer = &HE8EC
    Public Const IcoUsuarios As Integer = &HE77B
    Public Const IcoLista As Integer = &HE8FD
    Public Const IcoCelular As Integer = &HE8EA
    Public Const IcoReportes As Integer = &HE9D2
    Public Const IcoAjustes As Integer = &HE713
    Public Const IcoSalir As Integer = &HE7E8
    Public Const IcoBuscar As Integer = &HE721
    Public Const IcoAgregar As Integer = &HE710
    Public Const IcoGuardar As Integer = &HE74E
    Public Const IcoEditar As Integer = &HE70F
    Public Const IcoEliminar As Integer = &HE74D
    Public Const IcoImprimir As Integer = &HE749
    Public Const IcoVer As Integer = &HE7B3
    Public Const IcoLimpiar As Integer = &HE72C
    Public Const IcoExportar As Integer = &HE896
    Public Const IcoCopiar As Integer = &HE8C8
    Public Const IcoCobrar As Integer = &HE8C7
    Public Const IcoInicio As Integer = &HE80F
    Public Const IcoCaja As Integer = &HE825
    Public Const IcoActualizar As Integer = &HE72C
    Public Const IcoHistorial As Integer = &HE81C
    Public Const IcoQuitar As Integer = &HE738
    Public Const IcoAnular As Integer = &HE711
    Public Const IcoCandado As Integer = &HE72E
    Public Const IcoCompras As Integer = &HE719
    ''' <summary>Mosaico (las mesas del restaurante).</summary>
    Public Const IcoMesas As Integer = &HE80A

    Private Shared ReadOnly _preparados As New HashSet(Of Control)()

    ''' <summary>Dibuja un icono de la fuente "Segoe MDL2 Assets" como imagen.</summary>
    Public Shared Function Icono(glifo As Integer, lado As Integer, color As Color) As Bitmap
        Dim bmp As New Bitmap(lado, lado)
        Using g As Graphics = Graphics.FromImage(bmp)
            g.TextRenderingHint = TextRenderingHint.AntiAlias
            Using f As New Font("Segoe MDL2 Assets", lado * 0.72F, FontStyle.Regular, GraphicsUnit.Pixel)
                Using b As New SolidBrush(color)
                    Using sf As New StringFormat(StringFormat.GenericTypographic)
                        sf.Alignment = StringAlignment.Center
                        sf.LineAlignment = StringAlignment.Center
                        g.DrawString(ChrW(glifo), f, b, New RectangleF(0, 0, lado, lado), sf)
                    End Using
                End Using
            End Using
        End Using
        Return bmp
    End Function

    ''' <summary>Pone un icono a la izquierda del texto de un botón, del color de su texto.</summary>
    Public Shared Sub PonerIcono(boton As Button, glifo As Integer)
        Dim lado As Integer = CInt(Math.Round(16 * boton.DeviceDpi / 96.0))
        Dim anterior As Image = boton.Image
        boton.Image = Icono(glifo, lado, boton.ForeColor)
        If anterior IsNot Nothing Then anterior.Dispose()
    End Sub

    ' ------------------------------------------------------------------ Aplicar a una pantalla

    ''' <summary>
    ''' True cuando Windows está en modo de alto contraste: entonces se usan los colores del sistema
    ''' en lugar de los del tema. Para probarlo sin cambiar Windows: variable de entorno SISTEMAVENTA_ALTO_CONTRASTE=1.
    ''' </summary>
    Public Shared ReadOnly Property AltoContraste As Boolean
        Get
            Return SystemInformation.HighContrast OrElse Environment.GetEnvironmentVariable("SISTEMAVENTA_ALTO_CONTRASTE") = "1"
        End Get
    End Property

    ''' <summary>Da el acabado a una pantalla y a todo lo que contiene. Se puede llamar más de una vez.</summary>
    Private Shared _icono As Icon

    ''' <summary>Ícono de la aplicación (el mismo del .exe), para todas las ventanas.</summary>
    Public Shared ReadOnly Property IconoApp As Icon
        Get
            If _icono Is Nothing Then
                Try
                    _icono = Icon.ExtractAssociatedIcon(Application.ExecutablePath)
                Catch ex As Exception
                    _icono = Nothing
                End Try
            End If
            Return _icono
        End Get
    End Property

    Public Shared Sub Aplicar(raiz As Control)
        If TypeOf raiz Is Form AndAlso IconoApp IsNot Nothing Then DirectCast(raiz, Form).Icon = IconoApp
        If AltoContraste AndAlso TypeOf raiz Is Form Then ColoresDelSistema(raiz)
        ' Al mostrarse, la ventana ya tiene su tamaño y escala finales: se nombran los campos que quedaron sin nombre.
        If TypeOf raiz Is Form Then
            Dim f As Form = DirectCast(raiz, Form)
            RemoveHandler f.Shown, AddressOf NombrarAlMostrar
            AddHandler f.Shown, AddressOf NombrarAlMostrar
            ' Las pantallas van dentro de la ventana principal (sin Shown) y se reacomodan al cambiar de tamaño.
            RemoveHandler f.VisibleChanged, AddressOf NombrarAlMostrar
            AddHandler f.VisibleChanged, AddressOf NombrarAlMostrar
            RemoveHandler f.SizeChanged, AddressOf NombrarAlMostrar
            AddHandler f.SizeChanged, AddressOf NombrarAlMostrar
        End If
        For Each c As Control In raiz.Controls
            If AltoContraste Then ColoresDelSistema(c)
            If TypeOf c Is Button Then
                PrepararBoton(DirectCast(c, Button))
            ElseIf TypeOf c Is DataGridView Then
                Grilla(DirectCast(c, DataGridView))
            ElseIf TypeOf c Is Panel AndAlso Convert.ToString(c.Tag) = "tarjeta" Then
                PrepararTarjeta(DirectCast(c, Panel))
            End If
            NombrarAccesible(c)
            If c.HasChildren Then Aplicar(c)
        Next
    End Sub

    ' ------------------------------------------------------------------ Accesibilidad

    Private Shared Sub NombrarAlMostrar(sender As Object, e As EventArgs)
        Dim c As Control = DirectCast(sender, Control)
        If c.Visible Then NombrarTodo(c)
    End Sub

    Private Shared Sub NombrarTodo(raiz As Control)
        OrdenarTabulacion(raiz)
        AjustarEtiquetas(raiz)
        For Each c As Control In raiz.Controls
            NombrarAccesible(c)
            If c.HasChildren Then NombrarTodo(c)
        Next
    End Sub

    ''' <summary>
    ''' Con escalado (125 %, 150 %) la caja de una etiqueta fija puede quedar más alta o más ancha que su texto
    ''' y pisar el campo de abajo o salirse del contenedor. Se achica la caja, nunca el texto: solo si sigue cabiendo.
    ''' </summary>
    Friend Shared Sub AjustarEtiquetas(contenedor As Control)
        If TypeOf contenedor Is FlowLayoutPanel OrElse TypeOf contenedor Is TableLayoutPanel Then Return
        Dim hermanos As List(Of Control) = contenedor.Controls.Cast(Of Control)().Where(Function(x) x.Visible).ToList()
        CrecerSiHayLugar(contenedor, hermanos)
        For Each lbl As Label In hermanos.OfType(Of Label)().ToList()
            If lbl.AutoSize OrElse lbl.Dock <> DockStyle.None OrElse lbl.Text.Trim() = "" Then Continue For
            ' Más ancha que el contenedor: se recorta al borde si el texto entra igual.
            Dim borde As Integer = contenedor.ClientSize.Width - contenedor.Padding.Right
            If lbl.Right > borde AndAlso lbl.Left < borde Then
                Dim ancho As Integer = borde - lbl.Left - 2
                If TextRenderer.MeasureText(lbl.Text, lbl.Font).Width + lbl.Padding.Horizontal + 4 <= ancho Then lbl.Width = ancho
            End If
            ' Pisa lo que tiene a la derecha en la misma fila: se acorta si el texto entra igual.
            Dim derecha As Control = hermanos.Where(Function(x) x IsNot lbl AndAlso x.Left > lbl.Left AndAlso x.Left < lbl.Right AndAlso
                                                        x.Top < lbl.Bottom AndAlso x.Bottom > lbl.Top AndAlso
                                                        (x.Top >= lbl.Top - 4 OrElse TypeOf x IsNot Label)).
                                          OrderBy(Function(x) x.Left).FirstOrDefault()
            If derecha IsNot Nothing Then
                Dim ancho As Integer = derecha.Left - lbl.Left - 2
                If ancho > 0 AndAlso TextRenderer.MeasureText(lbl.Text, lbl.Font).Width + lbl.Padding.Horizontal + 4 <= ancho Then lbl.Width = ancho
            End If
            ' Pisa el campo que tiene debajo: se baja el borde inferior si el texto entra igual.
            Dim debajo As Control = hermanos.Where(Function(x) x IsNot lbl AndAlso Not TypeOf x Is Label AndAlso
                                                       x.Top > lbl.Top AndAlso x.Top < lbl.Bottom AndAlso
                                                       x.Left < lbl.Right AndAlso x.Right > lbl.Left).
                                         OrderBy(Function(x) x.Top).FirstOrDefault()
            If debajo IsNot Nothing Then
                Dim alto As Integer = debajo.Top - lbl.Top - 1
                If alto > 0 AndAlso lbl.GetPreferredSize(New Size(lbl.Width, 0)).Height <= alto Then lbl.Height = alto
            End If
        Next
        SubirEtiquetasPisadas(contenedor, hermanos)
    End Sub

    ''' <summary>
    ''' Con otra escala (125 %) la etiqueta crece y el campo de abajo la pisa unos píxeles: si arriba
    ''' está libre, la etiqueta sube lo justo (sirve también para las de tamaño automático).
    ''' </summary>
    Private Shared Sub SubirEtiquetasPisadas(contenedor As Control, hermanos As List(Of Control))
        For Each lbl As Label In hermanos.OfType(Of Label)().ToList()
            If lbl.Dock <> DockStyle.None OrElse lbl.Text.Trim() = "" Then Continue For
            Dim etiqueta As Label = lbl
            Dim debajo As Control = hermanos.Where(Function(x) x IsNot etiqueta AndAlso Not TypeOf x Is Label AndAlso
                                                       x.Top > etiqueta.Top AndAlso x.Top < etiqueta.Bottom AndAlso
                                                       x.Left < etiqueta.Right AndAlso x.Right > etiqueta.Left).
                                         OrderBy(Function(x) x.Top).FirstOrDefault()
            If debajo Is Nothing Then Continue For
            Dim sube As Integer = lbl.Bottom - debajo.Top + 1
            If sube > lbl.Height \ 2 OrElse lbl.Top - sube < 0 Then Continue For
            Dim nuevo As New Rectangle(lbl.Left, lbl.Top - sube, lbl.Width, lbl.Height)
            If hermanos.Any(Function(x) x IsNot etiqueta AndAlso x IsNot debajo AndAlso x.Bounds.IntersectsWith(nuevo) AndAlso
                                        Not x.Bounds.IntersectsWith(etiqueta.Bounds)) Then Continue For
            lbl.Top -= sube
        Next
    End Sub
    ''' <summary>
    ''' Una etiqueta o casilla de tamaño fijo cuyo texto necesita otra línea crece hacia abajo,
    ''' pero solo si ese lugar está libre dentro del contenedor (no empuja ni tapa a nadie).
    ''' </summary>
    Private Shared Sub CrecerSiHayLugar(contenedor As Control, hermanos As List(Of Control))
        For Each c As Control In hermanos
            If c.AutoSize OrElse c.Dock <> DockStyle.None OrElse c.Text.Trim() = "" Then Continue For
            If Not (TypeOf c Is Label OrElse TypeOf c Is CheckBox OrElse TypeOf c Is RadioButton) Then Continue For
            Dim ancho As Integer = c.ClientSize.Width - c.Padding.Horizontal - If(TypeOf c Is Label, 0, CInt(20 * c.DeviceDpi / 96.0))
            If ancho <= 0 Then Continue For
            Dim flags As TextFormatFlags = TextFormatFlags.WordBreak Or TextFormatFlags.TextBoxControl Or TextFormatFlags.NoPrefix
            Dim necesita As Integer = TextRenderer.MeasureText(c.Text, c.Font, New Size(ancho, Integer.MaxValue), flags).Height + c.Padding.Vertical + 4
            If necesita <= c.Height Then Continue For
            Dim nuevo As New Rectangle(c.Left, c.Top, c.Width, necesita)
            If nuevo.Bottom > contenedor.ClientSize.Height Then Continue For
            Dim otro As Control = c
            If hermanos.Any(Function(x) x IsNot otro AndAlso x.Bounds.IntersectsWith(nuevo) AndAlso Not x.Bounds.IntersectsWith(otro.Bounds)) Then Continue For
            c.Height = necesita
        Next
    End Sub
    Private Shared Function Enfocable(c As Control) As Boolean
        If Not c.Visible OrElse Not c.Enabled OrElse Not c.TabStop Then Return False
        Return TypeOf c Is ButtonBase OrElse TypeOf c Is TextBoxBase OrElse TypeOf c Is ComboBox OrElse TypeOf c Is NumericUpDown OrElse
               TypeOf c Is DateTimePicker OrElse TypeOf c Is DataGridView OrElse TypeOf c Is ListBox
    End Function

    ''' <summary>
    ''' Si en un contenedor el Tab salta hacia arriba (porque el código movió controles después del diseñador),
    ''' le da el orden de lectura: de arriba abajo y, en la misma fila, de izquierda a derecha. Los contenedores
    ''' que ya van en orden no se tocan, y los que se acomodan solos (Flow/TableLayoutPanel) tampoco.
    ''' </summary>
    Friend Shared Sub OrdenarTabulacion(contenedor As Control)
        If TypeOf contenedor Is FlowLayoutPanel OrElse TypeOf contenedor Is TableLayoutPanel Then Return
        Dim enOrden As List(Of Control) = contenedor.Controls.Cast(Of Control)().Where(AddressOf Enfocable).OrderBy(Function(x) x.TabIndex).ToList()
        Dim sube As Boolean = False
        For i As Integer = 1 To enOrden.Count - 1
            If enOrden(i).Bottom <= enOrden(i - 1).Top Then sube = True
        Next
        If Not sube Then Return
        ' Filas: un control entra en la fila actual si empieza antes de que esta termine.
        Dim porArriba As List(Of Control) = enOrden.OrderBy(Function(x) x.Top).ThenBy(Function(x) x.Left).ToList()
        Dim lectura As New List(Of Control)()
        Dim fila As New List(Of Control)()
        Dim finFila As Integer = Integer.MinValue
        For Each c As Control In porArriba
            If fila.Count > 0 AndAlso c.Top >= finFila Then
                lectura.AddRange(fila.OrderBy(Function(x) x.Left))
                fila.Clear()
            End If
            fila.Add(c)
            finFila = If(fila.Count = 1, c.Bottom, Math.Max(finFila, c.Bottom))
        Next
        lectura.AddRange(fila.OrderBy(Function(x) x.Left))
        ' Se reparten los mismos números de TabIndex que ya tenían, en el nuevo orden.
        Dim numeros As List(Of Integer) = enOrden.Select(Function(x) x.TabIndex).ToList()
        For i As Integer = 0 To lectura.Count - 1
            lectura(i).TabIndex = numeros(i)
        Next
    End Sub
    ''' <summary>
    ''' Da a cada campo y tabla el nombre de la etiqueta que lo acompaña, para que un lector de pantalla
    ''' (Narrador, NVDA) diga "Contraseña, editar" en lugar de solo "editar".
    ''' </summary>
    Private Shared Sub NombrarAccesible(c As Control)
        If Not String.IsNullOrEmpty(c.AccessibleName) Then Return
        If Not (TypeOf c Is TextBoxBase OrElse TypeOf c Is ComboBox OrElse TypeOf c Is NumericUpDown OrElse
                TypeOf c Is DateTimePicker OrElse TypeOf c Is DataGridView OrElse TypeOf c Is ListBox) Then Return
        Dim etiqueta As Label = EtiquetaCercana(c)
        If etiqueta IsNot Nothing Then
            c.AccessibleName = etiqueta.Text.Replace("&", "").Replace(vbCrLf, " ").TrimEnd(":"c, " "c)
        ElseIf TypeOf c Is DataGridView OrElse TypeOf c Is ListBox Then
            ' Una tabla casi nunca tiene etiqueta: se nombra por el título que tiene encima o por la pantalla.
            Dim titulo As String = TituloCercano(c)
            c.AccessibleName = "Tabla" & If(titulo = "", "", " de " & titulo)
        End If
    End Sub

    ''' <summary>El título en negrita más cercano encima del control (subiendo hasta tres contenedores) o el de la ventana.</summary>
    Private Shared Function TituloCercano(c As Control) As String
        Dim actual As Control = c
        For nivel As Integer = 1 To 3
            Dim padre As Control = actual.Parent
            If padre Is Nothing Then Exit For
            Dim mejor As Label = Nothing
            For Each otro As Control In padre.Controls
                Dim lbl As Label = TryCast(otro, Label)
                If lbl Is Nothing OrElse lbl.Text.Trim() = "" OrElse Not lbl.Font.Bold Then Continue For
                If lbl.Bottom <= actual.Top + 2 AndAlso (mejor Is Nothing OrElse lbl.Bottom > mejor.Bottom) Then mejor = lbl
            Next
            If mejor IsNot Nothing Then Return mejor.Text.Replace("&", "").Replace(vbCrLf, " ").Trim().TrimEnd(":"c)
            actual = padre
        Next
        Dim f As Form = c.FindForm()
        Return If(f Is Nothing, "", f.Text.Trim())
    End Function

    ''' <summary>La etiqueta del mismo contenedor que está justo encima o justo a la izquierda del control.</summary>
    Private Shared Function EtiquetaCercana(c As Control) As Label
        If c.Parent Is Nothing Then Return Nothing
        Dim esc As Double = c.DeviceDpi / 96.0
        Dim mejor As Label = Nothing
        Dim mejorDistancia As Double = Double.MaxValue
        For Each otro As Control In c.Parent.Controls
            Dim lbl As Label = TryCast(otro, Label)
            If lbl Is Nothing OrElse lbl.Text.Trim() = "" OrElse Not lbl.Visible AndAlso c.Visible Then Continue For
            Dim distancia As Double = Double.MaxValue
            ' Encima, alineada más o menos con el borde izquierdo (o el control ocupa todo el ancho).
            If lbl.Top < c.Top AndAlso lbl.Bottom <= c.Top + 6 * esc AndAlso c.Top - lbl.Bottom <= 44 * esc AndAlso
               (Math.Abs(lbl.Left - c.Left) <= 28 * esc OrElse c.Dock = DockStyle.Fill) Then
                distancia = Math.Max(0, c.Top - lbl.Bottom)
            End If
            ' A la izquierda, en la misma fila.
            Dim centro As Integer = c.Top + c.Height \ 2
            ' (Al 125 % o más una etiqueta AutoSize puede pasarse unos píxeles encima del campo: cuenta igual.)
            If lbl.Left < c.Left AndAlso lbl.Right <= c.Left + Math.Min(c.Width \ 2, CInt(40 * esc)) AndAlso c.Left - lbl.Right <= 240 * esc AndAlso
               centro >= lbl.Top - 8 * esc AndAlso centro <= lbl.Bottom + 8 * esc Then
                distancia = Math.Min(distancia, Math.Max(0, c.Left - lbl.Right))
            End If
            If distancia < mejorDistancia Then
                mejorDistancia = distancia
                mejor = lbl
            End If
        Next
        Return mejor
    End Function

    ''' <summary>
    ''' Marca el botón elegido de un grupo (menú, forma de pago, filtro) para el lector de pantalla
    ''' y, en alto contraste, con "✓" porque ahí no se ve el color de fondo.
    ''' </summary>
    Public Shared Sub MarcarElegido(b As Button, elegido As Boolean, Optional descripcion As String = "Seleccionado")
        b.AccessibleDescription = If(elegido, descripcion, Nothing)
        If AltoContraste Then
            Dim texto As String = b.Text.TrimStart("✓"c, " "c)
            b.Text = If(elegido, "✓ " & texto, texto)
        End If
    End Sub

    ''' <summary>En alto contraste cada control toma los colores que eligió el usuario en Windows.</summary>
    Private Shared Sub ColoresDelSistema(c As Control)
        If TypeOf c Is TextBoxBase OrElse TypeOf c Is ComboBox OrElse TypeOf c Is NumericUpDown OrElse TypeOf c Is ListBox Then
            c.BackColor = SystemColors.Window
            c.ForeColor = SystemColors.WindowText
        ElseIf TypeOf c Is Button Then
            Dim b As Button = DirectCast(c, Button)
            b.FlatStyle = FlatStyle.System
            b.UseVisualStyleBackColor = True
            b.BackColor = SystemColors.Control
            b.ForeColor = SystemColors.ControlText
        Else
            c.BackColor = SystemColors.Window
            c.ForeColor = SystemColors.WindowText
        End If
    End Sub

    Private Shared Function Nuevo(c As Control) As Boolean
        SyncLock _preparados
            If Not _preparados.Add(c) Then Return False
        End SyncLock
        AddHandler c.Disposed, AddressOf Olvidar
        Return True
    End Function

    Private Shared Sub Olvidar(sender As Object, e As EventArgs)
        SyncLock _preparados
            _preparados.Remove(DirectCast(sender, Control))
        End SyncLock
    End Sub

    Private Shared ReadOnly _propFoco As PropertyInfo =
        GetType(Control).GetProperty("ShowFocusCues", BindingFlags.Instance Or BindingFlags.NonPublic)

    ''' <summary>Windows muestra el foco solo cuando se usa el teclado (igual que los botones normales).</summary>
    Private Shared Function MostrarFoco(c As Control) As Boolean
        If _propFoco Is Nothing Then Return True
        Return CBool(_propFoco.GetValue(c, Nothing))
    End Function

    Private Shared Sub SinParpadeo(c As Control)
        Dim p As PropertyInfo = GetType(Control).GetProperty("DoubleBuffered", BindingFlags.Instance Or BindingFlags.NonPublic)
        If p IsNot Nothing Then p.SetValue(c, True, Nothing)
    End Sub

    Private Shared Function Mezclar(a As Color, b As Color, cuanto As Double) As Color
        Return Color.FromArgb(CInt(a.R + (CInt(b.R) - a.R) * cuanto),
                              CInt(a.G + (CInt(b.G) - a.G) * cuanto),
                              CInt(a.B + (CInt(b.B) - a.B) * cuanto))
    End Function

    ''' <summary>Color que se ve detrás de un control (salta los contenedores transparentes).</summary>
    Private Shared Function ColorDetras(c As Control) As Color
        Dim p As Control = c.Parent
        While p IsNot Nothing AndAlso p.BackColor.A < 255
            p = p.Parent
        End While
        If p Is Nothing Then Return Fondo
        Return p.BackColor
    End Function

    Private Shared Function Redondeado(r As RectangleF, radio As Single) As GraphicsPath
        Dim d As Single = radio * 2
        Dim ruta As New GraphicsPath()
        ruta.AddArc(r.X, r.Y, d, d, 180, 90)
        ruta.AddArc(r.Right - d, r.Y, d, d, 270, 90)
        ruta.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90)
        ruta.AddArc(r.X, r.Bottom - d, d, d, 90, 90)
        ruta.CloseFigure()
        Return ruta
    End Function

    ' ------------------------------------------------------------------ Botones

    Private Shared Sub PrepararBoton(b As Button)
        If b.FlatStyle <> FlatStyle.Flat Then Return
        If Not Nuevo(b) Then Return
        b.Cursor = Cursors.Hand
        AddHandler b.Paint, AddressOf PintarBoton
        AddHandler b.EnabledChanged, AddressOf Repintar
    End Sub

    Private Shared Sub Repintar(sender As Object, e As EventArgs)
        DirectCast(sender, Control).Invalidate()
    End Sub

    Private Shared Sub PintarBoton(sender As Object, e As PaintEventArgs)
        Dim b As Button = DirectCast(sender, Button)
        Dim g As Graphics = e.Graphics
        Dim detras As Color = ColorDetras(b)
        g.Clear(detras)
        g.SmoothingMode = SmoothingMode.AntiAlias

        Dim escala As Single = b.DeviceDpi / 96.0F
        Dim relleno As Color = b.BackColor
        If relleno.A < 255 Then relleno = detras
        Dim oscuro As Boolean = relleno.GetBrightness() < 0.25F
        Dim claro As Boolean = relleno.GetBrightness() > 0.85F
        Dim sobre As Boolean = b.ClientRectangle.Contains(b.PointToClient(Cursor.Position))
        Dim apretado As Boolean = sobre AndAlso (Control.MouseButtons And MouseButtons.Left) <> 0
        Dim hacia As Color = If(oscuro, Color.White, Color.Black)
        Dim colorTexto As Color = b.ForeColor

        If Not b.Enabled Then
            relleno = Mezclar(relleno, detras, 0.6)
            colorTexto = Mezclar(colorTexto, relleno, 0.55)
        ElseIf apretado Then
            relleno = Mezclar(relleno, hacia, If(claro, 0.1, 0.2))
        ElseIf sobre Then
            relleno = Mezclar(relleno, hacia, If(claro, 0.05, 0.1))
        End If

        Dim caja As New RectangleF(0.5F, 0.5F, b.Width - 1, b.Height - 1)
        Using ruta As GraphicsPath = Redondeado(caja, 6 * escala)
            Using br As New SolidBrush(relleno)
                g.FillPath(br, ruta)
            End Using
            If b.FlatAppearance.BorderSize > 0 Then
                Dim colorBorde As Color = b.FlatAppearance.BorderColor
                If colorBorde.IsEmpty Then colorBorde = Borde
                If Not b.Enabled Then colorBorde = Mezclar(colorBorde, detras, 0.5)
                Using pl As New Pen(colorBorde, 1)
                    g.DrawPath(pl, ruta)
                End Using
            End If
        End Using
        ' Anillo de foco bien visible (también en el menú oscuro) para quien usa el teclado.
        If b.Focused AndAlso b.Enabled AndAlso MostrarFoco(b) Then
            Dim grosor As Single = Math.Max(2.0F, 2 * escala)
            Dim margen As Single = grosor / 2 + 1.5F * escala
            Using ruta As GraphicsPath = Redondeado(New RectangleF(margen, margen, b.Width - 2 * margen - 1, b.Height - 2 * margen - 1), 4 * escala)
                Using pl As New Pen(If(claro, Acento, Color.White), grosor)
                    g.DrawPath(pl, ruta)
                End Using
            End Using
        End If

        ' Contenido: icono (si tiene) y texto, centrados o a la izquierda según TextAlign.
        Dim img As Image = b.Image
        Dim separacion As Integer = If(img Is Nothing OrElse b.Text = "", 0, CInt(8 * escala))
        Dim anchoImg As Integer = If(img Is Nothing, 0, img.Width)
        Dim izquierda As Boolean = (b.TextAlign = ContentAlignment.MiddleLeft)
        Dim disponible As Integer = b.Width - b.Padding.Horizontal - anchoImg - separacion - CInt(8 * escala)
        Dim banderas As TextFormatFlags = TextFormatFlags.VerticalCenter Or TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPrefix
        Dim medida As Size = TextRenderer.MeasureText(g, b.Text, b.Font, New Size(Math.Max(disponible, 1), b.Height), banderas Or TextFormatFlags.SingleLine)
        Dim anchoTexto As Integer = Math.Min(medida.Width, Math.Max(disponible, 1))
        Dim x As Integer
        If izquierda Then
            x = b.Padding.Left
        Else
            x = (b.Width - (anchoImg + separacion + anchoTexto)) \ 2
        End If
        If img IsNot Nothing Then
            Dim y As Integer = (b.Height - img.Height) \ 2
            If b.Enabled Then
                g.DrawImage(img, x, y, img.Width, img.Height)
            Else
                ControlPaint.DrawImageDisabled(g, img, x, y, relleno)
            End If
            x += anchoImg + separacion
        End If
        TextRenderer.DrawText(g, b.Text, b.Font, New Rectangle(x, 0, anchoTexto + 2, b.Height), colorTexto,
                              banderas Or TextFormatFlags.SingleLine Or TextFormatFlags.Left)
    End Sub

    ' ------------------------------------------------------------------ Tarjetas (paneles blancos con borde suave)

    Private Shared Sub PrepararTarjeta(p As Panel)
        If Not Nuevo(p) Then Return
        SinParpadeo(p)
        AddHandler p.Paint, AddressOf PintarTarjeta
        AddHandler p.Resize, AddressOf Repintar
    End Sub

    Private Shared Sub PintarTarjeta(sender As Object, e As PaintEventArgs)
        Dim p As Panel = DirectCast(sender, Panel)
        Dim g As Graphics = e.Graphics
        g.SmoothingMode = SmoothingMode.AntiAlias
        Dim escala As Single = p.DeviceDpi / 96.0F
        Dim caja As New RectangleF(0.5F, 0.5F, p.Width - 1, p.Height - 1)
        Using ruta As GraphicsPath = Redondeado(caja, 8 * escala)
            ' Las esquinas de fuera se pintan del color del fondo para que la tarjeta se vea redondeada.
            Using fuera As New Region(New Rectangle(0, 0, p.Width, p.Height))
                fuera.Exclude(ruta)
                Using br As New SolidBrush(ColorDetras(p))
                    g.FillRegion(br, fuera)
                End Using
            End Using
            Using pl As New Pen(Borde, 1)
                g.DrawPath(pl, ruta)
            End Using
        End Using
    End Sub

    ' ------------------------------------------------------------------ Tablas

    ''' <summary>Aspecto de las tablas: sin rejilla vertical, encabezado gris claro y selección azul suave.</summary>
    Public Shared Sub Grilla(g As DataGridView)
        If Not Nuevo(g) Then Return
        SinParpadeo(g)
        Dim escala As Single = g.DeviceDpi / 96.0F
        g.BorderStyle = BorderStyle.None
        g.BackgroundColor = Tarjeta
        g.GridColor = Borde
        g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal
        g.RowHeadersVisible = False
        g.AllowUserToResizeRows = False
        g.EnableHeadersVisualStyles = False
        g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None
        g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
        g.ColumnHeadersHeight = CInt(38 * escala)
        g.RowTemplate.Height = CInt(34 * escala)
        g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill

        Dim cab As DataGridViewCellStyle = g.ColumnHeadersDefaultCellStyle
        cab.BackColor = If(AltoContraste, SystemColors.Control, Color.FromArgb(250, 250, 250))
        cab.ForeColor = If(AltoContraste, SystemColors.ControlText, Color.FromArgb(82, 82, 91))
        cab.SelectionBackColor = cab.BackColor
        cab.SelectionForeColor = cab.ForeColor
        cab.Font = New Font("Segoe UI Semibold", 9.0F)
        cab.Padding = New Padding(6, 0, 6, 0)

        Dim fila As DataGridViewCellStyle = g.DefaultCellStyle
        fila.BackColor = Tarjeta
        fila.ForeColor = Texto
        fila.Font = New Font("Segoe UI", 9.5F)
        fila.SelectionBackColor = If(AltoContraste, SystemColors.Highlight, Color.FromArgb(207, 250, 254))
        fila.SelectionForeColor = If(AltoContraste, SystemColors.HighlightText, Texto)
        fila.Padding = New Padding(6, 0, 6, 0)
        AddHandler g.Paint, AddressOf PintarVacia
        AddHandler g.RowPostPaint, AddressOf MarcarFilaElegida
        AddHandler g.DataBindingComplete, Sub(s As Object, e As DataGridViewBindingCompleteEventArgs)
                                              AjustarColumnas(g)
                                              g.Invalidate()
                                          End Sub
    End Sub

    ''' <summary>
    ''' El tinte azul claro de la fila elegida casi no se distingue del blanco (1,2:1).
    ''' Una barra de acento al inicio de la fila la marca con contraste suficiente (5:1).
    ''' </summary>
    Private Shared Sub MarcarFilaElegida(sender As Object, e As DataGridViewRowPostPaintEventArgs)
        Dim g As DataGridView = DirectCast(sender, DataGridView)
        If AltoContraste OrElse Not g.Rows(e.RowIndex).Selected Then Return
        Dim ancho As Integer = Math.Max(3, CInt(3 * g.DeviceDpi / 96.0))
        Using br As New SolidBrush(Acento)
            e.Graphics.FillRectangle(br, e.RowBounds.Left, e.RowBounds.Top, ancho, e.RowBounds.Height - 1)
        End Using
    End Sub

    ''' <summary>
    ''' Números, fechas y textos cortos (códigos, estados, formas de pago) toman el ancho de su contenido
    ''' para no cortarse; los textos largos (nombres, descripciones) reparten el espacio que sobra.
    ''' </summary>
    ''' <summary>
    ''' Pone los datos en la tabla y deja configurar las columnas sin que se vuelva a medir todo después de
    ''' cada cambio (con «Fill» cada FillWeight, formato o columna oculta recalcula los anchos): se mide una vez al final.
    ''' </summary>
    Public Shared Sub CargarGrilla(g As DataGridView, datos As Object, Optional configurar As Action = Nothing)
        Dim modo As DataGridViewAutoSizeColumnsMode = g.AutoSizeColumnsMode
        g.SuspendLayout()
        Try
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None
            g.DataSource = datos
            If configurar IsNot Nothing Then configurar()
        Finally
            g.AutoSizeColumnsMode = modo
            AjustarColumnas(g)
            g.ResumeLayout()
        End Try
    End Sub
    Private Shared Sub AjustarColumnas(g As DataGridView)
        If g.AutoSizeColumnsMode <> DataGridViewAutoSizeColumnsMode.Fill Then Return
        TitulosEnteros(g)
        Dim alguna As DataGridViewColumn = Nothing
        Dim largas As Integer = 0
        For Each c As DataGridViewColumn In g.Columns
            If Not c.Visible Then Continue For
            alguna = c
            If EsColumnaCorta(g, c) Then
                c.AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells
            Else
                c.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
                largas += 1
            End If
        Next
        If largas = 0 AndAlso alguna IsNot Nothing Then alguna.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
    End Sub

    ''' <summary>
    ''' Ninguna columna queda más angosta que su título: si no entran todas, la tabla se desplaza a lo
    ''' ancho en lugar de mostrar «Descripció» o una columna de 0 px.
    ''' </summary>
    Public Shared Sub TitulosEnteros(g As DataGridView)
        Dim letra As Font = If(g.ColumnHeadersDefaultCellStyle.Font, g.Font)
        Dim esc As Double = g.DeviceDpi / 96.0
        For Each c As DataGridViewColumn In g.Columns
            If Not c.Visible OrElse String.IsNullOrWhiteSpace(c.HeaderText) Then Continue For
            Dim ajusta As Boolean = c.HeaderCell.InheritedStyle IsNot Nothing AndAlso c.HeaderCell.InheritedStyle.WrapMode = DataGridViewTriState.True
            Dim texto As Integer = If(ajusta,
                c.HeaderText.Split({" "c}, StringSplitOptions.RemoveEmptyEntries).Select(Function(x) TextRenderer.MeasureText(x, letra).Width).DefaultIfEmpty(0).Max(),
                TextRenderer.MeasureText(c.HeaderText, letra).Width)
            Dim relleno As Integer = If(c.HeaderCell.InheritedStyle Is Nothing, 0, c.HeaderCell.InheritedStyle.Padding.Horizontal)
            Dim minimo As Integer = texto + relleno + CInt((8 + If(c.SortMode = DataGridViewColumnSortMode.NotSortable, 0, 14)) * esc)
            If c.MinimumWidth < minimo Then c.MinimumWidth = minimo
        Next
    End Sub

    Private Shared Function EsColumnaCorta(g As DataGridView, c As DataGridViewColumn) As Boolean
        Dim t As Type = c.ValueType
        If t IsNot Nothing AndAlso (t Is GetType(Decimal) OrElse t Is GetType(Double) OrElse t Is GetType(Single) OrElse
                                    t Is GetType(Integer) OrElse t Is GetType(Long) OrElse t Is GetType(Short) OrElse
                                    t Is GetType(Byte) OrElse t Is GetType(SByte) OrElse t Is GetType(UInteger) OrElse
                                    t Is GetType(ULong) OrElse t Is GetType(UShort) OrElse t Is GetType(DateTime) OrElse
                                    t Is GetType(TimeSpan)) Then Return True
        If t IsNot Nothing AndAlso t IsNot GetType(String) Then Return False
        Dim mayor As Integer = 0
        For Each f As DataGridViewRow In g.Rows
            mayor = Math.Max(mayor, Convert.ToString(f.Cells(c.Index).Value).Length)
            If mayor > 12 Then Return False
        Next
        Return g.Rows.Count > 0
    End Function

    ''' <summary>
    ''' La tabla marca sola la primera fila al mostrarse. En pantallas de lista + formulario eso hace creer
    ''' que se está editando esa fila: mientras el formulario esté en "nuevo", no queda ninguna marcada.
    ''' </summary>
    Public Shared Sub SinSeleccionInicial(g As DataGridView, esNuevo As Func(Of Boolean))
        AddHandler g.DataBindingComplete, Sub(s As Object, e As DataGridViewBindingCompleteEventArgs)
                                              If esNuevo() Then g.ClearSelection()
                                          End Sub
        AddHandler g.VisibleChanged, Sub(s As Object, e As EventArgs)
                                         If g.Visible AndAlso g.IsHandleCreated AndAlso esNuevo() Then
                                             g.BeginInvoke(New MethodInvoker(AddressOf g.ClearSelection))
                                         End If
                                     End Sub
    End Sub

    Private Shared ReadOnly _mensajesVacia As New System.Runtime.CompilerServices.ConditionalWeakTable(Of DataGridView, String)()

    ''' <summary>Texto que muestra la tabla cuando no tiene filas (por omisión, "No hay nada para mostrar").</summary>
    Public Shared Sub MensajeVacia(g As DataGridView, texto As String)
        _mensajesVacia.Remove(g)
        _mensajesVacia.Add(g, texto)
        g.Invalidate()
    End Sub

    ''' <summary>Una tabla vacía dice que está vacía, en lugar de verse como un recuadro en blanco.</summary>
    Private Shared Sub PintarVacia(sender As Object, e As PaintEventArgs)
        Dim g As DataGridView = DirectCast(sender, DataGridView)
        If g.Rows.Count > 0 OrElse g.ColumnCount = 0 Then Return
        Dim texto As String = Nothing
        If Not _mensajesVacia.TryGetValue(g, texto) Then texto = "No hay nada para mostrar."
        If texto = "" Then Return
        Dim arriba As Integer = If(g.ColumnHeadersVisible, g.ColumnHeadersHeight, 0)
        Dim zona As New Rectangle(0, arriba, g.ClientSize.Width, Math.Min(g.ClientSize.Height - arriba, CInt(120 * g.DeviceDpi / 96.0)))
        TextRenderer.DrawText(e.Graphics, texto, New Font("Segoe UI", 10.0F), zona, Tenue,
                              TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.WordBreak)
    End Sub

End Class
