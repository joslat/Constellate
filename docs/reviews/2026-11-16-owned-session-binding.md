# Owned AHP preflight and recorder portability

C implementation ec83ffe is integrated. The read-only public observer keeps its existing API;
private RPC transport is shared with a separate single-attempt empty-session launcher. The
launcher mints cleanup authority only after correlated creation success and validates actual
provider, session/chat membership, workspace and empty state before emitting a private binding.

Independent correctness reviewer contract_tool_review identified three issues and closed them
after fixes: creation/disposal ownership race, empty-history proof based on a projected empty
turn list, and ignored chat scope overrides. Root's independent design review also identified
the lifecycle gap and accepted the corrected boundary: one private transport, a read observer
and narrowly owned control; no general action/auth/approval API. Shared awaitable disposal and
the operation gate serialize ownership publication/cleanup. Bounded1-turn snapshots reject
history cursors, active/pending work and malformed/conflicting scope values.

The owner reproduced four failing regressions, then ran the full AHP suite:53 passed,0 failed,
0 skipped. Published helper acceptance:4 passed, exit0,12.3979seconds. The macOS fixes shorten
socket test names and resolve every physical temporary-root ancestor before unchanged helper
state capture/verified cleanup. The correctness reviewer accepted both repairs; remote rerun
is still required. No reference project or published package was changed.

The sole actual live creation reached its60-second deadline without an acknowledgement. It
was not retried. A passive catalogue read saw34 sessions/3Copilot and no exact isolated-workspace
match; provisional sessions may be hidden. Original nonce and reverse-request counters were not
retained, so they are not reported. No owned handle/binding/cleanup success or B grant/harness
connection is claimed. No prompts/tool actions were sent and existing sessions were untouched.
See the full [preflight evidence](../../src/Constellate.Recorder.Hooks/OwnedSessionPreflight.md).

Next: preserve an original-attempt ticket and sanitized reverse-request counters before any
new controlled live attempt; recover ownership only from positive authenticated proof bound
to that ticket. The current uncertain outcome does not authorize arbitrary adoption/disposal.
UI/live capture, latency and the complete live loop remain open. Whole C is not complete.

## Original-attempt recovery and second measured preflight

Reviewed implementations6cf0c49 and3206e7f are integrated. An opaque original-attempt ticket
retains the nonce and endpoint fingerprint before writing; ownership recovery requires that
ticket, the same authenticated endpoint and positively matching session/catalogue snapshots.
An explicit protocol error permanently rejects the attempt even when its error shape is malformed.
Correctness reviewer contract_tool_review closed the regression findings; independent design
review accepted the narrow ticket/ownership boundary. Eight rejection regressions failed before
the marker fix; the final AHP suite reports84 passed,0 failed,0 skipped.

The second distinct controlled creation used the retained ticket and a120-second bound. It
remained unacknowledged and uncertain; an8-second drain and original-ticket recovery produced no
owned handle. Eight reverse requests were classified Other; recovery observed none. Attempted=true,
Acknowledged=false, Rejected=false, WasUncertain=true, CleanupClaimed=false, Closed=false.
No prompt/tool action, B grant, arbitrary adoption or disposal of another session occurred.
The first and second uncertain resources must not be retried as if they were owned.

Replan: bring the SDK-owned empty-session route forward while preserving all binding requirements.
The current candidate has113 synthetic tests after two lifecycle/isolation fixes. Final independent
correctness reviewer contract_tool_review and design reviewer lifecycle_design_review closed both:
Git uses an OS-only environment plus private empty configuration/template and verifies the real .git;
runtime shutdown retains one owning ForceStop task followed by Dispose, with wait timeouts uncertain.
The owner committed the reviewed five-path candidate as4f4d10e in the recorder worktree; integration
remains pending. No actual SDK session/model/private connector has run. Full preflight notes
remain in the recorder worktree until their reviewed integration; this report records the measured
outcome without claiming that worktree source is already in main.

## Integrated SDK lifecycle and first actual headless probe

The candidate and preflight note are now integrated in2a5c628. The complete command
`dotnet test Constellate.slnx -c Release` exits0 with442 passed,0 failed,0 skipped, including113
AHP tests. This supersedes the earlier candidate-only integration status above.

The coordinator built a local ignored probe project referencing the public recorder facade and ran:

```powershell
dotnet build .relate/sdk-empty-probe/sdk-empty-probe.csproj -c Release
dotnet run --project .relate/sdk-empty-probe/sdk-empty-probe.csproj -c Release --no-build
```

Build:0 warnings/errors. The probe created one fresh private workspace/state and called CreateAsync,
ObserveBindingAsync, CloseAsync, and finally DisposeAsync on that one launcher. Actual creation
acknowledged the generated identity. Strict observation threw InvalidDataException. Final output:
Attempted=true, Acknowledged=true, BindingVerified=false, LocalAttachmentDisposed=true, Deleted=true,
WasUncertain=false, ShutdownReturned=true;1.06seconds. The process returned failure, not a binding.
A read-only process check found0 remaining executables under the owned probe/recorder build paths.
No prompt, model/tool call, supplied credentials, authentication flow, existing session or UI ran.

Next: fixed-enum/boolean observation diagnostics and event counts before changing the guard. A
successful creation and cleanup do not establish the missing start/context facts. The exact source
of rejection remains unreported; optional Git context and extra startup events are hypotheses only.

CI43826855444 at384a870 completed with Windows success and macOS/Linux failure in the malformed
explicit-error theory. The owner identified a likely fixture scheduling barrier: reader progress
need not imply settlement of a RunContinuationsAsynchronously response wrapper. Preserve the
no-adoption invariant and prove the fixture repair with a deterministic failing case. No production
recovery bypass is authorized. All three progress freshness steps passed.

The fixture repair37907ab is integrated in5c194b4. Independent correctness reviewer
contract_tool_review and root design review accepted the actual retained-response completion
barrier, unchanged strict assertions and absence of a production test hook. A controlled held
completion reproduced1failed/8passed before the repair;9focused and114 complete C tests pass.
Root `dotnet test Constellate.slnx -c Release --no-restore` exits0 with443 passed,0 failed/skipped.
The terminal-only authored replay also exits0 with21 applied events and correct stale/provenance
results; UiInitialized=false and its owned child is absent after exit.

Remote repair verification is now complete: CI43827946909 at09160db succeeded on Windows
(job133166108100), macOS (job133166107816) and Linux (job133166108242). Each parsed log contains11
suites,443 passed,0 failed,0 skipped, including114 AHP tests. All three freshness steps also pass.
The separate six-path SDK diagnostic slice has passed independent correctness and design review
without material findings; author144 tests pass after25 failing-before requirements. It preserves
the strict predicate, exposes only fixed enum/scalar/count facts and does not grant a binding.
Its actual native observation, private connector and complete live loop remain outstanding.
