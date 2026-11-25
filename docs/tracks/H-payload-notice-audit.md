# H12: manifest-bound payload notice evidence

25 November2026. Readiness preparation after accepted H11 at qualified source7df09c7,
reviewed integrationff09145. This is the sole new package; no product behavior changes.
The current RC1 support profile and all actual freeze/platform/human gates remain unchanged.

## Goal and boundary

Build an inspectable evidence matrix for the EXACT qualified win-x64 and linux-x64 payloads.
Identify which component/version/source/license declaration/notice evidence supports each
payload file, what remains unreported, and what requires a later decision or evidence.
Package license metadata alone is not clearance of bundled native code, fonts, CLI terms,
usage eligibility, distribution or whole-release readiness. Keep ReleaseReady=false.

This does not build or modify kits, add a dependency/framework, change release tooling or
production code/contracts, launch UI/models/accounts, spend a reset, start a new live cohort,
retry old runs, change global configuration or write to reference projects. No final H5
package, H6 clean-person, H10 frozen recording or native macOS acceptance is inferred.

## Inputs bound before collection

- Source7df09c72501954fbacae9c9cdf6f9214a4f29ab7 on both OSes.
- Windows qualification JSON SHA256:
  F6328CA6C00F56F6FA80814075B5D0029CEADB4DDD6BB1C8AFE6B15B20721810.
- Windows kit manifest SHA256:
  1B1FF071F28771EFFD573E29B1C156E63740ACDCC5B6CEF886802C67F5851CD4.
  Native payload633 files; dependency-notices declares52 packages,13 preserved notice
  references and3 published notice files. Those are inventory facts, not complete review.
- Linux qualification JSON SHA256:
  82B8A32E8CC161E210014C0067AB2381FF94407D0CCD4C9BD12AC0AEE9507BC9.
- Linux kit manifest SHA256:
  7408795B4B48278571230D20E31647EB20C355488B7349CFC3A71C7D0AF4CB50.
  Native payload612 files; dependency-notices declares51 packages,12 preserved notice
  references and2 published notice files. macOS payload is unavailable and outside coverage.

Read actual manifests, dependency-notices, .deps.json, preserved notices and public source
inputs. Consult exact-version cached NuGet nuspec/archive metadata and source hashes to
establish provenance; current website text alone cannot establish old-version terms.
Use primary upstream sources for missing evidence, recording version/commit, URL, retrieval
date and content hash. Clearly label inferred or ambiguous file/component associations.
Do not run reference project code or import its implementation. Do not infer a dependency
was shipped merely because it was restored: start from the actual payload file inventory.

## Deliverables

1. A machine-readable evidence sidecar, bound to both immutable manifests and every payload
   file path/size/hash. Every one of633 and612 files receives a record; a record may explicitly
   remain unmapped. Account separately for project files, notices, generated metadata, public
   story inputs, packages, runtimes and compound/bundled native/font components.
2. Per-component/version declarations, observed notice-file paths and hashes, upstream evidence
   references and a concrete gap list. Distinguish an included package license from unresolved
   embedded components or eligibility. A .dll/package mapping does not exclude embedded assets.
3. A concise repository report and sanitized matrix using relative payload/evidence identifiers.
   Keep machine paths, private caches, original transcripts/tokens and runtime data out of Git.
   Private collection scripts/source snapshots and full evidence remain on the owned evidence
   volume; record their hashes and reproducible verification method.
4. Findings with required next action and scope: missing notice evidence, uncertain provenance,
   unsupported association, or unresolved rights/eligibility decision. Do not silently convert
   unknowns into approvals. Only ask a human for facts/decisions that cannot be obtained from
   connected/local primary evidence, after preparing the concrete affected matrix.

## Evidence representation

Use stable component/evidence/gap IDs and one-to-many file associations. The unique file key is
(RID, relative payload path); shared content hashes must never collapse either platform's row.
Preserve the exact license declaration kind and value, including AND/OR/WITH and alternatives.
Do not elect an OR branch, flatten an AND obligation or turn a file license into SPDX by guess.
Mapping confidence, notice-file presence, unresolved bundled obligations and usage/eligibility
status are separate fields. A mapped file may still have unresolved nested or rights evidence.
Keep full authoritative notice/copyright text bytes privately; sanitize only path/URL metadata
for publication. Credential-bearing URLs must be withheld, not echoed or treated as public links.
## Verification and acceptance

- Verify input JSON/manifest hashes and original kit inventories before and after the audit.
  Never edit originals or silently substitute another build/version/platform.
- Assert exact path-set equality and unique records against each manifest, ordinal path order,
  exact byte lengths/hashes and truthful mapped/unmapped status. Partial or duplicate coverage
  must fail the evidence check. Preserve and explicitly distinguish compound-file obligations.
- Every asserted evidence/notice link must resolve to the observed content/hash; missing or
  unsupported terms remain gaps. A source URL or SPDX expression alone is not a preserved
  copyright/notice file, nor proof of an entire bundle's licensing.
- Use a finite private-copy negative-control set: wrong manifest or platform binding, missing
  or duplicate payload row, changed size/hash, broken notice/evidence hash link and an asserted
  mapped/verified association lacking its required support. Each must be rejected. Preserve
  original qualified kits and authoritative input snapshots; do not mutate them for tests.
- Review the matrix and findings independently for correctness and design before accepting H12.
  Reviewers do not author the collection or edits. Record all finding dispositions and limits.
- This documentation/evidence-only increment changes no307 qualified build inputs or7 public
  payload inputs. Reuse accepted native qualification; no redundant full test run is needed.
  Run progress Stamp/Check and git diff --check; mechanically verify the unchanged input hashes.

H12 done means exact file coverage and reviewed known evidence/gaps, not exhaustive discovery of every embedded component. It
DOES NOT mean all gaps are resolved or redistribution/release approved. Later frozen artifacts
need a fresh identity/delta audit and all actual H5/H6/B7/human/freeze/release requirements.
The global delivery goal and original whole-track obligations remain intact.

## Ownership and next order

Root owns this evidence/readiness package in the existing isolated authoring worktree. Scope is
this brief, docs/reviews evidence/report and shared execution/progress records. Private artifact
collection uses only owned evidence output. Do not edit root README or qualified source/kits.
After this inventory, resolve eligible notice evidence; actual human/platform/freeze blockers
remain visible. C9/C12/F7 remain excluded from the current RC profile, not marked accepted.