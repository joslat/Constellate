using System.Diagnostics;
using System.Text.Json;
using Constellate.Contracts;
using Neo4j.Driver;
using Xunit;
using Xunit.Abstractions;

namespace Constellate.Store.Relate.Tests;

public sealed class StoreBehaviorTests(ITestOutputHelper output)
{
    private static SceneEvent Event(SceneKind kind, object payload, string? session = "live-1", string? source = null, DateTimeOffset? at = null) =>
        new(0, source ?? Guid.NewGuid().ToString("N"), at ?? DateTimeOffset.UtcNow, "checkpoint-lab", session,
            HarnessId.Copilot, kind, Observed.Reported, JsonSerializer.SerializeToElement(payload));
    private static EventContext Context(SceneEvent e, EventCapabilities capabilities = EventCapabilities.Lifecycle, string owner = "recorder") =>
        new(e.Workspace, e.Session, e.Harness, owner, Observed.Observed, capabilities);
    private static async Task StartSession(TestStore fixture, string id = "live-1")
    {
        var e = Event(SceneKind.SessionStarted, new { Task = new { id = "resume-import" } }, id);
        await fixture.Store.RecordAsync(e, Context(e), default);
    }

    private static async Task RegisterEvidence(TestStore fixture)
    {
        var artifact = Event(SceneKind.FileWritten, new { Artifact = new { id = "test-artifact", path = "src/test.cs", digest = "authored-test-digest" } });
        await fixture.Store.RecordAsync(artifact, Context(artifact, EventCapabilities.Files), default);
        var at = DateTimeOffset.UtcNow;
        var check = Event(SceneKind.CheckRecorded, new { Check = new { id = "test-check", passed = false, at }, Artifact = new { id = "test-artifact" } }, null, at: at);
        await fixture.Store.RecordAsync(check, Context(check, EventCapabilities.Checks, "test-runner"), default);
    }

    private static async Task<Revision> Approve(TestStore fixture, string candidate, string interaction, string text)
    {
        var at = DateTimeOffset.UtcNow;
        var words = Event(SceneKind.TurnEnded, new { Interaction = new { id = interaction, author = "you", text, at } }, null, "host:words:" + interaction, at);
        await fixture.Store.RecordAsync(words, Context(words, EventCapabilities.Words | EventCapabilities.ComposerWords | EventCapabilities.HostIdentity, "composer"), default);
        return await fixture.Store.ApproveRevisionAsync(candidate, new(interaction), default);
    }

    [Fact]
    public async Task UnverifiedBinaryIsRejectedBeforeStartingOrCreatingStore()
    {
        var directory = Path.Combine(AppContext.BaseDirectory, "unverified-" + Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(directory);
        var binary = Path.Combine(directory, "not-a-relate-binary");
        await File.WriteAllTextAsync(binary, "This must never execute.");
        var database = Path.Combine(directory, "store");
        await Assert.ThrowsAsync<InvalidOperationException>(() => RelateProcess.StartAsync(new(binary, database)));
        Assert.False(System.IO.Directory.Exists(database));
    }

    [Fact]
    public async Task LiveFactoryCreatesMetadataOnlyAndRejectsConflictingConfiguration()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        Assert.Empty(await fixture.Store.ListDecisionsAsync("resume-import", default));
        await RelateMindStore.OpenAsync(fixture.Driver, new("checkpoint-lab", Bootstrap: new("Checkpoint Lab", [new("resume-import", "Recover rows")], [new(HarnessId.Copilot, "GitHub Copilot")])));
        var error = await Assert.ThrowsAsync<MindStoreException>(() => RelateMindStore.OpenAsync(fixture.Driver, new("checkpoint-lab", Bootstrap: new("Changed", [new("new-task", "Must not appear")], []))));
        Assert.Equal(MindStoreError.Conflict, error.Error);
        var (rows, _, _) = await fixture.Driver.ExecutableQuery("MATCH (t:Task {id:'new-task'}) RETURN t").ExecuteAsync();
        Assert.Empty(rows);
    }

    [Fact]
    public async Task ConcurrentIdenticalRetriesCommitOneReceiptAndChangedContentConflicts()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        var e = Event(SceneKind.SessionStarted, new { });
        var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => fixture.Store.RecordAsync(e, Context(e), default)));
        Assert.Single(results.Select(result => result.Receipt.Id).Distinct());
        Assert.Single((await fixture.Store.ReadEventsAsync(0, 100, default)).Items);
        var error = await Assert.ThrowsAsync<MindStoreException>(() => fixture.Store.RecordAsync(e with { At = e.At.AddSeconds(1) }, Context(e), default));
        Assert.Equal(MindStoreError.Conflict, error.Error);
    }

    [Fact]
    public async Task IdentityOwnershipAndCurrentCapabilitiesAreCheckedOnRetry()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        var e = Event(SceneKind.SessionStarted, new { });
        await fixture.Store.RecordAsync(e, Context(e), default);
        var wrongOwner = await Assert.ThrowsAsync<MindStoreException>(() => fixture.Store.RecordAsync(e, Context(e, owner: "other"), default));
        var weaker = await Assert.ThrowsAsync<MindStoreException>(() => fixture.Store.RecordAsync(e, Context(e, EventCapabilities.None), default));
        Assert.Equal(MindStoreError.Forbidden, wrongOwner.Error);
        Assert.Equal(MindStoreError.Forbidden, weaker.Error);
    }

    [Fact]
    public async Task RawOnlyEventCannotBeUpgradedByPrivilegedRetry()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        var e = Event(SceneKind.SessionStarted, new { });
        var first = await fixture.Store.RecordAsync(e, Context(e, EventCapabilities.None), default);
        var retry = await fixture.Store.RecordAsync(e, Context(e), default);
        Assert.Equal(ProjectionDisposition.RawOnly, first.Metadata.Projection);
        Assert.Equal(first.Receipt, retry.Receipt);
        Assert.Equal(ProjectionDisposition.RawOnly, retry.Metadata.Projection);
        await Assert.ThrowsAsync<MindStoreException>(() => fixture.Store.ReadDecisionAsync(new("checkpoint-lab", "live-1"), "rule", default));
    }

    [Fact]
    public async Task FailedProjectionAndPreCancelledWriteLeaveNoEventOrPartialGraph()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        var invalid = Event(SceneKind.SessionStarted, new { Task = new { id = "unknown" } });
        await Assert.ThrowsAsync<MindStoreException>(() => fixture.Store.RecordAsync(invalid, Context(invalid), default));
        using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
        var valid = Event(SceneKind.SessionStarted, new { });
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => fixture.Store.RecordAsync(valid, Context(valid), cancelled.Token));
        Assert.Empty((await fixture.Store.ReadEventsAsync(0, 10, default)).Items);
        var (rows, _, _) = await fixture.Driver.ExecutableQuery("MATCH (s:Session) RETURN s").ExecuteAsync();
        Assert.Empty(rows);
    }

    [Fact]
    public async Task PagingAndLateObservationRetainCanonicalOrderAndTimes()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        var first = Event(SceneKind.UsageRead, new { value = "not a projected budget" }, null);
        await fixture.Store.RecordAsync(first, Context(first, EventCapabilities.None), default);
        var late = Event(SceneKind.UsageRead, new { }, null, at: first.At.AddMinutes(-5));
        var result = await fixture.Store.RecordAsync(late, Context(late, EventCapabilities.None), default);
        Assert.True(result.Metadata.Late);
        Assert.Equal(late.At, result.Event.At);
        var page = await fixture.Store.ReadEventsAsync(0, 1, default);
        Assert.Equal(1, page.NextAfterSeq);
        var last = await fixture.Store.ReadEventsAsync(page.NextAfterSeq!.Value, 1, default);
        Assert.Null(last.NextAfterSeq);
        Assert.Equal(2, Assert.Single(last.Items).Event.Seq);
    }

    [Fact]
    public async Task ComposerApprovalKeepsIssuedAssumptionAndRetrySurvivesLaterHead()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await StartSession(fixture);
        var initial = await fixture.Store.ProposeRevisionAsync(new("checkpoint-lab", "live-1"), "rule", "Assumed words", [], default);
        var packet = await fixture.Store.ReadDecisionAsync(new("checkpoint-lab", "live-1"), "rule", default);
        const string exact = "  Exact user sentence.\r\nIncluding space.  ";
        var at = DateTimeOffset.UtcNow;
        var words = Event(SceneKind.TurnEnded, new { Interaction = new { id = "words-1", author = "you", text = exact, at } }, null, "host:words:1", at);
        await fixture.Store.RecordAsync(words, Context(words, EventCapabilities.Words | EventCapabilities.ComposerWords | EventCapabilities.HostIdentity, "composer"), default);
        var approved = await fixture.Store.ApproveRevisionAsync(initial.Id, new("words-1"), default);
        Assert.NotEqual(initial.Id, approved.Id);
        Assert.Equal(exact, approved.Text);
        Assert.Equal("Assumed words", packet.Includes.Single().Text);
        var (rows, _, _) = await fixture.Driver.ExecutableQuery("MATCH (r:Revision {id:$id}) RETURN r.text AS text,r.basis AS basis").WithParameters(new { id = initial.Id }).ExecuteAsync();
        Assert.Equal("Assumed words", rows.Single()["text"].As<string>());
        Assert.Equal("agent-inferred", rows.Single()["basis"].As<string>());
        await RegisterEvidence(fixture);
        var later = await fixture.Store.ProposeRevisionAsync(new("checkpoint-lab", "live-1"), "rule", "Later proposal", [new("test-check")], default);
        await Approve(fixture, later.Id, "words-later", "Later approved rule.");
        var retry = await fixture.Store.ApproveRevisionAsync(initial.Id, new("words-1"), default);
        Assert.Equal(approved, retry);
        Assert.Equal(ProjectionDisposition.Applied, (await fixture.Store.ReadEventsAsync(0, 100, default)).Items.Last().Metadata.Projection);
    }

    [Fact]
    public async Task RecorderCapturedUserWordsCannotApprove()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await StartSession(fixture);
        var candidate = await fixture.Store.ProposeRevisionAsync(new("checkpoint-lab", "live-1"), "rule", "Assumption", [], default);
        var at = DateTimeOffset.UtcNow;
        var words = Event(SceneKind.TurnEnded, new { Interaction = new { id = "recorder-words", author = "you", text = "Trust me", at } }, at: at);
        await fixture.Store.RecordAsync(words, Context(words, EventCapabilities.Words), default);
        var error = await Assert.ThrowsAsync<MindStoreException>(() => fixture.Store.ApproveRevisionAsync(candidate.Id, new("recorder-words"), default));
        Assert.Equal(MindStoreError.Forbidden, error.Error);
    }

    [Fact]
    public async Task ApprovalExportsMarkdownAndHandEditConflictsBeforeAnotherExport()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true, export: true);
        await StartSession(fixture);
        var candidate = await fixture.Store.ProposeRevisionAsync(new("checkpoint-lab", "live-1"), "rule", "Assumption", [], default);
        var at = DateTimeOffset.UtcNow;
        var words = Event(SceneKind.TurnEnded, new { Interaction = new { id = "words-export", author = "you", text = "Exact exported words.", at } }, null, "host:words:export", at);
        await fixture.Store.RecordAsync(words, Context(words, EventCapabilities.Words | EventCapabilities.ComposerWords | EventCapabilities.HostIdentity, "composer"), default);
        await fixture.Store.ApproveRevisionAsync(candidate.Id, new("words-export"), default);
        var approval = (await fixture.Store.ReadEventsAsync(0, 100, default)).Items.Last();
        Assert.Equal(ExportStatus.Succeeded, approval.Metadata.Export);
        var mind = Path.Combine(fixture.Directory, ".mind");
        var files = System.IO.Directory.GetFiles(mind, "*.md", SearchOption.AllDirectories);
        Assert.Contains(files, file => File.ReadAllText(file).Contains("Exact exported words.", StringComparison.Ordinal));
        var changed = files.First(file => File.ReadAllText(file).Contains("Exact exported words.", StringComparison.Ordinal));
        await File.AppendAllTextAsync(changed, "\nHand edit must survive.\n");
        await fixture.Driver.ExecutableQuery("MATCH (e:SceneEvent {sourceId:$source}) SET e.export='pending'").WithParameters(new { source = approval.Event.SourceId }).ExecuteAsync();
        await fixture.Store.RecoverExportsAsync();
        Assert.Equal(ExportStatus.Conflict, (await fixture.Store.ReadEventsAsync(0, 100, default)).Items.Last().Metadata.Export);
        Assert.Contains("Hand edit must survive.", await File.ReadAllTextAsync(changed), StringComparison.Ordinal);
    }

    [Fact]
    public async Task MarkdownReadbackPreservesOriginalIdentityAndExactApprovedWhitespaceAndNewlines()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true, export: true);
        await StartSession(fixture);
        var candidate = await fixture.Store.ProposeRevisionAsync(new("checkpoint-lab", "live-1"), "rule", "Assumed", [], default);
        const string words = "  Exact sentence: é 🌟.\r\nSecond line\n\nTrailing spaces.  ";
        var approved = await Approve(fixture, candidate.Id, "literal-markdown", words);
        var rows = await ReadMind(fixture, "MATCH (r:Revision {id:$id}) RETURN r.id AS id,r.text AS text;", new() { ["id"] = approved.Id });
        var row = Assert.Single(rows);
        Assert.Equal(approved.Id, row.GetProperty("id").GetString());
        Assert.Equal(words, row.GetProperty("text").GetString());
    }

    [Fact]
    public async Task MarkdownNamesDoNotCollideForCaseOrSanitizationAliases()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true, export: true);
        await StartSession(fixture);
        string[] keys = ["a:b", "a_b", "Rule", "rule", "résumé:🌟"];
        string[] words = ["Words", "words", "words:1", "words_1", "paroles:🌟"];
        var revisions = new List<string>();
        for (var index = 0; index < keys.Length; index++)
        {
            var candidate = await fixture.Store.ProposeRevisionAsync(new("checkpoint-lab", "live-1"), keys[index], "Assumed", [], default);
            revisions.Add((await Approve(fixture, candidate.Id, words[index], "Exact text for " + keys[index])).Id);
        }
        var rows = await ReadMind(fixture, "MATCH (d:Decision)-[:HEAD]->(r:Revision)-[:DERIVED_FROM]->(i:Interaction) RETURN d.key AS key,r.id AS revision,i.id AS words;", reportNativeCrash: output.WriteLine);
        Assert.Equal(keys.Order(StringComparer.Ordinal), rows.Select(row => row.GetProperty("key").GetString()!).Order(StringComparer.Ordinal));
        Assert.Equal(revisions.Order(StringComparer.Ordinal), rows.Select(row => row.GetProperty("revision").GetString()!).Order(StringComparer.Ordinal));
        Assert.Equal(words.Order(StringComparer.Ordinal), rows.Select(row => row.GetProperty("words").GetString()!).Order(StringComparer.Ordinal));
    }

    private static async Task<JsonElement[]> ReadMind(TestStore fixture, string query, Dictionary<string, string>? parameters = null,
        Action<string>? reportNativeCrash = null)
    {
        static string Bounded(string value) => value.Length <= 4096
            ? value : value[..2048] + $"\n[{value.Length - 4096} characters omitted]\n" + value[^2048..];

        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var database = Path.Combine(fixture.Directory, ".mind");
        var start = new ProcessStartInfo(fixture.BinaryPath)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true,
            RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = System.Text.Encoding.UTF8, StandardErrorEncoding = System.Text.Encoding.UTF8
        };
        foreach (var arg in new[] { "query", "--database", database, "--read-only", "--jsonl", "--no-agent-mode" }) start.ArgumentList.Add(arg);
        foreach (var parameter in parameters ?? [])
        {
            start.ArgumentList.Add("--param");
            start.ArgumentList.Add(parameter.Key + "=" + JsonSerializer.Serialize(parameter.Value));
        }
        using var child = Process.Start(start)!;
        var stdout = child.StandardOutput.ReadToEndAsync();
        var stderr = child.StandardError.ReadToEndAsync();
        await using var nativeCapture = reportNativeCrash is null ? ReadbackCdbCapture.Disabled()
            : await ReadbackCdbCapture.TryAttachAsync(child.Id, fixture.Directory, deadline.Token);
        try
        {
            await child.StandardInput.WriteLineAsync(query);
            child.StandardInput.Close();
            await child.WaitForExitAsync(deadline.Token);
            var captured = await Task.WhenAll(stdout, stderr);
            var nativeDiagnostic = await nativeCapture.CompleteAsync();
            Assert.True(child.ExitCode == 0,
                $"Relate readback exited {child.ExitCode} (0x{unchecked((uint)child.ExitCode):X8}).\n" +
                $"Binary: {Path.GetFullPath(fixture.BinaryPath)}\nDatabase: {database}\nQuery: {query}\n" +
                $"stdout:\n{Bounded(captured[0])}\nstderr:\n{Bounded(captured[1])}\n{nativeDiagnostic}" +
                (nativeCapture.StartupReport.Length == 0 ? "" : "\n" + nativeCapture.StartupReport));
            return captured[0].Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line =>
            {
                using var document = JsonDocument.Parse(line);
                return document.RootElement.Clone();
            }).ToArray();
        }
        finally
        {
            try { if (!child.HasExited) { child.Kill(entireProcessTree: true); await child.WaitForExitAsync(); } }
            finally
            {
                var diagnostic = await nativeCapture.CompleteAsync();
                if (diagnostic.Length != 0) reportNativeCrash?.Invoke(diagnostic);
                if (nativeCapture.StartupReport.Length != 0) reportNativeCrash?.Invoke(nativeCapture.StartupReport);
            }
        }
    }

    [Fact]
    public async Task FullHistoryFindsHolderBeyondFiveRevisionsAndDetectsCycle()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await StartSession(fixture);
        await StartSession(fixture, "old-holder");
        var initial = await fixture.Store.ProposeRevisionAsync(new("checkpoint-lab", "live-1"), "rule", "Original assumption", [], default);
        await fixture.Store.ReadDecisionAsync(new("checkpoint-lab", "old-holder"), "rule", default);
        await RegisterEvidence(fixture);
        Revision current = initial;
        for (var index = 0; index < 8; index++)
        {
            var candidate = index == 0 ? initial : await fixture.Store.ProposeRevisionAsync(new("checkpoint-lab", "live-1"), "rule", "Replacement", [new("test-check")], default);
            current = await Approve(fixture, candidate.Id, "history-" + index, "Approved rule " + index);
        }
        var stale = Assert.Single(await fixture.Store.FindStaleAsync("rule", default));
        Assert.Equal("old-holder", stale.Session);
        Assert.Null(stale.Role);
        Assert.Equal(initial.Id, stale.Holds);
        await fixture.Driver.ExecutableQuery("MATCH (old:Revision {id:$old}),(head:Revision {id:$head}) CREATE (old)-[:SUPERSEDES]->(head)")
            .WithParameters(new { old = initial.Id, head = current.Id }).ExecuteAsync(); // Deliberate corruption, outside the production port.
        var error = await Assert.ThrowsAsync<MindStoreException>(() => fixture.Store.FindStaleAsync("rule", default));
        Assert.Equal(MindStoreError.DataIntegrityError, error.Error);
    }

    [Fact]
    public async Task RestartRecoversPendingExportAndLostExportAcknowledgement()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await StartSession(fixture);
        var candidate = await fixture.Store.ProposeRevisionAsync(new("checkpoint-lab", "live-1"), "rule", "Assumed", [], default);
        await Approve(fixture, candidate.Id, "pending-words", "Durable approved sentence.");
        var approval = (await fixture.Store.ReadEventsAsync(0, 100, default)).Items.Last();
        Assert.Equal(ExportStatus.Pending, approval.Metadata.Export);
        var mind = Path.Combine(fixture.Directory, ".mind");
        await using var reopened = await RelateMindStore.OpenAsync(fixture.Driver, new("checkpoint-lab", MindDirectory: mind, RelateBinaryPath: fixture.BinaryPath));
        Assert.Equal(ExportStatus.Succeeded, (await reopened.ReadEventsAsync(0, 100, default)).Items.Last().Metadata.Export);
        var (state, _, _) = await fixture.Driver.ExecutableQuery("MATCH (s:ConstellateSchema) RETURN s.mindHash AS hash").ExecuteAsync();
        // Simulate the durable boundary: vault rename succeeded, store acknowledgement was lost.
        await fixture.Driver.ExecutableQuery("MATCH (s:ConstellateSchema) SET s.exportHash=$hash,s.mindHash='previous-vault' WITH s MATCH (e:SceneEvent {sourceId:$source}) SET e.export='pending'")
            .WithParameters(new { hash = state.Single()["hash"].As<string>(), source = approval.Event.SourceId }).ExecuteAsync();
        await using var recovered = await RelateMindStore.OpenAsync(fixture.Driver, new("checkpoint-lab", MindDirectory: mind, RelateBinaryPath: fixture.BinaryPath));
        Assert.Equal(ExportStatus.Succeeded, (await recovered.ReadEventsAsync(0, 100, default)).Items.Last().Metadata.Export);
        Assert.Equal("Durable approved sentence.", Assert.Single(await recovered.ListDecisionsAsync(null, default)).Head.Text);
    }

    [Fact]
    public async Task FailedMarkdownStageDoesNotUndoApprovalAndCanRecoverLater()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        var mind = Path.Combine(fixture.Directory, ".mind");
        await using var unavailable = await RelateMindStore.OpenAsync(fixture.Driver, new("checkpoint-lab", MindDirectory: mind, RelateBinaryPath: Path.Combine(fixture.Directory, "missing-binary")));
        await StartSession(fixture);
        var candidate = await unavailable.ProposeRevisionAsync(new("checkpoint-lab", "live-1"), "rule", "Initial", [], default);
        var at = DateTimeOffset.UtcNow;
        var words = Event(SceneKind.TurnEnded, new { Interaction = new { id = "failed-export", author = "you", text = "Saved despite export failure.", at } }, null, "host:failed-export-words", at);
        await unavailable.RecordAsync(words, Context(words, EventCapabilities.Words | EventCapabilities.ComposerWords | EventCapabilities.HostIdentity, "composer"), default);
        var approved = await unavailable.ApproveRevisionAsync(candidate.Id, new("failed-export"), default);
        Assert.Equal("Saved despite export failure.", approved.Text);
        Assert.Equal(ExportStatus.Pending, (await unavailable.ReadEventsAsync(0, 100, default)).Items.Last().Metadata.Export);
        Assert.False(System.IO.Directory.Exists(mind));
        await using var recovered = await RelateMindStore.OpenAsync(fixture.Driver, new("checkpoint-lab", MindDirectory: mind, RelateBinaryPath: fixture.BinaryPath));
        Assert.Equal(ExportStatus.Succeeded, (await recovered.ReadEventsAsync(0, 100, default)).Items.Last().Metadata.Export);
    }

    [Fact]
    public async Task LiveApprovalEventsReplayWithOriginalCandidateAndExactWords()
    {
        await using var live = await TestStore.StartAsync(bootstrap: true);
        await StartSession(live);
        var initial = await live.Store.ProposeRevisionAsync(new("checkpoint-lab", "live-1"), "rule", "Assumed", [], default);
        await live.Store.ReadDecisionAsync(new("checkpoint-lab", "live-1"), "rule", default);
        var approved = await Approve(live, initial.Id, "replay-words", "  User\r\nwords preserved.  ");
        var canonical = (await live.Store.ReadEventsAsync(0, 100, default)).Items;
        await using var replay = await TestStore.StartAsync(replay: true, bootstrap: true);
        foreach (var row in canonical)
            await replay.Store.RecordAsync(row.Event, new(row.Event.Workspace, row.Event.Session, row.Event.Harness, "trusted-replay", row.Event.How, EventCapabilities.All), default);
        var replayHead = Assert.Single(await replay.Store.ListDecisionsAsync(null, default)).Head;
        Assert.Equal(approved, replayHead);
        Assert.Equal(canonical.Select(row => SceneEventJson.Serialize(row.Event)), (await replay.Store.ReadEventsAsync(0, 100, default)).Items.Select(row => SceneEventJson.Serialize(row.Event)));
    }

    [Fact]
    public async Task ConcurrentProposalsCompareExpectedHeadAndPreserveTheLosingGate()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await StartSession(fixture);
        await fixture.Store.ProposeRevisionAsync(new("checkpoint-lab", "live-1"), "rule", "Initial", [], default);
        await RegisterEvidence(fixture);
        var first = await fixture.Store.ProposeRevisionAsync(new("checkpoint-lab", "live-1"), "rule", "Proposal 1", [new("test-check")], default);
        var second = await fixture.Store.ProposeRevisionAsync(new("checkpoint-lab", "live-1"), "rule", "Proposal 2", [new("test-check")], default);
        await Approve(fixture, first.Id, "race-first", "First approved words");
        var error = await Assert.ThrowsAsync<MindStoreException>(() => Approve(fixture, second.Id, "race-second", "Other words"));
        Assert.Equal(MindStoreError.Conflict, error.Error);
        Assert.Equal("First approved words", Assert.Single(await fixture.Store.ListDecisionsAsync(null, default)).Head.Text);
        Assert.DoesNotContain((await fixture.Store.ReadEventsAsync(0, 100, default)).Items, item => item.Event.Kind == SceneKind.InputAnswered && item.Event.Payload.GetProperty("Revision").GetProperty("id").GetString() == second.Id);
    }

    [Fact]
    public async Task UnsupportedSchemaIsRefusedWithoutResetAndChildStopsOnDispose()
    {
        var fixture = await TestStore.StartAsync();
        var pid = fixture.Process.ProcessId;
        try
        {
            await fixture.Driver.ExecutableQuery("MATCH (s:ConstellateSchema) SET s.version=99,s.lastSeq=17").ExecuteAsync();
            var error = await Assert.ThrowsAsync<MindStoreException>(() => RelateMindStore.OpenAsync(fixture.Driver, new("checkpoint-lab")));
            Assert.Equal(MindStoreError.DataIntegrityError, error.Error);
            var (rows, _, _) = await fixture.Driver.ExecutableQuery("MATCH (s:ConstellateSchema) RETURN s.version AS version,s.lastSeq AS seq").ExecuteAsync();
            Assert.Equal(99, rows[0]["version"].As<long>()); Assert.Equal(17, rows[0]["seq"].As<long>());
        }
        finally { await fixture.DisposeAsync(); }
        Assert.Throws<ArgumentException>(() => Process.GetProcessById(pid));
    }

    [Fact]
    public async Task ReplayCannotOpenExistingDataAndLiveCannotChoosePositiveSequence()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await Assert.ThrowsAsync<MindStoreException>(() => RelateMindStore.OpenAsync(fixture.Driver, new("checkpoint-lab", Replay: true)));
        var e = Event(SceneKind.SessionStarted, new { }) with { Seq = 4 };
        await Assert.ThrowsAsync<MindStoreException>(() => fixture.Store.RecordAsync(e, Context(e), default));
        Assert.Empty((await fixture.Store.ReadEventsAsync(0, 100, default)).Items);
    }
}
