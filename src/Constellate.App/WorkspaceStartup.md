# Selected workspace startup and owned live runs

This App-owned B7 cohort uses the reviewed source/transaction Core through `0c6a845` and its
Root-owned schema2 dependency. The clean App branch was fast-forwarded from `ff56b2e` to that
exact prerequisite. It changes no protected Contracts/schema, Host, Store or Root configuration.
It is not full B7, file-candidate composer approval or the complete source-bound publisher.

## Explicit selection and ownership

`LiveWorkspaceOptions` appends optional `WorkspacePath`; live CLI accepts `--workspace PATH`.
It must be an absolute real existing directory in a positively discovered supported Git
checkout. Replay rejects it. There is no current-directory source fallback and selecting a
non-repository never runs `git init` there.

Without selection, each original fresh private run still has its own store and identity. The
App initializes Git only in that run's newly owned `workspace` child, with a fixed owned empty
template, disabled global/system config and cleared Git overrides. Original Git/output tasks
are retained and joined; output/deadline bounds fail closed. No repository hooks/code execute.

With selection, the reviewed Git discovery resolves the ordinary/linked checkout and common
home. Store data is `home/.relate/store`; `.mind` stays in the selected worktree. An exclusive
cooperating-App home lease is held before reading/creating `home/.relate/workspace.identity`
and until the original Relate process is confirmed closed. An existing store without that
original identity fails closed, as do malformed identity and redirected infrastructure paths.
New identity publication uses an exclusive flushed stage and no-overwrite move, never a
process-wide environment change or overwrite of caller bytes. Identity is infrastructure
configuration, not a second domain database or authority inferred from note content.

Before operational files are opened, the App establishes a bounded UTF-8 `.relate/.gitignore`
local exclusion. It appends a final `*` only when needed, preserving every existing byte and
the original file's access controls through one exclusive handle. It does not run the separate
five-file configuration initializer, edit root ignore files, untrack already tracked files or
override an explicit forced Git add. Subsequent sufficient exclusions are byte no-ops.
New App-owned infrastructure, store and source-read directories are created with Unix mode
0700; existing caller directories retain their permissions. No new Windows ACL policy is added.

Every run, coding directory, registration, grant, bearer and native session handle remains
fresh. The selected repository/store is never recursively cleaned up or adopted as an SDK
session. Unconfirmed Relate process closure retains the lease; other cleanup failures remain
reported even when the process did close. Closing first drains the reader, accepted coding/check work and receipt clients, then
Host/store/process, and finally the home lease. No startup/refresh/restore action sends a model
turn, performs approval or executes generated source.

## Source before coding and truthful live projection

The App supplies the verified binding to Store startup. Existing durable source pin/checkpoint
selects the original baseline, including verified absence; a later HEAD is not silently trusted.
The pinned source is captured/reconciled before creating Host coding registrations/contexts.
Source conflicts/cancellation preserve existing facts and close the owned process before
another startup can acquire the lease. Independently committed bootstrap/import observations
may remain when a later startup stage fails; they are not rolled back or relabelled as sessions.
Trusted bootstrap remains explicit; note fields never
invent workspace/task/harness or historical composer authority.

`LiveLedgerSession` first reads the coherent lifecycle snapshot at canonical Seq F, then reads
the immutable canonical prefix through F. A later tail is deferred to the next refresh. A
missing prefix or regressed lifecycle version makes the feed unavailable and retains its last
verified frame; it cannot enable composer authority. No generic snapshot/replay framework is
introduced.

Only current Live composes each immutable source's historical claims with that same actual
canonical prefix, then merges compatible results into the canonical frame. Sources may describe
different historical heads/states after real approval; their unprojected baseline heads need not
be identical. No source ordering selects an arbitrary current head. Existing reported history
edges survive replay of earlier approvals. Current heads are compared between independently
composed source results: a baseline-free first-proposal inference cannot replace an imported
existing head while that real candidate waits. Unimported keys retain initial-assumption behavior.
Rule nodes retain
their reported source origins and original state, and Inspector/Memory/Workspace captions label
them as imported history/source claims. Import creates no SceneEvents, historical sessions,
deliveries, Checks or live composer Words. Multiple identical linked-source claims retain their
origins. Historical scrubbing and Replay use canonical observations alone; returning to Live
restores the explicit source overlay. File-candidate approval/None and full R7 publication are
not added. Existing explicit generation/check/composer guards remain necessary; imported heads
do not by themselves qualify any later checkpoint action or model/source execution.

## Controlled verification

Only owned synthetic Git repositories, pinned Relate, actual loopback Host/HTTP and the existing
controlled coding seam are used. The headless Avalonia case starts no native window. Fixture
start/end identities now include the original fresh session ID so a persisted store can verify
new sessions without reusing another run's event identity. Owned fixture cleanup rejects
redirects and clears only its own Git object's read-only attribute before deleting its exact
generated root.

The first selected-import command (`70220`) failed during old fixture cleanup of read-only Git
objects (exit1,7.9848s), masking the assertion; it is not a product RED. After bounded cleanup
repair, the same selection check (`38462`) failed because the successful import had no visible
live rule (exit1,1failed,7.5628s), before the source overlay was added. Their distinct TRX files
are `selected-import-red.trx` and `selected-import-observed-red.trx`.

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~SelectedRepositoryReopensOriginalIdentity --logger "console;verbosity=normal" --logger "trx;LogFileName=selected-import-observed-red.trx" --results-directory .relate/app-startup-review
```

Five cancellation-token analyzer errors ran no tests and are not a behavioral RED. The first
affected run `51682` exited1:55passed/1failed of56,1.5054min; only the new imperative headless
test's unsupported namescope lookup failed. Its query now uses the established logical-tree
pattern. Source projection, reopen, linked-home, lease, invalid/missing-identity/cancel cleanup
and existing startup checks passed in that original run.

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~SelectedWorkspaceTests|FullyQualifiedName~LiveWorkspaceTests|FullyQualifiedName~LiveLaunchTests|FullyQualifiedName~LifecycleFenceDefersLaterTail" --logger "console;verbosity=normal" --logger "trx;LogFileName=workspace-focused-final.trx" --results-directory .relate/app-startup-review
```

Original `29091` passed57/0/0,exit0,1.5196min. The full command builds the final fixed safe owner
description/comment as well (the only production edit after that focused build):

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --logger "console;verbosity=normal" --logger "trx;LogFileName=workspace-app-full.trx" --results-directory .relate/app-startup-review
```

Original `11919` passed307/0/0,exit0,4.5608min. A subsequent final source audit added only a
narrow default-checkout postcondition: the discovered top-level must equal that exact newly
owned child and contain its real `.git` directory before any home infrastructure is opened.
Shared discovery intentionally permits selected repository subdirectories; that must not
become a fresh-run fallback to a surrounding checkout. The explicit selected route is unchanged.

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~DefaultFreshStartupUsesOnly|FullyQualifiedName~RepeatedOpensCreateFreshRuns|FullyQualifiedName~FreshStartupUsesFourFixedScopes" --logger "console;verbosity=normal" --logger "trx;LogFileName=owned-checkout-postcondition.trx" --results-directory .relate/app-startup-review
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-build --no-restore --logger "console;verbosity=normal" --logger "trx;LogFileName=workspace-app-final-full.trx" --results-directory .relate/app-startup-review
```

Postcondition original `95598` passed3/0/0,exit0,11.8490s. The distinct full run verifies the
current guarded build; it is not an unchanged repetition of the earlier full run. Original
`64168` passed307/0/0,exit0,4.4776min. No source/test changes follow that build; only this final
evidence paragraph was completed. Durable TRX files stay under this
worktree's ignored `.relate/app-startup-review`. No solution-wide/platform/runtime acceptance,
actual SDK/auth/model, native UI/CUA, reference project, real Root store/init or external network
action is claimed. Existing full App tests may compile/run their own test-authored source;
this does not execute model-generated source or qualify the live source loop.

## App review correction cohort

The original `5ac5147` candidate's307-test evidence above is retained independently. Four review
findings require per-source/canonical composition with origin retention, local exclusion before
private operational files, private new Unix directories, and the first/only imported checkpoint
canvas caption. The canvas exposes an internal read-only list of captions actually drawn during
Render, matching the existing rendered-node inspection pattern; the headless test captures a real
frame and checks that first caption, rather than only the Inspector label.

The real source regression imports H0, records a session/file/failed check, performs ordinary
proposal/composer approvals, then commits a compatible linked-worktree source reporting those
already accepted facts. Its explicit fixture Markdown is not a publisher or imported approval;
Core must independently accept it before the App reaches the projection. Both immutable source
origins (including their different original H0 states), actual canonical Words, current head and
history edges must survive. Historical scrubbing remains canonical-only.

All commands below run from the App worktree; all results are retained under its ignored
`.relate/app-startup-review`. No tests are restarted because an observation yielded early.

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~SelectedInfrastructureIsExcluded|FullyQualifiedName~CanonicalApprovalThenCompatibleLinkedImport|FullyQualifiedName~HeadlessOnlyImportedCheckpoint|FullyQualifiedName~NewlyOwnedSelectedOperational" --logger "console;verbosity=normal" --logger "trx;LogFileName=workspace-correction-red.trx" --results-directory .relate/app-startup-review
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~SelectedInfrastructureIsExcluded|FullyQualifiedName~CanonicalApprovalThenCompatibleLinkedImport" --logger "console;verbosity=normal" --logger "trx;LogFileName=workspace-correction-verified-red.trx" --results-directory .relate/app-startup-review
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~CanonicalApprovalThenCompatibleLinkedImport --logger "console;verbosity=normal" --logger "trx;LogFileName=linked-canonical-projection-red.trx" --results-directory .relate/app-startup-review
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~CanonicalApprovalThenCompatibleLinkedImport --logger "console;verbosity=normal" --logger "trx;LogFileName=linked-compatible-source-red.trx" --results-directory .relate/app-startup-review
```

Original50826 exited1 with1pass/3fail in16.9146s: the actual canvas rendered `R1 an assumption`
(genuine RED); the guarded Unix body returned on Windows, and two fixture errors did not establish
product defects. Original89787 exited1/2failed in13.2303s: after closing the engine, Git add
succeeded and the cached `.relate` diff failed (genuine exclusion RED); a controlled check-envelope
timestamp mismatch remained a fixture error. Original18605 exited1/1failed in9.9045s because no
publisher change had occurred for its attempted commit; this is not a projection RED. Once the
fixture explicitly committed the compatible actual facts, original99048 exited1/1failed in14.9297s
at Ledger after successful Core reconciliation/preparation (genuine projection RED).

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~SelectedWorkspaceTests|FullyQualifiedName~LifecycleFenceDefersLaterTail" --logger "console;verbosity=normal" --logger "trx;LogFileName=workspace-correction-focused.trx" --results-directory .relate/app-startup-review
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~CanonicalApprovalThenCompatibleLinkedImport --logger "console;verbosity=normal" --logger "trx;LogFileName=linked-multiple-approval-red.trx" --results-directory .relate/app-startup-review
```

Original53755 passed14/0/0,exit0,1.3741min. A same-scope audit then extended the existing real
regression to two ordinary approvals: a newer source's final head must never become an earlier
approval's predecessor. Original72814 exited1/1failed in16.2082s at Ledger, before preserving that
reported edge through replay. Final-source focused/full verification follows below. The Unix
mode body returns on Windows: no local Unix execution or Unix behavioral RED is claimed; actual
Linux/macOS assertions require platform CI. No None/file approval, source-bound publisher,
shared-pointer repair, other-folder source or real Root data is changed.

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~SelectedWorkspaceTests|FullyQualifiedName~LiveWorkspaceTests|FullyQualifiedName~LiveLaunchTests|FullyQualifiedName~LifecycleFenceDefersLaterTail" --logger "console;verbosity=normal" --logger "trx;LogFileName=workspace-correction-final-focused.trx" --results-directory .relate/app-startup-review
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --logger "console;verbosity=normal" --logger "trx;LogFileName=workspace-correction-app-full.trx" --results-directory .relate/app-startup-review
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~CanonicalApprovalThenCompatibleLinkedImport --logger "console;verbosity=normal" --logger "trx;LogFileName=linked-pending-head-red.trx" --results-directory .relate/app-startup-review
```

Original86640 passed61/0/0,exit0,1.9334min. Before the full build a final bound check ensured
the appended exclusion also fits its next read limit. Original71437 then passed311/0/0,exit0,
4.8866min. During that unchanged run, source inspection found the pending imported-head gap;
the original was retained to terminal before editing. This full result does not verify that later
correction. A pre-approval refresh assertion added to the same real-store test failed in
original87412 (exit1,1failed,9.4703s): the imported H0 and pending H1 must coexist without making
the feed unavailable. The correction compares composed heads only across source projections,
each of which already applies the same actual canonical prefix. The test now checks both pending
states, the H2→H1→H0 chain, canonical Words/proposer/evidence, source-order reversal at the same
real fence and rejection when conflicting source claims have no bridging prefix. No sorting or
source ordering chooses a winning head, and source claims do not create resolution effects.

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~SelectedWorkspaceTests|FullyQualifiedName~LifecycleFenceDefersLaterTail" --logger "console;verbosity=normal" --logger "trx;LogFileName=workspace-correction-stable-focused.trx" --results-directory .relate/app-startup-review
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --logger "console;verbosity=normal" --logger "trx;LogFileName=workspace-correction-final-full.trx" --results-directory .relate/app-startup-review
```

Original79200 passed14/0/0,exit0,1.4530min, including the pending states/source-order test.
Before the final full build, only four assertions were added to that same case for exact actual
proposer/evidence/Words and the two resolved candidate identities; production remained identical.
This correction candidate is frozen for independent source rechecks; the final full result is
pending until recorded separately. Earlier full307 and pre-pending311 are not substituted for it.

## Accepted DAG history preservation

The first correction was frozen as `d0ecc1e`; original53451 passed311/0/0,exit0,4.6163min on
that exact commit. A subsequent review required preserving the already accepted non-linear
source graph. That full result is pre-DAG evidence, not acceptance of this repair.

One scene-owned predecessor table now retains every explicit source SUPERSEDES edge, with
copied read-only adjacency and one visited-stack ancestor traversal. The old scalar is only a
unique-parent compatibility view. Independently composed sources must agree on complete known
adjacency; conflicting edges are rejected, never unioned into a new history. Actual canonical
approvals add/preserve the reported predecessor set and leave the imported graph/origins intact.
Stale holders, installed Timeline history and Memory links use that same adjacency. Timeline
asserts no unique replacement end when several replacements are reported. The compact checkpoint
canvas chooses the actual head or observed pending candidate, displays a direct predecessor and
reports a multiple-replacement count; it does not invent a linear source history.

The actual pinned-loader/Store regression accepts H2→H0,H1, records controlled hook-return
observations on each branch (not imported deliveries or native harness proof), checks both stale
branches/Timeline history and renders both Memory replacement links. An ordinary proposal and
composer approval adds H3→H2 while all three old recipients/history nodes and immutable origins
remain. The returned predecessor view rejects mutation. No graph/schema contract is narrowed.

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~ImportedDagRetainsBoth --logger "console;verbosity=normal" --logger "trx;LogFileName=imported-dag-red.trx" --results-directory .relate/app-startup-review
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~ImportedDagRetainsBoth|FullyQualifiedName~CanonicalApprovalThenCompatibleLinkedImport|FullyQualifiedName~ReplayTests|FullyQualifiedName~RecordedViewsTests|FullyQualifiedName~WindowTests" --logger "console;verbosity=normal" --logger "trx;LogFileName=imported-dag-focused.trx" --results-directory .relate/app-startup-review
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~SelectedWorkspaceTests|FullyQualifiedName~LifecycleFenceDefersLaterTail|FullyQualifiedName~ReplayTests|FullyQualifiedName~RecordedViewsTests|FullyQualifiedName~WindowTests" --logger "console;verbosity=normal" --logger "trx;LogFileName=workspace-dag-final-focused.trx" --results-directory .relate/app-startup-review
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-build --no-restore --logger "console;verbosity=normal" --logger "trx;LogFileName=workspace-dag-full.trx" --results-directory .relate/app-startup-review
```

Original59620 exited1/1failed,9.5146s: after successful actual import, stale-holder output was
empty instead of the two observed old-branch recipients (genuine DAG RED). Original69783 exited1
with33passed/1failed,26.6322s: ancestry/Timeline/read-only checks passed, but the Memory fixture
had not selected its revision card. Selecting that actual revision is a fixture correction,
not a new product defect. Final affected/full results will be recorded separately; all previous
Unix/native/source-publisher/full-B7 limits continue to apply.

Original79510 passed47/0/0,exit0,1.4859min on the stable DAG production/test source. Only this
evidence note followed that build. The immutable DAG correction is available for source rechecks;
the final `--no-build --no-restore` full App run remains separately pending.

## Exact visible canvas endpoints

Original91047 completed the full210b9a6 build with312/0/0,exit0,4.7449min. Its immutable code
reviews closed the original/DAG fixes but required one canvas guard: a delivery for a revision
omitted from the compact two-node preview must not be drawn from the visible current node.
The loop now draws relationships only for the exact rendered revision IDs, while the complete
three observed deliveries and DAG remain available in the scene, Timeline and Memory.

The same accepted-DAG test now uses `import.checkpoint`, captures the actual canvas and checks
visible H0/H2 nodes with packet0/packet2 only. It verifies that hidden H1 and its packet1 target
are absent from that preview, then checks both Memory ancestry links and the ordinary approval
as before. This adds no new layout or public API.

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~ImportedDagRetainsBoth --logger "console;verbosity=normal" --logger "trx;LogFileName=canvas-dag-endpoint-red.trx" --results-directory .relate/app-startup-review
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~ImportedDagRetainsBoth|FullyQualifiedName~WindowTests|FullyQualifiedName~RecordedViewsTests" --logger "console;verbosity=normal" --logger "trx;LogFileName=canvas-dag-endpoint-focused.trx" --results-directory .relate/app-startup-review
```

Original61280 exited1/1failed,10.1923s: packet1 was a rendered target while its actual H1 node
was not rendered (genuine endpoint RED). With the guard, original70042 passed23/0/0,exit0,
13.1421s. Only this evidence note follows that build; all other source is identical to210b9a6.
The coordinator holds another full run until both final narrow source rechecks close. The earlier
full312 result is explicitly pre-guard evidence, not final-current-source verification. No original
test process remains live, and no unchanged test rerun was started.

## Final reviewed local verification

Both independent source rechecks closed `3ca5e1a20ddb070010db5fa70642c248ca6ef587`
with no required findings. The coordinator then released one final full App run against the
unchanged build from original70042:

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-build --no-restore --logger "console;verbosity=normal" --logger "trx;LogFileName=workspace-startup-reviewed-full.trx" --results-directory .relate/app-startup-review
```

Original60119 was retained to terminal: exit0,312passed/0failed/0skipped, console total4.7852min.
The durable TRX independently records312total/executed/passed and zero failed/notExecuted/error/
aborted/timeout, with start-to-finish duration00:04:47.1266540. Console output was retained in
`workspace-startup-reviewed-full.console.log`; the original process exit was persisted as0 in
`workspace-startup-reviewed-full.exit.txt`. All three files remain ignored beneath the results
directory. All seven frozen source/note hashes matched before and after the test, with a clean
tracked tree/index before this evidence-only note. No source or test bytes changed and no
unchanged rerun followed.

This supersedes the earlier pending local-full notices for the final guard. It closes the local
App increment only: the Unix permission test body returns on Windows, so actual Linux/macOS
assertions, Main integration/platform acceptance and full B7 remain separate. No actual SDK,
model, native UI, reference project or real Root data action ran during this verification.
