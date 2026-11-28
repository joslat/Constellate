# C9: bounded private rejected-input diagnostic

28 November 2026. Repository preparation only. M13 failed and its one-launch sequence is stopped.
This increment does not authorize M14, another model, another prompt or a relaxed acceptance gate.

## Question and limits

M13 rejected its first Write at the expected fixture path because the decoded content differed
from the prescribed 37-byte Unicode/CRLF value. The rejected content measured 748 UTF-8 bytes and
five lone CRs, but was not retained. Existing evidence does not establish its origin. This mode
can reveal a future collector-decoded value; it cannot recover M13 or prove which upstream
component produced it. It is optional forensic instrumentation, not a causal repair.

The actual installed-harness acceptance contract remains unchanged: exact task/model/input
values, four file calls, six hooks, three canonical read proofs, outside denial, sentinel
preservation, full stream accounting/EOF, zero domain FileWritten events, and original
child/pipe/bridge closure. No current native or whole-C9 acceptance follows from authored tests.

## Authorized source scope

Use the existing C16 worktree on codex/c16-private-rejected-input, based on clean f4cf26f.
Change only the collector and qualification test infrastructure, its authored controlled-child
scenario, and one new partial test file. Production/contracts and provider routing are unchanged.
Root owns all build/test execution. The author prepares compiling default-null seams and tests
before retaining or publishing any content. Genuine RED evidence must precede implementation.

## Data and lifetime contract

- Default is off. The explicit flag --capture-rejected-fixture-write-a-content is accepted only
  with the existing explicit streaming diagnostic. Bind the opt-in and honest raw-field privacy
  description into its prepared manifest. Existing modes, task literals, budgets, byte equality,
  safe-export fields and --no-session-persistence remain unchanged.
- Eligibility is first Write/A, call index 0, after all current read/session/tool/canonical-path
  guards pass. Require exactly file_path/content string fields and the existing 4,096 UTF-16
  code-unit cap. Shape/path/earlier refusals, Edit and later calls capture nothing.
- Retain at most one immutable decoded string. Do not retain a frame, JsonElement, identifier,
  path or surrounding message. First refusal and first capture are immutable; empty content is
  eligible. No trimming, normalization, replacement encoding or changed equality.
- Publish only after the original operational result/refusal is frozen and the same original
  owner/pipe/bridge/end operations are positively settled. Incomplete ownership skips publication.
  No new worker, deadline or model budget. Use the still-live existing deadline for optional I/O.
- Fixed private destination: evidenceRoot/private-rejected-write-a/content.utf16le. Encode exact
  UTF-16 code units little-endian, no BOM or replacement, at most 8,192 bytes. Reuse existing
  owner-only/no-reparse guards. Create a known private pending file, flush/close, then publish
  without overwrite. Preserve existing files, foreign/reparse destinations and user edits.
  Retain a failed bounded pending artifact; do not delete it automatically by path. Revalidate
  private ancestry/owner/reparse guards after awaited reads immediately before publication.
- Publication failure is diagnostically unavailable. It cannot alter the original outcome,
  qualification, first refusal, cleanup, ledger or retry decisions.
- Raw content and reconstructive derivatives, including its content hash, stay out of console,
  schema/status, tracking, Git and public evidence bundles. The opt-in retains one raw field
  privately; do not describe that artifact as sanitized metadata or a transcript-free guarantee
  covering all raw data. No stdout/stderr/frame/transcript journaling is added.

## Required verification and gate

The initial 22 authored rows cover changed/empty/4,096 eligible values; default-off/4,097/wrong
path/shape/earlier refusal/Edit/later-call exclusions; immutable capture and recursive export
canaries; exact code-unit packing including unpaired surrogates; enabled/disabled controlled
helper cohorts; held originals preventing early publication; failure preserving frozen outcome;
success producing no artifact; collision, reparse and foreign-ACL preservation. Use real guarded
filesystem I/O, original task joins, explicit wall-clock watchdogs and the normal test profile.

Freeze the actual source/case/method matrix before Root execution; do not treat these proposed
counts as passes. RED must reach original refusal/lifetime preconditions before failing for the
new missing observation. Then run affected/component checks and obtain independent correctness
and design reviews. Preserve M13, all earlier failed runs and the accepted 639-case checkpoint.

A future native diagnostic needs a separate concrete operational plan and release decision
following those checks. This brief provides neither that authorization nor a reset of the
exhausted native sequence. Production gate07 and clean qualification08 remain dependent on real06
acceptance. Overall delivery goal remains active; no GUI or unavailable-platform claim.
Independent source review after GREEN35 requires two preservation corrections: fresh private
path guards after awaited byte validation before publication, and removal of path-based failed
pending deletion. Retain one bounded private pending artifact on uncertainty. Add actual directory
swap and newer-pending preservation controls, plus the malformed private-flag credential guard.
Enabled policy says it may retain an eligible raw field; policy does not confirm capture.
The final frozen source and affected/full evidence below close these review findings.
Final corrected source adds only a fixed opt-in-only capture disposition: not-eligible/not-attempted,
publication-unconfirmed, or publication-verified-at-publication. Use the actual publisher return;
file existence is not evidence of verified capture. The observation is limited to verification
at publication. Existing default status fields remain unchanged. Both final source reviews close
all three P2s and disclosure wording. Actual affected matrix is37cases/17methods (prior12controls
plus25newrows/12methods); all37passed. Full664/236 validation passes with both final evidence reviews accepted. Sourcef1bae72 is integrated84e1940; this remains repository/component acceptance only.