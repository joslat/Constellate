# H3-A: first-live recording and public replay

Status: accepted after both final audits and current App508/build/both public replays/output-local
repeat/455 stable pins. This completes H3's first-live package; planned H10 retains the separate
fresh frozen-build recording. It follows accepted Presence at `20c9b993`.
The readiness inventory is recorded in
[the review record](../reviews/2026-11-19-release-readiness.md).
Follow [execution-rules.md](../execution-rules.md) and the standing build authority.

## Scope and ownership

Curate the accepted first complete Claude checkpoint story into a public, no-key presentation
replay. Preserve the protected authored21 fixture and its default command. Add an explicit
recorded-input route through the App and replay script using the existing
`RecordingReplay.LoadRecordedAsync`; do not grant composer or operational authority.

D owns App source/tests in the App worktree. H owns demo inputs, script and provenance manifest
in the demo worktree. Root coordinates those boundaries, shared documentation and integration.
Preserve/hash accepted dirty work before changing a worktree branch. The correctness and design
reviewers must not author the implementation they review.

The exact agreed schema/CLI uses `--recording <manifest.json>` exclusive with `--events`;
the script exposes `-Recording` separately from the authored default. Schema1 binds the relative
events file and optional inert artifacts by SHA256 and retains source versions/hashes, exact
selected sequences, limitations and explicit workspace bootstrap. Validate confined bounded input
before starting Relate. Root coordinates the small additive Host `ValidateRecorded` helper to
share existing pure admission checks; it adds no protected contract or operational authority.
Concrete curation, preservation and test evidence is in
[the H3-A review](../reviews/2026-11-19-recorded-replay.md).

```mermaid
flowchart LR
    Manifest[Declared source and bootstrap] --> Check[Bounded files and hashes / pure admission]
    Records[Exact selected canonical records] --> Check
    Check --> Store[Fresh isolated Relate replay store]
    Store --> Document[Recorded origin / separate source and replay metadata]
    Document --> Views[Read-only views and history]
```

The input hash binds the selected bytes; it does not authenticate arbitrary provenance claims.
The bootstrap creates only the declared Workspace/Task/Harness context. It creates no rule/HEAD
and inserts no synthetic event. No arrow leads back to the operational mind or composer.

Private original recordings, failed attempts, native transcripts and evidence remain immutable
and uncommitted. Prefer a closed, exact subset of safe canonical records over rewriting observed
payloads. Retain original sequence numbers, source identities, content and disposition; document
omissions and the source hash/versions. Any required transformation needs an explicit provenance
decision before implementation. Original receipts identify the source; replay receipts are new.
Do not publish transcripts, credentials, machine paths, private configuration or full model turns.

## Exit evidence

- A reviewed public recording and manifest with actual source versions, hashes, selection scope
  and privacy exclusions. User approval was by reference to the exact proposed sentence; do not
  claim physical typing of the whole sentence.
- An explicit recorded-origin no-key command, with compatibility for the authored default.
- Real-Relate import/readback preserving canonical content and Applied/RawOnly disposition,
  isolated data, deterministic domain facts, positive closure of the original owned child and
  no tools/listeners/models. Verify R1 failure, R2 pass, unchanged control, heads, stale holders
  and the passing check's path to the exact user-approved words.
- App tests for input validation, origin, history and disabled mutation. Compare controlled
  headless frames with the current design and label them accurately.
- Relevant current-source integration checks, source hashes and two independent final audits.

The original combined H3 is split for clear tracking: H3 is first-live curation/public replay,
now done; H10 is the separate fresh complete recording from the frozen build, still planned.
This package does not start that recording, packages, snapshot, full-platform qualification,
native/manual UI, accounts or models. No new feature freeze is asserted by this brief.

## Remaining order

After this reviewed push, make the explicit freeze/scope decision and qualify a release candidate.
Keep the fixed 4 December fresh-recording gate. H10/A9 precede H4's inspectable snapshot; H5 builds
the packages; full portable B7 and incident disposition precede H6's fresh-environment run;
H6 precedes H7 and H8. Native Windows/Linux/macOS requirements remain distinct from cross-publish.
No additional hosted Actions run is needed while local or other available runners can verify it.

C7's quota rejection, broader C9/C12 attachment, F8's same-account gauge comparison, optional F7,
D9 native/manual acceptance and D11-HOME's persistent registry remain explicit open/deferred
scope decisions. Do not silently convert them to accepted work.

### Windows rehearsal before the 4 December gate

Use the polished `48220c1` Windows build for the read-only participant
rehearsal. Both keyless routes, notice and artifact checks, console reopen,
the direct Relate proof and both native j11 sizes passed. The exact package
passed all 672 Windows App cases. The earlier live rehearsal and historical
group, checkout, hand-over and retention examples
retain their recorded source pins. D9 still needs its
applicable specification and actual five-task user review. The fresh
frozen-build recording still needs the human's exact composer approval.

If those prerequisites remain open at the gate, record the missing
evidence and any reviewed scope decision in the execution tracker.
Use the existing cut order and preserve the native checkpoint loop,
stale-work query, passing check, exact-sentence provenance and keyless
replay. The final snapshot, supported packages, fresh-person run and
submission keep the dependency order above.
[Freeze rehearsal guide](../acceptance/freeze-rehearsal.md) ·
[Current package](../reviews/2026-12-03-workbench-header-and-relationship-labels.md#polished-windows-rehearsal-on-48220c1) ·
[Current specification evidence](../reviews/2026-12-03-d9-specification-disposition.md) ·
[Cut order](../design/build-plan.md#what-is-cut-first)
