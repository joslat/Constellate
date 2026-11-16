using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

public sealed class RuntimeTests
{
    [Fact]
    public async Task AuthoredReplayUsesFreshRealStoresAndDisposesItsOwnedChildren()
    {
        var root = TestDirectory();
        var options = new ReplayOptions(StoryPath, ReplayRoot: root, Moment: StoryMoment.Passing);
        var first = await ReplaySession.OpenAsync(options, TestContext.Current.CancellationToken);
        var pid = first.ProcessId;
        try
        {
            Assert.True(IsRunning(pid));
            Assert.Equal(ReplayOrigin.AuthoredFixture, first.Document.Origin);
            Assert.Equal(21, first.Document.Records.Count);
            Assert.All(first.Document.Records, record =>
            {
                Assert.StartsWith("event:", record.Receipt.Id);
                Assert.Equal(Observed.Inferred, record.Event.How);
            });
            Assert.Contains(first.Document.Records, record => record.Metadata.Export == ExportStatus.Pending);
            Assert.False(Directory.Exists(Path.Combine(first.RunDirectory, ".mind")));
            await AssertStoreParity(first.Store, first.Document);
        }
        finally { Program.DisposeOwnedReplay(first); }
        Assert.False(IsRunning(pid));
        await first.DisposeAsync(); // Idempotent ownership cleanup.

        var second = await ReplaySession.OpenAsync(options, TestContext.Current.CancellationToken);
        try
        {
            Assert.NotEqual(first.DataDirectory, second.DataDirectory);
            Assert.StartsWith(Path.GetFullPath(root) + Path.DirectorySeparatorChar, second.DataDirectory);
            Assert.Equal(21, second.Document.Records.Count);
        }
        finally { await second.DisposeAsync(); }
        Assert.False(IsRunning(second.ProcessId));
    }

    [Fact]
    public async Task ActualInitialAssumptionRecordsAgreeWithStoreHeadsStaleHoldersAndPassingPath()
    {
        var path = Path.Combine(TestDirectory(), "initial-assumption.events.jsonl");
        var events = InitialAssumptionStory();
        await File.WriteAllLinesAsync(path, events.Select(SceneEventJson.Serialize), TestContext.Current.CancellationToken);
        await using var replay = await ReplaySession.OpenAsync(new(path, ReplayRoot: TestDirectory(), Moment: StoryMoment.Passing), TestContext.Current.CancellationToken);
        await AssertStoreParity(replay.Store, replay.Document);
        var scene = replay.Document.At(11);
        Assert.Empty(replay.Document.At(2).Heads);
        Assert.Equal("checkpoint-r1", replay.Document.At(3).Heads["import.checkpoint"]);
        Assert.Empty(replay.Document.At(3).PendingProposals);
        Assert.Equal("checkpoint-r1", scene.Rules["checkpoint-r2"].Supersedes);
        Assert.Equal("chat-1", scene.Rules["checkpoint-r2"].Proposer);
        Assert.Equal("chat-1", Assert.Single(scene.StaleHolders("import.checkpoint")).Id);
        Assert.Equal("turn-10-47", scene.Trace("r2-17-before")[^1]);
    }

    [Fact]
    public async Task ImportFailureAfterChildStartupDisposesOnlyItsOwnedProcess()
    {
        var path = Path.Combine(TestDirectory(), "invalid-domain.events.jsonl");
        var story = ReplayTests.Story().Events;
        // Structurally valid, but its producing session was never created: failure occurs in real persistence.
        await File.WriteAllLinesAsync(path, new[] { story[0], story[4] with { Seq = 2 } }.Select(SceneEventJson.Serialize), TestContext.Current.CancellationToken);
        var root = TestDirectory();
        var error = await Assert.ThrowsAsync<MindStoreException>(() => ReplaySession.OpenAsync(new(path, ReplayRoot: root), TestContext.Current.CancellationToken));
        var pid = Assert.IsType<int>(error.Data["ReplayProcessId"]);
        Assert.False(IsRunning(pid));
        Assert.StartsWith(Path.GetFullPath(root), Assert.IsType<string>(error.Data["ReplayDataDirectory"]));
    }

    [Fact]
    public async Task CancellationBeforeStartupCreatesNoRunDirectory()
    {
        var root = Path.Combine(TestDirectory(), "cancelled");
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ReplaySession.OpenAsync(new(StoryPath, ReplayRoot: root), cancellation.Token));
        Assert.False(Directory.Exists(root));
    }

    [Fact]
    public async Task VerifyCommandRunsInAFreshProcessWithoutInitializingAvaloniaAndStopsRelate()
    {
        var result = await RunCommand(["--verify-replay", "--events", StoryPath, "--relate-binary", ReplayBinary.Resolve(null), "--replay-root", TestDirectory()]);
        Assert.Equal(0, result.ExitCode);
        Assert.True(string.IsNullOrWhiteSpace(result.Error), result.Error);
        using var json = JsonDocument.Parse(result.Output);
        var report = json.RootElement;
        Assert.Equal(21, report.GetProperty("EventCount").GetInt32());
        Assert.False(report.GetProperty("UiInitialized").GetBoolean());
        Assert.Equal("Authored design preview", report.GetProperty("Origin").GetString());
        Assert.Equal("chat-1", report.GetProperty("StaleHolders")[0].GetProperty("Session").GetString());
        Assert.Equal(24, report.GetProperty("Evidence").GetProperty("Check").GetProperty("RowCount").GetInt32());
        Assert.Equal("The importer must save each row and its checkpoint together.", report.GetProperty("Provenance")[0].GetProperty("Words").GetString());
        Assert.True(Directory.Exists(report.GetProperty("DataPath").GetString()));
        Assert.False(IsRunning(report.GetProperty("ProcessId").GetInt32()));
    }

    [Fact]
    public async Task VerifyCommandRejectsInvalidInputWithANonzeroExit()
    {
        var result = await RunCommand(["--verify-replay", "--moment", "99"]);
        Assert.Equal(1, result.ExitCode);
        Assert.Empty(result.Output);
        Assert.Contains("--moment requires Waiting, Impact or Passing", result.Error);
    }

    [AvaloniaFact]
    public async Task HeadlessWindowUsesCanonicalImportedRecordsAndDisposesAfterClosing()
    {
        var replay = await ReplaySession.OpenAsync(new(StoryPath, ReplayRoot: TestDirectory(), Moment: StoryMoment.Passing), TestContext.Current.CancellationToken);
        var window = App.CreateWindow(replay.Controller);
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            using var frame = window.CaptureRenderedFrame();
            Assert.NotNull(frame);
            var folder = Path.Combine(AppContext.BaseDirectory, "Rendered");
            Directory.CreateDirectory(folder);
            frame.Save(Path.Combine(folder, "runtime-passing.png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
            Assert.Contains(window.GetLogicalDescendants().OfType<TextBlock>(), text => text.Text == "WORKSPACE NOW · AUTHORED DESIGN PREVIEW");
            Assert.False(window.GetLogicalDescendants().OfType<TextBox>().Single(input => input.Name == "ComposerInput").IsEnabled);
            await AssertStoreParity(replay.Store, replay.Document);
        }
        finally { window.Close(); await replay.DisposeAsync(); }
        Assert.False(IsRunning(replay.ProcessId));
    }

    private static async Task AssertStoreParity(IMindStore store, ReplayDocument document)
    {
        var scene = document.At(document.Events[^1].Seq);
        var heads = await store.ListDecisionsAsync(null, CancellationToken.None);
        Assert.Equal(heads.Select(item => (item.Key, item.Head.Id)).OrderBy(item => item.Key), scene.Heads.Select(item => (item.Key, item.Value)).OrderBy(item => item.Key));
        var stale = await store.FindStaleAsync("import.checkpoint", CancellationToken.None);
        Assert.Equal(stale.Select(item => item.Session).Distinct().Order(), scene.StaleHolders("import.checkpoint").Select(item => item.Id).Order());
        var provenance = Assert.Single(await store.TraceAsync("r2-17-before", CancellationToken.None));
        var path = scene.Trace("r2-17-before");
        Assert.Equal(["r2-17-before", provenance.Artifact, provenance.Session, provenance.Packet, provenance.Revision, scene.Rules[provenance.Revision].WordsId!], path);
        Assert.Equal(provenance.Words, scene.Words[path[^1]].Text);
        var evidence = await store.ReadEvidenceAsync("r2-17-before", CancellationToken.None);
        Assert.Equal(evidence.Check.RowCount, scene.Checks["r2-17-before"].Rows);
        Assert.Equal(evidence.Artifact.Id, scene.Checks["r2-17-before"].Artifact);
    }

    private static SceneEvent[] InitialAssumptionStory()
    {
        var story = ReplayTests.Story().Events;
        var metadata = JsonNode.Parse(story[0].Payload.GetRawText())!.AsObject();
        metadata.Remove("Decision"); metadata.Remove("Revision");
        var at = story[2].At;
        var initial = story[1] with { Seq = 3, At = at, Session = "chat-1", Kind = SceneKind.InputNeeded,
            Payload = JsonSerializer.SerializeToElement(new
            {
                Decision = new { key = "import.checkpoint" },
                Revision = new { id = "checkpoint-r1", text = "Save the cursor, then write the row.", basis = "agent-inferred", state = "proposed", at },
                PROPOSED_BY = "chat-1", SUPPORTED_BY = Array.Empty<string>()
            }) };
        var approval = JsonNode.Parse(story[14].Payload.GetRawText())!.AsObject();
        approval["Candidate"] = new JsonObject { ["id"] = "checkpoint-r1" };
        approval.Remove("SUPERSEDES"); approval.Remove("PROPOSED_BY"); approval.Remove("SUPPORTED_BY");
        return
        [
            story[0] with { Payload = JsonSerializer.SerializeToElement(metadata) }, story[2] with { Seq = 2 }, initial,
            story[3] with { Seq = 4 }, story[4] with { Seq = 5 }, story[10] with { Seq = 6 },
            story[14] with { Seq = 7, Session = "chat-1", Payload = JsonSerializer.SerializeToElement(approval) },
            story[17] with { Seq = 8 }, story[18] with { Seq = 9 }, story[19] with { Seq = 10 }, story[20] with { Seq = 11 }
        ];
    }

    private static string StoryPath => Path.Combine(AppContext.BaseDirectory, "Story", "checkpoint-story.events.jsonl");
    private static string TestDirectory()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "ReplayRuns", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }
    private static bool IsRunning(int pid)
    {
        try { using var process = Process.GetProcessById(pid); return !process.HasExited; }
        catch (ArgumentException) { return false; }
    }
    private static async Task<(int ExitCode, string Output, string Error)> RunCommand(string[] args)
    {
        var start = new ProcessStartInfo("dotnet") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        start.ArgumentList.Add(typeof(Program).Assembly.Location);
        foreach (var argument in args) start.ArgumentList.Add(argument);
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        try { await process.WaitForExitAsync(timeout.Token); }
        catch { if (!process.HasExited) process.Kill(entireProcessTree: true); throw; }
        return (process.ExitCode, await output, await error);
    }
}
