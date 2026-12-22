; ARKANO Assistance Bot for ArkanoidOS - instalador de Inno Setup 6
; Un mismo script genera los ocho instaladores: dos ediciones (GUI y Code-Only) para cuatro sistemas.
; No se compila a mano: usa tools\Build-Installer.ps1, que prepara los archivos y pasa:
;   /DEdition=GUI|CodeOnly  /DTarget=Win11|Win10|Win8.1|Win7  /DAppVersion=1.0.0
;   /DSourceDir=<carpeta con los archivos a instalar>  /DOutputDir=<salida>

#ifndef Edition
  #error Falta /DEdition (GUI o CodeOnly). Usa tools\Build-Installer.ps1.
#endif
#ifndef Target
  #error Falta /DTarget (Win11, Win10, Win8.1 o Win7). Usa tools\Build-Installer.ps1.
#endif
#ifndef SourceDir
  #error Falta /DSourceDir. Usa tools\Build-Installer.ps1.
#endif
#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif
#ifndef OutputDir
  #define OutputDir "..\artifacts\installers"
#endif

#define AppPublisher "HELIOS Tech Labs"
#define BaseName "ARKANO-Assistance-Bot-ArkOS-Installer"

#if Edition == "GUI"
  #define AppName "ARKANO Assistance Bot for ArkanoidOS"
  #define ShortName "ARKANO Assistance Bot"
  #define AppUrl "https://github.com/jointhearkanoid/ARKANO-Assistance-Bot-for-ArkanoidOS-GUI"
  #define AppExe "ARKANO.exe"
  #define AppIcon "ARKANO.exe"
  #define EditionSuffix "_GUI"
#elif Edition == "CodeOnly"
  #define AppName "ARKANO Assistance Bot for ArkanoidOS (Code-Only)"
  #define ShortName "ARKANO Assistance Bot (Code-Only)"
  #define AppUrl "https://github.com/jointhearkanoid/ARKANO-Assistance-Bot"
  #define AppExe "ARKANO.cmd"
  #define AppIcon "ArkanoBot.ico"
  #define EditionSuffix ""
#else
  #error Edition debe ser GUI o CodeOnly.
#endif

#if Target == "Win11"
  #define TargetSuffix "Win11_x64"
  #define TargetName "Windows 11"
  #define Only64 1
#elif Target == "Win10"
  #define TargetSuffix "Win10_x64"
  #define TargetName "Windows 10"
  #define Only64 1
#elif Target == "Win8.1"
  #define TargetSuffix "Win8.1_universal-arch_OnlyPro"
  #define TargetName "Windows 8.1"
  #define Only64 0
#elif Target == "Win7"
  #define TargetSuffix "Win7_universal-arch_Multi_Edition"
  #define TargetName "Windows 7 SP1"
  #define Only64 0
#else
  #error Target debe ser Win11, Win10, Win8.1 o Win7.
#endif

; Menú Extendido de ArkanoidOS: submenú en cascada con el mismo formato que el del sistema
; (claves "Z###XXX" con MUIVerb, Icon y SubCommands vacío). Z003ARK queda entre
; "ArkanoidOS Program Hub" (Z002XDV) y "#NaciónArkanoidOS" (Z004BBN). Las dos ediciones comparten
; el submenú; cada una añade y quita sólo sus propias opciones.
#define MenuKey "Z003ARK"
#define MenuIcon "{commonappdata}\ARKANO\Menu\ArkanoBot.ico"

[Setup]
; Los AppId identifican cada edición (actualizaciones y desinstalación): no cambiarlos nunca.
; Las cuatro variantes de una edición comparten AppId: son el mismo programa para sistemas distintos.
#if Edition == "GUI"
AppId={{6F3B2A71-9C4E-4E0B-A8D5-2B7C1E9F4A60}
DefaultDirName={autopf}\ARKANO Assistance Bot
#else
AppId={{B4E1C8D2-5A73-4F96-9E0B-7C2D81A3F5E4}
DefaultDirName={autopf}\ARKANO Assistance Bot (Code-Only)
#endif
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL={#AppUrl}
AppSupportURL={#AppUrl}/issues
AppUpdatesURL={#AppUrl}/releases
DisableProgramGroupPage=yes
; ARKANO cambia la configuración del sistema: se instala para todos los usuarios y necesita Administrador.
PrivilegesRequired=admin
; La versión exacta de Windows se comprueba en InitializeSetup, con un mensaje que indica el instalador correcto.
MinVersion=6.1sp1
#if Only64
ArchitecturesAllowed=x64compatible
#endif
ArchitecturesInstallIn64BitMode=x64compatible
LicenseFile=..\LICENSE
SetupIconFile=..\src\ArkanoBot.App\Assets\ArkanoBot.ico
UninstallDisplayIcon={app}\{#AppIcon}
UninstallDisplayName={#AppName}
WizardStyle=modern
Compression=lzma2/ultra64
SolidCompression=yes
LZMANumBlockThreads=4
OutputDir={#OutputDir}
OutputBaseFilename={#BaseName}{#EditionSuffix}_{#TargetSuffix}
VersionInfoVersion={#AppVersion}
VersionInfoProductName={#AppName}
VersionInfoDescription={#AppName} - instalador para {#TargetName}
VersionInfoCompany={#AppPublisher}
; Cierra ARKANO si está abierto al actualizar o desinstalar.
CloseApplications=yes
RestartApplications=no
; Explorer vuelve a leer los menús contextuales.
ChangesAssociations=yes

[Languages]
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
es.MenuTask=Añadir ARKANO al Menú Extendido de ArkanoidOS (clic derecho en el Escritorio, carpetas, archivos y unidades)
es.MenuGroup=Menú Extendido de ArkanoidOS:
es.SimulationShortcut=modo simulación
es.SimulationComment=Recorre el bot sin cambiar nada en el sistema
es.VerbGui=Iniciar ARKANO Assistance Bot
es.VerbConsole=Iniciar ARKANO Assistance Bot (Code-Only)
es.VerbSimulation=ARKANO (Code-Only) en modo simulación
es.OpenDownload=¿Quieres abrir ahora la página de descarga?
es.Unsupported=ARKANO Assistance Bot funciona en Windows 7 SP1, 8.1, 10 y 11. Este sistema no es compatible.
es.WrongTarget=Este instalador es para %1, pero este equipo tiene %2.%n%nDescarga el instalador para tu sistema:%n%3
es.NeedSp1=ARKANO necesita Windows 7 con el Service Pack 1. Instálalo desde Windows Update y vuelve a ejecutar este instalador.
es.NeedPowerShell=ARKANO necesita PowerShell 3.0 o superior, y Windows 7 sólo trae la 2.0.%nInstala Windows Management Framework 5.1 (KB3191566) y vuelve a ejecutar este instalador.
es.NeedNetFx=La versión GUI de ARKANO para %1 necesita .NET Framework 4.8.%nInstálalo (el instalador sin conexión incluye la actualización KB4019990 que pide Windows 7) y vuelve a ejecutar este instalador.
es.NeedWin10Build=La versión GUI de ARKANO necesita Windows 10 versión 1809 (compilación 17763) o posterior; este equipo tiene la compilación %1.%n%nActualiza Windows o usa la versión Code-Only:%n%2
en.MenuTask=Add ARKANO to the ArkanoidOS Extended Menu (right-click on the Desktop, folders, files and drives)
en.MenuGroup=ArkanoidOS Extended Menu:
en.SimulationShortcut=simulation mode
en.SimulationComment=Walk through the bot without changing anything on the system
en.VerbGui=Start ARKANO Assistance Bot
en.VerbConsole=Start ARKANO Assistance Bot (Code-Only)
en.VerbSimulation=ARKANO (Code-Only) in simulation mode
en.OpenDownload=Do you want to open the download page now?
en.Unsupported=ARKANO Assistance Bot works on Windows 7 SP1, 8.1, 10 and 11. This system is not supported.
en.WrongTarget=This installer is for %1, but this computer has %2.%n%nDownload the installer for your system:%n%3
en.NeedSp1=ARKANO needs Windows 7 with Service Pack 1. Install it from Windows Update and run this installer again.
en.NeedPowerShell=ARKANO needs PowerShell 3.0 or later, and Windows 7 only includes 2.0.%nInstall Windows Management Framework 5.1 (KB3191566) and run this installer again.
en.NeedNetFx=The GUI version of ARKANO for %1 needs .NET Framework 4.8.%nInstall it (the offline installer includes the KB4019990 update that Windows 7 asks for) and run this installer again.
en.NeedWin10Build=The GUI version of ARKANO needs Windows 10 version 1809 (build 17763) or later; this computer has build %1.%n%nUpdate Windows or use the Code-Only version:%n%2

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"
Name: "contextmenu"; Description: "{cm:MenuTask}"; GroupDescription: "{cm:MenuGroup}"

[InstallDelete]
; Al actualizar, se borran los archivos de la versión anterior para no dejar archivos viejos mezclados.
; Sólo si en esa carpeta ya estaba ARKANO instalado (nunca en una carpeta elegida con otros archivos).
Type: filesandordirs; Name: "{app}\*"; Check: IsArkanoUpgrade

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
; Icono del submenú, compartido por las dos ediciones: se borra al quitar la última (ver [Code]).
Source: "..\src\ArkanoBot.App\Assets\ArkanoBot.ico"; DestDir: "{commonappdata}\ARKANO\Menu"; Flags: ignoreversion uninsneveruninstall; Tasks: contextmenu

[Icons]
#if Edition == "GUI"
Name: "{autoprograms}\{#ShortName}"; Filename: "{app}\{#AppExe}"; Comment: "{#AppName}"
Name: "{autodesktop}\{#ShortName}"; Filename: "{app}\{#AppExe}"; Comment: "{#AppName}"; Tasks: desktopicon
#else
Name: "{autoprograms}\{#ShortName}"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"; IconFilename: "{app}\{#AppIcon}"; Comment: "{#AppName}"
Name: "{autoprograms}\{#ShortName} - {cm:SimulationShortcut}"; Filename: "{app}\{#AppExe}"; Parameters: "-DryRun"; WorkingDir: "{app}"; IconFilename: "{app}\{#AppIcon}"; Comment: "{cm:SimulationComment}"
Name: "{autodesktop}\{#ShortName}"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"; IconFilename: "{app}\{#AppIcon}"; Comment: "{#AppName}"; Tasks: desktopicon
#endif

[Registry]
#sub EmitMenu
Root: HKLM; Subkey: "SOFTWARE\Classes\{#MenuRoot}\shell\{#MenuKey}"; ValueType: string; ValueName: "MUIVerb"; ValueData: "ARKANO Assistance Bot"; Tasks: contextmenu
Root: HKLM; Subkey: "SOFTWARE\Classes\{#MenuRoot}\shell\{#MenuKey}"; ValueType: string; ValueName: "Icon"; ValueData: "{#MenuIcon}"; Tasks: contextmenu
Root: HKLM; Subkey: "SOFTWARE\Classes\{#MenuRoot}\shell\{#MenuKey}"; ValueType: string; ValueName: "SubCommands"; ValueData: ""; Tasks: contextmenu
  #if Edition == "GUI"
Root: HKLM; Subkey: "SOFTWARE\Classes\{#MenuRoot}\shell\{#MenuKey}\shell\Z01GUI"; ValueType: string; ValueName: "MUIVerb"; ValueData: "{cm:VerbGui}"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "SOFTWARE\Classes\{#MenuRoot}\shell\{#MenuKey}\shell\Z01GUI"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\ARKANO.exe"; Tasks: contextmenu
Root: HKLM; Subkey: "SOFTWARE\Classes\{#MenuRoot}\shell\{#MenuKey}\shell\Z01GUI\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ARKANO.exe"""; Tasks: contextmenu
  #else
Root: HKLM; Subkey: "SOFTWARE\Classes\{#MenuRoot}\shell\{#MenuKey}\shell\Z02CON"; ValueType: string; ValueName: "MUIVerb"; ValueData: "{cm:VerbConsole}"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "SOFTWARE\Classes\{#MenuRoot}\shell\{#MenuKey}\shell\Z02CON"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\ArkanoBot.ico"; Tasks: contextmenu
Root: HKLM; Subkey: "SOFTWARE\Classes\{#MenuRoot}\shell\{#MenuKey}\shell\Z02CON\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ARKANO.cmd"""; Tasks: contextmenu
Root: HKLM; Subkey: "SOFTWARE\Classes\{#MenuRoot}\shell\{#MenuKey}\shell\Z03SIM"; ValueType: string; ValueName: "MUIVerb"; ValueData: "{cm:VerbSimulation}"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKLM; Subkey: "SOFTWARE\Classes\{#MenuRoot}\shell\{#MenuKey}\shell\Z03SIM"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\ArkanoBot.ico"; Tasks: contextmenu
Root: HKLM; Subkey: "SOFTWARE\Classes\{#MenuRoot}\shell\{#MenuKey}\shell\Z03SIM\command"; ValueType: string; ValueName: ""; ValueData: """{app}\ARKANO.cmd"" -DryRun"; Tasks: contextmenu
  #endif
#endsub
; Escritorio y fondo de cualquier carpeta (donde vive el Menú Extendido de ArkanoidOS), carpetas, unidades y archivos.
#dim MenuRoots[4] {"Directory\Background", "Directory", "Drive", "*"}
#define MenuIndex
#define MenuRoot
#for {MenuIndex = 0; MenuIndex < 4; MenuIndex++} MenuRoot = MenuRoots[MenuIndex], EmitMenu

[Run]
; shellexec: la GUI pide elevación en su manifiesto y ARKANO.cmd la pide él mismo.
Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"; Description: "{cm:LaunchProgram,{#ShortName}}"; Flags: postinstall nowait skipifsilent shellexec

; Los datos del usuario no se borran al desinstalar: %ProgramData%\ARKANO guarda las copias de seguridad
; del Registro (necesarias para revertir ajustes) y los logs.

[Code]
const
  MenuRootCount = 4;
  NetFx48Release = 528040;
  NetFx48Url = 'https://dotnet.microsoft.com/download/dotnet-framework/net48';
  Wmf51Url = 'https://www.microsoft.com/download/details.aspx?id=54616';

function IsArkanoUpgrade: Boolean;
begin
  Result := FileExists(ExpandConstant('{app}\{#AppExe}'));
end;

{ Sistema en el que se ejecuta el instalador: Win11, Win10, Win8.1, Win7 o '' (no compatible). }
function DetectTarget(var Version: TWindowsVersion): String;
begin
  GetWindowsVersionEx(Version);
  Result := '';
  if Version.Major >= 10 then
  begin
    if Version.Build >= 22000 then Result := 'Win11' else Result := 'Win10';
  end
  else if (Version.Major = 6) and (Version.Minor = 3) then
    Result := 'Win8.1'
  else if (Version.Major = 6) and (Version.Minor = 1) then
    Result := 'Win7';
end;

function InstallerFor(const T: String): String;
begin
  if T = 'Win11' then Result := '{#BaseName}{#EditionSuffix}_Win11_x64.exe'
  else if T = 'Win10' then Result := '{#BaseName}{#EditionSuffix}_Win10_x64.exe'
  else if T = 'Win8.1' then Result := '{#BaseName}{#EditionSuffix}_Win8.1_universal-arch_OnlyPro.exe'
  else Result := '{#BaseName}{#EditionSuffix}_Win7_universal-arch_Multi_Edition.exe';
end;

function TargetLabel(const T: String): String;
begin
  if T = 'Win8.1' then Result := 'Windows 8.1'
  else if T = 'Win7' then Result := 'Windows 7'
  else if T = 'Win10' then Result := 'Windows 10'
  else Result := 'Windows 11';
end;

{ Ofrece abrir la página de descarga de un requisito y cancela la instalación. }
function MissingPrerequisite(const Msg, Url: String): Boolean;
var
  Err: Integer;
begin
  if SuppressibleMsgBox(Msg + #13#10#13#10 + CustomMessage('OpenDownload'), mbError, MB_YESNO, IDNO) = IDYES then
    ShellExec('open', Url, '', '', SW_SHOWNORMAL, ewNoWait, Err);
  Result := False;
end;

function HasPowerShell3: Boolean;
begin
  { PowerShell 3.0, 4.0 y 5.1 se registran todos bajo la clave "3". }
  Result := RegValueExists(HKLM, 'SOFTWARE\Microsoft\PowerShell\3\PowerShellEngine', 'PowerShellVersion');
end;

function HasNetFx48: Boolean;
var
  Release: Cardinal;
begin
  Result := RegQueryDWordValue(HKLM, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', Release)
            and (Release >= NetFx48Release);
end;

function InitializeSetup: Boolean;
var
  Version: TWindowsVersion;
  Current: String;
begin
  Result := True;
  Current := DetectTarget(Version);

  if Current = '' then
  begin
    SuppressibleMsgBox(CustomMessage('Unsupported'), mbCriticalError, MB_OK, IDOK);
    Result := False;
    Exit;
  end;

  if Current <> '{#Target}' then
  begin
    SuppressibleMsgBox(FmtMessage(CustomMessage('WrongTarget'), ['{#TargetName}', TargetLabel(Current), InstallerFor(Current)]), mbError, MB_OK, IDOK);
    Result := False;
    Exit;
  end;

#if Target == "Win7"
  if Version.ServicePackMajor < 1 then
  begin
    SuppressibleMsgBox(CustomMessage('NeedSp1'), mbError, MB_OK, IDOK);
    Result := False;
    Exit;
  end;
  { Windows 7 trae PowerShell 2.0; el bot (y el motor de la GUI) necesita PowerShell 3.0 o superior. }
  if not HasPowerShell3 then
  begin
    Result := MissingPrerequisite(CustomMessage('NeedPowerShell'), Wmf51Url);
    Exit;
  end;
#endif

#if Edition == "GUI" && (Target == "Win7" || Target == "Win8.1")
  if not HasNetFx48 then
  begin
    Result := MissingPrerequisite(FmtMessage(CustomMessage('NeedNetFx'), ['{#TargetName}']), NetFx48Url);
    Exit;
  end;
#endif

#if Edition == "GUI" && Target == "Win10"
  { WinUI 3 necesita Windows 10 1809 (compilación 17763) o posterior. }
  if Version.Build < 17763 then
  begin
    SuppressibleMsgBox(FmtMessage(CustomMessage('NeedWin10Build'), [IntToStr(Version.Build), '{#BaseName}_Win10_x64.exe']), mbError, MB_OK, IDOK);
    Result := False;
    Exit;
  end;
#endif
end;

{ --- Menú Extendido: al desinstalar, quitar el submenú y su icono si ya no queda ninguna opción. --- }

function MenuRoot(Index: Integer): String;
begin
  case Index of
    0: Result := 'Directory\Background';
    1: Result := 'Directory';
    2: Result := 'Drive';
  else
    Result := '*';
  end;
end;

function MenuKeyPath(Index: Integer): String;
begin
  Result := 'SOFTWARE\Classes\' + MenuRoot(Index) + '\shell\{#MenuKey}';
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  I: Integer;
  Names: TArrayOfString;
  Remaining: Boolean;
begin
  if CurUninstallStep <> usPostUninstall then Exit;
  Remaining := False;
  for I := 0 to MenuRootCount - 1 do
  begin
    if RegKeyExists(HKLM, MenuKeyPath(I)) then
    begin
      if RegGetSubkeyNames(HKLM, MenuKeyPath(I) + '\shell', Names) and (GetArrayLength(Names) > 0) then
        Remaining := True
      else
        RegDeleteKeyIncludingSubkeys(HKLM, MenuKeyPath(I));
    end;
  end;
  if not Remaining then
  begin
    DeleteFile(ExpandConstant('{#MenuIcon}'));
    RemoveDir(ExpandConstant('{commonappdata}\ARKANO\Menu'));
  end;
end;
