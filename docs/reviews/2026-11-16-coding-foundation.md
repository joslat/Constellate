# C production foundation: reviewed source-only increment

Author: contract_event_review, recorder worktree based on dc42c68. Independent correctness:
contract_tool_review; independent design: lifecycle_design_review. Both final reviews accepted
the ten C-owned source/test/document paths with no remaining required findings. They inspected
source, tests, pinned SDK XML and whitespace; they did not execute native SDK/model/UI actions.

## Accepted scope

One fresh owned Git workspace and one pinned SDK runtime create four independently acknowledged,
proof-verified role contexts. The existing session owner is reused with explicit borrowed-runtime
ownership; the run retains sole runtime shutdown ownership. Client/session authentication and the
final exact six-tool metadata offer gate readiness. There is no Send API and inference stays denied.

Role-scoped read_source/write_source tools accept only two enum targets. Trusted invocation identity
is outside model arguments. Actual writes retain exact UTF-8 snapshots, full digests, stable call/
content identities and prepared/written journal barriers. Only the matching Applied host receipt
confirms a FileWritten observation. The component has no ledger/database writer. Bounded early
events contain identities/timestamps/correlation scalars, with no prompt, arguments or transcript.

Review found no need for another general lifetime abstraction: proof, bridge, sandbox and retained
shutdown rules are reused. Narrow SDK adapters represent different ownership at the infrastructure
boundary. Actual offered-tool filtering and native source-handler behavior still need measurement.

## Findings and dispositions

1. **Required correctness fix — explicit null event data.** Pinned SessionEvent.FromJson accepts
   data:null for assistant.turn_start/end and tool.execution_start/complete. Four pure DTO cases
   confirmed this, and four fake callback cases reproduced NullReferenceException:4 failed/4 passed.
   Two null-safe correlation projections now preserve known identity/time/kind/role and leave
   absent correlation fields null. The focused matrix passes8/8. Both reviewers rechecked the fix.
2. **Clarified failure policy — invalid successful receipts.** A successful task with a mismatched,
   raw-only or otherwise invalid receipt is terminal/unconfirmed for that run. It remains cached;
   repeated calls cannot repost, rewrite or authorize another write. Four existing cases now assert
   same-call failure, no additional sink call, preservation of externally changed working bytes and
   rejection of a different call. A settled transport/task fault alone permits reposting the same
   immutable event. This is an explicit fail-closed policy, not an automatic integrity repair.
3. **Shared completed-task cancellation regression.** The original proof owner could publish binding
   after a synchronously cancelled completed native read. Author demonstrated1 red case and fixed
   cancellation/stopping checks under the existing publication/disposal lock. Both reviews accepted
   that retained ownership and capability publication remain consistent.

## Verification

Author commands in the recorder worktree:

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~NullData|FullyQualifiedName~AFalseReceiptCannotUnblockAnotherWrite" --logger "console;verbosity=minimal"
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"
git diff --check
```

Exit0: affected12/12, full299 passed/0 failed/0 skipped (235 baseline plus64 new), full duration
11seconds. Whitespace check has no output. Initial unsupported source/run matrices reproduced
22 and12 failures respectively before implementation; component documentation retains that evidence.

Integrated author commit8dcd2f8 in merge a083416. Coordinator ran
`dotnet test Constellate.slnx -c Release --no-restore --verbosity quiet`: exit0,644 passed/0 failed/
0 skipped across all11 suites. AHP299, Contracts68, Store31, Mind6, Host66, Hooks4, App53,
Checks31, Fixture26, Budget59, Memory1. Memory remains a scaffold. No desktop/model action ran.

CI43841570486 at55dd4cf subsequently passes all11 suites/644 tests with0 failures/skips on each
of Windows/macOS/Linux, including dashboard freshness and the Unix source-path cases.
The [actual four-context preflight](2026-11-16-four-context-preflight.md) verifies all four bindings
and first-session authentication, then rejects readiness before final tool-offer proof. Shared
runtime shutdown returned, but1descriptor remained and per-context cleanup is unconfirmed.

Still unverified: complete four-context readiness/cleanup, source-tool invocation by a model,
Send/abort/drain, native event-to-host recording, actual generated-source recovery, human composer
approval and UI acceptance. Existing-login status and synthetic tests do not establish these.
