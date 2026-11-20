using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Neo4j.Driver;
using Xunit;

namespace Constellate.Store.Relate.Tests;

public sealed class ReleaseSnapshotTests
{
    private const string Words = "The importer must save each row and its checkpoint together.";
    private const string Workspace = "checkpoint-lab";

    [Fact]
    public async Task ClosedAuthoredLedgerClonesToReadOnlyBundleAndRestoresItsExactHistoryAndQueries()
    {
        var source = await ClosedStoryAsync();
        var sourceFiles = await FilesAsync(source.Database);
        var bundle = Path.Combine(source.Output, "checkpoint snapshot 🌌.rl");
        var restoredDirectory = Path.Combine(source.Output, "restored ledger");

        AssertSuccess(await RelateAsync(source.Binary, ["clone", source.Database, bundle]));
        Assert.True(File.Exists(bundle));
        var bundleHash = await HashAsync(bundle);
        Assert.Equal(sourceFiles, await FilesAsync(source.Database));

        // This reads the shipped single-file form itself, before restoring it to a writable copy.
        var inspection = await RelateAsync(source.Binary,
            ["query", "MATCH (e:SceneEvent {workspace:'checkpoint-lab'}) RETURN e.json AS json ORDER BY e.seq",
                "--database", bundle, "--read-only", "--jsonl", "--no-agent-mode"]);
        AssertSuccess(inspection);
        var canonical = Encoding.UTF8.GetString(inspection.Bytes)
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(line =>
            {
                using var document = JsonDocument.Parse(line);
                return document.RootElement.GetProperty("json").GetString()!;
            }).ToArray();
        Assert.Equal(source.Before.CanonicalJson, canonical);
        Assert.Equal(bundleHash, await HashAsync(bundle));

        AssertSuccess(await RelateAsync(source.Binary, ["clone", bundle, restoredDirectory]));
        Assert.NotEqual(source.Database, restoredDirectory);
        await using (var restored = await RelateProcess.StartAsync(new(source.Binary, restoredDirectory)))
        await using (var store = await RelateMindStore.OpenAsync(restored.Driver, new(Workspace)))
        {
            // Normal opening is intentional: replay ingestion correctly refuses an existing ledger.
            Assert.Equal(source.Before.CanonicalBytes, (await CaptureAsync(store, restored.Driver)).CanonicalBytes);
        }
        Assert.Equal(bundleHash, await HashAsync(bundle));
        Assert.Equal(sourceFiles, await FilesAsync(source.Database));

        await using var original = await RelateProcess.StartAsync(new(source.Binary, source.Database));
        await using var reopened = await RelateMindStore.OpenAsync(original.Driver, new(Workspace));
        Assert.Equal(source.Before.CanonicalBytes, (await CaptureAsync(reopened, original.Driver)).CanonicalBytes);
    }

    [Fact]
    public async Task ExistingBundleIsRefusedWithoutOverwritingItOrChangingTheClosedSource()
    {
        var source = await ClosedStoryAsync();
        var bundle = Path.Combine(source.Output, "existing snapshot.rl");
        AssertSuccess(await RelateAsync(source.Binary, ["clone", source.Database, bundle]));
        var bundleHash = await HashAsync(bundle);
        var sourceFiles = await FilesAsync(source.Database);

        var refused = await RelateAsync(source.Binary, ["clone", source.Database, bundle]);
        AssertRejected(refused);
        Assert.Equal(bundleHash, await HashAsync(bundle));
        Assert.Equal(sourceFiles, await FilesAsync(source.Database));
    }

    [Fact]
    public async Task InvalidBundleCannotBecomeACompletedCloneOrReplaceAnOwnedSentinel()
    {
        var source = await ClosedStoryAsync();
        var invalid = Path.Combine(source.Output, "invalid source.rl");
        var destination = Path.Combine(source.Output, "refused destination.rl");
        var sentinel = Path.Combine(source.Output, "keep this evidence.txt");
        await File.WriteAllTextAsync(invalid, "This is authored invalid input, not a Relate bundle.", Encoding.UTF8);
        await File.WriteAllTextAsync(sentinel, "Owned sentinel must survive a failed clone.", Encoding.UTF8);
        var invalidHash = await HashAsync(invalid);
        var sentinelHash = await HashAsync(sentinel);
        var sourceFiles = await FilesAsync(source.Database);

        var refused = await RelateAsync(source.Binary, ["clone", invalid, destination]);
        AssertRejected(refused);
        Assert.False(File.Exists(destination));
        Assert.False(Directory.Exists(destination));
        Assert.Equal(invalidHash, await HashAsync(invalid));
        Assert.Equal(sentinelHash, await HashAsync(sentinel));
        Assert.Equal(sourceFiles, await FilesAsync(source.Database));
    }

    private static async Task<ClosedStory> ClosedStoryAsync()
    {
        var fixture = await TestStore.StartAsync(replay: true);
        var child = fixture.Process.ProcessId;
        LedgerSnapshot before;
        try
        {
            foreach (var line in await File.ReadAllLinesAsync(
                Path.Combine(AppContext.BaseDirectory, "Story", "checkpoint-story.events.jsonl")))
            {
                var observed = SceneEventJson.Deserialize(line);
                var recorded = await fixture.Store.RecordAsync(observed,
                    new(observed.Workspace, observed.Session, observed.Harness, "checkpoint-fixture",
                        Observed.Inferred, EventCapabilities.All), default);
                Assert.Equal(ProjectionDisposition.Applied, recorded.Metadata.Projection);
            }
            before = await CaptureAsync(fixture.Store, fixture.Driver);
        }
        finally
        {
            // All later native operations read only this positively owned, quiescent test source.
            await fixture.DisposeAsync();
        }
        Assert.Throws<ArgumentException>(() => Process.GetProcessById(child));
        var output = Path.Combine(fixture.Directory, "snapshot capability 🌌");
        Directory.CreateDirectory(output);
        return new(fixture.BinaryPath, Path.Combine(fixture.Directory, ".relate", "store"), output, before);
    }

    private static async Task<LedgerSnapshot> CaptureAsync(RelateMindStore store, IDriver driver)
    {
        var page = await store.ReadEventsAsync(0, 100, default);
        Assert.Equal(21, page.Items.Count);
        Assert.Null(page.NextAfterSeq);
        Assert.All(page.Items, row =>
        {
            Assert.Equal(Observed.Inferred, row.Event.How); // Committed authored design fixture, not live evidence.
            Assert.Equal(ProjectionDisposition.Applied, row.Metadata.Projection);
            Assert.Equal(row.Event.Seq, row.Receipt.Seq);
            Assert.Equal(row.Event.SourceId, row.Receipt.SourceId);
            Assert.Equal("committed", row.Receipt.State);
        });
        var heads = await store.ListDecisionsAsync(null, default);
        Assert.Equal(new[] { "import.checkpoint", "summary.format" }, heads.Select(row => row.Key));
        Assert.Equal("checkpoint-r2", heads[0].Head.Id);
        Assert.Equal(Words, heads[0].Head.Text);
        Assert.Equal("summary-format-r1", heads[1].Head.Id);
        Assert.Equal("Export a summary of the imported rows.", heads[1].Head.Text);
        var stale = await store.FindStaleAsync("import.checkpoint", default);
        var holder = Assert.Single(stale);
        Assert.Equal("chat-1", holder.Session);
        Assert.Equal("checkpoint-r1", holder.Holds);
        Assert.Equal("ctx-import-01", holder.Packet);
        Assert.Equal(new[] { "ImportBatch.cs@1" }, holder.Produced);
        Assert.Equal(new[] { false }, holder.Checks);
        var trace = await store.TraceAsync("r2-17-before", default);
        Assert.Equal(new Provenance(true, "ImportBatch.cs@2", "chat-4", "ctx-import-02", "checkpoint-r2",
            "you", Words, "chat-3", "r1-17-before"), Assert.Single(trace));
        var recipients = await store.FindRecipientsAsync("checkpoint-r2", default);
        Assert.Equal(new RevisionRecipient("chat-4", "ctx-import-02", "checkpoint-r2", "ImportBatch.cs@2"), Assert.Single(recipients));
        var failing = await store.ReadEvidenceAsync("r1-17-before", default);
        var passing = await store.ReadEvidenceAsync("r2-17-before", default);
        Assert.False(failing.Check.Passed);
        Assert.Equal(23, failing.Check.RowCount);
        Assert.True(passing.Check.Passed);
        Assert.Equal(24, passing.Check.RowCount);
        Assert.Empty(passing.Check.Missing!);
        await using var session = driver.AsyncSession();
        var raw = await (await session.RunAsync(
            "MATCH (e:SceneEvent {workspace:$workspace}) RETURN e.json AS json ORDER BY e.seq",
            new { workspace = Workspace })).ToListAsync();
        var canonical = raw.Select(row => row["json"].As<string>()).ToArray();
        Assert.Equal(21, canonical.Length);
        var schema = Assert.Single(await (await session.RunAsync(
            "MATCH (s:ConstellateSchema {id:'constellate-ledger'}) RETURN s.version AS version,s.lastSeq AS seq,s.lastAt AS at,s.workspace AS workspace,s.lifecycleVersion AS lifecycle")).ToListAsync());
        Assert.Equal(2, schema["version"].As<long>());
        Assert.Equal(21, schema["seq"].As<long>());
        Assert.Equal(Workspace, schema["workspace"].As<string>());
        var schemaFacts = new { Version = schema["version"].As<long>(), Seq = schema["seq"].As<long>(), At = schema["at"].As<ZonedDateTime>().ToString(),
            Workspace = schema["workspace"].As<string>(), Lifecycle = schema["lifecycle"].As<long>() };
        return new(canonical, JsonSerializer.SerializeToUtf8Bytes(new
        {
            Events = page.Items, Canonical = canonical, Heads = heads, Stale = stale, Trace = trace,
            Recipients = recipients, Failing = failing, Passing = passing, Schema = schemaFacts
        }));
    }

    private static async Task<(int Exit, byte[] Bytes)> RelateAsync(string binary, string[] arguments)
    {
        await RelateProcess.VerifyBinaryAsync(binary);
        var start = new ProcessStartInfo(binary)
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
        };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        // Reuse the existing bounded original-child/reap/pipe ownership; no new snapshot runtime API.
        return await GitWorkspaceDiscovery.ProcessAsync(start, null, 1048576, TimeSpan.FromSeconds(15), default);
    }

    private static void AssertSuccess((int Exit, byte[] Bytes) result) =>
        Assert.True(result.Exit == 0, $"Pinned Relate exited {result.Exit} (0x{unchecked((uint)result.Exit):X8}).");

    private static void AssertRejected((int Exit, byte[] Bytes) result) =>
        // A native crash/signal is not a successful semantic refusal.
        Assert.True(result.Exit is > 0 and < 128, $"Expected an ordinary clone refusal; exit={result.Exit} (0x{unchecked((uint)result.Exit):X8}).");

    private static async Task<string> HashAsync(string path)
    {
        await using var stream = File.OpenRead(path);
        return Convert.ToHexString(await SHA256.HashDataAsync(stream));
    }

    private static async Task<string[]> FilesAsync(string directory)
    {
        var files = Directory.GetFiles(directory, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal);
        var hashes = new List<string>();
        foreach (var path in files) hashes.Add(Path.GetRelativePath(directory, path) + "=" + await HashAsync(path));
        return hashes.ToArray();
    }

    private sealed record ClosedStory(string Binary, string Database, string Output, LedgerSnapshot Before);
    private sealed record LedgerSnapshot(string[] CanonicalJson, byte[] CanonicalBytes);
}
