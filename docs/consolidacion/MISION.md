# Prompt: Sistema de Venta, consolidar y dejar listo (versión 1.5.0)

> Para **OpenCode con DeepSeek** (el ID exacto del modelo lo leés con `opencode models`; no lo adivines). Si el modelo ofrece variantes, el orquestador, el revisor y el verificador usan la de razonamiento alto (`modelo#high`); los obreros, la normal. Nunca el máximo.
> Se abre en la raíz del repo: `C:\Users\melar\OneDrive\Documentos\Proyecto Sistema de Venta\Proyecto Sistema de Venta`, rama `main` (limpia y al día con `origin/main`, commit `2c38e49`).
> Plantilla C del método (terminar y mejorar un proyecto que ya existe), con lo de la plantilla F para las pantallas.

---

## Reglas fijas

- **Idioma.** Respondé siempre en español.
- **Autoría.** Commits a mi nombre con el correo noreply (`git config user.email` tiene que ser `220602102+AugustoMelara-Dev@users.noreply.github.com`; si no lo es, configuralo solo en este repo). Sin líneas `Co-Authored-By` y sin "Generated with". Nunca el correo personal.
- **Producción.** No publiques, no hagas push a `main`, no subas etiquetas, no hagas merge del PR y no corras `installer/publicar.ps1`. El único push permitido es el de la rama de integración, y OpenCode me lo pregunta (está en `opencode.jsonc`).
- **Mi máquina.** No instales nada global sin preguntarme. Paquetes NuGet del proyecto, sí. Windows con 16 GB: como máximo **una** suite de pruebas con MySQL a la vez.
- **Mi escritorio.** No abras ventanas visibles del programa ni de otra cosa en mi pantalla, y no le robes el foco a lo que estoy usando. Las pantallas se prueban fuera de la pantalla (ver Ola 1). Si algo de verdad solo se puede probar con una ventana visible, lo anotás como pendiente para mí y seguís.
- **Datos.** Nada de datos inventados en el producto. Los ejemplos van solo en los datos de demostración que ya trae el programa (marcados como demo, se ven ficticios). No toques mi base real `sistema_venta` ni `%AppData%\SistemaVentaPcPlanet\config.ini`: las pruebas usan bases temporales propias.
- **Secretos.** Nunca se suben claves, certificados (`.pfx`, `.p12`, `.snk`), `.env` ni `config.ini`. En el repo hay un `Proyecto Sistema de Venta_ClaveTemporal.pfx` ignorado por git: no lo leas, no lo muevas, no lo subas. En reportes, los secretos van como `***`.
- **Autonomía y pausa.** Si un paso no necesita mi opinión, seguí y poné la nota de estado junto con tu siguiente acción. Pará y preguntá solo si no podés seguir sin mí (MySQL de XAMPP apagado, falta Inno Setup, una credencial o cuenta mía) o antes de algo destructivo: borrar datos, reescribir historia, force-push, tocar producción o algo fuera de este repo. Lo que decidas solo va en `docs/consolidacion/decisiones.md`.
- **Alcance.** Sé ambicioso: cada pantalla y cada diálogo del programa revisado y arreglado, con sus estados vacío, cargando y error; el flujo de la tienda de punta a punta; teclado completo; 1024×768 y pantallas grandes; claro y alto contraste. No la versión mínima.
- **Evidencia.** Nada se da por terminado sin comandos reales. Cada "pasa" lleva el comando que corriste y su salida (al menos las líneas del resumen). Nunca un PASS sin sustento.
- **Interfaz.** El estilo sale de `Tema.vb` y `Ui.vb`, que ya son el sistema visual del programa. Nada de colores, fuentes ni tamaños sueltos escritos a mano en cada pantalla.
- **Gasto.** Las pruebas no llaman a servicios de pago. La búsqueda de actualizaciones se prueba con respuestas grabadas, como ya hacen `PruebasActualizaciones.vb`.
- **Final.** Terminá con tres títulos: **Bloqueado por mí** (primero), **Cambió** y **Encontré**. Números reales, marcá lo que no pudiste confirmar y dónde buscaste, y esperá mi OK.

---

## Antes que nada

1. Guardá este mensaje completo en `docs/consolidacion/MISION.md`. Si la conversación se compacta, antes de seguir releé `MISION.md`, `docs/consolidacion/ESTADO.md`, `docs/consolidacion/tareas.json` y `bible.md`. El chat no es memoria.
2. Revisá que `opencode.jsonc` esté en la raíz y que tenga las reglas de push, publicación y secretos. Si falta, pará y avisame: no empieces sin él.
3. Corré `opencode models`, elegí el ID de DeepSeek que aparezca y anotalo en `decisiones.md`.
4. Inventario real, sin confiar en los docs: compilá, corré las pruebas y anotá cuántas pasan, fallan y se omiten (hoy dicen 230; puede no ser cierto). Listá **todas** las pantallas y diálogos buscando en el código (`Inherits Form`, `Inherits UserControl`, cada `Pantalla*.vb`, cada `Dialogo*.vb` y cada `Form` armado por código dentro de un módulo). No uses la lista de este prompt como la verdad.

---

## Contexto (lo que no se ve leyendo el código)

- **Qué es.** Punto de venta de escritorio para tiendas de Honduras: VB.NET, WinForms, .NET Framework 4.8.1, MySQL/MariaDB con MySqlConnector 2.6.2. Versión publicada: **1.4.0**. Esquema de la base: versión 15, se actualiza solo con `BD.AsegurarEsquema`.
- **"Producción" aquí es** el instalador `SistemaDeVenta-Setup-x.y.z.exe` (Inno Setup, `installer/SistemaDeVenta.iss`) instalado en las computadoras de las tiendas, que se actualizan solas desde F1 → Buscar actualizaciones. No hay servidor web.
- **Repos.** El código está en `AugustoMelara-Dev/sistema-venta` (**privado**). Los instaladores, en `AugustoMelara-Dev/sistema-venta-pos` (público, solo descargas). `Actualizaciones.Repositorio` apunta al de descargas y **no se cambia nunca**: las cajas instaladas dependen de ese nombre.
- **GitHub Actions** en los repos privados de esta cuenta suele terminar en `startup_failure` sin correr nada. Es de la cuenta, no del YAML: no depures los workflows por eso. La verdad es la verificación local.
- **Decisiones que no se discuten:** solo Honduras (ISV 15/18 %, exento, CAI del SAR, lempiras; nada de otros países, monedas ni idiomas). Código cerrado, licencia propietaria; no describas el proyecto como código abierto. El producto se llama "Sistema de Venta"; el archivo sigue siendo `Proyecto Sistema de Venta.exe`.
- **Pruebas.** MSTest en `Pruebas/`. Las de MySQL usan XAMPP en `localhost:3306` como `root` sin clave, crean la base `sistema_venta_pruebas` y la borran. Con `SISTEMAVENTA_PRUEBAS_EXIGIR=1`, si no hay MySQL fallan en vez de omitirse.
- **Compilar.** `dotnet build` no resuelve los paquetes de este proyecto de VB de estilo antiguo: se compila con MSBuild de Visual Studio. `msbuild` no está en el PATH; buscalo con `vswhere` (`"${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -find MSBuild\**\Bin\MSBuild.exe`).
- **Lo que queda del plan** (`..\plan-completo-lotes-2026-11-23.md`, un nivel arriba del repo; leelo) y que se puede hacer sin mí: imprimir original y copia de la factura; los campos de constancia de exonerado y registro SAG; Configuración en secciones; un Inicio distinto para el cajero; sacar de la pantalla las consultas lentas que la congelan. Lo demás que queda necesita al dueño o hardware y **no se toca**: firma de código, aprobación del contador, tiendas piloto, MariaDB sin XAMPP, copias cifradas.
- **Lo que pidió el dueño en sus palabras:** "un solo sistema ya consolidado que funcione todas las pantallas", probado en local, con buena UX/UI, commits profesionales y PR, "listo para el portafolio", y que **el mismo logo del negocio aparezca en todos los comprobantes**.

---

## Archivos que sobreviven

- `bible.md` (raíz): si no existe, armala desde el repo y marcá lo deducido con `(deducido)`. Meta, núcleo, referencias, estilo, gusto, decisiones y glosario del dominio (CAI, ISV, exento, exonerado, nota de crédito, corte de caja, kardex, apartado, comanda…).
- `AGENTS.md` (raíz), menos de 200 líneas. Arriba, "Cómo trabajamos": leer `bible.md`, la regla de pausa, la red de seguridad y el formato del reporte. Después: los comandos de verificación, las trampas de este código (las de "Contexto") y las decisiones que no están en el código. No describas el stack ni las carpetas. Cada error que cometa un agente y se corrija se suma ahí.
- `docs/consolidacion/`: `MISION.md`, `ESTADO.md` (ola actual, siguiente paso exacto, bloqueos), `tareas.json` (id, ola, descripción, archivos, comando_verificacion, estado), `decisiones.md`, `hallazgos.md` e `informe.md`.

---

## Tu rol y el equipo

Sos el **orquestador**: planificás, repartís tareas cerradas, integrás de una en una y verificás. No escribís features vos, salvo lo que esta misión dice que va en una sola sesión.

Los subagentes están definidos en `opencode.jsonc`: `probador`, `obrero`, `revisor` (no edita) y `verificador` (no edita, no vio el trabajo). Ponele a cada uno el modelo que leíste en `opencode models`.

- **Máximo 3 obreros a la vez**, solo en tareas que no se pisan (pantallas distintas). Cada encargo nombra los archivos que puede tocar, la pantalla que imita y la prueba que debe pasar. Diff de unas 300 líneas como máximo.
- **En una sola sesión (vos o un solo obrero, en orden):** el esquema de la base, `Datos/Ventas.vb`, `Datos/Fiscal.vb`, `Datos/Caja.vb`, permisos, el logo y los PDF, y los cambios en `Tema.vb` y `Ui.vb`. Es lo que toca dinero, facturas o a todas las pantallas a la vez.
- **Worktrees a mano:** `git worktree add ..\sv-<tarea> -b tarea/<id>` desde la rama de integración. Las pruebas de MySQL de un worktree usan su propia base (ver Ola 0) y no corren dos suites de MySQL a la vez.

### Una sola rama, nada suelto

El dueño no quiere ramas sueltas. Así se trabaja:

- Una rama de integración: `consolidacion/1.5.0`, creada desde `main`.
- Cada tarea vive en `tarea/<id>` dentro de su worktree. Pasa el revisor, se integra a `consolidacion/1.5.0` y **en el mismo paso** se borra la rama (`git branch -d`) y el worktree (`git worktree remove`). Si una tarea se descarta, se borra igual y se anota en `decisiones.md`.
- Al final, `git branch` muestra solo `main` y `consolidacion/1.5.0`, `git worktree list` muestra solo la carpeta del repo, y en el remoto hay una sola rama nueva.

### Commits profesionales

- Una idea por commit; el build y las pruebas pasan en cada uno.
- El mismo estilo que el historial: en español, una línea de resumen de 72 caracteres o menos con la forma `Área: qué cambia` (por ejemplo `Ventas: el carrito no se pierde al cambiar de pantalla`), una línea en blanco y un cuerpo que dice por qué, qué prueba lo cubre y, si cierra un hallazgo, su ID.
- Sin "WIP", "fix", "cambios varios" ni commits de "arreglo del arreglo". Si en una rama de tarea sobran commits, juntalos con `git reset --soft` **antes** de integrarla. La rama de integración no se reescribe (el rebase interactivo tampoco funciona en esta terminal).

---

## Regla de evidencia y formato de hallazgo

Cada afirmación lleva una marca: **[EJECUTADO]** (corriste el comando; va el comando y la salida), **[LEÍDO]** (lo viste en el código; va archivo:línea) o **[NO VERIFICADO]** (y dónde buscaste).

Cada hallazgo, en `hallazgos.md`: ID (`H-001`…) · severidad (**P0** rompe, pierde datos o dinero, o expone a otros; **P1** falla visible o riesgo serio; **P2** deuda que frena; **P3** detalle) · ¿toca el núcleo (vender, cobrar, facturar, caja)? · dónde · esperado contra real · evidencia · impacto · corrección mínima · prueba de cierre.

---

## Misión (delirante a propósito)

Sé ambicioso. Si una meta no se alcanza, reportás el número real y qué la frena. Nunca se finge.

1. **El 100 % de las pantallas y diálogos** (el número real que salga del inventario) se abre fuera de la pantalla con los datos de demostración, sin una sola excepción, en 1024×768, 1366×768 y 1920×1080, con su captura guardada.
2. **Cero** textos cortados, **cero** controles que se salen de su contenedor o se tapan, **cero** campos sin nombre accesible y **cero** pares de colores de texto por debajo de 4,5:1, medidos por pruebas automáticas en cada pantalla, en tema normal y en alto contraste.
3. **El mismo logo del negocio en el 100 % de los comprobantes**: ticket de 58 y 80 mm (ESC/POS y Windows), factura y nota de crédito con CAI, corte de caja, cotización, apartado, pre-cuenta de mesa y todos los PDF. Una prueba por documento.
4. **De las pruebas reales que haya hoy a 400 o más**, sin borrar ni debilitar ninguna, y con al menos una prueba por pantalla.
5. **Cada bug corregido en la historia** (`git log --grep` con "corrige", "arregla", "error", "no se") tiene una prueba que lo atrapa si vuelve. Reportá cuántos commits encontraste y cuántos quedaron cubiertos.
6. **Borrá la mitad del código repetido de estilos en las pantallas** (colores, fuentes y tamaños puestos a mano que ya existen en `Tema.vb` y `Ui.vb`) y los recursos que no se usan (en `Resources/` hay imágenes duplicadas como `copy_7795733 (2)1.png`), sin romper nada. Reportá líneas antes y después.
7. **Cualquier pantalla se abre en menos de 300 ms** con la base de demostración y **ninguna consulta congela la pantalla más de 200 ms**, medido en las pruebas.
8. **Lo que funciona en local funciona instalado**: una base de la versión 1.4.0 con datos se actualiza a la 1.5.0 sin perder una sola fila, y el instalador de la 1.5.0 se instala y desinstala en silencio en una carpeta temporal.

---

## Los 5 pasos y la red de seguridad

En este orden, siempre: **cuestionar** el requisito (hacerlo menos tonto), **borrar** lo que no hace falta, **simplificar**, **acelerar** y, al final, **automatizar**.

- Ningún arreglo entra sin una prueba que primero falle (el probador la escribe y muestra que falla).
- Nadie borra ni debilita pruebas. Lo único peor que una prueba que falla es bajar la cobertura.
- Antes de borrar código en masa, rompé a propósito una línea y confirmá que las pruebas se ponen en rojo.
- Push, merge, etiquetas y publicación esperan mi OK.
- Lo que no admite excepciones ya está en `opencode.jsonc`. Si te bloquea, no lo esquives: anotalo y seguí con otra cosa.

---

## Olas

Cada ola termina en algo que un comando puede comprobar. No se empieza la siguiente con la anterior en rojo.

### Ola 0: cimientos

- Rama `consolidacion/1.5.0`, archivos de "Archivos que sobreviven", `bible.md` y `AGENTS.md`.
- `verificar.ps1` en la raíz: busca MSBuild con `vswhere`, restaura, compila en Release, corre las pruebas con `SISTEMAVENTA_PRUEBAS_EXIGIR=1`, revisa que no haya secretos en lo que se va a subir y termina con un resumen: pruebas totales, pasan, fallan, omitidas. Con `-Rapido`, solo compila y corre las pruebas sin MySQL. Sale con código distinto de 0 si algo falla.
- El nombre de la base de pruebas sale de la variable `SISTEMAVENTA_PRUEBAS_BASE` (por omisión, el de hoy), para que cada worktree use la suya.
- Si el programa lee siempre `%AppData%\...\config.ini`, agregá una variable (`SISTEMAVENTA_CONFIG`) para que las pruebas usen otro archivo y nunca el mío.
- **Prueba de salida:** `.\verificar.ps1` en verde sobre la rama nueva, con el número real de pruebas en el chat. Si MySQL de XAMPP no está encendido, pará y pedímelo.

### Ola 1: recorrido de todas las pantallas (sin arreglar nada todavía)

- Un arnés en `Pruebas/` (por ejemplo `PruebasPantallas.vb`) que, para cada pantalla y diálogo del inventario: prepara una base temporal con los datos de demostración, crea el formulario **fuera de la pantalla** (`StartPosition = Manual`, ubicación muy negativa, `ShowInTaskbar = False`, sin activarlo ni darle el foco), lo carga, lo lleva a cada tamaño y guarda la captura con `DrawToBitmap` en `docs/consolidacion/capturas/<pantalla>-<tamaño>.png`. Con datos y vacío.
- Comprobaciones automáticas por pantalla: ninguna excepción al abrir; texto cortado (tamaño preferido mayor que el tamaño real en etiquetas y botones); controles fuera de su contenedor o encimados; campos sin `AccessibleName`; orden de tabulación de arriba hacia abajo; contraste de cada texto contra su fondo; tiempo de apertura.
- La escala de Windows a 125 % y 150 % se aproxima con `Control.Scale`; marcalo como aproximación **[NO VERIFICADO en ppp reales]**.
- Una hoja de contactos `docs/consolidacion/capturas/index.html` con todas las capturas lado a lado, para que yo la revise. DeepSeek no ve imágenes: lo visual que las pruebas no midan lo reviso yo ahí.
- Para cada hallazgo, una línea en `hallazgos.md`. No se arregla nada en esta ola.
- **Prueba de salida:** el arnés corre en verde (aunque las comprobaciones de calidad fallen, deben fallar con un mensaje claro), hay captura de cada pantalla en los tres tamaños y `tareas.json` tiene una tarea por hallazgo.

### Ola 2: arreglar lo roto

- Todos los P0 y P1 de `hallazgos.md`, en ese orden. Cada uno: prueba que falla, corrección mínima, commit con el ID en el cuerpo, `verificar.ps1` en verde.
- Si un hallazgo no se reproduce, es falso positivo: anotalo con la evidencia y seguí.
- **Prueba de salida:** cero P0 y P1 abiertos en `hallazgos.md`, `verificar.ps1` en verde.

### Ola 3: logo y documentos (una sola sesión, en orden)

- **Logo del negocio:** se carga una vez en **Configuración → Datos del negocio** (PNG o JPG, se reduce a un tamaño razonable y se rechaza lo que no sea imagen) y se guarda **en la base**, para que todas las cajas en red impriman el mismo. Sube la versión del esquema a 16 y va en las copias de seguridad. Si no hay logo, los documentos salen igual que hoy, sin hueco.
- **Dónde aparece, el mismo en todos:** ticket térmico de 58 y 80 mm (imagen en blanco y negro con trama para ESC/POS, y dibujada en la impresión de Windows), factura y nota de crédito con CAI, corte de caja, cotización, apartado, pre-cuenta de mesa y todos los PDF de `Datos/Pdf.vb` (que hoy no sabe poner imágenes: agregá imágenes al PDF sin bibliotecas nuevas, como el resto del archivo).
- **Factura en PDF:** desde Historial y Facturación se puede guardar la factura o la nota de crédito en PDF para mandarla por WhatsApp o correo, con original y copia cuando se imprime (pendiente del plan).
- **Los PDF ordenados y con nombre que se entiende:** se guardan en `Documentos\Sistema de Venta\<tipo>\<año>-<mes>\` con nombres como `Factura 000-001-01-00000123 2026-12-17.pdf` o `Corte de caja 2026-12-17 Caja 1.pdf`; nunca se pisa un archivo que ya existe; el PDF lleva título, autor (el negocio) y productor ("Sistema de Venta"); al guardar se ofrece abrir la carpeta.
- **Prueba de salida:** una prueba por documento que confirma que el logo está (en el PDF, el objeto de imagen; en ESC/POS, el comando de imagen; en Windows, el dibujo), que sin logo no cambia nada, que el ticket con logo no pasa del ancho del papel y que una base versión 15 sube a 16 sin perder datos.

### Ola 4: UX/UI de cada pantalla

- Primero vos, en una sola sesión: lo que falte en `Tema.vb` y `Ui.vb` (espaciados, tamaños de texto de 9 pt o más en la tabla y 10 pt o más en lo demás, estados vacío, cargando y error con una acción, mensajes). Después, los obreros pasan pantalla por pantalla usando solo eso; máximo 3 a la vez.
- Cada pantalla: estado vacío con qué hacer ("Todavía no hay ventas hoy. Pulsá F12 en Ventas para cobrar la primera"), estado de error que dice qué pasó y qué hacer, nada de "demo", "prueba", "lorem" ni textos en inglés visibles, teclado completo, atajos que se ven.
- Los pendientes del plan: Configuración en secciones, Inicio del cajero, y las consultas lentas fuera del hilo de la pantalla.
- **Evitá:** colores, fuentes o bordes puestos a mano en una pantalla; botones de formas distintas entre pantallas; iconos de varios estilos mezclados; tablas con columnas cortadas; mensajes de error técnicos (excepciones, SQL) frente al cajero; textos en mayúsculas sostenidas; diálogos que preguntan "¿Está seguro?" sin decir qué pasa. Después de la primera pasada, sumá a esta lista lo que haya salido genérico.
- **Prueba de salida:** el arnés de la Ola 1 da cero fallas de calidad en todas las pantallas, con capturas nuevas en `index.html` al lado de las de la Ola 1 (antes y después).

### Ola 5: local igual a producción

Que algo funcione en mi máquina no garantiza que funcione instalado. Comprobá las diferencias una por una:

- **Release, no Debug:** todo lo de arriba corre sobre la compilación Release.
- **Base vieja, no nueva:** una prueba crea una base con el esquema de la etiqueta `v1.4.0` (`git show v1.4.0:"Proyecto Sistema de Venta/Datos/esquema.sql"`) y datos, abre la versión nueva y comprueba que no se perdió ninguna fila y que la numeración fiscal no se repite.
- **Otras bases:** las pruebas pasan en el MariaDB de XAMPP; MySQL 8.0 y 8.4 y MariaDB 11.4 los cubre `build.yml`. Si Actions no corre, marcá esas tres como **[NO VERIFICADO]**.
- **Instalador:** buscá `ISCC.exe` de Inno Setup; si no está, pará y preguntame antes de instalarlo. Armá el instalador, instalalo en silencio en una carpeta temporal solo para el usuario, comprobá que están todos los archivos (y que no quedó el `MySql.Data.dll` viejo) y desinstalalo. No abras el programa instalado.
- **Rutas con espacios, acentos y OneDrive:** el repo está en una carpeta así; los PDF y las copias también tienen que funcionar ahí.
- **Sin impresora:** imprimir sin impresora configurada da un mensaje claro, no un error.
- **Versión 1.5.0:** subí `AssemblyVersion` y `AssemblyFileVersion` a `1.5.0.0`, la versión del instalador y la entrada `[1.5.0]` del `CHANGELOG.md` con todo lo de esta misión, en el estilo de las entradas anteriores. **No** subas la etiqueta.
- **Portafolio:** README y `docs/` al día (manual de usuario, pruebas con el número real, capturas nuevas de `docs/capturas/` tomadas con el arnés y los datos de demostración, sin datos reales).
- **Prueba de salida:** `.\verificar.ps1` en verde en Release, la prueba de actualización desde 1.4.0 en verde y el instalador probado (comandos y salidas en el chat).

### Ola 6: verificación cruzada y PR

- El `verificador`, que no vio el trabajo, vuelve a comprobar todos los P0 y P1, 15 afirmaciones al azar del informe y el número total de pruebas (lo cuenta él, no lo copia).
- Lo que salga FALSA se arregla y se vuelve a verificar.
- Pedime el OK para el push de `consolidacion/1.5.0`. Con mi OK: push de esa rama y **un solo PR en borrador** contra `main` con `gh pr create --draft`. El cuerpo del PR: qué cambió por área, hallazgos cerrados, pruebas antes y después, metas con su número real, capturas antes y después (enlaces a las del repo) y cómo probarlo. No hagas merge.

---

## Terminado significa

- `docs/consolidacion/tareas.json` sin tareas pendientes (las que necesitan al dueño, en estado `bloqueada` con el motivo).
- `.\verificar.ps1` en verde en Release, con la salida del resumen en el chat.
- El arnés de pantallas en verde para el 100 % del inventario, con `index.html` actualizado.
- El verificador confirmó los P0/P1 y la muestra al azar.
- `git status` limpio, `git branch` con solo `main` y `consolidacion/1.5.0`, `git worktree list` con solo la carpeta del repo.
- El PR en borrador abierto (si di el OK para el push).

**Pará y preguntame solo si:** MySQL de XAMPP no está encendido; falta Inno Setup u otra herramienta que habría que instalar; algo solo se puede probar con una ventana visible o con una impresora real; un arreglo obliga a cambiar cómo se calcula un impuesto, se numera una factura o se cuenta la caja (ahí elegís lo más seguro, lo anotás y me lo marcás en Bloqueado por mí); o antes del push.

---

## Al terminar

Reporte en `docs/consolidacion/informe.md` y el mismo resumen en el chat, con:

**Bloqueado por mí:** lo que necesita mi mano (push, merge, etiqueta, revisar `index.html`, probar con impresora real, lo que el contador tiene que aprobar).

**Cambió:** por ola; las 8 metas con su número real; pruebas antes y después; líneas de código antes y después; hallazgos cerrados, falsos positivos y pendientes con motivo; commits en la rama.

**Encontré:** lo que no esperabas, lo que quedó **[NO VERIFICADO]** y dónde buscaste, y la pregunta que más mejoraría `bible.md`.

Después, esperá mi OK.
