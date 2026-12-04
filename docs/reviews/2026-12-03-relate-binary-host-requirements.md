# Relate 1.0.1 binary and host requirements

3 December 2026. The five CLI executables named in Constellate’s pin
manifest match the upstream v1.0.1 release checksums. Windows x64 and
Linux x64 came from the qualified `c434a89` kits. The three other files
came from the same upstream release. The inspection read each binary’s
format, machine type, direct loader imports and embedded Cargo registry
paths. [Official Relate assets](https://github.com/relatedb/relate/releases/expanded_assets/v1.0.1)

| Target | Image | Crate versions visible in binary paths | Direct loader observation |
| --- | --- | ---: | --- |
| Windows x64 | PE AMD64 | 75 | `VCRUNTIME140.dll` and Windows UCRT contracts |
| Linux x64 | ELF x86-64 | 80 | `GLIBC_2.39` in the requirements for `libc.so.6` |
| Linux ARM64 | ELF AArch64 | 79 | `GLIBC_2.39` in the requirements for `libc.so.6` |
| macOS x64 | Mach-O x86-64 | 79 | Deployment field 10.12, plus libiconv, CoreFoundation and libSystem |
| macOS ARM64 | Mach-O ARM64 | 78 | Deployment field 11.0, plus libiconv, CoreFoundation and libSystem |

All 83 distinct observed crate versions map to retained notices and the
normal dependency graph for each target that showed them. All 420 notice
files passed size and SHA-256 checks, and the ZIP contains its exact
indexed members. The executable and archive hashes stayed stable. The
earlier [source audit](2026-12-03-relate-source-notices.md) supplies the
210-version source inventory. Exact static link maps and redistribution
review remain open. The ARM64 and macOS loader findings are static, and
the Mach-O deployment fields describe Relate alone.

## Native loader checks

The pinned Windows x64 binary opened an in-memory store and answered
MCP `initialize` over stdio. The original process loaded
`VCRUNTIME140.dll` version `14.50.35719.0` from Windows System32. The
kit contains no copy of that DLL. Stdin EOF closed the original process
with exit 0. This confirms a host Visual C++ runtime dependency. The
test observed one installed version. [Microsoft Visual C++ runtime downloads](https://learn.microsoft.com/en-us/cpp/windows/latest-supported-vc-redist)

The same pinned Linux x64 executable and `--version` command ran in
two fresh containers as an unprivileged user with networking disabled.
The Debian 12 loader reported `GLIBC_2.39` missing on glibc 2.36 and
exited 1. Ubuntu 24.04 on glibc 2.39 printed `Relate v1.0.1` and exited 0.
Both copies matched the original binary digest.

## SDK-free Linux replay rehearsal

The exact 648-file `c434a89` Linux x64 kit reached .NET startup on a
fresh stock Ubuntu 24.04 image. It exited 134 before replay because ICU
was absent. The derived image added `libicu74` version
`74.2-1ubuntu3.2` to that same base. It had no `dotnet`, Git or `pwsh`
command. A fresh copy of the kit then ran with networking disabled as an
unprivileged user. [Ubuntu .NET system dependencies](https://learn.microsoft.com/en-us/dotnet/core/install/linux-ubuntu-install?pivots=os-linux-ubuntu-2404)

| Command from the copied kit | Observed result |
| --- | --- |
| `./app/Constellate.App --verify-replay --recording ./app/Story/recordings/first-live-claude/manifest.json --relate-binary ./relate/relate-linux-amd64 --moment Passing --replay-root /tmp/recorded` | Exit 0, 22 events, 24 recorded passing rows, Importer and Proposer as earlier recipients, exact approved sentence. |
| `./app/Constellate.App --verify-replay --events ./app/Story/checkpoint-story.events.jsonl --relate-binary ./relate/relate-linux-amd64 --moment Passing --replay-root /tmp/authored` | Exit 0, 21 events, 24 recorded passing rows, `chat-1` as the earlier recipient, exact authored sentence. |
| `./relate/relate-linux-amd64 query "$(cat ./relate/checkpoint-proof.cypher)" --database /tmp/recorded-checkpoint.rl --read-only --jsonl --no-agent-mode --timeout 15s` | Exit 0, the same one-row proof for 23→24, missing row 17, the earlier recipients, separate Control and exact approval. |

Both original Relate children had exited before the container stopped.
The UI was unopened. The manifest and all 648 payload hashes matched
before and after replay. The direct query used a copy of the
Windows-created recorded snapshot and retained its SHA-256. The CLI
printed its default telemetry notice on stderr in the offline container.
The rehearsals made no model calls.

Fontconfig for the Linux desktop and App tests remains separate from
this headless route. This provides clean runtime evidence for the
engineering kit. H6 still needs the final H4/H5 artifacts and the
fresh-environment or fresh-person acceptance. Native macOS, Windows
linked-file confinement and final release gates remain open.

The local evidence is under `.relate/relate-binary-inventory-c434a89-20261203`.
`read_binary_inventory.py` produced the five-target report.
`Read-WindowsLoader.ps1` recorded the exact live module and owner closure.
`verify-minimal-kit.sh` and the Dockerfile preserve the isolated Linux
rehearsal. The private receipts include the original loader and runtime
failures, the successful replay JSON and exit codes. Two independent
reviews checked the hashes, loader findings and acceptance scope.

### 4 December offline replay on `0449c16`

The same runtime-only Ubuntu 24.04 image ran the clean `0449c16` full
Linux x64 kit on glibc 2.39 and `libicu74`. The container had no `dotnet`,
Git, `pwsh` or Copilot CLI on its path. It ran as an unprivileged user with
networking disabled, a read-only root filesystem and read-only input
mounts. The App executed from a copy on temporary storage.

The recorded and authored commands passed with 22 and 21 events, 24
passing rows and the exact sentence from each input. Both original Relate
children exited. The query on the new cloned replay snapshot matched the accepted
Windows proof row exactly. All 648 payload files, the manifest, and the
snapshot retained their checksums. The CLI printed its telemetry notice
while the container remained offline. No model ran.

The kit manifest SHA-256 is
`9DE0FD5789FADB2B55990A72BF6F5B9E41069F3185BF0F265F0060FE443C0831`.
The new Linux replay snapshot SHA-256 is
`644CDB26CD930E50AB5AA0C1412F5AECAB8DC44217398146641C163AE5EBE735`.
See `verify-offline-kit.sh`, `offline.stdout`, `offline.exit` and the
container settings in `.relate/judge-readiness-d6a60ae-20261204`. This
checks the headless engineering kit on a clean runtime. H6 still depends
on the final artifacts and fresh-person acceptance.

## 4 December macOS cross-publish and runner inputs

Clean `8d4c5c4` self-contained app publishes for `osx-arm64` and
`osx-x64` both exited 0 on Windows with .NET SDK `10.0.403`. The normal
publish restored each `.NET 10.0.14` runtime and downloaded the matching
Copilot CLI 1.0.109 bundle. No App, Relate or Copilot binary ran on macOS.
[Copilot CLI release](https://github.com/github/copilot-cli/releases/tag/v1.0.109)

```powershell
dotnet publish src/Constellate.App/Constellate.App.csproj -c Release -r $rid --self-contained true --nologo -m:1 -nr:false `
    -p:UseSharedCompilation=false -p:UseArtifactsOutput=true "-p:ArtifactsPath=$build" -p:CopilotCliDownloadTimeout=90 -o $publish
```

| Target | Published app files | Mach-O files inspected | Apphost deployment field | Pinned Relate field | Highest field for this target |
| --- | ---: | ---: | ---: | ---: | ---: |
| `osx-arm64` | 610 | 36 | 12.0 | 11.0 | 15.0 |
| `osx-x64` | 612 | 38 | 12.0 | 10.12 | 15.0 |

Both `libQuestPdfSkia.dylib` and `libqpdf.dylib` declare macOS 15.0 for
both architectures. Each file matches the selected entry in the QuestPDF
2026.2.4 archive. Use macOS 15 or newer for the first native full-kit
qualification. Apple defines these values in the version load commands.
The completed runtime and platform checks still need a native Mac.
[Apple Mach-O load command source](https://github.com/apple-oss-distributions/xnu/blob/main/EXTERNAL_HEADERS/mach-o/loader.h) · [Microsoft .NET support on macOS](https://learn.microsoft.com/en-us/dotnet/core/install/macos#supported-versions)

The Intel Copilot package includes both architectures of `rg` and `tgrep`
under separate `darwin-x64` and `darwin-arm64` directories. Each helper
matches its directory's architecture and the corresponding file in the
SDK extraction. The Arm64 package carries the Arm64 pair. Both root CLI
license files match the existing pin. Native helper selection and the
loader evidence remain open. Separate staged checks covered the Mac
search notice inventory for both targets. [Mac search notice pins](2026-12-03-copilot-search-notices.md#4-december-macos-search-helper-notice-pins)

Both inspection scripts read the actual native headers. The first parser
reported unsupported loader commands and its first Intel pass flagged the
alternate Arm64 search helper. A raw header reader confirmed the deployment
and signature-command fields for all 74 recorded paths. Actual signature
validation and downloaded archive behavior require the native host. The
cross-publish logs and static inventories are under
`.relate/macos-cross-preflight-20261204`. Independent reviews checked the
loader evidence and the source-transfer boundary.

### Native source handoff rehearsal

The private `constellate-native-source-8d4c5c4.tar.gz` contains a shallow
Git clone with one visible commit. A fresh offline Linux extraction proved
the SHA-256, exact `8d4c5c4` commit and tree, all 1,240 restored tracked
files, and an empty status. The extracted source has no Git remote or object
alternate. The archive and checksum file are under
`.relate/macos-native-handoff-20261204`.

The refreshed handoff carries `2a8fe84`, with both Mac search notice
profiles and the copyable Unix replay guide. An offline Linux extraction
verified the exact tree `7b0101f21e24374d3aa1c3fc875f78c43857c4e2`, one
commit, all 1,244 tracked files, complete object reachability and a
current tracker. The new archive SHA-256 is
`A7807260608A5908A3ABB25899DADD827CA4BF952B6754007A07AD0ADA7E1562`.
The archive, checksum and receipts are under
`.relate/macos-native-handoff-2a8fe84-20261204`. The offline verifier ran
with a disposable writable home after PowerShell required a cache in its
first two read-only-home attempts. Both reviewers checked the archive
identity and the restored source scope.

The earlier engineering transfer carried `e4253bb`, including the
one-node qualification build command. It reuses the one-commit
`candidate.tar` from the cold Linux qualification. A separate offline extraction verified the
exact tree `f2853bbc41a3864f62b7f2b79512d27be25e7267`, all 1,244 tracked
files, both Mac notice profiles, the Unix guide and a current tracker.
The archive SHA-256 is
`FB6E09B5C7F9DFF07CD120504DCBEB95129770D0982128887A4CD59EACF7AA33`.
The archive, `SHA256SUMS.txt` and separate extraction receipt are under
`.relate/release-cold-build-20261204`.

The earlier transfer carries `42c3cbb`. A fresh offline extraction
reopened the single commit at tree
`58b89a184791700fe4ba5ef075d648ce729d653e` and verified all 1,244
tracked files, object reachability, both Mac notice profiles, the Unix
guide and the tracker. The source archive's SHA-256 is
`C0FF805FCDE4FB8C5ED553183EEE446301A071A135D730DCF2857058EEF61279`.
The archive and receipt are in
`.relate/release-cold-build-42c3cbb-20261204`.

The current transfer carries `cf194d7`, the source of the full
Windows kit using the published AgentEval archive. A fresh offline
Linux extraction verified all 1,244 tracked files, one reachable
commit, both Mac notice profiles, the Unix guide and the tracker.
The restored tree is `72d1391adf5d2a9c453107f6badd9dfe019e300b`.
The archive SHA-256 is
`34B791FF82352D557B02C13609121635CC4618CA961F8260BA4034E0058E7EF2`.
Use `candidate.tar` and `SHA256SUMS.txt` from
`.relate/linux-matching-full-kit-20261204`. The extraction receipt is
`mac-transfer.stdout` in that directory.

On a native Mac, run this block from the directory holding the current
transfer files. Record `sw_vers`, architecture and the pinned SDK before
qualification.

```sh
(
    set -eu
    test "$(uname -s)" = Darwin
    shasum -a 256 -c SHA256SUMS.txt
    mkdir constellate-native-source
    tar -xf candidate.tar -C constellate-native-source
    cd constellate-native-source
    git config core.bare false
    git config core.filemode true
    git read-tree HEAD
    git checkout-index --all
    test "$(git rev-parse HEAD)" = cf194d7e667edb99c6818823f13151a4eb8f34f8
    test "$(git rev-parse 'HEAD^{tree}')" = 72d1391adf5d2a9c453107f6badd9dfe019e300b
    test -z "$(git status --porcelain=v1 --untracked-files=all)"
    sw_vers
    uname -m
    dotnet --version
    pwsh -NoProfile -File tools/release/Invoke-ReplayKitQualification.ps1 -RunSolutionTests
)
```

The transfer rehearsal qualifies the archive and checkout procedure.
The native Mac command, replay, signing and release acceptance are open.

With a native kit built from source containing the Mac notice profiles,
run the checker and record direct version output from that kit. The
`$kit` variable is the completed native kit path. These probes use local
binaries without launching a harness or sending a prompt.

```powershell
$rid = if ([Runtime.InteropServices.RuntimeInformation]::OSArchitecture -eq 'Arm64') { 'osx-arm64' } else { 'osx-x64' }
$arch = $rid.Substring(4)
$native = Join-Path $kit "app/runtimes/$rid/native"
pwsh -NoProfile -File tools/release/Test-ReplayKitCliNotice.ps1 -KitDirectory $kit
& (Join-Path $native "ripgrep/bin/darwin-$arch/rg") --version
& (Join-Path $native "tgrep/bin/darwin-$arch/tgrep") --version
```
