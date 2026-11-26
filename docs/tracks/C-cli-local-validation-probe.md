# C9: bounded local validation and cleanup observation

26 November 2026. Selected after the completed nine-case diagnostic.
This is diagnosis, not a product fix or acceptance pass. Both current failures and every
original result remain immutable. Follow execution-rules.md and the current qualification review.

## Evidence and question

Original clean b8b8ace:3,052executed,3,044passed,8Hooks failures.
The subsequent source-reviewed diagnostic ran nine rows once:3passed,6failed. All nine
Facts/owned-run links,60source/48module pins, result identities and SourceId/receipt correlations
are independently verified. Both artifact reviews accept the evidence only. Root additionally
copied and rehashed653files from nine known private runs and two composition areas.

Four failed System-clock direct cases have12.1–18.4seconds summed callback time, versus
0.15–0.31seconds across all locally observed sink-task completion spans. The spans include
possible scheduling delay and are not server ACK timings. Most recorded callback time lies
outside their scope. Source shows repeated full-journal validation. It is a candidate, not a
measured cause. The precise bounded cleanup wait/capture status was not retained.

Measure those two concrete unknowns in one fresh controlled System-clock writer.

## Bounded implementation

Track C retains C:\cq\c14\d as its sole active source worktree. Do not write old L, immutable
C14v, either sealed archive area, or the nine-case source/module/runtime copies.
Root owns documentation, admission and integration.

Use optional, internal, per-run observations only. No public CLI/MCP/contract/schema changes.
Keep the production default disabled. Prefer the existing internal construction seams:
ClaudeCodingRun -> CliEventRecorder -> CliOutboxJournal, and OwnedStandardCliRun.

1. Aggregate existing RequireUnchangedCoreAsync calls: entered/completed/failed counts and
   monotonic elapsed total/max, with explicit unavailable timing coverage. Measure the original
   method body, including its awaits; label durations inclusive and scope them to this run.
   Do not trace file contents, individual paths, credentials, user words or source text.
2. Retain one immutable observation at the existing bounded cleanup point: fixed wait phase
   and success/timeout/failure category, original stdout/stderr task statuses and nullable bool
   results (read Result only after IsCompletedSuccessfully), original exit/start task status,
   existing capture-failure/stop-uncertain flags. This must distinguish a timed wait from a
   completed-false capture without inferring either from duration. If clocks are included,
   use monotonic local clocks and label the observation boundary.
3. The writer fixture may configure those internal observers and report their safe snapshot
   after its original Execute result, before its unchanged assertions. Buffer only bounded
   in-memory data while the operation runs. No observer I/O or additional awaits/tasks in the
   ledger/producer path. Keep any private run pointer in the existing private descriptor.
4. Missing, throwing or unavailable observers/clocks must not change operational outcomes,
   exceptions, owner settlement, guard execution or source capture. Do not mutate earlier
   observations after disposal. Default callers see existing behavior and public facts.

Expected production delta is confined to the four existing Hooks construction/owner/journal
files. Test delta is the existing writer/helper plus at most one focused regression test file.
Do not introduce a telemetry framework, service, dependency, global observer or background sender.

## Invariants and checks

Keep every existing whole-journal call and per-file ACL/path/reparse/hash/size/owner check.
Do not change serialization, canonical identities, receipts, journal files or recovery.
Keep all original tasks, cancellation/join behavior and exact10s/10s/1s cleanup observations,
event defaults and writer test budgets. Never promote a late-settled uncertain process result.
Do not start source capture from an unconfirmed generation.

Add three meaningful checks, using existing native/unit fixtures:
- A throwing journal observer cannot approve a tampered journal or change intact validation.
- A deliberately held original consumer yields the existing bounded uncertain result and a
  truthful pending/timeout observation; after release, originals join while the earlier result
  and observation remain unchanged, including when the diagnostic observer throws.

- Cleanup observation delivery occurs only after the operational result is frozen. An observer
  that changes a consumer flag and throws cannot change an already-completed native result.
  Capture the immutable snapshot at the original boundary; deliver it after result construction.

These are protection/ownership checks, not new performance thresholds. The controlled writer
still uses the actual owned helper and real Host/Relate; no actual model/harness or UI starts.

## Admission and next action

Preserve the actual diff, source and compiled module copies. Prepare a new guarded build runner
with actual C14d working-directory/Git-root/absolute-project prestart checks. Root reviews/admit
the runner before execution. Both independent actual-source reviews precede test admission.

Run one focused invocation containing the writer plus the three new checks (four rows expected),
with the copied four-thread profile and unchanged deadlines. Preserve any failure. No unchanged
nine-row/full retry follows. Aggregates can include lifecycle work and nested inclusive intervals;
do not add overlapping durations or call post-observation status a simultaneous atomic snapshot.

Only measured stage evidence can justify the next bounded repair. If validation does not explain
the gap, select the next specific local publication/admission phase. No guard removal, timeout
increase, source-result promotion, platform/human/D9/release acceptance follows from this probe.
