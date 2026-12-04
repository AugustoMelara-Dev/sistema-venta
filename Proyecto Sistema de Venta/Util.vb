Imports System.Globalization
Imports System.IO
Imports System.Text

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
        AddHandler grilla.DataBindingComplete, AddressOf FormatearCantidades
    End Sub

    ''' <summary>Columnas que traen cantidades o stock (con hasta 3 decimales en la base).</summary>
    Private ReadOnly ColumnasCantidad As String() = {"Stock", "Mínimo", "Cantidad", "Cant.", "Saldo", "Devuelto", "Unidades", "Pendiente", "Recibido"}

    ''' <summary>Las cantidades se ven "5" o "1.5", no "5.000".</summary>
    Private Sub FormatearCantidades(sender As Object, e As DataGridViewBindingCompleteEventArgs)
        Dim g As DataGridView = DirectCast(sender, DataGridView)
        For Each nombre As String In ColumnasCantidad
            If Not g.Columns.Contains(nombre) Then Continue For
            Dim c As DataGridViewColumn = g.Columns(nombre)
            If c.ValueType Is GetType(Decimal) AndAlso String.IsNullOrEmpty(c.DefaultCellStyle.Format) Then
                c.DefaultCellStyle.Format = "#,##0.###"
                c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
            End If
        Next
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

    Private Function CampoCsv(valor As Object) As String
        Dim texto As String
        If valor Is Nothing OrElse valor Is DBNull.Value Then
            texto = ""
        ElseIf TypeOf valor Is Decimal OrElse TypeOf valor Is Double OrElse TypeOf valor Is Single Then
            ' Números sin separador de miles y con punto decimal: Excel no los confunde con texto.
            texto = Convert.ToString(valor, CultureInfo.InvariantCulture)
        ElseIf TypeOf valor Is DateTime Then
            Dim d As DateTime = DirectCast(valor, DateTime)
            texto = If(d.TimeOfDay = TimeSpan.Zero, d.ToString("dd/MM/yyyy"), d.ToString("dd/MM/yyyy HH:mm"))
        Else
            texto = Convert.ToString(valor)
        End If
        If texto.IndexOfAny(New Char() {";"c, """"c, ChrW(10), ChrW(13)}) >= 0 Then
            texto = """" & texto.Replace("""", """""") & """"
        End If
        Return texto
    End Function

    ''' <summary>
    ''' Guarda una tabla como CSV separado por punto y coma (lo que espera Excel en español),
    ''' en UTF-8 con marca para que se vean bien los acentos.
    ''' </summary>
    Public Sub GuardarCsv(t As DataTable, archivo As String)
        Dim sb As New StringBuilder()
        Dim nombres As New List(Of String)
        For Each c As DataColumn In t.Columns
            nombres.Add(CampoCsv(c.ColumnName))
        Next
        sb.AppendLine(String.Join(";", nombres))
        For Each fila As DataRow In t.Rows
            Dim campos As New List(Of String)
            For Each c As DataColumn In t.Columns
                campos.Add(CampoCsv(fila(c)))
            Next
            sb.AppendLine(String.Join(";", campos))
        Next
        File.WriteAllText(archivo, sb.ToString(), New UTF8Encoding(True))
    End Sub

    ''' <summary>
    ''' Igual que GuardarCsv, pero lee la consulta de a una fila y la escribe al archivo: sirve para
    ''' cientos de miles de filas sin cargarlas en memoria.
    ''' </summary>
    Public Function GuardarCsvConsulta(sql As String, archivo As String, ParamArray parametros() As Object) As Integer
        Dim filas As Integer = 0
        Using cn As MySql.Data.MySqlClient.MySqlConnection = BD.Abrir()
            Using cmd As New MySql.Data.MySqlClient.MySqlCommand(sql, cn)
                cmd.CommandTimeout = 600
                For i As Integer = 0 To parametros.Length - 2 Step 2
                    cmd.Parameters.AddWithValue(Convert.ToString(parametros(i)), parametros(i + 1))
                Next
                Using r As MySql.Data.MySqlClient.MySqlDataReader = cmd.ExecuteReader()
                    Using w As New StreamWriter(archivo, False, New UTF8Encoding(True))
                        Dim nombres As New List(Of String)
                        For c As Integer = 0 To r.FieldCount - 1
                            nombres.Add(CampoCsv(r.GetName(c)))
                        Next
                        w.WriteLine(String.Join(";", nombres))
                        Dim campos(r.FieldCount - 1) As String
                        While r.Read()
                            For c As Integer = 0 To r.FieldCount - 1
                                campos(c) = CampoCsv(r.GetValue(c))
                            Next
                            w.WriteLine(String.Join(";", campos))
                            filas += 1
                        End While
                    End Using
                End Using
            End Using
        End Using
        Return filas
    End Function

End Module
