# QuestPDF dependency notices in the Windows replay kit

The pinned QuestPDF `2026.2.4` archive carries twelve dependency notices
and a `readme.txt` in `ExternalDependencyLicenses`. NuGet extracts them
under that folder. The previous kit selected notices by basename and
omitted these thirteen files. Its archive comparison failed on the first
missing file, `emsdk.txt`. [Pinned QuestPDF package](https://www.nuget.org/packages/QuestPDF/2026.2.4)

`a1e859f` adds text files under the package-root notice folder to the
existing discovery rule. The controlled fixture rejects similar folder
names, nested lookalikes and a `.dll` in the notice folder. It also checks
exact bytes and confirms that the source inventory stays unchanged.
The original helper test failed at discovery. The repaired command passed
these assertions and reached the existing symbolic-link test. Windows
refused link creation because the account lacks the required privilege.
Both results are retained.

## Native evidence

Clean Windows x64 source `a1e859f` built a 658-file self-contained kit. The
manifest SHA256 is
`A60B2091DA1EAF5CD4D549DB467A02DB69ADD326963475512FEF32965FE81E86`.
The archive audit matched 14 notice files, including the existing package
license guide, across the original archive, physical kit, dependency
notice inventory and payload manifest. All six Windows native package
members and the existing 4,500-byte Lato OFL also matched the archive
bytes. The audit accounts for the archive's double separators and the
extracted package paths. Two independent reviews reproduced the archive
binding and accepted the bounded Windows evidence.

The relocated kit ran both keyless routes outside the checkout. Both
exited 0, returned 24 passing rows with no missing rows, and matched
the stale holders and exact approval provenance. The authored route
reported 21 events and the recorded route reported 22. Both original
Relate children exited and the App stayed in console verification.
All payload and manifest bytes remained stable. The same archive audit
passed after relocation, and all six Copilot CLI notice checks passed.
No model ran.

```powershell
pwsh -NoProfile -File tools/release/Test-ReplayKitHelpers.ps1
pwsh -NoProfile -File tools/release/Build-ReplayKit.ps1 -RuntimeIdentifier win-x64 -OutputDirectory $newKit
pwsh -NoProfile -File tools/release/Test-ReplayKitCliNotice.ps1 -KitDirectory $relocatedKit
pwsh -NoProfile -File tools/release/Test-ReplayKit.ps1 -KitDirectory $relocatedKit -ManifestSha256 $publishedChecksum
pwsh -NoProfile -File $archiveAudit -KitDirectory $relocatedKit
```

The `build.json`, `replay-verify.json`, both audits and helper logs are
retained under `.relate/rc-kit-questpdf-20261203`. The builder and verifier
both record `ReleaseReady=false`. Per-target native notice and distribution
review, full Windows confinement, macOS and Linux qualification on the
frozen candidate, and the new-person run retain their own gates.
