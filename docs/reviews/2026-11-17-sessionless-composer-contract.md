# B7 sessionless composer contract prerequisite

Root implements the accepted R6 prerequisite under the user's standing build authority. This
cohort changes the explicit wire/authority boundary, not Store operational file-candidate approval.
It remains within the one B7 startup package.

## Behavior and scope

`HarnessId.None` is appended after existing enum values. It describes only recognized session-null
human words or approval payloads, with an explicit Candidate and no invented proposer/check hints.
Unrecognized/raw, Native, session, bootstrap, file, check, tool and delivery observations reject it.
Existing exact text, timestamp, shape and duplicate-property validation remains in force.

HostIdentity is required independently of the source owner's name, including direct CanProject.
Words/Approval capabilities still determine projection. Public SourceRegistration rejects None
for every mode. No tool, approval route or harness selector is added.

ComposerService and RecordingReplay production code are unchanged. Explicit constructor use
supports None human words; the legacy default and stable retry binding remain Copilot. Replay
retains applied/raw-only None content without gaining ComposerWords or reconstructing missing
source/lifecycle context. The composer port probe contains no graph or approval business logic.
Actual operational candidate existence, fresh revision/head validation and node absence need A's
later real-store implementation and tests. The current Store's legacy proposal lookup is not
claimed to implement that behavior.

## Frozen nine-path cohort

The source is an uncommitted Root candidate atop0bbdb23 when frozen. No schema, Store, App,
recorder, fixture or protected recording change is part of this diff.

| Path | SHA256 |
|---|---|
| src/Constellate.Contracts/SceneEvent.cs |3AAC6916F0C8002926582C09E2748980A220BB7AC15D45392F94BFDD934B678F |
| src/Constellate.Contracts/SceneEventValidation.cs |93FAC59BDC3839B7BE24A5361D6C1D273A60D4B577495B5ECE55B45A0A0DFBEB |
| src/Constellate.Contracts/EventContext.cs |0A7887C697D54EF1371CFF4360AF517744AE7E4CC9B461C5E4E3D2A725B5C08E |
| src/Constellate.Contracts/Ledger.md |F7E05A71AD42365AFE5ACE5E8E7A3F418EEE24D789D44C1FDE6386D4C84DC44D |
| src/Constellate.Contracts/Tools.md |E7909F8762B4FBE560F0DC2298224247C7C53A0F50761D5EEAD37DF9F0E86539 |
| src/Constellate.Mind.Host/MindHostOptions.cs |FBECBE98B571E7329EFF566D60F0B3BBE0012938D37571D44666439742E633E8 |
| tests/Constellate.Contracts.Tests/SessionlessComposerContractTests.cs |7886497253ED6D468687EB421EB9CF316141D290C4905377ADEA5E55EB27A1F5 |
| tests/Constellate.Mind.Host.Tests/SessionlessComposerTests.cs |D3615CC3EC84A504CE0E64BE0C74DCF1B3E35DEBE0280881613DEC1F108F2BDA |
| tests/Constellate.Mind.Host.Tests/RecordingReplayTests.cs |FF579852F95C40DE20C5D0A2F24BBA3A621F223767403666CF9A159E42CA8244 |

## Commands and outcomes

```powershell
dotnet test tests/Constellate.Contracts.Tests/Constellate.Contracts.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~SessionlessComposerContractTests --logger "console;verbosity=minimal"
```

Before implementation, direct original5d0aa9 terminates exit1:9failed,25passed,0skipped. This
includes missing None wire/value support and missing host-identity rejection. No compilation failure.

```powershell
dotnet test tests/Constellate.Contracts.Tests/Constellate.Contracts.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~SessionlessComposerTests|FullyQualifiedName~RecordingReplayTests|FullyQualifiedName~HostFlowTests" --logger "console;verbosity=minimal"
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"
```

The final Contracts freeze operation (chunkee7d17) reports169passed/0failed/0skipped,104ms;
no process remains live.
Earlier Contracts165 green precedes four final strict None alias cases. Focused Host original43295
ends45/0/0,925ms. Full Host original62950 ends208/0/0,12seconds. All operations terminate exit0.
Scoped hashes and whitespace checks pass. These are component results, not a new solution total.

## Reviews and remaining acceptance

Independent design/privacy reviewer `lifecycle_design_review` closes the nine-path prerequisite
with no required findings after reading the frozen diff and adjacent existing seams. It verifies
legacy binding, authority separation, narrow grammar/registration and reuse without another
framework. Independent correctness/privacy reviewer `contract_tool_review` closes with no required
findings after verifying all nine hashes, wire compatibility, grammar/authority/registration gates,
meaningful ingress/port/replay tests and the documented downstream business boundary. Both reviews
are source/whitespace only, with no reviewer tests/build/native/ACL/UI/model action. No process is live.

The nine-path cohort and records are committed at8682a83243a3280cd6cb2568cbeedc70422931f6.
Root starts the full solution command as original95612 and retains that live operation:

```powershell
dotnet test Constellate.slnx -c Release --no-restore -m:1 --logger "console;verbosity=minimal"
```

Original95612 then terminates exit0: all 11 suites, 1,498 passed, 0 failed, 0 skipped. Contracts
has169 and Host208; the remaining counts are unchanged. Memory's one test remains a scaffold.

Root runs `./demo/replay.ps1 -Verify -Moment Passing` as original75055, terminal exit0. Decoded
output has21committed/Applied authored events, onlychat-1 stale, the expected passing24-row check
and exact provenance sentence, and `UiInitialized=false`. Exact child29268 is absent in the
owner-context CIM check. This is authored replay, not execution of a harness or recovery check.

New reviewed-source CI is next. Not run for this amendment: actual file-candidate approval/
publication, stable App restart/clone, actual Copilot/model or native UI. The accepted writer-ignore
checkpoint has separate all-platform1,447-test evidence; it does not yet supply this amendment's
platform acceptance. Downstream use still waits for that check.

The reviewed cohort and evidence are pushed through68b6722921b3b081856760d74caf953f88c1e43a.
Original [CI44007974186](https://github.com/joslat/Constellate/actions/runs/44007974186), attempt1,
is running at that exact SHA: Windows133787784249, macOS133787784243 and Linux133787783901.
All three pass freshness; macOS is testing and Windows/Linux are building at the latest read.
Retain these original jobs. No new platform result is inferred from local1498 or earlier1447 CI.

Those original jobs are now terminal. Root decodes Windows133787784249 and macOS133787784243:
each has11suites/1,498passed/0failed/0skipped, exact source SHA and build/freshness. Linux133787783901
has1,497passed/1failed/0skipped; its single failure is a controlled Recorder cleanup fixture's
500ms acknowledgement wait. Contracts169 and Host208 pass on all three platforms. The overall
run is failure, so this prerequisite's full platform gate remains open. The separately reviewed
[test-only correction](2026-11-17-ahp-cleanup-fixture.md) and new source/A4 code need a changed-source
CI run; the original failure is preserved rather than rerun blindly.

Corrected-source originalCI44013107870 at74bffed now completes success: each OS11suites/1,509/0/0
with build/freshness, including Contracts169/Host208/Recorder585. The prerequisite's platform
acceptance is closed. Existing old-harness recordings/defaults stay unchanged; this still does
not implement file-candidate approval or full source-bound publication.
