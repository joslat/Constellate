#Requires -Version 7.4
[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$KitDirectory,
    [Parameter(Mandatory=$true)][ValidatePattern('^[A-Fa-f0-9]{64}$')][string]$ManifestSha256
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'ReplayKit.Common.ps1')
[Environment]::CurrentDirectory = (Get-Location).ProviderPath
$kit = Assert-ReplayKitRealPath ([IO.Path]::GetFullPath($KitDirectory))
if (-not [IO.Directory]::Exists($kit)) { throw 'Kit directory is missing.' }
if ([IO.File]::Exists((Join-Path $kit '.incomplete')) -or [IO.Path]::GetFileName($kit) -match '\.partial-[0-9a-f]{32}$') { throw 'Incomplete staging is not a completed kit.' }
$manifestPath = Get-ReplayKitFile $kit 'kit.manifest.json'
if ((Get-FileHash -LiteralPath $manifestPath).Hash -cne $ManifestSha256.ToUpperInvariant()) { throw 'Kit manifest does not match the caller-supplied checksum.' }
$manifest = Get-Content -LiteralPath $manifestPath -Raw -Encoding UTF8 | ConvertFrom-Json -AsHashtable
$rid = Get-ReplayKitNativeRid
if ($manifest.SchemaVersion -ne 1 -or $manifest.Purpose -cne 'H11 qualification' -or $manifest.ReleaseReady -ne $false -or $manifest.RuntimeIdentifier -cne $rid -or $manifest.Build.SelfContained -ne $true -or $manifest.Build.FolderBased -ne $true -or $manifest.Build.PublishExit -ne 0) { throw 'Unsupported or incomplete native qualification kit.' }
$expectedApp = 'app/Constellate.App' + $(if ($rid.StartsWith('win-')) { '.exe' } else { '' })
if ($manifest.AppHost -cne $expectedApp) { throw 'Unexpected native app entry point.' }
$appHost = Get-ReplayKitFile $kit $expectedApp

function Assert-Payload {
    $actual = @(Get-ReplayKitInventory $kit @('kit.manifest.json'))
    $declared = @($manifest.Files)
    if ($actual.Count -ne $declared.Count -or $actual.Count -eq 0) { throw 'Kit payload count differs.' }
    $names = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    for ($index=0; $index -lt $declared.Count; $index++) {
        $entry = $declared[$index]
        if (-not $names.Add([string]$entry.Path) -or $entry.Sha256 -cnotmatch '^[A-F0-9]{64}$' -or [long]$entry.Bytes -lt 0) { throw 'Invalid or duplicate payload entry.' }
        [void](Get-ReplayKitFile $kit $entry.Path)
        if ($actual[$index].Path -cne $entry.Path -or $actual[$index].Bytes -ne $entry.Bytes -or $actual[$index].Sha256 -cne $entry.Sha256) { throw 'Kit payload path/order/size/hash differs.' }
    }
    if ((Get-FileHash -LiteralPath $manifestPath).Hash -cne $ManifestSha256.ToUpperInvariant()) { throw 'Kit manifest changed.' }
}
Assert-Payload
$notice = Get-Content -LiteralPath (Get-ReplayKitFile $kit 'dependency-notices.json') -Raw -Encoding UTF8 | ConvertFrom-Json -AsHashtable
if ($manifest.Build.ContainsKey('Profile') -or $notice.ContainsKey('Profile') -or $notice.ContainsKey('DownloadedCopilotCli')) {
    if ($manifest.Build.Profile -isnot [string] -or $manifest.Build.Profile -cne 'replay-only' -or
        $notice.Profile -isnot [string] -or $notice.Profile -cne 'replay-only' -or
        $notice.DownloadedCopilotCli -isnot [string] -or $notice.DownloadedCopilotCli -cne 'omitted' -or
        $notice.ReleaseReady -isnot [bool] -or !$notice.ContainsKey('Unresolved') -or
        $notice.ReleaseReady -ne (@($notice.Unresolved | Where-Object { $null -ne $_ }).Count -eq 0) -or
        @($notice.BundledComponents | Where-Object { $_.Id -ieq 'GitHub.Copilot.CLI' -or $_.IntroducedBy -like 'GitHub.Copilot.CLI/*' }).Count) {
        throw 'Replay-only notice inventory differs from its build profile.'
    }
    $deps = Get-Content -LiteralPath (Get-ReplayKitFile $kit 'app/Constellate.App.deps.json') -Raw -Encoding UTF8 | ConvertFrom-Json -AsHashtable
    $appInventory = @(foreach ($entry in $manifest.Files) {
        if ($entry.Path.StartsWith('app/', [StringComparison]::OrdinalIgnoreCase)) {
            @{Path=$entry.Path.Substring(4); Sha256=$entry.Sha256}
        }
    })
    Assert-ReplayKitReplayOnlyPayload $appInventory $deps $rid
}
$pinned = Get-Content -LiteralPath (Get-ReplayKitFile $kit 'relate/releases.json') -Raw -Encoding UTF8 | ConvertFrom-Json -AsHashtable
if ($pinned.version -cne '1.0.1' -or -not $pinned.platforms.ContainsKey($rid)) { throw 'Unsupported pinned Relate release.' }
$release = $pinned.platforms[$rid]
$relatePath = 'relate/' + $release.asset
if ($manifest.Relate.Version -cne $pinned.version -or $manifest.Relate.Path -cne $relatePath -or $manifest.Relate.Sha256 -cne $release.sha256.ToUpperInvariant()) { throw 'Relate declaration differs from the bundled pin.' }
$relate = Get-ReplayKitFile $kit $relatePath
if ((Get-FileHash -LiteralPath $relate).Hash -cne $release.sha256.ToUpperInvariant()) { throw 'Bundled Relate checksum differs.' }
$expectedInputs = @('app/Story/checkpoint-story.events.jsonl','app/Story/recordings/first-live-claude/README.md','app/Story/recordings/first-live-claude/events.json','app/Story/recordings/first-live-claude/manifest.json','app/Story/recordings/first-live-claude/source-evidence/importer-r1.cs.txt','app/Story/recordings/first-live-claude/source-evidence/importer-r2.cs.txt','app/Story/recordings/first-live-claude/source-evidence/summary-export.cs.txt')
if (@($manifest.PublicInputs).Count -ne $expectedInputs.Count) { throw 'Public replay input scope differs.' }
foreach ($path in $expectedInputs) {
    $entries = @($manifest.PublicInputs | Where-Object { $_.Path -ceq $path })
    if ($entries.Count -ne 1 -or (Get-FileHash -LiteralPath (Get-ReplayKitFile $kit $path)).Hash -cne $entries[0].Sha256) { throw 'Published replay input bytes differ.' }
}
$storyFiles = @(Get-ReplayKitInventory (Join-Path $kit 'app/Story'))
if ($storyFiles.Count -ne $expectedInputs.Count) { throw 'Published Story has unexpected or missing files.' }
for ($index=0; $index -lt $storyFiles.Count; $index++) {
    if (('app/Story/' + $storyFiles[$index].Path) -cne $expectedInputs[$index]) { throw 'Published Story is not the exact seven public inputs.' }
}

function Assert-Witness($Actual, $Expected, [string]$Reason) {
    if (($Actual|ConvertTo-Json -Depth 20 -Compress) -cne ($Expected|ConvertTo-Json -Depth 20 -Compress)) { throw $Reason }
}
function Expected-ReplayWitness($Events, [long[]]$Sequences) {
    $selected = @()
    $kinds = @('CheckRecorded','InputNeeded','InputAnswered','ToolReturned','CheckRecorded')
    for ($index=0; $index -lt $Sequences.Count; $index++) {
        $found = @($Events | Where-Object { $_.Seq -eq $Sequences[$index] })
        if ($found.Count -ne 1 -or $found[0].Kind -cne $kinds[$index]) { throw 'Expected public replay witness is missing.' }
        $selected += $found[0]
    }
    $failed,$proposal,$approval,$read,$passed = $selected
    $support = @($proposal.Payload.SUPPORTED_BY)
    if ($support.Count -ne 1 -or $support[0] -cne $failed.Payload.Check.id -or $proposal.Payload.Revision.id -cne $approval.Payload.Revision.id -or $read.Payload.Revision.id -cne $approval.Payload.Revision.id) { throw 'Public replay provenance witnesses disagree.' }
    return [ordered]@{Check=$passed.Payload.Check.id; Trace=[ordered]@{Passed=$true; Artifact=$passed.Payload.Artifact.id; Session=$read.Session; Packet=$read.Payload.Packet.id; Revision=$approval.Payload.Revision.id; SaidBy=$approval.Payload.Interaction.author; Words=$approval.Payload.Interaction.text; ProposedBy=$proposal.Payload.PROPOSED_BY; Evidence=$failed.Payload.Check.id}}
}
function Source-Witness($Scene, $Receipt, $Metadata) {
    return [ordered]@{Seq=$Scene.Seq; SourceId=$Scene.SourceId; How=$Scene.How; Receipt=[ordered]@{Id=$Receipt.Id; Workspace=$Receipt.Workspace; SourceId=$Receipt.SourceId; Seq=$Receipt.Seq; State=$Receipt.State}; Metadata=[ordered]@{Projection=$Metadata.Projection; Export=$Metadata.Export; Late=$Metadata.Late}}
}
function Declaration-Witness([string]$EventsHash, $Source) {
    $versions = [ordered]@{}
    [string[]]$keys = @($Source.Versions.Keys); [Array]::Sort($keys,[StringComparer]::Ordinal)
    foreach ($key in $keys) { $versions[$key] = $Source.Versions[$key] }
    return [ordered]@{EventsSha256=$EventsHash; Source=[ordered]@{Commit=$Source.Commit; LaunchCommit=$Source.LaunchCommit; OriginalEventsSha256=$Source.OriginalEventsSha256; AcceptanceProofSha256=$Source.AcceptanceProofSha256; Versions=$versions; SelectedSeq=$Source.SelectedSeq; Limitations=$Source.Limitations}}
}
$authoredEvents = @(Get-Content -LiteralPath (Get-ReplayKitFile $kit $expectedInputs[0]) -Encoding UTF8 | ForEach-Object { $_|ConvertFrom-Json -AsHashtable })
$recordingManifest = Get-Content -LiteralPath (Get-ReplayKitFile $kit 'app/Story/recordings/first-live-claude/manifest.json') -Raw -Encoding UTF8 | ConvertFrom-Json -AsHashtable
$recordedSource = @(Get-Content -LiteralPath (Get-ReplayKitFile $kit 'app/Story/recordings/first-live-claude/events.json') -Raw -Encoding UTF8 | ConvertFrom-Json -AsHashtable)
$expectedAuthored = Expected-ReplayWitness $authoredEvents @(11,14,15,19,21)
$expectedRecorded = Expected-ReplayWitness @($recordedSource | ForEach-Object { $_.Event }) @(70,94,103,119,132)
$expectedSources = @($recordedSource | ForEach-Object { Source-Witness $_.Event $_.Receipt $_.Metadata })
# The packaged manifest uses camelCase; native report records use PascalCase. JSON
# -AsHashtable retains case-sensitive keys, so map the source declaration explicitly.
$declaredSource = $recordingManifest.source
$expectedSourceDeclaration = [ordered]@{
    Commit=$declaredSource.commit
    LaunchCommit=$declaredSource.launchCommit
    OriginalEventsSha256=$declaredSource.originalEventsSha256
    AcceptanceProofSha256=$declaredSource.acceptanceProofSha256
    Versions=$declaredSource.versions
    SelectedSeq=$declaredSource.selectedSeq
    Limitations=$declaredSource.limitations
}
$expectedDeclaration = Declaration-Witness $recordingManifest.eventsSha256 $expectedSourceDeclaration

# The verifier is tooling only; the two subprocesses below are the published apphost, not dotnet.
$sourceCheckout = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$excluded = @($kit)
if ([IO.File]::Exists((Join-Path $sourceCheckout 'Constellate.slnx'))) { $excluded += $sourceCheckout }
$runtimeRoot = New-ReplayKitRuntimeDirectory $excluded
$results = @()
foreach ($recorded in @($false,$true)) {
    $name = if ($recorded) { 'recorded' } else { 'authored' }
    $replayInput = Get-ReplayKitFile $kit $(if ($recorded) { 'app/Story/recordings/first-live-claude/manifest.json' } else { 'app/Story/checkpoint-story.events.jsonl' })
    $arguments = @('--verify-replay',$(if ($recorded) { '--recording' } else { '--events' }),$replayInput,'--relate-binary',$relate,'--moment','Passing','--replay-root',(Join-Path $runtimeRoot $name))
    $run = Invoke-ReplayKitProcess $appHost $arguments $runtimeRoot ([TimeSpan]::FromMinutes(3))
    [IO.File]::WriteAllText((Join-Path $runtimeRoot ($name+'.stdout.json')), $run.Output, [Text.UTF8Encoding]::new($false))
    [IO.File]::WriteAllText((Join-Path $runtimeRoot ($name+'.stderr.log')), $run.Error, [Text.UTF8Encoding]::new($false))
    if ($run.Exit -ne 0 -or $run.Error.Length) { throw 'Published native replay failed; original logs are retained in its fresh runtime directory.' }
    $report = $run.Output | ConvertFrom-Json -AsHashtable -Depth 100
    $trace = @($report.Provenance)
    $head = @($report.Heads | Where-Object { $_.Key -ceq 'import.checkpoint' })
    if ($report.UiInitialized -ne $false -or $report.Evidence.Check.Passed -ne $true -or $report.Evidence.Check.RowCount -ne 24 -or $report.Evidence.Check.FaultRow -ne 17 -or $report.Evidence.Check.Boundary -cne 'before' -or @($report.Evidence.Check.Missing).Count -ne 0 -or $trace.Count -ne 1 -or $head.Count -ne 1) { throw 'Published replay witnesses differ.' }
    if ($trace[0].Words -cne 'The importer must save each row and its checkpoint together.' -or $trace[0].Passed -ne $true -or $trace[0].SaidBy -cne 'you' -or $trace[0].Artifact -cne $report.Evidence.Artifact.Id -or $trace[0].Revision -cne $head[0].Head.Id -or $head[0].Head.Text -cne $trace[0].Words) { throw 'Passing-check provenance differs from the exact approved head.' }
    $expectedWitness = if ($recorded) { $expectedRecorded } else { $expectedAuthored }
    $actualTrace = [ordered]@{Passed=$trace[0].Passed; Artifact=$trace[0].Artifact; Session=$trace[0].Session; Packet=$trace[0].Packet; Revision=$trace[0].Revision; SaidBy=$trace[0].SaidBy; Words=$trace[0].Words; ProposedBy=$trace[0].ProposedBy; Evidence=$trace[0].Evidence}
    Assert-Witness $actualTrace $expectedWitness.Trace 'Passing provenance differs from the fixed public input witnesses.'
    if ($report.Evidence.Check.Id -cne $expectedWitness.Check -or $report.Evidence.Artifact.Id -cne $expectedWitness.Trace.Artifact) { throw 'Expected passing check/artifact identities differ.' }
    if ([int]$report.ProcessId -le 0 -or (Get-Process -Id $report.ProcessId -ErrorAction SilentlyContinue)) { throw 'Original replay child closure is unconfirmed.' }
    if (-not (Test-ReplayKitInside $report.DataPath (Join-Path $runtimeRoot $name)) -or -not [IO.Directory]::Exists($report.DataPath)) { throw 'Replay data escaped its fresh outside-kit runtime root.' }
    if ($recorded) {
        if ($report.EventCount -ne 22 -or $report.Origin -cne 'Store recording' -or @($report.SourceEvents).Count -ne 22 -or @($report.StaleHolders).Count -ne 2 -or $trace[0].Session -cne 'session:476fb1eadf2a4bcbb0dfff9e3189c3a9') { throw 'Recorded replay scope differs.' }
        [string[]]$expected = @('session:bdafbc52794b4bc099e1a99193c67593','session:fcb6a948b520405d95bb51293baf41db')
        [string[]]$actual = @($report.StaleHolders | ForEach-Object { $_.Session })
        [Array]::Sort($expected,[StringComparer]::Ordinal); [Array]::Sort($actual,[StringComparer]::Ordinal)
        if (($expected|ConvertTo-Json -Compress) -cne ($actual|ConvertTo-Json -Compress)) { throw 'Recorded stale holders differ.' }
        $actualSources = @($report.SourceEvents | ForEach-Object { Source-Witness $_ $_.Receipt $_.Metadata })
        Assert-Witness $actualSources $expectedSources 'Original source event identities, receipts or metadata changed.'
        Assert-Witness (Declaration-Witness $report.DeclaredRecording.EventsSha256 $report.DeclaredRecording.Source) $expectedDeclaration 'Original recording declarations changed.'
    }
    elseif ($report.EventCount -ne 21 -or $report.Origin -cne 'Authored design preview' -or @($report.StaleHolders).Count -ne 1 -or $report.StaleHolders[0].Session -cne 'chat-1' -or $trace[0].Session -cne 'chat-4') { throw 'Authored replay scope differs.' }
    elseif ($null -ne $report.SourceEvents -or $null -ne $report.DeclaredRecording) { throw 'Authored preview acquired a false recorded origin.' }
    $results += [pscustomobject]@{Origin=$report.Origin; Events=$report.EventCount; Exit=$run.Exit; UiInitialized=$false; PassingRows=24; ExactWords=$true; ExpectedStaleHolders=$true; OriginalChildAbsent=$true}
    Assert-Payload
}
[pscustomobject]@{Passed=$true; RuntimeIdentifier=$rid; ManifestSha256=$ManifestSha256.ToUpperInvariant(); KitUnchanged=$true; Replays=$results; RuntimeDirectory=$runtimeRoot; NativeMacOSAcceptance=$false; CleanMachineOrNewPersonProof=$false; ReleaseReady=$false} | ConvertTo-Json -Depth 6
