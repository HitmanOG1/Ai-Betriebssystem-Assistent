param(
    [string]$AppVersion = "0.3.0-preview.1"
)

$ErrorActionPreference = "Stop"
$repositoryRoot = Split-Path -Parent $PSScriptRoot
$executable = Join-Path $repositoryRoot "artifacts/release/ULTRON-AI-win-x64.exe"
$installerDirectory = Join-Path $repositoryRoot "artifacts/installer"
$icon = Join-Path $repositoryRoot "src/Ultron.Desktop/Assets/ultron.ico"
$compilerCandidates = @(
    $env:INNO_SETUP_COMPILER,
    (Join-Path ${env:ProgramFiles(x86)} "Inno Setup 6/ISCC.exe"),
    (Join-Path $env:ProgramFiles "Inno Setup 6/ISCC.exe")
) | Where-Object { $_ -and (Test-Path $_) }

if (-not (Test-Path $executable)) {
    throw "Die veröffentlichte ULTRON-EXE fehlt: $executable"
}
if (-not (Test-Path $icon)) {
    throw "Das ULTRON-Anwendungssymbol fehlt: $icon"
}
if (-not $compilerCandidates) {
    throw "Inno Setup 6 wurde nicht gefunden. Installiere Inno Setup oder setze INNO_SETUP_COMPILER."
}

New-Item -ItemType Directory -Path $installerDirectory -Force | Out-Null
$scriptPath = Join-Path $installerDirectory "ULTRON-AI.generated.iss"
$compiler = $compilerCandidates | Select-Object -First 1
$installerScript = @"
#define AppVersion "$AppVersion"

[Setup]
AppId={{B0AE0B6A-574B-4880-9132-1D8046F8CE61}
AppName=ULTRON AI
AppVersion={#AppVersion}
AppPublisher=HitmanOG1
SetupIconFile="$icon"
DefaultDirName={localappdata}\Programs\ULTRON AI
DefaultGroupName=ULTRON AI
UninstallDisplayIcon={app}\ULTRON-AI.exe
OutputDir="$installerDirectory"
OutputBaseFilename=ULTRON-AI-Setup
PrivilegesRequired=lowest
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
DisableProgramGroupPage=yes
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Tasks]
Name: "desktopicon"; Description: "Desktop-Verknüpfung erstellen"; GroupDescription: "Zusätzliche Symbole:"; Flags: unchecked

[Files]
Source: "$executable"; DestDir: "{app}"; DestName: "ULTRON-AI.exe"; Flags: ignoreversion

[Icons]
Name: "{group}\ULTRON AI"; Filename: "{app}\ULTRON-AI.exe"; IconFilename: "$icon"
Name: "{autodesktop}\ULTRON AI"; Filename: "{app}\ULTRON-AI.exe"; IconFilename: "$icon"; Tasks: desktopicon

[UninstallRun]
Filename: "{app}\ULTRON-AI.exe"; Parameters: "--remove-startup"; Flags: runhidden waituntilterminated skipifdoesntexist
"@

try {
    Set-Content -Path $scriptPath -Value $installerScript -Encoding UTF8
    & $compiler $scriptPath
    if ($LASTEXITCODE -ne 0) {
        throw "Inno Setup konnte den Installer nicht erstellen (Exitcode $LASTEXITCODE)."
    }

    $output = Join-Path $installerDirectory "ULTRON-AI-Setup.exe"
    if (-not (Test-Path $output)) {
        throw "Der Installer wurde nicht erstellt: $output"
    }

    "Installierbares Windows-Setup: {0:N1} MB" -f ((Get-Item $output).Length / 1MB)
}
finally {
    if (Test-Path $scriptPath) {
        Remove-Item $scriptPath -Force
    }
}
