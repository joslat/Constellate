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

The repaired `31bbd1e` Windows kit restored the session command facts
and imported rule provenance. The participant shortcut used this UI
with the original j11 recording. Both keyless replays and model-free
startup and reopen passed.
[Repaired Windows kit and viewer](../tracks/H-release-candidate.md#repaired-conversation-in-the-windows-kit)

The `49ed5c3` engineering option also includes the Windows
headless command-file repair. Its packaged cohort tests, both keyless
replays and model-free startup and reopen passed. The ten packaged
modules verified the original j11 export in the read-only viewer.
[Packaged cohort repair](../tracks/H-release-candidate.md#packaged-windows-cohort-repair)

The `092a431` Windows engineering option carries the long-path recovery
repair. Its keyless replays, stable headless reopen, genuine j11 readback
and packaged long-path cohort passed. The launcher verifies all 689
files when that revision is selected explicitly.
[Long-path kit verification](../tracks/H-release-candidate.md#windows-engineering-kit-with-the-long-path-repair)

The local walkthroughs use the verified `e662b83` Windows kit. Its
696 files, public replay and model-free startup and reopen passed. The
participant shortcut opens the same App with the original j11 recording
and the clearer missing-row label. Freeze selection and the fresh live
recording follow the participant review and remaining D9 checks.
[Current Windows kit and viewer](../tracks/H-release-candidate.md#windows-walkthrough-kit-with-the-clarified-row-labels)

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

### Verify live rule delivery in Memory

Use the prepared local Windows workspace for the separate S06
**Give to session** check. The fixture imports one controlled
`proof.output` revision. Its preflight recorded zero sessions and
deliveries.

```text
D:\Constellate\runs\Constellate-D9-Memory-Delivery-20261204\Open-Memory-Delivery.cmd
```

1. Double-click the shortcut. It opens the disposable workspace in the
   verified Windows App. The launcher uses the Bitdeer key from the
   process or Windows user environment and prompts if it is missing.
2. In **Workspace**, choose **Start session…**. Turn on **Review shared
   rules only** to keep file tools off. Enter
   `Reply with the single word READY. Do not use tools.` and choose
   **Start Claude Code**. Wait for **Claude Code is ready for a follow-up**.
3. Open **Memory** from the left rail and select `proof.output` in the
   **Workspace** scope. Use **List** if the graph is open. In **Inspector**
   on the right, choose **Give to session…**. Check that the dialog names
   the session you just started and shows these exact words.
   `Write UTF-8 plain text with one trailing LF for the proof file.`
4. Choose **Give these words** once. In the session's **Inspector**, look
   under **Session commands** for **Rule delivery requested**,
   **Claude acknowledged the rule delivery**, and **Rule packet · sent
   by you**. Follow the packet to verify its selected revision. Record
   the turn result separately. Timeline shows the request,
   acknowledgement and result at their recorded times.
5. End the session and close the workspace after recording the result.

The human confirmation and live receipt are pending. Retraction and
shared pull request verification have their own acceptance evidence.
[Fixture and launch verification](../reviews/2026-12-03-d9-specification-disposition.md#prepared-human-delivery-workspace)

### Verify a retraction through shared review

Use the separate Windows fixture for **Retract**. Its approved
`proof.output` rule and empty ledger are ready on the original `main`
checkout. For the GitHub part, choose a disposable repository and a
second account with write access that can review the pull request.

```text
D:\Constellate\runs\Constellate-D9-Memory-Retraction-20261204\Claude\Open-Memory-Retraction.cmd
```

1. Give the fixture checkout the disposable repository's GitHub
   `origin` and publish its initial `main` commit. Use this same checkout
   and branch for the app's local approval and final verification. For
   a private repository, use `CONSTELLATE_GITHUB_READ_TOKEN` with read
   access to the pull request, note and any required collaborator
   permission data. Start the shortcut from the PowerShell window
   holding the token.
2. Open the shortcut. From **Workspace**, choose **Start session…**
   with **Haiku** and **Review shared rules only** in the signed-in
   Claude profile. Ask it to call `read_decision` for `proof.output`.
   Verify that Timeline records a successful packet for this revision,
   then end the session. In **Memory**, choose **Workspace** scope
   and select `proof.output` in **List**.
3. In **Inspector**, choose **Propose retraction…**, enter your reason,
   and submit with **Propose retraction**. Then choose **Review
   retraction…** and check the exact reason before choosing **Approve
   retraction for review**. Record the note's **Ready for shared
   review** status and the rule's availability while review is pending.
4. Close the App and create a topic branch from `main`. Commit and
   push only the generated `.mind` retraction note with its original
   bytes. Open a pull request into `main` and have the separate
   reviewer approve its final head before merge. Bring this same
   fixture's `main` to the reviewed merge commit.
5. Reopen the shortcut and select the same rule. Choose **Verify
   merged pull request…**, confirm the GitHub repository ID and base
   branch, enter the pull request number, and choose **Verify and
   activate**. Record **Retracted for future delivery** and its
   review receipt.
6. In a fresh rule-review-only session, ask Claude to read the same key.
   Verify the tool reports the revision unavailable and Timeline records
   zero new packets for it. Rewind to the earlier packet and verify it
   still shows the original revision and receipt.

The local preview, cancel and reopen passed on the pinned Windows kit
without model calls. The human approval, real reviewed merge and
activation are pending. [Fixture verification and expected receipt](../reviews/2026-12-03-shared-retraction-activation.md#prepared-native-retraction-workspace)

### Inspect the native hand-over preview

The Windows fixture uses the existing Copilot sign-in and a configured
Claude Code destination for context and rule reads. It opens an isolated
Git checkout with the controlled `proof.output` rule.

```text
D:\Constellate\runs\Constellate-D9-Handover-E662B83-20261204\Open-Handover-Preview.cmd
```

1. Open the shortcut, choose **Timeline**, then choose **Review hand-over**.
2. Check the Copilot source, the configured Claude Code destination and
   the named Git branch, commit and current rule in the preview. Scroll
   within the sheet to reach the optional note. Use **Close** to finish
   inspection without starting a recipient.

In the separate native trial, an uncommitted file disabled **Hand over
to Claude Code** until the explicit acknowledgement was checked.
Clearing the acknowledgement disabled it again. View-only inspection
used zero model calls. A verified task-bearing donor and a human Start
are still required for live transfer acceptance.
[Current native consent evidence](../reviews/2026-12-03-d9-interaction-rating.md#current-windows-hand-over-consent-preview)

### Prepare the source task for a live hand-over

Use this separate clean checkpoint workspace to generate real Copilot
task evidence. Keep the seeded preview above for viewing the consent sheet.
The checkpoint startup checks that the workspace has no earlier decisions.

```text
D:\Constellate\runs\Constellate-D9-Handover-Donor-20261204\Open-Handover-Donor.cmd
```

1. Open the shortcut. In **Workspace**, choose **Start checkpoint task**
   once. This runs the Copilot Importer and Control. Wait until the App
   says the initial importer and control await inspection. If generation
   is unconfirmed, record what the App reports and leave hand-over open.
2. Verify the Copilot Importer received `import.checkpoint` and produced
   `ImportBatch.cs`. The Control receives `summary.format` and produces
   `SummaryExport.cs`. Keep this same window open for hand-over.
3. Open **Timeline → Review hand-over**. Select **Importer** as the
   source. Review the Git context, the rule keys and the configured fresh
   Claude Code recipient. The recipient is scoped to context and rule
   reads. Enter an optional note if it helps identify the task.
4. The operator chooses **Hand over to Claude Code**. Record the request,
   the recipient's context and rule receipts, and the final confirmation
   on Timeline. Record the recipient's end separately if it is observed.

The headless preflight used a separate checkout and found four linked
Copilot roles with matched start and end receipts. The operator workspace
stayed fresh. The source model turn and the human Start still need to
be observed for live acceptance.
[Clean source preflight](../reviews/2026-12-03-d9-interaction-rating.md#clean-copilot-source-task-for-live-hand-over)

## 2. Record the fresh live run after D9 and freeze

The `d85814c` engineering option carries the six verified Windows
runtime notices. Its package check, headless startup and reopen, original
recording readback and direct Relate proof passed. The option is available
for the freeze decision after D9. [Windows notice kit preflight](../tracks/H-release-candidate.md#windows-notice-kit-launch-preflight)

Use the short source revision recorded at the freeze gate. Verify the
package before opening the fresh live workspace. Replace `REVISION`
with that recorded revision in both PowerShell commands.

```powershell
pwsh -NoProfile -File 'C:\git\Constellate\tools\release\Start-Constellate-Live.ps1' -FrozenSource REVISION -VerifyOnly
pwsh -NoProfile -File 'C:\git\Constellate\tools\release\Start-Constellate-Live.ps1' -FrozenSource REVISION
```

The first command checks the five launch pins and every packaged file
without reading a key or creating a workspace. The second opens a fresh
workspace for that revision on D:. It reuses `BITDEER_API_KEY` from the
launch environment or Windows user variables. The selected model starts
when the operator launches a role in the app. Keep the verified source,
manifest hash and printed workspace path with the run record.
[Launch preflight evidence](../tracks/H-release-candidate.md#full-h10-package-preflight)

Use the [live checkpoints](../tracks/H-demo-and-submission.md#live-run-checkpoints)
to retain the original 23/24 check, the exact sentence the operator sends in
the composer, the new Fixer's rule receipt, and the new 24/24 result. Keep the
Control file digest and the path to the exact sentence. After closing, run
the PowerShell line printed under **To reopen this workspace**. It
includes `-FrozenSource` and `-Workspace` and works from any folder.
Compare reopened history in that workspace. The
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
portable qualification and hosted-incident disposition. The `092a431`
engineering candidate passed all 705 packaged Windows App tests and
3,907 native Linux tests. Both shipped commands passed from a fresh
Windows replay-only ZIP extraction and from the exact Linux archive on
an offline SDK-free host. The Windows account still lacks the file and
directory symlink privileges needed for full confinement. The Windows
build cross-published both macOS targets. The source handoff was
rehearsed offline, and the native macOS check is parked.
[Windows engineering qualification](../tracks/H-release-candidate.md#windows-engineering-kit-with-the-long-path-repair) · [Windows replay-only ZIP](../tracks/H-release-candidate.md#windows-replay-only-zip-on-092a431) · [Linux engineering qualification](../tracks/H-release-candidate.md#full-native-linux-qualification-on-092a431) · [Mac runner handoff](../reviews/2026-12-03-relate-binary-host-requirements.md#native-source-handoff-rehearsal)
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
Run the stager from the Constellate repository so its output goes under
the checkout's private `.relate` directory.

```powershell
$prepared = Join-Path '.relate' ('frozen-recording-staging-' + [Guid]::NewGuid().ToString('N'))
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

The `092a431` engineering kit's preflight returned 22 recorded events,
the exact approved words and 24 recovered rows. Its Relate child exited.
The receipt records an operator preflight. H6 still needs the fresh
participant and final kit.
