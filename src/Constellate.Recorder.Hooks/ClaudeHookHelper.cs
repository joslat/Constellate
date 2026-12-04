using System.Text.Json;
using System.Text.Json.Nodes;

namespace Constellate.Recorder.Hooks;

internal static class ClaudeHookHelper
{
    private const string Assembly = "Constellate.Recorder.Hooks.dll";
    private const string Dependencies = "Constellate.Recorder.Hooks.deps.json";
    private const string RuntimeConfig = "Constellate.Recorder.Hooks.runtimeconfig.json";
    internal static readonly string[] Names = [Assembly, RuntimeConfig, Dependencies, "Constellate.Contracts.dll"];

    internal static async Task<Dictionary<string, string>> StageAsync(string assembly, string destination,
        IReadOnlyDictionary<string, string>? staged, CancellationToken ct)
    {
        StandardCliLaunch.RealPath(assembly);
        if (Path.GetFileName(assembly) != Assembly) throw ClaudeFileCaptureFiles.Invalid();
        var source = Path.GetDirectoryName(assembly)!;
        var digests = new Dictionary<string, string>(StringComparer.Ordinal);
        var useInstalledRuntime = false;
        foreach (var name in Names)
        {
            var path = Path.Combine(source, name);
            StandardCliLaunch.RealPath(path);
            if (!File.Exists(path) || (File.GetAttributes(path) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
                throw ClaudeFileCaptureFiles.Invalid();
            var size = new FileInfo(path).Length;
            if (size is < 1 or > 16 * 1024 * 1024) throw ClaudeFileCaptureFiles.Invalid();
            var bytes = await File.ReadAllBytesAsync(path, ct);
            if (bytes.Length is < 1 or > 16 * 1024 * 1024) throw ClaudeFileCaptureFiles.Invalid();
            if (name == RuntimeConfig)
            {
                var frameworkConfig = FrameworkDependentConfig(bytes);
                useInstalledRuntime = !ReferenceEquals(bytes, frameworkConfig);
                bytes = frameworkConfig;
            }
            if (name == Dependencies && useInstalledRuntime) bytes = OmitBundledRuntimeDependencies(bytes);
            var digest = ClaudeFileCaptureFiles.Digest(bytes);
            if (staged is null)
                await ClaudeSubagentHookFiles.WriteNewAsync(Path.Combine(destination, name), bytes, ct);
            else if (!staged.TryGetValue(name, out var existing) || existing != digest)
                throw ClaudeFileCaptureFiles.Invalid();
            digests.Add(name, digest);
        }
        return digests;
    }

    internal static byte[] FrameworkDependentConfig(byte[] bytes)
    {
        var config = JsonNode.Parse(bytes)?.AsObject() ?? throw ClaudeFileCaptureFiles.Invalid();
        var options = config["runtimeOptions"]?.AsObject() ?? throw ClaudeFileCaptureFiles.Invalid();
        if (options["includedFrameworks"] is null) return bytes;

        // The staged helper uses the caller's dotnet. Only the desktop app includes the native runtime.
        if (options["includedFrameworks"] is not JsonArray { Count: 1 } frameworks ||
            frameworks[0] is not JsonObject runtime || runtime["name"]?.GetValue<string>() != "Microsoft.NETCore.App" ||
            !Version.TryParse(runtime["version"]?.GetValue<string>(), out var version) ||
            options["tfm"]?.GetValue<string>() != $"net{version.Major}.{version.Minor}" ||
            options.ContainsKey("framework") || options.ContainsKey("frameworks"))
            throw ClaudeFileCaptureFiles.Invalid();

        options.Remove("includedFrameworks");
        options["framework"] = new JsonObject
        {
            ["name"] = "Microsoft.NETCore.App",
            ["version"] = $"{version.Major}.{version.Minor}.0"
        };
        return JsonSerializer.SerializeToUtf8Bytes(config);
    }

    internal static byte[] OmitBundledRuntimeDependencies(byte[] bytes)
    {
        var manifest = JsonNode.Parse(bytes)?.AsObject() ?? throw ClaudeFileCaptureFiles.Invalid();
        var libraries = manifest["libraries"]?.AsObject() ?? throw ClaudeFileCaptureFiles.Invalid();
        var bundled = libraries.Where(item => item.Key.StartsWith("runtimepack.Microsoft.NETCore.App.Runtime.", StringComparison.Ordinal) &&
            item.Value?["type"]?.GetValue<string>() == "runtimepack").Select(item => item.Key).ToArray();
        var targets = manifest["targets"]?.AsObject() ?? throw ClaudeFileCaptureFiles.Invalid();
        foreach (var library in bundled)
        {
            libraries.Remove(library);
            var dependency = library.Split('/', 2)[0];
            foreach (var (_, entries) in targets)
            {
                var target = entries?.AsObject() ?? throw ClaudeFileCaptureFiles.Invalid();
                target.Remove(library);
                foreach (var (_, entry) in target)
                    entry?["dependencies"]?.AsObject().Remove(dependency);
            }
        }
        return JsonSerializer.SerializeToUtf8Bytes(manifest);
    }
}
