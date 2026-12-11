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
/// W4, memory said in the chat and kept on the person's approval, in a live selected workspace. The store, the host, the
/// bridge, the launcher and the window are the product's own. The Claude Code process is <see cref="ControlledOwnedClaudeChild"/>:
/// no model runs. It proposes only what the test tells it to, so this shows what the product does with a proposal, not that
/// a model would make one.
/// </summary>
public sealed class ChatMemoryTests(ITestOutputHelper output)
{
    private const string Key = "testing.style";
    private const string Brief = "Write the importer.";
    private const string LaterBrief = "Write the exporter.";
    private const string Said = "I like DRY, KISS and SRP, with unit tests for each part and an integration test for the whole.";

    // The product's words, copied from its source. A wording change must fail a test here.
    private const string MemoryPolicy = "When the person states a rule (a decision about how the project is built, such as its language, a library or its database, is a rule), " +
        "a preference or a way of working, propose it with propose_revision " +
        "under a new key, with its kind (rule, preference or practice), the person's own words as the text and no evidence. " +
        "When the person says it is for this task only, also give scope task. " +
        "It is kept only when the person approves it in Constellate.";

    [AvaloniaFact]
    public async Task APracticeSaidInTheChatWaitsIsKeptWordForWordOnApprovalAndALaterSessionReceivesItAsAPractice()
    {
        await using var memory = await Memory.OpenAsync(output);
        var (window, controller) = (memory.Window, memory.Controller);

        // The owner starts a session from the form, not as "Review shared rules only".
        var first = await memory.StartSessionAsync(Brief);
        var launch = memory.Launches().Single();
        Assert.Equal(new[]
        {
            "Read", "Write", "Edit", "Bash(npm test:*)", "Bash(node --test:*)", "Bash(dotnet test:*)", "Bash(pytest:*)", "Bash(python -m pytest:*)",
            "Bash(python3 -m pytest:*)", "Bash(python -m unittest:*)", "Bash(python3 -m unittest:*)",
            "mcp__constellate__list_decisions", "mcp__constellate__read_evidence", "mcp__constellate__propose_revision", "mcp__constellate__read_decision"
        }, launch.SkipWhile(arg => arg != "--allowedTools").Skip(1).TakeWhile(arg => !arg.StartsWith("--", StringComparison.Ordinal)));
        // Bash is offered for the project's tests only (8 December): never as a bare rule, which would allow every command.
        Assert.Equal("Read,Write,Edit,Bash", launch[Array.IndexOf(launch, "--tools") + 1]);
        Assert.DoesNotContain("Bash", launch);
        Assert.DoesNotContain("--disallowedTools", launch);
        Assert.Contains(MemoryPolicy + " Finish with a concise report. Only the human can approve a rule.",
            launch[Array.IndexOf(launch, "--append-system-prompt") + 1], StringComparison.Ordinal);
        Assert.Equal(new[] { "list_decisions", "propose_revision", "read_decision", "read_evidence" },
            memory.Journal("tools").Single().GetProperty("names").EnumerateArray().Select(name => name.GetString()));

        // The person says how they work, in the chat. The session proposes it as a practice, then tries to approve it.
        await memory.SendAsync(first, Said);
        var calls = memory.Journal("call");
        Assert.Equal(new[] { "propose_revision", "approve_revision" }, calls.Select(call => call.GetProperty("name").GetString()));
        Assert.False(calls[0].GetProperty("error").GetBoolean());
        using (var proposed = JsonDocument.Parse(calls[0].GetProperty("content").GetString()!))
        {
            var revision = proposed.RootElement;
            Assert.Equal((Said, "proposed", false, "practice"), (revision.GetProperty("Text").GetString(), revision.GetProperty("State").GetString(),
                revision.GetProperty("IsHead").GetBoolean(), revision.GetProperty("Kind").GetString()));
        }
        // There is no tool that approves.
        Assert.True(calls[1].GetProperty("error").GetBoolean());
        Assert.Contains("not_found", calls[1].GetProperty("content").GetString(), StringComparison.Ordinal);

        // The proposal waits: nothing is kept for the key, and the proposal is marked as a practice.
        var pending = Assert.Single(controller.Scene.PendingProposals, rule => rule.Key == Key);
        Assert.False(controller.Scene.Heads.ContainsKey(Key));
        Assert.Equal((Said, "practice", first.Id), (pending.Text, pending.Kind, pending.Proposer));
        Assert.Equal("practice", controller.Scene.KindOf(Key));
        Assert.DoesNotContain(controller.Document.Records, record => record.Event.Kind == SceneKind.InputAnswered);

        // Memory lists each item with its kind. The practice holds nothing yet.
        controller.SetView(ReplayView.Memory);
        Settle();
        Assert.Equal("Rule", memory.Kind("rule"));
        Assert.Equal("Practice", memory.Kind(Key));
        Assert.Contains("Not kept · awaiting your approval", memory.Texts(memory.Row(Key)));
        Assert.Contains("1 pending proposal awaiting review", memory.Texts(memory.Row(Key)));
        // The attention banner names it as a practice that waits on the person.
        Assert.Contains("◇  Waiting on your explicit answer · Practice · " + Key, memory.Texts(Find<Border>(window, "PendingInputBanner")));

        // Selecting it shows the proposal as a practice in the Inspector, and the composer names it.
        Click(memory.Row(Key));
        Assert.Equal(pending.Id, controller.LedgerSelection);
        var inspector = memory.Texts(window);
        Assert.Contains("◇  PRACTICE · " + Key, inspector);
        Assert.Equal("Practice proposal · kept only when you approve it", Named(window, "RuleBasisCaption"));
        Assert.Contains("Proposed by Session · Coding 1. Nothing is kept for this key until you approve it.", inspector);
        Assert.Contains("Only your explicit approval in an eligible live workspace can save the exact sentence as a practice.", inspector);
        Assert.Contains("COMPOSER · PRACTICE APPROVAL", inspector);
        Assert.Contains("Approve the proposal in your own words. Your exact sentence becomes the practice.", inspector);
        var send = Find<Button>(window, "SendButton");
        Assert.Equal("Approve practice", send.Content);
        var input = Find<TextBox>(window, "ComposerInput");
        Assert.True(input.IsEffectivelyEnabled && !input.IsReadOnly);

        // The owner approves it in the composer. The sentence is kept word for word, as a practice.
        input.Text = Said;
        Settle();
        Click(send);
        await window.ActionCompletion.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
        await memory.UntilAsync(() => controller.Scene.Heads.ContainsKey(Key), "the practice was kept");
        var kept = controller.Scene.Rules[controller.Scene.Heads[Key]];
        Assert.Equal((pending.Id, Said, "user-stated", "approved", "practice"), (kept.Id, kept.Text, kept.Basis, kept.State, kept.Kind));
        Assert.Equal("Practice · approved by you · proposed by Coding 1", MemoryProjection.Basis(kept));
        Assert.Empty(controller.Scene.PendingProposals);
        Settle();
        Assert.Contains("Practice · approved by you · proposed by Coding 1", memory.Texts(memory.Row(Key)));
        Assert.Equal("Practice", memory.Kind(Key));

        // The first session ends. A later session, for another task, receives the practice marked as one.
        await memory.EndAsync(first);
        memory.Control(ControlledOwnedClaudeChild.InitialKeyFile, Key);
        var later = await memory.StartSessionAsync(LaterBrief);
        var delivery = Assert.Single(controller.Scene.Deliveries, item => item.Session == later.Id);
        Assert.Equal((kept.Id, "tool returned"), (delivery.Revision, delivery.Basis));
        var lookup = memory.Journal("lookup").Last();
        Assert.Equal(Key, lookup.GetProperty("key").GetString());
        using (var packet = JsonDocument.Parse(lookup.GetProperty("content").GetString()!))
        {
            var given = Assert.Single(packet.RootElement.GetProperty("Includes").EnumerateArray());
            Assert.Equal((kept.Id, Said, "practice"), (given.GetProperty("Id").GetString(), given.GetProperty("Text").GetString(), given.GetProperty("Kind").GetString()));
        }

        // The delivery names what was given.
        controller.SetView(ReplayView.Timeline);
        controller.Select(delivery.Packet, InspectorTab.Inspector);
        Settle();
        Assert.Contains("Practice · " + Key, memory.Texts(window));
        // The existing rule is still a rule.
        Assert.Equal("rule", controller.Scene.Rules[controller.Scene.Heads["rule"]].Kind);

        // After the app is closed and opened again, the ledger still holds the practice, read back as a practice.
        await memory.ReopenAsync();
        controller = memory.Controller;
        var reopened = controller.Scene.Rules[controller.Scene.Heads[Key]];
        Assert.Equal((kept.Id, Said, "user-stated", "practice"), (reopened.Id, reopened.Text, reopened.Basis, reopened.Kind));
        Assert.Equal("rule", controller.Scene.Rules[controller.Scene.Heads["rule"]].Kind);
        controller.SetView(ReplayView.Memory);
        Settle();
        Assert.Equal("Practice", memory.Kind(Key));
        Assert.Equal("Rule", memory.Kind("rule"));
    }

    /// <summary>Three sessions started from the form, each recorded with the role Coding, are told apart by the order of their
    /// recorded starts, in the window that ran them and after the app is closed and opened again.</summary>
    [AvaloniaFact]
    public async Task SessionsStartedFromTheFormAreNumberedInStartOrderAndKeepTheirNumbersWhenTheWorkspaceIsReopened()
    {
        await using var memory = await Memory.OpenAsync(output);
        var started = new List<SessionNode>();
        foreach (var brief in new[] { "Write the importer.", "Write the exporter.", "Write the page." })
        {
            var session = await memory.StartSessionAsync(brief);
            started.Add(session);
            await memory.EndAsync(session);
        }
        string?[] Names() => started.Select(session => memory.Controller.Scene.Sessions[session.Id].Name).ToArray();
        Assert.Equal(new[] { "Coding 1", "Coding 2", "Coding 3" }, Names());
        Assert.All(started, session => Assert.Equal("Coding", memory.Controller.Scene.Sessions[session.Id].Role));
        memory.Controller.Select(started[1].Id, InspectorTab.Inspector);
        Settle();
        Assert.Contains("Coding 2", memory.Texts(memory.Window));

        await memory.ReopenAsync();
        Assert.Equal(new[] { "Coding 1", "Coding 2", "Coding 3" }, Names());
        // In the reopened window too, the Timeline's lanes carry the numbers.
        var lanes = TimelineProjection.Create(memory.Controller.Document, memory.Controller.Scene, false, null, memory.Controller.ToolCalls).Lanes;
        Assert.Equal(new[] { "Coding 1", "Coding 2", "Coding 3" },
            started.Select(session => Assert.Single(lanes, lane => lane.SessionId == session.Id).Role));
    }

    [Fact]
    public void OnlyAFormSessionProposalOnAKeyWithoutAHeadBypassesTheEvidenceGate()
    {
        // The recorded checkpoint story, with a session the owner started from the form. That session proposes a correction
        // of import.checkpoint, which has a head, and a practice under a new key.
        var story = ReplayTests.Story().Events.ToList();
        var at = story[^1].At.AddMinutes(1);
        var workspace = story[0].Workspace;
        var seq = story[^1].Seq;
        SceneEvent Next(string? session, HarnessId harness, SceneKind kind, object payload, string? source = null)
        {
            seq++;
            return new(seq, source ?? "chat-scope:" + seq, at, workspace, session, harness, kind,
                session is null ? Observed.Observed : Observed.Inferred, JsonSerializer.SerializeToElement(payload));
        }
        story.Add(Next(null, HarnessId.None, SceneKind.TaskCreated, new { Task = new { id = "task:form", goal = Brief } },
            TaskCreationEvent.Identity(workspace, "task:form")));
        story.Add(Next("form-session", HarnessId.ClaudeCode, SceneKind.SessionStarted, new { role = "Coding", Task = new { id = "task:form" } }));
        story.Add(Next("form-session", HarnessId.ClaudeCode, SceneKind.InputNeeded, new
        {
            Decision = new { key = "import.checkpoint" }, Revision = new { id = "correction", text = "Another sentence.", state = "proposed" },
            PROPOSED_BY = "form-session", SUPPORTED_BY = "r2-17-before"
        }));
        story.Add(Next("form-session", HarnessId.ClaudeCode, SceneKind.InputNeeded, new
        {
            Decision = new { key = Key, kind = "practice" }, Revision = new { id = "practice", text = Said, state = "proposed" },
            PROPOSED_BY = "form-session"
        }));
        var scene = ReplayDocument.FromRecordedEvents(story.Select(item => new RecordedEvent(item,
            new("receipt:" + item.SourceId, item.Workspace, item.SourceId, item.Seq),
            new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false)))).At(seq);
        Assert.Equal(Brief, scene.TaskBriefs["task:form"]);

        Assert.True(scene.Heads.ContainsKey("import.checkpoint"));
        Assert.False(scene.ProposedInChat(scene.Rules["correction"]));
        Assert.True(scene.ProposedInChat(scene.Rules["practice"]));
    }

    private sealed class Memory : IAsyncDisposable
    {
        private readonly ITestOutputHelper output;
        private readonly LiveWorkspaceTests.Paths paths;
        private readonly string control;
        private readonly LiveWorkspaceOptions options;

        private Memory(ITestOutputHelper output, LiveWorkspaceTests.Paths paths, string control, LiveWorkspaceOptions options,
            LiveWorkspaceSession owner, MainWindow window)
        {
            this.output = output; this.paths = paths; this.control = control; this.options = options; Owner = owner; Window = window;
        }

        internal LiveWorkspaceSession Owner { get; private set; }
        internal MainWindow Window { get; private set; }
        internal ReplayController Controller => Owner.Controller;

        internal static async Task<Memory> OpenAsync(ITestOutputHelper output)
        {
            var ct = TestContext.Current.CancellationToken;
            var paths = new LiveWorkspaceTests.Paths(shortPath: true);
            LiveWorkspaceSession? owner = null;
            try
            {
                var repository = Path.Combine(paths.Root, "repository");
                await SelectedWorkspaceTests.InitializeAsync(repository);
                await SelectedWorkspaceTests.WriteMindAsync(repository, "Save each row and its checkpoint together.");
                await SelectedWorkspaceTests.GitAsync(repository, "add", ".mind");
                await SelectedWorkspaceTests.GitAsync(repository, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid",
                    "commit", "--quiet", "-m", "Controlled chat memory source");
                var options = paths.Options with
                {
                    WorkspacePath = repository, Harness = HarnessId.ClaudeCode, ClaudeExecutablePath = ControlledOwnedClaudeChild.Executable
                };
                Assert.True(File.Exists(options.ClaudeExecutablePath), "The controlled Claude Code child is this test project's own host.");
                var control = Path.Combine(paths.Root, ControlledOwnedClaudeChild.ControlFolder);
                Directory.CreateDirectory(control);
                await File.WriteAllTextAsync(Path.Combine(control, ControlledOwnedClaudeChild.InitialKeyFile), "rule", ct);
                // In its second turn, the one that carries the person's sentence, the controlled child proposes that sentence as
                // a practice for a new key, and then calls a tool that would approve it.
                await File.WriteAllTextAsync(Path.Combine(control, ControlledOwnedClaudeChild.CallsFile(2)), JsonSerializer.Serialize(new object[]
                {
                    new { name = "propose_revision", arguments = new { key = Key, text = Said, evidence = Array.Empty<object>(), kind = "practice" } },
                    new { name = "approve_revision", arguments = new { candidate = "any" } }
                }), new UTF8Encoding(false), ct);
                MainWindow window;
                (owner, window) = await OpenWorkspaceAsync(options);
                return new(output, paths, control, options, owner, window);
            }
            catch
            {
                if (owner is not null) await owner.DisposeAsync();
                paths.Dispose();
                throw;
            }
        }

        private static async Task<(LiveWorkspaceSession Owner, MainWindow Window)> OpenWorkspaceAsync(LiveWorkspaceOptions options)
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

        /// <summary>The app is closed and opened again on the same workspace and the same private run root.</summary>
        internal async Task ReopenAsync()
        {
            Window.Close();
            await Window.ConnectionShutdown;
            await Owner.DisposeAsync();
            (Owner, Window) = await OpenWorkspaceAsync(options);
            await Owner.RefreshAsync(TestContext.Current.CancellationToken);
            Settle();
        }

        /// <summary>The owner starts a session from the window's own form, with file tools, and its first turn finishes.</summary>
        internal async Task<SessionNode> StartSessionAsync(string brief)
        {
            var sessions = Controller.Scene.Sessions.Count;
            Click(Window, "StartOwnedSession");
            var form = Assert.Single(Window.OwnedWindows, dialog => dialog.Name == "OwnedSessionForm");
            // Each session here is a new task, as every session from the form was before a task could be continued.
            Find<RadioButton>(form, "OwnedSessionNewTask").IsChecked = true;
            Find<TextBox>(form, "OwnedSessionBriefInput").Text = brief;
            Assert.NotEqual(true, Find<CheckBox>(form, "OwnedSessionRuleReadOnly").IsChecked);
            Settle();
            Click(form, "ConfirmOwnedSession");
            await UntilAsync(() => Controller.Scene.Sessions.Count == sessions + 1 && Newest() is { } session &&
                Controller.Scene.Deliveries.Any(delivery => delivery.Session == session.Id) && Owner.OwnedBriefControls(session).Activity.CanFollowUp &&
                Controller.Document.Records.Any(record => record.Event.Kind == SceneKind.TurnEnded && record.Event.Session == session.Id),
                "the session's first turn finished");
            return Newest()!;
        }

        private SessionNode? Newest() => Controller.Scene.Sessions.Values.MaxBy(item => item.Started);

        /// <summary>The owner writes in the session's thread and sends. Returns when the turn and its reply are recorded.</summary>
        internal async Task SendAsync(SessionNode session, string words)
        {
            Controller.SetView(ReplayView.Timeline);
            Controller.Select(session.Id, InspectorTab.Inspector);
            Settle();
            Click(Window, "OpenConversationSession");
            int Replies() => Controller.Document.Records.Count(record => record.Event.Kind == SceneKind.TurnEnded && record.Event.Session == session.Id);
            var replies = Replies();
            Find<TextBox>(Window, "OwnedFollowUpInput").Text = words;
            Settle();
            Click(Window, "SendOwnedFollowUp");
            await UntilAsync(() => Replies() == replies + 1 && Owner.OwnedBriefControls(session).Activity.CanFollowUp &&
                Controller.Scene.PendingProposals.Any(rule => rule.Key == Key), "the turn finished and its proposal was recorded");
            Controller.SetTab(InspectorTab.Inspector);
            Settle();
        }

        /// <summary>The owner ends the session from the Inspector. Returns when its end is recorded and another can start.</summary>
        internal async Task EndAsync(SessionNode session)
        {
            Controller.SetView(ReplayView.Timeline);
            Controller.Select(session.Id, InspectorTab.Inspector);
            Settle();
            Click(Window, "EndOwnedSession");
            await UntilAsync(() => Controller.Scene.Sessions[session.Id].Ended is not null && Owner.CanStartBrief, "the session ended");
        }

        internal Button Row(string key) => Window.GetLogicalDescendants().OfType<Button>()
            .Single(button => button.Name?.StartsWith("MemoryDecision", StringComparison.Ordinal) == true && Equals(button.Tag, key));

        internal string? Kind(string key) => Find<TextBlock>(Window, "MemoryDecisionKind" + Row(key).Name!["MemoryDecision".Length..]).Text;

        internal string?[] Texts(Control root) => root.GetLogicalDescendants().OfType<TextBlock>().Select(block => block.Text).ToArray();

        internal void Control(string file, string content) => File.WriteAllText(Path.Combine(control, file), content);

        internal JsonElement[] Journal(string entry)
        {
            var path = Path.Combine(control, ControlledOwnedClaudeChild.JournalFile);
            if (!File.Exists(path)) return [];
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(file, Encoding.UTF8);
            return reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(line => { using var document = JsonDocument.Parse(line); return document.RootElement.Clone(); })
                .Where(line => line.GetProperty("entry").GetString() == entry).ToArray();
        }

        internal string[][] Launches() => Journal("launch")
            .Select(entry => entry.GetProperty("args").EnumerateArray().Select(arg => arg.GetString()!).ToArray()).ToArray();

        internal async Task UntilAsync(Func<bool> reached, string what)
        {
            var ct = TestContext.Current.CancellationToken;
            for (var attempt = 0; attempt < 600; attempt++)
            {
                Settle();
                if (reached()) return;
                await Owner.RefreshAsync(ct);
                Settle();
                if (reached()) return;
                await Task.Delay(50, ct);
            }
            var journal = Path.Combine(control, ControlledOwnedClaudeChild.JournalFile);
            if (File.Exists(journal)) output.WriteLine(File.ReadAllText(journal));
            output.WriteLine(string.Join(Environment.NewLine, Controller.Document.Records.Select(record => record.Event.Kind + "/" + record.Metadata.Projection)));
            Assert.Fail("Timed out waiting until " + what + ".");
        }

        public async ValueTask DisposeAsync()
        {
            try
            {
                Window.Close();
                await Window.ConnectionShutdown;
            }
            finally
            {
                try { await Owner.DisposeAsync(); }
                finally { paths.Dispose(); }
            }
        }
    }

    private static string? Named(Window window, string name) =>
        window.GetLogicalDescendants().OfType<TextBlock>().Single(block => block.Name == name).Text;

    private static T Find<T>(Window window, string name) where T : Control =>
        window.GetLogicalDescendants().OfType<T>().Single(item => item.Name == name);

    private static void Click(Window window, string name) => Click(Find<Button>(window, name));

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
