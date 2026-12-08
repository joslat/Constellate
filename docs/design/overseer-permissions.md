# The Overseer's permissions: what it may do for you, and where you say so

Written 7 December 2026, after the owner asked for a standing permission per workspace and in general, in a
configuration panel, and asked whether the permissions should be finer. This page is the design; what is built is
marked.

## The leash, in four rules

1. **Only you give or take back a permission.** No agent has a tool that grants one, and the Overseer cannot grant
   itself anything. Every grant and every revocation is recorded in the workspace's ledger, with where it came from.
2. **A permission is narrow, bounded and visible.** It names what may be done, how often, and for which sessions. While
   one is in force, the screen says so, with the way to take it back next to it.
3. **Some things are never delegated.** The Overseer never approves a rule or a practice (your sentence becomes the
   rule, word for word, and only you approve it), never answers a tool's permission prompt, never pushes, publishes,
   deletes or spends money beyond the cap you set, and never writes to a session Constellate did not start.
4. **It stops by itself.** A failed or interrupted turn, the plan's last tick or your revocation ends a run of
   automatic messages, and the screen says which one did. When a lot are needed (three follow-ups in a row with no new
   tick, or ten follow-ups), it stops and asks you, with Continue or Take over (8 December; before, a cap ended the run).

## Where a permission is given: three levels

| Level | Where you give it | What it covers | State |
|---|---|---|---|
| Session | The Overseer card of one session: "Keep going until every step is ticked" | That session, with no limit on messages; it asks you after three follow-ups with no new tick (8 December; before, at most 5) | Built (6 December) |
| Workspace | Settings → The Overseer → "In this workspace", or the Overseer card | Every session Constellate starts in this workspace, with no limit on messages | Built (7 December, `lane/settings-standing`; reaches `main` after review) |
| General | Settings → The Overseer → "For every workspace" | New workspaces you open, until you change it there | Built (7 December, `lane/settings-standing`; reaches `main` after review) |

**Precedence:** the narrowest word wins. A session you stopped, or whose "Keep going" you revoked, stays stopped under a
workspace permission; a workspace where you took the permission back stays without it under the general one. The general
setting is applied to a workspace once, when it opens, and recorded there as "from your general settings", so the ledger
shows where it came from and you can take it back in that workspace alone.

## Finer permissions: what each would let the Overseer do

The question is not "may the Overseer act" but "which act". Each line is a separate switch, off by default except
where marked. The first one is what exists today; the rest are the order in which they are worth building.

| # | Permission | What the Overseer does with it | Cap | Risk if wrong | Recommendation |
|---|---|---|---|---|---|
| 1 | Keep going on the plan | When a session stops with plan steps open, sends its draft: the next step, your practices quoted, KISS/DRY/SRP and the tests asked about | No limit on messages (8 December; before, 5 per session by default): it stops and asks you after three follow-ups with no new tick, and after every ten | Wasted turns; bounded by the alert when follow-ups bring no tick | Built for a session; workspace and general levels now |
| 2 | Ask for the checks | After the last tick, asks the session to run its tests and report what passed | 1 per plan | One extra turn | Next: cheap, and closes "written but not verified" |
| 3 | Answer "shall I continue?" | When a session ends its turn with a yes/no question about continuing the plan, answers "yes, continue with step N" | Counts against 1 | A wrong yes; only for questions about the plan's own next step | Later, with the question shown to you first |
| 4 | Retry after a failure | After a failed turn (a provider error, not a refusal), sends the same message once more | 1 per failure | A loop on a broken provider; capped at one | Later |
| 5 | Start the next session | When a session ends with plan steps open and cannot go on (its context is full, or it ended), starts a new session on the same task with the plan | Sessions per workspace per day | Spend; this is the most powerful one | Later, with a spend cap in money, not only in messages |
| 6 | Quiet hours | Acts only in a time window you set (for example overnight) | — | — | Later; a condition on 1 to 5, not an act |
| 7 | Tell me | Notifies you when it acts, when it stops to ask you, or when it stops | — | — | Later; on by default when it comes |

**Never, at any level:** approve or withdraw a rule, a practice or a preference; answer a harness's tool-permission
prompt; push, publish or delete; raise its own cap; act on a session Constellate did not start; act on words a model
wrote as if they were yours.

**Caps in money, not only in messages.** Today the Overseer has no limit on messages: it stops and asks you when three follow-ups in a row bring no new tick, and after every ten (8 December). A spend cap (US$ per workspace
per day) is the right unit for permission 5 and should come with it; until then, permission 5 is not built.

## What is shown on screen

- While a workspace permission is in force: a line under the header, "Overseer · keeps sessions going in this
  workspace · from your general settings · Take back", and each automatic message in the chat captioned "Overseer ·
  sent on your behalf · under your workspace permission · message 2 for this session" (before 8 December, "2 of 5"), counting every message the
  Overseer sent that session by itself up to this one, its own "Keep going" included.
- In Settings, each switch says what it does, what it costs, and that only you can change it.
- In the ledger, each grant and revocation is a recorded fact with its level, its origin, its cap and its time, so
  the closing query can list them beside the messages they allowed.

## Settings, defined once

The settings panel follows the pattern learned from DemoBrain (read only, nothing copied): each setting is defined
once, with its key, group, title, one line of help, kind and when it takes effect, and the panel, the saved file
(`%LOCALAPPDATA%\Constellate\settings.json`) and the help text are all built from that one list, so they cannot
disagree. An environment variable can override a saved choice, and the panel says so, except for the general Overseer
permission: a setting that grants a permission is chosen in the panel only. Groups: The Overseer, Clicking
the picture (open the Inspector or the Conversation), Display.
