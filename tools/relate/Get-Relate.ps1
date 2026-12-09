[CmdletBinding()]
param(
    [string]$Platform,
    [string]$OutputDirectory = (Join-Path $PSScriptRoot 'bin'),
    [switch]$ExportGitHubEnvironment
)
$ErrorActionPreference = 'Stop'
if (-not $Platform) {
    $os = if ([Runtime.InteropServices.RuntimeInformation]::IsOSPlatform([Runtime.InteropServices.OSPlatform]::Windows)) { 'win' }
        elseif ([Runtime.InteropServices.RuntimeInformation]::IsOSPlatform([Runtime.InteropServices.OSPlatform]::OSX)) { 'osx' }
        else { 'linux' }
    $architecture = [Runtime.InteropServices.RuntimeInformation]::OSArchitecture.ToString().ToLowerInvariant()
    $Platform = "$os-$architecture"
}
$manifest = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'releases.json') -Raw | ConvertFrom-Json
$entry = $manifest.platforms.PSObject.Properties[$Platform]
if (-not $entry) { throw "Relate $($manifest.version) has no pinned binary for $Platform." }
$asset = $entry.Value
$destinationDirectory = [IO.Path]::GetFullPath($OutputDirectory)
[IO.Directory]::CreateDirectory($destinationDirectory) | Out-Null
$destination = Join-Path $destinationDirectory $asset.asset
if (-not (Test-Path -LiteralPath $destination) -or (Get-FileHash -LiteralPath $destination -Algorithm SHA256).Hash -ne $asset.sha256) {
    $download = Join-Path $destinationDirectory ([Guid]::NewGuid().ToString('N') + '.download')
    try {
        Invoke-WebRequest -Uri ($manifest.baseUrl + $asset.asset) -OutFile $download
        if ((Get-FileHash -LiteralPath $download -Algorithm SHA256).Hash -ne $asset.sha256) { throw 'Downloaded Relate binary failed the pinned SHA256 check.' }
        Move-Item -LiteralPath $download -Destination $destination -Force
    }
    finally { if (Test-Path -LiteralPath $download) { Remove-Item -LiteralPath $download } }
}
# The executable bit, for a binary of another system fetched here. Windows has no chmod and keeps no such bit: a macOS or
# Linux binary fetched on Windows (tools/release/New-Bundle.ps1 assembling a macOS download for a layout check) is not set.
$onWindows = [Runtime.InteropServices.RuntimeInformation]::IsOSPlatform([Runtime.InteropServices.OSPlatform]::Windows)
if ($Platform -notlike 'win-*' -and -not $onWindows) { & chmod '+x' $destination; if ($LASTEXITCODE -ne 0) { throw 'Could not make Relate executable.' } }
$env:CONSTELLATE_RELATE_BINARY = $destination
if ($ExportGitHubEnvironment) {
    if (-not $env:GITHUB_ENV) { throw 'GITHUB_ENV is not defined.' }
    "CONSTELLATE_RELATE_BINARY=$destination" | Out-File -LiteralPath $env:GITHUB_ENV -Append -Encoding utf8
}
Write-Output "Relate $($manifest.version), $Platform, SHA256 $($asset.sha256)"
Write-Output $destination
