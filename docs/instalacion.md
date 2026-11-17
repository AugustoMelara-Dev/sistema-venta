# Instalación y configuración

Cómo poner en marcha el sistema en una tienda, configurarlo y resolver los problemas más comunes.
Para compilarlo desde el código, vea la [documentación técnica](arquitectura.md#compilar).

## Requisitos

| Componente | Versión |
| --- | --- |
| Windows | 10 u 11 |
| .NET Framework | 4.8.1 (ya viene en Windows 11; en Windows 10 se descarga de Microsoft) |
| Servidor de datos | MySQL 5.7 o superior, o MariaDB 10.3 o superior. Lo más simple es [XAMPP](https://www.apachefriends.org/). |
| Impresora de tickets (opcional) | Térmica de 58 u 80 mm compatible con ESC/POS (Epson, Xprinter, 3nStar, Bixolon…), o cualquier impresora de Windows |
| Lector de códigos (opcional) | Cualquier lector USB que funcione como teclado, o un celular con cámara |

## Instalación en una sola computadora

1. Instale XAMPP y, en su panel, presione **Start** en MySQL. Para que arranque solo con Windows, marque el servicio de MySQL en el panel de XAMPP.
2. Descargue el `.zip` de la última versión desde la página **Releases** del repositorio y descomprímalo en una carpeta fija, por ejemplo `C:\SistemaDeVenta`.
3. Abra `Proyecto Sistema de Venta.exe`.
4. La primera vez, el programa:
   - crea la base de datos `sistema_venta` con todas sus tablas;
   - carga categorías, productos y clientes de demostración, y los usuarios iniciales;
   - si entró como `root`, crea un usuario propio de MySQL (`pos_app`) con permisos solo sobre esa base y pasa a usarlo. Vea [Seguridad](seguridad.md#usuario-propio-de-mysql).
5. Entre con un usuario inicial y elija una contraseña nueva:

| Usuario | Contraseña inicial | Rol |
| --- | --- | --- |
| `admin` | `admin` | Administrador |
| `cajero` | `cajero` | Empleado |

6. En **Configuración**, escriba los datos del negocio y elija la impresora.
7. Borre o cambie los productos y clientes de demostración.

## Varias cajas con una sola base de datos

El sistema puede trabajar en varias computadoras contra el mismo servidor MySQL:

1. En la computadora que hará de servidor, configure MySQL para aceptar conexiones de la red local y cree un usuario con permisos sobre la base `sistema_venta`.
2. Abra el puerto de MySQL (3306 por omisión) en el firewall de esa computadora, solo para la red local.
3. En cada caja, en la pantalla de inicio de sesión (o en **Configuración → Cambiar conexión**), escriba la dirección del servidor, el puerto, el usuario y la contraseña, y presione **Probar conexión**.

Cada computadora guarda su propia configuración (impresora, conexión); los productos, clientes y ventas son compartidos.

> **Importante:** el control de caja maneja **un solo turno abierto por base de datos**. Si varias computadoras venden a la vez, todas registran en el mismo turno y el arqueo se hace una sola vez, sumando el efectivo de todos los cajones. Para llevar el efectivo de cada caja por separado, use una base distinta por caja (cambia `bd.nombre`), sabiendo que entonces el inventario tampoco se comparte.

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
| `negocio.nombre` | `PcPlanet` | Nombre del negocio (menú, ticket, título) |
| `negocio.direccion`, `negocio.telefono`, `negocio.ruc` | vacíos | Datos del encabezado del ticket |
| `ticket.mensaje` | `¡Gracias por su compra!` | Mensaje al pie del ticket |
| `negocio.moneda` | símbolo de Windows | Símbolo de moneda (por ejemplo `L`, `$`, `S/`) |
| `venta.impuesto` | `0` | Impuesto en % |
| `venta.descuento` | `15` | Descuento opcional en % |
| `impresora.nombre` | vacía | Impresora de tickets |
| `impresora.modo` | `ESCPOS` | `ESCPOS` (impresora de tickets) o `WINDOWS` (impresora normal de Windows) |
| `impresora.papel` | `80` | Ancho del papel: `58` u `80` mm |
| `impresora.cortar` | `1` | Cortar el papel al terminar |
| `impresora.cajon` | `0` | Abrir el cajón de dinero al cobrar |
| `escaner.puerto` | `8443` | Puerto del lector con celular |
| `escaner.token` | se genera solo | Clave que el celular necesita para enviar códigos |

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

Los datos están en MySQL, no en la carpeta del programa. Haga una copia con regularidad:

```bash
mysqldump -u root --routines --single-transaction sistema_venta > respaldo.sql
```

Para restaurarla en una base vacía:

```bash
mysql -u root sistema_venta < respaldo.sql
```

Con XAMPP, `mysqldump` y `mysql` están en `C:\xampp\mysql\bin\`. Guarde las copias fuera de la computadora de la tienda.

## Actualizar a una versión nueva

1. Haga una copia de seguridad de la base.
2. Cierre el programa en todas las cajas.
3. Reemplace los archivos de la carpeta del programa por los de la versión nueva.
4. Abra el programa. Al iniciar, actualiza la base sola: crea las tablas que falten y agrega columnas nuevas, sin borrar datos.

La configuración (`config.ini`) no se toca al actualizar.

## Solución de problemas

| Síntoma | Causa probable | Qué hacer |
| --- | --- | --- |
| Aparece **Configurar conexión** al abrir | MySQL está apagado o los datos de conexión no son correctos | Encienda MySQL en XAMPP. Si sigue, revise los datos con **Probar conexión**. |
| "No se pudo conectar con el servidor de datos" en plena venta | Se cortó la red o se apagó MySQL | Revise el servidor. La venta en curso no se guardó: vuelva a cobrarla cuando haya conexión. |
| "Ya existe un registro con ese código o ese código de barras" | Código o código de barras repetido | Use otro, o busque el producto que ya lo tiene. |
| "No se puede eliminar porque ya se usó en ventas u otros registros" | El registro tiene historial | Déjelo como está; en usuarios, use **Desactivar usuario**. |
| No imprime | Impresora apagada, sin papel o mal elegida | Revise la impresora y use **Imprimir prueba**. Si la térmica no responde, pruebe con **Impresora normal de Windows**. |
| El ticket sale cortado o desalineado | Ancho de papel incorrecto | Elija 58 u 80 mm según el rollo. |
| El celular no abre la página | Distinta red, firewall o red equivocada | Misma WiFi; permita el programa en el firewall; si la computadora tiene varias redes, elija la correcta en **Red**. |
| Mensaje "Ocurrió un problema inesperado" | Error no previsto | Revise `errores.log` en `%AppData%\SistemaVentaPcPlanet\`. |
