Imports System.IO

''' <summary>
''' Copias de seguridad: ver cuándo se hizo la última, hacer una ahora, elegir dónde se
''' guardan y restaurar una. Solo para administradores.
''' </summary>
Public Class PantallaRespaldos
    Inherits Form

    Private ReadOnly _estado As Label
    Private ReadOnly _carpeta As Label
    Private ReadOnly _grilla As DataGridView
    Private ReadOnly _btnCopiar As Button
    Private ReadOnly _btnRestaurar As Button

    Public Sub New()
        Ui.IniciarPantalla(Me)
        Text = "Copias de seguridad"

        Dim titulo As Label = Ui.Titulo("Copias de seguridad")
        _estado = Ui.Etiqueta("", True, 9.5F)
        _estado.Dock = DockStyle.Top
        _estado.Height = 22

        ' ---- Tarjeta superior: dónde se guardan y acciones
        Dim tarjeta As Panel = Ui.Tarjeta()
        tarjeta.Dock = DockStyle.Top
        tarjeta.Height = 150
        tarjeta.Padding = New Padding(20, 14, 20, 14)

        Dim explica As Label = Ui.Etiqueta(
            "El sistema hace una copia al empezar el día y otra al cerrar la caja. Guárdelas en otro disco, " &
            "una memoria USB o una carpeta que se sincronice con la nube: si esta computadora falla, ahí están sus datos.",
            False, 9.5F)
        explica.Dock = DockStyle.Top : explica.Height = 42
        _carpeta = Ui.Etiqueta("", True, 9.0F)
        _carpeta.Dock = DockStyle.Top : _carpeta.Height = 26
        ' La ruta completa se ve siempre: si no cabe en una línea, la etiqueta crece a dos o tres.
        Dim ajustar As EventHandler = Sub(s As Object, e As EventArgs)
                                          Dim alto As Integer = _carpeta.GetPreferredSize(New Size(Math.Max(1, _carpeta.Width), 0)).Height + 6
                                          If _carpeta.Height <> alto Then _carpeta.Height = alto
                                      End Sub
        AddHandler _carpeta.Resize, ajustar
        AddHandler _carpeta.TextChanged, ajustar

        _btnCopiar = Ui.Boton("Hacer copia ahora", Ui.EstiloBoton.Primario, Tema.IcoGuardar, 170)
        Dim btnCarpeta As Button = Ui.Boton("Cambiar carpeta", Ui.EstiloBoton.Secundario, Tema.IcoEditar, 150)
        Dim btnAbrir As Button = Ui.Boton("Abrir carpeta", Ui.EstiloBoton.Secundario, Tema.IcoVer, 140)
        Dim btnSegunda As Button = Ui.Boton("Segunda copia…", Ui.EstiloBoton.Secundario, Tema.IcoGuardar, 160)
        _btnProbar = Ui.Boton("Probar la última copia", Ui.EstiloBoton.Secundario, Tema.IcoVer, 200)
        AddHandler _btnProbar.Click, AddressOf ProbarCopia
        AddHandler _btnCopiar.Click, AddressOf HacerCopia
        AddHandler btnCarpeta.Click, AddressOf CambiarCarpeta
        AddHandler btnAbrir.Click, AddressOf AbrirCarpeta
        AddHandler btnSegunda.Click, AddressOf CambiarSegunda
        Dim acciones As FlowLayoutPanel = Ui.Fila(40, _btnCopiar, btnCarpeta, btnAbrir, btnSegunda, _btnProbar)
        _prueba = Ui.Etiqueta("", True, 9.0F)
        _prueba.Dock = DockStyle.Top : _prueba.Height = 24
        _prueba.AutoEllipsis = True
        tarjeta.Height = 176

        tarjeta.Controls.Add(acciones)
        tarjeta.Controls.Add(Ui.Espacio(8))
        tarjeta.Controls.Add(_prueba)
        tarjeta.Controls.Add(_carpeta)
        tarjeta.Controls.Add(explica)

        ' ---- Lista de copias
        Dim lista As Panel = Ui.Tarjeta()
        lista.Dock = DockStyle.Fill
        Dim cabeza As New Panel()
        cabeza.Dock = DockStyle.Top : cabeza.Height = 38
        Dim lblLista As Label = Ui.Etiqueta("Copias guardadas", False, 10.5F, True)
        lblLista.Dock = DockStyle.Fill
        _btnRestaurar = Ui.Boton("Restaurar…", Ui.EstiloBoton.Peligro, Tema.IcoHistorial, 140)
        _btnRestaurar.Dock = DockStyle.Right
        AddHandler _btnRestaurar.Click, AddressOf Restaurar
        cabeza.Controls.Add(lblLista)
        cabeza.Controls.Add(_btnRestaurar)

        _grilla = Ui.Grilla()
        _grilla.AccessibleName = "Copias guardadas"
        Tema.MensajeVacia(_grilla, "Todavía no hay copias. Use ""Hacer copia ahora"".")

        lista.Controls.Add(_grilla)
        lista.Controls.Add(Ui.Espacio(6))
        lista.Controls.Add(cabeza)

        Controls.Add(lista)
        Controls.Add(Ui.Espacio(16))
        Controls.Add(tarjeta)
        Controls.Add(Ui.Espacio(10))
        Controls.Add(_estado)
        Controls.Add(titulo)
        Ui.TerminarPantalla(Me)
    End Sub

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        Cargar()
    End Sub

    Private Sub Cargar()
        _carpeta.Text = "Se guardan en: " & AppConfig.RespaldoCarpeta & "   (se conservan las últimas " & AppConfig.RespaldoConservar.ToString() & ")" &
                        If(AppConfig.RespaldoCarpeta2 <> "", "   ·   y también en: " & AppConfig.RespaldoCarpeta2, "   ·   sin segunda copia")
        Dim t As New DataTable()
        t.Columns.Add("Fecha", GetType(DateTime))
        t.Columns.Add("Tipo", GetType(String))
        t.Columns.Add("Tamaño", GetType(String))
        t.Columns.Add("Archivo", GetType(String))
        Dim copias As List(Of FileInfo) = Nothing
        Try
            copias = Respaldo.Copias()
        Catch ex As Exception
            BD.Registrar(ex)
            copias = New List(Of FileInfo)()
        End Try
        For Each f As FileInfo In copias
            t.Rows.Add(f.LastWriteTime, Tipo(f.Name), Math.Max(1L, f.Length \ 1024).ToString("N0") & " KB", f.FullName)
        Next
        _grilla.DataSource = t
        If _grilla.Columns.Contains("Archivo") Then _grilla.Columns("Archivo").Visible = False
        If _grilla.Columns.Contains("Fecha") Then _grilla.Columns("Fecha").DefaultCellStyle.Format = "dd/MM/yyyy  HH:mm"

        If copias.Count = 0 Then
            _estado.Text = "Todavía no hay ninguna copia de seguridad."
            _estado.ForeColor = Tema.Peligro
        Else
            Dim horas As Double = (DateTime.Now - copias(0).LastWriteTime).TotalHours
            _estado.Text = "Última copia: " & copias(0).LastWriteTime.ToString("dd/MM/yyyy 'a las' HH:mm")
            _estado.ForeColor = If(horas <= 26, Tema.Exito, Tema.Peligro)
            If horas > 26 Then _estado.Text &= "  —  ¡HACE MÁS DE UN DÍA QUE NO SE HACE UNA COPIA!"
            If Respaldo.ErrorSegundaCarpeta <> "" Then
                _estado.Text &= "  —  " & Respaldo.ErrorSegundaCarpeta
                _estado.ForeColor = Tema.Peligro
            End If
        End If
        MostrarPrueba(Respaldo.UltimaPrueba())
        _btnRestaurar.Enabled = True
    End Sub

    Private ReadOnly _prueba As Label
    Private ReadOnly _btnProbar As Button

    Private Sub MostrarPrueba(r As ResultadoPrueba)
        If r Is Nothing Then
            _prueba.Text = "Una vez por semana el sistema prueba la última copia (la lee entera como si fuera a restaurarla, sin tocar sus datos). Todavía no se probó ninguna."
            _prueba.ForeColor = Tema.Tenue
        ElseIf r.Ok Then
            _prueba.Text = "Última prueba: " & r.Fecha.ToString("dd/MM/yyyy HH:mm") & ", copia " & r.Archivo & ": " & r.Mensaje
            _prueba.ForeColor = Tema.Exito
        Else
            _prueba.Text = "LA ÚLTIMA PRUEBA FALLÓ (" & r.Fecha.ToString("dd/MM/yyyy HH:mm") & If(r.Archivo = "", "", ", copia " & r.Archivo) & "): " & r.Mensaje
            _prueba.ForeColor = Tema.Peligro
        End If
    End Sub

    ''' <summary>Prueba ahora la copia más nueva, sin congelar la pantalla (con muchos datos tarda).</summary>
    Private Async Sub ProbarCopia(sender As Object, e As EventArgs)
        _btnProbar.Enabled = False
        _prueba.Text = "Probando la última copia…"
        _prueba.ForeColor = Tema.Tenue
        Try
            Dim r As ResultadoPrueba = Await Task.Run(Function() Respaldo.ProbarUltima())
            If IsDisposed Then Return
            MostrarPrueba(r)
            If Not r.Ok Then Util.Advertir("La copia no pasó la prueba: " & r.Mensaje & vbCrLf & "Haga una copia nueva y pruébela otra vez.", "Copias de seguridad")
        Finally
            If Not IsDisposed Then _btnProbar.Enabled = True
        End Try
    End Sub

    Private Shared Function Tipo(nombre As String) As String
        If nombre.Contains("_cierre-caja") Then Return "Al cerrar la caja"
        If nombre.Contains("_diaria") Then Return "Automática diaria"
        If nombre.Contains("_antes-de-restaurar") Then Return "Antes de restaurar"
        Return "Manual"
    End Function

    Private Sub HacerCopia(sender As Object, e As EventArgs)
        _btnCopiar.Enabled = False
        Cursor = Cursors.WaitCursor
        Try
            Respaldo.CrearEnCarpeta("manual")
            Cargar()
        Catch ex As Exception
            Util.Advertir("No se pudo hacer la copia. " & BD.MensajeError(ex, "Revise que la carpeta exista y que se pueda escribir en ella."), "Copias de seguridad")
        Finally
            Cursor = Cursors.Default
            _btnCopiar.Enabled = True
        End Try
    End Sub

    Private Sub CambiarCarpeta(sender As Object, e As EventArgs)
        Using d As New FolderBrowserDialog()
            d.Description = "Elija dónde guardar las copias de seguridad (mejor otro disco, una memoria USB o una carpeta en la nube)."
            d.SelectedPath = AppConfig.RespaldoCarpeta
            If Ui.MostrarModal(d, Me) <> DialogResult.OK Then Return
            AppConfig.RespaldoCarpeta = d.SelectedPath
            AppConfig.Guardar()
        End Using
        Cargar()
    End Sub

    ''' <summary>Elige (o quita) la segunda carpeta donde se repite cada copia.</summary>
    Private Sub CambiarSegunda(sender As Object, e As EventArgs)
        If AppConfig.RespaldoCarpeta2 <> "" Then
            Dim r As DialogResult = Ui.Mensaje(Me, "Las copias también se guardan en:" & vbCrLf & AppConfig.RespaldoCarpeta2 & vbCrLf & vbCrLf &
                           "¿Quiere elegir otra carpeta? (No = dejar de guardar la segunda copia)", "Segunda copia",
                           MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question)
            If r = DialogResult.Cancel Then Return
            If r = DialogResult.No Then
                AppConfig.RespaldoCarpeta2 = ""
                AppConfig.Guardar()
                Cargar()
                Return
            End If
        End If
        Using d As New FolderBrowserDialog()
            d.Description = "Elija una segunda carpeta para repetir cada copia (una memoria USB, otro disco o una carpeta en la nube)."
            If AppConfig.RespaldoCarpeta2 <> "" Then d.SelectedPath = AppConfig.RespaldoCarpeta2
            If Ui.MostrarModal(d, Me) <> DialogResult.OK Then Return
            AppConfig.RespaldoCarpeta2 = d.SelectedPath
            AppConfig.Guardar()
        End Using
        Cargar()
    End Sub

    Private Sub AbrirCarpeta(sender As Object, e As EventArgs)
        Try
            Dim c As String = AppConfig.RespaldoCarpeta
            If Not Directory.Exists(c) Then Directory.CreateDirectory(c)
            Process.Start("explorer.exe", """" & c & """")
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex, "No se pudo abrir la carpeta."), "Copias de seguridad")
        End Try
    End Sub

    Private Sub Restaurar(sender As Object, e As EventArgs)
        ' Se restaura la copia elegida en la lista, o se busca un archivo (por ejemplo, en una memoria USB).
        Dim archivo As String = ""
        If _grilla.CurrentRow IsNot Nothing Then archivo = Convert.ToString(_grilla.CurrentRow.Cells("Archivo").Value)
        If archivo = "" OrElse Not File.Exists(archivo) Then
            Using d As New OpenFileDialog()
                d.Title = "Elija la copia de seguridad que quiere restaurar"
                d.Filter = "Copias de seguridad (*" & Respaldo.Extension & ")|*" & Respaldo.Extension
                d.InitialDirectory = AppConfig.RespaldoCarpeta
                If Ui.MostrarModal(d, Me) <> DialogResult.OK Then Return
                archivo = d.FileName
            End Using
        End If

        Dim fecha As DateTime
        Dim pierde As String = ""
        Dim otraTienda As Boolean = False
        Try
            Dim ds As DataSet = Respaldo.Leer(archivo)
            fecha = Respaldo.FechaDe(ds)
            If Respaldo.VersionDe(ds) > BD.VersionEsquema Then
                Util.Advertir("Esa copia es de una versión más nueva del programa. Instale esa versión antes de restaurarla.", "Restaurar")
                Return
            End If
            pierde = Respaldo.QueSePierde(ds)
            otraTienda = Respaldo.EsDeOtraTienda(ds)
        Catch ex As Exception
            Util.Advertir(BD.MensajeError(ex), "Restaurar")
            Return
        End Try
        If otraTienda AndAlso Not Ui.Confirmar(Me, "Copia de otro negocio",
            "Esta copia NO es de este negocio: es de otra base de datos. Si la restaura, se borra todo lo de este negocio (ventas, productos, usuarios) y queda lo de la copia." & vbCrLf & vbCrLf &
            "Siga solo si está recuperando el sistema en una computadora nueva o sabe lo que hace.", "Sí, es la copia correcta", True) Then Return

        Dim texto As String = "Se van a reemplazar TODOS los datos actuales (productos, ventas, caja, usuarios…) por los de la copia del " &
                              fecha.ToString("dd/MM/yyyy 'a las' HH:mm") & "." & vbCrLf & vbCrLf &
                              "Lo que se haya hecho después de esa fecha se perderá." & If(pierde <> "", " " & pierde, "") &
                              " Antes de empezar se guarda una copia del estado actual, por si se equivoca de archivo." & vbCrLf & vbCrLf &
                              "Mientras se restaura, ninguna caja puede cobrar."
        If Not Ui.Confirmar(Me, "Restaurar copia", texto, "Restaurar copia", True) Then Return

        Cursor = Cursors.WaitCursor
        Try
            Respaldo.Restaurar(archivo, otraTienda)
        Catch ex As Exception
            Cursor = Cursors.Default
            Util.Advertir("No se restauró la copia; los datos siguen como estaban." & vbCrLf & BD.MensajeError(ex), "Restaurar")
            Return
        End Try
        Cursor = Cursors.Default
        Util.Informar("Copia restaurada. Ahora se cerrará la sesión: vuelva a entrar con un usuario de esa copia.", "Restaurar")
        Dim principal As VentanaPrincipal = TryCast(TopLevelControl, VentanaPrincipal)
        If principal IsNot Nothing Then principal.CerrarSesion()
    End Sub

End Class
