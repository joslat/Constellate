using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Mind.Host;
using Constellate.Recorder.Ahp;
using Xunit;

namespace Constellate.App.Tests;

public sealed class LiveWorkspaceTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void StartupFailureFactsKeepFixedOperationAndCategoryWithoutCopyingPrivateDetails(bool cancelled)
    {
        const string privateValue = "controlled-private-token-and-repository-words";
        Exception underlying = cancelled ? new OperationCanceledException(privateValue) : new TimeoutException(privateValue);
        underlying.Data["controlled-private-key"] = privateValue;
        var failure = LiveWorkspaceStartupException.Create(LiveWorkspaceStage.Store, LiveStoreOperation.Reconcile, underlying);
        Assert.Equal(LiveWorkspaceStage.Store, failure.Stage); Assert.Equal(LiveStoreOperation.Reconcile, failure.Operation);
        Assert.Equal(cancelled ? LiveStartupFailure.Cancelled : LiveStartupFailure.Timeout, failure.Failure);
        Assert.Null(failure.InnerException); Assert.Empty(failure.Data);
        Assert.DoesNotContain(privateValue, failure.ToString(), StringComparison.Ordinal);
    }

    /// <summary>Issue 6: an empty folder named with --workspace fails as "not a Git repository", not as an unexplained storage failure.</summary>
    [Fact]
    public async Task AFolderThatIsNotAGitRepositoryFailsAsSuchNotAsAStorageFailure()
    {
        var ct = TestContext.Current.CancellationToken;
        using var paths = new Paths(shortPath: true);
        var empty = Path.Combine(paths.Root, "not-a-repository");
        Directory.CreateDirectory(empty);
        var options = paths.Options with
        {
            WorkspacePath = empty, Harness = HarnessId.ClaudeCode, ClaudeExecutablePath = ControlledOwnedClaudeChild.Executable
        };
        var failure = await Assert.ThrowsAsync<LiveWorkspaceStartupException>(() => LiveWorkspaceSession.OpenAsync(options, _ => { },
            inputs => new ClaudeWorkflowTests.ControlledClaude(inputs), ct));
        Assert.Equal((LiveWorkspaceStage.Store, LiveStartupFailure.NotARepository), (failure.Stage, failure.Failure));
        Assert.False(Path.Exists(Path.Combine(empty, ".git")));
    }

    [Fact]
    public void UnclassifiedStartupErrorRemainsOtherWithoutExposingAnInnerException()
    {
        const string privateValue = "controlled-private-error-and-words";
        var failure = LiveWorkspaceStartupException.Create(LiveWorkspaceStage.Store, LiveStoreOperation.StoreOpen,
            new Exception(privateValue, new IOException(privateValue)));
        Assert.Equal(LiveStartupFailure.Other, failure.Failure); Assert.Null(failure.InnerException);
        Assert.DoesNotContain(privateValue, failure.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ThrowingReadCancellationStillSettlesTheOriginalCloseAndKeepsBorrowedResourcesAlive()
    {
        var store = new ThrowingCancellationStore();
        await using var host = await MindHost.StartAsync(store, new("controlled-cancel-workspace",
            [new(new string('c', 32), "controlled-cancel-source", "controlled-cancel-session", HarnessId.Copilot)]), TestContext.Current.CancellationToken);
        var live = await LiveLedgerSession.ConnectAsync(store, host.Composer, "controlled-cancel-workspace", action => action(), ct: TestContext.Current.CancellationToken);
        live.Start(TimeSpan.FromMilliseconds(10));
        await store.ReadEntered.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Task? original = null;
        Exception? synchronousFailure = null;
        try { original = live.DisposeAsync().AsTask(); }
        catch (Exception error) { synchronousFailure = error; }
        var repeated = live.DisposeAsync().AsTask();
        var cleanup = await Assert.ThrowsAsync<IOException>(() => repeated.WaitAsync(TimeSpan.FromSeconds(3), TestContext.Current.CancellationToken));
        Assert.Null(synchronousFailure);
        Assert.Same(original, repeated);
        Assert.Contains(Assert.IsType<AggregateException>(cleanup.InnerException).Flatten().InnerExceptions,
            error => error is IOException { Message: "Controlled read cancellation callback fault" });
        await store.ReadFinished.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Assert.False(live.Controller.FeedAvailable);
        Assert.False(store.Disposed);
        Assert.Empty((await store.ReadEventsAsync(0, 10, TestContext.Current.CancellationToken)).Items);
        using var client = new HttpClient();
        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, (await client.GetAsync(host.Address, TestContext.Current.CancellationToken)).StatusCode);
        await Assert.ThrowsAsync<IOException>(() => live.DisposeAsync().AsTask());
    }

    [Fact]
    public async Task FreshStartupUsesFourFixedScopesAndOnlyObservedStartsReachTheReadModel()
    {
        using var paths = new Paths();
        ControlledCoding? coding = null;
        async Task<LiveWorkspaceSession> Open()
        {
            try
            {
                return await LiveWorkspaceSession.OpenAsync(paths.Options, action => action(),
                    inputs => coding = new(inputs), TestContext.Current.CancellationToken);
            }
            catch { output.WriteLine(coding?.ReceiptDiagnostics ?? "controlled-receipts not reported"); throw; }
        }
        await using var live = await Open();
        Assert.NotNull(coding);
        Assert.Equal(new[] { "create", "record", "prepare" }, coding.Calls);
        Assert.Equal(4, coding.Inputs.Scopes.Count);
        Assert.Equal(4, coding.Inputs.Scopes.Values.Select(scope => scope.Session).Distinct().Count());
        Assert.Equal(4, coding.Inputs.Scopes.Values.Select(scope => scope.Grant).Distinct().Count());
        Assert.Equal(4, coding.Inputs.Scopes.Values.Select(scope => scope.Secret).Distinct().Count());
        Assert.All(coding.Inputs.Scopes.Values, scope =>
        {
            Assert.True(scope.Registration.CanUseTools);
            Assert.Equal(EventCapabilities.Lifecycle | EventCapabilities.Files, scope.Registration.Capabilities);
            Assert.Equal(scope.Session, scope.Registration.Session);
            Assert.DoesNotContain(scope.Secret, live.ToString());
            Assert.DoesNotContain(scope.Secret, scope.ToString());
        });
        Assert.True(live.Status.Ready);
        Assert.Equal("not reported", live.Status.Recording!.NativeTailCompleteness);
        Assert.Equal(4, live.Controller.Scene.Sessions.Count);
        Assert.Empty(live.Controller.Scene.Rules);
        Assert.Empty(live.Controller.Scene.Words);
        Assert.Empty(live.Controller.Scene.Deliveries);
        Assert.False((await live.SendAsync("No pending human choice", TestContext.Current.CancellationToken)).Saved);
        Assert.All(live.Controller.Document.Records, record =>
        {
            Assert.Equal(ProjectionDisposition.Applied, record.Metadata.Projection);
            Assert.Equal(SceneKind.SessionStarted, record.Event.Kind);
            Assert.Equal(record.Event.SourceId, record.Receipt.SourceId);
        });
        var wrong = coding.Start(CodingRole.Importer) with { Session = coding.Inputs.Scopes[CodingRole.Control].Session };
        await Assert.ThrowsAsync<InvalidDataException>(() => coding.Inputs.EventSink(CodingRole.Importer, wrong, CancellationToken.None));
        await Assert.ThrowsAsync<InvalidDataException>(() => coding.Inputs.EventSink(CodingRole.Importer,
            coding.Start(CodingRole.Importer) with { Workspace = "unowned" }, CancellationToken.None));
        await live.RefreshAsync(TestContext.Current.CancellationToken);
        Assert.Equal(4, live.Controller.Document.Records.Count);
        coding.BeforeClose = () => Assert.False(live.Controller.FeedAvailable);
        await live.DisposeAsync();
        await live.DisposeAsync();
        Assert.False(live.Status.Ready);
        Assert.Equal(1, coding.Closes);
        Assert.Equal(4, coding.CloseReceipts.Count);
        Assert.Equal(4, coding.StartAttempts); Assert.Equal(4, coding.StartAcknowledged);
        Assert.Equal(4, coding.EndAttempts); Assert.Equal(4, coding.EndAcknowledged);
        Assert.Equal(SinkFault.NotReported, coding.FirstSinkFault); Assert.Null(coding.FirstHttpStatus);
        Assert.All(coding.CloseReceipts, receipt => Assert.Equal(SceneKind.SessionEnded, receipt.Event.Kind));
        AssertExited(live.ProcessId);
        Assert.True(Directory.Exists(live.DataDirectory));
    }

    [Theory]
    [InlineData(false, SinkFault.Http)]
    [InlineData(true, SinkFault.Http)]
    [InlineData(false, SinkFault.Cancelled)]
    [InlineData(true, SinkFault.Cancelled)]
    [InlineData(false, SinkFault.Io)]
    [InlineData(true, SinkFault.Io)]
    [InlineData(false, SinkFault.InvalidData)]
    [InlineData(true, SinkFault.InvalidData)]
    public async Task ControlledReceiptDiagnosticsPreserveReturnedAcknowledgementsAndNeverPrintRawFaults(bool failEnd, SinkFault fault)
    {
        const string privateValue = "private-path-token-identity-provider-message";
        Exception error = fault switch
        {
            SinkFault.Http => new HttpRequestException(privateValue, null, System.Net.HttpStatusCode.ServiceUnavailable),
            SinkFault.Cancelled => new OperationCanceledException(privateValue),
            SinkFault.InvalidData => new InvalidDataException(privateValue), _ => new IOException(privateValue)
        };
        var starts = 0; var ends = 0; long sequence = 0;
        Task<RecordedEvent> Sink(CodingRole role, SceneEvent observed, CancellationToken ct)
        {
            var end = observed.Kind == SceneKind.SessionEnded;
            var number = end ? ++ends : ++starts;
            if (end == failEnd && number == 2) return Task.FromException<RecordedEvent>(error);
            var seq = ++sequence;
            return Task.FromResult(new RecordedEvent(observed with { Seq = seq }, new("receipt:" + seq, observed.Workspace, observed.SourceId, seq),
                new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false)));
        }
        var scopes = Enum.GetValues<CodingRole>().ToDictionary(role => role,
            role => new LiveCodingScope(role, "session:" + role, "grant:" + role, privateValue + role));
        var coding = new ControlledCoding(new("unused-owned-test-directory", "workspace", "task", scopes, "unused-dotnet", "unused-host",
            new("http://127.0.0.1:1/"), Sink, (_, _) => throw new NotSupportedException()));
        if (failEnd) await coding.StartRecordingAsync(TestContext.Current.CancellationToken);
        var thrown = await Assert.ThrowsAnyAsync<Exception>(() => failEnd ? coding.DisposeAsync().AsTask() : coding.StartRecordingAsync(TestContext.Current.CancellationToken));
        Assert.Same(error, thrown);
        Assert.Equal(failEnd ? 4 : 2, coding.StartAttempts); Assert.Equal(failEnd ? 4 : 1, coding.StartAcknowledged);
        Assert.Equal(failEnd ? 2 : 0, coding.EndAttempts); Assert.Equal(failEnd ? 1 : 0, coding.EndAcknowledged);
        Assert.Equal(fault, coding.FirstSinkFault);
        Assert.Equal(fault == SinkFault.Http ? 503 : (int?)null, coding.FirstHttpStatus);
        Assert.True(coding.HasRetainedSinkFault);
        Assert.DoesNotContain(privateValue, coding.ReceiptDiagnostics, StringComparison.Ordinal);
        Assert.DoesNotContain("session:", coding.ReceiptDiagnostics, StringComparison.Ordinal);
        Assert.DoesNotContain("unused-", coding.ReceiptDiagnostics, StringComparison.Ordinal);
    }

    public enum SinkFault { NotReported, Http, Cancelled, InvalidData, Io, Other }

    [Theory]
    [InlineData("create", false)]
    [InlineData("record", false)]
    [InlineData("prepare", false)]
    [InlineData("prepare", true)]
    public async Task PartialStartupClosesOriginalOwnerWhileReceiptsRemainUsable(string failingStage, bool cancel)
    {
        using var paths = new Paths();
        using var cancellation = new CancellationTokenSource();
        ControlledCoding? coding = null;
        var error = await Assert.ThrowsAnyAsync<Exception>(() => LiveWorkspaceSession.OpenAsync(paths.Options, action => action(),
            inputs => coding = new(inputs) { Failure = failingStage, Cancel = cancel ? cancellation : null }, cancellation.Token));
        if (coding is null) output.WriteLine(error is LiveWorkspaceStartupException startup ? startup.Message : "Controlled coding factory was not reached; startup category unreported.");
        Assert.NotNull(coding);
        Assert.Equal(1, coding.Closes);
        Assert.Equal(4, coding.CloseReceipts.Count);
        Assert.True(error is LiveWorkspaceStartupException or OperationCanceledException);
        AssertExited(Assert.IsType<int>(error.Data["LiveProcessId"]));
        Assert.True(Directory.Exists(Assert.IsType<string>(error.Data["LiveRunDirectory"])));
    }

    [Fact]
    public async Task CodingCleanupFailureStillClosesHostStoreAndProcessAndRetainsTheSameDisposalTask()
    {
        using var paths = new Paths();
        ControlledCoding? coding = null;
        var live = await LiveWorkspaceSession.OpenAsync(paths.Options, action => action(),
            inputs => coding = new(inputs) { FailClose = true }, TestContext.Current.CancellationToken);
        var first = live.DisposeAsync().AsTask();
        await Assert.ThrowsAsync<IOException>(() => first);
        var second = live.DisposeAsync().AsTask();
        Assert.Same(first, second);
        await Assert.ThrowsAsync<IOException>(() => second);
        Assert.Equal(1, coding!.Closes);
        Assert.Equal(4, coding.CloseReceipts.Count);
        AssertExited(live.ProcessId);
        await Assert.ThrowsAnyAsync<Exception>(() => coding.Inputs.EventSink(CodingRole.Importer, coding.Start(CodingRole.Importer), CancellationToken.None));
    }

    [Fact]
    public async Task ReentrantCloseKeepsTheOriginalDisposalTask()
    {
        using var paths = new Paths();
        ControlledCoding? coding = null;
        var live = await LiveWorkspaceSession.OpenAsync(paths.Options, action => action(),
            inputs => coding = new(inputs), TestContext.Current.CancellationToken);
        Task? reentrant = null;
        coding!.BeforeClose = () => { coding.BeforeClose = null; reentrant = live.DisposeAsync().AsTask(); };
        var original = live.DisposeAsync().AsTask();
        try { await original; } catch (IOException) { }
        if (reentrant is not null) try { await reentrant; } catch (IOException) { }
        Assert.Equal(1, coding.Closes);
        Assert.Same(original, reentrant);
        AssertExited(live.ProcessId);
    }

    [Fact]
    public async Task ReaderNotificationFailureStillDrainsCodingAndClosesTheBackend()
    {
        using var paths = new Paths();
        var failDispatch = false;
        ControlledCoding? coding = null;
        var live = await LiveWorkspaceSession.OpenAsync(paths.Options,
            action => { if (failDispatch) throw new IOException("Controlled dispatcher fault"); action(); },
            inputs => coding = new(inputs), TestContext.Current.CancellationToken);
        live.StartReader(TimeSpan.FromMinutes(1));
        failDispatch = true;
        await Assert.ThrowsAsync<IOException>(() => live.DisposeAsync().AsTask());
        Assert.Equal(1, coding!.Closes);
        Assert.Equal(4, coding.CloseReceipts.Count);
        AssertExited(live.ProcessId);
    }

    [Fact]
    public async Task ConcurrentDisposalsShareOneOwnerAndWaitForItsReceipts()
    {
        using var paths = new Paths();
        ControlledCoding? coding = null;
        var live = await LiveWorkspaceSession.OpenAsync(paths.Options, action => action(),
            inputs => coding = new(inputs), TestContext.Current.CancellationToken);
        var tasks = Enumerable.Range(0, 8).Select(_ => live.DisposeAsync().AsTask()).ToArray();
        Assert.All(tasks, task => Assert.Same(tasks[0], task));
        await Task.WhenAll(tasks);
        Assert.Equal(1, coding!.Closes);
        Assert.Equal(4, coding.CloseReceipts.Count);
        AssertExited(live.ProcessId);
    }

    [Fact]
    public async Task CancellationReturnedSynchronouslyByFinalPrepareCannotPublishReadiness()
    {
        using var paths = new Paths();
        using var cancellation = new CancellationTokenSource();
        ControlledCoding? coding = null;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => LiveWorkspaceSession.OpenAsync(paths.Options, action => action(),
            inputs => coding = new(inputs) { CancelAfterPrepare = cancellation }, cancellation.Token));
        Assert.Equal(1, coding!.Closes);
        Assert.Equal(4, coding.CloseReceipts.Count);
    }

    [Fact]
    public async Task UnverifiedCodingFactsCannotPublishReadiness()
    {
        using var paths = new Paths();
        ControlledCoding? coding = null;
        await Assert.ThrowsAsync<LiveWorkspaceStartupException>(() => LiveWorkspaceSession.OpenAsync(paths.Options, action => action(),
            inputs => coding = new(inputs) { OmitPrepared = true }, TestContext.Current.CancellationToken));
        Assert.Equal(1, coding!.Closes);
    }

    [Fact]
    public async Task BadPinnedBinaryFailsBeforeCodingAndPreservesAnyExistingRun()
    {
        using var paths = new Paths();
        var existing = Path.Combine(paths.Root, "old-run"); Directory.CreateDirectory(existing);
        var marker = Path.Combine(existing, "keep"); await File.WriteAllTextAsync(marker, "existing", TestContext.Current.CancellationToken);
        var bad = Path.Combine(paths.Root, "relate-invalid"); await File.WriteAllTextAsync(bad, "invalid", TestContext.Current.CancellationToken);
        var called = false;
        await Assert.ThrowsAnyAsync<Exception>(() => LiveWorkspaceSession.OpenAsync(paths.Options with { RelateBinaryPath = bad }, action => action(),
            inputs => { called = true; return new ControlledCoding(inputs); }, TestContext.Current.CancellationToken));
        Assert.False(called);
        Assert.Equal("existing", await File.ReadAllTextAsync(marker, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task RepeatedOpensCreateFreshRunsAndDoNotAdoptAnOldStore()
    {
        using var paths = new Paths();
        await using var first = await LiveWorkspaceSession.OpenAsync(paths.Options, action => action(), inputs => new ControlledCoding(inputs), TestContext.Current.CancellationToken);
        await first.DisposeAsync();
        await using var second = await LiveWorkspaceSession.OpenAsync(paths.Options, action => action(), inputs => new ControlledCoding(inputs), TestContext.Current.CancellationToken);
        Assert.NotEqual(first.RunDirectory, second.RunDirectory);
        Assert.NotEqual(first.Workspace, second.Workspace);
        Assert.Equal(4, second.Controller.Document.Records.Count);
        Assert.True(Directory.Exists(first.DataDirectory));
    }

    [Fact]
    public async Task RedirectedRootIsRejectedBeforeStartingAnything()
    {
        if (OperatingSystem.IsWindows()) return; // Windows unprivileged symlink creation is not assumed.
        using var paths = new Paths();
        var redirected = paths.Root + "-link";
        Directory.CreateSymbolicLink(redirected, paths.Root);
        try
        {
            await Assert.ThrowsAsync<IOException>(() => LiveWorkspaceSession.OpenAsync(paths.Options with { RunRoot = redirected }, action => action(),
                _ => throw new InvalidOperationException("Coding must not start"), TestContext.Current.CancellationToken));
        }
        finally { Directory.Delete(redirected); }
    }

    private static void AssertExited(int pid) => Assert.Throws<ArgumentException>(() => Process.GetProcessById(pid));

    // A pending read installs the failure at the actual linked-token boundary, without owning a ledger.
    private sealed class ThrowingCancellationStore : IMindStore, IAsyncDisposable
    {
        private int calls;
        public bool Disposed { get; private set; }
        public TaskCompletionSource ReadEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource ReadFinished { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public async Task<EventPage> ReadEventsAsync(long afterSeq, int pageSize, CancellationToken ct)
        {
            if (Interlocked.Increment(ref calls) != 2) return new([], null);
            var pending = new TaskCompletionSource<EventPage>(TaskCreationOptions.RunContinuationsAsynchronously);
            using var registration = ct.Register(() =>
            {
                pending.TrySetCanceled(ct);
                throw new IOException("Controlled read cancellation callback fault");
            });
            ReadEntered.SetResult();
            try { return await pending.Task; }
            finally { ReadFinished.SetResult(); }
        }
        public Task<Packet> ReadDecisionAsync(SessionRef session, string key, CancellationToken ct) => throw new NotSupportedException();
        public Task<Revision> ProposeRevisionAsync(SessionRef by, string key, string text, EvidenceRef[] evidence, CancellationToken ct) => throw new NotSupportedException();
        public Task<Revision> ApproveRevisionAsync(string revisionId, InteractionRef yourWords, CancellationToken ct) => throw new NotSupportedException();
        public Task<RecordedEvent> RecordAsync(SceneEvent observed, EventContext context, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<StaleHolder>> FindStaleAsync(string key, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<Provenance>> TraceAsync(string checkId, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<DecisionSummary>> ListDecisionsAsync(string? taskId, CancellationToken ct) => throw new NotSupportedException();
        public Task<Evidence> ReadEvidenceAsync(string checkId, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<RevisionRecipient>> FindRecipientsAsync(string revisionId, CancellationToken ct) => throw new NotSupportedException();
        public ValueTask DisposeAsync() { Disposed = true; return ValueTask.CompletedTask; }
    }

    internal sealed class Paths : IDisposable
    {
        private readonly string parent;
        public string Root { get; }
        public LiveWorkspaceOptions Options { get; }
        public Paths(bool shortPath = false)
        {
            // Short fixtures also need private account state outside Git on every OS.
            // Resolve normal temporary-directory aliases before the existing no-redirect launch guards.
            parent = Path.GetFullPath(shortPath ? PhysicalTemporaryRoot()
                : Path.Combine(AppContext.BaseDirectory, "LiveWorkspaceRuns")).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (shortPath)
                for (var directory = new DirectoryInfo(parent); directory is not null; directory = directory.Parent)
                    Assert.False(File.Exists(Path.Combine(directory.FullName, ".git")) || Directory.Exists(Path.Combine(directory.FullName, ".git")),
                        "controlled_fixture_private_root_inside_git");
            Root = Path.Combine(parent, Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Root);
            var dotnetRoot = new DirectoryInfo(RuntimeEnvironment.GetRuntimeDirectory()).Parent!.Parent!.Parent!.FullName;
            Options = new(Path.Combine(dotnetRoot, OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet"), RunRoot: Root);
        }
        private static string PhysicalTemporaryRoot()
        {
            var path = Path.GetFullPath(Path.GetTempPath()); var resolved = Path.GetPathRoot(path)!;
            foreach (var segment in path[resolved.Length..].Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries))
            {
                var directory = new DirectoryInfo(Path.Combine(resolved, segment));
                resolved = (directory.Attributes & FileAttributes.ReparsePoint) != 0
                    ? directory.ResolveLinkTarget(true)?.FullName ?? throw new IOException("fixture_temp_unavailable") : directory.FullName;
            }
            return resolved;
        }
        public void Dispose()
        {
            if (Path.GetDirectoryName(Path.GetFullPath(Root)) != parent || !Guid.TryParseExact(Path.GetFileName(Root), "N", out _))
                throw new IOException("owned_fixture_cleanup_boundary");
            var pending = new Stack<string>(); pending.Push(Root);
            while (pending.TryPop(out var directory))
            {
                if ((File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0) throw new IOException("owned_fixture_cleanup_redirect");
                foreach (var entry in Directory.EnumerateFileSystemEntries(directory))
                {
                    var attributes = File.GetAttributes(entry);
                    if ((attributes & FileAttributes.ReparsePoint) != 0) throw new IOException("owned_fixture_cleanup_redirect");
                    if ((attributes & FileAttributes.Directory) != 0) pending.Push(entry);
                    else if ((attributes & FileAttributes.ReadOnly) != 0) File.SetAttributes(entry, attributes & ~FileAttributes.ReadOnly);
                }
            }
            Directory.Delete(Root, true);
        }
    }

    internal sealed class ControlledCoding(LiveCodingInputs inputs) : ILiveCodingRun
    {
        public LiveCodingInputs Inputs { get; } = inputs;
        public List<string> Calls { get; } = [];
        public List<RecordedEvent> CloseReceipts { get; } = [];
        public string? Failure { get; init; }
        public CancellationTokenSource? Cancel { get; init; }
        public CancellationTokenSource? CancelAfterPrepare { get; init; }
        public bool FailClose { get; init; }
        public bool UncertainClose { get; init; }
        public bool MissingShutdown { get; init; }
        public bool MissingCloseReceipts { get; init; }
        public bool ObservationPending { get; set; }
        public bool OmitPrepared { get; init; }
        public Action? BeforeClose { get; set; }
        public int Closes { get; private set; }
        internal int StartAttempts { get; private set; }
        internal int StartAcknowledged { get; private set; }
        internal int EndAttempts { get; private set; }
        internal int EndAcknowledged { get; private set; }
        internal SinkFault FirstSinkFault { get; private set; }
        internal int? FirstHttpStatus { get; private set; }
        private Exception? firstSinkError;
        internal bool HasRetainedSinkFault => firstSinkError is not null;
        internal string ReceiptDiagnostics => $"controlled-receipts start-attempted={StartAttempts} start-ack={StartAcknowledged} end-attempted={EndAttempts} end-ack={EndAcknowledged} fault={FirstSinkFault} http={FirstHttpStatus?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "not reported"}";
        private bool recorded;
        public bool Prepared { get; private set; }
        public CodingExecutionFacts? ImporterExecution => null;
        public CodingExecutionFacts? ControlExecution => null;
        public CodingExecutionFacts? ProposerExecution => null;
        public CodingExecutionFacts? FixerExecution => null;
        public Task<CodingExecutionFacts> ExecuteFixerOnceAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<CodingExecutionFacts> ExecuteProposerOnceAsync(string check, string artifact, CancellationToken ct) => throw new NotSupportedException();
        public Task<CodingExecutionFacts> ExecuteImporterOnceAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<CodingExecutionFacts> ExecuteControlOnceAsync(CancellationToken ct) => throw new NotSupportedException();
        public CodingRunStatus Status => new(true, false, UncertainClose && Closes > 0, Closes > 0 && !MissingShutdown);
        public CodingRecordingStatus RecordingStatus => new(true, 4, ObservationPending ? 1 : 0, 4 + CloseReceipts.Count, false,
            !ObservationPending && !(MissingCloseReceipts && Closes > 0), !(MissingCloseReceipts && Closes > 0));
        public Task CreateAsync(CancellationToken ct) { Stage("create", ct); return Task.CompletedTask; }
        public async Task StartRecordingAsync(CancellationToken ct)
        {
            Stage("record", ct);
            foreach (var role in Enum.GetValues<CodingRole>()) await ObserveReceiptAsync(false, role, Start(role), ct);
            recorded = true;
        }
        public Task PrepareAsync(CancellationToken ct)
        {
            Stage("prepare", ct); Prepared = !OmitPrepared;
            CancelAfterPrepare?.Cancel(); return Task.CompletedTask;
        }
        private void Stage(string name, CancellationToken ct)
        {
            Calls.Add(name);
            if (Failure != name) return;
            Cancel?.Cancel(); ct.ThrowIfCancellationRequested(); throw new IOException("Controlled startup fault");
        }
        public SceneEvent Start(CodingRole role) => new(0, "controlled-start-" + Inputs.Scopes[role].Session, DateTimeOffset.UtcNow,
            Inputs.Workspace, Inputs.Scopes[role].Session, HarnessId.Copilot, SceneKind.SessionStarted, Observed.Observed,
            JsonSerializer.SerializeToElement(new { role = role.ToString(), Task = new { id = Inputs.TaskId } }));
        public async ValueTask DisposeAsync()
        {
            Closes++; BeforeClose?.Invoke();
            foreach (var role in Enum.GetValues<CodingRole>())
                CloseReceipts.Add(await ObserveReceiptAsync(true, role, Start(role) with
                {
                    SourceId = "controlled-end-" + Inputs.Scopes[role].Session,
                    Kind = recorded ? SceneKind.SessionEnded : SceneKind.HarnessObserved,
                    Payload = recorded ? JsonSerializer.SerializeToElement(new { }) : JsonSerializer.SerializeToElement(new
                    { Native = new { eventId = Guid.NewGuid(), nativeSessionId = "controlled-test-native", kind = "unsupported" } })
                }, CancellationToken.None));
            if (FailClose) throw new IOException("Controlled close fault");
        }

        private async Task<RecordedEvent> ObserveReceiptAsync(bool end, CodingRole role, SceneEvent observed, CancellationToken ct)
        {
            if (end) EndAttempts++; else StartAttempts++;
            try
            {
                var receipt = await Inputs.EventSink(role, observed, ct);
                if (end) EndAcknowledged++; else StartAcknowledged++;
                return receipt;
            }
            catch (Exception error) when (error is not OutOfMemoryException)
            {
                if (firstSinkError is null)
                {
                    firstSinkError = error;
                    FirstSinkFault = error switch
                    {
                        HttpRequestException => SinkFault.Http, OperationCanceledException => SinkFault.Cancelled,
                        InvalidDataException => SinkFault.InvalidData, IOException => SinkFault.Io, _ => SinkFault.Other
                    };
                    FirstHttpStatus = error is HttpRequestException { StatusCode: { } status } ? (int)status : null;
                }
                throw;
            }
        }
    }
}
