# Reliability fixes and Linux replay-kit qualification

24 November 2026. The user approved the ordered continuation from the
[architecture review](2026-11-24-cloud-architecture.md): focused lifetime fixes, H11 tooling,
then the required platform/clean-machine/usability/release acceptance. This record preserves
their separate scopes. No contract, package version, fixture story or database choice changes.
The existing isolated cloud checkout is used; no new worktree or reference-project access.

## Reliability increment

- HandoffService prunes completed operations under its admission lock before retaining a new
  original. Incomplete operations remain owned and shutdown still joins them. The new regression
  uses weak references to check release of completed tasks/results while a held original blocks close.
- Replay startup attempts both owned disposals independently, keeps the original failure and
  path/PID diagnostics, and records secondary cleanup outcomes separately.
- RelateMindStore preserves the original query/uncertain-commit failure through rollback,
  transaction disposal and session disposal. All cleanup is attempted; a cleanup-only failure
  cannot produce a successful return. Stable-identity retry still resolves uncertain commit state.
- Git process cleanup independently attempts inspect/stop/reap/pipe settlement. The original error
  remains primary; fixed stage/type-only metadata records secondary failures without paths or
  command/error content. Original reaping ownership remains; no arbitrary cleanup deadline is added.
- Presence retains existing focused controls on an unchanged clock tick. Typed projected facts and
  harness selection invalidate that cache when account, expiry, reset, selection or replay data changes.

No generic task framework, transport abstraction, MVVM migration or dependency rewrite was introduced.

## Regression evidence

The coordinator centralized builds/tests to avoid concurrent shared-output writes. Genuine runtime
RED: App4 (three cleanup combinations plus Presence focus), Host1 (completed task retention), native
process1 (cancellation obscured by stop failure), ledger8 (query/commit + rollback/transaction/session
cleanup faults). The initial ledger8 attempt failed in proxy initialization; it is not counted as a
regression witness. Its corrected async cursor reached the intended assertions and all eight failed.
An initial compilation picked up a new test before its agreed behavior-neutral seam was saved; that
build failure is retained separately and is not runtime RED.

GREEN: App57 affected cases, Host20 hand-over cases, Store17 recovery/diagnostic cases. New cases
total18: App4, Host1, Store13 (including four cleanup-only guards). The process fault fixture always
settles its actual child separately. Production startup/cleanup defaults stay unchanged except for
the required failure preservation and independent attempts.

Build command: `dotnet build Constellate.slnx -c Release --no-restore -m:3`, exit0, zero warnings/errors.
Full regression command uses the activated pinned SDK, private `/var/tmp/constellate-tests` and:

```sh
dotnet test Constellate.slnx -c Release --no-build --no-restore -m:1 --blame-hang-timeout 5m --blame-hang-dump-type none --logger 'trx;LogFilePrefix=reliability-final'
```

Terminal full-suite original exit0: **2,864 passed,0 failed,0 skipped/aborted across11 suites**.
Counts: Contracts387,Store316,Mind6,Host377,AHP585,Hooks295,App513,Checks31,Fixture61,Budget246,Memory47. Platform
early-return guards remain distinct from native Windows execution; runner skip counts alone cannot
establish that every OS-specific body ran.

## H11 implementation and failure checks

The restored backup builder/verifier and newly authored Common helper are now executable tooling.
The original missing/antivirus-held helper was not restored or executed; that original cause remains
unknown. The new helper implements strict path/inventory confinement, native RID selection,
outside-payload runtime state, owned process/pipe settlement and original-failure preservation.

Required review findings and disposition:

| Finding | Resolution and evidence |
|---|---|
| Legitimate system-tool symlinks rejected | Explicit trusted-tool canonicalization is used only for builder Git/.NET. Payload execution/files stay strict. Actual file/ancestor-link regression first fails, then passes. |
| Case-sensitive source files collapsed | Ordinal HashSet deduplication and sorting preserve Foo.cs/foo.cs. Regression exercises the exact source ordering function. |
| Multiple PATH tool matches joined into a malformed filename | Choose the first application by PATH precedence; initial actual failure and corrected preflight retained. |
| Logging failure hides failed publish | Establish original nonzero publish outcome before logging; retain exit42 in primary error/data, secondary log failure separately. Combined publish42 + blocked-log/marker test passes. |
| Hidden incomplete marker cannot be removed on Linux | First real build failed safely at promotion. Force removal applies only to the exact owned marker; v2 builds successfully. |

All five PowerShell scripts parse. Helper28 and failure/artifact20 checks pass on Linux. Failure checks
exercise existing destination/sentinel preservation, unsupported RID without output, original publish42
and stdout/stderr retention, retained incomplete staging/no promotion, unavailable diagnostics, bad
caller manifest hash, modified payload bytes and traversal with a recomputed caller hash.

Actual commands from the checkout (choose a fresh output for subsequent runs):

```powershell
pwsh -NoProfile -File tools/release/Test-ReplayKitHelpers.ps1
pwsh -NoProfile -File tools/release/Build-ReplayKit.ps1 -OutputDirectory .relate/replay-kits/cloud-v2 -AllowDirtySource
# Copy the completed kit outside the checkout, preserving its files and executable modes.
pwsh -NoProfile -File tools/release/Test-ReplayKit.ps1 -KitDirectory /workspace/.constellate-tools/h11-relocated/kit -ManifestSha256 16337A0FD4F1B088FEBCD48298F40015EE2A9A351149CC25D7BFE6BC0037EE7B
pwsh -NoProfile -File tools/release/Test-ReplayKitFailures.ps1 -KitDirectory /workspace/.constellate-tools/h11-relocated/kit -ManifestSha256 16337A0FD4F1B088FEBCD48298F40015EE2A9A351149CC25D7BFE6BC0037EE7B
```

Builder v2 original exit0, native linux-x64, 612 payload files, 302 recorded build inputs. Dirty
source is honestly identified against base6eb52d0 with changed-path/input hashes; it is not labelled
an exact clean commit. Both independent reviewers checked all302 source hashes against current files.
Relocated verifier exits0: authored21/recorded22, passing24, exact complete expected provenance,
original recording declarations/receipts, stale holders1/2, no UI, both original Relate children
absent before verifier exit and all612 payload files unchanged. Runtime input is presentation replay,
not a newly executed model or recovery experiment.

## Isolated runtime preflight

Public runtime-image acquisition first encountered an unavailable tag, then the supported official
tag's layer download returned Forbidden. No certificate/signature check was disabled. A local FROM
scratch image instead contains45 explicitly selected existing OS files (141MB) and no SDK, shared
.NET runtime, PowerShell, checkout, user profile or credentials. Image identity:
`sha256:f7a9a182259f2140101029fc0a8a31e2dfb5f6c03afcdffa042804637e078b16`.

Both native apphost routes run with network disabled, read-only root and kit, all capabilities
dropped, no-new-privileges and private tmpfs runtime state. A copied public kit has read/execute
permissions suitable for the rootless container; its original bytes remain unchanged. Initial
read-permission refusals are retained. Optional LTTng tracing is not enabled (its optional provider
dependency is also absent in the builder); diagnostics are disabled in this container.

Actual container exits0. Its shell checks no dotnet CLI/PowerShell/shared runtime/checkout, checks
both reported Relate PIDs are absent before container exit, and emits both reports. Coordinator
checks21/22, committed/applied receipts,24/exact provenance/noUI and all612 original payload hashes.
This supports isolated SDK/shared-runtime independence using the current host's OS libraries. It
does not establish a separately sourced OS image, a new person's experience or formal H6 acceptance.

## Reviews and remaining gates

Final clean-source repetition: implementation/review commit
`119b8350847128232117fa7cd8f707e5e76c6735` builds with the default clean-source guard (no dirty override),
original exit0, SourceClean=true and612 payload files. Final manifest SHA256:
`6AC7C3E5574B6964CF75D2945E0792B92ED92C9F770293B35E10EDEA982B0DC2`.
Its fresh outside-checkout copy again passes both verifier routes, all20 failure/artifact checks,
and both isolated-container routes with unchanged612 hashes and positive original-child absence.
The earlier dirty v2 and first hidden-marker failure remain retained. The full2,864-case source
run preceded committing byte-identical production/test source; no implementation changed for this repeat.

Separate read-only correctness and design reviewers did not author this increment. Both close
required source findings and accept the supplied bounded Linux tooling/reliability evidence. The
coordinator owns mechanical final suite/count and documentation checks; no unchanged-code audit loop.

The current headless passing replay and Presence renders were inspected against the design: fixed
regions, session trail, rule above/work below, provenance path, explicit unknowns and read-only replay
remain visible. The Presence keyboard-focus regression supplies automated interaction evidence.
These are labelled controlled/headless renders, not native/manual usability acceptance.

H11 remains open for native Windows tool-generated checks. Native macOS/B7 has no attached runner;
default Mac temporary-directory aliases may need a canonical TMPDIR and Windows symlink tests may
need Developer Mode/appropriate privileges. No Windows/macOS claim follows from cross-publishing.
This chat has no desktop-control tool despite the environment declaring desktop capability and
installed runtime; native interaction could not be exercised here. No plugin was enabled as a workaround.

Notice inventory remains explicitly unresolved for final redistribution, including native/bundled
components. H4/H5/H6/H10, formal freeze, final snapshots/packages, human/new-person usability, video
and submission remain behind their recorded prerequisites. Historical Windows Store298/1 and other
native incidents retain their original unexplained causes. Their acceptance gates were not dropped.
