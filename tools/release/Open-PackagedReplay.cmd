@echo off
setlocal DisableDelayedExpansion
pushd "%~dp0" || exit /b 1
set "BITDEER_API_KEY="
start "" /wait ".\app\Constellate.App.exe" ^
    --recording ".\app\Story\recordings\first-live-claude\manifest.json" ^
    --relate-binary ".\relate\relate-windows-amd64.exe" --moment Passing
set "replayExit=%ERRORLEVEL%"
popd
if not "%replayExit%"=="0" (
    echo Constellate replay exited with code %replayExit%. See RUN.md in the extracted kit.
    pause
)
exit /b %replayExit%
