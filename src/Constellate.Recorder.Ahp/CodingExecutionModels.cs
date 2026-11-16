namespace Constellate.Recorder.Ahp;

public enum CodingExecutionState { NotStarted, Running, Closed, Unconfirmed }
public enum CodingRoutingValueState { NotReported, Valid, Invalid }
/// <summary>Historical native-result proof only; never readiness, model understanding or durable replay authority.</summary>
public enum CodingEvidenceReadState { NotReported, AwaitingCompletion, AwaitingProposal, ConfirmedBeforeProposal, Unavailable }
public enum CodingMcpDenialReason
{
    None, Inactive, WrongKind, ManagedApproval, SessionMismatch, ProgramOwnership, ServerMismatch,
    ToolMismatch, InvalidToolCallId, CallIdentityConflict, CallAlreadyCompleted, Capacity
}

/// <summary>Fixed observations of the last permission evaluation; no request values or additional authority.</summary>
public sealed record CodingMcpPermissionFacts(CodingMcpDenialReason Reason, bool ActiveAdmission, bool RequestIsMcp,
    bool SessionMatches, bool ProgramScopeAllowed, bool? ManagedApprovalRequired, bool? ServerMatches,
    int? RawToolMatches, int? PreparedModelNameMatches, CodingRoutingValueState ToolCallIdValue);

/// <summary>Independent observations of one retained attempt; never a claim of request completion.</summary>
public sealed record CodingExecutionFacts(CodingExecutionState State, bool SendAcknowledged, bool MessageCorrelated,
    bool ResponseCorrelated, bool IdleObserved, bool AbortAcknowledged, bool SourceDrained,
    bool RecordingConfirmed, bool SessionDeleted, bool WasUncertain)
{
    public CodingInferenceFacts Inference { get; init; } = new(0, 0, 0, null, null, null, null);
    public int NativeErrorCount { get; init; }
    public CodingSessionErrorFacts? FirstNativeError { get; init; }
    /// <summary>Null until the trusted application binds the original Proposer's expected evidence.</summary>
    public CodingEvidenceReadState? EvidenceRead { get; init; }
}

/// <summary>Fixed counts and SDK-mapped report checks; no native identity, payload or credential strings.</summary>
public sealed record CodingInferenceFacts(int HttpRequests, int HttpDenied, int McpDenied,
    bool? SdkMappedSessionMatches, bool? AgentIdReported, bool? InvocationIdReported, bool? ParentAgentIdReported)
{
    public CodingRoutingValueState AgentIdValue { get; init; }
    public CodingRoutingValueState ParentAgentIdValue { get; init; }
    public int McpRequests { get; init; }
    public int McpAllowed { get; init; }
    public CodingMcpPermissionFacts? LastMcpPermission { get; init; }
    public CodingHttpDiagnostics Http { get; init; } = new(0, null, CodingRoutingValueState.NotReported,
        CodingHttpFaultStage.NotReported, CodingHttpFaultCategory.NotReported, 0);
}
