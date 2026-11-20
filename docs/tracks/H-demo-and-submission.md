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
5. Prepare the video from deterministic replay, captions, thumbnail and Devpost text. Supply the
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
