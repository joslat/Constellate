using Constellate.Contracts;
using Neo4j.Driver;
using System.Text.Json;
using Xunit;
using Xunit.Abstractions;

namespace Constellate.Store.Relate.Tests;

public sealed class SharedMindLifecycleTests(ITestOutputHelper output)
{
    [Fact]
    public async Task ReconciliationWithoutBoundWorkspaceRejectsBeforeAnyImportedFragments()
    {
        await using var fixture = await TestStore.StartAsync();
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        await repo.WriteMindAsync("Source claim only."); await repo.CommitAsync();
        var source = await repo.BindAsync(fixture.BinaryPath); var snapshot = await source.CaptureAsync();
        await using var store = await RelateMindStore.OpenAsync(fixture.Driver, new("checkpoint-lab", MindDirectory: source.MindDirectory, SharedMind: source));
        var failure = await Assert.ThrowsAsync<MindStoreException>(() => store.ReconcileMindAsync(snapshot, new(source.Identity, 0), default));
        Assert.Equal(MindStoreError.Conflict, failure.Error);
        var state = await store.ReadSharedMindStateAsync(default);
        Assert.Equal(0, state.LifecycleVersion); Assert.Equal(0, state.CanonicalSeq);
        Assert.Empty(state.Sources); Assert.Empty(state.ImportedClaims); Assert.Empty(state.FileCandidates);
        var (rows, _, _) = await fixture.Driver.ExecutableQuery("MATCH (n) WHERE NOT n:ConstellateSchema RETURN count(n) AS count").ExecuteAsync();
        Assert.Equal(0, Assert.Single(rows)["count"].As<long>());
        Assert.Empty((await store.ReadEventsAsync(0, 100, default)).Items);
        Assert.Equal(snapshot.ObservedDigest, (await source.CaptureAsync()).ObservedDigest);
    }

    [Fact]
    public async Task NewUnchangedObservationCannotRefreshPendingCandidateAfterRealHeadApproval()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        await repo.WriteMindAsync("Imported A."); await repo.CommitAsync();
        var source = await repo.BindAsync(fixture.BinaryPath);
        await using var store = await RelateMindStore.OpenAsync(fixture.Driver, new("checkpoint-lab", MindDirectory: source.MindDirectory, SharedMind: source));
        await store.ReconcileMindAsync(await source.CaptureAsync(), new(source.Identity, 0), default);
        await repo.WriteMindAsync("File edit B."); var b = await source.CaptureAsync();
        var oldRequest = new MindSourceContext(source.Identity, 1);
        var oldResult = await store.ReconcileMindAsync(b, oldRequest, default);
        Assert.Single(oldResult.CandidateIds);
        await StartAsync(store);
        var file = new SceneEvent(0, "source-file", DateTimeOffset.UtcNow, "checkpoint-lab", "source-session", HarnessId.Copilot,
            SceneKind.FileWritten, Observed.Reported, JsonSerializer.SerializeToElement(new { Artifact = new { id = "source-artifact", path = "ImportBatch.cs", digest = "synthetic-artifact" } }));
        await store.RecordAsync(file, new("checkpoint-lab", "source-session", HarnessId.Copilot, "source-recorder", Observed.Observed, EventCapabilities.Files), default);
        var checkAt = DateTimeOffset.UtcNow;
        var check = new SceneEvent(0, "source-check", checkAt, "checkpoint-lab", null, HarnessId.Copilot, SceneKind.CheckRecorded,
            Observed.Reported, JsonSerializer.SerializeToElement(new { Check = new { id = "source-check", passed = false, at = checkAt }, Artifact = new { id = "source-artifact" } }));
        await store.RecordAsync(check, new("checkpoint-lab", null, HarnessId.Copilot, "checks", Observed.Observed, EventCapabilities.Checks), default);
        var proposal = await store.ProposeRevisionAsync(new("checkpoint-lab", "source-session"), "rule", "Session proposal.", [new("source-check")], default);
        var at = DateTimeOffset.UtcNow; const string exact = "Actual new composer rule.";
        var words = new SceneEvent(0, "source-composer", at, "checkpoint-lab", null, HarnessId.Copilot, SceneKind.TurnEnded,
            Observed.Reported, JsonSerializer.SerializeToElement(new { Interaction = new { id = "source-words", author = "you", text = exact, at } }));
        await store.RecordAsync(words, new("checkpoint-lab", null, HarnessId.Copilot, "composer", Observed.Observed,
            EventCapabilities.Words | EventCapabilities.ComposerWords | EventCapabilities.HostIdentity), default);
        var approved = await store.ApproveRevisionAsync(proposal.Id, new("source-words"), default);
        var before = await store.ReadSharedMindStateAsync(default);
        Assert.Equal(JsonSerializer.Serialize(oldResult), JsonSerializer.Serialize(await store.ReconcileMindAsync(b, oldRequest, default)));
        var failure = await Assert.ThrowsAsync<MindStoreException>(() => store.ReconcileMindAsync(b, new(source.Identity, 2), default));
        Assert.Equal(MindStoreError.Conflict, failure.Error);
        Assert.Equal(JsonSerializer.Serialize(before), JsonSerializer.Serialize(await store.ReadSharedMindStateAsync(default)));
        Assert.Equal(approved, Assert.Single(await store.ListDecisionsAsync(null, default)).Head);
        Assert.Equal(exact, approved.Text);
        Assert.Equal(b.ObservedDigest, (await source.CaptureAsync()).ObservedDigest);
        var (rows, _, _) = await fixture.Driver.ExecutableQuery("MATCH (i:SharedMindImport) RETURN count(i) AS count").ExecuteAsync();
        Assert.Equal(2, Assert.Single(rows)["count"].As<long>());
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("different-source")]
    public async Task PendingExportSourceMustBeVerifiedBeforeMigrationOrRecovery(string shape)
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        var source = await repo.BindAsync(fixture.BinaryPath);
        var observed = await StartAsync(fixture.Store);
        await fixture.Driver.ExecutableQuery("MATCH (s:ConstellateSchema) SET s.version=1 WITH s MATCH (e:SceneEvent {sourceId:$id}) SET e.export='pending',e.exportSource=$source")
            .WithParameters(new { id = observed.Event.SourceId, source = shape == "unknown" ? null : "mind:another-source" }).ExecuteAsync();
        var failure = await Assert.ThrowsAsync<MindStoreException>(() => RelateMindStore.OpenAsync(fixture.Driver,
            new("checkpoint-lab", MindDirectory: source.MindDirectory, RelateBinaryPath: fixture.BinaryPath, SharedMind: source)));
        Assert.Equal(MindStoreError.Conflict, failure.Error);
        var (rows, _, _) = await fixture.Driver.ExecutableQuery("MATCH (s:ConstellateSchema) RETURN s.version AS version,s.lastSeq AS seq").ExecuteAsync();
        Assert.Equal(1, Assert.Single(rows)["version"].As<long>());
        Assert.Equal(observed.Receipt.Seq, rows[0]["seq"].As<long>());
        Assert.Equal(observed.Receipt, Assert.Single((await fixture.Store.ReadEventsAsync(0, 100, default)).Items).Receipt);
        Assert.False(Directory.Exists(source.MindDirectory));
    }

    [Fact]
    public async Task ANewSourceCannotChooseAnOlderCommitAsItsInitialHistoricalAuthority()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        await repo.WriteMindAsync("Old A."); await repo.CommitAsync();
        var old = await repo.BindAsync(fixture.BinaryPath);
        await repo.WriteMindAsync("Current B."); await repo.CommitAsync();
        var stale = await repo.BindAsync(fixture.BinaryPath, old.Identity);
        var failure = await Assert.ThrowsAsync<MindStoreException>(() => RelateMindStore.OpenAsync(fixture.Driver,
            new("checkpoint-lab", MindDirectory: stale.MindDirectory, RelateBinaryPath: fixture.BinaryPath, SharedMind: stale)));
        Assert.Equal(MindStoreError.Conflict, failure.Error);
        Assert.Empty(await fixture.Store.ListDecisionsAsync(null, default));
        Assert.Empty((await fixture.Store.ReadSharedMindStateAsync(default)).Sources);
    }

    [Fact]
    public async Task SupportedMigrationPreservesOriginalFactsSequenceAndReceipts()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        var source = await repo.BindAsync(fixture.BinaryPath);
        var original = await StartAsync(fixture.Store);
        var rule = await fixture.Store.ProposeRevisionAsync(new("checkpoint-lab", "source-session"), "existing.rule", "Existing words.", [], default);
        var events = await fixture.Store.ReadEventsAsync(0, 100, default);
        await fixture.Driver.ExecutableQuery("MATCH (s:ConstellateSchema) SET s.version=1 REMOVE s.lifecycleVersion").ExecuteAsync();
        await using var migrated = await RelateMindStore.OpenAsync(fixture.Driver,
            new("checkpoint-lab", MindDirectory: source.MindDirectory, RelateBinaryPath: fixture.BinaryPath, SharedMind: source));
        var state = await migrated.ReadSharedMindStateAsync(default);
        Assert.Equal(events.Items.Last().Event.Seq, state.CanonicalSeq); Assert.Equal(0, state.LifecycleVersion);
        Assert.Equal(JsonSerializer.Serialize(events), JsonSerializer.Serialize(await migrated.ReadEventsAsync(0, 100, default)));
        Assert.Equal(rule, Assert.Single(await migrated.ListDecisionsAsync(null, default)).Head);
        Assert.Equal(JsonSerializer.Serialize(original), JsonSerializer.Serialize(await migrated.RecordAsync(original.Event with { Seq = 0 },
            new("checkpoint-lab", "source-session", HarnessId.Copilot, "source-recorder", Observed.Observed, EventCapabilities.Lifecycle), default)));
        var (rows, _, _) = await fixture.Driver.ExecutableQuery("MATCH (s:ConstellateSchema) RETURN s.version AS version").ExecuteAsync();
        Assert.Equal(2, Assert.Single(rows)["version"].As<long>()); // The legacy writer's exact-v1 gate now refuses it.
    }

    private static Task<RecordedEvent> StartAsync(RelateMindStore store)
    {
        var observed = new SceneEvent(0, "source-start", DateTimeOffset.UtcNow, "checkpoint-lab", "source-session", HarnessId.Copilot,
            SceneKind.SessionStarted, Observed.Reported, JsonSerializer.SerializeToElement(new { Task = new { id = "resume-import" } }));
        return store.RecordAsync(observed, new("checkpoint-lab", "source-session", HarnessId.Copilot, "source-recorder", Observed.Observed, EventCapabilities.Lifecycle), default);
    }

    [Fact]
    public async Task StructuralWorkingChangeRollsBackBaselineAndAllLifecycleFragments()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        await repo.WriteMindAsync("Known words."); await repo.CommitAsync();
        var source = await repo.BindAsync(fixture.BinaryPath);
        var path = Path.Combine(source.MindDirectory, "Revision", "revision.md");
        var changed = (await File.ReadAllTextAsync(path)).Replace("basis: tool-observed", "basis: agent-inferred", StringComparison.Ordinal);
        await File.WriteAllTextAsync(path, changed);
        var snapshot = await source.CaptureAsync();
        await using var store = await RelateMindStore.OpenAsync(fixture.Driver,
            new("checkpoint-lab", MindDirectory: source.MindDirectory, SharedMind: source));
        var error = await Assert.ThrowsAsync<MindStoreException>(() => store.ReconcileMindAsync(snapshot, new(source.Identity, 0), default));
        Assert.Equal(MindStoreError.Conflict, error.Error);
        Assert.Empty(await store.ListDecisionsAsync(null, default));
        var state = await store.ReadSharedMindStateAsync(default);
        Assert.Empty(state.Sources); Assert.Empty(state.ImportedClaims); Assert.Empty(state.FileCandidates);
        Assert.Equal(0, state.CanonicalSeq); Assert.Equal(0, state.LifecycleVersion);
        Assert.Equal(changed, await File.ReadAllTextAsync(path));
        var (rows, _, _) = await fixture.Driver.ExecutableQuery("MATCH (n) WHERE n:Revision OR n:SharedMindImport OR n:SharedMindNote RETURN count(n) AS count").ExecuteAsync();
        Assert.Equal(0, Assert.Single(rows)["count"].As<long>());
    }

    [Fact]
    public async Task UnrelatedNoteChangesRetainCandidateIdentityAndOldRetriesCannotResurrectEpisodes()
    {
        var phase = "fixture-open";
        var bodyCompleted = false;
        Exception? bodyError = null;
        Exception? beforeRepositoryCleanup = null;
        void Report(Exception error, string boundary)
        {
            try
            {
                var repositoryCleanupFrame = error.StackTrace?.Contains("SourceRepository.DisposeAsync", StringComparison.Ordinal) == true;
                output.WriteLine($"Lifecycle failure diagnostic v1 boundary={boundary} phase={phase} body-completed={bodyCompleted} body-error-category={bodyError?.GetType().Name ?? "not reported"} error-category={error.GetType().Name} repository-cleanup-frame={repositoryCleanupFrame}");
                if (LocalProcessFailureObservation.TryRead(error) is { } observation) output.WriteLine(ProcessFailureOutput.Format(observation));
            }
            catch { /* Diagnostics cannot replace a body or cleanup exception. */ }
        }
        try
        {
            await using var fixture = await TestStore.StartAsync(bootstrap: true);
            phase = "repository-open";
            await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
            try
            {
                phase = "initial-notes";
                await repo.WriteMindAsync("First A.");
                var decision = Path.Combine(repo.Checkout, ".mind", "Decision", "rule.md");
                var revision = Path.Combine(repo.Checkout, ".mind", "Revision", "revision.md");
                var second = Path.Combine(repo.Checkout, ".mind", "Revision", "second.md");
                await File.WriteAllTextAsync(Path.Combine(repo.Checkout, ".mind", "Decision", "second.md"),
                    (await File.ReadAllTextAsync(decision)).Replace("name: rule", "name: second", StringComparison.Ordinal)
                        .Replace("key: rule", "key: second", StringComparison.Ordinal).Replace("Revision/revision", "Revision/second", StringComparison.Ordinal));
                await File.WriteAllTextAsync(second, (await File.ReadAllTextAsync(revision)).Replace("name: revision", "name: second", StringComparison.Ordinal)
                    .Replace("id: r1", "id: r2", StringComparison.Ordinal).Replace("First A.", "Second A.", StringComparison.Ordinal));
                await repo.CommitAsync();
                phase = "source-binding";
                var source = await repo.BindAsync(fixture.BinaryPath);
                phase = "store-open";
                await using var store = await RelateMindStore.OpenAsync(fixture.Driver, new("checkpoint-lab", MindDirectory: source.MindDirectory, SharedMind: source));
                try
                {
                    phase = "baseline";
                    await store.ReconcileMindAsync(await source.CaptureAsync(), new(source.Identity, 0), default);
                    var firstText = await File.ReadAllTextAsync(revision); var secondText = await File.ReadAllTextAsync(second);
                    phase = "first-b-candidate";
                    await File.WriteAllTextAsync(revision, firstText.Replace("First A.", "First B.", StringComparison.Ordinal));
                    var b = await source.CaptureAsync();
                    var first = await store.ReconcileMindAsync(b, new(source.Identity, 1), default);
                    var firstId = Assert.Single(first.CandidateIds);
                    phase = "unrelated-note";
                    await File.WriteAllTextAsync(second, secondText.Replace("Second A.", "Second B.", StringComparison.Ordinal));
                    await store.ReconcileMindAsync(await source.CaptureAsync(), new(source.Identity, 2), default);
                    var both = await store.ReadSharedMindStateAsync(default);
                    Assert.Equal(firstId, Assert.Single(both.FileCandidates, candidate => candidate.ProposedText == "First B.").Id);
                    phase = "first-c-candidate";
                    await File.WriteAllTextAsync(revision, firstText.Replace("First A.", "First C.", StringComparison.Ordinal));
                    await store.ReconcileMindAsync(await source.CaptureAsync(), new(source.Identity, 3), default);
                    phase = "returned-b-candidate";
                    await File.WriteAllTextAsync(revision, firstText.Replace("First A.", "First B.", StringComparison.Ordinal));
                    await store.ReconcileMindAsync(await source.CaptureAsync(), new(source.Identity, 4), default);
                    var current = await store.ReadSharedMindStateAsync(default);
                    var returned = Assert.Single(current.FileCandidates, candidate => candidate.ProposedText == "First B.");
                    Assert.NotEqual(firstId, returned.Id); Assert.Equal(3, returned.NoteGeneration);
                    phase = "historical-retry-assertions";
                    Assert.Equal(JsonSerializer.Serialize(first), JsonSerializer.Serialize(await store.ReconcileMindAsync(b, new(source.Identity, 1), default)));
                    Assert.Equal(JsonSerializer.Serialize(current), JsonSerializer.Serialize(await store.ReadSharedMindStateAsync(default)));
                    var stale = await Assert.ThrowsAsync<MindStoreException>(() => store.ReconcileMindAsync(b, new(source.Identity, 2), default));
                    Assert.Equal(MindStoreError.Conflict, stale.Error);
                    bodyCompleted = true;
                }
                catch (Exception error)
                {
                    bodyError = error;
                    Report(error, "body-before-store-cleanup");
                    throw;
                }
            }
            catch (Exception error)
            {
                beforeRepositoryCleanup = error;
                if (!ReferenceEquals(error, bodyError))
                {
                    Report(error, "before-repository-cleanup");
                }
                throw;
            }
        }
        catch (Exception error)
        {
            if (!ReferenceEquals(error, beforeRepositoryCleanup)) Report(error, "owner-exit");
            throw;
        }
    }

    [Fact]
    public async Task PinnedAbsenceSurvivesLaterHeadCreationAndCannotImportNewHistory()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        var absent = await repo.BindAsync(fixture.BinaryPath);
        await using var first = await RelateMindStore.OpenAsync(fixture.Driver, new("checkpoint-lab", MindDirectory: absent.MindDirectory, SharedMind: absent));
        await first.ReconcileMindAsync(await absent.CaptureAsync(), new(absent.Identity, 0), default);
        await repo.WriteMindAsync("Later history."); await repo.CommitAsync();
        var current = await repo.BindAsync(fixture.BinaryPath);
        await using var reopened = await RelateMindStore.OpenAsync(fixture.Driver, new("checkpoint-lab", MindDirectory: current.MindDirectory, SharedMind: current));
        var source = Assert.Single((await reopened.ReadSharedMindStateAsync(default)).Sources);
        Assert.Null(source.Identity.BaselineCommit); Assert.Null(source.Identity.BaselineTree);
        var pinned = await repo.BindAsync(fixture.BinaryPath, source.Identity);
        var snapshot = await pinned.CaptureAsync();
        await Assert.ThrowsAsync<MindStoreException>(() => reopened.ReconcileMindAsync(snapshot, new(source.Identity, 1), default));
        Assert.Empty(await reopened.ListDecisionsAsync(null, default));
        Assert.Equal(1, Assert.Single((await reopened.ReadSharedMindStateAsync(default)).Sources).Version);
    }

    [Fact]
    public async Task ImportedStateClaimSurvivesRealApprovalAndReadFenceNeverExceedsItsCanonicalPrefix()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        await repo.WriteMindAsync("Imported original."); await repo.CommitAsync();
        var source = await repo.BindAsync(fixture.BinaryPath); var snapshot = await source.CaptureAsync();
        await using var store = await RelateMindStore.OpenAsync(fixture.Driver, new("checkpoint-lab", MindDirectory: source.MindDirectory, SharedMind: source));
        await store.ReconcileMindAsync(snapshot, new(source.Identity, 0), default);
        await StartAsync(store);
        var file = new SceneEvent(0, "source-file", DateTimeOffset.UtcNow, "checkpoint-lab", "source-session", HarnessId.Copilot,
            SceneKind.FileWritten, Observed.Reported, JsonSerializer.SerializeToElement(new { Artifact = new { id = "source-artifact", path = "ImportBatch.cs", digest = "synthetic-artifact" } }));
        await store.RecordAsync(file, new("checkpoint-lab", "source-session", HarnessId.Copilot, "source-recorder", Observed.Observed, EventCapabilities.Files), default);
        var checkAt = DateTimeOffset.UtcNow;
        var check = new SceneEvent(0, "source-check", checkAt, "checkpoint-lab", null, HarnessId.Copilot, SceneKind.CheckRecorded,
            Observed.Reported, JsonSerializer.SerializeToElement(new { Check = new { id = "source-check", passed = false, at = checkAt }, Artifact = new { id = "source-artifact" } }));
        await store.RecordAsync(check, new("checkpoint-lab", null, HarnessId.Copilot, "checks", Observed.Observed, EventCapabilities.Checks), default);
        var candidate = await store.ProposeRevisionAsync(new("checkpoint-lab", "source-session"), "rule", "Agent proposal.", [new("source-check")], default);
        var at = DateTimeOffset.UtcNow; const string exact = "  Actual composer words.\r\nKept as typed.  ";
        var words = new SceneEvent(0, "source-composer", at, "checkpoint-lab", null, HarnessId.Copilot, SceneKind.TurnEnded,
            Observed.Reported, JsonSerializer.SerializeToElement(new { Interaction = new { id = "source-words", author = "you", text = exact, at } }));
        await store.RecordAsync(words, new("checkpoint-lab", null, HarnessId.Copilot, "composer", Observed.Observed,
            EventCapabilities.Words | EventCapabilities.ComposerWords | EventCapabilities.HostIdentity), default);
        var approval = store.ApproveRevisionAsync(candidate.Id, new("source-words"), default);
        var reads = Enumerable.Range(0, 4).Select(_ => store.ReadSharedMindStateAsync(default)).ToArray();
        await Task.WhenAll(reads.Append<Task>(approval));
        var result = await approval; Assert.Equal(exact, result.Text);
        var prefix = await store.ReadEventsAsync(0, 100, default);
        foreach (var read in reads)
        {
            var state = await read;
            Assert.Equal(state.CanonicalSeq, prefix.Items.Count(item => item.Event.Seq <= state.CanonicalSeq));
            Assert.Equal(1, state.LifecycleVersion);
            Assert.Equal("approved", Assert.Single(Assert.Single(state.ImportedClaims).Claims.Revisions).State);
            Assert.Empty(state.FileCandidates);
        }
        await store.ReconcileMindAsync(snapshot, new(source.Identity, 1), default);
        Assert.Equal(exact, Assert.Single(await store.ListDecisionsAsync(null, default)).Head.Text);
        var (rows, _, _) = await fixture.Driver.ExecutableQuery("MATCH (r:Revision {id:'r1'}) RETURN r.state AS state,r.origin AS origin").ExecuteAsync();
        Assert.Equal("superseded", Assert.Single(rows)["state"].As<string>());
        Assert.Equal("approved", JsonSerializer.Deserialize<SharedMindOrigin>(rows[0]["origin"].As<string>())!.OriginalState);
    }

    [Fact]
    public async Task LinkedIdenticalHistoryCanBeObservedButDivergentHeadsCannotReplaceLiveFacts()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        await repo.WriteMindAsync("Known head."); await repo.CommitAsync();
        var source = await repo.BindAsync(fixture.BinaryPath);
        await using var home = await RelateMindStore.OpenAsync(fixture.Driver, new("checkpoint-lab", MindDirectory: source.MindDirectory, SharedMind: source));
        await home.ReconcileMindAsync(await source.CaptureAsync(), new(source.Identity, 0), default);
        var linked = Path.Combine(repo.Root, "linked");
        await repo.GitAsync("worktree", "add", "--quiet", "--detach", linked);
        var other = await SharedMindSourceBinding.OpenAsync("checkpoint-lab", linked, repo.PrivateRoot, fixture.BinaryPath);
        await using (var same = await RelateMindStore.OpenAsync(fixture.Driver, new("checkpoint-lab", MindDirectory: other.MindDirectory, SharedMind: other)))
        {
            var reused = await same.ReconcileMindAsync(await other.CaptureAsync(), new(other.Identity, 0), default);
            Assert.Empty(reused.ImportedRevisionIds); Assert.Empty(reused.CandidateIds);
            Assert.Equal(2, (await same.ReadSharedMindStateAsync(default)).Sources.Count);
        }
        var revision = Path.Combine(linked, ".mind", "Revision", "revision.md");
        await File.WriteAllTextAsync(revision, (await File.ReadAllTextAsync(revision)).Replace("Known head.", "Conflicting history.", StringComparison.Ordinal));
        await repo.GitAsync("-C", linked, "add", ".mind");
        await repo.GitAsync("-C", linked, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "commit", "--quiet", "-m", "Divergent history");
        var divergent = await SharedMindSourceBinding.OpenAsync("checkpoint-lab", linked, repo.PrivateRoot, fixture.BinaryPath);
        await using var conflicting = await RelateMindStore.OpenAsync(fixture.Driver, new("checkpoint-lab", MindDirectory: divergent.MindDirectory, SharedMind: divergent));
        var divergentSnapshot = await divergent.CaptureAsync();
        var error = await Assert.ThrowsAsync<MindStoreException>(() => conflicting.ReconcileMindAsync(divergentSnapshot, new(divergent.Identity, 0), default));
        Assert.Equal(MindStoreError.Conflict, error.Error);
        Assert.Equal("Known head.", Assert.Single(await home.ListDecisionsAsync(null, default)).Head.Text);
    }

    [Fact]
    public async Task OwnedRelateRestartRetainsSourceCandidatesCanonicalReceiptsAndImmutableRetry()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        await repo.WriteMindAsync("Published words."); await repo.CommitAsync();
        var source = await repo.BindAsync(fixture.BinaryPath);
        MindLoadResult edit; MindSnapshot edited; SharedMindState before; EventPage events;
        await using (var store = await RelateMindStore.OpenAsync(fixture.Driver, new("checkpoint-lab", MindDirectory: source.MindDirectory, SharedMind: source)))
        {
            await store.ReconcileMindAsync(await source.CaptureAsync(), new(source.Identity, 0), default);
            await StartAsync(store);
            await repo.WriteMindAsync("Pending words."); edited = await source.CaptureAsync();
            edit = await store.ReconcileMindAsync(edited, new(source.Identity, 1), default);
            before = await store.ReadSharedMindStateAsync(default); events = await store.ReadEventsAsync(0, 100, default);
        }
        await fixture.Store.DisposeAsync(); await fixture.Process.DisposeAsync();
        await using var restarted = await RelateProcess.StartAsync(new(fixture.BinaryPath, Path.Combine(fixture.Directory, ".relate", "store")));
        await using var reopened = await RelateMindStore.OpenAsync(restarted.Driver, new("checkpoint-lab", MindDirectory: source.MindDirectory, SharedMind: source));
        Assert.Equal(JsonSerializer.Serialize(before), JsonSerializer.Serialize(await reopened.ReadSharedMindStateAsync(default)));
        Assert.Equal(JsonSerializer.Serialize(events), JsonSerializer.Serialize(await reopened.ReadEventsAsync(0, 100, default)));
        Assert.Equal(JsonSerializer.Serialize(edit), JsonSerializer.Serialize(await reopened.ReconcileMindAsync(edited, new(source.Identity, 1), default)));
        Assert.Equal("Published words.", Assert.Single(await reopened.ListDecisionsAsync(null, default)).Head.Text);
        Assert.Equal("Pending words.", Assert.Single((await reopened.ReadSharedMindStateAsync(default)).FileCandidates).ProposedText);
    }

    [Fact]
    public async Task TrustedBaselineImportsOriginalFactsAndOriginWithoutHistoricalEventsOrActors()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        const string words = "  Imported é 🌟.\r\nExact words.  ";
        await repo.WriteMindAsync(words); await repo.CommitAsync();
        var source = await repo.BindAsync(fixture.BinaryPath);
        var (graph, digest) = await ClaimsAsync(repo, words);
        await fixture.Store.DisposeAsync();
        await using var store = await RelateMindStore.OpenAsync(fixture.Driver,
            new("checkpoint-lab", MindDirectory: source.MindDirectory, RelateBinaryPath: fixture.BinaryPath, SharedMind: source));
        var result = await store.ReconcileMindAsync(new(digest, graph, digest, graph), new(source.Identity, 0), default);
        Assert.Equal(MindLoadDisposition.Imported, result.Disposition);
        Assert.Equal(new[] { "r1" }, result.ImportedRevisionIds);
        Assert.Empty(result.CandidateIds);
        var head = Assert.Single(await store.ListDecisionsAsync(null, default)).Head;
        Assert.Equal("r1", head.Id); Assert.Equal(words, head.Text); Assert.Equal("approved", head.State);
        Assert.NotNull(head.Origin); Assert.Equal(source.Identity.SourceId, head.Origin.SourceId);
        Assert.Equal(source.Identity.BaselineCommit, head.Origin.BaselineCommit);
        Assert.Equal("approved", head.Origin.OriginalState);
        Assert.Empty((await store.ReadEventsAsync(0, 100, default)).Items);
        var state = await store.ReadSharedMindStateAsync(default);
        Assert.Equal(0, state.CanonicalSeq); Assert.Equal(1, state.LifecycleVersion);
        Assert.Single(state.Sources); Assert.Single(state.ImportedClaims); Assert.Empty(state.FileCandidates);
        var (rows, _, _) = await fixture.Driver.ExecutableQuery("MATCH (n) WHERE n:Session OR n:Interaction OR n:Packet OR n:Check OR n:LedgerApproval RETURN count(n) AS count").ExecuteAsync();
        Assert.Equal(0, rows.Single()["count"].As<long>());
    }

    [Fact]
    public async Task ObservationRetryAndPerNoteRevertDoNotReactivateRetiredCandidates()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        await repo.WriteMindAsync("Published A."); await repo.CommitAsync();
        var source = await repo.BindAsync(fixture.BinaryPath);
        var (baseline, baselineDigest) = await ClaimsAsync(repo, "Published A.");
        await fixture.Store.DisposeAsync();
        await using var store = await RelateMindStore.OpenAsync(fixture.Driver,
            new("checkpoint-lab", MindDirectory: source.MindDirectory, RelateBinaryPath: fixture.BinaryPath, SharedMind: source));
        var original = new MindSnapshot(baselineDigest, baseline, baselineDigest, baseline);
        var first = await store.ReconcileMindAsync(original, new(source.Identity, 0), default);
        var noOp = await store.ReconcileMindAsync(original, new(source.Identity, 1), default);
        Assert.Equal(1, noOp.Receipt.CheckpointVersion);
        Assert.Equal(1, (await store.ReadSharedMindStateAsync(default)).LifecycleVersion);
        await repo.WriteMindAsync("Proposed B.");
        var (changed, changedDigest) = await ClaimsAsync(repo, "Proposed B.");
        var edit = new MindSnapshot(baselineDigest, baseline, changedDigest, changed);
        var candidate = await store.ReconcileMindAsync(edit, new(source.Identity, 1), default);
        Assert.Equal(MindLoadDisposition.PendingReview, candidate.Disposition);
        var oldId = Assert.Single(candidate.CandidateIds);
        Assert.Equal("Published A.", Assert.Single(await store.ListDecisionsAsync(null, default)).Head.Text);
        Assert.True(Assert.Single((await store.ReadSharedMindStateAsync(default)).Sources).PublicationBlocked);
        await repo.WriteMindAsync("Published A.");
        var reverted = await store.ReconcileMindAsync(original, new(source.Identity, 2), default);
        Assert.Empty(reverted.CandidateIds);
        Assert.Equal(3, reverted.Receipt.CheckpointVersion);
        Assert.Equal(JsonSerializer.Serialize(first), JsonSerializer.Serialize(await store.ReconcileMindAsync(original, new(source.Identity, 0), default)));
        Assert.Equal(JsonSerializer.Serialize(candidate), JsonSerializer.Serialize(await store.ReconcileMindAsync(edit, new(source.Identity, 1), default)));
        Assert.Empty((await store.ReadSharedMindStateAsync(default)).FileCandidates);
        await repo.WriteMindAsync("Proposed B.");
        var next = await store.ReconcileMindAsync(edit, new(source.Identity, 3), default);
        Assert.NotEqual(oldId, Assert.Single(next.CandidateIds));
        var current = Assert.Single((await store.ReadSharedMindStateAsync(default)).FileCandidates);
        Assert.Equal(3, current.NoteGeneration);
        Assert.Equal("Proposed B.", current.ProposedText);
        Assert.Empty((await store.ReadEventsAsync(0, 100, default)).Items);
    }

    [Fact]
    public async Task InvalidGraphAndPrecancelledImportCannotLeaveSourceOrRuleFragments()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        await repo.WriteMindAsync("Known."); await repo.CommitAsync();
        var source = await repo.BindAsync(fixture.BinaryPath);
        var (baseline, digest) = await ClaimsAsync(repo, "Known.");
        await fixture.Store.DisposeAsync();
        await using var store = await RelateMindStore.OpenAsync(fixture.Driver,
            new("checkpoint-lab", MindDirectory: source.MindDirectory, RelateBinaryPath: fixture.BinaryPath, SharedMind: source));
        var malformed = baseline with { Supersedes = [new("r1", "r1")] };
        await Assert.ThrowsAsync<MindStoreException>(() => store.ReconcileMindAsync(new(digest, malformed, digest, malformed), new(source.Identity, 0), default));
        using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => store.ReconcileMindAsync(new(digest, baseline, digest, baseline), new(source.Identity, 0), cancelled.Token));
        Assert.Empty(await store.ListDecisionsAsync(null, default));
        var state = await store.ReadSharedMindStateAsync(default);
        Assert.Equal(0, state.LifecycleVersion); Assert.Equal(0, state.CanonicalSeq); Assert.Empty(state.Sources);
    }

    private static async Task<(MindGraph Graph, string Digest)> ClaimsAsync(SharedMindSourceTests.SourceRepository repo, string words)
    {
        var snapshot = await (await repo.BindAsync(TestStore.ResolveBinaryPath())).CaptureAsync();
        Assert.Equal(words, Assert.Single(snapshot.Observed.Revisions).Text);
        return (snapshot.Observed, snapshot.ObservedDigest);
    }

    [Fact]
    public async Task ANewWorkspaceUsesSchemaTwoWithoutInventingCanonicalHistory()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        var (rows, _, _) = await fixture.Driver.ExecutableQuery(
            "MATCH (s:ConstellateSchema {id:'constellate-ledger'}) RETURN s.version AS version,s.lastSeq AS seq").ExecuteAsync();
        var state = Assert.Single(rows);
        Assert.Equal(2, state["version"].As<long>());
        Assert.Equal(0, state["seq"].As<long>());
        Assert.Empty((await fixture.Store.ReadEventsAsync(0, 100, default)).Items);
    }

    [Fact]
    public async Task AnEmptyLifecycleReadIsConsistentAndCreatesNoRulesOrEvents()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        var lifecycle = Assert.IsAssignableFrom<ISharedMindLifecycle>(fixture.Store);
        var state = await lifecycle.ReadSharedMindStateAsync(default);
        Assert.Equal(0, state.LifecycleVersion);
        Assert.Equal(0, state.CanonicalSeq);
        Assert.Empty(state.Sources);
        Assert.Empty(state.ImportedClaims);
        Assert.Empty(state.FileCandidates);
        Assert.Empty(await fixture.Store.ListDecisionsAsync(null, default));
        Assert.Empty((await fixture.Store.ReadEventsAsync(0, 100, default)).Items);
        var again = await lifecycle.ReadSharedMindStateAsync(default);
        Assert.Equal(state.LifecycleVersion, again.LifecycleVersion);
        Assert.Equal(state.CanonicalSeq, again.CanonicalSeq);
        Assert.Empty(again.Sources);
        Assert.Empty(again.ImportedClaims);
        Assert.Empty(again.FileCandidates);
    }
}
