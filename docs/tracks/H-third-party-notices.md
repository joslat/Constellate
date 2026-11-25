# H14: retain conventional third-party notice files

25 November 2026. H14 Windows source/artifact acceptance passed at clean `8a9a1b2`:
2,896 tests, 113 helper checks, 13 qualification checks and 21 native failure checks passed;
all 12 stage exits are zero. Both actual 642-file kits and all eight added notice associations
were verified. Both independent final reviews accept, and the complete evidence archive
and originals were rehashed. See [final evidence](../reviews/2026-11-25-third-party-notice-preservation.md).
New Linux/macOS, native GUI/model/human, rights, freeze and release acceptance remain open.
Preserve the original checkout and every qualified/failed run; do not restart WSL or Docker.

## Reviewed qualification-unblocking scope amendment

The notice-only scope below remains the preservation policy. After the archived d9f980b
and0d83079 failures, both independent reviews accept a narrowly bounded addition: one
production Hooks signal-reader Read|Delete flag, protected native controls/private diagnostics,
and three App TEST request reads. FullApp515/fullHooks301 pass. Production command/source/ACL
pinning is unchanged; no WRITE sharing/retry/timeout/admission fallback. The one product C#
exception supersedes the original notice-only exclusion below; contracts/rights/other runtime
changes remain outside this increment. See [reviewed repair](../reviews/2026-11-25-published-read-repair.md).
The fresh full qualification and actual kit/notice/archive reviews now pass. The payload
comparison accounts for exactly this one production source flag; it does not claim blanket
production-source immutability.

## Confirmed omission

Read-only original-helper reproduction at clean1d38139 produces2expected failures.
Get-ReplayKitNoticeFiles selects LICENSE but excludes THIRD-PARTY-NOTICES.TXT because
its current basename rule starts with license/notice/copying/copyright. Exact restored
NuGet metadata confirms both runtime packages at10.0.15. Their full notice bytes are absent
bySHA256 from the accepted634-file b8be084 Windows kit:

| Package | Bytes | SHA256 |
|---|---:|---|
| Microsoft.NETCore.App.Runtime.win-x64 |78041|6D15E10A101C6BFFF2AB4429ED061BF76C456FC4B23AD6B03E0D0F8377148A21|
| Microsoft.AspNetCore.App.Runtime.win-x64 |56748|307D014F65D8482314F1400DDEAE7A0CBABB96C2207BCC77F6233CC10588E5D9|

Original helperSHA256:A04AF7C92E614E9ECCF2BF4501E5355C3F2CB36BEBDE5F0A1DFB34C44491B76A.
Original reproducer/stdout/stderr/exit1 and clean source proof are retained privately.
This proves file omission, not exhaustive embedded inventory or redistribution clearance.

## Proposed bounded repair

Extend the existing recognized notice-filename policy to THIRD-PARTY-NOTICES, retaining
its existing suffix/case handling and confined recursive inventory. Reuse the existing
copying,1MB size guard, manifest coverage, package/version paths and unresolved metadata.
Do not introduce a new collector/resolver, fetch changing website text, alter package
versions/runtime bytes, weaken path/error/nonpromotion guards, change product C#/contracts,
modify README or reference projects, or reinterpret rights/eligibility. Exact restored
candidate notice bytes are preserved without claiming every obligation is satisfied.

## Verification and acceptance

1. Preserve the two actual original omissions and immutable H13 kit/source/archives.
2. Add meaningful filename regressions: exact notice detection with unchanged bytes,
   root/nested/case behavior, existing recognized files and unrelated near misses. Preserve
   actual path/alias/size/sentinel refusal behavior; no mirrored implementation-only checks.
3. Run affected release-helper and qualification suites on native Windows with fresh short
   TEMP/TMP. WSL stays unused: no new Linux check/kit is claimed; native Linux/Mac gates remain.
4. Obtain independent correctness/design source/component reviews. Qualify a fresh short
   clean reviewed Windows source with normal NoProfile Git/symlink/file prerequisites and
   the original full qualification command once. No blind retry or old-result relabeling.
5. Inspect original/relocated complete inventories, actual package notice bytes/path/hash/
   metadata bindings, old/new comparable payload delta, both replay witnesses and native
   failure evidence; archive/rehash and obtain final independent artifact acceptance.
6. Maintain execution/progress/reviews, Stamp/Check/diff--check, publish normally, then update
   the original checkout only through guarded clean fast-forward. Keep all actual Linux/Mac,
   human/manual/freeze/rights/whole-release requirements open.

Separate independent correctness/design planning reviews accepted this scope with no required
findings. Account for every added notice in the actual kit; file preservation does not establish
complete rights, embedded-component inventory or other platform acceptance.
