# B MCP bridge: separate connection negotiation metadata

Author contract_design_review, mind-host worktree based on6ad5d72. Exactly three files changed:
StdioBridge.cs, StdioBridge.md and StdioBridgeTests.cs. Correctness contract_tool_review and
design lifecycle_design_review accepted the frozen increment with no required findings.

## Evidence and correction

Windows CI43847326248/job133230649735 fails the696-test checkpoint in the stdio exact-result
comparison. Expected includes an io.modelcontextprot... metadata entry, actual is null at position
663. xUnit truncates the key/value; the original exact field and runtime negotiation are unconfirmed.
macOS133230649725 and Linux133230649197 both pass all11 suites/696 tests,0 failures/skips.

Pinned MCP2.4.0 source shows default clients independently negotiate/probe protocol versions and
can fall back on probe timeout. Modern2026-07-28 responses may contain SDK serverInfo/resultType
stamps that legacy2025-11-25 responses omit. A deterministic mixed-version fixture reproduces
the same envelope mismatch at position663, with expected/actual reversed:1 failed/1 passed.
This establishes an invalid whole-envelope comparison assumption, not the original CI's full key.

A fixed legacy HTTP peer then exposes a real forwarding defect: downstream modern SDK request
metadata reaches the upstream connection unchanged, selecting an unsupported protocol version.
Both success/error fixtures fail with UnsupportedProtocolVersion before the production correction
(2 failed/14 passed). The bridge now clones the size-checked parameters and removes exactly four
SDK-owned per-connection keys: protocolVersion, clientInfo, clientCapabilities and logLevel in the
io.modelcontextprotocol namespace. The upstream SDK regenerates its own negotiated envelope.
Arguments, every application/advisory/turn/call metadata key, similarly prefixed extensions and
result metadata remain intact. Caller objects, fixed four-tool routing and private bearer/session
authority are unchanged. No metadata grants authority.

The original full-result comparison now explicitly pins both compared connections to2026. Mixed
version cases separately assert exact business/error/structured content, forwarded arguments and
every non-stamping metadata key, plus the expected SDK result additions. Metadata is not broadly
suppressed to make equality pass.

## Verification and reviews

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~StdioBridgeTests"
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore
git diff --check
```

Author focused16 and fullHost68 pass,0 failures/skips, exit0,4seconds each. Stale worktree dependency
assets first required restoring the existing pinned dependencies; no dependency/version changed.
Correctness independently reran16 focused with --no-build --no-restore: exit0,4seconds. Both
reviewers inspected source/whitespace; no required findings. No Copilot SDK session, model, UI or
reference-project execution ran. Ordinary controlled MCP/stdio/HTTP/Relate tests did run.

Commit0ef9e4c is integrated alongside the reviewed native contract in e084a55. The coordinator's
`dotnet test Constellate.slnx -c Release --no-restore --verbosity quiet` exits0:754 passed,
0 failed/0 skipped in all11 suites, including69 Host cases. Fresh CI is required before claiming
the Windows incident resolved. Earlier native
Relate access violation remains a separate unexplained incident.

Fresh CI43852609553 atbbe884d now passes all11 suites/754 tests,0 failures/skips, on
Windows133248730465, macOS133248730784 and Linux133248731029. Dashboard freshness also passes.
This is a new-source three-platform pass after the reviewed forwarding/fixture correction, not
a blind rerun. It does not recover the original CI's truncated metadata key or prove that exact
negotiation path; the deterministic regressions remain the evidence for the corrected mechanism.

Primary pinned policy: [McpSessionHandler.cs](https://github.com/modelcontextprotocol/csharp-sdk/blob/4cbf42ef107763f0bc75c358af8cb2dfe47a769a/src/ModelContextProtocol.Core/McpSessionHandler.cs#L506),
[server result stamping](https://github.com/modelcontextprotocol/csharp-sdk/blob/4cbf42ef107763f0bc75c358af8cb2dfe47a769a/src/ModelContextProtocol.Core/Server/McpServerImpl.cs),
[client negotiation](https://github.com/modelcontextprotocol/csharp-sdk/blob/4cbf42ef107763f0bc75c358af8cb2dfe47a769a/src/ModelContextProtocol.Core/Client/McpClientImpl.cs).
