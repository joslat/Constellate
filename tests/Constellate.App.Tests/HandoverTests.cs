using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Constellate.Mind.Host;
using Constellate.Recorder.Ahp;
using Constellate.Recorder.Hooks;
using Xunit;

namespace Constellate.App.Tests;

public sealed partial class HandoverTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private const string ExactNote = "  Controlled receipt only: read the context and scoped rules. é 🌟\r\nKeep these exact spaces.  ";

    [Fact]
    public void HandoverCodingConfigurationIsExplicitSeparateAndDoesNotChangeSourceHarness()
    {
        using var paths = new LiveWorkspaceTests.Paths();
        var options = AppLaunchOptions.Parse(["--live", "--dotnet", paths.Options.DotnetPath, "--handover-claude-executable", paths.Options.DotnetPath, "--handover-file-tools"]);
        Assert.Equal(HarnessId.Copilot, options.Live!.Harness);
        Assert.Equal(paths.Options.DotnetPath, options.Live.HandoverClaudeExecutablePath);
        Assert.True(options.Live.HandoverFileTools);
        Assert.Null(options.Live.ClaudeExecutablePath); Assert.Null(options.Live.ClaudeAllowanceExecutablePath);
        var accountOnly = AppLaunchOptions.Parse(["--live", "--dotnet", paths.Options.DotnetPath, "--claude-allowance-executable", paths.Options.DotnetPath]);
        Assert.Null(accountOnly.Live!.HandoverClaudeExecutablePath);
        Assert.False(accountOnly.Live.HandoverFileTools);
        Assert.Throws<ArgumentException>(() => AppLaunchOptions.Parse(["--live", "--dotnet", paths.Options.DotnetPath, "--handover-file-tools"]));
        Assert.Throws<ArgumentException>(() => AppLaunchOptions.Parse(["--live", "--dotnet", paths.Options.DotnetPath, "--handover-claude-executable", "relative"]));
        Assert.Throws<ArgumentException>(() => AppLaunchOptions.Parse(["--live", "--dotnet", paths.Options.DotnetPath, "--harness", "claude-code", "--claude-executable", paths.Options.DotnetPath, "--handover-claude-executable", paths.Options.DotnetPath]));
    }

    [Fact]
    public async Task EditablePreviewConsumesNoCaptureOrRecipientAndExplicitStartUsesSelectedGitAndExactNote()
    {
        var actualPreparations = 0;
        await using var fixture = await Fixture.Open(prepare: async input =>
        {
            // Exercise unchanged production C21 configuration validation/writes, never Execute.
            await using var prepared = await ClaudeHandoffRun.PrepareAsync(input.Options, Ct);
            Assert.True(Directory.Exists(prepared.PrivateDirectory)); actualPreparations++;
        });
        var owner = fixture.Owner; var originalCount = owner.Controller.Scene.Sessions.Count;
        var first = await owner.PreviewHandoverAsync(Ct); var second = await owner.PreviewHandoverAsync(Ct);
        Assert.NotNull(first.Git); Assert.Equal(fixture.Repo, first.Checkout); Assert.Equal(first.Git.Commit, second.Git!.Commit);
        Assert.Equal("Not started", owner.HandoverStatus.Stage); Assert.Equal(0, fixture.Preparations);
        Assert.Equal(originalCount, owner.Controller.Scene.Sessions.Count);
        Assert.DoesNotContain(owner.Controller.Document.Events, observed => observed.Kind == SceneKind.HandoffRequested);
        var source = owner.HandoverSourceSessions[0];
        var original = owner.StartHandoverAsync(source, ExactNote, false, Ct);
        Assert.Same(original, owner.StartHandoverAsync(source, ExactNote, false, Ct));
        var result = await original;
        Assert.True(result.Confirmed, result.Message); Assert.Equal(1, fixture.Preparations); Assert.Equal(1, fixture.Recipient!.Executions);
        Assert.Equal(1, actualPreparations);
        Assert.Equal(ExactNote, result.Attempt!.Details.GetProperty("note").GetString());
        Assert.Equal(owner.ConfiguredTaskGoal, result.Attempt.Details.GetProperty("goal").GetString());
        Assert.Equal(first.Git.Commit, result.Attempt.Details.GetProperty("Git").GetProperty("commit").GetString());
        Assert.Equal(fixture.Repo, fixture.Recipient.Input.Checkout);
        Assert.Single(result.Recipient!.Observation!.RequiredKeys); Assert.Single(result.Recipient.Observation.Reads);
        Assert.Equal("Exact controlled source rule.", result.Recipient.Observation.Reads[0].Packet.Includes[0].Text);
        var records = owner.Controller.Document.Records;
        Assert.Single(records, record => record.Event.Kind == SceneKind.HandoffRequested);
        Assert.Single(records, record => record.Event.Kind == SceneKind.SessionContinued);
        Assert.Null(owner.Controller.Scene.Sessions[source].Ended);
        Assert.NotNull(owner.Controller.Scene.Sessions[result.Attempt.RecipientSession].Ended);
        await Assert.ThrowsAsync<InvalidOperationException>(() => owner.StartHandoverAsync(source, "replacement", false, Ct));
        await Assert.ThrowsAsync<InvalidOperationException>(() => owner.GenerateBaselineOnceAsync(Ct));
        Assert.False(File.Exists(Path.Combine(fixture.Repo, "ImportBatch.cs")));
        await fixture.AssertGitUnchanged(first.Git.Commit);
    }

    [Fact]
    public async Task LostAuthorizationAcknowledgementRetriesSameActionWithoutReplacingRecipientOrOriginalExecute()
    {
        var receipts = new List<RecordedEvent>(); var attempts = new List<HandoffAttempt>();
        await using var fixture = await Fixture.Open(authorize: async (service, attempt, ct) =>
        {
            attempts.Add(attempt); var saved = await service.AuthorizeAsync(attempt, ct); receipts.Add(saved);
            if (receipts.Count == 1) throw new IOException("controlled acknowledgement loss");
            return saved;
        });
        var owner = fixture.Owner; var source = owner.HandoverSourceSessions[0];
        var failed = await owner.StartHandoverAsync(source, ExactNote, false, Ct);
        Assert.False(failed.Confirmed); Assert.True(failed.CanRetry); Assert.Equal(0, fixture.Recipient!.Executions);
        await Assert.ThrowsAsync<InvalidOperationException>(() => owner.StartHandoverAsync(source, "changed", true, Ct));
        var confirmed = await owner.RetryHandoverAcknowledgementAsync(Ct);
        Assert.True(confirmed.Confirmed, confirmed.Message); Assert.Same(attempts[0], attempts[1]);
        Assert.Equal(JsonSerializer.Serialize(receipts[0], SceneEventJson.Options), JsonSerializer.Serialize(receipts[1], SceneEventJson.Options));
        Assert.Equal(1, fixture.Preparations); Assert.Equal(1, fixture.Recipient.Executions);
        Assert.Equal(ExactNote, confirmed.Attempt!.Details.GetProperty("note").GetString());
    }

    [Fact]
    public async Task DirtyPreviewDoesNotGiveConsentAndExplicitOverridePreservesDirtyStatus()
    {
        await using var fixture = await Fixture.Open();
        await File.WriteAllTextAsync(Path.Combine(fixture.Repo, "untracked.txt"), "controlled dirty bytes", Ct);
        var preview = await fixture.Owner.PreviewHandoverAsync(Ct); Assert.True(preview.Git!.Dirty);
        var result = await fixture.Owner.StartHandoverAsync(fixture.Owner.HandoverSourceSessions[0], ExactNote, true, Ct);
        Assert.True(result.Confirmed, result.Message);
        Assert.True(result.Attempt!.Details.GetProperty("Git").GetProperty("dirty").GetBoolean());
        Assert.True(result.Attempt.Details.GetProperty("Git").GetProperty("dirtyOverride").GetBoolean());
        Assert.Equal("controlled dirty bytes", await File.ReadAllTextAsync(Path.Combine(fixture.Repo, "untracked.txt"), Ct));
    }

    [Fact]
    public async Task DirtyWithoutConsentRefusesBeforeAnyRecipientAndNeverSilentlyCommits()
    {
        await using var fixture = await Fixture.Open();
        await File.WriteAllTextAsync(Path.Combine(fixture.Repo, "untracked.txt"), "controlled dirty bytes", Ct);
        Assert.True((await fixture.Owner.PreviewHandoverAsync(Ct)).Git!.Dirty);
        var result = await fixture.Owner.StartHandoverAsync(fixture.Owner.HandoverSourceSessions[0], ExactNote, false, Ct);
        Assert.False(result.Confirmed); Assert.False(result.CanRetry); Assert.Equal(0, fixture.Preparations);
        Assert.DoesNotContain(fixture.Owner.Controller.Document.Events, observed => observed.Kind == SceneKind.HandoffRequested);
        Assert.True(File.Exists(Path.Combine(fixture.Repo, "untracked.txt")));
    }

    [Fact]
    public async Task GitDriftAfterPreparationRefusesAdmissionWithoutExecutingRecipient()
    {
        await using var fixture = await Fixture.Open(prepare: async input =>
            await File.WriteAllTextAsync(Path.Combine(input.Checkout, "drift.txt"), "controlled drift", Ct));
        var result = await fixture.Owner.StartHandoverAsync(fixture.Owner.HandoverSourceSessions[0], ExactNote, false, Ct);
        Assert.False(result.Confirmed); Assert.Equal("Admitting", result.Stage); Assert.False(result.CanRetry);
        Assert.Equal(0, fixture.Recipient!.Executions);
    }

    [Fact]
    public async Task DefaultUnbornWorkspaceExplainsPrerequisiteAndDoesNotSelectItsPrivateCodingFixture()
    {
        await using var fixture = await Fixture.Open(selected: false);
        var preview = await fixture.Owner.PreviewHandoverAsync(Ct);
        Assert.Null(preview.Git); Assert.Contains("committed named branch", preview.Unavailable);
        Assert.Equal(Path.Combine(fixture.Owner.RunDirectory, "workspace"), preview.Checkout);
        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Owner.StartHandoverAsync(fixture.Owner.HandoverSourceSessions[0], ExactNote, false, Ct));
        Assert.Equal(0, fixture.Preparations);
    }

    [Theory]
    [InlineData("branch")]
    [InlineData("commit")]
    [InlineData("status")]
    public async Task ReviewedPreviewDriftRefusesBeforeCaptureAuthorizationOrRecipient(string drift)
    {
        await using var fixture = await Fixture.Open();
        if (drift == "branch") await SelectedWorkspaceTests.GitAsync(fixture.Repo, "switch", "-c", "controlled-other-branch");
        else
        {
            await File.WriteAllTextAsync(Path.Combine(fixture.Repo, "drift.txt"), "controlled preview drift", Ct);
            if (drift == "commit")
            {
                await SelectedWorkspaceTests.GitAsync(fixture.Repo, "add", "drift.txt");
                await SelectedWorkspaceTests.GitAsync(fixture.Repo, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "commit", "--quiet", "-m", "Controlled drift");
            }
        }
        var result = await fixture.Owner.StartHandoverAsync(fixture.Owner.HandoverSourceSessions[0], ExactNote, true, Ct);
        Assert.False(result.Confirmed); Assert.Equal("Reviewing", result.Stage); Assert.Null(result.Attempt);
        Assert.Equal(0, fixture.Preparations);
        Assert.DoesNotContain(fixture.Owner.Controller.Document.Events, observed => observed.Kind == SceneKind.HandoffRequested);
    }

    [Fact]
    public async Task DirtyFileSetChangedBetweenReviewValidationAndCaptureIsNotAuthorized()
    {
        // Bound to the owned fixture before its explicit Start invokes this callback.
        string? serviceCheckout = null;
        await using var fixture = await Fixture.Open(capture: async (service, source, note, dirty, ct) =>
        {
            File.Delete(Path.Combine(serviceCheckout!, "dirty-a.txt"));
            await File.WriteAllTextAsync(Path.Combine(serviceCheckout!, "dirty-b.txt"), "controlled set B", ct);
            return await service.CaptureAsync(source, note, dirty, ct);
        });
        serviceCheckout = fixture.Repo;
        await File.WriteAllTextAsync(Path.Combine(fixture.Repo, "dirty-a.txt"), "controlled set A", Ct);
        Assert.True((await fixture.Owner.PreviewHandoverAsync(Ct)).Git!.Dirty);
        var result = await fixture.Owner.StartHandoverAsync(fixture.Owner.HandoverSourceSessions[0], ExactNote, true, Ct);
        Assert.False(result.Confirmed, "Changed dirty set admitted; preparations=" + fixture.Preparations);
        Assert.NotNull(result.Attempt); Assert.Equal(0, fixture.Preparations);
        Assert.DoesNotContain(fixture.Owner.Controller.Document.Events, observed => observed.Kind == SceneKind.HandoffRequested);
    }

    [Fact]
    public async Task CancellationAndCloseJoinOriginalUncooperativePreparationAndCannotPublishLateSuccess()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var fixture = await Fixture.Open(prepare: async _ => { entered.SetResult(); await release.Task; });
        using var cancellation = new CancellationTokenSource();
        var original = fixture.Owner.StartHandoverAsync(fixture.Owner.HandoverSourceSessions[0], ExactNote, false, cancellation.Token);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(15), Ct); cancellation.Cancel();
        var closing = fixture.Owner.DisposeAsync().AsTask(); Assert.False(closing.IsCompleted);
        release.SetResult(); await Assert.ThrowsAnyAsync<OperationCanceledException>(() => original); await closing;
        Assert.True(fixture.Owner.HandoverStatus.Cancelled); Assert.False(fixture.Owner.HandoverStatus.Confirmed);
        Assert.Equal(0, fixture.Recipient!.Executions); Assert.Equal(1, fixture.Recipient.Closes); Assert.Equal(1, fixture.Coding.Closes);
    }

    [Fact]
    public async Task LostConfirmationAcknowledgementRetriesTheSameObservedRefsAndNeverExecutesAgain()
    {
        var receipts = new List<RecordedEvent>(); var refs = new List<string>();
        await using var fixture = await Fixture.Open(confirm: async (service, attempt, context, packets, ct) =>
        {
            refs.Add(context + JsonSerializer.Serialize(packets, SceneEventJson.Options));
            var saved = await service.ConfirmNativeReadsAsync(attempt, context, packets, ct); receipts.Add(saved);
            if (receipts.Count == 1) throw new IOException("controlled confirmation acknowledgement loss");
            return saved;
        });
        var failed = await fixture.Owner.StartHandoverAsync(fixture.Owner.HandoverSourceSessions[0], ExactNote, false, Ct);
        Assert.False(failed.Confirmed); Assert.True(failed.CanRetry); Assert.Equal("Confirming", failed.Stage);
        var result = await fixture.Owner.RetryHandoverAcknowledgementAsync(Ct);
        Assert.True(result.Confirmed, result.Message); Assert.Equal(refs[0], refs[1]);
        Assert.Equal(JsonSerializer.Serialize(receipts[0], SceneEventJson.Options), JsonSerializer.Serialize(receipts[1], SceneEventJson.Options));
        Assert.Equal(1, fixture.Recipient!.Executions);
    }

    [Fact]
    public async Task LateControlledRecipientSuccessAfterCallerCancellationIsJoinedAndCannotPublishConfirmation()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var fixture = await Fixture.Open(beforeReturn: async () => { entered.SetResult(); await release.Task; });
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var original = fixture.Owner.StartHandoverAsync(fixture.Owner.HandoverSourceSessions[0], ExactNote, false, cancellation.Token);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(30), Ct); cancellation.Cancel();
        var close = fixture.Owner.DisposeAsync().AsTask(); Assert.False(close.IsCompleted); release.SetResult();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => original); await close;
        Assert.False(fixture.Owner.HandoverStatus.Confirmed); Assert.True(fixture.Owner.HandoverStatus.Cancelled);
        Assert.Equal(1, fixture.Recipient!.Executions); Assert.Equal(1, fixture.Recipient.Closes);
    }

    [AvaloniaFact]
    public async Task HeadlessSheetUsesExplicitStartAndHistoryRemainsReadOnlyWithAppliedSequenceFences()
    {
        await using var fixture = await Fixture.Open(dispatch: action => Dispatcher.UIThread.Post(action));
        var window = new MainWindow(fixture.Owner); window.Show(); Settle();
        try
        {
            Assert.Equal(MainWindow.ShowSummaryLabel, Find<Button>(window, "ShowConnections").Content);
            Assert.True(Find<Button>(window, "ReviewHandover").IsEffectivelyVisible);
            Find<Button>(window, "ReviewHandover").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Contains("Reviewing hand-over options", Find<TextBlock>(window, "HandoverOperationStatus").Text, StringComparison.Ordinal);
            Assert.DoesNotContain("Hand-over in progress", Find<TextBlock>(window, "HandoverOperationStatus").Text, StringComparison.Ordinal);
            Assert.Equal(0, fixture.Preparations);
            await window.ActionCompletion; Settle();
            Assert.Equal(0, fixture.Preparations); Assert.True(Find<Button>(window, "StartHandover").IsEnabled);
            Assert.NotEmpty(Find<ComboBox>(window, "HandoverSource").Items); Assert.True(Find<ComboBox>(window, "HandoverSource").IsEnabled);
            Assert.False(Find<CheckBox>(window, "HandoverAllowDirty").IsChecked);
            Find<TextBox>(window, "HandoverNote").Text = ExactNote; Settle();
            Click(window, "ReviewHandover"); await window.ActionCompletion; Settle();
            Assert.Equal(ExactNote, Find<TextBox>(window, "HandoverNote").Text);
            var labels = Labels(window);
            Assert.Contains(labels, value => value.Contains("Selected repository", StringComparison.Ordinal));
            Assert.Contains(labels, value => value.Contains("private role fixtures", StringComparison.Ordinal));
            Assert.Contains(labels, value => value.Contains("Configured destination", StringComparison.Ordinal));
            Assert.Contains(labels, value => value.Contains("Private raw logs may contain prompt and reply text", StringComparison.Ordinal));
            var initialStatus = Find<TextBlock>(window, "HandoverOperationStatus").Text;
            AssertFixedActions(window);
            SaveFrame(window, "d7-controlled-real-host-preview.png");
            ScrollSheet(window); SaveFrame(window, "d7-controlled-real-host-preview-action.png");
            AssertFixedActions(window);
            Click(window, "StartHandover"); await window.ActionCompletion; Settle();
            Assert.True(fixture.Owner.HandoverStatus.Confirmed, fixture.Owner.HandoverStatus.Message);
            Assert.Equal(ExactNote, fixture.Owner.HandoverStatus.Attempt!.Details.GetProperty("note").GetString());
            Assert.False(Find<Button>(window, "StartHandover").IsEnabled);
            Assert.NotEqual(initialStatus, Find<TextBlock>(window, "HandoverOperationStatus").Text);
            Assert.Contains("keys", Find<TextBlock>(window, "HandoverOperationStatus").Text);
            Assert.Contains("end observed", Find<TextBlock>(window, "HandoverOperationStatus").Text);
            AssertFixedActions(window);
            SaveFrame(window, "d7-controlled-real-host-confirmed.png");
            ScrollSheet(window); SaveFrame(window, "d7-controlled-real-host-confirmed-action.png");
            var document = fixture.Owner.Controller.Document; var request = document.Records.Single(record => record.Event.Kind == SceneKind.HandoffRequested);
            var start = document.Records.Single(record => record.Event.Session == fixture.Owner.HandoverStatus.Attempt.RecipientSession && record.Event.Kind == SceneKind.SessionStarted);
            var context = document.Records.Single(record => record.Event.Payload.TryGetProperty("tool", out var tool) && tool.GetString() == "read_handover");
            var end = document.Records.Single(record => record.Event.Session == fixture.Owner.HandoverStatus.Attempt.RecipientSession && record.Event.Kind == SceneKind.SessionEnded);
            Assert.Empty(document.At(request.Event.Seq - 1).Handovers);
            Assert.Single(document.At(request.Event.Seq).Handovers);
            Assert.DoesNotContain(start.Event.Session!, document.At(request.Event.Seq).Sessions.Keys);
            Assert.NotNull(document.At(context.Event.Seq).Handovers.Values.Single().ContextSourceId);
            Assert.Null(document.At(context.Event.Seq).Handovers.Values.Single().ConfirmedAt);
            Assert.NotNull(document.At(document.LastSequence).Sessions[end.Event.Session!].Ended);
            Assert.NotNull(document.At(document.LastSequence).Handovers.Values.Single().ConfirmedAt);
            var raw = ReplayDocument.FromRecordedEvents(document.Records.Select(record => record.Event.Payload.TryGetProperty("handoverProtocol", out _)
                ? record with { Metadata = record.Metadata with { Projection = ProjectionDisposition.RawOnly } } : record).ToArray());
            Assert.Empty(raw.At(raw.LastSequence).Handovers);
            Assert.Empty(ReplayDocument.FromAuthoredLines(document.Events.Select(SceneEventJson.Serialize)).At(document.LastSequence).Handovers);
            Click(window, "CloseHandover");
            var canvas = Find<WorkspaceCanvas>(window, "WorkspaceCanvas");
            Assert.True(canvas.IsEffectivelyVisible);
            var recipientPoint = canvas.PositionOf(start.Event.Session!); var markPoint = canvas.PositionOf(fixture.Owner.HandoverStatus.Attempt.Id);
            Assert.NotNull(recipientPoint); Assert.NotNull(markPoint); Assert.NotEqual(recipientPoint, markPoint);
            Assert.InRange(recipientPoint.Value.X, 40, canvas.Bounds.Width - 40);
            Assert.InRange(markPoint.Value.X, 10, canvas.Bounds.Width - 10);
            Pointer(fixture.Owner.HandoverStatus.Attempt.Id); Assert.Equal(fixture.Owner.HandoverStatus.Attempt.Id, fixture.Owner.Controller.Selection);
            Pointer(start.Event.Session!); Assert.Equal(start.Event.Session, fixture.Owner.Controller.Selection);
            SaveFrame(window, "d7-controlled-observed-handover-trail.png");
            Click(window, "ReviewHandover"); await window.ActionCompletion; Settle();
            fixture.Owner.Controller.Seek(request.Event.Seq); Settle();
            Assert.Empty(Named<Button>(window, "StartHandover")); Assert.NotEmpty(Named<TextBox>(window, "RecordedHandoverNote"));
            SaveFrame(window, "d7-controlled-history-read-only.png");
            await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Owner.StartHandoverAsync(request.Event.Session!, ExactNote, false, Ct));

            void Pointer(string id)
            {
                var point = canvas.TranslatePoint(canvas.PositionOf(id)!.Value, window)!.Value;
                window.MouseMove(point); window.MouseDown(point, MouseButton.Left); window.MouseUp(point, MouseButton.Left); Settle();
            }
        }
        finally { window.Close(); Settle(); await window.ConnectionShutdown; }
    }

    [AvaloniaFact]
    public async Task PreviewWaitsForSourceReceiptsBeforeOfferingStart()
    {
        await using var fixture = await Fixture.Open(dispatch: action => Dispatcher.UIThread.Post(action));
        fixture.Coding.ObservationPending = true;
        var window = new MainWindow(fixture.Owner);
        window.Show();
        Settle();
        try
        {
            Click(window, "ReviewHandover");
            await window.ActionCompletion;
            Settle();

            var start = Find<Button>(window, "StartHandover");
            Assert.False(start.IsEnabled);
            var readiness = Find<TextBlock>(window, "HandoverSourceReadiness");
            Assert.DoesNotContain(readiness, Find<ScrollViewer>(window, "HandoverBody").GetLogicalDescendants());
            ScrollSheet(window);
            Assert.True(readiness.IsEffectivelyVisible);
            AssertFixedActions(window);
            Assert.Contains("Configured destination · fresh session on Start.", Labels(window));
            var previewSequence = fixture.Owner.Controller.Document.LastSequence;

            fixture.Coding.ObservationPending = false;
            Click(window, "RefreshHandoverPreview");
            await window.ActionCompletion;
            Settle();

            Assert.True(start.IsEnabled);
            Assert.False(readiness.IsEffectivelyVisible);
            Click(window, "CloseHandover");
            Assert.Equal(0, fixture.Preparations);
            Assert.Null(fixture.Owner.HandoverStatus.Attempt);
            Assert.Equal(previewSequence, fixture.Owner.Controller.Document.LastSequence);
            Assert.DoesNotContain(fixture.Owner.Controller.Document.Records, record => record.Event.Kind == SceneKind.HandoffRequested);
        }
        finally { window.Close(); Settle(); await window.ConnectionShutdown; }
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ImmediateEditorChangesSurviveRefreshAndStartWithoutDispatcherDrain(bool refreshFirst)
    {
        await using var fixture = await Fixture.Open(dispatch: action => Dispatcher.UIThread.Post(action));
        var window = new MainWindow(fixture.Owner); window.Show(); Settle();
        try
        {
            Click(window, "ReviewHandover"); await window.ActionCompletion; Settle();
            if (refreshFirst)
            {
                Find<TextBox>(window, "HandoverNote").Text = ExactNote;
                Find<Button>(window, "RefreshHandoverPreview").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                await window.ActionCompletion; Settle();
                Assert.Equal(ExactNote, Find<TextBox>(window, "HandoverNote").Text);
            }
            var exact = ExactNote + "\r\n  Final immediate edit Ω.  ";
            Find<TextBox>(window, "HandoverNote").Text = exact;
            Find<Button>(window, "StartHandover").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await window.ActionCompletion; Settle();
            Assert.True(fixture.Owner.HandoverStatus.Confirmed, fixture.Owner.HandoverStatus.Message);
            var persisted = fixture.Owner.Controller.Document.Records.Single(record => record.Event.Kind == SceneKind.HandoffRequested);
            Assert.Equal(exact, persisted.Event.Payload.GetProperty("Handoff").GetProperty("note").GetString());
        }
        finally { window.Close(); Settle(); await window.ConnectionShutdown; }
    }

    private static IEnumerable<T> Named<T>(Window window, string name) where T : Control => window.GetLogicalDescendants().OfType<T>().Where(control => control.Name == name);
    private static T Find<T>(Window window, string name) where T : Control => Named<T>(window, name).Single();
    private static string[] Labels(Window window) => window.GetLogicalDescendants().OfType<TextBlock>().Select(control => control.Text ?? "").ToArray();
    private static void Click(Window window, string name) { Find<Button>(window, name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); }
    private static void Settle() => Dispatcher.UIThread.RunJobs();
    private static void AssertFixedActions(Window window)
    {
        var body = Find<ScrollViewer>(window, "HandoverBody");
        var bodyBottom = body.TranslatePoint(default, window)!.Value.Y + body.Bounds.Height;
        foreach (var name in new[] { "StartHandover", "CloseHandover" })
        {
            var button = Find<Button>(window, name); var top = button.TranslatePoint(default, window)!.Value;
            Assert.True(button.IsVisible); Assert.True(top.Y >= bodyBottom);
            Assert.True(top.Y + button.Bounds.Height <= window.ClientSize.Height);
        }
        var status = Find<TextBlock>(window, "HandoverOperationStatus");
        Assert.True(status.TranslatePoint(default, window)!.Value.Y + status.Bounds.Height <= body.TranslatePoint(default, window)!.Value.Y);
    }
    private static void ScrollSheet(Window window)
    { var scroll = Find<ScrollViewer>(window, "HandoverBody"); scroll.Offset = new Avalonia.Vector(0, scroll.Extent.Height); Settle(); }
    private static void SaveFrame(Window window, string name)
    {
        Settle(); using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame);
        var directory = Path.Combine(AppContext.BaseDirectory, "Rendered"); Directory.CreateDirectory(directory);
        frame.Save(Path.Combine(directory, name), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }

    private sealed class Fixture : IAsyncDisposable
    {
        private readonly LiveWorkspaceTests.Paths paths = new(shortPath: true);
        internal string Repo => Path.Combine(paths.Root, "selected");
        internal LiveWorkspaceSession Owner { get; private set; } = null!;
        internal LiveWorkspaceTests.ControlledCoding Coding { get; private set; } = null!;
        internal ControlledRecipient? Recipient { get; private set; }
        internal int Preparations { get; private set; }
        internal static async Task<Fixture> Open(bool selected = true, Func<HandoverRecipientInputs, Task>? prepare = null,
            Func<HandoffService, HandoffAttempt, CancellationToken, Task<RecordedEvent>>? authorize = null, Action<Action>? dispatch = null,
            Func<HandoffService, HandoffAttempt, string, IReadOnlyList<HandoffPacket>, CancellationToken, Task<RecordedEvent>>? confirm = null,
            Func<Task>? beforeReturn = null,
            Func<HandoffService, string, string, bool, CancellationToken, Task<HandoffAttempt>>? capture = null,
            bool fileTools = false, Func<HandoverRecipientInputs, CancellationToken, Task>? observeBeforeEnd = null)
        {
            var fixture = new Fixture();
            try
            {
                if (selected)
                {
                    Directory.CreateDirectory(fixture.Repo); await SelectedWorkspaceTests.GitAsync(fixture.Repo, "init", "--quiet", "--initial-branch=main");
                    await SelectedWorkspaceTests.WriteMindAsync(fixture.Repo, "Exact controlled source rule."); await SelectedWorkspaceTests.GitAsync(fixture.Repo, "add", ".mind");
                    await SelectedWorkspaceTests.GitAsync(fixture.Repo, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "commit", "--quiet", "-m", "Controlled handover source");
                }
                var options = fixture.paths.Options with { WorkspacePath = selected ? fixture.Repo : null, HandoverClaudeExecutablePath = fixture.paths.Options.DotnetPath, HandoverFileTools = fileTools };
                fixture.Owner = await LiveWorkspaceSession.OpenAsync(options, dispatch ?? (action => action()), input => fixture.Coding = new(input), TestContext.Current.CancellationToken,
                    handoverFactory: async (input, _) =>
                    {
                        fixture.Preparations++; if (prepare is not null) await prepare(input);
                        return fixture.Recipient = new(input) { BeforeReturn = beforeReturn, ObserveBeforeEnd = observeBeforeEnd };
                    }, handoverAuthorizer: authorize, handoverConfirmer: confirm, handoverCapture: capture);
                await fixture.Owner.PreviewHandoverAsync(Ct);
                return fixture;
            }
            catch { await fixture.DisposeAsync(); throw; }
        }
        internal async Task AssertGitUnchanged(string commit)
        { Assert.False((await Owner.PreviewHandoverAsync(Ct)).Git!.Dirty); Assert.Equal(commit, (await Owner.PreviewHandoverAsync(Ct)).Git!.Commit); }
        public async ValueTask DisposeAsync()
        {
            try
            {
                if (Owner is not null)
                {
                    var pid = Owner.ProcessId; await Owner.DisposeAsync();
                    Assert.Throws<ArgumentException>(() => { using var absent = Process.GetProcessById(pid); });
                }
            }
            finally { paths.Dispose(); }
        }
    }

    // Explicit controlled native observations; real App/Host/Git/Relate/HTTP receipts. No CLI or model is launched.
    private sealed class ControlledRecipient(HandoverRecipientInputs input) : IHandoverRecipient
    {
        internal HandoverRecipientInputs Input => input;
        internal int Executions { get; private set; }
        internal int Closes { get; private set; }
        internal Func<Task>? BeforeReturn { get; init; }
        internal Func<HandoverRecipientInputs, CancellationToken, Task>? ObserveBeforeEnd { get; init; }
        public async Task<ClaudeHandoffResult> ExecuteAsync(CancellationToken ct)
        {
            Executions++;
            await input.Service.ObserveStartedAsync(input.Attempt, DateTimeOffset.UtcNow, ct);
            using var client = new HttpClient { BaseAddress = input.Address };
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", input.Token);
            async Task<T> Tool<T>(string tool, object arguments)
            {
                using var response = await client.PostAsJsonAsync("tools/" + tool, arguments, SceneEventJson.Options, ct);
                response.EnsureSuccessStatusCode();
                return (await response.Content.ReadFromJsonAsync<T>(SceneEventJson.Options, ct))!;
            }
            var context = await Tool<HandoffContext>("read_handover", new { task = input.Attempt.Details.GetProperty("task").GetString() });
            var reads = new List<ClaudeHandoffRead>();
            foreach (var key in context.RequiredKeys)
            {
                var packet = await Tool<Packet>("read_decision", new { key });
                var issued = await input.Service.ReadIssuedPacketAsync(packet.Id, ct);
                Assert.Equal(JsonSerializer.Serialize(packet, SceneEventJson.Options), JsonSerializer.Serialize(issued, SceneEventJson.Options));
                reads.Add(new(key, "CONTROLLED-native-call-" + key, packet));
            }
            if (ObserveBeforeEnd is { } observe) await observe(input, ct);
            await input.Service.ObserveEndedAsync(input.Attempt, DateTimeOffset.UtcNow, ct);
            if (BeforeReturn is { } before) await before();
            return new(true, new(StandardCliOutcome.Completed, 0, true, true, 0, 0, null, false), new(true, true, 0, true, true), true, true,
                new("CONTROLLED-native-session", null, "CONTROLLED-context-call", context.Handoff, context.WorkingDirectory,
                    context.ContextSourceId, context.RequiredKeys, reads.AsReadOnly()));
        }
        public ValueTask DisposeAsync() { Closes++; return ValueTask.CompletedTask; }
    }
}
