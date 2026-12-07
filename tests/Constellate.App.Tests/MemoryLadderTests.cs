using System.Text;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// W5, the memory ladder, in two live selected workspaces that share one home store. The store, the host, the bridge, the
/// launcher and the windows are the product's own; the Claude Code process is <see cref="ControlledOwnedClaudeChild"/>, so no
/// model runs. In the first workspace a session proposes a practice and an item for its own task; the owner approves both in
/// the composer, the task item as one "for this task", and keeps the practice as personal. In the second workspace a session is
/// given that practice, and the delivery says it comes from your personal memory. Nothing personal is written to .mind/.
/// </summary>
public sealed class MemoryLadderTests(ITestOutputHelper output)
{
    private const string Practice = "testing.style";
    private const string Said = "I like DRY, KISS and SRP, with unit tests for each part and an integration test for the whole.";
    private const string TaskKey = "import.rows";
    private const string TaskSaid = "For this import, write the checkpoint after every row.";
    private const string Brief = "Write the importer.";
    private const string LaterBrief = "Write the exporter.";

    [AvaloniaFact]
    public async Task APracticeKeptAsPersonalInOneWorkspaceIsGivenToASessionInAnotherMarkedAsYours()
    {
        var ct = TestContext.Current.CancellationToken;
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        var home = Path.Combine(paths.Root, "profile", ".constellate", "home");
        var control = Path.Combine(paths.Root, ControlledOwnedClaudeChild.ControlFolder);
        Directory.CreateDirectory(control);
        var first = await RepositoryAsync(Path.Combine(paths.Root, "first"), "Save each row and its checkpoint together.");
        var second = await RepositoryAsync(Path.Combine(paths.Root, "second"), "Export the summary as one file.");
        Write(control, ControlledOwnedClaudeChild.InitialKeyFile, "rule");
        // The session proposes what the person says: in its second turn a practice, in its third an item for its own task, and
        // in its fourth it reads that task item.
        Write(control, ControlledOwnedClaudeChild.CallsFile(2), JsonSerializer.Serialize(new object[]
            { new { name = "propose_revision", arguments = new { key = Practice, text = Said, evidence = Array.Empty<object>(), kind = "practice" } } }));
        Write(control, ControlledOwnedClaudeChild.CallsFile(3), JsonSerializer.Serialize(new object[]
            { new { name = "propose_revision", arguments = new { key = TaskKey, text = TaskSaid, evidence = Array.Empty<object>(), kind = "practice", scope = "task" } } }));
        Write(control, ControlledOwnedClaudeChild.CallsFile(4), JsonSerializer.Serialize(new object[]
            { new { name = "read_decision", arguments = new { key = TaskKey } } }));
        var options = paths.Options with
        {
            Harness = HarnessId.ClaudeCode, ClaudeExecutablePath = ControlledOwnedClaudeChild.Executable, HomeRoot = home
        };
        LiveWorkspaceSession? owner = null;
        MainWindow? window = null;
        try
        {
            // The first workspace. Its personal overlay has nothing to copy yet.
            (owner, window) = await OpenAsync(options with { WorkspacePath = first });
            await owner.PersonalOverlaySync.WaitAsync(TimeSpan.FromSeconds(90), ct);
            Assert.Equal(new PersonalOverlayResult(0, 0, false), owner.PersonalOverlayLast);
            var controller = owner.Controller;
            var session = await StartSessionAsync(owner, window, Brief);

            // A practice for the workspace, approved word for word.
            await SendAsync(owner, window, session, Said, () => controller.Scene.PendingProposals.Any(rule => rule.Key == Practice));
            await ApproveAsync(owner, window, Practice, Said, "Approve practice");
            var practice = controller.Scene.Rules[controller.Scene.Heads[Practice]];
            Assert.Equal((DecisionScope.Workspace, Said), (practice.Scope, practice.Text));

            // An item for this task only. The composer says so, and so does its row in Memory.
            await SendAsync(owner, window, session, "For this task only: " + TaskSaid, () => controller.Scene.PendingProposals.Any(rule => rule.Key == TaskKey));
            var pending = Assert.Single(controller.Scene.PendingProposals, rule => rule.Key == TaskKey);
            Assert.Equal((DecisionScope.Task, session.Task), (pending.Scope, pending.Task));
            controller.SetView(ReplayView.Memory);
            Settle();
            Assert.Equal("Task · kept for “" + Brief + "” only", Scope(window, TaskKey));
            Assert.Equal("Workspace · shared through .mind/", Scope(window, Practice));
            Click(Row(window, TaskKey));
            Assert.Equal("Approve practice for this task", Find<Button>(window, "SendButton").Content);
            Assert.Contains("COMPOSER · PRACTICE APPROVAL FOR THIS TASK", Texts(window));
            // The line under the composer still says the first approval was saved; the reason it gives for this item names the task.
            Assert.Equal("Approve the proposal in your own words. Your exact sentence becomes the practice for this task.", controller.ComposerReason);
            await ApproveAsync(owner, window, TaskKey, TaskSaid, "Approve practice for this task");
            var kept = controller.Scene.Rules[controller.Scene.Heads[TaskKey]];
            Assert.Equal((DecisionScope.Task, TaskSaid), (kept.Scope, kept.Text));
            Assert.Contains(Texts(window), text => text?.StartsWith("For this task only · “" + Brief + "”", StringComparison.Ordinal) == true);

            // The session reads it: it is given marked "task", and the delivery says it is for this task.
            await SendAsync(owner, window, session, "Read the practice for this import.",
                () => controller.Scene.Deliveries.Any(delivery => delivery.Session == session.Id && delivery.Revision == kept.Id));
            var read = Journal(control, "call").Last(call => call.GetProperty("name").GetString() == "read_decision");
            Assert.False(read.GetProperty("error").GetBoolean());
            Assert.Contains("\"Scope\":\"task\"", read.GetProperty("content").GetString(), StringComparison.Ordinal);
            var taskDelivery = controller.Scene.Deliveries.Last(delivery => delivery.Revision == kept.Id);
            controller.SetView(ReplayView.Timeline);
            controller.Select(taskDelivery.Packet, InspectorTab.Inspector);
            Settle();
            Assert.Contains("Practice · " + TaskKey + " · for this task", Texts(window));

            // The owner keeps the workspace practice as personal. It is copied into this workspace too, where the workspace's
            // own item uses its key: overridden, recorded and not given.
            Assert.Equal(PersonalKeepStatus.Kept, await owner.KeepAsPersonalRuleAsync(practice.Id, Said, ct));
            Assert.Equal(new PersonalOverlayResult(1, 0, false), owner.PersonalOverlayLast);
            await UntilAsync(owner, () => controller.Scene.PersonalHeads.ContainsKey(Practice), "the personal copy is in the first workspace");
            Assert.Equal(Practice, controller.Scene.OverriddenBy(Practice, null));
            controller.SetView(ReplayView.Memory);
            Settle();
            Assert.Equal("Overridden by the workspace's " + Practice + " · not given here", Named(window, "MemoryPersonalStatus0"));
            window.Close(); await window.ConnectionShutdown; window = null;
            await owner.DisposeAsync(); owner = null;

            // The second workspace, opened with the same home store. Opening it live copies the personal practice in, with the
            // home store's revision id and words exactly.
            (owner, window) = await OpenAsync(options with { WorkspacePath = second });
            await owner.PersonalOverlaySync.WaitAsync(TimeSpan.FromSeconds(90), ct);
            Assert.Equal(new PersonalOverlayResult(1, 0, false), owner.PersonalOverlayLast);
            controller = owner.Controller;
            await UntilAsync(owner, () => controller.Scene.PersonalHeads.ContainsKey(Practice), "the personal copy is in the second workspace");
            var item = Assert.Single((await new HomeStore(home).ReadAsync(ct)).Items);
            var copy = controller.Scene.PersonalRevisions[controller.Scene.PersonalHeads[Practice]];
            Assert.Equal((item.Current!.Id, Said, DecisionKind.Practice, DecisionScope.Personal, item.Id),
                (copy.Id, copy.Text, copy.Kind, copy.Scope, copy.PersonalItem));
            Assert.False(controller.Scene.Heads.ContainsKey(Practice));

            // A session there reads the key and is given your practice, marked as yours.
            Write(control, ControlledOwnedClaudeChild.InitialKeyFile, Practice);
            var later = await StartSessionAsync(owner, window, LaterBrief);
            var delivery = Assert.Single(controller.Scene.Deliveries, given => given.Session == later.Id);
            Assert.Equal(copy.Id, delivery.Revision);
            var lookup = Journal(control, "lookup").Last();
            using (var packet = JsonDocument.Parse(lookup.GetProperty("content").GetString()!))
            {
                var given = Assert.Single(packet.RootElement.GetProperty("Includes").EnumerateArray());
                Assert.Equal((copy.Id, Said, "practice", "personal"), (given.GetProperty("Id").GetString(), given.GetProperty("Text").GetString(),
                    given.GetProperty("Kind").GetString(), given.GetProperty("Scope").GetString()));
            }
            controller.SetView(ReplayView.Timeline);
            controller.Select(delivery.Packet, InspectorTab.Inspector);
            Settle();
            Assert.Contains("Personal practice · " + Practice + " · from your personal memory", Texts(window));
            controller.Select(copy.Id, InspectorTab.Inspector);
            Settle();
            Assert.Contains("◇  PERSONAL PRACTICE · " + Practice, Texts(window));
            Assert.Equal("Given to this workspace's sessions that read " + Practice + ", unless an item kept for their task uses the key.",
                Named(window, "PersonalCopyState"));

            // Memory says where it came from and whom it was given to here.
            controller.SetView(ReplayView.Memory);
            Settle();
            Assert.Equal("Personal · from your personal memory · read-only here", Named(window, "MemoryPersonalScope0"));
            Assert.Equal("1 session given it here", Named(window, "MemoryPersonalStatus0"));
            Find<ComboBox>(window, "MemoryScopeChoice").SelectedItem = "Personal";
            Settle();
            await window.PersonalMindCompletion.WaitAsync(TimeSpan.FromSeconds(60), ct);
            Settle();
            Assert.Equal("Given in this workspace to 1 session: Coding 1.", Named(window, "PersonalRuleGivenHere"));

            // Nothing personal is written to the second workspace's .mind/, and its ledger keeps the copy as the host's act.
            var mind = Path.Combine(second, ".mind");
            Assert.DoesNotContain(Directory.GetFiles(mind, "*", SearchOption.AllDirectories), file => File.ReadAllText(file).Contains(Said, StringComparison.Ordinal));
            var overlay = Assert.Single(controller.Document.Records, record => record.Event.Kind == SceneKind.PersonalItemOverlaid);
            Assert.Equal((ProjectionDisposition.Applied, ExportStatus.NotApplicable), (overlay.Metadata.Projection, overlay.Metadata.Export));
        }
        finally
        {
            if (window is not null) { window.Close(); await window.ConnectionShutdown; }
            if (owner is not null) await owner.DisposeAsync();
        }
    }

    [Fact]
    public async Task TheHomeStoreKeepsTheKindAndWhatEachWorkspaceRecordedAboutTheSessionsGivenAnItem()
    {
        var ct = TestContext.Current.CancellationToken;
        using var paths = new LiveWorkspaceTests.Paths();
        var home = new HomeStore(Path.Combine(paths.Root, "home"));
        var at = new DateTimeOffset(2026, 12, 7, 9, 0, 0, TimeSpan.Zero);
        Assert.Equal(PersonalPromotion.Kept, await home.PromoteAsync(new("live:first", "first", Practice, "revision:1", Said, at) { Kind = DecisionKind.Practice }, ct));
        await home.RecordWorkspaceAsync("live:second", "second", Path.Combine(paths.Root, "second"), at, ct);
        var item = Assert.Single((await home.ReadAsync(ct)).Items);
        Assert.Equal((DecisionKind.Practice, Practice, HomeStore.InstanceId("live:first", Practice, "revision:1")), (item.Kind, item.Key, item.Current!.Id));
        Assert.Empty(item.Given);
        Assert.Equal("not recorded by a workspace yet", PersonalMindGraph.Given(item));

        // The second workspace reports two of its sessions were given it; an item the store does not hold is not recorded.
        var synced = await home.SyncAsync(new("live:second", "second", new Dictionary<string, long> { [item.Id] = 2, ["personal:gone"] = 5 }, at.AddHours(1)), ct);
        var given = Assert.Single(Assert.Single(synced.Items).Given);
        Assert.Equal(("live:second", "second", 2L), (given.Workspace, given.WorkspaceName, given.Sessions));
        Assert.Equal("2 in second, recorded 2026-12-07 10:00 UTC", PersonalMindGraph.Given(synced.Items[0]));
        Assert.Equal(2, (await home.ReadAsync(ct)).Workspaces.Count);
    }

    private static async Task<string> RepositoryAsync(string repository, string words)
    {
        await SelectedWorkspaceTests.InitializeAsync(repository);
        await SelectedWorkspaceTests.WriteMindAsync(repository, words);
        await SelectedWorkspaceTests.GitAsync(repository, "add", ".mind");
        await SelectedWorkspaceTests.GitAsync(repository, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid",
            "commit", "--quiet", "-m", "Controlled memory ladder source");
        return repository;
    }

    private static async Task<(LiveWorkspaceSession Owner, MainWindow Window)> OpenAsync(LiveWorkspaceOptions options)
    {
        var owner = await LiveWorkspaceSession.OpenAsync(options, action => Dispatcher.UIThread.Post(action),
            inputs => new ClaudeWorkflowTests.ControlledClaude(inputs), TestContext.Current.CancellationToken);
        try
        {
            Assert.True(owner.Status.Ready);
            var window = App.CreateLiveWindow(owner);
            window.Show();
            Settle();
            return (owner, window);
        }
        catch
        {
            await owner.DisposeAsync();
            throw;
        }
    }

    private async Task<SessionNode> StartSessionAsync(LiveWorkspaceSession owner, MainWindow window, string brief)
    {
        var controller = owner.Controller;
        var sessions = controller.Scene.Sessions.Count;
        Click(Find<Button>(window, "StartOwnedSession"));
        var form = Assert.Single(window.OwnedWindows, dialog => dialog.Name == "OwnedSessionForm");
        // Each session here is a new task, as every session from the form was before a task could be continued.
        Find<RadioButton>(form, "OwnedSessionNewTask").IsChecked = true;
        Find<TextBox>(form, "OwnedSessionBriefInput").Text = brief;
        Settle();
        Click(Find<Button>(form, "ConfirmOwnedSession"));
        SessionNode? Newest() => controller.Scene.Sessions.Values.MaxBy(item => item.Started);
        await UntilAsync(owner, () => controller.Scene.Sessions.Count == sessions + 1 && Newest() is { } session &&
            controller.Scene.Deliveries.Any(delivery => delivery.Session == session.Id) && owner.OwnedBriefControls(session).Activity.CanFollowUp &&
            controller.Document.Records.Any(record => record.Event.Kind == SceneKind.TurnEnded && record.Event.Session == session.Id),
            "the session's first turn finished");
        return Newest()!;
    }

    private async Task SendAsync(LiveWorkspaceSession owner, MainWindow window, SessionNode session, string words, Func<bool> reached)
    {
        var controller = owner.Controller;
        controller.SetView(ReplayView.Timeline);
        controller.Select(session.Id, InspectorTab.Inspector);
        Settle();
        Click(Find<Button>(window, "OpenConversationSession"));
        int Replies() => controller.Document.Records.Count(record => record.Event.Kind == SceneKind.TurnEnded && record.Event.Session == session.Id);
        var replies = Replies();
        Find<TextBox>(window, "OwnedFollowUpInput").Text = words;
        Settle();
        Click(Find<Button>(window, "SendOwnedFollowUp"));
        await UntilAsync(owner, () => Replies() == replies + 1 && owner.OwnedBriefControls(session).Activity.CanFollowUp && reached(),
            "the turn finished with what it was asked to do");
        controller.SetTab(InspectorTab.Inspector);
        Settle();
    }

    /// <summary>The owner selects the waiting proposal in Memory, writes the exact sentence in the composer and approves it.</summary>
    private async Task ApproveAsync(LiveWorkspaceSession owner, MainWindow window, string key, string words, string button)
    {
        var controller = owner.Controller;
        controller.SetView(ReplayView.Memory);
        Settle();
        Click(Row(window, key));
        var send = Find<Button>(window, "SendButton");
        Assert.Equal(button, send.Content);
        Find<TextBox>(window, "ComposerInput").Text = words;
        Settle();
        Click(send);
        await window.ActionCompletion.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
        await UntilAsync(owner, () => controller.Scene.Heads.ContainsKey(key), "the item was kept");
    }

    private async Task UntilAsync(LiveWorkspaceSession owner, Func<bool> reached, string what)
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
        output.WriteLine(string.Join(Environment.NewLine, owner.Controller.Document.Records.Select(record => record.Event.Kind + "/" + record.Metadata.Projection)));
        Assert.Fail("Timed out waiting until " + what + ".");
    }

    private static JsonElement[] Journal(string control, string entry)
    {
        var path = Path.Combine(control, ControlledOwnedClaudeChild.JournalFile);
        if (!File.Exists(path)) return [];
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(file, Encoding.UTF8);
        return reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => { using var document = JsonDocument.Parse(line); return document.RootElement.Clone(); })
            .Where(line => line.GetProperty("entry").GetString() == entry).ToArray();
    }

    private static void Write(string control, string file, string content) =>
        File.WriteAllText(Path.Combine(control, file), content, new UTF8Encoding(false));

    private static Button Row(Window window, string key) => window.GetLogicalDescendants().OfType<Button>()
        .Single(button => button.Name?.StartsWith("MemoryDecision", StringComparison.Ordinal) == true && Equals(button.Tag, key));

    private static string? Scope(Window window, string key) => Named(window, "MemoryDecisionScope" + Row(window, key).Name!["MemoryDecision".Length..]);

    private static string?[] Texts(Control root) => root.GetLogicalDescendants().OfType<TextBlock>().Select(block => block.Text).ToArray();

    private static string? Named(Window window, string name) =>
        window.GetLogicalDescendants().OfType<TextBlock>().Single(block => block.Name == name).Text;

    private static T Find<T>(Window window, string name) where T : Control =>
        window.GetLogicalDescendants().OfType<T>().Single(item => item.Name == name);

    private static void Click(Button button)
    {
        Assert.True(button.IsEffectivelyVisible && button.IsEffectivelyEnabled, button.Name + " is not available.");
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
