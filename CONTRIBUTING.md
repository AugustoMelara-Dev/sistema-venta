# Cómo contribuir

¡Gracias por querer mejorar el Sistema de Venta! Este documento explica cómo reportar un error, proponer una mejora y enviar un cambio.

## Antes de empezar

- El sistema está pensado para **tiendas de Honduras**: facturación con CAI del SAR, ISV 15 % y 18 %, lempiras. Los cambios para otros países no entran en este repositorio; para eso puede hacer un fork (la licencia MIT lo permite).
- Lea [`bible.md`](bible.md) (qué tiene que sentirse excelente y por qué) y la [documentación técnica](docs/arquitectura.md).
- Para cambios grandes, abra primero un *issue* y conversemos el enfoque.

## Reportar un error

Use la plantilla **Error** en [Issues](../../issues/new/choose) e incluya:

- La versión (**F1 → Acerca de**) y la versión de Windows.
- Los pasos para que vuelva a pasar, qué esperaba y qué pasó.
- Si puede, el archivo de diagnóstico (**F1 → Guardar diagnóstico**). Revíselo antes de adjuntarlo: no suba datos de clientes reales.

Los problemas de seguridad **no** se reportan en Issues: vea [SECURITY.md](SECURITY.md).

## Preparar el entorno

1. Windows 10 u 11 con **Visual Studio 2022 o posterior** (carga de trabajo *Desarrollo de escritorio de .NET*).
2. **MySQL o MariaDB** en `localhost:3306` con `root` sin clave (lo más fácil: [XAMPP](https://www.apachefriends.org/)). Las pruebas crean y borran su propia base temporal; nunca tocan `sistema_venta`.
3. Clone el repositorio y corra la verificación completa:

```powershell
.\verificar.ps1
```

Compila en Release, corre todas las pruebas (MySQL obligatorio) y busca secretos en lo que va a git. Sin MySQL: `.\verificar.ps1 -Rapido`. Solo algunas pruebas: `.\verificar.ps1 -Filtro "FullyQualifiedName~PruebasTotales"`.

## Reglas del código

- **Primero la prueba.** Cada arreglo llega con una prueba que falla sin el arreglo y pasa con él. No se borran ni se debilitan pruebas.
- **Las pantallas se prueban fuera de la pantalla.** `Pruebas/PruebasPantallas.vb` abre cada pantalla en 1024x768, 1366x768 y 1920x1080 y busca textos cortados, controles encimados y campos sin nombre. Un cambio de interfaz no puede agregar problemas a esa revisión.
- **Ningún total sale de la pantalla:** los importes, impuestos y numeración se calculan en `Datos/`.
- Los archivos `.vb` van con finales de línea **CRLF** y **UTF-8 con BOM**.
- En la interfaz se trata al usuario de **usted** ("Pulse F12").
- Nunca suba claves, certificados (`.pfx`, `.p12`, `.snk`), `.env` ni `config.ini`.

## Commits y pull requests

- Resumen con el formato `Área: qué cambia`, de 72 caracteres o menos, en español. Por ejemplo: `Caja: el corte descuenta las devoluciones del turno`.
- En el cuerpo, el porqué del cambio y la prueba que lo cubre.
- Un pull request por tema, con `.\verificar.ps1` en verde. Complete la plantilla del pull request.
- Si el cambio se nota para el usuario, agréguelo en `CHANGELOG.md`, bajo `## [Sin publicar]`.

## Licencia

Al contribuir, acepta que su aporte se publique con la [licencia MIT](LICENSE) del proyecto.
