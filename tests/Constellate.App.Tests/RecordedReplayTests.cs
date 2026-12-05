using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

public sealed class RecordedReplayTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static string PublicManifest => Path.Combine(AppContext.BaseDirectory, "Story", "recordings", "first-live-claude", "manifest.json");

    [Fact]
    public void ExplicitRecordingRouteIsExclusiveAndKeepsAuthoredDefaultAndLiveAdmission()
    {
        var authored = ReplayOptions.Parse([]); Assert.Null(authored.RecordingManifestPath);
        var recorded = ReplayOptions.Parse(["--recording", PublicManifest, "--moment", "Passing", "--verify-replay"]);
        Assert.Equal(PublicManifest, recorded.RecordingManifestPath); Assert.True(recorded.VerifyReplay);
        Assert.Equal(StoryMoment.Passing, recorded.Moment);
        Assert.Throws<ArgumentException>(() => ReplayOptions.Parse(["--recording", PublicManifest, "--events", authored.EventsPath]));
        Assert.Throws<ArgumentException>(() => ReplayOptions.Parse(["--recording", PublicManifest, "--recording", PublicManifest]));
        Assert.Throws<ArgumentException>(() => ReplayOptions.Parse(["--recording"]));
        Assert.Throws<ArgumentException>(() => AppLaunchOptions.Parse(["--live", "--recording", PublicManifest]));
        Assert.Equal(AppLaunchMode.VerifyReplay, AppLaunchOptions.Parse(["--recording", PublicManifest, "--verify-replay"]).Mode);
    }

    [Fact]
    public async Task PublicPackageRetainsOriginalSelectedEnvelopesAndDeclaredContextWithoutCanonicalBootstrap()
    {
        var before = SHA256.HashData(await File.ReadAllBytesAsync(PublicManifest, Ct));
        var package = await RecordedReplayPackage.LoadAsync(PublicManifest, Ct);
        Assert.Equal(22, package.Records.Count); Assert.Equal(132, package.Records[^1].Event.Seq);
        Assert.Equal("Checkpoint Lab", package.Bootstrap.Name); Assert.Equal("resume-import", Assert.Single(package.Bootstrap.Tasks).Id);
        Assert.Equal(HarnessId.ClaudeCode, Assert.Single(package.Bootstrap.Harnesses).Harness);
        Assert.Equal("claude-sonnet-5-5", package.Context.Source.Versions["reportedModel"]);
        Assert.Equal("6d24d6cb82570cf4790b14cb7200bfb3620b26c3", package.Context.Source.Commit);
        Assert.Equal(package.Context.Source.SelectedSeq, package.Records.Select(r => r.Event.Seq));
        Assert.DoesNotContain(package.Records, r => r.Event.Kind == SceneKind.SettingsChanged);
        Assert.All(package.Records, r => Assert.Equal(ProjectionDisposition.Applied, r.Metadata.Projection));
        Assert.Equal(3, package.Context.Artifacts.Count);
        Assert.Equal(before, SHA256.HashData(await File.ReadAllBytesAsync(PublicManifest, Ct)));
    }

    [Theory]
    [InlineData("schema")]
    [InlineData("duplicate")]
    [InlineData("unknown")]
    [InlineData("traversal")]
    [InlineData("rooted")]
    [InlineData("events-hash")]
    [InlineData("source-hash")]
    [InlineData("bootstrap")]
    [InlineData("selected-seq")]
    [InlineData("artifact-hash")]
    [InlineData("artifact-reference")]
    [InlineData("large")]
    public async Task InvalidPackageIsRejectedBeforeChildOrReplayDirectory(string fault)
    {
        using var fixture = new PackageCase(); var m = fixture.Manifest;
        switch (fault)
        {
            case "schema": m["schemaVersion"] = 2; break;
            case "unknown": m["unexpected"] = "not a v1 field"; break;
            case "traversal": m["eventsFile"] = "../events.json"; break;
            case "rooted": m["eventsFile"] = Path.GetFullPath(Path.Combine(fixture.Root, "events.json")); break;
            case "events-hash": m["eventsSha256"] = new string('0', 64); break;
            case "source-hash": m["source"]!["acceptanceProofSha256"] = "not a hash"; break;
            case "bootstrap": m["workspace"]!["tasks"]![0]!["goal"] = ""; break;
            case "selected-seq": m["source"]!["selectedSeq"]![0] = 2; break;
            case "artifact-hash": m["artifacts"]![0]!["sha256"] = new string('0', 64); break;
            case "artifact-reference": m["artifacts"]![0]!["artifactId"] = "not-the-recorded-artifact"; break;
        }
        fixture.WriteManifest();
        if (fault == "duplicate") await File.WriteAllTextAsync(fixture.ManifestPath,
            (await File.ReadAllTextAsync(fixture.ManifestPath, Ct)).Replace("\"schemaVersion\": 1", "\"schemaVersion\": 1, \"schemaVersion\": 1", StringComparison.Ordinal), Ct);
        if (fault == "large") await File.WriteAllTextAsync(fixture.ManifestPath, new string(' ', 131_073), Ct);
        var error = await Assert.ThrowsAsync<InvalidDataException>(() => ReplaySession.OpenAsync(fixture.Options with { RelateBinaryPath = "not-a-binary" }, Ct));
        Assert.DoesNotContain("ReplayProcessId", error.Data.Keys.Cast<object>()); Assert.False(Directory.Exists(fixture.ReplayRoot));
    }

    [Theory]
    [InlineData("projection-missing")]
    [InlineData("late-missing")]
    [InlineData("receipt")]
    [InlineData("receipt-state")]
    [InlineData("duplicate-source")]
    [InlineData("missing-session")]
    [InlineData("unknown-kind")]
    [InlineData("metadata-duplicate")]
    public async Task RecordedEnvelopeAndDispositionCannotDefaultOrDivergeBeforeStartup(string fault)
    {
        using var fixture = new PackageCase(); var r = fixture.Events[0]!;
        switch (fault)
        {
            case "projection-missing": r["Metadata"]!.AsObject().Remove("Projection"); break;
            case "late-missing": r["Metadata"]!.AsObject().Remove("Late"); break;
            case "receipt": r["Receipt"]!["Seq"] = 900; break;
            case "receipt-state": r["Receipt"]!["State"] = "not committed"; break;
            case "duplicate-source": fixture.Events[1]!["Event"]!["SourceId"] = r["Event"]!["SourceId"]!.DeepClone(); fixture.Events[1]!["Receipt"]!["SourceId"] = r["Event"]!["SourceId"]!.DeepClone(); break;
            case "missing-session": r["Event"]!.AsObject().Remove("Session"); break;
            case "unknown-kind": r["Event"]!["Kind"] = "InventedKind"; break;
        }
        fixture.WriteEvents();
        if (fault == "metadata-duplicate")
        {
            var text = await File.ReadAllTextAsync(fixture.EventsPath, Ct);
            var duplicated = text.Replace("\"Projection\": \"applied\"", "\"Projection\": \"applied\", \"Projection\": \"applied\"", StringComparison.Ordinal);
            Assert.NotEqual(text, duplicated); text = duplicated;
            await File.WriteAllTextAsync(fixture.EventsPath, text, Ct); fixture.UpdateEventsHash();
        }
        await Assert.ThrowsAsync<InvalidDataException>(() => ReplaySession.OpenAsync(fixture.Options with { RelateBinaryPath = "not-a-binary" }, Ct));
        Assert.False(Directory.Exists(fixture.ReplayRoot));
    }

    [Fact]
    public async Task RealRecordedReplayPreservesCoreQueriesSequenceGapsAndOnlyNewStoreOwnership()
    {
        using var fixture = new PackageCase();
        var source = await RecordedReplayPackage.LoadAsync(fixture.ManifestPath, Ct);
        var replay = await ReplaySession.OpenAsync(fixture.Options, Ct); var pid = replay.ProcessId;
        try
        {
            Assert.Equal(ReplayOrigin.StoreRecording, replay.Document.Origin); Assert.NotNull(replay.Document.RecordingContext);
            Assert.Equal(22, replay.Document.Records.Count); Assert.Equal(132, replay.Document.LastSequence);
            Assert.Equal(Serialize(source.Records), Serialize(replay.Document.SourceRecording!));
            Assert.StartsWith("Replay metadata:", replay.Document.MetadataSummary(132));
            Assert.Equal(source.Records.Select(r => SceneEventJson.Serialize(r.Event)), replay.Document.Records.Select(r => SceneEventJson.Serialize(r.Event)));
            Assert.Equal(source.Records.Select(r => r.Metadata.Projection), replay.Document.Records.Select(r => r.Metadata.Projection));
            Assert.DoesNotContain(replay.Document.Records, r => r.Event.Kind == SceneKind.SettingsChanged);
            Assert.False(replay.Controller.IsConnected); Assert.False(replay.Controller.CanCompose);
            Assert.False(Directory.Exists(Path.Combine(replay.RunDirectory, ".mind")));
            var checks = replay.Document.At(132).Checks.Values.ToArray(); Assert.Equal(2, checks.Length);
            Assert.Equal(23, Assert.Single(checks, c => !c.Passed).Rows); Assert.Equal(24, Assert.Single(checks, c => c.Passed).Rows);
            var passing = checks.Single(c => c.Passed); var trace = Assert.Single(await replay.Store.TraceAsync(passing.Id, Ct));
            Assert.True(trace.Passed); Assert.Equal(Assert.Single(source.Records, r => r.Event.Seq == 103).Event.Payload.GetProperty("Interaction").GetProperty("text").GetString(), trace.Words);
            Assert.Equal(2, (await replay.Store.FindStaleAsync("import.checkpoint", Ct)).Count);
            var heads = await replay.Store.ListDecisionsAsync(null, Ct); Assert.Equal(2, heads.Count);
            Assert.Contains(heads, h => h.Key == "summary.format");
            Assert.NotEmpty(await replay.Store.FindRecipientsAsync(trace.Revision, Ct));
            Assert.Equal(6, replay.Document.At(132).Trace(passing.Id).Count);
            Assert.Equal(24, (await replay.Store.ReadEvidenceAsync(passing.Id, Ct)).Check.RowCount);
        }
        finally { await replay.DisposeAsync(); }
        Absent(pid);
        await using var again = await ReplaySession.OpenAsync(fixture.Options, Ct);
        Assert.NotEqual(replay.DataDirectory, again.DataDirectory); Assert.Equal(Serialize(replay.Document.Records), Serialize(again.Document.Records));
        var secondPid = again.ProcessId; await again.DisposeAsync(); Absent(secondPid);
    }

    [Fact]
    public async Task ExplicitRawOnlyRecordStaysRawAndNeverPromotesItsProposal()
    {
        using var fixture = new PackageCase();
        var prior = fixture.Events[0]!["Event"]!.Deserialize<SceneEvent>(SceneEventJson.Options)!;
        var raw = prior with { Seq = 133, SourceId = "controlled-raw-proposal", Kind = SceneKind.InputNeeded,
            Payload = JsonSerializer.SerializeToElement(new { Decision = new { key = "unobserved.rule" }, Revision = new { id = "unobserved-revision", text = "raw claim", state = "proposed", basis = "agent-inferred", at = prior.At }, PROPOSED_BY = prior.Session }) };
        fixture.Events.Add(JsonSerializer.SerializeToNode(new RecordedEvent(raw, new("controlled-raw-receipt", raw.Workspace, raw.SourceId, raw.Seq), new(ProjectionDisposition.RawOnly, ExportStatus.NotApplicable, false)), SceneEventJson.Options));
        fixture.Manifest["source"]!["selectedSeq"]!.AsArray().Add(133); fixture.WriteEvents();
        var replay = await ReplaySession.OpenAsync(fixture.Options, Ct); var pid = replay.ProcessId;
        try
        {
            Assert.Equal(23, replay.Document.Records.Count); Assert.Equal(ProjectionDisposition.RawOnly, replay.Document.Records[^1].Metadata.Projection);
            Assert.DoesNotContain("unobserved-revision", replay.Document.At(133).Rules.Keys);
            Assert.DoesNotContain(await replay.Store.ListDecisionsAsync(null, Ct), h => h.Key == "unobserved.rule");
        }
        finally { await replay.DisposeAsync(); } Absent(pid);
    }

    [Fact]
    public async Task DomainImportFailureAfterChildStartStillClosesOriginalAndCancellationStartsNothing()
    {
        using var fixture = new PackageCase(); fixture.Events.RemoveAt(0); fixture.Manifest["source"]!["selectedSeq"]!.AsArray().RemoveAt(0); fixture.WriteEvents();
        var failure = await Assert.ThrowsAsync<MindStoreException>(() => ReplaySession.OpenAsync(fixture.Options, Ct));
        Absent(Assert.IsType<int>(failure.Data["ReplayProcessId"]));
        using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
        var unused = Path.Combine(fixture.Root, "cancelled-replays");
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ReplaySession.OpenAsync(fixture.Options with { ReplayRoot = unused }, cancelled.Token));
        Assert.False(Directory.Exists(unused));
    }

    [Fact]
    public async Task VerifyPrintsAPlainSummaryFromTheStoreAfterTheUnchangedJsonOnlyInATerminal()
    {
        using var fixture = new PackageCase();
        string[] args = ["--recording", fixture.ManifestPath, "--relate-binary", ReplayBinary.Resolve(null), "--replay-root", fixture.ReplayRoot, "--moment", "Passing", "--verify-replay"];
        // Redirected output (scripts, tools, CI) stays one JSON document.
        using (var plain = new StringWriter()) using (var plainErrors = new StringWriter())
        {
            Assert.Equal(0, await ReplayVerification.RunAsync(args, plain, plainErrors, summary: false, Ct));
            using var only = JsonDocument.Parse(plain.ToString());
            Assert.Empty(plainErrors.ToString());
        }
        using var output = new StringWriter(); using var errors = new StringWriter();
        Assert.Equal(0, await ReplayVerification.RunAsync(args, output, errors, summary: true, Ct));
        Assert.Empty(errors.ToString());
        var text = output.ToString().ReplaceLineEndings("\n");
        var split = text.LastIndexOf("\nSummary of the verified records above:", StringComparison.Ordinal);
        Assert.True(split > 0, "The summary follows the JSON report.");
        using var json = JsonDocument.Parse(text[..split]);
        var report = json.RootElement;
        var lines = text[(split + 1)..].Split('\n', StringSplitOptions.RemoveEmptyEntries);
        // Every value comes from the store's answers in the report; 23 and row 17 come from the failed check's evidence.
        var trace = Assert.Single(report.GetProperty("Provenance").EnumerateArray());
        var after = report.GetProperty("Evidence").GetProperty("Check");
        var holders = report.GetProperty("StaleHolders").EnumerateArray().ToArray();
        var importer = Assert.Single(holders, holder => holder.GetProperty("Role").GetString() == "Importer");
        Assert.Equal(5, lines.Length);
        // The revision before is the one the store links to the failed file; here the importer still holds it.
        Assert.Equal("Before: 23 rows, row 17 missing (Importer, rule " + importer.GetProperty("Holds").GetString() + " (R1)).", lines[1]);
        Assert.Equal("After: " + after.GetProperty("RowCount").GetInt64() + " rows, no rows missing (Fixer, rule " + trace.GetProperty("Revision").GetString() + " (R2)).", lines[2]);
        // The trace returns who said the words, not an approval record.
        Assert.Equal("Rule: \"" + trace.GetProperty("Words").GetString() + "\", said by " + trace.GetProperty("SaidBy").GetString() + ".", lines[3]);
        Assert.Equal("Rule: \"The importer must save each row and its checkpoint together.\", said by you.", lines[3]);
        Assert.Equal("Still holding a replaced revision: " + string.Join(", ", holders.Select(holder =>
            holder.GetProperty("Role").GetString() + " (" + holder.GetProperty("Holds").GetString() + ")")) + ".", lines[4]);
        Assert.Contains("Importer (", lines[4], StringComparison.Ordinal); Assert.Contains("Proposer (", lines[4], StringComparison.Ordinal);
    }

    [AvaloniaFact]
    public async Task ActualRecordedDataRendersFencedReadOnlyStoryWithoutInventedTypingOrControlCheck()
    {
        using var fixture = new PackageCase(); var replay = await ReplaySession.OpenAsync(fixture.Options, Ct); var pid = replay.ProcessId;
        var window = App.CreateWindow(replay.Controller); window.Show(); Settle();
        try
        {
            var controller = replay.Controller;
            controller.ShowMoment(StoryMoment.Waiting); Settle(); Assert.Equal(94, controller.Scene.Seq);
            Assert.Single(controller.Scene.PendingProposals); Assert.Empty(controller.Scene.Words);
            Assert.False(Find<Button>(window, "SendButton").IsEnabled); Capture(window, "waiting");
            controller.ShowMoment(StoryMoment.Impact); Settle(); Assert.Equal(103, controller.Scene.Seq); Assert.Equal(2, controller.Scene.StaleHolders("import.checkpoint").Count);
            Capture(window, "impact");
            controller.ShowMoment(StoryMoment.Passing); var passed = Assert.Single(controller.Scene.Checks.Values, c => c.Passed);
            controller.Select(passed.Id); Settle(); Assert.Equal(6, controller.Scene.Trace(passed.Id).Count); Capture(window, "passing");
            var source = Find<TextBlock>(window, "SourceContext");
            Assert.True(source.IsEffectivelyVisible);
            Assert.StartsWith("Recorded, not inferred. What could not be observed is listed in Full detail.", source.Text, StringComparison.Ordinal);
            Assert.DoesNotContain("The package declares its source and limits.", source.Text, StringComparison.Ordinal);
            // Essential keeps one caveat line; the unconfirmed exports are reported at Full detail.
            Assert.DoesNotContain("\nSome exports remain unconfirmed.", source.Text, StringComparison.Ordinal);
            Assert.StartsWith("Explanation:", Avalonia.Automation.AutomationProperties.GetHelpText(Find<TextBlock>(window, "RuleMeaning")), StringComparison.Ordinal);
            Assert.Equal("A recorded approval changed one rule. Here is who still holds the old one, and what they made.", Find<TextBlock>(window, "RuleMeaning").Text);
            Find<Button>(window, "FullDetail").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            Assert.Contains("\nSome exports remain unconfirmed.", source.Text, StringComparison.Ordinal);
            Assert.Contains("Declared recording context:", source.Text, StringComparison.Ordinal);
            Assert.Contains("The package declares its source and limits.", source.Text, StringComparison.Ordinal);
            Assert.StartsWith("Explanation:", ToolTip.GetTip(Find<TextBlock>(window, "RuleMeaning")) as string, StringComparison.Ordinal);
            var limits = Find<Expander>(window, "RecordedSourceContext");
            Assert.True(limits.IsEffectivelyVisible);
            limits.IsExpanded = true; Settle();
            Assert.Contains(limits.GetLogicalDescendants().OfType<TextBlock>(), t => t.IsEffectivelyVisible &&
                t.Text?.Contains("approved the exact proposed correction by reference", StringComparison.Ordinal) is true);
            controller.Seek(101); Assert.Empty(controller.Scene.Words); Assert.False(controller.CanCompose);
            Assert.Equal(22, controller.Document.Records.Count); Assert.Equal(2, controller.Document.At(132).Checks.Count);
            controller.Seek(132);
            controller.SetView(ReplayView.Timeline);
            var exporter = Assert.Single(controller.Scene.Artifacts.Values, artifact => artifact.Path.EndsWith("SummaryExport.cs", StringComparison.Ordinal));
            Find<Button>(window, "EssentialDetail").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            limits.IsExpanded = false;
            Find<CheckBox>(window, "ReducedMotion").IsChecked = true;
            Settle();
            var rail = Find<Border>(window, "InspectorPanel");
            Assert.True(rail.IsVisible);
            Find<Button>(window, "ToggleInspectorRail").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            Assert.False(rail.IsVisible);
            var canvas = Find<TimelineCanvas>(window, "TimelineCanvas");
            var mark = canvas.PositionOf(exporter.Id)!.Value;
            canvas.BringIntoView(new Rect(mark, new Size(1, 1))); Settle();
            var point = canvas.TranslatePoint(mark, window)!.Value;
            window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
            window.MouseUp(point, MouseButton.Left, RawInputModifiers.None); Settle();
            Assert.Equal(exporter.Id, controller.Selection);
            Assert.True(rail.IsVisible);
            var preview = Find<TextBox>(window, "RecordedArtifactSource");
            Assert.True(preview.IsReadOnly);
            var expected = File.ReadAllText(Path.Combine(Path.GetDirectoryName(PublicManifest)!, "source-evidence", "summary-export.cs.txt"));
            Assert.Equal(expected, preview.Text);
            Capture(window, "selected-exporter");
            controller.Seek(0); Settle();
            Assert.DoesNotContain(window.GetLogicalDescendants().OfType<TextBox>(), box => box.Name == "RecordedArtifactSource");
        }
        finally { window.Close(); await window.ConnectionShutdown; await replay.DisposeAsync(); } Absent(pid);
    }

    [AvaloniaFact]
    public async Task ArrowKeysTraverseActualSequencesWithoutInventingGapEvents()
    {
        var package = await RecordedReplayPackage.LoadAsync(PublicManifest, Ct);
        var controller = new ReplayController(ReplayDocument.FromPackage(package.Records.ToArray(), package.Context, package.Records));
        controller.Seek(1); var window = App.CreateWindow(controller); window.Show(); Settle();
        try
        {
            Assert.True(Find<Button>(window, "WaitingMoment").Focus());
            Assert.False(Find<TextBox>(window, "ComposerInput").IsKeyboardFocusWithin);
            window.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.None, null); Settle();
            Assert.Equal(18, controller.Scene.Seq);
            window.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.None, null); Settle(); Assert.Equal(22, controller.Scene.Seq);
            window.KeyPress(Key.Left, RawInputModifiers.None, PhysicalKey.None, null); Settle(); Assert.Equal(18, controller.Scene.Seq);
            Assert.False(controller.CanCompose); Assert.False(controller.IsConnected); Assert.True(controller.IsReplay);
            Assert.Equal(22, controller.Document.Records.Count); Assert.Equal(132, controller.Document.LastSequence);
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    private static void Settle() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
    private static string Serialize(IReadOnlyList<RecordedEvent> records) => JsonSerializer.Serialize(records, SceneEventJson.Options);
    private static void Absent(int pid) => Assert.Throws<ArgumentException>(() => { using var process = Process.GetProcessById(pid); });
    private static T Find<T>(Window window, string name) where T : Control => Assert.Single(window.GetLogicalDescendants().OfType<T>(), c => c.Name == name);
    private static void Capture(Window window, string state)
    {
        Settle(); using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame);
        var directory = Path.Combine(AppContext.BaseDirectory, "Rendered"); Directory.CreateDirectory(directory);
        frame.Save(Path.Combine(directory, "recorded-replay-ACTUAL-SOURCE-CONTROLLED-HEADLESS-" + state + ".png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }

    private sealed class PackageCase : IDisposable
    {
        private readonly LiveWorkspaceTests.Paths paths = new(shortPath: true);
        internal string Root => paths.Root;
        internal string ManifestPath => Path.Combine(Root, "manifest.json");
        internal string EventsPath => Path.Combine(Root, "events.json");
        internal string ReplayRoot => Path.Combine(Root, "replays");
        internal JsonObject Manifest { get; }
        internal JsonArray Events { get; }
        internal ReplayOptions Options => new("") { RecordingManifestPath = ManifestPath, ReplayRoot = ReplayRoot };
        internal PackageCase()
        {
            var source = Path.GetDirectoryName(PublicManifest)!;
            foreach (var file in new[] { "manifest.json", "events.json", "README.md", "source-evidence/importer-r1.cs.txt", "source-evidence/importer-r2.cs.txt", "source-evidence/summary-export.cs.txt" })
            { var target = Path.Combine(Root, file); Directory.CreateDirectory(Path.GetDirectoryName(target)!); File.Copy(Path.Combine(source, file), target); }
            Manifest = JsonNode.Parse(File.ReadAllText(ManifestPath))!.AsObject(); Events = JsonNode.Parse(File.ReadAllText(EventsPath))!.AsArray();
        }
        internal void WriteManifest() => File.WriteAllText(ManifestPath, Manifest.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        internal void UpdateEventsHash() { Manifest["eventsSha256"] = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(EventsPath))); WriteManifest(); }
        internal void WriteEvents() { File.WriteAllText(EventsPath, Events.ToJsonString(new JsonSerializerOptions { WriteIndented = true })); UpdateEventsHash(); }
        public void Dispose() => paths.Dispose();
    }
}
