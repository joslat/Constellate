using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>W12 and W13: Relate visible on every write the stores report, and opening the result an agent built.</summary>
public sealed class RelateWriteTests
{
    private const string Workspace = "checkpoint-lab";

    [AvaloniaFact]
    public void TheHeaderNamesEachWriteTheFeedReportsAndNothingElse()
    {
        var records = Records(ExportStatus.Pending);
        var controller = Connected(records, 2);
        var window = App.CreateWindow(controller);
        window.Show(); Settle();
        try
        {
            var line = Find<TextBlock>(window, "RelateWriteLine");
            // What the store already held when the window opened is not announced as a new write.
            Assert.False(line.IsVisible);
            Assert.Empty(window.RelateWrites);
            var lines = new Dictionary<int, string>();
            for (var count = 3; count <= records.Length; count++)
            {
                Feed(controller, records, count);
                Assert.True(line.IsVisible);
                lines[count] = line.Text!;
            }
            Assert.Equal("Relate · workspace ledger · session Implementer started", lines[3]);
            Assert.Equal("Relate · workspace ledger · the Implementer received revision 1 of import.checkpoint", lines[4]);
            Assert.Equal("Relate · workspace ledger · ImportBatch.cs recorded", lines[5]);
            Assert.Equal("Relate · workspace ledger · check failed, 23 rows", lines[11]);
            Assert.Equal("Relate · workspace ledger · a proposal for import.checkpoint is waiting", lines[14]);
            Assert.Equal("Relate · workspace ledger · revision 2 of import.checkpoint approved", lines[15]);
            Assert.Equal("Relate · workspace ledger · the Reviewer received revision 2 of import.checkpoint", lines[16]);
            Assert.Equal("Relate · workspace ledger · the Implementer received revision 2 of import.checkpoint", lines[19]);
            Assert.Equal("Relate · workspace ledger · check passed, 24 rows", lines[21]);
            Assert.All(window.RelateWrites, write => Assert.False(write.Replayed));
            Assert.Equal(19, window.RelateWrites.Count);

            // The approval's export is still pending: the shared mind is not named until the ledger reports it done.
            Assert.DoesNotContain(window.RelateWrites, write => write.Store == RelateStore.SharedMind);
            // The same snapshot again, and a feed that stops, report nothing.
            Feed(controller, records, records.Length);
            controller.FeedUnavailable("Ledger refresh unavailable; the last verified observations are shown."); Settle();
            Assert.Equal(19, window.RelateWrites.Count);
            Assert.Equal("Relate · workspace ledger · check passed, 24 rows", line.Text);

            // The ledger now reports the approval's publication as succeeded: that is the shared mind's write.
            var before = DateTimeOffset.UtcNow;
            controller.Receive(ReplayDocument.Connected(Workspace, Records(ExportStatus.Succeeded))); Settle();
            Assert.Equal("Relate · shared mind · rule written: import.checkpoint", line.Text);
            var shared = Assert.Single(window.RelateWrites, write => write.Store == RelateStore.SharedMind);
            // The record holds no publication time: live, the write carries the moment this window saw it reported, and
            // says so. Every ledger write carries its event's recorded observation time.
            Assert.Equal(RelateWriteClock.SeenReported, shared.Clock);
            Assert.True(shared.At >= before && shared.At <= DateTimeOffset.UtcNow);
            Assert.StartsWith("Seen reported by its store at ", shared.TimeMeaning, StringComparison.Ordinal);
            Assert.All(window.RelateWrites.Where(write => write.Store == RelateStore.WorkspaceLedger), write =>
            {
                Assert.Equal(RelateWriteClock.Recorded, write.Clock);
                Assert.Contains(records, record => record.Event.At == write.At);
            });
            Capture(window, "relate-write-line-shared-mind.png");
        }
        finally { window.Close(); }

        // At the window's smallest width the longest line is shortened, the header stays inside its column, and the
        // whole line is in its tooltip.
        var narrow = Connected(Records(ExportStatus.Succeeded), 18);
        var small = App.CreateWindow(narrow);
        small.Width = small.MinWidth;
        small.Show(); Settle();
        try
        {
            Feed(narrow, Records(ExportStatus.Succeeded), 19);
            var line = Find<TextBlock>(small, "RelateWriteLine");
            var header = Find<Border>(small, "SharedMemoryHeader");
            var column = Assert.IsType<Grid>(header.Parent);
            const string longest = "Relate · workspace ledger · the Implementer received revision 2 of import.checkpoint";
            Assert.Equal((true, longest, longest), (line.IsVisible, line.Text, ToolTip.GetTip(line) as string));
            Assert.True(header.Bounds.Right <= column.Bounds.Width + .5, $"{header.Bounds.Right} > {column.Bounds.Width}");
            Assert.True(line.MaxWidth < 480, "The line was not narrowed: " + line.MaxWidth);
            // The breadcrumb keeps its measured width, up to the reserve: the line does not cut the name after "Constellate ›".
            var breadcrumb = Find<TextBlock>(small, "ScopeBreadcrumb");
            var whole = small.BreadcrumbWidth();
            Assert.Equal("Constellate  ›  Importer recovery", breadcrumb.Text);
            Assert.True(whole is > 0 and <= MainWindow.BreadcrumbReserve, "Breadcrumb width " + whole);
            Assert.True(breadcrumb.Bounds.Width + .5 >= whole, $"The breadcrumb was cut to {breadcrumb.Bounds.Width} of {whole}.");
            TestContext.Current.TestOutputHelper?.WriteLine($"column {column.Bounds.Width}, breadcrumb {breadcrumb.Bounds.Width} of {whole}, line {line.MaxWidth}");
            Capture(small, "relate-write-line-minimum-width.png");
        }
        finally { small.Close(); }
    }

    [AvaloniaFact]
    public void HoverOrClickOpensTheLastTwentyWritesAndEachSelectsItsNodeOrSaysItIsNotOnThisView()
    {
        var feed = new RelateWriteFeed();
        for (var index = 0; index < 25; index++)
            feed.Add(new(RelateStore.PersonalStore, "write " + index, DateTimeOffset.UnixEpoch.AddMinutes(index)));
        Assert.Equal(RelateWriteFeed.Capacity, feed.Recent.Count);
        Assert.Equal(["write 24", "write 5"], new[] { feed.Recent[0].Words, feed.Recent[^1].Words });

        var records = Records(ExportStatus.Succeeded);
        var controller = Connected(records, 2);
        var window = App.CreateWindow(controller);
        window.Show(); Settle();
        try
        {
            for (var count = 3; count <= records.Length; count++) Feed(controller, records, count);
            // Nineteen ledger receipts and the approval's publication.
            Assert.Equal(20, window.RelateWrites.Count);
            var header = Find<Border>(window, "SharedMemoryHeader");
            var list = Find<Border>(window, "RelateWriteList");
            Assert.False(list.IsVisible);
            var point = header.TranslatePoint(new Point(header.Bounds.Width / 2, header.Bounds.Height / 2), window)!.Value;
            window.MouseMove(point); Settle();
            Assert.True(list.IsVisible); // Hover opens the list.
            window.MouseDown(point, MouseButton.Left); window.MouseUp(point, MouseButton.Left); Settle();
            Assert.True(list.IsVisible); // A click pins it.
            window.MouseMove(new Point(20, 860)); Settle();
            Assert.True(list.IsVisible);

            var items = Items(window);
            Assert.Equal(20, items.Length);
            // Newest first, each with its time, and the list says which clock each kind of row uses.
            var newest = Assert.IsType<RelateWrite>(items[0].Tag);
            Assert.Equal("Relate · workspace ledger · check passed, 24 rows", newest.Line);
            Assert.Contains("10:58:00", Texts(items[0]));
            Assert.Contains("workspace ledger · check passed, 24 rows", Texts(items[0]));
            Assert.Contains(items, item => Texts(item).Contains("shared mind · rule written: import.checkpoint"));
            Assert.Equal(MainWindow.WriteClocks, Find<TextBlock>(window, "RelateWriteClocks").Text);
            Assert.Equal("Observed at 10:58:00 UTC, as the ledger recorded it.",
                ToolTip.GetTip(items[0].GetLogicalDescendants().OfType<TextBlock>().Single(text => text.Name == "RelateWriteTime")));
            Capture(window, "relate-write-list-open.png");

            // On the Workspace graph the check's write selects the check.
            items[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            Assert.Equal("r2-17-before", controller.Selection);
            Assert.Equal(InspectorTab.Inspector, controller.Tab);
            // A delivery selects its packet's line.
            var delivery = Assert.Single(items, item => ((RelateWrite)item.Tag!).Words == "the Reviewer received revision 2 of import.checkpoint");
            delivery.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            Assert.Equal("ctx-review-02", controller.Selection);

            // The Memory view lists rules, not checks: the list says where a check's write is selected, without saying
            // the view lacks it, and the selection stays.
            controller.SetView(ReplayView.Memory); Settle();
            Items(window)[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            var status = Find<TextBlock>(window, "RelateWriteListStatus");
            Assert.True(status.IsVisible);
            Assert.Equal(MainWindow.SelectOnMemory, status.Text);
            Assert.DoesNotContain("Not on this view", status.Text, StringComparison.Ordinal);
            Assert.Equal("ctx-review-02", controller.Selection);
            // The approval's write and the shared mind's write select the rule's revision the Memory view lists.
            var approved = controller.Scene.Heads["import.checkpoint"];
            Assert.True(window.GetLogicalDescendants().OfType<MemoryView>().Single().ListsRule(approved));
            Single(window, "revision 2 of import.checkpoint approved").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            Assert.False(status.IsVisible);
            Assert.Equal((approved, InspectorTab.Inspector), (controller.Selection, controller.Tab));
            controller.Select("ctx-review-02", InspectorTab.Inspector); Settle();
            Single(window, "rule written: import.checkpoint").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            Assert.Equal(approved, controller.Selection);
            Assert.Contains(window.GetLogicalDescendants().OfType<Button>(), button => button.Name == "MemoryDecision0" &&
                (string?)button.Tag == "import.checkpoint" && ReferenceEquals(button.BorderBrush, Night.Text));
            // A write that names no node, and a view that is not asked what it draws, deny nothing either.
            window.SelectWrite(new(RelateStore.PersonalStore, "this workspace recorded", DateTimeOffset.UtcNow)); Settle();
            Assert.Equal(MainWindow.NoNodeToSelect, status.Text);
            controller.SetView(ReplayView.Presence); Settle();
            window.SelectWrite(newest); Settle();
            Assert.Equal(MainWindow.SelectOnPresence, status.Text);
            Assert.Equal(approved, controller.Selection);
            controller.SetView(ReplayView.Workspace); Settle();

            // A second click on the header closes the pinned list.
            window.MouseDown(point, MouseButton.Left); window.MouseUp(point, MouseButton.Left); Settle();
            Assert.False(list.IsVisible);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task AWritePulsesIntoTheRelateMarkInItsHueAndLessMotionKeepsOnlyTheLine()
    {
        var records = Records(ExportStatus.Succeeded, late: item => item.Seq == 6);
        var controller = Connected(records, 2);
        var window = App.CreateWindow(controller);
        window.Show(); Settle();
        try
        {
            var glow = Find<Border>(window, "SharedMemoryRouteGlow");
            var ping = Find<Border>(window, "RelateWritePing");
            var line = Find<TextBlock>(window, "RelateWriteLine");
            var toggle = Find<CheckBox>(window, "ReducedMotion");
            toggle.IsChecked = true; Settle(); // Settles the opening signal.
            Assert.False(glow.IsVisible);

            // Less motion: the line, and no pulse.
            Feed(controller, records, 3);
            Assert.Equal((true, "Relate · workspace ledger · session Implementer started"), (line.IsVisible, line.Text));
            Assert.False(glow.IsVisible); Assert.False(ping.IsVisible);
            toggle.IsChecked = false; Settle();
            Assert.False(glow.IsVisible);

            // With motion: one pulse along the arrow in the session's harness hue, then a ping on the Relate mark.
            Feed(controller, records, 4);
            Assert.Equal("Relate · workspace ledger · the Implementer received revision 1 of import.checkpoint", line.Text);
            Assert.True(glow.IsVisible); Assert.True(ping.IsVisible);
            var hue = ((ISolidColorBrush)HarnessPresentation.Brush(HarnessId.Copilot)).Color;
            Assert.Equal(hue, ((ISolidColorBrush)glow.Background!).Color);
            Assert.Equal(hue, ((ISolidColorBrush)ping.BorderBrush!).Color);
            Assert.True(await UntilAsync(() => glow.Opacity > .5 && Canvas.GetLeft(glow) is > 9 and < 21));
            Capture(window, "relate-write-pulse-mid.png");
            // The ring pings on the Relate mark once the pulse arrives.
            Assert.True(await UntilAsync(() => ping.IsVisible && ping.Opacity > .5));
            Capture(window, "relate-write-ping-ring.png");
            Assert.True(await UntilAsync(() => !glow.IsVisible && !ping.IsVisible));

            // A file the session wrote moves too; a late receipt is filed with its mark and does not move.
            Feed(controller, records, 5);
            Assert.True(glow.IsVisible);
            Assert.True(await UntilAsync(() => !glow.IsVisible));
            Feed(controller, records, 6);
            Assert.Equal("Relate · workspace ledger · session Implementer ended · filed late", line.Text);
            Assert.False(glow.IsVisible);

            // Your approval is paper white.
            for (var count = 7; count <= 15; count++) Feed(controller, records, count);
            Assert.True(glow.IsVisible);
            Assert.Equal(((ISolidColorBrush)Night.Text).Color, ((ISolidColorBrush)glow.Background!).Color);
            toggle.IsChecked = true; Settle();
            Assert.False(glow.IsVisible); Assert.False(ping.IsVisible);
            Assert.True(line.IsVisible);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void InReplayTheSameWritesAppearAsTheClockPassesThemLabelledReplayed()
    {
        var records = Records(ExportStatus.Succeeded);
        var controller = new ReplayController(ReplayDocument.FromRecordedEvents(records));
        Assert.Equal(14, controller.Scene.Seq);
        var window = App.CreateWindow(controller);
        window.Show(); Settle();
        try
        {
            var glow = Find<Border>(window, "SharedMemoryRouteGlow");
            var line = Find<TextBlock>(window, "RelateWriteLine");
            Find<CheckBox>(window, "ReducedMotion").IsChecked = true; Settle();
            Find<CheckBox>(window, "ReducedMotion").IsChecked = false; Settle();
            Assert.Empty(window.RelateWrites);

            // Going back passes nothing.
            controller.Seek(10); Settle();
            Assert.Empty(window.RelateWrites);
            Assert.False(line.IsVisible);
            // A scrub forward passes four recorded writes. They appear, labelled, and the scrub cuts without a pulse.
            controller.Seek(14); Settle();
            Assert.Equal(4, window.RelateWrites.Count);
            Assert.All(window.RelateWrites, write => Assert.True(write.Replayed));
            Assert.Equal("Relate · workspace ledger · a proposal for import.checkpoint is waiting · replayed", line.Text);
            Assert.False(glow.IsVisible);
            // A deliberate step passes the approval and its recorded publication, with one pulse.
            controller.Step(1); Settle();
            Assert.Equal("Relate · shared mind · rule written: import.checkpoint · replayed", line.Text);
            var approval = Assert.Single(window.RelateWrites, write => write.Line == "Relate · workspace ledger · revision 2 of import.checkpoint approved · replayed");
            Assert.True(glow.IsVisible);
            Assert.Equal(6, window.RelateWrites.Count);
            // The approval has its recorded time. The publication has none in the record, and none is made up for it.
            Assert.Equal(records.Single(record => record.Event.Seq == controller.Scene.Seq).Event.At, approval.At);
            var shared = Assert.Single(window.RelateWrites, write => write.Store == RelateStore.SharedMind);
            Assert.Null(shared.At);
            window.OpenWriteList(pinned: true); Settle();
            var time = Single(window, shared.Words).GetLogicalDescendants().OfType<TextBlock>().Single(text => text.Name == "RelateWriteTime");
            Assert.Equal(("time not reported", "The record holds no time for this write."), (time.Text, ToolTip.GetTip(time) as string));
            Assert.Equal("10:47:00", Single(window, approval.Words).GetLogicalDescendants().OfType<TextBlock>().Single(text => text.Name == "RelateWriteTime").Text);
            Capture(window, "relate-write-list-replayed.png");
        }
        finally { window.Close(); }

        // The authored preview was never written to a store: it shows no write, and the list says why.
        var authored = new ReplayController(ReplayTests.Story());
        var preview = App.CreateWindow(authored);
        preview.Show(); Settle();
        try
        {
            authored.Seek(0); Settle();
            for (var step = 0; step < 21; step++) { authored.Step(1); Settle(); }
            Assert.Empty(preview.RelateWrites);
            Assert.False(Find<TextBlock>(preview, "RelateWriteLine").IsVisible);
            preview.OpenWriteList(pinned: true); Settle();
            Assert.Equal("The authored design preview writes nothing to Relate.", Find<TextBlock>(preview, "RelateWriteListEmpty").Text);
        }
        finally { preview.Close(); }
    }

    [AvaloniaFact]
    public async Task OpenUsesTheDefaultProgramOnlyForAnUnchangedDocumentAndSaysWhyOtherwise()
    {
        var scratch = Path.Combine(Path.GetTempPath(), "constellate-open-" + Guid.NewGuid().ToString("N"));
        var root = Path.Combine(scratch, "checkout");
        var outside = Path.Combine(scratch, "outside");
        Directory.CreateDirectory(Path.Combine(root, "site"));
        Directory.CreateDirectory(outside);
        var linked = Path.Combine(root, "linked");
        try
        {
            var page = Path.Combine(root, "site", "index.html");
            var bytes = Encoding.UTF8.GetBytes("<!doctype html><title>Result</title><p>Built by a session.</p>");
            await File.WriteAllBytesAsync(page, bytes, TestContext.Current.CancellationToken);
            var digest = "sha256:" + Convert.ToHexStringLower(SHA256.HashData(bytes));
            // A page that exists, named by an absolute path: the path is refused before anything is looked for.
            var absolute = Path.Combine(outside, "index.html");
            await File.WriteAllBytesAsync(absolute, bytes, TestContext.Current.CancellationToken);
            // The same page behind a folder link inside the checkout, which leads out of it.
            await File.WriteAllBytesAsync(Path.Combine(outside, "page.html"), bytes, TestContext.Current.CancellationToken);
            LinkFolder(linked, outside);
            RecordedEvent[] records =
            [
                Recorded(1, SceneKind.SessionStarted, new { role = "Builder" }),
                Recorded(2, SceneKind.FileWritten, new { Artifact = new { id = "page@1", path = "site/index.html", digest } }),
                Recorded(3, SceneKind.FileWritten, new { Artifact = new { id = "script@1", path = "tools/run.ps1", digest } }),
                Recorded(4, SceneKind.FileWritten, new { Artifact = new { id = "absolute@1", path = absolute.Replace('\\', '/'), digest } }),
                // A session that wrote in its own folder records a bare name; this window knows only the checkout.
                Recorded(5, SceneKind.FileWritten, new { Artifact = new { id = "own-folder@1", path = "ImportBatch.cs", digest } }),
                Recorded(6, SceneKind.FileWritten, new { Artifact = new { id = "linked@1", path = "linked/page.html", digest } })
            ];
            // The first three files first, so the frame shows the page's version without the later ones drawn over it.
            var controller = new ReplayController(ReplayDocument.Connected(Workspace, records[..3]));
            controller.Connect(null);
            var window = App.CreateWindow(controller);
            var opened = new List<string>();
            window.OpenWithShell = opened.Add;
            window.WorkspaceCheckout = () => root;
            window.Show(); Settle();
            try
            {
                controller.Select("page@1", InspectorTab.Inspector); Settle();
                var open = Find<Button>(window, "OpenRecordedFile");
                var anyway = Find<Button>(window, "OpenRecordedFileAnyway");
                var note = Find<TextBlock>(window, "RecordedFileOpenNote");
                Assert.False(anyway.IsVisible);
                // The tooltip states the limit: a page's own scripts run in the browser.
                Assert.Equal(RecordedFileOpening.OpenTip, ToolTip.GetTip(open));
                Assert.Contains("runs the page's own scripts", RecordedFileOpening.OpenTip, StringComparison.Ordinal);
                // The page on disk still has the recorded digest: it is served from this checkout on this computer only, and the
                // browser is opened at it, once (W13b).
                await ClickAsync(window, open);
                var address = window.PageServer!.Address("site/index.html")!;
                Assert.Equal([address.AbsoluteUri], opened);
                Assert.Equal(RecordedFileOpening.Served(address, "site/index.html", FileOnDisk.Same), note.Text);

                // Different on disk: nothing opens, the screen says what it found where, and offers to open it anyway.
                await File.AppendAllTextAsync(page, "<p>edited later</p>", TestContext.Current.CancellationToken);
                await ClickAsync(window, open);
                Assert.Single(opened);
                Assert.Equal((true, "The file in this checkout at site/index.html differs from this recorded version."), (note.IsVisible, note.Text));
                Assert.True(anyway.IsVisible);
                Capture(window, "open-file-changed.png");
                await ClickAsync(window, anyway);
                Assert.Equal(2, opened.Count);

                // Held open by another program: the sentence says it could not be read, not that it is gone.
                await using (new FileStream(page, FileMode.Open, FileAccess.Read, FileShare.None))
                    await ClickAsync(window, open);
                Assert.Equal(("The file in this checkout at site/index.html could not be read.", false), (note.Text, anyway.IsVisible));
                Assert.Equal(2, opened.Count);

                // Gone from disk: the sentence says where it looked; nothing to open, and nothing offered anyway.
                File.Delete(page);
                await ClickAsync(window, open);
                Assert.Equal(2, opened.Count);
                Assert.Equal("Not found in this checkout at site/index.html.", note.Text);
                Assert.False(anyway.IsVisible);

                // A recorded path that is not a path inside the checkout is refused before anything is looked for: the
                // page exists at that absolute path, and the screen does not say it is missing.
                controller.Receive(ReplayDocument.Connected(Workspace, records)); Settle();
                Assert.True(File.Exists(absolute));
                controller.Select("absolute@1", InspectorTab.Inspector); Settle();
                Assert.DoesNotContain(window.GetLogicalDescendants().OfType<Button>(), button => button.Name == "OpenRecordedFile");
                Assert.Equal("Open is not offered: the recorded path is not written as a path relative to this checkout.", Find<TextBlock>(window, "RecordedFileOpenNote").Text);

                // A bare name from a session's own folder is looked for in the checkout, and the sentence says so.
                controller.Select("own-folder@1", InspectorTab.Inspector); Settle();
                await ClickAsync(window, Find<Button>(window, "OpenRecordedFile"));
                Assert.Equal("Not found in this checkout at ImportBatch.cs.", Find<TextBlock>(window, "RecordedFileOpenNote").Text);

                // A folder link inside the checkout leads out of it: it is reported, and the page behind it is not opened,
                // though that page has the recorded digest.
                controller.Select("linked@1", InspectorTab.Inspector); Settle();
                await ClickAsync(window, Find<Button>(window, "OpenRecordedFile"));
                Assert.Equal("In this checkout, a folder on the way to linked/page.html is a link. Constellate does not open files through links.",
                    Find<TextBlock>(window, "RecordedFileOpenNote").Text);
                Assert.False(Find<Button>(window, "OpenRecordedFileAnyway").IsVisible);
                Assert.Equal(2, opened.Count);

                // A script would run when opened: Open is not offered for it, and one line says why.
                controller.Select("script@1", InspectorTab.Inspector); Settle();
                Assert.DoesNotContain(window.GetLogicalDescendants().OfType<Button>(), button => button.Name == "OpenRecordedFile");
                Assert.Equal(RecordedFileOpening.NotADocument, Find<TextBlock>(window, "RecordedFileOpenNote").Text);

                // A window without this workspace's checkout does not offer Open, and says only that.
                window.WorkspaceCheckout = () => null;
                controller.Select("page@1", InspectorTab.Inspector); Settle();
                Assert.DoesNotContain(window.GetLogicalDescendants().OfType<Button>(), button => button.Name == "OpenRecordedFile");
                Assert.Equal("Open is not offered: this window has no checkout of this workspace.", Find<TextBlock>(window, "RecordedFileOpenNote").Text);
                Assert.Equal(2, opened.Count);
            }
            finally { window.Close(); }

            // The authored preview has no files on disk.
            var authored = new ReplayController(ReplayTests.Story());
            var preview = App.CreateWindow(authored);
            var never = new List<string>();
            preview.OpenWithShell = never.Add;
            preview.Show(); Settle();
            try
            {
                authored.Select("ImportBatch.cs@1", InspectorTab.Inspector); Settle();
                Assert.Equal(RecordedFileOpening.AuthoredPreview, Find<TextBlock>(preview, "RecordedFileOpenNote").Text);
                Assert.Empty(never);
            }
            finally { preview.Close(); }

            // A recorded path never leaves the checkout, as text or through a folder link.
            Assert.Null(RecordedFileOpening.Locate(root, "../outside.html"));
            Assert.Null(RecordedFileOpening.Locate(root, "site/../../outside.html"));
            Assert.Null(RecordedFileOpening.Locate(root, "/outside.html"));
            Assert.Null(RecordedFileOpening.Locate(root, "C:/outside.html"));
            Assert.Null(RecordedFileOpening.Locate(root, "site\\index.html"));
            Assert.Equal(Path.Combine(Path.GetFullPath(root), "site", "index.html"), RecordedFileOpening.Locate(root, "site/index.html"));
            var behind = RecordedFileOpening.Locate(root, "linked/page.html");
            Assert.NotNull(behind);
            Assert.Equal(FileOnDisk.LinkedFolder, RecordedFileOpening.Compare(root, behind, digest));
            Directory.CreateDirectory(Path.Combine(outside, "deeper"));
            await File.WriteAllBytesAsync(Path.Combine(outside, "deeper", "page.html"), bytes, TestContext.Current.CancellationToken);
            Assert.Equal(FileOnDisk.LinkedFolder, RecordedFileOpening.Compare(root, RecordedFileOpening.Locate(root, "linked/deeper/page.html")!, digest));
            // The checkout itself may sit behind a link of its owner's: only the folders inside it are walked.
            var aliasRoot = Path.Combine(scratch, "checkout-alias");
            LinkFolder(aliasRoot, root);
            try
            {
                await File.WriteAllBytesAsync(page, bytes, TestContext.Current.CancellationToken);
                Assert.Equal(FileOnDisk.Same, RecordedFileOpening.Compare(aliasRoot, RecordedFileOpening.Locate(aliasRoot, "site/index.html")!, digest));
            }
            finally { Directory.Delete(aliasRoot); }
            Assert.False(RecordedFileOpening.IsDocument("tools/run.ps1"));
            Assert.False(RecordedFileOpening.IsDocument("start.js"));
            Assert.False(RecordedFileOpening.IsDocument("App.exe"));
            // Their default programs can run what is inside them.
            Assert.False(RecordedFileOpening.IsDocument("art/logo.svg"));
            Assert.False(RecordedFileOpening.IsDocument("data/rows.csv"));
            Assert.False(RecordedFileOpening.IsDocument("config/app.xml"));
            Assert.True(RecordedFileOpening.IsDocument("src/ImportBatch.cs"));
            Assert.True(RecordedFileOpening.IsDocument("site/index.html"));
        }
        finally
        {
            if (Directory.Exists(linked)) Directory.Delete(linked);
            Directory.Delete(scratch, true);
        }
    }

    /// <summary>A folder link: on Windows a junction, which needs no privilege and is the link the review found, elsewhere a
    /// symbolic link.</summary>
    private static void LinkFolder(string link, string target)
    {
        if (!OperatingSystem.IsWindows()) { Directory.CreateSymbolicLink(link, target); return; }
        var start = new System.Diagnostics.ProcessStartInfo("cmd.exe")
        { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in new[] { "/d", "/c", "mklink", "/J", link, target }) start.ArgumentList.Add(argument);
        using var junction = System.Diagnostics.Process.Start(start)!;
        junction.WaitForExit();
        Assert.True(junction.ExitCode == 0 && Directory.Exists(link), "The folder link was not made.");
    }

    [AvaloniaFact]
    public async Task TheControlledLoopsWritesAppearInTheHeaderAsTheLedgerReportsThem()
    {
        var ct = TestContext.Current.CancellationToken;
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        BaselineProposalTests.ProposerCoding coding = null!;
        await using var owner = await LiveWorkspaceSession.OpenAsync(paths.Options, action => Dispatcher.UIThread.Post(action),
            inputs => coding = new(inputs, BaselineRecoveryTests.ControlledImporter, BaselineRecoveryTests.ControlledExporter), ct);
        coding.Fixer = run => new FixedSourceGenerationTests.Fixer(coding, owner.BaselineImporter!.Source.ArtifactId)
            { Source = FixedSourceRecoveryTests.FixedImporter }.Run(run);
        var window = App.CreateLiveWindow(owner);
        window.Show(); Settle();
        var seen = new List<string>();
        async Task Collect()
        {
            Assert.True(await owner.RefreshAsync(ct));
            Settle();
            foreach (var write in window.RelateWrites.Reverse()) if (!seen.Contains(write.Line)) seen.Add(write.Line);
        }
        try
        {
            await Collect();
            Assert.DoesNotContain(seen, line => line.Contains("workspace ledger", StringComparison.Ordinal));
            await ClickAction(window, "StartTaskButton"); await Collect();
            await ClickAction(window, "ReturnToCheckpoint", startsTask: false);
            await ClickAction(window, "ReviewBaselineButton");
            await ClickAction(window, "RunBaselineCheckButton"); await Collect();
            await ClickAction(window, "ProposeRevisionButton"); await Collect();
            var input = Find<TextBox>(window, "ComposerInput");
            input.Focus(); window.KeyTextInput("Save each row and its checkpoint together."); Settle();
            await ClickAction(window, "SendButton"); await Collect();
            await ClickAction(window, "GenerateFixedSourceButton"); await Collect();
            await ClickAction(window, "ReviewFixedButton");
            await ClickAction(window, "RunFixedCheckButton"); await Collect();
            TestContext.Current.TestOutputHelper?.WriteLine(string.Join(Environment.NewLine, seen));

            // The sessions were started when the workspace opened, before this window: they are not announced as new.
            Assert.DoesNotContain(seen, line => line.EndsWith(" started", StringComparison.Ordinal));
            Assert.Contains("Relate · workspace ledger · session Importer · tool call recorded", seen);
            Assert.Contains("Relate · workspace ledger · revision 1 of import.checkpoint recorded, an assumption", seen);
            Assert.Contains("Relate · workspace ledger · the Importer received revision 1 of import.checkpoint", seen);
            Assert.Contains("Relate · workspace ledger · ImportBatch.cs recorded", seen);
            Assert.Contains("Relate · workspace ledger · session Importer ended", seen);
            Assert.Contains("Relate · workspace ledger · SummaryExport.cs recorded", seen);
            Assert.Contains("Relate · workspace ledger · check failed, 23 rows", seen);
            Assert.Contains("Relate · workspace ledger · a proposal for import.checkpoint is waiting", seen);
            Assert.Contains("Relate · workspace ledger · your sentence recorded", seen);
            Assert.Contains("Relate · workspace ledger · revision 2 of import.checkpoint approved", seen);
            Assert.Contains("Relate · shared mind · rule written: import.checkpoint", seen);
            Assert.Contains("Relate · workspace ledger · the Fixer received revision 2 of import.checkpoint", seen);
            Assert.Contains("Relate · workspace ledger · check passed, 24 rows", seen);
            Assert.DoesNotContain(seen, line => line.Contains("replayed", StringComparison.Ordinal));
            window.OpenWriteList(pinned: true); Settle();
            Capture(window, "relate-write-list-controlled-loop.png");
            window.CloseWriteList(); Settle();

            // The importer's session wrote in its own folder and recorded a bare name. This window knows the checkout
            // only, so Open says where it looked and opens nothing.
            var opened = new List<string>();
            window.OpenWithShell = opened.Add;
            var importer = owner.Controller.Scene.Artifacts.Values.First(node => node.Path == "ImportBatch.cs");
            owner.Controller.Select(importer.Id, InspectorTab.Inspector); Settle();
            await ClickAsync(window, Find<Button>(window, "OpenRecordedFile"));
            Assert.Equal("Not found in this checkout at ImportBatch.cs.", Find<TextBlock>(window, "RecordedFileOpenNote").Text);
            Assert.Empty(opened);
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task HomeStoreAndSharedMindWritesAppearOnlyOnceTheirStoresReportThem()
    {
        var ct = TestContext.Current.CancellationToken;
        using var paths = new LiveWorkspaceTests.Paths();
        var repo = Path.Combine(paths.Root, "repository");
        var homeRoot = Path.Combine(paths.Root, "profile", ".constellate", "home");
        await SelectedWorkspaceTests.InitializeAsync(repo);
        await SelectedWorkspaceTests.WriteMindAsync(repo, "Original imported rule.");
        await SelectedWorkspaceTests.GitAsync(repo, "add", ".mind");
        await SelectedWorkspaceTests.GitAsync(repo, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "commit", "--quiet", "-m", "Controlled source");
        var plain = paths.Options with { WorkspacePath = repo };
        // A first opening imports the committed rule; an edit made while the workspace is closed is observed on reopening.
        await (await LiveWorkspaceSession.OpenAsync(plain, action => Dispatcher.UIThread.Post(action), inputs => new LiveWorkspaceTests.ControlledCoding(inputs), ct)).DisposeAsync();
        var note = Path.Combine(repo, ".mind", "Revision", "revision.md");
        await File.WriteAllTextAsync(note, (await File.ReadAllTextAsync(note, ct)).Replace("Original imported rule.", "Observed file edit awaiting the owner.", StringComparison.Ordinal),
            new UTF8Encoding(false), ct);

        await using var owner = await LiveWorkspaceSession.OpenAsync(plain with { HomeRoot = homeRoot }, action => Dispatcher.UIThread.Post(action),
            inputs => new LiveWorkspaceTests.ControlledCoding(inputs), ct);
        owner.Controller.SetView(ReplayView.Memory);
        var window = App.CreateLiveWindow(owner);
        window.Show(); Settle();
        try
        {
            // Opening the workspace live recorded it in the home store; the line appears once the store said so.
            await owner.HomeRegistration;
            Assert.True(await UntilAsync(() => window.RelateWrites.Any(write => write.Store == RelateStore.PersonalStore)));
            Assert.Equal("Relate · your personal store · this workspace recorded", Find<TextBlock>(window, "RelateWriteLine").Text);

            // The owner approves the observed file edit in the composer. The ledger records it, then reports its publication.
            Click(Find<Button>(window, "MemoryFileCandidate0"));
            Find<TextBox>(window, "ComposerInput").Text = "Save each row and its checkpoint together.";
            Settle();
            Click(Find<Button>(window, "SendButton"));
            await window.ActionCompletion.WaitAsync(TimeSpan.FromSeconds(30), ct);
            Assert.True(await owner.RefreshAsync(ct));
            Settle();
            Assert.Contains(window.RelateWrites, write => write.Store == RelateStore.WorkspaceLedger &&
                write.Words == "revision 2 of rule approved");
            var published = Assert.Single(window.RelateWrites, write => write.Store == RelateStore.SharedMind);
            Assert.Equal("Relate · shared mind · rule written: rule", published.Line);
            Assert.Equal(ExportStatus.Succeeded, owner.Controller.Document.Records.Single(record => record.Event.Kind == SceneKind.InputAnswered).Metadata.Export);

            // Keeping the rule as personal: the line appears after the home store reports the rule kept.
            var head = owner.Controller.Scene.Heads["rule"];
            Click(Find<Button>(window, "MemoryDecision0"));
            Assert.Equal(head, owner.Controller.LedgerSelection);
            Click(Find<Button>(window, "KeepPersonalRule"));
            Click(Assert.Single(window.OwnedWindows).GetLogicalDescendants().OfType<Button>().Single(button => button.Name == "ConfirmKeepPersonalRule"));
            await window.PersonalMindCompletion.WaitAsync(TimeSpan.FromSeconds(60), ct);
            Settle();
            await window.PersonalMindCompletion.WaitAsync(TimeSpan.FromSeconds(60), ct);
            Settle();
            Assert.Equal("Relate · your personal store · a personal rule kept", Find<TextBlock>(window, "RelateWriteLine").Text);
            Assert.Equal(head, window.RelateWrites[0].Node);
            Assert.Single((await new HomeStore(homeRoot).ReadAsync(ct)).Items);
            // The Memory view, where the rule was kept from, lists it: selecting the write selects it there.
            owner.Controller.Select(null); Settle();
            window.SelectWrite(window.RelateWrites[0]); Settle();
            Assert.Equal((ReplayView.Memory, head), (owner.Controller.View, owner.Controller.LedgerSelection));
            Assert.False(Find<TextBlock>(window, "RelateWriteListStatus").IsVisible);
            window.OpenWriteList(pinned: true); Settle();
            Capture(window, "relate-write-list-personal-and-shared.png");
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    // The story's observations as the store commits them: one receipt each, applied, with the approval's export status.
    private static RecordedEvent[] Records(ExportStatus approvalExport, Func<SceneEvent, bool>? late = null) =>
        ReplayTests.Story().Events.Select(item => new RecordedEvent(item, new EventReceipt("event:" + item.Seq, item.Workspace, item.SourceId, item.Seq),
            new EventMetadata(ProjectionDisposition.Applied,
                item.Kind == SceneKind.InputAnswered && item.Payload.TryGetProperty("Decision", out _) ? approvalExport : ExportStatus.NotApplicable,
                late?.Invoke(item) == true))).ToArray();

    private static RecordedEvent Recorded(long seq, SceneKind kind, object payload)
    {
        var item = new SceneEvent(seq, "test:open:" + seq, DateTimeOffset.Parse("2026-12-06T10:00:00Z").AddMinutes(seq), Workspace, "builder-1",
            HarnessId.ClaudeCode, kind, Observed.Observed, JsonSerializer.SerializeToElement(payload));
        return new(item, new EventReceipt("event:" + seq, Workspace, item.SourceId, seq),
            new EventMetadata(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false));
    }

    private static ReplayController Connected(RecordedEvent[] records, int count)
    {
        var controller = new ReplayController(ReplayDocument.Connected(Workspace, records[..count]));
        controller.Connect(null);
        return controller;
    }

    private static void Feed(ReplayController controller, RecordedEvent[] records, int count)
    {
        controller.Receive(ReplayDocument.Connected(Workspace, records[..count]));
        Settle();
    }

    private static Button[] Items(Window window) => window.GetLogicalDescendants().OfType<Button>().Where(item => item.Name == "RelateWriteItem").ToArray();
    private static Button Single(Window window, string words) => Assert.Single(Items(window), item => ((RelateWrite)item.Tag!).Words == words);
    private static string Texts(Control control) => string.Join(" ", control.GetLogicalDescendants().OfType<TextBlock>().Select(text => text.Text));

    private static async Task ClickAsync(MainWindow window, Button button)
    {
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await window.FileOpenCompletion;
        Settle();
    }

    private static void Click(Button button) { button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); }

    private static async Task ClickAction(MainWindow window, string name, bool startsTask = true)
    {
        var button = Find<Button>(window, name);
        Assert.True(button.IsEnabled, name + " is not enabled.");
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if (startsTask) await window.ActionCompletion;
        Settle();
    }

    private static async Task<bool> UntilAsync(Func<bool> condition)
    {
        var started = System.Diagnostics.Stopwatch.StartNew();
        while (started.Elapsed < TimeSpan.FromSeconds(5))
        {
            Settle();
            if (condition()) return true;
            await Task.Delay(8, TestContext.Current.CancellationToken);
        }
        return false;
    }

    private static void Capture(Window window, string name)
    {
        Settle();
        using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame);
        var folder = Path.Combine(AppContext.BaseDirectory, "Rendered"); Directory.CreateDirectory(folder);
        frame.Save(Path.Combine(folder, name), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }

    private static T Find<T>(Window window, string name) where T : Control
        => Assert.IsType<T>(Assert.Single(window.GetLogicalDescendants().OfType<T>(), item => item.Name == name));
    private static void Settle() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
}
