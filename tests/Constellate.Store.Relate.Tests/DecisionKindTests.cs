using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Neo4j.Driver;
using Xunit;

namespace Constellate.Store.Relate.Tests;

/// <summary>
/// W4: an item said in the chat is proposed with its kind, waits for the person's approval in the composer, and is then
/// read with that kind. A store written before kinds existed reads every item as a rule and is not rewritten.
/// </summary>
public sealed class DecisionKindTests
{
    private const string Key = "testing.style";
    private const string Said = "I like DRY, KISS and SRP, with unit tests for each part and an integration test for the whole.";
    private const string Approved = "DRY, KISS and SRP; unit tests for each part and an integration test for the whole.";
    private static readonly SessionRef Chat = new("checkpoint-lab", "live-1");
    private static readonly SessionRef Later = new("checkpoint-lab", "live-2");

    [Fact]
    public async Task APracticeProposedForANewKeyWaitsAndTheApprovedSentenceIsKeptAsThatPractice()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await Start(fixture, Chat.Session);

        var proposal = await fixture.Store.ProposeRevisionAsync(Chat, Key, Said, [], DecisionKind.Practice, default);
        Assert.Equal((Said, "agent-inferred", "proposed", false, "practice"), (proposal.Text, proposal.Basis, proposal.State, proposal.IsHead, proposal.Kind));

        // It waits: nothing is kept, so nothing is listed or given to a session.
        Assert.Empty(await fixture.Store.ListDecisionsAsync(null, default));
        Assert.Equal(MindStoreError.NotFound, (await Assert.ThrowsAsync<MindStoreException>(() =>
            fixture.Store.ReadDecisionAsync(Chat, Key, default))).Error);
        Assert.Equal(new[] { "practice | heads 0 | expected <none>" }, await Shape(fixture.Driver));
        var recorded = await Proposal(fixture, proposal.Id);
        Assert.Equal("""{"key":"testing.style","kind":"practice"}""", recorded.GetProperty("Decision").GetRawText());

        // A second proposal for the same key while it has no head also waits. Its kind is not recorded: the key keeps its own.
        var second = await fixture.Store.ProposeRevisionAsync(Chat, Key, "Another wording.", [], DecisionKind.Preference, default);
        Assert.Equal(("practice", false), (second.Kind, second.IsHead));
        Assert.Equal("""{"key":"testing.style"}""", (await Proposal(fixture, second.Id)).GetProperty("Decision").GetRawText());
        Assert.Empty(await fixture.Store.ListDecisionsAsync(null, default));

        // Only the composer approves. The person's sentence is kept word for word, as the first head of a practice.
        var kept = await StoreBehaviorTests.Approve(fixture, proposal.Id, "words-1", Approved);
        Assert.Equal((proposal.Id, Approved, "user-stated", "approved", true), (kept.Id, kept.Text, kept.Basis, kept.State, kept.IsHead));
        var head = Assert.Single(await fixture.Store.ListDecisionsAsync(null, default));
        Assert.Equal((Key, Approved, "practice"), (head.Key, head.Head.Text, head.Head.Kind));
        Assert.Equal(new[] { "practice | heads 1 | expected <none>", "practice | heads 1 | expected <none>" }, await Shape(fixture.Driver));
        Assert.Empty(await Rows(fixture.Driver, "MATCH (:Decision {key:$key})-[:HEAD]->(:Revision)-[:SUPERSEDES]->(r) RETURN r.id AS id", new { key = Key }));

        // A later session receives it as a practice.
        await Start(fixture, Later.Session);
        var packet = await fixture.Store.ReadDecisionAsync(Later, Key, default);
        var given = Assert.Single(packet.Includes);
        Assert.Equal((proposal.Id, Approved, "practice"), (given.Id, given.Text, given.Kind));

        // The other waiting proposal was made before anything was kept, so approving it now is a conflict.
        Assert.Equal(MindStoreError.Conflict, (await Assert.ThrowsAsync<MindStoreException>(() =>
            StoreBehaviorTests.Approve(fixture, second.Id, "words-2", "Another wording."))).Error);
        // An identical retry of the original approval returns the original result.
        Assert.Equal(kept, await fixture.Store.ApproveRevisionAsync(proposal.Id, new("words-1"), default));
    }

    [Fact]
    public async Task WithoutAKindTheFirstProposalIsStillTheAssumptionAndAnExistingKeyKeepsItsKind()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await Start(fixture, Chat.Session);
        var assumption = await fixture.Store.ProposeRevisionAsync(Chat, "rule", "Assumed words", [], default);
        Assert.Equal((true, "rule"), (assumption.IsHead, assumption.Kind));
        Assert.Equal("rule", Assert.Single((await fixture.Store.ReadDecisionAsync(Chat, "rule", default)).Includes).Kind);
        Assert.Equal("rule", Assert.Single(await fixture.Store.ListDecisionsAsync(null, default)).Head.Kind);

        // A kind named for a key that exists is not recorded; the proposal follows the rules for an existing head.
        await StoreBehaviorTests.RegisterEvidence(fixture);
        var later = await fixture.Store.ProposeRevisionAsync(Chat, "rule", "Proposed words", [new("test-check")], DecisionKind.Practice, default);
        Assert.Equal((false, "rule"), (later.IsHead, later.Kind));
        Assert.Equal("""{"key":"rule"}""", (await Proposal(fixture, later.Id)).GetProperty("Decision").GetRawText());
        Assert.Equal(MindStoreError.InvalidInput, (await Assert.ThrowsAsync<MindStoreException>(() =>
            fixture.Store.ProposeRevisionAsync(Chat, "new.key", "words", [], "lesson", default))).Error);

        // A recorded kind for a key that exists never projects, whoever claims it.
        var forged = new SceneEvent(0, "host:forged-kind", DateTimeOffset.UtcNow, "checkpoint-lab", Chat.Session, HarnessId.Copilot,
            SceneKind.InputNeeded, Observed.Observed, JsonSerializer.SerializeToElement(new
            {
                Decision = new { key = "rule", kind = "practice" }, PROPOSED_BY = Chat.Session, SUPPORTED_BY = new[] { "test-check" },
                Revision = new { id = "revision:forged", text = "Forged", basis = "agent-inferred", state = "proposed" }
            }));
        var context = new EventContext("checkpoint-lab", Chat.Session, HarnessId.Copilot, "mind-host", Observed.Observed,
            EventCapabilities.Proposals | EventCapabilities.HostIdentity);
        Assert.Equal(MindStoreError.Conflict, (await Assert.ThrowsAsync<MindStoreException>(() => fixture.Store.RecordAsync(forged, context, default))).Error);
        Assert.Empty(await Rows(fixture.Driver, "MATCH (d:Decision) WHERE d.kind IS NOT NULL RETURN d.key AS id", new { }));
    }

    [Fact]
    public async Task AStoreWrittenBeforeKindsOpensUnrewrittenAndReadsEveryItemAsARule()
    {
        var binary = TestStore.ResolveBinaryPath();
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(root.FullName, "Constellate.slnx"))) root = root.Parent!;
        var committed = Path.Combine(root.FullName, "demo", "constellate-loop.rl");
        var before = await HashAsync(committed);
        var copy = Path.Combine(root.FullName, ".relate", "tests", "kinds-" + Guid.NewGuid().ToString("N"));
        try
        {
            Assert.Equal(0, await RelateAsync(binary, ["clone", committed, copy]));

            await using (var process = await RelateProcess.StartAsync(new(binary, copy)))
            {
                Assert.Empty(await Rows(process.Driver, "MATCH (d:Decision) WHERE d.kind IS NOT NULL RETURN d.key AS id", new { }));
                var workspace = (await Rows(process.Driver, "MATCH (s:ConstellateSchema) RETURN s.workspace AS id", new { })).Single();
                var events = await Rows(process.Driver, "MATCH (e:SceneEvent) RETURN e.sourceId AS id", new { });
                await using var store = await RelateMindStore.OpenAsync(process.Driver, new(workspace));
                var heads = await store.ListDecisionsAsync(null, default);
                Assert.Equal(new[] { ("import.checkpoint", "rule"), ("summary.format", "rule") }, heads.Select(item => (item.Key, item.Head.Kind!)));
                var session = (await Rows(process.Driver, "MATCH (s:Session {role:'Fixer'}) RETURN s.id AS id", new { })).Single();
                Assert.Equal("rule", Assert.Single((await store.ReadDecisionAsync(new(workspace, session), "import.checkpoint", default)).Includes).Kind);
                // Opening and reading wrote no kind: no migration rewrites the store.
                Assert.Empty(await Rows(process.Driver, "MATCH (d:Decision) WHERE d.kind IS NOT NULL RETURN d.key AS id", new { }));
                Assert.Equal(events.Length + 1, (await Rows(process.Driver, "MATCH (e:SceneEvent) RETURN e.sourceId AS id", new { })).Length);
            }
        }
        finally
        {
            // The clone is this test's own: removed once its process has exited. A lock still held is retried briefly.
            for (var attempt = 0; Directory.Exists(copy); attempt++)
            {
                try { Directory.Delete(copy, recursive: true); }
                catch (IOException) when (attempt < 20) { await Task.Delay(100); }
                catch (UnauthorizedAccessException) when (attempt < 20) { await Task.Delay(100); }
            }
        }
        Assert.Equal(before, await HashAsync(committed));
    }

    private static async Task Start(TestStore fixture, string session)
    {
        var start = new SceneEvent(0, Guid.NewGuid().ToString("N"), DateTimeOffset.UtcNow, "checkpoint-lab", session, HarnessId.Copilot,
            SceneKind.SessionStarted, Observed.Reported, JsonSerializer.SerializeToElement(new { Task = new { id = "resume-import" } }));
        await fixture.Store.RecordAsync(start, new(start.Workspace, start.Session, start.Harness, "recorder-" + session, Observed.Observed,
            EventCapabilities.Lifecycle), default);
    }

    /// <summary>For each proposal of the key: the key's stored kind, how many heads it has and the head the proposal expected.</summary>
    private static async Task<string[]> Shape(IDriver driver)
    {
        var (rows, _, _) = await driver.ExecutableQuery("""
            MATCH (d:Decision {key:$key})-[:HAS_PROPOSAL]->(p:LedgerProposal)
            RETURN d.kind AS kind, COUNT { (d)-[:HEAD]->() } AS heads, p.expectedHead AS expected ORDER BY p.revision
            """).WithParameters(new { key = Key }).ExecuteAsync();
        return rows.Select(row => row["kind"].As<string>() + " | heads " + row["heads"].As<long>() + " | expected " +
            (row["expected"].As<string?>() ?? "<none>")).ToArray();
    }

    private static async Task<JsonElement> Proposal(TestStore fixture, string revision)
    {
        var page = await fixture.Store.ReadEventsAsync(0, ContractLimits.MaxEventPageSize, default);
        return page.Items.Single(item => item.Event.Kind == SceneKind.InputNeeded &&
            item.Event.Payload.GetProperty("Revision").GetProperty("id").GetString() == revision).Event.Payload;
    }

    private static async Task<string[]> Rows(IDriver driver, string query, object parameters)
    {
        var (rows, _, _) = await driver.ExecutableQuery(query).WithParameters(parameters).ExecuteAsync();
        return rows.Select(row => row["id"].As<string>()).ToArray();
    }

    private static async Task<int> RelateAsync(string binary, string[] arguments)
    {
        await RelateProcess.VerifyBinaryAsync(binary);
        var start = new ProcessStartInfo(binary)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
        };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        return (await GitWorkspaceDiscovery.ProcessAsync(start, null, 1048576, TimeSpan.FromSeconds(30), default)).Exit;
    }

    private static async Task<string> HashAsync(string path)
    {
        await using var stream = File.OpenRead(path);
        return Convert.ToHexString(await SHA256.HashDataAsync(stream));
    }
}
