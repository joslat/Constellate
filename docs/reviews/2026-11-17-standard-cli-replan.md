# Standard-model CLI replan review

17 November 2026. The user's new direction reopens meaningful work in the current live phase:
Actions is exhausted this month, GLM is in VS Code chat, and ordinary Claude Code/Codex models
should be used for testing. No GLM configuration or account change is required for this package.

## Reviewed scope and disposition

The frozen [brief](../tracks/C-standard-cli-qualification.md) SHA-256 is
`CC26CC3E63A5E9252532EAB9E85B8DF5C9238AAA38547390EB8741CAE1AD2609`.

- Independent correctness review by stable_reopen_store_correctness: one Medium required
  clarification. The initial C15 wording said only "After C14" and left B7's prerequisite
  implicit. The final brief explicitly makes C14 an isolated transport qualification and
  requires both C14 and B7 acceptance before C15 implementation or active preparation. The
  reviewer re-read the exact final hash and closed the finding with no required items remaining.
- Independent design/privacy review by lifecycle_design_review: no required findings, confirmed
  again at the final hash. A small owned CLI adapter reusing Host/Relate/stdio contracts is
  cohesive; porting the Copilot HTTP gate or adding a BYOK framework is unnecessary. Two small
  qualifications are distinct from complete second-harness integration. All eight loop steps,
  the control, exact human approval, checks, provenance and dates remain required.

Both reviews are read-only source/plan assessments. Reviewers ran no builds, tests, model calls,
UI or reference-project actions. Final implementation and actual qualification require their
own frozen source reviews and runtime evidence.

## Actual installation/login checks

Normal-owner command invocations:

```powershell
& C:/Users/josla/AppData/Roaming/npm/claude.cmd --version
& codex --version
& C:/Users/josla/AppData/Roaming/npm/claude.cmd auth status --json
& codex login status
```

Observed output: Claude Code 2.1.326; Codex CLI 0.160.0. Sanitized status projections report
Claude loggedIn=true/authMethod=claude.ai/apiProvider=firstParty, and Codex loggedIn=true/
authMethod=ChatGPT. All four commands exit 0. Auth output is captured in memory and projected
only to those fields; no account identity, token, key or raw login output is retained here.
Installed help verifies print/JSON/model/MCP controls and Codex JSON/ephemeral/config flags.
Global Codex model is GPT-6.1 Sol with xhigh effort; the test will override effort per process.
No global setting is changed. Login status does not establish inference admission or tool use.

## Verification policy and next work

Actions minutes and model quota are independent dependencies. Required Windows/local checks
continue without Actions; macOS/Linux acceptance needs actual matching-source execution on
those systems or available runners. Replacing the runner provider neither resolves the earlier
Windows displaced-ACL refusal nor supplies missing platform results. B7 remains open.

C14 implements and reviews two small actual Mind-read probes using normal models and fresh
owned sessions. C15 source/full-story work waits for both C14 and B7. Copilot capture C7 and its
gauge comparison F8 move out of the first-Claude live gate, while their original requirements,
failed observations and later acceptance remain tracked. No later feature is marked shipped.

Root prepares the clean recorder worktree on track/standard-cli-qualification at 7acac7a,
preserving the prior recorder branch. The bounded author owns Hooks and its tests. No actual
model request, solution rerun, native/manual UI, global provider/login change or hosted CI rerun
has occurred for this replan. Current Main code evidence remains local Windows 1,689/0/0 at
d0e23a0. New implementation results will be recorded separately; they cannot inherit that count.

## Planning and dashboard wiring review

Independent correctness review of the authoritative planning changes finds no required issues:
C14 alone is active with passed prerequisites, C15 retains C14/B7, the first story uses C15,
C7 feeds later C12, F8 remains the Copilot account-match claim, and all whole-track flags remain
false. The task graph has 71 unique IDs with no missing predecessors or direct cycles.

Design review identifies two required consistency corrections outside the frozen brief:
the template still labelled the live phase "Live Copilot", and the tracker's current bottom
table/Next actions still prioritized Actions restoration and C7. Root changes the single phase
label to "First live harness", updates C/E prerequisites and current B/D evidence counts, and
replaces those next actions with C14, B7 evidence/disposition and C15 only after both pass.
These edits change no acceptance outcome. The original historical failures remain intact.

Both reviewers confirm final wiring closure after those corrections, with no remaining required
findings. Root runs `./tools/progress/Update-Progress.ps1 -Stamp` followed by `-Check`; output is
"8 tracks, 71 milestones, 1689 recorded passing tests". `git diff --check` exits 0. Those checks
verify the planning snapshot and whitespace, not model availability or new implementation.

## C14 implementation evidence in progress

The first normal-owner targeted attempt v1 exits 1 during compilation, before discovery or test
execution. Production Hooks builds; the test helper needs transport-disposal, xUnit async-Throws
overload and xUnit2012 assertion corrections. This is not a failing behavioral test or a new
passing count. The author retains source hashes, log and exit under the recorder worktree's
`tests/Constellate.Recorder.Hooks.Tests/obj/standard-cli-verification/v1`. No model call occurs.
The owner is correcting the test-only compile issues before a new uniquely retained attempt.

Original v2 session 65458 subsequently terminates exit 0 in Debug. Exact focused command from
the recorder worktree (results are scoped to that worktree):

```powershell
dotnet test tests/Constellate.Recorder.Hooks.Tests/Constellate.Recorder.Hooks.Tests.csproj --no-restore --filter FullyQualifiedName~StandardCli --logger "trx;LogFileName=standard-cli-v2.trx" --results-directory tests/Constellate.Recorder.Hooks.Tests/obj/standard-cli-verification/v2 --blame-hang-timeout 2m
```

Output: 33 passed, 0 failed, 0 skipped, exit 0. Root independently reads the unique TRX: 33
executed/individual outcomes, all Passed, no notExecuted; saved exit is 0 and all seven before/
after manifest entries match byte-for-byte. No worker handle remains live. This is focused
Debug evidence, not Release, Main integration or an actual model request. The original v1
compile errors remain recorded. The small opt-in actual/bridge helper is next, followed by
full Hooks Release and independent frozen source/helper reviews before any model call.

Original full Hooks Release v3 session 80178 then terminates exit 0 with 45/0/0, including the
four existing helper tests and 41 C14 cases. Exact command from the recorder worktree:

```powershell
dotnet test tests/Constellate.Recorder.Hooks.Tests/Constellate.Recorder.Hooks.Tests.csproj --configuration Release --no-restore --logger "trx;LogFileName=standard-cli-v3-release.trx" --results-directory tests/Constellate.Recorder.Hooks.Tests/obj/standard-cli-verification/v3-release --blame-hang-timeout 2m --blame-hang-dump-type none
```

Root independently verifies 45 individual Passed outcomes, zero notExecuted, saved exit 0 and
all nine before/after source hashes equal. This includes real pinned Relate/Host transport and
positive bridge-wrapper cleanup tests, not actual model inference. Source copies and original
logs/TRX/exit remain retained. No v3 handle remains live; its source is preserved before fixes.

Independent source review identifies three required Medium lifecycle findings before any actual
call. M1: awaiting the observed-start callback directly does not bound a noncooperative callback;
retain its original task and bound observation separately. M2: bounded exit/stream waits do not
settle their original tasks, while disposal only joined the finished result; retain and finally
join original I/O/exit work, including Git setup and the helper's exact observed bridge. M3: starting disposal cancellation before
publishing its task permits reentrant cancellation callbacks to create a second disposal owner;
publish the one task first and invoke cancellation outside the lock. Controlled regressions and
re-review are required. The owner is correcting these findings. Bounded caller observation and
actual final settlement remain separate claims; forced cancellation of an arbitrary callback is
not promised. The 45-test result is scoped to the retained pre-fix source, not the pending repair.
