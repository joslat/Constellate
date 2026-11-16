# Production coding increment 1: owned contexts and source tools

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
and `PrepareMindAsync`; the run's recording setup below must commit all four starts first. There is no Send, prompt execution, resume, adoption, authentication, approval,
arbitrary file command or SDK/RPC object. `InferenceEnabled` is always false in this phase.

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
No phase in this increment can enable inference or send a message.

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
