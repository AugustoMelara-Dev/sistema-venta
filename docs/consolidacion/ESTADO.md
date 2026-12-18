# Estado de la consolidación 1.5.0

**Rama:** `consolidacion/1.5.0` (desde `main` en `2c38e49`).

**Ola actual:** 6, verificación e informe (`docs/consolidacion/informe.md`). Olas 0 a 5 terminadas.

**Siguiente paso exacto:** con el OK del dueño, subir la rama `consolidacion/1.5.0` y abrir un PR en borrador contra `main`. Sin merge ni etiqueta.

**Bloqueos:** el OK del dueño para el push (ver «Bloqueado por mí» en el informe).

## Línea base (Ola 0)

- [EJECUTADO] `.\verificar.ps1` sobre `main`: 230 pruebas, 230 pasan, 0 fallan, 0 omitidas, MySQL de XAMPP.
- Inventario de pantallas [LEÍDO]:
  - Con diseñador (10): `Login`, `VentanaPrincipal`, `PuntoDeVenta`, `Productos`, `Clientes`, `Categorias`, `Usuarios`, `Configuracion`, `ReporteVentas`, `LectorCelular`.
  - Armadas por código (8): `PantallaInicio`, `PantallaCaja`, `PantallaInventario`, `PantallaCompras`, `PantallaFiscal`, `PantallaMesas`, `PantallaRespaldos`, `SelectorProducto`.
  - Diálogos armados dentro de un módulo (22): `AcercaDe`, `Configuracion` (1), `DialogoApartados`, `DialogoCredito`, `DialogoCuentasPorPagar`, `DialogoListasPrecio`, `DialogoOpcionesProducto`, `PantallaFiscal` (1), `PantallaMesas` (1), `ReporteVentas` (1), `Ui.vb` (11), `Impresion/Ticket.vb` (1).
