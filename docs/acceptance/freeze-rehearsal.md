# Windows freeze rehearsal

The polished Windows kit is built from `48220c1`. It passed both keyless
replays, console reopen, and a direct Relate query on a fresh clone. The
read-only viewer verified the original 140-event j11 history at both Windows
sizes, and all 672 packaged Windows App tests passed in one run. The [package
review](../reviews/2026-12-03-workbench-header-and-relationship-labels.md#polished-windows-rehearsal-on-48220c1)
records the package hashes and automated test results.

The operator preflight verified all nine viewer, recording and live-launch
pins. The headless viewer verified the 140-event export with the pending
request at event 95. It reported a disconnected replay with the composer
unavailable. The 121 viewer files and original recording kept their hashes.
The private receipt is `.relate/freeze-polished-20261203/history/operator-preflight.json`
with SHA-256 `EDAB2328FA94207BDBA0AEE507B400D06CC039F23ABF1D4566D68ED9D0289693`.

The 3 December Windows restart check verified the same 140-event export
and all 669 kit manifest entries on the original package. [Restart verification](../reviews/2026-12-03-task-archive-and-restart-recovery.md#restart-recovery)

The later `678e94e` Windows candidate separately passed both relocated
keyless replays and the direct Relate proof. A live owned Claude session
also went from brief to task archive on that source. The participant
and frozen-recording instructions below keep their existing source pins.
[Live and keyless verification](../reviews/2026-12-03-live-session-through-archive.md)

The current `d97c32e` engineering candidate adds reviewed retraction and
the scoped Overseer lookup. Its relocated Windows kit passed both keyless
replays, bounded startup and reopen, the package notices and the direct
Relate proof. Its companion viewer used the exact packaged product
assemblies to load the 140 original j11 events and verify the selected
Timeline positions headlessly. Select the fresh-recording source at the
freeze gate.
[Current candidate preflight](../reviews/2026-12-03-current-freeze-preflight.md)

The participant guide uses the pinned `c434a89` viewer with the original
j11 export. It passed isolated native history checks at 1440×900 and
1100×760 and both headless keyboard routes. The matching kit passed both
replays, no-model startup and reopen, and the direct Relate proof. The
conditional live launch uses different package hashes on this source.
[Participant viewer and live launch pins](../reviews/2026-12-03-corrected-freeze-candidate.md#prepared-participant-launch)

## 1. Observe the five-task walkthrough

Give the participant the [launch command and task list](ui-ux-legend.md).
Use that page before showing the demo sequence or its answers. Record what
they find, where they need help, and their familiarity with the story. After
the participant has reported all five tasks, use physical top-row **Ctrl+3**
from a view without composer focus. Record whether Timeline opens with the
same selection and clock. The saved viewer opens disconnected and keeps
its copy read-only.

Keep the notes with the private acceptance evidence. Record the review date,
window size, display scale, prior exposure to the story, and who timed the
tasks. For each task, measure from when the participant starts
it to when they answer or stop. Write down their answer and any help they
used. If timing was missed, record it as unmeasured.

| Task from the participant legend | What the participant found or did | Completed unaided, needed help, or stopped | Elapsed time and friction |
| --- | --- | --- | --- |
| 1 | | | |
| 2 | | | |
| 3 | | | |
| 4 | | | |
| 5 | | | |

Record the result against the existing [85/100 gate](ui-ux-gate.md) with the
applicable specification rows. The review still tracks the live composer
actions **Give to session** and **Retract**, along with the applicable live
hand-over, account allowance and named-workflow evidence. Use the scope and
dispositions in the [specification review](../reviews/2026-12-03-d9-specification-disposition.md).

## 2. Record the fresh live run after D9 and freeze

Record the selected source and kit hashes at the 4 December gate. The launch
below applies if `48220c1` is the frozen candidate. Use a new run folder and
the verified managed Claude Code 2.1.334 executable. Supply `BITDEER_API_KEY`
through the operator's process environment. The live route starts a real
model only when the operator launches a role in the App.

```powershell
Set-Location C:\git\Constellate
$kit = (Resolve-Path .relate/freeze-polished-20261203/kit).Path
$app = Join-Path $kit 'app/Constellate.App.exe'
$dotnet = 'C:\Program Files\dotnet\dotnet.exe'
$relate = Join-Path $kit 'relate/relate-windows-amd64.exe'
$claude = (Resolve-Path .relate/morning-demo-20261203/claude-2.1.334/claude.exe).Path
$pins = [ordered]@{
    (Join-Path $kit 'kit.manifest.json') = 'DB920A854E489BFBB05467044E06E046C3E01A1D43700712E23A0CDE8E211631'
    $app = '6F5CBD52F1F4274479CBFE0B78F38B689AAF7471F9AE01A80D84FF0BA43DEB70'
    (Join-Path $kit 'app/Constellate.App.dll') = '145F092BE86F4C2F32F44043624046DE839C75817FD57B76DCB4ED1C89EBA76C'
    $relate = '08F3E1BA00737C4600B73605AD8FA576B5EEE7706BB03DD33E05D9276836AE4A'
    $claude = '2D475C75332DFEB351A5B3596AFDEF2D9C9A221364B8C975C52BF350A3F62886'
}
foreach ($pin in $pins.GetEnumerator()) {
    if ((Get-FileHash -LiteralPath $pin.Key -ErrorAction Stop).Hash -cne $pin.Value) {
        throw "Verify the frozen input at $($pin.Key)."
    }
}
if ([string]::IsNullOrWhiteSpace($env:BITDEER_API_KEY)) { throw 'Set BITDEER_API_KEY in this process.' }
$attempt = Join-Path (Get-Location) ('.relate/freeze-live-20261204/' + [Guid]::NewGuid().ToString('N'))
$workspace = Join-Path $attempt 'workspace'
$template = Join-Path $attempt 'empty-template'
New-Item -ItemType Directory -Path $workspace,$template -ErrorAction Stop | Out-Null
git -c core.fsmonitor=false init --quiet --initial-branch=main "--template=$template" $workspace
if ($LASTEXITCODE -ne 0) { throw 'Could not initialize the fresh demo workspace.' }
$runs = Join-Path $attempt 'runs'
$liveFlags = @('--live','--dotnet',$dotnet,'--relate-binary',$relate,'--live-root',$runs,
    '--workspace',$workspace,'--harness','claude-code','--claude-executable',$claude,
    '--claude-bitdeer-model','zai-org/GLM-5.3','--claude-bitdeer-client-limits')
& $app @liveFlags
```

Use the [live checkpoints](../tracks/H-demo-and-submission.md#live-run-checkpoints)
to retain the original 23/24 check, the exact sentence the operator sends in
the composer, the new Fixer's rule receipt, and the new 24/24 result. Keep the
Control file digest and the path to the exact sentence. After closing, use
`& $app @liveFlags` to compare reopened history in the same workspace. The
client threshold is US$0.25 per child. The prior accepted four-role run
reported a US$0.206333 client estimate. Provider billing remains unreported.

## 3. Qualify and package the release

If the live gate falls short, record what ran and use the reviewed scope
decision and [cut order](../design/build-plan.md#what-is-cut-first). The
Relate Lens fallback preserves the shared store, stale-work query, exact
sentence provenance and keyless replay with labelled recorded inputs.
Record that fallback explicitly before qualifying release artifacts. H10
and H4 keep their live-scope acceptance requirements.

After H10 and A9, curate and verify the direct `.rl` snapshot (H4). Use the
[H11 replay-kit tooling](../tracks/H-replay-kit-tooling.md) for the final
packages (H5). The fresh-person run (H6) uses the H4/H5 payloads after
portable qualification and hosted-incident disposition. This Windows account
lacks file and directory symlink privileges. The
[Linux qualification record](../reviews/2026-12-03-linux-qualification-prerequisites.md)
covers the original failures and the clean `1b7c4e7` pass across all 3,813
tests and the relocated kit. The [same-source Windows rehearsal](../tracks/H-release-candidate.md#3-december-same-source-windows-rehearsal)
also passed. A native macOS runner remains unavailable. The
[release candidate brief](../tracks/H-release-candidate.md) gives the
platform criteria.
Then update the [1:50 video and submission draft](../tracks/H-demo-and-submission.md#offline-rehearsal-and-submission-draft)
from the frozen recording and tested public replay.
