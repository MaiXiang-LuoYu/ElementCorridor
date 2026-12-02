@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0publish-release.ps1" %*
if errorlevel 1 echo Release failed. Read the error above and try again.
pause
