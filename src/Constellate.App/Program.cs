using Avalonia;

namespace Constellate.App;

public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        // Remain on the original STA thread when starting Avalonia; asynchronous preparation owns no UI.
        if (args.Contains("--verify-replay", StringComparer.Ordinal))
            return ReplayVerification.RunAsync(args, Console.Out, Console.Error).GetAwaiter().GetResult();
        ReplaySession? replay = null;
        string? startupError = null;
        try
        {
            try { replay = ReplaySession.OpenAsync(ReplayOptions.Parse(args)).GetAwaiter().GetResult(); }
            catch (Exception error) when (error is not OutOfMemoryException) { startupError = error.Message; }
            var exit = BuildAvaloniaApp(replay?.Controller, startupError).StartWithClassicDesktopLifetime(args);
            return startupError is null ? exit : 1;
        }
        finally { DisposeOwnedReplay(replay); }
    }

    internal static void DisposeOwnedReplay(IAsyncDisposable? replay)
    {
        if (replay is null) return;
        // The dispatcher may already be stopped. Begin every nested disposal await away from its context.
        Task.Run(() => replay.DisposeAsync().AsTask()).GetAwaiter().GetResult();
    }

    public static AppBuilder BuildAvaloniaApp(ReplayController? controller = null, string? startupError = null) =>
        AppBuilder.Configure(() => new App(controller, startupError))
        .UsePlatformDetect().WithInterFont().LogToTrace();
}
