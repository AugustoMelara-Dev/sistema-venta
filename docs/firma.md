# Firma de código

Un instalador sin firmar hace que Windows muestre «Editor desconocido» y que SmartScreen lo frene. Como el proyecto es de código abierto, puede firmarse gratis con **SignPath Foundation**. `release.yml` ya tiene los pasos: solo se activan cuando el repositorio tiene los datos de SignPath.

## Política de firma de código

Firma de código gratuita provista por [SignPath.io](https://about.signpath.io), certificado de [SignPath Foundation](https://signpath.org).

- **Qué se firma:** solo `Proyecto Sistema de Venta.exe` y el instalador `SistemaDeVenta-Setup-x.y.z.exe`, compilados por GitHub Actions desde este repositorio a partir de una etiqueta `v*`. Nada compilado en una computadora personal se firma con este certificado.
- **Quién decide:** Augusto Melara ([@AugustoMelara-Dev](https://github.com/AugustoMelara-Dev)) es autor, revisor y aprobador. Cada versión se aprueba a mano en SignPath antes de firmarse.
- **Revisión del código:** los cambios de otras personas entran solo por pull request, revisados por el autor.
- **Cuentas:** la cuenta de GitHub del autor usa verificación en dos pasos.
- **Privacidad:** el programa no manda datos a otros equipos o servicios, salvo lo que se explica en la [política de privacidad](privacidad.txt).

## Pedir la firma (una sola vez)

1. Antes de pedirla, revise los requisitos actuales en [signpath.org/terms](https://signpath.org/terms). Cuando se preparó esta guía pedían:
   - una licencia de código abierto aprobada por la OSI (este proyecto usa MIT);
   - un proyecto mantenido y con versiones publicadas;
   - que se compile en un sistema de compilación confiable (GitHub Actions);
   - verificación en dos pasos en GitHub;
   - una política de firma publicada, como la de arriba.
2. Asegúrese de que **GitHub Actions corra** en el repositorio. SignPath solo firma lo que compila GitHub. Hoy la cuenta tiene un aviso de pagos en *Settings → Billing and plans*.
3. Llene la solicitud en [signpath.org/apply](https://signpath.org/apply) con el enlace al repositorio.
4. Cuando la aprueben, en SignPath:
   1. Cree el proyecto `sistema-venta`.
   2. Cree una política de firma `release-signing`, con aprobación manual.
   3. Cree dos configuraciones de artefacto: `programa` (un `.zip` con `Proyecto Sistema de Venta.exe`) e `instalador` (un `.zip` con el `.exe` del instalador).
   4. Conecte el repositorio de GitHub como *Trusted Build System*.
5. En GitHub, en el repositorio `sistema-venta`, entre a **Settings → Secrets and variables → Actions** y agregue:
   - **Secreto** `SIGNPATH_API_TOKEN`: el token de API de un usuario de SignPath con permiso para enviar pedidos de firma.
   - **Variable** `SIGNPATH_ORGANIZATION_ID`: el ID de la organización en SignPath.
   - Opcionales, si usó otros nombres: `SIGNPATH_PROJECT_SLUG` y `SIGNPATH_POLICY_SLUG`.

Desde ese momento, cada etiqueta `v*` compila, manda a firmar el programa, arma el instalador, lo manda a firmar y comprueba las dos firmas antes de subirlo al borrador de la versión.

## Con un certificado propio

Si en algún momento usa un certificado comprado, `release.yml` también firma con `signtool`. Para eso agregue los secretos `CODESIGN_CERT` (el `.pfx` en base64) y `CODESIGN_PASSWORD`. Nunca suba el `.pfx` al repositorio.
