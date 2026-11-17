Imports System.Globalization

''' <summary>Funciones pequeñas que usan varias pantallas.</summary>
Public Module Util

    ''' <summary>Convierte texto a decimal aceptando coma o punto como separador decimal.</summary>
    Public Function LeerDecimal(texto As String, ByRef valor As Decimal) As Boolean
        texto = texto.Trim().Replace(" ", "")
        If texto = "" Then Return False
        Dim tienePunto As Boolean = texto.Contains(".")
        Dim tieneComa As Boolean = texto.Contains(",")
        ' Con un solo tipo de separador se toma como decimal si tiene 1 o 2 cifras después
        ' (así "150.50" y "150,50" valen lo mismo en cualquier configuración de Windows).
        If tienePunto Xor tieneComa Then
            Dim sep As Char = If(tienePunto, "."c, ","c)
            Dim partes() As String = texto.Split(sep)
            If partes.Length = 2 AndAlso partes(1).Length <= 2 Then
                Return Decimal.TryParse(texto.Replace(","c, "."c), NumberStyles.Number, CultureInfo.InvariantCulture, valor)
            End If
        End If
        If Decimal.TryParse(texto, NumberStyles.Number, CultureInfo.CurrentCulture, valor) Then Return True
        Return Decimal.TryParse(texto, NumberStyles.Number, CultureInfo.InvariantCulture, valor)
    End Function

    ''' <summary>Deja una grilla en modo "solo lectura, se selecciona la fila completa".</summary>
    Public Sub PrepararGrilla(grilla As DataGridView)
        grilla.ReadOnly = True
        grilla.AllowUserToAddRows = False
        grilla.AllowUserToDeleteRows = False
        grilla.AllowUserToResizeRows = False
        grilla.MultiSelect = False
        grilla.RowHeadersVisible = False
        grilla.SelectionMode = DataGridViewSelectionMode.FullRowSelect
        grilla.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        Tema.Grilla(grilla)
    End Sub

    ''' <summary>Permite escribir solo dígitos (para usar en KeyPress).</summary>
    Public Sub SoloDigitos(e As KeyPressEventArgs)
        If Not Char.IsDigit(e.KeyChar) AndAlso Not Char.IsControl(e.KeyChar) Then e.Handled = True
    End Sub

    ''' <summary>
    ''' Siguiente código libre con el prefijo dado (GN006, CL005, UR003...), para que nadie
    ''' tenga que inventar códigos. La tabla viene siempre del propio programa, nunca del usuario.
    ''' </summary>
    Public Function SiguienteCodigo(tabla As String, prefijo As String) As String
        Dim mayor As Integer = 0
        For Each f As DataRow In BD.Consultar("SELECT codigo FROM `" & tabla & "` WHERE codigo LIKE @p", "@p", prefijo & "%").Rows
            Dim n As Integer
            If Integer.TryParse(Convert.ToString(f("codigo")).Substring(prefijo.Length), n) AndAlso n > mayor Then mayor = n
        Next
        Return prefijo & (mayor + 1).ToString("000")
    End Function

    Public Sub Informar(mensaje As String, Optional titulo As String = "Sistema de Venta")
        MessageBox.Show(mensaje, titulo, MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

    Public Sub Advertir(mensaje As String, Optional titulo As String = "Sistema de Venta")
        MessageBox.Show(mensaje, titulo, MessageBoxButtons.OK, MessageBoxIcon.Warning)
    End Sub

    ''' <summary>
    ''' Pide confirmación con botones que dicen lo que hacen ("Eliminar producto" / "Cancelar"),
    ''' en lugar de "Sí" y "No". Con peligro = True el botón se marca en rojo y Cancelar queda elegido.
    ''' </summary>
    Public Function Confirmar(mensaje As String, Optional titulo As String = "Confirmar",
                              Optional accion As String = "Aceptar", Optional peligro As Boolean = False) As Boolean
        Return Ui.Confirmar(Form.ActiveForm, titulo, mensaje, accion, peligro)
    End Function

End Module
