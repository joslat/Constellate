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
