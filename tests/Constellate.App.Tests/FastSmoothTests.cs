using System.Text.Json;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Budget;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// U1 (7 December 2026): the app answers fast and smoothly, measured in docs/performance.md. These tests hold the three fixes to
/// the behaviour they had (the same answers, the same rows), and the small frictions found on the way to what they now say.
/// </summary>
public sealed class FastSmoothTests
{
    /// <summary>
    /// Fix 1: whether a live workspace holds checkpoint history is read several times on each redraw; it is projected once per
    /// ledger snapshot, not on every read. The answer still follows each new snapshot, on the window's thread and off it.
    /// </summary>
    [AvaloniaFact]
    public async Task CheckpointHistoryIsProjectedOncePerSnapshotAndFollowsEachNewSnapshot()
    {
        var ct = TestContext.Current.CancellationToken;
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        await using var owner = await LiveWorkspaceSession.OpenAsync(paths.Options, action => Dispatcher.UIThread.Post(action),
            inputs => new LiveWorkspaceTests.ControlledCoding(inputs), ct,
            accountAllowanceReader: (_, _, _) => Task.FromResult(new AllowanceReport(new(DateTimeOffset.UtcNow, [], "Controlled report"))));
        var first = owner.Controller.Document;
        Assert.False(owner.CheckpointHistoryOnly);
        Assert.False(owner.CheckpointHistoryOnly);
        Assert.False(await Task.Run(() => owner.CheckpointHistoryOnly, ct));

        // A session proposes the demo's export rule: the next snapshot holds its head, and the answer follows it.
        var session = "session:" + Guid.NewGuid().ToString("N");
        await owner.Ledger.Store.RecordAsync(new SceneEvent(0, "controlled-start-" + session, DateTimeOffset.UtcNow, owner.Workspace, session,
                HarnessId.Copilot, SceneKind.SessionStarted, Observed.Observed, JsonSerializer.SerializeToElement(new { role = "Coding" })),
            new(owner.Workspace, session, HarnessId.Copilot, "controlled-test", Observed.Observed, EventCapabilities.Lifecycle), ct);
        await owner.Ledger.Store.ProposeRevisionAsync(new(owner.Workspace, session), "summary.format", "Export a summary of the imported rows.", [], ct);
        Assert.True(await owner.RefreshAsync(ct));
        Dispatcher.UIThread.RunJobs();
        Assert.NotSame(first, owner.Controller.Document);
        Assert.True(owner.Controller.FollowingLive);
        Assert.True(owner.CheckpointHistoryOnly);
        Assert.True(await Task.Run(() => owner.CheckpointHistoryOnly, ct));
    }

    /// <summary>
    /// Fix 3: a live event in an open Conversation puts the rows that did not change back as they were (the same controls) and
    /// draws only what is new or changed: here, the agent's words while working, then a tool call whose return arrived.
    /// </summary>
    [AvaloniaFact]
    public void AnOpenChatKeepsItsUnchangedRowsAndDrawsOnlyNewOrChangedRows()
    {
        var recording = ChatBubblesTests.Recording();
        var workspace = recording[0].Event.Workspace;
        var session = recording.Select(record => record.Event).First(item => item.Kind == SceneKind.SessionStarted).Session!;
        var at = recording[^1].Event.At;
        const string run = "standard-cli-fast-smooth";
        SceneEvent Frame(int second, SceneKind kind, long ordinal, string type, string? tool) => new(0,
            SceneEventValidation.CliFrameSourceId(run, ordinal, kind, 0), at.AddSeconds(second), workspace, session, HarnessId.ClaudeCode, kind,
            Observed.Observed, JsonSerializer.SerializeToElement(tool is null
                ? (object)new { Cli = new { protocol = "claude-code-stream-json-v1", run, ordinal, receivedAt = at.AddSeconds(second),
                    frameDigest = "sha256:" + new string('e', 63) + ordinal, frameBytes = 160, type, toolCallId = "toolu_late", blockIndex = 0 } }
                : new { Cli = new { protocol = "claude-code-stream-json-v1", run, ordinal, receivedAt = at.AddSeconds(second),
                    frameDigest = "sha256:" + new string('e', 63) + ordinal, frameBytes = 160, type, toolCallId = "toolu_late", toolName = tool, blockIndex = 0 } }));
        var call = Frame(10, SceneKind.ToolCalled, 1, "assistant", "Bash");
        var wordsId = InterimWordsEvent.Identity(Guid.Parse("dddddddd-0000-0000-0000-000000000004"), 3, 0);
        var words = new SceneEvent(0, wordsId, at.AddSeconds(12), workspace, session, HarnessId.ClaudeCode, SceneKind.InterimWordsObserved,
            Observed.Observed, JsonSerializer.SerializeToElement(new { Interaction = new { id = wordsId, author = "claude-code",
                text = "The tests run; one more file to read.", at = at.AddSeconds(12) } }));
        var returned = Frame(14, SceneKind.ToolReturned, 2, "user", null);

        var controller = new ReplayController(ReplayDocument.Connected(workspace, With(recording, call)));
        controller.Connect("Controlled live test · no harness attached");
        controller.SetView(ReplayView.Timeline);
        var window = App.CreateWindow(controller); window.Width = 1440; window.Height = 900; window.Show(); Settle();
        try
        {
            controller.Select(session, InspectorTab.Inspector); Settle();
            Find<Button>(window, "OpenConversationSession").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            Assert.Equal(InspectorTab.Conversation, controller.Tab);
            var before = Rows(window);
            var late = Assert.Single(before, row => Text(row).Contains("return not reported", StringComparison.Ordinal) && Text(row).StartsWith("Bash", StringComparison.Ordinal));

            // New words while working: every row is the same control as before, and one row is new.
            controller.Receive(ReplayDocument.Connected(workspace, With(recording, call, words))); Settle();
            var withWords = Rows(window);
            Assert.Equal(before.Length + 1, withWords.Length);
            Assert.All(before, row => Assert.Contains(row, withWords));
            Assert.Single(withWords.Except(before), row => Text(row).Contains("one more file to read", StringComparison.Ordinal));

            // The call's return: that row is drawn again with what it now says; the others are kept.
            controller.Receive(ReplayDocument.Connected(workspace, With(recording, call, words, returned))); Settle();
            var after = Rows(window);
            Assert.Equal(withWords.Length, after.Length);
            Assert.DoesNotContain(late, after);
            Assert.All(withWords.Where(row => row != late), row => Assert.Contains(row, after));
            Assert.Contains(after.Except(withWords), row => Text(row).Contains("returned", StringComparison.Ordinal) && Text(row).StartsWith("Bash", StringComparison.Ordinal));
        }
        finally { window.Close(); }
    }

    /// <summary>
    /// Frictions: a greyed control says why. Latest at the latest moment (a recording, and a live window following live work); the
    /// microphone beside Approve, which this version does not have; Find selection in the Memory graph before anything is selected.
    /// </summary>
    [AvaloniaFact]
    public void GreyedLatestMicrophoneAndFindSelectionSayWhy()
    {
        var controller = new ReplayController(ReplayTests.Story());
        var window = App.CreateWindow(controller); window.Show(); Settle();
        try
        {
            var latest = Find<Button>(window, "LiveButton");
            Assert.True(ToolTip.GetShowOnDisabled(latest));
            controller.Seek(5); Settle();
            Assert.True(latest.IsEnabled);
            Assert.Contains("newer recorded events", ToolTip.GetTip(latest) as string, StringComparison.Ordinal);
            controller.Seek(controller.Document.LastSequence); Settle();
            Assert.False(latest.IsEnabled);
            Assert.Equal(MainWindow.AtLatestReason + "\nKey: End", ToolTip.GetTip(latest));

            var microphone = Find<Button>(window, "DictationButton");
            Assert.False(microphone.IsEnabled);
            Assert.Equal("Dictation", AutomationProperties.GetName(microphone));
            Assert.Equal(MainWindow.DictationUnavailable, AutomationProperties.GetHelpText(microphone));
            Assert.True(ToolTip.GetShowOnDisabled(microphone));
            Assert.Contains(MainWindow.DictationUnavailable, ToolTip.GetTip(microphone) as string, StringComparison.Ordinal);

            controller.SetView(ReplayView.Memory); Settle();
            Find<Button>(window, "MemoryLayoutGraph").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            var locate = Find<Button>(window, "MemoryGraphLocate");
            Assert.True(ToolTip.GetShowOnDisabled(locate));
            Assert.Equal(MemoryView.FindSelectionTip, ToolTip.GetTip(locate));
        }
        finally { window.Close(); }

        var connected = new ReplayController(ReplayTests.Story());
        connected.Connect("Controlled live test · no harness attached");
        var live = App.CreateWindow(connected); live.Show(); Settle();
        try
        {
            var latest = Find<Button>(live, "LiveButton");
            Assert.True(connected.FollowingLive);
            Assert.False(latest.IsEnabled);
            Assert.Equal(MainWindow.FollowingLiveReason + "\nKey: End", ToolTip.GetTip(latest));
        }
        finally { live.Close(); }
    }

    private static RecordedEvent[] With(RecordedEvent[] recording, params SceneEvent[] more)
    {
        var records = recording.ToList();
        foreach (var item in more)
        {
            var seq = records.Count + 1;
            var applied = SceneEventValidation.ValidatePayload(item);
            records.Add(new(item with { Seq = seq }, new("receipt-" + seq, item.Workspace, item.SourceId, seq),
                new(applied ? ProjectionDisposition.Applied : ProjectionDisposition.RawOnly, ExportStatus.NotApplicable, false)));
        }
        return records.ToArray();
    }

    /// <summary>The chat's rows: its bubbles, its tool calls and its file and check rows.</summary>
    private static Control[] Rows(Window window) => window.GetLogicalDescendants().OfType<Control>()
        .Where(row => row.Name is "ChatRow" or "ConversationToolCallRow" || row is Button && row.Classes.Contains("chat-system")).ToArray();

    private static string Text(Control row) => string.Join(" ", row.GetLogicalDescendants().OfType<TextBlock>().Select(text => text.Text));

    private static T Find<T>(Window window, string name) where T : Control =>
        window.GetLogicalDescendants().OfType<T>().First(control => control.Name == name);

    private static void Settle()
    {
        for (var pass = 0; pass < 3; pass++) { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
    }
}
