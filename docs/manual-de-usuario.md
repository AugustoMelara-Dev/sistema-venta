# Manual de usuario

Guía para quien usa el sistema todos los días: cajeros y administradores.
Para instalarlo, vea la [guía de instalación](instalacion.md).

## Contenido

1. [Entrar al sistema](#entrar-al-sistema)
2. [La pantalla principal](#la-pantalla-principal)
3. [El día de trabajo, paso a paso](#el-día-de-trabajo-paso-a-paso)
4. [Inicio](#inicio)
5. [Ventas](#ventas)
6. [Mesas (restaurante)](#mesas-restaurante)
7. [Caja](#caja)
8. [Productos](#productos)
9. [Inventario](#inventario)
10. [Compras](#compras)
11. [Clientes](#clientes)
12. [Categorías](#categorías)
13. [Lector con celular](#lector-con-celular)
14. [Historial de ventas](#historial-de-ventas)
15. [Usuarios](#usuarios)
16. [Copias de seguridad](#copias-de-seguridad)
17. [Facturación](#facturación)
18. [Configuración](#configuración)
19. [Qué puede hacer cada rol](#qué-puede-hacer-cada-rol)
20. [Preguntas frecuentes](#preguntas-frecuentes)

---

## Entrar al sistema

**La primera vez** que se abre el sistema, con la base de datos vacía, aparece **Primer uso**: escriba el nombre y la contraseña del administrador (mínimo 8 caracteres, distinta del nombre, escrita dos veces). Marque **Cargar productos y clientes de ejemplo** solo si quiere probar el sistema con datos de demostración. No hay usuarios ni contraseñas de fábrica.

**Si olvidó la contraseña del administrador**, pulse **¿Olvidó su contraseña?** en la pantalla de entrada. Escriba el usuario administrador, la contraseña nueva dos veces y, para confirmar que es el dueño, el usuario y la contraseña del servidor de datos (con XAMPP suele ser `root` sin contraseña, en la computadora donde está instalado). El usuario queda activo y desbloqueado, y el cambio se anota en la bitácora. Las contraseñas de los empleados las cambia el administrador en **Usuarios**.

1. Abra **Sistema de Venta**.
2. Escriba su usuario y su contraseña y presione **Ingresar** (o Enter).
3. La primera vez, o cuando un administrador le cambió la contraseña, el sistema pide elegir una nueva: mínimo 8 caracteres, escrita dos veces.

| Situación | Qué hacer |
| --- | --- |
| "Usuario o contraseña incorrectos" | Revise mayúsculas y que el teclado esté en el idioma correcto. |
| "Usuario bloqueado" | Tras 5 intentos fallidos la cuenta se bloquea 5 minutos. Espere o pida a un administrador que la active en **Usuarios**. |
| Aparece el botón **Configurar conexión** | El sistema no encuentra el servidor de datos. Vea [Solución de problemas](instalacion.md#solución-de-problemas). |

## La pantalla principal

- **Menú lateral (izquierda):** cada pantalla del sistema. Cada rol ve solo lo que puede usar (vea [Qué puede hacer cada rol](#qué-puede-hacer-cada-rol)).
- **Abajo a la izquierda:** el usuario que inició sesión, su rol y **Cerrar sesión**.
- **Barra inferior:** qué caja es esta computadora y si está abierta, si hay impresora de tickets, si el lector con celular está encendido y si quedaron **comprobantes sin imprimir** (haga clic en el aviso para imprimirlos).

Todo se puede usar con el teclado: Tab avanza entre campos y botones, Enter confirma y Esc cierra los diálogos. **Ctrl+1** a **Ctrl+9** abren las pantallas del menú en orden. **F1** (o un clic en el nombre del negocio, arriba del menú) abre **Acerca del sistema**, con la versión y el botón **Guardar diagnóstico…**: guarda un archivo `.zip` (sin contraseñas ni ventas) para mandarlo a quien le da soporte. El administrador ve además **Buscar actualizaciones…**, que baja e instala la versión nueva (vea [Actualizar a una versión nueva](instalacion.md#actualizar-a-una-versión-nueva)). El botón **«** arriba del menú lo pliega a solo íconos (para ganar espacio en pantallas chicas); **»** lo vuelve a abrir.

## El día de trabajo, paso a paso

1. **Caja → Abrir caja** con el efectivo que hay en el cajón. Si lo olvida, el sistema lo pide al primer cobro.
2. Venda en **Ventas**. Elija la forma de pago y cobre con **F12**.
3. Si entra o sale efectivo que no es una venta (cambio en monedas, pago a un proveedor), regístrelo en **Caja**.
4. Al cerrar: **Caja → Cerrar caja y contar dinero**. Escriba lo que contó; el sistema calcula el sobrante o faltante e imprime el corte.

## Inicio

Resumen del día, de solo lectura:

- **Vendido hoy**, con la comparación contra ayer a esta misma hora.
- **Tickets de hoy** y artículos vendidos.
- **Ticket promedio** y descuentos del día.
- **Caja:** efectivo esperado y desde cuándo está abierta.
- **Ventas de los últimos 7 días** (gráfico).

Arriba, en rojo, aparecen los avisos: CAI por vencer o por agotarse y, si el reloj de esta computadora difiere 2 minutos o más del servidor, que corrija la fecha y hora de Windows (las ventas llevan la hora del servidor). Quien maneja inventario ve también los lotes vencidos o por vencer (ver **Inventario → Por vencer…**).
- **Productos por agotarse:** los que están en cero o bajo su mínimo.
- **Más vendidos del mes** y **Últimas ventas**.

**Actualizar** vuelve a leer los datos.

## Ventas

### Agregar productos

Hay cuatro formas, y todas llevan el producto al carrito:

| Forma | Cómo |
| --- | --- |
| Lector de código de barras USB | Escanee. El producto entra solo. |
| Código o nombre | Escríbalo en **Código, código de barras o nombre** y presione Enter. |
| Búsqueda | **F2** abre la lista de productos; escriba para filtrar y elija con Enter. |
| Celular | Con el [lector con celular](#lector-con-celular) encendido, lo que lea el celular llega aquí. |

**Cantidad** indica cuántas unidades se agregan con la próxima lectura. Si el producto ya está en el carrito, se suma a la línea existente. El sistema no deja vender más de lo que hay en stock.

**Productos por peso o medida** (queso, carne, tela, cable): si el producto está marcado así en **Productos → Más opciones…**, la cantidad acepta decimales con punto o coma: `1.5` o `1,5` es kilo y medio, `1.250` es kilo y cuarto (una cantidad nunca lleva separador de miles). También sirve `1.5*código`. Se aceptan hasta 3 decimales; el importe se redondea al centavo. Un producto que no está marcado así solo se vende por unidades enteras.

Para quitar un producto, selecciónelo y presione **Supr** (o **Quitar producto**). **Nueva venta** vacía el carrito.

### Cliente (opcional)

Escriba el código del cliente o use **Buscar** (**F3** lleva directo a ese campo). Si no elige ninguno, la venta queda a nombre de "Consumidor final".

Con [facturación con CAI](#facturación), el campo se llama **RTN**: si el cliente pide factura a su nombre, escriba su RTN de 14 dígitos. Junto al total se ve el número de la próxima factura (o "Sin CAI vigente": entonces no se puede cobrar hasta que un administrador registre un CAI). Con facturación, una venta de L 10,000 o más debe llevar el RTN o el documento del cliente.

**Clientes exentos de ISV.** Si el cliente está marcado como exento en **Clientes**, al elegirlo la caja pide el número de su orden de compra exenta, constancia o registro. Toda la venta va sin ISV y el número sale en el ticket.

### Cobrar

1. Marque **Descuento** (F4) si corresponde. El porcentaje se define en Configuración y es el mismo en todas las cajas. Si usted es cajero, un supervisor escribe su usuario y su PIN para autorizarlo.
2. Elija la forma de pago: **Efectivo** (F5), **Tarjeta** (F6) o **Transferencia** (F7).
3. En efectivo, escriba lo **Recibido** o use los botones de abajo: **Exacto** y los billetes redondos siguientes (para 137.50: 140, 150 y 200). El sistema calcula el **Cambio**.
4. Presione **Cobrar** (F12). Si está marcado **Imprimir ticket al cobrar**, sale el ticket. Si la impresora falla (apagada, sin papel), la venta ya está guardada y el cajón se abre igual: el ticket queda en la lista de **comprobantes sin imprimir** de la barra inferior.

Después de cobrar, el **cambio** queda a la vista hasta que empieza la venta siguiente.

Si aparece "No se pudo confirmar la venta" (por ejemplo, se cortó la red), **no cambie el carrito** y presione **Cobrar** otra vez cuando vuelva la conexión: si la venta ya se había guardado, el sistema lo avisa y no la cobra dos veces. Mientras no se sepa, el carrito queda bloqueado.

Si un administrador cambió un precio mientras el carrito estaba abierto, el sistema pone el precio nuevo y pide revisar el total antes de cobrar.

**Pago mixto (F8):** si el cliente paga con varias formas (por ejemplo, parte con tarjeta y el resto en efectivo), presione **Mixto**. Escriba cuánto paga con tarjeta y con transferencia (con el voucher o el número, si quiere) y cuánto efectivo entrega; el sistema muestra lo que falta o el cambio. Con tarjeta o transferencia no se puede pagar más que el total.

**Venta en espera (F9):** si el cliente fue a buscar algo más, presione **En espera** para guardar el carrito (puede escribir una seña, como "señora de azul") y atender al siguiente. Para retomarla, con el carrito vacío presione **En espera** de nuevo y elíjala; se puede retomar desde cualquier caja.

**Cotizar / apartar (F10):** abre un menú:

- **Rebajar el precio del producto elegido:** para vender un producto más barato (por ejemplo, con un defecto). También con doble clic en su precio. Escriba el nuevo precio por unidad; si usted no puede dar descuentos, lo autoriza un supervisor o administrador con su clave. El precio rebajado se ve en rojo, el ticket dice cuál era el de lista y la rebaja queda en la bitácora. Una cotización, un apartado o una venta en espera se guardan con el precio de lista.
- **Guardar el carrito como cotización:** imprime una cotización con los precios de hoy, válida por 15 días, y vacía el carrito. No toca el stock ni la caja.
- **Cargar una cotización:** con el carrito vacío, elija la cotización y sus productos pasan al carrito con los precios de hoy. Si el total cambió o la cotización venció, el sistema lo dice.
- **Apartar el carrito con un anticipo:** con el cliente elegido, escriba cuánto deja (con la forma de pago elegida en la caja). La mercadería queda guardada 30 días con el precio de hoy y sale del stock disponible. Se imprime el comprobante del apartado.
- **Apartados:** la lista de apartados pendientes con lo pagado y lo que falta. Ahí se registran los **abonos** (en efectivo entran a la caja), se imprime el comprobante, se **entrega y factura** el apartado cuando está pagado (la venta queda con la forma de pago "Apartado") o se **cancela** (la mercadería vuelve al stock y usted elige si devuelve el dinero en efectivo o la tienda lo conserva).

**Varias unidades de una vez:** escriba `3*` antes del código (o escriba `3*` y escanee) para agregar 3.

Si escanea un producto con el cursor en **Recibido**, el sistema se da cuenta y agrega el producto en lugar de cobrar.

El orden de cálculo es: subtotal → descuento → impuesto sobre lo que queda → total. Cada producto paga su propio tipo de impuesto (general, especial o exento); el descuento se reparte entre ellos. Los montos se redondean como en una calculadora (0,225 → 0,23).

**Reimprimir último** vuelve a imprimir su último ticket, marcado como COPIA. **Vista previa** muestra en pantalla cómo queda el ticket del carrito, marcado "VISTA PREVIA — NO ES UN COMPROBANTE".

Si sale de Ventas, cierra sesión o cierra el programa con productos sin cobrar, el sistema pregunta antes de descartarlos.

### Atajos de teclado

| Tecla | Acción |
| --- | --- |
| F2 | Buscar producto |
| F3 | Ir al cliente |
| F4 | Activar o quitar el descuento |
| F5 / F6 / F7 | Efectivo / Tarjeta / Transferencia |
| F8 | Pago mixto (varias formas de pago) |
| F11 | Al crédito (con el cliente elegido) |
| F9 | Dejar la venta en espera o retomar una |
| F10 | Cotizar o apartar (menú) |
| F12 | Cobrar |
| Supr | Quitar el producto seleccionado |

## Mesas (restaurante)

Aparece en el menú si un administrador marca **Configuración → Restaurante: mesas y comandas** (y se vuelve a iniciar sesión). La pueden usar quienes venden.

- **Las mesas:** cada cuadro es una mesa. Blanca = libre; azul = con cuenta abierta (dice cuánto va, hace cuántos minutos se abrió y quién la abrió); naranja = tiene algo **sin mandar a preparar**. Quien maneja el inventario crea las mesas con **Nueva mesa…** (nombre y, si quiere, el área o salón: las mesas se agrupan por área), les cambia el nombre o las quita. La pantalla se actualiza sola cada 20 segundos, así ve lo que toman los otros meseros.
- **Tomar el pedido:** elija la mesa. Al agregar el primer producto se abre la cuenta (pregunta cuántas personas hay). Agregue con el código o el nombre (también `2*código`) o con los **botones rápidos** de abajo, filtrados por categoría. **+1** y **−1** cambian la cantidad del renglón elegido; **Nota…** agrega uno con una indicación para la cocina ("sin cebolla", "término medio").
- **Mandar a preparar:** imprime lo nuevo en la cocina y lo del bar en el bar, cada uno con la mesa, el mesero y la hora (y las notas). Lo que ya se mandó no se repite; si se baja la cantidad de algo que ya se mandó, el siguiente papel dice **YA NO: 1 x …** para avisar. Bajar lo que ya está en la cocina necesita el permiso de anular o la autorización de un supervisor, y queda en la bitácora. Si una impresora falla, lo de esa estación queda pendiente y se vuelve a mandar.
- **Cocina y bar…** (quien maneja el inventario): con doble clic en cada categoría se elige dónde se prepara (**Cocina**, **Bar** o en ninguna parte, por ejemplo las bebidas en lata). Abajo se elige la impresora de la cocina y la del bar **de esta computadora** (si no se elige, sale en la de tickets; sin impresora, se muestra en pantalla).
- **Cuenta:** imprime la pre-cuenta para la mesa (lo pedido, ISV y total; no es factura).
- **Otra mesa…** pasa la cuenta a una mesa libre. **Cancelar…** cierra la cuenta sin cobrar, con el motivo (si algo ya se mandó a preparar, con el permiso de anular o la autorización de un supervisor); queda en la bitácora.
- **Cobrar:** manda lo que falte a preparar y pasa la cuenta a **Ventas**, donde se cobra como cualquier venta (cliente, descuento, factura, formas de pago). Al guardar la venta la mesa queda libre; si otra caja ya la cobró, la venta no se guarda. Si sale de Ventas sin cobrar, la cuenta sigue abierta en la mesa. El ticket dice la mesa.

## Caja

Controla el efectivo de cada turno. **Cada computadora es una caja** (Caja 1, Caja 2…, se asigna sola) con su propio turno: varias cajas pueden estar abiertas a la vez y cada corte es solo de su caja.

- **Abrir caja:** se indica el fondo inicial (el efectivo con que empieza el cajón). Si el turno anterior dejó un fondo, el sistema lo propone.
- **Registrar entrada de efectivo:** dinero que entra y no es una venta, como cambio en monedas.
- **Registrar salida de efectivo:** dinero que sale, como un pago a un proveedor. Siempre lleva el motivo. Si usted es cajero, un supervisor la autoriza con su usuario y su PIN.
- **Corte parcial (sin cerrar):** imprime cómo va el turno sin cerrarlo.
- **Cerrar caja y contar dinero:** escriba cuántos billetes y monedas hay de cada valor; el sistema suma el total. Indique cuánto **deja de fondo** para el turno siguiente (el resto es el **retiro**) y cierre. El cajero **no ve el efectivo esperado** (arqueo ciego): la diferencia sale en el corte. El supervisor y el administrador sí lo ven; si cambia mientras cuentan (se vendió en esa caja), el sistema pide volver a cerrar.

**Efectivo esperado = fondo inicial + ventas en efectivo + entradas − salidas − devoluciones en efectivo.** Las ventas con tarjeta o transferencia se muestran aparte y no cuentan para el efectivo. Las ventas anuladas no cuentan. El corte impreso muestra la caja, el conteo, las devoluciones, el fondo que queda y el retiro.

Abajo aparecen los **turnos anteriores**; elija uno y use **Reimprimir corte**.

## Productos

Formulario a la izquierda, lista a la derecha.

- **Buscar en la lista:** escriba en la caja que está sobre la tabla (nombre, código, código de barras o categoría). Esc la limpia. Si hay más de 2,000 productos, la lista muestra los primeros y la búsqueda busca entre todos.
- **Ver o editar:** haga clic en un producto de la lista. Sus datos pasan al formulario.
- **Nuevo:** deja el formulario en blanco para crear un producto.
- **Guardar:** crea el producto o guarda los cambios del que está abierto.
- **Eliminar:** pide confirmación. Si el producto ya tiene ventas o movimientos, se **da de baja**: deja de venderse y de aparecer en las listas, pero su historial se conserva y una devolución le regresa el stock. Si nunca se usó, se borra.
- **Imprimir etiqueta con código de barras:** imprime una etiqueta para pegar en el producto.
- **Más opciones…** (con un producto elegido): si **lleva stock** (desmárquelo para servicios: mano de obra, envíos, recargas), el **costo**, el **precio por mayor** y desde cuántas unidades se cobra, si **se vende por peso o medida** (acepta decimales: 1.5 kg) con su **unidad** (kg, lb, m, l…, opcional: sale junto a la cantidad), y **otros códigos de barras** del mismo producto (uno por renglón). La caja aplica sola el precio por mayor cuando la cantidad llega a la indicada, y encuentra el producto con cualquiera de sus códigos.
  - **Lleva lotes con vencimiento** (medicinas, alimentos): cada compra o entrada pide el número de lote y la fecha de vencimiento (los dos opcionales). Lo que se vende sale primero del lote que vence antes; lo que ya había al marcarlo queda "sin lote".
  - **Lleva número de serie o IMEI** (celulares, electrodomésticos, herramientas) y sus **meses de garantía**: cada compra o entrada pide el número de cada unidad (se pueden escanear uno por renglón) y al cobrar se elige o escanea el número de cada unidad vendida; el ticket lo imprime. Solo se puede marcar con el stock en cero (ajústelo primero y vuelva a registrar la entrada con los números) y en productos por unidades enteras. No se apartan. Los ajustes por conteo no cambian los números registrados.
  - **Combo o receta** (por ejemplo "Combo escolar", o una hamburguesa que lleva 0.150 kg de carne y un pan): en **Productos que lleva**, un renglón por producto con su código y cuántos lleva (`AC001 2`, `CARNE 0.150`; con decimales solo si el ingrediente se vende por peso o medida). El combo no lleva stock propio: al venderlo se descuentan sus productos, y una devolución o una anulación los regresa. Si falta alguno, el combo no se vende. Los combos no se apartan.
- **Importar…** → **Crear variantes del producto elegido…**: para tallas, colores o sabores, elija el producto base (por ejemplo "Camisa polo") y escriba las variantes separadas por comas (`S, M, L`). Se crea un producto por variante (código `base-1`, `base-2`…, descripción "Camisa polo S"…) con el mismo precio, costo, categoría e impuesto, sin stock: registre lo que tiene de cada uno con una compra o una entrada, y póngales su código de barras si lo tienen.
- **Importar…** → **Guardar plantilla de Excel…** guarda un libro con las columnas (`codigo`, `codigo_barras`, `descripcion`, `nombre`, `categoria`, `precio`, `costo`, `stock`, `stock_minimo`, `impuesto`). Llénelo, una fila por producto, y use **Importar productos desde Excel o CSV…**. Solo `codigo`, `descripcion` y `precio` son obligatorias. Los productos nuevos se crean con su stock; los que ya existen (mismo código) se actualizan sin tocar su stock. Al terminar, el sistema dice cuántos creó y actualizó, y qué renglones no importó y por qué.

| Campo | Para qué sirve |
| --- | --- |
| Código | Identificador interno (por ejemplo AC001). No se puede cambiar después de crear el producto. |
| Código de barras | Lo que lee el escáner. Puede escanearlo directamente en el campo. Debe ser único. |
| Descripción | Nombre completo, el que sale en el ticket. |
| Nombre o modelo | Nombre corto. |
| Categoría | Ver [Categorías](#categorías). |
| Precio, Stock, Stock mínimo | Cuando el stock llega al mínimo, el producto aparece como "Bajo mínimo" en Inicio e Inventario. |
| Impuesto | **ISV 15 %** (general, la mayoría), **ISV 18 %** (especial: bebidas alcohólicas, tabaco…) o **Exento**. En el ticket, los exentos llevan una `E` y los especiales un `*`. |

Los servicios aparecen en la lista con el estado **Servicio** y no salen en Inventario ni en los avisos de stock bajo.

El stock se escribe solo al crear el producto (queda como "Entrada"). Después no se edita aquí: use **Inventario → Registrar entrada** o **Ajustar por conteo**, que dejan el movimiento con su motivo.

## Inventario

- **Buscar** y filtrar: **Todos**, **Con stock**, **Bajo mínimo**, **Agotados**. Con más de 2,000 productos se muestran los primeros: busque para ver los demás. Los totales de arriba cuentan todos.
- Arriba se ven el total de productos, las unidades, el valor del inventario a precio de venta y cuántos están agotados o bajo mínimo.
- Al elegir un producto, a la derecha aparecen sus **Movimientos**: cada venta, entrada, ajuste o anulación, con el saldo resultante y quién lo hizo.
- **Entrada de mercadería:** suma unidades que llegaron (con decimales en los productos por peso o medida: 12.5 kg). En los productos con lotes pide el lote y el vencimiento.
- **Por vencer…:** los lotes vencidos o que vencen en los próximos 30 días, el que vence antes primero. Si no hay ninguno, muestra los lotes del producto elegido.
- **Series / IMEI…:** busca un número de serie o IMEI (o parte de él): de qué producto es, si está en la tienda, vendido o de baja, en qué ticket y a qué cliente se vendió y si sigue **en garantía**. Al anular la venta el número vuelve a estar disponible; en una devolución se elige cuáles unidades vuelven (las dañadas quedan de baja).
- **Ajustar por conteo:** corrige el stock según un conteo físico (roles con permiso de inventario). Si mientras contaba se vendió o entró mercadería de ese producto, el sistema avisa y hay que volver a contar.

Las filas en rojo están agotadas y las amarillas, bajo el mínimo. El estado también aparece escrito en la columna **Estado**.

## Compras

Para quien tiene el permiso **Compras y proveedores** (Inventario, Contador y Administrador). Registra la mercadería que llega de un proveedor.

1. Elija el **Proveedor** (o **Nuevo proveedor…**, con su nombre y su RTN) y escriba el número de su **Factura**.
2. Escanee o escriba el **Producto** (o **Buscar…**), la **Cantidad** y el **Costo c/u** que dice la factura, sin ISV, y pulse **Agregar** (o Enter). En la lista se pueden corregir la cantidad y el costo.
3. Pulse **Guardar compra**. El stock sube (queda en el kardex como "Compra") y el **costo** de cada producto pasa a ser el **promedio**: lo que valían las unidades que había más las que entran, entre todas.

Abajo están las compras de los últimos 30 días. **Anular compra** pide el motivo y saca del stock lo que había entrado; si esas unidades ya se vendieron, no se puede anular (haga un ajuste por conteo en Inventario). El costo no vuelve atrás: corríjalo en **Productos → Más opciones…** si hace falta.

Los servicios (productos que no llevan stock) y los combos no se compran aquí. Un producto con lotes pide, al agregarlo, el número de lote y la fecha de vencimiento (día/mes/año); la lista los muestra.

**Pedidos que llegan por partes:** agregue los productos con la cantidad pedida y el costo esperado y pulse **Guardar como pedido** (con una nota opcional). El pedido no cambia el stock ni lo que se le debe al proveedor. Cuando llega mercadería, **Pedidos pendientes…** → elija el pedido → **Sí** carga lo que falta de cada producto: corrija la cantidad que llegó (0 si no llegó), el costo y la factura, y pulse **Guardar compra**. Cada entrega queda como una compra normal (stock, costo promedio, al contado o al crédito) y el pedido pasa a **Parcial** hasta que llega todo (**Recibido**). No se recibe más de lo que falta ni un producto que no estaba en el pedido: lo de más se registra como una compra aparte. **Soltar el pedido** deja la pantalla como estaba. Si el resto ya no va a llegar, elija el pedido y **No** para **cerrarlo** con el motivo (queda en la bitácora). Anular la compra de una entrega devuelve esas unidades a lo que falta del pedido.

**Al crédito:** si el proveedor le da plazo, marque **Al crédito** antes de guardar: la compra queda en lo que se le debe. **Cuentas por pagar…** muestra cuánto se le debe a cada proveedor, su estado de cuenta (compras al crédito y pagos, con el saldo después de cada uno) y registra los pagos. Un pago en efectivo sale del cajón de la caja abierta (cuenta como salida en el corte); por transferencia, solo baja la deuda. Una compra anulada deja de deberse.

## Clientes

Funciona igual que Productos: busque en la lista, haga clic para editar, **Nuevo** para crear y **Guardar** para guardar. El código se asigna solo (CL001, CL002…). Solo un administrador puede **Eliminar** clientes.

Marque **Exento de ISV** solo para clientes con orden de compra exenta, constancia o registro (por ejemplo, instituciones exoneradas). A ellos se les vende sin ISV.

### Listas de precio

Para quien maneja el inventario. **Lista de precios…** crea listas como "Mayorista" o "Distribuidor": cada una tiene un **% de rebaja** sobre el precio normal de todos los productos y, si hace falta, un **precio fijo** para algunos productos (**Precio fijo de un producto…**). Con un cliente elegido, **Darle esta lista al cliente** hace que en Ventas, al buscar a ese cliente, el carrito pase solo a los precios de su lista (la barra de avisos lo dice); **Cliente sin lista** lo devuelve al precio normal. El precio por mayor se sigue aplicando si es menor que el de la lista. Las cotizaciones y apartados del cliente también llevan su lista. La columna **Lista** de Clientes dice cuál tiene cada uno. Borrar una lista devuelve sus clientes al precio normal.

### Crédito

Con un cliente elegido, **Crédito y abonos…** muestra cuánto debe, su límite y lo que le queda disponible, y su **estado de cuenta** (cada venta al crédito, abono, anulación y devolución, con el saldo después de cada uno).

- **Límite de crédito** (quien tenga el permiso "Crédito a clientes"): cuánto puede deber como máximo. 0 = no compra al crédito.
- **Registrar abono:** escriba el monto, la forma de pago y, si quiere, una referencia. En efectivo, el dinero entra a la caja abierta de esta computadora y cuenta en su corte. No se puede abonar más de lo que debe.

Para vender al crédito, en **Ventas** elija el cliente y la forma de pago **Crédito** (F11). Si la venta pasa del límite, la caja lo dice y no se cobra. Anular una venta al crédito o devolver productos baja lo que debe el cliente.

## Categorías

Para crear una, presione **Nuevo**, escriba el nombre y presione **Guardar**. Para renombrar, elija la categoría en la lista, cambie el nombre y presione **Guardar**: todos sus productos pasan al nuevo nombre. Solo un administrador puede crear, renombrar o **Eliminar** categorías. **Productos** muestra cuántos productos tiene cada categoría.

## Lector con celular

Permite usar la cámara de un celular como lector de códigos de barras.

1. Conecte el celular al mismo WiFi que la computadora.
2. Presione **Encender lector**. Si Windows pide permiso para la red, elija **Permitir**.
3. Lea el código QR de la pantalla con la cámara del celular y abra el enlace.
4. La primera vez, el celular avisa que la conexión no es privada: elija **Avanzado** y luego **Continuar**. Es seguro: el celular se comunica solo con esta computadora.
5. Toque **Iniciar cámara** y apunte al código de barras.

Lo que lea el celular llega a la pantalla abierta: en Ventas agrega el producto y en Productos llena el código de barras. Si la computadora tiene más de una red, elija la correcta en **Red**. **Copiar enlace** copia la dirección para abrirla a mano.

Un lector USB no necesita nada de esto: se conecta y funciona.

## Historial de ventas

Administradores, supervisores y contadores.

1. Elija **Desde** y **Hasta** (o **Hoy** / **Este mes**) y presione **Buscar**.
2. Arriba a la derecha aparecen la cantidad de ventas y los totales por forma de pago. Si el período tiene más de 5,000 ventas, la lista muestra las 5,000 más recientes (los totales y **Exportar** incluyen todas).
3. Al elegir una venta, abajo se ven sus productos.

| Botón | Qué hace |
| --- | --- |
| Reimprimir ticket | Imprime de nuevo el ticket de la venta elegida. |
| Ver ticket en pantalla | Muestra el ticket sin imprimir. |
| Exportar | **Ventas de la lista (CSV)** guarda las ventas del período en un archivo que abre Excel. **Ventas de la lista (PDF)** las guarda listas para imprimir o mandar (hasta las 5,000 que se ven), con el total de las completadas. Los reportes de abajo también se pueden guardar **en PDF**: una sección por reporte, en hoja acostada si la tabla es ancha, con el número de página; al terminar ofrece abrirlo. **Utilidad, inventario a costo, cajeros y compras (Excel)** guarda un libro con la utilidad y el margen de cada producto en esas fechas (sin impuesto, después del descuento y sin lo devuelto, con el costo que tenía al venderse), el inventario valorado a costo y a precio, los productos que no se venden hace 90 días, las ventas por cajero, el libro de compras, las cuentas por cobrar con la antigüedad de cada saldo, las cuentas por pagar a proveedores, las salidas de caja y la bitácora de auditoría del período. |
| Devolver productos | Devuelve **parte** de una venta (o toda): en la lista escriba cuántas unidades devuelve de cada producto y desmarque **Al inventario** si vuelven dañadas. Pide el motivo. Se devuelve con la misma forma de pago: en efectivo, sale de la caja abierta y se descuenta en su corte. Imprime un comprobante (con facturación, una **nota de crédito**). Sin permiso de devolver, lo autoriza un supervisor. No se puede devolver más de lo vendido. |
| Anular venta seleccionada | Pide confirmación y un motivo (obligatorio: sin motivo no se anula). Los productos vuelven al inventario, la venta deja de contar en los totales y en la caja, y queda registrado quién la anuló y cuándo. Si se pagó en efectivo, entregue el dinero al cliente. Con facturación, una factura solo se anula el mismo día; después, haga una devolución. Una venta que ya tiene devoluciones no se anula. |

**Anular una venta de un turno que ya se cerró.** El corte de ese turno no cambia (lo que se contó ese día sigue igual). Si la venta se pagó en efectivo, la caja debe estar abierta: la devolución queda como una **salida** del turno abierto, con el número de ticket, para que el efectivo esperado cuadre. Las ventas con tarjeta o transferencia se pueden anular con la caja cerrada.

## Usuarios

Solo administradores.

- **Crear:** escriba el nombre de usuario, una contraseña y el rol, y presione **Guardar**. La persona deberá cambiar la contraseña al entrar.
- **Cambiar una contraseña:** elija el usuario en la lista, escriba la nueva y presione **Guardar**.
- **Cambiar el nombre o el rol:** elija el usuario, cámbielos y presione **Guardar** con la contraseña vacía: la contraseña no cambia.
- **Desactivar usuario:** impide que entre sin borrar su historial. Activarlo de nuevo también quita un bloqueo por intentos fallidos. Siempre debe quedar al menos un administrador activo: el último no se puede desactivar ni pasar a otro rol.
- **PIN de autorización:** elija el usuario y escriba un PIN de 4 a 8 números. Con su usuario y ese PIN, un supervisor autoriza descuentos, salidas, anulaciones y devoluciones en la caja de un cajero (sin cerrar la sesión del cajero). Déjelo vacío para quitarlo.
- **Permisos por rol:** marque qué puede hacer cada rol. El administrador siempre puede todo.
- **Bitácora:** revisa que nadie haya cambiado ni borrado anotaciones de la bitácora (lo delicado que pasó en las cajas) directamente en la base de datos.

| Rol | Uso |
| --- | --- |
| Cajero | Vender y manejar su caja. |
| Supervisor | Lo del cajero, más descuentos, salidas, anulaciones y devoluciones, y autorizar a los cajeros con su PIN. Ve el efectivo esperado y el historial. |
| Inventario | Productos, categorías, entradas de mercadería y ajustes de stock. También vende. |
| Contador | Historial, facturación y libro de ventas. No vende. |
| Administrador | Todo, incluida la administración. |

## Copias de seguridad

Solo administradores. Menú **Copias de seguridad**.

El sistema guarda una copia de todos los datos **al empezar el día** y otra **al cerrar la caja**, y conserva las últimas 30. Arriba se ve cuándo se hizo la última: en verde si es reciente, en rojo si pasó más de un día.

| Botón | Qué hace |
| --- | --- |
| Hacer copia ahora | Guarda una copia en este momento. |
| Cambiar carpeta | Elige dónde se guardan. Mejor otro disco, una memoria USB o una carpeta que se sincronice con la nube (OneDrive, Google Drive). |
| Abrir carpeta | Abre la carpeta de las copias en el Explorador. |
| Segunda copia… | Elige una segunda carpeta (otro disco, memoria USB o nube) donde se repite cada copia. Para dejar de usarla, pulse **Segunda copia…** y responda **No**. |
| Probar la última copia | Lee entera la copia más nueva como si fuera a restaurarla (cada fila con su tipo de dato, que estén las tablas principales y los usuarios), **sin tocar los datos**. Con muchos datos tarda unos minutos; se puede seguir usando la pantalla. |
| Restaurar… | Reemplaza **todos** los datos por los de la copia elegida en la lista (o busca un archivo `.respaldo`, por ejemplo en una memoria USB). Antes guarda una copia del estado actual. Al terminar se cierra la sesión. |

Antes de restaurar, el sistema dice **qué se va a perder** (las ventas, facturas y movimientos hechos después de la copia) y pide confirmarlo. Mientras restaura, ninguna caja puede vender. Las facturas con CAI emitidas después de la copia se conservan en el libro de ventas, y sus números no se repiten.

- Si la copia es **de otro negocio** (otra base de datos), el sistema lo avisa y pide confirmarlo aparte.
- Una copia hecha con una **versión más nueva** del programa no se puede restaurar: primero actualice el programa.
- Si la segunda carpeta no está disponible (por ejemplo, la memoria USB no está puesta), la copia principal se hace igual y la pantalla lo avisa.

**Prueba semanal:** una vez por semana, al abrir el programa, el sistema prueba sola la copia más nueva (como **Probar la última copia**) y anota el resultado en `ultima-prueba.txt`, en la carpeta de las copias. Debajo de la carpeta se ve la última prueba: en verde si salió bien, en rojo si falló. Si falla, se vuelve a probar con la copia del día siguiente.

**Aviso en rojo en Inicio:** el administrador ve en rojo, arriba de Inicio, si no hay ninguna copia, si la última tiene más de 2 días (las automáticas no se están haciendo), si la última prueba falló o si la segunda carpeta no está disponible. Con varios avisos, pase el mouse sobre el texto para leerlos todos.

## Facturación

Administradores y contadores. Menú **Facturación**.

Sirve para emitir **facturas con CAI del SAR** (Honduras). Marque **Facturar con CAI del SAR**, revise las tasas de ISV (15 % y 18 %) y el establecimiento y punto de emisión de esta caja, y pulse **Guardar**. Antes, ponga el RTN del negocio en Configuración.

| Botón | Qué hace |
| --- | --- |
| Agregar CAI… | Registra la resolución del SAR: tipo de documento (**Facturas** o **Notas de crédito**, cada uno con su propio CAI y rango), CAI, establecimiento, punto de emisión, número inicial y final y fecha límite. |
| Desactivar | Deja de usar el CAI elegido (por ejemplo, si se registró con un error). Las facturas ya emitidas no cambian. |
| Exportar… | Guarda el libro de ventas de las fechas elegidas en Excel (.xlsx), con tres hojas: el libro (facturas y notas de crédito), el resumen del ISV por mes para la declaración y el control de numeración de cada CAI. También se puede guardar en PDF (las tres partes, listas para imprimir) o en .csv. |

Arriba se ven los avisos: CAI por vencer, pocos números o ningún CAI vigente. También aparecen en **Inicio**.

Para hacer devoluciones con facturación, registre también un CAI de **Notas de crédito**: sin él, el sistema no deja devolver. Todos los detalles están en la [guía de facturación](facturacion.md). **Revise el formato de la factura y de la nota de crédito con su contador antes de usarlas.**

## Configuración

Solo administradores.

- **Negocio:** nombre, dirección, teléfono y RTN (salen en el ticket; para facturar con CAI, el RTN del negocio es obligatorio), mensaje del ticket, moneda, impuesto % y descuento %. El impuesto y el descuento nuevos se aplican al volver a abrir Ventas.
- **Impresora de tickets:** elija la impresora, el tipo (**Impresora de tickets** para térmicas de 58 u 80 mm, o **Impresora normal de Windows** para cualquier otra o para guardar en PDF) y el ancho del papel. Opciones: cortar el papel al terminar y abrir el cajón de dinero al cobrar. **Imprimir prueba**, **Ver en pantalla** y **Abrir cajón** sirven para probar.
- **Conexión con el servidor:** solo se cambia al instalar o si el servidor cambia de lugar. Vea la [guía de instalación](instalacion.md#conexión-con-el-servidor-de-datos).
- **Precios con o sin ISV…** (vale para todas las cajas): de fábrica, los precios se escriben sin ISV y el ISV se suma al cobrar. Si en la tienda las etiquetas ya dicen el precio final, pase a **ISV incluido**: el sistema multiplica una sola vez cada precio (y precio por mayor) de los productos con ISV por 1.15 o 1.18 (uno de 100.00 pasa a 115.00; los exentos no cambian) y desde entonces el cliente paga exactamente lo que dice la etiqueta. El ticket dice "Precios con ISV incluido" y el desglose (subtotal sin ISV, ISV y total) sale de adentro hacia afuera. Un cliente exonerado paga el precio sin ISV. Se puede volver atrás de la misma forma. No se cambia con apartados pendientes; después del cambio, vuelva a abrir Ventas en todas las cajas (una caja con el modo viejo no cobra hasta que se vuelve a abrir).
- **Restaurante: mesas y comandas** (vale para todas las cajas): muestra el botón **Mesas** en el menú de quienes venden, al volver a iniciar sesión. Vea [Mesas](#mesas-restaurante).
- **Báscula de etiquetas** (vale para todas las cajas): para las etiquetas con código de barras que imprime una báscula (carnicería, verdulería, granel). Elija si la etiqueta trae **el peso** o **el precio** y cuántas cifras del código son el producto (5 es lo más común). La caja de **Probar una etiqueta** muestra qué entiende el sistema al escanear una. El producto tiene que estar marcado **por peso o medida** y tener en el sistema el mismo código que en la báscula (con o sin los ceros de adelante). Al escanear la etiqueta en Ventas, el producto entra con el peso de la etiqueta; si la etiqueta trae el precio, la cantidad es ese precio entre el precio por kilo (con 3 decimales: si el precio por kilo es alto, el importe puede diferir de la etiqueta en unos centavos; en ese caso conviene que la báscula imprima el peso).

## Qué puede hacer cada rol

Así nacen los roles; el administrador lo cambia en **Usuarios → Permisos por rol**.

| Acción | Cajero | Supervisor | Inventario | Contador | Administrador |
| --- | :---: | :---: | :---: | :---: | :---: |
| Vender, abrir y cerrar caja, entradas de efectivo | ✓ | ✓ | ✓ | | ✓ |
| Dar descuentos y sacar efectivo sin pedir autorización | | ✓ | | | ✓ |
| Anular ventas y hacer devoluciones | | ✓ | | | ✓ |
| Ver el efectivo esperado al cerrar | | ✓ | | | ✓ |
| Autorizar con su PIN en la caja de otro | | ✓ | | | ✓ |
| Productos, categorías y ajustes de stock | | | ✓ | | ✓ |
| Compras y proveedores | | | ✓ | ✓ | ✓ |
| Dar crédito a clientes (límite) | | ✓ | | ✓ | ✓ |
| Ver el historial de ventas | | ✓ | | ✓ | ✓ |
| Facturación, CAI y libro de ventas | | | | ✓ | ✓ |
| Eliminar clientes | | | | | ✓ |
| Administrar usuarios, permisos y configuración | | | | | ✓ |
| Hacer y restaurar copias de seguridad | | | | | ✓ |

El sistema vuelve a comprobar el rol y sus permisos en la base de datos antes de cada acción. Si a alguien le quitan un permiso o le cambian el rol, lo pierde en ese momento, aunque tenga la sesión abierta.

## Preguntas frecuentes

**¿Puedo deshacer una venta?** Sí, un supervisor o un administrador puede anularla en **Historial de ventas**. No se borra: queda marcada como anulada, con su motivo. Si el cliente devuelve solo una parte, use **Devolver productos**.

**Se dañó la computadora. ¿Pierdo todo?** No, si las copias de seguridad se guardan en otro disco o en la nube. Instale el sistema en otra computadora, cree un administrador provisional en **Primer uso** y restaure la última copia en **Copias de seguridad**; después entre con los usuarios de la copia.

**Olvidé la contraseña del administrador. ¿Qué hago?** Pulse **¿Olvidó su contraseña?** al entrar (vea [Entrar al sistema](#entrar-al-sistema)). Necesita el usuario y la contraseña del servidor de datos: quien los tiene ya es dueño de los datos, así que nadie más puede usar este camino.

**¿Cobré dos veces?** No. Aunque se presione **Cobrar** de nuevo después de un error, cada venta se guarda una sola vez.

**El escáner escribe el código pero no agrega el producto.** El código de barras no está registrado en ningún producto. Búsquelo en **Productos** y escanéelo en el campo **Código de barras**.

**No sale el ticket.** Revise que la impresora esté encendida, conectada y con papel, y que esté elegida en **Configuración**. Pruebe con **Imprimir prueba**. Los tickets que no salieron quedan guardados: haga clic en "comprobantes sin imprimir" en la barra inferior para imprimirlos.

**El cambio no aparece.** Solo se calcula en pagos en efectivo, cuando lo recibido es mayor o igual al total.

**Me equivoqué en el stock.** Un administrador o el encargado de inventario puede corregirlo con **Inventario → Ajustar por conteo**. El cambio queda en los movimientos del producto.
