#define AppName "ULTRON AI"
#define AppVersion "0.1.0"
#define AppPublisher "ULTRON AI"
#define PublishDir "..\artifacts\publish"

[Setup]
AppId={{69E1500B-7D25-43BD-A99D-6FCA637A65E3}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
DefaultDirName={localappdata}\Programs\ULTRON AI
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesInstallIn64BitMode=x64
OutputDir=..\artifacts\installer
OutputBaseFilename=ULTRON-AI-Setup-{#AppVersion}-x64
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\ULTRON AI.exe

[Languages]
Name: "german"; MessagesFile: "compiler:Languages\German.isl"

[Tasks]
Name: "desktopicon"; Description: "Desktop-Verknüpfung erstellen"; GroupDescription: "Zusätzliche Verknüpfungen:"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\ULTRON AI"; Filename: "{app}\ULTRON AI.exe"
Name: "{autodesktop}\ULTRON AI"; Filename: "{app}\ULTRON AI.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\ULTRON AI.exe"; Description: "ULTRON AI starten"; Flags: postinstall nowait skipifsilent
