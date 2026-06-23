$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$project = Join-Path $root "CBT.Web\CBT.Web.csproj"
$publishDir = Join-Path $root "CBT.Web\publish"
$dotnetHome = Join-Path $root ".dotnet-home"

$env:DOTNET_CLI_HOME = $dotnetHome
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = "1"
$env:DOTNET_NOLOGO = "1"

dotnet publish $project `
  -c Release `
  -r win-x64 `
  --self-contained true `
  -o $publishDir `
  /p:PublishSingleFile=false `
  /p:PublishReadyToRun=false

if ($LASTEXITCODE -ne 0) {
  throw "dotnet publish failed with exit code $LASTEXITCODE"
}

Write-Host ""
Write-Host "Publish complete:"
Write-Host $publishDir
Write-Host ""
Write-Host "Next: compile CBT_Setup.iss with Inno Setup."
