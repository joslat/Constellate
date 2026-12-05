<#
.SYNOPSIS
Tests Build-Graph.ps1 on a tiny Git repository with known commits. Exits non-zero on any failure.

.DESCRIPTION
Creates a repository in a temporary folder: six commits with fixed dates, one of them a merge, a
brief whose second rule changes once, a tracker with two tasks, a review that cites a commit and one that cites two commits
with letters a-f glued in front of their hashes.
Runs the importer and checks the exact counts by label and relationship type, the SUPERSEDES
chain of the changed rule, the brief each commit was made under, a build at an earlier commit,
that the same commit gives the same counts, and that the size limit stops a build. Needs Git,
PowerShell 7 and the relate binary. Uses no test framework.
#>
[CmdletBinding()]
param(
    [string]$Root = (Join-Path ([IO.Path]::GetTempPath()) ('constellate-buildgraph-test-' + [Guid]::NewGuid().ToString('N'))),
    [string]$Relate,
    [switch]$Keep
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 3.0
$utf8 = [Text.UTF8Encoding]::new($false)
$build = Join-Path $PSScriptRoot 'Build-Graph.ps1'
$failures = [Collections.Generic.List[string]]::new()
$checks = 0
function Assert-Equal($Expected, $Actual, [string]$What) {
    $script:checks++
    if ("$Expected" -cne "$Actual") { $script:failures.Add("$What`n    expected: $Expected`n    actual:   $Actual") }
}

if (-not $Relate) { $Relate = $env:CONSTELLATE_RELATE_BINARY }
if (-not $Relate) { & (Join-Path $PSScriptRoot '../relate/Get-Relate.ps1') | Out-Null; $Relate = $env:CONSTELLATE_RELATE_BINARY }
if (-not $Relate -or -not (Test-Path -LiteralPath $Relate)) { throw 'Relate binary not found. Run tools/relate/Get-Relate.ps1.' }

function Invoke-Read([string]$Store, [string]$Script) {
    $start = [Diagnostics.ProcessStartInfo]::new($Relate)
    foreach ($a in @('query', '-d', $Store, '--read-only', '--json')) { $start.ArgumentList.Add($a) }
    $start.UseShellExecute = $false; $start.RedirectStandardInput = $true; $start.RedirectStandardOutput = $true; $start.RedirectStandardError = $true
    $start.StandardInputEncoding = $utf8; $start.StandardOutputEncoding = $utf8
    $process = [Diagnostics.Process]::Start($start)
    $out = $process.StandardOutput.ReadToEndAsync(); $null = $process.StandardError.ReadToEndAsync()
    $process.StandardInput.Write($Script); $process.StandardInput.Close()
    if (-not $process.WaitForExit(60000)) { try { $process.Kill($true) } catch { } }
    $out.Wait(10000) | Out-Null
    # Judged by output: relate 1.0.1 on Windows can end badly after printing a correct result.
    return , @($out.Result -split "`r?`n" | Where-Object { $_.StartsWith('{', [StringComparison]::Ordinal) } | ForEach-Object { $_ | ConvertFrom-Json -Depth 20 })
}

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

$savedEnvironment = @{}
foreach ($name in 'GIT_AUTHOR_NAME', 'GIT_AUTHOR_EMAIL', 'GIT_COMMITTER_NAME', 'GIT_COMMITTER_EMAIL', 'GIT_AUTHOR_DATE', 'GIT_COMMITTER_DATE', 'GIT_CONFIG_NOSYSTEM', 'GIT_CONFIG_GLOBAL') {
    $savedEnvironment[$name] = [Environment]::GetEnvironmentVariable($name)
}
try {
    $repo = Join-Path $Root 'repo'
    New-Item -ItemType Directory -Path $repo -Force | Out-Null
    $env:GIT_AUTHOR_NAME = 'Test'; $env:GIT_COMMITTER_NAME = 'Test'
    $env:GIT_AUTHOR_EMAIL = 'test@example.invalid'; $env:GIT_COMMITTER_EMAIL = 'test@example.invalid'
    $env:GIT_CONFIG_NOSYSTEM = '1'; $env:GIT_CONFIG_GLOBAL = (Join-Path $Root 'empty.gitconfig')
    [IO.File]::WriteAllText($env:GIT_CONFIG_GLOBAL, '', $utf8)
    function Invoke-TestGit { $output = & git -C $repo -c core.autocrlf=false -c commit.gpgsign=false @args; if ($LASTEXITCODE -ne 0) { throw "git $args failed." }; $output }
    function Set-File([string]$Path, [string]$Text) {
        $full = Join-Path $repo $Path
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

    $rulesV1 = "# Brief`n`n## Rules`n`n1. **Alpha.** First rule.`n2. **Beta.** Second rule.`n`n## Other`n`nText.`n"
    $rulesV2 = "# Brief`n`n## Rules`n`n1. **Alpha.** First rule.`n2. **Beta.** Second rule, changed.`n   With a continuation line.`n`n## Other`n`nText.`n"
    $tracker = @{ tracks = @(@{ id = 'A'; name = 'Alpha track'; tasks = @(
        @{ id = 'T1'; title = 'First task'; status = 'done'; phase = 'one'; evidence = 'reviews/2026-01-02-check.md#top missing.md'; dependsOn = '' },
        @{ id = 'T2'; title = 'Second task'; status = 'planned'; phase = 'two'; evidence = ''; dependsOn = 'T1' }) }) } | ConvertTo-Json -Depth 6

    Set-File 'AGENTS.md' $rulesV1; Set-File 'src/A/a.cs' "class A {}`n"; Set-File 'docs/progress-data.json' $tracker
    $c1 = New-Commit 'Add the brief' '2026-01-01T10:00:00+01:00'
    Set-File 'docs/reviews/2026-01-02-check.md' "Verified at $c1, again at $($c1.Substring(0, 7)), and at$($c1.Substring(0, 9)). Not a commit: 1234567.`n"
    Set-File 'docs/reviews/2026-01-02-empty.md' "No citations here.`n"
    $c2 = New-Commit 'Add the review' '2026-01-02T10:00:00+01:00'
    Set-File 'AGENTS.md' $rulesV2; Set-File 'src/A/a.cs' "class A { }`n"
    $c3 = New-Commit 'Change rule two' '2026-01-03T10:00:00+01:00'
    Set-File 'docs/notes.md' "Notes.`n"
    # Hashes glued to a word whose last letters are hex (a-f): 'Merged' + c3 and 'Old' + c2. 'cafe1234567' is no commit.
    Set-File 'docs/reviews/2026-01-04-glued.md' "Merged$($c3.Substring(0, 8)) after Old$($c2.Substring(0, 7)). Not a commit: cafe1234567.`n"
    Remove-Item -LiteralPath (Join-Path $repo 'docs/reviews/2026-01-02-empty.md')
    $c4 = New-Commit 'Docs only' '2026-01-04T10:00:00+01:00'
    # A side commit and a merge, made with plumbing so that no branch is switched.
    Set-File 'src/A/b.cs' "class B {}`n"; Set-File 'AGENTS.md' $rulesV2.Replace('First rule.', 'First rule, from the side.')
    Invoke-TestGit add -A | Out-Null
    $tree = (Invoke-TestGit write-tree).Trim()
    $env:GIT_AUTHOR_DATE = '2026-01-05T10:00:00+01:00'; $env:GIT_COMMITTER_DATE = $env:GIT_AUTHOR_DATE
    $c5 = (Invoke-TestGit commit-tree $tree -p $c4 -m 'Side work').Trim()
    $env:GIT_AUTHOR_DATE = '2026-01-06T10:00:00+01:00'; $env:GIT_COMMITTER_DATE = $env:GIT_AUTHOR_DATE
    $c6 = (Invoke-TestGit commit-tree $tree -p $c4 -p $c5 -m 'Merge side work').Trim()
    Invoke-TestGit update-ref HEAD $c6 | Out-Null

    $manifest = Join-Path $Root 'rules.json'
    [IO.File]::WriteAllText($manifest, (@{
        schema = 1; briefFiles = @('AGENTS.md'); tracker = 'docs/progress-data.json'; recordFolders = @('docs/reviews')
        decisions = @(
            @{ key = 'rule.one'; title = 'Alpha'; path = 'AGENTS.md'; anchor = @{ section = '## Rules'; item = 1 } },
            @{ key = 'rule.two'; title = 'Beta'; path = 'AGENTS.md'; anchor = @{ section = '## Rules'; item = 2 } })
    } | ConvertTo-Json -Depth 6), $utf8)

    function Invoke-Build([string]$Ref, [string]$Name, [int]$MaxEntries = 20000) {
        $destination = Join-Path $Root "$Name.rl"
        $output = & pwsh -NoProfile -File $build -Ref $Ref -Repository $repo -Manifest $manifest -Destination $destination `
            -WorkRoot (Join-Path $Root "work-$Name") -Relate $Relate -MaxEntries $MaxEntries 2>&1 | ForEach-Object { "$_" }
        return [pscustomobject]@{ ExitCode = $LASTEXITCODE; Output = $output; Destination = $destination }
    }

    # 1. The full history.
    $full = Invoke-Build $c6 'full'
    Assert-Equal 0 $full.ExitCode "Build at the merge exits 0. Output:`n$($full.Output -join "`n")"
    $expected = [ordered]@{
        BuildGraph = 1; Commit = 6; File = 8; Brief = 3; Decision = 2; Revision = 4; Track = 1; Task = 2; Record = 2
        PARENT = 6; TOUCHED = 12; FIRST_SEEN_IN = 3; MADE_UNDER = 5; INTRODUCED_BY = 4; SUPERSEDES = 2; HEAD = 2; INCLUDES = 6
        IN_TRACK = 2; DEPENDS_ON = 1; CITES = 3; EVIDENCED_BY = 1
    }
    $counts = Get-Counts $full.Destination
    Assert-Counts $expected $counts 'Full build'
    Assert-Equal 'True' (@($full.Output | Where-Object { $_ -match '^Entries: 29 nodes \+ 47 relationships = 76, under the limit of 20000\.$' }).Count -eq 1) 'The build prints its entry total'
    Assert-Equal 'True' (@($full.Output | Where-Object { $_ -match 'after removing 1 to 3 leading letters a-f: 2\.$' }).Count -eq 1) 'The build counts the two glued hashes'

    $chain = Invoke-Read $full.Destination @"
MATCH (:Decision {key: 'rule.two'})-[:HEAD]->(h:Revision)-[:SUPERSEDES]->(o:Revision)
MATCH (h)-[:INTRODUCED_BY]->(hc:Commit) MATCH (o)-[:INTRODUCED_BY]->(oc:Commit)
OPTIONAL MATCH (o)-[:SUPERSEDES]->(older:Revision)
RETURN h.id AS head, h.text AS headText, hc.subject AS headBy, o.id AS old, o.text AS oldText, oc.subject AS oldBy, older IS NULL AS chainEnds, h.basis AS basis;
MATCH (c:Commit)-[:MADE_UNDER]->(b:Brief) RETURN c.subject AS subject, b.id AS brief ORDER BY c.at;
MATCH (c:Commit) RETURN sum(CASE WHEN c.docsOnly THEN 1 ELSE 0 END) AS docsOnly, sum(CASE WHEN c.parents = 2 THEN 1 ELSE 0 END) AS merges, min(c.day) AS firstDay;
MATCH (f:File) WHERE NOT f.inTree RETURN collect(f.path) AS gone;
MATCH (:Commit {subject: 'Merge side work'})-[p:PARENT]->(c:Commit) RETURN p.index AS i, c.subject AS parent ORDER BY i;
MATCH (r:Record)-[:CITES]->(c:Commit) MATCH (t:Task)-[:EVIDENCED_BY]->(r) RETURN r.path AS path, r.kind AS kind, r.date AS date, c.subject AS cited, t.id AS task;
MATCH (:Commit {subject: 'Docs only'})-[t:TOUCHED]->(f:File) RETURN f.path AS path, t.status AS status, f.area AS area ORDER BY path;
MATCH (:Record {path: 'docs/reviews/2026-01-04-glued.md'})-[:CITES]->(c:Commit) RETURN c.subject AS cited ORDER BY c.at;
"@
    Assert-Equal 8 $chain.Count 'All eight check queries ran'
    $row = @($chain[0].data)[0]
    Assert-Equal 'rule.two#2' $row.head 'HEAD of rule.two'
    Assert-Equal "2. **Beta.** Second rule, changed.`n   With a continuation line." $row.headText 'Text of the current revision, verbatim with its continuation line'
    Assert-Equal 'Change rule two' $row.headBy 'The commit that introduced revision 2'
    Assert-Equal 'rule.two#1' $row.old 'Revision 2 supersedes revision 1'
    Assert-Equal '2. **Beta.** Second rule.' $row.oldText 'Text of the replaced revision'
    Assert-Equal 'Add the brief' $row.oldBy 'The commit that introduced revision 1'
    Assert-Equal 'True' $row.chainEnds 'Revision 1 supersedes nothing'
    Assert-Equal 'recorded in Git' $row.basis 'Revision basis'
    $made = (@($chain[1].data) | ForEach-Object { "$($_.subject)=$($_.brief)" }) -join '; '
    Assert-Equal 'Add the review=brief-001; Change rule two=brief-001; Docs only=brief-002; Side work=brief-002; Merge side work=brief-002' $made 'Each commit is made under the brief in its first parent tree'
    $row = @($chain[2].data)[0]
    Assert-Equal '2 1 2026-01-01' "$($row.docsOnly) $($row.merges) $($row.firstDay)" 'Docs-only commits, merges, and the day as committed'
    Assert-Equal 'docs/reviews/2026-01-02-empty.md' (@(@($chain[3].data)[0].gone) -join ',') 'Only the deleted file is out of the tree'
    Assert-Equal '1=Docs only; 2=Side work' ((@($chain[4].data) | ForEach-Object { "$($_.i)=$($_.parent)" }) -join '; ') 'Merge parents in order'
    $row = @($chain[5].data)[0]
    Assert-Equal 'docs/reviews/2026-01-02-check.md review 2026-01-02 Add the brief T1' "$($row.path) $($row.kind) $($row.date) $($row.cited) $($row.task)" 'Record, its citation and its evidence link'
    Assert-Equal 'docs/notes.md A docs; docs/reviews/2026-01-02-empty.md D docs/reviews; docs/reviews/2026-01-04-glued.md A docs/reviews' ((@($chain[6].data) | ForEach-Object { "$($_.path) $($_.status) $($_.area)" }) -join '; ') 'Status letters and areas'
    Assert-Equal 'Add the review; Change rule two' ((@($chain[7].data) | ForEach-Object { $_.cited }) -join '; ') 'Hashes glued to leading letters a-f are cited once the letters are removed'

    # 2. The same commit gives the same counts.
    $again = Invoke-Build $c6 'again'
    Assert-Equal 0 $again.ExitCode 'Second build at the merge exits 0'
    Assert-Equal ($counts | ConvertTo-Json -Compress) ((Get-Counts $again.Destination) | ConvertTo-Json -Compress) 'Same commit, same counts'

    # 3. An earlier commit: before rule two changed.
    $early = Invoke-Build $c2 'early'
    Assert-Equal 0 $early.ExitCode 'Build at the second commit exits 0'
    Assert-Counts ([ordered]@{
        BuildGraph = 1; Commit = 2; File = 5; Brief = 1; Decision = 2; Revision = 2; Track = 1; Task = 2; Record = 1
        PARENT = 1; TOUCHED = 5; FIRST_SEEN_IN = 1; MADE_UNDER = 1; INTRODUCED_BY = 2; HEAD = 2; INCLUDES = 2
        IN_TRACK = 2; DEPENDS_ON = 1; CITES = 1; EVIDENCED_BY = 1 }) (Get-Counts $early.Destination) 'Early build'

    # 4. The size limit stops the build before anything is written.
    $limited = Invoke-Build $c6 'limited' 50
    Assert-Equal 'True' ($limited.ExitCode -ne 0) 'A build above the limit fails'
    Assert-Equal 'False' (Test-Path -LiteralPath $limited.Destination) 'A failed build writes no destination'
    Assert-Equal 'True' (@($limited.Output | Where-Object { $_ -match 'would hold 76 entries .* above the limit of 50' }).Count -ge 1) 'The failure names the size and the limit'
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
