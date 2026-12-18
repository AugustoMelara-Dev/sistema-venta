# Pruebas

El proyecto [`Pruebas/`](../Pruebas) usa MSTest y tiene **808 pruebas** en dieciséis archivos. Corren en cada `push` a `main` en GitHub Actions, contra cuatro servidores reales: MariaDB 10.4 (la que trae XAMPP) y 11.4, y MySQL 8.0 y 8.4.

## Cómo correrlas

```bash
dotnet test Pruebas/Pruebas.vbproj
```

`Pruebas.vbproj` es un proyecto SDK que apunta a `net481` y referencia el programa. El programa expone sus partes internas a las pruebas con `InternalsVisibleTo("Pruebas")`.

> Visual Studio compila el programa con MSBuild. Si el MSBuild que usa no tiene el resolvedor del SDK de .NET, compile las pruebas con `dotnet build Pruebas/Pruebas.vbproj` y córralas con `dotnet test … --no-build`.

## Pruebas con MySQL

Las pruebas de base de datos usan un MySQL real:

- Crean una base temporal **`sistema_venta_pruebas`**, aplican el esquema, crean el primer administrador con los datos de ejemplo, y **la borran al terminar**. No tocan la base real, `config.ini` ni la carpeta de copias (usan una carpeta temporal).
- Por omisión se conectan a `localhost:3306` como `root` sin contraseña (XAMPP).
- Para otro servidor, use estas variables de entorno:

| Variable | Por omisión |
| --- | --- |
| `SISTEMAVENTA_PRUEBAS_SERVIDOR` | `localhost` |
| `SISTEMAVENTA_PRUEBAS_PUERTO` | `3306` |
| `SISTEMAVENTA_PRUEBAS_USUARIO` | `root` |
| `SISTEMAVENTA_PRUEBAS_CLAVE` | vacía |
| `SISTEMAVENTA_PRUEBAS_EXIGIR` | vacía; con `1`, si no hay MySQL las pruebas **fallan** en lugar de omitirse |

- **Sin MySQL**, esas pruebas quedan como *omitidas*, no como fallidas, salvo con `SISTEMAVENTA_PRUEBAS_EXIGIR=1`.
- **En GitHub Actions** el flujo instala cada servidor (`shogo82148/actions-setup-mysql`, uno por trabajo) y corre con `SISTEMAVENTA_PRUEBAS_EXIGIR=1`: una falla de conexión rompe la compilación en lugar de pasar desapercibida.

## Qué se prueba

### Totales de la venta — `PruebasTotales.vb`

| Prueba | Comprueba que |
| --- | --- |
| `SinDescuentoNiImpuesto_ElTotalEsElSubtotal` | sin descuento ni impuesto, total = subtotal |
| `Impuesto15_SobreCien` | 15 % sobre 100 da 15 de impuesto y 115 de total |
| `ElDescuentoSeRestaAntesDelImpuesto` | el impuesto se calcula sobre el monto ya descontado |
| `RedondeoComercial_LaMitadSube` | 0,225 se redondea a 0,23 (no 0,22) |
| `VariasLineas_SumaCantidadPorPrecio` | el subtotal suma cantidad × precio de cada línea |
| `CarritoVacio_TodoEnCero` | un carrito vacío da todo en cero |
| `DescuentoTotal_NoQuedaImpuesto` | con 100 % de descuento no queda impuesto |
| `PorcentajeFueraDeRango_Falla` | porcentajes negativos o mayores a 100 se rechazan |
| `Cambio_EsLaDiferencia` | cambio = recibido − total |
| `Cambio_NuncaEsNegativo` | si se recibe menos que el total, el cambio es cero |
| `LosBilletesSugeridos_SonElExactoYLosRedondosSiguientes` | los botones de cobro rápido muestran el exacto y los billetes redondos siguientes, sin repetir |
| `UnaEtiquetaDeBascula_TraeElProductoYElPesoOElPrecio` | una etiqueta EAN-13 que empieza con 2 da el código del producto y el peso (gramos) o el precio (centavos) según la configuración; con dígito de control malo, otro prefijo o sin configurar no es etiqueta |
| `UnaCantidadEscrita_UsaPuntoOComaComoDecimal` | "1.250" es 1.25 (no mil doscientos cincuenta), "1,5" es 1.5, más de 3 decimales no vale, y el importe de una línea por peso se redondea al centavo |
| `ConIsvIncluido_ElTotalEsLoQueDiceLaEtiqueta` | con precios que traen el ISV, el total es la suma de las etiquetas y la base y el ISV de cada tasa (15 %, 18 %, exento) salen de adentro hacia afuera, también con descuento |
| `ConIsvIncluido_NuncaSeCobraUnCentavoDeMas` | con cientos de precios, cantidades y descuentos, el total es exactamente lo de las etiquetas y base + ISV = lo pagado |

### Contraseñas y caja — `PruebasSeguridadYCaja.vb`

| Prueba | Comprueba que |
| --- | --- |
| `LaClaveCorrectaSeAcepta` / `UnaClaveDistintaSeRechaza` | la verificación acepta solo la contraseña correcta |
| `LaMismaClaveDaHashesDistintos_PorLaSal` | dos hashes de la misma contraseña son distintos |
| `ElHashNoContieneLaClave` | la contraseña no aparece en el texto guardado |
| `UnHashDañado_SeRechazaSinError` | un hash mal formado o con base64 inválida devuelve "no" sin lanzar errores |
| `Esperado_FondoMasEfectivoMasEntradasMenosSalidas` | efectivo esperado = fondo + ventas en efectivo + entradas − salidas |
| `TasasMixtasConDescuento_DesglosaCadaTipo` | 100 gravado al 15 %, 100 al 18 % y 50 exento con 10 % de descuento dan bases 90 / 90 / 45, ISV 13.50 y 16.20 y total 254.70 |
| `ElDescuentoRepartido_SumaExactamenteElDescuento` | las partes del descuento por tipo suman exactamente el descuento |
| `SoloExento_NoLlevaImpuesto`, `UnTipoDesconocido_CuentaComoGeneral` | exento sin impuesto; un tipo desconocido cuenta como general |
| `MontoEnLetras` | 1, 21, 100, 101.50, 1 000, 1 000 000… en letras ("VEINTIÚN", "CIEN", "UN MILLÓN DE LEMPIRAS") |
| `RtnDe14Digitos`, `FormatoDelCai`, `NumeroDeFactura_TieneDieciseisDigitos` | validación del RTN y del CAI, y número `000-001-01-00000015` |
| `TarjetaYTransferencia_NoCuentanEnElCajon` | los pagos con tarjeta y transferencia no suman al efectivo |

### Ticket — `PruebasTicket.vb`

| Prueba | Comprueba que |
| --- | --- |
| `DosColumnas_OcupaExactamenteElAncho` | los renglones de dos columnas llenan el ancho exacto |
| `DosColumnas_CortaElTextoIzquierdoSiNoCabe` | un texto largo se corta en lugar de desbordar |
| `Centrar_NoPasaDelAncho` | el texto centrado no se pasa del papel |
| `NingunRenglonPasaDelAnchoDelPapel` | ningún renglón pasa de 32 caracteres (58 mm) ni de 48 (80 mm) |
| `LlevaNumeroTotalYCambio` | el ticket muestra número de factura, total y cambio |
| `ConTarjeta_NoMuestraRecibidoNiCambio` | con tarjeta no aparecen "Recibido" ni "Cambio" |
| `UnaVentaAnulada_LoDiceEnElTicket` | la reimpresión de una venta anulada lo indica |
| `UnaFactura_CabeEnElPapelYLlevaLoQuePideElSar` | la factura con CAI cabe en 58 y 80 mm y lleva RTN, número, CAI, RTN del cliente, desglose de ISV, total en letras, rango y fecha límite |
| `UnaFacturaAnulada_LoDiceEnElTicket` | la reimpresión dice "FACTURA ANULADA" |
| `UnTicketSinCai_MarcaLosProductosExentos` | sin facturación, el ticket marca los exentos y no muestra CAI |

### Base de datos — `PruebasBaseDeDatos.vb`

| Prueba | Comprueba que |
| --- | --- |
| `ElEsquemaSePuedeAplicarDosVeces` | crear el esquema sobre una base existente no falla ni duplica |
| `ElPrimerAdministrador_SoloSeCreaUnaVez` | con usuarios ya creados, un segundo "primer administrador" se rechaza |
| `ElPrimerAdministrador_ExigeUnaClaveLarga` | una contraseña de menos de 8 caracteres se rechaza |
| `GuardarVenta_DescuentaStockYAnotaElKardex` | una venta descuenta stock y deja el movimiento "Venta" |
| `SinStockSuficiente_NoSeGuardaNada` | si una línea no tiene stock, no se guarda ninguna parte de la venta |
| `DosVentas_TienenNumerosDistintos` | cada venta recibe su propio número |
| `Anular_DevuelveElStockYNoSePuedeRepetir` | anular devuelve el stock y una segunda anulación se rechaza |
| `UnEmpleado_NoPuedeAnular` | un empleado no puede anular ventas |
| `ElRolSeLeeDeLaBase_NoDeLaMemoria` | si el rol cambia en la base, el permiso cambia al momento |
| `UnAdministradorDesactivado_PierdeElPermiso` | un administrador desactivado ya no puede hacer acciones de administrador |
| `UnEmpleado_PuedeRecibirMercaderiaPeroNoAjustar` | un empleado puede registrar entradas pero no ajustes |
| `UnAjuste_NoPuedeDejarStockNegativo` | un ajuste que dejaría el stock negativo se rechaza |
| `EditarUnProducto_NoCambiaElStock` | editar un producto mientras se vende no cambia el stock ni deja ajustes |
| `UnProductoNuevo_SuStockInicialQuedaComoEntrada` | el stock inicial de un producto nuevo queda como "Entrada" |
| `AjustarPorConteo_SiElStockCambioMientrasSeContaba_NoAjusta` | si se vendió mientras se contaba, el ajuste se rechaza; con el stock al día, queda el "Ajuste" exacto |
| `UnaEntradaNegativa_SeRechaza` | una entrada con cantidad negativa no baja el stock |
| `EliminarUnProductoConVentas_LoDaDeBajaYLasDevolucionesFuncionan` | con historial se da de baja (no se vende, libera el código de barras, la devolución regresa el stock); sin historial se borra |
| `EditarUnProductoQueNoExiste_DevuelveFalse` | actualizar un producto inexistente no crea uno nuevo |
| `Caja_ElEsperadoSumaSoloElEfectivoDelTurno` | el resumen de caja suma solo el efectivo del turno abierto |
| `VariasCajasVendenElUltimo_SoloUnaLoLogra` | varias ventas simultáneas del último artículo: solo una se guarda y el stock no queda negativo |
| `MuchasVentasALaVez_ElStockCuadraConElKardex` | 8 ventas simultáneas descuentan bien el stock y el kardex termina en el mismo número |
| `CobrarDosVecesElMismoCarrito_GuardaUnaSolaVenta` | reintentar el cobro con el mismo `uid` devuelve la misma venta y no descuenta stock otra vez |
| `ElMismoCobroDesdeVariosHilos_GuardaUnaSolaVenta` | el mismo cobro enviado a la vez desde varios hilos crea una sola venta |
| `AnularEnElMismoTurno_SaleDelCorte` | anular en el mismo turno quita la venta del efectivo esperado |
| `AnularDespuesDelCierre_NoCambiaElCorteYDevuelveDelTurnoAbierto` | anular una venta en efectivo de un turno cerrado no cambia su corte y registra la devolución como salida del turno abierto |
| `AnularConTarjetaDespuesDelCierre_NoMueveEfectivo` | anular con tarjeta tras el cierre no crea salidas de efectivo |
| `UnaCopia_SeRestauraTalCual` | hacer una copia, cambiar datos y restaurar deja todo como estaba |
| `UnPrecioRebajado_NecesitaAutorizacionYQuedaAnotado` | un cajero no rebaja un precio sin autorización; con ella, la venta guarda el precio de lista, queda en la bitácora con quién la autorizó y el ticket lo muestra |
| `UnPrecioRebajado_DebeSerMenorYConElPrecioDeListaVerdadero` | un "rebajado" igual al de lista o con un precio de lista inventado se rechaza sin tocar el stock |
| `UnProductoPorPeso_SeVendeConDecimalesYSeDevuelve` | un producto por peso entra, se vende (1.5 kg) y se devuelve (0.5 kg) con decimales en el stock, el kardex y el total; con stock fraccionado no pasa a "por unidades" |
| `UnProductoPorUnidad_NoAceptaDecimales` | un producto por unidades no se vende ni entra con decimales, y ninguno acepta más de 3 decimales |
| `LaBascula_SeConfiguraParaTodasLasCajasYEncuentraElProductoSinCeros` | la configuración de la báscula se guarda en la base, la etiqueta encuentra el producto con o sin los ceros de adelante, y un cajero no la cambia |
| `UnPedido_LlegaPorPartesYCadaEntregaEsUnaCompra` | un pedido no toca el stock ni la deuda; cada entrega es una compra (con su deuda si es al crédito), no pasa de lo pedido ni acepta productos de fuera, el pedido pasa a Parcial y a Recibido, y anular una entrega la devuelve a lo que falta |
| `UnPedidoCerrado_YaNoRecibe` | cerrar pide el motivo y queda en la bitácora; un pedido cerrado no recibe más; un pedido no lleva servicios |
| `UnaCompraPorPeso_SumaDecimalesAlStock` | una compra de 12.5 kg suma al stock; con un producto por unidades, la compra con decimales se rechaza |
| `UnaCopiaConMuchasFilas_SeEscribeYSeRestauraPorTandas` | 4,500 productos con acentos, `<`, `&`, comillas, saltos de línea y emoji se copian y se restauran de a 2,000 filas sin perder ninguno |
| `LaPruebaSemanal_LeeLaUltimaCopiaYAvisaSiFalla` | sin copias hay aviso; una copia buena pasa la prueba y el resultado queda guardado; dos días sin copia nueva avisa; una copia dañada no pasa la prueba y el aviso lo dice; el archivo del resultado no cuenta como copia |
| `UnaCopiaCortada_NoSeRestaura` | una copia cortada a la mitad (encabezado bueno, filas incompletas) no pasa la comprobación y restaurarla falla sin cambiar la base |
| `UnArchivoQueNoEsCopia_NoSeRestaura` | un archivo que no es una copia del sistema se rechaza sin tocar los datos |
| `UnEmpleado_NoPuedeRestaurar` | un empleado no puede restaurar copias |
| `LasCopiasViejasSeBorran` | solo se conservan las últimas N copias |
| `VariasCajasAbrenALaVez_SoloSeAbreUnTurno` | seis computadoras abren la caja a la vez y queda un solo turno abierto |
| `CerrarMientrasSeVende_ElCorteCuadraConLasVentasDelTurno` | se cierra la caja mientras otras 12 cobran: las que llegan después se rechazan, ninguna venta queda fuera del turno y el efectivo esperado es la suma exacta |
| `VenderConLaCajaCerrada_SeRechazaSinGuardarNada` | sin turno abierto no se guarda la venta ni se toca el stock |
| `LaVentaLlevaLaHoraDelServidor_AunqueLaPcTengaOtra` | con el reloj de la PC atrasado, la venta y el ticket llevan la hora del servidor |
| `DosCajasVendenLosMismosProductosEnOrdenInverso_NingunaFalla` | 12 ventas a la vez con A+B y B+A terminan todas bien, sin bloqueos |
| `UnMovimientoConLaCajaCerrada_SeRechaza` | no se registran entradas ni salidas sin un turno abierto |
| `AnularSinMotivo_NoAnula` | sin motivo, la venta no se anula |
| `NuncaQuedaElSistemaSinAdministrador` | no se puede desactivar ni pasar a empleado al último administrador activo; con otro, sí |
| `LaConexionSeCifraSiElServidorLoPermite` | la conexión pide TLS por omisión |
| `ConCai_LasFacturasSeNumeranSeguidas` | dos ventas reciben `…-00000001` y `…-00000002` con el CAI, el RTN y el ISV guardados |
| `ConCai_UnaVentaQueFalla_NoGastaNumero` | una venta rechazada por falta de stock no consume número |
| `ConCai_UnRangoAgotado_RechazaLaVentaSinGuardarNada`, `ConCai_UnCaiVencido_RechazaLaVenta` | sin CAI vigente no se cobra y no cambia el stock |
| `ConCai_SinRtnDelNegocio_NoSeFactura`, `ConCai_ElRtnDelClienteDebeSerValido` | se exige el RTN del negocio y un RTN de cliente válido |
| `ConCai_VariasCajasALaVez_NumerosDistintosYSinHuecos` | 12 cobros simultáneos reciben los números 1 a 12, sin repetir ni saltar |
| `ConCai_AnularMarcaLaFacturaYNoReusaElNumero` | anular deja la factura "Anulada" y la siguiente venta usa el número siguiente |
| `ConCai_LasTasasCambiadasEnOtraCaja_RechazanLaVenta` | si otra caja cambió el ISV, la venta calculada con la tasa vieja se rechaza |
| `UnRangoQueSeCruza_NoSeRegistra`, `UnEmpleado_NoPuedeRegistrarCaiNiActivarLaFacturacion` | rangos encimados y CAI inválidos se rechazan; un empleado no administra la facturación |
| `ElImpuestoDelProducto_SeGuardaYPasaAlDetalle` | el tipo de impuesto del producto se guarda y queda en el detalle de la venta |
| `RestaurarUnaCopiaVieja_NoRetrocedeLaNumeracion` | tras restaurar una copia anterior, la próxima factura no repite números ya entregados y las facturas emitidas después siguen en el libro |
| `RestaurarUnaCopiaVieja_UnaFacturaAnuladaSigueAnulada` | una factura anulada después de la copia sigue anulada, su venta también, y el stock devuelto cuadra con el kardex |
| `UnPrecioQueNoEsElDeLaBase_SeRechazaSinGuardarNada` | un precio distinto del de la base rechaza la venta sin tocar el stock |
| `UnTotalAlterado_SeRechaza` | un total que no coincide con el recalculado se rechaza |
| `ElEfectivoQueNoAlcanza_SeRechazaYElCambioLoCalculaElServidor` | el efectivo corto se rechaza y el cambio lo calcula el servidor |
| `UnaVentaMalArmada_SeRechaza` | sin productos, cantidad cero o negativa y forma de pago desconocida se rechazan |
| `UnEmpleado_SinAutorizacionNoDaDescuento_ConAutorizacionSiYQuedaAnotado` | el descuento de un empleado exige autorización de un administrador, queda en la venta y en la bitácora, y la autorización se gasta |
| `UnaAutorizacion_SoloSirveParaSuAccion` | una autorización para sacar efectivo no sirve para un descuento |
| `UnDescuentoDistintoDelConfigurado_SeRechaza` | un porcentaje de descuento distinto del de `ajustes` se rechaza |
| `UnUsuarioDesactivado_YaNoVende` | un usuario desactivado no puede vender con la sesión abierta |
| `ElMismoCobroConOtroCarrito_NoSeDaPorGuardado` | el mismo cobro con otro carrito avisa con el ticket y el total guardados |
| `ElClienteSaleDeLaBase_YUnCodigoQueNoExisteSeRechaza` | nombre, RTN y DNI salen de la base; un código inexistente o un RTN sin nombre se rechazan |
| `SiOtraCajaCambioLaFacturacion_LaVentaSeRechaza` | si otra caja cambió el modo fiscal, la venta se rechaza |
| `UnProgramaMasViejoQueLaBase_NoVende` | con una base de versión mayor, el programa no vende ni migra |
| `LaReimpresion_SeCuentaYQuedaEnLaBitacora` | cada impresión se cuenta y la reimpresión queda en la bitácora |
| `ElUltimoTicketDeUnCajero_NoEsElDeOtraCaja` | "Reimprimir último" toma el último ticket del usuario, no el de otra caja |
| `UnaSalidaDeEfectivo_ExigeAutorizacionYConcepto` | una salida exige autorización y concepto, el tipo se valida y la autorización se gasta |
| `SiElEsperadoCambioMientrasSeContaba_NoSeCierra` | si el esperado cambió mientras se contaba, el cierre se rechaza |
| `AlRestaurar_UnaAutorizacionDesactivadaNoRevive` | restaurar no reactiva un CAI desactivado, queda en la bitácora y deja la versión de la base |
| `AdivinarLaClaveDeUnAdministradorDesdeLaCaja_LoBloquea` | 5 claves incorrectas al autorizar bloquean a ese administrador |
| `CadaRolNaceConSusPermisos` | cada rol empieza con los permisos de fábrica y el administrador puede todo |
| `UnCajeroNoTocaElInventario_ElDeInventarioSi` | un cajero no ajusta el stock y el rol de inventario sí |
| `UnContadorNoVende` | un contador no puede guardar una venta |
| `UnSupervisorAutorizaConSuPin_UnCajeroNo` | un supervisor autoriza con su PIN; un cajero, aunque tenga PIN, no |
| `UnSupervisorDescuentaSinPedirAutorizacion` | quien tiene el permiso de descontar no necesita autorización |
| `LaSesionSigueAlUsuarioAunqueLeCambienElNombre` | la sesión sigue al usuario por su número aunque le cambien el nombre |
| `LaBitacoraNotaSiAlguienLaCambiaOBorra` | cambiar o borrar una anotación de la bitácora rompe la cadena y se avisa |
| `DosCajasAnotanALaVezSinRomperLaCadena` | muchas anotaciones a la vez dejan la cadena de la bitácora intacta |
| `CadaCajaTieneSuTurno_YElCorteDelDiaLasSuma` | dos cajas abren su turno a la vez, cada corte es de su caja y el resumen del día las suma |
| `UnaDevolucionParcial_DevuelveStockYSaleDeLaCaja` | una devolución parcial devuelve el stock (o no, si salió dañado), anota el kardex y baja el efectivo esperado |
| `UnaDevolucionReintentada_NoSeRegistraDosVeces` | la misma devolución con el mismo `uid` se registra una sola vez y no se devuelve más de lo vendido |
| `UnCajeroDevuelveSoloConAutorizacion` | un cajero devuelve solo con la autorización de un supervisor |
| `ConCai_LaDevolucionEmiteNotaDeCreditoConSuPropioRango` | con CAI, la devolución emite una nota de crédito con su propio rango y la factura de referencia |
| `ConCai_SinRangoDeNotasDeCredito_NoDevuelveNada` | sin CAI de notas de crédito, la devolución se rechaza sin tocar stock ni caja |
| `ConCai_UnaFacturaDeAyerNoSeAnula` | una factura de otro día no se anula |
| `ConCai_UnaVentaGrandePideIdentificarAlCliente` | con CAI, una venta de L 10,000 o más sin RTN ni documento se rechaza |
| `UnClienteExentoCompraSinIsv_UnoNormalNo` | un cliente exento compra sin ISV con su documento (que sale en el ticket); uno normal no puede |
| `UnTicketQueNoSeImprimio_QuedaEnLaColaHastaQueSale` | un ticket que no se imprimió queda en la cola hasta que la impresora vuelve |
| `ConCai_ElLibroEnExcelTraeLibroResumenYNumeracion` | el libro en Excel trae sus tres hojas, las notas de crédito restan y un cajero no lo exporta |
| `UnPagoMixto_RepartePorFormaYElCorteSoloCuentaElEfectivo` | un pago con tarjeta y efectivo guarda cada parte, el cambio sale solo del efectivo, el corte cuenta cada forma y el ticket muestra la referencia |
| `UnPagoMixtoMalArmado_SeRechaza` | tarjeta por más del total, pagos que no cubren, efectivo de más, forma desconocida o monto cero se rechazan sin guardar nada |
| `AlAnularUnaVentaMixtaDeOtroTurno_SoloSaleElEfectivo` | al anular una venta mixta de un turno cerrado, solo la parte en efectivo sale del turno abierto |
| `UnaDevolucionDeVentaMixta_SaleEnEfectivoSiAlcanza` | una devolución de venta mixta sale en efectivo si alcanza lo pagado así; si no, por la tarjeta |
| `LasVentasDeAntes_TienenSuFormaDePagoEnLaTablaPagos` | las ventas sin filas en `pagos` (versiones anteriores, copias viejas) reciben su forma de pago al migrar |
| `UnaVentaEnEspera_SeRetomaUnaSolaVez` | varias cajas retoman a la vez la misma venta en espera y solo una la recibe; un contador no deja ventas en espera |
| `LaVentaEnEsperaGuardaCodigoYCantidad` | la venta en espera conserva productos, cantidades y cliente |
| `CambiarElRolONombre_NoTocaLaContrasena` | cambiar el nombre o el rol sin contraseña no toca la clave; una contraseña corta se rechaza |
| `UnaCopiaDeOtroNegocio_NoSeRestauraSinConfirmarlo` | la copia de otra base (otro `tienda.id`) se rechaza si no se confirma |
| `UnaCopiaDeUnaVersionMasNueva_NoSeRestaura` | una copia de una versión de la base más nueva que la del programa no se restaura |
| `MientrasSeRestaura_NoSeVende_YLaCopiaDiceQueSePierde` | se informa qué ventas se pierden y con el ajuste `mantenimiento` ninguna caja vende |
| `ConSegundaCarpeta_LaCopiaQuedaEnLasDos` | con `respaldo.carpeta2`, cada copia queda también en la segunda carpeta |
| `ElDiagnostico_NoLlevaContrasenas` | el diagnóstico oculta contraseñas, la contraseña cifrada y el token del lector |
| `ElDiagnostico_SeGuardaEnUnZipConElResumen` | el diagnóstico se guarda en un .zip con la versión del programa y de la base |
| `UnServicio_SeVendeSinStock_YNoTocaElKardex` | un servicio se vende sin stock, no va al kardex, anularlo no le suma stock y no recibe entradas |
| `UnProductoConStock_NoPasaAServicio` | un producto con existencias no se convierte en servicio |
| `ElPrecioPorMayor_LoDecideElServidor` | el precio por mayor vale desde la cantidad indicada; con menos (o el normal con más) la venta se rechaza |
| `OtroCodigoDeBarras_EncuentraElProducto_YNoSeRepite` | la caja encuentra el producto por otro código; ningún otro producto lo puede usar; al eliminarlo queda libre |
| `ImportarDesdeCsv_CreaActualizaYAvisaLosErrores` | importar crea productos (con kardex y categoría), actualiza sin tocar el stock y reporta los renglones malos |
| `LaPlantillaDeExcel_SeLeeDeVuelta` | la plantilla .xlsx se lee de vuelta con sus columnas |
| `UnaCompra_SumaStockYPromediaElCosto` | una compra suma el stock, va al kardex y deja el costo promedio ponderado |
| `UnaCompraMalArmada_NoGuardaNada` | una compra con un servicio, sin proveedor, con cantidad cero o con un producto repetido no guarda nada; un cajero no compra |
| `AnularUnaCompra_SacaElStock_SoloSiTodaviaEsta` | anular una compra saca el stock; no se anula dos veces ni si ya se vendió lo que entró |
| `LaVentaGuardaSuCosto_YLaUtilidadLoUsa` | la venta guarda el costo del momento y la utilidad lo usa; las anuladas no cuentan |
| `ElLibroDeReportes_TraeSusNueveHojas` | el libro de reportes trae sus nueve hojas y un cajero no lo puede sacar |
| `VentaAlCredito_RespetaElLimite_YNoEntraAlCajon` | la venta al crédito suma al saldo, no pasa del límite, pide cliente con crédito, no se combina y en el corte va aparte del efectivo |
| `UnAbonoEnEfectivo_EntraALaCaja_YNoPasaDeLoQueDebe` | el abono en efectivo entra a la caja (con tarjeta no), no pasa de lo que debe y pide la caja abierta; el estado de cuenta lleva el saldo |
| `AnularODevolverUnaVentaAlCredito_BajaElSaldo` | anular o devolver una venta al crédito baja el saldo sin sacar efectivo |
| `LaAntiguedadDeSaldos_CubrePrimeroLoMasViejo` | la antigüedad reparte el saldo por días cubriendo primero lo más viejo; un cajero no da crédito |
| `UnaCotizacion_GuardaLosPreciosDelDia_YNoTocaElStock` | la cotización conserva el precio del día, vale 15 días, no toca el stock y rechaza cantidades o clientes inválidos |
| `UnApartado_GuardaLaMercaderia_LosAbonosEntranALaCaja_YAlEntregarSeVende` | apartar descuenta el stock con precio fijo; los abonos en efectivo entran al cajón; no se entrega sin pagar todo; la entrega vende sin descontar dos veces ni sumar efectivo; la forma "Apartado" no sirve en una venta normal |
| `AnularLaEntrega_ReabreElApartado_YCancelarloDevuelveStockYDinero` | anular la entrega deja el apartado pendiente; cancelarlo devuelve el stock y, si se elige, el efectivo; un cajero no cancela |
| `UnaCompraAlCredito_QuedaPorPagar_YElPagoEnEfectivoSaleDelCajon` | lo comprado al crédito (no lo de contado ni lo anulado) queda por pagar; el pago en efectivo sale del cajón; no se paga de más; un cajero no paga |
| `ConPreciosConIsv_ElClientePagaLaEtiqueta_YLasDevolucionesYLaUtilidadCuadran` | pasar a ISV incluido multiplica los precios gravados (no los exentos) y volver los deja igual; no se cambia con apartados pendientes ni lo hace un cajero; una caja con el modo viejo no cobra; la venta, la devolución, el exonerado (paga sin ISV) y la utilidad (sin ISV) cuadran |
| `UnClienteConLista_PagaElPrecioDeSuLista` | el cliente con lista paga el precio con la rebaja o el fijo; sin el cliente ese precio no vale; el precio por mayor gana si es menor; la cotización lleva la lista; borrar la lista devuelve el precio normal; nombres repetidos o rebaja de 100 % no valen; un cajero no maneja listas |
| `UnaReceta_DescuentaSusIngredientesConDecimales` | una receta (combo con ingredientes por peso) descuenta 0.150 kg de carne y un pan por cada hamburguesa |
| `LosProductosConSerie_EntranYSalenConSuNumero_YLlevanGarantia` | la compra y la entrada exigen un número por unidad sin repetir; la venta exige números disponibles, anota la garantía (12 meses) y el ticket los trae; se busca por parte del número; anular la venta los libera; no se apartan |
| `UnaMesa_TomaElPedido_LoMandaACadaEstacion_YAvisaLoQueYaNo` | una mesa tiene una sola cuenta abierta; lo pedido se junta por producto y nota; la cocina y el bar reciben cada uno lo suyo (con las notas) y lo que no se prepara no se manda; lo ya mandado no se repite; bajarlo necesita el permiso de anular y la estación recibe "YA NO"; pasar a una mesa ocupada no vale; una mesa con cuenta abierta no se quita |
| `LaCuentaDeLaMesa_SeCobraUnaSolaVez_YSeCancelaConMotivo` | cobrar la cuenta cierra la mesa en la misma venta y el ticket dice la mesa; otra caja no la vuelve a cobrar (ni descuenta stock); cancelar pide motivo y, con algo en la cocina, el permiso de anular; una cuenta cancelada no se cobra |
| `UnaDevolucion_RegresaLosNumerosQueVuelven` | en una devolución parcial hay que decir cuáles unidades vuelven y deben ser de esa venta; las dañadas quedan de baja; la última vuelve sola; un producto con stock o por peso no pasa a llevar números de serie |
| `UnCombo_DescuentaSusProductos_YLosRegresaAlDevolverYAnular` | vender un combo descuenta sus productos (con el kardex "combo"); devolver uno regresa su parte y anular regresa todo; si no alcanzan, no se vende nada |
| `UnCombo_SeRevisaAlGuardarYNoSeAparta` | un combo no lleva stock propio, no se lleva a sí mismo ni a otro combo y respeta las unidades enteras; lo que va en un combo no pasa a servicio; un combo no se aparta |
| `LosLotes_SaleElQueVenceAntes_YAvisanLosVencidos` | al activar lotes lo que hay queda "sin lote"; entradas y compras crean lotes; vender y ajustar salen del que vence antes; "por vencer" muestra los vencidos; la suma de los lotes es el stock |
| `LasVariantes_CopianElProductoSinStock` | las variantes copian precio, costo y categoría sin stock, toman el siguiente código libre, no se repiten y un cajero no las crea |

### Excel y PDF — `PruebasXlsx.vb`

| Prueba | Comprueba que |
| --- | --- |
| `LasCeldasSeNombranComoEnExcel` | las columnas se nombran A, Z, AA, AZ, BA… |
| `LosNombresDeHojaSeLimpianYNoSeRepiten` | los nombres de hoja quitan caracteres inválidos, no pasan de 31 y no se repiten |
| `UnLibroTieneSusHojasConNumerosYFechasDeVerdad` | el archivo tiene las partes que Excel pide, el XML es válido, los números y fechas no van como texto y un texto que parece fórmula no se ejecuta |
| `ElPdf_TieneSuIndice_SusPaginas_YLosAcentos` | el PDF empieza y termina como debe, cada entrada del índice apunta a su objeto, la tabla larga sigue en otra página ("sigue" y "Página n de N"), acentos y eñes en Windows-1252, paréntesis y barras escapados, una sección vacía dice "Sin datos" y una tabla ancha va en hoja acostada con los textos recortados |

### Actualización automática — `PruebasActualizaciones.vb`

| Prueba | Comprueba que |
| --- | --- |
| `LasEtiquetasSeLeenComoVersiones` | `v1.3.0`, `1.3` y `V2.0.1-beta` se leen como versiones, lo que no es versión se descarta y 1.10 es más nueva que 1.9.9 |
| `SoloSeBajaDeGitHubPorHttps` | solo se descarga por https de github.com, api.github.com o *.githubusercontent.com (no de un dominio que se le parezca ni por http) |
| `LaRespuestaDeGitHub_DaVersionInstaladorYSuma` | de la respuesta de GitHub salen la versión, las notas, el instalador `…Setup….exe` y su archivo `.sha256` (o `SHA256SUMS.txt`); los borradores y las versiones de prueba no se ofrecen |
| `LaSumaSeLeeYSeCompara` | la suma SHA-256 se lee sola o de una lista "suma  archivo", y la de un archivo conocido da el valor correcto |
| `ElInstaladorPuedeApagarLaBusqueda` | si al instalar se desmarcó la casilla de actualizaciones (`instalacion.ini` con `buscar=0`), el programa no pregunta a GitHub al abrir; sin el archivo, sí |

### Marca — `PruebasMarca.vb`

- El menú usa el negro de la marca y el acento es un cian que se lee con texto blanco (4,5:1 o más).
- El logo se dibuja con su escáner cian y fondo transparente.
- La pantalla de entrada muestra el logo sobre el negro de la marca, sin tapar el nombre del negocio.

## Qué no cubren las pruebas automáticas

- Las pantallas (WinForms). Se revisan a mano, recorriendo cada pantalla con datos de demostración, también en modo de alto contraste.
- La impresión física en una impresora térmica.
- El lector con celular en un teléfono real.
- El instalador y la actualización de punta a punta (bajar de GitHub, instalar en silencio y volver a abrir). Se prueban a mano con un borrador de versión.
- Un corte de red real entre la caja y el servidor (se simula reintentando el cobro con el mismo `uid`).

## Agregar una prueba

1. Ponga la lógica en `Datos/` o en una clase sin dependencias de la pantalla (como `TotalesVenta`), para poder probarla sin abrir formularios.
2. Agregue un método `<TestMethod>` en el archivo que corresponda, con un nombre que diga lo que se espera (`Situacion_Resultado`).
3. Si necesita MySQL, póngalo en `PruebasBaseDeDatos.vb`: ese archivo ya prepara y borra la base temporal y omite las pruebas cuando no hay servidor.
