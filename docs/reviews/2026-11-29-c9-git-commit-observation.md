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

Step1 is now accepted. Step2 is next; steps2–4 remain unimplemented/open. This is not whole Git/C9 acceptance.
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
