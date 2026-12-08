using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Xunit;
using Xunit.Abstractions;

namespace Constellate.Recorder.Hooks.Tests;

public sealed class ClaudeHandoffFileProtectionTests(ITestOutputHelper output)
{
    [Fact]
    public async Task FailureMarkerDuringActualPreHostLockWaitPreventsEveryPublication()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = deadline.Token;
        await using var fixture = await ControlledHandoffFileFixture.CreateAsync(ct, output);
        var canonicalEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var canonicalRelease = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var contended = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseLock = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var reads = 0; var callbacks = 0;
        var options = fixture.Options(async (observation, token) =>
        {
            Interlocked.Increment(ref callbacks);
            return await fixture.Service.ObserveFileAsync(fixture.Attempt, observation, token);
        }, async token =>
        {
            if (Interlocked.Increment(ref reads) == 2) { canonicalEntered.TrySetResult(); await canonicalRelease.Task; }
            return (await fixture.Store.ReadEventsAsync(0, 1000, token)).Items;
        }, acquirePublicationLock: async (directory, token) =>
        {
            FileStream? heldLock = null; FileStream? acquired = null; Task<FileStream>? originalAcquisition = null;
            try
            {
                heldLock = new FileStream(Path.Combine(directory, "capture.lock"), FileMode.Open, FileAccess.ReadWrite, FileShare.None);
                originalAcquisition = ClaudeFileCaptureFiles.LockAsync(directory, token);
                Assert.False(originalAcquisition.IsCompleted); // Actual original open failed against the held real handle.
                contended.TrySetResult(directory);
                await releaseLock.Task;
                heldLock.Dispose(); heldLock = null;
                acquired = await originalAcquisition;
                return acquired; // The production await-using owns this actual acquired handle.
            }
            finally
            {
                heldLock?.Dispose();
                if (acquired is null && originalAcquisition is not null)
                {
                    var settled = await originalAcquisition;
                    settled.Dispose();
                }
            }
        });
        await using var held = await ControlledHandoffFileRun.StartAsync(fixture, options, ct);
        try
        {
            await canonicalEntered.Task.WaitAsync(ct);
            await held.WaitReadyAsync(ct); // All native helper originals settled before the special pre-Host contention.
            canonicalRelease.TrySetResult();
            var admission = await Task.WhenAny(contended.Task, held.Original).WaitAsync(ct);
            Assert.Same(contended.Task, admission);
            var directory = await contended.Task;
            await ClaudeSubagentHookFiles.WriteNewAsync(Path.Combine(directory, "capture.failed"), "unconfirmed"u8.ToArray(), ct);
            releaseLock.TrySetResult();
            await held.ReleaseAsync();
            var result = await held.Original.WaitAsync(ct);
            Assert.True(result.ReadsCorrelated);
            Assert.True(result.Process!.ChildClosed && result.Process.PipesDrained);
            Assert.True(result.Files!.CaptureUnavailable);
            Assert.Empty(result.Files.Versions);
            output.WriteLine(JsonSerializer.Serialize(new { Stage = "pre-host-real-lock-contention",
                OriginalAcquisitionObservedIncomplete = true, FailureMarkerAddedAfterOldPrecheck = true,
                HostCallbacks = Volatile.Read(ref callbacks), CaptureUnavailable = result.Files.CaptureUnavailable }));
            Assert.Equal(0, Volatile.Read(ref callbacks));
            Assert.DoesNotContain((await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items,
                row => row.Event.Kind == SceneKind.FileWritten);
        }
        finally
        {
            canonicalRelease.TrySetResult(); releaseLock.TrySetResult();
        }
    }
    [Fact]
    public async Task LostReplyRecoversOnlyExactHostAdmittedOriginalAfterExitWithoutChangingFrozenResult()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = deadline.Token;
        await using var fixture = await ControlledHandoffFileFixture.CreateAsync(ct, output);
        var sends = new List<SceneEvent>(); var first = true;
        var options = fixture.Options(async (observation, token) =>
        {
            lock (sends) sends.Add(observation);
            var saved = await fixture.Service.ObserveFileAsync(fixture.Attempt, observation, token);
            if (first) { first = false; throw new IOException("controlled-lost-reply-after-real-commit"); }
            return saved;
        });
        await using var held = await ControlledHandoffFileRun.StartAsync(fixture, options, ct);
        await held.WaitReadyAsync(ct);
        await held.ReleaseAsync();
        var frozen = await held.Original.WaitAsync(ct);
        Assert.True(frozen.ReadsCorrelated);
        Assert.Empty(frozen.Files!.Versions);
        Assert.Equal(3, frozen.Files.UnconfirmedOperations);
        var before = (await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items.Where(item => item.Event.Kind == SceneKind.FileWritten).ToArray();
        var admitted = Assert.Single(before);
        Assert.True(fixture.Service.Status.RecipientEnded);
        var intents = Directory.GetFiles(Path.Combine(held.Run.PrivateDirectory, "cli-recording"), "*.pending.json")
            .ToDictionary(path => Path.GetFileName(path)!, File.ReadAllBytes);
        Assert.Equal(3, intents.Count);
        await Assert.ThrowsAsync<InvalidDataException>(() => held.Run.FlushFileObservationsAsync());
        var recovered = held.Run.CaptureFilesSnapshot()!;
        var version = Assert.Single(recovered.Versions);
        Assert.Equal("write-a", version.NativeCall);
        Assert.Equal(admitted.Receipt, version.Observation.Recorded.Receipt);
        Assert.True(admitted.Event.At.EqualsExact(version.Observation.Event.At));
        Assert.Equal(admitted.Event.SourceId, version.Observation.Event.SourceId);
        Assert.Equal(2, recovered.UnconfirmedOperations); // Later intents were never Host-admitted before exit.
        Assert.Empty(frozen.Files.Versions); // Explicit recovery never promotes the old unavailable snapshot.
        Assert.Equal(3, frozen.Files.UnconfirmedOperations);
        var after = (await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items.Where(item => item.Event.Kind == SceneKind.FileWritten).ToArray();
        Assert.Equal(admitted.Receipt, Assert.Single(after).Receipt);
        lock (sends)
        {
            Assert.Equal(3, sends.Count); // Original, exact admitted retry, then refused new post-end intent.
            Assert.Equal(SceneEventJson.Serialize(sends[0]), SceneEventJson.Serialize(sends[1]));
            Assert.True(sends[0].At.EqualsExact(sends[1].At));
        }
        foreach (var pair in intents)
            Assert.Equal(pair.Value, await File.ReadAllBytesAsync(Path.Combine(held.Run.PrivateDirectory, "cli-recording", pair.Key!), ct));
        output.WriteLine(JsonSerializer.Serialize(new { Stage = "explicit-lost-reply-recovery", RealHostCommit = true,
            ExactAdmittedRetry = true, NewPostEndIntentsRefused = true, OriginalSnapshotUnchanged = true,
            RecoveredVersions = recovered.Versions.Count, NativeModelExecuted = false }));
    }

    [Theory]
    [InlineData("capture-config")]
    [InlineData("helper-deps")]
    [InlineData("snapshot")]
    [InlineData("permissions")]
    [SymbolicLinkInlineData("helper-reparse")]
    [SymbolicLinkInlineData("candidate-reparse")]
    [SymbolicLinkInlineData("snapshot-reparse")]
    public async Task PrivateCaptureEditAcrossCanonicalWaitRefusesEverySendAndPreservesNewerState(string target)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = deadline.Token;
        await using var fixture = await ControlledHandoffFileFixture.CreateAsync(ct, output);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var reads = 0; var sends = 0;
        var options = fixture.Options(async (observation, token) =>
        {
            Interlocked.Increment(ref sends);
            return await fixture.Service.ObserveFileAsync(fixture.Attempt, observation, token);
        }, async token =>
        {
            if (Interlocked.Increment(ref reads) == 2) { entered.TrySetResult(); await release.Task; }
            return (await fixture.Store.ReadEventsAsync(0, 1000, token)).Items;
        });
        await using var held = await ControlledHandoffFileRun.StartAsync(fixture, options, ct);
        string? changedPath = null; byte[]? newer = null;
        try
        {
            await entered.Task.WaitAsync(ct);
            await held.WaitReadyAsync(ct); // All six actual helper processes have settled before editing their files.
            var capture = Path.Combine(held.Run.PrivateDirectory, "file-capture");
            changedPath = target switch
            {
                "capture-config" => Path.Combine(capture, "capture.json"),
                "helper-deps" or "helper-reparse" => Path.Combine(capture, "helper", "Constellate.Recorder.Hooks.deps.json"),
                "candidate-reparse" => Path.Combine(capture, "boundaries", "00000002.json"),
                _ => Path.Combine(capture, "boundaries", "00000002.bytes")
            };
            if (target.EndsWith("-reparse", StringComparison.Ordinal))
            {
                newer = await File.ReadAllBytesAsync(changedPath, ct);
                var redirect = Path.Combine(fixture.WitnessRoot, target + ".target");
                await File.WriteAllBytesAsync(redirect, newer, ct);
                File.Delete(changedPath); // This test's known private file only; original bytes retained at its known target.
                File.CreateSymbolicLink(changedPath, redirect);
                Assert.True((File.GetAttributes(changedPath) & FileAttributes.ReparsePoint) != 0);
            }
            else if (target == "permissions")
            {
                if (OperatingSystem.IsWindows())
                {
                    var file = new FileInfo(changedPath); var acl = file.GetAccessControl();
                    acl.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.AuthenticatedUserSid, null),
                        FileSystemRights.Read, AccessControlType.Allow));
                    file.SetAccessControl(acl);
                }
                else File.SetUnixFileMode(changedPath, File.GetUnixFileMode(changedPath) | UnixFileMode.GroupRead);
                newer = await File.ReadAllBytesAsync(changedPath, ct);
            }
            else
            {
                newer = target == "snapshot" ? Encoding.UTF8.GetBytes("newer private snapshot bytes") :
                    (await File.ReadAllBytesAsync(changedPath, ct)).Concat(" "u8.ToArray()).ToArray();
                await File.WriteAllBytesAsync(changedPath, newer, ct);
            }
        }
        finally { release.TrySetResult(); }
        await held.ReleaseAsync();
        var result = await held.Original.WaitAsync(ct);
        Assert.True(result.ReadsCorrelated);
        Assert.Equal(StandardCliOutcome.Completed, result.Process!.Outcome);
        Assert.True(result.Files!.CaptureUnavailable);
        Assert.Empty(result.Files.Versions);
        Assert.Equal(0, Volatile.Read(ref sends));
        Assert.DoesNotContain((await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items, row => row.Event.Kind == SceneKind.FileWritten);
        Assert.Equal(newer, await File.ReadAllBytesAsync(changedPath!, ct));
        if (target.EndsWith("-reparse", StringComparison.Ordinal))
            Assert.True((File.GetAttributes(changedPath!) & FileAttributes.ReparsePoint) != 0);
        if (target == "permissions")
        {
            if (OperatingSystem.IsWindows())
            {
                var sid = new SecurityIdentifier(WellKnownSidType.AuthenticatedUserSid, null);
                var retained = false;
                foreach (FileSystemAccessRule rule in new FileInfo(changedPath!).GetAccessControl().GetAccessRules(true, true, typeof(SecurityIdentifier)))
                    retained |= rule.IdentityReference == sid && rule.AccessControlType == AccessControlType.Allow;
                Assert.True(retained);
            }
            else Assert.True(File.GetUnixFileMode(changedPath!).HasFlag(UnixFileMode.GroupRead));
        }
    }

    [Fact]
    public async Task CancellationAndDisposalJoinTheAdmittedOriginalBeforeRecipientEnd()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        using var stop = new CancellationTokenSource(); var ct = deadline.Token;
        await using var fixture = await ControlledHandoffFileFixture.CreateAsync(ct, output);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var identityBound = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var observerFinished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<ClaudeBridgeExitFacts>? originalObserver = null;
        Exception? observerError = null;
        var options = fixture.Options(async (observation, token) =>
        {
            var saved = await fixture.Service.ObserveFileAsync(fixture.Attempt, observation, token);
            entered.TrySetResult(); await release.Task;
            return saved;
        }, observeBridge: async (scope, token) =>
        {
            try
            {
                originalObserver = CliBridgeObserver.ObserveAsync(scope, token, () =>
                {
                    output.WriteLine(JsonSerializer.Serialize(new { Stage = "real-observer-identity-bound", TokenCancelled = token.IsCancellationRequested }));
                    identityBound.TrySetResult();
                }, TimeSpan.FromSeconds(2)); // Existing production observer's exact default exit-observation budget.
                var facts = await originalObserver;
                output.WriteLine(JsonSerializer.Serialize(new { Stage = "real-observer-returned", OriginalTask = originalObserver.Status.ToString(), facts.OwnedClosed }));
                return facts;
            }
            catch (Exception error) when (error is not OutOfMemoryException)
            {
                observerError = error;
                output.WriteLine(JsonSerializer.Serialize(new { Stage = "real-observer-failed",
                    OriginalTask = originalObserver?.Status.ToString(), ExceptionCategory = Category(error), TokenCancelled = token.IsCancellationRequested }));
                throw;
            }
            finally { observerFinished.TrySetResult(); }
        });
        var held = await ControlledHandoffFileRun.StartAsync(fixture, options, stop.Token);
        Task? closing = null;
        Exception? bodyError = null; Exception? closingError = null; Exception? helperError = null;
        IOException? releaseError = null;
        ClaudeHandoffResult? result = null;
        try
        {
            try
            {
                await entered.Task.WaitAsync(ct);
                await held.WaitReadyAsync(ct);
                var observationAdmission = await Task.WhenAny(identityBound.Task, observerFinished.Task, held.Original).WaitAsync(ct);
                Assert.Same(identityBound.Task, observationAdmission);
                await identityBound.Task;
                stop.Cancel();
                closing = held.Run.DisposeAsync().AsTask();
                Assert.False(closing.IsCompleted);
                Assert.False(fixture.Service.Status.RecipientEnded);
                await Assert.ThrowsAsync<ObjectDisposedException>(() => held.Run.FlushFileObservationsAsync());
            }
            finally
            {
                release.TrySetResult();
                try { await held.ReleaseAsync(); }
                catch (IOException error) { releaseError = error; }
                finally
                {
                    try { result = await held.Original; }
                    finally
                    {
                        if (closing is not null)
                            try { await closing; }
                            catch (Exception error) when (error is not OutOfMemoryException) { closingError = error; }
                    }
                }
            }
            Assert.False(result!.ReadsCorrelated);
            Assert.True(result.Process!.ChildClosed);
            Assert.True(result.Process.PipesDrained);
            Assert.True(fixture.Service.Status.RecipientEnded);
            Assert.True(result.Files!.CaptureUnavailable);
            Assert.Empty(result.Files.Versions);
            Assert.Single((await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items, item => item.Event.Kind == SceneKind.FileWritten);
            output.WriteLine(JsonSerializer.Serialize(new { Stage = "admitted-original-joined-before-end",
                DisposedOwnerRefusesFlush = true, result.Process.ChildClosed, result.Process.PipesDrained, FrozenResultUnpromoted = true }));
        }
        catch (Exception error) when (error is not OutOfMemoryException) { bodyError = error; }
        finally
        {
            release.TrySetResult();
            try { await held.DisposeAsync(); }
            catch (Exception error) when (error is not OutOfMemoryException) { helperError = error; }
            output.WriteLine(JsonSerializer.Serialize(new { Stage = "cancellation-diagnostic-dispositions",
                ObserverTask = originalObserver?.Status.ToString(), ObserverCategory = Category(observerError),
                BodyCategory = Category(bodyError), ReleaseCategory = Category(releaseError), ReleaseHResult = releaseError?.HResult,
                ClosingCategory = Category(closingError), HelperDisposeCategory = Category(helperError),
                OriginalTask = held.Original.Status.ToString(), ClosingTask = closing?.Status.ToString(),
                RecipientEnded = fixture.Service.Status.RecipientEnded, ChildClosed = result?.Process?.ChildClosed,
                PipesDrained = result?.Process?.PipesDrained, Correlated = result?.ReadsCorrelated,
                BridgeReported = result?.Bridge is not null, Files = result?.Files?.Versions.Count }));
        }
        if (bodyError is not null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(bodyError).Throw();
        if (releaseError is not null)
        {
            // Only this already-joined cancelled owned child permits the observed broken-pipe release.
            Assert.True(stop.IsCancellationRequested);
            Assert.True(held.Original.IsCompletedSuccessfully);
            Assert.True(result!.Process!.ChildClosed && result.Process.PipesDrained);
            Assert.True(releaseError.HResult == unchecked((int)0x8007006D) || releaseError.Message == "Pipe is broken.",
                "Unexpected cancellation-release IO category");
        }
        Assert.Null(observerError); Assert.Null(closingError); Assert.Null(helperError);
        Assert.NotNull(originalObserver); Assert.Equal(TaskStatus.RanToCompletion, originalObserver.Status);
        var bridge = Assert.IsType<ClaudeBridgeExitFacts>(result!.Bridge);
        Assert.True(bridge.OwnedClosed); Assert.Equal(await originalObserver, bridge);
        Assert.False(result.ReadsCorrelated);
        Assert.True(result.Files!.CaptureUnavailable);
        Assert.Empty(result.Files.Versions);

        static string? Category(Exception? error) => error switch
        {
            null => null, OperationCanceledException => "cancelled", ObjectDisposedException => "disposed",
            InvalidDataException => "invalid-data", IOException => "io", _ => "other"
        };
    }

    [Theory]
    [InlineData("equal")]
    [InlineData("nested")]
    [InlineData("ancestor")]
    public async Task OverlappingPrivateRootsAreRejectedBeforeWritingLaunchFiles(string shape)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = deadline.Token;
        await using var fixture = await ControlledHandoffFileFixture.CreateAsync(ct, output);
        var parent = shape switch { "equal" => fixture.Checkout, "nested" => Path.Combine(fixture.Checkout, "private"), _ => fixture.Root };
        var before = Directory.GetFileSystemEntries(fixture.Checkout, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal).ToArray();
        var options = fixture.Options((observation, token) => fixture.Service.ObserveFileAsync(fixture.Attempt, observation, token), privateParent: parent);
        await Assert.ThrowsAnyAsync<InvalidDataException>(() => ClaudeHandoffRun.PrepareAsync(options, ct));
        Assert.Equal(before, Directory.GetFileSystemEntries(fixture.Checkout, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal));
        Assert.False(fixture.Service.Status.RecipientEnded);
    }

    [Fact]
    public async Task DefaultModeStillDisablesHooksAndHasNoFileCapturePlan()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = deadline.Token;
        await using var fixture = await ControlledHandoffFileFixture.CreateAsync(ct, output);
        var options = fixture.Options((observation, token) => fixture.Service.ObserveFileAsync(fixture.Attempt, observation, token), observeFiles: false);
        var launch = await StandardCliLaunch.PrepareRecipientAsync(options, ct);
        Assert.Null(launch.FileCapture);
        using var settings = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(launch.Directory, "settings.json"), ct));
        Assert.True(settings.RootElement.GetProperty("disableAllHooks").GetBoolean());
        Assert.False(settings.RootElement.TryGetProperty("hooks", out _));
    }
}