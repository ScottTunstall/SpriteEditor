[CmdletBinding()]
param(
    [string]$IsccPath = ''
)

$ErrorActionPreference = 'Stop'

# WinForms and this packaging workflow are Windows-only.
if ($env:OS -ne 'Windows_NT') {
    throw 'SpriteEditor setup can only be built on Windows.'
}

$SetupDir = $PSScriptRoot
$RootDir = Split-Path -Parent $SetupDir
$SolutionPath = Join-Path $RootDir 'SpriteEditor.sln'
$SetupScript = Join-Path $SetupDir 'SpriteEditor.iss'
$ReleaseDir = Join-Path $RootDir 'src/SpriteEditor/bin/Release/net10.0-windows'

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw 'The .NET 10 SDK is required to build SpriteEditor.'
}

# Always build Release. Do not add a configuration parameter that can select Debug.
dotnet restore $SolutionPath
if ($LASTEXITCODE -ne 0) {
    throw "dotnet restore failed for $SolutionPath"
}

dotnet build $SolutionPath --configuration Release --no-restore
if ($LASTEXITCODE -ne 0) {
    throw "Release build failed for $SolutionPath"
}

if (-not (Test-Path (Join-Path $ReleaseDir 'SpriteEditor.exe'))) {
    throw "Release output was not found at $ReleaseDir"
}

if ([string]::IsNullOrWhiteSpace($IsccPath)) {
    $Candidates = @(
        "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
        "${env:ProgramFiles}\Inno Setup 6\ISCC.exe",
        "${env:ProgramFiles(x86)}\Inno Setup 7\ISCC.exe",
        "${env:ProgramFiles}\Inno Setup 7\ISCC.exe"
    )
    $IsccPath = $Candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
}

if ([string]::IsNullOrWhiteSpace($IsccPath) -or -not (Test-Path $IsccPath)) {
    throw 'Inno Setup ISCC.exe was not found. Install Inno Setup or pass -IsccPath.'
}

Push-Location $SetupDir
try {
    & $IsccPath $SetupScript
    if ($LASTEXITCODE -ne 0) {
        throw "Inno Setup compilation failed for $SetupScript"
    }
}
finally {
    Pop-Location
}

Write-Host "Created $(Join-Path $SetupDir 'Output/SpriteEditorSetup.exe')"
