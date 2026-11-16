# One-session stdio bridge

This application-private bridge uses the existing MCP C# SDK 2.4.0 to forward the four approved
agent tools to an already-running MindHost. It starts no store, model or session and has no
registration, approval, recorder or helper route. Application references to Mind.Host remain valid.

The trusted launcher must first observe and authorize one native chat and create its fixed
`SourceRegistration` in MindHost. It owns the private transport/process and must restrict it to
that chat. A descriptor or a matching metadata string is not evidence of native ownership.
Live launcher/session mapping and configuration generation remain separate, unverified work.

The launcher writes this lower-camel JSON to an absolute private path outside the repository,
or beneath an ignored private directory such as `.relate/`:

```json
{
  "version": 1,
  "endpoint": "http://127.0.0.1:PORT/mcp",
  "grantId": "opaque-launcher-grant",
  "workspace": "bound-workspace",
  "session": "opaque-constellate-session",
  "tokenVariable": "CONSTELLATE_PRIVATE_BRIDGE_TOKEN",
  "conversationId": "optional-exact-attested-native-conversation-id"
}
```

`grantId`, `workspace` and `session` identify the launcher's one existing grant; they are never
sent as registration or tool arguments. The configured bearer registration supplies authority.
The launcher supplies the credential only in the named child environment variable. Inline tokens,
unknown fields, missing bindings and DNS/nonloopback endpoints are rejected. Endpoint must be
literal loopback HTTP with exactly `/mcp`, without user info, query or fragment. Redirects and
environment HTTP proxies are disabled. No credential is a command argument or diagnostic.

```powershell
dotnet src/Constellate.Mind.Host/bin/Release/net10.0/Constellate.Mind.Host.dll bridge --connection ABSOLUTE_PRIVATE_PATH
```

Only `read_decision`, `list_decisions`, `read_evidence` and `propose_revision` are advertised and
forwarded. Argument validation and scope remain in the host. Results, application errors and SDK
server-origin metadata pass through unchanged; cancellation propagates across stdio and HTTP.
Optional `vscode.conversationId` metadata must exactly match the descriptor's attested value;
a supplied value without that binding is refused. Matching it never selects or creates authority.
Other metadata is advisory. A shared workspace-wide MCP stream must not use this bridge to route
among chats. Missing metadata is acceptable only under the trusted launcher's single-chat boundary.

Stdout is MCP only. Startup failure emits only `bridge_start_failed` to stderr and exits 1;
invalid CLI usage prints a fixed usage line and exits 2. Stdin EOF or Ctrl+C closes the bridge and
upstream client without stopping the app-owned host. No init/config generator is included.

Transport acceptance uses actual stdio children and the real loopback HTTP/MCP host with a narrow
fixed-result port probe. It proves forwarding, literal result preservation, rejection, cancellation
and cleanup; it does not establish a live Copilot launch, native metadata attestation or ledger
business behavior. Real-ledger checkpoint acceptance is covered separately.
