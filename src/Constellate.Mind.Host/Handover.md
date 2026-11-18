# B9 hand-over Host foundation

Accepted18 November2026 after both final correctness/design audits. The final repaired candidate
passes104 unique Host cases, a clean solution build and authored no-UI replay. Native C21 and
the App sheet remain separate, planned dependencies.

18 November2026, from reviewed HO1/dcccd96. App-only API over the existing workspace-bound
IMindStore; no additional database, store operation or model approval/start tool. Store/Git source
and42 focused cases passed both component audits. This Host candidate is not a native launcher
or completed hand-over sheet; C21/F6/D7 remain later in this same package.

## Trusted owner API

MindHostOptions.Handoff is optional. Configuration binds one trusted checkout/task/goal, one
fresh least-authority Claude registration, an owned source-session set in other harnesses and
the owner's quiescence callback. The recipient session cannot share any additional registration,
including a non-tool lifecycle/helper credential. Normal
hosts retain their existing four tools and helper behavior.

1. CaptureAsync(source, exactNote, explicitDirtyOverride) captures a sealed action/Git stamp;
   it writes nothing. Only the owner can supply the source set/task definition. The Store checks
   exact Task.goal and source/task/harness membership when authorizing.
2. AuthorizeAsync records the original captured request. Lost acknowledgement retries the same
   event/id/time. A raw-only or mismatched receipt cannot authorize a launch. A different capture
   cannot replace this owner's retained action.
3. After preparing the native configuration, AdmitLaunchAsync freshly revalidates Git and source
   quiescence, consuming exactly one launch admission. It starts no process. The caller retains
   its original launch task; another admission is refused. Git policy must be trusted/quiescent
   as HO1 states; this is no repository execution sandbox or exclusive lock.
4. The trusted native owner calls ObserveStartedAsync only after positive actual process start,
   before task-id-only stdin. A planned registration never creates an observed session. Start/
   end captures are immutable; ObserveEndedAsync requires an actual observed exit, not disposal
   inference. Lifecycle callbacks in ordinary tests are explicitly controlled input.
5. The recipient sees only read_handover and read_decision. Before committed authorization and
   observed start it cannot read context. Wrong task/key and other tools/routes (including helper
   profile/recall/remember, events/checks) are forbidden before lookup. Context captures a bounded
   immutable key set and exact goal/note/Git/reported-pointer snapshot, not a rule packet. The
   returned WorkingDirectory is trusted local launch context. Transcript is initially not reported.
6. Own read_decision calls resolve current heads for those keys and create normal recipient
   packets. No hand-over link is created just because the Host returned them. The C21/native
   observer must correlate actual context and packet results with canonical receipts.
7. Only that trusted owner invokes ConfirmNativeReadsAsync with already-correlated context and
   packet refs. The original confirmation is retained for acknowledgement retry; changed refs
   conflict. The Store rechecks actual receipt/recipient/key coverage before HANDED_TO. Confirming
   after a genuine exit does not infer an active process, task success or model use. Source end
   is never invented.

All operations publish/retain their actual Task.Run workflow behind a small admission gate.
Every successful return, including a cached result or delayed rule read, checks cancellation and
owner closure before publication. Dispose cancels and
joins every original operation before disposing resources; known operation faults stay with
their original caller. This preserves uncertain acknowledgements without silently replacing a
native attempt. App publication still checks its own closed/caller state after awaiting.

RecordingReplay restores the internal hand-over role only for explicitly Applied recognized
records with reserved host ids. Authored/raw history never gains it. Replay retains Bootstrap
(refused by live stores) and excludes ComposerWords. It restores recorded read-only state, not
operational launch or physical human-origin authority.

## Current verification

Combined Host command from Main:

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore -m:1 --filter 'FullyQualifiedName~HandoffHostTests|FullyQualifiedName~ControlledHandoverUsesRealGitRelateMcpAndExactTaskGoalThenReadOnlyReplay|FullyQualifiedName~RecordingReplayTests|FullyQualifiedName~HostFlowTests|FullyQualifiedName~HelperAdapterTests|FullyQualifiedName~ComposerHarnessTests|FullyQualifiedName~SessionlessComposerTests|FullyQualifiedName~EnteredResetBalanceServiceTests' --logger 'trx;LogFileName=host.trx' --results-directory .relate/handover/host-v2 --logger 'console;verbosity=minimal'
```

Original13614 terminal0: **99passed/0failed/0skipped**,12s. Eleven new Host cases, two real
Git/Relate/HTTP/MCP/replay cases and one new replay case join existing protocol/composer/helper/
entry/replay regressions. Controlled callbacks are not native harness/human evidence. One first
test-only init-property assignment compile failure is retained separately, not a production RED.
All pre/post source pins are checked privately. That initial candidate also builds the solution
with0 warnings/errors and replays21 authored events with UiInitialized=false. These are retained
pre-fix results, not final acceptance.

Final review found three required P2 edges: an uncooperative read returning success after cancel/
close, source readiness becoming stale across awaited Git validation, and non-tool recipient
credential aliases bypassing scoped routes. Genuine RED results are retained: held reads0/2 and
admission/configuration3/3 (three unchanged invalid-config cases pass). The narrow repairs add a
central final return guard, an outside-lock post-Git quiescence check and exclusive recipient
session registration. Expanded verification passes104/0/0,19s, with both final rechecks closed.
Current solution build passes0 warnings/errors,15.21s, and authored replay passes21 events with
UiInitialized=false. See the Root review record for exact freezes/results and retained REDs. Native recipient
and App hand-over acceptance remain later. No model/account/profile/reset/UI/CUA operation ran.
No reference source was copied or adapted.
