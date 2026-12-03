# Public source preflight and judge replay

3 December 2026. Candidate `2d442a4c50f1e15318e1d732609537d430f3832e`.
This is a local qualification check before the frozen recording and public
submission steps. The exact approved public content still needs a review.

## README verification on Windows

`git archive` exported all 1,084 tracked files. Its tar SHA-256 was
`DB3C0E246377EF6CA829FF845F1939958FF85969B674CF8523D8041AC083CFA3`.
The archive contained no `.git` directory or local `.relate` state. Both
README commands ran from a fresh extraction on this Windows SDK host with
provider credential variables cleared in the run process. The first command
downloaded Relate 1.0.1 and passed its pinned Windows SHA-256 check:
`08F3E1BA00737C4600B73605AD8FA576B5EEE7706BB03DD33E05D9276836AE4A`.

```powershell
pwsh -File ./demo/replay.ps1 -Verify -Moment Passing
pwsh -File ./demo/replay.ps1 -Recording ./demo/recordings/first-live-claude/manifest.json -Verify -Moment Passing
```

| Route | Applied | Result | Earlier-rule roles |
|---|---:|---|---|
| Authored design preview | 21 | 24 rows, none missing, exact sentence | Implementer |
| Curated live recording | 22 | 24 rows, none missing, exact sentence | Importer and Proposer |

Both commands exited 0 with empty stderr, no UI initialization, and their
owned Relate children absent after exit. The host had .NET and an existing
package cache. An anonymous public clone, the default desktop launch, a
fresh person's install and further native platforms still need their own
checks. No model ran.

## Repository and credential review

The existing GitHub repository is private. The public surface inventory
found 30 remote branch tips, with 13 outside the proposed main's ancestry.
The remote reported no tags, pull requests, pull refs or note refs. The
candidate has 818 reachable commits. The candidate and all remote branch
tips together have 831. One commit repeats its parent's tree, so the Git
patch scanner reported 830 commits with changes.

Gitleaks 8.30.1 ran locally against the complete selected Git history and
a fresh extraction of the candidate archive, with redacted output and
decoding enabled. Both scans returned exit 1 with the same three alerts.
Review identified a C# file-sharing expression, a documented source
SHA-256, and a fixed authentication pair for a temporary lab fixture.
The lab's client uses that pair against loopback. Review whether to include
the fixture in the public copy. The tested scopes yielded no confirmed
production credential.
[Gitleaks scanner documentation](https://github.com/gitleaks/gitleaks#usage)

The filename inventory found no tracked local runtime folder, private
recording filename, database, or captured video in the candidate. The
only flagged archive is the pinned Relate dependency notice ZIP. It matched
its recorded SHA-256 and contains 421 entries.
Nine tracked files matched the Windows profile-path pattern and 95 matched
the developer checkout-path pattern. The candidate history also contains
two distinct non-noreply author or committer addresses. These are separate
publication decisions from credential scanning.

Select and review the exact public history and content before publication.
The existing remote's extra branch histories would be visible if the whole
repository became public. The public README also needs the live provider,
model, and key-entry instructions from the runbook, plus the final snapshot
and replay links. Complete that after the frozen recording and scope review.
[Submission runbook](../tracks/H-demo-and-submission.md#submission-readiness-on-3-december)

Raw receipts, the scanner asset verification and the private inventory are
under `.relate/public-release-audit-20261203`. Independent reviews checked
the replay and history scopes. Visibility, the `relate` topic, final
redistribution review and submission remain open.
