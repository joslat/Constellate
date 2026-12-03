# Windows Copilot search notices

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
