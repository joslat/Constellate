# G4/D8: source-backed Ask the mind

19 November 2026. App-only candidate on `track/memory-search`, based on accepted G3
`1ad292a1d542d2017fe3d011f6ea2f407332bd85`. The exact 20 accepted D7 files matched
child freeze `9DF35DE04C241D6B4F025A679D318BBA7DA26D369D2C5FF6AE3DE27940B64798`
and were preserved with one targeted include-untracked stash
`9df9c0a61d54bb8c31bbe7b8f451ac90c7853391`. Old branches, stashes, other component
worktrees and ignored evidence remain untouched. No reset, clean, commit or push.

## Configuration and ownership

The ordinary live CLI accepts `--memory-ollama http://localhost:11434` in addition to
its required `--dotnet ABS_DOTNET`. `LiveWorkspaceOptions.MemoryOllamaEndpoint` is null
by default. Only an HTTP loopback origin without credentials, path, query or fragment
is accepted; replay, verification and actual-cohort CLI modes reject this option.
The fixed profile is the already accepted `EmbeddingProfile.LocalBgeM3`: local Ollama,
`bge-m3:latest`, 1024 dimensions, expected model digest as defined in Memory. There is
no model/profile fallback, cloud route or generic query/overseer tool.

When enabled, the App owns one fresh `OllamaMemoryEmbeddings` instance. The existing
Host receives it and the existing Relate driver as borrowed resources and owns its G3
index. Host initialization/indexing remains asynchronous and cannot hold a composer
approval behind embeddings. Default-off creates no generator or memory worker. The
internal controlled-test factory must supply a fresh App-owned generator. Original
query/retry tasks are admitted behind a publication gate and retained; shutdown joins
them, then closes Host, then disposes the generator before closing Store/Relate. Partial
startup uses the same close path. A window only borrows the workspace: it cancels/joins
its own query and connection; its caller still disposes the workspace.

## User action, source and clock

The existing Memory footer now accepts an explicit Ask. Typing, selecting a view or
source, returning to Live and refreshing status do not ask questions. Retry indexing
uses only G3's explicit retry/scan boundary; it never resubmits a question. The input
keeps the exact question. Pending, completed-empty, waiting, unavailable, repair-needed,
cancelled and off states are distinct. Results retain the query's indexed sequence and
observation time; a null result is never presented as a successful empty search.

Cards quote the exact first canonical Interaction and show its author, capture time,
source basis, nullable actual Session and sequence. The read-only Inspector includes
workspace, Interaction, source event and receipt. A quote is shown only when that exact
first source is loaded, Applied and within the selected clock fence. Missing source
context does not become a fabricated quote. Semantic hits are neither Packets nor
Deliveries; they do not approve a rule, clear staleness or establish model use.

`RecordedTurn` is a closed selection kind. Ask source links, rule-to-words links,
file-approval words links, check-to-words traces and Workspace/Timeline words marks
preserve it, including when an Interaction ID equals a pending Revision ID. There is
no general `Select(id)` fallback from a words path. Composer candidate/target/authority
and ledger selection stay absent. Authored/imported words can still be inspected with
their actual text/time and explicitly unreported canonical provenance. History and
borrowed/replay windows have no live search values or actions.

Each pending query captures the explicit navigation version. Clock/view/tab/selection
navigation invalidates that pending display, even after returning to Live. It does not
discard or replace the original provider task and does not permit another Ask until
the original settles. Automatic ledger Receive does not advance that version. A result
already completed before navigation may be shown again only after exact source/fence
revalidation. Caller/owner cancellation is rechecked after awaits, including a late
provider failure, and cannot publish successful/unavailable results after cancellation.

## Controlled verification

All following evidence is controlled headless App/Host/HTTP/Relate verification. Coding
and embeddings are controlled; no vendor/account/harness process, actual provider,
native desktop UI or CUA was run by this owner. The canonical source fixture imports
an owned selected repository, closes its first owner, hand-edits only that fixture,
reopens, and explicitly Sends exact Unicode/CRLF words through the real file-candidate
composer. It records a real null-Session Interaction. No fake approver or memory writer
was added. Every controlled owner checks that its original Relate child is absent after
close; held originals and coding drains are joined before generator disposal.

Preserved originals under ignored `.relate/g4d8/`:

- `build-v1` 35202 failed compilation on an unused local, corrected after terminal.
- `review-red-v1` 40774 failed only fixture compilation; no behavior verdict.
- `review-red-v2` 39691 failed 0/4 at fixture assumptions/link lookup; no behavior RED.
- `review-red-v3` 50029: one genuine rule-to-words collision RED (expected RecordedTurn,
  actual LedgerItem); other three failed before query at the initial fixture reconcile.
- `navigation-red-v4` 8988: genuine 0/3/0 in 64s after valid capture/query; held navigation
  wrongly published Completed. The unchanged production source was then corrected.
- `focused-v1` 18667 failed fixture compilation (missing Avalonia namespace).
- `focused-v2` 15258: 15/1/0 in 104s; the sole final assertion wrongly expected the borrowing
  window to dispose its caller-owned generator. The test now explicitly disposes owner.
- `affected-v1` 46692: 71/0/0 in 134s, including 17 memory cases plus 54 existing cases.
- `build-v2`: Release App component build succeeded, 0 warnings/errors, 4.14s.

Final commands:

```powershell
$filter = 'FullyQualifiedName~MemorySearchTests|FullyQualifiedName~ReplayTests|FullyQualifiedName~RecordedViewsTests|FullyQualifiedName~WindowTests|FullyQualifiedName~DefaultReplayAndExplicitLiveModesKeepTheirOwnOptions|FullyQualifiedName~InvalidSelectionIsRejectedBeforeResourceStartup|FullyQualifiedName~TrustedLaunchSelectsOnlySupportedHarnessAndNativePath|FullyQualifiedName~CohortAdmissionRejectsUntrustedOrImplicitExecutionBeforeOpening|FullyQualifiedName~CohortOptInDoesNotAlterOrdinaryStartupOrReplay'
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --filter $filter --logger 'trx;LogFileName=affected.trx' --results-directory .relate/g4d8/affected-v1 --blame-hang --blame-hang-timeout 5m
dotnet build src/Constellate.App/Constellate.App.csproj -c Release --no-restore
```

Seven 1440x900 `memory-search-CONTROLLED-HEADLESS-{source,inspector,history,pending,off,empty,unavailable}.png`
frames in the test output Rendered directory were inspected against mockup25 and the
Night style. The ledger rows/revision browsing remain, while the bounded footer keeps
Ask, status and source cards visible. Inspector scrolls full provenance; historical
frames have no future quote or active Ask. Empty and unavailable messages are distinct.
These are labelled controlled captures, not native screenshots, human-use evidence or
actual semantic-model qualification.

The current 16 source/test paths are App-only; this note is path 17. All 15 production
hashes remained unchanged after the coherent candidate and final affected run. No
reference files/code were copied or executed, and no protected/shared source changed.
Both final source/evidence audits, Root's integrated full App/build/authored replay and
one bounded actual local-bge question through the accepted App/Host controls remain
coordinator-owned acceptance work. Unchanged G3 Host355/G47/A7 evidence is reused with
its original scope; this component run makes no full App or general recall-quality claim.
