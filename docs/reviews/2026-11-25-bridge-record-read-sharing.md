# Bridge-record read-sharing repair

25 November 2026. Both independent source/component reviewers accept with no required
correctness/design findings. Integrated commit: 0e48dbbe21d30821e5a8f39c27f060e1a7f587aa.
Fresh full qualification remains required.

A native DELETE-only handle held across publication of a complete, closed identity file
deterministically causes ERROR_SHARING_VIOLATION32 in the old observer. The test-helper-only
FileShare.Read|FileShare.Delete change admits that record; a GENERIC_WRITE holder remains
refused with32. This confirms the controlled mechanism. The historical holder remains unknown.

Private path/Run checks, strict length/EOF/depth/duplicate/schema validation, live PID/birth
stamp admission, original SafeHandle/exit task and positive owned shutdown are unchanged.
No WRITE sharing, retry, delay, timeout increase, post-exit admission or production change.

Native Windows, normal non-elevated PowerShell7, isolated short checkout D:\cq\c13\y,
short TEMP/TMP and existing pinned Relate; no WSL/Docker. Commands against
tests/Constellate.Recorder.Hooks.Tests/Constellate.Recorder.Hooks.Tests.csproj:

- dotnet test -c Release --filter FullyQualifiedName~StandardCliQualificationSharingTests:
  controlled old-reader1passed/1failed, exact32 under DELETE access; new reader2passed/0failed.
- dotnet test -c Release --no-build --no-restore --filter FullyQualifiedName~SyntheticNativeEventsMatchOneActualBridgeHostPacketAndImmutableCanonicalPrefix:
  all3original bridge cases pass against actual pinned Relate.
- dotnet test -c Release --no-build --no-restore:
  full297passed/0failed/0skipped, exit0, empty stderr.

Actual invocations use explicit per-run TRX/results/log paths. Evidence:
D:\cq\c13\evidence\bridge-record-read-sharing. Both reviewers independently reconciled raw
linked outcomes/counters/pins; verified-component.json also seals hashes. Initial missing-
namespace compile attempt and first independent byte-read assertion failure remain retained;
neither counts as intended RED/final GREEN. Byte equality is checked after the holder closes;
live ownership/admission assertions occur while it remains held.

Helper SHA256: 3BF7460D8FEAD35C24E3F9077CEBB977AF6052786057B3342E77C76E28B02E30.
New test SHA256: 32F342560D39C83056723BF2BCA6B8FD576C2917946F4F24E713857610B5FA50.

Original failed d9f980b run and all94sourcefiles/archive remain immutable; see
[plan](2026-11-25-bridge-record-read-sharing-plan.md) for original hashes.
No fresh full/platform, real BYOK, native app visual or actual human acceptance ran.
