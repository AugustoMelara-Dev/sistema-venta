# Documentación técnica

Cómo está construido el sistema, cómo fluyen los datos y cómo extenderlo.
El modelo de datos está en [Base de datos](base-de-datos.md) y las medidas de protección en [Seguridad](seguridad.md).

## Tecnologías

| Pieza | Tecnología |
| --- | --- |
| Lenguaje | Visual Basic .NET, con `Option Strict On` en todo el proyecto |
| Interfaz | Windows Forms, .NET Framework 4.8.1, escalado `PerMonitorV2` |
| Base de datos | MariaDB 10.3+ o MySQL 5.7+ (probado en MariaDB 10.4 y 11.4 y MySQL 8.0 y 8.4) con [`MySqlConnector`](https://mysqlconnector.net/) 2.6 (ADO.NET) |
| Códigos de barras y QR | `ZXing.Net` (etiquetas, QR del lector con celular, lectura de imágenes) |
| Impresión | ESC/POS directo por la cola de Windows (`winspool`), o `PrintDocument` |
| Pruebas | MSTest en un proyecto SDK (`Pruebas/`) que apunta a `net481` |
| Integración continua | GitHub Actions en `windows-latest` |

No hay ORM ni capa de servicios: es una aplicación de escritorio de dos capas que se conecta directamente a MySQL.

## Vista general

```mermaid
flowchart LR
    subgraph App["Programa (WinForms)"]
        UI["Pantallas<br/>PuntoDeVenta, PantallaCaja,<br/>PantallaInventario, Productos…"]
        Tema["Tema + Ui<br/>(estilo y diálogos comunes)"]
        Datos["Datos<br/>BD, Ventas, Caja, Inventario,<br/>Seguridad, Totales, AppConfig"]
        Impr["Impresion<br/>Ticket, RawPrinterHelper"]
        Esc["Escaner<br/>ServidorEscaner, LectorCodigos"]
    end
    UI --> Tema
    UI --> Datos
    UI --> Impr
    Esc --> UI
    Datos --> MySQL[("MySQL / MariaDB")]
    Datos --> INI["config.ini<br/>%AppData%"]
    Impr --> Printer["Impresora de tickets"]
    Cel["Celular<br/>(navegador)"] -- "HTTPS, red local" --> Esc
```

## Estructura del código

```
Proyecto Sistema de Venta.sln
├─ Proyecto Sistema de Venta/       Programa
│  ├─ Datos/
│  │  ├─ BD.vb                      Conexión, consultas parametrizadas, creación y migración del esquema,
│  │  │                             usuario propio de MySQL, mensajes de error y registro
│  │  ├─ AppConfig.vb               Lectura y escritura de config.ini (clave de MySQL cifrada con DPAPI)
│  │  ├─ Ventas.vb                  Guardar, anular y cargar ventas; kardex
│  │  ├─ Caja.vb                    Turnos, movimientos de efectivo, resumen y corte
│  │  ├─ Inventario.vb              Entradas, ajustes y guardado de productos con rastro en el kardex
│  │  ├─ Seguridad.vb               Hash de contraseñas y comprobación del rol en la base
│  │  ├─ Respaldo.vb                Copias de seguridad: crear, restaurar, conservar las últimas N
│  │  ├─ Totales.vb                 Cálculo de subtotal, descuento, impuesto por tipo y cambio; montos en letras
│  │  ├─ Fiscal.vb                  Facturación fiscal: ajustes, CAI, emisión, anulación e IProveedorFiscal
│  │  ├─ Comandas.vb                Restaurante: mesas, cuentas abiertas, lo que se manda a la cocina y al bar
│  │  ├─ Pdf.vb                     Reportes en PDF sin bibliotecas (tablas paginadas, Helvetica, Windows-1252)
│  │  ├─ Actualizaciones.vb         Busca la última versión en GitHub Releases, baja el instalador y comprueba su SHA-256
│  │  ├─ esquema.sql                Tablas (recurso incrustado)
│  │  └─ datos_iniciales.sql        Datos de demostración (recurso incrustado)
│  ├─ Impresion/Ticket.vb           Armado del ticket, ESC/POS, vista previa, etiquetas y códigos
│  ├─ rawprinterhelper.vb           Envío de bytes crudos a la impresora
│  ├─ Escaner/
│  │  ├─ ServidorEscaner.vb         Servidor HTTPS mínimo para el celular
│  │  ├─ LectorCodigos.vb           Reparte cada código a la pantalla abierta
│  │  └─ pagina.html                Página que abre el celular (recurso incrustado)
│  ├─ Tema.vb                       Colores, botones redondeados, tarjetas, tablas, foco, alto contraste
│  ├─ Ui.vb                         Fábrica de controles y diálogos (confirmar, pedir monto, clave nueva, buscador)
│  ├─ Util.vb                       Avisos, confirmaciones, números, siguiente código libre
│  ├─ Login.vb                      Prepara la base y valida el usuario
│  ├─ VentanaPrincipal.vb           Menú lateral, área de trabajo y barra de estado
│  ├─ PuntoDeVenta.vb               Ventas
│  ├─ PantallaInicio/Caja/Inventario/Respaldos/Fiscal/Mesas.vb   Pantallas armadas por código (sin diseñador)
│  └─ Productos, Clientes, Categorias, Usuarios, ReporteVentas, Configuracion, LectorCelular, SelectorProducto
├─ Pruebas/                         MSTest (229 pruebas)
├─ installer/SistemaDeVenta.iss     Instalador (Inno Setup 6)
├─ installer/publicar.ps1          Arma el instalador y lo sube como borrador al repositorio de descargas
└─ .github/workflows/
   ├─ build.yml                     Compila y prueba en MariaDB 10.4 y 11.4 y MySQL 8.0 y 8.4 en cada push a main
   └─ release.yml                   Al subir una etiqueta v*: prueba, arma el instalador y lo deja en un borrador del repositorio de descargas
```

## Arranque

1. `Login` abre y llama a `BD.AsegurarEsquema()`:
   - valida que `bd.nombre` solo tenga letras, números y `_`;
   - `CREATE DATABASE IF NOT EXISTS` en `utf8mb4`;
   - ejecuta `esquema.sql` (todas las sentencias son `IF NOT EXISTS`);
   - `Migrar` agrega columnas nuevas a bases de versiones anteriores, consultando `information_schema` (funciona igual en MySQL y MariaDB);
   - si no hay usuarios, `Login` pide crear el primer administrador (`Ui.PedirPrimerAdministrador` → `BD.CrearPrimerAdministrador`) y, si se pide, carga `datos_iniciales.sql`.
2. Si la conexión es como `root` a un servidor local, `BD.UsarUsuarioPropio()` crea `pos_app` y cambia la configuración para usarlo. Un fallo aquí se registra y no impide entrar.
3. Si no hay conexión, se muestra **Configurar conexión**, que abre `Configuracion` en modo `SoloConexion`.
4. Con usuario y clave válidos, se abre `VentanaPrincipal`, que en segundo plano llama a `Respaldo.CopiaDiariaSiToca` (copia automática si la última tiene más de 20 horas).

## Navegación

`VentanaPrincipal.Abrir(boton, pantalla)` hospeda cada pantalla como un `Form` con `TopLevel = False` acoplado al panel central. Al cambiar de pantalla se libera la anterior, así que cada pantalla vuelve a leer sus datos al abrirse. Los botones de Administración se ocultan a los empleados y, además, cada uno vuelve a comprobar el rol antes de abrir su pantalla.

## Flujos principales

### Venta

```mermaid
sequenceDiagram
    participant U as Cajero
    participant P as PuntoDeVenta
    participant T as TotalesVenta
    participant V as Ventas.Guardar
    participant DB as MySQL
    participant I as ImpresorTicket
    U->>P: Escanea o escribe un código
    P->>DB: Busca el producto (código o código de barras)
    P->>P: Agrega al carrito (suma si ya estaba) y valida stock
    P->>T: Calcular(subtotal, descuento %, impuesto %)
    U->>P: F12 Cobrar
    P->>V: Guardar(ticket con uid, cliente)
    V->>DB: ¿Ya hay una venta con ese uid? → la devuelve (YaExistia)
    V->>DB: BEGIN
    loop por cada línea
        V->>DB: UPDATE productos SET stock = stock - n WHERE stock >= n
        Note right of V: 0 filas → error "Ya no hay suficiente stock" y ROLLBACK
    end
    V->>DB: INSERT ventas + detalle_venta + movimientos_inventario ("Venta")
    opt Facturación con CAI
        V->>DB: SELECT … FROM fiscal_autorizaciones FOR UPDATE, siguiente + 1
        V->>DB: INSERT fiscal_documentos
    end
    V->>DB: COMMIT
    P->>I: Imprimir (ESC/POS o Windows) y abrir cajón
```

El descuento de stock usa una condición (`stock >= n`) en el mismo `UPDATE`: dos cajas que venden el último producto a la vez no pueden dejar el stock en negativo.

**Venta idempotente.** `PuntoDeVenta` genera un `uid` (GUID) por carrito y lo renueva solo al limpiar la venta. Si el cobro falla al confirmar (por ejemplo, se corta la red después del `COMMIT`), el cajero vuelve a cobrar con el mismo `uid`: `Ventas.Guardar` encuentra la venta existente y la devuelve con `YaExistia = True`. Si dos intentos llegan a la vez, el índice único `ux_ventas_uid` hace fallar el segundo `INSERT` (error 1062), se deshace su transacción y se devuelve la venta del primero.

**Factura con CAI.** Si la facturación está activa, `Fiscal.EmitirEn` corre dentro de la misma transacción: comprueba que las tasas del ticket sean las de la tabla `ajustes`, bloquea la autorización vigente de la caja y toma su número. Si algo falla, el `ROLLBACK` devuelve también el número. Ver [Facturación](facturacion.md#cómo-funciona-por-dentro).

### Anulación

`Ventas.Anular` (solo administradores) bloquea la venta (`SELECT … FOR UPDATE`), la marca `Anulada` con usuario, fecha, motivo y `anulada_turno_id` (el turno abierto en ese momento), devuelve el stock de cada línea, deja un movimiento "Anulación" en el kardex y marca como `Anulada` su factura con CAI si la tiene, todo en una transacción.

- **Mismo turno:** la venta deja de contar en los totales y en el efectivo esperado de ese turno.
- **Turno ya cerrado:** el corte de ese turno no cambia (`Caja.Resumen` solo descuenta las anuladas cuyo `anulada_turno_id` es el mismo turno). Si se pagó en efectivo, se exige una caja abierta y se registra una **Salida** "Devolución factura NNNNNN" en el turno abierto. Con tarjeta o transferencia no se mueve efectivo.

### Caja

```mermaid
stateDiagram-v2
    [*] --> Cerrada
    Cerrada --> Abierta: Abrir(fondo inicial)
    Abierta --> Abierta: Venta en efectivo / Entrada / Salida
    Abierta --> Cerrada: Cerrar(efectivo contado) → diferencia
```

- Solo hay un turno abierto por base de datos (`turnos_caja.cerrado IS NULL`). `Caja.Abrir` revisa y crea el turno bajo un candado con nombre (`GET_LOCK`), así que dos computadoras no pueden abrir dos turnos.
- **Bloqueo del turno.** Vender, anular y registrar entradas o salidas leen el turno abierto **dentro** de su transacción con `LOCK IN SHARE MODE` (`Caja.TurnoAbiertoEn`): no se estorban entre sí. `Caja.Cerrar` lo toma con `FOR UPDATE` en `READ COMMITTED`, calcula el resumen y cierra en la misma transacción. Así el cierre espera a las ventas en curso, ninguna venta entra en un turno a medio cerrar y el efectivo esperado guardado siempre es la suma de las ventas del turno.
- Cada venta guarda el `turno_id` del turno abierto.
- `Caja.Resumen` calcula: efectivo esperado = fondo inicial + ventas en efectivo + entradas − salidas, sin las ventas anuladas dentro del mismo turno.
- Al cerrar, `PantallaCaja` hace en segundo plano una copia de seguridad (`Respaldo.CrearEnCarpeta("cierre-caja")`).
- `Caja.Cerrar` guarda el esperado, el contado y la diferencia. `Caja.ComponerCorte` arma el texto que se imprime.

### Inventario

Todo cambio de stock pasa por un único lugar que también escribe el kardex (`movimientos_inventario`):

| Origen | Tipo en el kardex | Quién |
| --- | --- | --- |
| Venta | `Venta` | Cualquiera |
| Anulación de venta | `Anulación` | Administrador |
| Entrada de mercadería | `Entrada` | Cualquiera |
| Ajuste por conteo | `Ajuste` | Administrador |
| Cambio de stock al editar un producto | `Ajuste` | Administrador |

`Inventario.Mover` rechaza cantidades en cero y cualquier cambio que deje el stock en negativo.

### Totales

`TotalesVenta.Calcular` aplica: subtotal → descuento → impuesto sobre lo que queda → total. Las líneas se agrupan por tipo de impuesto (`Impuestos.General`, `Especial`, `Exento`); el descuento se reparte en proporción (el último tipo se queda con los centavos del redondeo) y el impuesto se calcula por tipo, redondeando cada paso con `MidpointRounding.AwayFromZero` (0,225 → 0,23). `Math.Round` sin esa opción usa redondeo bancario (0,225 → 0,22), que no coincide con una calculadora. `Cambio` nunca devuelve un número negativo.

## Impresión

- `ImpresorTicket.Componer` arma el ticket como renglones de ancho fijo: 32 caracteres en 58 mm y 48 en 80 mm. Las pruebas comprueban que ningún renglón se pase.
- **Modo `ESCPOS`:** `BytesEscPos` convierte los renglones a comandos ESC/POS (doble tamaño, código de barras CODE128, corte, cajón) y `RawPrinterHelper` los envía a la cola de Windows sin pasar por el controlador.
- **Modo `WINDOWS`:** `CrearImagen` dibuja el ticket y lo imprime con `PrintDocument`. Sirve para cualquier impresora y para "Microsoft Print to PDF".
- `VistaPrevia` muestra la misma imagen en pantalla.

## Lector con celular

```mermaid
sequenceDiagram
    participant C as Celular
    participant S as ServidorEscaner (HTTPS :8443)
    participant L as LectorCodigos
    participant P as Pantalla abierta
    C->>S: GET /?k=token (página con la cámara)
    loop cada lectura
        C->>S: POST /api/codigo?k=token
        S->>L: Procesar(código)
        L->>P: BeginInvoke → agrega a Ventas o llena el código de barras
    end
```

- El servidor es un `TcpListener` con `SslStream`. El certificado se genera la primera vez (por eso el aviso en el celular): los navegadores solo dan acceso a la cámara en páginas seguras.
- Todas las rutas que reciben datos exigen el token de `config.ini` (`?k=`); sin él responden 403.
- El cuerpo de una petición tiene un límite de 4 MB.
- `/api/imagen` recibe una foto y la decodifica con ZXing, para celulares sin lector en vivo.
- `LectorCodigos` entrega cada código en el hilo de la interfaz a la pantalla registrada (Ventas o Productos).

## Interfaz

- **`Tema.Aplicar(form)`** recorre los controles y les da el acabado común: botones redondeados pintados a mano con anillo de foco para teclado, tarjetas con borde suave, tablas sin rejilla vertical, mensaje de tabla vacía, barra de acento en la fila elegida, columnas que se ajustan a su contenido e ícono de la aplicación. También pone a cada campo el nombre de su etiqueta para los lectores de pantalla.
- **Alto contraste:** si Windows lo usa (o con `SISTEMAVENTA_ALTO_CONTRASTE=1`), se usan los colores del sistema y la opción elegida se marca con "✓".
- **`Ui`** crea controles con el estilo del sistema y los diálogos comunes: `Confirmar` (botones con el nombre de la acción, rojo y sin Enter en lo irreversible), `PedirMonto`, `PedirClaveNueva` y `Buscador` (caja que filtra una tabla).
- **Escala:** el manifiesto declara `PerMonitorV2`. Las medidas en código se escriben a 96 ppp y Windows Forms las escala.
- **Errores:** las pantallas muestran `BD.MensajeError(ex)`, que traduce errores conocidos (código repetido, registro en uso, sin conexión) y nunca muestra texto técnico. El detalle va a `errores.log` con `BD.Registrar`.

## Convenciones

- **Siempre consultas parametrizadas** (`BD.Consultar(sql, "@p", valor, …)`). Solo se concatenan nombres de tablas o columnas que vienen del propio código, nunca del usuario.
- **Toda operación de varias filas va en una transacción** (`BD.Abrir` + `BeginTransaction` + `BD.EjecutarEn`).
- **Las acciones de administrador llaman a `Seguridad.ExigirAdministrador`** en la capa de datos, no solo ocultan el botón.
- **Dinero en `Decimal`**, nunca `Double`.
- **Textos de la interfaz en español, tratando de usted**, sin términos técnicos.
- Los comentarios de documentación (`'''`) explican el porqué, no el qué.

## Compilar

Con Visual Studio 2022 o posterior (carga de trabajo **Desarrollo de escritorio de .NET**): abra `Proyecto Sistema de Venta.sln` y presione F5. Los paquetes NuGet se restauran solos.

Desde la línea de comandos:

```bash
nuget restore "Proyecto Sistema de Venta.sln"
msbuild "Proyecto Sistema de Venta.sln" /p:Configuration=Release
dotnet test Pruebas/Pruebas.vbproj -c Release --no-build
```

El programa queda en `Proyecto Sistema de Venta/bin/Release/`. Cierre el programa antes de compilar: si está abierto, la copia del `.exe` falla.

### Instalador y versiones

Con [Inno Setup 6](https://jrsoftware.org/isinfo.php) instalado:

```bash
ISCC.exe installer\SistemaDeVenta.iss
```

Queda `installer/Output/SistemaDeVenta-Setup-x.y.z.exe`; la versión sale de `AssemblyVersion` (`My Project/AssemblyInfo.vb`). El `AppId` del script no se cambia nunca: así Windows reconoce que es el mismo programa al actualizar.

Para sacar una versión:

1. Suba `AssemblyVersion` y `AssemblyFileVersion` (por ejemplo a `1.3.0.0`) y pase lo de **[Sin publicar]** del `CHANGELOG.md` a `## [1.3.0] — fecha`.
2. Corra las pruebas y, en PowerShell, `.\installer\publicar.ps1 -Publicar`. El guion compila en una carpeta temporal, arma el instalador y su `.sha256` y los deja en un **borrador** de la versión en el repositorio de descargas, con las notas de esa sección del CHANGELOG. Sin `-Publicar` solo arma el instalador.
3. Revise el borrador en GitHub y publíquelo. Desde ese momento las cajas lo ven en **Buscar actualizaciones…** (los borradores y las versiones marcadas como de prueba no se ofrecen).
4. Cree y suba la etiqueta en el código: `git tag v1.3.0` y `git push origin v1.3.0`.

**Dos repositorios.** El código está en `AugustoMelara-Dev/sistema-venta`, que es **público** con licencia MIT (fue privado del 06/12/2026 al 18/12/2026). Los instaladores se publican en `AugustoMelara-Dev/sistema-venta-pos`, que es **público** y solo tiene un README, la licencia, `privacidad.txt` y las versiones (Releases). El programa pregunta ahí sin cuenta. El repositorio de descargas conserva el nombre que antes tenía el código, así que las cajas con la 1.3.0 o la 1.4.0 siguen recibiendo versiones nuevas sin cambiar nada.

`release.yml` hace lo mismo que el guion al subir una etiqueta `v*`, si GitHub Actions corre y existe el secreto `DESCARGAS_TOKEN` (un token con permiso *Contents: read and write* solo sobre `sistema-venta-pos`). Si no corre, se usa el guion.

La actualización (`Datos/Actualizaciones.vb`) solo descarga por https de GitHub, exige la suma SHA-256 publicada junto al instalador y lo corre con `/SILENT /CLOSEAPPLICATIONS /DIR=<carpeta actual>`. Al abrir, `BuscarAlIniciar` no pregunta si `actualizaciones.buscar=0` en `config.ini` o si al instalar se desmarcó la casilla de actualizaciones (el instalador deja `buscar=0` en `instalacion.ini`, junto al programa). Qué se conecta a internet está en [privacidad.txt](privacidad.txt), que el instalador muestra antes de instalar.

**Firma de código.** Mientras no haya certificado, los instaladores salen sin firmar y Windows SmartScreen puede advertir la primera vez que se abren a mano. Para firmar hace falta un certificado de firma de código (OV o EV) a nombre del autor o del negocio. `release.yml` ya tiene los pasos: si el repositorio tiene los secretos `CODESIGN_CERT` (el `.pfx` en base64, por ejemplo con `[Convert]::ToBase64String([IO.File]::ReadAllBytes("firma.pfx"))`) y `CODESIGN_PASSWORD` (su clave), carga el certificado en el equipo de GitHub, firma el programa con signtool, compila el instalador con `/DFirmar` para que Inno Setup firme el instalador y el desinstalador, quita el certificado y recién entonces calcula la suma SHA-256. El `.pfx` nunca se sube al repositorio. Un certificado EV que viene en una llave USB o en la nube (Azure Trusted Signing) no sirve con estos pasos: hay que cambiar el comando de signtool.

## Agregar una pantalla

1. Cree un `Form` (con diseñador o armado por código como `PantallaCaja`).
2. Use `Ui.Boton`, `Ui.Etiqueta`, `Ui.Grilla` y paneles con `Tag = "tarjeta"` para heredar el estilo.
3. Agregue el botón al menú en `VentanaPrincipal` y ábrala con `Abrir(boton, New MiPantalla())`. Si es de administración, créela solo cuando `Seguridad.EsAdministrador`.
4. Ponga la lógica de datos en `Datos/` y, si cambia algo que requiere permisos, empiece con `Seguridad.ExigirAdministrador("acción")`.
5. Muestre los errores con `Util.Advertir(BD.MensajeError(ex), "Título")`.

## Agregar una columna o tabla

- **Tabla nueva:** agréguela a `esquema.sql` con `CREATE TABLE IF NOT EXISTS`.
- **Columna nueva en una tabla existente:** agréguela en `esquema.sql` (para bases nuevas) y una línea `AsegurarColumna(...)` en `BD.Migrar` (para bases que ya existen).
- Nunca borre ni renombre columnas en la migración: las bases de los clientes no deben perder datos.
