# C9 release handshake and current reliability checkpoint

Current source e980684, integrated as73c8598. Both independent reviewers accept the four-file
source and focused evidence without required findings. Full component acceptance is WITHHELD:
latest630cases =628passed/2failed. C9 stays5/8; overall76/91. No new qualification.json/model run.

## The original issue

M12 failed before Claude or Bitdeer started, while consuming the separate start grant. Its old
report combined private path/ACL/read, JSON validation and acknowledgment publication into only
await-prepared-release / io. The exact original I/O operation/code was not captured. Correct
owner-only ACL/non-reparse checks and32successful isolated compiled-method handshakes do not
explain that original failure. The hypothesized hash-reader conflict is unsupported.

M11 was different: the model reached first Write, matched the path, but supplied different
content (37expected versus40measured UTF8 bytes). No exact differing characters were retained.
The reviewed decode-once task clarification remains untested on a new installed-model run.

## Changes now reviewed and checked

- Qualification reporting retains fixed release-phase labels and nullable numeric IOException
  HResult with the immutable first failure, before teardown. No error message/path/stack export,
  extra I/O, retry, changed operation order, permission/content normalization or guard relaxation.
- Real controlled locked-file and existing-acknowledgment cases now distinguish read refusal
  (0x80070020) from consumed-marker publication collision(0x800700B7). Both refuse before native
  start, preserve existing bytes and retain the primary failure through a later cleanup fault.
- The pre-existing lost-ACK fixture used artificial30ms timeouts to force two failures, then also
  required successful real durable publication within30ms. A separate optional INTERNAL deadline
  TimeProvider defaults to System for the same six waits. Only this semantic test uses logical
  time: positive original-sink/new-timer admission, two30ms advances, then steady time during
  real publication/third flush/disposal. Keep the real5s watchdog, no-duplicate/original joins,
  durable confirmation and post-dispose assertions. Observation clocks and production budgets
  remain unchanged. This is no claim of30ms disk performance or M12 causality.

## Verification actually run

    pwsh -NoProfile -File D:\cq\c16\e\release-phase-localization\Invoke-RootReleasePhaseRed01.ps1 -AdmissionFile D:\cq\c16\e\release-phase-localization\root-release-phase-red-01-admission.json
    pwsh -NoProfile -File D:\cq\c16\e\release-phase-localization\Invoke-RootReleasePhaseGreen01.ps1 -AdmissionFile D:\cq\c16\e\release-phase-localization\root-release-phase-green-01-admission.json
    pwsh -NoProfile -File D:\cq\c16\e\release-phase-localization\Invoke-RootReleasePhaseComponent01.ps1 -AdmissionFile D:\cq\c16\e\release-phase-localization\root-release-phase-component-01-admission.json
    pwsh -NoProfile -File D:\cq\c16\e\ack-flush-failure\Invoke-RootAckClockGreen01.ps1 -AdmissionFile D:\cq\c16\e\ack-flush-failure\root-ack-clock-green-01-admission.json
    pwsh -NoProfile -File D:\cq\c16\e\ack-flush-failure\Invoke-RootAckClockComponent01.ps1 -AdmissionFile D:\cq\c16\e\ack-flush-failure\root-ack-clock-component-01-admission.json

1. Original77326 RED: build0, exact5 =4missing-phase failures after real refusal/no-start/
   no-overwrite/witness assertions,1complete matching-release control pass.
   TRX93FE13E54AB5242C5BAB5FB5BE1084AEF5F14649A96E47CB9DA7000339FF4615.
2. Original19768 GREEN: build0,153/153across59methods; exact source/module/copy/identity/joins
   independently verified. Controlled read and publication codes retained.
   TRX441D3EF67404B3976BF688F072B02056F23C99996238432C409F82FE6EF73D45.
3. Original40225 full samebuild:629/630; old LostAck third flush failed. Exact4file/664byte
   failed fixture and timestamps/hashes preserved. The later receipt proves third Confirm
   reached publication; a response timeout alone cannot explain it. Publication-wait versus
   final-validation failure was not captured. No OS/performance cause is asserted.
   TRX60CA2E306C74A4BFDE9195E097925B42E26B5DCE0DB08F1ED363F2E2A09BF4DA.
4. Original2660 clock GREEN: build0,135/135across53methods, including the corrected LostAck and
   unchanged default-clock/late-owner controls; all97source/133modules/21copies/joins verify.
   TRX2280B9E2A6837C8313CBF62DDED62CC147767619CA114A82E31ECF8DFA6378F8.
5. Original53372 full current samebuild:628/630,0skipped,221methods; exact627prior+3new identities
   and all links/pins/copies/joins verified. LostAck and the3new reporting rows PASS.
   TRXF6277F10CBA13ECE6A0B835BECAA33CA6DC923255848B30DA2B1663E4B148E2F.

Both full runs used no build/restore and the unchanged normal conservative profile. They are
preserved failures, not retries erased by later passes. No full630 pass is claimed. The accepted
full baseline remains627on ee3e284; last full clean Windows qualification remains3069/12stages.

## Remaining two failures

**Importer initial assumption:** State Unconfirmed, no reported private run/process outcome or
native start. Source narrows failure to options validation or awaited preparation before launch
returned. The operation/exception was discarded. I/O and a shared M12 cause are NOT established.
No arbitrary nearby fixture was copied because no positive owned-run identity exists.

**Evidence-first proposer:** native child exited4.191s into its case; all12frames later confirmed,
RecordingConfirmed=true and bridge closure confirmed. The original combined stdout/consumer task
was still pending at the10s post-exit cleanup bound, so the frozen CleanupUncertain/PipesDrained
false result is correct.19sink completions followed child exit, last11.319s afterward; sequential
callbacks total12.817s in this run. Journal validation7.109s is inclusive/nested, not additive
with guard/callback totals or an exact storage measure. Specific read/write/callback/EOF phase at
that earlier timeout and OS/scheduling/storage contributions remain unreported. No native30s
expiry, stuck child or disproved receipts is established.

Known proposer run preserved:73files/28,459bytes, exact hashes/timestamps and owner-only copy.
All failed original qualifications, M1-M12 and component failures remain unchanged.

## Next bounded scope and gates

Next package is PLANNED, not implemented/released: capture fixed validation/preparation failure
stage and safe exception category/numeric IO code; capture stdout phase/last ordinal/EOF at the
EXISTING bounded cleanup point. Distinguish ReadAsync, raw-file write, consumer callback and final
flush. Deliver observation after result freeze, with no new worker/await/log stream, deadline,
profile, original-task ownership or guard change. Verify controlled no-start/held-callback/EOF
scenarios before selected reproductions. Then propose a causal preparation/drain repair.
Do not merely increase the cleanup timeout, invent a shared cause or run unchanged full/native
attempts to seek a pass.

One reserved fresh separately reviewed instrumented qualification launch remains CONDITIONAL on
all component checks/final reviews passing. It was not spent here. Any failure in that eventual
launch, including pre-model, stops that attempt sequence. Current M13, normal production07,
full clean qualification08, UI/platform and release acceptance remain unrun/pending.

Private fixed evidence roots under D:\cq\c16\e: native-schema-preparation-12,
release-handshake-probe-02, release-phase-localization, ack-flush-failure and full630-stability-02.
All32successful model-free disposable paths were deleted. Failed originals/evidence retained.
## Active continuation: startup/stdout diagnostic RED verified

The owner reactivated the goal; get_goal confirms ACTIVE. Safe repository work continues after
checkpoints without a routine continue prompt. This is the same C9 package; no later gate opens.

Four existing files stage internal default-null DTOs and a controlled-stream test entry. The
entry invokes the exact CaptureAsync task, forbids real-execution overlap and second capture,
and tests release all read/consumer gates and join that SAME original before owner disposal.
EOF means the read returned0, not callback completion. Runtime failure/progress capture is not
implemented in this RED snapshot; operation order, budgets, guards and frozen results remain.

    pwsh -NoProfile -File D:\cq\c16\e\preowner-stdout-localization\Invoke-RootPreOwnerStdoutRed01.ps1 -AdmissionFile D:\cq\c16\e\preowner-stdout-localization\root-preowner-stdout-red-01-admission.json

Original98389 TERMINAL1: build0, exact11rows/6methods =8expected null-metadata failures and3
unchanged controls pass. Every failure follows actual refusal/ownership/capture preconditions:
validation/file-obstructed preparation; held read/consumer; EOF including unterminated frame;
held-consumer cleanup/frozen-success observer. Root rehashes97current/copied sources and133
modules; original58908 birth19:48:27.8584984Z wait/both drains complete.
TRX4D87479A0E4B98A33C6E44657619EE7F026EE349437BC4739929A220ED109BC7;
root-red-verification.json retains the independent proof. This reproduces missing observations,
not the cause of the historical full-run failures. Proposed inventory636/223 is not a pass count.

Root now authorizes only the scope-reviewed fixed pre-owner primitive stage/category/IO code
and stdout last-region/attempted-ordinal/actual-EOF observations at the existing snapshot boundary.
Keep the unconditional catch, conditional pre-owner reporting, same ordinal evaluation point,
inclusive flush/output-disposal label, sequential/non-atomic caveat and delivery after frozen
result. No extra I/O/await/worker/retry or budget/profile/permission/result change. Controlled
GREEN and both source/evidence reviews precede selected instrumented reproductions; no new full
or installed-model qualification is released by this RED. Goal remains active.
## Startup/stdout runtime observations: focused GREEN

Four existing files now implement the bounded observations. Both independent source reviewers
accept exact hashes6F36A67342EFF68E3E7B2C0D74D18DA7CC399605178D7693BD30D13777AA7B77
(ClaudeCodingRun),56BB9CA5A2C467B27B474C6C4DEFE9535FFF50804056B8CCEB7B313BE4E320FE
(OwnedStandardCliRun),C14A613CAA24FF5E557C6C805F2AEE027F466F47250C3F05051F7290D55F2633
(CodingCaptureDiagnostics),C332092B6FD8C1195D76F9130BD4C7863B93B922DF88BC109F6322DE440A4689
(CliLocalValidationProbeTests), with no required findings. Fixed stage/category/nullable IO code
is captured only before owner creation, under the unconditional catch. Volatile stdout markers
preserve original argument evaluation and record EOF only on an actual zero read. The sequential
snapshot stays at existing cleanup and is delivered after result freeze. No new IO/await/worker,
budget/permission/result/authority changes. The test seam returns the same original capture task.

    pwsh -NoProfile -File D:\cq\c16\e\preowner-stdout-localization\Invoke-RootPreOwnerStdoutGreen01.ps1 -AdmissionFile D:\cq\c16\e\preowner-stdout-localization\root-preowner-stdout-green-01-admission.json

Original17609 TERMINAL0: build0warnings/0errors, exact218/218pass across89methods. Root separately
verifies212 selected identities from actual630 plus6new diagnostic rows, all11RED rows retained,
unique TRX test/execution entries,97current/copied sources and133current modules. Original test
34572 birth2026-11-28T19:55:29.8413398Z wait and both drains complete. TRX SHA256
7CD22B4AB83A7D0D8EE7B304333AD759C44323EECA75370EAB2AE7A8135918F3;
root-green-verification.json retains proof. Original RED and both historical failures preserved.

This closes the focused diagnostic checks only. It establishes neither historical failure cause
nor M12 repair. Selected instrumented Importer/Proposer reproductions follow evidence reviews;
full component/native qualification, normal production07, clean08 and GUI/platform acceptance
were not run here. C9 remains5/8, overall76/91. The delivery goal stays ACTIVE.
## Selected instrumented reproductions: premature cleanup observed

    pwsh -NoProfile -File D:\cq\c16\e\preowner-stdout-localization\Invoke-RootPreOwnerStdoutRepro01.ps1 -AdmissionFile D:\cq\c16\e\preowner-stdout-localization\root-preowner-stdout-repro-01-admission.json

Both independent reviewers accept the frozen source and raw GREEN218 evidence (97sources,
133modules/21copies, exact212 prior identities+6new, original joins). Root then releases only
one no-build execution selecting the exact historical Importer1/Proposer1 display names.
Original56506 TERMINAL1:2/2fail. Original41124 birth2026-11-28T20:00:44.6096009Z wait and both
drains complete. All97current/copied sources and133modules remain exact. TRX SHA256
A1356D8D229AC6C466091280BE8044BAC8206CD49342A88A3C7FA84551C0FA11;
root-repro-verification.json SHA256EB743827D15D8426D75F56291B56695D7CD7936C0B2F85657DD2770356056C1D.

Both now report child started/closed, native successful result, owned bridge closed and
CleanupUncertain/PipesDrainedfalse. At bounded snapshot both wait on stdout consumer: Importer
ordinal10/Proposer9, EOFfalse; stderr and exit complete, captureFailure0. Both later confirm all
12frames and115journal validations/0failed. This confirms the premature operation-to-cleanup
transition: current ExecuteCore awaits child exit, then immediately budgets remaining consumer
work under10s cleanup despite unused30s launch budget. Exact callback/disk/scheduling costs are
not established. The historical Importer no-start did not recur and stays unresolved; no M12
cause is inferred.

Both independent scope reviews accept the bounded correction: await SAME original stdout and
stderr captures under SAME existing deadline before assigning normal outcome and entering
finally. Make the budget change explicit: post-exit capture can exceed10seconds while using
only remaining operation budget; never reset/extend the launch deadline. Preserve finally10s
exit/10s pipes/1s start cleanup, result precedence/freezing, disposal joins, caps/protocol,
permission/recovery/newer-edit checks. No journal cache or replacement worker/task.

Author prepares controlled RED cases with positive original-exit observation, held callbacks
across old cleanup boundary, cancellation and deadline/stuck negatives. Runtime correction,
GREEN/affected/component and final reviews remain pending. No full/native/model/UI launch.
C9 remains5/8; parent76/91. Goal ACTIVE.
## Operation-budget causal RED and bounded repair decision

    pwsh -NoProfile -File D:\cq\c16\e\owned-capture-operation-budget\Invoke-RootOwnedCaptureBudgetRed01.ps1 -AdmissionFile D:\cq\c16\e\owned-capture-operation-budget\root-owned-capture-budget-red-01-admission.json

Original4450 TERMINAL1, build0, exact35rows/17methods:32prior controls pass and3genuine behavioral
failures. Both positive rows first join the SAME actual original child-exit task, hold the same
consumer11s after that exit, prove release remains within original30s launch budget, then fail
because old operation already completed under10s cleanup. Ordinal2 separately proves EOF with
an unfinished final consumer. The third row cancels after actual exit, releases the consumer,
and observes Completed instead of required Cancelled. Root verifies raw assertions251/255,
exact32 prior identities,97current/copied sources/133modules and original56992 birth
2026-11-28T20:07:53.6658136Z wait/both drains complete. TRX SHA256
D7045C5CAD542D66D10D6C0552BB8BCB7A703541BB92F7E1C48EDAABAC6046E0;
root-budget-red-verification.json SHA2565251E2F50C6F32D852D3E34692411059C42C2EBE6F6C236DFDE4C7089BF9C258.
This establishes owner lifecycle defects, not filesystem/scheduling throughput or old pre-owner/M12 cause.

Both independent test/scope reviews accept the behavior checks. Design review also requires a
nested-finally fixture correction: always invoke exact owner disposal even if its preceding15s
original join fails. Preserve15s/5s limits and every assertion; do not mask uncertainty. Root
authorizes that fix after preserving RED, along with only the operational await of SAME original
stdout/stderr under SAME deadline and final token cancellation check before normal outcome.
The final check prevents already-cancelled completion from winning a completed-task WaitAsync
race. Existing cleanup and late-join/frozen-result protections remain. GREEN224 planned union:
218 accepted focused +3 new +InitialAssumption Importer/Control2 +Proposer1. No execution yet.

Both positively identified failed owned runs were separately retained:73files each,30,487 and
28,456bytes, original and copy hashes match; protected owner roots retained. Preservation report
SHA2567FD23A660681FD5DC5C2EB9B6778FC47BA87274AB1BC3B690DCAC04EFB1AD06D.
No full/component/native/model/UI acceptance follows. Goal ACTIVE; C9 5/8, parent76/91.
## Frozen runtime correction under focused verification

Final four hashes: ClaudeCodingRun6F36A67342EFF68E3E7B2C0D74D18DA7CC399605178D7693BD30D13777AA7B77;
OwnedStandardCliRun97F17A27242DBA952F494873C758E2EE8D7D733165D532FA27D811AC54284EF1;
CodingCaptureDiagnosticsC14A613CAA24FF5E557C6C805F2AEE027F466F47250C3F05051F7290D55F2633;
CliLocalValidationProbeTests7957420DF14F8F80515CD9BC4A22CF4E0E8186A5394AB3FB9A6CDBC9E1E6627B.
Both independent final source and actual RED reviews accept without remaining findings; P2
fixture lifetime correction is closed. Runtime delta from preserved RED is exactly two lines:
await SAME stdout/stderr tasks under SAME deadline, then check that token before outcome.
Test-only delta is nested finally attempting exact owner close if original join fails. No
assertions, constants, original ownership, guards or cleanup clauses were relaxed.

    pwsh -NoProfile -File D:\cq\c16\e\owned-capture-operation-budget\Invoke-RootOwnedCaptureBudgetGreen01.ps1 -AdmissionFile D:\cq\c16\e\owned-capture-operation-budget\root-owned-capture-budget-green-01-admission.json

Root checks97source pins and actual224row/92method union: all prior218, all35RED rows, plus
InitialAssumption Importer/Control2 and historical Proposer1. Original5385 is RUNNING after
build0 (original44484 closed); test46140 birth2026-11-28T20:12:25.1351838Z. No pass inferred yet.
No full/component/native/model/GUI run is released; old preparation/M12 causes remain open.
## Focused GREEN accepted; full component running

Original5385 TERMINAL0: build0, exact224/224 across92methods. Both independent final evidence
reviews accept with no required findings. Root verifies exact215 prior630 identities plus6
startup/stdout diagnostic rows and3 operation rows; unique linked executions,97current/copied
sources,133modules/21copies and original build/test closure. TRX SHA256
5FBFF5A4D49BA9CED4D45FA3097AE01E48BE51B8AFF3923C1F21712776838742;
root-budget-green-verification.json SHA256904CCEA6581696D17C3A1612988E6D313F98BE14A7CFB2416FEBF366BBF94424.

Importer/Control/Proposer all report Closed/Completed,12confirmed frames, real EOF/drain/bridge
closure. Last sink completions are11.467/10.637/10.957seconds after child exit: the corrected
operation genuinely survives the old10s cutoff. The held-consumer negative passes41.993seconds
under unchanged30s operation+10s cleanup/45s watchdog and retains frozen uncertainty/original
ownership until release. This supports lifecycle correction, not throughput improvement or the
older no-start/M12 cause.

    pwsh -NoProfile -File D:\cq\c16\e\owned-capture-operation-budget\Invoke-RootOwnedCaptureBudgetComponent01.ps1 -AdmissionFile D:\cq\c16\e\owned-capture-operation-budget\root-owned-capture-budget-component-01-admission.json

Root verifies the actual component-no-build manifest,97source/133module bytes and six terminal
GREEN224 proofs, then releases one normal full639 component run as original4218 (RUNNING).
Admission2154BC344990D238F06FDD256605422663DBC00A9BFFD06CA6A239A26D82F992;
false-before-root preserved. No filter/build/profile override, source edits, native/model or
GUI preparation. Full acceptance and exact630+9/224-method union remain pending terminal evidence.
## Full component terminal: lifecycle passes; two upstream fixture deadlines

Original4218 TERMINAL1: exact639 rows across224methods,637passed/2failed/0skipped. No rebuild
or filter. Original11968 birth2026-11-28T20:19:19.3296153Z wait/both drains complete. Root verifies
all630prior identities plus9new,97current/copied sources,133modules/21copies. Importer, Control,
Proposer and every new diagnostic/operation row pass under the full normal profile. Raw facts
again report actual Closed/Completed, confirmed frames and drainage. This preserves the accepted
owner lifecycle correction; full component acceptance remains held.

TRX SHA256E01788ABE1C072CB93AFFC6AF5631A2848251AF1CA3BDEB8C4FCEBDEA389DBA8;
root-failed-component-verification.json SHA2561D884FD74C0783537371EB71CFDFB2065147890868664E5247D40B301E02BBAE.

The only failures are CliOutboxRecoveryTests.AnUnfinishedValidPrefixAndOrphanRawFrameNeedNoInventedClosure
(line96, frame-publication:timeout) and UnresolvedPrefixCannotTransmitALaterLiteralEnd(pending:true)
(line27, intent-publication:timeout). Neither reached its intended sink fault. Source uses the same
30ms timeout for real durable publication and the deliberately failing/pending sink. No exact
filesystem, scheduling or platform cause is inferred from the observed wait category.

Both independent scope reviews are requested for a bounded test-only clock amendment: share
existing controlled deadline clock from ClaudeCaptureTests; keep30/50ms values and every real
I/O/guard/watchdog/assertion. Pending cases must positively observe sink admission, pre-send
validation epoch and active timer before advancing once; immediate IOException cases do not
advance. Strengthen intended sink-response:timeout/io classification. Batch same source coupling
at four direct recorder constructors/six existing rows in CliOutboxRecoveryTests; leave the separate
recovery-only admission/cancellation timeout unchanged. No production/default/observation clock
or budget changes; no new framework/test rows. No source edits are released before scope review.

No new full/native/model/GUI attempt is released by this failure. The goal remains ACTIVE and
work continues into bounded fixture repair; this is not a pause or an external blocker. Current
four lifecycle files remain uncommitted/frozen. C9 5/8, parent76/91; original C checkout untouched.
Both independent scope reviews now accept the six-row/two-test-file clock amendment, including
preventive correction of the same source coupling at the four unfailed rows. These are not four
newly observed failures. Root authorizes implementation only: preserve 30/50 ms values and timer
implementation, positive sink/pre-send epoch/active-registration gating for pending responses,
exact sink-response categories and all original assertions. Use real watchdogs and finally joins
for every error path, particularly LiveWriter. Keep recovery-only cancellation, production and
observation clocks unchanged. Proposed affected union from actual639 is56rows/22methods:
CliOutboxRecoveryTests48, LostAck1, default-System callback2, TimingRead1, coding-lifetime4.
Author prepares frozen source and a false focused admission; no builds/runs/full/native prep.
## Recovery fixture clock correction: source and focused evidence accepted

New test-file hashes are ClaudeCaptureTests972ECEA51CB5E2AA7B2EFEB2F2BB63807FA88A843C6F2CB320564E3227190196
and CliOutboxRecoveryTests1C7643B4B3A192F927CDEC4E43529EE76956ACDCBF0D4DA1CF5A8169D1E958F6.
The prior four lifecycle/diagnostic hashes are unchanged. Both final source reviews accept:
helper implementation unchanged except name/access/comment, exactly four intended methods/six
existing rows amended, all non-target method regions byte-identical. Pending cases positively
gate sink/pre-send epoch/active timer, advance once, and require sink-response:timeout; immediate
I/O cases require actual admission/commit, zero advancement and sink-response:io. Real watchdogs
and exact original close joins remain, including all LiveWriter error paths.

    pwsh -NoProfile -File D:\cq\c16\e\outbox-semantic-clock\Invoke-RootOutboxSemanticClockGreen01.ps1 -AdmissionFile D:\cq\c16\e\outbox-semantic-clock\root-outbox-semantic-clock-green-01-admission.json

Original70295 TERMINAL0: build0warnings/0errors, exact56/56 passes across22methods. Both final
evidence reviews accept without required findings. Root separately verifies exact prior639
subset identities, all six amended rows,97current/copied sources,133modules/21copies and original
build54016/test5668 birth20:33:47.2873171Z closure. TRX SHA256
B6B7CF2808BE4A12C965E907B486985DF7FE8773822721F1CDC9E1EB97F42178;
root-outbox-clock-green-verification.json SHA2562AE0F316AE2E4F5D4C0474F28773A64F1E9E1E1D8AA01C418B9B274CE7245B9A.
This accepts semantic fault-fixture separation, not filesystem latency or full component success.

    pwsh -NoProfile -File D:\cq\c16\e\outbox-semantic-clock\Invoke-RootOutboxSemanticClockComponent01.ps1 -AdmissionFile D:\cq\c16\e\outbox-semantic-clock\root-outbox-semantic-clock-component-01-admission.json

After both focused reviews, Root binds actual97sources/133modules/six terminal proofs and
releases one normal no-build full639 run as original19878 (RUNNING). True admission SHA256
4DA03A484D23737805F09B1744F1B12B1A17285B1241C5EF5527ABF6425629F7; false original preserved.
No source edits, filter, profile override, commits or native/model preparation are allowed during
this original run. All prior failed evidence stays intact. Full exact639 identities/224methods,
final reviews and integration remain pending; C9 5/8 and overall76/91, goal ACTIVE.
## Full component accepted and exact reviewed code published

Original19878 TERMINAL0:639/639passed,0unexecuted,224methods, exact prior639 identities. Root
verifies97current/copied sources,133modules/21copies, unique result links and original42772 birth
2026-11-28T20:36:54.3644423Z exit0/wait/both drains. Critical Importer/Control/Proposer report
Closed/Completed, confirmed12frames, EOF/drained pipes/closed bridges. The six recovery rows and
all owner-budget regressions pass; the held negative preserves operational expiry plus cleanup
and frozen uncertainty. Both independent final source and full evidence reviews accept without
required findings. TRX SHA2568D09C5C99CF7B06A212EFF7999084A3589C7594992B528C02C37224AEEDE3A16;
root-component-green-verification.json SHA2566031861332A260557FAEBBE3A0F6C52DEE94B2B0FD6ED26FFCAA79C3EF5F4D7A.

Root commits exactly the six frozen files asf4cf26f08e778e7e849bc7e0f7d1211bb9ad383b; source worktree
is clean and physical hashes unchanged. Cherry-pick72cd278caeac34d9c8d9a2dfe175e81ebec9b324 changes
exactly those six paths. All six Git blobs and physical hashes match. Four pending coordinator
docs are preserved byte-for-byte and backed up before integration. Full mapping confirms97
canonical Git inputs equal;93physical inputs equal, with four pre-existing mixed-CRLF variations
normalizing identically (HandoffFileObservationOptions, HandoffProtocol, StandardCliLaunch,
HandoffConfiguration). Those files were not overwritten. Mapping SHA256
57E8191CAD01A7A7FF666EDDA2EE79CE34FDD88BCA67737EB5F56FE8EC34415A. Qualify from clean sourcef4cf26f
with exact tested97physical pins and reviewed module hashes; do not substitute a different build.

Private GitHub repository1459285653 and push capability are reverified. Safe fetch confirms
origin/mainba6d225 unchanged and included with8013a32. Source72cd278 is pushed without force to
origin/codex/c16-owned-file-checkpoint and direct ls-remote readback matches. Original/main and
all failed evidence remain untouched. Current documentation/progress publication follows.

This is a reviewed development/component checkpoint. No actual model, installed qualification,
clean full solution, UI, other-platform or whole-C9 acceptance is inferred. The old preparation,
M12 release I/O and historical receipt timing causes remain unconfirmed. Prepare and review the
one conditional instrumented launch next; any eventual failure stops that launch sequence.
## M13 actual native execution: accepted failure evidence, finite sequence exhausted

Both operational reviews accepted the frozen preparation packet and all18 bound prerequisite
receipts. Root independently verified current97physical source/133binary pins, unchanged native
2.1.332.0 SHA E665..., historical permission baseline and fresh paths. Admission EC00CA2F...
authorizes preparation only; its original false bytes are preserved. The normal non-elevated
NoProfile shell reapplies shortD paths, and actual Git/symlink/durable prerequisites all pass.

    pwsh -NoProfile -File D:\cq\c16\e\native-schema-preparation\Invoke-NativeSchemaPreparation13.ps1 -AdmissionFile D:\cq\c16\e\native-schema-preparation\native-schema-admission-13.json
    pwsh -NoProfile -File D:\cq\c16\e\native-schema-preparation\Inspect-NativeSchemaManifest13.ps1

Original38990 starts driver12620 birth2026-11-28T20:59:43.7223688Z. Actual manifest SHA256
875B27B544850A8E73941FC730E7512670006771D4124E9C28D3173E2544292B passes exact8 inputs/hooks/
permission/private-owner/source/module/model/task/budget inspection; receipt SHA256
930C2912EF1DA097550F1B751AC14779E9E8FC6855FA8B6E9D53DF6B095EEF0E. Root separately publishes
one two-field grant21:01:34.0198615Z. The same-directory pending file is durable-flushed, closed,
then hashed0DFB12351BF7218B65C7D1BA576E8AFC2F4F63B6E9D08CFA5144CC1F071166B6 before atomic
no-overwrite move. No Root target read/stat/hash occurs before terminal. After terminal, the
grant matches that hash and release-consumed binds875B... . This shows M13's current handshake
worked; it neither proves M12's cause nor a historical sharing-conflict repair.

M13 TERMINAL1: driver exits1 at21:01:43.1908103Z; original wait/both drains complete. All97current/
copied sources,133modules/21copies/18receipts unchanged. Model matchedzai-org/GLM-5.3. Retained
prefix143 has133validated telemetry,10semantic attempts/9admitted, then first refusal Write143,
FileStartRejected/nonfixture-input. Path matches; content748decoded UTF8 bytes,5loneCR/0LF/0CRLF
fails all known variants. Calls/hooks0, WholeStreamValidatedfalse, KnownFileProofsnull. Outer
FirstFailure canonical-and-helper-proof is where qualification surfaced, not the earliest guard:
FirstRefusal FileStart143 is the observed semantic rejection. No frame/semantic limit was hit.

Native child/pipes/bridge closed, Start/End recorded, sentinel unchanged, DomainFileWritten0.
Known working artifacts are absent. Zero admitted calls/hooks alone does NOT prove zero physical
native execution; fixture cleanup remains unconfirmed. No raw launcher stdout/stderr/frame
journals exist. Session persistence was disabled; no rejected literal survives in known private
helper/working evidence. Read-only source checks bind actual goal digest to the reconstructed
1139-byte goal and SAME37-byte/two-CRLF A1 constant; comparison is direct JsonElement equality.
No concrete task-construction/decoder defect or origin of748bytes is established.

Both independent failed-evidence reviews accept this disposition. Schema SHA256
3861B4FD9405F0F5670D511090E37C0EEC5BEAD160E76031CA58EC69459D047D; status SHA256
4640690E912352DFA38DB17F8351CBE99B436AA285FD12E7339952F220BAED5E;
root-native-verification.json SHA25607CD8BC6603A90CB0B647C997D044461175A711B95EFD1E00550504FF7196120.
The sanitized joint trace records expectations, actual CLI/refusal/closure and unobserved GUI:
joint-acceptance-trace.json SHA256B808244DFCA7E24CED073B0C01F57FCE1FA98AC36BDEEF1E472B148FFD59BF40.
A metadata-only copy is saved underdocs/acceptance/evidence/2026-11-28-c9-m13.json; no transcript
or raw input is committed.

The one-launch sequence is STOPPED and exhausted. No M14 or automatic model/prompt/fallback
retry is authorized under this plan. Native06fails,07/08remain open; software639acceptance is
preserved. No new qualification.json, UI, current-other-platform or release acceptance.

Both reviewers consider optional private forensic instrumentation proportionate only with
explicit opt-in, first fixture Write/A/call0 after existing guards, exact2string keys and4096
UTF16 cap. It may expose only the compared decoded value privately after original tasks settle
and outcome/refusal freeze; no raw/hash/reconstructive derivatives in safe exports. It cannot
recover M13 or prove model-versus-provider/CLI origin. Concrete source/tests and a future native
release are separate decisions. Source author is preparing a read-only implementation plan;
no source edits or native attempt are authorized by this scope advice.
Both reviewers accept the optional scope with the stated limits. Root authorizes tests-first
repository preparation only, on new branchcodex/c16-private-rejected-input at cleanf4cf26f.
Concrete plan covers ClaudeFileSchemaCollector, ClaudeFileSchemaQualification, an authored
bad-first-Write ControlledHandoffFileChild mode, and one new partial test file. Flag
--capture-rejected-fixture-write-a-content is accepted only with explicit streaming diagnostic
opt-in; normal modes remain off. First Write/A/call0 must pass all existing guards, exact2string
keys and4096UTF16 cap before one immutable decoded field can be retained. Future fixed private
content.utf16le uses at most8192 lossless code-unit bytes, no BOM/replacement/normalization, and
create-new/no-overwrite publication after positively joined originals and frozen result/refusal.
Raw value/hash/reconstructive derivatives must stay out of all safe exports and Git.

Planned22authored cases cover eligibility/default-off/caps, immutable first capture, privacy
canaries, exact code-unit packing, held originals, capture failure and collision/reparse/ACL
preservation. Initial source uses default-null seams to compile genuine missing-behavior RED;
retention/writer implementation waits for accepted RED. No native model, M14 script, credential
lookup or new sequence is authorized. This optional observation cannot recover M13 or establish
upstream model/provider/CLI origin by itself. The existing639accepted source checkpoint remains
published and all M13 evidence is preserved.

The [bounded diagnostic brief](../tracks/C-private-rejected-input-diagnostic.md) records the four-file tests-first scope, exact data/lifetime/privacy contracts, proposed22 authored rows and unchanged native acceptance gate. It authorizes no new native attempt.

## Optional private diagnostic: authored RED verified, implementation active

Root ran once from C16 in a native non-elevated NoProfile shell:

`pwsh -NoProfile -File D:\cq\c16\e\private-rejected-write-capture\Invoke-RootPrivateRejectedWriteRed01.ps1 -AdmissionFile D:\cq\c16\e\private-rejected-write-capture\root-private-rejected-write-red-01-admission.json`

Original exec39638 ended1; build0 with zero warnings/errors. Exact34rows/14methods:
25controls pass,9expected missing-feature assertions fail. The failures are four missing
immutable snapshots, one lossless codec, two post-join private files, one publication-fault
entry and one enabled manifest disclosure. Existing refusal/no-admission, lifecycle joins and
success preconditions were reached; the policy assertion is disclosure, not a causal repair.
Root independently checked98source current/canonical copies,133outputs,21ownmodulecopies,
12prior exact controls and original build/test waits/bothdrains. Git/symlink/durable prerequisites
passed. No model, provider, native qualification or GUI ran; no M14 authority.

TRX SHA256:437D0909CCDC5F8BCACA0B244DA3C5BD55D05333CC629583E2CC1F5930D1D9B9.
Root verification:52E54905E1AA39361C6A667BA59A74A707387CD5F3FEF1111C3B7A3567F8D6D6.
Evidence:D:\cq\c16\e\private-rejected-write-capture\root-private-rejected-write-red-01.
Root released bounded implementation under the reviewed diagnostic brief. Source remains
fourtest-infrastructure files. Focused GREEN/fullcomponent/twofinalreviews are unrun.
Accepted source checkpoint/full639 and M13/earlier failures remain preserved. C9 stays5/8,
overall76/91,06active/07dependent/08dependent. Goal ACTIVE.
## Optional diagnostic GREEN35 verified; independent preservation findings held

Root ran once:
`pwsh -NoProfile -File D:\cq\c16\e\private-rejected-write-capture\Invoke-RootPrivateRejectedWriteGreen01.ps1 -AdmissionFile D:\cq\c16\e\private-rejected-write-capture\root-private-rejected-write-green-01-admission.json`

Original97540 TERMINAL0; build0 with0warnings/errors,35/35cases/15methods. The exact priorRED34
identities remain, plus one malformed-private-flag credential guard. Root verified98canonical
source/current bytes,133outputs,21owncopies and original build/test wait+bothdrains. Five real
controlled qualifier cohorts confirm two private payload files only in eligible enabled refused
runs; disabled/fault/success cohorts have none. No real native/model run occurred.
TRX20BBFC96E13D5A7B92AEE6874DB048DC43ECABCCB0E80D5842FDEA9FE59C4AA8;
RootproofA3EA5A5E15D91B189CB3201972814234A1D15BC42A38733A6FB3C687A79F29B7.

Both independent source reviews require a P2 correction: timestamps/bytes checked before an
await do not justify deleting the path after the read handle closes; a newer pending replacement
could be removed. Correctness also requires fresh private ancestry/owner/reparse checks after
awaited byte validation immediately before Move; otherwise a directory swap can relocate a
foreign pending file before the final guard refuses. Remove automatic failed-pending deletion,
retain one bounded private artifact, recheck before publication and add real interleaving tests.
Design also requires disclosure to say it may retain raw content, without claiming capture on
success/failure cases that retained none. Root accepts these findings. Source/full662 acceptance
is HELD despite GREEN35. Existing template is unbound/false and unexecuted. Bounded same-four-file
revision is active; no new native/model/M14/GUI authority, no qualification.json, no gate closure.
## Corrected optional diagnostic: GREEN37 and both source reviews pass

The final independent batch added a third P2: writerfalse may preserve a newer final file, so
mere presence cannot establish capture. Fixed opt-in-only disposition now binds the writerbool;
default status fields remain unchanged. Enabled policy says may-retain and does not confirm it.
Automatic pending deletion is removed. Fresh private root/directory/pending/target guards follow
the awaited byte check immediately before Move. Two new real filesystem Facts preserve swapped
directory/foreign pending state and newer pending/final files. Existing fault Fact also edits
after Move, asserts unconfirmed, preserves newer bytes and the exact original failure/outcome.

Both final source reviews accept, no required findings. Four frozen hashes:
collector CDC2D08720D04C1770FAB26FD8527D1009EF51019979D44FF645743DF9C443CF;
qualification0A5283BCB16C0E499C8399862F893448B98AB1F01792B37B26CD99EE9ED91166;
child3B384DF49EF50F3E70FD2D5344C534E5A6A18388548256EAE9E14FB0349FA65D;
newtestsDB011BCC8BBD834B0BEA8AEED460A4FBADF54F4D5971ED746EBE81F1BB7A24FB.
Root ran once:
`pwsh -NoProfile -File D:\cq\c16\e\private-rejected-write-capture\Invoke-RootPrivateRejectedWriteGreen02.ps1 -AdmissionFile D:\cq\c16\e\private-rejected-write-capture\root-private-rejected-write-green-02-admission.json`
Original48637 TERMINAL0, build0/0warnings/0errors,37/37cases/17methods (all prior35retained).
Root checks98current/canonical source,133outputs,21copies and original waits/drains. Six actual
controlled cohorts show2verified,2unconfirmed,1not-attempted and1default-no-property outcomes.
TRX8E16BCF61274485611FD986621D2A2C79C31AC58B918D75804173B2F9CB589FE;
RootproofDC441A45823077C08BD6CD394191A59361060252F1977E52C2B122D19C590145.

Root separately binds all133same binaries and6actualGREEN37receipts into the full664packet;
unbound/false originals and bound-false admission preserved. Original63414 is RUNNING once:
`pwsh -NoProfile -File D:\cq\c16\e\private-rejected-write-capture\Invoke-RootPrivateRejectedWriteComponent02.ps1 -AdmissionFile D:\cq\c16\e\private-rejected-write-capture\root-private-rejected-write-component-02-admission.json`
Normal unfiltered/no-build/no-restore; expectedprior639+new25=664/236methods. No result or full
acceptance yet. Priorfull639/GREEN35/RED/M13 retained. No model/native/M14/GUI/fullqualification
ran. C9 remains5/8 and76/91overall; M13 content origin unknown,07/08dependent, goalACTIVE.
## Optional diagnostic full664 accepted and integrated

Original63414 ended0, originaldotnet21572 birth2026-11-28T21:55:57.5805784Z and originalwait/both
drains completed. Normal unfiltered/no-build/no-restore run:664/664,0failed,0skipped,236methods,
exactprior639+new25/12newmethods.98current/canonical source inputs,133outputs,21copied ownmodules,
6focused receipts and all unique linked result identities verify. Both final independent source
and component evidence reviews accept without required findings; all three P2s are closed.
Correctness also inspected12synthetic cohort artifacts for private bytes/ACLs/settlement/newer
state/dispositions/export canaries. Design confirms scope and truthful status separation.
TRX645B2EB44800001FA6D0F0324137413FD5A5EF610E30F75A7955826D3EC68737;
Rootproof946C83F5DD600F97B0A18EBB738974566215537A5900292A4A997B65086BD5FD;
final-review record4B1533E67146B3F46E853F4E517347ED80244F1F7231E7E6DC5782FF2A492929.

Exactfourfiles committedclean asf1bae72dcd49baa1633db69803da9117da62650c, integrated/cherry-picked
as84e19400ad20a58f7ef0134fdaba0e4ab8e1accc. Fourchanged Gitblobs/physicalfiles and98canonicalbuild
inputs match. Four pre-existing unrelated CRLF-only differences remain unmodified. Fivepending
coordinator documents preserved before integration underD:\cq\c13\evidence\private-rejected-write-integration-20261128:
backupmapping9A704135E9E2ADD56E7DD0F2ACAB444FC19B333103093B134333DED91C397376;
integrationmapping5E163C9062674AD8124E683C996CEBF7415ABB6E0FFA5CAAAFBFF7F9B31BA13E.
Build provenance isGREEN37 atf4cf26f plus exactfrozen diagnosticdiff; full664 reused those133
binaries. Commit/integration did not change tested physical source; this is not a postcommit
clean rebuild or cleanrelease qualification. Fresh fetch confirms mainba6d225 includes8013a32;
originalC checkout remainsclean. Private repository1459285653/push permission verified.
Reviewed development checkpoint publication is next; main is preserved.

M13 remainsfailed at firstcontent, originunknown. No new model/native/M14/GUI/fullqualification,
qualification.json, currentotherplatform/human/wholeC9/release acceptance. Existing qualification
3069/12stages and all failed originals remain preserved. C9stays5/8,overall76/91. GoalACTIVE.
Normal push published reviewed code84e1940 to the approved existing private development branch
origin/codex/c16-owned-file-checkpoint. Direct ls-remote readback matched84e19400ad20a58f7ef0134fdaba0e4ab8e1accc.
Main remainsba6d225; no force push, source reset or original-checkout write. This documentation
commit records the accepted component checkpoint; no native/M14 or new qualification is implied.