# First Copilot quota reader

This bounded F increment reads only `account.getQuota`; it starts no session, sends no prompt,
approves nothing and writes no ledger. The pure BudgetPolicy depends on neither SDK nor UI.
CopilotQuotaReader borrows a started SDK client; the explicit diagnostic CLI owns/disposes its
private runtime and uses the existing sign-in. No token appears in arguments or output.

Pinned package: GitHub.Copilot.SDK1.0.31, whose package props select CLI/runtime1.0.109. Its build
target downloads the matching RID archive and verifies SHA256SUMS.txt. The experimental quota
diagnostic GHCP001 is suppressed only in the SDK adapter and its synthetic DTO tests.
The API is verified against installed package XML and GitHub's primary
[usage/billing guide](https://github.com/github/docs/blob/main/content/copilot/how-tos/copilot-sdk/features/usage-and-billing.md).

From the owned budget checkout:

```powershell
dotnet test tests/Constellate.Budget.Tests/Constellate.Budget.Tests.csproj -c Release
$quotaState = Join-Path (Get-Location).Path '.relate/quota/preflight'
dotnet run --project src/Constellate.Budget -c Release -- --read-copilot-quota --state-directory $quotaState
```

Tests:12 passed,0 failed/skipped on Windows. The explicit quota-only probe exited0 and returned
three SDK windows. Owned runtime processes were confirmed absent afterward. Account values are
not committed here. The source reported unlimited chat/completions with entitlement0 and reset
timestamps at acquisition time. Regression evidence fixed the sentinel assumption and refuses
expired windows as a current gauge; values remain literal in diagnostic output.

Independent correctness review then exposed two more truth boundaries. The pinned SDK silently
deserializes omitted numeric/boolean fields as zero/false; a synthetic `{}` test reproduced that
behavior. Its public API has no raw-response-presence hook. Typed SDK readings therefore retain
`FieldPresenceVerified=false` and cannot drive any numeric gauge. The CLI explicitly labels them
presence-unverified diagnostics. No private SDK reflection/access or guessed reconstruction is
used. A later strict source must verify every consumed field in every window before setting that
capability; this work does not claim the live gauge is complete.

Deltas require verified fields, the same source, an equal nonempty trusted opaque account scope,
and a known unchanged reset/entitlement with monotonic counts. The current-account SDK read cannot
attest account continuity, so its scope is null and its session delta is unknown. Where a trusted
source later supplies those facts, the notice still says concurrent account use may be included.
Integer counts remain Int64, including values above2^53. Missing/stale/future/invalid/expired values
produce NotReported, never a fabricated zero. Reaching100% alone never proves a session stopped.

Not run/done: strict live field-presence acquisition, same-account attestation, source comparison
with Copilot's own displayed output, gauge UI, UsageRead ledger integration, other harnesses,
hearts/hand-over or macOS/Linux F execution. No source project outside this repository was built,
run, changed or copied. Reference coding-client/contract docs informed capability distinctions
only; SDK integration is written fresh against the public package API.
