<#
.SYNOPSIS
  Writes summary.md for one CI job: GREEN or NOT GREEN and why, on its first line, then every detail that explains it.

.DESCRIPTION
  Reads what a job kept and writes one Markdown file (docs/cross-platform/diagnostics.md, "How to read a CI run"):
    - the TRX files of every test project: passed, failed, skipped and time per project; every failed test with its message
      and the first lines of its stack; the skipped tests and why (the platform-specific skips are named, never hidden);
      the 10 slowest tests;
    - what blame found: an aborted run, a test host that crashed or hung, the tests that were running then (Sequence_*.xml),
      and the dumps it kept. Dumps with no incident, no failed test and exit code 0 are child processes' (a test that makes a
      child crash, or tolerates one): they are listed to read, never a reason;
    - the exit code each `dotnet test` returned, when the job wrote them down (exit-codes.txt: "<project> <code>");
    - each smoke folder: result.txt, the picture's file name, the lines of diagnostics.txt that say where it ran, and the
      run log it kept;
    - the run logs (constellate-*.jsonl and run-log.jsonl): the start line's facts, the stop line, every warning and error.
      Only a smoke folder's run-log.jsonl, and a run log whose start line says it is a desktop or smoke run (mode desktop,
      live, replay or smoke-test), can make a run NOT GREEN; any other log (a headless verification, a test's child) is listed
      to read, never a reason;
    - macOS crash reports for the app or Relate.
  It runs with pwsh on Windows, macOS and Linux and never fails the job itself, unless -FailWhenNotGreen is given.

.EXAMPLE
  ./tools/ci/Write-RunSummary.ps1 -Title "macOS tests" -ResultsDirectory $env:RUNNER_TEMP/test-results `
    -SmokeDirectory $env:RUNNER_TEMP/smoke-source -RunLogDirectory $env:RUNNER_TEMP/logs/constellate `
    -CrashReportDirectory $env:RUNNER_TEMP/logs/crash-reports -OutputPath $env:RUNNER_TEMP/summary.md
#>
[CmdletBinding()]
param(
    [string] $Title = 'CI run',
    [string[]] $ResultsDirectory = @(),
    [string[]] $SmokeDirectory = @(),
    [string[]] $RunLogDirectory = @(),
    [string[]] $CrashReportDirectory = @(),
    # Test projects that must each have left a TRX file; one that did not is a reason the run is not green.
    [string[]] $ExpectedProject = @(),
    # A file of "<project> <exit code>" lines, one per `dotnet test`.
    [string] $ExitCodes,
    [Parameter(Mandatory)] [string] $OutputPath,
    [int] $StackLines = 12,
    [int] $MaxFailures = 60,
    [switch] $FailWhenNotGreen
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
# "pwsh -File" passes "A,B" as one string; a list may come either way. A folder whose own name has a comma is kept whole.
function Expand-List([string[]] $items, [switch] $Paths) {
    return @(foreach ($item in $items) {
        if ([string]::IsNullOrWhiteSpace($item)) { continue }
        if ($Paths -and (Test-Path -LiteralPath $item)) { $item; continue }
        $item -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ }
    })
}
$ExpectedProject = Expand-List $ExpectedProject
$ResultsDirectory = Expand-List $ResultsDirectory -Paths
$SmokeDirectory = Expand-List $SmokeDirectory -Paths
$RunLogDirectory = Expand-List $RunLogDirectory -Paths
$CrashReportDirectory = Expand-List $CrashReportDirectory -Paths

function Read-Xml([string] $path) {
    $settings = [Xml.XmlReaderSettings]::new()
    $settings.DtdProcessing = [Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $settings.MaxCharactersInDocument = 268435456
    $reader = [Xml.XmlReader]::Create($path, $settings)
    try { $document = [Xml.XmlDocument]::new(); $document.XmlResolver = $null; $document.Load($reader); return $document }
    finally { $reader.Dispose() }
}

function Select-Local([Xml.XmlNode] $node, [string] $path) {
    # TRX uses a default namespace; local-name() keeps the queries short and version-proof.
    $query = ($path -split '/' | ForEach-Object { if ($_ -eq '' -or $_ -eq '.') { $_ } else { "*[local-name()='$_']" } }) -join '/'
    return @($node.SelectNodes($query))
}

function Get-Text([Xml.XmlNode] $node, [string] $path) {
    $found = Select-Local $node $path | Select-Object -First 1
    if ($null -eq $found) { return $null }
    return $found.InnerText
}

function Format-Duration([TimeSpan] $span) {
    if ($span.TotalHours -ge 1) { return '{0}h {1:00}m {2:00}s' -f [int][Math]::Floor($span.TotalHours), $span.Minutes, $span.Seconds }
    if ($span.TotalMinutes -ge 1) { return '{0}m {1:00}s' -f [int][Math]::Floor($span.TotalMinutes), $span.Seconds }
    return '{0:0.0}s' -f $span.TotalSeconds
}

function Escape-Cell([string] $text) {
    if ($null -eq $text) { return '' }
    return (($text -replace '\r?\n', ' ') -replace '\|', '\|')
}

function Limit([string] $text, [int] $length) {
    if ($null -eq $text) { return '' }
    if ($text.Length -le $length) { return $text }
    return $text.Substring(0, $length) + ' …'
}

function Fence([string] $text) {
    # A fence longer than any run of backticks inside, so a message cannot close it.
    $longest = 0
    foreach ($match in [regex]::Matches($text, '`+')) { $longest = [Math]::Max($longest, $match.Length) }
    $fence = '`' * [Math]::Max(3, $longest + 1)
    return "$fence`n$text`n$fence"
}

$reasons = [Collections.Generic.List[string]]::new()
$attention = [Collections.Generic.List[string]]::new()
$inputs = [Collections.Generic.List[string]]::new()

# ---- Test results ---------------------------------------------------------------------------------------------------
$projects = [Collections.Generic.List[object]]::new()
$failures = [Collections.Generic.List[object]]::new()
$skips = [Collections.Generic.List[object]]::new()
$allTests = [Collections.Generic.List[object]]::new()
$blame = [Collections.Generic.List[object]]::new()

# The exit code each `dotnet test` returned, read first: a project's blame dumps are judged with it.
$exitRows = [Collections.Generic.List[object]]::new()
$exitByProject = @{}
if ($ExitCodes) {
    $inputs.Add("exit codes: $ExitCodes")
    if (Test-Path -LiteralPath $ExitCodes) {
        foreach ($line in Get-Content -LiteralPath $ExitCodes) {
            if ($line -match '^\s*(\S+)\s+(-?\d+)\s*$') {
                $exitRows.Add([pscustomobject]@{ Project = $Matches[1]; Code = [int]$Matches[2] })
                $exitByProject[$Matches[1]] = [int]$Matches[2]
            }
        }
    } else { $reasons.Add("the exit codes file was not written: $ExitCodes") }
}

$trxFiles = @(foreach ($folder in $ResultsDirectory) {
    if (Test-Path -LiteralPath $folder) { Get-ChildItem -LiteralPath $folder -Recurse -File -Filter '*.trx' }
    else { $attention.Add("results folder not found: $folder") }
}) | Sort-Object FullName
foreach ($folder in $ResultsDirectory) { $inputs.Add("results: $folder") }

foreach ($file in $trxFiles) {
    try { $trx = Read-Xml $file.FullName }
    catch { $reasons.Add("$($file.Name) could not be read: $($_.Exception.Message)"); continue }
    $run = $trx.DocumentElement
    # The workflows name each TRX after its project (LogFileName=<project>.trx). A generated name (a LogFilePrefix with its
    # timestamp, or vstest's default) is replaced by the name of the test assembly the TRX ran.
    $project = [IO.Path]::GetFileNameWithoutExtension($file.Name)
    if ($project -match '\d{8}') {
        $method = Select-Local $run 'TestDefinitions/UnitTest/TestMethod' | Select-Object -First 1
        if ($null -ne $method) { $project = [IO.Path]::GetFileNameWithoutExtension($method.GetAttribute('codeBase')) }
    }
    $summary = Select-Local $run 'ResultSummary' | Select-Object -First 1
    $outcome = if ($summary) { $summary.GetAttribute('outcome') } else { 'not reported' }
    $times = Select-Local $run 'Times' | Select-Object -First 1
    $elapsed = [TimeSpan]::Zero
    if ($times -and $times.GetAttribute('start') -and $times.GetAttribute('finish')) {
        $elapsed = [DateTimeOffset]::Parse($times.GetAttribute('finish'), [Globalization.CultureInfo]::InvariantCulture) -
            [DateTimeOffset]::Parse($times.GetAttribute('start'), [Globalization.CultureInfo]::InvariantCulture)
    }
    $counts = @{ Passed = 0; Failed = 0; Skipped = 0; Other = 0 }
    foreach ($result in Select-Local $run 'Results/UnitTestResult') {
        $name = $result.GetAttribute('testName')
        $state = $result.GetAttribute('outcome')
        $duration = [TimeSpan]::Zero
        [void][TimeSpan]::TryParse($result.GetAttribute('duration'), [Globalization.CultureInfo]::InvariantCulture, [ref] $duration)
        $allTests.Add([pscustomobject]@{ Project = $project; Name = $name; Duration = $duration; Outcome = $state })
        switch ($state) {
            'Passed' { $counts.Passed++ }
            'NotExecuted' {
                $counts.Skipped++
                $skips.Add([pscustomobject]@{ Project = $project; Name = $name; Reason = (Get-Text $result 'Output/ErrorInfo/Message') })
            }
            default {
                if ($state -eq 'Failed') { $counts.Failed++ } else { $counts.Other++ }
                $stack = Get-Text $result 'Output/ErrorInfo/StackTrace'
                $failures.Add([pscustomobject]@{
                    Project = $project; Name = $name; Outcome = $state; Duration = $duration
                    Message = (Get-Text $result 'Output/ErrorInfo/Message')
                    Stack = if ($stack) { (($stack -split '\r?\n' | Where-Object { $_.Trim() }) | Select-Object -First $StackLines) -join "`n" } else { $null }
                    StdOut = Get-Text $result 'Output/StdOut'
                })
            }
        }
    }
    # What the run itself said: an abort, a crash, a hang, a catastrophic failure.
    $runInfos = @(foreach ($info in Select-Local $run 'ResultSummary/RunInfos/RunInfo') {
        [pscustomobject]@{ Outcome = $info.GetAttribute('outcome'); Text = (Get-Text $info 'Text') }
    })
    # xUnit also echoes each skipped or failed test as a run line ("[xUnit.net 00:12:32.07]     <name> [SKIP]"). Those results are
    # counted above from the test results; a test's name is never an incident. On 8 December a skipped test named
    # "...NeitherWritingClosingNorTheExitCodeChanges" was read as a hang, because "Changes" holds "hang", and CI on Linux was
    # reported hung while every test had finished. Only the run's own words count, and "hang" only as a word.
    $testEcho = '^\[xUnit\.net [^\]]*\]\s+.+ \[(SKIP|FAIL|PASS)\]\s*$'
    $incidents = @($runInfos | Where-Object {
        $_.Text -notmatch $testEcho -and $_.Text -match 'aborted|crash|inactivity time|\bhang|Catastrophic|FATAL ERROR|exited unexpectedly'
    })
    $attachments = @(foreach ($a in Select-Local $run 'ResultSummary/CollectorDataEntries/Collector/UriAttachments/UriAttachment/A') {
        ($a.GetAttribute('href') -split '[\\/]')[-1]
    })
    $sequences = @($attachments | Where-Object { $_ -like 'Sequence_*.xml' })
    $dumps = @($attachments | Where-Object { $_ -like '*.dmp' })
    $running = [Collections.Generic.List[string]]::new()
    foreach ($sequence in $sequences) {
        $found = Get-ChildItem -LiteralPath $file.DirectoryName -Recurse -File -Filter $sequence -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($null -eq $found) { continue }
        try {
            $xml = Read-Xml $found.FullName
            foreach ($test in Select-Local $xml.DocumentElement 'Test') {
                if ($test.GetAttribute('Completed') -ne 'True') { $running.Add($test.GetAttribute('Name')) }
            }
        } catch { $attention.Add("$sequence could not be read") }
    }
    # Blame with --blame-crash keeps a dump of any .NET child process that crashes, not only of the test host. With no incident
    # in the run, no test still running, no failed test and exit code 0 (or, with no exit code recorded, a completed run), the
    # dumps are a child's that a test made crash or tolerated: listed to read, never a reason.
    $exitHere = if ($exitByProject.ContainsKey($project)) { $exitByProject[$project] } else { $null }
    $childOnly = $dumps.Count -gt 0 -and $incidents.Count -eq 0 -and $running.Count -eq 0 -and ($counts.Failed + $counts.Other) -eq 0 -and
        ($exitHere -eq 0 -or ($null -eq $exitHere -and $outcome -in 'Completed', 'Passed'))
    if ($childOnly) {
        $attention.Add("$project`: blame kept $($dumps.Count) dump$(if ($dumps.Count -ne 1) { 's' }) with no incident, no failed test and " +
            "$(if ($null -ne $exitHere) { "exit code $exitHere" } else { "outcome $outcome" }): child processes the tests started, not the test host ($($dumps -join ', '))")
    } elseif ($incidents.Count -gt 0 -or $dumps.Count -gt 0 -or $running.Count -gt 0) {
        $hang = @($incidents | Where-Object { $_.Text -match 'inactivity time|\bhang' }).Count -gt 0 -or @($dumps | Where-Object { $_ -match 'hangdump' }).Count -gt 0
        $crash = @($incidents | Where-Object { $_.Text -match 'crash|Catastrophic|FATAL ERROR|exited unexpectedly' }).Count -gt 0 -or @($dumps | Where-Object { $_ -match 'crashdump' }).Count -gt 0
        $kind = if ($hang) { 'hang' } elseif ($crash) { 'crash' } else { 'aborted' }
        $blame.Add([pscustomobject]@{ Project = $project; Kind = $kind; Messages = @($incidents | ForEach-Object Text); Running = @($running); Dumps = $dumps })
        $reasons.Add("$project`: the test host $(if ($kind -eq 'hang') { 'hung' } elseif ($kind -eq 'crash') { 'crashed' } else { 'run was aborted' })" +
            $(if ($running.Count -gt 0) { " while running $($running -join ', ')" } else { '' }))
    }
    $projects.Add([pscustomobject]@{
        Project = $project; Outcome = $outcome; Passed = $counts.Passed; Failed = $counts.Failed; Skipped = $counts.Skipped
        Other = $counts.Other; Time = $elapsed; File = $file.Name
    })
}

foreach ($expected in $ExpectedProject) {
    if (-not ($projects | Where-Object { $_.Project -eq $expected })) { $reasons.Add("$expected left no TRX file (it did not build, did not start or was killed)") }
}

foreach ($row in $exitRows | Where-Object { $_.Code -ne 0 }) {
    $name = $row.Project
    $failedHere = @($failures | Where-Object { $_.Project -eq $name }).Count
    $blamed = @($blame | Where-Object { $_.Project -eq $name }).Count
    if ($failedHere -eq 0 -and $blamed -eq 0) { $reasons.Add("$name`: dotnet test exited $($row.Code) with no failed test in its TRX (see its log)") }
}

$totalFailed = @($failures).Count
if ($totalFailed -gt 0) {
    $byProject = $failures | Group-Object Project | ForEach-Object { "$($_.Name): $($_.Count)" }
    $reasons.Insert(0, "$totalFailed failed test$(if ($totalFailed -ne 1) { 's' }) ($($byProject -join ', '))")
}

# ---- Run logs ---------------------------------------------------------------------------------------------------------
function ConvertFrom-RunLogLine([string] $raw) {
    # System.Text.Json, not ConvertFrom-Json: that turns "t" into a local DateTime and drops its milliseconds.
    $document = [Text.Json.JsonDocument]::Parse($raw)
    try {
        $root = $document.RootElement
        $line = [ordered]@{ t = ''; lvl = ''; area = ''; evt = ''; msg = ''; data = $null }
        foreach ($property in $root.EnumerateObject()) {
            switch ($property.Name) {
                'data' {
                    $data = [ordered]@{}
                    foreach ($entry in $property.Value.EnumerateObject()) {
                        $data[$entry.Name] = switch ($entry.Value.ValueKind) {
                            'String' { $entry.Value.GetString() }
                            'Number' { $entry.Value.GetDouble() }
                            'True' { $true }
                            'False' { $false }
                            'Null' { $null }
                            default { $entry.Value.GetRawText() }
                        }
                    }
                    $line.data = [pscustomobject]$data
                }
                'ms' { $line.ms = $property.Value.GetDouble() }
                default { $line[$property.Name] = $property.Value.ToString() }
            }
        }
        return [pscustomobject]$line
    } finally { $document.Dispose() }
}

function Read-RunLog([IO.FileInfo] $file) {
    $lines = [Collections.Generic.List[object]]::new()
    $broken = 0
    foreach ($raw in [IO.File]::ReadAllLines($file.FullName)) {
        if (-not $raw.Trim()) { continue }
        try { $lines.Add((ConvertFrom-RunLogLine $raw)) } catch { $broken++ }
    }
    $problems = @($lines | Where-Object { $_.lvl -in 'warn', 'error' })
    $start = $lines | Where-Object { $_.area -eq 'app' -and $_.evt -eq 'start' } | Select-Object -First 1
    $stop = $lines | Where-Object { $_.area -eq 'app' -and $_.evt -eq 'stop' } | Select-Object -Last 1
    $terminating = @($lines | Where-Object { $_.evt -eq 'unhandled' -and $_.data -and $_.data.PSObject.Properties['terminating'] -and $_.data.terminating })
    return [pscustomobject]@{ File = $file; Lines = $lines; Broken = $broken; Problems = $problems; Start = $start; Stop = $stop; Terminating = $terminating }
}

function Describe-Line($line) {
    $data = ''
    if ($line.PSObject.Properties['data'] -and $line.data) {
        $data = ($line.data.PSObject.Properties | Where-Object { $_.Name -ne 'stack' } | ForEach-Object { "$($_.Name)=$($_.Value)" }) -join ' '
    }
    $ms = if ($line.PSObject.Properties['ms']) { " ($($line.ms) ms)" } else { '' }
    return "$($line.t) $($line.lvl.ToUpperInvariant()) $($line.area)/$($line.evt): $($line.msg)$(if ($data) { " · $data" })$ms"
}

# The run modes (AppRunLog.ModeOf) that open a window: a log of one of these, or a smoke folder's, can make a run NOT GREEN.
$judgedModes = @('desktop', 'live', 'replay', 'smoke-test')

function Get-RunMode($log) {
    if ($null -ne $log.Start -and $log.Start.data -and $log.Start.data.PSObject.Properties['mode']) { return [string]$log.Start.data.mode }
    return $null
}

function Note-RunLog($log, [string] $label) {
    # Not a desktop or smoke run (a headless verification, a test's child, a log with no start line): read, never a reason.
    $notes = [Collections.Generic.List[string]]::new()
    if ($log.Terminating.Count -gt 0) { $notes.Add("ended on an unhandled exception ($($log.Terminating[0].data.exception))") }
    if ($null -eq $log.Stop) { $notes.Add('no stop line') }
    elseif ($log.Stop.data -and $log.Stop.data.PSObject.Properties['exitCode'] -and $log.Stop.data.exitCode -notin 0, 130) {
        $notes.Add("stopped with exit code $($log.Stop.data.exitCode) ($($log.Stop.data.reason))")
    }
    $warnings = @($log.Problems | Where-Object { $_.lvl -eq 'warn' }).Count
    $errors = @($log.Problems | Where-Object { $_.lvl -eq 'error' }).Count
    if ($warnings + $errors -gt 0) { $notes.Add("$warnings warning$(if ($warnings -ne 1) { 's' }), $errors error$(if ($errors -ne 1) { 's' })") }
    if ($notes.Count -eq 0) { return }
    $mode = Get-RunMode $log
    $attention.Add("$label ($(if ($mode) { "mode $mode" } else { 'no start line' }), not a desktop or smoke run, so not judged): $($notes -join '; ')")
}

function Judge-RunLog($log, [string] $label) {
    if ($log.Terminating.Count -gt 0) { $reasons.Add("$label`: the app ended on an unhandled exception ($($log.Terminating[0].data.exception))") }
    if ($null -ne $log.Stop -and $log.Stop.data -and $log.Stop.data.PSObject.Properties['exitCode'] -and $log.Stop.data.exitCode -notin 0, 130) {
        $reasons.Add("$label`: the app stopped with exit code $($log.Stop.data.exitCode) ($($log.Stop.data.reason))")
    }
    if ($null -eq $log.Stop) { $attention.Add("$label has no stop line (the app was still running, was killed or crashed)") }
    $errors = @($log.Problems | Where-Object { $_.lvl -eq 'error' }).Count
    if ($errors -gt 0) { $attention.Add("$label has $errors error line$(if ($errors -ne 1) { 's' })") }
}

# ---- Smoke folders ----------------------------------------------------------------------------------------------------
$smokes = [Collections.Generic.List[object]]::new()
foreach ($folder in $SmokeDirectory) {
    $inputs.Add("smoke: $folder")
    $name = Split-Path -Leaf $folder
    $resultFile = Join-Path $folder 'result.txt'
    $result = if (Test-Path -LiteralPath $resultFile) { (Get-Content -LiteralPath $resultFile -TotalCount 1) } else { $null }
    $picture = Get-ChildItem -LiteralPath $folder -File -Filter '*.png' -ErrorAction SilentlyContinue | Select-Object -First 1
    $diagnostics = @()
    $diagnosticsFile = Join-Path $folder 'diagnostics.txt'
    if (Test-Path -LiteralPath $diagnosticsFile) {
        $diagnostics = @(Get-Content -LiteralPath $diagnosticsFile | Where-Object { $_ -match '^(Smoke test|System|OS|Architecture|\.NET|PATH source|git|claude|node|dotnet|Relate|Run log)\s' })
    }
    $logFile = Join-Path $folder 'run-log.jsonl'
    $log = if (Test-Path -LiteralPath $logFile) { Read-RunLog (Get-Item -LiteralPath $logFile) } else { $null }
    if ($null -eq $result) {
        if (-not (Test-Path -LiteralPath $folder)) { $reasons.Add("smoke $name`: its folder was not created (the step did not run)") }
        else { $reasons.Add("smoke $name`: no result.txt (a crash or a hang at startup)") }
    } elseif ($result -match '^OK') {
        if ($null -eq $picture) { $reasons.Add("smoke $name`: OK but no picture was kept") }
    } elseif ($result -match '^NOT RUN') { $attention.Add("smoke $name`: $result") }
    else { $reasons.Add("smoke $name`: $result") }
    if ($null -ne $log) { Judge-RunLog $log "smoke $name run log" }
    elseif ($null -ne $result -and $result -notmatch '^NOT RUN') { $attention.Add("smoke $name kept no run-log.jsonl") }
    $smokes.Add([pscustomobject]@{ Name = $name; Folder = $folder; Result = $result; Picture = $picture; Diagnostics = $diagnostics; Log = $log })
}

# The same run's log is often read twice: the smoke folder's copy and the log folder's file. It is judged once.
$smokeLogHashes = @{}
foreach ($smoke in $smokes) {
    if ($smoke.Log) { $smokeLogHashes[(Get-FileHash -LiteralPath $smoke.Log.File.FullName -Algorithm SHA256).Hash] = $smoke.Name }
}
$runLogs = [Collections.Generic.List[object]]::new()
foreach ($folder in $RunLogDirectory) {
    $inputs.Add("run logs: $folder")
    if (-not (Test-Path -LiteralPath $folder)) { $attention.Add("run log folder not found: $folder"); continue }
    foreach ($file in Get-ChildItem -LiteralPath $folder -File -Filter '*.jsonl' | Sort-Object Name) {
        $log = Read-RunLog $file
        $same = $smokeLogHashes[(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash]
        $log | Add-Member -NotePropertyName SameAs -NotePropertyValue $same
        $judged = (Get-RunMode $log) -in $judgedModes
        $log | Add-Member -NotePropertyName Judged -NotePropertyValue $judged
        if (-not $same) { if ($judged) { Judge-RunLog $log $file.Name } else { Note-RunLog $log $file.Name } }
        $runLogs.Add($log)
    }
}

# ---- Crash reports ----------------------------------------------------------------------------------------------------
$crashReports = @(foreach ($folder in $CrashReportDirectory) {
    $inputs.Add("crash reports: $folder")
    if (Test-Path -LiteralPath $folder) { Get-ChildItem -LiteralPath $folder -File | Sort-Object Name }
})
foreach ($report in $crashReports) { $reasons.Add("macOS kept a crash report: $($report.Name)") }

# ---- The summary ------------------------------------------------------------------------------------------------------
$passed = 0; $skipped = 0
foreach ($p in $projects) { $passed += $p.Passed; $skipped += $p.Skipped }
$facts = @()
if ($projects.Count -gt 0) { $facts += "$($projects.Count) test project$(if ($projects.Count -ne 1) { 's' }): $passed passed, $totalFailed failed, $skipped skipped" }
foreach ($smoke in $smokes) { $facts += "smoke $($smoke.Name): $(if ($smoke.Result) { $smoke.Result } else { 'no result' })" }
if ($projects.Count -eq 0 -and $smokes.Count -eq 0 -and $runLogs.Count -eq 0) { $reasons.Add('nothing to read: no TRX file, smoke folder or run log was found') }
$green = $reasons.Count -eq 0
$first = if ($green) { "GREEN · $Title" } else { "NOT GREEN · $Title · $($reasons -join '; ')" }
if ($green -and $facts.Count -gt 0) { $first += " · " + ($facts -join ' · ') }
if ($attention.Count -gt 0) { $first += " · to read: " + ($attention -join '; ') }

$md = [Text.StringBuilder]::new()
[void]$md.AppendLine($first).AppendLine()
[void]$md.AppendLine("# $Title")
[void]$md.AppendLine()
[void]$md.AppendLine("Written $([DateTimeOffset]::UtcNow.ToString('u', [Globalization.CultureInfo]::InvariantCulture)) by tools/ci/Write-RunSummary.ps1.")
if (-not $green) {
    [void]$md.AppendLine().AppendLine('## Why it is not green').AppendLine()
    foreach ($reason in $reasons) { [void]$md.AppendLine("- $(Escape-Cell $reason)") }
}
if ($attention.Count -gt 0) {
    [void]$md.AppendLine().AppendLine('## To read, even when green').AppendLine()
    foreach ($note in $attention) { [void]$md.AppendLine("- $(Escape-Cell $note)") }
}

if ($projects.Count -gt 0) {
    [void]$md.AppendLine().AppendLine('## Test projects').AppendLine()
    [void]$md.AppendLine('| Project | Outcome | Passed | Failed | Skipped | Other | Time | Exit code |')
    [void]$md.AppendLine('|---|---|---:|---:|---:|---:|---:|---:|')
    foreach ($p in $projects) {
        $row = $exitRows | Where-Object { $_.Project -eq $p.Project } | Select-Object -First 1
        $code = if ($null -ne $row) { $row.Code } else { $null }
        [void]$md.AppendLine("| $($p.Project) | $($p.Outcome) | $($p.Passed) | $($p.Failed) | $($p.Skipped) | $($p.Other) | $(Format-Duration $p.Time) | $(if ($null -ne $code) { $code } else { 'not recorded' }) |")
    }
    foreach ($row in $exitRows | Where-Object { $name = $_.Project; -not ($projects | Where-Object { $_.Project -eq $name }) }) {
        [void]$md.AppendLine("| $($row.Project) | no TRX | | | | | | $($row.Code) |")
    }
}

if ($totalFailed -gt 0) {
    [void]$md.AppendLine().AppendLine("## Failed tests ($totalFailed)").AppendLine()
    foreach ($failure in $failures | Select-Object -First $MaxFailures) {
        [void]$md.AppendLine("### $($failure.Name)").AppendLine()
        [void]$md.AppendLine("$($failure.Project) · $($failure.Outcome) · $(Format-Duration $failure.Duration)").AppendLine()
        if ($failure.Message) { [void]$md.AppendLine((Fence (Limit $failure.Message 3000))).AppendLine() }
        if ($failure.Stack) { [void]$md.AppendLine('First lines of the stack:').AppendLine().AppendLine((Fence $failure.Stack)).AppendLine() }
    }
    if ($totalFailed -gt $MaxFailures) { [void]$md.AppendLine("And $($totalFailed - $MaxFailures) more: see the TRX files.") }
}

if ($blame.Count -gt 0) {
    [void]$md.AppendLine().AppendLine('## Hangs and crashes (blame)').AppendLine()
    foreach ($b in $blame) {
        [void]$md.AppendLine("### $($b.Project): $($b.Kind)").AppendLine()
        foreach ($message in $b.Messages) { [void]$md.AppendLine("- $(Escape-Cell $message)") }
        if ($b.Running.Count -gt 0) { [void]$md.AppendLine("- Running when it happened: $($b.Running -join ', ')") }
        if ($b.Dumps.Count -gt 0) { [void]$md.AppendLine("- Dumps kept in the artifact: $($b.Dumps -join ', ')") }
        [void]$md.AppendLine()
    }
}

if ($skips.Count -gt 0) {
    [void]$md.AppendLine().AppendLine("## Skipped tests and why ($($skips.Count))").AppendLine()
    [void]$md.AppendLine('A skip is a test that does not apply to this system and says so. It is listed, never hidden.').AppendLine()
    [void]$md.AppendLine('| Project | Test | Why |').AppendLine('|---|---|---|')
    foreach ($skip in $skips | Select-Object -First 200) {
        [void]$md.AppendLine("| $($skip.Project) | $(Escape-Cell $skip.Name) | $(Escape-Cell (Limit $skip.Reason 300)) |")
    }
}

if ($allTests.Count -gt 0) {
    [void]$md.AppendLine().AppendLine('## The 10 slowest tests').AppendLine()
    [void]$md.AppendLine('| Time | Project | Test | Outcome |').AppendLine('|---:|---|---|---|')
    foreach ($test in $allTests | Sort-Object Duration -Descending | Select-Object -First 10) {
        [void]$md.AppendLine("| $(Format-Duration $test.Duration) | $($test.Project) | $(Escape-Cell $test.Name) | $($test.Outcome) |")
    }
}

function Append-RunLog($log, [string] $label) {
    [void]$md.AppendLine("**$label** · $($log.Lines.Count) lines$(if ($log.Broken) { ", $($log.Broken) unreadable" })").AppendLine()
    if ($log.Start -and $log.Start.data) {
        $d = $log.Start.data
        $fields = foreach ($n in 'mode', 'version', 'commit', 'os', 'processArchitecture', 'dotnet', 'level') { if ($d.PSObject.Properties[$n]) { "$n $($d.$n)" } }
        [void]$md.AppendLine("- Start: $(Escape-Cell ($fields -join ' · '))")
    } else { [void]$md.AppendLine('- Start: no start line') }
    if ($log.Stop) { [void]$md.AppendLine("- Stop: $(Escape-Cell (Describe-Line $log.Stop))") } else { [void]$md.AppendLine('- Stop: no stop line') }
    if ($log.Problems.Count -gt 0) {
        [void]$md.AppendLine("- Warnings and errors ($($log.Problems.Count)):").AppendLine()
        [void]$md.AppendLine((Fence ((($log.Problems | Select-Object -Last 40) | ForEach-Object { Limit (Describe-Line $_) 1200 }) -join "`n")))
    } else { [void]$md.AppendLine('- Warnings and errors: none') }
    [void]$md.AppendLine()
}

if ($smokes.Count -gt 0) {
    [void]$md.AppendLine().AppendLine('## Smoke tests').AppendLine()
    foreach ($smoke in $smokes) {
        [void]$md.AppendLine("### $($smoke.Name)").AppendLine()
        [void]$md.AppendLine("- Result: $(if ($smoke.Result) { Escape-Cell $smoke.Result } else { 'no result.txt' })")
        [void]$md.AppendLine("- Picture: $(if ($smoke.Picture) { "$($smoke.Picture.Name) ($([Math]::Round($smoke.Picture.Length / 1KB)) KB)" } else { 'none' })")
        if ($smoke.Diagnostics.Count -gt 0) { [void]$md.AppendLine().AppendLine((Fence ($smoke.Diagnostics -join "`n"))) }
        [void]$md.AppendLine()
        if ($smoke.Log) { Append-RunLog $smoke.Log 'run-log.jsonl' }
    }
}

if ($runLogs.Count -gt 0) {
    [void]$md.AppendLine().AppendLine('## Run logs').AppendLine()
    foreach ($log in $runLogs) {
        if ($log.SameAs) { [void]$md.AppendLine("**$($log.File.Name)** · $($log.Lines.Count) lines · the same file as smoke $($log.SameAs)'s run-log.jsonl, above").AppendLine() }
        else { Append-RunLog $log "$($log.File.Name)$(if (-not $log.Judged) { ' (not a desktop or smoke run: read, not judged)' })" }
    }
}

if ($crashReports.Count -gt 0) {
    [void]$md.AppendLine().AppendLine('## Crash reports').AppendLine()
    foreach ($report in $crashReports) { [void]$md.AppendLine("- $($report.Name) ($([Math]::Round($report.Length / 1KB)) KB), in the artifact") }
}

[void]$md.AppendLine().AppendLine('## What this summary read').AppendLine()
foreach ($item in $inputs) { [void]$md.AppendLine("- $(Escape-Cell $item)") }
foreach ($file in $trxFiles) { [void]$md.AppendLine("- $($file.Name)") }

$folder = Split-Path -Parent $OutputPath
if ($folder -and -not (Test-Path -LiteralPath $folder)) { New-Item -ItemType Directory -Path $folder -Force | Out-Null }
[IO.File]::WriteAllText($OutputPath, $md.ToString(), [Text.UTF8Encoding]::new($false))
Write-Output $first
if ($FailWhenNotGreen -and -not $green) { exit 1 }
exit 0
