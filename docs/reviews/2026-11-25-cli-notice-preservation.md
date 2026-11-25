# H13: exact Copilot CLI notice preservation

25 November 2026. Current status: both independent source/component reviews accept revision2 with no
remaining required findings. New clean qualification is next. No final packaging or redistribution approval.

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
New full clean reviewed-source qualification has not started. No GREEN new kit or full test
count is inferred from helper fixtures or old qualification.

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
