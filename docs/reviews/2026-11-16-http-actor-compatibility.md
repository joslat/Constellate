# HTTP actor compatibility for the configured coding run

Status: both final independent code reviews close;1c8805f is integrated in a947896. Combined879
tests and authored replay pass. A new native attempt is next. This changes no ledger contract
and does not retry/adopt [the failed owned run](2026-11-16-source-generation-probe.md).

## Evidence and decision

The first actual send matches its original SDK SessionId but fails the required valid HTTP actor
check. Existing fixed diagnostics cannot distinguish null from malformed values; do not retroactively
label that failed field absent or root. Cleanup and61 accepted receipts confirm, with no source.

Pinned SDK1.0.31's generated HTTP request DTO declares AgentId nullable and documents its absence
outside an agent context. ParentAgentId can be absent for both root and non-agent requests. The
request-handler adapter copies those typed values unchanged. Typed null cannot distinguish omitted
JSON from explicit null. Thus a null actor is not root attestation, and requiring one excludes
legitimate session-scoped auxiliary requests.

Permit typed-null AgentId only through the current exact original-session execution route, while
the original controller send is active, recording is healthy, HTTP is selected and the verified
tool offer/configuration remains fixed. Record that identity as not reported. A present actor
must be valid and consistent with the first valid reported actor, including across intervening
null requests. Empty, malformed, conflicting actors and every supplied parent reject. Known child/
sampling classifications also reject where their identity is actually defined by pinned sources;
never guess a prefix/classification. SessionId remains mandatory and must match the original owned
handle. This supplies no startup, foreign-session or general unattributed-request permission.

The production configuration has no child-spawn tools: Empty mode, fresh state, empty custom-agent/
plugin/skill/hook contributions and an exact final offer of four Mind MCP tools plus two fixed custom
source tools. Extra identities fail verification. Runtime internals remain trusted. A future
configuration capable of children must not inherit this policy without a separate attribution/
permission review. Native event/tool AgentId and ParentToolCallId guards remain unchanged.

Keep fixed validity booleans compatible; bounded NotReported/Valid/Invalid diagnostic states may
describe typed actor/parent values without revealing values or claiming raw JSON field presence.
Do not manufacture an actor, join HTTP identities to native child attribution or collapse invocation
identity into ClientTurnId.

Controller Source=System and exact submitted MessageId/ClientTurnId/assistant OriginatingMessageId
correlation remain required. SDK Send acknowledgement and queued event delivery have no public
ordering barrier against asynchronous HTTP interception. That allows callback delay but does not
prove why the failed attempt had no captured user/assistant messages; no correlation relaxation is
authorized by this evidence.

## Verification boundary

Owner implements failing-before/passing-after actor null/valid/invalid/conflict, every supplied
parent, known child classification, stale/wrong session, inactive/unhealthy/unprepared route and
fixed-configuration/privacy regressions. Preserve all431 existing AHP tests and earlier HTTP I/O,
callback lock-order, permission and uncertain-close repairs. Freeze exact C paths for independent
correctness/design reviews and run full affected checks. Only afterward use entirely new owned
contexts for the next native generation attempt. No credentials, alternate provider, generic RPC,
approval route, model selector or fallback source is introduced.

Primary pinned sources: [generated request context](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Generated/Rpc.cs#L39862),
[adapter mapping](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/CopilotRequestHandler.cs#L1118),
[Empty-mode defaults](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Client.cs#L1047),
[configuration contracts](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Types.cs#L4294),
[tool classifications](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/ToolSet.cs#L43),
[send/event dispatch](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Session.cs#L411).

## Verification and final dispositions

Owner reproduces8 failing/6 passing initial requirements, then passes108 focused and449 full AHP
tests,0 failures/skips, exit0 (13/34seconds), preserving431 baseline plus18 new cases. Exactly five
C paths: CodingHttpInference.cs, CodingExecutionModels.cs, ProductionCoding.md,
CodingHttpInferenceTests.cs and CopilotCodingRunTests.cs. Scope/index/whitespace guards pass.
The exact documented conversation-subagent/conversation-sampling classifications are denied;
no prefix matching or guessed category is added. Fixed factory/configuration and exact-offer
regressions preserve the containment assumptions. Native event/tool ancestry and message
correlation, managed permissions, body ownership and cancellation lock-order repairs remain unchanged.

Correctness contract_tool_review and design lifecycle_design_review close with no material findings.
Correctness independently passes108 focused cases,0 failures/skips, exit0,13seconds, polling its
original3350 handle to terminal. Design performs source/whitespace inspection only. Neither runs
native SDK/auth/model/UI actions. Author commits1c8805f262857a48cc344f1e3e132fd89f291c42 with a
clean worktree; no native attempt or failed-run reuse by the owner.

Coordinator merges into a947896. `dotnet test Constellate.slnx -c Release --no-restore --verbosity
quiet` exits0:879 passed/0 failed/0 skipped across11 suites, including449 AHP and68 App. Original
32468 test handle is polled to terminal. Authored replay exits0 with21 events, only chat1 stale,
one passing provenance row, UI uninitialized and its owned child absent. The source-generation
probe rebuilds with0 warnings/errors (3.64seconds). A new exact-source checking diagnostic also
builds,0 warnings/errors (5.06seconds), but is unrun and in independent review; actual bytes must
be inspected before any source execution. New native compatibility remains unverified here.
