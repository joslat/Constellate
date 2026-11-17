using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Store.Relate.Tests;

public sealed class StableSourceAcceptanceTests
{
    [Fact]
    public async Task KnownCommitWithoutVaultPinsEmptyHistoryAndLaterHeadCannotPromoteWorkingClaims()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        await repo.GitAsync("-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "commit", "--quiet", "--allow-empty", "-m", "Known absent vault");
        var source = await repo.BindAsync(fixture.BinaryPath); var empty = await source.CaptureAsync();
        Assert.NotNull(source.Identity.BaselineCommit); Assert.Null(source.Identity.BaselineTree);
        Assert.Empty(empty.Baseline.Revisions); Assert.Empty(empty.Observed.Revisions);
        await fixture.Store.DisposeAsync();
        await using var store = await RelateMindStore.OpenAsync(fixture.Driver,
            new("checkpoint-lab", MindDirectory: source.MindDirectory, SharedMind: source));
        await store.ReconcileMindAsync(empty, new(source.Identity, 0), default);
        var initial = await store.ReadSharedMindStateAsync(default);
        Assert.Equal(source.Identity, Assert.Single(initial.Sources).Identity);
        Assert.Empty(initial.ImportedClaims); Assert.Empty(initial.FileCandidates); Assert.Equal(0, initial.CanonicalSeq);
        Assert.Empty(await store.ListDecisionsAsync(null, default));
        await repo.WriteMindAsync("Later committed text is not automatically historical authority."); await repo.CommitAsync();
        var current = await repo.BindAsync(fixture.BinaryPath);
        Assert.NotEqual(source.Identity.BaselineCommit, current.Identity.BaselineCommit); Assert.NotNull(current.Identity.BaselineTree);
        var pinned = await source.CaptureAsync();
        Assert.Empty(pinned.Baseline.Revisions); Assert.Single(pinned.Observed.Revisions);
        var bytes = await File.ReadAllBytesAsync(Path.Combine(source.MindDirectory, "Revision", "revision.md"));
        await Assert.ThrowsAsync<MindStoreException>(() => store.ReconcileMindAsync(pinned, new(source.Identity, 1), default));
        var inventedHistory = pinned with { BaselineDigest = pinned.ObservedDigest, Baseline = pinned.Observed };
        Assert.Equal(MindStoreError.InvalidInput, (await Assert.ThrowsAsync<MindStoreException>(() =>
            store.ReconcileMindAsync(inventedHistory, new(source.Identity, 1), default))).Error);
        Assert.Equal(JsonSerializer.Serialize(initial), JsonSerializer.Serialize(await store.ReadSharedMindStateAsync(default)));
        Assert.Empty((await store.ReadEventsAsync(0, 100, default)).Items); Assert.Empty(await store.ListDecisionsAsync(null, default));
        Assert.Equal(bytes, await File.ReadAllBytesAsync(Path.Combine(source.MindDirectory, "Revision", "revision.md")));
        await using var reopened = await RelateMindStore.OpenAsync(fixture.Driver,
            new("checkpoint-lab", MindDirectory: current.MindDirectory, SharedMind: current));
        Assert.Equal(source.Identity, Assert.Single((await reopened.ReadSharedMindStateAsync(default)).Sources).Identity);
    }

    [Theory]
    [InlineData("task")]
    [InlineData("session")]
    [InlineData("personal")]
    public async Task ARealNonWorkspaceSourceIsRejectedWithoutImportOrSourceMutation(string scope)
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        await repo.WriteMindAsync("Only workspace scope is supported.");
        var path = Path.Combine(repo.Checkout, ".mind", "Decision", "rule.md");
        await File.WriteAllTextAsync(path, (await File.ReadAllTextAsync(path)).Replace("scope: workspace", "scope: " + scope, StringComparison.Ordinal));
        await repo.CommitAsync(); var source = await repo.BindAsync(fixture.BinaryPath);
        var bytes = await File.ReadAllBytesAsync(path);
        await fixture.Store.DisposeAsync();
        await using var store = await RelateMindStore.OpenAsync(fixture.Driver,
            new("checkpoint-lab", MindDirectory: source.MindDirectory, SharedMind: source));
        var before = JsonSerializer.Serialize(await store.ReadSharedMindStateAsync(default));
        Assert.Equal(MindStoreError.InvalidInput, (await Assert.ThrowsAsync<MindStoreException>(() => source.CaptureAsync())).Error);
        Assert.Equal(before, JsonSerializer.Serialize(await store.ReadSharedMindStateAsync(default)));
        Assert.Empty(await store.ListDecisionsAsync(null, default)); Assert.Empty((await store.ReadEventsAsync(0, 100, default)).Items);
        Assert.Equal(bytes, await File.ReadAllBytesAsync(path)); Assert.Empty(Directory.GetDirectories(repo.PrivateRoot));
    }

    [Theory]
    [InlineData("git-read-error")]
    [InlineData("missing-pinned-blob")]
    [InlineData("invalid-absence-pair")]
    public async Task UnavailableGitHistoryCannotBecomeAbsenceOrReplaceEstablishedFacts(string condition)
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        await repo.WriteMindAsync("Established source words."); await repo.CommitAsync();
        var source = await repo.BindAsync(fixture.BinaryPath); var snapshot = await source.CaptureAsync();
        await fixture.Store.DisposeAsync();
        await using var store = await RelateMindStore.OpenAsync(fixture.Driver,
            new("checkpoint-lab", MindDirectory: source.MindDirectory, SharedMind: source));
        await store.ReconcileMindAsync(snapshot, new(source.Identity, 0), default);
        var start = new SceneEvent(0, "source-negative-start", DateTimeOffset.UtcNow, "checkpoint-lab", "source-negative-session", HarnessId.Copilot,
            SceneKind.SessionStarted, Observed.Observed, JsonSerializer.SerializeToElement(new { }));
        await store.RecordAsync(start, new(start.Workspace, start.Session, start.Harness, "source-negative-control", start.How, EventCapabilities.Lifecycle), default);
        var state = JsonSerializer.Serialize(await store.ReadSharedMindStateAsync(default));
        var events = JsonSerializer.Serialize(await store.ReadEventsAsync(0, 100, default));
        var heads = JsonSerializer.Serialize(await store.ListDecisionsAsync(null, default));
        var note = Path.Combine(source.MindDirectory, "Revision", "revision.md"); var noteBytes = await File.ReadAllBytesAsync(note);
        string? changedPath = null; byte[]? original = null; FileAttributes? originalAttributes = null;
        try
        {
            if (condition == "git-read-error")
            {
                changedPath = Path.Combine(repo.Checkout, ".git", "config"); original = await File.ReadAllBytesAsync(changedPath);
                originalAttributes = File.GetAttributes(changedPath);
                await File.WriteAllTextAsync(changedPath, "[unclosed-owned-fixture-config\n");
                await Assert.ThrowsAsync<MindStoreException>(() => source.CaptureAsync());
                Assert.Equal("[unclosed-owned-fixture-config\n", await File.ReadAllTextAsync(changedPath));
            }
            else if (condition == "missing-pinned-blob")
            {
                var oid = (await repo.GitAsync("rev-parse", "--verify", source.Identity.BaselineCommit + ":.mind/Revision/revision.md")).Trim();
                Assert.Matches("^[0-9a-f]{40}$", oid);
                var objects = Path.Combine(repo.Checkout, ".git", "objects");
                changedPath = Path.Combine(objects, oid[..2], oid[2..]);
                Assert.True(GitWorkspaceDiscovery.Inside(changedPath, objects));
                original = await File.ReadAllBytesAsync(changedPath); // Positive proof this owned loose object exists before removal.
                originalAttributes = File.GetAttributes(changedPath);
                if (originalAttributes.Value.HasFlag(FileAttributes.ReadOnly)) File.SetAttributes(changedPath, originalAttributes.Value & ~FileAttributes.ReadOnly);
                File.Delete(changedPath); Assert.False(File.Exists(changedPath));
                await Assert.ThrowsAsync<MindStoreException>(() => source.CaptureAsync());
                Assert.False(File.Exists(changedPath));
            }
            else
            {
                Assert.NotNull(source.Identity.BaselineTree);
                await Assert.ThrowsAsync<MindStoreException>(() => repo.BindAsync(fixture.BinaryPath, source.Identity with { BaselineCommit = null }));
            }
            Assert.Equal(state, JsonSerializer.Serialize(await store.ReadSharedMindStateAsync(default)));
            Assert.Equal(events, JsonSerializer.Serialize(await store.ReadEventsAsync(0, 100, default)));
            Assert.Equal(heads, JsonSerializer.Serialize(await store.ListDecisionsAsync(null, default)));
            Assert.Equal(noteBytes, await File.ReadAllBytesAsync(note));
            Assert.Equal(source.Identity.BaselineCommit, Assert.Single((await store.ReadSharedMindStateAsync(default)).Sources).Identity.BaselineCommit);
        }
        finally
        {
            if (changedPath is not null && original is not null)
            {
                await File.WriteAllBytesAsync(changedPath, original);
                if (originalAttributes is { } attributes) File.SetAttributes(changedPath, attributes);
            }
        }
        Assert.Equal(snapshot.ObservedDigest, (await source.CaptureAsync()).ObservedDigest);
    }
}
