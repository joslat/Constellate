using Constellate.Contracts;
using GitHub.Copilot;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

#pragma warning disable GHCP001 // Preserve only reported pinned parent-tool correlations; no guessed replacement.

namespace Constellate.Recorder.Ahp;

internal static class CodingNativeCapture
{
    internal static CodingNativeObservation Capture(CodingRole role, SessionEvent value)
    {
        static string? Id(string? text) => text is { Length: > 0 and <= 256 } && !string.IsNullOrWhiteSpace(text) && !text.Any(char.IsControl) ? text : null;
        var kind = value switch
        {
            SessionStartEvent => "session.start", AssistantTurnStartEvent => "assistant.turn_start", AssistantTurnEndEvent => "assistant.turn_end",
            ToolExecutionStartEvent => "tool.execution_start", ToolExecutionCompleteEvent => "tool.execution_complete",
            UserMessageEvent => "user.message", AssistantMessageEvent => "assistant.message", SessionIdleEvent => "session.idle",
            SessionErrorEvent => "session.error", AbortEvent => "abort", SessionShutdownEvent => "session.shutdown", _ => "unsupported"
        };
        var turn = value switch
        {
            AssistantTurnStartEvent e => e.Data?.TurnId, AssistantTurnEndEvent e => e.Data?.TurnId,
            UserMessageEvent e => e.Data?.TurnId, AssistantMessageEvent e => e.Data?.TurnId,
            ToolExecutionStartEvent e => e.Data?.TurnId, ToolExecutionCompleteEvent e => e.Data?.TurnId, _ => null
        };
        var parentCall = value switch
        {
            AssistantTurnStartEvent e => e.Data?.ParentToolCallId, AssistantTurnEndEvent e => e.Data?.ParentToolCallId,
            AssistantMessageEvent e => e.Data?.ParentToolCallId, ToolExecutionStartEvent e => e.Data?.ParentToolCallId,
            ToolExecutionCompleteEvent e => e.Data?.ParentToolCallId, _ => null
        };
        var call = value switch { ToolExecutionStartEvent e => e.Data?.ToolCallId, ToolExecutionCompleteEvent e => e.Data?.ToolCallId, _ => null };
        var message = value switch { UserMessageEvent e => e.Data?.MessageId, AssistantMessageEvent e => e.Data?.MessageId, _ => null };
        var origin = value switch { AssistantMessageEvent e => e.Data?.OriginatingMessageId, SessionErrorEvent e => e.Data?.OriginatingMessageId, _ => null };
        var tool = (value as ToolExecutionStartEvent)?.Data;
        return new(role, value.Id == Guid.Empty ? null : value.Id, value.Timestamp == default ? null : value.Timestamp, kind,
            Id(turn), Id(call), Id(tool?.ToolName), Id(tool?.McpServerName), Id(tool?.McpToolName),
            value.ParentId == Guid.Empty ? null : value.ParentId, Id(value.AgentId), Id(message), Id(origin),
            Id((value as UserMessageEvent)?.Data?.ClientTurnId), Id(parentCall), Id((value as SessionStartEvent)?.Data?.SessionId))
        {
            Evidence = CodingEvidenceRead.Capture(value, turn, call, parentCall),
            Error = value is SessionErrorEvent error ? CodingFailureDiagnostics.SessionError(error.Data is not null,
                error.Data?.ErrorType, error.Data?.ErrorCode, error.Data?.StatusCode) : null
        };
    }

    internal static SceneEvent Event(CodingRecordingBinding binding, CodingNativeObservation value)
    {
        if (value.At is null) throw new IOException("The native observation timestamp was not reported.");
        var launch = binding.Launch; var nativeSession = binding.Context.Binding.SessionId;
        if (value.Kind == "owned-delete-ack")
            return new(0, Identity(launch.Workspace, launch.Session, nativeSession, "owned-delete-ack"), value.At.Value,
                launch.Workspace, launch.Session, HarnessId.Copilot, SceneKind.SessionEnded, Observed.Observed,
                JsonSerializer.SerializeToElement(new { origin = "owned-delete-ack" }));
        if (value.Id is null || value.Kind == "session.start" && value.ReportedSessionId != nativeSession)
            throw new IOException("The native observation identity did not match its owned scope.");
        var native = new
        {
            eventId = value.Id.Value, nativeSessionId = nativeSession, kind = value.Kind,
            previousEventId = value.PreviousEventId, agentId = value.AgentId, messageId = value.MessageId,
            originatingMessageId = value.OriginatingMessageId, clientTurnId = value.ClientTurnId, nativeTurnId = value.TurnId,
            toolCallId = value.ToolCallId, parentToolCallId = value.ParentToolCallId,
            toolName = value.ToolName, mcpServerName = value.McpServerName, mcpToolName = value.McpToolName
        };
        var kind = value.Kind switch
        {
            "session.start" => SceneKind.SessionStarted, "assistant.turn_start" => SceneKind.TurnStarted,
            "assistant.turn_end" => SceneKind.TurnEnded, "tool.execution_start" => SceneKind.ToolCalled,
            "tool.execution_complete" => SceneKind.ToolReturned, _ => SceneKind.HarnessObserved
        };
        var payload = kind != SceneKind.SessionStarted ? JsonSerializer.SerializeToElement(new { Native = native })
            : binding.TaskId is null ? JsonSerializer.SerializeToElement(new { Native = native, role = value.Role.ToString() })
            : JsonSerializer.SerializeToElement(new { Native = native, role = value.Role.ToString(), Task = new { id = binding.TaskId } });
        var result = new SceneEvent(0, Identity(launch.Workspace, launch.Session, nativeSession, value.Id.Value.ToString("D")),
            value.At.Value, launch.Workspace, launch.Session, HarnessId.Copilot, kind, Observed.Observed, payload);
        SceneEventValidation.ValidatePayload(result); return result;
    }
    private static string Identity(params string[] parts) => "coding:native:" + Convert.ToHexStringLower(SHA256.HashData(
        Encoding.UTF8.GetBytes(string.Concat(parts.Select(part => $"{Encoding.UTF8.GetByteCount(part)}:{part}")))));
}
