; ARKANO Assistance Bot for ArkanoidOS (GUI) - instalador de Inno Setup 6
; No se compila a mano: usa tools\Build-Installer.ps1, que publica la app para cada arquitectura
; y pasa estas definiciones:
;   /DAppVersion=1.0.0  /DAppArch=x64|arm64|x86  /DSourceDir=<carpeta publicada>  /DOutputDir=<salida>

#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif
#ifndef AppArch
  #define AppArch "x64"
#endif
#ifndef SourceDir
  #error Falta /DSourceDir (carpeta publicada de la app). Usa tools\Build-Installer.ps1.
#endif
#ifndef OutputDir
  #define OutputDir "..\artifacts\installer"
#endif

#define AppName "ARKANO Assistance Bot for ArkanoidOS"
#define AppExe "ARKANO.exe"
#define AppPublisher "HELIOS Tech Labs"
#define AppUrl "https://github.com/jointhearkanoid/ARKANO-Assistance-Bot-for-ArkanoidOS-GUI"

[Setup]
; El AppId identifica la instalación (actualizaciones y desinstalación): no cambiarlo nunca.
AppId={{6F3B2A71-9C4E-4E0B-A8D5-2B7C1E9F4A60}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL={#AppUrl}
AppSupportURL={#AppUrl}/issues
AppUpdatesURL={#AppUrl}/releases
DefaultDirName={autopf}\ARKANO Assistance Bot
DefaultGroupName=ARKANO Assistance Bot
DisableProgramGroupPage=yes
; ARKANO cambia la configuración del sistema: se instala para todos los usuarios y necesita Administrador.
PrivilegesRequired=admin
; Windows 10 1809 (17763) es la versión mínima de WinUI 3.
MinVersion=10.0.17763
#if AppArch == "x64"
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
#elif AppArch == "arm64"
ArchitecturesAllowed=arm64
ArchitecturesInstallIn64BitMode=arm64
#else
ArchitecturesAllowed=x86compatible
#endif
LicenseFile=..\LICENSE
SetupIconFile=..\src\ArkanoBot.App\Assets\ArkanoBot.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
WizardStyle=modern
Compression=lzma2/ultra64
SolidCompression=yes
LZMANumBlockThreads=4
OutputDir={#OutputDir}
OutputBaseFilename=ARKANO-Setup-{#AppVersion}-{#AppArch}
VersionInfoVersion={#AppVersion}
VersionInfoProductName={#AppName}
VersionInfoCompany={#AppPublisher}
; Cierra ARKANO si está abierto al actualizar o desinstalar.
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[InstallDelete]
; Al actualizar, se borran los archivos de la versión anterior para no dejar ensamblados viejos mezclados.
; Sólo si en esa carpeta ya estaba ARKANO instalado (nunca en una carpeta elegida con otros archivos).
Type: filesandordirs; Name: "{app}\*"; Check: IsArkanoUpgrade

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\ARKANO Assistance Bot"; Filename: "{app}\{#AppExe}"; Comment: "{#AppName}"
Name: "{autodesktop}\ARKANO Assistance Bot"; Filename: "{app}\{#AppExe}"; Comment: "{#AppName}"; Tasks: desktopicon

[Run]
; shellexec: ARKANO pide elevación en su manifiesto.
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,ARKANO Assistance Bot}"; Flags: postinstall nowait skipifsilent shellexec

; Los datos del usuario no se borran al desinstalar: %ProgramData%\ARKANO guarda las copias de seguridad
; del Registro (necesarias para revertir ajustes) y %LocalAppData%\ARKANO\GUI la configuración y los logs.

[Code]
function IsArkanoUpgrade: Boolean;
begin
  Result := FileExists(ExpandConstant('{app}\{#AppExe}'));
end;
