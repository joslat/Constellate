@echo off
setlocal
pwsh.exe -NoLogo -NoProfile -File "%~dp0tools\release\Open-SavedHistoryReview.ps1" %*
set "reviewExit=%ERRORLEVEL%"
if not "%reviewExit%"=="0" (
    echo(
    echo The saved review could not open. It uses PowerShell 7.4 or later and the prepared viewer files.
    if "%~1"=="" pause
)
exit /b %reviewExit%
