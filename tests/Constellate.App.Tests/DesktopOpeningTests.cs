using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Xunit;

namespace Constellate.App.Tests;

public sealed class DesktopOpeningTests
{
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OpeningWindowRetiresOnlyAfterThePreparedWindowIsShown(bool lifetimeFailed)
    {
        var ct = TestContext.Current.CancellationToken;
        using var opening = new DesktopOpening(live: true, ct);
        var shellClosed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Window? adopted = null;
        var shell = opening.CreateWindow(window => adopted = window);
        shell.Closed += (_, _) => shellClosed.TrySetResult();
        try
        {
            shell.Show();
            await opening.WaitForOpenAsync().WaitAsync(ct);
            Assert.True(shell.IsVisible);
            Assert.Equal("Opening workspace…", Status(shell));
            Assert.Null(adopted);

            var ownerWait = opening.PresentAsync(() => App.CreateWindow(new ReplayController(ReplayTests.Story())));
            await shellClosed.Task.WaitAsync(TimeSpan.FromSeconds(5), ct);
            var window = Assert.IsType<MainWindow>(adopted);
            Assert.True(window.IsVisible);
            Assert.False(opening.Cancellation.IsCancellationRequested);
            Assert.False(ownerWait.IsCompleted);
            if (!lifetimeFailed) window.Close();
            var expected = lifetimeFailed ? 1 : 0;
            opening.FinishDesktop(expected, TextWriter.Null);
            Assert.False(window.IsVisible);
            Assert.Equal(expected, await ownerWait.WaitAsync(ct));
            Assert.False(opening.Cancellation.IsCancellationRequested);
        }
        finally
        {
            if (adopted?.IsVisible == true) adopted.Close();
            if (shell.IsVisible) shell.Close();
            opening.FinishDesktop(1, TextWriter.Null);
        }
    }

    [AvaloniaFact]
    public async Task CancelBeforeReadinessDiscardsTheLateWindowWithoutDroppingTheWorker()
    {
        var ct = TestContext.Current.CancellationToken;
        using var opening = new DesktopOpening(live: false, ct);
        var created = false;
        var adopted = false;
        var shell = opening.CreateWindow(_ => adopted = true);
        shell.Show();
        await opening.WaitForOpenAsync().WaitAsync(ct);
        Assert.Equal("Loading recording…", Status(shell));
        var cancel = shell.GetLogicalDescendants().OfType<Button>().Single();
        Assert.True(cancel.IsFocused);
        shell.KeyPress(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
        shell.KeyRelease(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
        Assert.False(shell.IsVisible);
        Assert.True(opening.Cancellation.IsCancellationRequested);

        var lateWorker = opening.PresentAsync(() =>
        {
            created = true;
            return App.CreateWindow(new ReplayController(ReplayTests.Story()));
        });
        Dispatcher.UIThread.RunJobs();
        Assert.False(created);
        Assert.False(adopted);
        Assert.False(lateWorker.IsCompleted);
        opening.FinishDesktop(0, TextWriter.Null);
        Assert.Equal(0, await lateWorker.WaitAsync(ct));
    }

    [AvaloniaFact]
    public async Task UnavailableRecordingKeepsTheSafeOpeningWindowForTheUser()
    {
        using var opening = new DesktopOpening(live: false, TestContext.Current.CancellationToken);
        var shell = opening.CreateWindow(_ => throw new InvalidOperationException("An unavailable recording has no dashboard."));
        var unavailable = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var status = shell.GetLogicalDescendants().OfType<TextBlock>().Single(block => block.Name == "OpeningStatus");
        status.PropertyChanged += (_, changed) =>
        {
            if (changed.Property == TextBlock.TextProperty && status.Text == "Recording unavailable") unavailable.TrySetResult();
        };
        shell.Show();
        try
        {
            await opening.WaitForOpenAsync();
            opening.CompletePreparation();
            await unavailable.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            Assert.True(shell.IsVisible);
            Assert.Equal("Recording unavailable", Status(shell));
            Assert.Equal("Close", shell.GetLogicalDescendants().OfType<Button>().Single().Content);
        }
        finally { shell.Close(); opening.FinishDesktop(0, TextWriter.Null); }
        Assert.False(opening.Cancellation.IsCancellationRequested);
    }

    [Fact]
    public async Task FailedDesktopInitializationReleasesTheUnopenedStartGate()
    {
        using var opening = new DesktopOpening(live: false, TestContext.Current.CancellationToken);
        var worker = opening.WaitForOpenAsync();
        opening.FinishDesktop(1, TextWriter.Null);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => worker.WaitAsync(TestContext.Current.CancellationToken));
    }

    private static string? Status(Window shell) => shell.GetLogicalDescendants().OfType<TextBlock>()
        .Single(block => block.Name == "OpeningStatus").Text;
}
