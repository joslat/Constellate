# Constellate execution tracker

Started 16 November 2026. Follow [execution-rules.md](execution-rules.md) and
[the build plan](design/build-plan.md). This tracker records evidence and current work; it does
not approve contracts or change product scope.

## Current checkpoint

**H9, D10, F3 and F4 implementation are verified. Active package: C7 source-route qualification.**
The live Copilot phase is still open. F8 explicitly retains the required independent account-display
comparison as blocked; no scope is cut. Later additions have not started. Use the
[dependency map](dependencies.md) and [dashboard](progress.html); one implementation/evidence
package remains active with separate reviews and integration.

- C7 route/readback source candidate e5bf6f6 closes both reviews and is merged at2aadb89.
  Root `dotnet test Constellate.slnx -c Release --no-restore -m:1 --logger "console;verbosity=minimal"`
  original74386 terminates0:11suites1328 passed/0 failed/0 skipped, including585 AHP tests.
  `./demo/replay.ps1 -Verify -Moment Passing` exits0 with21 applied authored events, onlychat1
  stale, the expected passing trace andUiInitializedfalse; exactownedPID35404 is absent.
  Reviewed buildb3caf23 is pushed under standing authority; current
  [CI43953575912](https://github.com/joslat/Constellate/actions/runs/43953575912) is in progress:
  Linux133602128541 andmacOS133602129076 complete success; each decoded log verifies
  11suites1328/0/0 plusfreshness. OriginalWindows133602129015 is still testing;
  overall platform acceptance is pending.
  The completed878d609 platform checkpoint below is historical
  for these new source inputs. Actual route admission, source, full live story andF8 remain open.
- Last completed platform checkpoint878d609, [CI43944704897](https://github.com/joslat/Constellate/actions/runs/43944704897):
  Windows133571133677,macOS133571133151,Linux133571133542 each finish11suites1307/0/0 with
  build/freshness. Local71b092c original80753 has the same total; runtime/test/build inputs match.
  Authored replay11436 verifies21Applied,onlychat1stale,expectedpassingtrace,UIuninitialized and
  exactownedPID61728absent. Memory1 remains scaffold.
- F4 finalff56b2e closes both source reviews after the captured-context shutdown/pane-copy fixes.
  One separately source-reviewed/built private public-App invocation68267 exits0:4actual owned
  empty contexts, pending-to-reported allowance,3displayed windows with original fields verified,
  reset confidencefalse, unchanged public-feed count at two observation points, private labelled
  PNG and original window/owner joins. No explicit generation/prompt/approval/source action ran.
  Native internal inference/account match/backend freshness/session attribution stay unreported.
  Separate scoped process inspection finds0native and0private Relate/bridge processes; this is
  not a native quota-close ACK. [Evidence](reviews/2026-11-16-observed-allowance.md).
- F8 preserves actual supported same-account/window display comparison. It remains blocked:
  connector routes unsupported; existing CLI premium/AI-credit GETs return404 with cause unknown.
  No native UI/computer use is authorized. The App observation alone does not close it.
- C7's original default-routed request returnedHTTP402/QuotaExceeded before MCP/source. Preserve
  five original attempts. This does not prove rejection of every model. The completed bounded
  audit supports one explicitly configured empirical qualification through the existing guards,
  with provider enforcement and account/billing settings unchanged. No alternative entitlement,
  free use or new inference result is claimed.
  [Route audit and current evidence](reviews/2026-11-16-copilot-route-qualification.md).
  The reviewed private helper builds and its pure parser passes4/4. One actual metadata read
  completes with the candidate enabled but ToolCalls unreported; the proposed positive-capability
  prerequisite therefore fails (exit2), with original read/shutdown settled and0 exact-scope native
  processes remaining. The SDK audit confirms that positive optional metadata was our local
  rule; both plan reviews accept a fixed opt-in route with matching reported model readback.
  That bounded implementation passes owner48focused/585full and both frozen-code reviews; Root
  integration passes1328 and authored replay, with fresh platforms pending. No query retry or new
  generation is released. The dashboard retains blocked live-source acceptance separately from this active
  work. Finish the live phase before later additions.
- Actual four-chat/model/human acceptance and saved story remain open. C4 stays deferred/
  superseded. No date, cut order, core requirement or external gate moves. Standing authority is
  recorded in [build-authority.md](build-authority.md).

## Earlier checkpoint notes

The following entries retain historical evidence; the current state above takes precedence.

- Test-only diagnostics c49cb96 merge7152727 passes56 Store tests locally, separately from full986.
  Both reviews accept the helper and optional Windows CI setup; correctness independently passes25
  controlled cases. Actual CDB attachment/capture is unrun locally because the debugger is absent.
  E now adds explicit trusted dotnet-host selection as the prerequisite for App inspection/check integration.
- Readiness review: [independent findings](reviews/2026-11-16-plan-readiness.md); milestone slices and shared ownership recorded in [track-increments.md](track-increments.md).
- Git baseline: f7fff53 established the reviewed contracts/design/scaffold (192 files); local
  binaries/stores/reference paths remain ignored. Owned worktrees exist under .worktrees/ for
  store, mind-host, app and fixture-and-checks, on corresponding track branches.
- Event authority: [reviewed amendment](reviews/2026-11-16-event-authority-amendment.md) adds an
  explicit trusted EventContext argument; network event shape and ten operations remain unchanged.
- CI43835028862 at70d6dee passes580 tests on each of Windows/macOS/Linux on its first attempt,
  0 failures/skips. The docs-only follow-up43836175044 atdc42c68 also passes all11 suites/580
  tests with0 failures/skips on each platform and passes dashboard freshness. An earlier473-test Windows run had one native Relate readback access violation;
  its unchanged-source rerun and10 further focused local attempts passed.
  [The incident remains unresolved](reviews/2026-11-16-relate-native-readback.md), with reviewed
  bounded failure diagnostics integrated. This is observed green execution, not a claimed native fix.
- CI43841570486 at55dd4cf now passes all11 suites/644 tests with0 failures/skips on each of
  Windows/macOS/Linux, including299 AHP cases and the Unix source-path branch. Dashboard freshness
  also passes on all three. Reviewed bounded diagnostics now pass313 AHP tests and are integrated
  with the reviewed38-test exporter correction in the670-test checkpoint. CI43844837156 atfea5ff3
  subsequently passes all11 suites/670 tests with0 failures/skips and dashboard freshness on
  Windows/macOS/Linux. Newer696 CI43847326248 passes all11 suites on macOS/Linux but Windows fails
  one stdio protocol-metadata comparison. The [reviewed correction](reviews/2026-11-16-mcp-connection-metadata.md)
  and [reviewed native observation contract](reviews/2026-11-16-native-observation-contract.md)
  are integrated and pass754 locally. Fresh CI43852609553 atbbe884d passes all11 suites/754 tests
  with0 failures/skips and dashboard freshness on Windows/macOS/Linux. Original truncated Windows
  metadata key remains unknown; new-source protocol regression cases pass. The native Relate incident is separate.
- C original-ticket recovery, deterministic test synchronization and SDK diagnostics are reviewed/integrated.
  Two distinct controlled AHP creations remained uncertain, with no acknowledged ownership,
  binding or cleanup claim. Do not retry/adopt those resources. Two separately owned SDK empty
  sessions did acknowledge creation and confirmed their own cleanup. The second observed exact
  start identity/workspace/producer, absent metadata and no Git root. Independent reviews accepted
  [the narrow binding refinement](reviews/2026-11-16-sdk-binding-replan.md) with explicit presence/conflict
  guards; it is integrated and a third fresh actual SDK probe verifies binding and owned cleanup
  in0.92seconds. The observed metadata/Git/model-provider omissions remain NotReported.
  [Actual private MCP composition](reviews/2026-11-16-sdk-mcp-attachment.md) then passes on another
  fresh owned session: four approved tools,0 ledger events before/after, all owned stop/delete/
  shutdown acknowledgements,0 remaining processes/descriptors,2.67seconds. No prompt, model/tool
  execution, supplied external credential, authentication flow or UI ran. Public offered tools,
  actual coding/file capture and the full live story remain open.
- A separate [status-only existing-login probe](reviews/2026-11-16-sdk-existing-login.md) passed
  in1.51seconds with0 inference attempts and confirmed owned shutdown. It did not create a session
  or prove session authorization, entitlement or tool access. The reviewed
  [initial-assumption strategy](reviews/2026-11-16-live-initial-assumptions.md) uses actual model/MCP
  first proposals and reads; it introduces no bootstrap bypass or controller-created delivery.
- F strict quota-field acquisition42eec0e is reviewed/integrated (59 tests). One actual quota-only
  probe reports Available=true, FieldPresenceVerified=true and three windows; no account identity
  or usable gauge is established. Account continuity, reset semantics, UI and remaining F scope
  remain open. The earlier typed diagnostic values still cannot drive gauges.
- D Timeline/Memory and live feed/composer components are reviewed/integrated (53 App tests).
  E's AgentEval assertions and exact-artifact behavior receipts are also integrated (31 Checks
  tests); the real host/store/fixture loop now verifies both behavior receipts.
  E's [exact-source runner](reviews/2026-11-16-observed-source-runner.md) is reviewed/integrated with26
  fixture tests, inherited-package-import isolation and one shared pure recovery verdict. It cannot
  substitute the canonical fixture for model output; actual model-produced source/receipts remain unrun.
  A subsequent source/API review identified a control prerequisite gap: repeatability alone accepts
  constant/malformed summaries. The [reviewed correction](reviews/2026-11-16-exporter-summary-prerequisites.md)
  is integrated:38 fixture cases verify real empty/reversed-subset probes and actual returned
  strings over independently measured rows. Invalid exporter prerequisites produce no importer
  measurement; actual returned output is retained without substitution.
- User interaction scope: computer use was not requested. Do not initiate desktop/browser UI
  automation or native UI launches. Continue repository work and automated tests; native/manual
  acceptance remains unrun. Keep progress-data.json and progress.html current under rule7.
- Progress refinement: C13 now records the completed four-context no-model auth/exact-six/cleanup
  proof separately from still-open C7 recorder/coding work. The visual plan has63 milestones;
  this evidence-backed split does not declare a whole track complete or change a delivery gate.
- Recorder checkpoint f505828 is pushed. CI43857217241 finishes successfully on Windows/macOS/Linux:
  all11 suites/782 tests pass with0 failures/skips on every platform.
  Jobs: Windows133264463177, macOS133264463234, Linux133264462628. All three dashboard freshness
  checks pass. C phase2b has a bounded source-first assignment; tests alone do not establish
  actual model compatibility.
- Execution/startup checkpoint73d8ec7 now passes CI43866542530 on all three platforms: each
  decoded log contains11 suites,861 passed/0 failed/0 skipped and dashboard freshness success.
  Jobs: macOS133296432869, Windows133296433354, Linux133296433450. This is source/platform evidence,
  separate from the actual Windows startup and denied first send. Newer actor checkpoint e3e517f
  CI43869560195 passes879 tests on macOS/Linux, but Windows has878 passes/1 failure: the native
  Relate readback access violation recurs after five output rows. All freshness checks pass.
  [The incident report](reviews/2026-11-16-relate-native-readback.md) preserves the nonzero exit;
  fresh focused/default-telemetry and telemetry-off probes pass without establishing a cause/fix.
  Subsequent e7cd682 CI43874615005 now completes successfully: each Windows133324289840,
  macOS133324289909 and Linux133324289802 log contains11 suites,939 passed/0 failed/0 skipped
  and a passing freshness check. This is current platform evidence, not a native Relate fix.

### Earlier checkpoints2a5c628 and5c194b4

The reviewed SDK candidate is integrated. `dotnet test Constellate.slnx -c Release` exits0:
442 passed,0 failed,0 skipped; AHP113 replaces84 and all other suite counts remain unchanged.
One actual headless empty SDK session was created with a matching acknowledgement. Strict binding
observation failed with InvalidDataException. Its own local attachment was disposed, deletion was
acknowledged, shutdown returned and uncertainty stayed false (1.06seconds). No prompt, tool,
credential/authentication flow, existing session or UI action ran. Actual binding remains open;
measure sanitized metadata/start/context predicates before changing that strict boundary.

CI43826855444 at384a870 completed: Windows passes413 tests, macOS and Linux fail malformed
explicit-create-error recovery assertions; the owner is diagnosing a deterministic repair.
The dashboard generator/freshness step passed on all three platforms. The older281-test
three-platform checkpoint remains historical; do not label the latest code all-platform green.

The reviewed fixture repair37907ab is integrated in5c194b4. Correctness reviewer
contract_tool_review and independent root design review accepted actual correlated-task settlement
instead of a reader-ordering barrier; production code and strict rejection/cleanup assertions are
unchanged. A controlled held completion reproduced1failure before the fix;9focused cases and114
recorder tests pass. Root's full solution run now passes443 tests. Remote CI43827946909 at09160db
also completed successfully on Windows/macOS/Linux: each log contains all11 suites,443 passed,
0 failed,0 skipped; the dashboard freshness step passed on all three platforms.
`./demo/replay.ps1 -Verify -Moment Passing` also exits0:21 authored/applied events, only chat1 stale,
correct passing-check path to the sentence, UiInitialized=false. Its owned PID65564 is absent after exit.

## Evidence already available

The [build-start report](build-start-report.md) and [full command output](build-start-command-output.md)
record the 15 November run. These are historical results, not checks rerun on 16 November.

| Check | Last recorded result |
|---|---|
| Relate 1.0.1 Windows download | SHA-256 verified before execution |
| Neo4j.Driver 6.3.0 against Relate | Six expected numbered results |
| AgentMemory 2.3.1 against Relate | 13 steps passed, 0 failed |
| Solution build | 0 warnings, 0 errors |
| Scaffold tests | 10 passed, 0 failed, 1 intentionally skipped replay proof |
| Authored fixture audit | 21 typed events; all 23 seed identities; seed timestamp anchors |

## Track state and dependencies

| Track | State | Prerequisite | Acceptance evidence required |
|---|---|---|---|
| A Store | Reviewed/integrated;64 tests; actual Windows CDB attachment observed | Current integrated platform verification; later live configuration | Live persistence/recovery and later shared-store integrations |
| B Mind host | Reviewed/integrated;84 Host+6 Mind tests; scoped bridge and response-built evidence | Actual model tool use and recorder/startup composition | Real chats using the four tools; composer remains human-only |
| C Recorder | Integrated564 AHP+4 helper tests; fixed diagnostics identify actual QuotaExceeded/HTTP402 before MCP/source | Changed quota availability, actual source tools and file capture | Real Copilot events within a second, with calls/stops and exact file identities |
| D App | D10/F4 implementation verified; App297, all-platform1307/replay and actual allowance observation | F8 independent display agreement; actual model/human interaction and later app scope | Actual live interaction, remaining views and native/manual acceptance |
| E Fixture/checks | Reviewed repair; Fixture61+Checks31 pass in accepted1257/0/0 backend gate | Actual session-produced source after supported usable availability | Actual live R1 failure and R2 pass, both reaching the store |
| F Budget/hand-over | F3/F4 implementation and actual App acquisition verified; current all3platform1307 | F8 independent display comparison blocked; later hand-over additions | Copilot gauge agrees with source; hand-over session reads the mind |
| G Memory | Not started | Gate 2 and earlier ordered additions | Search returns the user's rule-stating turn on the same Relate store |
| H Demo/submission | Initial one-command authored replay integrated/tested | Live recording; freeze for final packaging | New-user run, inspectable snapshot, platform builds and submission artifacts |

## Review and integration ledger

Implementation reviews now include the [fixture increment](reviews/2026-11-16-fixture-increment.md)
and [store increment](reviews/2026-11-16-store-increment.md); acceptance remains bounded to verified
slices and integration dependencies. See also [host](reviews/2026-11-16-host-increment.md) and
[recorder feasibility](reviews/2026-11-16-recorder-feasibility.md). The [contract-package review](reviews/2026-11-16-contract-package.md)
records two independent analyses, combined-proposal findings, fixes and re-review. Its final identity
conditions are included in the package; the user subsequently approved it and delegated future build decisions.
For each track record the implementation revision,
correctness reviewer and report, design reviewer and report, fixes, re-review, commands/output,
integration revision, acceptance outcome and remaining risks. Use docs/reviews/ for detailed reports.

The phase-sequencing correction and current-state documentation were independently reviewed
by contract_tool_review (correctness) and lifecycle_design_review (design). Both close with no
required findings after stale current-task cards and historical live labels are corrected.
Review scope is rules, current tracker, dashboard data, deferred UI brief and final-check/platform
reports. Reviews are source-only. Root's dashboard Stamp/Check and git diff --check pass; no new
solution test or native/model/UI execution is claimed for this documentation correction.

## Next actions

1. Audit C7 standard-route qualification and propose a concrete bounded experiment before any
   new inference; retain provider enforcement and all original evidence.
2. Obtain F8 supported independent display evidence when available; do not fabricate account match.
3. Finish actual source/four-chat/user/check evidence and saved run. Later additions wait for the
   live gate or explicit fixed-gate cuts.

All eight track briefs now exist, including [C](tracks/C-recorder.md),
[F](tracks/F-budget-and-handover.md), [G](tracks/G-memory.md) and
[H](tracks/H-demo-and-submission.md). They were added as documentation-only work and checked for
required sections, links, verification targets and whitespace. Implementation has now begun.
Use [track-increments.md](track-increments.md) to keep each gate's scope separate from whole-track completion.

Under the user's delegated replanning authority, reviewed increments are being merged as their
dependencies become ready during the first delivery session, rather than waiting for one large
daily merge. This enables real host/store/fixture checks early. Owned worktrees remain isolated;
the end-of-session integration close still requires replay and the README update. External gates
and cut order have not moved.

The user answered "Approve P1-P9 and proceed" and then explicitly authorized sensible autonomous
decisions, contract amendments and track/task replanning. Do not reopen that approval gate.

## Historical contract-gate blocking audit — resolved

This audit describes the earlier missing approval. It was resolved on 16 November by the user's
explicit package approval and standing build delegation. It is historical evidence, not a current
blocker. The goal objective has been amended and native goal readback reports active.

The same missing approval has been confirmed across three consecutive goal turns:

1. Goal activation: the nine-rule process, eight briefs, reviewed P1-P9 package and milestone
   ownership were prepared; the concrete package was presented for approval.
2. First continuation: a read-only baseline inventory established the commit/worktree prerequisite;
   the same approval remained absent. This was useful preparation, not permission to implement.
3. Second continuation: the package still states proposed/not approved, the tracker still requires
   an explicit answer, and all three review/preparation agents are authoritatively completed.

The previous turn made progress through baseline evidence. This turn revalidated the same genuine
blocker. There is no active process to wait on and no remaining required preparation that can
authorize protected changes. Track implementation remains prohibited by AGENTS.md rules 1 and 12
and execution rule 1. The persistent goal is being marked blocked, not complete or paused, to end
repeated automatic status continuations. The next input needed is the user's approval of P1-P9 or
specified changes to that package; retain the full delivery objective when work resumes.

Revalidation ran a read-only PowerShell inspection of the proposal header, approval requirements,
execution tracker and Git status. It confirmed proposed/not approved and unstarted implementation.
The collaboration inventory confirmed all review agents completed. No build, test, protected-file
edit, Git mutation or implementation track ran in this audit.

## Historical contract-application verification

Current applied-contract verification: dotnet test of Contracts reports 54 passed; the complete
solution build reports 0 warnings/errors; solution tests report 63 passed and one intentionally
skipped real-store replay proof. The schema was applied to an isolated Relate store; source and
sequence uniqueness reject duplicates and reapplying the schema preserves version99/lastSeq17.
The schema script does not itself enforce runtime version refusal; A must implement that guard.
The authored fixture has 21 deterministic SourceIds and a bound Decision.key on its proposal gate;
the domain seed remains byte-for-byte unchanged. Full command/review evidence is being recorded.
No completed implementation track or actual graph replay is claimed at this checkpoint.

## Historical integrated verification (49917e9)

On49917e9, dotnet test Constellate.slnx -c Release exited0:193 passed,0 failed,0 skipped.
This includes the actual scripted HTTP/MCP/Relate/fixture loop and the now-enabled exact seed
replay proof. Four passes remain scaffold tests for unimplemented/unintegrated features; see
[integration evidence](reviews/2026-11-16-recorded-loop-integration.md) for the full breakdown.
D's app increment is still being corrected/reviewed in its worktree. Gate1 is not yet declared
complete, and native app/store composition, live harness and cross-platform execution remain.
