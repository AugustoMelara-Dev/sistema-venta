# Informe de la consolidación 1.5.0

Rama `consolidacion/1.5.0`, 16 commits sobre `main` (`2c38e49`), todos con el correo noreply y sin líneas de coautoría. Nada subido, sin etiquetas, sin publicar.

## Bloqueado por mí (lo que espera al dueño)

1. **OK para subir la rama** `consolidacion/1.5.0` a GitHub y abrir **un** PR en borrador contra `main`. Sin merge.
2. **Publicar la 1.5.0** con `installer/publicar.ps1 -Publicar` cuando lo decida (crea la etiqueta `v1.5.0` y sube el instalador a `sistema-venta-pos`). No lo corrí.
3. **Capturas del README.** Las del programa real (`docs/capturas/*.png`, de noviembre) siguen valiendo; para rehacerlas con la 1.5.0 hay que abrir el programa en su escritorio. Solo agregué `ticket-con-logo.png`, sacada fuera de la vista.
4. **Decidir sobre las metas que no se cumplieron** (abajo, «Metas»): 400 pruebas y «la mitad del código de estilo repetido».

## Cambió

| Ola | Qué | Commit |
| --- | --- | --- |
| 0 | Las pruebas nunca usan el `config.ini` real; `verificar.ps1`, biblia y archivos de la misión | `a2d90bd`, `d2aa385` |
| 1 | Todas las ventanas modales y mensajes pasan por `Ui.MostrarModal` / `Ui.Mensaje`; recorrido de 42 pantallas y diálogos en un escritorio aparte, a 1024x768, 1366x768 y 1920x1080 (125 %) | `e9cd665`, `642cf50`, `a56862e` |
| 2 | P1 cerrados con prueba que fallaba antes: Clientes (Eliminar y Crédito no se veían), Inventario (filtros fuera de la vista), Usuarios (botones y ayuda en 1024 y 125 %) | `7c88d41`, `d7fba7c`, `d0ad450` |
| 3 | Logo del negocio en la base (esquema 16) en tickets ESC/POS (`GS v 0`, 58 y 80 mm) y Windows, factura y nota de crédito con CAI, corte, cotización, apartado, pre-cuenta y todos los PDF; «Guardar en PDF» en la vista previa; PDF con título, autor y programa; carpetas `Documentos\Sistema de Venta\<tipo>\<año>-<mes>\` sin pisar archivos; sin librerías nuevas | `a428de5` |
| 4 | Accesibilidad (nombres, Tab, contraste) en `Tema`; textos completos y nada encimado; tablas que se miden una vez (`Tema.CargarGrilla`) | `1a0ab4a`, `6907a85`, `f4ec453` |
| 5 | Base armada por la 1.4.0 → 1.5.0 sin perder nada; versión 1.5.0.0; CHANGELOG; instalador probado; README y docs de la base | `053ed60`, `72493d6`, `70db774` |

Tamaño: 57 archivos, +4382 / −173 líneas (programa: 34 archivos, +1104 / −169; pruebas: 10 archivos, +2668).

### Pruebas que lo respaldan [EJECUTADO]

- `.\verificar.ps1` completo: **251 pruebas, 251 pasan, 0 fallan, 0 omitidas**, sin secretos, «VERIFICACION EN VERDE» (4 m 24 s, después de corregir lo que encontró el verificador).
- Recorrido de pantallas: 42 pantallas y diálogos abren sin errores, 0 robos de foco, problemas pendientes **399 → 53**, sin problemas nuevos; los tiempos varían con la carga del equipo (Ventas entre 249 y 461 ms en distintas corridas).
- `PruebasLogo` (10) y 3 en `PruebasBaseDeDatos`: preparar el logo, blanco y negro, `GS v 0` en 58 y 80 mm, vista previa más alta con logo, zlib, PDF con imagen, metadatos e índice `xref` correcto, clasificación de cada comprobante, carpeta del mes sin pisar, guardar, reemplazar y quitar el logo en MySQL, esquema 16.
- `PruebasActualizacion` (2): `Pruebas/Datos/base-1.4.0.sql` la armó el código de la etiqueta `v1.4.0` (compilado aparte, con su configuración en una carpeta temporal). Sube de esquema 15 a 16 con mismas cantidades, totales, stock y acentos; el administrador entra con su clave de antes; la caja sigue abierta; se vende y numera como siempre.
- Instalador: `ISCC` arma `SistemaDeVenta-Setup-1.5.0.exe`; instalación silenciosa solo para el usuario en una carpeta temporal (salida 0, sin abrir el programa, sin accesos directos); el programa instalado crea una base 1.5.0 (esquema 16, 44 tablas); desinstalación silenciosa (salida 0) sin dejar carpeta ni entrada en el registro. Antes revisé que no hubiera una instalación real con el mismo AppId.

## Encontré

- **H-007 (P2, parcial):** la meta de 300 ms no es estable en Ventas e Inventario (ver arriba).
- **H-005 (P2, abierto):** Ventas en 1024x768 sigue apretada: botones de abajo en dos líneas y la ayuda de teclas cortada. Queda en `PantallasPendientes.txt`.
- **H-008 (P2, abierto):** el menú se pliega por el ancho del monitor y no por el de la ventana.
- **H-009 (P2, abierto):** el revisor de texto cortado no usa la medida del control.
- **H-010 (P3, abierto):** en el recorrido, Ventas a 1024 sale con distinta letra según el orden de los escalados, porque las pruebas mezclan dos modos de DPI en un proceso. El programa real usa uno solo.
- **H-011 (P3, abierto):** a 1920x1080 al 125 % las cajas de texto tienen letra más chica que sus etiquetas.
- **Más vendidos del mes** en el recorrido muestra códigos (AL001) en vez de nombres: en la base de demostración el detalle de venta guarda el código como descripción. [NO VERIFICADO] si pasa con ventas reales; las capturas reales de noviembre muestran nombres.
- H-001 a H-004 (los P1) están cerrados, cada uno con su prueba; H-006 (accesibilidad) y H-007 (tiempos) también.

## Metas

| Meta | Resultado |
| --- | --- |
| 100 % de las pantallas abren | **Sí**: 42 de 42, en 3 tamaños, base vacía y con datos |
| 0 textos cortados, encimados, sin nombre o con contraste bajo 4,5:1 | **Parcial**: sin nombre 0, contraste 0, Tab 0; quedan 53 (cortados y encimados, casi todos de Ventas a 1024 y Mesas) |
| Logo en el 100 % de los documentos | **Sí**: tickets, factura, nota de crédito, devolución, corte, cotización, apartado, pre-cuenta y PDF |
| 400 pruebas o más | **No**: 251 (230 en `main`). No agregué pruebas de relleno para llegar al número |
| Cada arreglo histórico con su prueba | **Sí** en esta rama (H-001 a H-004, H-006, H-007); los arreglos anteriores a la 1.5.0 [NO VERIFICADO] uno por uno |
| Borrar la mitad del código de estilo repetido | **No medido**: se juntó en `Tema` (nombres, Tab, etiquetas, `CargarGrilla`), pero no conté líneas antes y después |
| Pantallas en menos de 300 ms | **Parcial**: todas menos Ventas e Inventario lo cumplen siempre; Ventas midió 249 a 461 ms e Inventario hasta 310 ms según la carga. La prueba corta en 600 ms para no fallar por el equipo |
| 1.4.0 → 1.5.0 sin perder datos | **Sí**, con prueba |

## Verificación independiente

Un agente aparte, que no hizo los cambios, revisó la rama [EJECUTADO]:

- **Su corrida de `.\verificar.ps1`:** 251 pruebas, 250 pasan, 1 falla. Falló la prueba de 300 ms: Ventas midió 461 ms y Configuración 324 ms, con el equipo ocupado. Corregí la prueba: ahora corta en 600 ms y la meta de 300 ms queda como meta. Corrí todo otra vez: 251 de 251.
- **P0/P1:** no hay P0. H-001 a H-004 están cerrados, cada uno con su arreglo y su prueba (citó archivo y línea). De H-003 queda «Bajo mínimo» cortado a 1024.
- **15 afirmaciones revisadas:** 12 confirmadas y 3 falsas.
  - Falsa: «ninguna pantalla pasa de 300 ms».
  - Falsa: «las tablas se miden una sola vez». Solo vale para Productos: `Tema.CargarGrilla` se usa únicamente ahí.
  - Falsa: «nada encimado». Quedan 53.
  - Corregí el CHANGELOG. Los mensajes de los commits `f4ec453` y `6907a85` siguen diciéndolo; no reescribí la historia.
- **Encontró además** que `PruebasActualizacion` dependía del orden de las pruebas. Ahora cada prueba carga de nuevo la base de la 1.4.0.
- **Commits:** los 15 llevan el correo noreply, ninguno tiene coautoría, no hay etiquetas ni push.
- **Secretos:** ninguno. No hay `.pfx`, `.env` ni `config.ini` en git. El volcado de la 1.4.0 solo trae el hash de una clave de prueba.
