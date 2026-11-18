using Constellate.Contracts;
using Neo4j.Driver;

namespace Constellate.Store.Relate.Tests;

internal sealed class TestStore(RelateProcess process, RelateMindStore store, string directory, string binaryPath,
    SharedMindSourceTests.SourceRepository? repository = null, SharedMindSourceBinding? binding = null) : IAsyncDisposable
{
    public RelateProcess Process { get; } = process;
    public RelateMindStore Store { get; } = store;
    public IDriver Driver => Process.Driver;
    public string Directory { get; } = directory;
    public string BinaryPath { get; } = binaryPath;
    public SharedMindSourceBinding? Binding { get; } = binding;

    public static async Task<TestStore> StartAsync(bool replay = false, bool bootstrap = false, bool export = false, bool deferExport = false,
        WorkspaceBootstrap? bootstrapMetadata = null)
    {
        var root = TestCheckout();
        var binary = ResolveBinaryPath();
        var repository = export ? await SharedMindSourceTests.SourceRepository.CreateAsync() : null;
        var directory = repository?.Checkout ?? Path.Combine(root.FullName, ".relate", "tests", Guid.NewGuid().ToString("N"));
        RelateProcess? process = null;
        try
        {
            var binding = repository is null ? null : await repository.BindAsync(binary);
            process = await RelateProcess.StartAsync(new(binary, Path.Combine(directory, ".relate", "store")));
            var metadata = bootstrapMetadata ?? (bootstrap ? new WorkspaceBootstrap("Checkpoint Lab", [new("resume-import", "Recover rows")], [new(HarnessId.Copilot, "GitHub Copilot")]) : null);
            var store = await RelateMindStore.OpenAsync(process.Driver, new("checkpoint-lab", replay, binding?.MindDirectory, export && !deferExport ? binary : null, metadata, binding));
            if (binding is not null) await store.ReconcileMindAsync(await binding.CaptureAsync(), new(binding.Identity, 0), default);
            return new(process, store, directory, binary, repository, binding);
        }
        catch
        {
            try { if (process is not null) await process.DisposeAsync(); }
            finally { if (repository is not null) await repository.DisposeAsync(); }
            throw;
        }
    }

    private static DirectoryInfo TestCheckout()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "Constellate.slnx"))) root = root.Parent;
        return root ?? throw new InvalidOperationException("Cannot find test checkout.");
    }

    internal static string ResolveBinaryPath()
    {
        var root = TestCheckout();
        var binary = Environment.GetEnvironmentVariable("CONSTELLATE_RELATE_BINARY");
        for (var search = root; binary is null && search is not null; search = search.Parent)
        {
            var candidate = Path.Combine(search.FullName, "lab", "09-agentmemory-on-relate", OperatingSystem.IsWindows() ? "relate.exe" : "relate");
            if (File.Exists(candidate)) binary = candidate;
        }
        if (binary is null) throw new InvalidOperationException("Set CONSTELLATE_RELATE_BINARY to the checksum-pinned Relate 1.0.1 binary.");
        return binary;
    }

    public async ValueTask DisposeAsync()
    {
        try { await Store.DisposeAsync(); }
        finally
        {
            try { await Process.DisposeAsync(); }
            finally { if (repository is not null) await repository.DisposeAsync(); }
        }
    }
}
