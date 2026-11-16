# Live VS Code session-binding preflight

16 November 2026. Source inspection and passive catalogue reads only. No model prompt, session
creation, tool execution, chat/turn subscription, transcript read, hook activation or user
configuration change. This prerequisite does not establish a live Copilot recorder.

## Result

There is no proven universal conversion between MCP `vscode.conversationId`, an AHP session,
an AHP chat and Copilot's native hook session id. They are different identities. A trusted
connector can preserve the native MCP metadata separately from model arguments, but metadata
alone must never select or create session authority, even on a shared VS Code stdio stream.

The smallest initial bridge should bind one positively observed Copilot chat, in one authorized
workspace, to one private connector grant and an existing fixed `SourceRegistration`. The
connector's trusted binding chooses the host credential; incoming metadata only checks that
binding. Concurrent chats require separate grants or native per-call routing evidence before
multiplexing. No production mapper was added because the required live identity pair is unproven.

## What the primary source establishes

Paths below are relative to the read-only VS Code reference checkout named by
`references.local.md`. They identify inspected source, not a claim that every installed code
path was exercised. No reference source file was copied or executed.

| Surface | Exact construction and implications |
|---|---|
| Normal workbench MCP model tool | `mcp/common/mcpLanguageModelToolContribution.ts:271` passes `invocation.parameters` as arguments, while `invocation.context.sessionResource` and `invocation.chatRequestId` become a separate native context. Tool arguments do not supply that context. |
| Outbound MCP metadata | `mcp/common/mcpServer.ts:1388` starts with request metadata, then overwrites `vscode.conversationId` from native context when present, and similarly supplies `vscode.requestId`. The tool name/arguments and `_meta` are separate MCP fields. |
| Local chat conversation id | `chat/common/model/chatUri.ts:19-74`: the literal scheme is **`vscode-chat-session`**, authority `local`, path one base64url-encoded UTF-8 session id. `chatSessionResourceToId` returns the decoded id. Scheme spelling comes from `src/vs/base/common/network.ts:100`, authority from `chat/common/chatSessionsService.ts:420,484`. |
| Other conversation ids | The same `chatSessionResourceToId` returns `resource.toString()` for other resources. An Agent Host frontend URI therefore remains a complete URI, including an applicable chat-selector fragment/query. It is not simply its path id or an AHP URI. |
| Frontend to AHP session | `src/vs/platform/agentHost/browser/agentHostConnectionsService.ts:202-340` records backend resource, host authority and advertised provider. The ordinary frontend scheme is `agent-host-<provider>` for the ambient connection or `remote-<authority>-<provider>` for a remote. Explicit frontend aliases and backend `ahp-session` resources are supported. Scheme stripping alone loses recorded identity. |
| Host identity | `src/vs/platform/agentHost/common/agentHostConnectionsService.ts:22-75`: ambient authority `local` can itself mean a remote host in a remote editor window. Keep the authenticated host/connection identity; a `local` string or provider-looking URI is insufficient. |
| AHP chat ownership | `chat/browser/agentSessions/agentHost/agentHostChatOwner.ts:48-114` resolves ownership through that host's subscribed state or session records. `SessionSummary.chats` and `defaultChat` are authoritative catalogues. New chats may use opaque `ahp-chat:/<uuid>` URIs; older shaped URIs are not ownership proof. Chats can move. |
| Which chat a frontend selects | `agentHostSessionHandler.ts:2829-2871` resolves an explicit subagent query, a fragment matched to an advertised chat, or the recorded default chat. Do not discard a selector and accidentally bind a peer chat to the default. |
| Copilot backing identity | `src/vs/platform/agentHost/node/agentPeerChats.ts:10-35` separately records an exact chat's `sdkSessionId` in opaque provider data. `node/copilot/copilotAgent.ts:1532-1535` explicitly handles a backing SDK id differing from its owner session id. This private provider data is not a public AHP catalogue mapping contract. |
| Workspace and harness | `state/protocol/channels-session/state.ts:104-129,484-510` reports provider and optional working directories. Chat state/summary can override provider and restrict working directories. Check the effective chat scope against the app's authorized workspace, not `cwd` or a model-supplied path. Absence remains unknown. |

The first two path prefixes are `src/vs/workbench/contrib/`; the chat paths in the table share
that prefix. `state/protocol/...` is under `src/vs/platform/agentHost/common/`.

An additional trust limitation is explicit in `mcp/test/common/mcpService.test.ts:719-745`:
caller-provided `vscode.conversationId` metadata survives when native chat context is absent.
The implementation overwrites it only when such context exists. Therefore a proxy cannot infer
that an arbitrary received value was host-authored merely because VS Code launched the shared
stdio server. A native broker must attest the route, or the connector must already be restricted
to one bound chat and refuse unsupported origins. The presence of a known id is not attestation.

The workbench gateway does preserve its configured chat context: `src/vs/platform/mcp/node/
mcpGatewayChannel.ts:60-76` closes over `chatSessionResource`, and the workbench
`mcpGatewayToolBrokerChannel.ts:228-244` passes it separately to the tool. This is useful source
evidence for a native broker, not evidence that Constellate currently owns such a gateway or
that an arbitrary HTTP client's metadata is trusted.

## Native hooks are a separate correlation source

The [Copilot hook reference](https://docs.github.com/en/copilot/reference/hooks-reference)
documents camelCase `sessionId` and compatible PascalCase events with snake_case `session_id`.
Native `userPromptTransformed` receives `sessionId`, `cwd`, `prompt` and `transformedPrompt`.
Those formats do not document equality with a workbench URI or AHP chat resource.

Read-only AgentMemory inspection confirms that `CodingCopilotPromptHook` hashes the **raw native
hook string** as UTF-8 SHA-256 and sends `copilot:` plus the lowercase digest as its HTTP `session`.
It does not hash the MCP conversation id. SessionStart sends profile `{}` and cannot establish
session authority. The packaged helper's actual HTTP behavior is covered separately in
[AgentMemoryCompatibility.md](AgentMemoryCompatibility.md).

Copilot's SDK launch plan accepts an SDK session id and passes SDK hook input through its hook
converter. That does not prove equality with the logical AHP owner in every current runtime
shape. Do not read private provider storage or open transcripts to fill this gap. Obtain a
trusted native mapping or retain the hook/AHP identities as unlinked observations.

VS Code's [hook guidance](https://code.visualstudio.com/docs/agent-customization/hooks) also
distinguishes Copilot and legacy Local targets. Merely sharing hook filenames or selecting the
same model does not establish compatible payloads. Native Copilot Stop still has no automatic
remember support in the tested AgentMemory adapter.

## Passive installed-runtime evidence

Installed application metadata reports `1.147.0-insider`, commit
`944d79c5b914eea991cc9a92c5e08053e565f983`. Its workbench bundle contains the native conversation
metadata key, Agent Host scheme prefix and AHP chat scheme. Marker presence is not a live
MCP-call capture or proof that the inspected checkout and installed bundle are byte-identical.

The existing production read-only probe ran from the recorder worktree:

```powershell
dotnet src/Constellate.Recorder.Ahp/bin/Release/net10.0/Constellate.Recorder.Ahp.dll "$env:APPDATA/Code - Insiders" 0
```

With ordinary sandbox permissions it could see no endpoint and exited 1. With authorized access
to the user's published registry it exited 0: two live registry entries; one connection timed
out; the other negotiated AHP 1.1.0 and listed 34 sessions, three Copilot, no further page.
No watch or chat subscription ran.

A temporary, ignored Constellate-only probe under `Constellate.Recorder.Ahp/obj/session-binding-probe`
reused `LocalAgentHostRegistry` and `AgentHostReadClient` with **initialize/listSessions only**:

```powershell
dotnet run --project src/Constellate.Recorder.Ahp/obj/session-binding-probe/SessionBindingProbe.csproj -c Release -- "$env:APPDATA/Code - Insiders" "C:/git/joslat/Constellate"
```

This was a diagnostic scratch project, not a checked-in runnable command. Exit 0. Sanitized
output from the responding host:

```json
{"ProtocolVersion":"1.1.0","SessionCount":34,"MoreSessions":false,"CopilotSessions":3,"CopilotSessionSchemes":{"copilot":0,"copilotcli":1,"ahp-session":2,"ahp-chat":0},"WorkingDirectoriesReported":3,"LegacyWorkingDirectoryReported":0,"WorkspaceExactMatches":0,"ChatCataloguesReported":3,"DefaultChatsReported":3,"AdvertisedChats":3,"ChatResourcesReported":3,"ChatProvidersReported":0,"SessionMetaReported":3,"TurnSubscriptions":0,"PromptsSent":0,"IdentitiesPrinted":false,"TokensPrinted":false}
```

The workspace count compares canonical full local-file paths to the exact main checkout root;
it does not establish worktree membership, resolve symlinks or authorize another repository.
No current Copilot catalogue entry was positively matched to that root. Actual native hook ids,
MCP request ids, titles, paths, prompts, turns and credentials were not emitted or retained.

The following inspected source hashes make the source-level evidence identifiable without
claiming the reference checkout's Git state:

| File | SHA-256 |
|---|---|
| `chat/common/model/chatUri.ts` | `b81be4610efabb0992f20389a8d170e3d94c221fe2fbdf58c9d2f049959f5c9a` |
| `mcp/common/mcpServer.ts` | `50e8cd826191045e09748ce520a6fc8a87bffa7f3cc517df6d9f0d3abb2f385b` |
| `src/vs/platform/agentHost/browser/agentHostConnectionsService.ts` | `c506a996736e6f6928eee15d60349e23e16d23b91395b5d9956dbceb5fba6863` |

## Smallest proposed integration flow

Two possible sources of the initial observation need distinct verification:

- An app-controlled Copilot launch/native hook receiver can observe the runtime's SessionStart
  raw id and actual working directory. Its authenticated launch/connector configuration supplies
  the Copilot provider and authorized workspace; neither is inferred from the id or accepted
  from an arbitrary hook body. This can establish a native-hook Session once that private
  launch/receiver boundary is verified. Joining it to an AHP chat still requires an observed
  correspondence, rather than equating the raw id with an owner URI.
- If a later authorized preflight creates a chat through AHP, the app knows the requested
  workspace/provider from its own launch operation and must confirm acceptance through that
  authenticated host's returned/advertised session, chat membership, provider and working
  directories. Bind the actual advertised chat, not a URI manufactured from the requested
  session id. A created logical session is not automatically its backing SDK/hook session.

Neither launch path, private receiver setup nor live configuration/session-launch procedure was
executed or verified here. Passive discovery alone supplied no authorized Constellate chat.

1. Keep the first bridge local, Copilot, one explicitly selected default chat in the configured
   workspace. The app-owned connector authenticates to the published owning host, observes its
   provider, exact session/chat membership and effective workspace, and establishes the native
   frontend/backend correspondence. Unknown identity, provider or workspace means no binding.
2. Through an application-private control boundary, bind that observed tuple to one durable
   Constellate Session and a private connector grant. The tuple retains workspace, authenticated
   host/instance, provider, backend session, exact chat and any attested frontend alias. The
   ledger id may be opaque; do not truncate a native URI to the 256-character identifier cap.
   Do not expose registration or credentials as a model tool.
3. For the smallest initial B increment, materialize the actual-session `SourceRegistration`
   before starting the existing host. This preserves the current authenticated fixed-session
   dispatcher. Adding subsequent sessions can initially restart the host from an app-owned
   snapshot; live private registration can follow when justified. This is a proposal for B/init,
   not an API implemented here.
4. Give a trusted native connector a separate per-chat route/credential. Its route selects the
   session; the MCP tool schema still has no authority-bearing session/workspace argument.
   Validate any supplied metadata against the established native binding and reject mismatch,
   missing required context, aliases not attested by the connector, or an outside-chat origin.
   A workspace-wide stdio server can forward `_meta` unchanged, but must not mint authority or
   route among sessions from that field alone. Multiplexing requires native per-call attestation.
5. Use a different, app-authorized recorder grant for AHP lifecycle/file/word observations.
   Emit observed SessionStarted only after a valid binding. Reuse the existing host ingestion
   boundary; no direct store writer and no duplicate host-owned packet deliveries. Agent tool
   grants do not gain composer approval or trusted recorder capabilities.
6. Enable the published hook helper only after its exact raw SDK/hook id is bound to that chat.
   The expected helper HTTP session must be the approved `copilot:` hash of that raw id.
   A body session, matching `cwd`, or shared project bearer must not perform registration.
   If the identity pair cannot be attested, use the explicitly bound manual/tool floor and keep
   hook/AHP correlation unreported.

## Precise next evidence and tests

- Establish one real native frontend/AHP owner/chat mapping in an authorized Constellate
  workspace, then observe a metadata-bearing MCP call through the actual chosen connector.
  This assignment did not create the required session or invoke a tool.
- Prove the connector's caller and per-chat routing boundary. A shared stdio process with
  arbitrary metadata is insufficient; use a native context-bound broker or separately scoped
  transports. Confirm that installed Copilot actually traverses that path rather than assuming
  every SDK-launched MCP server receives workbench metadata.
- Obtain trusted evidence connecting a native hook raw id to the exact AHP chat. Account for
  default/peer chats, SDK backing ids, opaque resources and moves; keep unsupported cases closed.
- B/init must implement the private bootstrap, credential delivery/revocation and restart or
  registration lifecycle. Existing HTTP/MCP registrations remain unchanged in this increment.
- Required regressions: forged arguments and `_meta` cannot choose another chat; metadata
  without native context cannot bind; wrong host/workspace/provider/peer selector fails before
  store lookup; reconnect/restart retains one Session; movement/alias changes revoke or rebind
  explicitly; an unbound hook hash cannot issue a packet; no token or native text reaches logs.

No production C# changed, so no new unit tests or broad solution tests ran. The existing helper
acceptance remains separately verified. Live mapping, native hook execution, live MCP metadata,
latency and complete Copilot capture remain unrun. No B API, contract, configuration, reference
checkout or Git state was changed by this preflight.

The later authorized one-attempt launch is recorded separately in
[OwnedSessionPreflight.md](OwnedSessionPreflight.md); its uncertain result does not change this
passive preflight into a successful live binding.
