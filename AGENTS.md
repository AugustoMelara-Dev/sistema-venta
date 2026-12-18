# Cómo trabajamos

- Leé `bible.md` antes de empezar. Respondé en español.
- Si un paso no necesita la opinión del dueño, seguí y poné la nota de estado junto con tu siguiente acción. Pará y preguntá solo si no podés seguir sin él (MySQL apagado, una herramienta que habría que instalar, una cuenta o credencial suya) o antes de algo destructivo: borrar datos, reescribir historia, force-push, publicar o tocar algo fuera de este repo.
- Ningún arreglo sin una prueba que falle primero. No borres ni debilites pruebas.
- No abras ventanas visibles en el escritorio del dueño ni le robes el foco: las pantallas se prueban fuera de la pantalla (`Pruebas/PruebasPantallas.vb`).
- Push, merge, etiquetas y `installer/publicar.ps1` esperan el OK del dueño. Nunca push a `main`.
- Commits con el correo noreply `220602102+AugustoMelara-Dev@users.noreply.github.com`, sin `Co-Authored-By`. Resumen `Área: qué cambia` (72 caracteres o menos) y un cuerpo con el porqué y la prueba que lo cubre.
- Cada corrida termina con: **Bloqueado por mí** / **Cambió** / **Encontré**, con números reales.

# Comandos

- Verificar todo (Release, pruebas con MySQL obligatorio, secretos): `.\verificar.ps1`
- Rápido, sin MySQL: `.\verificar.ps1 -Rapido`
- Solo algunas pruebas: `.\verificar.ps1 -Filtro "FullyQualifiedName~PruebasPantallas"`
- MySQL de las pruebas: XAMPP en `localhost:3306`, `root` sin clave. Variables: `SISTEMAVENTA_PRUEBAS_SERVIDOR`, `_PUERTO`, `_USUARIO`, `_CLAVE`, `_BASE` (una base por worktree) y `_EXIGIR=1`.

# Trampas

- `dotnet build` no compila el programa (proyecto de VB de estilo antiguo): se compila con MSBuild, que no está en el PATH. `verificar.ps1` lo busca con `vswhere`. MSBuild tampoco compila `Pruebas.vbproj` en esta máquina (no resuelve `Microsoft.NET.Sdk`): las pruebas se compilan con `dotnet` y `-p:BuildProjectReferences=false`.
- Los `.vb` van con finales CRLF y BOM UTF-8. `sed -i` los pasa a LF: editá con la herramienta de edición o normalizá después.
- Las pruebas nunca usan el `config.ini` real: `Pruebas/Entorno.vb` pone `SISTEMAVENTA_CONFIG` en una carpeta temporal. Cualquier prueba nueva que toque `AppConfig` depende de eso.
- Muchos diálogos se arman por código dentro de un módulo (`Using f As New Form()` … `ShowDialog`), no en un `.Designer.vb`.
- En la interfaz se trata al usuario de usted ("Pulse F12"), aunque los documentos internos estén en voseo.
- GitHub Actions, cuando el repo era privado, terminaba en `startup_failure` sin correr: es de la cuenta. La verdad es `verificar.ps1` local.
- En la carpeta del programa hay un `.pfx` ignorado por git: no se lee, no se mueve, no se sube.

# Decisiones que no están en el código

- Solo Honduras. Código abierto (licencia MIT). El archivo sigue siendo `Proyecto Sistema de Venta.exe`.
- `Actualizaciones.Repositorio` apunta a `sistema-venta-pos` (público, solo descargas) y no se cambia: las cajas instaladas dependen de ese nombre.
- Las versiones se publican con `installer/publicar.ps1 -Publicar` (lo corre solo el dueño).
- El trabajo de la consolidación 1.5.0 (misión, tareas, hallazgos, informe) está en el historial de git, en `docs/consolidacion/` hasta la 1.5.1.
