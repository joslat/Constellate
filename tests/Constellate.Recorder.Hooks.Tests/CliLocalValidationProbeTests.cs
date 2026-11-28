using System.Diagnostics;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed class CliLocalValidationProbeTests
{
    [Fact]
    public async Task ThrowingObserversAndClockCannotApproveTamperingOrFailIntactValidation()
    {
        var root = CliOutboxRecoveryTests.PrivateRun();
        CliJournalValidationObservation? captured = null;
        var clock = new CountingThrowingClock();
        using var journal = CliOutboxJournal.Create(root, "run:local-validation-probe", CliOutboxRecoveryTests.Binding(),
            value => { captured = value; throw new InvalidOperationException("controlled observer failure"); }, clock);
        var manifest = Path.Combine(journal.Directory, "manifest.json");
        var originalBytes = await File.ReadAllBytesAsync(manifest);
        var clockCallsBeforeRead = clock.TimestampCalls;
        Assert.Empty(await journal.ReadEntriesAsync());
        Assert.Equal(clockCallsBeforeRead, clock.TimestampCalls);
        Assert.Null(captured);
        await journal.RequireUnchangedAsync();
        Assert.Equal(originalBytes, await File.ReadAllBytesAsync(manifest));
        var first = Assert.IsType<CliJournalValidationObservation>(captured);
        Assert.Equal(1, first.Entered); Assert.Equal(1, first.Completed); Assert.Equal(0, first.Failed);
        Assert.Equal(0, first.Timed); Assert.Equal(1, first.TimingUnavailable);
        Assert.Null(first.InclusiveTotalMilliseconds); Assert.Null(first.InclusiveMaxMilliseconds);
        var firstCatalog = AssertUnavailablePhase(first.Catalog);
        var firstFileGuard = AssertUnavailablePhase(first.FileGuard);
        var firstReadHash = AssertUnavailablePhase(first.ReadHash);
        _ = AssertUnavailableGuardDetails(first.FileGuardDetails);
        Assert.True(firstCatalog.Completed > 0); Assert.Equal(0, firstCatalog.Failed);
        Assert.True(firstFileGuard.Completed > 0); Assert.Equal(0, firstFileGuard.Failed);
        Assert.True(firstReadHash.Completed > 0); Assert.Equal(0, firstReadHash.Failed);
        var firstBytes = JsonSerializer.Serialize(first);
        var newer = originalBytes.Concat(new byte[] { 32 }).ToArray();
        await File.WriteAllBytesAsync(manifest, newer);
        await Assert.ThrowsAsync<InvalidDataException>(() => journal.RequireUnchangedAsync());
        var failed = Assert.IsType<CliJournalValidationObservation>(captured);
        Assert.Equal(2, failed.Entered); Assert.Equal(1, failed.Completed); Assert.Equal(1, failed.Failed);
        Assert.Equal(0, failed.Timed); Assert.Equal(2, failed.TimingUnavailable);
        Assert.Null(failed.InclusiveTotalMilliseconds); Assert.Null(failed.InclusiveMaxMilliseconds);
        _ = AssertUnavailablePhase(failed.Catalog); _ = AssertUnavailablePhase(failed.FileGuard);
        var failedReadHash = AssertUnavailablePhase(failed.ReadHash);
        _ = AssertUnavailableGuardDetails(failed.FileGuardDetails);
        Assert.True(failedReadHash.Failed > firstReadHash.Failed);
        Assert.Equal(newer, await File.ReadAllBytesAsync(manifest));
        Assert.Equal(firstBytes, JsonSerializer.Serialize(first));
    }

    [Fact]
    public async Task PermissionTamperingIsRejectedWithoutRepairWhenClockAndObserverThrow()
    {
        var root = CliOutboxRecoveryTests.PrivateRun();
        CliJournalValidationObservation? captured = null;
        using var journal = CliOutboxJournal.Create(root, "run:permission-validation-probe", CliOutboxRecoveryTests.Binding(),
            value => { captured = value; throw new InvalidOperationException("controlled observer failure"); }, new CountingThrowingClock());
        var manifest = Path.Combine(journal.Directory, "manifest.json");
        var originalBytes = await File.ReadAllBytesAsync(manifest);
        await journal.RequireUnchangedAsync();
        var first = Assert.IsType<CliJournalValidationObservation>(captured);
        var firstDetails = AssertUnavailableGuardDetails(first.FileGuardDetails);
        var firstBytes = JsonSerializer.Serialize(first);
        byte[]? newerAcl = null;
        UnixFileMode? newerMode = null;
        if (OperatingSystem.IsWindows())
        {
            var info = new FileInfo(manifest); var acl = info.GetAccessControl();
            var originalAcl = acl.GetSecurityDescriptorBinaryForm();
            acl.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier("S-1-5-11"),
                FileSystemRights.ReadData, AccessControlType.Allow));
            info.SetAccessControl(acl);
            newerAcl = info.GetAccessControl().GetSecurityDescriptorBinaryForm();
            Assert.False(originalAcl.AsSpan().SequenceEqual(newerAcl));
        }
        else
        {
            var originalMode = File.GetUnixFileMode(manifest);
            File.SetUnixFileMode(manifest, originalMode | UnixFileMode.OtherRead);
            newerMode = File.GetUnixFileMode(manifest);
            Assert.NotEqual(originalMode, newerMode);
        }
        await Assert.ThrowsAsync<InvalidDataException>(() => journal.RequireUnchangedAsync());
        var failed = Assert.IsType<CliJournalValidationObservation>(captured);
        Assert.True(failed.Failed > first.Failed);
        Assert.Equal(first.Completed, failed.Completed);
        _ = AssertUnavailablePhase(failed.FileGuard);
        var failedDetails = AssertUnavailableGuardDetails(failed.FileGuardDetails);
        if (OperatingSystem.IsWindows())
        {
            Assert.True(failedDetails.WindowsAclValidation!.Failed > firstDetails.WindowsAclValidation!.Failed);
            Assert.Equal(newerAcl, new FileInfo(manifest).GetAccessControl().GetSecurityDescriptorBinaryForm());
        }
        else
        {
            Assert.Equal(newerMode, File.GetUnixFileMode(manifest));
            Assert.Null(failedDetails.WindowsAclAcquisition); Assert.Null(failedDetails.WindowsAclValidation);
        }
        Assert.Equal(originalBytes, await File.ReadAllBytesAsync(manifest));
        Assert.Equal(firstBytes, JsonSerializer.Serialize(first));
    }

    [Fact]
    public async Task HeldOriginalConsumerKeepsBoundedUncertaintyAndSnapshotAfterThrowingObserverAndLateJoin()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        CliBoundedCleanupObservation? captured = null;
        var launch = await StandardCliLaunch.PrepareAsync(new(StandardCliHarness.ClaudeCode,
            StandardCliRunTests.Dotnet(), StandardCliRunTests.Dotnet(), typeof(SyntheticCliProgram).Assembly.Location,
            ClaudeCaptureTests.PrivateRoot(), "qualification.rule", StandardCliProtocolTests.Binding())
        {
            Timeout = TimeSpan.FromSeconds(30),
            ExecutablePrefix = [typeof(SyntheticCliProgram).Assembly.Location, "--synthetic-cli", "frames", "claude"]
        }, timeout.Token);
        var consumer = new CliFrameConsumer((_, _, _) => { entered.TrySetResult(); return release.Task; }, () => false, () => true);
        var owner = new OwnedStandardCliRun(launch, consumer, value =>
        { Interlocked.Exchange(ref captured, value); throw new InvalidOperationException("controlled observer failure"); });
        var original = owner.ExecuteAsync(_ => Task.CompletedTask, timeout.Token);
        try
        {
            var admission = await Task.WhenAny(entered.Task, original).WaitAsync(timeout.Token);
            Assert.True(ReferenceEquals(entered.Task, admission), "fixture:original-completed-before-consumer-admission");
            await entered.Task;
            // The original 30s operation and unchanged 10s cleanup stay inside this existing 45s fixture watchdog.
            var result = await original.WaitAsync(timeout.Token);
            Assert.False(timeout.IsCancellationRequested);
            Assert.Equal(StandardCliOutcome.CleanupUncertain, result.Outcome);
            Assert.True(result.ChildClosed); Assert.False(result.PipesDrained); Assert.Equal(0, result.ExitCode);
            var observation = Assert.IsType<CliBoundedCleanupObservation>(Volatile.Read(ref captured));
            Assert.Equal("pipes", observation.WaitStage); Assert.Equal("timeout", observation.Disposition);
            Assert.Equal(nameof(TimeoutException), observation.ExceptionCategory);
            Assert.NotEqual(nameof(TaskStatus.RanToCompletion), observation.StdoutTaskStatus); Assert.Null(observation.StdoutResult);
            Assert.Equal(nameof(TaskStatus.RanToCompletion), observation.StderrTaskStatus); Assert.True(observation.StderrResult);
            Assert.Equal(nameof(TaskStatus.RanToCompletion), observation.ExitTaskStatus);
            Assert.Equal(nameof(TaskStatus.RanToCompletion), observation.StartTaskStatus);
            Assert.Equal(0, observation.CaptureFailure); Assert.True(observation.StopUncertain);
            Assert.Throws<InvalidOperationException>(() => { _ = owner.CaptureStdoutForTest(Stream.Null, consumer); });
            AssertStdout(observation.Stdout, "consumer", 1, false);
            var observationBytes = JsonSerializer.Serialize(observation); var resultBytes = JsonSerializer.Serialize(result);
            var close = owner.DisposeAsync().AsTask(); Assert.False(close.IsCompleted);
            release.TrySetResult(); await close.WaitAsync(timeout.Token);
            Assert.Same(observation, Volatile.Read(ref captured));
            Assert.Equal(observationBytes, JsonSerializer.Serialize(observation));
            Assert.Equal(resultBytes, JsonSerializer.Serialize(result));
            Assert.Equal(StandardCliOutcome.CleanupUncertain, result.Outcome); Assert.False(result.PipesDrained);
        }
        finally { release.TrySetResult(); await owner.DisposeAsync(); }
    }

    [Fact]
    public async Task CleanupObserverCannotChangeFrozenSuccessByMutatingConsumerAndThrowing()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var consumerFailed = 0; var observerCalls = 0;
        CliBoundedCleanupObservation? captured = null;
        var launch = await StandardCliLaunch.PrepareAsync(new(StandardCliHarness.ClaudeCode,
            StandardCliRunTests.Dotnet(), StandardCliRunTests.Dotnet(), typeof(SyntheticCliProgram).Assembly.Location,
            ClaudeCaptureTests.PrivateRoot(), "qualification.rule", StandardCliProtocolTests.Binding())
        {
            Timeout = TimeSpan.FromSeconds(30),
            ExecutablePrefix = [typeof(SyntheticCliProgram).Assembly.Location, "--synthetic-cli", "frames", "claude"]
        }, timeout.Token);
        var consumer = new CliFrameConsumer((_, _, _) => { entered.TrySetResult(); return Task.CompletedTask; },
            () => Volatile.Read(ref consumerFailed) != 0, () => true);
        var owner = new OwnedStandardCliRun(launch, consumer, value =>
        {
            Interlocked.Exchange(ref captured, value); Interlocked.Increment(ref observerCalls);
            Interlocked.Exchange(ref consumerFailed, 1);
            throw new InvalidOperationException("controlled observer failure");
        });
        var original = owner.ExecuteAsync(_ => Task.CompletedTask, timeout.Token);
        try
        {
            var admission = await Task.WhenAny(entered.Task, original).WaitAsync(timeout.Token);
            Assert.True(ReferenceEquals(entered.Task, admission), "fixture:original-completed-before-consumer-admission");
            await entered.Task;
            var result = await original.WaitAsync(timeout.Token);
            Assert.Equal(1, Volatile.Read(ref observerCalls)); Assert.Equal(1, Volatile.Read(ref consumerFailed));
            var observation = Assert.IsType<CliBoundedCleanupObservation>(Volatile.Read(ref captured));
            Assert.Equal("completed", observation.Disposition); Assert.Null(observation.ExceptionCategory);
            Assert.True(observation.StdoutResult); Assert.True(observation.StderrResult);
            Assert.Equal(0, observation.CaptureFailure); Assert.False(observation.StopUncertain);
            Assert.Equal(StandardCliOutcome.Completed, result.Outcome);
            Assert.Equal(0, result.ExitCode); Assert.True(result.ChildClosed); Assert.True(result.PipesDrained);
            Assert.False(result.CallOutcomeUncertain);
            AssertStdout(observation.Stdout, "flush-or-output-disposal", 2, true);
            var resultBytes = JsonSerializer.Serialize(result); var observationBytes = JsonSerializer.Serialize(observation);
            await owner.DisposeAsync().AsTask().WaitAsync(timeout.Token);
            Assert.Equal(resultBytes, JsonSerializer.Serialize(result));
            Assert.Equal(observationBytes, JsonSerializer.Serialize(observation));
        }
        finally { await owner.DisposeAsync(); }
    }
    [Theory]
    [InlineData(1, false)]
    [InlineData(2, false)]
    [InlineData(1, true)]
    public async Task CaptureAfterOriginalChildExitUsesTheOriginalOperationBudgetAndCancellation(long heldOrdinal, bool cancelAfterExit)
    {
        using var watchdog = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        using var operationCancellation = new CancellationTokenSource();
        var startEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var consumerEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseConsumer = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var launch = await StandardCliLaunch.PrepareAsync(new(StandardCliHarness.ClaudeCode,
            StandardCliRunTests.Dotnet(), StandardCliRunTests.Dotnet(), typeof(SyntheticCliProgram).Assembly.Location,
            ClaudeCaptureTests.PrivateRoot(), "qualification.rule", StandardCliProtocolTests.Binding())
        {
            Timeout = TimeSpan.FromSeconds(30),
            ExecutablePrefix = [typeof(SyntheticCliProgram).Assembly.Location, "--synthetic-cli", "frames", "claude"]
        }, watchdog.Token);
        var callbacks = 0; CliBoundedCleanupObservation? captured = null;
        var consumer = new CliFrameConsumer((_, ordinal, _) =>
        {
            Interlocked.Increment(ref callbacks);
            if (ordinal != heldOrdinal) return Task.CompletedTask;
            consumerEntered.TrySetResult(); return releaseConsumer.Task;
        }, () => false, () => Volatile.Read(ref callbacks) == 2);
        var owner = new OwnedStandardCliRun(launch, consumer, value => Volatile.Write(ref captured, value));
        var operationStarted = Stopwatch.GetTimestamp();
        var original = owner.ExecuteAsync(_ => { startEntered.TrySetResult(); return Task.CompletedTask; }, operationCancellation.Token);
        try
        {
            await startEntered.Task.WaitAsync(watchdog.Token);
            var originalExit = Assert.IsAssignableFrom<Task>(owner.OriginalExitForTest);
            Assert.Same(originalExit, owner.OriginalExitForTest);
            await consumerEntered.Task.WaitAsync(watchdog.Token);
            await originalExit.WaitAsync(watchdog.Token);
            Assert.True(originalExit.IsCompletedSuccessfully); Assert.NotNull(owner.ExitObservedAt);
            Assert.False(original.IsCompleted);
            AssertStdout(owner.SnapshotStdoutProgressForTest(), "consumer", heldOrdinal, heldOrdinal == 2);
            if (cancelAfterExit)
            {
                operationCancellation.Cancel();
                Assert.True(operationCancellation.IsCancellationRequested);
            }
            else
            {
                // Deliberately exceed the existing 10s post-exit cleanup window, not the original 30s operation budget.
                await Task.Delay(TimeSpan.FromSeconds(11), watchdog.Token);
                Assert.True(Stopwatch.GetElapsedTime(operationStarted) < launch.Options.Timeout,
                    "fixture:consumer-release-would-exceed-original-operation-budget");
                Assert.False(original.IsCompleted);
            }
            releaseConsumer.TrySetResult();
            var result = await original.WaitAsync(watchdog.Token);
            Assert.Equal(cancelAfterExit ? StandardCliOutcome.Cancelled : StandardCliOutcome.Completed, result.Outcome);
            Assert.Equal(0, result.ExitCode); Assert.True(result.ChildClosed); Assert.True(result.PipesDrained);
            Assert.Equal(2, Volatile.Read(ref callbacks));
            var observation = Assert.IsType<CliBoundedCleanupObservation>(Volatile.Read(ref captured));
            Assert.Equal("completed", observation.Disposition); Assert.False(observation.StopUncertain);
            Assert.True(observation.StdoutResult); Assert.True(observation.StderrResult);
            AssertStdout(observation.Stdout, "flush-or-output-disposal", 2, true);
            Assert.False(watchdog.IsCancellationRequested);
        }
        finally
        {
            releaseConsumer.TrySetResult(); operationCancellation.Cancel();
            try { await original.WaitAsync(TimeSpan.FromSeconds(15)); }
            finally
            {
                var originalClose = owner.DisposeAsync().AsTask();
                await originalClose.WaitAsync(TimeSpan.FromSeconds(5));
            }
        }
    }

    [Theory]
    [InlineData("validate", "validate-options", "invalid-data")]
    [InlineData("prepare", "prepare-launch", "io")]
    public async Task PreOwnerRefusalsKeepNoStartAndReportOnlyFixedFirstFailure(string scenario, string stage, string category)
    {
        const string canary = "private-preowner-canary-should-not-be-exported";
        var parent = ClaudeCaptureTests.PrivateRoot();
        var privateParent = Path.Combine(parent, canary);
        var originalBytes = Encoding.UTF8.GetBytes("controlled file blocks a directory");
        if (scenario == "prepare") await File.WriteAllBytesAsync(privateParent, originalBytes);
        var calls = 0; var reads = 0;
        var launch = new StandardCliOptions(StandardCliHarness.ClaudeCode, StandardCliRunTests.Dotnet(),
            StandardCliRunTests.Dotnet(), typeof(SyntheticCliProgram).Assembly.Location, privateParent,
            "import.checkpoint", StandardCliProtocolTests.Binding());
        var options = new ClaudeCodingOptions(launch, ClaudeCodingRole.Importer, "task:preowner",
            "Controlled no-start refusal.", scenario == "validate" ? ReadOnlyMemory<byte>.Empty : Encoding.UTF8.GetBytes("fixed API"),
            (_, _) => { Interlocked.Increment(ref calls); throw new InvalidOperationException("sink must not run"); },
            _ => { Interlocked.Increment(ref reads); return Task.FromResult<IReadOnlyList<RecordedEvent>>([]); });
        await using var run = new ClaudeCodingRun(options);
        var original = run.ExecuteAsync();
        var result = await original.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Same(original, run.ExecuteAsync());
        Assert.Equal(ClaudeCodingState.Unconfirmed, result.Facts.State);
        Assert.Null(result.Facts.ProcessOutcome); Assert.False(result.Facts.ProcessStarted);
        Assert.False(result.Facts.ChildClosed); Assert.False(result.Facts.PipesDrained);
        Assert.False(result.Facts.RecordingConfirmed); Assert.Null(run.PrivateDirectory);
        Assert.Equal(0, Volatile.Read(ref calls)); Assert.Equal(0, Volatile.Read(ref reads));
        if (scenario == "prepare") Assert.Equal(originalBytes, await File.ReadAllBytesAsync(privateParent));
        else Assert.False(Path.Exists(privateParent));
        var failure = Assert.IsType<CliPreOwnerFailure>(result.Facts.PreOwnerFailure);
        Assert.Equal(stage, failure.Stage); Assert.Equal(category, failure.Category);
        if (scenario == "prepare") Assert.NotNull(failure.IOExceptionHResult);
        else Assert.Null(failure.IOExceptionHResult);
        var frozen = JsonSerializer.Serialize(failure);
        using var detail = JsonDocument.Parse(frozen);
        Assert.Equal(new[] { "Category", "IOExceptionHResult", "Stage" },
            detail.RootElement.EnumerateObject().Select(property => property.Name).Order().ToArray());
        Assert.DoesNotContain(canary, frozen, StringComparison.Ordinal);
        Assert.DoesNotContain(privateParent, frozen, StringComparison.Ordinal);
        await run.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(frozen, JsonSerializer.Serialize(result.Facts.PreOwnerFailure));
    }

    [Theory]
    [InlineData("read", "read", 0, false)]
    [InlineData("consumer", "consumer", 1, false)]
    [InlineData("eof-consumer", "consumer", 1, true)]
    [InlineData("eof", "flush-or-output-disposal", 1, true)]
    public async Task ExactCaptureTaskDistinguishesBlockedReadConsumerAndObservedEof(string scenario, string region, long ordinal, bool eof)
    {
        using var watchdog = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var consumerEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseConsumer = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var prefix = scenario == "read" ? "" : scenario == "eof-consumer" ? "{}" : "{}\n";
        using var source = new GatedReadStream(Encoding.UTF8.GetBytes(prefix));
        var launch = await StandardCliLaunch.PrepareAsync(new(StandardCliHarness.ClaudeCode,
            StandardCliRunTests.Dotnet(), StandardCliRunTests.Dotnet(), typeof(SyntheticCliProgram).Assembly.Location,
            ClaudeCaptureTests.PrivateRoot(), "qualification.rule", StandardCliProtocolTests.Binding()), watchdog.Token);
        var callbacks = 0;
        var consumer = new CliFrameConsumer((_, _, _) =>
        {
            Interlocked.Increment(ref callbacks); consumerEntered.TrySetResult();
            return scenario == "eof" ? Task.CompletedTask : releaseConsumer.Task;
        }, () => false, () => true);
        var owner = new OwnedStandardCliRun(launch, consumer, persistRawOutput: false);
        var original = owner.CaptureStdoutForTest(source, consumer);
        try
        {
            Assert.Throws<InvalidOperationException>(() => { _ = owner.CaptureStdoutForTest(Stream.Null, consumer); });
            Assert.Throws<InvalidOperationException>(() => { _ = owner.ExecuteAsync(_ => Task.CompletedTask); });
            if (scenario is "read" or "eof" or "eof-consumer")
                await source.ReadEntered.Task.WaitAsync(watchdog.Token);
            else await consumerEntered.Task.WaitAsync(watchdog.Token);
            Assert.False(original.IsCompleted);
            Assert.Throws<InvalidOperationException>(() => { _ = owner.DisposeAsync(); });
            if (scenario is "eof" or "eof-consumer")
            {
                source.ReleaseRead.TrySetResult();
                if (scenario == "eof") Assert.True(await original.WaitAsync(watchdog.Token));
                else await consumerEntered.Task.WaitAsync(watchdog.Token);
            }
            Assert.Null(owner.ProcessId);
            Assert.Equal(scenario == "read" ? 0 : 1, Volatile.Read(ref callbacks));
            Assert.False(File.Exists(Path.Combine(launch.Directory, "stdout.jsonl")));
            var snapshot = AssertStdout(owner.SnapshotStdoutProgressForTest(), region, ordinal, eof);
            var frozen = JsonSerializer.Serialize(snapshot);
            source.ReleaseRead.TrySetResult(); releaseConsumer.TrySetResult();
            Assert.True(await original.WaitAsync(watchdog.Token));
            Assert.Equal(frozen, JsonSerializer.Serialize(snapshot));
            Assert.Throws<InvalidOperationException>(() => { _ = owner.ExecuteAsync(_ => Task.CompletedTask); });
        }
        finally
        {
            source.ReleaseRead.TrySetResult(); releaseConsumer.TrySetResult();
            // This exact original task is not owned by DisposeAsync's process join.
            await original.WaitAsync(TimeSpan.FromSeconds(5));
            await owner.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));
        }
    }

    private static CliStdoutProgress AssertStdout(CliStdoutProgress? value, string region, long ordinal, bool eof)
    {
        var snapshot = Assert.IsType<CliStdoutProgress>(value);
        Assert.Equal(region, snapshot.LastRegion);
        Assert.Equal(ordinal, snapshot.LastAttemptedOrdinal); Assert.Equal(eof, snapshot.EofObserved);
        return snapshot;
    }

    private sealed class GatedReadStream(byte[] prefix) : Stream
    {
        private bool prefixRead;
        internal TaskCompletionSource ReadEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource ReleaseRead { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (!prefixRead && prefix.Length != 0)
            {
                prefixRead = true; prefix.AsMemory().CopyTo(buffer); return prefix.Length;
            }
            ReadEntered.TrySetResult();
            await ReleaseRead.Task.WaitAsync(cancellationToken); return 0;
        }
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    private static CliJournalValidationPhaseObservation AssertUnavailablePhase(CliJournalValidationPhaseObservation? value)
    {
        var phase = Assert.IsType<CliJournalValidationPhaseObservation>(value);
        Assert.True(phase.Entered > 0); Assert.Equal(phase.Entered, phase.Completed + phase.Failed);
        Assert.Equal(0, phase.Timed); Assert.Equal(phase.Completed + phase.Failed, phase.TimingUnavailable);
        Assert.Null(phase.InclusiveTotalMilliseconds); Assert.Null(phase.InclusiveMaxMilliseconds);
        return phase;
    }
    private static CliFileGuardObservation AssertUnavailableGuardDetails(CliFileGuardObservation? value)
    {
        var details = Assert.IsType<CliFileGuardObservation>(value);
        _ = AssertUnavailablePhase(details.Path);
        if (OperatingSystem.IsWindows())
        {
            _ = AssertUnavailablePhase(details.WindowsAclAcquisition);
            _ = AssertUnavailablePhase(details.WindowsAclValidation);
        }
        else
        {
            Assert.Null(details.WindowsAclAcquisition); Assert.Null(details.WindowsAclValidation);
        }
        return details;
    }
    private sealed class CountingThrowingClock : TimeProvider
    {
        private int timestampCalls;
        internal int TimestampCalls => Volatile.Read(ref timestampCalls);
        public override long GetTimestamp()
        {
            Interlocked.Increment(ref timestampCalls);
            throw new InvalidOperationException("controlled unavailable clock");
        }
    }
}