<#
.SYNOPSIS
Builds a Relate store of an outside Git repository's agent-instruction files and the work made under them.

.DESCRIPTION
Reads a local clone (bare is fine) with Git plumbing only: git log, git ls-tree and git cat-file. Nothing in
the repository is checked out, built or run, and no text in it is treated as an instruction.

The instruction files are AGENTS.md, CLAUDE.md, GEMINI.md, .cursorrules and .github/copilot-instructions.md,
at those exact paths. Rules are found mechanically: every heading of an instruction file is one rule (a
Decision) whose text is the heading and its own body up to the next heading of any level; the text before the
first heading, or the whole of a file with no heading, is one more rule. Each distinct text of a rule is a
Revision, with SUPERSEDES between consecutive ones, as in the build graph of this repository
(Build-Graph.ps1). A Brief is one state of the instruction files together; a commit is MADE_UNDER the Brief in
its first parent's tree.

To stay under the 20,000-entry limit an outside store holds no TOUCHED relationships: one File per path in the
tree of -Ref and one LAST_CHANGED_BY to the latest commit that changed it. -Since limits which commits are held.
The importer refuses, before it writes anything, a store above -MaxEntries entries (nodes plus relationships).

Paths the words name. For every revision the importer finds the repository paths its text names (see
Get-NamedPathTokens for the rule) and keeps those that Git knows as a file: (:Revision)-[:NAMES {written}]->
(:NamedPath {path, inTree}), with (:NamedPath)-[:IS_FILE]->(:File) when the path is in the tree of -Ref and
(:NamedPath)-[:LEFT_IN]->(:Commit) when it is not: the commit on the first-parent line of -Ref that took it out of
the tree. A token that is no file in the tree and in no commit in scope on that line is not stored.

Every value reaches the store as a parameter of the fixed statements in write-outside-graph.cypher. No author
or committer name, e-mail or login is read: the log format asks for hash, parents, committer date and subject
only, and a subject is kept only as its conventional-commit prefix and pull-request number, because free words can
name a person (see ConvertTo-PersonFreeSubject).

.EXAMPLE
pwsh -NoProfile -File tools/buildgraph/Build-OutsideGraph.ps1 -Repository D:/Constellate-scratch/outside/relate `
  -Name relate -Url https://github.com/relatedb/relate -Licence Apache-2.0 -Ref <builtFrom> -Destination demo/outside/relate.rl
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Repository,
    [Parameter(Mandatory)][ValidatePattern('^[a-z0-9][a-z0-9.-]*$')][string]$Name,
    [Parameter(Mandatory)][string]$Url,
    [Parameter(Mandatory)][string]$Licence,
    [Parameter(Mandatory)][string]$Destination,
    [string]$Ref = 'HEAD',
    # Optional scope: hold only commits made (committer date, UTC) on or after this day, yyyy-MM-dd, plus the
    # earlier commits the graph needs (see the scope text the BuildGraph node records).
    [string]$Since,
    [int]$MaxEntries = 20000,
    [string]$WorkRoot,
    [string]$Relate,
    [int]$TimeoutSeconds = 600
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 3.0
$utf8 = [Text.UTF8Encoding]::new($false)
$savedConsoleEncoding = [Console]::OutputEncoding
[Console]::OutputEncoding = $utf8
$OutputEncoding = $utf8

$InstructionFiles = @('AGENTS.md', 'CLAUDE.md', 'GEMINI.md', '.cursorrules', '.github/copilot-instructions.md')
$Repository = [IO.Path]::GetFullPath($Repository)
$Destination = [IO.Path]::GetFullPath($Destination)
if (-not $WorkRoot) { $WorkRoot = Join-Path $PSScriptRoot "../../.relate/outside-work-$Name" }
$WorkRoot = [IO.Path]::GetFullPath($WorkRoot)
$writeScriptPath = Join-Path $PSScriptRoot 'write-outside-graph.cypher'
$sinceUtc = $null
if ($Since) {
    $sinceUtc = [DateTime]::ParseExact($Since, 'yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture)
    $sinceKey = $sinceUtc.ToString('yyyy-MM-ddT00:00:00Z', [Globalization.CultureInfo]::InvariantCulture)
}

# Invoke-Git, Invoke-Relate and Get-RelateResults follow Build-Graph.ps1; hooks are switched off as well.
function Invoke-Git {
    param([Parameter(Mandatory)][string[]]$Arguments, [string[]]$InputLines, [int[]]$AllowedExitCodes = @(0))
    $common = @('-C', $Repository, '-c', 'core.quotepath=off', '-c', 'i18n.logOutputEncoding=UTF-8', '-c', 'color.ui=never',
        '-c', 'log.showSignature=false', '-c', 'diff.relative=false', '-c', 'core.hooksPath=NUL', '-c', 'log.showRoot=true')
    if ($PSBoundParameters.ContainsKey('InputLines')) { $output = $InputLines | & git @common @Arguments }
    else { $output = & git @common @Arguments }
    if ($LASTEXITCODE -notin $AllowedExitCodes) { throw "git $($Arguments -join ' ') exited with $LASTEXITCODE." }
    return , @($output)
}

function Invoke-Relate {
    param([Parameter(Mandatory)][string[]]$Arguments, [string]$InputText)
    $start = [Diagnostics.ProcessStartInfo]::new($script:RelateBinary)
    foreach ($argument in $Arguments) { $start.ArgumentList.Add($argument) }
    $start.UseShellExecute = $false
    $start.RedirectStandardInput = $true; $start.RedirectStandardOutput = $true; $start.RedirectStandardError = $true
    $start.StandardInputEncoding = $utf8; $start.StandardOutputEncoding = $utf8; $start.StandardErrorEncoding = $utf8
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

function Get-OutsideArea([string]$Path) {
    # The same rule for every repository: 'root' for a file at the root, the folder for a file one folder deep,
    # and the first two folders for a file deeper than that (relate/relate-core, docs/adr).
    $parts = $Path.Split('/')
    if ($parts.Count -eq 1) { return 'root' }
    if ($parts.Count -ge 3) { return "$($parts[0])/$($parts[1])" }
    return $parts[0]
}

function Test-DocsPath([string]$Path) {
    # As in Build-Graph.ps1: under docs/, or a *.md file at the root.
    return $Path.StartsWith('docs/', [StringComparison]::Ordinal) -or ((-not $Path.Contains('/')) -and $Path.EndsWith('.md', [StringComparison]::OrdinalIgnoreCase))
}

function ConvertFrom-GitPath([string]$Path) {
    if ($Path.Length -ge 2 -and $Path.StartsWith('"', [StringComparison]::Ordinal) -and $Path.EndsWith('"', [StringComparison]::Ordinal)) {
        return [regex]::Unescape($Path.Substring(1, $Path.Length - 2))
    }
    return $Path
}

function ConvertTo-PersonFreeSubject([string]$Subject) {
    # A subject can name a person in plain words, as a login or as an e-mail address, so only parts that are not
    # free words are kept: 'Merge pull request #N' for a merge of a pull request, 'Merge branch' for a merge of a
    # branch, 'Revert' for a revert, else a lower-case conventional-commit prefix (type, optional scope, optional !,
    # the colon), then the pull-request number '(#N)' that ends the subject. Every other word is dropped, so a
    # subject may be empty.
    $s = $Subject.Trim()
    if ($s -match '^(Merge pull request #\d+)\b') { return $Matches[1] }
    if ($s -match '^Merge (remote-tracking )?branch\b') { return 'Merge branch' }
    $parts = [Collections.Generic.List[string]]::new()
    if ($s -cmatch '^Revert\b') { $parts.Add('Revert') }
    elseif ($s -cmatch '^([a-z][a-z0-9]*(\([a-z0-9._/,*-]+\))?!?):\s') { $parts.Add("$($Matches[1]):") }
    if ($s -match '\(#(\d+)\)$') { $parts.Add("(#$($Matches[1]))") }
    return ($parts -join ' ')
}

function ConvertTo-PersonFreePath([string]$Path) {
    # A file in a folder named authors is usually named after a person (a blog's author pictures). Its folder and
    # extension are kept and its name is replaced by the first 12 hex digits of the SHA-256 of the whole path.
    if ($Path -notmatch '(^|/)authors/([^/]+)$') { return $Path }
    $name = $Matches[2]
    $dot = $name.LastIndexOf('.')
    $extension = if ($dot -gt 0) { $name.Substring($dot) } else { '' }
    $hash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($Path))).Substring(0, 12).ToLowerInvariant()
    return $Path.Substring(0, $Path.Length - $name.Length) + "name-withheld-$hash$extension"
}

function Format-Count([int]$Count, [string]$One, [string]$Many) { return "$Count $(if ($Count -eq 1) { $One } else { $Many })" }

function Get-InstructionRules {
    # The rules of one version of one instruction file, in file order: the text before the first heading (or a
    # file with no heading), then one rule per heading, its text the heading and its body up to the next heading
    # of any level. Lines inside code fences are never headings. Text is verbatim, lines joined with LF, blank
    # lines at both ends removed. A heading line that repeats in the same file gets ' (2)', ' (3)' on its key.
    param([string[]]$Lines, [string]$Path)
    # A fence opens with three or more backticks or tildes and closes only with a line of the same character, at
    # least as long, and nothing after it (CommonMark); a fence left open runs to the end of the file.
    $isHeading = [bool[]]::new($Lines.Count)
    $fence = $null
    for ($i = 0; $i -lt $Lines.Count; $i++) {
        if ($null -eq $fence) {
            if ($Lines[$i] -match '^\s*(`{3,}|~{3,})') { $fence = $Matches[1]; continue }
            $isHeading[$i] = $Lines[$i] -match '^#{1,6}\s+\S'
        }
        elseif ($Lines[$i] -match '^\s*(`{3,}|~{3,})\s*$' -and $Matches[1][0] -eq $fence[0] -and $Matches[1].Length -ge $fence.Length) { $fence = $null }
    }
    $rules = [Collections.Generic.List[object]]::new()
    $seen = [Collections.Generic.Dictionary[string, int]]::new([StringComparer]::Ordinal)
    $start = 0
    while ($start -le $Lines.Count) {
        $end = $start + 1
        if ($start -eq 0 -and ($Lines.Count -eq 0 -or -not $isHeading[0])) { $end = 0 }
        while ($end -lt $Lines.Count -and -not $isHeading[$end]) { $end++ }
        if ($end -gt $start) {
            $text = (@($Lines[$start..($end - 1)]) -join "`n").Trim("`n", ' ', "`t", "`r")
            if ($isHeading[$start]) {
                $heading = $Lines[$start].TrimEnd()
                $seen[$heading] = 1 + $(if ($seen.ContainsKey($heading)) { $seen[$heading] } else { 0 })
                $key = "$Path|$heading" + $(if ($seen[$heading] -gt 1) { " ($($seen[$heading]))" } else { '' })
                $title = ($heading -replace '^#+\s+', '' -replace '\s+#+\s*$', '').Trim()
                $rules.Add([pscustomobject]@{ key = $key; title = $title; text = $text })
            }
            elseif ($text -ne '') {
                $rules.Add([pscustomobject]@{ key = "$Path|(before the first heading)"; title = '(before the first heading)'; text = $text })
            }
        }
        if ($end -ge $Lines.Count) { break }
        $start = $end
    }
    return , $rules
}

$script:PathRun = [regex]::new('[A-Za-z0-9_.\-/~@+]+', [Text.RegularExpressions.RegexOptions]::CultureInvariant)
function Get-NamedPathTokens([string]$Text) {
    # What a rule's text may be naming as a repository path, as written, in order of first appearance. The rule
    # prefers missing a path to inventing one:
    # 1. A candidate is a longest run of the characters A-Z a-z 0-9 _ . - / ~ @ + (so a space, a backtick, a quote, a
    #    bracket, a comma and a colon end it, and a ":line" after a path is cut off).
    # 2. It is dropped when it holds no "/"; when the character just before or just after it is one of * { } < > $ %
    #    or a backslash (a glob, a placeholder, a variable, a Windows path); when the character before it is ":" or
    #    it starts with "//" (a URL: what follows "https:").
    # 3. Full stops at its end (the end of a sentence) and "./" at its start are removed. It is then dropped when it
    #    starts with "/" or "~" (not relative to the repository), ends with "/" (a folder), or has an empty, "." or
    #    ".." part.
    # Whether a candidate is a path at all is decided afterwards, by Git: see step 6b.
    $tokens = [Collections.Generic.List[string]]::new()
    $seen = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $not = '*{}<>$%\'
    foreach ($m in $script:PathRun.Matches($Text)) {
        $t = $m.Value
        if (-not $t.Contains('/')) { continue }
        $before = if ($m.Index -gt 0) { $Text[$m.Index - 1] } else { ' ' }
        $end = $m.Index + $m.Length
        $after = if ($end -lt $Text.Length) { $Text[$end] } else { ' ' }
        if ($not.Contains($before) -or $not.Contains($after) -or $before -eq ':' -or $t.StartsWith('//', [StringComparison]::Ordinal)) { continue }
        $t = $t.TrimEnd('.')
        while ($t.StartsWith('./', [StringComparison]::Ordinal)) { $t = $t.Substring(2) }
        if ($t -eq '' -or $t[0] -eq '/' -or $t[0] -eq '~' -or $t.EndsWith('/', [StringComparison]::Ordinal) -or -not $t.Contains('/')) { continue }
        if (@($t.Split('/') | Where-Object { $_ -eq '' -or $_ -eq '.' -or $_ -eq '..' }).Count -gt 0) { continue }
        if ($seen.Add($t)) { $tokens.Add($t) }
    }
    return , $tokens
}

function Write-JsonFile([string]$FileName, $Value) {
    $path = Join-Path $script:ParamDirectory "$FileName.json"
    [IO.File]::WriteAllText($path, (ConvertTo-Json -InputObject $Value -Depth 6 -Compress), $utf8)
    return $path
}

try {
    $stopwatch = [Diagnostics.Stopwatch]::StartNew()
    $script:RelateBinary = $Relate
    if (-not $script:RelateBinary) { $script:RelateBinary = $env:CONSTELLATE_RELATE_BINARY }
    if (-not $script:RelateBinary) {
        & (Join-Path $PSScriptRoot '../relate/Get-Relate.ps1') | Out-Null
        $script:RelateBinary = $env:CONSTELLATE_RELATE_BINARY
    }
    if (-not $script:RelateBinary -or -not (Test-Path -LiteralPath $script:RelateBinary)) { throw 'Relate binary not found. Run tools/relate/Get-Relate.ps1.' }

    # 1. The commit to build from.
    $builtFrom = (Invoke-Git @('rev-parse', '--verify', '--end-of-options', "$Ref^{commit}"))[0].Trim()
    Write-Host "Building $Name from $builtFrom ($Ref)$(if ($Since) { ", commits since $Since" })"

    # 2. Every commit reachable from -Ref, parents before children. Only hash, parents, committer date and subject.
    $log = Invoke-Git @('log', $builtFrom, '--topo-order', '--reverse', '--no-renames', '--diff-merges=off', '--no-ext-diff',
        '--format=%x1e%H%x1f%P%x1f%cI%x1f%s', '--name-only')
    $commits = [Collections.Generic.List[object]]::new()
    $byHash = @{}
    $current = $null
    foreach ($line in $log) {
        if ($line.StartsWith([char]0x1e)) {
            $fields = $line.Substring(1).Split([char]0x1f, 4)
            $date = [DateTimeOffset]::Parse($fields[2], [Globalization.CultureInfo]::InvariantCulture)
            $current = [pscustomobject]@{
                hash = $fields[0]; parents = @($fields[1].Split(' ', [StringSplitOptions]::RemoveEmptyEntries))
                at = $date.UtcDateTime.ToString('yyyy-MM-ddTHH:mm:ssZ', [Globalization.CultureInfo]::InvariantCulture)
                day = $fields[2].Substring(0, 10); subject = (ConvertTo-PersonFreeSubject $fields[3])
                paths = [Collections.Generic.List[string]]::new(); order = $commits.Count
            }
            $commits.Add($current); $byHash[$current.hash] = $current
            continue
        }
        if ($line -eq '' -or $null -eq $current) { continue }
        $current.paths.Add((ConvertFrom-GitPath $line))
    }
    if ($commits.Count -eq 0) { throw "No commits reachable from $builtFrom." }
    foreach ($c in $commits) { foreach ($p in $c.parents) { if (-not $byHash.ContainsKey($p)) { throw "Parent $p of $($c.hash) is not in the history (shallow clone?)." } } }

    # 3. The tree of -Ref, and the latest commit that changed each of its paths (latest committer date; on a tie,
    # the later commit in topological order).
    $inTree = [Collections.Generic.List[string]]::new()
    foreach ($line in (Invoke-Git @('ls-tree', '-r', '--name-only', '--full-tree', $builtFrom))) { $inTree.Add((ConvertFrom-GitPath $line)) }
    $treeSet = [Collections.Generic.HashSet[string]]::new([string[]]$inTree, [StringComparer]::Ordinal)
    $lastChange = [Collections.Generic.Dictionary[string, object]]::new([StringComparer]::Ordinal)
    foreach ($c in $commits) {
        foreach ($p in $c.paths) {
            if (-not $treeSet.Contains($p)) { continue }
            if (-not $lastChange.ContainsKey($p) -or [string]::CompareOrdinal($c.at, $lastChange[$p].at) -ge 0) { $lastChange[$p] = $c }
        }
    }

    # 4. Instruction-file states: blob and mode of each file in each commit's tree, in one cat-file call.
    $queries = foreach ($c in $commits) { foreach ($f in $InstructionFiles) { "$($c.hash):$f" } }
    $answers = Invoke-Git -Arguments @('cat-file', '--batch-check=%(objectname) %(objecttype) %(objectmode)') -InputLines @($queries)
    if ($answers.Count -ne @($queries).Count) { throw "cat-file answered $($answers.Count) of $(@($queries).Count) queries." }
    $k = 0
    $stateOf = @{}
    $partsOf = @{}
    foreach ($c in $commits) {
        $parts = [ordered]@{}
        $any = $false
        foreach ($f in $InstructionFiles) {
            $answer = $answers[$k++]
            if ($answer -match '^([0-9a-f]{40,64}) blob (\d+)$') {
                $any = $true
                $parts[$f] = if ($Matches[2] -eq '120000') { "link:$($Matches[1])" } else { $Matches[1] }
            }
            else { $parts[$f] = 'missing' }
        }
        if (-not $any) { $stateOf[$c.hash] = $null; continue }
        $key = (@($parts.GetEnumerator() | ForEach-Object { "$($_.Key)@$($_.Value)" }) -join '|')
        $stateOf[$c.hash] = $key
        $partsOf[$key] = $parts
    }

    # 5. Rules of each distinct blob, and briefs and revisions, walking commits parents-first.
    $rulesOfBlob = [Collections.Generic.Dictionary[string, object]]::new([StringComparer]::Ordinal)
    function Get-StateRules([string]$StateKey) {
        $all = [Collections.Generic.List[object]]::new()
        foreach ($entry in $partsOf[$StateKey].GetEnumerator()) {
            $blob = [string]$entry.Value
            if ($blob -eq 'missing' -or $blob.StartsWith('link:', [StringComparison]::Ordinal)) { continue }
            $cacheKey = "$($entry.Key)|$blob"
            if (-not $rulesOfBlob.ContainsKey($cacheKey)) {
                $lines = [string[]](Invoke-Git @('cat-file', 'blob', $blob))
                $rulesOfBlob[$cacheKey] = Get-InstructionRules -Lines $lines -Path $entry.Key
            }
            foreach ($r in $rulesOfBlob[$cacheKey]) { $all.Add([pscustomobject]@{ key = $r.key; title = $r.title; text = $r.text; path = $entry.Key }) }
        }
        return , $all
    }
    $briefIds = [Collections.Specialized.OrderedDictionary]::new([StringComparer]::Ordinal)
    $briefRows = [Collections.Generic.List[object]]::new()
    $decisionInfo = [Collections.Specialized.OrderedDictionary]::new([StringComparer]::Ordinal)
    $revisionsByDecision = [Collections.Generic.Dictionary[string, object]]::new([StringComparer]::Ordinal)
    $revisionByText = [Collections.Generic.Dictionary[string, object]]::new([StringComparer]::Ordinal)
    $firstSeen = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($c in $commits) {
        $key = $stateOf[$c.hash]
        if ($null -eq $key -or $briefIds.Contains($key)) { continue }
        $id = 'brief-{0:D3}' -f ($briefIds.Count + 1)
        $briefIds[$key] = $id
        $firstSeen.Add($c.hash) | Out-Null
        $briefRows.Add([ordered]@{ id = $id; at = $c.at; firstSeenIn = $c.hash
                                  blobs = @($partsOf[$key].GetEnumerator() | ForEach-Object { "$($_.Key)@$($_.Value)" }) })
        foreach ($r in (Get-StateRules $key)) {
            if (-not $decisionInfo.Contains($r.key)) {
                $decisionInfo[$r.key] = [ordered]@{ key = $r.key; title = $r.title; path = $r.path }
                $revisionsByDecision[$r.key] = [Collections.Generic.List[object]]::new()
            }
            $textKey = "$($r.key)`n$($r.text)"
            if ($revisionByText.ContainsKey($textKey)) { continue }
            $list = $revisionsByDecision[$r.key]
            $revision = [ordered]@{ id = '{0}#{1}' -f $r.key, ($list.Count + 1); decision = $r.key; seq = $list.Count + 1
                                    text = $r.text; at = $c.at; introducedBy = $c.hash }
            $list.Add($revision)
            $revisionByText[$textKey] = $revision
        }
    }

    # 6. The commits held. Without -Since, all. With -Since, the commits made on or after that day, plus the
    # earlier commits that first carried a state of the instruction files (they introduce revisions) and the
    # earlier commits that last changed a file in the tree (LAST_CHANGED_BY points to them).
    $held = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $inScopeCount = 0
    foreach ($c in $commits) {
        $c | Add-Member -NotePropertyName inScope -NotePropertyValue ($null -eq $sinceUtc -or [string]::CompareOrdinal($c.at, $sinceKey) -ge 0)
        if ($c.inScope) { $held.Add($c.hash) | Out-Null; $inScopeCount++ }
    }
    $extraForBriefs = 0; $extraForFiles = 0
    foreach ($h in $firstSeen) { if ($held.Add($h)) { $extraForBriefs++ } }
    foreach ($c in $lastChange.Values) { if ($held.Add($c.hash)) { $extraForFiles++ } }
    $heldCommits = @($commits | Where-Object { $held.Contains($_.hash) })
    $short = $builtFrom.Substring(0, 7)
    $scope = if ($null -eq $sinceUtc) { "Every commit reachable from $short ($($commits.Count) commits)." }
             else { "Commits made on or after $Since (committer date, UTC): $inScopeCount of the $($commits.Count) commits reachable from $short, plus $(Format-Count $extraForBriefs 'earlier commit that' 'earlier commits that') first carried a state of the instruction files and $(Format-Count $extraForFiles 'earlier commit that' 'earlier commits that') last changed a file in the tree. PARENT links only held commits." }

    $commitRows = [Collections.Generic.List[object]]::new()
    $parentRows = [Collections.Generic.List[object]]::new()
    $madeUnderRows = [Collections.Generic.List[object]]::new()
    foreach ($c in $heldCommits) {
        $docsOnly = $c.paths.Count -gt 0 -and @($c.paths | Where-Object { -not (Test-DocsPath $_) }).Count -eq 0
        $commitRows.Add([ordered]@{ hash = $c.hash; short = $c.hash.Substring(0, 7); at = $c.at; day = $c.day; subject = $c.subject
                                   docsOnly = $docsOnly; fileCount = $c.paths.Count; parents = $c.parents.Count; inScope = $c.inScope })
        for ($i = 0; $i -lt $c.parents.Count; $i++) {
            if ($held.Contains($c.parents[$i])) { $parentRows.Add([ordered]@{ child = $c.hash; parent = $c.parents[$i]; index = $i + 1 }) }
        }
        if ($c.parents.Count -gt 0) {
            $parentState = $stateOf[$c.parents[0]]
            if ($null -ne $parentState) { $madeUnderRows.Add([ordered]@{ hash = $c.hash; brief = $briefIds[$parentState] }) }
        }
    }

    $fileRows = [Collections.Generic.List[object]]::new()
    $lastChangedRows = [Collections.Generic.List[object]]::new()
    $noChange = 0
    foreach ($p in $inTree) {
        $stored = ConvertTo-PersonFreePath $p
        $fileRows.Add([ordered]@{ path = $stored; area = (Get-OutsideArea $p) })
        if ($lastChange.ContainsKey($p)) { $lastChangedRows.Add([ordered]@{ path = $stored; hash = $lastChange[$p].hash }) } else { $noChange++ }
    }
    if ($noChange -gt 0) { Write-Warning "$noChange paths in the tree were changed by no commit with a diff (only by merges); they have no LAST_CHANGED_BY." }

    $includeRows = [Collections.Generic.List[object]]::new()
    foreach ($entry in $briefIds.GetEnumerator()) {
        foreach ($r in (Get-StateRules $entry.Key)) { $includeRows.Add([ordered]@{ brief = $entry.Value; revision = $revisionByText["$($r.key)`n$($r.text)"].id }) }
    }
    $headByKey = [Collections.Generic.Dictionary[string, object]]::new([StringComparer]::Ordinal)
    $refState = $stateOf[$builtFrom]
    if ($null -ne $refState) { foreach ($r in (Get-StateRules $refState)) { $headByKey[$r.key] = $revisionByText["$($r.key)`n$($r.text)"] } }
    else { Write-Warning "No instruction file in the tree of $builtFrom; no decision has a HEAD." }
    $decisionRows = [Collections.Generic.List[object]]::new()
    $revisionRows = [Collections.Generic.List[object]]::new()
    $supersedeRows = [Collections.Generic.List[object]]::new()
    $headRows = [Collections.Generic.List[object]]::new()
    foreach ($d in $decisionInfo.Values) {
        $list = $revisionsByDecision[$d.key]
        $decisionRows.Add([ordered]@{ key = $d.key; title = $d.title; path = $d.path; inTree = $headByKey.ContainsKey($d.key) })
        foreach ($r in $list) { $revisionRows.Add($r) }
        for ($i = 1; $i -lt $list.Count; $i++) { $supersedeRows.Add([ordered]@{ newer = $list[$i].id; older = $list[$i - 1].id }) }
        if ($headByKey.ContainsKey($d.key)) { $headRows.Add([ordered]@{ decision = $d.key; revision = $headByKey[$d.key].id }) }
    }

    # 6b. The paths the words name. A token of a revision's text (Get-NamedPathTokens) is a path only when Git knows
    # it as a file: among the paths in the tree of -Ref and the paths changed by a commit in scope, the path equal to
    # the token, or else the only path that ends with "/" and the token (AGENTS.md of relate writes
    # relate-core/src/preview.rs for relate/relate-core/src/preview.rs). A token that matches no path, or that ends
    # more than one path and equals none, is not stored: it is an example, another repository's path, a pair of
    # words joined by a slash, or a name too short to tell apart. A file in a folder named authors is not stored.
    # A named path that is not in the tree of -Ref is looked for, with git cat-file, in the tree of every commit:
    # the newest commit in scope on the first-parent line of -Ref that has it as a file is the last that had it, and
    # the next commit on that line is the one it LEFT_IN. A path that no commit in scope on that line has is not
    # stored either (it lived on a side branch only, or left before the scope began).
    $tokensOfRevision = [Collections.Generic.Dictionary[string, object]]::new([StringComparer]::Ordinal)
    $allTokens = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($list in $revisionsByDecision.Values) {
        foreach ($r in $list) {
            $tokens = Get-NamedPathTokens $r.text
            $tokensOfRevision[$r.id] = $tokens
            foreach ($t in $tokens) { $allTokens.Add($t) | Out-Null }
        }
    }
    $known = [Collections.Generic.HashSet[string]]::new([string[]]$inTree, [StringComparer]::Ordinal)
    foreach ($c in $commits) { if ($c.inScope) { foreach ($p in $c.paths) { $known.Add($p) | Out-Null } } }
    $endsWith = [Collections.Generic.Dictionary[string, object]]::new([StringComparer]::Ordinal)
    foreach ($p in $known) {
        $at = $p.IndexOf('/')
        while ($at -ge 0) {
            $suffix = $p.Substring($at + 1)
            if ($allTokens.Contains($suffix)) {
                if (-not $endsWith.ContainsKey($suffix)) { $endsWith[$suffix] = [Collections.Generic.List[string]]::new() }
                $endsWith[$suffix].Add($p)
            }
            $at = $p.IndexOf('/', $at + 1)
        }
    }
    $pathOfToken = [Collections.Generic.Dictionary[string, string]]::new([StringComparer]::Ordinal)
    $noPath = 0; $ambiguous = 0
    foreach ($t in $allTokens) {
        $path = if ($known.Contains($t)) { $t } elseif ($endsWith.ContainsKey($t) -and $endsWith[$t].Count -eq 1) { $endsWith[$t][0] } else { $null }
        if ($null -eq $path) { if ($endsWith.ContainsKey($t)) { $ambiguous++ } else { $noPath++ }; continue }
        if ((ConvertTo-PersonFreePath $path) -cne $path) { continue }
        $pathOfToken[$t] = $path
    }
    $gone = @($pathOfToken.Values | Where-Object { -not $treeSet.Contains($_) } | Sort-Object -Unique -CaseSensitive -Culture '')
    $leftInOf = [Collections.Generic.Dictionary[string, object]]::new([StringComparer]::Ordinal)
    if ($gone.Count -gt 0) {
        $queries = foreach ($c in $commits) { foreach ($p in $gone) { "$($c.hash):$p" } }
        $answers = Invoke-Git -Arguments @('cat-file', '--batch-check=%(objecttype)') -InputLines @($queries)
        if ($answers.Count -ne @($queries).Count) { throw "cat-file answered $($answers.Count) of $(@($queries).Count) queries for the named paths." }
        $has = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
        $k = 0
        foreach ($c in $commits) { foreach ($p in $gone) { if ($answers[$k++] -ceq 'blob') { $has.Add("$($c.hash):$p") | Out-Null } } }
        $line = [Collections.Generic.List[object]]::new()
        $c = $byHash[$builtFrom]
        while ($null -ne $c -and $c.inScope) { $line.Add($c); $c = if ($c.parents.Count -gt 0) { $byHash[$c.parents[0]] } else { $null } }
        foreach ($p in $gone) {
            for ($i = 1; $i -lt $line.Count; $i++) { if ($has.Contains("$($line[$i].hash):$p")) { $leftInOf[$p] = $line[$i - 1]; break } }
            if (-not $leftInOf.ContainsKey($p)) { continue }
            # Commits whose first-parent line goes back to that commit are counted as made after the path left. Say
            # so when the path came back on one of them (a side branch that still had it and was merged later).
            $after = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
            $cameBack = 0
            foreach ($c in $commits) {
                if ($c.parents.Count -eq 0) { continue }
                $first = $c.parents[0]
                if ($first -ceq $leftInOf[$p].hash -or $after.Contains($first)) { $after.Add($c.hash) | Out-Null; if ($has.Contains("${first}:$p")) { $cameBack++ } }
            }
            if ($cameBack -gt 0) { Write-Warning "$p left the tree in $($leftInOf[$p].hash.Substring(0, 7)) and was in the first parent's tree of $cameBack later commits on its first-parent lines." }
        }
    }
    $namedPathRows = [Collections.Generic.List[object]]::new()
    $namesRows = [Collections.Generic.List[object]]::new()
    $isFileRows = [Collections.Generic.List[object]]::new()
    $leftInRows = [Collections.Generic.List[object]]::new()
    $storedPaths = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $neverOnLine = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($r in $revisionRows) {
        $namedHere = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
        foreach ($t in $tokensOfRevision[$r.id]) {
            if (-not $pathOfToken.ContainsKey($t)) { continue }
            $path = $pathOfToken[$t]
            $isInTree = $treeSet.Contains($path)
            if (-not $isInTree -and -not $leftInOf.ContainsKey($path)) { $neverOnLine.Add($path) | Out-Null; continue }
            if (-not $namedHere.Add($path)) { continue }
            if ($storedPaths.Add($path)) {
                $namedPathRows.Add([ordered]@{ path = $path; inTree = $isInTree })
                if ($isInTree) { $isFileRows.Add([ordered]@{ path = $path }) } else { $leftInRows.Add([ordered]@{ path = $path; hash = $leftInOf[$path].hash }) }
            }
            $namesRows.Add([ordered]@{ revision = $r.id; path = $path; written = $t })
        }
    }

    # 7. Plan the size and stop above the limit, before anything is written.
    $planned = [ordered]@{
        nodes = [ordered]@{ BuildGraph = 1; Commit = $commitRows.Count; File = $fileRows.Count; Brief = $briefRows.Count; Decision = $decisionRows.Count; Revision = $revisionRows.Count
                            NamedPath = $namedPathRows.Count }
        relationships = [ordered]@{ PARENT = $parentRows.Count; LAST_CHANGED_BY = $lastChangedRows.Count; FIRST_SEEN_IN = $briefRows.Count; MADE_UNDER = $madeUnderRows.Count
                                    INTRODUCED_BY = $revisionRows.Count; SUPERSEDES = $supersedeRows.Count; HEAD = $headRows.Count; INCLUDES = $includeRows.Count
                                    NAMES = $namesRows.Count; IS_FILE = $isFileRows.Count; LEFT_IN = $leftInRows.Count }
    }
    $plannedNodes = ($planned.nodes.Values | Measure-Object -Sum).Sum
    $plannedRels = ($planned.relationships.Values | Measure-Object -Sum).Sum
    if ($plannedNodes + $plannedRels -gt $MaxEntries) {
        throw "The store would hold $($plannedNodes + $plannedRels) entries ($plannedNodes nodes, $plannedRels relationships), above the limit of $MaxEntries. Use -Since to hold fewer commits."
    }

    # 8. Write into a scratch directory store, one relate run, every value a parameter.
    if (Test-Path -LiteralPath $WorkRoot) { Remove-Item -LiteralPath $WorkRoot -Recurse -Force }
    New-Item -ItemType Directory -Path $WorkRoot | Out-Null
    $script:ParamDirectory = Join-Path $WorkRoot 'params'
    New-Item -ItemType Directory -Path $script:ParamDirectory | Out-Null
    $meta = [ordered]@{
        schema = 1; dataset = $Name; repository = $Url; licence = $Licence; builtFrom = $builtFrom; builtFromAt = $byHash[$builtFrom].at
        scope = $scope; since = $(if ($Since) { $Since } else { $null }); commitsInHistory = $commits.Count; commitsHeld = $commitRows.Count
        commitsInScope = $inScopeCount; instructionFiles = $InstructionFiles
        derived = 'Derived from Git by tools/buildgraph/Build-OutsideGraph.ps1. It is not a workspace ledger: no session, agent or person is recorded, and a commit made under a brief means the words were in the tree, not that anyone read or followed them.'
    }
    $parameters = [ordered]@{
        meta = $meta; commits = $commitRows; parents = $parentRows; files = $fileRows; lastChanged = $lastChangedRows; briefs = $briefRows
        madeUnder = $madeUnderRows; decisions = $decisionRows; revisions = $revisionRows; supersedes = $supersedeRows; heads = $headRows; includes = $includeRows
        namedPaths = $namedPathRows; names = $namesRows; isFile = $isFileRows; leftIn = $leftInRows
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

    # 9. Clone to one .rl file and check its counts against the plan.
    $bundle = Join-Path $WorkRoot "$Name.rl"
    $clone = Invoke-Relate -Arguments @('clone', (Join-Path $WorkRoot 'store'), $bundle)
    if (-not (Test-Path -LiteralPath $bundle)) { throw "relate clone produced no file (exit $($clone.ExitCode)). $($clone.Stderr)" }
    if ($clone.TimedOut -or $clone.ExitCode -ne 0) { Write-Warning "relate clone ended with exit $($clone.ExitCode), timed out $($clone.TimedOut); the counts decide." }
    $countScript = "MATCH (n) RETURN labels(n)[0] AS label, count(*) AS count ORDER BY label;`nMATCH ()-[r]->() RETURN type(r) AS type, count(*) AS count ORDER BY type;`n"
    $counted = Get-RelateResults -Run (Invoke-Relate -Arguments @('query', '-d', $bundle, '--read-only', '--json', '--max-rows', '0') -InputText $countScript) -Statements 2 -What 'Counting the store'
    $actualNodes = [ordered]@{}; foreach ($row in @($counted[0].data)) { $actualNodes[$row.label] = [int]$row.count }
    $actualRels = [ordered]@{}; foreach ($row in @($counted[1].data)) { $actualRels[$row.type] = [int]$row.count }
    $mismatch = [Collections.Generic.List[string]]::new()
    foreach ($e in $planned.nodes.GetEnumerator()) { $got = if ($actualNodes.Contains($e.Key)) { $actualNodes[$e.Key] } else { 0 }; if ($got -ne $e.Value) { $mismatch.Add("$($e.Key) $got of $($e.Value)") } }
    foreach ($e in $planned.relationships.GetEnumerator()) { $got = if ($actualRels.Contains($e.Key)) { $actualRels[$e.Key] } else { 0 }; if ($got -ne $e.Value) { $mismatch.Add("$($e.Key) $got of $($e.Value)") } }
    foreach ($n in $actualNodes.Keys) { if (-not $planned.nodes.Contains($n)) { $mismatch.Add("unexpected label $n") } }
    foreach ($n in $actualRels.Keys) { if (-not $planned.relationships.Contains($n)) { $mismatch.Add("unexpected type $n") } }
    if ($mismatch.Count -gt 0) { throw "The store does not hold what was planned: $($mismatch -join '; '). Scratch kept in $WorkRoot." }
    $nodes = ($actualNodes.Values | Measure-Object -Sum).Sum
    $relationships = ($actualRels.Values | Measure-Object -Sum).Sum
    $total = $nodes + $relationships
    if ($total -gt $MaxEntries) { throw "The store holds $total entries, above the limit of $MaxEntries." }

    # 10. Replace the destination and report.
    $destinationDirectory = Split-Path -Parent $Destination
    if (-not (Test-Path -LiteralPath $destinationDirectory)) { New-Item -ItemType Directory -Path $destinationDirectory | Out-Null }
    Move-Item -LiteralPath $bundle -Destination $Destination -Force
    Remove-Item -LiteralPath $WorkRoot -Recurse -Force

    Write-Host "Wrote $Destination ($((Get-Item -LiteralPath $Destination).Length) bytes) from $builtFrom in $([int]$stopwatch.Elapsed.TotalSeconds) s"
    Write-Host "Scope: $scope"
    Write-Host 'Nodes by label:'
    foreach ($e in $actualNodes.GetEnumerator()) { Write-Host ('  {0,-16} {1,6}' -f $e.Key, $e.Value) }
    Write-Host 'Relationships by type:'
    foreach ($e in $actualRels.GetEnumerator()) { Write-Host ('  {0,-16} {1,6}' -f $e.Key, $e.Value) }
    Write-Host "Entries: $nodes nodes + $relationships relationships = $total, under the limit of $MaxEntries."
    $multi = @($revisionsByDecision.GetEnumerator() | Where-Object { $_.Value.Count -gt 1 } | Sort-Object { -$_.Value.Count }, { $_.Key } | Select-Object -First 8 | ForEach-Object { "$($_.Key) ($($_.Value.Count))" })
    Write-Host "Most rewritten rules: $($multi -join ', ')"
    Write-Host "Named paths: $($namedPathRows.Count) ($($isFileRows.Count) in the tree, $($leftInRows.Count) left it), named $($namesRows.Count) times by $(@($namesRows | ForEach-Object { $_.revision } | Sort-Object -Unique).Count) revisions. Not stored: $noPath tokens that match no path, $ambiguous that end more than one path, $($neverOnLine.Count) paths in no commit in scope on the first-parent line."
}
finally {
    [Console]::OutputEncoding = $savedConsoleEncoding
}
