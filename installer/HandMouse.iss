; Inno Setup script of HandMouse (stage 7, ADR 0037). Build with installer\build.ps1, which
; publishes the app and the gesture service into installer\out first.

#define AppName "HandMouse"
; the version comes from app\Directory.Build.props via build.ps1 (/DAppVersion=..., ADR 0038)
#ifndef AppVersion
  #error AppVersion is not set: build with installer\build.ps1
#endif
#define AppPublisher "HandMouse project"
#define AppExe "HandMouse.exe"

[Setup]
AppId={{6F0C8A52-6B2E-4D57-9D47-3E1C2B9A7F41}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
; installed for all users into Program Files (owner's choice, ADR 0037)
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir=out
OutputBaseFilename=HandMouse-Setup-{#AppVersion}
SetupIconFile=..\app\src\HandMouse.App\Assets\app.ico
UninstallDisplayIcon={app}\{#AppExe}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
; Polish by default; the first dialog still offers Russian and English (ADR 0039)
ShowLanguageDialog=yes
LanguageDetectionMethod=none

[Languages]
Name: "pl"; MessagesFile: "compiler:Languages\Polish.isl"
Name: "ru"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
ru.WebView2Missing=Для раздела TikTok нужен Microsoft Edge WebView2 Runtime, он не найден. Остальные функции работают без него. Открыть страницу загрузки?
pl.WebView2Missing=Sekcja TikTok wymaga Microsoft Edge WebView2 Runtime, którego nie znaleziono. Pozostałe funkcje działają bez niego. Otworzyć stronę pobierania?
en.WebView2Missing=The TikTok section needs the Microsoft Edge WebView2 Runtime, which was not found. Everything else works without it. Open the download page?

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "out\app\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "out\gesture-service\*"; DestDir: "{app}\gesture-service"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{group}\{cm:UninstallProgram,{#AppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[Code]
const
  WebView2Key = 'SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}';
  WebView2UserKey = 'Software\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}';

function WebView2Installed: Boolean;
var
  Version: String;
begin
  Result :=
    (RegQueryStringValue(HKLM, WebView2Key, 'pv', Version) and (Version <> '') and (Version <> '0.0.0.0')) or
    (RegQueryStringValue(HKCU, WebView2UserKey, 'pv', Version) and (Version <> '') and (Version <> '0.0.0.0'));
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  ErrorCode: Integer;
begin
  // WebView2 is part of Windows 11 and of current Windows 10; only point to it when missing
  if (CurStep = ssPostInstall) and not WizardSilent and not WebView2Installed then
    if MsgBox(CustomMessage('WebView2Missing'), mbConfirmation, MB_YESNO) = IDYES then
      ShellExec('open', 'https://developer.microsoft.com/microsoft-edge/webview2/', '', '', SW_SHOWNORMAL, ewNoWait, ErrorCode);
end;
