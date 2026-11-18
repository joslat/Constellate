namespace Constellate.Recorder.Hooks;

internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        return await RunAsync(args, Console.OpenStandardInput(), Console.Error, cancellation.Token);
    }

    internal static async Task<int> RunAsync(string[] args, Stream input, TextWriter error, CancellationToken ct)
    {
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
