# Private single-session MCP bridge

B's six-file increment in .worktrees/mind-host adds an executable stdio proxy to the existing
HTTP MCP host. It advertises/forwards exactly the four approved tools; it creates no registration,
store, model or native session. Host's fixed bearer registration remains the authority. Private
descriptor fields identify an already granted session; caller metadata is only an inconsistency
check. A trusted launcher must positively observe and restrict the connector to that single chat.

Coordinator/root performed independent correctness inspection of descriptor parsing, literal
loopback-only endpoint policy, secret/environment handling, redirect/proxy refusal, tool allowlist,
result/error preservation, cancellation and EOF/process cleanup. No material findings in this
bounded transport increment. Scope validation stays in the existing host; the bridge adds no
approval or registration surface. The SDK's serverInfo result rewrite was caught by the author's
initial failing test and corrected by retaining the upstream ServerInfo.

Author ran the whole Host suite:66 passed,0 failed/skipped. Root independently ran:

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~StdioBridgeTests
```

Exit0;14 passed,0 failed/skipped. Tests start actual stdio children and HTTP MCP clients, assert
all four exact results/errors, reject malformed/unregistered/nonloopback bindings, prove caller
metadata cannot select a session, propagate cancellation and observe clean stdin-EOF exit.
The narrow fixed-result store probe establishes transport behavior; real-ledger business behavior
is covered separately. Host remains reference-buildable by App despite OutputType=Exe.

Independent design reviewer contract_event_review found no material issues: descriptor parsing,
proxy lifetime and CLI remain cohesive, SDK owns framing, AgentTools.Definitions avoids duplicate
tool knowledge, and the host retains scope/domain behavior. Both reviews close this transport
slice. Implementation6411184 is integrated. Not run: live Copilot launch, native identity attestation, Ctrl+C, macOS/Linux bridge
process execution. The earlier cross-platform CI run predates these files.
