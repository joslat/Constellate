using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Constellate.Store.Relate;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// The Timeline gets room to breathe (7 December, finding on the final-1 walkthrough): labels of one lane sat in the band of
/// the next, and in a session lane the call bracket's count, a burst's count, the diamonds and the file names crowded and
/// overlapped. Each lane now reserves rows for what it holds.
/// </summary>
public sealed class TimelineRoomTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static readonly (double Width, double Height)[] Sizes = [(1586, 993), (1280, 800)];

    [AvaloniaFact]
    public async Task TheFinalOneLedgerHasRoomOnTheTimeline()
    {
        var document = await FinalOne();
        Assert.SkipWhen(document is null, "The final-1 store is not on this machine (D:\\Constellate\\live\\final-1\\.relate\\store).");
        Check(document!, "final-1");
    }

    [AvaloniaFact]
    public void TheCheckpointStoryHasRoomOnTheTimeline() => Check(ReplayTests.Story(), "checkpoint-story");

    [AvaloniaFact]
    public async Task TheRecordedCheckpointDemoHasRoomOnTheTimeline()
    {
        await using var replay = await Recorded();
        Check(replay.Document, "checkpoint-recorded");
    }

    [AvaloniaFact]
    public void ADenseSessionLaneHasRoomOnTheTimeline() => Check(Dense(), "dense-lane");

    /// <summary>
    /// Nothing is dropped for want of room. A file whose caption fits in neither row, beside two checks' captions, is counted on
    /// the nearest check's caption; a file whose name is wider than the lane has no caption of its own, and no other caption is
    /// placed in its band, so a small "+1" is written beside its mark. Each hover names the file with its recorded time and path.
    /// </summary>
    [AvaloniaFact]
    public void ACaptionWithNoRoomIsCountedNeverDropped()
    {
        var document = Crowded();
        var controller = new ReplayController(document);
        controller.Seek(document.LastSequence);
        controller.SetView(ReplayView.Timeline);
        var window = App.CreateWindow(controller);
        try
        {
            window.Width = 1280; window.Height = 800;
            window.Show();
            Settle(); Settle();
            var timeline = window.GetLogicalDescendants().OfType<TimelineCanvas>().Single();
            Capture(window, "timeline-room-crowded-1280x800.png");
            AssertRoom(timeline, controller.Scene, "crowded");
            var captions = timeline.LaidCaptions;
            var crowded = captions.Single(caption => caption.Counted.Any(mark => mark.Id == "crowded.js@1"));
            Assert.Equal(TimelineMarkKind.Check, crowded.Mark.Kind);
            Assert.Contains("\n09:00:00 · file src/crowded.js", crowded.Description);
            var alone = captions.Single(caption => caption.Mark.Id == "long.js@1");
            Assert.Equal("", alone.Shown);
            Assert.Equal(["long.js@1"], alone.Counted.Select(mark => mark.Id));
            Assert.EndsWith("\nAlso here:\n09:00:00 · file src/" + LongName, alone.Description);
            Assert.Contains(timeline.LaidLabels, label => label.Text == "+1");
        }
        finally { window.Close(); }
    }

    /// <summary>
    /// Lanes stay put while scrubbing and in replay: the rows are planned from the whole record the window holds. From the start
    /// to the end, at every step, every lane drawn has the top it has at the end, and the canvas keeps its height.
    /// </summary>
    [AvaloniaFact]
    public async Task TheFinalOneLanesStayPutWhileScrubbing()
    {
        var document = await FinalOne();
        Assert.SkipWhen(document is null, "The final-1 store is not on this machine (D:\\Constellate\\live\\final-1\\.relate\\store).");
        StayPut(document!, "final-1");
    }

    [AvaloniaFact]
    public async Task TheRecordedCheckpointLanesStayPutWhileScrubbing()
    {
        await using var replay = await Recorded();
        StayPut(replay.Document, "checkpoint-recorded");
    }

    /// <summary>
    /// Every mark of the recorded checkpoint story keeps the x it had on main (6e1e7b1): room is vertical only. The golden was
    /// taken from main's own frame at 1586x993, where the canvas was 1055 wide, the clock at the last sequence, Essential detail.
    /// The window is sized so that the canvas has that width again: what the rails beside it take is not the Timeline's to keep
    /// (8 December: on Linux the navigation rail was measured in another font, the canvas was 1047 wide and every x moved).
    /// </summary>
    [AvaloniaFact]
    public async Task TheRecordedCheckpointMarksKeepMainsPositions()
    {
        await using var replay = await Recorded();
        var golden = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Golden", "timeline-checkpoint-recorded-1586x993.json"))).RootElement;
        var controller = new ReplayController(replay.Document);
        controller.Seek(replay.Document.LastSequence);
        controller.SetView(ReplayView.Timeline);
        var window = App.CreateWindow(controller);
        try
        {
            window.Width = 1586; window.Height = 993;
            window.Show();
            Settle(); Settle();
            var timeline = window.GetLogicalDescendants().OfType<TimelineCanvas>().Single();
            var canvasWidth = golden.GetProperty("CanvasWidth").GetDouble();
            window.Width += canvasWidth - timeline.Bounds.Width;
            Settle(); Settle();
            Assert.Equal(canvasWidth, timeline.Bounds.Width);
            var expected = golden.GetProperty("Marks").EnumerateArray()
                .Select(mark => $"{mark.GetProperty("Lane").GetString()} {mark.GetProperty("Kind").GetString()} {mark.GetProperty("Id").GetString()} " +
                    mark.GetProperty("X").GetDouble().ToString("0.000", System.Globalization.CultureInfo.InvariantCulture))
                .Order(StringComparer.Ordinal).ToArray();
            var actual = timeline.MarkGlyphs.Select(mark => $"{mark.Lane} {mark.Kind} {mark.Id} " +
                    Math.Round(mark.Center.X, 3).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture))
                .Order(StringComparer.Ordinal).ToArray();
            Assert.Equal(expected, actual);
            Assert.Empty(timeline.ToolBeads);
        }
        finally { window.Close(); }
    }

    private static Task<ReplaySession> Recorded()
    {
        var manifest = Path.Combine(AppContext.BaseDirectory, "Story", "recordings", "first-live-claude", "manifest.json");
        return ReplaySession.OpenAsync(new ReplayOptions(Path.Combine(AppContext.BaseDirectory, "Story", "checkpoint-story.events.jsonl"))
            { RecordingManifestPath = manifest }, Ct);
    }

    private static void StayPut(ReplayDocument document, string name)
    {
        var controller = new ReplayController(document);
        controller.Seek(document.LastSequence);
        controller.SetView(ReplayView.Timeline);
        var window = App.CreateWindow(controller);
        try
        {
            window.Width = 1586; window.Height = 993;
            window.Show();
            Settle(); Settle();
            var timeline = window.GetLogicalDescendants().OfType<TimelineCanvas>().Single();
            var end = timeline.LaneBands.ToDictionary(band => band.Lane, band => (band.Top, band.Bottom), StringComparer.Ordinal);
            // The height the canvas asks of its scroll viewer (its frame also fills the viewport, which the footer's legend sets).
            var height = timeline.DesiredSize.Height;
            Assert.True(end.Count > 3, $"{name}: {end.Count} bands at the end.");
            var steps = document.Events.Select(item => item.Seq).Prepend(0).ToArray();
            // Four frames of the replay, for the eye: the first step that draws a lane, a third, two thirds and the end.
            var frames = new[] { -1, steps.Length / 3, 2 * steps.Length / 3, steps.Length - 1 };
            var drawn = 0;
            for (var index = 0; index < steps.Length; index++)
            {
                controller.Seek(steps[index]);
                Settle();
                if (frames[0] < 0 && timeline.LaneBands.Count > 1) frames[0] = index;
                foreach (var (lane, top, bottom) in timeline.LaneBands)
                {
                    Assert.True(end.TryGetValue(lane, out var expected), $"{name} at {steps[index]}: lane {lane} is not drawn at the end.");
                    Assert.True(Math.Abs(expected.Top - top) < 0.01 && Math.Abs(expected.Bottom - bottom) < 0.01,
                        $"{name} at {steps[index]}: lane {lane} runs from {top} to {bottom}, at the end from {expected.Top} to {expected.Bottom}.");
                    drawn++;
                }
                Assert.True(height == timeline.DesiredSize.Height, $"{name} at {steps[index]}: the canvas asks {timeline.DesiredSize.Height}, at the end {height}; " +
                    string.Join(", ", timeline.LaneBands.Select(band => $"{band.Lane} {band.Top}-{band.Bottom}")));
                if (Array.IndexOf(frames, index) is var frame and >= 0 && Out() is not null)
                {
                    Capture(window, $"timeline-room-{name}-replay-{frame + 1}-of-4.png");
                    CaptureCanvas(timeline, $"timeline-room-{name}-replay-{frame + 1}-of-4-canvas.png");
                }
            }
            Assert.True(drawn > steps.Length, $"{name}: {drawn} lane frames over {steps.Length} steps.");
        }
        finally { window.Close(); }
    }

    private static void Check(ReplayDocument document, string name)
    {
        var controller = new ReplayController(document);
        controller.Seek(document.LastSequence);
        controller.SetView(ReplayView.Timeline);
        var window = App.CreateWindow(controller);
        try
        {
            foreach (var (width, height) in Sizes)
            {
                window.Width = width; window.Height = height;
                window.Show();
                Settle(); Settle();
                var timeline = window.GetLogicalDescendants().OfType<TimelineCanvas>().Single();
                var size = $"{width}x{height}";
                Capture(window, $"timeline-room-{name}-{size}.png");
                // The canvas whole, as it scrolls.
                CaptureCanvas(timeline, $"timeline-room-{name}-{size}-canvas.png");
                Dump(timeline, $"timeline-room-{name}-{size}-marks.json");
                AssertRoom(timeline, controller.Scene, size);
                // Full detail names each delivery by its packet: longer captions, the same room.
                timeline.FullDetails = true;
                Settle(); Settle();
                CaptureCanvas(timeline, $"timeline-room-{name}-{size}-full-detail-canvas.png");
                AssertRoom(timeline, controller.Scene, size + " full detail");
                timeline.FullDetails = false;
                Settle();
            }
        }
        finally { window.Close(); }
    }

    /// <summary>
    /// The checks every frame keeps: no two texts overlap; no text leaves its lane's band, nor covers a mark, a bead or a
    /// burst's bracket; every mark sits in its lane's band at the x of its recorded time; the canvas holds every band. A file's
    /// name is written whole or not at all; shortened words keep at least eight characters; every delivery, file and check is
    /// written or counted on exactly one caption, and a caption's hover names each mark it counts with its recorded time.
    /// </summary>
    private static void AssertRoom(TimelineCanvas timeline, ReplayScene scene, string size)
    {
        var bands = timeline.LaneBands;
        Assert.Equal(bands.Count, bands.Select(band => band.Lane).Distinct(StringComparer.Ordinal).Count());
        var band = bands.ToDictionary(item => item.Lane, StringComparer.Ordinal);
        foreach (var (first, second) in bands.Zip(bands.Skip(1)))
            Assert.True(second.Top >= first.Bottom - 0.5, $"{size}: band {second.Lane} ({second.Top}) starts inside {first.Lane} (to {first.Bottom}).");
        Assert.True(timeline.Bounds.Height >= bands[^1].Bottom, $"{size}: the canvas ({timeline.Bounds.Height}) is shorter than its bands ({bands[^1].Bottom}).");
        var labels = timeline.LaidLabels.Where(label => label.Text.Length > 0).ToArray();
        Assert.NotEmpty(labels);
        for (var first = 0; first < labels.Length; first++)
            for (var second = first + 1; second < labels.Length; second++)
                Assert.False(Inner(labels[first].Bounds).Intersects(Inner(labels[second].Bounds)),
                    $"{size}: '{labels[first].Text}' {labels[first].Bounds} overlaps '{labels[second].Text}' {labels[second].Bounds}.");
        foreach (var label in labels)
        {
            var (_, top, bottom) = band[label.Lane];
            Assert.True(label.Bounds.Top >= top - 0.5 && label.Bounds.Bottom <= bottom + 0.5,
                $"{size}: '{label.Text}' {label.Bounds} leaves its band {label.Lane} ({top} to {bottom}).");
        }
        var glyphs = timeline.MarkGlyphs;
        var drawn = glyphs.Select(glyph => (glyph.Id, glyph.Bounds)).Concat(timeline.ToolBeads.Select(bead => (bead.Id, bead.Bounds)))
            .Concat(timeline.ToolBursts.Select(burst => (burst.Label, burst.Bounds))).ToArray();
        foreach (var label in labels)
            foreach (var (id, bounds) in drawn)
                Assert.False(Inner(label.Bounds).Intersects(Inner(bounds)), $"{size}: '{label.Text}' {label.Bounds} covers {id} {bounds}.");
        foreach (var glyph in glyphs)
        {
            var (_, top, bottom) = band[glyph.Lane];
            Assert.True(glyph.Bounds.Top >= top - 0.5 && glyph.Bounds.Bottom <= bottom + 0.5,
                $"{size}: {glyph.Kind} {glyph.Id} {glyph.Bounds} leaves its band {glyph.Lane} ({top} to {bottom}).");
            Assert.Equal(timeline.AxisX(glyph.At)!.Value, glyph.Center.X, 3);
        }
        var written = new List<string>();
        foreach (var (lane, mark, shown, counted, description) in timeline.LaidCaptions)
        {
            if (mark.Kind == TimelineMarkKind.Artifact && !timeline.FullDetails)
                Assert.True(shown.Length == 0 || shown == ReplayLabels.Item(scene, mark.Id), $"{size}: the file {ReplayLabels.Item(scene, mark.Id)} is written '{shown}'.");
            if (shown.EndsWith('…')) Assert.True(shown.Length - 1 >= 8, $"{size}: '{shown}' keeps fewer than eight characters.");
            if (shown.Length > 0) written.Add(Key(mark));
            written.AddRange(counted.Select(Key));
            if (counted.Count == 0) { Assert.Null(description); continue; }
            var lines = description!.Split('\n');
            var also = Array.IndexOf(lines, "Also here:");
            Assert.True(also > 0, $"{size}: '{description}'.");
            Assert.Equal(counted.Count, lines.Length - also - 1);
            foreach (var (line, other) in lines.Skip(also + 1).Zip(counted))
            {
                Assert.StartsWith(other.At!.Value.ToUniversalTime().ToString("HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture) + " · ", line);
                Assert.EndsWith(other.Kind switch
                {
                    TimelineMarkKind.Artifact => "file " + scene.Artifacts[other.Id].Path,
                    TimelineMarkKind.Delivery => "delivery of " + string.Join(", ", other.Revisions.Select(id => scene.Rules.GetValueOrDefault(id)?.Key ?? id)
                        .Distinct(StringComparer.Ordinal)),
                    _ => "check " + other.Id
                }, line);
            }
        }
        var named = glyphs.Where(glyph => glyph.Kind is TimelineMarkKind.Delivery or TimelineMarkKind.Artifact or TimelineMarkKind.Check)
            .Select(glyph => $"{glyph.Lane} {glyph.Kind} {glyph.Id}").Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(named, written.Order(StringComparer.Ordinal).ToArray());

        static Rect Inner(Rect bounds) => bounds.Deflate(0.5);
        static string Key(TimelineMark mark) => $"{mark.Lane} {mark.Kind} {mark.Id}";
    }

    /// <summary>
    /// Where each mark was painted, each bead and each burst, for comparing two builds (each mark's x is its time). Written,
    /// with the renders, only where CONSTELLATE_TIMELINE_ROOM_OUT names a folder.
    /// </summary>
    private static void Dump(TimelineCanvas timeline, string name)
    {
        if (Out() is not { } directory) return;
        var marks = timeline.MarkGlyphs.Select(glyph => new
        {
            glyph.Id, Kind = glyph.Kind.ToString(), glyph.Lane, X = Math.Round(glyph.Center.X, 3), Y = Math.Round(glyph.Center.Y, 3)
        });
        var beads = timeline.ToolBeads.Select(bead => new { bead.Id, Left = Math.Round(bead.Bounds.Left, 3), Right = Math.Round(bead.Bounds.Right, 3), Top = Math.Round(bead.Bounds.Top, 3) });
        var bursts = timeline.ToolBursts.Select(burst => new { First = burst.Calls[0], burst.Label, Left = Math.Round(burst.Bounds.Left, 3), Right = Math.Round(burst.Bounds.Right, 3) });
        File.WriteAllText(Path.Combine(directory, name), JsonSerializer.Serialize(new
        {
            Marks = marks.OrderBy(item => JsonSerializer.Serialize(item), StringComparer.Ordinal), Beads = beads, Bursts = bursts
        }, new JsonSerializerOptions { WriteIndented = true }));
    }

    private static string? Out()
    {
        if (Environment.GetEnvironmentVariable("CONSTELLATE_TIMELINE_ROOM_OUT") is not { Length: > 0 } directory) return null;
        Directory.CreateDirectory(directory);
        return directory;
    }

    /// <summary>
    /// The final-1 ledger of the 7 December walkthrough (real Claude Code): a copy of its live store in a temporary folder, read
    /// through Relate. The original is never opened or written. Nothing of it enters the repository; where it is not on this
    /// machine the test is skipped. CONSTELLATE_FINAL1_RELATE names another copy of its .relate folder.
    /// </summary>
    private static async Task<ReplayDocument?> FinalOne()
    {
        var source = Environment.GetEnvironmentVariable("CONSTELLATE_FINAL1_RELATE") ?? @"D:\Constellate\live\final-1\.relate";
        if (!Directory.Exists(Path.Combine(source, "store")) || !File.Exists(Path.Combine(source, "workspace.identity"))) return null;
        var copy = Path.Combine(Path.GetTempPath(), "constellate-timeline-room", Guid.NewGuid().ToString("N"));
        try
        {
            CopyDirectory(Path.Combine(source, "store"), Path.Combine(copy, "store"));
            var workspace = (await File.ReadAllTextAsync(Path.Combine(source, "workspace.identity"), Ct)).Trim();
            await using var process = await RelateProcess.StartAsync(new(ReplayBinary.Resolve(null), Path.Combine(copy, "store")), Ct);
            await using var store = await RelateMindStore.OpenAsync(process.Driver, new(workspace), Ct);
            var records = await ReplaySession.ReadCanonicalAsync(store, Ct);
            return ReplayDocument.Connected(workspace, records.ToArray());
        }
        finally
        {
            try { Directory.Delete(copy, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    private static void CopyDirectory(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (var file in Directory.GetFiles(from)) File.Copy(file, Path.Combine(to, Path.GetFileName(file)));
        foreach (var directory in Directory.GetDirectories(from)) CopyDirectory(directory, Path.Combine(to, Path.GetFileName(directory)));
    }

    private const string Workspace = "timeline-room";
    private const string Session = "session:dense";
    private const string RuleKey = "rule-dense";
    private static readonly DateTimeOffset Start = new(2026, 12, 7, 9, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// A synthetic dense lane, all within one minute: 20 tool calls (four close ones, a burst of twelve, four more), two
    /// deliveries seconds apart, six files, a check and three follow-ups with their facts, as the final-1 walkthrough's
    /// Coding 2 has them.
    /// </summary>
    private static ReplayDocument Dense()
    {
        var records = new List<RecordedEvent>();
        void Add(SceneEvent item, bool applied)
        {
            var seq = records.Count + 1;
            records.Add(new(item with { Seq = seq }, new("receipt-" + seq, Workspace, item.SourceId, seq),
                new(applied ? ProjectionDisposition.Applied : ProjectionDisposition.RawOnly, ExportStatus.NotApplicable, false)));
        }
        SceneEvent Event(string source, double second, string? session, SceneKind kind, object payload, Observed how = Observed.Observed) =>
            new(0, source, Start.AddSeconds(second), Workspace, session, HarnessId.ClaudeCode, kind, how, JsonSerializer.SerializeToElement(payload));
        var ordinal = 0;
        void Frame(double second, SceneKind kind, string type, int? block = null, string? call = null, string? tool = null, string? subtype = null)
        {
            ordinal++;
            var cli = new Dictionary<string, object?>
            {
                ["protocol"] = "claude-code-stream-json-v1", ["run"] = "run-dense", ["ordinal"] = ordinal, ["receivedAt"] = Start.AddSeconds(second),
                ["frameDigest"] = "sha256:" + (ordinal * 7 + (block ?? 0)).ToString("x").PadLeft(64, '0'), ["frameBytes"] = 120, ["type"] = type
            };
            if (subtype is not null) { cli["subtype"] = subtype; cli["nativeSessionId"] = "native-dense"; }
            if (block is not null) cli["blockIndex"] = block;
            if (call is not null) cli["toolCallId"] = call;
            if (tool is not null) cli["toolName"] = tool;
            Add(Event(SceneEventValidation.CliFrameSourceId("run-dense", ordinal, kind, block), second, Session, kind, new { Cli = cli }), false);
        }
        void Call(string id, string tool, double at, double back)
        {
            Frame(at, SceneKind.ToolCalled, "assistant", 0, id, tool);
            Frame(back, SceneKind.ToolReturned, "user", 0, id, tool);
        }
        Add(Event("dense:settings", 0, null, SceneKind.SettingsChanged, new
        {
            Workspace = new { id = Workspace, name = "Timeline room" },
            Decision = new { key = RuleKey, scope = "workspace" },
            Revision = new { id = "rule-dense-r1", text = "Keep each module small.", basis = "user-stated", state = "approved", at = Start }
        }, Observed.Inferred), true);
        Add(Event("dense:start", 1, Session, SceneKind.SessionStarted, new { role = "Coding", Task = new { id = "task:dense" } }), true);
        Frame(2, SceneKind.HarnessObserved, "system", subtype: "init");
        foreach (var (packet, at) in new[] { ("packet-dense-1", 3.0), ("packet-dense-2", 4.5) })
            Add(Event("dense:delivery:" + packet, at, Session, SceneKind.ToolReturned, new
            {
                tool = "read_decision", key = RuleKey, Packet = new { id = packet }, Revision = new { id = "rule-dense-r1" }, basis = "tool returned"
            }), true);
        for (var index = 0; index < 4; index++) Call("toolu_close_" + index, "Read", 6 + index * 0.3, 6.2 + index * 0.3);
        for (var index = 0; index < 12; index++) Call("toolu_burst_" + index, "Grep", 14 + index * 0.2, 14.1 + index * 0.2);
        for (var index = 0; index < 4; index++) Call("toolu_late_" + index, "Edit", 30 + index * 1.5, 30.6 + index * 1.5);
        string[] files = ["src/graph.js", "src/data.js", "src/query.js", "src/html.js", "src/app.js", "test/data.test.js"];
        for (var index = 0; index < files.Length; index++)
        {
            var id = Path.GetFileName(files[index]) + "@1";
            Add(Event("dense:file:" + index, 31 + index * 2.5, Session, SceneKind.FileWritten, new
            {
                Artifact = new { id, path = files[index], digest = "sha256:" + index.ToString("x").PadLeft(64, '0') }
            }), true);
        }
        Add(Event("dense:check", 50, null, SceneKind.CheckRecorded, new
        {
            Check = new { id = "dense-check", passed = true, rowCount = 24, missing = Array.Empty<int>(), at = Start.AddSeconds(50) },
            Artifact = new { id = "data.js@1" }
        }), true);
        // Three follow-ups sent on the owner's behalf, each with what the session echoed and how its turn ended: a request on
        // the bar, its facts on the row below the calls.
        for (var index = 0; index < 3; index++)
        {
            var command = new Guid("00000000-0000-4000-8000-00000000000" + (index + 1));
            var at = 33 + index * 6;
            Add(new(0, SessionCommandEvent.RequestSource(command), Start.AddSeconds(at), Workspace, null, HarnessId.None, SceneKind.SessionCommandRequested,
                Observed.Observed, JsonSerializer.SerializeToElement(new
                {
                    Task = new { id = "task:dense" }, Session = new { id = Session },
                    Command = new { id = command, action = SessionCommandEvent.FollowUp, text = "Take the next step of PLAN.md." }
                })), true);
            foreach (var (fact, after) in new[] { (SessionCommandEvent.InputEcho, 0.4), (SessionCommandEvent.TurnSucceeded, 4.0) })
                Add(Event(SessionCommandEvent.ObservationSource(command, fact), at + after, Session, SceneKind.SessionCommandObserved,
                    new
                    {
                        Command = new { id = command, fact },
                        Native = new { session = "native-dense", ordinal = 100 + index * 2 + (fact == SessionCommandEvent.InputEcho ? 0 : 1),
                            digest = "sha256:" + (index * 2 + 1).ToString("x").PadLeft(64, '0') }
                    }), true);
        }
        Frame(58, SceneKind.HarnessObserved, "result", subtype: "success");
        Add(Event("dense:other", 60, "session:other", SceneKind.SessionStarted, new { role = "Reviewer" }), true);
        return ReplayDocument.Connected(Workspace, records.ToArray());
    }

    private static readonly string LongName = new string('l', 150) + ".js";

    /// <summary>
    /// Two lanes at the start of the axis: one with a file and two checks of it within half a second, the other with one file
    /// whose name is wider than the lane.
    /// </summary>
    private static ReplayDocument Crowded()
    {
        var records = new List<RecordedEvent>();
        void Add(string source, double second, string? session, SceneKind kind, object payload)
        {
            var seq = records.Count + 1;
            records.Add(new(new(seq, source, Start.AddSeconds(second), Workspace, session, HarnessId.ClaudeCode, kind, Observed.Observed,
                JsonSerializer.SerializeToElement(payload)), new("receipt-" + seq, Workspace, source, seq),
                new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false)));
        }
        Add("crowded:start", 0, Session, SceneKind.SessionStarted, new { role = "Coding" });
        Add("crowded:other", 0.1, "session:long", SceneKind.SessionStarted, new { role = "Reviewer" });
        Add("crowded:file", 0.5, Session, SceneKind.FileWritten, new { Artifact = new { id = "crowded.js@1", path = "src/crowded.js", digest = "sha256:" + new string('1', 64) } });
        Add("crowded:long", 0.6, "session:long", SceneKind.FileWritten, new { Artifact = new { id = "long.js@1", path = "src/" + LongName, digest = "sha256:" + new string('2', 64) } });
        foreach (var (check, rows, at) in new[] { ("crowded-check-1", 24, 0.4), ("crowded-check-2", 23, 0.7) })
            Add("crowded:" + check, at, null, SceneKind.CheckRecorded, new
            {
                Check = new { id = check, passed = rows == 24, rowCount = rows, missing = rows == 24 ? Array.Empty<int>() : [17], at = Start.AddSeconds(at) },
                Artifact = new { id = "crowded.js@1" }
            });
        return ReplayDocument.Connected(Workspace, records.ToArray());
    }

    private static void Capture(Window window, string name)
    {
        Settle();
        using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame);
        Save(frame, name);
    }

    /// <summary>The whole canvas, taller than the window when it scrolls.</summary>
    private static void CaptureCanvas(TimelineCanvas canvas, string name)
    {
        var size = new PixelSize((int)Math.Ceiling(canvas.Bounds.Width), (int)Math.Ceiling(canvas.Bounds.Height));
        if (size.Width <= 0 || size.Height <= 0) return;
        using var bitmap = new Avalonia.Media.Imaging.RenderTargetBitmap(size);
        bitmap.Render(canvas);
        Save(bitmap, name);
    }

    private static void Save(Avalonia.Media.Imaging.Bitmap bitmap, string name)
    {
        var directory = Path.Combine(AppContext.BaseDirectory, "Rendered"); Directory.CreateDirectory(directory);
        bitmap.Save(Path.Combine(directory, name), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
        if (Out() is { } scratch) bitmap.Save(Path.Combine(scratch, name), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }

    private static void Settle()
    { for (var pass = 0; pass < 3; pass++) { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); } }
}
