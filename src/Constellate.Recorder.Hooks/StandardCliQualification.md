# Standard CLI Mind-read qualification

This C14 adapter starts one fresh ordinary CLI process. It is not a complete connector,
source recorder or checkpoint story. Production Hooks references Contracts only; the
opt-in probe and real Host/Relate fixture live in Hooks.Tests. No reference-project
source, SDK inference client, package or public Host API was added.

`StandardCliLaunch.PrepareAsync` creates a current-user-private fresh ignored leaf,
empty Git workspace, connection descriptor and per-run configuration. The binding's
bearer remains in a named child environment variable. The descriptor contains no bearer.
The prompt supplies only the decision key and an instruction to read it. The generated
synthetic assumption exists in fixture memory and the private store, outside the empty
workspace; it is not in the prompt, tool description or accessible workspace files.
The Codex controller supplies the argument grammar as one JSON object serialized from
that validated requested key. It gives no rule words, packet/revision answer or bearer.
Claude's prompt bytes remain unchanged from its successful qualification.

The executable is an explicit trusted absolute native path. The npm Claude wrapper was
read to identify its installed native executable; it is not executed through a shell.
Child environment inheritance is replaced by a small OS/auth-location allowlist.
API keys, provider URLs, Azure overrides and unrelated automation variables are excluded.
Existing login/auth files remain in place. This selects the intended saved-login route;
configured or reported model names are not independent proof of provider serving.

Claude uses `sonnet`, low effort, restricted mode, no user/project/local setting sources,
an explicit settings file, strict private MCP config, no built-in tool set, and exact
allow/deny tool rules. The other three Mind tools are explicitly disallowed. Per the
[Claude CLI reference](https://code.claude.com/docs/en/cli-reference), allowedTools controls
permission prompting, while bare disallowedTools names remove schemas. EndConversation
can remain while MCP tools exist. The parser accepts that optional vendor termination
surface without treating it as a Mind call or packet. Only the four observed bundled
plugin provenance tuples described below are accepted as startup metadata. Foreign MCP,
other tool/plugin surfaces and hook/retry native events fail this bounded qualification.

Codex uses `gpt-6.1-sol`, low reasoning effort, `exec --json --ephemeral`, saved auth with
`--ignore-user-config`, read-only sandbox, disabled shell/web/app/plugin/memory/agent/hook
surfaces, and only the private MCP server's read_decision tool. The normal built-in
provider and saved-login route stay unchanged, without provider-table overrides.
Neither adapter controller retries, resumes, falls back,
uses a permission bypass, changes global settings or changes managed policy. Managed
controls retain vendor precedence; excluding unrelated user/project automation does
not establish that mandatory managed automation is absent. Unexpected reported hooks
or surfaces stop qualification and require inspection of the private evidence.
One CLI invocation may perform vendor-native provider rounds/retries; their count is
not claimed. There is no claim of exactly one HTTP inference request.

Native parsing follows [Claude headless events](https://code.claude.com/docs/en/headless)
and [Codex JSON events](https://learn.chatgpt.com/docs/non-interactive-mode), with
[Codex configuration](https://learn.chatgpt.com/docs/config-file/config-reference)
and [model selection](https://learn.chatgpt.com/docs/models?surface=cli) checked against
installed help (Claude 2.1.326, Codex 0.160.0). Only the native tool-result surface can
supply a Packet. A greeting, final answer, terminal tool or server initialization cannot.
Unknown model observations remain null. Native session/call identities are distinct from
the canonical registration. The adapter performs no identity adoption or store write.

`OwnedStandardCliRun.ExecuteAsync` has one memoized original task. Its trusted callback
runs after actual Process.Start and before stdin, allowing the owner to record the
observed lifecycle without inventing a session before launch. This is required because
the store's ReadDecisionAsync resolves the existing Session/RUN_ON/Harness graph.
Execute bounds observation of the original start callback independently, including
noncooperative synchronous entry. A still-pending callback yields cleanup uncertainty.
The callback, exit and both capture tasks stay retained by this exact owner. Disposal
publishes its one original task before cancellation can reenter it, then joins every
original operation through settlement. It can remain pending when an original operation
ignores cancellation; there is no promise of forced or hard-wall final settlement.
Git setup and the probe's bridge exit likewise retain/join their original tasks after
bounded observation and exact-child stop. Each stream is retained
privately up to the configured bound; excess output is discarded while the owned child
is stopped and pipes are drained to EOF. A result records exact child/pipes facts and
retains uncertainty. Descendant closure is explicitly `not reported` by this adapter.

`CliMindReadCorrelation.Require` separately checks an independently read before/after
canonical event prefix and immutable receipts, one added committed/applied read_decision
delivery, fixed registration scope/harness, key, packet/revision IDs, and complete exact
revision JSON including words, Unicode, CRLF, timestamp/offset and optional origin. It
permits only that registration's observed lifecycle around the read. Missing or changed
facts cannot become a qualification.

## Probe entrypoint and independent bridge closure

The test executable defaults to exit 2 for unrecognized arguments. Synthetic modes
never invoke a model. Actual qualification requires this exact opt-in shape after
independent source/helper review and separate runtime authorization:

```text
dotnet tests/Constellate.Recorder.Hooks.Tests/bin/Release/net10.0/Constellate.Recorder.Hooks.Tests.dll --qualify-standard-cli --allow-actual-model claude <absolute-native-claude-exe>
dotnet tests/Constellate.Recorder.Hooks.Tests/bin/Release/net10.0/Constellate.Recorder.Hooks.Tests.dll --qualify-standard-cli --allow-actual-model codex <absolute-codex-exe>
```

Run sequentially, once each, with existing login. Do not invoke these commands as part
of build/test or retry a failure implicitly. The probe creates a private fresh ignored
leaf below Hooks.Tests/obj/actual-standard-cli, an isolated store, and a generated
explicitly synthetic assumption under a separate synthetic setup session. It performs
no composer approval and labels no synthetic action as human. The live CLI registration
has a fresh workspace/session/grant/bearer. The actual lifecycle is recorded only by the
post-start callback before the prompt.

The same executable's narrow `bridge --connection-env CONSTELLATE_STANDARD_CONNECTION`
mode wraps public StdioBridge.RunAsync in-process. It atomically publishes a private
same-run GUID/PID/creation identity before entry and a completion ACK after successful
return and disposal. The owner watches only that private file, retains that exact
process's SafeHandle while live and retains the verified run/PID/creation snapshot with
that handle. It never enumerates or adopts a process by name or a later snapshot.
Qualification requires that original verified identity and its actual original exit;
missing positive identity or unobserved exit cannot qualify. Exit code and a nullable
matching disposal ACK are separate facts. A missing ACK stays not reported and does
not erase observed exit; it supplies no ownership and establishes no graceful disposal.
The helper records StopRequested immediately before its own Kill attempt, never as a
claim about the cause of exit. It still joins the same original exit task through final
settlement. This independent observation does not change the production adapter's
descendant claim or packet/receipt requirements.

Private before/after snapshots, native raw streams, correlation and status files stay
under ignored private runtime leaves. Console output contains only fixed scalar facts;
exceptions, credentials, native text and rule words are not printed. The probe must exit
successfully after CLI/bridge/Host/store/Relate disposal as well as packet correlation.

## Retained startup failures and compatibility correction

Root's first actual Claude and Codex probes at frozen `e5c72bf` both exited 1 with
zero ToolReturned events. Each canonical snapshot grew from two setup events to three
events, adding only the actually observed CLI SessionStarted. Both remain unqualified;
bridgeClosed=false is not evidence of graceful bridge disposal.

Claude reported model `claude-sonnet-5-5`, only the private read_decision tool/server,
and four plugin records: cc-plugin-agents-md, cc-plugin-telemetry, cc-plugin-privacy,
cc-plugin-plugin-authoring. Each had path `builtin` and source `<same-name>@builtin`.
The unrelated plugin enabled in user settings was absent. The blanket nonempty-plugin
guard rejected these bundled records before a Mind read. The compatibility classifier
permits only these exact tuples, without duplicate records, missing/extra fields or
provenance changes. This accepts startup metadata only; it grants no new tool, treats
no plugin as organization-mandatory and claims no absence of internal effects.

The [Claude settings reference](https://code.claude.com/docs/en/settings-reference#disableallhooks)
distinguishes retained built-in mods from disabled ordinary hooks; its
[built-in mods documentation](https://code.claude.com/docs/en/plugins/mods/overview#mods-built-into-claude-code)
identifies agents-md, telemetry and plugin-authoring. Privacy's purpose/mandatory status
is not established by that table; its exact installed bundled provenance was observed.
No built-in feature, managed policy or native launch control is disabled by this fix.

Codex's private 217-byte stderr reports that `model_providers` contains reserved built-in
ID `openai`, which cannot be overridden. The
[Codex configuration reference](https://learn.chatgpt.com/docs/config-file/config-reference)
confirms that restriction. Only the two invalid `model_providers.openai` retry overrides
are removed. No custom provider, base URL, routing/auth change, automatic fallback or
controller retry replaces them. These retained failures are startup counterexamples,
not auth/quota verdicts or proof of serving availability.

At frozen `4aea8c3`, Root's changed-source Claude probe qualified: terminal exit 0 in
9.6 s, Completed, correlated=true, bridgeClosed=true and qualified=true. Canonical
before/after counts were two/four, with exactly one ToolReturned. This actual evidence
is distinct from the synthetic suite and from model/provider serving assertions.

The separate Codex probe at that source exited 1 in 9.3 s with InvalidProtocol and no
packet. Its native started item named the correct server/tool and supplied the requested
decision value under `decision_id`, with no required `key`; it had no native tool result.
The Host schema/dispatcher and parser continue to require exactly `key`, with no alias.
The controller previously named the decision/tool without giving argument grammar.
Only Codex's hint now includes an exact JSON arguments object. The synthetic Codex child
checks that object from actual stdin and uses its key for the real bridge call; an
alternate-key integration case prevents silent hardcoding. Explicit alias rejection
remains covered at both native started and completed items. This is a bounded prompt
correction, not an auth/quota verdict or a guarantee of the next model's behavior.

Root's next Codex probe at frozen `4e6795e` proved the read: native Completed and
correlated=true, canonical two/four with exactly one matching Codex/read_decision
ToolReturned and separate native/canonical identities. Original helper session 10025
still exited 1 with bridgeClosed=false and qualified=false. Its bridge start identity
was present, completion ACK absent, and Root subsequently found that exact PID/creation
identity absent. The legacy status did not persist original handle acquisition, exit
code or owner stop-request facts. Those historical fields remain unreported; neither
graceful disposal nor a vendor termination mechanism is inferred. The original status
is unchanged. At that point both actual reads had been proven, while final owned
closure/integration remained open. The helper-only correction separates verified
original exit from the stronger
disposal acknowledgment, preserving all production/read/correlation behavior.

## Verification

Windows normal-owner focused Debug v2:

```text
dotnet test tests/Constellate.Recorder.Hooks.Tests/Constellate.Recorder.Hooks.Tests.csproj --no-restore --filter FullyQualifiedName~StandardCli --logger 'trx;LogFileName=standard-cli-v2.trx' --results-directory <obj/standard-cli-verification/v2> --blame-hang-timeout 2m
Passed 33, failed 0, skipped 0; exit 0; duration 8 s.
```

That evidence predates the opt-in helper/bridge wrapper, generated fixture values and
additional negative cases. Seven executable source hashes matched before/after. The
preceding v1 was compile-only (test helper disposal/xUnit analyzer errors); it is not
a behavioral failure or passing test count. Original artifacts remain ignored in obj.

Windows normal-owner full Hooks Release v3 (original handle 80178, terminal exit 0):

```text
dotnet test tests/Constellate.Recorder.Hooks.Tests/Constellate.Recorder.Hooks.Tests.csproj --configuration Release --no-restore --logger 'trx;LogFileName=standard-cli-v3-release.trx' --results-directory <obj/standard-cli-verification/v3-release> --blame-hang-timeout 2m --blame-hang-dump-type none
Passed 45, failed 0, skipped 0; exit 0; duration 12 s.
```

All 45 individual TRX outcomes are Passed: four existing tests plus 41 C14 cases.
Both native formats traversed the real pinned Relate/Host, generated literal assumption,
generic stdio bridge and positive-identity wrapper/ACK. Nine before/after owned hashes
matched; this note's following evidence-only update does not change executable source.
Full artifacts and exact before-source copies are ignored under the stated obj leaf.
This v3 predates the review-required original-task retention, independent start-callback
observation and reentrant-disposal corrections; the v3 result is not proof of the
corrected code.

Windows normal-owner corrected full Hooks Release v4 (original 51123, terminal exit 0):

```text
dotnet test tests/Constellate.Recorder.Hooks.Tests/Constellate.Recorder.Hooks.Tests.csproj --configuration Release --no-restore --logger 'trx;LogFileName=standard-cli-v4-release.trx' --results-directory <obj/standard-cli-verification/v4-release> --blame-hang-timeout 2m --blame-hang-dump-type none
Passed 48, failed 0, skipped 0; exit 0; duration 12 s.
```

All 48 individual TRX results are Passed (four existing, 44 C14). Controlled synchronous
and asynchronous noncooperative callbacks prove the bounded uncertainty result and the
same final close remaining pending until the original is deliberately released.
Cancellation reentry receives that same published close task. Both real Host/bridge
journeys still pass. All nine before/after hashes match; only this evidence note changes
afterward before the `e5c72bf` freeze. Exact source snapshots, log, exit and TRX remain
ignored in the v4 obj leaf. This 48-test evidence belongs to the initial source and
does not cover the later compatibility classifier/provider correction.

Windows normal-owner compatibility full Hooks Release v5 (original 48815, terminal exit 0):

```text
dotnet test tests/Constellate.Recorder.Hooks.Tests/Constellate.Recorder.Hooks.Tests.csproj --configuration Release --no-restore --logger 'trx;LogFileName=standard-cli-v5-compatibility-release.trx' --results-directory <obj/standard-cli-verification/v5-compatibility-release> --blame-hang-timeout 2m --blame-hang-dump-type none
Passed 61, failed 0, skipped 0; exit 0; duration 14 s.
```

All 61 individual TRX outcomes are Passed. The 13 new metadata cases cover the observed
four bundled tuples, rejection of unknown/malformed/duplicate/changed provenance and
the requirement for a real native read after startup. Existing Codex launch cases now
also reject provider/routing/auth selectors and verify the closed environment allowlist.
All prior lifecycle and real Host/bridge cases still pass. Nine pre/post hashes match;
this following note-only evidence update leaves all executable/config hashes unchanged.
Exact source copies, log, exit, TRX and hashes remain ignored in the v5 obj leaf.

The v5 result covers `4aea8c3` and predates the Codex-only schema-hint correction.

Windows normal-owner Codex-hint full Hooks Release v6 (original 50470, terminal exit 0):

```text
dotnet test tests/Constellate.Recorder.Hooks.Tests/Constellate.Recorder.Hooks.Tests.csproj --configuration Release --no-restore --logger 'trx;LogFileName=standard-cli-v6-codex-hint-release.trx' --results-directory <obj/standard-cli-verification/v6-codex-hint-release> --blame-hang-timeout 2m --blame-hang-dump-type none
Passed 66, failed 0, skipped 0; exit 0; duration 13 s.
```

All 66 individual TRX outcomes are Passed. Five added cases cover two serialized-key
hint variants (including quote/Unicode escaping), alias rejection at native start and
completion, and an alternate-key stdin-to-real-Host/bridge journey. The original Claude
prompt byte assertion and all prior cases pass. All nine pre/post hashes match; only
this evidence note changes afterward. Exact source copies, log, exit, TRX and hashes
remain ignored in the v6 obj leaf. This command invokes no actual model mode.

The v6 result covers `4e6795e` and predates the test-helper-only shutdown fact split.

Windows normal-owner shutdown-facts full Hooks Release v7 (original 60176, terminal exit 0):

```text
dotnet test tests/Constellate.Recorder.Hooks.Tests/Constellate.Recorder.Hooks.Tests.csproj --configuration Release --no-restore --logger 'trx;LogFileName=standard-cli-v7-shutdown-facts-release.trx' --results-directory <obj/standard-cli-verification/v7-shutdown-facts-release> --blame-hang-timeout 2m --blame-hang-dump-type none
Passed 73, failed 0, skipped 0; exit 0; duration 14 s.
```

All 73 individual TRX outcomes are Passed. Seven controlled added cases cover known
nonzero exit without ACK, the owner's stop attempt followed by original exit, missing
ownership despite an ACK, all three original-identity mismatches, and mismatched ACK.
Existing real-bridge cases retain normal matching ACK checks and no-stop assertions.
All ten pre/post hashes match; only this evidence note changes afterward. Production
executable source is unchanged from `4e6795e`. Exact source copies, log, exit, TRX and
hashes remain ignored in the v7 obj leaf. No actual model mode ran in this verification.

## Actual qualification evidence

Root ran the following machine-specific commands in normal-owner context from
`C:/git/joslat/Constellate/.worktrees/recorder`. Both used the separately reviewed
Release helper and explicit native executable; argv contained no credentials.
The recorded commands use `<user-profile>` for the operator's Windows home directory.

Claude, frozen `4aea8c33afe26f17717f59c271d914f33e35fdeb`:

```text
dotnet tests/Constellate.Recorder.Hooks.Tests/bin/Release/net10.0/Constellate.Recorder.Hooks.Tests.dll --qualify-standard-cli --allow-actual-model claude <user-profile>/AppData/Roaming/npm/node_modules/@anthropic-ai/claude-code/bin/claude.exe
```

Terminal helper exit 0 in 9.6 s: Completed, correlated=true, legacy bridgeClosed=true,
qualified=true. Configured model was `sonnet`, low effort; native startup reported
`claude-sonnet-5-5`. Its private evidence remains under
`obj/actual-standard-cli/qualification-880ce137c2444eb9b2e8c45e47db4680`.
This actual result remains scoped to that source and the unchanged production Claude
route/prompt. Claude was not rerun after the Codex-only hint or helper fact split.
The later scalar shutdown fields are not retroactively populated for this original.

Codex, frozen `0a3907158f80c91007cd394cb9dc862a6374ccb1`, after both final source/helper
review closures:

```text
dotnet tests/Constellate.Recorder.Hooks.Tests/bin/Release/net10.0/Constellate.Recorder.Hooks.Tests.dll --qualify-standard-cli --allow-actual-model codex <user-profile>/AppData/Roaming/npm/node_modules/@openai/codex/node_modules/@openai/codex-win32-x64/vendor/x86_64-pc-windows-msvc/bin/codex.exe
```

Original 75761 reached terminal helper exit 0: Completed, correlated=true,
bridgeIdentityMatched=true, bridgeExitObserved=true, bridgeExitCode=1,
bridgeDisposalAcknowledged=not-reported, bridgeStopRequested=false, qualified=true.
The verified original bridge physically exited; the cause of exit code 1 and the missing
ACK are not established. No graceful disposal or vendor termination mechanism is claimed.
Configured model was `gpt-6.1-sol`, low effort. A serving-model report is not established
from this exec JSON. Private evidence remains under
`obj/actual-standard-cli/qualification-e7f4d3a89f8a45dda331222e59a73e20`.

Root independently verified each successful cohort's canonical before/after counts of
two/four and exactly one observed/applied read_decision ToolReturned for the registered
harness/session and key `qualification.rule`. Packet, revision and receipt Seq match the
native correlation, with native and canonical identities kept separate. The helper also
requires the immutable canonical prefix and exact returned revision. Both isolated actual
Mind reads and owned process closure now have evidence. Main integration and its relevant
validation remain Root-owned and pending at this note update.

All failed originals remain retained, including the unchanged false qualification and
unreported historical shutdown fields for 10025. Initial first-party Claude/ChatGPT login
checks establish status only; configured/native model labels do not establish serving
provider, billing route or count of native provider rounds. Raw native/correlation
artifacts remain private. This note update ran no code, tests or model invocation.
No native UI, user store, old chat, SDK model,
source write/full story, B7 repair, C15 work, macOS/Linux execution or hosted CI was run.
