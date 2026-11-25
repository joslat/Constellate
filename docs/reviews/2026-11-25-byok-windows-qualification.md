# Integrated BYOK source: automated native Windows qualification

25 November 2026. Clean reviewed1b5c4089c4f91f1105c71452049d2a02524c785a completed the
original command ONCE from independent short checkoutB in a non-elevated NoProfile shell:

`pwsh -NoProfile -File tools/release/Invoke-ReplayKitQualification.ps1 -RunSolutionTests`

Result: Passed=true, Stage=complete, exit0; all12stage exits0 and successful stderr empty.
11suites/2,956executed/2,956passed/0failed/0unexecuted. SDK/Relate/restore/build pass;
build5m01.86s, zero warnings/errors. Separate113helpers/13qualification/21nativefailure
checks pass. Both final independent correctness/design source/artifact reviews accept with
no remaining required findings. This is automated native Windows engineering qualification.

## Environment and source binding

Windows10x64/PS7.6.9, pinned SDK and checksum-verified Relate1.0.1. ShortTEMP/TMP/home/cache
were reapplied in the actual shell. Disposable Git-init/delete, symlink-create/read/delete
and durable-flush/rename/readback pass in source and temp, with bounded owned cleanup.
Source is clean before/after. All42reviewed pins match in frozenB and authoringN. Handover
8013a32 and current mainb742aa9 are ancestors; original source/evidence are retained.

Source bundle SHA256:266D8666DDCEC07DBC16A84955316BBB081495184CC484E2420D69400F3DD5A0.
QualificationJSON SHA256:81BD8B0877CDF857682C69B7AA72FAFAAA9499ABDFBDD8364B31C67F8D98AB92.
ManifestSHA256:5461AD972554FEA80482465E1F0F266654BBFAE8FA0ACD954AB10C660F8579B4.

Raw report: `D:/cq/c13/b/.relate/native-qualification/d1406e9e795c42ab87b524e6452aa14f/qualification.json`.
Coordinator/audits: `D:/cq/c13/evidence/qualification-1b5c408-windows`.

## Actual tests and artifacts

| Suite | Passed |
|---|---:|
| checkpointlab.tests.dll | 61 |
| constellate.app.tests.dll | 555 |
| constellate.budget.tests.dll | 247 |
| constellate.checks.tests.dll | 31 |
| constellate.contracts.tests.dll | 387 |
| constellate.memory.tests.dll | 59 |
| constellate.mind.host.tests.dll | 379 |
| constellate.mind.tests.dll | 6 |
| constellate.recorder.ahp.tests.dll | 585 |
| constellate.recorder.hooks.tests.dll | 321 |
| constellate.store.relate.tests.dll | 325 |

All individual result/definition/execution/entry identities and counters reconcile; no skipped,
duplicate, incomplete or failing evidence counts toward this result. Source pins and raw stage
results are independently rechecked. Both actual642-file inventories match exact size/hash/
containment,311tracked build inputs and7public inputs.

The original and relocated kit verification preserves authored21event and recorded22event
routes:24rows, exact approved words, expected stale holders and original child absence; no UI
initialized. Both copies pass the existing6-assertion CLI1.0.109notice regression, including
2955exactbytes/SHA B9680937E10425BF19862908856C16ED274E6B81A1368BD62BE7A757EAB21628.

Comparison to accepted8a9 baseline rehashes all642old files:614identical,28rebuilt repository
binaries/symbols,0paths added/removed. Whole dependency-notice JSON is byte-identical, with
52dependency identities and21package/path notice associations rehashed. Libraries/runtimeTarget,
SDK/CLI asset bindings and unresolved rights remain unchanged. Runtime/project/public-source
diff is exactly the10accepted C/App C# paths; other such inputs unchanged. The C/App source
reviews and D9policy/calculator reviews are reused; no redundant runner-approval round.

## Complete private evidence set and packaging finding

Primary archive: `D:/cq/c13/evidence/windows-qualification-1b5c408-d1406e9e.zip`

839,054,170bytes;2,186sourcefiles plus identical inventory (2,187entries).
SHA256:07E1C338716DC2B46730F48E5D6A321B170C63B76BEF0FA45047C6A0E268F1CA.
Every entry and corresponding original was independently decompressed/rehashed, with zero
missing/duplicate/unsafe/size/hash/reparse mismatches.

P2: the original five-area archive omitted the separate replay-kit-builds subtree. This is
an evidence-packaging gap; no source/test/qualification rerun was required. Preserve the
primary unchanged and bind the missing originals through this indexed companion:

`D:/cq/c13/evidence/windows-qualification-1b5c408-d1406e9e-publish-logs.zip`

3,978bytes;9sourcefiles/3,367bytes plus EVIDENCE-SET.json (10entries).
SHA256:BD7AB9B1F99236AC56A9885FA765ECCDED76257B24239536163C0574EBF52546.
It retains successful publication logs, actual controlled native exit42 stdout/stderr/failed
marker and the17-byte diagnostics obstruction FILE. Its manifest binds the unchanged primary
archive and qualificationJSON hashes. Both reviewers independently verified every companion
entry/snapshot/original and closed P2. All originals and the initial archive are retained.
The124completed component evidence files/1,707,320bytes are also copied and rehashed.

## Acceptance and remaining gates

Correctness accepts the complete linked suite/stage/source/inventory/notice/delta evidence and
companion binding. Design accepts actual replay/failure witnesses, all primary archive entries
and originals, all companion entries/originals, and truthful scope. No required findings remain.
Terminal reporting refresh and normal approved publication follow without another review loop.

No actual Bitdeer inference/model access, new real joint workflow, native GUI capture, human
H15 approval, D9quality score, new Linux/macOS, rights, feature-freeze or final release acceptance
was run or inferred. ReleaseReady/NativeGuiAcceptance/NewPersonAcceptance remainfalse. Historical
failed holders/causes that were unconfirmed stay unconfirmed; prior failed runs remain preserved.
