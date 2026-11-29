# Real production idle-read fix: accepted

29 November 2026. This bounded Track A repair serves the current C9 native acceptance work.
It does not establish M16's exact cause or close native schema, production or qualification gates.

## Observation and change

A free, ordered comparison on one live Relate server found the default pooled read failing
with ServiceUnavailableException after six idle minutes; liveness-zero, four-minute lifetime
and fresh default clients passed. Empty data and query order limit that comparison.

The shipped standalone lab then reproduced the failure through the actual production owner
and store, using one explicitly authored fixture event and a complete EventPage comparison.
No query, write, reopen or retry occurs during the six-minute idle or before the first late
read. Internal backend/driver activity is unobserved. This is authored fixture data, not a
real harness/model session.

| Same lab | Unchanged production | Candidate |
|---|---|---|
| Root original process session | 93122 | 75161 |
| Initial page | 1 event, passed | 1 event, passed |
| Idle | 360007 ms | 360016 ms |
| First late read | ServiceUnavailableException, 19 ms | Equal complete page, 37 ms |
| Awaited production disposal | Returned | Returned |
| Outer original wait and both output reads | Completed | Completed |
| Exit | 1 | 0 |

Only the production driver setting changes: add
WithConnectionLivenessCheckTimeout(TimeSpan.Zero), retaining the existing one-second connection
timeout. It adds a connection-validation round trip. There is no application query replay,
authentication/permission/lease change, timer extension, public test API or canonical-input
normalization. The six-minute lab stays outside ordinary solution/xUnit so the normal five-minute
hang observer remains unchanged. Private Relate-owner original wait/drains are not exposed by
its public API and remain not reported.

## Verification and reviews

Both builds passed with zero warnings/errors. Full Store: 325/325; full Hooks: 702/702;
zero failures/skips. The Store recorded-story check passed. Root verified all 504 source inputs
and 130/133 compiled outputs remained stable during their respective component runs. Both test
bins contain the exact Store DLL/PDB that passed the real GREEN run. Only that DLL/PDB differ
between the frozen RED/GREEN bins. Normal four-thread profiles and watchdogs are unchanged.

Two independent reviewers, native_window_correctness_review and native_ui_design_review,
accepted the final source and raw evidence with no required findings. They did not author or
execute the implementation. They checked unique TRX result/definition/entry/execution links,
source/module bindings, genuine RED/GREEN and cleanup/reporting limits. The final README removes
only a stale authoring-phase sentence; runtime instructions, Program and project are unchanged.
No runtime retest was needed for that documentation correction.

| Evidence | SHA256 |
|---|---|
| Root RED proof | 6A4796C68C3D5209C1E9536E30D481CA6233F7BACBBD39092B4B5826ECF14785 |
| Root GREEN proof | 30749FF3E3DE0488A516C59D63856FFEE273A9C60C97B2D19425418890BCB4CE |
| Store TRX | 5BF645C1EB87F69110B57740B87C96AE86E3DA9321BB1941473329D08295B5F0 |
| Hooks TRX | 6E9947B881B3F7BEAE244F6D260E248ED934BEACE1CA215EA44094230656B77A |
| Root combined verification | 7F992A6B4459508A6244FFBAB6231B32FB076A1F887BF79939BEC12182B38648 |
| Both final reviews | 421B2F5E856C9A9938EDA5191F54A7C58A9BD5BDE02765E95B6DC80AA01A3A3E |

Full private evidence is under D:/cq/ri1/e. The sanitized scenario is in
[the acceptance trace](../acceptance/evidence/2026-11-29-relate-idle-liveness.json).
Source e5bbdeeca9cbd604843f17352824ab9690ab5898 is clean; integration
9f0dcd6c463c00eca17070f4db63e5b5d7c1dc0b has all 504 tested inputs and four package files
physically equal. Five pending documents were backed up and preserved. Compilation preceded
the source commit at baseline ce2b780 plus the exact verified diff; no runtime bytes changed.

## Commands and operating conditions

Native Windows, non-elevated shell. The free lab child environment excludes provider/harness
credentials. Short D: TEMP/TMP and CLI home plus the existing shared package cache avoid C:
build expansion and duplicate package caches. Each run has a distinct fresh private store root;
existing roots are refused. Root freezes each bin before execution and retains original process
handles/output consumers. Passing and failing evidence is preserved.

    dotnet build lab/10-relate-idle/RelateIdleRegression.csproj -c Release -m:1 /nodeReuse:false --source <existing-package-cache> -p:NuGetAudit=false
    dotnet lab/10-relate-idle/bin/Release/net10.0/RelateIdleRegression.dll --root <fresh-private-root> --relate <pinned-Relate-binary>
    dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-build --no-restore -m:1 --logger "trx;LogFileName=component.trx" --results-directory <Store-evidence> --blame-hang-timeout 5m --blame-hang-dump-type none
    dotnet test tests/Constellate.Recorder.Hooks.Tests/Constellate.Recorder.Hooks.Tests.csproj -c Release --no-build --no-restore -m:1 --logger "trx;LogFileName=component.trx" --results-directory <Hooks-evidence> --blame-hang-timeout 5m --blame-hang-dump-type none

The candidate lab rebuild used --no-restore. Both component projects were built first with the
same Release/single-node/cache settings. No paid harness model, full clean qualification,
UI/screenshots or other-platform validation ran in this package. M16 remains closed with its
exact cause unconfirmed. C9 stays 5/8; overall 76/91.

The user permits estimates within the shared US$5 allowance. M15 planning debit: $2; M16 never
invoked inference: $0; available planning headroom: $3. The next useful native attempt may reserve
$2, giving aggregate estimate $4 and $1 headroom. Actual provider charges remain unreported;
there is no invoice prerequisite. See the current spending record and execution plan.