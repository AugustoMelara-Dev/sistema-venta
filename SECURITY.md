# Seguridad

## Versiones con soporte

Solo la última versión publicada en [Releases](https://github.com/AugustoMelara-Dev/sistema-venta-pos/releases/latest) recibe arreglos de seguridad. El programa se actualiza desde **F1 → Buscar actualizaciones…**.

## Reportar una vulnerabilidad

**No abra un issue público.** Repórtela en privado desde [Security → Report a vulnerability](../../security/advisories/new) e incluya:

- La versión afectada y la configuración (una caja o varias, MySQL o MariaDB).
- Los pasos para reproducirla y qué permite hacer (por ejemplo, vender sin permiso o leer claves).

Respondemos en un plazo de 7 días. Cuando el arreglo esté publicado, se reconoce a quien lo reportó en el CHANGELOG, si así lo desea.

## Modelo de seguridad

Qué protege el sistema (permisos revisados en la base, PIN de supervisor, bitácora encadenada, contraseñas con PBKDF2, usuario de MySQL con permisos mínimos) y qué no puede proteger está en [docs/seguridad.md](docs/seguridad.md).
