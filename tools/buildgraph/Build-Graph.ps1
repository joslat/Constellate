<#
.SYNOPSIS
Builds demo/constellate-build.rl, a Relate store of this repository's own build, read from Git.

.DESCRIPTION
Reads the commits reachable from -Ref (all parents), the files they changed, the standing briefs
and the rules named in rules.json, the tracker's tasks and the records that cite commits. Writes
them into a scratch Relate directory store with the fixed statements in write-graph.cypher, every
value bound as a parameter. Clones the store to a single .rl file, checks its counts against the
planned counts, and only then replaces -Destination. Fails if the store would hold more than
-MaxEntries entries (nodes plus relationships). Needs Git, PowerShell 7 and the relate binary.

.EXAMPLE
pwsh -NoProfile -File tools/buildgraph/Build-Graph.ps1
pwsh -NoProfile -File tools/buildgraph/Build-Graph.ps1 -Ref <builtFrom> -Destination .relate/check.rl
#>
[CmdletBinding()]
param(
    [string]$Ref = 'HEAD',
    [string]$Destination = (Join-Path $PSScriptRoot '../../demo/constellate-build.rl'),
    [string]$Repository = (Join-Path $PSScriptRoot '../..'),
    [string]$Manifest = (Join-Path $PSScriptRoot 'rules.json'),
    [string]$WorkRoot = (Join-Path $PSScriptRoot '../../.relate/buildgraph-work'),
    [string]$Relate,
    [int]$MaxEntries = 20000,
    [int]$TimeoutSeconds = 300,
    # Optional: writes one line per resolved hex run (record, run, commit, exact or stripped), for review by hand.
    [string]$CitationLog
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 3.0
$utf8 = [Text.UTF8Encoding]::new($false)
$savedConsoleEncoding = [Console]::OutputEncoding
[Console]::OutputEncoding = $utf8
$OutputEncoding = $utf8

$Repository = [IO.Path]::GetFullPath($Repository)
$Destination = [IO.Path]::GetFullPath($Destination)
$Manifest = [IO.Path]::GetFullPath($Manifest)
$WorkRoot = [IO.Path]::GetFullPath($WorkRoot)
$writeScriptPath = Join-Path $PSScriptRoot 'write-graph.cypher'

function Invoke-Git {
    param([Parameter(Mandatory)][string[]]$Arguments, [string[]]$InputLines, [int[]]$AllowedExitCodes = @(0))
    # Fixed settings, so that a personal Git configuration cannot change the output.
    $common = @('-C', $Repository, '-c', 'core.quotepath=off', '-c', 'i18n.logOutputEncoding=UTF-8', '-c', 'color.ui=never',
        '-c', 'log.showSignature=false', '-c', 'grep.lineNumber=false', '-c', 'grep.column=false', '-c', 'diff.relative=false')
    if ($PSBoundParameters.ContainsKey('InputLines')) { $output = $InputLines | & git @common @Arguments }
    else { $output = & git @common @Arguments }
    if ($LASTEXITCODE -notin $AllowedExitCodes) { throw "git $($Arguments -join ' ') exited with $LASTEXITCODE." }
    return , @($output)
}

function Invoke-Relate {
    # Runs relate with a time limit. relate 1.0.1 on Windows can hang or crash at exit after a
    # correct result, so the caller judges the run by its output, not only by the exit code.
    param([Parameter(Mandatory)][string[]]$Arguments, [string]$InputText)
    $start = [Diagnostics.ProcessStartInfo]::new($script:RelateBinary)
    foreach ($argument in $Arguments) { $start.ArgumentList.Add($argument) }
    $start.UseShellExecute = $false
    $start.RedirectStandardInput = $true
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    $start.StandardInputEncoding = $utf8
    $start.StandardOutputEncoding = $utf8
    $start.StandardErrorEncoding = $utf8
    $start.WorkingDirectory = $WorkRoot
    $process = [Diagnostics.Process]::Start($start)
    $stdout = $process.StandardOutput.ReadToEndAsync()
    $stderr = $process.StandardError.ReadToEndAsync()
    if ($InputText) { $process.StandardInput.Write($InputText) }
    $process.StandardInput.Close()
    $exited = $process.WaitForExit($TimeoutSeconds * 1000)
    if (-not $exited) { try { $process.Kill($true) } catch { } ; $process.WaitForExit(10000) | Out-Null }
    [Threading.Tasks.Task]::WaitAll(@($stdout, $stderr), 10000) | Out-Null
    [pscustomobject]@{
        ExitCode = if ($exited) { $process.ExitCode } else { $null }
        TimedOut = -not $exited
        Stdout   = if ($stdout.IsCompleted) { $stdout.Result } else { '' }
        Stderr   = if ($stderr.IsCompleted) { $stderr.Result } else { '' }
    }
}

function Get-RelateResults {
    # Parses --json output: one JSON object per statement. Throws on any error object or when fewer
    # results than statements came back.
    param([Parameter(Mandatory)]$Run, [Parameter(Mandatory)][int]$Statements, [string]$What)
    $results = @($Run.Stdout -split "`r?`n" | Where-Object { $_.StartsWith('{', [StringComparison]::Ordinal) } | ForEach-Object { $_ | ConvertFrom-Json -Depth 20 })
    $errors = @($results | Where-Object { $_.PSObject.Properties['error'] })
    if ($errors.Count -gt 0) { throw "$What failed: $($errors[0].error | ConvertTo-Json -Compress -Depth 5)" }
    if ($results.Count -lt $Statements) {
        throw "$What returned $($results.Count) of $Statements results (exit $($Run.ExitCode), timed out $($Run.TimedOut)). $($Run.Stderr)"
    }
    if ($Run.TimedOut -or $Run.ExitCode -ne 0) {
        Write-Warning "$What printed all $Statements results but the process ended with exit $($Run.ExitCode), timed out $($Run.TimedOut). The results are used."
    }
    return , $results
}

function Get-Area([string]$Path) {
    $parts = $Path.Split('/')
    if ($parts.Count -eq 1) { return 'root' }
    if ($parts[0] -in @('src', 'tests', 'docs') -and $parts.Count -ge 3) { return "$($parts[0])/$($parts[1])" }
    return $parts[0]
}

function Test-DocsPath([string]$Path) {
    return $Path.StartsWith('docs/', [StringComparison]::Ordinal) -or ((-not $Path.Contains('/')) -and $Path.EndsWith('.md', [StringComparison]::OrdinalIgnoreCase))
}

function ConvertFrom-GitPath([string]$Path) {
    if ($Path.Length -ge 2 -and $Path.StartsWith('"', [StringComparison]::Ordinal) -and $Path.EndsWith('"', [StringComparison]::Ordinal)) {
        return [regex]::Unescape($Path.Substring(1, $Path.Length - 2))
    }
    return $Path
}

function Test-Heading([string]$Line) { return $Line -match '^#{1,6}\s' }
function Get-HeadingLevel([string]$Line) { return ([regex]::Match($Line, '^#+')).Length }

function Get-AnchoredText {
    # Returns the text an anchor locates in one version of a file, or $null when it is absent.
    # Lines inside code fences are never headings. The text is a contiguous slice of the file,
    # with line endings as LF and leading and trailing blank lines removed.
    param([string[]]$Lines, $Anchor)
    $isHeading = [bool[]]::new($Lines.Count)
    $inFence = $false
    for ($i = 0; $i -lt $Lines.Count; $i++) {
        if ($Lines[$i] -match '^\s*```') { $inFence = -not $inFence; continue }
        $isHeading[$i] = (-not $inFence) -and (Test-Heading $Lines[$i])
    }
    $from = 0; $to = $Lines.Count
    $names = @($Anchor.PSObject.Properties.Name)
    if ($names -contains 'section') {
        $at = -1
        for ($i = 0; $i -lt $Lines.Count; $i++) { if ($isHeading[$i] -and $Lines[$i].TrimEnd() -ceq $Anchor.section) { $at = $i; break } }
        if ($at -lt 0) { return $null }
        $level = Get-HeadingLevel $Lines[$at]
        $from = $at + 1
        for ($i = $from; $i -lt $Lines.Count; $i++) { if ($isHeading[$i] -and (Get-HeadingLevel $Lines[$i]) -le $level) { $to = $i; break } }
    }
    $slice = $null
    if ($names -contains 'item') {
        $pattern = '^' + [int]$Anchor.item + '\.\s'
        for ($i = $from; $i -lt $to; $i++) {
            if ($Lines[$i] -match $pattern) {
                $end = $i + 1
                while ($end -lt $to -and $Lines[$end] -match '^\s+\S' -and -not $isHeading[$end]) { $end++ }
                $slice = $Lines[$i..($end - 1)]; break
            }
        }
    }
    elseif ($names -contains 'startsWith' -or $names -contains 'contains') {
        $i = $from
        while ($i -lt $to) {
            if ($Lines[$i].Trim() -eq '' -or $isHeading[$i]) { $i++; continue }
            $end = $i
            while ($end -lt $to -and $Lines[$end].Trim() -ne '' -and -not $isHeading[$end]) { $end++ }
            $paragraph = $Lines[$i..($end - 1)]
            $hit = if ($names -contains 'startsWith') { $paragraph[0].StartsWith([string]$Anchor.startsWith, [StringComparison]::Ordinal) }
                   else { ($paragraph -join "`n").Contains([string]$Anchor.contains) }
            if ($hit) { $slice = $paragraph; break }
            $i = $end
        }
    }
    elseif ($names -contains 'headings') {
        for ($i = $from; $i -lt $to; $i++) {
            if ($isHeading[$i] -and ($Anchor.headings -ccontains $Lines[$i].TrimEnd())) {
                $end = $i + 1
                while ($end -lt $to -and -not $isHeading[$end]) { $end++ }
                $slice = $Lines[$i..($end - 1)]; break
            }
        }
    }
    elseif ($names -contains 'between') {
        $begin = -1
        for ($i = $from; $i -lt $to; $i++) {
            if ($begin -lt 0 -and $Lines[$i].Trim() -ceq $Anchor.between[0]) { $begin = $i; continue }
            if ($begin -ge 0 -and $Lines[$i].Trim() -ceq $Anchor.between[1]) {
                if ($i - $begin -gt 1) { $slice = $Lines[($begin + 1)..($i - 1)] }
                break
            }
        }
    }
    else { throw "Unknown anchor: $($Anchor | ConvertTo-Json -Compress)" }
    if ($null -eq $slice) { return $null }
    $text = (@($slice) -join "`n").Trim("`n", ' ', "`t")
    if ($text -eq '') { return $null }
    return $text
}

function Write-JsonFile([string]$Name, $Value) {
    $path = Join-Path $script:ParamDirectory "$Name.json"
    [IO.File]::WriteAllText($path, (ConvertTo-Json -InputObject $Value -Depth 6 -Compress), $utf8)
    return $path
}

try {
    $stopwatch = [Diagnostics.Stopwatch]::StartNew()
    if (-not (Test-Path -LiteralPath $Manifest)) { throw "Manifest not found: $Manifest" }
    $rules = Get-Content -LiteralPath $Manifest -Raw | ConvertFrom-Json
    $briefFiles = @($rules.briefFiles)

    # The Relate binary: the argument, the environment, or the pinned download.
    $script:RelateBinary = $Relate
    if (-not $script:RelateBinary) { $script:RelateBinary = $env:CONSTELLATE_RELATE_BINARY }
    if (-not $script:RelateBinary) {
        & (Join-Path $PSScriptRoot '../relate/Get-Relate.ps1') | Out-Null
        $script:RelateBinary = $env:CONSTELLATE_RELATE_BINARY
    }
    if (-not $script:RelateBinary -or -not (Test-Path -LiteralPath $script:RelateBinary)) { throw 'Relate binary not found. Run tools/relate/Get-Relate.ps1.' }

    # 1. The commit to build from.
    $builtFrom = (Invoke-Git @('rev-parse', '--verify', '--end-of-options', "$Ref^{commit}"))[0].Trim()
    Write-Host "Building from $builtFrom ($Ref)"

    # 2. Commits, parents and changed paths. Merges list no paths (--diff-merges=off): their
    # changes are already on the commits they merge. Renames count as a deletion and an addition.
    $log = Invoke-Git @('log', $builtFrom, '--topo-order', '--reverse', '--no-renames', '--diff-merges=off', '--no-ext-diff',
        '--format=%x1e%H%x1f%P%x1f%cI%x1f%s', '--name-status')
    $commits = [Collections.Generic.List[object]]::new()
    $byHash = @{}
    $current = $null
    foreach ($line in $log) {
        if ($line.StartsWith([char]0x1e)) {
            $fields = $line.Substring(1).Split([char]0x1f, 4)
            $date = [DateTimeOffset]::Parse($fields[2], [Globalization.CultureInfo]::InvariantCulture)
            $current = [pscustomobject]@{
                hash    = $fields[0]
                parents = @($fields[1].Split(' ', [StringSplitOptions]::RemoveEmptyEntries))
                at      = $date.UtcDateTime.ToString('yyyy-MM-ddTHH:mm:ssZ', [Globalization.CultureInfo]::InvariantCulture)
                day     = $fields[2].Substring(0, 10)
                subject = $fields[3]
                changes = [Collections.Generic.List[object]]::new()
            }
            $commits.Add($current); $byHash[$current.hash] = $current
            continue
        }
        if ($line -eq '' -or $null -eq $current) { continue }
        $parts = $line.Split("`t")
        if ($parts.Count -lt 2) { throw "Unexpected git log line: $line" }
        $current.changes.Add([pscustomobject]@{ status = $parts[0].Substring(0, 1); path = (ConvertFrom-GitPath $parts[-1]) })
    }
    if ($commits.Count -eq 0) { throw "No commits reachable from $builtFrom." }

    $commitRows = [Collections.Generic.List[object]]::new()
    $parentRows = [Collections.Generic.List[object]]::new()
    $touchedRows = [Collections.Generic.List[object]]::new()
    $fileAreas = [Collections.Specialized.OrderedDictionary]::new([StringComparer]::Ordinal)
    $lastDayByPath = [Collections.Generic.Dictionary[string, string]]::new([StringComparer]::Ordinal)
    foreach ($c in $commits) {
        $paths = @($c.changes | ForEach-Object { $_.path })
        $docsOnly = $paths.Count -gt 0 -and @($paths | Where-Object { -not (Test-DocsPath $_) }).Count -eq 0
        $commitRows.Add([ordered]@{ hash = $c.hash; short = $c.hash.Substring(0, 7); at = $c.at; day = $c.day; subject = $c.subject
                                   docsOnly = $docsOnly; fileCount = $c.changes.Count; parents = $c.parents.Count })
        for ($i = 0; $i -lt $c.parents.Count; $i++) {
            if (-not $byHash.ContainsKey($c.parents[$i])) { throw "Parent $($c.parents[$i]) of $($c.hash) is not in the history (shallow clone?)." }
            $parentRows.Add([ordered]@{ child = $c.hash; parent = $c.parents[$i]; index = $i + 1 })
        }
        foreach ($change in $c.changes) {
            if (-not $fileAreas.Contains($change.path)) { $fileAreas[$change.path] = Get-Area $change.path }
            $touchedRows.Add([ordered]@{ hash = $c.hash; path = $change.path; status = $change.status })
            $lastDayByPath[$change.path] = $c.day
        }
    }
    $inTree = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($line in (Invoke-Git @('ls-tree', '-r', '--name-only', '--full-tree', $builtFrom))) { $inTree.Add((ConvertFrom-GitPath $line)) | Out-Null }
    $fileRows = @($fileAreas.GetEnumerator() | ForEach-Object { [ordered]@{ path = $_.Key; area = $_.Value; inTree = $inTree.Contains($_.Key) } })

    # 3. Brief states: the blob of each brief file in each commit's tree, in one cat-file call.
    $queries = foreach ($c in $commits) { foreach ($f in $briefFiles) { "$($c.hash):$f" } }
    $answers = Invoke-Git -Arguments @('cat-file', '--batch-check') -InputLines @($queries)
    if ($answers.Count -ne @($queries).Count) { throw "cat-file answered $($answers.Count) of $(@($queries).Count) queries." }
    $k = 0
    $stateOf = @{}
    $blobsOf = @{}
    foreach ($c in $commits) {
        $blobs = [ordered]@{}
        foreach ($f in $briefFiles) {
            $answer = $answers[$k++]
            $blobs[$f] = if ($answer -match '^([0-9a-f]{40,64}) blob ') { $Matches[1] } else { 'missing' }
        }
        $key = (@($blobs.GetEnumerator() | ForEach-Object { "$($_.Key)@$($_.Value)" }) -join '|')
        $stateOf[$c.hash] = $key
        $blobsOf[$key] = $blobs
    }

    # 4. The anchored text of every decision in every distinct blob of its file.
    $blobLines = @{}
    $textCache = [Collections.Generic.Dictionary[string, object]]::new([StringComparer]::Ordinal)
    $decisionsByFile = @{}
    foreach ($d in $rules.decisions) {
        if ($briefFiles -notcontains $d.path) { throw "Decision $($d.key) names $($d.path), which is not a brief file." }
        if (-not $decisionsByFile.ContainsKey($d.path)) { $decisionsByFile[$d.path] = [Collections.Generic.List[object]]::new() }
        $decisionsByFile[$d.path].Add($d)
    }
    function Get-DecisionText($Decision, [string]$Blob) {
        if ($Blob -eq 'missing') { return $null }
        $cacheKey = "$($Decision.key)|$Blob"
        if ($textCache.ContainsKey($cacheKey)) { return $textCache[$cacheKey] }
        if (-not $blobLines.ContainsKey($Blob)) { $blobLines[$Blob] = [string[]](Invoke-Git @('cat-file', 'blob', $Blob)) }
        $text = Get-AnchoredText -Lines $blobLines[$Blob] -Anchor $Decision.anchor
        $textCache[$cacheKey] = $text
        return $text
    }

    # 5. Briefs and revisions, walking commits parents-first.
    $briefIds = [ordered]@{}
    $briefRows = [Collections.Generic.List[object]]::new()
    $revisionsByDecision = [ordered]@{}
    foreach ($d in $rules.decisions) { $revisionsByDecision[$d.key] = [Collections.Generic.List[object]]::new() }
    $revisionByText = [Collections.Generic.Dictionary[string, object]]::new([StringComparer]::Ordinal)
    foreach ($c in $commits) {
        $key = $stateOf[$c.hash]
        if (-not $briefIds.Contains($key)) {
            $id = 'brief-{0:D3}' -f ($briefIds.Count + 1)
            $briefIds[$key] = $id
            $briefRows.Add([ordered]@{ id = $id; at = $c.at; firstSeenIn = $c.hash
                                      blobs = @($blobsOf[$key].GetEnumerator() | ForEach-Object { "$($_.Key)@$($_.Value)" }) })
            foreach ($d in $rules.decisions) {
                $text = Get-DecisionText $d $blobsOf[$key][$d.path]
                if ($null -eq $text) { continue }
                $textKey = "$($d.key)`n$text"
                if ($revisionByText.ContainsKey($textKey)) { continue }
                $list = $revisionsByDecision[$d.key]
                $revision = [ordered]@{ id = '{0}#{1}' -f $d.key, ($list.Count + 1); decision = $d.key; seq = $list.Count + 1
                                        text = $text; at = $c.at; introducedBy = $c.hash }
                $list.Add($revision)
                $revisionByText[$textKey] = $revision
            }
        }
    }
    $madeUnderRows = @($commits | Where-Object { $_.parents.Count -gt 0 } | ForEach-Object {
        [ordered]@{ hash = $_.hash; brief = $briefIds[$stateOf[$_.parents[0]]] } })
    $includeRows = [Collections.Generic.List[object]]::new()
    foreach ($entry in $briefIds.GetEnumerator()) {
        foreach ($d in $rules.decisions) {
            $text = Get-DecisionText $d $blobsOf[$entry.Key][$d.path]
            if ($null -ne $text) { $includeRows.Add([ordered]@{ brief = $entry.Value; revision = $revisionByText["$($d.key)`n$text"].id }) }
        }
    }
    $decisionRows = [Collections.Generic.List[object]]::new()
    $revisionRows = [Collections.Generic.List[object]]::new()
    $supersedeRows = [Collections.Generic.List[object]]::new()
    $headRows = [Collections.Generic.List[object]]::new()
    $refState = $stateOf[$builtFrom]
    foreach ($d in $rules.decisions) {
        $list = $revisionsByDecision[$d.key]
        if ($list.Count -eq 0) { Write-Warning "Decision $($d.key): its anchor matched no text up to $builtFrom. Not written."; continue }
        $decisionRows.Add([ordered]@{ key = $d.key; title = $d.title; path = $d.path })
        foreach ($r in $list) { $revisionRows.Add($r) }
        for ($i = 1; $i -lt $list.Count; $i++) { $supersedeRows.Add([ordered]@{ newer = $list[$i].id; older = $list[$i - 1].id }) }
        $atRef = Get-DecisionText $d $blobsOf[$refState][$d.path]
        if ($null -eq $atRef) {
            Write-Warning "Decision $($d.key) has no text at $builtFrom; HEAD points to its latest revision."
            $head = $list[$list.Count - 1]
        }
        else {
            $head = $revisionByText["$($d.key)`n$atRef"]
            if ($head.seq -ne $list.Count) { Write-Warning "Decision $($d.key): the text at $builtFrom is revision $($head.seq) of $($list.Count)." }
        }
        $headRows.Add([ordered]@{ decision = $d.key; revision = $head.id })
    }

    # 6. Tasks and tracks, from the tracker as it is at the commit.
    $trackRows = [Collections.Generic.List[object]]::new()
    $taskRows = [Collections.Generic.List[object]]::new()
    $dependsRows = [Collections.Generic.List[object]]::new()
    $taskEvidence = @{}
    $trackerJson = Invoke-Git -Arguments @('cat-file', '-p', "${builtFrom}:$($rules.tracker)") -AllowedExitCodes @(0, 128)
    if ($LASTEXITCODE -eq 0) {
        $tracker = ($trackerJson -join "`n") | ConvertFrom-Json -Depth 50
        $taskIds = @{}
        foreach ($track in @($tracker.tracks)) {
            $trackRows.Add([ordered]@{ id = [string]$track.id; name = [string]$track.name })
            foreach ($task in @($track.tasks)) {
                $phase = if ($task.PSObject.Properties['phase']) { [string]$task.phase } else { $null }
                $taskRows.Add([ordered]@{ id = [string]$task.id; title = [string]$task.title; status = [string]$task.status; phase = $phase; track = [string]$track.id })
                $taskIds[[string]$task.id] = $task
            }
        }
        foreach ($task in $taskIds.Values) {
            $deps = if ($task.PSObject.Properties['dependsOn']) { @(([string]$task.dependsOn) -split '[\s,]+' | Where-Object { $_ }) } else { @() }
            foreach ($dep in ($deps | Sort-Object -Unique)) {
                if ($taskIds.ContainsKey($dep)) { $dependsRows.Add([ordered]@{ task = [string]$task.id; dependsOn = $dep }) }
                else { Write-Warning "Task $($task.id) depends on $dep, which the tracker does not list." }
            }
            $evidence = if ($task.PSObject.Properties['evidence']) { @(([string]$task.evidence) -split '\s+' | Where-Object { $_ }) } else { @() }
            $taskEvidence[[string]$task.id] = $evidence
        }
        $dependsRows = [Collections.Generic.List[object]]@($dependsRows | Sort-Object { $_.task }, { $_.dependsOn })
    }
    else { Write-Warning "No tracker at $($rules.tracker) in $builtFrom; no tasks are written." }

    # 7. Records that cite commits: every maximal run of 7 to 40 lowercase hex characters in the
    # tracked Markdown files of the record folders, kept when it resolves to exactly one commit.
    # A run that does not resolve may start with a word's last letters a-f glued to a hash
    # ("merged4835036"): then 1 to 3 leading letters a-f are removed, and the rest is kept when it
    # has at least 7 characters and all the candidates resolve to one and the same commit.
    $prefixes = @{}
    foreach ($c in $commits) {
        for ($length = 7; $length -le $c.hash.Length; $length++) {
            $prefix = $c.hash.Substring(0, $length)
            if ($prefixes.ContainsKey($prefix) -and $prefixes[$prefix] -ne $c.hash) { $prefixes[$prefix] = '' } else { $prefixes[$prefix] = $c.hash }
        }
    }
    $grep = Invoke-Git -Arguments (@('grep', '-I', '-o', '-E', '[0-9a-f]{7,}', $builtFrom, '--') + @($rules.recordFolders)) -AllowedExitCodes @(0, 1)
    $citations = [Collections.Specialized.OrderedDictionary]::new([StringComparer]::Ordinal)
    $unresolved = 0
    $resolvedByStripping = 0
    $citationLines = [Collections.Generic.List[string]]::new()
    foreach ($line in $grep) {
        if (-not $line.StartsWith("${builtFrom}:", [StringComparison]::Ordinal)) { continue }
        $rest = $line.Substring($builtFrom.Length + 1)
        $cut = $rest.LastIndexOf(':')
        $path = $rest.Substring(0, $cut); $token = $rest.Substring($cut + 1)
        if (-not $path.EndsWith('.md', [StringComparison]::OrdinalIgnoreCase) -or $token.Length -gt 43) { continue }
        $hash = if ($token.Length -le 40) { $prefixes[$token] } else { $null }
        $how = 'exact'
        if (-not $hash) {
            $found = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
            for ($strip = 1; $strip -le 3; $strip++) {
                if ($token[$strip - 1] -notmatch '[a-f]') { break }
                $remainder = $token.Substring($strip)
                if ($remainder.Length -lt 7 -or $remainder.Length -gt 40) { continue }
                $candidate = $prefixes[$remainder]
                if ($candidate) { $found.Add($candidate) | Out-Null }
            }
            if ($found.Count -eq 1) { $hash = @($found)[0]; $how = 'stripped'; $resolvedByStripping++ }
        }
        if (-not $hash) { $unresolved++; continue }
        $citationLines.Add("$path`t$token`t$hash`t$how")
        if (-not $citations.Contains($path)) { $citations[$path] = [Collections.Generic.SortedSet[string]]::new([StringComparer]::Ordinal) }
        $citations[$path].Add($hash) | Out-Null
    }
    if ($CitationLog) { [IO.File]::WriteAllLines([IO.Path]::GetFullPath($CitationLog), [string[]]$citationLines, $utf8) }
    $recordRows = [Collections.Generic.List[object]]::new()
    $citeRows = [Collections.Generic.List[object]]::new()
    foreach ($entry in $citations.GetEnumerator()) {
        $path = $entry.Key
        $kind = switch -Regex ($path) { '^docs/reviews/' { 'review' } '^docs/tracks/' { 'track' } '^docs/acceptance/' { 'acceptance' } default { 'record' } }
        $leaf = $path.Split('/')[-1]
        $date = if ($leaf -match '^(\d{4}-\d{2}-\d{2})') { $Matches[1] } elseif ($lastDayByPath.ContainsKey($path)) { $lastDayByPath[$path] } else { $null }
        $recordRows.Add([ordered]@{ path = $path; kind = $kind; date = $date })
        foreach ($hash in $entry.Value) { $citeRows.Add([ordered]@{ record = $path; hash = $hash }) }
    }
    $evidenceRows = [Collections.Generic.List[object]]::new()
    $evidenceMissed = 0
    foreach ($task in $taskRows) {
        $linked = [Collections.Generic.HashSet[string]]::new()
        foreach ($item in $taskEvidence[$task.id]) {
            $target = $item.Split('#')[0].TrimStart('.', '/')
            if (-not $target.StartsWith('docs/', [StringComparison]::Ordinal)) { $target = "docs/$target" }
            if ($citations.Contains($target)) { if ($linked.Add($target)) { $evidenceRows.Add([ordered]@{ task = $task.id; record = $target }) } }
            else { $evidenceMissed++ }
        }
    }

    # 8. Plan the size and stop above the limit, before anything is written.
    $planned = [ordered]@{
        nodes = [ordered]@{ BuildGraph = 1; Commit = $commitRows.Count; File = $fileRows.Count; Brief = $briefRows.Count; Decision = $decisionRows.Count
                            Revision = $revisionRows.Count; Track = $trackRows.Count; Task = $taskRows.Count; Record = $recordRows.Count }
        relationships = [ordered]@{ PARENT = $parentRows.Count; TOUCHED = $touchedRows.Count; FIRST_SEEN_IN = $briefRows.Count; MADE_UNDER = $madeUnderRows.Count
                                    INTRODUCED_BY = $revisionRows.Count; SUPERSEDES = $supersedeRows.Count; HEAD = $headRows.Count; INCLUDES = $includeRows.Count
                                    IN_TRACK = $taskRows.Count; DEPENDS_ON = $dependsRows.Count; CITES = $citeRows.Count; EVIDENCED_BY = $evidenceRows.Count }
    }
    $plannedNodes = ($planned.nodes.Values | Measure-Object -Sum).Sum
    $plannedRels = ($planned.relationships.Values | Measure-Object -Sum).Sum
    if ($plannedNodes + $plannedRels -gt $MaxEntries) {
        throw "The store would hold $($plannedNodes + $plannedRels) entries ($plannedNodes nodes, $plannedRels relationships), above the limit of $MaxEntries."
    }

    # 9. Write into a scratch directory store, one relate run, every value a parameter.
    if (Test-Path -LiteralPath $WorkRoot) { Remove-Item -LiteralPath $WorkRoot -Recurse -Force }
    New-Item -ItemType Directory -Path $WorkRoot | Out-Null
    $script:ParamDirectory = Join-Path $WorkRoot 'params'
    New-Item -ItemType Directory -Path $script:ParamDirectory | Out-Null
    $parameters = [ordered]@{
        meta = [ordered]@{ schema = 1; builtFrom = $builtFrom }
        commits = $commitRows; parents = $parentRows; files = $fileRows; touched = $touchedRows; briefs = $briefRows; madeUnder = $madeUnderRows
        decisions = $decisionRows; revisions = $revisionRows; supersedes = $supersedeRows; heads = $headRows; includes = $includeRows
        tracks = $trackRows; tasks = $taskRows; dependsOn = $dependsRows; records = $recordRows; cites = $citeRows; evidencedBy = $evidenceRows
    }
    $arguments = [Collections.Generic.List[string]]::new()
    $arguments.AddRange([string[]]@('query', '-d', (Join-Path $WorkRoot 'store'), '--json'))
    foreach ($p in $parameters.GetEnumerator()) {
        $value = if ($p.Key -eq 'meta') { $p.Value } else { @($p.Value) }
        $arguments.Add('--fetch-params'); $arguments.Add("$($p.Key)=$(Write-JsonFile $p.Key $value)")
    }
    $writeScript = [IO.File]::ReadAllText($writeScriptPath, $utf8)
    $statementCount = @($writeScript -split "`r?`n" | Where-Object { $_ -notmatch '^\s*//' -and $_ -match ';\s*$' }).Count
    $run = Invoke-Relate -Arguments $arguments -InputText $writeScript
    $null = Get-RelateResults -Run $run -Statements $statementCount -What 'Writing the store'

    # 10. Clone to one .rl file and check its counts against the plan.
    $bundle = Join-Path $WorkRoot 'constellate-build.rl'
    $clone = Invoke-Relate -Arguments @('clone', (Join-Path $WorkRoot 'store'), $bundle)
    if (-not (Test-Path -LiteralPath $bundle)) { throw "relate clone produced no file (exit $($clone.ExitCode)). $($clone.Stderr)" }
    if ($clone.TimedOut -or $clone.ExitCode -ne 0) { Write-Warning "relate clone ended with exit $($clone.ExitCode), timed out $($clone.TimedOut); the counts decide." }
    $countScript = "MATCH (n) RETURN labels(n)[0] AS label, count(*) AS count ORDER BY label;`nMATCH ()-[r]->() RETURN type(r) AS type, count(*) AS count ORDER BY type;`n"
    $counted = Get-RelateResults -Run (Invoke-Relate -Arguments @('query', '-d', $bundle, '--read-only', '--json') -InputText $countScript) -Statements 2 -What 'Counting the store'
    $actualNodes = [ordered]@{}; foreach ($row in @($counted[0].data)) { $actualNodes[$row.label] = [int]$row.count }
    $actualRels = [ordered]@{}; foreach ($row in @($counted[1].data)) { $actualRels[$row.type] = [int]$row.count }
    $mismatch = [Collections.Generic.List[string]]::new()
    foreach ($e in $planned.nodes.GetEnumerator()) { $got = if ($actualNodes.Contains($e.Key)) { $actualNodes[$e.Key] } else { 0 }; if ($got -ne $e.Value) { $mismatch.Add("$($e.Key) $got of $($e.Value)") } }
    foreach ($e in $planned.relationships.GetEnumerator()) { $got = if ($actualRels.Contains($e.Key)) { $actualRels[$e.Key] } else { 0 }; if ($got -ne $e.Value) { $mismatch.Add("$($e.Key) $got of $($e.Value)") } }
    foreach ($name in $actualNodes.Keys) { if (-not $planned.nodes.Contains($name)) { $mismatch.Add("unexpected label $name") } }
    foreach ($name in $actualRels.Keys) { if (-not $planned.relationships.Contains($name)) { $mismatch.Add("unexpected type $name") } }
    if ($mismatch.Count -gt 0) { throw "The store does not hold what was planned: $($mismatch -join '; '). Scratch kept in $WorkRoot." }
    $nodes = ($actualNodes.Values | Measure-Object -Sum).Sum
    $relationships = ($actualRels.Values | Measure-Object -Sum).Sum
    $total = $nodes + $relationships
    if ($total -gt $MaxEntries) { throw "The store holds $total entries, above the limit of $MaxEntries." }

    # 11. Replace the destination and report.
    $destinationDirectory = Split-Path -Parent $Destination
    if (-not (Test-Path -LiteralPath $destinationDirectory)) { New-Item -ItemType Directory -Path $destinationDirectory | Out-Null }
    Move-Item -LiteralPath $bundle -Destination $Destination -Force
    Remove-Item -LiteralPath $WorkRoot -Recurse -Force

    Write-Host "Wrote $Destination ($((Get-Item -LiteralPath $Destination).Length) bytes) from $builtFrom in $([int]$stopwatch.Elapsed.TotalSeconds) s"
    Write-Host 'Nodes by label:'
    foreach ($e in $actualNodes.GetEnumerator()) { Write-Host ('  {0,-14} {1,6}' -f $e.Key, $e.Value) }
    Write-Host 'Relationships by type:'
    foreach ($e in $actualRels.GetEnumerator()) { Write-Host ('  {0,-14} {1,6}' -f $e.Key, $e.Value) }
    Write-Host "Entries: $nodes nodes + $relationships relationships = $total, under the limit of $MaxEntries."
    $multi = @($revisionsByDecision.GetEnumerator() | Where-Object { $_.Value.Count -gt 1 } | ForEach-Object { "$($_.Key) ($($_.Value.Count))" })
    Write-Host "Decisions with more than one revision: $($multi.Count) of $($decisionRows.Count): $($multi -join ', ')"
    Write-Host "Hex words that resolved only after removing 1 to 3 leading letters a-f: $resolvedByStripping."
    Write-Host "Hex words that resolved to no single commit: $unresolved. Tracker evidence items that are not a citing record: $evidenceMissed."
}
finally {
    [Console]::OutputEncoding = $savedConsoleEncoding
}
