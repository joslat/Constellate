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
$project = Join-Path $checkout 'src/Constellate.App/Constellate.App.csproj'
$properties = @('-c', 'Release', '--artifacts-path', (Join-Path $checkout '.relate/replay-build'),
    '-p:CopilotSkipCliDownload=true', '-p:CopilotCliBinaryPath=')
# Built first, then run without building, as demo/live.ps1 does. A first build from a fresh clone can fail once when
# another process (a virus scanner, a second build) holds a file it writes (CS2012), and the second try then passes;
# seen on Windows on 9 December 2026. Quiet, so that a successful build prints nothing before the replay's report.
$build = @('build', $project) + $properties + @('-nologo', '-v:quiet')
& dotnet @build
if ($LASTEXITCODE -ne 0) {
    Write-Host 'The build failed; trying once more in five seconds, in case a file was in use.'
    Start-Sleep -Seconds 5
    & dotnet @build
}
if ($LASTEXITCODE -ne 0) { throw "The build failed with exit code $LASTEXITCODE; its errors are above." }
$arguments = @('run', '--project', $project, '--no-build') + $properties + @('--',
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
