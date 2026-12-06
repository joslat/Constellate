using Constellate.Contracts;
using Constellate.Recorder.Hooks;

namespace Constellate.App;

public enum AppLaunchMode { Replay, VerifyReplay, Live, VerifyLiveStartup, RunLiveCohort }

/// <summary>Mode selection is complete before opening a store, coding context or desktop lifetime.</summary>
public sealed record AppLaunchOptions(AppLaunchMode Mode, ReplayOptions? Replay, LiveWorkspaceOptions? Live)
{
    public bool AllowActualModel { get; init; }

    public static AppLaunchOptions Parse(string[] args) =>
        Parse(args, name => Environment.GetEnvironmentVariable(name, EnvironmentVariableTarget.Process));

    internal static AppLaunchOptions Parse(string[] args, Func<string, string?> readProcessVariable)
    {
        ArgumentNullException.ThrowIfNull(readProcessVariable);
        var selectors = args.Where(value => value is "--live" or "--verify-live-startup" or "--verify-replay" or "--run-live-cohort").ToArray();
        if (selectors.Length > 1) throw new ArgumentException("Choose one startup mode; mode flags cannot be repeated or combined.");
        if (selectors.FirstOrDefault() is not ("--live" or "--verify-live-startup" or "--run-live-cohort"))
        {
            var replay = ReplayOptions.Parse(args);
            return new(replay.VerifyReplay ? AppLaunchMode.VerifyReplay : AppLaunchMode.Replay, replay, null);
        }
        var cohort = selectors[0] == "--run-live-cohort";
        const string bitdeerLimitsFlag = "--claude-bitdeer-client-limits";
        var bitdeerLimits = args.Count(value => value == bitdeerLimitsFlag);
        if (bitdeerLimits > 1) throw new ArgumentException("Bitdeer client limits cannot be repeated.");
        var handoverFiles = args.Count(value => value == "--handover-file-tools");
        if (handoverFiles > 1 || cohort && handoverFiles != 0) throw new ArgumentException("Invalid hand-over file-tools option.");
        var allowActual = args.Count(value => value == "--allow-actual-model");
        if (cohort ? allowActual != 1 : allowActual != 0) throw new ArgumentException("Actual cohort execution requires one explicit model opt-in.");
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var replayFlag in new[] { "--events", "--moment", "--replay-root" })
            if (args.Contains(replayFlag, StringComparer.Ordinal)) throw new ArgumentException("Replay options cannot be combined with live startup.");
        for (var index = 0; index < args.Length; index++)
        {
            var name = args[index];
            if (name is "--live" or "--verify-live-startup" or "--run-live-cohort" or "--handover-file-tools" or bitdeerLimitsFlag || cohort && name == "--allow-actual-model") continue;
            if (name is not ("--dotnet" or "--relate-binary" or "--live-root" or "--workspace" or "--harness" or "--claude-executable" or "--claude-bitdeer-model" or
                "--claude-allowance-executable" or "--codex-allowance-executable" or "--allowance-root" or "--handover-claude-executable" or "--memory-ollama" or "--home-root")) throw new ArgumentException("Unknown live startup argument.");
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
        Uri? memoryEndpoint = null;
        if (values.TryGetValue("--memory-ollama", out var memory))
        {
            if (selectors[0] != "--live" || !Uri.TryCreate(memory, UriKind.Absolute, out memoryEndpoint))
                throw new ArgumentException("Local memory is an explicit ordinary live option.");
            LiveWorkspaceOptions.ValidateMemoryEndpoint(memoryEndpoint);
        }
        // The home store holds the personal mind. It belongs to the interactive desktop only; without the flag the desktop uses the profile default.
        if (values.TryGetValue("--home-root", out var home) && (selectors[0] != "--live" || !Path.IsPathFullyQualified(home)))
            throw new ArgumentException("--home-root requires an absolute folder and the ordinary live desktop.");
        var recipient = values.GetValueOrDefault("--handover-claude-executable");
        if (recipient is not null && (!Path.IsPathFullyQualified(recipient) || harness != HarnessId.Copilot || cohort) || handoverFiles != 0 && recipient is null)
            throw new ArgumentException("Hand-over requires its separate absolute Claude coding executable and a Copilot source.");
        foreach (var flag in new[] { "--claude-allowance-executable", "--codex-allowance-executable", "--allowance-root" })
            if (values.TryGetValue(flag, out var path) && !Path.IsPathFullyQualified(path)) throw new ArgumentException(flag + " requires an absolute trusted path.");
        if (harness == HarnessId.ClaudeCode ? claude is null || !Path.IsPathFullyQualified(claude) : claude is not null)
            throw new ArgumentException("Claude Code requires --claude-executable with an absolute native executable path.");
        if (cohort && (harness != HarnessId.ClaudeCode || values.ContainsKey("--workspace") ||
            !values.TryGetValue("--live-root", out _) || !values.TryGetValue("--relate-binary", out var binary) || !Path.IsPathFullyQualified(binary)))
            throw new ArgumentException("The actual cohort requires fresh private Claude state and explicit trusted paths.");
        ClaudeBitdeerRoute? bitdeerRoute = null;
        if (bitdeerLimits != 0 && !values.ContainsKey("--claude-bitdeer-model"))
            throw new ArgumentException("Bitdeer client limits require --claude-bitdeer-model.");
        if (values.TryGetValue("--claude-bitdeer-model", out var bitdeerModel))
        {
            if (harness != HarnessId.ClaudeCode || recipient is not null || handoverFiles != 0 ||
                values.ContainsKey("--claude-allowance-executable"))
                throw new ArgumentException("A scoped Bitdeer route requires Claude Code without a first-party allowance reader or hand-over route.");
            var credential = readProcessVariable("BITDEER_API_KEY") ?? string.Empty;
            bitdeerRoute = bitdeerLimits == 1
                ? ClaudeBitdeerRoute.WithClientLimits(bitdeerModel, credential)
                : new(bitdeerModel, credential);
        }
        return new(cohort ? AppLaunchMode.RunLiveCohort : selectors[0] == "--live" ? AppLaunchMode.Live : AppLaunchMode.VerifyLiveStartup, null,
            new(dotnet, values.GetValueOrDefault("--relate-binary"), values.GetValueOrDefault("--live-root"), values.GetValueOrDefault("--workspace"))
            { Harness = harness, ClaudeExecutablePath = claude, BitdeerRoute = bitdeerRoute,
                ClaudeAllowanceExecutablePath = values.GetValueOrDefault("--claude-allowance-executable"),
                CodexAllowanceExecutablePath = values.GetValueOrDefault("--codex-allowance-executable"),
                AllowanceStateRoot = values.GetValueOrDefault("--allowance-root"), HandoverClaudeExecutablePath = recipient,
                HandoverFileTools = handoverFiles == 1, MemoryOllamaEndpoint = memoryEndpoint, HomeRoot = values.GetValueOrDefault("--home-root") }) { AllowActualModel = cohort };
    }
}
