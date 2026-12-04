@echo off
setlocal
pwsh.exe -NoLogo -NoProfile -File "%~dp0tools\release\Open-Constellate-Replay.ps1" %*
set "replayExit=%ERRORLEVEL%"
if not "%replayExit%"=="0" if "%~1"=="" pause
exit /b %replayExit%
