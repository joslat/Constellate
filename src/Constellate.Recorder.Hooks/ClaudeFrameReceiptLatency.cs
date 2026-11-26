using System.Text.Json.Serialization;
using Constellate.Contracts;

namespace Constellate.Recorder.Hooks;

[JsonConverter(typeof(StrictStringEnumConverter<ClaudeFrameReceiptState>))]
public enum ClaudeFrameReceiptState { Pending, Confirmed, Unconfirmed, TimingUnavailable }

/// <summary>Existing literal frame-derived receipt correlation; no words or tool arguments.</summary>
public sealed record ClaudeFrameReceiptObservation(string SourceId, SceneKind Kind, EventReceipt? Receipt);

public sealed record ClaudeFrameReceiptSample(long Ordinal, ClaudeFrameReceiptState State, double? DurationMilliseconds,
    IReadOnlyList<ClaudeFrameReceiptObservation> Observations);

/// <summary>An immutable point-in-time local callback measurement, not native, pipe, store-commit or UI latency.</summary>
public sealed record ClaudeFrameReceiptLatencySnapshot(DateTimeOffset SnapshotAt, string Run, long EnteredCallbacks,
    long RejectedReentries, long UnrepresentedCallbacks, long UnrepresentedObservations, bool CoverageTruncated,
    IReadOnlyList<ClaudeFrameReceiptSample> Frames)
{
    public string Boundary => "complete-frame-consumer-entry-to-confirmed-callback-completion";
    public string Units => "milliseconds";
    public string UpstreamFrameCount => "not reported";
    public int ConfirmedFrames => Frames.Count(frame => frame.State == ClaudeFrameReceiptState.Confirmed);
    public int PendingFrames => Frames.Count(frame => frame.State == ClaudeFrameReceiptState.Pending);
    public int UnconfirmedFrames => Frames.Count(frame => frame.State is ClaudeFrameReceiptState.Unconfirmed or ClaudeFrameReceiptState.TimingUnavailable);
}

/// <summary>Bounded observational state only. It never controls a send, deadline, journal or coding outcome.</summary>
internal sealed class CliFrameReceiptLatency(string run, TimeProvider clock)
{
    private readonly object sync = new();
    private readonly Dictionary<long, Frame> frames = [];
    private readonly Dictionary<string, Observation> observations = new(StringComparer.Ordinal);
    private long entered;
    private long reentries;
    private long unrepresentedCallbacks;
    private long unrepresentedObservations;
    private bool truncated;

    internal sealed class Frame(long ordinal)
    {
        internal long Ordinal { get; } = ordinal;
        internal long Origin;
        internal bool OriginAvailable;
        internal bool CoverageComplete = true;
        internal ClaudeFrameReceiptState State = ClaudeFrameReceiptState.Pending;
        internal double? Duration;
        internal List<Observation> Observations { get; } = [];
    }
    internal sealed class Observation(string source, SceneKind kind)
    {
        internal string Source { get; } = source;
        internal SceneKind Kind { get; } = kind;
        internal EventReceipt? Receipt;
    }
    internal sealed class Callback(Frame frame) { internal Frame Frame { get; } = frame; }

    internal Callback? Enter(long ordinal)
    {
        long origin = 0; var originAvailable = false;
        try { origin = clock.GetTimestamp(); originAvailable = true; }
        catch (Exception error) when (Nonfatal(error)) { }
        try
        {
            lock (sync)
            {
                Increment(ref entered);
                if (frames.ContainsKey(ordinal)) { Increment(ref reentries); return null; }
                if (ordinal is < 1 or > 4096 || frames.Count >= 4096) { truncated = true; Increment(ref unrepresentedCallbacks); return null; }
                var frame = new Frame(ordinal) { Origin = origin, OriginAvailable = originAvailable }; frames.Add(ordinal, frame);
                return new(frame);
            }
        }
        catch (Exception error) when (Nonfatal(error)) { return null; }
    }
    internal void Derived(Callback? callback, SceneEvent value)
    {
        if (callback is null) return;
        try
        {
            lock (sync)
            {
                var frame = callback.Frame;
                if (frame.State != ClaudeFrameReceiptState.Pending) return;
                if (observations.ContainsKey(value.SourceId)) { frame.CoverageComplete = false; return; }
                if (observations.Count >= CliOutboxJournal.MaxIntents)
                { frame.CoverageComplete = false; truncated = true; Increment(ref unrepresentedObservations); return; }
                var observation = new Observation(value.SourceId, value.Kind);
                observations.Add(value.SourceId, observation); frame.Observations.Add(observation);
            }
        }
        catch (Exception error) when (Nonfatal(error)) { }
    }
    internal void Acknowledged(string source, EventReceipt receipt)
    {
        try
        {
            lock (sync)
                if (observations.TryGetValue(source, out var observation) && observation.Receipt is null)
                    observation.Receipt = receipt;
        }
        catch (Exception error) when (Nonfatal(error)) { }
    }
    internal void Returned(Callback? callback, bool succeeded)
    {
        if (callback is null) return;
        long end = 0; var endAvailable = false;
        if (succeeded)
            try { end = clock.GetTimestamp(); endAvailable = true; }
            catch (Exception error) when (Nonfatal(error)) { }
        try
        {
            lock (sync)
            {
                var frame = callback.Frame;
                if (frame.State != ClaudeFrameReceiptState.Pending) return;
                if (!succeeded) { frame.State = ClaudeFrameReceiptState.Unconfirmed; return; }
                frame.State = ClaudeFrameReceiptState.TimingUnavailable;
                if (!frame.OriginAvailable || !endAvailable || !frame.CoverageComplete || frame.Observations.Count == 0 || frame.Observations.Any(item => item.Receipt is null)) return;
                var duration = clock.GetElapsedTime(frame.Origin, end).TotalMilliseconds;
                if (!double.IsFinite(duration) || duration < 0) return;
                frame.Duration = duration; frame.State = ClaudeFrameReceiptState.Confirmed;
            }
        }
        catch (Exception error) when (Nonfatal(error)) { }
    }
    internal ClaudeFrameReceiptLatencySnapshot? Snapshot()
    {
        try
        {
            lock (sync)
            {
                var at = clock.GetUtcNow();
                var samples = frames.Values.Select(frame => new ClaudeFrameReceiptSample(frame.Ordinal, frame.State, frame.Duration,
                    Array.AsReadOnly(frame.Observations.Select(item => new ClaudeFrameReceiptObservation(item.Source, item.Kind, item.Receipt)).ToArray()))).ToArray();
                return new(at, run, entered, reentries, unrepresentedCallbacks, unrepresentedObservations, truncated, Array.AsReadOnly(samples));
            }
        }
        catch (Exception error) when (Nonfatal(error)) { return null; }
    }
    private void Increment(ref long count) { if (count == long.MaxValue) truncated = true; else count++; }
    private static bool Nonfatal(Exception error) => error is not OutOfMemoryException and not StackOverflowException;
}
