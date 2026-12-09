<#
.SYNOPSIS
Renumbers the tasks of strategy/submission-plan.json (the private strategy folder) in the order they should be done, and can write the row files
that the tracker board reads.

.DESCRIPTION
Tasks are sorted by their order value (ties keep their place in the file) and renumbered 1..N, so a task can be
inserted with an order such as 37.5 and this script makes the sequence whole again. It fails if a task depends
on one that comes later, or on one that does not exist. The tasks block is rewritten in the file's own
four-line layout; nothing else in the file is touched.

With -RowsTo, writes tasks.json, phases.json, jury.json and status.json for the tracker board into that folder.
status.json needs -Now, the one-line account of where the work stands.
#>
[CmdletBinding()]
param(
    [string]$Plan = (Join-Path $PSScriptRoot '../../strategy/submission-plan.json'),
    [string]$RowsTo,
    [string]$Now
)
$ErrorActionPreference = 'Stop'
$enc = [Text.UTF8Encoding]::new($false)
$path = [IO.Path]::GetFullPath($Plan)
$text = [IO.File]::ReadAllText($path)
$nl = if ($text.Contains("`r`n")) { "`r`n" } else { "`n" }
$document = $text | ConvertFrom-Json

$index = 0
$tasks = @($document.tasks | ForEach-Object { [pscustomobject]@{ Task = $_; Position = $index++ } } |
    Sort-Object { [double]$_.Task.order }, Position | ForEach-Object { $_.Task })
$order = 0
foreach ($task in $tasks) { $task.order = ++$order }

$at = @{}; foreach ($task in $tasks) { if ($at.ContainsKey($task.id)) { throw "Two tasks share the id $($task.id)." }; $at[$task.id] = $task.order }
$problems = foreach ($task in $tasks) { foreach ($dep in $task.deps) {
    if (-not $at.ContainsKey($dep)) { "$($task.id) depends on $dep, which does not exist" }
    elseif ($at[$dep] -ge $task.order) { "$($task.id) (order $($task.order)) depends on $dep (order $($at[$dep])), which comes later" } } }
if ($problems) { throw ("The order is wrong:`n  " + ($problems -join "`n  ")) }

$json = { param($value) ConvertTo-Json -InputObject $value -Compress }
$number = { param($value) [string]::Format([cultureinfo]::InvariantCulture, '{0}', $value) }
$list = { param($values) '[' + ((@($values) | ForEach-Object { ConvertTo-Json -InputObject ([string]$_) -Compress }) -join ', ') + ']' }
$blocks = @(); $previous = $null
foreach ($task in $tasks) {
    $block = '    { "id": ' + (& $json $task.id) + ', "phase": ' + $task.phase + ', "order": ' + $task.order + ', "title": ' + (& $json $task.title) + ',' + $nl +
        '      "what": ' + (& $json $task.what) + ',' + $nl +
        '      "doneWhen": ' + (& $json $task.doneWhen) + ',' + $nl +
        '      "owner": ' + (& $json $task.owner) + ', "lane": ' + (& $json $task.lane) + ', "est": ' + (& $number $task.est) +
        ', "deps": ' + (& $list $task.deps) + ', "status": ' + (& $json $task.status) + ', "needs": ' + (& $json $task.needs) +
        ', "needsWhat": ' + (& $json $task.needsWhat) + ', "jury": ' + (& $list $task.jury) + ', "stretch": ' + (& $json $task.stretch) + ' }'
    if ($null -ne $previous -and $task.phase -ne $previous) { $block = $nl + $block }
    $previous = $task.phase
    $blocks += $block
}
$start = $text.IndexOf('"tasks": ['); $end = $text.IndexOf('"parked"')
if ($start -lt 0 -or $end -lt $start) { throw 'The plan has no tasks block before its parked block.' }
$text = $text.Substring(0, $start) + '"tasks": [' + $nl + ($blocks -join (',' + $nl)) + $nl + '  ],' + $nl + '  ' + $text.Substring($end)
[IO.File]::WriteAllText($path, $text, $enc)

$core = @($tasks | Where-Object { $_.stretch -ne 'yes' })
Write-Host "Plan: $($tasks.Count) tasks in order; $(@($core | Where-Object status -eq 'done').Count) of $($core.Count) core tasks done."

if ($RowsTo) {
    if (-not $Now) { throw '-RowsTo needs -Now, the one-line account of where the work stands.' }
    $folder = [IO.Path]::GetFullPath($RowsTo); New-Item -ItemType Directory -Force $folder | Out-Null
    $rows = @($tasks | ForEach-Object { [ordered]@{ id = $_.id; phase = $_.phase; order = $_.order; title = $_.title; what = $_.what; doneWhen = $_.doneWhen
            owner = $_.owner; lane = $_.lane; est = $_.est; deps = ($_.deps -join ' '); status = $_.status; needs = $_.needs; needsWhat = $_.needsWhat
            jury = ($_.jury -join ' '); stretch = $_.stretch } })
    [IO.File]::WriteAllText((Join-Path $folder 'tasks.json'), (ConvertTo-Json -InputObject $rows -Depth 4), $enc)
    $phases = @($document.phases | ForEach-Object { [ordered]@{ no = $_.no; key = $_.key; name = $_.name; days = $_.days; dayStart = $_.dayStart; dayEnd = $_.dayEnd; goal = $_.goal; doneWhen = $_.doneWhen } })
    [IO.File]::WriteAllText((Join-Path $folder 'phases.json'), (ConvertTo-Json -InputObject $phases -Depth 4), $enc)
    $jury = @($document.jury | ForEach-Object { [ordered]@{ key = $_.key; name = $_.name; points = $_.points; show = $_.show } })
    [IO.File]::WriteAllText((Join-Path $folder 'jury.json'), (ConvertTo-Json -InputObject $jury -Depth 4), $enc)
    $stamp = [DateTime]::UtcNow.ToString('yyyy-MM-ddTHH:mm:ssZ')
    $status = @([ordered]@{ now = $Now; updatedAt = $stamp; deadline = $document.meta.deadline; target = $document.meta.internalTarget; goal = $document.meta.goal; pitch = $document.meta.pitch })
    [IO.File]::WriteAllText((Join-Path $folder 'status.json'), (ConvertTo-Json -InputObject $status -Depth 3), $enc)
    Write-Host "Row files written to $folder at $stamp."
}
