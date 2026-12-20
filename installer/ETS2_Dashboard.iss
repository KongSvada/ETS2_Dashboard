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
ShowLanguageDialog=auto

[Languages]
Name: "norwegian"; MessagesFile: "compiler:Languages\Norwegian.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
norwegian.Autostart=Start ETS2_Dashboard når Windows starter (anbefalt)
english.Autostart=Start ETS2_Dashboard when Windows starts (recommended)
norwegian.StartupGroup=Oppstart:
english.StartupGroup=Startup:
norwegian.DesktopIcon=Lag snarvei på skrivebordet
english.DesktopIcon=Create a desktop shortcut
norwegian.ShortcutGroup=Snarveier:
english.ShortcutGroup=Shortcuts:
norwegian.PublicNet=Tillat nettbrett også når Windows-nettverket står som «Offentlig»
english.PublicNet=Allow tablets also when the Windows network is set to "Public"
norwegian.NetworkGroup=Nettverk:
english.NetworkGroup=Network:
norwegian.Firewall=Setter opp brannmuren …
english.Firewall=Setting up the firewall …
norwegian.Plugins=Installerer telemetri-plugin i ETS2/ATS og moden i Farming Simulator 25 …
english.Plugins=Installing the telemetry plugin in ETS2/ATS and the mod in Farming Simulator 25 …
norwegian.StartNow=Start ETS2_Dashboard nå
english.StartNow=Start ETS2_Dashboard now

[Tasks]
Name: "autostart"; Description: "{cm:Autostart}"; GroupDescription: "{cm:StartupGroup}"
Name: "desktopicon"; Description: "{cm:DesktopIcon}"; GroupDescription: "{cm:ShortcutGroup}"; Flags: unchecked
Name: "publicnet"; Description: "{cm:PublicNet}"; GroupDescription: "{cm:NetworkGroup}"; Flags: unchecked

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExe}"; Tasks: desktopicon
Name: "{userstartup}\{#MyAppName}"; Filename: "{app}\{#MyAppExe}"; Tasks: autostart

[Run]
; Firewall: let tablets on the home network reach the program (TCP web server + UDP discovery).
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall delete rule name=""{#MyAppName}"""; Flags: runhidden; StatusMsg: "{cm:Firewall}"
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall add rule name=""{#MyAppName}"" dir=in action=allow program=""{app}\{#MyAppExe}"" enable=yes profile=private,domain"; Flags: runhidden; Tasks: not publicnet
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall add rule name=""{#MyAppName}"" dir=in action=allow program=""{app}\{#MyAppExe}"" enable=yes profile=any"; Flags: runhidden; Tasks: publicnet
; Telemetry plugin into ETS2/ATS, and the mod into Farming Simulator 25 (the program also does this itself when it starts).
Filename: "{app}\{#MyAppExe}"; Parameters: "--install-plugin"; Flags: runhidden waituntilterminated; StatusMsg: "{cm:Plugins}"
; Start the program (also after a silent self-update).
Filename: "{app}\{#MyAppExe}"; Description: "{cm:StartNow}"; Flags: nowait postinstall skipifsilent runasoriginaluser
Filename: "{app}\{#MyAppExe}"; Flags: nowait runasoriginaluser; Check: WizardSilent

[UninstallRun]
Filename: "{sys}\taskkill.exe"; Parameters: "/F /IM {#MyAppExe}"; Flags: runhidden; RunOnceId: "Kill"
Filename: "{app}\{#MyAppExe}"; Parameters: "--uninstall-cleanup"; Flags: runhidden waituntilterminated; RunOnceId: "Cleanup"
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall delete rule name=""{#MyAppName}"""; Flags: runhidden; RunOnceId: "Firewall"

[UninstallDelete]
Type: filesandordirs; Name: "{app}"
