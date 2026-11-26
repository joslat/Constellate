using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.Json;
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
            var result = await original.WaitAsync(timeout.Token);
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
            var resultBytes = JsonSerializer.Serialize(result); var observationBytes = JsonSerializer.Serialize(observation);
            await owner.DisposeAsync().AsTask().WaitAsync(timeout.Token);
            Assert.Equal(resultBytes, JsonSerializer.Serialize(result));
            Assert.Equal(observationBytes, JsonSerializer.Serialize(observation));
        }
        finally { await owner.DisposeAsync(); }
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