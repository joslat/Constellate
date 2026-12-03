using System.Diagnostics;
using System.Text.Json;
using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Xunit;

namespace Constellate.App.Tests;

[CollectionDefinition("Live launch ownership", DisableParallelization = true)]
public sealed class LiveLaunchCollection;

[Collection("Live launch ownership")]
public sealed class LiveLaunchTests
{
    [Theory]
    [InlineData("uncertain")]
    [InlineData("shutdown")]
    [InlineData("receipts")]
    public void DesktopReturnedDisposeCannotHideUncertainOwnedCloseFacts(string unconfirmed)
    {
        using var paths = new LiveWorkspaceTests.Paths(); using var errors = new StringWriter();
        LiveWorkspaceTests.ControlledCoding? coding = null;
        var exit = Program.RunLiveDesktop(paths.Options, errors,
            inputs => coding = new(inputs)
            { UncertainClose = unconfirmed == "uncertain", MissingShutdown = unconfirmed == "shutdown", MissingCloseReceipts = unconfirmed == "receipts" },
            (_, _) => 0, action => action(), TestContext.Current.CancellationToken);
        Assert.Equal(1, exit);
        Assert.Equal(1, coding!.Closes);
        Assert.Equal(4, coding.CloseReceipts.Count);
        Assert.DoesNotContain(paths.Root, errors.ToString());
    }

    [Fact]
    public void DesktopStartupCancellationDrainsTheOriginalOwnerBeforeReturningWithoutUi()
    {
        using var paths = new LiveWorkspaceTests.Paths(); using var errors = new StringWriter();
        using var cancellation = new CancellationTokenSource();
        LiveWorkspaceTests.ControlledCoding? coding = null;
        var desktopStarted = false;
        var exit = Program.RunLiveDesktop(paths.Options, errors,
            inputs => coding = new(inputs) { CancelAfterPrepare = cancellation },
            (_, _) => { desktopStarted = true; return 0; }, action => action(), cancellation.Token);
        Assert.Equal(130, exit);
        Assert.False(desktopStarted);
        Assert.Equal(1, coding!.Closes);
        Assert.Equal(4, coding.CloseReceipts.Count);
    }

    [Fact]
    public void DesktopStartupCancellationWithUnconfirmedCleanupReturnsFailure()
    {
        using var paths = new LiveWorkspaceTests.Paths(); using var errors = new StringWriter();
        using var cancellation = new CancellationTokenSource();
        LiveWorkspaceTests.ControlledCoding? coding = null;
        var ready = false;
        var exit = Program.RunLiveDesktop(paths.Options, errors,
            inputs => coding = new(inputs) { CancelAfterPrepare = cancellation, FailClose = true },
            (_, _) => { ready = true; return 0; }, action => action(), cancellation.Token);
        Assert.Equal(1, exit);
        Assert.False(ready);
        Assert.Equal(1, coding!.Closes);
        Assert.Contains("cleanup was not fully confirmed", errors.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void DesktopCancellationDuringWholeOwnerCloseStillWaitsForItsOriginalReceipts()
    {
        using var paths = new LiveWorkspaceTests.Paths(); using var errors = new StringWriter();
        using var cancellation = new CancellationTokenSource();
        LiveWorkspaceTests.ControlledCoding? coding = null;
        var exit = Program.RunLiveDesktop(paths.Options, errors,
            inputs => coding = new(inputs) { BeforeClose = cancellation.Cancel },
            (_, token) => { Assert.Equal(cancellation.Token, token); return 0; }, action => action(), cancellation.Token);
        Assert.Equal(130, exit);
        Assert.Equal(1, coding!.Closes);
        Assert.Equal(4, coding.CloseReceipts.Count);
    }

    [Fact]
    public void DefaultReplayAndExplicitLiveModesKeepTheirOwnOptions()
    {
        Assert.Equal(AppLaunchMode.Replay, AppLaunchOptions.Parse([]).Mode);
        Assert.Equal(AppLaunchMode.VerifyReplay, AppLaunchOptions.Parse(["--verify-replay"]).Mode);
        using var paths = new LiveWorkspaceTests.Paths();
        foreach (var (flag, mode) in new[] { ("--live", AppLaunchMode.Live), ("--verify-live-startup", AppLaunchMode.VerifyLiveStartup) })
        {
            var launch = AppLaunchOptions.Parse([flag, "--dotnet", paths.Options.DotnetPath, "--live-root", paths.Root]);
            Assert.Equal(mode, launch.Mode);
            Assert.Equal(paths.Options.DotnetPath, launch.Live!.DotnetPath);
            Assert.Equal(paths.Root, launch.Live.RunRoot);
            Assert.Null(launch.Replay);
        }
    }

    [Theory]
    [InlineData("--live", "--verify-replay")]
    [InlineData("--live", "--verify-live-startup")]
    [InlineData("--verify-live-startup", "--verify-replay")]
    [InlineData("--live", "--events", "story.jsonl")]
    [InlineData("--live", "--moment", "Passing")]
    [InlineData("--live", "--replay-root", "elsewhere")]
    [InlineData("--verify-live-startup", "--words", "not accepted")]
    [InlineData("--verify-live-startup", "--model", "not accepted")]
    [InlineData("--live", "--live")]
    [InlineData("--live", "--dotnet", "relative-dotnet")]
    [InlineData("--dotnet", "relative-dotnet")]
    public void InvalidSelectionIsRejectedBeforeResourceStartup(params string[] args)
        => Assert.Throws<ArgumentException>(() => AppLaunchOptions.Parse(args));

    [Fact]
    public async Task HeadlessVerificationUsesObservedStartupAndCloseFactsWithoutUiOrPrivateValues()
    {
        using var paths = new LiveWorkspaceTests.Paths();
        var appBefore = Application.Current;
        LiveWorkspaceTests.ControlledCoding? coding = null;
        using var output = new StringWriter(); using var errors = new StringWriter();
        var exit = await LiveStartupVerification.RunAsync(paths.Options, output, errors,
            inputs => coding = new(inputs), TestContext.Current.CancellationToken);
        Assert.Equal(0, exit);
        Assert.Equal("", errors.ToString());
        Assert.Same(appBefore, Application.Current);
        Assert.Equal(1, coding!.Closes);
        Assert.Equal(4, coding.CloseReceipts.Count);
        using var report = JsonDocument.Parse(output.ToString());
        var root = report.RootElement;
        Assert.True(root.GetProperty("Startup").GetProperty("Ready").GetBoolean());
        Assert.True(root.GetProperty("Closed").GetProperty("DisposalReturned").GetBoolean());
        Assert.True(root.GetProperty("Closed").GetProperty("Coding").GetProperty("ShutdownReturned").GetBoolean());
        Assert.True(root.GetProperty("Closed").GetProperty("Recording").GetProperty("ReceiptsConfirmed").GetBoolean());
        Assert.Equal("not reported", root.GetProperty("Closed").GetProperty("Recording").GetProperty("NativeTailCompleteness").GetString());
        Assert.False(root.GetProperty("UiInitialized").GetBoolean());
        Assert.False(root.GetProperty("ModelExecuted").GetBoolean());
        Assert.DoesNotContain(paths.Root, output.ToString());
        Assert.DoesNotContain(coding.Inputs.Workspace, output.ToString());
        Assert.All(coding.Inputs.Scopes.Values, scope =>
        {
            Assert.DoesNotContain(scope.Secret, output.ToString());
            Assert.DoesNotContain(scope.Session, output.ToString());
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HeadlessCancellationAndCleanupFailureAreDistinctAndNeverPrintProviderExceptions(bool failClose)
    {
        using var paths = new LiveWorkspaceTests.Paths(); using var cancellation = new CancellationTokenSource();
        LiveWorkspaceTests.ControlledCoding? coding = null;
        using var output = new StringWriter(); using var errors = new StringWriter();
        var exit = await LiveStartupVerification.RunAsync(paths.Options, output, errors,
            inputs => coding = new(inputs) { FailClose = failClose, CancelAfterPrepare = failClose ? null : cancellation }, cancellation.Token);
        Assert.Equal(failClose ? 1 : 130, exit);
        Assert.Equal(1, coding!.Closes);
        using var report = JsonDocument.Parse(output.ToString());
        Assert.Equal(failClose ? "cleanup-unconfirmed" : "cancelled", report.RootElement.GetProperty("Outcome").GetString());
        Assert.DoesNotContain("Controlled", output.ToString() + errors);
        Assert.DoesNotContain(paths.Root, output.ToString() + errors);
    }

    [Fact]
    public async Task SuccessfulDisposalReturnCannotHideUncertainOwnedCloseFacts()
    {
        using var paths = new LiveWorkspaceTests.Paths();
        using var output = new StringWriter(); using var errors = new StringWriter();
        var exit = await LiveStartupVerification.RunAsync(paths.Options, output, errors,
            inputs => new LiveWorkspaceTests.ControlledCoding(inputs) { UncertainClose = true }, TestContext.Current.CancellationToken);
        Assert.Equal(1, exit);
        using var report = JsonDocument.Parse(output.ToString());
        Assert.Equal("cleanup-unconfirmed", report.RootElement.GetProperty("Outcome").GetString());
        Assert.True(report.RootElement.GetProperty("Closed").GetProperty("DisposalReturned").GetBoolean());
        Assert.True(report.RootElement.GetProperty("Closed").GetProperty("Coding").GetProperty("WasUncertain").GetBoolean());
    }

    [Theory]
    [InlineData("conflicting-flags")]
    [InlineData("missing-key")]
    [InlineData("malformed-key")]
    [InlineData("malformed-model")]
    public async Task ActualHeadlessEntryRejectsInvalidOptionsWithoutStartingAnOwner(string fault)
    {
        using var paths = new LiveWorkspaceTests.Paths();
        var start = new ProcessStartInfo(paths.Options.DotnetPath)
        { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        var model = fault == "malformed-model" ? "invalid-" + BitdeerAppRouteTests.FixtureCredential : BitdeerAppRouteTests.Model;
        string[] args = fault == "conflicting-flags" ? ["--events", "unused"] :
            ["--dotnet", paths.Options.DotnetPath, "--live-root", paths.Root, "--harness", "claude-code",
             "--claude-executable", paths.Options.DotnetPath, "--claude-bitdeer-model", model, "--claude-bitdeer-client-limits"];
        start.Environment.Remove("BITDEER_API_KEY");
        if (fault == "malformed-key") start.Environment["BITDEER_API_KEY"] = BitdeerAppRouteTests.FixtureCredential + " invalid";
        if (fault == "malformed-model") start.Environment["BITDEER_API_KEY"] = BitdeerAppRouteTests.FixtureCredential;
        foreach (var value in new[] { typeof(Program).Assembly.Location, "--verify-live-startup" }.Concat(args)) start.ArgumentList.Add(value);
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
        var error = process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
        try { await process.WaitForExitAsync(TestContext.Current.CancellationToken).WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken); }
        finally { if (!process.HasExited) { process.Kill(entireProcessTree: true); await process.WaitForExitAsync(TestContext.Current.CancellationToken); } }
        Assert.Equal(1, process.ExitCode);
        Assert.Equal("", await output);
        var diagnostic = await error;
        Assert.Contains("Startup arguments unavailable", diagnostic);
        if (fault != "conflicting-flags") Assert.Contains("BITDEER_API_KEY", diagnostic);
        Assert.DoesNotContain("Unhandled exception", diagnostic);
        Assert.DoesNotContain(BitdeerAppRouteTests.FixtureCredential, diagnostic);
        Assert.DoesNotContain(paths.Root, diagnostic);
        Assert.Empty(Directory.EnumerateFileSystemEntries(paths.Root));
    }

    [AvaloniaFact]
    public async Task OpenedWindowCancellationPostsItsCloseAndLeavesWholeOwnerCleanupToCaller()
    {
        using var paths = new LiveWorkspaceTests.Paths(); using var cancellation = new CancellationTokenSource();
        LiveWorkspaceTests.ControlledCoding? coding = null;
        await using var owner = await LiveWorkspaceSession.OpenAsync(paths.Options,
            action => Dispatcher.UIThread.Post(action), inputs => coding = new(inputs), TestContext.Current.CancellationToken);
        var window = App.CreateLiveWindow(owner, cancellation.Token);
        window.Show(); Dispatcher.UIThread.RunJobs();
        try
        {
            cancellation.Cancel();
            Assert.True(window.IsVisible); // The signal posts work; it cannot close a window on the signal thread.
            Dispatcher.UIThread.RunJobs();
            Assert.False(window.IsVisible);
            await window.ConnectionShutdown;
            Assert.Equal(0, coding!.Closes);
            await owner.DisposeAsync();
            Assert.Equal(1, coding.Closes);
            Assert.Equal(4, coding.CloseReceipts.Count);
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task OwnerWindowStartsOnlyItsBorrowedFeedOnOpenAndClosesItBeforeWholeOwner()
    {
        using var paths = new LiveWorkspaceTests.Paths();
        LiveWorkspaceTests.ControlledCoding? coding = null;
        var dispatches = 0;
        await using var owner = await LiveWorkspaceSession.OpenAsync(paths.Options,
            action => { dispatches++; Dispatcher.UIThread.Post(action); }, inputs => coding = new(inputs), TestContext.Current.CancellationToken);
        Assert.Equal(0, dispatches);
        var window = App.CreateLiveWindow(owner);
        window.Show(); Dispatcher.UIThread.RunJobs();
        Assert.Same(owner.Controller, owner.Ledger.Controller);
        try
        {
            Assert.True(owner.Controller.IsConnected);
            Assert.False((await owner.SendAsync("No invented approval", TestContext.Current.CancellationToken)).Saved);
        }
        finally { window.Close(); await window.ConnectionShutdown; Dispatcher.UIThread.RunJobs(); }
        Assert.False(owner.Controller.FeedAvailable);
        Assert.Equal(0, coding!.Closes);
        await owner.DisposeAsync();
        Assert.Equal(1, coding.Closes);
        Assert.Equal(4, coding.CloseReceipts.Count);
    }
}
