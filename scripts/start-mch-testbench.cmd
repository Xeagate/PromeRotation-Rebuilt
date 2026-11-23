@echo off
setlocal
cd /d "%~dp0.."
where dotnet >nul 2>nul
if errorlevel 1 (
  echo .NET 10 SDK was not found.
  echo Install the .NET 10 SDK, then run this launcher again.
  start "" "https://dotnet.microsoft.com/download/dotnet/10.0"
  pause
  exit /b 1
)
dotnet run --project tools\MchTestBench
if errorlevel 1 (
  echo.
  echo Xaiver MCH Test Bench could not start. Review the error above.
  pause
)
