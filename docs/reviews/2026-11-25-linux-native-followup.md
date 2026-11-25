# Current-source Linux qualification follow-up

25 November2026. Same H11 qualification phase after accepted clean native Windows dc818eb.

Current status: Windows accepted/publishedbef5ed2. Docker's original Linux attempt remains
inner-outcome-unrecovered after a confirmed VM storage-device/I/O incident. Docker restart
approval is pending. A private toolchain is being prepared in a separate already-running
Ubuntu WSL environment; its independent qualification is now active after prerequisites pass.
No feature, contract, concurrency, assertion, timeout or release gate is changed.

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
