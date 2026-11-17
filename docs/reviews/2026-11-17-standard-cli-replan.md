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

Corrected full Release v4 original 51123 is terminal exit 0: 48 passed, 0 failed, 0 skipped.
It uses the same full command as v3, with unique `standard-cli-v4-release.trx` and
`obj/standard-cli-verification/v4-release` results. Root independently confirms all 48 individual
Passed outcomes, saved exit 0 and nine identical pre/post hashes. The three added regressions
cover async and synchronous noncooperative startup callbacks plus reentrant disposal. Original
operations remain owned through final settlement; no hard-wall claim replaces their completion.

Both independent source/helper reviewers re-read the corrected hashes and close all required
findings. The frozen clean candidate is e5c72bff31fd9d5f084d775b9264e0e63282a885, exactly nine
owned paths. All eight executable/config paths still match v4; only the component evidence note
changed afterward. Root verifies all nine final hashes against `final.sha256.json` and the clean
worktree. Production launch/parser/process and opt-in helper hashes match both review scopes.
The runtime slot is released. Root may now run one separately labelled actual qualification per
harness, sequentially, using the existing first-party logins. No actual result is claimed here.

## First actual Claude qualification: startup metadata refusal

Root invokes the frozen Release helper once from the recorder worktree:

```powershell
dotnet tests/Constellate.Recorder.Hooks.Tests/bin/Release/net10.0/Constellate.Recorder.Hooks.Tests.dll --qualify-standard-cli --allow-actual-model claude C:/Users/josla/AppData/Roaming/npm/node_modules/@anthropic-ai/claude-code/bin/claude.exe
```

The original is terminal exit 1 after 4.5 seconds. Fixed console output reports InvalidProtocol,
correlated=False, bridgeClosed=False, qualified=False. Private attempt root is
`obj/actual-standard-cli/qualification-1f2e325cb86347528895e0fe77a6e25d` in Hooks.Tests. Root reads
only structural fields: stdout contains one system/init, reported model claude-sonnet-5-5,
sole tool read_decision and connected constellate MCP. Stderr is empty. The plugins array has
four entries (agents-md, telemetry, privacy and plugin-authoring integration plugins), which
violates this candidate's empty-plugin startup gate. The unchanged request is not retried.

Canonical snapshots go from two to three events, with zero ToolReturned: only the positively
observed CLI start was added. There is no actual Mind read, receipt or account/quota verdict.
Do not infer whether model inference started from initialization metadata. Exact bridge exit
is joined by the reviewed helper even though normal disposal/ACK is unconfirmed; no successful
qualification is claimed. The author audits installed configuration read-only to distinguish
required managed/injected controls from unrelated user plugins before recommending a scoped
compatibility correction. No managed control is disabled or bypassed. The separate planned
Codex probe can use the same frozen candidate after this original is terminal.

## First actual Codex qualification and scoped compatibility decisions

The separately planned original Codex probe uses the same frozen helper and existing native
Codex 0.160.0, invoked once with `--qualify-standard-cli --allow-actual-model codex` and the
installed npm native executable. It terminates exit 1 after 2.4 seconds: StartUnavailable,
correlated=False, bridgeClosed=False, qualified=False. Its private root is
`obj/actual-standard-cli/qualification-a29eef9a35d84a40bedf45d1a7ad37e2` in Hooks.Tests.
Stdout is empty; private stderr identifies a local TOML/config rejection: built-in provider
IDs, including openai, cannot be overridden. The candidate's two retry overrides caused that
rejection. Canonical before2/after3 again contains zero ToolReturned. No inference/auth/quota
outcome is inferred. The unchanged request is not retried.

Read-only Claude audit identifies the four reported plugin tuples as exact native
`name`, `path=builtin`, `source=<same-name>@builtin` records. The unrelated enabled user plugin
is absent. Current [Claude settings documentation](https://code.claude.com/docs/en/settings-reference#disableallhooks)
and [built-in mods documentation](https://code.claude.com/docs/en/plugins/mods/overview#mods-built-into-claude-code)
explain that built-in features persist when ordinary hooks are disabled. Three names are listed
publicly; privacy's purpose/mandatory status remains unproven beyond native bundled provenance.
The installed native executable SHA-256 is
44E85AC6D3E36B924A0D631D3F69C13A6907491115D71E97C8EB6160C82B2AED.

The [official OpenAI configuration reference](https://learn.chatgpt.com/docs/config-file/config-reference)
confirms that built-in provider IDs cannot be overridden. The amended brief therefore permits
only those four exact bundled metadata tuples, keeps all other startup/tool/correlation gates,
and removes only the invalid Codex provider overrides. Preserve normal saved authentication;
do not invent a replacement provider. No controller retry/fallback is added, and vendor-native
provider rounds remain unknown/default. Both compatibility corrections require tests and
independent source review before any changed-source actual invocation.

The compatibility amendment closes independent correctness/design plan review at brief SHA
8C1905C493468EE7A0608DED55D07BA87D46A3C1680DA6CE8AE7E0F9503D0F23. Corrected source is frozen in
clean child commit 4aea8c33afe26f17717f59c271d914f33e35fdeb. Only six owned paths change; the
reviewed lifecycle owner and actual helper executable behavior are unchanged. Both independent
source reviewers close without required findings at launch D72717C8 and parser 5D30EB4C.

Full Hooks Release v5 original 48815 is terminal exit 0: 61/0/0. It uses the same full command as
v3/v4, with unique `standard-cli-v5-compatibility-release.trx` and
`obj/standard-cli-verification/v5-compatibility-release` results. Root independently confirms
61 individual Passed, zero notExecuted, saved exit0 and all nine pre/post hashes equal. Thirteen
new metadata cases and the default-provider/auth-routing assertions pass. Only the component
note changes afterward; all nine final hashes verify against the clean worktree. No worker
runtime remains. Root can now release one new-source probe per harness, sequentially; neither
prior startup failure is relabelled a success or retried unchanged.

## Actual Claude success and Codex argument observation at 4aea

Root invokes one new-source probe per harness using the same explicit helper commands at frozen
4aea8c3. Claude terminates exit 0 in 9.6 seconds: Completed, correlated=True, bridgeClosed=True,
qualified=True. Private root is
`obj/actual-standard-cli/qualification-880ce137c2444eb9b2e8c45e47db4680`. Root independently reads
the saved native/canonical proof: before2/after4, exactly one observed Applied ToolReturned for
ClaudeCode/read_decision/key qualification.rule; packet, revision, canonical session and receipt
Seq all match. Native session remains separately identified. Native tool input uses key and
the reported model is claude-sonnet-5-5. Exact words/full revision are checked by the reviewed
correlator, never printed here. Bridge normal completion and exact process exit are confirmed.
This is an actual standard-model Mind read, not the four-session source/human/check story.

Codex's new-source original terminates exit 1 in 9.3 seconds: InvalidProtocol, correlated=False,
bridgeClosed=False, qualified=False. Private root is
`obj/actual-standard-cli/qualification-1acd4adea72c4db78cfe323a9351810d`. Native output progresses
through thread/turn start, an agent message and read_decision item.started for constellate. Its
arguments contain decision_id, with the requested value, instead of the required key. There is
no result and canonical before2/after3 contains no ToolReturned. The Host's advertised schema,
dispatcher and qualifier correctly require key and reject aliases. Do not reclassify this as
an auth/quota refusal or a successful read; the original remains retained.

The bounded correction is a Codex-only controller hint showing the serialized one-key JSON
argument object, without any rule words or answer. Preserve Claude's successful prompt bytes,
all tool contracts and strict parser rejection. Strengthen the synthetic stdin check so it
actually exercises the grammar delivered to the child. No model/effort/provider switch,
fallback or unchanged retry follows; full Hooks Release and both changed-source reviews precede
another Codex probe. Claude's prior actual proof stays scoped to its unchanged route.

The Codex-only hint is frozen in clean child 4e6795eccbf95d1752f90db5979571c0f110ac1f, five
owned paths. Only launch prompt logic changes in production; parser, schema, dispatcher,
permissions, model/effort, provider, lifecycle owner and actual helper behavior stay unchanged.
Both independent source reviewers close without required findings at launch SHA 1F23530B.
The synthetic child now parses its stdin hint and uses the supplied key through the real
Host/bridge; the successful Claude prompt is asserted byte-for-byte unchanged.

Full Hooks Release v6 original 50470 is terminal exit0: 66/0/0, using the same full command with
unique `standard-cli-v6-codex-hint-release.trx` and `obj/standard-cli-verification/v6-codex-hint-release`
results. Root independently confirms all 66 individual Passed, matching nine pre/post hashes,
nine matching final hashes and clean source. Five added cases cover serialized quoted/Unicode
keys, started/completed decision_id rejection and alternate-key stdin-to-real-Host correlation.
Only the note changes after testing. Runtime is released for one new-source Codex probe.

## Actual Codex read completed; bridge reporting remains open

Root invokes the separately reviewed Codex probe once at 4e6795e. Original execution 10025 is
terminal exit1: Completed, correlated=True, bridgeClosed=False, qualified=False. Private root:
`obj/actual-standard-cli/qualification-337c0ab7e067449188cad6f2021f0060`. This original is not
restarted. Root independently verifies canonical before2/after4, one Codex/read_decision
ToolReturned, matching native/canonical packet/revision/receipt Seq and distinct native session.
The model used the correct key after the hint. This is an actual Mind read on the normal model.

The same-run bridge start identity exists, but there is no bridge-complete file. A bounded
read-only check of that exact PID/creation identity finds it absent; no process was adopted by
name or stopped by this check. The reviewed helper joins its original bridge exit before
returning, yet its bridgeClosed flag combines physical exit, exit code0 and a normal-disposal
ACK. These are different observations. No graceful disposal or vendor termination mechanism is
inferred from the absent ACK. The original helper's failed qualification remains retained.

The next read-only audit addresses only that diagnostic/acceptance split, preserving positive
ownership, original-operation settlement and actual native/canonical receipt proof. Both actual
normal-model reads are proven; C14's final cleanup disposition and integration remain open.

The read-only audit confirms the helper's conflation. A small test-helper-only change will
persist positive exact-handle exit/exit code, nullable normal-disposal ACK and owner stop request
independently. The owner request is recorded before Kill is attempted, without claiming it
caused exit. Qualification requires actual exit of the positively identified original bridge;
no ACK or stop request can substitute. Normal-disposal ACK remains separate evidence. All
original joins, model routes, prompts, permissions and packet/receipt checks are preserved.
The old status did not record observer acquisition, exit code or owner stop request, so those
historical fields stay unreported; original10025 remains qualified=False. Controlled helper
tests and both source reviews precede one changed-helper actual Codex qualification.

Both reviewers approve the shutdown-fact scope and final four-path helper/test/note diff.
No production source changes. Exact helper SHA is E200C693; the one retained exit task and
positive identity snapshot remain mandatory. Controlled cases include known nonzero exit
without ACK, owner stop request plus actual exit, missing ownership despite ACK, each identity
component mismatch and mismatched ACK. Prior real Host journeys still check normal ACK/no stop.

Frozen clean child is 0a3907158f80c91007cd394cb9dc862a6374ccb1. Full Hooks Release v7 original
60176 terminates exit0 with 73/0/0, same command/flags and unique
`standard-cli-v7-shutdown-facts-release.trx` / `obj/standard-cli-verification/v7-shutdown-facts-release`.
Root independently confirms 73 individual Passed, zero notExecuted, saved exit0, ten matching
pre/post hashes and ten matching final hashes. Only note evidence changes afterward. Source
reviews close at final helper/test hashes; normal model reads still need their own actual
outcomes. The final changed-helper Codex probe will record exact exit and nullable ACK separately;
the successful Claude route remains unchanged and its earlier actual evidence is retained.

## Final actual Codex qualification succeeds

Root invokes one new changed-helper Codex probe at 0a39071. Original execution 75761 is terminal
exit0: Completed/correlated=True/bridgeIdentityMatched=True/bridgeExitObserved=True/
bridgeExitCode=1/bridgeDisposalAcknowledged=not-reported/bridgeStopRequested=False/qualified=True.
Private root is `obj/actual-standard-cli/qualification-e7f4d3a89f8a45dda331222e59a73e20`.
Root independently verifies canonical before2/after4, exactly one observed Applied Codex
read_decision receipt, matching packet/revision/receipt Seq/canonical session and distinct native
session. The exact bridge exited; its code1 does not explain why, and no graceful-disposal ACK
or owner stop request is invented. Original10025 remains failed with its historical unknowns.

Both ordinary-model actual Mind reads now have native/canonical evidence and owned shutdown.
Claude's actual success at 4aea8c3 applies to its unchanged route; later production changes are
Codex-only prompt text, followed by test-helper observation changes. Both latest source reviews
and full Hooks Release73/0/0 are verified. Root proceeds with exact reviewed-source Main
integration and affected validation before marking C14 complete. This does not accept B7,
source generation, human composer interaction, the four-session story or native/manual UI.

## Main integration and C14 acceptance

Root integrates the four reviewed source commits and the note-only actual-evidence child on
Main through 30d48bd4dad823062ac98f8daf70f26e8a280167. All ten owned files match the frozen
candidate/note exactly. No protected contract or other track source changes. Unique Main
verification artifacts are `.relate/standard-cli/main-integrated-v1/`, including source commit,
before/after hashes, command logs/exits, TRX and independently derived verified-results.json.

Executed serially on Windows in normal-owner context:

```powershell
dotnet build Constellate.slnx --configuration Release --no-restore
dotnet test tests/Constellate.Recorder.Hooks.Tests/Constellate.Recorder.Hooks.Tests.csproj --configuration Release --no-build --no-restore --logger "trx;LogFileName=main-standard-cli-v1.trx" --results-directory .relate/standard-cli/main-integrated-v1 --blame-hang-timeout 2m --blame-hang-dump-type none
pwsh -NoProfile -File ./demo/replay.ps1 -Verify -Moment Passing
```

Original Main execution89815 is terminal exit0. Build:0warnings/0errors. Complete Hooks:73passed/
0failed/0skipped, all73individual outcomes independently confirmed. Authored replay:exit0,
21events, onlychat1stale, passing24rows/no missing and exact sentence/provenance. UiInitialized
is false; normal-owner lookup confirms exact owned child64464 absent. All297tracked source
hashes are identical before/after/current. This is scoped component/build/authored evidence,
not a new complete-solution test run or a live four-session source/human workflow.

C14 is accepted: both actual standard-model Mind reads, their separate native/canonical proof,
owned shutdown, required review fixes/re-review and integrated validation are verified. Failed
originals stay unchanged. C15 remains behind B7, whose Windows counterexample and scoped platform
acceptance remain open. No native/manual UI or actual human composer interaction, source
generation, current-source macOS/Linux execution or hosted CI ran for this increment. No whole
track, live phase or full delivery goal is complete.
