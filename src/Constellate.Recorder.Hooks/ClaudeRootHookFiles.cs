using System.Text.Json;
using System.Text.Json.Serialization;

namespace Constellate.Recorder.Hooks;

internal sealed record ClaudeRootHookConfiguration(int Version, string Run, string Checkout, string Directory,
    string HelperDirectory, Dictionary<string, string> HelperDigests);
internal sealed record ClaudeRootHookCandidate([property: JsonRequired] int Version, [property: JsonRequired] string Run,
    [property: JsonRequired] long Ordinal, [property: JsonRequired] DateTimeOffset ReceivedAt,
    [property: JsonRequired] string? Previous, [property: JsonRequired] string Digest, [property: JsonRequired] int Bytes);
internal sealed record ClaudeRootHookRow(ClaudeRootHookCandidate Value, byte[] Descriptor, byte[] Original);

internal static class ClaudeRootHookFiles
{
    internal static readonly string[] HelperNames = ["Constellate.Recorder.Hooks.dll", "Constellate.Recorder.Hooks.deps.json",
        "Constellate.Recorder.Hooks.runtimeconfig.json", "Constellate.Contracts.dll"];
    internal static readonly JsonSerializerOptions Json = new() { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };
    internal static async Task<ClaudeRootHookConfiguration> ConfigurationAsync(string path, CancellationToken ct)
    {
        var bytes = await ClaudeFileCaptureFiles.ReadPrivateAsync(path, 32768, ct);
        using var parsed = JsonDocument.Parse(bytes); CliJson.RejectDuplicates(parsed.RootElement);
        var value = parsed.RootElement.Deserialize<ClaudeRootHookConfiguration>(Json) ?? throw ClaudeRootHookObservation.Invalid();
        if (value.Version != 1 || value.Run is null || !value.Run.StartsWith("standard-cli-", StringComparison.Ordinal) ||
            !Guid.TryParseExact(value.Run["standard-cli-".Length..], "N", out var id) || id == Guid.Empty ||
            !Path.IsPathFullyQualified(value.Checkout) || !ClaudeFileCaptureFiles.Same(Path.GetDirectoryName(path)!, value.Directory) ||
            Path.GetFileName(value.Directory) != "root-hook-capture" || Path.GetFileName(Path.GetDirectoryName(value.Directory)) != value.Run ||
            value.HelperDigests is null || !value.HelperDigests.Keys.Order(StringComparer.Ordinal).SequenceEqual(HelperNames.Order(StringComparer.Ordinal))) throw ClaudeRootHookObservation.Invalid();
        var root = Path.GetDirectoryName(value.Directory)!;
        if (!ClaudeFileCaptureFiles.Same(value.HelperDirectory, Path.Combine(value.Directory, "helper")) &&
            !ClaudeFileCaptureFiles.Same(value.HelperDirectory, Path.Combine(root, "file-capture", "helper"))) throw ClaudeRootHookObservation.Invalid();
        ClaudeFileCaptureFiles.Separate(value.Checkout, value.Directory);
        foreach (var directory in new[] { value.Directory, value.HelperDirectory, Path.Combine(value.Directory, "candidates") }) ClaudeSubagentHookFiles.RequireDirectory(directory);
        StandardCliLaunch.RealPath(value.Checkout);
        foreach (var name in HelperNames)
            if (ClaudeFileCaptureFiles.Digest(await ClaudeFileCaptureFiles.ReadPrivateAsync(Path.Combine(value.HelperDirectory, name), 16 * 1024 * 1024, ct)) != value.HelperDigests[name]) throw ClaudeRootHookObservation.Invalid();
        return value;
    }
    internal static async Task<IReadOnlyList<ClaudeRootHookRow>> ReadAsync(ClaudeRootHookConfiguration config, CancellationToken ct)
    {
        var directory = Path.Combine(config.Directory, "candidates"); ClaudeSubagentHookFiles.RequireDirectory(directory);
        var names = System.IO.Directory.GetFiles(directory).Select(path => Path.GetFileName(path)!).Order(StringComparer.Ordinal).ToArray();
        if (names.Length > 512) throw ClaudeRootHookObservation.Invalid();
        var records = names.Where(name => name!.EndsWith(".json", StringComparison.Ordinal)).ToArray();
        var expected = new HashSet<string>(StringComparer.Ordinal); var rows = new List<ClaudeRootHookRow>();
        string? previous = null; long total = 0;
        foreach (var name in records)
        {
            var ordinal = rows.Count + 1; var prefix = ordinal.ToString("D8", System.Globalization.CultureInfo.InvariantCulture);
            if (name != prefix + ".json" || ordinal > 256) throw ClaudeRootHookObservation.Invalid();
            var descriptor = await ClaudeFileCaptureFiles.ReadPrivateAsync(Path.Combine(directory, name), 4096, ct);
            using var parsed = JsonDocument.Parse(descriptor); CliJson.RejectDuplicates(parsed.RootElement);
            var value = parsed.RootElement.Deserialize<ClaudeRootHookCandidate>(Json) ?? throw ClaudeRootHookObservation.Invalid();
            if (value.Version != 1 || value.Run != config.Run || value.Ordinal != ordinal || value.ReceivedAt == default ||
                value.Previous != previous || value.Bytes is < 1 or > 262144) throw ClaudeRootHookObservation.Invalid();
            var original = await ClaudeFileCaptureFiles.ReadPrivateAsync(Path.Combine(directory, prefix + ".bytes"), 262144, ct);
            if (original.Length != value.Bytes || ClaudeFileCaptureFiles.Digest(original) != value.Digest) throw ClaudeRootHookObservation.Invalid();
            _ = ClaudeRootHookObservation.Parse(original, config.Checkout);
            total += descriptor.Length + original.Length;
            if (total > 64L * 1024 * 1024) throw ClaudeRootHookObservation.Invalid();
            expected.Add(name); expected.Add(prefix + ".bytes"); previous = ClaudeFileCaptureFiles.Digest(descriptor);
            rows.Add(new(value, descriptor, original));
        }
        if (!expected.SetEquals(names!)) throw ClaudeRootHookObservation.Invalid();
        return rows.AsReadOnly();
    }
    internal static void RequirePrefix(IReadOnlyList<ClaudeRootHookRow> before, IReadOnlyList<ClaudeRootHookRow> after)
    {
        if (after.Count < before.Count) throw ClaudeRootHookObservation.Invalid();
        for (var i = 0; i < before.Count; i++)
            if (!before[i].Descriptor.AsSpan().SequenceEqual(after[i].Descriptor) || !before[i].Original.AsSpan().SequenceEqual(after[i].Original)) throw ClaudeRootHookObservation.Invalid();
    }
}
