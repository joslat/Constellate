# C9 Git commit observations — 29 November 2026

## Required result and dependency order

C9 still requires a Git watcher that identifies actual file versions. The accepted file recorder
currently emits path/digest without commit proof. A checkout HEAD stamp does not prove membership
of that file version in a commit. The normal App recording wiring is accepted separately.

Deliver this behavior in dependency order, without redefining completion around a HEAD-only check:

1. Read-only proof that exact captured bytes occur at an exact path in an exact named commit.
   Reuse the Store's guarded Git discovery/process reader; no new process framework. A positive
   result carries repository identity, commit/blob/digest/path and observation time. Working-file,
   index, line-ending normalization and branch guesses cannot supply positive proof.
2. Add a durable append-only association for an already recorded artifact, including a commit
   observed after the native process ended. Existing FileWritten/receipt content must stay immutable;
   no rewritten retry, duplicate artifact or inferred commit author. Review the representation before use.
3. Wire an owned read-only watcher and its lifecycle to the existing Host/App recording path,
   with original process/task joins, bounded missing/unavailable states and no new recipient authority.
4. Verify the real Git→Host→Relate→App path and exact version lineage. Keep controlled component
   evidence separate from actual native harness and native UI/final joint acceptance.

All4 Git delivery stages are accepted within their bounded component scope. Current native App/human and whole C9 acceptance remain open; see the final Stage4 section.
The full delivery objective, milestone76/91 and all outstanding platform/human/release gates remain.

## Active exact-content proof

Source is isolated at D:/cq/gp1/a, branch codex/a-git-artifact-proof from07d95a6. Two new Store source/test
files reuse actual-Git fixtures and the existing guarded five-second process reader and original joins.
The resource bound matches existing captured file versions (1MiB). Full literal commit IDs are required;
only exact regular blobs count. Missing/mismatching versions remain unproved, including staged-only
bytes or CRLF bytes changed by Git normalization. Existing newer edits are never changed.

Object reads must disable replacement objects and lazy fetch; they must not execute configured filters,
text conversions, repository hooks or network retrieval. Installed native Git is2.56.1.windows.1;
--no-lazy-fetch is supported. See the official [Git options](https://git-scm.com/docs/git) and
[raw object reader](https://git-scm.com/docs/git-cat-file) documentation. No new dependency is introduced.

Tests first: exact Unicode/CRLF bytes, old versus newer/staged data, linked worktrees, regular-file
modes, literal paths/full IDs, replacement objects, filter non-execution, cancellation/resource bounds
and locally owned partial-clone non-fetching where supported. No model or UI process is involved.
The same native verification runner/cache is reused; no full Store/solution repeat is selected.

The full joint native scenario still requires native UI observations and actual human composer input.
The active goal currently forbids initiating computer use. Its historical26November capture failure
is retained as history, not reasserted as a newly tested runtime failure. No synthetic/headless run
will be used to close that native/human gate.

## Observed proof baseline

```powershell
pwsh -NoProfile -File D:\cq\gp1\e\Invoke-GitProofChecks.ps1 -Label red-01 -Filter 'FullyQualifiedName~Constellate.Store.Relate.Tests.GitArtifactCommitProofTests'
# 15 facts:3 controls passed/12 missing-feature failures/0 skipped; build0warnings/errors
```

Actual baseline source is a null-return scaffold with a cancellation check. All12 failures are
NotNull/Throws capability assertions; actual repository fixtures, including the local file://
partial clone with a verified missing promisor blob, completed.529source inputs/130compiled outputs
stayed stable and original build24456/test54796 plus waits/drains closed. TRX SHA256:
50F9D25108A391ABCA460A7D3CAD0F1D3BA6CD4137E1143A1B78112F63A4D33C.
Both baseline physical files are preserved in owner-private e/red-01/changed-source.

Root now released implementation only in the new proof class, with tests frozen. This is15 new
actual-Git cases, not a full Store/solution run or watcher acceptance. No model, UI, ledger writes
or contract changes ran. The completed App source-identical disposable worktree was also retired
after its remote source backup and verified archive/frame preservation; its evidence remains.

## Initial GREEN and required object-type review fix

```powershell
pwsh -NoProfile -File D:\cq\gp1\e\Invoke-GitProofChecks.ps1 -Label green-01 -Filter 'FullyQualifiedName~Constellate.Store.Relate.Tests.GitArtifactCommitProofTests'
# 15 passed,0failed/skipped; build0warnings/errors (2.87s), test21s
```

Original60256/15772 and both waits/drains closed;529source/130outputs stayed stable. TRX SHA256:
B75DC6884C9F0C49789EBC02F5EA8DDBD5B33C26D00B968C51A14B77BE4DFC29.
SourceD19A80EA6241A800889A91313D17D50E26B6C1077A6DC0E9257142E0E7FA0C0E.
Tests remained byte-identical to RED. The130 compiled files are preserved and every original/entry
hash verified in proof-runtime.zip (131entries),SHA256:
E0EDBE1F3F6956AE7E5AAFE1F138B6C6F08DB72E7B6F1752E6791EF19081D27B.

Final design review identifies requiredP2: ls-tree regular-file mode/type text does not independently
prove the referenced object has typeblob. Git can peel a tag when asked for blob bytes; a crafted
regular tree entry pointing to such a tag can pass the current checks if tag and target byte lengths
match. See the official cat-file documentation linked above. Source acceptance is held. Author is
adding one genuine raw-object/equal-length regression against unchangedD19 first; Root will verify
RED, then release the minimal exact-blob type guard and rerun16 affected cases. Original15-pass
source/runtime/evidence is preserved; no other scope, full-suite repeat or model attempt is selected.
## Accepted proof component; watcher still open

The requiredP2 was reproduced with real Git before fixing: red-02 ran exactly1 case and failed
its desired Throws assertion after tag/tree/equal-length/peeled-byte preconditions passed.
Build0warnings/errors,0skipped;529source/130outputs stable; original57868/52196 joins closed.
TRX SHA256:A29083CAE1250B9DA6017BA9F6FAAC414CB64FD4BDF27E65B1940057939DC915.
Both physical files and the original15-pass runtime remain preserved.

The fix adds one guarded actual-object-type query requiring exactlyblob before size/content reads.
No other production file, helper, timeout, permission or recovery policy changed.

```powershell
pwsh -NoProfile -File D:\cq\gp1\e\Invoke-GitProofChecks.ps1 -Label red-02 -Filter 'FullyQualifiedName=Constellate.Store.Relate.Tests.GitArtifactCommitProofTests.RegularFileTreeEntryReferencingATagCannotBecomeACommitProofByPeeling'
# 1 failed,0passed/skipped; intended missing type-guard regression
pwsh -NoProfile -File D:\cq\gp1\e\Invoke-GitProofChecks.ps1 -Label green-02 -Filter 'FullyQualifiedName~Constellate.Store.Relate.Tests.GitArtifactCommitProofTests'
# 16 passed,0failed/skipped; build0warnings/errors; original waits/drains closed
```

Final16 includes unchanged prior15 and the one new real-object regression.529source/130compiled
outputs remain stable. Original45576/6580 are terminal, including their original waits and both drains.
Final TRX SHA256:020E3618368EF5457D47B5F6B1A18B754CFC09C54A448CE259FE776F5B57DCBC.
Source SHA256:CC763BE73DC4E7E58E8A0E51FCD1D1B64FA02FB8FE3AF59AAC0D828B890A0493.
Tests SHA256:C4EF1B392E6918F56C2291699871420AFF555B6EE2559F1AD9394985E028AF96.

Both independent final source/evidence reviews accepted the exact-content proof with no remaining
required findings: correctness native_window_correctness_review; design native_ui_design_review.
P2 is closed. Sourcef924a5fb4e1380463a8d72ace42dd09cfee21d3b is integrated974017ec65f364bae4b84e0d395d846ebf8787f4;
both changed physical source files exactly match the tested manifest at integration.

The final130 runtime files/131 zip entries are preserved with all original/entry hashes verified in
owner-private proof-runtime-final.zip,SHA256:
57453382BB90ED135A9CFB612623826C604A1F67F08D90326EE9D71F1D323C19.
After archive/review closure,12 inactive generated bin/obj directories were cleaned (0.02GiB),
D free6.82GiB. Original checkout, failed runs, source branches, references and evidence are retained.
The previously integrated disposable App source checkout was retired separately after preservation.

Accepted scope: a read-only witness of exact content at a full commit/path, with regular-object,
resource, replacement/filter/non-fetch and repository-binding protections. It does not prove an
agent authored/committed the file. There is no ledger association, watcher or Git→App workflow yet.
No model, native GUI, full Store/solution/release repeat or other-platform acceptance ran. Shared
provider estimate stays4.69/5USD;0.31 available, actual charges unknown. Overall76/91 and the full
delivery goal remain active. Next is the append-only late-association representation, then watcher
lifecycle and actual Git/Host/Relate/App verification; no existing FileWritten/receipt may be rewritten.

## Stage2 decision: separate durable membership observations

Under the standing delegated build/contract authority, add ArtifactCommitObserved at the end of
SceneKind and a closed artifact-commit-v1 payload containing Artifact{id,path,digest} and
Git{repository,commit,blob,byteLength}. At is when the trusted owner observed membership, not an
author/commit timestamp. It references the original producing session/harness even after exit.

This event does not rewrite FileWritten or Artifact.commit, create a new file version, change
SUPERSEDES, restart a session, approve a rule, create a delivery or attribute a commit to an agent.
A version may occur in several commits. Its relation is membership of exact bytes at the exact path.

Projection requires a dedicated ArtifactCommits capability plus HostIdentity, reserved host: identity,
source owner constellate-git, normalized observed provenance and an exact trusted in-process
ArtifactCommitEventBinding matching scope/time/fields. The binding is never read from event JSON.
Flags or a copied payload alone do not authorize projection. Ordinary recipient privileges remain.

The graph extension is additive: a repository-scoped GitCommit identity and Artifact-[:OBSERVED_IN]
relationship retaining path/digest/blob/byteLength/first observation time/source. Schema v2 gains a
GitCommit.id uniqueness constraint, following existing additive run/worktree/hand-over extensions.
Existing artifact path/digest/legacy commit and source receipts stay immutable. Distinct commits may
share a version; repeated membership has no duplicate graph effects; contradictory, missing-artifact
or foreign-session associations must fail. Exact-source acknowledgement retries retain original receipt.

Contract tests/scaffold are active in isolated D:/cq/gc1/k from9ca77a3. The closed grammar and trusted
binding will pass focused checks and both independent reviews before downstream Store implementation.
No Store/Host/App watcher implementation is active yet. This contract gate is part of stage2, not a
new delivery milestone or a change to the full four-stage Git goal. No model/GUI/paid run is selected.

### Stage2 contract baseline

```powershell
pwsh -NoProfile -File D:\cq\gc1\e\Invoke-ContractChecks.ps1 -Label red-01 -Filter 'FullyQualifiedName~Constellate.Contracts.Tests.ArtifactCommitContractTests'
# 13 facts:4 controls passed/9 expected missing grammar-binding failures,0 skipped; build0warnings/errors
```

Original53304/1692 and original waits/drains closed.531source inputs/89compiled outputs stayed
stable. All9 failures are intended Throws/True assertions for missing grammar, field/scope/time
binding and size/path/hash validation. TRX SHA256:
B3C3D3FB1690DAD30E552E0646075FFDE12DC96184B20BC7B5FC5D9F43D4E980.
The5 baseline physical files are preserved in gc1/e/red-01/changed-source. Root released the minimal
closed grammar and owner-binding implementation with the13 tests frozen; schema/Ledger contract
notes are included before final review. No Store/Host/App implementation is released yet.

### Stage2 contract gate accepted

```powershell
pwsh -NoProfile -File D:\cq\gc1\e\Invoke-ContractChecks.ps1 -Label green-01
# All413 Contracts cases passed,0failed/skipped; build0warnings/errors
```

This includes all13 new membership cases.531source inputs/89compiled outputs remained stable;
original57952/57508 and their original waits/both drains closed. TRX SHA256:
DF2F04055C1CCD870270C7BAD4821CF7C76BBB9143608A1986B1A5A8CB8CFB34.
Both independent final reviews accepted the contract/schema definition for downstream implementation
with no required findings: correctness native_window_correctness_review; design native_ui_design_review.
All7 changed source files match the tested manifest; committed/integrateda29b987c43c1bcf1bb9f16197e3b4cdb92e377de.
The89 runtime files/90 zip entries are preserved with every original/entry hash verified:
3F3102FC37088EFD18BB0B1567D3168BC1A3DDE19982C2613383D2982371F8B0.

The final contract uses the simple namespaced GitCommit.id = 'gitcommit:' + repository + ':' + commit.
The trusted ArtifactCommit binding is JsonIgnored. It supplies no authority through serialization.
This gate proves grammar/authority compatibility and defines semantics, not Store effects.

After both contract reviews passed, Root prepared isolated Store checkoutD:/cq/gc1/a at the same
reviewed revision and copied the tested contract bytes exactly. Tests-first Store work is now active:
real Git plus real Relate, existing fixtures/process ownership, narrow projection and pre-dedupe
integrity seams. The native watcher, Host/App wiring and full Git/joint acceptance are not started.
No provider/GUI run or broad qualification repeat is selected. Existing records and original failures
remain preserved; source contracts use the standing delegated build authority.

### Stage2 Store baseline observed

```powershell
pwsh -NoProfile -File D:\cq\gc1\e-store\Invoke-StoreChecks.ps1 -Label red-01 -Filter 'FullyQualifiedName~Constellate.Store.Relate.Tests.ArtifactCommitProjectionTests'
# 8 real-Relate facts:2 controls passed/6 expected missing projection-access failures,0skipped; build0warnings/errors
```

The database startup/schema and actual Git fixtures ran; test duration9s. Failures are expected
Applied/Throws assertions.533source inputs/130compiled outputs stayed stable; original51100/59928
plus original waits and both drains closed. TRX SHA256:
E5A90C023758862FEE909D41D73BD73DB3937FFC00C35D5485D7B578D7A44DC1.
Four baseline physical files, including unchanged intake code before the new integrity seam, are
preserved under gc1/e-store/red-01/changed-source.

Root released the bounded Store implementation with8 tests frozen. It validates original artifact
ownership/content before effects and receipt recovery, adds exact membership through fixed Cypher,
retains first-edge provenance, and checks applied effect integrity without upgrading old raw receipts.
Final native Store checks/reviews remain pending; no Host/App watcher or full Git acceptance yet.
The reviewed contract runtime was preserved before its completed disposable checkout was retired.

### Initial Store GREEN; one recovery finding held for correction

Initial8/8 real-Store cases passed,0failed/skipped/build0warnings/errors, test12s.533source/130compiled
outputs stayed stable; original41204/24176 and waits/drains closed. TRX SHA256:
EF670F6B29074269E9A2EFBDA4C109E37811D4E588CE1AC49E22724FC7D7CA3F.
The candidate runtime130 files plus80 baseline/green fixture files were archived with every original/
entry hash verified (211entries),SHA256:
28DD889D0EF614E7A4A2F7E5BD81F7552418E35EFB0DA3F68C1A8AC52AAEB3A4.
Four candidate physical source files are also preserved under e-store/green-01/changed-source.

Both reviewers agree on one requiredP2: after an applied association loses its graph edge, a fresh
SourceId/At can be mistaken for a new membership and replace first provenance. Exact-old-source
recovery checks alone are insufficient. Stage2 acceptance is held; no other required findings.

Root reproduced the direct fresh-source case against unchanged production before fixing:

```powershell
pwsh -NoProfile -File D:\cq\gc1\e-store\Invoke-StoreChecks.ps1 -Label red-02 -Filter 'FullyQualifiedName=Constellate.Store.Relate.Tests.ArtifactCommitProjectionTests.FreshSourceCannotRecreateALostAppliedMembershipBeforeOrAfterNativeReopen'
# 1 failed,0passed/skipped; desired Throws assertion, build0warnings/errors
```

Actual failure is the first direct fresh-source refusal assertion; the after-reopen path was not
reached in RED.533source/130outputs stable; original16180/26160 and all waits/drains closed.
TRX SHA256:F1347E1E15B43CFC474B4B79F04FC7E26F1F38647225A5AA027A8B787AB1395F.
Both original8 facts remain unchanged; one new fact covers fresh observation before/after native
reopen. Four exact failure source files are preserved under e-store/red-02/changed-source.

A narrow independent applied-membership identity lookup is being added, using existing operational
SceneEvent metadata/query patterns. Earlier applied proof plus missing edge must fail atomically;
it must not repair/recreate an edge or replace its source/time. No new public grammar/schema, old
artifact mutation, framework, Host/App watcher or model/UI run is introduced. Final9 affected checks
and changed-finding reviews follow; original8-pass and failed evidence remain preserved.
## Stage2 accepted: durable membership and effect integrity

The recovery P2 is closed. A small internal artifactCommitKey (SHA256 of the fixed artifact/repository/
commit tuple) is stored atomically only on applied membership events. Current access now checks the
unique applied semantic origin independently of edge presence. Lost edge plus original proof is an
integrity error, not a new observation or an opportunity to replace first provenance. No repair, old
receipt/artifact rewrite, public grammar/schema change or framework was introduced by this fix.

```powershell
pwsh -NoProfile -File D:\cq\gc1\e-store\Invoke-StoreChecks.ps1 -Label green-02 -Filter 'FullyQualifiedName~Constellate.Store.Relate.Tests.ArtifactCommitProjectionTests'
# 9/9 real-Store facts passed,0failed/skipped; build0warnings/errors; original waits/drains closed
```

Final9 includes unchanged initial8 plus the new recovery fact's direct and actual native-reopen paths.
533source inputs/130compiled outputs stayed stable. Original6064/53068 and their original waits and
both drains closed; no detached process/result was substituted. TRX SHA256:
783CF96DB87B2528ED059944A02CA36CE49FD4EC0E4413BD806EA903139D4D97.
Final module SHA256:E993258B94F4BC7E01F9F76B62BC59FF2B8C0A17DE18625BFCB9919EA2137468;
intake5A3E395DD91452BF4AD555890C8AABB855827980FCC2A15053061DC95933BF78;
tests739A731B0B0B4AA571C94A75E9939BDBD4DB6A023F6B05ED398C9885433E8BBC.

Both final independent reviews accepted Stage2 Store projection with no remaining required findings:
correctness native_window_correctness_review; design native_ui_design_review. This follows the
separately accepted413-case contract gate. Source06d3e75e4baf79c639c2f20125d72b1e09c1fb85 is integrated
4042fd2e742e3fe2a3124af23bc438140af9dfda, all4 changed physical files exact to the final tested manifest.

The final130 runtime files and all135 owned baseline/regression/green fixture files were preserved
and every original/entry hash verified (266entries) in store-final-runtime-fixtures.zip,SHA256:
26E2C8432FDB7F93A876066B1EE7AF7FACFD9752AF81EEE2286103FA6B36DD23.
Initial8-pass evidence, original failed cases and their exact source snapshots remain separately
preserved. Only12 inactive generated bin/obj folders and the archived disposable fixture copies were
cleaned,0.02GiB recovered; D free6.81GiB. The completed contract checkout had already been retired
after its separate source/runtime backup. Original user checkout/changes/reference projects and both
original failed qualification runs remain untouched.

Accepted behavior: separate post-exit membership for an existing producer/version, multiple commits,
atomic refusals, immutable first provenance, current authority before receipt recovery, no raw upgrade,
loss/corruption detection and real Relate close/reopen. Legacy FileWritten/Artifact.commit, lineage,
checks, control/decisions/deliveries and lifecycle remain unchanged. Data is component fixture data;
this does not supply installed-native harness/App or human/native visual acceptance.

Git stages1–2 of4 are accepted. Next is the owned read-only watcher/Host wiring, then actual Git→Host→
Relate→App verification. Whole C9 and76/91 remain open. No paid model, native GUI, full Store/solution
or release qualification repeat, or other-platform acceptance ran. Provider estimate remains4.69/5USD,
0.31 available and actual charges unknown. Mainb08d77f remains the last fully qualified main; reviewed
bounded work is backed up on the existing development branch.

## Stage3 active: owned watcher and narrow HEAD reader

The accepted owned-file06/07/08 package stays complete8/8. Current Git delivery remains2/4;
this is subsequent C9 work, not a reset of06. Source baseline963b63e is preserved and pushed.
Two clean owned track worktrees were prepared: A at D:/cq/gw1/a for the narrow Store HEAD seam,
B at D:/cq/gw1/b for Host watcher/configuration/tests. Root owns the shared Store source copy.

ReadHeadAsync reuses the existing guarded Git discovery/process reader. It returns one full
local commit and the existing opaque physical repository identity; replacement objects/lazy
fetch stay disabled. It does not inspect working files/index, hold HEAD fixed or claim history
completeness. Before/after discovery binds the result to the same physical checkout/common/Git dirs.

```powershell
pwsh -NoProfile -File D:\cq\gw1\e-a\Invoke-HeadChecks.ps1 -Label green-01 -Filter 'FullyQualifiedName~Constellate.Store.Relate.Tests.GitHeadObservationTests'
# 4 passed,0 failed/skipped; build0 warnings/errors
```

Actual native Git cases cover ordinary/linked/detached identity, an independent repository,
locked newer working bytes/index plus repository-command non-execution, unborn/missing/cancelled
reads and full SHA256 commit ids.534 source inputs/130 outputs stayed stable; original build28992
and test51280 plus their retained waits/stdout/stderr drains closed. TRX SHA256:
D86778D487F0D88E7453242C9760703C23CF05D8A82D81D9E9A44D3344E322C8.
No RED baseline was required for this new reader; it is not a reproduced defect repair.

Host authoring is active: a default-off, lifetime-owned modest polling loop starts only from
confirmed known FileWritten receipts, uses exact content proofs, admits a separate trusted Git
event and keeps observing after the recipient ends. Uncertain failures retain the exact first
intent for explicit owner retry; recipient authority stays unchanged. Tests and both final reviews
are pending. Stage3 is not accepted. No native harness, GUI, model, full solution/qualification
or other-platform check ran. Shared provider estimate remains4.69/5USD; actual charges unknown.
## Stage3 review regressions and bounded fixes

Initial Host build green-01 ended1 with two CS9124 test-fixture errors; production compiled but
no tests ran. All535 source inputs stayed stable, original57520/wait/both drains closed, and the
five changed physical source files are preserved. Root corrected fixture disposal to use its
existing Repository/Store properties. No test failure or component pass is claimed for that build.

The two independent reviews identified required P2 findings only:

- Recovery: fresh HEAD discovery preceded reconciliation of a retained immutable append. After
  an actual Applied append lost its acknowledgement, changing HEAD to an unborn ref prevented
  acknowledgement recovery. Root's real Git/Relate regression fails Expected1/Actual0 confirmed.
- Resources: all file/observed-commit negative pairs and matching first intents were retained for
  the entire Host lifetime. A new inert, trusted capacity option and real limit1 regression show
  the old watcher admitting a second membership rather than stopping unavailable. No OOM or
  stress-run claim is made.

```powershell
pwsh -NoProfile -File D:\cq\gw1\e-b\Invoke-WatcherChecks.ps1 -Label red-01 -Filter 'FullyQualifiedName~GitWatcherRetryReconcilesTheFrozenAppendEvenWhenHeadBecameUnavailable|FullyQualifiedName~GitWatcherStopsAtItsFiniteObservationLimitWithoutDroppingTheFirstMembership'
# 2 failed at the intended assertions,0 passed/skipped; build0 warnings/errors
```

The watcher implementation stayed exactly C4F47CCA979CC6156667567D103574B7E470BDC848086D1994CE136B06FDF509
for RED. Capacity configuration was inert there.535 source inputs/423 outputs stayed stable;
original7924/64084, retained waits and both pipe drains closed. TRX SHA256:
3C317CA671F93D1953E21DEB0D552EC0EA6082E214926558FD59EECEE980C3B6.
Exact changed source and eight relevant compiled-module copies remain with the failed run.

Root implemented the bounded corrections: reconcile first intents before fresh discovery, clear
negative cache on HEAD transition, retain at most1024 positive/pending intents (owner may lower
this to1..1024), and stop unavailable before a further first admission without evicting identity.
The original observer/Run/joins and least-authority path remain. Final source is FF27DA6A; tests
C8BAF0A3 preserve the six prior fact bodies and add the two actual regressions. green-02 is running
all8 watcher facts plus directly affected Handoff cases; final review/evidence acceptance is pending.
The independent source rereview is clear so far. Stage3 remains active, Git2/4; stage4 is unstarted.
No model, GUI, full qualification or other-platform run occurred. The shared estimate is unchanged.
## Stage3 accepted and integrated

```powershell
pwsh -NoProfile -File D:\cq\gw1\e-b\Invoke-WatcherChecks.ps1 -Label green-02 -Filter 'FullyQualifiedName~Constellate.Mind.Host.Tests.RealLedgerFlowTests.GitWatcher|FullyQualifiedName~Constellate.Mind.Host.Tests.Handoff'
# 102 passed,0 failed/skipped; build0 warnings/errors (19.74s), tests178s
```

Eight real Git/Relate watcher facts and94 affected Handoff cases pass. Both actual RED regressions
now pass without changing their assertions; the lost-ACK/unborn-HEAD case also recovers its exact
first intent when the retained-intent limit is full. Defaults/opt-in/applied-receipt admission,
post-exit versions, mismatches/newer edits, recipient transport refusal, lost/raw acknowledgements,
unavailable HEAD, finite admission and original uncooperative-write shutdown all verify.

535 source inputs/423 compiled outputs stayed stable. Original33052/63532, retained waits and both
pipe drains closed with exit0. TRX SHA256:
297F3AF685B844CE51A4C972B2A53EF2E2234BC0E57A814B56D7D0BFCEA5F822.
The four separately verified HEAD-reader facts remain4/4; their source is unchanged.

Both final reviewers accept with no remaining required findings: correctness
native_window_correctness_review; design native_ui_design_review. Both P2s are closed.
Final source pins: GitFF27DA6AB7B8E8013DEB4607DE182B388D85E72D43643BDCC66E8F2CCA63DA62;
configuration028F8056FA8E6C35C9A84EF4983AC9268A53ADD9A6A9F448E3CF9788E96F005F;
serviceC073140BB90E190ECF36D7F08C433DB16CBB36184EA82AFD4E3E402B4EF2E1D7;
testsC8BAF0A3AF26AF151B5421AAF57CBA56236BFFB03B0A7779F4BFF31C19D50C4D.

Store source97924a1c6de8937011a1fd8379189f278e614775 and dependent Host source
 e6e666f90a8261107d30259a9e91eb815c456171 are fast-forward integrated; no source merge was needed.
All535 Host-run physical inputs match the coordinator, plus the separately tested new HEAD test.
Thirteen prior canonical-identical formatting copies were preserved privately before alignment.
Source branches and the approved development backup were pushed/read back; main staysb08d77f.

One compact archive preserves95 exact changed-source, relevant compiled-module, manifest and
final evidence files (96entries), every entry hash verified: owner-private
D:/cq/gw1/stage3-accepted-source-modules.zip, SHA256:
C6BD6D744373F7E13137FD72E584F67874694F2A496A742A41731010748C9E70.
It is not a self-contained runtime: unchanged third-party assets are regenerable from pinned
inputs and are not duplicated. Original compile failure, both RED failures and their source/module
copies remain separately preserved. Only2303 owned generated files/3.36GiB plus inactive clean
checkout copies were removed after process checks, verified preservation and remote source backup.
D free6.82GiB. Source originals, references, both original qualification failures and real stores remain.
Historical runner paths now refer to retired checkouts; recreate the pinned source before reuse.

Accepted scope: an opted-in Host owns the actual read-only polling loop, uses only confirmed
known artifact versions, observes full local commits after recipient exit and records a separate
trusted membership without rewriting original FileWritten, lineage, receipts or lifecycle.
Negative caching covers one HEAD; positive/uncertain first intents are capped at1024 (trusted
owner may lower1..1024). Hitting capacity stops unavailable without dropping retry identity.

Git delivery is3/4. Next is normal App opt-in and real Git→Host→Relate→App correlation. Native
harness/App/UI and final joint acceptance remain separate and unrun; human approval and genuine
platform/release gates remain. No model, GUI, full solution/qualification repeat or other-platform
run occurred. Shared estimated spend4.69/5USD is unchanged; actual charges unknown. Whole C9,
overall76/91 and the full delivery goal remain active. Stage4 has not started.
## Stage4 active: normal App and real-ledger correlation

Stage3 is accepted before this work starts. One fresh App checkout D:/cq/ga1/d, branch
codex/d-git-commit-observations, is pinned to3643fb4. The existing App runner, D-side TEMP and
package cache are reused. No source is changed in the original checkout or reference projects.

Confirmed gaps: normal ConfigureHandover omits AllowGitObservations, and the artifact inspector
shows only immutable ArtifactNode.Commit from FileWritten. The new path must use existing
file-tool consent and show later observed associations separately, without changing that field,
producer/session end, original receipts, rule deliveries or exact words. Missing/raw-only/unmatched
and future-fence observations cannot create a displayed association.

Focused criteria and expected/observed states are recorded in the companion JSON. Real Git,
MindHost, Relate, normal App composition and rendered controls are required for this component.
Existing controlled-recipient fixture observations remain labelled controlled; they do not prove
an installed native harness, native window/mouse behavior, human usability or final joint acceptance.
No model or GUI launch is selected. All required component checks and both final reviews must pass;
no scoring average can waive a failed invariant. UI/UX scoring stays at its separate existing gate.

[Structured component scenarios](../acceptance/evidence/2026-11-29-c9-git-app.json).
## Stage4 accepted: normal App correlation

Sourcec3208982ea90a3235c91068d7dc89a1bd474a4c4 is independently accepted and fast-forward
integrated. All539 physical tested inputs match the coordinator. Four canonical-identical
formatting copies were preserved before aligning their bytes. No Contracts change was needed.

Normal App consent now enables the owned Git observer with existing file-tool opt-in. Separate
Applied-only, exact-version commit associations preserve ArtifactNode.Commit, original producer,
receipts, session end and selected-sequence fences. Inspector producer/check links remain above
the history, with three associations per page and first/previous/next/latest controls. The Host
status and1024-intent/read-only disclosure remain scoped; Git retry never launches a recipient.
A failed Git retry has its own notice and cannot revoke confirmed handover.

A genuine owner-close P2 was reproduced: a cooperative Git append could hold the serial gate
while App shutdown joined final receipts before Host disposal supplied cancellation. The trusted
JsonIgnored owning-workspace token now cancels only the Git loop/append before ledger and
recipient joins; Host receipt APIs remain alive for original drains. Default cancellation is None;
no recipient grant or end-of-session fact changed. Intended RED:1 failed, TRX
C2E84FA87E2149D2BF6BA7A5C41446F7B2A5352BF2E758EE825C1B7DF78BC9A8.

```powershell
pwsh -NoProfile -File D:\cq\ga1\e-host\Invoke-HostChecks.ps1 -Label green-01 -Filter 'FullyQualifiedName~Constellate.Mind.Host.Tests.RealLedgerFlowTests.GitWatcher'
# 9passed,0failed/skipped;0warnings/errors; original38264/58716 waits and both drains closed
```

Host source539/output423 stable; TRX:
65CC7956CF3CB7ACBA77465E502322BC617FEE573FBC019678121DA53613B091.

```powershell
pwsh -NoProfile -File D:\cq\ga1\e\Invoke-AppChecks.ps1 -Label green-02 -Filter 'FullyQualifiedName~Constellate.App.Tests.ArtifactCommitProjectionTests|FullyQualifiedName~Constellate.App.Tests.HandoverTests|FullyQualifiedName~Constellate.App.Tests.ReplayTests'
# 37passed,1failed,0skipped;0warnings/errors; original46628/58740 waits/drains closed
pwsh -NoProfile -File D:\cq\ga1\e\Invoke-AppChecks.ps1 -Label green-04 -Filter 'FullyQualifiedName~Constellate.App.Tests.HandoverTests.GitObservationsUseNormalAppConsentAndRealHostLedgerThenRenderSeparateFencedMemberships'
# 1passed,0failed/skipped;0warnings/errors; original61048/64128 waits/drains closed
```

The38 distinct affected App cases are accepted compositionally:37 unchanged retained passes
plus the corrected integration case. This is not a claim of one full38-case green run. The final
run retained539source/476compiled inputs unchanged. Its TRX:
F5B89B2F5F18B24C96F1F873806A9E87600DCB0FE67945E9B0343E82497B7306.
The retained37-pass TRX remains0BBF21DD72C0964B6684B7A4E1F67A7E6A4644FBA9EF9C753DFFB180CFA9F3A3.

The failed integration fixture had two concrete defects, neither justifies relaxing production
validation. First it emitted checkpoint-lab instead of the actual live:<GUID> binding workspace;
the Host correctly refused it. Correcting that left a second Receiving failure. A test-only capture
and rethrow exposed InvalidOperationException from Dispatcher.RunJobs inside the background
recipient callback. Intended diagnostic RED02 TRX:
EA4B9F8660BED02CD05E143EE53F15C6873D0D3E0BABFAF64B45F1AD1AEB528F.
WaitGit now pumps UI jobs only when Dispatcher.UIThread.CheckAccess succeeds. Polling delay,
deadline and all assertions are unchanged. The original failed runs, exact changed source and
changed test modules remain preserved, including the earlier compile-only helper return error.

The real controlled scenario confirms same-HEAD new known versions, three exact memberships,
post-recipient-exit recording, unchanged newer user edits, no uncommitted attribution, selected
fences, unavailable HEAD and owner retry/stale-button refusal without recipient relaunch. Five
pure projection facts and synthetic1024-row pagination also pass. The synthetic case is not
observed history. Prior accepted Store9 durable reopen evidence is reused; full App reopen was
not newly exercised.

Both final independent reviewers accept with no remaining required findings: correctness
native_window_correctness_review; design native_ui_design_review. Both actual headless frames
were inspected: git-app-controlled-observer-status.png and git-app-controlled-artifact-membership.png
under private D:/cq/ga1/headless-frames/. They show3confirmed/watching after recipient end,
separate commit membership and legacy Commit:notreported, with producer links preceding history.
Graph crowding belongs to the still-open D9 usability review; these are controlled renderings,
not native window/mouse, human composer or installed-harness App acceptance.

Git delivery is4/4 within this component scope. Whole C9/H15/D9 and overall76/91 remain open.
No paid model, native App GUI, new full solution/release qualification or other-platform run
occurred. The last full clean Windows qualification remainsbcb90cc/3511/all12stages. Under the
user's demo-first direction, broader recorder breadth waits behind the first current native/human
use case. Original source, local changes, references and both original qualification failures remain.

### Preservation and cleanup

Accepted source and public records are remotely backed up at895f704 (codec320898). The private
compact archive D:/cq/ga1/stage4-source-evidence.zip retains188 files/189 entries,5,549,400bytes,
SHA256 66C865DD5C1B5AD9ECA436C7E32A7BBAE359D80930BA714BB5FBD61A6647CDE9.
Every entry was read and verified. It includes exact changed source/modules, run manifests/TRX,
original failed-run evidence, both new headless frames, tracker captures and keyless replay state;
it is not a self-contained runtime. Original evidence also remains loose privately.

After confirming the source was integrated/pushed, the checkout was clean, no owned runtime was
active and no reparse point was present, only D:/cq/ga1/d was retired. This removed2540 generated
files/4,694,370,600bytes (4.37GiB); D free grew from2.39 to6.80GiB. The user-facing tracker server
was retained. Original C checkout, real stores, references, package cache and original failed
qualifications were untouched. Historical command paths need a recreated pinned source checkout.
