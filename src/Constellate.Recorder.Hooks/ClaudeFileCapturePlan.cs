using System.Text.Json;
using System.Text.Json.Nodes;

namespace Constellate.Recorder.Hooks;

/// <summary>Private executable/configuration bytes fixed before the opted-in original starts.</summary>
internal sealed class ClaudeFileCapturePlan
{
    private readonly Dictionary<string, string> fixedFiles = new(StringComparer.Ordinal);
    internal ClaudeFileHookConfiguration Configuration { get; }
    internal string ConfigurationPath => Path.Combine(Configuration.Directory, "capture.json");
    internal string Root { get; }
    private readonly string dotnet;

    private ClaudeFileCapturePlan(string root, string dotnet, ClaudeFileHookConfiguration configuration)
    { Root = root; this.dotnet = dotnet; Configuration = configuration; }

    internal static Task<ClaudeFileCapturePlan> PrepareAsync(StandardCliLaunch launch, ClaudeHandoffOptions options, CancellationToken ct) =>
        PrepareHandoffAsync(launch, options, options.FileObservations?.HooksAssembly ?? throw ClaudeFileCaptureFiles.Invalid(), ct);

    internal static Task<ClaudeFileCapturePlan> PrepareAsync(StandardCliLaunch launch, ClaudeBriefOptions options, CancellationToken ct) =>
        PrepareCoreAsync(launch, options.Checkout, options.FileCaptureAssembly ?? throw ClaudeFileCaptureFiles.Invalid(), ct);

    // Diagnostic preparation stages the exact helper without constructing a FileWritten callback/producer.
    internal static Task<ClaudeFileCapturePlan> PrepareDiagnosticAsync(StandardCliLaunch launch, ClaudeHandoffOptions options,
        string hooksAssembly, CancellationToken ct)
    {
        if (options.FileObservations is not null) throw ClaudeFileCaptureFiles.Invalid();
        return PrepareHandoffAsync(launch, options, hooksAssembly, ct);
    }

    private static Task<ClaudeFileCapturePlan> PrepareHandoffAsync(StandardCliLaunch launch, ClaudeHandoffOptions options,
        string hooksAssembly, CancellationToken ct)
    {
        if (!options.AllowFileTools) throw ClaudeFileCaptureFiles.Invalid();
        ClaudeFileCaptureFiles.Separate(options.Checkout, hooksAssembly);
        return PrepareCoreAsync(launch, options.Checkout, hooksAssembly, ct);
    }

    private static async Task<ClaudeFileCapturePlan> PrepareCoreAsync(StandardCliLaunch launch, string checkout,
        string hooksAssembly, CancellationToken ct)
    {
        if (!Path.IsPathFullyQualified(hooksAssembly) || hooksAssembly.Any(char.IsControl)) throw ClaudeFileCaptureFiles.Invalid();
        StandardCliLaunch.RealPath(hooksAssembly);
        foreach (var path in new[] { launch.Options.PrivateParent, launch.Options.Dotnet })
        {
            if (!Path.IsPathFullyQualified(path) || path.Any(char.IsControl)) throw ClaudeFileCaptureFiles.Invalid();
            StandardCliLaunch.RealPath(path); ClaudeFileCaptureFiles.Separate(checkout, path);
        }
        StandardCliLaunch.RealPath(Path.Combine(checkout, ".git"));
        if (!Path.Exists(Path.Combine(checkout, ".git"))) throw ClaudeFileCaptureFiles.Invalid();
        var directory = Path.Combine(launch.Directory, "file-capture");
        ClaudeSubagentHookFiles.CreateDirectory(directory);
        var helper = Path.Combine(directory, "helper"); ClaudeSubagentHookFiles.CreateDirectory(helper);
        ClaudeSubagentHookFiles.CreateDirectory(Path.Combine(directory, "boundaries"));
        await ClaudeSubagentHookFiles.WriteNewAsync(Path.Combine(directory, "capture.lock"), [], ct);
        var digests = new Dictionary<string, string>(StringComparer.Ordinal);
        var source = Path.GetDirectoryName(hooksAssembly)!;
        if (Path.GetFileName(hooksAssembly) != "Constellate.Recorder.Hooks.dll") throw ClaudeFileCaptureFiles.Invalid();
        foreach (var name in new[] { "Constellate.Recorder.Hooks.dll", "Constellate.Recorder.Hooks.deps.json",
                     "Constellate.Recorder.Hooks.runtimeconfig.json", "Constellate.Contracts.dll" })
        {
            var path = Path.Combine(source, name); StandardCliLaunch.RealPath(path);
            if ((File.GetAttributes(path) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0) throw ClaudeFileCaptureFiles.Invalid();
            var bytes = await File.ReadAllBytesAsync(path, ct);
            if (bytes.Length is < 1 or > 16 * 1024 * 1024) throw ClaudeFileCaptureFiles.Invalid();
            var target = Path.Combine(helper, name);
            await ClaudeSubagentHookFiles.WriteNewAsync(target, bytes, ct);
            digests.Add(name, ClaudeFileCaptureFiles.Digest(bytes));
        }
        var config = new ClaudeFileHookConfiguration(1, Path.GetFileName(launch.Directory), checkout, directory, helper, digests);
        var plan = new ClaudeFileCapturePlan(launch.Directory, launch.Options.Dotnet, config);
        await ClaudeSubagentHookFiles.WriteNewAsync(plan.ConfigurationPath, JsonSerializer.SerializeToUtf8Bytes(config, ClaudeFileCaptureFiles.Json), ct);
        return plan;
    }
    internal JsonNode Hooks()
    {
        object Handler(string phase) => new
        {
            type = "command", command = dotnet,
            args = new[] { Path.Combine(Configuration.HelperDirectory, "Constellate.Recorder.Hooks.dll"),
                "claude-file-hook", "--config", ConfigurationPath, "--phase", phase },
            timeout = 15
        };
        return JsonSerializer.SerializeToNode(new
        {
            PreToolUse = new[] { new { matcher = "Write|Edit", hooks = new[] { Handler("pre") } } },
            PostToolUse = new[] { new { matcher = "Write|Edit", hooks = new[] { Handler("post") } } }
        })!;
    }
    internal async Task SealAsync(CancellationToken ct)
    {
        foreach (var path in new[] { ConfigurationPath, Path.Combine(Root, "settings.json"),
                     Path.Combine(Root, "mcp.json"), Path.Combine(Root, "connection.json") }
                 .Concat(Configuration.HelperDigests.Keys.Select(name => Path.Combine(Configuration.HelperDirectory, name))))
            fixedFiles.Add(path, ClaudeFileCaptureFiles.Digest(await ClaudeFileCaptureFiles.ReadPrivateAsync(path, 16 * 1024 * 1024, ct)));
        await RequireAsync(ct);
    }
    internal async Task RequireAsync(CancellationToken ct)
    {
        ClaudeFileCaptureFiles.Separate(Configuration.Checkout, Root);
        foreach (var directory in new[] { Root, Configuration.Directory, Configuration.HelperDirectory, Path.Combine(Configuration.Directory, "boundaries") })
            ClaudeSubagentHookFiles.RequireDirectory(directory);
        foreach (var pair in fixedFiles)
            if (ClaudeFileCaptureFiles.Digest(await ClaudeFileCaptureFiles.ReadPrivateAsync(pair.Key, 16 * 1024 * 1024, ct)) != pair.Value)
                throw ClaudeFileCaptureFiles.Invalid();
        if (fixedFiles.Count != 8) throw ClaudeFileCaptureFiles.Invalid();
    }
}
