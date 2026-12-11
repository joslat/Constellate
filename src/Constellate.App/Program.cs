using Avalonia;
using Avalonia.Threading;

namespace Constellate.App;

public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        // A Mac app opened from Finder or the Dock gets launchd's PATH, not the shell's. Merge the user's tool folders
        // (and on macOS the login shell's PATH) before anything starts a child by name. Nothing to do on Windows.
        Platform.Current.PrepareEnvironment();
        // A double-click gives no arguments: the recorded run shipped beside the app opens, with a bundle's stores.
        return RunLogged(DefaultLaunch.For(args, AppContext.BaseDirectory), AppSettings.OpenDefault());
    }

    /// <summary>
    /// One run inside its run log: the log starts before anything that can fail, and its stop line is the last thing written
    /// (docs/cross-platform/diagnostics.md). Nothing the log does changes the exit code: a file that cannot be written or closed
    /// loses its lines. <paramref name="file"/> and <paramref name="environment"/> are for tests.
    /// </summary>
    internal static int RunLogged(string[] args, AppSettings settings, RunLogFile? file = null, Func<string, string?>? environment = null)
    {
        using var log = AppRunLog.Start(settings, AppRunLog.ModeOf(args), file, environment);
        SmokeTest? smoke = null;
        var exit = 1;
        try { return exit = Run(args, settings, found => smoke = found); }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            RunLog.Error("app", "failed", "The app ended with an exception that reached Main.", error);
            throw;
        }
        finally
        {
            log.Stop(exit, exit switch { 0 => "ended normally", 130 => "cancelled", _ => "ended with a failure" });
            // The smoke folder keeps the whole run log, stop line included, beside its result (docs/cross-platform/diagnostics.md).
            smoke?.KeepRunLog();
        }
    }

    private static int Run(string[] args, AppSettings settings, Action<SmokeTest> smokeFound)
    {
        SmokeTest? smoke;
        try { smoke = SmokeTest.Parse(args, AppContext.BaseDirectory, out args); }
        catch (ArgumentException error)
        {
            Console.Error.WriteLine("Startup arguments unavailable: " + error.Message);
            RunLog.Warn("app", "arguments", "The startup arguments were not usable.", ("reason", error.Message));
            return 1;
        }
        if (smoke is not null) smokeFound(smoke);
        // Remain on the original STA thread when starting Avalonia; asynchronous preparation owns no UI.
        AppLaunchOptions launch;
        try { launch = AppLaunchOptions.Parse(args); }
        catch (Exception error) when (error is ArgumentException or NotSupportedException)
        {
            Console.Error.WriteLine("Startup arguments unavailable: " + error.Message);
            RunLog.Warn("app", "arguments", "The startup arguments were not usable.", ("reason", error.Message));
            smoke?.Fail("startup arguments: " + error.Message);
            return 1;
        }
        catch (InvalidDataException error) when (error.Message == "claude_bitdeer_route_invalid")
        {
            Console.Error.WriteLine("Startup arguments unavailable: Set a valid BITDEER_API_KEY in the launching process and check --claude-bitdeer-model.");
            return 1;
        }
        if (launch.Mode == AppLaunchMode.VerifyReplay)
            return ReplayVerification.RunAsync(args, Console.Out, Console.Error).GetAwaiter().GetResult();
        using var cancellation = new CancellationTokenSource();
        ConsoleCancelEventHandler cancel = (_, signal) =>
        {
            signal.Cancel = true;
            RunLog.Info("app", "cancel-requested", "The terminal asked the app to stop (" + signal.SpecialKey + ").");
            try { cancellation.Cancel(); } catch (AggregateException) { /* The retained operation still owns its cancellation and close. */ }
        };
        Console.CancelKeyPress += cancel;
        // SIGTERM and SIGHUP take the same path as Ctrl+C on macOS and Linux (StopSignals).
        using var stopSignals = new StopSignals(cancellation);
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
            return StartDesktop(launch, args, Console.Error, cancellation.Token, settings, smoke);
        }
        finally { Console.CancelKeyPress -= cancel; }
    }

    private static int StartDesktop(AppLaunchOptions launch, string[] args, TextWriter errors, CancellationToken ct, AppSettings settings,
        SmokeTest? smoke = null)
    {
        if (ct.IsCancellationRequested) return 130;
        // The desktop app keeps your settings on this machine (7 December); anything else uses the defaults in memory.
        AppSettings.Current = settings;
        launch = WithHome(launch);
        var chooseWorkspace = launch.Live is { WorkspacePath: null };
        using var workspaces = launch.Live is { Harness: Constellate.Contracts.HarnessId.ClaudeCode } route
            ? new DesktopWorkspaces(route, errors, ct, LiveWorkspaceSession.CreateCodingOwner) : null;
        using var opening = new DesktopOpening(launch.Mode == AppLaunchMode.Live, ct, chooseWorkspace, closeWithWindow: workspaces is not null);
        var operation = Task.Run(async () =>
        {
            try
            {
                await opening.WaitForOpenAsync().ConfigureAwait(false);
                if (launch.Live is not { } live)
                    return await RunReplayDesktopAsync(launch.Replay!, opening, errors).ConfigureAwait(false);
                if (chooseWorkspace)
                {
                    var selection = await opening.WaitForWorkspaceAsync().ConfigureAwait(false);
                    live = live with { WorkspacePath = selection.Checkout, DesktopSelection = selection };
                }
                if (workspaces is not null) return await workspaces.RunWindowAsync(opening, live).ConfigureAwait(false);
                return await RunLiveDesktopAsync(live, errors, LiveWorkspaceSession.CreateCodingOwner,
                    (owner, _) => opening.PresentAsync(() => App.CreateLiveWindow(owner)),
                    action => Dispatcher.UIThread.Post(action), opening.Cancellation, opening.CompleteLiveFailure).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (opening.Cancellation.IsCancellationRequested) { return 130; }
            finally { opening.CompletePreparation(); }
        });
        var exit = 1;
        try
        {
            exit = AppBuilder.Configure(() => new App(opening, smoke)).UsePlatformDetect().WithInterFont().LogToTrace()
                .StartWithClassicDesktopLifetime(args, Avalonia.Controls.ShutdownMode.OnLastWindowClose);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            errors.WriteLine("Desktop lifetime was not verified.");
            RunLog.Error("app", "desktop-failed", "The desktop lifetime ended with an exception.", error);
            smoke?.Fail("the desktop lifetime ended with " + error.GetType().Name + ": " + error.Message);
        }
        finally
        {
            opening.FinishDesktop(exit, errors);
            if (workspaces is not null && !workspaces.FinishDesktopAsync().GetAwaiter().GetResult()) exit = 1;
        }
        var outcome = operation.GetAwaiter().GetResult();
        return exit == 0 ? outcome : exit;
    }

    /// <summary>The interactive live desktop keeps the personal mind in the profile's home store unless --home-root names
    /// another folder. A recording, the startup verification and the headless cohort open no home store.</summary>
    internal static AppLaunchOptions WithHome(AppLaunchOptions launch, Func<string>? defaultRoot = null) =>
        launch is { Mode: AppLaunchMode.Live, Live: { HomeRoot: null } live }
            ? launch with { Live = live with { HomeRoot = (defaultRoot ?? HomeStore.DefaultRoot)() } } : launch;

    private static async Task<int> RunReplayDesktopAsync(ReplayOptions options, DesktopOpening opening, TextWriter errors)
    {
        ReplaySession? replay = null;
        var exit = 1;
        var ct = opening.Cancellation;
        try
        {
            replay = await ReplaySession.OpenAsync(options, ct).ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            var controller = replay.Controller;
            exit = await opening.PresentAsync(() =>
            {
                var window = App.CreateWindow(controller);
                // The replay's own isolated store, read only when the Inspector's "Run on the store" is clicked.
                window.AttachLedgerStore(replay.Store);
                // Separate stores derived from Git, each read only when it is first shown.
                if (options.GitHistoryStorePaths.Count > 0)
                    window.AttachBuildHistory([.. options.GitHistoryStorePaths.Select(store => new BuildStoreReader(store, options.RelateBinaryPath))]);
                return window;
            }).ConfigureAwait(false);
        }
        catch (OperationCanceledException error) when (ct.IsCancellationRequested)
        {
            exit = 130;
            if (error.Data["ReplayCleanupConfirmed"] is false)
            { errors.WriteLine("Owned replay cleanup was not fully confirmed."); exit = 1; }
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        { errors.WriteLine("Recording startup was not verified."); }
        finally
        {
            try { if (replay is not null) await replay.DisposeAsync().ConfigureAwait(false); }
            catch (Exception error) when (error is not OutOfMemoryException)
            { errors.WriteLine("Owned replay cleanup was not fully confirmed."); exit = 1; }
        }
        return ct.IsCancellationRequested && exit == 0 ? 130 : exit;
    }

    internal static void DisposeOwnedReplay(IAsyncDisposable? replay)
    {
        if (replay is null) return;
        // The dispatcher may already be stopped. Begin every nested disposal await away from its context.
        Task.Run(() => replay.DisposeAsync().AsTask()).GetAwaiter().GetResult();
    }

    internal static int RunLiveDesktop(LiveWorkspaceOptions options, TextWriter errors,
        Func<LiveCodingInputs, ILiveCodingOwner> codingFactory, Func<LiveWorkspaceSession, CancellationToken, int> desktopLifetime,
        Action<Action> dispatch, CancellationToken ct) => RunLiveDesktopAsync(options, errors, codingFactory,
            (owner, token) => Task.FromResult(desktopLifetime(owner, token)), dispatch, ct).GetAwaiter().GetResult();

    internal static async Task<int> RunLiveDesktopAsync(LiveWorkspaceOptions options, TextWriter errors,
        Func<LiveCodingInputs, ILiveCodingOwner> codingFactory, Func<LiveWorkspaceSession, CancellationToken, Task<int>> desktopLifetime,
        Action<Action> dispatch, CancellationToken ct, Action<LiveWorkspaceStartupException>? completeLiveFailure = null)
    {
        LiveWorkspaceSession? live = null;
        var exit = 1;
        var disposalReturned = false;
        try
        {
            live = await LiveWorkspaceSession.OpenAsync(options, dispatch, codingFactory, ct).ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            exit = await desktopLifetime(live, ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException error) when (ct.IsCancellationRequested)
        {
            exit = 130;
            if (error.Data["LiveCleanupConfirmed"] is false)
            { errors.WriteLine("Owned workspace cleanup was not fully confirmed."); exit = 1; }
        }
        catch (LiveWorkspaceStartupException error) when (live is null)
        {
            errors.WriteLine(error.Message);
            if (error.Failure == LiveStartupFailure.GitUnavailable) errors.WriteLine(GitCheck.WhatToDo);
            if (error.Failure == LiveStartupFailure.NotARepository) errors.WriteLine(GitCheck.NotARepository);
            if (error.Data["LiveCleanupConfirmed"] is false)
                errors.WriteLine("Owned workspace cleanup was not fully confirmed.");
            completeLiveFailure?.Invoke(error);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        { errors.WriteLine("Live workspace startup or desktop lifetime was not verified."); exit = 1; }
        finally
        {
            try { if (live is not null) { await live.DisposeAsync().ConfigureAwait(false); disposalReturned = true; } }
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

}
