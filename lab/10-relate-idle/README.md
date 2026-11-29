# Real production Relate idle regression

Standalone six-minute regression; intentionally outside the solution and normal xUnit execution. The unchanged five-minute test hang observer must not be raised for this lab.

The harness uses actual production RelateProcess.StartAsync, RelateMindStore.OpenAsync and ReadEventsAsync. Production verifies the supplied pinned binary and owns authentication, driver and child disposal. The lab records one explicitly authored SessionStarted fixture through the public store API so both consumed pages are nonempty. It compares the complete serialized EventPage before/after six minutes on the same owner/store with the same query/parameters. There is no intervening probe-initiated query, write, reconnect, reopen, retry or custom driver configuration before the first late read. Internal driver/backend activity is not observed.

From the repository root (Root owns execution):

    dotnet build lab/10-relate-idle/RelateIdleRegression.csproj -c Release -m:1 /nodeReuse:false
    dotnet lab/10-relate-idle/bin/Release/net10.0/RelateIdleRegression.dll --root D:\cq\ri1\r-red-01 --relate C:\git\Constellate\lab\09-agentmemory-on-relate\relate.exe

Use a distinct fresh absolute work root for GREEN, for example D:\cq\ri1\r-green-01. Existing roots are refused and never deleted/adopted. The root is owner-private (Windows ACL or Unix0700) with no-reparse ancestry. Store files remain there for evidence; the documented commands keep runtime data outside the repository. Use the existing short TEMP/TMP, CLI home and package cache for build/run.

Exit0 means one matching initial/late page and successful awaited production disposal. Exit1 means failure/mismatch or disposal failure. JSONL contains only fixed stages, timings, counts/equality, public process ID, mapped error type and conservativeASCII driver Code (max128); no payload/canonical content, auth, environment, raw message/stack or server diagnostics. Reporting is best-effort. Production disposal is awaited, but its private original wait/drains are not observable through the public API and are explicitly not reported.

Run the unchanged production source first to establish RED if the observed idle failure recurs. Do not call an unexecuted or passing baseline RED. Then make the separately authorized production change and run the same lab with a fresh root. A pass covers this regression; it does not establish M16's exact cause, model acceptance, platform release or qualification.

No direct driver/package version override, mocks, Host, proxy, internal test API or public configuration mirror is introduced. ProjectReference is repository-relative.