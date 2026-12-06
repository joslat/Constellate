#Requires -Version 7.5
<#
.SYNOPSIS
Writes the explorer's data file for each outside store, and the list of datasets, with fixed read-only queries.

.DESCRIPTION
For each store demo/outside/<name>.rl that has a cards file demo/outside/<name>.cards.json, runs the fixed queries
below with `relate query --read-only --json --max-rows 0` and writes docs/explore/data/outside-<name>.json in the
shape of build.json (tables are {columns, rows}; a reference to another table is a row index), adapted to the
lighter outside schema, plus a meta block. Every value comes from a query on the store. The cards file holds only
words and order: the dataset's place in datasets.json, a one-line description, and for each finding a title, a
line with {placeholders}, the id of the revision to select, for a finding about two texts at once the id of the
second revision (with), and the query file (and statement) whose single row fills the placeholders. A query that
returns one row per quoted phrase is narrowed by the card's row (column values that pick one row); its carriedBy
column becomes the finding's carriers. A card about quoted words also carries what the tree has (tree): words and
the git commands they were read with, outside the graph, because the store holds no file contents. A card filled
from query 22 (paths the tree no longer has, found with no phrase given) names its row the same way; the words are
the row's written column, and the finding carries the path, which the page reads as "the store holds these facts".
The data file also carries the store's NamedPath nodes (namedPaths) and NAMES relationships (names).
Then writes docs/explore/data/datasets.json: this repository's
own build first, then each outside dataset. The output is ordered and carries no time stamp.

.EXAMPLE
pwsh -NoProfile -File tools/buildgraph/Export-OutsideData.ps1
#>
[CmdletBinding()]
param(
    [string]$Repository = (Join-Path $PSScriptRoot '../..'),
    [string]$OutputDirectory,
    [string[]]$Name,
    [string]$Relate,
    [int]$TimeoutSeconds = 180
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 3.0
$utf8 = [Text.UTF8Encoding]::new($false)
$invariant = [Globalization.CultureInfo]::InvariantCulture
$Repository = [IO.Path]::GetFullPath($Repository)
if (-not $OutputDirectory) { $OutputDirectory = Join-Path $Repository 'docs/explore/data' }
$OutputDirectory = [IO.Path]::GetFullPath($OutputDirectory)
$generatedBy = 'tools/buildgraph/Export-OutsideData.ps1'

$script:RelateBinary = $Relate
if (-not $script:RelateBinary) { $script:RelateBinary = $env:CONSTELLATE_RELATE_BINARY }
if (-not $script:RelateBinary) {
    & (Join-Path $PSScriptRoot '../relate/Get-Relate.ps1') | Out-Null
    $script:RelateBinary = $env:CONSTELLATE_RELATE_BINARY
}
if (-not $script:RelateBinary -or -not (Test-Path -LiteralPath $script:RelateBinary)) { throw 'Relate binary not found. Run tools/relate/Get-Relate.ps1.' }

# Short labels for the instruction files. They say what the file is by convention, not that any agent read it.
$InstructionLabels = [ordered]@{
    'AGENTS.md'                       = 'Shared brief for coding agents (the AGENTS.md convention)'
    'CLAUDE.md'                       = 'Claude Code project memory'
    'GEMINI.md'                       = 'Gemini CLI context file'
    '.cursorrules'                    = 'Cursor rules (legacy single file)'
    '.github/copilot-instructions.md' = 'GitHub Copilot repository instructions'
}

function Invoke-Script {
    # Runs a script of statements in one read-only relate run and returns one row list per statement. relate 1.0.1
    # on Windows can hang or crash at exit after a correct result, so the run has a time limit and is judged by its
    # output: one JSON result per statement, none of them an error.
    param([Parameter(Mandatory)][string]$Store, [Parameter(Mandatory)][string]$Text, [Parameter(Mandatory)][int]$Statements)
    $start = [Diagnostics.ProcessStartInfo]::new($script:RelateBinary)
    foreach ($a in @('query', '-d', $Store, '--read-only', '--json', '--max-rows', '0')) { $start.ArgumentList.Add($a) }
    $start.UseShellExecute = $false
    $start.RedirectStandardInput = $true; $start.RedirectStandardOutput = $true; $start.RedirectStandardError = $true
    $start.StandardInputEncoding = $utf8; $start.StandardOutputEncoding = $utf8; $start.StandardErrorEncoding = $utf8
    $process = [Diagnostics.Process]::Start($start)
    $stdout = $process.StandardOutput.ReadToEndAsync(); $stderr = $process.StandardError.ReadToEndAsync()
    $process.StandardInput.Write($Text); $process.StandardInput.Close()
    if (-not $process.WaitForExit($TimeoutSeconds * 1000)) { try { $process.Kill($true) } catch { } }
    [Threading.Tasks.Task]::WaitAll(@($stdout, $stderr), 10000) | Out-Null
    $out = if ($stdout.IsCompleted) { $stdout.Result } else { '' }
    $results = @($out -split "`r?`n" | Where-Object { $_.StartsWith('{', [StringComparison]::Ordinal) } | ForEach-Object { $_ | ConvertFrom-Json -Depth 50 -DateKind String })
    $errors = @($results | Where-Object { $_.PSObject.Properties['error'] })
    if ($errors.Count -gt 0) { throw "A query on $Store failed: $($errors[0].error | ConvertTo-Json -Compress -Depth 5)" }
    if ($results.Count -ne $Statements) { throw "relate returned $($results.Count) of $Statements results for $Store. $(if ($stderr.IsCompleted) { $stderr.Result })" }
    return , @($results | ForEach-Object { , @($_.data) })
}

function Invoke-Queries([string]$Store, [Collections.Specialized.OrderedDictionary]$Queries) {
    $rows = Invoke-Script -Store $Store -Text ((@($Queries.Values) -join ";`n") + ";`n") -Statements $Queries.Count
    $byName = [ordered]@{}
    $i = 0
    foreach ($key in $Queries.Keys) { $byName[$key] = $rows[$i++] }
    return $byName
}

function New-Table([string[]]$Columns) { return [ordered]@{ columns = $Columns; rows = [Collections.Generic.List[object]]::new() } }
function New-IndexList { return , [Collections.Generic.List[int]]::new() }
function Get-IndexList($Map, [string]$Key) { if ($Map.ContainsKey($Key)) { return , $Map[$Key] } return , [Collections.Generic.List[int]]::new() }
function Format-Value($Value) {
    if ($Value -is [int] -or $Value -is [long]) { return $Value.ToString('N0', $invariant) }
    if ($Value -is [double] -or $Value -is [decimal]) { return $Value.ToString($invariant) }
    if ($Value -is [Array]) { return (@($Value | ForEach-Object { [string]$_ }) -join ', ') }
    return [string]$Value
}
function Write-Data([string]$FileName, $Data) {
    $path = Join-Path $OutputDirectory $FileName
    [IO.File]::WriteAllText($path, (ConvertTo-Json -InputObject $Data -Depth 50 -Compress) + "`n", $utf8)
    Write-Host ('Wrote {0} ({1} bytes)' -f ([IO.Path]::GetRelativePath($Repository, $path).Replace('\', '/')), (Get-Item -LiteralPath $path).Length.ToString($invariant))
}

$queries = [ordered]@{
    graph     = 'MATCH (g:BuildGraph) RETURN g.dataset AS dataset, g.repository AS repository, g.licence AS licence, g.builtFrom AS builtFrom, g.builtFromAt AS builtFromAt, g.scope AS scope, g.since AS since, g.commitsInHistory AS commitsInHistory, g.commitsHeld AS commitsHeld, g.commitsInScope AS commitsInScope, g.instructionFiles AS instructionFiles, g.derived AS derived, g.schema AS schema'
    labels    = 'MATCH (n) RETURN labels(n)[0] AS label, count(*) AS count ORDER BY label'
    types     = 'MATCH ()-[r]->() RETURN type(r) AS type, count(*) AS count ORDER BY type'
    commits   = 'MATCH (c:Commit) OPTIONAL MATCH (c)-[:MADE_UNDER]->(b:Brief) RETURN c.hash AS hash, c.short AS short, c.at AS at, c.day AS day, c.subject AS subject, c.docsOnly AS docsOnly, c.fileCount AS fileCount, c.inScope AS inScope, b.id AS brief ORDER BY c.at, c.hash'
    parents   = 'MATCH (c:Commit)-[p:PARENT]->(q:Commit) RETURN c.hash AS child, q.hash AS parent, p.index AS idx ORDER BY child, idx'
    files     = 'MATCH (f:File) OPTIONAL MATCH (f)-[:LAST_CHANGED_BY]->(c:Commit) RETURN f.path AS path, f.area AS area, f.inTree AS inTree, c.hash AS lastChangedBy ORDER BY path'
    tops      = "MATCH (f:File) WITH f, split(f.path, '/') AS parts WITH CASE WHEN f.path STARTS WITH 'docs/' OR (size(parts) = 1 AND toLower(f.path) ENDS WITH '.md') THEN 'docs' WHEN size(parts) = 1 THEN '' ELSE parts[0] END AS top, count(*) AS files RETURN top, files ORDER BY files DESC, top"
    briefs    = 'MATCH (b:Brief)-[:FIRST_SEEN_IN]->(c:Commit) RETURN b.id AS id, b.at AS at, c.hash AS firstSeenIn, b.blobs AS blobs ORDER BY id'
    decisions = 'MATCH (d:Decision) OPTIONAL MATCH (d)-[:HEAD]->(v:Revision) RETURN d.key AS key, d.title AS title, d.path AS path, d.inTree AS inTree, v.id AS head ORDER BY key'
    revisions = 'MATCH (v:Revision)-[:INTRODUCED_BY]->(c:Commit) OPTIONAL MATCH (v)-[:SUPERSEDES]->(o:Revision) RETURN v.id AS id, v.decision AS decision, v.seq AS seq, v.text AS text, v.at AS at, c.hash AS introducedBy, o.id AS supersedes ORDER BY decision, seq'
    includes  = 'MATCH (b:Brief)-[:INCLUDES]->(v:Revision) RETURN v.id AS revision, b.id AS brief ORDER BY revision, brief'
    perFile   = 'MATCH (d:Decision) RETURN d.path AS path, count(d) AS rules, sum(CASE WHEN d.inTree THEN 1 ELSE 0 END) AS rulesInTree ORDER BY path'
    namedPaths = 'MATCH (p:NamedPath) OPTIONAL MATCH (p)-[:IS_FILE]->(f:File) OPTIONAL MATCH (p)-[:LEFT_IN]->(c:Commit) RETURN p.path AS path, p.inTree AS inTree, f.path AS file, c.hash AS leftIn ORDER BY path'
    names     = 'MATCH (v:Revision)-[n:NAMES]->(p:NamedPath) RETURN v.id AS revision, p.path AS path, n.written AS written ORDER BY revision, path'
}

New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
$outsideDirectory = Join-Path $Repository 'demo/outside'
# The datasets in the order their cards files give (order), then by name.
$names = @(Get-ChildItem -LiteralPath $outsideDirectory -Filter '*.cards.json' -File | ForEach-Object {
        [pscustomobject]@{ name = $_.Name.Substring(0, $_.Name.Length - '.cards.json'.Length); order = [int](Get-Content -LiteralPath $_.FullName -Raw | ConvertFrom-Json).order }
    } | Sort-Object order, name | ForEach-Object { $_.name })
if ($Name) { $names = @($names | Where-Object { $Name -contains $_ }) }
$queryFiles = [Collections.Generic.List[object]]::new()
foreach ($file in (@(Get-ChildItem -LiteralPath (Join-Path $Repository 'demo/outside-queries') -Filter '*.cypher' -File | ForEach-Object { $_.Name }) | Sort-Object -CaseSensitive -Culture '')) {
    $queryFiles.Add([ordered]@{ path = "demo/outside-queries/$file"; text = [IO.File]::ReadAllText((Join-Path $Repository "demo/outside-queries/$file"), $utf8).Replace("`r`n", "`n") })
}
$datasets = [Collections.Generic.List[object]]::new()
$datasets.Add([ordered]@{ name = 'constellate'; file = 'build.json'; kind = 'build'; repository = $null; licence = $null; scope = $null
                          description = 'This repository''s own build: its standing briefs, the rules in them and the work made under each.' })

foreach ($n in $names) {
    $store = Join-Path $outsideDirectory "$n.rl"
    $cards = Get-Content -LiteralPath (Join-Path $outsideDirectory "$n.cards.json") -Raw | ConvertFrom-Json -Depth 20
    $q = Invoke-Queries $store $queries
    $g = $q.graph[0]
    if ([string]$g.dataset -cne $n) { throw "Store $store holds dataset '$($g.dataset)', not '$n'." }

    # Bands: the five largest top folders (docs and root files aside), then other, then docs, as docsOnly decides it.
    $top = @($q.tops | Where-Object { [string]$_.top -ne 'docs' -and [string]$_.top -ne '' } | Select-Object -First 5)
    $bands = [Collections.Generic.List[object]]::new()
    $bandOfTop = @{}
    foreach ($t in $top) {
        $bandOfTop[[string]$t.top] = $bands.Count
        $bands.Add([ordered]@{ id = [string]$t.top; label = [string]$t.top; note = ('{0} files in the tree' -f ([int]$t.files).ToString('N0', $invariant)); prefixes = @("$($t.top)/") })
    }
    $otherFiles = (@($q.tops | Where-Object { [string]$_.top -ne 'docs' -and -not $bandOfTop.ContainsKey([string]$_.top) } | ForEach-Object { [int]$_.files }) | Measure-Object -Sum).Sum
    $docsFiles = (@($q.tops | Where-Object { [string]$_.top -eq 'docs' } | ForEach-Object { [int]$_.files }) | Measure-Object -Sum).Sum
    $otherBand = $bands.Count
    $bands.Add([ordered]@{ id = 'other'; label = 'other'; note = ('{0} files in the tree: root files and smaller folders' -f ([int]$otherFiles).ToString('N0', $invariant)); prefixes = @() })
    $docsBand = $bands.Count
    $bands.Add([ordered]@{ id = 'docs'; label = 'docs'; note = ('{0} files in the tree: docs/ and root .md' -f ([int]$docsFiles).ToString('N0', $invariant)); prefixes = @('docs/') })

    $areas = [Collections.Generic.List[string]]::new()
    $areaIndex = @{}
    foreach ($area in (@($q.files | ForEach-Object { [string]$_.area }) | Sort-Object -Unique -CaseSensitive -Culture '')) { $areaIndex[$area] = $areas.Count; $areas.Add($area) }
    $commitIndex = [Collections.Generic.Dictionary[string, int]]::new([StringComparer]::Ordinal)
    for ($i = 0; $i -lt $q.commits.Count; $i++) { $commitIndex[[string]$q.commits[$i].hash] = $i }
    $files = New-Table @('path', 'area', 'inTree', 'lastChangedBy', 'band')
    $lastOf = @{}
    foreach ($f in $q.files) {
        $path = [string]$f.path
        $parts = $path.Split('/')
        $band = if ($path.StartsWith('docs/', [StringComparison]::Ordinal) -or ($parts.Count -eq 1 -and $path.EndsWith('.md', [StringComparison]::OrdinalIgnoreCase))) { $docsBand }
                elseif ($parts.Count -gt 1 -and $bandOfTop.ContainsKey($parts[0])) { $bandOfTop[$parts[0]] } else { $otherBand }
        $last = if ($null -ne $f.lastChangedBy) { $commitIndex[[string]$f.lastChangedBy] } else { $null }
        if ($null -ne $last) { $k = [string]$f.lastChangedBy; if (-not $lastOf.ContainsKey($k)) { $lastOf[$k] = New-IndexList }; $lastOf[$k].Add($files.rows.Count) }
        $files.rows.Add(@($path, $areaIndex[[string]$f.area], [bool]$f.inTree, $last, $band))
    }

    $briefIndex = [Collections.Generic.Dictionary[string, int]]::new([StringComparer]::Ordinal)
    for ($i = 0; $i -lt $q.briefs.Count; $i++) { $briefIndex[[string]$q.briefs[$i].id] = $i }
    $parentsOf = @{}; foreach ($p in $q.parents) { $k = [string]$p.child; if (-not $parentsOf.ContainsKey($k)) { $parentsOf[$k] = New-IndexList }; $parentsOf[$k].Add($commitIndex[[string]$p.parent]) }
    $commits = New-Table @('hash', 'short', 'at', 'day', 'subject', 'docsOnly', 'brief', 'parents', 'files', 'status', 'fileCount', 'inScope')
    foreach ($c in $q.commits) {
        $k = [string]$c.hash
        $brief = if ($null -ne $c.brief) { $briefIndex[[string]$c.brief] } else { $null }
        $lastFiles = Get-IndexList $lastOf $k
        $commits.rows.Add(@($k, [string]$c.short, [string]$c.at, [string]$c.day, [string]$c.subject, [bool]$c.docsOnly, $brief,
            (Get-IndexList $parentsOf $k), $lastFiles, ('L' * $lastFiles.Count), [int]$c.fileCount, [bool]$c.inScope))
    }
    $briefs = New-Table @('id', 'at', 'firstSeenIn', 'blobs')
    foreach ($r in $q.briefs) { $briefs.rows.Add(@([string]$r.id, [string]$r.at, $commitIndex[[string]$r.firstSeenIn], @($r.blobs | ForEach-Object { [string]$_ }))) }

    $decisionIndex = [Collections.Generic.Dictionary[string, int]]::new([StringComparer]::Ordinal)
    for ($i = 0; $i -lt $q.decisions.Count; $i++) { $decisionIndex[[string]$q.decisions[$i].key] = $i }
    $revisionIndex = [Collections.Generic.Dictionary[string, int]]::new([StringComparer]::Ordinal)
    $latestOf = @{}
    for ($i = 0; $i -lt $q.revisions.Count; $i++) { $revisionIndex[[string]$q.revisions[$i].id] = $i; $latestOf[[string]$q.revisions[$i].decision] = $i }
    $briefsOf = @{}; foreach ($x in $q.includes) { $k = [string]$x.revision; if (-not $briefsOf.ContainsKey($k)) { $briefsOf[$k] = New-IndexList }; $briefsOf[$k].Add($briefIndex[[string]$x.brief]) }
    $decisions = New-Table @('key', 'title', 'path', 'head', 'inTree')
    foreach ($d in $q.decisions) {
        # head: the HEAD revision; for a rule no longer in the file (no HEAD in the store), its last revision.
        $head = if ($null -ne $d.head) { $revisionIndex[[string]$d.head] } else { $latestOf[[string]$d.key] }
        $decisions.rows.Add(@([string]$d.key, [string]$d.title, [string]$d.path, $head, [bool]$d.inTree))
    }
    $revisions = New-Table @('id', 'decision', 'seq', 'text', 'at', 'introducedBy', 'supersedes', 'briefs')
    foreach ($v in $q.revisions) {
        $k = [string]$v.id
        $older = if ($null -ne $v.supersedes) { $revisionIndex[[string]$v.supersedes] } else { $null }
        $revisions.rows.Add(@($k, $decisionIndex[[string]$v.decision], [int]$v.seq, [string]$v.text, [string]$v.at, $commitIndex[[string]$v.introducedBy], $older, (Get-IndexList $briefsOf $k)))
    }

    # The paths the words name: one row per NamedPath (file is its File when it is in the tree, leftIn the commit it
    # LEFT_IN when it is not), and one row per NAMES relationship, with the words as written.
    $fileIndex = [Collections.Generic.Dictionary[string, int]]::new([StringComparer]::Ordinal)
    for ($i = 0; $i -lt $files.rows.Count; $i++) { $fileIndex[[string]$files.rows[$i][0]] = $i }
    $namedPathIndex = [Collections.Generic.Dictionary[string, int]]::new([StringComparer]::Ordinal)
    $namedPaths = New-Table @('path', 'inTree', 'file', 'leftIn')
    foreach ($r in $q.namedPaths) {
        $namedPathIndex[[string]$r.path] = $namedPaths.rows.Count
        $namedPaths.rows.Add(@([string]$r.path, [bool]$r.inTree, $(if ($null -ne $r.file) { $fileIndex[[string]$r.file] } else { $null }), $(if ($null -ne $r.leftIn) { $commitIndex[[string]$r.leftIn] } else { $null })))
    }
    $names = New-Table @('revision', 'namedPath', 'written')
    foreach ($r in $q.names) { $names.rows.Add(@($revisionIndex[[string]$r.revision], $namedPathIndex[[string]$r.path], [string]$r.written)) }

    # Instruction files: those that appear in any brief of the store, with the rules found in each.
    $present = @($q.briefs | ForEach-Object { @($_.blobs) } | Where-Object { -not ([string]$_).EndsWith('@missing', [StringComparison]::Ordinal) } | ForEach-Object { ([string]$_).Substring(0, ([string]$_).LastIndexOf('@')) } | Sort-Object -Unique -CaseSensitive -Culture '')
    $instructionFiles = [Collections.Generic.List[object]]::new()
    foreach ($path in $InstructionLabels.Keys) {
        if ($present -notcontains $path) { continue }
        $counts = @($q.perFile | Where-Object { [string]$_.path -ceq $path })
        $instructionFiles.Add([ordered]@{ path = $path; label = $InstructionLabels[$path]
                                         rules = $(if ($counts.Count) { [int]$counts[0].rules } else { 0 }); rulesInTree = $(if ($counts.Count) { [int]$counts[0].rulesInTree } else { 0 }) })
    }

    # Findings: words from the cards file, every number and date from the named query.
    $findings = [Collections.Generic.List[object]]::new()
    foreach ($card in @($cards.findings)) {
        $queryPath = Join-Path $Repository ([string]$card.query)
        $text = [IO.File]::ReadAllText($queryPath, $utf8)
        $statementCount = @([regex]::Matches(($text -split "`r?`n" | Where-Object { $_ -notmatch '^\s*//' }) -join "`n", ';\s*(\n|$)')).Count
        $statement = if ($card.PSObject.Properties['statement']) { [int]$card.statement } else { 0 }
        $rows = (Invoke-Script -Store $store -Text $text -Statements $statementCount)[$statement]
        # A query with one row per quoted phrase: the card names its row by the values of some of its columns.
        $rowKey = [ordered]@{}
        if ($card.PSObject.Properties['row']) {
            foreach ($p in $card.row.PSObject.Properties) { $rowKey[$p.Name] = [string]$p.Value }
            $rows = @(@($rows) | Where-Object { $r = $_; @($rowKey.Keys | Where-Object { -not $r.PSObject.Properties[$_] -or [string]$r.$_ -cne $rowKey[$_] }).Count -eq 0 })
        }
        if (@($rows).Count -ne 1) { throw "Finding '$($card.title)': $($card.query) statement $statement returned $(@($rows).Count) rows$(if ($rowKey.Count) { ' that match its row' }), not 1." }
        $row = @($rows)[0]
        $values = [ordered]@{}
        $line = [regex]::Replace([string]$card.line, '\{([A-Za-z0-9_]+)\}', {
            param($m)
            $key = $m.Groups[1].Value
            if (-not $row.PSObject.Properties[$key]) { throw "Finding '$($card.title)': the query returns no column '$key'." }
            $values[$key] = $row.$key
            return (Format-Value $row.$key)
        })
        if (-not $revisionIndex.ContainsKey([string]$card.revision)) { throw "Finding '$($card.title)': no revision $($card.revision)." }
        $finding = [ordered]@{ title = [string]$card.title; line = $line; revision = [string]$card.revision; revisionIndex = $revisionIndex[[string]$card.revision]
                               query = [string]$card.query; statement = $statement; values = $values }
        # A finding about two texts at once names the second revision: the panel counts the commits made under both.
        if ($card.PSObject.Properties['with']) {
            if (-not $revisionIndex.ContainsKey([string]$card.with)) { throw "Finding '$($card.title)': no revision $($card.with)." }
            $finding.with = [string]$card.with; $finding.withIndex = $revisionIndex[[string]$card.with]
        }
        # A finding about quoted words: the row it was read from, the revisions that carry the words (from the
        # query's carriedBy, newest first), and what the tree has, read outside the graph with git and given as
        # words with the commands beside them. The store holds no file contents, so that part is not a query.
        if ($rowKey.Count) { $finding.row = $rowKey }
        if ($row.PSObject.Properties['carriedBy']) {
            $carried = @($row.carriedBy | ForEach-Object { [string]$_ })
            foreach ($id in $carried) { if (-not $revisionIndex.ContainsKey($id)) { throw "Finding '$($card.title)': no revision $id." } }
            # Query 22 has no phrase: the words are what the rule writes for the path the graph found.
            if ($row.PSObject.Properties['phrase']) { $finding.phrase = [string]$row.phrase }
            elseif ($row.PSObject.Properties['written'] -and $row.PSObject.Properties['path']) { $finding.phrase = [string]$row.written; $finding.path = [string]$row.path }
            else { throw "Finding '$($card.title)': the query's row has carriedBy and neither phrase nor written and path." }
            $finding.carriers = @($carried | ForEach-Object { $revisionIndex[$_] })
            if ($finding.carriers[0] -ne $finding.revisionIndex) { throw "Finding '$($card.title)': its revision is not the newest that carries the words." }
        }
        if ($card.PSObject.Properties['tree']) {
            $finding.tree = [ordered]@{ says = [string]$card.tree.says; read = @($card.tree.read | ForEach-Object { [ordered]@{ command = [string]$_.command; output = [string]$_.output } }) }
        }
        $findings.Add($finding)
    }

    $labels = [ordered]@{}; foreach ($r in $q.labels) { $labels[[string]$r.label] = [int]$r.count }
    $types = [ordered]@{}; foreach ($r in $q.types) { $types[[string]$r.type] = [int]$r.count }
    $nodes = [int](($labels.Values | Measure-Object -Sum).Sum); $relationships = [int](($types.Values | Measure-Object -Sum).Sum)
    $data = [ordered]@{
        meta = [ordered]@{
            kind = 'outside'; name = $n; store = "demo/outside/$n.rl"; repository = [string]$g.repository; licence = [string]$g.licence
            builtFrom = [string]$g.builtFrom; builtFromAt = [string]$g.builtFromAt; scope = [string]$g.scope; since = $g.since
            commitsInHistory = [int]$g.commitsInHistory; commitsHeld = [int]$g.commitsHeld; commitsInScope = [int]$g.commitsInScope
            derived = [string]$g.derived; schema = [int]$g.schema
            instructionFiles = $instructionFiles; bands = $bands
            counts = [ordered]@{ nodesByLabel = $labels; relationshipsByType = $types; nodes = $nodes; relationships = $relationships; entries = $nodes + $relationships }
            findings = $findings
            generatedBy = $generatedBy
            about = 'Tables are {columns, rows}; a number in a column named after another table is a row index in that table. The outside schema holds no TOUCHED: commits.files lists the files whose LAST_CHANGED_BY is that commit (status is one L per file), and files.lastChangedBy is the same link from the file. files.band is an index into meta.bands. decisions.head is the HEAD revision, or, when decisions.inTree is false, the rule''s last revision (the store has no HEAD for it). namedPaths holds the NamedPath nodes: file is the File a path IS_FILE (in the tree), leftIn the commit it LEFT_IN (not in the tree). names holds the NAMES relationships, with the words as written. records, tracks and tasks are empty.'
            queries = $queries
            queryFiles = $queryFiles
        }
        areas = $areas; commits = $commits; files = $files; briefs = $briefs; decisions = $decisions; revisions = $revisions
        namedPaths = $namedPaths; names = $names
        records = (New-Table @('path', 'kind', 'date', 'cites')); tracks = (New-Table @('id', 'name')); tasks = (New-Table @('id', 'title', 'status', 'phase', 'track', 'dependsOn', 'evidence'))
    }
    Write-Data "outside-$n.json" $data
    $datasets.Add([ordered]@{ name = $n; file = "outside-$n.json"; kind = 'outside'; repository = [string]$g.repository; licence = [string]$g.licence; scope = [string]$g.scope
                              description = [string]$cards.description })
}
# With -Name only the named datasets were read, so the list would be short: it is left as it is. Run without -Name
# after changing a description or adding a store.
if ($Name) { Write-Host 'datasets.json left as it is, because -Name was given.' }
else {
    Write-Data 'datasets.json' ([ordered]@{
        meta = [ordered]@{ generatedBy = $generatedBy; about = 'The datasets the explorer can open, this repository''s own build first. file is relative to docs/explore/data.' }
        datasets = $datasets
    })
}
