using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.Input;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

public sealed class WorktreePresentationTests
{
    [AvaloniaFact]
    public void AppliedCheckoutSnapshotsSeparateRootTrailsIntoLabelledBands()
    {
        var controller = new ReplayController(StoryWithCheckouts()); controller.Seek(controller.Document.LastSequence);
        var window = App.CreateWindow(controller); window.Height = 1900; window.Show();
        try
        {
            var canvas = OpenRecordedConnections(window);
            Assert.NotEqual(canvas.PositionOf("chat-1")!.Value.Y, canvas.PositionOf("chat-4")!.Value.Y);
            Assert.Equal(new[] { "checkpoint-lab · branch: main", "checkpoint-fix · branch: fix/recovery",
                "Worktree not reported · folder and branch not reported" }, canvas.VisibleBandCaptions);
            var before = ReplayTests.Story().At(21);
            Assert.Equal(before.Deliveries, controller.Scene.Deliveries); Assert.Equal(before.Trace("r2-17-before"), controller.Scene.Trace("r2-17-before"));
            Assert.Equal(before.StaleHolders("import.checkpoint").Select(holder => holder.Id), controller.Scene.StaleHolders("import.checkpoint").Select(holder => holder.Id));
            Assert.Equal(4, controller.Scene.Sessions.Count); Assert.Equal(3, controller.Scene.Artifacts.Count);
            // Root shape, file ring and check remain individually selectable in both observed bands.
            foreach (var (session, file, check) in new[] { ("chat-1", "ImportBatch.cs@1", "r1-17-before"), ("chat-4", "ImportBatch.cs@2", "r2-17-before") })
            {
                Click(window, canvas, canvas.PositionOf(session)!.Value); Assert.Equal(session, controller.Selection);
                Assert.Contains("OBSERVED CHECKOUT SNAPSHOT", Labels(window));
                Click(window, canvas, Marker(canvas, session, 147)); Assert.Equal(file, controller.Selection);
                Click(window, canvas, Marker(canvas, session, 217)); Assert.Equal(check, controller.Selection);
                Assert.True(MarkPixels(window, canvas, Marker(canvas, session, 217)) > 4, "The check must be rendered, not merely listed as a hit target.");
            }
            Assert.Equal(6, controller.Scene.Trace("r2-17-before").Count);
            Capture(window, "worktree-bands-checkpoint-controlled-preview.png");
            var unknown = canvas.PositionOf("chat-2")!.Value;
            var scroll = window.GetLogicalDescendants().OfType<ScrollViewer>().Single(view => ReferenceEquals(view.Content, canvas));
            window.Height = 900; Settle(); scroll.Offset = new Vector(0, unknown.Y - 100); Settle();
            Click(window, canvas, canvas.PositionOf("chat-2")!.Value); Assert.Equal("chat-2", controller.Selection);
            Assert.Contains("Worktree, folder and branch: not reported.", Labels(window));
            Capture(window, "worktree-bands-scrolled-unknown-controlled-preview.png");
        }
        finally { window.Close(); }
    }

    [Fact]
    public void OnlyAppliedBoundRootsBeforeTheSequenceFenceCreateBands()
    {
        var records = new[] { Root(1, "a"), Root(2, "unknown"), Checkout(3, "a", "checkout-a", "feature-a", "feature/a") };
        var document = ReplayDocument.FromRecordedEvents(records);
        Assert.Empty(document.At(2).Worktrees.Bands);
        Assert.Equal("feature-a", document.At(3).Worktrees.Sessions["a"].Folder);
        Assert.Equal(new[] { "unknown" }, document.At(3).Worktrees.Bands.Last().Roots);
        Assert.Equal(document.At(3).Worktrees.Bands.Select(band => band.Caption), document.LiveAtFence().Worktrees.Bands.Select(band => band.Caption));
        var raw = records.Select(record => record.Event.Kind == SceneKind.WorktreeObserved ? record with { Metadata = record.Metadata with { Projection = ProjectionDisposition.RawOnly } } : record);
        Assert.Empty(ReplayDocument.FromRecordedEvents(raw).At(3).Worktrees.Bands);
        Assert.Empty(ReplayDocument.FromAuthoredEvents(records.Select(record => record.Event)).At(3).Worktrees.Bands);
        var rawRoot = records.Select(record => record.Event.Session == "a" && record.Event.Kind == SceneKind.SessionStarted ? record with { Metadata = record.Metadata with { Projection = ProjectionDisposition.RawOnly } } : record);
        Assert.Empty(ReplayDocument.FromRecordedEvents(rawRoot).At(3).Worktrees.Bands);
        var unmarked = records.Select(record => record.Event.Kind == SceneKind.WorktreeObserved ? record with { Event = record.Event with { Payload = JsonSerializer.SerializeToElement(new { Worktree = new { id = "legacy" } }) } } : record);
        Assert.Empty(ReplayDocument.FromRecordedEvents(unmarked).At(3).Worktrees.Bands);
    }

    [AvaloniaFact]
    public void OnePhysicalCheckoutBandKeepsEachImmutableSnapshotAndDetachedHeadIsExplicit()
    {
        var records = new[] { Root(1, "a"), Checkout(2, "a", "physical", "feature", "feature/old"), Root(3, "b"),
            Checkout(4, "b", "physical", "feature", "feature/new"), Root(5, "c"), Checkout(6, "c", "physical", "feature-renamed", "feature/new"),
            Root(7, "detached"), Checkout(8, "detached", "detached-checkout", "detached-folder", null),
            Checkout(9, "a", "physical", "renamed", "feature/new") };
        var document = ReplayDocument.FromRecordedEvents(records); var scene = document.At(9);
        Assert.Equal(2, scene.Worktrees.Bands.Count);
        Assert.Equal("feature/old", scene.Worktrees.Sessions["a"].Branch);
        Assert.Equal("feature", scene.Worktrees.Sessions["a"].Folder);
        Assert.Equal("feature-renamed", scene.Worktrees.Sessions["c"].Folder);
        Assert.Equal(new[] { "a", "b", "c" }, scene.Worktrees.Bands[0].Roots);
        Assert.Equal("physical", scene.Worktrees.Bands[0].Id);
        Assert.Contains("varied", scene.Worktrees.Bands[0].Caption, StringComparison.Ordinal);
        Assert.Equal("detached-folder · detached HEAD (observed)", scene.Worktrees.Bands[1].Caption);
        Assert.Empty(scene.Deliveries); Assert.Empty(scene.Artifacts); Assert.Empty(scene.Words);
        var controller = new ReplayController(document); controller.Seek(9);
        var window = App.CreateWindow(controller); window.Height = 1600; window.Show();
        try
        {
            var canvas = OpenRecordedConnections(window);
            Assert.Equal(2, canvas.VisibleBandCaptions.Count);
            Assert.Equal(canvas.PositionOf("a")!.Value.Y, canvas.PositionOf("b")!.Value.Y);
            Click(window, canvas, canvas.PositionOf("a")!.Value); Assert.Contains("feature · branch: feature/old", Labels(window));
            Click(window, canvas, canvas.PositionOf("b")!.Value); Assert.Contains("feature · branch: feature/new", Labels(window));
            Capture(window, "worktree-bands-varied-snapshots-controlled-preview.png");
        }
        finally { window.Close(); }
    }

    [Fact]
    public void OrphanWrongHarnessClosedRootAndCrossRepositoryAssociationCannotInventBinding()
    {
        var foreign = Checkout(6, "b", "physical", "foreign", "main");
        foreign = foreign with { Event = foreign.Event with { Payload = JsonSerializer.SerializeToElement(new {
            worktreeProtocol = "worktree-v1", Worktree = new { id = "physical", repository = "other-repository", folder = "foreign", branch = "main" } }) } };
        var records = new[] { Checkout(1, "a", "premature", "premature", "main"), Root(2, "a"),
            Checkout(3, "a", "wrong-harness", "wrong", "main") with { Event = Checkout(3, "a", "wrong-harness", "wrong", "main").Event with { Harness = HarnessId.ClaudeCode } },
            Checkout(4, "a", "physical", "actual", "main"), Root(5, "b"), foreign,
            Applied(Root(7, "b").Event with { Kind = SceneKind.SessionEnded, Payload = JsonSerializer.SerializeToElement(new { }) }), Checkout(8, "b", "late", "late", "main"),
            Applied(Checkout(9, "b", "reported", "reported", "main").Event with { How = Observed.Reported }) };
        var scene = ReplayDocument.FromRecordedEvents(records).At(9);
        Assert.Single(scene.Worktrees.Sessions); Assert.Equal("actual", scene.Worktrees.Sessions["a"].Folder);
        Assert.Equal(new[] { "b" }, scene.Worktrees.Bands.Last().Roots);
    }

    [AvaloniaFact]
    public void NoAppliedWorktreeObservationKeepsOriginalCanvasPixelsAndAnchors()
    {
        var story = ReplayTests.Story();
        var records = story.Events.Select(Applied).ToArray();
        var observation = Checkout(22, "chat-4", "raw-only", "raw-only", "raw-only", story.Events[^1].At.AddSeconds(1));
        var raw = observation.Metadata with { Projection = ProjectionDisposition.RawOnly };
        // Keep the window's raw-source warning and replay clock the same in both frames.
        var unrelated = Applied(observation.Event with
        {
            SourceId = "raw-settings-control",
            Kind = SceneKind.SettingsChanged,
            Payload = JsonSerializer.SerializeToElement(new { Harness = new { id = "copilot", name = "GitHub Copilot" } })
        }) with { Metadata = raw };
        var controller = new ReplayController(ReplayDocument.FromRecordedEvents(records.Append(unrelated)));
        controller.Seek(22); controller.Select(null);
        var window = App.CreateWindow(controller); window.Show();
        try
        {
            // Compare the graph at rest. SurfaceMotionTests covers entry and departure separately.
            window.GetLogicalDescendants().OfType<CheckBox>().Single(control => control.Name == "ReducedMotion").IsChecked = true;
            var canvas = OpenRecordedConnections(window);
            var bounds = canvas.Bounds;
            var before = CanvasDigest(window, canvas); var anchors = controller.Scene.Sessions.Keys.Select(canvas.PositionOf).ToArray();
            Assert.All(anchors, anchor => Assert.NotNull(anchor));
            var withWorktree = ReplayDocument.FromRecordedEvents(records.Append(observation with { Metadata = raw }));
            controller.Receive(withWorktree);
            Settle();
            Assert.Same(withWorktree, controller.Document);
            Assert.Equal(22, controller.Scene.Seq);
            Assert.Equal(bounds, canvas.Bounds);
            Assert.Empty(canvas.VisibleBandCaptions); Assert.Equal(before, CanvasDigest(window, canvas));
            Assert.Equal(anchors, story.At(21).Sessions.Keys.Select(canvas.PositionOf).ToArray());
            Assert.Equal(550, canvas.ContentHeight);
            Capture(window, "worktree-legacy-single-trail-controlled-preview.png");
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ObservedChildrenStayInTheirRootBandWithoutInventedCheckoutFactsOrOverlappingCoreTrail()
    {
        var records = new[] { Root(1, "a"), Root(2, "b"), Checkout(3, "a", "physical-a", "feature-a", "feature/a"),
            Checkout(4, "b", "physical-b", "feature-b", "feature/b"), Run(5, SceneKind.RunStarted, new { runProtocol = "observed-subagents-v1", Run = new { id = "group", origin = "derived-session-group" } }),
            Run(6, SceneKind.RunMemberStarted, new { runProtocol = "observed-subagents-v1", Run = new { id = "group" }, Member = new { id = "child" } }),
            Checkout(7, "child", "fabricated-child-checkout", "untrusted", "untrusted"),
            Applied(Root(8, "a").Event with { Kind = SceneKind.FileWritten, Payload = ReplayTests.Story().Events.First(item => item.Kind == SceneKind.FileWritten && item.Session == "chat-1").Payload }),
            Applied(ReplayTests.Story().Events.First(item => item.Kind == SceneKind.CheckRecorded) with { Seq = 9, SourceId = "child-composite-check", Session = "a" }) };
        var controller = new ReplayController(ReplayDocument.FromRecordedEvents(records)); controller.Seek(9);
        var window = App.CreateWindow(controller); window.Height = 1600; window.Show();
        try
        {
            var canvas = OpenRecordedConnections(window);
            Assert.Equal(2, controller.Scene.Worktrees.Sessions.Count); Assert.DoesNotContain("child", controller.Scene.Worktrees.Sessions.Keys);
            Assert.Equal(2, controller.Scene.Sessions.Count); Assert.Empty(controller.Scene.Deliveries);
            var child = canvas.PositionOf("child")!.Value; Assert.True(child.Y > canvas.PositionOf("a")!.Value.Y && child.Y < canvas.PositionOf("b")!.Value.Y);
            Click(window, canvas, child); Assert.Equal("child", controller.Selection); Assert.Equal(ReplaySelectionKind.ObservedMember, controller.SelectionKind);
            Assert.Contains("Band follows the ROOT observation scope. Child working directory: not reported.", Labels(window));
            Assert.DoesNotContain(Labels(window), label => label.Contains("untrusted", StringComparison.Ordinal));
            Click(window, canvas, canvas.PositionOf("a")!.Value); Assert.Equal("a", controller.Selection);
            Click(window, canvas, Marker(canvas, "a", 147)); Assert.Equal("ImportBatch.cs@1", controller.Selection);
            Click(window, canvas, Marker(canvas, "a", 217)); Assert.Equal("r1-17-before", controller.Selection);
            Assert.True(MarkPixels(window, canvas, Marker(canvas, "a", 217)) > 4);
            Capture(window, "worktree-bands-root-child-controlled-preview.png");
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ACheckoutWithFiveRootsWrapsInsideItsBandAndKeepsEveryRootSelectable()
    {
        var records = Enumerable.Range(0, 5).SelectMany(index => new[] { Root(index * 2 + 1, "root-" + index),
            Checkout(index * 2 + 2, "root-" + index, "same-checkout", "same-folder", "same-branch") }).ToArray();
        var controller = new ReplayController(ReplayDocument.FromRecordedEvents(records)); controller.Seek(10);
        var window = App.CreateWindow(controller); window.Height = 1600; window.Show();
        try
        {
            var canvas = OpenRecordedConnections(window);
            Assert.Single(canvas.VisibleBandCaptions);
            Assert.Equal(canvas.PositionOf("root-0")!.Value.X, canvas.PositionOf("root-4")!.Value.X);
            Assert.True(canvas.PositionOf("root-4")!.Value.Y > canvas.PositionOf("root-0")!.Value.Y);
            foreach (var root in controller.Scene.Sessions.Keys)
            {
                var point = canvas.PositionOf(root)!.Value; Assert.InRange(point.X, 0, canvas.Bounds.Width); Assert.InRange(point.Y, 0, canvas.Bounds.Height);
                Click(window, canvas, point); Assert.Equal(root, controller.Selection);
            }
        }
        finally { window.Close(); }
    }

    private static ReplayDocument StoryWithCheckouts()
    {
        var records = new List<RecordedEvent>();
        foreach (var item in ReplayTests.Story().Events)
        {
            records.Add(Applied(item with { Seq = records.Count + 1 }));
            if (item.Kind != SceneKind.SessionStarted) continue;
            if (item.Session == "chat-1") records.Add(Checkout(records.Count + 1, "chat-1", "checkout-home", "checkpoint-lab", "main", item.At.AddSeconds(1)));
            if (item.Session == "chat-4") records.Add(Checkout(records.Count + 1, "chat-4", "checkout-fix", "checkpoint-fix", "fix/recovery", item.At.AddSeconds(1)));
        }
        return ReplayDocument.FromRecordedEvents(records);
    }

    private static RecordedEvent Checkout(long seq, string session, string id, string folder, string? branch, DateTimeOffset? at = null) => Applied(
        new(seq, "checkout-observation-" + seq, at ?? DateTimeOffset.UnixEpoch.AddMinutes(seq), "checkpoint-lab", session,
            HarnessId.Copilot, SceneKind.WorktreeObserved, Observed.Observed,
            JsonSerializer.SerializeToElement(new { worktreeProtocol = "worktree-v1", Worktree = new { id, repository = "repository-checkpoint", folder, branch } })));

    private static RecordedEvent Applied(SceneEvent item) => new(item,
        new("receipt-" + item.Seq, item.Workspace, item.SourceId, item.Seq), new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false));

    private static void Settle() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }

    private static WorkspaceCanvas OpenRecordedConnections(Window window)
    {
        Settle();
        var connections = Assert.Single(window.GetLogicalDescendants().OfType<Button>(), button => button.Name == "ShowConnections");
        Assert.True(connections.IsEffectivelyVisible && connections.IsEnabled);
        // The Workspace opens on the graph; the toggle then offers the summary cards.
        Assert.Equal(MainWindow.ShowSummaryLabel, connections.Content);
        var canvas = Assert.Single(window.GetLogicalDescendants().OfType<WorkspaceCanvas>());
        Assert.True(canvas.IsEffectivelyVisible);
        return canvas;
    }

    private static RecordedEvent Root(long seq, string session) => Applied(new(seq, "root-source-" + seq, DateTimeOffset.UnixEpoch.AddMinutes(seq),
        "checkpoint-lab", session, HarnessId.Copilot, SceneKind.SessionStarted, Observed.Observed, JsonSerializer.SerializeToElement(new { role = "controlled root" })));
    private static RecordedEvent Run(long seq, SceneKind kind, object payload) => Applied(Root(seq, "a").Event with { Kind = kind, Payload = JsonSerializer.SerializeToElement(payload) });
    private static string[] Labels(Window window) => window.GetLogicalDescendants().OfType<TextBlock>().Select(block => block.Text ?? "").ToArray();
    private static Point Marker(WorkspaceCanvas canvas, string root, double belowRoot) => new(canvas.PositionOf(root)!.Value.X,
        canvas.PositionOf(root)!.Value.Y + (belowRoot - 28) * canvas.SceneToCanvas.M11);
    private static void Click(Window window, WorkspaceCanvas canvas, Point point)
    {
        var target = canvas.TranslatePoint(point, window)!.Value;
        window.MouseMove(target); window.MouseDown(target, MouseButton.Left); window.MouseUp(target, MouseButton.Left); Settle();
    }
    private static void Capture(Window window, string name)
    {
        Settle(); using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame);
        var directory = Path.Combine(AppContext.BaseDirectory, "Rendered"); Directory.CreateDirectory(directory);
        frame.Save(Path.Combine(directory, name), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }
    private static string CanvasDigest(Window window, WorkspaceCanvas canvas)
    {
        using var bitmap = Frame(window); var top = canvas.TranslatePoint(new Point(), window)!.Value;
        var bytes = new List<byte>();
        for (var y = (int)top.Y; y < (int)(top.Y + canvas.Bounds.Height); y++)
        for (var x = (int)top.X; x < (int)(top.X + canvas.Bounds.Width); x++)
        { var pixel = bitmap.GetPixel(x, y); bytes.Add(pixel.Red); bytes.Add(pixel.Green); bytes.Add(pixel.Blue); bytes.Add(pixel.Alpha); }
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes.ToArray()));
    }
    private static int MarkPixels(Window window, WorkspaceCanvas canvas, Point local)
    {
        using var bitmap = Frame(window); var point = canvas.TranslatePoint(local, window)!.Value; var count = 0;
        for (var y = (int)point.Y - 9; y <= (int)point.Y + 9; y++)
        for (var x = (int)point.X - 9; x <= (int)point.X + 9; x++)
        { var pixel = bitmap.GetPixel(x, y); if (pixel.Red > 150 || pixel.Green > 100) count++; }
        return count;
    }
    private static SkiaSharp.SKBitmap Frame(Window window)
    {
        using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame); using var stream = new MemoryStream();
        frame.Save(stream, Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default); return SkiaSharp.SKBitmap.Decode(stream.ToArray());
    }
}
