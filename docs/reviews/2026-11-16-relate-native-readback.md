# Windows native Markdown readback incident

CI43829509124 at090f26e initially failed one Windows Store test: MarkdownNamesDoNotCollideForCaseOrSanitizationAliases.
The separate pinned Relate1.0.1 query child exited-1073741819 (0xC0000005, access violation) rather
than0. Other Windows cases and macOS/Linux jobs passed. The helper asserted before reporting the
captured native streams, so their contents and the native crash location are unreported.

Read-only investigation by contract_design_review found no source-supported concurrent read/export
or interpolated-query defect: five approvals await export completion, staged children exit before
publication, the readback uses a GUID-isolated .mind and the server owns the sibling store. The
query is fixed and filenames use full identity hashes. These facts do not establish the crash cause.

The same failed Windows job was rerun once without changing source. Final jobs133174291527
(Windows),133174292955 (Linux) and133174294115 (macOS) all succeed: parsed logs each contain11
suites,473 passed,0 failed,0 skipped. The initial crash remains an unresolved incident; successful
retry is not a native defect fix. Root's subsequent525- and541-test local runs also pass.

Diagnostic improvement950dac0 is independently reviewed and integrated in10e8196. The one-file
test change awaits both captures before retaining the strict zero-exit assertion and reports
decimal/hex exit, exact query, database/binary paths and bounded first/last4096 characters per
stream. It adds no retry, skipped check, new store query/write or production change; success JSON
decoding is unchanged. Correctness reviewer contract_tool_review and design reviewer
lifecycle_design_review found no material issues. Author and root focused command each exit0:

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~MarkdownNamesDoNotCollideForCaseOrSanitizationAliases
```

1 passed,0 failed,0 skipped,3seconds. The failure formatter was source reviewed, not force-executed
with a new artificial native crash. If the incident recurs, retain its synthetic .mind/cache and
bounded streams for exact standalone investigation; no unsupported cause or resolution is claimed.
