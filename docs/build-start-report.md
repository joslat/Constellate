# Build-start report

15 November 2026 · Windows x64. Five requested jobs completed to the draft-contract boundary.
No track has started. Contracts and their OPEN choices await the user's approval, as requested.

## Done

- Verified Relate 1.0.1's Windows binary against SHA256SUMS from the [same release](https://github.com/relatedb/relate/releases/tag/v1.0.1) before executing it. SHA-256: `08F3E1BA00737C4600B73605AD8FA576B5EEE7706BB03DD33E05D9276836AE4A`.
- Created [Constellate.slnx](../Constellate.slnx): ten source projects and ten matching test projects for Contracts, Store.Relate, Mind, Mind.Host, Recorder.Ahp, Recorder.Hooks, Checks, Budget, Memory and App. Each test project has one passing assembly-load test.
- Added [Directory.Build.props](../Directory.Build.props): net10.0, nullable, implicit usings and warnings as errors, including tests. [global.json](../global.json) pins 10.0.400 with latestPatch roll-forward; this machine selected SDK 10.0.403 and runtime 10.0.14.
- Added [CI](../.github/workflows/ci.yml) for restore/build/test on Windows, macOS and Linux, using the documented [setup-dotnet v4](https://github.com/actions/setup-dotnet/blob/v4/README.md) and [checkout v4](https://github.com/actions/checkout/blob/v4/README.md) inputs. Remote CI has not run.
- Created fixture/CheckpointLab, demo, tools/relate and docs/tracks. App and Mind.Host are library skeletons: no desktop window, server, importer or other track implementation was added.
- Wrote draft [SceneEvent.cs](../src/Constellate.Contracts/SceneEvent.cs), [Ledger.md](../src/Constellate.Contracts/Ledger.md), [schema.cypher](../src/Constellate.Contracts/schema.cypher), [IMindStore.cs](../src/Constellate.Contracts/IMindStore.cs) and [Tools.md](../src/Constellate.Contracts/Tools.md). The event envelope/kinds and six store signatures follow the design; undefined choices remain OPEN.
- Copied [demo/seed.cypher](../demo/seed.cypher) byte for byte from the repository lab. Wrote [checkpoint-story.events.jsonl](../demo/checkpoint-story.events.jsonl): 21 authored SceneEvents, all 23 seed identities, only seed timestamp anchors, every How marked Inferred. This is design data, not a real recording.
- Added the skipped [replay acceptance test](../tests/Constellate.Store.Relate.Tests/CheckpointStoryTests.cs), specifying full graph equality with the seed (23 domain nodes, 32 edges, all properties/delivery dates), stale holders, provenance and received-revision query parity. Its sole unwired seam creates track A's real IMindStore fixture. Replay has not been proved today.
- Wrote [A-store](tracks/A-store.md), [B-mind-host](tracks/B-mind-host.md), [D-app](tracks/D-app.md) and [E-fixture-and-checks](tracks/E-fixture-and-checks.md), each with ownership, contracts, the build-plan acceptance condition, tests, exclusions and reference reading.
- Added [reuse disclosure](reuse.md) and local lab ignores for the executable, checksums and databases. README.md and the existing root Apache-2.0 LICENSE are unchanged. No commit, push, PR, worktree or external message was made.

## Ran

Every command and its full printed output, including initial sandbox failures and successful
normal-user retries, is in [build-start-command-output.md](build-start-command-output.md).

| Command / check | Observed result |
|---|---|
| Download binary and SHA256SUMS; Get-FileHash; relate.exe --version | SHA-256 matched; Relate v1.0.1 |
| cmd /c \".\\relate.exe query -d .\\db < seed.cypher\" | exit 0; timing output in full command log |
| Hidden relate serve children on ports 17688 / 17689 | both reported Bolt listening on 127.0.0.1; both stopped |
| dotnet run -c Release --project BoltFromDotNet -p:DriverVersion=6.3.0 -- bolt://127.0.0.1:17688 constellate lab-only stale.cypher | all six numbered checks; rollback 0, uniqueness enforced, concurrent writes n = 2; 0.66 ms per small read in this run |
| dotnet run -c Release --project AgentMemoryOnRelate -- bolt://127.0.0.1:17689 constellate lab-only | 13 step(s) passed, 0 failed |
| dotnet restore Constellate.slnx | 20 projects restored; subsequent restore updated replay-test dependency |
| dotnet build Constellate.slnx -c Release --no-restore | final build: 0 warnings, 0 errors |
| dotnet test Constellate.slnx -c Release --no-build | final run: 10 passed, 0 failed, 1 skipped; one pass in each test project |
| dotnet run -c Release --project artifacts/contract-audit/ContractAudit.csproj | exact seed copy; 21 typed ordered SceneEvents; seed timestamp anchors; all 23 identities, no extra id/key |
| Inventory, project-reference, whitespace, Git diff and ignore checks | 10 source / 10 test projects; no external project paths; no trailing whitespace; LICENSE unchanged; local artifacts ignored |

The initial curl downloads could not acquire Windows TLS credentials in the sandbox; the initial
driver command could not read NuGet.Config there. Identical normal-user retries passed. No
compatibility test failed or had its source changed. Final Git inspection warned that the sandbox
could not read the global ignore file; repository ignore checks succeeded.

The two Windows checks clear the designed Bolt route. AgentMemory used the lab's local hash
embeddings: this proves the exercised storage/search path, not model recall quality.

## Not run

- Real IMindStore replay: track A does not exist. The acceptance test is intentionally skipped and its real-store fixture seam remains unwired.
- schema.cypher: a draft awaiting approval, including schema-version identity and its relation to the 23-node count. Preflight used only the existing lab seed.
- Remote GitHub Actions, macOS and Linux: only this Windows machine was available. CI is configured, not claimed green.
- Importer R1/R2 recovery tests, scripted host loop, live harness recording, app launch/visual acceptance, .mind/ export and hook-helper compatibility: no track starts before approval.
- AgentMemory extraction with a model, the C-library fallback and other build-plan spikes: no model was needed, both required checks passed, and other spikes were outside today's jobs.
- No reference-project build, test, executable or Git mutation. The older demo kit was not run.

## Taken

None from a reference project; none proposed for import. The sole copied file was this repository's
lab seed to demo/seed.cypher, explicitly requested. Read-only patterns and licence/status are in
[reuse.md](reuse.md). references.local.md was present and used; it remains ignored.

## Open

All 27 OPEN entries from the contracts are questions below. Candidate shapes are proposals,
not settled decisions. The principal gaps are event payload/raw-event persistence, the unnamed
schema-version node, and reads absent from the six-operation store interface.

1. Should HarnessId be this closed enum or a string identifier that permits future harnesses? ([SceneEvent.cs](../src/Constellate.Contracts/SceneEvent.cs))
2. Do you approve PascalCase JSON fields and string enum names, and how should this format be versioned? ([SceneEvent.cs](../src/Constellate.Contracts/SceneEvent.cs))
3. Who assigns workspace-wide Seq values, and what happens on duplicate, conflicting or late events? ([SceneEvent.cs](../src/Constellate.Contracts/SceneEvent.cs))
4. Do you approve the seed-to-payload mapping in Ledger.md, including workspace bootstrap and composer-only approval? ([SceneEvent.cs](../src/Constellate.Contracts/SceneEvent.cs))
5. What are the payloads and validation rules for the remaining SceneKind values outside this story? ([SceneEvent.cs](../src/Constellate.Contracts/SceneEvent.cs))
6. Do you approve the minimal reference/result shapes, including workspace binding and check-only EvidenceRef? ([IMindStore.cs](../src/Constellate.Contracts/IMindStore.cs))
7. TraceAsync returns one Provenance although the query can return several paths; should it return a collection? ([IMindStore.cs](../src/Constellate.Contracts/IMindStore.cs))
8. How do list_decisions, read_evidence and the received-revision query read through this six-operation interface? ([IMindStore.cs](../src/Constellate.Contracts/IMindStore.cs))
9. What typed errors and cancellation/commit guarantees should the six operations expose? ([IMindStore.cs](../src/Constellate.Contracts/IMindStore.cs))
10. How should approval handle a changed head, a repeated approval, or words not authored by the user? ([IMindStore.cs](../src/Constellate.Contracts/IMindStore.cs))
11. Which label, identity key and version property should identify the schema-version node? ([schema.cypher](../src/Constellate.Contracts/schema.cypher))
12. Should schema v1 also constrain Workspace, Task, Harness, Artifact, Check and Interaction ids? ([Ledger.md](../src/Constellate.Contracts/Ledger.md))
13. Is Decision.key unique across the working store, or only inside its workspace when minds are overlaid? ([Ledger.md](../src/Constellate.Contracts/Ledger.md))
14. What state string should an assumption head have before it becomes superseded, and is an existing empty Decision an empty key? ([Ledger.md](../src/Constellate.Contracts/Ledger.md))
15. Do you approve the inferred timing anchors for file versions and the proposal, or can you supply their actual times and proposal text? ([Ledger.md](../src/Constellate.Contracts/Ledger.md))
16. How will the host distinguish trusted fixture/bootstrap/composer events from external POST /events requests? ([Ledger.md](../src/Constellate.Contracts/Ledger.md))
17. Does the 23-node acceptance count exclude the schema-version metadata node, as this draft test does? ([Ledger.md](../src/Constellate.Contracts/Ledger.md))
18. Where are raw SceneEvents and their workspace sequences persisted so replay remains lossless without adding unapproved ledger labels? ([Ledger.md](../src/Constellate.Contracts/Ledger.md))
19. What are the exact wire fields, validation limits, error codes and MCP/HTTP status mappings for these six operations? ([Tools.md](../src/Constellate.Contracts/Tools.md))
20. How are workspace/session identity and local access bound to a request without trusting caller-supplied approval claims? ([Tools.md](../src/Constellate.Contracts/Tools.md))
21. Which keys are in scope for a task, and what one-line summary may list_decisions return without rewriting a rule? ([Tools.md](../src/Constellate.Contracts/Tools.md))
22. What does read_evidence return for multiple checks or artifacts, missing observations, and an unknown id? ([Tools.md](../src/Constellate.Contracts/Tools.md))
23. What are the receipt fields and retry/idempotency rules for POST /checks and POST /events, including a lost reply after commit? ([Tools.md](../src/Constellate.Contracts/Tools.md))
24. How are packet ids and delivery times assigned, and when is a read delivery considered committed relative to tool return? ([Tools.md](../src/Constellate.Contracts/Tools.md))
25. Can evidence be empty or refer to anything besides a Check, and what is the response state for the new-key assumption case? ([Tools.md](../src/Constellate.Contracts/Tools.md))
26. What happens when approval commits to the working store but writing the separate .mind/ store fails? ([Tools.md](../src/Constellate.Contracts/Tools.md))
27. Which AM-CODING/1 response and job-receipt fields must the helper receive, and does compatibility require write_status beyond the three planned calls? ([Tools.md](../src/Constellate.Contracts/Tools.md))

The root LICENSE exists, so there is no missing-licence question. The task stops here for contract
review; no track starts until the user approves.
