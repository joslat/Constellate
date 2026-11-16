# Explicit host for source recovery

Status: four fixture paths accepted by both independent reviews, committed585272b and mergedcad93a1.
App integration follows; no actual model source is available.

Keep the existing SourceRecoveryExperiment.RunAsync API. A compatible overload takes required
dotnetPath after ownedWorkDirectory. Both enter one recovery core. Explicit real absolute host
validation runs before directory creation and at every build/control/interrupt/resume launch;
invalid explicit selection never falls back to DOTNET_HOST_PATH/PATH. Production changes no
process-wide environment. This validates the launch path, not binary authenticity or a sandbox.

Owner reproduces8 behavior failures plus an owned-junction failure before the fix. Two initial
Windows file-symlink privilege failures are setup failures, excluded from product regression evidence.
Final focused11/0/0 and full fixture48/0/0 pass, exit0 (13/84seconds); original21506 terminates.
The poison-environment test runs in a nonparallel collection and restores values in finally.
Workers assert actual ProcessPath; exact source/identity, exporter prerequisites and timeout
cleanup remain covered. Junction and target are owned temporary paths; link cleanup is nonrecursive.

```powershell
dotnet test fixture/CheckpointLab/Tests/CheckpointLab.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~ExplicitDotnetHost|FullyQualifiedName~WorkerDeadlineKillsItsOwnedProcess" --logger "console;verbosity=minimal"
dotnet test fixture/CheckpointLab/Tests/CheckpointLab.Tests.csproj -c Release --no-restore
```

Correctness contract_tool_review independently passes the focused11/0/0 with --no-build, exit0,
13seconds; original46584 terminates. Design lifecycle_design_review inspects source/docs/tests
and whitespace only. Both close with no material findings in ObservedSourceBuild.cs,
SourceRecoveryExperiment.cs, Tests/SourceRecoveryTests.cs and LiveSourceRecovery.md. Worktree
and scope/whitespace guards pass. No reviewer model-source/SDK/auth/model/UI/reference action runs.

Root adds the two coordinated App project references to Checks and CheckpointLab. The App builds
with0 warnings/errors in7.88seconds. The inspection/check stage will review this wiring with its
implementation. Unix execution, Windows final-file-symlink coverage and actual model-source App
checks remain unrun. The model quota limitation is unchanged.
