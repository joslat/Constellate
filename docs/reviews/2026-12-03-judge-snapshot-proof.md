# Direct Relate proof from the Windows rehearsal snapshot

3 December 2026. Clean `56e50d2ce5e9161689933403034a9f8556ba7468`
published a native Windows x64 replay kit with 669 payload files. The
build manifest SHA-256 was
`4185B055F198F94D37D9631391BE9F288C9653D69C408F515838BB5D8ED19F36`.
The packaged `relate/checkpoint-proof.cypher` matched the [tracked query](../../demo/checkpoint-proof.cypher)
byte for byte, with SHA-256
`023A18CDA69DAAD9064F1E97CD27D40793F0EA773FA6E91947EB842DC761028B`.
The seven public Story inputs were unchanged. Both independent reviews
accepted the exact Windows source and relocated artifact for this rehearsal.

## Commands and results

After relocation outside the repository, the replay verifier and both
notice verifiers exited 0. The authored replay reported 21 events, the
recorded replay reported 22, and the notice checks passed 5/5 for Relate
and 18/18 for Copilot. The recorded replay source was the curated public
recording. Each new replay store was closed before cloning.

```powershell
pwsh -NoProfile -File tools/release/Test-ReplayKit.ps1 -KitDirectory $kit -ManifestSha256 $manifestHash
pwsh -NoProfile -File tools/release/Test-ReplayKitRelateNotice.ps1 -KitDirectory $kit -ManifestSha256 $manifestHash
pwsh -NoProfile -File tools/release/Test-ReplayKitCliNotice.ps1 -KitDirectory $kit
& $relate clone $closedStore $snapshot
& $relate query (Get-Content (Join-Path $kit 'relate/checkpoint-proof.cypher') -Raw) --database $snapshot --read-only --jsonl --no-agent-mode --timeout 15s
```

With the pinned Relate 1.0.1 CLI, both clones and both direct PowerShell
reads exited 0. The recorded clone returned exactly one row, and the
authored clone returned zero rows. Both `.rl` paths contained spaces.
The equivalent `RUN.md` command in Git Bash on Windows exited 0 and
produced byte-identical stdout for the recorded snapshot. Its stderr
contained Relate's telemetry advisory. The kit, source directories and
both snapshots retained their before-and-after file inventories and hashes.

```json
{"approvedBy":"you","approvedInstruction":"The importer must save each row and its checkpoint together.","controlFile":"SummaryExport.cs","controlRule":"summary.format","correctedFile":"ImportBatch.cs","correctedRecipient":"Fixer","deliveryBasis":"tool returned","earlierRuleRecipients":["Importer","Proposer"],"missingAfter":[],"missingBefore":[17],"rowsAfter":24,"rowsBefore":23}
```

The query follows relationship records in one workspace. The failing check
reaches the Importer's artifact and earlier revision receipt. The passing
check reaches the Fixer's artifact and receipt of the approved revision,
which points to the human sentence. The earlier-rule recipients lacked a
recorded receipt of that approved revision. The Control columns show the
separate rule receipt and its artifact. A claim that Control's source file
remained unchanged requires the separate live digest evidence.

The proof expects the live recording's roles. The authored design preview
uses different roles and continues to pass its own keyless replay. A
separate rehearsal with the Fixer's receipt removed also gave zero rows.
Check that the result contains one complete row with `deliveryBasis`
equal to `tool returned`. Relate can exit 0 with an empty result.

The retained verification and raw receipts are under the ignored
`.relate/judge-proof-20261203/` directory. `verification.json` records the
authored and recorded clone hashes. `relocated-path.txt` locates the
reviewed kit. The [demo runbook](../tracks/H-demo-and-submission.md#the-graph-in-the-video)
has the command for the retained recorded clone.

## Release status

This run used native Windows and made no external model calls. It tested
the query directly on a recorded `.rl` using the packaged Relate CLI.
The final H4 snapshot follows freeze and a fresh H10 recording with human
composer approval. Repeat the proof on that reviewed snapshot before
publication. Final packaging, another native platform and fresh-person
acceptance remain open.
