#Requires -Version 7.5
<#
.SYNOPSIS
Writes the explorer's data files from the two committed stores, with fixed read-only queries.

.DESCRIPTION
Runs the fixed queries below with `relate query --read-only --json --max-rows 0` on
demo/constellate-build.rl and demo/constellate-loop.rl, and writes compact JSON:

- docs/explore/data/build.json: commits, files, briefs, decisions, revisions, records, tracks and
  tasks of the build graph. Tables are {columns, rows}; a reference to another table is the row's
  position in that table (an integer index), so no string is repeated.
- docs/explore/data/loop.json: every node and relationship of the loop store.
- docs/explore/data/queries.json: the text of each query file in demo/queries and
  demo/build-queries, because GitHub Pages serves docs/ only.

Each file has a meta block with the store, what it was built from, counts by label and type, the
total entries, the queries that drew it and the script that wrote it. The output is deterministic:
every query is ordered, keys are written in a fixed order, and no time stamp is written. Deleting
the data files and running the script again gives the same bytes. Needs PowerShell 7.5 and relate.

.EXAMPLE
pwsh -NoProfile -File tools/buildgraph/Export-ExplorerData.ps1
#>
[CmdletBinding()]
param(
    [string]$Repository = (Join-Path $PSScriptRoot '../..'),
    [string]$OutputDirectory,
    [string]$Relate,
    [int]$TimeoutSeconds = 120
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 3.0
$utf8 = [Text.UTF8Encoding]::new($false)
$Repository = [IO.Path]::GetFullPath($Repository)
if (-not $OutputDirectory) { $OutputDirectory = Join-Path $Repository 'docs/explore/data' }
$OutputDirectory = [IO.Path]::GetFullPath($OutputDirectory)
$generatedBy = 'tools/buildgraph/Export-ExplorerData.ps1'

$script:RelateBinary = $Relate
if (-not $script:RelateBinary) { $script:RelateBinary = $env:CONSTELLATE_RELATE_BINARY }
if (-not $script:RelateBinary) {
    & (Join-Path $PSScriptRoot '../relate/Get-Relate.ps1') | Out-Null
    $script:RelateBinary = $env:CONSTELLATE_RELATE_BINARY
}
if (-not $script:RelateBinary -or -not (Test-Path -LiteralPath $script:RelateBinary)) { throw 'Relate binary not found. Run tools/relate/Get-Relate.ps1.' }

function Invoke-Queries {
    # Runs the named queries in one read-only relate run and returns their rows by name. relate 1.0.1
    # on Windows can hang or crash at exit after a correct result, so the run has a time limit and is
    # judged by its output: one JSON result per statement, none of them an error.
    param([Parameter(Mandatory)][string]$Store, [Parameter(Mandatory)][Collections.Specialized.OrderedDictionary]$Queries)
    $start = [Diagnostics.ProcessStartInfo]::new($script:RelateBinary)
    foreach ($a in @('query', '-d', $Store, '--read-only', '--json', '--max-rows', '0')) { $start.ArgumentList.Add($a) }
    $start.UseShellExecute = $false
    $start.RedirectStandardInput = $true; $start.RedirectStandardOutput = $true; $start.RedirectStandardError = $true
    $start.StandardInputEncoding = $utf8; $start.StandardOutputEncoding = $utf8; $start.StandardErrorEncoding = $utf8
    $process = [Diagnostics.Process]::Start($start)
    $stdout = $process.StandardOutput.ReadToEndAsync(); $stderr = $process.StandardError.ReadToEndAsync()
    $process.StandardInput.Write((@($Queries.Values) -join ";`n") + ";`n"); $process.StandardInput.Close()
    if (-not $process.WaitForExit($TimeoutSeconds * 1000)) { try { $process.Kill($true) } catch { } }
    [Threading.Tasks.Task]::WaitAll(@($stdout, $stderr), 10000) | Out-Null
    $text = if ($stdout.IsCompleted) { $stdout.Result } else { '' }
    $results = @($text -split "`r?`n" | Where-Object { $_.StartsWith('{', [StringComparison]::Ordinal) } | ForEach-Object { $_ | ConvertFrom-Json -Depth 50 -DateKind String })
    $errors = @($results | Where-Object { $_.PSObject.Properties['error'] })
    if ($errors.Count -gt 0) { throw "A query on $Store failed: $($errors[0].error | ConvertTo-Json -Compress -Depth 5)" }
    if ($results.Count -ne $Queries.Count) { throw "relate returned $($results.Count) of $($Queries.Count) results for $Store. $(if ($stderr.IsCompleted) { $stderr.Result })" }
    $byName = [ordered]@{}
    $i = 0
    foreach ($name in $Queries.Keys) { $byName[$name] = @($results[$i++].data) }
    return $byName
}

function New-Table([string[]]$Columns) { return [ordered]@{ columns = $Columns; rows = [Collections.Generic.List[object]]::new() } }
function New-IndexList { return , [Collections.Generic.List[int]]::new() }
# Returns the list as one object, never unrolled, so that a list of one index stays a JSON array.
function Get-IndexList($Map, [string]$Key) { if ($Map.ContainsKey($Key)) { return , $Map[$Key] } return , [Collections.Generic.List[int]]::new() }

function ConvertTo-SortedValue($Value) {
    # Properties as an object with its keys in ordinal order, so that the output does not depend on relate's key order.
    if ($Value -is [Management.Automation.PSCustomObject]) {
        $sorted = [ordered]@{}
        foreach ($name in (@($Value.PSObject.Properties | ForEach-Object { $_.Name }) | Sort-Object -CaseSensitive -Culture '')) {
            $sorted[$name] = ConvertTo-SortedValue $Value.$name
        }
        return $sorted
    }
    if ($Value -is [Array]) { return , @($Value | ForEach-Object { ConvertTo-SortedValue $_ }) }
    return $Value
}

function Write-Data([string]$Name, $Data) {
    $path = Join-Path $OutputDirectory $Name
    $json = ConvertTo-Json -InputObject $Data -Depth 50 -Compress
    [IO.File]::WriteAllText($path, $json + "`n", $utf8)
    Write-Host ('Wrote {0} ({1} bytes)' -f ([IO.Path]::GetRelativePath($Repository, $path).Replace('\', '/')), (Get-Item -LiteralPath $path).Length.ToString([Globalization.CultureInfo]::InvariantCulture))
}

function Get-Counts($Rows) {
    $labels = [ordered]@{}; foreach ($r in $Rows.labels) { $labels[[string]$r.label] = [int]$r.count }
    $types = [ordered]@{}; foreach ($r in $Rows.types) { $types[[string]$r.type] = [int]$r.count }
    $nodes = ($labels.Values | Measure-Object -Sum).Sum; $relationships = ($types.Values | Measure-Object -Sum).Sum
    return [ordered]@{ nodesByLabel = $labels; relationshipsByType = $types; nodes = [int]$nodes; relationships = [int]$relationships; entries = [int]($nodes + $relationships) }
}

New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null

# ---- The build graph -------------------------------------------------------------------------
$buildStore = Join-Path $Repository 'demo/constellate-build.rl'
$buildQueries = [ordered]@{
    builtFrom = 'MATCH (b:BuildGraph) RETURN b.builtFrom AS builtFrom, b.schema AS schema'
    labels    = 'MATCH (n) RETURN labels(n)[0] AS label, count(*) AS count ORDER BY label'
    types     = 'MATCH ()-[r]->() RETURN type(r) AS type, count(*) AS count ORDER BY type'
    commits   = 'MATCH (c:Commit) OPTIONAL MATCH (c)-[:MADE_UNDER]->(b:Brief) RETURN c.hash AS hash, c.short AS short, c.at AS at, c.day AS day, c.subject AS subject, c.docsOnly AS docsOnly, b.id AS brief ORDER BY c.at, c.hash'
    parents   = 'MATCH (c:Commit)-[p:PARENT]->(q:Commit) RETURN c.hash AS child, q.hash AS parent, p.index AS idx ORDER BY child, idx'
    files     = 'MATCH (f:File) RETURN f.path AS path, f.area AS area, f.inTree AS inTree ORDER BY path'
    touched   = 'MATCH (c:Commit)-[t:TOUCHED]->(f:File) RETURN c.hash AS hash, f.path AS path, t.status AS status ORDER BY hash, path'
    briefs    = 'MATCH (b:Brief)-[:FIRST_SEEN_IN]->(c:Commit) RETURN b.id AS id, b.at AS at, c.hash AS firstSeenIn, b.blobs AS blobs ORDER BY id'
    decisions = 'MATCH (d:Decision)-[:HEAD]->(v:Revision) RETURN d.key AS key, d.title AS title, d.path AS path, v.id AS head ORDER BY key'
    revisions = 'MATCH (v:Revision)-[:INTRODUCED_BY]->(c:Commit) OPTIONAL MATCH (v)-[:SUPERSEDES]->(o:Revision) RETURN v.id AS id, v.decision AS decision, v.seq AS seq, v.text AS text, v.at AS at, c.hash AS introducedBy, o.id AS supersedes ORDER BY decision, seq'
    includes  = 'MATCH (b:Brief)-[:INCLUDES]->(v:Revision) RETURN v.id AS revision, b.id AS brief ORDER BY revision, brief'
    records   = 'MATCH (r:Record) RETURN r.path AS path, r.kind AS kind, r.date AS date ORDER BY path'
    cites     = 'MATCH (r:Record)-[:CITES]->(c:Commit) RETURN r.path AS record, c.hash AS hash ORDER BY record, hash'
    tracks    = 'MATCH (k:Track) RETURN k.id AS id, k.name AS name ORDER BY id'
    tasks     = 'MATCH (t:Task)-[:IN_TRACK]->(k:Track) RETURN t.id AS id, t.title AS title, t.status AS status, t.phase AS phase, k.id AS track ORDER BY id'
    dependsOn = 'MATCH (a:Task)-[:DEPENDS_ON]->(b:Task) RETURN a.id AS task, b.id AS dependsOn ORDER BY task, dependsOn'
    evidence  = 'MATCH (t:Task)-[:EVIDENCED_BY]->(r:Record) RETURN t.id AS task, r.path AS record ORDER BY task, record'
}
$b = Invoke-Queries -Store $buildStore -Queries $buildQueries

$areas = [Collections.Generic.List[string]]::new()
$areaIndex = @{}
foreach ($area in (@($b.files | ForEach-Object { [string]$_.area }) | Sort-Object -Unique -CaseSensitive -Culture '')) { $areaIndex[$area] = $areas.Count; $areas.Add($area) }
$files = New-Table @('path', 'area', 'inTree')
$fileIndex = [Collections.Generic.Dictionary[string, int]]::new([StringComparer]::Ordinal)
foreach ($f in $b.files) { $fileIndex[[string]$f.path] = $files.rows.Count; $files.rows.Add(@([string]$f.path, $areaIndex[[string]$f.area], [bool]$f.inTree)) }

$briefIndex = [Collections.Generic.Dictionary[string, int]]::new([StringComparer]::Ordinal)
for ($i = 0; $i -lt $b.briefs.Count; $i++) { $briefIndex[[string]$b.briefs[$i].id] = $i }
$commitIndex = [Collections.Generic.Dictionary[string, int]]::new([StringComparer]::Ordinal)
for ($i = 0; $i -lt $b.commits.Count; $i++) { $commitIndex[[string]$b.commits[$i].hash] = $i }

$parentsOf = @{}; foreach ($p in $b.parents) { $k = [string]$p.child; if (-not $parentsOf.ContainsKey($k)) { $parentsOf[$k] = New-IndexList }; $parentsOf[$k].Add($commitIndex[[string]$p.parent]) }
$filesOf = @{}; $statusOf = @{}
foreach ($t in $b.touched) {
    $k = [string]$t.hash
    if (-not $filesOf.ContainsKey($k)) { $filesOf[$k] = New-IndexList; $statusOf[$k] = [Text.StringBuilder]::new() }
    $filesOf[$k].Add($fileIndex[[string]$t.path]); $statusOf[$k].Append([string]$t.status) | Out-Null
}
$commits = New-Table @('hash', 'short', 'at', 'day', 'subject', 'docsOnly', 'brief', 'parents', 'files', 'status')
foreach ($c in $b.commits) {
    $k = [string]$c.hash
    $brief = if ($null -ne $c.brief) { $briefIndex[[string]$c.brief] } else { $null }
    $commits.rows.Add(@($k, [string]$c.short, [string]$c.at, [string]$c.day, [string]$c.subject, [bool]$c.docsOnly, $brief,
        (Get-IndexList $parentsOf $k),
        (Get-IndexList $filesOf $k),
        $(if ($statusOf.ContainsKey($k)) { $statusOf[$k].ToString() } else { '' })))
}

$briefs = New-Table @('id', 'at', 'firstSeenIn', 'blobs')
foreach ($r in $b.briefs) { $briefs.rows.Add(@([string]$r.id, [string]$r.at, $commitIndex[[string]$r.firstSeenIn], @($r.blobs | ForEach-Object { [string]$_ }))) }

$decisionIndex = [Collections.Generic.Dictionary[string, int]]::new([StringComparer]::Ordinal)
for ($i = 0; $i -lt $b.decisions.Count; $i++) { $decisionIndex[[string]$b.decisions[$i].key] = $i }
$revisionIndex = [Collections.Generic.Dictionary[string, int]]::new([StringComparer]::Ordinal)
for ($i = 0; $i -lt $b.revisions.Count; $i++) { $revisionIndex[[string]$b.revisions[$i].id] = $i }
$briefsOf = @{}; foreach ($x in $b.includes) { $k = [string]$x.revision; if (-not $briefsOf.ContainsKey($k)) { $briefsOf[$k] = New-IndexList }; $briefsOf[$k].Add($briefIndex[[string]$x.brief]) }

$decisions = New-Table @('key', 'title', 'path', 'head')
foreach ($d in $b.decisions) { $decisions.rows.Add(@([string]$d.key, [string]$d.title, [string]$d.path, $revisionIndex[[string]$d.head])) }
$revisions = New-Table @('id', 'decision', 'seq', 'text', 'at', 'introducedBy', 'supersedes', 'briefs')
foreach ($v in $b.revisions) {
    $k = [string]$v.id
    $older = if ($null -ne $v.supersedes) { $revisionIndex[[string]$v.supersedes] } else { $null }
    $revisions.rows.Add(@($k, $decisionIndex[[string]$v.decision], [int]$v.seq, [string]$v.text, [string]$v.at, $commitIndex[[string]$v.introducedBy], $older,
        (Get-IndexList $briefsOf $k)))
}

$recordIndex = [Collections.Generic.Dictionary[string, int]]::new([StringComparer]::Ordinal)
for ($i = 0; $i -lt $b.records.Count; $i++) { $recordIndex[[string]$b.records[$i].path] = $i }
$citesOf = @{}; foreach ($x in $b.cites) { $k = [string]$x.record; if (-not $citesOf.ContainsKey($k)) { $citesOf[$k] = New-IndexList }; $citesOf[$k].Add($commitIndex[[string]$x.hash]) }
$records = New-Table @('path', 'kind', 'date', 'cites')
foreach ($r in $b.records) { $k = [string]$r.path; $records.rows.Add(@($k, [string]$r.kind, $r.date, (Get-IndexList $citesOf $k))) }

$trackIndex = @{}
$tracks = New-Table @('id', 'name')
foreach ($k in $b.tracks) { $trackIndex[[string]$k.id] = $tracks.rows.Count; $tracks.rows.Add(@([string]$k.id, [string]$k.name)) }
$taskIndex = [Collections.Generic.Dictionary[string, int]]::new([StringComparer]::Ordinal)
for ($i = 0; $i -lt $b.tasks.Count; $i++) { $taskIndex[[string]$b.tasks[$i].id] = $i }
$depsOf = @{}; foreach ($x in $b.dependsOn) { $k = [string]$x.task; if (-not $depsOf.ContainsKey($k)) { $depsOf[$k] = New-IndexList }; $depsOf[$k].Add($taskIndex[[string]$x.dependsOn]) }
$evidenceOf = @{}; foreach ($x in $b.evidence) { $k = [string]$x.task; if (-not $evidenceOf.ContainsKey($k)) { $evidenceOf[$k] = New-IndexList }; $evidenceOf[$k].Add($recordIndex[[string]$x.record]) }
$tasks = New-Table @('id', 'title', 'status', 'phase', 'track', 'dependsOn', 'evidence')
foreach ($t in $b.tasks) {
    $k = [string]$t.id
    $tasks.rows.Add(@($k, [string]$t.title, [string]$t.status, $t.phase, $trackIndex[[string]$t.track],
        (Get-IndexList $depsOf $k),
        (Get-IndexList $evidenceOf $k)))
}

$buildData = [ordered]@{
    meta = [ordered]@{
        store = 'demo/constellate-build.rl'; builtFrom = [string]$b.builtFrom[0].builtFrom; schema = [int]$b.builtFrom[0].schema
        counts = Get-Counts $b; generatedBy = $generatedBy
        about = 'Tables are {columns, rows}. A number in a column named after another table (brief, parents, files, area, head, decision, introducedBy, supersedes, briefs, cites, track, dependsOn, evidence, firstSeenIn) is a row index in that table; areas is a list of strings. status holds one letter per entry of files, in the same order.'
        queries = $buildQueries
    }
    areas = $areas; commits = $commits; files = $files; briefs = $briefs; decisions = $decisions; revisions = $revisions
    records = $records; tracks = $tracks; tasks = $tasks
}
Write-Data 'build.json' $buildData

# ---- The loop store --------------------------------------------------------------------------
$loopStore = Join-Path $Repository 'demo/constellate-loop.rl'
$loopQueries = [ordered]@{
    labels        = 'MATCH (n) RETURN labels(n)[0] AS label, count(*) AS count ORDER BY label'
    types         = 'MATCH ()-[r]->() RETURN type(r) AS type, count(*) AS count ORDER BY type'
    nodes         = 'MATCH (n) RETURN id(n) AS id, labels(n) AS labels, properties(n) AS properties ORDER BY id'
    relationships = 'MATCH (a)-[r]->(b) RETURN id(r) AS id, type(r) AS type, id(a) AS start, id(b) AS end, properties(r) AS properties ORDER BY id'
}
$l = Invoke-Queries -Store $loopStore -Queries $loopQueries
$nodes = New-Table @('id', 'labels', 'properties')
foreach ($n in $l.nodes) { $nodes.rows.Add(@([int]$n.id, @($n.labels | ForEach-Object { [string]$_ }), (ConvertTo-SortedValue $n.properties))) }
$relationships = New-Table @('id', 'type', 'start', 'end', 'properties')
foreach ($r in $l.relationships) { $relationships.rows.Add(@([int]$r.id, [string]$r.type, [int]$r.start, [int]$r.end, (ConvertTo-SortedValue $r.properties))) }
$loopData = [ordered]@{
    meta = [ordered]@{
        store = 'demo/constellate-loop.rl'; counts = Get-Counts $l; generatedBy = $generatedBy
        about = 'Tables are {columns, rows}. id is relate''s node or relationship id in this file; start and end are node ids.'
        queries = $loopQueries
    }
    nodes = $nodes; relationships = $relationships
}
Write-Data 'loop.json' $loopData

# ---- The named query files -------------------------------------------------------------------
# GitHub Pages serves docs/ only, so the explorer reads the text of the query files from here. The
# text is copied as it is, with line endings as LF.
$queryFiles = [Collections.Generic.List[object]]::new()
foreach ($set in @(@('demo/queries', 'demo/constellate-loop.rl'), @('demo/build-queries', 'demo/constellate-build.rl'))) {
    $names = @(Get-ChildItem -LiteralPath (Join-Path $Repository $set[0]) -Filter '*.cypher' -File | ForEach-Object { $_.Name }) | Sort-Object -CaseSensitive -Culture ''
    foreach ($name in $names) {
        $text = [IO.File]::ReadAllText((Join-Path $Repository "$($set[0])/$name"), $utf8).Replace("`r`n", "`n")
        $queryFiles.Add([ordered]@{ path = "$($set[0])/$name"; store = $set[1]; text = $text })
    }
}
Write-Data 'queries.json' ([ordered]@{
    meta = [ordered]@{ generatedBy = $generatedBy; about = 'The text of each named query file, as committed, with LF line endings. store is the file the query is written for.' }
    files = $queryFiles
})
