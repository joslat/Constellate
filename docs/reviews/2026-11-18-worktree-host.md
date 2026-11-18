# B11: trusted checkout roots and read-only Stop notifications

Accepted Host increment inside the still-open worktree phase. Requirements:
[WT1](../contract-decisions-worktrees.md), [WT2](../contract-decisions-worktree-stop.md) and
[C11 brief](../tracks/C-worktree-sessions.md). Native adapter/provider qualification remains next.

Candidate `be480c9` plus repair `a39c3b7ea17a3e6633b569b7224509192d961541` changes exactly
nine Host-owned source/test/note paths over `870963a`. Integrated as `657faad` / final product
source `6f255f11bb805a5bef344fbfb3e4549e1cbf6b4f`; Root's Host/test Git comparison is identical.

## Reviews and finding closure

Independent `contract_event_review` and `lifecycle_design_review` completed source and final
evidence audits read-only. Both final results: **closed, no remaining required findings**.
Neither executed, polled, edited or changed permissions. Each independently verified all nine
final hashes, the eight code/test pre/post manifests, final54 unique passing tests and exact scope.

- **Required P2, receipt identity:** canonical content excludes SourceId. The helper checked the
  receipt id but could acknowledge a returned event with another SourceId. Both Observe's return
  and Stop's canonical snapshot confirmation reproduced it (original17459,0P/2F,exit1). The shared
  helper now explicitly checks Event.SourceId as well. Both regressions reject without writes or
  ReadDecision calls; final54 pass and both reviewers close the finding.
- **Low documentation, discovery time:** retained labels/time describe Git discovery and may
  precede Process.Start or association write. Fresh physical validation does not attest the
  model's start-time/current branch, working directory or branch use. WT1/WT2 and component note
  now say this; no API or time resampling was added.
- **Approved-head policy:** provenance is not notification eligibility. An approved observed head
  was initially skipped by an extra user-stated filter. A genuine1P/1F regression preceded the
  minimal State=approved/IsHead filter and its pass. Stop still approves/delivers nothing itself.

Earlier response-body and fixture-only failures remain in the component evidence; none are erased
or relabelled passes. The trusted owner selects the injected workspace store/lease/home. Host
validates physical scope but does not pretend to introspect the store's OS lease/database path.
It opens no second store, imports no linked `.mind` and retargets no publisher.

## Commands and observed results

Exact owner commands, retained failures, callback format and limits are in
[WorktreeObservations.md](../../src/Constellate.Mind.Host/WorktreeObservations.md).
Pre-policy/pre-repair full Host313 and affected53 are historical evidence. Final repaired author
suite is **54/0/0**,54 unique IDs,36.3132s, original83061 terminal0; unchanged real-Relate positive
flow was initially reused. Final author TRX SHA256:
`2FE67E2BA9AB0B34B10CE9A687F546C805BC664BBFC79C88DD271F05BABDF727`.

Root ran the final integrated source, adding the real Git/Relate/MCP flow to that affected scope:

```powershell
dotnet build Constellate.slnx -c Release --no-restore -m:1
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-build --no-restore --filter 'FullyQualifiedName~WorktreeHostTests|FullyQualifiedName~RecordingReplayTests|FullyQualifiedName~TwoPhysicalCheckoutsShareOneStoreAndStopOnlyRequestsARealLatestHeadRead|FullyQualifiedName~PublicRegistrationCannotGrantComposerReplayOrHostPrivileges' --logger 'console;verbosity=minimal' --logger 'trx;LogFileName=host-integrated.trx' --results-directory .relate/worktrees/host-integrated-v1
```

Root original50802 terminal0: solution build **0 warnings/errors**,27.09s; **55/0/0**,55 unique
test IDs,38s. All nine source hashes remain equal. The controlled integration proves two real Git
checkouts/one store, notification without ledger changes, real MCP transport returning exact
approved text and clearing only its recipient, closure/child guards, native store restart and
Applied/Observed replay. This is controlled integration, with no native harness/model claim.
Root TRX SHA256: `9D35547DEA799C8E1D8986BF4A7D73AC2CE8FF54D1C5E15D8B40F9BAD9F3A140`.

```powershell
dotnet src/Constellate.App/bin/Release/net10.0/Constellate.App.dll --verify-replay --events demo/checkpoint-story.events.jsonl --replay-root .relate/worktrees/b11-integrated-replay
```

Exit0: authored21 events,24-row pass,one stale holder/one provenance result,UI not initialized.
No new whole-solution/full Host aggregate, native GUI or macOS/Linux run is claimed.

## Next

C11 may implement the opt-in native Stop adapter and qualify two actual Claude roots. It must
correlate native callbacks and real MCP packet returns, preserve truthful bands/stale state and
prove owned cleanup. The worktree phase and later-harness gate remain open until that passes.
