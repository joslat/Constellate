# User-requested source publication

On20 November2026 the user explicitly requested: “commit and push everything to remote please”.
The coordinator inventories all eleven owned worktrees. The current App publishing correction
and current progress/review records belong on main. Previously uncommitted track snapshots are
preserved separately, without merging older or incomplete implementations into main.

All nine source snapshot refs below are now pushed to the established private
joslat/Constellate repository. One earlier TCP connection failure is retained; the subsequent
atomic batch push exits0 and a single ls-remote query verifies every exact remote commit.
No force push, history rewrite or stash removal occurs. Each snapshot commit skips hosted CI.

| Owned worktree | Remote branch | Exact commit |
|---|---|---|
| app | backup/2026-11-20/app-test-workload | 06e0548f43b5104d8eac1dd656308c2d91784a0f |
| budget | backup/2026-11-20/handover-policy | 02965755ab120a70036cd7d58940fd4d4911abb3 |
| linux-mind-host | backup/2026-11-20/linux-cli-host | 786a618b6569f1fced27f29b690e1968beb723c6 |
| linux-recorder | backup/2026-11-20/linux-cli-recorder | ee70274d5a54ee678f7f5e2e88a957eaed298457 |
| memory | backup/2026-11-20/memory-index | b86f76f9f3eb5b67457a19f5c1f697e688467287 |
| mind-host | backup/2026-11-20/interaction-memory-host | a637a09de9df1ca1e74ca1ab057ad134fad2391b |
| recorder | backup/2026-11-20/handover-recipient | 7e351e90519e21255f8b9047c849c852d5ac97e5 |
| store | backup/2026-11-20/readback-first-line-observation | 0f9edefa18a3c26a8ee13348070394eddebae240 |
| demo | backup/2026-11-20/replay-kit-tooling | bd1b15120ff4f34debe6bdd907e565eaf1b997cf |

Only inventoried source/test paths are staged in these track commits. Private/runtime artifacts,
credentials, transcripts, reference-machine paths and ignored stores remain excluded under
AGENTS.md. Existing stashes remain intact. The fixture worktree had no pending source change.

These are recovery snapshots, not new integration or qualification acceptance. In particular,
the replay-kit draft has only two readable scripts and cannot run without its missing helper;
the missing source/security state and required reconstruction fixes remain open. No tests are
rerun merely to back up unchanged historical worktrees. The separately reviewed current App
wiring's actual checks and retained failures are in [the H11 review](2026-11-20-replay-kit-tooling.md).

The ignored publication proof records source paths, local commits, exact remote refs and matching
server hashes in .relate/replay-kit-qualification/published-worktree-snapshots.json. All nine
track worktrees are clean after their snapshots. The main commit follows the current dashboard
freshness and staged whitespace checks; its remote hash is verified before reporting completion
of this publication request. The full delivery goal remains active and incomplete.
