# C15 Claude lifecycle and source capture

17 November 2026. B10 predecessor is accepted; previous turn made authoritative progress:
Main969c687 Windows1766/0/0/build/replay/297stable hashes plus both reviews; metadata ad61d42
is clean. The resumed goal controller now reports active. No user build approval is missing.

Root and the Track C author are auditing the actual owned C14 stream, existing registration/
event/receipt/snapshot code and fixture interfaces. No actual model call, build, test, UI launch,
reference-project action or global preference change has occurred in this C15 audit.

Root runs installed `claude.exe --help` only: exit0, supported named builtin tools, manual/no-prompt
permissions, restricted/strict MCP and per-run settings. This is CLI metadata, not a model run.
The retained C14 structural audit finds GUID UUIDs on all six sampled frames, native timestamps
only on assistant/user frames and no parent tool scope. No IDs/text/credentials are printed.

[CO1/CO2](../contract-decisions-cli-observations.md) propose raw-only CLI receipt observations
and exact owned process-exit provenance while preserving the existing Native and authority
rules. Correctness/design review and implementation remain pending. The author is narrowing
the actual file-capture seam before Root records its implementation brief.

Official [permission rules](https://code.claude.com/docs/en/permissions#read-and-edit) use Read
and Edit patterns for file paths; a path-specific Write rule does not match. Use role-specific
Edit patterns with only intended builtins available, per-run settings and normal manual
permissions. [Programmatic runs](https://code.claude.com/docs/en/headless) provide JSONL frames;
these docs describe the route, while actual installed-runtime capture still needs verification.

Next: finish source/scope audits, review CO1/CO2, implement the bounded recorder with meaningful
tests, run its owned actual Claude source capture, inspect generated source before execution,
then integrate with the existing first-loop cohort. C15 is active, not complete. Full portable
B7, actual human composer/live story and native/manual UI remain open. GitHub Actions is optional.

## CO1/CO2 executable contract accepted

Both scope reviews close after correctness clarifies the trusted-recorder (run,ordinal)
invariant and exact byte slice (exclude LF, retain CR/EOF, no re-encoding). The pre-adoption
policy freeze is76762A6224A28B6E4C6FAF2816A657892035CB33026E7771E501BD3908005D79.
Both executable correctness and design/privacy reviews close with no required findings on:

- SceneEventValidation.cs: A13C683239DDA6BB313D7C801C75966656E69A326E524F0F2067C1097DC10100
- CliObservationValidation.cs: 0122849AD3E8CFBE0C13D7FD7E520AAF22027782AC8503307DB27FEE7F057605
- Ledger.md: FC52E2163217BEDDD30B63BFC64B3D98F8EF49AF86F35E4ACBBAB1438367A5E1
- CliObservationContractTests.cs: 8B2FABEFCB3F2C8641C0D8D05410DDF2128E311108647D4B36B5C770A38A9AB2

```powershell
dotnet test tests/Constellate.Contracts.Tests/Constellate.Contracts.Tests.csproj --configuration Release --no-restore --logger 'trx;LogFileName=cli-contracts-v1.trx' --results-directory .relate/claude-capture/contracts-v1 --logger 'console;verbosity=minimal'
```

Original command terminates exit0:237passed/0failed/0skipped, including68new cases. Root parses
all237individual outcomes and four pre/post/current source hashes: all agree. Artifacts/source
copies/log/TRX/exit/compact verified-results.json remain ignored in the unique directory above.
The evidence serializer is corrected to use a scalar exit string rather than PowerShell's
extended Get-Content metadata; no product test is repeated. Reviewers ran no tests or processes.
This accepts the structural amendment, not actual frame immutability, process settlement,
source capture or a new full-solution total. Those remain producer/integration obligations.

The [concrete C15 brief](../tracks/C-claude-capture-increment.md) records the fixed role workspaces,
permissions, exact-byte source proof, production bridge-lifetime gap and App capability/evidence
adaptation. Track C can implement its owned source/tests after the protected contract handoff.
Root owns the production bridge and App/shared integration. No actual new model run occurred.

## CO3 primitive wire handoff

Both scope reviews close after requiring atomic publication of BOTH signal files through a
closed private temporary file and non-overwriting rename. Pre-status policy freeze is
F4D416634E66C00AF2383F8727FADF3B5C1EBFEC9F1AEFD19E8629B2052A27D2. Both executable wire reviews
close with no required findings on CliBridgeLifetime.cs SHA
C9A4EAF46F05DA46011010D319EDAD19AD50655C559F241A7ACCD631524B97AA and CliBridgeContractTests.cs
SHA184001C96E935E0FB2154691D526DA1953FE722C677035A5E6B5B5E57998FBEF.

```powershell
dotnet test tests/Constellate.Contracts.Tests/Constellate.Contracts.Tests.csproj --configuration Release --no-restore --logger 'trx;LogFileName=bridge-contracts-v1.trx' --results-directory .relate/claude-capture/bridge-contracts-v1 --logger 'console;verbosity=minimal'
```

Original command terminates249passed/0failed/0skipped, exit0. Root verifies all249individual
outcomes and both pre/post/current hashes unchanged. Unique source copies/TRX/log/exit/compact
verified-results.json remain in the ignored directory above. Twelve new tests prove shared
shape/required fields/type/privacy, not operational ownership or valid native identity. Host
producer, recorder consumer, actual positive-process/MCP handoff and source qualification remain
unverified. No new full-solution total, model or UI run is claimed. Full portable B7 stays open.
