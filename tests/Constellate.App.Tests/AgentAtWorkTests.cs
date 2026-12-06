using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Constellate.Recorder.Ahp;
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
    public void EachCallIsProjectedWithItsNameItsTimesAndIsClosedOnlyByItsOwnReturnFrame()
    {
        var document = ReplayDocument.Connected(Workspace, Recording());
        ToolCallNode Call(long seq, string id) => Assert.Single(document.At(seq).ToolCalls.For(Session), call => call.Id == id);
        // The same call as a window states it while this app runs the process that reported it.
        ToolCallNode Running(long seq, string id) => Assert.Single(document.At(seq).ToolCalls.Resolve(_ => true).For(Session), call => call.Id == id);
        var read = document.Records[3].Event.SourceId;
        var rule = document.Records[5].Event.SourceId;
        var write = document.Records[8].Event.SourceId;
        var bash = document.Records[11].Event.SourceId;

        // Awaiting its return frame, the record alone says only that no return is recorded; "Working" needs a running process.
        Assert.Equal((ToolCallState.ReturnNotReported, true), (Call(4, read).State, Call(4, read).AwaitingReturn));
        Assert.Equal("Read · 14:02:07 · return not reported", ToolCallPresentation.Line(Call(4, read)));
        Assert.Equal("Working · Read since 14:02:07", ToolCallPresentation.Line(Running(4, read)));
        Assert.Equal("Read · 14:02:07 · returned 14:02:08", ToolCallPresentation.Line(Call(5, read)));
        Assert.Equal("Read · 14:02:07 · returned 14:02:08", ToolCallPresentation.Line(Running(5, read)));

        // The mind host's delivery (seq 7) is recorded and drawn on its own. It names a packet, not a call, so it closes nothing:
        // the call to read_decision stays open until Claude Code's own return frame (seq 8).
        Assert.Single(document.At(7).Deliveries);
        Assert.Equal((ToolCallState.ReturnNotReported, true, (DateTimeOffset?)null), (Call(7, rule).State, Call(7, rule).AwaitingReturn, Call(7, rule).ReturnedAt));
        Assert.Equal("Working · read_decision since 14:02:09", ToolCallPresentation.Line(Running(7, rule)));
        Assert.Equal("read_decision · 14:02:09 · returned 14:02:11", ToolCallPresentation.Line(Call(8, rule)));
        Assert.Equal(Start.AddSeconds(11), Call(8, rule).ReturnedAt);

        // A write is named by its file only once the recorded file observation of that same call is there.
        Assert.Equal("Working · Write since 14:02:12", ToolCallPresentation.Line(Running(9, write)));
        Assert.Equal("Write · 14:02:12 · returned 14:02:14", ToolCallPresentation.Line(Call(10, write)));
        Assert.Equal("Write ImportBatch.cs · 14:02:12 · returned 14:02:14", ToolCallPresentation.Line(Call(11, write)));

        // A call with no return frame stops awaiting it when its turn ends, even while its process still runs, and stays so.
        Assert.Equal("Working · Bash since 14:02:15", ToolCallPresentation.Line(Running(12, bash)));
        Assert.Equal((ToolCallState.ReturnNotReported, false), (Running(13, bash).State, Running(13, bash).AwaitingReturn));
        Assert.Equal("Bash · 14:02:15 · return not reported", ToolCallPresentation.Line(Running(13, bash)));
        Assert.Equal("Bash · 14:02:15 · return not reported", ToolCallPresentation.Line(Running(14, bash)));
        Assert.Empty(document.At(14).ToolCalls.Resolve(_ => true).OpenFor(Session));

        // The projection holds no word of a call's arguments or output: the record has none.
        Assert.Equal(new[] { "Read", "read_decision", "Write ImportBatch.cs", "Bash" }, document.At(14).ToolCalls.For(Session).Select(call => call.Label));
        // The tooltip states every field the record holds, with its value, and that arguments and output are not recorded.
        Assert.Equal("Recorded: the tool’s name, its native call id, the type, protocol, digest, size and position of the frame that " +
            "reported it, and the time it arrived. Its arguments and its output are not recorded.", ToolCallPresentation.Recorded);
        Assert.Equal(ToolCallPresentation.Recorded +
            "\nTool mcp__constellate__read_decision · call id toolu_rule" +
            "\nCall frame sha256:" + "4".PadLeft(64, '0') + " · 120 bytes · run " + Run + " · frame 4 · block 0 · received 14:02:09" +
            "\nReturn frame sha256:" + "5".PadLeft(64, '0') + " · 120 bytes · run " + Run + " · frame 5 · block 0 · received 14:02:11" +
            "\nTimes are UTC.", ToolCallPresentation.Tip(Call(8, rule)));
        Assert.Equal(ToolCallPresentation.Recorded +
            "\nTool mcp__constellate__read_decision · call id toolu_rule" +
            "\nCall frame sha256:" + "4".PadLeft(64, '0') + " · 120 bytes · run " + Run + " · frame 4 · block 0 · received 14:02:09" +
            "\nReturn frame not reported\nTimes are UTC.", ToolCallPresentation.Tip(Running(7, rule)));
        Assert.EndsWith("\nReturn frame not reported\nTimes are UTC.", ToolCallPresentation.Tip(Call(14, bash)), StringComparison.Ordinal);
        Assert.Equal("Tool name not reported", ToolCallProjection.Label(null, null));
        Assert.Equal("propose_revision", ToolCallProjection.Label("mcp__constellate__propose_revision", "ignored.cs"));
    }

    /// <summary>
    /// "Working" and the ring show only while this app runs the process that reported the call. A recording, a ledger the
    /// window only follows, and history give no such knowledge, at the live moment or with later frames recorded: the call
    /// reads "return not reported". The ledger below stops at the call to Bash.
    /// </summary>
    [AvaloniaFact]
    public void AnUnreturnedCallIsDrawnAtWorkOnlyWhileThisAppRunsItsProcess()
    {
        string Line(ReplayController controller) => ToolCallPresentation.Line(controller.ToolCalls.For(Session)[^1]);
        const string Working = "Working · Bash since 14:02:15", NotReported = "Bash · 14:02:15 · return not reported";

        // The record alone does not say whether the process still runs.
        var bash = Ledger(12).At(12).ToolCalls.For(Session)[^1];
        Assert.Equal((ToolCallState.ReturnNotReported, true), (bash.State, bash.AwaitingReturn));
        // Nor does a later frame of the same process, seen from history.
        var history = new ReplayController(ReplayDocument.Connected(Workspace, Recording()));
        history.Seek(12);
        Assert.Equal(NotReported, Line(history));
        // Nor a store recording at its last moment.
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
            // The latest moment of a live ledger this window follows, but launched nothing: not at work.
            Assert.True(controller.FollowingLive && controller.FeedAvailable);
            Assert.Equal(NotReported, Line(controller));
            Assert.Empty(canvas.WorkingSessions);
            Assert.Empty(canvas.VisibleWorkLabels);
            Assert.False(canvas.WorkMotionRunning);
            Assert.Equal(NotReported, Rows(window, "ConversationToolCall")[^1]);
            Assert.Empty(Rows(window, "ConversationWorkingNote"));

            // The app runs the process that reported the call: at work, and the ring turns at the live moment.
            controller.OwnedProcessRunning = call => call.Session == Session;
            controller.Select(Session, InspectorTab.Conversation); Settle();
            Assert.Equal(Working, Line(controller));
            Assert.Equal(new[] { Session }, canvas.WorkingSessions);
            Assert.Equal(new[] { "Bash" }, canvas.VisibleWorkLabels);
            Assert.True(canvas.WorkRingTurns);
            Assert.Equal(Working, Rows(window, "ConversationToolCall")[^1]);

            // The process stopped: the same recorded frame, no ring, no name, no motion.
            controller.OwnedProcessRunning = _ => false;
            controller.Select(Session, InspectorTab.Conversation); Settle();
            Assert.Equal(NotReported, Line(controller));
            Assert.Empty(canvas.WorkingSessions);
            Assert.Empty(canvas.VisibleWorkLabels);
            Assert.False(canvas.WorkMotionRunning);
            Assert.Equal(NotReported, Rows(window, "ConversationToolCall")[^1]);

            // In history, while the process runs, the call is still at work, and the ring is still.
            controller.OwnedProcessRunning = call => call.Session == Session;
            controller.Seek(12); Settle();
            Assert.Equal(Working, Line(controller));
            Assert.Equal(new[] { Session }, canvas.WorkingSessions);
            Assert.False(canvas.WorkRingTurns, "In history the ring is still.");
        }
        finally { window.Close(); }
    }

    /// <summary>
    /// The mind host's delivery records the packet it gave, not the call it answered, so in no order does a delivery close a
    /// call or name a packet on it: each call to read_decision is closed by its own return frame.
    /// </summary>
    [Fact]
    public void NoDeliveryClosesACallOrNamesItsPacketInAnyOrder()
    {
        static void AssertNoPacket(ReplayDocument document)
        {
            for (var seq = 1L; seq <= document.LastSequence; seq++)
                foreach (var call in document.At(seq).ToolCalls.Resolve(_ => true).Calls)
                {
                    Assert.DoesNotContain("packet", ToolCallPresentation.Tip(call), StringComparison.Ordinal);
                    Assert.DoesNotContain("rule given", ToolCallPresentation.Line(call), StringComparison.Ordinal);
                    Assert.Equal(call.ReturnedAt is not null, call.State == ToolCallState.Returned);
                }
        }

        // Two calls to read_decision in one frame, answered in the other order.
        var parallel = new Builder();
        parallel.Frame("run-1", 1, 2, SceneKind.HarnessObserved, "system", subtype: "init", native: "n1");
        parallel.Frame("run-1", 2, 5, SceneKind.ToolCalled, "assistant", 0, "toolu_a", ToolCallProjection.ReadDecision);  // seq 4
        parallel.Frame("run-1", 2, 5, SceneKind.ToolCalled, "assistant", 1, "toolu_b", ToolCallProjection.ReadDecision);  // seq 5
        parallel.Delivery("packet-for-b", 6);                                                                               // seq 6
        parallel.Delivery("packet-for-a", 7);                                                                               // seq 7
        parallel.Frame("run-1", 3, 8, SceneKind.ToolReturned, "user", 0, "toolu_a", ToolCallProjection.ReadDecision);      // seq 8
        parallel.Frame("run-1", 4, 9, SceneKind.ToolReturned, "user", 0, "toolu_b", ToolCallProjection.ReadDecision);      // seq 9
        var both = parallel.Document();
        Assert.All(both.At(7).ToolCalls.Resolve(_ => true).For(Session), call => Assert.Equal(ToolCallState.Open, call.State));
        Assert.Equal(new[] { "read_decision · 14:02:05 · returned 14:02:08", "Working · read_decision since 14:02:05" },
            both.At(8).ToolCalls.Resolve(_ => true).For(Session).Select(ToolCallPresentation.Line));
        Assert.Equal(new[] { "read_decision · 14:02:05 · returned 14:02:08", "read_decision · 14:02:05 · returned 14:02:09" },
            both.At(9).ToolCalls.For(Session).Select(ToolCallPresentation.Line));
        AssertNoPacket(both);

        // A recorder that lags: delivery A is recorded before A's call frame, and delivery B after A's call frame but before A's
        // own return frame. A returns at 14:02:06.0, by its own frame; B is still open until 14:02:07.
        var lagging = new Builder();
        lagging.Frame("run-1", 1, 2, SceneKind.HarnessObserved, "system", subtype: "init", native: "n1");
        lagging.Delivery("packet-a", 5.1);                                                                                  // seq 4
        lagging.Frame("run-1", 2, 5.2, SceneKind.ToolCalled, "assistant", 0, "toolu_a", ToolCallProjection.ReadDecision);  // seq 5
        lagging.Delivery("packet-b", 5.8);                                                                                  // seq 6
        lagging.Frame("run-1", 3, 6, SceneKind.ToolReturned, "user", 0, "toolu_a", ToolCallProjection.ReadDecision);       // seq 7
        lagging.Frame("run-1", 4, 6.5, SceneKind.ToolCalled, "assistant", 0, "toolu_b", ToolCallProjection.ReadDecision);  // seq 8
        lagging.Frame("run-1", 5, 7, SceneKind.ToolReturned, "user", 0, "toolu_b", ToolCallProjection.ReadDecision);       // seq 9
        var lag = lagging.Document();
        Assert.Equal("Working · read_decision since 14:02:05", ToolCallPresentation.Line(lag.At(6).ToolCalls.Resolve(_ => true).For(Session)[0]));
        Assert.Equal(new[] { "read_decision · 14:02:05 · returned 14:02:06", "read_decision · 14:02:06 · returned 14:02:07" },
            lag.At(9).ToolCalls.For(Session).Select(ToolCallPresentation.Line));
        AssertNoPacket(lag);

        // A call of an earlier process has no return. The chat goes on in a second process, whose delivery is recorded just before
        // the frame of the call it answered.
        var runs = new Builder();
        runs.Frame("run-1", 1, 2, SceneKind.HarnessObserved, "system", subtype: "init", native: "n1");
        runs.Frame("run-1", 2, 5, SceneKind.ToolCalled, "assistant", 0, "toolu_old", ToolCallProjection.ReadDecision);     // seq 4
        runs.Frame("run-2", 1, 50, SceneKind.HarnessObserved, "system", subtype: "init", native: "n1");                    // seq 5
        runs.Delivery("packet-new", 60);                                                                                    // seq 6
        runs.Frame("run-2", 2, 60.2, SceneKind.ToolCalled, "assistant", 0, "toolu_new", ToolCallProjection.ReadDecision);  // seq 7
        runs.Frame("run-2", 3, 61, SceneKind.ToolReturned, "user", 0, "toolu_new", ToolCallProjection.ReadDecision);       // seq 8
        var later = runs.Document();
        foreach (var at in new long[] { 5, 6, 7, 8 })
        {
            var old = later.At(at).ToolCalls.Resolve(_ => true).For(Session)[0];
            Assert.Equal((ToolCallState.ReturnNotReported, false), (old.State, old.AwaitingReturn));
            Assert.Equal("read_decision · 14:02:05 · return not reported", ToolCallPresentation.Line(old));
        }
        Assert.Equal("read_decision · 14:03:00 · returned 14:03:01", ToolCallPresentation.Line(later.At(8).ToolCalls.For(Session)[1]));
        AssertNoPacket(later);

        // One call open and one delivery: the call still waits for its own return frame.
        var single = new Builder();
        single.Frame("run-1", 1, 2, SceneKind.HarnessObserved, "system", subtype: "init", native: "n1");
        single.Frame("run-1", 2, 5, SceneKind.ToolCalled, "assistant", 0, "toolu_one", ToolCallProjection.ReadDecision);
        single.Delivery("packet-one", 6);
        var one = single.Document();
        Assert.Equal((ToolCallState.ReturnNotReported, true), (one.At(5).ToolCalls.For(Session)[0].State, one.At(5).ToolCalls.For(Session)[0].AwaitingReturn));
        Assert.Equal(ToolCallState.Open, one.At(5).ToolCalls.Resolve(_ => true).For(Session)[0].State);
        AssertNoPacket(one);
    }

    /// <summary>
    /// On a half-hour axis: four calls within a second stack in four rows; twelve within a second are one bracket over their
    /// recorded span with their count; a lone call keeps its bead; and the call whose return never came, just before the session
    /// ended, keeps a bead that covers its call and stops at the session's end. No bead is moved off its time.
    /// </summary>
    [AvaloniaFact]
    public void BeadsStayAtTheirTimesInUpToFourRowsAndADenserBurstIsOneBracketWithItsCount()
    {
        var dense = new Builder();
        var returns = new Dictionary<string, double>(StringComparer.Ordinal);
        var called = new Dictionary<string, double>(StringComparer.Ordinal);
        var ordinal = 0;
        void Call(string id, string tool, double at, double? returned)
        {
            dense.Frame("run-1", ++ordinal, at, SceneKind.ToolCalled, "assistant", 0, id, tool);
            called[id] = at;
            if (returned is not { } back) return;
            dense.Frame("run-1", ++ordinal, back, SceneKind.ToolReturned, "user", 0, id, tool);
            returns[id] = back;
        }
        dense.Frame("run-1", ++ordinal, 2, SceneKind.HarnessObserved, "system", subtype: "init", native: "n1");
        for (var index = 0; index < 4; index++) Call("toolu_four_" + index, "Read", 30 + index * 0.2, 30.1 + index * 0.2);
        for (var index = 0; index < 12; index++) Call("toolu_burst_" + index, "Grep", 200 + index * 0.1, 200.05 + index * 0.1);
        Call("toolu_alone", "Read", 600, 601);
        Call("toolu_bash", "Bash", 900, null);
        dense.Frame("run-1", ++ordinal, 900.5, SceneKind.HarnessObserved, "result", subtype: "success", native: "n1");
        dense.Add(Builder.Event("fixture:end", 901, Session, SceneKind.SessionEnded, new { }), true);
        dense.Add(Builder.Event("fixture:other", 1190, "session:other", SceneKind.SessionStarted, new { role = "Reviewer" }), true);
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
            double X(double second) => timeline.AxisX(Start.AddSeconds(second))!.Value;
            var end = X(901);
            Assert.True(X(1190) - X(2) > 150, "The axis is long: a second is less than a pixel.");

            // The burst: one bracket from its first call to its last return, with its count, inside the session.
            var burst = Assert.Single(timeline.ToolBursts);
            Assert.Equal(Enumerable.Range(0, 12).Select(index => "toolu_burst_" + index).Order(StringComparer.Ordinal),
                burst.Calls.Select(id => dense.Records.Single(record => record.Event.SourceId == id).Event.Payload.GetProperty("Cli").GetProperty("toolCallId")
                    .GetString()!).Order(StringComparer.Ordinal));
            Assert.Equal("12 calls", burst.Label);
            Assert.InRange(burst.Bounds.Left, X(200) - 6.5, X(200) + 0.5);
            Assert.InRange(burst.Bounds.Right, X(201.15) - 0.5, end + 0.5);

            // Each other call keeps its own bead at its own time.
            Assert.Equal(6, timeline.ToolBeads.Count);
            foreach (var (id, state, bounds) in timeline.ToolBeads)
            {
                var call = dense.Records.Single(record => record.Event.SourceId == id).Event.Payload.GetProperty("Cli").GetProperty("toolCallId").GetString()!;
                var at = X(called[call]);
                Assert.True(bounds.Left <= at + 0.5 && bounds.Left >= at - 6.5, $"{call} starts at {bounds.Left}, its call is at {at}.");
                Assert.True(bounds.Right >= at - 0.5, $"{call} covers its call.");
                if (returns.TryGetValue(call, out var back)) Assert.True(bounds.Right >= Math.Min(X(back), end) - 0.5, $"{call} reaches its return.");
                Assert.True(bounds.Right <= end + 0.5, $"{call} ends at {bounds.Right}, past the session's end at {end}.");
                Assert.Equal(call == "toolu_bash" ? ToolCallState.ReturnNotReported : ToolCallState.Returned, state);
            }
            // The four calls within a second take four rows, and no two beads touch.
            Assert.Equal(4, timeline.ToolBeads.Take(4).Select(bead => bead.Bounds.Top).Distinct().Count());
            AssertSeparate(timeline);
            var legend = window.GetLogicalDescendants().OfType<TextBlock>().Single(block => block.Text?.StartsWith("▭ task request", StringComparison.Ordinal) == true);
            Assert.EndsWith("▬ tool call, to its return · hollow while open · dashed: return not reported · bracket: a burst, with its count",
                legend.Text, StringComparison.Ordinal);
            Capture(window, "agent-at-work-dense-timeline.png");
        }
        finally { window.Close(); }
    }

    /// <summary>
    /// Near the session's recorded end the limit holds for a burst too: forty calls in the last two seconds, and forty whose
    /// return frames were recorded after that end. Each is one bracket that keeps its minimum width by reaching back over its
    /// calls and never runs past the end.
    /// </summary>
    [AvaloniaFact]
    public void ABurstNearTheSessionsEndNeverRunsPastItEvenWhenItsReturnsAreRecordedLater()
    {
        foreach (var returnsAfterTheEnd in new[] { false, true })
        {
            var dense = new Builder();
            var ordinal = 0;
            var first = returnsAfterTheEnd ? 899.5 : 897;
            var step = returnsAfterTheEnd ? 0.01 : 0.05;
            dense.Frame("run-1", ++ordinal, 2, SceneKind.HarnessObserved, "system", subtype: "init", native: "n1");
            for (var index = 0; index < 40; index++)
            {
                dense.Frame("run-1", ++ordinal, first + index * step, SceneKind.ToolCalled, "assistant", 0, "toolu_" + index, "Grep");
                if (!returnsAfterTheEnd)
                    dense.Frame("run-1", ++ordinal, first + index * step + 0.02, SceneKind.ToolReturned, "user", 0, "toolu_" + index, "Grep");
            }
            dense.Add(Builder.Event("fixture:end", 900, Session, SceneKind.SessionEnded, new { }), true);
            // A recorder that lags: the returns arrive five seconds after the session's recorded end.
            if (returnsAfterTheEnd)
                for (var index = 0; index < 40; index++)
                    dense.Frame("run-1", ++ordinal, 905 + index * 0.01, SceneKind.ToolReturned, "user", 0, "toolu_" + index, "Grep");
            dense.Add(Builder.Event("fixture:other", 1190, "session:other", SceneKind.SessionStarted, new { role = "Reviewer" }), true);
            var (timeline, window) = ShowTimeline(dense.Document());
            try
            {
                double X(double second) => timeline.AxisX(Start.AddSeconds(second))!.Value;
                var end = X(900);
                Assert.True(X(1190) - X(2) > 150 && X(900) - X(first) < 6, "The axis is long: the burst is narrower than a bead.");
                var burst = Assert.Single(timeline.ToolBursts);
                Assert.Equal(("40 calls", 40), (burst.Label, burst.Calls.Count));
                Assert.Empty(timeline.ToolBeads);
                Assert.True(burst.Bounds.Right <= end + 0.5, $"The bracket ends at {burst.Bounds.Right}, past the session's end at {end}.");
                Assert.True(burst.Bounds.Right >= X(first + 39 * step) - 0.5, "The bracket covers its last call.");
                Assert.InRange(burst.Bounds.Left, X(first) - 6.5, X(first) + 0.5);
            }
            finally { window.Close(); }
        }
    }

    /// <summary>
    /// The axis reaches a call's recorded return when that is the latest recorded moment. Here a record of another session,
    /// observed earlier, came in after the return, so the return is later than every other recorded time. The session has no
    /// end: the bead reaches its return.
    /// </summary>
    [AvaloniaFact]
    public void TheAxisReachesACallsReturnWhenItIsTheLatestRecordedMoment()
    {
        var late = new Builder();
        late.Frame("run-1", 1, 2, SceneKind.HarnessObserved, "system", subtype: "init", native: "n1");
        late.Frame("run-1", 2, 100, SceneKind.ToolCalled, "assistant", 0, "toolu_long", "Bash");
        late.Frame("run-1", 3, 1000, SceneKind.ToolReturned, "user", 0, "toolu_long", "Bash");
        late.Add(Builder.Event("fixture:other", 300, "session:other", SceneKind.SessionStarted, new { role = "Reviewer" }), true);
        var document = late.Document();
        var projection = TimelineProjection.Create(document, document.At(document.LastSequence));
        Assert.Equal(Start.AddSeconds(1000), projection.ObservedThrough);
        Assert.True(projection.Through >= Start.AddSeconds(1000), $"The axis ends at {projection.Through}, before the return.");

        var (timeline, window) = ShowTimeline(document);
        try
        {
            double X(double second) => timeline.AxisX(Start.AddSeconds(second))!.Value;
            var (_, state, bounds) = Assert.Single(timeline.ToolBeads);
            Assert.Equal(ToolCallState.Returned, state);
            Assert.InRange(bounds.Left, X(100) - 0.5, X(100) + 0.5);
            Assert.InRange(bounds.Right, X(1000) - 0.5, X(1000) + 0.5);
        }
        finally { window.Close(); }
    }

    /// <summary>The Timeline of a recording at its last moment.</summary>
    private static (TimelineCanvas Timeline, Window Window) ShowTimeline(ReplayDocument document)
    {
        var controller = new ReplayController(document);
        controller.Seek(document.LastSequence);
        controller.SetView(ReplayView.Timeline);
        var window = App.CreateWindow(controller);
        window.Width = 1440; window.Height = 900;
        window.Show();
        Settle();
        return (window.GetLogicalDescendants().OfType<TimelineCanvas>().Single(), window);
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
        internal IReadOnlyList<RecordedEvent> Records => records;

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

    /// <summary>A window that runs the session's process (here a stand-in for the owner's process state) draws its open call.</summary>
    [AvaloniaFact]
    public void AnOpenCallShowsAWorkingRingAndItsNameThatFadeOnItsOwnReturnFrameAndLessMotionHoldsStill()
    {
        var controller = new ReplayController(Ledger(6)) { OwnedProcessRunning = call => call.Session == Session };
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

            // The rule is given: the delivery line draws from the delivery record, and the call stays open, ring and all.
            controller.Receive(Ledger(7)); Settle();
            Assert.Single(canvas.DeliveryLines);
            Assert.True(canvas.MarkMotionRunning, "The delivery line arrives.");
            Assert.Equal(new[] { Session }, canvas.WorkingSessions);
            Assert.Equal(new[] { "read_decision" }, canvas.VisibleWorkLabels);
            Assert.True(canvas.WorkRingTurns);
            Assert.Equal(WorkspaceCanvas.RingTick, canvas.WorkTick);

            // Claude Code's own return frame closes the call: the ring goes and the name starts to fade.
            controller.Receive(Ledger(8)); Settle();
            Assert.Empty(canvas.WorkingSessions);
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

            // History is still: while its process runs, an open call in the past keeps its ring and its name, and nothing turns.
            controller.Seek(7); Settle();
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
            // A recording: no process runs, so the call awaiting its return is not drawn at work.
            Assert.Equal(new[]
            {
                "Read · 14:02:07 · returned 14:02:08", "read_decision · 14:02:09 · returned 14:02:11",
                "Write ImportBatch.cs · 14:02:12 · returned 14:02:14", "Bash · 14:02:15 · return not reported"
            }, Rows(window, "ConversationToolCall"));
            controller.OwnedProcessRunning = call => call.Session == Session;
            controller.Seek(12); Settle();
            Assert.Equal("Working · Bash since 14:02:15", Rows(window, "ConversationToolCall")[^1]);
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
            Assert.EndsWith("▬ tool call, to its return · hollow while open · dashed: return not reported · bracket: a burst, with its count",
                legend.Text, StringComparison.Ordinal);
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
            Assert.True(controller.Scene.ToolCalls.For(session.Id).Single(call => call.Tool == ToolCallProjection.ReadDecision).AwaitingReturn);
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
            // The host's delivery drew its line from its own record; the call was closed by Claude Code's own return frame.
            Assert.Single(controller.Scene.Deliveries);
            Assert.NotNull(calls[1].ReturnedAt);
            // The turn ended while the process still runs, ready for a follow-up: the call to Bash is not at work.
            Assert.True(owner.OwnedProcessRunning(calls[2]));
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

    /// <summary>
    /// The checkpoint workflow's sessions are launched by this app too. A role's call is drawn at work while the role's process
    /// runs; when that process stops with the call open and nothing recorded ends it, the call reads "return not reported" and
    /// the hexagon has no ring, at the live moment. The role runs <see cref="ClaudeWorkflowTests.ControlledClaude"/>.
    /// </summary>
    [AvaloniaFact]
    public async Task AWorkflowRolesCallIsDrawnAtWorkOnlyWhileItsProcessRuns()
    {
        var ct = TestContext.Current.CancellationToken;
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        var held = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        ClaudeWorkflowTests.ControlledClaude? coding = null;
        var options = paths.Options with { Harness = HarnessId.ClaudeCode, ClaudeExecutablePath = paths.Options.DotnetPath };
        var owner = await LiveWorkspaceSession.OpenAsync(options, action => Dispatcher.UIThread.Post(action), inputs => coding = new(inputs)
        {
            Fault = "exit-with-call-open",
            WhileCallOpen = async (role, tool) =>
            {
                if (role != CodingRole.Importer || tool != "read_decision") return;
                held.TrySetResult();
                await release.Task;
            }
        }, ct);
        MainWindow? window = null;
        Task? generation = null;
        try
        {
            window = App.CreateLiveWindow(owner);
            window.Width = 1440; window.Height = 900;
            window.Show();
            Settle();
            var controller = owner.Controller;
            var importer = coding!.Inputs.Scopes[CodingRole.Importer].Session;
            generation = Task.Run(() => owner.GenerateBaselineOnceAsync(ct), ct);
            await held.Task.WaitAsync(TimeSpan.FromSeconds(30), ct);
            await UntilAsync(owner, () => controller.ToolCalls.OpenFor(importer).Any(call => call.Tool == ToolCallProjection.ReadDecision),
                "the role's call to read_decision is open", paths.Root);

            // The role's process runs: its call is at work.
            var canvas = ShowConversation(window, controller, importer);
            var call = controller.ToolCalls.OpenFor(importer).Single();
            Assert.True(owner.OwnedProcessRunning(call));
            Assert.True(coding.ProcessRunning(CodingRole.Importer));
            Assert.Equal(new[] { importer }, canvas.WorkingSessions);
            Assert.Equal(new[] { "read_decision" }, canvas.VisibleWorkLabels);
            Assert.True(canvas.WorkRingTurns);
            Assert.Matches(@"^Working · read_decision since \d\d:\d\d:\d\d$", Rows(window, "ConversationToolCall")[^1]);
            Capture(window, "agent-at-work-workflow-role-open.png");

            // The process stops with the call open. No return, no result and no end are recorded for it.
            release.TrySetResult();
            try { await generation.WaitAsync(TimeSpan.FromSeconds(30), ct); } catch (Exception error) when (error is not OperationCanceledException) { }
            await UntilAsync(owner, () => !coding.ProcessRunning(CodingRole.Importer) && controller.ToolCalls.OpenFor(importer).Count == 0,
                "the role's process stopped", paths.Root);
            canvas = ShowConversation(window, controller, importer);
            var stopped = controller.ToolCalls.For(importer).Single(item => item.Id == call.Id);
            Assert.Equal((ToolCallState.ReturnNotReported, true), (stopped.State, stopped.AwaitingReturn));
            Assert.Null(controller.Scene.Sessions[importer].Ended);
            Assert.True(controller.FollowingLive && controller.FeedAvailable, "The window follows the live ledger.");
            Assert.False(owner.OwnedProcessRunning(stopped));
            Assert.Empty(canvas.WorkingSessions);
            Assert.Empty(canvas.VisibleWorkLabels);
            Assert.False(canvas.WorkMotionRunning);
            Assert.Matches(@"^read_decision · \d\d:\d\d:\d\d · return not reported$", Rows(window, "ConversationToolCall")[^1]);
            Capture(window, "agent-at-work-workflow-role-stopped.png");
        }
        finally
        {
            release.TrySetResult();
            if (window is not null) { window.Close(); await window.ConnectionShutdown; }
            if (generation is not null) try { await generation.WaitAsync(TimeSpan.FromSeconds(30)); } catch { }
            await owner.DisposeAsync();
        }
    }

    /// <summary>
    /// The same rule through the product's own owner of the workflow roles, with its own launch and recorder: the Importer role
    /// runs <see cref="ControlledRoleClaudeChild"/>, which reports a call to Read and holds it open. While that process runs the
    /// call is at work. When the process exits with the call open, the owner reports it before its attempt has settled, and the
    /// window redraws from that report alone: the Conversation row reads "return not reported" and the ring goes, while the
    /// ledger is not read again and no new record reaches the window.
    /// </summary>
    [AvaloniaFact]
    public async Task TheRoleOwnerEndsWorkWhenItsProcessExitsAndTheWindowRedrawsWithoutANewRecord()
    {
        var ct = TestContext.Current.CancellationToken;
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        LiveCodingInputs? inputs = null;
        LiveClaudeCodingRun? coding = null;
        var options = paths.Options with { Harness = HarnessId.ClaudeCode, ClaudeExecutablePath = ControlledOwnedClaudeChild.Executable };
        var owner = await LiveWorkspaceSession.OpenAsync(options, action => Dispatcher.UIThread.Post(action), value =>
        {
            inputs = value;
            return coding = Assert.IsType<LiveClaudeCodingRun>(LiveWorkspaceSession.CreateCodingOwner(value));
        }, ct);
        var control = Path.Combine(inputs!.ParentDirectory, ControlledRoleClaudeChild.ControlFolder);
        Directory.CreateDirectory(control);
        // Each report of the owner that a process of its roles changed: whether it then counts the Importer's process as running,
        // and whether the Importer's attempt has settled its facts.
        var reports = new List<(bool Running, bool Settled)>();
        void Report() { lock (reports) reports.Add((coding!.ProcessRunning(CodingRole.Importer), coding.Execution(CodingRole.Importer) is not null)); }
        owner.OwnedBriefActivityChanged += Report;
        MainWindow? window = null;
        Task<BaselineGenerationStatus>? generation = null;
        try
        {
            window = App.CreateLiveWindow(owner);
            window.Width = 1440; window.Height = 900;
            window.Show();
            Settle();
            var controller = owner.Controller;
            var importer = inputs.Scopes[CodingRole.Importer].Session;
            Assert.False(coding!.ProcessRunning(CodingRole.Importer));
            generation = Task.Run(() => owner.GenerateBaselineOnceAsync(ct), ct);
            await UntilAsync(owner, () => File.Exists(Path.Combine(control, ControlledRoleClaudeChild.HoldingFile)) &&
                controller.ToolCalls.OpenFor(importer).Any(call => call.Tool == "Read"), "the role's call to Read is open", control);

            // The role's process runs: the owner says so, and its call is at work.
            var canvas = ShowConversation(window, controller, importer);
            var call = controller.ToolCalls.OpenFor(importer).Single();
            Assert.Equal(ControlledRoleClaudeChild.CallId, controller.Document.Records.Single(record => record.Event.SourceId == call.Id)
                .Event.Payload.GetProperty("Cli").GetProperty("toolCallId").GetString());
            Assert.True(coding.ProcessRunning(CodingRole.Importer));
            Assert.True(owner.OwnedProcessRunning(call));
            Assert.Equal(new[] { importer }, canvas.WorkingSessions);
            Assert.Equal(new[] { "Read" }, canvas.VisibleWorkLabels);
            Assert.True(canvas.WorkRingTurns);
            Assert.Matches(@"^Working · Read since \d\d:\d\d:\d\d$", Rows(window, "ConversationToolCall")[^1]);
            lock (reports) Assert.Empty(reports);

            // The process exits with the call open. From here the ledger is not read again: only the owner's report can redraw.
            var records = controller.Document.Records.Count;
            await File.WriteAllTextAsync(Path.Combine(control, ControlledRoleClaudeChild.ReleaseFile), "", ct);
            for (var attempt = 0; attempt < 400 && Rows(window, "ConversationToolCall")[^1].StartsWith("Working", StringComparison.Ordinal); attempt++)
            {
                await Task.Delay(50, ct);
                Settle();
            }
            Assert.Matches(@"^Read · \d\d:\d\d:\d\d · return not reported$", Rows(window, "ConversationToolCall")[^1]);
            Assert.Empty(canvas.WorkingSessions);
            Assert.Empty(canvas.VisibleWorkLabels);
            Assert.False(canvas.WorkMotionRunning);
            Assert.Equal(records, controller.Document.Records.Count);

            // The owner's first report came when the process had ended and before its attempt had settled: not running even then.
            Assert.Equal(BaselineGenerationState.Unconfirmed, (await generation.WaitAsync(TimeSpan.FromSeconds(60), ct)).State);
            lock (reports) Assert.Equal((false, false), reports[0]);
            Assert.False(coding.ProcessRunning(CodingRole.Importer));
            Capture(window, "agent-at-work-workflow-role-owner-stopped.png");

            // Nothing recorded ends the call: no return, no result and no end.
            await owner.RefreshAsync(ct);
            Settle();
            var stopped = controller.ToolCalls.For(importer).Single(item => item.Id == call.Id);
            Assert.Equal((ToolCallState.ReturnNotReported, true), (stopped.State, stopped.AwaitingReturn));
            Assert.Null(controller.Scene.Sessions[importer].Ended);
            Assert.False(owner.OwnedProcessRunning(stopped));
        }
        finally
        {
            owner.OwnedBriefActivityChanged -= Report;
            File.WriteAllText(Path.Combine(control, ControlledRoleClaudeChild.ReleaseFile), "");
            if (window is not null) { window.Close(); await window.ConnectionShutdown; }
            if (generation is not null) try { await generation.WaitAsync(TimeSpan.FromSeconds(60)); } catch { }
            await owner.DisposeAsync();
        }
    }

    /// <summary>The Workspace canvas, with the session's thread open beside it.</summary>
    private static WorkspaceCanvas ShowConversation(Window window, ReplayController controller, string session)
    {
        controller.SetView(ReplayView.Workspace); Settle();
        if (window.GetLogicalDescendants().OfType<Button>().FirstOrDefault(button => button.Name == "WorkspaceActivity") is
            { IsEffectivelyVisible: true, IsEffectivelyEnabled: true }) Click(window, "WorkspaceActivity");
        controller.Select(session, InspectorTab.Conversation); Settle();
        return window.GetLogicalDescendants().OfType<WorkspaceCanvas>().Single();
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
