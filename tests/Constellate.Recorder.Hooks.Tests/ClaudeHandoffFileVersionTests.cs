using System.IO.Pipes;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Xunit;
using Xunit.Abstractions;

namespace Constellate.Recorder.Hooks.Tests;

public sealed class ClaudeHandoffFileVersionTests(ITestOutputHelper output)
{
    [Fact]
    public async Task ActualProductionHooksAndHandoffRunPublishLiveWriteEditVersionsAndSeparateFile()
    {
        // Declared GREEN-fixture upgrade: actual configured production helper/format and real Run.
        // The original fixture-only RED source, modules and attempts remain preserved separately.
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = deadline.Token;
        await using var fixture = await ControlledHandoffFileFixture.CreateAsync(ct, output);
        var callbacks = 0;
        var options = fixture.Options(async (observation, token) =>
        {
            Interlocked.Increment(ref callbacks);
            return await fixture.Service.ObserveFileAsync(fixture.Attempt, observation, token);
        });
        await using var run = await ClaudeHandoffRun.PrepareAsync(options, ct);
        using var control = new NamedPipeServerStream(fixture.ControlPipe, PipeDirection.InOut, 1,
            PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        var connection = control.WaitForConnectionAsync();
        Task<ClaudeHandoffResult>? original = null;
        StreamWriter? writer = null;
        ClaudeHandoffFilesSnapshot? live = null;
        ClaudeHandoffResult? result = null;
        Exception? failure = null;
        var cleanup = new List<string>();
        try
        {
            original = run.ExecuteAsync(ct);
            var admission = await Task.WhenAny(connection, original).WaitAsync(ct);
            Assert.Same(connection, admission);
            await connection;
            using var ready = new StreamReader(control, Encoding.UTF8, false, 1024, leaveOpen: true);
            Assert.Equal("ready", await ready.ReadLineAsync(ct));
            writer = new StreamWriter(control, new UTF8Encoding(false), 1024, leaveOpen: true);
            while (true)
            {
                live = run.CaptureFilesSnapshot();
                if (live is { Versions.Count: 3 }) break;
                if (live is { CaptureUnavailable: true }) throw new InvalidDataException("fixture:production-capture:" + live.LastFailure);
                if (original.IsCompleted) throw new InvalidDataException("fixture:original-ended-before-live-capture");
                await Task.Delay(10, ct);
            }
            Assert.False(original.IsCompleted);
            Assert.Equal(3, live.EnteredOperations);
            Assert.Equal(0, live.UnconfirmedOperations);
            Assert.False(live.CaptureUnavailable);
            Assert.Equal(3, Volatile.Read(ref callbacks));
            var helpers = await fixture.VerifyProductionHelpersAsync(run.PrivateDirectory, ct);
            Assert.Equal(6, helpers.SuccessfulHelperProcesses);
            Assert.Equal(3, helpers.PhysicalPostimages);
            var canonical = (await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items;
            var files = canonical.Where(item => item.Event.Kind == SceneKind.FileWritten &&
                item.Event.Session == ControlledHandoffFileFixture.Recipient).ToArray();
            Assert.Equal(3, files.Length);
            foreach (var version in live.Versions)
            {
                var actual = Assert.Single(files, item => item.Event.SourceId == version.Observation.Event.SourceId);
                Assert.Equal(version.Observation.Recorded.Receipt, actual.Receipt);
                Assert.Equal(ProjectionDisposition.Applied, actual.Metadata.Projection);
                Assert.StartsWith("cli:file:", actual.Event.SourceId);
                Assert.False(actual.Event.Payload.GetProperty("Artifact").TryGetProperty("commit", out _));
            }
            output.WriteLine(JsonSerializer.Serialize(new
            {
                Stage = "production-helper-live-versions",
                Scope = "actual configured helper + original HandoffRun + real Host/Relate; controlled CLI, not installed Claude",
                fixture.Id, OriginalRunHeld = !original.IsCompleted, ProductionHelperProcesses = helpers.SuccessfulHelperProcesses,
                LiveVersions = live.Versions.Count, CanonicalReceipts = files.Length, NativeModelExecuted = false,
                ManagedEntryEnvironmentCleared = true, TimestampOrLatencyClaim = false
            }));
        }
        catch (Exception error) when (error is not OutOfMemoryException) { failure = error; }
        finally
        {
            try
            {
                if (original is not null && !connection.IsCompleted) await Task.WhenAny(connection, original);
                if (connection.IsCompletedSuccessfully && control.IsConnected)
                {
                    writer ??= new StreamWriter(control, new UTF8Encoding(false), 1024, leaveOpen: true);
                    await writer.WriteLineAsync("release"); await writer.FlushAsync();
                }
            }
            catch (Exception error) when (error is not OutOfMemoryException) { cleanup.Add("release:" + error.GetType().Name); }
            finally
            {
                try { writer?.Dispose(); }
                catch (Exception error) when (error is not OutOfMemoryException) { cleanup.Add("writer-dispose:" + error.GetType().Name); }
                writer = null;
                control.Dispose();
                try { await connection; }
                catch (Exception error) when (error is IOException or ObjectDisposedException or OperationCanceledException) { }
                if (original is not null)
                    try { result = await original; }
                    catch (Exception error) when (error is not OutOfMemoryException) { cleanup.Add("original:" + error.GetType().Name); }
                try { await run.DisposeAsync(); }
                catch (Exception error) when (error is not OutOfMemoryException) { cleanup.Add("run-dispose:" + error.GetType().Name); }
            }
        }
        output.WriteLine(JsonSerializer.Serialize(new { Stage = "production-original-closure",
            OriginalTask = original?.Status.ToString(), ProcessOutcome = result?.Process?.Outcome.ToString(),
            ChildClosed = result?.Process?.ChildClosed, PipesDrained = result?.Process?.PipesDrained, BridgeOwnedClosed = result?.Bridge?.OwnedClosed,
            Files = result?.Files?.Versions.Count, CleanupFailures = cleanup.ToArray() }));
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
        Assert.Empty(cleanup);
        Assert.NotNull(result);
        Assert.True(result.ReadsCorrelated);
        Assert.Equal(StandardCliOutcome.Completed, result.Process!.Outcome);
        Assert.True(result.Process.ChildClosed && result.Process.PipesDrained);
        Assert.True(result.Bridge!.OwnedClosed);
        Assert.Equal("not reported", result.TaskSuccess);
        Assert.Equal("observed", result.FileCapture);
        Assert.Equal(3, result.Files!.Versions.Count);
        Assert.Equal(3, live!.Versions.Count); // Frozen live snapshots are not mutated by closure.
        var first = result.Files.Versions.Single(item => item.NativeCall == "write-a").Observation;
        var edited = result.Files.Versions.Single(item => item.NativeCall == "edit-a").Observation;
        var other = result.Files.Versions.Single(item => item.NativeCall == "write-b").Observation;
        Assert.NotEqual(first.Digest, edited.Digest);
        Assert.Equal(first.ArtifactId, edited.Event.Payload.GetProperty("SUPERSEDES").GetString());
        Assert.False(other.Event.Payload.TryGetProperty("SUPERSEDES", out _));
        Assert.Equal(Encoding.UTF8.GetBytes(ControlledHandoffFileFixture.TextA1), await File.ReadAllBytesAsync(first.SnapshotPath, ct));
        Assert.Equal(Encoding.UTF8.GetBytes(ControlledHandoffFileFixture.TextA2), await File.ReadAllBytesAsync(edited.SnapshotPath, ct));
        Assert.Equal(Encoding.UTF8.GetBytes(ControlledHandoffFileFixture.TextB), await File.ReadAllBytesAsync(other.SnapshotPath, ct));
        Assert.True(await fixture.RequireBridgeClosureAsync());
        var revision = Assert.Single(Assert.Single(result.Observation!.Reads).Packet.Includes).Id;
        var reopened = await fixture.ReopenAsync(revision, ct);
        foreach (var version in result.Files.Versions)
        {
            Assert.Contains(reopened.Events, item => item.Event.SourceId == version.Observation.Event.SourceId &&
                item.Receipt == version.Observation.Recorded.Receipt);
            Assert.Contains(reopened.Recipients, item => item.Session == ControlledHandoffFileFixture.Recipient &&
                item.Artifact == version.Observation.ArtifactId && item.Revision == revision);
        }
        output.WriteLine(JsonSerializer.Serialize(new { Stage = "real-store-reopened",
            Versions = result.Files.Versions.Count, ExactReceiptsRetained = true, ProducedAndPacketProvenance = true,
            SamePathLineage = true, DifferentPathLineageAbsent = true, Commit = "not reported" }));
    }
}