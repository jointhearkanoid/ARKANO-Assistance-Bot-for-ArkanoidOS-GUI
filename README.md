# ARKANO Assistance Bot for ArkanoidOS (GUI) 🤖

Versión con interfaz gráfica del **ARKANO Assistance Bot for ArkanoidOS**, construida con **WinUI 3 (Windows App SDK)** y el sistema de diseño **Fluent** de Windows 11.

La GUI no duplica la lógica del bot: aloja un motor de **PowerShell 7** dentro de la aplicación y ejecuta los mismos módulos (`Arkano.*.psm1`), catálogos (`software.json`, `tweaks.json`) y archivos `.reg` de la versión de consola.

## Descarga ⬇️
Hay un instalador por sistema para cada versión, y cada una se publica en su repositorio:
* **Versión GUI**: en los [Releases de este repositorio](https://github.com/jointhearkanoid/ARKANO-Assistance-Bot-for-ArkanoidOS-GUI/releases).
* **Versión Code-Only** (sólo PowerShell, en consola): en los [Releases de ARKANO-Assistance-Bot](https://github.com/jointhearkanoid/ARKANO-Assistance-Bot/releases). Su código está en [ese repositorio](https://github.com/jointhearkanoid/ARKANO-Assistance-Bot), con una rama por sistema.

| Sistema | [Versión GUI](https://github.com/jointhearkanoid/ARKANO-Assistance-Bot-for-ArkanoidOS-GUI/releases) | [Versión Code-Only](https://github.com/jointhearkanoid/ARKANO-Assistance-Bot/releases) |
|:--|:--|:--|
| Windows 11 | `ARKANO-Assistance-Bot-ArkOS-Installer_GUI_Win11_x64.exe` | `ARKANO-Assistance-Bot-ArkOS-Installer_Win11_x64.exe` |
| Windows 10 | `ARKANO-Assistance-Bot-ArkOS-Installer_GUI_Win10_x64.exe` | `ARKANO-Assistance-Bot-ArkOS-Installer_Win10_x64.exe` |
| Windows 8.1 | `ARKANO-Assistance-Bot-ArkOS-Installer_GUI_Win8.1_universal-arch_OnlyPro.exe` | `ARKANO-Assistance-Bot-ArkOS-Installer_Win8.1_universal-arch_OnlyPro.exe` |
| Windows 7 SP1 | `ARKANO-Assistance-Bot-ArkOS-Installer_GUI_Win7_universal-arch_Multi_Edition.exe` | `ARKANO-Assistance-Bot-ArkOS-Installer_Win7_universal-arch_Multi_Edition.exe` |

* Cada instalador comprueba la versión de Windows: si no es la suya, indica cuál descargar. Los de Windows 7 y 8.1 sirven para 32 y 64 bits y comprueban los requisitos (PowerShell 3.0 o posterior y, en la GUI, .NET Framework 4.8), con un enlace a su descarga si faltan.
* Las dos versiones pueden instalarse a la vez (`Program Files\ARKANO Assistance Bot` y `Program Files\ARKANO Assistance Bot (Code-Only)`).
* **Menú Extendido de ArkanoidOS**: el instalador añade (opción marcada por defecto) el submenú **ARKANO Assistance Bot** al clic derecho del Escritorio, del fondo de las carpetas, de carpetas, unidades y archivos, con el mismo formato que el resto del menú de ArkanoidOS (clave `Z003ARK`, entre *ArkanoidOS Program Hub* y *#NaciónArkanoidOS*). Contiene *Iniciar ARKANO Assistance Bot* (GUI) y, con la versión Code-Only, *Iniciar ARKANO Assistance Bot (Code-Only)* y su modo simulación. En Windows 11 aparece en *Mostrar más opciones*, salvo que el sistema use el menú contextual clásico (como ArkanoidOS).

## Idiomas 🌐
La GUI está en **español e inglés**. Por defecto usa el idioma de Windows (español, o inglés si Windows está en cualquier otro idioma) y se cambia en **Configuración > Idioma** (en Windows 7 / 8.1, **Configuración y diagnóstico > Idioma**), sin reiniciar la app. También se traducen los mensajes del motor del bot y el catálogo de ajustes; la salida de las herramientas de Windows (sfc, dism, chkdsk...) sale en el idioma del sistema. Los instaladores también están en ambos idiomas. La versión Code-Only sólo está en español.

## Requisitos para usarla
* Windows 10 versión 1809 (build 17763) o superior, o Windows 11, de 64 bits (en Windows 11 ARM64 funciona la versión x64 por emulación).
* Privilegios de Administrador (igual que la versión de consola).
* No necesita instalar .NET ni el Windows App SDK: la aplicación es *autocontenida*.

### Versión para Windows 7 y 8.1
`src/ArkanoBot.Legacy` es la versión para ArkanoidOS basado en Windows 7 / 8.1, hecha con **WPF sobre .NET Framework 4.8** y la biblioteca **[WPF UI](https://github.com/lepoco/wpfui)**. Usa los mismos módulos del bot, pero sobre el **Windows PowerShell del sistema** (3.0, 4.0 o 5.1), porque .NET Framework no puede alojar PowerShell 7.

* Windows 7 SP1 o Windows 8.1, de 32 o 64 bits (el mismo paquete sirve para ambos). También abre en Windows 10/11, útil para pruebas.
* **.NET Framework 4.8**: hay que instalarlo en Windows 7 y 8.1. En Windows 7 SP1, WPF necesita además la actualización KB4019990 (`d3dcompiler_47.dll`), que el instalador sin conexión de .NET 4.8 incluye.
* **Windows PowerShell 3.0 o posterior**: Windows 8.1 ya trae la 4.0. Windows 7 trae la 2.0, que no sirve: instala Windows Management Framework 5.1 (KB3191566). Si falta, la app lo indica al arrancar.
* Tiene las mismas secciones que la versión WinUI: panel de control, Programas, Personalización, Optimización, Caja de herramientas, Protección del sistema y **Configuración y diagnóstico**. Lo que no existe en la versión de Windows del equipo no se ofrece, o se muestra desactivado con el motivo (por ejemplo, el modo oscuro y la transparencia necesitan Windows 10, y DISM `/RestoreHealth` necesita Windows 8).
* El primer inicio muestra el mismo asistente de bienvenida (pantallas, ilustraciones y fundidos) que la versión WinUI.
* Los iconos son los de WPF UI (Fluent System Icons, incluidos en la biblioteca) y no los de Segoe MDL2 Assets, una fuente que Windows 7 y 8.1 no tienen.
* En Windows 7, los programas de inicio se activan y desactivan con el mismo método que su Configuración del sistema (msconfig), porque ese sistema no usa el del Administrador de tareas.

Para reportar un problema desde Windows 7 / 8.1: abre **Configuración y diagnóstico**, pulsa **Copiar** y adjunta también el registro de `%LocalAppData%\ARKANO\GUI\Logs` (`ARKANO-GUI-Legacy_<fecha>.log`).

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

### Compilar la versión para Windows 7 y 8.1
No necesita instalar nada para .NET Framework 4.8: el SDK de .NET lo descarga como paquete NuGet. Se compila en Windows 10/11 y se copia el resultado al equipo con Windows 7 / 8.1.

```powershell
dotnet build src/ArkanoBot.Legacy/ArkanoBot.Legacy.csproj -c Debug -p:ArkanoDevNoElevation=true   # probar la interfaz sin UAC
.\tools\Build-Legacy.ps1                                                                          # paquete para probar
```

`Build-Legacy.ps1` deja `artifacts/legacy/ARKANO-Legacy-<versión>.zip`: se descomprime en cualquier carpeta del equipo con Windows 7 / 8.1 y se abre `ARKANO.exe`. Los instaladores se generan con `Build-Installer.ps1` (ver más abajo).

### Actualizar el motor del bot
La carpeta `src/ArkanoBot.App/Bot` contiene una copia del bot de consola, que también usa la versión para Windows 7 y 8.1 (sin duplicarla). Cuando cambies el bot, sincronízala:

```powershell
.\tools\Sync-Bot.ps1 -BotPath 'C:\ruta\al\ARKANO-Assistance-Bot'
```

### Traducir textos
El texto de origen es el español que está en el código; el inglés está en `src/ArkanoBot.App/Localization/en.json`, compartido por las dos apps. Los pasos para añadir un texto están en [`tools/i18n/README.md`](tools/i18n/README.md).

### Crear los instaladores
Los instaladores se generan con [Inno Setup 6](https://jrsoftware.org/isinfo.php) (`winget install --id JRSoftware.InnoSetup -e`). Un solo script, `installer/ARKANO.iss`, produce los ocho (edición × sistema). `Build-Installer.ps1` prepara los archivos de cada edición y lo compila:
* **GUI para Windows 11 y 10**: publica la app WinUI 3 para x64 (autocontenida) y quita los idiomas de WinUI que no se usan.
* **GUI para Windows 8.1 y 7**: la app WPF de `Build-Legacy.ps1` (AnyCPU, 32 y 64 bits).
* **Code-Only**: el bot de consola (`ARKANO.cmd`, `ARKANO.ps1` y `src`) con su icono. Con `-CodeOnlyRepo`, cada instalador sale de la rama de su sistema en un clon de [ARKANO-Assistance-Bot](https://github.com/jointhearkanoid/ARKANO-Assistance-Bot), con la versión del bot; así se generan los que se publican. Sin ese parámetro usa la copia común de `src/ArkanoBot.App/Bot`.

```powershell
.\tools\Build-Installer.ps1                                     # los ocho instaladores
.\tools\Build-Installer.ps1 -Editions GUI -Targets Win11, Win10 # sólo algunos
.\tools\Build-Installer.ps1 -Editions CodeOnly -CodeOnlyRepo ..\ARKANO-Assistance-Bot   # Code-Only, cada uno desde su rama
.\tools\Build-Installer.ps1 -SkipInstaller                      # sólo preparar los archivos (sin Inno Setup)
```

Quedan en `artifacts/installers/`. Se instalan para todos los usuarios, con acceso en el menú Inicio (y en el escritorio, si se elige). Al desinstalar se conservan las copias de seguridad del Registro (`%ProgramData%\ARKANO`) para poder revertir los ajustes, y el submenú del Menú Extendido se quita cuando ya no queda ninguna edición instalada.

## Estructura

```
ArkanoBot.slnx
nuget.config                       Origen de paquetes (nuget.org)
tools/Sync-Bot.ps1                 Copia el bot de consola dentro de la app
tools/Build-Installer.ps1          Prepara las ediciones GUI y Code-Only y genera los ocho instaladores
tools/i18n/                        Ayudas para traducir la interfaz
tools/Build-Legacy.ps1             Empaqueta la versión para Windows 7 y 8.1 en un .zip
installer/ARKANO.iss               Script de Inno Setup (edición, sistema, requisitos y Menú Extendido)
src/ArkanoBot.Legacy/              Versión para Windows 7 y 8.1 (WPF + WPF UI, .NET Framework 4.8)
  Services/ArkanoBotService.cs     Puente con el Windows PowerShell del sistema
  Services/ArkanoHost.cs           Host de PowerShell propio (recibe Write-Host y el progreso)
  Services/Shell.cs, Dialogs.cs    Navegación con subpáginas (y su historial) y diálogos de confirmación
  Controls/                        Panel de operación, fila de ajuste y gráfica de anillo
  Views/Pages/                     Panel de control, las cinco secciones con sus subpáginas y diagnóstico
src/ArkanoBot.App/
  App.xaml, MainWindow.xaml        Aplicación y ventana (Mica / Acrylic, barra de título propia)
  Styles/Brand.xaml                Colores e identidad de ARKANO
  Localization/                    Idiomas: L.cs, extensión {loc:T} de XAML y catálogo inglés (en.json)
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
- [x] Instalador (Inno Setup)
- [x] Versión para Windows 7 y 8.1: proyecto, motor sobre Windows PowerShell, panel de control y diagnóstico
- [x] Versión para Windows 7 y 8.1: probada en Windows 7 SP1 (Home Basic) y Windows 8.1 Pro
- [x] Versión para Windows 7 y 8.1: Programas, Personalización, Optimización, Caja de herramientas y Protección del sistema
- [x] Versión para Windows 7 y 8.1: secciones probadas como Administrador en Windows 7 SP1 y 8.1 reales
- [x] Instaladores por sistema (Windows 11, 10, 8.1 y 7) para la versión GUI y la Code-Only, con el Menú Extendido de ArkanoidOS
- [x] Español e inglés en la GUI y en los instaladores, con selector de idioma
- [x] Instaladores probados en Windows 11, 10, 8.1 y 7 SP1

## Licencia
Apache 2.0. Con ❤ por Rayden_Berzerk409 — HELIOS Tech Labs.
