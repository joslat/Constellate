using Avalonia;
using System.Text.Json;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

// Authored/headless engineering previews, not native or human acceptance.
public sealed class WorkspaceStoryTests
{
    [Fact]
    public void ApprovedEvidenceConnectsFailureInstructionAndCurrentCheckWithoutInventingModelUse()
    {
        var document = ReplayTests.Story(); var story = WorkspaceStory.Read(document, document.At(21));
        Assert.Equal("r2-17-before", story.Latest?.Id); Assert.Equal("r1-17-before", story.EarlierFailure?.Id);
        Assert.Equal("turn-10-47", story.HumanSentence?.Id); Assert.Equal("checkpoint-r1", story.EarlierInstruction?.Id);
        Assert.Equal("chat-1", Assert.Single(story.EarlierHolders).Id);
    }

    [Fact]
    public void UnreportedTaskUsesGenuineWorkspaceRuleLinksWithoutRequiringArtifactSupersession()
    {
        var document = ReplayDocument.FromAuthoredEvents(ReplayTests.Story().Events.Select(item =>
        {
            var payload = JsonNode.Parse(item.Payload.GetRawText())!.AsObject(); payload.Remove("Task"); payload.Remove("SUPERSEDES");
            return item with { Payload = JsonSerializer.SerializeToElement(payload) };
        }));
        var scene = document.At(21); Assert.Null(scene.Task);
        var story = WorkspaceStory.Read(document, scene);
        Assert.Equal(24, story.Latest?.Rows); Assert.Equal(23, story.EarlierFailure?.Rows); Assert.NotNull(story.HumanSentence);
        Assert.Contains("workspace/rule scope", story.Notice, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("wrong-task")]
    [InlineData("ambiguous-packet")]
    [InlineData("missing-packet")]
    [InlineData("branch")]
    public void MissingCompetingOrWrongTaskLinksCannotBecomeCurrentImporterSuccess(string mutation)
    {
        var document = ReplayTests.Story();
        if (mutation == "branch")
        {
            var file = document.Events.Single(item => item.Seq == 20); var filePayload = JsonNode.Parse(file.Payload.GetRawText())!;
            filePayload["Artifact"]!["id"] = "branch-file"; filePayload.AsObject().Remove("SUPERSEDES");
            var check = document.Events.Single(item => item.Seq == 21); var checkPayload = JsonNode.Parse(check.Payload.GetRawText())!;
            checkPayload["Check"]!["id"] = "branch-check"; checkPayload["Artifact"]!["id"] = "branch-file";
            document = ReplayDocument.FromAuthoredEvents(document.Events.Concat([
                file with { Seq = 22, SourceId = "story:branch-file", Payload = JsonSerializer.SerializeToElement(filePayload) },
                check with { Seq = 23, SourceId = "story:branch-check", Payload = JsonSerializer.SerializeToElement(checkPayload) }]));
        }
        var scene = document.At(document.LastSequence);
        if (mutation == "wrong-task") scene.Sessions["chat-4"] = scene.Sessions["chat-4"] with { Task = "other-task" };
        else if (mutation == "missing-packet") scene.Deliveries.RemoveAll(item => item.Session == "chat-4");
        else if (mutation == "ambiguous-packet") scene.Deliveries.Add(new("another-packet", "chat-4", "checkpoint-r2", "controlled duplicate", scene.At!.Value));
        var story = WorkspaceStory.Read(document, scene);
        Assert.NotEqual("r2-17-before", story.Latest?.Id); Assert.Null(story.HumanSentence);
        if (mutation != "wrong-task") Assert.Contains(story.ObservedChecks, item => item.Id == "r2-17-before");
    }

    [Fact]
    public void CurrentAssumptionAndUniqueImporterReceiptDoNotRequireAHumanTrace()
    {
        var document = ReplayTests.Story(); var before = document.At(11);
        var assumption = WorkspaceStory.Read(document, before);
        Assert.True(assumption.CurrentInstructionChecked); Assert.Equal("r1-17-before", assumption.Latest?.Id);
        Assert.Null(assumption.HumanSentence); Assert.DoesNotContain("earlier rule", assumption.Notice, StringComparison.Ordinal);
        var scene = document.At(21);
        scene.Rules["other-human-rule"] = new("other-human-rule", "other.key", "Other words", "user-stated", "approved", scene.At, WordsId: "other-human-words");
        scene.Words["other-human-words"] = new("other-human-words", "Other words", "you", scene.At!.Value);
        scene.Deliveries.Add(new("other-human-packet", "chat-4", "other-human-rule", "controlled", scene.At.Value));
        Assert.Empty(scene.Trace("r2-17-before"));
        var current = WorkspaceStory.Read(document, scene); Assert.True(current.CurrentInstructionChecked); Assert.Null(current.HumanSentence);
    }

    [AvaloniaFact]
    public async Task GraphDefaultAndSummaryKeepConnectionsSelectionHistoryDraftAndDetailChoice()
    {
        var controller = new ReplayController(ReplayTests.Story()); controller.ShowMoment(StoryMoment.Passing);
        var window = App.CreateWindow(controller); window.Show(); Settle();
        try
        {
            var story = Find<ScrollViewer>(window, "WorkspaceStory"); var canvas = Find<WorkspaceCanvas>(window, "WorkspaceCanvas");
            var connectionsView = Assert.Single(window.GetLogicalDescendants().OfType<ScrollViewer>(), view => ReferenceEquals(view.Content, canvas));
            await FinishSurfaceMotionAsync();
            // The Workspace opens on the graph; the toggle names what the click gives.
            Assert.True(connectionsView.IsEffectivelyVisible); Assert.False(story.IsEffectivelyVisible);
            var connections = Find<Button>(window, "ShowConnections"); Assert.Equal(MainWindow.ShowSummaryLabel, connections.Content);
            var input = Find<TextBox>(window, "ComposerInput"); input.Text = "  exact unsent draft  ";
            Assert.False(input.IsVisible); var selection = controller.Selection; var sequence = controller.Scene.Seq;
            Assert.True(connections.Focus()); Click(window, "ShowConnections");
            Assert.Equal(MainWindow.ShowGraphLabel, connections.Content);
            Assert.True(story.IsEffectivelyVisible); Assert.False(connectionsView.IsHitTestVisible || connectionsView.IsEffectivelyEnabled);
            await FinishSurfaceMotionAsync();
            Assert.False(connectionsView.IsEffectivelyVisible); Assert.Equal(selection, controller.Selection); Assert.Equal(sequence, controller.Scene.Seq);
            Assert.Contains(Text(story), row => row.Text == "1  What happened"); Assert.Contains(Text(story), row => row.Text == "2  What changed");
            Assert.Contains(Text(story), row => row.Text == controller.Scene.Rules["checkpoint-r2"].Text);
            Assert.Contains(Text(story), row => row.Text?.Contains("Earlier recorded importer check: Failed · 23 rows", StringComparison.Ordinal) == true);
            Capture(window, "story-default-authored-preview.png"); window.Width = 1100; window.Height = 760; Settle(); Capture(window, "story-small-authored-preview.png");
            var next = story.GetLogicalDescendants().OfType<Border>().Single(card => Text(card).Any(row => row.Text == "3  What next"));
            Assert.InRange(next.TranslatePoint(new Point(0, next.Bounds.Height), story)!.Value.Y, 0, story.Viewport.Height);
            Click(window, "ShowConnections"); Assert.True(connectionsView.IsEffectivelyVisible); Assert.Equal(MainWindow.ShowSummaryLabel, connections.Content);
            Click(window, "ShowConnections"); Click(window, "FullDetail"); Assert.True(connectionsView.IsEffectivelyVisible);
            Click(window, "EssentialDetail"); Assert.True(story.IsEffectivelyVisible); Assert.Equal("  exact unsent draft  ", input.Text);
            Assert.Equal(selection, controller.Selection); Assert.Equal(sequence, controller.Scene.Seq);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task ExactSentenceInspectorRemainsVisibleWhenRecordedConnectionsAreHidden()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.ShowMoment(StoryMoment.Passing);
        var window = App.CreateWindow(controller);
        window.Show();
        Settle();
        try
        {
            var inspectorTab = Find<Button>(window, "InspectorTab");
            var evidence = Find<Border>(window, "SelectedEvidenceFirst");
            var story = Find<ScrollViewer>(window, "WorkspaceStory");
            var sequence = controller.Scene.Seq;
            Assert.Equal(MainWindow.ShowSummaryLabel, Find<Button>(window, "ShowConnections").Content);
            Click(window, "ShowConnections");
            Assert.False(inspectorTab.IsEffectivelyEnabled);
            await FinishSurfaceMotionAsync();
            Assert.False(inspectorTab.IsEffectivelyVisible);

            Click(window, "ShowConnections");
            Click(window, "InspectResultSentence");
            Assert.Equal(ReplaySelectionKind.RecordedTurn, controller.SelectionKind);
            Assert.True(inspectorTab.IsEffectivelyVisible);
            var sentence = controller.Scene.Words[controller.Selection!].Text;
            var selection = controller.Selection;

            Click(window, "ShowConnections");
            Assert.True(story.IsEffectivelyVisible);
            await FinishSurfaceMotionAsync();
            Assert.True(inspectorTab.IsEffectivelyVisible);
            Assert.Contains(Text(evidence), line => line.Text == sentence);
            Assert.Equal(selection, controller.Selection);
            Assert.Equal(sequence, controller.Scene.Seq);
            Assert.False(controller.CanCompose);
        }
        finally { window.Close(); }
    }

    private static async Task FinishSurfaceMotionAsync()
    {
        await Task.Delay(SurfaceTransition.Duration + TimeSpan.FromMilliseconds(100), TestContext.Current.CancellationToken);
        Settle();
    }

    [AvaloniaFact]
    public async Task NarrowStoryKeepsEarlierInstructionActionReadableWithInspectorOpen()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.ShowMoment(StoryMoment.Passing);
        var window = App.CreateWindow(controller);
        window.Width = 1100;
        window.Height = 760;
        window.Show();
        Settle();
        try
        {
            Click(window, "ShowConnections");
            var story = Find<ScrollViewer>(window, "WorkspaceStory");
            var result = Assert.Single(story.GetLogicalDescendants().OfType<Button>(), button => Equals(button.Content, "Inspect result → your sentence"));
            result.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await FinishSurfaceMotionAsync();
            Assert.True(Find<Border>(window, "SelectedEvidenceFirst").IsEffectivelyVisible);
            var link = Assert.Single(story.GetLogicalDescendants().OfType<Button>(), button => Equals(button.Content, "Inspect R1"));
            Assert.True(link.IsEffectivelyVisible);
            Assert.Contains(Text(story), row => row.Text == "1 recorded session received R1, the replaced rule.");
            var card = Assert.IsType<StackPanel>(link.Parent);
            Assert.InRange(link.Bounds.Right, 1, card.Bounds.Width);
            Capture(window, "story-narrow-inspector-authored-preview.png");
            link.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Settle();
            Assert.Equal("checkpoint-r1", controller.Selection);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task DeclaredPackagePreservesExactWordsWithoutAttributingThemToTheViewer()
    {
        var manifest = Path.Combine(AppContext.BaseDirectory, "Story", "recordings", "first-live-claude", "manifest.json");
        var package = await RecordedReplayPackage.LoadAsync(manifest, TestContext.Current.CancellationToken);
        var controller = new ReplayController(ReplayDocument.FromPackage(package.Records.ToArray(), package.Context, package.Records));
        controller.ShowMoment(StoryMoment.Passing);
        var passing = Assert.Single(controller.Scene.Checks.Values, check => check.Passed);
        var words = controller.Scene.Words[controller.Scene.Trace(passing.Id)[^1]];
        var window = App.CreateWindow(controller);
        window.Show();
        Settle();
        try
        {
            Click(window, "ShowConnections");
            var story = Find<ScrollViewer>(window, "WorkspaceStory");
            Assert.Contains(Text(story), row => row.Text == words.Text);
            Assert.DoesNotContain(Text(story), row => row.Text == "Your sentence.");
            var inspect = Assert.Single(story.GetLogicalDescendants().OfType<Button>(), button => Equals(button.Content, "Inspect result → recorded sentence"));
            inspect.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Settle();
            var lead = Find<Border>(window, "SelectedEvidenceFirst");
            Assert.Contains(Text(lead), row => row.Text == "RECORDED SENTENCE");
            Assert.Contains(Text(lead), row => row.Text == words.Text);
            Click(window, "ShowConnections");
            Assert.Contains(words.Id, Find<WorkspaceCanvas>(window, "WorkspaceCanvas").VisibleNodeIds);
            Assert.Equal("Recorded author", ReplayLabels.WordsAuthor(words.Author, packagedRecording: true));
            controller.SetView(ReplayView.Timeline);
            Settle();
            Assert.Contains(TimelineProjection.Create(controller.Document, controller.Scene).Lanes, lane => lane.Label == "Recorded author");
            controller.ShowMoment(StoryMoment.Waiting);
            controller.SetView(ReplayView.Memory);
            controller.Select(Assert.Single(controller.Scene.PendingProposals).Id);
            Settle();
            var memory = Find<MemoryView>(window, "LedgerMemoryView");
            Assert.Contains(Text(memory), row => row.Text == "1 pending proposal at the selected time");
            Assert.DoesNotContain(Text(memory), row => row.Text?.Contains("waits on you", StringComparison.Ordinal) is true);
            Assert.False(controller.CanCompose);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void LostFeedAndSendingChangeNextWithTheSameSceneWhilePendingHistoryOutranksOldPass()
    {
        var document = ReplayTests.Story(); var controller = new ReplayController(document); controller.Connect(null);
        var window = App.CreateWindow(controller); window.Show(); Settle();
        try
        {
            Click(window, "ShowConnections");
            var sameScene = controller.Scene; controller.FeedUnavailable("Controlled connection loss"); Settle(); Assert.Same(sameScene, controller.Scene);
            Assert.Contains(Text(Find<ScrollViewer>(window, "WorkspaceStory")), row => row.Text?.Contains("connection is unavailable", StringComparison.Ordinal) == true);
            controller.Receive(document); controller.ComposerState(true, "Controlled pending action"); Settle();
            Assert.Contains(Text(Find<ScrollViewer>(window, "WorkspaceStory")), row => row.Text?.Contains("still in progress", StringComparison.Ordinal) == true);
        }
        finally { window.Close(); }
        var pending = new ReplayController(ReplayDocument.FromAuthoredEvents(document.Events.Take(14)));
        var history = App.CreateWindow(pending); history.Show(); Settle();
        try
        {
            Click(history, "ShowConnections");
            Assert.Contains(Text(Find<ScrollViewer>(history, "WorkspaceStory")), row => row.Text?.Contains("saved/history view is read-only", StringComparison.Ordinal) == true);
            Assert.False(Find<Button>(history, "SendButton").IsEnabled);
        }
        finally { history.Close(); }
    }

    private static TextBlock[] Text(Control control) => control.GetLogicalDescendants().OfType<TextBlock>().ToArray();
    private static T Find<T>(Control control, string name) where T : Control => Assert.Single(control.GetLogicalDescendants().OfType<T>(), item => item.Name == name);
    private static void Click(Window window, string name) { Find<Button>(window, name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); }
    private static void Settle() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
    private static void Capture(Window window, string name)
    {
        using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame);
        var directory = Path.Combine(AppContext.BaseDirectory, "Rendered"); Directory.CreateDirectory(directory);
        frame.Save(Path.Combine(directory, name), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }
}
