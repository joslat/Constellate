using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

public sealed class ClaudePresentationTests
{
    [AvaloniaFact]
    public async Task ClaudeReadyScopeShowsItsActualHarnessWithoutOfferingCopilotAllowance()
    {
        using var paths = new LiveWorkspaceTests.Paths();
        await using var owner = await LiveWorkspaceSession.OpenAsync(paths.Options with
            { Harness = HarnessId.ClaudeCode, ClaudeExecutablePath = paths.Options.DotnetPath }, action => Dispatcher.UIThread.Post(action), TestContext.Current.CancellationToken);
        var window = App.CreateLiveWindow(owner); window.Show(); Dispatcher.UIThread.RunJobs();
        try
        {
            Assert.False(Assert.Single(window.GetLogicalDescendants().OfType<Button>(), button => button.Name == "AllowanceChip").IsVisible);
            Assert.Contains(window.GetLogicalDescendants().OfType<TextBlock>(), label => label.Text?.Contains("CC  Claude Code", StringComparison.Ordinal) == true);
            Assert.DoesNotContain(window.GetLogicalDescendants().OfType<Button>(), button => button.Name == "RefreshAllowanceButton");
            Capture(window, "claude-ready-headless.png");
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
    public void LateReportedStartTimeCannotReassignTheFirstObservedIdentityHue()
    {
        var scene = new ReplayScene("claude-presentation-test"); var now = DateTimeOffset.UtcNow;
        scene.Sessions.Add("first", new("first", null, HarnessId.ClaudeCode, now));
        scene.Sessions.Add("late", new("late", null, HarnessId.Copilot, now.AddHours(-1)));
        Assert.Equal(((ISolidColorBrush)Night.Copilot).Color, ((ISolidColorBrush)HarnessPresentation.Brush(HarnessId.ClaudeCode, scene)).Color);
        Assert.NotEqual(((ISolidColorBrush)Night.Copilot).Color, ((ISolidColorBrush)HarnessPresentation.Brush(HarnessId.Copilot, scene)).Color);
    }

    private static void Capture(Window window, string name)
    {
        using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame);
        var directory = Path.Combine(AppContext.BaseDirectory, "Rendered"); Directory.CreateDirectory(directory);
        frame.Save(Path.Combine(directory, name), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }
}
