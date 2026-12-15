; Inno Setup script – builds ETS2_Dashboard_<version>_Setup.exe (one file to download).
; Built automatically by .github/workflows/release.yml.
#ifndef MyAppVersion
  #define MyAppVersion "1.0.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\publish"
#endif
#define MyAppName "ETS2_Dashboard"
#define MyAppExe "ETS2_Dashboard.exe"

[Setup]
AppId={{BC939442-9C9A-4B9A-8E07-93055CC21ECD}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher=kongsvada
AppPublisherURL=https://github.com/kongsvada/ETS2_Dashboard
AppSupportURL=https://github.com/kongsvada/ETS2_Dashboard
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
OutputDir=..\dist
OutputBaseFilename={#MyAppName}_{#MyAppVersion}_Setup
SetupIconFile=app.ico
UninstallDisplayIcon={app}\{#MyAppExe}
Compression=lzma2/ultra
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin
CloseApplications=force
RestartApplications=no
WizardStyle=modern
MinVersion=10.0

[Languages]
Name: "norwegian"; MessagesFile: "compiler:Languages\Norwegian.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "autostart"; Description: "Start ETS2_Dashboard når Windows starter (anbefalt)"; GroupDescription: "Oppstart:"
Name: "desktopicon"; Description: "Lag snarvei på skrivebordet"; GroupDescription: "Snarveier:"; Flags: unchecked
Name: "publicnet"; Description: "Tillat nettbrett også når Windows-nettverket står som «Offentlig»"; GroupDescription: "Nettverk:"; Flags: unchecked

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExe}"; Tasks: desktopicon
Name: "{userstartup}\{#MyAppName}"; Filename: "{app}\{#MyAppExe}"; Tasks: autostart

[Run]
; Firewall: let tablets on the home network reach the program (TCP web server + UDP discovery).
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall delete rule name=""{#MyAppName}"""; Flags: runhidden; StatusMsg: "Setter opp brannmuren …"
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall add rule name=""{#MyAppName}"" dir=in action=allow program=""{app}\{#MyAppExe}"" enable=yes profile=private,domain"; Flags: runhidden; Tasks: not publicnet
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall add rule name=""{#MyAppName}"" dir=in action=allow program=""{app}\{#MyAppExe}"" enable=yes profile=any"; Flags: runhidden; Tasks: publicnet
; Telemetry plugin into ETS2/ATS.
Filename: "{app}\{#MyAppExe}"; Parameters: "--install-plugin"; Flags: runhidden waituntilterminated; StatusMsg: "Installerer telemetri-plugin i spillet …"
; Start the program (also after a silent self-update).
Filename: "{app}\{#MyAppExe}"; Description: "Start ETS2_Dashboard nå"; Flags: nowait postinstall skipifsilent runasoriginaluser
Filename: "{app}\{#MyAppExe}"; Flags: nowait runasoriginaluser; Check: WizardSilent

[UninstallRun]
Filename: "{sys}\taskkill.exe"; Parameters: "/F /IM {#MyAppExe}"; Flags: runhidden; RunOnceId: "Kill"
Filename: "{app}\{#MyAppExe}"; Parameters: "--uninstall-cleanup"; Flags: runhidden waituntilterminated; RunOnceId: "Cleanup"
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall delete rule name=""{#MyAppName}"""; Flags: runhidden; RunOnceId: "Firewall"

[UninstallDelete]
Type: filesandordirs; Name: "{app}"
