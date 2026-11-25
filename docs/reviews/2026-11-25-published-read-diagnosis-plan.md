# Published-request and production-bridge read diagnosis

25 November 2026. Current original clean qualification0d83079 is still live; do not modify
frozen D:\cq\c13\z or start a new full run. Ten completed suites execute2,565:
2,562passed/3failed/0unexecuted. Store325 is pending. All earlier failed runs remain retained.

## Exact observations

App511/2: LiveCohortTests request reads at171 and339 throw sharing IOexceptions on
01-start.request.json and06-run-fixed.request.json. Both direct reads use File.ReadAllTextAsync.
A third request read at290 has the same semantics but passed this run. Original App TRX
SHA25657DCE373BADE22760A9307AABB10D82D8CD859364354A61855E7B454E4836F9B is copied/rehashed.
The test fixture cleanup has already removed both failed request paths; no request bytes
were recovered or fabricated. Existing TRX/stacks/source remain available.

Hooks296/1: ClaudeSourceQualificationTests controlled coding composition expected exit0,
got1 at57. Original TRX SHA256543380A4A7C0EE68548436C2F96F15222132ECF79500C03F3D51C67B0557F834
is copied/rehashed. Capture shows completed CLI, closed child/drained pipes, native success,
one Mind read/write and confirmed recording, but Bridge=null and SourceCaptured=false.
The broad catch retained no exact exception. Matching final signal identities and
Disposed=true do not prove positive live admission. ownersDisposed=null is not proof that
disposal failed. An observer/read/admission/completion or earlier owner-close failure remains
possible. No original IOException or holder is inferred for this case.

64 existing private controlled-run files/54,829bytes were copied and rehashed into coordinator
observed-hooks-failure/private-run; original store/Git trees remain in place and were excluded
from that copy. These synthetic captures are private engineering evidence, not real-model,
human or native-app acceptance.

## Bounded plan accepted by independent correctness/design analyses

First finish and archive the original run. Do not repeat qualification because observation
has not completed. Preserve all original raw JSON/TRX/status/captures and source pins.

App: route only the three private published .request.json test reads through one named
read-only helper allowing FileShare.Read|FileShare.Delete. Preserve cancellation,
UTF8/BOM/read-to-end behaviour and all existing JSON/Expected/stage/nonce/text/null-DACL/
noninterference/closure assertions. Leave production LiveCohortControl completely unchanged,
including Read/Read command admission, retained consumed handles, validation and source/
evidence pinning. Do not weaken command delete/write protection.

Hooks: independently test the production CliBridgeObserver signal reader. Its ReadFinalAsync
still uses Read/Read; OwnedStdioBridge closes/flushed pending bytes before Move. A native
DELETE-held-across-rename controlled RED can establish a separate compatibility defect,
not the historical cause. Change only that reader if proof supports it. Preserve exact
live PID/birth stamp, retained original process/exit task, CLI-settlement-before-stop ordering,
strict bounds/EOF/depth/duplicates/exact fields, ACK truth and refusal of active WRITE access.
No post-exit adoption, process-name discovery, retry, delay or timeout change.

Native tests must use complete closed pending files, hold DELETE-only access over rename,
require old-reader ERROR_SHARING_VIOLATION32 and new exact-content/live-admission GREEN.
An active WRITE-access holder remains refused. These controls are not no-mock acceptance.

Use separate track-owned test/source checkouts after archive. Run the original failed cases,
the affected request/observer/composition checks and full App/Hooks components; obtain both
independent source/component reviews before integration and fresh clean full qualification.
No implementation or focused rerun has started. Historical causes remain unconfirmed.
