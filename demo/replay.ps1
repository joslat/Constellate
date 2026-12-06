[CmdletBinding(DefaultParameterSetName = 'Authored')]
param(
    [switch]$Verify,
    [ValidateSet('Waiting', 'Impact', 'Passing')][string]$Moment = 'Waiting',
    [Parameter(ParameterSetName = 'Authored')]
    [string]$Events = (Join-Path $PSScriptRoot 'checkpoint-story.events.jsonl'),
    [Parameter(Mandatory = $true, ParameterSetName = 'Recorded')]
    [string]$Recording
)
$ErrorActionPreference = 'Stop'
$checkout = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$recorded = $PSCmdlet.ParameterSetName -eq 'Recorded'
$inputPath = if ($recorded) { $Recording } else { $Events }
$recording = [IO.Path]::GetFullPath($inputPath)
if (-not (Test-Path -LiteralPath $recording -PathType Leaf)) { throw "Recording not found: $recording" }
& (Join-Path $checkout 'tools/relate/Get-Relate.ps1') | Write-Host
# The replay starts Relate directly. Keep a live harness's CLI path out of this build.
$arguments = @('run', '--project', (Join-Path $checkout 'src/Constellate.App'), '-c', 'Release',
    '--artifacts-path', (Join-Path $checkout '.relate/replay-build'),
    '-p:CopilotSkipCliDownload=true', '-p:CopilotCliBinaryPath=', '--',
    $(if ($recorded) { '--recording' } else { '--events' }), $recording,
    '--relate-binary', $env:CONSTELLATE_RELATE_BINARY,
    '--replay-root', (Join-Path $checkout '.relate/replay'), '--moment', $Moment)
if ($Verify) { $arguments += '--verify-replay' }
# The stores derived from Git beside this script are offered read-only in the Memory Navigator's "Git history" scope:
# this repository's build store first, then the outside repositories' stores, Relate's own first.
$buildStore = Join-Path $PSScriptRoot 'constellate-build.rl'
if (Test-Path -LiteralPath $buildStore -PathType Leaf) { $arguments += @('--build-store', [IO.Path]::GetFullPath($buildStore)) }
$outsideStores = @('relate', 'goose', 'browser-use') | ForEach-Object { Join-Path $PSScriptRoot "outside/$_.rl" } |
    Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } | ForEach-Object { [IO.Path]::GetFullPath($_) }
if ($outsideStores) { $arguments += @('--outside-stores', ($outsideStores -join [IO.Path]::PathSeparator)) }
& dotnet @arguments
if ($LASTEXITCODE -ne 0) { throw "Constellate replay exited with code $LASTEXITCODE." }
