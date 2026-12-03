# Windows App suites on 3 December

## Full source suite with owned Claude session controls

The unfiltered Windows App run built from `75fed492ac3e8ed4ceae02842cf58081d0fe2768`
and passed **678 of 678** in 12 minutes 16 seconds. It exited 0 with zero
failures, skips, errors or unrun cases. The build completed before work on
Overseer guidance started. That work used a separate output directory
and has its own affected tests and native replay.
[Overseer verification](2026-12-03-overseer-guidance.md)

```powershell
dotnet test tests/Constellate.App.Tests -c Release --no-restore -m:1 -p:CopilotSkipCliDownload=true --blame-hang-timeout 120s --blame-hang-dump-type none --logger 'trx;LogFileName=full-app.trx' --results-directory .relate/d20-app-full-75fed49-20261203
```

The App SHA-256 is `8C6BAD9F7D167E625D1714EC41216D4DC5F64237CAE48DAED6DD610C5F23DD7B`.
The TRX SHA-256 is `35110BB30736F5DA6F650000B02C2A653EA3987ED5B96B480D1EFEAF86383574`.
The full App suite ran without provider credentials or an external model.
The live session and reopen were exercised separately.
[Native session controls](2026-12-03-claude-session-control-qualification.md#verified-windows-desktop-flow)

## Full source suite after restart recovery

The first unfiltered Windows App run on the recovered `ddd7c91` source
passed **677 of 677** in 12 minutes 27 seconds. It exited 0 with zero
failures, errors, skipped or unrun cases. The TRX contains passing results
for all 20 cases in the two test methods that reported Windows fixture
cleanup or store initialization failures during the interrupted pre-restart
run. The interrupted run remains in the [recovery record](2026-12-03-task-archive-and-restart-recovery.md#restart-recovery).

```powershell
dotnet test tests/Constellate.App.Tests -c Release --no-restore -m:1 -p:CopilotSkipCliDownload=true --blame-hang-timeout 120s --blame-hang-dump-type none --logger 'trx;LogFileName=full-app.trx' --results-directory .relate/qualification-windows-ddd7c91-20261203
```

Source and tests stayed byte-unchanged while the suite ran. Only
documentation was edited. The App SHA-256 is
`E3F5EF54836013E64A8E7EF72771E5AECB23745FA780AC23664CE5A3510E1440`.
The TRX SHA-256 is
`7669FACE54D2650DE6464929AFA498DEB09A690F9F29F9897C7433CF591F6B0F`.
The run used no external model. It establishes a clean Windows App
component result for the recovered development source. D9, the frozen live
recording and platform qualification retain separate evidence requirements.

## Full suite on the packaged Windows docking candidate

The relocated `c5f97da` package ran the full Windows App suite with
provider credentials cleared. The unfiltered runner passed **659 of 660**
in 771.278 seconds. It exited 1, with one failed assertion and zero errors,
skips or unrun cases. All 118 checked inputs stayed unchanged.

The assertion compared canvas pixels in
`NoAppliedWorktreeObservationKeepsOriginalCanvasPixelsAndAnchors` just after
opening recorded Connections. The first and second frame digests differed.
An isolated repeat passed on the original App and test DLL. The original
failure's cause remains unconfirmed. The newer test explicitly selects
Less motion before comparing canvas pixels at rest. It retains the exact
pixel, layout and anchor assertions. Separate tests still check animated
entry and departure. The revised assertion also passed on the original
packaged App in a separate test-only stage.

```powershell
pwsh -NoProfile -File .relate/d9-docking-20261203/Run-ExactFullAppCases.ps1
```

The original XML SHA-256 is `62BDC51A0DC562E3CB9413A668BE31AC6298E8F5A95D270A962E1FF42D333DF4`.
The original full result and exact-case repeat stay under
`.relate/d9-docking-20261203/complete-app-suite`. The two runs supply passing
evidence for each distinct case across invocations. A single unfiltered
green result on this exact App remains unobserved. No model call ran.

## Full suite on the packaged Windows keyboard candidate

The unfiltered xUnit runner passed **659 of 659** cases against the exact
packaged `6648b4f` App. One invocation exited 0 with zero failures,
errors, skips and unrun cases. The stage used ten packaged product
assemblies, 103 native runtime files, pinned Relate, the packaged App
symbols and the same test DLL as the current 30-case focused run. All
118 input pins remained stable. The runner completed in 828.272 seconds
with provider credentials cleared.

```powershell
pwsh -NoProfile -File .relate/d9-presence-focus-20261203/Run-ExactFullAppCases.ps1
```

The XML SHA-256 is `3F03A62B6C1A9B1A497F95F5DCACDCF1B407DC77791496291E686D9C9B2EC30B`.
The staged App SHA-256 is
`969C6C27007E0E18904109FE66D9451F74496C5D5BEC53F27C8CEFE56A198BA7`.
The manifest SHA-256 is
`EE519C63F15BCFA412C087C566721D1B050B0DB55A130C453DFCA7FD36AD9518`.
Receipts stay in `.relate/d9-presence-focus-20261203/complete-app-suite`.
Both independent reviewers checked the raw XML, input hashes and the
unfiltered invocation.
The earlier unfiltered 656 of 658 result and both focused retries remain
in the record. The current result covers the Windows App suite. Full
release qualification, actual human acceptance and other platforms
retain separate gates.
[Packaged focus and motion evidence](2026-12-03-d9-interaction-rating.md#presence-allowance-card-focus)

## Published interactive startup and motion candidate

The unfiltered Windows App suite staged the exact `353042d` App, ten
packaged managed assemblies in total, all 103 native runtime files and
pinned Relate. The independent stage used the original Release xUnit
runner with provider keys cleared. Its 119 checked input pins stayed
stable. The run exited 1 after **656 of 658** passed, with zero errors,
skips or unrun cases. The failures were both from `WorkspaceStoryTests`.

The story's Connections visibility belongs to its ScrollViewer. The
original test asserted visibility on the canvas child. A second test
expected the neutral Inspector to disappear immediately when Connections
closed. The revised tests check the actual surface, require immediate
input disabling, wait for settled visibility, and preserve the draft,
selected evidence, clock and read-only checks. The three authored layout
captures now wait for motion to settle. Product assemblies stay unchanged.

The focused retry rebuilt only the test input and used the same published
App and verified runtime again. **All 15 WorkspaceStory and SurfaceMotion
cases passed**, including both named failures with their revised assertions.
The first focused attempt still checked the child and passed 14 of 15.
Together the unfiltered and final focused executions give passing evidence
for 658 distinct case names, across two test DLLs on one product build.
A single unfiltered green run on the amended test DLL remains unrun.

```powershell
pwsh -NoProfile -File .relate/d9-interactive-startup-20261203/full-app-suite/Run-PublishedAppSuite.ps1
dotnet build tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore -p:CopilotSkipCliDownload=true -m:1
pwsh -NoProfile -File .relate/d9-interactive-startup-20261203/Retry-WorkspaceMotion.ps1
```

The test build finished with zero warnings and errors. The original
XML SHA-256 is `79D2D0B3001EA2851920566F94DB0F708ADA66BEB8DF0063525F5ED2220B72F0`.
The final focused XML SHA-256 is
`9BE67BB8F862255BA03166967E4044E1961F97EFC040EA589A7833039D2FD64D`.
The unfiltered result, both focused attempts and case-name reconciliation
are retained in `.relate/d9-interactive-startup-20261203`. The tests ran
keyless. Both independent reviewers accepted the revised tests. The
correctness review also reconciled the raw XMLs and verified the pinned
inputs across both stages. Native motion and human acceptance have separate
evidence.
[Measured native viewer scope](2026-12-03-d9-interaction-rating.md#native-j11-at-both-windows-sizes)

## Published Inspector focus candidate

The full Windows suite used the ten packaged product assemblies and 103
native runtime files of the clean `2356ece865f44774ddf70448d614d84f7ae62b41`
kit. The Release test inputs at integrated `f6ccb2a` matched that source.
The staged `Constellate.App.Tests.exe -xml result.xml` used pinned Relate
and cleared provider credential variables for the run.

The unfiltered invocation exited 1 after 1,100 seconds. It passed
**643 of 646 cases**, with zero errors, skips or unrun cases. All 119
input pins stayed stable. The original result preserved these failures:

| Case | Reported failure |
|---|---|
| Fixed-source canonical approval disagreement, `fault: key` | Store `SourceCapture / Cancelled` during fixture startup |
| Dirty handover without consent | Store `ExportRecovery / Cancelled` during fixture startup |
| Memory Ask while indexing | Controlled fixture approval returned unconfirmed before the Ask interaction |

The independent review found no direct overlap between the three setup
failures and the Inspector focus and Claude startup receipt changes. The
underlying cause remains unreported. A separate `-parallel none` retry
on the identical staged runner selected the three failed methods. It
exited 0 with **8 of 8** passes, including all six disagreement variants.
Exact display names matched the three original failures to passing rows.
All 646 distinct cases have passing evidence across the two invocations.
The unfiltered invocation remains recorded as failed. The inputs and
original XML stayed unchanged during the retry. Both independent reviewers
verified the result hashes, exact case names and 119 input pins. Current
candidate-native confirmation, the human walkthrough and platform
qualification remain open.

| Receipt | SHA-256 |
|---|---|
| Published App | `16C1078B9FD3879F7D77266AF8A8E56D5A136E0AF91861CED9261D86DFF854EA` |
| Windows kit manifest | `16061E7C16FC70D9C8CFFB31E4D3D197BD8479F77993C3AC6E376EFE9832C0D3` |
| Release test DLL | `53F01A85B0BCCEE3971E21659320D5873B728C35AC07CDB8C91232CEED40E39B` |
| Original result XML | `69A7716176D16E2D9AD33153ED37838F1BA2DA2A473973020225768699497F4E` |
| Serial retry XML | `42BDE1004972A98F4D77E6374546AEE70A1FEBB802047E90BB2C6FCFD01C1BD6` |

Both commands ran from `C:\git\Constellate`.

```powershell
pwsh -NoProfile -File .relate/d9-published-inspector-full-app-20261203/Run-PublishedAppSuite.ps1
pwsh -NoProfile -File .relate/d9-published-inspector-full-app-20261203/Retry-FailedAppCases.ps1
```

The private scripts, input pins, raw XML, logs and verification are in
`.relate/d9-published-inspector-full-app-20261203`.

## Current retained-sentence published binary

The complete native Windows App suite used the exact published App at
`3f0c1a515ed73f3793b8c9e5bcebd8a5279d3592`. The isolated build and test
stage verified that source and test inputs matched the integrated
`ff022b9` checkout. It used the 669-file kit manifest, the manifest-pinned
native Copilot runtime and the pinned local Relate binary.

The staged `Constellate.App.Tests.exe -xml result.xml` exited 0 in one
invocation with **645 passes**, zero errors, failures, skips or cases left
to run. The App, test DLL, runner, Relate and 103 native runtime file
pins stayed stable. The suite was keyless.

| Receipt | SHA-256 |
|---|---|
| Published App | `B006BA56C1EBD1E973DFA9DB97C0FE89138F5A30280ABF165E79548DC6FEF083` |
| Windows kit manifest | `2808D50C22B16C27B0037C0ACDDE60D248753F6442A23FD2B1F9EA1B88C97443` |
| Release test DLL | `1634577AFE9348F4DA88006DA8EF50B03C51469E57AE08B0231C03B248602ABC` |
| Result XML | `4B27B7EF5FC05E03486B77CB4DD67EF99AB7C146D4B569B1663650CB1B4EBA82` |

The raw invocation, input pins, log, XML and result verification are in
`.relate/d9-morning-app-suite-20261203`. Scope is the Windows App
component, with the latest Inspector change. Both independent reviewers
checked the result and exact App binding. Actual user acceptance,
fresh live approval and full platform qualification remain open.

## Checkbox and receipts published binary

The exact published App at
`9078505b3b7677218cc045ea9cbfefef4e0ee912` ran the full native Windows
suite with the manifest-verified Copilot runtime and the pinned local
Relate binary. The staged `Constellate.App.Tests.exe -xml result.xml`
exited 0 in one invocation. All **644** cases passed, with zero errors,
failures, skips or cases left to run. The App, test DLL, runner, Relate
and 103 native runtime file pins stayed stable. All tests were keyless.

| Receipt | SHA-256 |
|---|---|
| Published App | `D3A8FE7BCC79629C423D7180FF1B8F7D31EA264493236BD4DAB00D1FC1F5E94F` |
| Release test DLL | `4FD2A9398B0475E32993A7C8E28ABCDE79B74516E8F24D0183A1BE0181B12E22` |
| Result XML | `DE6A18F3B6A20B7732749DF1FB0774859098AB4A07E8E982B652155BE3AEC48F` |

The raw invocation, input pins, log, XML and verification are in
`.relate/d9-current-published-suite-20261203`. The subsequent single
Inspector action and its test were checked separately on `3f0c1a5`.
The newer production binary also has the separate 645-case run above.
[Latest Inspector evidence](2026-12-03-retained-sentence-inspector.md)

## Compact-label published binary

`0923b59a922b2d9aebeabb9127b91d2e0a0c5572` ran the complete Windows App
suite with the exact published App and pinned Copilot runtime. The App
SHA-256 was
`2CFF3B63A904E2A120BA3E401363880F08CD0FBF54F956CF18546D6562E4C74A`.
The App test DLL SHA-256 was
`204455A13620E0C830E6AB4F3BEC7AA22A3AB7172D19058F3F5910D509943AA6`.
All 103 staged native runtime files matched the verified kit.

The staged `Constellate.App.Tests.exe -xml result.xml` exited 1 with
639 passes, one failure, zero errors and zero skips. The failed
`SelectedWorkspaceTests.ActualAppOwnerApprovesAnObservedFileEditWithExactHumanWordsAndSameSourcePublication`
case reached its controlled approval and source publication. Reopen
then reported startup stage `Recording (NotReported / Other)`. The
original failure has no more specific reported cause. The same runner
with `-method` for that exact case and `-xml reopen-retry.xml` exited 0
with one pass, zero errors and zero skips. The App, test DLL, runner,
Relate and native runtime pins stayed unchanged across both invocations.
This is passing evidence for 640 distinct cases across the two runs.

Private receipts are in `.relate/d9-final-app-suite-20261203`.
The original result SHA-256 is
`ABFA41007EC5DDD56CDF35919B9714BEBB8F9662FBFA545CF555534739221A33`.
The retry result SHA-256 is
`4CF38DFF10361444AAE9AC576E2D04508D284D95E8F5132154722A19545E2D90`.
Both runs were keyless and used a controlled test owner. The newer
checkbox and Inspector changes have a separate 85-case affected run.
[Latest App scope](2026-12-03-checkbox-focus-and-receipts.md)

## Earlier keyboard candidate

3 December 2026. The test assembly was built in Release from clean
`7b6032f71c9739fe74e936e60bc6b77243ff9580`. App, test, fixture, build
configuration and Relate source inputs were identical at integrated
`56e50d2ce5e9161689933403034a9f8556ba7468`. The staged App module SHA-256
was `5795A9707379569A10895620B88390FD082D4441EEE42AB066FA7AD3EE5DCCE3`.
Both runs used native Windows and the pinned local Relate binary.

## Results

The full staged run completed 638 cases in 758.943 seconds. It exited 1
with 636 passed, two failed, zero skipped, zero errors and zero unrun.
Both widths of the allowance chip test stopped at `CodingCreation`,
before showing the window. An isolated retry with its own external temp
directory reproduced both failures under the original setup.

The stage was missing the 103 native Copilot files present in the
relocated 669-file Windows kit. The corrected stage preserved all 157
top-level files, including the same App and test DLLs and launcher. It
added the manifest-verified native runtime from that kit. The exact two
allowance cases then passed, with exit 0 and stable pins. The tests open
the local SDK owner and exercise the chip headlessly. They assert zero
account-probe calls and no change to the ledger or coding state.

```powershell
pwsh -NoProfile -File .relate/app-rc-20261203-exact/Invoke-ExactAppSuite.ps1
pwsh -NoProfile -File .relate/app-rc-20261203-native-runtime/Invoke-ExactAppSuite.ps1 -AllowanceOnly
python .relate/app-rc-20261203-native-runtime/verify_composed_suite.py
```

The comparison matched exact class, method and parameterized test names.
It found passing evidence for 638 distinct App cases across the full
execution and the two-case retry. The full run's XML SHA-256 was
`76063628ADA4229FB8106EFCDF281EB83A44B5039C24DB0F573A6D733A3263DF`.
The retry XML SHA-256 was
`2EDD29A6286274A5395FC171AF3FA8A04F1D44E84A955E800BAC44261A1F709D`.
The two independent reviews checked the exact evidence. The original
failure, isolated reproduction, repaired retry and `composition.json`
remain in their respective ignored run directories.

## Scope

This is App component evidence across two runs. The current Windows
replay kit's relocation and direct query are covered separately. D9's
five-task human repeat, the fresh frozen recording, full Windows
confinement, macOS and release acceptance stay open. The suite required
no external model run or composer action.
[Windows kit evidence](2026-12-03-judge-snapshot-proof.md)
