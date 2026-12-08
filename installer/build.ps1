# Builds the HandMouse installer (stage 7, ADR 0037):
#   1. the gesture service with PyInstaller -> installer\out\gesture-service
#   2. the app, self-contained win-x64      -> installer\out\app
#   3. the setup with Inno Setup            -> installer\out\HandMouse-Setup-<version>.exe
# Run from the repository root:  powershell -ExecutionPolicy Bypass -File installer\build.ps1
# Needs: uv, the .NET SDK from app\global.json, Inno Setup 6 (ISCC.exe).

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$out = Join-Path $PSScriptRoot 'out'

function Find-Iscc {
    $candidates = @(
        (Get-Command ISCC.exe -ErrorAction SilentlyContinue | ForEach-Object Source),
        "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
        "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
        "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
    )
    foreach ($c in $candidates) { if ($c -and (Test-Path $c)) { return $c } }
    throw 'Inno Setup 6 (ISCC.exe) not found: winget install JRSoftware.InnoSetup'
}

$iscc = Find-Iscc
# the single project version (ADR 0038)
$version = ([xml](Get-Content (Join-Path $root 'app\Directory.Build.props') -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
if (-not $version) { throw 'Version not found in app\Directory.Build.props' }
Write-Host "== HandMouse $version"
if (Test-Path $out) { Remove-Item $out -Recurse -Force }
New-Item -ItemType Directory $out | Out-Null

Write-Host '== gesture service (PyInstaller)'
Push-Location (Join-Path $root 'gesture-service')
try {
    uv run pyinstaller gesture-service.spec --noconfirm
    if ($LASTEXITCODE -ne 0) { throw 'PyInstaller failed' }
    Copy-Item 'dist\gesture-service' (Join-Path $out 'gesture-service') -Recurse
} finally { Pop-Location }

Write-Host '== app (dotnet publish, self-contained win-x64)'
Push-Location (Join-Path $root 'app')
try {
    dotnet publish src/HandMouse.App -c Release -r win-x64 --self-contained -p:DebugType=none -o (Join-Path $out 'app')
    if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed' }
} finally { Pop-Location }

Write-Host '== setup (Inno Setup)'
& $iscc "/DAppVersion=$version" (Join-Path $PSScriptRoot 'HandMouse.iss')
if ($LASTEXITCODE -ne 0) { throw 'ISCC failed' }
Get-ChildItem $out -Filter 'HandMouse-Setup-*.exe' | ForEach-Object { Write-Host "built $($_.FullName) ($([math]::Round($_.Length / 1MB)) MB)" }
