using System.Text.Json;
using Constellate.Contracts;
using Constellate.Store.Relate;
using Neo4j.Driver;
using Xunit;

namespace Constellate.Mind.Host.Tests;

public sealed partial class RealLedgerFlowTests
{
    /// <summary>
    /// An owned Claude Code session records what Claude wrote while it worked (docs/contract-decisions-interim-words.md): after
    /// its native initialization, under the recorder's own identity for the words, as Claude Code's. The store keeps each as an
    /// Interaction the session SAID.
    /// </summary>
    [Fact]
    public async Task AnOwnedSessionRecordsTheWordsClaudeWroteWhileItWorkedAsSaidByThatSession()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var ct = deadline.Token;
        var root = RepositoryRoot();
        var binary = FindBinary(root);
        await using var repository = await OwnedSourceRepositoryAsync(root, ct);
        var bootstrap = new WorkspaceBootstrap("Interim words", [], [new(HarnessId.ClaudeCode, "Claude Code")]);
        await using var process = await RelateProcess.StartAsync(new(binary, repository.PathFor(".relate/interim-words")), ct);
        await using var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Bootstrap: bootstrap), ct);
        await using var host = await MindHost.StartAsync(store, new(Workspace,
            [new("controlled-interim-words", "controlled-words", "other-session", HarnessId.ClaudeCode, EventCapabilities.Lifecycle)]), ct);
        var brief = host.WorkspaceTasks.Capture("Read the rule, then write the importer.");
        using var scope = await host.OpenTaskSessionAsync(brief, ct);
        await scope.RecordAsync(LadderStarted(scope.SessionId, brief.TaskId), ct);
        var turn = Guid.NewGuid();
        SceneEvent Words(long ordinal, string text, string? id = null, string author = "claude-code")
        {
            var at = DateTimeOffset.UtcNow;
            id ??= InterimWordsEvent.Identity(turn, ordinal, 0);
            return new(0, id, at, Workspace, scope.SessionId, HarnessId.ClaudeCode, SceneKind.InterimWordsObserved, Observed.Observed,
                JsonSerializer.SerializeToElement(new { Interaction = new { id, author, text, at } }));
        }

        // Before the process reported its native session, nothing it wrote is taken.
        await LadderRefuses(() => scope.RecordAsync(Words(2, "Too early."), ct), MindStoreError.Forbidden);
        var at = DateTimeOffset.UtcNow;
        const string run = "controlled-interim-words-run";
        await scope.RecordAsync(new SceneEvent(0, SceneEventValidation.CliFrameSourceId(run, 1, SceneKind.HarnessObserved), at, Workspace,
            scope.SessionId, HarnessId.ClaudeCode, SceneKind.HarnessObserved, Observed.Observed, JsonSerializer.SerializeToElement(new
            {
                Cli = new { protocol = "claude-code-stream-json-v1", run, ordinal = 1, receivedAt = at, frameDigest = LadderDigest('1'),
                    frameBytes = 50, type = "system", subtype = "init", nativeSessionId = "native-interim" }
            })), ct);

        var first = await scope.RecordAsync(Words(2, "I'll read the rule first."), ct);
        var second = await scope.RecordAsync(Words(4, "Now the importer."), ct);
        Assert.All(new[] { first, second }, item => Assert.Equal(ProjectionDisposition.Applied, item.Metadata.Projection));
        Assert.Equal(first.Receipt, (await scope.RecordAsync(first.Event with { Seq = 0 }, ct)).Receipt);
        // Only the recorder's identity for the words, and only as Claude Code's words.
        await LadderRefuses(() => scope.RecordAsync(Words(6, "Another shape.", id: "claude-reply:" + turn.ToString("N")), ct), MindStoreError.Forbidden);
        await LadderRefuses(() => scope.RecordAsync(Words(8, "Someone else's.", author: "codex"), ct), MindStoreError.Forbidden);
        Assert.Equal(MindStoreError.InvalidInput, (await Assert.ThrowsAsync<MindStoreException>(() =>
            scope.RecordAsync(Words(10, "Mine.", author: "you"), ct))).Error);

        var (rows, _, _) = await process.Driver.ExecutableQuery("""
            MATCH (e:SceneEvent)-[:RECORDS]->(i:Interaction {interim:true})<-[:SAID]-(:Session {id:$session})
            RETURN i.text AS text, i.author AS author ORDER BY e.seq
            """).WithParameters(new { session = scope.SessionId }).ExecuteAsync(ct);
        Assert.Equal(new[] { "claude-code I'll read the rule first.", "claude-code Now the importer." },
            rows.Select(row => row["author"].As<string>() + " " + row["text"].As<string>()));
    }
}
