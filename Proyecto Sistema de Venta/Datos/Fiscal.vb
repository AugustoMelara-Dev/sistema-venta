Imports System.Globalization
Imports System.Text.RegularExpressions
Imports MySql.Data.MySqlClient

''' <summary>Documento fiscal emitido (en Honduras, una factura con CAI). Lo emitido no cambia.</summary>
Public Class DocumentoFiscal
    ''' <summary>"01" factura (código del SAR).</summary>
    Public TipoDocumento As String = "01"
    ''' <summary>Número completo, por ejemplo 000-001-01-00000001.</summary>
    Public Numero As String = ""
    Public Correlativo As Integer
    Public Cai As String = ""
    Public FechaLimite As Date
    Public RangoDesde As String = ""
    Public RangoHasta As String = ""
    Public EmisorNombre As String = ""
    Public EmisorRtn As String = ""
    Public ClienteNombre As String = ""
    Public ClienteRtn As String = ""
    ''' <summary>Emitida o Anulada.</summary>
    Public Estado As String = "Emitida"
    ''' <summary>En una nota de crédito, el número de la factura que modifica.</summary>
    Public DocumentoReferencia As String = ""
End Class

''' <summary>
''' Lo que cambia de un país a otro al facturar: cómo se numera, qué identificación fiscal se
''' pide, qué se guarda y qué avisos hay que dar. Las ventas, la caja y el inventario no saben
''' nada de esto: solo llaman a Emitir dentro de la transacción de la venta.
''' Para otro país se agrega otra clase que implemente esta interfaz (ver Fiscal.ProveedorPara).
''' </summary>
Public Interface IProveedorFiscal
    ''' <summary>Código del país (ISO 3166), por ejemplo "HN".</summary>
    ReadOnly Property Pais As String
    ''' <summary>Nombre de la identificación fiscal ("RTN" en Honduras).</summary>
    ReadOnly Property NombreIdentificacion As String
    Function IdentificacionValida(texto As String) As Boolean
    ''' <summary>
    ''' Reserva el número y guarda el documento. Corre dentro de la transacción de la venta:
    ''' si la venta no se confirma, el número tampoco se usa.
    ''' </summary>
    Function Emitir(cn As MySqlConnection, tx As MySqlTransaction, ventaId As Integer, t As DatosTicket) As DocumentoFiscal
    ''' <summary>
    ''' Emite la nota de crédito de una devolución (con los montos devueltos en t), que hace
    ''' referencia a la factura de la venta. Corre dentro de la transacción de la devolución.
    ''' </summary>
    Function EmitirNotaCredito(cn As MySqlConnection, tx As MySqlTransaction, ventaId As Integer, devolucionId As Integer,
                               factura As DocumentoFiscal, t As DatosTicket) As DocumentoFiscal
    ''' <summary>Avisos para el administrador (autorización por vencer, pocos números…). Vacío si todo está bien.</summary>
    Function Avisos() As List(Of String)
    Function MontoEnLetras(total As Decimal) As String
End Interface

''' <summary>
''' Facturación fiscal. Se activa por país en la tabla "ajustes" (igual para todas las cajas):
''' sin país, el sistema vende como siempre, con el número de venta como comprobante.
''' Cada caja indica en config.ini su establecimiento y punto de emisión.
''' </summary>
Public Module Fiscal

    Public Const Honduras As String = "HN"

    Private _cargado As Boolean
    Private _pais As String = ""
    Private _tasaGeneral As Decimal
    Private _tasaEspecial As Decimal
    Private _tasaSinFactura As Decimal
    Private _descuento As Decimal
    Private _preciosConIsv As Boolean

    Public Const ClavePreciosConIsv As String = "precios.con_isv"

    ''' <summary>Vuelve a leer de la base el país y las tasas (por ejemplo, al abrir Ventas).</summary>
    Public Sub Recargar()
        _pais = LeerAjuste("fiscal.pais", "").Trim().ToUpperInvariant()
        _tasaGeneral = DecimalDe(LeerAjuste("impuesto.general", "15"))
        _tasaEspecial = DecimalDe(LeerAjuste("impuesto.especial", "18"))
        _tasaSinFactura = DecimalDe(LeerAjuste("venta.impuesto", "0"))
        _descuento = DecimalDe(LeerAjuste("venta.descuento", "0"))
        _preciosConIsv = LeerAjuste(ClavePreciosConIsv, "0") = "1"
        _cargado = True
    End Sub

    Private Sub Asegurar()
        If Not _cargado Then Recargar()
    End Sub

    ''' <summary>País con facturación fiscal activa, o "" si no se factura con autorización.</summary>
    Public ReadOnly Property Pais As String
        Get
            Asegurar()
            Return _pais
        End Get
    End Property

    ''' <summary>País ya leído, sin consultar la base ("" si todavía no se leyó). Para imprimir.</summary>
    Public ReadOnly Property PaisEnMemoria As String
        Get
            Return If(_cargado, _pais, "")
        End Get
    End Property

    Public ReadOnly Property Activo As Boolean
        Get
            Return Proveedor() IsNot Nothing
        End Get
    End Property

    Public Function Proveedor() As IProveedorFiscal
        Return ProveedorPara(Pais)
    End Function

    Public Function ProveedorPara(pais As String) As IProveedorFiscal
        Select Case If(pais, "").Trim().ToUpperInvariant()
            Case Honduras : Return New FiscalHonduras()
            Case Else : Return Nothing
        End Select
    End Function

    ''' <summary>
    ''' Tasas que se usan para vender. Con facturación fiscal, las de la base (iguales en todas
    ''' las cajas); sin ella, el impuesto único de la tabla ajustes (también igual en todas las
    ''' cajas) para los dos tipos.
    ''' </summary>
    Public Sub Tasas(ByRef general As Decimal, ByRef especial As Decimal)
        If Activo Then
            general = _tasaGeneral
            especial = _tasaEspecial
        Else
            general = _tasaSinFactura
            especial = _tasaSinFactura
        End If
    End Sub

    ''' <summary>True si los precios de los productos ya traen el ISV, leído en el último Recargar.</summary>
    Public ReadOnly Property PreciosConIsv As Boolean
        Get
            Asegurar()
            Return _preciosConIsv
        End Get
    End Property

    Friend Function PreciosConIsvEn(cn As MySqlConnection, tx As MySqlTransaction) As Boolean
        Return LeerAjusteEn(cn, tx, ClavePreciosConIsv, "0") = "1"
    End Function

    ''' <summary>
    ''' Pasa todos los precios a "con ISV incluido" (o de vuelta a "sin ISV"): cada precio y precio
    ''' por mayor de los productos gravados se multiplica (o divide) por 1 + su tasa, al centavo,
    ''' y la opción vale para todas las cajas. Solo un administrador, y no con apartados pendientes
    ''' (se apartaron con los precios del otro modo). Devuelve cuántos productos cambiaron.
    ''' </summary>
    Public Function CambiarPreciosConIsv(incluir As Boolean) As Integer
        Seguridad.ExigirAdministrador("cambiar cómo se escriben los precios")
        Dim cambiados As Integer
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Try
                    If PreciosConIsvEn(cn, tx) = incluir Then
                        tx.Rollback()
                        Return 0
                    End If
                    If Convert.ToInt64(BD.ConsultarEn(cn, tx, "SELECT COUNT(*) FROM apartados WHERE estado = 'Pendiente'").Rows(0)(0)) > 0 Then
                        Throw New InvalidOperationException("Hay apartados pendientes con los precios de ahora. Entréguelos o cancélelos antes de cambiar.")
                    End If
                    Dim g, e As Decimal
                    Ventas.TasasEn(cn, tx, g, e)
                    If g <= 0D AndAlso e <= 0D Then Throw New InvalidOperationException("No hay ISV configurado: no hay nada que incluir en los precios.")
                    For Each par In New Dictionary(Of String, Decimal) From {{Impuestos.General, g}, {Impuestos.Especial, e}}
                        Dim factor As String = If(incluir, "* (100 + @t) / 100", "* 100 / (100 + @t)")
                        cambiados += BD.EjecutarEn(cn, tx,
                            "UPDATE productos SET precio = ROUND(precio " & factor & ", 2), " &
                            "precio_mayoreo = IF(precio_mayoreo IS NULL, NULL, ROUND(precio_mayoreo " & factor & ", 2)) WHERE impuesto = @i",
                            "@t", par.Value, "@i", par.Key)
                        BD.EjecutarEn(cn, tx,
                            "UPDATE precios_lista l JOIN productos p ON p.codigo = l.producto_codigo SET l.precio = ROUND(l.precio " & factor & ", 2) WHERE p.impuesto = @i",
                            "@t", par.Value, "@i", par.Key)
                    Next
                    BD.EjecutarEn(cn, tx, "INSERT INTO ajustes (clave, valor) VALUES (@c, @v) ON DUPLICATE KEY UPDATE valor = VALUES(valor)",
                                  "@c", ClavePreciosConIsv, "@v", If(incluir, "1", "0"))
                    Seguridad.AnotarEn(cn, tx, "Precios", If(incluir, "Los precios pasan a incluir el ISV", "Los precios pasan a escribirse sin ISV") &
                                       " (" & cambiados & " productos)", "")
                    tx.Commit()
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
        Recargar()
        Return cambiados
    End Function

    ''' <summary>Porcentaje del descuento de la pantalla de ventas, leído en el último Recargar.</summary>
    Public ReadOnly Property DescuentoGuardado As Decimal
        Get
            Asegurar()
            Return _descuento
        End Get
    End Property

    Public ReadOnly Property TasaGeneralGuardada As Decimal
        Get
            Asegurar()
            Return _tasaGeneral
        End Get
    End Property

    Public ReadOnly Property TasaEspecialGuardada As Decimal
        Get
            Asegurar()
            Return _tasaEspecial
        End Get
    End Property

    Private Function DecimalDe(texto As String) As Decimal
        Dim d As Decimal
        If Decimal.TryParse(texto, NumberStyles.Number, CultureInfo.InvariantCulture, d) Then Return d
        Return 0D
    End Function

    ' ------------------------------------------------------------------ ajustes

    Public Function LeerAjuste(clave As String, defecto As String) As String
        Dim r As Object = BD.Escalar("SELECT valor FROM ajustes WHERE clave = @c", "@c", clave)
        Return If(r Is Nothing, defecto, Convert.ToString(r))
    End Function

    Friend Function LeerAjusteEn(cn As MySqlConnection, tx As MySqlTransaction, clave As String, defecto As String) As String
        Using cmd As New MySqlCommand("SELECT valor FROM ajustes WHERE clave = @c", cn, tx)
            cmd.Parameters.AddWithValue("@c", clave)
            Dim r As Object = cmd.ExecuteScalar()
            If r Is Nothing OrElse r Is DBNull.Value Then Return defecto
            Return Convert.ToString(r)
        End Using
    End Function

    ''' <summary>Activa o desactiva la facturación fiscal y fija las tasas. Solo un administrador.</summary>
    Public Sub GuardarAjustes(pais As String, tasaGeneral As Decimal, tasaEspecial As Decimal)
        Seguridad.ExigirAdministrador("cambiar la facturación")
        If tasaGeneral < 0D OrElse tasaGeneral > 100D OrElse tasaEspecial < 0D OrElse tasaEspecial > 100D Then
            Throw New ArgumentException("Las tasas de impuesto deben estar entre 0 y 100 %.")
        End If
        pais = If(pais, "").Trim().ToUpperInvariant()
        If pais <> "" AndAlso ProveedorPara(pais) Is Nothing Then Throw New ArgumentException("País no disponible para facturar.")
        Using cn As MySqlConnection = BD.Abrir()
            Using tx As MySqlTransaction = cn.BeginTransaction()
                Dim valores As New Dictionary(Of String, String) From {
                    {"fiscal.pais", pais},
                    {"impuesto.general", tasaGeneral.ToString(CultureInfo.InvariantCulture)},
                    {"impuesto.especial", tasaEspecial.ToString(CultureInfo.InvariantCulture)}}
                For Each par In valores
                    BD.EjecutarEn(cn, tx, "INSERT INTO ajustes (clave, valor) VALUES (@c, @v) ON DUPLICATE KEY UPDATE valor = VALUES(valor)",
                                  "@c", par.Key, "@v", par.Value)
                Next
                tx.Commit()
            End Using
        End Using
        Recargar()
    End Sub

    ' ------------------------------------------------------------------ emisión y anulación

    ''' <summary>
    ''' Llamado por Ventas dentro de la transacción de la venta. Lee el país de la base (no de la
    ''' memoria) y, si hay facturación fiscal, emite el documento. Rechaza la venta si las tasas
    ''' con que se calculó ya no son las vigentes (por ejemplo, otra caja las cambió).
    ''' </summary>
    Friend Function EmitirEn(cn As MySqlConnection, tx As MySqlTransaction, ventaId As Integer, t As DatosTicket) As DocumentoFiscal
        Dim prov As IProveedorFiscal = ProveedorPara(LeerAjusteEn(cn, tx, "fiscal.pais", ""))
        If prov Is Nothing Then Return Nothing
        Dim general As Decimal = DecimalDe(LeerAjusteEn(cn, tx, "impuesto.general", "15"))
        Dim especial As Decimal = DecimalDe(LeerAjusteEn(cn, tx, "impuesto.especial", "18"))
        If t.ImpuestoPorc <> general OrElse (t.BaseEspecial > 0D AndAlso t.ImpuestoEspecialPorc <> especial) Then
            Throw New InvalidOperationException("Las tasas de impuesto cambiaron. Vuelva a abrir Ventas para cobrar con las tasas vigentes.")
        End If
        Return prov.Emitir(cn, tx, ventaId, t)
    End Function

    ''' <summary>
    ''' Emite la nota de crédito de una devolución si la venta tiene factura fiscal. Devuelve
    ''' Nothing si la venta se hizo sin factura (entonces la devolución lleva solo su comprobante).
    ''' </summary>
    Friend Function EmitirNotaCreditoEn(cn As MySqlConnection, tx As MySqlTransaction, ventaId As Integer, devolucionId As Integer,
                                        t As DatosTicket) As DocumentoFiscal
        Dim f As DataTable = BD.ConsultarEn(cn, tx,
            "SELECT numero, estado FROM fiscal_documentos WHERE venta_id = @v AND tipo_documento = '01' AND devolucion_id = 0", "@v", ventaId)
        If f.Rows.Count = 0 Then Return Nothing
        If String.Equals(Convert.ToString(f.Rows(0)("estado")), "Anulada", StringComparison.OrdinalIgnoreCase) Then
            Throw New InvalidOperationException("La factura de esta venta está anulada.")
        End If
        Dim prov As IProveedorFiscal = ProveedorPara(LeerAjusteEn(cn, tx, "fiscal.pais", ""))
        If prov Is Nothing Then
            Throw New InvalidOperationException("La venta se facturó con CAI, pero la facturación fiscal está apagada. Préndala para emitir la nota de crédito.")
        End If
        Dim factura As New DocumentoFiscal() With {.Numero = Convert.ToString(f.Rows(0)("numero"))}
        Return prov.EmitirNotaCredito(cn, tx, ventaId, devolucionId, factura, t)
    End Function

    ''' <summary>Nota de crédito de una devolución, o Nothing si no tiene.</summary>
    Public Function CargarNotaCredito(devolucionId As Integer) As DocumentoFiscal
        Dim t As DataTable = BD.Consultar("SELECT * FROM fiscal_documentos WHERE devolucion_id = @d AND tipo_documento = '06'", "@d", devolucionId)
        If t.Rows.Count = 0 Then Return Nothing
        Dim f As DataRow = t.Rows(0)
        Return New DocumentoFiscal() With {
            .TipoDocumento = "06",
            .Numero = Convert.ToString(f("numero")),
            .Correlativo = Convert.ToInt32(f("correlativo")),
            .Cai = Convert.ToString(f("cai")),
            .FechaLimite = Convert.ToDateTime(f("fecha_limite")),
            .RangoDesde = Convert.ToString(f("rango_desde")),
            .RangoHasta = Convert.ToString(f("rango_hasta")),
            .EmisorNombre = Convert.ToString(f("emisor_nombre")),
            .EmisorRtn = Convert.ToString(f("emisor_rtn")),
            .ClienteNombre = Convert.ToString(f("cliente_nombre")),
            .ClienteRtn = Convert.ToString(f("cliente_rtn")),
            .Estado = Convert.ToString(f("estado")),
            .DocumentoReferencia = Convert.ToString(f("documento_referencia"))}
    End Function

    ''' <summary>Marca como anulada la factura de una venta (si tiene). El número no se vuelve a usar.</summary>
    Friend Sub AnularEn(cn As MySqlConnection, tx As MySqlTransaction, ventaId As Integer, motivo As String)
        BD.EjecutarEn(cn, tx,
            "UPDATE fiscal_documentos SET estado = 'Anulada', anulada_por = @u, anulada_fecha = NOW(), anulada_motivo = @m " &
            "WHERE venta_id = @v AND tipo_documento = '01' AND estado <> 'Anulada'",
            "@u", Seguridad.UsuarioActual, "@m", If(motivo, ""), "@v", ventaId)
    End Sub

    ''' <summary>Documento fiscal de una venta, o Nothing si se vendió sin facturación fiscal.</summary>
    Public Function Cargar(ventaId As Integer) As DocumentoFiscal
        Dim t As DataTable = BD.Consultar("SELECT * FROM fiscal_documentos WHERE venta_id = @v AND tipo_documento = '01' AND devolucion_id = 0", "@v", ventaId)
        If t.Rows.Count = 0 Then Return Nothing
        Dim f As DataRow = t.Rows(0)
        Return New DocumentoFiscal() With {
            .TipoDocumento = Convert.ToString(f("tipo_documento")),
            .Numero = Convert.ToString(f("numero")),
            .Correlativo = Convert.ToInt32(f("correlativo")),
            .Cai = Convert.ToString(f("cai")),
            .FechaLimite = Convert.ToDateTime(f("fecha_limite")),
            .RangoDesde = Convert.ToString(f("rango_desde")),
            .RangoHasta = Convert.ToString(f("rango_hasta")),
            .EmisorNombre = Convert.ToString(f("emisor_nombre")),
            .EmisorRtn = Convert.ToString(f("emisor_rtn")),
            .ClienteNombre = Convert.ToString(f("cliente_nombre")),
            .ClienteRtn = Convert.ToString(f("cliente_rtn")),
            .Estado = Convert.ToString(f("estado"))}
    End Function

    ''' <summary>Próximo número de factura de esta caja, o "" si no hay un CAI vigente con números.</summary>
    Public Function SiguienteNumeroFiscal() As String
        Dim t As DataTable = BD.Consultar(
            "SELECT siguiente FROM fiscal_autorizaciones WHERE activa = 1 AND tipo_documento = '01' " &
            "AND establecimiento = @e AND punto_emision = @p AND fecha_limite >= CURDATE() AND siguiente <= rango_hasta " &
            "ORDER BY rango_desde, id LIMIT 1",
            "@e", AppConfig.FiscalEstablecimiento, "@p", AppConfig.FiscalPuntoEmision)
        If t.Rows.Count = 0 Then Return ""
        Return NumeroCompleto(AppConfig.FiscalEstablecimiento, AppConfig.FiscalPuntoEmision, "01", Convert.ToInt32(t.Rows(0)(0)))
    End Function

    ''' <summary>"000-001-01-00000001": establecimiento, punto de emisión, tipo y correlativo.</summary>
    Public Function NumeroCompleto(establecimiento As String, punto As String, tipo As String, correlativo As Integer) As String
        Return establecimiento & "-" & punto & "-" & tipo & "-" & correlativo.ToString("00000000")
    End Function

    ' ------------------------------------------------------------------ autorizaciones

    Private ReadOnly FormatoCai As New Regex("^[0-9A-F]{6}-[0-9A-F]{6}-[0-9A-F]{6}-[0-9A-F]{6}-[0-9A-F]{6}-[0-9A-F]{2}$")
    Private ReadOnly TresDigitos As New Regex("^[0-9]{3}$")

    ''' <summary>CAI en el formato del SAR: XXXXXX-XXXXXX-XXXXXX-XXXXXX-XXXXXX-XX (letras A-F y números).</summary>
    Public Function CaiValido(cai As String) As Boolean
        Return FormatoCai.IsMatch(If(cai, "").Trim().ToUpperInvariant())
    End Function

    ''' <summary>Tipos de documento del SAR que maneja el sistema.</summary>
    Public Const TipoFactura As String = "01"
    Public Const TipoNotaCredito As String = "06"

    ''' <summary>
    ''' Registra una autorización (CAI con su rango) para facturas ("01") o notas de crédito ("06").
    ''' Lo hace quien tenga el permiso de facturación.
    ''' </summary>
    Public Function AgregarAutorizacion(cai As String, establecimiento As String, punto As String,
                                        desde As Integer, hasta As Integer, fechaLimite As Date,
                                        Optional tipo As String = TipoFactura) As Integer
        Seguridad.Exigir(Permiso.Fiscal, "registrar autorizaciones de facturación")
        If tipo <> TipoFactura AndAlso tipo <> TipoNotaCredito Then Throw New ArgumentException("Tipo de documento desconocido.")
        cai = If(cai, "").Trim().ToUpperInvariant()
        establecimiento = If(establecimiento, "").Trim()
        punto = If(punto, "").Trim()
        If Not CaiValido(cai) Then Throw New ArgumentException("El CAI debe tener el formato XXXXXX-XXXXXX-XXXXXX-XXXXXX-XXXXXX-XX.")
        If Not TresDigitos.IsMatch(establecimiento) OrElse Not TresDigitos.IsMatch(punto) Then
            Throw New ArgumentException("El establecimiento y el punto de emisión son de 3 dígitos (por ejemplo 000 y 001).")
        End If
        If desde < 1 OrElse hasta > 99999999 OrElse desde > hasta Then
            Throw New ArgumentException("El rango autorizado debe ir de un número menor a uno mayor, entre 1 y 99999999.")
        End If
        If fechaLimite.Date < DateTime.Today Then Throw New ArgumentException("La fecha límite de emisión ya pasó.")

        Using cn As MySqlConnection = BD.Abrir()
            ' Dos administradores que registran a la vez un rango para el mismo punto de emisión no
            ' pueden pasar los dos la revisión: uno espera al otro.
            Dim candado As String = "cai_" & establecimiento & "_" & punto & "_" & tipo
            Using cmd As New MySqlCommand("SELECT GET_LOCK(CONCAT(DATABASE(), '.', @l), 10)", cn)
                cmd.Parameters.AddWithValue("@l", candado)
                Dim r As Object = cmd.ExecuteScalar()
                If r Is Nothing OrElse IsDBNull(r) OrElse Convert.ToInt64(r) <> 1 Then
                    Throw New InvalidOperationException("Otra computadora está registrando una autorización para este punto de emisión. Intente de nuevo.")
                End If
            End Using
            Try
                Return AgregarAutorizacionBloqueada(cn, cai, establecimiento, punto, desde, hasta, fechaLimite, tipo)
            Finally
                Using cmd As New MySqlCommand("DO RELEASE_LOCK(CONCAT(DATABASE(), '.', @l))", cn)
                    cmd.Parameters.AddWithValue("@l", candado)
                    cmd.ExecuteNonQuery()
                End Using
            End Try
        End Using
    End Function

    Private Function AgregarAutorizacionBloqueada(cn As MySqlConnection, cai As String, establecimiento As String, punto As String,
                                                  desde As Integer, hasta As Integer, fechaLimite As Date, tipo As String) As Integer
        ' Los rangos del mismo punto de emisión van en orden: el nuevo empieza después del último
        ' (así no se repiten números y las facturas salen siempre en orden creciente).
        ' De una autorización desactivada solo cuentan los números que llegó a usar.
        Using cmd As New MySqlCommand(
            "SELECT MAX(CASE WHEN activa = 1 THEN rango_hasta ELSE siguiente - 1 END) FROM fiscal_autorizaciones " &
            "WHERE tipo_documento = @tipo AND establecimiento = @e AND punto_emision = @p", cn)
            cmd.Parameters.AddWithValue("@tipo", tipo)
            cmd.Parameters.AddWithValue("@e", establecimiento)
            cmd.Parameters.AddWithValue("@p", punto)
            Dim ultimo As Object = cmd.ExecuteScalar()
            If ultimo IsNot Nothing AndAlso Not IsDBNull(ultimo) AndAlso desde <= Convert.ToInt64(ultimo) Then
                Throw New ArgumentException("El rango nuevo debe empezar después del último número ya autorizado para este establecimiento y punto de emisión (" &
                                            Convert.ToInt64(ultimo).ToString() & ").")
            End If
        End Using
        Using cmd As New MySqlCommand(
            "INSERT INTO fiscal_autorizaciones (tipo_documento, cai, establecimiento, punto_emision, rango_desde, rango_hasta, siguiente, fecha_limite, usuario) " &
            "VALUES (@tipo, @cai, @e, @p, @d, @h, @d, @f, @u)", cn)
            cmd.Parameters.AddWithValue("@tipo", tipo)
            cmd.Parameters.AddWithValue("@cai", cai)
            cmd.Parameters.AddWithValue("@e", establecimiento)
            cmd.Parameters.AddWithValue("@p", punto)
            cmd.Parameters.AddWithValue("@d", desde)
            cmd.Parameters.AddWithValue("@h", hasta)
            cmd.Parameters.AddWithValue("@f", fechaLimite.Date)
            cmd.Parameters.AddWithValue("@u", Seguridad.UsuarioActual)
            cmd.ExecuteNonQuery()
            Return CInt(cmd.LastInsertedId)
        End Using
    End Function

    ''' <summary>Deja de usar una autorización (por ejemplo, se registró con un error). No borra nada.</summary>
    Public Sub DesactivarAutorizacion(id As Integer)
        Seguridad.Exigir(Permiso.Fiscal, "desactivar autorizaciones de facturación")
        BD.Ejecutar("UPDATE fiscal_autorizaciones SET activa = 0 WHERE id = @id", "@id", id)
    End Sub

    ''' <summary>Autorizaciones con su estado, de la más nueva a la más vieja.</summary>
    Public Function Autorizaciones() As DataTable
        Return BD.Consultar(
            "SELECT id, IF(tipo_documento = '06', 'Nota de crédito', 'Factura') AS documento, cai, establecimiento, punto_emision, " &
            "  rango_desde, rango_hasta, siguiente, fecha_limite, activa, " &
            "  GREATEST(rango_hasta - siguiente + 1, 0) AS disponibles, " &
            "  CASE WHEN activa = 0 THEN 'Desactivada' WHEN fecha_limite < CURDATE() THEN 'Vencida' " &
            "       WHEN siguiente > rango_hasta THEN 'Agotada' ELSE 'Vigente' END AS estado " &
            "FROM fiscal_autorizaciones ORDER BY id DESC")
    End Function

    ''' <summary>Facturas de un período para el libro de ventas (desde y hasta, inclusive).</summary>
    Public Function LibroVentas(desde As Date, hasta As Date) As DataTable
        Return BD.Consultar(
            "SELECT fecha AS `Fecha`, IF(tipo_documento = '06', 'Nota de crédito', 'Factura') AS `Documento`, numero AS `Número`, " &
            "  cai AS `CAI`, cliente_nombre AS `Cliente`, cliente_rtn AS `RTN`, " &
            "  base_exenta AS `Exento`, base_general AS `Gravado 15%`, isv_general AS `ISV 15%`, " &
            "  base_especial AS `Gravado 18%`, isv_especial AS `ISV 18%`, descuento AS `Descuento`, total AS `Total`, " &
            "  estado AS `Estado`, documento_referencia AS `Factura que modifica` " &
            "FROM fiscal_documentos WHERE fecha >= @d AND fecha < @h ORDER BY tipo_documento, autorizacion_id, correlativo",
            "@d", desde.Date, "@h", hasta.Date.AddDays(1))
    End Function

    ''' <summary>
    ''' Resumen para la declaración del ISV, por mes: facturas menos notas de crédito (sin contar
    ''' los documentos anulados).
    ''' </summary>
    Public Function ResumenIsv(desde As Date, hasta As Date) As DataTable
        Return BD.Consultar(
            "SELECT DATE_FORMAT(fecha, '%Y-%m') AS `Mes`, " &
            "  SUM(tipo_documento = '01') AS `Facturas`, SUM(tipo_documento = '06') AS `Notas de crédito`, " &
            "  SUM(IF(tipo_documento = '06', -1, 1) * base_exenta) AS `Exento`, " &
            "  SUM(IF(tipo_documento = '06', -1, 1) * base_general) AS `Gravado 15%`, " &
            "  SUM(IF(tipo_documento = '06', -1, 1) * isv_general) AS `ISV 15%`, " &
            "  SUM(IF(tipo_documento = '06', -1, 1) * base_especial) AS `Gravado 18%`, " &
            "  SUM(IF(tipo_documento = '06', -1, 1) * isv_especial) AS `ISV 18%`, " &
            "  SUM(IF(tipo_documento = '06', -1, 1) * total) AS `Total` " &
            "FROM fiscal_documentos WHERE estado <> 'Anulada' AND fecha >= @d AND fecha < @h " &
            "GROUP BY DATE_FORMAT(fecha, '%Y-%m') ORDER BY 1",
            "@d", desde.Date, "@h", hasta.Date.AddDays(1))
    End Function

    ''' <summary>
    ''' Control de la numeración: por cada autorización, cuántos números se emitieron y anularon en
    ''' el período y cuántos quedan sin usar (los de un CAI vencido ya no se pueden usar).
    ''' </summary>
    Public Function ControlNumeracion(desde As Date, hasta As Date) As DataTable
        Return BD.Consultar(
            "SELECT IF(a.tipo_documento = '06', 'Nota de crédito', 'Factura') AS `Documento`, a.cai AS `CAI`, " &
            "  a.establecimiento AS `Estab.`, a.punto_emision AS `Punto`, a.rango_desde AS `Desde`, a.rango_hasta AS `Hasta`, " &
            "  a.fecha_limite AS `Fecha límite`, " &
            "  (SELECT COUNT(*) FROM fiscal_documentos d WHERE d.autorizacion_id = a.id AND d.fecha >= @d AND d.fecha < @h) AS `Emitidos`, " &
            "  (SELECT COUNT(*) FROM fiscal_documentos d WHERE d.autorizacion_id = a.id AND d.estado = 'Anulada' AND d.fecha >= @d AND d.fecha < @h) AS `Anulados`, " &
            "  (SELECT COALESCE(GROUP_CONCAT(d.correlativo ORDER BY d.correlativo SEPARATOR ', '), '') FROM fiscal_documentos d " &
            "     WHERE d.autorizacion_id = a.id AND d.estado = 'Anulada' AND d.fecha >= @d AND d.fecha < @h) AS `Números anulados`, " &
            "  GREATEST(a.rango_hasta - a.siguiente + 1, 0) AS `Sin usar`, " &
            "  CASE WHEN a.activa = 0 THEN 'Desactivada' WHEN a.fecha_limite < CURDATE() THEN 'Vencida' " &
            "       WHEN a.siguiente > a.rango_hasta THEN 'Agotada' ELSE 'Vigente' END AS `Estado` " &
            "FROM fiscal_autorizaciones a ORDER BY a.tipo_documento, a.establecimiento, a.punto_emision, a.rango_desde",
            "@d", desde.Date, "@h", hasta.Date.AddDays(1))
    End Function

    ''' <summary>
    ''' Guarda el libro de ventas, el resumen del ISV y el control de numeración: en un .xlsx (tres
    ''' hojas) o, si la ruta termina en .pdf, en un PDF para imprimir.
    ''' </summary>
    Public Sub ExportarLibro(ruta As String, desde As Date, hasta As Date)
        Seguridad.Exigir(Permiso.Fiscal, "exportar el libro de ventas")
        Dim hojas As New List(Of KeyValuePair(Of String, DataTable)) From {
            New KeyValuePair(Of String, DataTable)("Libro de ventas", LibroVentas(desde, hasta)),
            New KeyValuePair(Of String, DataTable)("Resumen ISV", ResumenIsv(desde, hasta)),
            New KeyValuePair(Of String, DataTable)("Numeración", ControlNumeracion(desde, hasta))}
        If ruta.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) Then
            Pdf.Guardar(ruta, "Libro de ventas", "Del " & desde.ToString("dd/MM/yyyy") & " al " & hasta.ToString("dd/MM/yyyy") &
                        If(AppConfig.NegocioRuc <> "", " · RTN " & AppConfig.NegocioRuc, ""), hojas)
        Else
            Xlsx.Guardar(ruta, hojas)
        End If
    End Sub

End Module

''' <summary>
''' Honduras: régimen de facturación del SAR con CAI (Acuerdo 481-2017 y sus reformas).
''' Número de 16 dígitos NNN-NNN-NN-NNNNNNNN (establecimiento, punto de emisión, tipo de
''' documento y correlativo), CAI, rango autorizado y fecha límite de emisión.
''' Revise con un contador que el formato impreso cumpla con la normativa vigente.
''' </summary>
Public Class FiscalHonduras
    Implements IProveedorFiscal

    ''' <summary>Días antes de la fecha límite en que se empieza a avisar.</summary>
    Public Const DiasAviso As Integer = 15
    ''' <summary>Números restantes desde los que se empieza a avisar.</summary>
    Public Const NumerosAviso As Integer = 50

    Public ReadOnly Property Pais As String Implements IProveedorFiscal.Pais
        Get
            Return Fiscal.Honduras
        End Get
    End Property

    Public ReadOnly Property NombreIdentificacion As String Implements IProveedorFiscal.NombreIdentificacion
        Get
            Return "RTN"
        End Get
    End Property

    ''' <summary>Solo los dígitos del RTN (se aceptan guiones y espacios al escribirlo).</summary>
    Public Shared Function SoloDigitos(texto As String) As String
        Return New String(If(texto, "").Where(Function(ch) Char.IsDigit(ch)).ToArray())
    End Function

    ''' <summary>El RTN tiene 14 dígitos.</summary>
    Public Function IdentificacionValida(texto As String) As Boolean Implements IProveedorFiscal.IdentificacionValida
        Dim limpio As String = If(texto, "").Replace("-", "").Replace(" ", "")
        Return limpio.Length = 14 AndAlso limpio.All(Function(ch) Char.IsDigit(ch))
    End Function

    Public Function MontoEnLetras(total As Decimal) As String Implements IProveedorFiscal.MontoEnLetras
        Return Letras.Monto(total)
    End Function

    Public Function Emitir(cn As MySqlConnection, tx As MySqlTransaction, ventaId As Integer, t As DatosTicket) As DocumentoFiscal Implements IProveedorFiscal.Emitir
        Return EmitirTipo(cn, tx, ventaId, 0, Fiscal.TipoFactura, "", t)
    End Function

    Public Function EmitirNotaCredito(cn As MySqlConnection, tx As MySqlTransaction, ventaId As Integer, devolucionId As Integer,
                                      factura As DocumentoFiscal, t As DatosTicket) As DocumentoFiscal Implements IProveedorFiscal.EmitirNotaCredito
        Return EmitirTipo(cn, tx, ventaId, devolucionId, Fiscal.TipoNotaCredito, factura.Numero, t)
    End Function

    Private Function EmitirTipo(cn As MySqlConnection, tx As MySqlTransaction, ventaId As Integer, devolucionId As Integer,
                                tipo As String, referencia As String, t As DatosTicket) As DocumentoFiscal
        If Not IdentificacionValida(AppConfig.NegocioRuc) Then
            Throw New InvalidOperationException("Para facturar, un administrador debe escribir el RTN del negocio (14 dígitos) en Configuración.")
        End If
        Dim rtnCliente As String = If(t.ClienteRuc, "").Trim()
        If rtnCliente <> "" AndAlso Not IdentificacionValida(rtnCliente) Then
            Throw New InvalidOperationException("El RTN del cliente debe tener 14 dígitos.")
        End If
        Dim nombreDoc As String = If(tipo = Fiscal.TipoNotaCredito, "notas de crédito", "facturas")

        Dim est As String = AppConfig.FiscalEstablecimiento
        Dim punto As String = AppConfig.FiscalPuntoEmision
        ' La autorización se bloquea hasta el final de la venta: dos cajas del mismo punto de
        ' emisión nunca reciben el mismo número, y si la venta falla el número no se gasta.
        Dim autId As Integer = 0
        Dim cai As String = ""
        Dim desde, hasta, correlativo As Integer
        Dim fechaLimite As Date
        Using cmd As New MySqlCommand(
            "SELECT id, cai, rango_desde, rango_hasta, siguiente, fecha_limite FROM fiscal_autorizaciones " &
            "WHERE activa = 1 AND tipo_documento = @tipo AND establecimiento = @e AND punto_emision = @p " &
            "  AND fecha_limite >= CURDATE() AND siguiente <= rango_hasta " &
            "ORDER BY rango_desde, id LIMIT 1 FOR UPDATE", cn, tx)
            cmd.Parameters.AddWithValue("@tipo", tipo)
            cmd.Parameters.AddWithValue("@e", est)
            cmd.Parameters.AddWithValue("@p", punto)
            Using r As MySqlDataReader = cmd.ExecuteReader()
                If r.Read() Then
                    autId = r.GetInt32(0)
                    cai = r.GetString(1)
                    desde = r.GetInt32(2)
                    hasta = r.GetInt32(3)
                    correlativo = r.GetInt32(4)
                    fechaLimite = r.GetDateTime(5)
                End If
            End Using
        End Using
        If autId = 0 Then
            Throw New InvalidOperationException("No hay un CAI vigente con números disponibles de " & nombreDoc & " para esta caja (establecimiento " &
                                                est & ", punto de emisión " & punto & "). Regístrelo en Facturación.")
        End If
        BD.EjecutarEn(cn, tx, "UPDATE fiscal_autorizaciones SET siguiente = siguiente + 1 WHERE id = @id", "@id", autId)

        Dim d As New DocumentoFiscal() With {
            .TipoDocumento = tipo,
            .Correlativo = correlativo,
            .Numero = Fiscal.NumeroCompleto(est, punto, tipo, correlativo),
            .Cai = cai,
            .FechaLimite = fechaLimite,
            .RangoDesde = Fiscal.NumeroCompleto(est, punto, tipo, desde),
            .RangoHasta = Fiscal.NumeroCompleto(est, punto, tipo, hasta),
            .DocumentoReferencia = If(referencia, ""),
            .EmisorNombre = AppConfig.NegocioNombre,
            .EmisorRtn = SoloDigitos(AppConfig.NegocioRuc),
            .ClienteNombre = If(String.IsNullOrWhiteSpace(t.ClienteNombre), "Consumidor final", t.ClienteNombre.Trim()),
            .ClienteRtn = SoloDigitos(rtnCliente)}

        BD.EjecutarEn(cn, tx,
            "INSERT INTO fiscal_documentos (venta_id, tipo_documento, autorizacion_id, correlativo, numero, cai, fecha_limite, rango_desde, rango_hasta, " &
            "  fecha, emisor_nombre, emisor_rtn, cliente_nombre, cliente_rtn, base_general, base_especial, base_exenta, tasa_general, tasa_especial, " &
            "  isv_general, isv_especial, descuento, total, devolucion_id, documento_referencia) " &
            "VALUES (@v, @tipo, @a, @c, @n, @cai, @fl, @rd, @rh, @fecha, @en, @er, @cn, @cr, @bg, @be, @bx, @tg, @te, @ig, @ie, @desc, @tot, @dev, @ref)",
            "@v", ventaId, "@tipo", tipo, "@dev", devolucionId, "@ref", If(referencia, ""), "@fecha", t.Fecha, "@a", autId, "@c", correlativo, "@n", d.Numero, "@cai", cai, "@fl", fechaLimite, "@rd", d.RangoDesde, "@rh", d.RangoHasta,
            "@en", d.EmisorNombre, "@er", d.EmisorRtn, "@cn", d.ClienteNombre, "@cr", d.ClienteRtn,
            "@bg", t.BaseGeneral, "@be", t.BaseEspecial, "@bx", t.BaseExenta, "@tg", t.ImpuestoPorc, "@te", t.ImpuestoEspecialPorc,
            "@ig", t.ImpuestoGeneral, "@ie", t.ImpuestoEspecial, "@desc", t.Descuento, "@tot", t.Total)
        Return d
    End Function

    Public Function Avisos() As List(Of String) Implements IProveedorFiscal.Avisos
        Dim lista As New List(Of String)()
        If Not IdentificacionValida(AppConfig.NegocioRuc) Then lista.Add("Falta el RTN del negocio en Configuración.")
        Dim t As DataTable = BD.Consultar(
            "SELECT MAX(fecha_limite) AS vence, SUM(rango_hasta - siguiente + 1) AS quedan FROM fiscal_autorizaciones " &
            "WHERE activa = 1 AND tipo_documento = '01' AND establecimiento = @e AND punto_emision = @p " &
            "  AND fecha_limite >= CURDATE() AND siguiente <= rango_hasta",
            "@e", AppConfig.FiscalEstablecimiento, "@p", AppConfig.FiscalPuntoEmision)
        Dim f As DataRow = t.Rows(0)
        If f.IsNull("vence") Then
            lista.Add("No hay un CAI vigente para esta caja: no se puede facturar.")
            Return lista
        End If
        ' Se avisa por el CAI que vence último: si ya se registró el siguiente, no hay nada que pedir.
        Dim vence As Date = Convert.ToDateTime(f("vence"))
        Dim quedan As Long = Convert.ToInt64(f("quedan"))
        If (vence - DateTime.Today).TotalDays <= DiasAviso Then
            lista.Add("El CAI vence el " & vence.ToString("dd/MM/yyyy") & ". Solicite uno nuevo al SAR.")
        End If
        If quedan <= NumerosAviso Then lista.Add("Quedan " & quedan.ToString() & " números de factura. Solicite un nuevo rango al SAR.")
        Return lista
    End Function

End Class
