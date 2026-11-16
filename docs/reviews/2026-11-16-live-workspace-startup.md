# D owned live-workspace startup candidate

Status: source accepted after both independent rechecks; b24e3a0 is integrated in7adf331, then
combined with C in e8d887d. Solution861 passes and actual no-model owned startup is verified below.
Scope follows [the bounded increment](../tracks/D-live-startup-increment.md); Root owns integration.

Exactly six paths: src/Constellate.App/Constellate.App.csproj, LiveLedgerSession.cs, new
LiveCodingRun.cs, LiveWorkspaceOptions.cs and LiveWorkspaceSession.cs; new
tests/Constellate.App.Tests/LiveWorkspaceTests.cs. Default replay behavior is unchanged. The
coordinator-authorized App reference to C uses the integrated recording API, not provisional execution.

The owner composes fresh pinned Relate, metadata-only store bootstrap, scoped host/receipt clients,
four original C bindings/preparation and the existing live read model/composer. Fixed registration
lookup routes trusted C file observations without creating authority from payloads. Cleanup attempts
reader, C, clients, host, store and Relate, keeping receipt infrastructure alive while C drains.
Original disposal tasks are retained under concurrent/reentrant calls. No model/approval endpoint
or UI launch is added. RunRoot defaults to LocalApplicationData/Constellate/live; fresh Unix run
permissions are0700 and existing redirect/path guards apply.

An actual reentrant-disposal regression first observed two closes instead of one; retained-task
ownership corrects it. The LiveLedgerSession close also drains after reader/notification faults.
Initial focused11 cases pass, and final full App67 pass (53 baseline plus14 startup), with0 failures/
skips, exit0. Tracked/new path scope and git diff --check pass.

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~LiveWorkspaceTests --logger "console;verbosity=minimal"
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"
```

Tests use real pinned Relate, host and authenticated HTTP with a controlled coding seam. No actual
SDK runtime, SDK authentication/login, model, native UI, bridge launch, new production CLI startup,
solution-wide/replay or cross-platform run occurred for this candidate. Host runtimeconfig/deps
were found beside Host.dll; that is file evidence, not proof of a launched bridge. Production CLI/UI
connection and actual human/live-loop acceptance remain open.

Correctness contract_tool_review and design lifecycle_design_review are inspecting this frozen
six-file candidate while C repairs its independent review findings. Final findings/dispositions,
code acceptance, integration and actual no-model startup compatibility are still pending.

## Final review disposition

Both initial reviews require one repair: LiveLedgerSession publishes the retained shutdown task,
then lifetime.Cancel can synchronously throw from a registered read/composer callback before the
original Stop task launches. Future disposal would receive a permanently pending task. The owner
reproduces1 failing bounded3second case, then captures cancellation failure and always launches/
settles that original Stop while draining reader/send/read work. The original AggregateException
remains the cleanup IOException's inner cause. Repeated disposal uses the same task, and borrowed
store/host remain usable.

Final focused15 and full App68 tests pass,0 failures/skips, exit0; same six paths and whitespace/
hash freeze guards pass. Both final correctness/design source rechecks close with no remaining
required findings. Correctness independently passed14 pre-repair startup cases (10seconds); its
optional post-repair15-case command lost running-session metadata, so its terminal result is
unverified and is not counted as another pass. A coordinator read-only process query later finds
0 matching App-worktree test processes; that does not reconstruct missing test output. No tests
were restarted due to that observation loss.

Author commits exactly the six reviewed files as b24e3a0b3e6364cee4946ec06811bbcd3e2773f2;
worktree clean. No new source/tests after freeze, SDK/model/UI action, main merge or push by owner.

## Integrated and actual no-model verification

On e8d887d, `dotnet restore Constellate.slnx --verbosity quiet` exits0. The full solution command
`dotnet test Constellate.slnx -c Release --no-restore --verbosity quiet` exits0:861 passed,
0 failed/0 skipped across11 suites. Authored replay still passes separately with no UI initialized.

Coordinator builds and runs one fresh ignored diagnostic against the production public owner:

```powershell
dotnet build .relate/app-startup-preflight/app-startup-preflight.csproj -c Release --verbosity quiet
dotnet run --project .relate/app-startup-preflight/app-startup-preflight.csproj -c Release --no-build
```

Build exits0,0 warnings/errors. Actual SDK/HTTP/Relate startup exits0 in7.36seconds. Ready=true
with four committed starts,48 observations and no pending receipts/unavailability/overflow/
uncertainty. Initial pure app state has four sessions and no words, deliveries, artifacts or checks.
After owned close, Ready=false, runtime shutdown returned and accepted recording drains/confirms.
Reopening this exact known persisted ledger (never restoring an SDK session) finds52 events:
four Applied starts, four Applied owned-delete-ack ends and44 raw observations. The pure final
projection has four closed sessions and no invented domain facts; decision heads remain empty.
Native-tail completeness stays not reported. No model prompt, source tool, composer input or UI ran.
This verifies owned startup on this Windows setup; public CLI/UI workflow and the full human live
story remain open. A separate read-only scoped process/path query confirms0 remaining owned
processes and0 connection descriptors in that fresh run after the persistence reopen closes.
