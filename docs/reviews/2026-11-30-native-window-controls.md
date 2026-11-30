# Native window controls: fullscreen entry removed

30 November 2026. Accepted bounded App repair at 5325112951b3b004cad880a92cb48a05d38fe526.

A native authored replay reproduced a fullscreen dead-end: its separate fullscreen arrow hid
all caption controls, and dragging moved the oversized window partly off-screen. Ordinary
maximize/restore already worked. The user's exact original click is not established.

The integrated scope theme now hides only the fullscreen entry. Framework minimize, maximize,
restore, close, resize and title-bar roles remain. Reservation is three standard controls.
Escape changes FullScreen to Normal before other keyboard handling; it does not submit the
composer, navigate the story or write the ledger. No framework replacement or new dependency.

Verification on native Windows, non-elevated PowerShell:

~~~powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --filter 'FullyQualifiedName~WindowChromeTests' --logger 'trx;LogFileName=chrome-green.trx' --results-directory D:\cq\w1\e\green -m:3 -nr:false -p:UseSharedCompilation=false
~~~

Three new regressions failed before the fix. The focused run then passed nine cases; two
host-backed cases could not start because the command omitted CONSTELLATE_RELATE_BINARY.
After supplying the pinned binary, only those two were rerun with --no-build --no-restore and
filter FullyQualifiedName~AllowanceChipReceivesClientInputAndTogglesWithoutChangingLedgerOrCoding;
both passed. This is eleven distinct passing cases compositionally, not a single eleven-case
command pass. Original failed outputs are retained. Incremental Release App build: 0 warnings,
0 errors (14.44 seconds). Existing full f1de0db coverage is baseline only.

Actual native checks: normal -> maximized (1442x901 -> 3440x1400); minimize from maximized
confirmed by Computer Use's minimized-window response; activation restored maximized; caption
restore returned 1442x901; normal drag moved +100,+100; drag from maximized restored the normal
window at 29,153; close caption worked. Original PID30264 exited0 and its wait and both output
drains completed. No model call. Evidence and before/after screenshot hashes:
D:/cq/w3/e/verification.json and shots/. An immediate malformed-argument launcher failure in
w2 remains preserved; corrected w3 used the single replay-root argument. Temp duplicate/misnamed
helper captures03/04 are excluded; explicit captures01/02/05 are authoritative.

Independent correctness native_window_correctness_review and design native_ui_design_review:
FINAL_ACCEPT, no required findings. Both inspected source, focused results and actual captures.
Native fullscreen Escape, focused live composer/IME, complete live workflow, human approval,
D9 visual score and new clean integrated/frozen qualification remain unclaimed.
