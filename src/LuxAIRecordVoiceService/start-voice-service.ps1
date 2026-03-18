# Start LuxAI Record voice backend (port 8765)
$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

$port = 8765
try {
    $existing = Get-NetTCPConnection -LocalPort $port -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($existing -and $existing.OwningProcess -gt 0) {
        Write-Host "Port $port is in use (PID: $($existing.OwningProcess)). Stopping previous process..." -ForegroundColor Yellow
        Stop-Process -Id $existing.OwningProcess -Force -ErrorAction SilentlyContinue
        Start-Sleep -Seconds 1
    }
} catch {
    Write-Host "Skipping port pre-check. If you hit error 10048, stop the previous backend process manually." -ForegroundColor DarkGray
}

if (-not (Test-Path .venv)) {
    python -m venv .venv
    & .\.venv\Scripts\Activate.ps1
    pip install -r requirements.txt
} else {
    & .\.venv\Scripts\Activate.ps1
}

Write-Host "LuxAI Record voice backend: http://127.0.0.1:$port"
Write-Host "  /health              - health check"
Write-Host "  POST /api/voice/command - command recognition endpoint"

$env:HF_HUB_DISABLE_SYMLINKS_WARNING = "1"
if (Test-Path "$PSScriptRoot\set-local-env.ps1") { . "$PSScriptRoot\set-local-env.ps1" }
python -c "from server import app; app.run(host='127.0.0.1', port=$port, threaded=True)"
