# Progress dependencies and phase clarity

Status: correctness and design final rechecks CLOSED with no remaining material findings.

The user asked why tracks were not completed alphabetically and requested a graph, task
predecessors and explicit reasons for uncertain/blocked work. The build plan explicitly permits
A/B/D/E in parallel; letters are ownership boundaries. Delivery phases remain sequential.

## Scope and decisions

- Offline phase chain and one selected task's direct predecessor/successor graph.
- Separate technical predecessors, required phase gate and external blocker/unblock/evidence.
- 68milestones: A7/A9 memory/snapshot, D5/D10 backend/UI, D8/D11 search/Presence, explicit H9
  backend acceptance. No new product scope or moved date. D5 is verified component scope,
  not whole backend acceptance. H9 is the sole active implementation package.
- C7 retains actual HTTP402/QuotaExceeded evidence; controlled tests do not qualify model source.
  C4 is a deferred/superseded uncertain external route, never an SDK critical-path predecessor.
- B8/E6 are planned same-run acceptance outcomes, not concurrently active implementation work.
- New delivery/dependency document is included in the freshness fingerprint.

## Findings and fixes

| Finding | Disposition |
|---|---|
| Null/scalar predecessor or string evidence input passed generator but crashed page array methods | Strict actual-array/string-item checks for task/gate predecessors and blocker evidence |
| Cut gates could bypass required earlier phases or appear as ordinary waiting work | Only optional additions may be cut; recorded reason/evidence and accepted predecessors required; recursive page eligibility and explicit cut label |
| Literal question marks replaced graph direction/separators during text transport | Direction uses HTML entities; separators and policy labels use ASCII |
| Active E6/B8 looked eligible while actual prerequisites remained unavailable | Planned acceptance cohort; H9 separately owns current repair/integration |
| New governing dependency document missing from source fingerprint | Included in sourcePaths |

Root runs Update-Progress.ps1 -Stamp and -Check plus git diff --check successfully:
68milestones and1257 recorded passing tests. Actual validation helpers reject synthetic null/
scalar/string arrays, unknown/self/duplicate/cyclic task edges, required-gate cuts and premature
optional cuts; a synthetic optional cut with an accepted predecessor is accepted. No product
state is changed by synthetic cases.

A standard-input NodeVM smoke (`node -`) checks actual generated script syntax/runtime,
C7 reason/unblock, A6 predecessors, deferred C4, task navigation,68-task/1257-test totals,
escaped malicious blocker text, directional graph entities and both required/premature cut
rejection versus valid optional-cut rendering. It passes. This is a DOM simulation, not browser
or visual inspection. No C#suite repeat, browser/computer use, native UI, model/auth or reference
execution is added for the dashboard change. Integrated C#1257/replay evidence is separately
recorded in the platform scheduling report.


Correctness independently checks14 actual-AST validation cases and a NodeVM generated-output
smoke: rendered-template equality, script/runtime,68tasks/H9-only-active/1257sum, blocker details,
predecessor/navigation/escaping and recursive cut eligibility/labels all pass. Design independently
closes the mapping, phase/cohort semantics and all three required corrections by source/hash review.
Both final whitespace checks pass. Neither reviewer edits files. Correctness could not directly
execute the local unsigned generator under its script policy; no bypass/settings change occurs.
Root's successful Stamp/Check evidence is separate. The repaired backend platform gate stays open.
