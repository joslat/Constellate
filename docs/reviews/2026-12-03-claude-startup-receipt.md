# Claude startup receipt recovery

3 December 2026. Recorder fix `36f673f`.

Claude startup marked the protocol initialized before the recorder acknowledged
the frame. When that callback timed out or threw, flushing could recover the
raw receipt, but the protocol then rejected the same startup frame. Both
failure paths reproduced on the previous Windows binary.

Startup now validates the frame identity and reported settings before sending
the single raw observation. It commits the session, event ID, initialization
and model after that receipt succeeds. A recovered receipt leaves the original
callback unconfirmed with no duration. Reentry leaves the failure sticky and
the protocol incomplete. Independent correctness and design reviews accepted
the bounded change.

## Original candidate results

Native Windows at `3f0c1a5`, pinned Relate 1.0.1, with provider credentials
removed from the test process. The runner used `dotnet test` in Release for
each changed suite and retained the individual TRX files.

| Suite | Passed | Failed |
|---|---:|---:|
| CheckpointLab | 70 | 0 |
| Contracts | 423 | 0 |
| Mind Host | 468 | 0 |
| Hooks | 871 | 23 |

All rows executed. The original Hooks result included two recorder failures,
two composition fixtures that failed before starting, and 19 symlink fixture
failures, including two masked by cleanup or an assertion. The Windows account
denied both file and directory symbolic-link creation. The paired controlled
Git initialization probe reproduced `Filename too long` at a 231-character
workspace path. A 197-character path initialized successfully. Staging all 133
runtime files byte-for-byte under a shorter path cleared both composition
failures. The unchanged recorder still failed both receipt cases under that
same shorter checkout.

## Paired recorder verification

The Release build had zero warnings and errors. The two `dotnet vstest`
reproduction stages used the same strengthened test DLL, the same Relate
binary and 132 identical runtime files. Only the Hooks DLL differed.

| Test run | Passed | Failed | TRX SHA-256 |
|---|---:|---:|---|
| Previous Hooks DLL, receipt theory | 0 | 2 | `2F7FB53F374A012645D8B8C9ABE3010C54778062337471C402222D4ABD85DE8D` |
| Fixed Hooks DLL, same theory | 2 | 0 | `356D1FC59617E0BE6320B7F517014A50B8F8F374E767D6B25FE8C5FB360DE323` |
| Fixed Hooks DLL, five affected classes | 120 | 0 | `67DB894E5F5E8DF12E5FAEFEDB7F8EED92EC578047B178646EC8DEA9CEE8B255` |

The affected filter covers `ClaudeFrameReceiptLatencyTests`, `ClaudeCaptureTests`,
`ClaudeCodingAdvisoryTests`, `StandardCliProtocolTests` and
`ClaudeSourceQualificationTests`. The strengthened receipt theory uses a
startup UUID and a reported `sonnet` model. It checks that the original raw
frame keeps the model, that the session remains unreported through the failed
receipt and flush, and that exact reentry adds no timing sample.

The complete `dotnet vstest` run on the fixed short-path runtime executed all
894 tests. It passed 875 and failed 19. The failure-name comparison against the
original run removed the two receipt and two Git composition failures, and
added no failures. Seventeen remaining cases report denied Windows symlink
privilege directly. Two others fail in the reparse fixture's cleanup or
later assertion. The fixed runtime and pinned Relate hashes stayed stable.
The full TRX SHA-256 is
`1A80DE643DBF01B0B9F69E77B737348FED318040B1AA23C57E59094AB4472F3D`.
Full Hooks and native confinement remain open on this account.

## Windows rehearsal kit

`Build-ReplayKit.ps1 -RuntimeIdentifier win-x64` published 669 files from clean
`36f673f`. The relocated kit passed both keyless replays, restoring 24 rows
and the exact approved words from 21 authored and 22 recorded events. The
Relate and Copilot notice verifiers passed 5 and 18 checks. Both headless
startup passes retained one workspace identity and recorded zero model calls.

The packaged Relate CLI returned the same single proof row from the retained
recorded `.rl` snapshot with an unchanged snapshot hash. The keyless replays
also verified that the kit inventory stayed intact.
The kit manifest has SHA-256
`5F529872C56D55C342CA5CB6EBF01F76CD6DDD0E11E630CA59223207C1A022E1`.
The [rehearsal command](../tracks/H-demo-and-submission.md#3-december-morning-rehearsal)
opens this kit for an owned run. The actual composer approval and fresh
H10 recording still depend on their human and freeze gates.

Raw receipts and runnable commands are retained under
`.relate/changed-backend-suites-20261203`, `.relate/hooks-short-path-20261203`
and `.relate/hooks-startup-ack-20261203`. No external model calls or native
desktop interactions ran for this repair. The existing D9 history viewer keeps
its reviewed App and recording. Native platform and frozen release acceptance
remain open.
