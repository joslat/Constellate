# Track H - Demo and submission

Build authority: P1-P9 is approved and autonomous build decisions are delegated; see [build-authority.md](../build-authority.md). Coordinate cross-boundary amendments with the integration owner and review them; no repeated user approval is required.

Status: H3-A first-live curation and explicit recorded replay is accepted after both final audits;
see [the bounded package](H-release-readiness.md). The reviewed/integrated authored replay uses
real Relate and the app's no-UI verification path. It replays21 design events; explicit recorded
input replays22 exact selected live observations. H10's fresh frozen-build recording,
snapshot, self-contained packages, fresh-person run, video and submission remain open. Continue
each slice after [its prerequisites](../track-increments.md) in the existing track/demo worktree.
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

Use the relocated Windows kit from `1ee04d6` for this rehearsal. Both
keyless routes passed, and the exact privately staged Claude Code 2.1.334
was used for three headless startup and close probes in one new Git
workspace. The configured flag read true, false and true across the
bounded first open, ordinary reopen and bounded reopen. All three
preserved the workspace identity and closed with zero CLI starts or
role results. The installed 2.1.335 binary stays available. The staged
2.1.334 matches the successful owned settings run. See the
[startup evidence](../reviews/2026-12-03-claude-client-limits.md) and
[owned settings run](../reviews/2026-12-03-claude-owned-settings.md).

First run the [five-task participant walkthrough](../acceptance/ui-ux-legend.md)
before reviewing the demo sequence below. Record the observed outcomes,
where help was needed and prior familiarity. The walkthrough and the live
rehearsal are separate. A pre-freeze live rehearsal yields engineering
evidence. H10 still needs the fresh recording from the frozen candidate
after D9.

For a fresh owned Windows live workspace, start from the verified local kit
and the privately staged executable. The operator's `BITDEER_API_KEY` stays
in the process environment. The four-role run uses Claude Code and
Bitdeer `zai-org/GLM-5.3`. This launch sets a US$0.25 client-estimate
threshold, eight turns, 8,192 output tokens and a configured 131,072-token
context per Claude child. A child may stop at its configured limit. The
accepted prior four-role run reported US$0.206333 as its client estimate.
The US$3 operator allocation remains an estimate for the rehearsal.
Provider usage and billing remain unreported.

```powershell
Set-Location C:\git\Constellate
$kit = (Get-Content .relate/claude-limits-20261203/relocated-path.txt -Raw).Trim()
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
| 1:32–1:50 | Run the short query against the `.rl` file, then show the judge launch and repository | “This is the same graph in an inspectable file. You can run the recorded replay without a key or an attached agent.” |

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

The shorter terminal shot can return just the two counts, missing rows,
Fixer role, file and sentence. This exact projection already ran on the
[public replay snapshot rehearsal](../reviews/2026-12-03-windows-snapshot-rehearsal.md).
It returned 23 and `[17]`, 24 and `[]`, `Fixer`, `ImportBatch.cs`, and the
original approved sentence. Before publishing, repeat it against the final
public snapshot on the intended judge platform.

```powershell
$snapshot = (Resolve-Path .relate/snapshot-rehearsal-20261203/run-7529f6b0/recorded-replay.rl).Path
$query = 'MATCH (passing:Check {passed:true})-[:CHECKED_AGAINST]->(file:Artifact)<-[:PRODUCED]-(fixer:Session)-[:RECEIVED]->(packet:Packet)-[:INCLUDES]->(rule:Revision)-[:DERIVED_FROM]->(human:Interaction) MATCH (rule)-[:SUPPORTED_BY]->(failing:Check {passed:false}) WHERE file.path=$path RETURN failing.rowCount AS rowsBefore,failing.missing AS missingBefore,passing.rowCount AS rowsAfter,passing.missing AS missingAfter,fixer.role AS session,file.path AS file,human.text AS approvedInstruction'
& $relate query $query --database $snapshot --read-only --jsonl --no-agent-mode --param 'path=ImportBatch.cs'
```

For the video close-up, the retained one-row result also reads clearly
when piped through `ConvertFrom-Json` and
`Format-List rowsBefore,missingBefore,rowsAfter,missingAfter,session,file,approvedInstruction`.
The relocated kit's Relate binary repeated the read-only query with exit 0
and the snapshot SHA256 stayed unchanged. The receipt is `relate-closeup.jsonl`
beside the reference frames.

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
