# Self-contained keyless replay without the downloaded Copilot CLI

4 December 2026. A private replay-only publish tested the existing
`CopilotSkipCliDownload` SDK property on exact `c434a89` source. It
retains the `GitHub.Copilot.SDK` 1.0.31 managed assembly and omits the
downloaded Copilot CLI payload. The published App and pinned Relate
ran both keyless routes. The full engineering kit remains the separate
live candidate.

## Publish and scope

Both final builds used isolated Git checkouts and .NET SDK 10.0.403.
The Windows checkout came from the verified local recovery bundle and
the Linux checkout used the existing exact Git transfer. Each had a
clean source tree and the resulting App reported
`1.0.0+c434a8952ee271c012858f1583b87937e7cb2009` as its informational
version. The initial Windows build from an archive under the working
repository inherited the surrounding `e950e27` Git version. Its result
is retained separately. The corrected run used the isolated checkout.

```powershell
dotnet publish src/Constellate.App/Constellate.App.csproj -c Release -r $rid `
  --self-contained true --nologo -m:1 -nr:false -p:UseSharedCompilation=false `
  -p:PublishSingleFile=false -p:PublishTrimmed=false -p:PublishAot=false `
  -p:CopilotSkipCliDownload=true -p:NuGetAudit=false --output $publishDirectory
```

| App payload | Full engineering kit | Replay-only publish | Paths removed |
| --- | --- | --- | ---: |
| Windows x64 | 614 files, 684,723,524 bytes | 511 files, 340,780,852 bytes | 103 |
| Linux x64 | 594 files, 577,487,441 bytes | 502 files, 227,882,227 bytes | 92 |

Every removed path belongs to `runtimes/<RID>/native`, the downloaded
CLI subtree in the corresponding full kit. The publishes added no
paths and each retained the byte-identical managed SDK. The Windows
App executable matched the full kit pin. The separately built product
assemblies and symbols include differences, so the replay evidence is
bound to this publish and its observed behavior.

## Relocated runtime checks

Both platforms invoked the published App executable with
`--verify-replay`, the bundled story inputs and the absolute pinned
Relate path. Windows used a system-only PATH and scrubbed model
credentials. The Linux run used the SDK-free Ubuntu 24.04 image with
`libicu74` from the [host requirement rehearsal](2026-12-03-relate-binary-host-requirements.md),
with networking disabled.

| Route | Windows x64 | Linux x64 |
| --- | --- | --- |
| Recorded replay | Exit 0, 22 events, two earlier-rule recipients, 24 recorded passing rows | Same result |
| Authored replay | Exit 0, 21 events, one earlier-rule recipient, 24 recorded passing rows | Same result |
| `checkpoint-proof.cypher` on a cloned recorded `.rl` | Exit 0, one row equal to the accepted public proof | Same row |

The four original replay Relate children exited. Each runtime kept
the relocated payload and snapshot hashes. The retained Linux container
record confirms network mode `none`, a read-only root, an unprivileged
user and exit 0. Both replays reported the UI unopened. Harness and
model execution were outside the replay path.

The existing H11 full-kit notice step refused this payload at the
downloaded CLI’s missing `package.json`. A release option based on
this publish needs its own notice inventory and package checks. The
verified source replay remains the judge entry point. Remaining native
dependencies, redistribution, native macOS, final H5 packaging and H6
acceptance keep their own gates.

Private receipts and scripts are under
`.relate/judge-replay-without-cli-20261204`, with the corrected Windows
witness in `windows-pinned/verification.json` and the Linux witness in
`linux-offline-replay.stdout` and `linux-offline-container.json`.
Independent reviews checked the source bindings, payload comparisons,
runtime results and release scope.

## Internal build profile

`pwsh -NoProfile -File tools/release/Build-ReplayKit.ps1 -ReplayOnly`
now emits the matching manifest and notice declarations. The builder uses
the SDK publish property and clears a supplied CLI binary path. Its
inventory checks the active RID, the pinned managed SDK hash, and the
known downloaded CLI paths in the App. The verifier still accepts legacy
kits, which have no profile declaration. A caller must supply the trusted
manifest hash to verify the exact kit it received.

Both native internal builds exited 0. The Windows rehearsal used
`ed93731` with the four changed release scripts and an existing full CLI
cache path deliberately provided. The Linux rehearsal used `c434a89`
with the same tool changes. These builds recorded dirty tooling inputs.

| Check | Windows x64 | Linux x64 |
| --- | --- | --- |
| Kit files | 556 | 546 |
| Both relocated keyless routes | Exit 0, 21 authored and 22 recorded events with the expected witnesses | Same result |
| Relate notice verification | 5 passed | 5 passed |
| Replay-kit helpers | Existing symlink fixture stopped on Win32 1314 | 124 passed |

The Windows recorded `.rl` clone returned the exact accepted proof row.
The verifier refused a repinned copy with an inert CLI alias in the App
and a copy with mismatched profile declarations. Review identified that
PowerShell could accept an array where a single profile string was
required. The corrected Windows verifier refused that array and both
keyless routes still passed. The legacy full Windows kit passed both
replays and all 18 full-kit CLI notice checks. Its CLI notice verifier
refused the replay-only kit at the absent CLI license.
Private receipts are under `.relate/h11-replay-only-20261204`.

Neither profile is release-ready. This work exercised headless replay
and did not start Claude, Copilot, a model, or the GUI. Native macOS,
Windows confinement, final notice review, and H5/H6 remain open.

## Managed SDK notice in a fresh Windows kit

Clean `d7a1975` built a 558-file Windows x64 replay-only kit. Its manifest
SHA-256 is `833CF6015B71B3DD722F34D4A43A4FC261545193974BEF3DC18EB8082C7DAE89`.
The manifest and dependency inventory reference a single byte-exact
managed SDK license. The deployed assembly matches the restored NuGet
assembly. The component record keeps the public license commit and the
NuGet build commit distinct. [Upstream binding and hashes](../reuse.md#4-december-managed-copilot-sdk-notice)

```powershell
pwsh -NoProfile -File tools/release/Build-ReplayKit.ps1 -RuntimeIdentifier win-x64 -ReplayOnly -OutputDirectory $kit
pwsh -NoProfile -File tools/release/Test-ReplayKit.ps1 -KitDirectory $relocated -ManifestSha256 $manifest
pwsh -NoProfile -File tools/release/Test-ReplayKitRelateNotice.ps1 -KitDirectory $relocated -ManifestSha256 $manifest
```

Build and both verifiers exited 0. The relocated kit in a path with spaces
passed both keyless routes with 21 and 22 events, 24 passing rows and closed
Relate children. All five Relate notice checks passed. Both earlier Windows
profile DLLs passed the focused notice check. Changed package metadata and
a changed assembly were refused before copying a license. Both independent
source reviewers accepted the scope and documented source distinction.

## Full Windows and offline Linux kit verification

Clean `b57c9ad` changed only documentation after `d7a1975`. The complete
Windows kit and smaller Linux kit each preserve the same pinned managed
SDK notice and assembly. The full Windows package preserves the separate
native Copilot CLI notice. Linux replay-only has no CLI payload or notice.

| Kit | Payload files | Manifest SHA-256 |
| --- | ---: | --- |
| Windows x64, full | 671 | `A9EF67DF5A1A02E04D818622BC61A02D8F9ECBD64E3D2C3BD6EC58DF8D4931C5` |
| Linux x64, replay-only | 548 | `D9BFCF1BF346CA671CC51D28F8B6A076DA10B11E4ED4BB047B74380CBB60D88E` |

Both `Build-ReplayKit.ps1` invocations exited 0. Windows used the default
full profile. Linux used `-ReplayOnly` on a Linux filesystem with the
pinned Relate binary and a verified shallow Git archive. A scoped
inventory check confirmed the exact license, SDK assembly, package and
license commits, manifest binding and CLI count on both relocated kits.
Both passed `Test-ReplayKit.ps1` and the five
`Test-ReplayKitRelateNotice.ps1` checks. The full Windows kit also passed
all 18 `Test-ReplayKitCliNotice.ps1` checks.

The Linux replays ran again in Ubuntu 24.04 with glibc 2.39 and ICU 74.
The container ran unprivileged with a read-only root and no network.
The host tools `dotnet`, `git`, `pwsh` and `copilot` were absent. The
packaged App returned the expected 21-event authored and 22-event recorded
results. The recorded replay's Relate store cloned to an `.rl` and the
read-only proof returned the exact Windows proof row, including missing
row 17 before the fix, 24 rows after and the human's exact words. The
relocated payload and snapshot hashes stayed stable. The replay used the
same published recording and ran no model or native GUI.

Receipts are under `.relate/copilot-sdk-notice-20261204`. This verification
covers the managed SDK notice in both profiles. A fresh full Linux package,
native macOS, Windows confinement, build-source equivalence, redistribution
and formal freeze acceptance remain open.
