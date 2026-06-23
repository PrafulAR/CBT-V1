[Setup]
AppId={{0DAE30A6-4D37-4C88-9C30-DA77B2DFF3CD}
AppName=CBT Web
AppVersion=1.0.0
AppPublisher=CBT Team
DefaultDirName={autopf}\CBT Web
DefaultGroupName=CBT Web
DisableProgramGroupPage=yes
OutputDir=.
OutputBaseFilename=CBT-Web-Setup
Compression=lzma
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional icons:"; Flags: unchecked

[Files]
Source: "..\publish\*"; DestDir: "{app}"; Flags: recursesubdirs createallsubdirs ignoreversion

[Icons]
Name: "{autoprograms}\CBT Web"; Filename: "{app}\CBT.Web.exe"
Name: "{autodesktop}\CBT Web"; Filename: "{app}\CBT.Web.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\CBT.Web.exe"; Description: "Launch CBT Web"; Flags: nowait postinstall skipifsilent
