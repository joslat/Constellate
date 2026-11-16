# Avalonia recorded Workspace increment

Reviewed implementation d403877 is integrated (b2315d2). It provides the Avalonia12.1.6 frame,
Workspace canvas, Inspector, selection, replay scrubbing and three checkpoint moments. Composer
and actions are disabled in replay. App.Tests uses xUnitv3.2.2 for Avalonia12 headless integration.

Independent correctness reviewers contract_event_review and contract_tool_review and design
reviewer plan_scope_review found and re-reviewed substantive projection/presentation issues:

- Passing checks and control prose could claim unobserved deliveries. Shared ReplayNarrative now
  uses applied prefix relationships and unique paths; missing/ambiguous paths are described honestly.
- Candidate confirmation and missing SUPERSEDES hints lost history. The reducer now follows the
  original candidate/current head and retains words, basis, proposer and evidence.
- Actual A streams install an initial assumption through InputNeeded, without a rule bootstrap.
  The app now installs that HEAD, excludes it from waiting gates and finds the later pending
  replacement. Canvas styling consumes the same pending facts.
- Raw-only/generic events could select named moments. Only applied recognized state anchors them.
- Offset timestamps were labelled UTC without conversion. Display clocks now convert to UTC.
- Invalid recordings/undefined numeric moments bypassed unavailable-state handling. They are rejected.
- Canonical input lost source origin/receipt/recovery metadata. Explicit authored loaders and
  FromRecordedEvents retain that distinction; original records remain available.

Red-before-fix evidence: two three-case runs, a further three-case HEAD/path run, two assumption/
Waiting cases, and one rendered-pixel case (29 amber pixels where neutral assumption expected0).
An intermediate assertion was corrected: both chat1 and chat3 are stale at approval until the
reviewer's separate delivery. Final source re-review closed all material findings in this slice.

Author ran from .worktrees/app:

```
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore
Passed:20, Failed:0, Skipped:0.
```

The tests cover actual headless rendering/pointer interaction, prefix state, origin/raw metadata,
history, clocks, startup errors and neutral-assumption/amber-waiting styling. Author regenerated
and reopened waiting.png, impact.png and passing.png under the test output Rendered directory
against current mockups19/20/21. Both original reviewers inspected actual renders; root inspected
passing.png. These are application renders of authored data, not evidence of a live harness run.

A native preview was opened during earlier validation, but screenshot capture stalled. The owned
process was verified by its exact executable path, stopped and confirmed gone. Computer-use work
was closed. Native visual/lifetime acceptance is not claimed. The copied OFL licence had one
trailing space reported by Git; it was normalized in1ed02d5 without changing its words.

Not run for this slice: desktop/store lifetime composition, actual human/harness capture,
cross-platform runtime or Gate2 views/composer. Runtime composition is the next reviewed increment.

## Real-store presentation parity

Coordinator added assertions to the actual HTTP/MCP/Relate/fixture test (46598c5): canonical
records project the same heads/text/stale holders as store queries; Waiting is the actual pending
replacement; Passing has the same unique packet path. After a later helper recall, two store
associations exist and the final app prefix deliberately selects no arbitrary path. The first
test assertion mistakenly expected one association after recall and failed; corrected temporal
assertions passed the focused real-loop test. Independent review accepted this parity evidence.

## Last integrated solution run

On46598c5, coordinator ran dotnet test Constellate.slnx -c Release: exit0,235 passed,0 failed,
0 skipped. App20,Host52,Store31,Ahp29,Hooks4,Contracts68,Mind6,Checks13,fixture10; Budget and Memory
still have one scaffold test each. Those two passes do not establish their features. D's later
runtime-composition work is not included in this235-test checkpoint.

## Owned real-store replay runtime

Implementation9707076 is integrated in8eea9ac. ReplaySession starts one checksum-verified
Relate child in a fresh run directory, loads authored events through B, reads back canonical
records and gives their projection to the desktop. It starts no HTTP listener or model and
supplies no shared-mind export path. CLI options select the file, binary, isolated root and moment.
The --verify-replay path queries the actual store without initializing Avalonia.

Independent correctness reviewer plan_scope_review accepted the runtime after withdrawing an
incorrect architecture concern: installer and runtime consistently select OSArchitecture.
Independent design reviewer recorder_design_review identified a shutdown deadlock risk after
the UI dispatcher stops. The owner reproduced it with a non-pumping synchronization context,
then moved invocation of asynchronous disposal onto Task.Run. Re-review closed the finding;
real child cleanup uses the same boundary. App's complete suite now passes28/28,0 skipped.

The coordinator reran dotnet test Constellate.slnx -c Release on8eea9ac: exit0,243 passed,
0 failed,0 skipped. Native visual acceptance, macOS/Linux execution, live capture and the later
views/composer were not run. Headless runtime-passing.png was inspected by the implementation
owner; its contents remain authored design data.
