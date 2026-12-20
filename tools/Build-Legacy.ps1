<#
.SYNOPSIS
    Compila ARKANO para Windows 7 SP1 y 8.1 (WPF sobre .NET Framework 4.8) y lo empaqueta en un .zip.
.DESCRIPTION
    Publica src/ArkanoBot.Legacy en Release (AnyCPU: el mismo paquete sirve para 32 y 64 bits), quita los
    .pdb, comprueba que no falte nada y crea artifacts\legacy\ARKANO-Legacy-<versión>.zip.
.PARAMETER DevNoElevation
    Usa el manifiesto de desarrollo (sin pedir Administrador). Sólo para revisar la interfaz.
#>
[CmdletBinding()]
param(
    [switch]$DevNoElevation
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'src\ArkanoBot.Legacy\ArkanoBot.Legacy.csproj'
$version = ([xml](Get-Content -LiteralPath $project -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
$name = "ARKANO-Legacy-$version"
$outDir = Join-Path $root "artifacts\legacy\$name"
$zip = Join-Path $root "artifacts\legacy\$name.zip"

Write-Host "Publicando $name..." -ForegroundColor Cyan
if (Test-Path -LiteralPath $outDir) { Remove-Item -LiteralPath $outDir -Recurse -Force }
$publishArgs = @('publish', $project, '-c', 'Release', '-o', $outDir, '-nologo', '-v', 'q')
if ($DevNoElevation) { $publishArgs += '-p:ArkanoDevNoElevation=true' }
& dotnet @publishArgs
if ($LASTEXITCODE -ne 0) { throw "dotnet publish falló (código $LASTEXITCODE)." }

Get-ChildItem -LiteralPath $outDir -Recurse -Filter *.pdb | Remove-Item -Force

# Archivos imprescindibles: sin ellos la app no arranca o el motor no encuentra el bot.
$required = 'ARKANO.exe', 'ARKANO.exe.config', 'Wpf.Ui.dll', 'Bot\ARKANO.ps1', 'Bot\src\modules\Arkano.Core.psm1', 'Bot\src\data\tweaks.json'
$missing = $required | Where-Object { -not (Test-Path -LiteralPath (Join-Path $outDir $_)) }
if ($missing) { throw "Faltan archivos en el paquete: $($missing -join ', ')" }

# Nunca debe viajar System.Management.Automation.dll: se usa el de Windows PowerShell del equipo.
if (Test-Path -LiteralPath (Join-Path $outDir 'System.Management.Automation.dll')) {
    throw 'El paquete incluye System.Management.Automation.dll (ensamblado de referencia): no funcionaría.'
}

# Comprobar el nivel de ejecución que pide el manifiesto incrustado en el .exe.
$exeText = [Text.Encoding]::UTF8.GetString([IO.File]::ReadAllBytes((Join-Path $outDir 'ARKANO.exe')))
$expected = if ($DevNoElevation) { 'asInvoker' } else { 'requireAdministrator' }
if ($exeText -notmatch "level=`"$expected`"") { throw "El ejecutable no pide '$expected' en su manifiesto." }

if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
Compress-Archive -Path (Join-Path $outDir '*') -DestinationPath $zip
$sizeMB = [Math]::Round((Get-Item -LiteralPath $zip).Length / 1MB, 1)
Write-Host "Listo: $zip ($sizeMB MB, nivel de ejecución: $expected)" -ForegroundColor Green
