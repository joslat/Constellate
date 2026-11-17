# R7 source-bound publication — active increment

Store owner works in `.worktrees/store`, branch `track/store-publisher`, from accepted isolated
Core/Host/pointer base `cc6edf18a91639d145213b7ccd6e5db6539cee64`. Production and test changes
remain Store-owned. This is part of B7, not a new delivery phase. File-candidate approval is
a subsequent increment; no full B7 or live-loop acceptance follows from these cases.

## Initial real regressions

The owner records commands, logs and exit files in `src/Constellate.Store.Relate/MindPublisher.md`
and ignored `.relate/publisher-review` in that worktree.

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~MindPublisherTests --logger "trx;LogFileName=publisher-red.trx" --results-directory .relate/publisher-review --logger "console;verbosity=minimal"
```

Original40220 exits1:0passed/2failed. One successful legacy publication leaves its source digest
stale. A separate committed approval remains Conflict after another dirty note is reverted and
reconciled. These are owned real Relate/API/filesystem failures, not setup or compiler failures.

The same command after the first implementation, with `publisher-first-green.trx`, runs as
original39982 and exits0:2passed/0failed/0skipped,23seconds. Root independently reads both saved
TRX files: RED total2/passed0/failed2/Failed; green total2/passed2/failed0/Completed.

## Remaining gate

Expanded interruption, cancellation, linked-source identity, dirty-vault/race and access-metadata
tests, full current-source Store verification, immutable freeze and both independent reviews
remain required. Platform evidence and coherent Main integration are separate. The private stage
must stay private until intended publication; preserve required destination access before rename
and existing configuration bytes/mode without changing arbitrary caller directories or applying
post-install setters to newer files.

Caller integration must reconcile a fresh trusted observation and then explicitly invoke
RecoverExportsAsync so that a reverted dirty note can release an existing retryable intent.
Immutable old-request lifecycle retries remain read-only. This caller increment follows the
publisher's acceptance gate; it is not silently added to the currently frozen App candidate.

## Frozen tested code and active review

Seven source/test files are hash-frozen against basecc6edf1; eighth MindPublisher.md may receive
evidence-only prose updates. No production/test edits are planned while original full82341 is
live with publisher-full-v5.trx/log/exit. Design review is active on that frozen code; correctness
review remains required. Expanded affected45748 reports21pass/1fail: its canonical-fence fixture
used invalid HarnessObserved payload before Seq advance. That setup was corrected to valid raw
UsageRead; it is not counted as a production RED or a weakened schema check.

| Source/test path | SHA256 |
|---|---|
| MindExport.cs | DBF3ED8FC562A43729CA2BBA3E69E88762CFAB481C4B992653E6505B46FCBCBB |
| MindPublicationAccess.cs | B0D2BECF1BDCF52FA4D69DE3FB56F2A848E32E5A2F4CFCADFA258E634F575903 |
| RelateMindStore.cs | E9AA292EB6A8FF9889E8778C172DDF30426A99B82A67D041C1F35A9C527C3DB2 |
| SharedMindLifecycle.cs | 2917A4FA97110DDF4D13AF8C2836D4DAB226D25BB41B86DDBF8FCCB4451100DE |
| SharedMindSourceBinding.cs | 8B1A645EDB6ED0A0C18211EBC411935D201E260E0086570506980348E52AB98E |
| MindPublisherTests.cs | F412E43D7CB68825F8C47F14DD3113AD3327C983EFF74DDFA6FA4F074C2A3482 |
| StoreBehaviorTests.cs | A6B1E3EBF442DD73DECB6DBBA0C844DB1E7E4A6BCEE2BCA27E943FDB0116F0A4 |

Only controlled owned repositories and the pinned Relate binary are involved. No actual Root
store/data/ACL, native Copilot/model/auth/UI, reference project or external publication is exercised
by these tests. No result is inferred for the expanded cases or Unix behavior on Windows.
