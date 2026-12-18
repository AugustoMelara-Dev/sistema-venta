# Biblia del Sistema de Venta

Lo que cada sesión lee antes de tocar el código. Lo marcado con *(deducido)* salió de leer el repo y el plan, no de una conversación con el dueño.

## Meta

Un punto de venta de escritorio para tiendas pequeñas de Honduras que un cajero usa todo el día sin pensar en él: vende rápido con lector de código de barras, factura con CAI del SAR, cuadra la caja al centavo y no pierde datos ni dinero aunque se vaya la luz o cobren varias cajas a la vez.

## Núcleo

Lo que tiene que sentirse excelente, en este orden:

1. **Vender y cobrar** (Ventas): escanear, cobrar con F12, ticket impreso. Ningún total sale de la pantalla: lo calcula el servidor.
2. **Facturar** con CAI: número de 16 dígitos sin huecos ni repetidos, ISV 15 % y 18 %, exento y exonerado.
3. **La caja**: efectivo esperado = fondo + ventas en efectivo + entradas − salidas; el corte cuadra.
4. **El inventario**: el stock nunca cambia sin rastro en el kardex.

Lo demás (mesas, compras, crédito, reportes) sirve al núcleo y no puede romperlo.

## Referencias *(deducido)*

- Las capturas de `docs/capturas/` son el estilo actual aprobado: menú lateral oscuro, tarjetas claras, un color de acento.
- Los puntos de venta de escritorio comerciales de la región (cajero con teclado, sin ratón).

## Estilo

- Todo el estilo sale de `Tema.vb` (colores, fuentes, alto contraste) y `Ui.vb` (botones, tarjetas, tablas, diálogos). Una pantalla no pone colores ni fuentes a mano.
- Textos en español de Honduras, de usted en la interfaz ("Pulse F12 para cobrar"). Sin mayúsculas sostenidas, sin jerga técnica frente al cajero.
- Cada pantalla tiene estado vacío con qué hacer, y cada error dice qué pasó y qué hacer.

## Plataforma

Windows 10/11, .NET Framework 4.8.1, WinForms, MySQL/MariaDB (XAMPP en la tienda). Se instala con Inno Setup y se actualiza solo desde el repositorio público de descargas.

## Gusto *(deducido)*

- Preferir lo simple y sin dependencias (el PDF y el .xlsx se arman a mano en `Datos/`).
- Pruebas contra un MySQL de verdad, no simulado.
- Documentación para el dueño de la tienda, no para programadores.

## Decisiones

- Solo Honduras: ISV, SAR, lempiras. Nada de otros países.
- Código cerrado, licencia propietaria. El producto se llama "Sistema de Venta".
- `Actualizaciones.Repositorio` apunta a `sistema-venta-pos` y no se cambia nunca.
- Los permisos se revisan en la base, no solo en pantalla.

## Glosario

| Palabra | Qué es |
| --- | --- |
| **CAI** | Código de Autorización de Impresión del SAR: autoriza un rango de números de factura hasta una fecha. |
| **SAR** | Servicio de Administración de Rentas de Honduras. |
| **ISV** | Impuesto Sobre Ventas: 15 % general, 18 % para bebidas alcohólicas, tabaco y otros. |
| **Exento** | Producto que por ley no paga ISV. |
| **Exonerado** | Cliente (por ejemplo, con orden de compra exenta) que no paga ISV aunque el producto sea gravado. |
| **Nota de crédito** | Documento fiscal que devuelve total o parcialmente una factura; tiene su propio rango CAI. |
| **Corte de caja** | Cierre del turno: efectivo esperado contra contado, sobrante o faltante. |
| **Kardex** | Historial de movimientos de stock de un producto. |
| **Apartado** | Producto reservado con abonos hasta pagarlo completo. |
| **Comanda** | Pedido de una mesa que se manda a cocina o bar. |
| **Pre-cuenta** | Lo que debe una mesa, impreso antes de cobrar. |
| **Turno** | Periodo de una caja entre la apertura y el cierre. |
