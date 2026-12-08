using System.Text.Json;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// What the live walkthrough of 7 December (real Claude Code, workspace walk-1) found in the desktop app, in recorded and
/// authored ledgers: "Open in Conversation" showed the top of the chat rather than the selected turn; the checkpoint demo's
/// story buttons showed in a workspace that is not the demo and squeezed the clock slider; and "Play recording" ran a run of
/// 138 recorded steps in under five seconds. Go to start from live work is in VisualRunTests; the live workspace's story
/// buttons in CheckpointDemoScopeTests; the Overseer's quote of a rule kept for the task in MemoryLadderSceneTests.
/// </summary>
public sealed class WalkthroughFixesTests
{
    private const string Coding = "coding-2";

    /// <summary>The time a play of this recording takes to advance this many recorded steps.</summary>
    internal static TimeSpan Playback(ReplayDocument document, double steps) =>
        MainWindow.ReplayPlaybackDuration(document.Events.Count) * (steps / document.Events.Count);

    [AvaloniaFact]
    public async Task OpenInConversationShowsTheSelectedTurnSelectedAndInView()
    {
        var document = Chat(turns: 24, withStory: true, out var replies);
        var controller = new ReplayController(document);
        controller.Seek(document.LastSequence);
        controller.SetView(ReplayView.Timeline);
        var window = App.CreateWindow(controller);
        window.Show();
        try
        {
            Settle();
            var scroll = Scroller();
            Find<CheckBox>(window, "ReducedMotion").IsChecked = true;

            // The Timeline: Claude Code's last reply in a long session, its words in the Inspector, then Open in Conversation.
            controller.SelectVisual(replies[^1], ReplaySelectionKind.RecordedTurn, null);
            Settle();
            Assert.Equal(InspectorTab.Inspector, controller.Tab);
            Click(window, "OpenRecordedTurnConversation");
            AssertAt(replies[^1]);
            Assert.True(scroll.Offset.Y > 0, "The chat stayed at its top.");

            // Its first reply, near the top of the same chat.
            controller.SetTab(InspectorTab.Inspector);
            controller.SelectVisual(replies[0], ReplaySelectionKind.RecordedTurn, null);
            Settle();
            Click(window, "OpenRecordedTurnConversation");
            AssertAt(replies[0]);

            // Memory: a search result's "Inspect" selects the source turn; and a words link in the Inspector selects words.
            controller.SetView(ReplayView.Memory);
            controller.SelectRecordedTurn(MemorySearchPresentation.Find(document, controller.Scene.Seq, replies[^4])!);
            Settle();
            Click(window, "OpenRecordedTurnConversation");
            AssertAt(replies[^4]);
            controller.SelectWords(replies[^2]);
            Settle();
            Click(window, "OpenRecordedTurnConversation");
            AssertAt(replies[^2]);

            // With motion the chat scrolls to the turn; its outline appears when the scroll ends (7 December).
            Find<CheckBox>(window, "ReducedMotion").IsChecked = false;
            controller.SetView(ReplayView.Timeline);
            controller.SetTab(InspectorTab.Inspector);
            controller.SelectVisual(replies[^1], ReplaySelectionKind.RecordedTurn, null);
            Settle();
            Click(window, "OpenRecordedTurnConversation");
            var elapsed = System.Diagnostics.Stopwatch.StartNew();
            while (elapsed.Elapsed < TimeSpan.FromSeconds(2) && (!InView(Selected()) || window.ChatScrolling))
            {
                await Task.Delay(12, TestContext.Current.CancellationToken);
                Settle();
            }
            AssertAt(replies[^1]);
            OverseerPlanTests.Capture(window, "walkthrough-open-in-conversation-last-reply-1440x900.png");
        }
        finally { window.Close(); }

        Border Selected() => Assert.Single(window.GetLogicalDescendants().OfType<Border>(), row => row.Classes.Contains("conversation-selected"));

        bool InView(Border row)
        {
            var viewport = Scroller();
            var top = row.TranslatePoint(default, viewport)!.Value.Y;
            return top >= -1 && top + Math.Min(row.Bounds.Height, viewport.Viewport.Height) <= viewport.Viewport.Height + 1;
        }

        ScrollViewer Scroller() => Find<ScrollViewer>(window, "ContextDetailsScroll");

        void AssertAt(string turn)
        {
            Settle();
            Assert.Equal(InspectorTab.Conversation, controller.Tab);
            Assert.Equal(Coding, controller.ConversationSelection!.Value.Session);
            Assert.StartsWith("Claude Code", Find<TextBlock>(window, "ConversationSessionLabel").Text, StringComparison.Ordinal);
            var row = Selected();
            Assert.Contains(document.LiveAtFence().Words[turn].Text, row.GetLogicalDescendants().OfType<Control>()
                .Where(text => text.Name == "ConversationReply").Select(ChatMarkdown.GetWords));
            // The visual language's selection: two pixels in the text colour, rounded.
            Assert.Same(Night.Text, row.BorderBrush);
            Assert.Equal(new Thickness(2), row.BorderThickness);
            Assert.True(InView(row), "The selected turn is not in view.");
        }
    }

    [AvaloniaFact]
    public void TheStoryButtonsShowOnlyWithTheCheckpointStoryAndTheSliderKeepsItsRoom()
    {
        // The recorded checkpoint story: the buttons show, with their names where there is room.
        var story = App.CreateWindow(new ReplayController(ReplayTests.Story()));
        story.Show();
        try
        {
            Settle();
            AssertMoments(story, shown: true, named: true);
            OverseerPlanTests.Capture(story, "walkthrough-story-buttons-checkpoint-1440x900.png");
            // A narrow window: the slider keeps its least width, the buttons keep their numbers and stay in the row.
            story.Width = 1100;
            Settle(); Settle();
            AssertMoments(story, shown: true, named: false);
        }
        finally { story.Close(); }

        // A recording of a workspace that is not the demo (as walk-1): no story buttons, and the slider takes their room.
        var other = App.CreateWindow(new ReplayController(Chat(turns: 4, withStory: false, out _)));
        other.Show();
        try
        {
            Settle();
            AssertMoments(other, shown: false, named: true);
            other.Width = 1100;
            Settle(); Settle();
            AssertMoments(other, shown: false, named: true);
        }
        finally { other.Close(); }
    }

    /// <summary>
    /// The story buttons show or not; named, or by their numbers only; in either case the slider keeps at least
    /// <see cref="MainWindow.MinScrubberWidth"/>, and without them it takes the room they leave.
    /// </summary>
    internal static void AssertMoments(Window window, bool shown, bool named)
    {
        var row = Find<Grid>(window, "ReplayClockRow");
        var scrubber = Find<Slider>(window, "ReplayScrubber");
        var live = Find<Button>(window, "LiveButton");
        Assert.True(scrubber.Bounds.Width >= MainWindow.MinScrubberWidth - .5, $"The slider is {scrubber.Bounds.Width} pixels wide.");
        foreach (var moment in Enum.GetValues<StoryMoment>())
        {
            var button = Find<Button>(window, moment + "Moment");
            Assert.Equal(shown, button.IsEffectivelyVisible);
            if (!shown) continue;
            var label = MainWindow.MomentLabel(moment).Label;
            Assert.Equal(named ? label : label[..1], Assert.IsType<TextBlock>(button.Content).Text);
            Assert.Equal(label, AutomationProperties.GetName(button));
            Assert.StartsWith(label, ToolTip.GetTip(button) as string, StringComparison.Ordinal);
            var right = button.TranslatePoint(new Point(button.Bounds.Width, 0), row)!.Value.X;
            Assert.True(right <= row.Bounds.Width + .5, $"{label} is cut off at the row's edge.");
        }
        if (!shown)
            Assert.True(scrubber.Bounds.Width >= row.Bounds.Width - 92 - 2 * row.ColumnSpacing - live.Bounds.Width - 8,
                $"The slider ({scrubber.Bounds.Width}) does not take the room of the hidden story buttons.");
    }

    // An Avalonia test: the window's static resources need the headless platform.
    [AvaloniaFact]
    public void APlayLastsBetweenFifteenAndFortySecondsWhateverTheRunsLength()
    {
        Assert.Equal(TimeSpan.FromSeconds(15), MainWindow.ReplayPlaybackDuration(21));
        Assert.Equal(TimeSpan.FromSeconds(30), MainWindow.ReplayPlaybackDuration(100));
        Assert.Equal(TimeSpan.FromSeconds(40), MainWindow.ReplayPlaybackDuration(138));
        foreach (var steps in new[] { 0, 1, 2, 22, 49, 50, 51, 133, 134, 1_000, 100_000 })
            Assert.InRange(MainWindow.ReplayPlaybackDuration(steps), TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(40));
    }

    [AvaloniaFact]
    public void ARunOf138RecordedStepsPlaysOverFortySecondsWithAndWithoutLessMotion()
    {
        var document = Chat(turns: 116, withStory: true, out _);
        Assert.Equal(138, document.Events.Count);
        var controller = new ReplayController(document);
        controller.Seek(document.LastSequence);
        controller.SetView(ReplayView.Timeline);
        var window = App.CreateWindow(controller);
        window.Show();
        try
        {
            Settle();
            foreach (var lessMotion in new[] { false, true })
            {
                Find<CheckBox>(window, "ReducedMotion").IsChecked = lessMotion;
                Click(window, "ReplayStart");
                Click(window, "ReplayPlayPause");
                Assert.Equal(0, controller.Scene.Seq);
                // Five seconds in, an eighth of the way: 17 of 138 steps (the walkthrough's play had ended by then).
                window.AdvanceReplayPlayback(TimeSpan.FromSeconds(5));
                Settle();
                Assert.Equal(document.Events[16].Seq, controller.Scene.Seq);
                Assert.Equal(MainWindow.PauseLabel, AutomationProperties.GetName(Find<Button>(window, "ReplayPlayPause")));
                // Less motion: the same pace, and the steps arrive still.
                if (lessMotion) Assert.Null(Find<TimelineCanvas>(window, "TimelineCanvas").Transitions);
                window.AdvanceReplayPlayback(TimeSpan.FromSeconds(39.5));
                Assert.True(controller.Scene.Seq < document.LastSequence);
                window.AdvanceReplayPlayback(TimeSpan.FromSeconds(40));
                Assert.Equal(document.LastSequence, controller.Scene.Seq);
                Assert.Equal(MainWindow.PlayLabel, AutomationProperties.GetName(Find<Button>(window, "ReplayPlayPause")));
            }
        }
        finally { window.Close(); }
    }

    /// <summary>
    /// A recorded Claude Code session, "Coding 2", of alternating turns (the person's, then Claude Code's reply), each long enough
    /// that the chat scrolls: after the checkpoint story, or alone, as in a workspace that is not the demo.
    /// </summary>
    private static ReplayDocument Chat(int turns, bool withStory, out string[] replies)
    {
        var story = ReplayTests.Story().Events;
        var workspace = story[0].Workspace;
        var events = withStory ? story.ToList() : [];
        var seq = withStory ? story[^1].Seq : 0;
        var at = story[^1].At.AddMinutes(5);
        events.Add(new SceneEvent(++seq, "walkthrough:start", at, workspace, Coding, HarnessId.ClaudeCode, SceneKind.SessionStarted,
            Observed.Observed, JsonSerializer.SerializeToElement(new { role = "Coding" })));
        var said = new List<string>();
        for (var turn = 0; turn < turns; turn++)
        {
            var when = at.AddSeconds(10 * (turn + 1));
            var author = turn % 2 == 0 ? "you" : "claude-code";
            var id = "walkthrough-turn-" + turn;
            var text = author == "you" ? "Take step " + (turn / 2 + 1) + " of PLAN.md and tick it."
                : "Step " + (turn / 2 + 1) + " is written and ticked in `PLAN.md`.\n\n**Tests**\n- Unit tests for each module.\n" +
                  "- An integration test that serves the page and checks the listed recipes.\n- Run them with `npm test`.";
            events.Add(new SceneEvent(++seq, "walkthrough:turn-" + turn, when, workspace, Coding, HarnessId.ClaudeCode, SceneKind.TurnEnded,
                Observed.Observed, JsonSerializer.SerializeToElement(new { Interaction = new { id, author, text, at = when } })));
            if (author == "claude-code") said.Add(id);
        }
        replies = [.. said];
        return ReplayDocument.FromRecordedEvents(events.Select(item => new RecordedEvent(item,
            new("walkthrough-receipt-" + item.Seq, item.Workspace, item.SourceId, item.Seq),
            new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false))));
    }

    private static T Find<T>(Window window, string name) where T : Control =>
        window.GetLogicalDescendants().OfType<T>().Single(control => control.Name == name);

    private static void Click(Window window, string name)
    {
        var button = Find<Button>(window, name);
        Assert.True(button.IsEffectivelyVisible && button.IsEffectivelyEnabled, name + " is not available.");
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Settle();
    }

    private static void Settle()
    {
        for (var pass = 0; pass < 3; pass++)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }
    }
}
