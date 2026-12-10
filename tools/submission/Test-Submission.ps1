<#
.SYNOPSIS
Checks that the numbers in the judge-facing documents come out of the committed Relate stores (the recorded
loop, this repository's build, and the three outside repositories), that their links resolve, and that the
reuse disclosure names every package the code references.

.DESCRIPTION
1. Reads facts from demo/constellate-loop.rl and demo/constellate-build.rl with the pinned relate binary,
   always with --read-only, and fails if either file's SHA-256 changes while it runs.
2. Requires each document to state those facts with the numbers the stores return. A number that drifts
   from the store makes its sentence disappear from the expected text, and the check fails.
3. Resolves every relative link in the documents to a file in the checkout. With -Online it also requests
   every external address. Hosts that refuse automated requests are listed as not checked.
4. Requires docs/reuse.md to name every NuGet package referenced under src, tests and fixture.
With -Final, placeholders that must be gone at submission (the video link) also fail.
Needs PowerShell 7. Exits 1 when any check fails.
#>
[CmdletBinding()]
param(
    [switch]$Online,
    [switch]$Final
)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$inv = [Globalization.CultureInfo]::InvariantCulture
$results = [Collections.Generic.List[object]]::new()
function Add-Result([string]$Group, [string]$Name, [bool]$Ok, [string]$Detail = '') {
    $results.Add([pscustomobject]@{ Group = $Group; Check = $Name; Result = $(if ($Ok) { 'pass' } else { 'FAIL' }); Detail = $Detail })
}
function Format-Count($n) { ([long]$n).ToString('N0', $inv) }

# --- The relate binary ---------------------------------------------------------------------------
$relate = $env:CONSTELLATE_RELATE_BINARY
if (-not $relate -or -not (Test-Path -LiteralPath $relate)) {
    $relate = & pwsh -NoProfile -File (Join-Path $root 'tools/relate/Get-Relate.ps1') | Select-Object -Last 1
}
if (-not $relate -or -not (Test-Path -LiteralPath $relate)) { throw 'Relate binary not found. Run tools/relate/Get-Relate.ps1.' }

$loop = Join-Path $root 'demo/constellate-loop.rl'
$build = Join-Path $root 'demo/constellate-build.rl'
$hashBefore = @{ loop = (Get-FileHash -LiteralPath $loop -Algorithm SHA256).Hash; build = (Get-FileHash -LiteralPath $build -Algorithm SHA256).Hash }
$outside = [ordered]@{}
foreach ($name in 'relate', 'goose', 'browser-use') {
    $outside[$name] = Join-Path $root "demo/outside/$name.rl"
    $hashBefore[$name] = (Get-FileHash -LiteralPath $outside[$name] -Algorithm SHA256).Hash
}

# Runs one or more statements and returns one array of rows per statement.
function Invoke-Store([string]$Store, [string]$Cypher) {
    # Relate 1.0.1 on Windows sometimes prints its answer and then does not exit. Give it a minute, and
    # accept an answer that is complete: one JSON line per statement.
    $info = [Diagnostics.ProcessStartInfo]::new($relate)
    foreach ($argument in 'query', '-d', $Store, '--read-only', '--json') { $info.ArgumentList.Add($argument) }
    $info.RedirectStandardInput = $true; $info.RedirectStandardOutput = $true; $info.RedirectStandardError = $true
    $info.UseShellExecute = $false
    $process = [Diagnostics.Process]::Start($info)
    $stdout = $process.StandardOutput.ReadToEndAsync(); $stderr = $process.StandardError.ReadToEndAsync()
    $process.StandardInput.Write($Cypher); $process.StandardInput.Close()
    $exited = $process.WaitForExit(60000)
    if (-not $exited) { $process.Kill($true); [void]$process.WaitForExit(5000) }
    [void]$stdout.Wait(5000)
    $lines = @(($stdout.IsCompleted ? $stdout.Result : '') -split "`r?`n" | Where-Object { $_ -and $_.TrimStart().StartsWith('{') })
    $statements = @($Cypher -split "`r?`n" | Where-Object { $_ -notmatch '^\s*//' }) -join "`n"
    $expected = @($statements -split ';' | Where-Object { $_.Trim() }).Count
    if ($exited -and $process.ExitCode -ne 0) { throw "relate exited $($process.ExitCode) on $Store`: $($stderr.IsCompleted ? $stderr.Result : '')" }
    if ($lines.Count -lt $expected) { throw "relate returned $($lines.Count) of $expected answers on $Store$(if (-not $exited) { ' and did not exit within a minute' })." }
    $sets = @($lines | ForEach-Object { , @(($_ | ConvertFrom-Json).data) })
    return , $sets
}
function Get-Scalar([string]$Store, [string]$Cypher) { (Invoke-Store $Store $Cypher)[0][0].n }
function Get-QueryFile([string]$Relative) { Get-Content -LiteralPath (Join-Path $root $Relative) -Raw }

# --- Facts from the loop store -------------------------------------------------------------------
$f = [ordered]@{}
$f.loopNodes = Get-Scalar $loop 'MATCH (n) RETURN count(n) AS n'
$f.loopRels = Get-Scalar $loop 'MATCH ()-[r]->() RETURN count(r) AS n'
$f.loopEvents = Get-Scalar $loop 'MATCH (n:SceneEvent) RETURN count(n) AS n'
$f.loopBytes = (Get-Item -LiteralPath $loop).Length
$f.loopKb = [int][math]::Round($f.loopBytes / 1000)
$stale = (Invoke-Store $loop (Get-QueryFile 'demo/queries/01-stale-work.cypher'))[0]
$words = (Invoke-Store $loop (Get-QueryFile 'demo/queries/02-path-to-your-words.cypher'))[0]
$proof = (Invoke-Store $loop (Get-QueryFile 'demo/queries/03-full-proof.cypher'))[0]
$sentence = 'The importer must save each row and its checkpoint together.'
Add-Result 'loop store' '01-stale-work returns the Importer and the Proposer' ((@($stale).Count -eq 2) -and ((@($stale.session) -join ',') -ceq 'Importer,Proposer')) "rows: $(@($stale).Count)"
Add-Result 'loop store' '02-path-to-your-words ends in the approved sentence' ((@($words).Count -eq 1) -and ($words[0].words -ceq $sentence) -and ($words[0].rows -eq 24)) "rows: $(@($words).Count)"
$hops = ([regex]::Matches(((Get-QueryFile 'demo/queries/02-path-to-your-words.cypher') -replace '(?m)^\s*//.*$', ''), '-\[:')).Count
Add-Result 'loop store' 'the path query walks five relationships, the five hops the README names' (($hops -eq 5) -and ((Get-Content -LiteralPath (Join-Path $root 'README.md') -Raw).Contains('five hops: check, file, session, delivery, rule, sentence'))) "relationships: $hops"
Add-Result 'loop store' '03-full-proof: 23 rows before, 24 after, the sentence' ((@($proof).Count -eq 1) -and ($proof[0].rowsBefore -eq 23) -and ($proof[0].rowsAfter -eq 24) -and ($proof[0].approvedInstruction -ceq $sentence)) "rows: $(@($proof).Count)"
$log = (Invoke-Store $loop (Get-QueryFile 'demo/queries/04-what-the-event-log-recorded.cypher'))[0]
Add-Result 'loop store' '04-what-the-event-log-recorded: 8 entries reach a rule, and the approval answers the Proposer' ((@($log).Count -eq 8) -and ((@($log | Where-Object { $_.recorded -ceq 'LedgerApproval' } | ForEach-Object { $_.who }) -join ',') -ceq 'answers the proposal of the Proposer')) "rows: $(@($log).Count)"
$alone = (Invoke-Store $loop 'MATCH (n) WHERE NOT (n)--() RETURN labels(n)[0] AS label ORDER BY label')[0]
$f.loopUnlinked = @($alone).Count
Add-Result 'loop store' 'the only node without a relationship is the schema version marker' (($f.loopUnlinked -eq 1) -and ($alone[0].label -ceq 'ConstellateSchema')) "without a relationship: $(@($alone | ForEach-Object { $_.label }) -join ', ')"
$f.loopEventsLinked = Get-Scalar $loop 'MATCH (e:SceneEvent)-[:RECORDS]->() RETURN count(DISTINCT e) AS n'
Add-Result 'loop store' 'every event-log entry is linked by RECORDS to a node' ($f.loopEventsLinked -eq $f.loopEvents) "$($f.loopEventsLinked) of $($f.loopEvents)"

# --- Facts from the build store ------------------------------------------------------------------
$f.buildNodes = Get-Scalar $build 'MATCH (n) RETURN count(n) AS n'
$f.buildRels = Get-Scalar $build 'MATCH ()-[r]->() RETURN count(r) AS n'
$f.buildEntries = $f.buildNodes + $f.buildRels
foreach ($label in 'Commit', 'File', 'Decision', 'Revision', 'Record', 'Task') {
    $f["build$label"] = Get-Scalar $build "MATCH (n:$label) RETURN count(n) AS n"
}
$f.builtFrom = ((Invoke-Store $build 'MATCH (b:BuildGraph) RETURN b.builtFrom AS n')[0][0].n).Substring(0, 7)
$totals = (Invoke-Store $build (Get-QueryFile 'demo/build-queries/01b-work-under-a-replaced-rule-totals.cypher'))[0][0]
$f.staleFiles = $totals.filesInTree
$f.staleCode = $totals.codeAndTestFiles
$areas = (Invoke-Store $build (Get-QueryFile 'demo/build-queries/01-work-under-a-replaced-rule.cypher'))[0]
$f.staleRecorder = ($areas | Where-Object { $_.area -match 'Constellate\.Recorder\.Ahp' } | Measure-Object -Property files -Sum).Sum
$f.staleRecorderSrc = [int](($areas | Where-Object { $_.area -eq 'src/Constellate.Recorder.Ahp' }).files)
$f.staleRecorderTests = [int](($areas | Where-Object { $_.area -eq 'tests/Constellate.Recorder.Ahp.Tests' }).files)
Add-Result 'build store' 'the Copilot route''s recorder is the largest area of stale code' ($f.staleRecorderSrc -gt (($areas | Where-Object { $_.area -ne 'src/Constellate.Recorder.Ahp' } | Measure-Object -Property files -Maximum).Maximum)) "$($f.staleRecorderSrc) files, $($f.staleRecorderTests) in its tests"
$days = (Invoke-Store $build (Get-QueryFile 'demo/build-queries/04-commits-that-touched-no-code.cypher'))[0]
$f.docsOnly = ($days | Measure-Object -Property docsOnly -Sum).Sum
$share = (Invoke-Store $build (Get-QueryFile 'demo/build-queries/05-share-under-a-rule.cypher'))[0]
$before = $share | Where-Object { -not $_.madeUnderIt }
$under = $share | Where-Object { $_.madeUnderIt }
$f.leanBefore = $before.commits
$f.leanUnder = $under.commits
$f.leanBeforePct = [int][math]::Round(100.0 * $before.docsOnly / $before.commits)
$f.leanUnderPct = [int][math]::Round(100.0 * $under.docsOnly / $under.commits)
Add-Result 'build store' 'entries are within the 20,000 limit' ($f.buildEntries -le 20000) "$(Format-Count $f.buildEntries) entries"
Add-Result 'build store' 'per-day commits add up to the commit count' ((($days | Measure-Object -Property commits -Sum).Sum) -eq $f.buildCommit) ''
Add-Result 'build store' 'commits before and under the lean rule add up' (($f.leanBefore + $f.leanUnder) -eq $f.buildCommit) ''

# --- Facts from the outside stores ---------------------------------------------------------------
foreach ($pair in @(@('relate', 'oRelate'), @('goose', 'oGoose'), @('browser-use', 'oBrowserUse'))) {
    $store = $outside[$pair[0]]
    $f["$($pair[1])Entries"] = (Get-Scalar $store 'MATCH (n) RETURN count(n) AS n') + (Get-Scalar $store 'MATCH ()-[r]->() RETURN count(r) AS n')
    Add-Result 'outside stores' "$($pair[0]) is within the 20,000 limit" ($f["$($pair[1])Entries"] -le 20000) "$(Format-Count $f["$($pair[1])Entries"]) entries"
}
$f.oRelateCommits = Get-Scalar $outside.relate 'MATCH (n:Commit) RETURN count(n) AS n'
$f.oRelateRules = Get-Scalar $outside.relate 'MATCH (n:Decision) RETURN count(n) AS n'
$f.oRelateRevisions = Get-Scalar $outside.relate 'MATCH (n:Revision) RETURN count(n) AS n'
$rewritten = (Invoke-Store $outside.relate (Get-QueryFile 'demo/outside-queries/01-most-rewritten-rules.cypher'))[0][0]
$f.oRelateTopRule = [string]$rewritten.rule
$f.oRelateTopRevisions = $rewritten.revisions
Add-Result 'outside stores' 'the most rewritten rule of relate changed between 6 and 30 November 2026' (($rewritten.dates[0] -ceq '2026-11-06') -and ($rewritten.dates[-1] -ceq '2026-11-30')) "$($rewritten.dates[0]) to $($rewritten.dates[-1])"
$toolchain = (Invoke-Store $outside.relate (Get-QueryFile 'demo/outside-queries/10-relate-toolchain.cypher'))[0][0]
$f.oRelateRust = $toolchain.rustFiles
$f.oRelateRustTree = $toolchain.rustFilesInTree
$f.oRelateStale = $toolchain.files
$keyring = (Invoke-Store $outside.goose (Get-QueryFile 'demo/outside-queries/11-goose-two-harnesses.cypher'))[0][0]
$f.oGooseBoth = $keyring.commitsMadeUnderBoth
$rewrite = (Invoke-Store $outside['browser-use'] (Get-QueryFile 'demo/outside-queries/12-browser-use-before-1.0.cypher'))[0][0]
$f.oBrowserUseFiles = $rewrite.files
$f.oBrowserUseTree = $rewrite.filesInTree
$f.oBrowserUseSameDay = $rewrite.filesBySameDayCommits

# Words that name what the tree does not have: how long each quoted phrase has stood (queries 20 and 21). The tree's
# part is read with git outside the graph and is not checked here; the words' part is, row by row.
$wordsQueries = [ordered]@{ relate = 'demo/outside-queries/20-relate-words-the-tree-does-not-have.cypher'; goose = 'demo/outside-queries/21-goose-words-the-tree-does-not-have.cypher' }
$wordsRows = @{}
foreach ($name in $wordsQueries.Keys) { $wordsRows[$name] = @((Invoke-Store $outside[$name] (Get-QueryFile $wordsQueries[$name]))[0]) }
function Get-WordsRow([string]$Store, [string]$Phrase, [string]$Rule) {
    $rows = @($wordsRows[$Store] | Where-Object { $_.phrase -ceq $Phrase -and (-not $Rule -or $_.rule -ceq $Rule) })
    $what = if ($Rule) { "'$Phrase' in '$Rule'" } else { "'$Phrase'" }
    Add-Result 'outside stores' "$Store words: one row for $what" ($rows.Count -eq 1) "rows: $($rows.Count)"
    $r = $rows[0]
    $carriers = @($r.carriedBy)
    Add-Result 'outside stores' "$Store words: the path back from the current words lists every revision that carries `"$Phrase`", down to the first" (($carriers.Count -eq $r.revisionsCarryingIt) -and $carriers[-1].EndsWith("#$($r.firstRevision)") -and ($r.revisionsCarryingIt -le $r.revisionsOfTheRule)) "$($carriers[0]) to $($carriers[-1])"
    return $r
}
Add-Result 'outside stores' 'relate words: query 20 returns five rows, one per phrase and rule' ($wordsRows.relate.Count -eq 5) "rows: $($wordsRows.relate.Count)"
Add-Result 'outside stores' 'goose words: query 21 returns two rows, one per phrase and rule' ($wordsRows.goose.Count -eq 2) "rows: $($wordsRows.goose.Count)"
$lab = Get-WordsRow 'relate' '`lab fs-to-graph`'
$previewMerge = Get-WordsRow 'relate' 'relate-core/src/preview.rs' 'Merge bar and review-loop bounds'
$previewCypher = Get-WordsRow 'relate' 'relate-core/src/preview.rs' 'Cypher dialect'
$crates = Get-WordsRow 'relate' "8 light crates' unit suites"
$parser = Get-WordsRow 'relate' '(`RELATE_PARSER=planner-ir`)'
$jobs = Get-WordsRow 'goose' '`cargo test --jobs 2`'
$lint = Get-WordsRow 'goose' 'lint:check` - ESLint + Prettier'
foreach ($r in $jobs, $lint) { Add-Result 'outside stores' "goose words: every commit made while `"$($r.phrase)`" stood is in the store's scope" ($r.inScope -eq $r.commitsWhileItStood) "$($r.inScope) of $($r.commitsWhileItStood)" }
$f.oRelateFirstCommit = [string]$lab.sinceCommit
$f.oRelateLabSince = [string]$lab.since; $f.oRelateLabCarrying = $lab.revisionsCarryingIt; $f.oRelateLabOfRule = $lab.revisionsOfTheRule; $f.oRelateLabCommits = $lab.commitsWhileItStood
$f.oRelatePreviewMergeCarrying = $previewMerge.revisionsCarryingIt; $f.oRelatePreviewMergeOfRule = $previewMerge.revisionsOfTheRule
$f.oRelatePreviewCypherCarrying = $previewCypher.revisionsCarryingIt; $f.oRelatePreviewCypherOfRule = $previewCypher.revisionsOfTheRule
$f.oRelatePreviewSince = [string]$previewMerge.since; $f.oRelatePreviewCommits = $previewMerge.commitsWhileItStood
Add-Result 'outside stores' 'relate words: the preview path has stood as long in both rules' (($previewMerge.since -ceq $previewCypher.since) -and ($previewMerge.commitsWhileItStood -eq $previewCypher.commitsWhileItStood)) "$($previewMerge.since), $($previewMerge.commitsWhileItStood); $($previewCypher.since), $($previewCypher.commitsWhileItStood)"
$f.oRelateCratesSince = [string]$crates.since; $f.oRelateCratesCommit = [string]$crates.sinceCommit; $f.oRelateCratesFirst = $crates.firstRevision
$f.oRelateCratesCarrying = $crates.revisionsCarryingIt; $f.oRelateCratesOfRule = $crates.revisionsOfTheRule; $f.oRelateCratesCommits = $crates.commitsWhileItStood
$f.oRelateParserSince = [string]$parser.since; $f.oRelateParserCarrying = $parser.revisionsCarryingIt; $f.oRelateParserOfRule = $parser.revisionsOfTheRule; $f.oRelateParserCommits = $parser.commitsWhileItStood
foreach ($pair in @(@($jobs, 'oGooseJobs'), @($lint, 'oGooseLint'))) {
    $r = $pair[0]; $k = $pair[1]
    $f["${k}Since"] = [string]$r.since; $f["${k}Commit"] = [string]$r.sinceCommit; $f["${k}Carrying"] = $r.revisionsCarryingIt; $f["${k}OfRule"] = $r.revisionsOfTheRule; $f["${k}Commits"] = $r.commitsWhileItStood
}
# Paths the tree no longer has (query 22), found with no phrase given: one path in two rules of relate, and no row
# on the other two stores. The README's block for relate is checked by tools/buildgraph/Test-OutsideGraph.ps1.
$pathRows = @{}
foreach ($name in $outside.Keys) { $pathRows[$name] = @((Invoke-Store $outside[$name] (Get-QueryFile 'demo/outside-queries/22-paths-the-tree-no-longer-has.cypher'))[0]) }
$pathsNamed = @($pathRows.relate | ForEach-Object { [string]$_.written } | Sort-Object -Unique)
Add-Result 'outside stores' 'relate paths: query 22, given no phrase, returns two rows, the same path in two rules' (($pathRows.relate.Count -eq 2) -and ($pathsNamed.Count -eq 1)) "rows: $($pathRows.relate.Count); written: $($pathsNamed -join ', ')"
Add-Result 'outside stores' 'goose and browser-use paths: query 22 returns no row' (($pathRows.goose.Count -eq 0) -and ($pathRows['browser-use'].Count -eq 0)) "rows: $($pathRows.goose.Count) and $($pathRows['browser-use'].Count)"
if ($pathRows.relate.Count -gt 0) {
    $gone = $pathRows.relate[0]
    $f.oRelatePathWritten = [string]$gone.written; $f.oRelatePathAfter = $gone.commitsAfterItLeft; $f.oRelatePathCommits = $gone.commitsWhileItStood
    Add-Result 'outside stores' 'relate paths: the path left the tree on 2 December 2026, and both rules give the same counts' (@($pathRows.relate | Where-Object { $_.leftOn -cne '2026-12-02' -or $_.commitsAfterItLeft -ne $gone.commitsAfterItLeft -or $_.commitsWhileItStood -ne $gone.commitsWhileItStood }).Count -eq 0) "$($gone.leftOn), $($gone.commitsAfterItLeft) of $($gone.commitsWhileItStood)"
    Add-Result 'outside stores' 'relate paths: no more commits after the path left than while the rule named it' ($gone.commitsAfterItLeft -le $gone.commitsWhileItStood) "$($gone.commitsAfterItLeft) of $($gone.commitsWhileItStood)"
}
# The README's two output blocks are the queries' answers, row by row.
$outsideReadme = Get-Content -LiteralPath (Join-Path $root 'demo/outside/README.md') -Raw
foreach ($name in $wordsQueries.Keys) {
    $file = [regex]::Escape($wordsQueries[$name])
    $block = [regex]::Match($outsideReadme, "Query: ``$file`` on ``$name\.rl``\. Output, one row per\s+phrase and rule:\s*``````json\r?\n(.+?)\r?\n``````", 'Singleline')
    $shown = if ($block.Success) { @($block.Groups[1].Value -split "`r?`n" | ForEach-Object { ($_ | ConvertFrom-Json -DateKind String) | ConvertTo-Json -Compress -Depth 5 }) } else { @() }
    $stored = @($wordsRows[$name] | ForEach-Object { $_ | ConvertTo-Json -Compress -Depth 5 })
    Add-Result 'outside stores' "demo/outside/README.md shows the output of $($wordsQueries[$name]) as the store returns it" ($block.Success -and (($shown -join "`n") -ceq ($stored -join "`n"))) "$($shown.Count) rows shown, $($stored.Count) returned"
}

# --- The explorer's data files come from the same stores -----------------------------------------
$data = Get-Content -LiteralPath (Join-Path $root 'docs/explore/data/build.json') -Raw | ConvertFrom-Json
Add-Result 'explorer data' 'build.json was exported from the committed build store' ($data.meta.builtFrom.StartsWith($f.builtFrom)) "builtFrom $($data.meta.builtFrom)"
foreach ($pair in @(@('commits', 'buildCommit'), @('files', 'buildFile'), @('decisions', 'buildDecision'), @('revisions', 'buildRevision'), @('records', 'buildRecord'), @('tasks', 'buildTask'))) {
    $n = @($data.($pair[0]).rows).Count
    Add-Result 'explorer data' "build.json $($pair[0]) match the store" ($n -eq $f[$pair[1]]) "$n in the file, $($f[$pair[1]]) in the store"
}

# --- The documents state the stores' numbers -----------------------------------------------------
$N = @{}; foreach ($k in $f.Keys) { if ($f[$k] -is [string]) { $N[$k] = $f[$k] } else { $N[$k] = Format-Count $f[$k] } }
$claims = @(
    @('README.md', "The shipped store has $($N.loopNodes) nodes and $($N.loopRels) relationships"),
    @('README.md', "$($N.loopEvents) of the nodes are recorded event-log entries"),
    @('README.md', "One of the $($N.loopNodes) nodes has no relationship: the schema version marker"),
    @('README.md', "Each of the $($N.loopEvents) entries, kept as JSON, is linked by ``RECORDS`` to the node it recorded"),
    @('README.md', "The file is $($N.loopKb) KB"),
    @('README.md', 'reports 23 rows before the approved rule, 24 rows after'),
    @('README.md', "Those words have stood since the first commit, through $($N.oRelateLabCommits) commits"),
    @('README.md', "names 9 ($($N.oRelateCratesCommits) commits)"),
    @('README.md', "those words have stood through $($N.oGooseJobsCommits) commits"),
    @('README.md', 'this returns two rows'),
    @('README.md', "$($N.buildCommit) commits, $($N.buildFile) files, $($N.buildDecision) rules with $($N.buildRevision) revisions"),
    @('README.md', "$($N.buildRecord) review records and $($N.buildTask) tasks"),
    @('README.md', "That is $($N.buildNodes) nodes and $($N.buildRels) relationships"),
    @('README.md', "$($N.staleFiles) files were changed only while the brief still said Copilot"),
    @('README.md', "$($N.staleCode) of them are code and test files"),
    @('README.md', "The largest area is the recorder for the Copilot route (VS Code's agent host), $($N.staleRecorderSrc) files, with $($N.staleRecorderTests) more in its tests"),
    @('README.md', "$($N.docsOnly) of the $($N.buildCommit) commits changed only documentation"),
    @('README.md', "Of the $($N.leanUnder) commits made while it stood, $($N.leanUnderPct)% changed only documentation; of the $($N.leanBefore) before it, $($N.leanBeforePct)%"),
    @('README.md', "The build store has $($N.buildEntries)"),
    @('README.md', "all $($N.oRelateCommits) commits; $($N.oRelateRules) rules with $($N.oRelateRevisions) revisions of their words ($($N.oRelateEntries) entries)"),
    @('README.md', "$($N.oRelateRust) of the $($N.oRelateRustTree) Rust files in the tree"),
    @('README.md', "among $($N.oRelateStale) files of every kind"),
    @('README.md', "two rules of ``AGENTS.md`` name ``$($N.oRelatePathWritten)``, a file that left the tree on 2 December 2026, and $($N.oRelatePathAfter) commits were made after that while the rules still named it"),
    @('README.md', "the rule `"Merge bar and review-loop bounds`" has $($N.oRelatePreviewMergeOfRule) revisions"),
    @('docs/submission.md', "name ``relate-core/src/preview.rs``, a file that is gone from the tree since 2 December 2026. $($N.oRelatePathAfter) commits were made after that while the rules still named it"),
    @('demo/outside/README.md', "$($N.oRelatePathAfter) of the $($N.oRelatePathCommits) commits made while each rule named it were made after the file had left the tree"),
    @('README.md', "`"$($N.oRelateTopRule)`" has had $($N.oRelateTopRevisions) revisions between 6 and 30 November 2026"),
    @('README.md', "commits since 1 September 2025 ($($N.oGooseEntries) entries)"),
    @('README.md', "$($N.oGooseBoth) commits were made while both texts stood"),
    @('README.md', "commits since 1 September 2025 ($($N.oBrowserUseEntries) entries)"),
    @('README.md', "$($N.oBrowserUseFiles) of the $($N.oBrowserUseTree) files in the tree were last changed while the old description stood, $($N.oBrowserUseSameDay) of them by the rewrite's own commits"),
    @('demo/outside/README.md', "`"``lab fs-to-graph```" has stood since $($N.oRelateLabSince) (``$($N.oRelateFirstCommit)``, the first commit), in $($N.oRelateLabCarrying) of the rule's $($N.oRelateLabOfRule) revisions; $($N.oRelateLabCommits) commits were made while it stood."),
    @('demo/outside/README.md', "`"relate-core/src/preview.rs`" has stood since $($N.oRelatePreviewSince) (``$($N.oRelateFirstCommit)``) in both rules: in $($N.oRelatePreviewMergeCarrying) of the $($N.oRelatePreviewMergeOfRule) revisions of `"Merge bar and review-loop bounds`" and in $($N.oRelatePreviewCypherCarrying) of the $($N.oRelatePreviewCypherOfRule) revisions of `"Cypher dialect`". $($N.oRelatePreviewCommits) commits were made while it stood in each."),
    @('demo/outside/README.md', "`"8 light crates' unit suites`" has stood since $($N.oRelateCratesSince) (``$($N.oRelateCratesCommit)``), revision $($N.oRelateCratesFirst) of the rule, in $($N.oRelateCratesCarrying) of its $($N.oRelateCratesOfRule) revisions; $($N.oRelateCratesCommits) commits were made while it stood."),
    @('demo/outside/README.md', "`"(``RELATE_PARSER=planner-ir``)`" has stood since $($N.oRelateParserSince) (``$($N.oRelateFirstCommit)``), in $($N.oRelateParserCarrying) of the rule's $($N.oRelateParserOfRule) revisions; $($N.oRelateParserCommits) commits were made while it stood."),
    @('demo/outside/README.md', "`"``cargo test --jobs 2```" has stood since $($N.oGooseJobsSince) (``$($N.oGooseJobsCommit)``), in $($N.oGooseJobsCarrying) of the rule's $($N.oGooseJobsOfRule) revisions; $($N.oGooseJobsCommits) commits were made while it stood, all of them on or after 1 September 2025"),
    @('demo/outside/README.md', "`"lint:check`` - ESLint + Prettier`" has stood since $($N.oGooseLintSince) (``$($N.oGooseLintCommit)``), in $($N.oGooseLintCarrying) of the rule's $($N.oGooseLintOfRule) revisions; $($N.oGooseLintCommits) commits were made while it stood, all held in this store."),
    @('demo/README.md', "$($N.loopNodes) nodes and $($N.loopRels) relationships"),
    @('demo/README.md', "Each of the $($N.loopEvents) log entries is linked by ``RECORDS`` to the one node it recorded"),
    @('demo/README.md', "The file is $($N.loopBytes) bytes"),
    @('docs/submission.md', "($($N.loopNodes) nodes, $($N.loopRels) relationships)"),
    @('docs/submission.md', "($($N.buildNodes) nodes, $($N.buildRels) relationships)"),
    @('docs/submission.md', "$($N.staleFiles) files were changed only before"),
    @('docs/submission.md', "$($N.oRelateStale) files were last changed while the old words stood, $($N.oRelateRust) of them among the $($N.oRelateRustTree) Rust"),
    @('docs/submission.md', "$($N.oGooseBoth) commits were made while both texts stood"),
    @('docs/submission.md', "$($N.oRelateLabCommits) commits were made while those words stood"),
    @('docs/submission.md', "$($N.staleCode) of them are code and tests"),
    @('docs/submission.md', "$($N.docsOnly) of $($N.buildCommit) commits changed only documentation"),
    @('docs/submission.md', "from $($N.leanBeforePct)% to $($N.leanUnderPct)%"),
    @('tools/buildgraph/README.md', "Total: $($N.buildEntries) entries"),
    @('tools/buildgraph/README.md', "**$($N.buildNodes)** | **Relationships** | **$($N.buildRels)**")
)
$texts = @{}
foreach ($claim in $claims) {
    $path = $claim[0]
    if (-not $texts.ContainsKey($path)) { $texts[$path] = (Get-Content -LiteralPath (Join-Path $root $path) -Raw) -replace '\s+', ' ' }
    Add-Result 'numbers' "$path states: $($claim[1])" ($texts[$path].Contains($claim[1])) ''
}

# --- The setup skill -----------------------------------------------------------------------------
# One skill, in the folder each harness reads: Codex .agents, Claude Code .claude, Copilot .github. The copies must match,
# and every file of this repository that the skill names must exist.
$skill = '.agents/skills/constellate-setup/SKILL.md'
$skillText = Get-Content -LiteralPath (Join-Path $root $skill) -Raw
foreach ($copy in '.claude/skills/constellate-setup/SKILL.md', '.github/skills/constellate-setup/SKILL.md') {
    $full = Join-Path $root $copy
    Add-Result 'skills' "$copy is the same as $skill" ((Test-Path -LiteralPath $full) -and (Get-Content -LiteralPath $full -Raw) -ceq $skillText) ''
}
$named = @([regex]::Matches($skillText, '(?<![\w./-])((?:demo|docs|tools)/[\w./-]+?\.(?:md|ps1|json|rl|cypher))(?![\w-])') | ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique)
$absent = @($named | Where-Object { -not (Test-Path -LiteralPath (Join-Path $root $_)) })
Add-Result 'skills' "$skill`: the $($named.Count) files it names exist" ($absent.Count -eq 0) ($absent -join ', ')

# --- Links ---------------------------------------------------------------------------------------
$documents = 'README.md', 'docs/submission.md', 'docs/index.html', 'docs/explore/index.html', 'demo/README.md', 'demo/agent/README.md', 'demo/outside/README.md', 'tools/buildgraph/README.md', 'docs/setup-windows.md',
    'docs/get-started/index.html', 'docs/starchart/index.html', 'docs/architecture/index.html', 'docs/relate/index.html'
$external = [Collections.Generic.SortedSet[string]]::new()
foreach ($document in $documents) {
    $full = Join-Path $root $document
    $text = Get-Content -LiteralPath $full -Raw
    $targets = @([regex]::Matches($text, '\]\(([^)\s]+)\)') | ForEach-Object { $_.Groups[1].Value }) +
               @([regex]::Matches($text, '(?:href|src)="([^"]+)"') | ForEach-Object { $_.Groups[1].Value })
    $missing = @()
    $count = 0
    foreach ($target in ($targets | Sort-Object -Unique)) {
        if ($target -match '^(https?:)?//') { [void]$external.Add(($target -replace '#.*$', '')); continue }
        if ($target -match '^(#|mailto:|data:|javascript:)') { continue }
        $count++
        $relative = [Uri]::UnescapeDataString(($target -replace '[#?].*$', ''))
        if (-not $relative) { continue }
        $candidate = Join-Path (Split-Path -Parent $full) $relative
        if (-not (Test-Path -LiteralPath $candidate)) { $missing += $target }
    }
    Add-Result 'links' "$document`: $count relative links resolve" ($missing.Count -eq 0) ($missing -join ', ')
}
if ($Online) {
    $refusesAutomation = 'devpost.com'
    foreach ($address in $external) {
        if ($address -match $refusesAutomation) { Add-Result 'links' "not checked (refuses automated requests): $address" $true ''; continue }
        $status = 0
        try { $status = [int](Invoke-WebRequest -Uri $address -MaximumRedirection 5 -TimeoutSec 30 -SkipHttpErrorCheck -UserAgent 'link-check').StatusCode } catch { $status = -1 }
        Add-Result 'links' "online: $address" ($status -ge 200 -and $status -lt 400) "status $status"
    }
} else {
    Add-Result 'links' "$($external.Count) external addresses not requested (run with -Online)" $true ''
}

# --- Reuse disclosure ----------------------------------------------------------------------------
$reuse = Get-Content -LiteralPath (Join-Path $root 'docs/reuse.md') -Raw
$packages = Get-ChildItem -Path (Join-Path $root 'src'), (Join-Path $root 'tests'), (Join-Path $root 'fixture') -Recurse -Filter *.csproj |
    ForEach-Object { [regex]::Matches((Get-Content -LiteralPath $_.FullName -Raw), 'PackageReference Include="([^"]+)"') | ForEach-Object { $_.Groups[1].Value } } |
    Sort-Object -Unique
$undisclosed = @()
foreach ($package in $packages) {
    $parts = $package.Split('.')
    # A package is disclosed by its own name, or by its family: "Avalonia", "xunit", "Microsoft.Extensions".
    $family = if ($parts[0] -in 'Microsoft', 'System' -and $parts.Count -gt 1) { "$($parts[0]).$($parts[1])" } else { $parts[0] }
    $spoken = $family -replace '^Microsoft\.', '.NET '
    if (-not ($reuse.Contains($package, [StringComparison]::OrdinalIgnoreCase) -or $reuse.Contains($family, [StringComparison]::OrdinalIgnoreCase) -or $reuse.Contains($spoken, [StringComparison]::OrdinalIgnoreCase))) { $undisclosed += $package }
}
Add-Result 'reuse' "docs/reuse.md names all $(@($packages).Count) referenced packages or their family" ($undisclosed.Count -eq 0) ($undisclosed -join ', ')

# --- Placeholders that must be gone at submission ------------------------------------------------
$pending = @()
if ((Get-Content -LiteralPath (Join-Path $root 'README.md') -Raw).Contains('The video link is added with the submission.')) { $pending += 'README.md has no video link yet' }
if ((Get-Content -LiteralPath (Join-Path $root 'docs/submission.md') -Raw).Contains('Video: added by the owner.')) { $pending += 'docs/submission.md has no video link yet' }
foreach ($item in $pending) { Add-Result 'pending' $item (-not $Final) $(if ($Final) { 'must be gone with -Final' } else { 'allowed until submission' }) }

# --- The stores were not written -----------------------------------------------------------------
Add-Result 'stores' 'constellate-loop.rl is unchanged by these queries' ((Get-FileHash -LiteralPath $loop -Algorithm SHA256).Hash -eq $hashBefore.loop) ''
Add-Result 'stores' 'constellate-build.rl is unchanged by these queries' ((Get-FileHash -LiteralPath $build -Algorithm SHA256).Hash -eq $hashBefore.build) ''
foreach ($name in $outside.Keys) {
    Add-Result 'stores' "outside/$name.rl is unchanged by these queries" ((Get-FileHash -LiteralPath $outside[$name] -Algorithm SHA256).Hash -eq $hashBefore[$name]) ''
}

$failed = @($results | Where-Object { $_.Result -eq 'FAIL' })
$results | Format-Table -AutoSize -Wrap | Out-String -Width 220 | Write-Host
Write-Host "Facts read from the stores: $(($f.Keys | ForEach-Object { "$_=$($f[$_])" }) -join '; ')"
Write-Host "$($results.Count) checks, $($failed.Count) failed."
if ($failed.Count -gt 0) { exit 1 }
# The verdict is the checks above: a native command's exit code left over from them must not decide it (it failed the
# Judge path on GitHub with 0 checks failed).
exit 0
