# First live Claude checkpoint story

These are observed domain records from the accepted four-session Windows/headless run on
18 November 2026. They are separate from the authored 21 design fixture and are not a fresh
recording from the final frozen build.

The package contains all 22 Applied records from 132 originals, with original sequence gaps,
identities, timestamps, payloads, source receipts and dispositions intact. The 110 RawOnly CLI
metadata records are omitted. Only JSON container whitespace is normalized. The private complete
original and acceptance proof remain preserved; their SHA256 values and source/launch commits
are declared in manifest.json. These hashes are provenance anchors, not a public reproduction
of the private proof or an authenticity certificate for arbitrary input.

## Replay

From the repository root, the explicit recorded-input verification command is:

```powershell
./demo/replay.ps1 -Recording ./demo/recordings/first-live-claude/manifest.json -Verify -Moment Passing
```

The authored command remains `./demo/replay.ps1 -Verify -Moment Passing`.
Both commands create a fresh isolated Relate presentation store and need no API key, account,
harness or model. Verification does not initialize Avalonia or execute the captured source.
The manifest supplies the original trusted Workspace/Task/Harness configuration; it does not
invent a bootstrap event. Replay creates new receipts and recovery/export metadata and grants
no composer, tool or operational authority. Mutations remain disabled in presentation replay.

## What was observed

| Point | Original sequence | Fact |
|---|---:|---|
| Importer R1 | 18/22/36 | Supplied unsafe assumption, delivered packet, captured ImportBatch.cs |
| Control | 50/55/68 | Summary rule, delivered packet, captured SummaryExport.cs |
| Recovery failure | 70 | 23 of 24 rows; row 17 missing at the Before boundary |
| Proposed correction | 94 | Proposal supported by the failed check; head stays at R1 |
| Capture and approval | 102/103 | Exact user-approved sentence, selected by reference |
| Task-only Fixer | 104/119/130 | Fresh session receives R2 and writes the corrected importer |
| Recovery pass | 132 | 24 of 24 rows; no missing rows at the same boundary |

The correction is: **The importer must save each row and its checkpoint together.**
It was assistant-proposed and explicitly approved by the user by reference. The package does
not claim that the user physically typed the whole sentence or independently attest native
human origin. The deliberately supplied unsafe policy is part of the experiment.

The final stale query retains both the Importer and Proposer as R1 holders. The passing check
has a six-node path through its artifact, Fixer, packet and approved revision to the captured
sentence. Receipt/delivery associations do not establish model understanding or causal use.

The separately hashed acceptance proof establishes original Control 24 with unchanged bytes,
source execution, strict receipt/readback/projection checks and positive owned native/backend
closure. There is no canonical control Check in this subset. The three source files under
source-evidence/ are inert byte-identical evidence, stored as `.cs.txt` and never automatically compiled
or executed. Their hashes match the recorded artifact digests.

Claude CLI 2.1.327 reported `claude-sonnet-5-5`, configured as `sonnet` with `low` effort;
Relate 1.0.1 and the source/launch versions are recorded in the manifest. Provider/backend version,
turn completeness, model understanding and native/manual UI remain not reported. No tokens,
native streams, transcripts, private configuration, human reply sidecar, command nonces or
machine paths are included. Earlier failed attempts remain preserved privately and are not
merged into this successful story.
