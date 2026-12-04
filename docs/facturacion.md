# Facturación con CAI (Honduras)

El sistema puede emitir **facturas del régimen del SAR** de Honduras: cada venta recibe un número de 16 dígitos dentro de un rango autorizado (CAI), el ISV se desglosa por tasa y el ticket sale con los datos que pide la factura.

> **Antes de usarlo en la tienda, revise el formato con su contador o con el SAR.** El programa sigue el Acuerdo 481-2017 y sus reformas, pero la normativa cambia y cada negocio tiene su situación (exonerados, régimen especial, etc.). La responsabilidad fiscal es del emisor.

Sin activar esta opción, todo funciona como antes: el ticket es un comprobante interno con número propio.

![Facturación](capturas/facturacion.png)

## Contenido

- [Activarla](#activarla)
- [Registrar un CAI](#registrar-un-cai)
- [ISV por producto](#isv-por-producto)
- [Qué lleva la factura](#qué-lleva-la-factura)
- [Varias cajas](#varias-cajas)
- [Avisos](#avisos)
- [Anular una factura](#anular-una-factura)
- [Devoluciones y notas de crédito](#devoluciones-y-notas-de-crédito)
- [Clientes exentos](#clientes-exentos)
- [Libro de ventas](#libro-de-ventas)
- [Lo que todavía no hace](#lo-que-todavía-no-hace)
- [Cómo funciona por dentro](#cómo-funciona-por-dentro)
- [Agregar otro país](#agregar-otro-país)

## Activarla

Solo un administrador.

1. En **Configuración**, escriba el **RTN del negocio** (14 dígitos) y el nombre tal como está registrado en el SAR.
2. Abra **Facturación** en el menú de administración.
3. Marque **Facturar con CAI del SAR (Honduras)**.
4. Revise las tasas: **ISV general 15 %** y **ISV especial 18 %** (bebidas alcohólicas, tabaco y lo demás que la ley grave con 18 %).
5. Escriba el **establecimiento** y el **punto de emisión** de esta caja (por ejemplo `000` y `001`).
6. Pulse **Guardar**.

Las cajas que tengan **Ventas** abierta deben cerrarla y volver a abrirla para tomar los cambios. Si una caja intenta cobrar con tasas viejas, el sistema rechaza la venta y pide volver a abrir Ventas: así nunca sale una factura con el ISV equivocado.

## Registrar un CAI

Con la resolución del SAR a la mano, pulse **Agregar CAI…** y copie:

| Campo | Ejemplo |
| --- | --- |
| CAI | `A1B2C3-D4E5F6-012345-6789AB-CDEF01-23` |
| Establecimiento y punto de emisión | `000` y `001` |
| Número inicial y final | `1` y `500` (solo el correlativo, los últimos 8 dígitos) |
| Fecha límite de emisión | la de la resolución |

El sistema rechaza un CAI con formato inválido, una fecha ya vencida y un rango que se cruce con otro del mismo punto de emisión.

Puede registrar el CAI nuevo **antes** de que se acabe el anterior: el sistema usa primero el que vence antes y, cuando se agota o vence, pasa solo al siguiente.

Si registró un CAI con un error, selecciónelo y pulse **Desactivar**. No se borra nada: las facturas ya emitidas siguen igual.

## ISV por producto

En **Productos**, el campo **Impuesto** de cada producto puede ser:

| Tipo | Uso |
| --- | --- |
| ISV 15 % | la mayoría de los productos (es el valor por omisión) |
| ISV 18 % (especial) | bebidas alcohólicas, cigarrillos y demás productos con tasa especial |
| Exento | productos exentos según la ley |

En la venta, el descuento se reparte entre los tipos en proporción a su importe y el ISV se calcula por tipo. En el ticket, los productos exentos llevan una `E` y los de tasa especial un `*`.

Este campo funciona también sin facturación con CAI: en ese caso las dos tasas son el impuesto de **Configuración**, y los exentos no llevan impuesto.

## Qué lleva la factura

- Nombre, dirección, teléfono y **RTN del emisor** (como estaban al emitirla).
- **FACTURA**, número `000-001-01-00000001` (establecimiento, punto de emisión, tipo de documento y correlativo) y **CAI**.
- Fecha y hora, cajero, cliente y **RTN del cliente** si lo dio.
- Detalle de productos.
- Subtotal, descuento, **importe exento, importe exonerado, gravado 15 %, gravado 18 %, ISV 15 %, ISV 18 %** y total.
- **Total en letras** ("DOSCIENTOS CINCUENTA Y CUATRO LEMPIRAS CON 70/100").
- **Rango autorizado** y **fecha límite de emisión**.
- Espacios para orden de compra exenta, constancia de exonerado y registro SAG.
- "Original: cliente  Copia: emisor" y "La factura es beneficio de todos. ¡Exíjala!".

Entra en papel de 58 y 80 mm. En 58 mm, el CAI se parte en dos renglones después de un guion.

Si el cliente pide factura con RTN, escríbalo en el campo **RTN** de Ventas: debe tener 14 dígitos. Sin RTN la factura sale a nombre de "Consumidor final".

## Varias cajas

Todas las cajas comparten la base de datos, el país y las tasas. El **establecimiento y el punto de emisión son de cada caja** y se guardan en su `config.ini`:

- Si cada caja tiene su propio punto de emisión (lo normal), cada una necesita su CAI.
- Si dos cajas comparten punto de emisión, comparten el CAI: el sistema reparte los números entre ellas sin repetir ni saltar ninguno.

## Avisos

Se ven en **Facturación** y arriba del **Inicio**:

- Falta el RTN del negocio.
- No hay un CAI vigente para esta caja (no se puede cobrar hasta registrarlo).
- El CAI vence en 15 días o menos.
- Quedan 50 números o menos.

En **Ventas**, junto al total, se ve el número de la próxima factura o "Sin CAI vigente".

## Anular una factura

Se anula desde **Historial de ventas**, igual que una venta: devuelve el stock y, si fue en efectivo, el dinero sale de la caja. La factura queda marcada como **Anulada** (con usuario, fecha y motivo) y su número **no se vuelve a usar**. Al reimprimirla, el ticket dice "FACTURA ANULADA".

Una factura **solo se anula el mismo día** en que se emitió. Después, lo que corresponde es una devolución con nota de crédito. Una venta que ya tiene devoluciones tampoco se anula.

## Devoluciones y notas de crédito

Desde **Historial de ventas → Devolver productos** se devuelve una parte de la venta o toda. Con facturación, cada devolución emite una **nota de crédito** (tipo de documento `06`):

- Tiene **su propio CAI y su propio rango**. Regístrelo en **Agregar CAI…** eligiendo **Notas de crédito**. Sin un CAI de notas de crédito vigente para esta caja, el sistema no deja devolver (no se registra nada).
- Indica la **factura que modifica** (número `000-001-01-…`), el cliente y su RTN, el detalle devuelto y el desglose de exento, gravado e ISV, con el mismo descuento y las mismas tasas de la factura.
- Una venta puede tener varias notas de crédito, una por devolución. El total devuelto nunca pasa de lo vendido.
- Si fue en efectivo, el dinero sale de la caja abierta y se descuenta en su corte.

## Clientes exentos

En **Clientes**, marque **Exento de ISV** a los clientes con orden de compra exenta, constancia de exonerado o registro (SAG, diplomáticos, etc.). Al venderles, la caja pide el número del documento; toda la venta va como **importe exonerado** sin ISV y el número sale en la factura. El servidor revisa que el cliente esté marcado como exento: no basta con escribir un número.

Con facturación, una venta de **L 10,000 o más** debe llevar el RTN o el documento del cliente (el monto se cambia con el ajuste `fiscal.monto_identificar`).

## Libro de ventas

En **Facturación**, elija las fechas y pulse **Exportar…**. Se guarda un archivo de Excel (.xlsx, no hace falta tener Excel instalado para crearlo) con tres hojas:

- **Libro de ventas:** fecha, documento (factura o nota de crédito), número, CAI, cliente, RTN, importe exento, gravado e ISV por tasa, descuento, total, estado y factura de referencia de cada documento, en orden de número.
- **Resumen ISV:** por mes, cuántas facturas y notas de crédito hubo y las bases e ISV de cada tasa, con las notas de crédito restando. Es lo que se lleva a la declaración.
- **Numeración:** por cada CAI, cuántos números se emitieron, cuáles se anularon y cuántos quedan sin usar.

También se puede guardar en .csv (solo el libro).

## Lo que todavía no hace

- **Notas de débito** ni otros documentos fiscales distintos de la factura y la nota de crédito.
- **Factura electrónica.** No se envía nada al SAR; es una factura impresa por el sistema autorizado con CAI.
- **Otras monedas.** El total en letras está en lempiras.

## Cómo funciona por dentro

- `Datos/Fiscal.vb`: el módulo `Fiscal` (ajustes, autorizaciones, emisión, anulación, libro de ventas) y la interfaz `IProveedorFiscal`, con su implementación `FiscalHonduras`.
- `Datos/Totales.vb`: `TotalesVenta` calcula las bases y el ISV por tipo; `Letras` convierte el total a letras.
- `Impresion/Ticket.vb`: arma la factura cuando el ticket trae un `DocumentoFiscal`.
- `PantallaFiscal.vb`: la pantalla de administración.

**El número nunca se repite ni se salta.** Al cobrar, dentro de la misma transacción que guarda la venta, se bloquea la autorización (`SELECT … FOR UPDATE`), se toma su número `siguiente`, se suma uno y se guarda el documento. Si la venta falla (por ejemplo, falta stock), se deshace todo y el número no se gasta. Si dos cajas cobran a la vez con el mismo punto de emisión, la segunda espera a la primera.

**La factura no cambia.** `fiscal_documentos` guarda una copia de todo lo que se imprimió (emisor, cliente, CAI, rango, bases, tasas, ISV y total). Cambiar después el nombre del negocio, el CAI o un precio no altera una factura ya emitida. Lo único que cambia es el estado, a **Anulada**.

**Restaurar una copia no retrocede la numeración.** Si se restaura una copia de seguridad vieja, se pierden las ventas posteriores, pero sus números ya se entregaron a los clientes. Por eso, al restaurar, cada autorización conserva el `siguiente` más alto entre el de la copia y el actual, y las facturas emitidas después de la copia se conservan en `fiscal_documentos` (siguen en el libro de ventas aunque su venta ya no esté).

**Los rangos van en orden.** Un CAI nuevo debe empezar después del último número autorizado para el mismo establecimiento y punto de emisión, y se usa primero el rango más bajo. El aviso de vencimiento mira el CAI que vence último: si el siguiente ya está registrado, no avisa.

Las tablas están descritas en [Base de datos](base-de-datos.md#fiscal_autorizaciones).

## Agregar otro país

1. Cree una clase que implemente `IProveedorFiscal` (por ejemplo, `FiscalGuatemala`): nombre de la identificación tributaria, cómo se valida, cómo emitir el documento dentro de la transacción de la venta, los avisos y el monto en letras.
2. Agréguela en `Fiscal.ProveedorPara` con su código de país.
3. Agregue la opción en `PantallaFiscal`.
4. Si su factura lleva otros datos, agregue lo necesario a `DocumentoFiscal` y a `fiscal_documentos`, y el bloque correspondiente en `ImpresorTicket.Componer`.
5. Escriba pruebas como las de `ConCai_*` en `PruebasBaseDeDatos.vb`.

Las tablas `fiscal_autorizaciones` y `fiscal_documentos` sirven para cualquier régimen con rangos autorizados; para factura electrónica (envío al ente fiscal) haría falta además una cola de envío.
