@echo off
rem Opens Constellate on a live workspace you choose, with your signed-in Claude Code. See START-HERE.txt.
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0Start-Live.ps1" %*
if errorlevel 1 pause
