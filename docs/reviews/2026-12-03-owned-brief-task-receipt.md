# Owned task brief receipt

The D19 mind host captures an exact user brief with an opaque task ID. Relate
commits the `TaskCreated` receipt and `HAS_TASK` in one transaction. Retrying
the captured action returns the same receipt. The existing `SessionStarted`
event then attaches a `WORKS_ON` link to that task. The brief stays in the
private ledger. An explicit applied recording can restore it inside an
isolated replay. [Ledger contract](../../src/Constellate.Contracts/Ledger.md#user-created-workspace-tasks)

The Windows integration test used the real host and pinned Relate. It verified
the exact Unicode and line endings, refused a workspace mismatch and an HTTP
attempt to forge task creation, and checked the task and session graph live,
after reopening the store, and in recorded replay. The test used a controlled
session event. The CLI launch, observed model, desktop form and full D19
acceptance remain open. No model ran.

```powershell
$proof = '.relate/d19-owned-brief-20261203'
$env:CONSTELLATE_RELATE_BINARY = (Resolve-Path 'tools/relate/bin/relate-windows-amd64.exe').Path
dotnet test tests/Constellate.Contracts.Tests/Constellate.Contracts.Tests.csproj --no-restore -m:1 --results-directory $proof --logger 'trx;LogFileName=task-created-contracts-verified.trx'
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj --no-restore -p:CopilotSkipCliDownload=true -m:1 --filter 'FullyQualifiedName~OwnedTaskBriefPersistsAndLinksTheObservedSessionAcrossReopenAndReplay|FullyQualifiedName~RecordingReplayTests|FullyQualifiedName~HostFlowTests' --results-directory $proof --logger 'trx;LogFileName=task-created-host-and-replay.trx'
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj --no-restore -m:1 --filter 'FullyQualifiedName~ReviewRegressionTests|FullyQualifiedName~CheckpointStoryTests|FullyQualifiedName~RuleRetentionTests' --results-directory $proof --logger 'trx;LogFileName=task-created-store.trx'
```

All 428 Contracts cases, 53 affected Host cases and 14 affected Store
cases passed with zero failures or skips. The initial Contracts invocation
found one stale capability-mask assertion. The updated assertion passed and
the original TRX is retained. The Windows Release App build finished with
zero warnings or errors. From that build, the `--verify-replay --events`
authored route returned 21 events and the `--verify-replay --recording` public
recorded route returned 22. Both returned the passing 24-row result and left
the UI uninitialized. Both independent reviews accepted the backend scope.
