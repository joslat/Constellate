using Avalonia;
using Avalonia.Threading;

namespace Constellate.App;

public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        // Remain on the original STA thread when starting Avalonia; asynchronous preparation owns no UI.
        AppLaunchOptions launch;
        try { launch = AppLaunchOptions.Parse(args); }
        catch (Exception error) when (error is ArgumentException or NotSupportedException)
        {
            Console.Error.WriteLine("Startup arguments unavailable: " + error.Message);
            return 1;
        }
        if (launch.Mode == AppLaunchMode.VerifyReplay)
            return ReplayVerification.RunAsync(args, Console.Out, Console.Error).GetAwaiter().GetResult();
        if (launch.Mode is AppLaunchMode.Live or AppLaunchMode.VerifyLiveStartup or AppLaunchMode.RunLiveCohort)
        {
            using var cancellation = new CancellationTokenSource();
            ConsoleCancelEventHandler cancel = (_, signal) =>
            {
                signal.Cancel = true;
                try { cancellation.Cancel(); } catch (AggregateException) { /* The retained operation still owns its cancellation and close. */ }
            };
            Console.CancelKeyPress += cancel;
            try
            {
                if (launch.Mode == AppLaunchMode.RunLiveCohort)
                {
                    try { return LiveCohortRun.RunAsync(launch.Live!, launch.AllowActualModel, Console.Out, cancellation.Token).GetAwaiter().GetResult(); }
                    catch (Exception error) when (error is not OutOfMemoryException)
                    { Console.Error.WriteLine("The headless cohort launch was not confirmed."); return 1; }
                }
                if (launch.Mode == AppLaunchMode.VerifyLiveStartup)
                    return LiveStartupVerification.RunAsync(launch.Live!, Console.Out, Console.Error, cancellation.Token).GetAwaiter().GetResult();
                return RunLiveDesktop(launch.Live!, Console.Error, LiveWorkspaceSession.CreateCodingOwner,
                    (owner, token) => BuildLiveAvaloniaApp(owner, token).StartWithClassicDesktopLifetime(args),
                    action => Dispatcher.UIThread.Post(action), cancellation.Token);
            }
            finally { Console.CancelKeyPress -= cancel; }
        }
        ReplaySession? replay = null;
        string? startupError = null;
        var exit = 1;
        try
        {
            try
            {
                replay = ReplaySession.OpenAsync(launch.Replay!).GetAwaiter().GetResult();
            }
            catch (Exception error) when (error is not OutOfMemoryException)
            { startupError = error.Message; }
            var builder = BuildAvaloniaApp(replay?.Controller, startupError);
            exit = builder.StartWithClassicDesktopLifetime(args);
            if (startupError is not null) exit = 1;
        }
        finally
        {
            try { DisposeOwnedReplay(replay); }
            catch (Exception error) when (error is not OutOfMemoryException)
            { Console.Error.WriteLine("Owned workspace cleanup was not fully confirmed."); exit = 1; }
        }
        return exit;
    }

    internal static void DisposeOwnedReplay(IAsyncDisposable? replay)
    {
        if (replay is null) return;
        // The dispatcher may already be stopped. Begin every nested disposal await away from its context.
        Task.Run(() => replay.DisposeAsync().AsTask()).GetAwaiter().GetResult();
    }

    internal static int RunLiveDesktop(LiveWorkspaceOptions options, TextWriter errors,
        Func<LiveCodingInputs, ILiveCodingOwner> codingFactory, Func<LiveWorkspaceSession, CancellationToken, int> desktopLifetime,
        Action<Action> dispatch, CancellationToken ct)
    {
        LiveWorkspaceSession? live = null;
        var exit = 1;
        var disposalReturned = false;
        try
        {
            live = LiveWorkspaceSession.OpenAsync(options, dispatch, codingFactory, ct).GetAwaiter().GetResult();
            ct.ThrowIfCancellationRequested();
            exit = desktopLifetime(live, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { exit = 130; }
        catch (Exception error) when (error is not OutOfMemoryException)
        { errors.WriteLine("Live workspace startup or desktop lifetime was not verified."); exit = 1; }
        finally
        {
            try { DisposeOwnedReplay(live); disposalReturned = live is not null; }
            catch (Exception error) when (error is not OutOfMemoryException)
            { exit = 1; }
        }
        if (live is not null && !live.Status.CloseConfirmed(disposalReturned))
        { errors.WriteLine("Owned workspace cleanup was not fully confirmed."); exit = 1; }
        else if (ct.IsCancellationRequested && exit == 0) exit = 130;
        return exit;
    }

    public static AppBuilder BuildAvaloniaApp(ReplayController? controller = null, string? startupError = null) =>
        AppBuilder.Configure(() => new App(controller, startupError))
        .UsePlatformDetect().WithInterFont().LogToTrace();

    private static AppBuilder BuildLiveAvaloniaApp(LiveWorkspaceSession live, CancellationToken ct) =>
        AppBuilder.Configure(() => new App(live, ct)).UsePlatformDetect().WithInterFont().LogToTrace();
}
