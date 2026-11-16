namespace Constellate.Mind.Host;

internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (args is not ["bridge", "--connection", var path])
        {
            await Console.Error.WriteLineAsync("Usage: Constellate.Mind.Host bridge --connection PATH");
            return 2;
        }
        using var shutdown = new CancellationTokenSource();
        ConsoleCancelEventHandler cancel = (_, eventArgs) => { eventArgs.Cancel = true; shutdown.Cancel(); };
        Console.CancelKeyPress += cancel;
        try
        {
            await StdioBridge.RunAsync(path, shutdown.Token);
            return 0;
        }
        catch (OperationCanceledException) when (shutdown.IsCancellationRequested) { return 0; }
        catch (Exception)
        {
            await Console.Error.WriteLineAsync("bridge_start_failed");
            return 1;
        }
        finally { Console.CancelKeyPress -= cancel; }
    }
}
