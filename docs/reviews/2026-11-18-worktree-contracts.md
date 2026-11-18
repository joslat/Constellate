# WT1 worktree contract review

18 November 2026; base `e27271a`, accepted working-tree contract increment.
Scope: [WT1](../contract-decisions-worktrees.md) and [C11's bounded brief](../tracks/C-worktree-sessions.md).
This accepts C17, not the worktree phase or downstream implementations.

## Independent reviews

`contract_event_review` performed read-only correctness review of the contract source, tests,
schema, policy and relevant existing Session creators/replay boundaries. Final result: **closed,
no required blockers**. The reviewer independently read315 unique passing test IDs, no failures,
skips or errors in the final TRX. No reviewer execution or edits.

`lifecycle_design_review` separately reviewed responsibility, scope, identity, snapshots and
delivery direction. Final result: **closed, no required findings**. The reviewer independently
read the final315-pass TRX. No reviewer execution or edits.

## Findings and dispositions

- **Complete trusted snapshot / authorization boundary:** bind all fields and exact observation
  timestamp; enclosing context binds workspace/root/harness/owner. Host freshly validates the
  selected physical common-home/admin binding before privileged calls; Store checks the trusted
  binding and durable owner/repository/association transactionally, before duplicate receipts.
  RequireSession plus rejection of HAS_MEMBER children proves root provenance under the two
  current supported Session creators; no additional historical scan/index was introduced.
- **Detached HEAD and observation time:** required `branch: null` means positively detached.
  Missing is invalid, unknown state creates no observation. Labels are captured at WorktreeObserved
  time, never backdated to SessionStarted. Regression tests cover detached and exact time/offset.
- **Historical retry after branch change:** freshly validate physical scope, retain original
  trusted labels/time. A branch change alone does not revoke the original receipt or rewrite it.
  The policy now makes this distinction explicit.
- **W2 route semantics:** replace the draft's direct-hook-text promise with Stop notification
  followed by actual `read_decision`. The notification creates no Packet/Delivery and cannot
  clear stale state. No extra queue, approval or hook-delivery grammar is needed.

Both reviewers closed these dispositions. Downstream owners must implement the specified
transactional/physical/replay checks; accepting executable grammar does not establish those checks.

## Commands and observed output

```powershell
dotnet test tests/Constellate.Contracts.Tests/Constellate.Contracts.Tests.csproj -c Release --no-restore --logger "trx;LogFileName=worktree-contracts-v2.trx" --results-directory .relate/worktrees/contracts-v2
```

Exit0: **315 passed,0 failed,0 skipped**,88ms. Baseline288;27 additional total, including26
new WorktreeObservation cases and the existing enum-parameterized suite's new kind. Earlier
v1 passed313 before the two review-refinement tests. Final TRX SHA256:
`26FAD6347F20C7CFF894729433B7D1A84F8407619113489497B6534B58F054B8`.

```powershell
dotnet build Constellate.slnx -c Release --no-restore -m:1
```

Root original3794 terminal0: build succeeded, **0 warnings,0 errors**,24.02s. No polling after terminal.

```powershell
dotnet src/Constellate.App/bin/Release/net10.0/Constellate.App.dll --verify-replay --events demo/checkpoint-story.events.jsonl --replay-root .relate/worktrees/contracts-replay-v1
```

Exit0: authored design preview,21 events,24-row passing check,one stale holder/one provenance
result,`UiInitialized:false`. Saved output stays private under `.relate/worktrees/`.
`git diff --check` also exited0.

## Not run / remaining

No downstream worktree implementation, real Git/Relate worktree acceptance, bands/render tests,
native Stop/model qualification, native GUI, current whole-solution tests or macOS/Linux runs.
The historical whole-solution count1984 remains separate. A10/D13 may now implement in parallel;
B11 follows A10, and C11 actual integration follows B11/D13. Later additions stay gated.
