# B7 follow-on: sessionless composer contract

This is an implementation checklist for accepted R6, not an active second package or completed
feature. Root owns Contracts and shared Host wiring; A separately owns actual file-candidate
approval/publication in Store. Source-baseline acceptance, the real composer and stable reopening
remain required for full B7.

The guarded prerequisite is implemented at8682a83, with both independent source reviews,
local solution1,498/0/0 and authored replay passed. Pushed evidence68b6722 is in original
CI44007974186; platform acceptance remains pending before downstream adoption. See
[the exact source/command report](../reviews/2026-11-17-sessionless-composer-contract.md).

## Coherent amendment

- Append `HarnessId.None` after existing values. Keep required strict wire names, no ordinal
  changes, aliases, implicit defaults or rewriting of existing recordings.
- Allow None only for recognized session-null human composer words and file-candidate approval
  shapes. Reject Native/raw/unrecognized payloads, bootstrap, sessions, files, checks, proposals,
  tools and packet delivery. Require author `you`, exact text/timestamps/allowlists. A None
  approval must name its Candidate and carry no invented proposer/evidence hints.
- Require trusted HostIdentity independently of owner text. Keep Words/Approval projection
  capabilities, ComposerWords ⇒ Words, and direct CanProject behavior restrictive. The enum
  and structurally valid payload grant no authority.
- Reject None in every public SourceRegistration, even null-session or zero-capability sources.
  Preserve authenticated scope-before-dedup and the existing four-tool/no-approval surface.
- Use explicit None from trusted file-origin composer composition. Keep the legacy default/retry
  binding: globally changing the default would change canonical Harness for an existing stable
  composer-words identity and conflict on retry. No new port/service abstraction is needed.
- Preserve replay's existing All-minus-ComposerWords and raw-only HostIdentity policies. Never
  add ComposerWords to admit None history. Retain original content, sequence, times and How;
  replay creates no new approval authority. Lifecycle context missing from an isolated canonical
  stream stays unavailable; the enum amendment does not prove complete file-history replay.

## Meaningful verification

Cover exact None words/approval roundtrips; invalid kinds/sessions/Native/generic payloads/authors/
hints; missing host identity; raw-only with insufficient projection capabilities; unchanged old
enum/wire/fixture bytes; public source modes and HTTP scope rejection; an exact composer port
observation; and applied/raw-only replay with no ComposerWords. Existing authored replay stays
unchanged. Real operational candidate existence, fresh result/head checks and absence of fake
Harness/Session nodes require A's later real-store tests, not expanded double business logic.

The read-only correctness audit identifies these existing seams: SceneEvent.cs,
SceneEventValidation.cs, EventContext.cs, MindHostOptions.cs, ComposerService.cs and
RecordingReplay.cs plus their focused tests. No implementation, tests, CLI/native/model or UI
execution occurred during that audit. Freeze the actual source and obtain both independent
reviews before relying on the amendment downstream.
