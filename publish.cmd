@echo off
cd /d "%~dp0"
echo Building DaftarMan release. Keep this window open.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0publish.ps1"
if errorlevel 1 (
 echo.
 echo Publish failed. Read the error above. Previous release is preserved.
) else (
 echo.
 echo Publish completed. Output: artifacts\release
 echo To run locally, open artifacts\release\launch-local.cmd
)
pause
