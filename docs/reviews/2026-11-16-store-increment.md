# Real Relate ledger, initial Gate 1 increment

Track branch commit 3df941b implements the ten-operation store, local authenticated Relate child,
strict event projections, typed commands, history queries and staged Markdown export. It is
reviewed in isolation; integration still needs the shared MindPolicy reference and real host loop.

The real 21-event authored replay now compares every story node/relationship property to the seed:
23 nodes,32 relationships. FindStale returns chat1/r1/its importer/failed check and excludes the
control and updated reviewer. Trace returns the passing check's recorded path to the exact human
sentence. No actual harness recording is claimed by this authored fixture proof.

## Independent reviews and fixes

Correctness reviewer plan_scope_review identified six findings: workspace ownership missing when
only raw events exist; approval aliases skipping immutable key/Interaction checks; multiline
summary flattening; duplicate Check-id handling; one-element artifact-array supersession; optional
bootstrap scope read as required. All fixed and re-reviewed. Four binding/approval/summary cases
failed before fixes; the other three cases were added after the fixes and passed.

The coordinator added a cross-route check retry regression (failed1 before fix). Its resolver then
exposed replay-sequence and authoritative-How defects found on re-review; both cases failed2/2
before correction. The resolver now runs only for live internal check authority, verifies original
owner/scope/current authority/content and returns the original receipt without allocating a sequence.
Replay preserves distinct raw Check observations. A test comparing JsonElement records by reference
was corrected to compare immutable receipts/metadata and serialized event content.

Design reviewer contract_tool_review identified driver-disposal failure skipping child cleanup,
inconsistent multi-query stale snapshots, and export replacement hiding unsupported files or
.gitignore edits. Child cleanup now runs in finally; stale reads use one gated transaction; export
hashes non-engine files and rejects unsupported files before replacing the vault. Both reviewers
accepted the fixes with no remaining material findings in their inspected scope. Shared pure policy
wiring remains an explicit integration prerequisite, not an accepted duplicate implementation.

## Verification

Last full command in .worktrees/store:

```
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release
Passed! Failed:0, Passed:27, Skipped:0, Total:27, exit0.
```

All are meaningful tests; the assembly smoke test was removed. Tests use checksum-verified
Relate1.0.1 and Neo4j.Driver6.3.0 in isolated ignored stores. Coverage includes atomic rollback,
cancel-before-commit, eight concurrent identical retries, owner/capability checks, raw-retry
immutability, live sequence allocation/paging/late observations, metadata-only startup, version
refusal without reset, process cleanup, expected-head races, exact whitespace, immutable assumptions,
retry after a later head, eight-revision stale history/cycle detection and canonical live-event replay.

Real Markdown tests cover exact text, pending startup recovery, failed-stage recovery, lost export
acknowledgement, hand edits, .gitignore changes and unsupported-file preservation. Export builds a
new Relate Markdown vault before guarded directory publication; durable target hash/backup metadata
permits recovery. Approval and export are separate commits; no distributed atomicity is claimed.
Driver-disposal-exception cleanup and stale-read snapshot ordering were verified by source review
and the existing lifetime/history tests; no synthetic fault/stress test for those exact timings ran.

Not run: shared-policy integration, real host/fixture receipt loop, independent platform execution,
long-running/crash/power-loss stress, installed helper or actual harness capture. Windows is the
executed platform. Final track acceptance remains pending integrated verification.

## Binary acquisition wiring

The coordinator added the same release's five hashes in tools/relate/releases.json, a PowerShell
download/check command and CI setup. Ran tools/relate/Get-Relate.ps1 on Windows: exit0, Relate1.0.1
win-x64, SHA25608f3e1ba00737c4600b73605ad8fa576b5eee7706bb03dd33e05d9276836ae4a.
git diff --check returned exit0. Downloaded executables remain ignored. macOS/Linux downloads and
CI jobs have not run locally or remotely in this increment.

## Shared-policy integration follow-up

Reviewed follow-up50354a2 wires A to MindPolicy and removes duplicated proposal, approval identity,
text and summary policy. Runtime checksum verification embeds the same releases.json used by the
acquisition script. A new test rejects an unverified executable before process startup or store
creation. Focused verification passed2 tests; the full real-store suite then passed28,0 failed,
0 skipped. The independent design reviewer accepted these changes and closed the remaining
integration condition. A and B are now integrated; their actual cross-process loop is next.

## Portable Markdown identity follow-up

Real Windows readback showed name/filename sanitization changed revision:uuid to revision_uuid.
The initial lookup returned no row; an explicit original-id regression failed before the fix.
Reviewed6811e5e exports exact id/key properties independently of safe deterministic filename names
and uses logical properties for links. Filenames contain a readable ASCII prefix and full identity
SHA256 to avoid case/punctuation aliases. The Ledger records this correction to illustrative names.
Two real readback tests cover spaces, mixed CRLF/LF, Unicode/emoji identities/text and case/colon/
underscore aliases. The added Unicode case first exposed the test CLI reader's Windows OEM
decoding; explicit UTF8 readback fixed that test harness issue. Both cases passed; full store suite
passed31. Independent correctness/design reviews accepted the projection change. Not run: native
macOS/Linux filesystem execution. Runtime storage remains parameterized Relate only.
