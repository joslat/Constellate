using Constellate.Contracts;

namespace Constellate.App;

public enum AppLaunchMode { Replay, VerifyReplay, Live, VerifyLiveStartup }

/// <summary>Mode selection is complete before opening a store, coding context or desktop lifetime.</summary>
public sealed record AppLaunchOptions(AppLaunchMode Mode, ReplayOptions? Replay, LiveWorkspaceOptions? Live)
{
    public static AppLaunchOptions Parse(string[] args)
    {
        var selectors = args.Where(value => value is "--live" or "--verify-live-startup" or "--verify-replay").ToArray();
        if (selectors.Length > 1) throw new ArgumentException("Choose one startup mode; mode flags cannot be repeated or combined.");
        if (selectors.FirstOrDefault() is not ("--live" or "--verify-live-startup"))
        {
            var replay = ReplayOptions.Parse(args);
            return new(replay.VerifyReplay ? AppLaunchMode.VerifyReplay : AppLaunchMode.Replay, replay, null);
        }
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var replayFlag in new[] { "--events", "--moment", "--replay-root" })
            if (args.Contains(replayFlag, StringComparer.Ordinal)) throw new ArgumentException("Replay options cannot be combined with live startup.");
        for (var index = 0; index < args.Length; index++)
        {
            var name = args[index];
            if (name is "--live" or "--verify-live-startup") continue;
            if (name is not ("--dotnet" or "--relate-binary" or "--live-root" or "--workspace" or "--harness" or "--claude-executable")) throw new ArgumentException("Unknown live startup argument.");
            if (++index >= args.Length || string.IsNullOrWhiteSpace(args[index]) || args[index].StartsWith("--", StringComparison.Ordinal))
                throw new ArgumentException(name + " requires a value.");
            if (!values.TryAdd(name, args[index])) throw new ArgumentException(name + " cannot be repeated.");
        }
        if (!values.TryGetValue("--dotnet", out var dotnet) || !Path.IsPathFullyQualified(dotnet))
            throw new ArgumentException("Live startup requires --dotnet with an absolute trusted dotnet path.");
        if (values.TryGetValue("--live-root", out var root) && !Path.IsPathFullyQualified(root))
            throw new ArgumentException("--live-root requires an absolute path for fresh runs.");
        if (values.TryGetValue("--workspace", out var workspace) && !Path.IsPathFullyQualified(workspace))
            throw new ArgumentException("--workspace requires an absolute selected repository path.");
        var harness = values.GetValueOrDefault("--harness") switch
        {
            null or "copilot" => HarnessId.Copilot, "claude-code" => HarnessId.ClaudeCode,
            _ => throw new ArgumentException("--harness must be copilot or claude-code.")
        };
        var claude = values.GetValueOrDefault("--claude-executable");
        if (harness == HarnessId.ClaudeCode ? claude is null || !Path.IsPathFullyQualified(claude) : claude is not null)
            throw new ArgumentException("Claude Code requires --claude-executable with an absolute native executable path.");
        return new(selectors[0] == "--live" ? AppLaunchMode.Live : AppLaunchMode.VerifyLiveStartup, null,
            new(dotnet, values.GetValueOrDefault("--relate-binary"), values.GetValueOrDefault("--live-root"), values.GetValueOrDefault("--workspace"))
            { Harness = harness, ClaudeExecutablePath = claude });
    }
}
