# Explicit live checkpoint actions

`App.CreateLiveWindow` borrows the existing `LiveWorkspaceSession` from Program. Its side
panel offers the fixed checkpoint steps: start generation, inspect both initial files,
explicitly run those inspected files locally, request the retained Proposer, answer through
the existing composer, continue with the approved rule, inspect the corrected importer and
original control, explicitly run them, then inspect the actual recorded check and its path.
Opening, refreshing, navigating or loading a preview sends no task and runs no source.

Program still owns and drains the whole workspace off the dispatcher after its UI lifetime.
The window retains one original action wait, publishes it before starting work, prevents
duplicate clicks, cancels on close and joins that wait with its borrowed ledger reader.
Original backend tasks still own execution and HTTP/store cleanup. Completion can settle
without a running dispatcher; queued control updates check the closed window before touching
controls. A failed dispatcher post faults the retained task rather than abandoning it.

The small internal owner presentation hint reuses the Proposer admission predicate and the
exact canonical composer-approval predicate already used by Fixer admission. It grants no
capability and substitutes for none of the backend's fresh reconciliation. Startup Ready is
not a progression gate. An original Proposer still running or unconfirmed cannot enable the
owned window's Send; a completed retained proposal hands off to the one existing composer.
Drafts are never prefilled, normalized or supplied to the Fixer. Its existing task-only route
and every backend once-task remain unchanged.

There are three window modes. An owned live window has the fixed source/check actions and
the authenticated human composer. `CreateConnectedWindow` borrows only a ledger and retains
its previously supported authenticated human composer, with no generation/check actions.
Replay disables mutations. An owned window viewing history also disables these actions and
Send until the user returns to Live; the chosen history clock is not advanced by an action.
The owned current-live heading uses the exact successfully initialized bootstrap context and
labels it as current/configured, retaining its real workspace ID. It disappears at historical
clocks and in borrowed/replay windows. It changes no scene, canonical event, packet or provenance;
no metadata event or new store query was introduced.

Source access keeps the baseline/fixed sealed handles private. The preview shows logical
file names, full original artifact IDs, canonical sequences, full hashes and cloned verified
bytes in read-only controls. Valid UTF-8 is decoded strictly; other bytes are shown as labelled
hexadecimal. Private snapshot paths are not displayed. Loading bytes proves no human reading
and grants no execution acknowledgement. Only the separate local-run button acknowledges
the selected handle, and the backend reconciles and rehashes again. A failed inspection
exposes no preview or run button. Acknowledged previews collapse; the corrected phase cannot
reuse an initial importer preview as its corrected file.

Actual measurements are shown independently from returned receipt, canonical readback,
projection, trace and control/stale confirmations. A collapsed summary visibly retains
unconfirmed outcomes. Lost responses are not adopted from later tail events or reposted.
Non-story results are displayed without coercion. Selecting a positively confirmed recorded
check uses its actual identity and the existing pure scene path to human words; this is a
recorded association and issuance path, not proof of model understanding or source consumption.
No new prompt, role, path, words, model selector, approval endpoint or writer was added.

## Controlled verification

The new `LiveWorkflowTests` use the existing controlled coding adapter with actual Relate,
HTTP, MCP and CheckRecorder. The complete public-button flow deliberately previews and
acknowledges **test-authored** importer/exporter bytes before using the public E runner.
It measures 23 rows/missing17, sends exact whitespace/Unicode words through the real composer,
generates through the original controlled Fixer, then measures24 and confirms the actual
path to those words. This is headless controlled-source evidence, not model-produced code
or a native desktop recording. Other cases cover no-open/refresh work, replay/borrowed modes,
history, held-Proposer readiness, duplicate/close/drain, modified files, unavailable inspection,
22-row measurements and a real committed check whose returned HTTP receipt is lost.

Initial behavioral RED: two tests fail for missing task-start/source-review controls.
An additional lost-response RED proves a collapsed summary hid recording uncertainty.
The first expanded run has10 pass/1 fixture failure because its presentation assertion read
before the queued close notification; it now settles the dispatcher before that assertion.
No timeout, production publication or cleanup assertion was relaxed.

Commands, from the repository root (or the App worktree):

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --filter 'FullyQualifiedName~LiveWorkflowTests|FullyQualifiedName~LiveLedgerTests|FullyQualifiedName~LiveLaunchTests|FullyQualifiedName~WindowTests|FullyQualifiedName~RecordedViewsTests' --logger 'console;verbosity=normal'
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --logger 'console;verbosity=normal'
```

The initial candidate's focused command passes70/0/0, exit0, in38.5651seconds (original69575),
and full App passes271/0/0, exit0, in1.4870minutes (original85159). Both original tasks were
polled to terminal before the first review-candidate commit.

Correctness review found that an installed initial assumption HEAD still has state `proposed`.
The Inspector now reuses actual `PendingProposals` membership for its pending-replacement
caption and Conversation branch. It preserves "An assumption" for installed inferred heads,
including the independent control after the importer rule is approved. Four cases use actual
canonical host generation, an actual pending replacement and real composer approval; selecting
the Inspector changes no canonical event. Before the predicate repair the selected-caption
regression fails3 installed-head cases and passes the pending case (original48509, exit1).
The assertions target the named Inspector caption so hidden Memory labels cannot satisfy them.
Contracts, projection/event semantics and approval policy are unchanged. After the repair the
same focused command passes74/0/0, exit0, in47.2042seconds (original38447), and full App
passes275/0/0, exit0, in1.6183minutes (original52491). Both were polled to terminal; no source
or test changed afterward. Scope/index/whitespace guards cover the three-file repair and
the full11-path candidate before its immutable follow-up commit.

Local file inspection compared the generated `Rendered/d10-*-headless-controlled.png` images
with Screens19/20/21/24/25. The frame keeps the navy ground, neutral paper linework, fixed
scope/rail/stage/side panel/time/attention regions and one pinned composer. Waiting keeps R1
as an assumption and the pending R2 gate amber; approval makes the actual human rule solid;
the selected passing check lights the recorded white path. Narrow labels retain full target
IDs in the Inspector/tooltips. Source and check details stay inside the scrollable side panel.
Timeline and Memory retain the same selection and actual revision/recipient/check facts.

These are controlled headless renders, not native screenshots or pixel-identical copies of
the story mock-ups. All four original contexts are visible because startup actually prepared
four. If the original Proposer was not subsequently issued the approved rule, it remains an
actual stale holder alongside the importer; the UI does not draw the mock-up's "told" delivery.
The control's rule remains its observed assumption, not invented human words. Fast test events
compress the Timeline to their actual times; its axis does not fabricate story durations.

No actual SDK/auth/model run, native UI launch, computer use, browser automation or reference-
project execution is part of this verification. Public native/model acceptance and the saved
real story remain separate.
