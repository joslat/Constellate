# B7 restoration contract review

17 November 2026. Scope: [R1–R8 draft](../contract-decisions-mind-restore.md), the existing
startup audit, relevant Store/Contracts/App source and the one-line progress-fingerprint path.
Configuration is accepted at d5ea0c3/CI43990552428, each OS1438/0/0; full B7 remains open.
No executable contract or downstream implementation is authorized by an unreviewed draft.

Initial draft SHA256: E94275B820B72E04D056D612D30D9FECE507A8531A1D526CB3F2B38EFB073B5D.
Independent reviewers: contract_tool_review (correctness/authority) and lifecycle_design_review
(design/privacy). Both are read-only, authored none of this draft and run no tests/CLI/store,
SDK/model/UI or reference-project actions. Both find required changes before acceptance.

## Findings and revision3 dispositions

| Finding | Evidence / impact | Concrete draft correction | Status |
|---|---|---|---|
| Observation identity | Digest-only A→B→A returns the old A result and leaves B active | R4 adds expected checkpoint version to request identity; old retries resolve first without current mutation; new revert retires candidate | Closed in revision3 |
| Body classification | Strict historical word-link checks reject the allowed edited head body | R3 classifies only permitted body differences first, validates preserved history/other fields and routes text into candidate data | Closed in revision3 |
| Existing-store compatibility | "Compatible" could silently advance an existing head or guess a legacy baseline | R2/R4 initial install only into empty rule graph; nonempty registration requires every incoming fact and source-key head identical, metadata only | Closed in revision3 |
| Dirty source versus publication | Approval of A in edited A+B can erase unapproved B on whole-vault export | R7 separates published/observed digests, blocks publication for unresolved edits/conflicts, retains approval and retryable intent | Closed in revision3 |
| Per-note candidate identity | An unrelated note changes whole-vault digest and can recreate or reopen A | R5 uses per-note/content/head identity, durable approved-note resolution and conservative conflict for changed resolved/unpublished note | Closed in revision3 |
| View consistency and time | Separate lifecycle/canonical reads can resurrect approved candidate or overlay current heads into historical Replay | R1 adds lifecycle version + canonical Seq fence; coherent current-only overlay, refresh/buffer on mismatch, no current overlay in Replay | Closed in revision3 |
| Recovery/source binding | Current InitializeAsync recovers before reconciliation; path/hash can point old intent at a new branch | R4/R7 validate durable source/Git binding before any recovery/migration publication; unknown legacy source stays untouched/conflicted | Closed in revision3 |
| Old-writer schema safety | A version1 writer ignores source-bound metadata and can publish incorrectly | R4 defines supported1→2 migration/new2 stores, preservation/unknown-version refusal and old-writer refusal of2 before writes | Closed in revision3 |
| Scope routing | Arbitrary preserved scope would be exposed by current workspace-wide reads | R3 accepts workspace scope only; unsupported task/session/personal/unknown scope rejects | Closed in revision3 |
| Unattributed candidate facts | File edits must not invent an agent basis/proposer to fit current approval joins | R5/R6 use typed operational candidates until real composer approval creates fresh exact-word Revision; None harness limited to genuine sessionless composer observations | Closed in revision3 |
| Repeated edit episode | B→A→B or B→C→B reuses an obsolete candidate key when head/text return to prior values | R5 includes per-note change generation, stable across unrelated notes; new recurrence gets new ID and obsolete approval remains invalid | Closed in revision3 |
| Source state versus live state | Real approval supersedes H, conflicting with a claim that every imported live state is immutable | R3/R6 preserve original imported state claim but permit actual authorized live supersession; reconcile/export/reopen acceptance protects both | Closed in revision3 |

Both reviewers consider the separate lifecycle port on the same writer, imported/reported
baseline provenance, bounded pinned-Relate loader and A/B/D/Root ownership appropriate. They
accept the static progress-fingerprint addition; it does not include private `.relate` data.
Both reviewers now close every required finding at the final revision3 hash below.

Revision2 SHA25697F4805CE6D6B1BA840A978330DDA5FF534FEB7CECC584B0F6DE00BCC424E4B4
closes all initial findings in both reviewers' whole-draft reads. It receives the two narrower
recurrence/state findings above. Revision3 addresses those without changing the lifecycle-port,
publication, read-fence, migration, scope or authority approach.

Final policy SHA256B590FDD371D586D4736AC669F921FC36CECAAEB40AF4621C94C89A8F8152A8AE:
both independent correctness/authority and design/privacy rechecks close with no required
findings. They verify the recurrence generations, imported-claim/live-state distinction and
acceptance7/11 while retaining prior publication/identity/read-fence/migration/scope boundaries.
Source-only document/hash review; no reviewer execution. The coordinator accepts the supplement
policy under delegated build authority. Executable types/authority/schema amendments still need
their own review before A/B/D implementation; full B7 and the live gate remain open.

## Verification scope

Documentation/tooling only: Root runs `./tools/progress/Update-Progress.ps1 -Stamp`, then
`./tools/progress/Update-Progress.ps1 -Check`, and `git diff --check`. Results are recorded with
the current tracker. No new solution test, import, migration, store write, SDK/model or UI
execution is claimed for drafting/review. The1438-test result belongs to accepted configuration.

## First executable contract increment — pending code review

Root adds SharedMindContracts.cs (the two-operation lifecycle port and bounded typed source,
graph, operational candidate/checkpoint/receipt/fence records), optional omitted-when-null
Revision.Origin, and authority/compatibility notes in Ledger.md/Tools.md. The code stores no
mind, selects no database/path, publishes no event and exposes no new MCP/HTTP operation.
Current schema1, HarnessId and composer behavior remain unchanged. Schema2 migration and the
None-harness/sessionless approval guards are coordinated later requirements before their use;
this data-only increment does not claim them implemented or full B7 complete.

Contracts verification:
`dotnet test tests/Constellate.Contracts.Tests/Constellate.Contracts.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"`
terminates0:131 passed/0 failed/0 skipped. Eight new cases verify old revision JSON/approval
snapshots omit absent Origin, exact Unicode/CRLF/offset and original-versus-live state roundtrip,
rejection of authority-shaped origin fields, and strict candidate-state enum decoding.

`dotnet build Constellate.slnx -c Release --no-restore -m:1 --verbosity minimal` original58960
terminates0 with0 warnings/errors,18.57seconds. No live local test/build process remains.
Independent executable-contract reviews, relevant integration tests and new platform evidence
remain pending. No import, migration, store mutation, SDK/model, native UI or reference action.

Root freezes typed candidate4455f326056287bb071c1e139e7aa08d44d4939d against a1add3b.
The executable review scope is five paths: SharedMindContracts.cs, StoreModels.cs, Ledger.md,
Tools.md and SharedMindContractTests.cs; the other changes record already reviewed policy and
current evidence/progress. Worktree/index are clean and whitespace checks pass. Both independent
read-only code reviews are activated; no downstream use or code acceptance is inferred yet.

Both code reviews close4455f32 with no required findings, verifying all five supplied hashes,
clean tree/index, whitespace and the typed port/claims/generation/fence/optional-wire scope.
No reviewer runtime execution. Root then identifies one narrow absence-shape omission: an
unborn HEAD or known commit without `.mind` needs null provenance, not a fabricated sentinel.
Both reviewers agree the minimal correction is nullable MindSourceIdentity commit/tree with
explicit verified combinations, empty-baseline/no-Origin rules and real loader/store acceptance
tests. Git errors must not become absence; imported Origin's commit remains required. Existing
closures stand; the source correction and final narrow rechecks are separate below.

Root changes only MindSourceIdentity's two nullable annotations/XML plus the policy's explicit
absence combinations/acceptance12. SharedMindContracts.cs SHA256
50F4F770DE14B670177E7C4A73CBCE2505B16C54B6DFA6A2DF8AD383ED5A81B4; policy SHA256
06742B1451BA344B09D38A13A2FA5233DCF251DFE64B8F8B58BB14BF25FFF440. Other reviewed executable
paths are unchanged. The same Contracts command reruns terminal0:131/0/0,93ms test time.
No constructor/property mirror test is added; real unborn/no-vault/invalid-provenance cases
remain required at the loader/store boundary where they exercise behavior.

Both independent narrow rechecks close with no required findings and matching hashes/whitespace.
Verified absence, required actual imported-origin commit and all prior policy/code closures stand.
No reviewer tests/runtime/actions. The typed contract is source-accepted; full integrated tests,
authored replay and reviewed changed-source CI remain separate before downstream reliance.

Root freezes reviewed typed/absence code at fdef978d0d2832a17b07dbc367e769473a12c8e1.
Original full solution80575 is live under normal owner context:

`dotnet test Constellate.slnx -c Release --no-restore -m:1 --logger "console;verbosity=minimal"`

Retain this original operation. No current full-solution/replay/platform result for the new
contract is inferred from the prior configuration1438 checkpoint. No import/migration/model/UI.

Original integrated80575 terminates0 at fdef978: exactly11suites, Fixture61/App297/Budget72/
Checks31/Contracts131/Memory1(scaffold)/Host194/Mind6/AHP585/Hooks4/Store64, total1,446/0/0.
The exact command above ran against the reviewed typed contract. Prior full build is0warnings/errors.

`./demo/replay.ps1 -Verify -Moment Passing` original10131 terminates0. Root decodes complete
JSON privately: Origin Authored design preview,21events, all receipts committed/projections
Applied, onlychat1stale, passing24-row check and expected exact-word provenance, UiInitialized=false.
Normal-owner read-only CIM confirms exactchild46956 absent. No raw canonical receipt array or
private local data path is committed. This is not an actual recovery/harness execution.
All Root local test/build/replay operations are terminal. Reviewed push/new platform acceptance
remains before downstream use; schema2/import/composer/reopen are not implemented by these shapes.

Root commits integrated evidence at5f71a04ea415439351cad322caf0199ceabd524e. `git push origin main`
exits0 to the already-approved private destination without force, publishing d5ea0c3..5f71a04.
Only the reviewed contract/data/test/policy/freshness changes and public evidence/tracker are
included; private sidecars/helpers/transcripts remain excluded. Original
[CI43997158656](https://github.com/joslat/Constellate/actions/runs/43997158656), attempt1,
is observed live at that exact SHA: Windows133751924703, macOS133751924405, Linux133751924730.
Retain those original jobs. Local test/build/replay operations are terminal; no current new
platform result or downstream implementation is inferred. Full B7 remains open.

Original macOS133751924405 completes success at5f71a04. Root decodes11suites1,446/0/0,
Contracts131/Host194 and build/freshness. Windows-only bodies return on macOS, native Unix
behavior remains exercised. Windows133751924703 separately passes its initialization
prerequisite and starts full tests; original Linux133751924730 remains in full tests. No
all-platform typed-contract acceptance or downstream implementation is claimed yet.

Original Linux133751924730 completes success at5f71a04. Root decodes11suites1,446/0/0,
Contracts131/Host194 and build/freshness; Windows-only bodies return on Linux. Only original
Windows133751924703 remains live. No complete new Windows/all-platform or downstream acceptance.

## Typed executable contract accepted

Original Windows133751924703 completes success at5f71a04: Root decodes exactly11suites
1,446/0/0, Contracts131/Host194, build/freshness and the separate initialization58/0/0
in5.9179seconds. Earlier live-log archive404 was not a terminal job result; no retry followed.
Original run metadata confirms43997158656 attempt1, exact head
5f71a04ea415439351cad322caf0199ceabd524e, completed/success. Original macOS133751924405 and
Linux133751924730 separately prove each11suites1,446/0/0/build/freshness. All jobs are terminal.

The coordinator accepts the typed contract increment: both independent policy/code/absence
reviews, Contracts131, full build0warnings/errors, local integrated1446, authored replay/owned
cleanup and all-platform evidence are present. Memory1 remains scaffold; platform guards are
not cross-platform execution. No store import, schema2 migration, None-harness approval or
App reopen behavior is claimed. Those runtime changes remain required for full B7.

A's Store implementation is now eligible under the accepted supplement and typed port. Root
retains protected schema/contract and shared integration ownership. Review the coordinated
migration/source-recovery dependencies and affected callers, then implement real-store
regressions in the owned worktree. C7/F8, actual four-chat evidence and later phases are unchanged.
