<div align="center">

# Sistema de Venta

**Punto de venta de escritorio para tiendas de Honduras.**<br>
Vende con lector de código de barras, factura con CAI del SAR y cuadra la caja al centavo.

[![Última versión](https://img.shields.io/github/v/release/AugustoMelara-Dev/sistema-venta-pos?label=versi%C3%B3n&color=0e7490)](https://github.com/AugustoMelara-Dev/sistema-venta-pos/releases/latest)
[![Licencia MIT](https://img.shields.io/badge/licencia-MIT-16a34a)](LICENSE)
[![Pruebas](https://img.shields.io/badge/pruebas-808%20en%20verde-16a34a)](docs/pruebas.md)
![Windows 10 y 11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6)
![.NET Framework 4.8.1](https://img.shields.io/badge/.NET%20Framework-4.8.1-512BD4)
![MySQL y MariaDB](https://img.shields.io/badge/MySQL%20%7C%20MariaDB-base%20de%20datos-4479A1)

[**Descargar**](https://github.com/AugustoMelara-Dev/sistema-venta-pos/releases/latest) · [Sitio](https://sistema-venta.up.railway.app) · [Manual de usuario](docs/manual-de-usuario.md) · [Instalación](docs/instalacion.md) · [Documentación técnica](docs/arquitectura.md) · [Contribuir](CONTRIBUTING.md)

![Panel de inicio del Sistema de Venta](docs/capturas/inicio.png)

</div>

## Por qué este sistema

- **Rápido en la caja.** Escanee, cobre con `F12` y el ticket sale en la impresora térmica con el logo del negocio. Todo se maneja con el teclado.
- **Facturas del SAR sin errores.** CAI con su rango, número de 16 dígitos sin huecos ni repetidos aunque cobren varias cajas, ISV 15 % y 18 %, exentos y exonerados, y libro de ventas en Excel.
- **La caja cuadra.** Un turno por caja, entradas y salidas de efectivo y cierre contando billetes y monedas, con sobrante o faltante.
- **Nada se pierde.** Cada cambio de stock queda en el kardex, una venta no se duplica aunque se corte la red y actualizar la versión no borra datos.
- **Seguro por diseño.** Permisos revisados en la base de datos, PIN de supervisor para descuentos y anulaciones, y una bitácora que delata cambios hechos a escondidas.
- **Probado de verdad.** 808 pruebas automáticas contra MySQL y MariaDB reales, y cada pantalla revisada en tres tamaños de monitor.

Hecho en **VB.NET** (WinForms, .NET Framework 4.8.1) con **MySQL o MariaDB**. Gratis y de código abierto.

## Documentación

| | |
| --- | --- |
| [Manual de usuario](docs/manual-de-usuario.md) | Cómo usar cada pantalla, paso a paso |
| [Instalación y configuración](docs/instalacion.md) | Instalar en la tienda, impresora, varias cajas, copias de seguridad, solución de problemas |
| [Documentación técnica](docs/arquitectura.md) | Estructura del código, flujos y cómo extenderlo |
| [Base de datos](docs/base-de-datos.md) | Diagrama, tablas y migraciones |
| [Seguridad](docs/seguridad.md) | Permisos, contraseñas y modelo de amenazas |
| [Facturación con CAI](docs/facturacion.md) | Facturas del SAR (Honduras): CAI, numeración, ISV 15/18 % y exentos |
| [Pruebas](docs/pruebas.md) | Las 808 pruebas automáticas y cómo correrlas |
| [Firma de código](docs/firma.md) | Política de firma y cómo se firma gratis con SignPath Foundation |
| [Cambios](CHANGELOG.md) | Qué cambió en cada versión |

## Capturas

| Ventas con lector de código de barras | Caja: turno, movimientos y efectivo esperado |
| --- | --- |
| ![Ventas](docs/capturas/ventas.png) | ![Caja](docs/capturas/caja.png) |
| **Inventario con filtros y movimientos** | **Historial de ventas con anulación** |
| ![Inventario](docs/capturas/inventario.png) | ![Historial de ventas](docs/capturas/historial.png) |
| **Configuración: el logo sale en todos los comprobantes** | **Productos con costo, margen y stock** |
| ![Configuración con el logo del negocio](docs/capturas/configuracion.png) | ![Productos](docs/capturas/productos.png) |
| **Facturación con CAI del SAR** | **Ticket de 80 mm con el logo del negocio** |
| ![Facturación con CAI](docs/capturas/facturacion.png) | ![Ticket de 80 mm con el logo del negocio](docs/capturas/ticket-con-logo.png) |

> Las capturas usan los datos de demostración que trae el programa (productos y clientes ficticios).

## Funciones

| Módulo | Qué hace |
| --- | --- |
| **Inicio** | Panel con lo vendido hoy (y comparación con ayer), tickets, ticket promedio, estado de la caja, gráfico de los últimos 7 días, productos por agotarse, más vendidos del mes y últimas ventas. |
| **Ventas** | Carrito con lector USB, cámara del celular o búsqueda por nombre. Descuento, impuesto, **formas de pago (efectivo, tarjeta, transferencia, o varias a la vez)**, **ventas en espera**, cálculo de cambio, ticket térmico (ESC/POS o Windows) y apertura de cajón. Valida stock al agregar y al cobrar. |
| **Caja** | **Varias cajas a la vez**, cada una con su turno. Apertura con fondo inicial, **entradas y salidas de efectivo**, efectivo esperado en tiempo real, **cierre con conteo por billetes y monedas** (sobrante/faltante, fondo para el turno siguiente y retiro) y corte de caja impreso. Historial de turnos con reimpresión. |
| **Productos** | Alta, edición y baja; código de barras; etiquetas con código de barras; tipo de impuesto (ISV 15 %, 18 % o exento). |
| **Inventario** | Existencias con filtros (con stock, bajo mínimo, agotados), valor del inventario, **entrada de mercadería**, **ajuste por conteo físico** y **movimientos** (kardex) por producto. |
| **Clientes / Categorías** | Mantenimiento de clientes y categorías. |
| **Historial de ventas** | Ventas por rango de fechas con detalle, totales por forma de pago, reimpresión, exportación a Excel (CSV), **devoluciones parciales** (vuelven al stock o salen dañadas; el efectivo sale de la caja) y **anulación de ventas** (devuelve el stock y queda registrada). |
| **Facturación** | **Facturas y notas de crédito con CAI del SAR (Honduras)**, cada una con su rango: número de 16 dígitos sin saltos ni repetidos aunque cobren varias cajas, desglose de ISV 15 % y 18 %, importe exento y exonerado (clientes exentos), total en letras, avisos de CAI por vencer o por agotarse y **libro de ventas en Excel** (libro, resumen del ISV por mes y control de numeración). |
| **Usuarios** | Roles **Administrador, Supervisor, Cajero, Inventario y Contador** con permisos que se pueden cambiar; **PIN de autorización** para supervisores; claves cifradas con PBKDF2 y cambio de clave obligatorio en el primer ingreso. Cada rol ve solo lo que puede usar. |
| **Configuración** | Datos del negocio, **logo**, moneda, impuesto, descuento, impresora de tickets, papel de 58/80 mm, conexión MySQL y lector con celular. |
| **Comprobantes y PDF** | El **logo del negocio** sale en tickets, facturas con CAI, notas de crédito, cortes de caja, cotizaciones, apartados y pre-cuentas (térmicas de 58 y 80 mm o impresora normal). Cualquier comprobante se guarda en **PDF** desde la vista previa, ordenado en `Documentos\Sistema de Venta\<tipo>\<año>-<mes>\` y sin pisar uno anterior. |

## Seguridad

- **Permisos revisados en la base de datos, no solo en pantalla.** Antes de vender, anular, devolver, ajustar stock, cambiar productos, categorías, usuarios o configuración, el sistema vuelve a leer el rol del usuario y sus permisos en MySQL. Un botón oculto no se puede "saltar", y a quien le quitan un permiso o lo desactivan lo pierde en ese momento.
- **Autorización con PIN.** Un cajero no da descuentos, ni saca efectivo, ni anula, ni devuelve por su cuenta: un supervisor lo autoriza en esa caja con su usuario y su PIN, y queda anotado.
- **Bitácora encadenada.** Cada anotación lleva la huella de la anterior: si alguien cambia o borra anotaciones directo en la base, el sistema lo detecta.
- **El stock nunca cambia sin rastro.** Si un administrador edita el stock de un producto, la diferencia queda en el kardex como "Ajuste".
- **Sin usuario `root`.** Si la primera vez el programa se conecta como `root` a un MySQL local, crea el usuario `pos_app` con una clave aleatoria y permisos solo sobre la base del sistema (no puede borrar la base, ver otras bases ni crear usuarios), y desde ese momento trabaja con él. La clave se guarda cifrada con DPAPI para el usuario de Windows.
- **Bloqueo por intentos fallidos.** Tras 5 contraseñas incorrectas seguidas, el usuario queda bloqueado 5 minutos (un administrador puede desbloquearlo antes activándolo en Usuarios).
- **Contraseñas** cifradas con PBKDF2-SHA256 (100 000 iteraciones y sal aleatoria), mínimo 8 caracteres. Los usuarios que crea un administrador eligen su propia clave en el primer ingreso.
- **Conexión cifrada.** Con varias cajas en red, la conexión con MySQL usa TLS si el servidor lo permite (`bd.cifrado = requerido` para exigirlo).
- **Sin claves de fábrica.** No hay usuarios de demostración: el primer administrador se crea en el primer uso.
- **Ventas a prueba de cortes.** Una venta no se guarda dos veces aunque se pulse Cobrar otra vez, y dos cajas a la vez nunca venden más stock del que hay.

| Acción | Cajero | Supervisor | Inventario | Contador | Administrador |
| --- | :---: | :---: | :---: | :---: | :---: |
| Vender, abrir y cerrar caja | ✓ | ✓ | ✓ | | ✓ |
| Descuentos y salidas de efectivo | con PIN de un supervisor | ✓ | | | ✓ |
| Anular ventas y devolver | | ✓ | | | ✓ |
| Productos, categorías y ajustes de stock | | | ✓ | | ✓ |
| Historial de ventas | | ✓ | | ✓ | ✓ |
| Facturación y libro de ventas | | | | ✓ | ✓ |
| Usuarios, permisos, configuración y copias | | | | | ✓ |

Los permisos de cada rol se cambian en **Usuarios → Permisos por rol**.

> Como es un programa de escritorio que se conecta directo a MySQL, quien tenga acceso de administrador a Windows y a MySQL siempre podrá cambiar los datos. Estas medidas protegen contra errores y abusos desde el propio programa.

## Accesibilidad y pantallas de alta resolución

- **Nítido a cualquier escala de Windows** (100 %, 125 %, 150 %…): el programa declara escalado por monitor (`PerMonitorV2`) y todas las pantallas se escalan según los ppp del monitor.
- **Lectores de pantalla** (Narrador, NVDA): cada campo y tabla toma el nombre de su etiqueta, el botón elegido se anuncia como "Seleccionado" o "Pantalla actual" y el gráfico de ventas tiene una descripción con el monto de cada día.
- **Teclado**: anillo de foco visible en todos los botones (también en el menú oscuro), orden de tabulación de arriba hacia abajo y atajos de teclado en Ventas.
- **Contraste**: textos secundarios y verdes con al menos 4,5:1 (WCAG AA). El estado del stock también se escribe ("Agotado", "Bajo mínimo"), no solo se colorea.
- **Revisado en tres tamaños**: las pruebas abren cada pantalla y diálogo a 1024x768, 1366x768 y 1920x1080 (al 125 %) y buscan textos cortados, controles encimados, campos sin nombre, Tab fuera de orden y bajo contraste. Cada pantalla abre en menos de 300 ms.
- **Alto contraste de Windows**: el programa usa los colores del sistema y marca la opción elegida con "✓". Para probarlo sin cambiar Windows: variable de entorno `SISTEMAVENTA_ALTO_CONTRASTE=1`.

<details>
<summary>Ver la pantalla de Ventas en modo de alto contraste</summary>

![Ventas en alto contraste](docs/capturas/alto-contraste.png)

</details>

### Atajos en Ventas

| Tecla | Acción |
| --- | --- |
| `F2` | Buscar producto por nombre |
| `F3` | Ir al cliente |
| `F4` | Activar/quitar descuento |
| `F5` / `F6` / `F7` | Pagar en efectivo / tarjeta / transferencia |
| `F12` | Cobrar |
| `Supr` | Quitar el producto seleccionado |

## Requisitos

- Windows 10 u 11.
- [.NET Framework 4.8.1](https://dotnet.microsoft.com/download/dotnet-framework/net481) (ya viene en Windows 11).
- MariaDB 10.3+ (lo más fácil: [XAMPP](https://www.apachefriends.org/)) o MySQL 5.7+, incluidos MySQL 8.0 y 8.4.
- Para compilar: Visual Studio 2022 o posterior con la carga de trabajo **Desarrollo de escritorio de .NET** (incluye el SDK de .NET que usa el proyecto de pruebas).

## Descargar y probar

1. Descargue el instalador `SistemaDeVenta-Setup-x.y.z.exe` de la última versión en **[Releases](https://github.com/AugustoMelara-Dev/sistema-venta-pos/releases)** y ábralo (se puede instalar sin permisos de administrador).
2. Encienda MySQL (en XAMPP, botón **Start** de MySQL).
3. Abra **Sistema de Venta** desde el menú Inicio. El programa **crea la base `sistema_venta` y sus tablas** automáticamente.
   Si MySQL no usa `root` sin clave en `localhost:3306`, el inicio de sesión muestra el botón **Configurar conexión** (solo aparece cuando no hay conexión). Con el sistema funcionando, un administrador la cambia en **Configuración → Cambiar conexión**.
4. La primera vez aparece **Primer uso**: elija el nombre y la contraseña (mínimo 8 caracteres) del administrador. Marque **Cargar productos y clientes de ejemplo** si quiere probar con datos de demostración.
5. Entre con ese usuario. Los empleados se crean después en **Usuarios**.

Las versiones nuevas se instalan desde el mismo programa: **F1 → Buscar actualizaciones…** baja el instalador de GitHub, comprueba su suma SHA-256 e instala sin perder datos ni configuración. Qué se conecta a internet y cómo apagarlo: [política de privacidad](docs/privacidad.txt).

## Compilar desde el código

Abra `Proyecto Sistema de Venta.sln` en Visual Studio y presione **F5**. Los paquetes NuGet (MySqlConnector y ZXing.Net) se descargan solos.

La configuración local (servidor MySQL, impresora, datos del negocio) se guarda en `%AppData%\SistemaVentaPcPlanet\config.ini`, no en el repositorio.

### Compilar desde la línea de comandos

```bash
nuget restore "Proyecto Sistema de Venta.sln"
msbuild "Proyecto Sistema de Venta.sln" /p:Configuration=Release
```

El programa queda en `Proyecto Sistema de Venta/bin/Release/`. El flujo de GitHub Actions (`.github/workflows/build.yml`) hace la misma compilación y corre las pruebas en cada `push` a `main`. El instalador se arma con Inno Setup (`installer/SistemaDeVenta.iss`); al subir una etiqueta `v*`, `release.yml` lo arma y lo deja en un borrador de Releases (vea [Instalador y versiones](docs/arquitectura.md#instalador-y-versiones)).

### Pruebas automáticas

El proyecto `Pruebas/` (MSTest) tiene 808 pruebas:

| Qué se prueba | Ejemplos |
| --- | --- |
| **Totales de la venta** | descuento antes del impuesto, redondeo comercial (0.225 → 0.23), cambio nunca negativo, porcentajes inválidos, ISV 15/18 % y exento con descuento repartido, total en letras |
| **Contraseñas** | la clave correcta entra, la sal hace cada hash distinto, un hash dañado se rechaza sin error |
| **Ticket** | ningún renglón pasa del ancho del papel (58 y 80 mm), número de factura, total y cambio |
| **Caja** | efectivo esperado = fondo + ventas en efectivo + entradas − salidas |
| **MySQL** | la venta descuenta stock y anota el kardex, sin stock no se guarda nada, anular devuelve el stock, un empleado no puede anular ni ajustar, el rol se lee de la base |
| **Concurrencia** | varias cajas venden el último artículo a la vez y solo una lo logra; muchas ventas a la vez dejan el stock igual al kardex; cerrar la caja mientras se vende deja un corte que cuadra; varias computadoras abren la caja a la vez y solo se abre un turno |
| **Ventas y caja** | cobrar dos veces la misma venta no la duplica; anular tras el cierre no cambia el corte y devuelve el efectivo en el turno abierto |
| **Roles, cajas y devoluciones** | un cajero no ajusta stock ni anula, un supervisor autoriza con su PIN, la bitácora encadenada nota cambios y borrados, cada caja tiene su turno, las devoluciones parciales devuelven stock y efectivo y emiten nota de crédito con su propio rango |
| **Excel** | el libro de ventas .xlsx tiene sus hojas, números y fechas reales y no ejecuta fórmulas |
| **Actualización** | solo se baja de GitHub por https, se lee la versión y el instalador de la respuesta, no se ofrecen borradores y la suma SHA-256 se comprueba |
| **Facturación** | números seguidos sin huecos con 12 cajas a la vez, una venta fallida no gasta número, CAI vencido o agotado rechaza la venta, anular marca la factura, restaurar una copia vieja no repite números, la factura cabe en 58 mm |
| **Copias** | copiar y restaurar deja los datos iguales; un archivo ajeno se rechaza; se conservan solo las últimas N |
| **Cálculos y textos** | redondeo de .005, bases con ISV incluido, cantidades y básculas, montos en letras, textos de la interfaz con usted |
| **Comprobantes** | el logo sale en tickets, facturas, notas de crédito, cortes, cotizaciones y apartados; los PDF se guardan ordenados sin pisar otros |
| **Pantallas** | cada pantalla y diálogo se abre fuera de la vista en 1024x768, 1366x768 y 1920x1080 y se revisa que no haya textos cortados, controles encimados ni campos sin nombre; se mide cuánto tarda en abrir |

```bash
dotnet test Pruebas/Pruebas.vbproj
```

Las pruebas de MySQL crean una base temporal `sistema_venta_pruebas` y la borran al terminar; no tocan la base real ni `config.ini`. Por omisión se conectan a `localhost:3306` como `root` sin clave (XAMPP); se puede cambiar con las variables `SISTEMAVENTA_PRUEBAS_SERVIDOR`, `_PUERTO`, `_USUARIO` y `_CLAVE`. Si no hay MySQL, esas pruebas quedan como omitidas, salvo con `SISTEMAVENTA_PRUEBAS_EXIGIR=1` (así corre GitHub Actions, con un MySQL 8.0 real): entonces fallan.

## Flujo de trabajo diario

1. **Caja → Abrir caja** con el efectivo del cajón (si se olvida, el sistema lo pide al primer cobro).
2. Vender en **Ventas**; elegir la forma de pago y cobrar con `F12`.
3. Registrar en **Caja** las entradas o salidas de efectivo que no son ventas.
4. Al terminar el día: **Caja → Cerrar caja y contar dinero**. El sistema calcula sobrante o faltante e imprime el corte.

## Estructura del código

```
Proyecto Sistema de Venta/
├─ Datos/            Acceso a MySQL (BD), esquema SQL, ventas, caja, inventario, seguridad y configuración
├─ Impresion/        Armado e impresión de tickets (ESC/POS y Windows), códigos de barras
├─ Escaner/          Servidor local para usar la cámara del celular como lector
├─ Datos/Totales.vb  Cálculo de subtotal, descuento, impuesto por tipo, cambio y montos en letras
├─ Datos/Fiscal.vb   Facturación fiscal: CAI, numeración, emisión y la interfaz para otros países
├─ Pantalla*.vb      Pantallas armadas por código (Inicio, Caja, Inventario, Copias, Facturación)
├─ Ui.vb, Tema.vb    Estilo visual común (colores, botones, tarjetas, tablas, iconos, diálogos)
├─ Login.vb          Inicio de sesión (prepara la base y pide cambiar la clave si hace falta)
├─ VentanaPrincipal.vb  Menú lateral y contenedor de pantallas
├─ PuntoDeVenta.vb   Pantalla de ventas (carrito, pago, ticket)
└─ *.vb              Productos, Clientes, Categorías, Usuarios, Configuración, Historial…
```

La base de datos se actualiza sola: al iniciar, `BD.AsegurarEsquema` crea las tablas que falten y agrega columnas nuevas a bases de versiones anteriores, sin borrar datos.

## Contribuir

Los reportes de errores, ideas y pull requests son bienvenidos. Lea [CONTRIBUTING.md](CONTRIBUTING.md) para preparar el entorno y las reglas del código (cada arreglo llega con su prueba). Los problemas de seguridad se reportan en privado: vea [SECURITY.md](SECURITY.md). Este proyecto sigue un [código de conducta](CODE_OF_CONDUCT.md).

## Licencia

Código abierto con licencia MIT. Copyright (c) 2026 Augusto Melara. Vea [LICENSE](LICENSE).
