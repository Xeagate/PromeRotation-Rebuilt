$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Parent $PSScriptRoot
Push-Location $repoRoot
try {
    if (-not (Get-Command node -ErrorAction SilentlyContinue)) {
        throw "Node.js 20 or newer is required."
    }
    Write-Host "Starting the local timeline editor at http://127.0.0.1:4173"
    Write-Host "Press Ctrl+C to stop."
    node web/server.mjs
    if ($LASTEXITCODE -ne 0) { throw "Timeline editor exited with code $LASTEXITCODE." }
}
finally {
    Pop-Location
}
