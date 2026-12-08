# PE2: `time-limit` covers the idle limit; the ledger's words on process exit corrected

8 December 2026. Taken under the delegation of contract amendments (16 November, [build-authority.md](build-authority.md))
with findings 10 and 11 of [the fresh-install walkthrough](reviews/2026-12-08-fresh-install-take.md), where the owner said:
"The chat loaded late and at the start it was not loading, and after there was no chat section where I or you could talk to
it." It follows [PE1](contract-decisions-process-ended.md) and changes none of its rules. Built on `lane/chat-always`, from
`integration/8dec`; it reaches `main` only after the full app tests pass and an agent that did not write it has checked it.

## What happened

PE1 left one question to the owner: whether an interactive session should keep the three-minute limit that stopped both
sessions of the walkthrough, or have "a longer limit, or one counted from the last turn". The lead agent decided it on
8 December under the owner's build delegation (recorded in [build-authority.md](build-authority.md), 8 December): an owned
process ends 15 minutes after its last turn ended with no new message, and at most 2 hours after it started. Both are
settings. The independent check of `lane/first-run` also found that `Ledger.md` still said "None of these facts records
process exit" just before the paragraph that introduces `process-ended`, which records one.

## What changes

1. **`time-limit` names either limit.** `Ledger.md` and `SessionCommandEvent.EndedAtTimeLimit` now say that `time-limit` is
   Constellate stopping the process at one of the run's time limits: its idle limit, counted from the end of its last turn, or
   its hard cap from its start. The word, the closed set (`time-limit`, `stopped`, `exited`), the payload and the store's rules
   are unchanged. The owner still records only what it saw: the run reached a limit it set and stopped the process.
2. **The sentence before the `process-ended` paragraph** now reads "Apart from `process-ended`, none of these facts records
   process exit; none records rule approval or a new rule delivery."
3. **Outside the contract, for the record.** The recorder takes an idle limit for an interactive brief
   (`ClaudeBriefOptions.IdleLimit`) and admits a hard cap up to 12 hours for one (`LongestInteractiveRun`; every other run keeps
   three minutes). `ClaudeBriefResult.IdleLimitReached` says which limit was reached; `TimeLimitReached` stays true for both,
   so the reason recorded is `time-limit` either way. The app reads both from the Sessions settings.

## What does not change

- No fact, field, stage or reason is added or removed. Stores written before this change read as before: a `time-limit` there
  was the three-minute limit.
- A turn under way is never stopped by the idle limit, and a turn's outcome is never made up. A message left without a result
  when a limit stops the process is recorded as `process-ended` with `time-limit`, as PE1 says.
- Nothing is sent by itself. The message box of the Conversation sends only when the owner presses its button, which names
  what it does (Send, Resume and send, Start session and send). Only the host writes the ledger, with parameterized Cypher. No
  model is in the write path, and no tool approves.

## Files

`src/Constellate.Contracts/Ledger.md` and `SessionCommandEvent.cs` (wording only); `src/Constellate.Recorder.Hooks/ClaudeBriefRun.cs`,
`ClaudeBriefSession.cs` and `StandardCliLaunch.cs`; in `src/Constellate.App`: `AppSettings.cs`, `LiveWorkspaceSession.Briefs.cs`.

## Tests

- `Constellate.Recorder.Hooks.Tests`: `ClaudeBriefInteractionTests.TheIdleLimitStopsAProcessOnlyAfterItsLastTurnEndedAndNeverInTheMiddleOfATurn`,
  `AnIdleLimitNeedsAnInteractionAndALongCapNeedsAnInteractiveBrief`, and the cap still reported as not idle in
  `MessagesLeftWithoutAResultWhenTheTimeLimitStopsTheProcessAreRecordedAsEndedWithIt`.
- `Constellate.App.Tests`: `AppSettingsTests` (the Sessions group, its defaults, variables and ranges, and the limits read from them).
