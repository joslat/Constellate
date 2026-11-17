# Shared-file candidate approval

This Store increment implements the existing composer-only approval operation for a persistent
operational file candidate. It does not turn a candidate into a proposed Revision or invent a
Session, Harness, proposer, check or source timestamp. Trusted composer words create a fresh
user-stated Revision and an actual sessionless `InputAnswered` observation with `Harness.None`.

The command authorizes the real Interaction before returning an immutable prior approval. A
durably identified file-target retry is read-only even if the selected branch later changes;
it does not initiate publication. Explicit `RecoverExportsAsync` owns recovery, while a first
approval still attempts guarded publication. Ordinary session approval/recovery is unchanged. A new
approval rejects ambiguous persistent target kinds and validates the selected source, current Git
binding, fresh protected bytes, pending candidate, note generation/digests and expected head.
Head, exact-word derivation, canonical event/receipt, operational resolution and lifecycle/source
versions commit together. Original imported claims and source bytes remain unchanged until the
existing guarded R7 publisher acknowledges publication. Its source/access/intent guards are not
changed by this increment. An unrelated pending note blocks whole-vault publication.

Canonical-only write replay cannot restore the missing imported baseline or operational candidate.
Historical presentation and real Host/App caller integration are separate. Full B7 acceptance,
stable App reopen and platform verification are not claimed by these local Store tests.

## Local evidence

All commands run in the owned Store worktree. The pinned Relate child and Git repositories are
private controlled fixtures; no Root data, model, SDK or native UI is used. Results are retained in
ignored `.relate/file-approval/` with a console log, TRX and explicit exit file for each original
operation. No retry of a still-running operation is used.

Initial public-operation regression command:

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter 'FullyQualifiedName~FileCandidateApprovalTests' --logger 'trx;LogFileName=file-approval-red.trx' --results-directory .relate/file-approval --logger 'console;verbosity=minimal'
```

Original operation55152 terminated exit1: zero passed/two failed. Both actual real-store approvals
reached the old proposal lookup and failed `Candidate proposal does not exist`; this was not a
build or fixture-setup failure. Artifacts: `file-approval-red.{trx,log}` and
`file-approval-red-exit.txt`.

The same initial two cases after implementation (TRX/log stem `file-approval-first-green`,
otherwise the same command) ran as original54460 and terminated exit0: two passed/zero failed/
zero skipped, console24seconds. They prove exact Unicode/CRLF human words, fresh result and real
derivation, no fabricated candidate Revision/session/None-harness node, atomic coherent versions,
unchanged imported claims/working bytes, unrelated-note resolution retention and immutable retries.

Original88444 expanded focused command (TRX/log stem `file-approval-expanded-green`, same class
filter) terminated exit0:14passed/0failed/0skipped, console2m42s. It includes retired/superseded,
unobserved-byte/branch, cancellation/recorder-words, competing approvals, actual persistent kind
collision, linked-source rejection, real A+B resolution/restart/publication and canonical-only
replay rejection. This run preceded the read-only retry correction.

The narrow configured-export retry regression used filter
`FullyQualifiedName~ConfiguredFileApprovalRetryReturnsItsOriginalResultWithoutRecoveryOrCurrentBranchAdmission`
with the same test project/options and `file-approval-retry-red` stem. Original81683 terminated
exit1:0passed/1failed,13s. A real published approval followed by a branch switch incorrectly
failed in the outer export recovery binding check. This is a genuine product RED, not setup.
The correction uses the immutable persisted file-target marker on `LedgerApproval`; no ID prefix
or outer mutable trial flag selects retry behavior. First approvals still attempt publication.

Final affected command (same durable console/exit capture convention):

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter 'FullyQualifiedName~FileCandidateApprovalTests|FullyQualifiedName~ComposerApprovalKeepsIssuedAssumptionAndRetrySurvivesLaterHead|FullyQualifiedName~RecorderCapturedUserWordsCannotApprove|FullyQualifiedName~LiveApprovalEventsReplayWithOriginalCandidateAndExactWords|FullyQualifiedName~ConcurrentProposalsCompareExpectedHeadAndPreserveTheLosingGate|FullyQualifiedName~ApprovalAliasCannotChangeImmutableFacts|FullyQualifiedName~ImportedStateClaimSurvivesRealApprovalAndReadFenceNeverExceedsItsCanonicalPrefix' --logger 'trx;LogFileName=file-approval-affected.trx' --results-directory .relate/file-approval --logger 'console;verbosity=minimal'
```

Original90078 terminated exit0:28passed/0failed/0skipped, console4m9s. The saved TRX is Completed
with28 individual Passed results and zero errors/timeouts/notExecuted. Its21 new real-store
cases cover the initial requirements above, immutable retries of both published and pending
file approvals after a branch switch, both ordinary-session/file expected-head admission orders,
actual child restart at OriginalMoved/TargetMoved, and cancellation after durable approval.
Recovery preserves the canonical event and receipt, resolves the actual source and publishes
the exact human words without another approval. The other7 cases preserve existing issued
session assumption/history, recorded-word refusal, approval-alias immutability, session replay,
competing session proposals and imported original-state claims.

This is local Windows evidence. The21 new cases have no platform early-return guard. Their
Git/Relate sources, failure injections and text are controlled fixtures, not actual model output
or user workspace changes. Canonical-only replay rejection does not establish full operational
restoration or stable App reopen. No full Store suite, real Host/App integration, authored story
replay or changed-source platform run was claimed at that affected-only freeze. Exporter/access/
Core/schema source files remain unchanged. Subsequent independent reviews and full Store proof
are recorded below.

## Reviewed-source full verification

Both independent correctness and design/privacy source reviews closed commit
`e6d532c3c273d8d4f58011f498714f7b7f56525c` without required findings. The exact five-path scope,
clean tree, whitespace and supplied hashes were checked. Review was source-only; it did not
stand in for runtime, caller integration or platform evidence.

After both closures, the one authorized full run rebuilt the same reviewed source:

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --logger 'trx;LogFileName=file-approval-reviewed-full.trx' --results-directory .relate/file-approval --logger 'console;verbosity=minimal'
```

Original85857 terminated exit0:194passed/0failed/0skipped, console4m37s. Durable artifacts are
`file-approval-reviewed-full.trx`, `file-approval-reviewed-full.log` and
`file-approval-reviewed-full-exit.txt` in the ignored results directory above. The TRX is Completed
with194 individual Passed results and zero errors/timeouts/notExecuted. It contains173 existing
cases and the21 new cases. The same original operation was retained through its terminal result;
no full replacement or retry was run.

All four source/test hashes and the pre-run component-note hash matched after execution. The
schema remains `E8AF47F9F51C2B3FDC3EC94BA0AFC1083A93DB2926C73DA5155B85C32373A75C`; publisher,
access and lifecycle-core source diffs remain empty against the handoff. Only this evidence note
changes after the tested source freeze. This is local Windows full-component evidence; the
existing five Unix-only test bodies return at their Windows guards. Actual Unix behavior,
coherent Host/App integration, authored replay, changed-source CI and remaining B7/reopen
acceptance remain separate. No actual Root data, SDK/model or native UI was used.
