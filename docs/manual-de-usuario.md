# Manual de usuario

Guía para quien usa el sistema todos los días: cajeros y administradores.
Para instalarlo, vea la [guía de instalación](instalacion.md).

## Contenido

1. [Entrar al sistema](#entrar-al-sistema)
2. [La pantalla principal](#la-pantalla-principal)
3. [El día de trabajo, paso a paso](#el-día-de-trabajo-paso-a-paso)
4. [Inicio](#inicio)
5. [Ventas](#ventas)
6. [Caja](#caja)
7. [Productos](#productos)
8. [Inventario](#inventario)
9. [Clientes](#clientes)
10. [Categorías](#categorías)
11. [Lector con celular](#lector-con-celular)
12. [Historial de ventas](#historial-de-ventas)
13. [Usuarios](#usuarios)
14. [Copias de seguridad](#copias-de-seguridad)
15. [Facturación](#facturación)
16. [Configuración](#configuración)
17. [Qué puede hacer cada rol](#qué-puede-hacer-cada-rol)
18. [Preguntas frecuentes](#preguntas-frecuentes)

---

## Entrar al sistema

**La primera vez** que se abre el sistema, con la base de datos vacía, aparece **Primer uso**: escriba el nombre y la contraseña del administrador (mínimo 8 caracteres, distinta del nombre, escrita dos veces). Marque **Cargar productos y clientes de ejemplo** solo si quiere probar el sistema con datos de demostración. No hay usuarios ni contraseñas de fábrica.

1. Abra **Sistema de Venta**.
2. Escriba su usuario y su contraseña y presione **Ingresar** (o Enter).
3. La primera vez, o cuando un administrador le cambió la contraseña, el sistema pide elegir una nueva: mínimo 8 caracteres, escrita dos veces.

| Situación | Qué hacer |
| --- | --- |
| "Usuario o contraseña incorrectos" | Revise mayúsculas y que el teclado esté en el idioma correcto. |
| "Usuario bloqueado" | Tras 5 intentos fallidos la cuenta se bloquea 5 minutos. Espere o pida a un administrador que la active en **Usuarios**. |
| Aparece el botón **Configurar conexión** | El sistema no encuentra el servidor de datos. Vea [Solución de problemas](instalacion.md#solución-de-problemas). |

## La pantalla principal

- **Menú lateral (izquierda):** cada pantalla del sistema. La sección **Administración** solo la ven los administradores.
- **Abajo a la izquierda:** el usuario que inició sesión, su rol y **Cerrar sesión**.
- **Barra inferior:** si la caja está abierta, si hay impresora de tickets y si el lector con celular está encendido.

Todo se puede usar con el teclado: Tab avanza entre campos y botones, Enter confirma y Esc cierra los diálogos.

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

Arriba, en rojo, aparecen los avisos: CAI por vencer o por agotarse y, si el reloj de esta computadora difiere 2 minutos o más del servidor, que corrija la fecha y hora de Windows (las ventas llevan la hora del servidor).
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

Para quitar un producto, selecciónelo y presione **Supr** (o **Quitar producto**). **Nueva venta** vacía el carrito.

### Cliente (opcional)

Escriba el código del cliente o use **Buscar** (**F3** lleva directo a ese campo). Si no elige ninguno, la venta queda a nombre de "Consumidor final".

Con [facturación con CAI](#facturación), el campo se llama **RTN**: si el cliente pide factura a su nombre, escriba su RTN de 14 dígitos. Junto al total se ve el número de la próxima factura (o "Sin CAI vigente": entonces no se puede cobrar hasta que un administrador registre un CAI).

### Cobrar

1. Marque **Descuento** (F4) si corresponde. El porcentaje se define en Configuración y es el mismo en todas las cajas. Si usted es empleado, un administrador escribe su usuario y contraseña para autorizarlo.
2. Elija la forma de pago: **Efectivo** (F5), **Tarjeta** (F6) o **Transferencia** (F7).
3. En efectivo, escriba lo **Recibido**; el sistema calcula el **Cambio**.
4. Presione **Cobrar** (F12). Si está marcado **Imprimir ticket al cobrar**, sale el ticket.

Después de cobrar, el **cambio** queda a la vista hasta que empieza la venta siguiente.

Si aparece "No se pudo confirmar la venta" (por ejemplo, se cortó la red), **no cambie el carrito** y presione **Cobrar** otra vez cuando vuelva la conexión: si la venta ya se había guardado, el sistema lo avisa y no la cobra dos veces. Mientras no se sepa, el carrito queda bloqueado.

Si un administrador cambió un precio mientras el carrito estaba abierto, el sistema pone el precio nuevo y pide revisar el total antes de cobrar.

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
| F12 | Cobrar |
| Supr | Quitar el producto seleccionado |

## Caja

Controla el efectivo de cada turno.

- **Abrir caja:** se indica el fondo inicial (el efectivo con que empieza el cajón).
- **Registrar entrada de efectivo:** dinero que entra y no es una venta, como cambio en monedas.
- **Registrar salida de efectivo:** dinero que sale, como un pago a un proveedor. Siempre lleva el motivo. Si usted es empleado, un administrador la autoriza con su usuario y contraseña.
- **Corte parcial (sin cerrar):** imprime cómo va el turno sin cerrarlo.
- **Cerrar caja y contar dinero:** se escribe el efectivo contado y el sistema cierra el turno. El empleado **no ve el efectivo esperado** (arqueo ciego): cuenta billete por billete y la diferencia sale en el corte. El administrador sí lo ve; si cambia mientras cuenta (otra caja vendió), el sistema pide volver a cerrar.

**Efectivo esperado = fondo inicial + ventas en efectivo + entradas − salidas.** Las ventas con tarjeta o transferencia se muestran aparte y no cuentan para el efectivo. Las ventas anuladas no cuentan.

Abajo aparecen los **turnos anteriores**; elija uno y use **Reimprimir corte**.

## Productos

Formulario a la izquierda, lista a la derecha.

- **Buscar en la lista:** escriba en la caja que está sobre la tabla (nombre, código, código de barras o categoría). Esc la limpia.
- **Ver o editar:** haga clic en un producto de la lista. Sus datos pasan al formulario.
- **Nuevo:** deja el formulario en blanco para crear un producto.
- **Guardar:** crea el producto o guarda los cambios del que está abierto.
- **Eliminar:** pide confirmación. Si el producto ya tiene ventas o movimientos, se **da de baja**: deja de venderse y de aparecer en las listas, pero su historial se conserva y una devolución le regresa el stock. Si nunca se usó, se borra.
- **Imprimir etiqueta con código de barras:** imprime una etiqueta para pegar en el producto.

| Campo | Para qué sirve |
| --- | --- |
| Código | Identificador interno (por ejemplo AC001). No se puede cambiar después de crear el producto. |
| Código de barras | Lo que lee el escáner. Puede escanearlo directamente en el campo. Debe ser único. |
| Descripción | Nombre completo, el que sale en el ticket. |
| Nombre o modelo | Nombre corto. |
| Categoría | Ver [Categorías](#categorías). |
| Precio, Stock, Stock mínimo | Cuando el stock llega al mínimo, el producto aparece como "Bajo mínimo" en Inicio e Inventario. |
| Impuesto | **ISV 15 %** (general, la mayoría), **ISV 18 %** (especial: bebidas alcohólicas, tabaco…) o **Exento**. En el ticket, los exentos llevan una `E` y los especiales un `*`. |

El stock se escribe solo al crear el producto (queda como "Entrada"). Después no se edita aquí: use **Inventario → Registrar entrada** o **Ajustar por conteo**, que dejan el movimiento con su motivo.

## Inventario

- **Buscar** y filtrar: **Todos**, **Con stock**, **Bajo mínimo**, **Agotados**.
- Arriba se ven el total de productos, las unidades, el valor del inventario a precio de venta y cuántos están agotados o bajo mínimo.
- Al elegir un producto, a la derecha aparecen sus **Movimientos**: cada venta, entrada, ajuste o anulación, con el saldo resultante y quién lo hizo.
- **Entrada de mercadería:** suma unidades que llegaron (cualquier usuario).
- **Ajustar por conteo:** corrige el stock según un conteo físico (solo administradores). Si mientras contaba se vendió o entró mercadería de ese producto, el sistema avisa y hay que volver a contar.

Las filas en rojo están agotadas y las amarillas, bajo el mínimo. El estado también aparece escrito en la columna **Estado**.

## Clientes

Funciona igual que Productos: busque en la lista, haga clic para editar, **Nuevo** para crear y **Guardar** para guardar. El código se asigna solo (CL001, CL002…). Solo un administrador puede **Eliminar** clientes.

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

Solo administradores.

1. Elija **Desde** y **Hasta** (o **Hoy** / **Este mes**) y presione **Buscar**.
2. Arriba a la derecha aparecen la cantidad de ventas y los totales por forma de pago.
3. Al elegir una venta, abajo se ven sus productos.

| Botón | Qué hace |
| --- | --- |
| Reimprimir ticket | Imprime de nuevo el ticket de la venta elegida. |
| Ver ticket en pantalla | Muestra el ticket sin imprimir. |
| Exportar a Excel | Guarda las ventas del período en un archivo que abre Excel. |
| Anular venta seleccionada | Pide confirmación y un motivo (obligatorio: sin motivo no se anula). Los productos vuelven al inventario, la venta deja de contar en los totales y en la caja, y queda registrado quién la anuló y cuándo. Si se pagó en efectivo, entregue el dinero al cliente. |

**Anular una venta de un turno que ya se cerró.** El corte de ese turno no cambia (lo que se contó ese día sigue igual). Si la venta se pagó en efectivo, la caja debe estar abierta: la devolución queda como una **salida** del turno abierto, con el número de ticket, para que el efectivo esperado cuadre. Las ventas con tarjeta o transferencia se pueden anular con la caja cerrada.

## Usuarios

Solo administradores.

- **Crear:** escriba el nombre de usuario, una contraseña y el rol, y presione **Guardar**. La persona deberá cambiar la contraseña al entrar.
- **Cambiar una contraseña:** elija el usuario en la lista, escriba la nueva y presione **Guardar**.
- **Desactivar usuario:** impide que entre sin borrar su historial. Activarlo de nuevo también quita un bloqueo por intentos fallidos. Siempre debe quedar al menos un administrador activo: el último no se puede desactivar ni pasar a empleado.

| Rol | Uso |
| --- | --- |
| Empleado | Vender y manejar la caja. |
| Administrador | Todo, incluida la administración. |

## Copias de seguridad

Solo administradores. Menú **Copias de seguridad**.

El sistema guarda una copia de todos los datos **al empezar el día** y otra **al cerrar la caja**, y conserva las últimas 30. Arriba se ve cuándo se hizo la última: en verde si es reciente, en rojo si pasó más de un día.

| Botón | Qué hace |
| --- | --- |
| Hacer copia ahora | Guarda una copia en este momento. |
| Cambiar carpeta | Elige dónde se guardan. Mejor otro disco, una memoria USB o una carpeta que se sincronice con la nube (OneDrive, Google Drive). |
| Abrir carpeta | Abre la carpeta de las copias en el Explorador. |
| Restaurar… | Reemplaza **todos** los datos por los de la copia elegida en la lista (o busca un archivo `.respaldo`, por ejemplo en una memoria USB). Antes guarda una copia del estado actual. Al terminar se cierra la sesión. |

Antes de restaurar, compruebe que nadie esté vendiendo en otra caja: lo que se haya hecho después de la fecha de la copia se pierde. Las facturas con CAI emitidas después de la copia se conservan en el libro de ventas, y sus números no se repiten.

## Facturación

Solo administradores. Menú **Facturación**.

Sirve para emitir **facturas con CAI del SAR** (Honduras). Marque **Facturar con CAI del SAR**, revise las tasas de ISV (15 % y 18 %) y el establecimiento y punto de emisión de esta caja, y pulse **Guardar**. Antes, ponga el RTN del negocio en Configuración.

| Botón | Qué hace |
| --- | --- |
| Agregar CAI… | Registra la resolución del SAR: CAI, establecimiento, punto de emisión, número inicial y final y fecha límite. |
| Desactivar | Deja de usar el CAI elegido (por ejemplo, si se registró con un error). Las facturas ya emitidas no cambian. |
| Exportar… | Guarda el libro de ventas de las fechas elegidas en un archivo para Excel. |

Arriba se ven los avisos: CAI por vencer, pocos números o ningún CAI vigente. También aparecen en **Inicio**.

Todos los detalles, y lo que todavía no hace (notas de crédito, ventas a exonerados), están en la [guía de facturación](facturacion.md). **Revise el formato de la factura con su contador antes de usarla.**

## Configuración

Solo administradores.

- **Negocio:** nombre, dirección, teléfono y RTN (salen en el ticket; para facturar con CAI, el RTN del negocio es obligatorio), mensaje del ticket, moneda, impuesto % y descuento %. El impuesto y el descuento nuevos se aplican al volver a abrir Ventas.
- **Impresora de tickets:** elija la impresora, el tipo (**Impresora de tickets** para térmicas de 58 u 80 mm, o **Impresora normal de Windows** para cualquier otra o para guardar en PDF) y el ancho del papel. Opciones: cortar el papel al terminar y abrir el cajón de dinero al cobrar. **Imprimir prueba**, **Ver en pantalla** y **Abrir cajón** sirven para probar.
- **Conexión con el servidor:** solo se cambia al instalar o si el servidor cambia de lugar. Vea la [guía de instalación](instalacion.md#conexión-con-el-servidor-de-datos).

## Qué puede hacer cada rol

| Acción | Empleado | Administrador |
| --- | :---: | :---: |
| Vender, abrir y cerrar caja, entradas y salidas de efectivo | ✓ | ✓ |
| Registrar clientes y entradas de mercadería | ✓ | ✓ |
| Consultar productos e imprimir etiquetas | ✓ | ✓ |
| Crear o modificar productos y categorías, eliminar clientes | | ✓ |
| Ajustar stock por conteo | | ✓ |
| Ver el historial y anular ventas | | ✓ |
| Administrar usuarios y configuración | | ✓ |
| Hacer y restaurar copias de seguridad | | ✓ |
| Activar la facturación y registrar CAI | | ✓ |

El sistema vuelve a comprobar el rol en la base de datos antes de cada acción de administrador. Si un administrador pasa a empleado, pierde el permiso en ese momento, aunque tenga la sesión abierta.

## Preguntas frecuentes

**¿Puedo deshacer una venta?** Sí, un administrador puede anularla en **Historial de ventas**. No se borra: queda marcada como anulada, con su motivo.

**Se dañó la computadora. ¿Pierdo todo?** No, si las copias de seguridad se guardan en otro disco o en la nube. Instale el sistema en otra computadora, cree un administrador provisional en **Primer uso** y restaure la última copia en **Copias de seguridad**; después entre con los usuarios de la copia.

**¿Cobré dos veces?** No. Aunque se presione **Cobrar** de nuevo después de un error, cada venta se guarda una sola vez.

**El escáner escribe el código pero no agrega el producto.** El código de barras no está registrado en ningún producto. Búsquelo en **Productos** y escanéelo en el campo **Código de barras**.

**No sale el ticket.** Revise que la impresora esté encendida, conectada y con papel, y que esté elegida en **Configuración**. Pruebe con **Imprimir prueba**.

**El cambio no aparece.** Solo se calcula en pagos en efectivo, cuando lo recibido es mayor o igual al total.

**Me equivoqué en el stock.** Un administrador puede corregirlo con **Inventario → Ajustar por conteo**. El cambio queda en los movimientos del producto.
