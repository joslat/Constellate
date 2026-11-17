# R7 source-bound publication — active increment

Store owner works in `.worktrees/store`, branch `track/store-publisher`, from accepted isolated
Core/Host/pointer base `cc6edf18a91639d145213b7ccd6e5db6539cee64`. Production and test changes
remain Store-owned. This is part of B7, not a new delivery phase. File-candidate approval is
a subsequent increment; no full B7 or live-loop acceptance follows from these cases.

## Initial real regressions

The owner records commands, logs and exit files in `src/Constellate.Store.Relate/MindPublisher.md`
and ignored `.relate/publisher-review` in that worktree.

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~MindPublisherTests --logger "trx;LogFileName=publisher-red.trx" --results-directory .relate/publisher-review --logger "console;verbosity=minimal"
```

Original40220 exits1:0passed/2failed. One successful legacy publication leaves its source digest
stale. A separate committed approval remains Conflict after another dirty note is reverted and
reconciled. These are owned real Relate/API/filesystem failures, not setup or compiler failures.

The same command after the first implementation, with `publisher-first-green.trx`, runs as
original39982 and exits0:2passed/0failed/0skipped,23seconds. Root independently reads both saved
TRX files: RED total2/passed0/failed2/Failed; green total2/passed2/failed0/Completed.

## Remaining gate

Expanded interruption, cancellation, linked-source identity, dirty-vault/race and access-metadata
tests, full current-source Store verification, immutable freeze and both independent reviews
remain required. Platform evidence and coherent Main integration are separate. The private stage
must stay private until intended publication; preserve required destination access before rename
and existing configuration bytes/mode without changing arbitrary caller directories or applying
post-install setters to newer files.

Caller integration must reconcile a fresh trusted observation and then explicitly invoke
RecoverExportsAsync so that a reverted dirty note can release an existing retryable intent.
Immutable old-request lifecycle retries remain read-only. This caller increment follows the
publisher's acceptance gate; it is not silently added to the currently frozen App candidate.

## Frozen tested code and active review

Seven source/test files are hash-frozen against basecc6edf1; eighth MindPublisher.md may receive
evidence-only prose updates. No production/test edits are planned while original full82341 is
live with publisher-full-v5.trx/log/exit. Design review is active on that frozen code; correctness
review remains required. Expanded affected45748 reports21pass/1fail: its canonical-fence fixture
used invalid HarnessObserved payload before Seq advance. That setup was corrected to valid raw
UsageRead; it is not counted as a production RED or a weakened schema check.

| Source/test path | SHA256 |
|---|---|
| MindExport.cs | DBF3ED8FC562A43729CA2BBA3E69E88762CFAB481C4B992653E6505B46FCBCBB |
| MindPublicationAccess.cs | B0D2BECF1BDCF52FA4D69DE3FB56F2A848E32E5A2F4CFCADFA258E634F575903 |
| RelateMindStore.cs | E9AA292EB6A8FF9889E8778C172DDF30426A99B82A67D041C1F35A9C527C3DB2 |
| SharedMindLifecycle.cs | 2917A4FA97110DDF4D13AF8C2836D4DAB226D25BB41B86DDBF8FCCB4451100DE |
| SharedMindSourceBinding.cs | 8B1A645EDB6ED0A0C18211EBC411935D201E260E0086570506980348E52AB98E |
| MindPublisherTests.cs | F412E43D7CB68825F8C47F14DD3113AD3327C983EFF74DDFA6FA4F074C2A3482 |
| StoreBehaviorTests.cs | A6B1E3EBF442DD73DECB6DBBA0C844DB1E7E4A6BCEE2BCA27E943FDB0116F0A4 |

## Full result and required design disposition

Original82341 terminates0:112passed/0failed/0skipped,143.4458seconds between saved TRX run
timestamps. Root independently reads publisher-full-v5.trx: total112/passed112/failed0/Completed;
all17 MindPublisherTests cases pass. This is pre-directory-policy-fix evidence, not the final
candidate's acceptance. No run is repeated solely for a focused label or prose update.

The exact tested candidate is now committed as
`297ee1853b3d09a750385f3a44127c01611f6310`, basecc6edf1, clean/eight-path scope. Seven tested
code hashes stay unchanged. MindPublisher.md SHA is
`7BAB5963D7E2F42921737EA096111467D1AEA3B1EC36778E3C3A0B5CA31B1800`, with the directory-policy
finding explicitly open. Correctness reviews this immutable commit while the owner repairs
that finding separately; it does not review changing worktree bytes as accepted source.

Design reviewer lifecycle_design_review verifies all seven code hashes before/after and the
eight-path/whitespace scope. Intent/checkpoint/retry separation is cohesive with no other
required design/authority findings. One required Medium/P2 remains: MindPublicationAccess
captures/applies root and file policies but omits existing relevant subdirectories. A supported
Unix source .mind0755/Revision0700/note0644 would become traversable after a generated
Revision0755 directory replaces it. This is source reasoning; the reviewer executes nothing.

The owner committed the tested candidate with this finding open and is making a bounded
RED-first correction. Preserve/recheck existing relevant ancestor/concept policies on the owned stage
before file policies; preserve the outer private envelope and avoid post-install setters or
Host coupling. Restrictive-directory/new-file and late-policy-change regressions are required,
with supported protected Windows policy and guarded Unix-mode cases. Owner/SACL/xattr handling
is not silently added. New freeze/current-source full and both final rechecks precede acceptance.

## Consolidated correctness disposition

Correctness reviewer host_caller_correctness verifies immutable297ee18's eight hashes,
whitespace and saved112/0/0/all17 cases. It confirms the known directory-policy P2 and finds
one additional required P2 at MindExport41/74/108–150: current Git binding is checked before
native staging/readback but not revalidated at resumed publication before rename/installed-target
acknowledgement. Stored identity/path/hash/access alone cannot detect the same checkout
switching branches with identical vault bytes after IntentCommitted. SharedMindSourceBinding's
branch-dependent identity would reject that change if checked at the publication boundary.

This is source-backed reasoning, not an executed exploit or a claimed native RED. Owner will
add the owned branch-switch regression, preserve original approval/receipt/intent and newer
branch bytes, and allow retry only under the original binding. Both source-bound publication
and required recovery/ack paths need the immutable selected binding revalidated. No other
required correctness/privacy findings are established; branching supersession edges already
survive bounded snapshot/export/exact readback and writes use fixed parameterized values.
The reviewer runs no builds/tests/repros/UI/model/reference operations. Both repairs are
consolidated before the next freeze/full/final rechecks; caller integration remains separate.

## Owned repair evidence and supported-layout boundary

Owner subsequently establishes genuine controlled regressions: directory-policy2588 fails1case
with concept_directory_access_broadened; branch-switch60544 fails3cases at IntentCommitted,
BeforeRename and BeforeAcknowledgement, each incorrectly Succeeded under changed Git binding.
Combined repair9113 passes4/0/0 in publisher-review-repairs-green.trx. Root independently reads
total4/passed4/failed0/Completed. No final full/new freeze is inferred from these four cases.

An owned pinned-adapter check then establishes that clean nested logical notes are accepted.
The interim relocation guard preserves bytes but returns Conflict; that safe interim outcome
does not satisfy successful publication for already accepted input. Owner will preserve known
projection names/layout and place new versions in their known decision/head namespace, with
relevant ancestor policy. Successful publication/capture/reconciliation with retained privacy
is required before final freeze. This preserves R2/R7 scope rather than declaring valid nested
input unsupported. No actual Root store, user data or reference repository is involved.

Owner's strengthened nested-layout requirement then fails as84238 (0passed/1failed) under the
interim guard. Corrected native producer/readback64872 passes1/0/0,exit0,12seconds: private
nested original and successor names/layout/access, actual session-proposal approval, successful
export, exact history/words and subsequent capture/reconciliation. New versions use the known
decision/head namespace; logical identities/words stay separate from projected filenames.
This proves successful supported input for that case. Final affected verification for the full
correction, immutable freeze, both rechecks and final full remain required; earlier green4
predates this extension. No unexecuted Unix assertions or whole R7 acceptance are inferred.

## Final corrected source freeze and affected verification

Owner freezes `2a10d677a8380c8c3a8468e176ddafe5e1bf4fbf`, parent297ee18, exactly four correction
paths and eight total publisher paths againstcc6edf1. Tree/index are clean; scope/whitespace
checks pass. Corrected affected61705 terminates exit0:27passed/0failed/0skipped,
TRX243.2233seconds. Root reads publisher-repaired-affected.trx: total27/passed27/failed0/
Completed, including all22 publisher cases and no publisher failures. Five additional export/
integrity cases also pass. Final full is held for both narrow source rechecks, now active.

| Corrected path | SHA256 |
|---|---|
| MindExport.cs | 78EF9C45B4764E0B4DBB47B916B9BA3E2C1693791CB74A60689F5BF661404DA9 |
| MindPublicationAccess.cs | D3C4043D5F8911619AFEF7A3A872D34647064E2EE060746495DBFF183AC36771 |
| MindPublisherTests.cs | F178E842C5E0E741EAF12206C3D033C3B03B7B3A4FC8FC9E0034C5EB2C5B4E86 |
| MindPublisher.md | A195D184869C608351919D319F1DC358218E434070642F4FEF58D4309ECF77FC |

Other prior source/schema hashes remain unchanged. One explanatory C# comment follows the
affected build; the final full will rebuild exact reviewed source. No original process remains
live, and no unchanged full is started before review closure. Scope and platform limitations,
caller integration and no file-candidate approval/full B7 claim remain as above.

## Corrected source reviews closed; final full running

Correctness and design independently close source review at2a10d677 with no required findings.
They verify the four correction hashes, cumulative eight-path scope, clean tree/index and
whitespace, read the saved RED/27-pass evidence, and confirm both P2 dispositions. Directory
policies are preserved before files on original/staged/displaced paths; nested name/layout
support is retained. Fresh immutable Git binding guards recovery, moves/restoration and
acknowledgement, followed by a content recheck. Helpers remain private/cohesive without Host
coupling or a new framework. No atomic Git/filesystem guarantee is invented.

The accepted scope preserves existing note paths/access. First-created notes use checked
concept/root creation policy; the review requires no additional cross-label ACL propagation
rule. Reviewers run no tests/builds/native/UI/model/reference operations.

Root releases final current-source full after both closures. Owner starts original13479 on
unchanged reviewed2a10d677, rebuilds exact source, and retains that live handle with unique
publisher-reviewed-full.trx/log/exit. Source hashes and clean state match before start. No
terminal full result is claimed yet. Local publisher acceptance, Root coherent Main/runtime/
caller integration, platforms and full B7 remain open until their corresponding evidence.

## Local publisher gate accepted

Original13479 rebuilds reviewed source2a10d677 and terminates exit0:117passed/0failed/0skipped,
console3minutes27seconds, saved TRX208.4986378seconds. Exact command in Store worktree:

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --logger "trx;LogFileName=publisher-reviewed-full.trx" --results-directory .relate/publisher-review --logger "console;verbosity=minimal"
```

Root independently reads total117/passed117/failed0/Completed, all22 publisher cases and no
publisher failures. The95 existing Store cases also pass. Seven source/test and schema hashes
remain unchanged. Evidence-only note commit `e827824ae875388ddf09319cc72b471546d03483`,
parent2a10d677, changes only MindPublisher.md; note SHA82E8AA2F7098F9816C63C209B5C0538C3799B8ECCD76F8BB7B49F8F9A562188C.
Tree/index/whitespace are clean and no original test process remains live.

With both closed source reviews, the local R7 publisher increment is accepted. Root now stages
the coherent schema/Store/Host/App [integration](2026-11-17-startup-integration.md). Its caller
wiring, solution/replay/platform/Unix evidence, file-candidate approval and full B7 remain open.

Only controlled owned repositories and the pinned Relate binary are involved. No actual Root
store/data/ACL, native Copilot/model/auth/UI, reference project or external publication is exercised
by these tests. No result is inferred for the new directory-repair cases or Unix behavior on Windows.
