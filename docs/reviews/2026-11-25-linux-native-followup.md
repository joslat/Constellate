# Current-source Linux qualification follow-up

25 November2026. Same H11 qualification phase after accepted clean native Windows dc818eb.

Current status: Reviewed repair7df09c7 and accepted Windows/Linux qualification records are published on main atff09145. The original checkout safely fast-forwards from known clean18feb946 and stays clean; local ignored data and all historical evidence are preserved. Both native runs2887/0/all12stages and both final reviews pass. Next is manifest-bound notice-gap preparation under the unchanged RC profile; actual macOS/manual/human/freeze/new-person/release gates remain open.
The historical original App exception stays unconfirmed; Docker original outcome remains unknown.

## Initial Docker runner and preflight (historical)

Local Docker CLI29.1.3 reaches the existing desktop-linux daemon29.1.3. It reports
Linux/x86_64, Docker Desktop, kernel6.6.87.2-microsoft-standard-WSL2. No UI is launched and no
existing container, volume, context or daemon setting is changed. This supplies an available
Linux runtime; macOS remains unavailable and unaccepted.

Cached official SDK image mcr.microsoft.com/dotnet/sdk:10.0-noble-aot has immutable identity
`sha256:e96336b35b4d989e13fa701b84dbf7b1a751368352714ed2c869327130f09770`.
A no-network, read-only ephemeral probe (no host mounts) observes SDK10.0.404, Git2.43.0 and
x86_64. PowerShell exists but its default cache initialization fails against the read-only
/root/.cache path; fontconfig is absent. This is a runner-only prerequisite probe, not a
qualification invocation or product failure. Its original output remains in the local chat.
No full Linux qualification has started.

## Bounded runner preparation and planned verification

Use a fresh isolated derivative of the pinned cached SDK image with required native font
libraries/fonts; give PowerShell/.NET a writable private cache/home. Keep all changes inside
that runner. Capture its final image identity, tools, native libraries, effective non-root UID
and actual OS. Existing user containers/volumes/caches remain untouched.

Export only committed Git source from the frozen dc818eb checkout into a bundle. Clone it on
a NEW positively named Linux volume; verify exact HEAD, clean status, all11 reviewed source
pins and current generated progress snapshot. Exclude Windows ignored evidence and local
changes from the transfer. Use private Linux temporary/cache/output paths and verify disposable
Git initialization/deletion and symlink creation/deletion under the actual test user first.

After runner prerequisites pass, invoke the original full qualification command ONCE on exact
dc818eb, preserving all native evidence and failures. Record this as Linux/amd64 container
verification on a native Linux filesystem, separately from the completed Windows run. Reconcile
all11 suites/identities/counters, helper/kit/replay/failure/source stages and both manifests;
obtain independent actual-evidence audits. Preserve the existing workload and original failure
records. No macOS, native GUI, new-person, freeze or final-release acceptance follows from it.

## Docker prerequisites before the original attempt (historical)

A second isolated base-image probe uses writable private XDG caches and records SDK10.0.404,
PowerShell7.6.10, Git2.43.0 and Ubuntu24.04.5LTS. The absent fontconfig prerequisite is resolved
inside a NEW derived image only, by installing libfontconfig1/fonts-dejavu-core. Derived image
identity: `sha256:440c8257e017c681bc8f9d77eabd7475eb301b3ab7a7516b12c3ff3fecfcd1a8`.

A NEW labelled Linux volume holds the committed-source clone and private home/cache/temp.
Source bundle SHA256: `8C67A33EB355CCD36ACB0FE035074CF358A9B4159A8F77FDFC6BAB5F3286AD71`.
The native clone is clean at exactdc818eb. Probe runs asuid1654(app),gid1654 with working
SDK/PowerShell/Git and native fontconfig present. Existing user volumes and containers are not
mounted. Eleven reviewed pins and disposable Git/symlink checks still precede the original
full invocation; no full Linux qualification has started yet. All original setup logs/image /
volume identities and bundle are retained under ignored coordinator evidence.

## Original Linux attempt: Docker transport lost; inner outcome unknown

The reviewed Windows work and records are published on main at
`bef5ed2d90b99bdd512a59edb55629ab69050c14`. The original Windows checkout is fast-forwarded
only after confirming exact old main/clean status; it remains clean. Qualified production/tool
inputs are unchanged fromdc818eb. All original failed and passing Windows evidence is retained.

Linux preflight passes asuid1654 with all11 exact source pins, current progress snapshot and
Git/symlink initialization/read/deletion in both source and temp. The original full-command
wrapper is launched once on the fresh native volume, retaining the named container and volume.
At01:53:27UTC, Docker's client exits125 with `error waiting for container: unexpected EOF`.
Its captured stdout proves that the new session's prerequisites passed. The actual inner
qualification exit/stage/JSON has not been recovered. Transport125 does not establish product
failure, skipped tests, qualification success or whether the inner command completed.

A subsequent original-container state read does not respond. One bounded15second read also
times out. Only the strictly identified owned metadata client is stopped; no daemon, test
container, VM, user container or volume is stopped/restarted/deleted. No qualification retry or
repin is attempted. Preserve the original named run and recover its marker/nativeJSON/stages
when the Docker API is readable; inspect bounded relevant diagnostics without changing shared
services. Native Windows PASS remains accepted. Linux/macOS/full portable acceptance is open.

## Confirmed Docker VM incident and recovery boundary

A narrowly scoped53-line original VM log excerpt is retained under ignored coordinator output
as vm-storage-incident.excerpt.log, SHA256:
`BAC7C4804CDABF3A0BF851F808AF9D994EE730F55FF5D9B00D580A0F961DC329`.
At01:53:25UTC the VM logs an offline devicesde, write I/O/EXT4 errors and lost synchronized
page writes. Dotnet/PowerShell/containerd/dockerd process faults follow, then Docker clientEOF.
Both root and the independent correctness reviewer verify this sequence. Why the device went
offline is unconfirmed; no OOM, disk-full, antivirus or Constellate defect is inferred.
A later read-only WSL inventory reports docker-desktop Stopped and Ubuntu-24.04 Running.

The proposed shared recovery command is `docker desktop restart --timeout 120`, verified from
local CLI help. It is NOT executed: explicit user approval is pending because restarting shared
Docker can affect other projects' containers. No shared Docker/WSL restart may overlap a new
full qualification. All original run objects and existing user environments remain untouched.

## Reviewed alternate Ubuntu runner

Both independent correctness/design reviewers accept using another available runner within the
same H11 phase (execution-rule6). This is a SECOND Linux attempt, FIRST on Ubuntu, rather than
recovery or acceptance of the Docker attempt. Preserve Docker's unknown inner outcome. WSL
runners share host infrastructure; this is not independent hardware or new-person acceptance.

Read-only Ubuntu discovery observes UID1000, Ubuntu24.04.5LTS, native ext-family filesystem,
Git and fontconfig. SDK/PowerShell are absent from PATH. The new runner uses only a fresh owned
private temporary tree, home and caches; no global install/profile/settings change. Official
portable SDK10.0.404 and PowerShell7.6.10 archives are downloaded and checksum-verified before
extraction, from [Microsoft release metadata](https://builds.dotnet.microsoft.com/dotnet/release-metadata/10.0/releases.json)
and [the PowerShell release](https://github.com/PowerShell/PowerShell/releases/tag/v7.6.10).

SDK Linux-x64 SHA512:
`577D0EB17FEC33D029104C5C63A1AB0ACCC3E28776274ABEF2218DBAC5AF18D2109B5406D26B31D76F5C245215E3BA0926A94C20246C672C41847C9E1EB1DC50`.
PowerShell Linux-x64 SHA256:
`E261CABC91C78A9AFE8D1E5F24731AB0D38204735AB2EC94B0AF55102652E10D`.
Private extraction and exactdc source cloning are active. Before any new full invocation,
verify actual native filesystem write/flush/rename/readback, effective tools/dependencies,
clean exactdc/all11pins, generated progress and disposable Git/symlink checks under the actual
non-root user. Then run the unchanged full command once and preserve/audit all original results.
No selected-case retry, timeout/concurrency/assertion/source change or platform/release gate
waiver is introduced. Docker recovery approval remains separate.
## Ubuntu prerequisites PASS; original full command started

Official archives and the exact source bundle reverify on Linux before extraction. Actual
private tools report SDK10.0.404 and PowerShell7.6.10. The new owned root is on /dev/sdf/ext4
(rw), distinct from the incident devicesde; WSL host infrastructure remains shared.
The user is1000/non-root. Real native WriteThrough/write/durableFlush/rename/hash-readback /
delete succeeds. Exact clean dc818eb,all11pins,current generated progress and disposable Git /
symlink create/read/delete in both source and temp all pass. No user/global profile, software,
configuration or existing workspace is changed.

A fresh scrubbed NoProfile session repeats those prerequisites and at02:26:57UTC records the
one-time invocation marker. The unchanged original full qualification command is now active,
ONCE on this Ubuntu source. Native evidence root:
`.relate/native-qualification/607308cbab6f483aa41b94a9c9c48cb9/` under the private source clone.
This is the second Linux attempt, first on Ubuntu; no case/deadline/workload/source change is
introduced and no Linux PASS is claimed. Retain the Docker attempt with unknown inner outcome.
Do not interleave any shared Docker/WSL restart with this full run; the outstanding Docker
restart request remains separate and requires an explicit answer.
Ubuntu original SDK/pinnedRelate/restore/build stages exit0. Release build finishes49.83s with
0warnings/0errors; original full solution tests remain active. No Linux qualification verdict yet.

## Terminal original Ubuntu qualification:2870/5

The unchanged original command settles exit1, FailureStage=test, at clean exactdc818eb.
All11 suites finish2875 linked executions:2870passed/5failed/0unexecuted. Source remains clean;
all11 reviewed pins match. SDK/Relate/restore/build exit0; helper/kit/replay/failure/final-source
stages were not reached. Host379/Store325 pass; App512/1 and Hooks291/4 are the failing suites.
Root reconciles every unique result/definition/execution ID, outcome and counter. The native
JSON failed-stage flag SolutionTestsCompleted=false does not mean tests were skipped.

Original JSON SHA256:
`94A77BB92B1E51A4B7702726A9D9F849BD0140BC11E60D43D4E3630CFB0657AE`.
Mode-preserving `constellate-ubuntu-dc818eb-607308cb.tar.gz` SHA256:
`F414BD0E9526EDA3B5830DC94A47DA9D10C349F9414837F28BB60ABFE1885B41`.
Originals remain in place. The archive retains all stage/TRX/JSON, both native preflights,
private runner/source/tool facts, generated metadata and controlled headless previews.

Four Hooks AgentMemoryCompatibility cases fail before helper execution. NuGet restores the
actual package under nuget/agentmemory.mcphost/2.3.1/tools; generated NuGetPackageRoot has no
trailing slash. The test project concatenates that root directly with the package name, and
actual AssemblyInfo embeds nugetagentmemory.mcphost/2.3.1/. Both root and the independent design
reviewer confirm this consumer path-construction defect; the custom cache is valid. Preserve
PackageDownload[2.3.1], use a bounded Path.Combine metadata fix, then verify existing four real
helper cases and complete Linux/Windows Hooks components under both root-separator variants.

The App held-search case fails during fixture memory catch-up, BEFORE its held-search behavior.
Fixed original diagnostics: Failed/Unavailable, indexed0, observedthrough/time absent, pendingnone,
loadedfence4, providerCalls0, providerDisposed=false, callerCancelled=false; duration1.221s.
The boundary is index opening/initialization or the first canonical read before any accepted
page. The underlying exception/operation is collapsed into Unavailable and is NOT established.
It is separate from the Hooks path defect and does not establish model/provider/resource failure.
A quiet reproduction cannot close it. Bounded per-owner diagnostic observation precedes a fix.
No assertion, retry, deadline, coverage, permission/recovery or user-edit protection is relaxed.

The original full run is terminal and preserved before any implementation. Its frozen source
is never edited/reused for repairs. Windows PASS remains source-bounded valid; new Linux repairs
must pass affected checks and both reviews before another clean qualification.
## Focused Hooks repair GREEN; memory diagnostic experiment active

A separate native DEV clone preserves frozen original source. Existing four helper cases
reproduce0passed/4failed in37ms with the same separator-free cache. The bounded one-line
AssemblyMetadata Path.Combine change retains PackageDownload[2.3.1], exact package/version,
all assertions, deadlines and privacy/protocol behavior. Those same real helper cases then
pass4/0/0 in5s. Generated metadata now points at the actual restored package path. Complete
Linux Hooks passes295/0/0 in9s. Counts overlap and are not summed. Windows component/root-
separator variants and both final source/evidence reviews remain required.

One instrumented held-search case passes1/0 in3s. Three first-chance TransientException
observations occur during index initialization, but they are handled; they do NOT identify the
original failure, establish retries/resources, or close it. The original failed case remains.

The reviewed temporary observer exists ONLY in the native DEV tests, never in the authoring
or production source. It filters an instance AsyncLocal identity before collecting, guards
reentrancy, contains failures, caps64 fixed operation/type/HResult/explicitly allowlisted Neo4j
code records, logs no messages/paths/payloads inside handlers, and unsubscribes/restores context
idempotently. After the quiet single case, one declared complete App cohort runs with per-
fixture setup observation and unchanged test count/workload/assertions/deadlines. This is a
bounded instrumented diagnostic, NOT component/qualification acceptance. The observer must be
removed before reviewed source or clean verification. No shared Docker/WSL restart occurs.
## Cross-platform Hooks GREEN; controlled memory-startup race

Complete Windows Hooks passes295/0/0 in14s in a fresh normal non-elevated shell using
standard private NUGET_PACKAGES without a trailing separator and normal restore. Both Windows
metadata root-separator variants resolve the same existing package. One preceding direct
NuGetPackageRoot override aborted before any case because of a runtime asset-resolution setup
error; it is retained, not counted as a product failure or acceptance. Linux full Hooks295/0
remains accepted for this focused fix. Linux metadata variants and final reviews remain.

The temporary complete App diagnostic cohort passes513/0. Its24 handled first-chance facts
are initialization TransientException/Transaction.Outdated; handled events do not identify the
original terminal failure. A separate16-owner synthetic overlap opens/closes/joins all16 without
failure. Neither experiment is component acceptance or original scheduling reproduction.

A real native transaction experiment now establishes a NEW startup defect. Holding the eighth
acknowledged transaction while a canonical ledger event commits makes index Open fail with
Neo.TransientError.Transaction.Outdated at InitializeAsync schema bootstrap / explicit Commit.
The matched no-concurrent-write control opens. Both cases call the provider zero times. Earlier
transaction controls also open. The original App exception remains unreported and unconfirmed;
this controlled positive does not retrospectively identify it. All original evidence is retained.
A meaningful regression must use a semantic first-schema-statement barrier rather than ordinal8.

Pinned AgentMemory2.3.1 bootstrap also runs migrations and data backfills, not just DDL. Both
independent reviewers inspect its exact source before recovery scope is chosen. No production
memory fix has been applied. No generic uncertain-write, model or canonical callback retry is
allowed. Temporary DEV Host/App/Memory observers/probes must be removed before clean verification.
## Semantic native regression and bounded startup repair

The shipped regression holds the FIRST actual CREATE CONSTRAINT ... IF NOT EXISTS RunAsync
before statement dispatch, after the real BEGIN acknowledgement. With no concurrent write it
opens; with one real canonical event commit it fails at real schema-transaction CommitAsync.
Original RED is1passed/1failed, not an ordinal-based diagnostic. All operations are joined and
owned fixture processes close. This proves a supported memory-startup concurrency defect while
retaining the unconfirmed cause of the original App failure.

Both independent reviewers audit exact published AgentMemory2.3.1 source provenance e3af52e
read-only. Configured bootstrap includes additive IF NOT EXISTS schema, guarded base migrations,
completed-version skipping and fresh missing/legacy-key backfills. No replay-unsafe reachable
operation is found under the unchanged no-extension configuration and sole Host writer. It is
NOT DDL-only. Reference source is neither copied, executed nor modified. Package/options changes
require a new audit.

The repair retries ONLY BootstrapAsync once for exact typed server-rejected Transaction.Outdated.
Existing full profile/manifest/message inspection is extracted unchanged and reread before each
attempt and before final manifest publication. Manifest upsert/readback, models, indexing,
canonical ledger work and BorrowedDriverTransactions remain outside recovery. Other errors,
uncertain IO, cancellation, incompatible profiles and a second rejection propagate. There is
no sleep, general transaction callback retry, assertion/deadline weakening or permission change.

Native focused startup/helper/lifetime checks pass14/0, including the actual overlap+control,
exact unchanged canonical page, zero provider calls during Open, schema dimensions, receipt and
words preservation, cleanup and existing committed-write/lost-acknowledgement protection. An
initial unquoted shell filter caused a retained setup pipeline exit127; its output is not
acceptance. Correctly quoted command/evidence is memory-startup-green-quoted. Final source,
component, negative-boundary and independent evidence reviews precede clean qualification.
Temporary Host/App observers are restored byte-identical to authoring source; temporary native
protocol and first-chance helper files are disabled and never enter reviewed/committed source.

## Focused reviews accepted; full affected components active

Both independent reviewers accept actual source/design and native focused evidence with no
required findings:14 unique linked Passed results/definitions/executions, zero non-pass counters;
semantic RED exactly no-writePassed / concurrent canonical commitFailed. All reviewed authoring
and native DEV files match. They approve component verification, not full qualification/release.
Optional test-clarity suggestions are non-blocking; frozen candidate is not edited during checks.

Complete native Linux Memory59/0 and Host379/0 pass; full App is active. Normal Windows
Memory59/0 passes; full Host/App sequence continues. Complete Hooks295/0 each OS is retained.
Metadata-only checks with/without trailing package-root separator resolve the same existing
published package on BOTH platforms. Source pins remain frozen while components run. Original
App cause remains unconfirmed. Docker restart approval remains pending and no shared restart runs.

## Full Linux affected components GREEN

Native complete Memory59/0/0 (14s), Host379/0/0 (21s), App513/0/0 (5m23s) all settle exit0.
App includes the original failed held-search case. Temporary observers/protocol probes are
absent from compilation; the same frozen production/test candidate is tested. Complete normal
Windows Memory59/0 (27s) and Host379/0 (1m49s) pass; full App remains active. These overlapping
component/focused counts are not summed. Final source-pin/linkage audit and both independent
evidence reviews precede reviewed commit and one new clean qualification per available OS.
Original App exception remains unconfirmed; the original archived failed run is never relabelled.

## Both platforms complete; final evidence audit

Normal Windows full App settles513/0/0 in16m14s, exit0. Complete Memory59, Host379 and App513
therefore pass independently on each OS; full Hooks295 and metadata separator variants also
pass on both. Private Verify-RepairComponents.ps1 reconciles all six affected component TRX
files against exact expected counts, unique results/definitions/executions and links, zero
non-pass counters, ten frozen source pins and absent compiled temporary diagnostics. It writes
verified-repair-components.json before any normalization. Counts overlap and are not summed.

The repository requires LF via .gitattributes. The edit introduced five CRLF delimiters in
RelateMemoryIndex.cs and one in its project; after all tests settle, ten tested source files
are snapshotted before normalization. Only those delimiters are normalized to LF; every file's
normalized content hash is identical before/after. Native DEV matches the canonical candidate.
source-normalization.json and memory-repair-canonical-pins.json retain the old/new hashes and
snapshot paths. No C# token, string content, assertion or runtime behavior changes. Full clean
qualification will execute this exact canonical committed source.

Both source/focused reviews had no required findings. Their optional clarity suggestions are
recorded as non-blocking and left unchanged on the tested candidate. Final independent review
of complete components, source normalization and current records gates commit/qualification.
No new full command has run for this candidate yet. Original failures remain in place/archived.
## Both final reviews accepted

Independent correctness and design reviewers approve the bounded twelve-file increment with
no remaining required findings. Both reconcile Windows/Linux component identities/counters,
Hooks variants, ten source snapshots/canonical pins and preserved original Ubuntu JSON/archive
hashes. Design additionally confirms the six delimiter-only conversions from actual snapshot
bytes, no token/string/assertion change, and once-per-clean-source qualification coordination.
The original App cause stays unconfirmed. This approves reviewed commit and one NEW full clean
qualification per available OS; no fresh qualification or release acceptance is claimed yet.

## Reviewed commit and fresh clean qualification

The bounded twelve-file increment is committed as7df09c72501954fbacae9c9cdf6f9214a4f29ab7.
A safe fetch confirms remote main remains18feb946;8013a32 is in the reviewed commit's ancestry.
Twenty-one canonical code/test pins include the accepted earlier Windows permission/recovery
protection files and the repaired memory/helper files. New Windows checkout v and native Linux
checkout q are clean and match every pin; old failed and accepted checkouts are never reused.
The source-only transfer bundle SHA256 is
30F1790BE577B540B3A90F431A3A6282B50D75D593A19B6BFF70D8BB96929DAD.

Both new checkouts pass actual write/durable-flush/rename/readback, disposable Git initialization,
symlink create/read/delete and generated-progress checks. Windows is non-elevated/NoProfile,
PowerShell7.6.9, SDK10.0.404, native win-x64, short TEMP/TMP. Linux uses the unchanged private
SDK404/PowerShell7.6.10 on native ext4 underUID1000. No global/profile/config or GUI change.

The new Windows shell repeats prerequisites immediately before one-time marker04:28:19UTC.
Original full command starts once; native evidence is
.relate/native-qualification/807da15cb0af40c097e7757e3c758473/ under fresh checkout v.
SDK/Relate/restore exit0; later stages remain in progress. The unchanged workload now contains
2887 tests across11 suites (2875 earlier plus12 new startup regressions), not an executed count
yet. Linux full command is NOT started; run after Windows terminal without overlapping native
qualifications. No fresh qualification, other platform or release acceptance is inferred.
Clean Windows7df09c7 build settles exit0 in20.69s with0warnings/0errors. Original full solution
tests are active; CheckpointLab61/0/0 is the first terminal suite. Remaining suites and later
helper/native kit/replay/failure/final-source checks stay pending. This partial result is never
summed with earlier/component evidence or labelled full qualification. Linux full has not started.


## Clean Windows six-suite progress

Checkpoint61, App513, Budget246, Checks31, Contracts387 and Memory59 complete1297/0/0 in the
original full run at frozen reviewed7df09c7. Remaining five suites and later native kit stages
are pending. This is partial current-run evidence, never added to prior/component counts.


Ten clean Windows suites complete2562/0/0; Host379, Mind6, RecorderAHP585 and Hooks295 join the
earlier six passing suites. Store is the final active suite. Native kit/replay/failure and
final-source checks remain pending. Source stays frozen and Linux full has not started.


## Clean Windows full solution GREEN

Store325/0/0 settles in7m18s; original test stage exits0. All11 suites reconcile2887 unique
Passed results/definitions/executions with zero non-pass counters. Separate qualification
checks13/0 and native helpers33/0 pass. The native self-contained kit build is active;
relocated replay/failure/final-source stages remain. No whole qualification verdict or Linux
full invocation yet. Original and component counts are not added to this current run.

## Clean Windows7df09c7 complete PASS

The original full command settles exit0, Passed=true, Stage=complete, SourceClean=true,
win-x64 at exact7df09c72501954fbacae9c9cdf6f9214a4f29ab7. All12 stages exit0. Eleven unique
suites execute2887/0/0; separate qualification13/helper33/failure21 checks pass. Both authored21
and store-recording22 native relocated replay routes pass24 rows, exact approved words,
expected stale holders and positive original-child absence, without initializing UI.

Mechanical audit reconciles every result/definition/execution and counter; both633-file kit
inventories,307 declared tracked build inputs and7 public input hashes/sizes match clean source
and the authoring tree. All21 protection/repair pins match. Original and relocated manifests
are identical, SHA256:
1B1FF071F28771EFFD573E29B1C156E63740ACDCC5B6CEF886802C67F5851CD4.
qualification.json SHA256:
F6328CA6C00F56F6FA80814075B5D0029CEADB4DDD6BB1C8AFE6B15B20721810.
Source stays clean after completion. ReleaseReady, NativeGuiAcceptance and NewPersonAcceptance
remainfalse. Final independent artifact reviews remain, and native macOS/B7/freeze/release gates
are not accepted. A checked private archive is in progress before the new Linux invocation.
## Evidence ZIP allocation failure; bounded storage recovery

Windows qualification itself and the complete mechanical audit PASS. Subsequent ZIP creation
fails during Dispose with an explicit insufficient-disk-space error. The incomplete505630668-byte
ZIP and its complete source inventory remain preserved. Observed free capacity after failure:
C: about1.08GB, D: about166GB. Ubuntu's existing native VHDX is backed by C:, so the Linux full
run remains unstarted while capacity is recovered. This later observation does not establish
why the earlier Docker device went offline.

A new private task-owned directory on D: is created with access restricted to the current user
and SYSTEM. Only this task's private NuGet cache, authoring production bin outputs, and two
known copied native-runtime asset directories are selected for relocation. All files must be
copied and hash-verified before any source duplicate is removed. The original checkout,
qualified/failed checkouts and run roots, source/tests, fixture workspaces, rendered previews,
all earlier archives and native qualification payloads are excluded. All selected asset bytes
are retained on D: with a source/destination/hash mapping. The private package cache copy
contains3841 verified files; remaining copies are active, with no source duplicate removed yet.
Retry only the archive on the available volume after recovery; do not rerun qualification or
restart shared Docker/WSL services. The prepared Linux full invocation remains once-only.
## Windows evidence archived; capacity recovery preserves all data

The Windows task-asset relocation completes4853 byte-verified files across13 explicitly owned
cache/build roots. Only verified duplicate copies are removed; all asset bytes and their mapping
remain on D:. No source, test assemblies, unique fixture/previews, original checkout or any
qualified/failed run directory is removed. The incomplete ZIP is separately preserved byte-exact.
The new complete Windows archive contains2036 source files plus its inventory,0 reparse entries;
every archived copy and original is rehashed. It is837743623 bytes, SHA256:
8AF375E75FC9554F68A5491D83348082A41AA52B777E455B320136A8EA30251D.
qualification.json remains F6328CA6C00F56F6FA80814075B5D0029CEADB4DDD6BB1C8AFE6B15B20721810.
All21 protection/repair pins still match both authoring and clean qualified source.

C: now has about7.7GB free; the original native Ubuntu test-only checkout occupies about6.1GB
before kit generation. To retain capacity without changing any distro/service or root filesystem,
only native DEV production bins and two copied runtime-asset folders are archived onto D: in a
mode-preserving tar. Full tar byte/mode comparison and source hashes precede duplicate removal.
Original failed s, prepared q, source files, diagnostic records, fixtures and previews are excluded.
The archive is written and verification is active; Linux full remains unstarted. No new distro,
Docker/WSL restart, global preference or product-code/workload change is introduced.
## Native cache preservation completes; clean Linux original command active

The native DEV-only tar completes957 files across12 explicit build/runtime roots. GNU tar
compares all bytes/modes before duplicate removal; every source SHA256 and Unix mode matches.
Archive SHA256:6D1A115E89E74284BD131A920776C98DD948D13A7FE021FAB2DE11A32A124619.
All compiled asset bytes remain in the tar. Original failed s, prepared q, source/diagnostic
records, fixture workspaces, previews and private toolchain/package cache remain excluded.
This releases reusable allocated guest blocks without a new distro, global setting, service
restart or loss of unique evidence. Windows21 source pins still match authoring/qualified trees.

At05:52:13UTC the prepared native Linux q checkout repeats fresh NoProfile/UID1000, clean
exact7df09c7/all21pins, actual durable fileIO and disposable Git/symlink checks. SDK10.0.404,
PowerShell7.6.10, Ubuntu24.04.5/native ext4 report correctly. The original full command starts
ONCE for this reviewed source; Windows qualification is already terminal/audited/archived, so
there is no overlap. Native evidence:
q/.relate/native-qualification/c9dec9d5fc5940f0b14d645ca5e80daa/ under the private Linux root.
SDK/Relate/restore exit0; later build/tests/kit/replay/failure/final-source stages remain.
This is the first Linux full invocation for7df09c7, not a rerun or retrospective repair of the
old dc818eb failure or Docker unknown outcome. No new Linux or release verdict is claimed.
## Linux seven-suite progress and Windows correctness artifact acceptance

Original clean Linux build exits0 in29.69s with0warnings/0errors. Checkpoint61, App513,
Budget246, Checks31, Contracts387, Memory59 and Host379 complete1676/0/0. The remaining four
suites and native kit/replay/failure/final-source stages are pending. This current clean App
pass includes the previously failing held-search fact; it does not identify the original
unreported exception. No new full Linux verdict yet.

The independent correctness reviewer accepts Windows automated qualification and handoff with
no required findings after direct stage/TRX/source/input/payload/replay and all2036 archive-copy
checks. All4853 relocated Windows assets and failed-archive preservation are verified. Scope is
Windows only; Linux and the second final artifact review remain pending, with no release claim.

## Clean Linux full solution GREEN

Store325/0/0 settles in56s and original test stage exits0. All11 expected suites complete2887
Passed outcomes, zero failures/unexecuted; separate qualification13 and native helpers33 pass.
Native self-contained kit build is active; replay/failure/final-source checks remain. No new
full Linux qualification or release verdict is claimed. Windows full evidence remains accepted
by the correctness reviewer; the second final artifact review is in progress.

## Clean native Linux7df09c7 full PASS and mechanical audit

The original full command settles exit0, Passed=true/Stage=complete/SourceClean=true,
linux-x64 at exact7df09c7. All12 stages exit0, eleven suites2887/0/0, separate qualification13 /
helper33/failure21 checks. Authored21 and store-recording22 relocated native routes each pass24,
exact words/stale/provenance and positive child closure without UI initialization.
Original and relocated612-file inventories and307build/7public input hashes match clean source
and the authoring tree; all21 pins match. Source remains clean. Manifest SHA256:
7408795B4B48278571230D20E31647EB20C355488B7349CFC3A71C7D0AF4CB50.
qualification.json SHA256:
82B8A32E8CC161E210014C0067AB2381FF94407D0CCD4C9BD12AC0AEE9507BC9.
ReleaseReady/NativeGuiAcceptance/NewPersonAcceptance remainfalse.

The separate private audit reader initially missed Linux dotfiles in two non-Force Get-Item
length lookups (.gitkeep, then a packaged .mcp.json). Original error logs and reader versions
are preserved; both lookups gain Force and the complete read-only audit passes. Neither source,
qualification command, result or test assertion changes; qualification is never rerun.
A mode-preserving native archive is now being created on D:, with tar byte/mode comparison and
source hashes before final artifact review. The two independent final Windows reviewers accept
all automated evidence, replay/source integrity,2036 archive copies and bounded storage relief
with no required findings. Linux final reviews and integration remain pending.
## Native Linux evidence archive complete

The native tar retains1993 source evidence files plus its embedded inventory,0 reparse entries.
GNU tar compares every archived byte and Unix mode against the originals; all original hashes
remain unchanged. The752686270-byte archive SHA256 is
1881F7A8753831BA93B3A6E90CA6B4F2DDEF4DDDB84BA536D17220B698680474.
It includes original stage/TRX/JSON, native and host coordinators, original and relocated kits,
replay runtime and native failure evidence. Source and runtime originals stay in place.

Both independent final Windows artifact reviews accept the full source/result/kit/provenance /
archive and bounded relocation proof with no required findings. Final Linux correctness/design
reviews are active against complete source and mode-preserving archive evidence. These reviews
gate integration; no new product change or test rerun is introduced. Native macOS/full B7,
manual/human/freeze/fresh recording/notices/new-person/final release requirements remain open.
## Both final Linux reviews accepted; bounded H11 technical exit

Independent correctness and design reviewers accept final Windows/Linux source, automated
qualification, replay/provenance, checked archives and preservation records with no required
findings. Linux individual2887 outcomes/definitions/executions/entries, all12 original stage
exits, actual UID1000/native prerequisites,21pins/307build/7public inputs and both612-file
inventories reconcile. Design independently streams all1993 tar files and286 directories,
checking every byte hash, size and Unix mode, plus exact embedded inventory and safe paths.
Correctness independently reconciles stage/source/replay results, archive checksum and mappings.
The two private audit-reader Force fixes do not modify source or rerun qualification.

This closes H11's explicitly bounded reusable-tooling capability on the available native Windows
and Linux hosts. It does not close whole Track H, native macOS/full B7, actual GUI/manual/human
acceptance, fixed4December freeze, H10 fresh cohort, H4 snapshot, notice completeness, frozen
H5 final packages, H6 fresh-person, H7/H8 or final release. Original failed runs, unconfirmed
original App exception and Docker unknown outcome remain visible. ReleaseReady staysfalse.

Reviewed source7df09c7 and documentation records may now be integrated/published under standing
authority, with no force/reset/stash or overwrite of original local changes. The original clean
main is verified18feb946 before integration. Only records change after qualification; all307
build and7 public inputs must remain byte-identical. Preserve the current RC support profile:
C9/C12 broader attachment and F7 remain outside it; the next eligible readiness preparation is a
manifest-bound payload notice/gap matrix, without final packaging or redistribution approval.

## Reviewed integration published; original checkout preserved

Source7df09c7 plus the four-file accepted-result record commitff091458 are published by a normal
fast-forward push to the authorized main. Remote HEAD is read back and verified. All307 declared
build inputs and7 public input hashes/sizes remain exactly those qualified; the only changes
after7df09c7 are execution/progress/review records. Hosted CI is skipped under the user's quota
direction. No force push, reset, stash or clean is used.

The original checkout is rechecked as clean main at exact18feb946 before mutation, fetches only
the verified published target, then merges ff-only. It ends clean atff09145 and its generated
tracker check passes. Existing ignored private/local data and every old run/archive are retained.
Private publication and original-checkout records retain exact before/after heads and hashes.

The available-host H11 technical package is integrated. Continue the unchanged RC support
profile with reviewed manifest-bound notice/gap preparation. This does not start frozen H5
packages or infer macOS, human/manual, freeze, fresh recording/snapshot/person or release
acceptance; broad C9/C12/F7 scope is not silently added or marked complete.
