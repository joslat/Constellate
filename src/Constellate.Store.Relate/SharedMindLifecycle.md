# Shared-mind transaction core: first cohort

This Store-owned cohort implements schema/source ordering, historical materialization,
transactional reconciliation and the consistent live read fence. It builds on the separately
reviewed source seam (`b23e924` plus `91e51dd`). It is not full B7 or R1–R8 acceptance.
The protected schema2 dependency is Root-owned commit `07dc0df`; this cohort changes no
Contracts, Host, App or Root configuration.

## Startup and authority

`RelateStoreOptions.SharedMind` defaults to null. A fresh store without Markdown export remains
supported. A configured `MindDirectory` requires the positively discovered matching source;
neither a path nor snapshot fields grant recovery authority. Unknown schema versions and
workspace/source conflicts reject before schema writes or export recovery. A supported1-to2
migration requires a verified source and preserves existing graph facts, canonical Seq and
immutable receipts. The legacy writer's exact-version1 condition would refuse version2;
an older executable is not run by these tests.

A new source must select the opened checkout's actual HEAD. An existing source reopens with
its durable pinned identity, including verified unborn/no-subtree absence. A later commit
does not promote working content into historical approval claims. Missing pinned Git objects
or changed repository/worktree binding remain conflicts. Source validation also precedes the
public recovery entry point. Pending intents for an unknown or different source reject; they
cannot be redirected by selecting another checkout. New pending events retain the selected
source ID privately in the ledger metadata.

New reconciliation requests require the genuine bound Workspace node to exist inside the same
transaction before any import/observation additions. Omitting trusted bootstrap cannot produce
an apparently successful import whose Decision ownership edges silently matched no Workspace.
The lifecycle never invents a workspace name, task or harness to repair missing configuration.

The trusted application invokes `ISharedMindLifecycle`; models, recorder ingress and MCP have
no reconciliation port. Import creates reported historical facts and `SharedMindOrigin`, not
sessions, packets, checks, composer authority or synthetic historical SceneEvents. Original
imported state remains a source claim even when a real later approval supersedes its live head.

## Transaction and read semantics

One existing serialized writer transaction commits the complete validated import/observation,
source checkpoint, per-note episode, candidate and immutable operational receipt. A structural
working change fails after any tentative baseline work with a rollback, leaving no fragments.
Only current-head text changes become file-origin candidates; they never mutate original words.

The expected source version and observed digest identify an immutable request. An exact retry
returns its original receipt before considering current state; changed content under the same
identity conflicts. New stale observations conflict. Unchanged observations do not advance the
source/lifecycle version. A changed note advances only its own generation. Reverts retire a
candidate, and a later repeat creates a new episode; old retries cannot reactivate it. Unrelated
note edits retain an unchanged candidate's generation and ID.

After the exact immutable-request lookup, every new request checks all pending candidates'
expected heads against the current working heads, even when the file digest is unchanged.
A normal authorized session approval can supersede the old head; unchanged disk bytes cannot
then mint a fresh stale PendingReview receipt. The exact earlier request remains an immutable
read-only retry and neither reactivates a candidate nor changes the current head.

`ReadSharedMindStateAsync` reads lifecycle version, canonical Seq, source claims, checkpoints and
current candidates under that same writer. Its Seq is a fence for joining the canonical prefix,
not a fabricated import event. Existing real approval and its original receipts remain intact.
Replay cannot reconcile live sources or acquire their current overlay.

## Export boundary and unfinished policy

Store-only export fixtures now own real synthetic Git repositories and source bindings. Their
existing stage-failure, conflict and lost-ack recovery assertions remain. Vault hashes reuse the
source seam's framed file-set digest: deleting notes and embedding their bytes in `.gitignore`
cannot make a structural edit appear unchanged.

This is not the complete R7 publisher. The existing exporter still has its earlier global
hash/intent mechanics. Per-source publication/checkpoint acknowledgement, retained blocked
intents for unresolved/resolved-but-unpublished edits, and full source-bound recovery remain
a later required cohort. Sessionless file-candidate approval and the guarded None/composer
contract are not adopted here. App stable-home reopen, clean-clone-to-MCP, platform/runtime
integration and complete R1–R8 evidence remain open. Passing this cohort must not mark them done.

## Verification record

All inputs are owned synthetic repositories/stores; the only native child used is the pinned
Relate1.0.1 test binary. Original process owners are retained/joined. No Root `.mind`, reference
project, SDK/session/model/auth, generated-source execution or UI action is performed.

Initial ordering check:

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~PendingExportSourceMustBeVerified|FullyQualifiedName~ANewSourceCannotChoose|FullyQualifiedName~SupportedMigrationPreserves" --logger "console;verbosity=normal" --logger "trx;LogFileName=core-ordering-red.trx" --results-directory .relate/core-review-results
```

Original `34951` exited1:1passed/3failed,8.7147s. Two failures demonstrated actual policy gaps
(different-source pending recovery and an older initial baseline). The third was a test-only
`JsonElement` record-equality assertion, corrected to compare serialized immutable facts; it is
not counted as a product RED. A later test-analyzer compilation failure ran no tests.

The first focused command below (`44999`, `core-focused.trx`) exited1:16passed/1failed of17,
1.3053 minutes. Its only failure was the new approval fixture omitting required Check evidence.
The fixture now records its synthetic Artifact and failed Check through existing authorized
ports; no production evidence or approval policy was weakened.

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~VaultRecoveryCannotConfuse|FullyQualifiedName~ImportedStateClaimSurvives" --logger "console;verbosity=normal" --logger "trx;LogFileName=vault-frame-red.trx" --results-directory .relate/core-review-results
```

Original `31908` exited1:1passed/1failed,10.5655s. The real owned-vault collision incorrectly
reported `Succeeded` after notes were collapsed into configuration bytes. The actual approval/
imported-claim/read-fence case passed after its evidence setup was corrected.

Final focused command:

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~SharedMindLifecycleTests|FullyQualifiedName~RestartRecoversPendingExport|FullyQualifiedName~FailedMarkdownStage|FullyQualifiedName~GitIgnoreEditsParticipate" --logger "console;verbosity=normal" --logger "trx;LogFileName=core-focused-final.trx" --results-directory .relate/core-review-results
```

Original `16965` exited0:19passed/0failed/0skipped,1.5302 minutes. These include an owned
Relate stop/start retaining source/candidate state, canonical receipts and the immutable retry.

Full Store command against that same build:

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-build --no-restore --logger "console;verbosity=normal" --logger "trx;LogFileName=core-store-full.trx" --results-directory .relate/core-review-results
```

Original `48328` exited0:90passed/0failed/0skipped,1.5089 minutes. The vault collision test
was subsequently moved, without a production change, into `ReviewRegressionTests` for the
independent integrity repair; its new location passed1/0/0 (direct `01be0f`,5.3475s). The focused
19-case command above describes the earlier location. Durable TRX files are private
under this worktree's ignored `.relate/core-review-results`; no unchanged run is restarted to
replace missing observation output. No full solution or platform CI is run for this cohort.

## Required review corrections

Review of `805a38e` identified missing in-transaction Workspace validation and the unchanged-
digest pending-head bypass. Both were reproduced through actual owned Relate and existing live
proposal/Check/composer APIs; no file-candidate approval or None contract was used.

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~ReconciliationWithoutBoundWorkspace|FullyQualifiedName~NewUnchangedObservationCannotRefresh" --logger "console;verbosity=normal" --logger "trx;LogFileName=core-review-findings-red.trx" --results-directory .relate/core-review-results
```

Original `83217` exited1:0passed/2failed,14.5254s, with both expected rejections absent.
The identical filter after the correction, changing only the TRX filename to
`core-review-findings-green.trx`, passed2/0/0,exit0,18.5412s (original `58359`). The first
regression proves no domain/lifecycle fragments or version/Seq mutation without bootstrap.
The second proves old retry immutability, new-current-version conflict and preservation of the
real approved head, source bytes and original source/receipt state.

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-build --no-restore --logger "console;verbosity=normal" --logger "trx;LogFileName=core-review-corrected-full.trx" --results-directory .relate/core-review-results
```

Corrected full original `69426` exited0:92passed/0failed/0skipped,1.7525 minutes, with its
durable TRX retained. All earlier commands and evidence remain distinct; these corrections make
no broader runtime/B7 acceptance claim. No tests were repeated for this final documentation edit.
