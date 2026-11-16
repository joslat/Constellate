# Experimental strict quota source

This slice reads original quota JSON so omitted SDK value-type fields cannot become reported
zeroes. It uses public GitHub.Copilot.SDK 1.0.31 runtime ownership and its bundled runtime 1.0.109.
It is not a verified live gauge, UI comparison, session-cost attribution or whole-track acceptance.

`StrictCopilotQuotaReader.ReadOwnedAsync(absolutePrivateStateDirectory, cancellationToken)` owns
one SDK client using `RuntimeConnection.ForTcp(port: 0, connectionToken: randomSecret)`. The SDK
delivers this transport secret to its child through the environment. The reader opens only
literal 127.0.0.1 at that owner's public `RuntimePort`; callers cannot supply another host, port,
RPC method, GitHub token, session or model. The state directory is application-private; existing
configuration is never overwritten. SDK lifetime remains responsible for its runtime process.

The additional connection sends only `connect` with its transport token, followed by
`account.getQuota` with an empty object. It accepts JSON-RPC 2.0 results correlated to those two
request ids. The experimental compatibility policy requires an explicit successful acknowledgement,
protocol 3 and runtime version 1.0.109. No unauthenticated legacy fallback is allowed. A different or
incomplete acknowledgement fails closed. After the initial source/test review, the coordinator's
single owned-runtime probe accepted this pinned handshake and returned three validated windows.

Messages use UTF-8 bodies and ASCII `Content-Length: N\r\n\r\n` headers, where N is the byte count.
Headers are bounded to 4 KiB, bodies to 64 KiB, JSON depth to 16 and unsolicited messages to 32 per response.
Duplicate JSON members/headers, invalid UTF-8, invalid lengths, truncation and wrong response ids
fail closed. Reverse requests receive method-not-found; notifications are discarded without logging
their text. No session, permission, model or general-purpose RPC interface is implemented.

The strict parser requires original `entitlementRequests`, `usedRequests`, `remainingPercentage`,
`isUnlimitedEntitlement`, `overage`, `overageAllowedWithExhaustedQuota` and
`usageAllowedWithExhaustedQuota` fields with their correct types and valid bounds for every window.
Integer counts stay Int64. Up to 32 nonempty quota keys are preserved literally; bounded extension
members do not authorize anything. `resetDate` may be absent/null; a supplied value must be a valid
timestamp and remains the source's reported value. Any invalid window rejects the entire reading
instead of silently dropping it. Only then is `FieldPresenceVerified=true`.

This proves field presence, not the source's freshness or reset semantics. The existing expired
window guard remains. `AccountScope` stays null, so account deltas remain unknown. A runtime token
or lifetime is not an account identity. The SDK's typed diagnostic reader continues to leave field
presence unverified; no values are reconstructed from its defaults.

Runtime startup and quota protocol requests share a 10-second internal budget. The quota socket
closes before public SDK disposal completes its separate owned-process shutdown; ten seconds is
not a wall-clock guarantee for cleanup. The pinned SDK supplies graceful shutdown and process-kill
fallback, so this adapter does not duplicate that lifecycle. Caller cancellation propagates after
cleanup. Deadline, protocol, state-directory access, SDK construction and cleanup failures produce
an unavailable reading without source text, tokens or native diagnostics. A relative state path
remains invalid input. A pre-cancelled call throws before state creation or SDK construction.
The internal owner seam exists only to test lifetime against synthetic loopback sockets; it is
not an external route.

The coordinator ran this command once after initial source/test review from the budget worktree:

```powershell
$quotaStrictState = Join-Path (Get-Location).Path ('.relate/quota/strict-' + [Guid]::NewGuid().ToString('N'))
$quotaStrictJson = & dotnet run --project src/Constellate.Budget -c Release --no-build -- --read-copilot-quota-strict --state-directory $quotaStrictState
$quotaStrictExit = $LASTEXITCODE
$quotaStrictResult = $quotaStrictJson | ConvertFrom-Json -ErrorAction Stop
[pscustomobject]@{
    ExitCode = $quotaStrictExit
    Available = $quotaStrictResult.Available
    FieldPresenceVerified = $quotaStrictResult.FieldPresenceVerified
    WindowCount = @($quotaStrictResult.Windows).Count
    AccountScopeReported = -not [string]::IsNullOrEmpty($quotaStrictResult.AccountScope)
} | ConvertTo-Json -Compress
```

The structural-only output reported exit 0, Available=true, FieldPresenceVerified=true,
WindowCount=3 and AccountScopeReported=false. The command held quota values in memory and emitted
only that structural summary. No session or model request was made. A subsequent elevated read-only
process check filtered `copilot-runtime.exe`/`copilot.exe` to executable paths within this budget
worktree and reported OwnedQuotaRuntimesRemaining=0. The public failure-boundary fix was verified
synthetically afterward; no additional quota request was needed or run. Successful CLI output labels
field presence separately from unverified account continuity/reset semantics and comparison with
Copilot's own display. Failure prints no substituted allowance values.

Primary evidence: the pinned public [connection API](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Types.cs)
and [client implementation](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Client.cs), plus
the installed 1.0.31 XML documentation for RuntimePort, RuntimeConnection, ServerAccountApi and
Content-Length framing. The raw JSON-RPC hook is internal and is never called or reflected over.
The source-backed adapter is freshly written; no reference-project file was copied or executed.
An [open upstream report](https://github.com/github/copilot-cli/issues/4504) concerns reset timestamps
on runtime 1.0.80; it does not prove whether 1.0.109 is affected.

Synthetic tests cover original-field presence/nulls/types/bounds/duplicates, unknown quota keys,
Int64 precision, fragmented and coalesced framing, authentication shape, malformed acknowledgement,
correlation, reverse refusal, bounded notifications/deadlines, cancellation and cleanup privacy.
Two public construction/cancellation regressions first failed against the old boundary; after the
fix and additional pre-cancellation/no-state-creation and relative-path cases, this command passed
59 tests, 0 failed and 0 skipped:

```powershell
dotnet test tests/Constellate.Budget.Tests/Constellate.Budget.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"
```

Copilot display comparison, cross-platform runtime behavior and UI integration remain unrun.
No account values or credentials are included in this document.
