using System.Text.Json;
using System.Text.Json.Nodes;

namespace Constellate.Recorder.Hooks;

internal sealed class ClaudeRootHookPlan
{
    internal ClaudeRootHookConfiguration Configuration { get; }
    private readonly Dictionary<string, string> fixedFiles = new(StringComparer.Ordinal);
    private readonly string root, dotnet;
    private int ownedClosed;
    internal string ConfigurationPath => Path.Combine(Configuration.Directory, "capture.json");
    private ClaudeRootHookPlan(string root, string dotnet, ClaudeRootHookConfiguration configuration)
    { this.root = root; this.dotnet = dotnet; Configuration = configuration; }
    internal static async Task<ClaudeRootHookPlan> PrepareAsync(StandardCliLaunch launch, ClaudeHandoffOptions options, CancellationToken ct)
    {
        var selected = options.RootHookObservations ?? throw ClaudeRootHookObservation.Invalid();
        var directory = Path.Combine(launch.Directory, "root-hook-capture"); ClaudeSubagentHookFiles.CreateDirectory(directory);
        var helper = launch.FileCapture?.Configuration.HelperDirectory ?? Path.Combine(directory, "helper");
        if (launch.FileCapture is null) ClaudeSubagentHookFiles.CreateDirectory(helper);
        ClaudeSubagentHookFiles.CreateDirectory(Path.Combine(directory, "candidates"));
        await ClaudeSubagentHookFiles.WriteNewAsync(Path.Combine(directory, "capture.lock"), [], ct);
        if (Path.GetFileName(selected.HooksAssembly) != "Constellate.Recorder.Hooks.dll") throw ClaudeRootHookObservation.Invalid();
        var source = Path.GetDirectoryName(selected.HooksAssembly)!; var digests = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var name in ClaudeRootHookFiles.HelperNames)
        {
            var path = Path.Combine(source, name); StandardCliLaunch.RealPath(path);
            if (!File.Exists(path) || (File.GetAttributes(path) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0) throw ClaudeRootHookObservation.Invalid();
            var info = new FileInfo(path); if (info.Length > 16 * 1024 * 1024) throw ClaudeRootHookObservation.Invalid();
            var bytes = await File.ReadAllBytesAsync(path, ct); var digest = ClaudeFileCaptureFiles.Digest(bytes);
            if (launch.FileCapture is { } files)
            { if (files.Configuration.HelperDigests[name] != digest) throw ClaudeRootHookObservation.Invalid(); }
            else await ClaudeSubagentHookFiles.WriteNewAsync(Path.Combine(helper, name), bytes, ct);
            digests.Add(name, digest);
        }
        var config = new ClaudeRootHookConfiguration(1, Path.GetFileName(launch.Directory), options.Checkout, directory, helper, digests);
        var plan = new ClaudeRootHookPlan(launch.Directory, options.Launch.Dotnet, config);
        await ClaudeSubagentHookFiles.WriteNewAsync(plan.ConfigurationPath, JsonSerializer.SerializeToUtf8Bytes(config, ClaudeRootHookFiles.Json), ct);
        return plan;
    }
    internal JsonObject Hooks()
    {
        object Handler() => new { type = "command", command = dotnet, args = new[] { Path.Combine(Configuration.HelperDirectory, "Constellate.Recorder.Hooks.dll"),
            "claude-root-observation-hook", "--config", ConfigurationPath }, timeout = 15 };
        return JsonSerializer.SerializeToNode(new
        { UserPromptSubmit = new[] { new { hooks = new[] { Handler() } } }, Stop = new[] { new { hooks = new[] { Handler() } } } })!.AsObject();
    }
    internal async Task SealAsync(CancellationToken ct)
    {
        foreach (var path in new[] { ConfigurationPath, Path.Combine(root, "settings.json"), Path.Combine(root, "mcp.json"), Path.Combine(root, "connection.json") }
            .Concat(ClaudeRootHookFiles.HelperNames.Select(name => Path.Combine(Configuration.HelperDirectory, name))))
            fixedFiles.Add(path, ClaudeFileCaptureFiles.Digest(await ClaudeFileCaptureFiles.ReadPrivateAsync(path, 16 * 1024 * 1024, ct)));
        await RequireAsync(ct);
    }
    internal async Task RequireAsync(CancellationToken ct)
    {
        foreach (var directory in new[] { root, Configuration.Directory, Configuration.HelperDirectory, Path.Combine(Configuration.Directory, "candidates") }) ClaudeSubagentHookFiles.RequireDirectory(directory);
        if (fixedFiles.Count != 8) throw ClaudeRootHookObservation.Invalid();
        foreach (var pair in fixedFiles)
            if (ClaudeFileCaptureFiles.Digest(await ClaudeFileCaptureFiles.ReadPrivateAsync(pair.Key, 16 * 1024 * 1024, ct)) != pair.Value) throw ClaudeRootHookObservation.Invalid();
        if (Path.Exists(Path.Combine(Configuration.Directory, "capture.failed"))) throw ClaudeRootHookObservation.Invalid();
        var closed = Path.Combine(Configuration.Directory, "capture.closed");
        if (Path.Exists(closed) && (Volatile.Read(ref ownedClosed) == 0 ||
            !(await ClaudeFileCaptureFiles.ReadPrivateAsync(closed, 16, ct)).AsSpan().SequenceEqual("closed"u8))) throw ClaudeRootHookObservation.Invalid();
    }
    internal async Task<IReadOnlyList<ClaudeRootHookRow>> ReadAsync(Func<Task>? afterOriginalRead = null)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        await using var gate = await ClaudeFileCaptureFiles.LockAsync(Configuration.Directory, timeout.Token);
        await RequireAsync(timeout.Token);
        var rows = await ClaudeRootHookFiles.ReadAsync(Configuration, timeout.Token);
        if (afterOriginalRead is not null) await afterOriginalRead(); // Internal deterministic read-boundary test seam.
        await RequireAsync(timeout.Token);
        return rows;
    }
    internal async Task RequireFreshAsync(CancellationToken ct)
    {
        await RequireAsync(ct);
        if (Volatile.Read(ref ownedClosed) != 0 || (await ReadAsync()).Count != 0) throw ClaudeRootHookObservation.Invalid();
    }
    internal async Task CloseAdmissionAsync()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        await using var gate = await ClaudeFileCaptureFiles.LockAsync(Configuration.Directory, timeout.Token);
        var path = Path.Combine(Configuration.Directory, "capture.closed");
        if (Path.Exists(path)) throw ClaudeRootHookObservation.Invalid();
        Volatile.Write(ref ownedClosed, 1);
        await ClaudeSubagentHookFiles.WriteNewAsync(path, "closed"u8.ToArray(), timeout.Token);
    }
}
