using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed class CliOutboxRecoveryTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task UnresolvedPrefixCannotTransmitALaterLiteralEnd(bool pending)
    {
        var root = PrivateRun(); var first = Event("first"); var later = Event("end", SceneKind.SessionEnded);
        var response = new TaskCompletionSource<RecordedEvent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var admitted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var clock = new ClaudeCaptureTests.ControlledRecorderDeadlineClock(); var watchdog = TimeSpan.FromSeconds(5);
        TaskCompletionSource<long>? beforeSend = null;
        var calls = new List<string>();
        var recorder = new CliEventRecorder(root, "run:prefix", Binding(), (value, _) =>
        {
            calls.Add(value.SourceId);
            if (value.SourceId == first.SourceId)
            {
                admitted.TrySetResult();
                return pending ? response.Task : Task.FromException<RecordedEvent>(new IOException());
            }
            return Task.FromResult(ClaudeCaptureTests.RecordingSink.Receipt(value, 2));
        }, TimeSpan.FromMilliseconds(30), observeJournalValidation: validation =>
        {
            if (validation.Failed == 0 && !response.Task.IsCompleted)
                Volatile.Read(ref beforeSend)?.TrySetResult(clock.Registration);
        }, deadlineClock: clock);
        try
        {
            var validation = new TaskCompletionSource<long>(TaskCreationOptions.RunContinuationsAsynchronously);
            Volatile.Write(ref beforeSend, validation);
            var firstAttempt = recorder.RecordAsync(first, ProjectionDisposition.Applied);
            await admitted.Task.WaitAsync(watchdog);
            if (pending)
            {
                var epoch = await validation.Task.WaitAsync(watchdog);
                await clock.ActiveRegistrationAfterAsync(epoch).WaitAsync(watchdog);
                Assert.False(response.Task.IsCompleted);
                clock.Advance(TimeSpan.FromMilliseconds(30));
            }
            try { await firstAttempt.WaitAsync(watchdog); } catch { /* Inspect admission before classifying the same original failure. */ }
            Assert.True(calls.Count == 1 && calls[0] == first.SourceId,
                "fixture:prefix-first-sink-admission:" + (recorder.LastFailure ?? "not reported"));
            await Assert.ThrowsAsync<InvalidDataException>(() => firstAttempt).WaitAsync(watchdog);
            Assert.Equal(pending ? "sink-response:timeout" : "sink-response:io", recorder.LastFailure);
            Assert.Equal(pending ? TimeSpan.FromMilliseconds(30) : TimeSpan.Zero, clock.Elapsed);
            await Assert.ThrowsAsync<InvalidDataException>(() => recorder.RecordAsync(later, ProjectionDisposition.Applied)).WaitAsync(watchdog);
            Assert.Equal(new[] { first.SourceId }, calls);
        }
        finally
        {
            response.TrySetResult(ClaudeCaptureTests.RecordingSink.Receipt(first, 1));
            var originalClose = recorder.DisposeAsync().AsTask();
            await originalClose.WaitAsync(watchdog);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RestartReconcilesAnUnacknowledgedIntentWithoutOriginalEntries(bool committed)
    {
        var root = PrivateRun(); var value = Event("restart"); var ledger = new ClaudeCaptureTests.RecordingSink();
        var clock = new ClaudeCaptureTests.ControlledRecorderDeadlineClock(); var watchdog = TimeSpan.FromSeconds(5);
        var sinkEntered = false;
        var original = new CliEventRecorder(root, "run:restart", Binding(), async (item, ct) =>
        {
            sinkEntered = true;
            if (committed) await ledger.Record(item, ct);
            throw new IOException("controlled lost reply");
        }, TimeSpan.FromMilliseconds(50), deadlineClock: clock);
        try
        {
            var attempt = original.RecordAsync(value, ProjectionDisposition.Applied);
            await Assert.ThrowsAsync<InvalidDataException>(() => attempt).WaitAsync(watchdog);
            Assert.True(sinkEntered, "fixture:restart-sink-admission:" + (original.LastFailure ?? "not reported"));
            Assert.Equal("sink-response:io", original.LastFailure); Assert.Equal(TimeSpan.Zero, clock.Elapsed);
            if (committed) Assert.Equal(value.SourceId, Assert.Single(ledger.Events).Event.SourceId);
            else Assert.Empty(ledger.Events);
        }
        finally
        {
            var originalClose = original.DisposeAsync().AsTask();
            await originalClose.WaitAsync(watchdog);
        }
        var previous = ledger.Events.SingleOrDefault()?.Receipt;
        await using var recovery = new ClaudeCliOutboxRecovery(root, Binding(), ledger.Record,
            _ => Task.FromResult<IReadOnlyList<RecordedEvent>>(ledger.Events.ToArray()), TimeSpan.FromSeconds(2));
        var result = Assert.Single(await recovery.RecoverAsync());
        Assert.Equal(value.SourceId, result.Event.SourceId); Assert.Single(ledger.Events);
        if (previous is not null) Assert.Equal(previous, result.Receipt);
    }

    [Fact]
    public async Task RecoveryKeepsInsertionOrderAcrossNonmonotonicTimesAndUnrelatedCanonicalRecords()
    {
        var root = PrivateRun(); var ledger = new ClaudeCaptureTests.RecordingSink();
        var start = Event("ordered-start", at: DateTimeOffset.UtcNow); var end = Event("ordered-end", SceneKind.SessionEnded, start.At.AddHours(-1));
        // Positive publication gets a bounded budget; the injected fault is an immediate exception after commit.
        await using (var writer = new CliEventRecorder(root, "run:ordered", Binding(), async (item, ct) =>
        { await ledger.Record(item, ct); throw new IOException(); }, TimeSpan.FromSeconds(10)))
        {
            var firstAttempt = writer.RecordAsync(start, ProjectionDisposition.Applied);
            try { await firstAttempt; } catch { /* A generic failure alone does not prove the injected after-commit loss. */ }
            Assert.True(ledger.Events.Count == 1 && ledger.Events[0].Event.SourceId == start.SourceId,
                "fixture:ordered-first-commit:" + (writer.LastFailure ?? "not reported"));
            await Assert.ThrowsAsync<InvalidDataException>(() => firstAttempt);
            await Assert.ThrowsAsync<InvalidDataException>(() => writer.RecordAsync(end, ProjectionDisposition.Applied));
        }
        await ledger.Record(Event("unrelated"), CancellationToken.None);
        var calls = 0;
        await using (var recovery = Recovery(root, ledger, async (item, ct) => { calls++; return await ledger.Record(item, ct); }))
        {
            var results = await recovery.RecoverAsync(); Assert.Equal(new[] { start.SourceId, end.SourceId }, results.Select(item => item.Event.SourceId));
            Assert.Equal(new long[] { 1, 3 }, results.Select(item => item.Event.Seq)); Assert.True(results[0].Event.At > results[1].Event.At);
        }
        var bytes = ledger.Events.Select(item => SceneEventJson.Serialize(item.Event)).ToArray();
        // Export/Late are current metadata, not immutable receipt/event identity.
        for (var i = 0; i < ledger.Events.Count; i++) ledger.Events[i] = ledger.Events[i] with { Metadata = ledger.Events[i].Metadata with { Late = true } };
        await using (var recovery = Recovery(root, ledger, (_, _) => throw new InvalidOperationException("must not resend")))
            Assert.Equal(2, (await recovery.RecoverAsync()).Count);
        Assert.Equal(1, calls); Assert.Equal(bytes, ledger.Events.Select(item => SceneEventJson.Serialize(item.Event)));
        var manifest = await File.ReadAllTextAsync(Path.Combine(root, "cli-recording", "manifest.json"));
        Assert.DoesNotContain(Binding().Token, manifest, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AnUnfinishedValidPrefixAndOrphanRawFrameNeedNoInventedClosure()
    {
        var root = PrivateRun(); var ledger = new ClaudeCaptureTests.RecordingSink(); var sinkEntered = false;
        var clock = new ClaudeCaptureTests.ControlledRecorderDeadlineClock(); var watchdog = TimeSpan.FromSeconds(5);
        var writer = new CliEventRecorder(root, "run:unfinished", Binding(), (_, _) => { sinkEntered = true; throw new IOException(); },
            TimeSpan.FromMilliseconds(30), deadlineClock: clock);
        try
        {
            try { await writer.RetainFrameAsync(JsonSerializer.SerializeToUtf8Bytes(new { type = "assistant" }), 1, DateTimeOffset.UtcNow).WaitAsync(watchdog); }
            catch { Assert.Fail("fixture:unfinished-frame-publication:" + (writer.LastFailure ?? "not reported")); }
            Assert.True(writer.FrameCount == 1 && Directory.GetFiles(Path.Combine(root, "cli-recording"), "*.frame").Length == 1,
                "fixture:unfinished-frame-prerequisite:" + (writer.LastFailure ?? "not reported"));
            var intentAttempt = writer.RecordAsync(Event("unfinished"), ProjectionDisposition.Applied);
            try { await intentAttempt.WaitAsync(watchdog); } catch { /* Require actual sink admission before interpreting the expected failure. */ }
            Assert.True(sinkEntered, "fixture:unfinished-intent-sink-admission:" + (writer.LastFailure ?? "not reported"));
            await Assert.ThrowsAsync<InvalidDataException>(() => intentAttempt).WaitAsync(watchdog);
            Assert.Equal("sink-response:io", writer.LastFailure); Assert.Equal(TimeSpan.Zero, clock.Elapsed);
        }
        finally
        {
            var originalClose = writer.DisposeAsync().AsTask();
            await originalClose.WaitAsync(watchdog);
        }
        var frame = Assert.Single(Directory.GetFiles(Path.Combine(root, "cli-recording"), "*.frame"));
        var before = await File.ReadAllBytesAsync(frame);
        await using var recovery = Recovery(root, ledger); Assert.Single(await recovery.RecoverAsync());
        Assert.DoesNotContain(ledger.Events, item => item.Event.Kind == SceneKind.SessionEnded);
        Assert.Equal(before, await File.ReadAllBytesAsync(frame));
    }

    [Theory]
    [InlineData("forged-receipt")]
    [InlineData("wrong-projection")]
    [InlineData("changed-event")]
    [InlineData("non-prefix")]
    [InlineData("reversed-order")]
    public async Task AllCanonicalClaimsAreValidatedBeforeAnyResend(string mutation)
    {
        var root = await PendingAsync(2); var entries = await EntriesAsync(root); var ledger = new ClaudeCaptureTests.RecordingSink();
        var first = entries[0].Intent.Event; var second = entries[1].Intent.Event;
        if (mutation == "forged-receipt")
            await CliOutboxJournal.WriteNewAsync(Path.Combine(root, "cli-recording", "00000000000000000001.receipt.json"),
                JsonSerializer.SerializeToUtf8Bytes(ClaudeCaptureTests.RecordingSink.Receipt(first, 1).Receipt, SceneEventJson.Options));
        else if (mutation == "wrong-projection")
            ledger.Events.Add(ClaudeCaptureTests.RecordingSink.Receipt(first, 1) with { Metadata = new(ProjectionDisposition.RawOnly, ExportStatus.NotApplicable, false) });
        else if (mutation == "changed-event") ledger.Events.Add(ClaudeCaptureTests.RecordingSink.Receipt(first with { At = first.At.AddSeconds(1) }, 1));
        else if (mutation == "non-prefix") ledger.Events.Add(ClaudeCaptureTests.RecordingSink.Receipt(second, 1));
        else { ledger.Events.Add(ClaudeCaptureTests.RecordingSink.Receipt(second, 1)); ledger.Events.Add(ClaudeCaptureTests.RecordingSink.Receipt(first, 2)); }
        var calls = 0; await using var recovery = Recovery(root, ledger, (item, ct) => { calls++; return ledger.Record(item, ct); });
        var error = await Assert.ThrowsAsync<InvalidDataException>(() => recovery.RecoverAsync());
        Assert.Equal("claude_recording_unconfirmed", error.Message); Assert.Equal(0, calls);
    }

    [Theory]
    [InlineData("legacy")]
    [InlineData("manifest-truncated")]
    [InlineData("manifest-duplicate")]
    [InlineData("manifest-unknown")]
    [InlineData("intent-truncated")]
    [InlineData("intent-missing-projection")]
    [InlineData("intent-gap")]
    [InlineData("intent-scope")]
    [InlineData("intent-approval")]
    [InlineData("unexpected-file")]
    [InlineData("receipt-without-intent")]
    public async Task InvalidPublishedJournalsFailWithoutSendingOrRepairing(string mutation)
    {
        var root = await PendingAsync(1); var directory = Path.Combine(root, "cli-recording");
        var manifest = Path.Combine(directory, "manifest.json"); var intent = Path.Combine(directory, "00000000000000000001.pending.json");
        if (mutation == "legacy") File.Move(manifest, Path.Combine(directory, "legacy.json"));
        else if (mutation == "manifest-truncated") await File.WriteAllTextAsync(manifest, "{");
        else if (mutation == "manifest-duplicate") await File.WriteAllTextAsync(manifest, (await File.ReadAllTextAsync(manifest)).Replace("\"Version\":1", "\"Version\":1,\"Version\":1"));
        else if (mutation == "manifest-unknown") await File.WriteAllTextAsync(manifest, (await File.ReadAllTextAsync(manifest)).Replace("\"Version\":1", "\"Unknown\":1,\"Version\":1"));
        else if (mutation == "intent-truncated") await File.WriteAllTextAsync(intent, "{");
        else if (mutation == "intent-missing-projection") await File.WriteAllTextAsync(intent, (await File.ReadAllTextAsync(intent)).Replace("\"Projection\":\"applied\",", ""));
        else if (mutation == "intent-gap") File.Move(intent, Path.Combine(directory, "00000000000000000002.pending.json"));
        else if (mutation == "intent-scope") await File.WriteAllTextAsync(intent, (await File.ReadAllTextAsync(intent)).Replace(Binding().Workspace, "foreign-workspace"));
        else if (mutation == "intent-approval") await File.WriteAllTextAsync(intent, (await File.ReadAllTextAsync(intent)).Replace("SessionStarted", "InputAnswered"));
        else if (mutation == "unexpected-file") await File.WriteAllTextAsync(Path.Combine(directory, "user-newer.txt"), "preserve newer bytes");
        else await File.WriteAllTextAsync(Path.Combine(directory, "00000000000000000002.receipt.json"), "{}");
        var original = Directory.GetFiles(directory).ToDictionary(path => Path.GetFileName(path)!, File.ReadAllBytes);
        var calls = 0; await using var recovery = new ClaudeCliOutboxRecovery(root, Binding(), (_, _) => { calls++; throw new IOException(); },
            _ => Task.FromResult<IReadOnlyList<RecordedEvent>>([]), TimeSpan.FromSeconds(2));
        await Assert.ThrowsAsync<InvalidDataException>(() => recovery.RecoverAsync()); Assert.Equal(0, calls);
        await recovery.DisposeAsync();
        Assert.Equal(original.Keys.Order(), Directory.GetFiles(directory).Select(Path.GetFileName).Order());
        foreach (var (name, bytes) in original) Assert.Equal(bytes, await File.ReadAllBytesAsync(Path.Combine(directory, name!)));
    }

    [Theory]
    [InlineData("workspace")]
    [InlineData("session")]
    [InlineData("grant")]
    [InlineData("endpoint")]
    [InlineData("directory")]
    public async Task ForeignBindingOrCopiedDirectoryCannotBeAdopted(string mutation)
    {
        var root = await PendingAsync(1); var old = Binding();
        var binding = new StandardCliBinding(mutation == "endpoint" ? new Uri("http://127.0.0.1:65432/mcp") : old.Endpoint,
            mutation == "workspace" ? "foreign" : old.Workspace, mutation == "session" ? "foreign" : old.Session,
            mutation == "grant" ? "foreign" : old.Grant, old.Token);
        if (mutation == "directory")
        {
            var copy = PrivateRun(); ClaudeSubagentHookFiles.CreateDirectory(Path.Combine(copy, "cli-recording"));
            foreach (var file in Directory.GetFiles(Path.Combine(root, "cli-recording"))) File.Copy(file, Path.Combine(copy, "cli-recording", Path.GetFileName(file)));
            root = copy;
        }
        var calls = 0; await using var recovery = new ClaudeCliOutboxRecovery(root, binding, (_, _) => { calls++; throw new IOException(); },
            _ => Task.FromResult<IReadOnlyList<RecordedEvent>>([]), TimeSpan.FromSeconds(2));
        await Assert.ThrowsAsync<InvalidDataException>(() => recovery.RecoverAsync()); Assert.Equal(0, calls);
    }

    [Fact]
    public async Task LiveWriterLockRemainsUntilItsOriginalSendSettlesAndDisposalStopsAdmission()
    {
        var root = PrivateRun(); var response = new TaskCompletionSource<RecordedEvent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var admitted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var clock = new ClaudeCaptureTests.ControlledRecorderDeadlineClock(); var watchdog = TimeSpan.FromSeconds(5);
        TaskCompletionSource<long>? beforeSend = null;
        var value = Event("live"); var writer = new CliEventRecorder(root, "run:live", Binding(),
            (_, _) => { admitted.TrySetResult(); return response.Task; }, TimeSpan.FromMilliseconds(30),
            observeJournalValidation: validation =>
            {
                if (validation.Failed == 0 && !response.Task.IsCompleted)
                    Volatile.Read(ref beforeSend)?.TrySetResult(clock.Registration);
            }, deadlineClock: clock);
        Task? close = null;
        try
        {
            var validation = new TaskCompletionSource<long>(TaskCreationOptions.RunContinuationsAsynchronously);
            Volatile.Write(ref beforeSend, validation);
            var attempt = writer.RecordAsync(value, ProjectionDisposition.Applied);
            await admitted.Task.WaitAsync(watchdog);
            var epoch = await validation.Task.WaitAsync(watchdog);
            await clock.ActiveRegistrationAfterAsync(epoch).WaitAsync(watchdog);
            Assert.False(response.Task.IsCompleted);
            clock.Advance(TimeSpan.FromMilliseconds(30));
            await Assert.ThrowsAsync<InvalidDataException>(() => attempt).WaitAsync(watchdog);
            Assert.Equal("sink-response:timeout", writer.LastFailure); Assert.Equal(TimeSpan.FromMilliseconds(30), clock.Elapsed);
            close = writer.DisposeAsync().AsTask(); Assert.False(close.IsCompleted);
            Assert.Throws<ObjectDisposedException>(() => { _ = writer.RecordAsync(Event("too-late"), ProjectionDisposition.Applied); });
            await using (var denied = Recovery(root, new())) await Assert.ThrowsAsync<InvalidDataException>(() => denied.RecoverAsync());
            response.SetResult(ClaudeCaptureTests.RecordingSink.Receipt(value, 1)); await close.WaitAsync(TimeSpan.FromSeconds(3));
            var ledger = new ClaudeCaptureTests.RecordingSink(); ledger.Events.Add(ClaudeCaptureTests.RecordingSink.Receipt(value, 1));
            await using var recovery = Recovery(root, ledger); Assert.Single(await recovery.RecoverAsync());
        }
        finally
        {
            response.TrySetResult(ClaudeCaptureTests.RecordingSink.Receipt(value, 1));
            close ??= writer.DisposeAsync().AsTask();
            await close.WaitAsync(TimeSpan.FromSeconds(3));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PendingOriginalReaderOrSendKeepsExclusiveRecoveryOwnershipUntilSettlement(bool pendingSend)
    {
        var root = await PendingAsync(1); var ledger = new ClaudeCaptureTests.RecordingSink(); var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var read = new TaskCompletionSource<IReadOnlyList<RecordedEvent>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var send = new TaskCompletionSource<RecordedEvent>(TaskCreationOptions.RunContinuationsAsynchronously); var calls = 0;
        var recovery = new ClaudeCliOutboxRecovery(root, Binding(), (value, _) => { calls++; entered.TrySetResult(); return send.Task; },
            _ => { if (!pendingSend) entered.TrySetResult(); return pendingSend ? Task.FromResult<IReadOnlyList<RecordedEvent>>([]) : read.Task; }, TimeSpan.FromMilliseconds(30));
        using var cancellation = new CancellationTokenSource(); var observing = recovery.RecoverAsync(cancellation.Token);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(3)); cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => observing);
        var close = recovery.DisposeAsync().AsTask(); Assert.False(close.IsCompleted);
        Assert.Throws<ObjectDisposedException>(() => { _ = recovery.RecoverAsync(); });
        await using (var other = Recovery(root, ledger)) await Assert.ThrowsAsync<InvalidDataException>(() => other.RecoverAsync());
        read.TrySetResult([]); var entry = (await EntriesWithoutOwnerAsync(root)).Single();
        send.TrySetResult(ClaudeCaptureTests.RecordingSink.Receipt(entry.Intent.Event, 1)); await close.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.Equal(pendingSend ? 1 : 0, calls);
    }

    [Theory]
    [SymbolicLinkInlineData(false)]
    [InlineData(true)]
    public async Task RedirectedOrNonprivatePublishedFilesAreRejectedWithoutSending(bool nonprivate)
    {
        var root = await PendingAsync(1); var directory = Path.Combine(root, "cli-recording"); var file = Path.Combine(directory, "00000000000000000001.pending.json");
        if (nonprivate)
        {
            if (OperatingSystem.IsWindows())
            {
                var info = new FileInfo(file); var acl = System.IO.FileSystemAclExtensions.GetAccessControl(info);
                acl.AddAccessRule(new System.Security.AccessControl.FileSystemAccessRule(new System.Security.Principal.SecurityIdentifier("S-1-5-11"),
                    System.Security.AccessControl.FileSystemRights.ReadData, System.Security.AccessControl.AccessControlType.Allow));
                System.IO.FileSystemAclExtensions.SetAccessControl(info, acl);
            }
            else File.SetUnixFileMode(file, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.OtherRead);
        }
        else
        {
            var outside = Path.Combine(root, "user-file.txt"); await File.WriteAllTextAsync(outside, "newer user bytes");
            File.CreateSymbolicLink(Path.Combine(directory, "redirected.pending.json"), outside);
        }
        var calls = 0; await using var recovery = new ClaudeCliOutboxRecovery(root, Binding(), (_, _) => { calls++; throw new IOException(); },
            _ => Task.FromResult<IReadOnlyList<RecordedEvent>>([]), TimeSpan.FromSeconds(2));
        await Assert.ThrowsAsync<InvalidDataException>(() => recovery.RecoverAsync()); Assert.Equal(0, calls);
        if (!nonprivate) Assert.Equal("newer user bytes", await File.ReadAllTextAsync(Path.Combine(root, "user-file.txt")));
    }

    [Fact]
    public async Task UnavailableCanonicalReaderCannotSendAndAnOversizedPublishedIntentIsNotRead()
    {
        var root = await PendingAsync(1); var calls = 0;
        await using (var recovery = new ClaudeCliOutboxRecovery(root, Binding(), (_, _) => { calls++; throw new IOException(); },
            _ => throw new IOException("controlled private reader failure"), TimeSpan.FromSeconds(2)))
            Assert.Equal("claude_recording_unconfirmed", (await Assert.ThrowsAsync<InvalidDataException>(() => recovery.RecoverAsync())).Message);
        var file = Path.Combine(root, "cli-recording", "00000000000000000001.pending.json");
        using (var sparse = new FileStream(file, FileMode.Open, FileAccess.Write, FileShare.None)) sparse.SetLength(ContractLimits.MaxIngressBytes + 4097L);
        await using (var recovery = new ClaudeCliOutboxRecovery(root, Binding(), (_, _) => { calls++; throw new IOException(); },
            _ => throw new InvalidOperationException("reader must not run"), TimeSpan.FromSeconds(2)))
            await Assert.ThrowsAsync<InvalidDataException>(() => recovery.RecoverAsync());
        Assert.Equal(0, calls);
    }

    [Theory]
    [InlineData("content")]
    [InlineData("projection")]
    [InlineData("sequence")]
    public async Task AnInvalidReturnedReceiptIsTerminalForSubsequentRecovery(string mutation)
    {
        var root = await PendingAsync(1); var ledger = new ClaudeCaptureTests.RecordingSink(); var calls = 0;
        await using (var recovery = Recovery(root, ledger, (value, _) =>
        {
            calls++; var receipt = ClaudeCaptureTests.RecordingSink.Receipt(value, 1);
            return Task.FromResult(mutation switch
            {
                "content" => receipt with { Event = receipt.Event with { At = value.At.AddSeconds(1) } },
                "projection" => receipt with { Metadata = receipt.Metadata with { Projection = ProjectionDisposition.RawOnly } },
                _ => receipt with { Receipt = receipt.Receipt with { Seq = 0 } }
            });
        })) await Assert.ThrowsAsync<InvalidDataException>(() => recovery.RecoverAsync());
        await using (var again = Recovery(root, ledger, (value, ct) => { calls++; return ledger.Record(value, ct); }))
            await Assert.ThrowsAsync<InvalidDataException>(() => again.RecoverAsync());
        Assert.Equal(1, calls); Assert.Empty(ledger.Events);
    }

    [Theory]
    [InlineData("intent")]
    [InlineData("manifest")]
    [InlineData("retained-receipt")]
    public async Task ANewerPublishedEditWhileCanonicalReadIsPendingCannotBeSentOrOverwritten(string mutation)
    {
        var root = PrivateRun(); var ledger = new ClaudeCaptureTests.RecordingSink();
        await using (var writer = new CliEventRecorder(root, "run:pending", Binding(), (item, ct) =>
            item.SourceId.EndsWith("second", StringComparison.Ordinal) ? throw new IOException() : ledger.Record(item, ct), TimeSpan.FromSeconds(2)))
        {
            await writer.RecordAsync(Event("first"), ProjectionDisposition.Applied);
            await Assert.ThrowsAsync<InvalidDataException>(() => writer.RecordAsync(Event("second"), ProjectionDisposition.Applied));
        }
        var file = Path.Combine(root, "cli-recording", mutation == "intent" ? "00000000000000000002.pending.json" :
            mutation == "manifest" ? "manifest.json" : "00000000000000000001.receipt.json");
        var calls = 0; byte[]? newer = null;
        await using var recovery = new ClaudeCliOutboxRecovery(root, Binding(), (item, ct) => { calls++; return ledger.Record(item, ct); }, async _ =>
        {
            var bytes = await File.ReadAllBytesAsync(file);
            newer = mutation switch
            {
                "intent" => JsonSerializer.SerializeToUtf8Bytes(CliOutboxJournal.Read<CliOutboxIntent>(bytes) with
                { Event = CliOutboxJournal.Read<CliOutboxIntent>(bytes).Event with { At = DateTimeOffset.UtcNow.AddHours(1) } }, SceneEventJson.Options),
                "manifest" => JsonSerializer.SerializeToUtf8Bytes(CliOutboxJournal.Read<CliOutboxManifest>(bytes) with { Run = "run:newer" }, SceneEventJson.Options),
                _ => JsonSerializer.SerializeToUtf8Bytes(CliOutboxJournal.Read<EventReceipt>(bytes) with { Id = "newer-user-receipt" }, SceneEventJson.Options)
            };
            await File.WriteAllBytesAsync(file, newer); return ledger.Events.ToArray();
        }, TimeSpan.FromSeconds(2));
        await Assert.ThrowsAsync<InvalidDataException>(() => recovery.RecoverAsync()); Assert.Equal(0, calls);
        Assert.Equal(newer, await File.ReadAllBytesAsync(file)); Assert.Single(ledger.Events);
        Assert.Single(Directory.GetFiles(Path.GetDirectoryName(file)!, "*.receipt.json"));
    }
    [Theory]
    [InlineData("manifest")]
    [InlineData("current-intent")]
    [InlineData("earlier-receipt")]
    [InlineData("unexpected-file")]
    public async Task RecoveryMustRevalidateWholeJournalAcrossAnAdmittedSinkAwait(string mutation)
    {
        var root = PrivateRun(); var ledger = new ClaudeCaptureTests.RecordingSink();
        await using (var writer = new CliEventRecorder(root, "run:held", Binding(), (item, ct) =>
            item.SourceId.EndsWith("first", StringComparison.Ordinal) ? ledger.Record(item, ct) : throw new IOException(), TimeSpan.FromSeconds(2)))
        {
            await writer.RecordAsync(Event("first"), ProjectionDisposition.Applied);
            await Assert.ThrowsAsync<InvalidDataException>(() => writer.RecordAsync(Event("second"), ProjectionDisposition.Applied));
            await Assert.ThrowsAsync<InvalidDataException>(() => writer.RecordAsync(Event("third"), ProjectionDisposition.Applied));
        }
        var entered = new TaskCompletionSource<SceneEvent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var response = new TaskCompletionSource<RecordedEvent>(TaskCreationOptions.RunContinuationsAsynchronously); var calls = 0;
        await using var recovery = Recovery(root, ledger, (item, _) => { calls++; entered.TrySetResult(item); return response.Task; });
        var result = recovery.RecoverAsync();
        try
        {
            var admitted = await entered.Task.WaitAsync(TimeSpan.FromSeconds(3));
            var changed = await EditPublishedAsync(root, mutation); Assert.False(result.IsCompleted);
            response.SetResult(await ledger.Record(admitted, CancellationToken.None));
            await Assert.ThrowsAsync<InvalidDataException>(() => result);
            Assert.Equal(1, calls); Assert.Equal(2, ledger.Events.Count); // The admitted real commit is never rolled back.
            Assert.Equal(changed.Bytes, await File.ReadAllBytesAsync(changed.Path));
            Assert.False(File.Exists(Path.Combine(root, "cli-recording", "00000000000000000002.receipt.json")));
            Assert.False(File.Exists(Path.Combine(root, "cli-recording", "00000000000000000003.receipt.json")));
        }
        finally { response.TrySetException(new IOException()); }
    }

    [Theory]
    [InlineData("manifest")]
    [InlineData("current-intent")]
    [InlineData("earlier-receipt")]
    [InlineData("unexpected-file")]
    public async Task ProducerMustRevalidateWholeJournalAcrossAnAdmittedSinkAwait(string mutation)
    {
        var root = PrivateRun(); var ledger = new ClaudeCaptureTests.RecordingSink();
        var entered = new TaskCompletionSource<SceneEvent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var response = new TaskCompletionSource<RecordedEvent>(TaskCreationOptions.RunContinuationsAsynchronously); var calls = 0;
        await using var writer = new CliEventRecorder(root, "run:held", Binding(), (item, ct) =>
        {
            calls++; if (item.SourceId.EndsWith("first", StringComparison.Ordinal)) return ledger.Record(item, ct);
            entered.TrySetResult(item); return response.Task;
        }, TimeSpan.FromSeconds(2));
        await writer.RecordAsync(Event("first"), ProjectionDisposition.Applied);
        var result = writer.RecordAsync(Event("second"), ProjectionDisposition.Applied);
        try
        {
            var admitted = await entered.Task.WaitAsync(TimeSpan.FromSeconds(3));
            var changed = await EditPublishedAsync(root, mutation); Assert.False(result.IsCompleted);
            response.SetResult(await ledger.Record(admitted, CancellationToken.None));
            await Assert.ThrowsAsync<InvalidDataException>(() => result);
            await Assert.ThrowsAsync<InvalidDataException>(() => writer.RecordAsync(Event("third"), ProjectionDisposition.Applied));
            Assert.False(writer.ReceiptsConfirmed); Assert.Equal(2, calls); Assert.Equal(2, ledger.Events.Count);
            Assert.Equal(changed.Bytes, await File.ReadAllBytesAsync(changed.Path));
            Assert.False(File.Exists(Path.Combine(root, "cli-recording", "00000000000000000002.receipt.json")));
        }
        finally { response.TrySetException(new IOException()); }
    }

    [Fact]
    public async Task ForeignCanonicalWorkspaceIsRejectedBeforeAnySendOrJournalMutation()
    {
        var root = await PendingAsync(1); var ledger = new ClaudeCaptureTests.RecordingSink(); var calls = 0;
        var foreign = ClaudeCaptureTests.RecordingSink.Receipt(Event("foreign") with { Workspace = "foreign-workspace" }, 100);
        var directory = Path.Combine(root, "cli-recording"); var original = Directory.GetFiles(directory).ToDictionary(path => Path.GetFileName(path)!, File.ReadAllBytes);
        await using (var recovery = new ClaudeCliOutboxRecovery(root, Binding(), (item, ct) => { calls++; return ledger.Record(item, ct); },
            _ => Task.FromResult<IReadOnlyList<RecordedEvent>>([foreign]), TimeSpan.FromSeconds(2)))
            await Assert.ThrowsAsync<InvalidDataException>(() => recovery.RecoverAsync());
        Assert.Equal(0, calls); Assert.Empty(ledger.Events);
        Assert.Equal(original.Keys.Order(), Directory.GetFiles(directory).Select(Path.GetFileName).Order());
        foreach (var (name, bytes) in original) Assert.Equal(bytes, await File.ReadAllBytesAsync(Path.Combine(directory, name)));
    }

    private static async Task<(string Path, byte[] Bytes)> EditPublishedAsync(string root, string mutation)
    {
        var file = Path.Combine(root, "cli-recording", mutation switch
        { "manifest" => "manifest.json", "current-intent" => "00000000000000000002.pending.json", "earlier-receipt" => "00000000000000000001.receipt.json", _ => "user-newer.txt" });
        var newer = mutation == "unexpected-file" ? "preserve newer user bytes"u8.ToArray() : (await File.ReadAllBytesAsync(file)).Concat(new byte[] { 32 }).ToArray();
        await File.WriteAllBytesAsync(file, newer); return (file, newer);
    }
    private static ClaudeCliOutboxRecovery Recovery(string root, ClaudeCaptureTests.RecordingSink ledger, ClaudeEventSink? sink = null) =>
        new(root, Binding(), sink ?? ledger.Record, _ => Task.FromResult<IReadOnlyList<RecordedEvent>>(ledger.Events.ToArray()), TimeSpan.FromSeconds(2));
    private static async Task<string> PendingAsync(int count)
    {
        var root = PrivateRun(); await using var writer = new CliEventRecorder(root, "run:pending", Binding(), (_, _) => throw new IOException(), TimeSpan.FromSeconds(2));
        for (var i = 0; i < count; i++) await Assert.ThrowsAsync<InvalidDataException>(() => writer.RecordAsync(Event("pending-" + i), ProjectionDisposition.Applied));
        return root;
    }
    private static async Task<IReadOnlyList<CliOutboxEntry>> EntriesAsync(string root)
    { using var journal = await CliOutboxJournal.OpenAsync(root, Binding()); return await journal.ReadEntriesAsync(); }
    private static async Task<IReadOnlyList<CliOutboxEntry>> EntriesWithoutOwnerAsync(string root)
    {
        var results = new List<CliOutboxEntry>();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "cli-recording"), "*.pending.json").Order())
            results.Add(new(CliOutboxJournal.Read<CliOutboxIntent>(await File.ReadAllBytesAsync(file)), null));
        return results;
    }

    internal static StandardCliBinding Binding() => StandardCliProtocolTests.Binding();
    internal static SceneEvent Event(string id, SceneKind kind = SceneKind.SessionStarted, DateTimeOffset? at = null) =>
        new(0, "cli:controlled:" + id, at ?? DateTimeOffset.UtcNow, Binding().Workspace, Binding().Session,
            HarnessId.ClaudeCode, kind, Observed.Observed, JsonSerializer.SerializeToElement(new { }));
    internal static string PrivateRun()
    {
        var parent = Path.Combine(StandardCliRunTests.Checkout(), "tests", "Constellate.Recorder.Hooks.Tests", "obj", "cli-outbox-recovery");
        Directory.CreateDirectory(parent); var path = Path.Combine(parent, Guid.NewGuid().ToString("N"));
        ClaudeSubagentHookFiles.CreateDirectory(path); return path;
    }
}
