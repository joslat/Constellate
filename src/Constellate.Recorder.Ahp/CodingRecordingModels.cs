using Constellate.Contracts;

namespace Constellate.Recorder.Ahp;

/// <summary>Trusted application association with an original owned context; never native-session authority.</summary>
public sealed class CodingRecordingBinding(OwnedCodingContext context, CopilotMindBridgeLaunch launch, string? taskId = null)
{
    public OwnedCodingContext Context { get; } = context;
    internal CopilotMindBridgeLaunch Launch { get; } = launch;
    internal string? TaskId { get; } = taskId;
    public override string ToString() => "One private coding recording binding";
}

public delegate Task<RecordedEvent> CodingEventSink(CodingRole role, SceneEvent observed, CancellationToken ct);

public sealed record CodingRecordingStatus(bool Started, int StartsCommitted, long Pending, long Committed,
    bool Unavailable, bool AcceptedObservationsDrained, bool ReceiptsConfirmed)
{
    public string NativeTailCompleteness => "not reported";
}
