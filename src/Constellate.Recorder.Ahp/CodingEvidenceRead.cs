using System.Text.Json;
using GitHub.Copilot;

#pragma warning disable GHCP001 // Preserve reported ancestry/program ownership before identifier sanitization.

namespace Constellate.Recorder.Ahp;

internal sealed record CodingEvidenceBinding(string Check, string Artifact)
{
    public override string ToString() => "One private original Proposer evidence association";
}

internal enum CodingEvidenceTool { Other, Unidentified, ReadEvidence, ProposeRevision }
internal sealed record CodingEvidenceNative(bool RootScope, bool TurnValid, bool CallValid,
    CodingEvidenceTool Tool, bool ToolIdentityValid, string? RequestedCheck,
    bool ResultValid, string? ReturnedCheck, string? Artifact)
{
    public override string ToString() => "One private sanitized native evidence fact";
}

/// <summary>Only closed scalar/identifier facts survive the SDK callback. Event projection never uses these facts.</summary>
internal static class CodingEvidenceRead
{
    internal static bool Identifier(string? value) => value is { Length: > 0 and <= 256 } &&
        !string.IsNullOrWhiteSpace(value) && !value.Any(char.IsControl);

    internal static CodingEvidenceNative Capture(SessionEvent value, string? turn, string? call, string? parent)
    {
        var start = (value as ToolExecutionStartEvent)?.Data;
        var complete = (value as ToolExecutionCompleteEvent)?.Data;
        var program = start?.ProgramToolCallId ?? complete?.ProgramToolCallId;
        var tool = value is ToolExecutionStartEvent ? CodingEvidenceTool.Unidentified : CodingEvidenceTool.Other;
        var identityValid = false;
        if (start is not null && Identifier(start.ToolName))
        {
            if (start.McpServerName == MindBridgeProtocol.ServerName && MindBridgeProtocol.Tools.Contains(start.McpToolName, StringComparer.Ordinal))
            {
                identityValid = true;
                tool = start.McpToolName switch
                {
                    "read_evidence" => CodingEvidenceTool.ReadEvidence,
                    "propose_revision" => CodingEvidenceTool.ProposeRevision,
                    _ => CodingEvidenceTool.Other
                };
            }
            else if (start.McpServerName is null && start.McpToolName is null && CodingToolOffer.SourceNames.Contains(start.ToolName, StringComparer.Ordinal))
            { identityValid = true; tool = CodingEvidenceTool.Other; }
        }
        var requested = start?.Arguments is { } args && Object(args, ["check"]) ? Text(args, "check") : null;
        string? returned = null, artifact = null;
        var resultValid = false;
        if (complete is { Success: true, Error: null, Result.StructuredContent: { } result } &&
            Object(result, ["Check", "Artifact"]))
        {
            var check = result.GetProperty("Check"); var file = result.GetProperty("Artifact");
            if (Object(check, ["Id", "Passed"], ["FaultRow", "Boundary", "RowCount", "Missing", "At"]) &&
                Object(file, ["Id"], ["Path", "Digest", "Commit"]) && check.GetProperty("Passed").ValueKind == JsonValueKind.False)
            {
                returned = Text(check, "Id"); artifact = Text(file, "Id");
                resultValid = returned is not null && artifact is not null;
            }
        }
        return new(value.AgentId is null && parent is null && program is null, Identifier(turn), Identifier(call), tool,
            identityValid,
            requested, resultValid, returned, artifact);
    }

    internal static CodingEvidenceReadState Evaluate(CodingEvidenceBinding binding, IReadOnlyList<CodingNativeObservation> observed,
        string? submitted, string clientTurn, bool unavailable)
    {
        if (unavailable) return CodingEvidenceReadState.Unavailable;
        if (submitted is null) return CodingEvidenceReadState.NotReported;
        var user = -1;
        for (var index = 0; index < observed.Count; index++)
        {
            var value = observed[index];
            if (value.Kind != "user.message" || value.MessageId != submitted || value.ClientTurnId != clientTurn) continue;
            if (user >= 0 || value.Evidence?.RootScope != true) return CodingEvidenceReadState.Unavailable;
            user = index;
        }
        if (user < 0) return observed.Any(value => value.Kind is "tool.execution_start" or "tool.execution_complete")
            ? CodingEvidenceReadState.Unavailable : CodingEvidenceReadState.NotReported;
        if (observed.Take(user).Any(value => value.Kind is "tool.execution_start" or "tool.execution_complete"))
            return CodingEvidenceReadState.Unavailable;
        var starts = new Dictionary<string, CodingNativeObservation>(StringComparer.Ordinal);
        var completed = new HashSet<string>(StringComparer.Ordinal);
        var readSeen = false; var readCompleted = false; var proposalSeen = false;
        for (var index = user + 1; index < observed.Count; index++)
        {
            var value = observed[index]; var facts = value.Evidence;
            if (value.Kind == "tool.execution_start")
            {
                if (facts?.CallValid == true && !starts.TryAdd(value.ToolCallId!, value)) return CodingEvidenceReadState.Unavailable;
                if (facts is null || facts.Tool == CodingEvidenceTool.Unidentified || !facts.RootScope ||
                    !facts.TurnValid || !facts.CallValid || !facts.ToolIdentityValid)
                    return CodingEvidenceReadState.Unavailable;
                if (facts.Tool == CodingEvidenceTool.Other) continue;
                if (facts.Tool == CodingEvidenceTool.ReadEvidence)
                {
                    if (facts.RequestedCheck != binding.Check) return CodingEvidenceReadState.Unavailable;
                    readSeen = true;
                }
                else
                {
                    if (!readCompleted) return CodingEvidenceReadState.Unavailable;
                    proposalSeen = true;
                }
            }
            else if (value.Kind == "tool.execution_complete")
            {
                if (facts is not { RootScope: true, TurnValid: true, CallValid: true } || value.ToolCallId is not { } id ||
                    !starts.TryGetValue(id, out var start) || !completed.Add(id) || value.TurnId != start.TurnId)
                    return CodingEvidenceReadState.Unavailable;
                if (start.Evidence?.Tool != CodingEvidenceTool.ReadEvidence) continue;
                if (!facts.ResultValid || facts.ReturnedCheck != binding.Check || facts.Artifact != binding.Artifact)
                    return CodingEvidenceReadState.Unavailable;
                readCompleted = true;
            }
        }
        return proposalSeen ? CodingEvidenceReadState.ConfirmedBeforeProposal : readCompleted ? CodingEvidenceReadState.AwaitingProposal
            : readSeen ? CodingEvidenceReadState.AwaitingCompletion : CodingEvidenceReadState.NotReported;
    }

    private static string? Text(JsonElement value, string name) => value.GetProperty(name) is { ValueKind: JsonValueKind.String } text &&
        Identifier(text.GetString()) ? text.GetString() : null;

    private static bool Object(JsonElement value, string[] required, string[]? optional = null)
    {
        if (value.ValueKind != JsonValueKind.Object) return false;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in value.EnumerateObject())
            if (!seen.Add(property.Name) || (!required.Contains(property.Name, StringComparer.Ordinal) &&
                optional?.Contains(property.Name, StringComparer.Ordinal) != true)) return false;
        return required.All(seen.Contains);
    }
}
