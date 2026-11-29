# M15: real capped native run refused a shortened task ID

29 November 2026, Europe/Madrid. M15 is closed after one actual Claude Code / Bitdeer GLM-5.3
attempt. Its first handover call omitted the required five-character task namespace prefix.
Strict validation refused it. Gate06 remains open; production07 and clean qualification08
have not started. No new qualification.json was created. Both independent reviewers accepted
the evidence as a failed run, with no required evidence findings.

## Observed result

- Original Root session44310 and qualifier55176 (born02:28:02.1189445Z) exited1. The same
  original wait, stdout drain and stderr drain completed before Root inspected results.
- First refusal: ordinal2, ReadProtocol / TaskMismatch, tool categoryReadHandover. Expected
  length21 UTF-16 units, actual16, common prefix0 and common suffix16. The decoded argument
  therefore equals the known expected ID without its leading five units.
- The reported model matched GLM-5.3. Only a refused prefix was retained:2 frames,
  1 semantic record admitted,0 calls/hooks admitted. These counts do not prove that no
  physical native action occurred after refusal, and do not establish whole-stream EOF.
- Child, bridge and pipes closed; start/end records exist; sentinel remained unchanged;
  domain FileWritten count0. Fixture cleanup remains unconfirmed.
- Private capture was not eligible/not attempted. The private-field analyzer was not run.
  This result does not recover or explain M13's first-write content mismatch.

The read-only source audit found no wiring defect: the full known21-unit task ID flows
unchanged through fixture, handover and strict UTF-8 stdin. Receiver equality is ordinal.
The policy already requires preserving every character and prefix, forbids key:value
interpretation, normalization and alternate IDs. The observed mismatch does not identify
whether the model, CLI or provider changed the value. No alias acceptance or automatic
repair was introduced.

## Preparation, release and verification

Sourcecc954a9 is clean in D:/cq/c16/c. It was integrated as5c67ef4 and published with
recordsad74885. Both source/component reviews accepted678/243 cases;86 earlier cost-focused
checks and9 diagnostic reproductions passed. The earlier660/18 failure remains preserved
with unconfirmed causes. The actual build was f1bae72 plus the frozen five-file diff;
full678 reused the successful9-case build. No post-commit rebuild was performed.

Both operational packet reviews accepted the fresh99-source /133-module packet. Author
admissions stayed false; Root created a separate preparation-only admission. A fresh,
non-elevated NoProfile PowerShell shell passed disposable Git initialization, symlink
creation/read/deletion and durable create/flush/read. Short TEMP/TMP paths were reapplied.

The actual manifest passed the strict private ownership, eight-input, permission and
seven-field CostControls inspection before Root published the separate two-field grant.
The client request was US$0.25,8 turns,8192 output tokens and an assumed131072-token context.
These are client controls, not proof of a provider billing cap or enforcement.

Root created a private pending grant, durably flushed/closed it, hashed the closed pending
file and then moved it without overwrite. No observer read, stat, hash or enumeration of
the grant/model root occurred until the original outer driver was terminal. M14 remains
closed; no original evidence was overwritten. The new packet was used once and exhausted.

Root verified99 current/canonical source inputs,133 outputs,21 own module copies,
18 prerequisite receipts plus final component reviews, and five frozen scope/reservation
records. Both final failure-evidence reviews independently reconciled these facts.

| Record | SHA256 |
|---|---|
| Actual manifest | 6DA5B623FD1C6C1522FE1EA93D70BA7F9E64F4C5407BA83E319FB7D907A3D7DB |
| Actual inspector receipt | 73323B5AE0E9C2AE502C064E3848AC401129580A83F3F3604B03139D1379E36D |
| Root terminal proof | 95AFBBD999B2B84E9927131AE0FD9CC589722A8996EECBF75BA43D04A23B2962 |
| Schema metadata | 0662DAF4CFE0C5BC56718E6F3EC7A6B006834FD11831BC641283C69C30DB14A9 |
| Status metadata | C4476A4964CEE84B385E00F77C4416F5C2B5C576C76038E557E9B5EABD50F566 |

Metadata-only joint trace: [M15](../acceptance/evidence/2026-11-29-c9-m15.json).
Private operational evidence: D:/cq/c16/e/native-cost-capped-observation-15.
Actual command: `pwsh -NoProfile -File D:/cq/c16/e/native-cost-capped-observation/Invoke-NativeCostCappedObservation15.ps1 -AdmissionFile D:/cq/c16/e/native-cost-capped-observation/root-preparation-admission-15.json`.

## Spending and next work

The user approved useful attempts under a shared remaining US$5 allowance. Root reserved
US$2 before preparation. One actual model attempt has now occurred; the provider charge is
not reported. The hold remains and the remaining allowance is quarantined. This does not
mean US$2 was charged. Root asked only for the Bitdeer US-dollar amount around03:31 Madrid,
never an API key or another routine approval. No further paid attempt starts without
reconciled headroom. The original allowance snapshot167E20F8 was preserved before the
post-terminal updateBE648069.

Both reviewers consider explicit JSON-string-only task framing a reasonable bounded
repository experiment. It is a hypothesis, not a confirmed fix: retain the same canonical
ID, strict receiver equality and ordinary defaults; coordinate selected stdin, decode-once
policy and truthful wire-format/digest metadata. A read-only proposal is being prepared.
No framing code or new model packet has been authorized. Model effectiveness would still
need actual evidence after cost reconciliation.

No private body, native transcript, provider credential, new GUI recording, production07
acceptance, full qualification or gate pass is claimed. C9 remains5/8; overall76/91.
Final failure-review record SHA256: 99F11CF8554DD923357D0E93D2499486FC3DE3011AA81720BD299AF20ED31D81.
