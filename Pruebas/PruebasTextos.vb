Imports System.Drawing
Imports System.Windows.Forms
Imports Microsoft.VisualStudio.TestTools.UnitTesting
Imports Proyecto_Sistema_de_Venta

''' <summary>
''' Textos que arma el programa sin pantallas ni base de datos: columnas del ticket, búsquedas,
''' series, roles y permisos, formas de pago, nombres de hoja de Excel, nombres de archivo,
''' configuración sin secretos, recorte de nombres en botones y el detector de lector de códigos.
''' </summary>
<TestClass>
Public Class PruebasTextos

    Private Shared Function D(texto As String) As Decimal
        Return Decimal.Parse(texto, Globalization.NumberStyles.Number Or Globalization.NumberStyles.AllowLeadingSign, Globalization.CultureInfo.InvariantCulture)
    End Function

    ' ------------------------------------------------------------------ columnas del ticket

    <DataTestMethod>
    <DataRow("", 5, 2)>
    <DataRow("abc", 3, 0)>
    <DataRow("abc", 4, 0)>
    <DataRow("ab", 7, 2)>
    <DataRow("ñandú", 9, 2)>
    <DataRow("TOTAL", 48, 21)>
    <DataRow("TOTAL", 32, 13)>
    Public Sub Centrar_PoneLaMitadDelSobranteALaIzquierda(texto As String, columnas As Integer, espacios As Integer)
        ' Sin espacios a la derecha: el renglón nunca pasa del ancho.
        Assert.AreEqual(New String(" "c, espacios) & texto, ImpresorTicket.Centrar(texto, columnas))
    End Sub

    <DataTestMethod>
    <DataRow("abcdef", 4, "abcd")>
    <DataRow("x", 0, "")>
    <DataRow("Ferretería", 5, "Ferre")>
    Public Sub Centrar_CortaLoQueNoCabe(texto As String, columnas As Integer, esperado As String)
        Assert.AreEqual(esperado, ImpresorTicket.Centrar(texto, columnas))
    End Sub

    <DataTestMethod>
    <DataRow("a", "b", 5, "a   b")>
    <DataRow("", "L 1.00", 10, "    L 1.00")>
    <DataRow("Cambio:", "L 0.00", 16, "Cambio:   L 0.00")>
    <DataRow("Ñoño", "ñ", 6, "Ñoño ñ")>
    <DataRow("abcde", "1", 6, "abcd 1")>
    <DataRow("Descripción muy larga", "9.99", 12, "Descrip 9.99")>
    Public Sub DosColumnas_IzquierdaYDerechaConAlMenosUnEspacio(izquierda As String, derecha As String, columnas As Integer, esperado As String)
        Dim s As String = ImpresorTicket.DosColumnas(izquierda, derecha, columnas)
        Assert.AreEqual(esperado, s)
        Assert.AreEqual(columnas, s.Length)
    End Sub

    <DataTestMethod>
    <DataRow("Total", "123456", 6)>
    <DataRow("Total", "12345", 6)>
    <DataRow("abc", "1234567", 5)>
    Public Sub DosColumnas_SiNoCabeLaEtiqueta_ElMontoNuncaSeCorta(izquierda As String, derecha As String, columnas As Integer)
        Assert.AreEqual(derecha, ImpresorTicket.DosColumnas(izquierda, derecha, columnas))
    End Sub

    ' ------------------------------------------------------------------ búsquedas

    <DataTestMethod>
    <DataRow("abc", "%abc%")>
    <DataRow("  50% ", "%50\%%")>
    <DataRow("a_b", "%a\_b%")>
    <DataRow("c:\x", "%c:\\x%")>
    <DataRow("", "%%")>
    <DataRow("Pañal", "%Pañal%")>
    Public Sub PatronBuscar_EscapaLosComodinesDeLike(texto As String, esperado As String)
        Assert.AreEqual(esperado, Ui.PatronBuscar(texto))
    End Sub

    <TestMethod>
    Public Sub PatronBuscar_SinTexto_BuscaTodo()
        Assert.AreEqual("%%", Ui.PatronBuscar(Nothing))
    End Sub

    <TestMethod>
    Public Sub CondicionBuscar_SinTextoNoFiltra()
        Assert.AreEqual("", Ui.CondicionBuscar("", "nombre"))
        Assert.AreEqual("", Ui.CondicionBuscar("   ", "nombre", "codigo"))
        Assert.AreEqual("", Ui.CondicionBuscar(Nothing, "nombre"))
    End Sub

    <TestMethod>
    Public Sub CondicionBuscar_UnaOVariasColumnasConParametro()
        Assert.AreEqual(" AND (IFNULL(nombre, '') LIKE @buscar)", Ui.CondicionBuscar("x", "nombre"))
        Assert.AreEqual(" AND (IFNULL(a, '') LIKE @buscar OR IFNULL(b, '') LIKE @buscar)", Ui.CondicionBuscar("x", "a", "b"))
        ' El texto nunca entra en el SQL: va en @buscar.
        Assert.IsFalse(Ui.CondicionBuscar("'; DROP TABLE x; --", "nombre").Contains("DROP"))
    End Sub

    ' ------------------------------------------------------------------ series (IMEI)

    <DataTestMethod>
    <DataRow("A1" & vbLf & "B2", "A1|B2")>
    <DataRow("A1, B2;C3" & vbTab & "D4", "A1|B2|C3|D4")>
    <DataRow("356938035643809" & vbCrLf & "356938035643817", "356938035643809|356938035643817")>
    <DataRow(",,A,,", "A")>
    <DataRow("", "")>
    <DataRow("  " & vbCrLf & "  ", "")>
    Public Sub Series_SeSeparanPorRenglonComaPuntoYComaEspacioOTab(texto As String, esperado As String)
        Assert.AreEqual(esperado, String.Join("|", Series.Separar(texto)))
    End Sub

    <TestMethod>
    Public Sub Series_SinTexto_NingunaSerie()
        Assert.AreEqual(0, Series.Separar(Nothing).Count)
    End Sub

    ' ------------------------------------------------------------------ apartados: juntar líneas

    Private Shared Function Par(codigo As String, cantidad As Decimal) As KeyValuePair(Of String, Decimal)
        Return New KeyValuePair(Of String, Decimal)(codigo, cantidad)
    End Function

    <TestMethod>
    Public Sub Juntar_SumaElMismoCodigoSinDistinguirMayusculas()
        Dim r = Apartados.Juntar({Par("A", 1D), Par("a", 2.5D)})
        Assert.AreEqual(1, r.Count)
        Assert.AreEqual("A", r(0).Key)
        Assert.AreEqual(3.5D, r(0).Value)
    End Sub

    <TestMethod>
    Public Sub Juntar_QuitaEspaciosDelCodigo()
        Dim r = Apartados.Juntar({Par(" B ", 1D), Par("B", 1D)})
        Assert.AreEqual(1, r.Count)
        Assert.AreEqual("B", r(0).Key)
        Assert.AreEqual(2D, r(0).Value)
    End Sub

    <TestMethod>
    Public Sub Juntar_DescartaCodigosVaciosYCantidadesCeroONegativas()
        Assert.AreEqual(0, Apartados.Juntar({Par("", 5D), Par("   ", 1D), Par(Nothing, 1D), Par("C", 0D), Par("D", -1D)}).Count)
    End Sub

    <TestMethod>
    Public Sub Juntar_SinLineas_ListaVacia()
        Assert.AreEqual(0, Apartados.Juntar(Nothing).Count)
    End Sub

    <TestMethod>
    Public Sub Juntar_ConservaElOrdenDeLaPrimeraVez()
        Dim r = Apartados.Juntar({Par("X", 1D), Par("Y", 2D), Par("x", 3D)})
        CollectionAssert.AreEqual({"X", "Y"}, r.Select(Function(p) p.Key).ToArray())
        Assert.AreEqual(4D, r(0).Value)
    End Sub

    ' ------------------------------------------------------------------ roles y permisos

    <DataTestMethod>
    <DataRow("Empleado", "Cajero")>
    <DataRow("empleado", "Cajero")>
    <DataRow("Supervisor", "Supervisor")>
    <DataRow("Administrador", "Administrador")>
    Public Sub Roles_ElEmpleadoSeMuestraComoCajero(rol As String, esperado As String)
        Assert.AreEqual(esperado, Roles.Mostrar(rol))
    End Sub

    <DataTestMethod>
    <DataRow("cajero", "Empleado")>
    <DataRow("ADMINISTRADOR", "Administrador")>
    <DataRow("contador", "Contador")>
    <DataRow("Inventario", "Inventario")>
    <DataRow("Empleado", "Empleado")>
    <DataRow("", "Empleado")>
    <DataRow("Gerente", "Empleado")>
    Public Sub Roles_DesdeTexto_UnRolDesconocidoEsElDeMenosPermisos(texto As String, esperado As String)
        Assert.AreEqual(esperado, Roles.DesdeTexto(texto))
    End Sub

    <TestMethod>
    Public Sub Roles_MostrarYDesdeTexto_VanYVuelven()
        For Each r As String In Roles.Todos
            Assert.AreEqual(r, Roles.DesdeTexto(Roles.Mostrar(r)), r)
        Next
    End Sub

    <TestMethod>
    Public Sub Roles_PorOmision_CadaPermisoExisteYNoSeRepite()
        Dim todos As HashSet(Of String) = New HashSet(Of String)(Permiso.Todos.Select(Function(p) p.Key))
        Assert.AreEqual(Permiso.Todos.Count, todos.Count, "Permisos repetidos en Permiso.Todos.")
        For Each r As String In Roles.Todos
            Dim p As String() = Roles.PorOmision(r)
            Assert.AreEqual(p.Length, p.Distinct().Count(), r)
            For Each x As String In p
                Assert.IsTrue(todos.Contains(x), r & ": " & x)
            Next
        Next
    End Sub

    <TestMethod>
    Public Sub Roles_PorOmision_ElCajeroSoloVende()
        CollectionAssert.AreEqual({Permiso.Vender}, Roles.PorOmision(Roles.Cajero))
    End Sub

    <TestMethod>
    Public Sub Roles_PorOmision_ElAdministradorYUnRolDesconocidoNoListanNada()
        ' El administrador los tiene todos sin listarlos; un rol desconocido no tiene ninguno.
        Assert.AreEqual(0, Roles.PorOmision(Roles.Administrador).Length)
        Assert.AreEqual(0, Roles.PorOmision("Gerente").Length)
    End Sub

    <TestMethod>
    Public Sub Roles_PorOmision_ElSupervisorNoTocaInventarioNiFiscalNiCompras()
        Dim s As String() = Roles.PorOmision(Roles.Supervisor)
        CollectionAssert.DoesNotContain(s, Permiso.Inventario)
        CollectionAssert.DoesNotContain(s, Permiso.Fiscal)
        CollectionAssert.DoesNotContain(s, Permiso.Compras)
        CollectionAssert.Contains(s, Permiso.Autorizar)
    End Sub

    <TestMethod>
    Public Sub Roles_PorOmision_ElContadorNoVende()
        CollectionAssert.DoesNotContain(Roles.PorOmision(Roles.Contador), Permiso.Vender)
        CollectionAssert.Contains(Roles.PorOmision(Roles.Contador), Permiso.Fiscal)
    End Sub

    <DataTestMethod>
    <DataRow("dar descuentos", "descontar")>
    <DataRow("sacar efectivo de la caja", "sacar_efectivo")>
    <DataRow("quitar productos ya marcados", "anular")>
    <DataRow("anular ventas", "anular")>
    <DataRow("hacer devoluciones", "devolver")>
    <DataRow("abrir el cajón", "autorizar")>
    <DataRow("", "autorizar")>
    Public Sub PermisoDeAccion_CadaAccionPideSuPermiso(accion As String, permisoEsperado As String)
        Assert.AreEqual(permisoEsperado, Seguridad.PermisoDeAccion(accion))
    End Sub

    ' ------------------------------------------------------------------ formas de pago

    <DataTestMethod>
    <DataRow("efectivo", "Efectivo")>
    <DataRow("TARJETA", "Tarjeta")>
    <DataRow("Transferencia", "Transferencia")>
    <DataRow("Credito", "Crédito")>
    <DataRow("CRÉDITO", "Crédito")>
    <DataRow("apartado", "Apartado")>
    Public Sub NombreMetodo_ComoSeGuarda(metodo As String, esperado As String)
        Assert.AreEqual(esperado, Ventas.NombreMetodo(metodo))
    End Sub

    <DataTestMethod>
    <DataRow("Bitcoin")>
    <DataRow("")>
    <DataRow("Cheque")>
    Public Sub NombreMetodo_DesconocidoEsNada(metodo As String)
        Assert.IsNull(Ventas.NombreMetodo(metodo))
    End Sub

    <DataTestMethod>
    <DataRow("Efectivo", True)>
    <DataRow("efectivo", True)>
    <DataRow("EFECTIVO", True)>
    <DataRow("Tarjeta", False)>
    <DataRow("", False)>
    Public Sub PagoVenta_EsEfectivoSinDistinguirMayusculas(metodo As String, esEfectivo As Boolean)
        Assert.AreEqual(esEfectivo, New PagoVenta(metodo, 10D).EsEfectivo)
    End Sub

    <TestMethod>
    Public Sub PagoVenta_SinReferencia_QuedaVacia()
        Assert.AreEqual("", New PagoVenta("Tarjeta", 10D, Nothing).Referencia)
        Assert.IsFalse(New PagoVenta(Nothing, 10D).EsEfectivo)
    End Sub

    ' ------------------------------------------------------------------ diagnóstico sin secretos

    <DataTestMethod>
    <DataRow("bd.clave=abc", "bd.clave=(oculta)")>
    <DataRow("Password = x", "Password =(oculta)")>
    <DataRow("escaner.token=abcd1234", "escaner.token=(oculta)")>
    <DataRow("bd.cifrado=QUJD", "bd.cifrado=(oculta)")>
    <DataRow("usuario.pwd=1", "usuario.pwd=(oculta)")>
    <DataRow("api.secreto=zz", "api.secreto=(oculta)")>
    <DataRow("bd.servidor=localhost", "bd.servidor=localhost")>
    <DataRow("[impresora]", "[impresora]")>
    <DataRow("=valor", "=valor")>
    <DataRow("negocio.nombre=Pulpería La Clave", "negocio.nombre=Pulpería La Clave")>
    Public Sub ConfiguracionSinSecretos_OcultaSoloLasClavesSensibles(linea As String, esperado As String)
        ' Se decide por el nombre de la clave, no por el valor: "La Clave" en el nombre del negocio se ve.
        Assert.AreEqual(esperado & vbCrLf, Diagnostico.ConfiguracionSinSecretos(linea))
    End Sub

    <TestMethod>
    Public Sub ConfiguracionSinSecretos_VariasLineasConCrLf()
        Dim texto As String = "[bd]" & vbCrLf & "bd.servidor=10.0.0.5" & vbCrLf & "bd.clave=secreta" & vbCrLf
        Dim r As String = Diagnostico.ConfiguracionSinSecretos(texto)
        StringAssert.Contains(r, "bd.servidor=10.0.0.5")
        StringAssert.Contains(r, "bd.clave=(oculta)")
        Assert.IsFalse(r.Contains("secreta"))
    End Sub

    ' ------------------------------------------------------------------ Excel

    <DataTestMethod>
    <DataRow(0, 100, "A100")>
    <DataRow(27, 9, "AB9")>
    <DataRow(701, 1, "ZZ1")>
    <DataRow(702, 1, "AAA1")>
    <DataRow(16383, 1048576, "XFD1048576")>
    Public Sub CeldaDeExcel_ColumnasEnLetras(columna As Integer, fila As Integer, esperado As String)
        Assert.AreEqual(esperado, Xlsx.Celda(columna, fila))
    End Sub

    <DataTestMethod>
    <DataRow("  'Ventas'  ", 1, "Ventas")>
    <DataRow("a:b\c/d?e*f[g]h", 1, "a-b-c-d-e-f-g-h")>
    <DataRow("---", 2, "Hoja2")>
    <DataRow("Ven" & vbTab & "tas", 1, "Ventas")>
    <DataRow("Créditos ñ", 1, "Créditos ñ")>
    Public Sub NombreHoja_ComoLoAceptaExcel(nombre As String, numero As Integer, esperado As String)
        Assert.AreEqual(esperado, Xlsx.NombreHoja(nombre, numero, New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)))
    End Sub

    <TestMethod>
    Public Sub NombreHoja_SinNombre_HojaConSuNumero()
        Assert.AreEqual("Hoja5", Xlsx.NombreHoja(Nothing, 5, New HashSet(Of String)()))
    End Sub

    <TestMethod>
    Public Sub NombreHoja_RepetidoDe31Letras_SeAchicaParaElNumero()
        Dim usados As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Dim largo As String = New String("v"c, 31)
        Assert.AreEqual(largo, Xlsx.NombreHoja(largo, 1, usados))
        Assert.AreEqual(New String("v"c, 27) & " (2)", Xlsx.NombreHoja(largo, 2, usados))
        Assert.AreEqual(New String("v"c, 27) & " (3)", Xlsx.NombreHoja(largo, 3, usados))
    End Sub

    <TestMethod>
    Public Sub NombreHoja_ExcelNoDistingueMayusculas()
        Dim usados As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Assert.AreEqual("Ventas", Xlsx.NombreHoja("Ventas", 1, usados))
        Assert.AreEqual("VENTAS (2)", Xlsx.NombreHoja("VENTAS", 2, usados))
    End Sub

    ' ------------------------------------------------------------------ nombres de archivo

    <DataTestMethod>
    <DataRow("a   b", "a b")>
    <DataRow("Factura.", "Factura")>
    <DataRow("a<b>c|d?e*f", "a-b-c-d-e-f")>
    <DataRow("Nota de crédito Ñ", "Nota de crédito Ñ")>
    <DataRow("  Corte  de  caja  ", "Corte de caja")>
    <DataRow("", "Documento")>
    <DataRow("..", "Documento")>
    Public Sub Limpio_NombreDeArchivoValido(nombre As String, esperado As String)
        Assert.AreEqual(esperado, Documentos.Limpio(nombre))
    End Sub

    <TestMethod>
    Public Sub Limpio_SinNombre_Documento()
        Assert.AreEqual("Documento", Documentos.Limpio(Nothing))
    End Sub

    <TestMethod>
    Public Sub Limpio_NombreMuyLargo_SeCortaA120()
        Assert.AreEqual(120, Documentos.Limpio(New String("a"c, 200)).Length)
        ' Si el corte cae en un espacio, no queda colgando al final.
        Dim conEspacio As String = New String("b"c, 119) & " " & New String("c"c, 50)
        Assert.AreEqual(New String("b"c, 119), Documentos.Limpio(conEspacio))
    End Sub

    ' ------------------------------------------------------------------ nombres en botones

    <TestMethod>
    Public Sub TextoQueCabe_UnNombreCortoQuedaIgual()
        Using f As New Font("Segoe UI", 9.0F)
            Assert.AreEqual("Coca Cola 600 ml", Ui.TextoQueCabe("Coca Cola 600 ml", f, 400, 2))
            Assert.AreEqual("", Ui.TextoQueCabe("", f, 100, 1))
        End Using
    End Sub

    <TestMethod>
    Public Sub TextoQueCabe_UnNombreLargoSeCortaPorPalabrasYCabe()
        Dim nombre As String = "Laptop HP Pavilion 15.6 Ryzen 5 16 GB 512 GB SSD con Windows 11 Home y garantía de dos años"
        Using f As New Font("Segoe UI", 9.0F)
            Dim r As String = Ui.TextoQueCabe(nombre, f, 100, 2)
            StringAssert.EndsWith(r, "…")
            Dim sinPuntos As String = r.Substring(0, r.Length - 1)
            Assert.IsTrue(sinPuntos.Length > 0)
            StringAssert.StartsWith(nombre, sinPuntos)
            Assert.AreEqual(" "c, nombre(sinPuntos.Length), "Se corta entre palabras: """ & r & """")
            Dim flags As TextFormatFlags = TextFormatFlags.WordBreak Or TextFormatFlags.TextBoxControl Or TextFormatFlags.NoPrefix
            Dim alto As Integer = TextRenderer.MeasureText("Ag", f, New Size(100, Integer.MaxValue), flags).Height * 2
            Assert.IsTrue(TextRenderer.MeasureText(r, f, New Size(100, Integer.MaxValue), flags).Height <= alto)
        End Using
    End Sub

    <TestMethod>
    Public Sub TextoQueCabe_UnaPalabraQueNoEntraSeCortaPorLetras()
        Dim palabra As String = "Supercalifragilisticoespialidoso"
        Using f As New Font("Segoe UI", 9.0F)
            Dim r As String = Ui.TextoQueCabe(palabra, f, 60, 1)
            StringAssert.EndsWith(r, "…")
            StringAssert.StartsWith(palabra, r.Substring(0, r.Length - 1))
            Assert.IsTrue(r.Length < palabra.Length)
            Assert.IsTrue(TextRenderer.MeasureText(r, f).Width <= 60)
        End Using
    End Sub

    <TestMethod>
    Public Sub TextoQueCabe_NoDejaUnaComaAntesDeLosPuntos()
        Using f As New Font("Segoe UI", 9.0F)
            Dim ancho As Integer = TextRenderer.MeasureText("Arroz…", f).Width + 2
            Dim r As String = Ui.TextoQueCabe("Arroz, frijoles rojos de seda", f, ancho, 1)
            Assert.AreEqual("Arroz…", r)
        End Using
    End Sub

    ' ------------------------------------------------------------------ lector de códigos en el efectivo

    <DataTestMethod>
    <DataRow(5, 10, False)>
    <DataRow(6, 10, True)>
    <DataRow(6, 35, True)>
    <DataRow(6, 36, False)>
    <DataRow(20, 1, True)>
    <DataRow(1, 0, False)>
    Public Sub DetectorRafaga_SeisTeclasA35MsOMenos(teclas As Integer, intervaloMs As Integer, pareceLector As Boolean)
        Dim d As New DetectorRafaga()
        For i As Integer = 0 To teclas - 1
            d.Tecla(5000L + i * intervaloMs)
        Next
        Assert.AreEqual(pareceLector, d.PareceLector)
    End Sub

    <TestMethod>
    Public Sub DetectorRafaga_ElMinimoSeConfigura()
        Dim d As New DetectorRafaga() With {.MinimoTeclas = 3, .MaximoEntreTeclasMs = 100}
        d.Tecla(0) : d.Tecla(90) : d.Tecla(180)
        Assert.IsTrue(d.PareceLector)
    End Sub

    <DataTestMethod>
    <DataRow("2000", "100", False)>
    <DataRow("2000.01", "100", True)>
    <DataRow("1010", "10", False)>
    <DataRow("1010.01", "10", True)>
    <DataRow("1000", "0", False)>
    <DataRow("1000.01", "0", True)>
    <DataRow("115", "115", False)>
    Public Sub MontoAbsurdo_MasDe20VecesYMasDe1000DeDiferencia(recibido As String, total As String, absurdo As Boolean)
        Assert.AreEqual(absurdo, DetectorRafaga.MontoAbsurdo(D(recibido), D(total)))
    End Sub

End Class
