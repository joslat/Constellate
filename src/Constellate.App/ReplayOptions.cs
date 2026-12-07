using System.Text.Json;

namespace Constellate.App;

public sealed record ReplayOptions(string EventsPath, string? RelateBinaryPath = null, string? ReplayRoot = null,
    StoryMoment Moment = StoryMoment.Waiting, bool VerifyReplay = false)
{
    public string? RecordingManifestPath { get; init; }
    /// <summary>A separate, read-only Relate store derived from Git, shown first in the Memory Navigator's "Git history" scope.</summary>
    public string? BuildStorePath { get; init; }
    /// <summary>Outside repositories' stores, derived from Git and read-only, offered after the build store in the same scope.
    /// Given as one value, absolute paths separated by <see cref="Path.PathSeparator"/>.</summary>
    public IReadOnlyList<string> OutsideStorePaths { get; init; } = [];
    /// <summary>Every store the "Git history" scope offers, in the order it offers them.</summary>
    public IReadOnlyList<string> GitHistoryStorePaths => BuildStorePath is { } build ? [build, .. OutsideStorePaths] : OutsideStorePaths;
    public static ReplayOptions Parse(string[] args)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        var verify = false;
        for (var index = 0; index < args.Length; index++)
        {
            var name = args[index];
            if (name == "--verify-replay")
            {
                if (verify) throw new ArgumentException("--verify-replay cannot be repeated.");
                verify = true;
                continue;
            }
            if (name is not ("--events" or "--recording" or "--relate-binary" or "--replay-root" or "--moment" or "--build-store" or "--outside-stores"))
                throw new ArgumentException("Unknown replay argument.");
            if (index + 1 >= args.Length || string.IsNullOrWhiteSpace(args[index + 1]) || args[index + 1].StartsWith("--", StringComparison.Ordinal))
                throw new ArgumentException(name + " requires a value.");
            if (!values.TryAdd(name, args[++index])) throw new ArgumentException(name + " cannot be repeated.");
        }
        if (values.ContainsKey("--recording") && values.ContainsKey("--events"))
            throw new ArgumentException("Choose either --recording or --events.");
        var moment = StoryMoment.Waiting;
        if (values.TryGetValue("--moment", out var selected) && (!Enum.TryParse(selected, true, out moment) || !Enum.IsDefined(moment)))
            throw new ArgumentException("--moment requires Waiting, Impact or Passing.");
        if (values.TryGetValue("--build-store", out var buildStore) && !Path.IsPathFullyQualified(buildStore))
            throw new ArgumentException("--build-store requires an absolute path.");
        string[] outside = values.TryGetValue("--outside-stores", out var list)
            ? list.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) : [];
        if (values.ContainsKey("--outside-stores") && (outside.Length == 0 || !outside.All(Path.IsPathFullyQualified)))
            throw new ArgumentException("--outside-stores requires absolute paths separated by '" + Path.PathSeparator + "'.");
        return new(values.GetValueOrDefault("--events") ?? Path.Combine(AppContext.BaseDirectory, "Story", "checkpoint-story.events.jsonl"),
            values.GetValueOrDefault("--relate-binary"), values.GetValueOrDefault("--replay-root"), moment, verify)
            { RecordingManifestPath = values.GetValueOrDefault("--recording"), BuildStorePath = buildStore, OutsideStorePaths = outside };
    }
}

public static class ReplayBinary
{
    public static string Resolve(string? requested)
    {
        var configured = requested ?? Environment.GetEnvironmentVariable("CONSTELLATE_RELATE_BINARY");
        if (!string.IsNullOrWhiteSpace(configured))
        {
            var path = Path.GetFullPath(configured);
            if (!File.Exists(path))
            {
                RunLog.Error("relate", "binary-missing", "The configured Relate binary does not exist.", null, ("path", path),
                    ("from", requested is null ? "CONSTELLATE_RELATE_BINARY" : "--relate-binary"));
                throw new FileNotFoundException("Configured Relate binary is unavailable.", path);
            }
            RunLog.Info("relate", "resolved", "The Relate binary was named at startup.", ("path", path),
                ("from", requested is null ? "CONSTELLATE_RELATE_BINARY" : "--relate-binary"));
            return path;
        }
        var platform = Platform.Current.RuntimeKey;
        using var stream = typeof(ReplayBinary).Assembly.GetManifestResourceStream("Constellate.App.releases.json")
            ?? throw new InvalidOperationException("Pinned Relate manifest is unavailable.");
        using var manifest = JsonDocument.Parse(stream);
        if (!manifest.RootElement.GetProperty("platforms").TryGetProperty(platform, out var entry))
            throw new PlatformNotSupportedException("No pinned Relate release for " + platform + ".");
        var asset = entry.GetProperty("asset").GetString()!;
        // The app's own folder (in a macOS bundle also Contents/Resources), then the current folder, each walked upward.
        foreach (var start in Platform.Current.ApplicationFolders(AppContext.BaseDirectory).Append(Environment.CurrentDirectory).Distinct(StringComparer.Ordinal))
        {
            for (var directory = new DirectoryInfo(start); directory is not null; directory = directory.Parent)
            {
                foreach (var candidate in new[]
                {
                    Path.Combine(directory.FullName, "tools", "relate", "bin", asset),
                    Path.Combine(directory.FullName, "tools", "relate", asset),
                    Path.Combine(directory.FullName, "relate", asset), Path.Combine(directory.FullName, asset)
                })
                    if (File.Exists(candidate))
                    {
                        RunLog.Info("relate", "resolved", "The pinned Relate binary was found beside the app.", ("path", candidate), ("from", "search"));
                        return candidate;
                    }
            }
        }
        RunLog.Error("relate", "binary-missing", "No pinned Relate binary was found beside the app.", null, ("asset", asset),
            ("searched", string.Join(", ", Platform.Current.ApplicationFolders(AppContext.BaseDirectory).Append(Environment.CurrentDirectory))));
        throw new FileNotFoundException("Pinned Relate binary is unavailable. Supply --relate-binary or CONSTELLATE_RELATE_BINARY; the app does not download it.");
    }
}
