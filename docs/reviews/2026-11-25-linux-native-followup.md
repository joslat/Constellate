# Current-source Linux qualification follow-up

25 November2026. Same H11 qualification phase after accepted clean native Windows dc818eb.

Current status: the repaired candidate passes complete Memory59, Host379, App513 and Hooks295
on BOTH Windows and Linux, plus package-root separator variants. Both final source/evidence
reviews precede commit and fresh clean full qualification. Accepted Windows dc818eb and original
Ubuntu2870/5 remain preserved; the original App exception is still unconfirmed. Docker original
outcome remains unrecovered after storage-device/I/O errors; restart approval is pending.
macOS, native/manual and final release gates remain open. No assertions, deadlines, workload,
permission/recovery protections, newer-user-edit guards or human composer semantics are weakened.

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
