$ErrorActionPreference = "Stop"
$repositoryRoot = Split-Path -Parent $PSScriptRoot
$publishDirectory = Join-Path $repositoryRoot "artifacts/publish"

if (Test-Path $publishDirectory) {
    Remove-Item $publishDirectory -Recurse -Force
}

dotnet publish (Join-Path $repositoryRoot "src/Ultron.Desktop/Ultron.Desktop.csproj") `
    --configuration Release `
    --runtime win-x64 `
    --self-contained false `
    --output $publishDirectory

if ($LASTEXITCODE -ne 0) {
    throw "Der Windows-Release-Build ist fehlgeschlagen (Exitcode $LASTEXITCODE)."
}
