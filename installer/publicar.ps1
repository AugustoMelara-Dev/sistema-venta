# Arma el instalador en esta computadora y, con -Publicar, lo sube como BORRADOR al
# repositorio público de descargas (AugustoMelara-Dev/sistema-venta-pos).
#
# Uso (desde la carpeta del repositorio, en PowerShell):
#   .\installer\publicar.ps1             solo compila y arma el instalador (no sube nada)
#   .\installer\publicar.ps1 -Publicar   además lo sube como borrador (necesita gh con sesión iniciada)
#
# Antes: suba AssemblyVersion, pase lo de [Sin publicar] del CHANGELOG a "## [x.y.z] — fecha"
# y corra las pruebas. Nadie recibe la versión hasta que se publique el borrador en GitHub.
# Compila en una carpeta temporal, así que no choca con el programa abierto.
param([switch]$Publicar)

$ErrorActionPreference = "Stop"
$Descargas = "AugustoMelara-Dev/sistema-venta-pos"
$raiz = Split-Path $PSScriptRoot
$trabajo = Join-Path $env:TEMP "SistemaDeVenta-publicar"
$app = Join-Path $trabajo "app"
$salida = Join-Path $trabajo "salida"
Remove-Item $trabajo -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $app, $salida | Out-Null

# 1. Compilar (Release) con el MSBuild de Visual Studio.
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$msbuild = & $vswhere -latest -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\MSBuild.exe" | Select-Object -First 1
if (-not $msbuild) { throw "No se encontró MSBuild de Visual Studio." }
& $msbuild (Join-Path $raiz "Proyecto Sistema de Venta\Proyecto Sistema de Venta.vbproj") -restore `
    -p:Configuration=Release "-p:OutDir=$app\" -v:m -nologo
if ($LASTEXITCODE -ne 0) { throw "La compilación falló." }

$v = [Version](Get-Item (Join-Path $app "Proyecto Sistema de Venta.exe")).VersionInfo.FileVersion
$version = "{0}.{1}.{2}" -f $v.Major, $v.Minor, $v.Build

# 2. Armar el instalador y su suma SHA-256.
$iscc = @("$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe") |
    Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw "No se encontró Inno Setup 6 (ISCC.exe)." }
& $iscc "/DSourceDir=$app" "/O$salida" (Join-Path $PSScriptRoot "SistemaDeVenta.iss") | Out-Null
if ($LASTEXITCODE -ne 0) { throw "Inno Setup falló." }
$nombre = "SistemaDeVenta-Setup-$version.exe"
$setup = Join-Path $salida $nombre
$suma = (Get-FileHash $setup -Algorithm SHA256).Hash.ToLowerInvariant()
"$suma  $nombre" | Out-File -FilePath "$setup.sha256" -Encoding ascii -NoNewline
"Instalador: $setup"
"SHA-256:    $suma"

if (-not $Publicar) { return }

# 3. Notas: la sección "## [x.y.z]" del CHANGELOG (es lo que el programa muestra antes de actualizar).
$seccion = New-Object System.Collections.Generic.List[string]
$dentro = $false
foreach ($r in Get-Content (Join-Path $raiz "CHANGELOG.md") -Encoding utf8) {
    if ($r -like "## *") { if ($dentro) { break }; $dentro = $r -like "## ``[$version``]*"; continue }
    if ($dentro) { $seccion.Add($r) }
}
if ($seccion.Count -eq 0) { throw "El CHANGELOG no tiene la sección ## [$version]." }
$seccion.Add("")
$seccion.Add("[Privacidad](https://github.com/$Descargas/blob/main/privacidad.txt)")
$notas = Join-Path $trabajo "notas.md"
($seccion -join "`n").Trim() | Out-File $notas -Encoding utf8

# 4. Subir como borrador al repositorio de descargas.
gh release create "v$version" $setup "$setup.sha256" -R $Descargas --target main --draft `
    --title "Sistema de Venta $version" --notes-file $notas
if ($LASTEXITCODE -ne 0) { throw "No se pudo crear el borrador en $Descargas." }
"Borrador creado en https://github.com/$Descargas/releases (revíselo y publíquelo)."
