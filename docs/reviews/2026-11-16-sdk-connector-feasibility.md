# Session-scoped SDK connector preparation

Read-only analysis by plan_scope_review against installed GitHub.Copilot.SDK1.0.31 XML and official
pinned sources. No implementation, SDK/runtime/session/model/tool action, global configuration or
UI ran in this analysis. Positive SDK binding remains unproven after the first measured empty probe.

The public session facade offers `session.Rpc.Mcp.StartServerAsync(string serverName, object config,
CancellationToken)`, plus ListConfiguredAsync, ListToolsAsync, IsServerRunningAsync and StopServerAsync.
The installed documentation explicitly describes StartServer as session-scoped and ephemeral, reaped
with that session, without changing persistent mcp.config entries. Detach/resume is unnecessary.
ListAsync can start servers on a cache miss; do not treat it as passive discovery. Start/reload/
restart operations may launch children. Actual runtime compatibility remains untested.

The next bounded component should perform this ordering on the existing verified owned handle:

1. Positively verify the newly acknowledged empty session. Caller metadata never supplies authority.
2. Create its fixed B SourceRegistration, then start the host; no dynamic registration API is needed
   for this first one-session connector check.
3. Write a private descriptor, with the credential only in the bridge's child environment. Omit
   optional vscode.conversationId: an SDK SessionId does not attest a VS Code conversation identity.
4. Start one constant bridge server with explicit stdio command/arguments/workspace and only the
   four approved tools; verify that named server and its tool catalogue.
5. Stop that named server, delete only the acknowledged owned session and finish retained runtime
   cleanup. Serialize launch with cleanup, retain uncertain completion and do not retry/adopt.

The pinned create request already selects direct environment values. Stdio fields are type, command,
args, env, cwd and tools. A redundant environment-mode transition is unnecessary for this freshly
SDK-created session. Keep SDK objects private; expose the bounded owned operation rather than RPC.

For the first compatibility check, retain AvailableTools=[], denied inference, UseLoggedInUser=false
and UserNotAvailable permissions. Initialize and tools/list can prove attachment without any prompt
or tool execution; assert exactly four tool names, unchanged ledger events after baseline and owned
cleanup. Connecting MCP does not prove that a model was offered or used a tool. A later reviewed
transition may use typed Options.UpdateAsync with availableTools; Tools.SetAsync configures custom
external tool definitions rather than MCP/tool permission filtering.

Initial binding is historical evidence. MCP startup may add system events, so the initial strict
empty-history predicate must not become a continuing emptiness assertion after intentional attach.
The full live loop still needs four fresh chats in the intended task workspace, actual independently
observed file versions/checks, exact human composer words, and a saved recording. This one-session
compatibility proposal is a prerequisite and does not replace that acceptance.

Primary sources: [pinned Client.cs](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Client.cs),
[pinned Types.cs](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Types.cs), and the installed
SDK1.0.31 XML for SessionRpcMcp/StartServerAsync and typed options. No private API/reflection or copied
SDK implementation is proposed. Apply the package/runtime licensing disclosure in docs/reuse.md.
