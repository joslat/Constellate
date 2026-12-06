using System.Diagnostics;
using System.Text;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Constellate.Mind.Host;
using Constellate.Store.Relate;
using System.Text.Json;
using Neo4j.Driver;
using Xunit;

namespace Constellate.App.Tests;

public sealed partial class SelectedWorkspaceTests(ITestOutputHelper output)
{
    [AvaloniaFact]
    public async Task ActualAppOwnerApprovesAnObservedFileEditWithExactHumanWordsAndSameSourcePublication()
    {
        var stage = "fixture";
        void Stage(string value) { stage = value; output.WriteLine("Controlled owner stage=" + value); }
        using var paths = new LiveWorkspaceTests.Paths();
        var ct = TestContext.Current.CancellationToken;
        var repo = Path.Combine(paths.Root, "repository"); await InitializeAsync(repo);
        const string originalWords = "Original imported A.";
        const string editedWords = "Observed file B awaits a human sentence.";
        const string exactWords = "  My actual café sentence C.\r\n雪 🧭 e\u0301  ";
        await WriteCheckpointMindAsync(repo, originalWords); await GitAsync(repo, "add", ".mind");
        await GitAsync(repo, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "commit", "--quiet", "-m", "Controlled App owner source");
        var options = paths.Options with { WorkspacePath = repo };
        var allowanceCalls = 0;
        Task<Constellate.Budget.BudgetReading> NoAccountRead(string _, CancellationToken cancellation)
        {
            cancellation.ThrowIfCancellationRequested(); allowanceCalls++;
            return Task.FromResult(new Constellate.Budget.BudgetReading(DateTimeOffset.UtcNow, [], "Controlled unavailable", Available: false));
        }
        LiveWorkspaceTests.ControlledCoding? initialCoding = null;
        await using var initial = await LiveWorkspaceSession.OpenAsync(options, action => Dispatcher.UIThread.Post(action), inputs => initialCoding = new(inputs), ct,
            allowanceReader: NoAccountRead);
        Stage("initial-ready");
        Assert.True(initial.Status.Ready); Assert.Equal("r1", initial.Controller.Scene.Heads[CheckpointRule]);
        Assert.Equal(originalWords, initial.Controller.Scene.Rules["r1"].Text);
        var origin = Assert.Single(initial.Controller.Scene.Rules["r1"].ImportedOrigins!);
        var initialClose = initial.DisposeAsync().AsTask(); await initialClose;
        Assert.Same(initialClose, initial.DisposeAsync().AsTask());
        Assert.True(initial.Status.CloseConfirmed(disposalReturned: true));
        Assert.Throws<ArgumentException>(() => Process.GetProcessById(initial.ProcessId));
        Assert.Equal(4, initialCoding!.EndAcknowledged); Assert.Equal(1, initialCoding.Closes);
        Assert.Equal(new[] { "create", "record", "prepare" }, initialCoding.Calls);
        Stage("initial-closed");

        // Controlled external edit while the actual owner is closed; reopening performs observation only.
        var notePath = Path.Combine(repo, ".mind", "Revision", "revision.md");
        var originalNote = await File.ReadAllTextAsync(notePath, ct);
        await File.WriteAllTextAsync(notePath, originalNote.Replace(originalWords, editedWords, StringComparison.Ordinal), new UTF8Encoding(false), ct);
        LiveWorkspaceTests.ControlledCoding? coding = null;
        var owner = await LiveWorkspaceSession.OpenAsync(options, action => Dispatcher.UIThread.Post(action), inputs => coding = new(inputs), ct,
            allowanceReader: NoAccountRead);
        try
        {
            AssertCanonicalPrefix(WithCloseReceipts(initial, initialCoding!), owner);
            AssertFreshContexts(initial, initialCoding!, owner, coding!);
            Stage("unchanged-pending-reopen");
            (owner, coding) = await ReopenPendingOwnerAsync(owner, coding!, options, NoAccountRead, message => output.WriteLine(message), ct);
        }
        catch { await owner.DisposeAsync(); throw; }
        MainWindow? window = null;
        FileCandidateNode file; RecordedEvent[] prefix;
        string resultId; string interactionId; RecordedEvent approval;
        Exception? approvalFailure = null;
        try
        {
            Stage("edited-owner-ready");
            Assert.True(owner.Status.Ready); Assert.Equal(initial.Workspace, owner.Workspace);
            Assert.Equal(initial.DataDirectory, owner.DataDirectory);
            var controller = owner.Controller;
            Assert.Equal("r1", controller.Scene.Heads[CheckpointRule]); Assert.Equal(originalWords, controller.Scene.Rules["r1"].Text);
            file = Assert.Single(controller.Scene.FileCandidates.Values);
            Assert.Equal(origin.SourceId, file.SourceId); Assert.Equal("r1", file.Candidate.ExpectedHead);
            Assert.Equal(editedWords, file.Candidate.ProposedText); Assert.True(file.IsCurrentNote); Assert.True(file.IsPending);
            Assert.DoesNotContain(file.Id, controller.Scene.Rules.Keys); Assert.Empty(controller.Scene.PendingProposals);
            Assert.Empty(controller.Scene.Words); Assert.Empty(controller.Scene.Checks);
            prefix = controller.Document.Records.ToArray();
            var sessions = controller.Scene.Sessions.Keys.Order().ToArray();
            controller.SetView(ReplayView.Memory);
            window = App.CreateLiveWindow(owner); window.Show(); Dispatcher.UIThread.RunJobs();
            Stage("card-ready");
            var card = window.GetLogicalDescendants().OfType<Button>().Single(button => button.Name == "MemoryFileCandidate0");
            card.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Equal(ReplaySelectionKind.FileCandidate, controller.SelectionKind); Assert.Equal(file.Id, controller.Selection);
            Assert.Null(controller.ComposerCandidate); Assert.True(controller.CanCompose); Assert.True(owner.ComposerReadyForSelection);
            var input = window.GetLogicalDescendants().OfType<TextBox>().Single(box => box.Name == "ComposerInput");
            var send = window.GetLogicalDescendants().OfType<Button>().Single(button => button.Name == "SendButton");
            input.Text = exactWords; Dispatcher.UIThread.RunJobs();
            Assert.Equal(exactWords, input.Text); Assert.True(send.IsEnabled);
            Assert.True(owner.CheckpointHistoryOnly); Assert.True(input.IsEnabled);
            Assert.True(input.IsVisible); Assert.True(send.IsVisible);
            controller.SetView(ReplayView.Workspace); Dispatcher.UIThread.RunJobs();
            // The Workspace opens on the graph; "Review the file edit" is in the summary, one click away.
            window.GetLogicalDescendants().OfType<Button>().Single(button => button.Name == "ShowConnections").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Dispatcher.UIThread.RunJobs();
            var review = window.GetLogicalDescendants().OfType<Button>().Single(button => button.Content as string == "Review the file edit");
            review.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Dispatcher.UIThread.RunJobs();
            Assert.True(input.IsVisible); Assert.True(send.IsVisible); Assert.True(send.IsEnabled);
            Assert.Same(input, window.GetLogicalDescendants().OfType<TextBox>().Single(box => box.Name == "ComposerInput"));
            var source = window.GetLogicalDescendants().OfType<TextBlock>().Single(block => block.Name == "SourceContext");
            Assert.DoesNotContain("fresh coding run", source.Text, StringComparison.Ordinal);
            window.GetLogicalDescendants().OfType<Button>().Single(button => button.Name == "FullDetail").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Dispatcher.UIThread.RunJobs();
            Assert.Contains("fresh coding run", source.Text, StringComparison.Ordinal);
            window.GetLogicalDescendants().OfType<Button>().Single(button => button.Name == "EssentialDetail").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Dispatcher.UIThread.RunJobs();
            controller.FeedUnavailable("Controlled unavailable feed"); Dispatcher.UIThread.RunJobs();
            Assert.True(input.IsEffectivelyVisible); Assert.True(send.IsEffectivelyVisible); Assert.False(send.IsEnabled); Assert.Equal(exactWords, input.Text);
            controller.Receive(controller.Document); Dispatcher.UIThread.RunJobs(); Assert.True(send.IsEnabled);
            controller.Seek(0); Dispatcher.UIThread.RunJobs(); Assert.False(send.IsEnabled); Assert.False(input.IsVisible); Assert.Equal(exactWords, input.Text);
            controller.ReturnToLive(); Dispatcher.UIThread.RunJobs(); Assert.True(input.IsVisible); Assert.True(send.IsEnabled);
            Assert.Equal(prefix.Select(record => record.Receipt), controller.Document.Records.Select(record => record.Receipt));
            Assert.Empty(controller.Scene.Words); // Typing/selecting alone has no approval or capture effect.
            Stage("explicit-send");
            send.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            var originalSend = window.ActionCompletion;
            await originalSend.WaitAsync(TimeSpan.FromSeconds(30), ct); Dispatcher.UIThread.RunJobs();
            Stage("send-action-completed");
            Assert.Equal("Your exact sentence was saved.", controller.ComposerStatus); Assert.Equal("", input.Text);
            var added = controller.Document.Records.Skip(prefix.Length).ToArray();
            Assert.Equal(2, added.Length);
            Assert.All(added, record =>
            {
                Assert.Equal(HarnessId.None, record.Event.Harness); Assert.Null(record.Event.Session);
                Assert.Equal(Observed.Observed, record.Event.How); Assert.Equal(ProjectionDisposition.Applied, record.Metadata.Projection);
                Assert.Equal("committed", record.Receipt.State);
            });
            approval = Assert.Single(added, record => record.Event.Kind == SceneKind.InputAnswered);
            var capture = Assert.Single(added, record => record.Event.Kind == SceneKind.TurnEnded);
            resultId = approval.Event.Payload.GetProperty("Revision").GetProperty("id").GetString()!;
            interactionId = capture.Event.Payload.GetProperty("Interaction").GetProperty("id").GetString()!;
            Assert.NotEqual(file.Id, resultId); Assert.NotEqual("r1", resultId);
            Assert.Equal(file.Id, approval.Event.Payload.GetProperty("Candidate").GetProperty("id").GetString());
            Assert.Equal(interactionId, approval.Event.Payload.GetProperty("Interaction").GetProperty("id").GetString());
            Assert.Equal(exactWords, capture.Event.Payload.GetProperty("Interaction").GetProperty("text").GetString());
            Assert.False(approval.Event.Payload.TryGetProperty("PROPOSED_BY", out _)); Assert.False(approval.Event.Payload.TryGetProperty("SUPPORTED_BY", out _));
            Assert.Equal(ExportStatus.Succeeded, approval.Metadata.Export);
            Assert.Equal(resultId, controller.Scene.Heads[CheckpointRule]);
            var result = controller.Scene.Rules[resultId];
            Assert.Equal(exactWords, result.Text); Assert.Equal("user-stated", result.Basis); Assert.Equal("approved", result.State);
            Assert.Equal("r1", result.Supersedes); Assert.Equal(interactionId, result.WordsId); Assert.Null(result.Proposer); Assert.Null(result.Evidence);
            Assert.Equal(originalWords, controller.Scene.Rules["r1"].Text); Assert.Equal("superseded", controller.Scene.Rules["r1"].State);
            Assert.Equal(origin, Assert.Single(controller.Scene.Rules["r1"].ImportedOrigins!));
            Assert.Equal(exactWords, Assert.Single(controller.Scene.Words.Values).Text);
            Assert.Equal(sessions, controller.Scene.Sessions.Keys.Order().ToArray()); Assert.Empty(controller.Scene.Checks);
            Assert.DoesNotContain(file.Id, controller.Scene.Rules.Keys); Assert.DoesNotContain(controller.Scene.FileCandidates.Values, candidate => candidate.IsPending);
            Assert.False(controller.CanCompose); Assert.False(send.IsEnabled);
            Stage("canonical-approval-verified");
            var binding = await SharedMindSourceBinding.OpenAsync(owner.Workspace, repo, Path.Combine(repo, ".relate", "verify-owner-publication"), ReplayBinary.Resolve(null), ct: ct);
            Assert.Equal(file.SourceId, binding.Identity.SourceId);
            var published = (await binding.CaptureAsync(ct)).Observed;
            Assert.Equal(resultId, Assert.Single(published.Decisions).Head);
            Assert.Equal(exactWords, Assert.Single(published.Revisions, revision => revision.Id == resultId).Text);
            Assert.Equal(originalWords, Assert.Single(published.Revisions, revision => revision.Id == "r1").Text);
            Assert.Contains(published.Derivations, edge => edge.Revision == resultId && edge.Interaction == interactionId);
            Assert.Equal(exactWords, Assert.Single(published.Interactions).Text);
            Stage("source-publication-verified");
        }
        catch (Exception error)
        {
            approvalFailure = error;
            output.WriteLine($"Controlled owner original-failure stage={stage} type={error.GetType().Name}");
            throw;
        }
        finally
        {
            Exception? cleanupFailure = null;
            try { if (window is not null) { window.Close(); await window.ConnectionShutdown; } }
            catch (Exception error) { cleanupFailure = error; output.WriteLine("Controlled window cleanup-failure type=" + error.GetType().Name); }
            try { await owner.DisposeAsync(); }
            catch (Exception error) { cleanupFailure ??= error; output.WriteLine("Controlled owner cleanup-failure type=" + error.GetType().Name); }
            var absent = false;
            try { using var child = Process.GetProcessById(owner.ProcessId); }
            catch (ArgumentException) { absent = true; }
            output.WriteLine($"Controlled owner cleanup childAbsent={absent} {coding?.ReceiptDiagnostics}");
            if (approvalFailure is null && cleanupFailure is not null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(cleanupFailure).Throw();
        }
        Assert.True(owner.Status.CloseConfirmed(disposalReturned: true));
        Assert.Throws<ArgumentException>(() => Process.GetProcessById(owner.ProcessId));
        Assert.Equal(new[] { "create", "record", "prepare" }, coding!.Calls);
        Assert.Equal(4, coding.StartAcknowledged); Assert.Equal(4, coding.EndAcknowledged); Assert.Equal(1, coding.Closes);
        Assert.Null(coding.ImporterExecution); Assert.Null(coding.ControlExecution); Assert.Null(coding.ProposerExecution); Assert.Null(coding.FixerExecution);
        Assert.Equal(0, allowanceCalls);

        // Actual store readback after the App's original owner/host/drains have closed; no new domain writes.
        var verification = await RelateProcess.StartAsync(new(ReplayBinary.Resolve(null), owner.DataDirectory), ct);
        var verificationPid = verification.ProcessId;
        string publishedSource = "";
        string[] publishedCandidates = [];
        Exception? readFailure = null;
        try
        {
            Stage("post-close-readback");
            var (heads, _, _) = await verification.Driver.ExecutableQuery("MATCH (:Decision {key:$key})-[:HEAD]->(r:Revision) RETURN r.id AS id,r.text AS text")
                .WithParameters(new { key = CheckpointRule }).ExecuteAsync();
            Assert.Equal(resultId, Assert.Single(heads)["id"].As<string>()); Assert.Equal(exactWords, heads[0]["text"].As<string>());
            var (events, _, _) = await verification.Driver.ExecutableQuery("MATCH (e:SceneEvent {workspace:$workspace}) RETURN e.json AS json,e.receipt AS receipt ORDER BY e.seq")
                .WithParameters(new { workspace = owner.Workspace }).ExecuteAsync();
            Assert.Contains(events, row => row["json"].As<string>() == SceneEventJson.Serialize(approval.Event) && row["receipt"].As<string>() == approval.Receipt.Id);
            Assert.Equal(prefix.Select(record => record.Receipt.Id), events.Take(prefix.Length).Select(row => row["receipt"].As<string>()));
            var (sources, _, _) = await verification.Driver.ExecutableQuery("MATCH (s:SharedMindSource {workspace:$workspace}) RETURN s.payload AS payload")
                .WithParameters(new { workspace = owner.Workspace }).ExecuteAsync();
            using var source = JsonDocument.Parse(Assert.Single(sources)["payload"].As<string>());
            var data = source.RootElement;
            publishedSource = data.GetRawText();
            Assert.Equal(file.SourceId, data.GetProperty("Identity").GetProperty("SourceId").GetString()); Assert.False(data.GetProperty("Blocked").GetBoolean());
            Assert.Equal(data.GetProperty("ObservedDigest").GetString(), data.GetProperty("PublishedDigest").GetString());
            var baseline = JsonSerializer.Deserialize<MindGraph>(data.GetProperty("Baseline").GetRawText())!;
            Assert.Equal(originalWords, Assert.Single(baseline.Revisions).Text);
            var (candidates, _, _) = await verification.Driver.ExecutableQuery("MATCH (c:SharedMindFileCandidate {workspace:$workspace}) RETURN c.payload AS payload")
                .WithParameters(new { workspace = owner.Workspace }).ExecuteAsync();
            publishedCandidates = candidates.Select(row => row["payload"].As<string>()).Order(StringComparer.Ordinal).ToArray();
            Assert.DoesNotContain(candidates, row => JsonSerializer.Deserialize<MindFileCandidate>(row["payload"].As<string>())!.State == MindFileCandidateState.Pending);
            var (derived, _, _) = await verification.Driver.ExecutableQuery("MATCH (r:Revision {id:$id})-[:DERIVED_FROM]->(i:Interaction) RETURN i.id AS id,i.text AS text")
                .WithParameters(new { id = resultId }).ExecuteAsync();
            Assert.Equal(interactionId, Assert.Single(derived)["id"].As<string>()); Assert.Equal(exactWords, derived[0]["text"].As<string>());
            var (invented, _, _) = await verification.Driver.ExecutableQuery("MATCH (r:Revision {id:$id}) RETURN count(r) AS count")
                .WithParameters(new { id = file.Id }).ExecuteAsync();
            Assert.Equal(0L, Assert.Single(invented)["count"].As<long>());
        }
        catch (Exception error) { readFailure = error; output.WriteLine($"Controlled owner original-failure stage={stage} type={error.GetType().Name}"); throw; }
        finally
        {
            try { await verification.DisposeAsync(); }
            catch (Exception error)
            {
                output.WriteLine("Controlled verification cleanup-failure type=" + error.GetType().Name);
                if (readFailure is null) throw;
            }
        }
        Assert.Throws<ArgumentException>(() => Process.GetProcessById(verificationPid));
        Stage("published-owner-reopen");
        await AssertPublishedOwnerReopensAsync(owner, coding!, options, NoAccountRead, origin, file,
            resultId, interactionId, exactWords, approval, publishedSource, publishedCandidates, message => output.WriteLine(message), ct);
        Assert.Equal(0, allowanceCalls);
        output.WriteLine($"Controlled real App/Relate file approval and owner reopens: None capture/approval, exact human sentence, same-source export and immutable restart facts. Owned child PIDs {initial.ProcessId}/{owner.ProcessId}/{verificationPid} absent; every original owner joined four close receipts. No model turn, account read or native/manual UI.");
    }

    [AvaloniaFact]
    public async Task ImportedDagRetainsBothStaleBranchesAndAnActualApprovalOverlay()
    {
        using var paths = new LiveWorkspaceTests.Paths(); var repo = Path.Combine(paths.Root, "repository"); await InitializeAsync(repo);
        var ct = TestContext.Current.CancellationToken; var mind = Path.Combine(repo, ".mind");
        Directory.CreateDirectory(Path.Combine(mind, "Decision")); Directory.CreateDirectory(Path.Combine(mind, "Revision"));
        await File.WriteAllTextAsync(Path.Combine(mind, ".gitignore"), ".cypherlite/\n*.lock\n.cypherlite.writer\n", ct);
        await File.WriteAllTextAsync(Path.Combine(mind, "Decision", "rule.md"),
            "---\ntype: Decision\nname: rule\nkey: import.checkpoint\nscope: workspace\nHEAD:\n  - \"[[Revision/dag-r2]]\"\n---\n", ct);
        for (var i = 0; i < 3; i++)
            await File.WriteAllTextAsync(Path.Combine(mind, "Revision", $"dag-r{i}.md"),
                $"---\ntype: Revision\nname: dag-r{i}\nid: dag-r{i}\nbasis: tool-observed\nstate: {(i == 2 ? "approved" : "superseded")}\nat:\n  __type: datetime\n  value: 2026-11-16T12:00:0{i}+02:00\ntext: \"DAG revision {i}.\"\n" +
                (i == 2 ? "SUPERSEDES:\n  - \"[[Revision/dag-r0]]\"\n  - \"[[Revision/dag-r1]]\"\n" : "") + "---\n", ct);
        await GitAsync(repo, "add", ".mind");
        await GitAsync(repo, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "commit", "--quiet", "-m", "Accepted DAG source");
        await using var owner = await LiveWorkspaceSession.OpenAsync(paths.Options with { WorkspacePath = repo }, action => action(),
            inputs => new LiveWorkspaceTests.ControlledCoding(inputs), ct);
        Assert.True(owner.Status.Ready); await owner.DisposeAsync();
        var binary = ReplayBinary.Resolve(null);
        await using var process = await RelateProcess.StartAsync(new(binary, owner.DataDirectory), ct);
        var binding = await SharedMindSourceBinding.OpenAsync(owner.Workspace, repo, Path.Combine(repo, ".relate", "dag-read"), binary, ct: ct);
        await using var store = await RelateMindStore.OpenAsync(process.Driver, new(owner.Workspace, MindDirectory: binding.MindDirectory, SharedMind: binding), ct);
        async Task Record(SceneKind kind, object payload, EventCapabilities authority, string? session, DateTimeOffset? at = null)
        {
            var observed = new SceneEvent(0, Guid.NewGuid().ToString("N"), at ?? DateTimeOffset.UtcNow, owner.Workspace, session,
                HarnessId.Copilot, kind, Observed.Observed, JsonSerializer.SerializeToElement(payload));
            await store.RecordAsync(observed, new(owner.Workspace, session, HarnessId.Copilot, "controlled-dag", Observed.Observed, authority), ct);
        }
        for (var i = 0; i < 3; i++)
        {
            var session = "dag-session-" + i;
            await Record(SceneKind.SessionStarted, new { Task = new { id = "resume-import" } }, EventCapabilities.Lifecycle, session);
            // Controlled observed hook returns, not imported claims or real native harness proof.
            await Record(SceneKind.ToolReturned, new { tool = "recall", Packet = new { id = "dag-packet-" + i },
                Revision = new[] { new { id = "dag-r" + i } }, basis = "hook returned" }, EventCapabilities.HookDelivery, session);
        }
        await using var live = await LiveLedgerSession.ConnectAsync(store, new ComposerService(store, owner.Workspace), owner.Workspace, action => action(), ct: ct);
        Assert.Equal(new[] { "dag-session-0", "dag-session-1" }, live.Controller.Scene.StaleHolders("import.checkpoint").Select(session => session.Id).Order());
        Assert.Equal(new[] { "dag-r0", "dag-r1" }, live.Controller.Scene.Predecessors("dag-r2"));
        var readOnly = Assert.IsAssignableFrom<IList<string>>(live.Controller.Scene.Predecessors("dag-r2"));
        Assert.Throws<NotSupportedException>(() => readOnly[0] = "changed");
        Assert.Equal(new[] { "dag-r0", "dag-r1", "dag-r2" }, TimelineProjection.Create(live.Controller.Document, live.Controller.Scene).Rules.Select(span => span.Revision.Id).Order());
        live.Controller.Select("dag-r2");
        var memory = new MemoryView(live.Controller) { FullDetails = true }; memory.Refresh();
        var canvas = new WorkspaceCanvas(live.Controller);
        var window = new Window { Width = 1000, Height = 700, Content = canvas }; window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs(); using var canvasFrame = window.CaptureRenderedFrame(); Assert.NotNull(canvasFrame);
            Assert.Contains("dag-r0", canvas.VisibleNodeIds); Assert.Contains("dag-r2", canvas.VisibleNodeIds);
            Assert.DoesNotContain("dag-r1", canvas.VisibleNodeIds);
            Assert.Contains("dag-packet-0", canvas.VisibleNodeIds); Assert.Contains("dag-packet-2", canvas.VisibleNodeIds);
            Assert.DoesNotContain("dag-packet-1", canvas.VisibleNodeIds);
            Assert.Equal(3, live.Controller.Scene.Deliveries.Count); // The full observed facts are retained.
            window.Content = memory;
            Dispatcher.UIThread.RunJobs(); using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame);
            var labels = memory.GetLogicalDescendants().OfType<TextBlock>().Select(block => block.Text).ToArray();
            Assert.Contains("Replaces dag-r0", labels); Assert.Contains("Replaces dag-r1", labels);
            await Record(SceneKind.FileWritten, new { Artifact = new { id = "dag-artifact", path = "ImportBatch.cs", digest = "controlled-dag-version" } }, EventCapabilities.Files, "dag-session-2");
            var at = DateTimeOffset.UtcNow;
            await Record(SceneKind.CheckRecorded, new { Check = new { id = "dag-check", passed = false, at }, Artifact = new { id = "dag-artifact" } }, EventCapabilities.Checks, null, at);
            var proposal = await store.ProposeRevisionAsync(new(owner.Workspace, "dag-session-2"), "import.checkpoint", "A real pending replacement.", [new("dag-check")], ct);
            var approved = await new ComposerService(store, owner.Workspace).ApproveAsync(proposal.Id, "dag-composer", "Actual new rule over the DAG.", DateTimeOffset.UtcNow, ct);
            Assert.True(await live.RefreshAsync(ct));
            Assert.Equal(approved.Id, live.Controller.Scene.Heads["import.checkpoint"]);
            Assert.Equal("dag-r2", live.Controller.Scene.Rules[approved.Id].Supersedes);
            Assert.Equal(new[] { "dag-r0", "dag-r1" }, live.Controller.Scene.Predecessors("dag-r2"));
            Assert.Equal(new[] { "dag-session-0", "dag-session-1", "dag-session-2" }, live.Controller.Scene.StaleHolders("import.checkpoint").Select(session => session.Id).Order());
            Assert.Equal(4, TimelineProjection.Create(live.Controller.Document, live.Controller.Scene).Rules.Count);
            Assert.All(new[] { "dag-r0", "dag-r1", "dag-r2" }, id => Assert.Single(live.Controller.Scene.Rules[id].ImportedOrigins!));
            Assert.Single(live.Controller.Scene.Words);
        }
        finally { window.Close(); }
    }

    [Fact]
    public async Task StartupRecoversOriginalExportAfterFreshReconciliationClearsAnUnrelatedEdit()
    {
        using var paths = new LiveWorkspaceTests.Paths();
        var ct = TestContext.Current.CancellationToken;
        var repo = Path.Combine(paths.Root, "repository"); await InitializeAsync(repo);
        await WriteMindAsync(repo, "Original primary rule.");
        await File.WriteAllTextAsync(Path.Combine(repo, ".mind", "Decision", "control.md"),
            "---\ntype: Decision\nname: control\nkey: control\nscope: workspace\nHEAD:\n  - \"[[Revision/control]]\"\n---\n", ct);
        var controlPath = Path.Combine(repo, ".mind", "Revision", "control.md");
        await File.WriteAllTextAsync(controlPath,
            "---\ntype: Revision\nname: control\nid: control-r1\nbasis: tool-observed\nstate: approved\nat:\n  __type: datetime\n  value: 2026-11-16T12:00:00+02:00\ntext: \"Control original.\"\n---\n", ct);
        var originalControl = await File.ReadAllBytesAsync(controlPath, ct);
        await GitAsync(repo, "add", ".mind");
        await GitAsync(repo, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "commit", "--quiet", "-m", "Known recovery source");
        var options = paths.Options with { WorkspacePath = repo };
        await using var first = await LiveWorkspaceSession.OpenAsync(options, action => action(),
            inputs => new LiveWorkspaceTests.ControlledCoding(inputs), ct);
        Assert.True(first.Status.Ready); await first.DisposeAsync();

        var binary = ReplayBinary.Resolve(null);
        RecordedEvent originalApproval;
        string approvedId;
        const string exactWords = "Approved primary rule after source recovery.";
        await using (var process = await RelateProcess.StartAsync(new(binary, first.DataDirectory), ct))
        {
            var binding = await SharedMindSourceBinding.OpenAsync(first.Workspace, repo,
                Path.Combine(repo, ".relate", "prepare-recovery"), binary, ct: ct);
            await using var store = await RelateMindStore.OpenAsync(process.Driver,
                new(first.Workspace, MindDirectory: binding.MindDirectory, RelateBinaryPath: binary, SharedMind: binding), ct);
            var source = Assert.Single((await store.ReadSharedMindStateAsync(ct)).Sources);
            await File.WriteAllTextAsync(controlPath, Encoding.UTF8.GetString(originalControl)
                .Replace("Control original.", "Unapproved control edit.", StringComparison.Ordinal), new UTF8Encoding(false), ct);
            await store.ReconcileMindAsync(await binding.CaptureAsync(ct), new(binding.Identity, source.Version), ct);
            async Task Record(SceneKind kind, object payload, EventCapabilities capability, string? session, DateTimeOffset? at = null)
            {
                var observed = new SceneEvent(0, Guid.NewGuid().ToString("N"), at ?? DateTimeOffset.UtcNow,
                    first.Workspace, session, HarnessId.Copilot, kind, Observed.Observed, JsonSerializer.SerializeToElement(payload));
                await store.RecordAsync(observed, new(first.Workspace, session, HarnessId.Copilot,
                    "controlled-startup-recovery", Observed.Observed, capability), ct);
            }
            const string proposer = "startup-recovery-session";
            await Record(SceneKind.SessionStarted, new { Task = new { id = "resume-import" } }, EventCapabilities.Lifecycle, proposer);
            var evidenceBytes = Encoding.UTF8.GetBytes("// Owned, test-authored startup evidence.\n");
            Directory.CreateDirectory(Path.Combine(repo, "src"));
            await File.WriteAllBytesAsync(Path.Combine(repo, "src", "startup-evidence.cs"), evidenceBytes, ct);
            var evidenceDigest = "sha256:" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(evidenceBytes)).ToLowerInvariant();
            await Record(SceneKind.FileWritten, new { Artifact = new { id = "startup-recovery-artifact",
                path = "src/startup-evidence.cs", digest = evidenceDigest } }, EventCapabilities.Files, proposer);
            var checkAt = DateTimeOffset.UtcNow;
            // Controlled failure fact satisfies proposal policy; this is not a measured recovery check.
            await Record(SceneKind.CheckRecorded, new { Check = new { id = "startup-recovery-check", passed = false, at = checkAt },
                Artifact = new { id = "startup-recovery-artifact" } }, EventCapabilities.Checks, null, checkAt);
            var proposal = await store.ProposeRevisionAsync(new(first.Workspace, proposer), "rule", "A proposed primary rule.", [new("startup-recovery-check")], ct);
            approvedId = (await new ComposerService(store, first.Workspace).ApproveAsync(proposal.Id,
                "startup-recovery-words", exactWords, DateTimeOffset.UtcNow, ct)).Id;
            originalApproval = Assert.Single((await store.ReadEventsAsync(0, 100, ct)).Items,
                recorded => recorded.Event.Kind == SceneKind.InputAnswered);
            Assert.Equal(ExportStatus.Conflict, originalApproval.Metadata.Export);
            Assert.Equal("r1", (await binding.CaptureAsync(ct)).Observed.Decisions.Single(rule => rule.Key == "rule").Head);
            await File.WriteAllBytesAsync(controlPath, originalControl, ct);
            // No reconciliation/recovery here: selected-workspace startup must observe the revert.
        }

        await using var reopened = await LiveWorkspaceSession.OpenAsync(options, action => action(),
            inputs => new LiveWorkspaceTests.ControlledCoding(inputs), ct);
        Assert.True(reopened.Status.Ready);
        var recovered = Assert.Single(reopened.Controller.Document.Records,
            recorded => recorded.Event.Kind == SceneKind.InputAnswered);
        Assert.Equal(ExportStatus.Succeeded, recovered.Metadata.Export);
        Assert.Equal(originalApproval.Receipt, recovered.Receipt);
        Assert.Equal(approvedId, reopened.Controller.Scene.Heads["rule"]);
        Assert.Equal(exactWords, Assert.Single(reopened.Controller.Scene.Words).Value.Text);
        var observed = await SharedMindSourceBinding.OpenAsync(reopened.Workspace, repo,
            Path.Combine(repo, ".relate", "verify-recovery"), binary, ct: ct);
        var published = (await observed.CaptureAsync(ct)).Observed;
        Assert.Equal(exactWords, published.Revisions.Single(revision => revision.Id == approvedId).Text);
        Assert.Equal("Control original.", published.Revisions.Single(revision => revision.Id == "control-r1").Text);
    }

    [Fact]
    public async Task SelectedInfrastructureIsExcludedBeforeGitAddWithoutChangingExistingIgnoreBytes()
    {
        using var paths = new LiveWorkspaceTests.Paths(); var repo = Path.Combine(paths.Root, "repository"); await InitializeAsync(repo);
        var infrastructure = Path.Combine(repo, ".relate"); Directory.CreateDirectory(infrastructure);
        var ignore = Path.Combine(infrastructure, ".gitignore"); const string original = "# caller exclusion\r\ncaller-private\r\n";
        await File.WriteAllTextAsync(ignore, original, TestContext.Current.CancellationToken);
        await using var owner = await LiveWorkspaceSession.OpenAsync(paths.Options with { WorkspacePath = repo }, action => action(),
            inputs => new LiveWorkspaceTests.ControlledCoding(inputs), TestContext.Current.CancellationToken);
        Assert.StartsWith(original, await File.ReadAllTextAsync(ignore, TestContext.Current.CancellationToken));
        await owner.DisposeAsync();
        await GitAsync(repo, "add", "-A");
        await GitAsync(repo, "diff", "--cached", "--exit-code", "--", ".relate");
        var bytes = await File.ReadAllBytesAsync(ignore, TestContext.Current.CancellationToken);
        // A second original startup must leave an already sufficient local exclusion byte-for-byte unchanged.
        await using var reopened = await LiveWorkspaceSession.OpenAsync(paths.Options with { WorkspacePath = repo }, action => action(),
            inputs => new LiveWorkspaceTests.ControlledCoding(inputs), TestContext.Current.CancellationToken);
        Assert.Equal(bytes, await File.ReadAllBytesAsync(ignore, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task NewlyOwnedSelectedOperationalDirectoriesArePrivateWithoutChangingCallerParentMode()
    {
        if (OperatingSystem.IsWindows()) return; // Actual Unix mode assertions require Unix execution.
        using var paths = new LiveWorkspaceTests.Paths(); var repo = Path.Combine(paths.Root, "repository"); await InitializeAsync(repo);
        var infrastructure = Path.Combine(repo, ".relate"); Directory.CreateDirectory(infrastructure);
        const UnixFileMode callerMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute |
            UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute;
        File.SetUnixFileMode(infrastructure, callerMode);
        await using var owner = await LiveWorkspaceSession.OpenAsync(paths.Options with { WorkspacePath = repo }, action => action(),
            inputs => new LiveWorkspaceTests.ControlledCoding(inputs), TestContext.Current.CancellationToken);
        Assert.Equal(callerMode, File.GetUnixFileMode(infrastructure));
        const UnixFileMode privateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
        foreach (var directory in new[] { owner.DataDirectory, Path.Combine(infrastructure, "mind-reads") }
                     .Concat(Directory.GetDirectories(Path.Combine(infrastructure, "mind-reads"))))
            Assert.Equal(privateMode, File.GetUnixFileMode(directory));
    }

    [Fact]
    public async Task CanonicalApprovalThenCompatibleLinkedImportKeepsPerSourceOriginsAndActualHead()
    {
        using var paths = new LiveWorkspaceTests.Paths(); var repo = Path.Combine(paths.Root, "repository"); await InitializeAsync(repo);
        await WriteMindAsync(repo, "Original imported head."); await GitAsync(repo, "add", ".mind");
        await GitAsync(repo, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "commit", "--quiet", "-m", "Known source");
        var first = await LiveWorkspaceSession.OpenAsync(paths.Options with { WorkspacePath = repo }, action => action(),
            inputs => new LiveWorkspaceTests.ControlledCoding(inputs), TestContext.Current.CancellationToken);
        await first.DisposeAsync();
        var ct = TestContext.Current.CancellationToken; var binary = ReplayBinary.Resolve(null); Revision approved; Revision middle;
        var wordsAt = DateTimeOffset.UtcNow;
        await using (var process = await RelateProcess.StartAsync(new(binary, first.DataDirectory), ct))
        {
            var binding = await SharedMindSourceBinding.OpenAsync(first.Workspace, repo, Path.Combine(repo, ".relate", "readback"), binary, ct: ct);
            await using var store = await RelateMindStore.OpenAsync(process.Driver,
                new(first.Workspace, MindDirectory: binding.MindDirectory, RelateBinaryPath: binary, SharedMind: binding), ct);
            async Task Record(SceneKind kind, object payload, EventCapabilities capabilities, string? session = "approval-session", DateTimeOffset? at = null)
            {
                var observed = new SceneEvent(0, Guid.NewGuid().ToString("N"), at ?? DateTimeOffset.UtcNow, first.Workspace, session,
                    HarnessId.Copilot, kind, Observed.Observed, JsonSerializer.SerializeToElement(payload));
                await store.RecordAsync(observed, new(first.Workspace, session, HarnessId.Copilot, "controlled-approval",
                    Observed.Observed, capabilities), ct);
            }
            await Record(SceneKind.SessionStarted, new { Task = new { id = "resume-import" } }, EventCapabilities.Lifecycle);
            await Record(SceneKind.FileWritten, new { Artifact = new { id = "approval-artifact", path = "ImportBatch.cs", digest = "controlled-version" } }, EventCapabilities.Files);
            var at = DateTimeOffset.UtcNow;
            await Record(SceneKind.CheckRecorded, new { Check = new { id = "approval-check", passed = false, at }, Artifact = new { id = "approval-artifact" } }, EventCapabilities.Checks, null, at);
            await using var pendingLive = await LiveLedgerSession.ConnectAsync(store, new ComposerService(store, first.Workspace),
                first.Workspace, action => action(), ct: ct);
            var proposed = await store.ProposeRevisionAsync(new(first.Workspace, "approval-session"), "rule", "Proposed change.", [new("approval-check")], ct);
            Assert.True(await pendingLive.RefreshAsync(ct));
            Assert.Equal("r1", pendingLive.Controller.Scene.Heads["rule"]);
            Assert.Equal("r1", Assert.Single(await store.ListDecisionsAsync(null, ct)).Head.Id);
            Assert.Equal(proposed.Id, Assert.Single(pendingLive.Controller.Scene.PendingProposals).Id);
            Assert.Empty(pendingLive.Controller.Scene.Words);
            wordsAt = DateTimeOffset.UtcNow;
            approved = await new ComposerService(store, first.Workspace).ApproveAsync(proposed.Id, "actual-test-composer", "Actual approved head.", wordsAt, ct);
            Assert.Equal(approved.Id, Assert.Single(await store.ListDecisionsAsync(null, ct)).Head.Id);
            middle = approved;
            var next = await store.ProposeRevisionAsync(new(first.Workspace, "approval-session"), "rule", "Second proposed change.", [new("approval-check")], ct);
            Assert.True(await pendingLive.RefreshAsync(ct));
            Assert.Equal(middle.Id, pendingLive.Controller.Scene.Heads["rule"]);
            Assert.Equal(next.Id, Assert.Single(pendingLive.Controller.Scene.PendingProposals).Id);
            Assert.Single(pendingLive.Controller.Scene.Words);
            wordsAt = DateTimeOffset.UtcNow;
            approved = await new ComposerService(store, first.Workspace).ApproveAsync(next.Id, "actual-second-composer", "Actual final head.", wordsAt, ct);
            var approvalExports = (await store.ReadEventsAsync(0, 100, ct)).Items.Where(recorded => recorded.Event.Kind == SceneKind.InputAnswered).ToArray();
            Assert.Equal(2, approvalExports.Length);
            Assert.All(approvalExports, recorded => Assert.Equal(ExportStatus.Succeeded, recorded.Metadata.Export));
            var actualPublished = (await binding.CaptureAsync(ct)).Observed;
            Assert.Equal(approved.Id, Assert.Single(actualPublished.Decisions).Head);
            Assert.Equal(3, actualPublished.Revisions.Count);
            Assert.Equal(2, actualPublished.Interactions.Count);
        }
        // Commit the real publisher output; the linked source reports facts already approved in the ledger.
        await GitAsync(repo, "add", ".mind");
        await GitAsync(repo, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "commit", "--quiet", "-m", "Approved source");
        var linked = Path.Combine(paths.Root, "linked"); await GitAsync(repo, "worktree", "add", "--quiet", "--detach", linked);
        var inputProbe = await SharedMindSourceBinding.OpenAsync(first.Workspace, linked,
            Path.Combine(repo, ".relate", "verify-linked-source"), binary, ct: ct);
        Assert.Equal(approved.Id, Assert.Single((await inputProbe.CaptureAsync(ct)).Baseline.Decisions).Head);
        await using var other = await LiveWorkspaceSession.OpenAsync(paths.Options with { WorkspacePath = linked }, action => action(),
            inputs => new LiveWorkspaceTests.ControlledCoding(inputs), ct);
        Assert.Equal(approved.Id, other.Controller.Scene.Heads["rule"]);
        var old = other.Controller.Scene.Rules["r1"]; Assert.Equal("superseded", old.State);
        Assert.Equal(2, old.ImportedOrigins!.Count);
        Assert.Equal(new[] { "approved", "superseded" }, old.ImportedOrigins.Select(origin => origin.OriginalState).Order().ToArray());
        var current = other.Controller.Scene.Rules[approved.Id]; Assert.Equal("Actual final head.", current.Text);
        Assert.Single(current.ImportedOrigins!); Assert.NotNull(current.WordsId); Assert.Equal(middle.Id, current.Supersedes);
        Assert.Equal("approval-session", current.Proposer); Assert.Equal("approval-check", current.Evidence);
        Assert.Equal("actual-second-composer", current.WordsId);
        Assert.Equal("Actual final head.", other.Controller.Scene.Words[current.WordsId!].Text);
        Assert.Equal("r1", other.Controller.Scene.Rules[middle.Id].Supersedes);
        Assert.Single(other.Controller.Scene.Rules[middle.Id].ImportedOrigins!);
        Assert.Equal(2, other.Controller.Scene.Words.Count);
        Assert.Equal(new[] { middle.Id, approved.Id }.Order(), other.Controller.Scene.ResolvedCandidates.Order());
        other.Controller.Seek(other.Controller.Document.LastSequence);
        Assert.Null(other.Controller.Scene.Rules[approved.Id].ImportedOrigins); // Historical prefix stays canonical-only.
        other.Controller.ReturnToLive(); Assert.Single(other.Controller.Scene.Rules[approved.Id].ImportedOrigins!);
        await other.DisposeAsync();
        // Reverse the two actually accepted immutable source claims at the same canonical fence.
        await using var comparisonProcess = await RelateProcess.StartAsync(new(binary, other.DataDirectory), ct);
        var comparisonBinding = await SharedMindSourceBinding.OpenAsync(first.Workspace, linked, Path.Combine(repo, ".relate", "comparison"), binary, ct: ct);
        await using var comparisonStore = await RelateMindStore.OpenAsync(comparisonProcess.Driver,
            new(first.Workspace, MindDirectory: comparisonBinding.MindDirectory, SharedMind: comparisonBinding), ct);
        var state = await comparisonStore.ReadSharedMindStateAsync(ct);
        var records = (await ReplaySession.ReadCanonicalAsync(comparisonStore, ct)).ToArray();
        var forward = ReplayDocument.Connected(first.Workspace, records, state).LiveAtFence();
        var reversed = ReplayDocument.Connected(first.Workspace, records, state with { ImportedClaims = state.ImportedClaims.Reverse().ToArray() }).LiveAtFence();
        Assert.Equal(forward.Heads.OrderBy(pair => pair.Key), reversed.Heads.OrderBy(pair => pair.Key));
        foreach (var (id, rule) in forward.Rules)
        {
            Assert.Equal(rule with { ImportedOrigins = null }, reversed.Rules[id] with { ImportedOrigins = null });
            Assert.Equal((rule.ImportedOrigins ?? []).OrderBy(origin => origin.SourceId),
                (reversed.Rules[id].ImportedOrigins ?? []).OrderBy(origin => origin.SourceId));
        }
        Assert.Throws<InvalidDataException>(() => ReplayDocument.Connected(first.Workspace, [], state).LiveAtFence());
    }

    [AvaloniaFact]
    public async Task HeadlessImportedRuleIsLabelledSourceHistoryAndNeverEnablesComposerApproval()
    {
        using var paths = new LiveWorkspaceTests.Paths(); var repo = Path.Combine(paths.Root, "repository"); await InitializeAsync(repo);
        await WriteMindAsync(repo, "Imported claim."); await GitAsync(repo, "add", ".mind");
        await GitAsync(repo, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "commit", "--quiet", "-m", "Known source");
        await using var owner = await LiveWorkspaceSession.OpenAsync(paths.Options with { WorkspacePath = repo }, action => Dispatcher.UIThread.Post(action),
            inputs => new LiveWorkspaceTests.ControlledCoding(inputs), TestContext.Current.CancellationToken);
        var window = App.CreateLiveWindow(owner); window.Show();
        try
        {
            owner.Controller.Select("r1"); Dispatcher.UIThread.RunJobs();
            Assert.Equal(InspectorTab.Inspector, owner.Controller.Tab);
            var caption = window.GetLogicalDescendants().OfType<TextBlock>().Single(control => control.Name == "RuleBasisCaption").Text!;
            Assert.Contains("Imported shared-mind history", caption, StringComparison.Ordinal);
            Assert.DoesNotContain("Said by you", caption, StringComparison.Ordinal);
            Assert.False(owner.Controller.CanCompose); Assert.Empty(owner.Controller.Scene.Words);
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task HeadlessOnlyImportedCheckpointRendersSourceClaimInsteadOfAssumption()
    {
        using var paths = new LiveWorkspaceTests.Paths(); var repo = Path.Combine(paths.Root, "repository"); await InitializeAsync(repo);
        await WriteMindAsync(repo, "Imported checkpoint.");
        var decision = Path.Combine(repo, ".mind", "Decision", "rule.md");
        await File.WriteAllTextAsync(decision, (await File.ReadAllTextAsync(decision, TestContext.Current.CancellationToken))
            .Replace("key: rule", "key: import.checkpoint", StringComparison.Ordinal), TestContext.Current.CancellationToken);
        await GitAsync(repo, "add", ".mind");
        await GitAsync(repo, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "commit", "--quiet", "-m", "Known source");
        await using var owner = await LiveWorkspaceSession.OpenAsync(paths.Options with { WorkspacePath = repo }, action => Dispatcher.UIThread.Post(action),
            inputs => new LiveWorkspaceTests.ControlledCoding(inputs), TestContext.Current.CancellationToken);
        var window = App.CreateLiveWindow(owner); window.Show();
        try
        {
            var connections = window.GetLogicalDescendants().OfType<Button>().Single(button => button.Name == "ShowConnections");
            Assert.True(connections.IsEffectivelyVisible);
            Assert.Equal(MainWindow.ShowSummaryLabel, connections.Content);
            Dispatcher.UIThread.RunJobs(); using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame);
            var canvas = window.GetLogicalDescendants().OfType<WorkspaceCanvas>().Single();
            Assert.True(canvas.IsEffectivelyVisible);
            Assert.Equal("Imported history · source claim", Assert.Single(canvas.VisibleRuleCaptions));
            Assert.DoesNotContain(canvas.VisibleRuleCaptions, caption => caption.Contains("assumption", StringComparison.Ordinal));
            Assert.Empty(owner.Controller.Scene.Words);
        }
        finally { window.Close(); await window.ConnectionShutdown; }
    }

    [Fact]
    public async Task CancelledSelectedStartupSettlesItsOriginalOwnerAndDoesNotStrandHomeLease()
    {
        using var paths = new LiveWorkspaceTests.Paths(); var repo = Path.Combine(paths.Root, "repository"); await InitializeAsync(repo);
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var options = paths.Options with { WorkspacePath = repo };
        var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => LiveWorkspaceSession.OpenAsync(options, action => action(),
            inputs => new LiveWorkspaceTests.ControlledCoding(inputs) { Failure = "create", Cancel = cancellation }, cancellation.Token));
        Assert.Throws<ArgumentException>(() => Process.GetProcessById(Assert.IsType<int>(error.Data["LiveProcessId"])));
        await using var next = await LiveWorkspaceSession.OpenAsync(options, action => action(), inputs => new LiveWorkspaceTests.ControlledCoding(inputs), TestContext.Current.CancellationToken);
        Assert.True(next.Status.Ready);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CompetingHomeOwnerFailsBeforeCodingAndLeaseIsReleasedAfterOriginalProcessCloses(bool linkedContender)
    {
        using var paths = new LiveWorkspaceTests.Paths(); var repo = Path.Combine(paths.Root, "repository"); await InitializeAsync(repo);
        await WriteMindAsync(repo, "Known shared home rule."); await GitAsync(repo, "add", ".mind");
        await GitAsync(repo, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "commit", "--quiet", "-m", "Known contention source");
        var options = paths.Options with { WorkspacePath = repo };
        if (linkedContender)
        {
            var linked = Path.Combine(paths.Root, "linked"); await GitAsync(repo, "worktree", "add", "--quiet", "--detach", linked);
            options = options with { WorkspacePath = linked };
        }
        var first = await LiveWorkspaceSession.OpenAsync(paths.Options with { WorkspacePath = repo }, action => action(), inputs => new LiveWorkspaceTests.ControlledCoding(inputs), TestContext.Current.CancellationToken);
        var created = false;
        try
        {
            var failure = await Assert.ThrowsAsync<LiveWorkspaceStartupException>(() => LiveWorkspaceSession.OpenAsync(options, action => action(),
                inputs => { created = true; return new LiveWorkspaceTests.ControlledCoding(inputs); }, TestContext.Current.CancellationToken));
            Assert.Equal(LiveWorkspaceStage.Store, failure.Stage); Assert.False(created); Assert.True(first.Status.Ready);
            Assert.False(failure.Data.Contains("LiveProcessId")); // The shared home lease rejects before another Relate child.
        }
        finally { await first.DisposeAsync(); }
        Assert.Throws<ArgumentException>(() => Process.GetProcessById(first.ProcessId));
        await using var next = await LiveWorkspaceSession.OpenAsync(options, action => action(), inputs => new LiveWorkspaceTests.ControlledCoding(inputs), TestContext.Current.CancellationToken);
        Assert.Equal(first.Workspace, next.Workspace); Assert.True(next.Status.Ready);
        Assert.Equal(first.DataDirectory, next.DataDirectory);
        Assert.Equal("Known shared home rule.", next.Controller.Scene.Rules["r1"].Text);
    }

    [Fact]
    public async Task ExistingStoreWithoutItsIdentityFailsClosedBeforeProcessOrCoding()
    {
        using var paths = new LiveWorkspaceTests.Paths(); var repo = Path.Combine(paths.Root, "repository"); await InitializeAsync(repo);
        var options = paths.Options with { WorkspacePath = repo };
        var first = await LiveWorkspaceSession.OpenAsync(options, action => action(), inputs => new LiveWorkspaceTests.ControlledCoding(inputs), TestContext.Current.CancellationToken);
        await first.DisposeAsync(); File.Delete(Path.Combine(repo, ".relate", "workspace.identity"));
        var before = Directory.GetFiles(first.DataDirectory, "*", SearchOption.AllDirectories).Select(path => (path, File.GetLastWriteTimeUtc(path))).ToArray();
        var created = false;
        var error = await Assert.ThrowsAsync<LiveWorkspaceStartupException>(() => LiveWorkspaceSession.OpenAsync(options, action => action(),
            inputs => { created = true; return new LiveWorkspaceTests.ControlledCoding(inputs); }, TestContext.Current.CancellationToken));
        Assert.Equal(LiveWorkspaceStage.Store, error.Stage); Assert.False(created); Assert.False(error.Data.Contains("LiveProcessId"));
        Assert.False(File.Exists(Path.Combine(repo, ".relate", "workspace.identity")));
        Assert.All(before, file => Assert.Equal(file.Item2, File.GetLastWriteTimeUtc(file.path)));
    }

    [Fact]
    public async Task InvalidSourceRejectsBeforeCodingAndOriginalCleanupAllowsCorrectedStartup()
    {
        using var paths = new LiveWorkspaceTests.Paths(); var repo = Path.Combine(paths.Root, "repository"); await InitializeAsync(repo);
        await WriteMindAsync(repo, "Known rule."); await GitAsync(repo, "add", ".mind");
        await GitAsync(repo, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "commit", "--quiet", "-m", "Known source");
        var file = Path.Combine(repo, ".mind", "Revision", "revision.md"); var original = await File.ReadAllTextAsync(file, TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(file, original.Replace("basis: tool-observed", "basis: invalid", StringComparison.Ordinal), TestContext.Current.CancellationToken);
        var created = false; var options = paths.Options with { WorkspacePath = repo };
        var error = await Assert.ThrowsAsync<LiveWorkspaceStartupException>(() => LiveWorkspaceSession.OpenAsync(options, action => action(),
            inputs => { created = true; return new LiveWorkspaceTests.ControlledCoding(inputs); }, TestContext.Current.CancellationToken));
        Assert.Equal(LiveWorkspaceStage.Store, error.Stage); Assert.False(created);
        Assert.Throws<ArgumentException>(() => Process.GetProcessById(Assert.IsType<int>(error.Data["LiveProcessId"])));
        await File.WriteAllTextAsync(file, original, TestContext.Current.CancellationToken);
        await using var corrected = await LiveWorkspaceSession.OpenAsync(options, action => action(), inputs => new LiveWorkspaceTests.ControlledCoding(inputs), TestContext.Current.CancellationToken);
        Assert.Equal("Known rule.", corrected.Controller.Scene.Rules["r1"].Text);
    }

    [Fact]
    public async Task LinkedWorktreeUsesSameHomeIdentityAndStoreButKeepsItsOwnMind()
    {
        using var paths = new LiveWorkspaceTests.Paths(); var repo = Path.Combine(paths.Root, "repository"); await InitializeAsync(repo);
        await WriteMindAsync(repo, "Known head."); await GitAsync(repo, "add", ".mind");
        await GitAsync(repo, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "commit", "--quiet", "-m", "Known source");
        var linked = Path.Combine(paths.Root, "linked"); await GitAsync(repo, "worktree", "add", "--quiet", "--detach", linked);
        var home = await LiveWorkspaceSession.OpenAsync(paths.Options with { WorkspacePath = repo }, action => action(),
            inputs => new LiveWorkspaceTests.ControlledCoding(inputs), TestContext.Current.CancellationToken);
        await home.DisposeAsync();
        await using var other = await LiveWorkspaceSession.OpenAsync(paths.Options with { WorkspacePath = linked }, action => action(),
            inputs => new LiveWorkspaceTests.ControlledCoding(inputs), TestContext.Current.CancellationToken);
        Assert.Equal(home.Workspace, other.Workspace); Assert.Equal(home.DataDirectory, other.DataDirectory);
        Assert.Equal("Known head.", other.Controller.Scene.Rules["r1"].Text);
        Assert.Equal(2, other.Controller.Scene.Rules["r1"].ImportedOrigins!.Count);
        Assert.Equal(await File.ReadAllBytesAsync(Path.Combine(repo, ".mind", "Revision", "revision.md"), TestContext.Current.CancellationToken),
            await File.ReadAllBytesAsync(Path.Combine(linked, ".mind", "Revision", "revision.md"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task DefaultFreshStartupUsesOnlyItsOwnedGitCheckoutAndNeverCwdAsSource()
    {
        using var paths = new LiveWorkspaceTests.Paths(); var cwd = Environment.CurrentDirectory;
        await using var live = await LiveWorkspaceSession.OpenAsync(paths.Options, action => action(), inputs => new LiveWorkspaceTests.ControlledCoding(inputs), TestContext.Current.CancellationToken);
        Assert.True(Directory.Exists(Path.Combine(live.RunDirectory, "workspace", ".git")));
        Assert.Equal(Path.Combine(live.RunDirectory, "store"), live.DataDirectory);
        Assert.Equal(cwd, Environment.CurrentDirectory); Assert.Empty(live.Controller.Scene.Rules);
        Assert.False(live.RunDirectory.StartsWith(Path.Combine(cwd, ".relate", "store"), StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void WorkspaceSelectionIsExplicitAbsoluteOptionalAndLiveOnly()
    {
        using var paths = new LiveWorkspaceTests.Paths();
        var selected = AppLaunchOptions.Parse(["--live", "--dotnet", paths.Options.DotnetPath, "--workspace", paths.Root]);
        Assert.Equal(paths.Root, selected.Live!.WorkspacePath);
        Assert.Null(AppLaunchOptions.Parse(["--live", "--dotnet", paths.Options.DotnetPath]).Live!.WorkspacePath);
        Assert.Throws<ArgumentException>(() => AppLaunchOptions.Parse(["--live", "--dotnet", paths.Options.DotnetPath, "--workspace", "relative"]));
        Assert.Throws<ArgumentException>(() => AppLaunchOptions.Parse(["--live", "--dotnet", paths.Options.DotnetPath, "--workspace", paths.Root, "--workspace", paths.Root]));
        Assert.Throws<ArgumentException>(() => AppLaunchOptions.Parse(["--workspace", paths.Root]));
    }

    [Fact]
    public async Task WorkspacePickerCreatesADurableRepositoryAndReopensItWithTheSameIdentity()
    {
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        var ct = TestContext.Current.CancellationToken;
        var choice = WorkspaceSelection.New(paths.Root, "Roadmap workspace");
        var options = paths.Options with { WorkspacePath = choice.Checkout, DesktopSelection = choice };
        Assert.False(Path.Exists(choice.Checkout));
        string identity;
        string store;
        await using (var created = await LiveWorkspaceSession.OpenAsync(options, action => action(),
            inputs => new LiveWorkspaceTests.ControlledCoding(inputs), ct))
        {
            Assert.True(created.Status.Ready);
            Assert.Equal("Roadmap workspace", created.ConfiguredWorkspaceName);
            Assert.Equal(4, created.Controller.Scene.Sessions.Count); // Controlled owner records its four fixture starts.
            identity = created.Workspace;
            store = created.DataDirectory;
            Assert.True(Directory.Exists(Path.Combine(choice.Checkout, ".git")));
            Assert.Equal(Path.Combine(choice.Checkout, ".relate", "store"), store);
        }
        Assert.Empty(Directory.EnumerateDirectories(paths.Root, ".constellate-new-*"));
        Assert.Throws<IOException>(() => WorkspaceSelection.New(paths.Root, "Roadmap workspace"));
        await Assert.ThrowsAsync<IOException>(() => LiveWorkspaceSession.OpenAsync(options, action => action(),
            inputs => new LiveWorkspaceTests.ControlledCoding(inputs), ct));

        var existing = await WorkspaceSelection.OpenAsync(choice.Checkout, ct);
        Assert.False(existing.Create);
        await using var reopened = await LiveWorkspaceSession.OpenAsync(options with { WorkspacePath = existing.Checkout, DesktopSelection = existing },
            action => action(), inputs => new LiveWorkspaceTests.ControlledCoding(inputs), ct);
        Assert.True(reopened.Status.Ready);
        Assert.Equal(identity, reopened.Workspace);
        Assert.Equal(store, reopened.DataDirectory);
        Assert.Equal(8, reopened.Controller.Scene.Sessions.Count);
    }

    [Fact]
    public async Task PickerRechecksItsExactGitRootBeforeCreatingWorkspaceState()
    {
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        var parent = Path.Combine(paths.Root, "enclosing");
        var checkout = Path.Combine(parent, "chosen");
        await InitializeAsync(parent);
        await InitializeAsync(checkout);
        var ct = TestContext.Current.CancellationToken;
        var choice = await WorkspaceSelection.OpenAsync(checkout, ct);
        // A checkout disappears after validation. Git can still discover an enclosing repository.
        Directory.Move(Path.Combine(checkout, ".git"), Path.Combine(paths.Root, "held-git-directory"));
        var options = paths.Options with { WorkspacePath = choice.Checkout, DesktopSelection = choice };
        var error = await Assert.ThrowsAsync<LiveWorkspaceStartupException>(() => LiveWorkspaceSession.OpenAsync(options, action => action(),
            inputs => new LiveWorkspaceTests.ControlledCoding(inputs), ct));
        Assert.Equal(LiveWorkspaceStage.Store, error.Stage);
        Assert.False(Path.Exists(Path.Combine(parent, ".relate")));
        Assert.False(Path.Exists(Path.Combine(checkout, ".relate")));
    }

    [Fact]
    public void NewWorkspacePublicationNeverAdoptsOrReplacesAnOccupiedDirectory()
    {
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        var staging = Path.Combine(paths.Root, "stage");
        var destination = Path.Combine(paths.Root, "chosen");
        Constellate.Shared.Platform.Current.CreateFreshDirectory(staging);
        File.WriteAllText(Path.Combine(staging, "owned"), "fixture");
        Assert.Throws<IOException>(() => Constellate.Shared.Platform.Current.CreateFreshDirectory(staging));
        Directory.CreateDirectory(destination);
        Assert.Throws<IOException>(() => Constellate.Shared.Platform.Current.MoveDirectoryWithoutReplacing(staging, destination));
        Assert.Empty(Directory.EnumerateFileSystemEntries(destination));
        Assert.Equal("fixture", File.ReadAllText(Path.Combine(staging, "owned")));
    }

    [Fact]
    public async Task SelectedRepositoryReopensOriginalIdentityHeadAndReceiptsWithFreshOwnedSessions()
    {
        using var paths = new LiveWorkspaceTests.Paths();
        var repo = Path.Combine(paths.Root, "repository"); await InitializeAsync(repo);
        const string exact = "Imported é 🌟.\r\nExact source words.";
        await WriteMindAsync(repo, exact); await GitAsync(repo, "add", ".mind");
        await GitAsync(repo, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "commit", "--quiet", "-m", "Known source");
        var options = paths.Options with { WorkspacePath = repo };
        LiveWorkspaceTests.ControlledCoding? firstCoding = null;
        var first = await LiveWorkspaceSession.OpenAsync(options, action => action(), inputs => firstCoding = new(inputs), TestContext.Current.CancellationToken);
        string workspace; string run; RecordedEvent[] prefix; string[] sessions;
        try
        {
            Assert.True(first.Status.Ready);
            workspace = first.Workspace; run = first.RunDirectory;
            Assert.Equal(Path.Combine(repo, ".relate", "store"), first.DataDirectory);
            var rule = Assert.Single(first.Controller.Scene.Rules).Value;
            Assert.Equal(exact, rule.Text); Assert.Equal("r1", first.Controller.Scene.Heads["rule"]);
            Assert.Empty(first.Controller.Scene.Words); Assert.Empty(first.Controller.Scene.Deliveries);
            Assert.All(first.Controller.Document.Events, observed => Assert.Equal(SceneKind.SessionStarted, observed.Kind));
            prefix = first.Controller.Document.Records.ToArray(); sessions = firstCoding!.Inputs.Scopes.Values.Select(scope => scope.Session).ToArray();
            first.Controller.ShowMoment(StoryMoment.Waiting);
            Assert.Empty(first.Controller.Scene.Rules); // Historical canonical view has no fabricated import events.
            first.Controller.ReturnToLive(); Assert.Equal(exact, first.Controller.Scene.Rules["r1"].Text);
        }
        finally { await first.DisposeAsync(); }
        Assert.Throws<ArgumentException>(() => Process.GetProcessById(first.ProcessId));
        LiveWorkspaceTests.ControlledCoding? secondCoding = null;
        await using var second = await LiveWorkspaceSession.OpenAsync(options, action => action(), inputs => secondCoding = new(inputs), TestContext.Current.CancellationToken);
        Assert.Equal(workspace, second.Workspace); Assert.NotEqual(run, second.RunDirectory);
        Assert.Equal(exact, second.Controller.Scene.Rules["r1"].Text);
        Assert.Equal(8, second.Controller.Scene.Sessions.Count);
        Assert.All(sessions, id => Assert.NotNull(second.Controller.Scene.Sessions[id].Ended));
        Assert.Empty(sessions.Intersect(secondCoding!.Inputs.Scopes.Values.Select(scope => scope.Session)));
        Assert.Equal(prefix.Select(record => record.Receipt), second.Controller.Document.Records.Take(prefix.Length).Select(record => record.Receipt));
        Assert.Equal(12, second.Controller.Document.LastSequence);
        AssertCanonicalPrefix(WithCloseReceipts(first, firstCoding!), second);
        AssertFreshContexts(first, firstCoding!, second, secondCoding!);
        await AssertFreshHostRejectsPreviousBearerAsync(firstCoding!.Inputs, secondCoding!.Inputs, TestContext.Current.CancellationToken);
        Assert.True(await second.RefreshAsync(TestContext.Current.CancellationToken));
        Assert.Equal(12, second.Controller.Document.LastSequence); // Discovery authenticates but fabricates no delivery or turn.
        Assert.False((await second.SendAsync("No fabricated pending composer choice", TestContext.Current.CancellationToken)).Saved);
    }

    internal static async Task InitializeAsync(string repo)
    {
        Directory.CreateDirectory(repo); var template = Path.Combine(repo, "empty-template"); Directory.CreateDirectory(template);
        await GitAsync(repo, "init", "--quiet", "--initial-branch=main", "--template=" + template);
    }

    internal static async Task WriteMindAsync(string repo, string text)
    {
        var root = Path.Combine(repo, ".mind"); Directory.CreateDirectory(Path.Combine(root, "Decision")); Directory.CreateDirectory(Path.Combine(root, "Revision"));
        await File.WriteAllTextAsync(Path.Combine(root, ".gitignore"), ".cypherlite/\n.cypherlite.writer\n*.lock\n", new UTF8Encoding(false));
        await File.WriteAllTextAsync(Path.Combine(root, "Decision", "rule.md"), "---\ntype: Decision\nname: rule\nkey: rule\nscope: workspace\nHEAD:\n  - \"[[Revision/revision]]\"\n---\n", new UTF8Encoding(false));
        var value = text.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal)
            .Replace("\r", "\\r", StringComparison.Ordinal).Replace("\n", "\\n", StringComparison.Ordinal);
        await File.WriteAllTextAsync(Path.Combine(root, "Revision", "revision.md"),
            "---\ntype: Revision\nname: revision\nid: r1\nbasis: tool-observed\nstate: approved\nat:\n  __type: datetime\n  value: 2026-11-16T12:00:00+02:00\ntext: \"" + value + "\"\n---\n", new UTF8Encoding(false));
    }

    internal static async Task GitAsync(string repo, params string[] args)
    {
        var start = new ProcessStartInfo("git") { WorkingDirectory = repo, UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var key in start.Environment.Keys.Where(key => key.StartsWith("GIT_", StringComparison.OrdinalIgnoreCase)).ToArray()) start.Environment.Remove(key);
        start.Environment["GIT_CONFIG_NOSYSTEM"] = "1"; start.Environment["GIT_CONFIG_GLOBAL"] = OperatingSystem.IsWindows() ? "NUL" : "/dev/null";
        var fixtureOptions = OperatingSystem.IsWindows() ? new[] { "-c", "core.longpaths=true" } : [];
        foreach (var arg in new[] { "--no-optional-locks", "-c", "core.fsmonitor=false" }.Concat(fixtureOptions).Concat(args)) start.ArgumentList.Add(arg);
        var verb = args.FirstOrDefault(arg => arg is "init" or "add" or "commit" or "worktree" or "diff") ?? "other";
        using var child = Process.Start(start) ?? throw new IOException("owned_git_fixture_unavailable");
        var stdout = child.StandardOutput.ReadToEndAsync(); var stderr = child.StandardError.ReadToEndAsync();
        var ct = TestContext.Current.CancellationToken;
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var timer = Stopwatch.StartNew();
        deadline.CancelAfter(TimeSpan.FromSeconds(10));
        OperationCanceledException? timeout = null;
        try
        {
            await child.WaitForExitAsync(deadline.Token);
        }
        catch (OperationCanceledException error) when (!ct.IsCancellationRequested) { timer.Stop(); timeout = error; }
        finally { if (!child.HasExited) child.Kill(entireProcessTree: true); await child.WaitForExitAsync(); await Task.WhenAll(stdout, stderr); }

        if (timeout is not null)
        {
            var elapsedMilliseconds = timer.ElapsedMilliseconds;
            var diagnostic = await SaveGitFixtureDiagnosticAsync(verb, "deadline", null, "timeout", elapsedMilliseconds, await stdout, await stderr);
            throw new TimeoutException($"owned_git_fixture_timeout verb={verb} elapsed_ms={elapsedMilliseconds} diagnostic={diagnostic}", timeout);
        }
        if (child.ExitCode == 0) return;

        var stderrText = await stderr;
        var category = stderrText.Contains("index.lock", StringComparison.OrdinalIgnoreCase) ? "index_lock"
            : stderrText.Contains("Permission denied", StringComparison.OrdinalIgnoreCase) || stderrText.Contains("Access is denied", StringComparison.OrdinalIgnoreCase) ? "access_denied"
            : stderrText.Contains("Filename too long", StringComparison.OrdinalIgnoreCase) ? "path_length"
            : stderrText.Contains("dubious ownership", StringComparison.OrdinalIgnoreCase) ? "ownership"
            : stderrText.Contains("ignored", StringComparison.OrdinalIgnoreCase) ? "ignored_path"
            : stderrText.Contains("unable to index", StringComparison.OrdinalIgnoreCase) || stderrText.Contains("adding files failed", StringComparison.OrdinalIgnoreCase) ? "index_failure"
            : "unclassified";
        var receipt = await SaveGitFixtureDiagnosticAsync(verb, "nonzero", child.ExitCode, category, timer.ElapsedMilliseconds, await stdout, stderrText);
        Assert.Fail($"owned_git_fixture_failed verb={verb} exit={child.ExitCode} status=nonzero category={category} diagnostic={receipt}");
    }

    private static async Task<string> SaveGitFixtureDiagnosticAsync(string verb, string status, int? exit, string category,
        long elapsedMilliseconds, string stdout, string stderr)
    {
        var diagnostic = Guid.NewGuid().ToString("N");
        try
        {
            // Raw diagnostics stay in the ignored controlled-fixture output.
            var directory = Path.Combine(AppContext.BaseDirectory, "GitFixtureDiagnostics", diagnostic);
            Directory.CreateDirectory(directory);
            await File.WriteAllTextAsync(Path.Combine(directory, "stdout.log"), stdout, CancellationToken.None);
            await File.WriteAllTextAsync(Path.Combine(directory, "stderr.log"), stderr, CancellationToken.None);
            await File.WriteAllTextAsync(Path.Combine(directory, "status.json"),
                JsonSerializer.Serialize(new { verb, exit, status, category, elapsedMilliseconds }), CancellationToken.None);
            return diagnostic;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return "unavailable"; }
    }
}
