# AgentMemory helper compatibility preflight

16 November 2026. Synthetic protocol input only: no Copilot/Claude process, model, real prompt,
transcript upload or harness configuration change. This establishes a helper/HTTP subset, not a
working live recorder or full AM-CODING/1 compatibility.

## Artifact and commands

The unchanged published `AgentMemory.McpHost` 2.3.1 tool was installed locally:

```powershell
dotnet tool install AgentMemory.McpHost --version 2.3.1 --tool-path tests/Constellate.Recorder.Hooks.Tests/obj/helper-tools --add-source https://api.nuget.org/v3/index.json
tests/Constellate.Recorder.Hooks.Tests/obj/helper-tools/agent-memory-mcp.exe --help
dotnet test tests/Constellate.Recorder.Hooks.Tests/Constellate.Recorder.Hooks.Tests.csproj -c Release --no-restore --logger "console;verbosity=detailed"
```

Install and help exited 0. The pre-fix measurement run passed 2/2, exit 0, in 12.10 seconds; those
tests asserted measured limits rather than complete compatibility. After the host budget fix,
the acceptance suite passed 4/4, exit 0, in 11.53 seconds, including actual retained content and
issued revision ids. The test
project downloads the exact same package with `PackageDownload` and invokes its DLL in a separate
process; no reference checkout is built or executed. The package is test infrastructure, under
its published MIT AND Apache-2.0 package licence. No source file was copied from AgentMemory.
The test starts the real loopback MindHost and checksum-verified Relate 1.0.1, with isolated data
under ignored test `obj/`. Private helper configuration/state is temporary and removed at teardown.
Credentials exist only in the test/child environment and are never command arguments or output.

## Measured subset

| Case | Observed result |
|---|---|
| Copilot SessionStart, empty profile | Empty context; no session or packet fabricated by profile |
| Copilot SessionStart, approved literal rule | Top-level `additionalContext` rendered |
| Native `userPromptTransformed` | `modifiedTransformedPrompt` rendered; real host records Applied `recall` / `hook returned` packet |
| Different raw session with the same bound token | Rejected by the host; helper fails open with a generic notice, no new delivery |
| Copilot Stop/completion | No remember submission; automatic Copilot paired capture is unsupported by this adapter |
| Synthetic Claude-shaped paired submit/Stop | Published helper accepts HTTP 202 / GUID-N remember receipt; real store retains Reported/raw-only capture |
| Identical direct HTTP retry of that capture | Same immutable real-store receipt |

The paired case tests wire compatibility using synthetic input. It is not evidence of a live
Claude integration, Copilot automatic capture, completed extraction, or a `write_status` route.
The helper's queued-write notice mentions `write_status`; Constellate deliberately implements
accepted turn capture only, and this inspected helper does not poll that route.

## Historical rendering boundary and failing end-to-end case

The actual packaged helper accepted a 5,999-character context and rejected 6,000 characters for
both profile and recall. Its whole-block admission includes:

- 86 characters of the untrusted-memory prefix;
- 9 characters for `profile: `;
- the JSON-serialized `{text: ...}` block, including escapes;
- one additional reserved newline character.

Therefore the JSON profile block must be at most **5,904 characters**. This is a serialized-block
limit, not a rule-text limit; keys, revision ids and escaping consume it. In the boundary fixture,
a 5,821-character rule body fit while 5,822 did not. Copilot's transformed-prompt tags add another
49 characters outside that context, plus the original transformed text; output also has a
separate 64 KiB JSON bound.

The pre-fix host returned a 7,199-character profile and issued an Applied recall packet containing
two revision ids. The helper returned neither profile context nor a recall override. This is a
measured compatibility failure despite successful HTTP and ledger issuance. These are historical
pre-fix measurements, not current acceptance expectations.

## Corrected host acceptance

The reviewed host fix caps compact DEFAULT System.Text.Json serialization of the **full response**
to 5,904 UTF-16 characters, as well as 64 KiB. It keeps whole rules, skips an oversized item and
continues to smaller later rules. Measuring the full response leaves conservative slack around
the helper's inner `{text: ...}` object. Default escaping matters: a short-looking mixed Unicode
string can occupy many more serialized characters than its HTTP wire representation.

The unchanged package is rerun against real MindHost/Relate for three selection cases: a 7,000-
character ASCII rule; escaped `é🌟` repeated 400 times; and two 3,500-character rules followed by a
small rule. Both profile and recall retain the expected complete literal rules, including exact
Unicode and CRLF in the smaller rule. The tests parse the helper's retained JSON text block and
compare its exact whole-rule revision ids with the real Applied host packet. Oversized/excess
rules are absent from both retained context and issued ids, while the later small rule remains
usable. The original profile/recall/auth/remember subset test remains separate. No test treats
Copilot Stop as an automatic remember source.

## Configuration and session authority

The private helper configuration uses lower-camel-case fields: `harness`, `project`,
`tokenVariable`, absolute `repositoryRoot`, absolute outside-repository `stateDirectory`,
`serviceUrl`, `timeoutMilliseconds` (500..10000), and `secretVariables`. The helper sends
`Authorization: Bearer <environment value>` to the real `/projects/{project}/profile`, `/recall`
and `/remember` routes. It checks the Git root/commit using read-only commands.

For Copilot `SessionStart`, stdin has `hook_event_name: SessionStart`, `session_id`, and `cwd`.
The profile request itself is `{}` and cannot bind a session. Native prompt transformation is
selected explicitly with `--event userPromptTransformed`; stdin contains `sessionId`, `cwd`,
`prompt`, and `transformedPrompt`. Only `prompt` reaches recall. The helper maps the raw session
id to `copilot:` followed by its lowercase SHA-256 UTF-8 hash. A valid binding must use that exact
mapping before accepting the recall request.

VS Code's MCP client source inserts native `vscode.conversationId` and `vscode.requestId` into
`tools/call` `_meta` from its chat execution context. These are useful correlation signals, not
authorization on an arbitrary HTTP connection. Current Constellate MCP is stateless and binds
the bearer registration to a fixed Session; it does not consume those metadata fields. A shared
workspace token/configuration does not automatically distinguish future chats.

Gate 2 needs an application-owned connector to observe/register the actual session and establish
an authenticated per-session transport/capability binding. Cross-check native metadata against
that binding and reject mismatches. Never let model tool arguments, a hook body, a project-wide
bearer token or an unverified `_meta` value mint/choose session authority. Mapping AHP resources,
VS Code conversation ids and Copilot's native hook ids still requires observed evidence.

## Sources and remaining work

Read-only source inspection covered AgentMemory's `Coding/Client` helper, configuration and
sample contracts, plus VS Code's MCP `mcpServer.ts` metadata construction. The published package,
not that source checkout, ran. Primary references:
[NuGet package](https://www.nuget.org/packages/AgentMemory.McpHost/2.3.1),
[Copilot hook reference](https://docs.github.com/en/copilot/reference/hooks-reference),
[VS Code hook reference](https://code.visualstudio.com/docs/agent-customization/hooks).

Remaining: independent review; actual trusted session mapping;
native harness hook activation; live AHP turn notifications; automatic Copilot turn correlation;
Git file attribution and end-to-end arrival latency. No live harness automation was attempted.
