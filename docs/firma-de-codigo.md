# Code signing policy (política de firma de código)

Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

> Mientras SignPath no apruebe el proyecto, los instaladores van **sin firmar**. Cuando lo apruebe, cada versión nueva sale firmada y esta nota se quita.

## Qué se firma

- El programa (`Proyecto Sistema de Venta.exe`) y el instalador (`SistemaDeVenta-Setup-x.y.z.exe`), compilados por GitHub Actions desde este repositorio con [`release.yml`](../.github/workflows/release.yml) al subir una etiqueta `v*`.
- Las bibliotecas de otros proyectos que van dentro del instalador (MySqlConnector, ZXing.Net y las de Microsoft) se incluyen tal como las publican sus autores; no se firman con este certificado.
- Nada que no salga de este repositorio se firma con este certificado.

## Quién participa

| Papel | Quién |
| --- | --- |
| Autores (committers) | [AugustoMelara-Dev](https://github.com/AugustoMelara-Dev) |
| Revisores (todo cambio de otra persona entra por *pull request* revisado) | [AugustoMelara-Dev](https://github.com/AugustoMelara-Dev) |
| Aprobadores (aprueban cada firma, una por versión) | [AugustoMelara-Dev](https://github.com/AugustoMelara-Dev) |

Todos usan verificación en dos pasos en GitHub y en SignPath.

## Privacidad

This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it, except as described in the [privacy policy](privacidad.txt).

En resumen: los datos de la tienda se quedan en su propio servidor; al abrir, el programa pregunta a GitHub cuál es la última versión (sin mandar datos de la tienda), y eso se puede apagar al instalar o en `config.ini`. Vea la [política de privacidad](privacidad.txt) completa, que el instalador muestra antes de instalar.

## Para el mantenedor: cómo se activa

`release.yml` firma solo cuando el repositorio tiene estos valores (GitHub → *Settings → Secrets and variables → Actions*); sin ellos la versión sale sin firmar, igual que antes:

| Tipo | Nombre | Valor |
| --- | --- | --- |
| Variable | `SIGNPATH_ORGANIZATION_ID` | El id de la organización en SignPath |
| Variable | `SIGNPATH_PROJECT_SLUG` | El *slug* del proyecto (si no se pone: `sistema-venta-pos`) |
| Variable | `SIGNPATH_SIGNING_POLICY_SLUG` | La política de firma (si no se pone: `release-signing`) |
| Secreto | `SIGNPATH_API_TOKEN` | El token del usuario de CI de SignPath (con permiso de *submitter*) |

En el proyecto de SignPath hacen falta dos *artifact configurations*, con estos *slugs* y contenido:

`programa`:

```xml
<?xml version="1.0" encoding="utf-8"?>
<artifact-configuration xmlns="http://signpath.io/artifact-configuration/v1">
  <zip-file>
    <pe-file path="Proyecto Sistema de Venta.exe">
      <authenticode-sign/>
    </pe-file>
  </zip-file>
</artifact-configuration>
```

`instalador`:

```xml
<?xml version="1.0" encoding="utf-8"?>
<artifact-configuration xmlns="http://signpath.io/artifact-configuration/v1">
  <zip-file>
    <pe-file path="SistemaDeVenta-Setup-*.exe">
      <authenticode-sign/>
    </pe-file>
  </zip-file>
</artifact-configuration>
```

Cada versión manda dos pedidos de firma (primero el programa, que va dentro del instalador; después el instalador). Cada uno espera hasta una hora a que un aprobador lo apruebe en SignPath. La suma SHA-256 que usa la actualización automática se calcula después, sobre el instalador ya firmado.
