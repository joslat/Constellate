[CmdletBinding()]
param([switch]$Check, [switch]$Stamp)
$ErrorActionPreference = 'Stop'
if ($Check -and $Stamp) { throw 'Choose -Check or -Stamp.' }
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$dataPath = Join-Path $repo 'docs/progress-data.json'
$outputPath = Join-Path $repo 'docs/progress.html'
$templatePath = Join-Path $PSScriptRoot 'progress.template.html'
$qualityPath = Join-Path $repo 'docs/acceptance/ui-ux-gate.json'
$utf8 = New-Object Text.UTF8Encoding($false)
$raw = [IO.File]::ReadAllText($dataPath).Replace("`r`n", "`n")
if ($Stamp) {
    $pattern = '("updatedAt"\s*:\s*")[^"]+("),'
    $matcher = New-Object Text.RegularExpressions.Regex($pattern)
    if ($matcher.Matches($raw).Count -ne 1) { throw 'Expected one updatedAt field.' }
    $raw = $matcher.Replace($raw, ('${1}' + [DateTimeOffset]::UtcNow.ToString('o') + '${2},'), 1)
}
$data = ConvertFrom-Json -InputObject $raw
if ($data.schemaVersion -ne 2 -or $data.tracks.Count -ne 8) { throw 'Expected schema2 and eight tracks.' }
$sourcePaths = @('src', 'tests', 'fixture', 'demo', 'tools/relate', 'tools/progress', 'tools/release', 'tools/acceptance', 'docs/acceptance', 'docs/reviews', 'docs/tracks',
    'docs/execution-plan.md', 'docs/execution-rules.md', 'docs/dependencies.md', 'docs/build-authority.md', 'docs/reuse.md',
    'docs/contract-decisions-mind-restore.md',
    'docs/contract-decisions-cli-observations.md',
    'docs/contract-decisions-cli-bridge.md',
    'docs/contract-decisions-subagents.md',
    'docs/contract-decisions-reset-balances.md',
    'docs/contract-decisions-handover.md',
    'docs/design/build-plan.md', 'docs/design/application.md', 'docs/design/screens.md',
    'docs/design/agentic-workspace-visual-language.md', 'docs/design/proposal.md', 'AGENTS.md', 'CLAUDE.md', '.mcp.json', '.mind/.gitignore', 'README.md', 'Directory.Build.props', 'global.json',
    'Constellate.slnx', 'Open-Constellate-Replay.cmd', 'Open-Constellate-Review.cmd', 'Start-Constellate-Live.cmd', 'Start-Constellate-Claude.cmd', '.github/workflows/ci.yml')
[string[]]$files = @(& git -C $repo ls-files --cached --others --exclude-standard -- $sourcePaths)
if ($LASTEXITCODE -ne 0) { throw 'Cannot inspect source files for progress freshness.' }
[Array]::Sort($files, [StringComparer]::Ordinal)
$hash = [Security.Cryptography.SHA256]::Create()
try {
    $manifest = New-Object Text.StringBuilder
    foreach ($file in $files) {
        $content = [IO.File]::ReadAllBytes((Join-Path $repo $file))
        if ([IO.Path]::GetExtension($file) -in @('.cs', '.csproj', '.md', '.json', '.jsonl', '.cypher', '.yml', '.xml', '.ps1', '.cmd', '.slnx', '.props')) {
            $text = [Text.Encoding]::UTF8.GetString($content).TrimStart([char]0xFEFF).Replace("`r`n", "`n")
            $content = [Text.Encoding]::UTF8.GetBytes($text)
        }
        $digest = [BitConverter]::ToString($hash.ComputeHash($content)).Replace('-', '').ToLowerInvariant()
        [void]$manifest.Append($file.Replace('\', '/')).Append([char]0).Append($digest).Append("`n")
    }
    $sourceFingerprint = [BitConverter]::ToString($hash.ComputeHash([Text.Encoding]::UTF8.GetBytes($manifest.ToString()))).Replace('-', '').ToLowerInvariant()
} finally { $hash.Dispose() }
if ($Stamp) {
    $raw = [regex]::Replace($raw, '("sourceFingerprint"\s*:\s*")[^"]+("),', ('${1}' + $sourceFingerprint + '${2},'))
} elseif ($data.sourceFingerprint -cne $sourceFingerprint) {
    throw 'Source/review progress changed. Update progress-data.json and run Update-Progress.ps1 -Stamp.'
}
$ids = New-Object 'Collections.Generic.HashSet[string]'
$trackIds = New-Object 'Collections.Generic.HashSet[string]'
$statuses = @('done', 'active', 'review', 'blocked', 'planned', 'deferred')
$phases = @('recorded', 'live', 'collaboration', 'desktop-frame', 'native-navigator', 'workspace-lifecycle', 'release')
foreach ($track in $data.tracks) {
    if ($track.id -notmatch '^[A-H]$' -or -not $trackIds.Add($track.id)) { throw 'Invalid or duplicate track id.' }
    foreach ($task in $track.tasks) {
        if ($task.id -notmatch ('^' + $track.id + '[1-9][0-9]*$') -or -not $ids.Add($task.id)) { throw "Invalid/duplicate task: $($task.id)" }
        if ($statuses -notcontains $task.status -or $phases -notcontains $task.phase) { throw "Unknown task state/phase: $($task.id)" }
        if (-not $task.title -or -not $task.detail) { throw "Missing task content: $($task.id)" }
    }
    if ($track.wholeTrackComplete -and @($track.tasks | Where-Object { $_.status -ne 'done' }).Count) { throw "Incomplete tasks in accepted track $($track.id)." }
}
function Assert-StringArray([object]$value, [string]$field, [switch]$NonEmpty) {
    if ($value -isnot [Array] -or ($NonEmpty -and $value.Count -eq 0)) { throw "Expected array: $field" }
    foreach ($entry in $value) {
        if ($entry -isnot [string] -or [string]::IsNullOrWhiteSpace($entry)) { throw "Expected nonempty string in $field" }
    }
}
# Technical predecessors and phase eligibility are deliberately separate.
$taskMap = @{}
foreach ($track in $data.tracks) { foreach ($task in $track.tasks) { $taskMap[$task.id] = $task } }
$gateMap = @{}
foreach ($gate in $data.deliveryFlow) {
    if ($gate.id -notmatch '^[a-z][a-z-]*$' -or $gateMap.ContainsKey($gate.id)) { throw 'Invalid/duplicate delivery gate.' }
    if (@('verified','active','planned','cut') -notcontains $gate.state -or -not $gate.title -or -not $gate.reason) { throw "Invalid delivery gate: $($gate.id)" }
    Assert-StringArray $gate.dependsOn "gate $($gate.id) predecessors"
    $gateMap[$gate.id] = $gate
}
if (-not $gateMap.Count) { throw 'Missing delivery order.' }
function Assert-DependencyGraph($map) {
    $state = @{}
    function Visit-DependencyNode([string]$id, $nodes, $visited) {
        if ($visited[$id] -eq 1) { throw "Dependency cycle at $id" }
        if ($visited[$id] -eq 2) { return }
        $visited[$id] = 1
        $seen = New-Object 'Collections.Generic.HashSet[string]'
        foreach ($prior in $nodes[$id].dependsOn) {
            if (-not $nodes.ContainsKey($prior) -or $prior -eq $id -or -not $seen.Add($prior)) { throw "Invalid predecessor $prior for $id" }
            Visit-DependencyNode $prior $nodes $visited
        }
        $visited[$id] = 2
    }
    foreach ($key in $map.Keys) { Visit-DependencyNode $key $map $state }
}
foreach ($task in $taskMap.Values) {
    Assert-StringArray $task.dependsOn "task $($task.id) predecessors"
    if ($task.requiresGate -and -not $gateMap.ContainsKey($task.requiresGate)) { throw "Unknown phase gate: $($task.id)" }
    if ($task.status -eq 'blocked' -and -not $task.blocker) { throw "Blocked task needs a blocker record: $($task.id)" }
    if ($task.blocker) {
        if ($task.blocker.reason -isnot [string] -or $task.blocker.unblocksWhen -isnot [string] -or [string]::IsNullOrWhiteSpace($task.blocker.reason) -or [string]::IsNullOrWhiteSpace($task.blocker.unblocksWhen)) { throw "Blocked task needs reason and unblock condition: $($task.id)" }
        Assert-StringArray $task.blocker.evidence "task $($task.id) blocker evidence" -NonEmpty
    }
}
Assert-DependencyGraph $taskMap
Assert-DependencyGraph $gateMap
function Assert-DeliveryGateState($map) {
    $cuttable = @('subagents','worktrees','second-harness','handover','memory','presence')
    foreach ($gate in $map.Values) {
        if ($gate.state -eq 'cut') {
            if ($cuttable -notcontains $gate.id -or [string]::IsNullOrWhiteSpace($gate.cutReason)) { throw "Required gate cannot be cut or cut reason missing: $($gate.id)" }
            Assert-StringArray $gate.cutEvidence "gate $($gate.id) cut evidence" -NonEmpty
        }
        if (@('verified','active','cut') -contains $gate.state) {
            foreach ($prior in $gate.dependsOn) {
                if (@('verified','cut') -notcontains $map[$prior].state) { throw "Gate $($gate.id) precedes unaccepted $prior" }
            }
        }
    }
}
Assert-DeliveryGateState $gateMap

foreach ($next in $data.next) { if (-not $ids.Contains($next.task)) { throw "Unknown next-task id: $($next.task)" } }
$testSum = 0
foreach ($suite in $data.checkpoint.suites) { $testSum += $suite[1] }
if ($testSum -ne $data.checkpoint.passed) { throw 'Test suite totals do not match the recorded pass count.' }
if ($data.activeWork) {
    if (-not $data.activeWork.scope -or -not $data.activeWork.title -or -not $data.activeWork.summary -or @($data.activeWork.steps).Count -eq 0) { throw 'Invalid current-work board.' }
    $workIds = New-Object 'Collections.Generic.HashSet[string]'
    foreach ($step in $data.activeWork.steps) {
        if ($step.id -notmatch '^[a-z][a-z-]*$' -or -not $workIds.Add($step.id) -or $statuses -notcontains $step.status -or -not $step.title -or -not $step.detail) { throw 'Invalid current-work checkpoint.' }
    }
    foreach ($item in $data.activeWork.evidence) { if (-not $item.label -or -not $item.value -or -not $item.detail) { throw 'Invalid current-work evidence.' } }
}
$links = @($data.links | ForEach-Object { $_.href }) + @($data.tracks | ForEach-Object { $_.reviews.report })
if ($data.activeWork) { $links += @($data.activeWork.links | ForEach-Object { $_.href }) }
$links += @($gateMap.Values | Where-Object { $_.state -eq 'cut' } | ForEach-Object { $_.cutEvidence })
$links += @($taskMap.Values | Where-Object { $_.blocker } | ForEach-Object { $_.blocker.evidence })
$prefix = $repo.TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
$comparison = if ([IO.Path]::DirectorySeparatorChar -eq '\') { [StringComparison]::OrdinalIgnoreCase } else { [StringComparison]::Ordinal }
foreach ($link in $links) {
    $target = [IO.Path]::GetFullPath((Join-Path (Join-Path $repo 'docs') $link.Split('#')[0]))
    if (-not $target.StartsWith($prefix, $comparison) -or -not [IO.File]::Exists($target)) { throw "Invalid progress evidence link: $link" }
}
$qualityRaw = [IO.File]::ReadAllText($qualityPath).Replace("`r`n", "`n")
$quality = ConvertFrom-Json -InputObject $qualityRaw
if ($quality.schemaVersion -ne 1 -or $quality.milestone -cne 'D9' -or $quality.passScore -ne 85 -or $quality.stretchScore -ne 92 -or $quality.categoryFloor -ne 3 -or $quality.maximumFixRounds -ne 2) { throw 'Unexpected UI quality gate policy; record and review amendments explicitly.' }
if ($quality.categories.Count -ne 6 -or ($quality.categories | Measure-Object -Property weight -Sum).Sum -ne 100) { throw 'Invalid UI quality rubric weights.' }
$requiredQualityWeights = @{spec=25;tasks=25;clarity=20;controls=15;access=10;demo=5}
foreach ($pair in $requiredQualityWeights.GetEnumerator()) {
    $matching = @($quality.categories | Where-Object { $_.id -ceq $pair.Key -and ($_.weight -is [int] -or $_.weight -is [long]) -and $_.weight -eq $pair.Value })
    if ($matching.Count -ne 1) { throw 'UI quality category identities/weights changed; the fixed rubric must not be redistributed.' }
}
if ($taskMap.D9.status -eq 'done' -and -not $quality.acceptanceRecord.reviewDocument) { throw 'D9 needs a final evidence acceptance record; numeric scores cannot accept it.' }
$template = [IO.File]::ReadAllText($templatePath).Replace("`r`n", "`n")
if ([regex]::Matches($template, '__PROGRESS_DATA__').Count -ne 1) { throw 'Expected one data placeholder.' }
$embedded = $raw.Trim().Replace('<', '\u003c').Replace('&', '\u0026')
if ([regex]::Matches($template, '__UI_GATE_DATA__').Count -ne 1) { throw 'Expected one quality data placeholder.' }
$qualityEmbedded = $qualityRaw.Trim().Replace('<', '\u003c').Replace('&', '\u0026')
$rendered = $template.Replace('__PROGRESS_DATA__', $embedded).Replace('__UI_GATE_DATA__', $qualityEmbedded)
if ($Check) {
    if (-not [IO.File]::Exists($outputPath) -or [IO.File]::ReadAllText($outputPath).Replace("`r`n", "`n") -cne $rendered) {
        throw 'Progress HTML is stale. Run tools/progress/Update-Progress.ps1 after updating progress-data.json.'
    }
    Write-Output "Progress snapshot current: 8 tracks, $($ids.Count) tracked tasks, $testSum recorded passing tests."
} else {
    if ($Stamp) { [IO.File]::WriteAllText($dataPath, $raw, $utf8) }
    [IO.File]::WriteAllText($outputPath, $rendered, $utf8)
    Write-Output "Updated docs/progress.html: 8 tracks, $($ids.Count) tracked tasks."
}
