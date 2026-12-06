# Track H - Demo and submission

Build authority: P1-P9 is approved and autonomous build decisions are delegated; see [build-authority.md](../build-authority.md). Coordinate cross-boundary amendments with the integration owner and review them; no repeated user approval is required.

Status: H3-A first-live curation and explicit recorded replay is accepted after both final audits;
see [the bounded package](H-release-readiness.md). The reviewed/integrated authored replay uses
real Relate and the app's no-UI verification path. It replays21 design events; explicit recorded
input replays22 exact selected live observations. H10's fresh frozen-build recording,
snapshot, self-contained packages, fresh-person run, video and submission remain open. Continue
each slice after [its prerequisites](../track-increments.md) on the canonical Windows checkout
identified in the [takeover](../TAKEOVER.md).
Follow [execution-rules.md](../execution-rules.md), including independent correctness/design review
and actual external-action authorization/tool boundaries under the standing build authority.

## Goal and ownership

Own demo/ for replay inputs, demo scripts, snapshots and video/submission assets, subject to the
protected-file exceptions below. H has no dedicated src/ or tests/ project in the approved layout.
A/B own replay ingestion, D owns replay-mode app behavior, and the coordinator owns shared project,
CI and tools/relate wiring. Supply packaging inputs and checksum evidence to that coordinator.

The root README is part of H's deliverable but only the end-of-day coordinator session edits it.
Provide exact verified setup/run commands and data locations to that session. Coordinate changes to demo/seed.cypher and demo/checkpoint-story.events.jsonl through the
integration owner under standing authority; preserve their documented provenance and do not
silently overwrite the authored contract with a later recording.

## Contracts

Read src/Constellate.Contracts/SceneEvent.cs, Ledger.md, schema.cypher, IMindStore.cs and Tools.md,
plus the protected demo seed/story. Replay uses these approved boundaries and fixed data, needs
no API key or attached harness, and does not call a model to reconstruct the ledger. The composer
and mutating acts stay disabled in replay, through D's implementation.

An authored fixture is labelled design data. Save real recordings separately with provenance and
the actually observed versions; curate only approved demo evidence for Git. Do not commit private
transcripts, tokens, keys, .relate/ or references.local.md. A snapshot or video must not imply that
unobserved live behavior was measured.

## Per-gate steps and exclusions

1. For Gate 1 on 20 November 2026, integrate the approved authored replay input with A/B/D/E and
   record the exact working command, expected output and three Workspace now states. Preserve
   the seed/story contract and report any missing integrated replay rather than a drawing as proof.
2. For Gate 2 on 27 November, save the first complete working live Claude Code loop under the
   approved17November harness replan, preserving Copilot for later attachment. Save it on the day it
   succeeds, with C's actual capture evidence. Keep the no-key replay available. If the live gate
   fails, package the build plan's Relate Lens fallback scope and label its recording-driven behavior.
3. At freeze on 4 December, obtain a fresh complete recording from the frozen build. Thereafter
   stabilize, verify and package; do not begin additions. Record every planned cut explicitly.
4. After freeze, prepare self-contained Windows/macOS/Linux builds with the pinned Relate binaries
   and verified release checksums; an inspectable snapshot made with relate clone; and a replay
   runnable by a new person from one documented command. Verify available platforms and report
   those that could not run. Do not describe configured CI as a successful platform build.

   The20November recovery amendment permits A9's reusable snapshot **capability validation**
   before freeze, within qualification. It creates only isolated test outputs; H4's final curated
   snapshot and these release artifacts keep their freeze/H10 prerequisites. See
   [the A9 brief](A-release-snapshot-capability.md).

   The subsequently reviewed H11 split also permits reusable replay-kit **tooling** inside
   qualification. H5's final frozen packages retain their freeze gate and consume H11;
   [the H11 brief](H-replay-kit-tooling.md) supplies the scope and actual native acceptance limits.
5. Prepare the video from accepted live footage and labelled deterministic replay, with captions,
   a thumbnail and Devpost text. Supply the
   hackathon-template README facts and reuse disclosure to the end-of-day coordinator. Assemble
   verified release/submission artifacts and authorized delivery steps ahead of 10 December.

The four gates do not move. Exclude a key-dependent default replay, new product features after
freeze, unauthorized external actions and unsupported claims about live recording or platforms.
The checkpoint loop, stale-work query, checks, path to the user's sentence and no-key replay are
never cut. Optional video beats follow the actual implemented/cut scope.

## Done and tests

Whole-track done is the build-plan condition: a person who has never seen Constellate runs the
replay from one command. Record that person's actual environment, command and result. Also retain
evidence for the inspectable snapshot, packaged binaries/checksums, platform build/run matrix,
frozen recording, required release assets and the user's release/submission decision.

Verify replay determinism through A/B's acceptance path, disabled mutation through D, expected
stale/provenance query results from the shipped data, launch and shutdown without orphan services,
and a clean-checkout/package run using only the documented prerequisites. Inspect the release
contents for local stores, secrets and private transcripts. Check all README commands against the
actual package and storage locations and all video claims against recorded evidence.

## 3 December morning rehearsal

Start the participant walkthrough from the current [Windows freeze
rehearsal](../acceptance/freeze-rehearsal.md). The guide also holds the
pinned live recipe if `c434a89` is selected at freeze.

The earlier owned rehearsal used the relocated Windows kit from `c5f97da`.
Both keyless routes passed. With the privately staged Claude Code
2.1.334, bounded first open and reopen on this exact kit preserved one
Git workspace identity and closed with zero CLI starts or role
results. Its read-only viewer verified the genuine 140-event saved history.
The two earlier saved-history keyboard routes were checked on `2356ece`. The
staged 2.1.334 matches the successful owned settings run. See the
[current Windows kit evidence](../reviews/2026-12-03-view-docking-and-walkthrough.md#relocated-windows-kit-and-saved-history),
[original startup evidence](../reviews/2026-12-03-claude-client-limits.md) and
[owned settings run](../reviews/2026-12-03-claude-owned-settings.md).

First run the [five-task participant walkthrough](../acceptance/ui-ux-legend.md)
before reviewing the demo sequence below. Record the observed outcomes,
where help was needed and prior familiarity. The walkthrough and the live
rehearsal are separate. A pre-freeze live rehearsal yields engineering
evidence. H10 still needs the fresh recording from the frozen candidate
after D9.

The command below records the earlier rehearsal setup. The operator's
`BITDEER_API_KEY` stays in the process environment. The four-role run uses Claude Code and
Bitdeer `zai-org/GLM-5.3`. This launch sets a US$0.25 client-estimate
threshold, eight turns, 8,192 output tokens and a configured 131,072-token
context per Claude child. A child may stop at its configured limit. The
accepted prior four-role run reported US$0.206333 as its client estimate.
The US$3 operator allocation remains an estimate for the rehearsal.
Provider usage and billing remain unreported.

```powershell
Set-Location C:\git\Constellate
$kit = (Get-Content .relate/d9-docking-20261203/relocated-path.txt -Raw).Trim()
$app = Join-Path $kit 'app/Constellate.App.exe'
$dotnet = 'C:\Program Files\dotnet\dotnet.exe'
$relate = Join-Path $kit 'relate/relate-windows-amd64.exe'
$claude = (Resolve-Path .relate/morning-demo-20261203/claude-2.1.334/claude.exe).Path
$attempt = Join-Path (Get-Location) ('.relate/morning-demo-20261203/live-' + [Guid]::NewGuid().ToString('N'))
$workspace = Join-Path $attempt 'workspace'
$template = Join-Path $attempt 'empty-template'
New-Item -ItemType Directory -Path $workspace,$template | Out-Null
git -c core.fsmonitor=false init --quiet --initial-branch=main "--template=$template" $workspace
if ($LASTEXITCODE -ne 0) { throw 'Could not initialize the fresh demo workspace.' }
$runs = Join-Path $attempt 'runs'
$liveFlags = @('--live','--dotnet',$dotnet,'--relate-binary',$relate,'--live-root',$runs,'--workspace',$workspace,'--harness','claude-code','--claude-executable',$claude,'--claude-bitdeer-model','zai-org/GLM-5.3','--claude-bitdeer-client-limits')
& $app @liveFlags
```

### Live run checkpoints

| Step | Evidence to retain |
|---|---|
| **Start checkpoint task**, then **Review immutable files** | The Importer and independent Control record their respective rule packets. The operator inspects both sealed C# versions. |
| **Run these inspected files locally**, then **Inspect recorded result** | The original importer records 23 of 24 rows with row 17 missing. Record the baseline check and control artifact digest. |
| **Ask for a rule proposal**, then review it in Conversation | Capture the proposed revision tied to the failed check. The operator writes and explicitly sends the approval in the composer. Retain the exact accepted wording and its receipt. |
| Inspect stale work, then **Continue with the approved rule** | The Relate stale query identifies recipients still holding the earlier revision. Keep the independent Control visible. The fresh Fixer begins with `resume-import` and retrieves the approved rule through the real tool. |
| Review the corrected file and run the same recovery check | Record 24 of 24 rows with none missing, the unchanged Control digest, and the passing check's path to the exact human sentence. |
| Close the app, then reopen with `& $app @liveFlags` | Compare the recorded heads, check and provenance fence in the same workspace. Capture the original handle outcomes and retain any unconfirmed step with its original result. |

### The graph in the video

**Lead with the question:** “Which instruction reached the agent that wrote
this file?” Show the passing 24-row result and select its path to the
human sentence in the opening shot. Then rewind once to the failed check.
The two graph moments are **who still holds the old instruction** and
**what connects this passing check to the human approval**. Relate backs
the packet returned to the fresh agent and the traversals judges can run
afterwards. The live workspace is a persistent Relate directory accessed
over Bolt. The reviewed public release should carry the portable `.rl`
snapshot after H10 and H4. Use genuine live footage from the accepted
frozen recording for the paid proposal, human send and Fixer receipt.
Use the labelled keyless replay for the repeatable viewer and snapshot
shots. The judge setup names Bitdeer, `zai-org/GLM-5.3`, and the process
environment variable `BITDEER_API_KEY` for any live run.

| Time | Show | Say |
|---|---|---|
| 0:00–0:12 | Select the passing result, then show its connection to the exact sentence | “A coding agent fixed this importer. Constellate can show which instruction it was given and who approved it.” |
| 0:12–0:30 | Rewind to the failing check and its earlier assumption | “The importer saved its position too early. After a forced stop, 23 of 24 rows came back. Row 17 was missing.” |
| 0:30–0:49 | Live proposal with its attached failed check, then the explicit human send | “The agent proposed a change. The developer approved the rule in their own words.” |
| 0:49–1:09 | Earlier-rule recipients, separate Control, and fresh Fixer's received packet | “Relate connects the old rule to the sessions that received it. A fresh session gets the approved revision by asking the shared mind.” |
| 1:09–1:32 | 24 of 24, then the selected chain through file, session, packet, revision and human sentence | “The same recovery check now returns all 24 rows. I can follow the recorded path from that result back to the exact approval.” |
| 1:32–1:50 | Run the packaged query directly on the `.rl` file, then show the judge launch and repository | “The snapshot contains that same recorded chain. You can inspect it with Relate and replay the story without a key or an attached agent.” |

The native public replay verified the opening and rewind at 1442×901.
From **History Passing**, open **Inspect result → recorded sentence**,
then **Show recorded connections**. Keep the white path and the Inspector
in the same shot. The path runs from the green check through
`ImportBatch.cs`, Fixer and the R2 delivery to the recorded author.
For the rewind, choose **History Impact**. First hold on the two
earlier-rule recipients with the separate Control still visible. Then
select the red check to show the missing row in the Inspector. **History
Passing** restores the visible path and the exact sentence. The public
replay shows the Control's separate receipt. Use the live evidence for
the unchanged-file claim.

```powershell
$recording = Join-Path $kit 'app/Story/recordings/first-live-claude/manifest.json'
$replayRoot = Join-Path (Get-Location) ('.relate/morning-demo-20261203/replay-' + [Guid]::NewGuid().ToString('N'))
& $app --recording $recording --relate-binary $relate --replay-root $replayRoot --moment Passing
```

The recorded-replay window closed with exit 0. The three local reference
frames are under `.relate/claude-limits-20261203/demo-frame-current` and
are named `passing-provenance-reference.jpg`,
`earlier-recipients-reference.jpg` and `failed-missing-row-reference.jpg`.
The files are rehearsal references for framing, and the live approval
and fresh Fixer footage still need the accepted frozen run.

The Windows rehearsal used the kit's packaged proof against a fresh `.rl`
clone of the public recorded replay. It returned exactly one row with 23
rows and missing `[17]`, 24 rows and missing `[]`, the two earlier-rule
recipients, Fixer's recorded tool receipt, the separate Control rule and
the exact approval. The proof runs directly in Relate. The current kit
reproduced the row in PowerShell. The earlier rehearsal checked byte-identical
output in PowerShell and Git Bash on Windows.
[Judge proof evidence](../reviews/2026-12-03-judge-snapshot-proof.md)

```powershell
$kit = (Get-Content .relate/d9-memory-focus-20261203/relocated-path.txt -Raw).Trim()
$retainedProofKit = (Get-Content .relate/judge-proof-20261203/relocated-path.txt -Raw).Trim()
$proofRelate = Join-Path $kit 'relate/relate-windows-amd64.exe'
$snapshot = Join-Path (Split-Path -Parent $retainedProofKit) 'recorded checkpoint proof.rl'
& $proofRelate query (Get-Content (Join-Path $kit 'relate/checkpoint-proof.cypher') -Raw) --database $snapshot --read-only --jsonl --no-agent-mode --timeout 15s
```

For the video close-up, the retained one-row result also reads clearly
when piped through `ConvertFrom-Json` and
`Format-List rowsBefore,missingBefore,rowsAfter,missingAfter,earlierRuleRecipients,correctedRecipient,approvedInstruction`.
The kit's `RUN.md` gives the standalone instructions for a judge with
the published snapshot. Before publishing, repeat them with the final H4
snapshot from H10 on the intended judge platform. Require one complete
row. The authored preview and a rehearsal missing Fixer's tool receipt
both exited 0 with zero rows.

#### If judges ask what Relate does

Start with the two questions the same graph answers. From the earlier
revision, follow packet receipts to find the sessions that received it
without a recorded receipt for its replacement. From the passing check,
follow the artifact, the session that produced it, its tool receipt and
the approved revision to the human's exact words. Control has its own
path to `summary.format`. The receipt shows what the tool returned,
and the check measures the linked artifact.
[Packaged Cypher](../../demo/checkpoint-proof.cypher)

```mermaid
flowchart LR
    Check["Passing check"] -->|CHECKED_AGAINST| File["ImportBatch.cs"]
    Session["Fixer"] -->|PRODUCED| File
    Session -->|RECEIVED| Packet["Packet"]
    Packet -->|INCLUDES| Revision["Approved revision"]
    Revision -->|DERIVED_FROM| Words["Human interaction"]
    Revision -->|SUPERSEDES| Earlier["Earlier revision"]
```

The mind host writes the ledger with parameterized Cypher over Bolt
through the Neo4j .NET driver. The App reads it for the evidence views.
The judge can then open the recorded graph
directly with the Relate CLI and execute the evidence traversal in
read-only mode. Hold the terminal shot on the resulting proof row.
[Relate integration design](../design/using-relate.md)

Capture stable native frames at each beat. Pause on the 23 and 24 counts and
the approval text long enough to read them at video size. Keep the optional
keyboard close-ups, account gauges, settings and extra harnesses out of the
main cut. The intended master is 1:50, with captions, the story's own UI
and silence under the voiceover. Keep user directories, environment data
and uncurated history out of the frame. For the thumbnail, crop the actual
passing result and selected path, with **23/24 → 24/24** as the one large
caption. The Devpost pitch can lead with “A shared memory for coding agents
that shows which rule reached which session, and how a result traces back
to human approval.” The official score assigns 30/100
to Relate and connected context, then 25 to functionality. It requires the
`relate` topic on the public working repository. A submitted video must
run at most two minutes and be accessible without login or payment. The internal
10 December submission target precedes the official 11 December 18:00 PST
deadline, which is 12 December 03:00 in Zürich. [Official rules](https://relate.devpost.com/rules)

### Offline rehearsal and submission draft

The 1:50 silent 1080p rehearsal is
`.relate/demo-video-rehearsal-20261203/proof-cut/constellate-rehearsal-with-relate-proof.mp4`.
The parent folder retains the first cut and its 13 editable caption cues
in `constellate-rehearsal-captions.srt`. Both reviewers verified the first
cut. The updated cut keeps its first 92 seconds and uses two new shots
for the ending. The first shows the actual read-only Relate command and
formats its one returned row. The second shows the tested keyless replay
command and a native Windows capture of that replay.

The proof shot comes from running the pinned Windows Relate executable
against a copy of the `c434a89` recorded replay snapshot. The query exited
0, returned the original proof row exactly and left the three pinned
inputs byte-identical. The updated 3,300-frame video decoded in full. The
review frames at 1:36 and 1:45 show the command, result and replay route.
The local `proof-cut/verification.json` binds the new shots to the command,
raw output and video hashes. The final edit still needs three live inserts
and a native terminal shot on the final H4 snapshot.

The draft thumbnail and narrated cut are in
`.relate/demo-video-rehearsal-20261203/submission-draft`. The 1280×720
thumbnail uses a crop of the actual Windows passing-result frame and
labels it **Recorded replay**. The **23/24 → 24/24** caption stays
readable at 320×180.

`constellate-narrated-rehearsal.mp4` keeps the exact 3,300 encoded video
frames and adds a local Windows voice for timing. All ten spoken cues fit
their shots, with at least two seconds left in each window. The 1:50 cut
decoded in full. The editable cue sheet, separate WAV and SRT transcript
sit beside the video. The draft leaves the three live footage markers
visible. Record the final narration against the captured frozen run and
the final direct Relate query.

#### Historical live rehearsal

The private viewing cut is
`.relate/demo-video-rehearsal-20261203/historical-j11-cut/constellate-historical-live-rehearsal.mp4`.
It holds the same 1:50 runtime and places three dated native stills from the
[accepted 30 November live run](../reviews/2026-11-30-native-joint-acceptance.md)
into the earlier rehearsal. The Relate proof and keyless judge launch
remain the closing shots.

| Time | What the native still shows |
|---|---|
| 0:30–0:39 | The pending proposal beside the failed 23-row check and missing row 17. |
| 0:39–0:49 | The saved decision and the developer's exact sentence after the composer approval. |
| 1:02–1:09 | The later passing path through the Fixer session and recorded packet to the approved rule. |

`python .relate/demo-video-rehearsal-20261203/historical-j11-cut/render.py`
matched all three JPEGs to the original artifact index and recorded their
crop bounds. FFmpeg decoded all 3,300 frames. Frame hashes confirm the
780 replacements and equality for the other 2,520 frames. The local
scratch narration's encoded audio and the SRT transcript matched the
prior draft. `verification.json` records the input, output and media
hashes beside the cut.

Both reviewers checked the dated stills and the visible evidence at
review size. The approval still includes an internal revision ID. Frame
the sentence and the approval control in the final public take.

The final edit needs fresh H10 motion footage of the proposal, the human
typing and approving the decision, and the actual task-only Fixer launch
and receipt. It also needs the final H4 terminal shot and the approved
public version of the video.

#### Replay motion in the rehearsal cut

For the conversation close-up, allow about nine seconds. With
**Conversation** open, hold the live reply box on screen and select the
file mark on Timeline. Hold the matching file row long enough to read it.
Use **Go to start**, then **Play** through the four-second replay until the
file and reply return to the chat. Keep the **Recorded replay** caption
over historical footage. Finish on the recorded result and use the next
shot for the Relate proof behind it. The separate owned-session example
can use the real `hello.txt` recording as a rehearsal. The checkpoint
submission cut still needs its fresh H10 approval and Fixer footage.
[Native Conversation capture](../walkthrough.html#owned-session)

The 10.2-second private cut is
`D:/Constellate/runs/Constellate-Conversation-Replay-Clip-20261204/constellate-conversation-replay-rehearsal-reviewed.mp4`.
It opens on the real owned Claude reply box. It then uses a reopened
recording from that exact disposable `hello.txt` workspace to show
selection, rewind and the restored reply. Eleven timed captures from the
`1b8a500` source App sample the actual replay. On-screen captions identify
the live, reopened and recorded states. The take used zero new model
calls. Full decode passed for all 306 video frames. The receipt
`rehearsal-proof.json` binds the frames and the encoded MP4, with SHA-256
`7686D1F1921F1F6DC63D8AE28C19F693D2B64BADD7828B90D23E74142EE20B78`.

The private 1:50 cut at `.relate/demo-video-rehearsal-20261203/native-motion-cut/constellate-motion-rehearsal.mp4`
uses the earlier native foreground replay capture for two shots. The
0:12–0:21 shot rewinds from Passing to Impact and selects the 23-row
failure from before the approval. Impact shows the earlier rule's effects
after approval and before Fixer starts. The 1:09–1:18 shot returns from the
failed check to all 24 rows and the exact stored sentence. Both shots show
**Recorded replay** throughout. The following close-ups show the missing
row and provenance detail.

```powershell
python .relate/demo-video-rehearsal-20261203/native-motion-cut/render.py
```

The render verified the source capture and prior cut hashes and decoded
all 3,300 output frames at 1920×1080. Only the two intended windows changed,
for 540 frames total. The other 2,760 frames, encoded scratch narration
and SRT captions match the previous cut. The local `verification.json`
records the source times and output hashes. The replay motion and proof
use the 18 November judge recording. The three dated live stills come from
the separate 30 November run. Use the fresh H10 motion and final H4 proof
in the submission cut.

The same pinned proof query also ran on a byte-matched copy of the closed
store from the native capture. It returned the same single JSON row as the
closing snapshot shot, byte for byte. Relate exited 0. All five files in
the original store and in its read-only verification copy kept their hashes.
The local `motion-source-proof-receipt.json` binds the proof to the source
take. Independent review confirmed the timing, evidence, and replay labels.

```powershell
& $relate query (Get-Content -LiteralPath $query -Raw) --database $copy --read-only --jsonl --no-agent-mode --timeout 15s
```

#### Provenance cut for embedded playback

The private viewing cut is
`.relate/demo-frozen-insert-preflight-20261204/readability-final/constellate-provenance-rehearsal.mp4`.
At 0:00–0:07 the 24-row result and a crop of the real Inspector lead the
story. At 1:18–1:32 a diagram walks the passing check through the file,
Fixer, packet and approved revision to the exact human sentence. The
diagram follows the read-only Cypher query. Its data matches the same
proof row returned by the latest standalone Windows source replay.
The opening is labelled **Recorded replay** and the diagram is labelled
**Recorded snapshot**.

```powershell
python .relate/demo-frozen-insert-preflight-20261204/Render-ProvenanceCut.py readability-final
```

The recorded render decoded all 3,300 frames at 1920×1080, 30 fps.
Exactly 630 frames changed inside the two intended shot ranges. The other
2,670 decoded frame hashes and the encoded scratch narration and SRT
captions matched the preceding cut. Both reviews accepted the source
labels and the 640×360 review frames. `Test-DemoCapture.ps1 -ExpectedSize
1920x1080` also passed for the two silent inserts, decoding 210 and 420
frames. The raw frame, proof and output
hashes are in `readability-final/verification.json`. A rerender takes a
fresh output directory name to preserve earlier evidence.

The dated provisional inserts remain. Replace them with the fresh H10
proposal, human approval and Fixer receipt. Replace the proof shot with
the query on the H4 snapshot, then record final narration.

#### Captioned edit rehearsal

The private `constellate-captioned-rehearsal.mp4` adds a selectable
English subtitle track to the provenance cut. The separate SRT uses 17
cues of up to two lines and 42 characters per line. It preserves the
scratch narration's full wording. The split points follow the local
voice's measured word starts. The 16 and 48 kHz reference timestamps agree
within half a millisecond when converted to playback time. The 48 kHz
reference waveform aligns with the original scratch audio.

```powershell
powershell.exe -NoProfile -File .relate/demo-caption-preflight-20261204/Measure-ManagedNarration.ps1 -SampleRate 48000
powershell.exe -NoProfile -File .relate/demo-caption-preflight-20261204/Measure-ManagedNarration.ps1 -SampleRate 16000
python .relate/demo-caption-preflight-20261204/Build-CaptionedRehearsal.py
```

The wrapped cues peaked at 19.55 characters per second. At a 640-pixel
preview width their longest line measures 352 pixels at 18 pixels. The
subtitle stream round-tripped to the same SRT cues and timestamps. Both
encoded media streams matched the 1:50 source. FFmpeg decoded all 3,300
frames and the full audio with no flagged black interval. The private
video, SRT, preview and receipts are under
`.relate/demo-caption-preflight-20261204`. Both independent reviewers
accepted the private rehearsal scope.

The frame ranges below come from the actual 13 source clips in the edit.
The final footage and narration depend on the accepted frozen run and
the judge replay evidence. Time the public captions against that audio.

#### Conversation playback in the captioned rehearsal

The alternate private cut runs 1:59.2. At 1:41.0, after the direct
Relate proof, a 9.2-second insert labelled **Separate Claude Code
session** shows the live reply box, the matching file selection in the
reopened thread, and sampled replay in both views. The keyless judge
launch starts at 1:50.2. This keeps the checkpoint's proof sequence
together. The insert is silent and the rest uses the scratch narration.
The 18 selectable cues include one short line during the replay. The
buttons and scrubber remain visible in the 640×360 caption check. Some
in-app labels are easier to read at full size.

```powershell
python D:/Constellate/runs/Constellate-Demo-Conversation-Insert-20261204/readable-captions/Render-ConversationInsert.py
```

The render writes beside the script and exits if the outputs already
exist. This run exited 0 and decoded 3,576 frames at 1920×1080 and 30 fps.
All 3,300 original decoded frames matched in order. The insert accounts
for 276 frames, the 119.2-second audio decoded with silence in the
insert, and the embedded captions matched the SRT. Both independent
reviews accepted the private picture edit. The reviewed caption adjustment
kept both encoded media streams byte-identical to that edit. The MP4,
SRT, previews and `verification.json` are in the command's directory.
The MP4 SHA-256 is
`70AE1ADC6557E56A9A5E0302201E662D9D29FB94F283D685426F100393AF5278`.
The edit used zero model calls. The submission still requires fresh H10
human approval and Fixer footage, final H4 proof and the H6 judge run.

#### Native capture notes

The parent rehearsal folder also contains `native-region-rehearsal.mp4`, a
32-second Windows screen recording of the keyless replay. It shows the
passing path, a rewind to the earlier recipients, the 23-row failed
result and the return to the exact sentence. The replay and capture
exited 0. A native-window-handle capture also exited 0 with black frames.
For this machine, target the observed interior of the foreground replay
window and inspect a test clip before recording the live run. The clip
was silent, and both reviewers saw only the replay in the sampled
1438×896 frames. Set `$captureSize` in `1438x896` format and use a fresh
output path. Re-measure the coordinates after moving, resizing or
changing displays. Review the full final capture for foreground overlays.

```powershell
ffmpeg -nostdin -n -f gdigrab -framerate 30 -draw_mouse 0 -offset_x $captureX -offset_y $captureY -video_size $captureSize -i desktop -t 32 -an -c:v libx264 -pix_fmt yuv420p -movflags +faststart $captureFile
```

Record a short test take with the measured rectangle before the live run.
After FFmpeg closes the file, run the capture check with the same size.
Run it again on each silent source take before adding narration.

```powershell
pwsh -NoProfile -File tools/release/Test-DemoCapture.ps1 -CapturePath $captureFile -ExpectedSize $captureSize
```

The tool checks dimensions and audio, decodes the entire capture and
flags nearly black intervals of 0.4 seconds or longer. It verified
all 921 frames of the 32-second foreground rehearsal and rejected the
48-second blank window capture whose recorder had exited 0. The fixture
also rejected a one-second blank inside a clip, a truncated source,
an unexpected audio stream and a different rectangle. The originals
kept their hashes. Both reviewers accepted the preflight scope. The
private receipts and test command are under `.relate/demo-capture-check-20261204`.
Watch the accepted test take for overlays and confirm each live shot
shows its intended action.

| Insert | Frames at 30 fps, inclusive | Evidence to capture |
| --- | ---: | --- |
| 0:30–0:39 | 900–1169 | During H10, keep the proposal, the failed check and the active workspace in one frame. Wait for the proposal to settle before cutting. |
| 0:39–0:49 | 1170–1469 | Use the actual H10 human composer action, its exact words and visible approval. Hold briefly for the persisted revision. |
| 1:02–1:09 | 1860–2069 | Capture the fresh H10 session's actual task-only launch, then show the approved revision in its tool receipt. Use `resume-import` as a caption if the capture omits the input. |
| 1:32–1:41 | 2760–3029 | Run the packaged read-only query against the final H4 `.rl`. Hold on the counts, missing row, Fixer receipt and exact sentence. |
| 1:41–1:50 | 3030–3299 | Show the tested keyless command from the final judge instructions and the recorded 24-row result after H6. |

After H10, match the captions to the actual run and use the public curated
recording for repeatable UI takes. In Workspace keep Essential selected
and show recorded connections for the animated passage from rule delivery
to files and checks. Hold on the passing mark and then open its path to
the human sentence in Inspector. Use the terminal insert for the exact
Relate proof. The internal rehearsal slates identify
where genuine footage belongs. Keep the final video at 1:50 if the recorded
paths read at that pace. Its verified public link must open without login or
payment. The official score also weighs usefulness at 20, documentation and
reproducibility at 15, and creativity at 10. Lead with both graph questions,
then make the judge's keyless path easy to find.
[Official rules](https://relate.devpost.com/rules)

#### Devpost copy draft

**Title**

Constellate · Shared rules for coding agents

**Short description**

See who received an old rule and trace the passing fix back to the exact
sentence you approved.

**Project description**

When several coding agents share a repository, changing a rule leaves an
important question. Which sessions still have the old instruction and
which files did those sessions produce? Constellate keeps the answer in
a local Relate graph, connecting sessions, tool receipts, revisions, files
and checks.

In the live checkpoint demo, a recovery check finds 23 of 24 rows after
a forced stop. A developer approves a correction in the desktop composer.
A fresh Claude Code session receives the revised rule and produces an
importer that recovers all 24 rows. The Timeline reveals the earlier rule's
recipients and the separate Control session. Select the passing check to
follow the file, session, packet and revision back to the exact approved words.

Relate serves the working graph over Bolt from a local directory. The mind
host accesses it with parameterized Cypher. The desktop app uses
graph relationships to find work associated with replaced rules and
show where a result came from. The keyless replay builds a persistent
graph from the included recording. The walkthrough has a read-only
Relate query that returns the exact approved words, missing row 17 and
the two earlier recipients in one row.

**Tool and reuse disclosure**

Constellate uses Relate 1.0.1, the Neo4j .NET driver, Model Context Protocol,
Avalonia and the GitHub Copilot SDK. It uses published AgentMemory 2.3.1
packages for the memory index and AgentEval 1.0.0-rc.2 for behavior checks.
Optional local memory search uses Ollama with bge-m3 for embeddings.
Claude and Codex assisted with design, implementation and verification.
The complete live checkpoint demo uses Claude Code with Bitdeer
`zai-org/GLM-5.3`. To run it live, a judge supplies their own
`BITDEER_API_KEY` in the launching PowerShell process. The recorded replay
runs keylessly. [Reuse and third-party inventory](../reuse.md)

**Judge setup**

Start with the README replay. To inspect the graph directly, copy the
single proof block from the walkthrough into PowerShell at the checkout
root on Windows x64 or Linux x64. It runs the keyless recorded replay,
saves a `.rl` snapshot and returns the evidence for both graph questions.
[README replay](../../README.md#setup-and-run) · [Copy the proof command](../walkthrough.html#proof-from-source)

### Submission readiness on 4 December

The first tracked commit, `61127d0`, is dated 15 November inside the contest
period. A read-only GitHub check on 4 December reported
`joslat/Constellate` as private with no topics. Registration and submission
are through Devpost. The public entry
needs the `relate` topic through judging and announcement, a runnable README,
the disclosure and a demo. The rules checked on 4 December call for showing
key-dependent features running in the demo and documenting the provider,
model and key location. The planned 1:50 video fits the two-minute
limit and needs a judge-accessible link without a login or payment.
The internal 10 December target leaves time before the official deadline of
11 December 18:00 PST, which is 12 December 03:00 in Zürich.
[Official rules](https://relate.devpost.com/rules)

Both README replays ran from a fresh Windows source archive. The first
accepted live story and read-only Relate proof are available for rehearsal.
The current judge setup names the provider, model and location for the
optional key. The final form needs the reviewed public repository, video,
and judge launch links. Add the final H4 snapshot link once the frozen
recording has been curated and verified.
[Operator and judge preflight](../reviews/2026-12-03-freeze-operator-preflight.md)

The draft's live story uses the accepted 30 November desktop run.
The final video still needs fresh H10 composer footage. The checked-in
keyless recorded route uses the 18 November headless recording, with
approval by reference. Verify recording and video provenance on each
final link. The organizer recommends the additional GitHub topic
`relate-neo4j-hackathon`. Keep the required `relate` topic on the published
repository. [Organizer checklist](https://relate.devpost.com/)

The earlier Windows judge walkthrough's source-build and proof blocks
passed from a fresh `e784bda` export in a directory with spaces. The App
built with zero warnings and errors. The recorded replay applied 22
events, closed Relate and returned the expected proof row. A second
read-only query left the new snapshot byte-identical. The proof block
rejected the authored preview's successful query with zero matching rows.
Both reviewers accepted the scope and provenance. The command and
verification receipts are under `.relate/judge-walkthrough-proof-20261204`.
[Current walkthrough section](../walkthrough.html#proof)

#### Copyable judge proof on Windows and Linux

The current proof block starts in a fresh PowerShell session from the
checkout root. It uses the source launcher and the checksum-verified
platform Relate binary, then prints the new local `.rl` path and one
read-only proof row. This avoids carrying shell variables from the desktop
build section. The Copy proof command button copies the exact tested block.

```powershell
$trial = 'D:/Constellate/runs/Constellate-Judge-Copyable-Proof-20261204'
pwsh -NoProfile -File (Join-Path $trial 'Windows.ps1')
pwsh -NoProfile -File (Join-Path $trial 'Linux.ps1')
python (Join-Path $trial 'Verify-CopyButton.py')
```

The commands used fresh `28542d7` source extractions in paths with spaces,
PowerShell 7.6.9, the 10.0.403 SDK and existing package caches. Linux ran
unprivileged on Ubuntu 24.04 x64 with networking disabled. Both first
attempts exposed a case-sensitive mismatch between the proof block and the
launcher's `Origin` field. The corrected block exited 0 on both platforms.
Both returned the existing proof row with SHA-256
`4F56227E2619682986DB197073E946AC54BD261469F10179E0BC88EB5E6CF8DE`.
It contains the 23-row failure with row 17 missing, the passing 24-row
result, the Fixer delivery and the exact approved sentence. Repeat reads
matched and left both snapshots and all recorded inputs unchanged.
The offline SDK reported a workload verification notice after the proof.

The browser check compared the copied text after newline normalization
with the tested block. It verified the selectable text fallback when
clipboard access was denied. Windows and Linux receipts are under
`windows-final` and `linux-final`. The proof uses the public 18 November
recording. Both independent reviewers checked the proof bytes, command and
scope. Frozen H4 snapshot, H6 fresh-person replay and final publication
remain pending. No model ran.
[Current source proof block](../walkthrough.html#proof-from-source)

#### Remaining submission steps

1. Complete the remaining live and five-task human review. Close the
   eligible freeze decisions and record the actual composer approval and
   fresh Fixer receipt on the frozen build.
2. Curate the inspectable `.rl` snapshot and prove the documented keyless
   launch from a clean setup with a fresh person. Report platforms at the
   scope actually verified. Review the exact public content, notices and
   reuse before publication.
3. Put the actual approval, fresh receipt and direct terminal query into
   the final video. Verify the video and judge launch links without a
   login, then check the public repository, topic and disclosure in Devpost.

Both README verification routes passed from a fresh tracked-source export on
the Windows SDK host. A read-only query against a clone of the resulting
recorded store returned the same proof as the relocated Windows kit. The
credential and history preflight found 30 remote heads, including 13 outside
the proposed main's ancestry. The local `6a1c079` rehearsal verified a
standalone Git bundle with 1,240 tracked files. Both README commands passed
with empty NuGet caches, and all 122 checked local links resolved. Review
the exact public history and release files. The end-of-day README
update should name Claude Code with Bitdeer `zai-org/GLM-5.3`, point judges to
`BITDEER_API_KEY` in their launch process, and link the tested keyless route
and final inspectable snapshot. [Earlier empty-cache rehearsal](../reviews/2026-12-03-public-source-preflight.md#4-december-standalone-judge-clone-with-empty-nuget-caches)

The refreshed standalone `b42b243` clone passed both README commands
from empty private NuGet caches and returned the same recorded Relate
proof row as the repaired Windows package. All 169 local targets and 58
linked headings or anchors resolved. Review the selected final source
and media against this rehearsal.
[Cold Windows judge rehearsal](../reviews/2026-12-03-public-source-preflight.md#4-december-cold-judge-rehearsal-after-the-windows-repairs)

The `d72f677` source bundle passed a cold Windows rehearsal of the new
shortcut and both README commands. The two recorded routes returned the
same direct proof. All 507 local references resolved across the operator
and submission guides. The fresh-person check remains open.
[Current source rehearsal](../reviews/2026-12-03-public-source-preflight.md#4-december-cold-replay-with-the-repository-shortcut)

The first shot should answer which instruction reached the agent that
wrote the passing file. The change from 23 to 24 recovered rows
shows the consequence. The earlier-rule traversal and the direct query
from the persistent snapshot let judges check the evidence themselves.

The refreshed local publication rehearsal used the exact `dca945f`
tree. It verified a standalone commit, tracked bytes, all checked
links and the changed screenshot. The existing private repository
still has 13 branch tips outside that candidate's ancestry. Keep the
publication destination and final approved source in the H8 record.
[Current source and publication boundary](../reviews/2026-12-03-public-source-preflight.md#4-december-current-source-and-publication-boundary)

The existing solution verification commands, run by the coordinator from the root, are:

```powershell
dotnet build Constellate.slnx -c Release
dotnet test Constellate.slnx -c Release --no-build
```

The authored replay is runnable with `./demo/replay.ps1 -Verify -Moment Passing` and has been
verified without initializing UI. Solution tests alone do not establish the remaining release
deliverables. Define and record actual packaging, snapshot and clean-machine commands when those
features exist; no invented startup command belongs in
the README. Report full outputs, unrun checks and unresolved release issues before delivery.

## Leave alone

Leave all src/, tests/, fixture/, tools/relate/, docs/design/, LICENSE and other briefs alone.
Coordinate required build/package wiring with its owner. Preserve the protected seed/story unless
the coordinator records and reviews a justified contract amendment. Leave root README edits to the end-of-day coordinator.
Perform authorized release/submission steps under the recorded goal authority after verification.
Do not send external messages to other people without a separate explicit instruction. Reference projects and the earlier demo kit remain read only; running that kit
requires the user's separate permission.

## Read before you start

Resolve reference roots through references.local.md; report a missing index/path and proceed.
Read AGENTS.md, build-plan.md, proposal.md's demo/submission requirements, application.md's replay
rules and screens.md first, along with the approved contracts and execution rules. The index has
no separate H reading list; the indexed replay and CI references below supply patterns only.

- DemoBrain: docs/TRACE-FORMAT.md - learn how recordings retain provenance and remain inspectable without assuming Constellate uses its trace schema.
- DemoBrain: src/DemoBrain.Tracing/TraceReplay.cs - learn deterministic playback from stored data; write Constellate's replay fresh and preserve its approved validation semantics.
- AgentMemory: .github/workflows/ci.yml - learn restore/build/test artifact flow for discussion with the coordinator, without importing unrelated test infrastructure or running the reference workflow.
- The design folder: codex/AgentMind_Workspace_Implementation_Brief.md and AgentMind_Checkpoint_Demo.zip - read the earlier checkpoint demonstration and its claimed checks; copy no file and do not run the kit without asking the user.
