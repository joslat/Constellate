using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Constellate.Contracts;
using Constellate.Recorder.Hooks;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// A click follows the tab you are on (7 December 2026; the owner: "When we click an item in the graphic view it should show it
/// either in the Inspector or the Conversation (chat). This must depend on what tab is active"). The toolbar's "Click opens" and
/// its setting are gone. Every click selects the item, so the Inspector follows. With the Conversation tab showing and the
/// right-hand panel open, the chat goes to the row where the item begins, with an eased scroll and then a glow in the row's
/// author colour; with Less motion it jumps there with no glow. With the Inspector tab showing, or the panel folded, the chat
/// does not move. One recorded Claude Code session, built here; no model runs.
/// </summary>
public sealed class ClickFollowsTabTests
{
    private const string Workspace = "click-follows-tab";
    private const string Task = "task:22222222222222222222222222222222";
    private const string Session = "session:22222222222222222222222222222222";
    private const string Run = "standard-cli-click-follows-tab";
    private const string Native = "native-click";
    private const string Packet = "packet-1";
    private const string Assumed = "rule-r1";
    private const string Proposal = "rule-r2";
    private const string Unrelated = "summary-r1";
    private const string Check = "check-1";
    private static readonly DateTimeOffset Start = new(2026, 12, 7, 11, 0, 0, TimeSpan.Zero);
    private static readonly Guid FirstTurn = Guid.Parse("dddddddd-0000-0000-0000-000000000001");
    private static readonly Guid YourTurn = Guid.Parse("eeeeeeee-0000-0000-0000-000000000002");
    private static readonly Guid OverseerTurn = Guid.Parse("ffffffff-0000-0000-0000-000000000003");
    internal const string Brief = "Write the importer with its checkpoint, then run the recovery check.";
    internal const string Proposed = "Save each row and its checkpoint in one transaction.";
    internal const string FirstReply = "The importer is written, and I proposed a rule for its checkpoint.";
    internal const string FollowUp = "Run the recovery check again and tell me how many rows arrive.";
    internal const string LastReply = "The recovery check passes: 24 of 24 rows arrive.";
    private static readonly string FileId = "claude:" + ClaudeToolCalls.OwnedFileIdentity(Run, Native, "toolu_write") + ":sha256:" + new string('b', 64);
    private static readonly string FirstReplyId = "claude-reply:" + FirstTurn.ToString("N");
    private static readonly string LastReplyId = "claude-reply:" + YourTurn.ToString("N");

    /// <summary>
    /// The brief; the words while working; read_decision, whose return the mind host recorded between its frames; propose_revision,
    /// with the proposal recorded between its frames; a Write and its file; a check of that file; the reply; your follow-up with
    /// twenty-four words while working and its reply; an Overseer plan message. Two rules have no row in the chat: the assumption
    /// the session read and a summary rule no session touched.
    /// </summary>
    internal static RecordedEvent[] Recording()
    {
        var records = new List<RecordedEvent>();
        var ordinal = 0;
        void Add(SceneEvent item, bool? applied = null)
        {
            var seq = records.Count + 1;
            records.Add(new(item with { Seq = seq }, new("receipt-" + seq, Workspace, item.SourceId, seq),
                new(applied ?? true ? ProjectionDisposition.Applied : ProjectionDisposition.RawOnly, ExportStatus.NotApplicable, false)));
        }
        SceneEvent Event(string source, int second, string? session, HarnessId harness, SceneKind kind, object payload) =>
            new(0, source, Start.AddSeconds(second), Workspace, session, harness, kind, Observed.Observed, JsonSerializer.SerializeToElement(payload));
        void Frame(int second, SceneKind kind, string type, int? block = null, string? call = null, string? tool = null, string? subtype = null)
        {
            ordinal++;
            var cli = new Dictionary<string, object?>
            {
                ["protocol"] = "claude-code-stream-json-v1", ["run"] = Run, ["ordinal"] = ordinal, ["receivedAt"] = Start.AddSeconds(second),
                ["frameDigest"] = "sha256:" + ordinal.ToString("x").PadLeft(64, '0'), ["frameBytes"] = 160, ["type"] = type
            };
            if (subtype is not null) { cli["subtype"] = subtype; cli["nativeSessionId"] = Native; }
            if (block is not null) cli["blockIndex"] = block;
            if (call is not null) cli["toolCallId"] = call;
            if (tool is not null) cli["toolName"] = tool;
            Add(Event(SceneEventValidation.CliFrameSourceId(Run, ordinal, kind, block), second, Session, HarnessId.ClaudeCode, kind, new { Cli = cli }), false);
        }
        void Words(int second, Guid turn, string text)
        {
            var id = InterimWordsEvent.Identity(turn, ordinal + 1, 0);
            Add(Event(id, second, Session, HarnessId.ClaudeCode, SceneKind.InterimWordsObserved,
                new { Interaction = new { id, author = "claude-code", text, at = Start.AddSeconds(second) } }));
        }
        void Reply(int second, Guid turn, string text) => Add(Event("claude-reply:" + turn.ToString("N"), second, Session, HarnessId.ClaudeCode,
            SceneKind.TurnEnded, new { Interaction = new { id = "claude-reply:" + turn.ToString("N"), author = "claude-code", text, at = Start.AddSeconds(second) } }));
        void Rule(string source, string key, string revision, string text) => Add(Event(source, 0, null, HarnessId.Copilot, SceneKind.SettingsChanged, new
        {
            Decision = new { key, scope = "workspace" }, Revision = new { id = revision, text, basis = "agent-inferred", at = Start }
        }));

        Add(Event("fixture:settings", 0, null, HarnessId.Copilot, SceneKind.SettingsChanged, new { Workspace = new { id = Workspace, name = "Click follows the tab" } }));
        Rule("fixture:rule", "import.checkpoint", Assumed, "Checkpoint after each batch.");
        Rule("fixture:summary", "summary.format", Unrelated, "One line per batch.");
        Add(Event(TaskCreationEvent.Identity(Workspace, Task), 1, null, HarnessId.None, SceneKind.TaskCreated, new { Task = new { id = Task, goal = Brief } }));
        Add(Event("fixture:start", 2, Session, HarnessId.ClaudeCode, SceneKind.SessionStarted, new { role = "Coding", Task = new { id = Task } }));
        Frame(3, SceneKind.HarnessObserved, "system", subtype: "init");
        Words(4, FirstTurn, "I'll read the checkpoint rule first.");
        Frame(5, SceneKind.ToolCalled, "assistant", 0, "toolu_rule", ToolCallProjection.ReadDecision);
        Add(Event("fixture:delivery", 6, Session, HarnessId.ClaudeCode, SceneKind.ToolReturned, new
        {
            tool = "read_decision", key = "import.checkpoint", Packet = new { id = Packet }, Revision = new { id = Assumed }, basis = "tool returned"
        }));
        Frame(7, SceneKind.ToolReturned, "user", 0, "toolu_rule", ToolCallProjection.ReadDecision);
        Frame(8, SceneKind.ToolCalled, "assistant", 0, "toolu_propose", "mcp__constellate__propose_revision");
        Add(Event("fixture:proposal", 9, Session, HarnessId.ClaudeCode, SceneKind.InputNeeded, new
        {
            Decision = new { key = "import.checkpoint" }, Revision = new { id = Proposal, text = Proposed, state = "proposed" }, PROPOSED_BY = Session
        }));
        Frame(10, SceneKind.ToolReturned, "user", 0, "toolu_propose", "mcp__constellate__propose_revision");
        Frame(11, SceneKind.ToolCalled, "assistant", 0, "toolu_write", "Write");
        Frame(13, SceneKind.ToolReturned, "user", 0, "toolu_write", "Write");
        Add(Event(ClaudeToolCalls.FileObservationSource(ClaudeToolCalls.OwnedFileIdentity(Run, Native, "toolu_write")), 13, Session, HarnessId.ClaudeCode,
            SceneKind.FileWritten, new { Artifact = new { id = FileId, path = "src/ImportBatch.cs", digest = "sha256:" + new string('b', 64) } }));
        Add(Event("fixture:check", 14, null, HarnessId.ClaudeCode, SceneKind.CheckRecorded, new
        {
            Check = new { id = Check, faultRow = 17, boundary = "before", passed = false, rowCount = 23, missing = new[] { 17 }, at = Start.AddSeconds(14) },
            Artifact = new { id = FileId }
        }));
        Reply(20, FirstTurn, FirstReply);
        Frame(20, SceneKind.HarnessObserved, "result", subtype: "success");

        Command(60, YourTurn, FollowUp, null);
        // One words row per frame, as the recorder writes them: each has its own identity.
        for (var row = 1; row <= 24; row++)
        {
            ordinal++;
            Words(60 + row, YourTurn, "Row " + row + " of 24 arrived with its checkpoint.");
        }
        Reply(100, YourTurn, LastReply);
        var plan = new OverseerPlanFollowUp("plan-1", [2], "Write the exporter", [], Guid.Parse("9d1b6a2e-8c1f-4b9a-9a55-1f6e3c2b7d10"), true, 1);
        Command(130, OverseerTurn, plan.Prompt, plan);
        return records.ToArray();

        void Command(int second, Guid id, string text, OverseerPlanFollowUp? overseer)
        {
            var command = overseer is null ? (object)new { id, action = SessionCommandEvent.FollowUp, text }
                : new { id, action = SessionCommandEvent.FollowUp, text, OverseerPlan = overseer.ToPayload() };
            Add(Event(SessionCommandEvent.RequestSource(id), second, null, HarnessId.None, SceneKind.SessionCommandRequested,
                new { Task = new { id = Task }, Session = new { id = Session }, Command = command }));
            ordinal++;
            Add(Event(SessionCommandEvent.ObservationSource(id, SessionCommandEvent.InputEcho), second + 1, Session, HarnessId.ClaudeCode,
                SceneKind.SessionCommandObserved, new
                {
                    Command = new { id, fact = SessionCommandEvent.InputEcho },
                    Native = new { session = Native, ordinal, digest = "sha256:" + new string('c', 64) }
                }));
        }
    }

    /// <summary>
    /// Each kind of mark, clicked with the Conversation tab showing and the panel open, takes the chat to the row where it begins
    /// and outlines it: a file at its Write call, a check at its recorded row, a delivery at the read_decision call it was
    /// returned in, a reply, your message and an Overseer message at their bubbles, the session at its brief, a rule revision at
    /// the propose_revision call. A rule with no row leaves the chat where it is and says so at its top. The tab stays the
    /// Conversation and the selection follows every click. With the Inspector tab showing, a click opens the Inspector as before;
    /// with the panel folded, the chat does not move.
    /// </summary>
    [AvaloniaFact]
    public void EachKindOfMarkTakesTheChatToWhereItBeginsOnlyWithTheConversationShowingAndThePanelOpen()
    {
        var (window, controller) = Open(lessMotion: true);
        try
        {
            var scene = controller.Scene;
            var calls = controller.ToolCalls.For(Session);
            string CallOf(string tool) => calls.Single(call => ToolCallProjection.Label(call.Tool, null) == tool).Id;
            var yours = scene.SessionCommands.Values.Single(command => command.OverseerPlan is null).Source;
            var overseer = scene.SessionCommands.Values.Single(command => command.OverseerPlan is not null).Source;
            Assert.Equal(FileId, Assert.Single(scene.Artifacts).Key);
            Assert.Contains(scene.Deliveries, delivery => delivery.Packet == Packet);
            Assert.Equal(Session, scene.Rules[Proposal].Proposer);

            var cases = new (string What, string Id, ReplaySelectionKind Kind, SceneKind? Observation, string? Command, (SceneKind, string) Row, string Shows)[]
            {
                ("the file", FileId, ReplaySelectionKind.LedgerItem, SceneKind.FileWritten, null, (SceneKind.ToolCalled, CallOf("Write")), "Write ImportBatch.cs"),
                ("the check", Check, ReplaySelectionKind.LedgerItem, SceneKind.CheckRecorded, null, (SceneKind.CheckRecorded, Check), "Failed"),
                ("the delivery", Packet, ReplaySelectionKind.LedgerItem, null, null, (SceneKind.ToolCalled, CallOf("read_decision")), "read_decision"),
                ("the reply", LastReplyId, ReplaySelectionKind.RecordedTurn, null, null, (SceneKind.TurnEnded, LastReplyId), LastReply),
                ("your message", Session, ReplaySelectionKind.LedgerItem, null, yours, (SceneKind.SessionCommandRequested, yours), FollowUp),
                ("the Overseer's message", Session, ReplaySelectionKind.LedgerItem, null, overseer, (SceneKind.SessionCommandRequested, overseer), "Write the exporter"),
                ("the session", Session, ReplaySelectionKind.LedgerItem, SceneKind.SessionStarted, null, (SceneKind.TaskCreated, Task), Brief),
                ("the proposed rule revision", Proposal, ReplaySelectionKind.LedgerItem, null, null, (SceneKind.ToolCalled, CallOf("propose_revision")), "propose_revision"),
                ("the first reply", FirstReplyId, ReplaySelectionKind.RecordedTurn, null, null, (SceneKind.TurnEnded, FirstReplyId), FirstReply)
            };
            foreach (var item in cases)
            {
                controller.SelectVisual(item.Id, item.Kind, item.Observation, command: item.Command);
                Settle();
                Assert.Equal(InspectorTab.Conversation, controller.Tab);
                Assert.Equal(item.Id, controller.Selection);
                Assert.Equal((Session, item.Row), (controller.ConversationSelection!.Value.Session, controller.ConversationSelection.Value.Row!.Value));
                var row = Selected(window);
                Assert.Contains(row.GetLogicalDescendants().OfType<TextBlock>().Select(text => text.Text ?? "")
                    .Concat(row is Button { Content: TextBlock link } ? [link.Text ?? ""] : []), text => text.Contains(item.Shows, StringComparison.Ordinal));
                // Less motion: the chat is at the row at once, the row's top a quarter of the way down, or as far as the chat goes.
                Assert.Equal(Destination(window, row), Scroll(window).Offset.Y, 1);
                Assert.False(window.ChatScrolling);
                Assert.Empty(Named(window, "ConversationNoRow"));
            }

            // A rule with no row in this chat: the chat does not move, and says so at its top; the Inspector has it.
            var before = (controller.ConversationSelection, Scroll(window).Offset.Y);
            controller.SelectVisual(Unrelated, ReplaySelectionKind.LedgerItem, null);
            Settle();
            Assert.Equal((InspectorTab.Conversation, Unrelated), (controller.Tab, controller.Selection));
            Assert.Equal(before, (controller.ConversationSelection, Scroll(window).Offset.Y));
            Assert.Equal("No row in this chat for Rule · summary.format; it is in the Inspector", Assert.Single(Named(window, "ConversationNoRow")));
            // The assumption the session read has no row of its own either.
            controller.SelectVisual(Assumed, ReplaySelectionKind.LedgerItem, null);
            Settle();
            Assert.Equal("No row in this chat for Rule · import.checkpoint; it is in the Inspector", Assert.Single(Named(window, "ConversationNoRow")));

            // The Inspector tab showing: a click opens the Inspector, as it always has, and the chat does not move.
            controller.SetTab(InspectorTab.Inspector);
            var conversation = controller.ConversationSelection;
            controller.SelectVisual(FileId, ReplaySelectionKind.LedgerItem, SceneKind.FileWritten);
            Settle();
            Assert.Equal((InspectorTab.Inspector, FileId, conversation), (controller.Tab, controller.Selection, controller.ConversationSelection));

            // The panel folded, the Conversation tab chosen: the selection follows; the chat does not move.
            controller.SetTab(InspectorTab.Conversation);
            Settle();
            AppSettingsTests.Click(Find<Button>(window, "ToggleInspectorRail"));
            Assert.False(Find<Border>(window, "InspectorPanel").IsVisible && Find<Border>(window, "InspectorRail").Bounds.Width > 60);
            conversation = controller.ConversationSelection;
            controller.SelectVisual(Check, ReplaySelectionKind.LedgerItem, SceneKind.CheckRecorded);
            Settle();
            Assert.Equal((InspectorTab.Conversation, Check, conversation), (controller.Tab, controller.Selection, controller.ConversationSelection));
            Assert.Null(controller.ConversationMissing);
            Assert.False(window.ChatScrolling);
            AppSettingsTests.Click(Find<Button>(window, "ToggleInspectorRail"));

            // The reverse still holds: choosing a row in the chat selects its mark, in the Inspector.
            controller.SelectVisual(Check, ReplaySelectionKind.LedgerItem, SceneKind.CheckRecorded);
            Settle();
            var checkRow = Assert.IsType<Button>(Selected(window));
            checkRow.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Settle();
            Assert.Equal((InspectorTab.Inspector, Check, (SceneKind?)SceneKind.CheckRecorded), (controller.Tab, controller.Selection, controller.SelectedLedgerObservation));
        }
        finally { window.Close(); }
    }

    /// <summary>
    /// The views route their clicks the same way: a press on the file in the Workspace graph, on the reply in the Timeline and on
    /// a node in the Memory graph each take the chat to its row with the Conversation showing; the Memory view's rule list does
    /// too, and a rule with no row says so. With the Inspector showing, the Memory graph keeps its own read-only selection.
    /// </summary>
    [AvaloniaFact]
    public void APressOnAMarkInTheWorkspaceTheTimelineOrMemoryRoutesByTheTab()
    {
        var (window, controller) = Open(lessMotion: true);
        try
        {
            var write = controller.ToolCalls.For(Session).Single(call => call.Tool == "Write").Id;
            var propose = controller.ToolCalls.For(Session).Single(call => call.Tool == "mcp__constellate__propose_revision").Id;

            // The Workspace opens on its tasks; its graph is the Activity.
            controller.SetView(ReplayView.Workspace);
            Settle();
            AppSettingsTests.Click(Find<Button>(window, "WorkspaceActivity"));
            var canvas = Find<WorkspaceCanvas>(window, "WorkspaceCanvas");
            Press(window, canvas, canvas.PositionOf(FileId) ?? throw new InvalidOperationException("The file is not drawn on the Workspace: " +
                string.Join(", ", canvas.VisibleNodeIds)));
            Assert.Equal((InspectorTab.Conversation, FileId, (SceneKind.ToolCalled, write)),
                (controller.Tab, controller.Selection, controller.ConversationSelection!.Value.Row!.Value));

            controller.SetView(ReplayView.Timeline);
            Settle();
            var timeline = window.GetLogicalDescendants().OfType<TimelineCanvas>().Single();
            Press(window, timeline, timeline.PositionOf(FirstReplyId) ?? throw new InvalidOperationException("The reply is not drawn on the Timeline."));
            Assert.Equal((InspectorTab.Conversation, FirstReplyId, (SceneKind.TurnEnded, FirstReplyId)),
                (controller.Tab, controller.Selection, controller.ConversationSelection!.Value.Row!.Value));

            controller.SetView(ReplayView.Memory);
            Settle();
            // The rule list: the decision's current revision is the assumption, which has no row in this chat.
            var decision = window.GetLogicalDescendants().OfType<Button>().First(button => Equals(button.Tag, "import.checkpoint"));
            AppSettingsTests.Click(decision);
            Assert.Equal((InspectorTab.Conversation, Assumed), (controller.Tab, controller.Selection));
            Assert.Equal("No row in this chat for Rule · import.checkpoint; it is in the Inspector", Assert.Single(Named(window, "ConversationNoRow")));
            // The graph: the proposed revision is at its propose_revision call.
            AppSettingsTests.Click(Find<Button>(window, "MemoryLayoutGraph"));
            var graph = window.GetLogicalDescendants().OfType<MemoryGraphCanvas>().Single(item => item.Name != "BuildHistoryCanvas");
            // The card of the revision chosen in the list stands over part of the graph: closed, the graph is clear to press.
            if (Find<Border>(window, "MemoryGraphCard").IsVisible) AppSettingsTests.Click(Find<Button>(window, "MemoryGraphCloseCard"));
            // A node whose own place is not under another node's, so the press is on it.
            var candidates = new (MemoryGraphKey Key, string Id, (SceneKind, string) Row)[]
            {
                (new(MemoryGraphKind.Artifact, FileId), FileId, (SceneKind.ToolCalled, write)),
                (new(MemoryGraphKind.Revision, Proposal), Proposal, (SceneKind.ToolCalled, propose)),
                (new(MemoryGraphKind.Session, Session), Session, (SceneKind.TaskCreated, Task))
            };
            // On the graph itself, not under one of the view's own panels, and not under another node.
            bool Pressable(MemoryGraphKey node) => graph.PositionOf(node) is { } at && graph.HitAt(at).Node == node &&
                window.InputHitTest(graph.TranslatePoint(at, window)!.Value) is Visual hit && (ReferenceEquals(hit, graph) || hit.FindAncestorOfType<MemoryGraphCanvas>() == graph);
            var (key, id, expected) = candidates.First(item => Pressable(item.Key));
            var place = graph.PositionOf(key)!.Value;
            Press(window, graph, place);
            Assert.True(key == Find<MemoryView>(window, "LedgerMemoryView").CurrentGraphSelection.Node, "Pressed " + key + " at " + place + "; selected " +
                Find<MemoryView>(window, "LedgerMemoryView").CurrentGraphSelection.Node + "; now there: " + graph.HitAt(place).Node + "; " +
                string.Join(", ", candidates.Select(item => item.Key + " at " + graph.PositionOf(item.Key))));
            Assert.Equal((InspectorTab.Conversation, id, expected),
                (controller.Tab, controller.Selection, controller.ConversationSelection!.Value.Row!.Value));

            // With the Inspector tab showing, the Memory graph keeps its own read-only selection, as it always has.
            controller.SetTab(InspectorTab.Inspector);
            Settle();
            if (Find<Border>(window, "MemoryGraphCard").IsVisible) AppSettingsTests.Click(Find<Button>(window, "MemoryGraphCloseCard"));
            var other = candidates.First(item => item.Key != key && Pressable(item.Key));
            Press(window, graph, graph.PositionOf(other.Key)!.Value);
            Assert.Equal(other.Key, Find<MemoryView>(window, "LedgerMemoryView").CurrentGraphSelection.Node);
            Assert.Equal((InspectorTab.Inspector, id), (controller.Tab, controller.Selection));
        }
        finally { window.Close(); }
    }

    /// <summary>
    /// The scroll's curve: from the top of the chat to your message, the offsets sampled over time rise without turning back,
    /// slowly at both ends and fastest in the middle, over 450 to 650 ms, and end with the row's top a quarter of the way down.
    /// Then the row glows in your green: it fades in, holds and fades out in about 1.2 s, under the outline, which stays. A
    /// second click during a scroll turns it from where it is, with no jump, and it ends at the new row. Rendered mid-way and with
    /// the glow at its height.
    /// </summary>
    [AvaloniaFact]
    public async Task TheScrollEasesInAndOutEndsAtTheRowGlowsAndTurnsOnASecondClick()
    {
        var (window, controller) = Open(lessMotion: false);
        try
        {
            await QuietAsync(window);
            var now = TimeSpan.FromSeconds(10);
            window.ChatClockForTests = () => now;
            var scroll = Scroll(window);
            scroll.Offset = default;
            Settle();
            var yours = controller.Scene.SessionCommands.Values.Single(command => command.OverseerPlan is null).Source;

            controller.SelectVisual(Session, ReplaySelectionKind.LedgerItem, null, command: yours);
            Settle();
            Assert.True(window.ChatScrolling);
            var row = Selected(window);
            var destination = Destination(window, row);
            Assert.True(destination > 200, "Your message is not far enough down the chat to scroll to it: " + destination);
            var duration = ChatScrollMotion.DurationFor(destination);
            Assert.InRange(duration.TotalMilliseconds, 450, 650);
            var samples = new List<double> { scroll.Offset.Y };
            var start = now;
            for (var step = 1; step <= 20; step++)
            {
                now = start + duration * step / 20;
                window.AdvanceChatMotion();
                samples.Add(scroll.Offset.Y);
                if (step == 10)
                {
                    // Mid-way the row is the chat's current one; its outline waits for the end of the scroll.
                    Assert.Equal(new Thickness(1), ((Border)Selected(window)).BorderThickness);
                    Render(window, "chat-scroll-mid-way-1440x900.png");
                }
            }
            var deltas = samples.Zip(samples.Skip(1), (a, b) => b - a).ToArray();
            Assert.All(deltas, delta => Assert.True(delta >= -0.01, "The scroll turned back: " + string.Join(", ", deltas)));
            var middle = deltas[8..12].Max();
            Assert.True(deltas[0] < middle / 3 && deltas[^1] < middle / 3, "The scroll is not slow at its ends: " + string.Join(", ", deltas));
            Assert.Equal(destination, scroll.Offset.Y, 1);
            Assert.False(window.ChatScrolling);
            Settle();
            var top = row.TranslatePoint(default, scroll)!.Value.Y;
            Assert.True(Math.Abs(top - scroll.Viewport.Height * MainWindow.ChatRowPlace) <= 2, $"The row's top is at {top} in a chat of {scroll.Viewport.Height} " +
                $"at {scroll.Offset.Y} of {scroll.ScrollBarMaximum.Y}; in its content at {row.TranslatePoint(default, (Visual)scroll.Content!)!.Value.Y}.");

            // The glow: in your green, fading in, holding, fading out; the outline stays.
            Assert.Contains("chat-you", row.Classes);
            var glows = new List<double>();
            foreach (var ms in new[] { 0, 120, 300, 500, 700, 900, 1100, 1250 })
            {
                now = start + duration + TimeSpan.FromMilliseconds(ms);
                window.AdvanceChatMotion();
                glows.Add(window.ChatGlowStrength);
                if (ms == 500)
                {
                    var glow = Assert.IsType<DropShadowEffect>(Selected(window).Effect);
                    Assert.Equal(((ISolidColorBrush)Night.Green).Color, glow.Color);
                    Assert.Equal(1, glow.Opacity, 3);
                    Render(window, "chat-scroll-end-with-glow-1440x900.png");
                }
            }
            Assert.Equal(0, glows[0], 3);
            Assert.InRange(glows[1], 0.05, 0.95);
            Assert.Equal(1, glows[2], 3);
            Assert.Equal(1, glows[3], 3);
            Assert.True(glows[5] < 1 && glows[6] < glows[5]);
            Assert.Equal(0, glows[^1], 3);
            Assert.Null(Selected(window).Effect);
            Assert.Contains("conversation-selected", Selected(window).Classes);
            Assert.Equal(new Thickness(2), ((Border)Selected(window)).BorderThickness);

            // A second click during a scroll: back to the top first, then on to the last reply, and half-way the session.
            scroll.Offset = default;
            Settle();
            controller.SelectVisual(LastReplyId, ReplaySelectionKind.RecordedTurn, null);
            Settle();
            start = now;
            var far = ChatScrollMotion.DurationFor(Destination(window, Selected(window)));
            var frame = TimeSpan.FromMilliseconds(16);
            now = start + far / 2 - frame;
            window.AdvanceChatMotion();
            var earlier = scroll.Offset.Y;
            now += frame;
            window.AdvanceChatMotion();
            var before = scroll.Offset.Y;
            Assert.True(before > earlier && window.ChatScrolling);
            controller.SelectVisual(FirstReplyId, ReplaySelectionKind.RecordedTurn, null);
            Settle();
            // No jump: the new curve starts where the chat is, at the speed it had, and turns from there.
            Assert.Equal(before, scroll.Offset.Y, 1);
            now += frame;
            window.AdvanceChatMotion();
            var speedBefore = before - earlier;
            var speedAfter = scroll.Offset.Y - before;
            Assert.True(Math.Abs(speedAfter - speedBefore) <= Math.Abs(speedBefore) * 0.25 + 2,
                "The turn jumped: " + earlier + ", " + before + ", then " + scroll.Offset.Y);
            now += ChatScrollMotion.Longest;
            window.AdvanceChatMotion();
            Assert.False(window.ChatScrolling);
            Assert.Equal(Destination(window, Selected(window)), scroll.Offset.Y, 1);
            Assert.Equal((SceneKind.TurnEnded, FirstReplyId), controller.ConversationSelection!.Value.Row!.Value);
        }
        finally { window.Close(); }
    }

    /// <summary>
    /// In a window that follows live work, new events arrive while the chat is on its way to a row, and the window draws the chat
    /// again: before the scroll has started and half-way through it. The outline and the glow still wait for the end of the
    /// scroll, and then show once: the outline, and the glow in your green. The window stays live throughout.
    /// </summary>
    [AvaloniaFact]
    public async Task InALiveWindowTheOutlineWaitsForTheScrollWhileNewEventsArrive()
    {
        var records = Recording().ToList();
        var controller = new ReplayController(ReplayDocument.Connected(Workspace, records.ToArray()));
        controller.Connect("controlled live workspace");
        controller.SetView(ReplayView.Timeline);
        var window = new MainWindow(controller, null, new AppSettings(null, _ => null)) { Width = 1440, Height = 900 };
        window.Show();
        try
        {
            Settle();
            Find<CheckBox>(window, "ReducedMotion").IsChecked = false;
            controller.SetTab(InspectorTab.Conversation);
            await QuietAsync(window);
            Assert.True(controller.FollowingLive);
            var now = TimeSpan.FromSeconds(10);
            window.ChatClockForTests = () => now;
            var scroll = Scroll(window);
            scroll.Offset = default;
            Settle();
            var yours = controller.Scene.SessionCommands.Values.Single(command => command.OverseerPlan is null).Source;

            // Events arrive before the scroll has started: the rows are drawn again, the clicked one without its outline.
            controller.SelectVisual(Session, ReplaySelectionKind.LedgerItem, null, command: yours);
            var drawn = Selected(window);
            Arrive();
            Assert.NotSame(drawn, Selected(window));
            Assert.Equal(new Thickness(1), ((Border)Selected(window)).BorderThickness);
            Settle();
            Assert.True(window.ChatScrolling);
            Assert.Equal(new Thickness(1), ((Border)Selected(window)).BorderThickness);
            var duration = ChatScrollMotion.DurationFor(Destination(window, Selected(window)));
            var start = now;

            // And half-way: drawn again, and still no outline and no glow.
            now = start + duration / 2;
            window.AdvanceChatMotion();
            drawn = Selected(window);
            Arrive();
            Settle();
            Assert.NotSame(drawn, Selected(window));
            Assert.True(window.ChatScrolling);
            Assert.Equal(new Thickness(1), ((Border)Selected(window)).BorderThickness);
            Assert.Equal(0, window.ChatGlowStrength);
            Assert.Null(Selected(window).Effect);

            // The end of the scroll: the outline, once, and then the glow in your green.
            now = start + duration;
            window.AdvanceChatMotion();
            Assert.False(window.ChatScrolling);
            Assert.Equal(Destination(window, Selected(window)), scroll.Offset.Y, 1);
            Assert.Equal(new Thickness(2), ((Border)Selected(window)).BorderThickness);
            now += TimeSpan.FromMilliseconds(500);
            window.AdvanceChatMotion();
            Assert.Equal(1, window.ChatGlowStrength, 3);
            Assert.Equal(((ISolidColorBrush)Night.Green).Color, Assert.IsType<DropShadowEffect>(Selected(window).Effect).Color);
            Assert.True(controller.FollowingLive);
            Assert.Equal(records[^1].Event.Seq, controller.Scene.Seq);
        }
        finally { window.Close(); }

        // One more recorded event reaches the live window: a usage reading, which draws no row in the chat.
        void Arrive()
        {
            var seq = records.Count + 1;
            var item = new SceneEvent(seq, "fixture:usage-" + seq, Start.AddSeconds(140 + seq), Workspace, Session, HarnessId.ClaudeCode,
                SceneKind.UsageRead, Observed.Observed, JsonSerializer.SerializeToElement(new { notReported = true }));
            records.Add(new(item, new("receipt-" + seq, Workspace, item.SourceId, seq),
                new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false)));
            controller.Receive(ReplayDocument.Connected(Workspace, records.ToArray()));
        }
    }

    /// <summary>Less motion: the chat jumps to the row with no scroll and no glow; the outline shows all the same.</summary>
    [AvaloniaFact]
    public void LessMotionJumpsToTheRowWithNoGlow()
    {
        var (window, controller) = Open(lessMotion: true);
        try
        {
            var now = TimeSpan.FromSeconds(10);
            window.ChatClockForTests = () => now;
            controller.SelectVisual(LastReplyId, ReplaySelectionKind.RecordedTurn, null);
            Settle();
            var row = Selected(window);
            Assert.False(window.ChatScrolling);
            Assert.True(Scroll(window).Offset.Y > 0);
            Assert.Equal(Destination(window, row), Scroll(window).Offset.Y, 1);
            foreach (var ms in new[] { 0, 300, 600 })
            {
                now += TimeSpan.FromMilliseconds(ms);
                window.AdvanceChatMotion();
                Assert.Equal(0, window.ChatGlowStrength);
                Assert.Null(Selected(window).Effect);
            }
            Assert.Same(Night.Text, ((Border)row).BorderBrush);
            Assert.Equal(new Thickness(2), ((Border)row).BorderThickness);
        }
        finally { window.Close(); }
    }

    /// <summary>A bubble's context menu copies its words exactly as recorded.</summary>
    [AvaloniaFact]
    public async Task ABubblesContextMenuCopiesItsWordsExactly()
    {
        var (window, controller) = Open(lessMotion: true);
        try
        {
            controller.SelectVisual(FirstReplyId, ReplaySelectionKind.RecordedTurn, null);
            Settle();
            var bubble = Assert.IsType<Border>(Selected(window));
            var copy = Assert.Single(bubble.ContextMenu!.Items.OfType<MenuItem>());
            Assert.Equal(("CopyChatText", "Copy text"), (copy.Name, copy.Header as string));
            copy.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
            await window.ChatCopy;
            Assert.Equal(FirstReply, await Avalonia.Input.Platform.ClipboardExtensions.TryGetTextAsync(window.Clipboard!));
        }
        finally { window.Close(); }
    }

    private static (MainWindow Window, ReplayController Controller) Open(bool lessMotion)
    {
        var controller = new ReplayController(ReplayDocument.Connected(Workspace, Recording()));
        controller.Seek(controller.Document.LastSequence);
        controller.SetView(ReplayView.Timeline);
        var window = new MainWindow(controller, null, new AppSettings(null, _ => null)) { Width = 1440, Height = 900 };
        window.Show();
        Settle();
        Find<CheckBox>(window, "ReducedMotion").IsChecked = lessMotion;
        controller.SetTab(InspectorTab.Conversation);
        Settle();
        Assert.Equal(Session, Assert.Single(controller.Scene.Sessions).Key);
        return (window, controller);
    }

    /// <summary>Lets the window's own opening motion finish, so the chat's layout stands still while the scroll is sampled.</summary>
    private static async Task QuietAsync(Window window)
    {
        for (var pass = 0; pass < 30; pass++)
        {
            Settle();
            await System.Threading.Tasks.Task.Delay(25, TestContext.Current.CancellationToken);
        }
        Settle();
    }

    private static void Press(Window window, Control view, Point at)
    {
        var point = view.TranslatePoint(at, window)!.Value;
        window.MouseMove(point);
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        Settle();
    }

    private static ScrollViewer Scroll(Window window) => Find<ScrollViewer>(window, "ContextDetailsScroll");

    /// <summary>Where the chat should stand for this row: its top a quarter of the way down, within the chat's extent.</summary>
    private static double Destination(Window window, Control row)
    {
        var scroll = Scroll(window);
        var content = (Layoutable)scroll.Content!;
        var top = row.TranslatePoint(default, content)!.Value.Y + content.Margin.Top;
        return Math.Clamp(top - scroll.Viewport.Height * MainWindow.ChatRowPlace, 0, Math.Max(0, scroll.ScrollBarMaximum.Y));
    }

    private static Control Selected(Window window) =>
        Assert.Single(window.GetLogicalDescendants().OfType<Control>(), row => row.Classes.Contains("conversation-selected"));

    private static string?[] Named(Window window, string name) =>
        window.GetLogicalDescendants().OfType<TextBlock>().Where(block => block.Name == name).Select(block => block.Text).ToArray();

    private static T Find<T>(Window window, string name) where T : Control => AppSettingsTests.Find<T>(window, name);

    private static void Settle() => AppSettingsTests.Settle();

    /// <summary>A headless frame for a person to look at; no desktop window is opened.</summary>
    internal static void Render(Window window, string name)
    {
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
        using var frame = window.CaptureRenderedFrame();
        Assert.NotNull(frame);
        var folder = Environment.GetEnvironmentVariable("CONSTELLATE_RENDER_DIR") is { Length: > 0 } chosen
            ? chosen : Path.Combine(AppContext.BaseDirectory, "Rendered", "click-comfort");
        Directory.CreateDirectory(folder);
        frame.Save(Path.Combine(folder, name), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }
}
