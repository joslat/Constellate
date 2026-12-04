@echo off
setlocal
pwsh.exe -NoLogo -NoProfile -File "%~dp0tools\release\Start-Constellate-Live.ps1" -ClaudeAccount %*
set "liveExit=%ERRORLEVEL%"
if not "%liveExit%"=="0" (
    echo(
    echo The Claude account workspace could not open. Check the message above.
)
if "%~1"=="" pause
exit /b %liveExit%
