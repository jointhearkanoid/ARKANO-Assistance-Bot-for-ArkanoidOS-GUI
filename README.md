# ARKANO Assistance Bot for ArkanoidOS (GUI) 🤖

Versión con interfaz gráfica del **ARKANO Assistance Bot for ArkanoidOS**, construida con **WinUI 3 (Windows App SDK)** y el sistema de diseño **Fluent** de Windows 11.

La GUI no duplica la lógica del bot: aloja un motor de **PowerShell 7** dentro de la aplicación y ejecuta los mismos módulos (`Arkano.*.psm1`), catálogos (`software.json`, `tweaks.json`) y archivos `.reg` de la versión de consola.

## Requisitos para usarla
* Windows 10 versión 1809 (build 17763) o superior, o Windows 11 — x64, x86 o ARM64.
* Privilegios de Administrador (igual que la versión de consola).
* No necesita instalar .NET ni el Windows App SDK: la aplicación es *autocontenida*.

> ArkanoidOS basado en Windows 7 / 8.1 sigue usando la versión de consola del bot.

## Desarrollo

### Herramientas
* Visual Studio 2026 con las cargas de trabajo **"Desarrollo de aplicaciones WinUI"** y **"Desarrollo de escritorio de .NET"**.
* .NET SDK 10 o posterior (se instala con Visual Studio).

### Compilar y ejecutar
Abre `ArkanoBot.slnx` en Visual Studio y pulsa **F5**, o desde la terminal:

```powershell
dotnet build src/ArkanoBot.App/ArkanoBot.App.csproj -c Debug -p:Platform=x64
```

Para probar la interfaz sin el aviso de UAC en cada ejecución (algunas acciones del bot no funcionarán sin Administrador):

```powershell
dotnet build src/ArkanoBot.App/ArkanoBot.App.csproj -c Debug -p:Platform=x64 -p:ArkanoDevNoElevation=true
```

### Actualizar el motor del bot
La carpeta `src/ArkanoBot.App/Bot` contiene una copia del bot de consola. Cuando cambies el bot, sincronízala:

```powershell
.\tools\Sync-Bot.ps1 -BotPath 'C:\ruta\al\ARKANO-Assistance-Bot'
```

### Crear el instalador
El instalador se genera con [Inno Setup 6](https://jrsoftware.org/isinfo.php) (`winget install --id JRSoftware.InnoSetup -e`). El script publica la app en Release para cada arquitectura, quita los idiomas de WinUI que no se usan, comprueba que no falte nada y compila `installer/ARKANO.iss`:

```powershell
.\tools\Build-Installer.ps1                      # x64, ARM64 y x86
.\tools\Build-Installer.ps1 -Architectures x64   # sólo una arquitectura
.\tools\Build-Installer.ps1 -SkipInstaller       # sólo publicar (sin Inno Setup)
```

Los instaladores quedan en `artifacts/installer/ARKANO-Setup-<versión>-<arquitectura>.exe`. Se instalan para todos los usuarios en `Program Files\ARKANO Assistance Bot`, con acceso en el menú Inicio (y en el escritorio, si se elige). Al desinstalar se conservan las copias de seguridad del Registro (`%ProgramData%\ARKANO`) para poder revertir los ajustes.

## Estructura

```
ArkanoBot.slnx
nuget.config                       Origen de paquetes (nuget.org)
tools/Sync-Bot.ps1                 Copia el bot de consola dentro de la app
tools/Build-Installer.ps1          Publica la app y genera los instaladores
installer/ARKANO.iss               Script de Inno Setup
src/ArkanoBot.App/
  App.xaml, MainWindow.xaml        Aplicación y ventana (Mica / Acrylic, barra de título propia)
  Styles/Brand.xaml                Colores e identidad de ARKANO
  Services/
    ArkanoBotService.cs            Puente con el motor de PowerShell y los módulos del bot
    SystemInfoService.cs           Datos del equipo (sólo en local, se renuevan cada hora)
    AppSettings.cs, AppLog.cs      Configuración y registro (%LocalAppData%\ARKANO\GUI)
  Views/Onboarding/                Asistente del primer inicio (carga, bienvenida, funciones, listo)
  Views/ShellPage.xaml             Menú lateral y navegación
  Views/Pages/                     Panel de control, Programas, secciones y Configuración
  Bot/                             Motor del bot de consola (sincronizado)
```

## Estado
- [x] Asistente de primer inicio (según el diseño de Figma)
- [x] Panel de control con especificaciones del equipo
- [x] Programas: catálogo, estado de instalación e instalación
- [x] Personalización
- [x] Optimización (con selector de entradas de cada `.reg`, reversión, programas de inicio y apps preinstaladas)
- [x] Caja de herramientas (salida de sfc, dism, chkdsk, ipconfig... dentro de la app, sin ventanas de consola)
- [x] Protección del sistema
- [x] Probado como Administrador: SFC, aplicar un ajuste personalizado y revertirlo
- [ ] Instalador (Inno Setup)

## Licencia
Apache 2.0. Con ❤ por Rayden_Berzerk409 — HELIOS Tech Labs.
