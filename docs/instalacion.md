# Instalación y configuración

Cómo poner en marcha el sistema en una tienda, configurarlo y resolver los problemas más comunes.
Para compilarlo desde el código, vea la [documentación técnica](arquitectura.md#compilar).

## Requisitos

| Componente | Versión |
| --- | --- |
| Windows | 10 u 11 |
| .NET Framework | 4.8.1 (ya viene en Windows 11; en Windows 10 se descarga de Microsoft) |
| Servidor de datos | MariaDB 10.3 o superior (lo más simple es [XAMPP](https://www.apachefriends.org/)), o MySQL 5.7 u 8.0 (MySQL 8.0 necesita un ajuste: vea [Solución de problemas](#solución-de-problemas)). MySQL 8.4 y 9 no sirven todavía. |
| Impresora de tickets (opcional) | Térmica de 58 u 80 mm compatible con ESC/POS (Epson, Xprinter, 3nStar, Bixolon…), o cualquier impresora de Windows |
| Lector de códigos (opcional) | Cualquier lector USB que funcione como teclado, o un celular con cámara |

## Instalación en una sola computadora

1. Instale XAMPP y, en su panel, presione **Start** en MySQL. Para que arranque solo con Windows, marque el servicio de MySQL en el panel de XAMPP.
2. Descargue el instalador `SistemaDeVenta-Setup-x.y.z.exe` de la última versión desde la página **Releases** del repositorio y ábralo. Puede instalar **solo para usted** (no pide permisos de administrador; queda en `%LocalAppData%\Programs\Sistema de Venta`) o **para todos los usuarios** (en Archivos de programa; pide permisos). Si a la computadora le falta .NET Framework 4.8.1, el instalador lo avisa y no sigue.
3. Abra **Sistema de Venta** desde el menú Inicio o desde el acceso directo del escritorio.
4. La primera vez, el programa:
   - crea la base de datos `sistema_venta` con todas sus tablas;
   - si entró como `root`, crea un usuario propio de MySQL (`pos_app`) con permisos solo sobre esa base y pasa a usarlo. Vea [Seguridad](seguridad.md#usuario-propio-de-mysql).
5. Aparece **Primer uso**: elija el nombre y la contraseña del administrador (mínimo 8 caracteres). No hay usuarios ni contraseñas de fábrica. Si marca **Cargar productos y clientes de ejemplo**, se cargan datos de demostración para probar; déjelo sin marcar en una tienda real.
6. Entre con ese usuario. En **Configuración**, escriba los datos del negocio y elija la impresora.
7. En **Usuarios**, cree un usuario para cada empleado.
8. En **Copias de seguridad → Cambiar carpeta**, elija dónde se guardan las copias (otro disco, una memoria USB o una carpeta de OneDrive o Google Drive).

## Varias cajas con una sola base de datos

El sistema puede trabajar en varias computadoras contra el mismo servidor MySQL:

1. En la computadora que hará de servidor, configure MySQL para aceptar conexiones de la red local y cree un usuario con permisos sobre la base `sistema_venta`.
2. Abra el puerto de MySQL (3306 por omisión) en el firewall de esa computadora, solo para la red local.
3. En cada caja, en la pantalla de inicio de sesión (o en **Configuración → Cambiar conexión**), escriba la dirección del servidor, el puerto, el usuario y la contraseña, y presione **Probar conexión**.

Cada computadora guarda su propia configuración (impresora, conexión); los productos, clientes y ventas son compartidos.

Cada computadora es una **caja** con su propio turno: se asigna sola por el nombre del equipo, cada una abre y cierra su turno y cada corte cuenta solo su cajón. El inventario, los clientes y las ventas son compartidos.

**Cifrado en red.** Con varias cajas, los datos viajan por la red local. El programa cifra la conexión (TLS) si el servidor MySQL lo tiene activado. MySQL 8 lo trae activado de fábrica; en MariaDB (XAMPP) hay que configurar `ssl-ca`, `ssl-cert` y `ssl-key` en `my.ini`. Con el cifrado listo en el servidor, ponga `bd.cifrado=requerido` en el `config.ini` de cada caja para que nunca se conecte sin él.

## Conexión con el servidor de datos

Se cambia en dos lugares:

- **Inicio de sesión → Configurar conexión:** aparece solo cuando el programa no puede conectarse.
- **Configuración → Cambiar conexión:** para un administrador con el sistema funcionando.

| Campo | Valor habitual con XAMPP |
| --- | --- |
| Servidor | `localhost` |
| Puerto | `3306` |
| Usuario | `root` (el programa cambia luego a `pos_app` por su cuenta) |
| Contraseña | vacía |
| Base | `sistema_venta` |

**Probar conexión** comprueba los datos y crea la base si no existe.

## Archivo de configuración

Cada computadora guarda su configuración en:

```
%AppData%\SistemaVentaPcPlanet\config.ini
```

Se edita desde **Configuración**; no hace falta abrirlo a mano. Estas son sus claves:

| Clave | Por omisión | Qué guarda |
| --- | --- | --- |
| `bd.servidor` | `localhost` | Dirección del servidor MySQL |
| `bd.puerto` | `3306` | Puerto de MySQL |
| `bd.usuario` | `root` | Usuario de MySQL |
| `bd.clave` | vacía | Contraseña de MySQL, **cifrada con DPAPI** para el usuario de Windows (no se puede copiar a otra computadora) |
| `bd.nombre` | `sistema_venta` | Nombre de la base (solo letras, números y `_`) |
| `bd.cifrado` | `preferido` | Cifrado TLS de la conexión: `preferido` (cifra si el servidor lo permite), `requerido` (no conecta sin cifrado) o `ninguno` |
| `negocio.nombre` | `PcPlanet` | Nombre del negocio (menú, ticket, título) |
| `negocio.direccion`, `negocio.telefono`, `negocio.ruc` | vacíos | Datos del encabezado del ticket. `negocio.ruc` guarda el RTN del negocio (14 dígitos, obligatorio para facturar con CAI) |
| `ticket.mensaje` | `¡Gracias por su compra!` | Mensaje al pie del ticket |
| `negocio.moneda` | símbolo de Windows | Símbolo de moneda (por ejemplo `L`, `$`, `S/`) |
| `negocio.formato` | `es-HN` | Formato de números, fechas y moneda (una cultura de .NET, por ejemplo `es-HN` o `es-GT`). Si no existe, se usa el de Windows |
| `venta.impuesto` | `0` | Impuesto en % (sin facturación con CAI; con ella, las tasas se guardan en la base y son iguales en todas las cajas) |
| `venta.descuento` | `15` | Descuento opcional en % |
| `impresora.nombre` | vacía | Impresora de tickets |
| `impresora.modo` | `ESCPOS` | `ESCPOS` (impresora de tickets) o `WINDOWS` (impresora normal de Windows) |
| `impresora.papel` | `80` | Ancho del papel: `58` u `80` mm |
| `impresora.cortar` | `1` | Cortar el papel al terminar |
| `impresora.cajon` | `0` | Abrir el cajón de dinero al cobrar |
| `impresora.cocina`, `impresora.bar` | vacías | Impresoras de las comandas de cocina y de bar (restaurante). Vacías: salen por la impresora de tickets |
| `escaner.puerto` | `8443` | Puerto del lector con celular |
| `escaner.token` | se genera solo | Clave que el celular necesita para enviar códigos |
| `fiscal.establecimiento` | `000` | Establecimiento de esta caja en el número de factura |
| `fiscal.punto_emision` | `001` | Punto de emisión de esta caja (ver [Facturación](facturacion.md#varias-cajas)) |
| `respaldo.carpeta` | `%AppData%\SistemaVentaPcPlanet\respaldos` | Carpeta de las copias de seguridad |
| `respaldo.conservar` | `30` | Cuántas copias se guardan (las más viejas se borran) |
| `actualizaciones.buscar` | `1` | Preguntar a GitHub por versiones nuevas al abrir (`0` lo apaga) |

En la misma carpeta, `errores.log` guarda el detalle técnico de los errores inesperados (el usuario solo ve un mensaje claro). Al pasar de 1 MB, el contenido anterior se guarda en `errores.log.anterior` y se empieza uno nuevo. Es lo primero que conviene revisar ante un problema.

## Impresora de tickets

1. Instale el controlador de la impresora en Windows y compruebe que imprime una página de prueba.
2. En **Configuración → Impresora de tickets**, elíjala en la lista.
3. **Tipo de impresora:**
   - **Impresora de tickets (recomendado):** envía comandos ESC/POS directamente. Es más rápido, corta el papel y abre el cajón.
   - **Impresora normal de Windows:** dibuja el ticket como una página. Úsela con impresoras comunes o para guardar en PDF.
4. Elija el ancho del papel (58 u 80 mm).
5. Presione **Imprimir prueba**.

El cajón de dinero se conecta a la impresora (puerto RJ11). Active **Abrir el cajón de dinero al cobrar** y pruébelo con **Abrir cajón**.

## Lector con celular

El programa abre un pequeño servidor web seguro (HTTPS) en el puerto 8443, solo mientras el lector está encendido.

- La computadora y el celular deben estar en la misma red WiFi.
- La primera vez, Windows pide permiso para que el programa use la red: elija **Permitir** en redes privadas.
- El certificado de seguridad lo genera el propio programa, por eso el celular muestra un aviso la primera vez.
- El enlace del código QR lleva una clave (`escaner.token`); sin ella, el servidor rechaza los códigos.

## Copias de seguridad

Los datos están en MySQL, no en la carpeta del programa. El propio programa hace las copias, sin `mysqldump`:

- una **automática al empezar el día** (si pasaron más de 20 horas desde la última);
- otra **al cerrar la caja**;
- las que haga un administrador con **Hacer copia ahora**.

Cada copia es un archivo `.respaldo` (los datos de todas las tablas, comprimidos) con la fecha en el nombre, por ejemplo `2026-11-17_213000_cierre-caja.respaldo`. Por omisión se guardan en `%AppData%\SistemaVentaPcPlanet\respaldos` y se conservan las últimas 30 (claves `respaldo.carpeta` y `respaldo.conservar` de `config.ini`).

**Guarde las copias fuera de la computadora de la tienda**: elija en **Copias de seguridad → Cambiar carpeta** una memoria USB, otro disco o una carpeta sincronizada con la nube. Con **Segunda copia…** cada copia se repite además en otra carpeta (clave `respaldo.carpeta2`); si esa carpeta falta, la copia principal se hace igual y la pantalla avisa.

Para restaurar, un administrador usa **Copias de seguridad → Restaurar…**. Todo se hace en una sola transacción (si algo falla, los datos quedan como estaban) y antes se guarda una copia `antes-de-restaurar`. Una copia hecha con una versión anterior del programa se puede restaurar en una versión nueva.

Cada copia se lee entera al terminar, para saber ese mismo día si quedó dañada. Las copias se escriben de a partes y no llenan la memoria: con un millón de ventas, una copia tarda alrededor de un minuto y medio (las automáticas no detienen la caja).

Con varias cajas, cada computadora hace sus copias automáticas en su propia carpeta; basta con que una de ellas las guarde fuera del equipo.

`mysqldump` (en XAMPP, en `C:\xampp\mysql\bin\`) sigue sirviendo como copia adicional.

## Actualizar a una versión nueva

Al abrir el programa, si entró un administrador, se pregunta en segundo plano a GitHub si hay una versión nueva; si la hay, **Inicio** lo avisa. Sin internet no pasa nada. Solo se pregunta cuál es la última versión: no se manda ningún dato de la tienda.

1. Haga una copia de seguridad (**Copias de seguridad → Hacer copia ahora**).
2. Presione **F1** (Acerca del sistema) → **Buscar actualizaciones…**. Aparece qué trae la versión nueva; acepte para descargarla.
3. El programa baja el instalador y comprueba su **suma SHA-256** (publicada junto a él). Si no coincide o no viene de GitHub, lo borra y no instala nada.
4. El programa se cierra (si hay una venta a medias, primero lo pregunta), el instalador corre solo sobre la misma carpeta y vuelve a abrir el programa. Si el programa está en Archivos de programa, Windows pide permiso de administrador.
5. Al abrir, la base se actualiza sola: crea las tablas que falten y agrega columnas nuevas, sin borrar datos. Actualice **todas las cajas** a la misma versión.

También se puede bajar el instalador a mano desde **Releases** y abrirlo con el programa cerrado: reconoce la instalación anterior y la reemplaza.

La configuración (`config.ini`), la base de datos y las copias no se tocan al actualizar ni al desinstalar. Para que no pregunte por versiones nuevas al abrir, ponga `actualizaciones.buscar=0` en `config.ini`.

## Solución de problemas

| Síntoma | Causa probable | Qué hacer |
| --- | --- | --- |
| Aparece **Configurar conexión** al abrir | MySQL está apagado o los datos de conexión no son correctos | Encienda MySQL en XAMPP. Si sigue, revise los datos con **Probar conexión**. |
| "No se pudo conectar con el servidor de datos" en plena venta | Se cortó la red o se apagó MySQL | Revise el servidor. Cuando vuelva la conexión presione **Cobrar** otra vez: si la venta alcanzó a guardarse, el sistema lo reconoce y no la cobra dos veces. |
| "Ya existe un registro con ese código o ese código de barras" | Código o código de barras repetido | Use otro, o busque el producto que ya lo tiene. |
| "No se puede eliminar porque ya se usó en ventas u otros registros" | El registro tiene historial | Déjelo como está; en usuarios, use **Desactivar usuario**. |
| No imprime | Impresora apagada, sin papel o mal elegida | Revise la impresora y use **Imprimir prueba**. Si la térmica no responde, pruebe con **Impresora normal de Windows**. |
| El ticket sale cortado o desalineado | Ancho de papel incorrecto | Elija 58 u 80 mm según el rollo. |
| El celular no abre la página | Distinta red, firewall o red equivocada | Misma WiFi; permita el programa en el firewall; si la computadora tiene varias redes, elija la correcta en **Red**. |
| Mensaje "Ocurrió un problema inesperado" | Error no previsto | Revise `errores.log` en `%AppData%\SistemaVentaPcPlanet\`. |
| Con MySQL 8 no conecta y el registro dice "The given key was not present in the dictionary" o "caching_sha2_password" | La conexión de MySQL que usa el programa no conoce la intercalación ni el método de contraseña que MySQL 8 trae de fábrica | En el `my.ini` del servidor, en `[mysqld]`, agregue `character-set-server=utf8mb4`, `collation-server=utf8mb4_general_ci` y `default-authentication-plugin=mysql_native_password`, reinicie MySQL y vuelva a poner la contraseña de `root` (`ALTER USER 'root'@'localhost' IDENTIFIED WITH mysql_native_password BY '…'`). MySQL 8.4 y 9 ya no lo permiten: use MySQL 8.0 o MariaDB. Con MariaDB (XAMPP) no pasa. |
