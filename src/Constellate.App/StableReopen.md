# App R8 acceptance extension

17 November 2026. Based on reviewed Main `bcb1679f01cbfce601fdbe77926ac6c1a5daf061`,
whose executable source/tests match accepted file approval `1244c36`. This is an App-owned
acceptance extension under `docs/tracks/B-stable-reopen-acceptance.md`; it changes no production
source, public API, package, contract, Host or Store implementation.

`SelectedWorkspaceTests` retains the accepted real App-owner/headless Memory-card/explicit-Send
flow and extends it through an unchanged pending-owner reopen and two post-publication owner
reopens. Focused helpers live in `SelectedWorkspaceReopenTests.cs`, using the existing controlled
coding seam with real pinned Relate, Host, HTTP and the actual window controls. Canonical event
JSON/receipts include the original acknowledged close events. The assertions preserve imported
source claims independently of live supersession, exact Unicode/CRLF/IDs/times, source/checkpoint
payloads, durable candidate results and note bytes. Publication removes current file cards;
reopening must not resurrect them. Memory, Inspector, the live canvas and historical scrubbing
exercise the truthful overlay and composer gates without sending another sentence.

Fresh-authority assertions compare run/coding directories, sessions, grants and secrets. The old
bearer is sent to the protected discovery route of the NEW host, which must return401; the new
registration must return the imported decision. Discovery is explicitly requested by the test
and must add no delivery or turn. Controlled execution methods throw, so ready startup also
guards against automatic importer/control/proposer/fixer execution. This does not prove actual
SDK/native-handle or Copilot execution.

The existing contention test now covers both the same checkout and a linked checkout while the
home owner is alive. A separate divergent linked-source case requires rejection before coding,
original child closure, unchanged source/note/candidate/revision/event facts and a successful
corrected home reopen with the same identity/store. Only positively owned synthetic fixtures
are touched; selected Root data, references, profiles and global configuration are excluded.

## Original verification attempts

Root serializes the local runtime slot. The command is:

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --filter 'FullyQualifiedName~SelectedWorkspaceTests' --logger 'console;verbosity=normal' --logger 'trx;LogFileName=app-r8-v2.trx' --results-directory .relate/app-stable-reopen-v2
```

The first sandboxed attempt (`app-r8-v1`, chunk2298c0) exits1 during compilation in8.54seconds:
AvaloniaStatsTask cannot write its existing profile buildtasks.log. No tests/discovery/TRX ran;
this is not a product RED. The normal-context attempt is explicitly authorized by Root and uses
the unchanged default telemetry, profile settings and ACLs.

Original normal-context `app-r8-v2`, session6457, compiles and reaches terminal exit1 in
3.5928minutes:18executed/17passed/1failed/0skipped. Both contention cases and fresh-host authority
reopen pass. The linked negative passes rejection/cleanup/unchanged-facts/corrected-home checks,
but later source review establishes that its original r1 note was orphaned after HEAD changed.
That v2 pass proves malformed-source rejection, not yet valid divergent-head admission. The
corrected fixture deletes only the known owned old note, then positively captures and asserts
the sole valid linked-r2 baseline/observed head/revision with no dangling/orphan facts before
App startup. Existing startup-stage/owned-child/fact/source/lease-recovery checks remain strict.
This fixture correction is source-only until the next authorized run. The actual owner journey
passes unchanged pending reopen, explicit Send/publication/raw readback and reaches its first
post-publication reopen. One NEW assertion wrongly equates the interaction's capture time with
the later approval event time. Its previous complete pre-close/reopened Words equality passes.
ComposerService16–24 supplies capturedAt before calling Store approval; these are separate facts.
The test-only correction anchors Words.At/offset to its original canonical TurnEnded capture,
while retaining the result revision's comparison to approval.Event.At and every immutable-prefix
assertion. No production defect or product RED is inferred from this oracle failure.

## Corrected-source targeted verification

Original normal-context `app-r8-v3`, session29595, uses the command above with the unique v3
TRX/results paths. It terminates exit0 in3.8631minutes:18executed/18passed/0failed/0skipped.
Saved TRX counters, the terminal console summary and exit-code.txt agree. All three pre/post
source hashes agree. The actual owner journey passes in39seconds; the corrected valid divergent
capture/admission/cleanup/home-reopen case passes in19seconds. Both contention variants and
fresh-host old-bearer rejection/new-registration discovery pass. No assertion was removed to
obtain this result; only the two documented fixture/oracle corrections precede it.

The actual journey records original child2760 absent after the unchanged pending reopen, then
post-publication owners73116/55148 absent with four acknowledged ends each. Initial owner78180,
approval owner20052 and direct readback55788 are also absent after joined disposal. Exact note,
source/checkpoint/candidate payload and canonical JSON/receipt assertions pass. The first imported
claim remains originally approved while live H is superseded; R/Interaction retain their distinct
actual approval/capture timestamps and exact Unicode/CRLF words. Current operational file cards
stay absent after publication, historical Replay stays canonical-only and Return to Live restores
the truthful source overlay. These are controlled headless implementation checks, not native UI.

Executable-test hashes exercised by original v3 (the pre-correction `e74af922` candidate):

- `SelectedWorkspaceTests.cs`: `5894F184997A79BAF33BB98E7A31DFFE5BD7CEB496D11FEEDA169DEE1F541223`
- `SelectedWorkspaceReopenTests.cs`: `40DBA044C66076221C38814C19C5C9B2681EC87773D0F7D9C3E5FC80C923CCAE`

Unique logs/TRX/exit and before/after3file hashes are retained in ignored
`.relate/app-stable-reopen-v1`, `v2` and `v3`; each attempt preserves unchanged source hashes.
The v2 source snapshot is reconstructed from the known small correction and independently
verified against every original frozen hash; its original failure/artifacts remain unchanged.
The v3 source snapshot is taken before execution. Only this evidence note changes after v3.
Read-only `git diff --check` passes. Full App/integration and current-platform evidence remain
required; no further runtime is claimed here.
Root/Store own clone/MCP, atomic lifecycle races, recurrence/version/Git-error and legacy-writer
acceptance; these App assertions do not replace them. No actual SDK/model/quota, native/manual UI,
CUA or external reference operation ran. Production remains unchanged from the accepted baseline.

## Reviewed diagnostic privacy correction

Both final source reviews of `e74af922f1e135621a0164c3b2121c053854edde` complete. Correctness has
no required findings. Design identifies one required Low: `Assert.Empty` on the secret intersection
could print a bearer if freshness regressed. The child correction retains the same overlap
predicate and uses `Assert.False(...Any(), "coding-secret-reused")`, so only a Boolean and fixed
label enter failure diagnostics. Session/grant/run/coding-directory checks remain unchanged.
This changes only the test diagnostic and this evidence note, with no production/API/behavior,
environment, telemetry or global-setting change.

The 18/0/0 targeted result and hashes above apply to `e74af922` before this correction. This child
has not been built or run; Root holds the sole runtime slot. Both reviewers must recheck this
child before integration. Root plans one full App run, which includes the selected journeys,
then integration/platform evidence; no duplicate unchanged-source selected run is claimed.
