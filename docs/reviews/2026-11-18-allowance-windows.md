# D15 allowance windows review

18 November 2026. This App-only package starts from accepted reader checkpoint 75753fd in
the new track/allowance-views-app branch; the earlier D14 branch is preserved. It implements
explicit account-source selection, isolated immutable reports/original read tasks, all reported
windows and read-only Codex reset inventory. Coding attachment is unchanged. Manual Claude
balances remain F9; reset spending and hand-over are not part of D15.

Ten files are frozen at 61904F34A97882BD32719EBCD6B2435332274B361D3ABF8B7057491ADAACBF7F.
The component build passed with zero warnings/errors, 2.23 seconds. Scoped tests passed 39/0/0,
2m29s: 25 unchanged allowance cases, 13 new cases and one intentionally updated Claude-ready
expectation. The original 38/1 result is preserved: it expected the formerly hidden Claude
account chip, whereas D15 now verifies Claude's own unreported chip, no Copilot data and no
automatic reads. That expectation change is not a claimed production bug fix or fabricated RED.
An earlier analyzer-only compile attempt is retained separately.

Four captures visibly label controlled headless/synthetic account data with no vendor read.
They cover Claude windows, reported Codex count versus capped rows, zero count and unavailable
state. Root inspected the reported-reset frame; the design reviewer inspected the full set
against mockup27 and closed with no required findings. The images are not native desktop screenshots.

The correctness audit confirmed one required P2: an awaited backend error after caller
cancellation could enter the generic catch and publish unavailable instead of cancellation.
The deterministic throw-after-cancel regression genuinely failed the unchanged production code
(0 passed, 1 failed), then passed after the narrow repair (1 passed, 0 failed). Caller/baseline
cancellation and closed state are now checked under the same publication lock before any failure
report. Existing successful/OCE guards remain. No cancellation framework or source-wide rewrite
was introduced. The expanded affected filter includes the five existing pure launch-admission
methods requested by correctness. The repaired component passes 62/0/0 (40 allowance cases and
22 existing admission cases), with a clean App build and stable ten-file pins. Both source
reviews close without remaining required findings at freeze
0845BC18863A6989AEEA41B87C7924D44AFB27FBE589988036FE158635D87264.

All four v1 PNG bytes were hash-verified and archived privately before the capture cases rerendered.
New clocks in subsequent frames will not replace the original visual evidence.

## Integrated verification

Root copied exactly those ten accepted App paths to Main. The solution build exited0 with
0 warnings/errors in24.93s. The current affected App suite exited0 with **62 passed,0 failed,
0 skipped**,2m27s; all62 identities are unique and all source pins match before/after/current.
All-source joined closure, captured source identity, immutable vendor collections, field presence,
literal Int64 reset counts and cancellation publication are covered by the completed source reviews.

Commands (Windows, from the repository root):

```powershell
dotnet build Constellate.slnx -c Release -m:1 --nologo
$filter = 'FullyQualifiedName~Allowance|FullyQualifiedName~DefaultReplayAndExplicitLiveModesKeepTheirOwnOptions|FullyQualifiedName~InvalidSelectionIsRejectedBeforeResourceStartup|FullyQualifiedName~TrustedLaunchSelectsOnlySupportedHarnessAndNativePath|FullyQualifiedName~CohortAdmissionRejectsUntrustedOrImplicitExecutionBeforeOpening|FullyQualifiedName~CohortOptInDoesNotAlterOrdinaryStartupOrReplay'
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-build --no-restore -m:1 --nologo --filter $filter --logger 'trx;LogFileName=app.trx' --results-directory .relate/allowance-app/integrated-v1
```

Private result E82233FCC1979EC20FFED16EB6498819D3AFB43D951DE58EDC9D29F7C9D1CAD2;
TRX A519422208B081D8C8B3A37A06968AE608A3B6D80C6A35758FFF051B3E4BB4F5.
Unchanged accepted Budget182 evidence is reused, not relabelled as another current run.

## Actual accounts through the App

The private pinned headless helper used the production default App reader factories, one explicit
Claude refresh and one explicit Codex refresh. It acquired two Claude windows and one Codex window
plus reported reset metadata. Its33 inner assertions pass: startup/selection do not read, account
selection creates no coding attachment, reads do not write the ledger, reset presentation uses the
reported count, and history hides live account values/actions. Each native parent exits normally,
with its original pipes settled and no force. The controlled coding fixture closes once, the App
window/owner close and the owned Relate process exits. All268 source/reference pins remain stable.

Both headless frames visibly say actual account / controlled coding fixture / headless / no model.
Root inspected Claude and Codex frames against the Budget design: windows, unknown session split,
literal reset dates and separate reset inventory are visible. These are not native desktop screenshots.
The helper ran no actual coding session or model prompt. Its private command was:

```powershell
pwsh -NoLogo -NoProfile -File .relate/allowance-app/account-e2e-v1/run-actual.ps1
```

**The whole command failed during private framework teardown.** Its inner result has passed=true,
but the helper hung after writing it and was stopped only after the closed App/owner/Relate state
and owned helper identity were checked. Original child exit-1/enclosing command1 remain preserved;
they are not a successful command result. No production App issue was found. Inner result SHA
A7E2C89466A9ABCF019C9E543F9B555E25D998953B516C7323AAAEEB9B65D25D;
separate stop observation EAC4A3D3A822C37954C7612057EDF89A3AAC72651CF220B56BEBC29127DD7FE9.

## Zero-account cleanup disposition

A separate minimal probe establishes the helper cleanup failure and repair without repeating either
account read. The initial probe failed framework initialization because its diagnostic marker accessed
Dispatcher.UIThread before the headless session initialized; that failed artifact remains intact.
The second probe removes only that premature marker access. Build exits0,0 warnings/errors,1.80s.

```powershell
pwsh -NoLogo -NoProfile -File .relate/allowance-app/headless-cleanup-v2/run.ps1
```

The original synchronous Dispose case reproduces the hang on the headless consumer thread and needs
the bounded owned kill. Both guarded cases (already-closed window and controlled failure before
closure) use awaited DisposeAsync and reach normal exit0, no force, original exit/pipes settled.
The entire probe exits0; three source/binary pins match before/after. Every case makes zero account
and zero model calls. No product source changed. The original actual command's failure is retained.
The same independent correctness and design audits both close with no remaining required findings.
Probe result SHA391801C7DD5247EBE4EA491567A85B9D24BA19F96E6712873E0EA166DD151834.
No additional account run is needed. D15 is accepted for this bounded Windows/headless scope.

Not run: current full solution tests, native/manual desktop UI/CUA, macOS/Linux, a new model prompt,
reset spending or hand-over. Backend freshness, coding-account match and vendor-internal activity
remain unverified. D15 does not complete the budgets/hand-over phase; F9 and B9/F6/D7 follow.

## 3 December native Bitdeer allowance and entered count

The exact `c5f97da` Windows App opened a fresh isolated Git workspace,
the real local Mind host and Relate, and the production Claude owner
with the configured Bitdeer route. The process ran on an isolated Win32
desktop. The probe opened the regular allowance controls and applied one
controlled workspace-only entry of two five-hour resets. It used a
placeholder provider credential. Model starts, account refreshes,
composer actions and reset spending stayed at zero.

| Native view | Observed scope |
|---|---|
| 1440×900, event 0 | The Claude Bitdeer account showed allowance and usable reset as unreported. The workspace entered count was absent. |
| 1440×900, event 1 | The local count appeared under the entered basis, while the Bitdeer allowance still showed unreported. The account percentage meter had no fill. |
| 1440×900, rewind to event 0 | The later count was absent and the entered-balance editor was unavailable. |
| 1100×760, same workspace reopened at event 1 | The stored count and entered basis returned. The account percentage remained unavailable. |

The default-size capture shows the entered timestamp and unknown expiry.
At minimum size the count and section attribution are visible, with the
timestamp and expiry below the fold.

Both native runs closed normally with the same workspace identity and
their Relate processes stopped. A read-only query on a clone of the
closed workspace returned exactly one applied `SettingsChanged` entry
owned by `constellate-reset-balances`. It carried the five-hour count of
two with basis `user-entered`, no coding session, and export status
`not-applicable`. All 614 copied App payload files and both the source
store and its snapshot held their hashes. The original j11 export
remained unchanged.

```powershell
$probe = '.relate/d9-docking-20261203/native-allowance'
dotnet build "$probe/probe/Constellate.NativeAllowanceReview.csproj" -c Release --no-restore -m:1 -nr:false -p:UseSharedCompilation=false
python "$probe/run_allowance.py"
```

The probe DLL SHA-256 is
`5CAD4868F5E02E9BA8A4D70D01AB4A8F7169C345C8D97A454150B905FE73C84B`.
The closed snapshot SHA-256 is
`D5FD306EAE9BC92B204190880909AEFCFF3D99F6810A65ADBE8CBD84DDB52FFA`.
The two native trace hashes are
`C237BE5FFBE8FF00E83DBC9FC93B23DF08644CCD04AA3A5F9024E99210423372`
and `852BE50FCFBEC0DBE8BE5B6D6D68885913F578524E48BE31C4D4904A14D111BD`.
The initial private probe timed out before creating its live store. Its
original receipt remains. The passing harness prepares the owned workspace
before initializing its App lifetime, using a complete packaged App copy.
Receipts are under `.relate/d9-docking-20261203/native-allowance`.

S08 now has current native evidence that the Bitdeer account's unavailable
values are presented separately from a local entered count. Both
independent reviewers accepted this controlled Windows scope. A same-account
numerical allowance, its freshness and reset timing, and actual human
usability retain their own evidence requirements.

## 4 December ordinary Claude account display

The Bitdeer route can run coding sessions while its provider allowance
stays unreported. Constellate has no reported Bitdeer percentage or reset
time on this route. A workspace-entered reset count has its own basis.

The exact `12f3216` Windows App opened a new ordinary Claude workspace
at 1440×900 and scale 1. Before refresh the account chip reported no
allowance. One activation of **Refresh account allowance** called the
normal owned Claude Code 2.1.334 reader. The native report showed two
real windows with observed percentages and literal reset timestamps.
The probe compared the rendered text with the returned values. It also
verified the acquisition timestamp and, with an advanced presentation
clock, confirmed that the UI hides the percentages after five minutes.

The displayed report attributes the figures to the separate default
signed-in Claude account. The match to the coding account and the
provider's freshness remain unverified. Both reported reset timestamps
were visible as source metadata. The usable reset stayed unreported
because the reader has no reset-semantics attestation. The Bitdeer
account and the workspace-entered count retain their separate scopes.

```powershell
$probe = '.relate/d9-ordinary-claude-allowance-20261204'
dotnet build "$probe/probe/Constellate.NativeOrdinaryAllowance.csproj" -c Release -m:1 -nr:false -p:UseSharedCompilation=false
python "$probe/run_probe.py"
```

Both commands exited 0. The refresh used only CLI initialization and
the allowance request. The original CLI exited 0 with both pipes closed.
The App and Relate closed normally. The ledger stayed at fence 0 with
zero canonical coding starts. All 614 staged package files and the pinned
source package, Relate binary and Claude executable kept their hashes.
The native probe used internal control activation on an inactive test
desktop. The capture shows account details and stays in the private
evidence directory alongside the trace. The trace SHA-256 is
`B21F36911F881692E06C3588BA1D4E72F3C5F29CBE522E8FE4ECF56ACFEAC38D`.
Both independent reviewers accepted the native account report and tested
presentation. Coding-account identity, vendor freshness, Bitdeer
allowance and the human walkthrough remain open.

## 4 December provider figures and workspace-entered resets

The account chip, inspector and Presence now identify the unreported
Bitdeer account figures. Bitdeer has no account usage reader on this route,
so the panel omits its refresh control. A local fallback cannot show a
provider acquisition timestamp. Selecting a supported account source still
offers its explicit refresh.

The headless regression saves a weekly reset count of two through the
owned Relate workspace. The Claude card shows **Weekly resets: 2** with
its **Entered by you** label while the Bitdeer figures remain unreported.
An unavailable ordinary account report explicitly names the missing
account usage figures. The known user-entered count and missing account
figures have separate evidence.

The focused regression run on the previous App had two expected failures
and six passes. The updated source passed all 61 Allowance and Presence
checks. Design review found that the defensive Bitdeer fallback could
still show a locally generated acquisition timestamp. The final source
hides those details and passed all 10 focused cases, with unchanged
input hashes and the native Windows Relate 1.0.1 binary. Both independent
reviews accepted the resulting scope.

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --filter 'FullyQualifiedName~AllowanceTests|FullyQualifiedName~PresenceTests' -m:1 -nr:false -p:UseSharedCompilation=false -p:CopilotSkipCliDownload=true -p:CopilotCliBinaryPath=
```

The narrower final filter, result XML and original output are retained
under `.relate/d9-provider-allowance-copy-20261204`. No desktop or model
ran. The earlier native captures keep their exact revision and scope.
The native follow-up below verifies those labels on the current Windows
kit. Bitdeer account figures, coding-account identity, vendor freshness,
usable reset semantics and participant review remain open.

### Current native Windows Bitdeer labels

The full `ddd4231` Windows kit used its normal App launch with a fresh
disposable Git workspace, real local Relate, the installed Claude
executable path and a placeholder Bitdeer credential. Windows Computer
Use checked the native accessibility tree. The chip, account details
and Presence all reported that Bitdeer account usage and resets were
unreported. The account details omitted Refresh and an acquisition time
and identified workspace-entered balances as separate.

The test entered a five-hour reset count of two and activated the focused
Save control with Enter. Workspace confirmed the save with the entered
basis and unknown expiry. Presence reported **5-hour resets: 2** and
**Entered by you** beside the same unreported Bitdeer figures and zero
observed coding starts. A foreground updater covered part of the
window. The test used the unobstructed navigation rail and keyboard and
retained accessibility receipts. The normal window Close control
closed the App and Relate, with App exit 0.

```powershell
pwsh -NoProfile -File .relate/bitdeer-native-current-20261204/Open-NativeFixture.ps1
pwsh -NoProfile -File .relate/bitdeer-native-current-20261204/Verify-ClosedBalance.ps1
```

Both commands exited 0. A read-only query returned one applied,
sessionless `SettingsChanged` at event 1. Its `user-entered` five-hour
count was two, expiry was unreported and export was `not-applicable`.
The closed store stayed byte-identical and all 689 kit files kept their
hashes. The original runner mislabeled the manifest hash as `Source`.
The retained package identity check confirms revision `ddd4231`, the
separate manifest hash and both observed processes exited. The runner
now records revision and manifest hash separately.

Both independent reviewers accepted this controlled native S08 scope.
No Claude session, model, account refresh or composer action ran. The
physical participant walkthrough and any actual Bitdeer account figures
remain open. The private `closed-ledger.json` receipt SHA-256 is
`179C065B6E04C594EE47F26F3D3DFDE994C90D27D2150B50816CF3D2A5C03F2E`.
