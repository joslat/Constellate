namespace Constellate.Recorder.Ahp;

public enum CodingExecutionState { NotStarted, Running, Closed, Unconfirmed }
public enum CodingRoutingValueState { NotReported, Valid, Invalid }

/// <summary>Independent observations of one retained attempt; never a claim of request completion.</summary>
public sealed record CodingExecutionFacts(CodingExecutionState State, bool SendAcknowledged, bool MessageCorrelated,
    bool ResponseCorrelated, bool IdleObserved, bool AbortAcknowledged, bool SourceDrained,
    bool RecordingConfirmed, bool SessionDeleted, bool WasUncertain)
{
    public CodingInferenceFacts Inference { get; init; } = new(0, 0, 0, null, null, null, null);
}

/// <summary>Fixed counts and SDK-mapped report checks; no native identity, payload or credential strings.</summary>
public sealed record CodingInferenceFacts(int HttpRequests, int HttpDenied, int McpDenied,
    bool? SdkMappedSessionMatches, bool? AgentIdReported, bool? InvocationIdReported, bool? ParentAgentIdReported)
{
    public CodingRoutingValueState AgentIdValue { get; init; }
    public CodingRoutingValueState ParentAgentIdValue { get; init; }
}
