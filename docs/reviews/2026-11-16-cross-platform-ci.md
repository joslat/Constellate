# First integrated cross-platform CI

The coordinator pushed the reviewed recorded-loop checkpoint f0a77a9 to the existing private
joslat/Constellate repository. No repository visibility or release setting changed.
[CI run43802058287](https://github.com/joslat/Constellate/actions/runs/43802058287) acquired the
pinned Relate binary, restored, built and ran dotnet test Constellate.slnx -c Release --no-build.

| Platform | Build | Tests |
|---|---|---|
| windows-latest | Passed | Passed |
| ubuntu-latest | Passed | Passed |
| macos-latest (arm64) | Passed | Failed:10 AHP transport cases and1 helper capture case |

macOS used the verified darwin-arm64 Relate binary; Store31, Host52 and App28 passed there.
The AHP test's long random named-pipe basename combined with macOS's long temporary directory
exceeded its104-character Unix-domain socket path limit before transport startup. This is a
test-transport portability defect; the tests must use a bounded name/path rather than skip.
The unchanged packaged helper's synthetic paired remember did not produce the expected queued
notice on macOS. The exact cause is under investigation; no unsupported production conclusion
is drawn from that assertion alone. Both findings are assigned to C in its owned worktree.

The native desktop was not opened by CI; headless renders and real-store lifetime tests ran.
This is build/test evidence, not a packaged GUI or clean-machine user acceptance. Later bridge,
owned-session and Timeline/Memory increments are outside this SHA. Fixes require a new CI run;
macOS acceptance remains open until that run passes.

## Reviewed repair rerun

[Run43802937321](https://github.com/joslat/Constellate/actions/runs/43802937321) on489e502 passed
build and tests on all three runners. This closes the two macOS test-environment findings and
includes the reviewed B bridge and C owned-session tests. Root's same-SHA Windows command
dotnet test Constellate.slnx -c Release also exited0:281 passed,0 failed/skipped (Host66, AHP53,
other counts unchanged). F still had its scaffold test at this SHA. Later F diagnostic and D
Timeline/Memory work require their own integration/rerun; no native GUI was opened by CI.
