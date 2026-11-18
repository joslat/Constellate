# C15 Claude lifecycle and source capture

17 November 2026. B10 predecessor is accepted; previous turn made authoritative progress:
Main969c687 Windows1766/0/0/build/replay/297stable hashes plus both reviews; metadata ad61d42
is clean. The resumed goal controller now reports active. No user build approval is missing.

Root and the Track C author are auditing the actual owned C14 stream, existing registration/
event/receipt/snapshot code and fixture interfaces. No actual model call, build, test, UI launch,
reference-project action or global preference change has occurred in this C15 audit.

Root runs installed `claude.exe --help` only: exit0, supported named builtin tools, manual/no-prompt
permissions, restricted/strict MCP and per-run settings. This is CLI metadata, not a model run.
The retained C14 structural audit finds GUID UUIDs on all six sampled frames, native timestamps
only on assistant/user frames and no parent tool scope. No IDs/text/credentials are printed.

[CO1/CO2](../contract-decisions-cli-observations.md) propose raw-only CLI receipt observations
and exact owned process-exit provenance while preserving the existing Native and authority
rules. Correctness/design review and implementation remain pending. The author is narrowing
the actual file-capture seam before Root records its implementation brief.

Official [permission rules](https://code.claude.com/docs/en/permissions#read-and-edit) use Read
and Edit patterns for file paths; a path-specific Write rule does not match. Use role-specific
Edit patterns with only intended builtins available, per-run settings and normal manual
permissions. [Programmatic runs](https://code.claude.com/docs/en/headless) provide JSONL frames;
these docs describe the route, while actual installed-runtime capture still needs verification.

Next: finish source/scope audits, review CO1/CO2, implement the bounded recorder with meaningful
tests, run its owned actual Claude source capture, inspect generated source before execution,
then integrate with the existing first-loop cohort. C15 is active, not complete. Full portable
B7, actual human composer/live story and native/manual UI remain open. GitHub Actions is optional.

## CO1/CO2 executable contract accepted

Both scope reviews close after correctness clarifies the trusted-recorder (run,ordinal)
invariant and exact byte slice (exclude LF, retain CR/EOF, no re-encoding). The pre-adoption
policy freeze is76762A6224A28B6E4C6FAF2816A657892035CB33026E7771E501BD3908005D79.
Both executable correctness and design/privacy reviews close with no required findings on:

- SceneEventValidation.cs: A13C683239DDA6BB313D7C801C75966656E69A326E524F0F2067C1097DC10100
- CliObservationValidation.cs: 0122849AD3E8CFBE0C13D7FD7E520AAF22027782AC8503307DB27FEE7F057605
- Ledger.md: FC52E2163217BEDDD30B63BFC64B3D98F8EF49AF86F35E4ACBBAB1438367A5E1
- CliObservationContractTests.cs: 8B2FABEFCB3F2C8641C0D8D05410DDF2128E311108647D4B36B5C770A38A9AB2

```powershell
dotnet test tests/Constellate.Contracts.Tests/Constellate.Contracts.Tests.csproj --configuration Release --no-restore --logger 'trx;LogFileName=cli-contracts-v1.trx' --results-directory .relate/claude-capture/contracts-v1 --logger 'console;verbosity=minimal'
```

Original command terminates exit0:237passed/0failed/0skipped, including68new cases. Root parses
all237individual outcomes and four pre/post/current source hashes: all agree. Artifacts/source
copies/log/TRX/exit/compact verified-results.json remain ignored in the unique directory above.
The evidence serializer is corrected to use a scalar exit string rather than PowerShell's
extended Get-Content metadata; no product test is repeated. Reviewers ran no tests or processes.
This accepts the structural amendment, not actual frame immutability, process settlement,
source capture or a new full-solution total. Those remain producer/integration obligations.

The [concrete C15 brief](../tracks/C-claude-capture-increment.md) records the fixed role workspaces,
permissions, exact-byte source proof, production bridge-lifetime gap and App capability/evidence
adaptation. Track C can implement its owned source/tests after the protected contract handoff.
Root owns the production bridge and App/shared integration. No actual new model run occurred.

## CO3 primitive wire handoff

Both scope reviews close after requiring atomic publication of BOTH signal files through a
closed private temporary file and non-overwriting rename. Pre-status policy freeze is
F4D416634E66C00AF2383F8727FADF3B5C1EBFEC9F1AEFD19E8629B2052A27D2. Both executable wire reviews
close with no required findings on CliBridgeLifetime.cs SHA
C9A4EAF46F05DA46011010D319EDAD19AD50655C559F241A7ACCD631524B97AA and CliBridgeContractTests.cs
SHA184001C96E935E0FB2154691D526DA1953FE722C677035A5E6B5B5E57998FBEF.

```powershell
dotnet test tests/Constellate.Contracts.Tests/Constellate.Contracts.Tests.csproj --configuration Release --no-restore --logger 'trx;LogFileName=bridge-contracts-v1.trx' --results-directory .relate/claude-capture/bridge-contracts-v1 --logger 'console;verbosity=minimal'
```

Original command terminates249passed/0failed/0skipped, exit0. Root verifies all249individual
outcomes and both pre/post/current hashes unchanged. Unique source copies/TRX/log/exit/compact
verified-results.json remain in the ignored directory above. Twelve new tests prove shared
shape/required fields/type/privacy, not operational ownership or valid native identity. Host
producer, recorder consumer, actual positive-process/MCP handoff and source qualification remain
unverified. No new full-solution total, model or UI run is claimed. Full portable B7 stays open.

## Host producer and recorder implementation underway

Shared wire handoff28f0b1d is consumed by the recorder (explicit cherry-pick52d89f9); its previous
C14 branch stays f96f4d9. Track C is implementing its own concrete bridge observer, framing,
immutable raw intents, role policy, source snapshots and adversarial/real-Host synthetic tests.
It has not built or executed a model. Root's Host branch track/host-cli-bridge-lifetime begins
from28f0b1d, with Program.cs, OwnedStdioBridge.cs, StdioBridgeTests.cs and OwnedBridgeProducerTests.cs.

The new producer reserves a persistent exclusive single-attempt marker, validates the original
private real run/descriptor leaf/ignore, and atomically publishes both metadata signals. Old
StdioBridge and legacy argv behavior stay intact. A controlled producer seam tests failures;
an ACTUAL owned child exercises real Host/MCP four tools, original PID/creation/exit, EOF and ACK.

Root v1 terminates during compilation with CS9124: a new fixture property initializes from a
primary-constructor parameter also captured by methods. No tests/TRX ran. A computed property
fixes the fixture without changing production. Root original18423 v2 then terminates
30executed/23passed/7failed/0skipped. All seven failures expect IOException where policy
correctly throws InvalidDataException (a different exception class); the real child/MCP/EOF
positive case and all old bridge cases pass. Precise policy-vs-I/O assertions replace that
incorrect fixture assumption; production remains unchanged. Original1230 v3 is now running.
Unique logs/TRX/exit/four source snapshots and pre/post hashes remain ignored under the Host
worktree's `.relate/host-owned-bridge-v1`, v2 and v3. No new full-suite/actual-model claim follows.

### Production bridge producer accepted

Original1230 v3 terminates30passed/0failed/0skipped; Root verifies every outcome and all four
pre/post/current hashes. Full original22953 v4 then terminates236passed/0failed/0skipped in1m08s,
with every individual outcome and the same four hashes confirmed. Both operations are terminal.
Producer and all old bridge modes/MCP tests pass. Scope reviews and final executable correctness/
design reviews close, including the corrected policy exception assertions. Exact source hashes
and commands/limits are in src/Constellate.Mind.Host/OwnedStdioBridge.md.

The five-file author freeze isbf2cef59014fe885735e43527bc077fa83fd72af, integrated Main627d46a.
It includes the actual bridge-owned producer and component evidence, not a Tests dependency.
The recorder can consume this handoff for production composition. It still must prove its own
consumer's original identity/creation/exit and exact source snapshots. No new model inference,
actual source, full-solution total or C15/live acceptance is inferred.

App read-only audit additionally identifies fixed Copilot execution/tool/harness assertions,
zero-vs-four startup-session assumptions, combined model/observer credentials, default Copilot
composer, and allowance/canvas harness labels. Adapt through explicit trusted SDK-vs-CLI
evidence cases; preserve all existing Copilot requirements and common canonical-prefix/head/
inspection/check/approval/stale/provenance checks. Shared-file composer remains None. The
recorder's frozen result must expose actual quiescence-before-source-read and end/FileWritten
timestamps/order; no synthetic idle/deletion/server facts are acceptable. App implementation
waits for that concrete API handoff inside this same C15 package.

## First recorder freeze and required review repairs

Recorder author freeze8cf146e330fe61847d8e83c5fafdb528a8c7ef1d changes17 owned paths, after
consuming the shared contracts and production producer. Compile-only v1/v2 failures were test
fixture diagnostics (CS4014 explicit task discard and xUnit2012 assertion form), preserved with
no test result claimed. Original19376 v3 is terminal exit0, focused47passed/0failed/0skipped.
Original12127 full-v4 is terminal exit0, full Hooks115passed/0failed/0skipped. These counts overlap.
Root independently parses every individual TRX outcome and confirms all23 pre/post hashes per
run; the final freeze differs from executed source only in the component evidence note. Evidence
is in the ROOT ignored `.relate/claude-source-capture/c15-v3` and `c15-full-v4`, not the worktree.

Both read-only source reviews require repairs before acceptance:

- Medium: Fixer user input includes caller instructions and action hints. Make the actual stdin
  exactly the task ID; reject arbitrary Fixer instructions and test hint injection.
- Medium: admitted recording retries can outlive cached disposal. Reject post-close flushes,
  register admitted originals under the close lock, and join them before recorder disposal.
- Required: a concurrent head can turn an initial-assumption proposal into a non-head candidate.
  Require IsHead=true and bind the subsequent actual read to that acknowledged revision.
- Required: converting a reported native timestamp through DateTimeOffset rewrites its literal
  offset/precision. Preserve the validated native representation or reject it explicitly.

The note must also scope post-CLI bridge-stop ordering to the observer's own explicit stop;
existing C14 whole-process-tree cancellation can stop descendants sooner. Review initially
questioned listing-based absence, then withdrew that finding after confirming v1 returns all
workspace heads. Do not require a redundant not_found read to repair the distinct head race.
The author is making these changes source-only. No new actual model/source or C15 acceptance
follows from the green candidate tests; both final re-reviews and affected checks remain open.

### Trusted composer harness prerequisite

Root's Host worktree branch track/host-composer-harness adds a trusted MindHostOptions selection,
default Copilot, and passes it only to the existing in-process ComposerService. Known None stays
valid for shared-file composition; no model/protocol approval route is added. Three changed
source/test files are separately reviewed. Focused v1 executes33tests:29pass/4fail because the
new fixture used a workspace other than LedgerDouble's fixed checkpoint-lab. Corrected v2 is
terminal exit0,33passed/0failed/0skipped. Root verifies every outcome and all3 pre/post/current
hashes. The full Host v3 original89173 is terminal exit0,241passed/0failed/0skipped; Root confirms
all241 individual outcomes and all3 pre/post/current hashes unchanged. Both independent source
reviews close with no required findings. Author765e4d584e9277aff386d95acd3890803f568d57 is
integrated Main6e2818a. Logs, TRX, source snapshots, exits and manifests
are in the Host worktree's ignored `.relate/composer-harness-v1`, v2 and v3. No whole-solution
total, real Relate composer story or actual human approval is inferred from this component test.

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj --configuration Release --no-restore --logger 'trx;LogFileName=composer-harness-v3.trx' --results-directory .relate/composer-harness-v3 --logger 'console;verbosity=minimal'
```

Reviewed and executed SHA256 values: MindHostOptions.cs
B95FC6AD4E31C973D3FC05D6FB29D0FE18DB38734B92DA375C4866F95C85473F, MindHost.cs
8F4B7C96B4B6054B83D6B659D1AB728BC5E19EDAC842BE500CD1B1CBB82675DD, ComposerHarnessTests.cs
7E475B7B88B7D88069936164D2203CEA2AE5786ACC972E235077B3650D0207A8. The runtime slot is released.

### Recorder repair verification in progress

All four repairs are frozen with24-path source copies and hashes in Root's ignored
`.relate/claude-source-capture/c15-v5`. Help-only installed Claude exits0 and confirms the
append-system-prompt flag; it performs no inference. Focused v5 original85158 is terminal exit1,
68executed/67passed/1failed/0skipped; all24 pre/post hashes match. Root independently verifies
every result and the one failure. Its new exact-child-stdin regression exposes a Windows
encoding defect: the process writer defaults to OEM encoding and alters Unicode task bytes.
Make the Fixer input explicit UTF-8 and verify again; preserve C14's existing default input
behavior. Re-review closes flush admission/retained close, literal native time and stop wording.
It finds one further initial-flow overlap: a read can return before the pending proposal ACK and
bypass the exact-revision comparison. Reject overlap in both directions and test out-of-order
returns, including same-ID changed text. Final re-reviews remain open. No actual model, source
qualification or acceptance is claimed.

### Corrected focused recorder result

Prepared c15-v6 is explicitly unexecuted; the additional overlap repair uses a fresh
`c15-v6-overlap` attempt. Fixer alone now selects strict BOM-free UTF-8. Initial proposal/read
overlap rejects in both start orders, and a subsequent read matches the full acknowledged
Revision, including same-ID changed text. Original59465 is terminal exit0:74passed/0failed/
0skipped. Root parses all74 results and confirms all24 pre/post/current hashes unchanged.
This includes the previously failing Unicode actual-child stdin oracle. Counts overlap earlier
focused/full suites; do not add them. The earlier v5 RED stays preserved.

Both final correctness and design/privacy source re-reviews close with no required findings on
Protocol SHA B2A50B39414F249949BE929392ED1F18707860A8A411E4EEC1362A65DFAE155F and Launch SHA
B1E221205BB25C8A19FF0A41D79BB886B3314B187E84CCA3EB63E54A7C8F9FE7, retaining the v5 Run/Recorder
closures and24-path manifest. Source reviewers executed no tests/processes/models/UI. One full
Hooks v7 verification is authorized on unchanged executable source, with unique evidence. App
integration and actual-model source qualification still follow component acceptance; C15 and the
live phase remain open. No new whole-solution/platform/human-loop acceptance is inferred.

Full Hooks v7 original77469 is now terminal exit0:142passed/0failed/0skipped. Root independently
parses all142 outcomes and confirms all24 pre/post hashes unchanged. The suite retains all73 C14
cases; focused74 overlaps this total. The author is making only the final component evidence
note update before an immutable commit/manifest handoff. No model/source execution, native UI
or four-session/human acceptance occurred. Exact command/log/TRX/exit/source manifests remain
under Root's ignored `.relate/claude-source-capture/c15-full-v7`.

The clean author repair freeze6745810a446dbbb2e5ef4a025a0413398d4c67c4 follows8cf146e. Root
integrates only those authored commits as141ce0e and0840c76743795246e94d097b79415e2f2c948d1c;
shared producer/contracts are not applied twice. Every one of the24 final manifest paths matches
Main. The only final-vs-executed delta is ClaudeSourceCapture.md, SHA
687F92F0924A3784C2023439DFE292B7FA876E912B7ABE3EF85B7A9F4D93A0D5. This accepts the recorder
component source, its142-test suite and closed reviews, not full C15 or the live phase. App
integration and one opt-in actual writer composition can now proceed within this package.

## Integrated core verification and remaining C15 work

Root original97998 is running against clean Main10110112796eaada36befa654f9aadc193b9f573.
Release solution build is terminal exit0 with0warnings/0errors. The original complete-solution
test command remains active; no aggregate result is claimed. Source copies and313 tracked
product/test/fixture/demo/config hashes, commands/logs/exits/TRX live in ignored
`.relate/claude-capture/integrated-core-v1`. After successful tests the same script runs the
authored no-window replay. Root owns the sole runtime slot and retains its original handle;
the two downstream authors are source-only in their separate owned worktrees.

The first integrated suite, CheckpointLab.Tests, reports61passed/0failed/0skipped; Root parses
all61 individual outcomes. The App suite is currently running on the same original operation.
This partial result does not replace the last complete1766 baseline or establish a new total.
Root also reads the local19-now-a-waiting design reference; it is a design preview, not a
running-App screenshot. No desktop/browser automation or native UI is involved.

Track D's fresh App branch adapts the explicit SDK/CLI evidence cases and trusted launch,
authority split, composer attribution and harness labels. Track C's fresh qualification branch
adds a small explicit opt-in helper for one real Claude writer with production Host/Relate,
private receipts/source and owned closure. It must stop before generated-source compilation;
Root inspects those exact bytes first. The initial qualification may use explicitly synthetic
Mind setup and cannot stand for the actual four-session or human-composer story. Both candidates
need independent reviews and their affected checks. No model or native UI has run in this work.

### Opt-in helper frozen for source review

Track C freezes Tests-only candidate a8edd51bbb3c3159639554a2da25bfb9bb566884 from1011011,
six paths/333additions/9deletions and no production Hooks changes. The helper has explicit
opt-in/native-file dispatch, synthetic agent-inferred setup through authenticated Host, actual
production bridge composition and private source/receipt/disposal proof. It stops before source
compilation/execution. Both correctness and design/privacy source reviews close with no required
findings. Helper SHA5161D6B094BE51DF2975D3DAF85105467C9611FD5663D7F909EEAD854E1400DD,
tests SHA3F67508D7343C7F8609C453E9C4AC30E20DDA926323B44C7ECF41A154CC03ED7 and23 paths match
the frozen manifest in `.relate/claude-source-qualification/source-v1`. Controlled tests and
actual inference are unrun; the original integrated97998 still owns the runtime slot.

## Clarified technical milestone and actual cohort boundary

Both independent planning-scope reviews approve a boundary clarification: earlier C15 acceptance
prose included the whole actual story while the task graph placed that story after C15. C15 now
means the technical recorder/controller exit: reviewed recorder/App adapter, controlled four-role
coverage, integrated checks/authored replay, one actual bounded writer with exact receipt/closure
and Root inspection of immutable bytes, stopping before generated-source execution. This does not
accept still-pending C15 evidence. Synthetic setup does not prove Chat1's initial-assumption step.

The existing A6/B8/C8/D6/E6 successor tasks form ONE actual four-session package in the SAME live
phase. Genuine composer words,23-to-24 recovery, independent control, stale query, exact-word
provenance and saved actual story remain mandatory before LIVE closes or any later addition starts.
H3 retains both first-live evidence and later frozen-recording duties. No new milestone, contract,
framework, date change or scope cut is introduced. Full B7/platform/native UI limitations stay open;
counterexamples reopen affected acceptance. Current brief/dependency graph/task/phase copy are
updated together; historical evidence scopes stay historical. Reviews are read-only/no execution.

Final concrete mapping reviews close after two Low copy corrections: the older standard-CLI
brief now separates the C15 technical exit from its successor story, and the current checkpoint
table labels C15 ACTIVE rather than calling the story C15 planned. Both reviewers find no remaining
consistency issue. Dashboard Stamp/Check and diff --check pass; no product source/test result is
created by this clarification.

Integrated97998 meanwhile has eight complete TRX suites with991 individual passes: Fixture61,
App330,Budget72,Checks31,Contracts249,Memory1scaffold,Host241,Mind6. Root parses all outcomes;
none are non-Passed. AHP/Hooks/Store and authored replay remain pending on the original operation.
This is partial verification and does not replace the last complete1766 baseline.

The same original97998 subsequently has ten complete suites/1718 individual passes, with no
non-Passed outcomes. AHP585 and Hooks142 also pass at the integrated source. Store215 and the
authored replay are still running/pending; this remains partial, not a new complete-solution total.

### App adapter frozen for source review

Track D freezes928a45971029e6c5bdb42dce6bbcc565d5197dd3 from1011011 in its owned worktree:
30 paths/983insertions/94deletions, static diff --check clean. It adds separate SDK/CLI owners and
facts, split credentials, trusted harness launch/composer/check attribution, same-receipt source
admission, CLI-specific canonical evidence and actual harness presentation. Fourteen new controlled/
headless cases include an explicitly synthetic cohort using real Host/Relate and inspected
test-authored R1/R2; they do not establish actual model or human evidence. Both independent
source reviews are underway. Exact manifest/source copies are in the App worktree's ignored
`.relate/claude-capture-app-v1/source-freeze-hashes.json` and `before-source/`. No build, test,
actual inference, native/manual UI or other-platform result exists for this candidate yet.

Initial App correctness source review closes with no required findings. Design/privacy review
requires two test-only repairs: Medium inline dispatch in the live-window fixture can invoke UI
refresh from the periodic feed worker; use Dispatcher.UIThread.Post and retain ConnectionShutdown.
Low Assert.NotEqual on model/observer bearer strings could print them on failure; use Boolean
ordinal inequality with a fixed label. All30 frozen hashes match and no further required
architecture/privacy finding is reported. The author is making only those two source repairs;
final re-review and all runtime acceptance remain pending. No product-code issue is claimed fixed
by these test edits, and synthetic cohort/words remain explicitly test-authored.

Clean child2aa6d0f213cf321e6d193cb58fdda5745abcce94 changes only those two test lines.
Both independent final source reviews close with no required findings. Root also confirms every
one of the30 fresh manifest paths matches current source in the App worktree's ignored
`.relate/claude-capture-app-review-v2`. PresentationTests SHA
C79E410150B80A7F847C917E8EB755D24061EB2078974E76D3E2754987C4B220; WorkflowTests SHA
99971B98D262D2F8A42A5DCDC6D80BB762E087A664CFD3B62C8A9E507ABA6F90. Production remains unchanged.
Controlled App build/tests/headless previews remain unrun; source closure is not runtime acceptance.

## Integrated core accepted at1933 on Windows

Root original97998 terminates exit0 at exact Main10110112796eaada36befa654f9aadc193b9f573.
Build exits0 with0warnings/0errors; all11 unique suites contain1933individualPassed/0failed/
0skipped. Root independently checks every outcome/counter and all313 pre/post/current tracked
product/test/fixture/demo/config hashes. Counts: Fixture61/App330/Budget72/Checks31/Contracts249/
Memory1scaffold/Host241/Mind6/AHP585/Hooks142/Store215. Store takes8m08s; quiet output is not a
replacement for its now-observed terminal verdict. No original operation remains running.

The same script's authored replay exits0 with21events, only chat1 stale,24rows/no missing,
exact authored words and provenance, stable control and UiInitialized=false. Root verifies its
reported child75232 is absent in normal-owner context. This remains authored design evidence,
not an actual model/check/human recording. Full logs/TRX/exits/313 source copies/manifests,
the verifier and verified-results.json stay ignored under integrated-core-v1.

```powershell
dotnet build Constellate.slnx --configuration Release --no-restore
dotnet test Constellate.slnx --configuration Release --no-build --no-restore -m:1 --blame-hang-timeout 5m --blame-hang-dump-type none --logger 'trx;LogFilePrefix=integrated-core-v1' --results-directory .relate/claude-capture/integrated-core-v1 --logger 'console;verbosity=minimal'
./demo/replay.ps1 -Verify -Moment Passing
```

New App928a459/2aa6d0f and helpera8edd51 source candidates are excluded from this exact source.
Both have closed source reviews; controlled helper focused/full tests receive the next runtime
grant, with no inference yet. C15 technical/live phase, full portable B7, current native other-OS,
actual composer/story and native/manual UI requirements remain open. No GHA run is required.

### Controlled writer-helper counterexample retained

Focused helper v1 builds successfully and terminates exit1:10executed/9passed/1failed/0skipped.
Root parses every result and confirms all23 pre/post hashes unchanged. The explicitly synthetic
positive composition returns unavailable (helper1 instead of expected0); dispatch guards and
the synthetic unavailable case pass. Unique logs/TRX/exits/source copies/manifests are in Root's
ignored `.relate/claude-source-qualification/focused-v1`. No full Hooks run or actual model call
starts after this failure. The author investigates retained private case evidence and repairs
the smallest identified boundary before a new freeze/re-review/controlled run. The runtime slot
is released. This unmerged helper result does not replace Main1011011's complete1933 checkpoint.

Private evidence locates failure before native CLI creation/ABI staging: no model process started,
canonical before/after stayed at two synthetic setup events, and only partial Git initialization
exists. One NEW positively owned equal-length239-character Git-only workspace, using identical
initializer argv/environment, terminates native Git exit1 with Filename-too-long/path-limit
category. Original process/exit/stdout/stderr settle, no stop is needed, and the original failed
case remains untouched. This is a measured equal-length fixture reproduction, not a broad
production long-path diagnosis. Ignored proof is in git-path-diagnostic-v1.

Only the two controlled composition cases now use a shorter fresh private obj/q/GUID parent;
qualification UUID/ACLs, helper logic, production Git settings and every strict source/receipt/
closure assertion remain unchanged. Clean final1b4b678294d4ba650c80b47bb55c18a3eb2b4023 follows
the test-only b8a476d and note-only evidence update. Both narrow source re-reviews close; all23
source-v3 manifest hashes match. Corrected controlled tests are still unrun. App focused/headless
verification receives the free serialized slot while that small correction is reviewed; C remains
source-only until the App original terminates. No actual inference has occurred.

App focused r1 original72800 terminates exit1 before test execution: NETSDK1004 says the newly
referenced Hooks project has no project.assets.json in this App worktree. All30 pre/post hashes
match; no TRX/tests or product compile-defect verdict is claimed. Evidence is in the App worktree's
ignored `.relate/claude-app-focused-20261117-r1`. A fresh grant permits cached/offline restore
against an owned empty local feed with NuGetAudit=false, then one unchanged-source focused
attempt only if restore succeeds. No new package version, online fallback, full suite, model or
native UI is authorized by that preparation. The App owner retains the serialized runtime.

Offline r2 stops before package lookup because the restricted sandbox cannot read the user's
NuGet.Config; no tests/TRX or source changes occur. Fresh normal-owner r3 uses an explicit owned
offline config/empty feed and NuGetAudit=false. Restore exits0 with no package added to that feed.
Its focused build then exposes CS1061 at LiveClaudeCodingRun.cs111: ClaudeSourceInput deliberately
keeps input properties internal to Hooks, so App cannot read ArtifactId. No tests/TRX run and all30
hashes remain unchanged. Original94737 is terminal and released; all three attempts are retained.

The narrow App source repair removes that redundant opaque-property access, retaining the public
evidence/requested-artifact check. Accepted Core options validation already binds that evidence's
artifact ID/digest to FailedImporter before native launch, followed by canonical/source checks.
No Core API or contract expansion is needed. A new freeze/re-review precedes App verification.
Meanwhile the reviewed shorter-fixture helper receives the serialized focused/full controlled
runtime grant on unchanged1b4b678; no actual model or generated-source execution is included.

Corrected focused-v2 original58122 is terminal exit0,10passed/0failed/0skipped. Full Hooks-v3
original42306 then terminates exit0,152passed/0failed/0skipped. Root independently parses every
outcome and all23 pre/post hashes for each run. Final note-only childcd6aeab has only the evidence
note changed after tests; all23 final paths match the recorder worktree and integrated Main5ed3d85.
The authored helper/test/note chain is explicitly integrated43c8b0d/5544bab/4261ae2/5ed3d85;
production source is unchanged. Main1011011's complete1933 remains the last whole-solution source,
not1933plus ten. Original9/1 and measured Git reproduction stay preserved.

The separate actual-call gate is now satisfied for ONE Sonnet-low source qualification using
the reviewed production runner/Host/Relate and existing native Claude login. Root starts one
explicit opt-in helper invocation from the tested recorder worktree, retaining the original
outer process and private proof. It captures one real importer source against labelled synthetic
Mind setup, then Root inspects immutable bytes. No generated-source execution, human approval,
full story or native UI is included. App ac705c8's narrow compile-repair source re-reviews also
close with unchanged prelaunch evidence/source validation; its runtime checks still follow.

Root actual outer original18267 is LIVE from clean recorder sourcecd6aeab, using the tested
Release helper/production assemblies and explicit native Claude executable. Exact argv, source
commit,23 before hashes and executed-binary digests are retained in ignored
`.relate/claude-source-qualification/actual-v1`; scalar log/exit/after hashes are written by that
same original upon settlement. Root owns/polls it, with all other runtime owners held. No result
is claimed before original completion and private source/receipt/closure verification.

## Actual Claude writer qualification verified

Root original18267 is terminal exit0, ONE configured Sonnet-low invocation from tested source
cd6aeab01999475a5de226a23cd1619f063b7a26. Native init reports claude-sonnet-5-5; this is a
reported label, not independent provider/billing attestation. Real Host/Relate and production
bridge capture one actual983-byte importer source with full digest
sha256:462ed7d94ec193dcc5af728859de51beca56f611571a2ffa6bdea81e62894fb9.

Root independently verifies all23 before/after/then-current source hashes, preserved two-event
synthetic setup prefix, ONE new actual canonical start, ONE Mind delivery, ONE exact Applied file
receipt, distinct native/canonical session IDs and observed CLI exit. All17 retained frames match
the native stdout byte splits independently, including every canonical raw digest/length; native
turn IDs and external tail completeness remain not reported. Original CLI/pipes close, bridge
identity/creation/exit match, bridge exit0/disposal ACKtrue/no stop, and original CLI/Host/store/
Relate owners dispose. Private verification result/script/binary digests/argv/log/exits are in
actual-v1; actual native transcript/source/store remain in the ignored current-user-private case.

Root reads the immutable bytes: expected importer ABI/namespace and pure .NET/state-API calls
are present. The source uses an index-based cursor and duplicate check; no23/24 or24/24 behavior
is measured or inferred as acceptance. Source is NOT compiled or executed. This labelled synthetic
Mind setup cannot stand for actual-story Chat1's initial assumption, full four-session evidence,
genuine composer approval or native UI. C15 still needs tested/integrated App acceptance before
its technical exit; the later SAME-phase actual cohort still owns the full story.

### App test compile and fixture corrections

App r4 production compiles; test compilation stops at three fixture defects: missing ReplayScene
workspace, duplicated primary-constructor capture and another opaque input access through an
invocation chain. Test-only child28de51d fixes these using an explicit synthetic workspace,
computed Inputs and its own receipt-confirmed artifact mapping. Both narrow source reviews close.
No tests/TRX run in r4. Actual r5 then executes14cases:9pass/5fail, all30pre/post hashes stable.
Root parses every outcome; all five negative fault cases are rejected during startup because the
fake advertises future configured uncertainty before execution. The synthetic full23-to-24 cohort,
source/authority/startup/headless cases pass, without actual human/model-story acceptance.

Test-only child839372e delays fake uncertainty until an attempted execution and explicitly checks
Ready/!WasUncertain before every negative case. No production gate or negative assertion is
removed. Both final narrow source reviews close, all30 manifests match. Focused r6 original45069
is terminal exit0:14passed/0failed/0skipped,30stable pre/post hashes. A conditional grant now runs
ONE full App Release suite on unchanged source, with original owner retaining its handle. No
actual model, generated-source behavior or native/manual UI is added by these controlled tests.

### Headless appearance comparison and actual-note integration

Root independently parses all14 focused-r6 outcomes and30 stable pre/post hashes. It copies the
three rendered PNGs into ignored `.relate/claude-capture/app-preview-r6`, confirming equal source/
copy hashes, then views the files directly. These are automated headless previews with controlled/
authored data, not native UI or an actual four-session recording. Against the current local19/21
design previews, the Night chart frame, main trail, above-rule/below-artifact hierarchy and selected
check-to-words path remain recognizable. Claude monograms/names replace CP; the ready view has
zero phantom sessions and no Copilot allowance action, and unknown usage/time remain labelled.
Canvas/timeline and Inspector are legible at1440x900; full native/manual usability and later view/
action/polish obligations remain open. No desktop/browser automation is used.

The C-owned actual-result note-only childb7c6fe0 is integrated after Root checks its exact note
SHA4DA1120C97612CDF5C5EE0E052622DA9C8E9689607B280D0603EC1E22325365F. All other22 recorded
paths remain unchanged from the actual-run freeze; the post-run evidence note is the only delta.
It preserves the one-call/synthetic-setup/source-inspection-only limits. App full original87918
is still active on unchanged839372e, retained exclusively by its author; no full result is claimed.

App full original87918 is now terminal exit0:344passed/0failed/0skipped,9m38s test duration.
Root parses every individual result and confirms all30 pre/post hashes, plus the focused14/0/0.
Final b6b0d4e changes only ClaudeCapture.md after tests (SHA
0AA83A0F1A553BD49F83E85F0094B2947C455B32C16C8C25FB4CB5264D511894); all29 executable/test/project
paths remain identical. All six owned App commits integrate bd3d90c/8f8817b/f49ca35/0bbae87/
4156bef/8133d06, and every one of the30 final paths matches Main8133d06029acd4993b30f418e2e85e2f549d8959.
No model/native UI or actual generated-source behavior ran in those App suites.

Root begins the final integrated C15 check on this source: isolated offline cached restore for
the changed App project graph, clean Release solution build, real-native-path zero-model headless
startup verification, complete solution tests and authored replay. Its unique proof directory is
`.relate/claude-capture/integrated-claude-v1`. This is a new integrated run, not344plus152plus1933.
C15 stays active until its terminal results and final evidence audit; actual story/human and
portable/native/manual obligations remain separate. No later phase starts during this check.

Integrated original91238 has restore0/build0/startup0,0warnings/errors and323 frozen paths.
Headless startup against the real installed native path reports Ready,zero starts/role results,
null SDK Coding/Recording,not-reported native turns/tail and successful owner disposal, with
UiInitialized=false/ModelExecuted=false. The first suite reports Fixture61passed; App is active.
No combined test total or replay verdict is claimed yet. Both independent final technical
source/evidence audits are conditionally clear; one Low stale current-checkpoint paragraph is
corrected and re-reviewed. The original private actual case was inaccessible to the correctness
reviewer's sandbox; that audit explicitly relies on Root's recorded independent byte inspection
and audited retained verifier. No privacy boundary is bypassed. Terminal integrated proof remains
the outstanding C15 technical condition; full LIVE/platform/native/manual/goal acceptance is not implied.

Combined91238 now has six complete suites/758 individual Passed outcomes, independently parsed:
Fixture61/App344/Budget72/Checks31/Contracts249/Memory1scaffold. No non-Passed result is present.
Host, Mind and both recorder suites, Store and authored replay remain pending on the original
operation. This partial result does not replace the last complete1933 source checkpoint.

The same original91238 subsequently has eight complete suites/1005 individual passes after
Host241 and Mind6 also finish. Root records continuation-state.json beside the retained verifier
with the original runtime handle and pending recorder/Store/replay stages. No non-Passed result
or complete combined verdict is currently reported; no replacement run starts.

Original91238 remains confirmed live after AHP585 and Hooks152 pass. Ten complete suites now
contain1742 individual Passed outcomes with no non-Passed results. Store215 is active; authored
replay follows. Dashboard Stamp/Check finishes exit0 on the separate metadata operation38093;
no second test/model operation starts. Full source/terminal verification and both final audit
closures remain pending before C15 technical acceptance.

### Combined Store setup counterexamples

Original91238 remains active but Store now reports multiple TaskCanceledException failures in
GitWorkspaceDiscovery.ProcessAsync/BoundedBytesAsync during repository-binding setup, before
the affected semantic assertions. The fixed Git operation budget is5seconds. Ten earlier suites
remain1742passed; no Store aggregate or replay verdict exists yet. Do not interpret those partial
greens as combined acceptance. Root retains the original and preserves all output rather than
restarting it. A read-only diagnostic agent inspects source/parallelism and proposes a measured
next diagnostic only after original settlement; no source edit, deadline increase or native probe
has occurred. Earlier Host/AHP and metadata operations were slower than previous runs, but load
or scheduling causality is not measured. Current C15 technical sign-off is withheld.

### Measured-diagnosis preparation, 18 November local time

Read-only comparison finds all52 Store product/test/config paths byte-identical between the
previous passing integrated-core-v1 and the current frozen source. The prior passing Store TRX
contains at most14 overlapping test intervals despite solution-level -m:1. These are test
intervals, not measured native-process counts. Host and AHP durations increased nonuniformly;
neither concurrency nor global machine saturation is established as the cause. A contemporaneous
private OS snapshot records20 logical CPUs, reported load21percent and approximately40GB free
physical memory at one point; it cannot reconstruct earlier conditions. No unknown process was
adopted or stopped. Historical hosted Windows initialization refusal remains a separate incident.

The author prepared an UNRUN private serial Git/native-control diagnostic in
.relate/git-discovery-timeout/diagnostic-v1. It retains the exact five-second budget placement,
fixed production Git argv/environment and bounded private captures in a fresh short private
leaf. It is source-equivalent instrumentation, not the production method or xUnit scheduling.
Both independent source reviews at62182AAB require two Medium repairs: keep the original
Process/trace/exit/drain owners through final settlement after an observation guard expires;
make trace writes nonthrowing so cancellation or cleanup logging cannot bypass owned termination
and joins. The author is repairing only that private script; fresh hash and re-review precede
execution. Root will retain its outer handle, and no diagnostic/test/model starts before
original91238 is terminal. Final joining does not extend the child operation budget or promise
a hard wall-clock bound. No product source, deadline, test assertion or global Git setting changed.

Both required Mediums now close on refrozen private script
BA2CCE8E7CD0E8E32124E5B79A3D605A37E76C4D76772913444A03C6CBCAD956. Correctness and
design/privacy re-reviews independently confirm retained terminal joins under the same owners,
preserved guard-failure facts, nonthrowing trace writes/disposal with fixed failure state and
isolated owned pipe-close failures. No required findings remain in that bounded source review.
Original62182AAB source and review note remain preserved. Nothing compiled or executed.

The source-only scheduling proposal uses an existing failed source-discovery test in isolation,
then (only if warranted by the raw probe) the same two existing cases from different classes in
default and explicitly serialized arms. Reversible VSTest command settings follow the primary
[xUnit configuration documentation](https://xunit.net/docs/config-runsettings); no runner config,
assertion or product deadline changes. Serial1 is an experimental control, not a selected cap.
One later pass cannot explain the original interval, and one default-fail/serial-pass pair remains
temporally confounded. Original91238 still owns the runtime slot; these commands are unrun.

### Terminal combined failure and first measured follow-up

Original91238 is terminal exit1. Root's verify-failure.ps1 independently parses every individual
outcome and counters in all11 unique expected suites:1902Passed/55Failed/0other. Store is160/55/0
in31m2s; other suites total1742Passed. All323 before/after/current product/config hashes match.
Restore/build/zero-model startup exit0; authored replay does NOT run after tests fail. The
passing-only verifier is not used to relabel this result green. Verified-failure.json and the
original logs/TRX/source copies remain in integrated-claude-v1; C15 acceptance is withheld.

The final source/evidence audit classifies51 failures with explicit production
GitWorkspaceDiscovery.GitAsync stacks under its five-second budget, one TaskCanceledException
in the fixture's ten-second git-init wait before Relate startup, and three directory-in-use
IOExceptions in SourceRepository.DisposeAsync:263. Those cleanup exceptions can mask an earlier
body failure; holder identities are unreported, so they prove neither body success nor an owned
Git leak. Current TRX maximum overlap is14 test intervals. The four non-production-Git failures
end with4/4/4/3 overlapping intervals, so they are not confined to the peak. Native-process
counts, resource pressure and historical hosted refusal causality remain unproved.

After original settlement, Root runs the reviewed BA2CCE8E diagnostic once with native controls.
Original89377 is terminal1; fresh private evidence is .relate/gdt-6231f264/report.json and TSV.
Only00-native-control runs: absolute System32/cmd.exe /d /c exit0; no Git setup/read command runs.
Start returns in262ms, the five-second deadline is notified at5052ms, empty stdout/stderr reads
settle at5065ms and total command time is5116ms. Original exit observation cancels; final same-owner
joining confirms child exited0, all originals settled, no stop request and no observation/log
guard failure. Reported ExitUtc1601-01-01 is an invalid/sentinel time and cannot establish actual
exit timing. This counterexample extends beyond Git/xUnit execution, but one control does not
establish a global resource cause. Diagnostic instrumentation/PowerShell runtime differ from the
production method, as already recorded.

Root then runs the exact affected OnlyRootEngineFilesAreExcludedAndNestedCacheNamesCannotHideUnsupportedInput
test in isolation from the unchanged Release binary, with --no-build --no-restore, its original
assertions/budgets and the normal five-minute hang guard. The new current-user-only evidence
leaf inherits the verified diagnostic parent's private ACL. This command is terminal0:
1Passed/0Failed/0Skipped,3seconds, at .relate/gdt-6231f264/isolated-v1. Its changed isolated/later
condition is not a disposition of the original55 failures. No permanent concurrency cap,
product timeout increase, assertion weakening, model invocation or UI launch occurs.

The same two existing cases now pass in both scheduling arms, original5977 terminal0: default
2/0/0 in35seconds and explicit serialized2/0/0 in42seconds. Root parses both TRX files, confirms
identical selected names, all individual Passed outcomes and peak2 versus1 overlapping test
intervals;323 frozen hashes still agree. Evidence is verified-scheduling.json and the two
subset leaves under gdt-6231f264. This is no reproduction and supplies no cap-selection evidence.

A separate read-only query through the same pwsh executable reports PowerShell7.7.0,
.NET11.0.0/targetv11.0/X64. This is not a runtime stamp from the original diagnostic; production
test configuration targetsnet10. The instrumented probe also reads StartTime/MainModule metadata
before creating drains/wait, unlike production. Its TSV has start-return282ms followed by
deadline5052ms with no marker separating metadata overhead from async observation. Pipe events
are canceled completion, not EOF. These confounds prevent assigning the failed control to the
production method or establishing a child lifetime. A minimal private net10 console probe of the
actual frozen ProcessAsync method is source-only and will be reviewed before execution. No
product source or acceptance criterion changes; the combined55 counterexamples stay open.

### Actual production-method net10 control and complete Store follow-up

Both independent source reviews close without required findings on private net10-control
Program148671AAE31FF50B1BEB532986E0992D799ADB2CEB4C7C22F07B91EB55EA7E9C,
projectCBEA13732589266D67D26C7137D00B7769F41CEA615A9488C6C197FEB0DFAD37 and
cleared-source configuration964302159308872B9729E1828A1BA897F30634F7BD751CDE11EA8E6FED8CFB97.
The zero-package/project-reference helper binds the exact frozen internal ProcessAsync signature
and calls that implementation, with the same fixed cmd control,5seconds/32768/8192/ctNone/
rejectErrors policy. It retains that Task terminally, without an alternate cleanup/timeout or
injected process metadata. Root supplies and verifies fresh inherited-current-user-only leaves.

Root's sole private restore/build/run operation is terminal0. Offline restore/build exit0,
build0warnings/errors; runtime reports .NET10.0.14/X64/targetnet10. Actual ProcessAsync returns
exit0/zero stdout bytes in84.1932ms, Task RanToCompletion/terminaltrue. Store assembly
A0AE50B63DCC5BAD9840421D9D0CB802D5F4EAA60ED234E97CDDA3419B0C1F4C and Contracts
6BE3F03AED0BC5DB2BC8E9036D706590F3C3EC572C73263C34E990782B2B8541 agree before/after;
all three reviewed helper source hashes remain unchanged. Root independently parses report
fields and clean build summary. Evidence is net10-build-v1 and net10-control-v1 under
gdt-6231f264. This later, differently instrumented non-Git control does not establish a CLR cause,
Git/Store-suite success or disposition the original55 failures.

The observed isolated/subset/actual-method follow-ups justify complete affected-suite verification
before changing product code or test resource policy. Root original24286 now runs all215 Store
cases from the unchanged frozen Release output, with default scheduling, -m:1 and the same
five-minute no-dump hang guard. Exact argv and pre/post323-path manifests are retained in
.relate/gdt-6231f264/store-default-v2. No cap, source change, assertion weakening or deadline
increase occurs. Its verdict is pending. A passing component result still cannot be pooled with
older component counts into a whole integrated verdict; C15 stays open pending actual acceptance.

While original24286 is still active, production Git-discovery cancellations recur in its output.
No final aggregate is reported yet. This full-suite counterexample follows the smaller passing
controls and strengthens the need to test the actual fixture-load condition. Root is specifying
a reversible same-entire215-case four-thread arm for after original settlement, with diagnostic
setting output, observed TRX overlap, source hashes and reported machine conditions. Four is an
experimental resource bound, not a permanent policy or established causal repair; all assertions,
existing product deadlines and suite membership remain unchanged. No new runtime starts while
original24286 owns the slot.

Both independent correctness/design reviews now close the source-only complete-suite resource
protocol55E0542EAB932EA6E1AC42A1052D749BED97C181236AB41C3DD473E7420FE54C without required
findings. Compare stable case names including theory arguments and multiplicity, not per-run
execution GUIDs. Effective settings and peak<=4 test intervals must be verified; they do not
measure native-process counts. Diagnostic verbosity and time-varying machine conditions remain
explicit confounds. A changed-condition pass cannot prove reliability/causation; any permanent
Store-only policy placement needs its own reviews and complete combined verification/replay.
Original24286 remains active with observed Git cancellations and no final aggregate. The reviewed
four-thread experiment is unrun; no new test/model/native probe or phase starts at this review exit.

### Verified default result, proof repairs and active four-thread arm

Original24286 is terminal exit1:203Passed/12Failed/0Skipped in13m28s. All12 failures explicitly
include production GitWorkspaceDiscovery.GitAsync; no fixture Git or cleanup IOException is
reported in this run. Root verifies all215 case identities, peak14 test-interval overlap and
323 unchanged pre/post/current source paths, anchored to integrated-claude-v1's original manifest.
The three binary hashes captured while this default run was active still match afterward; this
is an active-run observation, not a retroactive pre-default binary manifest. Exact metadata and
verified-arm.json are retained under gdt-6231f264/store-default-v2.

The private verifier's independent source review catches two required proof-validity gaps at
D0915A4A:323 rows alone could contain duplicate/omitted paths or an unanchored changed baseline;
display names alone collapse three IncompleteOrUnusableCaptureNeverClaimsAStack theory rows.
The archived215 results have only213 distinct display names. Before using this verifier, Root
repairs both: canonical unique repository-relative paths and exact original323-path/hash anchor;
215 unique result/definition testIds, complete one-to-one linkage and full testId/assembly/class/
method/definition-name/result-name tuples. An independent read-only audit of both archived
terminal Store runs confirms all215 full tuples match, including the three distinct collapsed-row
testIds, while no executionIds match. Per-run executionIds are excluded from cross-run identity.
Re-review closes both findings at1BDB723EDF65AFF0133DB40F82DA2EB3F01800024A5BDC2F4835422EF68D69CB.
Root's actual verifier command exits0 with Outcome=verified-failure/203/12/0, Same215CaseIdentities
true, peak14 and zero source changes; verifier exit0 validates evidence, not a passing test arm.

After that terminal validation, Root starts the reviewed complete four-thread arm as original14139.
Its normal diagnostic startup explicitly reports adapter3.1.4/.NET10.0.14,215 cases to run and
parallel collections on[4threads]. No case filter, skip, source edit, product deadline change or
automatic retry is introduced. Source323 and Store/Contracts/test assembly digests are recorded
before/after by the same owner; fresh private output is gdt-6231f264/store-four-v1. The pre-run
point snapshot reports20 logical CPUs/load32percent,42566568KB free physical memory and795
processes, with no other Root build/test/model runtime. These are one-point observations, not
historical saturation or native-process-count evidence. Original14139 is active; no aggregate,
permanent policy, causal repair, whole integrated verdict, replay or C15 acceptance is inferred.

Original14139 is now terminal exit0. Console reports Test Run Successful/215Passed, total
8.9281minutes; xUnit finishes at8m54.79s. Root's reviewed Verify-StoreArm command with -MaxOverlap4
-RequirePass independently confirms215/0/0, exact215 full-case tuples, peak4 overlapping test
intervals and323 unique anchored pre/post/current source hashes. Root separately verifies all3
Store/Contracts/test assembly hashes before/after/current, the explicit215-case/four-thread
startup and both machine point snapshots. Verified-experiment.json retains this joined evidence.
This is a passing changed execution condition; earlier default peak14 once passed and now fails,
so no necessity/optimality threshold, stable-machine explanation or reliability guarantee is claimed.

Root inspects the owned Store worktree: clean old track/store-stable-reopen at973d9fc. A new
track/store-test-resource-budget branch starts from current Main4f583ad, preserving the old
branch. The Store author now prepares only xunit.runner.json and its test-csproj copy item,
matching four parallel test threads without modifying product C#, contracts or assertions.
That is a candidate bounded test-resource policy, not adoption. Two independent source reviews,
focused existing cases demonstrating effective JSON loading without CLI thread overrides, and
complete integrated Main checks/authored replay remain required. No following actual-story
implementation/preparation starts before C15 technical acceptance.

The Store owner freezes candidate8f5659af8696d9430b9c3d5b498da08bda01ca03: exactly two files,
five insertions, clean worktree from4f583ad. JSON7A475B6A10D5181F3ABAFD98E04E40B5ADB7F292038D04AE786A619935D343B8
sets maxParallelThreads4/parallelizeTestCollectionstrue. Test csproj
458EA691A8165B3E961057BF38A52E7C0F974196D9E3CC6DBE48D39FFFED3E8C adds the one
NoneUpdate/CopyToOutputDirectoryPreserveNewest item. Root's diff/hash check agrees. Both
independent correctness/design source reviews close with no required findings: assembly-local
placement is minimal, retains all cases/parallel collections and changes no product C#,
contracts, assertions, deadline or global scheduling configuration. The accepted rationale is
a bounded native-fixture test budget, not a cause/optimality/reliability claim.

Root grants the Store owner the sole build/focused-test runtime slot. Planned qualification:
Release Store test-project build --no-restore, source/output JSON byte identity, and the two
existing focused cases with --no-build --no-restore/-m:1/the same five-minute no-dump guard and
xUnit.DiagnosticMessages=true only. No CLI thread/collection override may supply the setting.
Require both individual Passed outcomes, effective parallel-on[4threads], stable reviewed
source and original terminal ownership. Minimal offline cached restore is allowed only if
assets are missing, with the initial failure retained. Full Main checks/replay still follow;
no permanent policy or C15 acceptance is inferred from source review or focused qualification.

Owner qualification original55551 is terminal exit0 and releases its runtime slot. Private
evidence is .worktrees/store/.relate/store-policy-qualification-v1-4873e673. One Release build
finishes in1.96s/0warnings/errors with no restore needed. Both exact focused cases individually
pass (1.606s/12.578s), console total13.786s,0failed/skipped. Source/output JSON digest is
7A475B6A; both reviewed source hashes agree before/after/current. The exact command supplies
only xUnit.DiagnosticMessages=true; diagnostic output confirms parallel-on[4threads]. Root
independently parses all three exit files, both TRX results/names/counters, command/config
evidence, copied file bytes and reviewed source hashes. This proves effective JSON loading only.

Root cherry-picks the exact reviewed two-file candidate onto clean Main as
5ea6f4ef99dff97d4f651b631adadd79188fecd1. Both resulting source hashes match the candidate.
The original default and four-thread binary manifests also compare equal; changed scheduling
did not hide a binary difference. No product C#, test case/assertion, contract or global setting
changes. This is integration of a candidate policy, not acceptance before the full gate.

Root original28229 now runs the complete integrated verification in a fresh owner-private
.relate/claude-capture/integrated-policy-v1. Its saved run-verification.ps1 records324 unique
source/config paths and byte copies. Root independently compares the new manifest against the
prior323 anchor: only the reviewed test csproj and new runner JSON differ. Offline cached App
graph restore, Release solution build and actual-native-path zero-model headless startup all
exit0. Complete solution tests run with -m:1, the same five-minute no-dump hang guard and only
xUnit.DiagnosticMessages=true; no CLI scheduling override substitutes for JSON. Authored Passing
replay follows only if all tests pass. Same-owner post hashes and stage exits are retained at
terminal. No new whole-solution pass, causal repair, policy/C15 sign-off, actual four-session
story or current native other-OS/UI acceptance is inferred while that original is active.

### Integrated App counterexample while the original remains active

Original28229 is still active when App reports
BaselineGenerationTests.AssertionFailureDuringHeldCloseRetainsWorkspaceUntilOriginalTasksActuallyDrain:
TimeoutException at line115 (cleanup stack132),13seconds. This waits for the controlled fixture
handoff, before the held final-receipt/drain assertions. App source is unchanged from the earlier
passing344-test component/full evidence; the only integrated delta is Store test JSON/csproj.
No final App/solution aggregate is inferred from this partial log, and the original is retained.

Independent read-only lifecycle diagnosis finds ready is published only after real OpenAsync
(Git/Relate/schema/Host/session setup), initial decision read/importer admission and DisposeAsync
returning its original Task. The10second outer guard therefore conflates setup/admission/close
front latency. An early setup/scenario fault can also leave ready unsignalled and be masked by
this later TimeoutException. Source finally paths still release the gate and join the SAME
scenario, close and generation before workspace scopes end. This stack proves no production
ownership defect, release dependency cycle or global scheduling cause. Store runner JSON is
absent from App output and App/Hooks project references do not reference Store.Tests; no generic
configuration-copy leak is observed.

After original28229 is terminal, the minimum proposed discriminator keeps current10s/5s/10s
bounds and final joins, observes ready alongside the SAME scenario Task to surface early faults,
and adds only fixed monotonic milestones for Open return/importer Entered/Dispose return/ready
publication plus task states at failure. No paths, credentials or raw exception messages are
needed. If real setup is then measured beyond10seconds, move the behavior-specific observation
budget after positively completed setup; do not blindly enlarge deadlines. No production or
test source is edited while this complete verification is live. C15/policy acceptance remains open.

Root subsequently parses all six completed TRX files:Fixture61/App343passed+1failed/Budget72/
Checks31/Contracts249/Memory1scaffold, total757Passed/1Failed/0other. The App verdict is now
terminal; the whole original28229 remains live through Host and subsequent projects. These
partial totals do not replace the last complete1933 baseline, and no replay or acceptance follows.

The separate source-only complete-gate verifier is now reviewed but UNRUN. Initial434936EB has
one required Medium (raw GUID casing could evade unique-ID proof) and two required Low findings
(OfflineRestore fact needed approved command/config binding; hidden files could evade saved-file/
feed checks). All three close on9F5D347A5C9518D65CC408560CBD88DD1670A9E816EB9CFE224124FF9D870FCE:
nonempty GUIDs are canonicalized before maps/sets/linkage/tuples; current-run protocol732CC3C6
and configEF6AA613 are pinned; enumeration includes hidden/system entries. Original source is
preserved. Both independent narrow re-reviews report no remaining required findings. No active
case/log read, parser probe or execution is performed by author/reviewers.

The strict checker requires Root's actual original-terminal observation before case reads,
all five zero stage exits and1957 individual Passed results across11 unique suites, complete
identity/linkage checks, the exact reviewed324-path source amendment and saved copies, effective
Store JSON4 without CLI overrides, zero-model startup and authored replay/provenance/owned-child
checks. It cannot accept the current App-failed run. A future App repair needs a fresh reviewed
source anchor/refreeze; there is no automatic allowance or manufactured success. This source
review is proof preparation, not policy/C15/phase or whole-goal acceptance.

The same original subsequently completes ten suites:1741Passed/1Failed/0other, with Host241,
Mind6,AHP585 and Hooks152 individually passed. Store is the remaining active suite; no terminal
whole verdict exists. The copied Main runner JSON still hashes7A475B6A, but Root finds no
adapter/Starting/thread-setting lines in this minimal-verbosity full log. Do not infer effective
thread settings from an absent log. A later strict successful gate must retain observable
diagnostics (normal verbosity if needed), actual Store overlap and copied configuration proof;
it needs its own source/protocol anchor after any App repair. The current known-failed gate is
not weakened or reported successful.

### Complete integrated failure preserved; owned App diagnostic starts

Original28229 is terminal exit1: restore0/build0/startup0/test1/replay-1. Root independently
parses all11 expected suites and1957 individual outcomes:1956Passed/1Failed/0Skipped. App is
343/1; every other suite passes, including Store215 with observed peak4 test intervals. The
only failed case is the fixture-handoff timeout already recorded. Unique canonical result/
definition identities link completely per suite, counters agree, and the324 unique source paths
match the fixed prior323 anchor amended only by the reviewed csproj/JSON hashes, as well as
post/current hashes. Private verify-failure.ps1 exits0 with Outcome=verified-failure; this
validates the counterexample, not acceptance. Replay does NOT run after test failure. The strict
success verifier is UNRUN and cannot convert this result to green.

Root inspects clean owned App worktree track/app-claude-capture atb6b0d4e, then creates fresh
track/app-handoff-diagnostic from current Main189b329, preserving the old branch. The App owner
now prepares a test-only diagnostic limited to BaselineGenerationTests.cs: observe ready beside
the SAME scenario Task and surface an early scenario fault, add only fixed monotonic Open-return/
importer-Entered/Dispose-return/ready-publication milestones and bounded task states on failure.
Keep current10s/5s/10s bounds, every held-receipt/lifetime assertion, finally release, original
joins and workspace cleanup. Diagnostic output must not bypass cleanup; do not print paths,
credentials or raw exception messages. Source freeze and independent review precede runtime.
No production change, blind deadline increase, causal fix or C15/policy acceptance is claimed.

The App owner freezes diagnostic368defdf2f4afb16411878806dfa82e62b421ef7, parent189b329,
only BaselineGenerationTests.cs/33insertions/4deletions, file
F76E226D57EA21F1CBC56338A6B5ADB679446731678B62F10217102ED4420539. Root's diff/hash agrees.
The readiness wait races the SAME scenario within the original10seconds, awaits an early
scenario fault and explicitly fails impossible successful completion before readiness. Four
fixed monotonic milestone writes and bounded failure-type/task-state output are guarded;
all held-receipt/workspace/one-original assertions,5s/10s waits, release→scenario→close/original
joins and cleanup remain. Both independent source reviews close without required findings.
This adds discrimination, not timing-neutrality or a causal fix.

Root grants the App owner the sole normal-owner runtime slot for a Release App-test-project
build and ONE exact isolated existing held-close case with --no-build --no-restore/-m:1,
the five-minute no-dump guard and normal output. No scheduling override or full-App/model/UI
run is authorized in this increment. Retain original handle through terminal, source pre/post
hashes and all milestone output, including passing-test TRX stdout. An assets-missing failure
may use one minimal offline cached restore with the original failure preserved. Root will select
the next controlled-load check from evidence; an isolated quiet pass cannot disposition the
original integrated timeout or accept C15/policy.

The first restricted-identity evidence leaf cannot be read by normal-owner execution, so its
runner launch fails before any dotnet build/test. The owner preserves that preparation failure,
creates a NEW private leaf and runner within the actual normal-owner context, and verifies its
protected single-owner FullControl ACL. No old ACL broadening, adoption or deletion occurs.
This is preparation evidence, not a build/test retry or test outcome.

Corrected-case original72655 is terminal exit0 and releases its slot. Evidence is
.worktrees/app/.relate/app-handoff-diagnostic-owner-v1-fc22ca33. Release build0warnings/errors
takes7.93s with no restore. Exactly the existing target case passes, TRX1/0/0 and5.0730965s.
Root independently parses its result/counters/name/stdout, both zero exits and clean build,
pre/post/current F76E226D source hash. Four fixed monotonic milestones are Open4925ms,
importer4931ms, Dispose4941ms and ready4941ms. The failure-type/task-state output branch is
unexercised. Original lifetime/drain/workspace-removal assertions pass inside this case.
The approximately4.925s startup/16ms onward timing is one isolated observation, not an explanation
of the original integrated timeout or timing-neutrality/fix proof.

Root grants ONE complete344-case App diagnostic load sample on unchanged368defdf, with
--no-build --no-restore/-m:1/the same five-minute no-dump guard and normal output. No filter,
scheduling/deadline override, rebuild, source change, model or native UI is authorized. The
owner retains one original through terminal, all outcomes, target TRX milestones and source
hashes. This uses the owned-worktree path and different prior load/verbosity conditions from
Main's original; do not claim equivalence or automatically retry. Next action follows that
evidence. C15/policy/whole integrated/replay acceptance and actual human story remain open.

Owner original26133 is now terminal exit0 and releases the runtime slot. Complete App output is
344Passed/0Failed/0Skipped in10.8152minutes, with no rebuild/restore/retry and unchanged F76E226D
source. The owner verifies all344 definitions/results/entries and canonical unique IDs/linkages;
Root independently parses344 unique linked Passed results/counters, the target once, source
pre/post/current hashes and target stdout. Target duration is9.2365653s; milestones are
Open8895ms/importer8897ms/Dispose8898ms/ready8898ms. All original held-receipt/lifetime/task-join/
workspace-removal assertions pass. No outer failure diagnostics execute. Evidence is
.worktrees/app/.relate/app-handoff-diagnostic-full-owner-v1-e046cf46.

Against isolated Open4925ms→ready4941ms, the additional observed full-App time is before Open
returns. This near-limit setup sample neither reproduces nor explains the original Main timeout;
worktree/load/verbosity/diagnostic conditions remain different. Root requests independent
correctness/design assessment of a structural boundary correction: complete actual fixture Open
positively, retaining original scenario-fault propagation and joins, then begin the SAME ten-second
ready/handoff observation. Existing product startup limits, framework cancellation, five-minute
hang protection and all5s/10s behavioral/drain assertions stay intact. No such edit/runtime has
started; this proposal must be judged against the test's held-close lifetime requirement rather
than used as a blind deadline increase or claim of original-cause repair.

Both independent decision reviews approve the narrow separation in principle. This test asserts
held-close ownership/draining rather than fixture boot within10seconds; record that actual boot
is no longer charged to that behavioral window. Signal prepared immediately after actual Open,
before importer admission/disposal, and race preparation with the SAME scenario to surface its
original fault or reject unexpected early success. Arm the unchanged10second handoff observer
BEFORE releasing a small start gate; a prepared flag alone must not give the scenario a head start.
On any failure/cancellation, release both preparation-start and held-receipt gates and retain the
existing scenario/close/original joins before workspace cleanup. Existing production startup
limits, framework cancellation, global hang guard and all subsequent5s/10s checks stay intact.

The App owner now implements only that existing test file plus meaningful controlled negative
proof for early setup fault propagation and cancellation while awaiting handoff, using the actual
private orchestration. No generic framework, global cap, product change, blind timeout increase
or additional feature is authorized. Freeze/source hashes and both final source reviews precede
runtime. Any added cases change expected suite totals explicitly. The timing samples establish
setup dominance, not the cause of28229; fresh source/protocol anchors and complete integrated
tests/replay still gate policy/C15 acceptance and following actual-story work.

The App owner freezesb09bca7fd5abd409d54160b24898404d39bf64eb (parent368defdf), only
BaselineGenerationTests.cs/134insertions/31deletions, digest
FC2BF9176900EAEAFC8E37928A4D37306292C6CB1BDE8CD8C87AE601B2CD73CA. The local typed
handshake publishes Prepared after actual Open, blocks at StartHandoff, and the shared private
observer arms the unchanged10s readiness window before releasing that gate. All existing5s/10s
held assertions, release of both gates, SAMEscenario/close/generation joins and workspace cleanup
remain. Two new controlled Facts exercise this exact orchestration: early IOException identity
and unexpected-success rejection; cancellation with an original scenario deliberately held at
drain, proving observation cannot finish before it drains. No generic framework/product change.
Both independent final source reviews close with no required findings; hash/diff scope agrees.

Root grants only a normal-owner Release build and four affected cases: the existing held-close
assertion-failure and ordinary close/cancel/drain cases, plus the two new negatives. Keep the
same -m:1/five-minute no-dump guard/normal output and no scheduling/deadline override, model or
UI. Retain one original through terminal, all individual results/milestones and source hashes.
The expected new totals are346App/1959solution, not observed pass counts. Focused qualification
followed by complete fresh Main verification/replay covers all tests; do not automatically run
another full owned-App suite. Original1956/1 and all prior diagnostics stay retained, with its
cause unproved. A fresh approved App-source/protocol anchor is required before acceptance.

Owner original24175 is TERMINAL0 and releases the sole runtime slot. Evidence:
.worktrees/app/.relate/app-held-close-stage-focused-owner-v1-47397fa2. Release build takes1:28.78
with0warnings/errors; four exact affected cases all Passed/0failed/0skipped in12.3382seconds.
Both early failure kinds (IOException/exact identity and unexpected-success FailException) and
handoff cancellation are observed. Negative assertions prove both gates release and the SAME
original scenario drains before observation ends. Held target milestones are Open4013ms,
importer4013ms, Dispose/ready4014ms. Owner verifies canonical unique IDs/full result-definition-
entry linkage and pre/post/currentFC2BF917; Root separately parses four outcomes, bounded negative
stdout and current hash. No retry, restore, full owned-App repeat, UI or model occurs.

Root cherry-picks the diagnostic and final correction as8b95cac and577888f; exact integrated
FC2BF917 matches the reviewed file. The expected whole counts are346App/1959solution. Fresh
Main verification must use a new approved source/protocol anchor permitting exactly this App
file plus the earlier Store csproj/JSON amendments against the archived323. Normal console
verbosity must preserve effective Store four-thread diagnostics. Keep the old9F5D347A verifier
and all failed evidence unchanged. The replay wrapper may rebuild/restore implicitly; this
protocol claims stable source, not whole-protocol binary byte identity. Complete integration,
authored replay and final audits still gate policy/C15. Original failure cause remains unproved.
Both independent fresh-protocol source reviews close with no required findings at run
F11934A4D0DF1472C77748B0B737C0B3A6D784E0E922384D2A6426A76FB07565 and verifier
E9EA53E7D21E355B038CC54ACCEB9EBBB1F2130204E7B976C6EE786B3A71534F. Their direct
predecessor comparison uses a Root-made identical source-only copy of the old run script
(732CC3C6); old private evidence/ACLs are unchanged. Runtime changes are only source commit,
case prefix and normal console verbosity. The verifier adds the reviewed App file to the exact
archived323-plus-Store amendment, changes expected App346/total1959, and binds the mandatory
original runtime ID to Root's private record and explicit terminal observation. Strict five
stage exits, eleven unique suites/all individual results and identity linkage, Store215 stable
case tuples, canonical source/copy/inventory checks, startup, effective4 policy and authored
replay checks remain. This is initial offline restore-stage proof and source stability; the
replay wrapper may implicitly restore/build, so no binary-identity/network-free replay claim.

Root starts ONLY the reviewed normal-owner protocol at sourcef5eba59d1ad85f988b887a77c33b4fb853958b81:
`.relate/claude-capture/integrated-held-close-v1/run-verification.ps1`. Original68007 is LIVE,
Root-owned and recorded in the new evidence leaf. Offline restore exits0; subsequent build,
zero-model startup, complete solution tests and authored replay are sequenced. No source scope
change or second runtime is allowed. Root will observe this same original terminal, then run
the frozen verifier and perform final acceptance audits. Counts1959/346 remain criteria only.
Both final C15 cross-boundary audits return conditional no required findings. Correctness
confirms the accepted recorder/App/controller, controlled four-role behavior, exact receipt reuse,
Root-inspected983-byte actual writer and positive owned closure. Reviewer cannot access the
private actual-writer raw case and relies on Root's retained independent verification; no claim
of direct private-case inspection is made. Design hashes eleven key production files against
their closed freezes: Hooks depends only on Contracts; App composes narrow SDK/CLI owners;
Host remains sole ledger writer; separate tools/observer/check credentials and genuine exact
human-composer semantics remain. No duplicate writer, generic framework or invented SDK facts.

Their remaining C15 condition is Root68007 terminal source-bound full1959/startup/authored-
replay proof. Neither audit accepts a pending run. Actual four-session/human/source-recovery
behavior, LIVE/whole-track completion, H3's later frozen recording, full B7, native/manual UI,
current macOS/Linux and later full harness support remain open. Historical failure causes remain
unproved. Both audits are source/existing-evidence only: no active-case read, execution, polling,
model, UI or successor preparation.

Root independently reads the completed startup/build stages: build exits0 in20.70seconds with
0warnings/errors; startup outcome verified, Readytrue, UI/modelfalse, zero canonical starts/role
results and both disposal owners returned. Original68007 remains live in complete solution tests.
While original68007 remains live, Store reports two TaskCanceledExceptions at production
GitWorkspaceDiscovery.ProcessAsync80 (WaitForExitAsync), cleanup frame89. Cases:
FileCandidateApprovalTests.CanonicalOnlyReplayCannotInventTheMissingOperationalCandidateOrImportedBaseline
(BaselineFilesAsync118/fixtureCreate477), and
MindPublisherTests.FinalCheckToRenameEditIsRetainedInItsActualDisplacedDirectory
(DiscoverAsync28/recovery). Normal output positively confirms Store parallel collections on with
4threads. Thus the reviewed policy does not guarantee reliability; no causal conclusion or
further cap/deadline change follows. Ten other suites pass, including all346App cases. Final
Store/combined counts remain pending and replay has not run. Root retains the same original.
Both reviewers receive a bounded read-only next-diagnostic question: expose actual production
timeout stages safely while retaining original tasks/cleanup, without a generic framework,
retry or blind deadline change. C15 technical acceptance and the next actual cohort remain open.
Root observes original68007 TERMINAL exit1 and releases the runtime slot. All11 unique suites
finish1957passed/2failed/0skipped: Store213/2; other ten1744/0, including App346, Hooks152 and
AHP585. Store duration8.0804minutes, effective4 diagnostic and peak4 overlapping test intervals.
Restore/build/zero-model startup exit0; replay stays unrun (stage-1; no replay-exit file).
Both failing cases are TaskCanceledException at ProcessAsync80/89; their fail log entries are
adjacent at Store elapsed6:17.29/6:17.30, which alone establishes no cause.

Root's new private verify-failure.ps1 uses the closed strict TRX identity/linkage helpers and
checks1959 canonical unique test/execution IDs, every suite's counts, the exact reviewed
three-file source amendment,324 pre/post/current hashes and saved source copies, canonical
current inventory and Store intervals. It exits0 with Outcome=verified-failure, not test success:
.relate/claude-capture/integrated-held-close-v1/verified-failure.json. The success verifier is
not used to accept this failed run. Original/failure evidence stays retained. App's correction
passes its full346 suite, but policy/C15 acceptance remains withheld. Reviewers assess the
smallest safe diagnostic for actual production timeout stage; no new runtime/edit/retry begins.
Both independent diagnostic-scope reviews close with no required objection. Next increment
observes the ACTUAL ProcessAsync boundary, retaining its six-parameter API, five-second-before-
Start budget, bounds/arguments/environment, caller cancellation, original exception/bare rethrow
and all owned kill/reap/drain behavior. Name the original exit task and collect a single fixed,
bounded record: monotonic synchronous-Start entry/return and failure/cleanup observations,
caller/deadline flags, original task states, the existing pre-kill HasExited observation,
stop-request fact and positively observed settled exit code. Missing values remain nullable;
no raw paths/argv/environment/input/output/error strings or metadata query inside the budget.
Best-effort attachment to the original error and failure-only test formatting cannot mask it
or bypass cleanup. Flags/task states establish no timer-firing time, EOF or ThreadPool cause.

Root assigns a fresh owned Store branch from Main725f6f5, preserving8f5659af and older branches,
to store_process_observations. Only Store source/tests change. Two targeted failed-Fact wrappers
render the known safe record after process cleanup; another case can remain unreported. Small
actual-method deadline/caller-cancel/cleanup and safe-format/absent-field coverage precedes a
fresh freeze, both independent source reviews, explicit serialized runtime grant and fresh
same-workload evidence. No runtime is currently active or granted. This adds observability,
not an asserted repair or new product framework. Actual four-session work remains inactive.
Store diagnostics candidate freezes315100cbd74ea9ef7e8cb1dc530f2abe63cb47b6 on clean
track/store-process-observations, parent725f6f5. Six owned files,250insertions/10deletions.
Root independently reads the diff and hashes all six files; source manifest is retained at
.relate/git-discovery-timeout/actual-observations-v1/source-freeze.json. Actual helperD80024FC
and typed recordFD21231E preserve the six-parameter signature,5s placement, original failure
and existing joins. Two existing failing Facts wrap a shared failure-only formatter; three
new controlled cases give expected Store218/solution1962, not observed counts. Scope includes
linked-canceled await-boundary failures after a child was obtained; pre-Start throws, unrelated
errors and untargeted Facts remain outside this diagnostic output. No actual timer-fire, EOF,
native lifetime or scheduling cause is inferred. Both final source reviews are requested.
No build, tests, restore, native control, model or UI has run on this candidate; no runtime grant.
Both final source reviews close315100c with no required findings. Exact six-file scope/hashes
match Root inspection. They confirm unchanged API/pre-Start deadline/Git configuration/bounds,
named original tasks and existing kill/reap/drain behavior; fixed nullable observations attach
best-effort after cleanup, and neither attachment nor output replaces the original error. Three
controlled cases cover actual-helper deadline versus caller cancellation, joined originals,
safe/absent fields, original error identity and unavailable Data/output. Existing wrapped
assertions stay intact. These are source conclusions; Store218/full1962 remain unrun criteria.

Root grants ONLY the Store owner one normal-owner Release Store.Tests build without restore,
then five filtered cases: the three new controlled cases and the two wrapped prior failures.
Use one fresh evidence leaf, normal console/diagnostics, assembly-local policy with no scheduling
override, standard five-minute no-dump hang guard, exact source hashes and unique TRX. Owner
retains and polls the original through terminal; Root does not poll/adopt it. No retry, restore,
full Store/solution, model or UI is granted. Quiet focused cases cannot establish the historical
cause or fix. A later integrated source anchor must include the three new diagnostic files
(327 total paths) and all nine explicitly reviewed amendments versus the original323; old
E9EA53E7 is intentionally scoped to the earlier324-source run and cannot accept this candidate.
Owner original19308 is observed terminal0 and releases the slot. Release Store.Tests build
exits0 with0warnings/errors in2.97seconds; exact focused five cases all Passed/0failed/0skipped
in13.1362seconds. Evidence: .worktrees/store/.relate/process-observation-focused-owner-v1-450f5d92.
Owner verifies full canonical result/definition/execution/entry linkage, counters, effective4,
copied JSON7A and six stable hashes. Root independently verifies five exact names, all links and
counters, original ID/stage exits/protocolF3759B5E, clean build and six pre/post/current hashes.
Root record: .relate/git-discovery-timeout/actual-observations-v1/verified-focused.json.

Actual controlled deadline case: Start returns11ms, failure observed507ms, cleanup finishes544ms;
caller-cancel case: Start69ms, failure503ms, cleanup553ms. Both record linked cancellation,
canceled original stdout/stderr/exit tasks, completed write, child not exited before stop,
stop requested, original cleanup reap completed/exitCode-1 and joined cleanup. The safe-format
case passes original-error/absent-field/privacy/unavailable Data/output checks. Both historical
wrapped cases pass in isolation without failure output. This qualifies instrumentation, not
historical cause or reliability. No retry, restore, full Store/solution, model or UI occurred.

Root now grants ONE full Store218 workload on the same315100c binaries, without filter,
rebuild/restore/retry/source change/scheduling override. Capture327 canonical source paths
anchored to old324 plus the exact six candidate amendments, three binary pre/post/current
hashes, copied JSON/effective4 and all218 outcomes/links/targeted diagnostic output. Owner keeps
and polls its original through terminal; Root does not adopt it. No further operation is granted.
A quiet pass cannot close historical cause/C15; complete Main1962/replay still gates acceptance.
The owned full-Store preflight stops before any dotnet/test launch: archived RootConstellate.slnx
is2187bytes/34CRLF/SHA B3BDB0BF36E65A5F76CB63B3C6977DD6FB909C2F8C52BB8E7F402B56886B9D9C;
the clean owned checkout is2153bytes/34LF/SHA66EFA6681CF865D93A16B4622A8ABA335AD553FB4036F72FB12285711339B1EE.
Owner preserves .worktrees/store/.relate/process-observation-full-owner-v1-ba4043cf and stops;
no test/rebuild/restore/retry/source or binary change occurred. Root independently compares all
324 old paths except the six reviewed amendments: ONLY this solution file differs, and its
text differs only by CRLF/LF. This diagnostic comparison does not weaken the raw-byte anchor.

Root chooses straightforward integration before the workload, since both source reviews and
focused5 qualification have passed. Cherry-pick73326de1c82e0f9c9354f7e4dd364654feaf2e7c adds
exactly the reviewed six files. All six raw hashes match315100c immediately; no byte restoration
or normalization occurs. All327 Main source hashes equal the archived324 plus the exact six
reviewed amendments. Main's original solution-file hash stays unchanged, and Main is clean.
Root integration record: .relate/git-discovery-timeout/actual-observations-v1/integration.json.
The owner's unused full slot closes; no author runtime remains.

Root now retains original95895 LIVE for one Main Store.Tests Release build and complete218-case
workload, with no restore/filter/retry/scheduling override/model/UI. Script6783326180D08221A1F642EAEE4615D93B61779A1E2A340F52B61C5AFB6B08B4
freezes all327 anchored source copies/hashes and captures actual-loaded three binary digests
before tests and afterward. Build exits0; full Store tests are active. Evidence:
.relate/git-discovery-timeout/actual-observations-v1/main-store-workload-v1.
No historical cause or C15/whole-solution acceptance follows a focused or quiet Store pass.
Root95895 is observed TERMINAL0. Full Main Store218/0/0 completes in7.9421minutes after build
2.84seconds/0warnings/errors. Root's strict Verify-MainStore.ps1 checks218 canonical linked
identities, exact215 legacy full tuples plus3 new cases,327 anchored pre/post/current source
hashes/saved copies/current inventory,3 actual-loaded binary digests stable before/after/current,
normal-log effective4/peak4 and no filter/scheduling override. Only the two expected controlled
cancellation outputs appear; no production timeout incident is reproduced. Root report:
.relate/git-discovery-timeout/actual-observations-v1/main-store-workload-v1/verified-store-results.json.

Both bounded acceptance-decision reviews agree historical causal closure is not an additional
C15 technical-exit criterion. They require a fresh complete1962/startup/authored-replay pass and
explicit reviewed failure-contract/risk dispositions. Historical red attempts stay red; missing
historical cleanup facts stay unreported. Correctness maps the enclosing Store-state guarantees
against existing source/negative evidence, requesting a deterministic boundary check if needed.
The open incident draft is docs/reviews/2026-11-18-native-process-repeatability.md. Its release
owners are Track A/B7/H6 and an actual-cohort recurrence stops affected acceptance. A quiet Store
pass is current component proof, not a repair or cause. No next-phase work starts.
The bounded enclosing failure-contract audit closes with no required finding or new test.
Capture cannot yield a replacement snapshot until complete materialization/revalidation;
UnavailableGitHistoryCannotBecomeAbsenceOrReplaceEstablishedFacts preserves state/events/heads/
source bytes/pinned identity across Git errors, missing blob and invalid absence. Approval
commits before export recovery; validation cancellation propagates, skips acknowledgement,
rolls back the current publication transaction and releases the semaphore while prior durable
words/intent remain. CancellationAfterDurableIntentKeepsCommittedApprovalAndCanRecoverWithoutResending
and OriginalSourceIntentRecoversAcrossActualChildRestart cover Pending/exact words/same receipt
and count across cancellation/four durable interruptions. Success ack requires validation and
exact target digest. Current process controls establish owned cleanup; historical OS cleanup
stays unreported and exceptional cleanup can fail. Source references are in the incident report.

Risk-design review closes original59245637 scope with no findings. Its unchanged red/unknown/
not-a-fix/full-verification/release-owner/cohort-stop conditions remain. The report now includes
the correctness mapping above; the incident is still OPEN. C15 remains gated by fresh complete
1962/startup/authored replay and final evidence, with no new quiet-run/cause assumption.
Both final full-protocol source reviews close without required findings at run
A4CD842F12EB24290CB68017BE78EF91334BCE83EBC4F3DBFCFB28A22880C3F4 and verifier
48436E874BD1F4CAA3DA115BA6C497BE994AEBBCF0E9E2B1F9D8DC19850C7946. All327 current
hashes match archived323 plus the nine exact reviewed amendments. The pinned all218-Passed
Store reference E3F1843E9FAD0D9C1F3383278EF7A661C4FF210D729BB3751878D0A6C57C3000
preserves the component's independently audited215 legacy identities plus3 new cases. Five
zero exits, eleven unique suites/1962 all-individual passes, normalized full identity linkage,
source copies/current inventory, effective4, exact startup/replay facts and mandatory original
runtime identity/Root terminal observation remain. Initial offline restore and source stability
are the scope; the authored replay wrapper can rebuild/restore, with no whole-protocol binary
identity or network-free claim. Risk reportF6113387 also closes design scope after correctness
mapping; the availability incident stays OPEN and actual-cohort recurrence stops acceptance.

Root starts the reviewed normal-owner complete protocol on Sourceb2a03168d5f0407fc6abace0409d6c6daeaa27da,
code73326de. Original10166 is ROOT-owned LIVE, recorded in the case; no concurrent operation.
Evidence: .relate/claude-capture/integrated-observed-process-v1. Expected1962 is still a criterion,
not a result. Root will retain this original through terminal and only then run the frozen
verifier with its observed10166 identity. Any failure preserves red evidence and withholds
C15. Actual four-session work is inactive until the technical gate is accepted.
Root observes original10166 TERMINAL0 and runs the EXACT frozen verifier48436E87 with
-OriginalRuntimeId10166 -OriginalRuntimeTerminalObserved. It exits0/Outcomeverified and creates
verified-integrated-results.json, SHA E401BD914730AD4C5AA98A0EDB67D75976D4311EBD0B929926246BC0322412D5.
All five stage exits are0. All11 unique required suites contain1962 individual Passed results,
zero failures/skips/adverse counters and complete canonical global identity/definition/result/
entry linkage. Counts: Fixture61/App346/Budget72/Checks31/Contracts249/Memory1scaffold/Host241/
Mind6/AHP585/Hooks152/Store218. All327 anchored pre/post/current source hashes and saved copies
match; Store218 full case tuples match approvedE3 reference. Build0warnings/errors; effective4
without scheduling override. Zero-model headless startup has null SDK facts,0starts/roles,
positive owner disposal and UI=false. Authored replay21events/24rows/exact words/control/only
chat1stale/provenance/UI=false; reported child84164 is absent when verified. No whole-protocol
binary byte identity, network-free replay, actual human story or other-platform claim is made.

Both independent final evidence/scope reviews close current-Windows C15 technical acceptance.
They confirm that source/controller/controlled-role/prior actual-writer/failure-contract/risk
conditions are satisfied. Root ACCEPTS C15 technical checkpoint atb2a03168 (code733), NOT whole
LIVE/whole tracks/portableB7/native-manualUI/actualhumanfour-session/repeatability or historical
cause. The native incident remains OPEN with recurrence stop/review conditions in the cohort.
Store's assembly-local4 policy is qualified as a bounded local resource policy, not a fix or
optimal/reliable setting. Historical failed attempts remain retained and failed.

The next sole implementation package is B8, consuming one actual cohort jointly for A6/C8/D6/E6
within the SAME live phase. All B8 predecessors are done. Its first step is inspect the existing
execution path and freeze a bounded protocol before actual sessions. No actual cohort session,
model call or generated-source execution has yet occurred. Genuine composer words and all
actual story requirements remain; no computer use/native UI is authorized. Later additions
remain behind the accepted complete LIVE cohort. The overarching goal stays ACTIVE.
B8 protocol reviews close C2E28F8A22D6BDD273D5991FC4AD25AF7465FC51259F505A2B0779FAEAC9E0C6
with no required findings. Correctness confirms one retained owner, explicit opt-in, separate
source/run acknowledgements, immutable bound commands, genuine external text through existing
composer and positive canonical approval rather than Saved alone. Design/privacy confirms the
finite file channel is proportionate to cancellable pauses, adds no remote/model approval route
or generic runtime, and keeps private source/words/evidence and unknown human origin explicit.
These are plan reviews, not implementation or actual-model acceptance.

Root assigns the App owner only App source/tests in a fresh preserved worktree branch from
Main247974b. Existing public backend APIs and original once-tasks supply the behavior; no new
Host/Contracts/recorder authority or model prompt policy is planned. Add meaningful controlled
admission/command/word/cancellation/no-implicit-execution and complete-flow coverage. Freeze
source/counts and obtain both source reviews before any build/test/native slot. No actual model,
source execution or UI is granted. The current verified baseline remains1962 atb2a0316; B8 and
whole LIVE remain active/open, with the repeatability incident and later obligations retained.
Reviewed repository sync: Root confirms the connected joslat/Constellate repository is private,
with push permission, and the local remote matches the standing approved destination. No private
.relate evidence or references.local.md is tracked. GitHub's
connector cannot push the local commit history, so Root uses ordinary Git with interactive
credential/UI prompts disabled. No pre-push/custom hook is configured. The reviewed C15 source
and current governance/progress push successfully from remoted0e23a0 to c511daef38e5b0ae0f28bf8d0d6773090e5dcef0.
The HEAD commit includes[skip ci] under the documented push-workflow instruction; no hosted
verification or other-platform acceptance is claimed. B8 source implementation is still isolated
in the App worktree and was not part of that reviewed checkpoint push. Standing destination
approval was used without asking the user again. The active goal and App implementation continue.