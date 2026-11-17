# Windows publication integration repair

## Failed gate

Original [CI44029394578](https://github.com/joslat/Constellate/actions/runs/44029394578), attempt1,
completed with failure at `a747bfcfad45155fb77fdc275b0083ae4e0ec49c`.

| Platform | Passed | Failed | Skipped | Job |
|---|---:|---:|---:|---|
| Windows | 1,536 | 32 | 0 | 133857384316 |
| Linux | 1,568 | 0 | 0 | 133857384006 |
| macOS | 1,568 | 0 | 0 | 133857384414 |

Each platform reports all11 suites. Linux/macOS additionally confirm build0warnings/errors
and dashboard freshness. Windows failures are Store28, Host2 and App2. Most exports return
Conflict where success is required; later boundary probes often are not reached. One native
pipe-closure case and missing-publication readback require separate attribution. Do not assume
all32 failures have one cause. Debugger attach failure is separately unconfirmed as a cause.

Exact test command from CI:

```powershell
dotnet test Constellate.slnx --configuration Release --no-build -m:1 --blame-hang-timeout 5m --blame-hang-dump-type none --logger "trx;LogFilePrefix=ci"
```

The original failure stays recorded. Prior local coverage and Linux/macOS success do not
override it; B7's integration gate remains open and its next increment waits.

## Owned diagnosis

The Store owner works only in its source/tests and component note, in `.worktrees/store`,
branch `track/store-windows-publication`, based on clean `e23f407b230e62dabb36ef821ae06825583f4542`.
The prior publisher branch remains preserved. No other component or caller repair is assumed.

Current hypothesis: exact Windows access-policy roundtripping may reject inherited policies
before publication. This is not yet an established CI cause. Original owner operation58257
terminates exit1 with0passed/3failed in20seconds: existing inherited root, concept-directory
and configuration policies all turn expected successful export into Conflict under unchanged
production guards. An initial compile-only fixture error is excluded from RED evidence.
The owner retains the operation output/TRX. Original74192 then terminates exit1 with the same
three failures and locates the first rejected setter readback: expected control32772 becomes
33796 (only AUTO_INHERITED1024 added), while the full ordered raw ACL is byte-identical with
three entries. Root, concept directory and configuration file all exhibit this difference.
No intent or rename is reached. Diagnostics contain fixed scalars only, with no paths,
identities, descriptors, rule words or tokens. This confirms an actionable local defect;
it does not yet establish identical CI causation.

The proposed correction is limited to the stage-setter readback: permit the exact original
descriptor or this single measured metadata addition on an unprotected legacy policy, requiring
all other control flags and ordered raw ACL bytes to match. Source/preflight/displaced checks
remain strict. Both independent reviewers are assessing the proposal; negative-policy and
source-metadata-race regressions are required before acceptance.

The owner's first corrected run20379 terminates21passed/0failed/0skipped. After adding real
source-policy races, original29261 terminates27/0/0. Those cases change root, concept-directory
or configuration policy at IntentCommitted and BeforeRename; strict source/displaced checks
still reject the change. The owner adds original-receipt retry and default ambient-policy
coverage, then starts affected operation63572 with durable windows-publication-affected.trx.
Original63572 now terminates exit0:55passed/0failed/0skipped,214.2967seconds by TRX timestamps.
It covers28 Windows access cases,22 publisher cases and five existing export/integrity cases.
Windows-only bodies return at platform guards on Unix; a Unix runner pass does not prove those
Windows bodies executed.

## Frozen correction and final reviews

The owner freezes `26894b7a2498e9d7009f710300f2fe83010cf0dd` on the isolated repair branch.
Exactly three files differ from its clean `e23f407` base:

| File | SHA256 |
|---|---|
| src/Constellate.Store.Relate/MindPublicationAccess.cs | 2B8C63541A626FC97778E18FAF4A98395502F9FE61CA7D4A5A8722E2CC2F0355 |
| tests/Constellate.Store.Relate.Tests/WindowsPublicationTests.cs | 2A9FEB60BD2E35B3D630C03D56C724A16955AF0662821EB34F6729EB0A254810 |
| src/Constellate.Store.Relate/MindPublisher.md | DF5C242429452BBF2860062B6AF68526097454B221EE053B84E63E0529636DA5 |

The owner reports clean tree/index, correct scope and whitespace. Other publisher/source/schema
code is byte-unchanged. Root separately verifies that Main's source/tests/CI still equal that
base, so its newer progress commits introduce no source divergence. Root independently checks
all three full hashes and the saved affected TRX:55executed/55passed/0failed/0error/0timeout/
0notExecuted, outcomeCompleted.

Both final read-only source reviews now close at26894b7 with no required findings. Correctness
verifies the narrow predicate, unchanged source/displaced guards and original-receipt/canonical
recovery with later-policy preservation. Design/privacy verifies cohesion, unchanged buffers,
stage-only calls, complete negative/race coverage and fixed internal diagnostic facts without
public API or Host coupling. Both verify exact scope/hashes/whitespace and perform no runtime
actions. The owner is authorized to run the complete Store suite once on frozen code/tests.
Original51560 terminates exit0 on rebuilt clean26894b7:145passed/0failed/0skipped,
215.9078475seconds by TRX timestamps. All28 Windows cases and117 existing cases pass, including
both readback cases. Root independently reads145executed/145passed/0failed/0error/0timeout/
0notExecuted, outcomeCompleted. Code/test hashes and the protected schema remain unchanged.
Durable windows-publication-reviewed-full.trx/log/exit files agree.

The final owner child `39065798cdbc9759133c9b075db14c018cc23858` changes only the evidence note
from reviewed26894b7; its note SHA is3D526ED12E24E3F7C948AFD789C71D05DCE793DE8C0B63F2A30AED6C546660B6.
The local repair gate is accepted; earlier failed CI causation remains unproved.

## Coherent Main integration

Root restores only the accepted three paths from39065798 into Main after full Store passes.
The entire staged src/tests/fixture/demo/CI content equals that accepted tree. All three repair
hashes and protected schema match. Both independent read-only handoff rechecks close with no
findings: index/working source equality, scope, hashes, note-only child and whitespace verified;
no Core/Contracts/Host/App/fixture/demo/CI drift or new caller behavior. Neither reviewer executes
tests or runtime actions.

`dotnet build Constellate.slnx --configuration Release --no-restore -m:1 --verbosity minimal`,
original53452, terminates exit0:0warnings/0errors,21.21seconds. Log and exit file are retained
under ignored `.relate/windows-publication-integration`.

Original26246 now runs the complete solution on this unchanged integrated source:

```powershell
dotnet test Constellate.slnx --configuration Release --no-build --no-restore -m:1 --blame-hang-timeout 5m --blame-hang-dump-type none --logger "trx;LogFilePrefix=windows-publication-integrated" --results-directory .relate/windows-publication-integration/full --logger "console;verbosity=minimal"
```

Retain that original operation through terminal; unique full.log/full-exit.txt and per-suite
TRX results are retained. No integrated test outcome is inferred from owner145 or the build.
Authored replay and reviewed changed-source platform verification follow the terminal result.

During the same original26246, six suites now complete with0failures/0skips: Fixture61,
App313 (6m37s), Budget72, Checks31, Contracts169 and Memory1scaffold. This is647 passing tests,
not a full-solution verdict. Both previously failing App export cases pass locally in that
complete313-test App suite. Host is currently active; remaining suites, the operation exit,
replay and changed-source CI still precede acceptance. Do not combine owner145 with this
partial run or relabel it as a successful full command.

The same original26246 subsequently completes Host209, Mind6, Recorder585 and Hooks4, all
0failed/0skipped. The two former Host export failures pass locally. Ten completed suites now
total1,451passed; Store is the final active suite. The original command has not yet terminated,
so neither that partial total nor the prior owner145 is a full integration verdict.

## Terminal local integration and authored replay

Original26246 terminates exit0 with all11 suites:1,596passed/0failed/0skipped. Root reads all11
saved TRX files independently: every outcomeCompleted, totals equal passes, no failures/errors/
timeouts/notExecuted. Exact counts are Fixture61/App313/Budget72/Checks31/Contracts169/
Memory1scaffold/Host209/Mind6/Recorder585/Hooks4/Store145. The final Store suite completes in
3m32s. This is one successful complete solution command, not the earlier combined1,568 result.
The original failed local run and failed CI remain historical evidence.

`./demo/replay.ps1 -Verify -Moment Passing`, original80478, terminates exit0 on the same source.
All21 authored events have committed receipts and Applied projection; onlychat1 is stale.
The passing check has24 rows/no missing rows and the expected chat4/ctx-import-02/checkpoint-r2
trace to the exact user sentence. UiInitialized=false. Normal-owner CIM confirms exact owned
Relate child72348 absent. Root rechecks staged and working source/tests/fixture/demo/CI equality
with39065798 after tests and replay; no drift or unexpected untracked source appears.

The approved destination remains private joslat/Constellate, default branchmain; origin matches
the approved URL. Reviewed commit/push and a new exact-commit platform run follow. No actual
Copilot, model-source capture, native/manual UI, file approval or full B7 acceptance is claimed.

The final metadata/display recheck closes with no required findings: one complete1,596-test
run and authored replay are distinct from failed prior CI; queued/running platform counts say
not reported until actual results exist. Generated HTML matches its template/data, and Node
vm.Script parses its executable script. No browser/native UI or reviewer runtime operation ran.

## Reviewed push and original changed-source CI

Root commits the reviewed correction and evidence as `a183022e1d5fa94a13c2977b10e9c08102b068d0`
and pushes without force to the approved private main branch. The tree is clean before push.
Original [CI44037091547](https://github.com/joslat/Constellate/actions/runs/44037091547), attempt1,
now completes with failure at that exact SHA after the push event:

| Platform | Original job | Current observation |
|---|---|---|
| Windows | 133882473811 | Failure:11suites/1,577passed/19failed/0skipped |
| Linux | 133882474232 | Success:11suites/1,596passed/0failed/0skipped |
| macOS | 133882474382 | Success:11suites/1,596passed/0failed/0skipped |

Retain this original run and jobs. This is a new corrected-source run, not a retry of failed
44029394578. Local1,596/replay and both source/handoff reviews pass, but all-platform acceptance
is not accepted. No later B7 increment starts while this integration gate is open.

Decoded original Linux133882474232 logs confirm exacta183022e1d5fa94a13c2977b10e9c08102b068d0,
all11 suites/1,596passed/0failed/0skipped, build0warnings/errors and dashboard freshness.
Counts match Fixture61/App313/Budget72/Checks31/Contracts169/Memory1scaffold/Host209/Mind6/
Recorder585/Hooks4/Store145. Windows-specific guarded bodies are not native Windows evidence
on this runner. Decoded original macOS133882474382 logs now also confirm exacta183022,
all11 unique suites and expected counts/1,596/0/0, build0warnings/errors and freshness.
Original Windows133882473811 now terminates failure with all11 suites:
1,577passed/19failed/0skipped. App has311passed/2failed, Store128passed/17failed; Host now
passes209, and all other suites pass. This is a terminal assertion failure, not an observation
timeout. The measured stage repair is retained, but this integrated build is not accepted.

## Remaining Windows refusal: follow-up diagnosis

Most remaining assertions expect Succeeded but get Conflict, or never reach later publication
probes. The new default-ambient case reports exactly `owned_publication_access:null`: no stage
setter difference was captured. That does not identify whether refusal precedes that setter
or occurs at a later guard. Do not attribute all19 failures to one native transition.

The four actual-child restart boundaries, unprotected policy preservation, existing concept/
nested notes, source-branch guards, dirty-source recovery and two App export cases remain open.
The prior native readback and Host failures now pass. Original a747/32 and a183/19 failures
are preserved separately; neither local1,596 nor two successful platforms overrides them.

Root prepares clean `.worktrees/store`, new branch `track/store-publication-guards`, based on
`e84b96ae796dc8bad4b457cf138528b7efd52378` whose source equals pusheda183022. The previous39065798
repair branch stays preserved. The Store owner diagnoses the earliest real guard with fixed
phase/category/control/count/equality facts only; no paths, words, SIDs or raw descriptors.
Source/preflight/displaced checks stay strict pending measured evidence. No global ACL change,
Host/App/Contracts/CI edit, unchanged CI rerun, model/UI or reference-project operation is authorized
by this bounded repair assignment. A genuine owned RED and smallest correct repair, review,
affected/full and changed-source integration evidence precede acceptance.

The owner's first bounded native move fixture now terminates exit1:2passed/1failed in382ms.
Under an owned unprotected legacy checkout, the source policy is positively unchanged just
before Directory.Move; moving it to the private backup changes control32772 to36868
(Protected4096 added). ACE count stays6, but the ordered raw ACL differs. Ambient/current and
legacy-source-under-current-parent controls pass. This is a genuine own-move observation,
not yet a real publisher guard reproduction or proof of the CI cause. Exact operation/command
and durable artifact details will be added from the owner; no repeat run is requested.

The native move filter is FullyQualifiedName~OwnedDirectoryMoveRetains, with retained
`.relate/publication-guards/guard-before-move.trx/log/-exit.txt`; that direct terminal operation
has no numeric session ID. Root independently reads its3executed/2passed/1failed result.

The real publisher now reproduces a first refusal: original59218 terminates exit1,
0passed/1failed in6seconds, filter FullyQualifiedName~PublicationFromAnOwnedUnprotectedLegacyCheckout.
Its retained legacy-checkout-publication-red.trx/log/-exit.txt reports DisplacedAccess15,
AccessMismatch4, root controls32772 to36868 (+Protected4096),6ACE/lostInherited6/gained0,
other raw ACL bytes unequal, and no stage setter mismatch. Source/pre-move checks passed.
Root independently reads the failed1-test TRX. This identifies a controlled publisher defect;
it does not establish the precise original CI descriptor shape or attribute every failure.

Native checked-backup-parent qualification then reports3passed/1failed in444ms. The new
separate checked-parent case passes exact creation readback and full displaced-source SDDL;
the retained old private-parent counterexample is the sole failure. Root independently reads
its4-test TRX. The design keeps the outer GUID envelope private and uses a separate empty
displaced parent; sharing the stage parent could propagate recovery setters into a backup.

The first actual creation candidate36829 terminates2passed/3failed. The legacy publisher
case passes, but creation on the ambient shape clears only the parent's AutoInherited flag:
33796 to32772, ordered ACL equal6/6 and all other controls equal. The next bounded candidate
copies the original parent descriptor, deliberately requests that creation representation
with AutoInherited cleared, and requires exact created-parent readback. Original descriptor
bytes and all source/displaced comparisons remain unchanged. The carrier is created once,
checked during recovery and never repaired around an existing backup. Old serialized paths,
installed-target acknowledgements and exact legacy backups must retain their original meaning;
only a fully checked unmoved legacy intent can be discarded and safely reprepared.

Affected native/publisher/race/legacy-intent checks, immutable source reviews and full/integrated
verification remain before acceptance. No current correction is accepted or pushed.

The creation-only correction13050 now terminates5passed/0failed/0skipped in14seconds:
the actual legacy-parent publisher, ambient case and native move qualifiers pass while
displaced-source comparisons remain strict. Root independently reads logical-parent-creation-green.trx
as5/0/0/Completed; prior logical-backup-parent-green.trx retains the first candidate's2/3 failure.
LayoutVersion2 now identifies the separate displaced-parent topology; a missing field denotes
only the exact legacy layout. Original91895 then terminates10passed/1failed,exit1,57seconds
in the11-case topology/recovery matrix. Publisher/legacy-layout/actual-child restart cases pass.
The changed-carrier fixture revoked inherited grants to its backup and hit UnauthorizedAccess
during owned cleanup; the owner identifies this as fixture-induced and excludes it from product
RED evidence. Root independently reads11/10/1 and an UnauthorizedAccess/Dispose stack result.
The fixture is being corrected to isolate the carrier-policy change without revoking data grants;
required conflict/read-only assertions remain. Unknown-layout and late parent/source/receipt cases
are added before the affected freeze. Existing-carrier expectations derive only from immutable
persisted Access.Parent under explicit LayoutVersion2, with exact control/rawACL equality and
no live-parent rederivation, recreation or setter. Reviews/full/integration remain pending.

Original53104 terminates49passed/2failed,exit1,2m51s for the focused Windows cases. Two late-parent failures
are traced to an unmodified GetAccessControl object passed back to SetAccessControl: no dirty
access section means no actual actor write. They are excluded from product RED evidence.
The owner retains this failed output, then uses a fresh descriptor and positively changed readback.
Corrected original27276 terminates3passed/0failed/0skipped,exit0,24s; root policy, exact words,
same original receipt and canonical event survive retry. Root independently reads both saved TRX.

Unfrozen correctness advice identifies two further boundaries needing qualified tests: parent/
carrier changes after the last preflight, and fence/version fallback restoring an exact-content
backup before metadata checks. Current original98893 runs five fresh nonpropagating/protected-
source actors: late parent BeforeRename, carrier OriginalMoved/BeforeAcknowledgement, and
canonical-fence restoration with changed parent/carrier. Original98893 now terminates genuine
RED:0passed/5failed,exit1,39seconds. Each actor positively changes noninheriting policy while
protected source/backup data stays accessible. All five expect Conflict but reach Succeeded.
Root independently reads the five failed results from late-readonly-guards-red.trx; its log and
exit file are retained. This confirms the two required boundary findings on the local candidate.

The owner adds fresh read-only real-parent/versioned-carrier checks before source, target and
restore moves and acknowledgement. No setter or comparison tolerance is introduced. Changed
or unknown ancestors must not be restored over; repeated conflict must preserve later policy,
same original receipt and canonical event. These checks and affected verification are in progress;
no correction is accepted and frozen reviews/full/integration remain pending.

The fresh read-only correction86916 now terminates8passed/0failed/0skipped,exit0,1m2s.
The five genuine boundary REDs pass with no setters or equality broadening. Root independently
reads late-readonly-guards-green.trx:8executed/8passed/0failed/0error/0timeout/0notExecuted,
outcomeCompleted. Final assertions additionally cover isolated-parent retry and explicit owned
SourceRestore followed by stale-wrapper discard/new-wrapper recovery, preserving later carrier
policy and original receipt/canonical event.

Original82147 terminates83passed/0failed/0skipped,exit0,213.9734225seconds by TRX timestamps
(console3m33s):56 Windows cases,22 publisher cases and five existing export/integrity cases.
Root independently reads83executed/83passed/0failed/0error/0timeout/0notExecuted, outcomeCompleted.
Source/tests remain unchanged; the note alone adds final evidence.

The owner freezes `dde2639db14ba42ac9f3e9a6233069be8ee6da55` atop e84b96a on the isolated Store
branch. Exactly four owned paths differ, and Root independently checks all hashes/scope/whitespace:

| File | SHA256 |
|---|---|
| MindExport.cs | 2E98D0E431B9DB4FDFE270AA47FE5AE778DB91FC46BDCFD463DB08862CA804B9 |
| MindPublicationAccess.cs | 541D547E9951DAB47F9CE8E10EEEAB20FD80EA7F710114B0F9AAD0FCC62C2FDC |
| WindowsPublicationTests.cs | 1A5DAF517282E192A85A25EC1E7BA7F576021DBDCCBCF3DF3E2B0618FBDE79A9 |
| MindPublisher.md | 33E9D9DC6365DF8BF2D2B3680CF5023F8477FFC8DA586BC447865CB48AA3F29A |

Both final independent read-only source reviews are active at that exact commit. Full Store
remains held until required findings close; no live owner build/test is left and no correction
is yet integrated or platform accepted. Whole B7 and later increments remain open.

The final correctness review now closes dde2639 with no required findings, explicitly closing
both late-policy and fallback-restoration findings. The reviewer verifies four-path scope,
hashes/clean state/whitespace, strict metadata fences, later-policy and original-receipt/canonical
preservation, bounded legacy layouts and fail-closed unknown layouts, plus saved RED/green/83-case
evidence. No reviewer runtime or edits occur. Design/privacy review remains active; full Store
is still held until it closes.

The final design/privacy review also closes dde2639 with no required findings. It verifies
separate stage/displaced subtrees, creation-only copied request/exact readback, immutable
version2 carrier expectations and read-only existing recovery, explicit bounded legacy paths,
strict source/displaced comparisons, fresh move/ACK/fallback checks and closed private diagnostics.
Four hashes/scope/index/clean state/whitespace match before and after review; no reviewer runtime
or edits occur. Both final source gates are closed.

Original59922 terminates173passed/0failed/0skipped,exit0,224.4711907seconds by TRX timestamps
(console3m43s) after rebuilding clean dde2639. All56 Windows cases and117 existing Store cases
pass. Root independently reads173executed/173passed/0failed/0error/0timeout/0notExecuted,
outcomeCompleted. Three reviewed code/test hashes and protected schema remain unchanged.
Durable publication-guards-reviewed-full.trx/log/exit files agree; no live owner run remains.

The accepted local child `55eafd34fcd3d06952408b6b24b1d69412dbf269` changes only the evidence
note from dde2639. Its note SHA isCD25B20740FA326A4012617D9116535493B429C49D71B08545C5E834667A8D4D.
This closes the local Store repair gate, not Main or platform acceptance.

## Checked topology: coherent Main verification

Root restores exactly the four accepted paths from55eafd34. Entire staged src/tests/fixture/
demo/CI content equals that accepted tree; working code/test/note/schema hashes match.
Both independent read-only handoff checks close without findings: index/working source,
four-path scope, unchanged caller/Host/App/Core/Contracts and note-only child verified.
Neither reviewer executes runtime actions.

`dotnet build Constellate.slnx --configuration Release --no-restore -m:1 --verbosity minimal`,
original96096, terminates exit0 with0warnings/errors in24.19seconds. Its log and exit file
are retained under ignored `.relate/publication-topology-integration`.

Original82934 runs on unchanged integrated code/tests:

```powershell
dotnet test Constellate.slnx --configuration Release --no-build --no-restore -m:1 --blame-hang-timeout 5m --blame-hang-dump-type none --logger "trx;LogFilePrefix=publication-topology-integrated" --results-directory .relate/publication-topology-integration/full --logger "console;verbosity=minimal"
```

Retain that original through terminal with unique full.log/full-exit.txt/per-suite TRX.
No integrated test verdict is inferred from owner173 or build success. Authored replay and
reviewed changed-source platforms follow; no later B7 increment starts yet.

The same original82934 now completes six suites with0failures/0skips: Fixture61,
App313 (8m48s), Budget72, Checks31, Contracts169 and Memory1scaffold. Both formerly failing
App export cases pass locally. The partial total is647; Host is active and the original
operation is not terminal. Do not combine owner173 with this partial run or infer a full verdict.

The same original82934 subsequently completes Host209, Mind6, Recorder585 and Hooks4 with
0failures/0skips. Ten completed suites total1,451passed; Store is the final active suite.
The command has not terminated and the owner173 result is not added to this partial verdict.

### Terminal integration and authored replay

Original82934 now terminates exit0: all11 suites/1,624passed/0failed/0skipped. Root independently
reads every saved TRX: outcomeCompleted, total equals passed, and0errors/timeouts/notExecuted.
Counts are Fixture61/App313/Budget72/Checks31/Contracts169/Memory1scaffold/Host209/Mind6/
Recorder585/Hooks4/Store173. This is one complete solution command, not combined component proof.
The original full.log/exit and all11 TRX are retained; prior1,596 and failed CI remain historical.

`./demo/replay.ps1 -Verify -Moment Passing`, original62553, terminates exit0. All21 authored
events have committed receipts/Applied projection, onlychat1 is stale, and the passing check
has24 rows/no missing rows with chat4/ctx-import-02/checkpoint-r2/exact user sentence provenance.
UiInitialized=false. Normal-owner CIM confirms exact owned Relate child41224 absent.
Root rechecks whole staged/working src/tests/fixture/demo/CI equality with55eafd34 after tests
and replay; no unexpected untracked source or drift appears. No UI, SDK/model or actual
Copilot source run is inferred from this authored evidence.

Reviewed commit/push and a new exact-source platform run follow. The approved destination
remains private joslat/Constellate, branchmain. No later B7 increment starts before that gate.

### Reviewed topology push and original platform run

Root commits the reviewed topology/guard correction and evidence as
`1fe658e28240a24779eb60e9fa55d824086d512e`, then pushes without force to the approved private
main branch. The source/index equals55eafd34 and the working tree is clean before push.
The final metadata review verifies local1,624/replay and pending platform scope; its sole stale
1,596-current-result sentence is corrected to1,624 before commit. No product source change follows.

Original [CI44049215342](https://github.com/joslat/Constellate/actions/runs/44049215342), attempt1,
starts on that exact SHA after the push event. Original jobs are Windows133922502962,
macOS133922502489 and Linux133922503046. The first job observation is Windows in checkout,
macOS/Linux queued; no test count or platform verdict is reported. Retain these original jobs,
not a rerun of failed a183022/44037091547. All-platform acceptance remains open.

Original Linux133922503046 now completes success. Decoded logs confirm exact
1fe658e28240a24779eb60e9fa55d824086d512e, all11 unique suites and expected counts:
1,624passed/0failed/0skipped, build0warnings/errors and dashboard freshness. Counts include
Store173/App313/Host209/Memory1scaffold. Windows-only guarded bodies on Linux do not prove
native Windows behavior. Original macOS133922502489 now also completes success; decoded exact
1fe658e logs confirm all11 unique expected suites/1,624/0/0, build0warnings/errors and dashboard
freshness. Only original Windows133922502962 remains live; all-platform acceptance is pending.

Keep source/branch checks, exact words, access protection, durable original receipts, newer
bytes and publication fences intact. Do not reset workspace/global permissions, copy unrelated
Host machinery, weaken conflict tests, change account/security settings or retry unchanged CI.

### Terminal topology platform result: one remaining Windows failure

Original CI44049215342 attempt1 at exact1fe658e28240a24779eb60e9fa55d824086d512e
terminates failure. Root reads original Windows133922502962 decoded logs: all11 unique suites
complete with1,623passed/1failed/0skipped. Only Store fails (172passed/1failed); App313 and
Host209 pass, as do every other suite. Build has0warnings/errors and progress freshness passes.
Linux/macOS each retain the verified1,624/0/0 verdict above. This is not all-platform acceptance.

The sole failing case is
`MindPublisherTests.PublicationPreservesDirectoryAndExistingConfigurationAccessWithoutAPostInstallSetter(protectedPolicy: False)`.
Its error is `directory_access_changed`, at MindPublisherTests.cs:214, after the preceding
export-Succeeded assertion passes. The protected-policy case passes. The original runner log
does not report the exact descriptor difference, so no cause or harmless normalization is
inferred. Root preserves this original terminal result and assigns the existing isolated Store
owner a narrow diagnosis/reproduction, followed by a reviewed correction if required. No
unchanged CI rerun, source/backup ACL weakening or later B7 increment is authorized by this result.

### Same-assertion controlled reproduction

Owner original53305 terminates exit1,1passed/1failed in17seconds, retaining
`.relate/publication-assertion/published-access-red.trx`, log and exit file in the isolated
Store worktree. Root independently reads the saved TRX and exit. The SAME existing test now
positively creates an unprotected legacy root without changing its ambient parent. Publication
succeeds, then its old exact-SDDL assertion fails. Safe diagnostics show BOTH directory and
configuration control32772→33796 (+AutoInherited1024),6ACE→6 with the full ordered rawACL equal.
The protected-policy case passes. This establishes a local assertion inconsistency with the
already accepted narrowly measured stage-setter semantics; the original CI descriptor shape
remains unreported. A test-only correction is in progress, requiring independent full rawACL/
all-other-control checks and stage-to-installed observations, not generic ACL normalization.
Production and strict source/displaced checks remain unchanged. No green result is inferred yet.

Original76065 adds SAME-fixture phase observations and terminates exit1,1passed/1failed in
18seconds (`published-access-phases-red-v2.trx`). Original source and actual displaced root/config
access remain exact. Post-setter stage control gains onlyAI1024 with all ordered ACL bytes equal;
installed access equals the stage exactly. Those assertions pass before the old original-versus-
installed exact-SDDL oracle fails. Root independently reads the saved TRX failure facts.

The independent test-only oracle now checks nonnull/full ordered rawACL equality, every other
control flag, and permits only the measured eligible unprotected legacy→+AI transition for stage
application. Installed==stage remains exact; source/displaced checks stay exact, and configuration
bytes are preserved. Original86171 terminates exit0,2passed/0failed/0skipped in18seconds
(`published-access-phases-green.trx`); Root reads its Completed2/0/0 TRX. Production is unchanged.
Affected verification, final frozen reviews and full Store acceptance remain pending. An initial
phase-fixture build error (span across await) was corrected before76065; it is not a product RED.
The local phase proof does not invent the original runner's unreported descriptor difference.

Both independent read-only final source reviews now close without required findings at frozen
testC13FB4B8C2B5C4757D93B1C8CA442A91BBFB370D1837F2AD964F3903357C7601 and
note1EAFB8894E20B291D1846E91ACEB7A27D1D8DA1FCE00A45610845442C0082AE9, atop55eafd34.
Correctness (`host_caller_correctness`) and design/privacy (`lifecycle_design_review`) verify
the exact two-path scope, unchanged production/schema, independent narrow oracle, exact original/
displaced and stage→installed assertions, retained configuration bytes and scalar-only diagnostics.
Reviewers perform no edits/builds/tests/reproductions/runtime actions or handle polling.
Original affected15315 remains live; full Store and integration/platform outcomes are unclaimed.

Original affected15315 now terminates exit0,83passed/0failed/0skipped in271.5103503seconds
between saved TRX timestamps (console4m30s). Owner freezes exact two-path test/evidence commit
9831b1aff2c98dcf7cd0214156400eab07e55c9b atop55eafd34. Reviewed testC13FB4B8 is unchanged;
note28C9E6103BDC876E0B0009269456AD2F7466B7FA596B6D4A89291E397A694008 adds only completed
reviews/affected evidence. Production/schema diff is empty. One authorized full Store command
starts on that unchanged reviewed code, with unique saved artifacts; no full verdict is inferred.

Original full Store87329 terminates exit0,173passed/0failed/0skipped in269.1619871seconds
between saved TRX timestamps (console4m28s). Root independently reads Completed173/0/0 with
0errors/timeouts/notExecuted,173 individual all-Passed outcomes and exit0. Reviewed testC13FB4B8
is unchanged. The final child updates only component evidence after this result; no source or
test rerun follows. This closes the isolated test-only correction, not Main/platform or B7.

Final local evidence childfc96283a510aeff38830c341c89c6a8694dc2513 changes ONLY MindPublisher.md
from9831b1a. Final note SHA isCA2E4AA61517D2286C668B2F64FC8BE73D8726AD145C08F777CD7FC15DB5FD1F;
testC13FB4B8 and all production/schema remain unchanged. Root restores exactly these two accepted
paths to Main index/working tree and verifies whole src/tests/fixture/demo/CI equality with the
accepted child. Bounded independent handoff/evidence closure is active. An auxiliary Root hash
check initially named Store/schema.cypher instead of Contracts/schema.cypher after successful
restore/equality; the path is corrected, with no schema mutation or test failure implied.

Both independent read-only handoff/evidence reviews close without findings on the exact two
staged paths. Index/working source equalsfc96283, testC13FB4B8 and protected schemaE8AF remain
unchanged, and the note-only child truthfully scopes local results and pending platform/B7 gates.
No reviewer executes builds/tests/reproductions/runtime or handle polling.

Main original15849 rebuilds the copied test and terminates exit0,2passed/0failed/0skipped in
16seconds console. Saved `main-published-access.trx` is Completed2/0/0 with0errors/timeouts and
explicit exit0, under ignored `.relate/publication-oracle-integration`.

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~PublicationPreservesDirectoryAndExistingConfigurationAccess --logger "trx;LogFileName=main-published-access.trx" --results-directory .relate/publication-oracle-integration --logger "console;verbosity=minimal"
./demo/replay.ps1 -Verify -Moment Passing
```

The authored replay is original27616, terminal exit0, retaining replay.log/replay-exit.txt in the
same ignored directory. Root checks21committed/applied events, onlychat1stale, passing24rows/no
missing, chat4/ctx-import-02/checkpoint-r2/exact user words andUiInitialized=false. Owner-context
CIM confirms exact owned Relate child68628 absent. Entire source/index still equalsfc96283 after
tests/replay. Prior local full82934/1,624 remains scoped to1fe, not a new complete solution run.
Production and schema are unchanged. Reviewed push and new full platforms remain required.

### Reviewed test-only push and original platform run

Final independent metadata review (`host_caller_correctness`) closes without required findings
on the exact six-file staged package: already reviewed test/note plus four Root evidence/progress
files. It verifies scoped173/2/replay versus prior full1fe1,624 and failed CI, B7onlyactive, no
whole-track completion, held file approval/reopening, retained C7/F8 blockers and generated HTML
consistency. Root also parses generated scripts, verifies whitespace and whole accepted-source
equality. No new product tests run for metadata. The repository is reconfirmed private/main.

Root commits `cfd5678abd8a2d4dc74aa8007dfa3d30db0cbaa4` and pushes without force to the approved
private origin/main. Original [CI44057246390](https://github.com/joslat/Constellate/actions/runs/44057246390)
attempt1 starts on that exact SHA after the push event. Jobs are Windows133949651345,
Linux133949650905 and macOS133949651356. First observation: all three active in setup/restore/
build; test counts and platform verdicts are not reported. Retain the original jobs through
terminal. This is a changed-source run, not a rerun of failed44049215342. All-platform acceptance
and dependent B7 work remain held.

Original Linux133949650905 now completes success in44057246390 attempt1. Root decodes its log
and verifies exact cfd5678abd8a2d4dc74aa8007dfa3d30db0cbaa4, all11 unique expected suites and
counts:1,624passed/0failed/0skipped, build0warnings/errors and progress freshness. Store173,
App313, Host209 and Memory1scaffold are included. Windows-only guarded bodies on Unix do not
prove native Windows behavior. Original Windows133949651345 and macOS133949651356 remain
active; retain them through terminal. No all-platform acceptance or later B7 work is inferred.

Original macOS133949651356 now also completes success. Root decodes its log and verifies exact
cfd5678, all11 unique expected suites/1,624passed/0failed/0skipped, build0warnings/errors and
progress freshness. Only original Windows133949651345 remains active; retain it through terminal.
Both Unix results are separate from native Windows evidence and all-platform acceptance.

### Terminal current platform success and scoped acceptance

Original CI44057246390 attempt1 now terminates success at exact
cfd5678abd8a2d4dc74aa8007dfa3d30db0cbaa4. Original Windows133949651345 finishes success; Root
decodes its log and independently verifies all11 unique expected suites/1,624passed/0failed/
0skipped, build0warnings/errors and dashboard freshness. The separate initialization command
also reports58tests/58passed. Linux133949650905 and macOS133949651356 have the same independently
verified full-suite/build/freshness result. The original run and all three jobs are terminal;
no timing inference or replacement run supplies this verdict.

With both source/handoff reviews, local affected83/fullStore173/Main2, authored replay27616
and exact owned-child absence, the runtime/publication integration checkpoint is accepted.
The corrected test retains independent full ordered ACL/every-other-control/eligibility checks
and exact source/displaced/stage→installed policy guarantees. Original failed CI remains historical
without inventing its unreported descriptor shape. This does not close full B7, actual Copilot,
native/manual UI, Memory or whole-track acceptance. The next eligible B7 checkpoint is operational
file-candidate approval through the human composer; stable reopen/clone/fresh-session acceptance
follows. No dependent preparation occurred before the current prerequisite passed.

The independent read-only acceptance-metadata review finds two stale status areas: the main
tracker's B7 checkpoint table and the earlier progress-display review wording. Root updates
the table to current scoped cfd5678 acceptance/file approval next, and explicitly labels the
old display review historical. The reviewer rechecks both and closes them without remaining
findings. Current JSON/HTML, local-full history, C7/F8 blockers and open B7/live/track scope stay
consistent. No source changes or new runtime checks are introduced by these metadata fixes.

## Remaining acceptance

The production correction is integrated; original full82934/1,624 and authored replay62553
remain scoped to1fe. The subsequent test-only oracle correction passes focused2/affected83/
fullStore173 with both final source/handoff reviews, Main focused2/authored replay and accepted
original all-platform CI44057246390/1,624each. Repeating the full
local solution solely for a test-only change is unnecessary: production is unchanged, the full
Store suite covers its modified project, and fresh full platform CI still supplies broad proof.
The previous exact-source platform run retains its sole Windows assertion failure; it is never
rerun unchanged or replaced by local counts. Current exact-source platform evidence closes the
runtime/publication prerequisite only.
Actual Copilot,
file-candidate approval, full B7, whole-track acceptance and native
manual UI checks remain unrun or open as recorded in the main tracker.

## Earlier progress-display review (historical)

At that earlier checkpoint, the dashboard showed the then-failed platform run above the
explicitly labelled last accepted platform build. Subsequent current acceptance at cfd5678 and
CI44057246390 supersedes that waiting condition; the original failure evidence remains. The
then-latest local result came from one complete1,624-test solution command. The existing phase
chain, direct task predecessor/successor explorer and blocker reason/unblock/evidence fields
remain in place; A-H still identify owners, and no whole track is signed off.

Root ran `./tools/progress/Update-Progress.ps1 -Stamp`, then `-Check`: eight tracks,69 milestones,
current source/review fingerprint and1,568 recorded local passing tests. This count is historical
local coverage, not a new test run or the failed Windows CI verdict. `git diff --check` exits0.
The generated executable script parses with Node `vm.Script`; an initial shell-quoting error
was corrected by passing the check through stdin. No browser, native UI or product test ran
for this documentation/template update. Owner regression operations above are separate evidence.

Independent read-only reviewer `host_caller_correctness` reports no required findings in the
Root docs/dashboard delta: current failure versus prior accepted build/local coverage is clear,
B7 remains held, whole-track completion remains false, dependency/blocker records remain intact,
and the new CI display uses existing value escaping and restricted-link handling. No reviewer
edits, builds, tests, browser or UI execution occurred. This is a progress-display review,
not acceptance of the Store correction or then-failed platform build.
