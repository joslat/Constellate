using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;

namespace Constellate.App.Tests;

// Controlled headless engineering only: no native usability acceptance or model activity.
public sealed class DetailLevelPresentationTests
{
    [AvaloniaTheory]
    [InlineData(ReplayView.Workspace, "ReducedMotion")]
    [InlineData(ReplayView.Timeline, "ReplacedDeliveriesFilter")]
    [InlineData(ReplayView.Memory, "ShowReplacedRevisions")]
    public void CheckboxTextClearsTheInsetFocusOutline(ReplayView view, string name)
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.ShowMoment(StoryMoment.Passing);
        var window = App.CreateWindow(controller);
        window.Width = 1100;
        window.Height = 760;
        window.Show();
        try
        {
            controller.SetView(view);
            Settle();
            var checkbox = Find<CheckBox>(window, name);
            Assert.True(checkbox.Focus(NavigationMethod.Tab));
            Settle();
            var content = Assert.Single(checkbox.GetVisualDescendants().OfType<ContentPresenter>(), presenter => presenter.Name == "PART_ContentPresenter");
            var textRight = content.TranslatePoint(new Point(content.Bounds.Width, 0), checkbox)!.Value.X;
            Assert.True(checkbox.Bounds.Width - textRight >= 5, "The caption must leave room for the four-unit inset outline and a gap.");
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ProposalInspectorIdentifiesReceiptsForTheRuleInEffect()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.ShowMoment(StoryMoment.Waiting);
        var proposal = Assert.Single(controller.Scene.PendingProposals);
        var current = controller.Scene.Heads[proposal.Key];
        Assert.NotEqual(proposal.Id, current);
        var window = App.CreateWindow(controller);
        window.Show();
        try
        {
            controller.Select(proposal.Id, InspectorTab.Inspector);
            Settle();
            Assert.Contains(Labels(window), label => label.IsEffectivelyVisible && label.Text == "RECEIPTS FOR THE RULE IN EFFECT");
            Assert.DoesNotContain(Labels(window), label => label.IsEffectivelyVisible && label.Text == "GIVEN THE CURRENT REVISION");
            Assert.Equal(current, controller.Scene.Heads[proposal.Key]);
            Assert.False(controller.CanCompose);

            controller.Select(current, InspectorTab.Inspector);
            Settle();
            Assert.Contains(Labels(window), label => label.IsEffectivelyVisible && label.Text == "GIVEN THE CURRENT REVISION");
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void EssentialDefaultsAndFullRetainsCoreIdentitiesWithoutChangingWordsOrAuthority()
    {
        var controller = new ReplayController(ReplayTests.Story()); controller.ShowMoment(StoryMoment.Passing);
        var document = controller.Document; var window = App.CreateWindow(controller); window.Show(); ShowConnections(window); Settle();
        try
        {
            Assert.True(Find<ToggleButton>(window, "EssentialDetail").IsChecked);
            AssertReadable(window, Find<ToggleButton>(window, "EssentialDetail"));
            foreach (var id in new[] { "checkpoint-r2", "r2-17-before", "chat-4", "ImportBatch.cs@2", "ctx-import-02", "turn-10-47" })
            {
                if (id == "turn-10-47") controller.SelectWords(id); else controller.Select(id);
                Settle(); Click(window, "EssentialDetail");
                var technical = window.GetLogicalDescendants().OfType<Control>().Where(row => row.Classes.Contains("full-detail")).ToArray();
                Assert.NotEmpty(technical); Assert.All(technical, row => Assert.False(row.IsVisible));
                Assert.Contains(technical.OfType<TextBlock>(), row => row.Text?.Contains(id, StringComparison.Ordinal) == true);
                var inspector = Assert.IsType<StackPanel>(technical[0].Parent);
                Assert.DoesNotContain(inspector.GetLogicalDescendants().OfType<TextBlock>(), row => row.IsEffectivelyVisible && row.Text?.Contains(id, StringComparison.Ordinal) == true);
                var input = Find<TextBox>(window, "ComposerInput"); var disabled = !input.IsEnabled;
                var warnings = inspector.GetLogicalDescendants().OfType<TextBlock>()
                    .Where(row => row.IsEffectivelyVisible && row.Text?.Contains("not reported", StringComparison.Ordinal) == true).ToArray();
                Click(window, "FullDetail");
                Assert.All(technical, row => Assert.True(row.IsVisible));
                Assert.Same(input, Find<TextBox>(window, "ComposerInput")); Assert.Equal(disabled, !input.IsEnabled);
                Assert.False(Find<Button>(window, "SendButton").IsEnabled); Assert.False(controller.CanCompose);
                Assert.All(warnings, warning => Assert.True(warning.IsEffectivelyVisible));
                Assert.Equal(id, controller.Selection); Assert.Same(document, controller.Document);
            }
            controller.Select("ImportBatch.cs@2"); Settle(); controller.Select("checkpoint-r2"); Settle(); Click(window, "EssentialDetail");
            var words = controller.Scene.Rules["checkpoint-r2"].Text;
            var lead = Find<Border>(window, "SelectedEvidenceFirst"); var selectedInspector = Assert.IsType<StackPanel>(lead.Parent);
            Assert.Single(selectedInspector.GetLogicalDescendants().OfType<TextBlock>(), row => row.IsEffectivelyVisible && row.Text == words);
            Assert.False(Find<TextBlock>(window, "RuleBasisCaption").IsEffectivelyVisible);
            Assert.False(Find<TextBlock>(window, "RuleTimeCaption").IsEffectivelyVisible);
            Assert.Contains(lead.GetLogicalDescendants().OfType<TextBlock>(), row => row.IsEffectivelyVisible && row.Text?.StartsWith("Said by you", StringComparison.Ordinal) == true);
            Assert.Contains(Labels(window), row => row.IsEffectivelyVisible && row.Text?.StartsWith("RECEIVED AN EARLIER REVISION", StringComparison.Ordinal) == true);
            Capture(window, "native-fix-rule-essential-headless.png"); Click(window, "FullDetail");
            Assert.True(Find<TextBlock>(window, "RuleBasisCaption").IsEffectivelyVisible); Assert.True(Find<TextBlock>(window, "RuleTimeCaption").IsEffectivelyVisible);
            Assert.Contains(Labels(window), row => row.IsEffectivelyVisible && row.Text == words);
            Capture(window, "native-fix-rule-full-headless.png");
            Click(window, "EssentialDetail"); controller.Select(null); Settle();
            Assert.False(lead.IsVisible); Assert.Contains(Labels(window), row => row.IsEffectivelyVisible && row.Text == "Select a rule, session, file or check.");
            controller.Select("checkpoint-r2"); Settle(); Assert.Single(selectedInspector.GetLogicalDescendants().OfType<TextBlock>(), row => row.IsEffectivelyVisible && row.Text == words);
            controller.Select("r2-17-before"); Settle();
            Assert.Contains(Labels(window), row => row.IsEffectivelyVisible && row.Text == controller.Scene.Words["turn-10-47"].Text);
            Assert.Contains(Labels(window), row => row.IsEffectivelyVisible && row.Text == "Check → file → session → delivery → rule → your sentence. Five hops.");
            var limits = Assert.Single(window.GetLogicalDescendants().OfType<Expander>(), item => item.Name == "ResultPathLimits");
            Assert.Equal("What this does not prove", limits.Header); Assert.False(limits.IsExpanded);
            limits.IsExpanded = true; Settle();
            Assert.Contains(Labels(window), row => row.IsEffectivelyVisible && row.Text == "One unique recorded path connects this result to the sentence. Associations and issuance do not prove model causality.");
            Capture(window, "native-fix-essential-controlled-preview.png");
            Click(window, "FullDetail"); AssertReadable(window, Find<ToggleButton>(window, "FullDetail"));
            Capture(window, "native-fix-full-controlled-preview.png"); Click(window, "EssentialDetail");
            controller.SetView(ReplayView.Timeline); controller.SetView(ReplayView.Workspace); Settle();
            Assert.True(Find<ToggleButton>(window, "EssentialDetail").IsChecked);
            Assert.Equal(6, Find<TextBox>(window, "ComposerInput").MaxLines);
            Assert.Equal(21, document.Events.Count);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void RoleAndFileLabelsKeepExactIdentityTooltipsAndOriginalHitGeometry()
    {
        var controller = new ReplayController(ReplayTests.Story()); controller.ShowMoment(StoryMoment.Passing);
        var window = App.CreateWindow(controller); window.Height = 1200; window.Show(); ShowConnections(window); Settle();
        try
        {
            var canvas = Find<WorkspaceCanvas>(window, "WorkspaceCanvas");
            var positions = canvas.VisibleNodeIds.Distinct().ToDictionary(id => id, id => canvas.PositionOf(id));
            Assert.Equal(controller.Scene.Sessions["chat-4"].Role, canvas.NodeLabel("chat-4"));
            Assert.Equal("ImportBatch.cs", canvas.NodeLabel("ImportBatch.cs@2"));
            Assert.StartsWith("Select to see the evidence for this agent session, ", canvas.NodeIdentity("chat-4"), StringComparison.Ordinal);
            Assert.DoesNotContain("chat-4", canvas.NodeIdentity("chat-4"), StringComparison.Ordinal);
            Assert.DoesNotContain(controller.Scene.Artifacts["ImportBatch.cs@2"].Digest, canvas.NodeIdentity("ImportBatch.cs@2"), StringComparison.Ordinal);
            var position = canvas.PositionOf("chat-4")!.Value;
            window.MouseMove(canvas.TranslatePoint(position, window)!.Value); Settle();
            Assert.Equal(canvas.NodeIdentity("chat-4"), ToolTip.GetTip(canvas));
            Capture(window, "essential-controlled-preview.png"); Click(window, "FullDetail"); Settle();
            Assert.True(canvas.FullDetails);
            Assert.Contains("chat-4", canvas.NodeIdentity("chat-4"), StringComparison.Ordinal);
            Assert.Contains(controller.Scene.Artifacts["ImportBatch.cs@2"].Digest, canvas.NodeIdentity("ImportBatch.cs@2"), StringComparison.Ordinal);
            foreach (var (id, point) in positions) Assert.Equal(point, canvas.PositionOf(id));
            Assert.Equal("chat-4", canvas.NodeAt(position));
            Capture(window, "full-detail-controlled-preview.png");
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task SelectionMotionIsFiniteAndReducedMotionReplayAndNewSnapshotsStayStill()
    {
        var controller = new ReplayController(ReplayTests.Story()); controller.ShowMoment(StoryMoment.Passing);
        var window = App.CreateWindow(controller); window.Show(); ShowConnections(window); Settle();
        var canvas = Find<WorkspaceCanvas>(window, "WorkspaceCanvas");
        try
        {
            Assert.Null(canvas.Transitions);
            controller.Select("chat-4"); Settle();
            var transition = Assert.IsType<DoubleTransition>(Assert.Single(canvas.Transitions!));
            Assert.InRange(transition.Duration.TotalMilliseconds, 1, 300); Assert.IsType<CubicEaseOut>(transition.Easing);
            Assert.InRange(canvas.SelectionEmphasis, 0.55, 1);
            await Task.Delay(250, TestContext.Current.CancellationToken); Settle();
            Assert.Equal(1, canvas.SelectionEmphasis, 5);
            Find<CheckBox>(window, "ReducedMotion").IsChecked = true;
            controller.Select("ImportBatch.cs@2"); Settle();
            Assert.True(canvas.ReducedMotion); Assert.Null(canvas.Transitions); Assert.Equal(1, canvas.SelectionEmphasis);
            Find<CheckBox>(window, "ReducedMotion").IsChecked = false;
            controller.Select("r2-17-before"); Settle(); Assert.NotNull(canvas.Transitions);
            controller.Seek(controller.Scene.Seq); Settle(); Assert.Null(canvas.Transitions);
            controller.ShowMoment(StoryMoment.Waiting); Settle(); Assert.Null(canvas.Transitions);
            controller.Receive(ReplayTests.Story()); Settle(); Assert.Null(canvas.Transitions);
            controller.Select("chat-1"); Settle(); Assert.NotNull(canvas.Transitions);
        }
        finally { window.Close(); Settle(); }
        Assert.Null(canvas.Transitions); Assert.Equal(1, canvas.SelectionEmphasis);
    }

    private static void ShowConnections(Window window)
    {
        // The Workspace opens on the graph; the toggle then offers the summary cards.
        Settle(); Assert.Equal(MainWindow.ShowSummaryLabel, Find<Button>(window, "ShowConnections").Content);
    }

    private static void AssertReadable(Window window, ToggleButton button)
    {
        var label = Assert.IsType<TextBlock>(button.Content);
        static double Luminance(IBrush? brush)
        {
            var color = Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color;
            static double Channel(byte value) { var v = value / 255d; return v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4); }
            return 0.2126 * Channel(color.R) + 0.7152 * Channel(color.G) + 0.0722 * Channel(color.B);
        }
        var foreground = Luminance(label.Foreground); var background = Luminance(button.Background);
        Assert.True((Math.Max(foreground, background) + 0.05) / (Math.Min(foreground, background) + 0.05) >= 4.5,
            "The selected detail choice must retain readable text contrast.");
        using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame);
        using var stream = new MemoryStream(); frame.Save(stream, Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
        using var bitmap = SkiaSharp.SKBitmap.Decode(stream.ToArray());
        var origin = label.TranslatePoint(new Point(), window)!.Value;
        var scale = frame.PixelSize.Width / window.ClientSize.Width;
        var ink = Assert.IsAssignableFrom<ISolidColorBrush>(label.Foreground).Color;
        var paper = Assert.IsAssignableFrom<ISolidColorBrush>(button.Background).Color;
        var glyphs = 0;
        for (var y = (int)Math.Ceiling(origin.Y * scale); y < (int)((origin.Y + label.Bounds.Height) * scale); y++)
        for (var x = (int)Math.Ceiling(origin.X * scale); x < (int)((origin.X + label.Bounds.Width) * scale); x++)
        {
            var pixel = bitmap.GetPixel(x, y);
            int Distance(Color color) => Math.Abs(pixel.Red - color.R) + Math.Abs(pixel.Green - color.G) + Math.Abs(pixel.Blue - color.B);
            if (Distance(ink) < Distance(paper)) glyphs++;
        }
        Assert.True(glyphs > 5, "The selected label must actually render foreground glyphs, not just expose a readable control property.");
    }

    private static TextBlock[] Labels(Window window) => window.GetLogicalDescendants().OfType<TextBlock>().ToArray();
    private static T Find<T>(Window window, string name) where T : Control => Assert.Single(window.GetLogicalDescendants().OfType<T>(), control => control.Name == name);
    private static void Click(Window window, string name) { Find<ToggleButton>(window, name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); }
    private static void Settle() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
    private static void Capture(Window window, string name)
    {
        using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame);
        var directory = Path.Combine(AppContext.BaseDirectory, "Rendered"); Directory.CreateDirectory(directory);
        frame.Save(Path.Combine(directory, name), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }
}
