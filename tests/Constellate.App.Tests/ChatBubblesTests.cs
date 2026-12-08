using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Constellate.Contracts;
using Constellate.Recorder.Hooks;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// The Conversation reads as a chat (the owner, 7 December: "can we put the chat from claude aligned to the left? ... our messages
/// also slight different color and aligned to the right? same with the overseer ... something that makes it obvious"), and shows
/// what Claude Code wrote while it worked, between its tool calls, as recorded. A recording made before those words were recorded
/// shows none.
/// </summary>
public sealed class ChatBubblesTests
{
    private const string Workspace = "chat-bubbles";
    private const string Task = "task:11111111111111111111111111111111";
    private const string Session = "session:11111111111111111111111111111111";
    private const string Run = "standard-cli-chat-bubbles";
    private const string Native = "native-chat";
    private static readonly DateTimeOffset Start = new(2026, 12, 7, 9, 10, 0, TimeSpan.Zero);
    private static readonly Guid BriefTurn = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly Guid FollowTurn = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");
    private static readonly Guid CheckTurn = Guid.Parse("cccccccc-0000-0000-0000-000000000003");
    internal const string Brief = "Build the recipe finder: one HTML page and plain JavaScript modules. Write the plan to PLAN.md first.";
    internal const string FirstReply = "I wrote the plan to `PLAN.md` (five steps) and proposed two of the four shared-memory items. I didn't write any code.";
    internal const string FollowUp = "Take step 1 of PLAN.md and tick it.";
    internal const string SecondReply = "Step 1 is written and ticked in `PLAN.md`. The graph module loads the recipe data, with its unit test.";
    internal const string ThirdReply = "The project is built with Relate: the recipes and ingredients live in a Relate graph, queried with Cypher.";
    internal static readonly string[] Said =
    [
        "I'll read the workspace rules first, then write the plan.",
        "Two rules apply: the project is built with Relate, and this task uses plain JavaScript modules. Writing the plan now.",
        "Step 1 is the graph module. I'll write it with its unit test.",
        "The module is written. Running its unit test."
    ];

    /// <summary>
    /// One recorded Claude Code session: the brief; the words it wrote while it worked, its tool calls and a file; its reply; your
    /// follow-up; an Overseer rule check sent on the owner's behalf. Without <paramref name="words"/>, as recorded before 7 December.
    /// </summary>
    internal static RecordedEvent[] Recording(bool words = true, string brief = Brief, string followUp = FollowUp, string firstReply = FirstReply)
    {
        var records = new List<RecordedEvent>();
        var ordinal = 0;
        void Add(SceneEvent item)
        {
            var seq = records.Count + 1;
            var applied = SceneEventValidation.ValidatePayload(item);
            records.Add(new(item with { Seq = seq }, new("receipt-" + seq, Workspace, item.SourceId, seq),
                new(applied ? ProjectionDisposition.Applied : ProjectionDisposition.RawOnly, ExportStatus.NotApplicable, false)));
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
            Add(Event(SceneEventValidation.CliFrameSourceId(Run, ordinal, kind, block), second, Session, HarnessId.ClaudeCode, kind, new { Cli = cli }));
        }
        // What the recorder writes for a text block of a message: its identity names the turn, the frame and the block.
        void Words(int second, Guid turn, string text)
        {
            if (!words) return;
            var id = InterimWordsEvent.Identity(turn, ordinal + 1, 0);
            Add(Event(id, second, Session, HarnessId.ClaudeCode, SceneKind.InterimWordsObserved,
                new { Interaction = new { id, author = "claude-code", text, at = Start.AddSeconds(second) } }));
        }
        void Reply(int second, Guid turn, string text) => Add(Event("claude-reply:" + turn.ToString("N"), second, Session, HarnessId.ClaudeCode,
            SceneKind.TurnEnded, new { Interaction = new { id = "claude-reply:" + turn.ToString("N"), author = "claude-code", text, at = Start.AddSeconds(second) } }));
        void Command(int second, Guid id, string text, object? overseer = null)
        {
            var command = overseer is null ? (object)new { id, action = SessionCommandEvent.FollowUp, text }
                : new { id, action = SessionCommandEvent.FollowUp, text, Overseer = overseer };
            Add(Event(SessionCommandEvent.RequestSource(id), second, null, HarnessId.None, SceneKind.SessionCommandRequested,
                new { Task = new { id = Task }, Session = new { id = Session }, Command = command }));
            ordinal++;
            foreach (var fact in new[] { SessionCommandEvent.InputEcho, SessionCommandEvent.TurnSucceeded })
                Add(Event(SessionCommandEvent.ObservationSource(id, fact), second + (fact == SessionCommandEvent.InputEcho ? 1 : 40), Session,
                    HarnessId.ClaudeCode, SceneKind.SessionCommandObserved, new
                    {
                        Command = new { id, fact },
                        Native = new { session = Native, ordinal = ordinal + (fact == SessionCommandEvent.InputEcho ? 0 : 20), digest = "sha256:" + new string('c', 64) }
                    }));
        }

        Add(Event("fixture:settings", 0, null, HarnessId.Copilot, SceneKind.SettingsChanged, new { Workspace = new { id = Workspace, name = "Recipe finder" } }));
        Add(Event(TaskCreationEvent.Identity(Workspace, Task), 1, null, HarnessId.None, SceneKind.TaskCreated, new { Task = new { id = Task, goal = brief } }));
        Add(Event("fixture:start", 2, Session, HarnessId.ClaudeCode, SceneKind.SessionStarted, new { role = "Coding", Task = new { id = Task } }));
        Frame(3, SceneKind.HarnessObserved, "system", subtype: "init");
        Words(5, BriefTurn, Said[0]);
        Frame(6, SceneKind.ToolCalled, "assistant", 0, "toolu_rules", "mcp__constellate__list_decisions");
        Frame(7, SceneKind.ToolReturned, "user", 0, "toolu_rules", "mcp__constellate__list_decisions");
        Words(8, BriefTurn, Said[1]);
        Frame(9, SceneKind.ToolCalled, "assistant", 0, "toolu_write", "Write");
        Frame(11, SceneKind.ToolReturned, "user", 0, "toolu_write", "Write");
        var file = ClaudeToolCalls.OwnedFileIdentity(Run, Native, "toolu_write");
        Add(Event(ClaudeToolCalls.FileObservationSource(file), 11, Session, HarnessId.ClaudeCode, SceneKind.FileWritten, new
        {
            Artifact = new { id = "claude:" + file + ":sha256:" + new string('b', 64), path = "PLAN.md", digest = "sha256:" + new string('b', 64) }
        }));
        Reply(20, BriefTurn, firstReply);
        Frame(20, SceneKind.HarnessObserved, "result", subtype: "success");

        Command(60, FollowTurn, followUp);
        Words(63, FollowTurn, Said[2]);
        Frame(64, SceneKind.ToolCalled, "assistant", 0, "toolu_graph", "Write");
        Frame(66, SceneKind.ToolReturned, "user", 0, "toolu_graph", "Write");
        Words(69, FollowTurn, Said[3]);
        Frame(70, SceneKind.ToolCalled, "assistant", 0, "toolu_bash", "Bash");
        Frame(80, SceneKind.ToolReturned, "user", 0, "toolu_bash", "Bash");
        Reply(100, FollowTurn, SecondReply);

        var grant = new { key = "rule-built-with-relate", revision = "rule-r1", earlierPacket = "packet-1", initialization = "init-1" };
        Command(130, CheckTurn, new OverseerRuleRead(grant.key, grant.revision, grant.earlierPacket, grant.initialization).Prompt, grant);
        Frame(133, SceneKind.ToolCalled, "assistant", 0, "toolu_read", ToolCallProjection.ReadDecision);
        Frame(134, SceneKind.ToolReturned, "user", 0, "toolu_read", ToolCallProjection.ReadDecision);
        Reply(160, CheckTurn, ThirdReply);
        return records.ToArray();
    }

    [Fact]
    public void TheSceneKeepsEachSessionsWordsWhileWorkingInOrderAndTheWordsLaneKeepsOnlyReplies()
    {
        var document = ReplayDocument.Connected(Workspace, Recording());
        var scene = document.At(document.LastSequence);
        Assert.Equal(Said, scene.InterimWords.Select(words => words.Text));
        Assert.All(scene.InterimWords, words => Assert.Equal((Session, "claude-code"), (words.Session, words.Author)));
        Assert.Equal(scene.InterimWords.Select(words => words.Sequence).Order(), scene.InterimWords.Select(words => words.Sequence));
        Assert.All(scene.InterimWords, words => Assert.True(InterimWordsEvent.IsIdentity(words.Id)));
        // The Timeline's words lane draws scene.Words: the three replies, never the words said while working.
        Assert.Equal(new[] { FirstReply, SecondReply, ThirdReply }, scene.Words.Values.Select(words => words.Text));
        Assert.Equal(3, TimelineProjection.Create(document, scene).Marks.Count(mark => mark.Kind == TimelineMarkKind.Words));
        // Earlier in the turn only the words said by then.
        var early = document.At(scene.InterimWords[1].Sequence - 1);
        Assert.Equal(new[] { Said[0] }, early.InterimWords.Select(words => words.Text));
        var before = ReplayDocument.Connected(Workspace, Recording(words: false));
        Assert.Empty(before.At(before.LastSequence).InterimWords);
    }

    [AvaloniaFact]
    public void TheAgentSpeaksOnTheLeftAndYouAndTheOverseerOnTheRightEachInItsOwnTint()
    {
        var window = Open(Recording(), out _);
        try
        {
            var reply = BubbleOf(window, "ConversationReply", FirstReply);
            var brief = BubbleOf(window, "ConversationBrief", Brief);
            var yours = BubbleOf(window, "RecordedFollowUpText", FollowUp);
            var overseer = Bubbles(window, "RecordedFollowUpText").Single(bubble => bubble != yours);

            // Sides: the agent's on the left, with the far 15 in a hundred of the width free; yours and the Overseer's on the right.
            Assert.Equal(HorizontalAlignment.Left, reply.HorizontalAlignment);
            foreach (var right in new[] { brief, yours, overseer }) Assert.Equal(HorizontalAlignment.Right, right.HorizontalAlignment);
            var place = Assert.IsType<Grid>(reply.Parent);
            Assert.True(reply.Bounds.Right <= place.Bounds.Width * 0.85 + 1, "The agent's bubble reaches past 85 % of the width.");
            Assert.True(reply.Bounds.Left < 1);
            var placeYours = Assert.IsType<Grid>(yours.Parent);
            Assert.True(yours.Bounds.Left >= placeYours.Bounds.Width * 0.15 - 1, "Your bubble starts before 15 % of the width.");
            Assert.True(placeYours.Bounds.Width - yours.Bounds.Right < 1);

            // Tints: one for each voice, and the agent's carries a stripe of its harness's hue.
            Assert.Same(Night.AgentBubble, Tint(reply).Background);
            Assert.Same(Night.YouBubble, Tint(yours).Background);
            Assert.Same(Night.YouBubble, Tint(brief).Background);
            Assert.Same(Night.OverseerBubble, Tint(overseer).Background);
            Assert.Same(HarnessPresentation.Brush(HarnessId.ClaudeCode), Tint(reply).BorderBrush);
            Assert.Equal(new Thickness(3, 0, 0, 0), Tint(reply).BorderThickness);
            // The Overseer acts for you: its violet line, in dashes at full strength, and its caption in violet say so.
            var dashes = Assert.Single(overseer.GetLogicalDescendants().OfType<Rectangle>(), shape => shape.Name == "OverseerDashes");
            Assert.NotEmpty(dashes.StrokeDashArray!);
            Assert.Same(Night.OverseerLine, dashes.Stroke);
            Assert.Equal(1, dashes.Opacity);
            Assert.Empty(yours.GetLogicalDescendants().OfType<Rectangle>());
            Assert.Equal("Overseer · sent on the operator’s behalf", Captions(overseer)[0]);
            Assert.Equal("Recorded author", Captions(yours)[0]);
            Assert.Equal("Claude Code", Captions(reply)[0]);
            // Body text in the text colour; captions and status in the secondary colour, the Overseer's caption in its violet. Each
            // keeps AA on its tint.
            Assert.Same(Night.Text, Body(reply, "ConversationReply").Foreground);
            Assert.All(new[] { reply, yours }, bubble => Assert.Same(Night.Secondary, Caption(bubble).Foreground));
            Assert.Same(Night.OverseerLine, Caption(overseer).Foreground);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void WordsWrittenWhileWorkingShowInOrderBetweenTheToolCallsAsSmallerQuieterAgentBubbles()
    {
        var window = Open(Recording(), out _);
        try
        {
            // The chat's rows from top to bottom: bubbles by their words, the rest by their text.
            var rows = Rows(window);
            Assert.Equal(new[]
            {
                "you: " + Brief,
                "working: " + Said[0], "row: list_decisions · 09:10:06 · returned 09:10:07",
                "working: " + Said[1], "row: Write PLAN.md · 09:10:09 · returned 09:10:11", "row: PLAN.md",
                "agent: " + FirstReply,
                "you: " + FollowUp,
                "working: " + Said[2], "row: Write · 09:11:04 · returned 09:11:06",
                "working: " + Said[3], "row: Bash · 09:11:10 · returned 09:11:20",
                "agent: " + SecondReply,
                "you: " + new OverseerRuleRead("rule-built-with-relate", "rule-r1", "packet-1", "init-1").Prompt,
                "row: read_decision · 09:12:13 · returned 09:12:14",
                "agent: " + ThirdReply
            }, rows);
            var working = BubbleOf(window, "ConversationInterim", Said[0]);
            Assert.Equal(HorizontalAlignment.Left, working.HorizontalAlignment);
            var place = Assert.IsType<Grid>(working.Parent);
            Assert.True(working.Bounds.Right <= place.Bounds.Width * 0.70 + 1, "Words written while working reach past 70 % of the width.");
            Assert.Same(Night.AgentWorkingBubble, Tint(working).Background);
            Assert.Equal("Claude Code · while working", Captions(working)[0]);
            var reply = BubbleOf(window, "ConversationReply", FirstReply);
            Assert.True(Body(working, "ConversationInterim").FontSize < Body(reply, "ConversationReply").FontSize);
            Assert.Same(Night.Secondary, Body(working, "ConversationInterim").Foreground);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ARecordingMadeBeforeTheWordsWereRecordedShowsOnlyWhatWasRecorded()
    {
        var window = Open(Recording(words: false), out _);
        try
        {
            Assert.DoesNotContain(window.GetLogicalDescendants().OfType<TextBlock>(), block => block.Name == "ConversationInterim");
            Assert.Equal(3, Bubbles(window, "ConversationReply").Length);
            Assert.DoesNotContain(Rows(window), row => row.StartsWith("working: ", StringComparison.Ordinal));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void RowsThatAreNotWordsAreCentredFullWidthAndQuieterThanABubble()
    {
        var window = Open(Recording(), out _);
        try
        {
            var calls = window.GetLogicalDescendants().OfType<TextBlock>().Where(block => block.Name == "ConversationToolCall").ToArray();
            Assert.Equal(5, calls.Length);
            Assert.All(calls, call =>
            {
                Assert.Equal(TextAlignment.Center, call.TextAlignment);
                Assert.Equal(HorizontalAlignment.Stretch, call.HorizontalAlignment);
                Assert.Same(Night.Secondary, call.Foreground);
                Assert.True(call.FontSize < 13);
                Assert.Null(call.Background);
            });
            var file = Assert.Single(window.GetLogicalDescendants().OfType<Button>(), button => button.Classes.Contains("chat-system"));
            Assert.Equal(HorizontalAlignment.Center, file.HorizontalContentAlignment);
            Assert.Equal(HorizontalAlignment.Stretch, file.HorizontalAlignment);
            Assert.Equal(TextAlignment.Center, Assert.IsType<TextBlock>(file.Content).TextAlignment);
            Assert.Contains("quiet", file.Classes);
            // Its row spans the panel, as wide as the bubbles' own row.
            var place = Assert.IsType<Grid>(BubbleOf(window, "ConversationReply", FirstReply).Parent);
            Assert.Equal(place.Bounds.Width, file.Bounds.Width, 1);
        }
        finally { window.Close(); }
    }

    /// <summary>The selection outline stays the visual language's (two pixels in the text colour, rounded) and the chat scrolls to it.</summary>
    [AvaloniaFact]
    public void OpeningATurnInTheConversationOutlinesItsBubbleAndScrollsItIntoView()
    {
        var window = Open(Recording(), out var controller, height: 560);
        try
        {
            Find<CheckBox>(window, "ReducedMotion").IsChecked = true;
            var scroll = Find<ScrollViewer>(window, "ContextDetailsScroll");
            foreach (var (words, text) in new[] { ("claude-reply:" + CheckTurn.ToString("N"), ThirdReply), ("claude-reply:" + BriefTurn.ToString("N"), FirstReply) })
            {
                controller.SetTab(InspectorTab.Inspector);
                controller.SelectWords(words);
                Settle();
                Find<Button>(window, "OpenRecordedTurnConversation").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
                Settle(); Settle();
                var selected = Assert.Single(window.GetLogicalDescendants().OfType<Border>(), row => row.Classes.Contains("conversation-selected"));
                Assert.Same(BubbleOf(window, "ConversationReply", text), selected);
                Assert.Contains("conversation-current", selected.Classes);
                Assert.Same(Night.Text, selected.BorderBrush);
                Assert.Equal(new Thickness(2), selected.BorderThickness);
                Assert.True(selected.CornerRadius.TopLeft >= 6);
                var top = selected.TranslatePoint(default, scroll)!.Value.Y;
                Assert.InRange(top, -1, scroll.Viewport.Height - Math.Min(selected.Bounds.Height, scroll.Viewport.Height) + 1);
                // The last reply is below the first screenful: the chat scrolled to it.
                if (text == ThirdReply) Assert.True(scroll.Offset.Y > 0, "The conversation did not scroll to the turn.");
            }
        }
        finally { window.Close(); }
    }

    /// <summary>
    /// The tints are the design preview's the owner approved (docs/design/previews/overseer-and-chat.html), the agent's working step
    /// a darker one of its own. Body text, captions and status keep WCAG AA (4.5:1) on each tint, the Overseer's violet caption on
    /// its tint and, for the unsent suggestion, on the bare panel.
    /// </summary>
    [AvaloniaFact]
    public void TheTintsAreTheApprovedPreviewsAndKeepTextAndCaptionsAtAAContrast()
    {
        Assert.Equal(new[] { "#ff1d2b4a", "#ff18233d", "#ff203a37", "#ff2e2548", "#ffa28bf5" },
            new[] { Night.AgentBubble, Night.AgentWorkingBubble, Night.YouBubble, Night.OverseerBubble, Night.OverseerLine }.Select(Color));
        foreach (var tint in new[] { Night.AgentBubble, Night.AgentWorkingBubble, Night.YouBubble, Night.OverseerBubble, Night.Panel })
            foreach (var text in new[] { Night.Text, Night.Secondary })
                Assert.True(Contrast(text, tint) >= 4.5, $"{Color(text)} on {Color(tint)} is {Contrast(text, tint):0.00}:1.");
        foreach (var tint in new[] { Night.OverseerBubble, Night.Panel })
            Assert.True(Contrast(Night.OverseerLine, tint) >= 4.5, $"The violet caption on {Color(tint)} is {Contrast(Night.OverseerLine, tint):0.00}:1.");
    }

    /// <summary>
    /// The rehearsal of 8 December: Claude's replies showed their **, backticks and "- " literally. Every bubble shows the same
    /// little Markdown styled, whoever wrote it: yours, Claude's and the Overseer's go through one renderer, and each keeps its words
    /// as recorded (Copy text copies those). A message with none of it is one plain text, as before.
    /// </summary>
    [AvaloniaFact]
    public void MarkdownIsShownStyledInEveryBubbleAndEachKeepsItsWordsAsRecorded()
    {
        const string Reply = "**Is the plan done?** No. Steps 1 to 4 are ticked in `PLAN.md`.\n\nNext:\n- step 5, the search box\n- step 6, its test";
        const string Yours = "Do **step 5** next:\n1. the search box\n2. its test";
        const string Brief2 = "Build the recipe finder. Write the plan to `PLAN.md` first.";
        var window = Open(Recording(brief: Brief2, followUp: Yours, firstReply: Reply), out _);
        try
        {
            // Claude's reply: bold, code, a list.
            var reply = Words(BubbleOf(window, "ConversationReply", Reply), "ConversationReply");
            var first = Assert.IsType<TextBlock>(reply.Children[0]);
            var runs = first.Inlines!.OfType<Avalonia.Controls.Documents.Run>().ToArray();
            Assert.Equal(new[] { "Is the plan done?", " No. Steps 1 to 4 are ticked in ", "PLAN.md", "." }, runs.Select(run => run.Text));
            Assert.Equal(FontWeight.SemiBold, runs[0].FontWeight);
            Assert.Same(Night.Mono, runs[2].FontFamily);
            Assert.Equal(new[] { "•", "•" }, reply.Children.OfType<Grid>().Select(Marker));
            // Your message: bold and an ordered list, its numbers as written.
            var yours = Words(BubbleOf(window, "RecordedFollowUpText", Yours), "RecordedFollowUpText");
            Assert.Equal(FontWeight.SemiBold, Assert.IsType<TextBlock>(yours.Children[0]).Inlines!.OfType<Avalonia.Controls.Documents.Run>()
                .Single(run => run.Text == "step 5").FontWeight);
            Assert.Equal(new[] { "1.", "2." }, yours.Children.OfType<Grid>().Select(Marker));
            // The brief: code in the code font.
            var brief = Words(BubbleOf(window, "ConversationBrief", Brief2), "ConversationBrief");
            Assert.Contains(Assert.IsType<TextBlock>(brief.Children[0]).Inlines!.OfType<Avalonia.Controls.Documents.Run>(),
                run => run.Text == "PLAN.md" && ReferenceEquals(run.FontFamily, Night.Mono));
            // The Overseer's message and the words written while working have none: each is one plain text, as before.
            var overseer = Bubbles(window, "RecordedFollowUpText").Single(bubble => bubble != BubbleOf(window, "RecordedFollowUpText", Yours));
            Assert.IsType<TextBlock>(overseer.GetLogicalDescendants().OfType<Control>().Single(control => control.Name == "RecordedFollowUpText"));
            Assert.IsType<TextBlock>(BubbleOf(window, "ConversationInterim", Said[0]).GetLogicalDescendants().OfType<Control>()
                .Single(control => control.Name == "ConversationInterim"));
            // Every bubble, styled or not, holds its words as recorded.
            foreach (var name in new[] { "ConversationBrief", "ConversationReply", "ConversationInterim", "RecordedFollowUpText" })
                Assert.All(window.GetLogicalDescendants().OfType<Control>().Where(control => control.Name == name),
                    control => Assert.False(string.IsNullOrEmpty(ChatMarkdown.GetWords(control))));
            Assert.Equal(new[] { Reply, SecondReply, ThirdReply },
                window.GetLogicalDescendants().OfType<Control>().Where(control => control.Name == "ConversationReply").Select(ChatMarkdown.GetWords));
            Capture(window, "conversation-markdown.png");
        }
        finally { window.Close(); }

        static StackPanel Words(Border bubble, string name) =>
            Assert.IsType<StackPanel>(bubble.GetLogicalDescendants().OfType<Control>().Single(control => control.Name == name));
        static string? Marker(Grid item) => item.Children.OfType<TextBlock>().Single(text => Grid.GetColumn(text) == 0).Text;
    }

    /// <summary>The Conversation tab of the recorded session, rendered headless at 1440 by 900, for a person to look at.</summary>
    [AvaloniaFact]
    public void TheConversationIsRenderedForReview()
    {
        var window = Open(Recording(), out _);
        try
        {
            Capture(window, "conversation-top.png");
            var scroll = Find<ScrollViewer>(window, "ContextDetailsScroll");
            scroll.Offset = new Vector(0, scroll.ScrollBarMaximum.Y / 2);
            Settle();
            Capture(window, "conversation-middle.png");
            scroll.Offset = new Vector(0, scroll.ScrollBarMaximum.Y);
            Settle();
            Capture(window, "conversation-end.png");
        }
        finally { window.Close(); }
    }

    private static Window Open(RecordedEvent[] recording, out ReplayController controller, double height = 900)
    {
        controller = new ReplayController(ReplayDocument.Connected(Workspace, recording));
        controller.Seek(controller.Document.LastSequence);
        controller.SetView(ReplayView.Timeline);
        var window = App.CreateWindow(controller);
        window.Width = 1440; window.Height = height;
        window.Show();
        Settle();
        controller.Select(Session, InspectorTab.Inspector);
        Settle();
        Find<Button>(window, "OpenConversationSession").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Settle();
        return window;
    }

    /// <summary>The bubbles whose words are in a control of this name: one text, or the blocks of styled words (8 December).</summary>
    private static Border[] Bubbles(Window window, string name) => window.GetLogicalDescendants().OfType<Control>()
        .Where(block => block.Name == name).Select(block => block.GetLogicalAncestors().OfType<Border>()
            .First(border => border.Classes.Contains("chat-agent") || border.Classes.Contains("chat-you"))).ToArray();

    private static Border BubbleOf(Window window, string name, string words) => window.GetLogicalDescendants().OfType<Control>()
        .Where(block => block.Name == name && ChatMarkdown.GetWords(block) == words).Select(block => block.GetLogicalAncestors().OfType<Border>()
            .First(border => border.Classes.Contains("chat-agent") || border.Classes.Contains("chat-you"))).Single();

    private static Border Tint(Border bubble) => bubble.GetLogicalDescendants().OfType<Border>().Single(border => border.Name == "ChatBubbleTint");
    private static TextBlock Caption(Border bubble) => Tint(bubble).GetLogicalDescendants().OfType<TextBlock>().First();
    /// <summary>The first text of the bubble's words: the words themselves, or their first block when they are styled.</summary>
    private static TextBlock Body(Border bubble, string name) =>
        bubble.GetLogicalDescendants().OfType<Control>().Single(block => block.Name == name) is var body && body is TextBlock text ? text
            : body.GetLogicalDescendants().OfType<TextBlock>().First();
    /// <summary>The bubble's rows: its caption, its words as recorded, its status.</summary>
    private static string?[] Captions(Border bubble) => ((Panel)Tint(bubble).Child!).Children
        .Select(row => ChatMarkdown.GetWords(row) ?? (row as TextBlock)?.Text).ToArray();

    /// <summary>The chat below its session label and switch, row by row: "agent: …", "working: …", "you: …" or "row: …".</summary>
    private static string[] Rows(Window window)
    {
        var details = Find<ScrollViewer>(window, "ContextDetailsScroll").GetLogicalDescendants().OfType<StackPanel>()
            .First(panel => panel.Children.OfType<Button>().Any(button => button.Name == "SwitchConversationSession"));
        var rows = new List<string>();
        foreach (var child in details.Children.SkipWhile(child => child.Name != "SwitchConversationSession").Skip(1))
        {
            if (child is Border { Name: "ChatRow", Child: Grid place } && place.Children.OfType<Border>().SingleOrDefault() is { } bubble)
            {
                var voice = bubble.Classes.Contains("chat-agentworking") ? "working" : bubble.Classes.Contains("chat-agent") ? "agent" : "you";
                rows.Add(voice + ": " + Captions(bubble)[1]);
            }
            // A call's line sits in the frame that carries its outline when a click goes to it (7 December).
            else if (child is Border { Name: "ConversationToolCallRow", Child: TextBlock { Name: "ConversationToolCall" } call }) rows.Add("row: " + call.Text);
            else if (child is Button { Content: TextBlock link } && child.Classes.Contains("chat-system")) rows.Add("row: " + link.Text);
        }
        return rows.ToArray();
    }

    private static double Luminance(IBrush brush)
    {
        var color = ((ISolidColorBrush)brush).Color;
        static double Channel(byte value)
        {
            var c = value / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Channel(color.R) + 0.7152 * Channel(color.G) + 0.0722 * Channel(color.B);
    }

    private static double Contrast(IBrush a, IBrush b)
    {
        var (x, y) = (Luminance(a), Luminance(b));
        return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
    }

    private static string Color(IBrush brush) => ((ISolidColorBrush)brush).Color.ToString();

    private static void Capture(Window window, string name)
    {
        Settle();
        using var frame = window.CaptureRenderedFrame();
        Assert.NotNull(frame);
        var directory = Environment.GetEnvironmentVariable("CONSTELLATE_CHAT_RENDER") is { Length: > 0 } chosen ? chosen
            : System.IO.Path.Combine(AppContext.BaseDirectory, "Rendered");
        Directory.CreateDirectory(directory);
        frame.Save(System.IO.Path.Combine(directory, name), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }

    private static T Find<T>(Window window, string name) where T : Control =>
        window.GetLogicalDescendants().OfType<T>().Single(control => control.Name == name);

    private static void Settle()
    {
        for (var pass = 0; pass < 3; pass++)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }
    }
}
