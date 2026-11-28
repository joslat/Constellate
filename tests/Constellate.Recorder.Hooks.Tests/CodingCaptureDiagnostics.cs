using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Xunit.Abstractions;

namespace Constellate.Recorder.Hooks.Tests;

/// <summary>Bounded test evidence only. No writes or waits occur in the original sink path.</summary>
internal sealed class CodingCaptureDiagnostics(string caseId, string frameClock = "System TimeProvider; callback timing only", bool observeSink = true)
{
    private const int Limit = 128;
    private readonly object sync = new();
    private readonly List<SinkSpan> spans = [];
    private int omitted;
    private int unavailable;
    private CliJournalValidationObservation? journalValidation;
    private CliBoundedCleanupObservation? boundedCleanup;

    internal void ObserveJournalValidation(CliJournalValidationObservation value) => Volatile.Write(ref journalValidation, value);
    internal void ObserveBoundedCleanup(CliBoundedCleanupObservation value) => Volatile.Write(ref boundedCleanup, value);

    internal ClaudeEventSink Wrap(ClaudeEventSink sink) => (item, ct) => Observe(sink, item, ct);

    internal Task<RecordedEvent> Observe(ClaudeEventSink sink, SceneEvent item, CancellationToken ct)
    {
        var span = Begin(item);
        Task<RecordedEvent> original;
        try { original = sink(item, ct); }
        catch (Exception error) { Finish(span, null, error); throw; }
        if (span is not null)
        {
            try
            {
                lock (sync) span.Original = original;
                _ = original.ContinueWith(completed => Finish(span, completed, null),
                    CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
            }
            catch (Exception error) when (Nonfatal(error)) { Interlocked.Increment(ref unavailable); }
        }
        return original; // Preserve the exact sink task, not a wrapper or a second operation.
    }

    private SinkSpan? Begin(SceneEvent item)
    {
        try
        {
            var entry = Stopwatch.GetTimestamp(); var utc = DateTimeOffset.UtcNow;
            lock (sync)
            {
                if (spans.Count >= Limit) { omitted++; return null; }
                var span = new SinkSpan(item.SourceId, item.Kind, entry, utc); spans.Add(span); return span;
            }
        }
        catch (Exception error) when (Nonfatal(error)) { Interlocked.Increment(ref unavailable); return null; }
    }

    private void Finish(SinkSpan? span, Task<RecordedEvent>? original, Exception? error)
    {
        if (span is null) return;
        try
        {
            var end = Stopwatch.GetTimestamp(); var utc = DateTimeOffset.UtcNow;
            lock (sync)
            {
                span.End = end; span.CompletionUtc = utc;
                span.Completion = error is not null || original?.IsFaulted == true ? "fault-observed"
                    : original?.IsCanceled == true ? "cancellation-observed" : "successful-task-completion-observed";
                span.FaultType = error is not null ? Fault(error)
                    : original?.Exception?.InnerException is { } failure ? Fault(failure)
                    : original?.IsCanceled == true ? "OperationCanceledException" : null;
            }
        }
        catch (Exception failure) when (Nonfatal(failure)) { Interlocked.Increment(ref unavailable); }
    }

    internal void Report(ITestOutputHelper output, ClaudeCodingResult result, string? privateDirectory) =>
        ReportFacts(output, result.Facts, privateDirectory, null);

    internal void ReportComposition(ITestOutputHelper output, string parent)
    {
        string? compositionRoot = null;
        try
        {
            var roots = Directory.GetDirectories(parent, "qualification-*");
            if (roots.Length != 1) { ReportFacts(output, null, null, null, parent); return; }
            compositionRoot = roots[0];
            using var capture = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(compositionRoot, "capture.json")));
            var facts = capture.RootElement.GetProperty("Facts").Deserialize<ClaudeCodingFacts>();
            var directory = capture.RootElement.GetProperty("PrivateDirectory").GetString();
            ReportFacts(output, facts, directory, compositionRoot, parent);
        }
        catch (Exception error) when (Nonfatal(error))
        { Interlocked.Increment(ref unavailable); ReportFacts(output, null, null, compositionRoot, parent); }
    }

    private void ReportFacts(ITestOutputHelper output, ClaudeCodingFacts? facts, string? privateDirectory, string? compositionRoot, string? compositionParent = null)
    {
        try
        {
            object[] sinkSpans;
            int omittedCount;
            lock (sync)
            {
                sinkSpans = spans.Select(span => (object)new
                {
                    span.SourceId, Kind = span.Kind.ToString(), EntryTimestamp = span.Entry, span.EntryUtc,
                    CompletionTimestamp = span.End, span.CompletionUtc, span.Completion, span.FaultType,
                    DurationMilliseconds = span.End is { } end ? Stopwatch.GetElapsedTime(span.Entry, end).TotalMilliseconds : (double?)null,
                    OriginalTaskStatus = span.Original?.Status.ToString() ?? "not reported",
                    CompletionNotObserved = span.End is null
                }).ToArray();
                omittedCount = omitted;
            }
            var snapshot = facts?.FrameReceiptLatency;
            var ownedRunId = OwnedRunId(privateDirectory);
            var safe = new
            {
                CaseId = caseId, OwnedRunId = ownedRunId, SnapshotAt = DateTimeOffset.UtcNow,
                FactsReported = facts is not null,
                Facts = facts is null ? null : new
                {
                    State = facts.State.ToString(), Outcome = facts.ProcessOutcome?.ToString(),
                    facts.ProcessStarted, facts.ChildClosed, facts.PipesDrained, facts.NativeSessionReported,
                    facts.NativeResultSuccessful, facts.MindReads, facts.FileWrites, facts.RecordingConfirmed,
                    facts.SourceCaptured, facts.CliExitObservedAt, facts.PreOwnerFailure,
                    Bridge = facts.Bridge is null ? null : new
                    {
                        facts.Bridge.IdentityMatched, facts.Bridge.ExitObserved, facts.Bridge.ExitCode,
                        facts.Bridge.DisposalAcknowledged, facts.Bridge.StopRequested, facts.Bridge.OwnedClosed
                    }
                },
                LocalJournalValidation = Volatile.Read(ref journalValidation),
                BoundedCleanupObservation = Volatile.Read(ref boundedCleanup),
                FrameClock = frameClock,
                FrameCoverage = snapshot is null ? null : new
                {
                    snapshot.SnapshotAt, snapshot.EnteredCallbacks, snapshot.RejectedReentries,
                    snapshot.UnrepresentedCallbacks, snapshot.UnrepresentedObservations, snapshot.CoverageTruncated,
                    snapshot.ConfirmedFrames, snapshot.PendingFrames, snapshot.UnconfirmedFrames,
                    Frames = snapshot.Frames.Select(frame => new
                    {
                        frame.Ordinal, State = frame.State.ToString(), frame.DurationMilliseconds,
                        SourceIds = frame.Observations.Select(observation => observation.SourceId).ToArray()
                    }).ToArray()
                },
                SinkBoundary = "entry to locally observed original sink-task completion; includes possible scheduling delay, not exact server ACK",
                SinkClock = "actual System.Diagnostics.Stopwatch; independent of injected frame clock",
                StopwatchFrequency = Stopwatch.Frequency,
                SinkCoverage = observeSink ? "bounded controlled sink observations" : "not reported; composition has no injectable sink seam",
                SinkSpans = sinkSpans, OmittedSinkSpans = omittedCount, DiagnosticUnavailable = unavailable,
                PendingLimit = "unobserved diagnostic completion does not establish failed ACK"
            };
            var descriptor = WriteDescriptor(safe, ownedRunId, privateDirectory, compositionRoot, compositionParent);
            output.WriteLine(JsonSerializer.Serialize(new
            {
                Diagnostic = "controlled coding capture; no model or harness", Safe = safe, PrivateDescriptor = descriptor
            }));
        }
        catch (Exception error) when (Nonfatal(error))
        { try { output.WriteLine("{\"Diagnostic\":\"controlled coding capture unavailable\"}"); } catch (Exception fallback) when (Nonfatal(fallback)) { } }
    }

    private string WriteDescriptor(object safe, string? ownedRunId, string? privateDirectory, string? compositionRoot, string? compositionParent)
    {
        var destination = Environment.GetEnvironmentVariable("CONSTELLATE_CLEAN_HOOKS_DIAGNOSTICS_EVIDENCE");
        if (destination is null) return "not configured";
        try
        {
            if (!Path.IsPathFullyQualified(destination) || !Directory.Exists(destination)) return "directory unavailable";
            var name = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(caseId)));
            var bytes = JsonSerializer.SerializeToUtf8Bytes(new
            { CaseId = caseId, OwnedRunId = ownedRunId, PrivateDirectory = privateDirectory, CompositionRoot = compositionRoot, CompositionParent = compositionParent, Safe = safe });
            using var file = new FileStream(Path.Combine(destination, "case-" + name + ".json"), FileMode.CreateNew, FileAccess.Write, FileShare.Read);
            file.Write(bytes); file.Flush(true); return "written";
        }
        catch (Exception error) when (Nonfatal(error)) { return "write unavailable"; }
    }

    private static string? OwnedRunId(string? directory)
    {
        if (directory is null) return null;
        var name = Path.GetFileName(directory);
        return name.StartsWith("standard-cli-", StringComparison.Ordinal) && Guid.TryParseExact(name.AsSpan(13), "N", out _) ? name : null;
    }
    private static string Fault(Exception error) => error switch
    {
        TimeoutException => nameof(TimeoutException), InvalidDataException => nameof(InvalidDataException),
        UnauthorizedAccessException => nameof(UnauthorizedAccessException), OperationCanceledException => nameof(OperationCanceledException),
        HttpRequestException => nameof(HttpRequestException), IOException => nameof(IOException), _ => "OtherException"
    };
    private static bool Nonfatal(Exception error) => error is not OutOfMemoryException and not StackOverflowException;
    private sealed class SinkSpan(string sourceId, SceneKind kind, long entry, DateTimeOffset entryUtc)
    {
        internal string SourceId { get; } = sourceId;
        internal SceneKind Kind { get; } = kind;
        internal long Entry { get; } = entry;
        internal DateTimeOffset EntryUtc { get; } = entryUtc;
        internal Task<RecordedEvent>? Original { get; set; }
        internal long? End { get; set; }
        internal DateTimeOffset? CompletionUtc { get; set; }
        internal string Completion { get; set; } = "completion not observed";
        internal string? FaultType { get; set; }
    }
}