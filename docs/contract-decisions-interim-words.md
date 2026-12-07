# What the agent said while it worked

7 December 2026. Taken under the delegation of contract amendments (16 November), for the owner's question while looking
at the live walkthrough: "some things do not appear on the chat, does it show the responses from the coding agent?
properly or are we missing something in the chat window?" Built on `lane/chat-bubbles`, from `main`; it reaches `main`
only after the full app tests pass and an agent that did not write it has checked it.

## What was missing

Per turn, the owned Claude Code process recorded only the turn's final `result` text, as the reply (`TurnEnded`,
`claude-reply:<turn>`, in `ClaudeBriefSession.CompleteResultAsync`). The words Claude writes between its tool calls ("I'll
read the rule first…", "Steps 1 and 2 are done, now…") arrive as text blocks of its assistant messages during the turn, and
were not recorded. The Conversation therefore showed a turn as tool-call rows and one final message. A failed or interrupted
turn has no reply text, and still says "reply text unavailable".

## What changes

1. **A new event, `InterimWordsObserved`.** One text block of one top-level assistant message of the active turn, exactly
   as written: `{"Interaction":{"id":"claude-words:<turn>:<frame ordinal>:<block index>","author":"claude-code","text":"…","at":"…"}}`,
   observed, in the session, by Claude Code. `<turn>` is the 32 lowercase hex digits of the turn's input UUID, the same
   UUID that names its reply. The event's source is the Interaction id; `InterimWordsEvent.Identity` makes it and
   `InterimWordsEvent.IsIdentity` reads it back. The contract requires a session, a harness, a time, the closed Interaction,
   `at` equal to the envelope time, the source equal to the id, and an author other than `you`. It projects with the
   `Words` capability, as a reply does.
2. **The recorder records it only when replies are captured.** `ClaudeBriefRun` reads the text blocks of each top-level
   assistant frame of the active turn (the brief's turn, or a follow-up whose input echo was recorded), after the native
   initialization, with the reply's bounds: nonblank, at most 8,000 UTF-16 code units, no NUL. Words that come in a frame
   with a tool call are recorded at once, before the call. A frame of words alone may be the turn's result, so it is held
   until the next frame of the turn shows it was not, or until the result: a block that equals the result word for word is
   the reply and is not recorded twice; any other is recorded before the reply. Words held when the process stops before
   its turn's result are recorded after it stops, at the time their frame arrived. Words held until the next frame are
   filed with their own frame's time, so when another writer records in that window they are marked "filed late" in the
   Relate line and no live motion is played for them; the record stays true, and the Timeline does not draw these words.
   A failed or error result records no reply, so its last text block is recorded as words written while working, and it
   may hold an error message the CLI wrote. A sub-agent's words
   (`parent_tool_use_id` set), blank blocks and words outside an active turn are not recorded. Nothing is summarised and no
   model is in the write path: the words are Claude Code's, as it wrote them.
3. **The host admits it from the owned process only.** `WorkspaceTaskSession` takes it after the native initialization,
   under an identity `InterimWordsEvent` made, as `claude-code`'s words, with `Words` for this kind only.
4. **The store keeps it as words the session said.** A fixed statement with parameters creates
   `(:Session)-[:SAID]->(:Interaction {id, author, text, at, interim:true})`; the event's `RECORDS` link points at the
   Interaction. An Interaction id that exists already is a conflict. Replay writes the same.
5. **The screen shows it in the chat.** The scene keeps each session's words in recorded order (`ReplayScene.InterimWords`).
   The Conversation shows them between the tool-call rows as smaller, quieter agent bubbles captioned
   "Claude Code · while working". The Timeline's words lane keeps showing only final replies and your sentences.

## Older stores

Nothing migrates and no store is rewritten. A store or recording written before this change has no
`InterimWordsObserved`; its chat shows what was recorded, and nothing is inferred for the turns. A process launched with
replies not captured records none.

## What does not change

- The reply is still the turn's final `result`, recorded once, under `claude-reply:<turn>`.
- These words are never a rule's words: no revision derives from them, an approval takes only your own words, the shared
  mind does not export them and the memory index does not read them.
- Only the host writes the ledger, with parameterized Cypher; the words travel as a parameter.

## The chat, drawn as a chat

With the same change, and at the owner's request ("can we put the chat from claude aligned to the left? and with some
margin to the right? … our messages also slight different color and aligned to the right? same with the overseer,
different color and aligned as ours … something that makes it obvious… I like to think visually"):

- The agent's messages sit on the left, at most 85 % of the width, in their own tint with a stripe of the harness's hue.
  What it wrote while it worked is smaller, in a darker step of the same tint, at most 70 % of the width.
- Yours (the task brief, the instruction for a session, your follow-ups) sit on the right in your own tint.
- The Overseer's sit on the right like yours, since it speaks on your behalf, in its violet tint with a violet dashed
  line and a violet caption, and keep the caption "Overseer · sent on your behalf".
- The Overseer's suggested reply, which nobody has sent, is not drawn as a message: it is a ghost with no fill and the
  dashed line at reduced strength, captioned "Overseer · suggested reply · not sent yet".
- Tool calls, files, checks and the resume marker are compact, centred rows between the bubbles.
- The tints are the design preview's the owner approved (`docs/design/previews/overseer-and-chat.html`), as Night tokens:
  `AgentBubbleBrush` #1d2b4a, `AgentWorkingBubbleBrush` #18233d, `YouBubbleBrush` #203a37, `OverseerBubbleBrush`
  #2e2548 and `OverseerLineBrush` #a28bf5. Body text and captions keep WCAG AA (at least 4.5:1) on each; the ghost's
  line, at six tenths, keeps 3:1 against the panel. The sides part by position and the Overseer by its line, not by
  lightness. The selection outline (two pixels in the text colour, rounded) and the current-row accent are unchanged.

## Not in this change

- Codex and Copilot sessions: their recorders do not produce this event yet. The contract does not name a harness.
- Streaming partial text: a block is recorded when its message is complete, never word by word.
- The words in the Timeline: another build is fixing the Timeline's spacing, and the words lane keeps only final replies.
