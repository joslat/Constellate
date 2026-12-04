# G3 Host memory indexing review

19November2026. G1/G2 and A7 are accepted/pushed through2b05add. Follow
[the concrete package brief](../tracks/B-memory-indexing.md). This remains within the active
memory phase; G4/D8 and Presence are inactive.

## Ownership and pre-code decisions

The existing clean Host worktree moves to track/interaction-memory-host at2b05add. Old
track/worktree-root-host remainsa39c3b7; all seven stashes and ignored evidence remain. No stash,
reset or cleanup was needed. Owner changes only Host source/tests/component note. Root coordinates
the G pure bridge and shared docs; no App production configuration or protected contract changes yet.

Canonical polling covers Composer and other direct IMindStore writes without model work in the
ledger path. Host creates/owns the index from opt-in borrowed driver/profile/generator settings;
default null makes no memory/provider I/O. Worker cursor advances only on confirmed dispositions,
requires an empty follow-up read for observed catch-up, retains failures and stops automatic model
attempts. Query/retry are trusted in-process APIs, not MCP/model tools or approval/delivery routes.
Hits bind to first canonical source captures, not just self-consistent index metadata. Fixed status
distinguishes unavailable/lag/failed from a completed empty search. All original tasks must join.

Root's only G source change adds two pure MemoryTurn wrappers over the existing parser and exact
source comparator, reused for the authoritative Host map. Baseline MemoryModels SHA256
15D15F5B1C8AE0FB125BE1D3EBA2A916D270B5D49DEE5D1A602487146FF32537 becomes
1D53AD4BFCA6B6CFF0184FDDE68585F9137F96DC57108D97F59E6C6997853887 identically on Main and
the Host worktree. No storage/wire/serialization behavior changes; Host integration tests exercise
the new consumers and G47 must still pass. No mirror-only tests are introduced for the wrappers.

Implementation is now authorized and active. Exact source/tests, required negative cases,
current full Host/G47, both independent audits and Root integration/replay remain pending.
No actual provider/harness/account/GUI or reference-project execution is part of this package.
No G3 or whole memory-phase acceptance is claimed before the gate.

## First compile and early audit

Owner original27370 compiles Release Host0warnings/errors,10.72s. No tests/provider/runtime case
has run at that checkpoint. The default-null option and opt-in Host ownership are implemented;
Root's G bridge remains1D53AD4B. Real-Relate/controlled-provider tests are being authored.

The same two independent audits begin early and remain open through final evidence. Design finds
no required issue in the current worker/gate/retained-close composition. Correctness identifies a
concrete queued-wake race: a query tail notification can remain queued while the worker waits on
the query gate, then be consumed after an indexing failure as an unauthorized automatic retry or
failure clear. Require failure admission latched until explicit retry after original settlement,
with a deterministic held-query/new-turn/worker-waiting/failing-provider case. This is a source-
supported draft finding; no runtime RED or completed repair is claimed yet. No framework/new API.

## Queued-wake regression

The first focused original62799 stops at a test assertion-API compile correction, with no behavior
verdict. Original95759 then genuinely exits1: **0passed/1failed**,3s, observing an unrequested
second provider attempt after the held-query/new-turn/failing-index interleaving. Pre-fix source,
test, log/TRX/exit stay archived under queued-wake-red-v2. This is a demonstrated Host defect,
without an actual provider/model/account request.

The small fix latches failure by epoch: only explicit Retry after settled failure authorizes that
epoch. Queued automatic notifications and permission predating a later query failure cannot repeat
or clear failure. No scheduler/deadline/new API/framework change is introduced. Current original45232
runs ten focused Host memory cases on frozen source with real Relate and controlled embeddings.
Final full Host/G47, source freeze and both same-audit closures remain pending.

## First focused run aborted

Original45232 exits1 under its unchanged five-minute inactivity guard: zero completed cases,
with HeldIndexCannotBlockRealComposerApprovalAndRawRememberIsNotAnInteraction active. Retain its
TRX, sequence, dump and log. This is an aborted run, not a ten-case verdict. Exact-prefix inventory
reports no surviving Relate child under this owner's G3 test directory. The underlying cause is
unproved: held-provider fixture teardown can hide an earlier assertion while awaiting an unreleased
signal. The next change is test-only unconditional owned release and fixed stage/exception-type
diagnostics, plus receipt-fence catch-up where Retry joins an already active older cycle. Run the
changed active case first. No production retry, scheduler or deadline workaround is authorized by
this observation. G3 and dependent UI work remain gated.

Changed diagnostic43193 then terminates normally:0passed/1failed,2s, with owned cleanup. It reports
the fixed raw-helper stage and HTTP404 versus expected202 after approval already completed while
embeddings were held. The fixture appended a slash to an already normalized root Uri, forming a
double slash. Correct only that test Uri and retain both outcomes. This explains the new diagnostic
failure; it does not prove the exact original aborted assertion. Run the focused ten-case pool next.

Original6320 is green:10passed/0failed/0skipped,17s, normal cleanup and unchanged pins. The test-only
Uri, unconditional owned-release cleanup and receipt-fence waits expose failures reliably while
preserving the original production failure-epoch fix. Original32791 now owns the sequential final
component gate: Release Host build, full354 expanded Host cases, then G47 only if Host passes.
Seven pre-run pins include the separately owned G bridge1D53AD4B. No full-suite result or G3
acceptance is inferred yet; final audits and Root integration/replay remain required.

The same design auditor verifies all seven pre-run hashes at manifest9B75A9C2…E548B4 and finds no
additional required design/lifetime issue. The failure-epoch latch, original-task joins, borrowed
ownership, exact first-capture binding and null-versus-empty results remain proportionate. This is
source closure only; final evidence disposition still awaits the full component and Root gates.

## Required integrity-status finding

The correctness auditor finds one further required P2 in the frozen source. After canonical-map
corruption marks Failed/RebuildRequired with no pending record, Retry can clear that failure and
report CaughtUp after an empty scan without validating or repairing the unchanged corrupt Message.
Also, G-classified RebuildRequired from Search's catch can leave Snapshot at CaughtUp. Known index
integrity failure must remain unavailable until genuine validation/repair establishes recovery.
Ordinary query-provider/input failures may remain query-local. Extend the real-store tamper case
with Retry before any repair and cover a G-classified integrity error; reproduce before fixing.
Do not edit while original32791 runs. Its full Host354 has passed0failures/0skips in2m12s; G47 is
still active at this checkpoint. Those pre-fix results do not close the finding or accept G3.
After settlement, use the smallest integrity latch and focused repair checks; Root's integrated
full Host/G gate will verify current repaired source without a duplicate owner full-suite run.

The same audit also requires a coherent observed sequence/time pair. Drain and nonempty query-tail
reads currently advance ObservedThrough while retaining an earlier caught-up ObservedAt. A later
commit could therefore appear observed before it existed. Timestamp the new observation or clear
the old time until a valid fence; retain the original pending observation honestly. An existing
held/failing next-record test can cover this narrowly. The auditor completes the source pass with
these two bounded required dispositions and no further concrete source finding. Final closure
will inspect the corrective delta and current integrated evidence in the same audit.

Original32791 is now terminal0 on the pre-integrity-repair freeze: Host build0warnings/errors,
3.60s; full Host354/0/0,2m12s; G47/0/0,40s. All seven pre/post pins match. Preserved parent freeze
.worktrees/mind-host/.relate/g3/g3-review-freeze-v1-pre-integrity.json has SHA256
23584A6CC1EE02979497C6F6CDF473BF1C3AF1289FC1AD7E5E4E15C2CDFAFCCF.
Subsequent unchanged-production integrity original12622 genuinely fails both rows:0passed/2failed,
2s. Self-consistent tamper falsely recovers on Retry; G-invalid provenance leaves CaughtUp.
The expanded tamper theory makes the final focused count11 and full Host count355. Add the narrow
observed-time assertion, then batch the small fixes. Current repaired integration remains pending.

Observation-red-v1 genuinely fails0/1,2s: the held second record's sequence advances while its
reported observation time predates that event. The bounded correction latches InvalidSource,
Conflict and RebuildRequired (including G-classified query errors), and updates sequence/time at
actual page-read observation. Retained pending retry preserves its prior observation pair.
Original48605 is terminal0: Host build0warnings/errors,44.14s; focused11/0/0,19s; all seven pre/post
pins stable. The owner releases the runtime lease and reports no owned operation/child remains.
Only the component note receives terminal-text substitution before the final Scope[6]+RootBridge
freeze. Both same independent auditors close the corrective source findings with no remaining
required issue. Final evidence disposition still awaits Root's current fullHost355/G47/build/replay.

Final corrected owner freeze g3-review-freeze-v2-integrity.json has SHA256
5F7AE4F38B34C7D6A9D17EB1F2F6A88FBEA5AC0B94B562198681D2055AA383CA, with Scope[6] and separately
pinned RootBridge[1]. Owner aggregate82061A2FAF718E99E65651D494AE258909C265A27837A00BE9E2FB63CD50BCF5.
Focused11 TRX9DC0075AE3D9629142BB2FEAA44A1B6F5A2D1ADCB1D9EC17386501BC0BD3946F;
integrity RED TRX7FC3874B08A25DDF9957261EC9DCCCBE36555BBC36D967427F46D9B0074E2EF5;
observation RED TRX482B2EF42CCD9D3605A9D36CAACFB67F5B2A4C4BF0B4F817BDEA17BD50A1AF1D.
Root verifies every frozen source byte before/after adoption of six Host paths and the unchanged
Root bridge. Original45736 now owns the integrated cached restore, solution build, fullHost355,
G47 and authored21-event/no-UI replay at .relate/memory/g3-integrated-v1. No verdict is inferred yet.

## Current integrated result

Root original45736 terminates0. Cached restore0; solution build0warnings/errors,23.58s;
**full Host355passed/0failed/0skipped**,1m32s; **G47passed/0failed/0skipped**,37s. The authored
21-event replay exits0 with UiInitialized=false, exact approved checkpoint/summary heads, chat1's
stale R1 and failed artifact, and the passing check's chat4/ctx-import-02/R2/user-words/proposer/
failed-evidence path. The original replay Relate PID68136 is absent. All436 source pins match
before/after. Both final auditors now assess this evidence in their same audits; G3 acceptance
remains pending their dispositions.

Evidence under .relate/memory/g3-integrated-v1:

| File | SHA256 |
|---|---|
| result.json | 80F16CB95D51D43C32F9261A2FE93E450881A69AC648AAE72A7F26BDCA7D3294 |
| host.trx | 8EF37249A9176CFA12722AE02FCE29FBCD33F05518798AAFF6ABBBD0CF2C5343 |
| memory.trx | 9015C11A216902E89B67B61FB9D856C114A6B3CB239E0A6D9A9A117F70A2BEED |
| sources-before.json / sources-after.json | CE18937AA14F738B051F85AB2A6FA20A6308FB4000B62AFB5A82AAA2008DA46F |

The original coordinator command was:

```powershell
pwsh -NoProfile -ExecutionPolicy Bypass -File .relate/memory/g3-integrated-v1/run.ps1 -ExpectedHostTests 355
```

Its build/test/replay commands (each terminal0) were:

```powershell
dotnet restore tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj --source (Join-Path $env:USERPROFILE '.nuget/packages') --ignore-failed-sources --nologo
dotnet build Constellate.slnx -c Release --no-restore -m:1 --nologo
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-build --no-restore -m:1 --logger 'trx;LogFileName=host.trx' --results-directory .relate/memory/g3-integrated-v1 --logger 'console;verbosity=minimal' --blame-hang-timeout 5m --blame-hang-dump-type none
dotnet test tests/Constellate.Memory.Tests/Constellate.Memory.Tests.csproj -c Release --no-build --no-restore -m:1 --logger 'trx;LogFileName=memory.trx' --results-directory .relate/memory/g3-integrated-v1 --logger 'console;verbosity=minimal' --blame-hang-timeout 5m --blame-hang-dump-type none
dotnet src/Constellate.App/bin/Release/net10.0/Constellate.App.dll --events demo/checkpoint-story.events.jsonl --relate-binary lab/09-agentmemory-on-relate/relate.exe --replay-root .relate/memory/g3-integrated-v1/replay --moment Passing --verify-replay
```

Not rerun: unchanged full App445, actual bge qualification, account readers or native harness
generation. Their accepted source-bound evidence is reused. No native/manual UI, macOS/Linux,
current whole-solution-suite total, production App memory setup/search, whole memory-phase or
release acceptance is claimed. No protected contract, store operation or model catalogue changes.

## Final disposition

Both independent correctness and design auditors accept the bounded G3 backend. They independently
verify the final owner/adopted freeze, current source pins, unique linked Host355/G47 results,
clean counters/exits and authored replay witnesses. All required source findings have demonstrated
regressions and verified corrections; no required finding remains. Root accepts G3 and proceeds
to G4/D8 source-backed App setup/search as the next sole package. The whole memory phase, manual
UI, portable platforms and release remain open. Preserved earlier failures are not retrospectively
explained by the current passing run.
