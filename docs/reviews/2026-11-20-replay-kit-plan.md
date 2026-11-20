# H11 tooling-capability scheduling decision

20 November2026, after accepted A9 and A8 diagnostic increments. Native macOS has no available
runner and the original Windows Store298/1 remains required/open. The goal and current
qualification phase remain active; no final release gate is accepted.

Independent correctness reviewer recovery_correctness and design reviewer recovery_design
inspect actual App CLI/replay/publish inputs, transitive output and H dependencies. Both
recommend an explicit H11 reusable-tooling milestone, not silently un-gating H5. Neither performs
builds/tests/publishing/runtime/UI/process probes or source edits during that planning audit.

## Decision under delegated build authority

Add H11 inside qualification, depending on accepted A1/D2/H3/A9 and the accepted Presence gate.
It implements reusable self-contained replay-kit tooling. H5 final frozen packages retain
`requiresGate: freeze` and gain H11 as a technical predecessor. H4/H6/H10/formal freeze/release
and all three native platform requirements stay unchanged. This is the sole implementation
package; do not advance another dependent phase. The [bounded brief](../tracks/H-replay-kit-tooling.md)
defines concrete acceptance, actual native hosts and remaining requirements.

## Required design choices and dispositions

- Existing demo/replay.ps1 is a developer launcher requiring the checkout/SDK. Use the published
  native App directly with fixed verification flags and fresh outside-kit state. Existing Program
  dispatches that verification before UI, so no production parser/project is required.
- Get-Relate.ps1's chmod path follows target RID, and runtime checksum selection follows host
  architecture. Initially use matching native build/verify hosts and reject unsupported matches;
  do not duplicate download/hash logic or claim arbitrary emulation/cross-publish acceptance.
- Preserve the full published dependency payload and actual notices. Inventory transitive Copilot
  CLI, QuestPDF/native assets, Avalonia/fonts and .NET runtime rather than asserting the root
  license covers them. Internal qualification kits explicitly lack release-readiness while
  notices/native/frozen-input requirements remain unresolved.
- Preserve authored21/curated22 source bytes/origins. Dirty sources need explicit path/hash
  provenance. Use fresh ignored staging, confined exact manifests and failure nonpromotion.
- Available Windows/Linux packaged runs must use relocated native apphosts and both keyless
  origins, with no SDK launcher/UI/model/user store and unchanged kit bytes. They are not a
  new-person/clean-machine or native macOS claim.

These are required implementation conditions, not already-completed artifact claims. No
packaging implementation or runtime verification has run at this planning checkpoint.

## Implementation preparation

H owner preserves its exact seven-file public replay draft in stash
18cea83618455d758e4c5c18efc7bb71fb7de7f8, then starts track/replay-kit-tooling from2960ce8
in the existing demo worktree. Only delegated tools/release/ builder/verifier files are being
written; no package publish or packaged App execution has run yet.

Root reads current published/NuGet metadata: CopilotSDK1.0.31 declares package MIT; QuestPDF
2026.2.4 points to PackageLicense.md; Avalonia.Fonts.Inter12.1.6 declares package MIT. These
facts do not establish completeness of transitive CLI/native/font notices or distribution rights.
Actual published payload inventory remains required. Windows10.0.14 self-contained runtime
packs are already cached; this is not a successful package build.

For stronger H11 runtime evidence, Root reads the official runtime-deps10.0.14-noble manifest
and acquires its exact Linux/amd64 child:
`mcr.microsoft.com/dotnet/runtime-deps@sha256:2be74c14a3c0379dc23747d9613f47e9497a0541cef7246f420b9e1e5c5025ac`,
imageIDd51b610f8658b5914ad82d3f53dc0d71a96d260603b0b7ffc665a1bc2f148a0d.
An owned ephemeral network-disabled container runs as1654:1654 and exits0, reporting x86_64,
no dotnet executable on PATH and no standard shared-runtime/SDK directories. It is removed after
the preflight; no kit runs and no host setting is changed. Later executing the self-contained
kit here may supply SDK-free runtime evidence, but cannot supply H6's actual new-person proof.

## Implementation recovery observation

The builder, verifier and shared helper are drafted in the owned demo worktree. Before source
freeze, normal-owner reads confirm an exclusive lock on ReplayKit.Common.ps1. A read-only
Windows Restart Manager query identifies PID5516, Bitdefender Virus Shield (VSSERV), as the
holder. No antivirus setting, permission or process is changed. Independent reviewers inspect
the other scripts while waiting for the lock to clear; no package build or replay is claimed.
This observed file lock does not establish the cause of the earlier Codex-panel freeze.

The progress generator now includes tools/release/ in its source freshness fingerprint, so
future builder/verifier changes also require an updated dashboard.
