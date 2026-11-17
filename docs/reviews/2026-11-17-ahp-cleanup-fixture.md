# Controlled recorder cleanup fixture budget

Original CI44007974186 attempt1 at `68b6722921b3b081856760d74caf953f88c1e43a` is terminal:
Windows/macOS each pass all11suites/1,498tests; Linux has1,497passed/1failed/0skipped.
The only failure is the `catalogue-provider` row of
AgentHostTestSessionLauncherTests.UnprovenOrNonemptyChatCannotBecomeABindingButOnlyItsOwnedSessionIsCleanedUp.

Its620ms case ends with TaskCanceledException in CloseOwnedCoreAsync's original response wait.
The fixture configures500ms ShutdownTimeout, with2s creation/operation and10s outer budget.
The source identifies the bounded wait that expired; the underlying scheduling cause remains
unconfirmed. No unchanged CI rerun or local failure reproduction is claimed.

## Bounded test-only correction

Owner clean-fast-forwards the Recorder worktree to reviewed Main1da37fa, then freezes
`e3202b73886c7c22142ea0cefe001cec1cb5d6c4`. Only this18-row refusal/acknowledged-cleanup theory
uses an explicit2s shutdown budget. Shared500ms defaults, explicit75ms uncertainty tests, outer
10s budget, exact refusal/owned-dispose/IsClosed and original-task joins remain unchanged.
Production code and its deadlines are unchanged.

Exactly two paths change: AgentHostTestSessionLauncherTests.cs and CreationRecovery.md.
Correctness reviewer `contract_event_review` and design reviewer `lifecycle_design_review`
independently close scope/hash/whitespace and test semantics with no required findings. Neither
authors this correction, runs tests or edits files during review.

Owner runs affected launcher52/0/0 and full Recorder585/0/0 once, exit0, with durable TRX/log/
exit files in the worktree's ignored `.relate/ci-shutdown-44007974186`. Full TRX duration is
63.5662seconds. This proves local behavior under the changed test budget, not the original CI cause.

Root cherry-picks the two-file patch as `ab1a3f5e41275c93b2d1e220d11f4ff7364bf748` and runs:

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~AgentHostTestSessionLauncherTests --logger "console;verbosity=minimal"
```

Main check terminates exit0:52passed/0failed/0skipped,634ms (direct63d7dc). Corrected-source
platform CI remains next. No actual SDK/auth/model, UI, reference-project or unchanged provider
probe occurs. The previous Linux failure and its original job133787783901 remain preserved.

Corrected-source run44013107870 attempt1 at74bffed is now live on all three platforms. This is a
new reviewed build containing source/A4 code and the test-only change, not a rerun of the old
failure. Windows133804540633/macOS133804540627/Linux133804540360 are retained; platform acceptance
remains pending. See [the integrated source/export run](2026-11-17-export-integrity.md).

All original44013107870 jobs subsequently end success. Each platform passes all11suites/1,509
tests with0failures/skips, including the full585 Recorder cases and build/freshness. This closes
corrected-source platform verification. It does not establish the scheduling cause of the
original500ms failure or prove that every timing issue is eliminated.
