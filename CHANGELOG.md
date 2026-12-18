# Cambios

Todos los cambios importantes del proyecto. El formato sigue [Keep a Changelog](https://keepachangelog.com/es-ES/1.1.0/) y las versiones, [Versionado Semántico](https://semver.org/lang/es/).

## [1.5.2] — 2026-12-18

### Agregado

- **¿Olvidó su contraseña?** en la pantalla de entrada: el administrador elige una contraseña nueva y lo confirma con el usuario del servidor de datos (por ejemplo, `root` de MySQL). Su usuario queda activo y desbloqueado, y el cambio se anota en la bitácora. La cuenta propia del programa (`pos_app`) no sirve para esto.

### Cambiado

- Los colores del programa siguen la marca: menú en el negro de la marca, grises neutros y un cian que se lee con texto blanco (5,3:1) en botones, selección y gráficos. La pantalla de entrada muestra el logo.
- Marca nueva: el icono del programa y el instalador usan el logo de Sistema de Venta (`marca/`). El asistente de instalación muestra el logo y el nombre en cada escala de Windows.
- El código vuelve a ser abierto, con licencia MIT (como hasta la 1.4.0). El instalador muestra la licencia nueva.

## [1.5.1] — 2026-12-18

### Pantallas

- Ninguna pantalla tiene textos cortados, controles encimados ni títulos de columna incompletos en 1024x768, 1366x768 y 1920x1080 (la revisión automática pasó de 53 problemas a 0, y ahora también mide títulos de tablas y botones).
- Ventas en 1024x768: la ayuda de atajos muestra lo que cabe (todo, al pasar el mouse), el descuento dice «Descuento 15 %» y el nombre del cliente ya no queda tapado por el RTN.
- Productos deja lugar a la descripción: el código de barras, el modelo y la categoría se ven cuando la tabla tiene espacio.
- En las tablas angostas ninguna columna queda más chica que su título: se desplazan a lo ancho.
- Al achicar la ventana y volver a agrandarla, el resumen de Historial y el aviso del inicio de sesión recuperan su tamaño.
- Historial, Configuración, Login, Clientes, Compras, Apartados, Autorización y Conexión: textos y tarjetas acomodados para que entren completos.

### Rapidez

- Cambiar de pantalla no espera a liberar la anterior, y Ventas, Inventario, Inicio y Caja arman sus tablas de una vez. Todas abren en menos de 300 ms (mediana de cinco aperturas: de 74 ms en Categorías a 272 ms en Historial, con el procesador al 53-60 % por otros programas); con el equipo más cargado pueden pasar de 400 ms.

### Calidad

- 796 pruebas (antes 251): cálculos de ISV y redondeo, montos en letras, cantidades y básculas, tickets y facturas en 58 y 80 mm, PDF, contraseñas y textos de la interfaz.

### Correcciones

- Una contraseña guardada con una sal corta (dato dañado en la base) daba un error técnico al iniciar sesión; ahora se rechaza como clave incorrecta.
- «Más vendidos del mes» en Inicio mostraba un producto renombrado dos veces (o su código): ahora una fila por producto, con su nombre actual.
## [1.5.0] — 2026-12-18

### Logo del negocio y PDF

- El logo del negocio se elige en **Configuración › Negocio** y se guarda en la base: todas las cajas imprimen el mismo. Sale arriba en tickets, facturas (con CAI), notas de crédito, devoluciones, cortes de caja, cotizaciones, apartados y pre-cuentas, en impresoras térmicas de 58 y 80 mm (en blanco y negro) y en impresoras normales.
- La vista previa de cualquier comprobante tiene **Guardar en PDF**. El PDF sale de los mismos renglones que el papel y lleva el logo, el título, el negocio como autor y la versión del programa.
- Los PDF se guardan ordenados en `Documentos\Sistema de Venta\<tipo>\<año>-<mes>\` con nombres que se entienden («Factura 000-001-01-00000123.pdf») y nunca pisan uno que ya existe. Los reportes proponen esa misma carpeta.
- La base pasa a la versión 16 (tabla `logo_negocio`). Se actualiza sola al abrir; una base de la 1.4.0 con datos se actualiza sin perder nada (hay una prueba con una base armada por la 1.4.0).

### Pantallas

- Clientes: Eliminar y Crédito y abonos se ven siempre. Inventario: los filtros se ven en cualquier tamaño de pantalla. Usuarios: botones y ayuda caben en 1024x768 y al 125 %.
- Todos los campos, tablas y listas tienen nombre para el lector de pantalla (Narrador, NVDA) y la tecla Tab sigue el orden de lectura.
- Muchos menos textos cortados y controles encimados en 1024x768, 1366x768 y 1920x1080 (de 399 a 53 en la revisión automática): etiquetas, casillas y botones de productos de Mesas (el nombre largo se recorta con «…» y se ve entero al pasar el mouse). Ventas en 1024x768 todavía queda apretada.
- Productos abre más rápido: su tabla se mide una sola vez al cargar (de 334 a 141 ms). Con el equipo libre ninguna pantalla pasó de 300 ms; con el equipo ocupado Ventas llegó a 461 ms.
- El lema del inicio de sesión tiene más contraste y la carpeta de copias se ve completa.

### Calidad

- Las pruebas recorren todas las pantallas y diálogos fuera de la vista, en tres tamaños, con base vacía y con datos, y revisan textos cortados, controles encimados, nombres accesibles, orden del Tab y contraste. Las pruebas nunca usan el `config.ini` ni los Documentos de la computadora.

### Licencia y nombre

- El programa deja de ser de código abierto: la licencia MIT se reemplaza por una propietaria (Copyright (c) 2026 Augusto Melara. Todos los derechos reservados.). Las versiones publicadas antes (1.0.0 a 1.4.0) siguen bajo la licencia MIT con la que salieron.
- El código pasó al repositorio privado `sistema-venta`. Los instaladores se publican en el repositorio público `sistema-venta-pos`, solo de descargas, donde el programa ya buscaba las versiones nuevas: las cajas instaladas siguen actualizándose sin cambios. Nuevo guion `installer/publicar.ps1` para armar y subir una versión desde la computadora.
- El nombre del producto es **Sistema de Venta** en el programa (título y producto del ensamblado) y en el instalador. El archivo del programa sigue llamándose `Proyecto Sistema de Venta.exe` para no romper accesos directos ni la actualización.

### Privacidad y firma de código

- El instalador muestra la [política de privacidad](docs/privacidad.txt) antes de instalar y tiene la casilla **Buscar versiones nuevas al abrir el programa**; si se desmarca, el programa no pregunta a GitHub al abrir (igual que `actualizaciones.buscar=0`). La búsqueda a mano desde F1 sigue disponible.
- `release.yml` firma el programa, el instalador y el desinstalador con signtool cuando el repositorio tiene los secretos `CODESIGN_CERT` y `CODESIGN_PASSWORD`; sin ellos, la versión sale sin firmar como antes. La suma SHA-256 se calcula al final, sobre el instalador ya firmado.

## [1.4.0] — 2026-12-05

### Conexión con MySqlConnector

- La conexión con la base usa ahora [MySqlConnector](https://mysqlconnector.net/) 2.6.2 en lugar de MySql.Data 6.10.9. El programa ya funciona con **MySQL 8.0 y 8.4** y con **MariaDB 10.6 o más nueva** (antes solo con MariaDB hasta la 10.5 o MySQL 5.7). Las pruebas de GitHub corren en MariaDB 10.4 y 11.4 y en MySQL 8.0 y 8.4.
- El usuario propio `pos_app` se crea con el método de contraseña de fábrica del servidor; sin cifrado, la conexión pide la llave pública del servidor para mandar la contraseña (MySQL 8).
- El instalador borra el `MySql.Data.dll` que dejó la versión anterior.
- El proyecto pasó de `packages.config` a `PackageReference`. Para compilar se usa MSBuild de Visual Studio (`dotnet build` no resuelve los paquetes de un proyecto de VB de estilo antiguo).

## [1.3.0] — 2026-12-05

### Servidor de datos

- Las pruebas en GitHub corren en MariaDB 10.4, la que trae XAMPP. Con MySQL 8 fallaban todas al conectar: la conexión que usa el programa (MySql.Data 6.10) no entiende las intercalaciones de MySQL 8 ni el juego `utf8mb3` de MariaDB 10.6 o más nueva. El programa sirve con MariaDB 10.3 a 10.5 o MySQL 5.7; lo demás queda para cuando se cambie la conexión.
- En MySQL, el usuario propio `pos_app` se crea con `mysql_native_password`.

### Instalador y actualización automática

- **Instalador** `SistemaDeVenta-Setup-x.y.z.exe` (Inno Setup, `installer/SistemaDeVenta.iss`): se instala solo para el usuario (sin permisos de administrador) o para todos, crea los accesos directos, revisa que esté .NET Framework 4.8.1 y no toca la base, `config.ini` ni las copias al actualizar o desinstalar.
- **Buscar actualizaciones…** en **Acerca del sistema (F1)**, solo para el administrador: pregunta a GitHub por la última versión, muestra sus notas, baja el instalador, comprueba su suma SHA-256 (si no coincide, lo borra) y lo instala en silencio sobre la misma carpeta; el programa se vuelve a abrir solo. Al abrir el programa se busca en segundo plano y **Inicio** avisa si hay una versión nueva (`actualizaciones.buscar=0` lo apaga).
- `release.yml`: al subir una etiqueta `v*`, GitHub compila, prueba, revisa que la etiqueta coincida con la versión del programa y deja el instalador y su `.sha256` en un **borrador** de la versión; nadie lo recibe hasta publicarlo.
- 4 pruebas nuevas (229 en total).
- Pendiente: firmar el instalador (hace falta un certificado de firma de código).

### Reportes en PDF

- **Historial de ventas → Exportar**: las ventas de la lista y los reportes (utilidad, inventario a costo, cajeros, compras, cuentas, salidas de caja, auditoría) también se guardan en PDF, listos para imprimir o mandar. **Facturación → Exportar…** guarda el libro de ventas, el resumen del ISV y la numeración en PDF.
- El PDF se arma sin instalar nada (`Datos/Pdf.vb`): tablas que siguen en las páginas que haga falta con el encabezado repetido, hoja acostada si la tabla es ancha, acentos y eñes, número de página y pie con el negocio y la fecha.
- 1 prueba nueva (225 en total).

### Mesas y comandas (restaurante)

- **Configuración → Restaurante: mesas y comandas** muestra el menú **Mesas**: cada mesa con su cuenta abierta (total, minutos, mesero y si hay algo sin mandar), pedido por código, nombre o **botones rápidos** por categoría, notas para la cocina, **Mandar a preparar** (un papel por estación con la mesa, el mesero y la hora; lo que se baja después sale como "YA NO"), pre-cuenta, pasar a otra mesa, cancelar con motivo y **Cobrar**, que pasa la cuenta a Ventas. La venta cierra la cuenta en la misma transacción: dos cajas no cobran la misma mesa. El ticket dice la mesa.
- **Cocina y bar…**: dónde se prepara cada categoría y la impresora de la cocina y del bar en cada computadora.
- Bajar o cancelar lo que ya está en la cocina pide el permiso de anular o la autorización de un supervisor y queda en la bitácora.
- Versión de la base 15: `mesas`, `comandas`, `detalle_comanda` y `genero.estacion` (van en las copias).
- 2 pruebas nuevas (224 en total).

### Números de serie e IMEI

- **Productos → Más opciones… → Lleva número de serie o IMEI** y sus meses de garantía. Compras y las entradas de Inventario piden el número de cada unidad; al cobrar se elige o escanea el de cada unidad vendida y el ticket lo imprime. Anular la venta los libera; en una devolución se elige cuáles vuelven (los dañados quedan de baja). **Inventario → Series / IMEI…** busca un número y dice de qué producto es, a quién se vendió y si sigue en garantía. Versión de la base 14: tabla `series`, `productos.usa_series` y `productos.garantia_meses` (van en las copias).
- 2 pruebas nuevas (222 en total).

### Listas de precio y recetas

- **Clientes → Lista de precios…**: listas como "Mayorista" con un % de rebaja sobre todos los productos y precios fijos para algunos. El cliente con lista paga en Ventas (y en cotizaciones y apartados) el precio de su lista; el carrito cambia solo al buscar al cliente y el servidor lo vuelve a calcular. El precio por mayor gana si es menor. Versión de la base 14: `listas_precio`, `precios_lista` y `clientes.lista_id` (van en las copias).
- **Recetas**: un combo puede llevar ingredientes por peso (`CARNE 0.150`): cada venta descuenta los gramos de cada uno.
- 2 pruebas nuevas (220 en total).

### Precios con ISV incluido

- **Configuración → Precios con o sin ISV…**: si las etiquetas de la tienda ya dicen el precio final, los precios pasan a "ISV incluido" (cada precio y precio por mayor de los productos gravados se multiplica una vez por 1.15 o 1.18; los exentos no cambian) y el cliente paga exactamente lo que dice la etiqueta, sin centavos de más. La base y el ISV se sacan de adentro hacia afuera para la factura y el libro; el subtotal y el descuento van sin ISV. Se puede volver atrás. Solo un administrador, y no con apartados pendientes.
- Cada venta, cotización y apartado guarda con qué modo se calculó (versión de la base 14), así devoluciones y reimpresiones dan lo mismo aunque se cambie después. Una caja abierta con el modo viejo no cobra hasta volver a abrir Ventas. Un cliente exonerado paga el precio sin ISV. La utilidad y el margen de Productos usan el precio sin ISV.
- 3 pruebas nuevas (218 en total).

### Combos, variantes y lotes con vencimiento (lote 6 del plan completo)

- **Combos**: en **Productos → Más opciones…**, un producto sin stock propio puede llevar otros productos (`AC001 2` por renglón). Al venderlo se descuentan sus productos (el kardex dice de qué combo); una devolución regresa su parte y una anulación todo, aunque después se cambie el combo. Si falta alguno no se vende. Los combos no se apartan, y lo que va en un combo no puede pasar a servicio.
- **Variantes**: **Productos → Importar… → Crear variantes del producto elegido…** crea un producto por talla, color o sabor (`base-1`, `base-2`…) con el mismo precio, costo, categoría e impuesto y sin stock.
- **Lotes con vencimiento**: la casilla **Lleva lotes con vencimiento** hace que Compras y las entradas de Inventario pidan el lote y la fecha de vencimiento. Lo que sale (ventas, ajustes) se descuenta primero del lote que vence antes y lo que vuelve queda "sin lote"; la suma de los lotes siempre es el stock. **Inventario → Por vencer…** lista los lotes vencidos o que vencen en 30 días, e **Inicio** lo avisa en rojo.
- Versión de la base 13: `componentes_producto`, `componentes_vendidos`, `lotes` y `productos.usa_lotes` (van en las copias de seguridad).
- 4 pruebas nuevas (215 en total).

### Prueba semanal de las copias y aviso en rojo (lote 4 del plan completo)

- Una vez por semana, al abrir el programa, se prueba sola la copia más nueva: se lee entera como si fuera a restaurarse (cada fila con su tipo, tablas principales y usuarios), sin tocar la base. El resultado queda en `ultima-prueba.txt` en la carpeta de las copias y se ve en **Copias de seguridad**, que suma el botón **Probar la última copia** (corre sin congelar la pantalla).
- **Inicio** avisa en rojo al administrador si no hay copias, si la última tiene más de 2 días, si la última prueba falló o si la segunda carpeta no está disponible.
- 1 prueba nueva (211 en total).

### Pedidos que llegan por partes (lote 5 del plan completo)

- **Compras → Guardar como pedido**: guarda lo que se le pidió al proveedor sin tocar el stock ni las cuentas por pagar. **Pedidos pendientes…** carga lo que falta de un pedido para recibir lo que llegó; cada entrega es una compra normal (stock, costo promedio, factura, contado o crédito) y el pedido pasa a **Parcial** y luego a **Recibido**. No se recibe más de lo pedido ni productos de fuera del pedido.
- Un pedido al que no le va a llegar el resto se **cierra** con el motivo (queda en la bitácora). Anular la compra de una entrega devuelve esas unidades a lo que falta.
- Versión de la base 12: `pedidos_compra`, `detalle_pedido` y `compras.pedido_id` (van en las copias de seguridad).
- 2 pruebas nuevas (210 en total).

### Báscula de etiquetas (lote 3 del plan completo)

- **Configuración → Báscula de etiquetas**: las etiquetas con código de barras que imprime una báscula (13 cifras que empiezan con 2) se escanean en Ventas como cualquier producto: el sistema saca el código del producto y el peso o el precio de la etiqueta. Se elige si la etiqueta trae el peso o el precio y cuántas cifras son el producto (4, 5 o 6); vale para todas las cajas (`ajustes`). Una caja de prueba muestra qué entiende el sistema de una etiqueta.
- El producto tiene que estar marcado por peso o medida; se encuentra por su código, código de barras u otros códigos, con o sin los ceros de la etiqueta. Se revisa el dígito de control.
- 2 pruebas nuevas (208 en total).

### Ventas por peso o medida (lote 3 del plan completo, cantidades con decimales)

- **Productos por peso o medida**: en **Productos → Más opciones…**, la casilla **Se vende por peso o medida** deja vender con hasta 3 decimales (1.5 kg, 2.75 m), y **Unidad** (kg, lb, m, l…) sale junto a la cantidad en la caja y en Inventario. Los demás productos se siguen vendiendo solo por unidades enteras; el servidor rechaza decimales en ventas, compras, entradas, ajustes y devoluciones de esos productos.
- En la caja, la cantidad acepta punto o coma (`1.5`, `1,5`, y `1.250` es kilo y cuarto), también con `1.5*código`. El importe de cada línea se redondea al centavo. El ticket muestra la cantidad con sus decimales (`1.5 x 40.00`).
- Inventario (entradas y ajustes por conteo), Compras y Devoluciones aceptan decimales en esos productos. Las listas muestran `5` y `1.5`, no `5.000`.
- Versión de la base 11: las cantidades y el stock pasan a DECIMAL(12,3) y se agregan `productos.fraccionable` y `productos.unidad`. Con una base grande, el primer arranque del programa nuevo puede tardar unos minutos mientras se cambian las columnas.
- 4 pruebas nuevas (206 en total).

### Cobro más rápido (lote 3 del plan completo, resto)

- **Botones de billetes** debajo de "Recibido": **Exacto** y los montos redondos siguientes (para 137.50: 140, 150 y 200). Un clic pone el monto en efectivo y Enter cobra.
- **Rebajar el precio de un producto** del carrito (**F10 → Rebajar el precio…** o doble clic en el precio): el nuevo precio lo autoriza quien puede dar descuentos (o un supervisor con su clave). El servidor revisa que el precio de lista sea el verdadero y que el rebajado sea menor. La venta guarda los dos precios (`detalle_venta.precio_lista`, versión de la base 10), el ticket dice "Rebajado, antes …" y la bitácora anota cada rebaja con quién la autorizó.
- 3 pruebas nuevas (202 en total).

### Negocios con muchos datos (lote 7 del plan completo)

Probado con una base de prueba de 1 millón de ventas y 100,000 productos.

- **Arranque**: cada caja revisaba al abrir si había ventas viejas sin su forma de pago; con un millón de ventas eso tardaba de 16 a 32 segundos. Ahora se revisa solo al actualizar la base o al restaurar una copia vieja. El arranque quedó en unos 3 segundos.
- **Número del último ticket** (el que se muestra en Ventas): de 1.4 s a 2 ms.
- **Productos, Clientes e Inventario** muestran hasta 2,000 filas. Con más, la caja de búsqueda busca en toda la base mientras se escribe (por nombre, código, código de barras o categoría), y la lista avisa que se muestran solo los primeros. Los totales de Inventario se calculan sobre todos los productos.
- **Historial de ventas** muestra hasta 5,000 ventas del período y avisa si hay más; la cantidad y los totales por forma de pago cuentan todas. **Exportar** a CSV escribe fila por fila, sin cargar el período entero en memoria.
- Versión de la base 9: índices nuevos para el historial, los totales por forma de pago, el último ticket por cajero, la búsqueda de productos y clientes y los movimientos de caja por fecha.
- Medido con un millón de ventas: buscar por código de barras 3 ms, buscar un producto por nombre 38 ms, ventas de 30 días 0.17 s, totales por forma de pago 1 s.
- **Copias de seguridad por partes**: se escriben tabla por tabla, de a 2,000 filas, con el mismo formato de archivo de antes (las copias viejas se siguen restaurando, y las nuevas también con versiones anteriores). Con un millón de ventas pasó de 3 minutos y 1.4 GB de memoria a unos 90 segundos y 108 MB.
- Después de cada copia se lee el archivo entero para comprobar que no quedó cortado (34 segundos con un millón de ventas, sin cargarlo en memoria). Restaurar lee el archivo de a partes, inserta 200 filas por sentencia y ya no se corta por tiempo al borrar tablas grandes: restaurar un millón de ventas tarda unos 22 minutos con menos de 100 MB de memoria (antes no terminaba). Antes de confirmar, la pantalla de restaurar lee solo el encabezado de la copia, y lo hace al instante.
- 2 pruebas nuevas (199 en total): una copia de 4,500 productos con caracteres especiales se restaura entera, y una copia cortada no se restaura.

### Cotizaciones, apartados y cuentas por pagar (lote 6 del plan completo, tercera parte)

- **Cotizaciones** (Ventas → **Cotizar / apartar** o **F10**): guarda el carrito con los precios del día, imprime la cotización (con "vale hasta", 15 días) y no toca el stock ni la caja. Después se carga en el carrito para cobrarla con los precios de ese momento; si el total cambió o venció, la caja avisa.
- **Apartados**: con el cliente elegido, el carrito se aparta con un anticipo. La mercadería sale del stock disponible (kardex "Apartado") y el precio queda fijo. Cada abono en efectivo entra a la caja abierta; con tarjeta o transferencia, solo se anota. Cuando está pagado, **Entregar y facturar** hace la venta con la forma de pago "Apartado" (sin volver a descontar el stock ni a sumar efectivo) y emite la factura.
- **Cancelar un apartado** (permiso de anular) devuelve la mercadería al stock y, a elección, devuelve lo abonado en efectivo o lo conserva la tienda; queda en la bitácora. Anular la venta de una entrega deja el apartado pendiente otra vez. Una devolución de un apartado entregado se paga en efectivo.
- El corte muestra los **apartados entregados** aparte (no suman al efectivo esperado: el dinero ya entró con los abonos).
- **Compras al crédito y cuentas por pagar**: en Compras, la casilla **Al crédito** deja la compra en lo que se le debe al proveedor. **Cuentas por pagar…** muestra el saldo de cada proveedor, su estado de cuenta y registra pagos; en efectivo salen del cajón como salida.
- El libro de reportes en Excel suma tres hojas: **Cuentas por pagar**, **Salidas de caja** y **Auditoría** (la bitácora del período).
- Versión de la base 8: tablas `cotizaciones`, `detalle_cotizacion`, `apartados`, `detalle_apartado`, `abonos_apartado`, `pagos_proveedor` y `compras.al_credito` (todas van en las copias). 4 pruebas nuevas (197 en total).

### Crédito a clientes (lote 6 del plan completo, segunda parte)

- **Límite de crédito** por cliente (**Clientes → Crédito y abonos…**, permiso "Crédito a clientes"). 0 = no compra al crédito.
- **Vender al crédito** (botón **Crédito** o **F11** en Ventas, con el cliente elegido): el total queda en la cuenta del cliente. El servidor bloquea al cliente y no deja pasar del límite, aunque dos cajas le vendan a la vez. El crédito no se combina con otras formas de pago.
- **Abonos** en efectivo (entran a la caja abierta y cuentan en el corte), con tarjeta o transferencia; no se abona más de lo que debe.
- **Estado de cuenta** con el saldo después de cada movimiento. Anular una venta al crédito o devolver productos baja el saldo (no sale efectivo del cajón).
- **Cuentas por cobrar con antigüedad de saldos** (0–30, 31–60, 61–90 y más de 90 días; lo abonado cubre primero lo más viejo) como sexta hoja del libro de reportes.
- El corte muestra las ventas al crédito aparte: no se suman al efectivo esperado.
- En Ventas, los botones de pago van en dos filas (Efectivo, Tarjeta, Transf. / Crédito, Mixto).
- Versión de la base 7: `clientes.limite_credito` y tabla `cuenta_cliente` (va en las copias). 4 pruebas nuevas (193 en total).

### Compras, costos y reportes (lote 6 del plan completo, primera parte)

- **Compras** (menú nuevo, para quien tenga el permiso "Compras y proveedores": Inventario, Contador y Administrador). Se elige el proveedor (o se crea con su RTN), se escanean los productos con su cantidad y su costo de la factura, y al guardar entra el stock (en el kardex como "Compra") y se actualiza el **costo promedio ponderado** de cada producto. Una compra mal registrada se **anula** con su motivo, siempre que todavía estén las unidades que entraron.
- **Cada venta guarda el costo** que tenía el producto en ese momento (`detalle_venta.costo`), así la utilidad no cambia cuando cambia el costo después.
- **Libro de reportes en Excel** (**Historial de ventas → Exportar → Utilidad, inventario a costo, cajeros y compras**): utilidad y margen por producto (sin impuesto, después del descuento y sin lo devuelto), inventario valorado a costo y a precio, productos con stock que no se venden hace 90 días, ventas por cajero y libro de compras con el RTN del proveedor.
- Versión de la base 6: tablas `proveedores`, `compras` y `detalle_compra` (van en las copias de seguridad).
- 5 pruebas nuevas (189 en total).

### Catálogo para más tipos de negocio (lote 5 del plan completo, primera parte)

- **Servicios:** en **Productos → Más opciones…** se desmarca **Lleva stock** para mano de obra, envíos, recargas y similares. Se venden sin existencias, no aparecen como agotados, no van al kardex ni a Inventario, y anularlos o devolverlos no les suma stock. Un producto con existencias no pasa a servicio hasta ajustar su stock a cero.
- **Precio por mayor:** precio distinto desde cierta cantidad (por ejemplo, 22.00 desde 12 unidades). La caja lo aplica sola al cambiar la cantidad y el servidor lo vuelve a calcular: no se puede cobrar el precio por mayor con menos unidades.
- **Varios códigos de barras por producto** (el de otro proveedor, la caja y la unidad suelta…): la caja encuentra el producto con cualquiera. Ningún código se repite entre productos, y al eliminar un producto sus códigos quedan libres.
- **Costo** editable en **Más opciones…** (la lista ya mostraba el margen).
- **Importar productos desde Excel (.xlsx) o CSV** (**Productos → Importar…**), con una plantilla para llenar: crea los nuevos con su stock (queda como entrada en el kardex), actualiza los existentes sin tocar su stock, crea las categorías que falten y dice qué renglones no se importaron y por qué.
- Versión de la base 5: columnas `controla_stock`, `precio_mayoreo` y `mayoreo_desde` en `productos` y tabla `codigos_producto` (va en las copias de seguridad).
- 6 pruebas nuevas (184 en total).

### Copias y soporte más seguros (lote 4 del plan completo)

- **Restaurar con red de seguridad.** Antes de reemplazar los datos, el sistema dice qué se va a perder (ventas, facturas y movimientos hechos después de la copia) y pide confirmarlo. Mientras restaura, ninguna caja puede vender (la base queda en mantenimiento) y, si algo falla, los datos quedan como estaban.
- **Cada base tiene su identificador** (`tienda.id`) y cada copia lo lleva: restaurar la copia de **otro negocio** pide una confirmación aparte. Una copia hecha con una versión **más nueva** del programa no se restaura (hay que actualizar primero).
- **Segunda carpeta de copias** (**Copias de seguridad → Segunda copia…**): cada copia se repite en otro disco, una memoria USB o una carpeta de la nube. Si esa carpeta no está disponible, la copia principal se hace igual y la pantalla avisa. También avisa en rojo si pasó más de un día sin copia.
- **Acerca de y diagnóstico (F1** o un clic en el nombre del negocio): muestra la versión del programa y de la base, y **Guardar diagnóstico…** arma un `.zip` con esos datos, la configuración **sin contraseñas** y el registro de errores, para mandarlo a quien da soporte. El programa no envía nada por su cuenta.
- 6 pruebas nuevas (178 en total).

### Cobro más rápido y pantallas que caben (lote 3 del plan completo)

- **Pago mixto (F8):** una venta se paga con varias formas a la vez (por ejemplo, parte con tarjeta y el resto en efectivo), con la referencia del voucher o de la transferencia. El servidor reparte el total, no deja pagar con tarjeta más que el total y calcula el cambio solo sobre el efectivo. Cada parte se guarda en la tabla `pagos`; el corte, el historial, las anulaciones y las devoluciones cuentan cada forma por separado (una devolución de una venta mixta sale en efectivo mientras alcance lo pagado en efectivo).
- **Ventas en espera (F9):** con productos en el carrito, la venta queda guardada en la base (con una seña opcional) y se atiende al siguiente; con el carrito vacío, se elige una para retomarla en cualquier caja. Dos cajas no retoman la misma.
- **3*código** agrega 3 unidades de una vez (también escribiendo `3*` y escaneando).
- **Menú plegable** a solo íconos (botón « arriba del menú); en pantallas de menos de 1280 de ancho empieza plegado. La ventana ahora entra en 1000×700.
- **Ctrl+1 a Ctrl+9** abren las pantallas del menú en orden.
- **Historial de ventas** con el número de factura y un buscador por ticket, factura, cliente, cajero o forma de pago.
- **Productos** muestra el costo y el margen a quien maneja el inventario.
- **Usuarios:** se cambia el nombre o el rol sin tener que poner una contraseña nueva (queda en la bitácora).
- Versión de la base 4. 8 pruebas nuevas (172 en total).

### Roles, varias cajas y devoluciones (lote 2 del plan completo)

- **Roles con permisos.** Además de Administrador hay Supervisor, Cajero (antes "Empleado"), Inventario y Contador. Cada rol tiene permisos (vender, dar descuentos, sacar efectivo, anular, devolver, ver el efectivo esperado, autorizar, inventario, eliminar clientes, reportes, facturación, compras, crédito) en la tabla `roles_permisos`; el administrador los cambia en **Usuarios → Permisos por rol**. El administrador siempre puede todo. Los permisos se revisan en la base al hacer cada cosa, no solo en la pantalla, y el menú muestra solo lo que cada rol puede usar.
- **PIN de autorización.** Un supervisor (o quien tenga permiso de autorizar y de hacer esa acción) autoriza descuentos, salidas de efectivo, anulaciones y devoluciones en la caja de otro con su usuario y su PIN de 4 a 8 números (o su contraseña). Se pone en **Usuarios → PIN de autorización**. Los intentos fallidos bloquean igual que al iniciar sesión.
- **La sesión sigue al usuario por su número**, no por su nombre: si un administrador le cambia el nombre, no se confunde con otro.
- **Bitácora encadenada.** Cada anotación lleva la huella (SHA-256) de la anterior. **Usuarios → Bitácora** avisa si alguien cambió, agregó o borró anotaciones directo en la base.
- **Varias cajas.** Cada computadora es una caja (tabla `cajas`, se asigna sola por el nombre del equipo) con su propio turno: se pueden tener varias cajas abiertas a la vez y cada corte es de su caja. `Caja.ResumenDelDia` suma todas las cajas de un día.
- **Cierre con conteo por billetes y monedas**, y cuánto se deja de fondo para el turno siguiente (el resto es el retiro). El próximo turno propone ese fondo al abrir. El corte impreso muestra la caja, el conteo, el fondo y el retiro.
- **Devoluciones parciales** desde el Historial de ventas: se elige cuántas unidades de cada producto y si vuelven al inventario (o salen dañadas). Se devuelve con la misma forma de pago; en efectivo sale de la caja abierta y se descuenta en su corte. No se puede devolver más de lo vendido y un reintento no la registra dos veces.
- **Notas de crédito (SAR, tipo 06).** Con facturación fiscal, cada devolución emite una nota de crédito con su propio CAI y rango (se registra en Facturación eligiendo "Notas de crédito"), que indica la factura que modifica. Una venta puede tener varias.
- **Anular** una factura fiscal solo se puede el mismo día; después se hace una devolución. Una venta con devoluciones ya no se anula.
- **Clientes exentos de ISV** (orden de compra exenta, constancia o registro): se marcan en Clientes; al venderles, la caja pide el número del documento y todo va exento; en la factura sale como importe exonerado, con el número de la orden de compra exenta. El servidor revisa que el cliente esté marcado como exento.
- Con facturación fiscal, una venta de L 10,000 o más debe llevar el RTN o el documento del cliente (ajuste `fiscal.monto_identificar`).
- **Libro de ventas en Excel (.xlsx)**, sin instalar nada: hojas con el libro (facturas y notas de crédito), el resumen para la declaración del ISV por mes (las notas restan) y el control de numeración (emitidos, anulados con sus números y sin usar por cada CAI). Sigue disponible en .csv.
- **Cola de impresión.** Si un comprobante no se imprime (impresora apagada, sin papel), queda guardado en la base y la barra de abajo avisa "N comprobantes sin imprimir": con un clic se imprimen. El cajón se abre aparte, así el cambio se entrega aunque el ticket no salga.
- Las copias de seguridad incluyen roles, cajas y devoluciones. Restaurar una copia vieja que no los tenía deja los permisos y las cajas como están.
- Versión de la base 3.
- 22 pruebas nuevas (164 en total).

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

[Sin publicar]: https://github.com/AugustoMelara-Dev/sistema-venta-pos/compare/v1.4.0...main
[1.4.0]: https://github.com/AugustoMelara-Dev/sistema-venta-pos/compare/v1.3.0...v1.4.0
[1.3.0]: https://github.com/AugustoMelara-Dev/sistema-venta-pos/compare/v1.2.0...v1.3.0
[1.2.0]: https://github.com/AugustoMelara-Dev/sistema-venta-pos/compare/v1.1.0...v1.2.0
[1.1.0]: https://github.com/AugustoMelara-Dev/sistema-venta-pos/compare/v1.0.0...v1.1.0
[1.0.0]: https://github.com/AugustoMelara-Dev/sistema-venta-pos/releases/tag/v1.0.0
