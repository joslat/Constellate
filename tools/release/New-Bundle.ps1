#Requires -Version 7.4
<#
.SYNOPSIS
Builds one download: Constellate for one system, self-contained, with the pinned Relate binary and the recorded run.

.DESCRIPTION
A judge downloads one file from the release page and runs it, with nothing to build or install for the recorded run.

  win-x64    Constellate-win-x64.zip        Constellate.exe opens the recorded run; Start-Live.cmd a live workspace
  linux-x64  Constellate-linux-x64.tar.gz   ./constellate opens the recorded run; ./constellate --live a live workspace
  osx-arm64  Constellate-osx-arm64.zip      Constellate.app opens the recorded run; ./constellate --live a live workspace
  osx-x64    Constellate-osx-x64.zip

Windows and Linux reuse tools/release/Build-ReplayKit.ps1 -ReplayOnly: the self-contained publish, the pinned Relate binary
checked by its SHA-256, and the dependency notices. It builds only for the system it runs on, from a clean checkout. The
app moves to the top of the Windows download as Constellate.exe, so that a double-click opens it; on Linux it stays in
app/ beside the run script. macOS reuses tools/macos/New-MacBundle.ps1, adds what follows inside Constellate.app, and on a
Mac signs the bundle ad hoc, as .github/workflows/macos-app.yml does. Off a Mac the macOS download is assembled for a
layout check only: no executable bits and no signature of the bundle (the .NET SDK's apphosts and the upstream Relate
binary carry their own ad hoc signatures); it does not run. On Windows, tools/relate/Get-Relate.ps1 fetches the macOS
Relate binary without setting its executable bit, which a Windows zip cannot keep.

With no arguments the app opens the recorded run shipped beside it at the moment the fix passes (DefaultLaunch in the
app). Each download also carries the stores derived from Git that the app's "Git history" scope reads (stores/: this
project's build store and the three outside stores), the recorded loop's store and the live walkthrough's, the Cypher
files of demo/queries, demo/build-queries and demo/outside-queries, START-HERE.txt and the notices. No key, token or
transcript goes in: everything comes from the checkout's tracked files, the publish and the pinned Relate release. One
machine path does: Constellate.App.dll's debug entry names the folder it was built in, on a release the runner's work
folder (the other assemblies name /_/; Avalonia's XAML step, which rewrites this one, is the likely cause).

The notices are the same on every system, written by tools/release/ReplayKit.Notices.ps1 (Build-ReplayKit.ps1 writes
them for Windows and Linux, this script for macOS): notices/<Package>/<version>/ with each shipped package's licence and
notice files, the .NET runtime's LICENSE.TXT and THIRD-PARTY-NOTICES.TXT among them, the reviewed notices kept in
tools/release/notices, and notices/dependency-notices.json, whose ReleaseReady stays false while its Unresolved list
holds an open item of the notice review.

Writes <archive> and <archive>.sha256 into -OutputDirectory, beside the folder the archive holds, and returns a summary
with ReleaseReady and OpenNotices from that file. tools/release/Test-Bundle.ps1 runs a download's recorded-run check.

.EXAMPLE
pwsh tools/release/New-Bundle.ps1 -RuntimeIdentifier win-x64 -OutputDirectory D:\bundles
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('win-x64', 'linux-x64', 'osx-arm64', 'osx-x64')][string]$RuntimeIdentifier,
    [Parameter(Mandatory)][string]$OutputDirectory,
    # The version in the macOS bundle's Info.plist: one to three numbers.
    [string]$Version = '0.1.0',
    # Passed to Build-ReplayKit.ps1, which records the changed files in its manifest. For trying a change; never a release.
    [switch]$AllowDirtySource
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'ReplayKit.Common.ps1')
. (Join-Path $PSScriptRoot 'ReplayKit.Notices.ps1')
$checkout = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$output = [IO.Path]::GetFullPath($OutputDirectory)
if ((Test-Path -LiteralPath $output) -and !(Test-Path -LiteralPath $output -PathType Container)) { throw "$output is a file." }
[void][IO.Directory]::CreateDirectory($output)
$name = "Constellate-$RuntimeIdentifier"
$mac = $RuntimeIdentifier.StartsWith('osx-')
$archive = Join-Path $output ($name + $(if ($RuntimeIdentifier -eq 'linux-x64') { '.tar.gz' } else { '.zip' }))
$stage = Join-Path $output $name
foreach ($old in @($stage, $archive, "$archive.sha256")) { if (Test-Path -LiteralPath $old) { Remove-Item -LiteralPath $old -Recurse -Force } }
$release = (Get-Content -LiteralPath (Join-Path $checkout 'tools/relate/releases.json') -Raw | ConvertFrom-Json).platforms.$RuntimeIdentifier
$onMac = $IsMacOS
$utf8 = [Text.UTF8Encoding]::new($false)

function Copy-Tracked([string]$Source, [string]$Destination) {
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($Destination))
    Copy-Item -LiteralPath (Join-Path $checkout $Source) -Destination $Destination
}

# Text for a person, with the line endings of the system it is for.
function Write-Text([string]$Destination, [string]$Text) {
    $text = $Text -replace "`r`n", "`n"
    if ($RuntimeIdentifier -eq 'win-x64') { $text = $text -replace "`n", "`r`n" }
    [IO.File]::WriteAllText($Destination, $text, $utf8)
}

# Stores derived from Git, read-only in the app's "Git history" scope (DefaultLaunch looks for stores/ where the app is).
function Add-Stores([string]$Stores) {
    Copy-Tracked 'demo/constellate-build.rl' (Join-Path $Stores 'constellate-build.rl')
    foreach ($outside in @('relate', 'goose', 'browser-use')) { Copy-Tracked "demo/outside/$outside.rl" (Join-Path $Stores "outside/$outside.rl") }
    Copy-Tracked 'demo/outside/README.md' (Join-Path $Stores 'outside/README.md')
    # The recorded loop's store, the live walkthrough's (queries 05 to 07) and the queries the README runs, for the bundled
    # Relate's command line.
    Copy-Tracked 'demo/constellate-loop.rl' (Join-Path $Stores 'constellate-loop.rl')
    Copy-Tracked 'demo/walkthrough.rl' (Join-Path $Stores 'walkthrough.rl')
    foreach ($folder in @('queries', 'outside-queries', 'build-queries')) {
        foreach ($query in Get-ChildItem -LiteralPath (Join-Path $checkout "demo/$folder") -Filter '*.cypher' -File) {
            Copy-Tracked "demo/$folder/$($query.Name)" (Join-Path $Stores "$folder/$($query.Name)")
        }
    }
}

# The libraries' debug symbols (libSkiaSharp.pdb alone is 84 MB) help nobody who downloads the app; Constellate's own
# stay, so that a run log's stack trace names the line.
function Remove-LibrarySymbols([string]$App) {
    Get-ChildItem -LiteralPath $App -Filter '*.pdb' -File -Recurse |
        Where-Object { $_.Name -notlike 'Constellate.*' -and $_.Name -ne 'CheckpointLab.pdb' } | Remove-Item -Force
}

function Add-Script([string]$Destination) {
    $script = (Get-Content -LiteralPath (Join-Path $PSScriptRoot 'bundle/constellate') -Raw) -replace "`r`n", "`n"
    [IO.File]::WriteAllText($Destination, $script, $utf8)
    if (!$IsWindows) { & chmod '+x' $Destination; if ($LASTEXITCODE -ne 0) { throw 'chmod failed on the run script.' } }
}

# Build paths stay out of the binaries: the compiler writes /_/ for the checkout in each assembly and symbol file.
function Invoke-Build([scriptblock]$Build) {
    $previous = $env:ContinuousIntegrationBuild
    $env:ContinuousIntegrationBuild = 'true'
    try { & $Build } finally { $env:ContinuousIntegrationBuild = $previous }
}

$runnable = $true
if (!$mac) {
    $kitRoot = Join-Path $checkout '.relate/bundle-kits'
    $kitDirectory = Join-Path $kitRoot ([Guid]::NewGuid().ToString('N'))
    $kitArguments = @{ RuntimeIdentifier = $RuntimeIdentifier; OutputDirectory = $kitDirectory; ReplayOnly = $true }
    if ($AllowDirtySource) { $kitArguments.AllowDirtySource = $true }
    $kitResult = Invoke-Build { & (Join-Path $PSScriptRoot 'Build-ReplayKit.ps1') @kitArguments }
    $kit = ($kitResult | Out-String | ConvertFrom-Json).KitDirectory
    try {
        [void][IO.Directory]::CreateDirectory($stage)
        if ($RuntimeIdentifier -eq 'win-x64') {
            # The app at the top, as Constellate.exe: the apphost finds Constellate.App.dll beside it under any name.
            Copy-Item -Path (Join-Path $kit 'app/*') -Destination $stage -Recurse
            Rename-Item -LiteralPath (Join-Path $stage 'Constellate.App.exe') -NewName 'Constellate.exe'
            Remove-LibrarySymbols $stage
            foreach ($file in @('Start-Live.cmd', 'Start-Live.ps1')) {
                Write-Text (Join-Path $stage $file) (Get-Content -LiteralPath (Join-Path $PSScriptRoot "bundle/$file") -Raw)
            }
            Write-Text (Join-Path $stage 'START-HERE.txt') (Get-Content -LiteralPath (Join-Path $PSScriptRoot 'bundle/START-HERE-windows.txt') -Raw)
        } else {
            Copy-Item -LiteralPath (Join-Path $kit 'app') -Destination (Join-Path $stage 'app') -Recurse
            Remove-LibrarySymbols (Join-Path $stage 'app')
            Add-Script (Join-Path $stage 'constellate')
            Write-Text (Join-Path $stage 'START-HERE.txt') (Get-Content -LiteralPath (Join-Path $PSScriptRoot 'bundle/START-HERE-linux.txt') -Raw)
        }
        # relate/: the pinned binary, releases.json and the proof query, as the kit builder checked and placed them.
        Copy-Item -LiteralPath (Join-Path $kit 'relate') -Destination (Join-Path $stage 'relate') -Recurse
        Copy-Item -LiteralPath (Join-Path $kit 'notices') -Destination (Join-Path $stage 'notices') -Recurse
        Copy-Item -LiteralPath (Join-Path $kit 'dependency-notices.json') -Destination (Join-Path $stage 'notices/dependency-notices.json')
        Copy-Tracked 'THIRD-PARTY-NOTICES.md' (Join-Path $stage 'notices/THIRD-PARTY-NOTICES.md')
        Add-Stores (Join-Path $stage 'stores')
    }
    finally { if (Test-Path -LiteralPath $kit) { Remove-Item -LiteralPath $kit -Recurse -Force } }
    $relate = Join-Path $stage "relate/$($release.asset)"
} else {
    $macBuild = Join-Path $output ".mac-build-$RuntimeIdentifier"
    if (Test-Path -LiteralPath $macBuild) { Remove-Item -LiteralPath $macBuild -Recurse -Force }
    $macArguments = @{ Runtime = $RuntimeIdentifier; OutputDirectory = $macBuild; Version = $Version }
    # A pinned binary already in tools/relate/bin is copied after its SHA-256 check; otherwise Get-Relate.ps1 fetches it.
    if (!(Test-Path -LiteralPath (Join-Path $checkout "tools/relate/bin/$($release.asset)"))) { $macArguments.FetchRelate = $true }
    try {
        Invoke-Build { & (Join-Path $checkout 'tools/macos/New-MacBundle.ps1') @macArguments | Out-Host }
        [void][IO.Directory]::CreateDirectory($stage)
        Move-Item -LiteralPath (Join-Path $macBuild "$RuntimeIdentifier/Constellate.app") -Destination (Join-Path $stage 'Constellate.app')
    }
    finally { if (Test-Path -LiteralPath $macBuild) { Remove-Item -LiteralPath $macBuild -Recurse -Force } }
    $app = Join-Path $stage 'Constellate.app'
    $resources = Join-Path $app 'Contents/Resources'
    Remove-LibrarySymbols (Join-Path $app 'Contents/MacOS')
    Add-Stores (Join-Path $resources 'stores')
    $relate = Join-Path $resources "relate/$($release.asset)"
    Add-Script (Join-Path $stage 'constellate')
    $chip, $other = if ($RuntimeIdentifier -eq 'osx-arm64') { 'Apple silicon (M1 and later)', 'Intel Macs (Constellate-osx-x64.zip)' }
        else { 'Intel Macs', 'Apple silicon (Constellate-osx-arm64.zip)' }
    $startHere = (Get-Content -LiteralPath (Join-Path $PSScriptRoot 'bundle/START-HERE-macos.txt') -Raw).
        Replace('__CHIP__', $chip).Replace('__OTHER__', $other).Replace('__RELATE__', $release.asset)
    $title = ($startHere -split "`r?`n")[0]
    $startHere = $startHere -replace '(?m)^=+$', ('=' * $title.Length)   # the title's underline, as long as the title
    Write-Text (Join-Path $stage 'START-HERE.txt') $startHere
    # The notices beside the app, written as Build-ReplayKit.ps1 writes them for the Windows and Linux downloads, from this
    # publish's Constellate.App.deps.json and the restored packages. The Copilot CLI's notices do not ship here, and QuestPDF
    # is refused, as in every download.
    $noticeScratch = Join-Path $output ".notices-$RuntimeIdentifier"
    try {
        Write-ReplayKitNotices -Checkout $checkout -Stage $stage -App 'Constellate.app/Contents/MacOS' `
            -Relate "Constellate.app/Contents/Resources/relate/$($release.asset)" -RuntimeIdentifier $RuntimeIdentifier `
            -Inventory 'notices/dependency-notices.json' -Scratch $noticeScratch -ReplayOnly
    }
    finally { if (Test-Path -LiteralPath $noticeScratch) { Remove-Item -LiteralPath $noticeScratch -Recurse -Force } }
    Copy-Tracked 'THIRD-PARTY-NOTICES.md' (Join-Path $stage 'notices/THIRD-PARTY-NOTICES.md')
    if ($onMac) {
        # Every file in Contents/MacOS, then the bundle, ad hoc, as macos-app.yml signs it. Not only the Mach-O files:
        # codesign refuses to sign a bundle while any file there is unsigned, and the managed .dll files live there too
        # (on 9 December: "code object is not signed at all, In subcomponent: ...ResponseCaching.dll"). A file that is not
        # Mach-O keeps its signature in extended attributes, which ditto's zip preserves. Relate stays in Resources
        # unsigned by us: the app checks it against the pinned upstream SHA-256, which a new signature would change.
        $executable = Join-Path $app 'Contents/MacOS/Constellate.App'
        foreach ($file in Get-ChildItem -LiteralPath (Join-Path $app 'Contents/MacOS') -File -Recurse) {
            if ($file.FullName -eq $executable) { continue }
            & codesign --force -s - $file.FullName
            if ($LASTEXITCODE -ne 0) { throw "codesign failed on $($file.Name)." }
        }
        & codesign --force -s - $app
        if ($LASTEXITCODE -ne 0) { throw 'codesign failed on Constellate.app.' }
        & codesign --verify --strict --verbose=2 $app
        if ($LASTEXITCODE -ne 0) { throw 'codesign --verify failed on Constellate.app.' }
    } else {
        $runnable = $false
        Write-Warning "$name was assembled off a Mac for a layout check: no executable bits, no signature of the bundle. It does not run; build it on a Mac."
    }
}

if (!(Test-Path -LiteralPath $relate -PathType Leaf) -or (Get-FileHash -LiteralPath $relate -Algorithm SHA256).Hash -ne $release.sha256) {
    throw "The download has no Relate binary matching the pinned SHA-256 at $relate."
}

# The archive holds the one folder. Unix modes survive in the tar.gz and, on a Mac, in ditto's zip.
if ($RuntimeIdentifier -eq 'linux-x64') {
    & tar -czf $archive -C $output $name
    if ($LASTEXITCODE -ne 0) { throw "tar exited with code $LASTEXITCODE." }
} elseif ($onMac -and $mac) {
    & ditto -c -k --sequesterRsrc --keepParent $stage $archive
    if ($LASTEXITCODE -ne 0) { throw "ditto exited with code $LASTEXITCODE." }
} else {
    [IO.Compression.ZipFile]::CreateFromDirectory($stage, $archive, [IO.Compression.CompressionLevel]::Optimal, $true)
}
$hash = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant()
# The format sha256sum -c and shasum -a 256 -c read.
[IO.File]::WriteAllText("$archive.sha256", "$hash  $([IO.Path]::GetFileName($archive))`n", $utf8)
$files = @(Get-ChildItem -LiteralPath $stage -File -Recurse)
$noticeReview = Get-Content -LiteralPath (Join-Path $stage 'notices/dependency-notices.json') -Raw | ConvertFrom-Json
[pscustomobject]@{
    Archive = $archive
    Bytes = (Get-Item -LiteralPath $archive).Length
    Sha256 = $hash
    Folder = $stage
    Files = $files.Count
    UnpackedBytes = ($files | Measure-Object -Property Length -Sum).Sum
    RuntimeIdentifier = $RuntimeIdentifier
    Runnable = $runnable
    # The notice review, as the download's notices/dependency-notices.json states it; release.yml stops on false.
    ReleaseReady = $noticeReview.ReleaseReady -eq $true
    OpenNotices = @($noticeReview.Unresolved)
}
