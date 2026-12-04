# Copilot search notices

The scope is the Windows x64 replay kit from
`cb0d5cef98acc2e9a4296e43c9ec40c1621525ef`. The builder associates
nine upstream notice files with two exact executables already present in
the Copilot CLI 1.0.109 archive. The builder adds separate inventory
records for tgrep, ripgrep and the PCRE2 version reported by ripgrep.
Source, byte lengths and SHA256 values are in the
[notice pins](../../tools/release/notices/copilot-cli-1.0.109/win-x64/search-notices.json).

- **tgrep 1.2.7** reports its version directly. The published Microsoft
  Windows executable and the one in Copilot have the same SHA256
  `1B98AF861E894836A18D7E8C286070940178FC44888E80E4C98886DEEA1CB42A`
  after excluding the PE checksum field, security directory entry and
  terminal certificate table. All seven PE section hashes match. The
  raw binaries have different certificate data. The root notice and
  three vendored `ignore` notices come from tagged source.
  [Microsoft release](https://github.com/microsoft/tgrep/releases/tag/v1.2.7)
  [PE format](https://learn.microsoft.com/en-us/windows/win32/debug/pe-format)
- **ripgrep 15.0.0 and PCRE2 10.45** are reported by the bundled `rg.exe`,
  including PCRE2 JIT. Its normalized bytes differ from both upstream
  x64 Windows packages and the third comparison against Microsoft's
  separately published prebuilt. The three ripgrep notices agree in both
  upstream Windows ZIPs. The two PCRE2 notices come from the upstream
  archive, and its license bytes also match the tagged source file.
  The exact downstream build and its complete dependency inventory remain
  unverified.
  [ripgrep release assets](https://github.com/BurntSushi/ripgrep/releases/expanded_assets/15.0.0)
  [Microsoft prebuilt](https://github.com/microsoft/ripgrep-prebuilt/releases/expanded_assets/v15.0.0)
  [PCRE2 release](https://github.com/PCRE2Project/pcre2/releases/tag/pcre2-10.45)

| Check | Observed result |
|---|---|
| `Build-ReplayKit.ps1 -RuntimeIdentifier win-x64 -OutputDirectory <kit>` | Clean source, exit 0, 667 payload files. Manifest SHA256 `17288A60F69619011956E45D721B8810247FE1A9DBD7844C3E54A5F40C98BF63`. |
| `Test-ReplayKit.ps1 -KitDirectory <relocated-kit> -ManifestSha256 <hash>` | Both keyless routes exited 0 outside Git. Authored 21 and recorded 22 events each yielded 24 rows, exact approval provenance, expected stale recipients and original-child closure. The kit stayed unchanged. |
| `Test-ReplayKitCliNotice.ps1 -KitDirectory <relocated-kit>` | 18 passed, 0 failed. Three component records and nine notice files matched the executable pins and manifest. |
| Same notice check against the earlier kit and two disposable tamper cases | Exit 1 for the earlier kit with missing search details. Exit 1 with the expected diagnoses for the changed PCRE2 notice and changed tgrep executable. |

Both independent reviewers accepted the scoped implementation and
reproduced the notice and executable comparisons. Original archives,
replay reports and negative outcomes are retained under
`.relate/rc-kit-search-notices-20261203`. The package is internal
qualification evidence with `ReleaseReady=false`. Full redistribution
and other target reviews, native platform qualification, the human D9
repeat, and the frozen release remain open. No GUI or model ran.

## Linux x64 executable and notice pins

The Linux profile binds the nine notices to the two exact executables in
Copilot CLI 1.0.109. The bundled tgrep 1.2.7 executable matches Microsoft's
Linux x64 musl release byte for byte. The bundled `rg` reports ripgrep
15.0.0, commit `3a612f88b8`, with PCRE2 10.45 and JIT. It differs from the
executables in the official ripgrep archive and the Microsoft Linux x64
prebuilt. The exact downstream build and its complete embedded dependency
inventory remain unverified. [Linux notice pins](../../tools/release/notices/copilot-cli-1.0.109/linux-x64/search-notices.json) ·
[Microsoft tgrep release](https://github.com/microsoft/tgrep/releases/expanded_assets/v1.2.7) ·
[ripgrep release](https://github.com/BurntSushi/ripgrep/releases/expanded_assets/15.0.0) ·
[Microsoft ripgrep prebuilt](https://github.com/microsoft/ripgrep-prebuilt/releases/expanded_assets/v15.0.0)

The standalone notice checker now requires the manifest RID to match the
published .NET target before choosing the search notice profile. It passed
18 checks against the retained Windows kit. A disposable copy whose
manifest was relabeled `osx-x64` while keeping Windows dependencies was
refused at that check. Version output, executable comparison and both
verification receipts are in `.relate/linux-copilot-notices-20261203`.

The clean native `63e2347` Linux x64 kit contains 648 payload files. Its
manifest SHA-256 is
`A0B48941D901D74CB12D440A9D1655BBF459E91EDA9479DCB161335F7D7B25BB`.
The relocated copy passed all 18 CLI notice checks and five Relate notice
checks. It passed both keyless replays while keeping its inventory unchanged.
The 21-event authored design and 22-event store recording each returned
24 rows, exact approval words, expected stale recipients and closure of the
original Relate child. All 21 artifact refusal checks also passed, including
the native publish-failure fixture. The qualification and helper suites
passed 13 and 115 checks respectively. The negative-run binding records the
relocated path, manifest hash, container arguments and result hash from the
actual run. The receipts are in
`.relate/portable-fixtures-20261203/relocated-kit`. This covers the native
Linux x64 package and its declared notices. The package remains internal
qualification evidence with `ReleaseReady=false`.

## 4 December macOS search helper notice pins

Copilot CLI 1.0.109 carries two search executables in the Arm64 package
and four in the Intel package. The Intel package carries an Arm64 copy
of each helper as well. All six Mach-O files from the Windows cross-publish
at `8d4c5c4` matched Microsoft's `tgrep` 1.2.7 and `ripgrep-prebuilt`
15.0.0 release by architecture outside the verified signing-related bytes.
The comparison accounts for the terminal code signature, its load command
and the `__LINKEDIT` extents. The unsigned Intel originals also required
accounting for the changed header command counts and 8 or 12 bytes of
zero padding. The original files stayed intact.
[Microsoft tgrep release](https://github.com/microsoft/tgrep/releases/expanded_assets/v1.2.7) ·
[Microsoft ripgrep prebuilt release](https://github.com/microsoft/ripgrep-prebuilt/releases/expanded_assets/v15.0.0) ·
[Apple Mach-O definitions](https://github.com/apple-oss-distributions/xnu/blob/main/EXTERNAL_HEADERS/mach-o/loader.h)

All three macOS ripgrep executables contain `10.46 2025-08-27` as a
null-terminated string in `__TEXT,__cstring` and declare no dynamic PCRE2
library. The checksum-pinned `pcre2-sys` 0.2.10 crate in ripgrep's lockfile
contains the same version and date in its vendored header. The official
10.46 archive's `COPYING` and `LICENCE.md` match both the 10.46 source tag
and the exact bytes already pinned under 10.45. The Mac profiles reuse
those bytes and package them under `notices/PCRE2/10.46/`. Both upstream
ripgrep macOS archives include the same three notice files as the Linux
profile. The version pins and inventory tie the two Intel alternate
executables to their actual file bytes as well as the kit manifest.
[ripgrep lockfile](https://github.com/BurntSushi/ripgrep/blob/15.0.0/Cargo.lock) ·
[Microsoft build inputs](https://github.com/microsoft/ripgrep-prebuilt/blob/5c302c331f59f578fd90e024a8f374012c40e8b4/build/build.sh) ·
[PCRE2 10.46 release](https://github.com/PCRE2Project/pcre2/releases/tag/pcre2-10.46) ·
[Arm64 pins](../../tools/release/notices/copilot-cli-1.0.109/osx-arm64/search-notices.json) ·
[Intel pins](../../tools/release/notices/copilot-cli-1.0.109/osx-x64/search-notices.json)

| Check | Observed result |
| --- | --- |
| `python .relate/macos-search-notices-20261204/Verify-SearchHelperProvenance.py` | Exit 0. All six strict Mach-O comparisons matched. The version marker was in the compared bytes of all three ripgrep executables. |
| `pwsh -NoProfile -File .relate/macos-search-notices-20261204/Test-MacSearchNoticeStaging.ps1` | Exit 0 on Windows. The production copy functions and standalone notice checker verified 18 checks, three components and nine search notice files for each actual Mac publish. The Intel inventory included three alternate bindings across two distinct files, with ripgrep and PCRE2 sharing the same executable. |
| Five disposable staging negatives | Modified Intel alternate bytes were refused by both copy and verification. Verification also refused an omitted alternate in either the component record or the manifest, and an omitted primary executable in the Arm64 manifest. |
| `Test-ReplayKitCliNotice.ps1 -KitDirectory <retained-kit>` | Retained `c821211` Windows x64 and `1b7c4e7` Linux x64 kits passed 18 checks each. |
| `pwsh -NoProfile -File tools/release/Test-ReplayKitHelpers.ps1` | Offline Linux in `constellate-local/sdk:10.0.403-fontconfig-git2.56.1-20261203` passed 124 checks. The local Windows run exited 1 when creating its file symlink fixture at line 89 because the account lacks that privilege. |

The independent correctness review reproduced the raw binary and notice
pins. It found that the standalone verifier required exact manifest
entries for alternates and could miss a missing primary entry. The shared
manifest check and the new primary omission case resolved that finding.
The independent design review also tightened the wording of the Arm64
comparison. Both reviewers accepted the final scoped verification.

The native-runner checklist adds `rg --version`, `tgrep --version`, and
the notice checker on the actual kit. Native loader, signing, replay and
runtime selection evidence are pending, along with full redistribution
review. The Mac staging runs exercised the notice functions on Windows.
No desktop interaction or model call ran.
