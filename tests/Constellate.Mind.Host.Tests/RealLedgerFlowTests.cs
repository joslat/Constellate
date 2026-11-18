using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Runtime.InteropServices;
using System.Text.Json;
using CheckpointLab;
using Constellate.App;
using Constellate.Checks;
using Constellate.Contracts;
using Constellate.Store.Relate;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Neo4j.Driver;
using Xunit;
using Xunit.Abstractions;

namespace Constellate.Mind.Host.Tests;

/// <summary>Controlled scripted clients, real transports/store/check processes; no harness or human recording is claimed.</summary>
public sealed partial class RealLedgerFlowTests(ITestOutputHelper output)
{
    private const string Workspace = "checkpoint-lab";
    private const string TaskId = "resume-import";
    private const string ExactWords = "The importer must save each row and its checkpoint together.";

    [Fact]
    public async Task SessionlessComposerApprovesAnObservedFileEditWithoutInventingAProposer()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var ct = deadline.Token; var root = RepositoryRoot(); var binary = FindBinary(root);
        await using var repository = await OwnedSourceRepositoryAsync(root, ct);
        var (originalWords, notePath, originalNote) = await SeedImportedHeadAsync(repository, ct);

        var source = await SharedMindSourceBinding.OpenAsync(Workspace, repository.Workspace,
            repository.PathFor(".relate/mind-reads"), binary, ct: ct);
        await using var process = await RelateProcess.StartAsync(new(binary, repository.PathFor(".relate/store")), ct);
        await using var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace,
            MindDirectory: source.MindDirectory, RelateBinaryPath: binary,
            Bootstrap: new("Controlled file composer", [], []), SharedMind: source), ct);
        await store.ReconcileMindAsync(await source.CaptureAsync(ct), new(source.Identity, 0), ct);
        var initial = Assert.Single((await store.ListDecisionsAsync(null, ct)));
        Assert.Equal("imported-head", initial.Head.Id);
        Assert.Equal(originalWords, initial.Head.Text);
        Assert.Empty(await AllEventsAsync(store, ct));
        const string editedWords = "An observed file edit awaits human approval.";
        await File.WriteAllTextAsync(notePath, originalNote.Replace(originalWords, editedWords, StringComparison.Ordinal), ct);
        var checkpoint = Assert.Single((await store.ReadSharedMindStateAsync(ct)).Sources);
        await store.ReconcileMindAsync(await source.CaptureAsync(ct), new(source.Identity, checkpoint.Version), ct);
        var candidate = Assert.Single((await store.ReadSharedMindStateAsync(ct)).FileCandidates);
        Assert.Equal(MindFileCandidateState.Pending, candidate.State);
        Assert.Equal(editedWords, candidate.ProposedText);
        Assert.Equal(initial.Head.Id, candidate.ExpectedHead);
        Assert.Empty(await AllEventsAsync(store, ct));

        await using var host = await MindHost.StartAsync(store, Options(), ct);
        var composer = new ComposerService(store, Workspace, HarnessId.None);
        const string humanWords = "  Save café 🧭 rows and checkpoints together.\r\nKeep this exact line.  ";
        var capturedAt = DateTimeOffset.UtcNow;
        var approved = await composer.ApproveAsync(candidate.Id, "file-human-words", humanWords, capturedAt, ct);
        Assert.NotEqual(candidate.Id, approved.Id);
        Assert.NotEqual(initial.Head.Id, approved.Id);
        Assert.Equal(humanWords, approved.Text);
        Assert.Equal("user-stated", approved.Basis);
        Assert.True(approved.IsHead);
        var records = await AllEventsAsync(store, ct);
        Assert.Equal(2, records.Count);
        Assert.All(records, record =>
        {
            Assert.Null(record.Event.Session);
            Assert.Equal(HarnessId.None, record.Event.Harness);
            Assert.Equal(Observed.Observed, record.Event.How);
            Assert.Equal("committed", record.Receipt.State);
            Assert.Equal(ProjectionDisposition.Applied, record.Metadata.Projection);
        });
        var approval = Assert.Single(records, record => record.Event.Kind == SceneKind.InputAnswered);
        Assert.Equal(candidate.Id, approval.Event.Payload.GetProperty("Candidate").GetProperty("id").GetString());
        Assert.False(approval.Event.Payload.TryGetProperty("PROPOSED_BY", out _));
        Assert.False(approval.Event.Payload.TryGetProperty("SUPPORTED_BY", out _));
        Assert.Equal(ExportStatus.Succeeded, approval.Metadata.Export);
        Assert.Equal(approved, await composer.ApproveAsync(candidate.Id, "file-human-words", humanWords, capturedAt, ct));
        var retried = await AllEventsAsync(store, ct);
        Assert.Equal(records.Select(record => record.Receipt), retried.Select(record => record.Receipt));
        Assert.Equal(records.Select(record => SceneEventJson.Serialize(record.Event)),
            retried.Select(record => SceneEventJson.Serialize(record.Event)));
        Assert.Equal(approved.Id, Assert.Single(await store.ListDecisionsAsync(null, ct)).Head.Id);
        var state = await store.ReadSharedMindStateAsync(ct);
        Assert.DoesNotContain(state.FileCandidates, item => item.State == MindFileCandidateState.Pending);
        var originalClaim = Assert.Single(Assert.Single(state.ImportedClaims).Claims.Revisions);
        Assert.Equal(originalWords, originalClaim.Text);
        Assert.Equal("approved", originalClaim.State);
        var (invented, _, _) = await process.Driver.ExecutableQuery(
            "MATCH (n) WHERE n:Session OR n:Harness OR n:Check RETURN count(n) AS count").ExecuteAsync();
        Assert.Equal(0L, Assert.Single(invented)["count"].As<long>());
        var (revisions, _, _) = await process.Driver.ExecutableQuery("MATCH (r:Revision) RETURN count(r) AS count").ExecuteAsync();
        Assert.Equal(2L, Assert.Single(revisions)["count"].As<long>());
        var (derivations, _, _) = await process.Driver.ExecutableQuery(
            "MATCH (r:Revision)-[:DERIVED_FROM]->(i:Interaction) RETURN r.id AS revision,i.id AS interaction,i.text AS text").ExecuteAsync();
        var derivation = Assert.Single(derivations);
        Assert.Equal(approved.Id, derivation["revision"].As<string>());
        Assert.Equal("file-human-words", derivation["interaction"].As<string>());
        Assert.Equal(humanWords, derivation["text"].As<string>());
        var published = await source.CaptureAsync(ct);
        Assert.Equal(humanWords, Assert.Single(published.Observed.Revisions, item => item.Id == approved.Id).Text);
        Assert.Equal(originalWords, Assert.Single(published.Observed.Revisions, item => item.Id == initial.Head.Id).Text);
        var scene = ReplayDocument.FromRecordedEvents(records).At(records[^1].Event.Seq);
        Assert.Equal(approved.Id, scene.Heads["import.checkpoint"]);
        Assert.Equal(humanWords, scene.Rules[approved.Id].Text);
        Assert.Empty(scene.PendingProposals);
        Assert.Empty(scene.Sessions);
        Assert.Null(scene.Rules[approved.Id].Proposer);
        output.WriteLine("Controlled in-process None composer: exact words, fresh result, immutable retry and same-source publication.");
    }

    [Fact]
    public async Task CleanGitCloneRestoresPublishedWordsAsImportedHistoryForAFreshMcpClient()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        var ct = deadline.Token; var root = RepositoryRoot(); var binary = FindBinary(root);
        await using var repository = await OwnedSourceRepositoryAsync(root, ct);
        var (originalWords, notePath, originalNote) = await SeedImportedHeadAsync(repository, ct);
        // Exercise the real portable setup before export/commit, including the writer-sidecar exclusion.
        await InitializeCloneWorkspaceAsync(repository, output.WriteLine, ct);
        const string humanWords = "  Preserve café 🧭 rows and checkpoints.\r\nKeep exact cloned words.  ";
        const string interactionId = "clone-human-words";
        var capturedAt = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(5.5));
        MindGraph published; Revision approved; string originalSource; string[] originalEventIds;
        {
            var source = await SharedMindSourceBinding.OpenAsync(Workspace, repository.Workspace,
                repository.PathFor(".relate/mind-reads"), binary, ct: ct);
            originalSource = source.Identity.SourceId;
            await using var process = await RelateProcess.StartAsync(new(binary, repository.PathFor(".relate/store")), ct);
            await using var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace,
                MindDirectory: source.MindDirectory, RelateBinaryPath: binary,
                Bootstrap: new("Clone source", [], []), SharedMind: source), ct);
            await store.ReconcileMindAsync(await source.CaptureAsync(ct), new(source.Identity, 0), ct);
            await using var host = await MindHost.StartAsync(store, Options(), ct);
            await File.WriteAllTextAsync(notePath, originalNote.Replace(originalWords, "Observed edit before clone approval.", StringComparison.Ordinal), ct);
            var checkpoint = Assert.Single((await store.ReadSharedMindStateAsync(ct)).Sources);
            await store.ReconcileMindAsync(await source.CaptureAsync(ct), new(source.Identity, checkpoint.Version), ct);
            var candidate = Assert.Single((await store.ReadSharedMindStateAsync(ct)).FileCandidates);
            approved = await new ComposerService(store, Workspace, HarnessId.None)
                .ApproveAsync(candidate.Id, interactionId, humanWords, capturedAt, ct);
            var events = await AllEventsAsync(store, ct);
            Assert.Equal(ExportStatus.Succeeded, Assert.Single(events, item => item.Event.Kind == SceneKind.InputAnswered).Metadata.Export);
            originalEventIds = events.Select(item => item.Event.SourceId).ToArray();
            published = (await source.CaptureAsync(ct)).Observed;
            Assert.Equal(humanWords, Assert.Single(published.Revisions, item => item.Id == approved.Id).Text);
            Assert.Equal("superseded", Assert.Single(published.Revisions, item => item.Id == "imported-head").State);
            Assert.Contains(new MindSupersedes(approved.Id, "imported-head"), published.Supersedes);
            Assert.Contains(new MindDerivation(approved.Id, interactionId), published.Derivations);
        } // The original Host, Store and Relate child close before portability is exercised.

        await repository.GitAsync("add", ".mind");
        await repository.GitAsync("-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid",
            "commit", "--quiet", "-m", "Published exact rule for clone");
        var publishedCommit = (await repository.GitAsync("rev-parse", "HEAD")).Trim();
        var sharedPaths = (await repository.GitAsync("ls-files", "--", ".mind")).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.NotEmpty(sharedPaths);
        Assert.DoesNotContain(sharedPaths, path => path.Split('/').Any(part =>
            part is ".cypherlite" or ".cypherlite.writer" || part.EndsWith(".lock", StringComparison.Ordinal)));
        Assert.Empty((await repository.GitAsync("ls-files", "--", ".relate")).Trim());
        var clone = Path.Combine(repository.Root, "clean clone");
        var template = Path.Combine(repository.Root, "clone-empty-template"); Directory.CreateDirectory(template);
        Assert.False(Directory.Exists(clone));
        await repository.GitAsync("clone", "--quiet", "--no-local", "--no-hardlinks", "--template=" + template,
            "--", repository.Workspace, clone);
        Assert.True(Directory.Exists(Path.Combine(clone, ".git")));
        Assert.False(Path.Exists(Path.Combine(clone, ".relate")));
        Assert.Equal(publishedCommit, (await repository.GitAsync("-C", clone, "rev-parse", "HEAD")).Trim());
        foreach (var path in sharedPaths)
            Assert.Equal(await File.ReadAllBytesAsync(repository.PathFor(path), ct),
                await File.ReadAllBytesAsync(Path.Combine(clone, path.Replace('/', Path.DirectorySeparatorChar)), ct));

        const string cloneWorkspace = "cloned-checkpoint-lab"; // Chosen by the trusted opener, not restored Markdown.
        var infrastructure = Path.Combine(clone, ".relate"); Directory.CreateDirectory(infrastructure);
        await File.WriteAllTextAsync(Path.Combine(infrastructure, ".gitignore"), "*\n", ct);
        var binding = await SharedMindSourceBinding.OpenAsync(cloneWorkspace, clone, Path.Combine(infrastructure, "mind-reads"), binary, ct: ct);
        Assert.NotEqual(originalSource, binding.Identity.SourceId);
        Assert.Equal(publishedCommit, binding.Identity.BaselineCommit);
        var snapshot = await binding.CaptureAsync(ct);
        Assert.Equal(snapshot.BaselineDigest, snapshot.ObservedDigest);
        await using var clonedProcess = await RelateProcess.StartAsync(new(binary, Path.Combine(infrastructure, "store")), ct);
        await using var clonedStore = await RelateMindStore.OpenAsync(clonedProcess.Driver, new(cloneWorkspace,
            MindDirectory: binding.MindDirectory, RelateBinaryPath: binary,
            Bootstrap: new("Clean clone", [new(TaskId, "Read cloned rule")], [new(HarnessId.Copilot, "Controlled MCP")]), SharedMind: binding), ct);
        Assert.Empty(await clonedStore.ListDecisionsAsync(null, ct));
        Assert.Empty(await AllEventsAsync(clonedStore, ct));
        var imported = await clonedStore.ReconcileMindAsync(snapshot, new(binding.Identity, 0), ct);
        Assert.Equal(MindLoadDisposition.Imported, imported.Disposition); Assert.Empty(imported.CandidateIds);
        var state = await clonedStore.ReadSharedMindStateAsync(ct); var claims = Assert.Single(state.ImportedClaims);
        Assert.Equal(0, state.CanonicalSeq); Assert.Empty(state.FileCandidates);
        Assert.Equal(published.Decisions.OrderBy(item => item.Key, StringComparer.Ordinal), claims.Claims.Decisions.OrderBy(item => item.Key, StringComparer.Ordinal));
        Assert.Equal(published.Revisions.OrderBy(item => item.Id, StringComparer.Ordinal), claims.Claims.Revisions.OrderBy(item => item.Id, StringComparer.Ordinal));
        Assert.Equal(published.Interactions.OrderBy(item => item.Id, StringComparer.Ordinal), claims.Claims.Interactions.OrderBy(item => item.Id, StringComparer.Ordinal));
        Assert.Equal(published.Supersedes.OrderBy(item => item.Newer, StringComparer.Ordinal), claims.Claims.Supersedes.OrderBy(item => item.Newer, StringComparer.Ordinal));
        Assert.Equal(published.Derivations.OrderBy(item => item.Revision, StringComparer.Ordinal), claims.Claims.Derivations.OrderBy(item => item.Revision, StringComparer.Ordinal));
        foreach (var revision in published.Revisions)
            Assert.Equal(revision.At.ToString("O"), Assert.Single(claims.Claims.Revisions, item => item.Id == revision.Id).At.ToString("O"));
        var words = Assert.Single(claims.Claims.Interactions, item => item.Id == interactionId);
        Assert.Equal(humanWords, words.Text); Assert.Equal(capturedAt.ToString("O"), words.At.ToString("O"));
        Assert.Equal(binding.Identity.SourceId, claims.SourceId); Assert.Equal(snapshot.ObservedDigest, claims.SnapshotDigest);
        Assert.Empty(await AllEventsAsync(clonedStore, ct));
        // This store is isolated; runtime labels such as Session and Packet have no workspace property.
        const string runtimeNodeCount = "MATCH (n) WHERE n:Session OR n:Check OR n:Artifact OR n:Packet OR n:SceneEvent OR n:LedgerApproval RETURN count(n) AS count";
        var (oldRuntime, _, _) = await clonedProcess.Driver.ExecutableQuery(runtimeNodeCount).ExecuteAsync();
        Assert.Equal(0L, Assert.Single(oldRuntime)["count"].As<long>());
        var forbidden = await Assert.ThrowsAsync<MindStoreException>(() => clonedStore.ApproveRevisionAsync(approved.Id, new(interactionId), ct));
        Assert.Equal(MindStoreError.Forbidden, forbidden.Error); // Imported author=you is not a new composer capture.
        Assert.Empty(await AllEventsAsync(clonedStore, ct));

        var session = "clone-session-" + Guid.NewGuid().ToString("N");
        var reader = "clone-reader-" + Guid.NewGuid().ToString("N");
        var recorder = "clone-recorder-" + Guid.NewGuid().ToString("N");
        await using var clonedHost = await MindHost.StartAsync(clonedStore, new(cloneWorkspace,
            [new(Token(reader), reader, session, HarnessId.Copilot, canUseTools: true),
             new(Token(recorder), recorder, session, HarnessId.Copilot, EventCapabilities.Lifecycle)]), ct);
        using var recording = Client(clonedHost.Address, recorder);
        var started = new SceneEvent(0, "clone-start-" + Guid.NewGuid().ToString("N"), DateTimeOffset.UtcNow,
            cloneWorkspace, session, HarnessId.Copilot, SceneKind.SessionStarted, Observed.Observed,
            JsonSerializer.SerializeToElement(new { Task = new { id = TaskId }, role = "Controlled reader" }));
        Assert.Equal(ProjectionDisposition.Applied, (await PostAsync<RecordedEvent>(recording, "events", started, ct)).Metadata.Projection);
        await using var fresh = await McpAgent.StartAsync(clonedHost.Address, reader, ct);
        Assert.Equal(new[] { "list_decisions", "propose_revision", "read_decision", "read_evidence" },
            (await fresh.ToolNamesAsync(ct)).Order(StringComparer.Ordinal));
        var packet = await fresh.ToolAsync<Packet>("read_decision", new { key = "import.checkpoint" }, ct);
        var head = Assert.Single(packet.Includes);
        Assert.Equal(approved.Id, head.Id); Assert.Equal(humanWords, head.Text); Assert.True(head.IsHead);
        Assert.Equal(approved.At.ToString("O"), head.At.ToString("O")); Assert.Equal("approved", head.State);
        Assert.NotNull(head.Origin); Assert.Equal(binding.Identity.SourceId, head.Origin.SourceId);
        Assert.Equal(publishedCommit, head.Origin.BaselineCommit); Assert.Equal(claims.ImportId, head.Origin.ImportId);
        Assert.Equal(claims.SnapshotDigest, head.Origin.SnapshotDigest); Assert.Equal("approved", head.Origin.OriginalState);
        var actual = await AllEventsAsync(clonedStore, ct);
        Assert.Equal(2, actual.Count); Assert.Single(actual, item => item.Event.Kind == SceneKind.SessionStarted);
        Assert.Single(actual, item => item.Event.Kind == SceneKind.ToolReturned);
        Assert.All(actual, item => { Assert.Equal(session, item.Event.Session); Assert.Equal(cloneWorkspace, item.Receipt.Workspace); });
        Assert.Empty(originalEventIds.Intersect(actual.Select(item => item.Event.SourceId), StringComparer.Ordinal));
        var (freshRuntime, _, _) = await clonedProcess.Driver.ExecutableQuery(runtimeNodeCount).ExecuteAsync();
        Assert.Equal(4L, Assert.Single(freshRuntime)["count"].As<long>()); // Two events plus the actual new Session and Packet.
        output.WriteLine("Controlled portability: actual export/commit/offline Git clone, empty-store imported history and fresh authenticated MCP read; no native Copilot/human recording.");
    }

    [Fact]
    public async Task NativeReferenceContractPreservesRawFactsWithoutDeliveryWordsOrPrematureEnd()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var ct = deadline.Token; var root = RepositoryRoot();
        await using var process = await RelateProcess.StartAsync(new(FindBinary(root),
            Path.Combine(root, ".relate", "integration", "native-contract-" + Guid.NewGuid().ToString("N"))), ct);
        await using var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace,
            Bootstrap: new("Native contract integration", [new(TaskId, "Recover rows")], [new(HarnessId.Copilot, "GitHub Copilot")])), ct);
        await using var host = await MindHost.StartAsync(store, Options(), ct);
        using var recorder = Client(host.Address, "recorder-1");
        var start = Event("native:start", "chat-1", SceneKind.SessionStarted, Native("session.start"));
        Assert.Equal(ProjectionDisposition.Applied, (await PostAsync<RecordedEvent>(recorder, "events", start, ct)).Metadata.Projection);
        var raw = Event("native:tool", "chat-1", SceneKind.ToolReturned, Native("tool.execution_complete", "read_decision"));
        var recorded = await PostAsync<RecordedEvent>(recorder, "events", raw, ct);
        Assert.Equal(ProjectionDisposition.RawOnly, recorded.Metadata.Projection);
        Assert.Equal(Observed.Observed, recorded.Event.How);
        Assert.Equal(SceneEventJson.CanonicalContent(raw, raw.How), SceneEventJson.CanonicalContent(recorded.Event, recorded.Event.How));
        Assert.Equal(recorded.Receipt, (await PostAsync<RecordedEvent>(recorder, "events", raw, ct)).Receipt);
        using (var conflict = await recorder.PostAsJsonAsync("events", raw with { At = raw.At.AddSeconds(1) }, SceneEventJson.Options, ct))
            Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);

        foreach (var (kind, nativeKind) in new[] { (SceneKind.TurnEnded, "assistant.turn_end"), (SceneKind.HarnessObserved, "user.message") })
            Assert.Equal(ProjectionDisposition.RawOnly, (await PostAsync<RecordedEvent>(recorder, "events",
                Event("native:" + nativeKind, "chat-1", kind, Native(nativeKind)), ct)).Metadata.Projection);

        var shutdown = Event("native:shutdown", "chat-1", SceneKind.HarnessObserved, Native("session.shutdown"));
        Assert.Equal(ProjectionDisposition.RawOnly, (await PostAsync<RecordedEvent>(recorder, "events", shutdown, ct)).Metadata.Projection);
        var (sessions, _, _) = await process.Driver.ExecutableQuery("MATCH (s:Session {id:'chat-1'}) RETURN s.ended AS ended").ExecuteAsync();
        Assert.Null(Assert.Single(sessions)["ended"]);
        var (effects, _, _) = await process.Driver.ExecutableQuery("MATCH (n) WHERE n:Packet OR n:Interaction RETURN count(n) AS count").ExecuteAsync();
        Assert.Equal(0L, Assert.Single(effects)["count"].As<long>());
        var before = await AllEventsAsync(store, ct);
        var malformed = Event("native:bad", "chat-1", SceneKind.HarnessObserved, new { Native = new { eventId = Guid.Empty.ToString(), nativeSessionId = "native-1", kind = "session.idle" } });
        using (var rejected = await recorder.PostAsJsonAsync("events", malformed, SceneEventJson.Options, ct))
        {
            Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
            Assert.Contains("invalid_input", await rejected.Content.ReadAsStringAsync(ct), StringComparison.Ordinal);
        }
        Assert.Equal(before.Count, (await AllEventsAsync(store, ct)).Count);

        var end = Event("native:deleted", "chat-1", SceneKind.SessionEnded, new { origin = "owned-delete-ack" });
        var ended = await PostAsync<RecordedEvent>(recorder, "events", end, ct);
        Assert.Equal(before[^1].Receipt.Seq + 1, ended.Receipt.Seq);
        Assert.Equal(ProjectionDisposition.Applied, ended.Metadata.Projection);
        var (closed, _, _) = await process.Driver.ExecutableQuery("MATCH (s:Session {id:'chat-1'}) WHERE s.ended IS NOT NULL RETURN s").ExecuteAsync();
        Assert.Single(closed);
        Assert.Empty(await store.ListDecisionsAsync(TaskId, ct));

        static object Native(string kind, string? toolName = null) => new
        { Native = new { eventId = Guid.NewGuid().ToString(), nativeSessionId = "native-1", kind, toolName } };
    }

    [Fact]
    public async Task ApplicationReplayImporterRestoresAuthoredStoryAndPreservesRecordedRawDisposition()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var ct = deadline.Token;
        var root = RepositoryRoot(); var binary = FindBinary(root);
        var run = Path.Combine(root, ".relate", "integration", "replay-" + Guid.NewGuid().ToString("N"));
        var story = (await File.ReadAllLinesAsync(Path.Combine(root, "demo", "checkpoint-story.events.jsonl"), ct))
            .Select(SceneEventJson.Deserialize).ToArray();
        await using var authoredProcess = await RelateProcess.StartAsync(new(binary, Path.Combine(run, "authored")), ct);
        await using var authoredStore = await RelateMindStore.OpenAsync(authoredProcess.Driver, new(Workspace, Replay: true), ct);
        var authored = await RecordingReplay.LoadAuthoredAsync(authoredStore, Workspace, story, ct);
        Assert.Equal(story.Length, authored.Count);
        Assert.All(authored, record => Assert.Equal(ProjectionDisposition.Applied, record.Metadata.Projection));
        Assert.Equal("chat-1", Assert.Single(await authoredStore.FindStaleAsync("import.checkpoint", ct)).Session);
        Assert.Equal(ExactWords, Assert.Single(await authoredStore.TraceAsync("r2-17-before", ct)).Words);
        var records = authored.Select(record => record.Event.Kind == SceneKind.ToolReturned && record.Event.Session == "chat-4"
            ? record with { Metadata = record.Metadata with { Projection = ProjectionDisposition.RawOnly } } : record).ToArray();
        await using var recordedProcess = await RelateProcess.StartAsync(new(binary, Path.Combine(run, "recorded")), ct);
        await using var recordedStore = await RelateMindStore.OpenAsync(recordedProcess.Driver, new(Workspace, Replay: true), ct);
        var replayed = await RecordingReplay.LoadRecordedAsync(recordedStore, Workspace, records, ct);
        Assert.Equal(records.Select(r => SceneEventJson.Serialize(r.Event)), replayed.Select(r => SceneEventJson.Serialize(r.Event)));
        Assert.Equal(records.Select(r => r.Metadata.Projection), replayed.Select(r => r.Metadata.Projection));
        Assert.Empty(await recordedStore.TraceAsync("r2-17-before", ct));
        Assert.Equal(ExactWords, Assert.Single(await recordedStore.ListDecisionsAsync(null, ct), d => d.Key == "import.checkpoint").Head.Text);
        output.WriteLine($"Application-only real Relate replay: {authored.Count} authored events; {replayed.Count} recorded events with raw disposition preserved.");
    }

    [Fact]
    public async Task RealStoreHttpMcpAndRecoveryProcessesCompleteTheCheckpointLoopAndDurableHelperRetry()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(90));
        var ct = deadline.Token;
        var root = RepositoryRoot();
        var binary = FindBinary(root);
        await using var repository = await OwnedSourceRepositoryAsync(root, ct);
        var run = repository.Workspace;
        var source = await SharedMindSourceBinding.OpenAsync(Workspace, run,
            repository.PathFor(".relate/mind-reads"), binary, ct: ct);
        await using var process = await RelateProcess.StartAsync(new(binary, repository.PathFor(".relate/store")), ct);
        await using var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace,
            MindDirectory: source.MindDirectory, RelateBinaryPath: binary,
            Bootstrap: new("Checkpoint integration", [new(TaskId, "Recover all 24 rows")], [new(HarnessId.Copilot, "GitHub Copilot")]),
            SharedMind: source), ct);
        await store.ReconcileMindAsync(await source.CaptureAsync(ct), new(source.Identity, 0), ct);
        var initialSource = Assert.Single((await store.ReadSharedMindStateAsync(ct)).Sources);
        Assert.Equal(source.Identity, initialSource.Identity);
        Assert.Null(initialSource.Identity.BaselineCommit); Assert.Null(initialSource.Identity.BaselineTree);
        Assert.Empty(await store.ListDecisionsAsync(null, ct)); // Startup metadata creates no approved rules.
        MindHost? host = null;
        try
        {
            host = await MindHost.StartAsync(store, Options(), ct);
            var loop = await RunCheckpointLoopAsync(host, store, run, ct);
            var beforeProfile = await AllEventsAsync(store, ct);
            using (var helper = Client(host.Address, "agent-4"))
            {
                var profile = await PostAsync<JsonElement>(helper, $"projects/{Workspace}/profile", new { }, ct);
                Assert.Contains(ExactWords, profile.GetProperty("profile").GetProperty("text").GetString(), StringComparison.Ordinal);
                Assert.Equal(beforeProfile.Count, (await AllEventsAsync(store, ct)).Count);
                var recall = await PostAsync<JsonElement>(helper, $"projects/{Workspace}/recall",
                    new { session = "chat-4", query = "Which recovery rule applies?", anchors = new[] { new { kind = "path", value = "ImportBatch.cs" } } }, ct);
                Assert.Contains(ExactWords, recall.GetProperty("context").GetProperty("workingMemory").GetString(), StringComparison.Ordinal);
                var afterRecall = await AllEventsAsync(store, ct);
                var hook = Assert.Single(afterRecall, item => item.Event.Kind == SceneKind.ToolReturned &&
                    item.Event.Payload.TryGetProperty("tool", out var tool) && tool.GetString() == "recall");
                Assert.Equal(ProjectionDisposition.Applied, hook.Metadata.Projection);
                Assert.Equal(Observed.Observed, hook.Event.How);
                Assert.Equal("hook returned", hook.Event.Payload.GetProperty("basis").GetString());
                Assert.Equal(loop.Approved.Id, Assert.Single(hook.Event.Payload.GetProperty("Revision").EnumerateArray()).GetProperty("id").GetString());
                Assert.Equal("chat-4", hook.Event.Session);
                var remembered = await RememberAsync(helper, ct);
                var jobId = remembered.GetProperty("jobId").GetString();
                Assert.True(Guid.TryParseExact(jobId, "N", out _));
                var original = Assert.Single(await AllEventsAsync(store, ct), IsRemember);
                Assert.Equal(Observed.Reported, original.Event.How);
                Assert.Equal(ProjectionDisposition.RawOnly, original.Metadata.Projection);

                // Restart only the host and renew the external owner; the canonical receipt stays in real Relate.
                await host.DisposeAsync(); host = null;
                host = await MindHost.StartAsync(store, Options(renewAgentFour: true), ct);
                using var renewed = Client(host.Address, "agent-4-renewed");
                var retried = await RememberAsync(renewed, ct);
                Assert.Equal(jobId, retried.GetProperty("jobId").GetString());
                var repeated = Assert.Single(await AllEventsAsync(store, ct), IsRemember);
                Assert.Equal(original.Event.At, repeated.Event.At);
                Assert.Equal(original.Receipt, repeated.Receipt);
                Assert.Equal(SceneEventJson.Serialize(original.Event), SceneEventJson.Serialize(repeated.Event));
                using var changed = await renewed.PostAsJsonAsync($"projects/{Workspace}/remember",
                    new { session = "chat-4", turnId = "integration-turn", userText = "Changed reported text" }, ct);
                Assert.Equal(HttpStatusCode.Conflict, changed.StatusCode);
            }

            var events = await AllEventsAsync(store, ct);
            Assert.Single(events, IsRemember);
            Assert.Equal(events.Count, events.Select(e => e.Event.SourceId).Distinct(StringComparer.Ordinal).Count());
            Assert.Equal(Enumerable.Range(1, events.Count).Select(i => (long)i), events.Select(e => e.Event.Seq));
            Assert.All(events, item =>
            {
                Assert.Equal(item.Event.Seq, item.Receipt.Seq);
                Assert.Equal(item.Event.SourceId, item.Receipt.SourceId);
                Assert.Equal(Workspace, item.Receipt.Workspace);
                Assert.Equal("committed", item.Receipt.State);
            });
            var passing = await store.ReadEvidenceAsync(loop.PassingCheck, ct);
            Assert.True(passing.Check.Passed);
            Assert.Equal(24L, passing.Check.RowCount);
            Assert.Equal(loop.FixedArtifact.Id, passing.Artifact.Id);
            Assert.Equal(loop.FixedArtifact.Digest, passing.Artifact.Digest);
            Assert.Equal(ExactWords, Assert.Single(await store.ListDecisionsAsync(TaskId, ct), d => d.Key == "import.checkpoint").Head.Text);
            // Feed actual canonical events through the same pure presentation model used by the app.
            // This catches projection drift that a hand-authored replay alone cannot expose.
            var document = ReplayDocument.FromRecordedEvents(events);
            var scene = document.At(events[^1].Event.Seq);
            foreach (var decision in await store.ListDecisionsAsync(null, ct))
            {
                Assert.Equal(decision.Head.Id, scene.Heads[decision.Key]);
                Assert.Equal(decision.Head.Text, scene.Rules[decision.Head.Id].Text);
            }
            Assert.Equal((await store.FindStaleAsync("import.checkpoint", ct)).Select(item => item.Session).Distinct().Order(StringComparer.Ordinal),
                scene.StaleHolders("import.checkpoint").Select(item => item.Id).Order(StringComparer.Ordinal));
            var storedPaths = await store.TraceAsync(loop.PassingCheck, ct);
            Assert.Equal(2, storedPaths.Count); // The later helper recall adds a second recorded packet association.
            Assert.Empty(scene.Trace(loop.PassingCheck)); // The view must not arbitrarily select one at the final prefix.
            var presentation = new ReplayController(document);
            var gate = Assert.Single(presentation.Scene.PendingProposals);
            Assert.Equal("import.checkpoint", gate.Key);
            Assert.Equal("chat-3", gate.Proposer);
            presentation.ShowMoment(StoryMoment.Passing);
            var path = presentation.Scene.Trace(loop.PassingCheck);
            Assert.Equal(6, path.Count);
            var storedPath = Assert.Single(storedPaths, item => item.Packet == path[3]);
            Assert.Equal(new[] { loop.PassingCheck, storedPath.Artifact, storedPath.Session, storedPath.Packet, storedPath.Revision, "integration-human-words" }, path);
            output.WriteLine($"Real HTTP/MCP + Relate: {events.Count} durable events; stale holder chat-1; fresh chat-4 received {loop.Approved.Id}.");
            output.WriteLine($"R1 measured 23/24, missing row17; R2 measured24/24, no missing rows; passing Check {loop.PassingCheck}.");
            output.WriteLine($"Registered fixed artifact {loop.FixedArtifact.Id}; {loop.FixedArtifact.Digest}.");
            output.WriteLine("Helper recall recorded hook returned; remember retained one Reported raw event and one jobId after host restart/owner renewal.");
            output.WriteLine($"Isolated evidence directory: {run}");
        }
        finally { if (host is not null) await host.DisposeAsync(); }
    }

    [Fact]
    public async Task RealHostRetainsCommittedApprovalAndRecoversAfterOwnedPublicationIoFailure()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        var ct = deadline.Token; var root = RepositoryRoot(); var binary = FindBinary(root);
        await using var repository = await OwnedSourceRepositoryAsync(root, ct);
        var source = await SharedMindSourceBinding.OpenAsync(Workspace, repository.Workspace,
            repository.PathFor(".relate/mind-reads"), binary, ct: ct);
        await using var process = await RelateProcess.StartAsync(new(binary, repository.PathFor(".relate/store")), ct);
        await using var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace,
            MindDirectory: source.MindDirectory, RelateBinaryPath: binary,
            Bootstrap: new("Publication failure integration", [new(TaskId, "Recover rows")], [new(HarnessId.Copilot, "GitHub Copilot")]),
            SharedMind: source), ct);
        await store.ReconcileMindAsync(await source.CaptureAsync(ct), new(source.Identity, 0), ct);
        await using var host = await MindHost.StartAsync(store, Options(), ct);
        await StartSessionAsync(host.Address, 1, "Implementer", true, ct);
        await using var agent = await McpAgent.StartAsync(host.Address, "agent-1", ct);
        var candidate = await agent.ToolAsync<Revision>("propose_revision",
            new { key = "import.checkpoint", text = "Initial assumption.", evidence = Array.Empty<object>() }, ct);
        var obstruction = repository.PathFor(".relate/mind-exports");
        const string marker = "Owned publication obstruction; keep until explicitly removed.";
        await File.WriteAllTextAsync(obstruction, marker, ct);
        const string exact = "  Actual composer words: é 🌟.\r\nKept as typed.  ";
        var at = DateTimeOffset.UtcNow;
        var approved = await host.Composer.ApproveAsync(candidate.Id, "publication-human-words", exact, at, ct);
        var before = await AllEventsAsync(store, ct);
        var committed = Assert.Single(before, item => item.Event.Kind == SceneKind.InputAnswered);
        Assert.Equal(ExportStatus.Pending, committed.Metadata.Export);
        Assert.Equal(exact, committed.Event.Payload.GetProperty("Interaction").GetProperty("text").GetString());
        Assert.Equal(exact, approved.Text);
        Assert.Equal(approved, Assert.Single(await store.ListDecisionsAsync(TaskId, ct)).Head);
        Assert.Equal(marker, await File.ReadAllTextAsync(obstruction, ct));
        Assert.False(Directory.Exists(source.MindDirectory));

        File.Delete(obstruction); // Only this owned test obstruction is removed before retrying the original intent.
        await store.RecoverExportsAsync(ct);
        var after = await AllEventsAsync(store, ct);
        var recovered = Assert.Single(after, item => item.Event.Kind == SceneKind.InputAnswered);
        Assert.Equal(ExportStatus.Succeeded, recovered.Metadata.Export);
        Assert.Equal(committed.Receipt, recovered.Receipt);
        Assert.Equal(SceneEventJson.Serialize(committed.Event), SceneEventJson.Serialize(recovered.Event));
        Assert.Equal(before.Count, after.Count);
        Assert.True(Directory.Exists(source.MindDirectory));
        Assert.Equal(approved, await host.Composer.ApproveAsync(candidate.Id, "publication-human-words", exact, at, ct));
        Assert.Equal(approved, Assert.Single(await store.ListDecisionsAsync(TaskId, ct)).Head);
    }

    private static async Task<LoopEvidence> RunCheckpointLoopAsync(MindHost host, RelateMindStore store, string run, CancellationToken ct)
    {
        // 1. A registered scripted client receives an assumption, then really writes the R1 source bytes.
        await StartSessionAsync(host.Address, 1, "Implementer", true, ct);
        await using var agentOne = await McpAgent.StartAsync(host.Address, "agent-1", ct);
        var r1 = await agentOne.ToolAsync<Revision>("propose_revision",
            new { key = "import.checkpoint", text = "Save the checkpoint before each row.", evidence = Array.Empty<object>() }, ct);
        Assert.True(r1.IsHead);
        var firstPacket = await agentOne.ToolAsync<Packet>("read_decision", new { key = "import.checkpoint" }, ct);
        Assert.Equal(r1.Id, Assert.Single(firstPacket.Includes).Id);
        var workspaceDirectory = Path.Combine(run, "scripted-workspace");
        Directory.CreateDirectory(workspaceDirectory);
        var importerR1 = await WriteObservedArtifactAsync(host.Address, 1, "versions/R1/ImportBatch.cs",
            Path.Combine(workspaceDirectory, "ImportBatch.cs"), "ImportBatch.cs@1", null, ct);

        // 2. The independent exporter receives its own assumption and writes its own source copy.
        await StartSessionAsync(host.Address, 2, "Exporter", false, ct);
        using var control = Client(host.Address, "agent-2");
        var summary = await PostAsync<Revision>(control, "tools/propose_revision",
            new { key = "summary.format", text = "Export the summary on one line.", evidence = Array.Empty<object>() }, ct);
        var summaryPacket = await PostAsync<Packet>(control, "tools/read_decision", new { key = "summary.format" }, ct);
        Assert.Equal(summary.Id, Assert.Single(summaryPacket.Includes).Id);
        var exporter = await WriteObservedArtifactAsync(host.Address, 2, "SummaryExport.cs",
            Path.Combine(workspaceDirectory, "SummaryExport.cs"), "SummaryExport.cs@1", null, ct);

        // 3. The compiled R1 importer is interrupted and resumed in genuine separate processes.
        var failing = await RecoveryExperiment.RunAsync("r1", Path.Combine(run, "recovery"), ct: ct);
        Assert.False(failing.Measurement.Passed);
        Assert.Equal(23L, failing.Measurement.RowCount);
        Assert.Equal(new[] { 17 }, failing.Measurement.Missing);
        Assert.Empty(failing.Duplicates); Assert.Empty(failing.IncorrectPayloads);
        Assert.Equal(17, failing.InterruptedExitCode); Assert.Equal(0, failing.ResumedExitCode);
        Assert.Equal(importerR1.Id, failing.Measurement.Artifact.Id);
        Assert.Equal(importerR1.Digest, failing.Measurement.Artifact.Digest);
        using var checks = Client(host.Address, "checker");
        var recorder = new CheckRecorder(checks);
        var failedReceipt = await recorder.SubmitAsync(failing.Measurement, importerR1, Workspace, HarnessId.Copilot, ct);
        Assert.Equal(ProjectionDisposition.Applied, failedReceipt.Metadata.Projection);
        Assert.Equal(failedReceipt.Receipt, (await recorder.SubmitAsync(failing.Measurement, importerR1, Workspace, HarnessId.Copilot, ct)).Receipt);

        // 4. The reviewer reads measured evidence and proposes; the current head remains R1.
        await StartSessionAsync(host.Address, 3, "Reviewer", true, ct);
        await using var reviewer = await McpAgent.StartAsync(host.Address, "agent-3", ct);
        await reviewer.ToolAsync<Packet>("read_decision", new { key = "import.checkpoint" }, ct);
        var evidence = await reviewer.ToolAsync<Evidence>("read_evidence", new { check = failing.Measurement.Id }, ct);
        Assert.Equal(importerR1.Id, evidence.Artifact.Id); Assert.False(evidence.Check.Passed);
        var proposal = await reviewer.ToolAsync<Revision>("propose_revision", new
        {
            key = "import.checkpoint", text = "Save a row and its checkpoint together.",
            evidence = new[] { new { Check = failing.Measurement.Id } }
        }, ct);
        Assert.False(proposal.IsHead);
        Assert.Equal(r1.Id, Assert.Single(await store.ListDecisionsAsync(null, ct), d => d.Key == "import.checkpoint").Head.Id);

        // 5. This controlled composer call represents the test's exact sentence, not a real human recording.
        var at = DateTimeOffset.UtcNow;
        var approved = await host.Composer.ApproveAsync(proposal.Id, "integration-human-words", ExactWords, at, ct);
        Assert.Equal(ExactWords, approved.Text); Assert.Equal("approved", approved.State); Assert.Equal("user-stated", approved.Basis);
        Assert.Equal(approved, await host.Composer.ApproveAsync(proposal.Id, "integration-human-words", ExactWords, at, ct));
        Assert.Equal("Save the checkpoint before each row.", firstPacket.Includes[0].Text);
        await reviewer.ToolAsync<Packet>("read_decision", new { key = "import.checkpoint" }, ct); // Explicit fresh read, not a fabricated composer delivery.

        // 6. Only the original implementer holds an older revision without the new head.
        var stale = Assert.Single(await store.FindStaleAsync("import.checkpoint", ct));
        Assert.Equal("chat-1", stale.Session);
        Assert.Equal(new[] { importerR1.Id }, stale.Produced);
        Assert.Equal(new[] { false }, stale.Checks);

        // 7. Chat4 receives only a task id, discovers the key through list_decisions, then reads R2.
        await StartSessionAsync(host.Address, 4, null, true, ct);
        await using var fresh = await McpAgent.StartAsync(host.Address, "agent-4", ct);
        var decisions = await fresh.ToolAsync<PublicDecision[]>("list_decisions", new { task = TaskId }, ct);
        var key = Assert.Single(decisions, d => d.Key == "import.checkpoint").Key;
        var latestPacket = await fresh.ToolAsync<Packet>("read_decision", new { key }, ct);
        Assert.Equal(approved.Id, Assert.Single(latestPacket.Includes).Id);
        Assert.Equal(ExactWords, latestPacket.Includes[0].Text);
        var importerR2 = await WriteObservedArtifactAsync(host.Address, 4, "versions/R2/ImportBatch.cs",
            Path.Combine(workspaceDirectory, "ImportBatch.cs"), "ImportBatch.cs@2", importerR1.Id, ct);

        // 8. R2 recovers all24; one provenance row reaches the exact sentence and failed-check evidence.
        var passing = await RecoveryExperiment.RunAsync("r2", Path.Combine(run, "recovery"), ct: ct);
        Assert.True(passing.Measurement.Passed); Assert.Equal(24L, passing.Measurement.RowCount);
        Assert.Empty(passing.Measurement.Missing); Assert.Empty(passing.Duplicates); Assert.Empty(passing.IncorrectPayloads);
        Assert.Equal(17, passing.InterruptedExitCode); Assert.Equal(0, passing.ResumedExitCode);
        Assert.Equal(importerR2.Id, passing.Measurement.Artifact.Id); Assert.Equal(importerR2.Digest, passing.Measurement.Artifact.Digest);
        var passedReceipt = await recorder.SubmitAsync(passing.Measurement, importerR2, Workspace, HarnessId.Copilot, ct);
        Assert.Equal(ProjectionDisposition.Applied, passedReceipt.Metadata.Projection);
        var provenance = Assert.Single(await store.TraceAsync(passing.Measurement.Id, ct));
        Assert.True(provenance.Passed); Assert.Equal("chat-4", provenance.Session); Assert.Equal(importerR2.Id, provenance.Artifact);
        Assert.Equal(latestPacket.Id, provenance.Packet); Assert.Equal(approved.Id, provenance.Revision);
        Assert.Equal("you", provenance.SaidBy); Assert.Equal(ExactWords, provenance.Words);
        Assert.Equal("chat-3", provenance.ProposedBy); Assert.Equal(failing.Measurement.Id, provenance.Evidence);
        Assert.Equal(failing.Exporter, passing.Exporter);
        var exporterAfter = await SourceArtifact.ObserveAsync(exporter.Path!, "SummaryExport.cs@1", ct);
        Assert.Equal(exporter.Id, exporterAfter.Id); Assert.Equal(exporter.Digest, exporterAfter.Digest);
        Assert.Equal(failing.Exporter.Digest, exporter.Digest);
        var observedBehavior = RecordedBehaviorChecks.RuleIssuedBeforeWrite(await AllEventsAsync(store, ct),
            new(Workspace, "chat-4"), "import.checkpoint", approved.Id, importerR2.Id);
        Assert.Equal(BehaviorOutcome.Passed, observedBehavior.Outcome);
        Assert.Equal(2, observedBehavior.SourceIds.Count);
        var ruleBehaviorReceipt = await recorder.SubmitBehaviorAsync(new("behavior:rule-issued-before-write",
            new(importerR2.Id, importerR2.Path!, importerR2.Digest!), observedBehavior, DateTimeOffset.UtcNow),
            importerR2, Workspace, HarnessId.Copilot, ct);
        Assert.Equal(ProjectionDisposition.Applied, ruleBehaviorReceipt.Metadata.Projection);
        var recordedRuleBehavior = await store.ReadEvidenceAsync("behavior:rule-issued-before-write", ct);
        Assert.True(recordedRuleBehavior.Check.Passed);
        Assert.Equal(importerR2.Id, recordedRuleBehavior.Artifact.Id);
        Assert.Null(recordedRuleBehavior.Check.RowCount);
        var controlBehavior = await RecordedBehaviorChecks.ControlBytesUnchangedAsync(
            new(exporter.Id, exporter.Path!, exporter.Digest!), ct);
        Assert.Equal(BehaviorOutcome.Passed, controlBehavior.Outcome);
        Assert.Contains("absence of intermediate edits is not established", controlBehavior.Notice, StringComparison.Ordinal);
        var controlBehaviorReceipt = await recorder.SubmitBehaviorAsync(new("behavior:control-bytes-unchanged",
            new(exporter.Id, exporter.Path!, exporter.Digest!), controlBehavior, DateTimeOffset.UtcNow),
            exporter, Workspace, HarnessId.Copilot, ct);
        Assert.Equal(ProjectionDisposition.Applied, controlBehaviorReceipt.Metadata.Projection);
        var recordedControl = await store.ReadEvidenceAsync("behavior:control-bytes-unchanged", ct);
        Assert.True(recordedControl.Check.Passed);
        Assert.Equal(exporter.Id, recordedControl.Artifact.Id);
        Assert.Null(recordedControl.Check.RowCount);
        Assert.DoesNotContain(await store.FindRecipientsAsync(approved.Id, ct), recipient => recipient.Session == "chat-2");
        var approvalEvent = Assert.Single(await AllEventsAsync(store, ct), item => item.Event.Kind == SceneKind.InputAnswered &&
            item.Event.Payload.TryGetProperty("Interaction", out _));
        Assert.Equal(ExportStatus.Succeeded, approvalEvent.Metadata.Export);
        Assert.Equal(ExactWords, approvalEvent.Event.Payload.GetProperty("Interaction").GetProperty("text").GetString());
        return new(approved, importerR2, passing.Measurement.Id);
    }

    private static async Task<Artifact> WriteObservedArtifactAsync(Uri address, int session, string builtSource, string destination,
        string version, string? supersedes, CancellationToken ct)
    {
        var source = Path.Combine(AppContext.BaseDirectory, "Sources", builtSource.Replace('/', Path.DirectorySeparatorChar));
        await File.WriteAllBytesAsync(destination, await File.ReadAllBytesAsync(source, ct), ct);
        var observed = await SourceArtifact.ObserveAsync(destination, version, ct);
        var fields = new Dictionary<string, object>
        {
            ["Artifact"] = new { id = observed.Id, path = observed.Path, digest = observed.Digest }
        };
        if (supersedes is not null) fields["SUPERSEDES"] = supersedes;
        using var client = Client(address, "recorder-" + session);
        var result = await PostAsync<RecordedEvent>(client, "events", Event("written:" + observed.Id, "chat-" + session, SceneKind.FileWritten, fields), ct);
        Assert.Equal(ProjectionDisposition.Applied, result.Metadata.Projection);
        return new(observed.Id, observed.Path, observed.Digest);
    }

    private static async Task StartSessionAsync(Uri address, int index, string? role, bool task, CancellationToken ct)
    {
        var fields = new Dictionary<string, object>();
        if (role is not null) fields["role"] = role;
        if (task) fields["Task"] = new { id = TaskId };
        using var client = Client(address, "recorder-" + index);
        var recorded = await PostAsync<RecordedEvent>(client, "events", Event("started:" + index, "chat-" + index, SceneKind.SessionStarted, fields), ct);
        Assert.Equal(ProjectionDisposition.Applied, recorded.Metadata.Projection);
    }

    private static SceneEvent Event(string source, string session, SceneKind kind, object payload) =>
        new(0, source, DateTimeOffset.UtcNow, Workspace, session, HarnessId.Copilot, kind, Observed.Observed, JsonSerializer.SerializeToElement(payload));

    private static async Task<JsonElement> RememberAsync(HttpClient client, CancellationToken ct)
    {
        using var response = await client.PostAsJsonAsync($"projects/{Workspace}/remember",
            new { session = "chat-4", turnId = "integration-turn", userText = "Reported test turn", assistantText = "Reported reply", source = "scripted-integration" }, ct);
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
    }

    private static bool IsRemember(RecordedEvent item) => item.Event.SourceId.StartsWith("host:remember:", StringComparison.Ordinal);

    private static async Task<IReadOnlyList<RecordedEvent>> AllEventsAsync(IMindStore store, CancellationToken ct)
    {
        var result = new List<RecordedEvent>(); long after = 0;
        while (true)
        {
            var page = await store.ReadEventsAsync(after, 100, ct); result.AddRange(page.Items);
            if (page.NextAfterSeq is not { } next) return result;
            after = next;
        }
    }

    private static MindHostOptions Options(bool renewAgentFour = false)
    {
        var sources = new List<SourceRegistration>();
        for (var session = 1; session <= 4; session++)
        {
            var owner = session == 4 && renewAgentFour ? "agent-4-renewed" : "agent-" + session;
            sources.Add(new(Token(owner), owner, "chat-" + session, HarnessId.Copilot, canUseTools: true));
            sources.Add(new(Token("recorder-" + session), "recorder-" + session, "chat-" + session, HarnessId.Copilot,
                EventCapabilities.Lifecycle | EventCapabilities.Files));
        }
        sources.Add(new(Token("checker"), "checker", null, HarnessId.Copilot, EventCapabilities.Checks));
        return new(Workspace, sources);
    }

    private static string Token(string owner) => "controlled-integration-secret-" + owner;
    private static HttpClient Client(Uri address, string owner)
    {
        var client = new HttpClient { BaseAddress = address };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token(owner));
        return client;
    }

    private static async Task<T> PostAsync<T>(HttpClient client, string route, object input, CancellationToken ct)
    {
        using var response = await client.PostAsJsonAsync(route, input, SceneEventJson.Options, ct);
        Assert.True(response.IsSuccessStatusCode, $"{route}: {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync(ct)}");
        return (await response.Content.ReadFromJsonAsync<T>(SceneEventJson.Options, ct))!;
    }

    internal static string RepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "Constellate.slnx"))) return directory.FullName;
        throw new InvalidOperationException("Run this integration test from a Constellate checkout.");
    }

    internal static async Task InitializeCloneWorkspaceAsync(WorkspaceInitializationTests.Repository repository,
        Action<string> report, CancellationToken ct)
    {
        try { await (await WorkspaceInitialization.PlanAsync(repository.Workspace, ct)).ApplyAsync(ct); }
        catch
        {
            if (OperatingSystem.IsWindows())
            {
                string diagnostic;
                try { diagnostic = WindowsAccessDiagnosticsTests.DescribeOwnedInitializationFailure(repository, out _); }
                catch { diagnostic = "owned-initialization-diagnostics-unavailable"; }
                try { report(diagnostic); } catch { } // Neither evidence capture nor a test-output failure replaces the original initializer exception.
            }
            throw;
        }
    }

    private static async Task<WorkspaceInitializationTests.Repository> OwnedSourceRepositoryAsync(string root, CancellationToken ct)
    {
        var temporaryBase = Path.Combine(root, ".relate", "host-source-integration");
        Directory.CreateDirectory(temporaryBase);
        var repository = await WorkspaceInitializationTests.Repository.CreateAsync(temporaryBase);
        try
        {
            var discovered = await GitWorkspaceDiscovery.DiscoverAsync(repository.Workspace, ct);
            Assert.Equal(repository.Workspace, discovered.Checkout);
            Assert.Equal(repository.Workspace, discovered.Home);
            Directory.CreateDirectory(repository.PathFor(".relate"));
            await File.WriteAllTextAsync(repository.PathFor(".relate/.gitignore"), "*\n", ct);
            return repository;
        }
        catch { await repository.DisposeAsync(); throw; }
    }

    private static async Task<(string Words, string NotePath, string Note)> SeedImportedHeadAsync(
        WorkspaceInitializationTests.Repository repository, CancellationToken ct)
    {
        Directory.CreateDirectory(repository.PathFor(".mind/Decision"));
        Directory.CreateDirectory(repository.PathFor(".mind/Revision"));
        await File.WriteAllTextAsync(repository.PathFor(".mind/.gitignore"), ".cypherlite/\n*.lock\n", ct);
        await File.WriteAllTextAsync(repository.PathFor(".mind/Decision/checkpoint.md"), """
            ---
            type: Decision
            name: checkpoint
            key: import.checkpoint
            scope: workspace
            HEAD:
              - "[[Revision/imported]]"
            ---
            """.ReplaceLineEndings("\n") + "\n", ct);
        const string words = "Original imported checkpoint rule.";
        var note = """
            ---
            type: Revision
            name: imported
            id: imported-head
            basis: tool-observed
            state: approved
            at:
              __type: datetime
              value: 2026-11-16T12:00:00+01:00
            text: Original imported checkpoint rule.
            ---
            """.ReplaceLineEndings("\n") + "\n";
        var path = repository.PathFor(".mind/Revision/imported.md");
        await File.WriteAllTextAsync(path, note, ct);
        await repository.GitAsync("add", ".mind");
        await repository.GitAsync("-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid",
            "commit", "--quiet", "-m", "Controlled imported rule");
        return (words, path, note);
    }

    private static string FindBinary(string root)
    {
        if (Environment.GetEnvironmentVariable("CONSTELLATE_RELATE_BINARY") is { Length: > 0 } supplied) return supplied;
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "tools", "relate", "releases.json")));
        var os = OperatingSystem.IsWindows() ? "win" : OperatingSystem.IsMacOS() ? "osx" : "linux";
        var platform = os + "-" + RuntimeInformation.OSArchitecture.ToString().ToLowerInvariant();
        var asset = manifest.RootElement.GetProperty("platforms").GetProperty(platform).GetProperty("asset").GetString()!;
        for (var directory = new DirectoryInfo(root); directory is not null; directory = directory.Parent)
        {
            var pinned = Path.Combine(directory.FullName, "tools", "relate", "bin", asset);
            if (File.Exists(pinned)) return pinned;
            var lab = Path.Combine(directory.FullName, "lab", "09-agentmemory-on-relate", OperatingSystem.IsWindows() ? "relate.exe" : "relate");
            if (File.Exists(lab)) return lab;
        }
        throw new InvalidOperationException("Set CONSTELLATE_RELATE_BINARY or run tools/relate/Get-Relate.ps1 for the pinned binary.");
    }

    private sealed record LoopEvidence(Revision Approved, Artifact FixedArtifact, string PassingCheck);

    private sealed class McpAgent(HttpClient http, HttpClientTransport transport, McpClient client) : IAsyncDisposable
    {
        public static async Task<McpAgent> StartAsync(Uri address, string owner, CancellationToken ct)
        {
            var http = Client(address, owner);
            var transport = new HttpClientTransport(new HttpClientTransportOptions { Endpoint = new Uri(address, "mcp") }, http);
            try { return new(http, transport, await McpClient.CreateAsync(transport, cancellationToken: ct)); }
            catch { await transport.DisposeAsync(); http.Dispose(); throw; }
        }

        public async Task<T> ToolAsync<T>(string name, object arguments, CancellationToken ct)
        {
            var fields = JsonSerializer.SerializeToElement(arguments).EnumerateObject()
                .ToDictionary(p => p.Name, p => (object?)p.Value, StringComparer.Ordinal);
            var result = await client.CallToolAsync(name, fields, cancellationToken: ct);
            Assert.False(result.IsError, string.Join(" ", result.Content.OfType<TextContentBlock>().Select(c => c.Text)));
            return JsonSerializer.Deserialize<T>(Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text, SceneEventJson.Options)!;
        }

        public async Task<string[]> ToolNamesAsync(CancellationToken ct) =>
            (await client.ListToolsAsync(cancellationToken: ct)).Select(tool => tool.Name).ToArray();

        public async ValueTask DisposeAsync() { await client.DisposeAsync(); await transport.DisposeAsync(); http.Dispose(); }
    }
}
