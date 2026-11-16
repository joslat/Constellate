# H9 backend acceptance

Accepted16 November2026 on tested revision29d5b59, CI43920188049. This closes the backend
work package and permits D10 public-workflow implementation. It does not close the actual live
Copilot phase, whole tracks, actual source/model qualification or native/manual acceptance.

| Required evidence | Observed result |
|---|---|
| Publication resilience correctness/design | a9bd448 exact3paths, both final reviews closed;3observed RED,13focused/61fixture, independent13 |
| Recorder fixture correctness/design | bb130b9 exact1testfile, both final reviews closed;19focused/564full, independent19 |
| Full local integration |3563ce8 original35923 terminal exit0:11suites1257/0/0 |
| Current macOS CI |133485066657 terminal success:11suites1257/0/0 and freshness |
| Current Linux CI |133485068359 terminal success:11suites1257/0/0 and freshness |
| Current Windows CI |133485067146 terminal success:11suites1257/0/0 and freshness |
| Authored replay |3563ce8 command exits0:21Applied,onlychat1stale,correctpassingprovenance,UiInitialized=false;ownedprocess10940absent |
| Replay/runtime equivalence | git diff --quiet3563ce8..29d5b59 over src/fixture/demo/pinnedRelate/build/CI inputs exits0; only intervening recorder test and reviewed tracking changes |

Full local command:
`dotnet test Constellate.slnx -c Release --no-restore -m:1 --logger "console;verbosity=minimal"`.
CI command:
`dotnet test Constellate.slnx --configuration Release --no-build -m:1 --blame-hang-timeout 5m --blame-hang-dump-type none --logger "trx;LogFilePrefix=ci"`.
Replay command:`./demo/replay.ps1 -Verify -Moment Passing`.

Windows reports CDB attached/no second-chance access violation observed; startup exit is
not-reported. This does not establish the original native/publication/scheduling incident causes.
Old0fe6cc6 Windows was deliberately cancelled as superseded, never counted as passing. Previous
c40Windows1256/1 remains retained. The fresh reviewed-source run passes without an unchanged retry.

Runtime code is unchanged between the local/replay-verified source and current tested revision;
the only later C#change was the independently tested recorder fixture. No extra full local run
or replay is repeated just for metadata. Later tracking-only edits do not invalidate runtime
acceptance; changes to runtime inputs require the corresponding fresh verification.

Open boundaries: C7 actual model source still has observed HTTP402/QuotaExceeded and no changed
usable availability. D10 will use existing backend actions through explicit human controls and
headless tests; it must not autosend/approve/run source. No browser/computer use or native UI
launch is authorized. Actual four-chat/user evidence, gauge, saved story and later additions remain.
