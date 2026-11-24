# Cambios

Todos los cambios importantes del proyecto. El formato sigue [Keep a Changelog](https://keepachangelog.com/es-ES/1.1.0/) y las versiones, [Versionado Semántico](https://semver.org/lang/es/).

## [Sin publicar]

### Seguridad del cobro (lote 1 del plan completo)

- **El servidor revisa y recalcula cada venta.** Dentro de la misma transacción vuelve a leer el precio y el tipo de impuesto de cada producto (bloqueándolo), toma el descuento y las tasas de la tabla `ajustes` y recalcula subtotal, descuento, impuesto, total y cambio. Si algo no coincide con lo que mostró la caja, la venta se rechaza sin guardar nada. Si cambió un precio, la caja pone los precios nuevos en el carrito y pide cobrar de nuevo.
- Se rechazan ventas sin productos, con cantidades en cero o negativas, con un producto repetido, con una forma de pago desconocida o con efectivo que no alcanza.
- **Descuentos y salidas de efectivo con autorización.** Un empleado solo da el descuento o saca efectivo si un administrador escribe su usuario y contraseña en esa caja (sin cerrar la sesión). La autorización vale para una sola acción, durante 10 minutos. Quién autorizó queda en la venta (`descuento_autorizado_por`) o en el movimiento (`autorizado_por`). Una salida exige concepto y el tipo de movimiento se valida.
- **Bitácora** (`bitacora`): descuentos autorizados, salidas de efectivo, productos quitados del carrito, ventas descartadas, reimpresiones y restauraciones, con usuario, equipo y quién autorizó. Restaurar una copia no la borra.
- **Arqueo ciego.** Un empleado no ve el efectivo esperado en Caja ni en Inicio: cuenta lo que hay y el sistema compara al cerrar. Si a un administrador se le mostró el esperado y cambió mientras contaba, el cierre se rechaza para que vuelva a contar.
- **Un usuario desactivado deja de vender** al momento, aunque tenga la sesión abierta.
- **Mismo cobro con otro carrito.** Si tras un fallo se cambia el carrito y se vuelve a cobrar, ya no se da por guardada la venta anterior como si fuera la misma: se avisa con el ticket y el total que de verdad quedaron (huella SHA-256 del cobro en `ventas.huella`).
- **Carrito bloqueado tras un fallo de conexión** hasta saber si la venta se guardó. Al averiguarlo, se desbloquea o se termina el cobro.
- El cliente sale de la base cuando hay código (nombre, RTN y DNI); un código que no existe se rechaza. Un RTN exige nombre. El DNI se guarda en la venta (`cliente_documento`).
- Si otra caja activa o apaga la facturación fiscal, la venta se rechaza y se pide volver a abrir Ventas.
- Autorizar con la contraseña de un administrador cuenta como intento fallido: a los 5, ese usuario queda bloqueado 5 minutos, igual que al iniciar sesión.

### Agregado

- El impuesto sin factura y el descuento pasan del `config.ini` de cada caja a la tabla `ajustes` (`venta.impuesto`, `venta.descuento`): todas las cajas cobran igual. Al actualizar se copian los valores de la primera caja que abre el programa nuevo.
- **Versión de la base** (`ajustes.esquema.version`). Un programa más viejo que la base no vende ni migra y pide instalar la versión nueva. Las migraciones de varias cajas a la vez se hacen de a una (`GET_LOCK`).
- El ticket **reimpreso** sale como COPIA y se cuenta en `ventas.impresiones`. "Reimprimir último" reimprime el último ticket de quien usa la caja, no el último de todas las cajas.
- La **vista previa** del carrito dice "VISTA PREVIA — NO ES UN COMPROBANTE" y ya no muestra el número que tendría la venta.
- Buscar un cliente por nombre muestra una lista cuando hay varios (antes tomaba el primero). También busca por RTN y DNI.
- El **cambio** queda a la vista y en grande hasta empezar la venta siguiente.
- Pregunta antes de perder un carrito sin cobrar al cambiar de pantalla, cerrar sesión o salir.
- Un código escaneado por error en "Efectivo recibido" ya no cobra: se reconoce la ráfaga del lector y se agrega el producto. Un efectivo absurdo (más de 20 veces el total) pide confirmación.
- Manejador global de errores: un error que ninguna pantalla atrapó queda en el registro, muestra un aviso entendible y el programa sigue abierto.
- Índices `ix_ventas_turno` y `ix_detalle_producto` para el corte de caja y el historial de productos.
- 23 pruebas nuevas (142 en total).

### Cambiado

- Las ventas llevan la **fecha y hora del servidor**, no la de la computadora de la caja. Inicio avisa si el reloj de Windows difiere 2 minutos o más del servidor.
- En **Productos**, el stock de un producto que ya existe no se edita: se cambia en **Inventario** con una entrada o un ajuste, que quedan en los movimientos.
- **Eliminar** un producto con ventas o movimientos lo da de baja: deja de venderse y de listarse, pero su historial se conserva y las devoluciones le regresan el stock. Su código de barras queda libre. Sin historial se borra.
- Anular una venta exige un motivo. Cancelar el cuadro del motivo ya no anula.

### Corregido

- El descuento repartido entre tipos de impuesto podía dejar una parte negativa con montos de centavos. Ahora se reparte por resto mayor y cada parte queda entre cero y su importe.
- Restaurar una copia volvía a activar una autorización de CAI que se había desactivado después de la copia.
- Eliminar un producto revisaba su historial fuera de la transacción: una venta en otra caja en ese momento podía quedar apuntando a un producto borrado.
- Dos administradores que registraban a la vez un rango de CAI para el mismo punto de emisión podían pasar los dos la revisión.
- `config.ini` se escribe completo en un temporal y se reemplaza de una vez: un corte de luz ya no lo deja a medias.
- "Probar conexión" cambiaba la conexión del programa aunque no se guardara.
- Un nombre de negocio largo se cortaba en el menú y en el inicio de sesión; ahora se achica la letra y el nombre completo aparece al pasar el mouse.
- Los clientes de ejemplo tenían RTN de 8 dígitos; con facturación activa, el RTN de un cliente debe tener 14.
- Si otra computadora cerraba la caja justo antes de cobrar, la venta se guardaba sin turno y no aparecía en ningún corte. Ahora se rechaza y se pide abrir la caja.
- Editar un producto mientras se vendía devolvía al stock las unidades vendidas (con un "Ajuste" falso en el kardex).
- El ajuste por conteo usaba el stock leído antes de contar. Si cambió mientras se contaba, ahora se avisa y no se ajusta.
- Un empleado podía bajar el stock registrando una entrada negativa.
- Se podía desactivar al último administrador, o cambiarlo a empleado, y dejar el sistema sin ninguno.
- Restaurar una copia vieja volvía a dejar como emitida una factura anulada después de la copia. Ahora sigue anulada, su venta también, y el stock devuelto se conserva.
- Dos cajas que vendían los mismos productos en distinto orden podían trabarse y mostrar "problema inesperado". Ahora el stock se descuenta siempre en el mismo orden y, si aun así chocan, la venta se reintenta sola.
- Al facturar, cada caja bloqueaba las autorizaciones de todos los puntos de emisión (faltaba un índice).

## [1.2.0] — 2026-11-17

### Agregado

- **Facturación con CAI del SAR (Honduras)**, que se activa en la nueva pantalla **Facturación**. Cada venta recibe un número `000-001-01-00000001` del CAI vigente de su caja, sin saltos ni repetidos aunque cobren varias cajas a la vez; si la venta falla, el número no se gasta. El ticket sale como factura: RTN del emisor y del cliente, CAI, desglose de importe exento, gravado e ISV 15 % y 18 %, total en letras, rango autorizado y fecha límite. La factura emitida no cambia (solo puede pasar a Anulada) y restaurar una copia vieja no repite números. Avisos de CAI por vencer o por agotarse en Facturación e Inicio. Libro de ventas en CSV. Detalles y límites en [docs/facturacion.md](docs/facturacion.md).
- **Tipo de impuesto por producto**: ISV general (15 %), especial (18 %) o exento. El descuento se reparte entre los tipos y el impuesto se calcula por tipo.
- **Primer uso sin claves conocidas.** Con la base vacía, el programa pide crear el usuario administrador (nombre y contraseña propios). Ya no existen `admin`/`admin` ni `cajero`/`cajero`. Los productos y clientes de ejemplo se cargan solo si se marcan.
- **Copias de seguridad automáticas** sin `mysqldump`: una al empezar el día y otra al cerrar la caja, en la carpeta que se elija (se conservan las últimas 30). Nueva pantalla **Copias de seguridad** para hacer una copia, cambiar la carpeta y restaurar; antes de restaurar se guarda una copia del estado actual.
- **Una venta nunca se cobra dos veces.** Cada venta lleva un identificador único; si se pulsa Cobrar de nuevo tras un corte de red, el sistema reconoce la venta ya guardada en lugar de duplicarla.
- **Anular una venta de un turno ya cerrado.** El corte de ese turno no cambia; si se pagó en efectivo, la devolución sale como "Salida" del turno abierto.
- Búsqueda en las listas de **Productos** y **Clientes** (Esc la limpia).
- Confirmaciones con botones que dicen la acción ("Eliminar producto", "Anular venta"). En lo que no se puede deshacer, el botón es rojo y Enter no confirma.
- Mensaje en las tablas vacías y en el carrito vacío, con lo que hay que hacer.
- Ícono propio de la aplicación.
- 109 pruebas automáticas (MSTest): totales, contraseñas, ticket, caja, MySQL, concurrencia (ventas simultáneas sin sobrevender, cerrar la caja mientras se vende, abrir la caja desde varias computadoras), venta repetida, anulación tras el cierre, copias de seguridad y facturación con CAI. En GitHub Actions corren contra un MySQL 8.0 real.
- Bloqueo de 5 minutos tras 5 contraseñas incorrectas seguidas.
- Usuario propio de MySQL (`pos_app`) con permisos solo sobre la base del sistema, en lugar de `root`.
- Documentación completa en `docs/`: manual de usuario, instalación, documentación técnica, base de datos, seguridad y pruebas.

### Cambiado

- La conexión con MySQL se cifra (TLS) si el servidor lo permite. Con `bd.cifrado = requerido` no se conecta sin cifrado.
- La contraseña mínima pasa de 6 a 8 caracteres.
- La interfaz ya no muestra datos técnicos: sin información de MySQL en la barra de estado ni en el inicio de sesión; la conexión pasó a un diálogo aparte (**Configuración → Cambiar conexión**).
- Los errores se muestran con mensajes claros; el detalle técnico va a `errores.log`.
- Los códigos de clientes, categorías y usuarios se asignan solos.
- Un solo botón **Guardar** crea o actualiza en Productos, Clientes y Categorías, con **Nuevo** para empezar en blanco.
- "Kardex" se muestra como **Movimientos**; "Tipo de usuario", como **Rol**.
- Totales de Ventas mostrados como texto, con el símbolo de moneda.
- Ventas tiene una sola acción principal (**Cobrar**); **Agregar** pasa a botón secundario.
- La fila elegida en las tablas se marca con una barra de color; las columnas de montos, fechas y códigos toman su ancho para no cortarse.
- Todos los textos tratan de usted, también el inicio de sesión.
- Los permisos de administrador se comprueban en la base de datos antes de cada acción, no solo en la pantalla.
- Editar el stock de un producto deja el movimiento "Ajuste" en el kardex.
- `Option Strict On` en todo el proyecto.
- Sin CAI, el comprobante se llama **Ticket N°** (no "Factura"); el campo de identificación se llama **RTN** en lugar de RUC.
- Números, fechas y moneda con el formato de Honduras (L 1,234.50) en cualquier Windows (`negocio.formato` en `config.ini`). El CSV lleva los números con punto decimal y sin separador de miles.
- Inicio compara las ventas de hoy con las de **ayer a esta misma hora**.
- Un CAI nuevo debe empezar después del último rango del mismo punto de emisión, y se usa primero el rango más bajo.

### Corregido

- **Cerrar la caja mientras otra computadora vende.** Una venta que entraba justo durante el cierre quedaba en el turno pero fuera del corte, y el efectivo esperado no cuadraba. Ahora el cierre espera a las ventas en curso y las que llegan después ya no entran en el turno cerrado.
- **Abrir la caja desde dos computadoras a la vez** podía dejar dos turnos abiertos. Ahora solo se abre uno.
- Las entradas y salidas de efectivo, y las anulaciones, ya no pueden anotarse en un turno que se está cerrando.
- Renombrar una categoría dejaba sus productos con la categoría anterior.
- Las listas con formulario abrían con una fila marcada que no era la que se editaba.
- El número de factura en tickets de 58 mm podía pasarse del ancho del papel.
- Una contraseña guardada con un formato dañado podía provocar un error en lugar de rechazarse.
- El buscador de Inventario y el del selector de productos no tenían nombre para lectores de pantalla.
- Restaurar una copia vieja borraba las facturas con CAI emitidas después; ahora se conservan.
- El aviso de CAI por vencer salía aunque el siguiente CAI ya estuviera registrado.

## [1.1.0] — 2026-11-16

### Agregado

- Escalado nítido por monitor (`PerMonitorV2`) a 125 %, 150 % y más.
- Lectores de pantalla: nombres automáticos para campos y tablas, botón elegido anunciado y descripción del gráfico de ventas.
- Anillo de foco visible al usar el teclado, también en el menú oscuro.
- Modo de alto contraste de Windows.
- Columna **Estado** (Agotado, Bajo mínimo, Disponible) en Inventario, Productos e Inicio.

### Cambiado

- Contraste WCAG AA en textos secundarios (5,6:1) y en verde (5:1).

## [1.0.0] — 2026-11-16

Primera versión publicada.

### Agregado

- **Inicio:** vendido hoy, tickets, ticket promedio, estado de caja, gráfico de 7 días, productos por agotarse, más vendidos y últimas ventas.
- **Ventas:** lector USB, cámara del celular o búsqueda por nombre; descuento, impuesto, efectivo / tarjeta / transferencia, cambio, ticket ESC/POS o Windows y cajón de dinero.
- **Caja:** turnos con fondo inicial, entradas y salidas de efectivo, cierre con arqueo y corte impreso.
- **Inventario:** filtros, valor del inventario, entrada de mercadería, ajuste por conteo y kardex por producto.
- **Historial de ventas:** rango de fechas, detalle, totales por forma de pago, reimpresión, exportación a Excel y anulación.
- **Usuarios:** administradores y empleados, contraseñas con PBKDF2 y cambio obligatorio en el primer ingreso.
- Creación y actualización automática de la base de datos al iniciar.
- Datos y usuarios de demostración (`admin`, `cajero`).
- Licencia MIT.

[Sin publicar]: https://github.com/AugustoMelara-Dev/sistema-venta-pos/compare/v1.2.0...main
[1.2.0]: https://github.com/AugustoMelara-Dev/sistema-venta-pos/compare/v1.1.0...v1.2.0
[1.1.0]: https://github.com/AugustoMelara-Dev/sistema-venta-pos/compare/v1.0.0...v1.1.0
[1.0.0]: https://github.com/AugustoMelara-Dev/sistema-venta-pos/releases/tag/v1.0.0
