# First Copilot quota reader

Current F3 policy: a verified reported percentage is independent of reset-semantic confidence.
The bounded correction below supersedes the earlier expired-reset gauge exclusion in this history.
It does not establish live display agreement, account continuity, reset meaning or backend freshness.
The initial-reader history below predates [strict source verification](StrictQuotaSource.md).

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
timestamps at acquisition time. At that initial checkpoint, regression evidence fixed the sentinel
assumption and refused expired windows as a current gauge; F3 supersedes that reset exclusion.

Independent correctness review then exposed two more truth boundaries. The pinned SDK silently
deserializes omitted numeric/boolean fields as zero/false; a synthetic `{}` test reproduced that
behavior. Its public API has no raw-response-presence hook. Typed SDK readings therefore retain
`FieldPresenceVerified=false` and cannot drive any numeric gauge. The CLI explicitly labels them
presence-unverified diagnostics. No private SDK reflection/access or guessed reconstruction is
used. A later strict source must verify every consumed field in every window before setting that
capability; this work does not claim the live gauge is complete.

Deltas require verified fields, explicit reset-semantic confidence in both readings, the same source,
an equal nonempty trusted opaque account scope, and a known unchanged future reset/entitlement
with monotonic counts. The current-account SDK read cannot
attest account continuity, so its scope is null and its session delta is unknown. Where a trusted
source later supplies those facts, the notice still says concurrent account use may be included.
Integer counts remain Int64, including values above2^53. At that initial checkpoint, missing/stale/
future/invalid/expired values produced NotReported. F3 retains the acquisition and numeric guards
but treats reset validity separately. No fabricated zero or inferred session stop follows.

At that first-reader checkpoint, not run/done: strict live field-presence acquisition, same-account attestation, source comparison
with Copilot's own displayed output, gauge UI, UsageRead ledger integration, other harnesses,
hearts/hand-over or macOS/Linux F execution. No source project outside this repository was built,
run, changed or copied. Reference coding-client/contract docs informed capability distinctions
only; SDK integration is written fresh against the public package API.

## F3 percentage and reset policy

A recent, nonfuture acquisition with validated fields retains its literal reported remaining
percentage even when its reset date is missing, elapsed or unverified. BudgetPolicy still chooses
the tightest valid finite bucket, applies the80%-used low mark, and refuses unavailable, stale,
future, invalid and unlimited numeric gauges. Neither100% nor a quota flag proves a session stopped.
The notice describes allowance reported at acquisition and explicitly leaves backend freshness
unverified. Acquisition time is not an upstream reconciliation watermark or proof of a fresh cache.

BudgetReading.ResetSemanticsVerified defaults false and is distinct from FieldPresenceVerified.
Neither the legacy strict reader nor the typed SDK reader sets it. BudgetGauge.Window retains
the original object and raw ResetsAt date. Consumers use UsableResetAt for a countdown: it exists
only when reset semantics were explicitly attested and the reported date is still in the future.
Absent, elapsed and unverified reset metadata expose no usable reset. No reset is rolled forward,
reconstructed from billing assumptions or substituted with an example.

Period deltas additionally require both readings to attest reset semantics, an unchanged future
period/entitlement, matching nonempty account scope and source, valid monotonic exact Int64 counts
and chronological readings. Trusted synthetic fixtures explicitly attest their known periods;
actual readers keep AccountScope=null and reset confidence false, so actual session-added/used-before
segments remain not reported. Account deltas may include concurrent use and are not session charges.
No model entitlement, active billing regime, credits or unit conversion follows from bucket names.

The first regression uses the existing API against the old policy: two fresh acquired40%-remaining
readings with reset=now or one minute earlier return NotReported instead of the reported60% used.
It runs2failed/0passed/0skipped, exit1,33milliseconds (command5.64seconds). This is runtime RED,
not a build/setup failure. The exact command at that stage is:

```powershell
dotnet test tests/Constellate.Budget.Tests/Constellate.Budget.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~FreshReportedPercentageIsNotHiddenSolelyByAnElapsedReset" --logger "console;verbosity=minimal"
```

After the correction, focused verification passes27tests,0failed/0skipped, exit0,59milliseconds
(command3.70seconds):

```powershell
dotnet test tests/Constellate.Budget.Tests/Constellate.Budget.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~BudgetPolicyTests|FullyQualifiedName~RequiredLiteralValuesUnknownQuotaKeysAndInt64PrecisionSurviveStrictValidation|FullyQualifiedName~OptionalResetStaysUnknownAndExplicitUnlimitedZeroDoesNotProducePercentage" --logger "console;verbosity=minimal"
```

The full component suite then passes72tests,0failed/0skipped, exit0,775milliseconds
(command3.75seconds), including existing synthetic framing/lifetime and strict-default protections:

```powershell
dotnet test tests/Constellate.Budget.Tests/Constellate.Budget.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"
```

All original commands completed directly without yielded sessions. No full-solution or repeated
post-pass test run accompanies documentation/freeze. Independent correctness/design reviews remain
pending on this candidate; green component tests do not establish whole F3/F4 acceptance.

F3 remains semantic/source policy work. F4 owns rendering and the actual same-account/observation-
window comparison with a supported Copilot account display. Session /usage output is a different
measurement; no standalone noninteractive monthly-allowance display was established by this audit.
SDK-to-SDK equality is not independent display acceptance. Current computer-use restrictions remain;
no runtime/quota/model/auth/account/UI action or provider-reader implementation accompanies this fix.

Primary source and the approved bounded scope are recorded in
[the quota semantics review](../../docs/reviews/2026-11-16-quota-semantics.md). Optional budget resets
are documented independently of percentage in the pinned generated ProviderQuotaBudgetMetadata.
Older reports of fetch-time reset/cache behavior do not prove a defect in runtime1.0.109.
