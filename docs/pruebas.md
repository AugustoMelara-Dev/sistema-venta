# Pruebas

El proyecto [`Pruebas/`](../Pruebas) usa MSTest y tiene **49 pruebas** en cuatro archivos. Corren en cada `push` a `main` en GitHub Actions.

## Cómo correrlas

```bash
dotnet test Pruebas/Pruebas.vbproj
```

`Pruebas.vbproj` es un proyecto SDK que apunta a `net481` y referencia el programa. El programa expone sus partes internas a las pruebas con `InternalsVisibleTo("Pruebas")`.

> Visual Studio compila el programa con MSBuild. Si el MSBuild que usa no tiene el resolvedor del SDK de .NET, compile las pruebas con `dotnet build Pruebas/Pruebas.vbproj` y córralas con `dotnet test … --no-build`.

## Pruebas con MySQL

Las pruebas de base de datos usan un MySQL real:

- Crean una base temporal **`sistema_venta_pruebas`**, aplican el esquema y los datos iniciales, y **la borran al terminar**. No tocan la base real ni `config.ini`.
- Por omisión se conectan a `localhost:3306` como `root` sin contraseña (XAMPP).
- Para otro servidor, use estas variables de entorno:

| Variable | Por omisión |
| --- | --- |
| `SISTEMAVENTA_PRUEBAS_SERVIDOR` | `localhost` |
| `SISTEMAVENTA_PRUEBAS_PUERTO` | `3306` |
| `SISTEMAVENTA_PRUEBAS_USUARIO` | `root` |
| `SISTEMAVENTA_PRUEBAS_CLAVE` | vacía |

- **Sin MySQL**, esas pruebas quedan como *omitidas*, no como fallidas. Es lo que pasa en GitHub Actions, que no tiene MySQL.

## Qué se prueba

### Totales de la venta — `PruebasTotales.vb`

| Prueba | Comprueba que |
| --- | --- |
| `SinDescuentoNiImpuesto_ElTotalEsElSubtotal` | sin descuento ni impuesto, total = subtotal |
| `Impuesto15_SobreCien` | 15 % sobre 100 da 15 de impuesto y 115 de total |
| `ElDescuentoSeRestaAntesDelImpuesto` | el impuesto se calcula sobre el monto ya descontado |
| `RedondeoComercial_LaMitadSube` | 0,225 se redondea a 0,23 (no 0,22) |
| `VariasLineas_SumaCantidadPorPrecio` | el subtotal suma cantidad × precio de cada línea |
| `CarritoVacio_TodoEnCero` | un carrito vacío da todo en cero |
| `DescuentoTotal_NoQuedaImpuesto` | con 100 % de descuento no queda impuesto |
| `PorcentajeFueraDeRango_Falla` | porcentajes negativos o mayores a 100 se rechazan |
| `Cambio_EsLaDiferencia` | cambio = recibido − total |
| `Cambio_NuncaEsNegativo` | si se recibe menos que el total, el cambio es cero |

### Contraseñas y caja — `PruebasSeguridadYCaja.vb`

| Prueba | Comprueba que |
| --- | --- |
| `LaClaveCorrectaSeAcepta` / `UnaClaveDistintaSeRechaza` | la verificación acepta solo la contraseña correcta |
| `LaMismaClaveDaHashesDistintos_PorLaSal` | dos hashes de la misma contraseña son distintos |
| `ElHashNoContieneLaClave` | la contraseña no aparece en el texto guardado |
| `UnHashDañado_SeRechazaSinError` | un hash mal formado o con base64 inválida devuelve "no" sin lanzar errores |
| `Esperado_FondoMasEfectivoMasEntradasMenosSalidas` | efectivo esperado = fondo + ventas en efectivo + entradas − salidas |
| `TarjetaYTransferencia_NoCuentanEnElCajon` | los pagos con tarjeta y transferencia no suman al efectivo |

### Ticket — `PruebasTicket.vb`

| Prueba | Comprueba que |
| --- | --- |
| `DosColumnas_OcupaExactamenteElAncho` | los renglones de dos columnas llenan el ancho exacto |
| `DosColumnas_CortaElTextoIzquierdoSiNoCabe` | un texto largo se corta en lugar de desbordar |
| `Centrar_NoPasaDelAncho` | el texto centrado no se pasa del papel |
| `NingunRenglonPasaDelAnchoDelPapel` | ningún renglón pasa de 32 caracteres (58 mm) ni de 48 (80 mm) |
| `LlevaNumeroTotalYCambio` | el ticket muestra número de factura, total y cambio |
| `ConTarjeta_NoMuestraRecibidoNiCambio` | con tarjeta no aparecen "Recibido" ni "Cambio" |
| `UnaVentaAnulada_LoDiceEnElTicket` | la reimpresión de una venta anulada lo indica |

### Base de datos — `PruebasBaseDeDatos.vb`

| Prueba | Comprueba que |
| --- | --- |
| `ElEsquemaSePuedeAplicarDosVeces` | crear el esquema sobre una base existente no falla ni duplica |
| `LosUsuariosDeDemostracionDebenCambiarLaClave` | `admin` y `cajero` empiezan con cambio de contraseña obligatorio |
| `GuardarVenta_DescuentaStockYAnotaElKardex` | una venta descuenta stock y deja el movimiento "Venta" |
| `SinStockSuficiente_NoSeGuardaNada` | si una línea no tiene stock, no se guarda ninguna parte de la venta |
| `DosVentas_TienenNumerosDistintos` | cada venta recibe su propio número |
| `Anular_DevuelveElStockYNoSePuedeRepetir` | anular devuelve el stock y una segunda anulación se rechaza |
| `UnEmpleado_NoPuedeAnular` | un empleado no puede anular ventas |
| `ElRolSeLeeDeLaBase_NoDeLaMemoria` | si el rol cambia en la base, el permiso cambia al momento |
| `UnAdministradorDesactivado_PierdeElPermiso` | un administrador desactivado ya no puede hacer acciones de administrador |
| `UnEmpleado_PuedeRecibirMercaderiaPeroNoAjustar` | un empleado puede registrar entradas pero no ajustes |
| `UnAjuste_NoPuedeDejarStockNegativo` | un ajuste que dejaría el stock negativo se rechaza |
| `EditarElStockDeUnProducto_QuedaEnElKardex` | editar el stock deja un movimiento "Ajuste" |
| `EditarUnProductoQueNoExiste_DevuelveFalse` | actualizar un producto inexistente no crea uno nuevo |
| `Caja_ElEsperadoSumaSoloElEfectivoDelTurno` | el resumen de caja suma solo el efectivo del turno abierto |

## Qué no cubren las pruebas automáticas

- Las pantallas (WinForms). Se revisan a mano, recorriendo cada pantalla con datos de demostración, también en modo de alto contraste.
- La impresión física en una impresora térmica.
- El lector con celular en un teléfono real.

## Agregar una prueba

1. Ponga la lógica en `Datos/` o en una clase sin dependencias de la pantalla (como `TotalesVenta`), para poder probarla sin abrir formularios.
2. Agregue un método `<TestMethod>` en el archivo que corresponda, con un nombre que diga lo que se espera (`Situacion_Resultado`).
3. Si necesita MySQL, póngalo en `PruebasBaseDeDatos.vb`: ese archivo ya prepara y borra la base temporal y omite las pruebas cuando no hay servidor.
