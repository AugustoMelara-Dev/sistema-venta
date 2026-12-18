Imports System.Net
Imports System.Text

''' <summary>
''' Escribe lo que dejó el recorrido de pantallas: index.html (hoja con todas las capturas, para revisar
''' a ojo) y resumen.md (problemas por pantalla, tiempos y mensajes), en docs/consolidacion/capturas/.
''' </summary>
Friend NotInheritable Class Informe

    Private Sub New()
    End Sub

    Public Shared Sub Escribir(carpeta As String, revisiones As List(Of PruebasPantallas.Revision), mensajes As List(Of String), foco As List(Of String))
        IO.Directory.CreateDirectory(carpeta)
        EscribirHtml(carpeta, revisiones)
        EscribirResumen(carpeta, revisiones, mensajes, foco)
    End Sub

    Private Shared Function H(texto As String) As String
        Return WebUtility.HtmlEncode(If(texto, ""))
    End Function

    Private Shared Sub EscribirHtml(carpeta As String, revisiones As List(Of PruebasPantallas.Revision))
        Dim sb As New StringBuilder()
        sb.AppendLine("<!DOCTYPE html><html lang=""es""><head><meta charset=""utf-8""><title>Pantallas del Sistema de Venta</title>")
        sb.AppendLine("<style>body{font:14px 'Segoe UI',sans-serif;margin:24px;background:#f3f4f6;color:#111827}h1{font-size:22px}" &
                      "h2{font-size:17px;margin:32px 0 8px}.grid{display:grid;grid-template-columns:repeat(auto-fill,minmax(420px,1fr));gap:16px}" &
                      "figure{margin:0;background:#fff;border:1px solid #d1d5db;border-radius:8px;padding:8px}figure img{width:100%;height:auto;display:block;border:1px solid #e5e7eb}" &
                      "figcaption{margin-top:6px}.mal{color:#b91c1c}.bien{color:#047857}ul{margin:4px 0 0 18px;padding:0}li{margin:2px 0}</style></head><body>")
        Dim total As Integer = revisiones.Count
        Dim conProblemas As Integer = revisiones.Where(Function(r) r.Problemas.Count > 0 OrElse r.Errores.Count > 0).Count()
        sb.AppendLine("<h1>Pantallas del Sistema de Venta</h1>")
        sb.AppendLine("<p>Generado por <code>Pruebas/PruebasPantallas.vb</code> el " & DateTime.Now.ToString("yyyy-MM-dd HH:mm") & ". " &
                      total & " revisiones, " & conProblemas & " con algo que revisar. Cada captura se tomó fuera de la pantalla.</p>")
        For Each grupo In revisiones.Where(Function(r) r.Captura <> "" OrElse r.Errores.Count > 0).GroupBy(Function(r) r.Pantalla)
            sb.AppendLine("<h2>" & H(grupo.Key) & "</h2><div class=""grid"">")
            For Each r As PruebasPantallas.Revision In grupo
                sb.AppendLine("<figure>")
                If r.Captura <> "" Then sb.AppendLine("<a href=""" & H(r.Captura) & """><img loading=""lazy"" src=""" & H(r.Captura) & """ alt=""" & H(r.Pantalla & " " & r.Estado & " " & r.Tamano) & """></a>")
                sb.Append("<figcaption><b>" & H(If(r.Estado = "vacia", "base vacía", "con datos")) & If(r.Tamano = "", "", " · " & H(r.Tamano)) & "</b> · " & r.Milisegundos & " ms")
                If r.Problemas.Count = 0 AndAlso r.Errores.Count = 0 Then
                    sb.Append(" · <span class=""bien"">sin problemas</span>")
                Else
                    sb.Append("<ul>")
                    For Each e As String In r.Errores
                        sb.Append("<li class=""mal"">" & H(e) & "</li>")
                    Next
                    For Each p As ProblemaPantalla In r.Problemas
                        sb.Append("<li>" & H(p.Tipo) & ": " & H(p.Donde) & " <small>(" & H(p.Detalle) & ")</small></li>")
                    Next
                    sb.Append("</ul>")
                End If
                sb.AppendLine("</figcaption></figure>")
            Next
            sb.AppendLine("</div>")
        Next
        sb.AppendLine("</body></html>")
        IO.File.WriteAllText(IO.Path.Combine(carpeta, "index.html"), sb.ToString(), New UTF8Encoding(False))
    End Sub

    Private Shared Sub EscribirResumen(carpeta As String, revisiones As List(Of PruebasPantallas.Revision), mensajes As List(Of String), foco As List(Of String))
        Dim sb As New StringBuilder()
        sb.AppendLine("# Recorrido de pantallas")
        sb.AppendLine()
        sb.AppendLine("Generado el " & DateTime.Now.ToString("yyyy-MM-dd HH:mm") & ".")
        sb.AppendLine()
        Dim conCaptura = revisiones.Where(Function(r) r.Captura <> "").ToList()
        sb.AppendLine("- Revisiones: " & revisiones.Count & " (con captura: " & conCaptura.Count & ")")
        sb.AppendLine("- Pantallas y diálogos distintos: " & revisiones.Select(Function(r) r.Pantalla).Distinct().Count())
        sb.AppendLine("- Con errores al abrir: " & revisiones.Where(Function(r) r.Errores.Count > 0).Count())
        sb.AppendLine("- Problemas de calidad (sumando tamaños y estados): " & revisiones.Sum(Function(r) r.Problemas.Count))
        sb.AppendLine("- Veces que una ventana de las pruebas quedó en primer plano: " & foco.Count)
        sb.AppendLine()
        sb.AppendLine("## Problemas por tipo")
        sb.AppendLine()
        For Each g In revisiones.SelectMany(Function(r) r.Problemas).GroupBy(Function(p) p.Tipo).OrderByDescending(Function(x) x.Count())
            sb.AppendLine("- " & g.Key & ": " & g.Count())
        Next
        sb.AppendLine()
        sb.AppendLine("## Tiempo de apertura en 1366x768 con datos (ms)")
        sb.AppendLine()
        sb.AppendLine("Mediana de cinco aperturas seguidas; la primera incluye compilar el código de la pantalla. " &
                      "Uso del procesador de todo el equipo: " & If(PruebasPantallas.CargaEquipo = "", "no se pudo medir", PruebasPantallas.CargaEquipo) & ".")
        sb.AppendLine()
        sb.AppendLine("| Pantalla | Mediana | Primera vez | Todas |")
        sb.AppendLine("| --- | ---: | ---: | --- |")
        For Each t In PruebasPantallas.Tiempos.OrderByDescending(Function(x) PruebasPantallas.Mediana(x.Value))
            sb.AppendLine("| " & t.Key & " | " & PruebasPantallas.Mediana(t.Value) & " | " & t.Value(0) & " | " & String.Join(" ", t.Value) & " |")
        Next
        sb.AppendLine()
        sb.AppendLine("## Tiempo de apertura en el recorrido (una vez, el menor de los tamaños)")
        sb.AppendLine()
        sb.AppendLine("| Pantalla | Estado | ms |")
        sb.AppendLine("| --- | --- | ---: |")
        For Each g In revisiones.Where(Function(r) r.Tamano <> "").GroupBy(Function(r) r.Pantalla & "|" & r.Estado).OrderByDescending(Function(x) x.Min(Function(r) r.Milisegundos))
            Dim partes As String() = g.Key.Split("|"c)
            sb.AppendLine("| " & partes(0) & " | " & partes(1) & " | " & g.Min(Function(r) r.Milisegundos) & " |")
        Next
        sb.AppendLine()
        sb.AppendLine("## Errores al abrir")
        sb.AppendLine()
        For Each r In revisiones.Where(Function(x) x.Errores.Count > 0)
            For Each e As String In r.Errores
                sb.AppendLine("- " & r.Pantalla & " [" & r.Estado & " " & r.Tamano & "]: " & e)
            Next
        Next
        sb.AppendLine()
        sb.AppendLine("## Mensajes que se mostraron")
        sb.AppendLine()
        For Each m As String In mensajes.Distinct()
            sb.AppendLine("- " & m)
        Next
        sb.AppendLine()
        sb.AppendLine("## Detalle por pantalla")
        For Each g In revisiones.Where(Function(r) r.Problemas.Count > 0).GroupBy(Function(r) r.Pantalla)
            sb.AppendLine()
            sb.AppendLine("### " & g.Key)
            sb.AppendLine()
            For Each p In g.SelectMany(Function(r) r.Problemas.Select(Function(x) New With {r.Estado, r.Tamano, x})).
                    GroupBy(Function(x) x.x.Tipo & " | " & x.x.Donde)
                sb.AppendLine("- " & p.Key & " — en " & String.Join(", ", p.Select(Function(x) x.Estado & " " & x.Tamano).Distinct()) & " (" & p.First().x.Detalle & ")")
            Next
        Next
        IO.File.WriteAllText(IO.Path.Combine(carpeta, "resumen.md"), sb.ToString(), New UTF8Encoding(False))
    End Sub

End Class
