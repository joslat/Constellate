[CmdletBinding()]
param(
    # One bundle per chip: Apple silicon and Intel (docs/cross-platform/rules.md, rule 17).
    [ValidateSet('osx-arm64', 'osx-x64')][string[]]$Runtime = @('osx-arm64', 'osx-x64'),
    [string]$OutputDirectory = (Join-Path $PSScriptRoot '../../.relate/macos'),
    [string]$Version = '0.1.0',
    # Download the pinned macOS Relate binary through tools/relate/Get-Relate.ps1, which checks its SHA-256 against
    # tools/relate/releases.json. Without it, a binary already in tools/relate/bin is used, or none is bundled.
    [switch]$FetchRelate
)
# Builds Constellate.app from `dotnet publish -r osx-arm64` and `-r osx-x64`, self-contained:
#   Constellate.app/Contents/MacOS       the published app (AppContext.BaseDirectory; the recording ships in Story/)
#   Constellate.app/Contents/Info.plist  tools/macos/Info.plist with the version and, when built, the icon
#   Constellate.app/Contents/Resources   AppIcon.icns, and relate/<asset>, where the app looks for Relate in a bundle
# Relate sits in Resources, not MacOS, so that signing the bundle never rewrites it: the app checks Relate against the
# pinned upstream SHA-256 before it starts it. Nothing is signed here; .github/workflows/macos-app.yml signs.
# On Windows the bundle is assembled but the executable bit and the icon need a Mac (chmod, sips, iconutil).
$ErrorActionPreference = 'Stop'
$checkout = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$project = Join-Path $checkout 'src/Constellate.App/Constellate.App.csproj'
$executable = 'Constellate.App'   # the project's AssemblyName and the plist's CFBundleExecutable
$output = [IO.Path]::GetFullPath($OutputDirectory)
$manifest = Get-Content -LiteralPath (Join-Path $checkout 'tools/relate/releases.json') -Raw | ConvertFrom-Json
$plistTemplate = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'Info.plist') -Raw
$onMac = [Runtime.InteropServices.RuntimeInformation]::IsOSPlatform([Runtime.InteropServices.OSPlatform]::OSX)
if ($Version -notmatch '^\d+(\.\d+){0,2}$') { throw "The bundle version must be one to three numbers, such as 0.1.0: $Version" }

foreach ($rid in $Runtime) {
    $root = Join-Path $output $rid
    $publish = Join-Path $root 'publish'
    $app = Join-Path $root 'Constellate.app'
    foreach ($old in @($publish, $app)) { if (Test-Path -LiteralPath $old) { Remove-Item -LiteralPath $old -Recurse -Force } }

    # The Copilot CLI stays out: the macOS path is the replay and Claude Code, as demo/replay.ps1 builds it.
    # One build node, as Build-ReplayKit.ps1 publishes: two variants of a referenced project (with and without the RID)
    # otherwise write the same obj/ file at the same time (CS2012, seen on Windows on 8 December).
    & dotnet publish $project -c Release -r $rid --self-contained true -p:UseAppHost=true -p:PublishSingleFile=false `
        -p:CopilotSkipCliDownload=true -p:CopilotCliBinaryPath= -m:1 -o $publish
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish -r $rid exited with code $LASTEXITCODE." }
    if (-not (Test-Path -LiteralPath (Join-Path $publish $executable) -PathType Leaf)) { throw "The publish output has no $executable executable." }

    $contents = Join-Path $app 'Contents'
    $macos = Join-Path $contents 'MacOS'
    $resources = Join-Path $contents 'Resources'
    New-Item -ItemType Directory -Force $macos, $resources | Out-Null
    Copy-Item -Path (Join-Path $publish '*') -Destination $macos -Recurse

    # The icon: the app's own 128-pixel mark, at its own sizes and below (never scaled up). Needs sips and iconutil.
    $iconKey = ''
    $mark = Join-Path $checkout 'src/Constellate.App/Assets/Constellate.png'
    if ($onMac -and (Get-Command iconutil -ErrorAction SilentlyContinue) -and (Test-Path -LiteralPath $mark)) {
        $set = Join-Path $root 'AppIcon.iconset'
        New-Item -ItemType Directory -Force $set | Out-Null
        foreach ($entry in @(@('icon_16x16', 16), @('icon_16x16@2x', 32), @('icon_32x32', 32), @('icon_32x32@2x', 64), @('icon_128x128', 128))) {
            & sips -z $entry[1] $entry[1] $mark --out (Join-Path $set "$($entry[0]).png") | Out-Null
            if ($LASTEXITCODE -ne 0) { throw "sips could not size the icon to $($entry[1]) pixels." }
        }
        & iconutil -c icns $set -o (Join-Path $resources 'AppIcon.icns')
        if ($LASTEXITCODE -ne 0) { throw 'iconutil could not build AppIcon.icns.' }
        $iconKey = '<key>CFBundleIconFile</key><string>AppIcon</string>'
    }
    else { Write-Warning "$rid has no AppIcon.icns: sips and iconutil run only on a Mac." }
    $plist = $plistTemplate.Replace('__VERSION__', $Version).Replace('<!--__ICON__-->', $iconKey)
    [IO.File]::WriteAllText((Join-Path $contents 'Info.plist'), $plist, [Text.UTF8Encoding]::new($false))

    # Relate, where the app looks for it in a bundle (Contents/Resources/relate), checked against the pinned SHA-256.
    $asset = $manifest.platforms.$rid
    if (-not $asset) { throw "tools/relate/releases.json pins no Relate binary for $rid." }
    $relateFolder = Join-Path $resources 'relate'
    $pinned = Join-Path $checkout "tools/relate/bin/$($asset.asset)"
    if ($FetchRelate) {
        & (Join-Path $checkout 'tools/relate/Get-Relate.ps1') -Platform $rid -OutputDirectory $relateFolder | Write-Host
    }
    elseif (Test-Path -LiteralPath $pinned -PathType Leaf) {
        if ((Get-FileHash -LiteralPath $pinned -Algorithm SHA256).Hash -ne $asset.sha256) { throw "$pinned does not match the pinned SHA-256." }
        New-Item -ItemType Directory -Force $relateFolder | Out-Null
        Copy-Item -LiteralPath $pinned -Destination $relateFolder
    }
    else {
        Write-Warning ("$rid bundles no Relate: tools/relate/bin/$($asset.asset) is not here and -FetchRelate was not given. " +
            'The app will say that the pinned Relate binary is unavailable.')
    }

    if ($onMac) {
        & chmod '+x' (Join-Path $macos $executable)
        $bundled = Join-Path $relateFolder $asset.asset
        if (Test-Path -LiteralPath $bundled) { & chmod '+x' $bundled }
        & plutil -lint (Join-Path $contents 'Info.plist')
        if ($LASTEXITCODE -ne 0) { throw 'Info.plist is not a valid property list.' }
    }
    else { Write-Warning "$rid was assembled off a Mac: set the executable bit (chmod +x) and sign it on a Mac before it runs." }
    Write-Output $app
}
