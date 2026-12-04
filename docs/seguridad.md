# Seguridad

Qué protege el sistema, cómo lo hace y qué queda fuera de su alcance.

## Modelo de amenazas

| Riesgo | Protección |
| --- | --- |
| Un empleado intenta una acción de administrador (anular, ajustar stock, cambiar precios) | El rol se vuelve a leer en la base antes de cada acción, no solo se ocultan botones |
| Un administrador es degradado o desactivado con la sesión abierta | Pierde el permiso en la siguiente acción |
| Alguien prueba contraseñas en el inicio de sesión | Bloqueo de 5 minutos tras 5 intentos fallidos |
| Usuarios con contraseñas de fábrica conocidas | No existen: el primer administrador se crea en el primer uso, con nombre y contraseña propios |
| Pérdida de datos (disco dañado, robo, error) | Copias de seguridad automáticas diarias y al cerrar la caja; restaurar solo lo hace un administrador |
| Robo de la base de datos | Contraseñas con PBKDF2-SHA256, 100 000 iteraciones y sal aleatoria |
| Robo de `config.ini` | La contraseña de MySQL está cifrada con DPAPI, ligada al usuario de Windows |
| Alguien escucha la red local entre las cajas y el servidor | La conexión con MySQL usa TLS si el servidor lo permite; con `bd.cifrado = requerido`, nunca sin cifrado |
| El programa con permisos de `root` en MySQL | Cambia solo a un usuario propio con permisos únicamente sobre su base |
| Cambios de stock sin explicación | Todo cambio queda en el kardex con tipo, usuario y referencia |
| Inyección SQL | Todas las consultas con parámetros |
| Alguien en la red envía códigos al lector con celular | El servidor exige un token aleatorio en cada petición |
| Mensajes de error que revelan detalles internos | La interfaz nunca muestra texto técnico; el detalle va a un registro local |

**Fuera de alcance:** es un programa de escritorio que se conecta directamente a MySQL. Quien sea administrador de Windows y de MySQL puede leer y cambiar los datos sin pasar por el programa. Estas medidas protegen contra errores y abusos desde el propio programa, no contra el dueño del servidor.

## Roles y permisos

Hay cinco roles (`Datos/Permisos.vb`): **Administrador**, **Supervisor**, **Cajero** (en la base se guarda como `Empleado`, el nombre de antes), **Inventario** y **Contador**. Cada rol tiene permisos en la tabla `roles_permisos`:

| Permiso | Qué deja hacer | Supervisor | Cajero | Inventario | Contador |
| --- | --- | :---: | :---: | :---: | :---: |
| `vender` | cobrar y manejar la caja | ✓ | ✓ | ✓ | |
| `descontar` | dar descuentos sin pedir autorización | ✓ | | | |
| `sacar_efectivo` | registrar salidas de efectivo sin autorización | ✓ | | | |
| `anular` | anular ventas | ✓ | | | |
| `devolver` | registrar devoluciones | ✓ | | | |
| `ver_esperado` | ver el efectivo esperado antes de contar | ✓ | | | |
| `autorizar` | autorizar con su PIN en la caja de otro | ✓ | | | |
| `inventario` | productos, categorías y ajustes de stock | | | ✓ | |
| `eliminar_clientes` | eliminar clientes | | | | |
| `reportes` | historial y reportes de ventas | ✓ | | | ✓ |
| `fiscal` | facturación (CAI) y libro de ventas | | | | ✓ |
| `compras` | entradas de mercadería | | | ✓ | ✓ |
| `credito` | crédito a clientes (para las cuentas por cobrar) | ✓ | | | ✓ |

Esa tabla es la de fábrica: se carga una sola vez (ajuste `permisos.iniciales`) y después el administrador la cambia en **Usuarios → Permisos por rol** (`Seguridad.GuardarPermisos`, que queda en la bitácora). El **Administrador** siempre puede todo y es el único que administra usuarios, la configuración y las copias de seguridad.

`Seguridad.Exigir(permiso, acción)` y `ExigirEn(cn, tx, permiso, acción)` consultan en la base el usuario de la sesión (activo y rol) y los permisos de su rol. Si no tiene el permiso, lanzan un error y la acción no se hace. Se llaman en la capa de datos, no solo en la pantalla: el menú esconde lo que el rol no puede usar, pero saltarse la pantalla no sirve.

La sesión sigue al usuario por su `id` (`Seguridad.IniciarSesion`), no por su nombre: si un administrador le cambia el nombre a alguien con la sesión abierta, no se confunde con otro usuario.

Al guardar una venta o un movimiento de caja, además se revisa dentro de la transacción que el usuario de la sesión siga activo.

## Autorizaciones en la caja

Un cajero no da descuentos, ni saca efectivo, ni anula, ni devuelve por su cuenta. Para hacerlo, un supervisor (o un administrador) escribe su usuario y su **PIN** (o su contraseña) en esa caja (`Ui.PedirAutorizacion` → `Seguridad.Autorizar`), sin cerrar la sesión del cajero:

- quien autoriza necesita el permiso `autorizar` **y** el permiso de esa acción (`descontar`, `sacar_efectivo`, `anular` o `devolver`);
- el PIN tiene de 4 a 8 números y se guarda con el mismo hash que las contraseñas (`usuarios.pin_hash`). Lo pone el propio usuario o un administrador en **Usuarios → PIN de autorización** (`Seguridad.CambiarPin`);
- la clave o el PIN se revisan en la base y un fallo cuenta como intento fallido (a los 5, esa persona queda bloqueada 5 minutos, igual que al iniciar sesión);
- la autorización vale para **una acción**, durante **10 minutos**, y se gasta al usarse;
- la capa de datos la exige (`Seguridad.QuienAutoriza`): saltarse el cuadro no sirve;
- el nombre de quien autorizó queda en la venta, el movimiento o la devolución, y en la bitácora.

Si quien usa la caja ya tiene el permiso de esa acción (`Seguridad.PuedeSinAutorizacion`), no se pide nada y la acción queda a su nombre.

## La venta se revisa en el servidor

`Ventas.Guardar` no confía en los montos que manda la caja. En la misma transacción:

1. bloquea cada producto y compara su precio y su tipo de impuesto con los del carrito;
2. toma el descuento y las tasas de `ajustes` (o las fiscales) y recalcula todos los montos;
3. rechaza la venta si algo no coincide, si el efectivo no alcanza o si otra caja cambió el modo de facturación;
4. toma el nombre y el RTN del cliente de la base cuando hay código.

## Bitácora

La tabla `bitacora` anota lo delicado: descuentos autorizados, salidas de efectivo, productos quitados del carrito, ventas descartadas, reimpresiones, devoluciones, cambios de permisos y de PIN, comprobantes descartados de la cola de impresión y restauraciones. Guarda fecha (del servidor), usuario, equipo, detalle y quién autorizó. Restaurar una copia no la reemplaza.

**Está encadenada.** Cada anotación guarda la huella (SHA-256) de la anterior (`anterior`) y la suya (`huella`), calculada sobre esa huella anterior, la fecha, el usuario, la acción, el detalle, quién autorizó y el equipo. La última huella se guarda en `bitacora_cadena`, que se bloquea con `FOR UPDATE` al anotar: dos cajas que anotan a la vez no rompen la cadena. `Seguridad.VerificarBitacora()` (solo administrador) recorre la cadena y avisa si una anotación fue **cambiada**, si alguien **borró** anotaciones o si faltan las **últimas**. No impide que alguien con acceso directo a MySQL cambie la tabla, pero el cambio se nota.

## Arqueo ciego

Quien no tiene el permiso `ver_esperado` no ve el efectivo esperado (ni en Caja ni en Inicio): cuenta el dinero por billetes y monedas y el sistema compara al cerrar. Quien sí lo tiene lo ve; si el esperado cambia mientras cuenta, el cierre se rechaza.

Las pruebas comprueban que un cajero no puede anular ni ajustar, que el de inventario sí ajusta, que un contador no vende, que un supervisor autoriza con su PIN y un cajero no, que el rol se lee de la base y no de la memoria, que un administrador desactivado pierde el permiso, y que la bitácora nota si alguien la cambia o borra.


## Primer administrador

No hay usuarios de fábrica. Con la tabla `usuarios` vacía, el inicio de sesión pide crear el administrador (`BD.CrearPrimerAdministrador`):

- la contraseña debe tener al menos 8 caracteres y ser distinta del nombre;
- el `INSERT … WHERE NOT EXISTS (SELECT 1 FROM usuarios)` es atómico: si dos cajas abren el programa a la vez, solo se crea un administrador y la otra recibe un aviso;
- los datos de ejemplo se cargan solo si se piden.
## Contraseñas

- Formato guardado: `pbkdf2$100000$<sal base64>$<hash base64>`, con una sal de 16 bytes y un hash de 32 bytes (`Rfc2898DeriveBytes` con SHA-256).
- La comparación usa el número de iteraciones guardado en cada hash, así que se pueden subir en el futuro sin invalidar las contraseñas existentes.
- La comparación del hash es de tiempo constante (recorre todos los bytes), para no dar pistas por el tiempo de respuesta.
- Un hash dañado o con base64 inválida se rechaza sin errores.
- Mínimo 8 caracteres.
- Toda contraseña que un administrador asigna a otra persona obliga a elegir una nueva al entrar (`cambiar_clave = 1`). Quien cambia su propia contraseña no tiene que volver a cambiarla.

## Bloqueo por intentos fallidos

- Cada contraseña incorrecta suma 1 a `usuarios.intentos_fallidos`.
- Al llegar a 5, `bloqueado_hasta` se fija en ahora + 5 minutos.
- Un inicio de sesión correcto pone el contador en cero.
- Un administrador puede quitar el bloqueo antes activando al usuario en **Usuarios**.

## Usuario propio de MySQL

Si la configuración usa `root` contra un servidor local (`localhost`, `127.0.0.1` o `::1`) y todavía no existe `pos_app`, el programa:

1. crea `pos_app` en los tres hosts locales con una contraseña aleatoria de 24 caracteres;
2. le da `SELECT, INSERT, UPDATE, DELETE, CREATE, ALTER, INDEX, REFERENCES` **solo** sobre la base del sistema (sin poder borrar la base, ver otras bases ni crear usuarios);
3. guarda en `config.ini` el usuario nuevo y su contraseña cifrada, y desde ese momento trabaja con él.

Si `pos_app` ya existe, no lo toca. Si algo falla, lo registra y sigue con la conexión que tenía.

## Configuración local

`%AppData%\SistemaVentaPcPlanet\config.ini` está fuera de la carpeta del programa y del repositorio. La contraseña de MySQL se cifra con DPAPI (`ProtectedData`, ámbito del usuario actual): copiar el archivo a otra computadora o a otro usuario no la revela.

## Lector con celular

- El servidor solo escucha mientras el lector está encendido.
- Usa HTTPS con un certificado propio generado en la computadora.
- La página y las rutas que reciben datos exigen `?k=<token>`. El token es aleatorio y se guarda en `config.ini`; sin él, el servidor responde 403.
- El cuerpo de una petición tiene un límite de 4 MB.
- El servidor solo entrega códigos a la pantalla abierta; no expone datos del sistema.

## Datos y errores

- **SQL:** todas las consultas usan parámetros. Los únicos textos que se concatenan son nombres de tablas y columnas escritos en el propio código, y el nombre de la base, que se valida con `^[A-Za-z0-9_]{1,60}$`.
- **Integridad:** ventas, anulaciones, ajustes, renombres de categorías y restauraciones van en transacciones. Cada venta lleva un identificador único (`ventas.uid`, índice único): si se reintenta el cobro, no se guarda dos veces. El stock se descuenta con una condición en el mismo `UPDATE` (`stock >= n`), así que nunca queda negativo, aunque dos cajas vendan a la vez.
- **Errores:** `BD.MensajeError` muestra solo mensajes pensados para el usuario. El detalle técnico va a `%AppData%\SistemaVentaPcPlanet\errores.log` (al pasar de 1 MB se guarda el anterior en `errores.log.anterior`).

## Recomendaciones para la instalación

- Ponga contraseña al usuario `root` de MySQL después de la primera ejecución (el programa ya no lo necesita).
- No abra el puerto de MySQL a internet. Para varias cajas, permítalo solo en la red local.
- Use cuentas de Windows sin permisos de administrador para los cajeros.
- Cree un usuario por persona y desactive los que ya no se usen; no comparta el usuario administrador.
- Guarde las copias de seguridad fuera de la computadora de la tienda (ver [Instalación](instalacion.md#copias-de-seguridad)). Un archivo `.respaldo` contiene todos los datos, incluidos los hashes de las contraseñas: guárdelo donde solo tenga acceso el dueño.

## Reportar un problema de seguridad

Escriba al autor por un canal privado (no en un issue público) con los pasos para reproducirlo.
