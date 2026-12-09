#Requires -Version 7.4
[CmdletBinding()]
param([switch]$VerifyOnly, [switch]$PrepareObservation)

$ErrorActionPreference = 'Stop'
if ($VerifyOnly -and $PrepareObservation) { throw 'Use either -VerifyOnly or -PrepareObservation.' }
if (-not $IsWindows) { throw 'The saved-history review uses the verified Windows viewer.' }
. (Join-Path $PSScriptRoot 'ReplayKit.Common.ps1')
$checkout = Assert-ReplayKitRealPath ([IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..')))
$prepared = Join-Path $checkout '.relate/d9-caption-viewer-e662b83-20261204'
if (![IO.Path]::Exists($prepared)) {
    # The viewer and its saved history were prepared on the owner's machine for a participant review and are not in Git.
    [Console]::Error.WriteLine('This saved-history review needs a viewer prepared on the machine where it was recorded; ' +
        'a plain clone does not have it. Open Open-Constellate-Replay.cmd for the recorded run instead, or see README.md, "Setup and run".')
    exit 1
}
$binding = Get-ReplayKitFile $prepared 'source-binding.json'
$bindingHash = (Get-FileHash -LiteralPath $binding).Hash
if ($bindingHash -cne 'B215DC94E312AE96FFC16D26E3F78B1F87E578367A157EFF60F67A726A000BF7') {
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

if ($VerifyOnly -or $PrepareObservation) {
    $result = [ordered]@{Source=$pins.Revision; VerifiedFiles=$files.Count; Events=$facts.Events; ReadOnly=$true}
    if ($PrepareObservation) {
        $taskSheet = Get-ReplayKitFile $checkout 'docs/acceptance/ui-ux-legend.md'
        $taskSheetHash = (Get-FileHash -LiteralPath $taskSheet).Hash
        $verifiedAt = [DateTimeOffset]::UtcNow.ToString('o')
        $folder = Join-Path $checkout ('.relate/d9-observations/' + [Guid]::NewGuid().ToString('N'))
        [void](Assert-ReplayKitRealPath $folder)
        [void][IO.Directory]::CreateDirectory($folder)
        $path = Join-Path (Assert-ReplayKitRealPath $folder) 'observation.md'
        $body = @"
# D9 participant observation

Prepared for the observer. Fill in the observations during the participant review.

- **Preflight verified at** $verifiedAt
- **Viewer source** $($pins.Revision)
- **Viewer binding SHA-256** $bindingHash
- **Viewer files verified** $($files.Count)
- **Saved history SHA-256** $($pins.HistorySha256)
- **Saved history events** $($facts.Events)
- **Task sheet SHA-256** $taskSheetHash

## Participant session

- Review date and time:
- Participant familiarity with this version and story:
- Observer and timing method:
- Window size and display scale:

Use the five tasks in docs/acceptance/ui-ux-legend.md. Record what the
participant finds, how long it takes, and any help used. Use unmeasured
where timing was missed.

| Task | What the participant found or did | Unaided, needed help, or stopped | Elapsed time | Help or friction |
| --- | --- | --- | --- | --- |
| 1 | | | | |
| 2 | | | | |
| 3 | | | | |
| 4 | | | | |
| 5 | | | | |

## Physical top-row Ctrl+3

After the tasks, start in Workspace with a visible selected record at a
known replay clock and focus outside the composer.

| State | View | Focus | Selection | Clock |
| --- | --- | --- | --- | --- |
| Before | | | | |
| After | | | | |

- Physical keypress observed:
- Result or friction:

Reviewers use these observations with docs/acceptance/ui-ux-gate.md.
"@
        $writer = [IO.StreamWriter]::new([IO.File]::Open($path, [IO.FileMode]::CreateNew), [Text.UTF8Encoding]::new($false))
        try { $writer.WriteLine($body) }
        finally { $writer.Dispose() }
        $result['ObservationPath'] = $path
    }
    [pscustomobject]$result
    return
}
Push-Location -LiteralPath $viewer
try {
    & $program show $recording | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Saved-history viewer exited $LASTEXITCODE." }
}
finally { Pop-Location }
