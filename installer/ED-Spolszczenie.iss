; Instalator launchera ED Spolszczenie.
; Kompilacja: ISCC.exe /DMyAppVersion=2.2.1 installer\ED-Spolszczenie.iss
; Wynik: dist\ED-Spolszczenie-Setup-<wersja>.exe

#ifndef MyAppVersion
  #define MyAppVersion "2.2.1"
#endif

#define MyAppName "ED Spolszczenie"
#define MyAppPublisher "Kaofan1"
#define MyAppUrl "https://github.com/Kaofan1/Elite-Dangerous-Spolszczenie"
#define MyAppExeName "ED-Spolszczenie-Launcher.exe"

[Setup]
AppId={{7C4F1B2A-9E38-4E5A-9C1D-3F0B6A2D8E11}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppUrl}
AppSupportURL={#MyAppUrl}
AppUpdatesURL={#MyAppUrl}/releases
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir=..\dist
OutputBaseFilename=ED-Spolszczenie-Setup-{#MyAppVersion}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
UninstallDisplayName={#MyAppName}
UninstallDisplayIcon={app}\{#MyAppExeName}
CloseApplications=yes
RestartApplications=no
LicenseFile=..\packs\Spolszczenie-PL\LICENSE-ED-RU-FIX.txt

[Languages]
Name: "polish"; MessagesFile: "compiler:Languages\Polish.isl"

[Tasks]
Name: "desktopicon"; Description: "Utwórz skrót na pulpicie"; GroupDescription: "Dodatkowe skróty:"

[Files]
Source: "..\dist\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\dist\Spolszczenie\*"; DestDir: "{app}\Spolszczenie"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\Odinstaluj {#MyAppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Uruchom {#MyAppName}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: filesandordirs; Name: "{app}\Spolszczenie"
