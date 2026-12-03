# Native Linux qualification prerequisites

On 3 December, the clean `48220c1` Linux x64 solution finished on
Ubuntu 24.04.5 with SDK 10.0.403 and pinned Relate 1.0.1. It ran 3,812
tests across eleven suites. 3,468 passed and 344 failed, with zero
unexecuted, aborted or error results. The runner returned 1 at the test
stage, before the kit was built. The full TRX set and original stage
receipts are in `.relate/freeze-polished-20261203/linux-prep/native-receipts`.

| Failed scope | Observation |
|---|---|
| App, 215 cases | The tests reported a Skia initialization exception with `libfontconfig.so.1` missing. Native `ldd` independently reported the same absent library. |
| App, three hand-over cases | The original recipient tests stopped at Preparing. The sealed configuration reader checks Unix permissions, but the launch writer initially used the process default. |
| Recorder Hooks, 104 cases | 75 traces explicitly reach the permission refusal in the seal. The other failures stay visible in the original test report pending the repeat. |
| Mind Host, seven cases, and Store, 15 cases | The original image's Git 2.43.0 rejected `--no-lazy-fetch` with exit 129. These cases exercise Git observation or artifact proof, which use the protected read. |

The Unix writer now creates the private files with mode `0600`.
Both original file-tool consent cases also assert this on
`settings.json`, `mcp.json` and `connection.json`. On the
`bbb6f9b` correction, all seven affected Linux App tests passed
at normal umask `0022` with Ubuntu Fontconfig 2.15.0-1.1ubuntu2.
The result includes all three originally failed hand-over cases and all
four Memory Navigator graph tests. Skia's installed Linux library
dependencies resolved. The TRX SHA-256 is
`D66E034CF5BFECDA245CB72D5615EB9EE9A774378E5020E42D5DD1306AA0E7E6`
and is retained under `.relate/unix-launch-modes-20261203/linux-focus`.
The Windows App and Recorder projects both built with zero warnings
and errors. The focused tests use controlled input and pinned local Relate.

On Windows, all 22 affected App hand-over cases passed. The Recorder
subset passed 207 of 218. Every one of the 11 failures occurred when
the fixture called `CreateSymbolicLink` and the account lacked the
required privilege. Both runs held their input hashes. Their TRX files
and the combined verification are in
`.relate/unix-launch-modes-20261203/windows-focused`.

Full qualification now checks the guarded Git options before testing and
verifies the Linux loader can find Fontconfig. The existing protection
keeps Git object reads local. The Linux runner uses upstream Git 2.56.1
from the checksum-verified source archive, with the upstream C build
enabled after the first compilation reported missing Cargo. The installed
Git passed the guarded version command under the unprivileged test user.
The image ID is
`sha256:4834b42f5018704a52e9474b314b92c926b83f2399c3248341b5780f2adfdfd1`.
[Upstream Git option](https://git-scm.com/docs/git) ·
[Upstream Git archive checksums](https://www.kernel.org/pub/software/scm/git/sha256sums.asc)

### Result of the `d0bdec3` repeat

The repeat passed the Git and Fontconfig preflight, verified pinned Relate,
restored and built the solution. It exited 1 at the test stage. Eight suites
completed with all tests passing, including Mind Host at 468 of 468. The
eleven TRX files contain 3,488 results, with 3,482 passing and six explicit
failures. That count excludes the Hooks cases left without results when the
test host aborted after five minutes of inactivity. The release kit stage
never started.

| Reported scope | Observation |
|---|---|
| App, 670 of 672 passed | Both allowance-chip cases stopped in live startup preparation. A separate controlled diagnostic recorded `ClientAuthentication IOException` on each keyless launch. The allowance tests now use the existing controlled coding owner and also compare its calls before and after input. Authenticated startup still has its own acceptance check. |
| Hooks, 567 of 570 reported tests passed | Three capacity tests created a lock with mode `0644` at umask `0022`. The owner-private guard refused it. The fixture now uses the existing private file writer. The runner blamed the incomplete `PrivatePublicationFaultCannotChangeFrozenFailureOrSkipOriginalJoins` case. |
| Store, 354 of 355 passed | The Git fixture committed an executable index entry while its working file remained `0644`. A native check reproduced the resulting dirty status with `core.filemode=true`. Setting the user's executable bit cleared that status. The fixture now aligns the working file with its existing committed executable entry. |

The source, runner and receipt identities are recorded in
`.relate/unix-launch-modes-20261203/linux-qualification`. The App diagnostic
is in `linux-app-readiness` beside it. The Git mode witness and follow-up
candidate are in `.relate/portable-fixtures-20261203`. Both reviewers checked
that the two file fixture corrections preserve the original assertions and
use the production guards without changing them.

### Focused fixtures and a reaping Linux runner

The clean `63e2347` follow-up completed three native Linux test groups at
umask `0022`. All seven private lock and capacity cases passed. All 16 Git
artifact proof cases passed, including the Unicode CRLF executable. The
four App cases passed at the two allowance sizes and on header motion and
relationship placement. Their TRX files are in the candidate receipts under
`.relate/portable-fixtures-20261203`. No provider or model ran.

The incomplete bridge case also reproduced in isolation on the original
`d0bdec3` assemblies. The process named by that run's private bridge-start
receipt was a zombie reparented to PID 1. The Docker process had no reaping
init, and the original process exit wait remained pending until the 90-second
outer bound returned 124. With Docker `--init`, the same assemblies and filter
passed in 8.4 seconds. The original join and lifecycle assertions still ran.
The focused TRX SHA-256 is
`B2A81B5BCBEA4FB610346DA7ED1F6DAF4BAA5C96E7942CFD2EB443722BE6F4BD`.
The earlier isolation attempts did not reach this boundary. The test assembly
has its own synthetic CLI entry point, so the focused runner must use VSTest.
Its `DOTNET_HOST_PATH` also needs the physical SDK executable instead of the
PATH symlink, which the checked launch rejects.

The full `63e2347` qualification used Docker `--init` on a fresh native
volume with the same pinned SDK, Git and Fontconfig. All eleven suites
completed. Of 3,813 tests, 3,810 passed and three Hooks cases failed. There
were zero skips or test-host aborts. The App suite passed all 673 tests,
Store passed all 355, and Hooks finished at 891 of 894. The original bridge
case that previously stalled completed. The full run exited 1 at the test
stage, before the integrated kit workflow. The receipts are in
`.relate/portable-fixtures-20261203/with-init-full`.

The tool-recording and root-hook-recording qualifiers both stopped at
`verify-tool-observations` with `invalid-data` after the controlled original
completed. Native archive metadata shows `stdout.jsonl` and `stderr.raw`
created with mode `0644` in both cases. Their journal manifest was `0600`.
The existing private-file guard requires each file to be owner-only.
The third failure is the duplicate-input-field fixture's pipe listener,
which surfaced a Linux `SocketException` during disposal after the rejected
child finished. Source `1b7c4e7` requests `0600` when creating raw capture
streams on Unix. The controlled fixture accepts its expected listener abort
and joins the original child and run even if the connection task faults.
The existing bounded-capture test now checks both files with the private
file guard.

All 30 Windows follow-up cases passed, including both controlled recording
qualifiers, the full file-correlation matrix and all four bounded captures.
The Windows TRX SHA-256 is
`F08BFD5846CD8D01CF5601804E875B42B9A4D27FD5BE54230440CC4CAB0C73AA`.
The clean Linux `1b7c4e7` repeat passed the same 30 cases under Docker
`--init` at umask `0022`. Its TRX SHA-256 is
`D6770500A524B9F9D379968ED9C0B72DEBB6F09D25560CC0E151D98CB4ED7FCA`.
Both controlled qualifiers created both raw files with mode `0600`.
The original process advanced to full qualification after the focused pass.
The focused results and run identity are in
`.relate/portable-fixtures-20261203/recorder-followup`.

### Complete native Linux qualification on `1b7c4e7`

The original command exited 0 on the clean Linux x64 checkout. All 3,813
tests passed across eleven suites, including App 673, Recorder Hooks 894,
and Store 355. The original Hooks tests that failed on `63e2347` all passed
in this full run. Source identity and clean status were checked again at the
end. The summary SHA-256 is
`A8A7FDA4E5C1209CBBF579802E74A855CE7E8DDF3FA23456EED5B1AB7F72F58F`.

```bash
pwsh -NoProfile -File tools/release/Invoke-ReplayKitQualification.ps1 -RunSolutionTests
```

The run passed 13 qualification checks, 115 native helper checks, and all
21 artifact refusal checks. It built a 648-file Linux x64 kit with manifest
SHA-256 `C8863EAFDDCB3DA4D7CF970EF950C29437D978F1107EB447CE02AF06C9804FDF`.
Both keyless replays ran from the relocated copy. Each reached 24 rows with
the exact approval words and expected stale recipients, and the original
Relate child exited. The same manifest passed 18 Copilot and five Relate
notice checks in a separate, read-only native run. The full receipts are in
`.relate/portable-fixtures-20261203/recorder-followup/linux`.
Both independent reviews accepted the native solution, kit and replay evidence.

The [same-source Windows kit](../tracks/H-release-candidate.md#3-december-same-source-windows-rehearsal)
has its own packaging, replay, startup and native workbench evidence. Current
Windows symbolic-link confinement, native macOS, human D9 and the frozen
live workflow remain open. The Linux result is internal qualification
evidence with `ReleaseReady=false`.

### Earlier standalone Linux kit on `63e2347`

The independent Linux x64 package run built and relocated the clean
`63e2347` kit. Both keyless routes, all 23 Copilot and Relate notice checks,
and 21 artifact refusal checks passed. The initial scoped builder invocation
chose a destination outside its required checkout `.relate` directory and
stopped before publish.
The successful repeat built inside `.relate`, then moved the finished copy
outside the checkout for verification.
[Linux x64 kit evidence](2026-12-03-copilot-search-notices.md#linux-x64-executable-and-notice-pins)

The existing exact Windows package remains the participant rehearsal build.
Full portable qualification still needs the remaining Windows confinement
checks and a native macOS runner.
