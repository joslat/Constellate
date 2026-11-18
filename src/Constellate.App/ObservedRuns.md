# Observed sub-agent presentation (D12)

Based on accepted technical backend handoff8c9e2b4a36b125e22d2ce3b32cdea9fbed582c40 and
docs/contract-decisions-subagents.md. D7 remains budget/hand-over. This component supplies the
smallest read-only observed grouping, not workflow orchestration or native hook qualification.

## Presentation boundary

ObservedRunProjection is one pure read model of canonical Applied RecordedEvents through the
scene sequence fence. ReplayScene retains it for the workspace, timeline and Inspector. Explicit
observed-subagents-v1 marking and a preceding applied root Session start are required. Unmarked
historical Run payloads, raw-only observations and authored events without Applied metadata do
not gain group effects. Unknown groups/stops and incompatible root/member ancestry cannot adopt
members; structurally invalid self/group membership is rejected by the existing contract grammar.

Distinct observed member identities determine counts. A repeated start may retain its last
reported literal type; canonical sequence, including late timestamps, determines latest response
activity. RunEnded closes the observation scope separately and never supplies a missing child
stop or SessionEnded. Latest-start counts remain observations after closure, not a claim that
work is still running. Child membership creates no inherited task, delivery, credentials,
approval, file, check or model fact. Zero-member attachment/positive closure is a legal empty
observer scope and does not assert spawned work.

The canvas keeps root/unrelated session coordinates and the existing top-level trail. Members
appear as small parent-hue hexagons without monograms in an anchored compact tray; filled means
response stop latest, a dot means response start latest, with response/outcome labels. Multiple
observer scopes for the same root share that anchor and can be selected by the scope counter or
the root Inspector links. Forty members remain individual; above forty both tray and timeline
fold to observed counts, with all actual members still listed in the Inspector. No planned agent,
phase or workflow is invented. A session-only scene no longer labels an unobserved decision.

The timeline uses a ROOT scope bracket and one thin bar for each member's latest response
observation, with missing stops dashed. Closure is a scope boundary, not a fabricated member end.
A late stop preceding its start timestamp is drawn as separate observation points rather than a
negative duration. The Inspector explicitly identifies derived ROOT-session grouping and reports
immediate spawner, workflow/name/phase/purpose/model/plan owner/script/outcomes as not reported.
Group/member selection has distinct kinds, stays read-only across view/clock changes and cannot
fall through to a colliding rule id or reuse composer authority. No spawn/stop/orchestration
controls, model tools or new public contracts are added.

## Verification

The original existing-API tray regression5280 runs before production edits. It terminates exit1,
0passed/1failed/0skipped,750ms: the existing canvas shows root/unrelated sessions with no invented
words/deliveries, then fails on absent group-a at original line27. This is a genuine assertion RED.
Artifacts tray-red.log/.trx/-exit.txt remain ignored under .relate/observed-subagents-app.

First changed build tray-green-v1 exits1 at CS0266 (timeline coordinate inference), with no tests
executed. After the narrow double-coordinate correction, original21850 tray-green-v2 exits0,
1passed/0failed/0skipped. Expanded original90753 observed-runs-focused-v1 exits1,14passed/2failed:
two test cases expected replay-time omission where the executable grammar already rejects
self/group-as-child. Those tests now correctly assert the existing stronger contract rejection;
no executable contract changes. All original results are retained, not replaced by later passes.

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore -m:1 --filter 'FullyQualifiedName~ObservedRunPresentationTests|FullyQualifiedName~ReplayTests|FullyQualifiedName~WindowTests|FullyQualifiedName~RecordedViewsTests|FullyQualifiedName~ClaudeAuthoredPreviewKeepsFrameAndUsesActualHarnessIdentityInBothViews|FullyQualifiedName~LateReportedStartTimeCannotReassignTheFirstObservedIdentityHue' --logger 'trx;LogFileName=observed-runs-presentation-v2.trx' --results-directory .relate/observed-subagents-app --logger 'console;verbosity=minimal'
```

Original11523 terminates exit0,50passed/0failed/0skipped,5seconds tests. Saved Completed TRX and
explicit exit independently agree, with0errors/timeouts/notExecuted. These are16 new cases and34
existing pure/headless cases covering authored21 checkpoint paths, prefix/recovery metadata,
timeline/Memory navigation, missing-time observations and harness identity. No Relate/CLI runtime
is started by this bounded filter.

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore -m:1 --filter 'FullyQualifiedName~ObservedRunPresentationTests|FullyQualifiedName~FileCandidatePresentationTests' --logger 'trx;LogFileName=observed-runs-selection-v3.trx' --results-directory .relate/observed-subagents-app --logger 'console;verbosity=minimal'
```

The final direct operation terminates exit0,30passed/0failed/0skipped,2seconds tests; saved Completed
TRX/exit independently agree,0errors/timeouts/notExecuted. Production inputs are unchanged from
the50-case run; only extra controlled Canvas40/41 capture calls are added to the new tests. This
filter covers the16 observed-group cases plus14 existing file/composer selection cases. Tests
exercise Applied/raw/legacy/authored fences, recurrent/late activity, unknown ends, closed missing
stops, orphans/ancestry rejection, no inheritance, distinct40/41 folding, stable canvas positions,
sibling observer selection, pointer selection, clock changes and a colliding ledger id.

## Full App verification on the original freeze

After a coordinated sole native Relate test lease, run unchanged freeze
7ac8decc83e6a1e2b1f5e744ff21536c601fc0f9 with the existing runner settings:

```powershell
dotnet build tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore -m:1
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-build --no-restore --blame-hang --blame-hang-timeout 5m --blame-hang-dump-type none --logger 'trx;LogFileName=full-app.trx' --results-directory .relate/observed-subagents-app --logger 'console;verbosity=minimal'
```

Original7753 remains retained through terminal exit0. The Release build passes with0warnings/
0errors,15.57seconds. Full App passes385/0failed/0skipped,11minutes19seconds. Saved Completed
TRX has385executed/passed,0errors/timeouts/notExecuted. All385 result/definition/entry identities
link exactly once. Explicit build/test exit files are0; before/after checks match all11 frozen
paths and the worktree stays clean until this evidence-only note child. Retained full-app-build
and full-app logs/exits, full-app.trx, before/after hashes and full-app-verified.json stay under
the ignored evidence directory. TRX SHA256 is
EA6B4C3219660060BFDFF947F6669B4E77052D0DA84369E4EC77F0081012C2EA.
The original operation is terminal and the native test lease is explicitly released.

Independent correctness review nevertheless finds required P2: the opaque compact tray can
overlap a root's existing artifact/check trail and its hit regions in a combined scene. This
full-suite pass does not close that finding. Production/tests remain unchanged throughout7753;
a bounded non-overlapping placement correction and composite headless pointer/PNG regression
still require verification/review before this component is accepted. No source fix or new runtime
is included in this evidence-only note update.

## P2 composite trail correction

The bounded correction changes only tray placement in WorkspaceCanvas. The full opaque panel
must fit clear of the existing node/trail hit rectangles and previously placed trays, including
an extra four-pixel margin. It prefers the closest available lower-canvas slot and draws a dashed
root-scope association when moved. Root/unrelated session anchors and the original artifact/check
geometry stay fixed. If no full panel fits, the canvas keeps the root's group links and the
timeline/Inspector rather than painting over provenance; this is a space fallback, not a claim
that observed members disappeared or that the forty-member fold threshold changed.

One new composite headless regression uses the checkpoint scene plus a controlled observed group.
It hashes actual rendered pixel crops of all three original artifact/check trails before/after
the group, verifies root/control anchors, then clicks the original artifact center427 and failed
check center497. Original28837 runs before the production correction and terminates exit1,
0passed/1failed/0skipped at the changed root-trail pixel digest. This is a genuine rendered RED,
not a VisibleNodeIds-only assertion. The original test source SHA256 is
C206063E2EF1B6F7A39C52D0616326882A6A578FE67F886A5FA047268872FABA.

After the placement correction, original33319 terminates exit0,51passed/0failed/0skipped,6seconds
tests. The same case then adds the concrete no-free-slot scenario: an independently recorded
controlled file in the remaining column, all four core-trail pixel crops unchanged, no opaque
panel, and actual root-Inspector group-link selection still available. No production changes
follow the33319 run. The final changed-test original30232 terminates exit0,51passed/0failed/
0skipped,7seconds tests; Completed TRX/explicit exit independently agree,0errors/timeouts/
notExecuted. Final WorkspaceCanvas SHA256 is
D6364B3F8FE5B0D21AD6D572625D42D80196827A5BF62399E90F0D3947451A8B;
final new-test SHA256 isAA77BF024A9AA961A51EC75A70F24303938102B457C256D458392883E8377D37.

The command is the50-case presentation command above with the same filter and logger
composite-trail-affected-v2.trx. It now includes17 new observed-group cases plus34 existing
pure/headless cases. The original regression uses only the new composite method filter and
logger composite-trail-red.trx; the first corrected result uses composite-trail-affected-v1.trx.
Original logs/TRX/exit files share each prefix in the ignored evidence directory.

Both retained controlled composite PNGs are inspected locally. The clear-slot image keeps the
failed23-row and passed24-row trails visible beside the moved tray; its SHA256 is
970B423C6A474CE3E515DDD6C9B9FCAB55B85B52164B92A7B444A3CFC002F52A.
The dense-core image keeps every file/check trail visible and shows the same group in the
Inspector; its SHA256 is61FFAF133D3E053764776977A97F82733EACA3257CD0A08BD37E9A5419B79771.
They are observed-group-checkpoint-composite-controlled-preview.png and
observed-group-dense-core-controlled-preview.png in the ignored Rendered directory.
P2 closure requires both independent rechecks on this exact delta. Full App385 remains a
pre-fix result on7ac8decc; no full App/native Relate/provider/model/CUA run occurs for this fix.

## Visual check and remaining work

Current design previews16-now-6-workflow.png and17-timeline-4-workflow.png are inspected locally.
Controlled headless renders under the ignored test output Rendered directory are also inspected:
observed-group-canvas-controlled-preview.png, observed-group-timeline-controlled-preview.png,
observed-group-canvas-40/41-controlled-preview.png and observed-group-40/41-controlled-preview.png.
They retain Night navy/paper-white surfaces, thin parent-hue content marks, root position, small
unlettered child hexagons, a bracket/member bars and scrollable honest Inspector facts. The
compact tray fits the existing workspace frame; the40-row timeline scrolls and41 folds. These
are controlled implementation previews, not native screenshots or actual workflow recordings.

Required review fixes/rechecks, a coordinated real Host/hook/Relate-to-App flow, integrated
solution verification and native C16 qualification remain the coordinator's next gates.
The actual132 recording is not rerun here, and no fresh acceptance of it, native UI, model turn,
platform or whole phase is claimed. No native/CUA/browser/provider/account action or reference
project build/run/write occurs. references.local.md is absent and no reference code is reused.
All original test operations are terminal; no App runtime or test handle remains live.
