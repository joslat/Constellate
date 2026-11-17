# B7 stable reopening and fresh-session acceptance

17 November 2026. Scope/acceptance audit begins only after the file-approval exit gate passed.
Base1244c36511bf5761e39060f34e67a67f3892810c has complete local/all3CI1671/0/0 plus both source
reviews and actual controlled App-owner approval/publication evidence. Metadata-only accepted
recordbd91b32030e8a6a303ad1bab0e8053407a9b7825 changes no executable source/tests.
Follow [the bounded brief](../tracks/B-stable-reopen-acceptance.md), approved R8/twelve cases,
execution-rules.md and build-authority.md. Full B7/live/whole-track acceptance is still open.

**Current continuation:** the [nested initializer increment](2026-11-17-nested-initializer.md)
closes both source reviews and passes full Host223/0/0; Main969c687 complete Windows1766/0/0,
build/replay/297stable hashes now accept B10. The [reviewed Windows-first refinement](2026-11-17-windows-first-checkpoint.md)
names B10 as the usable Windows exit for C15/C9. Full portable B7 remains open before H6,
including native OS evidence and the unexplained hosted refusal. The entries below retain
chronological earlier pending states; current B10 acceptance is not inferred from them.

## Read-only source audits

Store author and a separate App auditor inspect current source without edits, builds, tests,
native/UI/process execution, Git mutations or reference-project actions. Root reads the policy,
existing App/Store/Host fixtures and transport helpers. No production defect/new API is proved;
the primary missing evidence is cross-boundary acceptance.

Observed existing assertions include:

- Store SharedMindLifecycleTests293: actual child stop/start with complete lifecycle/event-page
  comparison and immutable retry. Cases160/348 cover recurrence generations/unrelated-note
  stability, but do not actually approve the obsolete candidate after recurrence.
- Lifecycle220 races reads with SESSION approval; file-specific resolution/race remains unproved.
  FileCandidateApprovalTests201/321 already cover dirty A+B and interrupted publication/restart.
- SelectedWorkspaceTests655 retains imported exact Unicode/CRLF, workspace/store/receipt prefix,
  ended old sessions/new session IDs and Seq12; not post-file-approval reopening or old-token
  rejection on the fresh host.
- Accepted actual file-owner case21 ends with raw post-close Store readback, not another App owner.
  Its explicit headless card/Send/None words/publication and owned cleanup are real controlled
  integration evidence; they must not be relabelled as the remaining reopen journey.
- SelectedWorkspaceTests560 covers same-path contention;613 sequential linked-home reuse;
 404 compatible published linked history/origins. Cross-linked contention and divergent App
  startup/cleanup remain unproved.
- App probe-based lost-ACK/fence tests protect UI authority and same-connection retry but cannot
  establish disk restart, native handle freshness or actual concurrent file resolution.
- Existing real Host/MCP loop and in-process None composer tests do not perform an actual Git
  clean-clone-to-empty-store-to-fresh-MCP journey. No such Git clone test is located in source.
- Known-commit/no-vault capture is not yet complete reconciliation acceptance. Some source/error
  and old-version refusal boundaries have code/comment evidence but need explicit runtime proof.

The bounded brief maps all twelve R8 cases to existing evidence and remaining work. Root owns
the Host clone/MCP integration, D the App workflow extensions, A the domain guard/fence cases.
The historical writer runtime fixture strategy is a separately open concrete source audit;
no proxy/comment is accepted as its runtime result and no archive/build is performed yet.

## Initial disposition (historical)

Scope reviews are closed and owned implementation is active. Actual targeted outcomes and
execution-context corrections are recorded chronologically below. Final implementation reviews
and integrated acceptance remain pending; runtime stays serialized under Root grants.
Native/manual UI, actual Copilot/C7, independentF8 and later additions remain outside this slice.

## Concrete legacy-v1 source audit

The Store auditor locates actual v1 writer5f71a04ea415439351cad322caf0199ceabd524e. Its
RelateMindStore.OpenAsync27–31 calls Initialize;34–40 reads ConstellateSchema and rejects
version!=1 with DataIntegrityError before bindings41, DDL53–59, workspace publication61,
Bootstrap64 and RecoverExports66. A later212b26667a41f42ed7f959a02838bf4d9af7e321 preserves
that entry/guard. No compiled legacy DLL/EXE/package fixture exists in tracked tests.

The complete old implementation is7C#files/1068lines/70667bytes: RelateMindStore,
LedgerProjection, LedgerCommands, LedgerReads, MindExport, RelateProcess, WorkspaceBootstrap.
Its project references Contracts/Mind and the same Neo4j.Driver6.3.0, embedding schema/releases;
the old/current release manifests agree. API compatibility is source-supported, not compiled.

The brief now proposes an explicit immutable first-party test-library fixture with extern alias,
fixed source/resource hashes, no source edits/stubs, and a positive-v1→realmigration→samelegacy
refusal/no-mutation test. This is a justified test-only project exception, not a new production
layer. It works with shallow checkout without fetching source or building at test runtime.
Historical code would run against current compatible dependencies; no exact historical binary
claim is made. Scope reviewers must accept the concrete strategy before file creation/build.
No historical fixture, project, archive, branch/ref, build or runtime was created in the audit.

## Scope closes both independent reviews

Correctness and design/privacy each close without required findings at briefSHA256
A2574151E486BF6D8C925D464A8B3400D2207EC4FFC50F65CDF0F50B9EDB7D33 and pre-status reportSHA256
04898BCDAD1E9985B837CC4066FC9D0B5373EA24B3449C599A5942AD71479EF2. Root independently verifies
both exact files before adding this outcome. Both reviewers inspect the real historical5f71a04
entry guard and accept the bounded test-only7file extern-alias fixture, while preserving the
need to compile/execute its positive control/migration/refusal/no-mutation proof. This is not
runtime compatibility acceptance. No reviewer edit, build, test, native/UI or Git write occurs.

All12R8 cases remain covered by either actual existing assertions or explicit new acceptance
work. Exact provenance/fresh-authority/clone-history boundaries and ownership/slot/review gates
remain intact. Final code still needs both implementation reviews and integrated/platform tests.
Root may now save this scope and assign the owned App/Store and Root Host integration work.
First-party historical fixture reuse/provenance will be disclosed in docs/reuse.md at integration;
no external reference project is read, copied, built or executed.

## Owned implementation and first targeted operations

App and Store owners preserve their prior clean branches and create track/app-stable-reopen
and track/store-stable-reopen from exactbcb1679f01cbfce601fdbe77926ac6c1a5daf061. Root owns the
Host integration test in Main. Source editing is independent; no local runtime overlaps.

Store authors11new acceptance cases and the reviewed historical fixture: seven exact C# plus
oldschema/releases, allnineassets checked against original Gitblob/SHA/length, Apache-2.0
rootLICENSE provenance. The nested test-only project uses explicit resource/compile whitelists
and extern alias; no production/Contracts/Rootdocs changes. No Storebuild/restore/runtime yet.

App owns only SelectedWorkspaceTests.cs,newSelectedWorkspaceReopenTests.cs(partial sameclass)
and StableReopen.md. Pending/postapproval repeatedownerreopen, freshauthority/newhostoldbearer
rejection, linkedcontention and divergentstartup/cleanup are authored without production changes.

Root extracts the existing controlled imported-head setup into one shared test helper and adds
CleanGitCloneRestoresPublishedWordsAsImportedHistoryForAFreshMcpClient. Original45713 runs:

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore -m:1 --filter "FullyQualifiedName~CleanGitCloneRestoresPublishedWordsAsImportedHistoryForAFreshMcpClient|FullyQualifiedName~SessionlessComposerApprovesAnObservedFileEditWithoutInventingAProposer" --logger "trx;LogFileName=clone-integration-v1.trx" --results-directory .relate/stable-reopen/host-clone --logger "console;verbosity=minimal"
```

It compiles and terminates exit1,1passed/1failed/0skipped in27seconds tests. Root reads saved
TRX2executed,0errors/timeouts/notExecuted and exit1. The existing None composer case passes;
the new case fails BEFORE Gitclone at the tracked-path assertion: .mind/.cypherlite.writer
is staged. Its hand-authored legacy two-line ignore fixture had not run the accepted initializer.
This does not prove a publisher/initialization production defect or a completed clone/MCP journey.
Before changing setup, Root verifies and preserves exact sourceC35B19264C1111D09FC70692F1829A34D6DAB3B56D1F18F6A201DE240510EF0D
as ignored clone-integration-v1-source.cs. The new case now invokes the real
WorkspaceInitialization.PlanAsync/ApplyAsync before source opening/export/commit, including its
managed sidecar exclusion; the unchanged existing case retains its legacy fixture. Retest waits
for its slot, with no custom ignore workaround or production edit. Original45713slotreleased.

App's first controlledtarget executes directly in chunk2298c0 and exits1 during compile before
test discovery/TRX: AvaloniaStatsTask cannot write its profile build-service log in the sandbox.
Allthree source hashes stayunchanged; this is not a behavioral RED. Root grants one new
require_escalated normal-owner attempt, matching prior Root build context. Original6457 is
LIVE: same source/filter, unique app-r8-v2 artifacts, App/App.Tests compile and adapter starts.
No telemetry/environment/profile ACL setting changes occur. The owner alone retains/polls6457;
no final verdict is claimed. Store is next in the queue, then Root's corrected Host fixture.

All code changes remain acceptance tests/fixtures, with no demonstrated production defect yet.
Accepted1244c36local/all3CI1671 remains baseline; no new whole-suite/B7/nativeCopilot claim.

## Latest targeted results and review timing

Root Host original 5900 is terminal, exit 0: 2 passed, 0 failed, 0 skipped in 32 seconds.
It used the command above with `clone-integration-v2.trx` instead of the v1 filename. The saved
TRX is Completed and both individual cases passed. The saved exit is 0; current test source and
pre-run SHA-256 both equal B550B546C1AC584FA09FE4727A187F7F5F75D7E50E9FC2199C8A1618C0EBCE85.
This verifies actual approval/publication, offline Git clone, empty-store restoration and fresh
authenticated MCP reads in the controlled fixture. It does not establish actual Copilot execution.
Artifacts are `.relate/stable-reopen/host-clone/clone-integration-v2.{trx,log}` and the matching
exit/source-hash files. The runtime slot is released after the original terminates.

Store original 45156 is terminal, exit 0: 22 passed, 0 failed, 0 skipped, including all 11 new
cases. Its real historical implementation wrote v1, refused the migrated v2 store and preserved
the asserted facts. The frozen candidate is 973d9fc1a89660141417c0dce271217c3ab975bb, with
19 owned paths and no production/contract changes. All tested executable and nine historical
asset bytes are preserved. An initial failed whitespace check was committed as 5bc658b and is
retained transparently; an explicit metadata-only child recognizes CRLF on the exact provenance
path while retaining blank-at-eol, blank-at-eof and space-before-tab checks. Final diff check and
clean-tree checks pass. Both independent implementation reviews are now active, not accepted.
Exact command, manifest and run artifacts are in the Store component evidence note.

App original 6457 is terminal, exit 1: 17 passed, 1 failed, 0 skipped out of 18. Compilation
succeeded. The new assertion conflated captured Words.At with the later approval event time;
full Words equality passed. The corrected oracle compares each timestamp with its real source.
A separate source audit also found that the passing divergent-source negative had an orphan
revision, so it did not prove rejection of a valid divergent head. Its fixture now first asserts
valid linked history. No production defect is claimed from either test correction. The exact
v2 source/results remain preserved; its archived source snapshot was reconstructed and hash
verified after the initial oracle correction, rather than copied before that edit.

Corrected App original 29595 is running in the normal owner context, using the same
SelectedWorkspaceTests filter and unique `.relate/app-stable-reopen-v3/` artifacts in its owned
worktree. The owner alone retains/polls it. It holds the sole local runtime slot; no other test
or build runs concurrently. No environment, telemetry or ACL setting changed.

The user asks whether workflow integration and UI/code reviews should wait. The decision is to
review the available journeys now, then repeat at B7 and live-phase exits. Existing real
App/Host/Relate and headless UI tests cover meaningful journeys; new tests target missing
cross-boundary behavior. Native/manual usability and the actual four-chat Copilot recording
remain unrun. Full R8 component/integration/platform checks and final reviews remain pending;
accepted 1244c36 / 1,671 per platform is still the baseline, not a total for this unfinished slice.

## Store frozen-source review disposition

Independent correctness (stable_reopen_store_correctness) and design/privacy
(lifecycle_design_review) both close without required findings at Store 973d9fc1a89660141417c0dce271217c3ab975bb
against bcb1679. Each verifies the clean 19-path boundary, empty production/Contracts diff,
actual original-source provenance, scoped whitespace checks and the meaningful real-writer
positive-control/migration/refusal assertions. Correctness also independently reads the saved
22 individual Passed results and unchanged tested hashes; neither reviewer executes tests.

One Low limitation is retained at FileCandidateApprovalTests.cs:412–413: concurrent operations
are started without forcing their scheduling. Assertions verify the actual snapshots and final
resolution, but do not guarantee execution of both temporal branches. This is deferred because
no failing production interleaving or required-behavior violation is identified; avoid claiming
exhaustive interleaving coverage. A demonstrated race regression would justify deterministic
schedule control. Full Store and integrated/platform acceptance are still pending.

The same independent reviewers now inspect Root's Host clone test at frozen source SHA-256
B550B546C1AC584FA09FE4727A187F7F5F75D7E50E9FC2199C8A1618C0EBCE85. App original 29595 still
owns the only runtime slot. Source review and static Git checks do not run another build/test.

## Host review correction and App candidate

Both Host reviewers identify one required Medium test-oracle finding at the old
RealLedgerFlowTests.cs:203–206. The absence query filtered on `n.workspace`, but Session, Check,
Artifact, Packet and LedgerApproval do not have that property. Its earlier zero could not
establish their absence. No production defect is asserted. Root removes that filter in the
isolated clone store and reuses the same fixed query after the actual fresh session/tool call:
zero before, four afterward (Session, Packet and two SceneEvents). The positive control makes
those property-less types visible to the tested predicate.

Both source rechecks close without remaining required findings at SHA-256
9755F5E4F62CBF98056C4AD752322C563E6AC09D1B63FB6F691D711F043BE02B. Original 44966 uses the
same targeted command with unique `clone-integration-v3` paths and terminates exit 0:
2 passed, 0 failed, 0 skipped in 32 seconds. Root independently verifies Completed, both
individual Passed outcomes, zero errors/timeouts/notExecuted, saved exit 0 and equal pre/current
source hashes. Earlier v2 remains evidence for its narrower scope. No production code changed.

App original 29595 is now terminal, exit 0: 18 individual Passed outcomes, 0 failed/skipped and
zero errors/timeouts/notExecuted. Root independently reads its saved TRX and exit. Author freeze
e74af922f1e135621a0164c3b2121c053854edde has exactly three owned paths; tested C# hashes are
unchanged and only the component note changes after execution. Both final App reviews are
active. Design flags a required privacy correction in the new freshness helper: Assert.Empty
on intersected bearer strings could print a reused secret if that regression occurs. Replace it
with a Boolean overlap assertion and fixed failure label after the frozen-source review ends.
This is a test-diagnostic finding, not a reported bearer leak or production defect.

The reviewed Store candidate is applied to Main without committing. Root verifies all 19 paths
match 973d9fc and all nine historical asset SHA-256 values match provenance. `docs/reuse.md`
discloses each historical path, first-party Apache-2.0 licence, commit/blob provenance, unchanged
bytes and current-dependency limits in the same pending integration change. Both Host reviewers
also check that disclosure without findings.

Root full Store original 91732 holds the sole runtime slot. It restores/builds the nested fixture
and starts the complete Store component, with no concurrent App/Host runtime. Exact command:

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release -m:1 --logger "trx;LogFileName=store-r8-full-v1.trx" --results-directory .relate/stable-reopen/store-full --logger "console;verbosity=minimal"
```

Unique log/TRX/exit and source-hash manifests use `.relate/stable-reopen/store-full/`.
No complete result is claimed while the original operation is live. Full App/Host/solution,
current-source platform checks and final B7/workflow acceptance remain pending.

## App correction review and exact Main handoff

Both App reviews finish at e74af922. Correctness has no required findings. Design/privacy's
one required Low is the secret-overlap assertion diagnostic described above. The owner fixes
only the helper and evidence note in explicit child 993dd3fe0d2bec9184aa731d729e7679608f4447.
Both read-only rechecks close without remaining required findings: the Boolean predicate is
unchanged, failure output receives only a Boolean and fixed `coding-secret-reused` label, and
the earlier source limitations/results stay explicit. No child runtime is inferred from e74's
18 passes.

Root applies both reviewed App commits without committing and verifies exact equality to the
final candidate across all three owned paths. Main SHA-256 values:

- SelectedWorkspaceTests.cs: 5894F184997A79BAF33BB98E7A31DFFE5BD7CEB496D11FEEDA169DEE1F541223.
- SelectedWorkspaceReopenTests.cs: BE8869522557FBA065D08D7D37F13A1C199082BF3B680E82A03D0636D1A59575.
- StableReopen.md: FE9F57CF3AA980A60A26EA73444A2EC0B08FC62EDE4A9B49A1F49CEBEDE7766C.

The reviewed Store handoff and corrected Host test were preserved in local e57e38e. No new
production source or executable contract was required by this checkpoint. Root's complete
solution run will cover the corrected App and full Host/Store together; a duplicate focused
App run is unnecessary before that required integrated run. Full Store original 91732 still
holds the sole runtime slot until its original terminal result is observed.

## Twelve-case integration audit map

This maps assertions, rather than declaring acceptance from test names. New source still needs
the complete integrated and platform results. Paths below are under the corresponding test
project; the brief records the ownership and prior evidence for reused coverage.

| R8 | Actual requirement/oracle in the available tests |
|---|---|
| 1 | App SelectedWorkspaceTests and ReopenTests compare original identity/store, full serialized canonical prefix and immutable receipts including actual close acknowledgements; fresh sessions/grants/secrets/directories and old401/new200 on the new protected host. Store SharedMindLifecycleTests:293 performs actual child restart and immutable retry. |
| 2 | Host RealLedgerFlowTests:115 performs real initialization, approval/export, commit, offline Git clone, genuinely empty Store import and fresh authenticated MCP read. Corrected global runtime-label absence has an actual four-node positive control. |
| 3 | Host compares exported/imported IDs, exact Unicode/CRLF, offset timestamps, predecessor/derivation history and clone Origin. App preserves imported source claims alongside canonical approval and labels the live overlay; import does not recreate composer authority. |
| 4 | SharedMindLifecycleTests invalid/cancelled imports, source/head conflicts and restart retries compare unchanged graph/Seq/receipts/source. Existing file retry and publication recovery cases cover immutable retries after later state changes. |
| 5 | App actual owner journey observes a pending edit, reopens unchanged, explicitly sends exact human words, publishes and reopens twice. FileCandidateApprovalTests verifies obsolete, unauthorized, concurrent and head-competing requests. |
| 6 | App actual home/linked contention and valid divergent source rejection verify before-coding failure, original child closure, unchanged facts and corrected home recovery. MindPublisherTests verifies source-bound intent recovery and rejects linked retargeting. |
| 7 | SharedMindLifecycleTests:160/348 check unrelated-note identity, retire/revert and immutable old retries. New FileCandidateApprovalTests:375 actually rejects obsolete B after both B→A→B and B→C→B before approving the new generation. |
| 8 | FileCandidateApprovalTests:62 changes/reconciles B after actual A approval while retaining A's result/generation and immutable retry. Cases201/321 exercise two dirty notes, publication conflict, surviving disk edits, restart and explicit recovery with unchanged original receipts/results. |
| 9 | FileCandidateApprovalTests:405 compares observed lifecycle snapshots with the actual canonical approval fence; scheduling is not exhaustive. App scrubbing excludes current imported/candidate overlays and Return to Live restores them. |
| 10 | Store unknown-version and source-less/different-source pending-export guards preserve version/Seq/facts. Actual historical writer has a positive v1 write, real migration and same-writer refusal. New real-source scope/Git/missing-object negatives and existing branch-switch publication checks protect writes. |
| 11 | Actual App composer approval and repeated owner reopens retain H's original approved source claim while live H is superseded and R carries exact human words, separate capture/approval times and real canonical lineage; no resurrected file card or false imported authority. |
| 12 | Existing pinned unborn absence plus new known-commit/no-vault reconciliation retain empty historical authority across later commits. Null-commit/non-null-tree, invented baseline history, real Git errors and a removed pinned blob are rejected without domain/source mutation. |

No native/manual usability, actual Copilot/model-produced source, independent F8 account display,
later collaboration/memory feature or release acceptance is inferred from this matrix.

## Full Store result and integrated run

Root's original full Store 91732 terminates exit 0: 215 passed, 0 failed, 0 skipped in
5 minutes 53 seconds. Saved TRX is Completed with 215 individual Passed results, zero
errors/timeouts/notExecuted and saved exit 0. All 68 pre/post tracked source hashes match.
Artifacts and exact command are above. This includes all 11 new R8 cases and prior Store
behavior on the integrated reviewed source; it does not establish full solution/platform acceptance.

App integration is saved in local d478433bd35801477c3821df37665c37ff32fb3c. Root confirms that
the only `src/` differences from accepted 1244c36 are two component Markdown evidence notes;
all production C# and executable contracts remain unchanged. The existing authored replay proof
therefore still covers the same product source; it is not relabelled as an actual live recording.

Root complete solution original 66181 is LIVE and holds the sole runtime slot. Exact command:

```powershell
dotnet test Constellate.slnx -c Release --no-restore -m:1 --blame-hang-timeout 5m --blame-hang-dump-type none --logger "trx;LogFilePrefix=stable-reopen-reviewed-integration" --results-directory .relate/stable-reopen/reviewed-full --logger "console;verbosity=minimal"
```

It rebuilds the integrated source and starts the actual fixture suite. Its unique
`.relate/stable-reopen/reviewed-full/` files retain source-commit d478433, all 282 tracked
pre-run source hashes, original log, per-suite TRX and eventual exit/post-run hashes. No full
verdict is inferred from compilation or the earlier targeted runs. Root retains/polls only
66181 until terminal; no restart from silence or an observation timeout. Component owners have
no active runtime. No code changes are permitted while this exact-source verification runs.

Read-only GitHub connector evidence confirms the approved destination remains private
`joslat/Constellate`, default branch main, whose current remote head is still accepted1244c36.
No new push or CI run has occurred. After successful integrated verification, publish the
reviewed source without force to that standing-approved destination and verify the original
new-source CI run on Windows, macOS and Linux. B7 remains open until that evidence and the
usable-workflow audit meet the exit gate. C7/F8 and the complete live phase remain separate.

## Current controlled visual comparison

During original 66181, Root reads the newly generated Memory/file-edit PNG and current design
preview `docs/mockups/25-memory-a-decision.png` using local image inspection. The actual PNG
was written at 13:34:18 UTC, after this run started. It comes from
FileCandidatePresentationTests.FileInspectorShowsObservedFactsAndNoInventedProposerBasisOrTime,
whose explicit controller fixture is labelled controlled lifecycle/no harness attached. This is
a controlled presentation render, not the actual App-owner/Relate journey or a native screenshot.

The navy surfaces, selected paper-white outline, mono identities, row/history grouping, fixed
side panel and pinned composer follow the current Memory design. Imported history and the
operational edit are visibly separate. Missing harness/usage/delivery/check facts say not
reported; the borrowed fixture's Send stays disabled with its explicit reason. Different
example text and item counts are fixture observations, not attempts to invent the mockup's
sessions or percentages. This comparison identifies no required R8 rendering change.

One Low wording limitation is deferred at MemoryView.cs:30: the disabled search input says
“unavailable in this recording” even in this connected fixture. Track G's future Ask the mind
integration should supply the actual available/unavailable state and replace this placeholder.
The input is visibly disabled and no recall capability is claimed or executed; this does not
block the required B7 opening/approval/reopening behavior. No production edit or new runtime is
made during the exact-source verification. Native/manual usability remains unrun.

An exact PNG copy and source/design provenance are retained under ignored
`.relate/stable-reopen/ui-review/file-edit-controlled-d478433.{png,json}`. PNG SHA-256 is
01F484D792780F24055C757FC4E246FC90BBE55DFC8560F48F63976FBDA7FDEF; test-source SHA-256 is
CC4849F144DEE5D14DD8F8F23E8F7332A5EE654270C0342498DB40519AFE4DC7. The image review is
evidence of the observed render only; it does not turn the still-running App/full suite green.

Root also compares the newly generated controlled passing workflow with current design21.
The R1 failed check and R2 passing check occupy their actual file/session paths; the selected
white path reaches the issued R2 and human words. Importer and Proposer both remain stale when
the controlled recording has not issued them R2; no mockup-only delivery, live-session halo,
AgentEval mark or quota percentage is invented. Actual rapid timestamps and ended sessions
remain visible. Inspector provenance can scroll while the composer stays pinned. This is the
existing public-action test with deliberately inspected test-authored source, actual
Relate/HTTP/MCP/checks and headless rendering, not actual Copilot output. The exact image and
manifest are `.relate/stable-reopen/ui-review/passing-controlled-d478433.{png,json}`; image
SHA-256 is 2CEAD4538860FF096FADB516721ABD93BFB2DDBAE7EBA59FB74FDACA1F20CC6D.

Root's bounded workflow source audit reads LiveWorkspaceSession.OpenAsync/CloseAsync,
ComposerService and the fixed four-tool dispatcher/catalogue. Startup binds/reconciles the
source and recovers exports before creating fresh coding scopes. Close retains Host/Store while
original coding/check work drains and releases the home lease after confirmed process closure.
Composer capture preserves supplied words and its own capability; agent tools have no approval
route. This identifies no additional required change. It is a coordinating source audit,
supplementing the already closed independent implementation reviews, not another executed test.

## Integrated App component result

Within original full solution 66181, App now terminates successfully: 330 passed, 0 failed,
0 skipped in 7 minutes 30 seconds. Root independently verifies the saved App TRX is Completed,
has exactly 330 individual Passed outcomes and zero errors/timeouts/notExecuted. The actual
owner/reopen and valid divergent-source cases both pass on the secret-safe corrected source.
Fixture61, Budget72, Checks31, Contracts169 and Memory1scaffold also pass their component steps.
Host is running next. The overall original is still LIVE; no full-solution exit or current-source
platform success is claimed. The source manifest remains the fixed 282-file pre-run snapshot.

Original 66181 subsequently passes full Host211, Mind6, Recorder585 and Hooks4. Root reads all
ten completed TRX files: exactly 1,470 individual Passed results across ten unique expected
suites. The final Store component is now running; the overall original remains LIVE.

The solution build log reports LegacyStoreV1 under `bin/Debug` although the overall command
uses Release. Earlier standalone full Store91732 built that fixture under Release and passed215.
The fixture is not an explicit solution member; no historical source configuration conditionals
exist. A bounded read-only design assessment identifies a Low build-consistency correction:
ordinary solution membership, with no hardcoded configuration or MSBuild override. Installed
SDK target source is consistent with unmapping an absent referenced project's configuration and
defaulting it to Debug; an exact causal build trace is not claimed.

Root accepts that correction within its existing shared-wiring ownership. After 66181 is terminal
and all 282 hashes are verified, add one fixture solution entry and correct the component note's
“no solution entry needed” wording. Freeze that minimal change for both reviews, then verify
the real Release solution build and affected historical-writer runtime before new-source CI.
Immutable historical code/resources and the aliased reference stay untouched. This is not a
domain defect or invalidation of the actual historical-source proof. Nothing is edited or
restarted while the original fixed-source run remains live.

## Complete local result and corrected Release wiring

Original 66181 is now terminal exit 0. Root independently verifies all 11 expected suites and
1,685 individual Passed outcomes, 0 failed/skipped, Completed summaries, zero errors/timeouts/
aborts/notExecuted, saved exit 0 and all 282 before/after/current source hashes equal. The final
Store step passes215 in5 minutes39 seconds. `.relate/stable-reopen/reviewed-full/verified-results.json`
retains the independent summary at d478433. Suite counts are Fixture61, App330, Budget72,
Checks31, Contracts169, Memory1scaffold, Host211, Mind6, Recorder585, Hooks4 and Store215.
The original runtime slot is released; it must not be polled or rerun as a live operation.

After that verification, Root adds the single ordinary fixture Project entry to Constellate.slnx
and corrects the Store component evidence note. Both correctness and design reviewers close
without findings at solutionSHA B3BDB0BF36E65A5F76CB63B3C6977DD6FB909C2F8C52BB8E7F402B56886B9D9C
and noteSHA 8C7176E729DB16C3CA0B1576DF4C31CBB308A9F82631385B0F42B5C255A8979E. No fixture
source/resource/project/alias, package or production change is introduced. No new test suite.

Corrected-config verification runs sequentially in the normal owner context:

```powershell
dotnet build Constellate.slnx -c Release --no-restore -m:1 --verbosity minimal
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-build --no-restore -m:1 --filter "FullyQualifiedName~LegacyWriterRefusalTests" --logger "trx;LogFileName=release-map-v1-legacy.trx" --results-directory .relate/stable-reopen/release-mapping --logger "console;verbosity=minimal"
```

Build original72922 terminates exit0 in23.13seconds: Build succeeded,0Warning(s),0Error(s),
and the actual fixture output is `bin/Release/net10.0/Constellate.Store.Relate.LegacyV1Fixture.dll`.
The affected runtime terminates directly in chunk e1cf3b, exit0,1passed/0failed/0skipped (4seconds
tests). Saved TRX has one individual Passed outcome. Both exit files are0. All282 revised-source
hashes match before/after/current. Compared with the completed1685 source, exactly the solution
and component note differ. No runtime is left active.

Unique build/test logs, TRX, exit files and manifests are under ignored
`.relate/stable-reopen/release-mapping/`. The1685 result keeps its original configuration scope;
it is not relabelled as a post-wiring complete local run. New-source platform CI will exercise
the complete suite on the corrected solution. The focused post-wiring probe and full build are
the appropriate affected local checks for this declarative mapping change. Existing authored
replay69051 still covers identical product C#; no actual Copilot or native/manual acceptance is
inferred. All12R8 assertions and review dispositions are mapped above; platform/B7 exit is pending.

## Reviewed publication and original current-source CI

Root preserves the reviewed correction/evidence in ba9afa70b27ad3dc4ddbf963ba03fb3a1592f5c4.
Before pushing, the GitHub connector reconfirms private joslat/Constellate and default main;
local guards verify exact approved origin, main branch, clean tree, reviewed HEAD and descent
from accepted1244c36. `git push origin HEAD:refs/heads/main` terminates exit0, advancing
1244c36..ba9afa7 without force. No transcript, credential, `.relate` artifact or reference path
is added. Production C#/projects and protected contracts remain unchanged from accepted1244c36.

Original [CI44097583475](https://github.com/joslat/Constellate/actions/runs/44097583475), attempt1,
is LIVE at exact ba9afa70b27ad3dc4ddbf963ba03fb3a1592f5c4. All three actual jobs are in progress:
Windows134088694233, macOS134088694625 and Linux134088694905. Each dashboard freshness step
already passes; restore/build/test results are not yet reported. No unchanged rerun is started.
Root must inspect the original through terminal, verify decoded exact-SHA logs/all11suites and
1,685 tests per OS plus build/freshness, and keep separate Windows initialization diagnostics.
No local runtime is active. B7/live/whole-track acceptance remains open while CI is pending.

The next original-job readback confirms Build and dashboard freshness succeed on all three
platforms; Windows, macOS and Linux are each in their Test step. No failure step or terminal
test result is reported. B7 remains open. Source is still exact ba9afa7/attempt1; no rerun,
new commit publication, local runtime or source change occurs during this verified CI wait.

Linux134088694905 is now terminal success. Root reads its decoded original job log and verifies
exact ba9afa70b27ad3dc4ddbf963ba03fb3a1592f5c4, all 11 unique expected suite summaries totaling
1,685 passed/0failed/0skipped, Build0Warning(s)/0Error(s), current dashboard freshness and actual
LegacyStoreV1 `bin/Release` output. This is corrected-solution platform evidence, separate from
the earlier mixed-configuration local complete run. Memory1 remains scaffold. Windows134088694233
and macOS134088694625 are still in Test on the same original attempt; full B7 acceptance is pending.

macOS134088694625 then terminates success. Its decoded original log independently verifies
exact ba9afa7, all 11 expected suites totaling1,685passed/0failed/0skipped, build0warnings/errors,
dashboard freshness and actual fixture Release output. Windows134088694233 is the only job
still in Test. The original whole run remains in progress; no Windows or B7 result is inferred.

Decoded completed Linux/macOS logs and independent verification summaries are saved locally in
ignored `.relate/stable-reopen/ci-44097583475/`: `linux-134088694905` and `macos-134088694625`,
each with `.decoded.log` and `.verified.json`. Decoded log newlines are normalized to LF;
the authoritative original source is each named GitHub job. No duplicate fetch, test or CI run
is required to resume their verification. Windows134088694233 is freshly confirmed in its Test
step on the same original attempt, with no terminal result or failed step yet reported.

A further verified wait confirms Windows134088694233 still in Test at14:21UTC on the original
attempt. One in-progress log read returned HTTP404/BlobNotFound; the job metadata remains live,
so that response is not a test-failure or terminal-cleanup observation. Wait for terminal metadata
before fetching its complete log. No source, runtime, CI restart or acceptance change is made.

## Original Windows failure — current repair checkpoint

Original CI44097583475 attempt1 is now terminal FAILURE at ba9afa7. Linux/macOS each remain
verified1685/0/0; Windows134088694233 reports ten completed suite summaries with1,469passed/
1failed/0skipped. Store has NO verdict: the overall Test step hits its30minute limit after Store
starts. Do not add an inferred Store count, treat cancellation as a Store pass, or retry unchanged.
Windows's separate initialization prerequisite actually passes58/58, with58 individual Passed
lines; those are not added to the main-suite count. Full decoded Windows log and scoped observed
summary are saved in `.relate/stable-reopen/ci-44097583475/windows-134088694233.{decoded.log,observed.json}`.

The actual test failure is CleanGitCloneRestoresPublishedWordsAsImportedHistoryForAFreshMcpClient:
InvalidDataException `initialization_conflict`, WorkspaceInitialization.ReplaceWindowsAsync:214,
called by the real initializer at RealLedgerFlowTests:122. It occurs before Relate, approval or
cloning. Source establishes rejection by displaced-backup ACL admission, before the retained
publisher-handle setter. It does not report which descriptor field differs. Target1 `.mind/.gitignore`
is the source-supported likely changed existing file; existing diagnostics primarily report
target2 AGENTS under different ancestry. Paired actual CI descriptors were not retained before
owned fixture disposal. A permission-policy cause or admissible normalization remains UNPROVED.

The independent reviews agree on diagnostics first: compare immutable expected access with raw
`.replaced.access` captured before privacy protection, emit only fixed bounded scalar comparison
facts, and preserve original failures. No raw descriptors/SDDL/SIDs/paths/tokens/words are printed
or uploaded. Author stable_reopen_app_audit is assigned the Host-owned worktree from740ac9d,
preserving its old branch, for a test-only initializer failure wrapper, existing diagnostic-helper
extension/meaningful tests and component note. Production guards, Contracts and actual Root data
remain untouched. Raw evidence may be copied byte-exact only to a positively owned private ignored
diagnostic leaf. No actual helper/runtime result is claimed yet.

The separate measured aggregate-budget issue has a minimal Root correction: CI Test timeout30→45
minutes plus one comment. Both exact source reviews close without findings at workflowSHA256
6F8ECEBCC90D6998AE28AB5E59CFD8EB534B6BFD91A2047C7E90E8C49C967484. All11suites, serialized
solution command, per-test5minute hang bound, no dumps, matrix/permissions/native reporting and
all assertions remain unchanged. App330 actually passes in16m26 on this runner, versus11m02 in
the accepted prior run; this is an aggregate budget correction, not a Host repair or proof that
Store hung. The change is local/unpublished and must accompany reviewed changed-source evidence.

The final native report is `not reported (no unique safe result)` and startup exit-before-readiness
is not reported because there is no completed unique Store TRX. No recurrence, cause or fix of
the older native incident is inferred. All original CI is terminal; no local runtime is active.
Current B7 work is this bounded Windows initialization diagnosis, not a later phase or whole-track
acceptance. New actual platform verification remains required after a reviewed meaningful change.

## Bounded Host diagnostic implementation and local runs

The owner preserves clean track/mind-host at cc6edf1 and creates track/host-clone-init-diagnostics
in the Host worktree from exact740ac9d. Exactly three owned paths change: RealLedgerFlowTests.cs,
WindowsAccessDiagnosticsTests.cs and WorkspaceInitialization.md. Production initializer SHA-256
remains837F281FE7B994E60424A651E2B088AED964C26AF59432C9D134686E540B883E. The real initializer
is still called and its exception is rethrown unchanged even when diagnostic capture/output fails.
The helper reuses the existing fixed-field comparator, adds raw-ACL-byte equality as a Boolean,
checks all five target IDs, reads at most64KiB through held handles and preserves exact raw copies
only in a fresh current-user-private ignored diagnostic leaf after owned/GUID/reparse checks.
No caller archive path, raw descriptor/SDDL/SID/path/token/words or new production admission rule.

Unique originals are serialized and retained under the Host worktree's ignored
`.relate/host-clone-init-diagnostics-v1`, `-v2` and `-v3`, with logs/TRX/exit/source snapshots and
four source hashes (two test files, component note and unchanged production initializer).

- Original37042 exits1 during test-project compile, before discovery/TRX: CA1416 flags a controlled
  callback's Windows-only helper call. An explicit inner OS guard fixes compiler flow analysis;
  no behavior, assertion, production policy or test result is inferred from that attempt.
- Original69287 executes63:62passed/1failed. Actual clone passes locally; the sole new archive
  fixture supplied invalid expected metadata without its observed partner, while the established
  comparator honestly gives Missing before parsing. Test setup adds the invalid observed partner
  and exact private archive-byte check; Missing precedence and production code stay unchanged.
- Corrected original63832 terminates exit0:63executed/63passed/0failed/0skipped in21.899seconds.
  The actual clone passes21seconds. Privacy, bounds, immutable private copies, redirection refusal,
  original exception/output-failure shielding and prior native/comparator diagnostics all pass.
  Owner releases the runtime slot; final independent artifact/hash checking and note-only freeze
  follow. Local green does NOT reproduce or repair the CI admission failure.

The focused command is:

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~WindowsAccessDiagnosticsTests|FullyQualifiedName~CleanGitCloneRestoresPublishedWordsAsImportedHistoryForAFreshMcpClient" --logger "console;verbosity=normal" --logger "trx;LogFileName=host-clone-init-diagnostics-v3.trx" --results-directory .relate/host-clone-init-diagnostics-v3
```

Both independent implementation reviews close without required findings at C# hashes
351ACCD8C9E2733A1A4300CE1C339C2A0AF94BA4F4A72BE9014FE000F26CB6D8 (real integration test) and
1CB7A8262579043595629BE587EB5F4E352375C1460F539A95859982A92A577C (diagnostic tests/helper).
The reviewed pre-result note is81ADD7D9D3EC010AE5117F8475CE456C2A419F2479648CCD41578BC7F3B48FA2;
any final note-only evidence change is recorded separately, without relabelling earlier runs.
Root's CI-budget YAML also parses successfully with PyYAML:45minute aggregate, same full solution,
three OSes, serialization and per-test5minute/no-dump bounds. Root saves that reviewed change in
local4adc58d without pushing an unchanged Host retry. Full Host, exact integration and meaningful
changed-source CI remain before any new platform acceptance; no production guard fix is claimed.

## Exact diagnostic handoff and full Host check

Final diagnostic candidate4c67115570445878b21e0fe7ba18e70058761eaf is clean with exactly the
three authorized paths. Both independent final rechecks close without findings; C# hashes stay
351ACCD8.../1CB7A826..., production837F281F... is unchanged, and only the post-run evidence note
changes to700719EA291147692D5857D52BC81D82EE99950D0DC9529983930DC1C930E534.
Root independently reads the saved v3 TRX:63 individual Passed, Completed and exit0; all four
before/after hashes match. This remains local diagnostic qualification, not a reproduced CI cause.

Root applies the exact three reviewed files to Main and verifies zero diff against the candidate
for those paths plus their explicit SHA-256 values. Full Host original97827 is LIVE in the sole
local runtime slot, using normal owner context and unique artifacts under ignored
`.relate/stable-reopen/host-diagnostic-full/`. Exact command:

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore -m:1 --logger "trx;LogFileName=host-diagnostic-full-v1.trx" --results-directory .relate/stable-reopen/host-diagnostic-full --logger "console;verbosity=minimal"
```

The original log, eventual TRX/exit and all relevant pre/post source hashes are retained. No
component-owner full duplicate runs; only Root retains/polls97827 through terminal. No source
changes while it runs. Root's reviewed45minute CI budget is already saved locally in4adc58d;
no new push or CI rerun has occurred. Next-source platform evidence must remain distinct from
the failed ba9afa7 original and cannot imply a repaired admission policy without observations.

Full Main Host original97827 terminates exit0:215passed/0failed/0skipped in51seconds. Root
independently verifies215 individual Passed outcomes, Completed, zero errors/timeouts/aborts/
notExecuted, saved exit0 and all190 pre/post/current relevant source hashes equal. The initializer
still hashes837F281F...; no production policy changed. Independent verification summary is
`.relate/stable-reopen/host-diagnostic-full/verified-results.json`. The runtime slot is released.

The next publication combines reviewed diagnostic candidate4c671155 and reviewed45minute aggregate
CI budget. Four added diagnostic cases make expected full Host215 and full solution1689; that
1689 is an expected next-CI total, NOT a new complete local result. The prior local1685 command,
failed original Windows1469/1/incompleteStore and Unix1685 source scopes remain intact. A new
diagnostic-enabled CI run is meaningful changed-source evidence; it must not be described as an
unchanged success retry or proof of a repaired guard. No new full local solution/replay/native/UI/
SDK/model/account action ran for this test-only change. Product C# is identical to the earlier
authored replay proof; no current actual Copilot or native/manual acceptance is inferred.

## Diagnostic publication and account-side CI startup block

Reviewed diagnostic source is saved/pushed as d0e23a01c8696dffbd6526d346a848c342f11e53 to the
reconfirmed approved private joslat/Constellate main, without force. Exact origin/branch/clean
tree/head/forward-history checks pass; Git reports ba9afa7..d0e23a0. No production C#/project,
protected contract, actual user store, transcript, credential or raw private snapshot is added.

Original [diagnostic CI44107910687](https://github.com/joslat/Constellate/actions/runs/44107910687)
attempt1 terminates FAILURE within six seconds, before setup: Windows134125227840,
macOS134125228384 and Linux134125228454 all have null steps. No test/build/freshness result
exists for this source. The Windows log endpoint returns404/BlobNotFound. Do not interpret that
as a tested source failure or reuse the previous Unix counts for this unstarted run.

The connector does not support check-suite/annotation endpoints. Root uses bounded read-only
`gh api repos/joslat/Constellate/check-suites/119401983241/check-runs`, then each named check's
`annotations`, with existing authentication. All three failure annotations say the job was not
started because of account payments or spending limits. The annotation does not identify which
alternative applies. macOS capacity and Ubuntu-label migration are separate notices, not the
job-start failure. Observed metadata is saved at
`.relate/stable-reopen/ci-44107910687/startup-block-observed.json`. No billing/account setting,
runner pin, provider, authentication flow or repeated workflow attempt is changed.

Restoring Actions availability is an account-side dependency. Root continues the unaffected
complete local integration verification at exact published d0e23a0. Original69383 is LIVE and
owns the sole local runtime slot; all original CI is terminal. Exact command:

```powershell
dotnet test Constellate.slnx -c Release --no-build --no-restore -m:1 --blame-hang-timeout 5m --blame-hang-dump-type none --logger "trx;LogFilePrefix=clone-init-diagnostic-integration" --results-directory .relate/stable-reopen/diagnostic-reviewed-full --logger "console;verbosity=minimal"
```

Current assemblies were compiled by the Release build and full Host check; no product source
changed. Unique log/TRX/exit, source-commit and all tracked pre/post source hashes are retained
under `.relate/stable-reopen/diagnostic-reviewed-full/`. Retain/poll original69383 through terminal;
no source edits/restart during the exact-source run. Expected1689 is not a result until verified.
The earlier Windows descriptor cause is still unknown and full B7/cross-platform acceptance
remains open. No Actions retry is justified until supported availability changes.

Within original69383, Fixture61, App330, Budget72, Checks31, Contracts169 and Memory1scaffold
now pass; App completes in10m26. Host is next. The original is still LIVE, with no complete
solution exit/source-hash-after result yet. No source changes or parallel local runtime occur.

Root's read-only eligibility audit checks dependencies.md, C-recorder.md and actual dashboard
predecessors/blockers. C7 still requires changed supported source-route availability; a catalogue
or green test cannot clear its retained HTTP402/QuotaExceeded boundary. A6/B8/C8/D6/E6/H3 need
that actual source/live evidence. C9 requires full B7, and F8 needs an independently supported
same-account/window display reference. Later additions remain behind the live gate. No later
implementation or fresh SDK/model/account experiment starts to fill this validation wait.
Source also confirms allowance reads begin only from the explicit refresh action; selected
workspace startup/reopen does not initiate that account read. No additional defect is identified.

Original69383 subsequently passes Host215, Mind6, Recorder585 and Hooks4. Root independently
reads ten unique completed TRX files, all1,474 individual outcomes Passed. Store is the final
suite still running. No whole-solution exit, complete1689 result or post-run hash comparison
exists yet. Source remains frozen at published d0e23a0; Actions44107910687 remains terminal
unstarted rather than a running job or tested-source verdict.

## Complete current-source local result and remaining gate

Original69383 is now terminal exit0 at exact published d0e23a01c8696dffbd6526d346a848c342f11e53.
Root independently verifies all11expected suites,1,689 individual Passed outcomes,0failed/
0skipped, Completed summaries, zero errors/timeouts/aborts/notExecuted, saved exit0 and all282
before/after/current tracked source hashes equal. Final Store passes215 in7m20. Durable summary:
`.relate/stable-reopen/diagnostic-reviewed-full/verified-results.json`. No local runtime remains.
Do not poll69383 as live, restart it, add focused runs to its total or relabel the older complete
1685 result. Current counts: Fixture61, App330, Budget72, Checks31, Contracts169, Memory1scaffold,
Host215, Mind6, Recorder585, Hooks4, Store215.

This completes available local integration evidence, not the platform/B7 gate. Latest diagnostic
CI44107910687 ran zero steps because of the account-side Actions startup restriction; original
hosted Windows44097583475 still has a genuine initializer refusal with unknown paired metadata
and an incomplete Store verdict. Current local green did not reproduce that refusal. The reviewed
diagnostic package preserves future evidence without changing the production guard.

B7 is now task-blocked on restored Actions availability and meaningful current-source platform
execution. C7 remains separately blocked by its observed source-route quota rejection, F8 by
missing independent account-display evidence, and C9/cohort/later phases retain their explicit
predecessors. The read-only eligibility audit found no independent eligible implementation to
start after this completed local check. No billing/account/visibility/runner/provider/auth change,
fresh SDK/model experiment, blind CI retry, later-phase implementation or scope cut occurred.
The full A–H delivery objective remains incomplete; a local test total is not goal completion.

## Delivery goal blocked audit

The third consecutive goal-turn audit confirms the same external Actions startup restriction.
The original discovery turn retained the annotations and started unaffected local verification;
the next turn completed all 1,689 local tests and reconciled the review/dashboard evidence.
That preceding turn was progress, not a running-job wait. This audit is a read-only revalidation:
no new implementation, test result or live process is claimed.

The connector read of `actions/runs?per_page=5` still returns diagnostic run 44107910687 at
d0e23a0 as the newest run, attempt 1, completed/failure, last updated 2026-11-17T14:52:40Z.
The dedicated run-jobs read confirms Windows 134125227840, macOS 134125228384 and Linux
134125228454 are all completed/failure with no steps or log URL. The retained startup annotation
identifies account payments or spending limits without distinguishing which. There is no new
supported evidence of restored availability, and no CI retry, account or billing change occurs.

The dashboard dependency audit finds only B7, C7 and F8 otherwise ready within the active phase;
each has an explicit external blocker. C9 needs B7. A6/B8/C8/D6/E6/H3 require actual C7 source
or its dependent cohort. All other incomplete tasks require an unpassed phase gate or unfinished
predecessor. C7's retained quota rejection has no changed supported availability input; F8 has
no new independent supported account-display reference. Later phases are not started to occupy
the wait, and controlled coverage is not substituted for actual Copilot acceptance.

The persistent delivery goal is therefore blocked, not complete. Resume when supported Actions
availability, Copilot source-route availability or an independent same-account/window budget
reference permits concrete work. The full scope, original failures, current local 1,689/0/0 and
fixed dates remain intact. This turn runs only read-only state/dependency checks and dashboard
generation/freshness validation; no new solution tests, native/manual UI or model calls run.
