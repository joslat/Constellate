using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Constellate.Recorder.Hooks;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// What an agent is doing, as it happens: each recorded tool call of a Claude Code session, while it is open and after it
/// returns, on the Workspace canvas, in the Conversation thread and on the Timeline. A call is recorded as the tool's name,
/// its native call id and the facts of its frames (type, protocol, digest, size, position and time): never its arguments or
/// its output. The owned session runs <see cref="ControlledOwnedClaudeChild"/>: no model and no real Claude Code process.
/// </summary>
public sealed class AgentAtWorkTests(ITestOutputHelper output)
{
    private const string Workspace = "agent-at-work";
    private const string Session = "session:worker";
    private const string Run = "standard-cli-agent-at-work";
    private const string Native = "native-worker";
    private const string RuleKey = "import.checkpoint";
    private const string RuleWords = "Save each row and its checkpoint together.";
    private static readonly DateTimeOffset Start = new(2026, 12, 6, 14, 2, 0, TimeSpan.Zero);

    /// <summary>
    /// One session of a recorded ledger: it reads a file, asks for the rule, writes the importer and starts a command whose
    /// return never comes. The mind host gives the rule (seq 7) before Claude Code's own result frame for that call (seq 8).
    /// </summary>
    internal static RecordedEvent[] Recording()
    {
        var records = new List<RecordedEvent>();
        void Add(SceneEvent item, bool applied)
        {
            var seq = records.Count + 1;
            records.Add(new(item with { Seq = seq }, new("receipt-" + seq, Workspace, item.SourceId, seq),
                new(applied ? ProjectionDisposition.Applied : ProjectionDisposition.RawOnly, ExportStatus.NotApplicable, false)));
        }
        SceneEvent Event(string source, int second, string? session, SceneKind kind, object payload, Observed how = Observed.Observed) =>
            new(0, source, Start.AddSeconds(second), Workspace, session, HarnessId.ClaudeCode, kind, how, JsonSerializer.SerializeToElement(payload));
        SceneEvent Frame(int ordinal, int second, SceneKind kind, string type, int? block = null, string? call = null, string? tool = null,
            string? subtype = null, string? native = null)
        {
            var cli = new Dictionary<string, object?>
            {
                ["protocol"] = "claude-code-stream-json-v1", ["run"] = Run, ["ordinal"] = ordinal, ["receivedAt"] = Start.AddSeconds(second),
                ["frameDigest"] = "sha256:" + ordinal.ToString("x").PadLeft(64, '0'), ["frameBytes"] = 120, ["type"] = type
            };
            if (subtype is not null) cli["subtype"] = subtype;
            if (native is not null) cli["nativeSessionId"] = native;
            if (block is not null) cli["blockIndex"] = block;
            if (call is not null) cli["toolCallId"] = call;
            if (tool is not null) cli["toolName"] = tool;
            return Event(SceneEventValidation.CliFrameSourceId(Run, ordinal, kind, block), second, Session, kind, new { Cli = cli });
        }
        Add(Event("fixture:settings", 0, null, SceneKind.SettingsChanged, new
        {
            Workspace = new { id = Workspace, name = "Agent at work" },
            Decision = new { key = RuleKey, scope = "workspace" },
            Revision = new { id = "rule-r1", text = RuleWords, basis = "agent-inferred", at = Start }
        }, Observed.Inferred), true);
        Add(Event("fixture:start", 1, Session, SceneKind.SessionStarted, new { role = "Implementer" }), true);
        Add(Frame(1, 2, SceneKind.HarnessObserved, "system", subtype: "init", native: Native), false);
        Add(Frame(2, 7, SceneKind.ToolCalled, "assistant", 0, "toolu_read", "Read"), false);                                   // seq 4
        Add(Frame(3, 8, SceneKind.ToolReturned, "user", 0, "toolu_read", "Read"), false);                                      // seq 5
        Add(Frame(4, 9, SceneKind.ToolCalled, "assistant", 0, "toolu_rule", ToolCallProjection.ReadDecision), false);         // seq 6
        Add(Event("fixture:delivery", 10, Session, SceneKind.ToolReturned, new                                                 // seq 7
        {
            tool = "read_decision", key = RuleKey, Packet = new { id = "packet-1" }, Revision = new { id = "rule-r1" }, basis = "tool returned"
        }), true);
        Add(Frame(5, 11, SceneKind.ToolReturned, "user", 0, "toolu_rule", ToolCallProjection.ReadDecision), false);           // seq 8
        Add(Frame(6, 12, SceneKind.ToolCalled, "assistant", 0, "toolu_write", "Write"), false);                                // seq 9
        Add(Frame(7, 14, SceneKind.ToolReturned, "user", 0, "toolu_write", "Write"), false);                                   // seq 10
        var file = ClaudeToolCalls.OwnedFileIdentity(Run, Native, "toolu_write");
        Add(Event(ClaudeToolCalls.FileObservationSource(file), 14, Session, SceneKind.FileWritten, new                        // seq 11
        {
            Artifact = new { id = "claude:" + file + ":sha256:" + new string('b', 64), path = "src/ImportBatch.cs", digest = "sha256:" + new string('b', 64) }
        }), true);
        Add(Frame(8, 15, SceneKind.ToolCalled, "assistant", 0, "toolu_bash", "Bash"), false);                                  // seq 12
        Add(Frame(9, 20, SceneKind.HarnessObserved, "result", subtype: "success", native: Native), false);                    // seq 13
        Add(Event("fixture:end", 21, Session, SceneKind.SessionEnded, new { }), true);                                         // seq 14
        return records.ToArray();
    }

    private static ReplayDocument Ledger(int through) => ReplayDocument.Connected(Workspace, Recording().Take(through).ToArray());

    [Fact]
    public void EachCallIsProjectedWithItsNameItsTimesAndWhatClosedIt()
    {
        var document = ReplayDocument.Connected(Workspace, Recording());
        ToolCallNode Call(long seq, string id) => Assert.Single(document.At(seq).ToolCalls.For(Session), call => call.Id == id);
        var read = document.Records[3].Event.SourceId;
        var rule = document.Records[5].Event.SourceId;
        var write = document.Records[8].Event.SourceId;
        var bash = document.Records[11].Event.SourceId;

        // While open: "Working", and its name; after its return frame: both times.
        Assert.Equal(ToolCallState.Open, Call(4, read).State);
        Assert.Equal("Working · Read since 14:02:07", ToolCallPresentation.Line(Call(4, read)));
        Assert.Equal("Read · 14:02:07 · returned 14:02:08", ToolCallPresentation.Line(Call(5, read)));

        // The mind host's delivery closes the call to read_decision that it answered, before Claude Code's own result frame.
        Assert.Equal("Working · read_decision since 14:02:09", ToolCallPresentation.Line(Call(6, rule)));
        var given = Call(7, rule);
        Assert.Equal((ToolCallState.Returned, "packet-1", (DateTimeOffset?)null), (given.State, given.Delivery?.Packet, given.ReturnedAt));
        Assert.Equal("read_decision · 14:02:09 · rule given 14:02:10", ToolCallPresentation.Line(given));
        Assert.Equal("read_decision · 14:02:09 · returned 14:02:11", ToolCallPresentation.Line(Call(8, rule)));
        Assert.Equal(Start.AddSeconds(10), Call(8, rule).ClosedAt);

        // A write is named by its file only once the recorded file observation of that same call is there.
        Assert.Equal("Working · Write since 14:02:12", ToolCallPresentation.Line(Call(9, write)));
        Assert.Equal("Write · 14:02:12 · returned 14:02:14", ToolCallPresentation.Line(Call(10, write)));
        Assert.Equal("Write ImportBatch.cs · 14:02:12 · returned 14:02:14", ToolCallPresentation.Line(Call(11, write)));

        // A call with no recorded return is open until its turn ends, then its return is not reported, and stays so.
        Assert.Equal("Working · Bash since 14:02:15", ToolCallPresentation.Line(Call(12, bash)));
        Assert.Equal("Bash · 14:02:15 · return not reported", ToolCallPresentation.Line(Call(13, bash)));
        Assert.Equal("Bash · 14:02:15 · return not reported", ToolCallPresentation.Line(Call(14, bash)));
        Assert.Empty(document.At(14).ToolCalls.OpenFor(Session));

        // The projection holds no word of a call's arguments or output: the record has none.
        Assert.Equal(new[] { "Read", "read_decision", "Write ImportBatch.cs", "Bash" }, document.At(14).ToolCalls.For(Session).Select(call => call.Label));
        // The tooltip states every field the record holds, with its value, and that arguments and output are not recorded.
        Assert.Equal("Recorded: the tool’s name, its native call id, the type, protocol, digest, size and position of the frame that " +
            "reported it, and the time it arrived. Its arguments and its output are not recorded.", ToolCallPresentation.Recorded);
        Assert.Equal(ToolCallPresentation.Recorded +
            "\nTool mcp__constellate__read_decision · call id toolu_rule" +
            "\nCall frame sha256:" + "4".PadLeft(64, '0') + " · 120 bytes · run " + Run + " · frame 4 · block 0 · received 14:02:09" +
            "\nReturn frame sha256:" + "5".PadLeft(64, '0') + " · 120 bytes · run " + Run + " · frame 5 · block 0 · received 14:02:11" +
            "\nRule given in packet packet-1 · 14:02:10\nTimes are UTC.", ToolCallPresentation.Tip(Call(8, rule)));
        Assert.EndsWith("\nReturn frame not reported\nTimes are UTC.", ToolCallPresentation.Tip(Call(14, bash)), StringComparison.Ordinal);
        Assert.Equal("Tool name not reported", ToolCallProjection.Label(null, null));
        Assert.Equal("propose_revision", ToolCallProjection.Label("mcp__constellate__propose_revision", "ignored.cs"));
    }

    /// <summary>
    /// A call with no return, no end and nothing later from its process is open only while its session is known to be running.
    /// For a session the window does not own, that is only at the latest recorded moment of a live ledger. The recording below
    /// stops at the call to Bash: nothing after it was recorded.
    /// </summary>
    [AvaloniaFact]
    public void AnUnreturnedCallIsDrawnAtWorkOnlyWhileItsSessionIsKnownToBeRunning()
    {
        string Line(ReplayController controller) => ToolCallPresentation.Line(controller.ToolCalls.For(Session)[^1]);
        const string Working = "Working · Bash since 14:02:15", NotReported = "Bash · 14:02:15 · return not reported";

        // The record alone does not say whether the process still runs: no ring, and no "Working".
        var bash = Ledger(12).At(12).ToolCalls.For(Session)[^1];
        Assert.Equal((ToolCallState.ReturnNotReported, true), (bash.State, bash.RunningUnknown));
        // In history, a later frame of the same process shows it was running then.
        var history = ReplayDocument.Connected(Workspace, Recording()).At(12).ToolCalls.For(Session)[^1];
        Assert.Equal((ToolCallState.Open, false), (history.State, history.RunningUnknown));

        // A store recording, or a ledger that is not followed live, at its last moment: the return is not reported.
        var recording = new ReplayController(Ledger(12));
        recording.Seek(12);
        Assert.Equal(NotReported, Line(recording));

        var controller = new ReplayController(Ledger(12));
        controller.Connect(null);
        var window = App.CreateWindow(controller);
        window.Width = 1440; window.Height = 900;
        window.Show();
        Settle();
        var canvas = window.GetLogicalDescendants().OfType<WorkspaceCanvas>().Single();
        try
        {
            controller.Select(Session, InspectorTab.Conversation); Settle();
            // The latest recorded moment of a live ledger this window follows: the call is open.
            Assert.Equal(Working, Line(controller));
            Assert.Equal(new[] { Session }, canvas.WorkingSessions);
            Assert.Equal(new[] { "Bash" }, canvas.VisibleWorkLabels);
            Assert.True(canvas.WorkMotionRunning);
            Assert.Equal(Working, Rows(window, "ConversationToolCall")[^1]);

            // The ledger cannot be read: whether the process runs is not known. Same recorded frame, no ring, no motion.
            controller.FeedUnavailable("Ledger connection unavailable."); Settle();
            Assert.Equal(NotReported, Line(controller));
            Assert.Empty(canvas.WorkingSessions);
            Assert.Empty(canvas.VisibleWorkLabels);
            Assert.False(canvas.WorkMotionRunning);
            Assert.Equal(NotReported, Rows(window, "ConversationToolCall")[^1]);
            controller.Receive(Ledger(12)); Settle();
            Assert.Equal(Working, Line(controller));
            Assert.Equal(new[] { Session }, canvas.WorkingSessions);

            // A window that owns the session answers from its own process state, live or not.
            controller.OwnedProcessRunning = call => call.Session == Session ? false : null;
            Assert.Equal(NotReported, Line(controller));
            controller.Seek(12); Settle();
            Assert.Equal(NotReported, Line(controller));
            controller.OwnedProcessRunning = call => call.Session == Session ? true : null;
            Assert.Equal(Working, Line(controller));
            controller.Seek(12); Settle();
            Assert.Equal(new[] { Session }, canvas.WorkingSessions);
            Assert.False(canvas.WorkRingTurns, "In history the ring is still.");
            // For a session it does not own, history without a later frame is not known.
            controller.OwnedProcessRunning = _ => null;
            Assert.Equal(NotReported, Line(controller));
        }
        finally { window.Close(); }
    }

    /// <summary>
    /// The mind host's delivery records the packet it gave, not the call it answered. It closes a call to read_decision only when
    /// exactly one such call of the session's latest process is open at the delivery's own position.
    /// </summary>
    [Fact]
    public void ADeliveryNamesItsCallOnlyWhenExactlyOneCallToReadDecisionIsOpen()
    {
        // Two calls to read_decision in one frame, answered in the other order. Nothing recorded links a packet to a call.
        var parallel = new Builder();
        parallel.Frame("run-1", 1, 2, SceneKind.HarnessObserved, "system", subtype: "init", native: "n1");
        parallel.Frame("run-1", 2, 5, SceneKind.ToolCalled, "assistant", 0, "toolu_a", ToolCallProjection.ReadDecision);  // seq 4
        parallel.Frame("run-1", 2, 5, SceneKind.ToolCalled, "assistant", 1, "toolu_b", ToolCallProjection.ReadDecision);  // seq 5
        parallel.Delivery("packet-for-b", 6);                                                                               // seq 6
        parallel.Delivery("packet-for-a", 7);                                                                               // seq 7
        parallel.Frame("run-1", 3, 8, SceneKind.ToolReturned, "user", 0, "toolu_a", ToolCallProjection.ReadDecision);      // seq 8
        parallel.Frame("run-1", 4, 9, SceneKind.ToolReturned, "user", 0, "toolu_b", ToolCallProjection.ReadDecision);      // seq 9
        var both = parallel.Document();
        foreach (var at in new long[] { 6, 7 })
            Assert.All(both.At(at).ToolCalls.For(Session), call => Assert.Equal((ToolCallState.Open, (DeliveryNode?)null), (call.State, call.Delivery)));
        var returned = both.At(9).ToolCalls.For(Session);
        Assert.Equal(new[] { "read_decision · 14:02:05 · returned 14:02:08", "read_decision · 14:02:05 · returned 14:02:09" },
            returned.Select(ToolCallPresentation.Line));
        Assert.All(returned, call => Assert.DoesNotContain("packet", ToolCallPresentation.Tip(call), StringComparison.Ordinal));

        // A call of an earlier process has no return. The chat goes on in a second process, and the host's delivery to that
        // process is recorded just before the frame of the call it answered.
        var runs = new Builder();
        runs.Frame("run-1", 1, 2, SceneKind.HarnessObserved, "system", subtype: "init", native: "n1");
        runs.Frame("run-1", 2, 5, SceneKind.ToolCalled, "assistant", 0, "toolu_old", ToolCallProjection.ReadDecision);     // seq 4
        runs.Frame("run-2", 1, 50, SceneKind.HarnessObserved, "system", subtype: "init", native: "n1");                    // seq 5
        runs.Delivery("packet-new", 60);                                                                                    // seq 6
        runs.Frame("run-2", 2, 60.2, SceneKind.ToolCalled, "assistant", 0, "toolu_new", ToolCallProjection.ReadDecision);  // seq 7
        runs.Frame("run-2", 3, 61, SceneKind.ToolReturned, "user", 0, "toolu_new", ToolCallProjection.ReadDecision);       // seq 8
        var later = runs.Document();
        foreach (var at in new long[] { 6, 7, 8 })
        {
            var old = later.At(at).ToolCalls.For(Session)[0];
            Assert.Equal((ToolCallState.ReturnNotReported, (DeliveryNode?)null), (old.State, old.Delivery));
            Assert.Equal("read_decision · 14:02:05 · return not reported", ToolCallPresentation.Line(old));
        }
        var current = later.At(8).ToolCalls.For(Session)[1];
        Assert.Equal((ToolCallState.Returned, (DeliveryNode?)null), (current.State, current.Delivery));
        Assert.Equal("read_decision · 14:03:00 · returned 14:03:01", ToolCallPresentation.Line(current));

        // One call open, of the latest process, after the last turn end: that delivery closes it and is named.
        var single = new Builder();
        single.Frame("run-1", 1, 2, SceneKind.HarnessObserved, "system", subtype: "init", native: "n1");
        single.Frame("run-1", 2, 5, SceneKind.ToolCalled, "assistant", 0, "toolu_one", ToolCallProjection.ReadDecision);
        single.Delivery("packet-one", 6);
        var one = single.Document().At(5).ToolCalls.For(Session)[0];
        Assert.Equal((ToolCallState.Returned, "packet-one"), (one.State, one.Delivery?.Packet));
        Assert.Contains("\nRule given in packet packet-one · 14:02:06\n", ToolCallPresentation.Tip(one), StringComparison.Ordinal);
    }

    /// <summary>Four calls of one session within a quarter of a second, on a timeline a minute long: four beads, none touching.</summary>
    [AvaloniaFact]
    public void TheBeadsOfOneSessionNeverMergeAndAReturnNotReportedBeadIsReadable()
    {
        var dense = new Builder();
        dense.Frame("run-1", 1, 2, SceneKind.HarnessObserved, "system", subtype: "init", native: "n1");
        dense.Frame("run-1", 2, 10, SceneKind.ToolCalled, "assistant", 0, "toolu_read", "Read");
        dense.Frame("run-1", 3, 10.05, SceneKind.ToolReturned, "user", 0, "toolu_read", "Read");
        dense.Frame("run-1", 4, 10.05, SceneKind.ToolCalled, "assistant", 0, "toolu_grep", "Grep");
        dense.Frame("run-1", 5, 10.1, SceneKind.ToolReturned, "user", 0, "toolu_grep", "Grep");
        dense.Frame("run-1", 6, 10.1, SceneKind.ToolCalled, "assistant", 0, "toolu_glob", "Glob");
        dense.Frame("run-1", 7, 10.15, SceneKind.ToolReturned, "user", 0, "toolu_glob", "Glob");
        dense.Frame("run-1", 8, 10.2, SceneKind.ToolCalled, "assistant", 0, "toolu_bash", "Bash");
        dense.Frame("run-1", 9, 10.25, SceneKind.HarnessObserved, "result", subtype: "success", native: "n1");
        dense.Add(Builder.Event("fixture:end", 60, Session, SceneKind.SessionEnded, new { }), true);
        var controller = new ReplayController(dense.Document());
        controller.Seek(controller.Document.LastSequence);
        controller.SetView(ReplayView.Timeline);
        var window = App.CreateWindow(controller);
        window.Width = 1440; window.Height = 900;
        window.Show();
        Settle();
        try
        {
            var timeline = window.GetLogicalDescendants().OfType<TimelineCanvas>().Single();
            Assert.Equal(new ToolCallState?[] { ToolCallState.Returned, ToolCallState.Returned, ToolCallState.Returned, ToolCallState.ReturnNotReported },
                timeline.ToolBeads.Select(bead => bead.State));
            AssertSeparate(timeline);
            var dashed = timeline.ToolBeads[^1].Bounds;
            Assert.True(dashed.Width >= 14, "A bead whose return was not reported is wide enough to show its dashes: " + dashed.Width);
            Capture(window, "agent-at-work-dense-timeline.png");
        }
        finally { window.Close(); }
    }

    /// <summary>A recording of one session, built frame by frame, with times in fractions of a second.</summary>
    private sealed class Builder
    {
        private readonly List<RecordedEvent> records = [];

        internal Builder()
        {
            Add(Event("fixture:settings", 0, null, SceneKind.SettingsChanged, new
            {
                Workspace = new { id = Workspace, name = "Agent at work" },
                Decision = new { key = RuleKey, scope = "workspace" },
                Revision = new { id = "rule-r1", text = RuleWords, basis = "agent-inferred", at = Start }
            }, Observed.Inferred), true);
            Add(Event("fixture:start", 1, Session, SceneKind.SessionStarted, new { role = "Implementer" }), true);
        }

        internal ReplayDocument Document() => ReplayDocument.Connected(Workspace, records.ToArray());

        internal void Add(SceneEvent item, bool applied)
        {
            var seq = records.Count + 1;
            records.Add(new(item with { Seq = seq }, new("receipt-" + seq, Workspace, item.SourceId, seq),
                new(applied ? ProjectionDisposition.Applied : ProjectionDisposition.RawOnly, ExportStatus.NotApplicable, false)));
        }

        internal static SceneEvent Event(string source, double second, string? session, SceneKind kind, object payload, Observed how = Observed.Observed) =>
            new(0, source, Start.AddSeconds(second), Workspace, session, HarnessId.ClaudeCode, kind, how, JsonSerializer.SerializeToElement(payload));

        internal void Frame(string run, int ordinal, double second, SceneKind kind, string type, int? block = null, string? call = null,
            string? tool = null, string? subtype = null, string? native = null)
        {
            var cli = new Dictionary<string, object?>
            {
                ["protocol"] = "claude-code-stream-json-v1", ["run"] = run, ["ordinal"] = ordinal, ["receivedAt"] = Start.AddSeconds(second),
                ["frameDigest"] = "sha256:" + (ordinal * 7 + (block ?? 0)).ToString("x").PadLeft(64, '0'), ["frameBytes"] = 120, ["type"] = type
            };
            if (subtype is not null) cli["subtype"] = subtype;
            if (native is not null) cli["nativeSessionId"] = native;
            if (block is not null) cli["blockIndex"] = block;
            if (call is not null) cli["toolCallId"] = call;
            if (tool is not null) cli["toolName"] = tool;
            Add(Event(SceneEventValidation.CliFrameSourceId(run, ordinal, kind, block), second, Session, kind, new { Cli = cli }), false);
        }

        internal void Delivery(string packet, double second) => Add(Event("fixture:delivery:" + packet, second, Session, SceneKind.ToolReturned, new
        {
            tool = "read_decision", key = RuleKey, Packet = new { id = packet }, Revision = new { id = "rule-r1" }, basis = "tool returned"
        }), true);
    }

    [AvaloniaFact]
    public void AnOpenCallShowsAWorkingRingAndItsNameThatFadeAsTheDeliveryDrawsAndLessMotionHoldsStill()
    {
        var controller = new ReplayController(Ledger(6));
        controller.Connect(null);
        var window = App.CreateWindow(controller);
        window.Width = 1440; window.Height = 900;
        window.Show();
        Settle();
        var canvas = window.GetLogicalDescendants().OfType<WorkspaceCanvas>().Single();
        try
        {
            // Live, with read_decision open: the ring turns slowly and the tool's name is beside the hexagon.
            Assert.True(controller.FollowingLive);
            Assert.Equal(new[] { Session }, canvas.WorkingSessions);
            Assert.Equal(new[] { "read_decision" }, canvas.VisibleWorkLabels);
            Assert.True(canvas.WorkRingTurns);
            Assert.True(canvas.WorkMotionRunning);
            // The ring is redrawn about eight times a second, not at the 25 frames a second of a fade.
            Assert.InRange(canvas.WorkTick!.Value.TotalMilliseconds, 100, 150);
            var phase = canvas.WorkingPhase;
            Thread.Sleep(120);
            Assert.NotEqual(phase, canvas.WorkingPhase);
            Assert.Empty(canvas.DeliveryLines);
            Capture(window, "agent-at-work-constructed-call-open.png");

            // Less motion: the same ring, still.
            var reduced = window.GetLogicalDescendants().OfType<CheckBox>().Single(box => box.Name == "ReducedMotion");
            reduced.IsChecked = true; Settle();
            Assert.False(canvas.WorkRingTurns);
            Assert.False(canvas.WorkMotionRunning);
            Assert.Equal(0, canvas.WorkingPhase);
            Assert.Equal(new[] { Session }, canvas.WorkingSessions);
            Assert.Equal(new[] { "read_decision" }, canvas.VisibleWorkLabels);
            reduced.IsChecked = false; Settle();
            Assert.True(canvas.WorkMotionRunning);

            // The rule is given: the delivery line draws and, in the same frame, the call's name starts to fade.
            controller.Receive(Ledger(7)); Settle();
            Assert.Empty(canvas.WorkingSessions);
            Assert.Single(canvas.DeliveryLines);
            Assert.True(canvas.MarkMotionRunning, "The delivery line arrives.");
            Assert.True(canvas.WorkMotionRunning, "The call's name fades.");
            Assert.Equal(WorkspaceCanvas.FadeTick, canvas.WorkTick);
            Assert.Equal(new[] { "read_decision" }, canvas.VisibleWorkLabels);
            // Less motion, turned on while the name is fading, ends the fade at once: the still frame, and no timer left running.
            reduced.IsChecked = true; Settle();
            Assert.False(canvas.WorkMotionRunning);
            Assert.Null(canvas.WorkTick);
            Assert.Empty(canvas.VisibleWorkLabels);
            reduced.IsChecked = false; Settle();
            Assert.False(canvas.WorkMotionRunning);
            Assert.Empty(canvas.VisibleWorkLabels);
            Capture(window, "agent-at-work-constructed-call-returned.png");

            // Under Less motion a return cuts straight to the still frame: no fading name.
            controller.Receive(Ledger(9)); Settle();
            Assert.Equal(new[] { "Write" }, canvas.VisibleWorkLabels);
            reduced.IsChecked = true; Settle();
            controller.Receive(Ledger(11)); Settle();
            Assert.Empty(canvas.VisibleWorkLabels);
            Assert.Empty(canvas.WorkingSessions);
            Assert.False(canvas.WorkMotionRunning);
            reduced.IsChecked = false; Settle();

            // History is still: an open call in the past keeps its ring and its name, and nothing turns.
            controller.Seek(6); Settle();
            Assert.True(controller.IsReplay);
            Assert.Equal(new[] { Session }, canvas.WorkingSessions);
            Assert.Equal(new[] { "read_decision" }, canvas.VisibleWorkLabels);
            Assert.False(canvas.WorkRingTurns);
            Assert.False(canvas.WorkMotionRunning);

            // A seek past the return draws the still frame: the name is gone at once.
            controller.Seek(8); Settle();
            Assert.Empty(canvas.VisibleWorkLabels);
            Assert.False(canvas.WorkMotionRunning);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void TheThreadFoldsEachCallToOneLineAndTheTimelineHasABeadPerCallWithItsLegend()
    {
        var controller = new ReplayController(ReplayDocument.Connected(Workspace, Recording()));
        controller.Seek(12);
        var window = App.CreateWindow(controller);
        window.Width = 1440; window.Height = 900;
        window.Show();
        Settle();
        try
        {
            controller.Select(Session, InspectorTab.Conversation); Settle();
            Assert.Equal(new[]
            {
                "Read · 14:02:07 · returned 14:02:08", "read_decision · 14:02:09 · returned 14:02:11",
                "Write ImportBatch.cs · 14:02:12 · returned 14:02:14", "Working · Bash since 14:02:15"
            }, Rows(window, "ConversationToolCall"));
            // In history, the reply note belongs to a live owned session only.
            Assert.Empty(Rows(window, "ConversationWorkingNote"));
            var tip = (string)ToolTip.GetTip(window.GetLogicalDescendants().OfType<TextBlock>().First(block => block.Name == "ConversationToolCall"))!;
            Assert.StartsWith(ToolCallPresentation.Recorded, tip, StringComparison.Ordinal);

            controller.Seek(14); Settle();
            Assert.Equal("Bash · 14:02:15 · return not reported", Rows(window, "ConversationToolCall")[^1]);

            controller.SetView(ReplayView.Timeline); Settle();
            var timeline = window.GetLogicalDescendants().OfType<TimelineCanvas>().Single();
            Assert.Equal(new ToolCallState?[] { ToolCallState.Returned, ToolCallState.Returned, ToolCallState.Returned, ToolCallState.ReturnNotReported },
                timeline.ToolBeads.Select(bead => bead.State));
            var legend = window.GetLogicalDescendants().OfType<TextBlock>().Single(block => block.Text?.StartsWith("▭ task request", StringComparison.Ordinal) == true);
            Assert.EndsWith("▬ tool call, to its return · hollow while open · dashed: return not reported", legend.Text, StringComparison.Ordinal);
            controller.Seek(12); Settle();
            Assert.Equal(ToolCallState.Open, timeline.ToolBeads[^1].State);
            Capture(window, "agent-at-work-constructed-timeline.png");

            // Essential stays light; Full detail keeps one tick per call on the session's stem.
            controller.SetView(ReplayView.Workspace); Settle();
            var canvas = window.GetLogicalDescendants().OfType<WorkspaceCanvas>().Single();
            Assert.Equal(0, canvas.VisibleCallTicks);
            Click(window, "FullDetail");
            Assert.Equal(4, canvas.VisibleCallTicks);
            Assert.Equal(new[] { "Bash" }, canvas.VisibleWorkLabels);
            Capture(window, "agent-at-work-constructed-full-detail.png");
            Click(window, "EssentialDetail");
            Assert.Equal(0, canvas.VisibleCallTicks);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task AnOwnedSessionShowsEachCallWhileItIsOpenAndAfterItReturnsAndRecordsNoArgumentsAndNoOutput()
    {
        var ct = TestContext.Current.CancellationToken;
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        var repository = Path.Combine(paths.Root, "repository");
        await SelectedWorkspaceTests.InitializeAsync(repository);
        await SelectedWorkspaceTests.WriteMindAsync(repository, RuleWords);
        foreach (var (file, from, to) in new[] { ("Decision/rule.md", "key: rule", "key: " + RuleKey), ("Revision/revision.md", "basis: tool-observed", "basis: agent-inferred") })
        {
            var path = Path.Combine(repository, ".mind", file);
            await File.WriteAllTextAsync(path, (await File.ReadAllTextAsync(path, ct)).Replace(from, to, StringComparison.Ordinal), ct);
        }
        await SelectedWorkspaceTests.GitAsync(repository, "add", ".mind");
        await SelectedWorkspaceTests.GitAsync(repository, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "commit", "--quiet", "-m", "Rule");
        var control = Path.Combine(paths.Root, ControlledOwnedClaudeChild.ControlFolder);
        Directory.CreateDirectory(control);
        await File.WriteAllTextAsync(Path.Combine(control, ControlledOwnedClaudeChild.InitialKeyFile), RuleKey, ct);
        await File.WriteAllTextAsync(Path.Combine(control, ControlledOwnedClaudeChild.ToolFramesFile), "", ct);
        await File.WriteAllTextAsync(Path.Combine(control, ControlledOwnedClaudeChild.NativeToolsFile), "Read\n", ct);
        await File.WriteAllTextAsync(Path.Combine(control, ControlledOwnedClaudeChild.UnreturnedToolFile), "Bash", ct);
        await File.WriteAllTextAsync(Path.Combine(control, ControlledOwnedClaudeChild.HoldToolFile(1)), "", ct);
        var options = paths.Options with { WorkspacePath = repository, Harness = HarnessId.ClaudeCode, ClaudeExecutablePath = ControlledOwnedClaudeChild.Executable };
        var owner = await LiveWorkspaceSession.OpenAsync(options, action => Dispatcher.UIThread.Post(action),
            inputs => new ClaudeWorkflowTests.ControlledClaude(inputs), ct);
        MainWindow? window = null;
        try
        {
            window = App.CreateLiveWindow(owner);
            window.Width = 1440; window.Height = 900;
            window.Show();
            Settle();
            var controller = owner.Controller;
            var canvas = window.GetLogicalDescendants().OfType<WorkspaceCanvas>().Single();

            Click(window, "StartOwnedSession");
            var form = Assert.Single(window.OwnedWindows, dialog => dialog.Name == "OwnedSessionForm");
            Find<TextBox>(form, "OwnedSessionBriefInput").Text = "Make the importer resume after an interruption.";
            Find<CheckBox>(form, "OwnedSessionRuleReadOnly").IsChecked = false;
            Settle();
            Click(form, "ConfirmOwnedSession");

            // Claude Code reported its call to read_decision and holds it open: the session is drawn at work.
            await UntilAsync(owner, () => controller.Scene.Sessions.Count == 1 &&
                controller.ToolCalls.OpenFor(controller.Scene.Sessions.Keys.Single()).Any(call => call.Tool == ToolCallProjection.ReadDecision),
                "the call to read_decision is open", control);
            var session = controller.Scene.Sessions.Values.Single();
            controller.SetView(ReplayView.Workspace);
            // A workspace with a task opens on its task list; Activity is the canvas.
            Click(window, "WorkspaceActivity");
            controller.Select(session.Id, InspectorTab.Conversation);
            Settle();
            Assert.Equal(new[] { session.Id }, canvas.WorkingSessions);
            Assert.Equal(new[] { "read_decision" }, canvas.VisibleWorkLabels);
            Assert.True(canvas.WorkRingTurns, "A live session at work turns its ring.");
            // Nothing is recorded after the call: it is open because this window's own process for the session runs.
            Assert.True(controller.Scene.ToolCalls.For(session.Id).Single(call => call.Tool == ToolCallProjection.ReadDecision).RunningUnknown);
            Assert.True(owner.OwnedProcessRunning(controller.ToolCalls.OpenFor(session.Id).Single()));
            Assert.Empty(controller.Scene.Deliveries);
            var rows = Rows(window, "ConversationToolCall");
            Assert.Equal(2, rows.Length);
            Assert.Matches(@"^Read · \d\d:\d\d:\d\d · returned \d\d:\d\d:\d\d$", rows[0]);
            Assert.Matches(@"^Working · read_decision since \d\d:\d\d:\d\d$", rows[1]);
            Assert.Equal(new[] { ToolCallPresentation.ReplyNote }, Rows(window, "ConversationWorkingNote"));
            Assert.Contains("\nTool mcp__constellate__read_decision · call id toolu_controlled_1_2\n", Tips(window)[1], StringComparison.Ordinal);
            Capture(window, "agent-at-work-owned-call-open.png");

            // Released: the host gives the rule, Claude Code reports the return, then starts a command whose return never comes.
            await File.WriteAllTextAsync(Path.Combine(control, ControlledOwnedClaudeChild.ReleaseToolFile(1)), "", ct);
            await UntilAsync(owner, () => owner.OwnedBriefControls(controller.Scene.Sessions[session.Id]).Activity.CanFollowUp &&
                controller.Document.Records.Any(record => record.Event.Kind == SceneKind.TurnEnded && record.Event.Session == session.Id),
                "the first turn finished", control);
            await Task.Delay(ArrivalMotion.LineDuration + TimeSpan.FromMilliseconds(150), ct);
            canvas.AdvanceWork(); Settle();
            Assert.False(canvas.WorkMotionRunning);
            var calls = controller.ToolCalls.For(session.Id);
            Assert.Equal(new[] { "Read", ToolCallProjection.ReadDecision, "Bash" }, calls.Select(call => call.Tool));
            Assert.Equal(new[] { ToolCallState.Returned, ToolCallState.Returned, ToolCallState.ReturnNotReported }, calls.Select(call => call.State));
            // The delivery that drew the line is the one recorded while that call was open, and it came before the return frame.
            var delivery = Assert.Single(controller.Scene.Deliveries);
            Assert.Equal(delivery, calls[1].Delivery);
            Assert.True(delivery.At <= calls[1].ReturnedAt);
            Assert.Empty(canvas.WorkingSessions);
            Assert.Empty(canvas.VisibleWorkLabels);
            Assert.Single(canvas.DeliveryLines);
            rows = Rows(window, "ConversationToolCall");
            Assert.Equal(3, rows.Length);
            Assert.Matches(@"^read_decision · \d\d:\d\d:\d\d · returned \d\d:\d\d:\d\d$", rows[1]);
            Assert.Matches(@"^Bash · \d\d:\d\d:\d\d · return not reported$", rows[2]);
            Assert.Empty(Rows(window, "ConversationWorkingNote"));
            Capture(window, "agent-at-work-owned-call-returned.png");

            controller.SetView(ReplayView.Timeline); Settle();
            var timeline = window.GetLogicalDescendants().OfType<TimelineCanvas>().Single();
            Assert.Equal(new ToolCallState?[] { ToolCallState.Returned, ToolCallState.Returned, ToolCallState.ReturnNotReported },
                timeline.ToolBeads.Select(bead => bead.State));
            // The three calls came within a few seconds of one another: three beads, none touching another.
            AssertSeparate(timeline);
            Capture(window, "agent-at-work-owned-timeline.png");
            controller.SetView(ReplayView.Workspace); Settle();

            // The ledger holds each call and its return as raw native frames: the tool's name, its call id and the frame's facts.
            var tools = controller.Document.Records.Where(record => record.Event.Kind is SceneKind.ToolCalled or SceneKind.ToolReturned &&
                record.Event.Payload.TryGetProperty("Cli", out _)).ToArray();
            Assert.Equal(new[] { "ToolCalled Read", "ToolReturned Read", "ToolCalled mcp__constellate__read_decision",
                "ToolReturned mcp__constellate__read_decision", "ToolCalled Bash" },
                tools.Select(record => record.Event.Kind + " " + record.Event.Payload.GetProperty("Cli").GetProperty("toolName").GetString()));
            string[] fields = ["blockIndex", "frameBytes", "frameDigest", "ordinal", "protocol", "receivedAt", "run", "toolCallId", "toolName", "type"];
            foreach (var record in tools)
            {
                Assert.Equal(ProjectionDisposition.RawOnly, record.Metadata.Projection);
                Assert.Equal(new[] { "Cli" }, record.Event.Payload.EnumerateObject().Select(property => property.Name));
                Assert.Equal(fields, record.Event.Payload.GetProperty("Cli").EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal));
            }
            var ledger = string.Join("\n", controller.Document.Records.Select(record => SceneEventJson.Serialize(record.Event)));
            Assert.DoesNotContain(ControlledOwnedClaudeChild.ToolInputMarker, ledger);
            Assert.DoesNotContain(ControlledOwnedClaudeChild.ToolOutputMarker, ledger);

            // After the session ends, the call whose return never came still says so.
            controller.Select(session.Id, InspectorTab.Inspector); Settle();
            Click(window, "EndOwnedSession");
            await UntilAsync(owner, () => controller.Scene.Sessions[session.Id].Ended is not null, "the session ended", control);
            controller.Select(session.Id, InspectorTab.Conversation); Settle();
            Assert.Matches(@"^Bash · \d\d:\d\d:\d\d · return not reported$", Rows(window, "ConversationToolCall")[^1]);
        }
        catch
        {
            var journal = Path.Combine(control, ControlledOwnedClaudeChild.JournalFile);
            if (File.Exists(journal)) output.WriteLine(File.ReadAllText(journal));
            output.WriteLine(string.Join("\n", owner.Controller.Document.Records.Select(record => record.Event.Kind + "/" + record.Metadata.Projection)));
            throw;
        }
        finally
        {
            if (window is not null) { window.Close(); await window.ConnectionShutdown; }
            await owner.DisposeAsync();
        }
    }

    private async Task UntilAsync(LiveWorkspaceSession owner, Func<bool> reached, string what, string control)
    {
        var ct = TestContext.Current.CancellationToken;
        for (var attempt = 0; attempt < 600; attempt++)
        {
            Settle();
            if (reached()) return;
            await owner.RefreshAsync(ct);
            Settle();
            if (reached()) return;
            await Task.Delay(50, ct);
        }
        var journal = Path.Combine(control, ControlledOwnedClaudeChild.JournalFile);
        if (File.Exists(journal)) output.WriteLine(File.ReadAllText(journal));
        Assert.Fail("Timed out waiting until " + what + ".");
    }

    private static string[] Rows(Window window, string name) => window.GetLogicalDescendants().OfType<TextBlock>()
        .Where(block => block.Name == name).Select(block => block.Text ?? "").ToArray();

    private static string[] Tips(Window window) => window.GetLogicalDescendants().OfType<TextBlock>()
        .Where(block => block.Name == "ConversationToolCall").Select(block => (string)ToolTip.GetTip(block)!).ToArray();

    /// <summary>No two beads drawn on the Timeline touch: each call is its own bead.</summary>
    private static void AssertSeparate(TimelineCanvas timeline)
    {
        var beads = timeline.ToolBeads;
        for (var first = 0; first < beads.Count; first++)
            for (var second = first + 1; second < beads.Count; second++)
                Assert.False(beads[first].Bounds.Inflate(0.4).Intersects(beads[second].Bounds.Inflate(0.4)),
                    $"Bead {first} {beads[first].Bounds} touches bead {second} {beads[second].Bounds}.");
    }

    private static void Capture(Window window, string name)
    {
        Settle();
        using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame);
        var directory = Path.Combine(AppContext.BaseDirectory, "Rendered"); Directory.CreateDirectory(directory);
        frame.Save(Path.Combine(directory, name), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }

    private static T Find<T>(Window window, string name) where T : Control =>
        window.GetLogicalDescendants().OfType<T>().Single(item => item.Name == name);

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
