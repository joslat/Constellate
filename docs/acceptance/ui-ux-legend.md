# Before the five-task usability check

Constellate shows which shared instruction each coding session received, what file it made,
and which checks ran against that file. It helps you see what changed and where a change came from.

The importer is the small demo program that saves rows and a resume position. The recovery
check deliberately stops it, then measures whether any row was lost. This is demo code;
Constellate records its sessions, instructions, file versions and results.

- **Instruction / rule:** shared guidance a session can request. A revision is one version of its words.
- **Assumption:** agent-proposed guidance. A proposal is not an explicit human approval.
- **Said by you / Recorded approval:** the ledger attributes the instruction to a human
  composer answer. Opening an item in history never approves it.
- **Session:** one coding chat or run. A recorded delivery says the tool returned an instruction; it does not prove that the model used it.
- **File / check:** an observed file version and a measured result linked to it. A result does not prove model causality.
- **History:** the selected earlier moment. It is read-only. Saved checkpoint history does not resume the old generation tasks.
- **Not reported:** the app has no observation for that fact. It is not zero or permission.

Open the saved history with the verified Windows rehearsal candidate `c434a89`
from the Constellate folder in PowerShell.

```powershell
Set-Location C:\git\Constellate
& ./.relate/freeze-corrected-c434a89-20261203/history/04-saved-history-viewer/Constellate.SavedHistoryReview.exe show (Resolve-Path ./.relate/takeover-20261202/j11-canonical-private.json).Path
```

Try these five tasks without hints. The viewer is read-only.

1. Find the current importer rule.
2. Distinguish the pending proposal from the approved rule.
3. Identify the unaffected control and the stale work.
4. Follow the passing result to the human sentence.
5. Switch Workspace → Timeline → Memory → Workspace and check whether your context stays with you.

For each task, report what you found, where you had difficulty or needed help, and how long it took.
If you have used this version or seen this story before, mention that too. The fresh-person
release check is separate.
