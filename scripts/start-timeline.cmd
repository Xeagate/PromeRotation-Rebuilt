@echo off
setlocal
cd /d "%~dp0.."

where node >nul 2>&1
if errorlevel 1 (
  echo Node.js 20 or newer is required.
  echo Install it from https://nodejs.org/
  pause
  exit /b 1
)

for /f %%v in ('node -p "Number(process.versions.node.split('.')[0])"') do set NODE_MAJOR=%%v
if not defined NODE_MAJOR (
  echo Could not determine the Node.js version.
  pause
  exit /b 1
)
if %NODE_MAJOR% LSS 20 (
  echo Node.js 20 or newer is required. Found major version %NODE_MAJOR%.
  pause
  exit /b 1
)

echo Starting the local timeline editor at http://127.0.0.1:4173/ptl.html
echo Press Ctrl+C to stop.
start "" powershell -NoProfile -WindowStyle Hidden -Command "Start-Sleep -Seconds 2; Start-Process 'http://127.0.0.1:4173/ptl.html'"
node web/server.mjs
if errorlevel 1 (
  echo Timeline editor exited with an error.
  pause
  exit /b 1
)
