# Windows freeze rehearsal

The earlier polished Windows kit was built from `48220c1`. It passed both keyless
replays, console reopen, and a direct Relate query on a fresh clone. The
read-only viewer verified the original 140-event j11 history at both Windows
sizes, and all 672 packaged Windows App tests passed in one run. The [package
review](../reviews/2026-12-03-workbench-header-and-relationship-labels.md#polished-windows-rehearsal-on-48220c1)
records the package hashes and automated test results.

The operator preflight verified all nine viewer, recording and live-launch
pins. The headless viewer verified the 140-event export with the pending
request at event 95. It reported a disconnected replay with the composer
unavailable. The 121 viewer files and original recording kept their hashes.
The private receipt is `.relate/freeze-polished-20261203/history/operator-preflight.json`
with SHA-256 `EDAB2328FA94207BDBA0AEE507B400D06CC039F23ABF1D4566D68ED9D0289693`.

The 3 December Windows restart check verified the same 140-event export
and all 669 kit manifest entries on the original package. [Restart verification](../reviews/2026-12-03-task-archive-and-restart-recovery.md#restart-recovery)

The later `678e94e` Windows candidate separately passed both relocated
keyless replays and the direct Relate proof. A live owned Claude session
also went from brief to task archive on that source. The participant
and frozen-recording instructions below keep their existing source pins.
[Live and keyless verification](../reviews/2026-12-03-live-session-through-archive.md)

The `d97c32e` engineering candidate added reviewed retraction and
the scoped Overseer lookup. Its relocated Windows kit passed both keyless
replays, bounded startup and reopen, the package notices and the direct
Relate proof. Its companion viewer used the exact packaged product
assemblies to load the 140 original j11 events and verify the selected
Timeline positions headlessly. Select the fresh-recording source at the
freeze gate.
[Current candidate preflight](../reviews/2026-12-03-current-freeze-preflight.md)

The earlier `0449c16` viewer used the same original j11 export. Native
checks at 1440×900 and 1100×760 verified the
checkmark repair and both headless keyboard routes passed. The matching
kit passed both replays, no-model startup and reopen, and the direct Relate
proof. The earlier `c434a89` engineering and platform receipts are retained.
[Earlier viewer and package evidence](../reviews/2026-12-03-checkbox-focus-and-receipts.md#windows-participant-viewer-with-the-contrast-repair)

The earlier participant launcher used `850b624` with the same original recording.
The named Timeline and Memory Graph controls appeared in the native
Windows accessibility tree with their keyboard help and held named focus
during the standard-size check. Both keyless replays and 39 affected tests
passed. [Earlier native viewer evidence](../reviews/2026-12-03-d9-interaction-rating.md#4-december-native-canvas-accessibility)

The `ac7fa6c` Windows engineering kit is an earlier H10 launch option.
With stderr redirected, the packaged apphost reported a missing
key and exited 1 before writing the workspace identity. Two headless
startup checks kept the same workspace identity with zero Claude starts.
All 688 packaged Windows App cases passed on that same kit.
[Earlier packaged startup verification](../tracks/H-release-candidate.md#ac7fa6c-windows-startup) · [Packaged Windows App suite](../tracks/H-release-candidate.md#ac7fa6c-packaged-windows-app-suite)

Clean `cbcf591` is another Windows engineering option. It passed the
missing-key guard, two headless startup checks, both apphost replays and
ten package-bound Allowance and Presence cases. Its private read-only
viewer copy reproduced the original 140-event history. The recipe below
selects the kit and all of its launch pins together. [Current Windows launch pins](../tracks/H-release-candidate.md#current-windows-launch-pins)

The full `ddd4231` Windows kit passed the missing-key guard, headless
startup and reopen with zero Claude starts, and both apphost replays.
Its same-source keyless archive passed after fresh extraction. The recipe
below accepts the full kit if the freeze review selects it.
[Current Windows package pair](../tracks/H-release-candidate.md#4-december-windows-package-pair)

Both retained `ddd4231` Windows profiles used a local AgentEval build.
Use the package provenance record when selecting the frozen candidate
and preparing the public judge kit. The `cf194d7` full Windows option
uses the published AgentEval archive, as does the separate judge ZIP.
[Package provenance](../tracks/H-release-candidate.md#full-windows-option-with-published-agenteval)

The `c6e32db` Windows option includes the compact replay controls and the
fresh Workspace entry. Both keyless replays, published-package bindings,
the Relate proof and model-free startup and reopen passed on this kit.
The matching Linux kit uses the same source.
[Matching Windows and Linux engineering kits](../tracks/H-release-candidate.md#4-december-windows-kit-with-replay-motion)

The `078f0ce` Windows option includes proportional Workspace resizing,
Timeline arrival motion and distinct contextual tabs. Its full package
passed both keyless replays and model-free startup and reopen. A private
copy of its product assemblies verified the original j11 saved history
and rendered the new tabs and replay controls at both sizes. A full
Linux run subsequently found two omissions in the Conversation tab.
[Full-solution finding](../tracks/H-release-candidate.md#full-solution-run-on-the-contextual-tabs)

The matching Linux engineering kit passed the same 94 affected App
cases and returned the same Relate proof as Windows.
[Matching platform evidence](../tracks/H-release-candidate.md#4-december-matching-windows-and-linux-kits-with-contextual-tabs)

The repaired `31bbd1e` Windows kit restores the session command facts
and imported rule provenance. The participant shortcut uses this UI
with the same original j11 recording. Both keyless replays and model-free
startup and reopen passed.
[Repaired Windows kit and viewer](../tracks/H-release-candidate.md#repaired-conversation-in-the-windows-kit)

The `49ed5c3` engineering option also includes the Windows
headless command-file repair. Its packaged cohort tests, both keyless
replays and model-free startup and reopen passed. The ten packaged
modules verified the original j11 export in the read-only viewer.
[Packaged cohort repair](../tracks/H-release-candidate.md#packaged-windows-cohort-repair)

## 1. Observe the five-task walkthrough

From the repository root, the operator can check the pinned 121-file
viewer and original 140-event recording before the participant arrives.
This command prints the source and counts without opening the viewer.

```powershell
pwsh -NoProfile -File ./tools/release/Open-SavedHistoryReview.ps1 -VerifyOnly
```

The operator can use the same preflight to prepare a blank observation
sheet. The command prints its private path under `.relate/d9-observations/`
and leaves the viewer closed. The sheet records the exact viewer and
recording verified at preparation and the participant task sheet hash.

```powershell
pwsh -NoProfile -File ./tools/release/Open-SavedHistoryReview.ps1 -PrepareObservation
```

Give the participant the [launch command and task list](ui-ux-legend.md).
Use that page before showing the demo sequence or its answers. Record what
they find, where they need help, and their familiarity with the story. After
the participant has reported all five tasks, start in Workspace with a
visible selected record at a known replay clock and focus outside the
composer. Use physical top-row **Ctrl+3** and record whether Timeline opens
with the same selection and clock. The saved viewer opens disconnected and
keeps its copy read-only.

In the native diagnostic, the Windows tool's synthetic Ctrl+3 request
reached the App as Ctrl+V. Use the physical top row for this observation.
[Native key trace](../reviews/2026-12-03-d9-interaction-rating.md#native-trace-of-the-number-row-shortcut-attempts)

Keep the notes with the private acceptance evidence. Record the review date,
window size, display scale, prior exposure to the story, and who timed the
tasks. For each task, measure from when the participant starts
it to when they answer or stop. Write down their answer and any help they
used. If timing was missed, record it as unmeasured.

Record the result against the existing [85/100 gate](ui-ux-gate.md) with the
applicable specification rows. The review still tracks the live composer
actions **Give to session** and **Retract**, along with the applicable live
hand-over, account allowance and named-workflow evidence. Use the scope and
dispositions in the [specification review](../reviews/2026-12-03-d9-specification-disposition.md).

Expand [Run the seven-step Claude workspace walkthrough](../walkthrough.html#owned-session)
for the separate rehearsal with human rule approval and one Overseer rule
check. Use its own disposable workspace. The frozen checkpoint run below
requires the isolated four-role event sequence.

## 2. Record the fresh live run after D9 and freeze

Run this block in PowerShell 7.4 or newer. Record the selected source
and kit hashes at the 4 December gate. Set
`$sourceRevision` to the selected Windows candidate in the block below.
Set `$verifyOnly` to `$true` to check the five launch pins and every
packaged file before the session. This check needs no key and creates no
workspace.
Use a new run folder and the verified Claude Code 2.1.334 executable.
Supply `BITDEER_API_KEY` through the operator's process environment. The
live route starts a real model only when the operator launches a role in
the App.

```powershell
Set-Location C:\git\Constellate
$sourceRevision = '' # Enter the short revision recorded at freeze.
$verifyOnly = $false # Set true to stop after checking the package.
. ./tools/release/ReplayKit.Common.ps1
$candidates = @{
    ac7fa6c = @{
        Kit = '.relate/publisher-notices-20261204/relocated publisher notice kit'
        Manifest = '8074A3838198B2DB1B597A526F5A903B6F4B37E1AD90997D9ECBF0FCEEE7EEBB'
        AppHost = '8789571D1F482E1AB8A008DB80F7D9423D23032866A38554E97A36D6DF13086E'
        AppModule = '35384D977953297F06AF1EB5E74BBC85F9AC82BE678EDBC5D6F139E277D88556'
    }
    cbcf591 = @{
        Kit = '.relate/freeze-engineering-cbcf591-20261204/Windows engineering kit'
        Manifest = '2DEB2C54D21F1C87CF4914F6D11D4EAFE41E0595660742ED855DE400F4AB98B0'
        AppHost = 'BFCD178271A6C919B369566E07D9FA239572A02DD625C63BE868719E9F8F0B53'
        AppModule = 'A0BD5069D742007B7E05E9EFC7DC42C0F0CAA4734C3FEABB31DB576F578487A5'
    }
    ddd4231 = @{
        Kit = '.relate/windows-kits-ddd4231-20261204/Windows full kit'
        Manifest = '961FFB5A4FDADD8102CD30641F26F21BA7E9629603CDA368C54E237545DF7632'
        AppHost = '910B65E5F053DEEF38B1564F596DB3A785EA1529E56402D6A170C3FE5C8A9334'
        AppModule = '3FB6B1D11C5813FDB55D9347664F7112116F76A24D162DE66E901CA9ACD8C93F'
    }
    cf194d7 = @{
        Kit = '.relate/full-published-kit-20261204/Windows full kit'
        Manifest = 'EBA49091896769E537221ADD24901261A00A00CE075C6C779DCC3C90CD224D12'
        AppHost = 'C380692647B21795350C35872C9DFE2243D8E4E5D0094363A3F223F670BBD416'
        AppModule = 'A7F7E0FC8F9096EED7D9736C33BEB9AC4A4BE05F330D7E7B130093C8350B9EFF'
    }
    c6e32db = @{
        Kit = '.relate/freeze-engineering-c6e32db-20261204/Windows full kit'
        Manifest = 'F94ABCABAC2CB80F22B0B9D19299FE04EF305D2EA209DA021CE6EB98AF6C601B'
        AppHost = '65ABE7EEC53F013835D2BBF7E7AA103B8BB35D7429DBA8AFE6BFA9C18C5AD3DC'
        AppModule = '6F5243B1C4DDE5077A0BAC0D26EA48407DC685948154A06A8916F91A8DE06F2C'
    }
    '31bbd1e' = @{
        Kit = '.relate/freeze-engineering-31bbd1e-20261204/Windows full kit'
        Manifest = '96E64F5CB80A100023116BC64F4E7C122CE0B5429AECEA6C91E8173ACCFCD7DE'
        AppHost = '159FBEB0BE9CB9B78532A2AB39A43834DA70E42C096655989471B1F4826777D0'
        AppModule = '1B997B7A11F62B858EC6236264133529370A8B01AD5DAE4E6CBF1C636493C2F4'
    }
    '49ed5c3' = @{
        Kit = '.relate/freeze-engineering-49ed5c3-20261204/Windows full kit'
        Manifest = 'DB8405008CD1B74D82767E3C45B88E82506FF0E9B461FDE602901EC9A1FB7E4A'
        AppHost = 'CF9AF6D9999F7ED074D0880A737E7326D0E9474B353F5AADC0870BB1C5974C1F'
        AppModule = '631A6B773772AB7EC5CB8DFBF188FB7042A6C583B6AE9B34BF75644A4A148B1C'
    }
}
$candidate = $candidates[$sourceRevision]
if ($null -eq $candidate) { throw 'Use the pinned source revision recorded at freeze.' }
$kit = (Resolve-Path -LiteralPath $candidate.Kit -ErrorAction Stop).Path
$manifestPath = Join-Path $kit 'kit.manifest.json'
$app = Join-Path $kit 'app/Constellate.App.exe'
$dotnet = 'C:\Program Files\dotnet\dotnet.exe'
$relate = Join-Path $kit 'relate/relate-windows-amd64.exe'
$claude = (Resolve-Path .relate/morning-demo-20261203/claude-2.1.334/claude.exe).Path
$pins = [ordered]@{
    $manifestPath = $candidate.Manifest
    $app = $candidate.AppHost
    (Join-Path $kit 'app/Constellate.App.dll') = $candidate.AppModule
    $relate = '08F3E1BA00737C4600B73605AD8FA576B5EEE7706BB03DD33E05D9276836AE4A'
    $claude = '2D475C75332DFEB351A5B3596AFDEF2D9C9A221364B8C975C52BF350A3F62886'
}
foreach ($pin in $pins.GetEnumerator()) {
    if ((Get-FileHash -LiteralPath $pin.Key -ErrorAction Stop).Hash -cne $pin.Value) {
        throw "Verify the frozen input at $($pin.Key)."
    }
}
$manifest = Get-Content -LiteralPath $manifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
$inventory = @(Get-ReplayKitInventory $kit @('kit.manifest.json'))
if ((ConvertTo-Json -InputObject $inventory -Compress) -cne
    (ConvertTo-Json -InputObject @($manifest.Files) -Compress)) {
    throw 'The selected Windows kit payload differs from its manifest.'
}
if ($verifyOnly) {
    [pscustomobject]@{ Source = $manifest.Source.Revision; VerifiedPayloadFiles = $inventory.Count }
    return
}
if ([string]::IsNullOrWhiteSpace($env:BITDEER_API_KEY)) { throw 'Set BITDEER_API_KEY in this process.' }
$attempt = Join-Path (Get-Location) ('.relate/freeze-live-20261204/' + [Guid]::NewGuid().ToString('N'))
$workspace = Join-Path $attempt 'workspace'
$template = Join-Path $attempt 'empty-template'
New-Item -ItemType Directory -Path $workspace,$template -ErrorAction Stop | Out-Null
git -c core.fsmonitor=false init --quiet --initial-branch=main "--template=$template" $workspace
if ($LASTEXITCODE -ne 0) { throw 'Could not initialize the fresh demo workspace.' }
$runs = Join-Path $attempt 'runs'
$liveFlags = @('--live','--dotnet',$dotnet,'--relate-binary',$relate,'--live-root',$runs,
    '--workspace',$workspace,'--harness','claude-code','--claude-executable',$claude,
    '--claude-bitdeer-model','zai-org/GLM-5.3','--claude-bitdeer-client-limits')
& $app @liveFlags
```

The read-only path prints the verified source revision and file count.
Empty or unknown source selections stop before the package or live
workspace opens. All seven listed kits verified 689 files each. A
changed mind-host assembly and an extra file in a disposable kit copy
were both refused.
[Launch preflight evidence](../tracks/H-release-candidate.md#full-h10-package-preflight)

Use the [live checkpoints](../tracks/H-demo-and-submission.md#live-run-checkpoints)
to retain the original 23/24 check, the exact sentence the operator sends in
the composer, the new Fixer's rule receipt, and the new 24/24 result. Keep the
Control file digest and the path to the exact sentence. After closing, use
`& $app @liveFlags` to compare reopened history in the same workspace. The
client threshold is US$0.25 per child. The prior accepted four-role run
reported a US$0.206333 client estimate. Provider billing remains unreported.

Before starting the first live role, make a short silent take with the
measured capture rectangle. Check it with the capture verifier and watch
it for foreground overlays. Capture the proposal and approval in their
own takes if the operator needs review time. Start the approval take
before the human begins typing. Start the Fixer take before launching the
task. The accepted j11 run recorded its new rule receipt about three
seconds after Fixer started. Keep the exact receipt and launch in the
same source take. [Capture and edit plan](../tracks/H-demo-and-submission.md#offline-rehearsal-and-submission-draft)

Use the [provenance viewing cut](../tracks/H-demo-and-submission.md#provenance-cut-for-embedded-playback)
to check the result and exact sentence at 640×360. Leave enough room in
the source capture for each close-up. The live takes fill the three
explicit inserts. The H4 terminal proof and the keyless launch have
separate nine-second windows at the end.

## 3. Qualify and package the release

If the live gate falls short, record what ran and use the reviewed scope
decision and [cut order](../design/build-plan.md#what-is-cut-first). The
Relate Lens fallback preserves the shared store, stale-work query, exact
sentence provenance and keyless replay with labelled recorded inputs.
Record that fallback explicitly before qualifying release artifacts. H10
and H4 keep their live-scope acceptance requirements.

After H10 and A9, curate and verify the direct `.rl` snapshot (H4). Use the
[H11 replay-kit tooling](../tracks/H-replay-kit-tooling.md) for the final
packages (H5). The fresh-person run (H6) uses the H4/H5 payloads after
portable qualification and hosted-incident disposition. This Windows account
lacks file and directory symlink privileges. The `ac7fa6c` engineering
candidate passed 3,882 native Linux tests and 688 packaged Windows App
tests. Both macOS targets cross-published from Windows and the exact
source handoff was rehearsed offline. Native macOS remains open.
[Engineering qualification](../tracks/H-release-candidate.md#4-december-ac7fa6c-engineering-qualification) · [Mac runner handoff](../reviews/2026-12-03-relate-binary-host-requirements.md#native-source-handoff-rehearsal)
The Windows qualification runner now checks both symbolic-link types
before SDK invocation and records both results in `qualification.json`.
[Windows link preflight](../tracks/H-replay-kit-tooling.md#4-december-windows-qualification-link-preflight)
For the clean replay, verify the host Visual C++ runtime on Windows x64.
The Linux x64 rehearsal used Ubuntu 24.04 with glibc 2.39 and `libicu74`.
[Host libraries and isolated replay evidence](../reviews/2026-12-03-relate-binary-host-requirements.md)
The
[release candidate brief](../tracks/H-release-candidate.md) gives the
platform criteria.

For H4, close the accepted live workspace and work from a verified copy
of its store. Keep the complete canonical export and human acceptance
evidence private. Use the [canonical export query](../reviews/2026-12-04-recording-curation-rehearsal.md#export-from-the-closed-source)
and run the packaged `checkpoint-proof.cypher` with `--read-only` against
the same copy. Save its single JSONL row separately. The accepted run
directory holds `final-bindings.json`, the independent reviews, the run
and native-role records, the human observation, check results and the
reopen receipt. The three source arguments are the inspected, sealed
versions from Importer, Control and Fixer, in that order.

Include `staging-inputs.json` in the accepted run's review package. It
records `scope` as `frozen-live-run`, the observed `claudeCodeCli` and
`relate` versions, and a `sha256` object. Its keys are `canonicalExport`,
`directProof`, `final-bindings.json`, `human-action.json`,
`native-results.json`, `check-results.json` and `reopen-query.json`.
Record the SHA-256 of the reviewed staging-inputs receipt as well.

```powershell
$prepared = Join-Path $attempt 'private-replay-staging'
python tools/acceptance/stage_checkpoint_recording.py `
    --inputs $reviewedInputs --inputs-sha256 $reviewedInputsSha256 `
    --canonical-export $canonicalExport --proof $directProof --run-directory $acceptedRun `
    --importer $sealedImporter --control $sealedControl --fixer $sealedFixer `
    --output $prepared
if ($LASTEXITCODE -ne 0) { throw 'Checkpoint recording staging failed.' }
```

The stager checks the supplied acceptance records against the observed
events and sealed digests. It keeps the exact original applied event
order and receipt identities. Keep `staging-inputs.json` in the private
acceptance evidence. Replay the staged manifest keylessly into
a new store. Clone the closed replay store to the inspectable `.rl` and
compare the packaged proof query with the original closed copy. Apply
the release content review to the staged files before publication.
[Staging rehearsal](../reviews/2026-12-04-recording-curation-rehearsal.md#reusable-staging-for-an-accepted-checkpoint-run)

Then update the [1:50 video and submission draft](../tracks/H-demo-and-submission.md#offline-rehearsal-and-submission-draft)
from the frozen recording and tested public replay.

### Observe the fresh-person replay

After H4, H5 and B7, give the participant the candidate kit and its
`RUN.md`. Use the recorded route. The observer records the kit manifest
hash, OS and architecture, prior exposure, exact command, elapsed time,
exit or error, and any help the participant needed. Check the returned
recording origin, the event count declared for that kit, the passing
24-row result, and the exact approval in its provenance.

On Windows, use the PowerShell block in `RUN.md` from the extracted
kit. It chooses a fresh temp folder, waits for the packaged apphost,
and displays the replay output before returning.
On Linux or macOS, paste the recorded shell block from the same guide.
The shell block creates its own temporary replay directory. Follow the
native requirements for the extracted kit. [Judge command verification](../tracks/H-replay-kit-tooling.md#4-december-copyable-unix-judge-replay)

The `ac7fa6c` engineering kit's preflight returned 22 recorded events,
the exact approved words and 24 recovered rows. Its Relate child exited.
The receipt records an operator preflight. H6 still needs the fresh
participant and final kit.
