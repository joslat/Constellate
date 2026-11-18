# Codex usage reader review

18 November 2026. F5-B2 starts from the accepted Claude checkpoint bc858d7. It owns only Budget
source/tests and extends the controlled .NET child. Both final correctness/design audits accepted
the repaired reader, integrated verification and changed-code native acquisition. The first
failed attempt remains preserved below.

The nine-file component freeze is B79CAA436E67ABDFAFD7F0B44AEF7321F555E7F9D160A225B5707B6827336856.
Original run 14522 returned 174 passed and one failure across 175 tests: the fixture marker became
visible while File.WriteAllText still held it. Atomic temporary-file publication fixed that concrete
sharing violation without weakening assertions. Fresh run 18783 returned 175/0/0, 15 seconds,
including all 137 retained tests and 38 new cases. Source pins stayed identical before/after;
the component build returned exit 0 with no warnings or errors, 1.02 seconds. These results are
pre-review-repair evidence, not acceptance. All original attempts remain retained.

Both independent audits found the same two required compatibility fixes and no other material issue:

| Finding | Reason | Disposition |
|---|---|---|
| P2: physical temporary path | Rejecting every reparse ancestor also rejected ordinary macOS temporary-folder aliases. An alias into a Git checkout must still be refused. | Physical alias resolution added. Genuine owned Windows-junction regression passes; nested physical fake-Git ancestry is refused. Both source rechecks closed. No actual macOS run claimed. |
| P2: passive account notifications | The pinned protocol permits id-less account/updated and account/rateLimits/updated notifications. Rejecting them discarded otherwise valid reads. | Exact id-less object-param forms are discarded. Before/between/after, missing-reply and rejection guards pass; both source rechecks closed. |
| P2: policy-consistent inventory | Unrestricted MCP inventory included the generated apps server. Disabling apps for the later server removed its inherited transport, while the disable map recreated a transportless entry. | One fixed policy array now applies before both commands; only the server receives the returned-name map. Genuine RED then GREEN and 182-case suite pass. No name filter/transport inspection. Both final audits closed. |

The first two repairs genuinely failed focused tests (4 passed, 2 failed), then passed all six.
Full repaired component evidence is 181/0/0, 23 seconds, stable pins and clean build. Both audits
closed the source gate at CC0BFFAAF66EA7C8240C289C26F5D5ACFC2226C55C89952F12722C229E337ED9.

## Native bootstrap failure

Integrated solution build returned exit 0 with no warnings/errors, 22.22 seconds. The Budget
suite passed 181/0/0, 22 seconds; source pins and Release fixture copies matched. A single public
command ran with pinned native Codex 0.160.0 and returned exit 1 in 0.521 seconds: inventory
exited 0, app-server exited 1, both original process/pipe tasks settled without forced termination,
and no quota values were substituted. Twelve source/binary pins remained identical. Preserve
`.relate/budget-readers/codex-actual-v1/` unchanged; it is not a successful acquisition.

A separate startup-only diagnostic with closed stdin reproduced invalid transport for the generated
apps entry. A second diagnostic applied the same fixed policy before inventory: the generated
entry was absent, two configured entries remained, and app-server started/exited 0 with settled
pipes. Both diagnostics sent zero protocol, usage or user/model requests; raw inventory was not
retained and global configuration/authentication was not changed. They are in
`.relate/budget-readers/codex-startup-diagnostic-v1/` and
`.relate/budget-readers/codex-policy-inventory-diagnostic-v1/`. Startup success is not usage proof.

The scoped shared process helper retains original process/wait/pipe ownership and deadline
admission for both readers. Quota windows, nullable meter maps, credits, ordinary permission,
spend controls and reset inventory remain separate. Available reset count is authoritative;
nullable/capped rows and missing-versus-null expiry retain their literal meaning. Account identity
is represented only by an opaque hash. Both reviewers verified the retained source/evidence.

## Accepted changed-code qualification

The bootstrap regression genuinely returned exit 1 with one failure on the unchanged reader,
then passed after the narrow fix. Full repaired component evidence is 182/0/0, 23 seconds,
stable source pins and build 0 warnings/errors. Both source rechecks closed at
E6A8A85304F68D92EB175C26C0DD8F013F81EEF54760A82E5E3382EFA0C16194.

Root then integrated the exact source. Solution build returned exit 0 with no warnings/errors,
17.95 seconds. All 182 Budget cases passed in 23 seconds, with 182 unique results and no TRX
errors/timeouts/unexecuted cases. Ten source pins stayed unchanged and Release fixture copies
matched. `.relate/budget-readers/codex-integrated-v2/result.json` has hash
CD52E1B7A8E828BD5DE01D8730A3A8B6BD3229765007CB6657B1E3C60302CFE2.

One public call against the changed implementation returned exit 0 in 1.196 seconds. Native
Codex 0.160.0 reported one quota window, its bucket map, an opaque account scope, ordinary-usage
permission and reset inventory. The reset count is authoritative independently of its supplied
detail row. Unknown quota counters/unlimited/overage fields remain null; reset dates retain no
recovery attestation. Both original inventory/server processes exited 0, their pipes settled,
and neither required forced termination. Twelve source/binary pins stayed identical.

This is a distinct qualification after a code change, not an implicit retry or a rewritten first
attempt. Evidence is `.relate/budget-readers/codex-actual-v2/`: result hash
922F6EBD40002B6DD3F1E03112D968B3B54FDFC0B5BB582C19509CCB37B99FA3,
facts hash B9020B994DF18A47E717462A90442FCB3DD9623F776CB022F0FC1491B0D4B7EB.
Both final audits verified this evidence and closed all three findings.

```powershell
dotnet build Constellate.slnx -c Release -m:1 --nologo
dotnet test tests/Constellate.Budget.Tests/Constellate.Budget.Tests.csproj -c Release --no-build --no-restore -m:1 --nologo --logger 'trx;LogFileName=budget.trx' --results-directory .relate/budget-readers/codex-integrated-v2
dotnet src/Constellate.Budget/bin/Release/net10.0/Constellate.Budget.dll --read-codex-usage --executable ABS_NATIVE_CODEX_PATH --state-directory ABS_PRIVATE_PATH_OUTSIDE_GIT
```

The reader sent no user/model/reset/spend request. Vendor-internal activity, backend freshness,
coding-account match, graceful protocol acknowledgement and descendant absence remain unverified.
No App allowance views, Host/Relate change, model prompt, hosted CI, native desktop UI, current
complete solution test suite or actual macOS/Linux run is claimed. Whole F5 and hand-over remain open.
