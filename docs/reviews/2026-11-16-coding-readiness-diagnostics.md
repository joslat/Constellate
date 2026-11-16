# C readiness diagnostics: bounded observation, no capability changes

Author contract_event_review froze four C-owned paths based on a083416: new
CodingReadinessDiagnostics.cs, CodingToolOffer.cs, CopilotCodingRun.cs and CopilotCodingRunTests.cs.
Independent correctness contract_tool_review and design lifecycle_design_review accepted the
final source with no remaining required findings. Both inspected source/tests and whitespace;
neither executed native SDK/model/UI actions or independently reran the owner's tests.

This follows the [partial actual preflight](2026-11-16-four-context-preflight.md). The earlier
run's failure stage and per-context cleanup were unknown; a shared runtime shutdown did not
prove session deletion. The new observational getter retains fixed readiness stages/outcomes,
metadata reported-versus-empty counts and bounded known-tool checks. It also returns the existing
safe per-owner session/bridge acknowledgement DTOs after disposal. No raw native tool name,
alias, path, endpoint, error, token or SDK object is exposed. These are historical facts;
they cannot prepare a context, enable inference or alter filtering/cleanup behavior.

## Review finding and fix

The initial UniqueKnownModelNames label also required exactly six known rows. Five distinct valid
names therefore reported false because of cardinality. The design reviewer required a literal
label: SixUniqueValidKnownModelNames. The owner renamed the scalar without changing selection
logic and added a five-versus-six/serialized-label regression, demonstrated1 failed before the
correction and green afterwards. Both reviewers rechecked it. No other required findings remained.

## Verification and limits

Owner command:

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"
git diff --check
```

Final full result:313 passed/0 failed/0 skipped, exit0,14seconds. The final affected diagnostic
matrix passes19/19; initial unsupported requirements ran10 failed before implementation. Tests
cover failure stages, absent/empty metadata, malicious-string serialization, completed-task
cancellation and historical success with current Prepared=false after disposal. A deletion-failure
case proves runtime ShutdownReturned=true can coexist with per-context Deleted=false, uncertainty
and a retained descriptor. That cleanup policy is unchanged. Scope/whitespace checks pass.

Integrated9f299be in18355e9. Combined verification on f045a55 after the reviewed E correction:
`dotnet test Constellate.slnx -c Release --no-restore --verbosity quiet` exits0 with670 passed,
0 failed/0 skipped across all11 suites, including313 AHP and38 fixture cases. The updated ignored
preflight builds with0 warnings/errors. A [fresh diagnostic run](2026-11-16-four-context-preflight.md)
then verifies private bridge start/catalogue/stop and reports InitialMetadata present with0 rows.
All four session deletions are unconfirmed, independently of successful shared runtime shutdown.
This establishes the failure stage, not its filtering or deletion root cause. New CI and actual
coding remain unrun. Any narrow discovery/state-directory correction requires its own evidence
and reviews; these diagnostics alone supply neither a capability nor cleanup acknowledgement.
