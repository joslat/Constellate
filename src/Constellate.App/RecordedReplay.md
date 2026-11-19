# Recorded replay package

H3-A adds an explicit `--recording <manifest.json>` route alongside the unchanged authored
`--events <checkpoint-story.events.jsonl>` route. The two arguments are exclusive. With neither,
the authored design preview remains the default.

```powershell
dotnet run --project src/Constellate.App -c Release -- --recording demo/recordings/first-live-claude/manifest.json
dotnet run --project src/Constellate.App -c Release -- --recording demo/recordings/first-live-claude/manifest.json --verify-replay
```

The version-1 manifest declares workspace name, tasks and harnesses; original source and launch
commits; source/acceptance hashes; reported version strings; exact selected original sequences;
limitations; and optional hashed inert `.cs.txt` evidence. These are declarations, not new
canonical settings or runtime/model attestations. The public package contains 22 selected
observations from an earlier successful Claude loop, not a recording on the final frozen build.
Its user approval is by reference. The two canonical checks concern the importer; the separate
control acceptance fact is not promoted to a canonical check.

Before binary resolution or child startup, the parser fully reads and validates bounded JSON,
rejects duplicate/unknown/missing schema fields and defaulted envelope metadata, verifies hashes,
checks relative paths within the package, and calls the shared Host `ValidateRecorded` routine.
Limits are 128 KiB manifest, 16 MiB events, 10,000 records, 16 inert assets of at most 1 MiB each,
and JSON depth 48. Referenced paths cannot traverse or use a link below the manifest directory;
the selected package is trusted stable local input, not a concurrent-filesystem sandbox. Source
evidence is read for its hash and never executed, compiled or loaded as code.

`ReplaySession` opens one fresh isolated Relate store with the declared bootstrap. It imports
through `LoadRecordedAsync`, preserving source sequence gaps, source IDs, event content and
Applied/RawOnly disposition. Original envelopes remain separately available as `SourceRecording`;
`Records` contains the new replay-store receipts/metadata. Receipt IDs are deterministic from
workspace/source ID and may equal the original strings; equality is not live authority. The UI
labels replay metadata separately and exposes source declarations/limitations in an expander.
No synthetic `SettingsChanged`, operational composer, account reader, provider, tool listener or
model is started. Replay's owned store and child close on success, cancellation or failed import.
Left/Right steps use actual adjacent recorded sequences, so a gap such as 1 to 18 remains navigable
without inventing events. Existing authored route labels and metadata wording remain unchanged.

## Verification

From `.worktrees/app`, Release component command:

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --filter 'FullyQualifiedName~RecordedReplayTests' --logger 'trx;LogFileName=focused.trx' --results-directory C:/git/joslat/Constellate/.relate/h3a/focused-v2 --blame-hang-timeout 5m
```

Original 26197 terminated exit 0: **27 passed, 0 failed, 0 skipped, 9 seconds**. The command built
the current component and tests successfully. It covers argument admission, package/hash/schema
refusal before child startup, raw-only exclusion, exact original envelopes, all three story queries,
history/read-only state, gap navigation and real Relate import/positive child cleanup. A failed
domain import also confirms original child absence. Headless window closure awaits
`ConnectionShutdown`; owned replay disposal then positively verifies child absence.

Retained evidence under `.relate/h3a`: initial `focused-v1` original 79451 is 24 passed/3 fixture
failures (duplicate mutation casing, waiting-sequence expectation, missing keyboard-focus
precondition). `gap-red-v1` original 97845 did not establish its focus precondition and is not a
genuine behavior RED. Corrected-focus `gap-red-v2` original 28598 is a genuine old-handler RED:
0 passed/1 failed, expected sequence 18 but actual 1; source pins and TRX are retained. The fix then
passes the current 27-case pool. No failed result is replaced or relabelled as passing.

Three inspected images under the App test Release `Rendered` directory are labelled
`recorded-replay-ACTUAL-SOURCE-CONTROLLED-HEADLESS-{waiting,impact,passing}.png`. They show original
source data in the running headless App, not a native desktop screenshot or a fresh frozen-build
recording. They preserve the Night chart's proposal, stale-holder and pass-to-words path and do
not invent a control check, typing, model use or live account facts. Current discovery is 508 App
cases (discovery exit 0). Root runs the integrated solution build/full App/authored and recorded
commands after source handoff; those checks were not repeated by this owner. No account,
provider, harness, model, native GUI, CUA or reference-project execution occurred here.

The 13 accepted D11 paths were verified against freeze `2F90A3CE...`, then preserved by exact
targeted stash `11caa979c8320a49ec622cb714b8aac04850bed7`. The old Presence branch and all prior
stashes/ignored evidence remain. App source baseline is `20c9b9933c6f0a84d6d79c63deb6cebe7f5e592f`.
Root-owned Host validation helper and six public input files are pinned separately from this
App/test/note scope. No reference implementation was copied or adapted for this package.
