# Owned CLI bridge lifetime producer

17 November 2026. CO3/C15 component, based on28f0b1d. The new opt-in argv is
`dotnet <Host.dll> bridge-owned --connection-env NAME`. Existing bridge/init commands and
StdioBridge's authenticated four-tool implementation are unchanged.

The wrapper validates the exact connection.json leaf in a real private standard-cli-GUID run,
current-user-only directory permissions and exact self-ignore bytes. A persistent exclusive
bridge-owner.lock prevents concurrent/reused attempts, including an interruption before signal
publication. Both lifetime signals use complete private CreateNew/flush/close/no-overwrite
rename. The start names THIS process's PID and UTC creation ticks. Completion's Disposed flag
is positive only after the original bridge method returns through its async disposal. False
or absent ACK is not physical exit. Metadata contains no bearer, endpoint, words or tool results;
stdout remains exclusively MCP. A metadata write/rename failure remains failure, never success.

The consumer must bind its original in-process launch and private run, validate bounded final
records, acquire the matching original process creation/handle and retain/join its original
exit task. JSON, directory spelling, stdout, cancellation and a stop request alone confer no
ownership or exit proof. Native code, ACK and owner stop are separate facts. Consumer/source
capture and App integration remain C15 obligations. This path check is not an OS sandbox or
protection from an adversarial concurrent filesystem.

Two independent correctness and design/privacy reviews close with no required findings at:

- Program.cs: C6F81E30F62A2CA10803AE0BA10D74B2592EA0C822BFBDBC81ADA8DC7AD1276C
- OwnedStdioBridge.cs: 727AFD063F21121442898774BB5DA48CB162DFA6ADB4B5F34196105EE5A97EE0
- OwnedBridgeProducerTests.cs: 1473D73F17A7A87E6EA70CB9BEDA824F0934504348A9D830C631C5E46495D441
- StdioBridgeTests.cs: EE13145E4BF92148F3EA05F4C19517B5339918968474DF1193618A1C53C68040

The reviews cover private/fresh ownership, original bridge reuse, atomic bounded publication,
failure/ACK semantics, source privacy, old route compatibility and meaningful tests. Reviewers
execute no code or process probes. Initial v1 is compile-only CS9124 in a test fixture; changing
its property to computed fixes the duplicate constructor capture. V2 executes30/23passed/7failed:
new tests wrongly expect IOException for policy InvalidDataException. Assertions are corrected
to distinguish policy from actual I/O failures; production is unchanged. Original v3 (1230)
then verifies30passed/0failed/0skipped. Original full v4 (22953) verifies236passed/0failed/0skipped
in1m08s. All four pre/post/current source hashes agree for both green runs; Root parses every
individual outcome and saved exit independently. Both original operations are terminal.

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj --configuration Release --no-restore --filter 'FullyQualifiedName~OwnedBridgeProducerTests|FullyQualifiedName~StdioBridgeTests' --logger 'trx;LogFileName=host-owned-bridge-v3.trx' --results-directory .relate/host-owned-bridge-v3 --logger 'console;verbosity=minimal' --blame-hang-timeout 2m --blame-hang-dump-type none
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj --configuration Release --no-restore --no-build --logger 'trx;LogFileName=host-owned-bridge-v4.trx' --results-directory .relate/host-owned-bridge-v4 --logger 'console;verbosity=minimal' --blame-hang-timeout 2m --blame-hang-dump-type none
```

Unique v1-v4 logs/TRX when executed/exit/source copies/manifests and v3/v4 verified-results stay
ignored beneath this Host worktree's .relate directory. Actual owned child/MCP/EOF tests verify
the exact Process returned by Start, matching PID/creation, four tools, bound read, joined exit,
empty diagnostic streams and positive matching ACK. Producer tests cover private complete
metadata, serving fault, stale/concurrent/conflicting signals, bad shape/access/reparse and
no overwrite/decoy change. No model call, new whole-solution total, actual four-session story,
native/manual UI or portable release claim is made. C15 and full portable B7 remain open.
