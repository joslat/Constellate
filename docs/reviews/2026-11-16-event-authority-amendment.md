# Explicit event authority

Under the user's standing build authority, the coordinator amended the in-process RecordAsync
port to accept EventContext. The ten-operation surface and SceneEvent network body are unchanged.
The original signature could not distinguish recorder assertions from trusted host/composer
effects without ambient state or privilege inferred from payloads. The separate argument binds
registered workspace/session/harness, source owner, normalized observation basis and capabilities.

Scope is checked before deduplication. A persists owner provenance, forbids receipt access by a
different owner and preserves raw-only disposition on retries. Composer-origin words are recorded
separately from recorder words. Replay remains an empty-store factory mode. The Ledger defines
these requirements; this contract alone does not implement authentication, persistence or replay.

Independent design reviewer contract_tool_review found a validate-first handoff hazard: unrelated
gate/turn payloads could appear authorized if callers forgot structural recognition. CanProject now
calls the shared structural validator itself, with complete valid test payloads and raw-only cases.
ComposerWords also requires Words. Re-review accepted with no remaining material findings.
Independent correctness reviewer plan_scope_review accepted the amendment and identified live
startup metadata initialization as a separate implementation prerequisite. Factory-only Workspace/
Task/Harness configuration is now documented; it grants no rule or approval path.

Ran: dotnet test tests/Constellate.Contracts.Tests/Constellate.Contracts.Tests.csproj -c Release.
Output: Passed! Failed:0, Passed:65, Skipped:0, Total:65. An earlier eight-case run passed62.
Ran: dotnet build Constellate.slnx -c Release --no-restore before the three review regression cases.
Output: Build succeeded, 0 warnings, 0 errors. git diff --check returned exit0.
Not run: real source authentication/ownership persistence, runtime projection or replay; those
belong to A/B implementation and remain required. Reviewers inspected source/docs only.

## Original candidate versus resulting revision

While implementing immutable assumption confirmation, A needed to preserve the original candidate
identity separately from its fresh approved result in the canonical replay event. Added optional
Candidate {id} to InputAnswered approval. Omission still means Revision.id, so no authored fixture
event changes. Both independent reviewers accepted the minimal shape; the correctness reviewer
requested the matching payload-table entry, now corrected. The original candidate binds expected
head and approval retry; a new result retains its proposer/evidence without rewriting old words.

Ran: dotnet test tests/Constellate.Contracts.Tests/Constellate.Contracts.Tests.csproj -c Release.
Output: Failed:0, Passed:68, Skipped:0. The first run caught a test-source raw-string compilation
error; the test was corrected to use structured serialization and rerun successfully. This proves
strict candidate shape validation, not yet runtime approval replay, which remains A acceptance.
