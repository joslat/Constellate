# Recovery against actual observed source: candidate review

E's runner is reviewed and integrated. The initial four new files plus a shared pure evaluator and
canonical callsite provide an exact-source compiler, recovery experiment, controlled requirements
and live file interface. It has not run against a model or been accepted as whole E completion.

The runner compiles independently observed source bytes without rewriting them or substituting
canonical R1/R2 code. It runs the actual exporter, interrupts a distinct importer process at row17,
resumes in another process and independently measures durable output. It binds source/snapshot/
support/worker hashes around build/execution and returns no measurement after build, changed-source,
timeout or cancellation errors. It emits no FileWritten and writes no ledger.

Measurements retain an immutable compiled-source snapshot path with the exact original artifact
ID/full digest. CheckRecorder explicitly permits this path difference and rehashes the snapshot
before recording against an independently registered artifact. This supports delayed retries after
the live path changes; original source files are also checked throughout the experiment.

## Initial review evidence (findings resolved below)

Author evidence before final fixes:25 fixture tests (10 existing,15 new) and31 Checks tests pass.
Controlled bytes cover R1loss23/missing17 versus atomic24, byte preservation, real processes,
changed bytes, build/signature/fault-callback failures, environment/build isolation, bounded outputs,
timeout and cancellation. These are controlled sources, not a claim of model authorship. Unix
owner-only permissions are source implemented but await non-Windows execution.

Independent correctness review found one required build-isolation defect: disabling Directory.Build
imports does not disable ancestor Directory.Packages.props, which NuGet.props imports separately.
That ancestor can inject Compile items or targets, invalidating the exact-source build. The owner
is adding an early ImportDirectoryPackagesProps=false and a poisoned-parent regression. Final
re-review/tests remain pending. Independent design review is also in progress. No actual SDK,
model, UI, live file provenance or host receipt integration ran for this candidate.

## Final accepted integration

The owner reproduced the inherited-package-import finding with a failing poisoned-parent case,
then blocked it before SDK evaluation with command-line ImportDirectoryPackagesProps=false. The
case passed after the repair. Independent design review also required one shared pure verdict rule;
RecoveryOutput now supplies cursor/count/missing/duplicate/payload/pass and invalid-state handling
to both runners, without merging orchestration or introducing a new service/interface.

Correctness reviewer contract_tool_review and design reviewer lifecycle_design_review closed both
findings and accepted the final six-path scope. A new actual-process corrupt-data case writes24
rows and claims success in stdout but has missing2, duplicate1 and corrupt3; the shared verdict fails.
Final author tests:26 fixture (10 unchanged canonical,16 new) and31 Checks pass,0 failures/skips.
Commit6513cee is integrated in684a1c4. Root `dotnet test Constellate.slnx -c Release --no-restore`
exits0 with541 passed,0 failed,0 skipped, including the complete26-test fixture suite.

Not run: actual model-produced source, new runner through live host receipts, or post-integration
macOS/Linux CI (including Unix owner-only branch). No actual SDK, model, UI or live authorship is
claimed by this controlled compiler/runner acceptance.

Subsequent CI43835028862 at70d6dee passes580 tests on each of Windows/macOS/Linux on the first
attempt, including all26 fixture cases. This exercises the Unix owner-only branch and isolated
generated builds on non-Windows systems. Actual model-produced source/live receipts remain unrun.
