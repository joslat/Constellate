# Release notices: the four open items

8 December 2026. Every download's `notices/dependency-notices.json` says `ReleaseReady: false` and lists four
Unresolved items. For each item this review sets down which shipped files it concerns, the licence each carries as the
package or the file itself states it, what Constellate uses it for, and the options. The licence questions are the
owner's: each item ends with a recommendation, not a decision. Nothing in the downloads' licences was changed.

Since `cd11083` the four downloads carry the same notices, written by one function,
`Write-ReplayKitNotices` in [tools/release/ReplayKit.Notices.ps1](../../tools/release/ReplayKit.Notices.ps1), and
[release.yml](../../.github/workflows/release.yml) stops before it builds while an item is open, unless the run is
started with `accept-open-notices=true`. The release notes then say that the review was open and list the items.

## The owner's decisions

On 8 December 2026 the owner agreed to the four recommendations below (their word: "agree"). Items 1 to 3 are closed:
their sentences left `Get-ReplayKitOpenNotices`, and QuestPDF left the downloads. Item 4 stays open until the commit
that is tagged for the first release; [Closing an item](#closing-an-item) gives the steps. Every download's
`dependency-notices.json` now lists that one item as Unresolved.

## How the evidence was gathered

| What | How | Result |
| --- | --- | --- |
| Windows download | `New-Bundle.ps1 -RuntimeIdentifier win-x64` from clean `cd11083` | 611 files; 69 notice files and `dependency-notices.json` byte-identical to the same build from `52e694d` |
| Its recorded run | `Test-Bundle.ps1` on the zip | `PASSED`: store recording, 22 events, 24 rows, said by you, no window |
| macOS downloads | `New-Bundle.ps1 -RuntimeIdentifier osx-arm64` and `osx-x64` on Windows | Layout only: 595 files each, 62 notice files each; they do not run off a Mac |
| Without the Copilot SDK | `GitHub.Copilot.SDK.dll` deleted from a copy of the extracted Windows download, then the check `Test-Bundle.ps1` runs: `Constellate.exe --verify-replay --recording .\Story\recordings\first-live-claude\manifest.json --moment Passing` | Exit 0, 22 events, 24 rows passed, said by you, no window |
| Without QuestPDF | `QuestPDF.dll`, its six native DLLs and `LatoFont/` deleted from another copy, same check | Exit 0, same report |
| Licences | The `.nuspec` and licence files of each package in the NuGet folder; `inventory.json` in Relate's notice archive | Quoted below |
| Who uses what | Assembly references of every shipped `.dll`, read with `System.Reflection.Metadata`; `grep` of `src/` | Below |
| macOS native links | The load commands (`LC_LOAD_DYLIB`) of each `.dylib`, read from the Mach-O files | Below |

## 1. Relate per-binary dependency confirmation and other bundled native dependencies

### The files

| Download | Relate | Other native files, with the package each comes from |
| --- | --- | --- |
| Windows | `relate/relate-windows-amd64.exe` | `libSkiaSharp.dll` (SkiaSharp.NativeAssets.Win32 3.119.4), `libHarfBuzzSharp.dll` (HarfBuzzSharp.NativeAssets.Win32 8.3.1.3), `av_libglesv2.dll` (Avalonia.Angle.Windows.Natives 2.1.27548.20260419), and the runtime's own: `coreclr.dll`, `clrjit.dll`, `clrgc.dll`, `hostfxr.dll`, `hostpolicy.dll`, `System.IO.Compression.Native.dll` and others (Microsoft.NETCore.App.Runtime.win-x64 and Microsoft.AspNetCore.App.Runtime.win-x64 10.0.14) |
| macOS | `Constellate.app/Contents/Resources/relate/relate-darwin-arm64` (or `-amd64`) | `libSkiaSharp.dylib`, `libHarfBuzzSharp.dylib` (the `.macOS` packages, same versions), `libAvaloniaNative.dylib` (Avalonia.Native 12.1.6), `libcoreclr.dylib` and the runtime's other `.dylib` files (the `osx-*` runtime packs, 10.0.14) |
| Linux | `relate/relate-linux-amd64` | `libSkiaSharp.so`, `libHarfBuzzSharp.so` (the `.Linux` packages) and the runtime's `.so` files; from the packages, no Linux build here |

QuestPDF's native files are item 3.

### Their licences

- **Relate 1.0.1**: Apache-2.0, `notices/Relate/1.0.1/LICENSE` (the tagged upstream file, SHA-256 `AC87D12E…FAB3`). Its
  source dependency notices, `notices/Relate/1.0.1/source-dependency-notices.zip`, hold 420 files for 210 crate
  versions. The archive's `inventory.json` gives each crate's licence expression. By count: `MIT OR Apache-2.0` 117,
  `MIT` 24, `Apache-2.0` 15, `Apache-2.0 OR MIT` 14, `MIT/Apache-2.0` 12, `BSD-3-Clause` 4,
  `Apache-2.0 WITH LLVM-exception OR Apache-2.0 OR MIT` 4, `Unlicense OR MIT` 3, `BSL-1.0` 2, `ISC` 2,
  `Apache-2.0 OR ISC OR MIT` 2, `BSD-2-Clause OR Apache-2.0 OR MIT` 2, and one each of `0BSD OR MIT OR Apache-2.0`,
  `Zlib`, `MIT OR Zlib OR Apache-2.0`, `Apache-2.0 AND ISC` (ring), `Apache-2.0 OR BSL-1.0`, `Apache-2.0/MIT`,
  `Zlib OR Apache-2.0 OR MIT`, `(MIT OR Apache-2.0) AND Unicode-3.0` and `CDLA-Permissive-2.0`. None is copyleft. The
  same file says `binaryLinkMapAvailable: false` and `redistributionReviewComplete: false`: the notices cover each
  target's source graph (214 to 220 crate versions), a superset of what each binary links. The Windows binary's
  embedded source paths name 75 crate versions, all inside that graph
  ([earlier review](2026-12-03-relate-source-notices.md)). Relate needs the host's `VCRUNTIME140.dll` on Windows, which
  the downloads do not ship ([host review](2026-12-03-relate-binary-host-requirements.md)).
- **SkiaSharp and HarfBuzzSharp native packages**: `MIT` in each `.nuspec`. Each ships `LICENSE.txt` and the same
  2,716-line `THIRD-PARTY-NOTICES.txt`, both copied to `notices/<package>/<version>/`. Its sections: ANGLE, HarfBuzz,
  skia, etc1, gif, libpng, DNG SDK, expat, freetype, ICU, imgui, jsoncpp, libjpeg-turbo, libwebp, libmicrohttpd, piex,
  sdl, sfntly, SPIR-V Headers, SPIR-V Tools and zlib. The libmicrohttpd section is LGPL-2.1, or eCos without HTTPS. No
  `MHD_` or `microhttpd` string occurs in `libSkiaSharp.dll`, `.dylib` or `.so`: that suggests, but does not prove,
  that it is not linked and the section is there because it is in Skia's third-party tree.
- **Avalonia.Angle.Windows.Natives**: licence file `LICENSE`, ANGLE's BSD-style text ("Copyright 2018 The ANGLE
  Project Authors"), shipped as `notices/Avalonia.Angle.Windows.Natives/2.1.27548.20260419/LICENSE`. Windows only.
- **Avalonia.Native 12.1.6**: `MIT`, `notices/Avalonia/12.1.6/licence.md`.
- **The .NET runtime packs 10.0.14**: `MIT`; `LICENSE.TXT` and `THIRD-PARTY-NOTICES.TXT` in
  `notices/Microsoft.NETCore.App.Runtime.<rid>/10.0.14/`, and the ASP.NET Core pack's beside them.
- **What the macOS libraries load**: `libSkiaSharp.dylib`, `libHarfBuzzSharp.dylib` and `libAvaloniaNative.dylib`
  load only system frameworks and `/usr/lib` libraries (`libc++`, `libSystem`, `libobjc`). No other third-party
  library comes with them.

### What uses it

Everything. The recorded run starts the bundled Relate, and so does live mode. Skia, HarfBuzz, ANGLE and
Avalonia.Native draw the window. The runtime runs the app.

### Options

- **Ship it with its notices, as now.** Open: Relate's exact per-binary link maps, and whether every component that
  Skia's notice names is linked. Shipping a superset of notices when link maps are unavailable is the usual practice.
- **Leave it out.** Not possible: without Relate there is no store, without Skia no window.
- **Replace it.** A later Relate release with its own binary notices would replace the source-derived archive. The pin
  stays 1.0.1 for the submission.

**Recommendation: ship with the notices as they are and close the item.** Every Relate crate licence is permissive and
its text ships; the native packages' own notice files ship unchanged. Record the superset as the accepted basis.

**Decided by the owner on 8 December 2026: ship Relate and the other native files with their notices, as they are.**
The source-derived superset of Relate's crate notices is the accepted basis while per-binary link maps are not
available. The item's sentence left `Get-ReplayKitOpenNotices`. The `NoticeReview` of the Relate entry in
`dependency-notices.json` still begins `Unresolved:`, because it states the evidence (no binary link map), which has not
changed; the checks require that wording.

## 2. Managed Copilot SDK notices and redistribution review

### The files

`GitHub.Copilot.SDK.dll` 1.0.31, 21,889,536 bytes, SHA-256 `AD9D1BF6…EA07`: the same managed assembly in every
download, beside the app (Windows at the top, Linux in `app/`, macOS in `Contents/MacOS/`). The downloaded Copilot CLI
is not shipped: every download is published with `-p:CopilotSkipCliDownload=true`, and
`Assert-ReplayKitReplayOnlyPayload` refuses its files.

### Its licence

The package's `.nuspec` says `<license type="expression">MIT</license>`, with
`<copyright>Copyright (c) Microsoft Corporation. All rights reserved.</copyright>`, project
`https://github.com/github/copilot-sdk` and repository `github/copilot-agent-runtime` at commit `6bbff9d…`. Its README
ends `## License` / `MIT`. The package holds no licence file. The downloads ship the publisher's MIT text from the
public repository's `v1.0.31` tag, "Copyright GitHub, Inc.", as `notices/GitHub.Copilot.SDK/1.0.31/LICENSE`
(SHA-256 `2510B446…34F7`; [reuse record](../reuse.md#4-december-managed-copilot-sdk-notice)). Still unverified: that
the build repository named in the package is the same source as the public one.

### What uses it

Only `Constellate.Recorder.Ahp.dll` (the Copilot coding runs: `CopilotCodingRun`, `CopilotMindBridgeLaunch` (in `CopilotSdkMindBridge.cs`),
`SdkCodingRunRuntime`) and `Constellate.Budget.dll` (the Copilot allowance: `StrictCopilotQuotaReader`) reference it.
The demo and the recorded run are Claude Code. With the DLL deleted, the recorded-run check still passed (above).

Not established: the window and live mode with Claude Code. `LiveWorkspaceSession.cs:132` chooses
`new LiveClaudeCodingRun(inputs)` or `new LiveCodingRun(inputs)` in one expression, and `LiveCodingRun`'s fields are the
Copilot types of `Constellate.Recorder.Ahp`. `LiveWorkspaceSession.Allowance.cs:42` calls `StrictCopilotQuotaReader`
for a Copilot source. Only a run shows whether the runtime loads the SDK on those paths when Copilot is not used.

### Options

- **Ship it with its MIT notice, as now.**
- **Leave it out** of the downloads. The Copilot harness and the Copilot allowance stop working. Before that, the
  window and a live Claude Code run must be shown to start without the DLL.
- **Replace it**: a build profile that compiles the Copilot path out of `Constellate.Recorder.Ahp` and
  `Constellate.Budget`. This is a change to the app, with the full app tests.

**Recommendation: ship it with its MIT notice and close the item,** taking the package's own MIT declaration as the
licence of the assembly it contains.

**Decided by the owner on 8 December 2026: ship `GitHub.Copilot.SDK.dll` with its MIT notice,** the package's own MIT
declaration taken as the licence of the assembly it contains. The item's sentence left `Get-ReplayKitOpenNotices`.

## 3. QuestPDF native components and their bundled assets

### The files

| Download | Files | Bytes |
| --- | --- | ---: |
| Windows | `QuestPDF.dll`, `QuestPdfSkia.dll`, `qpdf.dll`, `libgcc_s_seh-1.dll`, `libstdc++-6.dll`, `libwinpthread-1.dll`, `zlib1.dll`, `LatoFont/` (18 `.ttf` and `OFL.txt`) | 24,640,240 |
| macOS arm64 | `QuestPDF.dll`, `libQuestPdfSkia.dylib`, `libqpdf.dylib`, `LatoFont/` | 19,235,716 |
| macOS x64 | the same for Intel | 19,654,388 |
| Linux | `QuestPDF.dll`, `libQuestPdfSkia.so`, `libqpdf.so`, `LatoFont/` (from the package, no Linux build here) | |

PDFsharp and MigraDoc (MIT, pinned) come the same way, through `AgentEval.RedTeam`.

### Their licences

- **QuestPDF 2026.2.4**: the `.nuspec` says `<license type="file">PackageLicense.md</license>` and
  `<requireLicenseAcceptance>true</requireLicenseAcceptance>`. `PackageLicense.md` is the "QuestPDF License" with
  three tiers: Community MIT, Professional and Enterprise. Companies above USD 1M annual gross revenue need a paid
  licence, except that "If you're using QuestPDF as a transitive dependency, you're free to use it under the MIT
  license without any cost." Constellate has it only transitively: `AgentEval` 1.0.0-rc.2 depends on
  `QuestPDF` 2026.2.4. The file ships as `notices/QuestPDF/2026.2.4/PackageLicense.md`.
- **Its native components**: `ExternalDependencyLicenses/` in the package, shipped under
  `notices/QuestPDF/2026.2.4/`, with what each file's first lines state: emsdk (MIT), expat (MIT), harfbuzz ("Old
  MIT"), libgrapheme (ISC), libjpeg-turbo (IJG and BSD-style), libpng (PNG Reference Library License version 2),
  libwebp (BSD-3-Clause), ninja-build (Apache-2.0), qpdf (Apache-2.0), skia (BSD-3-Clause), wuffs (MIT and Apache-2.0)
  and zlib. Its `readme.txt` asks to be told of any dependency missing from the list.
- **The Windows MinGW runtime** (profile `tools/release/notices/questpdf-2026.2.4/win-x64/runtime-notices.json`, removed with QuestPDF; in the history at `3fa1f33`,
  each DLL bound to a signed MSYS2 archive by SHA-256): gcc-libs 15.2.0-8,
  `GPL-3.0-or-later WITH GCC-exception-3.1 AND LGPL-2.1-or-later` (`COPYING3`, `COPYING.RUNTIME`, `COPYING.LIB`,
  `README`); libwinpthread, `MIT AND BSD-3-Clause-Clear`; zlib, `Zlib`. `COPYING.RUNTIME`, the GCC Runtime Library
  Exception, is what lets `libgcc_s_seh-1.dll` and `libstdc++-6.dll` ship with a program under another licence. They
  are the only GPL-family files in any download, and only in the Windows one.
- **What the macOS libraries load**: `libQuestPdfSkia.dylib` loads CoreText, CoreGraphics, CoreFoundation, `libc++`
  and `libSystem`; `libqpdf.dylib` loads `/usr/lib/libz.1.dylib`, `libc++` and `libSystem`. Both declare macOS 15.0 as
  their minimum, as RUN.md says.
- **Lato**: SIL Open Font License 1.1, `LatoFont/OFL.txt` beside the fonts, listed in `PublishedNoticeFiles`.

### What uses it

Nothing in Constellate. `Constellate.Checks.dll` references only `AgentEval.Core` and `AgentEval.Abstractions`:
`RecordedBehaviorChecks` uses `ToolUsageAssertions` from `AgentEval.Core`. The shipped assemblies that reference
QuestPDF are `AgentEval.Rendering.Pdf` (`PdfEvalResultRenderer`), `AgentEval.Compliance.EuAiAct`
(`EuAiActPdfRenderer`), `AgentEval.Compliance.Gdpr` (`GDPRPdfRenderer`) and `AgentEval.Evals.Agentic`. No Constellate
assembly references any of them, or `AgentEval.dll`. No feature of Constellate makes a PDF. With QuestPDF's files
deleted, the recorded-run check passed (above).

### Options

- **Ship it with its notices, as now.** The licence grants MIT for transitive use, and every notice ships. The Windows
  download carries 24.6 MB for it, and a reader meets a licence page with paid tiers.
- **Leave it out**: exclude QuestPDF's runtime, native and build assets from the app's publish, for example a direct
  `<PackageReference Include="QuestPDF" Version="2026.2.4" ExcludeAssets="all" PrivateAssets="all" />` in
  `src/Constellate.App/Constellate.App.csproj` (not tried here). Nothing Constellate does stops working; AgentEval's
  PDF renderers would fail if something called them, and nothing does. It needs the full app tests and `Test-Bundle.ps1`
  on each system. The notice writer needs no change: the QuestPDF notices follow `Constellate.App.deps.json`.
- **Replace it**: `AgentEval` 1.0.0-rc.3, in the local NuGet folder, declares no QuestPDF or PdfSharp-MigraDoc
  dependency, and none of its assemblies references them (`AgentEval.Rendering.Pdf` references only
  `AgentEval.Abstractions`). Moving `Constellate.Checks` to it takes QuestPDF, PDFsharp and MigraDoc out of every
  download. It also moves `Microsoft.Extensions.AI` and `.Evaluation.Quality` to 11.0.0 and `System.Numerics.Tensors`
  to 11.0.0. That changes the reviewed "Microsoft.Extensions 10.10.0" binding in `ReplayKit.Notices.ps1` and needs the
  Checks tests, the full app tests and a fresh bundle check.

**Recommendation: leave it out of the downloads,** since no Constellate feature uses it. That takes the only paid-tier
licence and the only GPL-family files out of the downloads. If the full app test run does not fit before the
submission, ship it with its notices, which its licence allows for transitive use. Move to AgentEval 1.0.0-rc.3 after
the submission.

**Decided by the owner on 8 December 2026: leave QuestPDF out of the downloads.** The item's sentence left
`Get-ReplayKitOpenNotices` in the commit that did it:

- `Constellate.App.csproj`, `Constellate.Checks.csproj` and `CheckpointLab.csproj` each reference `QuestPDF` 2026.2.4
  with `ExcludeAssets="all"`. The app's reference keeps QuestPDF's assembly and native libraries out of its publish and
  its `deps.json`. The other two keep QuestPDF's build targets out of those projects: the targets add `LatoFont/` as
  content, which reached the app through the project references, outside `deps.json`. None sets `PrivateAssets="all"`:
  that makes the SDK mark the reference `Publish="false"`, and then it no longer reuses CheckpointLab's build
  `deps.json`, and `CheckpointLab.deps.json` was missing from the publish when tried.
- `Write-ReplayKitNotices` refuses a publish that lists QuestPDF in its `deps.json` or carries a `QuestPDF*`, `qpdf*` or
  `LatoFont/` file (`Assert-ReplayKitNoQuestPdf`), before any package notice is copied. The Windows MinGW runtime
  notices and their profile left `tools/release/notices/questpdf-2026.2.4/`: no tool reads them now. They are in the
  history, at `3fa1f33` for example, if QuestPDF ever ships again.
- The macOS texts no longer give QuestPDF's macOS 15.0 as a minimum. The macOS START-HERE says macOS 14 or newer, and the
  macOS kit's RUN.md says the same, as `tools/macos/Info.plist` declares (`LSMinimumSystemVersion` 14.0). Without
  QuestPDF the highest deployment target among the shipped native libraries is 12.0 (`libcoreclr.dylib` 10.0.14 and
  `libAvaloniaNative.dylib` 12.1.6; `libSkiaSharp.dylib` and `libHarfBuzzSharp.dylib` declare 10.13 for Intel and
  11.0 for Apple silicon), read from their Mach-O load commands in the NuGet packages.
- PDFsharp and MigraDoc stay, through `AgentEval.RedTeam`, MIT, with their pinned notice. AgentEval's assemblies that
  reference QuestPDF (`AgentEval.Rendering.Pdf`, the two compliance renderers, `AgentEval.Evals.Agentic`) still ship and
  would fail to load QuestPDF if something called those types; nothing in Constellate does.

## 4. Frozen release qualification and redistribution review are pending

### The files

Every file of every download. The item is the sign-off that the four downloads built from one tag are the release.

### Where it stands

`Build-ReplayKit.ps1` writes `ReleaseReady: false` into each kit's `kit.manifest.json` and its own output, a fixed value
for qualification kits, and the kit's RUN.md says "Frozen release and redistribution review remain open". In
`dependency-notices.json`, `ReleaseReady` now follows the Unresolved list (`Get-ReplayKitOpenNotices`). `release.yml`
builds from a tag and runs `Test-Bundle.ps1` on each system's own runner. The release job runs only when all four
build jobs pass. The Intel macOS check says `NOT RUN` on a runner without Rosetta. Here only the Windows download was
checked, from `cd11083`.

### Options

- **Close it with the release run**: decide items 1 to 3, tag the frozen commit, and remove this item in that commit.
  The four checks in `release.yml` are then the qualification, and nothing is attached unless they pass.
- **Release with the review open**: start the run with `accept-open-notices=true`. Each download still says
  `ReleaseReady: false`, and the release notes say the review was open and list the items.
- **Publish no downloads**: judges use the browser explorer and the README's build from source.

**Recommendation: close it with the release run,** once items 1 to 3 are decided. If they are not decided before the
submission, release with `accept-open-notices=true` so that the notes say so.

**Decided by the owner on 8 December 2026: close it with the release run.** The item stays open until then. Its
sentence is removed in the commit that is tagged for the first release, by the steps in
[Closing an item](#closing-an-item).

## After the decisions: what was run

8 December 2026, on Windows, from clean `5ad6a6d` (QuestPDF left out, items 1 to 3 closed). "Before" is a Windows
download built earlier that day for this review, with the 611 files of the first table.

| What | How | Result |
| --- | --- | --- |
| Windows download | `New-Bundle.ps1 -RuntimeIdentifier win-x64` | 565 files, 611 before. Gone: `QuestPDF.dll`, `QuestPdfSkia.dll`, `qpdf.dll`, `libgcc_s_seh-1.dll`, `libstdc++-6.dll`, `libwinpthread-1.dll`, `zlib1.dll`, `LatoFont/` (18 fonts and `OFL.txt`), and 20 notice files: QuestPDF's `PackageLicense.md`, the 13 files of its `ExternalDependencyLicenses/` and the six MinGW runtime notices. Nothing else in the file list differs. `Constellate.App.deps.json` does not name QuestPDF. `dependency-notices.json`: 51 dependency rows (QuestPDF's gone), no MinGW components, `ReleaseReady: false`, one Unresolved item (item 4) |
| Its recorded run | `Test-Bundle.ps1` on the zip, into an empty folder | `PASSED Constellate-win-x64.zip: the store recording, 22 events, the check passed with 24 rows, the path ends at the sentence said by you, no window. Exit 0.` |
| Apple silicon download | `New-Bundle.ps1 -RuntimeIdentifier osx-arm64` on Windows: layout only, it does not run | 559 files, 595 before; 48 notice files; no `QuestPDF.dll`, `libQuestPdfSkia.dylib`, `libqpdf.dylib` or `LatoFont/`; START-HERE says macOS 14 or newer; one Unresolved item |
| Replay-only kit | `Build-ReplayKit.ps1 -RuntimeIdentifier win-x64 -ReplayOnly`, then `Test-ReplayKit.ps1`, `Test-ReplayKitRelateNotice.ps1` and `Test-ReplayKitFailures.ps1` with it | 538 payload files. Both replays passed (authored: 21 events; store recording: 22 events; 24 rows each, no window); Relate notice: 5 passed; failures: 21 checks passed |
| The three changed checks | The kit's `dependency-notices.json` rewritten five ways (its manifest entry rebound), then `Test-ReplayKitRelateNotice.ps1` and `Test-ReplayKit.ps1` on each; the kit restored afterwards | Both pass `ReleaseReady` false with one open item and true with none; both refuse true with one open item, false with none, and true without `Unresolved` |
| Helper checks | `Test-ReplayKitHelpers.ps1` and `Test-ReplayKitQualification.ps1` in a Linux container (`mcr.microsoft.com/dotnet/sdk:10.0`, the tree from `git archive`) | 161 passed, 0 failed (156 at `3fa1f33`: four QuestPDF runtime checks gone, nine QuestPDF refusal checks added); 18 passed. On Windows both stop at their first symbolic link, which this account may not make |
| Build | `dotnet build Constellate.slnx -c Release --no-incremental` | 0 warnings, 0 errors |
| Tests | `dotnet test` for `Constellate.Checks.Tests` and `CheckpointLab.Tests` | 31 passed; 72 passed |

Not run after the decisions: the full app tests (they run alone, afterwards), the window and live mode, the Linux
download, the macOS downloads on a Mac, `release.yml`, and `Test-ReplayKitCliNotice.ps1`, which needs a full kit with
the downloaded Copilot CLI. `Test-ReplayKitFailures.ps1` in the Linux container stops at "Publish failed with original
exit 42" at both `3fa1f33` and `5ad6a6d`; it passes on Windows. Not investigated.

## Closing an item

An item is closed by removing its sentence from `Get-ReplayKitOpenNotices` in `tools/release/ReplayKit.Notices.ps1`, in
a commit that adds the owner's decision to this file. When the list is empty, every download says
`ReleaseReady: true` and `release.yml` builds without `accept-open-notices`.

The three checks that required `ReleaseReady` false in the inventory now compare it with whether `Unresolved` is empty:
`tools/release/Test-ReplayKit.ps1` (the replay-only branch), `Test-ReplayKitRelateNotice.ps1` and
`Test-ReplayKitCliNotice.ps1`. Each refuses an inventory without `Unresolved`, and each still requires the kit
manifest's own `ReleaseReady` to be false: `Build-ReplayKit.ps1` writes false into every `kit.manifest.json`, a
qualification kit, before and after the review closes. Closing item 4 needs only its sentence removed.

Rehearsed on 9 December 2026, before S0, from a throwaway commit that removed only item 4's sentence (never pushed): `New-Bundle.ps1 -RuntimeIdentifier win-x64` returned `ReleaseReady : True` with no `OpenNotices` (565 files, 90.4 MB), the download's `dependency-notices.json` said `"ReleaseReady": true` with `Unresolved` empty, `Test-Bundle.ps1` said `PASSED` (22 events, 24 rows, said by you, no window), and `Test-ReplayKitHelpers.ps1` passed in a Linux container (`mcr.microsoft.com/dotnet/sdk:10.0`, no network: 161 passed, 0 failed). `tools/submission/Go-Public.ps1 -Go -Step release` closes the item, repeats the Windows check, then tags.

Decided by the owner on 8 December 2026 ("agree" to the recommendation: close it with the release run), and closed in the commit tagged `v0.1.0` on 9 December 2026, after the Windows download's check passed again from that commit.

Item 4 is closed in the commit that is tagged for the first release:

1. With everything for the release on `main`, remove `'Frozen release qualification and redistribution review are
   pending.'` from `Get-ReplayKitOpenNotices`, and add under item 4 "Decided by the owner on <date>: …" with the tag.
   `Get-ReplayKitOpenNotices -ReplayOnly` then returns nothing. A full kit, which carries the downloaded Copilot CLI,
   still lists the CLI line; no download is a full kit.
2. Commit, and from that clean commit, on Windows:
   - `pwsh -NoProfile -File tools/release/Test-ReplayKitHelpers.ps1` passes (it makes symbolic links: on Windows that
     needs Developer Mode or an elevated shell; a Linux container with PowerShell runs it as it is);
   - `pwsh -NoProfile -File tools/release/New-Bundle.ps1 -RuntimeIdentifier win-x64 -OutputDirectory <folder>` returns
     `ReleaseReady : True` and no `OpenNotices`, and the download's `notices/dependency-notices.json` says
     `"ReleaseReady": true` and `"Unresolved": []`;
   - `pwsh -NoProfile -File tools/release/Test-Bundle.ps1 -Archive <folder>/Constellate-win-x64.zip -Directory <empty folder>`
     returns `PASSED` (22 events, 24 rows, said by you, no window).
3. Tag that commit and start the release run by hand, without `accept-open-notices`:
   `git tag v0.1.0`, `git push origin v0.1.0`, `gh workflow run release.yml -f tag=v0.1.0`. The run stops before it
   builds if `Get-ReplayKitOpenNotices -ReplayOnly` returns anything; each build job stops if its download says
   `ReleaseReady` false; each download's recorded run is checked on its own system's runner; the release job attaches
   nothing unless all four build jobs pass. On a runner without Rosetta the Intel macOS check says `NOT RUN`; record it
   so. Pushing the tag and starting the run are the owner's: the repository stays private until task S0, and workflows
   start only by hand.
4. Record the run under item 4: its URL and the four check lines. If a job fails, that tag is not the release: fix on
   `main` and tag the fixing commit, which keeps the removal.

## Also seen

The Windows download's `dependency-notices.json` keeps the kit's paths (`app/…`, `relate/…`), although that download
puts the app at its top. The Linux download keeps `app/` and matches. The macOS downloads record their own paths
(`Constellate.app/Contents/MacOS/…`), except `PublishedNoticeFiles`, which are relative to the app's folder in every download. Not changed here.

`tools/relate/Get-Relate.ps1` runs `chmod` for a non-Windows binary even on Windows. A macOS layout build on Windows
therefore fails unless the pinned `relate-darwin-*` binary is already in `tools/relate/bin`. Not changed here: for this
review the two pinned binaries were downloaded by hand and checked against their SHA-256.

## Not run

The macOS downloads on a Mac (signing, `Test-Bundle.ps1`), the Linux download, `release.yml` itself, the window and
live mode with any harness, and the full app tests. The two probes ran the headless recorded-run check only.
