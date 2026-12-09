# Release tooling

## The downloads

`New-Bundle.ps1` builds the file a person downloads from the release page: the app, self-contained, with
the pinned Relate binary, the recorded run, the stores and their queries, `START-HERE.txt` (from
`bundle/`) and the notices. `Test-Bundle.ps1` unpacks one into an empty folder and checks its recorded
run without a window, a model or a key. `.github/workflows/release.yml`, started by hand once the
repository is public, runs both on GitHub's runners and attaches what passed to the release.

| Download | Built on | Opens with | Live |
|---|---|---|---|
| `Constellate-win-x64.zip` | Windows | `Constellate.exe` | `Start-Live.cmd` |
| `Constellate-osx-arm64.zip`, `Constellate-osx-x64.zip` | a Mac (signed ad hoc there) | `Constellate.app` | `./constellate --live` |
| `Constellate-linux-x64.tar.gz` | Linux | `./constellate` | `./constellate --live` |

```powershell
pwsh tools/release/New-Bundle.ps1 -RuntimeIdentifier win-x64 -OutputDirectory D:\bundles
pwsh tools/release/Test-Bundle.ps1 -Archive D:\bundles\Constellate-win-x64.zip -Directory D:\bundle-check
```

Windows and Linux downloads are built on their own system from a clean checkout. A macOS download
assembled on Windows is for a layout check only: the zip keeps no executable bits and the bundle is not
signed, so it does not run. Test-Bundle says `NOT RUN` for a download of another system.

## Native replay-kit qualification

This tooling qualifies an internal replay kit on the OS/architecture where it runs. It does not
cross-publish, launch a GUI or model, accept another platform, or declare final release readiness.

Use an existing clean checkout of the intended revision with the SDK pinned by
`global.json`, PowerShell 7.4+, Git and permission to create local symbolic links for the confinement
tests. Full solution qualification requires Git that accepts
`git --no-lazy-fetch --no-replace-objects --version`.
The Linux App tests need Fontconfig (`libfontconfig.so.1`, supplied by the
`libfontconfig1` package on Ubuntu and Debian). On Windows, local symbolic links normally
require Developer Mode or an appropriately privileged shell.
Do not disable antivirus or restore a quarantined file to make a check pass.

For Windows qualification, use short checkout and TEMP/TMP paths (for example a checkout under
`C:\cq\source` and temporary files under `C:\cq\temp`). Tests create additional nested workspaces.
A retained long-path run reproduced Git's "Filename too long" during isolated initialization;
this does not establish a universal cutoff or explain every failed test. Verify disposable Git-init
and symlink-create/delete probes in the intended retry locations before another full run. For a
controlled retry, preserve the original evidence and keep the source pinned to the same commit.

From the checkout, run:

```powershell
pwsh -NoProfile -File tools/release/Invoke-ReplayKitQualification.ps1 -RunSolutionTests
```

This checks the Git capability and verifies that the Linux loader can find Fontconfig. It
acquires the pinned Relate binary, temporarily binds its verified path, restores and builds
the solution, and runs the existing suite with per-test hang checks. The build uses one MSBuild
node because distinct project-reference variants can write to the same output path.
It reconciles eleven unique current TRX targets, individual outcomes/identities/definitions and counters;
skipped, partial, duplicate or failing evidence cannot count as complete qualification. Platform-specific
early returns still do not establish another OS's behavior.

It then runs qualification/helper regressions, builds a native self-contained kit, copies it outside
the checkout, verifies both authored/recorded replay routes and their complete witnesses, and exercises
actual native publish failure, nonpromotion, diagnostics failure, tamper and path-refusal checks.
The controlled publish-failure fixture is generated under ignored output and uses the existing SDK;
no separate tracked project or framework is required.

The JSON result gives the source commit, native RID, actual counts, manifest hash, relocated kit and
`EvidenceDirectory`. That fresh `.relate/native-qualification/<id>/` directory retains `qualification.json`,
each stage's original exit/stdout/stderr and current TRX files. Outside-checkout copies/runtime stores
are also retained for inspection. Failure returns nonzero and records its stage when possible.

For tooling-only checks, omit `-RunSolutionTests`; the result explicitly says solution tests did not
start/complete. `-AllowDirtySource` is limited to that tooling-only route and preserves the builder's
changed-file/input hashes. Full solution qualification requires clean source, and HEAD/status must
remain unchanged throughout. Do not edit the checkout during a run.

Normal OS temporary-directory aliases are canonicalized before checking exclusions and creating fresh
runtime state. Source, kit and payload aliases remain forbidden. The command does not install an SDK,
grant filesystem privileges, connect a remote runner, change network policy or submit a hosted CI job.

Current Linux evidence is recorded under `docs/reviews/`. Native Windows/macOS, human/native interaction,
notice completeness, formal freeze and final release acceptance remain separate requirements.

Both kit profiles use the MIT notice from the signed `AgentMemory.McpHost`
2.3.1 NuGet package. The builder checks the archive hash, matches its
three AgentMemory DLLs and 19 migration files against the published App,
and copies the notice into the kit. A missing cache entry triggers a
bounded 24.6 MB download from NuGet.org. For offline packaging, first
restore the existing test project's `PackageDownload` into the same
NuGet package folder used by the App.

```powershell
dotnet restore tests/Constellate.Recorder.Hooks.Tests/Constellate.Recorder.Hooks.Tests.csproj
```

Retain `agentmemory.mcphost/2.3.1/agentmemory.mcphost.2.3.1.nupkg` in that
folder. Its SHA-256 is `0304BF8014AB99D59C35009F324484601D242C5539B3E1DCE2772C409C2666F6`.

### Smaller internal replay kit

Build this profile on native Windows x64 or Linux x64. `-ReplayOnly` skips
the downloaded Copilot CLI at publish time and retains the pinned managed
Copilot SDK. The builder reports the output directory and manifest SHA-256.
Supply those values to the verifier.

```powershell
pwsh -NoProfile -File tools/release/Build-ReplayKit.ps1 -ReplayOnly
pwsh -NoProfile -File tools/release/Test-ReplayKit.ps1 -KitDirectory $kit -ManifestSha256 $hash
```

The profile is recorded in the manifest and notice inventory. Use
`Test-ReplayKitRelateNotice.ps1` for the bundled Relate notices. The default
qualification command above builds the full kit and requires its downloaded
CLI notices. Both profiles report `ReleaseReady: false`.
