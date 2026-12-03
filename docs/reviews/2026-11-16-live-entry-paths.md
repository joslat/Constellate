# Public live and headless startup entry paths

The interactive pre-ready dispatcher rule was amended on 3 December.
The opening shell can initialize Avalonia while the workspace is being
verified. The ready desktop callback, reader and composer still require
an already verified owner. Headless paths keep the original rule.
[Current opening-shell evidence](2026-12-03-d9-interaction-rating.md#interactive-startup-window)

Status: both final code reviews close; cabb8a0 is integrated in db0cbb1. Combined912 solution tests
pass, and the actual public headless command verifies startup/close. Native UI acceptance remains
unrun; no worker SDK/auth/model/UI launch occurred.

Exactly seven App-owned paths: App.axaml.cs, new AppLaunchOptions.cs and
LiveStartupVerification.cs, LiveWorkspaceSession.cs, Program.cs, new LiveLaunchTests.cs and
LiveWorkspaceTests.cs. Explicit --live/--verify-live-startup preserve default replay/--verify-replay;
mixed/repeated/unknown live flags reject before owners. Live modes require absolute --dotnet,
optional --live-root and existing pinned --relate-binary. No model, approval, words or generic SDK
flag is introduced. The internal borrowed Ledger seam reuses MainWindow's exact composer behavior.

Initial18 launch and86 full App tests pass after the headless verifier learns to reject known
uncertain close facts even when Dispose returns. A global Application.Current assertion race is
isolated from parallel headless fixtures. Initial missing APIs fail compilation; that is not a
claimed runtime reproduction or native launch.

Correctness additionally requires desktop --live to share the cleanup verdict and cancellation
lifetime. Two runtime regressions reproduce wrong exit0 for uncertain close/cancelled startup.
The repair uses one CloseConfirmed predicate and retains Ctrl+C from before either live Open
through whole-owner close. Startup cancellation prevents UI callback/Dispatcher initialization;
only a ready window's callback posts Close. Program stays on its STA thread and drains the whole
owner away from the stopped dispatcher. The window closes only its borrowed reader. Known cleanup
failure wins with exit1; confirmed cancellation returns130.

Final focused24 and full App92 tests pass,0 failures/skips, exit0 (full20seconds). Scope/hash and
whitespace guards pass. Correctness independently passes24,0 failures/skips, exit0,10seconds,
polling original73326 to terminal. Both final correctness/design source rechecks close with no
remaining material findings; design's final disposition supersedes its pre-repair closure. No
source/test changes after freeze; exact seven files committed cabb8a072465a912cbc60610855a5c1aa413edec.

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~LiveLaunchTests --logger "console;verbosity=minimal"
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"
```

Headless entry reports only fixed actual pre-close readiness, post-close facts, unknown partial
cleanup/tail and branch actions. It initializes no UI, sends no model task, starts no reader and
accepts no approval sentence. Actual public-command compatibility follows combined verification;
native desktop/manual interaction remains unrun under the user's no-computer-use constraint.

## Integrated public-command verification

Original14792 solution-test handle completes successfully:912 passed/0 failed/0 skipped across
11 suites, including458 AHP and92 App. Recorded replay still exits0 with21 authored events,
only chat1 stale, one passing provenance row, UI uninitialized and its owned child absent.

Coordinator runs the actual checked-in public entry path on new private state:

```powershell
dotnet run --project src/Constellate.App -c Release --no-build -- --verify-live-startup --dotnet 'C:\Program Files\dotnet\dotnet.exe' --relate-binary 'C:\git\joslat\Constellate\tools\relate\bin\relate-windows-amd64.exe' --live-root 'C:\git\joslat\Constellate\.relate\public-live-startup'
```

Exit0, Outcome=verified. Four actual SDK contexts prepare with48 committed observations and0 pending
receipts. After retained close:52 committed observations, no uncertainty/overflow/unavailability,
runtime shutdown returns and accepted recording drains/confirms. Ready changes true to false;
DisposalReturned=true. UiInitialized=false, ModelExecuted=false; no reader/model/approval sentence
is sent by this branch. Scoped read-only checks confirm0 remaining owned processes/descriptors.
This proves the headless entry path on this Windows setup, not native UI/manual or live-story success.
