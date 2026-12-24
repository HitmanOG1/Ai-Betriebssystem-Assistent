$ErrorActionPreference = "Stop"
$repositoryRoot = Split-Path -Parent $PSScriptRoot
$publishDirectory = Join-Path $repositoryRoot "artifacts/release"

if (Test-Path $publishDirectory) {
    Remove-Item $publishDirectory -Recurse -Force
}

dotnet publish (Join-Path $repositoryRoot "src/Ultron.Desktop/Ultron.Desktop.csproj") `
    --configuration Release `
    --runtime win-x64 `
    --self-contained true `
    --output $publishDirectory `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -p:DebugSymbols=false `
    -p:DebugType=None

if ($LASTEXITCODE -ne 0) {
    throw "Der eigenständige Windows-Release-Build ist fehlgeschlagen (Exitcode $LASTEXITCODE)."
}

$executable = Join-Path $publishDirectory "ULTRON AI.exe"
if (-not (Test-Path $executable)) {
    throw "Der Publish hat keine ausführbare Datei erzeugt: $executable"
}

"Eigenständige ULTRON-EXE: {0:N1} MB" -f ((Get-Item $executable).Length / 1MB)
