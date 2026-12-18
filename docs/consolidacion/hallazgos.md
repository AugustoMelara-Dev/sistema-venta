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
