# Questions to try

Paste `briefing.md`, then one question. The right-hand column is the row a correct answer must contain
(from `demo/README.md`; the same rows come out of the queries in `demo/queries/`).

| # | Ask your agent | A correct answer contains |
| --- | --- | --- |
| 1 | Which sessions received only a rule that was later replaced, and what did they make? | The `Importer` session was given the old `import.checkpoint` rule ("Before saving each row, durably advance the checkpoint cursor ...") and made `ImportBatch.cs`; its check failed with 23 rows and row 17 missing. The `Proposer` session holds the same old rule and made no file. |
| 2 | Why did the import check pass, and whose words is that rule? | The passing check ran against `ImportBatch.cs` made by the `Fixer` session: 24 rows. The `Fixer` was given the current revision, basis `user-stated`, said by `you`: "The importer must save each row and its checkpoint together." |
| 3 | Which rule did the Control session receive? | `summary.format`, and the Control session made `SummaryExport.cs`. |

The graph is read-only, so no question can change it. Question 3 is the control: that rule was never replaced.

Question 1 said "worked from a rule" until 6 December; the recorded session in [transcript.md](transcript.md) was asked
with that earlier wording. The store records that a session received a rule, not that it worked from it.
