# Native scope bar: title clarity and input repair

25 November 2026. Reviewed code commit `6e970b0607e83984a148702c4a0c9ca94aef6a2e`, based on
`9f44358`, is integrated in the coordinator. Scope: two App runtime files and one App test
file. Both independent correctness and design reviewers accept the source/component evidence
with no required findings. [Clean Windows qualification](2026-11-25-native-header-windows-qualification.md)
now passes all twelve stages and 2,980 tests; remaining native interactions are pending.

## Confirmed problem and bounded change

The [first-look review](2026-11-25-native-ui-first-look.md) retained real Windows images with
the framework title overprinted on the app breadcrumb, plus one completed blank-header drag
with zero movement. The custom scope extended into the same 40-pixel title area without a
native TitleBar role. Exact pinned Avalonia 12.1.6 source and actual framework composition
confirm the duplicate title overlay and hit-test registration gap.

The repair keeps Full decorations and the integrated 40-pixel scope. It registers the scope
surface as TitleBar and the allowance button as User, preserving independent button input.
A scoped theme inherits the original Fluent decoration template and hides only its title
panel. A private Window class selector reaches the framework's Window style key. Native
caption controls, resizing and the nonblank accessible OS title remain framework-owned.

Measured template geometry also demonstrated an existing caption overlap: four 45-pixel
buttons, three 2-pixel gaps, and a mode label extending 53 pixels into the caption cluster.
The documented 190-pixel reservation covers that pinned maximum with four pixels of clearance.
No copied template, custom caption buttons, production reflection, new dependency, contract,
store, budget, harness or composer-approval change is introduced. UI002-UI005 remain recorded
D9 candidates; this change does not implement a general redesign.

## What ran

Working directory: isolated Track D checkout Q, native Windows 10.0.19045, non-elevated.
TEMP/TMP `D:/cq/c13/u`, existing private NuGet cache and pinned Relate binary were recorded.

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj --no-restore -m:1 /nodeReuse:false --filter FullyQualifiedName~WindowChromeTests --logger 'trx;LogFileName=header-green-2.trx' --results-directory D:/cq/c13/evidence/app-native-window-input -v minimal
```

Output: **8 passed, 0 failed, 0 skipped**, original exit 0. Real pinned-framework decoration
composition and hit testing cover blank/text drag roles, original title-panel suppression,
caption accessibility and resize roles, readable minimum/default-width slots, and actual
headless allowance pointer toggles without ledger/coding changes or account reads. These
are controlled engineering checks, not native Windows movement acceptance.

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj --no-build --no-restore -m:1 /nodeReuse:false --logger 'trx;LogFileName=app-component.trx' --logger 'console;verbosity=normal' --results-directory D:/cq/c13/evidence/app-native-window-input -v minimal
```

Original owner 59800 completed once: **563 passed, 0 failed, 0 unexecuted**, exit 0, empty
stderr, 17.0048 minutes. Root and both independent reviewers reconciled all 563 unique
results, test IDs, executions, definitions and entries. This includes all affected window,
allowance, presence, recorded-view and timeline cases; no redundant subset execution or
component retry was used. TRX SHA256:
`CF5E25736795A24E749BB719E8705AA54FC9AF019EEA69503C3C6C1B19C307E4`.

Prospective RED contains four missing-role failures. Earlier infrastructure/probe errors,
6/2 theme-application and caption-spacing counterexamples, and diagnostic geometry remain
separately retained. Only the genuine missing-role failures are claimed as the functional RED.

After terminal execution, the added-file whitespace check flagged extra EOF blank lines.
The cleanup preserves the exact 10,952-byte code prefix; four trailing CRLFs became one LF.
Root and both reviewers verified this byte-for-byte transition. Tested source hash D8E5726C...
remains in the original snapshot; final test-source hash below is the declared EOF-only update.
No behavior changed and no test rerun was warranted. Runtime source and App/test binaries
remain byte-identical to their executed pins.

| Final source | SHA256 |
|---|---|
| App.axaml |7A2FBA42044B26E901B7B4CEB221067ECCB163160E9EF5DFE5F5A63126811488|
| MainWindow.cs |58B13880C58B596670D429E1A4D7280168F9E80FE1A4470247008398C3F25871|
| WindowChromeTests.cs |8EB550ACFE5013D71C40F6705566D074B776455CA684F1224977A841615A696B|

## Independent review and preservation

Correctness and design reviews independently verified the bounded diff, framework geometry,
protected semantics, raw focused/full-component outcomes, binaries and EOF transition. Both
final source/component dispositions are accepted, with no required findings. Later native,
qualification, H15, D9 and release acceptance were explicitly excluded from those dispositions.

Private raw evidence: `D:/cq/c13/evidence/app-native-window-input`. Its v2 inventory covers
67 files and 1,198,870 bytes; the inventory itself is the 68th preserved file. The original
inventory with a null aggregate was retained and explicitly superseded. All per-file hashes
were rechecked by Root.

Preserved archive: `D:/cq/c13/evidence/app-native-window-input-preserved-20261125/evidence.zip`,
248,184 bytes, 68 files, 1,210,226 source bytes. SHA256
`6769A85C5701DE2D210BABDE0BD383BB638873E86B295C2B7A7DD32A93E2AF99`.
Every entry and original was rehashed; all originals remain. Existing failed qualifications,
closed native attempts and immutable qualified checkout B are unchanged.

Coordinator integration fast-forwarded only the three reviewed App paths. The four existing
coordinator documentation files and their patch were snapshotted first, then verified
byte-identical after integration. No reset, stash or clean was used. Original C checkout
was untouched through qualification, then safely fast-forwarded cleanly to published9965cae.
All ignored data remains; approved main retains handover8013a32.

## Actual native evidence and remaining gates

A source/payload-pinned Debug candidate opened with no model-task action. Its actual
1442x901 startup image shows one readable header, separate chip/Live and all four caption
controls, with a nonblank accessible OS title. SHA256
`78C1BD6975FEE32BD7C8C9A9771639FCFD6F36FF095BD3F8DE75447AD3061B15`.
[Before/after native gallery](C:/git/Constellate/.relate/joint-native-20261125-05/review.html).
DPI and logical client dimensions were not reported. This is Debug engineering evidence,
not a capture of a newly qualified kit.

Physical Escape stopped Computer Use during W02's read-only observation. **No repaired drag
was attempted; W03-W08 remain unrun.** The exact reported stop and partial originals were
preserved; no further native input is sent pending the user's clarification. Native drag,
text drag, caption actions, minimum-size resizing and owned Close remain incomplete.

Completed follow-up: clean short checkout 2159c2b reverified normal-shell Git-init and symlink
probes, then ran the original full qualification once:

`pwsh -NoProfile -File tools/release/Invoke-ReplayKitQualification.ps1 -RunSolutionTests`

The linked qualification report records 2,980/0/0, all twelve stages and both final artifact
reviews. No actual joint workflow, product-rule approval, D9 score/round, current macOS/Linux
acceptance, freeze or release readiness is claimed here. Overall remains 76/91;
H15 remains active and D9 unassessed.
