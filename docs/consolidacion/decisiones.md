# Decisiones tomadas sin el dueño

Cada decisión con su porqué. Las que tocan dinero, facturas o caja también van en "Bloqueado por mí" del informe.

| # | Fecha | Decisión | Por qué |
| --- | --- | --- | --- |
| D-01 | 2026-12-17 | La misión la ejecuta Claude Code (Opus 5.5) en la sesión del dueño, no OpenCode con DeepSeek. `opencode.jsonc` no se agrega al repo y los subagentes son los de Claude Code. | El dueño lo pidió: "Hacelo vos aquí". Las mismas reglas de push, publicación y secretos se respetan a mano. |
| D-02 | 2026-12-17 | El programa se compila con MSBuild y las pruebas con `dotnet test -p:BuildProjectReferences=false`. | MSBuild de Visual Studio 18 en esta máquina no resuelve `Microsoft.NET.Sdk` para `Pruebas.vbproj`, y `dotnet build` no compila el proyecto de VB de estilo antiguo. |
| D-03 | 2026-12-17 | `SISTEMAVENTA_CONFIG` cambia la carpeta de `config.ini`, y las pruebas la ponen en una carpeta temporal. | Antes, las pruebas leían el `config.ini` real del dueño y un `Guardar()` en una prueba lo habría escrito (`Datos/AppConfig.vb`, `Datos/BD.vb:1081`). |
| D-04 | 2026-12-17 | La interfaz sigue tratando de usted ("Pulse F12…"). | Es lo que ya usa todo el programa (46 "Escriba", 40 "Elija", 0 voseo); el ejemplo de la misión en voseo era del documento, no de la interfaz. |

## D-05 · El logo vive en la base (esquema 16), no en cada computadora

Tabla `logo_negocio` (una fila, PNG de 600 px como máximo, fondo blanco). Todas las cajas imprimen el mismo logo sin copiar archivos. Se elige en Configuración › Negocio y se guarda al momento. Si la base no responde, los documentos salen sin logo pero salen.

## D-06 · El PDF de un comprobante se arma con los mismos renglones que el papel

Factura, nota de crédito, corte, cotización, apartado, pre-cuenta y ticket pasan por la vista previa, que ahora tiene «Guardar en PDF». El PDF usa los renglones de `Componer` en Courier, centrados, con el logo: no hay una segunda plantilla que pueda contradecir al papel en CAI, rango, ISV o totales. No se agregó ninguna librería: el logo va como imagen RGB comprimida con `DeflateStream` + cabecera zlib.

## D-07 · Dónde se guardan los PDF

`Documentos\Sistema de Venta\<tipo>\<año>-<mes>\<Nombre> <número>.pdf`; si ya existe, «(2)», «(3)»… Los reportes proponen esa carpeta y un nombre legible en el cuadro «Guardar como». `SISTEMAVENTA_DOCUMENTOS` la cambia (las pruebas la mandan a una carpeta temporal).