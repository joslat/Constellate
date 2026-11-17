# B7: Windows inherited permission preservation

Status: local source/actual-Root repair evidence is retained; current Windows CI metadata
comparison failures reopen platform acceptance. Full `.mind` restoration/stable startup waits.

## Accepted evidence and actual configuration

Corrected CI43972294710 atbe3c6b1 completes success, attempt1. Root verifies decoded logs for
Windows133667286510, macOS133667287084 and Linux133667287094: each has11 suites,1,373 passed,
0 failed/skipped, build/freshness pass. The earlier21-failure macOS run remains retained.

Actual command:
`dotnet src/Constellate.Mind.Host/bin/Release/net10.0/Constellate.Mind.Host.dll init --workspace C:\git\joslat\Constellate`.

The first sandbox call exits1/init_failed before any managed write. A read-only exact sanitized
Git discovery returns128/dubiousownership. Owner comparison is false in the sandbox and true
under the normal process identity. Under that verified owner identity the same initializer exits0
with configured_unbound twice. No global Git setting is changed. All five managed SHA-256 values
are unchanged between successful calls; only one private recovery run exists. CLAUDE stays
byte-identical, and AGENTS preserves its original9035-byte prefix/hash. MCP has only literal
nonsecret environment handoff and four approved tools; `.mind` has only its ignore policy.
Both independent reviewers accept these actual generated contents. No session, grant, rule,
approval, Relate store, SDK/model run or native UI is created by init.

## Newly observed permission boundary

After replacement the sandbox cannot read AGENTS, although it could read it before init and the
normal owner still can. Read-only ACL structure under the normal identity:

| File | Inheritance protected | Inherited rules | Explicit rules |
|---|---|---:|---:|
| AGENTS.md after replacement | false | 1 | 0 |
| Unchanged CLAUDE.md | false | 7 | 0 |
| Newly created .mcp.json | false | 7 | 0 |
| Ordinary existing Host source peer | false | 7 | 0 |

The exact pre-init AGENTS ACL was not snapshotted, so it is not fabricated from those peer
values. Actual before/after readability and the post-init counts are observed. Private staging
inheritance surviving Windows replacement is the diagnostic lead; a controlled regression must
establish the source cause. Prior tests established explicit-DACL preservation, not this inherited
target case. Actual contents review is not an ACL-preservation acceptance claim.

## Bounded repair

The owner is activated in the mind-host worktree for a meaningful Windows inherited-parent ACL
RED, the smallest safe publication correction, affected/full Host checks and both frozen-source
rechecks. Preserve existing target access/inheritance, private displaced recovery and newer user
edits. Do not weaken Git/sandbox trust, alter global security settings or mutate actual Root ACLs
as part of the worker repair. Root will restore its affected file only after a proven narrowly
scoped method is reviewed. No private backup/probe/transcript is read by the reviewers.

Generated Root configuration remains frozen. The progress fingerprint now includes its MCP,
CLAUDE and `.mind` ignore inputs so later material configuration changes cannot leave the
dashboard falsely current. No product tests are added for that small manifest-path change;
the existing generator freshness/validation checks verify it.

## Controlled reproduction and handle proof

Owner original47667 terminates exit1:1 failed/0 passed,1.06seconds. An owned unprotected target
with inherited grants changes its access descriptor after real initialization; setup succeeds.
This is behavioral RED for the permission boundary, not another Git ownership failure.

The retained metadata-only BCL handle is then empirically compatible with actual File.Replace's
replacement sharing behavior. A targeted run terminates0:4/0/0,1.66seconds, covering the inherited
target, prior protected-DACL success/error paths and a data race. Original/observed displaced
access descriptors are retained privately before backup protection, null DACLs reject, and ACL
restoration is through the original publication object handle rather than the live target path.
Required later atomic-C bytes/DACL and ACL-change conflict cases, affected/full Host checks and
both final source reviews still remain. No actual Root ACL is altered by this proof.

Both independent reviewers separately close the small Root progress-manifest change with no
required findings. They verify exactly three public configuration paths are added, `.relate`
is excluded, recorded suite totals sum1,373 and current status keeps inherited permissions/full
B7 open. The earlier actual generated-content closures stand. These reviews execute no product
tests, generator, runtime or ACL change. Root's own Stamp/Check and whitespace checks pass.

## Final public source review

Candidate89678a3 passes owner51 affected/135 full Host checks, but design identifies one required
Medium: a late null DACL was validated before observed metadata persisted. Correctness confirms
that gap. The owner reproduces genuine late-null RED1, then separates raw capture/persistence
from validation. Final f3087711065a3cd913a928363b731079247a2660 changes exactly the initializer,
its tests and component document; tree/index/whitespace guards pass and Unix helper is unchanged.

Owner affected original54898 terminates0:52/0/0,11.12seconds; full99325 terminates0:136/0/0,
11.44seconds. Commands are the existing focused/full Host --no-restore console-normal commands.
Five Unix-only bodies still return on Windows. Both independent final source rechecks close
without required findings: raw actual descriptor survives before validation/protection, planning/
rechecks/restoration reject null, A/desired/B bytes remain recoverable, backup is private, late
conflict is incomplete and later work does not advance.

The retained metadata-only handle has a measured concurrency limitation. An interim48-pass/
2-failure run observed File.Move overwrite denied with80070005 before C was installed. Later
same-files/same-ACL experiments prove the handle causes this temporary denial: both source and
target bytes/DACL remain intact, and the same surviving source moves successfully after close.
This is library-induced sharing behavior, not merely fixture setup. A successfully installed
File.Replace C retains its bytes/DACL while exact-object publisher restoration completes. No
claim is made that every concurrent save succeeds, and no broad rename framework is added.

## One-file current-inheritance refresh

Root prepares an ignored BCL-only helper under .relate/root-inheritance-repair; explicit compile
items admit only Program.cs. Build exits0 with0 warnings/errors. The earlier nullable compile
failure is setup, not behavioral RED. Default --inspect is read only. A fixed-file write mode
requires the inspected file/parent access fingerprints, current owner, real ancestry, non-null
DACL, unprotected/zero-explicit/one-inherited state and AGENTS full SHA-256
32CC3F8848C920384EE39F1C17102F0831190B7FA2AEF27041B6172B9CA6FFB8.

A fresh owned static-text fixture reproduces stale inheritance with real File.Replace and
proves the SAME refresh method restores its intended descriptor and leaves bytes unchanged.
Correctness requires one guard correction: re-read parent owner/non-null/access fingerprint
immediately before refresh and after before success. Root adds those checks and a shared file
fingerprint recheck; an owned parent-change proof rejects real drift. Build and owned verifier
then exit0; actual Root target remains untouched in that verifier. The Plan explicitly describes
checked observations rather than atomic ACL CAS and failed/possibly-modified outcomes with no
rollback. Both final helper source reviews close without required findings at:

- Program27E24BAECFD51E05634D968B24E6F9C0532BBC6397CD27A08106C49EEFE7FB9A
- Project05E67ED4E41576F89FCF73FF1364C23A098314FCF7F9B0806017799878F18A1C
- Plan48331C3B807DDF88DC09387861C92AB2C268DFD528FCFB575290BEC5840BCA99

After all public/helper source reviews close, Root verifies those input hashes and executes the
fixed-file --refresh-parent-inheritance-once mode under the owner identity, bound to the read-only
inspection fingerprints. Exit0 reports unchanged content, inherited1 ->7, explicit0 and protected
false. A separate ordinary sandbox Get-FileHash/Get-Acl succeeds and verifies readability restored,
the same AGENTS bytes and7/0/unprotected access structure. Owner-identity hashes of all five
managed files match the pre-repair values. Parent fingerprint checks pass before/after; no other
file ACL or global Git/security setting is changed in the actual repair mode.

This restores current intended parent inheritance/readability, not an unknown historical ACL.
Private helper/owned fixtures stay ignored. Source integration, full solution/replay and fresh
platform checks follow before closing this configuration slice; full B7 remains open.

## Integrated check underway

Root saves the closed source/helper/actual-repair evidence atb79e70c and merges the exact three
reviewed paths fromf308771 atcb91c73. The root tree is clean after merge. The full command
`dotnet test Constellate.slnx -c Release --no-restore -m:1 --logger "console;verbosity=minimal"`
starts original77427 and remains live. Retain that handle; no terminal result, new replay or
current-platform acceptance is inferred. No concurrent Root build/replay or worker-handle polling
occurs. The one-file refresh is complete and must not be rerun on the changed access state.

Original77427 terminates exit0:11 suites,1,380 passed/0 failed/0 skipped. Suite totals are
Fixture61/App297/Budget72/Checks31/Contracts123/Memory1 scaffold/Host136/Mind6/AHP585/Hooks4/
Store64. All three integrated changed file hashes match reviewedf308771.

`./demo/replay.ps1 -Verify -Moment Passing` original74357 terminates0: Authored design preview,
21 committed/Applied events, onlychat1 stale, expected passing trace/exact words and
UiInitialized=false. Separate CIM confirms exact child36160 absent. It executes no harness or
recovery check. Full raw authored output is retained privately by tools; only selected proof is
reported here.

The corrected compiled initializer command above exits0/configured_unbound on actual Root.
All five managed hashes still match the earlier snapshot, AGENTS remains7-inherited/0-explicit/
unprotected, one private recovery run remains, and a separate sandbox hash read succeeds. This
is a no-op/configuration check, not attachment or store restoration. Local integrated verification
is complete; a reviewed push for fresh platform evidence follows. Full B7 remains open.

Root records complete local evidence at7c539ed3606cafc6ad5a008ad27cdb43a151ef3b. A read-only
GitHub branch check confirms expected prior mainbe3c6b1; `git push origin main` terminates0 to
the already-approved private destination, publishing be3c6b1..7c539ed without force. The diff
contains public source/tests/configuration/docs/tooling only; private helper/recovery is excluded.
[Original CI43980860058](https://github.com/joslat/Constellate/actions/runs/43980860058), attempt1,
is observed live at exact pushed SHA: Windows133696634301, macOS133696634364 and Linux133696633957.
Retain these original jobs. No current-platform result or full B7 completion is claimed. All
Root local test/replay/init processes are terminal; verification continues on those CI handles.

Current macOS133696634364 completes success at7c539ed. Root reads decoded logs:11 suites,
1,380/0/0, Host136, build/freshness pass. Native Unix cases execute; Windows-only ACL bodies
remain platform-guarded on macOS. Original Linux133696633957 and Windows133696634301 are
still live. Retain them; no current all-platform or full B7 acceptance is claimed yet.

Current Linux133696633957 completes success at7c539ed. Root independently reads decoded logs:
11 suites,1,380/0/0, Host136 and build/freshness pass. Native Unix cases execute on Linux.
Only original Windows133696634301 remains live; no current all-platform/full B7 acceptance yet.

## Windows runner descriptor comparison failure

Original Windows133696634301 terminates failure. Root reads decoded11-suite logs:1,368 passed/
12 failed/0 skipped, all12 in Host (124 passed/12 failed); every other suite passes. Many healthy
initialization/comment/JSON/prefix cases throw initialization_conflict at ReplaceWindowsAsync306,
the expected/observed displaced-access comparison. Later-C cases report their callback/save was
not reached (conflict80131501); that evidence does not establish an installed C was overwritten.

The owner is activated on the unchanged clean f308771 worktree for a bounded diagnosis of actual
Windows runner descriptor semantics, with independent correctness advice. Normalized inherited/
control/generic-rights representation versus a genuine metadata change is a hypothesis, not a
declared cause. Reproduce a meaningful controlled descriptor shape when possible; otherwise use
a reviewed narrow owned-fixture diagnostic classification before changing behavior. Do not drop
concurrent ACL checks, broaden authority or rerun unchanged source. Actual Root remains readable
with intended7-inherited access; the one-file refresh is complete and must not be rerun. All
three original current jobs are terminal; macOS/Linux1380 success remains separately verified.

The chosen next step is test/component-document diagnostics only, with production comparison/
restoration byte-identical. One fresh default-inherited existing-file case will classify retained
snapshots into fixed control/protection/revision/count/type/flag/SID-equality/mask-equivalence
fields without SDDL, SID, GUID, path, rights payload or raw exception output. Minimum synthetic
classification/privacy checks cover that output; no classification changes authorization.

Root adds one Windows-only filtered WindowsAccessDiagnosticsTests step after Build and before
the existing full Test step. This exposes owned diagnostics earlier; the full solution still runs
when the prerequisite passes. A failed diagnostic run is explicitly partial Windows evidence,
not an all-suite result. The source/test/tooling diff needs both independent reviews before the
next changed-source push. No new workflow framework, bypass or unchanged-source rerun is used.

Owner freezes fc4ec1c5c6c363e3da6ddabac1817fde483c24ff versusf308771: exactly the new
WindowsAccessDiagnosticsTests.cs and component doc, clean tree/index/whitespace0. Root confirms
production diff empty. Focused original24439 exits0:6/0/0,1.12seconds; fullHost73020 exits0:
142/0/0,11.67seconds. The real default-inherited case passes locally, so server cause remains
unknown. Exact diagnostic filter is FullyQualifiedName~WindowsAccessDiagnosticsTests.

Root freezes the six-line CI step at workflow SHA-256
4B713F3702EBC4EEA2194AAF2B0625A8A115FEF3295DFAF0037AD77853C959FB.
Both independent source/privacy/CI reviews are activated. No production comparison/restoration,
actual Root ACL, SDK/model, native UI or reference project is changed by this diagnostic slice.

Both independent reviews now close with no required findings. Correctness (contract_tool_review)
and design/privacy (lifecycle_design_review) independently verify the exact fc4ec1c two-path
scope, clean state/whitespace, unchanged production and frozen workflow hash above. Output uses
only bounded fixed classifications; diagnostic mapping never authorizes production writes.
The Windows-only prerequisite retains the full suite after success; early failure is partial
Windows evidence. Reviewers run no tests or runtime actions. Root integration/affected checks
and changed-source runner evidence are next; the server cause and corrected acceptance remain open.

## Integrated diagnostic-only verification

Root commits shared evidence/CI at0495c6f and merges the frozen candidate at54f1735. The merge
changes exactly the two reviewed paths; both files are byte-identical to fc4ec1c and production
is unchanged. Initial affected build (original21515) terminates1 because the sandbox cannot
write Avalonia's existing BuildServices log. No permission/policy/source change follows.
The same command under the normal owner context terminates0,0 warnings/errors:

`dotnet build tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore -m:1 --verbosity minimal`

The exact new early-CI command then terminates0,6 passed/0 failed/0 skipped,1.07seconds:

`dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj --configuration Release --no-build --no-restore --filter FullyQualifiedName~WindowsAccessDiagnosticsTests --logger "console;verbosity=normal"`

Default-inherited initialization passes locally; no Windows server reproduction or correction
is claimed. The author's full Host142 pass remains the full affected-project evidence. Root
does not repeat unchanged unrelated solution suites/replay for this test/doc/CI-only increment.
No SDK/model, native UI, reference-project action, actual Root ACL write or new initialization runs.

The user's track-order question is reflected in the dependency explanation/current next actions.
Independent focused correctness review closes: A-H remain owners spanning sequential delivery
phases, whole-track flags stay false, B7 stays sole active package and C7/F8 retain explicit
reason/unblock/evidence fields. Existing dashboard task predecessor/successor graph represents
those dependencies. This review is read-only; no additional runtime result is claimed.

Root commits the integrated evidence at1999878f3d9e3fa2f15576fbfbc011cb2594e55d. A read-only
branch check confirms expected prior7c539ed; `git push origin main` exits0 to the approved
private destination without force. Only the reviewed public diagnostic test/component doc,
six-line CI step and current evidence/tracker are published. Original
[CI43984561184](https://github.com/joslat/Constellate/actions/runs/43984561184), attempt1,
is observed live at the exact pushed SHA: Windows133709255160, macOS133709255117 and
Linux133709254644. All three pass progress freshness. Retain those original jobs; no new
Windows classification, full-platform result or full B7 acceptance is claimed yet.

## Original runner diagnostic result

Windows133709255160 ends failure at the new early diagnostic command:6 total,5 passed/1 failed/
0 skipped,2.73seconds. The full Windows solution step is skipped; this is partial Windows evidence.
Root reads the decoded original log and retains it privately. The bounded failure facts are:

- Both expected/observed snapshots are available, non-null and unprotected. Access controls32772,
  ACL revision2 and entry count3 match.
- Ordered entry types, SIDs, masks, file-mapped masks and other payload match; supported shapes true.
- Ordered flags differ; inherited-entry count changes from3 to1; exact Access SDDL differs.
- Failure class is conflict. Precise other differing flag bits and the native transition mechanism
  are unreported. This does not justify assuming arbitrary ACL differences are representational.

The owner is activated for a controlled reproduction/RED and the smallest evidence-based correction.
Independent correctness/design advisors inspect the comparison boundary, genuine concurrent ACL
changes, bound publisher restoration, null rejection and newer-C preservation. Production remains
unchanged until that work; no actual Root ACL repair/reset, model, SDK, UI or reference action runs.
Original macOS133709255117 and Linux133709254644 full tests remain live and are retained.

Original macOS133709255117 subsequently completes success. Root reads decoded11-suite logs:
1,386 passed/0 failed/0 skipped, Host142, build/freshness pass. Six new Windows-only diagnostic
bodies return on macOS; native Unix behavior remains exercised. Original Linux133709254644
remains live. Independent read-only correctness/design advice agrees to separate strict
prepublication and final same-handle checks from any evidence-based displaced-backup predicate.
Inherited counts alone do not prove the only differing bit; generic-right mapping is already
equal. The owner first tries a controlled three-ACE inherited fixture and reports bounded bit
facts. No production permission comparison has changed and no corrected acceptance is claimed.

The first controlled local legacy/unprotected three-entry fixture terminates1 with1 failed
case (1.24seconds). Its displaced descriptor remains exact: control32772,3 inherited entries,
all ordered flags/identities/masks/payload equal,0 lost/added inherited markers. Initialization
rejects at a later boundary. This is a distinct final-publisher symptom, not reproduction of
the server3-to1 transition. The next bounded observation aligns the owned parent inheritance
and captures only fixed final-descriptor comparison facts. No production equality changes.

First controlled terminal chunkf954c2:1 failed/1.2449seconds; second terminal chunkbb50be:
1 failed/1.0300seconds. Neither returns a live session. Both run the exact command:

`dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~ControlledLegacyInheritedShape --logger "console;verbosity=detailed"`

Case: ControlledLegacyInheritedShapeSurvivesRealPrivateBackupReplacement. With the second
owned parent aligned to three inheritable entries, the displaced descriptor still stays
exact3-to3. Final publisher comparison instead reports control32772-to33796 (AutoInherited
added) and ordered SID inequality; other classified fields match. This is not the server
backup transition. Owner next aligns the legacy child order with an actual inherited template
from that same parent before one further bounded observation; no production comparison changes.

Original Linux133709254644 completes success. Root reads decoded11-suite logs:1,386/0/0,
Host142, build/freshness pass. All original CI43984561184 jobs are terminal: macOS/Linux
full success, Windows partial diagnostic5/1/0 with full solution skipped. Windows-only diagnostic
bodies do not execute on Unix. No corrected Windows/platform/full B7 acceptance is claimed.

Third bounded native observation uses the same command/case and terminates1,1failed,0.9871s
(chunka131b1; no live session). The child copies the actual inherited template order from the
aligned parent and changes only the AutoInherited marker to legacy before CreateFile. Its
backup remains exact3-to3. The final bound publisher differs only in control32772-to33796:
DiscretionaryAclAutoInherited1024 is added; every ordered ACE/SID/raw mask/flag/payload matches.
This is a meaningful distinct final-setter RED, not the server backup transition. Both advisors
assess a purpose-specific final-setter allowance for that measured change with all ACL bytes
and other controls exact. Prepublication and displaced-backup checks remain strict. A minimal
fixed bit-delta diagnostic extension is still needed before any server-backup accommodation.
No production correction is accepted yet; source and negative regressions must be frozen/reviewed.

Both independent advisors support the bounded final-setter policy, subject to frozen-code review.
Root independently reads Microsoft's [automatic propagation](https://learn.microsoft.com/en-us/windows/win32/secauthz/automatic-propagation-of-inheritable-aces)
and [descriptor controls](https://learn.microsoft.com/en-us/windows/win32/secauthz/security-descriptor-control):
the supported setters convert to the current inheritance model and set AutoInherited0x0400;
the documentation describes preserving descriptor semantics. This corroborates the measured
final-only marker addition, not the server's changed ACE flags. The allowance requires non-null,
unprotected legacy expected state, one-way addition of only0x0400, every other control bit and
full raw ordered ACL bytes exact. Reverse/removal/protected/null/AUTO_INHERIT_REQ/other bits and
any ACE-byte change must reject. Owner proceeds with those regressions plus safe fixed bit-delta
diagnostics; plan/rechecks/displaced admission remain strict. No effective-access, owner/group/
SACL equivalence, server fix or full acceptance is claimed by this design advice.

Owner implements the final-only predicate in WorkspaceInitialization.cs and extends the existing
WindowsAccessDiagnosticsTests with the native regression, strict preflight/backup conflict cases,
negative final-setter changes and fixed inherited-lost/added/other-flag diagnostics. First corrected
scoped command terminates0:31 passed/0 failed/0 skipped,1.7588seconds (chunk4fee32, no live session):

`dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~WindowsAccessDiagnosticsTests --logger "console;verbosity=normal"`

The genuine controlled legacy final-setter RED is green. Two real concurrent marker-change cases
still conflict at preflight and backup admission; the final-only allowance is not used there.
Server3-to1 remains unresolved: the new fixed bit facts need changed-source CI. Full Host,
component documentation, immutable freeze and both independent source reviews remain next.

Owner's final original runs are terminal: affected91578 exits0,82/0/0,11.0857seconds;
full Host24866 exits0,167/0/0,11.1763seconds. No live worker test handle remains.

Affected command:
`dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~WorkspaceInitializationTests|FullyQualifiedName~WindowsAccessDiagnosticsTests" --logger "console;verbosity=normal"`

Full command:
`dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-build --no-restore --logger "console;verbosity=normal"`

The candidate is exactly WorkspaceInitialization.cs, WindowsAccessDiagnosticsTests.cs and
WorkspaceInitialization.md; whitespace0 and native Unix helper unchanged atSHA256
243CCE9BD455476246ED50905B89BD78F75C63FA558B68CD026197177DEEA3FC. Immutable commit and
both independent final reviews precede Root integration/changed-source CI. The server backup
failure remains unresolved and strict; no actual Root ACL, harness/model, UI or reference action.

Owner freezes8db0736ca9974c9b8a9f1a7cfe318203b7bd0c35 againstfc4ec1c: exactly the three
owned paths above, clean tree/index and whitespace0. Root independently verifies those facts
and the SHA256 hashes: initializer1A23AF137E0CD1BEB666579FF8A28EDD6092DB47B9F13CD1164364125B9F1CCF,
diagnosticsBAD755C0CD664E83C90A4EF8137CCE9BADAC4390D397DEC3E4D47E9844390B10,
componentdocA3EEA8328D2730064A6DED01B2D45A7FC538CB5756CFDE09AEC896BB790316A8.
Both independent read-only final code/privacy reviews are activated; no acceptance is inferred
from earlier design advice. Owner tests are terminal; no new model/UI/Root ACL action runs.

Both final independent reviews close8db0736 with no required findings. Correctness/privacy
(contract_tool_review) and design/privacy (lifecycle_design_review) independently verify the
exact commit/three hashes/scope/clean/index/whitespace. The only changed production call is
after the retained publisher's setter; strict preflight/recheck/backup call sites remain unchanged.
The purpose-specific fallback is non-null/unprotected/no-inherit-request legacy to only+AI,
with exact other controls and full raw ordered ACL bytes. Native RED, negative byte/control
matrix and both real marker-conflict cases bound it. Fixed diagnostic booleans/counts remain
private-safe; docs retain the unexplained server backup transition and prior sharing/recovery/C
limits. Reviewers run no tests/runtime actions. Root integration/solution/replay and new runner
facts remain separate acceptance work; full B7 is not complete.

Root records shared review evidence at00a7c02 and merges8db0736 at1980233b2a3cd8b070bce4dbd84b8c06fc185abd.
The merge changes exactly the three reviewed paths; comparison with the frozen candidate is
empty for all three. Original full solution84639 is live under normal owner context:

`dotnet test Constellate.slnx -c Release --no-restore -m:1 --logger "console;verbosity=minimal"`

Retain that original operation. No integrated result, replay or new platform acceptance is
claimed yet; actual Root ACL/init, SDK/model, UI and reference projects are untouched.

Original integrated84639 terminates0. Root decodes exactly11 suites: Fixture61, App297,
Budget72, Checks31, Contracts123, Memory1(scaffold), Host167, Mind6, AHP585, Hooks4 and Store64;
total1,411 passed/0 failed/0 skipped. This proves the current local integrated result at1980233,
not the server backup correction. The exact full command above is unchanged.

`./demo/replay.ps1 -Verify -Moment Passing` original81814 is live on the pinned Relate binary.
Retain it; no current replay result/child absence is claimed yet. No actual Root initialization/
ACL operation, SDK/model inference, native UI or reference-project action runs.

Original replay81814 terminates0. Selected decoded facts: Origin Authored design preview,
EventCount21, onlychat1 stale, passing row24 check and expected provenance/exact words,
UiInitialized=false, exact owned Relate ProcessId56912. Separate normal-owner CIM returns
ExactReplayProcessPresent=false (the first sandbox read-only CIM probe was denied). No replay
retry follows. The tool truncated a small middle portion of the receipt output, so Root does
not claim independently decoded all21 Applied details on this invocation. The reported event
count/stale/check/trace/UI/child facts remain visible and verified. No actual harness/recovery
execution is claimed. Integrated local acceptance is complete; reviewed changed-source CI is next.

Root commits the complete local evidence at2d4a530ca38cc77ac63ca2d9cbb25926010571a4.
`git push origin main` terminates0 to the already-approved private destination without force,
publishing1999878..2d4a530. Only the reviewed three Host paths and shared public progress/evidence
are changed; no private buffers/helpers enter Git. Original
[CI43987928758](https://github.com/joslat/Constellate/actions/runs/43987928758), attempt1,
is observed live at the exact pushed SHA: Windows133720794538, macOS133720794365,
Linux133720794153. Retain those original jobs. All Root local test/replay operations are terminal.
No current platform result, server backup fix or full B7 completion is claimed.

## Precise server flag delta

Original Windows133720794538 terminates failure in the targeted command:31 total,30 passed/
1 failed/0 skipped,2.8404seconds. Full Windows solution is skipped; no full-suite result.
Only DefaultInheritedInitReportsOnlyFixedComparisonFactsOnFailure fails; the real controlled
legacy final-setter regression and other30 cases pass on this Windows runner.

Root decodes fixed facts from the original log: both descriptors available/non-null/unprotected,
control32772, revision2,count3. Expected inherited3, observed1. OtherFlagBitsEqual=true,
OnlyInheritedFlagDifferences=true, LostInheritedCount=2, AddedInheritedCount=0. Ordered types,
SIDs, raw masks, mapped masks and other payload all equal; supported shapes true. This now proves
the observed flag difference is inherited-marker loss only. It does not prove actor/native
mechanism or establish arbitrary ACL equivalence. No raw descriptor/identity/payload is published.

Owner is activated from clean8db0736 for a small purpose-specific displaced-backup policy:
existing exact case or measured marker loss only, no gains, non-null/unprotected legacy controls
and exact all other control/ordered ACL bytes. Preflight/rechecks and final-setter policy remain
separate. Independent correctness/design advice and meaningful positive/negative regressions
precede freeze/reviews. A last-moment inherited-only edit can be observationally indistinguishable;
document this limitation rather than claim atomic ACL CAS. No Root ACL/init/model/UI/reference
actions or blanket sorting/rights/flag normalization. Original Unix full jobs remain live.

Both independent advisors support the bounded backup-only policy, pending code review. Prefer
exact raw control/ACL equality at this boundary. Loss fallback requires equal legacy controls
without AutoInherited/AutoInheritRequired/Protected, non-null ACLs, equal revision/count, at least
one lost inherited marker and zero gains; every other ordered raw byte must match. Compare copies
only, retaining raw evidence unchanged. Cover mixed loss/gain and all material flags/controls/
revision/count/order/SID/type/raw-right/object/callback/opaque/null changes. A strict precheck
marker loss still rejects. Explicitly disclose that a late inherited-only edit can be admitted
and restored to planned policy; its live intent is not guaranteed preserved. No effective-access,
atomic-CAS, all-concurrent-edits or exact Windows-internal-cause claim follows.

Original macOS133720794365 completes success at2d4a530. Root reads decoded11-suite logs:
1,411/0/0, Host167, build/freshness pass. Windows-only diagnostic bodies return on macOS;
this is no corrected Windows acceptance. Original Linux133720794153 remains live.

Owner runs the controlled policy case RED (chunkc57386, no yielded handle):0 passed/1 failed/
0 skipped,exit1,0.7165seconds. Exact command:

`dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~BackupAdmissionAcceptsTheObservedTwoLostInheritedMarkers --logger "console;verbosity=normal"`

It supplies the observed three-entry3-to1 shape with all other fields unchanged; the old strict
comparator refuses it. This is a controlled descriptor-policy reproduction. The actual native
RED remains original Windows133720794538. Owner implements the advised raw/copy-only predicate
and negative matrix; no local native reproduction is invented.

Original Linux133720794153 completes success at2d4a530. Root reads decoded11-suite logs:
1,411/0/0, Host167, build/freshness pass. All original CI43987928758 jobs are terminal:
macOS/Linux full success; Windows partial30/1/0 and full solution skipped. No new all-platform
pass, server fix or full B7 acceptance is claimed. No SDK/model/UI/Root ACL actions follow.

Owner's first backup-policy matrix passes26 cases, including the controlled measured-loss RED.
The combined run (chunkb06ec0, no live handle) ends26 passed/1 failed,exit1,0.9649seconds;
the extra AnInheritedMarkerLossBeforePreflight fixture cannot construct its intended exact
native loss-only shape and reports controlled_loss_shape_unavailable before product admission.
This is a fixture setup failure, not another product/native-server RED. The filter is
FullyQualifiedName~BackupAdmission|FullyQualifiedName~AnInheritedMarkerLossBeforePreflight.
Owner replaces that setup with a controlled planned-access snapshot test through the actual
preflight path; existing genuine concurrent ACL/marker/later-C tests remain. No repeated local
native-shape search or new framework follows. Full affected/Host/freeze/reviews remain pending.

Final serial owner checks are terminal: policy chunk2da215 exits0,27/0/0,0.9009seconds;
affected43239 exits0,109/0/0,10.9969seconds; full Host1874 exits0,194/0/0,11.5987seconds.
No live worker test handle remains. Exact commands:

`dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~BackupAdmission|FullyQualifiedName~ControlledPlannedInheritedMarkerLoss" --logger "console;verbosity=normal"`

`dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-build --no-restore --filter "FullyQualifiedName~WorkspaceInitializationTests|FullyQualifiedName~WindowsAccessDiagnosticsTests" --logger "console;verbosity=normal"`

`dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-build --no-restore --logger "console;verbosity=normal"`

The controlled measured-loss RED is green; the corrected controlled planned-access snapshot
exercises the actual preflight path and verifies conflict/no managed writes/current bytes and
access unchanged. Five Unix-only bodies return on Windows; no new Unix execution is claimed.
Candidate source/test/component doc are the only3paths. Immutable freeze and independent final
reviews remain before integration/platform acceptance; no Root ACL/init/model/UI/reference actions.

Owner freezes eeee8528aaf47b544227b21c3abc7930c9a7095b against8db0736. Root independently
verifies exact3paths, clean tree/index, whitespace0 and SHA256: initializer
2C2765D1F416FF31E13D63403D62FA66F2825380C0C7D99AEC358DD29863E524; diagnostics
815222B33BC353940D2D5E405C21F6B44363B3AA387650A25C40786A139A5969; component doc
B6695EABB04273340E544A2B75ACFBE6A7E2F47684BEB654EF8B494F9E086B38. Unix helper unchanged.
Both independent final read-only source/privacy reviews are activated. Owner tests are terminal;
corrected Windows/full B7 acceptance remains unproved until integrated changed-source verification.

Both final independent source/privacy reviews close eeee852 with no required findings.
Correctness/privacy (contract_tool_review) and design/privacy (lifecycle_design_review) verify
exact commit/paths/hashes/clean/index/whitespace. The backup-only raw equality/loss-only policy,
independent comparison copies, strict preflight and unchanged final algorithm match the advised
scope. Positive/negative matrix and controlled prior-snapshot test are meaningful and honestly
labelled. Raw recovery, publisher/newer-C isolation and sharing limits remain; component intro
and final section disclose late-marker intent may be restored to planned policy. No new public
capability/framework/raw diagnostic output or broad ACL-CAS/effective-access/internal-cause claim.
Reviewers perform no tests/runtime actions. Integration and changed-source Windows acceptance
remain separate; full B7 remains open.

Root records closed review evidence at2bfbe4f and merges eeee852 at
a351b28470fbd53cea948d45abebc8b276bdb148. All three integrated paths are byte-identical to
the reviewed candidate; there is no other source/test change. Original full solution91920
is live under normal owner context:

`dotnet test Constellate.slnx -c Release --no-restore -m:1 --logger "console;verbosity=minimal"`

Retain that original operation; no integrated result, replay or corrected runner acceptance
is claimed yet. No actual Root ACL/init, harness/model, UI or reference-project action runs.

Original full91920 terminates0 at a351b28: exactly11 suites, Fixture61/App297/Budget72/Checks31/
Contracts123/Memory1(scaffold)/Host194/Mind6/AHP585/Hooks4/Store64;1,438/0/0 total. Exact command
is above. This is complete local integrated verification, not actual Windows runner acceptance.

`./demo/replay.ps1 -Verify -Moment Passing` original32214 terminates0. Root retains the complete
output privately and decodes the full JSON: Origin Authored design preview,21events, every receipt
committed and projection Applied, onlychat1stale, passing row24 check, expected trace/exactwords,
UiInitialized=false. Normal-owner read-only CIM confirms exact Relate child68468 absent. No raw
canonical receipt array or local data path is added to Git. This command executes no harness or
recovery check. All Root local test/replay handles are terminal; reviewed push/new CI is next.

Root commits complete integrated evidence at d5ea0c3b0d995a10783238db06c0aca68f47efde.
`git push origin main` exits0 to the approved private destination without force, publishing
2d4a530..d5ea0c3. Only the reviewed three Host paths and shared public evidence/tracker change;
private buffers/helpers remain excluded. Original
[CI43990552428](https://github.com/joslat/Constellate/actions/runs/43990552428), attempt1,
is observed live at the exact pushed SHA: Windows133729699668, macOS133729699643,
Linux133729699223. Retain those original jobs. Actual corrected Windows/platform acceptance
and full B7 remain open. All local test/replay operations are terminal; no Root ACL/init/model/UI.

Original Windows133729699668 subsequently reports the targeted initialization prerequisite
completed/success and begins the full Test step. Both original Unix jobs are also in full tests.
This is a verified step outcome, not yet decoded diagnostic counts or a full-platform result.
Retain the three original jobs; configuration acceptance and full B7 remain open.

Original macOS133729699643 completes success at d5ea0c3. Root reads decoded11-suite logs:
1,438/0/0, Host194, build/freshness pass. Windows-only bodies return at platform guards on
macOS; native Unix behavior remains exercised. Original Windows133729699668 and
Linux133729699223 remain in full tests. No all-platform/configuration/full B7 acceptance yet.

Original Linux133729699223 completes success at d5ea0c3. Root reads decoded11-suite logs:
1,438/0/0, Host194, build/freshness pass. Windows-only bodies return on Linux, native Unix
behavior executes. Only original Windows133729699668 remains live in full tests. No complete
Windows, all-platform, configuration or full B7 acceptance is claimed yet.

## Configuration slice accepted

Original Windows133729699668 completes success at reviewed d5ea0c3. Root decodes exactly11
suites1,438/0/0, Host194, build/freshness pass. Its separate initialization prerequisite passes
58/0/0 in3.0207seconds. The actual runner default-inherited failure and local legacy setter
regression now pass under the narrowly reviewed policies; full Windows source suite is complete.

Read-only run metadata confirms43990552428 attempt1, exact head
d5ea0c3b0d995a10783238db06c0aca68f47efde, completed/success. macOS133729699643 and
Linux133729699223 separately prove each11suites1,438/0/0/build/freshness. All original jobs are
terminal. Memory1 is scaffold; guarded Windows/Unix bodies retain their platform-specific scope.

The coordinator accepts only the B7 configuration slice: both independent source/privacy reviews,
genuine RED/negative regressions, local integrated1438, authored replay/owned cleanup, actual Root
byte-idempotent configuration/content reviews and current cross-platform evidence are present.
Documented transient Move sharing and late inherited-marker-only intent limits remain; acceptance
does not claim universal filesystem/ACL CAS or broad concurrency equivalence. No Root ACL/init
repair, model, SDK, native UI or reference action is repeated.

Full B7 is still open. The existing startup audit's next stage is now eligible: Root records and
independently reviews the trusted-local .mind import/reconciliation supplement, A implements it,
then D/Root separates stable home store/workspace identity from fresh run/session descriptors
and proves real child/App reopening/clean clone/hand-edit cases. C7/F8 and all later phases remain
unchanged; this is not whole-track or actual live-loop acceptance.
