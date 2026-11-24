# Source-bound publisher: R7 review candidate

Store-only work from prepared `cc6edf18a91639d145213b7ccd6e5db6539cee64`.
This is not full B7, file-candidate approval, App integration or platform acceptance.
The first tested candidate `297ee18` had two required findings: logical subdirectory/ancestor
policy loss and a missing fresh Git-binding check after staging/at publication/acknowledgement.
The separately authorized correction below implements both; independent rechecks and platform
evidence remain acceptance prerequisites. Its earlier112 passing tests did not close them.
All runtime inputs are controlled owned repositories and the checksum-pinned Relate binary;
no actual Root data, native Copilot/model/auth/UI or reference project is involved.

## Initial durable regressions

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~MindPublisherTests --logger "trx;LogFileName=publisher-red.trx" --results-directory .relate/publisher-review --logger "console;verbosity=minimal"
```

Original `40220` settled exit1:0passed/2failed. The successful old export left the source
checkpoint digest stale; the other original approval remained Conflict after the unrelated
dirty note reverted and reconciled. Both were actual owned Relate/API/filesystem cases.
No compilation/setup failure is counted as RED.

The identical command with `publisher-first-green.trx` ran as original `39982` after the first
implementation and settled exit0:2passed/0failed/0skipped (console duration23s). Durable logs,
TRX and exit-code files are retained in this worktree's ignored `.relate/publisher-review`.
Those two cases established only the first implementation, not the expanded requirements below.

## Authority and publication protocol

The selected immutable `SharedMindSourceBinding`, durable source identity/directory and original
event `exportSource` must agree before recovery. Startup checks pending AND conflicted events;
an unknown/different-source intent cannot be retargeted to another linked checkout. There is
no fallback to `ConstellateSchema.mindHash/exportHash/exportBackup`, no old-stage enumeration
and no path/content-hash adoption of a legacy intent. Unsupported old scope stays untouched or
conflicted. Each store owner retains its one selected source for its lifetime; trusted composition
still owns exclusive working-store/driver lifetime.

A private typed intent on that source records its exact identity/version/observed digest,
canonical snapshot fence, bounded target graph/digest and exact owned stage/backup paths. The
existing serialized writer captures the working graph; fixed native export writes parameters
inside a fresh private envelope. Source readback validates both protected bytes and exact typed
values against that working snapshot. Row/file/graph/byte bounds and framed hashing are reused;
only the exact known engine entries/derived views are excluded, without a `.cypherlite*` prefix
exemption. Existing configuration bytes, including BOM/CRLF, stay exact; a newly created ignore
contains `.cypherlite/`, `*.lock` and the exact `.cypherlite.writer` line.

The intent commits before either directory rename. A second serialized transaction checks the
source version, canonical fence, current bytes and supported metadata before publishing. A
post-rename comparison of the ACTUAL displaced directory rejects a final-check-to-move edit;
if the destination is still absent that original displaced object can be restored without
overwriting a newer object. Private stages/backups are retained on interruption. Existing target
paths are never fixed up with post-install ACL/mode setters. Data changes around rename/ack
reject success and leave later bytes intact. This is checked observation plus retained backups,
not an atomic filesystem compare-and-swap or a universal concurrent-save guarantee.

Recovery recognizes a target already installed at the exact intent digest, or resumes the
original source-bound prepared rename. An obsolete PRE-rename intent can be abandoned only
when the source again matches its current protected checkpoint; its private bytes remain, while
the original approval can prepare against current facts. A conflicted event is still retryable.
Unknown/changed bytes remain blocked until a fresh trusted reconciliation or explicit restoration;
they never become a new export baseline by being observed dirty. Reconciliation's old immutable
requests remain read-only. A caller performs fresh reconciliation, then explicit recovery; normal
session approval already invokes recovery. No background retry framework is added.

Any pending note candidate blocks the entire selected vault. Resolved-but-unpublished records
are ready for the NEXT approval cohort; this increment does not create such resolutions or
approve file candidates. Successful acknowledgement atomically advances that source's known
Published/Observed graph, digests, note checkpoints and lifecycle version, clears covered intent
state and marks only same-source approvals covered by its canonical fence successful. The
original imported baseline/pin/Origin claims and every canonical JSON/Seq/receipt remain unchanged.
Already-published resolved candidates are excluded from the current-only overlay while their
operational history remains. Actual captured/reconciled/reopened output therefore recognizes
authorized new words, state changes and heads without treating them as a manual structural edit.

## Supported access metadata

The owned stage receives the checked destination directory DACL (Windows) or mode (Linux/macOS)
and existing configuration/logical-note file policy BEFORE rename. First creation observes a
fresh owned empty sibling's inherited policy and checks the original parent again. It changes
no existing caller directory. Windows uses supported BCL access descriptors, rejects null DACLs
and requires an exact access-SDDL round trip; unsupported preservation fails closed. Directory
owner/group, SACL, timestamps and extended attributes are not claimed preserved by this scope.
The source/displaced object's original supported policy is checked, not rewritten over newer C.

The outer GUID envelope stays owner-private. An inner owned parent supplies the checked
destination inheritance policy while the stage remains hidden by that envelope, so native
inheritance need not substitute the envelope's unrelated private policy. This does not copy
Host ACL machinery or introduce a reverse project dependency. Windows inherited/protected
directory and configuration cases ran. Unix mode branches are implemented but unrun here;
changed-source platform checks remain required. Raw descriptors/SIDs/paths are private store
metadata and are never added to event JSON, tools, exceptions or public lifecycle results.

## Expanded evidence, failures and final verification

The first expanded command ran no tests because CA1416 rejected platform APIs inside lambdas
(`6173fd`). Replacing those with guarded loops preserved the platform checks and warnings-as-errors.
Expanded original `92702` then settled exit1:1passed/14failed of15 (95.9093s TRX timestamps).
The supported-access round-trip guard rejected native inherited-policy publication before the
expected interruption boundaries; the protected access case passed. These failures were retained.
After the inner owned-parent preparation, the focused access command below passed2/0/0,exit0,
12.6534s TRX timestamps (original `40586`). No effective-access equivalence or kernel cause is inferred.

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~PublicationPreservesDirectoryAndExistingConfigurationAccess --logger "trx;LogFileName=publisher-access-v3.trx" --results-directory .relate/publisher-review --logger "console;verbosity=minimal"
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~MindPublisherTests|FullyQualifiedName~RestartRecoversPendingExport|FullyQualifiedName~FailedMarkdownStage|FullyQualifiedName~GitIgnoreEditsParticipate|FullyQualifiedName~VaultRecoveryCannotConfuse|FullyQualifiedName~UnsupportedMindFiles" --logger "trx;LogFileName=publisher-affected-v4.trx" --results-directory .relate/publisher-review --logger "console;verbosity=minimal"
```

Affected original `45748` settled exit1:21passed/1failed of22,137.0179s TRX timestamps. Its one
new canonical-fence fixture injected an invalid generic HarnessObserved payload, which the
closed schema correctly refused before any Seq advance. This is fixture setup failure, not a
product RED. It now uses a valid raw UsageRead; no validation or expected Pending assertion was
weakened. The final source also compares staged literal values against the bounded working
snapshot and checks durable identity consistency. The old global-hash lost-ack simulation was
replaced by genuine retained-intent/rename boundaries with actual child stop/start.

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --logger "trx;LogFileName=publisher-full-v5.trx" --results-directory .relate/publisher-review --logger "console;verbosity=minimal"
```

Original `82341` settled exit0:112passed/0failed/0skipped,143.4458s between TRX run timestamps
(console duration2m22s). All17 new publisher cases passed in that same TRX, including the
corrected fence case. Existing source timestamp/privacy, pointer limits, Core atomicity/retries,
staged-failure, conflict and legacy approval tests also ran. Saved exit files and decoded TRX
counters agree. Production/tests were unchanged after this build; only this note was completed.
No full run is repeated to obtain a prettier focused label.

The17 new cases cover A approval while B is dirty, B revert and original conflict retry, exact
words/config/receipts, published capture/reconcile/reopen, immutable imported state, four durable
interruption boundaries with actual Relate restart, cancellation after intent, late prefixed
files and later edits after rename/at acknowledgement, the final-check-to-rename gap, a later
canonical fence and linked-source no-repoint. Controlled evidence inputs use actual owned file
bytes and synthetic failure facts, not a claimed recovery measurement or live harness recording.

At this first-candidate checkpoint, independent reviews, solution/Host/App integration, authored
replay and changed-source CI had not run. Power-loss/fsync, arbitrary filesystem adversaries, ownership/SACL/
extended-metadata preservation, full stable-home/clone acceptance and actual file-candidate
composer approval are not established. No protected contract/schema, Host, App, Root docs,
actual Root data/ACL, native SDK/auth/model/UI or reference project was changed or executed.

## Required review correction cohort

The immutable first candidate is `297ee1853b3d09a750385f3a44127c01611f6310`. Independent design
and correctness reviews identified exactly the two required boundaries below. Their original
evidence remains distinct from the first112-case suite.

### Directory and ancestor access

Original `2588` ran the new real Windows owned-directory regression against the first candidate
and settled exit1:0passed/1failed, `concept_directory_access_broadened`. A protected Revision
directory became accessible through the public root policy despite the file/root-only checks.
The correction captures/rechecks existing concept/ancestor directories, applies their policies
in parent-first order inside the private stage before file policies, and checks actual displaced
directory access. New version files inherit the supported existing concept policy. No installed
target setter or global ACL/ownership/xattr operation is added. Guarded Unix assertions retain
the0755 root/0700 concept case; they have not executed on this Windows host.

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~PublicationPreservesExistingConceptDirectoryAccess --logger "trx;LogFileName=publisher-directory-red.trx" --results-directory .relate/publisher-review --logger "console;verbosity=minimal"
```

An interim fail-closed relocation guard prevented flattening a nested source out of a private
ancestor. The owned pinned adapter check `23430` passed1/0/0 and established that clean nested
input IS accepted; permanent rejection would have cut the accepted scope. The test was therefore
strengthened to require successful publication, exact history/words, successor namespace,
ancestor policy and later capture/reconciliation. That new requirement failed as original
`84238`,exit1:0passed/1failed while the guard still returned Conflict.

The exporter now keeps known node-name/path projections and places new revision versions in
their known decision/head namespace; IDs/words remain independent of filenames. The pinned
producer/readback actually supports that layout. Original `64872` then passed1/0/0,exit0
(console12s) with a private nested historical note, an actual normal session-proposal approval,
successful export, preserved original/successor paths and access, and later reconciliation.
This is successful supported input, not a metadata scope cut or a fallback text/filename parser.

### Fresh Git binding

Original `60544` ran three owned same-checkout/same-bytes branch-switch cases and settled
exit1:0passed/3failed. Switching at IntentCommitted, BeforeRename or BeforeAcknowledgement
incorrectly yielded Succeeded. The test positively checks that checkout switched while the
protected bytes remained identical; neither path nor digest proves the original branch binding.

The immutable selected binding is now freshly validated after native stage/readback, at
recovery entry, before original/target/backup moves and before installed-target acknowledgement.
A final content comparison follows that acknowledgement check. A wrong current branch leaves
the actual approval/receipt and original source intent intact, without a success claim; recovery
under the original restored binding succeeds. This is bounded checked observation, not an
atomic Git-ref/filesystem transaction, arbitrary branch adoption or another model/session action.

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~SameCheckoutSameBytesBranchSwitch --logger "trx;LogFileName=publisher-branch-red.trx" --results-directory .relate/publisher-review --logger "console;verbosity=minimal"
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~PublicationPreservesExistingConceptDirectoryAccess|FullyQualifiedName~SameCheckoutSameBytesBranchSwitch" --logger "trx;LogFileName=publisher-review-repairs-green.trx" --results-directory .relate/publisher-review --logger "console;verbosity=minimal"
```

Combined original `9113` settled exit0:4passed/0failed/0skipped (console40s). It preceded the
successful nested-layout extension and the extra fresh-binding checks immediately before
backup restoration.

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-build --no-restore --filter "FullyQualifiedName~MindPublisherTests|FullyQualifiedName~RestartRecoversPendingExport|FullyQualifiedName~FailedMarkdownStage|FullyQualifiedName~GitIgnoreEditsParticipate|FullyQualifiedName~VaultRecoveryCannotConfuse|FullyQualifiedName~UnsupportedMindFiles" --logger "trx;LogFileName=publisher-repaired-affected.trx" --results-directory .relate/publisher-review --logger "console;verbosity=minimal"
```

Corrected affected original `61705` settled exit0:27passed/0failed/0skipped,243.2233s between
TRX run timestamps (console4m2s). This covers all22 publisher cases, including successful nested
publication/capture/reconciliation, directory policy, three branch-switch boundaries, and the
five selected existing export/integrity cases. The saved exit code, individual outcomes and
TRX counters agree. Production/tests were unchanged after the compiled nested-layout check;
only an explanatory code comment and this verification note changed after the affected run.
At this affected-check checkpoint the corrected full suite was held for the two narrow
independent rechecks. This27-case result did not replace full integration/platform evidence.

## Reviewed full local result

Both independent source rechecks closed at `2a10d677a8380c8c3a8468e176ddafe5e1bf4fbf` with
no required remaining findings. Correctness verified the two directory/source-binding repairs,
paths and receipt preservation; design verified layout/access preservation and the private
helpers. Existing Interaction layouts/access remain preserved. A first-created Interaction uses
the checked concept/root creation policy; deriving another ACL from a separate Revision namespace
would invent policy and is outside this preservation scope.

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --logger "trx;LogFileName=publisher-reviewed-full.trx" --results-directory .relate/publisher-review --logger "console;verbosity=minimal"
```

This command rebuilt that exact reviewed source and ran once as original `13479`. It settled
exit0:117passed/0failed/0skipped,208.4986s between TRX run timestamps (console3m27s). All22
publisher cases and all95 existing Store cases passed. The saved log, explicit exit file, TRX
counters and individual outcomes agree. The seven code/test hashes remained identical before
and after the run; the protected schema hash remains
`E8AF47F9F51C2B3FDC3EC94BA0AFC1083A93DB2926C73DA5155B85C32373A75C`.
Only this evidence note changed afterward.

This closes the reviewed local publisher increment, not coherent Main/caller integration or
full B7. Solution/Host/App integration, authored replay, changed-source Windows/macOS/Linux CI,
actual file-candidate approval, native SDK/model/UI and Root user-data publication remain unrun
for this increment. Unix mode assertions have not executed on this Windows host. No additional
unchanged full run is used to extend that evidence scope.

## Windows integration repair: owned-stage inheritance conversion

The later integrated source `a747bfc` failed original CI44029394578 attempt1 on Windows:
1,536passed/32failed across all11 suites (Store28, Host2, App2 failures). Linux and macOS each
passed1,568/0/0. Most Windows export cases returned Conflict before their later publication
probes. The logs contain no descriptor/earliest-access-guard facts, so the exact runner cause
is not yet established. A separate native MarkdownNames pipe-close failure and debugger startup
status are retained without attributing them to an access-policy transition.

The repair starts from clean isolated `e23f407b230e62dabb36ef821ae06825583f4542`, not Root
user data. Three controlled real-file cases create legacy inherited root/concept/configuration
access using public BCL creation with supplied security descriptors. The intended descriptors
are positively read back without AutoInherited. Original `58257` then genuinely failed3/0,
exit1, under the unchanged stage verification. An earlier missing-Xunit compile failure ran no
tests and is excluded from RED evidence.

Original `74192` retained the same3 failures with only fixed internal diagnostic facts added:
root/directory/file entry kind, expected/actual controls32772/33796, full raw DACL equal and
ACE counts3/3. The earliest local rejection is the owned-stage setter verification, where the
native setter added only AutoInherited1024. No identity, path, SID, descriptor, source words or
raw exception appears in those facts; they are not added to ledger/HTTP/MCP contracts.

[Microsoft's automatic-inheritance documentation](https://learn.microsoft.com/en-us/windows/win32/secauthz/automatic-propagation-of-inheritable-aces)
describes setting AutoInherited when converting security descriptors to the current inheritance
model. This supports the measured local setter behavior; it does not prove generic effective
access equivalence or the unobserved runner descriptor shape.

Only owned-stage setter verification now admits exact non-null raw DACL/control equality, or
an unprotected legacy descriptor gaining only AutoInherited with every other control and every
ordered raw DACL byte unchanged. A prior AutoInherited/AutoInheritRequired/Protected flag blocks
the conversion path. Buffers are never normalized or mutated. Original-source, preflight and
actual-displaced comparisons are unchanged and remain strict. No native ACL API, Host helper,
installed-target setter, global permission change or exception suppression is introduced.

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~LegacyInheritedAccessSurvivesOwnedPublication --logger "trx;LogFileName=legacy-access-red-v2.trx" --results-directory .relate/windows-publication --logger "console;verbosity=minimal"
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~WindowsPublicationTests --logger "trx;LogFileName=stage-setter-green.trx" --results-directory .relate/windows-publication --logger "console;verbosity=minimal"
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~WindowsPublicationTests --logger "trx;LogFileName=stage-source-boundaries.trx" --results-directory .relate/windows-publication --logger "console;verbosity=minimal"
```

Original `20379` settled21/0/0,exit0 (console22s): the3 real legacy cases plus18 controlled
predicate cases. Original `29261` settled27/0/0,exit0 (console1m3s) after adding six real
source marker-only changes at IntentCommitted/BeforeRename across root/concept/configuration.
They retain actual later source policy and reject publication. Final coverage additionally
requires the same committed approval receipt/canonical JSON to recover without replacing the
later policy, plus a default-ambient case that emits only the fixed stage facts if it fails.

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~WindowsPublicationTests|FullyQualifiedName~MindPublisherTests|FullyQualifiedName~RestartRecoversPendingExport|FullyQualifiedName~FailedMarkdownStage|FullyQualifiedName~GitIgnoreEditsParticipate|FullyQualifiedName~VaultRecoveryCannotConfuse|FullyQualifiedName~UnsupportedMindFiles" --logger "trx;LogFileName=windows-publication-affected.trx" --results-directory .relate/windows-publication --logger "console;verbosity=minimal"
```

Original `63572` settled55passed/0failed/0skipped,exit0,214.2967s between TRX run timestamps
(console3m33s). Its28 Windows access
cases, all22 publisher cases and five selected existing export/integrity cases passed. Durable
TRX/log/exit files are under this worktree's ignored `.relate/windows-publication`.
At this affected checkpoint full Store, independent final source rechecks, coherent integration/
replay and corrected-source platform evidence remained pending. Windows-specific bodies return at guards on other platforms;
their runner pass counts do not establish Windows behavior there. Root data/ACLs, native SDK,
model, UI and reference projects are untouched.

Both independent final source reviews closed at
`26894b7a2498e9d7009f710300f2fe83010cf0dd` with no required findings. Correctness verified
the narrow predicate, strict source/displaced guards, real source-race preservation and same
approval receipt/canonical retry. Design/privacy verified the focused helper, fixed diagnostic
shape and lack of Host coupling. Both verified the exact three-file hashes/scope/clean tree and
whitespace; neither reviewer executed tests.

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --logger "trx;LogFileName=windows-publication-reviewed-full.trx" --results-directory .relate/windows-publication --logger "console;verbosity=minimal"
```

Original `51560` rebuilt the exact reviewed source once and settled145passed/0failed/0skipped,
exit0,215.9078s between TRX run timestamps (console3m35s). All28 new Windows cases and all117
existing Store cases passed, including the two Markdown readback cases. Saved counters,
individual outcomes, log and explicit exit agree. Before/after code SHA256 remains
`2B8C63541A626FC97778E18FAF4A98395502F9FE61CA7D4A5A8722E2CC2F0355`; test SHA256 remains
`2A9FEB60BD2E35B3D630C03D56C724A16955AF0662821EB34F6729EB0A254810`. The protected schema
hash remains `E8AF47F9F51C2B3FDC3EC94BA0AFC1083A93DB2926C73DA5155B85C32373A75C`.
Only this evidence note changed after the run.

This closes the local reviewed repair. Integrated Host/App/replay and corrected-source platform
verification are next. The exact original Windows CI cause remains unconfirmed; these local
results do not attribute the earlier native readback/debugger outputs or establish full B7.

## Remaining Windows displaced-access repair

Later original CI44037091547 attempt1 at `a183022` completed Linux/macOS1,596/0/0, while
Windows completed1,577passed/19failed (Store17/App2; Host209 passed). Its default owned case
reported `owned_publication_access:null`, establishing only that the stage-setter mismatch
snapshot was absent. It did not identify the remaining refusal. The exact runner cause remains
unconfirmed. This cohort starts from isolated `e84b96ae796dc8bad4b457cf138528b7efd52378`;
Root source, permissions and data remain untouched.

Fixed internal per-attempt phases and the first refusal now distinguish source/fence/digest,
parent/source access, stage application, displaced access, target move and acknowledgement.
Access snapshots contain only closed entry kind, controls/counts, raw-ACL equality and bounded
inherited-marker counts/other-byte equality. No path, SID, descriptor, user sentence, token or
exception text enters these diagnostics or any public/ledger contract. Successful no-intent
and already-succeeded paths are not recorded as refusals. Existing comparison predicates stay
unchanged; observations do not authorize a write.

Owned qualification first showed a native legacy-checkout move changing32772→36868 with6ACEs.
The source was positively unchanged immediately before the move. Original `57523` settled3pass/
1fail; the narrower `guard-before-move.trx` command settled2pass/1fail,exit1,382ms. These are
owned native-operation observations, not an inferred platform-wide mechanism.

The actual publisher regression `59218` then settled0pass/1fail,exit1 (console6s), with its
first refusal at DisplacedAccess: root32772→36868,6→6ACEs,6Inherited markers lost/0gained and
other ACL bytes also different. Source/pre-move checks had passed; stage mismatch remained
absent. This is the genuine local product RED. It does not prove identical runner causality.

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~PublicationFromAnOwnedUnprotectedLegacyCheckout --logger "trx;LogFileName=legacy-checkout-publication-red.trx" --results-directory .relate/publication-guards --logger "console;verbosity=minimal"
```

Rather than admitting a different source/backup descriptor, the correction uses a separate
owned empty backup parent beneath the unchanged owner-private GUID envelope. LayoutVersion2
fixes its path to `displaced/backup`; stage setters remain confined to the separate `target`
subtree. On Windows the creation request copies the immutable recorded logical-parent DACL/
controls, deliberately clears AutoInherited in that NEW EMPTY object's request, and demands
exact raw-DACL/control readback. Original source/parent/displaced comparisons remain strict.
Existing backup parents are read/checked only; they are never recreated or reset around data.
The versioned expectation derives solely from persisted Access.Parent bytes, never a fresh
live-parent lookup. Unix mode setup also precedes the first backed-up child and is read-only
on recovery; native Unix execution for this changed cohort remains pending.

[Microsoft's new-object DACL documentation](https://learn.microsoft.com/en-us/windows/win32/secauthz/dacl-for-a-new-object)
warns that parent ACEs can participate in creation. This is why the empty object's actual
readback must exactly match the deliberate request; there is no universal creation normalizer.
An initial checked-parent candidate `36829` failed3/pass2 because native creation omitted the
requested AutoInherited marker on the current-parent cases, despite identical raw ACLs. The
explicit creation request then passed original `13050`:5/0/0 (console14s), including the real
legacy publisher, ambient default and native move qualifiers.

Missing LayoutVersion means only the original `backup` path. Unknown versions and contradictory
paths reject. A still-unmoved legacy intent can be forgotten/reprepared only after exact bound
source/content/fence/access checks; its private bytes and approval remain. An already displaced
legacy backup or installed target retains its original path and must satisfy the existing
checks; unknown policy is preserved and blocked. No old path is silently retargeted.

Expanded topology original `91895` settled10pass/1fail,exit1 (console57s). The changed-carrier
fixture removed inherited traversal grants from its own unprotected backup and its cleanup
failed UnauthorizedAccess; that fixture error is excluded from product RED evidence. It was
corrected to use a protected source so the actor changes only the intended parent. The exact
owned failed fixture was restored to owner access solely for cleanup and removed; Root data
was never involved. Focused original `53104` then settled49pass/2fail,exit1 (console2m51s).
Those two new parent actors handed an UNMODIFIED BCL descriptor back to the setter, so no
write occurred; they are also fixture failures, not product REDs. Fresh modified descriptors
and positive changed readback corrected those cases: `27276` passed3/0/0 (console24s), retaining
actual later source/root/parent policy, exact approval receipt/canonical JSON and explicit retry.

Five further nonpropagating/protected-source requirements genuinely failed in original `98893`:
0pass/5fail,exit1 (console39s). Late parent BeforeRename, backup parent OriginalMoved/BeforeAck,
and canonical-fence recovery restore paths incorrectly succeeded despite a positively observed
policy change. Fresh READ-ONLY checks now precede original/target/restore moves and ACK. Unknown
later policy is not reset or overwritten; actual backed-up bytes/metadata and the original
canonical approval/receipt remain. Restoring an original is blocked under unknown parent policy.
An explicit caller-restored original can discard a stale prepared wrapper only under the same
source/content/access conditions, retaining that wrapper rather than rewriting its later policy.

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~APositivelyChangedNonpropagatingPolicy|FullyQualifiedName~AChangedPolicyBlocksCanonicalFence" --logger "trx;LogFileName=late-readonly-guards-red.trx" --results-directory .relate/publication-guards --logger "console;verbosity=minimal"
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~APositivelyChangedNonpropagatingPolicy|FullyQualifiedName~AChangedPolicyBlocksCanonicalFence|FullyQualifiedName~PublicationFromAnOwnedUnprotectedLegacyCheckout" --logger "trx;LogFileName=late-readonly-guards-green.trx" --results-directory .relate/publication-guards --logger "console;verbosity=minimal"
```

Original `86916` settled8passed/0failed/0skipped,exit0 (console1m2s). Final coverage also asserts
successful isolated-parent retry and explicit owned original-restore/new-wrapper recovery,
without resetting the later backup-parent policy.
All commands retain TRX/log/explicit exit files under the ignored `.relate/publication-guards`.
At this focused checkpoint final affected coverage, immutable source rechecks, full Store,
integration/replay and changed-source platform acceptance remained pending. Windows-only bodies guard-return on Unix and their
runner pass counts are not Windows proof. No SDK/model/auth/UI/reference project was run.

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~WindowsPublicationTests|FullyQualifiedName~MindPublisherTests|FullyQualifiedName~RestartRecoversPendingExport|FullyQualifiedName~FailedMarkdownStage|FullyQualifiedName~GitIgnoreEditsParticipate|FullyQualifiedName~VaultRecoveryCannotConfuse|FullyQualifiedName~UnsupportedMindFiles" --logger "trx;LogFileName=publication-guards-affected.trx" --results-directory .relate/publication-guards --logger "console;verbosity=minimal"
```

Final affected original `82147` settles83passed/0failed/0skipped,exit0,213.9734s between TRX run
timestamps (console3m33s). All56
Windows publication cases, all22 publisher cases and five selected existing export/integrity
cases pass. This includes successful isolated-parent retry, original-moved restart with unchanged
backed-up policy, unknown/contradictory layout rejection and explicit caller restore/new-wrapper
recovery retaining the later carrier policy and original approval receipt/canonical JSON.
Source/tests remain unchanged after the build; this note alone adds terminal evidence.
At that affected checkpoint independent final source rechecks and the full run remained held;
integration/replay and corrected-source platform checks are separate. The original runner
cause is still unconfirmed despite the genuine local displaced-access regression.

Both final source reviews closed at `dde2639db14ba42ac9f3e9a6233069be8ee6da55` with no
required remaining findings. Correctness verified the measured backup-topology repair, immutable
version2 expectation, legacy paths, source/parent/carrier guards at moves/restore/ACK and same-
receipt recovery. Design/privacy verified the separate subtree, creation-only policy, strict
comparisons and fixed diagnostics. Both verified all four hashes, scope, clean tree and whitespace;
neither reviewer executed tests. The saved83-case affected result was independently read.

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --logger "trx;LogFileName=publication-guards-reviewed-full.trx" --results-directory .relate/publication-guards --logger "console;verbosity=minimal"
```

Original `59922` rebuilt the frozen reviewed code and ran once:173passed/0failed/0skipped,
exit0,224.4712s between TRX run timestamps (console3m43s). All56 Windows publication cases and
all117 other Store cases passed. Saved log/exit, TRX counters and individual outcomes agree.
Before/after hashes are unchanged:

- MindExport.cs: `2E98D0E431B9DB4FDFE270AA47FE5AE778DB91FC46BDCFD463DB08862CA804B9`.
- MindPublicationAccess.cs: `541D547E9951DAB47F9CE8E10EEEAB20FD80EA7F710114B0F9AAD0FCC62C2FDC`.
- WindowsPublicationTests.cs: `1A5DAF517282E192A85A25EC1E7BA7F576021DBDCCBCF3DF3E2B0618FBDE79A9`.
- Protected schema: `E8AF47F9F51C2B3FDC3EC94BA0AFC1083A93DB2926C73DA5155B85C32373A75C`.

Only this evidence note changed afterward. The local reviewed correction is ready for coherent
Main/Host/App integration, replay and corrected-source CI. Those checks and native Unix execution
are unrun for this cohort; neither local success nor review closure establishes the exact original
CI cause, full B7, actual Root publication, SDK/model/UI or reference-project behavior.

## Installed-access test oracle alignment

Original CI44049215342 attempt1 at `1fe658e` completed Linux/macOS1,624/0/0 and Windows
1,623passed/1failed. The sole failure was the unprotected case of
`PublicationPreservesDirectoryAndExistingConfigurationAccessWithoutAPostInstallSetter`, after
ExportStatus.Succeeded, at the old literal original/installed ACCESS-SDDL equality assertion.
Its log contained no descriptor facts, so that original runner delta is not proved. The
production publisher and all source/displaced/fence/receipt guards remain unchanged from
accepted `55eafd34fcd3d06952408b6b24b1d69412dbf269` in this test-only correction.

The same unprotected test case now creates an owned legacy directory from its ambient inherited
template and positively reads back AutoInherited absent. It does not change the caller parent
or force a protected parent. The protected case and Unix mode setup remain. Original `53305`
genuinely reproduces the old assertion:1passed/1failed,exit1 (console17s). Directory AND config
read32772→33796,6→6ACEs, full ordered raw DACL equal. Export succeeded; the protected case passed.
This is local evidence of an outdated assertion against already accepted native-stage semantics,
not a new production defect or proof of the original CI's exact descriptor shape.

The same fixture additionally reads the actual post-setter stage at BeforeRename, the original
source and the actual backup at OriginalMoved, through the existing owned test probe. Source
and displaced descriptors must remain EXACT in all access controls and full ordered raw DACL.
Installed root/config must exactly match that actual stage; no rename drift is accepted.
Original `76065` then reproduces1pass/1fail,exit1 (console18s): source/displaced and installed==
stage checks pass, both stage/installed deltas are only+AutoInherited1024 with full raw ACLs equal,
and the old final SDDL assertion still fails. An earlier CS4007 span-across-await fixture compile
failure ran no tests and is excluded from RED evidence.

Only that stale oracle changes: independent test assertions keep non-null full raw ACL equality
and every other control bit exact, permitting only the measured one-way stage+AutoInherited
change when original Protected/AutoInheritRequired/AutoInherited are all absent. They call no
production comparison helper. Original source, displaced and stage→installed equality stay exact;
configuration bytes are checked too. Production's protected/malformed/ACE/control negative
matrix and source/carrier/receipt guards are untouched. Failure facts contain only fixed kinds,
numeric controls/counts and equality booleans, without SDDL/SID/path/source text.

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~PublicationPreservesDirectoryAndExistingConfigurationAccess --logger "trx;LogFileName=published-access-phases-red-v2.trx" --results-directory .relate/publication-assertion --logger "console;verbosity=minimal"
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~PublicationPreservesDirectoryAndExistingConfigurationAccess --logger "trx;LogFileName=published-access-phases-green.trx" --results-directory .relate/publication-assertion --logger "console;verbosity=minimal"
```

Corrected focused original `86171` settles2passed/0failed/0skipped,exit0 (console18s), retaining
all phase and exact installed-policy checks. All logs/TRX/explicit exit files are retained under
the ignored `.relate/publication-assertion`.

Both independent final source reviews close with no required findings at test SHA256
`C13FB4B8C2B5C4757D93B1C8CA442A91BBFB370D1837F2AD964F3903357C7601` and the then-frozen
note `1EAFB8894E20B291D1846E91ACEB7A27D1D8DA1FCE00A45610845442C0082AE9`. Correctness and
design/privacy verify the independent oracle, exact source/displaced/stage→installed checks,
safe diagnostics, protected/file behavior and two-path scope/whitespace/production equivalence.
Neither reviewer executes tests; saved phase RED/green are independently read.

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~WindowsPublicationTests|FullyQualifiedName~MindPublisherTests|FullyQualifiedName~RestartRecoversPendingExport|FullyQualifiedName~FailedMarkdownStage|FullyQualifiedName~GitIgnoreEditsParticipate|FullyQualifiedName~VaultRecoveryCannotConfuse|FullyQualifiedName~UnsupportedMindFiles" --logger "trx;LogFileName=published-access-affected.trx" --results-directory .relate/publication-assertion --logger "console;verbosity=minimal"
```

Final affected original `15315` settles83passed/0failed/0skipped,exit0,271.5104s between TRX run
timestamps (console4m30s). It retains
the actual phase checks, the protected case and all unchanged Windows negative/race/receipt
coverage. The reviewed test hash remains unchanged; all production/schema diffs remain empty.
At this affected checkpoint full Store and corrected-source CI remained pending. No full B7
or original runner-delta proof is inferred from this test-only correction.

The reviewed test plus affected evidence was frozen in
`9831b1aff2c98dcf7cd0214156400eab07e55c9b`, an exact two-path child of `55eafd34` with no
production/schema changes. The following full command rebuilt that unchanged reviewed test:

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --logger "trx;LogFileName=published-access-reviewed-full.trx" --results-directory .relate/publication-assertion --logger "console;verbosity=minimal"
```

Original `87329` settles173passed/0failed/0skipped,exit0,269.1620s between TRX run timestamps
(console4m28s). Saved counters, individual outcomes, log and explicit exit agree. Test hash
`C13FB4B8C2B5C4757D93B1C8CA442A91BBFB370D1837F2AD964F3903357C7601` remains unchanged;
all production/schema bytes are unchanged from `55eafd34`. Only this evidence note changes
afterward. Both source reviews remain closed on the same test code; their remaining note-only
evidence check is separate. Local test correction is ready for integration/platform verification.
Corrected-source CI and the exact original runner descriptor delta are still unverified; no
actual Root publication, SDK/model/UI/reference behavior or full B7 acceptance is claimed.

### Native Windows access application (24 November candidate)

Native isolation shows the modern security setter reinheriting a legacy five-ACE DACL into
nine entries. The bounded candidate uses the documented nonpropagating filesystem setter
for legacy descriptors on owned unpublished paths, retaining strict ordered-ACL/control
readback. Already-modern descriptors use SetSecurityInfo to preserve their existing
AutoInherited marker. Populated owned descendants are protected and verified before parent
policy application; final logical directory/file policies are then applied top-down.
Independent review extended this boundary to the entire validated owned target wrapper,
including private siblings outside stage; its full protection/readback phase precedes the first
modern setter. A controlled native regression confirms actual broadening without this step.

Existing logical entries retain their captured access. New logical entries use native empty
creation templates derived from their actual checked parent policy, including allow/deny
inheritance; reserved private engine views remain private. Fresh metadata carriers have only
current-user effective access, with independent inherit-only copies of parent rules. Stable
byte-identical ordinary allow/deny projections may be deduplicated on these new carriers;
no original/source/backup comparison is normalized. Exact human words, ledger transactions,
intent/recovery topology, concurrent source/parent edits and receipt fencing remain unchanged.
See [the repair record](../../docs/reviews/2026-11-24-windows-access-repair.md) for source-bound
native RED/green results and verification still pending. No full qualification is implied.

Final affected Store61/0/0 and complete Store320/0/0 pass, exit0. All9 reviewed source/test/project hashes remain unchanged. Independent final evidence reviews precede clean full qualification; no other-platform, manual or final-release acceptance is implied.

25November follow-up: native call boundaries handle long owned names, and metadata-only handle reads retain actual legacy Inherited flags. Exact source/backup/stage guards and writer API/rights/CREATE_NEW behavior stay unchanged. Native6, originalApp3, affectedStore66, completeStore325 and completeApp513 pass with unchanged App source/default long roots. Full requalification remains required; see docs/reviews/2026-11-25-windows-native-paths.md.
