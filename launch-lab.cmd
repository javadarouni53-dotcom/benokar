@echo off
title BenoKar V15 - Review
cd /d "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0start-lab.ps1"
if errorlevel 1 (
  pause
  exit /b 1
)
exit /b 0
