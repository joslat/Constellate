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