# C9 prospective CLI outbox recovery: implementation record

25 November 2026. Bounded Hooks increment under the accepted
[scope and findings](2026-11-25-c9-maturity.md) and
[acceptance brief](../tracks/C-cli-outbox-recovery.md). Both independent final source/component
reviews accept the frozen-v3 increment. Clean integrated source `33915cd` subsequently passed
3,029 tests and all 12 qualification stages; both final artifact/archive reviews accept it.
Whole C9, native and release acceptance are not inferred.
Qualified2159c2b remains unchanged as the prior completed full Windows baseline.

## Engineering history: reproduced baseline

Author worktree D:/cq/c13/c9, branch codex/c9-cli-outbox-recovery, base
caf3ac8f93ded8e7dddb5bc35b1fd83d8b86b6a5. Source/tests are confined to Hooks and its tests.
The scope documents are published on main; original C was cleanly fast-forwarded with ignored
local evidence retained. No reset/stash/clean or UI input.

Native Windows command, normal shell, short TEMP/TMP D:/cq/c13/u and existing SDK/NuGet cache:

```powershell
dotnet test tests/Constellate.Recorder.Hooks.Tests/Constellate.Recorder.Hooks.Tests.csproj -c Release -m:1 --filter FullyQualifiedName~CliOutboxRecoveryTests --logger 'trx;LogFileName=red.trx' --logger 'console;verbosity=normal' --results-directory D:/cq/c13/evidence/c9-cli-outbox-recovery/author-red-v1
```

Original execution82157 terminated exit1:4executed,0passed,4failed,0unexecuted.
Root independently reconciled all four unique results/identities and equal before/after pins.
CliEventRecorder.cs SHA2566AB09C7DCE1664787511B2E145E5DD7A60CE486C9B828F228D957493C6C1AB7E
matches the clean base's exact producer bytes.

- Two existing-behavior RED cases, pending true/false: after an earlier unresolved or failed
  send, RecordAsync sent the later literal SessionEnded instead of refusing it. Expected
  InvalidDataException was absent. These genuinely reproduce the producer ordering defect.
- Two prospective restart cases, committed true/false: an explicitly labelled API-only new
  recovery scaffold returns claude_recording_unconfirmed. These are missing-feature RED,
  not failures of a preexisting recovery API. The original recorder has no restart loader.

All original argv/stdout/stderr/TRX/exit and before/after snapshots of three source files remain under private
D:/cq/c13/evidence/c9-cli-outbox-recovery/author-red-v1. Root's separate
root-red-reconciliation.json hashes all seven primary records and binds original exit1.
No failed qualification run is replaced or reclassified by this regression evidence.

## Intermediate verification and preservation counterexample

These are distinct candidate/test-fixture stages; their counts are not added to the accepted
2,980-test Windows qualification or presented as final current-source acceptance.

| Retained run | Actual outcome | Interpretation |
|---|---|---|
| author-focused-v3, original91309 | 59 executed,52 passed,7 failed, exit1 | Actual non-model child exit, externally retained same-authority Host/Relate reopen and all three legacy Host cases pass. Six negative fixtures read the still-exclusively-owned lock before disposal; one fixture used the wrong wire-case when removing Projection. Those fixture issues are corrected without loosening production validation. |
| author-focused-v4, original37723 | 65 executed,65 passed,0 failed/unexecuted, exit0 | Root reconciled65unique IDs/executions, empty stderr and55 before/after source rows. Includes negative, order, forged receipt, concurrency/disposal, private/reparse, process/reopen coverage. This is an intermediate candidate; it is not frozen. |
| author-newer-edit-red-v1 | 1 failed, exit1 | Setup hit a30ms publication timeout before the intended preservation check. Separately retained; not claimed as the semantic RED. |
| author-newer-edit-red-v2 | 1 failed, exit1 | Genuine candidate defect: ANewerIntentEditWhileCanonicalReadIsPendingCannotBeSentOrOverwritten expected refusal after the pending file changed during the canonical-reader wait, but no exception occurred. Both source snapshots and raw evidence remain. |

The initial recovery validated intent content before awaiting the canonical reader, then used
that earlier in-memory intent without validating the newer file again before sending. Final
local review found this requirement gap. Source changes to revalidate published records at the
send boundary and retain/sanitize original publication-timeout handling are still in progress.
A new affected run is justified by those meaningful source changes. Full Hooks, final independent
source/evidence reviews and integration have not run. Expected component count is375 if the
current one additional case is the only census change; the actual run must reconcile it.

## Historical initial state and pending acceptance

The author has implemented the initial prospective journal, owner lock, explicit recovery
facade and producer barrier within Hooks. First affected run author-green-v1 reports32executed,
29passed,3failed,0unexecuted. Root inspected the raw TRX: all four new regressions pass; the
only failures are three existing ClaudeCapture real-Host cases reporting
synthetic-relate-unavailable before startup. The new worktree lacks ignored Relate assets.
This failed attempt remains preserved; the fix is per-shell pinned binary configuration,
not a production source change to make the fixture pass.

The65-case intermediate candidate passed the expanded negative/process/reopen checks, but
the newer-edit counterexample above prevents freeze or acceptance. Its fix requires fresh
affected verification. Original authority, immutable intent order/task lifetime, private
permissions and newer-file protections remain mandatory; no pending run counts as passed.

Required next: focused GREEN and actual non-model helper-process restart/controlled Host/Relate
reopen; full Hooks component checks; independent final correctness/design source and evidence
reviews; appropriate coordinator integration/build/replay verification. No new full clean
qualification, model/provider request, general hook installation, UI automation or whole-C9
completion occurred. General lifecycle/file/latency support, C12, H15/D9 and release gates remain.

## First full component and independent source findings

Root's one frozen full Hooks component, original89595, observed terminal exit1 with the
original dotnet child34480 closed and both streams drained. Command uses Release, no-build,
no-restore, one MSBuild node, the accepted five-minute per-test hang guard and normal
non-elevated Windows with short TEMP/TMP and the verified pinned Relate binary.
Raw argv/streams/TRX/completion remain under private root-hooks-component-v1.

Actual result: **377 executed,376 passed,1 failed,0unexecuted**. Root reconciled all377unique
results/executions/definitions/entries. All55source and47binary pins and the Relate binary
remain unchanged. All47actual executed binaries (13,067,237bytes) were copied and rehashed
before author rebuilding; the frozen eight-path source handoff remains available.
The failure is the existing Proposer case in
ClaudeRoleTests.FixedRolesCompleteOnlyTheirReadWriteOrEvidenceBackedProposal, at its first
FixtureApi Read pair (test173, protocol103). The sanitized protocol error does not establish
the underlying cause. Focused reproduction/retained fixture inspection is required; do not
assume a timing cause or weaken the behavior to make it pass.

Final source reviewers found two required issues independently of that component failure:

| Finding | Severity | Required repair |
|---|---|---|
| Source-C1: whole journal can change during a sink wait, in recovery and original producer | High | Revalidate the complete frozen published file set and bytes across each original sink await, including manifest/current intent/earlier receipts/new foreign files. Explicitly account for self-published receipts. Preserve edits and join the admitted original; refuse confirmation, success, further sends and receipt publication after a mismatch. CliEventRecorder also checked bytes only before awaiting its response. Add held-send coverage for both paths; the first three newer-edit tests covered the earlier reader wait only. |
| Source-D1: foreign canonical-reader workspace | Medium/P2 | Reject a snapshot whose workspace differs from the trusted binding before any send. Otherwise a foreign high sequence can allow a correct local append before the later sequence check fails. Add zero-send, unchanged-journal coverage. |

Author is unfrozen only for this required regression/fix batch and investigation of the
existing Proposer failure. Both independent source audits continue against frozen-v1;
new final source/evidence pins and reviewer closure are still required. A green old test
cannot dismiss either uncovered counterexample. No full solution/qualification or UI/model run.

Both frozen-v1 audits finished with no additional required findings beyond Source-C1 (including
its original-producer extension), Source-D1 and the component's existing Proposer failure.
Both dispositions explicitly withhold acceptance. Design accepts the bounded facade/journal
structure and task/lock responsibility, not its unfinished behavior.

Root's read-only retained-fixture inspection narrows the failed Proposer case to three raw
frames and four confirmed intents: init, API Read, API result. The fourth intent is raw
HarnessObserved for the result; no fifth ToolReturned intent is present. All four receipts
exist and no temporary remainder was observed. Event times span21:36:43.003 to43.124UTC;
this does not establish a timeout cause. root-role-fixtures.json preserves the inspection.
The source error remains sanitized and the underlying exception/cause is still unconfirmed.

## Required review repair: genuine failing regressions

The repair worker was explicitly resumed after its frozen handoff; queued messages alone did
not start a new worker turn. Root verified the job running before further repair work.

Direct original execution chunkbd5f54, author-review-repair-red-v1, exited1 with9executed,
1passed,8failed,0unexecuted. Root independently reconciled all nine unique identities and
55 unchanged before/after source pins. All four production source files match the exact
frozen-v1 copies, so these failures demonstrate the reviewed implementation gaps.

- Four producer held-send cases (current intent, manifest, earlier receipt, unexpected file)
  incorrectly confirm after the edit instead of refusing it.
- Recovery's manifest/earlier-receipt/unexpected-file cases invoke a second sink call after
  the change; expected only the already admitted original call. Its existing current-intent
  check passes as a positive control.
- The foreign-workspace snapshot case calls the sink once before refusing; expected zero
  sends and an unchanged journal.

The tests preserve any already admitted commit and require no subsequent send or receipt
publication. Source fixes now address both producer and recovery publication accounting,
whole-state pre/post-await validation and the workspace preflight. No new GREEN, component
rerun, final source acceptance or confirmed Proposer cause is claimed yet. Root's independent
root-review-repair-red.json hashes all primary evidence. Original component89595 remains
terminal1 and preserved; it is not restarted.

## Repaired source v2: production findings closed, diagnostic fixture correction

The initial repaired affected run, original45761, terminated1 with108executed/87passed/
21failed/0unexecuted. Root inspected every failure: each expected InvalidDataException but
received Xunit.FailException because a test diagnostic wrapper intercepted intentional
rejections. All nine required review regressions passed. This is a retained test-instrumentation
failure, not evidence for relaxing the production protocol or timeout budgets.

The wrapper was narrowed to the single positive FixedRoles helper and intentional-negative
helpers restored. Original9939 then terminated0:41executed/41passed/0failed/unexecuted.
Root reconciled all identities and unchanged55source/47binary pins. This includes31Role,
9review regressions and1existing Capture diagnostic case. No new diagnostic test increases
the census: expected full count is377original cases plus9new review cases =386.

Both independent re-reviews close production Source-C1 and Source-D1 in frozen-v2:
whole published-state checks span producer/recovery sends, receipt publication and final
success; one journal publication semaphore accounts for exact self-authored bytes without
rebaselining an edited file. Integrity failure blocks subsequent producer confirmation/sends.
The canonical reader must match the trusted workspace before sending. Safe diagnostics expose
only a constant phase and coarse cause; no private exception message or protocol/budget change.

Root full component v2, original9085, observed terminal1 with child35148 closed/pipes drained:
**386 executed,383 passed,3 failed,0unexecuted**. Both reviewers independently reconcile all
386results/IDs/executions/definitions/entries and unchanged55source/47binary/Relate pins.
TRX SHA256:B1AD5A15785683D970C020FF3CB88677FFC9AE1CAEF49B6EAD6F5A79DCB03623.
All47actual executed binaries (13,087,357bytes) are preserved/rehashed before another build.
One coordinator inspection hit console encoding when printing an assertion arrow; it was
corrected with escaped output, without rerunning any test or changing original evidence.

The only three failures are ChangedSuccessfulReceiptIsTerminalAndCannotBeReposted for scope,
payload and projection. An added diagnostic assertion copied the pending-response value
sink-response:timeout, although these already-completed malformed receipts correctly report
receipt-validation:invalid-data. Both independent reviewers require only that method's expected
string correction, retaining all rejection/no-repost assertions and the separate real timeout
expectation. Runtime source is not changed to satisfy it. Author owns that single test-only fix,
three affected cases and a new frozen handoff; Root then owns a justified final full386 run.

The old v1 Proposer failure remains cause-unconfirmed and did not recur in v2. Both reviewers
accept retaining it honestly as an unexplained historical counterexample if current exact full
verification passes unchanged protocol/budgets, with originals retained. Neither nonrecurrence
nor added diagnostics is a proven historical cause or a claim that the old failure was fixed.
Source structure/required runtime findings are accepted; final artifact/increment acceptance
is still pending the corrected test/module and actual full component result.

## Final frozen v3 full component: pass

Root independently proves the v2-to-v3 change is exactly one expected diagnostic string in
ClaudeCaptureTests. The other54source files, all runtime bytes, the genuine timeout expectation
and all refusal/no-repost assertions remain unchanged. Three targeted cases pass, original direct
chunk44d7c5 exit0. Frozen-v3 handoff SHA256:
1E46A76E8298807A4F8C0CCEE7C2BADB98ADA220A4A6118E371D9D0C35396AD0.

From the frozen c9 worktree, Root ran the unchanged owned runner with a fresh evidence directory:

```powershell
dotnet test tests/Constellate.Recorder.Hooks.Tests/Constellate.Recorder.Hooks.Tests.csproj -c Release --no-build --no-restore -m:1 --blame-hang-timeout 5m --blame-hang-dump-type none --logger 'trx;LogFileName=hooks-component.trx' --logger 'console;verbosity=normal' --results-directory D:/cq/c13/evidence/c9-cli-outbox-recovery/root-hooks-component-v3
```

Original12991 observed terminal0; child27592 closed, streams drained. Native Windows,
normal non-elevated NoProfile shell, short TEMP/TMP and the same verified Relate executable.
Actual result: **386 executed,386 passed,0failed,0unexecuted**. Root reconciled all386unique
IDs/executions/definitions/entries, and the exact case set is all377original v1 cases plus the
nine required review regressions. No dropped or replaced case supplies the green result.

All55source,47binary and Relate pins remain unchanged. All nine frozen source copies match
current bytes; final sources use LF, so Git normalization will not change the reviewed code.
All47actual executed binaries are copied/rehashed (13,087,357bytes). TRX SHA256:
C5452142D5D2E410A7998ACC0CC2B4B2533DC4754FDCCB179E75C1C049C15BB2.
Test module SHA256:7BBEF68703BD0CC0FD99D7EA04A87ED9B1EA68FB81447E15463354A870408DDD.
Hooks runtime SHA256:22E90AE220F6A02FA45BCDA5E7A65F2E85322E8A82634D682A925645BA3D85A6.

Both independent reviewers have the actual final receipt/raw evidence for artifact disposition.
Their v3 source rechecks close all required runtime and test findings; final artifact acceptance,
coordinator integration/build/replay and whole-C9 support remain separate pending requirements.
The original Proposer cause stays unconfirmed, with its failed source/module/trace preserved.
No new model/harness/UI/full-solution qualification or other-platform acceptance is inferred.

## Final review acceptance and guarded local integration

Both independent final correctness and design reviews accept frozen-v3 source and actual
386/0/0 component evidence, with no required findings remaining. Each independently verifies
all386identities/definitions/entries, the exact377-plus9 case set,55source/47binary pins,
nine current/frozen source copies and all47preserved executed modules. The controlled helper
exit/reopen witness and explicit historical-cause limitation remain part of acceptance.

Root committed only the nine reviewed Hooks source/test paths:
3c092ea627fc765008fb54529d02f5fe19455c1a. The coordinator fast-forwarded locally after all four
existing documentation edits were copied and hashed; those edits stayed byte-identical through
integration. All nine integrated code files match reviewed bytes. No reset/stash/clean, original
checkout update or source publication occurred. A preliminary coordinator script failed parsing
before any mutation; the corrected guarded execution completed and retains its receipt.

Changed runtime journaling/lifetime code serves the live App path, so the coordinator selects
one fresh full clean native Windows qualification of the integrated reviewed source before
another C9 increment. Freeze the current record and use a separate short detached checkout;
reapply short TEMP/TMP, verify disposable Git/symlink/durable probes, then run the original
qualification command once with RunSolutionTests. Expected total3029 derives from the prior
2980 baseline plus49new Hooks cases; only actual reconciled output can establish the result.
All old failed runs and the immutable2159c2b kit remain. No GUI/model run is part of qualification.
This verifies integration/replay/build rather than silently accepting the unfinished general
hook/file/latency floor, human approval, H15/D9 or other-platform/release gates.

## Sealed engineering preservation

All C9 source/component engineering evidence is preserved separately from the clean integrated qualification. Archive:
D:/cq/c13/evidence/c9-cli-outbox-recovery-preserved-20261125/evidence.zip.
SHA256:311AFD3C3A982E7D5CB3B88920671E1EAAEE66DCEBC504B9A8657BE2298EEB4B.
15,730,210archive bytes;594source files/595entries including the embedded inventory;
44,416,603source bytes across11areas. These include engineering records, seven controlled
actual helper/runtime roots and all three retained original component role fixtures, including
the unexplained failed Proposer case. Every entry and original was rehashed; exact file sets,
regular-file/no-reparse boundaries and all original bytes are retained.

The engineering source folder is now sealed for this archive. Later integrated qualification
and publication evidence lives outside it. This archive does not assert a new full qualification,
whole-C9, native/human or release pass; those gates remain separate.

## Accepted clean integrated qualification

26 November: the original full command ran once from clean `33915cd`, containing code `3c092ea`.
Actual result: **3,029 passed, zero failed/unexecuted across 11 suites; all 12 stages exit 0**.
Hooks remains the exact reviewed 386-case set. Build: zero warnings/errors; qualification,
helper and native failure checks: 13/113/21 passed. Root verifier and archive verifier passed.
Both independent correctness/design final source, component, integrated artifact and archive
reviews accept this increment with no required findings.

[Full command, qualification.json, archive and limitations](2026-11-25-c9-windows-qualification.md).
The complete sealed qualification archive preserves 2,062 originals plus inventory;
SHA256 `B3A74DFE303592A9E788A528B5B3542732531421359D37735B42D291873A889E`.
Publication follows a documentation-only acceptance commit and guarded source-equivalence checks.
Whole C9 and the historical Proposer cause remain open; automated evidence does not close native,
human, H15/D9, other-platform, freeze or release gates. Earlier sections record intermediate
states and failures, superseded only by this final disposition.
