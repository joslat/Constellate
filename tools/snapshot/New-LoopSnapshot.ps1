<#
.SYNOPSIS
Builds demo/constellate-loop.rl, the single-file Relate store of the recorded loop.

.DESCRIPTION
Replays the public recording, clones the resulting store to one .rl file, checks the proof query
on the clone, and only then moves the file to demo/constellate-loop.rl. It fails if the proof row
is not exactly the expected one. Needs PowerShell 7 and the .NET SDK. Run from any folder.
#>
[CmdletBinding()]
param(
    [string]$Recording = (Join-Path $PSScriptRoot '../../demo/recordings/first-live-claude/manifest.json'),
    [string]$Destination = (Join-Path $PSScriptRoot '../../demo/constellate-loop.rl')
)
$ErrorActionPreference = 'Stop'
$checkout = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$Recording = [IO.Path]::GetFullPath($Recording)
$Destination = [IO.Path]::GetFullPath($Destination)
$work = Join-Path $checkout '.relate/snapshot-work'
if (Test-Path -LiteralPath $work) { Remove-Item -LiteralPath $work -Recurse -Force }
New-Item -ItemType Directory -Path $work | Out-Null

# 1. Replay the public recording and read the store path from its JSON report.
$lines = & pwsh -NoProfile -File (Join-Path $checkout 'demo/replay.ps1') -Recording $Recording -Verify -Moment Passing 2>&1 | ForEach-Object { "$_" }
if ($LASTEXITCODE -ne 0) { $lines | Select-Object -Last 40 | Write-Host; throw "Replay failed with exit code $LASTEXITCODE." }
$start = -1
for ($i = 0; $i -lt $lines.Count; $i++) { if ($lines[$i] -eq '{') { $start = $i } }
if ($start -lt 0) { throw 'The replay printed no JSON report.' }
$report = ($lines[$start..($lines.Count - 1)] -join "`n") | ConvertFrom-Json
$store = $report.DataPath
if (-not $store -or -not (Test-Path -LiteralPath $store)) { throw "The report has no usable DataPath: '$store'." }

# 2. The Relate binary, the same one the replay used.
$relate = $env:CONSTELLATE_RELATE_BINARY
if (-not $relate) { & (Join-Path $checkout 'tools/relate/Get-Relate.ps1') | Out-Null; $relate = $env:CONSTELLATE_RELATE_BINARY }
if (-not $relate -or -not (Test-Path -LiteralPath $relate)) { throw 'Relate binary not found. Run tools/relate/Get-Relate.ps1.' }

# 3. Clone to a temporary .rl.
$temporary = Join-Path $work 'constellate-loop.rl'
& $relate clone $store $temporary
if ($LASTEXITCODE -ne 0) { throw "relate clone exited with $LASTEXITCODE." }

# 4. The proof query must return exactly the expected row.
$proof = Get-Content -LiteralPath (Join-Path $checkout 'demo/checkpoint-proof.cypher') -Raw
$json = $proof | & $relate query -d $temporary --read-only --json
if ($LASTEXITCODE -ne 0) { throw "The proof query exited with $LASTEXITCODE." }
$parsed = ($json -join "`n") | ConvertFrom-Json
$rows = @($parsed.data)
if ($rows.Count -ne 1) { throw "The proof query returned $($rows.Count) rows, expected 1." }
$row = $rows[0]
$checks = [ordered]@{
    rowsBefore          = $row.rowsBefore -eq 23
    missingBefore       = (ConvertTo-Json -InputObject @($row.missingBefore) -Compress) -eq '[17]'
    rowsAfter           = $row.rowsAfter -eq 24
    missingAfter        = @($row.missingAfter).Count -eq 0
    approvedBy          = $row.approvedBy -ceq 'you'
    approvedInstruction = $row.approvedInstruction -ceq 'The importer must save each row and its checkpoint together.'
    earlierRuleRecipients = (ConvertTo-Json -InputObject @($row.earlierRuleRecipients) -Compress) -ceq '["Importer","Proposer"]'
    correctedRecipient  = $row.correctedRecipient -ceq 'Fixer'
    correctedFile       = $row.correctedFile -ceq 'ImportBatch.cs'
    deliveryBasis       = $row.deliveryBasis -ceq 'tool returned'
    controlRule         = $row.controlRule -ceq 'summary.format'
    controlFile         = $row.controlFile -ceq 'SummaryExport.cs'
}
$bad = @($checks.GetEnumerator() | Where-Object { -not $_.Value } | ForEach-Object { $_.Key })
if ($bad.Count -gt 0) { throw "The proof row is wrong in: $($bad -join ', '). Row: $($row | ConvertTo-Json -Compress)" }

# 5. Move into place and report.
Move-Item -LiteralPath $temporary -Destination $Destination -Force
Remove-Item -LiteralPath $work -Recurse -Force
$nodes = (& $relate -d $Destination --read-only --csv --noheader 'MATCH (n) RETURN count(n)') | Select-Object -First 1
$rels = (& $relate -d $Destination --read-only --csv --noheader 'MATCH ()-[r]->() RETURN count(r)') | Select-Object -First 1
Write-Host "Wrote $Destination"
Write-Host "Nodes: $nodes  Relationships: $rels  Size: $((Get-Item -LiteralPath $Destination).Length) bytes"
Write-Host 'Proof row verified: 23 rows before (missing 17), 24 after, approved by you, exact sentence.'
