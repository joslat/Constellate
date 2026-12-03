# Workspace graph labels at the Windows minimum size

The retained N07 readability issue reproduced in exact `7b6032f` native
Windows replay. At 1100×760 logical units and 96 DPI, the earlier-instruction
button fit and the summary and Inspector were readable. The graph's role,
file and result labels became small with the Inspector open. The chart
had scaled those labels with the rest of the scene.

Exact `0923b59a922b2d9aebeabb9127b91d2e0a0c5572` increases those three
labels when the graph is compact and the larger text fits its existing
row. Wrapped, explicit multiline and long labels keep their original
layout when needed. Result labels fit inside the existing target and above
the fault line. Marker positions, paths, hit regions and secondary
metadata keep their existing geometry. This addresses N07 in the active
R2 round under the approved narrow-window readability scope.

## Native comparison

The same genuine 140-event j11 export opened in the read-only viewer at
1100×760 and 1440×900 logical units, scale 1. Both App builds were pinned.
All four windows exited 0 and the input hashes stayed stable. The
minimum-size captures pair Impact at 17:27:06 and Passing at 17:29:14 UTC
in Essential and Full Detail. The new captions fit without overlapping
their neighbours in these views.

| Sampled text in minimum-size Passing | Ink rows before | Ink rows after |
|---|---:|---:|
| Importer and Control roles | 6 and 5 | 9 and 8 |
| `ImportBatch.cs` and `SummaryExport.cs` | 5 and 5 | 9 and 9 |
| Failed and passing result labels | 5 and 5 | 7 and 7 |

The pixel counts describe the retained settled Windows frames at this
size. At the default size, the compared lower chart strips in Essential
Passing and Full Detail Impact were pixel-identical. Neither independent
reviewer observed a new label collision in the default-size samples.

With the minimum-width Inspector open at 17:29:14, native clicks on the
enlarged captions did the following.

- Opened `SummaryExport.cs` from Control. Its observed commit stayed unreported.
- Opened the 24-row passing result and the exact recorded approval sentence.
- Opened the 23-row failed result with missing row 17 and no inferred human sentence.

The earlier and current captures, accessibility trees, dimensions, pins
and exits are under `.relate/d9-current-readability-20261203`. The
`native-comparison.json` SHA-256 is
`8503F4D3FBDA21D04774FC2864DC87DA8622B22D594E6087FFFBD0392BC80BCE`.

## Build and package evidence

The Release build passed with zero warnings and errors. Both focused
rendering and hit tests failed against the original App and passed on the
final App. The intermediate also passed the multiline ink probe. Source
review establishes the hard line-break fallback, and the probe covers that
fixture on the final candidate. The full affected run passed all 56 cases
across label layout, worktree, observed-run, Detail Level, recorded-view
and harness-filter tests. The `final-affected.xml` SHA-256 is
`6099CFE36B7EA5E83C9F319091E3A8D3807AA2E789375FDFE772B173AE49D148`.

```powershell
dotnet build tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore -p:CopilotSkipCliDownload=true -m:1
& $appTests -class Constellate.App.Tests.SessionLabelPresentationTests -class Constellate.App.Tests.WorktreePresentationTests -class Constellate.App.Tests.ObservedRunPresentationTests -class Constellate.App.Tests.DetailLevelPresentationTests -class Constellate.App.Tests.RecordedViewsTests -class Constellate.App.Tests.HarnessFilterTests -xml $affected
pwsh -NoProfile -File tools/release/Build-ReplayKit.ps1 -RuntimeIdentifier win-x64 -OutputDirectory <fresh-kit>
pwsh -NoProfile -File .relate/d9-current-readability-20261203/Verify-ReadabilityKit.ps1 -StartupOnly
```

Clean `0923b59` published 669 payload files. The relocated kit's manifest
SHA-256 is `C4DA7A7531173638D20E1A5462F1BF40A06E786EF3647FB53F5680C998A74481`.
The exact published App and staged viewer App both hash to
`2CFF3B63A904E2A120BA3E401363880F08CD0FBF54F956CF18546D6562E4C74A`.
Both keyless routes, five Relate notice checks and 18 Copilot notice
checks passed. The packaged Cypher proof returned the same single row
against the existing recorded `.rl`, whose hash stayed unchanged.

The first publish attempt, on the intermediate source, retained an
`NU1900` error reaching NuGet's audit service. Clean final publish with
network access passed. The first direct startup invocation had an empty
receipt despite the shell reporting 0. The reviewed process helper then
captured exit 0 and both completed streams for first startup and reopen on
one new isolated workspace. They showed stable workspace identity, zero
CLI starts and role results, successful disposal, and no model or UI
initialization.

Both independent reviews accepted the described native, source and test
scope. This closes the reproduced N07 label finding. Full D9 specification,
human usability, other visual configurations and frozen release acceptance
remain open. No external model or composer approval ran.
