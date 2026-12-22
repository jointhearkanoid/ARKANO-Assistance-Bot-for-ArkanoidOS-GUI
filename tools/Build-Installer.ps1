#Requires -Version 5.1
<#
.SYNOPSIS
    Genera los instaladores de ARKANO con Inno Setup: versión GUI y versión Code-Only, para
    Windows 11, 10, 8.1 y 7.

.DESCRIPTION
    1. Prepara los archivos de cada edición:
       - GUI para Windows 11 y 10: dotnet publish de la app WinUI 3 (x64, autocontenida), sin los
         idiomas de WinUI que no se usan ni los .pdb.
       - GUI para Windows 8.1 y 7: la app WPF sobre .NET Framework 4.8 (tools\Build-Legacy.ps1).
       - Code-Only: el bot de consola (ARKANO.cmd, ARKANO.ps1 y src\) más el icono. Con -CodeOnlyRepo,
         cada instalador sale de la rama de su sistema (arkano-windows-11, -10, -8.1 y -7) y lleva la
         versión del bot; sin él, usa la copia común de src\ArkanoBot.App\Bot.
    2. Compila installer\ARKANO.iss con ISCC.exe (Inno Setup 6) una vez por edición y sistema.

    Resultado, en artifacts\installers\:
      ARKANO-Assistance-Bot-ArkOS-Installer[_GUI]_Win11_x64.exe
      ARKANO-Assistance-Bot-ArkOS-Installer[_GUI]_Win10_x64.exe
      ARKANO-Assistance-Bot-ArkOS-Installer[_GUI]_Win8.1_universal-arch_OnlyPro.exe
      ARKANO-Assistance-Bot-ArkOS-Installer[_GUI]_Win7_universal-arch_Multi_Edition.exe

.EXAMPLE
    .\tools\Build-Installer.ps1
.EXAMPLE
    .\tools\Build-Installer.ps1 -Editions GUI -Targets Win11, Win10
.EXAMPLE
    .\tools\Build-Installer.ps1 -Editions CodeOnly -CodeOnlyRepo ..\ARKANO-Assistance-Bot
.EXAMPLE
    .\tools\Build-Installer.ps1 -SkipInstaller      # sólo prepara los archivos (no necesita Inno Setup)
#>
param(
    [ValidateSet('GUI', 'CodeOnly')][string[]]$Editions = @('GUI', 'CodeOnly'),
    [ValidateSet('Win11', 'Win10', 'Win8.1', 'Win7')][string[]]$Targets = @('Win11', 'Win10', 'Win8.1', 'Win7'),
    # Clon del repositorio ARKANO-Assistance-Bot (se usan sus ramas, no los archivos sin confirmar).
    [string]$CodeOnlyRepo,
    [switch]$SkipInstaller
)
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$project = Join-Path $repo 'src\ArkanoBot.App\ArkanoBot.App.csproj'
$botDir = Join-Path $repo 'src\ArkanoBot.App\Bot'
$icon = Join-Path $repo 'src\ArkanoBot.App\Assets\ArkanoBot.ico'
$artifacts = Join-Path $repo 'artifacts'
$installers = Join-Path $artifacts 'installers'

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

function Assert-Files([string]$Dir, [string[]]$Required, [string]$What) {
    $missing = $Required | Where-Object { -not (Test-Path -LiteralPath (Join-Path $Dir $_)) }
    if ($missing) { throw "Faltan archivos en $What`: $($missing -join ', ')" }
}

function Assert-RequiresAdmin([string]$Exe) {
    # La compilación de desarrollo (sin UAC) nunca debe acabar en un instalador.
    $text = [Text.Encoding]::UTF8.GetString([IO.File]::ReadAllBytes($Exe))
    if ($text -notmatch 'requestedExecutionLevel level="requireAdministrator"') { throw "$Exe no pide Administrador en su manifiesto." }
}

# Carpetas de idioma de WinUI que se conservan (el resto cae en inglés de todos modos).
function Remove-UnusedResources([string]$Dir) {
    # Sólo carpetas de idioma de WinUI: nombre tipo "fr-FR" y contenido exclusivamente de archivos .mui.
    # (No basta con validar el nombre como cultura: Windows acepta casi cualquier palabra, p. ej. "Bot".)
    $removed = 0
    foreach ($d in Get-ChildItem -LiteralPath $Dir -Directory) {
        if ($d.Name -notmatch '^[a-z]{2,3}(-[A-Za-z0-9]{2,8})*$' -or $d.Name -match '^(es|en)(-|$)') { continue }
        $content = @(Get-ChildItem -LiteralPath $d.FullName -Recurse -Force)
        $onlyMui = ($content.Count -gt 0) -and -not ($content | Where-Object { $_.PSIsContainer -or $_.Extension -ne '.mui' })
        if ($onlyMui) { Remove-Item -LiteralPath $d.FullName -Recurse -Force; $removed++ }
    }
    Get-ChildItem -LiteralPath $Dir -Filter '*.pdb' -File -Recurse | Remove-Item -Force
    return $removed
}

function Write-Size([string]$Dir) {
    $files = Get-ChildItem -LiteralPath $Dir -Recurse -File
    Write-Host ("   {0} archivos, {1:N1} MB" -f $files.Count, (($files | Measure-Object Length -Sum).Sum / 1MB))
}

# --- 1. Archivos de cada edición ---------------------------------------------------------------
$sources = @{}
$versions = @{}

if ($Editions -contains 'GUI' -and ($Targets | Where-Object { $_ -in 'Win11', 'Win10' })) {
    $dir = Join-Path $artifacts 'publish\gui-winui-x64'
    Write-Host "== GUI (WinUI 3, Windows 10/11): publicando ARKANO $version para x64..." -ForegroundColor Cyan
    if (Test-Path -LiteralPath $dir) { Remove-Item -LiteralPath $dir -Recurse -Force }
    & dotnet publish $project -c Release '-p:Platform=x64' -r win-x64 -o $dir -nologo -v:q
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish falló (código $LASTEXITCODE)." }
    $removed = Remove-UnusedResources $dir
    Write-Host "   $removed idiomas de WinUI quitados"
    Write-Size $dir
    Assert-Files $dir @('ARKANO.exe', 'Bot\ARKANO.ps1', 'Bot\src\modules\Arkano.Core.psm1', 'Modules\Microsoft.PowerShell.Management', 'Assets\ArkanoBot.ico') 'la GUI WinUI'
    Assert-RequiresAdmin (Join-Path $dir 'ARKANO.exe')
    $sources['GUI|Win11'] = $dir
    $sources['GUI|Win10'] = $dir
}

if ($Editions -contains 'GUI' -and ($Targets | Where-Object { $_ -in 'Win8.1', 'Win7' })) {
    Write-Host "== GUI (WPF, Windows 7/8.1)..." -ForegroundColor Cyan
    & (Join-Path $PSScriptRoot 'Build-Legacy.ps1')
    $legacyProject = Join-Path $repo 'src\ArkanoBot.Legacy\ArkanoBot.Legacy.csproj'
    $legacyVersion = ([xml](Get-Content -LiteralPath $legacyProject -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
    $dir = Join-Path $artifacts "legacy\ARKANO-Legacy-$legacyVersion"
    Assert-Files $dir @('ARKANO.exe', 'ARKANO.exe.config', 'Wpf.Ui.dll', 'Bot\ARKANO.ps1') 'la GUI WPF'
    Assert-RequiresAdmin (Join-Path $dir 'ARKANO.exe')
    $sources['GUI|Win8.1'] = $dir
    $sources['GUI|Win7'] = $dir
}

if ($Editions -contains 'CodeOnly') {
    $required = @('ARKANO.cmd', 'ARKANO.ps1', 'ArkanoBot.ico', 'src\modules\Arkano.Core.psm1', 'src\data\tweaks.json', 'src\assets\reg_files')
    if ($CodeOnlyRepo) {
        $CodeOnlyRepo = (Resolve-Path -LiteralPath $CodeOnlyRepo).Path
        foreach ($t in $Targets) {
            $system = $t -replace '^Win', ''
            $branch = "arkano-windows-$system"
            $dir = Join-Path $artifacts "publish\codeonly-$t"
            $zip = "$dir.zip"
            Write-Host "== Code-Only para $t (rama $branch)..." -ForegroundColor Cyan
            foreach ($p in $dir, $zip) { if (Test-Path -LiteralPath $p) { Remove-Item -LiteralPath $p -Recurse -Force } }
            New-Item -ItemType Directory -Force -Path (Split-Path $dir) | Out-Null
            & git -C $CodeOnlyRepo archive --format=zip -o $zip $branch ARKANO.cmd ARKANO.ps1 CHANGELOG.md LICENSE src
            if ($LASTEXITCODE -ne 0) { throw "No pude leer la rama $branch de $CodeOnlyRepo." }
            Expand-Archive -LiteralPath $zip -DestinationPath $dir
            Remove-Item -LiteralPath $zip
            Copy-Item -LiteralPath $icon -Destination $dir
            Assert-Files $dir ($required + 'src\data\target.json') "la rama $branch"
            $declared = (Get-Content -LiteralPath (Join-Path $dir 'src\data\target.json') -Raw -Encoding UTF8 | ConvertFrom-Json).system
            if ($declared -ne $system) { throw "La rama $branch declara el sistema '$declared' en target.json, no '$system'." }
            $core = Get-Content -LiteralPath (Join-Path $dir 'src\modules\Arkano.Core.psm1') -Raw -Encoding UTF8
            if ($core -notmatch "Version\s+=\s+'(\d+\.\d+\.\d+)'") { throw "No encontré la versión del bot en la rama $branch." }
            $versions["CodeOnly|$t"] = $Matches[1]
            Write-Host "   versión $($Matches[1])"
            Write-Size $dir
            $sources["CodeOnly|$t"] = $dir
        }
    }
    else {
        $dir = Join-Path $artifacts 'publish\codeonly'
        Write-Host "== Code-Only (bot de consola en PowerShell)..." -ForegroundColor Cyan
        if (-not (Test-Path -LiteralPath (Join-Path $botDir 'ARKANO.cmd'))) {
            throw "Falta Bot\ARKANO.cmd: sincroniza el bot con .\tools\Sync-Bot.ps1 -BotPath <ruta del bot de consola>."
        }
        if (Test-Path -LiteralPath $dir) { Remove-Item -LiteralPath $dir -Recurse -Force }
        Copy-Item -LiteralPath $botDir -Destination $dir -Recurse
        Copy-Item -LiteralPath $icon -Destination $dir
        Assert-Files $dir $required 'la versión Code-Only'
        Write-Size $dir
        foreach ($t in $Targets) { $sources["CodeOnly|$t"] = $dir }
    }
}

if ($SkipInstaller) { Write-Host 'Archivos preparados (sin instaladores: -SkipInstaller).' -ForegroundColor Green; return }

# --- 2. Instaladores ----------------------------------------------------------------------------
New-Item -ItemType Directory -Force -Path $installers | Out-Null
$script = Join-Path $repo 'installer\ARKANO.iss'
$built = @()
foreach ($edition in $Editions) {
    foreach ($target in $Targets) {
        $source = $sources["$edition|$target"]
        Write-Host "== Instalador $edition para $target..." -ForegroundColor Cyan
        $appVersion = $versions["$edition|$target"]; if (-not $appVersion) { $appVersion = $version }
        $before = Get-Date
        & $iscc /Q "/DEdition=$edition" "/DTarget=$target" "/DAppVersion=$appVersion" "/DSourceDir=$source" "/DOutputDir=$installers" $script
        if ($LASTEXITCODE -ne 0) { throw "Inno Setup falló para $edition / $target (código $LASTEXITCODE)." }
        $setup = Get-ChildItem -LiteralPath $installers -Filter '*.exe' | Where-Object { $_.LastWriteTime -ge $before } | Sort-Object LastWriteTime | Select-Object -Last 1
        $built += [pscustomobject]@{ Edición = $edition; Sistema = $target; Versión = $appVersion; Instalador = $setup.Name; MB = [Math]::Round($setup.Length / 1MB, 1) }
    }
}
$built | Format-Table -AutoSize | Out-String | Write-Host
Write-Host "Instaladores en $installers" -ForegroundColor Green
