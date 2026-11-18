# Claude usage reader review

18November2026. F5-B1 is the active Budget increment, based on a927e23. It implements an
owned initialization/usage control path, not a chat. Follow F5-C1 in
[the bounded brief](../tracks/F-multi-harness-allowance.md): mandatory vendor policy remains
effective and internal startup activity is unverified. The component, integration and single
native usage qualification are accepted by both final correctness/design audits.

The first nine-file freeze is4BF2D64D781E9F5A16C0BD8032C58DF1A29395AAC32FBF7F350BA7C28840C4A9.
Its component proof is133passed/0failed/0skipped, including32new cases, with a clean component
build and unchanged original strict Copilot sources. This is component evidence, not acceptance.

Both independent source audits closed at repaired freeze
5CD70F54C9138C10E74E67613594CECF112D3EBEA378C30955BA54C71FC64DA3.
Those same audits verified the final integration/native evidence and closed with no remaining
required findings.

| Finding | Reason | Disposition |
|---|---|---|
| P2: acquisition deadline admission | The timer started after synchronous child launch, and a completed await could bypass an expired internal deadline. | Root moved the monotonic/linked budget before setup and guarded launch, sends, completed awaits and final admission. Real controlled-child late-observation regression fails before the fix and passes after. Both source rechecks closed. |
| P2: strict ISO reset parsing | General date parsing permitted inner whitespace beyond the declared ISO timestamp format. | Strict JSON date parsing plus explicit zone. Both malformed-date regressions fail before the fix and pass after; fractional ticks/nonzero offsets remain exact. Both source rechecks closed. |
| P2: fixture solution configuration | An unlisted referenced fixture could inherit the wrong configuration in a solution build, as previously observed with LegacyStoreV1. | Root added the ordinary fixture solution entry. Integrated Release build and137 cases pass; copied fixture DLL matches the Release build. Both final audits closed. |

Focused `review-red-v1` genuinely returned exit1:3failed/8passed. Repaired `review-green-v2`
returned exit0:137passed/0failed/0skipped,5s, with a clean component build. The v2 source hashes
were captured after that test; no invented pre-test manifest is claimed.

## Integrated and native evidence

The current integrated solution build returned exit0 with0warnings/0errors,28.82s. The Budget
suite returned137/0/0,5s,137unique results and no TRX errors/timeouts/unexecuted cases. Ten source
pins stayed identical before/after build and tests. This closes the fixture configuration behavior.
Evidence: `.relate/budget-readers/claude-integrated-v1/`, result hash
641A026AB8B034061C87D7E0BDE0F7036DDBAAB365B539ABD774DB15C1C18518.

```powershell
dotnet build Constellate.slnx -c Release -m:1 --nologo
dotnet test tests/Constellate.Budget.Tests/Constellate.Budget.Tests.csproj -c Release --no-build --no-restore -m:1 --nologo --logger 'trx;LogFileName=budget.trx' --results-directory .relate/budget-readers/claude-integrated-v1
dotnet src/Constellate.Budget/bin/Release/net10.0/Constellate.Budget.dll --read-claude-usage --executable ABS_NATIVE_CLAUDE_PATH --state-directory ABS_PRIVATE_STATE_PATH
```

The last command ran once against pinned native Claude Code2.1.327. It returned exit0 in2.261s
and acquired two literal windows: seven_day and a model_scoped window labelled Fable. Five-hour
usage was absent, not zero. Request counters, unlimited/permission flags and account scope remain
null. Extra usage explicitly reported disabled; its other fields remain null. Reset dates stay
literal with no reset-semantic/recovery attestation. No session split or reset inventory is inferred.

The original owned child exited0, both pipes settled, and no forced termination occurred. Twelve
source/binary pins stayed identical. The reader sends initialization and one usage control request,
with no user/model request. Mandatory vendor startup/internal activity remains unverified. No
retry or model fallback ran. Native evidence is `.relate/budget-readers/claude-actual-v1/`; facts
hash8200937102E045880B08AE62CA18F7E13D0C18252718410CD3276BC51F0B54B6.

The original freeze, compile-only attempt and prior test results remain retained. Cleanup stays
owned through original process/pipe settlement; no hard wall-clock OS cleanup guarantee is claimed.
The native observation is separate from controlled-child tests. No App allowance rendering for
Claude, Host/Relate operation, model prompt, hosted CI, native desktop UI, current complete solution
test suite or current macOS/Linux run is claimed. F5, reset hearts and hand-over remain open.
Coding-account match, backend freshness, graceful protocol acknowledgement and descendant
absence are not inferred from the observed parent exit and pipe closure.
