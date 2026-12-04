#Requires -Version 7.4
[CmdletBinding()]
param([switch]$VerifyOnly)

$ErrorActionPreference = 'Stop'
if (-not $IsWindows) { throw 'The saved-history review uses the verified Windows viewer.' }
. (Join-Path $PSScriptRoot 'ReplayKit.Common.ps1')
$checkout = Assert-ReplayKitRealPath ([IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..')))
$prepared = Join-Path $checkout '.relate/native-checkmark-0449c16-20261204'
$binding = Get-ReplayKitFile $prepared 'source-binding.json'
if ((Get-FileHash -LiteralPath $binding).Hash -cne '56248B04F6174F131F8356D75394FD417DB01771C9F07A0927CFED00CCB1A6F4') {
    throw 'The saved-history viewer binding differs from the reviewed copy.'
}
$pins = Get-Content -LiteralPath $binding -Raw | ConvertFrom-Json -AsHashtable
$viewer = Join-Path $prepared '04-saved-history-viewer'
$files = @(Get-ReplayKitInventory $viewer)
if ($files.Count -ne $pins.Viewer.Count) { throw 'The saved-history viewer has missing or unexpected files.' }
foreach ($file in $files) {
    if ($file.Sha256 -cne $pins.Viewer[$file.Path]) { throw "A saved-history viewer file differs from its pin: $($file.Path)" }
}
$recording = Get-ReplayKitFile $checkout '.relate/takeover-20261202/j11-canonical-private.json'
if ((Get-FileHash -LiteralPath $recording).Hash -cne $pins.HistorySha256) {
    throw 'The saved recording differs from the reviewed history.'
}
$program = Get-ReplayKitFile $viewer 'Constellate.SavedHistoryReview.exe'
$check = Invoke-ReplayKitProcess $program @('verify', $recording) $viewer ([TimeSpan]::FromSeconds(30))
if ($check.Exit -ne 0) { throw "Saved-history verification exited $($check.Exit)." }
$facts = $check.Output | ConvertFrom-Json
if ($facts.Origin -cne 'Store recording' -or $facts.Events -ne 140 -or $facts.WaitingFence -ne 95 -or
    $facts.PendingAtWaiting -ne 1 -or $facts.LatestFence -ne 140 -or
    $facts.IsReplay -cne $true -or $facts.IsConnected -cne $false -or $facts.CanCompose -cne $false) {
    throw 'Expected the verified disconnected, read-only saved-history review.'
}

if ($VerifyOnly) {
    [pscustomobject]@{Source=$pins.Revision; VerifiedFiles=$files.Count; Events=$facts.Events; ReadOnly=$true}
    return
}
Push-Location -LiteralPath $viewer
try {
    & $program show $recording | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Saved-history viewer exited $LASTEXITCODE." }
}
finally { Pop-Location }
