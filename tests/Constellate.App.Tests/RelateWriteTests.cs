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
            controller.Receive(ReplayDocument.Connected(Workspace, Records(ExportStatus.Succeeded))); Settle();
            Assert.Equal("Relate · shared mind · rule written: import.checkpoint", line.Text);
            Assert.Single(window.RelateWrites, write => write.Store == RelateStore.SharedMind);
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
            // Newest first, each with its time.
            var newest = Assert.IsType<RelateWrite>(items[0].Tag);
            Assert.Equal("Relate · workspace ledger · check passed, 24 rows", newest.Line);
            Assert.Contains("10:58:00", Texts(items[0]));
            Assert.Contains("workspace ledger · check passed, 24 rows", Texts(items[0]));
            Assert.Contains(items, item => Texts(item).Contains("shared mind · rule written: import.checkpoint"));
            Capture(window, "relate-write-list-open.png");

            // On the Workspace graph the check's write selects the check.
            items[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            Assert.Equal("r2-17-before", controller.Selection);
            Assert.Equal(InspectorTab.Inspector, controller.Tab);
            // A delivery selects its packet's line.
            var delivery = Assert.Single(items, item => ((RelateWrite)item.Tag!).Words == "the Reviewer received revision 2 of import.checkpoint");
            delivery.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            Assert.Equal("ctx-review-02", controller.Selection);

            // The Memory view does not draw the check: the list says so and the selection stays.
            controller.SetView(ReplayView.Memory); Settle();
            Items(window)[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            var status = Find<TextBlock>(window, "RelateWriteListStatus");
            Assert.True(status.IsVisible);
            Assert.Equal("Not on this view: check passed, 24 rows.", status.Text);
            Assert.Equal("ctx-review-02", controller.Selection);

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
            Assert.Contains(window.RelateWrites, write => write.Line == "Relate · workspace ledger · revision 2 of import.checkpoint approved · replayed");
            Assert.True(glow.IsVisible);
            Assert.Equal(6, window.RelateWrites.Count);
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
        var root = Path.Combine(Path.GetTempPath(), "constellate-open-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "site"));
        try
        {
            var page = Path.Combine(root, "site", "index.html");
            var bytes = Encoding.UTF8.GetBytes("<!doctype html><title>Result</title><p>Built by a session.</p>");
            await File.WriteAllBytesAsync(page, bytes, TestContext.Current.CancellationToken);
            var digest = "sha256:" + Convert.ToHexStringLower(SHA256.HashData(bytes));
            RecordedEvent[] records =
            [
                Recorded(1, SceneKind.SessionStarted, new { role = "Builder" }),
                Recorded(2, SceneKind.FileWritten, new { Artifact = new { id = "page@1", path = "site/index.html", digest } }),
                Recorded(3, SceneKind.FileWritten, new { Artifact = new { id = "script@1", path = "tools/run.ps1", digest } })
            ];
            var controller = new ReplayController(ReplayDocument.Connected(Workspace, records));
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
                // The file on disk still has the recorded digest: it goes to the system's default program, once.
                await ClickAsync(window, open);
                Assert.Equal([Path.GetFullPath(page)], opened);
                Assert.Equal(RecordedFileOpening.Opened, note.Text);

                // Changed on disk: nothing opens, the screen says so, and offers to open it anyway.
                await File.AppendAllTextAsync(page, "<p>edited later</p>", TestContext.Current.CancellationToken);
                await ClickAsync(window, open);
                Assert.Single(opened);
                Assert.Equal((true, RecordedFileOpening.Changed), (note.IsVisible, note.Text));
                Assert.True(anyway.IsVisible);
                Capture(window, "open-file-changed.png");
                await ClickAsync(window, anyway);
                Assert.Equal(2, opened.Count);

                // Gone from disk: nothing to open, and nothing offered anyway.
                File.Delete(page);
                await ClickAsync(window, open);
                Assert.Equal(2, opened.Count);
                Assert.Equal(RecordedFileOpening.Missing, note.Text);
                Assert.False(anyway.IsVisible);

                // A script would run when opened: Open is not offered for it, and one line says why.
                controller.Select("script@1", InspectorTab.Inspector); Settle();
                Assert.DoesNotContain(window.GetLogicalDescendants().OfType<Button>(), button => button.Name == "OpenRecordedFile");
                Assert.Equal(RecordedFileOpening.NotADocument, Find<TextBlock>(window, "RecordedFileOpenNote").Text);

                // A window without this workspace's checkout does not offer Open.
                window.WorkspaceCheckout = () => null;
                controller.Select("page@1", InspectorTab.Inspector); Settle();
                Assert.DoesNotContain(window.GetLogicalDescendants().OfType<Button>(), button => button.Name == "OpenRecordedFile");
                Assert.Equal(RecordedFileOpening.NotOnThisMachine, Find<TextBlock>(window, "RecordedFileOpenNote").Text);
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

            // A recorded path never leaves the checkout.
            Assert.Null(RecordedFileOpening.Locate(root, "../outside.html"));
            Assert.Null(RecordedFileOpening.Locate(root, "site/../../outside.html"));
            Assert.Null(RecordedFileOpening.Locate(root, "/outside.html"));
            Assert.Null(RecordedFileOpening.Locate(root, "C:/outside.html"));
            Assert.Null(RecordedFileOpening.Locate(root, "site\\index.html"));
            Assert.Equal(Path.Combine(Path.GetFullPath(root), "site", "index.html"), RecordedFileOpening.Locate(root, "site/index.html"));
            Assert.False(RecordedFileOpening.IsDocument("tools/run.ps1"));
            Assert.False(RecordedFileOpening.IsDocument("start.js"));
            Assert.False(RecordedFileOpening.IsDocument("App.exe"));
            Assert.True(RecordedFileOpening.IsDocument("src/ImportBatch.cs"));
        }
        finally { Directory.Delete(root, true); }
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
