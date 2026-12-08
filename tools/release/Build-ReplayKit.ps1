#Requires -Version 7.4
[CmdletBinding()]
param([string]$RuntimeIdentifier, [string]$OutputDirectory, [switch]$AllowDirtySource, [switch]$ReplayOnly)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'ReplayKit.Common.ps1')
. (Join-Path $PSScriptRoot 'ReplayKit.Notices.ps1')
[Environment]::CurrentDirectory = (Get-Location).ProviderPath
$checkout = Assert-ReplayKitRealPath ([IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..')))
$nativeRid = Get-ReplayKitNativeRid
if (-not $RuntimeIdentifier) { $RuntimeIdentifier = $nativeRid }
$releaseFile = Join-Path $checkout 'tools/relate/releases.json'
$releases = Get-Content -LiteralPath $releaseFile -Raw -Encoding UTF8 | ConvertFrom-Json -AsHashtable
if ($releases.version -cne '1.0.1') { throw 'This qualification builder requires the reviewed Relate1.0.1 pin.' }
if (-not $releases.platforms.ContainsKey($RuntimeIdentifier) -or $RuntimeIdentifier -cne $nativeRid) { throw 'Choose a pinned RID matching the native OS/architecture. Cross-publish/emulation is not qualified by this tool.' }
if ($ReplayOnly -and $RuntimeIdentifier -cnotin @('win-x64','linux-x64')) { throw 'Replay-only kits currently support Windows x64 and Linux x64.' }
[void](Get-ReplayKitNoticePins $checkout)   # every pinned notice matches its SHA-256 before anything is built
if (-not $OutputDirectory) { $OutputDirectory = Join-Path $checkout ('.relate/replay-kits/' + [Guid]::NewGuid().ToString('N')) }
$target = Assert-ReplayKitRealPath ([IO.Path]::GetFullPath($OutputDirectory))
$ownedRoot = Join-Path $checkout '.relate'
if (-not (Test-ReplayKitInside $target $ownedRoot) -or [IO.File]::Exists($target) -or [IO.Directory]::Exists($target)) { throw 'Choose a new output directory inside the checkout ignored .relate directory.' }

$git = (Get-Command git -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
$dotnet = (Get-Command dotnet -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
function Git-Text([string[]]$Arguments) {
    $result = Invoke-ReplayKitProcess $git (@('-c', 'core.quotepath=false', '-C', $checkout) + $Arguments) $checkout ([TimeSpan]::FromMinutes(1)) -ResolveTrustedTool
    if ($result.Exit -ne 0) { throw 'Cannot inspect source identity.' }
    return $result.Output
}
function Ordinal-Paths([string[]]$Paths) {
    $unique = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($path in $Paths) { [void]$unique.Add($path) }
    [string[]]$ordered = @($unique)
    [Array]::Sort($ordered, [StringComparer]::Ordinal)
    return $ordered
}
function Source-Inputs {
    $roots = @('src','fixture','demo','tools/relate','tools/release','Directory.*','NuGet.Config','nuget.config','global.json','Constellate.slnx','LICENSE','docs/reuse.md')
    [string[]]$paths = @(Ordinal-Paths ((Git-Text (@('ls-files','-z','--cached','--others','--exclude-standard','--') + $roots)).Split([char]0, [StringSplitOptions]::RemoveEmptyEntries)))
    foreach ($relative in $paths) {
        $path = Get-ReplayKitFile $checkout $relative
        [pscustomobject]@{ Path=$relative; Bytes=[IO.FileInfo]::new($path).Length; Sha256=(Get-FileHash -LiteralPath $path).Hash }
    }
}
function Source-Identity {
    $head = (Git-Text @('rev-parse','HEAD')).Trim()
    if ($head -cnotmatch '^[0-9a-f]{40}$') { throw 'Invalid source revision.' }
    $status = Git-Text @('status','--porcelain=v1','-z','--untracked-files=all')
    $paths = @(Ordinal-Paths (((Git-Text @('diff','--name-only','-z','HEAD')) + (Git-Text @('ls-files','-z','--others','--exclude-standard'))).Split([char]0, [StringSplitOptions]::RemoveEmptyEntries)))
    $facts = @($paths | ForEach-Object { $file=Get-ReplayKitFile $checkout $_; [pscustomobject]@{Path=$_; Sha256=(Get-FileHash -LiteralPath $file).Hash} })
    return [ordered]@{Revision=$head; StatusSha256=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($status))); DirtyPaths=$facts}
}
$sourceIdentity = Source-Identity
$revision = $sourceIdentity.Revision
$dirtyFacts = @($sourceIdentity.DirtyPaths)
if ($dirtyFacts.Count -and -not $AllowDirtySource) { throw 'Source is dirty. Use explicit -AllowDirtySource only for a qualification kit with recorded input hashes.' }
$inputs = @(Source-Inputs)
$publicSourcePaths = @('demo/checkpoint-story.events.jsonl','demo/recordings/first-live-claude/README.md','demo/recordings/first-live-claude/events.json','demo/recordings/first-live-claude/manifest.json','demo/recordings/first-live-claude/source-evidence/importer-r1.cs.txt','demo/recordings/first-live-claude/source-evidence/importer-r2.cs.txt','demo/recordings/first-live-claude/source-evidence/summary-export.cs.txt')
[string[]]$sourceStory = @('demo/checkpoint-story.events.jsonl') + @(Get-ReplayKitInventory (Join-Path $checkout 'demo/recordings/first-live-claude') | ForEach-Object { 'demo/recordings/first-live-claude/' + $_.Path })
[Array]::Sort($sourceStory,[StringComparer]::Ordinal)
if (($sourceStory|ConvertTo-Json -Compress) -cne ($publicSourcePaths|ConvertTo-Json -Compress)) { throw 'Unexpected source Story files; only the seven reviewed public inputs may be packaged.' }
$sdk = Invoke-ReplayKitProcess $dotnet @('--version') $checkout ([TimeSpan]::FromMinutes(1)) -ResolveTrustedTool
if ($sdk.Exit -ne 0) { throw 'Cannot identify the SDK.' }

# Output refusal and source/RID validation happen before creating any build/staging directory.
$parent = [IO.Path]::GetDirectoryName($target)
[void][IO.Directory]::CreateDirectory($parent)
[void](Assert-ReplayKitRealPath $parent)
$nonce = [Guid]::NewGuid().ToString('N')
$stage = $target + '.partial-' + $nonce
if ([IO.File]::Exists($stage) -or [IO.Directory]::Exists($stage)) { throw 'Staging destination already exists.' }
[void][IO.Directory]::CreateDirectory($stage)
$logRoot = Join-Path $ownedRoot ('replay-kit-builds/' + $nonce)
[void][IO.Directory]::CreateDirectory($logRoot)
$incomplete = Join-Path $stage '.incomplete'
[IO.File]::WriteAllText($incomplete, 'Qualification build in progress; not a completed kit.')
$app = Join-Path $stage 'app'
$utf8 = [Text.UTF8Encoding]::new($false)
try {
    $publishArguments = @('publish','src/Constellate.App/Constellate.App.csproj','-c','Release','-r',$RuntimeIdentifier,'--self-contained','true','--nologo','-m:1','-nr:false','-p:UseSharedCompilation=false','-p:PublishSingleFile=false','-p:PublishTrimmed=false','-p:PublishAot=false','--output',$app)
    if ($ReplayOnly) { $publishArguments += @('-p:CopilotSkipCliDownload=true','-p:CopilotCliBinaryPath=') }
    $published = Invoke-ReplayKitProcess $dotnet $publishArguments $checkout ([TimeSpan]::FromMinutes(20)) -ResolveTrustedTool
    $publishFailure = $null
    if ($published.Exit -ne 0) {
        $publishFailure = [InvalidOperationException]::new("Publish failed with original exit $($published.Exit); incomplete staging is retained.")
        $publishFailure.Data['PublishExit'] = $published.Exit
    }
    try {
        [IO.File]::WriteAllText((Join-Path $logRoot 'publish.stdout.log'), $published.Output, $utf8)
        [IO.File]::WriteAllText((Join-Path $logRoot 'publish.stderr.log'), $published.Error, $utf8)
        [IO.File]::WriteAllText((Join-Path $logRoot 'publish.exit'), [string]$published.Exit, $utf8)
    }
    catch {
        if ($publishFailure) {
            $publishFailure.Data['PublishLogFailure'] = $_.Exception.GetType().FullName
            throw $publishFailure
        }
        throw
    }
    if ($publishFailure) { throw $publishFailure }
    $appHost = 'app/Constellate.App' + $(if ($RuntimeIdentifier.StartsWith('win-')) { '.exe' } else { '' })
    [void](Get-ReplayKitFile $stage $appHost)

    $relateDirectory = Join-Path $stage 'relate'
    [void][IO.Directory]::CreateDirectory($relateDirectory)
    $previousBinary = [Environment]::GetEnvironmentVariable('CONSTELLATE_RELATE_BINARY')
    try {
        [void](Assert-ReplayKitRealPath (Join-Path $checkout ('tools/relate/bin/' + $releases.platforms[$RuntimeIdentifier].asset)))
        & (Join-Path $checkout 'tools/relate/Get-Relate.ps1') -Platform $RuntimeIdentifier *> (Join-Path $logRoot 'relate-acquisition.log')
        $selectedBinary = Assert-ReplayKitRealPath $env:CONSTELLATE_RELATE_BINARY
        $release = $releases.platforms[$RuntimeIdentifier]
        if (-not $selectedBinary -or (Get-FileHash -LiteralPath $selectedBinary).Hash -cne $release.sha256.ToUpperInvariant()) { throw 'Pinned Relate acquisition differs.' }
        Copy-Item -LiteralPath $selectedBinary -Destination (Join-Path $relateDirectory $release.asset)
    }
    finally { [Environment]::SetEnvironmentVariable('CONSTELLATE_RELATE_BINARY', $previousBinary) }
    Copy-Item -LiteralPath $releaseFile -Destination (Join-Path $relateDirectory 'releases.json')

    $publicInputs = @()
    foreach ($relative in $publicSourcePaths) {
        $packaged = if ($relative -ceq 'demo/checkpoint-story.events.jsonl') { 'app/Story/checkpoint-story.events.jsonl' } else { 'app/Story/' + $relative.Substring('demo/'.Length) }
        $source = Get-ReplayKitFile $checkout $relative
        $copy = Get-ReplayKitFile $stage $packaged
        $hash = (Get-FileHash -LiteralPath $source).Hash
        if ((Get-FileHash -LiteralPath $copy).Hash -cne $hash) { throw 'Published public replay input bytes differ.' }
        $publicInputs += [pscustomobject]@{ Source=$relative; Path=$packaged; Sha256=$hash }
    }
    $publishedStory = @(Get-ReplayKitInventory (Join-Path $app 'Story'))
    if ($publishedStory.Count -ne $publicInputs.Count) { throw 'Published Story contains unexpected or missing files.' }
    for ($index=0; $index -lt $publicInputs.Count; $index++) {
        if (('app/Story/' + $publishedStory[$index].Path) -cne $publicInputs[$index].Path -or $publishedStory[$index].Sha256 -cne $publicInputs[$index].Sha256) { throw 'Published Story scope/bytes differ from the seven reviewed public inputs.' }
    }

    $proofSource = Get-ReplayKitFile $checkout 'demo/checkpoint-proof.cypher'
    $proofPath = Join-Path $relateDirectory 'checkpoint-proof.cypher'
    [IO.File]::Copy($proofSource, $proofPath, $false)
    if ((Get-FileHash -LiteralPath $proofPath).Hash -cne (Get-FileHash -LiteralPath $proofSource).Hash) {
        throw 'The packaged checkpoint proof differs from its source.'
    }

    Write-ReplayKitNotices -Checkout $checkout -Stage $stage -App 'app' -Relate ('relate/' + $release.asset) -RuntimeIdentifier $RuntimeIdentifier `
        -Inventory 'dependency-notices.json' -Scratch $logRoot -ReplayOnly:$ReplayOnly
    $profileNote = if ($ReplayOnly) {
        "Replay-only profile. The managed Copilot SDK is included. The downloaded Copilot CLI is omitted.$([Environment]::NewLine)"
    } else { '' }
    $nativePrerequisites = if ($RuntimeIdentifier -ceq 'win-x64') {
        "The Relate binary needs the Windows Visual C++ v14 x64 runtime.$([Environment]::NewLine)"
    } elseif ($RuntimeIdentifier.StartsWith('linux-')) {
        "The Linux kit needs glibc 2.39 or newer and the .NET system libraries, including ICU. On Ubuntu 24.04, ICU is available as libicu74.$([Environment]::NewLine)" +
        "The Linux desktop also needs Fontconfig (libfontconfig.so.1, from the libfontconfig1 package on Ubuntu and Debian).$([Environment]::NewLine)"
    } elseif ($RuntimeIdentifier.StartsWith('osx-')) {
        "Use macOS 15 or newer with the kit for your CPU architecture. The bundled QuestPDF libraries declare a macOS 15.0 deployment target.$([Environment]::NewLine)"
    } else { '' }
    $replayInstructions = if ($RuntimeIdentifier.StartsWith('win-')) {
        @'
### See the recording

Extract the entire ZIP to a folder, then double-click **Open-Replay.cmd** in the
extracted folder. Workspace shows the recorded passing check. Select **Timeline**
on the left, then select the red square with an X in the **Importer** lane.
**Inspector** shows 23 rows and identifies row 17 as missing. The arrow at the
top right opens Inspector if it is collapsed.

Choose **History Waiting** below Timeline to see the proposal before approval.
Use the center triangle below the slider (**Play recording**) to play forward.
At the end, choose **History Passing** at the bottom right of the center pane,
then **Inspect recorded sentence** in Inspector to see the wording linked to
the 24-row result.

### Verify from the terminal

Recorded observations (22 events; original declared provenance retained). Paste this block into PowerShell from the kit directory.

```powershell
& {
    param([switch]$Authored)
    $tempName = 'constellate-replay-' + [Guid]::NewGuid().ToString('N')
    $runtime = [IO.Directory]::CreateDirectory((Join-Path ([IO.Path]::GetTempPath()) $tempName)).FullName
    $stdout = Join-Path $runtime 'replay.json'
    $stderr = Join-Path $runtime 'replay.stderr'
    $scenarioArguments = if ($Authored) { '--events ./app/Story/checkpoint-story.events.jsonl' }
        else { '--recording ./app/Story/recordings/first-live-claude/manifest.json' }
    $arguments = '--verify-replay {0} --relate-binary ./relate/__RELATE_ASSET__ --moment Passing --replay-root "{1}"' -f $scenarioArguments,(Join-Path $runtime 'replay')
    $process = Start-Process -FilePath './app/Constellate.App.exe' -ArgumentList $arguments -WorkingDirectory (Get-Location).Path `
        -WindowStyle Hidden -Wait -PassThru -RedirectStandardOutput $stdout -RedirectStandardError $stderr
    Get-Content -LiteralPath $stdout -Raw
    if ((Get-Item -LiteralPath $stderr).Length) { Write-Warning (Get-Content -LiteralPath $stderr -Raw).Trim() }
    if ($process.ExitCode -ne 0) { throw "Constellate replay exited $($process.ExitCode)." }
}
```

For the authored design preview (21 events), append `-Authored` after the closing `}`.
'@.Replace('__RELATE_ASSET__', $release.asset)
    } else {
        $posixReplay = @'
(
    set -eu
    temp_root=$(cd /tmp && pwd -P)
    runtime=$(mktemp -d "$temp_root/constellate-replay.XXXXXX")
    ./app/Constellate.App --verify-replay __STORY__ \
        --relate-binary ./relate/__RELATE_ASSET__ --moment Passing --replay-root "$runtime/replay"
)
'@.Replace('__RELATE_ASSET__', $release.asset)
        $recordedReplay = $posixReplay.Replace('__STORY__', '--recording ./app/Story/recordings/first-live-claude/manifest.json')
        $authoredReplay = $posixReplay.Replace('__STORY__', '--events ./app/Story/checkpoint-story.events.jsonl')
        @"
Paste either block into a shell from the kit directory. Each run creates a fresh replay directory under the system temporary directory.

Recorded observations (22 events; original declared provenance retained):
``````sh
$recordedReplay
``````

Authored design preview (21 events):
``````sh
$authoredReplay
``````
"@
    }
    $run = @"
# Constellate qualification replay kit

This kit is for internal qualification. Frozen release and redistribution review remain open.
The .NET runtime is included. Native library requirements vary by target.
$($profileNote)$($nativePrerequisites)The optional repository builder/verifier scripts require PowerShell 7.4 or newer.
Run the native app from this directory; no SDK, harness, account or API key is used by verification.

$replayInstructions

Both verification routes are headless and make no model calls. Each reports its
origin, event count, 24 passing rows, UiInitialized=false and the Relate process
ID. The app closes that process before exit. The recorded route traces the saved
human approval. The authored preview traces the sentence supplied by its fixture.

To inspect the graph in a separately supplied recorded checkpoint .rl snapshot,
run the command for your shell from the kit with the path to that snapshot.

``````powershell
./relate/$($release.asset) query (Get-Content ./relate/checkpoint-proof.cypher -Raw) --database ./checkpoint-story.rl --read-only --jsonl --no-agent-mode --timeout 15s
``````

``````sh
./relate/$($release.asset) query "`$(cat ./relate/checkpoint-proof.cypher)" --database ./checkpoint-story.rl --read-only --jsonl --no-agent-mode --timeout 15s
``````

The row traces the before and after checks, earlier-rule recipients, Fixer delivery, separate Control rule and the exact recorded approval.
Relate source dependency notices are in notices/Relate/1.0.1/source-dependency-notices.zip, with an inventory indexed by target.
See dependency-notices.json and notices/: unresolved inventories block redistribution readiness. No final H4/H5/H6/H10/macOS/B7/freeze/release acceptance is implied.
"@
    [IO.File]::WriteAllText((Join-Path $stage 'RUN.md'), $run, $utf8)
    if ($RuntimeIdentifier -ceq 'win-x64') {
        $launcher = Get-ReplayKitFile $checkout 'tools/release/Open-PackagedReplay.cmd'
        [IO.File]::Copy($launcher, (Join-Path $stage 'Open-Replay.cmd'), $false)
    }
    $after = @(Source-Inputs)
    if (($inputs|ConvertTo-Json -Depth 5 -Compress) -cne ($after|ConvertTo-Json -Depth 5 -Compress)) { throw 'Source/build inputs changed during publish.' }
    $manifest = [ordered]@{SchemaVersion=1; Purpose='H11 qualification'; ReleaseReady=$false; RuntimeIdentifier=$RuntimeIdentifier; CreatedUtc=[DateTimeOffset]::UtcNow.ToString('O'); Source=[ordered]@{Revision=$revision; Clean=($dirtyFacts.Count -eq 0); StatusSha256=$sourceIdentity.StatusSha256; DirtyPaths=$dirtyFacts; BuildInputs=$inputs}; Build=[ordered]@{Sdk=$sdk.Output.Trim(); SelfContained=$true; FolderBased=$true; PublishExit=$published.Exit; OS=[Runtime.InteropServices.RuntimeInformation]::OSDescription}; AppHost=$appHost; Relate=[ordered]@{Version=$releases.version; Path='relate/'+$release.asset; Sha256=$release.sha256.ToUpperInvariant()}; PublicInputs=$publicInputs; Files=@(Get-ReplayKitInventory $stage @('.incomplete'))}
    if ($ReplayOnly) { $manifest.Build.Profile = 'replay-only' }
    [IO.File]::WriteAllText((Join-Path $stage 'kit.manifest.json'), ($manifest|ConvertTo-Json -Depth 14), $utf8)
    $finalIdentity = Source-Identity
    if (($sourceIdentity|ConvertTo-Json -Depth 6 -Compress) -cne ($finalIdentity|ConvertTo-Json -Depth 6 -Compress)) { throw 'Source HEAD/status/dirty-file identity changed; incomplete staging is not promoted.' }
    if ([IO.File]::Exists($target) -or [IO.Directory]::Exists($target)) { throw 'Output destination appeared during build; retained staging is not promoted.' }
    Remove-Item -LiteralPath $incomplete -Force
    [IO.Directory]::Move($stage,$target)
    [pscustomobject]@{KitDirectory=$target; ManifestSha256=(Get-FileHash -LiteralPath (Join-Path $target 'kit.manifest.json')).Hash; RuntimeIdentifier=$RuntimeIdentifier; ReleaseReady=$false; PublishExit=$published.Exit; SourceRevision=$revision; SourceClean=($dirtyFacts.Count -eq 0); PayloadFiles=$manifest.Files.Count} | ConvertTo-Json -Depth 4
}
catch {
    # Failure diagnostics must not replace the original publish/integrity error.
    try { [IO.File]::WriteAllText((Join-Path $logRoot 'failed.txt'), 'Build failed; partial staging is not a complete kit. Original error is propagated.', $utf8) }
    catch { # Preserve the original error even when diagnostics cannot be written.
    }
    throw
}
