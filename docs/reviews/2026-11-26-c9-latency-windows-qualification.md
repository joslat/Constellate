# C9 latency: clean native Windows qualification failed

26 November 2026. The original full command completed once with **exit 1** at the
**test** stage. Raw results contain **3,052 executed: 3,044 passed, 8 failed,
0 unexecuted across all 11 suites**. Every failure is in Hooks; Store passed all 325.

The accepted full baseline remains33915cd (3,029 passing tests). The current latency
increment is **not accepted or published**. Overall remains76/91; whole C9 stays open.

## Source, environment and command

- Code:6ecfcdb; clean frozen source:b8b8ace40e4a36612507d0bea3bb283a55deb8e1.
- Detached checkout:C:\cq\c14\v. Original wrapper/owner16516 returned1.
- Native Windows10.0.19045 x64; non-elevated NoProfile shell.
- PowerShell7.6.9, SDK10.0.404, Git2.56.1.windows.1.
- Short TEMP/TMP reapplied as C:\cq\c14\t.
- All61reviewed source pins, clean HEAD/status and source hashes stayed unchanged.
- Disposable Git initialization, symlink creation/read/deletion and durable write/rename
  probes passed at both intended locations.
- Fresh short C-drive paths avoided low D-drive capacity without deleting or moving old evidence.

~~~powershell
pwsh -NoProfile -File tools/release/Invoke-ReplayKitQualification.ps1 -RunSolutionTests
~~~

The source had passed the ordinary409-case Hooks component and both independent source/component
reviews. Its copied four-thread conservative test profile is hash-identical in the clean build;
the failed Hooks TRX has maximum overlap4. Neither component success nor source equality overrides
the clean failures.

## Exact result

| Suite | Passed | Failed |
|---|---:|---:|
| CheckpointLab | 61 | 0 |
| App | 563 | 0 |
| Budget | 247 | 0 |
| Checks | 31 | 0 |
| Contracts | 387 | 0 |
| Memory | 59 | 0 |
| Mind host | 379 | 0 |
| Mind | 6 | 0 |
| AHP recorder | 585 | 0 |
| Hooks recorder | 401 | 8 |
| Store | 325 | 0 |
| **Total** | **3,044** | **8** |

Root independently verifies the complete expected suite census and every unique test,
execution, definition and entry link, with exact outcome counters and zero abnormal/unexecuted
outcomes. The tool truthfully reports SolutionTestsCompleted=false because its test stage
returned nonzero; the raw eleven-suite census above is separately verified.

SDK, pinned Relate acquisition, restore and build exit0. Build has zero warnings/errors.
The test stage exits1. Qualification checks, helper checks, kit build/verification, artifact
failure checks and terminal source-head/source-status stages did not run after this failure.
The outer owner independently verified clean source and all61pins in its finally block.

[Actual qualification.json](C:/cq/c14/v/.relate/native-qualification/d5a3983d159845d79b7bb3bd6f8a6c4e/qualification.json)
has SHA256 D1FB04BF023E625E67B65B3982BC675DD5CDECBF4FE60FE71A0B632ACD3C0520.
The [failed Hooks TRX](C:/cq/c14/v/.relate/native-qualification/d5a3983d159845d79b7bb3bd6f8a6c4e/tests/native_net10.0_20261126023013.trx)
has SHA256 C871A6ED6FEB5D7992B6BB9BB59534322C0C8F80660F838454E9EBA1D6C84142.

## Eight failures and current diagnosis

- Three latency-integration timing modes: expected Closed, actual Unconfirmed.
- RealHostSyntheticWriterRecordsRawFramesOneExactArtifactAndPhysicalClosure: Unconfirmed.
- RealHostInitialAssumptionIsHeadAndItsExactAcknowledgementIsThenRead, Importer and Control:
  Unconfirmed.
- ControlledEvidenceFirstProposerUsesRealHostOwnedBridgeAndCanonicalCandidate: Unconfirmed.
- ControlledCompositionUsesRealHostAndProductionBridgeButNeverExecutesSource, coding=true:
  expected exit0, actual1.

The positively linked controlled-composition capture reports CleanupUncertain,
ChildClosed=true and PipesDrained=false. Native success, recording, one Mind read and one reported file write, plus
bridge identity/exit/disposal/ownership are confirmed. All10frame samples are confirmed;
the journal has19intents and19receipts. A callback entered more than13seconds after the
recorded child exit.

Those linked facts and source control flow support a bounded pipe-completion observation
problem, while the exact wait/catch phase is not directly recorded. Later owner disposal
joins originals and preserves the earlier uncertain result. It must not promote that result
or bypass source-capture guards. The underlying slowdown and any common cause remain
unconfirmed. The seven direct failures assert before retaining safe case-bound facts; their
directories are not attributed by timestamps.

Both independent correctness/design triage reviews withhold integrated acceptance.
[Original source/component reviews, diagnostics and preserved stress counterexamples](2026-11-26-c9-receipt-latency.md)
remain evidence of their stated scope, not a clean acceptance pass.

## Preserved evidence

The failed-run archive retains all original qualification/coordinator files,59Hooks source
files,48actual test modules,7production output files and136positively linked helper files:

- [Failed qualification archive](C:/cq/c14/e/failed-qualification-b8b8ace-d5a3983d.zip):
  304source files plus inventory, SHA256
  91F371C18B7992ED724DEEA95819C4C84909A4D164F84293AAF8D021E1C6C659.
- [All prior latency engineering evidence](C:/cq/c14/e/c9-frame-receipt-latency-preserved.zip):
  1,889source files plus inventory, five positively identified helper areas, SHA256
  61ACE6A9F726F630039DC6A838D16417FF90056CDBAA6CC2064BDE13BC2FB80E.

Every archive entry and original byte was rehashed; embedded inventories match, with no
reparse entries. All originals remain. These sealed areas receive no further writes.
Unknown other fixture attribution stays unknown; the immutable original checkout/runtime
directories are retained. All earlier failed qualification archives also remain untouched.

## Selected next action

A separate short diagnostic checkout C:\cq\c14\d is created from b8b8ace and assigned to the
Track C author. Add bounded, safe, test-only case/facts
diagnostics before the failing assertions, with monotonic sink-entry/ACK spans where needed.
Preserve every original assertion, task, operational deadline and four-thread profile.
A restore/build and frozen actual diff are authorized; no diagnostic test has run. Review
the actual diagnostic diff, then run one affected invocation covering the eight failed
rows plus the companion intentional-failure control (nine rows total).

No unchanged full retry, blanket deadline increase, reduced guard, new cap, model call or native
UI action is selected. Qualification packaging/replay and all later acceptance remain unrun
for this failed candidate. No actual-harness performance, whole C9, H15/D9, new-person,
other-platform, freeze or release acceptance follows. Native input remains held after Escape.

The actual diagnostic diff now consists of four affected test classes plus one bounded test
helper. Root copied all five files for parallel independent source reviews in
C:\cq\c14\e\clean-hooks-diagnostics-v1\root-source-review-v1; handoff SHA256
B297538759FE7C7B7F3E40DE0E5F2D04383B096008A53B5A9626B62B6FEB22A6.
The helper preserves the original sink Task, performs no operational I/O/waits and labels
completion timing as locally observed, including possible scheduling delay. Pre-assert output
is whitelisted; explicit run-directory linkage stays in private descriptors. Build preparation
and final compiled-source binding remain pending. No focused test or source repair is claimed.

### Diagnostic review and runner incident

The diagnostic correctness review accepts the source. Design review found one required P2:
a failed capture parse discarded its known private composition directory. The helper now keeps
that directory and a clearly named parent fallback in private descriptors, with unavailable
facts still null. Both reviewers accept the helper-only fix and all five final source pins.
Frozen v2 handoff SHA256: CA7CB99479F8BD137D48C311AAA49345D4A435AC4CDFF62AB298909A27D92C45.
No production behavior, assertions, deadlines or profile changed.

The first diagnostic build preparation used a retained hard-coded child working directory:
it built old D:\cq\c13\l, not new C:\cq\c14\d. Child34300 exited0, but outer46867 exited1 when
the new checkout had no output to inventory. No test ran and no diagnostic-build pass is claimed.
This preparation error occurred after the qualification failures and does not explain them.

Root independently rehashed all1,889engineering originals and304failed-run originals, plus
both archives: all unchanged. Old L's59source files and Git status are unchanged;16generated
binary/PDB outputs did change and were copied and rehashed for the incident audit. Original
main remains clean at a7506ba, and all31original visual files match. Other old generated obj
changes cannot be exhaustively reconstructed without a prior inventory. No rollback or cleanup
was performed. Audit: C:\cq\c14\e\runner-mistarget-audit-v1\audit.json.

A fresh corrected runner is admitted for one build only after Root read its guards: resolved
child working directory and Git top-level must equal C:\cq\c14\d, and the actual project argument
must be the absolute project in that checkout, checked immediately before Process.Start.
The runner records these actual fields before launch. No old worktree writes or test are
authorized. Build output, drains and compiled-source binding remain pending.

The corrected build completed0 with zero warnings/errors in7.04seconds. Root independently
binds all60before/after/current source pins and48actual modules to their copies and the five
accepted source-review hashes. All55other baseline source files and the copied four-thread
profile remain unchanged. Actual prestart working directory, Git root, absolute project and
all output targets are C:\cq\c14\d. Original process exit and both drains are complete.

Root admits one focused nine-row diagnostic run using the exact five method selectors.
The previous full TRX confirms these cover all eight failures plus the intentional-failure
companion, with no other cases. The runner reuses the actual48compiled modules without
build/restore/settings overrides, preserves all operational budgets and records safe case
descriptors. Root owns the single execution and will verify its original terminal, identities,
source/modules and case links. No result or underlying cause is claimed before it runs.

### Nine-row diagnostic completed: three passed, six failed

Root original59900 returned1. All nine selected cases executed:3passed,6failed,0unexecuted.
TRX SHA256:85E329E7356AC6F2A8353C43AB55AC5C8ACCD82D77D6F593D9DC52CBF395C2D9.
All test/definition/execution/entry identities, exact selected names,60source/48module
before/after/reference/copy hashes and original process/log drain completion reconcile.
All nine safe reports exactly match their explicitly linked private descriptors.

Both independent correctness/design artifact reviews accept the diagnostic collection with
no remaining required diagnostic findings. This accepts its evidence, not the six operational
failures or the product/component/qualification. Every failed result retains CleanupUncertain,
ChildClosed=true, PipesDrained=false, RecordingConfirmed=true, BridgeOwnedClosed=true and
SourceCaptured=false. The two passing positive cases are available/snapshot-unavailable timing;
the intentional native-failure control also passes its unchanged negative assertions.

Four failed cases use real System clocks. Their summed whole-callback times versus ALL
locally observed sink-task spans, including lifecycle calls, are:

| Case | Callback total | All observed sink spans |
|---|---:|---:|
| Initial Control | 12.125s | 0.154s |
| Initial Importer | 13.716s | 0.234s |
| Synthetic writer | 12.913s | 0.310s |
| Proposer | 18.380s | 0.306s |

All frame-derived SourceIds match the correct retained journal and one sink span. Spans have
no omissions, unavailable timings, faults or unobserved completions. These sink spans include
possible observer scheduling delay; they are not exact server ACK latency. They do not
account for most observed callback time. The data narrows investigation toward local recording,
journal validation/publication and scheduling. It does not prove a particular storage/ACL/
scheduler cause or the exact original cleanup wait exception.

Injected frame clocks, null snapshots and null durations provide no actual elapsed totals.
Composition has no injectable sink seam, so its sink duration is not reported, never zero.
Source inspection identifies repeated whole-journal checks as a candidate; any scan counts
derived from code are not profiler observations. The next bounded step measures that local
work while preserving every guard, original task, deadline and immutable uncertain result.
No unchanged full or nine-row retry, production fix, actual model run or native UI action
is selected from these results alone.

### Local validation probe: initial source review findings

The new optional internal aggregate/cleanup probe is source-only; no new build or tests have run.
Correctness review found a required P2 in the new held-consumer fixture: arbitrary admission/result
watchdogs could prevent the intended original10s pipe-timeout scenario. Author v2 replaces them
with positive admission raced against original completion under the existing45s overall token,
with unconditional release/join. Design review found a required P2: cleanup observer delivery
ran before operational result fields were frozen. A callback can allow tasks to advance or
alter consumer state. Capture the immutable snapshot at the original boundary, construct the
original result using unchanged guard order, then safely deliver it. Timeout still forces
CleanupUncertain; no successful-result promotion is proved by this finding.

Root selects a third focused regression: a completed native helper with a callback that changes
an in-memory consumer flag and throws must retain its already-frozen Completed result. Together
with tamper/throwing-clock and held-consumer/late-join protection, the next single invocation
expects four rows including the existing controlled writer. All original production waits,
validation guards, test budgets and ownership remain. Both final actual-source reviews and
Root's actual-target build-runner admission precede execution. No broader retry is selected.

Both final actual-source reviews accept V3 packet177C71DE with all seven pins and amended
brief693893DA. Both required P2 findings are closed. Root independently checks all61current
inputs, seven frozen source copies and54unchanged non-scope files against the prior diagnostic.

Root ran the reviewed guarded build once: `dotnet build C:\cq\c14\d\tests\Constellate.Recorder.Hooks.Tests\Constellate.Recorder.Hooks.Tests.csproj -c Release -m:1`.
Original build54668 exited0; both log drains completed. Build reports zero warnings/errors,
5.02seconds. Actual prestart child working directory/Git root/project equal C14d. All61before/
after/current/copied source pins and48current/copied compiled modules match the reviewed
source and copied normal four-thread profileD22A07B9. Native Windows, non-elevated NoProfile,
short dt/dh paths. Root toolchunk5ddeab and root-build-v1-reconciliation.json retain evidence.

The next single focused invocation is admitted on these exact modules with --no-build and
--no-restore: existing real-Host/Relate controlled writer plus all three new protection Facts.
Four rows are expected, not yet results. Runner671032F3 retains original child/drains and checks
actual C14d target, source/module/profile pins, private descriptor ACL and Relate08F3 before
launch. No ordinary full/component/qualification retry, actual model or UI action is admitted.

### Four-row local probe completed and reviewed

Root original17799 returned0. The single admitted selection ran four exact unique cases,
all passed, zero failed/unexecuted. It used `dotnet test C:\cq\c14\d\tests\Constellate.Recorder.Hooks.Tests\Constellate.Recorder.Hooks.Tests.csproj -c Release --no-build --no-restore -m:1 --filter "FullyQualifiedName=Constellate.Recorder.Hooks.Tests.ClaudeCaptureTests.RealHostSyntheticWriterRecordsRawFramesOneExactArtifactAndPhysicalClosure|FullyQualifiedName~Constellate.Recorder.Hooks.Tests.CliLocalValidationProbeTests"`.
Exact logger/result/watchdog arguments are retained in author-focused-v1/argv.json. Original
dotnet46852 exited0 and both drains completed. Native non-elevated NoProfile with reapplied
short paths, normal copied four-thread profile; no settings/pair overrides. TRX SHA256:
6F0FEF35E97699CF1A5980EEE12AD1285B455BEC34D39C300F56CAA785677B39.

Root and both independent artifact reviews verify all four test/result/definition/execution/
entry identities, all61source/48module before/after/build/current/copied pins, and the unique
writer descriptor against its exact TRX Safe object. Its18frameSourceIds and21sink spans
correlate with21retained intents and committed receipts. Three protection regressions pass:
tamper plus unavailable clock/throwing journal observer; held original and immutable uncertain
result after late join; completed result frozen before an observer mutates consumer state and
throws. No required review findings remain for this diagnostic scope.

| Observed scope in this passing controlled writer | Actual value |
| --- | ---: |
| Full-journal validations entered/completed/timed |105/105/105|
| Failed/unavailable validation timings |0/0|
| Inclusive full-journal total / maximum body |10,048.366ms /257.366ms|
| Ten whole-callback durations, summed |8,904.248ms|
| All21locally observed sink-task spans, summed |362.664ms|
| Eighteen raw-frame-matched sink spans, summed |186.247ms|

The cleanup record actually says pipes/completed, no exception, original stdout/stderr/exit/
start RanToCompletion, stdout/stderr true, captureFailure0 and stopUncertain=false. Writer
result is Closed/Completed with source captured and owned bridge closed. This is measured
successful cleanup in this invocation; it is not an inferred timeout from a duration.

Validation totals include lifecycle/file/end work and overlap callback intervals. They must
not be added/subtracted/divided into an exact common-phase partition or compared as though
the entire10.048s aggregate occurred inside the10s pipe wait. The result establishes substantial
local validation work in this run; it does not decompose ACL/path/read/hash/scheduler cost,
explain prior six diagnostic failures, or repair the eight failed clean-qualification cases.
A narrower local-phase observation remains the next evidence-backed question. No unchanged
full retry, guard removal, deadline relaxation or earlier-result promotion is selected.

Not run: full Hooks, full solution qualification, actual model/harness, native GUI, human/D9
or release acceptance. Overall remains76/91. Accepted33915cd/3,029 remains the clean checkpoint.

Root copied and rehashed the one positively linked writer runtime:68files/11directories,
26,750bytes. The destination received current-user-only protected inheritableFullControl
before any private content was copied. Original manifest had an array.Length aggregate error;
its original bytes remain intact, with an additive hash-bound correction companion. All file
inventory/hash entries were correct, so no runtime recopy or test was repeated.

The entire local-validation-probe-v1 evidence root is now sealed. Root's private sibling archive
C:\cq\c14\e\local-validation-probe-v1-preserved\evidence.zip contains370sourcefiles plus its
embedded inventory (371entries),28,634,220original bytes compressed to10,524,671bytes. SHA256:
3E18AAD0D3DC752213E05C2A16B7BAC2DD2448A436022BADC8BFAA5E08DE02AA.
Every source/archive entry and embedded inventory was rehashed and matches. Original files
remain in place. No further writes under that sealed source root; subsequent probes require
fresh evidence areas. No full/component/qualification retry follows from this archive.

### Selected next measurement: three fixed validation phases

Root selects the two-file internal extension in tracks/C-cli-validation-phase-probe.md,
brief SHA66FDB23C7342F6AD61EE10E8EADCDF46A750CFC31A198032E21F8BC50D3E7262.
Same sole activeC14d worktree; fresh validation-phase-probe-v1 evidence. Only CliOutboxJournal
and its existing new regression file may change. Measure existing catalog/enumeration,
existing per-file requirements at both sites, and existing read/hash loop. Fixed per-journal
memory aggregates, explicit timing-unavailable and nested overlap; no subphase callback/I/O,
new guard/read/await/task, FileStream flag change, cache, deadline change or operational repair.
Both actual-source reviews and guarded Root admission precede one build/four-row invocation.
The original370-file diagnostic root is sealed; it receives no new writes.

Both initial actual-source reviews of E504188F identify the same required P2 scope leak.
RequireFileUnchangedAsync passes the journal phase field unconditionally, but ReadEntriesAsync
also calls that shared method for its manifest. That route is outside the declared whole-
validation boundary. The smallest correction makes context default-null in that helper and
passes the field explicitly only from the existing Core loop. Extend the same first Fact with
a counting throwing clock: the actual intact empty ReadEntries route must leave clock calls
unchanged and produce no diagnostic snapshot before whole validation. No new Fact or test
budget; expected selection remains four. No ledger security failure is claimed by this finding.
Root binds all61current source inputs and two copies, other59unchanged; fresh runner comparison
confirms only new evidence paths/argvhash differ from the proven guards. Build/tests withheld
until the corrected packet and both final source reviews.

Both final phaseV2 actual-source reviews accept handoff1D772092 with no required findings;
the context-scope P2 is closed. Only Core explicitly enables the optional context; the actual
ordinary-reader clock boundary is covered without changing the number of Facts. All61source
pins/two copies and59unchanged non-scope inputs bind. The original guards/17awaits/stream flags
and fixed deadlines are retained.

Root ran the fresh guarded build once: original95287 returned0, child50728 exited0 and both
log drains completed. Build reports0warnings/0errors in6.69s. ActualC14d prestart target fields
and61before/after/current/copied source pins and48current/copied modules match accepted V2;
normal copied profileD22 is unchanged. Root admits one four-row --no-build/--no-restore run
on those exact modules, same writer+three protection Facts. Root48532 is the original live
execution at this observation; results and phase measurements are not yet reported. No model,
GUI, component/full qualification retry or operational repair is selected.

### Phase probe completed: existing file-guard region localized

Root original48532 returned0; originaldotnet17280 exited0 and both drains completed. All four
selected rows passed, zero failed/unexecuted. TRX SHA256:
D10BFFADE3E895F8972655546089D0EAC5831529F6D859F54D5671534166163A.
The exact guarded no-build/restore command and argv5C641C20 are retained in the new phase root.
Both independent final source/artifact reviews accept diagnostic evidence, no required findings.
Root verifies all4unique result/definition/execution/entry links, all61source/48module before/
after/build/current/copied hashes, and one writer descriptor against exact TRX Safe. Ten frames,
18raw sources,21intents/committed receipts/sink spans correlate; both reviewers additionally
verify native source/private snapshot digest against the retained Artifact. No timing gaps,
omissions or pending/faulted observations. The actual-reader clock-boundary regression passes.

| Inclusive observed region | Completed/timed calls | Total ms | Maximum ms |
| --- | ---: | ---: | ---: |
| Whole journal validation |105|11,633.8073|274.1300|
| Catalog/directory/membership/size |105|5,858.9119|131.4661|
| Existing per-file RequireFile, nested in catalog/read-hash |5,999|10,619.1981|14.2992|
| Bounded read/hash loop, including second file guards |105|5,774.6774|150.3800|

Every bucket reports0failed/unavailable. Callback sum9,875.6957ms and all21locally observed
sink spans374.6908ms have different overlapping boundaries; raw-frame-matched18spans190.4966ms.
The actual cleanup observation is pipes/completed, successful stdout/stderr true, start/exit
RanToCompletion, captureFailure0/stopUncertainfalse. Writer result Closed/Completed, child
closed/pipes drained/source captured/owned bridge closed. Current writer15.8825seconds is a
passing observation, not a repaired historical failure.

Most measured validation elapsed falls inside the existing RequireFile boundary. This includes
path/reparse/existence checks, Windows ACL acquisition and descriptor/current-identity/rule
validation, plus any scheduling/preemption within those intervals. No individual API, CPU,
storage or scheduling cause is isolated. File-guard spans nest in catalog/read-hash: do not add
their totals, derive an exclusive partition, or treat11.634s as the elapsed10s cleanup wait.
The prior six diagnostic/eight qualification failures remain unresolved. Full Hooks, clean
qualification, actual model/harness, native GUI, human/D9 and release acceptance were not run.

Next: preserve this positively linked runtime and seal the complete probe. Then select a bounded
measurement inside the existing file guard, retaining every call/order/permission/owner/reparse/
read/hash/size check. No operational repair, skipped guard, identity cache or timeout increase
is selected. Original accepted33915cd/3,029 and overall76/91 remain unchanged.

The positively linked phase writer runtime is preserved once:68files/11subdirectories,
26,754bytes, private owner-only inheritable ACL before copy. Root independently rehashes every
original/copy byte and length. ManifestCE08B2FB records routine preparation/aggregate errors;
none caused a test/source change or recopy, and the final manifest binds the actual bytes.

Root sealed the entire phase probe with a private archive:
C:\cq\c14\e\validation-phase-probe-v1-preserved\evidence.zip,
SHA56C15C2D462D7CA8B280A07A1DCC27B7494A7E649137FA512BAAA2113BA734C8.
350sourcefiles/351entries including embedded inventory,28,333,347source bytes,
10,437,706compressed bytes. Every archive/source entry and embedded inventory matches;
originals retained. No future writes under validation-phase-probe-v1. The next source scope
must explicitly include the shared guard helper before measuring inside its path/ACL/identity
regions. No next implementation/build/test or operational repair is authorized yet.

### Selected next step: measure inside the existing file guard

Root selects tracks/C-cli-file-guard-probe.md, brief1127A95E4B1235D4160EFACB65AB13480CB1CE2A72DA28D52A316B5BCACE5F22.
Only existing ClaudeSubagentHookFiles/CliOutboxJournal and the new regression file may change,
same C14d/accepted1D77 baseline, fresh file-guard-probe-v1 evidence. Three fixed inclusive regions
measure original path/reparse/existence, Windows ACL acquisition and descriptor/fresh identity/
owner/access-rule checks. Optional per-journal context ONLY from whole-validation file guards;
other reader/directory/publication callers stay disabled. Preserve every syscall/check/order,
identity lifetime, read/hash, original task, stream flag and deadline. No cache or repair.

Add one actual disposable ACL/mode tamper protection Fact: rejection with throwing clock/observer,
no repaired newer permission/bytes, immutable earlier snapshots. Unix does not claim Windows API
acceptance. Together with the unchanged held/mutation protections and extended timing-boundary
case, planned selection is writer+four Facts (five rows). Both actual-source reviews and guarded
Root admission precede one build/run. No operational cause/fix or full retry follows from selection.

### Innermost guard probe completed: path region dominates

The original guarded build returned0 (Rootchunkf2f208),0warnings/errors in5.52s. Root verifies
61reviewed source/copy pins and48module copies, actual C14d target guards, normal copied profile.
The one admitted five-row run Root70464 returned0; originaldotnet3548 exited0/bothdrainscomplete.
All5unique result/definition/execution/entry identities passed. TRX SHA256:
D15B6FEEC53064B7476F8AF28CDF9E7717A9BC4ADAB4767AA2711891449D1076.
Both independent final source/artifact reviews accept diagnostic evidence, no required findings.

| Inclusive existing guard region | Completed/timed | Total ms | Max ms |
| --- | ---: | ---: | ---: |
| Path/ancestry/reparse/existence |5,999|8,191.5141|9.0943|
| Windows GetAccessControl acquisition |5,999|1,163.1118|2.8297|
| Descriptor/fresh identity/owner/rules and identity disposal |5,999|132.4141|1.6632|

All report0failed/unavailable. They nest within9,495.5975ms of file guards and10,461.0268ms
whole validation (105calls), so do not add nested totals or infer isolated API/CPU/storage time.
Callbacks sum9,101.2776ms;21sink spans345.368ms,18frame-matched spans171.2396ms. Actual cleanup
pipes/completed, successful true originals, no capture/stop uncertainty; result Closed/Completed,
source captured/bridge closed. All61source/48module before/after/build/current/copied pins bind.
Writer18frameIDs/21sink-intent-receipt links and artifact/private/native source digests verify.

The new permission Fact actually ran on native non-elevated Windows. It added an AuthenticatedUsers
ReadData allow to a disposable manifest while retaining owner access, then required original
validation rejection with failed Windows ACL-validation observation despite throwing clock/observer.
Changed ACL/bytes and earlier immutable snapshot were retained by the passing assertions. Root
read-only witness ECDEE8C7 additionally binds manifest creation to the exact test interval and
observes that added allow and ownerFullControl still present; identity payload is not emitted.
It stores an SD hash, not an ACL restoration. Copying bytes to private evidence will not preserve
source ACL metadata: the witness/source/TRX preserve that fact. Unix branch was not executed.

The measured dominant current region is path work. Source shows StandardCliLaunch.RealPath performs
Path.Exists then File.GetAttributes for each ancestor. A candidate bounded repair consolidates
that pair to one fresh attributes result while retaining every ancestor's reparse check, missing-
tail handling and fail-closed behavior on other errors. No cache, ACL/identity/hash skip or timeout
change is proposed. Microsoft API documentation distinguishes missing-file/directory exceptions
from permission/other failures; Path.Exists also recognizes dangling links, so real dangling-link
coverage is required before acceptance:
https://learn.microsoft.com/en-us/dotnet/api/system.io.path.exists?view=net-10.0
https://learn.microsoft.com/en-us/dotnet/api/system.io.file.getattributes?view=net-10.0
This candidate has no measured speedup or historical-cause proof yet. Preserve the complete probe
before explicitly scoping source/tests for that repair. Prior6diagnostic/8qualification failures,
full Hooks/clean qualification, actual harness/GUI/platform/human/D9/release gates remain open.

Root independently rehashes both preserved fixtures:70files/27,063bytes, writer and positively
bound permission root. Original permission manifest bytes and SD hash still match the safe
witness. Destination copies remain owner-only; source ACL preservation is represented by the
witness, not ZIP permissions. Original source permissions remain unchanged.

The guard probe is sealed in C:\cq\c14\e\file-guard-probe-v1-preserved\evidence.zip,
SHAEE032295E9FC78066AA74E49DAB879017E27A83AAC3BB4A7C0C4CC9A6A24216A.
343sourcefiles/344entries including embedded inventory,28,335,470source bytes,
10,435,904compressed bytes; every source/archive byte and embedded inventory matches. No further
writes under file-guard-probe-v1; every original remains retained.

### Bounded path repair selected after sealing

Root selects tracks/C-cli-path-guard-repair.md, briefB598B36E4FB5055F7302321357A210C605EFC159E4A940EA81695E42E2C339D3.
Only StandardCliLaunch and new StandardCliRealPathTests may change, same C14d/source5581baseline,
fresh path-guard-repair-v1 evidence. Consolidate the redundant existence/attributes pair per
ancestor, keeping each fresh ancestor/reparse check. Preserve genuine missing tails and fail
closed on non-missing errors. No path/ACL/identity/hash cache, guard skip, deadline or stream/
ownership/recovery change. Actual existing/missing/dangling links, link ancestors, newly
introduced links and no-repair tests precede acceptance. No speedup or historical cause assumed.

Both actual-source reviews precede one guarded build/focused run. The planned focused selection
restores all nine historical affected rows plus four protection Facts and Nnew path rows (13+N),
then full normal Hooks413+N only after the affected/artifact gate passes. Integration and a fresh
clean reviewed qualification require full component acceptance. Source/runners are being prepared;
no repair build/tests or integration have run. All milestone/platform/human/release gates remain.

### Path repair affected gate failed:24passed,2failed

Both independent final source reviews accept972CA2B1 and two actual pins65993A18/D6A7C60E,
with all production bytes outside RealPath and other60existing inputs unchanged. Root's guarded
build87503 returned0, zero warnings/errors in6.92seconds. Actual C14d target and62source/48module
before/after/current/review/copy pins, normal profileD22 and no overrides verify.

The one admitted focused run48851 returned1. Originaldotnet52384 exited1, both drains complete.
26unique results/definitions/executions/entries:24passed,2failed,0unexecuted. TRX SHA256:
D9F99DA1FB6B5075BA932C8C06F1EE3690AA74FC8237F1CB6EA5EF4B1238F674.
All13new native filesystem rows and4protection Facts pass. Real existing/dangling leaf/ancestor
links and fresh later-introduced links reject without repair; normal/missing tails accept.
All13declared cases bind unique fixture.json/opaqueGUID roots, and8actual links retain expected
metadata/targets. Five existing targets retain bytes, three dangling targets remain absent.
This is actual non-elevated Windows evidence, not Unix/denied-I/O runtime acceptance.

Two historical rows fail the unchanged expectedClosed/actualUnconfirmed assertion:
- Initial-assumption Control,12.434s.
- Evidence-first Proposer,15.102s.

Both safe facts retain CleanupUncertain,ChildClosed=true,PipesDrained=false,RecordingConfirmed=true,
BridgeOwnedClosed=true. Their LocalJournalValidation/BoundedCleanupObservation are null because
those options did not configure the existing observers, not zero/no-error. Callback sums10.527s/
11.601s are context, not proof of a particular original wait exception. Proposer SourceCaptured=false
and FileWrites=0 are normal for that role and are not labelled a separate source-capture defect.
Seven other historical rows passed, including the intentional NativeFailure negative control.
The writer alone reported105validations/9,127.820ms inclusive, path6,188.525ms and successful
cleanup; unmatched prior runs do not establish a causal speedup or the two remaining causes.

Both independent artifact reviews accept complete EVIDENCE only, no required artifact findings.
Root verifies62source/48module pre/post/build/current/copied pins, all26identities, all9private
case reports against TRX and owned runs,13native markers and8reparse metadata nodes. Full426,
repair/increment acceptance, integration and clean qualification are NOT admitted. Every old
assertion, task and deadline remains. Original48851 is terminal and will not be restarted.

Preserve the known helper/composition/FS roots using regular-byte copies and explicit link
metadata, never following/copying reparse entries. The smallest next diagnostic candidate is
TEST-ONLY attachment of the already reviewed ObserveJournalValidation and ObserveBoundedCleanup
delegates in the initial-assumption/proposer option blocks. Existing handlers only store bounded
snapshots; reporting already emits them. A new explicit scope/freeze/review precedes any build
or rerun; no production redesign, observer API, guard removal or timeout change is selected yet.

The failed path run is now sealed in private archive
C:\cq\c14\e\path-guard-repair-v1-preserved\evidence.zip,
SHAEC6F4436F430C0FDBEF99DAD23A67F0359C418EB8D9B86DB9F130A0FAD2A7683.
902sourcefiles/903entries including embedded inventory,29,280,162source bytes,
10,869,484compressed bytes. Root independently verifies every source/archive byte, all622
regular runtime original/copy files, and8original link metadata nodes. Links were neither
followed nor copied.22positively bound areas comprise9coding/composition areas and13native
roots; no broad composition parent or unbound protection fixture was included. Originals remain
untouched; no future writes under path-guard-repair-v1.

### Remaining-boundary diagnostic selected

Root selects tracks/C-cli-path-remaining-diagnostics.md,
SHA BADFDF8BE88476F429BC5A3DA4C64830E569974CF602B5C1D9797D21EEFFE82A.
Only two existing test files/options blocks may change: attach the existing bounded journal/
cleanup handlers in initial-assumption and proposer fixtures (four assignments). Every production
input, helper, clock, assertion, timeout, original task and ownership behavior remains. Source62,
module48, focused26/full426 counts unchanged. Fresh path-remaining-diagnostics-v1 evidence only.

Keep the exact26-row method context rather than reduce to3newly wired rows: the remaining failure
arose in that selected context, and reducing concurrent methods could mask it. Both actual-source
reviews and Root guarded admission precede one build/run. Preserve any outcome. No production
redesign, new observer API, deadline relaxation, unchanged retry or full426 admission is selected.

### Existing-observer diagnostic: all26passed, historical cause remains unconfirmed

Both independent source reviews accept the four assignments in A2CEDDD8/F18EED09/4EF592A5,
no required findings. All other60inputs and production/helpers/clock/assertion/task/budget/
ownership bytes remain exact. Root's one guarded build returned0 (chunk0911e2),0warnings/errors
in3.31seconds. Actual C14d target,62source/48module/copied pins and normalD22profile verify.
The production Hooks DLL matches both physical retained failed48851 copies exactly:
76E442DBA1DC638DECBAEF110B7D9A10B4A16086A676C0C42BF592D8B18CA3BB.

The one admitted exact-context run50692 returned0; all26rows passed,0failed/unexecuted, original
process/drains complete. TRX SHA256:
01BA08D8285BAD3054E9107A6CD3AEFFD98EA1595E28CACD2DC6DAF6D29CAF53.
Root reconciles the exact prior26names/unique result links,62source/48module current/ref/copies,
all9Safe/private case reports and13native markers/8retained link metadata nodes. No link copy/
traversal or fixture rewrite. Correctness artifact review accepts evidence; final design pending
at this observation. No full426has run yet.

| Newly wired case | Whole validations | Inclusive journal ms | Actual cleanup |
| --- | ---: | ---: | --- |
| Initial Control |125|8,661.0954|pipes/completed|
| Initial Importer comparator |125|8,641.9839|pipes/completed|
| Proposer |120|8,626.4333|pipes/completed|

All3records have successful stdout/stderr true and start/exit tasks RanToCompletion, no exception,
captureFailure0/stopUncertainfalse. All3results Closed/Completed/recording+bridgeclosed; Control/
Importer sourcecapturedtrue. Proposer noSource/FileWrites0 is correct for its role. Each has12
confirmed frames/22unique matched frameSourceIds; no missing/faulted/pending diagnostic sink spans.
Nested path/ACL/journal/callback timings overlap and include scheduling/instrumentation.

Because the production assembly is identical to the preceding failed run, this is current
nonrecurrence with newly visible completed cleanup, not a proven historical timeout branch,
causal speedup or completed repair. Earlier uncertain outcomes remain immutable; no promotion
or timeout change. The current affected/protection gate passes. After both final artifact
reviews and this explicit uncertainty disposition, Root may select one planned full426component
verification on the exact modules to test the broader candidate. Fullcomponent, integration,
clean qualification, wholeC9/H15/D9/platform/human/release acceptance remain unpassed.

Both final affected artifact reviews now accept26/26current evidence, no required findings.
All158observed sink SourceId/Kind/receipt correlations and7native/private artifact digest pairs
verify. The existing observer scope is exactly writer plus newly wired Importer/Control/Proposer;
other five coding cases remain null/unreported.13native markers/eight retained links verify.

Root explicitly retains the uncertainty disposition: identical production bytes mean this pass
is nonrecurrence under current observed conditions, not a historical fix or causal speedup.
Earlier outcomes remain immutable; no timeout/source-result promotion. Current affected and
protection gate passes. Root SELECTS one already planned full normal Hooks426verification as
broader evidence of this source candidate: prior409cases plus4protection Facts and13native rows.
Exact compiled62source/48modules, no new build/restore/filter/settings override, copied normal
four-thread profile and original budgets. Author prepares a fresh guarded runner only; Root
must verify actual target/pins and admit execution. No component result, integration, clean
qualification, model/harness/nativeGUI/platform/human/release acceptance is claimed yet.

Root mechanically verifies the full runner66690261/argv2E1903DF: only fresh full-case paths,
argument hash,426count and admission/terminal labels differ from the proven focused runner;
--filter and its value are removed, all other guards remain. Root admits and starts original
56850 once. Actual wrapper44120/child34364 birth identities and both original drains are
retained. All62source/48module reference pins match immediately before launch; no build/restore/
settings/filter override, normalD22profile. The process is confirmed live, no terminal yet.
Root independently fixes the exact426expected case set before full results: immutable failed
409-case Hooks TRXC871A6ED plus the17new protection/native rows, all unique. No historical case
is dropped. Buffered/empty current logs do not imply a stall or result. Observe the same owner;
no restart, source change or future qualification preparation. Full artifact reviews follow.

### Original full Hooks component completed:426passed, reviews in progress

Original Root owner56850 is TERMINAL0. Original child34364/birth04:59:59.4641296Z exited0
at05:03:03.4407273Z; both retained asynchronous drains completed. All426rows passed with
0failed/unexecuted. Raw TRX SHA256:
1DF0977AEF3216DB45489DE6ED1EF55CA2181D08BDF0D789DE973B0992067FE0.
Root independently verifies exactly409historical baseline names plus17new rows fixed before
the original terminal,426unique names/testIds/executionIds and1:1definition/result/entry links.
All62source/48module before/after/build/current/copied pins and normalD22profile are exact.
Actual native Windows/non-elevated/NoProfile environment and unchanged command bind.

Root receipt root-full-hooks-v1-reconciliation.json SHA
8FEBF62C9146B8B75FD7BE3320C182900E6316FFCF6A146E5CCCA5D75993FF7E
also verifies9safe/private coding descriptors and13real native filesystem markers/eight original
link metadata nodes without link traversal/copying. Both independent final component artifact
reviews are in progress. Full source remains frozen; no integration or new clean qualification
has started. The earlier failures and exact production-byte nonrecurrence distinction remain.
### Component accepted and source integrated for a fresh clean qualification

Both final independent correctness and design/source/artifact reviews accept this bounded
candidate and current native Windows Hooks component, no required findings. Each independently
verifies426unique complete results and exact409baseline+17new coverage,62source/48module
bindings and physical copies, normalD22profile/no overrides, original exit/drains,9safe/private
reports,158sink/receipt correlations,7native/snapshot digest pairs and13actual native fixtures.
Eight positive coding cases close successfully; the deliberate native-failure companion remains
Unconfirmed as expected. Proposer has no source by role. All four configured cleanup snapshots
report completed/drained originals; the other five remain unreported.

Command executed once from C14d:

    dotnet test C:\cq\c14\d\tests\Constellate.Recorder.Hooks.Tests\Constellate.Recorder.Hooks.Tests.csproj -c Release --no-build --no-restore -m:1 --logger "trx;LogFileName=checks.trx" --logger "console;verbosity=normal" --results-directory C:\cq\c14\e\path-remaining-diagnostics-v1\author-full-hooks-v1 --blame-hang-timeout 5m --blame-hang-dump-type none

Output: Test Run Successful; Total tests426; Passed426; Total time2.9959Minutes.

Root privately preserves both current focused/full runs:44positively bound areas,1,258regular
files/738,834bytes/214regular subdirectories and16original metadata-only links. All original/
copied regular bytes and link metadata verify independently. Private source evidence is sealed
in C:\cq\c14\e\path-remaining-diagnostics-v1-preserved\evidence.zip,
SHA01E53486F7070879495A36C6EF46BF57BBC85099AE4FA619A369CCC7CD3F600A.
1,683sourcefiles/1,684entries including embedded inventory;45,194,881source bytes/
16,710,541compressed bytes. Every original/archive member and embedded inventory verifies.
No future writes under path-remaining-diagnostics-v1. All earlier sealed failures remain.

Root commits only the13reviewed source/test paths as07d9d4ec746e90fc3844986a28d66a153929064b.
Fresh approved-remote fetch still resolves maina7506ba; it is an ancestor. The isolated
coordinator fast-forwards fromB8to07d9d4e. All62reviewed source bytes match; all10pending
coordinator documentation files were copied before integration and remain byte-identical.
Original C:\git\Constellate remains clean and unchanged; no publication yet.

Root accepts this source/component gate and selects one original full clean qualification of
the documentation-frozen integrated candidate. Reapply short TEMP/TMP in its new non-elevated
NoProfile shell; disposable Git initialization, actual symlink creation/read/deletion and durable
flush/rename/read checks must pass in both intended locations first. Do not modify or reuse the
failed C14v checkout or its qualification. No new full qualification has started at this record.
Unrun: fresh integrated qualification/replay, actual models/harness, native GUI interaction,
Unix/macOS current-source execution, human/D9/whole-C9/release acceptance. Historical cause,
exact old cleanup boundary and causal speedup remain unconfirmed.
### New original clean qualification is running on0dd4c93

Documentation freeze0dd4c9347d827a28fc5a8b02d6bff0a0c8b84400 contains reviewed code07d9d4e.
New detached clean C:\cq\c14\w matches all62accepted Hooks inputs byte-for-byte and the normal
D22source profile; frozen progress -Check passes.65unique qualification pins are the prior61
union the13reviewed paths (four new pins). Every65pin matches coordinator and clean checkout.
Independent verifier/archiver are mechanically adapted only for3069total/426Hooks/65pins/head;
inverse substitutions restore prior scripts exactly. Root fixes the expected eleven-suite
3,069-ID/name population before launch: all3,052prior IDs retained plus17new protection/native
rows. Truncated theory display names retain their distinct IDs and name multiplicity.

Root mechanically admits runner0653A9C003C2A2D6CA1E932C34C52043970F7A6494DCA935FF877EAFCB6C419E,
then launches original unified owner32150 once with actual tool working directory C14w.
Fresh same-shell preflight at05:27:39Z passes native Windows/non-elevated/NoProfile, SDK10.0.404,
PowerShell7.6.9/Git2.56.1; TEMP/TMP=C:\cq\c14\wt and CLIhomewh. Both intended locations pass
disposable Git-init, actual symlink create/read/delete, durable flush/rename/read and confined
probe deletion. No parallel/settings overrides. Existing post-result test descriptors write only
to a fresh current-user-only private destination. Original full command remains:

    pwsh -NoProfile -File tools/release/Invoke-ReplayKitQualification.ps1 -RunSolutionTests

Actual raw evidence:
C:\cq\c14\w\.relate\native-qualification\05e66a777445472c97c51b21fe46f189.
Coordinator evidence: C:\cq\c14\e\qualification-0dd4c93-windows.
SDK/Relate/restore stages have returned0; original full run remains active, no complete result.
Root alone observes32150. No restart on observation timeout, no writes to W, source/case changes,
unrelated tests or publication during qualification. Failed B8and all older archives remain.
Original clean build returned0 with0warnings/errors in68.84seconds. The physically copied
normal Hooks profile remains D22A07B99DBEEEF7ED807ADA282594EEC015010951E18DA2290BD9227A4B92FC.
Root retains62reviewed source copies and48freshly built module copies during the original run;
root-built-hooks-snapshot.json SHA55DFDFD7E993647524AF134679A59E77B2D41E3CA97C351EBBFD236C68700CD3
binds their exact hashes for later terminal reconciliation. No extra build/test ran.
The first completed suite is CheckpointLab61/61/0failed/unexecuted. Remaining ten suites and
full test/replay/qualification result are pending; no final acceptance or count promotion.
Original32150 remains live. Six completed suites now pass1,348/1,348 with0failed/unexecuted: CheckpointLab61, App563, Budget247, Checks31, Contracts387, Memory59. Host/Mind/AHP/Hooks/Store and later qualification stages remain pending. These are partial observations, not final qualification acceptance.

Original32150:8/11complete,1,733passed/0failed/unexecuted. Host379/Mind6 nowpass, joining previoussix. AHP/Hooks/Store and later stages remain pending; no final acceptance.

Original32150:9/11complete,2,318passed/0failed/unexecuted. AHP585nowpasses. Hooks426/Store325 and later stages remain pending; no final qualification acceptance.

Original 32150: 10 of 11 suites complete, 2,744 passed, 0 failed or unexecuted. All 426 Hooks cases now pass in the original full clean qualification context. Store 325 and later stages remain pending. Both independent final integrated artifact audits are underway; no final qualification acceptance or historical cause/speedup claim.

### Verification finding: App v3 IDs change with the clean checkout path

The independent correctness audit finds all 563 current App raw test IDs differ from the
preserved baseline. The original expected-set file (SHA 91226EA8) remains unchanged. Root's
initial assumption that every suite's raw IDs remain stable across checkouts was incorrect.

All 563 App logical cases match exactly by display name, class, method and adapter, with no
missing or extra cases. Every current ID, execution, definition and test entry is unique and
correctly linked; all 563 outcomes pass. App source is unchanged between B8 and 0dd4c93.
The other suites continue to require exact baseline ID/name pairs.

The pinned [xUnit v3 3.2.2 implementation](https://github.com/xunit/xunit/blob/v3-3.2.2/src/xunit.v3.common/Utility/UniqueIDGenerator.cs)
uses the assembly path in its assembly ID when no .uniqueid override exists; descendants
include parent IDs. Both physical App directories lack that override. Their actual common
library is identical, SHA E4175BC165D01B9828ACDC996776370ADF4F8D0A5865E75EC9DED17FB70258A9,
version 3.2.2.0. Root invokes only that common library's pure assembly-ID calculation: changing
the V path to W changes the computed ID. No App/test assembly was loaded or test rediscovered.

Additive proof: root-app-v3-path-identity-proof.json, SHA
D63E8C6FF7671AD8477A9D6CCC580A4B5171772CE792865F562AB4FA01B4FDDC.
Additive 563-case reconciliation: root-app-v3-identity-reconciliation.json, SHA
7F443F36AC455F8C031C4CF4CE91C1F39A947BBC9624DC4BA4E3795164EFFA9D.
Both live under the current qualification coordinator. The original expectation/results are
preserved. Root corrects this App-only cross-checkout metadata assumption and retains exact
logical coverage and strict within-run linkage. The two independent final audits include this
disposition. No source/test change, qualification retry, skipped-case allowance, date-gate
change or historical product failure/cause/speedup claim is involved.
All eleven original solution suites now pass: 3,069 executed/passed, 0 failed or unexecuted.
Root independently verifies every expected logical case, unique result/definition/execution/entry
link and all 110 source/module original/copy hashes. The other ten suites retain exact 2,506
ID/name pairs; App's 563 exact logical cases use the explicitly reviewed path-identity correction.
Receipt root-solution-case-reconciliation.json SHA
52753369BB1EB89B0DD11731515B7D87A98401CC327087A5CD0DFA25A1E08E0C.

Both independent reviewers accept the App-only metadata finding disposition with no logical
coverage or within-run identity waiver. Qualification regressions13/0, helper regressions113/0,
native kit build and relocated kit verification have also returned0. Nine of twelve original
stages pass. Original32150 remains active in native failure checks; final source guards, original
terminal, independent verifier/archive and both final integrated acceptance conclusions remain.
### Original qualification complete; archive independently verified

Original owner 32150 returned terminal 0; all 12 original stages returned 0. Actual JSON:
C:\cq\c14\w\.relate\native-qualification\05e66a777445472c97c51b21fe46f189\qualification.json,
SHA256 6DBEE707B8849BDE3DBD607D3A4EAF3B1C2A19376EE5FE3F82C9AF0AACB0B139.
Source 0dd4c9347d827a28fc5a8b02d6bff0a0c8b84400 is clean and all 65 pins remain unchanged.
3,069/3,069 tests pass across 11 suites; qualification/helper/native failure checks are 13/113/21.
There are no failed current stages. ReleaseReady, NativeGuiAcceptance and NewPersonAcceptance
remain false. This command did not execute an actual model/harness or native interaction.

Independent verifier 10227 returned 0. Both 642-file inventories, 314 build inputs and 7 public
inputs match. The authored 21-event and store-recorded 22-event routes each verify 24 rows,
exact words, stale holders, provenance and original-child absence with UI initialization false.

Current Hooks artifacts are preserved from 22 positively bound areas: 629 regular files,
107 regular subdirectories, 369,424 bytes and 8 original metadata-only links. Root independently
checks every original/copy byte and original link fact. Manifest SHA A4B655BB8A3BB152D9440C1D56D9028D823541CA3DB0C042C16EFA8073ABCD81.

Archiver 99344 and the separate archive verifier 18102 returned 0. Private archive:
C:\cq\c14\e\qualification-0dd4c93-preserved\evidence.zip,
SHA256 60A4E7AEAFB36DBC593785E3A292FB965E7EA8B4B2BFE6F0A11B2CB7CC6802E5.
2,814 source files / 2,815 entries including embedded inventory; 2,179,163,802 source bytes,
824,476,550 compressed bytes. All current source/member names, lengths and hashes and embedded
inventory bytes match independently. All six evidence areas are sealed; no further writes to
the raw qualification, coordinator, relocated kit, replay, failure or publish-build roots.
Original files, current actual PublishBuilds witnesses and every earlier failure remain.

Both final integrated audits are completing their archive checks. Final acceptance/publication
remain pending those conclusions. The whole C9 task, native H15/D9, actual current other-platform
execution, human acceptance, formal freeze and release gates remain open. Historical cleanup
cause and causal speedup remain unconfirmed.
### Final independent acceptance

Both separate final reviewers accept the frozen 0dd4c93 Windows engineering qualification
(code 07d9d4e) and complete preserved evidence, with no required findings. Each independently
verifies all 3,069 logical cases and within-run links, all 65 reviewed pins, 62 source/48 module
originals and copies, both 642-file kits, 314 build inputs, seven public inputs and direct replay/
refusal witnesses. Each rehashes every archive member and all six current source areas:
2,814 original files, exact 2,815 unique entries, byte-identical embedded inventory, zero reparses.
The current nine actual PublishBuilds files, including intentional native-failure exits and the
file-shaped obstruction, are retained. These are successful negative checks, not failed stages.

The final original runtime checks pass independently: all 629 original regular files and their
copies, 369,424 bytes, eight unchanged literal link targets (five present/three absent), nine
case/run/descriptor/Safe-report bindings and 13 explicit native fixture identities. Links are
represented by metadata and original nodes remain intact. The App-only identity finding is
closed with original expectations and results unchanged. No other required finding remains.

Root accepts this bounded Windows increment. Current command result: exit 0; 3,069 passed,
zero failed or unexecuted; all 12 stages passed; no failed current stages. All original failed
runs and historical cause uncertainty remain. This is current operational verification of
the reviewed candidate, not a historical cleanup-cause or causal-speedup proof.

Publication to the standing approved repository/main follows this accepted record. The original
checkout is still clean at a7506ba, and a fresh pre-publication guard binds all 31 ignored native
visual-evidence files. Normal non-force publication and a guarded fast-forward must preserve
all qualified inputs, original local work and screenshots. No native launch or interaction ran.

Still unrun/unaccepted: current-source Unix/macOS execution; actual model/harness and native GUI
joint acceptance; human/new-person acceptance; D9 usability/design score; whole C9 lifecycle/tool
hooks and Git file attribution; formal feature freeze and final release. Overall stays 76/91,
H15 stays held after Escape, and the persistent delivery goal remains active.
### Reviewed publication completed

Fresh fetch confirms approved main was a7506ba and an ancestor of the accepted candidate.
A normal non-force push publishes d1533ed3bd969a70c7bc51e790cb1a311004fe42 to the established
private repository/main. The remote head is verified. Only the four accepted record files
differ from qualified 0dd4c93; every 314 build input, seven public input and 65 curated pin
remains byte-identical.

Original C:\git\Constellate was clean at the guarded a7506ba before a fresh fetch and exact-head
fast-forward to d1533ed. It is clean afterwards; all 31 native visual-evidence files and all
65 qualified pins match. Nothing was stashed, reset or force-pushed. No GUI launch/input occurred.
The publication proof lives outside all sealed evidence roots:
C:\cq\c14\e\publication-0dd4c93\published-build-and-original-fast-forward.json.

The documentation follow-up preserves these qualified inputs and records this actual outcome.
This bounded source/component/Windows-qualification increment is closed and published.
Whole C9 remains active for the next reviewed lifecycle/tool-hook or Git-attribution increment.
Native H15/D9 and actual other-platform/human/freeze/release gates stay open.