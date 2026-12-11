using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

public sealed class SessionLabelPresentationTests
{
    [AvaloniaTheory]
    [InlineData("Synthetic Codex protocol / zero models", 2, false)]
    [InlineData("A very long reported role with enough words to occupy three wrapped lines", 3, false)]
    [InlineData("Synthetic Codex protocol / zero models", 2, true)]
    [InlineData("A very long reported role with enough words to occupy three wrapped lines", 3, true)]
    public void WrappedReportedRoleAndClockHaveSeparateRenderedRows(string role, int lines, bool live)
    {
        var start = new SceneEvent(1, "long-role-start", DateTimeOffset.UnixEpoch.AddMinutes(17), "long-role", "codex-root", HarnessId.Codex,
            SceneKind.SessionStarted, Observed.Observed, JsonSerializer.SerializeToElement(new { role }));
        var end = start with { Seq = 2, SourceId = "long-role-end", At = start.At.AddMinutes(1), Kind = SceneKind.SessionEnded, Payload = JsonSerializer.SerializeToElement(new { }) };
        var document = ReplayDocument.FromAuthoredEvents(live ? [start] : [start, end]); var controller = new ReplayController(document); controller.Seek(document.LastSequence);
        var canvas = new WorkspaceCanvas(controller); var window = new Window { Width = 1000, Height = 550, Content = canvas }; window.Show();
        try
        {
            Settle(); using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame);
            var directory = Path.Combine(AppContext.BaseDirectory, "Rendered"); Directory.CreateDirectory(directory);
            frame.Save(Path.Combine(directory, $"session-role-{lines}-lines-{(live ? "live" : "ended")}-controlled-preview.png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
            using var stream = new MemoryStream(); frame.Save(stream, Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
            using var bitmap = SkiaSharp.SKBitmap.Decode(stream.ToArray());
            var roleColor = ((ISolidColorBrush)Night.Secondary).Color; var clockColor = ((ISolidColorBrush)Night.Muted).Color;
            var roleRows = Rows(roleColor, clockColor); var clockRows = Rows(clockColor, roleColor);
            Assert.True(roleRows.Count > 0 && clockRows.Count > 0, "Both reported role and clock must actually render.");
            Assert.True(roleRows.Max() - roleRows.Min() >= (lines - 1) * 12, "The controlled role must retain its wrapped lines.");
            Assert.True(clockRows.Min() > roleRows.Max(), "The rendered clock overlaps the reported role.");
            Assert.Equal(role, controller.Scene.Sessions["codex-root"].Role);

            HashSet<int> Rows(Color color, Color other)
            {
                var rows = new HashSet<int>();
                var top = canvas.TranslatePoint(new Point(60, 309).Transform(canvas.SceneToCanvas), window)!.Value;
                var bottom = canvas.TranslatePoint(new Point(250, 418).Transform(canvas.SceneToCanvas), window)!.Value;
                var scale = frame.PixelSize.Width / window.ClientSize.Width;
                for (var y = (int)(top.Y * scale); y < (int)(bottom.Y * scale); y++)
                for (var x = (int)(top.X * scale); x < (int)(bottom.X * scale); x++)
                {
                    if (IsForeground(bitmap.GetPixel(x, y), color, other)) rows.Add(y);
                }
                return rows;
            }
        }
        finally { window.Close(); }
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void CompactGraphKeepsRoleFileAndResultReadableAtTheirExistingMarks(bool multilineRole)
    {
        var story = ReplayTests.Story();
        if (multilineRole)
            story = ReplayDocument.FromAuthoredEvents(story.Events.Select(item => item.Kind == SceneKind.SessionStarted && item.Session == "chat-1"
                ? item with { Payload = JsonSerializer.SerializeToElement(new { role = "Importer\nRepair", Task = new { id = "resume-import" } }) }
                : item));
        var controller = new ReplayController(story);
        controller.ShowMoment(StoryMoment.Passing);
        var canvas = new WorkspaceCanvas(controller);
        var window = new Window { Width = 612, Height = 300, Content = canvas };
        window.Show();
        try
        {
            Settle();
            using var frame = window.CaptureRenderedFrame();
            Assert.NotNull(frame);
            using var stream = new MemoryStream();
            frame.Save(stream, Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
            using var bitmap = SkiaSharp.SKBitmap.Decode(stream.ToArray());
            var roleArea = multilineRole ? new Rect(65, 324, 170, 13) : new Rect(65, 298, 170, 27);
            var roleRows = CountInkRows(roleArea, PaleInk);
            var fileRows = CountInkRows(new Rect(157, 411, 180, 31), PaleInk);
            var resultRows = CountInkRows(new Rect(158, 476, 190, 27), pixel => pixel.Red > 80 && pixel.Red > pixel.Green * 1.5);
            Assert.True(roleRows >= (multilineRole ? 3 : 7) && fileRows >= 6 && resultRows >= 7,
                $"Primary caption ink should stay readable at this scale. Role={roleRows}, file={fileRows}, result={resultRows} rows.");
            Assert.Equal("chat-1", canvas.NodeAt(At(140, 280)));
            Assert.Equal("ImportBatch.cs@1", canvas.NodeAt(At(140, 427)));
            Assert.Equal("r1-17-before", canvas.NodeAt(At(140, 497)));
            Assert.Equal("r2-17-before", canvas.NodeAt(At(800, 497)));

            Point At(double x, double y) => new Point(x, y).Transform(canvas.SceneToCanvas);

            static bool PaleInk(SkiaSharp.SKColor pixel) => pixel.Red > 80 && pixel.Green > 80 && pixel.Blue > 85;

            int CountInkRows(Rect area, Func<SkiaSharp.SKColor, bool> isInk)
            {
                var from = canvas.TranslatePoint(At(area.Left, area.Top), window)!.Value;
                var to = canvas.TranslatePoint(At(area.Right, area.Bottom), window)!.Value;
                var scale = frame.PixelSize.Width / window.ClientSize.Width;
                var rows = 0;
                for (var y = (int)(from.Y * scale); y < (int)(to.Y * scale); y++)
                {
                    if (Enumerable.Range((int)(from.X * scale), (int)((to.X - from.X) * scale))
                        .Any(x => isInk(bitmap.GetPixel(x, y)))) rows++;
                }
                return rows;
            }
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ThreeLineLiveRoleInBandKeepsItsClockSnapshotCoreTrailAndTrayIndividuallyVisibleAndSelectable()
    {
        const string role = "A very long reported role with enough words to occupy three wrapped lines";
        var records = new List<RecordedEvent>(); SceneEvent? root = null;
        foreach (var original in ReplayTests.Story().Events)
        {
            var item = original with { Seq = records.Count + 1 };
            if (item.Kind == SceneKind.SessionStarted && item.Session == "chat-4")
                item = item with { Payload = JsonSerializer.SerializeToElement(new { role }) };
            records.Add(Record(item));
            if (item.Kind == SceneKind.SessionStarted && item.Session == "chat-4")
            {
                root = item;
                records.Add(Record(item with { Seq = records.Count + 1, SourceId = "role-checkout", Kind = SceneKind.WorktreeObserved, How = Observed.Observed,
                    At = item.At.AddSeconds(1), Payload = JsonSerializer.SerializeToElement(new { worktreeProtocol = "worktree-v1", Worktree = new {
                        id = "role-checkout", repository = "role-repository", folder = "role-folder", branch = "role/controlled" } }) }));
            }
        }
        var controller = new ReplayController(ReplayDocument.FromRecordedEvents(records)); controller.Seek(controller.Document.LastSequence); controller.Select(null);
        var window = App.CreateWindow(controller); window.Height = 1600; window.Show();
        try
        {
            var connections = window.GetLogicalDescendants().OfType<Button>().Single(button => button.Name == "ShowConnections");
            Assert.True(connections.IsEffectivelyVisible);
            Assert.Equal(MainWindow.ShowSummaryLabel, connections.Content);
            Settle(); var canvas = window.GetLogicalDescendants().OfType<WorkspaceCanvas>().Single();
            Assert.True(canvas.IsEffectivelyVisible);
            var anchor = canvas.PositionOf("chat-4"); var height = canvas.ContentHeight; var before = SettledLabelDigest(window, canvas);
            foreach (var (kind, payload) in new[] {
                (SceneKind.RunStarted, JsonSerializer.SerializeToElement(new { runProtocol = "observed-subagents-v1", Run = new { id = "long-role-group", origin = "derived-session-group" } })),
                (SceneKind.RunMemberStarted, JsonSerializer.SerializeToElement(new { runProtocol = "observed-subagents-v1", Run = new { id = "long-role-group" }, Member = new { id = "long-role-child" } })) })
                records.Add(Record(root! with { Seq = records.Count + 1, SourceId = "role-observer-" + records.Count, Kind = kind, How = Observed.Observed,
                    At = records[^1].Event.At.AddSeconds(1), Payload = payload }));
            controller.Receive(ReplayDocument.FromRecordedEvents(records)); controller.Seek(controller.Document.LastSequence); Settle();
            Assert.Equal(anchor, canvas.PositionOf("chat-4")); Assert.Equal(height, canvas.ContentHeight);
            Assert.Equal(before, SettledLabelDigest(window, canvas)); // The tray and association cannot erase role, clock or snapshot glyphs.
            Assert.Equal(role, controller.Scene.Sessions["chat-4"].Role);
            Assert.Contains("long-role-child", canvas.VisibleNodeIds);
            Click(canvas.PositionOf("chat-4")!.Value); Assert.Equal("chat-4", controller.Selection);
            Click(canvas.PositionOf("long-role-child")!.Value); Assert.Equal(ReplaySelectionKind.ObservedMember, controller.SelectionKind);
            Point Marker(double dy) => anchor!.Value + new Vector(0, (dy - 28) * canvas.SceneToCanvas.M11);
            Click(Marker(147)); Assert.Equal("ImportBatch.cs@2", controller.Selection);
            Click(Marker(217)); Assert.Equal("r2-17-before", controller.Selection); Assert.Equal(6, controller.Scene.Trace("r2-17-before").Count);
            using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame);
            var directory = Path.Combine(AppContext.BaseDirectory, "Rendered"); Directory.CreateDirectory(directory);
            frame.Save(Path.Combine(directory, "session-role-3-lines-banded-core-controlled-preview.png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
            void Click(Point local)
            {
                var point = canvas.TranslatePoint(local, window)!.Value;
                window.MouseMove(point); window.MouseDown(point, MouseButton.Left); window.MouseUp(point, MouseButton.Left); Settle();
            }
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void LowerSnapshotCaptionInkSelectsItsSessionWithoutTakingTheFileOrCheckCenters()
    {
        const string role = "A very long reported role with enough words to occupy three wrapped lines";
        var start = new SceneEvent(1, "caption-root-start", DateTimeOffset.UnixEpoch, "caption-workspace", "caption-root", HarnessId.Codex,
            SceneKind.SessionStarted, Observed.Observed, JsonSerializer.SerializeToElement(new { role }));
        var records = new[] {
            Record(start),
            Record(start with { Seq = 2, SourceId = "caption-worktree", Kind = SceneKind.WorktreeObserved,
                Payload = JsonSerializer.SerializeToElement(new { worktreeProtocol = "worktree-v1", Worktree = new {
                    id = "caption-checkout", repository = "caption-repository", folder = "role-folder", branch = "role/controlled" } }) }),
            Record(start with { Seq = 3, SourceId = "caption-file", Kind = SceneKind.FileWritten,
                Payload = JsonSerializer.SerializeToElement(new { Artifact = new { id = "caption-file", path = "controlled.cs", digest = "sha256:controlled" } }) }),
            Record(start with { Seq = 4, SourceId = "caption-check", Kind = SceneKind.CheckRecorded,
                Payload = JsonSerializer.SerializeToElement(new { Check = new { id = "caption-check", passed = true, at = start.At }, Artifact = new { id = "caption-file" } }) }) };
        var controller = new ReplayController(ReplayDocument.FromRecordedEvents(records)); controller.Seek(4);
        var canvas = new WorkspaceCanvas(controller); var window = new Window { Width = 1000, Height = canvas.ContentHeight, Content = canvas }; window.Show();
        try
        {
            Settle(); var anchor = canvas.PositionOf("caption-root")!.Value;
            using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame);
            var directory = Path.Combine(AppContext.BaseDirectory, "Rendered"); Directory.CreateDirectory(directory);
            frame.Save(Path.Combine(directory, "session-snapshot-caption-pointer-controlled-preview.png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
            using var stream = new MemoryStream(); frame.Save(stream, Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
            using var bitmap = SkiaSharp.SKBitmap.Decode(stream.ToArray());
            var secondary = ((ISolidColorBrush)Night.Secondary).Color; var muted = ((ISolidColorBrush)Night.Muted).Color;
            var scale = frame.PixelSize.Width / window.ClientSize.Width;
            var from = canvas.TranslatePoint(Marker(14, 131), window)!.Value;
            var through = canvas.TranslatePoint(Marker(118, 138), window)!.Value;
            Point? captionInk = null;
            for (var y = (int)(from.Y * scale); y < (int)(through.Y * scale); y++)
            for (var x = (int)(from.X * scale); x < (int)(through.X * scale); x++)
                if (IsForeground(bitmap.GetPixel(x, y), secondary, muted)) captionInk = new Point((x + .5) / scale, (y + .5) / scale);
            Assert.NotNull(captionInk); // Exercise visible lower/right snapshot glyphs, not empty hit padding.
            Click(captionInk.Value); Assert.Equal("caption-root", controller.Selection);
            Click(canvas.TranslatePoint(Marker(0, 147), window)!.Value); Assert.Equal("caption-file", controller.Selection);
            Click(canvas.TranslatePoint(Marker(0, 217), window)!.Value); Assert.Equal("caption-check", controller.Selection);
            Assert.Equal(anchor, canvas.PositionOf("caption-root"));
            Assert.Equal(role, controller.Scene.Sessions["caption-root"].Role);

            Point Marker(double dx, double dy) => anchor + new Vector(dx, dy - 28) * canvas.SceneToCanvas.M11;
            void Click(Point point)
            { window.MouseMove(point); window.MouseDown(point, MouseButton.Left); window.MouseUp(point, MouseButton.Left); Settle(); }
        }
        finally { window.Close(); }
    }

    private static RecordedEvent Record(SceneEvent item) => new(item, new("receipt-" + item.Seq, item.Workspace, item.SourceId, item.Seq),
        new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false));

    /// <summary>
    /// The label's digest once the drawing has settled: the same in two frames in a row. On a Mac the first frames after the window
    /// opens still differ from run to run (issue 4), so a single frame taken then is not the label's picture.
    /// </summary>
    private static string SettledLabelDigest(Window window, WorkspaceCanvas canvas)
    {
        var last = LabelDigest(window, canvas);
        for (var frame = 0; frame < 80; frame++)
        {
            Settle(); Thread.Sleep(25);
            var next = LabelDigest(window, canvas);
            if (next == last) return next;
            last = next;
        }
        return last;
    }

    private static string LabelDigest(Window window, WorkspaceCanvas canvas)
    {
        using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame);
        using var stream = new MemoryStream(); frame.Save(stream, Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
        using var bitmap = SkiaSharp.SKBitmap.Decode(stream.ToArray());
        var anchor = canvas.PositionOf("chat-4")!.Value; var role = ((ISolidColorBrush)Night.Secondary).Color; var clock = ((ISolidColorBrush)Night.Muted).Color;
        Point Local(double x, double y) => canvas.TranslatePoint(anchor + new Vector(x, y - 28) * canvas.SceneToCanvas.M11, window)!.Value;
        var from = Local(-75, 43); var through = Local(120, 138); var scale = frame.PixelSize.Width / window.ClientSize.Width; var pixels = new List<byte>();
        for (var y = (int)(from.Y * scale); y < (int)(through.Y * scale); y++)
        for (var x = (int)(from.X * scale); x < (int)(through.X * scale); x++)
        {
            var pixel = bitmap.GetPixel(x, y);
            if (!IsForeground(pixel, role, clock) && !IsForeground(pixel, clock, role)) continue;
            pixels.AddRange(BitConverter.GetBytes(x)); pixels.AddRange(BitConverter.GetBytes(y));
            pixels.Add(pixel.Red); pixels.Add(pixel.Green); pixels.Add(pixel.Blue);
        }
        Assert.True(pixels.Count > 0);
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(pixels.ToArray()));
    }

    // Text is antialiased: classify its Night foreground blend, not only fully opaque pixels.
    private static bool IsForeground(SkiaSharp.SKColor pixel, Color color, Color other)
    {
        var ground = ((ISolidColorBrush)Night.Ground).Color;
        double Distance(Color foreground)
        {
            var dr = foreground.R - ground.R; var dg = foreground.G - ground.G; var db = foreground.B - ground.B;
            var pr = pixel.Red - ground.R; var pg = pixel.Green - ground.G; var pb = pixel.Blue - ground.B;
            var coverage = (double)(pr * dr + pg * dg + pb * db) / (dr * dr + dg * dg + db * db);
            return coverage < .25 ? double.MaxValue : Math.Pow(pr - coverage * dr, 2) + Math.Pow(pg - coverage * dg, 2) + Math.Pow(pb - coverage * db, 2);
        }
        return Distance(color) < 5 && Distance(color) < Distance(other);
    }

    private static void Settle() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
}
