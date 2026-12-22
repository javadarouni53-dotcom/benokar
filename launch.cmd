@echo off
cd /d "%~dp0"
echo Open http://localhost:5080 after the server starts.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0start.ps1"
pause
