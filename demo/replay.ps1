[CmdletBinding()]
param(
    [switch]$Verify,
    [ValidateSet('Waiting', 'Impact', 'Passing')][string]$Moment = 'Waiting',
    [string]$Events = (Join-Path $PSScriptRoot 'checkpoint-story.events.jsonl')
)
$ErrorActionPreference = 'Stop'
$checkout = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$recording = [IO.Path]::GetFullPath($Events)
if (-not (Test-Path -LiteralPath $recording -PathType Leaf)) { throw "Recording not found: $recording" }
& (Join-Path $checkout 'tools/relate/Get-Relate.ps1') | Write-Host
$arguments = @('run', '--project', (Join-Path $checkout 'src/Constellate.App'), '-c', 'Release', '--',
    '--events', $recording, '--relate-binary', $env:CONSTELLATE_RELATE_BINARY,
    '--replay-root', (Join-Path $checkout '.relate/replay'), '--moment', $Moment)
if ($Verify) { $arguments += '--verify-replay' }
& dotnet @arguments
if ($LASTEXITCODE -ne 0) { throw "Constellate replay exited with code $LASTEXITCODE." }
