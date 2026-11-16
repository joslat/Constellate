# Execution setup verification

16 November 2026. The persistent delivery goal is active and quotes the goal paragraph from
[execution-rules.md](../execution-rules.md), with all nine rules referenced. The tracker is
[execution-plan.md](../execution-plan.md). This report records documentation verification, not
implementation acceptance or approval of the contract decision package.

## Ran

The coordinator ran the following PowerShell check from the repository root:

````powershell
$ErrorActionPreference = 'Stop'
$expectedHashes = @'
[{"Path":"C:\\git\\joslat\\Constellate\\src\\Constellate.Contracts\\Constellate.Contracts.csproj","Hash":"C2E0E45D843B759BC20A3EF9874328E21A786B31183D6EA405058DABEFDFB17C"},{"Path":"C:\\git\\joslat\\Constellate\\src\\Constellate.Contracts\\IMindStore.cs","Hash":"EA6ECE872EC77F0D923A8CA55A60FAB816E7342E75DF36FA49383E249214784C"},{"Path":"C:\\git\\joslat\\Constellate\\src\\Constellate.Contracts\\Ledger.md","Hash":"DDAA59D400A437C9AF55D20267907CB8DBC1B89E7857A0E89A65AA2D4080C328"},{"Path":"C:\\git\\joslat\\Constellate\\src\\Constellate.Contracts\\SceneEvent.cs","Hash":"FF45536526062CC021DFF76B8A5EA3A60D034F226E4AF2F87440FE51791183CB"},{"Path":"C:\\git\\joslat\\Constellate\\src\\Constellate.Contracts\\schema.cypher","Hash":"372EA0A6561F88490829D2C29B24ABF0A0AF4AB65B6AD7E65B3BBB0E9AB393F9"},{"Path":"C:\\git\\joslat\\Constellate\\src\\Constellate.Contracts\\Tools.md","Hash":"14FEC6E7011F91AD1B343CA2D6ABB568E2B3940FF73DB660D988080742DAD7CA"},{"Path":"C:\\git\\joslat\\Constellate\\demo\\seed.cypher","Hash":"DF0D493FAC1278280C24D632A0A0CE3484617EF96BD4D96CEF6DF94918AC99A8"},{"Path":"C:\\git\\joslat\\Constellate\\demo\\checkpoint-story.events.jsonl","Hash":"57A8B6B220DDBCD9FEE7AD775B3C5C1901BA40CC8F6770651CD1C1FF21E96F12"}]
'@ | ConvertFrom-Json
foreach ($expected in $expectedHashes) {
  if ((Get-FileHash -LiteralPath $expected.Path -Algorithm SHA256).Hash -ne $expected.Hash) { throw "Protected file changed: $($expected.Path)" }
}
Write-Output 'PASS: all 8 protected contract/project/seed/story files are unchanged.'
$docPaths = @('docs/execution-rules.md', 'docs/execution-plan.md', 'docs/track-increments.md', 'docs/contract-decisions-v1.md') + @(Get-ChildItem -LiteralPath 'docs/reviews' -Filter '*.md' -File | Select-Object -ExpandProperty FullName) + @(Get-ChildItem -LiteralPath 'docs/tracks' -Filter '*.md' -File | Select-Object -ExpandProperty FullName)
foreach ($documentPath in $docPaths) {
  $document = Get-Content -LiteralPath $documentPath -Raw -Encoding UTF8
  if ($document -match '(?m)[ \t]+$') { throw "Trailing whitespace in $documentPath" }
  foreach ($match in [regex]::Matches($document, '\]\(([^)]+)\)')) {
    $target = ($match.Groups[1].Value -split '#', 2)[0]
    if ($target -match '^https?://' -or $target -eq '') { continue }
    if (-not (Test-Path -LiteralPath (Join-Path (Split-Path $documentPath) $target))) { throw "Broken local link in ${documentPath}: $target" }
  }
}
Write-Output "PASS: $($docPaths.Count) planning/review/track documents have valid local links and no trailing whitespace."
$rules = Get-Content -LiteralPath 'docs/execution-rules.md' -Raw -Encoding UTF8
if (@([regex]::Matches($rules, '(?m)^## [1-9]\. ')).Count -ne 9) { throw 'Expected 9 numbered execution rules.' }
$proposal = Get-Content -LiteralPath 'docs/contract-decisions-v1.md' -Raw -Encoding UTF8
$covered = @([regex]::Matches($proposal, '(?m)^### P[1-9]\..*OPEN (.+)$') | ForEach-Object { [regex]::Matches($_.Groups[1].Value, '\d+') } | ForEach-Object { [int]$_.Value } | Sort-Object -Unique)
if (($covered -join ',') -ne ((1..27) -join ',')) { throw 'The proposal does not cover all OPEN entries.' }
Write-Output 'PASS: 9 execution rules; P1-P9 covers all 27 OPEN contract entries.'
if (@(Get-ChildItem -LiteralPath 'docs/tracks' -Filter '*.md' -File).Count -ne 8) { throw 'Expected 8 track briefs.' }
Write-Output 'PASS: all 8 track briefs exist; implementation and runtime tests remain unstarted.'
````

Exit code: 0. Output before this report was added:

```text
PASS: all 8 protected contract/project/seed/story files are unchanged.
PASS: 14 planning/review/track documents have valid local links and no trailing whitespace.
PASS: 9 execution rules; P1-P9 covers all 27 OPEN contract entries.
PASS: all 8 track briefs exist; implementation and runtime tests remain unstarted.
```

The goal tool independently returned status active, with docs/execution-rules.md and its goal
paragraph quoted in the objective. All eight briefs link to the rules/increments. Independent
proposal analysis and re-review are recorded in the adjacent review reports.

## Not run

No build, unit/integration test, live harness check, platform build, reference-project execution,
Git mutation or implementation track ran for this documentation update. Protected contract, seed
and story files remain unchanged. Historical scaffold/preflight results are in the build-start report.

## Current decision boundary

The concrete P1-P9 package is presented for the user's approval. AGENTS.md rules 1 and 12 require
that response before the coordinator changes the protected drafts or starts dependent tracks.
