# Track D — App

Build authority: P1-P9 is approved and autonomous build decisions are delegated; see [build-authority.md](../build-authority.md). Coordinate cross-boundary amendments with the integration owner and review them; no repeated user approval is required.

Current priorities D16–D24 cover the desktop frame, native Memory Navigator and seven-step workspace lifecycle in that order. [Current tasks and phases](D-workbench-and-lifecycle.md)

Status: Workspace, Timeline, ledger Memory, first actual live loop, sub-agent/worktree and hand-over
UI are accepted in their recorded Windows/headless scopes. [G4/D8 App search](D-memory-search.md)
is accepted by both final audits: component71/currentfullApp462/build/replay/442pins, seven controlled
frames and an actual local-provider App question with exact source/integrity/positive cleanup.
D11 bounded Presence is accepted under [its brief](D-presence.md): currentfullApp481/build/replay/
446pins and both final audits. Home registry remains deferred Should; freeze/release-readiness is next.
Native/manual/portable/release remain open;
no native UI was launched by the agent.
Follow [execution-rules.md](../execution-rules.md), including independent correctness/design review,
and use [track-increments.md](../track-increments.md) to bound the active milestone slice.

## Goal and ownership

Own src/Constellate.App/ and tests/Constellate.App.Tests/. Add Avalonia 12 and build the frame,
then Workspace now, Timeline, Memory and Presence, each on the authored recorded story first.
The existing executable supports authored replay and automated headless rendering. Native/manual
acceptance remains separate from those verified headless components.

Follow application.md: fixed scope bar, view rail, stage, side panel with pinned composer, time
strip and attention lane. Start with one harness and sessions in order. Rules sit above sessions;
files and checks sit below. Keep selection, scope and replay time across view changes. Replay is
read only. Use Night chart tokens, Inter and JetBrains Mono, and the marks in the visual language.

## Contracts

Read SceneEvent.cs, Ledger.md/schema.cypher and demo/seed.cypher, IMindStore.cs, Tools.md and
demo/checkpoint-story.events.jsonl. Read from the fixture from day one; do not wait for live tools.
Submit composer approvals through the host, never write the store from a view. Coordinate contract amendments through the integration owner under standing build authority. Unknown usage, timing, state and provenance say not reported.
The authored fixture and mockups remain labelled design previews until a real recording exists.

## Done and tests

Done, exactly as the build plan defines it: each view matches its mock-up on the recorded story,
checked by eye against the Screens tab. The screens above Earlier set are current.

Visually compare the three main Workspace now states against mockups 19, 20 and 21: a proposal
waiting, the impact of the user's words, and the passing path. Compare Timeline with 24, Memory
with 25 and Presence with 26; example budget numbers are not fixture observations. Use 15 for
the style kit and 14 for composer states. Later workflow/worktree/harness additions follow the
build plan and its gates, not the older simultaneous-three-harness layout.

Add headless tests where they verify behavior: replay order, preserved selection, composer disabled
in replay, no fabricated observations and stale-holder/provenance selection. Record which visual
comparisons were performed by eye and which were not; a smoke test is not visual acceptance.

Run from the root:

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release
```

Report commands/output, observed visual comparisons, what did not run, and the eventual app run
command for the end-of-day README session. Tests ship with the code they cover.

## Leave alone

Leave all other src/ and tests/ folders, fixture/, demo/, docs/design/, the mockups, README.md,
LICENSE and other briefs alone. Contracts belong to the user. DemoBrain is a private read-only
reference without a licence file: copy no file, build nothing and run nothing there.

## Read before you start

Resolve reference roots through references.local.md; report if it is missing and proceed.
Read AGENTS.md, the design's build-plan.md, application.md, screens.md and visual languages first.

- DemoBrain: src/DemoBrain.Engine/ — learn the event-driven engine/render boundary; write Constellate's own design fresh.
- DemoBrain: src/DemoBrain.Avalonia/MemoryBrainControl.cs — learn how one Avalonia control hosts a compositor visual.
- DemoBrain: src/DemoBrain.Tracing/TraceReplay.cs — learn deterministic playback from persisted observations; do not silently discard malformed Constellate events.
- DemoBrain: tests/DemoBrain.UiTests/ — learn headless window checks and image comparisons without treating a design drawing as a running screenshot.
