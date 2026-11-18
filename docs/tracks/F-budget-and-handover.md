# Track F - Budget and hand-over

Build authority: P1-P9 is approved and autonomous build decisions are delegated; see [build-authority.md](../build-authority.md). Coordinate cross-boundary amendments with the integration owner and review them; no repeated user approval is required.

Status: F3/F4 implementation is verified: both final reviews, local1307/replay, published878d609
CI43944704897 all11suites1307/0/0 on Windows/macOS/Linux and one actual public-App headless
allowance observation. Required independent same-account/window comparison is retained as F8,
currently blocked by unavailable supported reference output; it is not counted passed. Actual
account/reset/session attribution remains unreported where unsupported. C7's quota-bound source
route remains separate open work. The first Claude live story, sub-agent/worktree phases and
bounded Codex tools-read phase have since passed their gates. On18November this is the next
sole phase. F5-A nullable observations/App compatibility and F5-B1 Claude usage are now accepted:
137 current Budget cases, clean integrated build and a single native usage-only read with both
final audits closed. F5-B2 Codex is also accepted after its concrete bootstrap repair, 182 Budget
cases, clean integrated build and changed-code native acquisition. Both final audits closed.
App windows/hearts and hand-over follow these accepted readers. Memory/presence stay later.
F owns Budget, D owns App rendering and the coordinator handles explicit cross-boundary wiring. Use the existing track/budget worktree. Follow [track-increments.md](../track-increments.md)
and the two independent review rounds in [execution-rules.md](../execution-rules.md).

## Goal and ownership

Own src/Constellate.Budget/ and tests/Constellate.Budget.Tests/. Implement allowance readers and
budget/hand-over behavior using reported values. D owns the app's actual gauge/sheet rendering;
B owns authorized host/session operations; C supplies observations where its adapters support them.
The coordinator integrates those boundaries. F must not edit those tracks' folders to finish its UI.

The first result is Copilot's observed allowance and the gauge that agrees with it. Later readers,
hearts and a user-started hand-over follow the build plan's ordered additions. A hand-over carries
the task, rules packet, branch/commit, an editable note and a transcript pointer; the new session
starts with the task id and reads the mind. The overseer proposes; the user chooses.

## Contracts

Read src/Constellate.Contracts/SceneEvent.cs, Ledger.md, schema.cypher, IMindStore.cs and Tools.md,
plus demo/seed.cypher and demo/checkpoint-story.events.jsonl. Use approved UsageRead/settings and
continuation payloads and the host's delivery boundary. If the current contract cannot represent
a required observation or hand-over, coordinate the amendment and review it before dependent work.

Only reported values are authoritative. Missing usage, reset counts or session attribution say
not reported. Claude's entered reset count must retain its user-entered basis and date. A reset
is spent only by a user action. Paid usage is offered only if the user enabled it.

## Per-gate steps and exclusions

1. No budget or hand-over implementation is required for Gate 1 on 20 November 2026.
2. After Gate 1, read Copilot's quota through its documented C# surface and preserve the source
   value, observation time and reset information. Verify the actual surface before depending on it.
   Define missing/stale readings explicitly; do not substitute zero on a failed refresh.
3. For Gate 2 on 27 November, integrate the Copilot gauge with D. Compare it with Copilot's own
   output at the same observation window. Show used-before, session-added and remaining values
   only where readings support them. Explain account-wide concurrent use in session attribution.
4. After Gate 2 and the earlier ordered additions, add approved Claude/Codex readers, hearts and
   the hand-over sheet/flow. Refuse an uncommitted branch hand-over unless the user explicitly
   permits it. Verify that the new session reads the task's rules through the normal host tool.

Before the later slice, exclude hearts, reset spending, additional harness readers and session
launch/hand-over. Freeze is 4 December. Apply the documented cut order: Codex reset spending,
then starting hand-over, then hearts are among the first cuts; a surviving sheet remains labelled
as a recorded beat when no live operation exists. Never claim a proposed hand-over ran.

## Done and tests

Whole-track done is the build-plan condition: the Copilot gauge matches what Copilot itself shows,
and a hand-over starts a session that reads the mind. A first-reader milestone is not whole-track
completion. Record any cut scope rather than presenting its acceptance as passed.

Test source-value mapping, missing and stale observations, tightest-window selection, reset times,
the 80% low threshold and source-backed session deltas. Preserve the warning that concurrent
account use may be included. Test unreported/manual reset counts distinctly, user choice before
handover/reset/paid usage, clean-branch checks and exact packet/delivery linkage through the host.
Visual comparison uses the current budget/hand-over mockups without adopting their example numbers.

The existing project test command, from the root, is:

```powershell
dotnet test tests/Constellate.Budget.Tests/Constellate.Budget.Tests.csproj -c Release
```

It covers the reviewed strict source/policy increment, not a complete gauge or hand-over. Record
actual comparison and integrated hand-over commands when implemented. The public App now has
explicit allowance controls through its existing live startup command; an expanded standalone
budget/hand-over startup flow is not implemented. Report commands,
output, source comparison, unrun cases and required README run instructions to the coordinator.

## Leave alone

Leave all other src/ and tests/ folders, fixture/, demo/, tools/relate/, docs/design/, README.md,
LICENSE and other briefs alone. Coordinate contract amendments under the standing build authority. Rendering and host/recorder changes
go to their owners through the coordinator. Reference repositories are read only.

## Read before you start

Resolve reference roots through references.local.md; report a missing index/path and proceed.
Read AGENTS.md, build-plan.md and application.md's Budget, resets and hand-over section first,
along with the approved contracts and execution rules. The reference index names no dedicated
quota-reader implementation for F; the design's vendor-source links are the starting evidence,
and the reader surfaces must be verified when implementation begins.

- AgentMemory: docs/coding-clients.md - learn observed harness capability boundaries so a hand-over or reader is not offered on an assumed route.
- AgentMemory: samples/CodingMemory/ - learn existing session/hook integration shapes to discuss with C; these are not evidence that a quota API works.
- AgentMemory: docs/coding-contract.md - learn delivery and source-provenance expectations when a new session receives context through the helper.
