#Requires -Version 7.4
[CmdletBinding()]
param([switch]$VerifyOnly)

$ErrorActionPreference = 'Stop'
if (!$IsWindows) { throw 'Use demo/replay.ps1 for source replay on this platform.' }
. (Join-Path $PSScriptRoot 'ReplayKit.Common.ps1')
$repo = Assert-ReplayKitRealPath (Join-Path $PSScriptRoot '../..')
$revision = 'e1eba84'
$candidate = (Import-PowerShellDataFile -LiteralPath (Join-Path $PSScriptRoot 'FrozenCheckpointKits.psd1'))[$revision]
$kit = Assert-ReplayKitRealPath (Join-Path $repo $candidate.Kit)
$originalKey = $env:BITDEER_API_KEY
Push-Location -LiteralPath $repo
try {
    $env:BITDEER_API_KEY = $null
    if (![IO.Path]::Exists($kit)) {
        Write-Host 'Preparing the replay from source. The first build can take a few minutes.'
        $recording = Get-ReplayKitFile $repo 'demo/recordings/first-live-claude/manifest.json'
        & (Join-Path $repo 'demo/replay.ps1') -Recording $recording -Moment Passing -Verify:$VerifyOnly
        return
    }

    $manifest = Get-VerifiedWindowsWalkthroughManifest $kit $revision $candidate.Manifest
    $app = Get-ReplayKitFile $kit 'app/Constellate.App.exe'
    $relate = Get-ReplayKitFile $kit 'relate/relate-windows-amd64.exe'
    $recording = Get-ReplayKitFile $kit 'app/Story/recordings/first-live-claude/manifest.json'
    $replayRoot = Assert-ReplayKitRealPath (Join-Path $repo ('.relate/walkthrough-replay-' + [Guid]::NewGuid().ToString('N')))
    $launch = @('--recording',$recording,'--relate-binary',$relate,'--replay-root',$replayRoot,'--moment','Passing')
    Write-Host "Prepared replay $revision · $($manifest.Files.Count) verified files."
    if ($VerifyOnly) {
        $check = Invoke-ReplayKitProcess $app (@('--verify-replay') + $launch) $repo ([TimeSpan]::FromMinutes(3))
        if ($check.Exit -ne 0) { throw ('Replay verification exited {0}. {1}' -f $check.Exit, $check.Error) }
        Write-Output $check.Output
        return
    }
    & $app @launch | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "Constellate exited $LASTEXITCODE." }
} finally {
    $env:BITDEER_API_KEY = $originalKey
    Pop-Location
}
