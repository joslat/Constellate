namespace Constellate.Recorder.Hooks;

internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "claude-root-observation-hook") return await ClaudeRootObservationHook.MainAsync(args);
        if (args.Length > 0 && args[0] == "claude-file-hook") return await ClaudeFileHook.MainAsync(args);
        if (args.Length > 0 && args[0] == ClaudeTestCommandHook.Verb)
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            return await ClaudeTestCommandHook.MainAsync(args, Console.OpenStandardInput(), Console.Error, timeout.Token);
        }
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        return await RunAsync(args, Console.OpenStandardInput(), Console.Error, cancellation.Token);
    }

    internal static async Task<int> RunAsync(string[] args, Stream input, TextWriter error, CancellationToken ct, TextWriter? output = null, HttpClient? stopClient = null)
    {
        if (args.Length > 0 && args[0] == "claude-root-stop-hook")
        {
            try
            {
                if (args is not ["claude-root-stop-hook", "--config", _]) throw ClaudeRootStopHook.Invalid();
                var hook = await ClaudeRootStopHookLaunch.OpenAsync(args[2], ct);
                var result = stopClient is null ? await hook.HandleAsync(input, ct) : await hook.HandleAsync(input, stopClient, ct);
                ct.ThrowIfCancellationRequested();
                await (output ?? Console.Out).WriteLineAsync(result); return 0;
            }
            catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
            { await error.WriteLineAsync("claude_root_stop_unconfirmed"); return 1; }
        }
        try
        {
            var capture = args is ["claude-subagent-hook", "--config", _];
            var retry = args is ["claude-subagent-retry", "--config", _, "--invocation", _];
            if (!capture && !retry) throw ClaudeSubagentHook.Invalid();
            var observer = await ClaudeSubagentHookLaunch.OpenAsync(args[2], ct);
            var id = capture ? (await observer.CaptureAsync(input, ct)).InvocationId : args[4];
            await observer.SubmitAsync(id, ct);
            return 0; // No JSON output: this observer never injects context or a hook decision.
        }
        catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
        {
            await error.WriteLineAsync("claude_subagent_observation_unconfirmed"); return 1;
        }
    }
}
