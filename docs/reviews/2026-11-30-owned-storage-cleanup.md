# Owned storage cleanup — 30 November 2026

Owner direction: prioritize cleanup before another large build/qualification; remove only inactive rebuildable outputs and verified duplicates, preserve source/unique recordings/failure evidence/current installation, and retire obsolete worktrees through Git.

The recorded snapshot at09:20:46UTC has43.55GiB free onC and16.93GiB onD. Initial approximate readings were5.94/4.48GiB. Other project owners cleaned concurrently; these aggregate free-space gains are not attributed solely to this task.

This Constellate pass removed2,723,778,322logical bytes (2.54GiB), separately from those aggregate measurements:

- Two old copied native-runtime trees under the original repository's allowance and memory qualification areas:1,940,644,854bytes. Individual hashes were recorded; source, managed assemblies, reports and stores remain.
- One redundant relocated replay kit:719,417,856bytes. All642payloads in both copies and the original manifest were rehashed and matched before removing only the relocated copy. The full original kit remains.
- Fifteen inactive bin trees under D:/cq/c16/c and D:/cq/ri1/c:63,715,612bytes. Own modules, reports, generated source/metadata and controlled screenshots were preserved and checked before removal.
- D:/cq/c13/p and D:/cq/c13/q were clean, had no untracked/ignored changes and were merged into the coordinator. Git retired both worktrees without force; branches and commits remain. Worktrees containing unique ignored evidence or unmerged source remain.

Exact before/after physical-space readings and file manifests are retained privately at D:/cq/as1/e/cleanup-20261130/SUMMARY.json and its linked plan/results. Duplicate-kit deletion overlapped other cleanup, so its larger observed free-space delta was not claimed as this task's own reclaimed bytes. Broad scans were stopped to reduce contention; this is a bounded cleanup, not a complete inventory of either drive.

All four current Release-module hashes still match release-binding.json. The original failed qualification.json still has SHA2560901DFE90D44542C989C88254C96A36FFBC7889C9F82E83D35FD72907F58EB05. Original failed runs, unique native recordings, real stores, uncommitted source, the current working installation, required shared dependencies/models and filesystem-link test fixtures remain protected. Other project owners manage their installations and model lifetimes; this task did not delete across those active ownership boundaries.

No build, test, qualification, model or native UI run was started for cleanup. Only source/status/hash/storage checks and tracker regeneration ran. No new qualification.json is claimed. The complete native/human workflow and release gates remain open;76/91 and H15six/eight are unchanged.

The standing execution rules now require cleanup first and a per-run peak-space estimate plus operating margin before each large run. A future full qualification should provision roughly12GiB of extra scratch plus margin, based on prior7.8GBgenerated outputs and multiple719MBkit copies, and recheck immediately before starting. Retain one necessary working installation and discard disposable outputs after completed runs; account for hard links when estimating recoverable space.
