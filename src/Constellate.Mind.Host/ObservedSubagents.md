# Trusted Claude hook observations

This adapter serves the SG1/SG2 observed-session-group contract. A group is a derived observer
scope, not a workflow or proof of immediate spawning. Start/stop describe response observations;
they grant no child tools, deliveries, files, approval, success or process-lifecycle claim.
The checkpoint launcher's hooks-disabled and parent guards are unchanged.

## Trusted setup and wire

The application supplies a distinct bearer registration:

```csharp
var observer = new SourceRegistration(token, observerOwner, canonicalRootSession, HarnessId.ClaudeCode)
{
    SubagentObserver = new ClaudeSubagentObserverBinding(nativeRootId, observerAttachedAt)
};
await using var host = await MindHost.StartAsync(store, new(workspace, [observer, lifecycleSource]));
```

The native root and actual observer-attachment time are trusted application configuration,
retained with the original capture across retry/reopen. Recalculating attachment time conflicts
with the original group intent. The observer has Capabilities.None and CanUseTools=false; its
configuration is rejected on a model/tool, sessionless, other-harness or external-event source.
The ordinary public capability mask still rejects Runs. Observer credentials stay with the
trusted hook helper, outside model/child environments; the Recorder owns and tests that delivery.

POST /hooks/claude/subagents accepts exactly invocationId, nativeRootId, event, nativeAgentId,
observedAt, plus optional agentType on SubagentStart only. Event is exactly SubagentStart or
SubagentStop. Identifiers use contract bounds; observedAt is non-default with explicit offset.
Unknown/duplicate fields, transcripts/paths, Run/Member IDs, EventContext and protocol-authority
fields fail. Registered native-root equality is checked before any store access. This is not a
SceneEvent ingress or generic RPC. The trusted Recorder creates a durable invocation ID and
immutable sanitized body before sending; retries reuse it, later identical observations do not.

Every successful response is exactly lower-case {group,observation}, each containing its actual
Applied RecordedEvent. Group is the original RunStarted receipt. Host validates canonical content,
time/offset, normalization, SourceId/sequence/receipt and disposition before returning success.
No native transcript or original hook body is retained by Host or added to events.

All IDs use the existing host length-prefixed UTF-8 SHA-256 convention: concatenate each part
as byteCount:part, hash and encode lowercase. Given W=workspace, O=observerOwner, S=registered
canonical root session and N=nativeRootId:

| Identity | Prefix and ordered parts |
| --- | --- |
| Group | host:subagent-group: + hash(W,O,S,N) |
| Member | host:subagent-member: + hash(W,O,S,N,nativeAgentId) |
| Group SourceId | host:subagent-attached: + hash(W,O,S) |
| Observation SourceId | host:subagent-hook: + hash(W,O,S,invocationId) |
| End SourceId | host:subagent-closed: + hash(W,O,S) |

Observation identity intentionally excludes kind/body, so changing a retried invocation conflicts.
Group open uses the stable actual attachment time and the exact derived intent. A per-registration
gate serializes first starts. Group and member writes are separate existing RecordAsync calls;
the group receipt can remain confirmed if a later member write fails. There is no claim of a
two-event transaction. The real Store owns atomic child/membership/ownership/closed-group checks.
Lost responses repeat the same intents and recover actual canonical receipts; no model is retried.
Stop never opens a missing group or emits a member start. Zero active members does not close it.

Only the application calls ObserveSubagentRootClosedAsync(observer,actualRootClosedAt,ct) after
positive original-root closure. Use the exact registration object supplied to that host. It
recovers or records the stable observer attachment and then records the fixed RunEnded intent,
even if no child was observed. An empty derived scope claims no child spawn; its durable end
prevents queued or later new starts, including after restart. Already committed invocation
retries still recover their immutable receipts. Retry must retain the original close time.
No HTTP hook/model operation can end the group. The nullable return type is retained for API
compatibility; a successful trusted-root closure normally returns the actual RunEnded receipt.

Every projected Run payload has runProtocol:"observed-subagents-v1". Per-event Runs|HostIdentity
authority and RunEventBinding are constructed in process from the trusted registration and
derived IDs. Generic /events receives neither binding nor Runs, including for this observer.

## Replay

Application-only RecordingReplay reconstructs a RunEventBinding only for explicitly Applied,
structurally valid, Observed recorded Run observations. Raw-only records have only their existing
restricted authority and never upgrade. Historical Run-bearing payloads without the discriminator
remain raw; authored input does not implicitly receive new Run binding. This restores read-only
presentation under replay ownership, not original operational observer authority.

## Verification and integration handoff

Initial fake-store behavioral RED:

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --filter 'FullyQualifiedName~ClaudeSubagentObservationTests|FullyQualifiedName~AppliedRecordedRunRestoresOnlyItsExplicitTrustedBinding|FullyQualifiedName~PublicRegistrationCannotGrantComposerReplayOrHostPrivileges' --logger 'console;verbosity=normal'
```

Original74523 terminates exit1:5failed,1passed,0skipped,1.2173s. The route is absent (404 instead
of observer-only denial), and all four Applied Run variants lack replay binding. Restore/build
succeeded. After implementation original61658 passes46/0/0,exit0,1.8025s with focused fake stores.

The expanded managed-only classes are inspected to contain no native process/Relate launcher:

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --filter 'FullyQualifiedName~ClaudeSubagentObservationTests|FullyQualifiedName~RecordingReplayTests|FullyQualifiedName~HostFlowTests|FullyQualifiedName~ComposerHarnessTests|FullyQualifiedName~HelperAdapterTests|FullyQualifiedName~EvidenceReadObservationTests' --logger 'console;verbosity=normal'
```

Terminal exit0:115passed,0failed,0skipped,2.3972s. Tests cover actual loopback HTTP authentication,
derived scope, canonical receipt validation, recurring notifications, original-invocation conflicts,
concurrent starts, reopen/stable attachment, missing-start stop, controlled store/ACK failures,
in-process-only close and raw/Applied replay. ObserverPort is a narrow receipt-boundary probe
over the existing test ledger, not the real SG2 graph projector. Controlled rejection tests do
not establish actual Store membership/closed-group isolation. Native model/hook qualification,
real Relate/full Host and App tray/render acceptance have not run in this worker increment.

The required no-child root-close repair is verified with only this managed fake-store class:

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~ClaudeSubagentObservationTests --logger 'console;verbosity=normal'
```

Before the production change it terminates exit1:31passed,3failed,0skipped,1.8759s. Empty-group
close/reopen returns no receipt, and a start deterministically queued behind held closure is
accepted. After the stable group append before RunEnded, the same class terminates exit0:
34passed,0failed,0skipped,1.9217s. The probe models only the durable closed-group guard and
keeps original-invocation idempotency ahead of it; these tests do not replace actual SG2 Store
projection/reopen evidence. An earlier sandboxed build failed on the Avalonia telemetry log
permission before tests; that setup failure is separate from the successfully built runtime RED.

Root's combined test can add a test-only Hooks reference to Host.Tests, seed a controlled actual
root SessionStarted through a separate Lifecycle source, then pass the public observer setup
above to MindHost. Run the Recorder's protected outbox/client against its loopback endpoint,
reopen with identical binding metadata, and restore the returned canonical recording into an
empty replay-configured Relate store. This uses existing public APIs; no extra fixture framework
or Hooks-to-Host production reference is needed. Root owns that real runtime after the Store
agent releases its exclusive native lease. No model/UI/reference execution is claimed here.
