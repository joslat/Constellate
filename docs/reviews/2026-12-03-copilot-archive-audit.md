# Windows Copilot CLI archive audit

The Windows replay kit at `a1e859f` packages the GitHub Copilot SDK `1.0.31`
and selected contents of the Copilot CLI `1.0.109` Windows x64 archive.
The downloaded 96,624,417-byte archive matched the public release digest,
`5BA9BFC3104D8E37462E9A5214A3CC88E6E2201B972981B6BDF447EE2F8F49BC`,
and the SDK cache checksum. [Official release assets](https://github.com/github/copilot-cli/releases/expanded_assets/v1.0.109)

The audit read the archive without extracting it. All 103 files in
`app/runtimes/win-x64/native` matched their archive members, including
the `copilot.exe` and `copilot_runtime.dll` aliases. Each match checks path
selection, length and SHA256 in the source kit, relocated kit and the
658-file kit manifest. The root CLI license makes 104 checked kit paths
from 102 distinct archive members. The root license, OneAuthInterop,
QuickJS and rquickjs notices were present with their exact archive bytes.

Three notice files are outside the SDK's selected loose payload. They
belong to the excluded Foundry Local SDK subtree, its `adm-zip` package,
and the excluded WebView subtree. This file audit covers the kit's loose
paths. Embedded dependencies still require review. In a separate
`rg.exe --version` probe, the shipped binary reported ripgrep 15.0.0
with PCRE2 10.45. The SDK archive did not provide
a separately named ripgrep notice. The corresponding upstream notices,
`tgrep` provenance and applicable redistribution conditions remain open.
The pinned CLI license applies separately from Constellate's source
license. [Pinned CLI license](../../tools/release/notices/copilot-cli-1.0.109/LICENSE.md)

The later [Windows search-notice review](2026-12-03-copilot-search-notices.md)
documents the identified versions, nine added notices and the remaining
binary provenance and redistribution gaps.

The audit exited `0` when run with
`python -B .relate/rc-kit-copilot-20261203/Audit-CopilotArchive.py`.
`acquisition.json`, `archive-audit.json` and `ripgrep-version.log`
retain the original source, each file match and the separate version
probe privately. Independent review reproduced all 104 bindings. The
reviewed Windows qualification kit keeps `ReleaseReady=false`.
