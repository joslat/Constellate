<#
.SYNOPSIS
Tests Build-OutsideGraph.ps1 on a small Git repository with known commits, and checks the committed outside stores.
Exits non-zero on any failure.

.DESCRIPTION
Part 1 creates a repository in a temporary folder: eight commits with fixed dates, an AGENTS.md whose sections
change (a rewritten section, a renamed heading, a repeated heading, headings inside a backtick fence and inside a
tilde fence that holds a backtick line), a CLAUDE.md with no heading, files changed before and after the rules
changed, and subjects that carry a login, an e-mail address and a person's name; then a side branch with a file
in a folder named authors, and a two-parent merge. It bare-clones it, runs the importer on the bare clone, and
checks the exact counts by label and relationship type, the SUPERSEDES chain, the rule texts, LAST_CHANGED_BY,
MADE_UNDER (also at the merge), PARENT indexes, the subjects kept, the outside queries 01 to 05 on the result, the
-Since scope, that the same commit gives the same counts, and that a build above -MaxEntries fails without
writing a file. Then more commits: a rule that names a file which a later commit deletes, by its path, by the end
of its path and with a line number, beside a path that never existed, a URL, a glob, a placeholder and a folder,
and a side branch made before the deletion and merged after it. It checks the NamedPath nodes, NAMES, IS_FILE and
LEFT_IN, query 22 on the result, and that a scope that begins after the deletion stores no such path.

Part 2 opens each committed store demo/outside/<name>.rl read-only and checks that no node or relationship has a
property named like a person (author, committer, e-mail, login, user, person), that every commit subject is only a
prefix, a pull-request number or the start of a merge, that no file in a folder named authors keeps its name, and
that its counts by label and type equal the table in demo/outside/README.md, and that every NamedPath is either in
the tree and IS_FILE the File of that path, or not in the tree and LEFT_IN one commit whose first parent the store
holds. Then it runs queries 10, 11 and 12 and checks that their one row equals the output shown in that README,
and query 22 on every store: its rows equal the block the README shows for the store, or the README says in words
that it returns no row there.

Needs Git, PowerShell 7 and the relate binary. Uses no test framework.
#>
[CmdletBinding()]
param(
    [string]$Root = (Join-Path ([IO.Path]::GetTempPath()) ('constellate-outside-test-' + [Guid]::NewGuid().ToString('N'))),
    [string]$Relate,
    [switch]$Keep
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 3.0
$utf8 = [Text.UTF8Encoding]::new($false)
$build = Join-Path $PSScriptRoot 'Build-OutsideGraph.ps1'
$repositoryRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$failures = [Collections.Generic.List[string]]::new()
$checks = 0
function Assert-Equal($Expected, $Actual, [string]$What) {
    $script:checks++
    if ("$Expected" -cne "$Actual") { $script:failures.Add("$What`n    expected: $Expected`n    actual:   $Actual") }
}

if (-not $Relate) { $Relate = $env:CONSTELLATE_RELATE_BINARY }
if (-not $Relate) { & (Join-Path $PSScriptRoot '../relate/Get-Relate.ps1') | Out-Null; $Relate = $env:CONSTELLATE_RELATE_BINARY }
if (-not $Relate -or -not (Test-Path -LiteralPath $Relate)) { throw 'Relate binary not found. Run tools/relate/Get-Relate.ps1.' }

function Invoke-Read([string]$Store, [string]$Script, [string[]]$Parameters = @()) {
    $start = [Diagnostics.ProcessStartInfo]::new($Relate)
    foreach ($a in @('query', '-d', $Store, '--read-only', '--json', '--max-rows', '0') + @($Parameters | Where-Object { $_ })) { $start.ArgumentList.Add($a) }
    $start.UseShellExecute = $false; $start.RedirectStandardInput = $true; $start.RedirectStandardOutput = $true; $start.RedirectStandardError = $true
    $start.StandardInputEncoding = $utf8; $start.StandardOutputEncoding = $utf8
    $process = [Diagnostics.Process]::Start($start)
    $out = $process.StandardOutput.ReadToEndAsync(); $null = $process.StandardError.ReadToEndAsync()
    $process.StandardInput.Write($Script); $process.StandardInput.Close()
    if (-not $process.WaitForExit(120000)) { try { $process.Kill($true) } catch { } }
    $out.Wait(10000) | Out-Null
    # Judged by output: relate 1.0.1 on Windows can end badly after printing a correct result.
    return , @($out.Result -split "`r?`n" | Where-Object { $_.StartsWith('{', [StringComparison]::Ordinal) } | ForEach-Object { $_ | ConvertFrom-Json -Depth 20 -DateKind String })
}
function Join-Ordinal([string[]]$Items) { $a = [string[]]@($Items); [Array]::Sort($a, [StringComparer]::Ordinal); return ($a -join '; ') }
function Read-QueryFile([string]$Name) { return [IO.File]::ReadAllText((Join-Path $repositoryRoot "demo/outside-queries/$Name"), $utf8) }

function Get-Counts([string]$Store) {
    $results = Invoke-Read $Store "MATCH (n) RETURN labels(n)[0] AS name, count(*) AS count ORDER BY name;`nMATCH ()-[r]->() RETURN type(r) AS name, count(*) AS count ORDER BY name;`n"
    if ($results.Count -ne 2 -or $results[0].PSObject.Properties['error']) { throw "Counting $Store failed." }
    $counts = [ordered]@{}
    foreach ($row in @($results[0].data) + @($results[1].data)) { $counts[$row.name] = [int]$row.count }
    return $counts
}
function Assert-Counts($Expected, $Actual, [string]$What) {
    foreach ($name in $Expected.Keys) { Assert-Equal $Expected[$name] $(if ($Actual.Contains($name)) { $Actual[$name] } else { 0 }) "$What, $name" }
    foreach ($name in $Actual.Keys) { if (-not $Expected.Contains($name)) { Assert-Equal 'absent' $name "$What, unexpected $name" } }
}
$personPattern = '(?i)author|committer|e-?mail|login|person|user'
# What a stored subject may be (Build-OutsideGraph.ps1 ConvertTo-PersonFreeSubject): nothing, a merge's first words,
# 'Revert' or a lower-case conventional-commit prefix, and a final pull-request number.
$subjectPattern = '^(Merge pull request #\d+|Merge branch|((Revert|[a-z][a-z0-9]*(\([a-z0-9._/,*-]+\))?!?:)( \(#\d+\))?)|\(#\d+\))?$'

$savedEnvironment = @{}
foreach ($name in 'GIT_AUTHOR_NAME', 'GIT_AUTHOR_EMAIL', 'GIT_COMMITTER_NAME', 'GIT_COMMITTER_EMAIL', 'GIT_AUTHOR_DATE', 'GIT_COMMITTER_DATE', 'GIT_CONFIG_NOSYSTEM', 'GIT_CONFIG_GLOBAL') {
    $savedEnvironment[$name] = [Environment]::GetEnvironmentVariable($name)
}
try {
    # ---- Part 1: a synthetic repository -------------------------------------------------------
    $work = Join-Path $Root 'work'
    New-Item -ItemType Directory -Path $work -Force | Out-Null
    $env:GIT_AUTHOR_NAME = 'Test Person'; $env:GIT_COMMITTER_NAME = 'Test Person'
    $env:GIT_AUTHOR_EMAIL = 'person@example.invalid'; $env:GIT_COMMITTER_EMAIL = 'person@example.invalid'
    $env:GIT_CONFIG_NOSYSTEM = '1'; $env:GIT_CONFIG_GLOBAL = (Join-Path $Root 'empty.gitconfig')
    [IO.File]::WriteAllText($env:GIT_CONFIG_GLOBAL, '', $utf8)
    function Invoke-TestGit { $output = & git -C $work -c core.autocrlf=false -c commit.gpgsign=false @args; if ($LASTEXITCODE -ne 0) { throw "git $args failed." }; $output }
    function Set-File([string]$Path, [string]$Text) {
        $full = Join-Path $work $Path
        New-Item -ItemType Directory -Path (Split-Path -Parent $full) -Force | Out-Null
        [IO.File]::WriteAllText($full, $Text.Replace("`r`n", "`n"), $utf8)
    }
    function New-Commit([string]$Message, [string]$Date) {
        $env:GIT_AUTHOR_DATE = $Date; $env:GIT_COMMITTER_DATE = $Date
        Invoke-TestGit add -A | Out-Null
        Invoke-TestGit commit -q -m $Message | Out-Null
        return (Invoke-TestGit rev-parse HEAD).Trim()
    }
    Invoke-TestGit init -q | Out-Null

    $fence = '```'
    # The Test rule holds a backtick fence, and a tilde fence with a backtick line inside: no line in either is a heading.
    $tildeFence = "~~~md`n$fence`n# inside a tilde fence`n~~~"
    $agentsV1 = "Intro text.`n`n## Build`n`nUse tool 1.`n`n## Test`n`nRun tests.`n`n$fence`n# not a heading`n$fence`n`n$tildeFence`n"
    $agentsV2 = $agentsV1.Replace('Use tool 1.', 'Use tool 2.')
    $agentsV3 = "Intro text.`n`n## Build`n`nUse tool 2.`n`n### Note`n`nFirst note.`n`n## Tests`n`nRun tests.`n`n$fence`n# not a heading`n$fence`n`n### Note`n`nSecond note.`n"

    # Subjects: only a conventional-commit prefix, a final pull-request number and the start of a merge are kept.
    Set-File 'src/a.rs' "a1`n"; Set-File 'docs/guide.md' "Guide 1.`n"; Set-File 'README.md' "Readme.`n"
    $c1 = New-Commit 'chore: start (#1)' '2026-01-01T10:00:00+01:00'
    Set-File 'docs/guide.md' "Guide 2.`n"
    $c1b = New-Commit 'docs: guide again' '2026-01-01T12:00:00+01:00'
    Set-File 'AGENTS.md' $agentsV1; Set-File 'src/b.rs' "b1`n"
    $c2 = New-Commit 'feat(agents)!: add the brief (#3)' '2026-01-02T10:00:00+01:00'
    Set-File 'src/a.rs' "a2`n"
    $c3 = New-Commit 'Change a under tool 1' '2026-01-03T10:00:00+01:00'
    Set-File 'AGENTS.md' $agentsV2; Set-File 'src/c.rs' "c1`n"
    $c4 = New-Commit 'refactor: move to tool 2 and add c (#4)' '2026-01-04T10:00:00+01:00'
    Set-File 'CLAUDE.md' "@AGENTS.md`n"; Set-File 'src/b.rs' "b2`n"
    $c5 = New-Commit 'Add CLAUDE.md, thanks @alice (bob@example.com)' '2026-01-05T10:00:00+01:00'
    Set-File 'AGENTS.md' $agentsV3
    $c6 = New-Commit 'docs(agents): rename Test to Tests and add notes, thanks Jane Doe (#6)' '2026-01-06T10:00:00+01:00'
    Set-File 'docs/guide.md' "Guide 3.`n"
    $c7 = New-Commit 'Merge pull request #7 from alice/docs' '2026-01-07T10:00:00+01:00'

    # After c7, a side branch and a two-parent merge. The builds from c7 do not reach these commits.
    $mainBranch = (Invoke-TestGit rev-parse --abbrev-ref HEAD).Trim()
    Invoke-TestGit checkout -q -b side | Out-Null
    Set-File 'src/d.rs' "d1`n"; Set-File 'people/authors/jane-doe.png' "picture`n"
    $c9 = New-Commit 'feat(side): add d (#9)' '2026-01-08T10:00:00+01:00'
    Invoke-TestGit checkout -q $mainBranch | Out-Null
    Set-File 'AGENTS.md' $agentsV3.Replace('First note.', 'First note, changed.')
    $c8 = New-Commit 'docs: change the note (#8)' '2026-01-08T11:00:00+01:00'
    $env:GIT_AUTHOR_DATE = '2026-01-09T10:00:00+01:00'; $env:GIT_COMMITTER_DATE = $env:GIT_AUTHOR_DATE
    Invoke-TestGit merge -q --no-ff -m "Merge branch 'side' of a fork of Jane Doe" side | Out-Null
    $c10 = (Invoke-TestGit rev-parse HEAD).Trim()

    $bare = Join-Path $Root 'bare'
    & git -c core.hooksPath=NUL clone --bare --quiet $work $bare 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'git clone --bare failed.' }

    function Invoke-Build([string]$Name, [string[]]$Extra = @(), [string]$Ref = $c7) {
        $destination = Join-Path $Root "$Name.rl"
        $output = & pwsh -NoProfile -File $build -Repository $bare -Name test -Url 'https://example.invalid/test' -Licence 'MIT' -Ref $Ref `
            -Destination $destination -WorkRoot (Join-Path $Root "work-$Name") -Relate $Relate @Extra 2>&1 | ForEach-Object { "$_" }
        return [pscustomobject]@{ ExitCode = $LASTEXITCODE; Output = $output; Destination = $destination }
    }

    # 1. The whole history.
    $full = Invoke-Build 'full'
    Assert-Equal 0 $full.ExitCode "Full build exits 0. Output:`n$($full.Output -join "`n")"
    $expected = [ordered]@{
        BuildGraph = 1; Commit = 8; File = 7; Brief = 4; Decision = 7; Revision = 8
        PARENT = 7; LAST_CHANGED_BY = 7; FIRST_SEEN_IN = 4; MADE_UNDER = 5; INTRODUCED_BY = 8; SUPERSEDES = 1; HEAD = 6; INCLUDES = 16
    }
    $counts = Get-Counts $full.Destination
    Assert-Counts $expected $counts 'Full build'
    Assert-Equal 'True' (@($full.Output | Where-Object { $_ -match '^Entries: 35 nodes \+ 54 relationships = 89, under the limit of 20000\.$' }).Count -eq 1) 'The build prints its entry total'

    $r = Invoke-Read $full.Destination @"
MATCH (d:Decision) RETURN d.key AS key, d.inTree AS inTree ORDER BY key;
MATCH (:Decision {key: 'AGENTS.md|## Build'})-[:HEAD]->(h:Revision)-[:SUPERSEDES]->(o:Revision) MATCH (h)-[:INTRODUCED_BY]->(hc:Commit) MATCH (o)-[:INTRODUCED_BY]->(oc:Commit) RETURN h.text AS headText, o.text AS oldText, hc.subject AS headBy, oc.subject AS oldBy, h.basis AS basis;
MATCH (v:Revision {decision: 'AGENTS.md|## Test'}) RETURN v.text AS text;
MATCH (f:File)-[:LAST_CHANGED_BY]->(c:Commit) RETURN f.path AS path, c.short AS subject, f.area AS area ORDER BY path;
MATCH (c:Commit) OPTIONAL MATCH (c)-[:MADE_UNDER]->(b:Brief) RETURN c.short AS short, b.id AS brief ORDER BY c.at;
MATCH (c:Commit) RETURN c.subject AS subject, c.docsOnly AS docsOnly, c.inScope AS inScope ORDER BY c.at;
MATCH (g:BuildGraph) RETURN g.scope AS scope, g.commitsHeld AS held, g.commitsInHistory AS history, g.dataset AS dataset, g.licence AS licence, g.kind AS kind;
MATCH (n) UNWIND keys(n) AS k RETURN DISTINCT k ORDER BY k;
MATCH ()-[x]->() UNWIND keys(x) AS k RETURN DISTINCT k ORDER BY k;
"@
    Assert-Equal 9 $r.Count 'All nine check statements ran'
    Assert-Equal 'AGENTS.md|## Build=True; AGENTS.md|## Test=False; AGENTS.md|## Tests=True; AGENTS.md|### Note=True; AGENTS.md|### Note (2)=True; AGENTS.md|(before the first heading)=True; CLAUDE.md|(before the first heading)=True' `
        ((@($r[0].data) | ForEach-Object { "$($_.key)=$($_.inTree)" }) -join '; ') 'Rules: one per heading, the preamble, a repeated heading numbered, a renamed heading ends one rule and begins another'
    $row = @($r[1].data)[0]
    Assert-Equal "## Build`n`nUse tool 2." $row.headText 'Current words of Build, verbatim, up to the next heading of any level'
    Assert-Equal "## Build`n`nUse tool 1." $row.oldText 'Replaced words of Build'
    Assert-Equal 'refactor: (#4)|feat(agents)!: (#3)|recorded in Git' "$($row.headBy)|$($row.oldBy)|$($row.basis)" 'INTRODUCED_BY and basis'
    Assert-Equal "## Test`n`nRun tests.`n`n$fence`n# not a heading`n$fence`n`n$tildeFence" @($r[2].data)[0].text 'A heading inside a code fence is not a heading, and a backtick line does not close a tilde fence'
    $s7 = { param($c) $c.Substring(0, 7) }
    Assert-Equal "AGENTS.md=$(& $s7 $c6)=root; CLAUDE.md=$(& $s7 $c5)=root; README.md=$(& $s7 $c1)=root; docs/guide.md=$(& $s7 $c7)=docs; src/a.rs=$(& $s7 $c3)=src; src/b.rs=$(& $s7 $c5)=src; src/c.rs=$(& $s7 $c4)=src" `
        ((@($r[3].data) | ForEach-Object { "$($_.path)=$($_.subject)=$($_.area)" }) -join '; ') 'One File per path in the tree, LAST_CHANGED_BY the latest commit that changed it'
    Assert-Equal "$($c1.Substring(0,7))=; $($c1b.Substring(0,7))=; $($c2.Substring(0,7))=; $($c3.Substring(0,7))=brief-001; $($c4.Substring(0,7))=brief-001; $($c5.Substring(0,7))=brief-002; $($c6.Substring(0,7))=brief-003; $($c7.Substring(0,7))=brief-004" `
        ((@($r[4].data) | ForEach-Object { "$($_.short)=$($_.brief)" }) -join '; ') 'MADE_UNDER the state of the first parent; none before an instruction file'
    Assert-Equal 'chore: (#1)=False; docs:=True; feat(agents)!: (#3)=False; =False; refactor: (#4)=False; =False; docs(agents): (#6)=True; Merge pull request #7=True' `
        ((@($r[5].data) | ForEach-Object { "$($_.subject)=$($_.docsOnly)" }) -join '; ') 'Subjects keep only a prefix, a pull-request number or the start of a merge; docsOnly as in the build graph (docs/ or a root .md)'
    Assert-Equal 'True' (@($r[5].data | Where-Object { -not $_.inScope }).Count -eq 0) 'Without -Since every commit is in scope'
    $row = @($r[6].data)[0]
    Assert-Equal ('Every commit reachable from {0} (8 commits).|8|8|test|MIT|outside' -f $c7.Substring(0, 7)) "$($row.scope)|$($row.held)|$($row.history)|$($row.dataset)|$($row.licence)|$($row.kind)" 'BuildGraph records the scope and the source'
    $keys = @(@($r[7].data) + @($r[8].data) | ForEach-Object { [string]$_.k })
    Assert-Equal '' ((@($keys | Where-Object { $_ -match $personPattern })) -join ',') 'No property is named like a person'
    $everything = Invoke-Read $full.Destination "MATCH (n) RETURN properties(n) AS p;`n"
    $text = (@($everything[0].data) | ForEach-Object { $_.p | ConvertTo-Json -Compress -Depth 5 }) -join "`n"
    Assert-Equal 'False' ($text -match 'alice|bob@|Test Person|person@example|Jane|thanks') 'No author, committer, login, e-mail address or named person in any value'

    # 2. The outside queries on the synthetic store.
    $q1 = Invoke-Read $full.Destination (Read-QueryFile '01-most-rewritten-rules.cypher')
    Assert-Equal 'AGENTS.md|Build|2|True|2026-01-02,2026-01-04' ((@($q1[0].data) | ForEach-Object { "$($_.file)|$($_.rule)|$($_.revisions)|$($_.stillInFile)|$(@($_.dates) -join ',')" }) -join '; ') 'Query 01: the variable-length SUPERSEDES path'
    $q2 = Invoke-Read $full.Destination (Read-QueryFile '02-still-as-it-was.cypher')
    Assert-Equal "Build|AGENTS.md|## Build#1|2026-01-04|$($c4.Substring(0,7))|1|1" ((@($q2[0].data) | ForEach-Object { "$($_.rule)|$($_.replaced)|$($_.replacedOn)|$($_.replacedIn)|$($_.files)|$($_.areas)" }) -join '; ') 'Query 02: one file last changed under the replaced words; the replacing commit''s files are left out'
    $q2b = Invoke-Read $full.Destination (Read-QueryFile '02b-still-as-it-was-by-area.cypher')
    Assert-Equal 'src=1' ((@($q2b[0].data) | ForEach-Object { "$($_.area)=$($_.files)" }) -join '; ') 'Query 02b: the stale file by area'
    $q3 = Invoke-Read $full.Destination (Read-QueryFile '03-file-back-to-the-words.cypher') @('--param', 'path=src/a.rs')
    Assert-Equal 'AGENTS.md|## Build=1 rewrites since; AGENTS.md|## Test=rule no longer in the file; AGENTS.md|(before the first heading)=still the current words' `
        (Join-Ordinal @(@($q3[0].data) | ForEach-Object { "$($_.rule)=$($_.now)" })) 'Query 03: from a file back to the words in force when it was last changed'
    $q4 = Invoke-Read $full.Destination (Read-QueryFile '04-work-after-the-first-instruction-file.cypher')
    Assert-Equal '2026-01-02|False=3|True=5|False=1|True=6' ("$(@($q4[0].data)[0].firstInstructionFileOn)|" + ((@($q4[1].data) | ForEach-Object { "$($_.madeUnderInstructions)=$($_.commits)" }) -join '|') + '|' + ((@($q4[2].data) | ForEach-Object { "$($_.lastChangedUnderInstructions)=$($_.filesInTree)" }) -join '|')) 'Query 04: commits and files before and after the first instruction file'
    $q5 = Invoke-Read $full.Destination (Read-QueryFile '05-rules-that-ended.cypher')
    Assert-Equal 'Test|2026-01-06' ((@($q5[0].data) | ForEach-Object { "$($_.rule)|$($_.nextStateWithoutItOn)" }) -join '; ') 'Query 05: the renamed heading ended'

    # 3. The same commit gives the same counts.
    $again = Invoke-Build 'again'
    Assert-Equal 0 $again.ExitCode 'Second build exits 0'
    Assert-Equal ($counts | ConvertTo-Json -Compress) ((Get-Counts $again.Destination) | ConvertTo-Json -Compress) 'Same commit, same counts'

    # 4. A scope: commits since 6 January, plus the earlier commits the graph needs.
    $scoped = Invoke-Build 'scoped' @('-Since', '2026-01-06')
    Assert-Equal 0 $scoped.ExitCode "Scoped build exits 0. Output:`n$($scoped.Output -join "`n")"
    Assert-Counts ([ordered]@{
        BuildGraph = 1; Commit = 7; File = 7; Brief = 4; Decision = 7; Revision = 8
        PARENT = 5; LAST_CHANGED_BY = 7; FIRST_SEEN_IN = 4; MADE_UNDER = 5; INTRODUCED_BY = 8; SUPERSEDES = 1; HEAD = 6; INCLUDES = 16 }) (Get-Counts $scoped.Destination) 'Scoped build'
    $s = Invoke-Read $scoped.Destination "MATCH (g:BuildGraph) RETURN g.scope AS scope, g.since AS since, g.commitsInScope AS inScope, g.commitsHeld AS held;`nMATCH (c:Commit {inScope: true}) RETURN c.subject AS subject ORDER BY c.at;`nMATCH (c:Commit {short: '$($c1b.Substring(0, 7))'}) RETURN count(c) AS n;`n"
    $row = @($s[0].data)[0]
    Assert-Equal ('Commits made on or after 2026-01-06 (committer date, UTC): 2 of the 8 commits reachable from {0}, plus 3 earlier commits that first carried a state of the instruction files and 2 earlier commits that last changed a file in the tree. PARENT links only held commits.|2026-01-06|2|7' -f $c7.Substring(0, 7)) `
        "$($row.scope)|$($row.since)|$($row.inScope)|$($row.held)" 'The scope is recorded in words and numbers'
    Assert-Equal 'docs(agents): (#6); Merge pull request #7' ((@($s[1].data) | ForEach-Object { $_.subject }) -join '; ') 'inScope marks the commits on or after the day'
    Assert-Equal 0 @($s[2].data)[0].n 'A commit outside the scope that the graph does not need is not held'
    $q2s = Invoke-Read $scoped.Destination (Read-QueryFile '02-still-as-it-was.cypher')
    Assert-Equal 1 @($q2s[0].data)[0].files 'The stale query gives the same answer with a scope'

    # 5. The size limit stops the build before anything is written.
    $limited = Invoke-Build 'limited' @('-MaxEntries', '50')
    Assert-Equal 'True' ($limited.ExitCode -ne 0) 'A build above the limit fails'
    Assert-Equal 'False' (Test-Path -LiteralPath $limited.Destination) 'A failed build writes no destination'
    Assert-Equal 'True' (@($limited.Output | Where-Object { $_ -match 'would hold 89 entries .* above the limit of 50' }).Count -ge 1) 'The failure names the size and the limit'

    # 6. A two-parent merge: MADE_UNDER follows the first parent, PARENT carries the parent's index, and a merge
    # lists no paths of its own. A file in a folder named authors keeps its folder and extension, not its name.
    $merged = Invoke-Build 'merged' -Ref $c10
    Assert-Equal 0 $merged.ExitCode "Build at the merge exits 0. Output:`n$($merged.Output -join "`n")"
    $m = Invoke-Read $merged.Destination @"
MATCH (m:Commit {hash: '$c10'})-[p:PARENT]->(q:Commit) RETURN q.hash AS parent, p.index AS idx ORDER BY idx;
MATCH (m:Commit {hash: '$c10'})-[:MADE_UNDER]->(b:Brief)-[:FIRST_SEEN_IN]->(f:Commit) RETURN f.hash AS firstSeenIn, m.fileCount AS fileCount, m.parents AS parents, m.subject AS subject;
MATCH (s:Commit {hash: '$c9'})-[:MADE_UNDER]->(b:Brief)-[:FIRST_SEEN_IN]->(f:Commit) RETURN f.hash AS firstSeenIn;
MATCH (f:File)-[:LAST_CHANGED_BY]->(c:Commit) WHERE f.path STARTS WITH 'src/d' OR f.path STARTS WITH 'people/' RETURN f.path AS path, c.hash AS hash ORDER BY path;
"@
    Assert-Equal "$c8=1; $c9=2" ((@($m[0].data) | ForEach-Object { "$($_.parent)=$($_.idx)" }) -join '; ') 'The merge has two PARENT links, first parent index 1'
    $row = @($m[1].data)[0]
    Assert-Equal "$c8|0|2|Merge branch" "$($row.firstSeenIn)|$($row.fileCount)|$($row.parents)|$($row.subject)" 'The merge is made under its first parent''s state, lists no paths, and keeps only "Merge branch"'
    Assert-Equal $c6 @($m[2].data)[0].firstSeenIn 'The side-branch commit is made under the state of its own first parent'
    $hashed = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes('people/authors/jane-doe.png'))).Substring(0, 12).ToLowerInvariant()
    Assert-Equal "people/authors/name-withheld-$hashed.png=$c9; src/d.rs=$c9" ((@($m[3].data) | ForEach-Object { "$($_.path)=$($_.hash)" }) -join '; ') 'A side-branch file is last changed by the side commit; an author picture''s name is withheld'
    $everything = Invoke-Read $merged.Destination "MATCH (n) RETURN properties(n) AS p;`n"
    $text = (@($everything[0].data) | ForEach-Object { $_.p | ConvertTo-Json -Compress -Depth 5 }) -join "`n"
    Assert-Equal 'False' ($text -match '(?i)jane|alice|bob@|thanks|fork') 'No named person in any value of the merged build'

    # 7. Paths the words name. A rule names src/b.rs, which a later commit deletes; the end of a path
    # (inner/deep.rs for pkg/inner/deep.rs); a path with "./" before it and a line number after it; and, not stored,
    # a path that never existed, a URL, a glob, a placeholder, a folder and two words joined by a slash. A side
    # branch made before the deletion is merged after it: its commit is not counted as made after the path left.
    $paths1 = "## Paths`n`nThe parser is ``src/b.rs``, and its helper is in inner/deep.rs. Start at ./src/a.rs:12.`nNot paths: ``docs/never.md``, https://example.invalid/src/c.rs, ``src/*.rs``, ``<root>/src/c.rs``, src/ and read/write."
    $elsewhere = "## Elsewhere`n`nSee ``docs/never.md`` and other/src/b.rs."
    $agentsV4 = $agentsV3.Replace('First note.', 'First note, changed.')
    Set-File 'AGENTS.md' "$agentsV4`n$paths1`n`n$elsewhere`n"; Set-File 'pkg/inner/deep.rs' "deep`n"
    $c11 = New-Commit 'docs(agents): name the paths (#11)' '2026-01-10T10:00:00+01:00'
    Set-File 'AGENTS.md' "$agentsV4`n$paths1`nTests come later.`n`n$elsewhere`n"; Set-File 'src/c.rs' "c2`n"
    $c12 = New-Commit 'docs(agents): one more line (#12)' '2026-01-11T10:00:00+01:00'
    Invoke-TestGit checkout -q -b late | Out-Null
    Set-File 'src/d.rs' "d2`n"
    $s1 = New-Commit 'fix(side): change d (#13)' '2026-01-12T09:00:00+01:00'
    Invoke-TestGit checkout -q $mainBranch | Out-Null
    Remove-Item -LiteralPath (Join-Path $work 'src/b.rs')
    $c13 = New-Commit 'refactor: remove b (#14)' '2026-01-12T10:00:00+01:00'
    Set-File 'src/a.rs' "a3`n"
    $c14 = New-Commit 'fix: change a (#15)' '2026-01-13T10:00:00+01:00'
    $env:GIT_AUTHOR_DATE = '2026-01-14T10:00:00+01:00'; $env:GIT_COMMITTER_DATE = $env:GIT_AUTHOR_DATE
    Invoke-TestGit merge -q --no-ff -m "Merge branch 'late'" late | Out-Null
    $c15 = (Invoke-TestGit rev-parse HEAD).Trim()
    Set-File 'docs/guide.md' "Guide 4.`n"
    $c16 = New-Commit 'docs: guide once more (#16)' '2026-01-15T10:00:00+01:00'
    & git -C $bare -c core.hooksPath=NUL fetch --quiet $work "+refs/heads/*:refs/heads/*" 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'git fetch into the bare clone failed.' }

    $named = Invoke-Build 'named' -Ref $c16
    Assert-Equal 0 $named.ExitCode "Build with named paths exits 0. Output:`n$($named.Output -join "`n")"
    $namedCounts = Get-Counts $named.Destination
    Assert-Equal '3|6|2|1' "$($namedCounts['NamedPath'])|$($namedCounts['NAMES'])|$($namedCounts['IS_FILE'])|$($namedCounts['LEFT_IN'])" 'Three named paths, named by the two revisions of one rule; two are files in the tree and one left it'
    Assert-Equal 'True' (@($named.Output | Where-Object { $_ -match '^Named paths: 3 \(2 in the tree, 1 left it\), named 6 times by 2 revisions\. Not stored: 3 tokens that match no path, 0 that end more than one path, 0 paths in no commit in scope on the first-parent line\.$' }).Count -eq 1) "The build says what it stored and what it did not. Output:`n$($named.Output -join "`n")"
    $n = Invoke-Read $named.Destination @"
MATCH (p:NamedPath) OPTIONAL MATCH (p)-[:IS_FILE]->(f:File) OPTIONAL MATCH (p)-[:LEFT_IN]->(c:Commit) RETURN p.path AS path, p.inTree AS inTree, f.path AS file, c.hash AS leftIn ORDER BY path;
MATCH (v:Revision)-[n:NAMES]->(p:NamedPath) RETURN v.id AS revision, n.written AS written, p.path AS path ORDER BY revision, path;
MATCH (n) UNWIND keys(n) AS k RETURN DISTINCT k ORDER BY k;
MATCH ()-[x]->() UNWIND keys(x) AS k RETURN DISTINCT k ORDER BY k;
"@
    Assert-Equal "pkg/inner/deep.rs=True=pkg/inner/deep.rs=; src/a.rs=True=src/a.rs=; src/b.rs=False==$c13" ((@($n[0].data) | ForEach-Object { "$($_.path)=$($_.inTree)=$($_.file)=$($_.leftIn)" }) -join '; ') `
        'A named path in the tree IS_FILE its File; the deleted one LEFT_IN the commit that deleted it; a path that never existed, a URL, a glob, a placeholder and a folder are not stored'
    Assert-Equal ((1, 2 | ForEach-Object { "AGENTS.md|## Paths#$_=inner/deep.rs=pkg/inner/deep.rs; AGENTS.md|## Paths#$_=src/a.rs=src/a.rs; AGENTS.md|## Paths#$_=src/b.rs=src/b.rs" }) -join '; ') `
        ((@($n[1].data) | ForEach-Object { "$($_.revision)=$($_.written)=$($_.path)" }) -join '; ') 'NAMES keeps the words as written: the end of a path, and a path without its "./" and line number. The rule that names only a path that never existed names nothing'
    $keys = @(@($n[2].data) + @($n[3].data) | ForEach-Object { [string]$_.k })
    Assert-Equal '' ((@($keys | Where-Object { $_ -match $personPattern })) -join ',') 'No property of the named paths is named like a person'
    $q22 = Invoke-Read $named.Destination (Read-QueryFile '22-paths-the-tree-no-longer-has.cypher')
    Assert-Equal "AGENTS.md|Paths|src/b.rs|src/b.rs|2026-01-12|$($c13.Substring(0,7))|$($c12.Substring(0,7))|1|2026-01-10|$($c11.Substring(0,7))|2|2|6|3|AGENTS.md|## Paths#2,AGENTS.md|## Paths#1" `
        ((@($q22[0].data) | ForEach-Object { "$($_.file)|$($_.rule)|$($_.written)|$($_.path)|$($_.leftOn)|$($_.leftIn)|$($_.lastInTree)|$($_.firstRevision)|$($_.since)|$($_.sinceCommit)|$($_.revisionsCarryingIt)|$($_.revisionsOfTheRule)|$($_.commitsWhileItStood)|$($_.commitsAfterItLeft)|$(@($_.carriedBy) -join ',')" }) -join '; ') `
        'Query 22: one row, found with no phrase. 6 commits were made while the rule named the path, 3 of them after it left: the side-branch commit, made from a tree that still had it, is not one'
    $withGit = (& git -C $bare rev-list --count "$c13..$c16").Trim()
    Assert-Equal 4 $withGit 'git rev-list counts the side-branch commit as well, so the query''s 3 is the stricter count'

    # A scope that begins after the deletion: no commit in scope had the file, so the path is not stored.
    $late = Invoke-Build 'late' @('-Since', '2026-01-13') -Ref $c16
    Assert-Equal 0 $late.ExitCode "Scoped build with named paths exits 0. Output:`n$($late.Output -join "`n")"
    $lateCounts = Get-Counts $late.Destination
    Assert-Equal '2|4|2|0' "$($lateCounts['NamedPath'])|$($lateCounts['NAMES'])|$($lateCounts['IS_FILE'])|$(if ($lateCounts.Contains('LEFT_IN')) { $lateCounts['LEFT_IN'] } else { 0 })" 'With a scope that begins after the file left, the path is not stored'
    Assert-Equal 0 @((Invoke-Read $late.Destination (Read-QueryFile '22-paths-the-tree-no-longer-has.cypher'))[0].data).Count 'Query 22 returns no row when no stored path left the tree'
    Assert-Equal 0 @((Invoke-Read $full.Destination (Read-QueryFile '22-paths-the-tree-no-longer-has.cypher'))[0].data).Count 'Query 22 returns no row on a store with no named path'

    # ---- Part 2: the committed outside stores --------------------------------------------------
    $readme = [IO.File]::ReadAllText((Join-Path $repositoryRoot 'demo/outside/README.md'), $utf8)
    $tableLines = @($readme -split "`r?`n" | Where-Object { $_ -match '^\| ' })
    $header = $tableLines | Where-Object { $_ -match '^\| Entry \|' } | Select-Object -First 1
    if (-not $header) { throw 'demo/outside/README.md has no table that starts with "| Entry |".' }
    $columns = @($header.Trim('|').Split('|') | ForEach-Object { $_.Trim().Trim('`') })
    $stores = @(Get-ChildItem -LiteralPath (Join-Path $repositoryRoot 'demo/outside') -Filter '*.rl' -File | ForEach-Object { $_.BaseName } | Sort-Object)
    Assert-Equal (($stores | ForEach-Object { $_ }) -join ',') ((@($columns | Select-Object -Skip 1) | Sort-Object) -join ',') 'The README table has one column per committed store'
    $stated = @{}
    foreach ($line in $tableLines) {
        $cells = @($line.Trim('|').Split('|') | ForEach-Object { $_.Trim().Trim('`').Trim('*') })
        if ($cells.Count -ne $columns.Count -or $cells[0] -in @('Entry', '---') -or $cells[0] -match '^-+$') { continue }
        for ($i = 1; $i -lt $columns.Count; $i++) { $stated["$($columns[$i])|$($cells[0])"] = $cells[$i].Replace(',', '') }
    }
    foreach ($name in $stores) {
        $store = Join-Path $repositoryRoot "demo/outside/$name.rl"
        $c = Get-Counts $store
        $nodes = 0; $rels = 0
        $res = Invoke-Read $store "MATCH (n) UNWIND keys(n) AS k RETURN DISTINCT k ORDER BY k;`nMATCH ()-[x]->() UNWIND keys(x) AS k RETURN DISTINCT k ORDER BY k;`nMATCH (c:Commit) RETURN c.subject AS s;`nMATCH (g:BuildGraph) RETURN g.dataset AS dataset;`n"
        Assert-Equal 4 $res.Count "$name.rl: the check statements ran"
        $keys = @(@($res[0].data) + @($res[1].data) | ForEach-Object { [string]$_.k })
        Assert-Equal '' ((@($keys | Where-Object { $_ -match $personPattern })) -join ',') "$name.rl: no property is named like a person"
        $free = @(@($res[2].data) | Where-Object { [string]$_.s -cnotmatch $subjectPattern } | ForEach-Object { [string]$_.s } | Select-Object -First 3)
        Assert-Equal '' ($free -join ' | ') "$name.rl: every commit subject is only a prefix, a pull-request number or the start of a merge"
        $authors = Invoke-Read $store "MATCH (f:File) WHERE f.path CONTAINS 'authors/' RETURN f.path AS path;`n"
        $named = @(@($authors[0].data) | Where-Object { [string]$_.path -match '(^|/)authors/[^/]+$' -and [string]$_.path -notmatch '/authors/name-withheld-[0-9a-f]{12}(\.[^/]*)?$' })
        Assert-Equal 0 $named.Count "$name.rl: no file in a folder named authors keeps its name"
        Assert-Equal $name @($res[3].data)[0].dataset "$name.rl: the store names its dataset"
        $np = Invoke-Read $store "MATCH (p:NamedPath) OPTIONAL MATCH (p)-[:IS_FILE]->(f:File) OPTIONAL MATCH (p)-[:LEFT_IN]->(c:Commit) OPTIONAL MATCH (c)-[:PARENT {index: 1}]->(last:Commit) WITH p, count(f) AS files, count(c) AS lefts, count(last) AS lasts, collect(f.path) AS filePaths RETURN sum(CASE WHEN (p.inTree AND files = 1 AND lefts = 0 AND filePaths[0] = p.path) OR (NOT p.inTree AND files = 0 AND lefts = 1 AND lasts = 1) THEN 0 ELSE 1 END) AS wrong, count(p) AS paths;`nMATCH (p:NamedPath) WHERE NOT EXISTS { (:Revision)-[:NAMES]->(p) } RETURN count(p) AS unnamed;`n"
        Assert-Equal "0|0" "$(@($np[0].data)[0].wrong)|$(@($np[1].data)[0].unnamed)" "$name.rl: every NamedPath is named by a revision, and is either in the tree and IS_FILE that File, or not in it and LEFT_IN one commit whose first parent is held"
        foreach ($e in $c.GetEnumerator()) {
            if ($e.Key -cmatch '^[A-Z][a-z]') { $nodes += $e.Value } else { $rels += $e.Value }
            Assert-Equal $e.Value $stated["$name|$($e.Key)"] "$name.rl: $($e.Key) equals the README"
        }
        Assert-Equal $nodes $stated["$name|Nodes"] "$name.rl: nodes equal the README"
        Assert-Equal $rels $stated["$name|Relationships"] "$name.rl: relationships equal the README"
        Assert-Equal ($nodes + $rels) $stated["$name|Entries"] "$name.rl: entries equal the README"
        Assert-Equal 'True' (($nodes + $rels) -le 20000) "$name.rl: at most 20,000 entries"
    }

    # The README's headline outputs: each block after "Query: `<file>`. Output:" is the query's one row, run now on
    # the store its first comment line names. The numbers in the README's words are read from these blocks.
    $blocks = [regex]::Matches($readme, 'Query:\s+`(demo/outside-queries/1\d-[^`]+\.cypher)`\.\s+Output(?:, statement (\d+))?:\s*```json\r?\n(.+?)\r?\n```', 'Singleline')
    Assert-Equal 3 $blocks.Count 'The README shows the output of the three headline queries'
    foreach ($b in $blocks) {
        $file = $b.Groups[1].Value
        $statement = if ($b.Groups[2].Success) { [int]$b.Groups[2].Value - 1 } else { 0 }
        $text = [IO.File]::ReadAllText((Join-Path $repositoryRoot $file), $utf8)
        if ($text -notmatch 'demo/outside/([a-z0-9.-]+)\.rl') { throw "$file names no store in its comment." }
        $answer = Invoke-Read (Join-Path $repositoryRoot "demo/outside/$($Matches[1]).rl") $text
        $rows = @($answer[$statement].data)
        Assert-Equal 1 $rows.Count "$file statement $($statement + 1) returns one row"
        $shown = $b.Groups[3].Value | ConvertFrom-Json -Depth 10 -DateKind String
        Assert-Equal (ConvertTo-Json $shown -Compress -Depth 10) (ConvertTo-Json $rows[0] -Compress -Depth 10) "The README's output of $file equals the query's answer"
    }

    # Query 22 on every committed store: the rows the README shows for the store, or its words that there is none.
    $query22 = 'demo/outside-queries/22-paths-the-tree-no-longer-has.cypher'
    foreach ($name in $stores) {
        $rows = @((Invoke-Read (Join-Path $repositoryRoot "demo/outside/$name.rl") (Read-QueryFile '22-paths-the-tree-no-longer-has.cypher'))[0].data)
        $block = [regex]::Match($readme, "Query: ``$([regex]::Escape($query22))`` on ``$([regex]::Escape($name))\.rl``\. Output, one row per\s+rule and path:\s*``````json\r?\n(.+?)\r?\n``````", 'Singleline')
        if ($block.Success) {
            $shown = @($block.Groups[1].Value -split "`r?`n" | Where-Object { $_ } | ForEach-Object { ConvertTo-Json ($_ | ConvertFrom-Json -Depth 10 -DateKind String) -Compress -Depth 10 })
            Assert-Equal ($shown -join "`n") ((@($rows) | ForEach-Object { ConvertTo-Json $_ -Compress -Depth 10 }) -join "`n") "The README's output of query 22 on $name.rl equals the query's answer"
        }
        else {
            Assert-Equal 0 $rows.Count "$name.rl: the README shows no output of query 22, so the query returns no row"
            Assert-Equal 'True' ($readme -match "On ``$([regex]::Escape($name))\.rl`` the query returns no row") "The README says in words that query 22 returns no row on $name.rl"
        }
    }
}
finally {
    foreach ($entry in $savedEnvironment.GetEnumerator()) { [Environment]::SetEnvironmentVariable($entry.Key, $entry.Value) }
    if (-not $Keep -and (Test-Path -LiteralPath $Root)) { Remove-Item -LiteralPath $Root -Recurse -Force -ErrorAction SilentlyContinue }
}

if ($failures.Count -gt 0) {
    Write-Host "FAILED: $($failures.Count) of $checks checks"
    $failures | ForEach-Object { Write-Host "- $_" }
    exit 1
}
Write-Host "PASSED: $checks checks"
exit 0
