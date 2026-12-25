@echo off
setlocal
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0docs\demo\testar-api.ps1"
if %ERRORLEVEL% NEQ 0 pause
endlocal
