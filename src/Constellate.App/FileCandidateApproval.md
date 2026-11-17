# File-edit composer presentation

App increment within B7, based on reviewed handoff e663df3261c6c513f78b8a62e452c1c770cbf053.
Follow docs/tracks/B-file-candidate-approval-increment.md and the accepted R5–R8 policy.
This note records App evidence only; it does not accept Store behavior, full B7 or the live loop.

## Shape and boundaries

FileCandidateNode is a copied current operational observation, kept outside RuleNode/revision
history. ReplayDocument copies lifecycle source/candidate collections and joins them only in
LiveAtFence. Historical At never receives today's imported/candidate overlay. A closed selection
kind distinguishes a file candidate from a same-ID ledger item; canvas/timeline/history selection
uses only ledger targets. Memory has separate "Edited shared file" cards and the Inspector has
a separate file branch, with no synthetic proposal/event/Session/Check or invented basis/time.

The trusted owner retains its validated selected SourceId through ConnectOwnedAsync, which
creates the explicit None composer for the same borrowed store/workspace. The existing public
ConnectAsync and default host composer keep their previous behavior and cannot adopt this file
route. Other-source, nonpending, stale-note or changed-head targets remain read-only. Actual
Store authorization/transactional checks remain authoritative; a presentation target grants none.
The existing fixed baseline-proposal owner predicate is preserved for session proposals.

Each Send attempt retains target kind/id, actual composer instance, Interaction id, exact words
and capture time. An uncertain retry keeps those values. A deliberate target-kind/word change
starts a new attempt rather than reusing a None capture through the legacy Copilot route.

Cards/details distinguish proposed-text, observed-note, observed-source and published-source
digests, state and publication blocking. Missing proposer/evidence/basis/time say not reported.
Approval and publication are separate outcomes. Source edits are discovered on workspace open;
ledger refresh is not a disk watcher or Reload. A later stable-reopen package still needs its
own acceptance.

The independent correctness review of freeze13e505d5c71c933a118c6b37fbdeef2b24e50018
found that a committed approval with a lost acknowledgement could resolve/remove the pending
target during refresh, disabling the promised original retry. The correction keeps fresh
Controller.CanCompose false for that target. A separate connection-local acknowledgement
retry retains the original owner-created None composer, kind/id, selected source, exact words,
Interaction and capture time. Only that original selected target and exact sentence can retry
while live, connected and not sending. A changed kind/id or current other-source candidate
cannot use it; historical replay, feed failure and disposal also disable it. An edited draft
cannot use the retained authority, and a genuine fresh eligible Send creates its own attempt.
Success or a terminal conflict clears the acknowledgement retry. No refresh automatically sends.
MainWindow explicitly labels this path Retry and explains the retained acknowledgement; the
owner predicate admits only this narrow file path while keeping its baseline-proposal gate.

## Genuine existing-API RED

Original operation70946 runs before any production edit, on e663df3 plus the single new test:

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore -m:1 --filter FullyQualifiedName~FileCandidatePresentationTests --logger "trx;LogFileName=card-red.trx" --results-directory .relate/app-file-approval --logger "console;verbosity=minimal"
```

It terminates exit1,0passed/1failed/0skipped,150ms console duration. Saved TRX/exit agree. The
existing lifecycle import renders the historical head and invents no candidate Revision/Session/
Words, then fails at the missing MemoryFileCandidate0 card assertion (old line30). Original test
SHA isA83B216EFC82486751ED3EF4C0429E6664425B8D7690819291C752A01420F98F. This is an assertion
RED, not a compile/setup error. Logs/TRX/exit are under ignored `.relate/app-file-approval`.

The test slot is released after that original terminates. Expanded focused tests and production
changes are written while Store/Root hold the slot; no additional build/test/runtime is claimed
before the coordinator schedules it. At that point focused green and broader acceptance remain
pending; subsequent results below do not replace the original RED.

First focused build `focused-green-v1` terminates exit1 at xUnit1051 test-cancellation analyzer
errors; production compiles and no tests execute. Required TestContext cancellation arguments
are added to test calls. The changed-test `focused-green-v2` command terminates exit0 with
12passed/0failed/0skipped (console1second). Saved Completed TRX has0errors/timeouts/notExecuted
and explicit exit0. These are focused port/presentation checks, not real Store approval proof.
The exact command is the RED command above with logger name `focused-green-v2.trx`.
Its pre-caption-correction test SHA is5EA9B717BBDC23A831F7E25F35E89D9F67580B7AD4B6A09F7C576BC0A84C2A21.

The controlled headless preview reveals an existing hard-coded Copilot caption on an imported-
only snapshot with no reported Session/harness facts. The narrow caption correction now derives
only reported Session harnesses, otherwise says not reported. Owned Copilot allowance acquisition
is unchanged. The existing Inspector test adds the corresponding assertion; still12 focused
cases. Changed-source `focused-green-v3` terminates directly exit0,12passed/0failed/0skipped
(console1second,9.1seconds command). Saved TRX is Completed with all12 individual tests Passed,
0errors/timeouts/notExecuted and explicit exit0. Its test SHA is
352F4B6F5DC25F79D0B66CC45C97ADF25FEC6BBF5D02B586333A40E690C27A61. Command is the RED command
above with logger name `focused-green-v3.trx`; log/exit share that prefix in the ignored directory.
No local process remains live and the shared test slot is released. Source/test changes stop
at this candidate for two independent read-only implementation reviews. Full App325 and
real-store owner Send integration remain unrun; no new-source solution/replay/platform pass
is claimed.

## Lost-acknowledgement review regression

The new two-case lifecycle-boundary regression uses actual ComposerService(None), then a
controlled fixed canonical approval/lifecycle fixture that advances HEAD and resolves or removes
the candidate before throwing a lost-response exception. The actual refreshed scene must already
show the exact canonical human words/result and fresh CanCompose=false before asserting the
original retry is reachable. This is App boundary evidence, not real Store durability or file
publication proof; that coherent integration case remains pending accepted Store behavior.

The first operation26031, `ack-lost-red`, exits1 with0passed/2failed at an unsettled initial
headless Send-button setup, before sending. It is excluded as a behavioral RED. Fixture-only
`ack-lost-red-v2` exits1 at CS8604 compilation and runs no tests. After showing the controlled
window/settling its dispatcher and correcting the nullable fixture argument, `ack-lost-red-v3`
terminates directly exit1,0passed/2failed/0skipped,873ms tests. Both cases pass their committed
canonical-result/lifecycle assertions, then fail old line194 because Send remains disabled.
Production is unchanged from13e505 during all three attempts. The valid v3 test SHA256 is
CC4849F144DEE5D14DD8F8F23E8F7332A5EE654270C0342498DB40519AFE4DC7.

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore -m:1 --filter FullyQualifiedName~CommittedFileApprovalWithLostAcknowledgement --logger "trx;LogFileName=ack-lost-red-v3.trx" --results-directory .relate/app-file-approval --logger "console;verbosity=minimal"
```

After the narrow correction, `ack-lost-green-v1` terminates directly exit0 with14passed/0failed/
0skipped (1second tests,8.25seconds command). Saved Completed TRX independently confirms14
executed/passed,0failed/errors/timeouts/notExecuted; explicit exit file is0. It runs the same
command with filter FullyQualifiedName~FileCandidatePresentationTests and logger name
ack-lost-green-v1.trx. Original log/TRX/exit artifacts share each prefix in ignored
`.relate/app-file-approval`. The valid RED test file is unchanged for this GREEN.

The two new cases reject edited words, colliding ledger-kind selection, another file target and
historical replay; restoration of the original selection/words permits explicit retry after
resolved/removal refresh. Refresh and selection produce no extra approval. The retry uses an
identical serialized capture (including None harness, stable source/Interaction and time), with
one canonical word capture and no synthetic Session. The existing borrowed/foreign-source,
stale-state and legacy Copilot route cases also pass in these14. The test slot is released after
terminal GREEN. The corrected source/tests/note freeze requires both independent review rechecks;
full App327, real Store/App owner flow, integrated solution/replay/platform and native UI remain
unrun at this component candidate.

Both independent source-review rechecks close with no required findings at corrected freeze
725259a7eab936dbf7478d5c33784889cc615916 and its exact13-path hash manifest. The sole-slot full
App command below runs unchanged reviewed production/tests. Its original operation77472 is
retained through terminal exit1:326passed/1failed/0skipped of327,6minutes53seconds console.
Saved TRX records all327 executed,0errors/timeouts/notExecuted, and the explicit exit file is1.

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore -m:1 --logger "trx;LogFileName=full-app327.trx" --results-directory .relate/app-file-approval --logger "console;verbosity=minimal"
```

The only failure is SelectedWorkspaceTests.CanonicalApprovalThenCompatibleLinkedImportKeepsPerSourceOriginsAndActualHead,
at the existing controlled fixture's `git add .mind` after real publication (test line266,
GitAsync529–530). Its generic owned_git_fixture_failed assertion reports a nonzero Git child
exit after awaiting that original child; the child numeric exit and stderr are not retained and
remain unreported. It is not the helper's timeout exception. No cause or transient explanation
is established, no assertion is weakened, and the full App gate stays held. This result does not
substitute a mixed focused/full pass or establish actual file-candidate Store/App acceptance.

Ignored full-app327.log/.trx/-exit.txt retain that original result. Independent before/after
hash artifacts full-app327-before-hashes.json and full-app327-after-hashes.json confirm every
one of the13 files matches freeze-ack-hashes.json; HEAD remains725259a with a clean worktree
until this note-only evidence child. The original process is terminal and the sole test slot is
explicitly released. A bounded source-only Git-helper diagnostic plan precedes any new targeted
run; no unchanged full-suite rerun or production/test edit is included in this evidence child.

The accepted bounded diagnostic increment changes only the owned test Git helper's failure
observability. Git arguments/environment/deadline/cleanup and the exit-zero assertion remain
unchanged. A nonzero child reports only an allowlisted verb, numeric exit, finite stderr category
and generated diagnostic id. Raw stdout/stderr stay in a unique ignored GitFixtureDiagnostics
subdirectory under the test binary output; no raw path, words or external account details enter
the assertion or this note.

Its one targeted command uses the full-suite command above with filter
FullyQualifiedName~CanonicalApprovalThenCompatibleLinkedImportKeepsPerSourceOriginsAndActualHead
and logger linked-import-git-diagnostic-v1.trx. Original25516 terminates exit1,0passed/1failed/
0skipped,17seconds tests. Saved TRX/log/exit agree,0errors/timeouts/notExecuted. The unchanged
diagnostic-test SHA256 is7883E0902DAC5AF5EF83363B1F19074E474ABD948227785F94872720B6201968.
This attempt reports verb=add, childexit128, status=nonzero, category=path_length. The retained
controlled stderr has one line with Filename too long; its relative entry length110 plus the
source-derived owned fixture repository prefix length150 and separator makes261 characters.
Those are numeric fixture facts; no raw fixture path is recorded here. The raw stderr artifact
SHA256 is88E3A532A89429CFF4CA79BFB63D9056CAF90921F1F0326BD46B35BF74782E3F.
This establishes the changed-diagnostic attempt's path-length failure; the original full run
discarded that detail, so its exact cause remains unproved. The original targeted process is
terminal and the test slot is released. No production change, full rerun or pass is claimed.

The evidence-based fixture-only correction adds Windows-only command-scoped
`-c core.longpaths=true` to owned test Git invocations. It changes no persisted user/repository
configuration, environment, registry, ACL, deadline, production behavior, Git verb or assertion.
The same targeted command with logger linked-import-longpaths-green-v1.trx runs as original36081
and terminates exit0,1passed/0failed/0skipped,27seconds tests. Saved Completed TRX confirms all1
executed/passed,0errors/timeouts/notExecuted, and explicit exit is0. Its helper SHA256 is
605372ECC1A241C7CEBF3B85C76991CD3EA2C2A43E11912B0E960244C8EDCE6A before/after.
All canonical-linked-import origin/history/head assertions complete. Separate before/after
hash artifacts verify the12 reviewed production/new-test files other than this component note
remain identical to freeze725259a; only SelectedWorkspaceTests.GitAsync and this note change.
The test slot is released after terminal success. This helper/note freeze requires both independent
correctness and design/privacy reviews before adoption. The old327-test full failure remains
retained; no new full-suite pass, production fix, or actual Store/App file-approval flow is claimed.

## Design comparison and omissions

The current design previews25-memory-a-decision and15-style-night-chart-kit were inspected as
local images. File cards use the existing navy steps, paper-white selection/text, literal mono
IDs and6px controls; no agent hue, invented timeline time or graph proposal mark is added.
Automated headless controlled rendering supplies `file-edit-controlled-preview.png` under the
test output Rendered directory. It is inspected locally against both design previews: Memory
keeps its rows/history and the separate operational card, the Inspector uses scrollable literal
source/digest facts, composer stays pinned/disabled for the borrowed fixture, and existing navy
steps/paper-white focus/type are retained. The final v3 preview is inspected: its no-session
fixture correctly says harness not reported, without changing the owned account gauge. The
original image is preserved separately
at ignored `.relate/app-file-approval/file-edit-controlled-preview-v2.png`, SHA256
621ED1E7F3CA241752EE565C8E62626BE61755586FA14B7D4B3D67D1A46A9C0C.
This is a labelled implementation preview;
it is not an actual Copilot recording. Native/manual UI, browser/CUA, model/provider/account work
and reference-project runs are unrun. references.local.md is absent in this worktree, and no
reference project code is copied or adapted.

## Controlled real App-owner acceptance

The new test/note-only branch track/app-owner-file-approval starts from exact integrated handoff
8cbda45ed8824366fa398697497a3ba8a34c1020. The prior App branch/freeze is preserved. This handoff
includes accepted Store behavior and reviewed App/host composition; no production file changes
are needed for this acceptance case. references.local.md remains absent and no reference code
is used. The existing controlled coding factory sends no model turn; the quota callback is never
called. Its actual controlled Session observations remain present, and the approval leaves their
set unchanged rather than asserting that the real App has no Sessions.

The case commits a known imported head A, opens the actual LiveWorkspaceSession owner, joins its
close and all four controlled ending receipts, then changes that same source note to B while
closed. Reopening observes one typed operational candidate with HEAD still A. The headless
actual owner window selects its Memory card and types a distinct sentence C with outer spaces,
Unicode and CRLF. Typing/selecting changes no receipt/word fact. One explicit Send-button click
retains/awaits the original ActionCompletion and verifies a fresh canonical None/session-null
result from C, exact Interaction/words/DERIVED_FROM, old source origins/history unchanged, no
fabricated proposer/evidence/check/candidate Revision, refreshed pending-candidate removal and
same-source guarded publication. Readback checks source bytes through actual capture and stored
facts through fixed parameterized MATCH queries only after the owner closes; it performs no
new store initialization, reconciliation, recovery or approval.

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore -m:1 --filter FullyQualifiedName~ActualAppOwnerApprovesAnObservedFileEditWithExactHumanWordsAndSameSourcePublication --logger "trx;LogFileName=actual-app-owner-file-approval-v2.trx" --results-directory .relate/app-file-approval --logger "console;verbosity=minimal"
```

Original10996 with logger actual-app-owner-file-approval-v1.trx terminates exit1,0passed/1failed/
0skipped,17seconds. It reports only generic cleanup-unconfirmed at the async method exit; cleanup
can mask an earlier assertion, so no exact underlying cause or product defect is established.
Its test SHA256 is2CC89F0201CA39DC85991E8171845EE9133D455344E50BD53571E73AE6484AE8.
The source-backed fixture correction supplies the existing UIThread.Post dispatcher contract
instead of a direct callback. Fixed stage/original-exception-type diagnostics retain any original
failure and report cleanup separately while still joining every original close; assertions remain.
That correction does not retroactively establish the first run's cause.

Changed-fixture original21693 terminates exit0,1passed/0failed/0skipped,19seconds tests. Saved
Completed TRX independently confirms1executed/1passed,0errors/timeouts/notExecuted and explicit
exit0. The exact final test SHA256 is8A29CA4CD6D77B8206F89BF231B34DEC9CE78BE4EFD6C91B09E438B6C04F1BA3
before/after. Its safe TRX stdout reaches every stage through publication and post-close readback,
records original owned child PIDs21008/30716/51584 absent after joined disposal, both controlled
close receipt sets4+4, and the second owner's4/4 start/end acknowledgements with fault NotReported.
Host/store/window/reader closes and controlled receipt drains are awaited before the owned child
absence checks. Original logs/TRX/exit files share each prefix under ignored
`.relate/app-file-approval`; both original processes are terminal and the sole test slot is released.

This is controlled real App/host/Relate evidence through automated headless controls, not a native
Copilot/manual recording. It uses reopening only to observe the edited file and does not accept
the full R8 stable-reopen/clean-clone package, whole B7, or the live story. The test/note freeze
requires two independent reviews before adoption. Full App328, integrated solution/platform runs
and native/manual UI remain unrun for this candidate; the earlier original full327 result stays
326passed/1failed and its separate targeted fixture correction stays1passed.
