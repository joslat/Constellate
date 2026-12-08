#Requires -Version 7.4
<#
.SYNOPSIS
Unpacks a download made by New-Bundle.ps1 into an empty folder and runs its recorded-run check: no window, no model, no key.

.DESCRIPTION
The check is the one START-HERE.txt gives: the app's --verify-replay on the recorded Claude Code run, at the moment the fix
passes, with the Relate binary the download carries (the app finds it beside itself; CONSTELLATE_RELATE_BINARY is cleared
for the run). It passes when the app exits 0 and its report says: the store recording, 22 events, the check passed with
24 rows, the path ends at the sentence said by you, and no window was made. Writes the report to report.json beside the
unpacked folder and returns one line: PASSED, FAILED or NOT RUN, with the reason.

An Intel macOS download on a Mac without Rosetta is NOT RUN, as in .github/workflows/macos-app.yml.

.EXAMPLE
pwsh tools/release/Test-Bundle.ps1 -Archive D:\bundles\Constellate-win-x64.zip -Directory D:\bundle-test\win
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Archive,
    # A new or empty folder to unpack into.
    [Parameter(Mandatory)][string]$Directory
)
$ErrorActionPreference = 'Stop'
$archive = (Resolve-Path -LiteralPath $Archive).ProviderPath
$directory = [IO.Path]::GetFullPath($Directory)
if ((Test-Path -LiteralPath $directory) -and @(Get-ChildItem -LiteralPath $directory -Force).Count) { throw "$directory is not empty." }
[void][IO.Directory]::CreateDirectory($directory)
$fileName = [IO.Path]::GetFileName($archive)
if ($fileName -notmatch '^(Constellate-(win-x64|linux-x64|osx-arm64|osx-x64))\.(zip|tar\.gz)$') { throw "$fileName is not a Constellate download." }
$name, $rid = $Matches[1], $Matches[2]
$sum = "$archive.sha256"
if (Test-Path -LiteralPath $sum) {
    $expected = ((Get-Content -LiteralPath $sum -Raw) -split '\s+')[0]
    if ((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ne $expected) { return "FAILED $fileName does not match $([IO.Path]::GetFileName($sum))." }
}

if ($rid -eq 'osx-x64' -and $IsMacOS -and (& uname -m) -eq 'arm64') {
    & /usr/bin/arch -x86_64 /usr/bin/true 2>$null
    if ($LASTEXITCODE -ne 0) { return "NOT RUN $fileName`: Rosetta is not available on this Mac." }
}
if ($rid.StartsWith('osx-') -ne [bool]$IsMacOS -or $rid.StartsWith('win-') -ne [bool]$IsWindows -or $rid.StartsWith('linux-') -ne [bool]$IsLinux) {
    return "NOT RUN $fileName`: it runs on its own system only."
}

# Unpack as a person would: Explorer's zip, tar, and on a Mac ditto, which keeps the modes and the signature.
if ($fileName.EndsWith('.zip') -and !$IsMacOS) { [IO.Compression.ZipFile]::ExtractToDirectory($archive, $directory) }
else {
    if ($IsMacOS) { & ditto -x -k $archive $directory } else { & tar -xzf $archive -C $directory }
    if ($LASTEXITCODE -ne 0) { return "FAILED $fileName could not be unpacked (exit $LASTEXITCODE)." }
}
$root = Join-Path $directory $name
if (!(Test-Path -LiteralPath (Join-Path $root 'START-HERE.txt') -PathType Leaf)) { return "FAILED $fileName has no $name/START-HERE.txt." }

$saved = $env:CONSTELLATE_RELATE_BINARY
$env:CONSTELLATE_RELATE_BINARY = $null
Push-Location -LiteralPath $root
try {
    # Piped, so that PowerShell waits for the Windows app, which has no console of its own, and keeps what it prints.
    $report = if ($IsWindows) {
        & .\Constellate.exe --verify-replay --recording .\Story\recordings\first-live-claude\manifest.json --moment Passing | Out-String
    } else { & ./constellate --verify | Out-String }
    $exit = $LASTEXITCODE
}
finally { Pop-Location; $env:CONSTELLATE_RELATE_BINARY = $saved }
$reportPath = Join-Path $directory 'report.json'
[IO.File]::WriteAllText($reportPath, $report)
if ($exit -ne 0) { return "FAILED $fileName`: the recorded-run check exited $exit; see $reportPath." }
try { $json = $report | ConvertFrom-Json } catch { return "FAILED $fileName`: the report is not JSON; see $reportPath." }
$check = $json.Evidence.Check
$facts = [ordered]@{
    'the store recording' = $json.Origin -eq 'Store recording'
    '22 events' = $json.EventCount -eq 22
    'the check passed with 24 rows' = $check.Passed -eq $true -and $check.RowCount -eq 24
    'the path ends at the sentence said by you' = $json.Provenance.Passed -eq $true -and $json.Provenance.SaidBy -eq 'you' -and
        $json.Provenance.Words -eq 'The importer must save each row and its checkpoint together.'
    'no window' = $json.UiInitialized -eq $false
}
$wrong = @($facts.Keys | Where-Object { !$facts[$_] })
if ($wrong) { return "FAILED $fileName`: the report does not show $($wrong -join ', '); see $reportPath." }
"PASSED $fileName`: $($facts.Keys -join ', '). Exit 0."
