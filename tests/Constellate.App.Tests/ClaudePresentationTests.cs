using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

public sealed class ClaudePresentationTests
{
    [AvaloniaFact]
    public async Task ClaudeReadyScopeOffersItsOwnUnreportedAllowanceWithoutAutomaticRead()
    {
        using var paths = new LiveWorkspaceTests.Paths();
        var accountReads = 0;
        await using var owner = await LiveWorkspaceSession.OpenAsync(paths.Options with
            { Harness = HarnessId.ClaudeCode, ClaudeExecutablePath = paths.Options.DotnetPath }, action => Dispatcher.UIThread.Post(action),
            LiveWorkspaceSession.CreateCodingOwner, TestContext.Current.CancellationToken,
            accountAllowanceReader: (_, _, _) => { accountReads++; return Task.FromResult(new AllowanceReport(new(DateTimeOffset.UtcNow, [], Available: false))); });
        var window = App.CreateLiveWindow(owner); window.Show(); Dispatcher.UIThread.RunJobs();
        try
        {
            var chip = Assert.Single(window.GetLogicalDescendants().OfType<Button>(), button => button.Name == "AllowanceChip");
            Assert.True(chip.IsVisible); Assert.Equal(HarnessId.ClaudeCode, owner.Harness); Assert.Equal(0, accountReads);
            Assert.Contains(chip.GetLogicalDescendants().OfType<TextBlock>(), label => label.Text?.Contains("CC · not reported", StringComparison.Ordinal) == true);
            Assert.DoesNotContain(chip.GetLogicalDescendants().OfType<TextBlock>(), label => label.Text?.StartsWith("CP", StringComparison.Ordinal) == true);
            Assert.DoesNotContain(window.GetLogicalDescendants().OfType<Button>(), button => button.Name == "RefreshAllowanceButton");
            Capture(window, "claude-ready-headless.png");
            var review = Assert.Single(window.GetLogicalDescendants().OfType<Button>(), button => button.Name == "ReviewHandover");
            review.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); await window.ActionCompletion; Dispatcher.UIThread.RunJobs();
            var source = Assert.Single(window.GetLogicalDescendants().OfType<ComboBox>(), box => box.Name == "HandoverSource");
            Assert.Empty(source.Items); Assert.False(source.IsEnabled);
            Assert.False(Assert.Single(window.GetLogicalDescendants().OfType<Button>(), button => button.Name == "StartHandover").IsEnabled);
            Assert.Equal(0, accountReads);
        }
        finally { window.Close(); Dispatcher.UIThread.RunJobs(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public void ClaudeAuthoredPreviewKeepsFrameAndUsesActualHarnessIdentityInBothViews()
    {
        var document = ReplayDocument.FromAuthoredEvents(ReplayTests.Story().Events.Select(value => value with { Harness = HarnessId.ClaudeCode }));
        var controller = new ReplayController(document); controller.ShowMoment(StoryMoment.Passing);
        Assert.All(controller.Scene.Sessions.Values, session => Assert.Equal(HarnessId.ClaudeCode, session.Harness));
        Assert.Equal("CC", HarnessPresentation.Monogram(HarnessId.ClaudeCode));
        Assert.Equal("CP", HarnessPresentation.Monogram(HarnessId.Copilot)); Assert.Equal("CX", HarnessPresentation.Monogram(HarnessId.Codex));
        var window = App.CreateWindow(controller); window.Show(); Dispatcher.UIThread.RunJobs();
        try
        {
            Capture(window, "claude-authored-canvas-preview.png");
            controller.SetView(ReplayView.Timeline); Dispatcher.UIThread.RunJobs();
            Capture(window, "claude-authored-timeline-preview.png");
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void EachHarnessHasOneHueInTheHeaderTheCanvasAndTheAllowanceAndNoneIsAmber()
    {
        // The hue comes from one fixed table, not from which harness appeared first.
        HarnessId[] harnesses = [HarnessId.Copilot, HarnessId.ClaudeCode, HarnessId.Codex];
        var hues = harnesses.Select(harness => ((ISolidColorBrush)HarnessPresentation.Brush(harness)).Color).ToArray();
        Assert.Equal(3, hues.Distinct().Count());
        Assert.DoesNotContain(((ISolidColorBrush)Night.Amber).Color, hues);
        Assert.Equal(((ISolidColorBrush)Night.Copilot).Color, hues[0]);
        var window = App.CreateWindow(new ReplayController(ReplayTests.Story())); window.Show(); Dispatcher.UIThread.RunJobs();
        try
        {
            var header = Assert.Single(window.GetLogicalDescendants().OfType<Border>(), border => border.Name == "SharedMemoryHeader");
            foreach (var (harness, hue) in harnesses.Zip(hues))
            {
                var mark = Assert.Single(header.GetLogicalDescendants().OfType<Border>(), border => Equals(ToolTip.GetTip(border), HarnessPresentation.Name(harness)));
                Assert.Equal(hue, ((ISolidColorBrush)mark.BorderBrush!).Color);
            }
        }
        finally { window.Close(); }
    }

    private static void Capture(Window window, string name)
    {
        using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame);
        var directory = Path.Combine(AppContext.BaseDirectory, "Rendered"); Directory.CreateDirectory(directory);
        frame.Save(Path.Combine(directory, name), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }
}
