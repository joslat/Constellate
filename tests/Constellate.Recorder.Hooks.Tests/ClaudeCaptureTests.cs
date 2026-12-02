using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Mind.Host;
using Xunit;
using Xunit.Abstractions;

namespace Constellate.Recorder.Hooks.Tests;

public sealed class ClaudeCaptureTests(ITestOutputHelper diagnosticOutput)
{
    internal static readonly Revision Rule = new("synthetic-r1", "Synthetic literal rule.\r\nCafé 🌟", "agent-inferred", "proposed", DateTimeOffset.Parse("2026-11-17T13:00:00+01:00"), true);
    internal static readonly Packet Packet = new("synthetic-packet", [Rule]);

    [Fact]
    public async Task ExactOriginalFramesPreserveCrAndEofAcrossSplitUtf8()
    {
        var options = LaunchOptions("frames"); var launch = await StandardCliLaunch.PrepareAsync(options);
        var actual = new List<byte[]>(); var ordinals = new List<long>();
        await using var owner = new OwnedStandardCliRun(launch, new CliFrameConsumer((bytes, ordinal, received) =>
        {
            Assert.NotEqual(default, received); actual.Add(bytes.ToArray()); ordinals.Add(ordinal); return Task.CompletedTask;
        }, () => false, () => actual.Count == 2) { IncludeEmptyFrames = true });
        var result = await owner.ExecuteAsync(_ => Task.CompletedTask).WaitAsync(TimeSpan.FromSeconds(35));
        Assert.Equal(StandardCliOutcome.Completed, result.Outcome);
        // Independent byte oracle: LF alone is the delimiter; CR belongs to the first frame, EOF terminates the second.
        Assert.Equal(Encoding.UTF8.GetBytes("{\"type\":\"system\",\"value\":\"café🌟\"}\r"), actual[0]);
        Assert.Equal(Encoding.UTF8.GetBytes("{\"type\":\"result\",\"value\":\"fin\"}"), actual[1]);
        Assert.Equal(new long[] { 1, 2 }, ordinals);
        Assert.NotNull(owner.ExitObservedAt);
    }

    [Fact]
    public async Task OrdinalCannotBeReboundByChangingKindOrBlockIdentity()
    {
        var sink = new RecordingSink(); var directory = PrivateRoot();
        await using var recorder = new CliEventRecorder(directory, "run:one", StandardCliProtocolTests.Binding(), sink.Record, TimeSpan.FromSeconds(1));
        var at = DateTimeOffset.UtcNow; var bytes = Encoding.UTF8.GetBytes("{\"type\":\"assistant\",\"session_id\":\"native\"}\r");
        var frame = await recorder.RetainFrameAsync(bytes, 1, at);
        await recorder.FrameEventAsync(frame, SceneKind.HarnessObserved);
        await Assert.ThrowsAsync<InvalidDataException>(async () =>
        {
            var rebound = await recorder.RetainFrameAsync(Encoding.UTF8.GetBytes("{\"type\":\"user\"}"), 1, at);
            await recorder.FrameEventAsync(rebound, SceneKind.ToolReturned, 1, "call:changed", "Read");
        });
        var recorded = Assert.Single(sink.Events);
        var cli = recorded.Event.Payload.GetProperty("Cli");
        Assert.Equal(bytes.Length, cli.GetProperty("frameBytes").GetInt32());
        Assert.Equal(ClaudeSourceCapture.Digest(bytes), cli.GetProperty("frameDigest").GetString());
        Assert.False(cli.TryGetProperty("nativeEventId", out _)); Assert.False(cli.TryGetProperty("reportedAt", out _));
        Assert.Equal(bytes, await File.ReadAllBytesAsync(Assert.Single(Directory.GetFiles(Path.Combine(directory, "cli-recording"), "*.frame"))));
    }

    [Theory]
    [InlineData("2026-11-17T12:34:56.1234567+02:30")]
    [InlineData("2026-11-17T12:34:56.123456789+01:00")]
    [InlineData("2026-11-17T12:34:56.123456789Z")]
    public async Task NativeTimestampLiteralKeepsItsReportedOffsetAndPrecision(string literal)
    {
        var sink = new RecordingSink(); var directory = PrivateRoot();
        await using var recorder = new CliEventRecorder(directory, "run:timestamp", StandardCliProtocolTests.Binding(), sink.Record, TimeSpan.FromSeconds(1));
        var bytes = JsonSerializer.SerializeToUtf8Bytes(new { type = "assistant", timestamp = literal });
        var receivedAt = DateTimeOffset.UtcNow;
        var frame = await recorder.RetainFrameAsync(bytes, 1, receivedAt);
        var receipt = await recorder.FrameEventAsync(frame, SceneKind.HarnessObserved);
        Assert.Equal(literal, receipt.Event.Payload.GetProperty("Cli").GetProperty("reportedAt").GetString());
        Assert.Equal(receivedAt, receipt.Event.At);
        Assert.Equal(ClaudeSourceCapture.Digest(bytes), receipt.Event.Payload.GetProperty("Cli").GetProperty("frameDigest").GetString());
    }

    [Theory]
    [InlineData("2026-11-17T12:34:56.123456789")]
    [InlineData("not-a-timestamp")]
    public async Task AmbiguousOrInvalidNativeTimestampRemainsUnconfirmedWithoutAddingLocalOffset(string literal)
    {
        var sink = new RecordingSink(); var directory = PrivateRoot();
        await using var recorder = new CliEventRecorder(directory, "run:timestamp", StandardCliProtocolTests.Binding(), sink.Record, TimeSpan.FromSeconds(1));
        var frame = await recorder.RetainFrameAsync(JsonSerializer.SerializeToUtf8Bytes(new { type = "assistant", timestamp = literal }), 1, DateTimeOffset.UtcNow);
        await Assert.ThrowsAsync<InvalidDataException>(() => recorder.FrameEventAsync(frame, SceneKind.HarnessObserved));
        Assert.Empty(sink.Events); Assert.False(recorder.ReceiptsConfirmed);
    }

    [Fact]
    public async Task LostAcknowledgementRetainsOriginalAndExplicitFlushDoesNotDuplicatePendingSink()
    {
        var response = new TaskCompletionSource<RecordedEvent>(TaskCreationOptions.RunContinuationsAsynchronously); var calls = 0;
        var admitted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var clock = new ControlledRecorderDeadlineClock(); TaskCompletionSource<long>? beforeSend = null;
        var observation = Start(); var watchdog = TimeSpan.FromSeconds(5);
        var recorder = new CliEventRecorder(PrivateRoot(), "run:ack", StandardCliProtocolTests.Binding(), (_, _) =>
        {
            Interlocked.Increment(ref calls); admitted.TrySetResult(); return response.Task;
        }, TimeSpan.FromMilliseconds(30), observeJournalValidation: validation =>
        {
            // With this one pending entry, the first completed validation per attempt is before sending.
            // Mark only its registration epoch: no formatting, I/O, blocking or deadline advancement.
            if (!response.Task.IsCompleted && validation.Failed == 0)
                Volatile.Read(ref beforeSend)?.TrySetResult(clock.Registration);
        }, deadlineClock: clock);
        Task? close = null;
        try
        {
            await PendingResponseTimeout(() => recorder.RecordAsync(observation, ProjectionDisposition.Applied));
            Assert.Equal("sink-response:timeout", recorder.LastFailure);
            await PendingResponseTimeout(recorder.FlushAsync); Assert.Equal(1, Volatile.Read(ref calls));
            Volatile.Write(ref beforeSend, null);
            var flush = recorder.FlushAsync();
            close = recorder.DisposeAsync().AsTask(); Assert.False(close.IsCompleted);
            response.SetResult(RecordingSink.Receipt(observation, 1)); await close.WaitAsync(watchdog);
            await flush.WaitAsync(watchdog); Assert.Equal(1, Volatile.Read(ref calls)); Assert.True(recorder.ReceiptsConfirmed);
            Assert.Equal(TimeSpan.FromMilliseconds(60), clock.Elapsed);
            Assert.Throws<ObjectDisposedException>(() => { _ = recorder.FlushAsync(); });
        }
        finally
        {
            response.TrySetResult(RecordingSink.Receipt(observation, 1));
            close ??= recorder.DisposeAsync().AsTask();
            await close.WaitAsync(watchdog); // Join this same original even if an admission/assertion failed.
        }

        async Task PendingResponseTimeout(Func<Task> start)
        {
            var validation = new TaskCompletionSource<long>(TaskCreationOptions.RunContinuationsAsynchronously);
            Volatile.Write(ref beforeSend, validation);
            var original = start();
            await admitted.Task.WaitAsync(watchdog);
            var epoch = await validation.Task.WaitAsync(watchdog);
            await clock.ActiveRegistrationAfterAsync(epoch).WaitAsync(watchdog);
            Assert.False(response.Task.IsCompleted);
            clock.Advance(TimeSpan.FromMilliseconds(30));
            await Assert.ThrowsAsync<InvalidDataException>(() => original).WaitAsync(watchdog);
        }
    }

    [Theory]
    [InlineData("scope")]
    [InlineData("payload")]
    [InlineData("projection")]
    public async Task ChangedSuccessfulReceiptIsTerminalAndCannotBeReposted(string mutation)
    {
        var calls = 0; var observation = Start();
        await using var recorder = new CliEventRecorder(PrivateRoot(), "run:bad", StandardCliProtocolTests.Binding(), (value, _) =>
        {
            calls++; var receipt = RecordingSink.Receipt(value, 1);
            return Task.FromResult(mutation switch
            {
                "scope" => receipt with { Receipt = receipt.Receipt with { Workspace = "peer" } },
                "payload" => receipt with { Event = receipt.Event with { Payload = JsonSerializer.SerializeToElement(new { role = "peer" }) } },
                _ => receipt with { Metadata = receipt.Metadata with { Projection = ProjectionDisposition.RawOnly } }
            });
        }, TimeSpan.FromSeconds(1));
        await Assert.ThrowsAsync<InvalidDataException>(() => recorder.RecordAsync(observation, ProjectionDisposition.Applied));
        Assert.Equal("receipt-validation:invalid-data", recorder.LastFailure);
        await Assert.ThrowsAsync<InvalidDataException>(() => recorder.FlushAsync()); Assert.Equal(1, calls);
    }

    [Theory]
    [InlineData("Read")]
    [InlineData("Write")]
    public async Task RolePermissionsUseEditPathRulesAndProductionOwnedBridge(string builtin)
    {
        var sink = new RecordingSink(); var options = CodingOptions(sink);
        var launch = await StandardCliLaunch.PrepareCodingAsync(options, default);
        var args = launch.StartInfo().ArgumentList.ToArray();
        Assert.Contains("Read,Write", args); Assert.Contains("Edit(./ImportBatch.cs)", args); Assert.DoesNotContain("Write(./ImportBatch.cs)", args);
        Assert.Contains("Read(./FixtureApi.md)", args); Assert.Contains("--restricted", args); Assert.Contains("manual", args); Assert.Contains("none", args);
        Assert.DoesNotContain("--bare", args); Assert.DoesNotContain("Bash", args); Assert.DoesNotContain("Edit", args);
        using var config = JsonDocument.Parse(await File.ReadAllBytesAsync(launch.Configuration));
        Assert.Equal("bridge-owned", config.RootElement.GetProperty("mcpServers").GetProperty("constellate").GetProperty("args")[1].GetString());
        using var settings = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(launch.Directory, "settings.json")));
        var permissions = settings.RootElement.GetProperty("permissions");
        Assert.True(permissions.GetProperty("blockReadsOutsideWorkingDirectories").GetBoolean());
        Assert.True(permissions.GetProperty("blockWritesOutsideWorkingDirectories").GetBoolean());
        Assert.True(permissions.GetProperty("denyInsteadOfPrompting").GetBoolean());
        Assert.Equal("FixtureApi.md", Path.GetFileName(ClaudeSourceCapture.ResolveReadPath(launch, options, "FixtureApi.md")));
        Assert.Throws<InvalidDataException>(() => builtin == "Read" ? ClaudeSourceCapture.ResolveReadPath(launch, options, "../connection.json") : ClaudeSourceCapture.ResolveWritePath(launch, options, "SummaryExport.cs"));
    }

    [Theory]
    [InlineData("foreign")]
    [InlineData("parent")]
    [InlineData("wrong-key")]
    [InlineData("duplicate-call")]
    [InlineData("write-before-read")]
    [InlineData("result-without-start")]
    [InlineData("write-error")]
    [InlineData("outside")]
    public async Task InvalidNativeActionsNeverProduceACompletedWriteProof(string mutation)
    {
        var sink = new RecordingSink(); var options = CodingOptions(sink); var launch = await StandardCliLaunch.PrepareCodingAsync(options, default);
        await using var recorder = new CliEventRecorder(launch.Directory, Path.GetFileName(launch.Directory), options.Launch.Binding, sink.Record, options.EventTimeout);
        var protocol = new ClaudeCodingProtocol(launch, options, recorder, Task.CompletedTask); long ordinal = 0;
        Task Feed(object value) => protocol.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(value), ++ordinal, DateTimeOffset.UtcNow);
        async Task Positive(string stage, object value)
        {
            try { await Feed(value); }
            catch { Assert.Fail("fixture:invalid-actions-" + stage + ":" + (recorder.LastFailure ?? "not reported")); }
            Assert.True(!protocol.Failed && recorder.ReceiptsConfirmed,
                "fixture:invalid-actions-" + stage + "-prerequisite:" + (recorder.LastFailure ?? "not reported"));
        }
        await Positive("initialization", Init());
        Func<Task> rejected;
        if (mutation == "parent") rejected = () => Feed(new { type = "assistant", parent_tool_use_id = "delegated", message = new { content = Array.Empty<object>() } });
        else if (mutation == "foreign") rejected = () => Feed(Use("foreign", "Bash", new { command = "forbidden" }));
        else if (mutation == "result-without-start") rejected = () => Feed(Return("missing", "text"));
        else if (mutation == "write-before-read") rejected = () => Feed(Use("write", "Write", new { file_path = "ImportBatch.cs", content = "source" }));
        else
        {
            await Positive("api-read-start", Use("api", "Read", new { file_path = "FixtureApi.md" }));
            await Positive("api-read-return", Return("api", "ABI"));
            if (mutation == "duplicate-call") rejected = () => Feed(Use("api", "Read", new { file_path = "FixtureApi.md" }));
            else
            {
                await Positive("list-start", Use("list", "mcp__constellate__list_decisions", new { task = "qualification" }));
                await Positive("list-return", Return("list", new[] { new { Key = "import.checkpoint" } }));
                if (mutation == "wrong-key") rejected = () => Feed(Use("read", "mcp__constellate__read_decision", new { key = "peer" }));
                else
                {
                    await Positive("decision-read-start", Use("read", "mcp__constellate__read_decision", new { key = "import.checkpoint" }));
                    await Positive("decision-read-return", Return("read", Packet));
                    if (mutation == "outside") rejected = () => Feed(Use("write", "Write", new { file_path = "../ImportBatch.cs", content = "source" }));
                    else
                    {
                        await Positive("write-start", Use("write", "Write", new { file_path = "ImportBatch.cs", content = "source" }));
                        rejected = () => Feed(Return("write", "failed", true));
                    }
                }
            }
        }
        await Assert.ThrowsAsync<InvalidDataException>(rejected);
        Assert.True(protocol.Failed); Assert.False(protocol.Complete); Assert.Null(protocol.Write);
    }
    [Fact]
    public async Task RejectedStartupKeepsItsOriginalRawFrameWithoutSettings()
    {
        var sink = new RecordingSink();
        var options = CodingOptions(sink);
        var launch = await StandardCliLaunch.PrepareCodingAsync(options, default);
        await using var recorder = new CliEventRecorder(launch.Directory, Path.GetFileName(launch.Directory),
            options.Launch.Binding, sink.Record, options.EventTimeout);
        var protocol = new ClaudeCodingProtocol(launch, options, recorder, Task.CompletedTask);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(new
        {
            type = "system", subtype = "init", session_id = "native-rejected",
            model = "fixture/model", permissionMode = "default", tools = new[] { "Bash" }
        });
        await Assert.ThrowsAsync<InvalidDataException>(() => protocol.AcceptAsync(bytes, 1, DateTimeOffset.UtcNow));
        Assert.True(protocol.Failed);
        var record = Assert.Single(sink.Events);
        var raw = record.Event.Payload.GetProperty("Cli");
        Assert.False(raw.TryGetProperty("settings", out _));
        Assert.Equal(ClaudeSourceCapture.Digest(bytes), raw.GetProperty("frameDigest").GetString());
        Assert.Equal(ProjectionDisposition.RawOnly, record.Metadata.Projection);
    }

    [Fact]
    public async Task RealHostSyntheticWriterRecordsRawFramesOneExactArtifactAndPhysicalClosure()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(80)); var ct = timeout.Token;
        await using var fixture = await StandardCliRunTests.RealFixture.StartAsync(StandardCliHarness.ClaudeCode, ct, decisionKey: "import.checkpoint", coding: true);
        var before = (await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items;
        var diagnostics = new CodingCaptureDiagnostics("capture.synthetic-writer");
        var options = new ClaudeCodingOptions(LaunchOptions("coding-settings", fixture.Binding, productionBridge: true), ClaudeCodingRole.Importer, "qualification", "Produce the one synthetic source file for this fixture.",
            Encoding.UTF8.GetBytes("Synthetic ABI only; no implementation or rule words."), diagnostics.Wrap(fixture.RecordCodingAsync),
            async token => (await fixture.Store.ReadEventsAsync(0, 1000, token)).Items) { ExpectedRevision = fixture.Rule, ObserveJournalValidation = diagnostics.ObserveJournalValidation, ObserveBoundedCleanup = diagnostics.ObserveBoundedCleanup };
        var run = new ClaudeCodingRun(options);
        try
        {
            var original = run.ExecuteAsync(ct); Assert.Same(original, run.ExecuteAsync(ct));
            var result = await original.WaitAsync(TimeSpan.FromSeconds(65));
            diagnostics.Report(diagnosticOutput, result, run.PrivateDirectory);
            Assert.Equal(ClaudeCodingState.Closed, result.Facts.State);
            Assert.True(result.Facts.ChildClosed && result.Facts.PipesDrained && result.Facts.RecordingConfirmed);
            Assert.True(result.Facts.Bridge is { IdentityMatched: true, ExitObserved: true });
            Assert.NotNull(result.Facts.CliExitObservedAt);
            Assert.Equal(1, result.Facts.MindReads); Assert.Equal(1, result.Facts.FileWrites);
            Assert.Equal("not reported", result.Facts.NativeTurnIds); Assert.Equal("not reported", result.Facts.NativeTailCompleteness);
            var source = Assert.IsType<ClaudeSourceObservation>(result.Source);
            var expected = Encoding.UTF8.GetBytes("// Synthetic emitted source: café 🌟\r\nnamespace Synthetic; public sealed class ImportBatch { }\r\n");
            Assert.Equal(expected, await File.ReadAllBytesAsync(source.SnapshotPath, ct)); Assert.Equal(ClaudeSourceCapture.Digest(expected), source.Digest);
            var after = (await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items;
            Assert.Equal(before.Select(item => item.Receipt), after.Take(before.Count).Select(item => item.Receipt));
            var added = after.Skip(before.Count).ToArray();
            var file = Assert.Single(added, item => item.Event.Kind == SceneKind.FileWritten);
            Assert.Equal(source.Recorded.Receipt, file.Receipt); Assert.Equal(ProjectionDisposition.Applied, file.Metadata.Projection);
            Assert.Single(added, item => item.Event.Kind == SceneKind.SessionStarted);
            var ended = Assert.Single(added, item => item.Event.Kind == SceneKind.SessionEnded && item.Event.Payload.GetProperty("origin").GetString() == "owned-cli-exit");
            Assert.Equal(result.Facts.CliExitObservedAt, ended.Event.At); Assert.True(ended.Event.Seq > file.Event.Seq); Assert.True(ended.Event.At <= file.Event.At);
            Assert.Single(added, item => item.Event.Kind == SceneKind.ToolReturned && item.Event.Payload.TryGetProperty("tool", out _));
            Assert.All(added.Where(item => item.Event.Payload.TryGetProperty("Cli", out _)), item => Assert.Equal(ProjectionDisposition.RawOnly, item.Metadata.Projection));
            var settings = added.Where(item => item.Event.Payload.TryGetProperty("Cli", out var cli) && cli.TryGetProperty("settings", out _)).ToArray();
            Assert.Collection(settings, startup =>
            {
                var reported = startup.Event.Payload.GetProperty("Cli").GetProperty("settings");
                Assert.Equal("fixture/reported-model", reported.GetProperty("model").GetString());
                Assert.Equal("default", reported.GetProperty("permissionMode").GetString());
                Assert.False(reported.TryGetProperty("effort", out _));
            }, completion =>
            {
                var reported = completion.Event.Payload.GetProperty("Cli").GetProperty("settings");
                Assert.Equal("fixture/reported-model", reported.GetProperty("model").GetString());
                Assert.Equal(1_000_000L, reported.GetProperty("contextWindow").GetInt64());
            });
            foreach (var item in settings)
            {
                var evidence = item.Event.Payload.GetProperty("Cli");
                var ordinal = evidence.GetProperty("ordinal").GetInt64();
                Assert.Same(item, Assert.Single(added, row => row.Event.Kind == SceneKind.HarnessObserved &&
                    row.Event.Payload.TryGetProperty("Cli", out var raw) && raw.GetProperty("ordinal").GetInt64() == ordinal));
                Assert.Equal(SceneEventValidation.CliFrameSourceId(evidence.GetProperty("run").GetString()!, ordinal, SceneKind.HarnessObserved),
                    item.Event.SourceId);
                var frame = await File.ReadAllBytesAsync(Path.Combine(run.PrivateDirectory!, "cli-recording",
                    ordinal.ToString("D20", System.Globalization.CultureInfo.InvariantCulture) + ".frame"), ct);
                Assert.Equal(ClaudeSourceCapture.Digest(frame), evidence.GetProperty("frameDigest").GetString());
            }
        }
        finally { await run.DisposeAsync(); }
        Assert.Throws<ObjectDisposedException>(() => { _ = run.ExecuteAsync(); });
    }

    [Theory]
    [InlineData(ClaudeCodingRole.Importer)]
    [InlineData(ClaudeCodingRole.Control)]
    public async Task RealHostInitialAssumptionIsHeadAndItsExactAcknowledgementIsThenRead(ClaudeCodingRole role)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(80)); var ct = timeout.Token;
        await using var fixture = await StandardCliRunTests.RealFixture.StartAsync(StandardCliHarness.ClaudeCode, ct, decisionKey: "synthetic.other", coding: true);
        var before = (await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items;
        var key = role == ClaudeCodingRole.Control ? "summary.format" : "import.checkpoint";
        const string assumption = "Synthetic initial rule with café 🌟.\r\nLiteral second line.";
        var diagnostics = new CodingCaptureDiagnostics("capture.initial-assumption." + role);
        var options = new ClaudeCodingOptions(LaunchOptions(role == ClaudeCodingRole.Control ? "coding-control-initial" : "coding-initial", fixture.Binding, key, productionBridge: true),
            role, "qualification", "Discover the relevant synthetic rule and produce the one source file.", Encoding.UTF8.GetBytes("Synthetic signatures only."), diagnostics.Wrap(fixture.RecordCodingAsync),
            async token => (await fixture.Store.ReadEventsAsync(0, 1000, token)).Items) { InitialAssumption = assumption, ObserveJournalValidation = diagnostics.ObserveJournalValidation, ObserveBoundedCleanup = diagnostics.ObserveBoundedCleanup };
        await using var run = new ClaudeCodingRun(options);
        var result = await run.ExecuteAsync(ct).WaitAsync(TimeSpan.FromSeconds(65));
        diagnostics.Report(diagnosticOutput, result, run.PrivateDirectory);
        Assert.Equal(ClaudeCodingState.Closed, result.Facts.State);
        Assert.True(result.Facts.Bridge is { IdentityMatched: true, ExitObserved: true }); Assert.Equal(1, result.Facts.MindReads);
        var added = (await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items.Skip(before.Count).ToArray();
        var proposed = Assert.Single(added, item => item.Event.Kind == SceneKind.InputNeeded);
        Assert.Equal(assumption, proposed.Event.Payload.GetProperty("Revision").GetProperty("text").GetString());
        var delivered = Assert.Single(added, item => item.Event.Kind == SceneKind.ToolReturned && item.Event.Payload.TryGetProperty("tool", out _));
        Assert.Equal(proposed.Event.Payload.GetProperty("Revision").GetProperty("id").GetString(), delivered.Event.Payload.GetProperty("Revision").GetProperty("id").GetString());
        Assert.Equal(key, delivered.Event.Payload.GetProperty("key").GetString()); Assert.Equal(ProjectionDisposition.Applied, proposed.Metadata.Projection);
        var heads = await fixture.Store.ListDecisionsAsync("qualification", ct); Assert.True(Assert.Single(heads, item => item.Key == key).Head.IsHead);
    }

    internal static StandardCliOptions LaunchOptions(string mode, StandardCliBinding? binding = null, string key = "import.checkpoint", bool productionBridge = false) => new(StandardCliHarness.ClaudeCode,
        StandardCliRunTests.Dotnet(), StandardCliRunTests.Dotnet(), productionBridge ? typeof(MindHost).Assembly.Location : typeof(SyntheticCliProgram).Assembly.Location, PrivateRoot(), key, binding ?? StandardCliProtocolTests.Binding())
    { Timeout = TimeSpan.FromSeconds(30), ExecutablePrefix = [typeof(SyntheticCliProgram).Assembly.Location, "--synthetic-cli", mode, "claude"] };
    internal static ClaudeCodingOptions CodingOptions(RecordingSink sink) => new(LaunchOptions("coding"), ClaudeCodingRole.Importer, "qualification", "Synthetic trusted task instructions.",
        Encoding.UTF8.GetBytes("Synthetic ABI only."), sink.Record, _ => Task.FromResult<IReadOnlyList<RecordedEvent>>(sink.Events.ToArray())) { ExpectedRevision = Rule };
    internal static string PrivateRoot()
    { var path = Path.Combine(StandardCliRunTests.Checkout(), "tests", "Constellate.Recorder.Hooks.Tests", "obj", "claude-capture", Guid.NewGuid().ToString("N")); StandardCliLaunch.RealPath(path); Directory.CreateDirectory(path); return path; }
    // One-shot deadline control for recorder semantic fixtures only; no observation clock is changed.
    internal sealed class ControlledRecorderDeadlineClock : TimeProvider
    {
        private readonly object sync = new();
        private readonly List<DeadlineTimer> timers = [];
        private readonly List<(long After, TaskCompletionSource<long> Signal)> waiting = [];
        private long registration, now;
        internal long Registration { get { lock (sync) return registration; } }
        internal TimeSpan Elapsed { get { lock (sync) return TimeSpan.FromTicks(now); } }
        internal Task<long> ActiveRegistrationAfterAsync(long after)
        {
            lock (sync)
            {
                var active = timers.FirstOrDefault(timer => timer.Armed && !timer.Disposed && timer.Registration > after);
                if (active is not null) return Task.FromResult(active.Registration);
                var signal = new TaskCompletionSource<long>(TaskCreationOptions.RunContinuationsAsynchronously);
                waiting.Add((after, signal)); return signal.Task;
            }
        }
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            ArgumentNullException.ThrowIfNull(callback);
            var timer = new DeadlineTimer(this, callback, state);
            timer.Change(dueTime, period); return timer;
        }
        internal void Advance(TimeSpan amount)
        {
            if (amount < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(amount));
            DeadlineTimer[] due;
            lock (sync)
            {
                now = checked(now + amount.Ticks);
                due = timers.Where(timer => timer.Armed && !timer.Disposed && timer.Due <= now).ToArray();
                foreach (var timer in due) { timer.Armed = false; timer.Firing++; }
            }
            foreach (var timer in due)
            {
                try { timer.Callback(timer.State); }
                finally
                {
                    TaskCompletionSource? drained = null;
                    lock (sync)
                    {
                        timer.Firing--;
                        if (timer.Disposed && timer.Firing == 0) drained = timer.Drained;
                    }
                    drained?.TrySetResult();
                }
            }
        }
        private bool Change(DeadlineTimer timer, TimeSpan dueTime, TimeSpan period)
        {
            if (period != Timeout.InfiniteTimeSpan || dueTime < TimeSpan.Zero && dueTime != Timeout.InfiniteTimeSpan)
                throw new ArgumentOutOfRangeException(nameof(dueTime));
            List<TaskCompletionSource<long>> ready = []; long id;
            lock (sync)
            {
                if (timer.Disposed) return false;
                timer.Armed = dueTime != Timeout.InfiniteTimeSpan;
                timer.Due = timer.Armed ? checked(now + dueTime.Ticks) : long.MaxValue;
                timer.Registration = id = ++registration;
                if (!timers.Contains(timer)) timers.Add(timer);
                if (timer.Armed)
                    for (var index = waiting.Count - 1; index >= 0; index--)
                        if (id > waiting[index].After) { ready.Add(waiting[index].Signal); waiting.RemoveAt(index); }
            }
            foreach (var signal in ready) signal.TrySetResult(id);
            if (dueTime == TimeSpan.Zero) Advance(TimeSpan.Zero);
            return true;
        }
        private ValueTask DisposeTimer(DeadlineTimer timer, bool wait)
        {
            lock (sync)
            {
                timer.Disposed = true; timer.Armed = false; timers.Remove(timer);
                if (!wait || timer.Firing == 0) return ValueTask.CompletedTask;
                timer.Drained ??= new(TaskCreationOptions.RunContinuationsAsynchronously);
                return new(timer.Drained.Task);
            }
        }
        private sealed class DeadlineTimer(ControlledRecorderDeadlineClock owner, TimerCallback callback, object? state) : ITimer
        {
            internal readonly TimerCallback Callback = callback;
            internal readonly object? State = state;
            internal long Registration, Due;
            internal bool Armed, Disposed;
            internal int Firing;
            internal TaskCompletionSource? Drained;
            public bool Change(TimeSpan dueTime, TimeSpan period) => owner.Change(this, dueTime, period);
            public void Dispose() => _ = owner.DisposeTimer(this, false);
            public ValueTask DisposeAsync() => owner.DisposeTimer(this, true);
        }
    }

    private static SceneEvent Start() => new(0, "cli:start:synthetic", DateTimeOffset.UtcNow, StandardCliProtocolTests.Binding().Workspace,
        StandardCliProtocolTests.Binding().Session, HarnessId.ClaudeCode, SceneKind.SessionStarted, Observed.Observed, JsonSerializer.SerializeToElement(new { }));
    internal static object Init() => new { type = "system", subtype = "init", session_id = "synthetic-native", tools = new[] { "Read", "Write", "mcp__constellate__list_decisions", "mcp__constellate__read_decision", "mcp__constellate__propose_revision" }, plugins = Array.Empty<object>(), mcp_servers = new[] { new { name = "constellate", status = "connected" } } };
    internal static object Use(string id, string name, object input) => new { type = "assistant", message = new { content = new[] { new { type = "tool_use", id, name, input } } } };
    internal static object Return(string id, object content, bool error = false) => new { type = "user", message = new { content = new[] { new { type = "tool_result", tool_use_id = id, content, is_error = error } } } };
    internal sealed class RecordingSink
    {
        internal List<RecordedEvent> Events { get; } = [];
        internal Task<RecordedEvent> Record(SceneEvent value, CancellationToken _)
        { var receipt = Events.SingleOrDefault(item => item.Event.SourceId == value.SourceId) ?? Receipt(value, Events.Count + 1); if (!Events.Contains(receipt)) Events.Add(receipt); return Task.FromResult(receipt); }
        internal static RecordedEvent Receipt(SceneEvent value, long seq) => new(value with { Seq = seq }, new("receipt:" + seq, value.Workspace, value.SourceId, seq),
            new(value.Payload.TryGetProperty("Cli", out _) ? ProjectionDisposition.RawOnly : ProjectionDisposition.Applied, ExportStatus.NotApplicable, false));
    }
}
