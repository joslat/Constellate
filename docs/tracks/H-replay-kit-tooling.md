# H11: reusable self-contained replay-kit tooling

20 November2026. Sole implementation package inside the existing qualification phase after A8/
A9 bounded acceptance. Both independent planning reviews support this explicit capability split;
see [the plan review](../reviews/2026-11-20-replay-kit-plan.md). H5 keeps its freeze gate and gains
H11 as a technical predecessor. Full Windows regression/native macOS/B7/H4/H6/H10/freeze/release
remain open. This is tooling and internal qualification output, not final release packages.

## Ownership and source boundary

Root delegates coordinator-owned tools/release/ to the H owner in the existing demo worktree.
Preserve its earlier recorded-replay draft before a new branch from current main. Do not edit
production C#, contracts, root README, other tracks or reference projects. Start with a builder
and a separate confined verifier if responsibility separation helps; no new project/framework.
No UI launch, model, account, SDK coding operation or user working store belongs in verification.

## Builder

- Select a supported RID from the pinned Relate manifest. Initially build/verify on matching
  native OS/architecture hosts; reject mismatches before modifying an output destination. This
  avoids unsupported chmod/emulation assumptions without duplicating acquisition logic. The
  tooling must retain the manifest's Windows/Linux/macOS target vocabulary for future native
  runs; unavailable hosts remain unverified. Make no Relate version or storage-format change.
- Use Release`dotnet publish --self-contained true` of the actual App project, retaining its
  folder-based output. No trimming, AOT, single-file extraction or deletion of transitive assets.
  Source/build-input identity, SDK, RID, dirty paths/hashes and original publish exit are recorded.
  A dirty input tree must not be labelled an exact clean commit. Retain native children until
  settlement; a failed publish is not a complete kit.
- Build into fresh ignored/positively owned staging. Refuse existing destinations and unsupported
  RIDs without changing owned sentinels. Copy no arbitrary repository/profile/cache directory.
  Reuse tools/relate/Get-Relate.ps1 and the existing pinned hashes. Include only the published
  app/dependencies, pinned native Relate and public authored21/curated22 Story inputs, including
  their declared inert source evidence. Preserve input bytes and original recording provenance.
- Generate a qualification manifest with an ordinally sorted confined relative-path/size/SHA256
  inventory covering each payload file exactly once, plus run instructions and a notice/dependency
  inventory. Preserve applicable payload license/notice files. App transitively includes Copilot
  SDK/native CLI, QuestPDF/native assets, Avalonia/fonts and the .NET runtime. Root Apache-2.0 and
  docs/reuse.md do not relicense that payload. Internal kits explicitly report unresolved notices
  and cannot claim redistribution/release readiness. No final archive/signing claim is needed.

## Packaged execution and acceptance

Invoke the published native App directly, never demo/replay.ps1 or`dotnet run`. The existing App
already selects`--verify-replay` before UI initialization. Use explicit kit-anchored authored/
recorded input and bundled Relate paths,`--moment Passing`, and a fresh runtime root outside the
immutable kit. The verifier permits verification only; no GUI/live/cohort/model mode.

Verify all payload hashes and input/Relate pins, relocate the kit, then run both origins from a
directory outside the checkout on available native Windows/Linux. Require original exit0,
authored21/recorded22 and correct origin labels, no UI, passing24, exact approved words, expected
stale/provenance witnesses and positive original-child closure; kit bytes remain unchanged.
Cover existing-destination/unsupported-RID refusal and manifest tamper/confinement/nonpromotion.
Use meaningful actual tool/artifact checks rather than tests that merely repeat argument strings.

Direct apphost execution on an SDK-equipped builder is packaged-runtime evidence, not H6's new-
person/clean-machine proof. “Self-contained” removes the .NET runtime/SDK prerequisite, not every
native OS library. Linux fontconfig, Windows runtime prerequisites, macOS signing/permissions,
native GUI, notice completeness and final three-platform delivery remain separate obligations.
Run appropriate affected checks and both final correctness/design reviews. Preserve the original
Windows Store298/1 and all earlier failures; packaged replay success cannot repair them or
synthesize a new whole-solution result. No macOS or formal freeze/release acceptance is inferred.

## 4 December replay-only profile

The existing SDK property `CopilotSkipCliDownload=true` produced
smaller self-contained Windows x64 and Linux x64 App payloads with the
managed SDK still present. Both relocated headless replay routes and the
direct Relate proof passed. `Build-ReplayKit.ps1 -ReplayOnly` now supports
that profile on native Windows x64 and Linux x64. The builder stamps the
profile and inventories the bundled notices. The replay verifier requires
those declarations to agree and checks the pinned managed SDK and payload
paths. The default full profile keeps its CLI notice gate. Final packaging
and redistribution review remain open.
[Replay-only publish evidence](../reviews/2026-12-04-replay-without-copilot-cli.md)
