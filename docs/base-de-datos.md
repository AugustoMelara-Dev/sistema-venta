# Base de datos

El sistema usa una base MySQL o MariaDB (por omisión `sistema_venta`) en `utf8mb4` con tablas InnoDB.
El programa la crea y la actualiza solo al iniciar; no hace falta ejecutar scripts a mano.

- Esquema: [`Proyecto Sistema de Venta/Datos/esquema.sql`](../Proyecto%20Sistema%20de%20Venta/Datos/esquema.sql)
- Datos de demostración: [`Proyecto Sistema de Venta/Datos/datos_iniciales.sql`](../Proyecto%20Sistema%20de%20Venta/Datos/datos_iniciales.sql)
- Migraciones: `BD.Migrar` en [`Datos/BD.vb`](../Proyecto%20Sistema%20de%20Venta/Datos/BD.vb)

## Diagrama

```mermaid
erDiagram
    usuarios {
        int id PK
        varchar codigo UK
        varchar nombre UK
        varchar clave_hash
        varchar tipo
        tinyint activo
    }
    genero {
        varchar codigo PK
        varchar nombre UK
    }
    productos {
        varchar codigo PK
        varchar codigo_barras UK
        varchar descripcion
        varchar genero
        decimal precio
        int stock
        int stock_minimo
    }
    clientes {
        varchar codigo PK
        varchar nombre
        varchar ruc
    }
    ventas {
        int id PK
        datetime fecha
        varchar cliente_codigo
        decimal total
        varchar metodo_pago
        varchar estado
        int turno_id
    }
    detalle_venta {
        int id PK
        int venta_id FK
        varchar producto_codigo
        int cantidad
        decimal importe
    }
    turnos_caja {
        int id PK
        datetime abierto
        datetime cerrado
        decimal monto_inicial
        decimal diferencia
    }
    movimientos_caja {
        int id PK
        int turno_id FK
        varchar tipo
        decimal monto
    }
    movimientos_inventario {
        int id PK
        varchar producto_codigo
        varchar tipo
        int cantidad
        int stock_resultante
    }

    ventas ||--|{ detalle_venta : "tiene (FK, borrado en cascada)"
    turnos_caja ||--o{ movimientos_caja : "tiene (FK)"
    turnos_caja ||--o{ ventas : "turno_id"
    clientes |o--o{ ventas : "cliente_codigo"
    productos ||--o{ detalle_venta : "producto_codigo"
    productos ||--o{ movimientos_inventario : "producto_codigo"
    genero ||--o{ productos : "nombre = genero"
```

Solo `detalle_venta → ventas` y `movimientos_caja → turnos_caja` tienen clave foránea declarada. Las demás relaciones son lógicas, a propósito: una venta guarda una copia del nombre del cliente, la descripción y el precio de cada producto. Así el historial y los tickets reimpresos no cambian si después se edita o elimina un producto o un cliente.

## Tablas

### `usuarios`

| Columna | Tipo | Notas |
| --- | --- | --- |
| `id` | INT, autoincremental | Clave primaria |
| `codigo` | VARCHAR(20) | Único. Se asigna solo (UR001, UR002…) |
| `nombre` | VARCHAR(80) | Único. Es el nombre con que se inicia sesión |
| `clave_hash` | VARCHAR(255) | `pbkdf2$iteraciones$sal$hash` (ver [Seguridad](seguridad.md#contraseñas)) |
| `tipo` | VARCHAR(20) | `Administrador` o `Empleado` |
| `activo` | TINYINT(1) | 0 = desactivado, no puede entrar |
| `cambiar_clave` | TINYINT(1) | 1 = debe elegir una contraseña nueva al entrar |
| `intentos_fallidos` | INT | Contraseñas incorrectas seguidas |
| `bloqueado_hasta` | DATETIME, nulo | Fin del bloqueo por intentos fallidos |
| `creado` | DATETIME | Fecha de alta |
| `pin_hash` | VARCHAR(200) | PIN de autorización (4 a 8 números), con el mismo hash que la contraseña. Vacío si no tiene (migración) |

`tipo` es el rol: `Administrador`, `Supervisor`, `Empleado` (se muestra como **Cajero**), `Inventario` o `Contador`.

### `genero` (categorías)

| Columna | Tipo | Notas |
| --- | --- | --- |
| `codigo` | VARCHAR(20) | Clave primaria. Se asigna solo (GN001…) |
| `nombre` | VARCHAR(80) | Único |

En la interfaz se llama **Categoría**. Los productos guardan el **nombre** de la categoría; al renombrarla, el programa actualiza sus productos en la misma transacción. `estacion` (versión 15: `Cocina`, `Bar` o vacío) dice dónde se preparan sus productos en el restaurante.

### `productos`

| Columna | Tipo | Notas |
| --- | --- | --- |
| `codigo` | VARCHAR(30) | Clave primaria (por ejemplo AC001) |
| `codigo_barras` | VARCHAR(64), nulo | Único. Nulo si no tiene |
| `descripcion` | VARCHAR(255) | Nombre completo (sale en el ticket). Índice `ix_productos_descripcion` |
| `nombre` | VARCHAR(150) | Nombre corto o modelo |
| `genero` | VARCHAR(80) | Nombre de la categoría |
| `precio` | DECIMAL(12,2) | Precio de venta |
| `costo` | DECIMAL(12,2) | Costo para el margen (se pone en **Más opciones…** o al importar) |
| `stock` | DECIMAL(12,3) | Nunca queda negativo (las sentencias lo impiden). Con decimales solo si el producto es `fraccionable` (versión 11; antes INT) |
| `stock_minimo` | DECIMAL(12,3) | Por omisión 5 (versión 11; antes INT) |
| `impuesto` | VARCHAR(10) | `general`, `especial` o `exento` (migración) |
| `activo` | TINYINT(1) | 0 = dado de baja: no se vende ni se lista, pero conserva su historial (migración) |
| `controla_stock` | TINYINT(1) | 0 = servicio: se vende sin stock y no va al kardex (versión 5) |
| `precio_mayoreo` | DECIMAL(12,2), nulo | Precio desde `mayoreo_desde` unidades; nulo si no tiene (versión 5) |
| `mayoreo_desde` | INT | Cantidad desde la que vale `precio_mayoreo` (versión 5) |
| `fraccionable` | TINYINT(1) | 1 = se vende por peso o medida: acepta cantidades con hasta 3 decimales (1.5 kg). 0 = solo unidades enteras; el servidor rechaza decimales en ventas, compras, entradas y devoluciones (versión 11) |
| `unidad` | VARCHAR(10) | Unidad que se muestra junto a la cantidad: `kg`, `lb`, `m`… Vacía = unidades (versión 11) |

### `proveedores`, `compras` y `detalle_compra`

Versión 6 (los pedidos, versión 12). `proveedores` (nombre, RTN, teléfono, contacto, `activo`). Cada compra recibida va en `compras` (fecha, proveedor, factura del proveedor, usuario, total, `estado` `Recibida` o `Anulada` con quién y por qué) y sus productos en `detalle_compra` (cantidad, costo por unidad sin ISV, importe). Al registrarla, cada producto suma su stock, anota un movimiento `Compra` en el kardex y su `costo` pasa a ser el promedio ponderado: `(stock × costo + cantidad × costo de compra) / (stock + cantidad)`, o el costo de compra si no había existencias. `detalle_venta.costo` guarda el costo del producto al venderse (nulo en las ventas de antes de la versión 6, que en los reportes usan el costo actual).

Precios con ISV incluido (versión 14): `ajustes.precios.con_isv` (`1` = los precios de los productos ya traen el ISV). Cada venta, cotización y apartado guarda en `precios_con_isv` con qué modo se calculó; así una devolución o una reimpresión se calcula igual aunque después se cambie. En ese modo `total` es la suma de los importes menos el descuento, `base_general` = lo pagado con ISV 15 % ÷ 1.15 (al centavo) e `isv_general` = lo pagado − la base (igual con el 18 %); `subtotal` y `descuento` van sin ISV. La utilidad divide entre 1 + la tasa las ventas de ese modo.

Listas de precio (versión 14): `listas_precio` (nombre único y `porcentaje` de rebaja sobre el precio normal) y `precios_lista` (lista, producto y precio fijo). `clientes.lista_id` (NULL = precio normal) es la lista del cliente. Al guardar una venta, cotización o apartado con cliente, el precio esperado de cada producto es su precio fijo en la lista, o su precio con la rebaja (al centavo); el precio por mayor gana si es menor. Al pasar a precios con ISV incluido, los precios fijos de los productos gravados se convierten igual que los demás.

Restaurante (versión 15): `mesas` (`nombre`, `area`, `orden`, `activo`; quitar una mesa la desactiva). `comandas` es la cuenta de una mesa (`mesa_id`, `estado` `Abierta`, `Cobrada` o `Cancelada`, `abierta`, `mesero`, `personas`, `venta_id` con que se cobró, `cerrada` y `motivo` de la cancelación); una mesa tiene a lo sumo una abierta (se revisa con la fila de la mesa bloqueada). `detalle_comanda` guarda lo pedido (`producto_codigo`, `descripcion`, `cantidad`, `nota` para la cocina, `estacion` copiada de la categoría al pedirlo, quién y cuándo) y `enviado`, cuánto ya salió impreso en la estación: lo que falta mandar es `cantidad − enviado` (negativo = avisar que ya no). Cobrar la cuenta es una venta normal con `DatosTicket.ComandaId`: en la misma transacción `comandas` pasa a `Cobrada` solo si seguía `Abierta`; si no, la venta no se guarda. Van en las copias. Las impresoras de la cocina y el bar se guardan en el `config.ini` de cada computadora (`impresora.cocina`, `impresora.bar`); `ajustes.restaurante.activo` muestra el menú Mesas.

Números de serie (versión 14): `productos.usa_series` y `productos.garantia_meses`. La tabla `series` guarda una fila por unidad (`producto_codigo` y `serie` únicos juntos, `estado` `Disponible`, `Vendida` o `Baja`, `entrada` y `referencia` de la compra o entrada, `venta_id`, `vendida` y `garantia_hasta` = fecha de la venta + los meses de garantía). Una compra o entrada exige un número por unidad; una venta exige números disponibles de ese producto; anular la venta los deja disponibles; una devolución los deja disponibles o de baja (si vuelven dañados); anular la compra da de baja los que no se vendieron. Va en las copias.

Combos y lotes (versión 13): `componentes_producto` (producto combo, producto que lleva y `cantidad` por combo) dice qué descuenta un combo; el combo tiene `controla_stock = 0`. Cada venta anota en `componentes_vendidos` (venta, combo, producto, `cantidad` y `devuelto`) lo que descontó, así una devolución o una anulación regresa exactamente eso aunque después se cambie el combo. `productos.usa_lotes` marca los productos con lotes y `lotes` (producto, `lote`, `vence`, `cantidad` que queda, `inicial`, fecha y referencia) guarda sus existencias por lote: después de cada cambio de stock la suma de sus lotes se iguala al stock, sacando primero del lote que vence antes (los sin fecha al final) o creando un lote con lo que entró (las devoluciones y anulaciones entran "sin lote").

Pedidos que llegan por partes (versión 12): `pedidos_compra` (fecha, proveedor, usuario, nota, `estado` `Pendiente`, `Parcial`, `Recibido` o `Cerrado`, y quién lo cerró, cuándo y por qué) y `detalle_pedido` (producto, descripción, `cantidad` pedida, `recibido` y costo esperado, todas las cantidades DECIMAL(12,3)). El pedido no toca el stock ni las cuentas por pagar. Cada entrega es una compra normal con `compras.pedido_id` (NULL en las compras sin pedido) y suma a `recibido`; no pasa de lo pedido. Anular la compra de una entrega le resta a `recibido` y recalcula el estado (salvo que el pedido esté cerrado).

### `cuenta_cliente`

Versión 7. La cuenta de crédito de cada cliente: `cliente_codigo`, `fecha`, `tipo` (`Cargo`, `Abono`, `Anulación`, `Devolución`), `monto` (positivo los cargos, negativo lo demás), `venta_id`, `referencia`, `metodo` del abono, `usuario` y `turno_id`. El saldo es `SUM(monto)`. `clientes.limite_credito` es el límite (0 = sin crédito). Una venta al crédito guarda en `pagos` el método `Crédito` y el cargo en la misma transacción, con el cliente bloqueado (`FOR UPDATE`) para que dos cajas no pasen juntas del límite. Un abono en efectivo también es una `Entrada` en `movimientos_caja` del turno abierto.

### `cotizaciones` y `detalle_cotizacion`

Versión 8. Cada cotización guarda fecha, `vence`, cliente (opcional), nota, subtotal, impuesto, total, las tasas con que se calculó y el usuario; sus productos van en `detalle_cotizacion` con el precio y el tipo de impuesto del día. No tocan el stock ni la caja.

### `apartados`, `detalle_apartado` y `abonos_apartado`

Versión 8. Un apartado (`estado` `Pendiente`, `Entregado` o `Cancelado`) es de un cliente, tiene `vence`, el total y las tasas del día, y al entregarse el `venta_id` de la venta que se hizo. `detalle_apartado` guarda precio, impuesto y si el producto llevaba stock (`controla_stock`): ese stock se descuenta al apartar (kardex `Apartado`) y vuelve al cancelar (`Apartado cancelado`). `abonos_apartado` guarda cada abono (monto, forma, referencia, usuario, turno); un abono en efectivo también es una `Entrada` en `movimientos_caja`, y la devolución al cancelar es un abono negativo y una `Salida`. La venta de la entrega se paga con el método `Apartado` (en `pagos`): no descuenta otra vez el stock y en el corte no suma al efectivo. Si esa venta se anula, el apartado vuelve a `Pendiente` con su mercadería guardada.

### `pagos_proveedor`

Versión 8. Pagos a proveedores (monto, forma, referencia, usuario, turno). Lo que se le debe a un proveedor es la suma de sus compras con `compras.al_credito = 1` que no están anuladas menos sus pagos. Un pago en efectivo también es una `Salida` en `movimientos_caja`.

### `codigos_producto`

Otros códigos de barras de un producto (versión 5): `codigo` (VARCHAR(64), clave primaria) y `producto_codigo`. La caja busca primero en `productos.codigo` y `productos.codigo_barras` y después aquí; ningún código se repite entre las dos tablas. Al eliminar un producto se borran sus códigos.

### `clientes`

| Columna | Tipo | Notas |
| --- | --- | --- |
| `codigo` | VARCHAR(20) | Clave primaria. Se asigna solo (CL001…). CL001 es "Consumidor final" |
| `nombre` | VARCHAR(150) | Índice `ix_clientes_nombre` |
| `direccion`, `ruc`, `dni`, `celular`, `mail` | VARCHAR | Opcionales |
| `fecha_registro`, `fecha` | DATE | Fecha de alta (las dos se llenan con la misma fecha) |
| `exento` | TINYINT(1) | 1 = exento de ISV (orden de compra exenta, constancia o registro). Solo a estos clientes se les vende sin ISV (migración) |

### `ventas`

| Columna | Tipo | Notas |
| --- | --- | --- |
| `id` | INT, autoincremental | Es el **número de ticket** (se muestra como 000054). La factura con CAI tiene su propio número en `fiscal_documentos` |
| `fecha` | DATETIME | Hora del servidor (`NOW()`), la misma que la de su factura. Índice `ix_ventas_fecha_estado` (`fecha`, `estado`, `total`); el último ticket de cada cajero usa `ix_ventas_cajero` (`cajero`, `id`) |
| `cliente_codigo` | VARCHAR(20), nulo | |
| `cliente_nombre`, `cliente_ruc` | VARCHAR | Copia al momento de la venta |
| `cajero` | VARCHAR(80) | Usuario que cobró |
| `subtotal`, `descuento`, `impuesto`, `total` | DECIMAL(12,2) | |
| `impuesto_porc` | DECIMAL(5,2) | Porcentaje aplicado en esa venta |
| `recibido`, `cambio` | DECIMAL(12,2) | Solo en efectivo |
| `metodo_pago` | VARCHAR(20) | `Efectivo`, `Tarjeta` o `Transferencia` (migración) |
| `estado` | VARCHAR(12) | `Completada` o `Anulada` (migración) |
| `turno_id` | INT, nulo | Turno de caja en que se cobró (migración) |
| `anulada_por`, `anulada_fecha`, `anulada_motivo` | | Quién, cuándo y por qué se anuló (migración) |
| `anulada_turno_id` | INT, nulo | Turno que estaba abierto al anular (0 si no había). Si es distinto de `turno_id`, la anulación no cambia el corte del turno original (migración) |
| `impuesto_especial_porc` | DECIMAL(5,2) | Tasa especial aplicada (migración) |
| `base_general`, `base_especial`, `base_exenta`, `isv_general`, `isv_especial` | DECIMAL(12,2), nulos | Desglose del impuesto por tipo, ya con el descuento. Nulos en ventas de versiones anteriores (migración) |
| `uid` | VARCHAR(36), nulo | Identificador único que genera la caja para cada venta. Índice único `ux_ventas_uid`: un reintento del mismo cobro no crea otra venta (migración) |
| `huella` | CHAR(64), nulo | SHA-256 del contenido del cobro (productos, cantidades, precios, descuento, forma de pago, cliente y total). Con el mismo `uid` y otra huella, el reintento se rechaza (migración) |
| `descuento_porc` | DECIMAL(5,2) | Porcentaje de descuento aplicado (migración) |
| `descuento_autorizado_por` | VARCHAR(80) | Administrador que dio o autorizó el descuento (migración) |
| `cliente_documento` | VARCHAR(30) | DNI u otro documento del cliente (migración) |
| `impresiones` | INT | Veces que se imprimió; desde la segunda sale como COPIA (migración) |
| `exento_documento` | VARCHAR(60) | Número de la orden de compra exenta, constancia o registro de una venta exenta (migración) |

### `detalle_venta`

| Columna | Tipo | Notas |
| --- | --- | --- |
| `id` | INT, autoincremental | |
| `venta_id` | INT | FK a `ventas.id`, `ON DELETE CASCADE` |
| `producto_codigo` | VARCHAR(30) | |
| `descripcion` | VARCHAR(255) | Copia al momento de la venta |
| `cantidad` | DECIMAL(12,3) | Versión 11 (antes INT) |
| `precio`, `importe` | DECIMAL(12,2) | `importe = cantidad × precio` |
| `impuesto` | VARCHAR(10) | Tipo de impuesto del producto al venderlo (migración) |
| `devuelto` | DECIMAL(12,3) | Unidades ya devueltas. Nunca pasa de `cantidad` (migración; DECIMAL desde la versión 11) |
| `precio_lista` | DECIMAL(12,2), nulo | Versión 10. Precio de lista cuando el renglón se vendió más barato con autorización (`precio` es el rebajado); NULL si no. La rebaja queda en la bitácora (`Precio rebajado`) con quién la autorizó |

### `turnos_caja`

| Columna | Tipo | Notas |
| --- | --- | --- |
| `id` | INT, autoincremental | Número de turno |
| `abierto` | DATETIME | |
| `cerrado` | DATETIME, nulo | **Nulo = turno abierto.** Solo puede haber uno por caja |
| `usuario_apertura`, `usuario_cierre` | VARCHAR(80) | |
| `monto_inicial` | DECIMAL(12,2) | Fondo con que se abrió |
| `efectivo_esperado`, `efectivo_contado`, `diferencia` | DECIMAL(12,2), nulos | Se llenan al cerrar. Diferencia = contado − esperado |
| `nota` | VARCHAR(255) | |
| `caja_id` | INT | Caja del turno (`cajas.id`). Los turnos de antes quedan en la caja 1. Índice `ix_turnos_caja` (`caja_id`, `cerrado`): **un turno abierto por caja** (migración) |
| `fondo_siguiente` | DECIMAL(12,2), nulo | Efectivo que se dejó para el turno siguiente; el resto del contado es el retiro (migración) |
| `conteo` | VARCHAR(500) | Conteo por billetes y monedas, como `500x2; 100x3; 1x7` (migración) |

### `movimientos_caja`

Entradas y salidas de efectivo que no son ventas.

| Columna | Tipo | Notas |
| --- | --- | --- |
| `turno_id` | INT | FK a `turnos_caja.id` |
| `fecha` | DATETIME | |
| `tipo` | VARCHAR(10) | `Entrada` o `Salida` |
| `monto` | DECIMAL(12,2) | Siempre positivo; el tipo da el signo |
| `concepto`, `usuario` | VARCHAR | Una salida siempre lleva concepto |
| `autorizado_por` | VARCHAR(80) | Administrador que autorizó la salida (migración) |

### `movimientos_inventario` (kardex)

Cada cambio de stock, con el saldo que dejó.

| Columna | Tipo | Notas |
| --- | --- | --- |
| `fecha` | DATETIME | |
| `producto_codigo` | VARCHAR(30) | Índice por producto y fecha |
| `tipo` | VARCHAR(20) | `Venta`, `Entrada`, `Ajuste` o `Anulación` |
| `cantidad` | DECIMAL(12,3) | Negativa si sale stock (versión 11; antes INT) |
| `stock_resultante` | DECIMAL(12,3) | Stock después del movimiento (versión 11; antes INT) |
| `referencia` | VARCHAR(150) | Por ejemplo "Ticket 000053" o el motivo del ajuste |
| `usuario` | VARCHAR(80) | |

### `ajustes`

Ajustes comunes a todas las cajas, como clave y valor:

| Clave | Qué es | Dónde se cambia |
| --- | --- | --- |
| `fiscal.pais` | `HN` o vacío (sin facturación fiscal) | Facturación |
| `impuesto.general`, `impuesto.especial` | Tasas con facturación fiscal | Facturación |
| `venta.impuesto` | Impuesto sin facturación fiscal | Configuración |
| `venta.descuento` | Porcentaje del descuento de Ventas | Configuración |
| `bascula.modo` | Qué traen las etiquetas de la báscula: vacío (no se usa), `peso` o `precio` | Configuración → Báscula de etiquetas |
| `bascula.digitos` | Cifras del código del producto en la etiqueta (4, 5 o 6; por omisión 5) | Configuración → Báscula de etiquetas |
| `esquema.version` | Versión de la base (ver Migraciones) | La pone el programa |
| `tienda.id` | Identificador único de esta base (un UUID); va en cada copia para avisar si se restaura la de otro negocio | La pone el programa |
| `mantenimiento` | Existe solo mientras se restaura una copia: ninguna caja vende hasta que se borra | La pone el programa |

### `bitacora`

| Columna | Tipo | Notas |
| --- | --- | --- |
| `fecha` | DATETIME | Índice `ix_bitacora_fecha` |
| `usuario` | VARCHAR(80) | Usuario de la sesión |
| `accion` | VARCHAR(40) | `Descuento`, `Salida de efectivo`, `Producto quitado`, `Venta descartada`, `Reimpresión`, `Devolución`, `Permisos`, `PIN`, `Restauración`… |
| `detalle` | VARCHAR(500) | |
| `autorizado_por` | VARCHAR(80) | Quien autorizó, si fue otro |
| `equipo` | VARCHAR(80) | Nombre de la computadora |
| `anterior`, `huella` | CHAR(64), nulos | Huella SHA-256 de la anotación anterior y de esta. Encadenan la bitácora (ver [Seguridad](seguridad.md#bitácora)) (migración) |

### `bitacora_cadena`

Una sola fila (`id` = 1) con la huella de la última anotación (`ultima`). Se bloquea con `FOR UPDATE` al anotar, para que dos cajas no rompan la cadena.

### `roles_permisos`

| Columna | Tipo | Notas |
| --- | --- | --- |
| `rol`, `permiso` | VARCHAR | Clave primaria. Un permiso por fila (ver [Seguridad](seguridad.md#roles-y-permisos)). El administrador no necesita filas: puede todo |

### `cajas`

| Columna | Tipo | Notas |
| --- | --- | --- |
| `id` | INT, autoincremental | |
| `nombre` | VARCHAR(60) | Único (`Caja 1`, `Caja 2`…) |
| `equipo` | VARCHAR(80) | Computadora que la usa. La primera computadora toma la caja 1; cada una nueva crea la suya |
| `activa` | TINYINT(1) | |

### `devoluciones` y `detalle_devolucion`

Cada devolución (parcial o total) de una venta, con sus montos recalculados con el descuento y las tasas de la venta.

| Columna | Tipo | Notas |
| --- | --- | --- |
| `id` | INT, autoincremental | Número de devolución |
| `venta_id` | INT | Venta devuelta |
| `fecha` | DATETIME | Hora del servidor |
| `usuario`, `autorizado_por`, `motivo` | VARCHAR | |
| `turno_id` | INT, nulo | Turno abierto al devolver; si fue en efectivo, sale de ese turno |
| `metodo_pago` | VARCHAR(20) | El de la venta |
| `subtotal`, `descuento`, `impuesto`, `total` | DECIMAL(12,2) | |
| `base_general`, `base_especial`, `base_exenta`, `isv_general`, `isv_especial` | DECIMAL(12,2) | Desglose para la nota de crédito |
| `uid` | VARCHAR(36), nulo | Único: un reintento no la registra dos veces |

`detalle_devolucion` guarda por línea: `devolucion_id`, `detalle_id` (línea de `detalle_venta`), `producto_codigo`, `descripcion`, `cantidad`, `precio`, `impuesto`, `importe` y `devuelto_al_stock` (0 = salió dañado y no vuelve al inventario).

### `pagos`

Cada forma de pago de una venta. La suma de `monto` es el total de la venta.

| Columna | Tipo | Notas |
| --- | --- | --- |
| `venta_id` | INT | Índice `ix_pagos_venta_monto` (`venta_id`, `metodo`, `monto`): los totales por forma de pago se leen del índice |
| `metodo` | VARCHAR(20) | `Efectivo`, `Tarjeta` o `Transferencia` |
| `monto` | DECIMAL(12,2) | Lo aplicado a la venta. En efectivo no incluye el cambio (`ventas.recibido` y `ventas.cambio` guardan lo entregado y el cambio) |
| `referencia` | VARCHAR(60) | Voucher o número de transferencia (opcional) |

`ventas.metodo_pago` es la forma de pago, o `Mixto` si hay varias. Las ventas sin filas en `pagos` (de antes de la versión 4 o de una copia vieja restaurada) reciben una fila con su total y su forma de pago cada vez que se completa la base (`BD.CompletarPagos`).

### `ventas_espera`

Carritos dejados en espera, hasta que una caja los retoma (y se borran). Columnas: `equipo`, `usuario`, `creado`, `nota`, `cliente_codigo`, `lineas` (código y cantidad por renglón) y `total` (solo para mostrar). Al retomarla, los precios son los de ese momento. No entra en las copias de seguridad.

### `cola_impresion`

Comprobantes que no se pudieron imprimir, por computadora.

| Columna | Tipo | Notas |
| --- | --- | --- |
| `equipo` | VARCHAR(80) | Computadora donde falló |
| `tipo`, `referencia` | | `venta` o `devolucion`, y su número |
| `creado`, `intentos`, `ultimo_error` | | |
| `impreso` | DATETIME, nulo | **Nulo = pendiente** |

### `fiscal_autorizaciones`

Autorizaciones de numeración (en Honduras, el CAI con su rango). Ver [Facturación](facturacion.md).

| Columna | Tipo | Notas |
| --- | --- | --- |
| `id` | INT, autoincremental | |
| `tipo_documento` | CHAR(2) | `01` = factura, `06` = nota de crédito (cada tipo tiene su CAI y su rango) |
| `cai` | VARCHAR(40) | |
| `establecimiento`, `punto_emision` | CHAR(3) | |
| `rango_desde`, `rango_hasta` | INT | Correlativos autorizados |
| `siguiente` | INT | Próximo correlativo. Se bloquea con `FOR UPDATE` al cobrar; nunca retrocede, ni al restaurar una copia |
| `fecha_limite` | DATE | Fecha límite de emisión |
| `activa` | TINYINT(1) | 0 = desactivada a mano |
| `creada`, `usuario` | | Quién la registró |

Índice único sobre `cai`, `tipo_documento`, `establecimiento`, `punto_emision` y `rango_desde`.

### `fiscal_documentos`

Cada factura y cada nota de crédito emitida, con una copia de lo que se imprimió. No se modifica: solo `estado` de una factura puede pasar de `Emitida` a `Anulada`. Índice único `uq_fiscal_documento` (`venta_id`, `tipo_documento`, `devolucion_id`): una factura por venta y una nota de crédito por devolución.

| Columna | Tipo | Notas |
| --- | --- | --- |
| `venta_id` | INT | Venta que la originó. No es FK: la factura se conserva aunque se restaure una copia anterior a la venta |
| `autorizacion_id`, `correlativo` | INT | FK a `fiscal_autorizaciones.id`. Índice único (`autorizacion_id`, `correlativo`): un número no se usa dos veces |
| `numero` | VARCHAR(19) | `000-001-01-00000001` |
| `cai`, `fecha_limite`, `rango_desde`, `rango_hasta` | | Copia de la autorización |
| `fecha` | DATETIME | |
| `emisor_nombre`, `emisor_rtn`, `cliente_nombre`, `cliente_rtn` | VARCHAR | |
| `base_general`, `base_especial`, `base_exenta`, `tasa_general`, `tasa_especial`, `isv_general`, `isv_especial`, `descuento`, `total` | DECIMAL | Desglose impreso |
| `estado` | VARCHAR(12) | `Emitida` o `Anulada` |
| `anulada_por`, `anulada_fecha`, `anulada_motivo` | | |
| `devolucion_id` | INT | 0 en una factura; en una nota de crédito, la devolución que la originó (migración) |
| `documento_referencia` | VARCHAR(30) | En una nota de crédito, el número de la factura que modifica (migración) |

## Datos iniciales

El esquema solo crea el cliente `CL001` "Consumidor final". No hay usuarios de fábrica: con la tabla `usuarios` vacía, el inicio de sesión pide crear el primer administrador. Si en ese momento se marca **Cargar productos y clientes de ejemplo**, se ejecuta `datos_iniciales.sql` (categorías, productos y clientes de demostración, con `INSERT IGNORE`).

## Migraciones

Al iniciar, `BD.AsegurarEsquema`:

1. crea la base si no existe;
2. ejecuta `esquema.sql` (solo `CREATE TABLE IF NOT EXISTS`);
3. agrega, si faltan, las columnas nuevas de versiones posteriores, consultando `information_schema.COLUMNS`:

| Tabla | Columnas agregadas por migración |
| --- | --- |
| `ventas` | `metodo_pago`, `estado`, `turno_id`, `anulada_por`, `anulada_fecha`, `anulada_motivo`, `uid` (con índice único `ux_ventas_uid`), `anulada_turno_id`, `impuesto_especial_porc`, `base_general`, `base_especial`, `base_exenta`, `isv_general`, `isv_especial`, `huella`, `descuento_porc`, `descuento_autorizado_por`, `cliente_documento`, `impresiones` |
| `movimientos_caja` | `autorizado_por` |
| `detalle_venta` | `impuesto` |
| `productos` | `costo`, `impuesto`, `activo` |
| `usuarios` | `cambiar_clave`, `intentos_fallidos`, `bloqueado_hasta`, `pin_hash` |
| `turnos_caja` | `caja_id`, `fondo_siguiente`, `conteo` |
| `clientes` | `exento` |
| `bitacora` | `anterior`, `huella` |
| `fiscal_documentos` | `devolucion_id`, `documento_referencia` |

La versión 3 además crea `roles_permisos`, `bitacora_cadena`, `cajas`, `devoluciones`, `detalle_devolucion` y `cola_impresion`, agrega `ventas.exento_documento` y `detalle_venta.devuelto`, cambia el índice único de `fiscal_documentos` (`uq_fiscal_venta` por `uq_fiscal_documento`, para que una venta tenga varias notas de crédito) y carga los permisos de fábrica de cada rol una sola vez. La versión 4 crea `pagos` (y completa las ventas anteriores) y `ventas_espera`. La versión 5 agrega `controla_stock`, `precio_mayoreo` y `mayoreo_desde` a `productos` y crea `codigos_producto`. La versión 6 crea `proveedores`, `compras` y `detalle_compra` y agrega `detalle_venta.costo`. La versión 7 agrega `clientes.limite_credito` y crea `cuenta_cliente`. La versión 8 crea `cotizaciones`, `detalle_cotizacion`, `apartados`, `detalle_apartado`, `abonos_apartado` y `pagos_proveedor` y agrega `compras.al_credito`. La versión 10 agrega `detalle_venta.precio_lista`. La versión 12 crea `pedidos_compra` y `detalle_pedido` y agrega `compras.pedido_id`. La versión 13 crea `componentes_producto`, `componentes_vendidos` y `lotes` y agrega `productos.usa_lotes`. La versión 14 agrega `precios_con_isv` a `ventas`, `cotizaciones` y `apartados`, crea `listas_precio` y `precios_lista`, agrega `clientes.lista_id`, `productos.usa_series` y `productos.garantia_meses` y crea `series`. La versión 15 crea `mesas`, `comandas` y `detalle_comanda` y agrega `genero.estacion`. La versión 16 crea `logo_negocio` (una sola fila: el logo del negocio en PNG de 600 px como máximo, con fondo blanco, que usan todos los comprobantes y PDF). La versión 11 pasa las cantidades y el stock a DECIMAL(12,3) (`productos.stock` y `stock_minimo`, `cantidad` de `detalle_venta`, `detalle_devolucion`, `detalle_compra`, `detalle_cotizacion`, `detalle_apartado` y `movimientos_inventario`, `detalle_venta.devuelto` y `movimientos_inventario.stock_resultante`) y agrega `productos.fraccionable` y `productos.unidad`; con una base grande, el cambio de tipo de columnas puede tardar unos minutos la primera vez. La versión 9 solo agrega índices para bases grandes (`ix_ventas_fecha_estado`, `ix_ventas_cajero`, `ix_pagos_venta_monto`, `ix_productos_descripcion`, `ix_clientes_nombre` e `ix_movcaja_fecha`) y quita `ix_ventas_fecha` e `ix_pagos_venta`, que quedan cubiertos por los nuevos.

Los índices nuevos se agregan consultando `information_schema.STATISTICS`. Las migraciones solo agregan; nunca borran ni renombran columnas.

La migración corre bajo un candado de MySQL (`GET_LOCK`): si varias cajas abren a la vez el programa nuevo, migran de a una. Al terminar se anota `esquema.version` en `ajustes` (hoy, 16). Un programa con una versión menor que la de la base no migra ni vende, y pide instalar la versión nueva. También se crean `venta.impuesto` y `venta.descuento` con los valores del `config.ini` de la primera caja que migra.

## Copias de seguridad

`Respaldo.Crear` lee todas las tablas en una sola transacción (`START TRANSACTION WITH CONSISTENT SNAPSHOT`) y las guarda en un archivo `.respaldo`: el XML de `DataSet.WriteXml` con su esquema, comprimido con gzip. Va tabla por tabla y de a 2,000 filas (escribe el esquema y después cada tanda con `DataSet.GetXml`), así que no carga la base en memoria: con un millón de ventas tarda unos 90 segundos y usa unos 100 MB. El archivo tiene el mismo formato que antes, así que las copias viejas y las nuevas se restauran con cualquier versión. Después de cada copia, `Respaldo.Comprobar` lee el archivo entero para confirmar que no quedó cortado. `Respaldo.Leer` lee solo el encabezado (fecha, versión, tienda y tablas), y es instantáneo aunque la copia sea enorme. `Respaldo.Restaurar` borra y vuelve a cargar todas las tablas en una transacción con `FOREIGN_KEY_CHECKS = 0`, leyendo el archivo de a 2,000 filas e insertando 200 por sentencia, sin límite de tiempo por comando (con un millón de ventas tarda unos 22 minutos); solo carga las columnas que existen hoy en la base, así que una copia de una versión anterior se puede restaurar en una nueva. La numeración fiscal (`fiscal_autorizaciones.siguiente`) se conserva en el valor más alto entre la copia y la base actual, para no repetir números de factura ya entregados, y las facturas (`fiscal_documentos`) que la copia no tenía se vuelven a insertar; después, el `AUTO_INCREMENT` de `ventas` queda por encima de la última venta facturada. Cada copia guarda en el `DataSet` la versión de la base (`esquema`) y el `tienda.id` (`tienda`): una copia de una versión más nueva se rechaza y una de otra tienda se restaura solo si se confirma (`Restaurar(archivo, otraTienda:=True)`). Antes de restaurar se guarda una copia `antes-de-restaurar` y se pone el ajuste `mantenimiento`, que `ExigirVersionEn` revisa en cada venta; se quita al terminar, salga bien o mal. Si `respaldo.carpeta2` tiene una carpeta, cada copia se repite ahí. Vea [Instalación](instalacion.md#copias-de-seguridad).

## Consultas útiles

Ventas del día por forma de pago, sin anuladas:

```sql
SELECT metodo_pago, COUNT(*) AS ventas, SUM(total) AS total
FROM ventas
WHERE DATE(fecha) = CURDATE() AND estado <> 'Anulada'
GROUP BY metodo_pago;
```

Historial de un producto:

```sql
SELECT fecha, tipo, cantidad, stock_resultante, referencia, usuario
FROM movimientos_inventario
WHERE producto_codigo = 'AC001'
ORDER BY fecha DESC;
```

Comprobar que el stock coincide con el kardex (debe devolver cero filas):

```sql
SELECT p.codigo, p.stock, m.stock_resultante
FROM productos p
JOIN movimientos_inventario m ON m.id = (
  SELECT id FROM movimientos_inventario
  WHERE producto_codigo = p.codigo
  ORDER BY fecha DESC, id DESC LIMIT 1)
WHERE p.stock <> m.stock_resultante;
```
