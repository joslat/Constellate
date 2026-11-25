# Reviewed Windows published-read compatibility repair

25 November 2026. Both independent correctness and design reviews accept the complete source/
component package with no required findings. Integrated at
facd039bda792b34b9461b2054ffb58c720c2e63 from C179437f and App47bea7a.
Fresh clean full qualification and final artifact reviews remain required.

## Confirmed defect and limits

Native controlled publication proves that a complete closed file, renamed while DELETE-only
access remains held, is rejected by the old FileShare.Read readers with sharing violation32.
App request reads reproduce1pass/1fail; the actual production bridge observer reproduces
2pass/2fail across start and completion. Active WRITE access remains refused after the fix.

This establishes a compatibility defect under a legitimate Windows sharing condition. It
does not identify the original App holders or the exception/holder of the historical Hooks
composition failure. Bridge=null/SourceCaptured=false alone cannot establish that cause.
The original broad catch retained no exact exception; matching final signal bytes/ACKs are
not positive live admission.

The original0d83079 full run remains FAILED:2890executed/2887passed/3failed/0unexecuted,
test exit1; all11suites complete, Store325passes. No later kit/replay stages ran.
JSON SHA256BB7672D656077FB8A8F8BD81E08A25BC381C109E0498BDA4E5D1EC1A888B39FD.
207-file21,428,035-byte archive SHA256
EAFDF7FB43E91E5C10CDE8B51EB01701C5933F9667954692D90694EC5D245744:
every entry/original rehashed, all originals retained. Actual frozen head/status/17pins match.
Raw outer source-after conservativefalse is retained with explicit literal-comparison
bookkeeping disposition; it is not a source modification.

## Exact scope amendment and protected boundaries

The initial H14 notice patch changed the release helper stem only. Qualification now also
requires ONE production C# change: CliBridgeObserver.ReadFinalAsync permits
FileShare.Read|FileShare.Delete for immutable private start/completion signals. Read access,
bounds/EOF/depth/duplicates/exact fields, run/PID/birth checks, original retained handle/exit
task, CLI-before-stop ordering and truthful ACK semantics are unchanged. WRITE is not shared.

App changes are TEST ONLY: three LiveCohortTests request reads use one UTF8/BOM/cancellation-
equivalent reader with DELETE sharing. All old JSON/stage/nonce/text/null-DACL/noninterference/
closure assertions remain. ALL production App command/consumed/source/evidence readers and
their Read/Read pinning remain unchanged. ACL, recovery and newer-user-edit protections are
not weakened. Contracts, ledger writes and human composer approval are unchanged.

Test qualification status gains eight safe primitive observer phase/task/exception-type/
HResult/cancellation fields through the existing trusted observer seam. It records no message,
path, credential or native content, rethrows the same exception, and preserves the2s policy.
This closes the prospective observability gap; it cannot reconstruct historical exceptions.

Future payload comparison MUST allow exactly the reviewed production Hooks source path/
one-flag delta. It must not reuse the earlier blanket no-production-source-change claim.
The notice collector, every old inventory entry and all eight new notice associations still
require actual original/relocated kit inspection; no rights/platform/release clearance follows.

## Verification and independent disposition

Native Windows normal PowerShell7, short TEMP/TMP and existing pinned Relate; no WSL/Docker,
UI or model calls. Actual argument vectors, stdout/stderr/exits/TRXs/source snapshots are in:
D:\cq\c13\evidence\production-bridge-read-sharing and
D:\cq\c13\evidence\app-published-request-read-sharing.

| Command scope | Result |
|---|---|
| Hooks production observer native controls |old2pass/2expectedERROR32fail; new4passed, bothWRITErefusals retained|
| Hooks observer lifecycle/malformed + original composition |22passed/0failed|
| Full Hooks component |301passed/0failed/0unexecuted,exit0,empty stderr|
| App native request controls |old1pass/1expectedERROR32fail; new2passed|
| Original two App failures |2passed/0failed|
| All LiveCohort App checks |24passed/0failed|
| Full App component |515passed/0failed/0unexecuted,exit0,empty stderr|

Commands use dotnet test <respective project> -c Release, exact focused filters or complete
component, explicit TRX/result paths; successful complete components use --no-build --no-restore.
Both reviewers independently reconciled raw linked definitions/results/executions/counters,
successful exits/empty stderr and all five source hashes. No required findings remain.
C/source snapshots and App/source snapshots match the integrated files exactly.

Production reader SHA256174855040715746C0276514DC67CF2501AF9C584FD9215FA3A88D61FD1E9A757.
App test SHA2569BAB9D5A3D1FC9234B51BCCE47C35A836FD3D9E725BAC2815029086959E36439.
Full Hooks TRX DF7A77C766DA29B1A2F721829FDEE211604DE8B775F7E789827BB199CE2B9100.
Full App TRX 8D76BEA1F0B3160FC4CEB6EED682F40B198E450E4138A911BF8860602341959D.

Currentmain fetch verifies1d38139 is still the established ancestor and preserves local files.
Guarded integration preserves all7pending reporting files and matches all5reviewed code hashes.
No publication, new full solution result/kit, real BYOK/native-app/human or final release
acceptance is claimed. Bitdeer catalogue403 and native-control initialization remain separate.
