# H12: payload notice evidence, 25 November 2026

Status: **accepted by independent correctness and design reviews; known gaps remain open**.
This is readiness evidence for source
7df09c72501954fbacae9c9cdf6f9214a4f29ab7, integrated by ff09145.
It changes no product behavior or qualified kit. ReleaseReady remains false.

The [matrix](2026-11-25-payload-notice-matrix.json) records every (RID, relative path),
byte length and SHA256 from both accepted manifests. It retains many-to-many associations,
literal license kind/value, independent confidence/notice/eligibility states, evidence IDs
and explicit gaps. Full original notice bytes and collection scripts remain in the private
H12 evidence bundle. Public identifiers contain no machine paths or credential URLs.

| Coverage | Windows x64 | Linux x64 |
|---|---:|---:|
| Exact manifest file rows | 633 | 612 |
| Declared dependency inventory rows | 52 | 51 |
| Full solution tests at qualified source | 2,887 / 0 failed | 2,887 / 0 failed |
| Qualification stages | 12 / all exit 0 | 12 / all exit 0 |

There are 1,245 distinct payload rows, 60 component/container records and 1,003 evidence
content IDs. All files receive an association, including explicitly inferred companion /
generated roles; that is **not** proof of complete provenance or notice compliance.
938 distinct files match declared cached package content. 195 distinct files match the
versioned CLI build cache. These two file sets are disjoint in this inventory; each file
can still have multiple associations, so association totals are not unique-file counts. Identical notice or asset bytes retain every candidate, without
electing a supplying package. A restored dependency declaration alone is never proof
that its code was shipped.

The matrix contains 64 open gap groups: 56 exact-version package notice reviews, Relate,
two CLI groups, four embedded/font/runtime groups and shared-content provenance.
A group can cover multiple files and a file can have several gaps. Package metadata,
a license file being present, a source URL, or a successful test does not close these gaps.
This audit is exact file coverage and reviewed known evidence; embedded discovery is not exhaustive.

## Concrete observations and next actions

- **Copilot CLI 1.0.109 root notice is omitted.** Both frozen build caches identify
  @github/copilot version 1.0.109 and declare "SEE LICENSE IN LICENSE.md". The actual
  LICENSE.md bytes are retained privately and absent by SHA256 from both qualified
  kits. GitHub.Copilot.SDK 1.0.31 props select this CLI version; its targets explicitly
  exclude root LICENSE.md while copying runtime assets. SDK MIT metadata is separate.
  G-CLI-LICENSE links the exact versioned notice and both copying-rule snapshots.
  A later packaging increment must preserve/review this notice and the separate CLI terms.
  No opinion on legal eligibility is made here.
- **CLI nested contents remain a separate inventory.** Copied native runtime, runtime.node,
  ripgrep/tgrep, plugin/scripts and related assets have exact content candidates.
  QuickJS/rquickjs and Windows OneAuthInterop notice text found in the actual bundle
  is retained without assigning unreported nested versions. G-CLI-NESTED remains open.
  Excluded build-cache contents are not automatically claimed to be shipped.
- **Relate 1.0.1 binaries have exact manifest pins.** Each platform's binary matches
  the qualified source releases.json pin. No Relate root license/NOTICE was identified
  in these kit inventories. G-RELATE requires exact-version source/terms and bundled
  notices before redistribution readiness.
- **QuestPDF, Inter font and native graphics/runtime bundles require specific evidence.**
  Verbatim package file/expression declarations and available cache notices are retained.
  G-BUNDLE-QUESTPDF / FONT / GRAPHICS / RUNTIME keep nested inventory, applicable notices
  and any separate eligibility facts open. This does not elect license alternatives,
  interpret eligibility criteria, or assume that a NuGet declaration covers embedded code.
- **Project/source/generated outputs are separate.** Public story inputs match the seven
  explicit manifest source mappings. Fixture source copies and project LICENSE/REUSE match
  qualified source hashes. Project DLL roles use the actual RID dependency target;
  PDB, apphost and companion/generated roles are labelled as layout inferences.
  Project LICENSE applies to project source, not every dependency.

The matrix preserves each package declaration verbatim, including expressions with AND,
OR or WITH if observed; this dataset's declarations are not rewritten or alternatives elected.
Notice-file evidence and eligibility remain independent. Full notice bytes are preserved
privately; only location/URL metadata is sanitized for the repository.

## Verification

Private Python 3.12 scripts ran in order: collect_bindings.py,
collect_package_catalog.py, assemble_matrix.py and verify_matrix.py; after the review finding,
refine_matrix_v2.py and verify_matrix_v2.py ran against new versioned evidence copies.
The checker reports **1 positive accepted; 19 negative controls rejected**:
wrong manifest/platform, missing/duplicate row, changed size/content hash, broken
notice/evidence hash, unsupported verified/mapped claim, changed literal license
declaration, unsupported release clearance, valid-method wrong existing owner, removed
required support, and an unrelated same-license nuspec. Negative cases mutate private JSON
copies only. They are evidence-consistency controls, not product tests.

The checker rehashes both original kit inventories before and after the negative controls,
checks all 1,003 evidence IDs and 1,467 original evidence locations plus retained full-text
copies, validates exact dependency/source links, and confirms all 307 build and seven public
inputs remain byte-identical. The initial reader checked symbolic links; the final checker
also rejects junction/reparse entries. Original qualification input hashes are checked
again against their preserved snapshots. No original failed or accepted run is altered.

Reproduce against a fresh private copy of the audit directory and the retained authoritative
kit/cache locations. In the COPIED verify_matrix_v2.py, explicitly retarget the hardcoded OUT
to that new private audit-copy directory before running it. Bind SOURCE to an unchanged
qualified-source checkout and ROOTS to the retained original qualified kits; the private
evidence-location registry must still resolve its retained cache files. Record any copied
script/path substitutions separately; preserve the original script and its recorded hash.
Remove only that COPY's prior verification-v2.json and negative-controls-v2 outputs, then
run Python on the copied, retargeted script. Without retargeting OUT it still addresses the
original directory and safely refuses overwrite. Location bindings are private, not portable
paths in this repository. Reviewers can independently hash originals without executing scripts.

| Artifact | SHA256 |
|---|---|
| Accepted matrix v2 | 77859E62098856EC8D8555F114A0E23AA5048E40FD33A905BC9E7CB860420673 |
| Preserved initial matrix | 061FF86350C086061E36554BEA827FDC6AB7EBC5E5659E6232296A27F506FDCB |
| collect_bindings.py | 97927A68AC6BA8EB8AFAEEEA2D80E216897D14F31481C38EE0D09551607F02C9 |
| collect_package_catalog.py | E437458B97426F25D16980E3BACBB0E0D95CC70BC93292AD64F637CB0E1A4B7F |
| assemble_matrix.py | F49FA6F05C1EC6413325575863A17475EA37FC35DEEA1573B5350C34B755A052 |
| Preserved verify_matrix.py | 6E1FE40D108CD68BB46A20B3EF579DA94D7D38A4CD7500FD19412B0BEAD34AE4 |
| refine_matrix_v2.py | 2F8B8B4E932017CD1C4220F2F025F82FB6A8C4AEA5B16D43EB3556649B1B43A3 |
| verify_matrix_v2.py | CD3CB653822925A3E12BF4C29154D443D8311F71137C006E85E6E75962C3D09E |

Preserved initial notice-evidence archive: h12-payload-notice-evidence-7df09c7.zip,
3,108,425 bytes, 153 source files plus embedded ARCHIVE-FILES.json.
SHA256: 121F252F30D5205211B40184FFA4D012C8B8CE6F7A290374BEE12E6DBD33046C.
Every archive entry and original audit file was rehashed. It contains all collected full
notice text, scripts, input snapshots, mapping data and negative-control copies. Binary
content-match candidates resolve through the private registry to retained original kit /
cache files; those binaries are not duplicated in this notice-text archive.

Final candidate archive: h12-payload-notice-evidence-7df09c7-v2.zip,
6,686,296 bytes, 177 source files plus embedded inventory. SHA256:
9AC8A299A1683665A092261810F3B353AE16E04CAD5F7E5FB75C5C75011A63DF.
It retains revision 1 and adds revision 2 matrix/checker/19 negative copies and result;
all archive and source bytes were independently read back by the archive writer.

Original Windows qualification JSON:
F6328CA6C00F56F6FA80814075B5D0029CEADB4DDD6BB1C8AFE6B15B20721810.
Original Linux qualification JSON:
82B8A32E8CC161E210014C0067AB2381FF94407D0CCD4C9BD12AC0AEE9507BC9.
Manifest bindings are also in the [bounded brief](../tracks/H-payload-notice-audit.md)
and matrix. The [verification result](2026-11-25-payload-notice-verification.json)
records each negative case and the private-copy hashes.

Progress Stamp/Check and git diff --check are required for the final documentation change.
No full qualification or product suite was rerun: no qualified build/public input changed.
No GUI, model/account run, new live cohort, macOS acceptance, fresh-person run, final H5
package, frozen H10 recording, legal approval or release acceptance ran in this audit.

## Final reviews and finding disposition

Correctness and design independently found **P2: mapping owner/support enforcement** in the
initial checker. A project-output-role with an existing unrelated NuGet component, or with
required evidence removed, could pass because the first checker checked layout but did not
bind the owner and support to that method. Exact/public source methods also needed owner
binding; nuspec checking needed exact identity as well as literal license declaration.
Both reviewers independently found no false attribution in the actual initial matrix.

Disposition: preserve every revision 1 script, matrix, result, negative copy and archive.
Revision 2 binds project/source/native/generated methods to their allowed owners and exact
RID deps/source/manifest support. It checks nuspec ID/version and authoritative dependency
declarations, and requires CLI metadata/copy-rule support. Six native/generated associations
now explicitly link the already retained manifest evidence; file bytes, attribution, notice
text and gap assessments are unchanged. Seven added controls reject the concrete valid-method
wrong-owner/missing-support and same-license wrong-nuspec cases. All 19 cases reject and the
positive matrix plus original kit/source hashes still pass.

Both separate final rechecks accept revision 2 with no remaining required findings.
Correctness confirms owner/support/nuspec enforcement, all 19 retained negative-copy hashes,
public/private byte identity and the corrected reproduction instructions. Design independently
verifies every one of 177 archived source files plus inventory, exact matrix delta and
preserved original evidence. Both accept only the bounded evidence matrix and known gaps.

H12 is complete as defined in the brief: exact file coverage and reviewed known evidence /
gaps. The 64 gap groups remain open. All actual redistribution, eligibility, native macOS/B7,
manual/human, freeze, fresh-person and release obligations remain open. Progress Stamp/Check
and git diff --check pass. No qualified source, kit or product behavior changed.
