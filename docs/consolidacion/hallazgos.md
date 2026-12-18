# Hallazgos

Formato: ID · severidad · ¿núcleo? · dónde · esperado contra real · evidencia · impacto · corrección mínima · prueba de cierre · estado.

Severidad: **P0** rompe, pierde datos o dinero, o expone a otros · **P1** falla visible o riesgo serio · **P2** deuda que frena · **P3** detalle.

## H-001 · P1 · no · `Datos/AppConfig.vb:18` · cerrado

- **Esperado:** las pruebas nunca leen ni escriben la configuración real de la computadora.
- **Real:** `AppConfig.Carpeta` siempre era `%AppData%\SistemaVentaPcPlanet`; las pruebas cargaban el `config.ini` real y un `AppConfig.Guardar()` (por ejemplo `BD.vb:1081`, al crear `pos_app`) lo habría reescrito con la base de pruebas.
- **Evidencia:** [LEÍDO] `Datos/AppConfig.vb:18-42`, `Pruebas/PruebasBaseDeDatos.vb:24-30`.
- **Impacto:** correr las pruebas podía dejar la caja del dueño apuntando a `sistema_venta_pruebas`.
- **Corrección:** variable `SISTEMAVENTA_CONFIG`; `Pruebas/Entorno.vb` la pone en una carpeta temporal para toda la corrida.
- **Prueba de cierre:** `PruebasEntorno.LasPruebasNoUsanLaConfiguracionReal`.

## Ola 1 · recorrido de pantallas

Fuente: `Pruebas/PruebasPantallas.vb` [EJECUTADO] `.\verificar.ps1 -Filtro "FullyQualifiedName~PruebasPantallas"` → 3 de 3, 42 pantallas y diálogos, 114 capturas, 0 errores al abrir, 0 ventanas en primer plano, 399 problemas de calidad (lista completa en `Pruebas/PantallasPendientes.txt`). 1024×768 y 1366×768 al 100 %; 1920×1080 al 125 %, como esta laptop.

## H-002 · P1 · sí · `Clientes.vb:55-75` · cerrado

- **Esperado:** el administrador ve Guardar, Nuevo, Eliminar, Crédito y abonos y Lista de precios.
- **Real:** solo se ven Guardar, Nuevo y Lista de precios. Lista de precios queda encima de Crédito y abonos, y los dos encima de Eliminar.
- **Evidencia:** [EJECUTADO] captura `demo-clientes-*.png`, problema «encimados | PanelForm > Button«Lista de precios…»» en los 3 tamaños y los 2 estados. [LEÍDO] el constructor pregunta `buttonEliminar.Visible` y `c.Visible`, que valen False mientras el formulario no se muestra.
- **Impacto:** desde Clientes no se puede borrar un cliente ni abrir su crédito y abonos.
- **Corrección:** decidir con los permisos (`Seguridad.Puede`), no con `Visible`, y medir el espacio entre filas contra Eliminar: se medía contra Nuevo cuando ya había subido a la fila de Guardar (daba -36 px y cada botón nuevo caía encima del anterior).
- **Prueba de cierre:** quitar las líneas «encimados» de Clientes de `PantallasPendientes.txt` (la prueba falla) y que vuelva a pasar con el arreglo.

## H-003 · P1 · no · `PantallaInventario.vb:41-80` · cerrado

- **Esperado:** se ven los filtros Todos, Con stock, Bajo mínimo y Agotados.
- **Real:** la barra de la derecha (660 px fijos) tapa los filtros: en 1366×768 solo asoma la «T» de Todos, en 1024×768 tampoco cabe la búsqueda.
- **Evidencia:** [EJECUTADO] `demo-inventario-1366x768.png`; «se sale del contenedor | Button«Con stock»» y demás.
- **Impacto:** no se puede filtrar el inventario por agotados o bajo mínimo en las pantallas más comunes.
- **Corrección:** la barra de la derecha mide lo que necesita (no 660 px fijos) y, si no cabe junto a los filtros, baja a una segunda fila.
- **Prueba de cierre:** las líneas de Inventario salen de `PantallasPendientes.txt`.

## H-004 · P1 · no · `Usuarios.vb` · cerrado

- **Esperado:** se ven todos los botones de la lista y la ayuda completa.
- **Real:** en 1024×768 «Bitácora» y «Permisos por rol» quedan fuera del panel; en los 3 tamaños la ayuda de roles se corta («deje la contraseña…»).
- **Evidencia:** [EJECUTADO] `demo-usuarios-1366x768.png`, «se sale del contenedor | PanelLista > Button«Bitácora»».
- **Impacto:** en una caja de 1024 no se llega a la bitácora ni a los permisos.
- **Corrección:** los botones pasan a una segunda fila cuando no caben y la tabla baja con ellos; la ayuda toma el ancho de los campos y el alto que pide el propio Label.
- **Prueba de cierre:** las líneas de Usuarios salen de `PantallasPendientes.txt`.

## H-005 · P2 · sí · `PuntoDeVenta` en 1024×768 · abierto

- **Real:** «Cotizar / apartar (F10)» se mete en el panel de totales, la etiqueta RTN tapa «Nombre o razón social» y la ayuda de teclas se corta.
- **Evidencia:** [EJECUTADO] `demo-ventas-1024x768.png`.

## H-006 · P2 · no · varias pantallas · cerrado

- **Real:** 154 campos y tablas sin nombre accesible (todas las grillas, combos de Báscula, montos), 24 saltos de tabulación hacia arriba, contraste 4.24:1 en el lema del Login (pide 4.5:1).
- **Cerrado en `1a0ab4a`:** campos sin nombre 155 → 0, Tab que sube 24 → 0, contraste bajo 2 → 0 [EJECUTADO: recorrido, `PantallasPendientes.txt` sin esos tipos].

## H-007 · P2 · no · tiempos de apertura · parcial

- **Meta:** menos de 300 ms. **Real** [EJECUTADO] con datos de ejemplo: Productos 545, Inventario 527, Inicio 466, Historial 442, Ventas 429, Compras 381, Caja 376, Mesas 325, Usuarios 315, Configuración 315, Clientes 303 ms.
- **Cerrado en `f4ec453`:** esos números sumaban ~120 ms de pausas del recorrido. Medido hasta que la pantalla carga y se pinta, Productos tardaba 334 ms por medir la tabla después de cada cambio de columna; con `Tema.CargarGrilla` baja a 141 ms y la más lenta es Ventas con 254 ms. Pero varía con la carga del equipo: en otras corridas Ventas midió 338, 341 y 461 ms e Inventario 310 ms [EJECUTADO]. La prueba `NingunaPantallaTardaElDobleDeLaMeta` corta en 600 ms; los 300 ms siguen siendo la meta, no cumplida de forma estable en Ventas.

## H-008 · P2 · no · `VentanaPrincipal.vb:84` · abierto

- **Real:** el menú se pliega según el ancho del monitor al abrir, no según el de la ventana: en un monitor ancho con la ventana angosta queda desplegado y le quita lugar a Ventas.
- **Evidencia:** [LEÍDO] `Screen.FromControl(Me).WorkingArea.Width < 1280`.

## H-009 · P2 · no · `Pruebas/RevisorPantallas.vb` · abierto

- **Real:** el revisor de «texto cortado» mide con `TextRenderer` y no con la medida del control: no vio que la ayuda de Usuarios cortaba «vacía» en 1024×768. Se vio en la captura.
- **Corrección mínima:** para Label y CheckBox sin AutoSize, comparar con `GetPreferredSize(New Size(ancho, 0))`.

## H-010 · Fuentes que cambian según el orden de escalados en el recorrido (P3, abierto)

En el recorrido, la misma pantalla de Ventas a 1024x768 sale con botones en 9,5 pt «grandes» o «chicos» según qué escalado (100 % sin DPI o 125 % por monitor) se usó antes en el mismo proceso. Pasa porque las pruebas mezclan contextos de DPI en un solo proceso; el programa real usa uno solo. Los 8 problemas de Ventas, Caja y Productos a 1024 que aparecen o no según eso quedan en `PantallasPendientes.txt` junto con H-005. [EJECUTADO: dos corridas seguidas iguales tras fijar la lista]

## H-011 · A 1920x1080 (125 %) los campos tienen letra más chica que las etiquetas (P3, abierto)

Captura `demo-configuracion-1920x1080.png`: las etiquetas escalan y las cajas de texto no. Se ve prolijo pero desparejo. Se revisa junto con H-008 en la ola de UX.