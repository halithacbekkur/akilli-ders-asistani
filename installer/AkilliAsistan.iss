; Akıllı Ders ve Devamsızlık Asistanı — Inno Setup 6 Kurulum Betiği
; Fırat Üniversitesi Teknoloji Fakültesi Yazılım Mühendisliği (YMH219)
; Öğrenci: Halid HACBEKKUR (250541608)
; NOT: Bu paket hiçbir API anahtarı veya veritabanı parolası içermez!

#define MyAppName "Akıllı Ders ve Devamsızlık Asistanı"
#define MyAppShortName "AkilliDersAsistani"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "Halid HACBEKKUR — Fırat Üniversitesi YMH219"
#define MyAppURL "https://github.com/halithacbekkur/akilli-ders-asistani"
#define MyAppExeName "AkilliAsistan.Desktop.exe"

[Setup]
AppId={{8D4F6C21-9A3E-4C1B-B57A-202625054160}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
DefaultDirName={autopf}\{#MyAppShortName}
DefaultGroupName={#MyAppName}
AllowNoIcons=yes
LicenseFile=LICENSE_TR.txt
PrivilegesRequired=lowest
DisableWelcomePage=no
OutputDir=output
OutputBaseFilename=AkilliAsistanSetup
SetupIconFile=..\src\AkilliAsistan.Desktop\Assets\app.ico
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayName={#MyAppName}
UninstallDisplayIcon={app}\{#MyAppExeName},0
DisableProgramGroupPage=no

[Languages]
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "publish\*"; DestDir: "{app}"; Excludes: "*.pdb,*.xml,.env,.env.*,appsettings.json,appsettings.Development.json,appsettings.Local.json,secrets.json,*.key,*.pfx,cs\*,de\*,es\*,fr\*,it\*,ja\*,ko\*,pl\*,pt-BR\*,ru\*,zh-Hans\*,zh-Hant\*"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "appsettings.example.json"; DestDir: "{app}"; Flags: ignoreversion
Source: "KURULUM_NOTU.txt"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\{#MyAppExeName}"
Name: "{group}\Kurulum Notu"; Filename: "{app}\KURULUM_NOTU.txt"
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent
