# 3 December Windows replay kit and notices

The native Windows x64 preflight built from clean source at `bbdfb8c` with SDK
`10.0.403` and Relate `1.0.1`. The qualification kit has 645 inventoried payload
files. Its manifest SHA256 is
`94A9F05A8FABD7E60C63D79317A654AB1B0DCB0288FE5CED688A2E5CDD592E56`.

The verifier checked the copied kit from a fresh directory outside the checkout.
Its processes launched the self-contained App executable with the SDK removed
from PATH and the .NET host environment cleared. Both routes exited 0 and
returned 24 passing rows, no missing rows, the expected stale holders and exact
approval provenance. The authored preview replayed 21 events. The recording
replayed 22, including the original receipt and projection metadata. Both
owned Relate children exited, the UI stayed unopened, and all payload hashes
and the manifest stayed stable through replay. The inspected story inventory
contains exactly the seven reviewed public files. Model spend was zero.

## Notice coverage

| Item | Verified result |
| --- | --- |
| Relate 1.0.1 | The kit includes the exact 11,348-byte tagged root license once. The notice entry agrees with the packaged Windows binary's path and SHA256. |
| Inter 3.019 | The kit includes the exact 4,426-byte OFL text. The shipped Avalonia-font assembly matches its pin. The embedded regular face matches the Avalonia source Git blob, and all six styles report the same version and OFL provenance. |
| JetBrains Mono 2.304 | The kit exposes the 4,398-byte OFL text. It matches the license already embedded in the published App assembly, which also contains the tracked regular font bytes. |
| Lato | QuestPDF already places `app/LatoFont/OFL.txt` on disk. The 4,500-byte file now appears in the published notice inventory as well as the manifest. |
| Copilot CLI 1.0.109 | The existing six notice checks passed. The published inventory includes the adjacent OneAuthInterop, QuickJS and rquickjs notices. |

The Relate license is from the exact upstream tag, with the original authors'
attribution. The tagged source has no separate `NOTICE` or
`THIRDPARTY-NOTICES.md` at its root. Later release notes record the addition of
binary third-party notices. A per-target review for the pinned executable is
still open. [Pinned Relate license](https://github.com/relatedb/relate/blob/v1.0.1/LICENSE) ·
[Later release notes](https://github.com/relatedb/relate/releases)

The Windows dependency graph brings QuestPDF 2026.2.4 through AgentEval
1.0.0-rc.2. The kit preserves the exact NuGet package guide containing its
transitive-use terms. QuestPDF's native payload and bundled assets still require
separate review. Copilot CLI's nested components and distribution conditions
remain open. The recorded source and notice hashes are in [reuse.md](../reuse.md).

Both independent reviews checked the source attribution and scope. Deliberately
modified Relate and Inter license bytes each failed before staging. The
retained preflight stages include the 642-file `0745a56` base kit and the
643-file `16cdb87` Relate-notice kit, each with successful relocated replay.
The final kit and notice inventory both record `ReleaseReady=false`.

## Evidence and remaining gates

Private evidence under `.relate/rc-kit-20261203` includes
`font-build.json`, `font-bindings.json`, `font-embedded.json`,
`font-cli-regression.json`, `font-verify.json` and both guard logs. The
final kit is under `.worktrees/h-release-preflight/.relate/k-font`.
The verifier's reported runtime directory contains the two original outputs.

```powershell
pwsh -NoProfile -File tools/release/Build-ReplayKit.ps1 -RuntimeIdentifier win-x64 -OutputDirectory $newKit
pwsh -NoProfile -File tools/release/Test-ReplayKitCliNotice.ps1 -KitDirectory $relocatedKit
pwsh -NoProfile -File tools/release/Test-ReplayKit.ps1 -KitDirectory $relocatedKit -ManifestSha256 $publishedChecksum
```

Full replay-kit qualification still requires the solution and confinement
stages. The Windows symbolic-link prerequisite, current native macOS and Linux
evidence, and the fresh-person test remain open. The D9 walkthrough and
ratings, frozen-build human recording and final H5 release approval each keep
their own evidence requirements.
