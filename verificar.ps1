<#
.SYNOPSIS
    Compila y prueba el Sistema de Venta como se haría antes de publicar.

.DESCRIPTION
    1. Busca MSBuild de Visual Studio con vswhere (no está en el PATH).
    2. Restaura y compila el programa en Release con MSBuild.
    3. Compila y corre las pruebas con dotnet (sin volver a compilar el programa).
       Con MySQL obligatorio (SISTEMAVENTA_PRUEBAS_EXIGIR=1): si no hay servidor, fallan.
    4. Revisa que ningún archivo con secretos esté en git o a punto de subirse.
    5. Imprime el resumen (totales, pasan, fallan, omitidas) y sale con 1 si algo falló.

.PARAMETER Rapido
    Solo compila y corre las pruebas que no usan MySQL.

.PARAMETER Filtro
    Filtro de dotnet test para correr solo algunas pruebas (por ejemplo "FullyQualifiedName~PruebasPantallas").

.EXAMPLE
    .\verificar.ps1
    .\verificar.ps1 -Rapido
#>
param(
    [switch]$Rapido,
    [string]$Filtro = ""
)

$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$fallas = New-Object System.Collections.Generic.List[string]

function Paso([string]$texto) { Write-Host ""; Write-Host "== $texto" -ForegroundColor Cyan }

# 1. MSBuild
Paso "Buscando MSBuild"
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
if (-not (Test-Path -LiteralPath $vswhere)) { throw "No está vswhere.exe: hace falta Visual Studio con 'Desarrollo de escritorio de .NET'." }
$msbuild = & $vswhere -latest -prerelease -products * -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
if (-not $msbuild) { throw "vswhere no encontró MSBuild." }
Write-Host $msbuild

# 2. Programa
Paso "Compilando el programa (Release)"
& $msbuild 'Proyecto Sistema de Venta\Proyecto Sistema de Venta.vbproj' -restore /p:Configuration=Release /m /v:m /nologo
if ($LASTEXITCODE -ne 0) { $fallas.Add("La compilación del programa falló.") }

# 3. Pruebas
$trx = $null
if ($fallas.Count -eq 0) {
    Paso "Compilando y corriendo las pruebas"
    $resultados = Join-Path $PSScriptRoot 'TestResults\verificar'
    if (Test-Path -LiteralPath $resultados) { Remove-Item -LiteralPath $resultados -Recurse -Force }
    $argumentos = @('test', 'Pruebas\Pruebas.vbproj', '-c', 'Release', '-p:BuildProjectReferences=false',
                    '--logger', 'trx;LogFileName=verificar.trx', '--results-directory', $resultados)
    $filtros = @()
    if ($Rapido) {
        $filtros += 'FullyQualifiedName!~PruebasBaseDeDatos'
        $filtros += 'FullyQualifiedName!~PruebasPantallas'
        $filtros += 'TestCategory!=MySql'
    } else {
        $env:SISTEMAVENTA_PRUEBAS_EXIGIR = '1'
    }
    if ($Filtro) { $filtros += $Filtro }
    if ($filtros.Count -gt 0) { $argumentos += @('--filter', ($filtros -join '&')) }
    & dotnet @argumentos
    $codigoPruebas = $LASTEXITCODE
    $trx = Get-ChildItem -LiteralPath $resultados -Filter '*.trx' -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $trx) { $fallas.Add("Las pruebas no dejaron resultados (¿no compilaron?).") }
    elseif ($codigoPruebas -ne 0) { $fallas.Add("Hay pruebas que fallan.") }
}

# 4. Secretos
Paso "Buscando secretos en lo que va a git"
$patrones = '\.(pfx|p12|snk|key|pem)$|(^|/)\.env(\..*)?$|(^|/)config\.ini$'
$enGit = @(git ls-files) + @(git diff --cached --name-only) + @(git ls-files --others --exclude-standard)
$peligro = $enGit | Where-Object { $_ -match $patrones } | Sort-Object -Unique
if ($peligro) { $fallas.Add("Archivos con secretos en git o sin ignorar: " + ($peligro -join ', ')) }
$conClave = git grep -I -l -E 'BEGIN (RSA |EC |OPENSSH )?PRIVATE KEY' 2>$null
if ($conClave) { $fallas.Add("Claves privadas dentro de archivos: " + ($conClave -join ', ')) }
if (-not $peligro -and -not $conClave) { Write-Host "Sin secretos." }

# 5. Resumen
Paso "Resumen"
if ($trx) {
    [xml]$x = Get-Content -LiteralPath $trx.FullName -Raw
    $c = $x.TestRun.ResultSummary.Counters
    $omitidas = [int]$c.notExecuted + [int]$c.inconclusive
    "Pruebas totales: {0}  Pasan: {1}  Fallan: {2}  Omitidas: {3}" -f $c.total, $c.passed, $c.failed, $omitidas
    if (-not $Rapido -and $omitidas -gt 0) { $fallas.Add("Hay $omitidas pruebas omitidas con MySQL obligatorio.") }
}
if ($fallas.Count -gt 0) {
    $fallas | ForEach-Object { Write-Host "FALLA: $_" -ForegroundColor Red }
    exit 1
}
Write-Host "VERIFICACION EN VERDE" -ForegroundColor Green
exit 0
