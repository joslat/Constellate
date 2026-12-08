# The Overseer's standing permission, per workspace and in general

7 December 2026. A contract amendment taken under the owner's delegated authority (16 November: "autonomous build
decisions, contract amendments [...] when sensible"; 6 December, night: "the Overseer sending a drafted follow-up [...]
once per click or under a standing permission the owner can revoke, with a cap"). Built on `lane/settings-standing`; it
reaches `main` only after the full app tests pass and an agent that did not write it has checked it. The design is
[docs/design/overseer-permissions.md](design/overseer-permissions.md), the workspace and general levels of permission 1.

## The owner's words

7 December: "add a standing permission per workspace and in general (configuration panel!) - get inspired in our
DemoBrain application configuration please :) should we fine-grain more permissions? think about it and write it down
.." and "when we click on the graphic visualization it goes to the inspector... can we have other configuration visible
on the ui so that it goes to the chat interface?"

## What changes

1. **A workspace permission, recorded.** "Let the Overseer keep sessions going in this workspace" is given in Settings
   (section "In this workspace") or on the Overseer card, and taken back with "Take back". Each grant and each
   revocation is a new `OverseerPermissionChanged` event in the workspace's ledger, with its level, its origin ("given
   here" or "from your general settings"), the cap of messages per session and its time. Before this change the
   standing permission was held in the window only and its revocation was not recorded; the per-session click ("Keep
   going until every step is ticked") still works that way.
2. **Sent with no click.** While a workspace permission is in force and a session Constellate started stops with plan
   steps open, the Overseer sends its draft by itself, under the same stop rules as the per-session permission: a failed
   or interrupted turn, the cap, every step ticked, the owner taking it back. Each of these ends the run for that session,
   as it ends "Keep going", and so does a recorded plan whose text cannot be read (nothing to quote); after an owner's
   message the session gets Send only. The message names the grant and its cap
   (`OverseerPlan.grant`, `OverseerPlan.cap`) and is captioned "Overseer · sent on your behalf · under your workspace
   permission · n of N for this session", where n counts every message the Overseer sent that session by itself up to and
   including this one, as the one cap per session counts them (the Inspector and the Timeline say the same). The text is the same fixed template; the permission changes who presses Send, not what is sent.
3. **A general default.** "For every workspace: let the Overseer keep sessions going" is a personal setting in
   `settings.json`, not a ledger fact. When a workspace opens with it on and the workspace has no permission fact of its
   own, the app records one grant with origin "from your general settings", once. It can be taken back in that workspace
   alone, and then it is never applied there again. It is the owner's choice in the panel only: unlike the other settings
   it has no environment variable, so a process environment can never record a grant "from your general settings".
4. **The narrowest word wins.** "Stop for this session" records a session stop under the grant in force; that session
   stays stopped while the grant lasts. Revoking the per-session "Keep going" while a workspace grant is in force records
   the same stop, by the owner's click, so the grant does not take that session over with no click. A workspace
   revocation beats the general default.
5. **The cap is the owner's.** "Messages per session", 1 to 10, default 5 (the cap of 6 December). A grant records the
   cap it was given with; a standing message carries its cap when it is not five; a message recorded before this change
   reads as before, with the cap of five.

## Wire shapes

```json
{"overseerPermissionProtocol":"overseer-permission-v1","level":"workspace","granted":true,"origin":"general","cap":5,"previous":null}
{"overseerPermissionProtocol":"overseer-permission-v1","level":"workspace","granted":false,"previous":"host:overseer-permission:…"}
{"overseerPermissionProtocol":"overseer-permission-v1","level":"session","granted":false,"Session":{"id":"session:…"},"previous":"host:overseer-permission:…"}
```

A plan follow-up under the workspace permission adds `"cap":5,"grant":"host:overseer-permission:…"` to `OverseerPlan`.
The rules are in [Ledger.md](../src/Constellate.Contracts/Ledger.md#the-overseers-standing-permission-7-december):
`previous` must name the latest workspace-level fact (null when there is none), so a general grant is a workspace's first
fact; a revocation and a stop need the grant in force; a message under a grant needs that grant in force, its cap, no stop
for its session, and one permission per session under the grant. The store's statements are fixed and parameterized
(`src/Constellate.Store.Relate/LedgerOverseerPermission.cs`); no statement is built from text. The schema needs no new
constraint: the event's source is already unique.

## What does not change

- Only the owner gives or takes back a permission, in the window. The host's `OverseerPermissionService` has no HTTP
  route and no MCP tool; a session, an agent or a model cannot reach it, and the Overseer cannot give itself one. An
  `OverseerPermissionChanged` event under any other owner or capability stays raw-only (tested).
- The Overseer never sends to a session Constellate did not start (the store admits session commands for owned sessions
  only), and a plan written by a session Constellate did not start keeps Send only: the window sends nothing by itself.
- Nothing is approved. Human-only approval of a rule, a practice or a preference is unchanged; a tick is never a check.
- A session that reviews shared rules only still gets no plan follow-up.

## Tests

- `OverseerStandingContractTests` (contracts): the closed payloads, the origin and `previous` rules, the owner and
  capability, and the plan follow-up's `cap` and `grant`, with older follow-ups reading as before.
- `RealLedgerFlowTests.TheLedgerKeepsTheOwnersWorkspacePermissionItsOriginAndThatTheNarrowestWordWins` (host and real
  store): general once, revocation beats general, session stop, grant in force with its cap, one permission per session,
  the per-session permission with a chosen cap, and a forged owner staying raw-only.
- `OverseerStandingTests` (app, headless, live workspace with the controlled Claude Code child): automatic sends with no
  click and each stop rule (every step ticked, ending the run so that a later stop after an owner's message gets Send only;
  the cap; a failed turn; a session you stopped; Take back), revoking "Keep going" under the workspace grant recorded as a
  stop for that session, no automatic send when the latest plan was written by a session Constellate did not start
  (unreadable, which ends the run, and readable, which keeps Send only; the test hands the window the outside bytes, since
  no reader in the app reads them), and the general default recorded once and not again after a revocation, across a
  reopened window.
- `AppSettingsTests` (app): the settings catalog and store (round trip, defaults, environment override, unknown keys
  ignored, no environment variable for the general permission) and the panel built from them.
- `ClickFollowsTabTests` (app, headless; 7 December, replacing `ClickSettingTests`): the "Click opens" choice is gone and the tab
  you are on decides. With the Conversation tab showing and the panel open, a click on a file, a check, a delivery, a reply,
  your message, an Overseer message, the session or a proposed rule revision takes the chat to the row where it begins; a rule
  with no chat row leaves the chat where it is and says so; with the Inspector tab showing or the panel folded the chat does
  not move.
- `OverseerStandingTests.KeepGoingAndTheWorkspacePermissionCountTowardOneCapPerSession` (7 December): one cap per session.
  The workspace permission counts every message the Overseer sent a session by itself, under the session's own "Keep going"
  and under the workspace permission, from the session's recorded commands, against "Messages per session"; a session whose
  "Keep going" ended at its cap is not given a fresh count by the workspace permission. A "Keep going" the owner gives again
  for one session stays the owner's own new word with its own count, as `OverseerPlanTests` has it. Each message's ordinal
  stays its place under its own permission, as the ledger requires; the caption, the Inspector and the Timeline show the
  session's count up to that message ("2 of 2 for this session" after one "Keep going" message), derived from the ledger.

## Not in this change

- Permissions 2 to 7 of the design (ask for the checks, answer "shall I continue?", retry, start the next session, quiet
  hours, tell me). They are written down in the design with their caps and risks; none is built.
- A cap in money. Messages are the cap that can be enforced today.

## Limits

- Why a run ended under the workspace grant is held in the window only: after a reopen, a run that ended because a
  message was not confirmed or could not be sent, a turn failed, every step was ticked or the plan could not be read starts
  afresh from the session's latest stop (the cap and a session stop are read from the ledger and hold), and no ledger write
  is added for it.

## Amended 8 December: no limit on messages, an alert instead

The owner, after the final take of 8 December (docs/reviews/2026-12-08-final-take.md, problem 2): "no limit on messages.
and if a lot are needed we can raise an alert with the user". The window changed; the contract did not.

- "Messages per session" is gone from Settings. A grant and a "Keep going" are given with the most follow-ups the ledger
  records under one permission (`OverseerPlanFollowUp.MaxCap`, 10), and the Overseer stops sending to a session and asks
  the owner when three follow-ups in a row bring no new tick in PLAN.md, or when those ten are used. It says so in the
  session's Conversation and under the header, with **Continue**, the owner's click, which gives that session a new
  standing permission as "Keep going" does (its messages carry it, `standing: true`, no `grant`), and **Take over**,
  which opens the chat at its message box. The run log has `overseer/stop` with the reason (`no progress` or
  `many follow-ups`), `overseer/alert`, `overseer/continue` and `overseer/take-over`.
- Sessions are told at launch to tick each step in PLAN.md as they finish it (`ClaudeBriefOptions.PlanPolicy`). The
  follow-up's fixed words are unchanged: they are the contract's (`OverseerPlanFollowUp.Compose`), checked against each
  recorded message, so a sentence added there needs a contract amendment with a version for the messages already recorded.
- Not changed: the ledger still bounds one permission to ten messages (`SceneEventValidation`: `ordinal` 1 to `cap`, `cap`
  1 to 10) and takes one permission per session under a workspace grant. Sending without any stop at all would need that
  bound lifted in the contract; until then the Overseer asks the owner after every ten.
- The window's caption for a message the Overseer sent is now "message n for this session", with no "of N". The
  contract's own text (`src/Constellate.Contracts/Ledger.md`, about line 781) still says "· n of N" until the owner amends it.
- Every coding session's launch now also says to look the rules up again before each step (`LookUpAgainPolicy`), so
  items approved after it started reach it as deliveries (tool returned) and the Overseer's next follow-up quotes them
  (problem 6 of the final-take review).
