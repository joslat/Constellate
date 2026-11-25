# Budget facts observation after original child settlement

25 November 2026. Root-owned two-test-file F amendment within H13 qualification.
Current status: both independent reviewers accept source and native Windows/Linux
component evidence without required findings. The reviewed two-file commit is integrated;
a fresh clean full qualification is next.

## Confirmed observation and limits

The original clean94e88f2 full qualification executed all11 suites:2,886passed/1failed/
0unexecuted. Its only failure opened fixture-facts.json before caller cancellation and
received a Windows sharingIOException. App513/Host379/Store325 pass. The historical lock
owner and connection to separately observed C: exhaustion remain unconfirmed. No production
child-settlement failure is established.

That original failed JSON, every TRX/exit/stream, source/preflight/bundle and clean frozen
checkout are retained. The verified43-file failed archive is20,683,746bytes, SHA256
56FE6CE4C66CE0B3B51B010F10C76302F9EDBE3D1B0249940AA371CAD83554BA.
Original qualification JSON SHA256:
01B133356DD474189077110D20B009F116EAD8F078702FEB430FA002F4FFB0CE.
No original outcome is changed or called a pass.

## Bounded repair and deterministic regression

Only tests/Constellate.Budget.Tests/ClaudeUsageTests.cs and its controlled
ControlCliFixture/Program.cs change in an isolated F checkout. Production, owned-process
cleanup, H13 tooling, package versions and public replay inputs do not change.

The ordinary never-initialize case remains. A second variant opens the already atomically
published facts file with FileShare.None, then creates a readiness marker only after the
exclusive handle is held. It keeps that handle until the original child terminates.
The parent waits for that marker before the locked observation/cancellation sequence.

With the old ordering, ordinary passes1 and the locked variant fails1 specifically on the
pre-cancel facts read with sharingIOException. Raw RED source, TRX, error and exit1 remain
retained. This proves the live-file observation vulnerability; it does not identify the
historical holder of the original failure.

The fix moves only the Facts/PID read after cancel.Cancel and awaiting the original
OperationCanceledException. ClaudeUsageReader/OwnedUsageProcess already settle the original
exit and pipes before that cancellation propagates. The PID still comes from the same
unique controlled child facts, and AssertGone checks that exact PID. The same facts-existence
wait, cancellation, deadlines, finally-join and cleanup remain. No IO retry or arbitrary wait
is introduced, and no assertion is omitted or relaxed.

## Verification

| Scope | Native Windows | Native Ubuntu24.04.5/UID1000 |
|---|---:|---:|
| Old ordering, ordinary/locked controlled RED | 1 pass /1 expected sharing failure | Not rerun |
| Fixed ordinary/locked focused cases | 2 passed /0 failed | 2 passed /0 failed |
| Complete affected Budget suite | 247 passed /0 failed /0 skipped | 247 passed /0 failed /0 skipped |

Commands, each against its isolated exact candidate:

dotnet test tests/Constellate.Budget.Tests/Constellate.Budget.Tests.csproj -c Release -m:1 --filter FullyQualifiedName~Constellate.Budget.Tests.ClaudeUsageTests.CallerCancellationSettlesTheOriginalChildBeforePropagating --logger trx --results-directory <new-owned-evidence-directory>

dotnet test tests/Constellate.Budget.Tests/Constellate.Budget.Tests.csproj -c Release --no-build --no-restore -m:1 --logger trx --results-directory <another-new-owned-evidence-directory>

Windows full suite takes23s; Linux21s. Original exact commands/logs/exits and source snapshots
are retained privately. The native Linux source comes from the verified94e88f2 source bundle
plus exactly the same two test files, with private SDK10.0.404/TEMP/cache and no global changes.
Source pins match Windows and remain unchanged; only those two tracked paths differ.
Both focused cases occur exactly once in each full247-case result. Definition/result/execution
IDs, links and counters reconcile; stderr is empty for the terminal component commands.

The original246-case Budget suite becomes247 because one ordinary Fact is now a two-case
Theory. A later new full solution is expected to contain2,888 cases; expectation is not
execution evidence and older2,887-case runs remain correctly labelled.

## Reviews and next order

Both independent planning reviews accept the exact repair after terminal/archive preservation.
Both final independent read-only reviews accept the exact two-file source, Windows/Linux
component outcomes, ordinary/locked cases, test identities and source pins without required
findings. See [scope/order record](2026-11-25-budget-facts-settlement-plan.md).

After both final dispositions, commit only the two F files, integrate their reviewed commit
into H13's authoring candidate, verify all seven H13 source pins unchanged and combine the
two new test pins. Create a fresh clean reviewed source for the original full qualification
command once, with repeated normal-shell short-temp/Git/symlink/file-operation prerequisites.
The failed94e88f2 checkout/run remains immutable.

No new clean full qualification, new replay kit, native macOS, GUI, model/account, human/frozen
recording, fresh-person, legal clearance or release acceptance is claimed here.

Reviewed repair commita624e50902af70a57496cd7253d437951164ed76 contains only the two
allowed test files. It is fetched exactly and integrated ff-only into H13 authoring. All
seven accepted H13 source pins remain unchanged and both repair pins match. The original
failed94e88f2 source/run and user checkout remain untouched. New clean full qualification
waits for the integration record commit and fresh source/preflight; no result is inferred.
