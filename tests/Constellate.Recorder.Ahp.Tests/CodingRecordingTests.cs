using Constellate.Contracts;
using GitHub.Copilot;
using System.Text.Json;
using Xunit;

namespace Constellate.Recorder.Ahp.Tests;

public sealed partial class CopilotCodingRunTests
{
    [Fact]
    public async Task RecordingSnapshotBackpressureDeadlineStillAttemptsEveryOwnedCleanup()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime();
        var run = new CopilotCodingRun(files.Root, Sink, _ => runtime, new()
        { EventQueueCapacity = 4, Sessions = new() { ShutdownTimeout = TimeSpan.FromMilliseconds(250) } });
        var contexts = await run.CreateAsync(); var sink = new EventSink(files);
        await run.StartRecordingAsync(RecordingBindings(files, contexts), sink.Record);
        for (var index = 0; index < 6; index++)
        { runtime.Contexts[0].Emit(ToolObservation(Guid.NewGuid(), "read_source")); await run.FlushRecordingAsync(); }
        sink.PendingRaw = new(TaskCreationOptions.RunContinuationsAsynchronously);
        runtime.Contexts[0].Emit(ToolObservation(Guid.NewGuid(), "read_source")); await sink.RawEntered.Task.WaitAsync(TimeSpan.FromSeconds(3));
        try { await Assert.ThrowsAsync<IOException>(() => run.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(3))); }
        finally
        {
            sink.PendingRaw.TrySetResult(EventReceipt(sink.Items.Last(), sink.Items.Count));
            await Assert.ThrowsAsync<IOException>(() => run.FlushRecordingAsync());
        }
        Assert.All(contexts, context => Assert.True(context.Diagnostics.Lifetime.Deleted));
        Assert.Equal(1, runtime.Stops); Assert.True(run.RecordingStatus.Unavailable);
        Assert.False(run.RecordingStatus.ReceiptsConfirmed); Assert.False(run.Status.ShutdownReturned);
    }

    [Fact]
    public async Task RecordingSnapshotBackpressureDoesNotOverflowCommittedHistoryOrDuplicatePosts()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime();
        var run = new CopilotCodingRun(files.Root, Sink, _ => runtime, new() { EventQueueCapacity = 4 });
        var contexts = await run.CreateAsync(); var sink = new EventSink(files);
        await run.StartRecordingAsync(RecordingBindings(files, contexts), sink.Record);
        for (var index = 0; index < 6; index++)
        { runtime.Contexts[0].Emit(ToolObservation(Guid.NewGuid(), "read_source")); await run.FlushRecordingAsync(); }
        sink.PendingRaw = new(TaskCreationOptions.RunContinuationsAsynchronously);
        runtime.Contexts[0].Emit(ToolObservation(Guid.NewGuid(), "read_source"));
        await sink.RawEntered.Task.WaitAsync(TimeSpan.FromSeconds(3));
        var disposing = run.DisposeAsync().AsTask();
        try
        {
            await runtime.SnapshotEntered.Task.WaitAsync(TimeSpan.FromSeconds(3));
            Assert.False(disposing.IsCompleted); Assert.False(run.Status.ObservationOverflowed);
        }
        finally
        {
            sink.PendingRaw.TrySetResult(EventReceipt(sink.Items.Last(), sink.Items.Count));
            await disposing.WaitAsync(TimeSpan.FromSeconds(3));
        }
        Assert.False(run.Status.ObservationOverflowed); Assert.False(run.RecordingStatus.Unavailable);
        Assert.Equal(15, sink.Items.Count); Assert.Equal(15, sink.Items.Select(item => item.SourceId).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(4, sink.Items.Count(item => item.Kind == SceneKind.SessionStarted));
        Assert.Equal(7, sink.Items.Count(item => item.Kind == SceneKind.ToolCalled));
        Assert.Equal(4, sink.Items.Count(item => item.Kind == SceneKind.SessionEnded));
        Assert.All(contexts, context => Assert.True(context.Diagnostics.Lifetime.Deleted));
        Assert.True(run.RecordingStatus.AcceptedObservationsDrained); Assert.True(run.RecordingStatus.ReceiptsConfirmed);
    }

    [Fact]
    public async Task RecordingPreparationCannotChangeTheFixedPrivateAssociation()
    {
        using var files = new CodingTestFiles(); await using var run = Run(files, new Runtime()); var contexts = await run.CreateAsync();
        var sink = new EventSink(files); await run.StartRecordingAsync(RecordingBindings(files, contexts), sink.Record);
        await Assert.ThrowsAsync<InvalidOperationException>(() => contexts[0].PrepareMindAsync(Launch(files, "changed")));
        await contexts[0].PrepareMindAsync(Launch(files)); Assert.True(contexts[0].Status.Prepared);
    }

    [Fact]
    public async Task RecordingEverySupportedNativeBoundaryUsesOnlyItsClosedGrammarAndNoPrivilegedEffects()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime(); await using var run = Run(files, runtime); var contexts = await run.CreateAsync();
        var sink = new EventSink(files); await run.StartRecordingAsync(RecordingBindings(files, contexts), sink.Record);
        (string Kind, string Data, SceneKind Scene)[] cases =
        [
            ("assistant.turn_start", """{"turnId":"turn"}""", SceneKind.TurnStarted),
            ("assistant.turn_end", """{"turnId":"turn"}""", SceneKind.TurnEnded),
            ("tool.execution_start", """{"toolCallId":"call","toolName":"read_decision","arguments":{"secret":"private-secret"}}""", SceneKind.ToolCalled),
            ("tool.execution_complete", """{"toolCallId":"call","success":false}""", SceneKind.ToolReturned),
            ("user.message", """{"content":"private-secret","messageId":"message","clientTurnId":"client-turn"}""", SceneKind.HarnessObserved),
            ("assistant.message", """{"content":"private-secret","messageId":"assistant-message"}""", SceneKind.HarnessObserved),
            ("session.idle", "{}", SceneKind.HarnessObserved),
            ("session.error", """{"errorType":"private-secret","message":"private-secret","originatingMessageId":"message"}""", SceneKind.HarnessObserved),
            ("abort", "null", SceneKind.HarnessObserved),
            ("session.shutdown", "null", SceneKind.HarnessObserved),
            ("private-secret-unknown-type", """{"content":"private-secret"}""", SceneKind.HarnessObserved)
        ];
        foreach (var item in cases) runtime.Contexts[0].Emit(NativeObservation(item.Kind, Guid.NewGuid(), item.Data));
        await run.FlushRecordingAsync(); var recorded = sink.Items.Skip(4).ToArray(); Assert.Equal(cases.Length, recorded.Length);
        for (var i = 0; i < cases.Length; i++)
        {
            Assert.Equal(cases[i].Scene, recorded[i].Kind); Assert.False(SceneEventValidation.ValidatePayload(recorded[i]));
            Assert.False(new EventContext(recorded[i].Workspace, recorded[i].Session, HarnessId.Copilot, "recorder", Observed.Observed, EventCapabilities.All).CanProject(recorded[i]));
            Assert.DoesNotContain("private-secret", SceneEventJson.Serialize(recorded[i]), StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task RecordingUnknownPendingReceiptIsRetainedAcrossCancelledWaitWithoutReposting()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime(); await using var run = Run(files, runtime); var contexts = await run.CreateAsync();
        var sink = new EventSink(files) { PendingRaw = new(TaskCreationOptions.RunContinuationsAsynchronously) };
        await run.StartRecordingAsync(RecordingBindings(files, contexts), sink.Record);
        runtime.Contexts[0].Emit(ToolObservation(Guid.NewGuid(), "read_source")); await sink.RawEntered.Task.WaitAsync(TimeSpan.FromSeconds(3));
        using var caller = new CancellationTokenSource(); caller.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run.FlushRecordingAsync(caller.Token)); Assert.Equal(5, sink.Items.Count);
        sink.PendingRaw.SetResult(EventReceipt(sink.Items.Last(), 5)); await run.FlushRecordingAsync();
        Assert.Equal(5, sink.Items.Count); Assert.True(run.RecordingStatus.Unavailable);
        await Assert.ThrowsAsync<InvalidOperationException>(() => contexts[0].PrepareMindAsync(Launch(files)));
    }

    [Fact]
    public async Task RecordingExclusiveConsumerCannotBeStartedAfterAnObserverClaimsTheQueue()
    {
        using var files = new CodingTestFiles(); await using var run = Run(files, new Runtime()); var contexts = await run.CreateAsync();
        _ = run.ReadObservationsAsync(default); var sink = new EventSink(files);
        await Assert.ThrowsAsync<InvalidOperationException>(() => run.StartRecordingAsync(RecordingBindings(files, contexts), sink.Record)); Assert.Empty(sink.Items);
    }

    [Fact]
    public async Task RecordingOutboxCollisionFailsClosedWithoutSkippingOwnedCleanup()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime(); var run = Run(files, runtime); var contexts = await run.CreateAsync();
        var path = Path.Combine(runtime.Contexts[0].Config!.ConfigDirectory!, "coding-event-outbox");
        await File.WriteAllTextAsync(path, "existing private marker"); var sink = new EventSink(files);
        await Assert.ThrowsAsync<IOException>(() => run.StartRecordingAsync(RecordingBindings(files, contexts), sink.Record));
        await run.DisposeAsync(); Assert.Empty(sink.Items); Assert.True(run.RecordingStatus.Unavailable);
        Assert.All(contexts, context => Assert.True(context.Diagnostics.Lifetime.Deleted));
        Assert.Equal("existing private marker", await File.ReadAllTextAsync(path));
    }

    [Fact]
    public async Task RecordingRawReceiptCannotBeUpgradedToAppliedOrRetriedAfterIntegrityFailure()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime(); await using var run = Run(files, runtime); var contexts = await run.CreateAsync();
        var sink = new EventSink(files); await run.StartRecordingAsync(RecordingBindings(files, contexts), sink.Record);
        sink.Invalid = "raw-projection"; runtime.Contexts[0].Emit(ToolObservation(Guid.NewGuid(), "read_decision"));
        await Assert.ThrowsAsync<IOException>(() => run.FlushRecordingAsync());
        await Assert.ThrowsAsync<IOException>(() => run.FlushRecordingAsync()); Assert.Equal(5, sink.Items.Count);
    }

    [Fact]
    public async Task RecordingRequiresFourOriginalHandlesAndCommittedStartsBeforePreparation()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime(); await using var run = Run(files, runtime);
        var contexts = await run.CreateAsync();
        await Assert.ThrowsAsync<InvalidOperationException>(() => contexts[0].PrepareMindAsync(Launch(files)));
        var sink = new EventSink(files); await run.StartRecordingAsync(RecordingBindings(files, contexts), sink.Record);
        Assert.Equal(4, run.RecordingStatus.StartsCommitted); Assert.True(run.RecordingStatus.ReceiptsConfirmed);
        Assert.All(sink.Items, item => { Assert.Equal(SceneKind.SessionStarted, item.Kind); Assert.True(item.Payload.TryGetProperty("Native", out _)); });
        await contexts[0].PrepareMindAsync(Launch(files)); Assert.True(contexts[0].Status.Prepared);
        await Assert.ThrowsAsync<InvalidOperationException>(() => run.StartRecordingAsync(RecordingBindings(files, contexts), sink.Record));
    }

    [Theory]
    [InlineData("missing")] [InlineData("duplicate")] [InlineData("foreign")] [InlineData("scope")]
    public async Task RecordingRejectsInvalidBindingMapsWithoutPosting(string invalid)
    {
        using var files = new CodingTestFiles(); await using var first = Run(files, new Runtime()); await using var other = Run(files, new Runtime());
        var contexts = await first.CreateAsync(); var foreign = await other.CreateAsync(); var bindings = RecordingBindings(files, contexts).ToList();
        if (invalid == "missing") bindings.RemoveAt(0);
        if (invalid == "duplicate") bindings[0] = bindings[1];
        if (invalid == "foreign") bindings[0] = new(foreign[0], Launch(files));
        if (invalid == "scope") bindings[1] = new(contexts[1], Launch(files));
        var sink = new EventSink(files);
        await Assert.ThrowsAsync<InvalidOperationException>(() => first.StartRecordingAsync(bindings, sink.Record));
        Assert.Empty(sink.Items); Assert.False(contexts[0].Status.Prepared);
    }

    [Fact]
    public async Task RecordingPersistsBeforePostingAndDeduplicatesOnlyIdenticalNativeFacts()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime(); await using var run = Run(files, runtime);
        var contexts = await run.CreateAsync(); var sink = new EventSink(files);
        await run.StartRecordingAsync(RecordingBindings(files, contexts), sink.Record);
        var observed = ToolObservation(Guid.NewGuid(), "read_source"); runtime.Contexts[0].Emit(observed); runtime.Contexts[0].Emit(observed);
        await run.FlushRecordingAsync(); Assert.Equal(5, sink.Items.Count);
        var raw = sink.Items.Last(); Assert.Equal(SceneKind.ToolCalled, raw.Kind);
        Assert.False(SceneEventValidation.ValidatePayload(raw)); Assert.False(raw.Payload.TryGetProperty("tool", out _));
        runtime.Contexts[0].Emit(ToolObservation(observed.Id, "write_source"));
        await Assert.ThrowsAsync<IOException>(() => run.FlushRecordingAsync());
        Assert.True(run.RecordingStatus.Unavailable); Assert.Equal(5, sink.Items.Count);
    }

    [Fact]
    public async Task RecordingRetainsImmutableTransportRetryWithoutRestartingTheConsumer()
    {
        using var files = new CodingTestFiles(); await using var run = Run(files, new Runtime()); var contexts = await run.CreateAsync();
        var sink = new EventSink(files) { LoseFirst = true };
        await Assert.ThrowsAsync<IOException>(() => run.StartRecordingAsync(RecordingBindings(files, contexts), sink.Record));
        await run.FlushRecordingAsync(); Assert.Equal(4, run.RecordingStatus.StartsCommitted);
        Assert.Equal(5, sink.Items.Count); Assert.Equal(sink.Items[0].SourceId, sink.Items[1].SourceId);
        Assert.Equal(SceneEventJson.Serialize(sink.Items[0]), SceneEventJson.Serialize(sink.Items[1]));
        Assert.True(run.RecordingStatus.ReceiptsConfirmed);
    }

    [Theory]
    [InlineData("source")] [InlineData("content")] [InlineData("projection")] [InlineData("sequence")]
    public async Task RecordingInvalidSuccessfulReceiptsAreTerminalAndNeverReposted(string invalid)
    {
        using var files = new CodingTestFiles(); await using var run = Run(files, new Runtime()); var contexts = await run.CreateAsync();
        var sink = new EventSink(files) { Invalid = invalid };
        await Assert.ThrowsAsync<IOException>(() => run.StartRecordingAsync(RecordingBindings(files, contexts), sink.Record));
        await Assert.ThrowsAsync<IOException>(() => run.FlushRecordingAsync());
        Assert.Single(sink.Items); Assert.True(run.RecordingStatus.Unavailable); Assert.Equal(0, run.RecordingStatus.StartsCommitted);
    }

    [Fact]
    public async Task RecordingStartupCancellationCannotMintCapabilityFromCompletedReceipts()
    {
        using var files = new CodingTestFiles(); using var caller = new CancellationTokenSource();
        await using var run = Run(files, new Runtime()); var contexts = await run.CreateAsync();
        var sink = new EventSink(files) { Returning = caller.Cancel };
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run.StartRecordingAsync(RecordingBindings(files, contexts), sink.Record, caller.Token));
        await Assert.ThrowsAsync<InvalidOperationException>(() => contexts[0].PrepareMindAsync(Launch(files)));
        Assert.True(run.RecordingStatus.Unavailable); Assert.False(contexts[0].Status.Prepared);
    }

    [Fact]
    public async Task RecordingRejectsChangedDurableIntentBeforeAnyTransportRetry()
    {
        using var files = new CodingTestFiles(); await using var run = Run(files, new Runtime()); var contexts = await run.CreateAsync();
        var sink = new EventSink(files) { LoseFirst = true };
        await Assert.ThrowsAsync<IOException>(() => run.StartRecordingAsync(RecordingBindings(files, contexts), sink.Record));
        var first = sink.Items[0].SourceId;
        var pending = sink.PendingPaths[first]; sink.VerifyBeforePost = false;
        await File.WriteAllTextAsync(pending, "changed durable bytes");
        await Assert.ThrowsAsync<IOException>(() => run.FlushRecordingAsync()); Assert.Single(sink.Items);
        Assert.True(run.RecordingStatus.Unavailable);
    }

    [Fact]
    public async Task RecordingMapsIndependentCorrelationsAndStripsContentWithoutGuessingToolNames()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime(); await using var run = Run(files, runtime);
        var contexts = await run.CreateAsync(); var sink = new EventSink(files);
        await run.StartRecordingAsync(RecordingBindings(files, contexts), sink.Record);
        var message = NativeObservation("user.message", Guid.NewGuid(), JsonSerializer.Serialize(new
        { content = "private-secret-prompt", messageId = "message", clientTurnId = "client-turn", turnId = "native-turn", source = "system" }));
        message.ParentId = Guid.NewGuid(); message.AgentId = "child-as-reported"; runtime.Contexts[0].Emit(message);
        runtime.Contexts[0].Emit(ToolObservation(Guid.NewGuid(), "read_decision"));
        runtime.Contexts[0].Emit(NativeObservation("tool.execution_complete", Guid.NewGuid(), """{"toolCallId":"call","turnId":"native-turn","success":false,"result":{"content":"private-secret-result"}}"""));
        await run.FlushRecordingAsync();
        var reference = sink.Items.Single(item => item.Kind == SceneKind.HarnessObserved).Payload.GetProperty("Native");
        Assert.Equal(message.ParentId!.Value.ToString(), reference.GetProperty("previousEventId").GetString());
        Assert.Equal("child-as-reported", reference.GetProperty("agentId").GetString());
        Assert.Equal("client-turn", reference.GetProperty("clientTurnId").GetString()); Assert.Equal("native-turn", reference.GetProperty("nativeTurnId").GetString());
        Assert.Equal("message", reference.GetProperty("messageId").GetString());
        var completed = sink.Items.Last(); Assert.Equal(SceneKind.ToolReturned, completed.Kind);
        Assert.Equal(JsonValueKind.Null, completed.Payload.GetProperty("Native").GetProperty("toolName").ValueKind);
        foreach (var item in sink.Items.Skip(4))
        {
            Assert.False(SceneEventValidation.ValidatePayload(item)); Assert.False(item.Payload.TryGetProperty("Packet", out _));
            var json = SceneEventJson.Serialize(item); Assert.DoesNotContain("private-secret", json, StringComparison.Ordinal);
            foreach (var forbidden in new[] { "content", "arguments", "success", "usage", "readOnly" })
                Assert.False(item.Payload.GetProperty("Native").TryGetProperty(forbidden, out _));
        }
    }

    [Theory]
    [InlineData("id")] [InlineData("time")]
    public async Task RecordingMissingRequiredNativeFactsBlocksCapabilityWithoutInventingAFallback(string missing)
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime(); await using var run = Run(files, runtime);
        var contexts = await run.CreateAsync(); var sink = new EventSink(files); await run.StartRecordingAsync(RecordingBindings(files, contexts), sink.Record);
        await contexts[0].PrepareMindAsync(Launch(files)); var observed = ToolObservation(Guid.NewGuid(), "read_source");
        if (missing == "id") observed.Id = Guid.Empty; else observed.Timestamp = default;
        runtime.Contexts[0].Emit(observed); await Assert.ThrowsAsync<IOException>(() => run.FlushRecordingAsync());
        Assert.True(run.RecordingStatus.Unavailable); Assert.False(contexts[0].Status.Prepared); Assert.Equal(4, sink.Items.Count);
    }

    [Fact]
    public async Task RecordingReconcilesTheOwnedSnapshotBeforeDetachAndDoesNotDuplicateCallbacks()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime(); var run = Run(files, runtime);
        var contexts = await run.CreateAsync(); var sink = new EventSink(files); await run.StartRecordingAsync(RecordingBindings(files, contexts), sink.Record);
        var onlyInSnapshot = ToolObservation(Guid.NewGuid(), "read_source"); runtime.Contexts[0].History.Add(onlyInSnapshot);
        await run.DisposeAsync();
        Assert.Single(sink.Items, item => item.Kind == SceneKind.ToolCalled); Assert.Equal(4, sink.Items.Count(item => item.Kind == SceneKind.SessionStarted));
        Assert.All(runtime.Contexts, context => Assert.Equal(["snapshot", "detach", "delete"], context.LifetimeCalls));
        Assert.True(run.RecordingStatus.ReceiptsConfirmed); Assert.Equal("not reported", run.RecordingStatus.NativeTailCompleteness);
    }

    [Fact]
    public async Task RecordingReconciliationFailureStillFinishesOwnedNativeCleanupWithoutClaimingReceipts()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime { Failure = "snapshot-importer" }; var run = Run(files, runtime);
        var contexts = await run.CreateAsync(); var sink = new EventSink(files); await run.StartRecordingAsync(RecordingBindings(files, contexts), sink.Record);
        await run.DisposeAsync(); Assert.True(run.RecordingStatus.Unavailable); Assert.False(run.RecordingStatus.ReceiptsConfirmed);
        Assert.All(contexts, context => Assert.True(context.Diagnostics.Lifetime.Deleted)); Assert.True(run.Status.ShutdownReturned);
    }

    [Fact]
    public async Task RecordingPendingStartupReceiptMayFinishAsFactAfterCancellationButCannotPrepare()
    {
        using var files = new CodingTestFiles(); using var caller = new CancellationTokenSource();
        await using var run = Run(files, new Runtime()); var contexts = await run.CreateAsync();
        var sink = new EventSink(files) { PendingFourthStart = new(TaskCreationOptions.RunContinuationsAsynchronously) };
        var starting = run.StartRecordingAsync(RecordingBindings(files, contexts), sink.Record, caller.Token);
        await sink.FourthStartEntered.Task.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.Equal(3, run.RecordingStatus.StartsCommitted);
        await Assert.ThrowsAsync<InvalidOperationException>(() => contexts[0].PrepareMindAsync(Launch(files)));
        caller.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => starting);
        sink.PendingFourthStart.SetResult(EventReceipt(sink.Items.Last(), 4)); await run.FlushRecordingAsync();
        Assert.Equal(4, run.RecordingStatus.StartsCommitted); Assert.True(run.RecordingStatus.Unavailable);
        await Assert.ThrowsAsync<InvalidOperationException>(() => contexts[0].PrepareMindAsync(Launch(files)));
    }

    [Fact]
    public async Task RecordingCanonicalEndsComeOnlyFromDeleteAcknowledgementsAndKeepTailUnreported()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime(); var run = Run(files, runtime);
        var contexts = await run.CreateAsync(); var sink = new EventSink(files);
        await run.StartRecordingAsync(RecordingBindings(files, contexts), sink.Record);
        runtime.Contexts[0].Emit(NativeObservation("session.shutdown", Guid.NewGuid(), "null")); await run.FlushRecordingAsync();
        Assert.DoesNotContain(sink.Items, item => item.Kind == SceneKind.SessionEnded);
        var before = DateTimeOffset.UtcNow; await run.DisposeAsync(); var after = DateTimeOffset.UtcNow;
        await run.DisposeAsync();
        Assert.Equal(4, sink.Items.Count(item => item.Kind == SceneKind.SessionEnded));
        Assert.All(sink.Items.Where(item => item.Kind == SceneKind.SessionEnded), item =>
        { Assert.Equal("owned-delete-ack", item.Payload.GetProperty("origin").GetString()); Assert.InRange(item.At, before, after); });
        Assert.True(run.RecordingStatus.AcceptedObservationsDrained); Assert.True(run.RecordingStatus.ReceiptsConfirmed);
        Assert.Equal("not reported", run.RecordingStatus.NativeTailCompleteness);
        Assert.All(contexts, context => Assert.True(context.Diagnostics.Lifetime.Deleted));
    }

    private static IReadOnlyList<CodingRecordingBinding> RecordingBindings(CodingTestFiles files, IReadOnlyList<OwnedCodingContext> contexts) =>
        contexts.Select(context => new CodingRecordingBinding(context, Launch(files, context.Role == CodingRole.Importer ? "" : context.Role.ToString()), "task")).ToArray();
    private static async Task<IReadOnlyList<OwnedCodingContext>> CreateRecordingAsync(CopilotCodingRun run, CodingTestFiles files)
    {
        var contexts = await run.CreateAsync();
        await run.StartRecordingAsync(RecordingBindings(files, contexts), (_, observed, _) => Task.FromResult(EventReceipt(observed)));
        return contexts;
    }
    private static SessionEvent NativeObservation(string kind, Guid id, string data) => SessionEvent.FromJson(
        "{\"type\":\"" + kind + "\",\"id\":\"" + id + "\",\"timestamp\":\"2026-11-16T10:00:00Z\",\"data\":" + data + "}")!;
    private static SessionEvent ToolObservation(Guid id, string name) => NativeObservation("tool.execution_start", id,
        JsonSerializer.Serialize(new { toolCallId = "call", toolName = name, arguments = new { secret = "private-secret-content" } }));
    private sealed class EventSink(CodingTestFiles files)
    {
        internal List<SceneEvent> Items { get; } = [];
        internal Dictionary<string, string> PendingPaths { get; } = [];
        internal bool VerifyBeforePost = true;
        internal bool LoseFirst;
        internal string? Invalid;
        internal Action? Returning;
        internal TaskCompletionSource<RecordedEvent>? PendingFourthStart;
        internal TaskCompletionSource<RecordedEvent>? PendingRaw;
        internal TaskCompletionSource RawEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource FourthStartEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal Task<RecordedEvent> Record(CodingRole role, SceneEvent observed, CancellationToken ct)
        {
            if (VerifyBeforePost)
            {
                var path = Directory.EnumerateFiles(files.Root, "*.pending.json", SearchOption.AllDirectories)
                    .FirstOrDefault(path => SceneEventJson.Deserialize(File.ReadAllText(path)).SourceId == observed.SourceId);
                Assert.NotNull(path); PendingPaths[observed.SourceId] = path;
            }
            Items.Add(observed); Returning?.Invoke();
            if (Items.Count == 4 && observed.Kind == SceneKind.SessionStarted && PendingFourthStart is not null)
            { FourthStartEntered.TrySetResult(); return PendingFourthStart.Task; }
            if (observed.Kind is not (SceneKind.SessionStarted or SceneKind.SessionEnded) && PendingRaw is not null)
            { RawEntered.TrySetResult(); return PendingRaw.Task; }
            if (LoseFirst && Items.Count == 1) return Task.FromException<RecordedEvent>(new IOException("synthetic transport failure"));
            var receipt = EventReceipt(observed, Items.Count);
            return Task.FromResult(Invalid switch
            {
                "source" => receipt with { Receipt = receipt.Receipt with { SourceId = "changed" } },
                "content" => receipt with { Event = receipt.Event with { At = observed.At.AddSeconds(1) } },
                "projection" => receipt with { Metadata = receipt.Metadata with { Projection = ProjectionDisposition.RawOnly } },
                "raw-projection" => receipt with { Metadata = receipt.Metadata with { Projection = ProjectionDisposition.Applied } },
                "sequence" => receipt with { Receipt = receipt.Receipt with { Seq = 0 } }, _ => receipt
            });
        }
    }
    private static RecordedEvent EventReceipt(SceneEvent value, long seq = 1) => new(value with { Seq = seq },
        new("event", value.Workspace, value.SourceId, seq), new(value.Kind is SceneKind.SessionStarted or SceneKind.SessionEnded
            ? ProjectionDisposition.Applied : ProjectionDisposition.RawOnly, ExportStatus.NotApplicable, false));
}
