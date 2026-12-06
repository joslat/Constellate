using System.Text.Json;
using System.Security.Cryptography;
using Constellate.Contracts;
using Neo4j.Driver;
using Xunit;
using Xunit.Abstractions;

namespace Constellate.Store.Relate.Tests;

public sealed class FileCandidateApprovalTests(ITestOutputHelper output)
{
    [Fact]
    public async Task ActualWorkspaceComposerCreatesAFreshRevisionAndAtomicNoteResolutionWithoutInventingAProposer()
    {
        await using var f = await FileStore.CreateAsync();
        await f.Repo.WriteMindAsync("File proposed B.");
        var edit = await f.ObserveAsync(); var candidate = Assert.Single((await f.Store.ReadSharedMindStateAsync(default)).FileCandidates);
        const string exact = "  人の言葉 🧭\r\nKeep both outer spaces.  ";
        await WordsAsync(f.Store, "file-human", exact);
        var before = await f.Store.ReadSharedMindStateAsync(default);
        var approved = await f.Store.ApproveRevisionAsync(candidate.Id, new("file-human"), default);
        Assert.NotEqual(candidate.Id, approved.Id); Assert.NotEqual("r1", approved.Id);
        Assert.Equal(exact, approved.Text); Assert.Equal("user-stated", approved.Basis); Assert.Equal("approved", approved.State); Assert.True(approved.IsHead);
        var state = await f.Store.ReadSharedMindStateAsync(default);
        Assert.Equal(before.LifecycleVersion + 1, state.LifecycleVersion);
        Assert.Equal(before.CanonicalSeq + 1, state.CanonicalSeq);
        var source = Assert.Single(state.Sources); Assert.Equal(3, source.Version);
        Assert.Equal(edit.Snapshot.ObservedDigest, source.ObservedDigest);
        Assert.Equal(f.Baseline.BaselineDigest, source.PublishedDigest);
        var resolved = Assert.Single(state.FileCandidates);
        Assert.Equal(MindFileCandidateState.Resolved, resolved.State); Assert.Equal(approved.Id, resolved.ResultRevision); Assert.Equal("file-human", resolved.Interaction);
        var note = Assert.Single(source.Notes, item => item.NoteIdentity == candidate.NoteIdentity);
        Assert.Null(note.ActiveCandidateId); Assert.NotNull(note.Resolution);
        Assert.Equal(candidate.Id, note.Resolution.CandidateId); Assert.Equal(candidate.NoteGeneration, note.Resolution.NoteGeneration);
        Assert.Equal(note.ObservedContentDigest, note.Resolution.ObservedContentDigest);
        Assert.Equal(approved.Id, note.Resolution.ResultRevision); Assert.Equal("file-human", note.Resolution.Interaction);
        var events = (await f.Store.ReadEventsAsync(0, 100, default)).Items;
        Assert.Equal(2, events.Count); var approval = Assert.Single(events, item => item.Event.Kind == SceneKind.InputAnswered);
        Assert.Null(approval.Event.Session); Assert.Equal(HarnessId.None, approval.Event.Harness);
        Assert.Equal(candidate.Id, approval.Event.Payload.GetProperty("Candidate").GetProperty("id").GetString());
        Assert.Equal("r1", approval.Event.Payload.GetProperty("SUPERSEDES").GetString());
        Assert.False(approval.Event.Payload.TryGetProperty("PROPOSED_BY", out _)); Assert.False(approval.Event.Payload.TryGetProperty("SUPPORTED_BY", out _));
        Assert.Equal(ProjectionDisposition.Applied, approval.Metadata.Projection);
        Assert.Equal(ExportStatus.Pending, approval.Metadata.Export); // Export deliberately unconfigured in this atomic-domain fixture.
        Assert.Equal(edit.Snapshot.ObservedDigest, (await f.Source.CaptureAsync()).ObservedDigest);
        Assert.Equal("Imported A.", Assert.Single(state.ImportedClaims).Claims.Revisions.Single().Text);
        Assert.Equal("approved", Assert.Single(state.ImportedClaims).Claims.Revisions.Single().State);
        var (rows, _, _) = await f.Driver.ExecutableQuery("MATCH (r:Revision {id:$old}) RETURN r.text AS text,r.state AS state")
            .WithParameters(new { old = "r1" }).ExecuteAsync();
        Assert.Equal("Imported A.", Assert.Single(rows)["text"].As<string>()); Assert.Equal("superseded", rows[0]["state"].As<string>());
        // The approval of a file candidate is linked to the revision it approved; there is no proposal to answer.
        var (approvalLinks, _, _) = await f.Driver.ExecutableQuery("MATCH (a:LedgerApproval {candidate:$candidate})-[r]->(n) RETURN type(r) AS type,labels(n)[0] AS label,n.id AS id")
            .WithParameters(new { candidate = candidate.Id }).ExecuteAsync();
        var link = Assert.Single(approvalLinks); Assert.Equal("APPROVES", link["type"].As<string>()); Assert.Equal("Revision", link["label"].As<string>()); Assert.Equal(approved.Id, link["id"].As<string>());
        var (recorded, _, _) = await f.Driver.ExecutableQuery("MATCH (e:SceneEvent)-[:RECORDS]->(a:LedgerApproval {candidate:$candidate}) RETURN e.seq AS seq")
            .WithParameters(new { candidate = candidate.Id }).ExecuteAsync();
        Assert.Equal(approval.Event.Seq, Assert.Single(recorded)["seq"].As<long>());
        var (fake, _, _) = await f.Driver.ExecutableQuery("MATCH (r:Revision {id:$candidate}) RETURN count(r) AS count").WithParameters(new { candidate = candidate.Id }).ExecuteAsync();
        Assert.Equal(0, Assert.Single(fake)["count"].As<long>());
        var (sessions, _, _) = await f.Driver.ExecutableQuery("MATCH (s:Session) RETURN count(s) AS count").ExecuteAsync();
        Assert.Equal(0, Assert.Single(sessions)["count"].As<long>());
        var (none, _, _) = await f.Driver.ExecutableQuery("MATCH (h:Harness {id:'none'}) RETURN count(h) AS count").ExecuteAsync();
        Assert.Equal(0, Assert.Single(none)["count"].As<long>());
        var (links, _, _) = await f.Driver.ExecutableQuery("MATCH (r:Revision {id:$id})-[:DERIVED_FROM]->(i:Interaction) RETURN i.id AS interaction,i.text AS text")
            .WithParameters(new { id = approved.Id }).ExecuteAsync();
        Assert.Equal("file-human", Assert.Single(links)["interaction"].As<string>()); Assert.Equal(exact, links[0]["text"].As<string>());
    }

    [Fact]
    public async Task AnUnpublishedResolutionSurvivesUnrelatedNoteObservationsAndOriginalRequestRetries()
    {
        await using var f = await FileStore.CreateAsync(two: true);
        await f.Repo.WriteMindAsync("Edited A."); await f.WriteOtherAsync("Edited B.");
        var edit = await f.ObserveAsync();
        var first = (await f.Store.ReadSharedMindStateAsync(default)).FileCandidates.Single(candidate => candidate.ProposedText == "Edited A.");
        await WordsAsync(f.Store, "resolve-a", "Actual human A, not the edited sentence.");
        var approved = await f.Store.ApproveRevisionAsync(first.Id, new("resolve-a"), default);
        var resolvedState = await f.Store.ReadSharedMindStateAsync(default);
        Assert.Equal(MindFileCandidateState.Resolved, resolvedState.FileCandidates.Single(candidate => candidate.Id == first.Id).State);
        Assert.True(Assert.Single(resolvedState.Sources).PublicationBlocked);
        Assert.Equal(edit.Snapshot.ObservedDigest, (await f.Source.CaptureAsync()).ObservedDigest);
        await f.WriteOtherAsync("Edited B again.");
        await f.ObserveAsync();
        var after = await f.Store.ReadSharedMindStateAsync(default);
        var retained = after.FileCandidates.Single(candidate => candidate.Id == first.Id);
        Assert.Equal(MindFileCandidateState.Resolved, retained.State); Assert.Equal(approved.Id, retained.ResultRevision);
        Assert.Equal(first.NoteGeneration, retained.NoteGeneration);
        Assert.Single(after.FileCandidates, candidate => candidate.State == MindFileCandidateState.Pending && candidate.ProposedText == "Edited B again.");
        Assert.Equal(JsonSerializer.Serialize(edit.Result), JsonSerializer.Serialize(await f.Store.ReconcileMindAsync(edit.Snapshot, edit.Context, default)));
        Assert.Equal(approved, await f.Store.ApproveRevisionAsync(first.Id, new("resolve-a"), default));
        Assert.Equal(2, (await f.Store.ReadEventsAsync(0, 100, default)).Items.Count);
    }

    [Theory]
    [InlineData("retired")]
    [InlineData("superseded")]
    [InlineData("unobserved")]
    [InlineData("branch")]
    [InlineData("cancelled")]
    [InlineData("untrusted-words")]
    public async Task StaleOrUnauthorizedRequestsLeaveTheActualHeadCandidateAndCanonicalLogUnchanged(string condition)
    {
        await using var f = await FileStore.CreateAsync();
        await f.Repo.WriteMindAsync("Proposed B."); await f.ObserveAsync();
        var candidate = Assert.Single((await f.Store.ReadSharedMindStateAsync(default)).FileCandidates);
        await WordsAsync(f.Store, "rejected-human", "Actual human words.", composer: condition != "untrusted-words");
        if (condition == "retired") { await f.Repo.WriteMindAsync("Imported A."); await f.ObserveAsync(); }
        if (condition == "superseded") { await f.Repo.WriteMindAsync("Later observed C."); await f.ObserveAsync(); }
        if (condition == "unobserved") await f.Repo.WriteMindAsync("Unobserved C remains on disk.");
        if (condition == "branch") await f.Repo.GitAsync("switch", "--quiet", "-c", "another-source");
        var before = JsonSerializer.Serialize(await f.Store.ReadSharedMindStateAsync(default));
        var events = JsonSerializer.Serialize(await f.Store.ReadEventsAsync(0, 100, default));
        var bytes = await File.ReadAllBytesAsync(Path.Combine(f.Source.MindDirectory, "Revision", "revision.md"));
        using var cancellation = new CancellationTokenSource();
        if (condition == "cancelled") cancellation.Cancel();
        var failure = await Record.ExceptionAsync(() => f.Store.ApproveRevisionAsync(candidate.Id, new("rejected-human"), cancellation.Token));
        if (condition == "cancelled") Assert.IsAssignableFrom<OperationCanceledException>(failure);
        else
        {
            var error = Assert.IsType<MindStoreException>(failure);
            Assert.Equal(condition == "untrusted-words" ? MindStoreError.Forbidden : MindStoreError.Conflict, error.Error);
        }
        Assert.Equal(before, JsonSerializer.Serialize(await f.Store.ReadSharedMindStateAsync(default)));
        Assert.Equal(events, JsonSerializer.Serialize(await f.Store.ReadEventsAsync(0, 100, default)));
        var afterBytes = await File.ReadAllBytesAsync(Path.Combine(f.Source.MindDirectory, "Revision", "revision.md"));
        Assert.True(bytes.AsSpan().SequenceEqual(afterBytes), "rejected_source_changed");
        Assert.Equal("Imported A.", (await f.Store.ListDecisionsAsync(null, default)).Single().Head.Text);
    }

    [Fact]
    public async Task ACommittedApprovalRetryPrecedesLaterHeadSourceAndCandidateStalenessButNewWordsDoNot()
    {
        await using var f = await FileStore.CreateAsync();
        await f.Repo.WriteMindAsync("Proposed B."); await f.ObserveAsync();
        var candidate = Assert.Single((await f.Store.ReadSharedMindStateAsync(default)).FileCandidates);
        await WordsAsync(f.Store, "original-human", "Original human approval.");
        var original = await f.Store.ApproveRevisionAsync(candidate.Id, new("original-human"), default);
        await WordsAsync(f.Store, "new-human", "Different human words.");
        var before = JsonSerializer.Serialize(await f.Store.ReadSharedMindStateAsync(default));
        await f.Repo.WriteMindAsync("Later unobserved edit.");
        await f.Repo.GitAsync("switch", "--quiet", "-c", "later-source");
        Assert.Equal(original, await f.Store.ApproveRevisionAsync(candidate.Id, new("original-human"), default));
        await Assert.ThrowsAsync<MindStoreException>(() => f.Store.ApproveRevisionAsync(candidate.Id, new("new-human"), default));
        Assert.Equal(before, JsonSerializer.Serialize(await f.Store.ReadSharedMindStateAsync(default)));
        Assert.Equal(3, (await f.Store.ReadEventsAsync(0, 100, default)).Items.Count);
        Assert.Equal(original.Text, (await f.Store.ListDecisionsAsync(null, default)).Single().Head.Text);
        var changedWords = await Assert.ThrowsAsync<MindStoreException>(() => WordsAsync(f.Store, "original-human", "Changed immutable interaction."));
        Assert.Equal(MindStoreError.Conflict, changedWords.Error);
    }

    [Fact]
    public async Task ConcurrentDifferentHumanApprovalsCommitExactlyOneFreshResult()
    {
        await using var f = await FileStore.CreateAsync();
        await f.Repo.WriteMindAsync("Proposed B."); await f.ObserveAsync();
        var candidate = Assert.Single((await f.Store.ReadSharedMindStateAsync(default)).FileCandidates);
        await WordsAsync(f.Store, "concurrent-one", "Human one."); await WordsAsync(f.Store, "concurrent-two", "Human two.");
        var attempts = await Task.WhenAll(new[] { "concurrent-one", "concurrent-two" }.Select(async interaction =>
        {
            try { return (Result: await f.Store.ApproveRevisionAsync(candidate.Id, new(interaction), default), Error: (Exception?)null); }
            catch (Exception error) { return (Result: (Revision?)null, Error: error); }
        }));
        var winner = Assert.Single(attempts, attempt => attempt.Result is not null).Result!;
        Assert.Equal(MindStoreError.Conflict, Assert.IsType<MindStoreException>(Assert.Single(attempts, attempt => attempt.Error is not null).Error).Error);
        Assert.Equal(winner.Id, (await f.Store.ListDecisionsAsync(null, default)).Single().Head.Id);
        Assert.Single((await f.Store.ReadEventsAsync(0, 100, default)).Items, row => row.Event.Kind == SceneKind.InputAnswered);
        Assert.Equal(winner.Id, Assert.Single((await f.Store.ReadSharedMindStateAsync(default)).FileCandidates).ResultRevision);
    }

    [Fact]
    public async Task ActualPersistentKindsAreDisambiguatedWithoutUsingTheCandidateIdPrefix()
    {
        await using var f = await FileStore.CreateAsync();
        await f.Repo.WriteMindAsync("Proposed B."); await f.ObserveAsync();
        var candidate = Assert.Single((await f.Store.ReadSharedMindStateAsync(default)).FileCandidates);
        await StartSessionAsync(f.Store);
        var at = DateTimeOffset.UtcNow;
        var proposal = new SceneEvent(0, "kind-collision", at, "checkpoint-lab", "file-test-session", HarnessId.Copilot, SceneKind.InputNeeded,
            Observed.Observed, JsonSerializer.SerializeToElement(new { Decision = new { key = "shadow" },
                Revision = new { id = candidate.Id, text = "A real session assumption.", basis = "agent-inferred", state = "proposed", at },
                PROPOSED_BY = "file-test-session", SUPPORTED_BY = Array.Empty<string>() }));
        await f.Store.RecordAsync(proposal, Context(proposal, EventCapabilities.Proposals), default);
        await WordsAsync(f.Store, "collision-human", "Do not select an ambiguous target.");
        var before = JsonSerializer.Serialize(await f.Store.ReadSharedMindStateAsync(default));
        Assert.Equal(MindStoreError.Conflict, (await Assert.ThrowsAsync<MindStoreException>(() => f.Store.ApproveRevisionAsync(candidate.Id, new("collision-human"), default))).Error);
        Assert.Equal(before, JsonSerializer.Serialize(await f.Store.ReadSharedMindStateAsync(default)));
        Assert.DoesNotContain((await f.Store.ReadEventsAsync(0, 100, default)).Items, row => row.Event.Kind == SceneKind.InputAnswered);
    }

    [Fact]
    public async Task AnotherSelectedLinkedSourceCannotApproveTheOriginalSourcesCandidate()
    {
        await using var f = await FileStore.CreateAsync();
        var linked = Path.Combine(f.Repo.Root, "linked");
        await f.Repo.GitAsync("worktree", "add", "--quiet", "-b", "linked-source", linked);
        var other = await SharedMindSourceBinding.OpenAsync("checkpoint-lab", linked, f.Repo.PrivateRoot, f.BinaryPath);
        await f.Repo.WriteMindAsync("Original source proposed B."); await f.ObserveAsync();
        var candidate = Assert.Single((await f.Store.ReadSharedMindStateAsync(default)).FileCandidates);
        await WordsAsync(f.Store, "cross-source-human", "Not authority for a different selected source.");
        await using var selected = await RelateMindStore.OpenAsync(f.Driver, new("checkpoint-lab", MindDirectory: other.MindDirectory, SharedMind: other));
        await selected.ReconcileMindAsync(await other.CaptureAsync(), new(other.Identity, 0), default);
        var before = JsonSerializer.Serialize(await f.Store.ReadSharedMindStateAsync(default));
        Assert.Equal(MindStoreError.Forbidden, (await Assert.ThrowsAsync<MindStoreException>(() => selected.ApproveRevisionAsync(candidate.Id, new("cross-source-human"), default))).Error);
        Assert.Equal(before, JsonSerializer.Serialize(await f.Store.ReadSharedMindStateAsync(default)));
        Assert.Equal("Imported A.", Assert.Single((await other.CaptureAsync()).Observed.Revisions).Text);
    }

    [Fact]
    public async Task PendingOtherNoteBlocksPublicationUntilBothActualHumanResolutionsSurviveRestartAndPublish()
    {
        await using var f = await FileStore.CreateAsync(two: true, export: true);
        await f.Repo.WriteMindAsync("File A edit."); await f.WriteOtherAsync("File B edit.");
        var edit = await f.ObserveAsync();
        var candidates = (await f.Store.ReadSharedMindStateAsync(default)).FileCandidates;
        var a = candidates.Single(candidate => candidate.ProposedText == "File A edit.");
        var b = candidates.Single(candidate => candidate.ProposedText == "File B edit.");
        await WordsAsync(f.Store, "publish-a", "  Human A.\r\nExact.  ");
        var approvedA = await f.Store.ApproveRevisionAsync(a.Id, new("publish-a"), default);
        var firstApproval = (await f.Store.ReadEventsAsync(0, 100, default)).Items.Single(row => row.Event.Kind == SceneKind.InputAnswered);
        Assert.Equal(ExportStatus.Conflict, firstApproval.Metadata.Export);
        Assert.Equal(edit.Snapshot.ObservedDigest, (await f.Source.CaptureAsync()).ObservedDigest);
        await f.RestartAsync(export: true);
        await f.ObserveAsync();
        Assert.Equal(approvedA, await f.Store.ApproveRevisionAsync(a.Id, new("publish-a"), default));
        Assert.Equal(MindFileCandidateState.Resolved, (await f.Store.ReadSharedMindStateAsync(default)).FileCandidates.Single(candidate => candidate.Id == a.Id).State);
        await f.Repo.WriteMindAsync("A changed after its unpublished resolution.");
        await Assert.ThrowsAsync<MindStoreException>(() => f.ObserveAsync());
        await f.Repo.WriteMindAsync("File A edit.");
        await WordsAsync(f.Store, "publish-b", "Human B approval.");
        var approvedB = await f.Store.ApproveRevisionAsync(b.Id, new("publish-b"), default);
        var all = (await f.Store.ReadEventsAsync(0, 100, default)).Items;
        Assert.All(all.Where(row => row.Event.Kind == SceneKind.InputAnswered), row => Assert.Equal(ExportStatus.Succeeded, row.Metadata.Export));
        Assert.Equal(firstApproval.Receipt, all.Single(row => row.Event.SourceId == firstApproval.Event.SourceId).Receipt);
        var published = await f.Source.CaptureAsync();
        Assert.Contains(published.Observed.Revisions, revision => revision.Id == approvedA.Id && revision.Text == approvedA.Text);
        Assert.Contains(published.Observed.Revisions, revision => revision.Id == approvedB.Id && revision.Text == approvedB.Text);
        Assert.Contains(published.Observed.Revisions, revision => revision.Id == "r1" && revision.Text == "Imported A." && revision.State == "superseded");
        await f.ObserveAsync(); await f.RestartAsync(export: true); await f.ObserveAsync();
        Assert.Empty((await f.Store.ReadSharedMindStateAsync(default)).FileCandidates);
        Assert.Equal(approvedA, await f.Store.ApproveRevisionAsync(a.Id, new("publish-a"), default));
        Assert.Equal(approvedB, await f.Store.ApproveRevisionAsync(b.Id, new("publish-b"), default));
    }

    [Fact]
    public Task CanonicalOnlyReplayCannotInventTheMissingOperationalCandidateOrImportedBaseline() => ProcessFailureOutput.ObserveAsync(async () =>
    {
        await using var f = await FileStore.CreateAsync();
        await f.Repo.WriteMindAsync("File proposed B."); await f.ObserveAsync();
        var candidate = Assert.Single((await f.Store.ReadSharedMindStateAsync(default)).FileCandidates);
        await WordsAsync(f.Store, "replay-human", "Actual approval.");
        await f.Store.ApproveRevisionAsync(candidate.Id, new("replay-human"), default);
        var events = (await f.Store.ReadEventsAsync(0, 100, default)).Items;
        await using var replay = await TestStore.StartAsync(replay: true, bootstrap: true);
        foreach (var row in events.Where(row => row.Event.Kind != SceneKind.InputAnswered))
            await replay.Store.RecordAsync(row.Event, new(row.Event.Workspace, row.Event.Session, row.Event.Harness, "trusted-replay", row.Event.How, EventCapabilities.All), default);
        var approval = events.Single(row => row.Event.Kind == SceneKind.InputAnswered).Event;
        await Assert.ThrowsAsync<MindStoreException>(() => replay.Store.RecordAsync(approval, new(approval.Workspace, approval.Session, approval.Harness, "trusted-replay", approval.How, EventCapabilities.All), default));
        Assert.Empty(await replay.Store.ListDecisionsAsync(null, default));
        Assert.Single((await replay.Store.ReadEventsAsync(0, 100, default)).Items);
        Assert.Empty((await replay.Store.ReadSharedMindStateAsync(default)).FileCandidates);
    }, output);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ConfiguredFileApprovalRetryReturnsItsOriginalResultWithoutRecoveryOrCurrentBranchAdmission(bool pendingPublication)
    {
        await using var f = await FileStore.CreateAsync(export: true);
        await f.Repo.WriteMindAsync("File proposed B."); await f.ObserveAsync();
        var candidate = Assert.Single((await f.Store.ReadSharedMindStateAsync(default)).FileCandidates);
        await WordsAsync(f.Store, "read-only-retry-human", "Exact original human words.");
        if (pendingPublication) f.Store.PublicationProbe = phase => phase == RelateMindStore.PublicationBoundary.IntentCommitted
            ? throw new IOException("controlled_pending_publication") : Task.CompletedTask;
        var approved = await f.Store.ApproveRevisionAsync(candidate.Id, new("read-only-retry-human"), default);
        Assert.Equal(pendingPublication ? ExportStatus.Pending : ExportStatus.Succeeded,
            (await f.Store.ReadEventsAsync(0, 100, default)).Items.Last().Metadata.Export);
        var before = JsonSerializer.Serialize(await f.Store.ReadSharedMindStateAsync(default));
        var events = JsonSerializer.Serialize(await f.Store.ReadEventsAsync(0, 100, default));
        var contents = await File.ReadAllBytesAsync(Path.Combine(f.Source.MindDirectory, ".gitignore"));
        await f.Repo.GitAsync("switch", "--quiet", "-c", "later-selected-branch");
        var probes = 0;
        f.Store.PublicationProbe = _ => { probes++; return Task.CompletedTask; };
        Assert.Equal(approved, await f.Store.ApproveRevisionAsync(candidate.Id, new("read-only-retry-human"), default));
        Assert.Equal(0, probes);
        Assert.Equal(before, JsonSerializer.Serialize(await f.Store.ReadSharedMindStateAsync(default)));
        Assert.Equal(events, JsonSerializer.Serialize(await f.Store.ReadEventsAsync(0, 100, default)));
        var after = await File.ReadAllBytesAsync(Path.Combine(f.Source.MindDirectory, ".gitignore"));
        Assert.True(contents.AsSpan().SequenceEqual(after), "retry_changed_source");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task FileAndOrdinarySessionApprovalsCompeteForTheSameActualExpectedHead(bool fileFirst)
    {
        await using var f = await FileStore.CreateAsync();
        await f.Repo.WriteMindAsync("File proposed B."); await f.ObserveAsync();
        var candidate = Assert.Single((await f.Store.ReadSharedMindStateAsync(default)).FileCandidates);
        await StartSessionAsync(f.Store);
        var path = Path.Combine(f.Repo.Root, "controlled-check-source.cs");
        await File.WriteAllTextAsync(path, "// Controlled test evidence; no model or recovery measurement.\n");
        var at = DateTimeOffset.UtcNow;
        var file = new SceneEvent(0, "competition-file", at, "checkpoint-lab", "file-test-session", HarnessId.Copilot,
            SceneKind.FileWritten, Observed.Observed, JsonSerializer.SerializeToElement(new { Artifact = new { id = "competition-artifact", path,
                digest = Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(path))) } }));
        await f.Store.RecordAsync(file, Context(file, EventCapabilities.Files), default);
        var check = new SceneEvent(0, "competition-check", at, "checkpoint-lab", null, HarnessId.Copilot,
            SceneKind.CheckRecorded, Observed.Observed, JsonSerializer.SerializeToElement(new { Check = new { id = "competition-check", passed = false, at }, Artifact = new { id = "competition-artifact" } }));
        await f.Store.RecordAsync(check, Context(check, EventCapabilities.Checks), default);
        var session = await f.Store.ProposeRevisionAsync(new("checkpoint-lab", "file-test-session"), "rule", "Session proposal.", [new("competition-check")], default);
        await WordsAsync(f.Store, "competition-file-human", "Human file words."); await WordsAsync(f.Store, "competition-session-human", "Human session words.");
        var winnerCandidate = fileFirst ? candidate.Id : session.Id;
        var winnerInteraction = fileFirst ? "competition-file-human" : "competition-session-human";
        var winner = await f.Store.ApproveRevisionAsync(winnerCandidate, new(winnerInteraction), default);
        var loser = await Assert.ThrowsAsync<MindStoreException>(() => f.Store.ApproveRevisionAsync(fileFirst ? session.Id : candidate.Id,
            new(fileFirst ? "competition-session-human" : "competition-file-human"), default));
        Assert.Equal(MindStoreError.Conflict, loser.Error);
        Assert.Equal(winner.Id, Assert.Single(await f.Store.ListDecisionsAsync(null, default)).Head.Id);
        var approvals = (await f.Store.ReadEventsAsync(0, 100, default)).Items.Where(row => row.Event.Kind == SceneKind.InputAnswered).ToArray();
        Assert.Single(approvals); Assert.Equal(winnerCandidate, approvals[0].Event.Payload.GetProperty("Candidate").GetProperty("id").GetString());
        Assert.Equal(fileFirst ? MindFileCandidateState.Resolved : MindFileCandidateState.Pending,
            Assert.Single((await f.Store.ReadSharedMindStateAsync(default)).FileCandidates).State);
    }

    [Theory]
    [InlineData("original-moved")]
    [InlineData("target-moved")]
    [InlineData("cancel-after-commit")]
    public Task OriginalApprovalAndResolutionSurviveUnconfirmedPublicationAndExplicitRecoveryAfterRestart(string interruption) => ProcessFailureOutput.ObserveAsync(async () =>
    {
        await using var f = await FileStore.CreateAsync(export: true);
        await f.Repo.WriteMindAsync("File proposed B."); await f.ObserveAsync();
        var candidate = Assert.Single((await f.Store.ReadSharedMindStateAsync(default)).FileCandidates);
        await WordsAsync(f.Store, "unconfirmed-human", "Actual retained approval words.");
        using var cancellation = new CancellationTokenSource();
        var reached = false;
        f.Store.PublicationProbe = phase =>
        {
            var selected = interruption switch { "original-moved" => RelateMindStore.PublicationBoundary.OriginalMoved,
                "target-moved" => RelateMindStore.PublicationBoundary.TargetMoved, _ => RelateMindStore.PublicationBoundary.IntentCommitted };
            if (phase == selected)
            {
                reached = true;
                if (interruption == "cancel-after-commit") cancellation.Cancel();
                else throw new IOException("controlled_publication_ack_unavailable");
            }
            return Task.CompletedTask;
        };
        if (interruption == "cancel-after-commit")
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => f.Store.ApproveRevisionAsync(candidate.Id, new("unconfirmed-human"), cancellation.Token));
        else await f.Store.ApproveRevisionAsync(candidate.Id, new("unconfirmed-human"), default);
        Assert.True(reached, "controlled_boundary_not_reached");
        var original = (await f.Store.ReadEventsAsync(0, 100, default)).Items.Single(row => row.Event.Kind == SceneKind.InputAnswered);
        var result = original.Event.Payload.GetProperty("Revision").GetProperty("id").GetString();
        var state = await f.Store.ReadSharedMindStateAsync(default);
        Assert.Equal(MindFileCandidateState.Resolved, Assert.Single(state.FileCandidates).State);
        Assert.Equal(result, state.FileCandidates[0].ResultRevision);
        Assert.NotEqual(ExportStatus.Succeeded, original.Metadata.Export);
        await f.RestartAsync(export: true);
        await f.Store.RecoverExportsAsync();
        var recovered = (await f.Store.ReadEventsAsync(0, 100, default)).Items.Single(row => row.Event.SourceId == original.Event.SourceId);
        Assert.Equal(original.Receipt, recovered.Receipt); Assert.Equal(SceneEventJson.Serialize(original.Event), SceneEventJson.Serialize(recovered.Event));
        Assert.Equal(ExportStatus.Succeeded, recovered.Metadata.Export);
        Assert.Equal(result, Assert.Single(await f.Store.ListDecisionsAsync(null, default)).Head.Id);
        Assert.Equal(result, (await f.Store.ApproveRevisionAsync(candidate.Id, new("unconfirmed-human"), default)).Id);
        Assert.Equal(2, (await f.Store.ReadEventsAsync(0, 100, default)).Items.Count);
        Assert.Contains((await f.Source.CaptureAsync()).Observed.Revisions, revision => revision.Id == result && revision.Text == "Actual retained approval words.");
    }, output);

    private static EventContext Context(SceneEvent e, EventCapabilities capabilities) =>
        new(e.Workspace, e.Session, e.Harness, "controlled-file-test", e.How, capabilities | EventCapabilities.HostIdentity);

    private static Task<RecordedEvent> StartSessionAsync(RelateMindStore store)
    {
        var e = new SceneEvent(0, "file-test-start", DateTimeOffset.UtcNow, "checkpoint-lab", "file-test-session", HarnessId.Copilot,
            SceneKind.SessionStarted, Observed.Observed, JsonSerializer.SerializeToElement(new { Task = new { id = "resume-import" } }));
        return store.RecordAsync(e, Context(e, EventCapabilities.Lifecycle), default);
    }

    [Theory]
    [InlineData("Imported A.")]
    [InlineData("Intervening C.")]
    public async Task ObsoleteBApprovalCannotAdoptTheNewBGenerationAfterARealRecurrence(string intervening)
    {
        await using var f = await FileStore.CreateAsync();
        await f.Repo.WriteMindAsync("Repeated B."); var first = await f.ObserveAsync();
        var obsolete = Assert.Single((await f.Store.ReadSharedMindStateAsync(default)).FileCandidates);
        await f.Repo.WriteMindAsync(intervening); await f.ObserveAsync();
        await f.Repo.WriteMindAsync("Repeated B."); await f.ObserveAsync();
        var current = Assert.Single((await f.Store.ReadSharedMindStateAsync(default)).FileCandidates);
        Assert.NotEqual(obsolete.Id, current.Id); Assert.Equal(obsolete.NoteGeneration + 2, current.NoteGeneration);
        Assert.Equal(obsolete.ExpectedHead, current.ExpectedHead); Assert.Equal(obsolete.ProposedText, current.ProposedText);
        await WordsAsync(f.Store, "obsolete-generation-human", "A real human sentence cannot revive an obsolete reference.");
        var before = JsonSerializer.Serialize(await f.Store.ReadSharedMindStateAsync(default));
        var events = JsonSerializer.Serialize(await f.Store.ReadEventsAsync(0, 100, default));
        var actualBytes = (await f.Source.CaptureAsync()).ObservedDigest;
        Assert.Equal(MindStoreError.Conflict, (await Assert.ThrowsAsync<MindStoreException>(() =>
            f.Store.ApproveRevisionAsync(obsolete.Id, new("obsolete-generation-human"), default))).Error);
        Assert.Equal(before, JsonSerializer.Serialize(await f.Store.ReadSharedMindStateAsync(default)));
        Assert.Equal(events, JsonSerializer.Serialize(await f.Store.ReadEventsAsync(0, 100, default)));
        Assert.Equal("r1", Assert.Single(await f.Store.ListDecisionsAsync(null, default)).Head.Id);
        Assert.Equal(actualBytes, (await f.Source.CaptureAsync()).ObservedDigest);
        Assert.Equal(JsonSerializer.Serialize(first.Result), JsonSerializer.Serialize(await f.Store.ReconcileMindAsync(first.Snapshot, first.Context, default)));
        Assert.Equal(before, JsonSerializer.Serialize(await f.Store.ReadSharedMindStateAsync(default)));
        await WordsAsync(f.Store, "current-generation-human", "The current generation gets its own actual approval.");
        var approved = await f.Store.ApproveRevisionAsync(current.Id, new("current-generation-human"), default);
        Assert.Equal(approved.Id, Assert.Single(await f.Store.ListDecisionsAsync(null, default)).Head.Id);
        Assert.Equal(current.Id, Assert.Single((await f.Store.ReadEventsAsync(0, 100, default)).Items,
            row => row.Event.Kind == SceneKind.InputAnswered).Event.Payload.GetProperty("Candidate").GetProperty("id").GetString());
    }

    [Fact]
    public async Task ConcurrentLifecycleReadsNeverPlacePendingFileCandidateAtOrAfterItsActualApprovalFence()
    {
        await using var f = await FileStore.CreateAsync();
        await f.Repo.WriteMindAsync("Observed file B."); await f.ObserveAsync();
        var candidate = Assert.Single((await f.Store.ReadSharedMindStateAsync(default)).FileCandidates);
        await WordsAsync(f.Store, "fenced-file-human", "  Actual file approval.\r\nExact words.  ");
        var before = await f.Store.ReadSharedMindStateAsync(default);
        var approval = f.Store.ApproveRevisionAsync(candidate.Id, new("fenced-file-human"), default);
        var reads = Enumerable.Range(0, 8).Select(_ => f.Store.ReadSharedMindStateAsync(default)).ToArray();
        await Task.WhenAll(reads.Cast<Task>().Append(approval));
        var approved = await approval;
        var canonical = (await f.Store.ReadEventsAsync(0, 100, default)).Items;
        var actual = Assert.Single(canonical, row => row.Event.Kind == SceneKind.InputAnswered);
        Assert.Equal(approved.Id, actual.Event.Payload.GetProperty("Revision").GetProperty("id").GetString());
        foreach (var read in reads)
        {
            var snapshot = await read;
            Assert.Equal(snapshot.CanonicalSeq, canonical.Count(row => row.Event.Seq <= snapshot.CanonicalSeq));
            Assert.Equal(JsonSerializer.Serialize(before.ImportedClaims), JsonSerializer.Serialize(snapshot.ImportedClaims));
            var observed = Assert.Single(snapshot.FileCandidates);
            var checkpoint = Assert.Single(Assert.Single(snapshot.Sources).Notes, note => note.NoteIdentity == candidate.NoteIdentity);
            if (snapshot.CanonicalSeq < actual.Event.Seq)
            {
                Assert.Equal(before.LifecycleVersion, snapshot.LifecycleVersion);
                Assert.Equal(MindFileCandidateState.Pending, observed.State); Assert.Equal(candidate.Id, checkpoint.ActiveCandidateId);
                Assert.Null(checkpoint.Resolution);
            }
            else
            {
                Assert.Equal(before.LifecycleVersion + 1, snapshot.LifecycleVersion);
                Assert.Equal(MindFileCandidateState.Resolved, observed.State); Assert.Equal(approved.Id, observed.ResultRevision);
                Assert.Null(checkpoint.ActiveCandidateId); Assert.NotNull(checkpoint.Resolution);
                Assert.Equal(approved.Id, checkpoint.Resolution.ResultRevision);
                Assert.Equal("fenced-file-human", checkpoint.Resolution.Interaction);
            }
        }
        Assert.Equal(approved, Assert.Single(await f.Store.ListDecisionsAsync(null, default)).Head);
        Assert.DoesNotContain((await f.Store.ReadSharedMindStateAsync(default)).FileCandidates, item => item.State == MindFileCandidateState.Pending);
    }

    private static Task<RecordedEvent> WordsAsync(RelateMindStore store, string id, string text, bool composer = true)
    {
        var at = DateTimeOffset.UtcNow;
        var observed = new SceneEvent(0, "host:words:" + id, at, "checkpoint-lab", null, HarnessId.None, SceneKind.TurnEnded,
            Observed.Reported, JsonSerializer.SerializeToElement(new { Interaction = new { id, author = "you", text, at } }));
        var capabilities = EventCapabilities.Words | EventCapabilities.HostIdentity | (composer ? EventCapabilities.ComposerWords : EventCapabilities.None);
        return store.RecordAsync(observed, new(observed.Workspace, null, HarnessId.None, "workspace-composer", Observed.Observed, capabilities), default);
    }

    private sealed record Observation(MindSnapshot Snapshot, MindSourceContext Context, MindLoadResult Result);

    private sealed class FileStore(TestStore process, SharedMindSourceTests.SourceRepository repo, SharedMindSourceBinding source,
        RelateMindStore store, MindSnapshot baseline) : IAsyncDisposable
    {
        public SharedMindSourceTests.SourceRepository Repo { get; } = repo;
        public SharedMindSourceBinding Source { get; } = source;
        private RelateProcess currentProcess = process.Process;
        public RelateMindStore Store { get; private set; } = store;
        public IDriver Driver => currentProcess.Driver;
        public string BinaryPath => process.BinaryPath;
        public MindSnapshot Baseline { get; } = baseline;

        public static async Task<FileStore> CreateAsync(bool two = false, bool export = false)
        {
            var process = await TestStore.StartAsync(bootstrap: true);
            SharedMindSourceTests.SourceRepository? repo = null; RelateMindStore? store = null;
            try
            {
                repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
                await repo.WriteMindAsync("Imported A.");
                if (two) await WriteOtherAsync(repo, "Other A.");
                await repo.CommitAsync();
                var source = await repo.BindAsync(process.BinaryPath); var baseline = await source.CaptureAsync();
                await process.Store.DisposeAsync();
                store = await RelateMindStore.OpenAsync(process.Driver, new("checkpoint-lab", MindDirectory: source.MindDirectory,
                    RelateBinaryPath: export ? process.BinaryPath : null, SharedMind: source));
                await store.ReconcileMindAsync(baseline, new(source.Identity, 0), default);
                return new(process, repo, source, store, baseline);
            }
            catch
            {
                try { if (store is not null) await store.DisposeAsync(); }
                finally { try { await process.DisposeAsync(); } finally { if (repo is not null) await repo.DisposeAsync(); } }
                throw;
            }
        }

        public async Task<Observation> ObserveAsync()
        {
            var snapshot = await Source.CaptureAsync();
            var state = Assert.Single((await Store.ReadSharedMindStateAsync(default)).Sources);
            var context = new MindSourceContext(Source.Identity, state.Version);
            return new(snapshot, context, await Store.ReconcileMindAsync(snapshot, context, default));
        }

        public Task WriteOtherAsync(string text) => WriteOtherAsync(Repo, text);

        public async Task RestartAsync(bool export)
        {
            await Store.DisposeAsync(); await currentProcess.DisposeAsync();
            currentProcess = await RelateProcess.StartAsync(new(process.BinaryPath, Path.Combine(process.Directory, ".relate", "store")));
            Store = await RelateMindStore.OpenAsync(currentProcess.Driver, new("checkpoint-lab", MindDirectory: Source.MindDirectory,
                RelateBinaryPath: export ? process.BinaryPath : null, SharedMind: Source));
        }
        private static async Task WriteOtherAsync(SharedMindSourceTests.SourceRepository repo, string text)
        {
            await File.WriteAllTextAsync(Path.Combine(repo.Checkout, ".mind", "Decision", "other.md"),
                "---\ntype: Decision\nname: other\nkey: other\nscope: workspace\nHEAD:\n  - \"[[Revision/other]]\"\n---\n");
            await File.WriteAllTextAsync(Path.Combine(repo.Checkout, ".mind", "Revision", "other.md"),
                "---\ntype: Revision\nname: other\nid: r2\nbasis: tool-observed\nstate: approved\nat:\n  __type: datetime\n  value: 2026-11-16T12:00:00+02:00\ntext: " + JsonSerializer.Serialize(text) + "\n---\n");
        }

        public async ValueTask DisposeAsync()
        {
            try { await Store.DisposeAsync(); }
            finally { try { await currentProcess.DisposeAsync(); } finally { try { await process.DisposeAsync(); } finally { await Repo.DisposeAsync(); } } }
        }
    }
}
