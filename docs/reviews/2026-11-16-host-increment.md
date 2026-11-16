# Mind host, initial Gate 1 increment

Implementation e79bec6 is integrated. It contains pure MindPolicy, one HTTP/MCP dispatcher,
registered bearer/scope authorization, event/check intake, application-only composer approval and
the three AM-shaped helper calls. Init/config generation is a separate pending increment.

Correctness reviewer contract_event_review found receipt scanning before helper-owner authorization
and an embedded URL bypass in source metadata. The reviewed policy now assigns private helper
operations to application owner constellate-helper, authorizes the bound logical session before
lookup and requires consistent harness bindings for shared-session registrations. External owner
names never grant HostIdentity. Embedded URL syntax is rejected. Three regressions failed before
fixes (12 others passed), then all15 helper tests passed. Re-review closed both findings.

Design reviewer plan_scope_review found remember's agent-asserted turn text marked Observed.
A regression failed with expected Reported/actual Observed; remember is now Reported raw capture,
while actual host recall issuance remains Observed. Re-review accepted. The business-rich test
double is preliminary transport infrastructure, not a second production store or proof of A's
ledger invariants. Actual host/store/fixture acceptance is the next integration step.

Implementation worker commands in .worktrees/mind-host:

```
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore
Passed:34, Failed:0, Skipped:0, exit0.
dotnet test tests/Constellate.Mind.Tests/Constellate.Mind.Tests.csproj -c Release --no-restore
Passed:6, Failed:0, Skipped:0, exit0.
```

The Host tests use real loopback Kestrel and the official MCP client, including the scripted
eight-step loop, authorization-before-lookup, namespace/approval isolation, malformed inputs,
empty recall and durable helper retries across host restart. Their ledger is a test double.
The official MCP ASP.NET Core SDK2.4.0 is pinned; no reference project source was copied/run.

Coordinator ran dotnet build Constellate.slnx -c Release on integrated50354a2:
Build succeeded,0 warnings,0 errors. Not run at that point: real host/Relate eight-step integration,
installed AgentMemory helper, native app lifetime composition, live harness, macOS/Linux execution,
init/config generation or release packaging. Those remain required; no whole-track completion claim.

## Measured helper and replay follow-ups

The unchanged published helper actually dropped oversized context although the host had issued its
revisions. Three host requirement tests failed before9880cd3. The reviewed fix budgets full default-
STJ response5904 UTF16 characters plus64KiB, retains whole rules and continues after oversized items.
Host suite then passed38. Four actual packaged-helper tests now confirm exact retained text/ids,
including Unicode/CRLF and skip-large/continue; both independent reviews closed and small fresh-
delivery/cleanup test improvements were applied. Source870aa0f is integrated.

Reviewed0380671 adds application-only RecordingReplay authored/recorded import. It structurally
validates the complete input before per-event commits, preserves sequence/content/offset/disposition,
and excludes ComposerWords authority. No new tool/route/store operation exists. Focused14 tests
passed, including real Relate21-event authored and recorded/raw-delivery replay; full Host52passed.
This restores a presentation replay, not operational owner/composer authority; use H's clone workflow
for the latter. Both reviewers accepted. App lifetime integration remains separately under review.
