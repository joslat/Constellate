using System.Text.Json;
using System.Text.Json.Serialization;

namespace Constellate.Contracts;

/// <summary>A v1 source observation; Seq is zero at live intake and positive after canonical append.</summary>
public sealed record SceneEvent(
    [property: JsonRequired] long Seq,
    [property: JsonRequired] string SourceId,
    [property: JsonRequired] DateTimeOffset At,
    [property: JsonRequired] string Workspace,
    [property: JsonRequired] string? Session,
    [property: JsonRequired] HarnessId Harness,
    [property: JsonRequired] SceneKind Kind,
    [property: JsonRequired] Observed How,
    [property: JsonRequired] JsonElement Payload);

[JsonConverter(typeof(StrictStringEnumConverter<SceneKind>))]
public enum SceneKind
{
    SessionStarted, SessionEnded, SessionContinued,
    TurnStarted, TurnEnded,
    ToolCalled, ToolReturned,
    InputNeeded, InputAnswered,
    FileWritten,
    CheckRecorded,
    RunStarted, RunMemberStarted, RunMemberEnded, RunEnded,
    SettingsChanged, UsageRead,
    HarnessObserved,
    WorktreeObserved,
    HandoffRequested,
    ArtifactCommitObserved,
    RuleRetentionChanged,
    TaskCreated,
    TaskFinished,
    SessionEndRequested,
    TaskArchiveChanged,
    SessionCommandRequested,
    SessionCommandObserved,
    RuleRetractionChanged,
    PersonalItemOverlaid,
    TaskContinued,
    InterimWordsObserved,
    OverseerPermissionChanged,
    FileCaptureStopped
}

[JsonConverter(typeof(StrictStringEnumConverter<HarnessId>))]
public enum HarnessId
{
    Copilot, ClaudeCode, Codex, None
}

[JsonConverter(typeof(StrictStringEnumConverter<Observed>))]
public enum Observed
{
    Observed, Reported, Inferred
}
