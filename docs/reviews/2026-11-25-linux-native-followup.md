# Current-source Linux qualification follow-up

25 November2026. Same H11 qualification phase after accepted clean native Windows dc818eb.
No feature, contract, concurrency, assertion, timeout or release gate is changed.

## Observed available runner and preflight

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

## Runner prerequisites established before qualification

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
