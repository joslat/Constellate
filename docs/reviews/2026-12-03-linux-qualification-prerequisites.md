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

The complete `d0bdec3` repeat started after the Windows tests exited.
It passed the Git and Fontconfig preflight and verified pinned Relate.
The run and native volume identities are recorded in
`.relate/unix-launch-modes-20261203/linux-qualification/run.json`.
The existing exact Windows package remains the participant rehearsal build.
Full portable qualification needs the Linux test and relocated-kit results,
the remaining Windows confinement checks and a native macOS runner.
