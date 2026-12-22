@echo off
setlocal
echo Starting DaftarMan with the IIS SQL Server connection.
echo Open http://localhost:5087 after the server starts. Press Ctrl+C to stop it.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0start-sql.ps1"
set "result=%ERRORLEVEL%"
if not "%result%"=="0" pause
exit /b %result%
