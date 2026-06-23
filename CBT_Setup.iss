#define MyAppName "CBT System"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "CBT"
#define MyAppExeName "CBT.Web.exe"
#define MyAppLauncherName "Start-CBT.vbs"
#define ProjectRoot "C:\Users\Admin\Downloads\CBT 1.0 - final\CBT 1.0"
#define SourceDir ProjectRoot + "\CBT.Web\publish"
#define IconFile ProjectRoot + "\CBT.Web\wwwroot\favicon.ico"

[Setup]
AppId={{F5D1AA2B-08C6-4F96-9185-6E9D20B2A4CB}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={localappdata}\Programs\CBT System
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
OutputDir={#ProjectRoot}\installer-output
OutputBaseFilename=CBT_System_Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest
CloseApplications=yes
RestartApplications=no
SetupIconFile={#IconFile}
UninstallDisplayIcon={app}\{#MyAppExeName}

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#ProjectRoot}\{#MyAppLauncherName}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{win}\System32\wscript.exe"; Parameters: """{app}\{#MyAppLauncherName}"""; WorkingDir: "{app}"; IconFilename: "{app}\{#MyAppExeName}"
Name: "{group}\Uninstall {#MyAppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{win}\System32\wscript.exe"; Parameters: """{app}\{#MyAppLauncherName}"""; WorkingDir: "{app}"; IconFilename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{win}\System32\wscript.exe"; Parameters: """{app}\{#MyAppLauncherName}"""; Description: "Launch {#MyAppName}"; Flags: nowait postinstall skipifsilent
