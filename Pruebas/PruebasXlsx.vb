Imports System.IO
Imports System.IO.Compression
Imports Microsoft.VisualStudio.TestTools.UnitTesting
Imports Proyecto_Sistema_de_Venta

''' <summary>El archivo de Excel se arma sin bibliotecas: se revisa que tenga lo que Excel pide.</summary>
<TestClass>
Public Class PruebasXlsx

    <TestMethod>
    Public Sub LasCeldasSeNombranComoEnExcel()
        Assert.AreEqual("A1", Xlsx.Celda(0, 1))
        Assert.AreEqual("Z2", Xlsx.Celda(25, 2))
        Assert.AreEqual("AA3", Xlsx.Celda(26, 3))
        Assert.AreEqual("AZ1", Xlsx.Celda(51, 1))
        Assert.AreEqual("BA1", Xlsx.Celda(52, 1))
    End Sub

    <TestMethod>
    Public Sub LosNombresDeHojaSeLimpianYNoSeRepiten()
        Dim usados As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Assert.AreEqual("Ventas 2026-11", Xlsx.NombreHoja("Ventas 2026/11", 1, usados))
        Assert.AreEqual("Ventas 2026-11 (2)", Xlsx.NombreHoja("Ventas 2026-11", 2, usados))
        Assert.AreEqual("Hoja3", Xlsx.NombreHoja("[]", 3, usados))
        Assert.AreEqual(31, Xlsx.NombreHoja(New String("x"c, 40), 4, usados).Length)
    End Sub

    <TestMethod>
    Public Sub UnLibroTieneSusHojasConNumerosYFechasDeVerdad()
        Dim t As New DataTable()
        t.Columns.Add("Fecha", GetType(DateTime))
        t.Columns.Add("Cliente", GetType(String))
        t.Columns.Add("Total", GetType(Decimal))
        t.Columns.Add("Cantidad", GetType(Integer))
        t.Rows.Add(New DateTime(2026, 12, 4, 10, 30, 0), "Pérez & Hijos <S.A.>", 1234.5D, 3)
        t.Rows.Add(New DateTime(2026, 12, 4), "=1+1", -10D, DBNull.Value)
        Dim ruta As String = Path.Combine(Path.GetTempPath(), "prueba_" & Guid.NewGuid().ToString("N") & ".xlsx")
        Try
            Xlsx.Guardar(ruta, New List(Of KeyValuePair(Of String, DataTable)) From {
                New KeyValuePair(Of String, DataTable)("Libro", t),
                New KeyValuePair(Of String, DataTable)("Vacía", New DataTable())})
            Using zip As ZipArchive = ZipFile.OpenRead(ruta)
                Dim nombres As List(Of String) = zip.Entries.Select(Function(e) e.FullName).ToList()
                CollectionAssert.IsSubsetOf({"[Content_Types].xml", "_rels/.rels", "xl/workbook.xml", "xl/_rels/workbook.xml.rels",
                                             "xl/styles.xml", "xl/worksheets/sheet1.xml", "xl/worksheets/sheet2.xml"}, nombres)
                Dim hoja As String
                Using r As New StreamReader(zip.GetEntry("xl/worksheets/sheet1.xml").Open())
                    hoja = r.ReadToEnd()
                End Using
                ' Se puede leer como XML (los caracteres especiales van escapados).
                Dim xml As XDocument = XDocument.Parse(hoja)
                Assert.IsNotNull(xml.Root)
                StringAssert.Contains(hoja, "Pérez &amp; Hijos &lt;S.A.&gt;")
                StringAssert.Contains(hoja, "<v>1234.5</v>")
                StringAssert.Contains(hoja, "<v>-10</v>")
                ' La fecha va como número de serie de Excel, no como texto.
                StringAssert.Contains(hoja, "<v>" & New DateTime(2026, 12, 4).ToOADate().ToString(Globalization.CultureInfo.InvariantCulture) & "</v>")
                ' Un texto que parece fórmula queda como texto.
                StringAssert.Contains(hoja, "<t xml:space=""preserve"">=1+1</t>")
                Assert.IsFalse(hoja.Contains("<f>"))
                Dim libro As String
                Using r As New StreamReader(zip.GetEntry("xl/workbook.xml").Open())
                    libro = r.ReadToEnd()
                End Using
                StringAssert.Contains(libro, "name=""Libro""")
                StringAssert.Contains(libro, "name=""Vacía""")
            End Using
            Assert.IsFalse(File.Exists(ruta & ".tmp"))
        Finally
            If File.Exists(ruta) Then File.Delete(ruta)
        End Try
    End Sub

End Class
