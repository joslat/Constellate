# Observed sub-agent groups in the ledger

Implements SG2 of `docs/contract-decisions-subagents.md`. The host supplies Runs authority and
the exact trusted root/group/member binding. The Store validates durable workspace, root, owner
and existing member associations before resolving a privileged receipt. Unmarked legacy payloads
and unbound observations retain their raw-only disposition, including on retry.

The fixed graph is `(root:Session)-[:STARTED]->(group:Run)-[:HAS_MEMBER]->(child:Session)`.
STARTED records the beginning of a derived root observation group, not the immediate spawner.
A fresh member and membership commit atomically. A child already belonging to another group or
an unrelated Session cannot be adopted. Membership alone supplies no task, credential, Packet,
approval, Artifact or Check.

A member's first observed start is `HAS_MEMBER.started`; `lastStarted`, `lastStopped`, `state`
and `lastSeq` retain response activity. Repeated starts/stops update that same membership. Latest
means canonical sequence, even when an observation's timestamp is late. A newly supplied role is
the latest reported literal type; an omitted role does not erase an earlier observation. Distinct
members are counted by child identity, never by notifications. No Session.ended is inferred from
sub-agent response stops. Run.ended requires the separate trusted owner observation; no count
heuristic closes a group, and missing member stops remain missing.

The unique Run id constraint is additive within schema2. Existing supported-version/source
validation and v1 migration policy remain unchanged. The ten IMindStore operations are unchanged;
presentation/replay uses ReadEventsAsync and applied metadata at its existing sequence fence.
Authored story data and its story-only node/relationship count remain unchanged.

## Verification, 18 November 2026

On Windows, with the pinned real Relate binary, run from the Store worktree:

```powershell
dotnet build tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-build --no-restore --blame-hang --blame-hang-timeout 5m --blame-hang-dump-type none --logger "trx;LogFileName=observed-runs-full.trx" --logger "console;verbosity=normal" --results-directory <owned-results-directory>
```

Original operation12674 completed with exit0. Build: zero warnings/errors. Full Store suite:
231 passed, zero failed/skipped, 7.7993minutes. This includes all218 existing cases and13 new
ObservedRun cases; the authored story test still verifies exactly23 story nodes/32 relationships.
The existing four-worker runner policy and production process deadlines were unchanged.

The new cases exercise recurring activity and late timestamps, distinct members, missing stops,
foreign owners/roots/workspaces and child adoption, current ownership before receipt resolution,
raw-only compatibility, cancellation/atomic refusal, canonical replay, native process reopen and
the Run uniqueness constraint. Stop observations never fabricate child Session.ended or Mind
delivery. Before/after/current hashes and saved source copies match for all six tested inputs,
including the Root-owned Contracts schema. The final note update follows those unchanged C# inputs.

Private retained evidence is under
`.relate/observed-runs-full-v1-588cbf725507494bbfc156fc73da2a4e/`: source copies/hashes, build/test
logs and exits, TRX and verified-result.json. All231 result/definition/entry identities link;
the TRX SHA256 is `EFDF1BDA510D9D06FB6683224AD4D718E89187B2BEF0E499474C1BC95E7699AB`.
An initial metadata-only verifier wrapped JSON arrays incorrectly; its count rejection and
correction are recorded separately. It changed no product/test source or outcome. Earlier focused
operation41959 passed all12 cases on its source; the additional canonical replay case is covered
by the full231 run. Neither build/test operation failed.

Whole-solution, Host/Recorder/App integration, live native hook attachment, actual sub-agent
model execution, native UI and other-platform checks were not run in this component increment.
No absence of a native availability failure here explains or closes the retained repeatability
incident. Feature acceptance and independent reviews remain the coordinator's responsibility.
