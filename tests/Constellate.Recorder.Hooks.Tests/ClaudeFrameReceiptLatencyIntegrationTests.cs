using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Xunit;
using Xunit.Abstractions;

namespace Constellate.Recorder.Hooks.Tests;

public sealed class ClaudeFrameReceiptLatencyIntegrationTests(ITestOutputHelper diagnosticOutput)
{
    [Theory]
    [InlineData("available")]
    [InlineData("timestamp-unavailable")]
    [InlineData("snapshot-unavailable")]
    public async Task ActualHelperAndRealHostPersistSafeProductionFactsWithoutChangingOperationalSuccess(string timing)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(80)); var ct = timeout.Token;
        await using var fixture = await StandardCliRunTests.RealFixture.StartAsync(StandardCliHarness.ClaudeCode, ct, decisionKey: "import.checkpoint", coding: true);
        var before = (await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items;
        var diagnostics = new CodingCaptureDiagnostics("latency.integration." + timing, "deterministic injected frame clock; not actual elapsed latency");
        var clock = new ClaudeFrameReceiptLatencyTests.ControlledClock
        { ThrowTimestamp = timing == "timestamp-unavailable", ThrowUtc = timing == "snapshot-unavailable" };
        async Task<RecordedEvent> Sink(SceneEvent item, CancellationToken token)
        { var receipt = await diagnostics.Observe(fixture.RecordCodingAsync, item, token); clock.Advance(3); return receipt; }
        var options = new ClaudeCodingOptions(ClaudeCaptureTests.LaunchOptions("coding", fixture.Binding, productionBridge: true),
            ClaudeCodingRole.Importer, "qualification", "Produce the one synthetic source file for this controlled fixture.",
            Encoding.UTF8.GetBytes("Synthetic ABI only; no implementation or rule words."), Sink,
            async token => (await fixture.Store.ReadEventsAsync(0, 1000, token)).Items)
        { ExpectedRevision = fixture.Rule, FrameReceiptClock = clock };
        await using var run = new ClaudeCodingRun(options); var original = run.ExecuteAsync(ct); Assert.Same(original, run.ExecuteAsync(ct));
        var result = await original.WaitAsync(TimeSpan.FromSeconds(65));
        diagnostics.Report(diagnosticOutput, result, run.PrivateDirectory);
        Assert.Equal(ClaudeCodingState.Closed, result.Facts.State);
        Assert.True(result.Facts.ProcessStarted && result.Facts.ChildClosed && result.Facts.PipesDrained && result.Facts.RecordingConfirmed);
        Assert.True(result.Facts.Bridge is { IdentityMatched: true, ExitObserved: true, OwnedClosed: true });
        var after = (await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items;
        Assert.Equal(before.Select(item => item.Receipt), after.Take(before.Count).Select(item => item.Receipt));
        var added = after.Skip(before.Count).ToArray(); var raw = added.Where(item => item.Event.Payload.TryGetProperty("Cli", out _)).ToArray();
        if (timing == "snapshot-unavailable") Assert.Null(result.Facts.FrameReceiptLatency);
        else
        {
            var snapshot = Assert.IsType<ClaudeFrameReceiptLatencySnapshot>(result.Facts.FrameReceiptLatency);
            Assert.Equal(Path.GetFileName(run.PrivateDirectory), snapshot.Run); Assert.Equal(clock.GetUtcNow(), snapshot.SnapshotAt);
            Assert.Equal(snapshot.Frames.Count, snapshot.EnteredCallbacks); Assert.Equal(0, snapshot.RejectedReentries);
            Assert.Equal(0, snapshot.UnrepresentedCallbacks); Assert.Equal(0, snapshot.UnrepresentedObservations); Assert.False(snapshot.CoverageTruncated);
            Assert.Equal(Directory.GetFiles(Path.Combine(run.PrivateDirectory!, "cli-recording"), "*.frame").Length, snapshot.Frames.Count);
            Assert.Equal(raw.Length, snapshot.Frames.Sum(frame => frame.Observations.Count));
            Assert.Contains(snapshot.Frames, frame => frame.Observations.Count > 1);
            foreach (var frame in snapshot.Frames)
            {
                if (timing == "available")
                { Assert.Equal(ClaudeFrameReceiptState.Confirmed, frame.State); Assert.Equal(frame.Observations.Count * 3d, frame.DurationMilliseconds); }
                else { Assert.Equal(ClaudeFrameReceiptState.TimingUnavailable, frame.State); Assert.Null(frame.DurationMilliseconds); }
                foreach (var item in frame.Observations)
                {
                    var canonical = Assert.Single(raw, record => record.Event.SourceId == item.SourceId);
                    Assert.Equal(canonical.Receipt, item.Receipt); Assert.Equal(canonical.Event.Kind, item.Kind);
                    Assert.Equal(frame.Ordinal, canonical.Event.Payload.GetProperty("Cli").GetProperty("ordinal").GetInt64());
                    Assert.Equal(ProjectionDisposition.RawOnly, canonical.Metadata.Projection);
                }
            }
        }
        var source = Assert.IsType<ClaudeSourceObservation>(result.Source);
        var expectedSource = Encoding.UTF8.GetBytes("// Synthetic emitted source: café 🌟\r\nnamespace Synthetic; public sealed class ImportBatch { }\r\n");
        Assert.Equal(expectedSource, await File.ReadAllBytesAsync(source.SnapshotPath, ct)); Assert.Equal(ClaudeSourceCapture.Digest(expectedSource), source.Digest);
        var file = Assert.Single(added, item => item.Event.Kind == SceneKind.FileWritten); Assert.Equal(source.Recorded.Receipt, file.Receipt);
        Assert.Single(added, item => item.Event.Kind == SceneKind.SessionStarted); Assert.Single(added, item => item.Event.Kind == SceneKind.SessionEnded);
        Assert.Single(added, item => item.Event.Kind == SceneKind.ToolReturned && !item.Event.Payload.TryGetProperty("Cli", out _));
        foreach (var entry in added)
        {
            var json = SceneEventJson.Serialize(entry.Event); Assert.DoesNotContain("FrameReceiptLatency", json, StringComparison.Ordinal); Assert.DoesNotContain("DurationMilliseconds", json, StringComparison.Ordinal);
        }
        var factsJson = JsonSerializer.Serialize(result.Facts);
        Assert.DoesNotContain(fixture.Binding.Token, factsJson, StringComparison.Ordinal); Assert.DoesNotContain(fixture.Rule.Text, factsJson, StringComparison.Ordinal);
        Assert.DoesNotContain(source.SnapshotPath, factsJson, StringComparison.Ordinal); Assert.DoesNotContain("Synthetic emitted source", factsJson, StringComparison.Ordinal);
        var immutableCanonical = after.Select(entry => SceneEventJson.Serialize(entry.Event)).ToArray();
        await run.FlushRecordingAsync(); Assert.Equal(factsJson, JsonSerializer.Serialize(result.Facts));
        Assert.Equal(immutableCanonical, (await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items.Select(entry => SceneEventJson.Serialize(entry.Event)));
        await run.DisposeAsync(); Assert.Equal(factsJson, JsonSerializer.Serialize(result.Facts));
        using (var journal = await CliOutboxJournal.OpenAsync(run.PrivateDirectory!, fixture.Binding))
            Assert.Equal(added.Count(item => item.Event.Payload.TryGetProperty("Cli", out _) || item.Event.Kind is SceneKind.SessionStarted or SceneKind.SessionEnded or SceneKind.FileWritten), (await journal.ReadEntriesAsync()).Count);
        var evidence = Environment.GetEnvironmentVariable("CONSTELLATE_FRAME_LATENCY_EVIDENCE");
        if (evidence is not null)
        {
            var safe = JsonSerializer.SerializeToUtf8Bytes(new
            {
                EvidenceKind = "controlled actual owned .NET helper and real Host/Relate", ActualModelOrHarness = false,
                ClockSource = "deterministic injected TimeProvider; not a performance measurement", NotActualElapsedLatency = true,
                TimingCase = timing, Facts = result.Facts, CanonicalRawObservationCount = raw.Length,
                CanonicalReceiptCorrelations = raw.Select(record => record.Receipt).ToArray(), CanonicalSourceBytesMatched = true,
                PriorFactsUnchangedAfterFlushAndDisposal = true, CanonicalBytesUnchangedAfterFlush = true,
                JournalContainsOnlyOriginalFormat = true, UpstreamNativePipeUiLatency = "not reported"
            });
            await using var output = new FileStream(Path.Combine(evidence, "controlled-production-latency-" + timing + ".json"), FileMode.CreateNew, FileAccess.Write, FileShare.None);
            await output.WriteAsync(safe, ct); await output.FlushAsync(ct); output.Flush(true);
        }
    }
}
