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
