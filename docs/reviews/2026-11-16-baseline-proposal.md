# Baseline proposal stage

Status: eleven-path App increment822483ac6bca89ceb6cb6219184b77efbb246a1d accepted by both
independent reviews and integrated as bdf7350. Combined verification follows the separate CI repair.

The fixed ProposeBaselineRevisionOnceAsync API takes no prompt, role, check ID, rule sentence or
approval. It requires a confirmed measured failed baseline and untouched original Proposer,
reconciles exact canonical check/artifact/receipt, original hashes and heads, then binds C's
expected check/artifact before the single original attempt. Fixed system instructions request
the allowed rule/evidence/source reads and one supported proposal without supplying a correction.

Acceptance joins new bounded authenticated B ResponseBuilt facts, C's strict completed native
evidence-before-proposal fact and exactly one canonical candidate with original-session issuance,
exact support and owned-delete acknowledgement. Sources/control/heads are checked again; the
pure projection and existing composer select that candidate and stop at AwaitingHumanReview.
No words, Interaction, approval, fixer or additional check are created. Retained task and close
drain preserve uncertainty without adopting or resending a candidate. Source consumption, client
receipt, model understanding/causal use and durable read proof remain explicitly not reported.

Initial baseline-admission and original-task retention requirements reproduce runtime failures.
A further missing-owned-close-receipt case incorrectly reaches human review, then the owner
requires its exact applied close after the proposal. Focused final verification passes41/0/0,
exit0,31.53seconds; full App passes171/0/0,exit0,42.78seconds. Full original88747 terminates
and covers the final receipt-envelope guard added after focused original84543. Negative MCP
tests assert that their intended setup ran so host refusal cannot masquerade as audit rejection.

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~BaselineProposalTests --logger "console;verbosity=normal"
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --logger "console;verbosity=normal"
```

Exactly eleven App paths freeze with clean tree and index/whitespace guards. Existing baseline/
recovery/startup tests receive only required internal interface members; no separate CI fixture
repair is mixed in. The existing two Windows CI cases pass in this full run, which does not
establish their CI cause or a fix. Source-only CI triage continues independently.

No actual SDK/auth/model, model-generated source, native UI or reference execution runs. The
full App command includes the existing deliberately fixed-source E integration. Actual native
structured-result compatibility and the complete Copilot/human/fixer story remain unverified.

Both final reviewers close with no material findings after verifying the fixed eleven-path scope,
clean tree and whitespace. Correctness independently runs:

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-build --no-restore --filter "FullyQualifiedName~BaselineProposalTests" --logger "console;verbosity=minimal"
```

41 passed/0 failed/0 skipped, exit0,30seconds; original4754 terminal. Design performs source/
whitespace checks only. Both distinguish queued composer selection from a UI-render guarantee,
preserve concurrent actual human words without adopting an invalidated candidate, and confirm
no new approval/capability or framework. The owner now separately repairs the existing test
fixture lifetime/diagnostics; it cannot change this accepted Git object. Root integrates only
822483ac as bdf7350 while that later test-only slice remains unaccepted in the track worktree.
