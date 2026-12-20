#Requires -Version 5.1
<#
.SYNOPSIS
    Publica la GUI de ARKANO y genera su instalador con Inno Setup, para cada arquitectura.

.DESCRIPTION
    1. dotnet publish en Release, autocontenido (no necesita .NET ni el Windows App SDK instalados).
    2. Quita los recursos de idiomas de WinUI que la app no usa (se conservan español e inglés) y los .pdb.
    3. Compila installer\ARKANO.iss con ISCC.exe (Inno Setup 6).

    Resultado: artifacts\installer\ARKANO-Setup-<versión>-<arquitectura>.exe

.EXAMPLE
    .\tools\Build-Installer.ps1
.EXAMPLE
    .\tools\Build-Installer.ps1 -Architectures x64 -SkipInstaller
#>
param(
    [ValidateSet('x64', 'arm64', 'x86')][string[]]$Architectures = @('x64', 'arm64', 'x86'),
    # Sólo publica (no necesita Inno Setup).
    [switch]$SkipInstaller
)
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$project = Join-Path $repo 'src\ArkanoBot.App\ArkanoBot.App.csproj'
$artifacts = Join-Path $repo 'artifacts'

$version = ([xml](Get-Content -LiteralPath $project -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
if (-not $version) { throw 'No encontré <Version> en el .csproj.' }

$iscc = $null
if (-not $SkipInstaller) {
    $candidates = @(
        (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'),
        (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe'),
        (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe')
    )
    $iscc = $candidates | Where-Object { $_ -and (Test-Path -LiteralPath $_) } | Select-Object -First 1
    if (-not $iscc) { throw 'No encontré Inno Setup 6 (ISCC.exe). Instálalo con: winget install --id JRSoftware.InnoSetup -e' }
}

# Carpetas de idioma de WinUI que se conservan (el resto cae en inglés de todos modos).
function Test-KeepCulture([string]$Name) { return ($Name -match '^(es|en)(-|$)') }

function Remove-UnusedResources([string]$Dir) {
    # Sólo carpetas de idioma de WinUI: nombre tipo "fr-FR" y contenido exclusivamente de archivos .mui.
    # (No basta con validar el nombre como cultura: Windows acepta casi cualquier palabra, p. ej. "Bot".)
    $removed = 0
    foreach ($d in Get-ChildItem -LiteralPath $Dir -Directory) {
        if ($d.Name -notmatch '^[a-z]{2,3}(-[A-Za-z0-9]{2,8})*$' -or (Test-KeepCulture $d.Name)) { continue }
        $content = @(Get-ChildItem -LiteralPath $d.FullName -Recurse -Force)
        $onlyMui = ($content.Count -gt 0) -and -not ($content | Where-Object { $_.PSIsContainer -or $_.Extension -ne '.mui' })
        if ($onlyMui) { Remove-Item -LiteralPath $d.FullName -Recurse -Force; $removed++ }
    }
    Get-ChildItem -LiteralPath $Dir -Filter '*.pdb' -File | Remove-Item -Force
    return $removed
}

foreach ($arch in $Architectures) {
    $platform = @{ x64 = 'x64'; arm64 = 'ARM64'; x86 = 'x86' }[$arch]
    $rid = "win-$arch"
    $publishDir = Join-Path $artifacts "publish\$rid"
    Write-Host "== ${arch}: publicando ARKANO $version ($rid)..." -ForegroundColor Cyan
    if (Test-Path -LiteralPath $publishDir) { Remove-Item -LiteralPath $publishDir -Recurse -Force }
    & dotnet publish $project -c Release "-p:Platform=$platform" -r $rid -o $publishDir -nologo -v:q
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish falló para $arch (código $LASTEXITCODE)." }

    $removed = Remove-UnusedResources $publishDir
    $files = Get-ChildItem -LiteralPath $publishDir -Recurse -File
    Write-Host ("   {0} idiomas quitados; {1} archivos, {2:N1} MB" -f $removed, $files.Count, (($files | Measure-Object Length -Sum).Sum / 1MB))

    # Archivos imprescindibles: el motor del bot y los módulos integrados de PowerShell.
    foreach ($required in 'Bot\ARKANO.ps1', 'Bot\src\modules\Arkano.Core.psm1', 'Modules\Microsoft.PowerShell.Management', 'Assets\ArkanoBot.ico') {
        if (-not (Test-Path -LiteralPath (Join-Path $publishDir $required))) { throw "Falta '$required' en la publicación de $arch." }
    }

    # La compilación de desarrollo (sin UAC) nunca debe acabar en un instalador.
    $exeText = [Text.Encoding]::UTF8.GetString([IO.File]::ReadAllBytes((Join-Path $publishDir 'ARKANO.exe')))
    if ($exeText -notmatch 'requestedExecutionLevel level="requireAdministrator"') { throw "ARKANO.exe ($arch) no pide Administrador en su manifiesto." }

    if ($iscc) {
        Write-Host "   Compilando el instalador..."
        & $iscc /Q "/DAppVersion=$version" "/DAppArch=$arch" "/DSourceDir=$publishDir" "/DOutputDir=$(Join-Path $artifacts 'installer')" (Join-Path $repo 'installer\ARKANO.iss')
        if ($LASTEXITCODE -ne 0) { throw "Inno Setup falló para $arch (código $LASTEXITCODE)." }
        $setup = Get-Item -LiteralPath (Join-Path $artifacts "installer\ARKANO-Setup-$version-$arch.exe")
        Write-Host ("   Instalador: {0} ({1:N1} MB)" -f $setup.FullName, ($setup.Length / 1MB)) -ForegroundColor Green
    }
}
