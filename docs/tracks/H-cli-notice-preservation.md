# H13: retain the versioned Copilot CLI notice

25 November 2026. Sole follow-up after accepted H12 at f4077a4.
This repairs the confirmed G-CLI-LICENSE file omission in reusable H11 tooling.
It does not start frozen H5 packages or change the current RC support profile.

## Confirmed problem

The SDK 1.0.31 copies CLI 1.0.109 runtime assets but excludes its root LICENSE.md.
Both accepted 7df09c7 kits contain that runtime and omit those exact license bytes.
H12 retained the 2,955-byte notice, SHA256
B9680937E10425BF19862908856C16ED274E6B81A1368BD62BE7A757EAB21628,
alongside exact SDK props/targets and CLI package metadata. All original kits stay immutable.

The current [official upstream notice](https://github.com/github/copilot-cli/blob/main/LICENSE.md)
also specifies retention of the license and applicable notices, but its section 8 differs
from the retained version. A current website must not substitute for the exact-version text.
This is notice preservation, not an opinion that every redistribution/eligibility condition
has been met.

## Bounded change

- Add the unchanged versioned root notice under tools/release/notices with a small reviewed
  provenance/pin record. Disclose its source and exact unchanged bytes in docs/reuse.md.
  No runtime binary or upstream implementation is committed.
- Add one focused notice-copy helper to ReplayKit.Common.ps1 and call it from Build-ReplayKit.
  Identify the actual published SDK library and restored SDK props version. Match the reviewed
  SDK 1.0.31 / CLI 1.0.109 pair to the pinned notice; an unknown pair is refused rather than
  silently attaching unrelated terms. Parse XML with external resolution/DTD disabled.
- Require actual confined published CLI files when its SDK is declared. SDK props alone are
  a default, not CLI identity: bind published core wrapper/runtime content to the actual
  versioned SDK build cache, CLI package metadata/completion marker and exact license hash.
  Refuse custom/unprovable associations; do not execute the CLI or build a general resolver.
  Validate notice bytes,
  identity and all confined source/destination paths before creating the supplemental output.
  Refuse existing destinations and aliases; preserve the builder's incomplete/nonpromotion
  and original error semantics. Do not remove or rewrite any runtime asset.
- Copy the exact license to notices/GitHub.Copilot.CLI/1.0.109/LICENSE.md in new kits only.
  Record SDK/CLI identity, provenance, relative notice path/size/hash and unresolved review
  state in dependency-notices.json. Keep ReleaseReady=false and all nested/eligibility gaps open.
- Do not broaden the NuGet notice collector, package versions, supported features, product C#,
  contracts, model/human semantics, source/public replay inputs, root README or reference projects.

## Meaningful verification

1. Preserve the H12 counterexample: both original kits and root-notice absence are immutable
   evidence of the existing defect. Add a focused behavioral regression that fails on current
   tooling and observes exact copied bytes and identity on the fixed helper.
2. Finite refusals: unknown SDK or CLI version, missing actual CLI/SDK metadata, changed published CLI
   content with unchanged SDK props, changed notice
   bytes, unsafe/aliased source or target, and existing output. Check refusal does not create
   or replace supplemental notice output or change source/runtime sentinels.
   Prove SDK-not-shipped does not claim a CLI notice; an unexpected CLI without its SDK fails.
3. Run all affected release helper/qualification checks on native Windows, then available native
   Linux checks with truthful OS/source scope. No emulated or macOS claim.
4. Obtain separate independent correctness/design reviews of the final code and evidence.
   Then qualify a fresh short clean checkout at the reviewed source, with fresh short TEMP/TMP,
   disposable Git/symlink checks, a non-elevated NoProfile shell and the original command:
   pwsh -NoProfile -File tools/release/Invoke-ReplayKitQualification.ps1 -RunSolutionTests
   Preserve every original/failed run and all staged failure artifacts.
5. Inspect the new original/relocated kit: exact notice hash/path and manifest coverage,
   unchanged runtime/public input bytes where comparable, both replay origins and their
   witnesses, no UI/model/account, and explicit ReleaseReady=false.
   Retain source pins, original exits, test identities, JSON and a checked archive.
   Do not relabel old qualification as a new full run.
6. Maintain execution/progress records and generated HTML; run Stamp/Check and git diff --check.
   Batch records with the reviewed increment. Only then publish under standing authority and
   conditionally fast-forward the clean original checkout; never overwrite local edits.

## Storage and ownership

The system drive reached about 230 MB free. Only 608 reproducible files in the former
authoring Ahp/Budget obj directories were archived to the owned evidence volume, read back
and hash-verified before duplicate removal. Original checkouts, qualification roots, failed
runs, fixtures and previews are untouched. C now has about 0.76 GB free; no new build goes there.

Use the independently cloned short private D: checkout and short D: TEMP/TMP/CLI home plus
the already preserved private D: NuGet cache. No global profile, cache, Docker/WSL service or
user directory cleanup. Native Linux continuation requires verified storage/tool prerequisites;
do not start a heavy run if the host cannot support it safely. No GUI or remote messages.

Root coordinates tools/release plus disclosure/progress records. Both reviewers are read-only.
The private full storage mapping and exact archived source bytes remain outside Git.

## Acceptance and remaining gates

H13 means new qualified kits preserve the exact reviewed CLI root notice and reject unsupported
notice associations. It does not clear G-CLI-NESTED, other package/native/font/runtime obligations,
service terms or eligibility, and it does not retroactively fix the H12 historical kits.
Native macOS/full B7, manual/human acceptance, feature freeze, H10/H4/H5/H6/H7/H8 and whole
release/submission requirements retain their real prerequisites and evidence requirements.
