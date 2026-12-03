using System.Text.Json;
using Constellate.Contracts;
using Xunit;
using Xunit.Abstractions;

namespace Constellate.Recorder.Hooks.Tests;

public sealed class ClaudeFrameReceiptLatencyTests : IDisposable
{
    private readonly ITestOutputHelper output;
    public ClaudeFrameReceiptLatencyTests(ITestOutputHelper output)
    {
        this.output = output;
        Diagnostic("test-entry");
    }
    public void Dispose() => Diagnostic("test-exit");
    private void Diagnostic(string stage, string? phase = null)
    {
        if (Environment.GetEnvironmentVariable("CONSTELLATE_C9_DIAGNOSTIC_PAIR") != "1") return;
        try
        {
            ThreadPool.GetAvailableThreads(out var workers, out var io);
            output.WriteLine(JsonSerializer.Serialize(new
            {
                Diagnostic = "partial test-class snapshots; no background sampler",
                Stage = stage, RecorderPhase = phase ?? "not reported",
                Pid = Environment.ProcessId, Utc = DateTimeOffset.UtcNow,
                ThreadPoolThreads = ThreadPool.ThreadCount, PendingWorkItems = ThreadPool.PendingWorkItemCount,
                CompletedWorkItems = ThreadPool.CompletedWorkItemCount, AvailableWorkers = workers,
                AvailableIoThreads = io, WorkingSetBytes = Environment.WorkingSet
            }));
        }
        catch (Exception error) when (error is not OutOfMemoryException and not StackOverflowException)
        { /* Optional diagnostic output cannot change the test's operational result. */ }
    }
    [Fact]
    public async Task CompletedActualCallbackReportsItsExactConfirmedReceiptPopulation()
    {
        var sink = new ClaudeCaptureTests.RecordingSink(); var options = ClaudeCaptureTests.CodingOptions(sink);
        var launch = await StandardCliLaunch.PrepareCodingAsync(options, default);
        await using var recorder = new CliEventRecorder(launch.Directory, Path.GetFileName(launch.Directory), launch.Options.Binding, sink.Record, TimeSpan.FromSeconds(2));
        var protocol = new ClaudeCodingProtocol(launch, options, recorder, Task.CompletedTask);
        await protocol.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(ClaudeCaptureTests.Init()), 1, DateTimeOffset.UtcNow);
        var snapshot = Assert.IsType<ClaudeFrameReceiptLatencySnapshot>(recorder.CaptureFrameLatencySnapshot());
        var sample = Assert.Single(snapshot.Frames); Assert.Equal(ClaudeFrameReceiptState.Confirmed, sample.State);
        Assert.Equal(1, sample.Ordinal); Assert.NotNull(sample.DurationMilliseconds);
        var observation = Assert.Single(sample.Observations); var canonical = Assert.Single(sink.Events);
        Assert.Equal(canonical.Event.SourceId, observation.SourceId); Assert.Equal(canonical.Receipt, observation.Receipt);
        Assert.Equal(1, snapshot.EnteredCallbacks); Assert.Equal(1, snapshot.ConfirmedFrames);
    }

    [Fact]
    public async Task WholeFrameStaysUnconfirmedWhileItsSecondDerivedObservationIsPending()
    {
        var sink = new ClaudeCaptureTests.RecordingSink(); var options = ClaudeCaptureTests.CodingOptions(sink);
        var launch = await StandardCliLaunch.PrepareCodingAsync(options, default);
        var entered = new TaskCompletionSource<SceneEvent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var reply = new TaskCompletionSource<RecordedEvent>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var recorder = new CliEventRecorder(launch.Directory, Path.GetFileName(launch.Directory), launch.Options.Binding,
            (item, ct) => item.Kind == SceneKind.ToolCalled ? Held(item) : sink.Record(item, ct), TimeSpan.FromSeconds(5));
        Task<RecordedEvent> Held(SceneEvent item) { entered.TrySetResult(item); return reply.Task; }
        var protocol = new ClaudeCodingProtocol(launch, options, recorder, Task.CompletedTask);
        await protocol.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(ClaudeCaptureTests.Init()), 1, DateTimeOffset.UtcNow);
        var original = protocol.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(ClaudeCaptureTests.Use("api", "Read", new { file_path = "FixtureApi.md" })), 2, DateTimeOffset.UtcNow);
        try
        {
            var held = await entered.Task.WaitAsync(TimeSpan.FromSeconds(3));
            var pending = Assert.IsType<ClaudeFrameReceiptLatencySnapshot>(recorder.CaptureFrameLatencySnapshot());
            var sample = Assert.Single(pending.Frames, frame => frame.Ordinal == 2);
            Assert.Equal(ClaudeFrameReceiptState.Pending, sample.State); Assert.Null(sample.DurationMilliseconds);
            Assert.Equal(2, sample.Observations.Count); Assert.NotNull(sample.Observations[0].Receipt); Assert.Null(sample.Observations[1].Receipt);
            reply.SetResult(await sink.Record(held, default)); await original;
            var completed = Assert.IsType<ClaudeFrameReceiptLatencySnapshot>(recorder.CaptureFrameLatencySnapshot());
            Assert.Equal(ClaudeFrameReceiptState.Confirmed, completed.Frames.Single(frame => frame.Ordinal == 2).State);
            Assert.Equal(ClaudeFrameReceiptState.Pending, sample.State); Assert.Null(sample.Observations[1].Receipt);
        }
        finally { reply.TrySetException(new IOException("controlled held response")); try { await original; } catch { } }
    }

    [Fact]
    public void MissingMeasurementInExistingFactsIsNotAZeroDuration()
    {
        var facts = new ClaudeCodingFacts(ClaudeCodingState.Unconfirmed, ClaudeCodingRole.Importer, null, false, false, false, false, false, 0, 0, false, false, null);
        Assert.Null(facts.FrameReceiptLatency);
    }
    [Fact]
    public async Task CallbackEntryOriginPrecedesContendedSnapshotBookkeeping()
    {
        var clock = new ControlledClock(); var collector = new CliFrameReceiptLatency("controlled-clock", clock);
        clock.BlockSnapshot = true; var snapshot = Task.Run(collector.Snapshot);
        Task<CliFrameReceiptLatency.Callback?>? entering = null;
        try
        {
            await clock.SnapshotEntered.Task.WaitAsync(TimeSpan.FromSeconds(3));
            clock.WatchTimestamp = true; entering = Task.Run(() => collector.Enter(1));
            await clock.TimestampObserved.Task.WaitAsync(TimeSpan.FromSeconds(3));
            clock.Advance(75); // Deterministic time while the entry waits on snapshot bookkeeping.
        }
        finally
        {
            clock.ReleaseSnapshot.Set();
            try { await snapshot; }
            finally { if (entering is not null) await entering; }
        }
        var callback = await entering!; var item = CliOutboxRecoveryTests.Event("clock-entry");
        collector.Derived(callback, item); collector.Acknowledged(item.SourceId, ClaudeCaptureTests.RecordingSink.Receipt(item, 1).Receipt);
        collector.Returned(callback, true);
        var sample = Assert.Single(Assert.IsType<ClaudeFrameReceiptLatencySnapshot>(collector.Snapshot()).Frames);
        Assert.Equal(75d, sample.DurationMilliseconds);
    }

    [Fact]
    public void FrameAndObservationBoundsReportOmittedCoverageWithoutInventingDuration()
    {
        var clock = new ControlledClock(); var callbacks = new CliFrameReceiptLatency("bounded-frames", clock);
        for (var i = 1; i <= 4097; i++) callbacks.Enter(i);
        var snapshot = Assert.IsType<ClaudeFrameReceiptLatencySnapshot>(callbacks.Snapshot());
        Assert.Equal(4096, snapshot.Frames.Count); Assert.Equal(4097, snapshot.EnteredCallbacks);
        Assert.Equal(1, snapshot.UnrepresentedCallbacks); Assert.True(snapshot.CoverageTruncated);
        var events = new CliFrameReceiptLatency("bounded-observations", clock); var callback = events.Enter(1);
        for (var i = 0; i < 8193; i++)
        {
            var item = CliOutboxRecoveryTests.Event("bounded-" + i); events.Derived(callback, item);
            events.Acknowledged(item.SourceId, ClaudeCaptureTests.RecordingSink.Receipt(item, i + 1).Receipt);
        }
        events.Returned(callback, true); snapshot = Assert.IsType<ClaudeFrameReceiptLatencySnapshot>(events.Snapshot());
        var frame = Assert.Single(snapshot.Frames); Assert.Equal(8192, frame.Observations.Count);
        Assert.Equal(1, snapshot.UnrepresentedObservations); Assert.True(snapshot.CoverageTruncated);
        Assert.Equal(ClaudeFrameReceiptState.TimingUnavailable, frame.State); Assert.Null(frame.DurationMilliseconds);
    }

    [Fact]
    public async Task MonotonicCallbackDurationIgnoresNativeAndWallClockTimes()
    {
        var clock = new ControlledClock(); var sink = new ClaudeCaptureTests.RecordingSink();
        await using var fixture = await FrameFixture.CreateAsync(clock, (item, ct) =>
        { clock.Advance(17); clock.ShiftWall(TimeSpan.FromDays(-100)); return sink.Record(item, ct); });
        var init = System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(ClaudeCaptureTests.Init()))!;
        init["timestamp"] = "2026-11-17T12:34:56.123456789+01:00";
        var receivedAt = new DateTimeOffset(2026, 11, 26, 2, 3, 4, TimeSpan.Zero);
        await fixture.Feed(init, receivedAt: receivedAt);
        var snapshot = fixture.Snapshot(); var frame = Assert.Single(snapshot.Frames);
        Assert.Equal(17d, frame.DurationMilliseconds); Assert.Equal(clock.GetUtcNow(), snapshot.SnapshotAt);
        Assert.Equal(receivedAt, Assert.Single(sink.Events).Event.At);
        Assert.Equal("2026-11-17T12:34:56.123456789+01:00", sink.Events[0].Event.Payload.GetProperty("Cli").GetProperty("reportedAt").GetString());
    }

    [Fact]
    public async Task SameKeyReentryPreservesFirstSampleAndSeparatelyCountsRejectedCoverage()
    {
        var clock = new ControlledClock(); var sink = new ClaudeCaptureTests.RecordingSink();
        await using var fixture = await FrameFixture.CreateAsync(clock, (item, ct) => { clock.Advance(25); return sink.Record(item, ct); });
        var at = clock.GetUtcNow(); var init = ClaudeCaptureTests.Init(); await fixture.Feed(init, 1, at);
        var first = fixture.Snapshot(); var bytes = JsonSerializer.Serialize(first); clock.Advance(1000);
        await Assert.ThrowsAsync<InvalidDataException>(() => fixture.Feed(init, 1, at));
        var later = fixture.Snapshot(); Assert.Equal(2, later.EnteredCallbacks); Assert.Equal(1, later.RejectedReentries);
        Assert.Single(later.Frames); Assert.Equal(25d, later.Frames[0].DurationMilliseconds); Assert.Equal(1, later.ConfirmedFrames);
        Assert.Equal(bytes, JsonSerializer.Serialize(first)); Assert.Single(sink.Events);
    }

    [Fact]
    public async Task NewOrdinalWithRepeatedNativeUuidRemainsDistinctUnconfirmedEnteredCoverage()
    {
        await using var fixture = await FrameFixture.CreateAsync(new ControlledClock());
        var uuid = Guid.NewGuid().ToString("D"); var init = System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(ClaudeCaptureTests.Init()))!; init["uuid"] = uuid;
        await fixture.Feed(init);
        await Assert.ThrowsAsync<InvalidDataException>(() => fixture.Feed(new { type = "rate_limit_event", uuid }));
        var snapshot = fixture.Snapshot(); Assert.Equal(2, snapshot.EnteredCallbacks); Assert.Equal(0, snapshot.RejectedReentries);
        Assert.Equal(2, snapshot.Frames.Count); Assert.Equal(1, snapshot.ConfirmedFrames); Assert.Equal(1, snapshot.UnconfirmedFrames);
        var rejected = snapshot.Frames[1]; Assert.Equal(ClaudeFrameReceiptState.Unconfirmed, rejected.State);
        Assert.Null(rejected.DurationMilliseconds); Assert.NotNull(Assert.Single(rejected.Observations).Receipt);
        Assert.Equal("not reported", snapshot.UpstreamFrameCount); Assert.True(fixture.Protocol.Failed);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AFailedCallbackCannotGainDurationFromLateAckFlushOrSameKeyReentry(bool pending)
    {
        var clock = new ControlledClock(); var ledger = new ClaudeCaptureTests.RecordingSink(); var calls = 0;
        var admitted = new TaskCompletionSource<SceneEvent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var response = new TaskCompletionSource<RecordedEvent>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var fixture = await FrameFixture.CreateAsync(clock, (item, ct) =>
        {
            var attempt = Interlocked.Increment(ref calls); admitted.TrySetResult(item);
            return attempt == 1 ? pending ? response.Task : Task.FromException<RecordedEvent>(new IOException("controlled lost response")) : ledger.Record(item, ct);
        }, pending ? TimeSpan.FromMilliseconds(250) : TimeSpan.FromSeconds(2));
        Task? callback = null;
        try
        {
            var at = clock.GetUtcNow();
            var init = System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(ClaudeCaptureTests.Init()))!;
            init["uuid"] = Guid.NewGuid().ToString("D");
            init["model"] = "sonnet";
            callback = fixture.Feed(init, 1, at);
            try { await callback; } catch { /* Establish admission before classifying the same original failure. */ }
            if (!admitted.Task.IsCompletedSuccessfully)
            {
                Diagnostic("failed-admission", fixture.Recorder.LastFailure);
                Assert.Fail("fixture:failed-callback-sink-admission:" + (fixture.Recorder.LastFailure ?? "not reported"));
            }
            var original = await admitted.Task;
            Assert.Equal("sonnet", original.Payload.GetProperty("Cli").GetProperty("settings").GetProperty("model").GetString());
            await Assert.ThrowsAsync<InvalidDataException>(() => callback);
            Assert.False(fixture.Protocol.NativeSessionReported);
            var first = fixture.Snapshot(); var firstBytes = JsonSerializer.Serialize(first);
            Assert.Equal(ClaudeFrameReceiptState.Unconfirmed, Assert.Single(first.Frames).State); Assert.Null(first.Frames[0].DurationMilliseconds);
            if (pending) response.SetResult(await ledger.Record(Assert.IsType<SceneEvent>(original), default));
            clock.Advance(500); await fixture.Recorder.FlushAsync();
            var afterFlush = fixture.Snapshot(); Assert.NotNull(Assert.Single(afterFlush.Frames[0].Observations).Receipt);
            Assert.Equal(ClaudeFrameReceiptState.Unconfirmed, afterFlush.Frames[0].State); Assert.Null(afterFlush.Frames[0].DurationMilliseconds);
            Assert.False(fixture.Protocol.NativeSessionReported);
            await fixture.Feed(init, 1, at); // Existing protocol remains failed; a later successful callback cannot repair its timing.
            Assert.True(fixture.Protocol.NativeSessionReported);
            var reentry = fixture.Snapshot(); Assert.Equal(1, reentry.RejectedReentries); Assert.Equal(0, reentry.ConfirmedFrames);
            Assert.Null(Assert.Single(reentry.Frames).DurationMilliseconds);
            Assert.True(fixture.Protocol.Failed); Assert.Equal(firstBytes, JsonSerializer.Serialize(first));
        }
        finally
        {
            if (response.TrySetException(new IOException("controlled held response released"))) _ = response.Task.Exception;
            if (callback is not null) { try { await callback; } catch { } }
            // Recorder disposal joins every retained publication/response before releasing its owner lock.
            await fixture.Recorder.DisposeAsync();
        }
    }

    [Theory]
    [InlineData("scope")]
    [InlineData("payload")]
    [InlineData("projection")]
    public async Task InvalidAcknowledgementsNeverBecomeConfirmedDurations(string mutation)
    {
        await using var fixture = await FrameFixture.CreateAsync(new ControlledClock(), (item, _) =>
        {
            var receipt = ClaudeCaptureTests.RecordingSink.Receipt(item, 1);
            return Task.FromResult(mutation switch
            {
                "scope" => receipt with { Receipt = receipt.Receipt with { Workspace = "foreign" } },
                "payload" => receipt with { Event = receipt.Event with { At = item.At.AddSeconds(1) } },
                _ => receipt with { Metadata = receipt.Metadata with { Projection = ProjectionDisposition.Applied } }
            });
        });
        await Assert.ThrowsAsync<InvalidDataException>(() => fixture.Feed(ClaudeCaptureTests.Init()));
        var sample = Assert.Single(fixture.Snapshot().Frames); Assert.Equal(ClaudeFrameReceiptState.Unconfirmed, sample.State);
        Assert.Null(sample.DurationMilliseconds); Assert.Null(Assert.Single(sample.Observations).Receipt);
    }

    [Fact]
    public async Task NewerJournalEditPreservesBytesAndPreventsMeasurementConfirmation()
    {
        var ledger = new ClaudeCaptureTests.RecordingSink(); var entered = new TaskCompletionSource<SceneEvent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var response = new TaskCompletionSource<RecordedEvent>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var fixture = await FrameFixture.CreateAsync(new ControlledClock(), (item, _) => { entered.TrySetResult(item); return response.Task; });
        var callback = fixture.Feed(ClaudeCaptureTests.Init());
        try
        {
            var item = await entered.Task.WaitAsync(TimeSpan.FromSeconds(3)); var manifest = Path.Combine(fixture.Launch.Directory, "cli-recording", "manifest.json");
            var newer = (await File.ReadAllBytesAsync(manifest)).Concat(new byte[] { 32 }).ToArray(); await File.WriteAllBytesAsync(manifest, newer);
            response.SetResult(await ledger.Record(item, default)); await Assert.ThrowsAsync<InvalidDataException>(() => callback);
            var frame = Assert.Single(fixture.Snapshot().Frames); Assert.Equal(ClaudeFrameReceiptState.Unconfirmed, frame.State);
            Assert.Null(frame.DurationMilliseconds); Assert.Null(Assert.Single(frame.Observations).Receipt); Assert.Equal(newer, await File.ReadAllBytesAsync(manifest));
            Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(manifest)!, "*.receipt.json"));
        }
        finally { response.TrySetException(new IOException()); try { await callback; } catch { } }
    }

    [Fact]
    public async Task TimingReadDoesNotReleaseTheOriginalOwnerBeforeAnAdmittedResponseSettles()
    {
        var ledger = new ClaudeCaptureTests.RecordingSink(); var entered = new TaskCompletionSource<SceneEvent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var response = new TaskCompletionSource<RecordedEvent>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var fixture = await FrameFixture.CreateAsync(new ControlledClock(), (item, _) => { entered.TrySetResult(item); return response.Task; });
        var callback = fixture.Feed(ClaudeCaptureTests.Init());
        try
        {
            var item = await entered.Task.WaitAsync(TimeSpan.FromSeconds(3)); var pending = fixture.Snapshot();
            var close = fixture.Recorder.DisposeAsync().AsTask(); Assert.False(close.IsCompleted);
            Assert.Equal(ClaudeFrameReceiptState.Pending, Assert.Single(pending.Frames).State);
            response.SetResult(await ledger.Record(item, default)); await callback; await close.WaitAsync(TimeSpan.FromSeconds(3));
            Assert.Equal(ClaudeFrameReceiptState.Pending, pending.Frames[0].State);
            Assert.Throws<ObjectDisposedException>(() => { _ = fixture.Recorder.FlushAsync(); });
        }
        finally { response.TrySetException(new IOException()); try { await callback; } catch { } }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task UnavailableTimingNeverDemotesSuccessfulProtocolObservation(bool wallClock)
    {
        var clock = new ControlledClock { ThrowTimestamp = !wallClock, ThrowUtc = wallClock };
        await using var fixture = await FrameFixture.CreateAsync(clock);
        await fixture.Feed(ClaudeCaptureTests.Init(), receivedAt: DateTimeOffset.UtcNow);
        Assert.False(fixture.Protocol.Failed); Assert.True(fixture.Recorder.ReceiptsConfirmed);
        if (wallClock) Assert.Null(fixture.Recorder.CaptureFrameLatencySnapshot());
        else
        {
            var frame = Assert.Single(fixture.Snapshot().Frames); Assert.Equal(ClaudeFrameReceiptState.TimingUnavailable, frame.State);
            Assert.Null(frame.DurationMilliseconds); Assert.NotNull(Assert.Single(frame.Observations).Receipt);
        }
    }

    [Fact]
    public async Task ConcurrentSnapshotsAreConsistentImmutableAndSafeToSerialize()
    {
        var clock = new ControlledClock(); var ledger = new ClaudeCaptureTests.RecordingSink();
        var entered = new TaskCompletionSource<SceneEvent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var response = new TaskCompletionSource<RecordedEvent>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var fixture = await FrameFixture.CreateAsync(clock, (item, ct) => item.Kind == SceneKind.ToolCalled ? Held(item) : ledger.Record(item, ct));
        Task<RecordedEvent> Held(SceneEvent item) { entered.TrySetResult(item); return response.Task; }
        var init = System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(ClaudeCaptureTests.Init()))!;
        init["private_controlled_extra"] = "controlled private transcript text";
        await fixture.Feed(init); var callback = fixture.Feed(ClaudeCaptureTests.Use("api", "Read", new { file_path = "FixtureApi.md" }));
        try
        {
            var item = await entered.Task.WaitAsync(TimeSpan.FromSeconds(3));
            var snapshots = await Task.WhenAll(Enumerable.Range(0, 32).Select(_ => Task.Run(fixture.Snapshot)));
            foreach (var snapshot in snapshots)
            {
                Assert.Equal(snapshot.EnteredCallbacks, snapshot.Frames.Count + snapshot.RejectedReentries + snapshot.UnrepresentedCallbacks);
                Assert.All(snapshot.Frames.Where(frame => frame.State == ClaudeFrameReceiptState.Confirmed), frame => Assert.All(frame.Observations, observation => Assert.NotNull(observation.Receipt)));
                Assert.Equal(ClaudeFrameReceiptState.Pending, snapshot.Frames[1].State); Assert.Null(snapshot.Frames[1].DurationMilliseconds);
            }
            var first = snapshots[0]; var json = JsonSerializer.Serialize(first);
            Assert.Throws<NotSupportedException>(() => ((IList<ClaudeFrameReceiptSample>)first.Frames).Clear());
            Assert.Throws<NotSupportedException>(() => ((IList<ClaudeFrameReceiptObservation>)first.Frames[0].Observations).Clear());
            Assert.DoesNotContain("FixtureApi.md", json, StringComparison.Ordinal); Assert.DoesNotContain(fixture.Launch.Directory, json, StringComparison.Ordinal);
            Assert.DoesNotContain("controlled private transcript text", json, StringComparison.Ordinal); Assert.DoesNotContain(StandardCliProtocolTests.Binding().Token, json, StringComparison.Ordinal);
            clock.Advance(50); clock.ShiftWall(TimeSpan.FromHours(-1)); response.SetResult(await ledger.Record(item, default)); await callback;
            Assert.Equal(2, fixture.Snapshot().ConfirmedFrames); Assert.Equal(json, JsonSerializer.Serialize(first));
        }
        finally { response.TrySetException(new IOException()); try { await callback; } catch { } }
    }
    [Fact]
    public async Task RecoveryDoesNotReconstructCallbackDurationOrChangeTheOldSnapshot()
    {
        var ledger = new ClaudeCaptureTests.RecordingSink();
        await using var fixture = await FrameFixture.CreateAsync(new ControlledClock(), (_, _) => throw new IOException("controlled before commit"));
        await Assert.ThrowsAsync<InvalidDataException>(() => fixture.Feed(ClaudeCaptureTests.Init()));
        var snapshot = fixture.Snapshot(); var before = JsonSerializer.Serialize(snapshot); await fixture.Recorder.DisposeAsync();
        await using (var recovery = new ClaudeCliOutboxRecovery(fixture.Launch.Directory, fixture.Launch.Options.Binding, ledger.Record,
            _ => Task.FromResult<IReadOnlyList<RecordedEvent>>(ledger.Events.ToArray()), TimeSpan.FromSeconds(2)))
            Assert.Single(await recovery.RecoverAsync());
        Assert.Equal(before, JsonSerializer.Serialize(snapshot)); Assert.Null(Assert.Single(snapshot.Frames).DurationMilliseconds);
        foreach (var file in Directory.GetFiles(Path.Combine(fixture.Launch.Directory, "cli-recording")))
        {
            Assert.DoesNotContain("latency", Path.GetFileName(file), StringComparison.OrdinalIgnoreCase);
            if (Path.GetExtension(file) == ".json") Assert.DoesNotContain("DurationMilliseconds", await File.ReadAllTextAsync(file), StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task AFrameRejectedBeforeParsingCountsOnlyItsActualEnteredCallback()
    {
        await using var fixture = await FrameFixture.CreateAsync(new ControlledClock());
        await Assert.ThrowsAsync<InvalidDataException>(() => fixture.Protocol.AcceptAsync("{malformed"u8.ToArray(), 1, DateTimeOffset.UtcNow));
        var snapshot = fixture.Snapshot(); Assert.Equal(1, snapshot.EnteredCallbacks); Assert.Single(snapshot.Frames);
        Assert.Equal(ClaudeFrameReceiptState.Unconfirmed, snapshot.Frames[0].State); Assert.Empty(snapshot.Frames[0].Observations);
        Assert.Null(snapshot.Frames[0].DurationMilliseconds); Assert.Equal("not reported", snapshot.UpstreamFrameCount);
    }

    private sealed class FrameFixture(StandardCliLaunch launch, CliEventRecorder recorder, ClaudeCodingProtocol protocol) : IAsyncDisposable
    {
        internal StandardCliLaunch Launch { get; } = launch;
        internal CliEventRecorder Recorder { get; } = recorder;
        internal ClaudeCodingProtocol Protocol { get; } = protocol;
        private long ordinal;
        internal Task Feed(object value, long? atOrdinal = null, DateTimeOffset? receivedAt = null)
        {
            var next = atOrdinal ?? ordinal + 1; ordinal = Math.Max(ordinal, next);
            return Protocol.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(value), next, receivedAt ?? DateTimeOffset.UtcNow);
        }
        internal ClaudeFrameReceiptLatencySnapshot Snapshot() => Assert.IsType<ClaudeFrameReceiptLatencySnapshot>(Recorder.CaptureFrameLatencySnapshot());
        internal static async Task<FrameFixture> CreateAsync(TimeProvider clock, ClaudeEventSink? sink = null, TimeSpan? timeout = null)
        {
            var ledger = new ClaudeCaptureTests.RecordingSink(); var options = ClaudeCaptureTests.CodingOptions(ledger);
            var launch = await StandardCliLaunch.PrepareCodingAsync(options, default);
            var recorder = new CliEventRecorder(launch.Directory, Path.GetFileName(launch.Directory), launch.Options.Binding, sink ?? ledger.Record, timeout ?? TimeSpan.FromSeconds(5), clock);
            return new(launch, recorder, new(launch, options, recorder, Task.CompletedTask));
        }
        public ValueTask DisposeAsync() => Recorder.DisposeAsync();
    }
    internal sealed class ControlledClock : TimeProvider
    {
        private long monotonic = 100;
        private long utc = new DateTimeOffset(2040, 1, 2, 3, 4, 5, TimeSpan.Zero).Ticks;
        internal bool ThrowTimestamp { get; set; }
        internal bool ThrowUtc { get; set; }
        internal bool BlockSnapshot;
        internal bool WatchTimestamp;
        internal TaskCompletionSource SnapshotEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource TimestampObserved { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal ManualResetEventSlim ReleaseSnapshot { get; } = new(false);
        public override long TimestampFrequency => 1000;
        public override long GetTimestamp()
        {
            if (ThrowTimestamp) throw new InvalidOperationException("controlled unavailable clock");
            var value = Interlocked.Read(ref monotonic); if (WatchTimestamp) TimestampObserved.TrySetResult(); return value;
        }
        public override DateTimeOffset GetUtcNow()
        {
            if (ThrowUtc) throw new InvalidOperationException("controlled unavailable wall clock");
            if (BlockSnapshot) { SnapshotEntered.TrySetResult(); if (!ReleaseSnapshot.Wait(TimeSpan.FromSeconds(10))) throw new TimeoutException(); }
            return new(Interlocked.Read(ref utc), TimeSpan.Zero);
        }
        internal void Advance(long milliseconds) => Interlocked.Add(ref monotonic, milliseconds);
        internal void ShiftWall(TimeSpan difference) => Interlocked.Add(ref utc, difference.Ticks);
    }
}
