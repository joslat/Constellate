# H13: exact Copilot CLI notice preservation

25 November 2026. Current status: both independent source/component reviews accept revision2 with no
remaining required findings. New clean Windows qualification is active at reviewed94e88f2. No final packaging or redistribution approval.

## Confirmed defect and bounded repair

H12 binds original win-x64/linux-x64 kits at source7df09c7. They include CLI1.0.109 but omit
its root LICENSE.md because SDK1.0.31's copying rules exclude it. A new artifact regression
reads the original Windows kit and fails at that exact missing notice path, exit1. It does
not invoke a new/missing helper or change the old kit.

The builder now calls one supplemental notice helper. It preserves the unchanged 2,955-byte
root notice (SHA256 B9680937E10425BF19862908856C16ED274E6B81A1368BD62BE7A757EAB21628)
and records the CLI separately from SDK package declarations. The repository retains the
versioned notice/pin and disclosure in docs/reuse.md; no binary or upstream implementation
is imported.

The helper binds the active RID SDK runtime asset to the actual published SDK assembly by
exact restored/published byte length and hash, then checks nuspec/props, CLI package metadata
and completion marker, and both cached/pinned license hashes. It matches the published
compatibility wrapper, runtime wrapper, runtime.node and renamed runtime library to the
actual versioned SDK build-cache core files. SDK defaults alone cannot identify a custom
CopilotCliBinaryPath. Unknown versions, mismatched published content, missing metadata,
changed notice, aliases and existing output are refused before supplemental creation.
No runtime file is rewritten. The existing staging/nonpromotion/error semantics are retained.

The known source pipeline path is explicit. An unrelated/custom intermediate layout is
refused rather than resolved by a new framework. This is not a supply-chain attestation or
exhaustive nested inventory. Current upstream web license text differs in section8 from
the exact1.0.109 snapshot; it cannot replace that versioned artifact.
ReleaseReady=false, separate CLI rights/service/eligibility conditions and every other
package/native/font/runtime gap remain unresolved.

## Focused evidence

| Command / scope | Result |
|---|---|
| Test-ReplayKitCliNotice.ps1 against original qualified Windows kit | Expected RED exit1: missing notices/GitHub.Copilot.CLI/1.0.109/LICENSE.md |
| pwsh -NoProfile -File tools/release/Test-ReplayKitHelpers.ps1, native Windows | 102 passed,0 failed |
| pwsh -NoProfile -File tools/release/Test-ReplayKitQualification.ps1, native Windows | 13 passed,0 failed |
| Same helper suite, Ubuntu24.04.5/UID1000/ext4/PS7.6.10 | 102 passed,0 failed |
| Same qualification-regression suite, native Linux with private SDK404 PATH | 13 passed,0 failed |

Windows uses PS7.6.9, SDK10.0.404, a non-elevated NoProfile shell and short private D: TEMP/TMP.
The D: disposable Git-init/delete, symlink-create/read/delete and durable-write/flush/rename/
readback prerequisites pass in both temp and source ignored output. They repeat before the
actual clean full command. Private native Linux checks use a ten-file exact snapshot of the
changed scripts/data; it is not a clean full-solution checkout or a new full qualification.

The first helper execution caught a PowerShell concatenation/array-construction mistake:
two wrapper names became one space-separated name. Its code snapshot/log/exit are retained.
Parenthesized array elements fix it; the first83-case native suites pass. Their results/source are preserved; revised102-case
suites below cover the two additional review findings.

The first Linux qualification-regression command exited1 because the newly created process
lacked the already installed private SDK in PATH. The original fixture's child error confirms
Get-Command dotnet failed before the intended redirected-evidence boundary. That original
result/log/snapshot remains intact. A separate process-local prerequisite correction points
PATH/DOTNET_ROOT to private SDK10.0.404, then reruns only the affected13checks successfully.
No source, assertion, timeout, symlink policy or global environment changes for this correction.

Authored source line endings are normalized to repository LF and a trailing blank EOF
line is removed before review/commit. Exact tested files/hashes and the per-file normalization
delta are retained privately; canonical executable text is unchanged. No redundant product
test rerun is needed for this formatting-only delta.

## Source-review findings and dispositions

- **P2, published SDK identity.** The first helper read the declared libraries/restored SDK
  metadata without requiring an active RID runtime entry or actual published SDK DLL. Both
  reviewers found this gap; the old positive fixture lacked those files. Revision2 requires
  the active target's SDK runtime asset, confined restored/published DLL and exact size/hash
  equality, and records MatchedSdkAssembly. Missing/mismatched DLL and missing/wrong target /
  asset controls preserve output/source/runtime sentinels. The real-kit assertion also checks
  the recorded SDK match against actual published bytes and active dependency metadata.
- **P2, orphan CLI runtime.** With no SDK declaration, the old branch checked wrappers only.
  It now also rejects the RID's known CLI-specific renamed runtime library. A case removes
  all wrappers/SDK/generic runtime.node while retaining that runtime, with no SDK metadata;
  it is refused unchanged. A generic runtime.node alone is not assumed to identify Copilot.

Both revisions and all prior results remain retained. Final revision2 Windows and Linux
helper suites each report102/0; qualification-regression suites each13/0. Native snapshot
hashes and seven review-source pins remain unchanged during these checks. Both independent
reviewers close these findings and accept reviewed commit plus fresh clean qualification;
new-kit/full-run artifact evidence remains pending.

## Storage preservation

C: reached approximately230MB free. Only the old authoring Ahp/Budget obj caches (608files,
532,158,762bytes) were archived to the existing private D: evidence root and every archive/
source byte read back before duplicate removal. ZIP SHA256:
423EF0D82D5752963A8992ADE610BAD150251EB6A57583D578CE47C43D66364A.
All original qualification/failed roots, source checkouts, fixture workspaces and previews
remain untouched. Full per-file mapping is private. C: relief is about0.76GB, not enough
for new builds; the active independent source clone, temp/home/cache and future Windows
qualification are on D:. No global/user cleanup, Docker or WSL restart is performed.

## Reviews, next checks and limits

Both planning reviews accept the bounded repair after the actual-content identity clarification.
See [plan dispositions](2026-11-25-cli-notice-plan.md) and [brief](../tracks/H-cli-notice-preservation.md).
Final independent correctness/design source/focused reviews accept v2 with no required
findings. Both independently reconcile102/13 native outcomes, source pins, exact notice and
meaningful refusal cases. This accepts only the code/component stage.
At the component acceptance checkpoint the new full run had not started. The current
clean run is recorded below; no GREEN new kit or full test count is inferred from helper
fixtures or old qualification.

After required findings close, commit reviewed source and use a fresh short D: checkout with
repeated normal-shell prerequisites, then the original full command once:
pwsh -NoProfile -File tools/release/Invoke-ReplayKitQualification.ps1 -RunSolutionTests

Retain original exits/TRX/source pins/JSON, check new original/relocated notice bytes/manifest/
CLI identity and both replay witnesses, and archive the results. Any later source change must
get affected verification and review before qualifying another clean source.

Product C#, contracts, package versions, public replay data, reference projects and root
README are unchanged. No GUI, model/account, new live cohort, native macOS, clean-person,
frozen H10/H4/H5 package, legal approval or release acceptance ran. The historical H12 matrix
remains an immutable description of its original kits and64open groups; root-notice repair
in a future new kit does not retroactively change those records or close all rights gaps.

## Fresh clean Windows run active

Reviewed source commit94e88f2d5660f88da2ac0738fbf193b17cba7654 is in a fresh, equally short
D: clone with independent Git objects. Seven exact reviewed pins match; all303unchanged
qualified build inputs and seven public replay inputs match7df09c7. No code changes after
review except recorded EOF formatting cleanup; exact original bytes remain retained.

The actual fresh NoProfile, non-elevated shell reapplies short D: TEMP/TMP, private CLI home
and preserved private D: NuGet cache. Durable native write/flush/rename/readback, disposable
Git-init/delete and symlink-create/read/delete pass again in temp and source. Invocation1
marker at07:56:39UTC binds source/preflight; the unchanged original full command is active.
SDK, pinnedRelate and restore exit0. Build/test/kit/replay/failure/final-source stages are
pending; no result or new kit acceptance is claimed. Frozen source is not edited.

The same run now completes build with exit0,0warnings/errors in6m18.20s. First terminal
CheckpointLab suite61passed/0failed/0unexecuted. Other suites and all later kit/replay stages
remain pending. These partial results do not establish a complete solution or new kit.

## Original full run: Budget failure observed while other suites continue

The same invocation completes App513/0/0. Six current terminal suites total1,296passed,
1failed,0unexecuted; remaining suites still run. Budget is245/1. Its original failure is
ClaudeUsageTests.CallerCancellationSettlesTheOriginalChildBeforePropagating: a sharing
IOException reading controlled fixture-facts.json on D:, in Facts(root) before cancel.Cancel
atline194. The original stack/error/test/execution IDs and hashed TRX are retained privately.
This is not a failed child-settlement assertion; the lock owner and causal mechanism remain
unconfirmed. The fixture already writes a closed temporary file then File.Move publishes it.
Read-only source analysis precedes any focused experiment or source edit. Original full run
is not interrupted or retried; all new kit stages remain pending.

C: independently reaches0free. No causal link to the sharing violation is inferred. Another
386obsolete top-level DLL/PDB/EXE files in only the prior private authoring test outputs are
archived and byte-read back before duplicate removal:210,382,948bytes, archive SHA256
544365A4B939E680EACD7EA9761BD79287489637BD9C4B431F9F97164B40B9F9.
Original user checkout, all qualification/failed roots, fixtures and previews are untouched.
The operation restores about190MB of headroom; the active run still writes to D:. One earlier
process diagnostic used a reserved PowerShell variable and its process flag is discarded;
corrected DriveInfo/PSDrive checks both confirm exhaustion and the original session stayslive.

Ten suites now total2,561passed/1failed/0unexecuted, with Store still pending. Both independent
source analyses accept the [test-only settlement-boundary plan](2026-11-25-budget-facts-settlement-plan.md).
Its two-file F test/fixture amendment remains inside H13 qualification, without F feature
completion. Implementation waits for original terminal outcome and verified archive.

## Original94e88f2 qualification terminal and preserved

Original command ends exit1 at the test stage. All11 suites/2,887unique linked executions
reconcile to2,886passed/1failed/0unexecuted, with every other outcome counter zero. Store325
passes; only the Budget facts-read case fails. Source stays exact clean94e88f2 with seven
reviewed pins unchanged. SDK/Relate/restore/build exit0; testexit1. Later qualification/helper,
kit, relocation/replay/failure/final-source stages did not run. No new H13 kit exists.

Original qualification.json SHA256:
01B133356DD474189077110D20B009F116EAD8F078702FEB430FA002F4FFB0CE.
Private failed-run archive43sourcefiles+inventory,20,683,746bytes, SHA256:
56FE6CE4C66CE0B3B51B010F10C76302F9EDBE3D1B0249940AA371CAD83554BA.
All archive entries and original files are rehashed; source bundle, preflight, actual
exits/streams/TRXs/error/source-after and original failed JSON remain untouched. The existing
full-success auditor is not used to relabel this failed run as passed.

After those gates, a separate F test/fixture checkout starts the accepted deterministic
locked-facts RED. Only the two planned test files may change; no production implementation,
H13 tooling, deadline or lifecycle assertion change. New full qualification waits for focused
ordinary/locked cases, full Budget checks and independent reviews of the repair.

## Reviewed Budget repair integrated for new qualification

Both independent final source/component reviews accept the test-only repair: controlled
RED1/1, focused2/0 and full247/0 on Windows and native Linux with exact linked identities
and source hashes. Two-file commita624e50 is integrated ff-only; seven H13 tooling/notice
pins remain unchanged. No production or deadline/assertion weakening. Full details are
in [repair verification](2026-11-25-budget-facts-settlement.md).

The additional theory case makes the expected next full solution2,888, not a result yet.
A new fresh short clean source and repeated normal-shell prerequisites precede the original
full command once. Failed94e88f2 remains preserved and failed; no new kit is claimed.
