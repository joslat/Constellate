# Production coding: owned contexts, recording and bounded execution

16 November 2026. Implemented from `docs/tracks/C-live-coding-increment.md` on clean recorder baseline
dc42c68. This is source and synthetic-boundary evidence only. No Copilot runtime/session, SDK auth,
MCP/Mind host, Relate, model, prompt, tool execution by a model, browser or UI ran in this increment.
Independent correctness and design reviews are closed with no remaining required findings.
This accepts the source-only foundation; it does not establish native compatibility or model execution.

## Surface and ownership

`CopilotCodingRun(privateParent, CodingArtifactSink, limits)` owns one fresh generated private Git
workspace/state tree and one pinned SDK client. `CreateAsync` makes exactly four new generated,
acknowledged and proof-verified contexts: Importer, Control, Proposer and Fixer. Each returned
`OwnedCodingContext` has a private constructor, fixed role and observed binding. It exposes status
and `PrepareMindAsync`; the run's recording setup below must commit all four starts first. The initial
foundation had no execution capability. The phase2b candidate below adds only the run-owned bounded
ExecuteOnceAsync operation; it adds no resume, adoption, authentication, approval, arbitrary file
command or public SDK/RPC object. Public EmptyLauncher permanently keeps its no-send/deny surface.

The existing reviewed session lifetime is reused internally, rather than copied: only a trusted
internal constructor accepts the run's prepared owned workspace/per-role state and explicit borrowed
runtime ownership. Public EmptyLauncher still generates its own files and owns its runtime, and
its no-prompt surface is unchanged. Per-context close drains the original ACK/start/stop work and
deletes only its exact acknowledged session. The run alone invokes the shared retained
`OwnedSdkShutdown` owner once. Cancelled/partial creation cleans matching acknowledgements, retains
late completions, marks uncertainty and never creates a replacement or adopts another identity.

The Git sandbox uses the prior replacement environment, empty template/global/system configuration
and exact real `.git` verification. Four contexts share that one workspace and SDK state root, with
separate private role directories for bridge descriptors. Every session ConfigDirectory equals the
owned client's BaseDirectory; native session ids remain distinct. Production keeps generated files for private inspection; it does not
recursively delete caller directories. Tests clean only verified generated temporary children.

## Readiness before any future inference

Production starts pinned SDK 1.0.31/runtime 1.0.109 in Empty/headless mode with explicit
`UseLoggedInUser=true`, OS-path environment allowlist and denied HTTP/WebSocket inference. No token
is copied/injected, no Login/SetCredentials/token-provider fallback exists, and native permission
requests remain `UserNotAvailable`. Config discovery, instructions, plugins, skills, shell availability,
shared memory/session store and host Git remain disabled as in the reviewed empty-session settings.

The coordinator separately measured global SDK existing-login status on this machine: authenticated
mapped status with no identity/token output, no inference attempt and confirmed shutdown, 1.51 seconds.
This implementation did not run that probe. It does not establish session authentication, entitlement,
offered tools or model use. The production gate requires both client and session auth status; false,
unreported/error/cancelled results cannot prepare a context. Status fields are SDK-mapped values, not
claims of raw field presence.

Each verified role fixes one trusted private Mind launch input. Workspace must match the other
registrations; session, grant and bearer must be distinct per role. Domain session id need not equal
native SDK id. The strings do not register or attest anything: the application composes fixed host
registrations for these verified handles. The shared fixed bridge wire/descriptor helper is reused.
No caller metadata, `vscode.conversationId`, arbitrary command, server name or environment is added.

AvailableTools stays empty until binding, both authentication checks and the fixed four-tool bridge
catalogue are verified. A single explicit no-model discovery update then uses SDK ToolSet.AddMcp("*")
plus AddCustom("read_source") and AddCustom("write_source"). Source classification belongs to the
runtime; this includes no built-in source class. Configuration discovery remains disabled, only the
fixed bridge is configured, inference remains denied, and source callbacks remain unprepared.
DiscoveryOfferUpdate is a fixed diagnostic stage. This bounded discovery stage is the sole exception
to the prior wildcard prohibition; it is never the final prepared/model filter or a retry fallback.

Initialized discovery metadata must contain exactly the four known Mind identities from the constant
bridge plus exactly the two local source identities, with unique valid model-facing names and no
extra rows. Missing, duplicate, ambiguous, wrong-server, invalid or wildcard names fail closed.
Names must satisfy the SDK canonical-name alphabet, ASCII letters/digits/underscore/hyphen, and the
existing 256-character bound. The reported Name is the candidate for ToolSet.AddMcp(Name), while the
source entries use exact AddCustom values. No raw MCP name, constructed prefix or NamespacedName
alias is substituted. The SDK documents Name as model-facing, not a guarantee that it is a usable
canonical filter name; acceptance therefore requires a second initialized snapshot after narrowing.

Options.Update must acknowledge that source-qualified exact-six allowlist with excluded-wins
precedence and still-disabled native facilities. Final metadata must have exactly the same six
approved identities and model-facing names; no wildcard survives the final filter. Unknown update,
empty/uninitialized metadata, cancellation, disposal or overflow cannot publish readiness or authorize
a retry. The actual runtime's discovery, filter-name and offered-set compatibility remain untested here.

Cancellation/stopping checks follow every auth/options/metadata await, including completed-task
shortcuts; final readiness publication shares the run's disposal lock. Only that private gated state
allows source callbacks. Disposal or observation overflow immediately disables prepared capability.
The original foundation could not enable inference or send a message. Phase2b's separate active
execution lease below is additionally required before either inference or production source admission.

## Source tools and observed file versions

`CopilotTool.DefineTool` binds the SDK's trusted ToolInvocation outside model arguments. Schemas
expose only the file enum (ImportBatch or SummaryExport) and write content. Session, role, tool name,
call id and actor checks occur before file access. Attributed child agents are refused. Importer
and Fixer write only ImportBatch.cs; Control accesses only SummaryExport.cs; Proposer reads only
ImportBatch.cs and writes neither file. All non-control reads are restricted to ImportBatch.cs.

Only these two application-authorized source handlers have `SkipPermission=true`, as approved by
the coordinator. The global SDK permission callback still denies native operations. This is a
bounded application policy, not a shell/filesystem permission bypass or product-rule approval.
Actual native SkipPermission/invocation behavior has not run.

All writes serialize through one workspace gate. Text is strict UTF-8 without normalization; BOM,
Unicode and line endings are preserved as input bytes. Size is bounded to 1MiB. Paths come solely
from the enum. Directories, links and redirected ancestors are refused. Each scoped native session/
tool-call identity fixes target and complete SHA-256 content; changed-content/target retries fail.

A new write exclusively creates a durable prepared-intent barrier and immutable full-byte snapshot,
performs and verifies the actual owned working-file write, then captures one timestamp and persists
the exact FileWritten observation. The Artifact has its own immutable id/digest and fixed logical
filename; a subsequent confirmed importer version references the earlier known Artifact via
SUPERSEDES. Snapshot paths stay separate from logical file paths for the exact-source fixture.
No filesystem scan or later snapshot hash invents authorship. No canonical fixture source is used.

The trusted `CodingArtifactSink` is the future host boundary. It receives the exact SceneEvent and
snapshot reference, and must obtain a host receipt; this component has no HTTP or database writer.
Returned RecordedEvent must match SourceId in both event and receipt, workspace, positive matching
sequence, Observed basis, canonical content and Applied disposition. Unknown/invalid receipts block
every different write. A same-call retry waits for the retained original recording task or reposts
only the same immutable event after a settled transport/task fault; it never performs another filesystem write.
An already recorded retry rehashes its snapshot and returns its original version.

A successful task returning an invalid/mismatched/raw-only receipt is an integrity failure, not a
transport retry opportunity. Its original completed task remains retained; repeated same-call attempts
stay blocked without another sink call or filesystem write, and different writes remain blocked.
Treat that run as terminal/unconfirmed and close it; do not repost to repair a mismatched successful
receipt or upgrade its disposition. Four receipt variants explicitly assert these repeat/no-rewrite
boundaries. Only a settled task fault can repost the same immutable observation.

Prepared/written journal files prevent a second in-process observer from overwriting/adopting a
previous call. This phase does not implement restart adoption, durable outbox rehydration or restore
native sessions. A crash between prepared intent and confirmed written event remains uncertain,
not permission to replay the write or fabricate FileWritten. Cleanup stops new waiters and boundedly
drains retained work; an unresolved receipt remains unconfirmed even if a late task later completes.
There is no claim of an OS security sandbox or of absence of unobserved external edits.

## Early observations and next increment

OnEvent is installed before session.create. It copies only bounded native identity/timestamp and
fixed kind/turn/tool/MCP correlation fields into a bounded internal queue; it copies no prompt,
source-code argument, result transcript or arbitrary native type/error text. Missing fields remain
null. Callbacks never wait for HTTP or use async void. Overflow latches an unavailable state and
prevents readiness instead of silently permitting further coding. The next recorder increment can
consume this queue. It must persist raw operational events without duplicate host packet/proposal
effects, capture stops truthfully, and measure actual arrival latency.

The pure controller-message builder explicitly uses MessageSource.System and ClientTurnId. There
is no call to Send in this phase. Human composer words, approval and full four-stage execution remain
separate work; nothing labels application instructions as you or manufactures approval.

## Verification and limits

Initial source-tool requirements ran **22 failed/0 passed** against unsupported behavior, then
**22 passed**. Initial run/readiness requirements ran **12 failed/0 passed**, then **12 passed**.
Expanded matrices cover source reads/schemas, supersession, journal collisions, delayed/lost/invalid
receipts, source cancellation/cleanup, early events/overflow, partial/late ACKs and completed-task
auth/metadata cancellation. A shared-proof regression additionally ran **1 failed/0 passed**:
a synchronously cancelled completed native read could previously mint BindingVerified. The shared
owner now checks cancellation/stopping under its publication/disposal lock before projection.

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~CodingSourceWorkspaceTests" --logger "console;verbosity=minimal"
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~CopilotCodingRunTests" --logger "console;verbosity=minimal"
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~CompletedObservationAfterSynchronousCallerCancellationCannotMintTheSharedBindingProof" --logger "console;verbosity=minimal"
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"
```

The full suite passed **291 tests, 0 failed, 0 skipped, exit 0**: all 235 prior cases plus 56 new.
Owned Git/source fixture tests run on Windows here; the explicit Unix symlink branch awaits Unix CI.
No actual runtime/auth/session/tool-offer/model/MCP/host/Relate/UI compatibility, helper-host suite,
solution-wide run or new cross-platform CI ran for this increment. Both independent reviews have
closed; the coordinator's separately authorized four-context/session-auth/offered-tools probe remains unrun.

No new dependency, copied reference/SDK file or reference execution was introduced. Public pinned
SDK contracts were consulted as documented in the coordinating track brief; existing SDK/CLI
licensing disclosure applies. Recorder outbox/correlation and actual Send/abort/drain, model-produced
source/check evidence and exact human approval remain the next reviewed increments.

## Correctness review: explicit null SDK event data

The actual pinned `SessionEvent.FromJson` accepts `data:null` for assistant.turn_start/end and
tool.execution_start/complete, despite the generated required Data property. Four pure DTO cases
confirmed that behavior without a client/runtime. Four fake-OnEvent boundary cases then reproduced
NullReferenceException in Capture: **4 failed, 4 passed, exit 1** with the filter below.

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~NullData" --logger "console;verbosity=minimal"
```

The correction makes only the two turn/tool correlation projections null-safe. Known id/time/kind/
role scalars are preserved, absent correlations stay null and nothing invents completion identity or
content. The same focused command then passed **8/8, 0 skipped, exit 0**. This adds no public API,
runtime action or wider observation payload. The pre-review 291-test checkpoint above is historical;
the updated full-suite result is recorded after the final review assertions below.

The final affected filter `FullyQualifiedName~NullData|FullyQualifiedName~AFalseReceiptCannotUnblockAnotherWrite`
passes **12/12, 0 skipped, exit 0**. The final full AHP command passes **299 tests, 0 failed,
0 skipped, exit 0**, 11 seconds reported duration: the 235-test baseline plus 64 new cases.
No source/API capability was added for either review correction, and no actual client/runtime/auth/
MCP/host/model/UI action ran. Both independent final reviews accept this exact source-only foundation;
native four-context/session-auth/offered-tool/source-IO compatibility and the actual model loop remain open.

## Bounded discovery and shared-state correction

The coordinator's separate no-model diagnostic probe reported an empty initial tool snapshot with
AvailableTools=[]; bridge start/catalogue/stop succeeded, but all four session deletions remained
unconfirmed despite shared runtime shutdown. This increment does not reproduce or rerun that probe.

Pinned SDK facts support the correction without proving either native root cause. SessionConfig's
ConfigDirectory overrides the config and state location, while ClientOptions.BaseDirectory sets
COPILOT_HOME. Public DeleteSessionAsync sends only the session id; it sends no per-session config
root. Read-only structure inspection found session directories under the old per-role roots and
none at the shared client root. Using one owned SDK root aligns creation with that public deletion
boundary. The existing owner still deletes only its acknowledged id and removes its exclusively
created descriptor only after deletion succeeds. No cleanup API/order, old-run adoption, internal RPC,
path-based deletion, config discovery, authentication storage or permission policy is introduced.
Public EmptyLauncher keeps its existing default state and descriptor placement and no-prompt surface.

Primary pinned sources: [tool filters](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/ToolSet.cs),
[metadata/RPC](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Generated/Rpc.cs),
[client filter/create/delete/environment](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Client.cs),
and [configuration types](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Types.cs).
These sources were read, not copied or executed. No new package or SDK surface is exposed publicly.

The initial synthetic requirements used this filter and ran **19 failed, 0 passed, exit 1** before
production changes, then **19 passed, exit 0**:

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~SourceQualifiedDiscovery|FullyQualifiedName~SharedSdkStateRoot" --logger "console;verbosity=minimal"
```

The fake runtime models an initially empty allowlist and source-qualified filtering. Separate
synthetic mutations establish rejection of unexpected final metadata and changed names; the model
does not claim to duplicate the native filtering implementation. A temporary-directory fixture stores
four generated session-id directories at SessionConfig.ConfigDirectory and resolves deletion at the
captured client BaseDirectory. It establishes composition/root equality and retained cleanup behavior,
not native deletion compatibility. Tests also keep descriptor directories distinct, callbacks blocked
through discovery/final reads, and cancellation/overflow/disposal unable to publish Prepared.

Final affected verification passed **45 tests, 0 failed, 0 skipped, exit 0**:

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~SourceQualifiedDiscovery|FullyQualifiedName~SharedSdkStateRoot|FullyQualifiedName~SafeDiagnostics|FullyQualifiedName~CompletedAuthOrMetadata" --logger "console;verbosity=minimal"
```

The full AHP command above passed **339 tests, 0 failed, 0 skipped, exit 0**, 19 seconds reported
duration. This preserves the 313-test baseline and adds 26 cases. All tests use synthetic SDK seams
or owned temporary Git/file fixtures. No actual SDK client/runtime/auth/session/MCP/host/model/UI,
old-run repair, solution-wide suite or new cross-platform run was performed. Independent correctness
and design reviews accept the six-path source increment with no remaining required findings. The
correctness reviewer also independently reran the 45 affected cases: all passed, 0 failed/skipped,
exit 0, 8 seconds. Native offered-tool and deletion compatibility remain coordinator-scoped
prerequisites, not established outcomes.

## Phase2a: native recorder and retained outbox

Built on reviewed native-observation contract fb96938. This is source/synthetic verification only;
the coordinator's earlier four-context no-model compatibility result does not establish this new
recording path. EmptyLauncher remains no-prompt and inference stays denied everywhere in this phase.

The public sequence is CreateAsync, then
StartRecordingAsync(IReadOnlyList<CodingRecordingBinding>, CodingEventSink, ct), then PrepareMindAsync
on each context using the same fixed private launch association. Bindings contain the original owned
handle, private launch and optional Task id; no arbitrary native-id/path/import/restore API is added.
All four distinct original handles and registrations must belong to one workspace. StartRecording
reserves the queue's sole consumer and waits for four canonical Applied SessionStarted receipts.
Source callbacks require that barrier, existing exact tool/auth readiness and a healthy recorder.
Wrong handle, changed association, cancellation, stopping or completed-task shortcuts cannot publish
capability. Startup cancellation is latched closed even if original receipts subsequently finish.

The early synchronous callback and the private bounded GetEventsAsync snapshot use one sanitizer.
Only native GUID/time, fixed kind and bounded independent correlations enter the queue: previous
event id, agent id, message/originating message ids, client/native turn ids, tool/parent-tool-call ids
and reported tool/MCP identity. PreviousEventId is chronological, not parent-agent ancestry. Missing
optional facts stay null, including a completed tool's name; no last-seen tool/turn is substituted.
Missing required GUID/time or a start whose reported native session disagrees with its owned handle
fails recording closed. No content, arguments/results, arbitrary event-type/error strings, stacks,
success/readOnly defaults or usage is captured. Unknown SDK classes become the fixed unsupported kind.

Starts use the Native+role/Task lifecycle grammar. Native turn/tool boundaries use the closed Native
raw-only variants, avoiding legacy delivery/Interaction markers. Messages, idle, error, abort and
native shutdown become HarnessObserved raw-only. Even a native tool named read_decision cannot
create a Packet/delivery or proposal effect through this recorder; those remain host-owned. No human
composer words or approval are manufactured. SourceId hashes the fixed workspace/logical/native
session scope and native event GUID, independent of content and arrival time. Live Seq remains zero.

One consumer exclusively creates and flushes each exact sanitized event to the owned
coding-event-outbox before invoking the host delegate. Duplicate native identities with identical
facts reuse the original event; changed facts or a second start identity for one role conflict.
The saved intent bytes and real private directory are checked again before posting/reposting.
Canonical receipt validation is shared with the existing file sink, with explicit Applied lifecycle/
file versus RawOnly native disposition. It verifies source/scope/content/basis and a positive matching
canonical sequence, then exclusively flushes the committed receipt identity separately from intent.

The original sink task is retained. A cancelled wait or unknown pending response never reposts it;
only a settled task/transport fault permits an explicit FlushRecordingAsync retry of identical
content. Invalid successful receipts, disk/intent corruption, missing facts and identity conflicts
are terminal/unconfirmed and cannot be repaired by reposting. There is no process-restart journal
loader, SDK session restoration, file rewrite, general recovery framework or second domain database.
Relate remains authoritative and the host delegate is the only store-writing boundary.

Cleanup disables capability first and continues native ownership cleanup despite recording failure.
It reconciles the still-owned public SDK event snapshot through the same sanitizer/deduplicator before
detach. The existing retained owner observes its original exact DeleteSessionAsync ACK and makes a
nonblocking notification with UTC time captured once at that actual ACK. That alone emits the canonical
SessionEnded origin=owned-delete-ack. Native shutdown remains raw. Repeated disposal cannot produce a
second end, and bridge/descriptor/session/runtime cleanup retains its prior acknowledgement rules.

RecordingStatus distinguishes AcceptedObservationsDrained (the accepted local queue was processed)
and ReceiptsConfirmed from NativeTailCompleteness, always "not reported". SDK disconnect may retire
callbacks without proving every native tail event was delivered; a snapshot cannot establish unseen
post-detach history. That unobservable limit alone does not fail confirmation of accepted observations.
Actual overflow, reconciliation failure, missing required facts, scope/conflict, disk or receipt
failure does make recording unavailable and blocks source capability. Native deletion/runtime
shutdown can still be acknowledged while accepted recording remains unconfirmed. Flush can inspect/
finish retained recording after disposal; it cannot revive native ownership or prepared capability.

Initial requirements ran **13 failed/0 passed**, then green. An additional immutable-intent regression
ran **1 failed/0 passed** because modified pending bytes could be reposted from memory; byte verification
now rejects that before the sink is invoked. Expanded cases cover all raw native kinds/correlations,
privacy, scope/sole-consumer binding, four-start/pending/cancel barriers, immutable retry, terminal
wrong receipts, missing native facts, snapshot overlap/failure, ACK-only ends and separate tail facts.
The overflow fixture holds one original raw receipt while filling the bounded queue; it uses no sleep
or scheduler-speed assumption. Existing source/readiness tests establish the new recording barrier
in setup rather than bypassing it; the legacy public empty-session tests keep their default behavior.

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~CopilotCodingRunTests.Recording|FullyQualifiedName~SourceQualifiedDiscoveryOverflow" --logger "console;verbosity=minimal"
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"
```

The pre-review focused command passes **27 tests, 0 failed, 0 skipped, exit0**, 7 seconds reported duration.
Pre-review full AHP verification passes **365 tests, 0 failed, 0 skipped, exit0**, 30 seconds reported duration:
the previous339 plus26 new cases. Tests use owned temporary Git/source/outbox fixtures and synthetic
SDK seams/pinned DTO parsing. No actual Copilot SDK client/runtime/auth/session, model, MCP/host,
Relate, UI, packaged-helper run, solution-wide suite or new cross-platform CI ran in this increment.
Both final independent correctness and design reviews accept this source-only phase2a. Actual HTTP/Relate/native recording,
arrival latency, inference/MCP permissions, Send/abort/drain and generated-source loop remain separate
coordinator-scoped acceptance; the product still needs the real human's exact composer words.

The independent design review identified an artificial-overflow defect in snapshot reconciliation:
feeding up to4096 historical rows synchronously into a smaller bounded callback queue could overflow
even for already committed identical events while the consumer waited for a receipt. A deterministic
small-queue/held-receipt regression ran **1 failed/0 passed** with ObservationOverflowed=true before
the correction. Live callbacks still use nonblocking TryWrite and fail closed on real overflow.
Only the app-owned asynchronous snapshot producer now awaits bounded WriteAsync with the shutdown
deadline, accounts for each accepted row and drains that accepted prefix through the same consumer
before the owner closes. It never skips by id alone: canonical duplicate/conflict checks are unchanged.
The prefix drain leaves space for the immediate original-delete ACK notification in synthetic and
native close paths. Deadline expiration marks recording unconfirmed while continuing every original
owner's cleanup. A held-receipt deadline case verifies all four delete attempts/ACKs and honest unknown
recording/runtime-wait status; its finally settles the original task and awaits retained recording work.
Healthy backpressure, actual callback overflow and deadline cleanup pass **3/3**, exit0. The final
recorder/overflow filter above passes **29/29**, 0 failed/skipped, exit0, 7 seconds reported duration.
The final full AHP command passes **367 tests, 0 failed, 0 skipped, exit0**, 30 seconds reported duration:
339 baseline plus28 new cases. Both final rechecks closed with no remaining required findings in the
eleven-path candidate. Correctness independently reran the29 focused cases with --no-build --no-restore:
29 passed, 0 failed/skipped, exit0, 7 seconds. No native SDK/auth/model/host/Relate/UI action or expanded
public API was introduced by this fix. Native recording compatibility, arrival latency and the model
loop remain open. The SDK materializes GetEvents before the4096-row check; the within-run dedup/outbox
also has no aggregate memory/disk quota. These limits are retained explicitly, without claiming an
SDK streaming bound or native-tail completeness.

## Phase2b: one retained execution per original role

Source-only candidate from reviewed phase2a baseline6c0ddf9. The coordinator's separate52-event
no-model recording proof is prior evidence; it did not exercise inference, permissions, Send or
generated source. This candidate has not run a native SDK client/runtime/session/auth/MCP/host,
model, UI or live source-tool call. Both independent final correctness/design reviews are closed
with no remaining required findings; this accepts bounded source behavior only.

The bounded public operation is ExecuteOnceAsync(OwnedCodingContext, instruction, ct), with historical
ExecutionStatus on that original handle. One run operation gate reserves exactly one original
attempt per role and only one active attempt overall. Admission requires the original owned context,
binding, both auth checks, exact-six final offer, four Applied starts and healthy recording. A failed
or uncertain admitted attempt cannot be retried, and poisons progression to another role. The
readiness diagnostics remain historical observations; InferenceEnabled requires the live lease.
It is false before the actual send boundary and after cancellation, revocation, overflow or close.

Every owned session fixes Capi.EnableWebSocketResponses=false. WebSocket opening is always denied;
this increment forwards HTTP only. The active inference handler validates the exact native SessionId,
request identity and typed-null ParentAgentId. A supplied AgentId must be valid and consistently
pinned; typed null stays unattributed under the scoped compatibility correction below.
AgentInvocationId and InteractionType remain independent bounded private facts, with the pinned
documented child classifications denied. HTTP actor identity is not equated to event/tool AgentId: the latter attributes a subagent,
and must be absent for accepted root source calls and execution correlations. No guessed model/MCP
prefix, native routing string or credential enters the closed SceneEvent payload or public diagnostics.

The handler forwards through the pinned base implementation with a copied request context and linked
cancellation. Ownership lasts through body EOF/disposal, rather than ending at response headers.
Revocation cancels original forwarding and disposes received bodies; a late header task retains its
owner until it actually settles. Source, HTTP and permitted MCP ownership must drain before healthy
progression. Response-disposal failure marks the attempt unavailable while releasing the retained
HTTP owner; it is not success proof. Fixed counts/report booleans expose no payload, header, identity,
path or native error string. HTTP facts and permission identities are bounded to4096 per attempt.

Native permissions allow only PermissionRequestMcp for the constant Mind bridge, one of its four
exact internal tool names, valid immutable ToolCallId, exact active native session and no program
tool ownership. A raw ManagedApprovalRequired=true always denies, including missing or benign
derived PromptRequest; ReadOnly and other recommendations cannot clear it. Other permission kinds
and mismatched/changed identities deny and revoke the attempt. Root native tool completion settles
the corresponding permission owner; child completion cannot. There is no human escalation or
auto-auth/approval path. The two enum/role-scoped source tools retain only their previously authorized
SkipPermission setting, with active execution admission added to their existing trusted invocation checks.

Application instructions use MessageSource.System and a generated stable ClientTurnId. The original
SendAsync task is retained and its returned submitted user-message id is kept independently of early
events. Exact root user MessageId+ClientTurnId and assistant OriginatingMessageId establish separate
correlation facts, even when observed before the send ACK. A later root session.idle is only session
quiescence, not request completion; pre-send/old/early idle, child response and mismatched identities
cannot establish the current correlation. No public field claims request-completed. The retained
observation window is bounded to4096 accepted unique native ids, and the unchanged recorder still
checks duplicate facts rather than allowing an id-only overwrite.
Reported native error/abort/shutdown while admission is active immediately makes execution
unconfirmed; later idle cannot repair it. Shutdown observed during the already-revoked planned
owned close remains an independently recorded cleanup observation.

Healthy completion revokes new inference/source admissions, drains original HTTP/permission work and
accepted immutable source writes, reconciles/flushes native recording, then closes only that original
owner. Exact delete ACK plus confirmed accepted receipts is required before another context can run.
The shared source workspace is not stopped after a healthy role, so Control/Fixer can follow. On
cancellation/fault, one original AbortAsync task and the original Send task remain retained through
bounded cleanup; a late ACK can become a historical fact but cannot restore capability. Already
accepted writes may finish their original receipt task. Queued/new writes recheck the lease before
filesystem mutation; no rewrite, undo, resend or next-context admission repairs uncertainty.
Runtime shutdown and NativeTailCompleteness retain the distinct phase2a meanings above.

The default execution deadline is2minutes and failure-drain budget8seconds; both are bounded settings
up to10minutes. Timeout cannot prove the original SDK request completed or stopped, even if owned
session deletion or runtime shutdown later acknowledges cleanup. This first boundary closes each role
after one send. Consequently Proposer cannot re-read R2 after human approval and remains truthfully
stale unless a later reviewed refresh is implemented. FindStale is unchanged; no synthetic delivery,
query exclusion, human sentence or approval repairs that product-loop limit. First native acceptance
is intended for Importer/Control only; full authored story acceptance remains open.

Pinned primary contracts consulted: [session send/abort](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Session.cs),
[request forwarding/context](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/CopilotRequestHandler.cs),
[permission and CAPI types](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Types.cs),
and [event correlations](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Generated/SessionEvents.cs).
The public SDK cannot supply a verified request-completion result through the supported SendAsync
surface. No reflection, generic RPC, new dependency, copied source or reference execution is used.

Initial requirements ran2red, then an expanded12-case selection ran12red→12green. Further behavioral
coverage includes early ACK ordering, late ACK after cancellation, synchronous completed-task
cancellation, disposal during send, immutable accepted-versus-queued writes, healthy role progression,
HTTP body/late-header ownership, actor separation, managed approval and exact MCP identities. A separate
throwing-response-disposal regression ran1red→green and closes a demonstrated owner leak.
Three parsed native error/abort/shutdown cases also ran3red→green: a later exact response/idle
previously masked those active-execution failures.

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~CodingHttpInferenceTests|FullyQualifiedName~CopilotCodingRunTests.Execution" --logger "console;verbosity=minimal"
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"
```

The initial frozen candidate passed40focused/407full tests. Independent reviews then required body
revocation, failure propagation, parent-only ancestry, uncertain-close and empty-read corrections.
The review requirements produced15red/7green; a stricter parent-only historical correlation assertion
additionally produced1red, and held Stream.CopyTo destination ownership produced2red/1green.
No sleep, actual runtime or scheduler-speed assumption is used in these regressions.

Each admitted body read/copy now retains an I/O scope through its actual completion, links caller and
lease cancellation and checks again after every underlying operation. Revoke prevents new I/O and
cannot settle a held operation by merely disposing its response. The content and stream copy paths
share the asynchronous copy rule; synchronous stream copy has the equivalent guarded loop. No bytes
are returned after a cancelled read; a destination write already admitted before revocation may
settle, but the original copy remains owned/unconfirmed until then and cannot report success. Empty
reads do not establish EOF. Unexpected forward/read/copy/native-cancellation failure revokes and
latches execution failure at this boundary; normal EOF and deliberate already-revoked cleanup do not
invent a new failure. Reported ParentToolCallId also prevents a response or MCP completion from
being treated as root work. Original owner cleanup uncertainty blocks healthy progression even when
its exact native delete ACK is independently confirmed; Deleted remains a truthful historical fact.

A final cancellation-admission regression ran1red→green. Native cancellation after the initial
token check could make Register invoke failure synchronously under the lease monitor, reversing the
attempt/status→lease lock order. Admission still reserves/retains the original owner atomically;
cancellation registration now happens outside that monitor, followed by the cancellation recheck
before any forwarding. The regression holds a concurrent status/event path and bounds/releases all
waits, proving progress without a leaked test task or a native process.

Final focused verification passes64tests,0failed,0skipped,exit0 (5seconds). Full AHP verification passes
431tests,0failed,0skipped,exit0 (34seconds):367prior cases plus64new. These are synthetic SDK seams,
pure pinned DTOs and owned temporary Git/source/outbox fixtures. No actual SDK/runtime/auth/session,
model, MCP/host/Relate, packaged helper, UI, solution-wide run or new cross-platform CI was performed
for phase2b. Both final independent reviews accept this exact source-only increment. Correctness
also independently reran64focused cases:0failed/skipped,exit0,7seconds. Native acceptance remains
separately coordinator-scoped; no actual inference, permission or generated-source result is claimed.

## Scoped typed-null HTTP actor compatibility

Source-only candidate on3f9a6f3 after the coordinator's first fresh generate attempt failed closed at
Importer HTTP admission. That attempt reported one denied HTTP request, matching mapped session,
and false actor/invocation/parent report checks, with confirmed abort/drain/recording/owned cleanup.
It produced no source/model output and no Control send. Those prior booleans combine missing and
invalid values: this candidate does not retroactively claim that the failed request had null fields,
was a model request, or had a known auxiliary purpose. That failed run is preserved, never retried,
resumed, adopted or reused. No native action was performed for this source correction.

Pinned1.0.31's installed XML and official [generated request contract](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Generated/Rpc.cs#L39862)
define AgentId as nullable: an agent trajectory supplies it, and requests outside agent context may
omit it. ParentAgentId is nullable for root-agent and non-agent requests; child trajectories such as
subagents/sampling supply a parent. SessionId is separately optional for session-scoped requests.
The [adapter](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/CopilotRequestHandler.cs#L1118)
copies the nullable typed values directly. Null is therefore unreported actor attribution, not root
attestation; the typed API cannot distinguish omitted JSON from explicit null. The exact documented
InteractionType identities conversation-subagent and conversation-sampling are denied, without
prefix, substring or invented-class matching. Other bounded classification values confer no authority.

Only this existing private coding route permits typed-null actors: original owned session, active
original send, HTTP, healthy recording/four Applied starts and verified fixed-six offer remain required.
Absent/foreign SessionId never passes. Present actor values must be bounded/nonempty/control-free;
the first valid reported actor stays pinned across intervening null requests, and a different supplied
actor rejects. Empty/whitespace/malformed actor values reject rather than becoming null. Any supplied
parent, including empty/invalid strings, rejects. Invocation identity stays independent and optional.
No actor is synthesized, and native event/tool AgentId, ParentToolCallId, controller System source,
ClientTurnId, submitted MessageId and assistant OriginatingMessageId behavior is unchanged.

The containment conditions are the existing factory and exact-offer guards, not caller metadata or
a public bypass flag. [Empty-mode client defaults](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Client.cs#L1047)
disable skills/file hooks/discovery features, clear installed plugins and default custom agents to
local-only. Constellate additionally supplies empty plugin/custom-agent/skill/hook/directory lists,
disables configuration discovery and exposes no arbitrary SDK creation/action surface. The owned
workspace starts fresh; enum source tools cannot create agent/plugin/hook configuration files. The
final [source-qualified filter](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/ToolSet.cs#L43)
has four fixed MCP identities and exactly read_source/write_source; every extra metadata identity,
including built-in spawn/shell tools, blocks preparation. This proves the application's offered
capability policy; opaque runtime internals remain trusted. Future child-capable configuration must
disable this compatibility policy and receive new attribution/permission review, rather than inherit
an unqualified grant. Permanent EmptyLauncher inference denial is unchanged.

CodingInferenceFacts adds only AgentIdValue/ParentAgentIdValue with fixed NotReported/Valid/Invalid
enum states. They describe the typed value's shape, not raw wire presence or authorization. They
contain no observed strings; existing booleans remain compatible. No ledger contract, SDK/RPC,
model selector, approval, credential, fallback or new dependency is introduced.

The SDK's [Send/event source](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Session.cs#L411)
returns the submitted message id separately from its queued event dispatcher; intercepted HTTP work
also runs asynchronously. No documented barrier orders user.message before HTTP admission. That
permits a callback-delay explanation but does not establish the failed run's cause, prove eventual
System user.message emission, or justify weakening correlation. The current exact gates remain.

Initial compatibility requirements ran8failed/6passed,exit1, before implementation. The corrected
selection also covers malformed/overlong actors, pinning across null requests, all supplied parent
values, exact documented child classes, wrong/unscoped sessions, revoked/unprepared admission,
secret-free typed states and unchanged no-child factory/exact-offer guards.

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~CodingHttpInferenceTests|FullyQualifiedName~CopilotCodingRunTests.Execution|FullyQualifiedName~ProductionOptionsKeepInferenceDenied|FullyQualifiedName~SourceQualifiedDiscovery" --logger "console;verbosity=minimal"
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"
```

Focused verification passes108tests,0failed/skipped,exit0,13seconds. Full AHP verification passes
449tests,0failed/skipped,exit0,34seconds:431baseline plus18new cases. Both final independent
correctness/design reviews accept this exact source-only correction with no required findings.
Correctness independently reran108focused cases:0failed/skipped,exit0,13seconds.
No actual SDK/runtime/session/auth/MCP/host/model/source-tool/UI or new cross-platform compatibility
run, failed-run mutation, solution-wide test or reference execution occurred in this increment.

## Permission denial diagnostics without policy changes

Source-only candidate on1c8805f. The coordinator's subsequent fresh attempt passed HTTP routing and
exact message/response/idle correlation, then failed closed with one MCP denial and no source
callbacks. Native ToolCalled showed both model-facing and raw MCP identities, but no native
permission payload was retained. That evidence does not establish the callback ToolName, managed
marker or cause of denial. The failed run and all files remain untouched; this increment runs no
native SDK/client/auth/host/model/tool/UI action and introduces no permission-name alias.

Pinned installed XML and [MCP request fields](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Generated/SessionEvents.cs#L13571)
describe ToolName as internal, separately from server identity/display name. They do not define an
equality to prepared metadata.Name versus McpToolName. [Permission dispatch](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Session.cs#L1181)
deserializes/passes the typed request; broadcast dispatch supplies separate session/program/prompt
context. No mapping or constructed prefix follows from that boundary. The raw typed
ManagedApprovalRequired marker remains authoritative for this MCP policy; true requires human
response and cannot be cleared by ReadOnly, advice, a title, Assisted assessment or derived prompt.

The existing permission allow predicate and immutable call-admission rules are unchanged.
CodingInferenceFacts adds McpRequests/McpAllowed and nullable LastMcpPermission. The closed reason
enum reports the first failed existing guard: inactive, managed approval, wrong kind/session,
program ownership, server/tool mismatch, invalid call id, changed/completed call identity or capacity.
None denotes an allowed evaluation. Independent fixed checks retain the historical admission/kind/
session/program/server facts, nullable raw typed managed marker, call-id value state and exact name
match counts. The snapshot is an observation at evaluation, not current permission or capability.

Only the four actual validated prepared MCP model-facing Names are copied privately after both
exact-six metadata checks agree; the two custom source names are excluded. The slot keeps one
read-only per-preparation association, and its original attempt takes an independent four-name copy.
Associations without exactly four distinct diagnostic names reject; later caller-array mutation cannot alter
the retained copy. No alias, NamespacedName, prefix construction or new metadata lookup is used.
RawToolMatches compares the existing raw allowlist, and PreparedModelNameMatches compares those
actual prepared names, ordinally. A model-name-only match still returns false and revokes the
attempt. The names themselves never enter the public facts, ToString, JSON, ledger or outbox.

All scoped counts/checks/reason publication occurs under the existing lease monitor. Callbacks,
revocation and cancellation registration remain outside it. No request object, args, prompt,
recommendation, title, raw kind, server/tool/call/session identity, path, payload or error text is
retained by diagnostics. A missing LastMcpPermission means no evaluation was reported. An entirely
inactive gate records only Run.Status.UnscopedPermissionDenials; it cannot assign that callback to
the previous role. Original execution facts and aggregate run count remain readable after disposal.
No store writer, public SDK/RPC/configuration authority, dependency or approval path is added.

Initial selected diagnostic requirements ran17failed/0passed,exit1, then17passed. Existing permission
tests now also check their denial facts without changing expected decisions. Added cases establish
pending retry versus completed identity/capacity, metadata-only/custom-name rejection through the
real run facade, unscoped counters, immutable copying and malicious scalar-only serialization.

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~CodingHttpInferenceTests|FullyQualifiedName~CopilotCodingRunTests.Execution" --logger "console;verbosity=minimal"
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"
```

The final focused command passes91tests,0failed/skipped,exit0,6seconds. Full AHP verification passes
458tests,0failed/skipped,exit0,36seconds:449baseline plus9new cases. Both final independent
correctness/design reviews accept this exact source-only increment with no required findings.
Correctness independently reran91focused cases:0failed/skipped,exit0,6seconds.
Actual denial diagnosis and any further permission-mapping amendment require separately
reviewed fresh-run evidence; no previous run is retried or adopted.

## Exact prepared MCP permission names

The coordinator's next fresh diagnostic attempt on6d22b7f failed closed with ToolMismatch,
RawToolMatches=0 and PreparedModelNameMatches=1. Active admission, MCP kind, exact session,
program scope and fixed server checks passed; the managed marker was null and the call id valid.
This establishes an exact permission-name match to one actual prepared MCP model-facing name
for that observed evaluation. It does not establish prefix rules or authorize managed approval.
The failed attempt remains untouched; this amendment runs no native SDK/auth/host/model/tool/UI action.

The approved compatibility predicate now accepts either an existing raw four-tool name or exactly
one of the original slot's four privately verified MCP model-facing names, using ordinal equality.
Both permission admission and ToolMismatch diagnostics share that single predicate. A successful
prepared-name evaluation reports None, raw matches0 and prepared matches1. No public fields,
protected contracts, SDK surface, tools or dependencies are added.

The existing preparation proof requires exactly six metadata entries: one per fixed server/raw MCP
identity and the two exact custom source identities, with six distinct bounded valid model names.
The ordered initial and final selections must agree before publication. Only the four MCP names
are copied privately into the original slot and independently into its original execution lease.
No later metadata lookup, alias, NamespacedName, prefix construction or cross-context association
supplies authority. Custom source names and absent, different, ambiguous or unvalidated associations
cannot supply the additional permission spelling. Preparation and active recording/lifetime gates
remain mandatory; historical metadata alone cannot authorize a callback.

Session/server/active/program/raw-managed/call-id/completion/capacity rules remain unchanged.
ManagedApprovalRequired=true always denies automatic permission, regardless of projected prompt
or other advice. Each call retains its actual wire (ServerName, ToolName) identity. Changing the
same call from raw to prepared spelling, or back, conflicts even when both spellings are permitted;
completion never reopens the call. Names never enter public diagnostics, ledger or outbox facts.

Failing-first requirements ran13failed/22passed,exit1 before the predicate change, then35passed.
Coverage includes all four raw and prepared spellings, immutable retained-name copying, exact
ordinal matching, wrong/absent/stale associations, both custom tools and NamespacedName rejection,
unchanged managed/session/server/program/call/lifetime gates, pending/completed wire-identity
conflicts, capacity and scalar-only privacy. Existing invalid/ambiguous initial/final metadata tests
remain in the focused selection.

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~CodingHttpInferenceTests|FullyQualifiedName~CopilotCodingRunTests.Execution|FullyQualifiedName~SourceQualifiedDiscovery" --logger "console;verbosity=minimal"
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"
```

Focused verification passes143tests,0failed/skipped,exit0,14seconds. Full AHP verification passes
485tests,0failed/skipped,exit0,37seconds:458baseline plus27new cases. The original full-suite
handle32673 was polled to terminal completion. Both final independent correctness/design reviews
accept this exact source-only amendment with no required findings. Correctness independently
reran143focused tests:0failed/skipped,exit0,14seconds; its original79278handle was polled terminal.
No solution-wide, fresh native, failed-run retry/adoption, cross-platform, model-source or UI
acceptance is claimed by these synthetic checks.

## Fixed execution failure diagnostics

The coordinator's fresh attempt after the prepared-name amendment stopped on a native session.error
before any MCP permission evaluation or source callback. HTTP admission and submitted-message
correlation passed, but no assistant response correlated. The existing failure latch kept the attempt
unconfirmed despite subsequent idle. Its omitted error payload cannot be reconstructed from the
sanitized outbox, so the cause remains unknown and that attempt stays untouched. This diagnostics-only
increment does not change permission, forwarding, failure-latch, recording, retry or cleanup decisions.

CodingInferenceFacts.Http reports response count and the most recently returned HTTP status, validated
to100–599; absent/invalid status is separate and never converted to a successful default. This is the
typed HttpResponseMessage status, not an assertion about original wire-field presence or successful
inference. HTTP error statuses are observations and do not add a new forwarding/retry policy.
The first locally observed unexpected fault keeps a fixed Forward/Body stage and Io/HttpRequest/
Cancellation/Other category. Body covers the owned response's open/read/copy/disposal lifecycle.
UnexpectedNativeCancellations counts native-token cancellation notifications while the lease was
still admitting. Deliberate prior revocation and its expected cleanup cancellations do not populate
those fault fields. Original owners, admitted reads, cancellation links and callbacks are unchanged;
diagnostic updates take only the existing lease monitor and invoke no callback under that monitor.

CodingNativeCapture converts SessionErrorData immediately into fixed enums, a validated nullable
HTTP status and actual typed-data-object presence. The seven exact documented ErrorType categories
and eight documented rate/quota ErrorCode examples have closed enum values; other bounded values
become OtherReported, malformed values Invalid and typed null NotReported. These are classifications,
not new retry/remediation or entitlement claims. The optional provider-defined fields are intentionally
not classified or retained. The source is the pinned SDK's
[SessionErrorData schema](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Generated/SessionEvents.cs)
and matching installed1.0.31XML; no SDK/reference source was copied.

Only this sanitized snapshot travels through the existing bounded in-memory observation path.
ExecutionStatus.NativeErrorCount counts accepted unique error event identities after BeginSend;
FirstNativeError retains the first snapshot. A missing/invalid required observation id/time still
follows the existing unavailable path. An early error is retained before SendAsync acknowledges;
SubmittedMessageMatches stays null until both the original acknowledgement and its existing bounded
originating-message identity are known, then reports equality. Existing SessionError/AssistantMessage
origin fields retain their original ledger mapping; no duplicate private identity is introduced.
That check is observational, never
permission or completion authority. Duplicate events and later errors do not replace the first error.
Facts remain inspectable after disposal. Native messages, stacks, codes outside the allowlist, provider
strings, URLs, request headers/body, tracing identities and SDK objects never enter these snapshots.
The closed ledger payload and immutable outbox format are unchanged; native errors remain raw-only.

The public ListModelsAsync source uses cached models.list separately from SendAsync. Its optional
catalogue policy and authentication/status observations cannot prove actual inference health,
entitlement or this failure's cause. No production model-catalogue API, fallback/model selection,
credential/auth action, permission expansion or protected-contract amendment is introduced.

Failing-first requirements ran27failed/1passed,exit1 with DTO shape present but behavior absent.
The planned-revocation case already passed. After wiring, one new test's next-context assertion was
moved before disposal to check execution poisoning rather than the separate disposed guard.
The first broader focused command passes171tests,0failed/skipped,exit0,14seconds; full AHP passes513tests,
0failed/skipped,exit0,37seconds:485baseline plus28new cases. Original full-suite handle43034 was
polled to terminal completion. The coordinator briefly requested excluding SessionError's existing
origin field, then withdrew that instruction after baseline inspection. The erroneous exclusion
expectation failed1test; this was not a product regression. Its temporary private-field change and
expectation were removed. The intended regression instead preserves both existing error/assistant
origins while proving new error diagnostic fields are absent from ledger payloads. Final focused
verification passes171tests,0failed/skipped,exit0,16seconds. Final full AHP verification passes513tests,
0failed/skipped,exit0,37seconds; original24631handle was polled terminal. Static comparison also
confirms Event serialization and the original origin switch are unchanged from a3bacdc.
Tests cover documented/unknown/null/malformed classifications,
response statuses, forward/body/copy faults, unexpected cancellation versus planned cleanup,
first-fault retention across a held body, early error/late ACK, later-idle failure, dedup, post-disposal
facts, scalar-only malicious-string serialization and unchanged ledger payloads.

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~CodingFailureDiagnosticsTests|FullyQualifiedName~HttpFailureDiagnostics|FullyQualifiedName~ExecutionNativeErrorDiagnostics" --logger "console;verbosity=minimal"
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~CodingFailureDiagnosticsTests|FullyQualifiedName~CodingHttpInferenceTests|FullyQualifiedName~CopilotCodingRunTests.Execution|FullyQualifiedName~SourceQualifiedDiscovery" --logger "console;verbosity=minimal"
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"
```

The source-only candidate awaits two independent code reviews. No actual SDK/runtime/auth/session/
MCP/host/model/source-tool/UI, solution-wide, cross-platform or failed-run reuse action was run here.
No native denial/fault diagnosis or fresh ordinary-task compatibility is claimed.
## Proposer evidence result observations

`BindProposerEvidence(originalContext, checkId, artifactId)` is a trusted application association
for the untouched original Proposer. The application must obtain those IDs from its confirmed
failed baseline Check and original importer Artifact. C does not look them up, register a new
session, send a prompt or grant any readiness/permission. Identical binding before the attempt is
harmless; changed IDs, foreign/non-Proposer handles, binding after an admitted attempt, deletion
or disposal are rejected. The existing slot/state lock makes binding atomic with attempt admission.

`CodingExecutionFacts.EvidenceRead` is null until bound. Its fixed states are NotReported,
AwaitingCompletion, AwaitingProposal, ConfirmedBeforeProposal and Unavailable. No expected or
reported identity, argument, evidence body, text, path, error or SDK object enters these public facts.
The binding and sanitized identifiers remain private to the original owned run. This observation
does not change execution, HTTP/MCP permission, failure-latch, cleanup or source-write policy.

The pinned SDK callback extracts only bounded identifier/boolean facts. A read start must identify
the fixed bridge and raw `read_evidence`, carry valid native call/turn identities and have an object
argument containing exactly one lowercase `check`. Completion must match that original call and
native turn, report Success=true and no Error, and contain an object Result.StructuredContent with
PascalCase Check.Id, Check.Passed=false and Artifact.Id matching the private binding. Known optional
Evidence fields may occur but are not retained. Unknown/duplicate property names, wrong case,
missing/invalid identity/verdict or a JSON string cannot provide proof. Content, DetailedContent,
MCP metadata and truncated text are never fallback parsers. No arguments or result bodies survive
sanitization. Typed null is required for native AgentId, parent-tool and program-tool attribution;
empty, malformed and reported ancestry cannot turn into absence after identifier sanitization.

Proof is evaluated over the existing bounded attempt observation order after the original Send ACK
supplies its submitted-message ID. It requires the matching root user MessageId and generated
ClientTurnId before evidence work. The read start/completion must share the reported native turn;
a later root turn in that same original send may propose. Completion must precede the first native
`propose_revision` start. It is not a timestamp-proximity join or a join to B's unrelated local
observation ordinal. Identical replay is harmless; conflicting sanitized event facts or reused call
identities make proof unavailable. Observation-window/queue overflow cannot retain successful proof.
Neither an early proposal nor later correct-looking facts repair a rejected chain.

The existing `CodingNativeCapture.Event` projection is unchanged. These private proof facts add
no field to SceneEvent, ledger or durable outbox. They remain historical after owned disposal;
process restart loses them. ConfirmedBeforeProposal describes an SDK-observed exact failed-check
result, not model understanding/use, durable replay proof or an independent client transport ACK.
The App must separately join the authenticated host's response-built facts and canonical proposal,
rule and source associations. Actual SDK structured-content availability is still unmeasured for
this feature; absence must remain unconfirmed rather than enabling a fallback or model retry.

This seven-path source/test/document candidate starts at e060e97 and awaits two independent code
reviews. Tests use pinned SessionEvent.FromJson and the existing controlled runtime/owned Git
fixtures, without an actual SDK client/runtime/auth/model, generated source, native UI or reference
execution. The initial36 requirement cases failed before implementation, then all36 passed. Extra
original-user/clientTurn coverage initially also removed the execution's own valid correlation;
that setup-invalid run was interrupted rather than weakening the protected quiescence guard. Its
retained testhost caused one subsequent build-lock failure and was stopped only after verifying
its exact owned test-output path. Those setup/interruption failures are not product regression
evidence. The corrected fixture restores execution correlation later while leaving evidence out
of that scope, which must still be rejected. The separate CI lifecycle-fixture investigation is
not changed by this feature.

Final focused result:39 passed,0 failed/skipped, exit0,14seconds test duration; the extra cases
cover original-user/clientTurn scope and valid metadata/text that must not become a fallback.
Full AHP result:552 passed,0 failed/skipped, exit0,59seconds test duration (513 baseline plus39).
Both original test handles were polled to terminal completion. No actual compatibility is claimed.

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~Evidence --logger "console;verbosity=minimal"
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"
```

### Required chronology corrections after candidate review

The initial proof candidate af5ed45 was committed for review, not accepted. Both independent source
reviews identified two required conservative-proof corrections: an unidentified/malformed native
start could hide the first proposal, and a completion without an original start could be ignored,
allowing later reuse of that call ID to look valid. Seven deterministic parsed-native cases
reproduced false ConfirmedBeforeProposal results (7 failed/43 passed). The correction distinguishes
unidentified starts from the known four Mind and two custom source identities, and refuses malformed
scope/identity, orphan completions, repeated completion/call identities and tool history before the
original matching user. The complete retained order stays rejected; later facts cannot repair it.
Known read_decision/list_decisions and custom source start/completion pairs remain supported. These
are proof-only decisions inside the existing helper, with no authority, failure-latch or Event change.
The final focused suite passes50/0/0, exit0,27seconds. Full AHP passes564/0/0, exit0,1minute7seconds
(553 after the separate fixture repair plus11 added chronology/known-tool cases). Both original
processes were polled to terminal completion. This correction awaits both independent final
re-reviews; it claims no actual SDK result availability or native/model compatibility.

The unrelated synthetic AHP lifecycle fixture is a separate test-only commit591e3f3. It proves a
fake reply failure cannot abandon the original client initialization, prearms and joins both init
tasks, and triggers the cleanup-claim case by closing the peer only after receiving the exact
original disposeSession request. Its1 red regression,2 targeted green,52 class green and553 full
green results do not identify the original Windows CI transport failure's cause. The deadline test
and all production timeouts/ownership guards remain unchanged. It is excluded from this proof patch.

## C7 fixed coding route and reported readback

This bounded source increment follows the accepted route-qualification replan recorded in
`docs/reviews/2026-11-16-copilot-route-qualification.md`. The completed catalogue query reports
the single candidate Enabled while canonical ToolCalls remains NotReported. Requiring that
optional field to be true was our selection rule, not a discovered SDK precondition. Keep the
unknown unchanged; neither catalogue eligibility nor this configuration proves entitlement,
free use, model/tool compatibility or which provider serves later tokens.

Trusted application input can opt in with `CodingRunLimits.ModelRoute = CodingModelRoute.Gpt6Luna`.
Default remains Default. Undefined enum values are rejected by the run constructor before owned
directories, runtime factory invocation or startup. The fixed mapping is internal and contains
only the literal `gpt-6-luna`; no arbitrary model string, picker, provider/account selection,
capability override, model switch, catalogue read or retry/fallback chain is exposed.

The private SDK session adapter maps the opt-in into SessionConfig.Model when creating each
fresh coding context. The shared EmptyLauncher/session factory is unchanged. Default coding
behavior leaves the model configuration alone and makes NO new model-readback call. For the
explicit route only, Prepare reads that original session's public pinned
`session.Rpc.Model.GetCurrentAsync().ModelId` after both existing authentication checks and
before bridge/offer preparation. It must equal the configured literal ordinally. Null, blank,
different/case-variant values and read faults reject generically at the fixed ModelReadback
diagnostic stage; no observed model ID or native error enters the public diagnostics.

The same owned operation gate and deadline cover the read. Cancellation, disposal and observation
overflow are checked after the awaited result, including synchronous cancellation/disposal inside
an already-completed fake result, before bridge work can advance. A failed/cancelled preparation
cannot be retried or admit execution. Existing original ownership, exact-ID cleanup, four committed
starts, exact-six offers, inference/permission leases and file/recording receipts are preserved.
Readback is a reported session-selection fact, not provider/token provenance or readiness to bill.

No private qualification harness is changed here. A later separately reviewed experiment may use
one fresh Importer send, with actual correlated tools, Applied source receipt, immutable bytes/full
hash and confirmed cleanup. It must stop on rejection or uncertainty without trying another route.
Other roles, source execution, human approval and the complete story remain separate acceptance.

### Source verification and limits

Tests use the existing controlled runtime, synthetic owned Git workspace/outbox and pure pinned
configuration helpers. No actual CopilotClient/runtime/session/auth/model/metadata, generated source
execution, native UI or reference project runs. The fixed mapping/configuration helper tests do
not claim the native runtime accepted the opt-in. This increment starts at main cda0381.

Meaningful behavioral RED, after the tests/scaffolding compile successfully:

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~CodingModelRoute" --logger "console;verbosity=minimal"
```

Terminal exit1:13 failed,2 passed,0 skipped,3seconds test duration/8.819seconds command. Assertions
expose missing opt-in mapping/readback, undefined enums accepted and missing/mismatched/faulted/
cancelled reads incorrectly preparing. Both already-preserved default cases pass. No compilation
failure is counted as RED. This was direct terminal output, chunk7b9317, with no yielded handle.

Corrected affected checks:

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~CodingModelRoute|FullyQualifiedName~SourceQualifiedDiscovery|FullyQualifiedName~ProductionOptionsKeepInferenceDenied|FullyQualifiedName~OwnsOneFreshGitWorkspaceAndStateAndCreatesOnlyAnExplicitlyEmptySession" --logger "console;verbosity=minimal"
```

Original65861 polled terminal, exit0:48 passed,0 failed,0 skipped,13seconds tests. This includes
21 route cases covering default/configuration mapping, invalid enum, reported match/mismatch,
pending/completed cancellation/disposal, private failure and existing auth/bridge/offer guards.
It also reruns relevant pre-existing discovery/auth/EmptyLauncher regressions. No production
source or test changes follow that green result.

Full AHP command (original64674 retained to terminal):

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"
```

Original64674 terminates exit0:585 passed,0 failed,0 skipped,1minute12seconds tests (564 baseline
plus21 new route cases). No original test handle remains running. The seven-path source/test/doc
candidate is frozen for independent correctness/design reviews; neither closure nor native
compatibility is claimed yet. Only this component report changes after the final green results;
no unchanged test is restarted for an observation timeout or documentation edit. Integrated/native
qualification remains required; source green is not admission.
