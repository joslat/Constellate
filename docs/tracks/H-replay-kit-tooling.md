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

## 4 December Windows qualification link preflight

`Invoke-ReplayKitQualification.ps1` now creates and reads back a real file
symlink and a real directory symlink in its private evidence directory on
Windows. Both qualification modes stop at `windows-symbolic-links` if a probe
fails, before invoking the SDK, restoring packages or starting tests.
`qualification.json` retains the outcome and native error for each link.
The normal confinement tests still run on a capable host.

The fixture at `.relate/qualification-link-preflight-20261204/final/Verify-Windows.ps1`
called the exact runner from a clean, disposable Git checkout with and
without `-RunSolutionTests`. Both returned exit 1 with `0x80070522` for both
link types. Both receipts recorded zero SDK and test stages. The full-mode
receipt SHA-256 is
`436A4D0FBFE21AB45EBC2070045DAB638D3C23B37456D9744633C5E8EA7A57EB`.
The tooling-only receipt is
`AB5DB4C3920DB6C6CD4673620C38F699F8AE6D5E91D10830BD5AF369EC6FA098`.

`pwsh -NoProfile -File tools/release/Test-ReplayKitQualification.ps1` passed
18 checks in the cached native Linux SDK container with networking
disabled. These checks include both link readbacks, cleanup with the target
intact, an occupied path failure and the existing redirected-evidence
refusals. Both independent reviews accepted the scoped preflight.
No Windows settings changed. The 19 Recorder cases and full Windows
confinement remain open on a Windows runner with the required privileges.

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

## 4 December waited Windows judge replay

The direct PowerShell launch returned with empty stdout and no shell exit
receipt while the Windows apphost replayed in the background. The generated
`RUN.md` now gives Windows one PowerShell block that starts the apphost
hidden, waits, displays the returned JSON and diagnostics, and reports a
nonzero native exit. Recorded replay is the default. `-Authored` uses the
separate design preview. Each invocation gets a fresh temp directory.

`pwsh -NoProfile -File .relate/freeze-engineering-ac7fa6c-20261204/Verify-WaitedInstructions.ps1`
extracted the generated Windows block and ran it from the pinned kit in
a path with spaces. The recorded and authored commands exited 0 and
reported 22 and 21 events respectively, 24 passing rows and closed Relate
children. The missing-recording case reported native exit 1. The Linux
command text matched the earlier template. Both independent reviews
accepted the change. The technical rehearsal does not supply the H6
participant result.

`Build-ReplayKit.ps1 -RuntimeIdentifier win-x64 -ReplayOnly -AllowDirtySource`
also built a 576-file kit from the reviewed working changes. Running
`Verify-WaitedInstructions.ps1 -BuiltKit` against the emitted `RUN.md`
passed both origins and the missing-input control. The same generated
block also passed those three checks in Windows PowerShell 5.1. This
package records its working-tree inputs and remains an engineering kit.

## 4 December copyable Unix judge replay

The generated `RUN.md` now supplies complete shell blocks for the
recorded replay and authored preview. From the extracted kit, each block
opens a new replay directory under a physical system temp path. The
Linux guide lists the glibc 2.39 loader floor, ICU for the bundled .NET
runtime and Fontconfig for the desktop. The two Mac guides describe the
bundled macOS 15.0 PDF library deployment target and matching CPU.
[Verified native requirements](../reviews/2026-12-03-relate-binary-host-requirements.md)

| Check | Observed result |
| --- | --- |
| `pwsh -NoProfile -File .relate/judge-kit-run-guide-20261204/Render-RunGuides.ps1` | All five guides rendered from the production template. Both unchanged Windows blocks returned 22 or 21 events and 24 passing rows from the retained kit. Both Relate children exited. |
| `sh /guide/Verify-LinuxGuide.sh` in the SDK-free Ubuntu 24.04 image | Both generated Linux x64 shell blocks passed from a fresh extraction in a path with spaces. The image ran offline as an unprivileged user on glibc 2.39 and `libicu74`. Each replay returned 24 rows and closed its Relate process. The direct proof and all 669 archive file hashes stayed exact. |
| `sh -n` on each generated Unix block | Both blocks parsed for Linux x64, Linux Arm64, macOS Intel and macOS Arm64. A separate Linux shell check confirmed that `pwd -P` resolves a temp-directory alias. |
| `pwsh -NoProfile -File tools/release/Test-ReplayKitHelpers.ps1` in the offline Linux SDK image | 140 passed. The new checks compare the actual guide output with the pinned RID and its prerequisites. |

Both independent reviewers accepted the scoped result. The private
receipts and guides are under `.relate/judge-kit-run-guide-20261204`.
The exact guide commands ran against retained engineering packages.
Native macOS and Linux Arm64, the final artifacts and the H6 participant
trial remain open. No model ran.
