# Worktree observation decision WT1

18 November 2026. Adopted under [delegated build authority](build-authority.md); both independent
contract audits [closed](reviews/2026-11-18-worktree-contracts.md) before downstream implementation. Scope: the first increment
of [C11](tracks/C-worktree-sessions.md); the entire worktree phase remains open.

## Recorded shape and authority

`SceneKind.WorktreeObserved` selects this closed payload:

```json
{"worktreeProtocol":"worktree-v1","Worktree":{"id":"worktree:opaque","repository":"repo:opaque","folder":"feature-a","branch":"feature/a"}}
```

The envelope has the registered root Session, actual observation time, workspace and harness.
The physical checkout is positively discovered through Git's validated common/admin directory
binding, not a body `cwd` assertion. Identifiers are opaque machine-local hashes; display labels
contain no absolute paths or control characters. `branch: null` reports a positively observed
detached HEAD; a missing branch field is invalid. Unknown checkout state creates no observation.
Unsafe/overlong labels are refused rather than truncated into another label.

A dedicated event permits attachment after immutable `SessionStarted`. Observation time is not
backdated to session start. There is one immutable observation per root session; changing a
branch later does not rewrite that session's recorded snapshot. Refresh/movement is later scope.

Projection requires `Observed.Observed`, the new internal `EventCapabilities.Worktrees` and a
matching in-process `EventContext.Worktree` binding for all four fields and the exact observation
timestamp. Workspace/root/harness/owner remain the enclosing trusted context. Unbound `All` grants
no worktree projection. Public registration capability masks remain unchanged. Missing protocol
stays raw-only; an explicitly selected incomplete/unknown protocol is invalid. Known grammar
does not create bootstrap, delivery, approval, child-lifecycle or `.mind` import authority.

## Persistence and current authorization

Track A uses fixed parameterized Cypher through the unchanged ten-operation `IMindStore`.
Add a unique `Worktree.id` constraint. `Worktree` stores `id` and immutable `repository`.
`(Session)-[:IN_WORKTREE]->(Worktree)` stores `folder`, `branch`, `at` and observer owner.
An existing association must match its complete immutable snapshot; conflicting reattachment,
another repository for the same identity, a derived child or a foreign owner is refused.
The root must exist in the authorized workspace/harness from Applied `SessionStarted`, not raw
input or a derived child. New observations require a live root;
the same immutable receipt can be retried after root closure with matching current authority.
Check binding/owner/repository access before returning a privileged duplicate receipt.

Before every observation/privileged retry the host freshly validates the physical checkout/admin
and expected home/common-directory binding. Fresh Git discovery captures the labels and its
trusted observation instant; this may precede process start or the later association write.
It does not attest the model's start-time/current branch or prove branch use. Observation and
immutable retry retain that original trusted folder/branch/time even if the branch has since
changed. It never substitutes current labels into old event content. Missing/repointed physical
bindings are refused; a branch change alone does not revoke access to that original receipt.
One owner,
Host, Relate store and writer lease serve both sessions. This operation neither opens another
store nor reconciles/edits the linked `.mind` files or retargets the existing publisher.

## Replay and presentation

Applied recorded replay may reconstruct the worktree presentation binding. Raw-only records
never upgrade to applied; replay does not restore operational observer credentials. Authoring a
payload is insufficient to attest a checkout. Only explicitly applied recorded observations are
used by the new App projection, with the existing canonical sequence fence.

Group roots into folder/branch bands by physical identity. Different snapshots of one checkout
must retain their observed labels; do not silently relabel older sessions from current Git state.
Unobserved sessions stay in an explicitly unreported group when mixed with observed roots.
With no applied worktree observations, retain the existing single trail. Child trays are placed
with their root's band; no independent child working-directory observation is implied.

Existing stale-delivery semantics and file/check provenance are unchanged. W2 will notify a
stale live root at Stop to call `read_decision`; only that actual tool read issues its Packet.
Notification alone creates no Delivery and does not clear staleness. No new approval/queue or
generic hook-delivery protocol is part of WT1.

## Verification status

First contract run: `dotnet test tests/Constellate.Contracts.Tests/Constellate.Contracts.Tests.csproj -c Release --no-restore --logger "trx;LogFileName=worktree-contracts-v1.trx" --results-directory .relate/worktrees/contracts-v1`
exited 0: **313 passed, 0 failed, 0 skipped** (25 new), 86 ms. After exact-time and detached-HEAD
review refinements, the same command with results directory `contracts-v2` and filename
`worktree-contracts-v2.trx` exited 0: **315 passed, 0 failed, 0 skipped** (27 new), 88 ms.
Downstream implementation, real Relate worktree tests, native Stop qualification and current
App bands have not run. Both independent contract source reviews are closed without required findings.
