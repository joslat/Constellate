extern alias LegacyV1;

using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Neo4j.Driver;
using Xunit;
using OldStore = LegacyV1::Constellate.Store.Relate.RelateMindStore;
using OldOptions = LegacyV1::Constellate.Store.Relate.RelateStoreOptions;
using OldBootstrap = LegacyV1::Constellate.Store.Relate.WorkspaceBootstrap;

namespace Constellate.Store.Relate.Tests;

public sealed class LegacyWriterRefusalTests
{
    [Fact]
    public async Task ActualHistoricalWriterWritesV1ThenRefusesTheRealMigratedV2WithoutChangingItsFacts()
    {
        await VerifyFrozenInputsAsync(typeof(OldStore).Assembly);
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        var binary = TestStore.ResolveBinaryPath();
        await using var process = await RelateProcess.StartAsync(new(binary, Path.Combine(repo.Checkout, ".relate", "store")));
        var options = new OldOptions("checkpoint-lab", Bootstrap: new OldBootstrap("Historical writer control", [], [new(HarnessId.Copilot, "GitHub Copilot")]));
        Revision oldHead; EventPage oldEvents;
        await using (var legacy = await OldStore.OpenAsync(process.Driver, options))
        {
            var start = new SceneEvent(0, "legacy-positive-start", DateTimeOffset.UtcNow, "checkpoint-lab", "legacy-session", HarnessId.Copilot,
                SceneKind.SessionStarted, Observed.Observed, JsonSerializer.SerializeToElement(new { }));
            await legacy.RecordAsync(start, new(start.Workspace, start.Session, start.Harness, "legacy-positive-control", start.How, EventCapabilities.Lifecycle), default);
            oldHead = await legacy.ProposeRevisionAsync(new("checkpoint-lab", "legacy-session"), "legacy.rule", "Actual first-party v1 writer words.", [], default);
            oldEvents = await legacy.ReadEventsAsync(0, 100, default);
            Assert.Equal(2, oldEvents.Items.Count); Assert.Equal(oldHead, Assert.Single(await legacy.ListDecisionsAsync(null, default)).Head);
            var (v1, _, _) = await process.Driver.ExecutableQuery("MATCH (s:ConstellateSchema) RETURN s.version AS version").ExecuteAsync();
            Assert.Equal(1, Assert.Single(v1)["version"].As<long>());
        }

        Directory.CreateDirectory(Path.Combine(repo.Checkout, ".mind"));
        var config = Path.Combine(repo.Checkout, ".mind", ".gitignore");
        var originalConfig = "# exact source config\n.cypherlite/\n*.lock\n.cypherlite.writer\n"u8.ToArray();
        await File.WriteAllBytesAsync(config, originalConfig);
        var source = await repo.BindAsync(binary); var snapshot = await source.CaptureAsync();
        await using var current = await RelateMindStore.OpenAsync(process.Driver,
            new("checkpoint-lab", MindDirectory: source.MindDirectory, SharedMind: source));
        await current.ReconcileMindAsync(snapshot, new(source.Identity, 0), default);
        Assert.Equal(JsonSerializer.Serialize(oldEvents), JsonSerializer.Serialize(await current.ReadEventsAsync(0, 100, default)));
        // The v1 writer reported no kind and no scope. The current reader reports the same head, read as a rule (W4) of the
        // workspace (W5), and writes neither.
        var migratedHead = Assert.Single(await current.ListDecisionsAsync(null, default)).Head;
        Assert.Equal((oldHead, "rule", "workspace"), (migratedHead with { Kind = null, Scope = null }, migratedHead.Kind, migratedHead.Scope));
        var (kinds, _, _) = await process.Driver.ExecutableQuery("MATCH (d:Decision) WHERE d.kind IS NOT NULL RETURN count(d) AS count").ExecuteAsync();
        Assert.Equal(0, Assert.Single(kinds)["count"].As<long>());
        var before = await FactsAsync(current, process.Driver);
        var failure = await Assert.ThrowsAsync<MindStoreException>(() => OldStore.OpenAsync(process.Driver, options));
        Assert.Equal(MindStoreError.DataIntegrityError, failure.Error);
        Assert.Equal(before, await FactsAsync(current, process.Driver));
        Assert.Equal(originalConfig, await File.ReadAllBytesAsync(config));
        Assert.Equal(snapshot.ObservedDigest, (await source.CaptureAsync()).ObservedDigest);
        var (v2, _, _) = await process.Driver.ExecutableQuery("MATCH (s:ConstellateSchema) RETURN s.version AS version").ExecuteAsync();
        Assert.Equal(2, Assert.Single(v2)["version"].As<long>());
    }

    private static async Task<string> FactsAsync(RelateMindStore store, IDriver driver)
    {
        var (schema, _, _) = await driver.ExecutableQuery("MATCH (s:ConstellateSchema) RETURN s.version AS version,s.workspace AS workspace,s.lastSeq AS seq,s.lifecycleVersion AS lifecycle").ExecuteAsync();
        var (nodes, _, _) = await driver.ExecutableQuery("MATCH (n) RETURN count(n) AS count").ExecuteAsync();
        var (edges, _, _) = await driver.ExecutableQuery("MATCH ()-[r]->() RETURN count(r) AS count").ExecuteAsync();
        var row = Assert.Single(schema);
        return JsonSerializer.Serialize(new { Version = row["version"].As<long>(), Workspace = row["workspace"].As<string>(), Seq = row["seq"].As<long>(),
            Lifecycle = row["lifecycle"].As<long>(), Nodes = Assert.Single(nodes)["count"].As<long>(), Edges = Assert.Single(edges)["count"].As<long>(),
            Events = await store.ReadEventsAsync(0, 100, default), Heads = await store.ListDecisionsAsync(null, default), Mind = await store.ReadSharedMindStateAsync(default) });
    }

    private static async Task VerifyFrozenInputsAsync(Assembly assembly)
    {
        using var manifest = assembly.GetManifestResourceStream("LegacyV1.provenance.json") ?? throw new IOException("legacy_manifest_missing");
        using var buffer = new MemoryStream(); await manifest.CopyToAsync(buffer);
        var bytes = buffer.ToArray();
        Assert.Equal("9DE5EFF5D399C85F12650550E04EF237A9847EB16460FC4517D65DC3EE65E4CF", Convert.ToHexString(SHA256.HashData(bytes)));
        using var document = JsonDocument.Parse(bytes); var root = document.RootElement;
        Assert.Equal("5f71a04ea415439351cad322caf0199ceabd524e", root.GetProperty("Commit").GetString());
        Assert.Equal("Apache-2.0", root.GetProperty("License").GetString()); Assert.Equal(7, root.GetProperty("SourceFileCount").GetInt32());
        var files = root.GetProperty("Files").EnumerateArray().ToArray(); Assert.Equal(9, files.Length);
        foreach (var file in files)
        {
            using var source = assembly.GetManifestResourceStream(file.GetProperty("Resource").GetString()!) ?? throw new IOException("legacy_input_missing");
            using var content = new MemoryStream(); await source.CopyToAsync(content); var raw = content.ToArray();
            Assert.Equal(file.GetProperty("Bytes").GetInt32(), raw.Length);
            Assert.Equal(file.GetProperty("Sha256").GetString(), Convert.ToHexString(SHA256.HashData(raw)));
            using var gitBlob = new MemoryStream();
            await gitBlob.WriteAsync(Encoding.ASCII.GetBytes("blob " + raw.Length.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\0"));
            await gitBlob.WriteAsync(raw);
            Assert.Equal(file.GetProperty("Blob").GetString(), Convert.ToHexStringLower(SHA1.HashData(gitBlob.ToArray())));
        }
    }
}
