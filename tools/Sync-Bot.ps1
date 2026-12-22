#Requires -Version 5.1
<#
.SYNOPSIS
    Copia el motor del bot de consola (ARKANO.ps1 + src\) dentro de la GUI.

.DESCRIPTION
    La GUI no duplica lógica: ejecuta los mismos módulos de PowerShell del bot de consola
    (Arkano.Core, Arkano.Software, Arkano.Optimization, ...) y sus catálogos y archivos .reg.
    Ejecuta este script cada vez que actualices el bot de consola.

.EXAMPLE
    .\tools\Sync-Bot.ps1 -BotPath 'C:\ruta\al\ARKANO-Assistance-Bot'
#>
param(
    [Parameter(Mandatory = $true)][string]$BotPath
)
$ErrorActionPreference = 'Stop'
$target = Join-Path $PSScriptRoot '..\src\ArkanoBot.App\Bot'
if (-not (Test-Path -LiteralPath (Join-Path $BotPath 'ARKANO.ps1'))) { throw "No encontré ARKANO.ps1 en '$BotPath'." }

if (Test-Path -LiteralPath $target) { Remove-Item -LiteralPath $target -Recurse -Force }
New-Item -ItemType Directory -Path $target | Out-Null
Copy-Item -LiteralPath (Join-Path $BotPath 'ARKANO.ps1') -Destination $target
# ARKANO.cmd: lanzador de la versión Code-Only (la instala tools\Build-Installer.ps1).
Copy-Item -LiteralPath (Join-Path $BotPath 'ARKANO.cmd') -Destination $target
Copy-Item -LiteralPath (Join-Path $BotPath 'src') -Destination $target -Recurse
foreach ($f in 'LICENSE', 'CHANGELOG.md') {
    $p = Join-Path $BotPath $f
    if (Test-Path -LiteralPath $p) { Copy-Item -LiteralPath $p -Destination $target }
}
$count = (Get-ChildItem -LiteralPath $target -Recurse -File).Count
Write-Host "Bot sincronizado: $count archivos copiados en $((Resolve-Path $target).Path)" -ForegroundColor Green
