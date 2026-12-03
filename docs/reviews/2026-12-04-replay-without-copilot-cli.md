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
