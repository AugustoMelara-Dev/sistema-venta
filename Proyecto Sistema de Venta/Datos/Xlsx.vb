Imports System.Globalization
Imports System.IO
Imports System.IO.Compression
Imports System.Security
Imports System.Text

''' <summary>
''' Escribe libros de Excel (.xlsx) sin instalar nada: el formato es un .zip con archivos XML.
''' Cada DataTable es una hoja; la primera fila lleva los nombres de las columnas en negrita.
''' Números y fechas quedan como números y fechas de verdad (se pueden sumar y filtrar).
''' </summary>
Public Module Xlsx

    ''' <summary>Guarda las hojas en un archivo .xlsx (lo reemplaza si existe).</summary>
    Public Sub Guardar(ruta As String, hojas As IList(Of KeyValuePair(Of String, DataTable)))
        If hojas Is Nothing OrElse hojas.Count = 0 Then Throw New ArgumentException("No hay hojas para guardar.")
        Dim temporal As String = ruta & ".tmp"
        If File.Exists(temporal) Then File.Delete(temporal)
        Using fs As New FileStream(temporal, FileMode.CreateNew)
            Using zip As New ZipArchive(fs, ZipArchiveMode.Create)
                Escribir(zip, "[Content_Types].xml", TiposDeContenido(hojas.Count))
                Escribir(zip, "_rels/.rels",
                    "<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>" &
                    "<Relationships xmlns=""http://schemas.openxmlformats.org/package/2006/relationships"">" &
                    "<Relationship Id=""rId1"" Type=""http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument"" Target=""xl/workbook.xml""/>" &
                    "</Relationships>")
                Escribir(zip, "xl/workbook.xml", Libro(hojas))
                Escribir(zip, "xl/_rels/workbook.xml.rels", RelacionesLibro(hojas.Count))
                Escribir(zip, "xl/styles.xml", Estilos())
                For i As Integer = 0 To hojas.Count - 1
                    Escribir(zip, "xl/worksheets/sheet" & (i + 1) & ".xml", Hoja(hojas(i).Value))
                Next
            End Using
        End Using
        If File.Exists(ruta) Then File.Delete(ruta)
        File.Move(temporal, ruta)
    End Sub

    Private Sub Escribir(zip As ZipArchive, nombre As String, contenido As String)
        Dim e As ZipArchiveEntry = zip.CreateEntry(nombre, CompressionLevel.Optimal)
        Using w As New StreamWriter(e.Open(), New UTF8Encoding(False))
            w.Write(contenido)
        End Using
    End Sub

    Private Function TiposDeContenido(n As Integer) As String
        Dim sb As New StringBuilder()
        sb.Append("<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>")
        sb.Append("<Types xmlns=""http://schemas.openxmlformats.org/package/2006/content-types"">")
        sb.Append("<Default Extension=""rels"" ContentType=""application/vnd.openxmlformats-package.relationships+xml""/>")
        sb.Append("<Default Extension=""xml"" ContentType=""application/xml""/>")
        sb.Append("<Override PartName=""/xl/workbook.xml"" ContentType=""application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml""/>")
        sb.Append("<Override PartName=""/xl/styles.xml"" ContentType=""application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml""/>")
        For i As Integer = 1 To n
            sb.Append("<Override PartName=""/xl/worksheets/sheet").Append(i).Append(".xml"" ContentType=""application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml""/>")
        Next
        sb.Append("</Types>")
        Return sb.ToString()
    End Function

    Private Function Libro(hojas As IList(Of KeyValuePair(Of String, DataTable))) As String
        Dim sb As New StringBuilder()
        sb.Append("<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>")
        sb.Append("<workbook xmlns=""http://schemas.openxmlformats.org/spreadsheetml/2006/main"" xmlns:r=""http://schemas.openxmlformats.org/officeDocument/2006/relationships""><sheets>")
        Dim usados As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For i As Integer = 0 To hojas.Count - 1
            Dim nombre As String = NombreHoja(hojas(i).Key, i + 1, usados)
            sb.Append("<sheet name=""").Append(SecurityElement.Escape(nombre)).Append(""" sheetId=""").Append(i + 1).Append(""" r:id=""rId").Append(i + 1).Append("""/>")
        Next
        sb.Append("</sheets></workbook>")
        Return sb.ToString()
    End Function

    ''' <summary>Excel no acepta en el nombre de una hoja : \ / ? * [ ] ni más de 31 letras, ni nombres repetidos.</summary>
    Friend Function NombreHoja(nombre As String, numero As Integer, usados As HashSet(Of String)) As String
        Dim limpio As New StringBuilder()
        For Each ch As Char In If(nombre, "")
            If Char.IsControl(ch) Then Continue For
            limpio.Append(If(":\/?*[]".IndexOf(ch) < 0, ch, "-"c))
        Next
        Dim n As String = limpio.ToString().Trim().Trim("'"c)
        If n.Trim("-"c, " "c) = "" Then n = "Hoja" & numero
        If n.Length > 31 Then n = n.Substring(0, 31)
        Dim base As String = n
        Dim k As Integer = 2
        While usados.Contains(n)
            Dim sufijo As String = " (" & k & ")"
            n = If(base.Length + sufijo.Length > 31, base.Substring(0, 31 - sufijo.Length), base) & sufijo
            k += 1
        End While
        usados.Add(n)
        Return n
    End Function

    Private Function RelacionesLibro(n As Integer) As String
        Dim sb As New StringBuilder()
        sb.Append("<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>")
        sb.Append("<Relationships xmlns=""http://schemas.openxmlformats.org/package/2006/relationships"">")
        For i As Integer = 1 To n
            sb.Append("<Relationship Id=""rId").Append(i).Append(""" Type=""http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet"" Target=""worksheets/sheet").Append(i).Append(".xml""/>")
        Next
        sb.Append("<Relationship Id=""rId").Append(n + 1).Append(""" Type=""http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles"" Target=""styles.xml""/>")
        sb.Append("</Relationships>")
        Return sb.ToString()
    End Function

    ' Estilos: 0 normal, 1 encabezado en negrita, 2 fecha, 3 fecha y hora, 4 dinero (2 decimales), 5 entero.
    Private Function Estilos() As String
        Return "<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>" &
            "<styleSheet xmlns=""http://schemas.openxmlformats.org/spreadsheetml/2006/main"">" &
            "<numFmts count=""2""><numFmt numFmtId=""164"" formatCode=""dd/mm/yyyy""/><numFmt numFmtId=""165"" formatCode=""dd/mm/yyyy hh:mm""/></numFmts>" &
            "<fonts count=""2""><font><sz val=""11""/><name val=""Calibri""/></font><font><b/><sz val=""11""/><name val=""Calibri""/></font></fonts>" &
            "<fills count=""3""><fill><patternFill patternType=""none""/></fill><fill><patternFill patternType=""gray125""/></fill>" &
            "<fill><patternFill patternType=""solid""><fgColor rgb=""FFE5E7EB""/><bgColor indexed=""64""/></patternFill></fill></fills>" &
            "<borders count=""1""><border><left/><right/><top/><bottom/><diagonal/></border></borders>" &
            "<cellStyleXfs count=""1""><xf numFmtId=""0"" fontId=""0"" fillId=""0"" borderId=""0""/></cellStyleXfs>" &
            "<cellXfs count=""6"">" &
            "<xf numFmtId=""0"" fontId=""0"" fillId=""0"" borderId=""0"" xfId=""0""/>" &
            "<xf numFmtId=""0"" fontId=""1"" fillId=""2"" borderId=""0"" xfId=""0"" applyFont=""1"" applyFill=""1""/>" &
            "<xf numFmtId=""164"" fontId=""0"" fillId=""0"" borderId=""0"" xfId=""0"" applyNumberFormat=""1""/>" &
            "<xf numFmtId=""165"" fontId=""0"" fillId=""0"" borderId=""0"" xfId=""0"" applyNumberFormat=""1""/>" &
            "<xf numFmtId=""4"" fontId=""0"" fillId=""0"" borderId=""0"" xfId=""0"" applyNumberFormat=""1""/>" &
            "<xf numFmtId=""1"" fontId=""0"" fillId=""0"" borderId=""0"" xfId=""0"" applyNumberFormat=""1""/>" &
            "</cellXfs></styleSheet>"
    End Function

    Private Function Hoja(t As DataTable) As String
        Dim inv As CultureInfo = CultureInfo.InvariantCulture
        Dim sb As New StringBuilder()
        sb.Append("<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>")
        sb.Append("<worksheet xmlns=""http://schemas.openxmlformats.org/spreadsheetml/2006/main"">")
        ' Primera fila fija al bajar.
        sb.Append("<sheetViews><sheetView workbookViewId=""0""><pane ySplit=""1"" topLeftCell=""A2"" activePane=""bottomLeft"" state=""frozen""/></sheetView></sheetViews>")
        If t.Columns.Count > 0 Then
            sb.Append("<cols>")
            For c As Integer = 0 To t.Columns.Count - 1
                Dim ancho As Integer = Math.Max(10, Math.Min(50, t.Columns(c).ColumnName.Length + 4))
                For Each f As DataRow In t.Rows
                    If Not IsDBNull(f(c)) Then ancho = Math.Max(ancho, Math.Min(50, Convert.ToString(f(c), inv).Length + 2))
                Next
                sb.Append("<col min=""").Append(c + 1).Append(""" max=""").Append(c + 1).Append(""" width=""").Append(ancho).Append(""" customWidth=""1""/>")
            Next
            sb.Append("</cols>")
        End If
        sb.Append("<sheetData>")
        sb.Append("<row r=""1"">")
        For c As Integer = 0 To t.Columns.Count - 1
            Texto(sb, Celda(c, 1), t.Columns(c).ColumnName, 1)
        Next
        sb.Append("</row>")
        Dim fila As Integer = 2
        For Each f As DataRow In t.Rows
            sb.Append("<row r=""").Append(fila).Append(""">")
            For c As Integer = 0 To t.Columns.Count - 1
                Dim v As Object = f(c)
                Dim ref As String = Celda(c, fila)
                If v Is Nothing OrElse IsDBNull(v) Then Continue For
                Select Case Type.GetTypeCode(v.GetType())
                    Case TypeCode.Decimal, TypeCode.Double, TypeCode.Single
                        sb.Append("<c r=""").Append(ref).Append(""" s=""4""><v>").Append(Convert.ToDecimal(v).ToString(inv)).Append("</v></c>")
                    Case TypeCode.Int16, TypeCode.Int32, TypeCode.Int64, TypeCode.UInt16, TypeCode.UInt32, TypeCode.UInt64, TypeCode.Byte, TypeCode.SByte
                        sb.Append("<c r=""").Append(ref).Append(""" s=""5""><v>").Append(Convert.ToInt64(v).ToString(inv)).Append("</v></c>")
                    Case TypeCode.DateTime
                        Dim d As DateTime = DirectCast(v, DateTime)
                        Dim estilo As String = If(d.TimeOfDay = TimeSpan.Zero, "2", "3")
                        sb.Append("<c r=""").Append(ref).Append(""" s=""").Append(estilo).Append("""><v>").Append(d.ToOADate().ToString(inv)).Append("</v></c>")
                    Case TypeCode.Boolean
                        Texto(sb, ref, If(CBool(v), "Sí", "No"), 0)
                    Case Else
                        Texto(sb, ref, Convert.ToString(v, inv), 0)
                End Select
            Next
            sb.Append("</row>")
            fila += 1
        Next
        sb.Append("</sheetData>")
        If t.Columns.Count > 0 Then sb.Append("<autoFilter ref=""A1:").Append(Celda(t.Columns.Count - 1, Math.Max(1, fila - 1))).Append("""/>")
        sb.Append("</worksheet>")
        Return sb.ToString()
    End Function

    Private Sub Texto(sb As StringBuilder, ref As String, texto As String, estilo As Integer)
        ' Un texto que empieza con = + - @ se guarda como texto (nunca como fórmula).
        sb.Append("<c r=""").Append(ref).Append(""" t=""inlineStr""")
        If estilo <> 0 Then sb.Append(" s=""").Append(estilo).Append("""")
        sb.Append("><is><t xml:space=""preserve"">").Append(SecurityElement.Escape(SinControles(texto))).Append("</t></is></c>")
    End Sub

    ''' <summary>Quita caracteres que no se pueden guardar en XML.</summary>
    Private Function SinControles(texto As String) As String
        Dim sb As New StringBuilder(If(texto, "").Length)
        For Each ch As Char In If(texto, "")
            If ch = ChrW(9) OrElse ch = ChrW(10) OrElse ch = ChrW(13) OrElse ch >= ChrW(32) Then sb.Append(ch)
        Next
        Return sb.ToString()
    End Function

    ''' <summary>Referencia de una celda: columna 0 y fila 1 = "A1".</summary>
    Friend Function Celda(columna As Integer, fila As Integer) As String
        Dim letras As String = ""
        Dim n As Integer = columna + 1
        While n > 0
            Dim r As Integer = (n - 1) Mod 26
            letras = ChrW(AscW("A"c) + r) & letras
            n = (n - 1) \ 26
        End While
        Return letras & fila.ToString(CultureInfo.InvariantCulture)
    End Function

End Module
