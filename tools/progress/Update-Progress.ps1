[CmdletBinding()]
param([switch]$Check, [switch]$Stamp)
$ErrorActionPreference = 'Stop'
if ($Check -and $Stamp) { throw 'Choose -Check or -Stamp.' }
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$dataPath = Join-Path $repo 'docs/progress-data.json'
$outputPath = Join-Path $repo 'docs/progress.html'
$templatePath = Join-Path $PSScriptRoot 'progress.template.html'
$utf8 = New-Object Text.UTF8Encoding($false)
$raw = [IO.File]::ReadAllText($dataPath).Replace("`r`n", "`n")
if ($Stamp) {
    $pattern = '("updatedAt"\s*:\s*")[^"]+("),'
    $matcher = New-Object Text.RegularExpressions.Regex($pattern)
    if ($matcher.Matches($raw).Count -ne 1) { throw 'Expected one updatedAt field.' }
    $raw = $matcher.Replace($raw, ('${1}' + [DateTimeOffset]::UtcNow.ToString('o') + '${2},'), 1)
}
$data = ConvertFrom-Json -InputObject $raw
if ($data.schemaVersion -ne 1 -or $data.tracks.Count -ne 8) { throw 'Expected schema1 and eight tracks.' }
$sourcePaths = @('src', 'tests', 'fixture', 'demo', 'tools/relate', 'tools/progress', 'docs/reviews', 'docs/tracks',
    'docs/execution-plan.md', 'docs/execution-rules.md', 'docs/build-authority.md', 'docs/reuse.md',
    'docs/design/build-plan.md', 'AGENTS.md', 'README.md', 'Directory.Build.props', 'global.json',
    'Constellate.slnx', '.github/workflows/ci.yml')
[string[]]$files = @(& git -C $repo ls-files --cached --others --exclude-standard -- $sourcePaths)
if ($LASTEXITCODE -ne 0) { throw 'Cannot inspect source files for progress freshness.' }
[Array]::Sort($files, [StringComparer]::Ordinal)
$hash = [Security.Cryptography.SHA256]::Create()
try {
    $manifest = New-Object Text.StringBuilder
    foreach ($file in $files) {
        $content = [IO.File]::ReadAllBytes((Join-Path $repo $file))
        if ([IO.Path]::GetExtension($file) -in @('.cs', '.csproj', '.md', '.json', '.jsonl', '.cypher', '.yml', '.xml', '.ps1', '.slnx', '.props')) {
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
$phases = @('recorded', 'live', 'collaboration', 'release')
foreach ($track in $data.tracks) {
    if ($track.id -notmatch '^[A-H]$' -or -not $trackIds.Add($track.id)) { throw 'Invalid or duplicate track id.' }
    foreach ($task in $track.tasks) {
        if ($task.id -notmatch ('^' + $track.id + '[1-9][0-9]*$') -or -not $ids.Add($task.id)) { throw "Invalid/duplicate task: $($task.id)" }
        if ($statuses -notcontains $task.status -or $phases -notcontains $task.phase) { throw "Unknown task state/phase: $($task.id)" }
        if (-not $task.title -or -not $task.detail) { throw "Missing task content: $($task.id)" }
    }
    if ($track.wholeTrackComplete -and @($track.tasks | Where-Object { $_.status -ne 'done' }).Count) { throw "Incomplete tasks in accepted track $($track.id)." }
}
foreach ($next in $data.next) { if (-not $ids.Contains($next.task)) { throw "Unknown next-task id: $($next.task)" } }
$testSum = 0
foreach ($suite in $data.checkpoint.suites) { $testSum += $suite[1] }
if ($testSum -ne $data.checkpoint.passed) { throw 'Test suite totals do not match the recorded pass count.' }
$links = @($data.links | ForEach-Object { $_.href }) + @($data.tracks | ForEach-Object { $_.reviews.report })
$prefix = $repo.TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
$comparison = if ([IO.Path]::DirectorySeparatorChar -eq '\') { [StringComparison]::OrdinalIgnoreCase } else { [StringComparison]::Ordinal }
foreach ($link in $links) {
    $target = [IO.Path]::GetFullPath((Join-Path (Join-Path $repo 'docs') $link.Split('#')[0]))
    if (-not $target.StartsWith($prefix, $comparison) -or -not [IO.File]::Exists($target)) { throw "Invalid progress evidence link: $link" }
}
$template = [IO.File]::ReadAllText($templatePath).Replace("`r`n", "`n")
if ([regex]::Matches($template, '__PROGRESS_DATA__').Count -ne 1) { throw 'Expected one data placeholder.' }
$embedded = $raw.Trim().Replace('<', '\u003c').Replace('&', '\u0026')
$rendered = $template.Replace('__PROGRESS_DATA__', $embedded)
if ($Check) {
    if (-not [IO.File]::Exists($outputPath) -or [IO.File]::ReadAllText($outputPath).Replace("`r`n", "`n") -cne $rendered) {
        throw 'Progress HTML is stale. Run tools/progress/Update-Progress.ps1 after updating progress-data.json.'
    }
    Write-Output "Progress snapshot current: 8 tracks, $($ids.Count) milestones, $testSum recorded passing tests."
} else {
    if ($Stamp) { [IO.File]::WriteAllText($dataPath, $raw, $utf8) }
    [IO.File]::WriteAllText($outputPath, $rendered, $utf8)
    Write-Output "Updated docs/progress.html: 8 tracks, $($ids.Count) milestones."
}
