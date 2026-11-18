using System.Diagnostics;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Store.Relate;
using Microsoft.Extensions.AI;
using Neo4j.Driver;
using Xunit;

namespace Constellate.Memory.Tests;

internal sealed class MemoryFixture(RelateProcess process, RelateMindStore ledger, string workspace, string checkout) : IAsyncDisposable
{
    internal static EmbeddingProfile Profile { get; } = new("controlled", "controlled-model", 16, new('1', 64));
    internal RelateProcess Process { get; } = process;
    internal IDriver Driver => Process.Driver;
    internal RelateMindStore Ledger { get; } = ledger;
    internal string Workspace { get; } = workspace;
    internal string Checkout { get; } = checkout;
    internal static DateTimeOffset At { get; } = DateTimeOffset.Parse("2026-11-18T12:34:56.1234567+01:00");

    internal static async Task<MemoryFixture> CreateAsync(bool replay = false)
    {
        var checkout = new DirectoryInfo(AppContext.BaseDirectory);
        while (checkout is not null && !File.Exists(Path.Combine(checkout.FullName, "Constellate.slnx"))) checkout = checkout.Parent;
        var root = checkout ?? throw new InvalidOperationException("Test checkout not found.");
        var binary = Environment.GetEnvironmentVariable("CONSTELLATE_RELATE_BINARY");
        for (var cursor = root; cursor is not null && binary is null; cursor = cursor.Parent)
        {
            var path = Path.Combine(cursor.FullName, "lab", "09-agentmemory-on-relate", OperatingSystem.IsWindows() ? "relate.exe" : "relate");
            if (File.Exists(path)) binary = path;
        }
        var process = await RelateProcess.StartAsync(new(binary ?? throw new InvalidOperationException("Pinned Relate binary required."),
            Path.Combine(root.FullName, ".relate", "memory", "tests", Guid.NewGuid().ToString("N"))));
        try
        {
            var workspace = replay ? "checkpoint-lab" : "memory-workspace";
            var metadata = replay ? null : new WorkspaceBootstrap("Memory fixture", [new("task", "Keep exact words")], [new(HarnessId.ClaudeCode, "Claude")]);
            var ledger = await RelateMindStore.OpenAsync(process.Driver, new(workspace, Replay: replay, Bootstrap: metadata));
            return new(process, ledger, workspace, root.FullName);
        }
        catch { await process.DisposeAsync(); throw; }
    }

    internal Task<RelateMemoryIndex> OpenAsync(TestEmbeddings generator, EmbeddingProfile? profile = null, IDriver? driver = null) =>
        RelateMemoryIndex.OpenAsync(driver ?? Driver, Workspace, profile ?? Profile, generator);

    internal Task<RecordedEvent> CaptureAsync(string id = "interaction", string text = "  Save each row + its checkpoint together.\r\nλ🙂  ") =>
        Ledger.RecordAsync(new(0, "source-" + id, At, "memory-workspace", null, HarnessId.None,
            SceneKind.TurnEnded, Observed.Observed, JsonSerializer.SerializeToElement(new
            { Interaction = new { id, author = "you", text, at = At } })),
            new("memory-workspace", null, HarnessId.None, "constellate-composer", Observed.Observed,
                EventCapabilities.Words | EventCapabilities.ComposerWords | EventCapabilities.HostIdentity), default);

    internal async Task<IReadOnlyList<IRecord>> QueryAsync(string text, object? parameters = null)
    {
        await using var session = Driver.AsyncSession();
        var cursor = await session.RunAsync(text, parameters);
        return await cursor.ToListAsync();
    }

    public async ValueTask DisposeAsync()
    {
        var pid = Process.ProcessId;
        try { await Ledger.DisposeAsync(); }
        finally { await Process.DisposeAsync(); }
        Assert.Throws<ArgumentException>(() => System.Diagnostics.Process.GetProcessById(pid));
    }
}

internal sealed class TestEmbeddings : IEmbeddingGenerator<string, Embedding<float>>
{
    internal int Calls;
    internal bool Disposed;
    internal Func<CancellationToken, Task>? BeforeReturn;
    internal float[]? Vector;
    public async Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(IEnumerable<string> values,
        EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref Calls);
        if (BeforeReturn is not null) await BeforeReturn(cancellationToken);
        return new(values.Select(_ => new Embedding<float>(Vector ?? [1f, .. new float[15]]) { ModelId = "controlled-model" }));
    }
    public object? GetService(Type serviceType, object? serviceKey = null) => null;
    public void Dispose() => Disposed = true;
}
