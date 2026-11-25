# Native Windows UI: first-look review

25 November 2026. H15 defect discovery; D9 remains **unassessed**, with no scored round.
This is a real native capture and interaction review of qualified production source
`1b5c4089c4f91f1105c71452049d2a02524c785a`, running as PID29716 under retained original
owner34399. It is not acceptance of the complete joint workflow or the release.

The user explicitly authorized normal owned Constellate interaction and requested pictures
because the header would not move, characters overlapped, and controls differed from the
design. Product-rule approval remains human-only. All previous failed/uncertain native runs,
qualification artifacts and local changes are preserved.

Current disposition: UI001's bounded source repair passed its focused/App checks and
[clean Windows qualification](2026-11-25-native-header-windows-qualification.md), with both
final engineering reviews accepted. Native W01's title is clear; movement remains unverified
because Escape stopped the next observation. The original first-look evidence below is
retained; UI002-UI005 remain D9 candidates and no D9 score/round is assigned.

## Evidence and comparisons

Actual startup artifact `native-startup-workspace.jpg`:1442x901,81,203bytes, SHA256
`F0B907489905F32F266F01042E70FFF0D8C644241653261664F59607E1077DDA`;
capture19:11:54.497Z, actual returned window40830582, workspace
`live:47c74c862d0f48b794224e15f3e4c9d0`. DPI was not reported. The original tool-native JPEG
bytes and metadata are retained under private attempt04 evidence and the workspace-local
`.relate/joint-native-20261125-04/screenshots` staging directory. No generated image replaces
a screenshot. An initial occluded non-target image was rejected and not used for input.

One documented native `sky.drag` from observed blank header(700,20) to(800,80) returned at
19:13:24.122Z, with immediate state at19:13:24.375Z. Capture origin stayed(999,246), delta(0,0),
with unchanged1442x901 size. Both drag points were in visible owned-app space; the before
frame's left side was occluded. The after frame was target-visible. Original action metadata
and after JPEG are retained. This confirms one native blank-header drag failure, not a
universal mouse-routing failure.

Compare the [specified frame and controls](../design/application.md),
[current screens](../design/screens.md) and [visual language](../design/agentic-workspace-visual-language.md),
with **design previews**19/24/25/26 and kit15. The design images show example populated states;
this fresh ledger has no observed sessions/rules. Its empty graph cannot establish either
success or failure of the populated story rendering. The six-region skeleton, dark navy
palette and interface typography broadly follow Night chart. The findings below concern
specific behavior and fidelity gaps, not an entirely absent design system.

## Five prioritised findings

| ID | Priority and observed difference | Specification / cause | Acceptance evidence required |
|---|---|---|---|
| UI001 | High: framework title visibly overprints the app breadcrumb; native blank-header drag does not move the window. | Application:40px integrated scope/titlebar and Avalonia implementation. Exact pinned Avalonia12.1.6 source has a framework title overlay above client content; MainWindow extends client content into that40px area without a registered TitleBar hit-test region. | One readable40px scope bar; native blank/text-region drag at normal/minimum widths; allowance click works independently; caption controls, resize/maximise and nonblank accessible OS title remain usable. Only this bounded repair is currently active. |
| UI002 | Medium: breadcrumb looks like navigation but is plain text; back/forward and scope search widgets are absent. | Application:Moving between views and Eight moves; source MainWindow scope construction. This is a capability/specification gap, not evidence of globally lost pointer events. | Map each requirement to an implemented interaction or an explicitly reviewed approved deferral. Any implemented breadcrumb action needs independent navigation/keyboard acceptance; do not silently remove the specification. |
| UI003 | Medium: selected tabs have curved Button-style underlines, reset disclosure is black against navy, and mic/send sit detached below the input. | Application:Night chart parts; kit15; composer14. | Consistent navy states, text-only tabs with straight2px selected bar, and composer controls/addressee/delivery context matching the kit, with truthful disabled reasons preserved. |
| UI004 | Medium: private workspace/source context competes with the task heading; the next action is separated in the inspector below reset management. | Application:quiet fixed frame and task/composer hierarchy. | A clear connected-but-empty explanation and one discoverable next task action; diagnostic/provenance details remain reachable. Actual user can find the next action without coaching. |
| UI005 | Medium: time strip differs from the specified48px region, with a right-ended slider and enabled story-moment jumps on a zero-event ledger. | Application:frame/time strip; MainWindow64px row and story shortcuts. |48px strip, truthful no-events state and unavailable moment actions when observations are absent; later real nonempty timeline and Live/replay behavior verified. No fabricated elapsed time or activity. |

Intentionally disabled composer/Send pending a human-answerable proposal, unsupported dictation,
and a disabled Live button while already following live are not defects by themselves.
No root cause for every reported inert mouse area is established.

Root and a separate read-only design reviewer inspected the same native screenshots and source.
Timeline, Memory and Presence each responded to one freshly observed native click. One
allowance-chip click opened the account disclosure without moving the window; no refresh,
entered-balance edit or reset was invoked. The chip retained truthful Bitdeer allowance
unavailability with no first-party substitution. This distinguishes a working interactive
header control from the failed blank-header drag. The final window remains Presence with
Claude Code allowance details open.

Seven exact native JPEGs, metadata and original interaction evidence are sealed:23 files,
834,615 bytes, manifest SHA256
`6356ED81867066F23D888101350A0508793EC4B1002F0A5BE207AC5A9AF86B4B`.
Root copied and rehashed27 evidence/review files, retaining every original. The browsable
private gallery is [actual screenshot gallery](D:/cq/j15/evidence/attempt-04/native-ui-review/review.html); its original
workspace-local gallery remains `.relate/joint-native-20261125-04/review.html`.

| Actual artifact | SHA256 |
|---|---|
| After header drag |33D079EAD24E0093AD83A383749A78783413B8D81849E8CBFA61268093564FB2|
| Timeline |56B27431AE715576756227862A4714E80C93937A9E49946148342C1C6F6B4ACD|
| Memory |B74F455A1F1A76F049C2E93D9C392800D4470B9242D99462D415F6EEB422BA22|
| Presence |E90EFDA8F687F27776EA9DF2B00BE355C5281955A6D76B61890B9A3A1525DAAB|
| Before chip disclosure |4A02CB800107A69A6A25973A2680205E543BDB81CA171D3DF702EDB9A9F809F2|
| After chip disclosure |4EAA36CDF32836F9ABEE23E73493E986153876A4E42D827B24DED3F1676AD490| This initial review does not claim the five actual user tasks, minimum
viewport, keyboard, contrast, assistive technology, populated graph or full-case acceptance.

## Bounded disposition and gate

Track D implements UI001 in isolated worktree Q, preserving native captions and the integrated
scope. Require meaningful RED/GREEN, affected and App tests, independent correctness/design
reviews and a clean full qualification for changed runtime source before resuming joint
acceptance on that artifact. Controlled tests are engineering evidence only; native mouse
verification is separate. UI002-UI005 are recorded D9 candidates, with scope/dependency review
before implementation rather than an unbounded redesign during H15.

The [existing D9 gate](../acceptance/ui-ux-gate.md) is unchanged:85/100, every category at least3/4,
all hard gates, real user review and both independent final reviewers. R0 plus at most two
bounded fix rounds; at pass, advance. Neither a numeric score nor a D9 round is assigned here.
Overall remains76/91; H15 is active, not accepted.

## What ran / did not run

Ran: actual native app discovery, identity/birth matching, focus-only activation, verified
window screenshots, one normal blank-header drag, three view-navigation clicks, one allowance-chip disclosure and immediate native state comparisons.
`sky.drag` returned; movement delta was0,0. Screenshot dimensions, original bytes and SHA256
are recorded above. No Start/model task, product-rule approval or qualification was triggered
by this review. App regression work is a separate in-progress engineering increment; no
pending tests or repair is presented here as passed.
