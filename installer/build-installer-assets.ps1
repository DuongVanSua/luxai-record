# Build script for LuxAI Record installer assets.
# Run from repo root: .\installer\build-installer-assets.ps1

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$projectPath = Join-Path $repoRoot "src\LuxAIRecordDesktop\LuxAI.Record.Desktop.csproj"
$publishDir = Join-Path $PSScriptRoot "publish"
$pythonSrc = Join-Path $repoRoot "src\LuxAIRecordVoiceService"
$pythonDist = Join-Path $PSScriptRoot "python-dist"
$specFile = Join-Path $PSScriptRoot "LuxAI.Record.VoiceService.spec"
$buildWork = Join-Path $PSScriptRoot "pyinstaller-build"

Write-Host ""
Write-Host "=== Step 1: Publish LuxAI.Record.Desktop (win-x64, self-contained) ===" -ForegroundColor Cyan
New-Item -ItemType Directory -Force -Path $publishDir | Out-Null
dotnet publish $projectPath -c Release -r win-x64 --self-contained true -o $publishDir
if ($LASTEXITCODE -ne 0) { Write-Error "Desktop publish failed." }
Write-Host "  -> OK: $publishDir" -ForegroundColor Green

Write-Host ""
Write-Host "=== Step 2: Build LuxAI Record voice backend (PyInstaller) ===" -ForegroundColor Cyan

$venvPython = Join-Path $pythonSrc ".venv\Scripts\python.exe"
if (-not (Test-Path $venvPython)) {
    Write-Error @"
Python venv not found at: $venvPython
Please create it first:
  cd src\LuxAIRecordVoiceService
  python -m venv .venv
  .venv\Scripts\pip install -r requirements.txt
"@
}

Write-Host "  Installing / upgrading PyInstaller inside venv..."
& $venvPython -m pip install pyinstaller --quiet --upgrade
if ($LASTEXITCODE -ne 0) { Write-Error "pip install pyinstaller failed." }

Write-Host "  Running PyInstaller (this may take a few minutes)..."
& $venvPython -m PyInstaller --distpath $pythonDist --workpath $buildWork --noconfirm $specFile
if ($LASTEXITCODE -ne 0) { Write-Error "PyInstaller failed." }

$exePath = Join-Path $pythonDist "LuxAIRecordVoiceService\LuxAIRecordVoiceService.exe"
if (-not (Test-Path $exePath)) {
    Write-Error "PyInstaller succeeded but executable was not found at: $exePath"
}
Write-Host "  -> OK: $pythonDist\LuxAIRecordVoiceService\" -ForegroundColor Green

Write-Host ""
Write-Host "=== Build complete! ===" -ForegroundColor Green
Write-Host "Next: open installer\LuxAI.Record.iss in Inno Setup Compiler and click Build > Compile."
Write-Host "      Or run: & 'C:\Program Files (x86)\Inno Setup 6\ISCC.exe' installer\LuxAI.Record.iss"


