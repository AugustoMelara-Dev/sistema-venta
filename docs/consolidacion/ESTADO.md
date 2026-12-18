# Estado de la consolidación 1.5.0

**Rama:** `consolidacion/1.5.0` (desde `main` en `2c38e49`).

**Ola actual:** 1, recorrido de todas las pantallas.

**Siguiente paso exacto:** hacer que todos los diálogos pasen por un solo punto (`Ui.MostrarModal`) para que las pruebas puedan abrirlos fuera de la pantalla, y escribir `Pruebas/PruebasPantallas.vb`.

**Bloqueos:** ninguno.

## Línea base (Ola 0)

- [EJECUTADO] `.\verificar.ps1` sobre `main`: 230 pruebas, 230 pasan, 0 fallan, 0 omitidas, MySQL de XAMPP.
- Inventario de pantallas [LEÍDO]:
  - Con diseñador (10): `Login`, `VentanaPrincipal`, `PuntoDeVenta`, `Productos`, `Clientes`, `Categorias`, `Usuarios`, `Configuracion`, `ReporteVentas`, `LectorCelular`.
  - Armadas por código (8): `PantallaInicio`, `PantallaCaja`, `PantallaInventario`, `PantallaCompras`, `PantallaFiscal`, `PantallaMesas`, `PantallaRespaldos`, `SelectorProducto`.
  - Diálogos armados dentro de un módulo (22): `AcercaDe`, `Configuracion` (1), `DialogoApartados`, `DialogoCredito`, `DialogoCuentasPorPagar`, `DialogoListasPrecio`, `DialogoOpcionesProducto`, `PantallaFiscal` (1), `PantallaMesas` (1), `ReporteVentas` (1), `Ui.vb` (11), `Impresion/Ticket.vb` (1).
