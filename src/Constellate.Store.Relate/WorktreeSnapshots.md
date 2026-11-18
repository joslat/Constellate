# Immutable root checkout observations

Implements WT1 persistence. This projection does no Git discovery: the Host freshly verifies the
physical checkout/admin/common-home binding and supplies the complete trusted Worktree binding.
Store scope, root provenance, existing checkout repository and association ownership/snapshot
are checked before privileged receipt resolution. A derived HAS_MEMBER child cannot attest an
independent checkout. Public/model fields grant no authority.

Worktree stores immutable id/repository. IN_WORKTREE stores owner, folder, branch and the exact
observation timestamp; missing stored branch represents the protocol's positively observed null
detached HEAD. Each root has one immutable snapshot. Later roots can observe another branch/time
on the same checkout without changing earlier snapshots. New observations require a live root;
the identical original receipt remains accessible after closure with matching current authority.
A fresh event identity cannot install a second snapshot, even with identical content.

The fixed parameterized projection commits with the canonical observation. The unique checkout
constraint is the accepted additive schema2 constraint; existing migration/source validation is
unchanged. Applied replay can restore presentation, with an explicit trusted binding supplied by
its owner; it restores no observer credentials. Raw-only receipts never upgrade. The ten store
operations, Mind deliveries, approvals, provenance and authored story are unchanged.

## Verification, 18 November 2026

Run on Windows from the Store worktree, using the pinned real Relate binary:

```powershell
dotnet build tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-build --no-restore --blame-hang --blame-hang-timeout 5m --blame-hang-dump-type none --logger "trx;LogFileName=worktree-snapshots-full.trx" --logger "console;verbosity=normal" --results-directory <owned-results-directory>
```

Original92262 completed with exit0: build zero warnings/errors; full Store250 passed, zero
failed/skipped, 6.8057minutes. All231 earlier cases and19 new WorktreeSnapshot cases passed,
including the unchanged authored story's exact23-node/32-relationship graph and headline queries.
The four-worker runner policy and production process deadlines were unchanged.

The new cases establish separate immutable branch/time snapshots for one checkout, distinct
linked checkout identities within a repository, observed detached HEAD, conflicting labels/time/
offset, foreign repository/owner, current association checks before duplicate access, live-root
admission, retries after closure, raw/derived-root rejection, raw-only/unbound-All isolation,
cancelled/concurrent writes, exact canonical replay and real process restart/unique identity.
The restart uses a positive +02:00 observation and preserves its exact snapshot on retry/reopen.
They do not attest actual physical Git checkouts; that remains the Host boundary.

Private evidence is retained in
`.relate/worktree-snapshots-full-v1-27976e8610694365bef03660a5165538/`: TRX, build/test logs and
exit files, six before/after hashes and saved source copies, verified-result.json. All250 unique
result/definition/entry identities link; six before/after/current/copied source hashes matched at
terminal. TRX SHA256: `42A8359FDB19DBB805C26E3818AA3422C014B569FC669288E027741657CCD3D3`.
Only this evidence note changes after that frozen source. Earlier focused operation43215 passed
19/19 on its source; the full run adds the non-UTC restart fixture refinement, with no production
or test-count change. Both build/test operations passed on their first attempt.

Independent source correctness/design reviews were reported closed without required findings;
the coordinator owns final evidence acceptance and integration. Whole-solution verification,
Host physical discovery, App bands, Stop notifications, live models, native UI and other-platform
acceptance were not run in this Store increment. This result does not explain or close the
retained native availability/repeatability incident or finish the worktree phase.
